Shader "RedHood/StorybookSky"
{
    Properties
    {
        _TopColor ("Top Color", Color) = (0.17, 0.23, 0.33, 1)
        _HorizonColor ("Horizon Color", Color) = (0.43, 0.51, 0.60, 1)
        _BottomColor ("Bottom Color", Color) = (0.15, 0.22, 0.23, 1)
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dir        : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _HorizonColor;
                half4 _BottomColor;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.dir = IN.positionOS.xyz;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float y = normalize(IN.dir).y;
                half3 upper = lerp(_HorizonColor.rgb, _TopColor.rgb, saturate(y * 1.4));
                half3 lower = lerp(_HorizonColor.rgb, _BottomColor.rgb, saturate(-y * 2.0));
                half3 col = y >= 0 ? upper : lower;
                return half4(col, 1.0h);
            }
            ENDHLSL
        }
    }
}
