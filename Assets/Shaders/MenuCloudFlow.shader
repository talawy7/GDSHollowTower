// AI-assisted: Claude (Anthropic) wrote the first version of this shader.
// Team changes: (none yet)
//
// UI shader for the main menu picture: makes the clouds drift and swirl.
// _FlowMask (white = cloud, black = keep still) decides what moves, so the
// tower, title and buttons stay sharp. Based on Unity's UI/Default shader.
//   _FlowDir      direction the clouds drift (in picture space)
//   _FlowAmount   how far they slide per cycle (0.01 = 1% of the picture)
//   _FlowPeriod   seconds per cycle (two offset cycles are blended, so it never jumps)
//   _WarpAmount   gentle swirling on top
//   _MenuTime     set by MainMenuAnimator (keeps moving even when paused)
Shader "HollowTower/UI/MenuCloudFlow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _FlowMask ("Flow Mask (white = moves)", 2D) = "black" {}
        _FlowDir ("Flow Direction", Vector) = (1, 0.12, 0, 0)
        _FlowAmount ("Flow Amount", Range(0, 0.05)) = 0.012
        _FlowPeriod ("Flow Period (s)", Range(1, 30)) = 9
        _WarpAmount ("Swirl Amount", Range(0, 0.02)) = 0.004
        _WarpScale ("Swirl Size", Range(1, 20)) = 5
        _WarpSpeed ("Swirl Speed", Range(0, 2)) = 0.25
        _MenuTime ("Time (set by script)", Float) = 0

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            sampler2D _FlowMask;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _FlowDir;
            float _FlowAmount, _FlowPeriod, _WarpAmount, _WarpScale, _WarpSpeed, _MenuTime;

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            // Smooth swirl made of a few sine waves (no noise texture needed).
            float2 Swirl(float2 uv, float t)
            {
                float2 p = uv * _WarpScale;
                float x = sin(p.y * 1.7 + t * 1.1) + sin(p.x * 0.9 + p.y * 1.3 - t * 0.7) * 0.6;
                float y = sin(p.x * 1.5 - t * 0.9) + sin(p.x * 1.1 - p.y * 0.8 + t * 0.6) * 0.6;
                return float2(x, y) * 0.5;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.texcoord;
                float mask = tex2D(_FlowMask, uv).r;
                float t = _MenuTime;

                // Two flow cycles half a period apart, cross-faded, so the slide loops smoothly.
                float2 dir = normalize(_FlowDir.xy + 1e-5) * _FlowAmount * mask;
                float ph0 = frac(t / _FlowPeriod);
                float ph1 = frac(t / _FlowPeriod + 0.5);
                float w = abs(ph0 - 0.5) * 2.0;   // 1 at the cycle edges, 0 in the middle

                float2 warp = Swirl(uv, t * _WarpSpeed) * _WarpAmount * mask;
                fixed4 c0 = tex2D(_MainTex, uv - dir * (ph0 - 0.5) + warp);
                fixed4 c1 = tex2D(_MainTex, uv - dir * (ph1 - 0.5) + warp);
                fixed4 col = lerp(c0, c1, w);

                col = (col + _TextureSampleAdd) * i.color;
                #ifdef UNITY_UI_ALPHACLIP
                clip(col.a - 0.001);
                #endif
                return col;
            }
            ENDCG
        }
    }
}
