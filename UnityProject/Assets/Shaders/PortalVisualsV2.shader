Shader "Custom/PortalVisualsV2"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _DimensionColor ("Dimension Color", Color) = (1,1,1,1)
        _Distortion ("Distortion Strength", Range(0, 5)) = 0
        _Flicker ("Flicker Speed", Range(0, 20)) = 0
        _WaveFreq ("Wave Frequency", Range(0, 50)) = 10
        _MaskRadius ("Mask Radius", Range(0, 1)) = 0.0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        LOD 100
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _DimensionColor;
            float _Distortion;
            float _Flicker;
            float _WaveFreq;
            float _MaskRadius;

            v2f vert (appdata v) {
                v2f o;
                // Add wave distortion for Time dimension
                float wave = sin(_Time.y * _WaveFreq + v.vertex.y * 10.0) * _Distortion * 0.05;
                v.vertex.x += wave;
                
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target {
                // Swirl effect
                float2 centeredUV = i.uv - 0.5;
                float angle = _Time.y * 2.0;
                float s = sin(angle);
                float c = cos(angle);
                float2 rotatedUV = float2(centeredUV.x * c - centeredUV.y * s, centeredUV.x * s + centeredUV.y * c) + 0.5;
                
                fixed4 col = tex2D(_MainTex, rotatedUV) * _DimensionColor;
                
                // Noise / Glitch for Chaos
                float glitch = sin(_Time.w * 50.0) * _Distortion;
                col.rgb += glitch * 0.1;

                // Flicker for low stability
                float f = step(0.1, sin(_Time.y * _Flicker));
                col.a *= f;

                // Circular Expanding Mask (The "Tear")
                float distToCenter = length(i.uv - 0.5);
                if (distToCenter > _MaskRadius) {
                    col.a = 0.0; // Hide pixel if outside the mask radius
                }

                return col;
            }
            ENDCG
        }
    }
}
