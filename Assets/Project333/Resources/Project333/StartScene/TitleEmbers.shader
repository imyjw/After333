Shader "Project333/UI/TitleEmbers"
{
    Properties
    {
        [PerRendererData] _MainTex ("Logo", 2D) = "white" {}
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
            #pragma target 2.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;

            struct Output
            {
                float4 position : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                half2 pulse : TEXCOORD1;
            };

            Output vert(appdata_full v)
            {
                Output o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.texcoord.xy;
                // One five-second cycle. Evaluate just at the vertices of the UI quad.
                o.pulse = 0.5 + 0.5 * sin(_Time.y * 1.256637 + float2(0, -1.1));
                return o;
            }

            fixed4 frag(Output i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                half blue = saturate((c.b - c.r) * 1.6) * (1 - smoothstep(.32, .45, i.uv.x));
                half lava = saturate((c.r - c.b) * 1.6) * smoothstep(.2, .85, c.r);
                lava *= 1 - smoothstep(.085, .17, abs(i.uv.x - .515));
                c.rgb += half3(.05, .14, .22) * blue * i.pulse.x;
                c.rgb += half3(.22, .17, .045) * lava * i.pulse.y;
                return c * i.color;
            }
            ENDCG
        }
    }
}
