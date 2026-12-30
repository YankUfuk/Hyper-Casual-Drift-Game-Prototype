Shader "Hidden/Mask/BrushBlend"
{
    Properties{
        _MainTex ("CurrentMask", 2D) = "black" {}
        _BrushTex("Brush", 2D) = "white" {}
        _Center ("CenterUV", Vector) = (0.5,0.5,0,0)
        _Radius ("RadiusUV", Float) = 0.02
        _Strength("Strength", Float) = 1.0
        _Rotation("RotationRad", Float) = 0.0
    }
    SubShader{
        Tags{ "RenderType"="Opaque" "Queue"="Overlay" }
        Pass{
            ZTest Always Cull Off ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);  SAMPLER(sampler_MainTex);
            TEXTURE2D(_BrushTex); SAMPLER(sampler_BrushTex);

            float4 _Center;
            float _Radius, _Strength, _Rotation;

            struct Attributes {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings {
                float4 positionHCS : SV_POSITION;
                float2 uv          : TEXCOORD0;
            };

            Varyings Vert (Attributes v) {
                Varyings o;
                o.positionHCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                return o;
            }

            float2 Rotate2D(float2 p, float a){
                float s = sin(a), c = cos(a);
                return float2(c*p.x - s*p.y, s*p.x + c*p.y);
            }

            half4 Frag (Varyings i) : SV_Target
            {
                float cur = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).r;

                // map uv into brush space centered at _Center, scaled by _Radius
                float2 d = (i.uv - _Center.xy) / _Radius;
                d = Rotate2D(d, _Rotation);

                // sample brush (soft alpha)
                float2 buv = d * 0.5 + 0.5;
                float brushA = SAMPLE_TEXTURE2D(_BrushTex, sampler_BrushTex, buv).a;

                // clip outside brush quad
                brushA *= step(0, buv.x)*step(0, buv.y)*step(buv.x,1)*step(buv.y,1);

                float add = saturate(brushA * _Strength);
                float outV = max(cur, add);

                return half4(outV, outV, outV, 1);
            }
            ENDHLSL
        }
    }
}
