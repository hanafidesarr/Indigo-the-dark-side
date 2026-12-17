Shader "Custom/Karthulia Foliage Cutout"
{
    Properties
    {
        _Color ("Main Color", Color) = (1,1,1,1)
        _MainTex ("Base (RGB) Trans (A)", 2D) = "white" {}
        _Cutoff ("Alpha Cutoff", Range(0,1)) = 0.35
        _LightBoost ("Flashlight / Light Boost", Range(1.0, 5.0)) = 2.4
    }

    SubShader
    {
        Tags { "Queue"="AlphaTest" "IgnoreProjector"="True" "RenderType"="TransparentCutout" }
        LOD 200
        Cull Off

        CGPROGRAM
        #pragma surface surf FoliageWrap alphatest:_Cutoff noshadow noforwardadd
        #pragma multi_compile_instancing
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _Color;
        half _LightBoost;

        struct Input
        {
            float2 uv_MainTex;
        };

        // Pencahayaan khusus dedaunan 2-sisi:
        // Menggunakan abs(NdotL) + wrap + _LightBoost agar daun hijau alami saat disorot senter (0 beban FPS tambahan)
        inline fixed4 LightingFoliageWrap(SurfaceOutput s, half3 lightDir, half atten)
        {
            half ndotl = abs(dot(s.Normal, lightDir));
            half wrap = saturate(ndotl * 0.65h + 0.35h);
            fixed4 c;
            c.rgb = s.Albedo * _LightColor0.rgb * (wrap * atten * _LightBoost);
            c.a = s.Alpha;
            return c;
        }

        void surf(Input IN, inout SurfaceOutput o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb;
            o.Alpha = c.a;
        }
        ENDCG
    }

    Fallback "Legacy Shaders/Transparent/Cutout/Diffuse"
}
