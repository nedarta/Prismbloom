Shader "Prismbloom/GradientSky"
{
    Properties
    {
        _TopColor ("Top", Color) = (0.06,0.04,0.13,1)
        _MidColor ("Middle", Color) = (0.27,0.17,0.37,1)
        _BottomColor ("Bottom", Color) = (0.72,0.45,0.46,1)
        _Stars ("Stars", Range(0,1)) = 0.6
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Background"
            "RenderType" = "Background"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _TopColor;
                float4 _MidColor;
                float4 _BottomColor;
                float _Stars;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 screen : TEXCOORD0;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                // Full-screen clip-space quad, independent of camera transform.
                o.positionHCS = float4(v.positionOS.xy, 0.5, 1.0);
                o.screen = v.positionOS.xy;
                return o;
            }

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453123);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // Clip-space Y is up on the device; RenderTexture captures appear flipped.
                float t = saturate(i.screen.y * 0.5 + 0.5);
                half3 col = t < 0.5
                    ? lerp(_BottomColor.rgb, _MidColor.rgb, t * 2.0)
                    : lerp(_MidColor.rgb, _TopColor.rgb, (t - 0.5) * 2.0);

                // Sparse, soft stars in the upper part of the sky.
                float2 grid = floor((i.screen + 1.0) * float2(220.0, 390.0));
                float2 cell = frac((i.screen + 1.0) * float2(220.0, 390.0));
                float h = Hash(grid);
                float star = step(0.992, h) * (1.0 - smoothstep(0.0, 0.16, length(cell - 0.5)));
                col += star * _Stars * smoothstep(0.35, 0.85, t);

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
