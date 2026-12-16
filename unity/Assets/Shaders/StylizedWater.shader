Shader "Untitled/Stylized Water"
{
    Properties
    {
        _Heights ("Terrain elevations", 2D) = "black" {}
        _MapSize ("Terrain size and samples", Vector) = (56,193,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Geometry+10" "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _Heights;
            float4 _MapSize;

            struct Varyings { float4 position : SV_POSITION; float2 surface : TEXCOORD0; };

            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                float3 p = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.surface = float2(-p.x, p.z);
                return o;
            }

            float randomValue(float2 p)
            {
                float3 q = frac(float3(p.xyx) * 0.1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float waveNoise(float2 p)
            {
                float2 id = floor(p), t = frac(p);
                t = t * t * (3.0 - 2.0 * t);
                return lerp(lerp(randomValue(id), randomValue(id + float2(1, 0)), t.x),
                            lerp(randomValue(id + float2(0, 1)), randomValue(id + 1.0), t.x), t.y);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.surface;
                float2 uv = p / _MapSize.x + 0.5;
                float d = max(0.0, 4.2 - tex2D(_Heights, (uv * (_MapSize.y - 1.0) + 0.5) / _MapSize.y).r * 8.4);
                float t = _Time.y;
                float current = waveNoise(p * 0.25 + float2(t * 0.06, 0));
                float ripple = sin(p.x * 0.8 + p.y * 3.85 + current * 5.5 - t * 1.25);
                float crosswave = sin(-p.x * 0.92 + p.y * 1.8 + current * 3.1 + t * 0.78);
                half3 color = lerp(half3(0.29,0.80,0.74), half3(0.09,0.49,0.60), smoothstep(0.12, 3.75, d));
                color = lerp(color, half3(0.063,0.365,0.522), smoothstep(19.0, 39.0, length(p * float2(0.94, 1))));
                color *= 0.96 + 0.08 * current + 0.012 * (ripple + crosswave);
                float wave = 0.5 + 0.5 * sin(d * 16.0 + t * 1.8 + ripple * 0.56 + crosswave * 0.4);
                float shore = (1 - smoothstep(0.04, 0.23, d)) * 0.7;
                float rings = smoothstep(0.82, 0.97, wave) * (1 - smoothstep(0.25, 1.32, d));
                rings *= 0.44 + 0.56 * smoothstep(-0.68, 0.7, crosswave);
                float shimmer = waveNoise(p * float2(0.63, 1.27) + float2(2.7, t * 0.19));
                float glint = smoothstep(0.78, 0.99, ripple) * smoothstep(0.57, 0.88, shimmer);
                color = lerp(color, half3(0.93,1,0.95), min(0.9, shore + rings * 0.62 + glint * 0.25));
                #ifndef UNITY_COLORSPACE_GAMMA
                color = GammaToLinearSpace(color);
                #endif
                return half4(color, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
