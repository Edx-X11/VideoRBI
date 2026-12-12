# Video Manager

The Video Manager owns the player's video sources (AVPro and Unity) and decides which one plays each URL.

| Option | What it does |
|---|---|
| Video Player | The player this manager serves. |
| Enable AVPro In Editor | Lets AVPro sources load in the Unity editor. Not supported by the default SDK; leave off unless you know you need it. |
| YouTube Prefer Unity In Editor | In the editor, Auto picks the Unity source for YouTube links. |
| Handle Stream End Event | Stops the player when a livestream reports that it ended. |
| Ignore Threshold | Seconds after connecting to a stream during which end events are ignored (AVPro can send a false one). |
| Stream End Retry Count | How many times to reconnect after a stream end event. |
| Auto Video Source | Which source to try first for YouTube links. |
| Enable AVPro Failover | If a YouTube video fails on the Unity source, try AVPro. Keep this on. |
| Enable Unity Failover | If a YouTube video fails on AVPro, try the Unity source. |
| Enable Local Failover | Lets each player fail over on their own. Players may then end up on different sources. |

## Video sources

**Detected Video Sources** lists the sources under the Video Manager. **Add Video Source** adds one; delete it from the
hierarchy to remove it, or disable it to switch it off for a while.
