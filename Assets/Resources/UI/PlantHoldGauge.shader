Shader "WeGrowPeas/UI/PlantHoldGauge"
{
    Properties
    {
        [PerRendererData] _MainTex ("White", 2D) = "white" {}
        _Outline ("Bubble outline", Color) = (.145, .071, .063, 1)
        _Thickness ("Line width", Float) = 2.1
        _Depth ("Shade depth", Float) = .12
        _Progress ("Hold", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Cull Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half4 _Outline;
            float _Progress, _Thickness, _Depth;
            struct Input { float4 pos:POSITION; float2 uv:TEXCOORD0; };
            struct Varyings { float4 pos:SV_POSITION; float2 p:TEXCOORD0; };
            Varyings vert(Input v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.pos);
                o.p = (v.uv - .5) * 80;
                return o;
            }

            // Thicken toward the center without changing the gauge's footprint.
            static const float OuterRadius = 22.65;
            static const float HalfWidth = 6.2;
            static const float ArcRadius = OuterRadius - HalfWidth;

            // A rounded, clockwise arc starting at twelve o'clock.
            float arc(float2 p, float sweep, float2 end)
            {
                float angle = atan2(p.x, p.y);
                if (angle < 0) angle += UNITY_TWO_PI;
                float ringDistance = abs(length(p) - ArcRadius);
                float caps = min(length(p - float2(0,ArcRadius)), length(p - end));
                return (angle <= sweep ? ringDistance : caps) - HalfWidth;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float sweep = _Progress * UNITY_TWO_PI;
                float2 end = float2(sin(sweep),cos(sweep)) * ArcRadius;
                float d = arc(i.p, sweep, end);
                float aa = max(.001, length(float2(ddx(i.p.x),ddy(i.p.x))));
                float w = min(_Thickness, 3.8);
                half cover = saturate(.5 - d / aa) * smoothstep(0, .055, _Progress);
                half fill = saturate(.5 - (d + w) / aa);
                float raised = arc(i.p - float2(0,OuterRadius * _Depth), sweep, end);
                half shadow = saturate(.5 + (raised + w) / aa);
                // Translucent warm multiply, matching the lower edge of the bubbles.
                half3 brown = half3(.60h, .29h, .09h);
                #ifdef UNITY_COLORSPACE_GAMMA
                brown = LinearToGammaSpace(brown);
                #endif
                half3 white = lerp(half3(1,1,1), brown, shadow * .5h);
                half opacity = lerp(.18h, 1.h, smoothstep(0,1,_Progress));
                half4 body = half4(white * opacity, opacity);
                half4 edge = half4(_Outline.rgb,1) * lerp(.68h,1.h,_Progress);
                return lerp(edge, body, fill) * cover;
            }
            ENDHLSL
        }
    }
}
