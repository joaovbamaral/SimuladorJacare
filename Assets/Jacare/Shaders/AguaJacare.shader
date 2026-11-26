// Água do lago/pântano para URP: ondas, refração, cor pela profundidade,
// reflexo do céu/ambiente, brilho do sol e espuma na margem.
Shader "Jacare/Agua"
{
    Properties
    {
        _CorRasa ("Cor rasa", Color) = (0.28, 0.42, 0.30, 1)
        _CorFunda ("Cor funda", Color) = (0.04, 0.11, 0.09, 1)
        _ProfundidadeCor ("Profundidade da cor (m)", Float) = 3.5
        _Turbidez ("Turbidez (barro)", Range(0, 2)) = 0.9
        _Refracao ("Refração", Range(0, 0.1)) = 0.025
        _AlturaOnda ("Altura das ondas", Range(0, 0.5)) = 0.06
        _VelocidadeOnda ("Velocidade das ondas", Range(0, 3)) = 0.8
        _Detalhe ("Força das marolas", Range(0, 2)) = 1
        _Reflexo ("Força do reflexo", Range(0, 1)) = 0.85
        _Brilho ("Brilho do sol", Range(0, 5)) = 2
        _Espuma ("Espuma na margem", Range(0, 2)) = 0.7
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Agua"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CorRasa;
                half4 _CorFunda;
                float _ProfundidadeCor;
                float _Turbidez;
                float _Refracao;
                float _AlturaOnda;
                float _VelocidadeOnda;
                float _Detalhe;
                float _Reflexo;
                float _Brilho;
                float _Espuma;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float  fogFactor  : TEXCOORD2;
                float  viewZ      : TEXCOORD3;
            };

            void Onda(float2 p, float2 dir, float freq, float amp, float vel, float t, inout float h, inout float2 d)
            {
                float f = dot(dir, p) * freq + t * vel;
                h += sin(f) * amp;
                d += dir * (cos(f) * amp * freq);
            }

            void OndasGrandes(float2 p, float t, out float h, out float2 d)
            {
                h = 0; d = 0;
                Onda(p, normalize(float2(1.0, 0.3)),  0.35, 1.00 * _AlturaOnda, 1.1, t, h, d);
                Onda(p, normalize(float2(-0.4, 1.0)), 0.55, 0.60 * _AlturaOnda, 1.5, t, h, d);
                Onda(p, normalize(float2(0.7, -0.8)), 0.90, 0.35 * _AlturaOnda, 2.1, t, h, d);
            }

            float3 Marolas(float2 p, float t)
            {
                float h = 0; float2 d = 0;
                Onda(p, normalize(float2(0.9, 0.4)),   2.7, 0.020, 2.3, t, h, d);
                Onda(p, normalize(float2(-0.6, 0.8)),  3.9, 0.015, 2.9, t, h, d);
                Onda(p, normalize(float2(0.2, -1.0)),  5.3, 0.010, 3.7, t, h, d);
                Onda(p, normalize(float2(-0.95, -0.3)), 7.7, 0.007, 4.3, t, h, d);
                Onda(p, normalize(float2(0.5, 0.85)), 11.3, 0.004, 5.1, t, h, d);
                return float3(-d.x, 0, -d.y) * _Detalhe;
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                float h; float2 d;
                OndasGrandes(ws.xz, _Time.y * _VelocidadeOnda, h, d);
                ws.y += h;
                o.positionWS = ws;
                o.normalWS = normalize(float3(-d.x, 1, -d.y));
                o.positionCS = TransformWorldToHClip(ws);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                o.viewZ = -TransformWorldToView(ws).z;
                return o;
            }

            half4 frag(Varyings i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float t = _Time.y * _VelocidadeOnda;
                float3 n = normalize(i.normalWS + Marolas(i.positionWS.xz, t));
                bool deCima = IS_FRONT_VFACE(face, true, false);
                if (!deCima) n = -n;

                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float2 suv = GetNormalizedScreenSpaceUV(i.positionCS);

                // Espessura da água atrás deste pixel
                float cenaZ = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                float espessura = max(0, cenaZ - i.viewZ);

                // Refração (distorce o fundo)
                float2 uvR = suv + n.xz * _Refracao * saturate(espessura);
                float cenaZR = LinearEyeDepth(SampleSceneDepth(uvR), _ZBufferParams);
                if (cenaZR < i.viewZ) uvR = suv;
                else espessura = cenaZR - i.viewZ;
                half3 fundo = SampleSceneColor(uvR);

                // Luz
                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light sol = GetMainLight(shadowCoord);
                half sombra = lerp(0.55, 1.0, sol.shadowAttenuation);
                half3 ambiente = SampleSH(float3(0, 1, 0));
                half3 luz = ambiente + sol.color * saturate(dot(float3(0, 1, 0), sol.direction)) * 0.6 * sombra;

                // Cor pela profundidade + barro
                float k = saturate(espessura / _ProfundidadeCor);
                half3 corAgua = lerp(_CorRasa.rgb, _CorFunda.rgb, k) * luz;
                float visivel = exp(-espessura * (0.25 + _Turbidez * 1.5));
                half3 cor = lerp(corAgua, fundo * lerp(half3(1, 1, 1), _CorRasa.rgb * 2.2, 0.5), visivel);

                // Reflexo com Fresnel
                float ndv = saturate(dot(n, V));
                float fresnel = 0.02 + 0.98 * pow(1.0 - ndv, 5.0);
                float3 R = reflect(-V, n);
                half3 reflexo = GlossyEnvironmentReflection(R, 0.04h, 1.0h);
                if (deCima) cor = lerp(cor, reflexo, saturate(fresnel * 1.2 + 0.05) * _Reflexo);

                // Brilho do sol
                float3 H = normalize(sol.direction + V);
                float nh = saturate(dot(n, H));
                float spec = (pow(nh, 600.0) * 6.0 + pow(nh, 80.0) * 0.25) * _Brilho * sol.shadowAttenuation;
                if (deCima) cor += sol.color * spec;

                // Espuma na margem
                float2 pw = i.positionWS.xz;
                float ruido = sin(pw.x * 3.1 + t * 1.3) * sin(pw.y * 2.7 - t * 1.1) * 0.5 + 0.5;
                ruido *= sin(pw.x * 7.3 - pw.y * 5.1 + t * 2.0) * 0.25 + 0.75;
                float espuma = saturate(1.0 - espessura / (0.25 + ruido * 0.35)) * _Espuma;
                espuma *= step(0.35, ruido + (1.0 - saturate(espessura * 4.0)));
                cor = lerp(cor, luz * half3(0.9, 0.92, 0.85), saturate(espuma) * 0.75);

                cor = MixFog(cor, i.fogFactor);
                float alpha = saturate(espessura * 3.0);
                if (!deCima) alpha = 0.85;
                return half4(cor, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
