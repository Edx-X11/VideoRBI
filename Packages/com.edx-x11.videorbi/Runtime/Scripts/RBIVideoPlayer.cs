
using System;
using UnityEngine;
using VRC.SDK3.Components.Video;
using VRC.SDKBase;
using System.Text.RegularExpressions;
using System.Runtime.CompilerServices;

#if AUDIOLINK_V1
using AudioLink;
#endif

[assembly: InternalsVisibleTo("com.edx-x11.videorbi.Editor")]

namespace RBI
{
    public enum RBIScreenFit : byte
    {
        Fit,
        FitHeight,
        FitWidth,
        Stretch,
        Fill,
    }

    public enum RBIRepeatMode : byte
    {
        None,
        All,
        Single,
    }

    public enum RBIUrlType : byte
    {
        Normal,
        Quest,
    }

    public abstract class RBIVideoPlayer : AccessEventBase
    {
        public const int EVENT_VIDEO_STATE_UPDATE = 0;
        public const int EVENT_VIDEO_TRACKING_UPDATE = 1;
        public const int EVENT_VIDEO_INFO_UPDATE = 2;
        public const int EVENT_VIDEO_LOCK_UPDATE = 3;
        public const int EVENT_VIDEO_PLAYLIST_UPDATE = 4;
        public const int EVENT_VIDEO_READY = 5;
        public const int EVENT_BIND_VIDEOMANAGER = 6;
        public const int EVENT_UNBIND_VIDEOMANAGER = 7;
        public const int EVENT_VIDEO_SOURCE_CHANGE = 8;
        public const int EVENT_POSTINIT_DONE = 9;
        public const int EVENT_BIND_AUDIOMANAGER = 10;
        public const int EVENT_UNBIND_AUDIOMANAGER = 11;
        protected const int EVENT_COUNT = 12;

        public const int VIDEO_STATE_STOPPED = 0;
        public const int VIDEO_STATE_LOADING = 1;
        public const int VIDEO_STATE_PLAYING = 2;
        public const int VIDEO_STATE_ERROR = 3;

        public const int SCREEN_FIT = 0;
        public const int SCREEN_FIT_HEIGHT = 1;
        public const int SCREEN_FIT_WIDTH = 2;
        public const int SCREEN_STRETCH = 3;
        public const int SCREEN_FILL = 4;

        protected VideoManager videoMux;
        protected AudioManager audioManager;

        [SerializeField] protected internal SourceManager sourceManager;

        [HideInInspector]
        public bool prefabInitialized = false;

        public bool runBuildHooks = true;

        [NonSerialized]
        public short playerSource;
        [NonSerialized]
        public short playerSourceOverride;
        [NonSerialized]
        public byte screenFit;
        [NonSerialized]
        public int playerState;
        [NonSerialized]
        public bool paused;
        [NonSerialized]
        public bool syncing;
        [NonSerialized]
        public VideoError lastErrorCode;
        /// <summary>What the last resync did, for the controls to show: "Resynced", "Reloading video…" and so on.</summary>
        [NonSerialized]
        public string lastResyncMessage = "";

        [Tooltip("How many times to retry a link that won't play before giving up and showing the error. " +
            "Livestream links (Twitch, VRCDN, rtmp, rtsp, .m3u8) keep waiting for the stream to come up. 0 keeps retrying forever.")]
        public int maxRetries = 3;
        /// <summary>Retries used so far on the current link.</summary>
        [NonSerialized]
        public int retryCount;
        /// <summary>True when the player stopped retrying a link that wouldn't play.</summary>
        [NonSerialized]
        public bool gaveUp;

        [Tooltip("Only play links from sites on VRChat's trusted list (YouTube, Twitch, VRCDN, Vimeo, SoundCloud and others) " +
            "plus the extra sites below. Stops anyone using the player to grab viewers' IP addresses with their own server. " +
            "Every viewer's player checks the link itself. Off by default.")]
        public bool trustedSitesOnly = false;
        [Tooltip("Extra sites allowed when Trusted Sites Only is on, such as your own video host. " +
            "\"example.com\" also covers its subdomains.")]
        public string[] extraAllowedSites = new string[0];
        /// <summary>True when the current link was refused because its site isn't allowed.</summary>
        [NonSerialized]
        public bool blockedSite;

