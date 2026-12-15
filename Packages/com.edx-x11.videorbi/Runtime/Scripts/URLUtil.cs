using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using VRC.SDKBase;

public static class URLUtil
{
    public static bool EmptyUrl(VRCUrl url)
    {
        if (url == null)
            return true;

        return EmptyUrl(url.Get());
    }

    public static bool EmptyUrl(string str)
    {
        if (str == null)
            return true;

        return str.Length == 0;
    }

    public static bool WellFormedUrl(VRCUrl url)
    {
        if (url == null)
            return false;

        return WellFormedUrl(url.Get());
    }

    public static bool WellFormedUrl(string url)
    {
        if (EmptyUrl(url))
            return false;

        Regex pattern = new Regex(@"^([a-zA-Z]+\:\/\/|)((([a-zA-Z0-9-_]{1,}\.){1,})([a-zA-Z]{1}[a-zA-Z0-9-]{1,}))(:[0-9]{1,}|)(\/[a-zA-Z0-9_~#?\+\&\.\/-=%-]{1,}|)+");
        return pattern.IsMatch(url);
    }

    public static string GetYoutubeID(VRCUrl url)
    {
        if (url == null)
            return null;

        return GetYoutubeID(url.Get());
    }

    public static string GetYoutubeID(string url)
    {
        string pattern = @"(?:https?:\/\/)?(?:www\.)?youtu\.?be(?:\.com)?\/?.*(?:watch|embed)?(?:.*v=|v\/|\/)([\w\-_]+)\&?";
        Match match = Regex.Match(url, pattern);
        if (match.Success)
            return match.Groups[1].Value;

        return null;
    }

    public static bool IsYoutubeUrl(VRCUrl url)
    {
        if (url == null)
            return false;

        return IsYoutubeUrl(url.Get());
    }

    public static bool IsYoutubeUrl(string url)
    {
        return GetYoutubeID(url) != null;
    }

    // VRChat's video player allowlist (creators.vrchat.com/worlds/udon/video-players/www-whitelist), checked December 2026.
    // "*.example.com" covers example.com and its subdomains; the others are exact.
    const string TrustedSites =
        "vod-progressive.akamaized.net *.facebook.com *.fbcdn.net *.googlevideo.com *.hyperbeam.com *.hyperbeam.dev " +
        "*.mixcloud.com *.nicovideo.jp soundcloud.com *.sndcdn.com *.topaz.chat *.twitch.tv *.ttvnw.net *.twitchcdn.net " +
        "*.vrcdn.live *.vrcdn.video *.vrcdn.cloud *.vimeo.com *.youku.com *.youtube.com youtu.be";

    /// <summary>The site part of a link, lower case: "https://www.youtube.com/watch?v=x" gives "www.youtube.com".</summary>
    public static string GetHost(string url)
    {
        if (url == null)
            return "";
        string u = url.Trim().ToLower();
        int scheme = u.IndexOf("://");
        if (scheme >= 0)
            u = u.Substring(scheme + 3);

        int end = u.Length;
        int cut = u.IndexOf("/");
        if (cut >= 0 && cut < end) end = cut;
        // Some video backends treat a backslash like "/": "https://bad.example\@www.youtube.com" goes to bad.example,
        // so the site part must end there too, or such a link would pass as YouTube.
        cut = u.IndexOf("\\");
        if (cut >= 0 && cut < end) end = cut;
        cut = u.IndexOf("?");
        if (cut >= 0 && cut < end) end = cut;
        cut = u.IndexOf("#");
        if (cut >= 0 && cut < end) end = cut;
        u = u.Substring(0, end);

        int at = u.LastIndexOf("@");
        if (at >= 0)
            u = u.Substring(at + 1);
        int colon = u.IndexOf(":");
        if (colon >= 0)
            u = u.Substring(0, colon);
        if (u.EndsWith("."))
            u = u.Substring(0, u.Length - 1);
        return u;
    }

    static bool HostMatches(string host, string pattern, bool plainCoversSubdomains)
    {
        if (pattern == null)
            return false;
        string p = pattern.Trim().ToLower();
        if (p == "")
            return false;
        if (p.Contains("://"))
            p = GetHost(p);
        if (p.StartsWith("*."))
            p = p.Substring(2);
        else if (!plainCoversSubdomains)
            return host == p;
        return host == p || host.EndsWith("." + p);
    }

    /// <summary>
    /// True if the link's site is on VRChat's video allowlist, or in the world owner's extra sites.
    /// Extra sites can be written as "example.com" (covers its subdomains too), "*.example.com" or a full link.
    /// </summary>
    public static bool IsTrustedSite(string url, string[] extraSites)
    {
        string host = GetHost(url);
        if (host == "")
            return false;

        string[] trusted = TrustedSites.Split(new char[] { ' ' });
        for (int i = 0; i < trusted.Length; i++)
        {
            if (HostMatches(host, trusted[i], false))
                return true;
        }

        if (extraSites != null)
        {
            for (int i = 0; i < extraSites.Length; i++)
            {
                if (HostMatches(host, extraSites[i], true))
                    return true;
            }
        }
        return false;
    }

    /// <summary>
    /// True for links that are most likely livestreams, which can fail while the stream is offline and
    /// should keep being retried until it comes up: Twitch, VRCDN, rtmp/rtsp/srt and HLS (.m3u8).
    /// </summary>
    public static bool IsLikelyLiveStream(string url)
    {
        if (url == null || url == "")
            return false;
        string u = url.ToLower();
        return u.StartsWith("rtmp://") || u.StartsWith("rtmps://") || u.StartsWith("rtsp://") || u.StartsWith("rtspt://")
            || u.StartsWith("srt://") || u.Contains("vrcdn.live") || u.Contains("twitch.tv/") || u.Contains(".m3u8");
    }

    /// <summary>
    /// True for links that point at a web page rather than at a video or audio stream: a site's front
    /// page, a folder (ends in "/") or a .html/.php page. The player can't play those, so after a failure
    /// the controls say so (a radio station's home page instead of its stream link, for example).
    /// YouTube and Twitch pages are left out: VRChat resolves those itself.
    /// </summary>
    public static bool LooksLikeWebPage(string url)
    {
        if (url == null || url == "")
            return false;
        string u = url.ToLower();
        if (!u.StartsWith("http://") && !u.StartsWith("https://"))
            return false;
        if (IsYoutubeUrl(url) || u.Contains("twitch.tv/"))
            return false;

        int cut = u.IndexOf('?');
        if (cut >= 0)
            u = u.Substring(0, cut);
        cut = u.IndexOf('#');
        if (cut >= 0)
            u = u.Substring(0, cut);

        int pathStart = u.IndexOf('/', u.IndexOf("//") + 2);
        if (pathStart < 0)
            return true;
        string path = u.Substring(pathStart);
        if (path == "/" || path.EndsWith("/"))
            return true;
        return path.EndsWith(".html") || path.EndsWith(".htm") || path.EndsWith(".php")
            || path.EndsWith(".asp") || path.EndsWith(".aspx");
    }

    public static bool IsTwitchUrl(VRCUrl url)
    {
        if (url == null)
            return false;

        return IsTwitchUrl(url.Get());
    }

    public static bool IsTwitchUrl(string url)
    {
        string pattern = @"(?:https?:\/\/)?(?:www\.)?twitch\.tv\/([\w\-_]+)";
        Match match = Regex.Match(url, pattern);
        return match.Success;
    }
}
