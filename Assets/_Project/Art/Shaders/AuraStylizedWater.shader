Shader "AuraWorld/StylizedWater"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.22, 0.85, 1.0, 0.72)
        _DeepColor ("Deep Color", Color) = (0.06, 0.25, 0.48, 0.92)
        _FoamColor ("Foam Color", Color) = (0.92, 0.97, 1.0, 0.9)
        _WaveSpeed ("Wave Speed", Float) = 1.2
        _WaveHeight ("Wave Height", Float) = 0.08
        _WaveFreq ("Wave Frequency", Float) = 0.45
        _FresnelPower ("Fresnel Power", Range(0.5, 8.0)) = 3.2
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _FoamColor;
                float _WaveSpeed;
                float _WaveHeight;
                float _WaveFreq;
                float _FresnelPower;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float fogFactor : TEXCOORD3;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 ws = TransformObjectToWorld(IN.positionOS.xyz);
                float wave = sin(ws.x * _WaveFreq + _Time.y * _WaveSpeed) * cos(ws.z * _WaveFreq * 0.8 + _Time.y * _WaveSpeed * 0.7);
                ws.y += wave * _WaveHeight;

                OUT.worldPos = ws;
                OUT.positionHCS = TransformWorldToHClip(ws);

                float dx = cos(ws.x * _WaveFreq + _Time.y * _WaveSpeed) * _WaveFreq * _WaveHeight * 1.4;
                float dz = -sin(ws.z * _WaveFreq * 0.8 + _Time.y * _WaveSpeed * 0.7) * _WaveFreq * _WaveHeight * 1.4;
                OUT.worldNormal = normalize(float3(-dx, 1.0, -dz));
                OUT.uv = IN.uv;
                OUT.fogFactor = ComputeFogFactor(OUT.positionHCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 V = normalize(GetWorldSpaceViewDir(IN.worldPos));
                float3 N = normalize(IN.worldNormal);
                float ndotv = saturate(dot(N, V));
                float fresnel = pow(1.0 - ndotv, _FresnelPower);

                // Radial edge foam based on disc UV
                float distFromCenter = length(IN.uv - 0.5) * 2.0;
                float shimmer = sin(IN.worldPos.x * 1.7 + _Time.y * 1.9) * cos(IN.worldPos.z * 1.5 - _Time.y * 1.4);
                float edgeFoam = smoothstep(0.82, 0.98, distFromCenter + shimmer * 0.05);

                half4 col = lerp(_DeepColor, _ShallowColor, saturate(fresnel * 0.85 + 0.25));
                Light mainLight = GetMainLight();
                float3 H = normalize(mainLight.direction + V);
                float spec = pow(saturate(dot(N, H)), 48.0) * 0.65;
                col.rgb += mainLight.color * spec;
                col = lerp(col, _FoamColor, edgeFoam * 0.85);
                col.rgb = MixFog(col.rgb, IN.fogFactor);
                return col;
            }
            ENDHLSL
        }
    }
}
