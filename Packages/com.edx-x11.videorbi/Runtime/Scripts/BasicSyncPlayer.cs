using System;
using UdonSharp;
using UnityEngine;
using VRC.SDK3.Components.Video;
using VRC.SDK3.Video.Components.AVPro;
using VRC.SDK3.Video.Components.Base;
using VRC.SDKBase;
using VRC.Udon.Common;

namespace RBI
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class BasicSyncPlayer : UdonSharpBehaviour
    {
        [Tooltip("AVPro video player component")]
        public VRCAVProVideoPlayer avProVideo;

        [Tooltip("Optional default URL to play on world load")]
        public VRCUrl defaultUrl;

        [Tooltip("Optional playlist to initialize player with.  If default URL is set, it will play before the playlist takes over.")]
        public VRCUrl[] defaultPlaylist;

        [Tooltip("Whether player controls are locked to master and instance owner by default")]
        public bool defaultLocked = false;

        public bool retryOnError = true;

        [Tooltip("How many times to retry a link that won't play before giving up and showing the error. " +
            "Livestream links (Twitch, VRCDN, rtmp, rtsp, .m3u8) keep waiting for the stream to come up. 0 keeps retrying forever.")]
        public int maxRetries = 3;
        [NonSerialized] public int retryCount;
        [NonSerialized] public bool gaveUp;

        [Tooltip("Only play links from sites on VRChat's trusted list plus the extra sites below. " +
            "Stops anyone using the player to grab viewers' IP addresses with their own server. Off by default.")]
        public bool trustedSitesOnly = false;
        [Tooltip("Extra sites allowed when Trusted Sites Only is on. \"example.com\" also covers its subdomains.")]
        public string[] extraAllowedSites = new string[0];
        [NonSerialized] public bool blockedSite;

        [Tooltip("Write out video player events to VRChat log")]
        public bool debugLogging = true;

        [Tooltip("Automatically loop track when finished")]
        public bool loop = false;
        
        float retryTimeout = 6;
        float syncFrequency = 5;
        float syncThreshold = 1;

        [UdonSynced]
        VRCUrl _syncUrl = VRCUrl.Empty;

        /// <summary>The link that's playing (or last tried), for the controls' messages.</summary>
        public VRCUrl _GetUrl() { return _syncUrl; }
        VRCUrl _queuedUrl = VRCUrl.Empty;

        [UdonSynced]
        VRCUrl[] _syncPlaylist;

        [UdonSynced]
        int _syncVideoNumber;
        int _loadedVideoNumber;

        [UdonSynced]
        int _syncPlaylistIndex = -2;

        [UdonSynced, NonSerialized]
        public bool _syncOwnerPlaying;

        [UdonSynced]
        float _syncVideoStartNetworkTime;

        [UdonSynced]
        bool _syncLocked = true;

        [NonSerialized]
        public int localPlayerState = PLAYER_STATE_STOPPED;
        [NonSerialized]
        public VideoError localLastErrorCode;

        bool _init = false;
        BaseVRCVideoPlayer _currentPlayer;

        float _lastVideoPosition = 0;
        float _videoTargetTime = 0;

        bool _waitForSync;
        float _lastSyncTime;
        float _playStartTime = 0;

        float _pendingLoadTime = 0;
        float _pendingPlayTime = 0;
        VRCUrl _pendingPlayUrl;

        // Realtime state

        [NonSerialized]
        public bool seekableSource;
        [NonSerialized]
        public float trackDuration;
        [NonSerialized]
        public float trackPosition;
        [NonSerialized]
        public bool locked;
        /// <summary>What the last resync did, for the controls to show.</summary>
        [NonSerialized]
        public string lastResyncMessage = "";

        bool _resyncProbing;
        float _resyncProbeVideoTime;
        const float ResyncProbeSeconds = 0.5f;

        // Constants

        const int PLAYER_STATE_STOPPED = 0;
        const int PLAYER_STATE_LOADING = 1;
        const int PLAYER_STATE_PLAYING = 2;
        const int PLAYER_STATE_ERROR = 3;

        void Start()
        {
            avProVideo.Loop = false;
            avProVideo.Stop();

            _currentPlayer = avProVideo;

            _init = true;

            _syncPlaylist = new VRCUrl[defaultPlaylist.Length];
            for (int i = 0; i < defaultPlaylist.Length; i++)
                _syncPlaylist[i] = defaultPlaylist[i];

            if (Networking.IsOwner(gameObject))
            {
                if (defaultPlaylist.Length > 0)
                    _syncPlaylistIndex = -1;

                _syncLocked = defaultLocked;
                locked = _syncLocked;
                RequestSerialization();

                _PlayVideo(defaultUrl);
            }
        }

        public void _TriggerPlay()
        {
            DebugLog("Trigger play");
            if (localPlayerState == PLAYER_STATE_PLAYING || localPlayerState == PLAYER_STATE_LOADING)
                return;

            _PlayVideo(_syncUrl);
        }

        public void _TriggerStop()
        {
            DebugLog("Trigger stop");
            if (_syncLocked && !_CanTakeControl())
                return;
            if (!Networking.IsOwner(gameObject))
                Networking.SetOwner(Networking.LocalPlayer, gameObject);

            _StopVideo();
        }

        public void _TriggerLock()
        {
            if (!_IsAdmin())
                return;
            if (!Networking.IsOwner(gameObject))
                Networking.SetOwner(Networking.LocalPlayer, gameObject);

            _syncLocked = !_syncLocked;
            locked = _syncLocked;
            RequestSerialization();
        }

        // Jump to the right moment if the video is playing fine; reload only if it's stuck or a livestream.
        // A reload carries on from the current position, never from the start.
        public void _Resync()
        {
            if (_resyncProbing)
                return;
            _ResetRetries();

            if (!_CanResyncBySeeking())
            {
                _ResyncByReloading();
                return;
            }

            _resyncProbing = true;
            _resyncProbeVideoTime = _currentPlayer.GetTime();
            lastResyncMessage = "Resyncing…";
            SendCustomEventDelayedSeconds(nameof(_ResyncProbe), ResyncProbeSeconds);
        }

        public void _ResyncProbe()
        {
            _resyncProbing = false;
            if (!_CanResyncBySeeking() || _currentPlayer.GetTime() - _resyncProbeVideoTime < ResyncProbeSeconds * 0.4f)
            {
                _ResyncByReloading();
                return;
            }

            float duration = _currentPlayer.GetDuration();
            if (duration <= 0 || float.IsInfinity(duration) || float.IsNaN(duration))
            {
                // No usable length yet: a jump would go to the start, so reload instead
                _ResyncByReloading();
                return;
            }
            float target = Mathf.Clamp((float)Networking.GetServerTimeInSeconds() - _syncVideoStartNetworkTime, 0f, duration);
            float off = _currentPlayer.GetTime() - target;

            // In the last couple of seconds AVPro can trip over a seek; the video is about to end anyway.
            if (duration - target < 2 || duration - _currentPlayer.GetTime() < 2)
            {
                lastResyncMessage = "Already in sync";
                return;
            }
            _currentPlayer.SetTime(target);
            _lastSyncTime = Time.realtimeSinceStartup;
            lastResyncMessage = Mathf.Abs(off) < 0.25f ? "Already in sync" : "Resynced";
        }

        bool _CanResyncBySeeking()
        {
            return Utilities.IsValid(_currentPlayer) && seekableSource && localPlayerState == PLAYER_STATE_PLAYING
                && _syncOwnerPlaying && !_waitForSync && _loadedVideoNumber == _syncVideoNumber;
        }

        void _ResyncByReloading()
        {
            bool isOwner = Networking.IsOwner(gameObject);
            if (!_syncOwnerPlaying && !(isOwner && localPlayerState != PLAYER_STATE_STOPPED))
            {
                lastResyncMessage = "Nothing playing to resync";
                return;
            }

            lastResyncMessage = localPlayerState == PLAYER_STATE_PLAYING && !seekableSource ? "Catching up to live…" : "Reloading video…";
            _ForceResync();
        }

        public void _ChangeUrl(VRCUrl url)
        {
            if (_syncLocked && !_CanTakeControl())
                return;

            _syncPlaylistIndex = -2;

            _PlayVideo(url);

            _queuedUrl = VRCUrl.Empty;
        }

        public void _UpdateQueuedUrl(VRCUrl url)
        {
            if (_syncLocked && !_CanTakeControl())
                return;
            if (!Networking.IsOwner(gameObject))
                Networking.SetOwner(Networking.LocalPlayer, gameObject);

            _queuedUrl = url;
        }

        public void _AddPlaylistUrl(VRCUrl url)
        {
            if (_syncLocked && !_CanTakeControl())
                return;
            if (!Networking.IsOwner(gameObject))
                Networking.SetOwner(Networking.LocalPlayer, gameObject);
            if (!Utilities.IsValid(url) || url.ToString() == "")
                return;

            if (_syncPlaylistIndex == -2)
                _syncPlaylistIndex = -1;

            _syncPlaylist = (VRCUrl[])_AddElement(_syncPlaylist, url, typeof(VRCUrl));
            RequestSerialization();
        }

        public void _SetTargetTime(float time)
        {
            if (_syncLocked && !_CanTakeControl())
                return;
            if (localPlayerState != PLAYER_STATE_PLAYING)
                return;

            if (!Networking.IsOwner(gameObject))
                Networking.SetOwner(Networking.LocalPlayer, gameObject);

            _syncVideoStartNetworkTime = (float)Networking.GetServerTimeInSeconds() - time;
            SyncVideo();
            RequestSerialization();
        }

        void _PlayVideo(VRCUrl url)
        {
            _pendingPlayTime = 0;
            if (!_IsUrlValid(url))
                return;

            DebugLog("Play video " + url);
            bool isOwner = Networking.IsOwner(gameObject);
            if (!isOwner && !_CanTakeControl())
                return;

            if (!isOwner)
                Networking.SetOwner(Networking.LocalPlayer, gameObject);

            _syncUrl = url;
            _syncVideoNumber += isOwner ? 1 : 2;
            _loadedVideoNumber = _syncVideoNumber;
            _ResetRetries();
            _syncOwnerPlaying = false;

            _syncVideoStartNetworkTime = float.MaxValue;
            RequestSerialization();

            _videoTargetTime = _ParseTimeFromUrl(url.Get());

            _StartVideoLoad();
        }

        public void _LoopVideo()
        {
            _PlayVideo(_syncUrl);
        }

        public void _PlayQueuedUrl()
        {
            _PlayVideo(_queuedUrl);
            _queuedUrl = VRCUrl.Empty;
        }

        public void _PlayNext()
        {
            int length = _syncPlaylist.Length;
            if (_syncPlaylistIndex >= -1 && length > 0)
            {
                for (int i = 0; i < length; i++)
                {
                    int index = (_syncPlaylistIndex + i + 1) % length;
                    VRCUrl url = _syncPlaylist[index];
                    if (Utilities.IsValid(url) && url.ToString() != "")
                    {
                        // Only the owner (or someone allowed to take over) may move the playlist on
                        bool isOwner = Networking.IsOwner(gameObject);
                        if (!isOwner && !_CanTakeControl())
                            return;
                        if (!isOwner)
                            Networking.SetOwner(Networking.LocalPlayer, gameObject);

                        _syncPlaylistIndex = index;
                        _PlayVideo(url);
                        return;
                    }
                }
            }
        }

        bool _IsUrlValid(VRCUrl url)
        {
            if (!Utilities.IsValid(url))
                return false;

            string urlStr = url.Get();
            if (urlStr == null || urlStr == "")
                return false;

            return true;
        }

        // Time parsing code adapted from USharpVideo project by Merlin
        float _ParseTimeFromUrl(string urlStr)
        {
            // Attempt to parse out a start time from YouTube links with t= or start=
            if (!urlStr.Contains("youtube.com/watch") && !urlStr.Contains("youtu.be/"))
                return 0;

            int tIndex = urlStr.IndexOf("?t=");
            if (tIndex == -1)
                tIndex = urlStr.IndexOf("&t=");
            if (tIndex == -1)
                tIndex = urlStr.IndexOf("?start=");
            if (tIndex == -1)
                tIndex = urlStr.IndexOf("&start=");
            if (tIndex == -1)
                return 0;

            char[] urlArr = urlStr.ToCharArray();
            int numIdx = urlStr.IndexOf('=', tIndex) + 1;

            string intStr = "";
            while (numIdx < urlArr.Length)
            {
                char currentChar = urlArr[numIdx];
                if (!char.IsNumber(currentChar))
                    break;

                intStr += currentChar;
                ++numIdx;
            }

            if (intStr.Length == 0)
                return 0;

            int secondsCount = 0;
            if (!int.TryParse(intStr, out secondsCount))
                return 0;

            return secondsCount;
        }

        void _StartVideoLoadDelay(float delay)
        {
            _pendingLoadTime = Time.time + delay;
        }

        void _StartVideoLoad()
        {
            _pendingLoadTime = 0;
            if (_syncUrl == null || _syncUrl.Get() == "")
                return;

            // Trusted Sites Only: refuse links from other sites before anything connects to them.
            blockedSite = trustedSitesOnly && !URLUtil.IsTrustedSite(_syncUrl.Get(), extraAllowedSites);
            if (blockedSite)
            {
                DebugLog("Blocked: " + URLUtil.GetHost(_syncUrl.Get()) + " isn't on the trusted list");
                localPlayerState = PLAYER_STATE_ERROR;
                localLastErrorCode = VideoError.AccessDenied;
                return;
            }

            DebugLog("Start video load " + _syncUrl);
            localPlayerState = PLAYER_STATE_LOADING;

#if !UNITY_EDITOR
            _currentPlayer.LoadURL(_syncUrl);
#endif
        }

        public void _StopVideo()
        {
            DebugLog("Stop video");

            // Only while playing: GetTime with nothing loaded halts the player in the VRChat client.
            if (seekableSource && localPlayerState == PLAYER_STATE_PLAYING)
                _lastVideoPosition = _currentPlayer.GetTime();

            localPlayerState = PLAYER_STATE_STOPPED;

            _currentPlayer.Stop();
            _videoTargetTime = 0;
            _pendingPlayTime = 0;
            _pendingLoadTime = 0;
            _playStartTime = 0;

            if (Networking.IsOwner(gameObject))
            {
                _syncVideoStartNetworkTime = 0;
                _syncOwnerPlaying = false;
                _syncUrl = VRCUrl.Empty;
                RequestSerialization();
            }
        }

        public override void OnVideoReady()
        {
            if (!_init)
                return;

            float duration = _currentPlayer.GetDuration();
            DebugLog("Video ready, duration: " + duration + ", position: " + _currentPlayer.GetTime());

            // If a seekable video is loaded it should have a positive duration.  Otherwise we assume it's a non-seekable stream
            seekableSource = !float.IsInfinity(duration) && !float.IsNaN(duration) && duration > 1;

            // If player is owner: play video
            // If Player is remote:
            //   - If owner playing state is already synced, play video
            //   - Otherwise, wait until owner playing state is synced and play later in update()
            //   TODO: Streamline by always doing this in update instead?

            if (Networking.IsOwner(gameObject))
                _currentPlayer.Play();
            else
            {
                // TODO: Stream bypass owner
                if (_syncOwnerPlaying)
                    _currentPlayer.Play();
                else
                    _waitForSync = true;
            }
        }

        public override void OnVideoStart()
        {
            if (!_init)
                return;

            DebugLog("Video start");
            _ResetRetries();

            if (Networking.IsOwner(gameObject))
            {
                localPlayerState = PLAYER_STATE_PLAYING;
                _playStartTime = Time.time;

                _syncVideoStartNetworkTime = (float)Networking.GetServerTimeInSeconds() - _videoTargetTime;
                _syncOwnerPlaying = true;
                RequestSerialization();
                
                if (seekableSource)
                    _currentPlayer.SetTime(_videoTargetTime);
            }
            else
            {
                if (!_syncOwnerPlaying)
                {
                    // TODO: Owner bypass
                    _currentPlayer.Pause();
                    _waitForSync = true;
                }
                else
                {
                    localPlayerState = PLAYER_STATE_PLAYING;
                    _playStartTime = Time.time;

                    SyncVideo();
                }
            }
        }

        public override void OnVideoEnd()
        {
            if (!_init)
                return;

            if (!seekableSource && Time.time - _playStartTime < 1)
            {
                Debug.Log("Video end encountered at start of stream, ignoring");
                return;
            }

            localPlayerState = PLAYER_STATE_STOPPED;
            seekableSource = false;

            DebugLog("Video end");
            _lastVideoPosition = 0;

            if (Networking.IsOwner(gameObject))
            {
                if (_IsUrlValid(_queuedUrl))
                    SendCustomEventDelayedFrames("_PlayQueuedUrl", 1);
                else if (_syncPlaylistIndex >= -1 && _syncPlaylist.Length > 0)
                    SendCustomEventDelayedFrames("_PlayNext", 1);
                else if (loop)
                    SendCustomEventDelayedFrames("_LoopVideo", 1);
                else
                {
                    _syncVideoStartNetworkTime = 0;
                    _syncOwnerPlaying = false;
                    RequestSerialization();
                }
            }
        }

        public override void OnVideoError(VideoError videoError)
        {
            if (!_init || localPlayerState == PLAYER_STATE_STOPPED)
                return;

            _currentPlayer.Stop();

            DebugLog("Video stream failed: " + _syncUrl);
            DebugLog("Error code: " + videoError);

            localPlayerState = PLAYER_STATE_ERROR;
            localLastErrorCode = videoError;

            // A few tries, then stay on the error. Livestreams keep waiting for the stream to come up.
            bool allowRetry = retryOnError && _AllowRetry();

            if (Networking.IsOwner(gameObject))
            {
                if (allowRetry)
                {
                    _StartVideoLoadDelay(retryTimeout);
                }
                else if (gaveUp)
                {
                    // Stay on the error screen until someone loads something else or presses sync.
                }
                else
                {
                    _syncVideoStartNetworkTime = 0;
                    _videoTargetTime = 0;
                    _syncOwnerPlaying = false;
                    RequestSerialization();
                }
            }
            else if (allowRetry)
            {
                _StartVideoLoadDelay(retryTimeout);
            }
        }

        bool _AllowRetry()
        {
            string urlStr = Utilities.IsValid(_syncUrl) ? _syncUrl.Get() : "";
            if (maxRetries <= 0 || URLUtil.IsLikelyLiveStream(urlStr))
                return true;
            if (retryCount >= maxRetries)
            {
                gaveUp = true;
                return false;
            }
            retryCount++;
            return true;
        }

        void _ResetRetries()
        {
            retryCount = 0;
            gaveUp = false;
        }

        public bool _IsAdmin()
        {
            VRCPlayerApi player = Networking.LocalPlayer;
            if (!Utilities.IsValid(player))
                return false;

            return player.isMaster || player.isInstanceOwner;
        }

        public bool _CanTakeControl()
        {
            VRCPlayerApi player = Networking.LocalPlayer;
            if (!Utilities.IsValid(player))
                return false;

            return player.isMaster || player.isInstanceOwner || !_syncLocked;
        }

        public override void OnDeserialization()
        {
            if (Networking.IsOwner(gameObject))
                return;

            DebugLog($"Deserialize: video #{_syncVideoNumber}");

            locked = _syncLocked;

            if (_syncVideoNumber == _loadedVideoNumber)
            {
                if (localPlayerState == PLAYER_STATE_PLAYING && !_syncOwnerPlaying)
                    SendCustomEventDelayedFrames("_StopVideo", 1);
                return;
            }

            // There was some code here to bypass load owner sync bla bla

            _loadedVideoNumber = _syncVideoNumber;
            _ResetRetries();

            DebugLog("Starting video load from sync");

            _StartVideoLoad();
        }

        public override void OnPostSerialization(SerializationResult result)
        {
            if (!result.success)
            {
                DebugLog("Failed to sync");
                return;
            }
        }

        void Update()
        {
            bool isOwner = Networking.IsOwner(gameObject);
            float time = Time.time;

            if (_pendingPlayTime > 0 && time > _pendingPlayTime)
                _PlayVideo(_pendingPlayUrl);
            if (_pendingLoadTime > 0 && Time.time > _pendingLoadTime)
                _StartVideoLoad();

            if (seekableSource && localPlayerState == PLAYER_STATE_PLAYING)
            {
                trackDuration = _currentPlayer.GetDuration();
                trackPosition = _currentPlayer.GetTime();
            }

            // Video is playing: periodically sync with owner
            if (isOwner || !_waitForSync)
            {
                SyncVideoIfTime();
                return;
            }

            // Video is not playing, but still waiting for go-ahead from owner
            if (!_syncOwnerPlaying)
                return;

            // Got go-ahead from owner, start playing video
            localPlayerState = PLAYER_STATE_PLAYING;

            _waitForSync = false;
            _currentPlayer.Play();

            SyncVideo();
        }

        void SyncVideoIfTime()
        {
            if (Time.realtimeSinceStartup - _lastSyncTime > syncFrequency)
            {
                _lastSyncTime = Time.realtimeSinceStartup;
                SyncVideo();
            }
        }

        void SyncVideo()
        {
            // Only while playing: GetTime on a player with nothing loaded throws in the VRChat client and halts the behaviour.
            if (seekableSource && localPlayerState == PLAYER_STATE_PLAYING)
            {
                float offsetTime = Mathf.Clamp((float)Networking.GetServerTimeInSeconds() - _syncVideoStartNetworkTime, 0f, _currentPlayer.GetDuration());
                if (Mathf.Abs(_currentPlayer.GetTime() - offsetTime) > syncThreshold)
                    _currentPlayer.SetTime(offsetTime);
            }
        }

        public void _ForceResync()
        {
            bool isOwner = Networking.IsOwner(gameObject);
            if (isOwner)
            {
                if (seekableSource)
                {
                    float startTime = _videoTargetTime;
                    if (_currentPlayer.IsPlaying)
                        startTime = _currentPlayer.GetTime();

                    _StartVideoLoad();
                    _videoTargetTime = startTime;
                }
                else
                    _StartVideoLoad();
                return;
            }

            _currentPlayer.Stop();
            if (_syncOwnerPlaying)
                _StartVideoLoad();
        }

        Array _AddElement(Array arr, object elem, Type type)
        {
            Array newArr;
            int count = 0;

            if (Utilities.IsValid(arr))
            {
                count = arr.Length;
                newArr = Array.CreateInstance(type, count + 1);
                Array.Copy(arr, newArr, count);
            }
            else
                newArr = Array.CreateInstance(type, 1);

            newArr.SetValue(elem, count);
            return newArr;
        }

        // Debug

        void DebugLog(string message)
        {
            if (debugLogging)
                Debug.Log("[VideoRBI:BasicSyncPlayer] " + message);
        }
    }
}
