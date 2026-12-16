Shader "Untitled/Island Colors"
{
    Properties { _Wind ("Wind", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf Lambert vertex:vert addshadow

        float _Wind;

        struct Input { float4 tint; };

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
            o.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
