// PieceCopies.shader - Building pieces whose places lie in a buffer on the graphics card (REN-22). Written for this mod.
Shader "KyPAN/PieceCopies"
{
    Properties
    {
        _Color ("Colour", Color) = (1,1,1,1)
        _MainTex ("Colours", 2D) = "white" {}
        _BumpMap ("Bumps", 2D) = "bump" {}
        _MetallicGlossMap ("Metal and shine", 2D) = "white" {}
        _EmissionMap ("Glow", 2D) = "black" {}
        _EmissionColor ("Glow colour", Color) = (0,0,0,1)
        _Metallic ("Metal", Range(0,1)) = 0
        _Glossiness ("Shine", Range(0,1)) = 0
        _Cutoff ("Holes below", Range(0,1)) = 0.5
        [Toggle(_ALPHATEST_ON)] _Holes ("Has holes", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Hidden sides", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull [_Cull]

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma multi_compile_instancing
        #pragma instancing_options procedural:place assumeuniformscaling
        #pragma multi_compile_local _ _ALPHATEST_ON
        #pragma multi_compile_local _ _METALLICGLOSSMAP
        #pragma target 4.5

        sampler2D _MainTex, _BumpMap, _MetallicGlossMap, _EmissionMap;
        fixed4 _Color, _EmissionColor;
        half _Metallic, _Glossiness, _Cutoff;

        struct Input
        {
            float2 uv_MainTex;
        };

        #ifdef UNITY_PROCEDURAL_INSTANCING_ENABLED
        StructuredBuffer<float4x4> _Places;
        StructuredBuffer<uint> _Seen;
        #endif

        float4x4 inverted(float4x4 m)
        {
            float3x3 a = (float3x3)m;
            float3 r0 = cross(a[1], a[2]);
            float3 r1 = cross(a[2], a[0]);
            float3 r2 = cross(a[0], a[1]);
            float3x3 b = transpose(float3x3(r0, r1, r2)) / dot(a[0], r0);
            float3 t = -mul(b, float3(m[0][3], m[1][3], m[2][3]));
            return float4x4(float4(b[0], t.x), float4(b[1], t.y), float4(b[2], t.z), float4(0, 0, 0, 1));
        }

        void place()
        {
            #ifdef UNITY_PROCEDURAL_INSTANCING_ENABLED
            unity_ObjectToWorld = _Places[_Seen[unity_InstanceID]];
            unity_WorldToObject = inverted(unity_ObjectToWorld);
            #endif
        }

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            #ifdef _ALPHATEST_ON
            clip(c.a - _Cutoff);
            #endif
            o.Albedo = c.rgb;
            o.Normal = UnpackNormal(tex2D(_BumpMap, IN.uv_MainTex));
            #ifdef _METALLICGLOSSMAP
            fixed4 metal = tex2D(_MetallicGlossMap, IN.uv_MainTex);
            o.Metallic = metal.r;
            o.Smoothness = metal.a * _Glossiness;
            #else
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            #endif
            o.Emission = tex2D(_EmissionMap, IN.uv_MainTex).rgb * _EmissionColor.rgb;
            o.Alpha = c.a;
        }
        ENDCG
    }
}
