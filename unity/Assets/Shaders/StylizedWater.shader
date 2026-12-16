Shader "Untitled/Stylized Water"
{
    Properties
    {
        _Heights ("Terrain elevations", 2D) = "black" {}
        _MapSize ("Terrain size and samples", Vector) = (56,193,0,0)
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest+10" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"

            sampler2D _Heights;
            float4 _MapSize;

            struct Varyings
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                SHADOW_COORDS(1)
            };

            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                TRANSFER_SHADOW(o);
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
                float2 p = float2(-i.world.x, i.world.z);
                float2 uv = p / _MapSize.x + 0.5;
                float d = max(0.0, 4.2 - tex2D(_Heights, (uv * (_MapSize.y - 1.0) + 0.5) / _MapSize.y).r * 8.4);
                float t = _Time.y;
                float current = waveNoise(p * 0.31 + float2(t * 0.07, -t * 0.05));
                float chop = waveNoise(float2(p.x + p.y * 0.29, p.y) * float2(1.26, 2.9) + current * 1.9 + float2(-t * 0.22, t * 0.63));
                float caps = waveNoise(float2(p.x - p.y * 0.31, p.y) * float2(2.1, 3.8) + float2(t * 0.17, -t * 0.29));
                float gleam = waveNoise(p * 0.56 + float2(-t * 0.13, t * 0.21));
                half3 color = lerp(half3(0.35,0.83,0.74), half3(0.085,0.54,0.59), smoothstep(0.12, 2.8, d));
                float offshore = smoothstep(0.95, 3.85, d) * smoothstep(14.0, 32.0, length(p));
                color = lerp(color, half3(0.055,0.225,0.31), offshore);
                color *= 0.85 + 0.19 * current + 0.13 * chop;
                float foam = (1 - smoothstep(0.035, 0.27 + current * 0.14, d)) * (0.34 + 0.34 * chop);
                float glint = smoothstep(0.64, 0.9, chop) * smoothstep(0.35, 0.82, caps * 0.65 + gleam * 0.35);
                float caustics = smoothstep(0.48, 0.61, caps) * (1 - smoothstep(0.61, 0.68, caps)) * (1 - smoothstep(0.2, 2.1, d));
                color = lerp(color, half3(0.82,0.96,0.95), saturate(foam + glint * (0.47 + offshore * 0.24) + caustics * 0.12));
                #ifndef UNITY_COLORSPACE_GAMMA
                color = GammaToLinearSpace(color);
                #endif
                UNITY_LIGHT_ATTENUATION(light, i, i.world);
                color *= lerp(0.52, 1.0, light);
                return half4(color, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
