
using UdonSharp;
using UnityEngine;

namespace RBI
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class ControlColorProfile : UdonSharpBehaviour
    {
        [Header("State Colors")]
        public Color normalColor = new Color(0.945f, 0.875f, 0.890f, 0.85f);
        public Color disabledColor = new Color(0.620f, 0.549f, 0.600f, 0.45f);
        public Color activeColor = new Color(0.906f, 0.639f, 0.678f, 0.9f);
        public Color attentionColor = new Color(0.925f, 0.478f, 0.596f, 0.75f);

        [Header("Background Colors")]
        public Color backgroundColor = new Color(0.086f, 0.047f, 0.071f, 1f);
        public Color backgroundTitleColor = new Color(0.059f, 0.031f, 0.047f, 1f);
        public Color buttonBackgroundColor = new Color(0.141f, 0.075f, 0.106f, 1f);
        public Color sliderBackgroundColor = new Color(0.200f, 0.102f, 0.149f, 1f);
        public Color volumeFillColor = new Color(0.541f, 0.290f, 0.361f, 1f);
        public Color volumeHandleColor = new Color(0.906f, 0.639f, 0.678f, 1f);
        public Color trackerFillColor = new Color(0.769f, 0.420f, 0.471f, 1f);
        public Color trackerHandleColor = new Color(0.953f, 0.757f, 0.788f, 1f);

        [Header("Text Colors")]
        public Color generalTextColor = new Color(0.945f, 0.875f, 0.890f, 1f);
        public Color mainTextColor = new Color(1.000f, 0.957f, 0.965f, 0.95f);
        public Color subTextColor = new Color(0.725f, 0.627f, 0.655f, 0.55f);
    }
}
