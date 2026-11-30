Shader "Rush/Goo"
{
    Properties
    {
        _MatcapTex ("Matcap", 2D) = "gray" {}
        _Tint ("Tint", Color) = (0.32, 0.12, 0.5, 1)
        _ShadowTint ("Shadow Tint", Color) = (0.05, 0.02, 0.09, 1)
        [HDR] _RimColor ("Rim Color", Color) = (2.2, 0.45, 1.6, 1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 2.5
        _WobbleAmount ("Wobble Amount", Float) = 0.35
        _WobbleScale ("Wobble Scale", Float) = 0.35
        _WobbleSpeed ("Wobble Speed", Float) = 1.6
        _FrontBulge ("Front Bulge", Float) = 4
        _FrontLength ("Front Length", Float) = 10
        _GooProgress ("Goo Progress", Float) = -1000
        _ClipByProgress ("Clip By Progress", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "Goo"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MatcapTex);
            SAMPLER(sampler_MatcapTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MatcapTex_ST;
                float4 _Tint;
                float4 _ShadowTint;
                float4 _RimColor;
                float _RimPower;
                float _WobbleAmount;
                float _WobbleScale;
                float _WobbleSpeed;
                float _FrontBulge;
                float _FrontLength;
                float _GooProgress;
                float _ClipByProgress;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float progress : TEXCOORD2;
                float fogFactor : TEXCOORD3;
            };

            float Wobble(float3 p, float t)
            {
                float a = sin(p.x * 1.3 + t) * sin(p.z * 1.7 - t * 1.2);
                float b = sin(p.y * 2.1 + p.x * 0.7 + t * 0.8);
                float c = sin((p.x + p.z) * 0.9 - t * 1.5);
                return (a + b + c) / 3.0;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float t = _Time.y * _WobbleSpeed;

                positionWS += normalWS * Wobble(positionWS * _WobbleScale, t) * _WobbleAmount;

                float behindFront = _GooProgress - input.uv.x;
                float bulge = saturate(1.0 - abs(behindFront - _FrontLength * 0.5) / max(_FrontLength * 0.5, 0.01));
                positionWS.y += bulge * bulge * (3.0 - 2.0 * bulge) * _FrontBulge * _ClipByProgress;

                output.positionWS = positionWS;
                output.normalWS = normalWS;
                output.progress = input.uv.x;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                if (_ClipByProgress > 0.5)
                    clip(_GooProgress - input.progress);

                float3 normalWS = normalize(input.normalWS);
                float3 viewDirWS = normalize(GetWorldSpaceViewDir(input.positionWS));
                float3 normalVS = TransformWorldToViewDir(normalWS);
                float2 matcapUV = normalVS.xy * 0.5 + 0.5;

                float3 matcap = SAMPLE_TEXTURE2D(_MatcapTex, sampler_MatcapTex, matcapUV).rgb;
                float3 color = lerp(_ShadowTint.rgb, _Tint.rgb, saturate(matcap.r * 1.4)) + matcap * _Tint.rgb * 0.6;

                float fresnel = pow(1.0 - saturate(dot(normalWS, viewDirWS)), _RimPower);
                float pulse = 0.75 + 0.25 * sin(_Time.y * 2.0 + input.positionWS.x * 0.15 + input.positionWS.z * 0.1);
                color += _RimColor.rgb * fresnel * pulse;

                color = MixFog(color, input.fogFactor);
                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
}