        /// <summary>False when Trusted Sites Only is on and this link's site isn't allowed.</summary>
        protected bool _IsSiteAllowed(VRCUrl url)
        {
            if (!trustedSitesOnly)
                return true;
            return Utilities.IsValid(url) && URLUtil.IsTrustedSite(url.Get(), extraAllowedSites);
        }

        /// <summary>Uses up one retry for this link, or returns false (and sets gaveUp) when they've run out.</summary>
        protected bool _AllowRetry(VRCUrl url)
        {
            string urlStr = Utilities.IsValid(url) ? url.Get() : "";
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

        protected void _ResetRetries()
        {
            retryCount = 0;
            gaveUp = false;
        }
        [NonSerialized]
        public bool streamFallback;
        [NonSerialized]
        public bool videoFallback;
        [NonSerialized]
        public bool seekableSource;
        [NonSerialized]
        public float trackDuration;
        [NonSerialized]
        public float trackPosition;
        [NonSerialized]
        public float trackTarget;
        [NonSerialized]
        public bool locked;
        [NonSerialized]
        [Obsolete("Use property RepeatMode")]
        public bool repeatPlaylist;
        [NonSerialized]
        public VRCUrl currentUrl = VRCUrl.Empty;
        [NonSerialized]
        public VRCUrl lastUrl = VRCUrl.Empty;
        [NonSerialized]
        [Obsolete("Queued URL has been replaced by Source Manager")]
        public VRCUrl queuedUrl = VRCUrl.Empty;
        [NonSerialized]
        public VideoUrlSource currentUrlSource = null;
        [NonSerialized]
        public string currentUrlPlayerName = "";

        public bool IsQuest { get; private set; }
        public bool IsIOS { get; private set; }

        public bool IsMobile
        {
            get { return IsQuest || IsIOS; }
        }

        public GamePlatform GamePlatform
        {
            get
            {
                if (IsQuest)
                    return GamePlatform.Quest;
                else if (IsIOS)
                    return GamePlatform.IOS;
                else
                    return GamePlatform.PC;
            }
        }

        protected override int EventCount { get => EVENT_COUNT; }

        void Start()
        {
            _EnsureInit();
        }

        protected override void _Init()
        {
            IsQuest = false;
            IsIOS = false;

#if UNITY_ANDROID
            IsQuest = true;
#elif UNITY_IOS
            IsIOS = true;
#endif

#if AUDIOLINK_V1
            _InitAudioLink();
#endif
        }

        public virtual bool SupportsLock { get; protected set; }

        public virtual bool SupportsOwnership { get; protected set; }

        public virtual RBIRepeatMode RepeatMode { get; set; }

        public virtual bool CurrentUrlInterruptible
        {
            get { return false; }
        }

        public virtual bool _CanTakeControl()
        {
            return true;
        }

        public virtual void _ChangeUrl(VRCUrl url) { }

        public virtual void _ChangeUrl(VRCUrl url, VRCUrl questUrl) { }

        public virtual void _Resync() { }

        public virtual void _SetSourceMode(int mode) { }

        public virtual void _SetSourceLatency(int latency) { }

        public virtual void _SetSourceResolution(int res) { }

        public virtual void _SetScreenFit(RBIScreenFit fit) { }

        public virtual void _ValidateVideoSources() { }

        public virtual bool _TakeControl()
        {
            return false;
        }

        public VideoManager VideoManager
        {
            get { return videoMux; }
        }

        public AudioManager AudioManager
        {
            get { return audioManager; }
        }

        public SourceManager SourceManager
        {
            get { return sourceManager; }
        }

        public virtual UrlInfoResolver UrlInfoResolver
        {
            get { return null; }
        }

        public virtual void _SetVideoManager(VideoManager manager)
        {
            if (videoMux)
                _UpdateHandlers(EVENT_UNBIND_VIDEOMANAGER);

            videoMux = manager;

            if (videoMux)
                _UpdateHandlers(EVENT_BIND_VIDEOMANAGER);
        }

        public virtual void _SetAudioManager(AudioManager manager)
        {
            if (audioManager)
                _UpdateHandlers(EVENT_UNBIND_AUDIOMANAGER);

            audioManager = manager;

#if AUDIOLINK_V1
            audioManager._Register(AudioManager.EVENT_MASTER_VOLUME_UPDATE, this, nameof(_AudioLinkOnMasterVolumeUpdate));
            audioManager._Register(AudioManager.EVENT_AUDIOLINK_CHANGED, this, nameof(_AudioLinkOnBind));
            _AudioLinkOnBind();
#endif

            if (audioManager)
                _UpdateHandlers(EVENT_BIND_AUDIOMANAGER);
        }

        internal static string _ParseYoutube(string url)
        {
            string pattern = @"(?:https?:\/\/)?(?:www\.)?youtu\.?be(?:\.com)?\/?.*(?:watch|embed)?(?:.*v=|v\/|\/)([\w\-_]+)\&?";
            Match match = Regex.Match(url, pattern);
            if (match.Success)
                return $"YouTube [{match.Groups[1]}]";

            return null;
        }

        // AudioLink API

#if AUDIOLINK_V1
        void _InitAudioLink()
        {
            _Register(EVENT_VIDEO_STATE_UPDATE, this, nameof(_AudioLinkOnVideoStateUpdate));
            _Register(EVENT_VIDEO_TRACKING_UPDATE, this, nameof(_AudioLinkOnVideoTrackingUpdate));
            _Register(EVENT_VIDEO_PLAYLIST_UPDATE, this, nameof(_AudioLinkOnVideoPlaylistUpdate));

            _AudioLinkOnVideoStateUpdate();
            _AudioLinkOnVideoTrackingUpdate();
            _AudioLinkOnMasterVolumeUpdate();
        }

        AudioLink.AudioLink audioLink;

        public void _AudioLinkOnVideoStateUpdate()
        {
            if (!audioLink)
                return;

            switch (playerState)
            {
                case VIDEO_STATE_STOPPED:
                    audioLink.SetMediaPlaying(MediaPlaying.Stopped);
                    audioLink.SetMediaTime(0);
                    break;
                case VIDEO_STATE_LOADING:
                    audioLink.SetMediaPlaying(MediaPlaying.Loading);
                    audioLink.SetMediaTime(0);
                    break;
                case VIDEO_STATE_ERROR:
                    audioLink.SetMediaPlaying(MediaPlaying.Error);
                    audioLink.SetMediaTime(0);
                    break;
                case VIDEO_STATE_PLAYING:
                    if (paused)
                        audioLink.SetMediaPlaying(MediaPlaying.Paused);
                    else if (seekableSource)
                        audioLink.SetMediaPlaying(MediaPlaying.Playing);
                    else
                    {
                        audioLink.SetMediaPlaying(MediaPlaying.Streaming);
                        audioLink.SetMediaTime(0);
                    }
                    break;
            }

            RBIRepeatMode mode = RepeatMode;
            if (mode == RBIRepeatMode.None)
                audioLink.SetMediaLoop(MediaLoop.None);
            else if (mode == RBIRepeatMode.Single)
                audioLink.SetMediaLoop(MediaLoop.LoopOne);
            else
                audioLink.SetMediaLoop(MediaLoop.Loop);
        }

        public void _AudioLinkOnVideoTrackingUpdate()
        {
            if (!audioLink)
                return;

            if (!seekableSource || trackDuration == 0)
                audioLink.SetMediaTime(0);
            else
                audioLink.SetMediaTime(trackPosition / trackDuration);
        }

        public void _AudioLinkOnVideoPlaylistUpdate()
        {
            _AudioLinkOnVideoStateUpdate();
        }

        public void _AudioLinkOnMasterVolumeUpdate()
        {
            if (!audioLink || !audioManager)
                return;

            audioLink.SetMediaVolume(audioManager.masterVolume);
        }

        public void _AudioLinkOnBind()
        {
            audioLink = null;
            if (!audioManager)
                return;

            if (audioManager.audioLinkSystem)
            {
                audioLink = (AudioLink.AudioLink)(Component)audioManager.audioLinkSystem;
                audioLink.autoSetMediaState = false;

                _AudioLinkOnVideoStateUpdate();
                _AudioLinkOnVideoTrackingUpdate();
                _AudioLinkOnMasterVolumeUpdate();
            }
        }
#endif
    }
}
