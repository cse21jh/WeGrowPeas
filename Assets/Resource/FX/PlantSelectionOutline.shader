Shader "UI/Plant Selection Outline"
{
    Properties
    {
        [PerRendererData] _MainTex ("Plant Render Texture", 2D) = "black" {}
        _OutlineColor ("Outline Color", Color) = (1, 1, 0.46, 1)
        _Width ("Width at 1080p (px)", Range(1, 8)) = 4
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            half4 _OutlineColor;
            float _Width;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings vert(appdata_full input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.texcoord.xy;
                output.color = input.color;
                return output;
            }

            half AlphaPair(float2 uv, float2 offset)
            {
                return tex2Dlod(_MainTex, float4(uv + offset, 0, 0)).a
                     + tex2Dlod(_MainTex, float4(uv - offset, 0, 0)).a;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                half4 plant = tex2D(_MainTex, uv);
                // The full-screen image can be twice the resolution of its source.
                float2 radius = max(1.5, _Width * _ScreenParams.y / 1080.0) / _ScreenParams.xy;
                float2 outer = radius * 1.25;

                // Probe six evenly spaced directions before refining the silhouette.
                half sum = AlphaPair(uv, outer * float2( 0.965926, 0.258819))
                         + AlphaPair(uv, outer * float2( 0.258819, 0.965926))
                         + AlphaPair(uv, outer * float2(-0.707107, 0.707107));
                UNITY_BRANCH
                if (sum + plant.a == 0) return 0;

                float2 inner = radius * 0.8;
                sum += AlphaPair(uv, outer * float2( 0.707107, 0.707107))
                     + AlphaPair(uv, outer * float2(-0.258819, 0.965926))
                     + AlphaPair(uv, outer * float2(-0.965926, 0.258819))
                     + AlphaPair(uv, inner * float2( 1.0, 0.0))
                     + AlphaPair(uv, inner * float2( 0.5, 0.866025))
                     + AlphaPair(uv, inner * float2(-0.5, 0.866025));

                // Composite the plant over the soft outline, preserving translucent sprite edges.
                half coverage = smoothstep(0.05h, 0.22h, sum / 18.0h);
                half outline = coverage * _OutlineColor.a * (1.0h - plant.a);
                half3 rgb = plant.rgb * plant.a + _OutlineColor.rgb * outline;
                return half4(rgb * input.color.rgb, plant.a + outline) * input.color.a;
            }
            ENDCG
        }
    }
}
