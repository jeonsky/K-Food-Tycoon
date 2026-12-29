// 로우폴리 전용 셰이더. 모델의 버텍스 컬러를 그대로 쓰고, 그늘을 부드럽게 눌러 장난감 같은 느낌을 낸다. (Built-in 파이프라인)
Shader "KFood/LowPoly"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        _Wrap ("Soft Shade", Range(0,1)) = 0.35
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Soft vertex:vert fullforwardshadows addshadow
        #pragma target 3.0

        fixed4 _Tint;
        half _Wrap;

        struct Input { float4 vcol; };

        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.vcol = v.color;
        }

        void surf (Input IN, inout SurfaceOutput o)
        {
            half3 c = IN.vcol.rgb;
            #ifndef UNITY_COLORSPACE_GAMMA
            c = GammaToLinearSpace(c);
            #endif
            o.Albedo = c * _Tint.rgb;
            o.Alpha = 1;
        }

        half4 LightingSoft (SurfaceOutput s, half3 lightDir, half atten)
        {
            half d = dot(s.Normal, lightDir);
            half soft = d * 0.5 + 0.5;
            half ndl = lerp(saturate(d), soft * soft, _Wrap);
            half4 c;
            c.rgb = s.Albedo * _LightColor0.rgb * ndl * atten;
            c.a = s.Alpha;
            return c;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
