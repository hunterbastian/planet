Shader "Untitled/Leaf Canopy"
{
    Properties
    {
        _MainTex ("Leaves", 2D) = "white" {}
        _Cutoff ("Cutoff", Range(0,1)) = 0.44
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf Lambert alphatest:_Cutoff addshadow vertex:vert

        sampler2D _MainTex;
        struct Input { float2 uv_MainTex; float4 tint; };

        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.tint = v.color;
            float phase = _Time.y * 1.6 + v.texcoord1.y;
            v.vertex.x += sin(phase) * v.texcoord1.x;
            v.vertex.z += cos(phase * 0.83) * v.texcoord1.x * 0.55;
        }

        void surf(Input i, inout SurfaceOutput o)
        {
            fixed4 leaf = tex2D(_MainTex, i.uv_MainTex);
            o.Albedo = i.tint.rgb * leaf.rgb;
            o.Alpha = leaf.a;
        }
        ENDCG
    }
    Fallback Off
}
