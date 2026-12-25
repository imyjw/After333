Shader "Project333/UI/BattleTurnTimerBorder"
{
    Properties
    {
        [PerRendererData] _MainTex ("Battle Background", 2D) = "white" {}
        _TimerMaskTex ("Turn Timer Border Mask", 2D) = "black" {}
        _TimerActive ("Timer Active", Range(0, 1)) = 0
        _BurnProgress ("Burn Progress", Range(0, 1)) = 0
        _RedBlend ("Red Zone Blend", Range(0, 1)) = 0
        _PulseBoost ("Pulse Boost", Range(0.5, 2.0)) = 1.0
        _WavePhase ("Wave Phase", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _TimerMaskTex;
            float _TimerActive;
            float _BurnProgress;
            float _RedBlend;
            float _PulseBoost;
            float _WavePhase;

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

            float3 softRolloff(float3 c)
            {
                float3 over = max(c - 0.85, 0.0) / 0.35;
                float3 e2 = exp(min(over * 2.0, 16.0));
                float3 th = (e2 - 1.0) / (e2 + 1.0);
                return lerp(c, 0.85 + 0.15 * th, step(0.85, c));
            }

            half4 frag(Output i) : SV_Target
            {
                half4 baseCol = tex2D(_MainTex, i.uv) * i.color;
                UNITY_BRANCH if (_TimerActive <= 0.001)
                {
                    return baseCol;
                }

                // Exact UV loop center and half-extents matching Tools/Art/BuildBattleTurnTimerAssets.py
                // (bottom-left UV origin).
                const float2 arenaCenter = float2(0.50234, 0.48935);
                const float2 arenaHalf = float2(0.19922, 0.22176);

                float2 d = (i.uv - arenaCenter) / arenaHalf;
                // Counter-clockwise progress in [0, 1) starting at top-center (dx=0, dy=+1 -> atan2=+pi/2).
                float ccw = frac((atan2(d.y, d.x) - 1.57079633) / 6.28318531 + 1.0);

                float litMask = (_BurnProgress < 0.005)
                    ? 1.0
                    : smoothstep(_BurnProgress, _BurnProgress + 0.032, ccw);

                // Gentle organic breathing shimmer flowing along the lit carved stone border.
                float wave = 0.86 + 0.14 * sin(ccw * 31.4159265 + _WavePhase);

                // Mask channels: R=seam_source, G=seam_tight, B=seam_spill, A=seam_wash.
                half4 m = tex2D(_TimerMaskTex, i.uv);
                float4 activeM = float4(m) * (litMask * wave * _TimerActive);

                float3 rgb = baseCol.rgb;

                // Subtle cool-stone suppression in <=5s red zone so crimson stays rich rather than pink.
                float suppress = saturate((activeM.a * 0.50 + activeM.b * 0.72 + activeM.g * 0.50) * _PulseBoost) * 0.65 * _RedBlend;
                rgb.g *= (1.0 - suppress * 0.40);
                rgb.b *= (1.0 - suppress * 0.48);

                // Warm amber-orange (20s..>5s) -> balanced crimson-red (<=5s), identical for Player & Opponent.
                float3 washCol  = lerp(float3(0.8039, 0.2431, 0.0706), float3(0.7647, 0.0627, 0.0784), _RedBlend);
                float3 spillCol = lerp(float3(1.0000, 0.4784, 0.1333), float3(0.9216, 0.1412, 0.1176), _RedBlend);
                float3 tightCol = lerp(float3(1.0000, 0.7765, 0.3608), float3(1.0000, 0.3451, 0.2039), _RedBlend);
                float3 coreCol  = lerp(float3(1.0000, 0.7765, 0.3608), float3(1.0000, 0.5294, 0.3373), _RedBlend);

                float washStr  = lerp(0.65, 0.66, _RedBlend) * _PulseBoost;
                float spillStr = 0.90 * _PulseBoost;
                float tightStr = lerp(0.62, 0.60, _RedBlend) * _PulseBoost;
                float coreStr  = lerp(0.30, 0.28, _RedBlend) * _PulseBoost;

                rgb += activeM.a * washCol * washStr;
                rgb += activeM.b * spillCol * spillStr;
                rgb += activeM.g * tightCol * tightStr;
                rgb += activeM.r * coreCol * coreStr;

                baseCol.rgb = saturate(softRolloff(rgb));
                return baseCol;
            }
            ENDCG
        }
    }
}
