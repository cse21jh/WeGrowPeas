Shader "WeGrowPeas/UI/WaveTimerFill"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI texture", 2D) = "white" {}
        _Fractures ("Crack and exposed clay", 2D) = "black" {}
        _Fill ("Remaining fraction", Range(0,1)) = 1
        [HideInInspector] _CutCount ("Active fractures", Float) = 0
        [HideInInspector] _PestEdge ("Pea cut beneath the shell", Float) = 0
        _Ink ("Wood outline", Color) = (.1451,.07451,.06275,1)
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
            Name "WaveTimerFill"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            sampler2D _MainTex, _Fractures;
            float _Fill, _CutCount, _PestEdge;
            float4 _Cuts[13], _CutDetails[13];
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

            // Each notch follows a pair of uneven facets on both sides
            // of a fracture. Its depth recedes with the countdown.
            float edgeX(float y)
            {
                float loss = 0;
                [loop] for (int k = 0; k < _CutCount; k++)
                {
                    float4 c = _Cuts[k];
                    float dy = y - c.x;
                    float u = abs(dy) / (dy < 0 ? c.y : c.z);
                    float hinge = dy < 0 ? .27 : .43;
                    float facet = u < hinge ? 1 - .25*u : (1-u)*(1-.25*hinge)/(1-hinge);
                    loss = max(loss, facet*c.w - _CutDetails[k].x);
                }
                return sqrt(max(0,y*(110-y))) - 55 - loss;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = float2(i.uv.x,1-i.uv.y)*float2(1243,110);
                // Extend the top and bottom ink under the shell. There is no
                // rounded end or extra ink where the insect meets the peas.
                float w = _PestEdge != 0 ? 1243 : saturate(_Fill)*1243;
                float radius = min(55,w*.5);
                float h = max(.001,sqrt(55*radius));
                float2 v = float2(p.x-clamp(p.x,radius,w-radius),p.y-55);
                float sd = length(v*float2(1,radius/h))-radius;
                float inkWidth = min(12,w*.28);
                float innerRadius = radius - inkWidth;
                float inner = length(v*float2(1,innerRadius/max(.001,h-inkWidth)))-innerRadius;
                float3 pattern = tex2D(_MainTex,i.uv).rgb;

                [branch] if (_CutCount > 0 && p.x > w-112 && p.x < w+8 && w > 130)
                {
                    float x = p.x-w;
                    sd = max(sd,x-edgeX(p.y));
                    inner = sd + inkWidth;
                    // Sweep a 12-unit disc along the chipped end so the
                    // outline doesn't get thin on steeply angled cuts.
                    [unroll] for (int j = 1; j <= 3; ++j)
                    {
                        float dy = j*4;
                        float edge = min(edgeX(max(p.y-dy,0)),edgeX(min(p.y+dy,110)));
                        inner = max(inner,x-edge+sqrt(max(0,144-dy*dy)));
                    }
                    // Negative opacity selects the growing crack on the left
                    // of the sheet. Its exposed face replaces it on release.
                    [loop] for (int k = 0; k < _CutCount; ++k)
                    {
                        float4 d = _CutDetails[k];
                        float2 q = (p-float2(d.y,_Cuts[k].x))/max(.001,d.z);
                        float2 uv = saturate((q*float2(1,-1)+float2(30,24))/48);
                        uv.x = .5*uv.x + (d.w < 0 ? 0 : .5);
                        float4 mark = tex2Dlod(_Fractures,float4(uv,0,0));
                        pattern = lerp(pattern,mark.rgb,mark.a*abs(d.w));
                    }
                }
                float aa = max(.45*fwidth(sd),.38);
                float inside = 1-smoothstep(-aa,aa,sd);
                float faceAA = max(.45*fwidth(inner),.38);
                float3 rgb = lerp(_Ink.rgb,pattern,1-smoothstep(-faceAA,faceAA,inner));
                half alpha = inside*i.alpha*step(.001,w);
                if (_PestEdge != 0) alpha *= step(p.x, _PestEdge);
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
