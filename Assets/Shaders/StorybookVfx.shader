Shader "RedHood/StorybookVfx"
{
    Properties
    {
        _BaseColor ("Edge Color", Color) = (0.95, 0.25, 0.35, 1)
        _CoreColor ("Core Color", Color) = (1.0, 0.97, 0.90, 1)
        _Progress ("Progress", Range(0, 1)) = 0.0
        _Mode ("VFX Mode", Float) = 0.0
        _Speed ("Scroll Speed", Float) = 3.5
        _Alpha ("Alpha", Range(0, 1)) = 0.92
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        LOD 100

        Pass
        {
            Name "StorybookVfxPass"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float  fogFactor  : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _CoreColor;
                half  _Progress;
                half  _Mode;
                half  _Speed;
                half  _Alpha;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = posInputs.positionCS;
                OUT.uv = IN.uv;
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 uv = IN.uv;
                float t = _Time.y * _Speed;
                float prog = saturate(_Progress);
                int mode = (int)(_Mode + 0.5);

                half shapeAlpha = 1.0h;
                half coreMask = 0.0h;

                if (mode == 0)
                {
                    // Crescent Slash: uv.x along arc (0..1), uv.y inner->outer (0..1)
                    float edgeFade = smoothstep(0.0, 0.18, uv.x) * smoothstep(1.0, 0.72, uv.x);
                    float sweepMask = smoothstep(prog - 0.12, prog + 0.08, uv.x + 0.32);
                    float bladeBand = smoothstep(0.02, 0.28, uv.y) * smoothstep(1.0, 0.80, uv.y);
                    float raw = edgeFade * sweepMask * bladeBand;
                    shapeAlpha = smoothstep(0.18, 0.34, raw);
                    coreMask = smoothstep(0.55, 0.88, raw) * smoothstep(0.45, 0.85, uv.y);
                }
                else if (mode == 1)
                {
                    // Shockwave Ring / Aura Ring: uv.x angle, uv.y radial inner->outer
                    float rim = smoothstep(0.05, 0.35, uv.y) * smoothstep(1.0, 0.68, uv.y);
                    float wave = 0.82 + 0.18 * sin(uv.x * 6.28318 * 8.0 + t * 2.0);
                    shapeAlpha = smoothstep(0.18, 0.36, rim * wave);
                    coreMask = smoothstep(0.52, 0.82, rim);
                }
                else if (mode == 2)
                {
                    // Cyclone Vortex: helical ribbons swirling up cone
                    float spiral = sin((uv.x * 4.0 + uv.y * 2.6 - t * 0.9) * 6.28318) * 0.5 + 0.5;
                    float capFade = smoothstep(0.0, 0.16, uv.y) * smoothstep(1.0, 0.72, uv.y);
                    float val = spiral * capFade;
                    shapeAlpha = smoothstep(0.22, 0.38, val);
                    coreMask = smoothstep(0.65, 0.90, val);
                }
                else if (mode == 3)
                {
                    // Energy Beam / Ki Bolt: uv.x around tube, uv.y along length
                    float endTaper = smoothstep(0.0, 0.15, uv.y) * smoothstep(1.0, 0.78, uv.y);
                    float pulse = 0.84 + 0.16 * sin(uv.y * 18.0 - t * 3.0);
                    float fresnelBand = sin(uv.x * 3.14159);
                    shapeAlpha = smoothstep(0.15, 0.35, endTaper * pulse);
                    coreMask = smoothstep(0.55, 0.92, endTaper * fresnelBand);
                }
                else if (mode == 4)
                {
                    // Bubbling Flame / Wine Ground Zone: uv.x angle, uv.y radial (0 center .. 1 edge)
                    float outerEdge = smoothstep(1.0, 0.74, uv.y);
                    float ring = smoothstep(0.62, 0.78, uv.y) * outerEdge;
                    float swirl = sin(uv.x * 6.28318 * 5.0 + t * 1.4) * sin(uv.y * 14.0 - t * 2.0) * 0.5 + 0.5;
                    float pool = outerEdge * (0.42 + 0.48 * swirl);
                    shapeAlpha = saturate(pool + ring * 0.85);
                    coreMask = smoothstep(0.62, 0.90, swirl * outerEdge + ring * 0.45);
                }
                else
                {
                    // Telegraph Lane: scrolling warning chevrons along uv.y
                    float edgeX = smoothstep(0.0, 0.12, uv.x) * smoothstep(1.0, 0.88, uv.x);
                    float border = (uv.x < 0.12 || uv.x > 0.88) ? 1.0 : 0.0;
                    float chevronY = uv.y * 6.0 - abs(uv.x - 0.5) * 1.8 - t * 1.5;
                    float stripe = smoothstep(0.45, 0.65, frac(chevronY));
                    shapeAlpha = edgeX * (0.28 + 0.42 * stripe + 0.30 * border);
                    coreMask = saturate(border * 0.85 + stripe * 0.45);
                }

                half3 col = lerp(_BaseColor.rgb, _CoreColor.rgb, coreMask);
                col = MixFog(col, IN.fogFactor);
                half finalAlpha = saturate(shapeAlpha * _Alpha * (1.0h - prog * 0.15h));
                return half4(col, finalAlpha);
            }
            ENDHLSL
        }
    }
}
