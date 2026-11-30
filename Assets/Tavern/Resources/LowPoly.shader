// Flat-shaded low-poly look: per-vertex colour (baked by MeshKit) x _Color tint,
// soft wrap lighting, real-time shadows and fog. Kept in Resources so it is always in the build.
Shader "Tavern/LowPoly"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _Emission ("Emission", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 150
        Cull Off

        CGPROGRAM
        #pragma surface surf Wrap addshadow fullforwardshadows
        #pragma target 3.0
        #pragma multi_compile_instancing

        UNITY_INSTANCING_BUFFER_START(Props)
            UNITY_DEFINE_INSTANCED_PROP(fixed4, _Color)
            UNITY_DEFINE_INSTANCED_PROP(half, _Emission)
        UNITY_INSTANCING_BUFFER_END(Props)

        // soft "wrap" diffuse: light bends a little around edges, so shaded sides aren't flat and dead
        half4 LightingWrap (SurfaceOutput s, half3 lightDir, half atten)
        {
            half ndl = dot(s.Normal, lightDir);
            half diff = saturate((ndl + 0.4) / 1.4);
            half4 c;
            c.rgb = s.Albedo * _LightColor0.rgb * (diff * atten);
            c.a = s.Alpha;
            return c;
        }

        struct Input
        {
            float4 color : COLOR;
        };

        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed4 tint = UNITY_ACCESS_INSTANCED_PROP(Props, _Color);
            half em = UNITY_ACCESS_INSTANCED_PROP(Props, _Emission);
            fixed3 c = IN.color.rgb * tint.rgb;
            o.Albedo = c;
            o.Emission = c * em;
            o.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
