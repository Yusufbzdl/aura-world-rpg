Shader "AuraWorld/StylizedFoliageWind"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.24, 0.58, 0.34, 1)
        _WindSpeed ("Wind Speed", Float) = 1.4
        _WindStrength ("Wind Strength", Float) = 0.14
        _MinSwayHeight ("Min Sway Height", Float) = 1.2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        LOD 100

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

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _WindSpeed;
                float _WindStrength;
                float _MinSwayHeight;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 worldNormal : TEXCOORD0;
                float fogFactor : TEXCOORD1;
                float4 shadowCoord : TEXCOORD2;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posOS = IN.positionOS.xyz;
                float3 originWS = TransformObjectToWorld(float3(0, 0, 0));
                float swayFactor = saturate((posOS.y - _MinSwayHeight) * 0.35);
                float phase = _Time.y * _WindSpeed + originWS.x * 0.37 + originWS.z * 0.29;
                posOS.x += sin(phase) * _WindStrength * swayFactor;
                posOS.z += cos(phase * 0.8) * _WindStrength * 0.65 * swayFactor;

                VertexPositionInputs posInputs = GetVertexPositionInputs(posOS);
                OUT.positionHCS = posInputs.positionCS;
                OUT.worldNormal = TransformObjectToWorldNormal(IN.normalOS);
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                OUT.shadowCoord = GetShadowCoord(posInputs);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 N = normalize(IN.worldNormal);
                Light mainLight = GetMainLight(IN.shadowCoord);
                half ndotl = saturate(dot(N, mainLight.direction));
                half wrap = saturate((dot(N, mainLight.direction) + 0.35) / 1.35);
                half3 lighting = mainLight.color * (lerp(wrap, ndotl, 0.45) * mainLight.shadowAttenuation) + SampleSH(N) * 0.9;
                half3 col = MixFog(_BaseColor.rgb * lighting, IN.fogFactor);
                return half4(col, 1.0);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
