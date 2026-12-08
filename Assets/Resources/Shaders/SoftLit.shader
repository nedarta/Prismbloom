Shader "Prismbloom/SoftLit"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _EmissionColor ("Emission", Color) = (0,0,0,0)
        _Smoothness ("Smoothness", Range(0,1)) = 0.2
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Geometry"
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _EmissionColor;
                float _Smoothness;
            CBUFFER_END

            // Set once from C# (GameApp.SetupLighting). No real-time lights needed.
            float4 _PBKeyDir;
            float4 _PBKeyColor;
            float4 _PBAmbientSky;
            float4 _PBAmbientGround;
            float4 _PBRimColor;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionHCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normalWS);
                half3 l = normalize(-_PBKeyDir.xyz);
                half ndl = saturate(dot(n, l));
                half wrapped = ndl * 0.5 + 0.5;
                half3 ambient = lerp(_PBAmbientGround.rgb, _PBAmbientSky.rgb, n.y * 0.5 + 0.5);
                half3 col = _BaseColor.rgb * (ambient + _PBKeyColor.rgb * wrapped);

                half3 viewDir = normalize(_WorldSpaceCameraPos - i.positionWS);
                half rim = pow(1.0h - saturate(dot(n, viewDir)), 2.5h);
                col += _PBRimColor.rgb * rim * _PBRimColor.a;
                col += _EmissionColor.rgb;
                return half4(col, _BaseColor.a);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
