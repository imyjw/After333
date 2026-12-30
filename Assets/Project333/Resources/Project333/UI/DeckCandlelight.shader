Shader "Project333/UI/DeckCandlelight"
{
    Properties
    {
        [PerRendererData] _MainTex ("Deck background", 2D) = "white" {}
        _PhaseOffset ("Phase Offset", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local __ DRAFT_TACTICAL_MAP DECK_BOTTOM_CANDLE
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _PhaseOffset;
            struct Output
            {
                float4 position : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Output vert(appdata_full v)
            {
                Output o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.texcoord.xy;
                return o;
            }

            // Wick x/y and flame height in artwork pixels, origin top left.
            void flame(float2 p, float3 wick, inout float2 shift, inout float light)
            {
                float2 d = p - wick.xy;
                float phase = wick.x * 0.23 + _PhaseOffset;
                float t = _Time.y;
                float pulse = 0.65 * sin(t * 4.1 + phase) + 0.35 * sin(t * 9.7 - phase);
                float sway = 1.35 * sin(t * 3.2 - phase) + 0.65 * sin(t * 7.3 + phase);
                float tip = smoothstep(0.0, wick.z, -d.y)
                          * (1.0 - smoothstep(wick.z, wick.z + 7.0, -d.y))
                          * (1.0 - smoothstep(5.0, 11.0, abs(d.x)));
                shift += tip * float2(sway, pulse * 1.8);
                d.y += wick.z * 0.5;
                float halo = saturate(1.0 - dot(d,d) / 1600.0);
                light += halo * halo * pulse;
            }

            half4 frag(Output i) : SV_Target
            {
                #if defined(DECK_BOTTOM_CANDLE)
                const float2 size = float2(176, 163);
                #else
                const float2 size = float2(1672, 941);
                #endif
                float2 p = float2(i.uv.x, 1.0 - i.uv.y) * size;
                float2 shift = 0;
                float light = 0;
                #if defined(DRAFT_TACTICAL_MAP)
                UNITY_BRANCH if (p.y > 65 && p.y < 172 && (p.x < 120 || p.x > 1550))
                    flame(p, p.x < 120 ? float3(76,141,36) : float3(1596,141,40), shift, light);
                #elif defined(DECK_BOTTOM_CANDLE)
                flame(p, float3(53,47,23), shift, light);
                flame(p, float3(92,76,21), shift, light);
                flame(p, float3(122,100,16), shift, light);
                #else
                UNITY_BRANCH if (p.y > 130 && p.y < 260 && (p.x < 160 || p.x > 1520))
                {
                    bool left = p.x < 160;
                    flame(p, left ? float3(73,188,22) : float3(1603,182,19), shift, light);
                    flame(p, left ? float3(111,222,17) : float3(1565,217,16), shift, light);
                }
                #endif
                half4 c = tex2D(_MainTex, i.uv + float2(shift.x, -shift.y) / size);
                c.rgb = saturate(c.rgb * (1.0 + 0.12 * light) + float3(0.026, 0.010, 0.002) * light * c.a);
                return c * i.color;
            }
            ENDCG
        }
    }
}
