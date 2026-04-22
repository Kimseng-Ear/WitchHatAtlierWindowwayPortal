Shader "Custom/MagicalDistortion"
{
    Properties
    {
        _DistortionTex ("Distortion Noise", 2D) = "bump" {}
        _DistortionStrength ("Noise Strength", Range(0, 1)) = 0.2
        _Speed ("Noise Speed", Float) = 1.0
        
        [Header(Fish Eye Lens)]
        _FishEyeStrength ("Fish Eye Bulge", Range(-1, 1)) = 0.22
        
        [Header(Chromatic Aberration)]
        _ChromaticAberration ("RGB Split Strength", Range(0, 0.1)) = 0.02
        
        _Color ("Overlay Color Bleed", Color) = (1,1,1,0.05)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+1" }
        GrabPass { "_GrabTempTex" }
        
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
                float4 vertex : SV_POSITION;
                float4 grabPos : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };

            sampler2D _GrabTempTex;
            sampler2D _DistortionTex;
            float _DistortionStrength;
            float _Speed;
            float _FishEyeStrength;
            float _ChromaticAberration;
            float4 _Color;

            v2f vert(appdata v) {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.grabPos = ComputeGrabScreenPos(o.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target {
                // 1. Calculate center distance for Lens effects
                // grabPos is in screen space (0 to w, 0 to w). We need normalized coordinates for math.
                float2 screenUV = i.grabPos.xy / i.grabPos.w;
                float2 centeredUV = screenUV - 0.5;
                float dist = length(centeredUV);

                // 2. Fish-Eye Barrel Distortion
                // Bulge the UVs based on distance from the center
                float barrelScale = 1.0 + _FishEyeStrength * (dist * dist);
                float2 barrelUV = centeredUV * barrelScale + 0.5;
                
                // Convert back to grabPos scale
                i.grabPos.xy = barrelUV * i.grabPos.w;

                // 3. Magical Noise Distortion Overlay
                float2 noiseUV = i.uv + _Time.y * _Speed;
                float4 noise = tex2D(_DistortionTex, noiseUV);
                float2 offset = (noise.rg * 2.0 - 1.0) * _DistortionStrength;
                
                // Combine lens warp with magical noise
                float2 finalGrabUV = (i.grabPos.xy / i.grabPos.w) + offset;

                // 4. Chromatic Aberration (RGB Split scales with distance from center)
                float caSplit = _ChromaticAberration * dist;
                
                float r = tex2D(_GrabTempTex, finalGrabUV + float2(caSplit, 0)).r;
                float g = tex2D(_GrabTempTex, finalGrabUV).g;
                float b = tex2D(_GrabTempTex, finalGrabUV - float2(caSplit, 0)).b;
                
                fixed4 col = fixed4(r, g, b, 1.0);

                // 5. Ambient Color Bleed
                col.rgb = lerp(col.rgb, _Color.rgb, _Color.a);
                
                return col;
            }
            ENDCG
        }
    }
}
