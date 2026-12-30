// 로우폴리 전용 셰이더. 모델의 버텍스 컬러를 그대로 쓰고, 그늘을 부드럽게 눌러 장난감 같은 느낌을 낸다. (Built-in 파이프라인)
Shader "KFood/LowPoly"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        _Wrap ("Soft Shade", Range(0,1)) = 0.35
        _Rim ("Rim Light", Range(0,1)) = 0
        _Gloss ("Vinyl Gloss", Range(0,1)) = 0
        _World ("Wet and Snow", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Soft vertex:vert fullforwardshadows addshadow
        #pragma target 3.0

        fixed4 _Tint;
        half _Wrap, _Rim, _World, _Gloss;
        half _KFGlow, _KFWet, _KFSnow;      // Atmosphere.cs가 매 프레임 넣어 준다

        struct Input { float4 vcol; float3 worldPos; float3 worldNormal; float3 viewDir; };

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
            // 가게 바닥(지붕이 열린 부분)은 비와 눈을 맞지 않는다
            half outside = _World * saturate(step(5.32, abs(IN.worldPos.x)) + step(4.32, abs(IN.worldPos.z)) + step(3.45, IN.worldPos.y));
            half up = smoothstep(0.45, 0.8, IN.worldNormal.y);
            c *= lerp(1, 0.68, _KFWet * outside * (0.45 + 0.55 * up));
            c = lerp(c, half3(0.90, 0.94, 1.0), _KFSnow * outside * up * 0.92);
            o.Albedo = c * _Tint.rgb;
            // 버텍스 알파 0 = 밤에 켜지는 면. 어두운 색(창문)은 노란 불빛으로, 밝은 색(등·간판)은 제 색 그대로 빛난다
            half lum = dot(c, half3(0.3, 0.6, 0.1));
            half hi = max(c.r, max(c.g, c.b)), sat = (hi - min(c.r, min(c.g, c.b))) / max(hi, 0.001);
            half window = (1 - smoothstep(0.30, 0.42, lum)) * (1 - smoothstep(0.52, 0.72, sat));      // 어둡고 색이 옅으면 창문
            half3 lit = lerp(c * 0.95, half3(1.0, 0.60, 0.22), window);
            half rim = pow(1 - saturate(dot(normalize(IN.viewDir), normalize(IN.worldNormal))), 3) * _Rim;
            o.Emission = lit * (1 - IN.vcol.a) * _KFGlow + c * rim * (1 - 0.6 * _KFGlow);
            o.Alpha = 1;
        }

        half4 LightingSoft (SurfaceOutput s, half3 lightDir, half3 viewDir, half atten)
        {
            half d = dot(s.Normal, lightDir);
            half soft = d * 0.5 + 0.5;
            half ndl = lerp(saturate(d), soft * soft, _Wrap);
            half4 c;
            c.rgb = s.Albedo * _LightColor0.rgb * ndl * atten;
            // 비닐 장난감 같은 넓고 은은한 광택
            half h = saturate(dot(s.Normal, normalize(lightDir + viewDir)));
            c.rgb += _LightColor0.rgb * atten * _Gloss * (pow(h, 14) * 0.16 + pow(h, 90) * 0.30) * saturate(d * 3);
            c.a = s.Alpha;
            return c;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
