Shader "Project333/UI/BattleEndTurnButton"
{
    Properties
    {
        [PerRendererData] _MainTex ("Button Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _Saturation ("Saturation", Range(0, 1.5)) = 1.0
        _Brightness ("Brightness", Range(0.2, 1.5)) = 1.0
        _RimBoost ("Active Rim Boost", Range(0, 1.5)) = 0.0
        _PressFlash ("Press Flash", Range(0, 1)) = 0.0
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
            fixed4 _Color;
            float _Saturation;
            float _Brightness;
            float _RimBoost;
            float _PressFlash;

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
                o.color = v.color * _Color;
                o.uv = v.texcoord.xy;
                return o;
            }

            half4 frag(Output i) : SV_Target
            {
                half4 col = tex2D(_MainTex, i.uv) * i.color;
                if (col.a <= 0.001)
                {
                    return col;
                }

                float3 rgb = col.rgb;

                // Identify the warm metallic gold pixel border (red/green significantly warmer than blue)
                // so active-turn rim emphasis brightens the border cleanly without washing out the teal fill.
                float warmth = saturate((rgb.r - rgb.b - 0.08) * 2.4);
                float lum = dot(rgb, float3(0.299, 0.587, 0.114));
                float rimMask = warmth * smoothstep(0.18, 0.55, lum);

                // Apply saturation (lowers color vibrancy cleanly during opponent's turn).
                rgb = lerp(float3(lum, lum, lum), rgb, _Saturation);

                // Apply overall brightness.
                rgb *= _Brightness;

                // Brighten the golden border rim during player's turn.
                float3 warmRimTint = float3(1.0, 0.91, 0.50);
                rgb += rimMask * warmRimTint * (_RimBoost * 0.48);

                // Subtle tactile crisp flash on immediate request press.
                rgb = lerp(rgb, rgb + float3(0.24, 0.22, 0.14), _PressFlash * (0.45 + 0.55 * rimMask));

                col.rgb = saturate(rgb);
                return col;
            }
            ENDCG
        }
    }
}
