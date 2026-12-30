Shader "WeGrowPeas/Water/OpaqueFloodBar"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI texture", 2D) = "white" {}
        _Fill ("Remaining fraction", Range(0,1)) = 1
        _Flow ("Surface flow", Range(0,30)) = 16.8
        _FoamWidth ("Foam width", Range(.2,4)) = 3.2
        _FoamSize ("Foam size", Range(.12,1.3)) = .74
        _SiltAmount ("Silt amount", Range(0,1)) = .38
        _Ink ("Wood outline", Color) = (.1451,.07451,.06275,1)
        [HideInInspector] _PreviewTime ("Fixed preview time", Float) = -1
        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="False" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off Lighting Off ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            Name "FloodFill"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            #include "GardenFlood.hlsl"

            float _Fill, _Flow, _FoamWidth, _FoamSize, _SiltAmount, _PreviewTime;
            float4 _ClipRect, _Ink;

            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 localPos : TEXCOORD1;
                half alpha : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings vert(appdata_full v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.localPos = v.vertex.xy;
                o.uv = v.texcoord.xy;
                o.alpha = v.color.a;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                // Keep full-rect UVs. Shrinking only the cut and the foam
                // avoids stretching or reversing the stream as time runs out.
                float2 p = i.uv * float2(1243,110);
                float w = saturate(_Fill)*1243;
                float radius = min(55,w*.5);
                float h = max(.001,sqrt(55*radius));
                float2 v = float2(p.x-clamp(p.x,radius,w-radius),p.y-55);
                float sd = length(v*float2(1,radius/h))-radius;
                float aa = max(.45*fwidth(sd),.38);
                float inside = 1-smoothstep(-aa,aa,sd);
                float inkWidth = min(12,w*.28);

                float time = _PreviewTime<0 ? _Time.y : _PreviewTime;
                float2 waterUV = float2(1.31+(w-12-p.x)*.022,33.15+p.y*.027)/70;
                float2 field = float2(-p.x*.022, p.y*.027+3.75);
                float3 water;
                float2 unused;
                float opacity, tint;
                GardenFlood_float(waterUV, field, time, _Flow, 1, 0, _FoamWidth,
                    _FoamSize, _SiltAmount, water, unused, opacity, tint);

                // No sorting-layer capture or transmission. Only the rounded
                // silhouette, the canvas group and UI masks affect alpha.
                #ifdef UNITY_COLORSPACE_GAMMA
                    water=LinearToGammaSpace(water);
                #endif
                float3 rgb = lerp(_Ink.rgb, water, 1-smoothstep(-inkWidth-aa,-inkWidth+aa,sd));
                half alpha = inside*i.alpha*step(.001,w);
                #ifdef UNITY_UI_CLIP_RECT
                    alpha *= UnityGet2DClipping(i.localPos,_ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                    clip(alpha-.001);
                #endif
                return half4(rgb,alpha);
            }
            ENDCG
        }
    }
}
