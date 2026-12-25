Shader "Schloss/FairytaleWaterfall"
{
    Properties
    {
        _DeepColor ("Deep Color", Color) = (0.14, 0.64, 0.80, 1.0)
        _ShallowColor ("Shallow Color", Color) = (0.40, 0.86, 0.96, 1.0)
        _FoamColor ("Foam Color", Color) = (0.95, 0.99, 1.0, 1.0)
        _ScrollSpeed ("Scroll Speed", Float) = 1.15
        _SimTime ("Sim Time", Float) = 0.0
        _TilesX ("Horizontal Tiles", Float) = 1.0
        _AlphaScale ("Alpha Scale", Float) = 0.92
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+5" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "ForwardUnlit"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _DeepColor;
                float4 _ShallowColor;
                float4 _FoamColor;
                float _ScrollSpeed;
                float _SimTime;
                float _TilesX;
                float _AlphaScale;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float Fbm(float2 p)
            {
                float v = 0.0;
                float a = 0.56;
                for (int i = 0; i < 3; i++)
                {
                    v += a * ValueNoise(p);
                    p = p * 1.98 + float2(3.1, 7.4);
                    a *= 0.44;
                }
                return v;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 pos = IN.positionOS.xyz;
                float v = IN.uv.y;
                // Gentle animated horizontal billow along falling edges (zero ruler-straight vertical sides!)
                float freeFall = smoothstep(0.82, 0.15, v);
                pos.x += sin(v * 9.0 + _SimTime * 2.6) * 0.045 * freeFall;
                OUT.positionHCS = TransformObjectToHClip(pos);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float u = IN.uv.x;
                float v = IN.uv.y; // 1.0 = back over river surface, 0.0 = bottom mist fade
                float wx = u * max(1.0, _TilesX);
                float t = _SimTime * _ScrollSpeed;

                // Organic horizontal billow wobble breaks up combed straight vertical lines!
                float wobble = sin(v * 7.5 + t * 2.2) * 0.14;
                float n1 = Fbm(float2(wx * 3.1 + wobble, v * 1.9 + t * 1.15));
                float n2 = Fbm(float2(wx * 5.2 - wobble * 0.8 + 1.9, v * 2.6 + t * 1.75));
                float ribbon = smoothstep(0.40, 0.78, n1 * 0.65 + n2 * 0.45);
                float fineStreak = smoothstep(0.58, 0.92, ValueNoise(float2(wx * 8.2 + wobble, v * 2.2 + t * 2.10)));

                // Generous organic noise-warped side feathering (contained cleanly, zero cyan bleed on dry pink walls!)
                float edgeWarp = (Fbm(float2(v * 3.2 + t * 0.85, wx * 1.8)) - 0.5) * 0.12;
                float sidePad = min(0.18, 0.18 / max(1.0, _TilesX * 0.72));
                float sideMask = smoothstep(0.0, sidePad, u + edgeWarp * 0.55)
                               * smoothstep(0.0, sidePad, (1.0 - u) - edgeWarp * 0.55);

                // Seamless fade-in from exact river surface (v=1.0 -> alpha=0.0, ZERO razor-straight lip seam!)
                float topBlend = smoothstep(1.0, 0.79, v);

                // Soft ragged bottom dissolution terminating cleanly INSIDE the sculpted mist cluster!
                float botNoise = (n1 * 0.62 + n2 * 0.38) * 0.18;
                float botFade = smoothstep(0.18, 0.44, max(0.0, v) + botNoise - 0.06);

                // Gentle translucent frothy crest foam ONLY right on the rounded roll-over curve (v ~ 0.72..0.86)
                float crestCurve = exp(-pow((v - 0.77) / 0.11, 2.0));
                float crestScallop = smoothstep(0.32, 0.78, n2 + 0.12);
                float crestFoam = crestCurve * crestScallop * 0.62;

                // Soft lower splash glow where ribbons dissolve into centered mist cushion
                float splashGlow = exp(-pow((v - 0.24) / 0.16, 2.0)) * smoothstep(0.32, 0.75, n1) * 0.28;

                float3 col = lerp(_DeepColor.rgb, _ShallowColor.rgb, smoothstep(0.18, 0.84, v * 0.42 + n1 * 0.72));
                float foamAmt = saturate(ribbon * 0.56 + fineStreak * 0.28 + crestFoam + splashGlow);
                col = lerp(col, _FoamColor.rgb, foamAmt);

                float alpha = _AlphaScale * sideMask * topBlend * botFade * lerp(0.82, 1.0, foamAmt);
                return half4(col, saturate(alpha));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
