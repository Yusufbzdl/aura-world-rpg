Shader "AuraWorld/TerrainSplat"
{
    Properties
    {
        _GrassTex ("Grass Albedo", 2D) = "white" {}
        _DirtTex ("Dirt Albedo", 2D) = "white" {}
        _RockTex ("Rock Albedo", 2D) = "white" {}
        _GrassTint ("Grass Tint", Color) = (0.48, 0.78, 0.42, 1)
        _DirtTint ("Dirt Tint", Color) = (0.68, 0.56, 0.42, 1)
        _RockTint ("Rock Tint", Color) = (0.48, 0.53, 0.60, 1)
        _TexScale ("World Texture Scale", Float) = 0.14
        _SlopeStart ("Rock Slope Start", Range(0.0, 1.0)) = 0.72
        _SlopeEnd ("Rock Slope End", Range(0.0, 1.0)) = 0.88
        _HighRockHeight ("High Altitude Rock Y", Float) = 14.0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_GrassTex); SAMPLER(sampler_GrassTex);
            TEXTURE2D(_DirtTex);  SAMPLER(sampler_DirtTex);
            TEXTURE2D(_RockTex);  SAMPLER(sampler_RockTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _GrassTint;
                half4 _DirtTint;
                half4 _RockTint;
                float _TexScale;
                float _SlopeStart;
                float _SlopeEnd;
                float _HighRockHeight;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float fogFactor : TEXCOORD2;
                float4 shadowCoord : TEXCOORD3;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionHCS = posInputs.positionCS;
                OUT.worldPos = posInputs.positionWS;
                OUT.worldNormal = TransformObjectToWorldNormal(IN.normalOS);
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                OUT.shadowCoord = GetShadowCoord(posInputs);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 uv = IN.worldPos.xz * _TexScale;
                float3 N = normalize(IN.worldNormal);

                half3 grass = SAMPLE_TEXTURE2D(_GrassTex, sampler_GrassTex, uv).rgb * _GrassTint.rgb;
                half3 dirt  = SAMPLE_TEXTURE2D(_DirtTex, sampler_DirtTex, uv * 1.15).rgb * _DirtTint.rgb;
                half3 rock  = SAMPLE_TEXTURE2D(_RockTex, sampler_RockTex, IN.worldPos.xy * _TexScale * 0.8 + IN.worldPos.zy * _TexScale * 0.8).rgb * _RockTint.rgb;

                // Blend dirt near village center / low spots, rock on steep slopes or high peaks
                float villageDist = length(IN.worldPos.xz);
                float dirtMask = 1.0 - smoothstep(14.0, 28.0, villageDist);
                float slopeRock = 1.0 - smoothstep(_SlopeStart, _SlopeEnd, N.y);
                float heightRock = smoothstep(_HighRockHeight - 4.0, _HighRockHeight + 6.0, IN.worldPos.y);
                float rockMask = saturate(max(slopeRock, heightRock * 0.75));

                half3 albedo = lerp(grass, dirt, dirtMask * 0.55);
                albedo = lerp(albedo, rock, rockMask);

                Light mainLight = GetMainLight(IN.shadowCoord);
                half ndotl = saturate(dot(N, mainLight.direction));
                half3 lighting = mainLight.color * (ndotl * mainLight.shadowAttenuation) + SampleSH(N) * 0.85;
                half3 finalCol = albedo * lighting;
                finalCol = MixFog(finalCol, IN.fogFactor);
                return half4(finalCol, 1.0);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
