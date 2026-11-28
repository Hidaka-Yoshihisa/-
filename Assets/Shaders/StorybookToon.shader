Shader "RedHood/StorybookToon"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.85, 0.2, 0.25, 1)
        _ShadowTint ("Shadow Tint", Color) = (0.12, 0.14, 0.21, 1)
        _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)
        _RimColor ("Rim Color", Color) = (1, 0.9, 0.75, 1)
        _RimStrength ("Rim Strength", Range(0, 1)) = 0.22
        _OutlineColor ("Outline Color", Color) = (0.10, 0.09, 0.15, 1)
        _OutlineWidth ("Outline Width", Range(0, 8)) = 2.2
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float4 shadowCoord: TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _ShadowTint;
                half4 _EmissionColor;
                half4 _RimColor;
                half  _RimStrength;
                half4 _OutlineColor;
                half  _OutlineWidth;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);

                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = NormalizeNormalPerVertex(normInputs.normalWS);
                OUT.shadowCoord = GetShadowCoord(posInputs);
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                half3 normalWS = NormalizeNormalPerPixel(IN.normalWS);
                half3 viewDirWS = SafeNormalize(GetWorldSpaceViewDir(IN.positionWS));

                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    float4 shadowCoord = ComputeScreenPos(IN.positionCS);
                #else
                    float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                #endif

                Light mainLight = GetMainLight(shadowCoord);
                half NdotL = dot(normalWS, mainLight.direction) * 0.5h + 0.5h;
                half litTerm = NdotL * lerp(0.45h, 1.0h, mainLight.shadowAttenuation);

                // 3-band crisp stylized toon ramp with antialiased edges
                half band1 = smoothstep(0.36h, 0.40h, litTerm);
                half band2 = smoothstep(0.66h, 0.70h, litTerm);
                half ramp = lerp(0.0h, 0.55h, band1) + lerp(0.0h, 0.45h, band2);

                half3 shadowCol = _BaseColor.rgb * lerp(_ShadowTint.rgb * 1.8h, half3(1, 1, 1), 0.28h);
                half3 litCol = _BaseColor.rgb * mainLight.color;
                half3 direct = lerp(shadowCol, litCol, ramp);

                half3 ambient = SampleSH(normalWS) * _BaseColor.rgb * 0.45h;

                half rimDot = 1.0h - saturate(dot(viewDirWS, normalWS));
                half rim = smoothstep(0.68h, 0.76h, rimDot) * _RimStrength;

                half3 color = direct + ambient + _RimColor.rgb * rim + _EmissionColor.rgb;
                color = MixFog(color, IN.fogFactor);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vertOutline
            #pragma fragment fragOutline
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float  fogFactor  : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _ShadowTint;
                half4 _EmissionColor;
                half4 _RimColor;
                half  _RimStrength;
                half4 _OutlineColor;
                half  _OutlineWidth;
            CBUFFER_END

            Varyings vertOutline(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                float4 posCS = posInputs.positionCS;
                float3 normalWS = TransformObjectToWorldNormal(IN.normalOS);
                float3 normalCS = TransformWorldToHClipDir(normalWS);

                float2 screenOffset = normalize(normalCS.xy + float2(1e-5, 1e-5)) * (_OutlineWidth * 0.0022) * posCS.w;
                posCS.xy += screenOffset;

                OUT.positionCS = posCS;
                OUT.fogFactor = ComputeFogFactor(posCS.z);
                return OUT;
            }

            half4 fragOutline(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                half3 col = MixFog(_OutlineColor.rgb, IN.fogFactor);
                return half4(col, 1.0h);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
