Shader "Untitled/Island Colors"
{
    Properties
    {
        _Wind ("Wind", Float) = 0
        _DetailTex ("Terrain brushwork", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf Lambert vertex:vert addshadow
        #pragma multi_compile_local _ _TERRAIN_DETAIL

        float _Wind;
        sampler2D _DetailTex;

        struct Input { float4 tint; float3 worldPos; };

        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.tint = v.color;
            float phase = _Time.y * 1.55 + v.texcoord1.y;
            v.vertex.x += sin(phase) * v.texcoord1.x * _Wind;
            v.vertex.z += cos(phase * 0.73) * v.texcoord1.x * _Wind * 0.25;
        }

        void surf(Input i, inout SurfaceOutput o)
        {
            o.Albedo = i.tint.rgb;
            #if defined(_TERRAIN_DETAIL)
            float3 detail = tex2D(_DetailTex, float2(-i.worldPos.x, i.worldPos.z) / 56.0 + 0.5).rgb;
            float3 slate = tex2D(_DetailTex, float2(i.worldPos.x + i.worldPos.z * 0.26, i.worldPos.y - i.worldPos.z * 0.36) / 29.0 + 0.5).rgb;
            float ripples = sin(i.worldPos.z * 19.0 + i.worldPos.x * 6.0 + detail.g * 3.7);
            float sand = 0.92 + detail.g * 0.17 + ripples * 0.034;
            float3 meadow = lerp(float3(0.68,0.76,0.73), float3(1.25,1.19,1.02), smoothstep(0.19,0.84,detail.r));
            float grass = smoothstep(0.43, 1.19, i.worldPos.y);
            float flecks = 0.66 + smoothstep(0.20,0.83,slate.b) * 0.69;
            o.Albedo *= lerp(lerp(sand.xxx, meadow, grass), flecks.xxx, i.tint.a);
            #endif
            o.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
