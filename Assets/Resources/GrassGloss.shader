Shader "Custom/GrassGloss" {
    Properties {
        _Color ("Màu đậm", Color) = (0.14, 0.42, 0.10, 1)
        _Color2 ("Màu sáng", Color) = (0.42, 0.72, 0.20, 1)
        _Gloss ("Độ bóng", Range(0,1)) = 0.35
        _Wind ("Gió", Range(0,0.5)) = 0
    }
    SubShader {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert addshadow
        #pragma multi_compile_instancing
        #pragma target 3.0
        fixed4 _Color, _Color2; half _Gloss, _Wind;
        struct Input { float3 worldPos; };
        void vert(inout appdata_full v) {
            float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
            float sway = sin(_Time.y * 2 + w.x * 0.7 + w.z * 0.5) * _Wind * saturate(v.vertex.y + 0.5);
            v.vertex.xyz += mul((float3x3)unity_WorldToObject, float3(sway, 0, 0));
        }
        float hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
        float noise(float2 p) {
            float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
            return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
        }
        void surf(Input IN, inout SurfaceOutputStandard o) {
            float2 p = IN.worldPos.xz;
            float n = noise(p * 0.08) * 0.6 + noise(p * 0.7) * 0.3 + noise(p * 4) * 0.1;
            o.Albedo = lerp(_Color.rgb, _Color2.rgb, n);
            o.Smoothness = _Gloss * n;
            o.Metallic = 0;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
