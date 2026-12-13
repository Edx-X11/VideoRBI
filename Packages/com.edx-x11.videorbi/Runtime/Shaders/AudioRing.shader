// VideoRBI - audio ring overlay.
// Copyright (c) 2026 Maddie/Matta (E_DX). MIT licence: see LICENSE.md in this package.
//
// A ring of bars drawn on a quad over the screen while an audio-only stream plays.
// The bars follow AudioLink when the world has it; without AudioLink they stay short and faint.

Shader "VideoRBI/Audio Ring"
{
    Properties
    {
        _Color ("Bar Colour", Color) = (0.769, 0.420, 0.471, 1)
        _PeakColor ("Peak Colour", Color) = (0.953, 0.757, 0.788, 1)
        _Emission ("Emission", Float) = 1
        _Bars ("Bars", Range(12, 96)) = 48
        _Radius ("Ring Radius (screen heights)", Range(0.05, 0.45)) = 0.2
        _Width ("Bar Half Width", Range(0.002, 0.03)) = 0.009
        _MinLength ("Bar Rest Length", Range(0, 0.1)) = 0.015
        _MaxLength ("Bar Max Extra Length", Range(0, 0.3)) = 0.13
        _IdleAlpha ("Opacity Without AudioLink", Range(0, 1)) = 0.3
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"

            float4 _Color;
            float4 _PeakColor;
            float _Emission;
            float _Bars;
            float _Radius;
            float _Width;
            float _MinLength;
            float _MaxLength;
            float _IdleAlpha;

            // Set globally by AudioLink when the world has it.
            Texture2D<float4> _AudioTexture;
            float4 _AudioTexture_TexelSize;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float aspect : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                float sx = length(float3(unity_ObjectToWorld[0].x, unity_ObjectToWorld[1].x, unity_ObjectToWorld[2].x));
                float sy = length(float3(unity_ObjectToWorld[0].y, unity_ObjectToWorld[1].y, unity_ObjectToWorld[2].y));
                o.aspect = sx / max(sy, 1e-5);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                const float TAU = 6.2831853;
                float2 p = (i.uv - 0.5) * float2(i.aspect, 1);

                // Which bar this pixel belongs to: angle measured clockwise from the top.
                float n = max(1, floor(_Bars));
                float ang = atan2(p.x, p.y);
                float fi = (ang / TAU + 1.0) * n;
                float idx = floor(fmod(fi, n));
                float ac = (idx + 0.5) / n * TAU;
                float2 dir = float2(sin(ac), cos(ac));

                // Bass at the top and bottom, treble at the sides; each bar reads a slightly
                // older moment of its band, so the ring ripples instead of moving in blocks.
                bool live = _AudioTexture_TexelSize.z > 16;
                float level = 0;
                if (live)
                {
                    int band = (int)min(3.0, floor(abs(sin(ac)) * 4.0));
                    int history = (int)fmod(idx * 7.0, 32.0);
                    level = saturate(_AudioTexture.Load(int3(history, band, 0)).r);
                }

                // Rounded bar from the ring radius outwards.
                float len = _MinLength + level * _MaxLength;
                float along = dot(p, dir);
                float across = abs(dot(p, float2(dir.y, -dir.x)));
                float beyond = max(0, max(_Radius - along, along - (_Radius + len)));
                float d = length(float2(across, beyond)) - _Width;
                float alpha = saturate(0.5 - d / max(fwidth(d), 1e-5));

                float3 col = lerp(_Color.rgb, _PeakColor.rgb, smoothstep(0.45, 0.85, level));
                alpha *= live ? _Color.a : _Color.a * _IdleAlpha;
                return float4(col * _Emission, alpha);
            }
            ENDCG
        }
    }
    Fallback Off
}
