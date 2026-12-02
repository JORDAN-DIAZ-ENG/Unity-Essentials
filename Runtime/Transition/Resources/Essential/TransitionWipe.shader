// Draws the transition cover on Essential.Transition's overlay canvas.
//
// Every shape reduces to one number per pixel, its "order": 0 covers first, 1 covers
// last. _Progress runs 0 to 1 across the cover and back down across the reveal, and
// a pixel is covered once progress passes its order. The built-in shapes compute the
// order here; the Texture shape reads it from _MaskTex, so any shape can be drawn.
//
// It renders through a screen-space overlay canvas, which every render pipeline
// draws the same way, so one shader covers built-in, URP and HDRP.
Shader "Hidden/Essential/Transition/Wipe"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _MaskTex ("Mask", 2D) = "white" {}
        _CoverColor ("Color", Color) = (0, 0, 0, 1)
        _Progress ("Progress", Range(0, 1)) = 0
        _Shape ("Shape", Float) = 0
        _Softness ("Softness", Range(0, 1)) = 0.15
        _Invert ("Invert", Float) = 0
        _Aspect ("Screen Aspect", Float) = 1.7778
    }

    SubShader
    {
        Tags { "Queue" = "Overlay" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }

        Pass
        {
            Cull Off
            ZWrite Off
            ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            // Must match TransitionShape.
            #define SHAPE_FADE 0
            #define SHAPE_CIRCLE 1
            #define SHAPE_HORIZONTAL 2
            #define SHAPE_VERTICAL 3
            #define SHAPE_DIAGONAL 4
            #define SHAPE_DISSOLVE 5
            #define SHAPE_TEXTURE 6

            // Blotches across the screen's height in the dissolve.
            #define DISSOLVE_CELLS 9.0
            // Keeps a hard edge (softness 0) from dividing by zero.
            #define MIN_SOFTNESS 0.0001

            sampler2D _MaskTex;
            float4 _CoverColor;
            float _Progress;
            float _Shape;
            float _Softness;
            float _Invert;
            float _Aspect;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct v2f
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            v2f vert(appdata input)
            {
                v2f output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            float Hash(float2 cell)
            {
                return frac(sin(dot(cell, float2(127.1, 311.7))) * 43758.5453);
            }

            float ValueNoise(float2 position)
            {
                float2 cell = floor(position);
                float2 blend = smoothstep(0.0, 1.0, frac(position));

                float bottom = lerp(Hash(cell), Hash(cell + float2(1, 0)), blend.x);
                float top = lerp(Hash(cell + float2(0, 1)), Hash(cell + float2(1, 1)), blend.x);
                return lerp(bottom, top, blend.y);
            }

            float CoverOrder(float2 uv)
            {
                int shape = (int)_Shape;

                if (shape == SHAPE_CIRCLE)
                {
                    // Measured in screen-height units so the circle stays round, then
                    // scaled so the screen's corners are exactly 1 and cover first.
                    float2 fromCentre = (uv - 0.5) * float2(_Aspect, 1.0);
                    float cornerDistance = length(float2(_Aspect, 1.0) * 0.5);
                    return 1.0 - length(fromCentre) / cornerDistance;
                }

                if (shape == SHAPE_HORIZONTAL) return uv.x;
                if (shape == SHAPE_VERTICAL) return 1.0 - uv.y;
                if (shape == SHAPE_DIAGONAL) return (uv.x * _Aspect + (1.0 - uv.y)) / (_Aspect + 1.0);

                if (shape == SHAPE_DISSOLVE)
                {
                    float2 position = uv * float2(_Aspect, 1.0) * DISSOLVE_CELLS;
                    float noise = ValueNoise(position) * 0.65 + ValueNoise(position * 2.7 + 17.0) * 0.35;

                    // Two octaves of value noise bunch up around the middle; stretch
                    // them back out so the first and last blotches aren't skipped.
                    return saturate((noise - 0.2) / 0.6);
                }

                return tex2D(_MaskTex, uv).r;
            }

            float4 frag(v2f input) : SV_Target
            {
                float coverage;

                if ((int)_Shape == SHAPE_FADE)
                {
                    coverage = _Progress;
                }
                else
                {
                    float order = CoverOrder(input.uv);
                    if (_Invert > 0.5) order = 1.0 - order;

                    // Progress is stretched by the edge width so that 0 leaves every
                    // pixel clear and 1 covers every pixel, soft edge included.
                    float softness = max(_Softness, MIN_SOFTNESS);
                    coverage = saturate((_Progress * (1.0 + softness) - order) / softness);
                }

                return float4(_CoverColor.rgb, _CoverColor.a * coverage * input.color.a);
            }
            ENDCG
        }
    }
}
