// VideoRBI - "now playing" banner for event and club screens.
// Copyright (c) 2026 Maddie/Matta (E_DX). MIT licence: see LICENSE.md in this package.

using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDK3.Data;
using VRC.SDKBase;

namespace RBI
{
    /// <summary>
    /// Shows a headline (an event, group or DJ name) and what's playing, under a stage screen.
    /// Whoever can control the video player can type an event name on the banner; everyone sees it,
    /// including people who join later. The title is worked out locally from the synced player.
    /// </summary>
    /// <remarks>
    /// VRChat doesn't let worlds read an instance's group, so the group or event name has to be typed in.
    /// </remarks>
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class NowPlayingBanner : UdonSharpBehaviour
    {
        public RBIVideoPlayer videoPlayer;

        [Tooltip("Shown above the title until someone types an event name in the world. Leave empty to show only the title.")]
        public string headline = "";
        [Tooltip("Shown in place of a title when nothing is playing.")]
        public string idleText = "Nothing playing yet";

        [Tooltip("Let whoever can control the video player type an event or group name on the banner. " +
            "Everyone sees it, including people who join later. Uses the player's lock and Access Control.")]
        public bool allowEventName = true;
        [Tooltip("Show who made or uploaded the video after its title, when that's known.")]
        public bool showAuthor = true;

        public Text headlineText;
        public Text titleText;
        [Tooltip("The box people type the event name into. Optional: without it the headline above is used.")]
        public InputField eventNameInput;

        const int MaxEventNameLength = 60;
        const int MaxTitleLength = 90;

        [UdonSynced] string syncEventName = "";
        // The last event name from someone allowed to set it. A change from anyone else is ignored.
        string _eventName = "";

        bool _registered;

        void Start()
        {
            _RegisterListeners();
            _UpdateInput();
            _Refresh();
        }

        void _RegisterListeners()
        {
            if (_registered || !Utilities.IsValid(videoPlayer))
                return;
            _registered = true;

            videoPlayer._Register(RBIVideoPlayer.EVENT_VIDEO_INFO_UPDATE, this, nameof(_Refresh));
            videoPlayer._Register(RBIVideoPlayer.EVENT_VIDEO_STATE_UPDATE, this, nameof(_Refresh));

            // Titles arrive a moment after a video starts.
            UrlInfoResolver resolver = videoPlayer.UrlInfoResolver;
            if (Utilities.IsValid(resolver))
                resolver._Register(UrlInfoResolver.EVENT_URL_INFO, this, nameof(_Refresh));
        }

        /// <summary>Change the default headline at run time, for example from a stage button. Local only.</summary>
        public void _SetHeadline(string text)
        {
            headline = text;
            _Refresh();
        }

        // ---- Event name, typed on the banner ----

        /// <summary>Called by the event name box when someone finishes typing. An empty box clears the name.</summary>
        public void _SubmitEventName()
        {
            if (!Utilities.IsValid(eventNameInput))
                return;

            if (!allowEventName || !_LocalCanEdit())
            {
                // Not allowed: put back what everyone else sees
                _UpdateInput();
                return;
            }

            string name = _Clean(eventNameInput.text);
            eventNameInput.text = name;
            if (name == _eventName)
                return;

            if (!Networking.IsOwner(gameObject))
                Networking.SetOwner(Networking.LocalPlayer, gameObject);

            syncEventName = name;
            _eventName = name;
            RequestSerialization();
            _Refresh();
        }

        public override void OnDeserialization()
        {
            // Every viewer checks the change came from someone allowed to make it, so a modified client
            // can't put its own text on the banner.
            if (allowEventName && _PlayerCanEdit(Networking.GetOwner(gameObject)))
                _eventName = _Clean(syncEventName);

            _UpdateInput();
            _Refresh();
        }

        bool _LocalCanEdit()
        {
            return Utilities.IsValid(videoPlayer) && videoPlayer._CanTakeControl();
        }

        // The same rule the player uses: anyone while it's unlocked; otherwise its Access Control,
        // or the instance owner and master when it has none.
        bool _PlayerCanEdit(VRCPlayerApi player)
        {
            if (!Utilities.IsValid(videoPlayer) || !Utilities.IsValid(player))
                return false;
            if (!videoPlayer.locked)
                return true;

            AccessControl acl = videoPlayer.AccessControl;
            if (Utilities.IsValid(acl))
                return acl._HasAccess(player);
            return player.isMaster || player.isInstanceOwner;
        }

        void _UpdateInput()
        {
            if (Utilities.IsValid(eventNameInput))
            {
                eventNameInput.gameObject.SetActive(allowEventName);
                eventNameInput.text = _eventName;
            }
        }

        // One plain line: no rich text tags, no line breaks, not too long.
        string _Clean(string text)
        {
            if (text == null)
                return "";
            text = text.Replace("\n", " ").Replace("\r", " ").Replace("<", "").Replace(">", "").Trim();
            if (text.Length > MaxEventNameLength)
                text = text.Substring(0, MaxEventNameLength).Trim();
            return text;
        }

        // ---- What's shown ----

        public void _Refresh()
        {
            if (Utilities.IsValid(headlineText))
            {
                string shown = _eventName != "" ? _eventName : headline;
                headlineText.text = shown;
                headlineText.gameObject.SetActive(shown != null && shown != "");
            }

            if (!Utilities.IsValid(titleText))
                return;

            if (!Utilities.IsValid(videoPlayer) || videoPlayer.playerState == RBIVideoPlayer.VIDEO_STATE_STOPPED
                || !Utilities.IsValid(videoPlayer.currentUrl))
            {
                titleText.text = idleText;
                return;
            }

            titleText.text = _TitleFor(videoPlayer.currentUrl.Get());
        }

        // The video's title (and who made it) when the URL Info Resolver knows it, otherwise the link's site.
        string _TitleFor(string url)
        {
            if (url == null || url == "")
                return idleText;

            UrlInfoResolver resolver = videoPlayer.UrlInfoResolver;
            if (Utilities.IsValid(resolver))
            {
                DataDictionary info = resolver._GetInfo(url);
                if (info != null)
                {
                    string title = resolver._GetTitle(info);
                    if (title != null && title != "")
                    {
                        string author = showAuthor ? resolver._GetAuthor(info) : "";
                        if (author != null && author != "" && !title.Contains(author))
                            title = title + " - " + author;
                        return title.Length > MaxTitleLength ? title.Substring(0, MaxTitleLength - 3) + "..." : title;
                    }
                }
            }

            string host = URLUtil.GetHost(url);
            if (host.StartsWith("www."))
                host = host.Substring(4);
            return host != "" ? host : url;
        }
    }
}
