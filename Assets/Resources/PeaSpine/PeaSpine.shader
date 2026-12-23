Shader "WeGrowPeas/PeaSpine"
{
    Properties
    {
        [MainTexture] _MainTex ("Pea atlas", 2D) = "white" {}
        _DissolveAmount ("Dissolve", Range(0,1.1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/CombinedShapeLightShared.hlsl"
            #include "PeaCoverage.hlsl"
            sampler2D _MainTex;
            struct Input { float4 position:POSITION; float3 uv:TEXCOORD0; float4 color:COLOR; };
            struct Varyings { float4 clipPos:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; float2 local:TEXCOORD1; half2 lightUV:TEXCOORD2; half gold:TEXCOORD3; };

            Varyings vert(Input v)
            {
                Varyings o;
                o.clipPos = TransformObjectToHClip(v.position.xyz);
                o.lightUV = ComputeScreenPos(o.clipPos / o.clipPos.w).xy;
                o.local = v.position.xy;
                o.uv = v.uv.xy;
                o.gold = v.uv.z;
                o.color = v.color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 pixel = tex2D(_MainTex, i.uv);
                // Light straight RGB, including additive light, before restoring PMA.
                half3 albedo = saturate(pixel.rgb / max(pixel.a, .001h));
                // Two solid cel highlights. Only their outermost pixel is anti-aliased.
                if (i.gold > .5h)
                {
                    float stripe = dot(i.local, float2(.54, -.25));
                    float edge = max(fwidth(stripe), .0001);
                    float phase = frac(stripe - _Time.y * .42);
                    half band = saturate((.048 - abs(phase - .50)) / edge + .5);
                    band += .52h * saturate((.012 - abs(phase - .598)) / edge + .5);
                    half mask = smoothstep(.22h, .68h, albedo.g) * smoothstep(.55h, .88h, albedo.r);
                    albedo = lerp(albedo, half3(1,.99,.76), mask * band * .76h);
                }
                #if !defined(UNITY_COLORSPACE_GAMMA)
                albedo = SRGBToLinear(albedo);
                #endif
                half alpha = pixel.a * i.color.a * PeaCoverage(i.local);
                SurfaceData2D surface;
                InputData2D lighting;
                InitializeSurfaceData(albedo * i.color.rgb, alpha, half4(1,1,1,1), half3(0,0,1), surface);
                InitializeInputData(i.uv, i.lightUV, lighting);
                half4 lit = CombinedShapeLightShared(surface, lighting);
                return half4(lit.rgb * alpha, alpha);
            }
            ENDHLSL
        }
    }
}
