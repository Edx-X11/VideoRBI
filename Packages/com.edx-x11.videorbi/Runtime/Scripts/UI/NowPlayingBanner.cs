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
    /// Shows a headline (an event or DJ name) and the title of what's playing, under a stage screen.
    /// Local only: every viewer works out the same text from the synced player.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class NowPlayingBanner : UdonSharpBehaviour
    {
        public RBIVideoPlayer videoPlayer;

        [Tooltip("Shown above the title, such as the event or DJ name. Leave empty to show only the title.")]
        public string headline = "";
        [Tooltip("Shown in place of a title when nothing is playing.")]
        public string idleText = "Nothing playing yet";

        public Text headlineText;
        public Text titleText;

        bool _registered;

        void Start()
        {
            _RegisterListeners();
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

        /// <summary>Change the headline at run time, for example from a stage button.</summary>
        public void _SetHeadline(string text)
        {
            headline = text;
            _Refresh();
        }

        public void _Refresh()
        {
            if (Utilities.IsValid(headlineText))
            {
                headlineText.text = headline;
                headlineText.gameObject.SetActive(headline != null && headline != "");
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

        // The title when the URL Info Resolver knows it, otherwise the link's site.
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
                        return title.Length > 70 ? title.Substring(0, 67) + "..." : title;
                }
            }

            string host = URLUtil.GetHost(url);
            if (host.StartsWith("www."))
                host = host.Substring(4);
            return host != "" ? host : url;
        }
    }
}
