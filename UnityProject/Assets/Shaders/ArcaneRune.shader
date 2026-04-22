Shader "Custom/ArcaneRune"
{
    Properties
    {
        _MainTex ("Rune Texture", 2D) = "white" {}
        _GlowColor ("Glow Color", Color) = (1, 0.5, 0, 1)
        _RotationSpeed ("Rotation Speed", Float) = 2.0
        _PulseSpeed ("Pulse Speed", Float) = 1.0
        _EmissionIntensity ("Emission Intensity", Float) = 2.0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        LOD 100
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct v2f {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
                float4 color : COLOR;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _GlowColor;
            float _RotationSpeed;
            float _PulseSpeed;
            float _EmissionIntensity;

            v2f vert (appdata v) {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target {
                // Centered Polar UVs
                float2 centeredUV = i.uv - 0.5;
                float dist = length(centeredUV) * 2.0;
                
                // Rotations per Ring (Simulation)
                float angle = _Time.y * _RotationSpeed;
                float s = sin(angle);
                float c = cos(angle);
                float2 rotUV = float2(centeredUV.x * c - centeredUV.y * s, centeredUV.x * s + centeredUV.y * c) + 0.5;
                
                // Texture Sample
                fixed4 tex = tex2D(_MainTex, rotUV);
                
                // Concentric Ring Clipping
                float ring1 = smoothstep(0.8, 0.85, dist) - smoothstep(0.9, 0.95, dist);
                float ring2 = smoothstep(0.4, 0.45, dist) - smoothstep(0.5, 0.55, dist);
                
                // Pulsing
                float pulse = 1.0 + sin(_Time.y * _PulseSpeed) * 0.1;
                
                fixed4 finalCol = tex * _GlowColor * _EmissionIntensity;
                finalCol.rgb += (ring1 + ring2) * _GlowColor.rgb * 0.5;
                finalCol *= pulse;
                
                // Fade edges
                float alpha = saturate(1.0 - dist);
                finalCol *= alpha;

                return finalCol;
            }
            ENDCG
        }
    }
}
