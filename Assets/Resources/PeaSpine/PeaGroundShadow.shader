Shader "WeGrowPeas/PeaGroundShadow"
{
    Properties
    {
        [MainTexture] _MainTex ("Pea atlas", 2D) = "white" {}
        _Silhouette ("Projected alpha", 2D) = "black" {}
        _DissolveAmount ("Dissolve", Range(0,1.1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "PeaCoverage.hlsl"
        float4 _Footprint; // Ground center relative to stake, width and depth.
        float4 _Projection;
        struct Input { float3 position:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
        struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 local:TEXCOORD1; half alpha:COLOR; };
        ENDHLSL

        Pass
        {
            Name "Ground"
            Tags { "LightMode"="Universal2D" }
            Blend DstColor OneMinusSrcAlpha, Zero One
            HLSLPROGRAM
            #pragma vertex GroundVertex
            #pragma fragment GroundFragment
            sampler2D _Silhouette;
            float4 _Silhouette_TexelSize;

            Varyings GroundVertex(Input v)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(v.position);
                o.uv = v.uv;
                o.local = (v.uv - .5) * _Footprint.zw + _Footprint.xy;
                o.alpha = 1;
                return o;
            }

            half GroundFragmentAlpha(float2 uv, float2 d)
            {
                // Bilinear 5x5 Gaussian blur in nine reads, after merging overlapping layers.
                half a = 0;
                [unroll] for (int y = -1; y <= 1; y++)
                [unroll] for (int x = -1; x <= 1; x++)
                {
                    half weight = (x == 0 ? .375h : .3125h) * (y == 0 ? .375h : .3125h);
                    a += weight * tex2D(_Silhouette, uv + d * float2(x,y)).r;
                }
                return a;
            }

            half4 GroundFragment(Varyings i) : SV_Target
            {
                float height = saturate(-i.local.y / _Projection.y);
                float2 blur = abs(_Silhouette_TexelSize.xy) * lerp(1.15, 2.1, height);
                half coverage = GroundFragmentAlpha(i.uv, blur);
                float2 base = i.local / float2(.14, .046);
                half contact = exp2(-dot(base, base));
                half alpha = coverage * lerp(.80h, .58h, height) * _Projection.w;
                alpha += (1 - alpha) * contact * .65h * saturate(coverage * 4);
                // Multiply the underlying lit soil so its texture and light stay visible.
                return half4(half3(.13h, .06h, .09h) * alpha, alpha);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Silhouette"
            Tags { "LightMode"="PeaMask" }
            ZTest Always
            HLSLPROGRAM
            #pragma vertex MaskVertex
            #pragma fragment MaskFragment
            sampler2D _MainTex;
            float2 _Stake;

            Varyings MaskVertex(Input v)
            {
                Varyings o;
                float2 p = mul((float3x3)unity_ObjectToWorld, float3(v.position.xy - _Stake, 0)).xy;
                float2 ground = float2(p.x * _Projection.z + p.y * _Projection.x, -p.y * _Projection.y);
                float2 clip = 2 * (ground - _Footprint.xy) / _Footprint.zw;
                #if UNITY_UV_STARTS_AT_TOP
                    clip.y = -clip.y;
                #endif
                o.pos = float4(clip, .5, 1);
                o.uv = v.uv;
                o.local = v.position.xy;
                o.alpha = v.color.a;
                return o;
            }

            half4 MaskFragment(Varyings i) : SV_Target
            {
                half alpha = tex2D(_MainTex, i.uv).a * i.alpha * PeaCoverage(i.local);
                return half4(alpha,0,0,alpha);
            }
            ENDHLSL
        }
    }
}
