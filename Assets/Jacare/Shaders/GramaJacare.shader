// Capim 3D para URP: folhas de verdade (malha), balanço com o vento,
// cor variando por manchas, luz atravessando a folha e sombra do sol.
Shader "Jacare/Grama"
{
    Properties
    {
        _CorBase ("Cor da base", Color) = (0.10, 0.16, 0.05, 1)
        _CorPonta ("Cor da ponta", Color) = (0.46, 0.56, 0.20, 1)
        _CorSeca ("Cor seca (manchas)", Color) = (0.62, 0.55, 0.30, 1)
        _QuantidadeSeca ("Quantidade de manchas secas", Range(0, 1)) = 0.35
        _EscalaManchas ("Tamanho das manchas (m)", Float) = 22
        _Translucidez ("Luz atravessando a folha", Range(0, 2)) = 0.8
        _VentoForca ("Força do vento", Range(0, 1)) = 0.18
        _VentoVelocidade ("Velocidade do vento", Range(0, 5)) = 1.4
        _VentoDirecao ("Direção do vento (X,Z)", Vector) = (1, 0, 0.4, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _CorBase;
            half4 _CorPonta;
            half4 _CorSeca;
            float _QuantidadeSeca;
            float _EscalaManchas;
            float _Translucidez;
            float _VentoForca;
            float _VentoVelocidade;
            float4 _VentoDirecao;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS   : NORMAL;
            float4 color      : COLOR;   // r = altura na folha (0 base, 1 ponta), g = variação, b = rigidez
            float2 uv         : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        float Ruido(float2 p)
        {
            float2 i = floor(p), f = frac(p);
            float a = frac(sin(dot(i, float2(127.1, 311.7))) * 43758.5453);
            float b = frac(sin(dot(i + float2(1, 0), float2(127.1, 311.7))) * 43758.5453);
            float c = frac(sin(dot(i + float2(0, 1), float2(127.1, 311.7))) * 43758.5453);
            float d = frac(sin(dot(i + float2(1, 1), float2(127.1, 311.7))) * 43758.5453);
            float2 u = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
        }

        float3 Vento(float3 posWS, float altura, float rigidez, float metros)
        {
            float2 dir = normalize(_VentoDirecao.xz + 1e-4);
            float t = _Time.y * _VentoVelocidade;
            float fase = dot(posWS.xz, dir) * 0.35;
            float rajada = Ruido(posWS.xz * 0.06 - dir * t * 0.6);
            float balanco = sin(t * 1.7 + fase) * 0.5 + sin(t * 3.1 + fase * 2.3 + posWS.x) * 0.2;
            float forca = _VentoForca * (0.35 + rajada * 1.3) * altura * altura * (1.0 - rigidez * 0.6) * clamp(metros * 1.6, 0.25, 1.6);
            float3 desloca = float3(dir.x, 0, dir.y) * (balanco + rajada * 0.8) * forca;
            desloca.y = -length(desloca.xz) * 0.35;
            return desloca;
        }

        float3 PosicaoMundo(Attributes v)
        {
            float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
            return posWS + Vento(posWS, v.color.r, v.color.b, v.positionOS.y);
        }
        ENDHLSL

        Pass
        {
            Name "Grama"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float4 dados      : TEXCOORD2; // x altura, y variação, z uv.x, w fog
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                float3 posWS = PosicaoMundo(v);
                o.positionWS = posWS;
                o.positionCS = TransformWorldToHClip(posWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.dados = float4(v.color.r, v.color.g, v.uv.x, ComputeFogFactor(o.positionCS.z));
                return o;
            }

            half4 frag(Varyings i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float altura = i.dados.x;
                float3 n = normalize(i.normalWS);
                n = IS_FRONT_VFACE(face, true, false) ? n : float3(-n.x, n.y, -n.z);

                // Cor: base escura -> ponta clara, variação por folha e manchas secas no campo
                half3 cor = lerp(_CorBase.rgb, _CorPonta.rgb, pow(saturate(altura), 0.7));
                cor *= 0.78 + 0.44 * i.dados.y;
                float mancha = Ruido(i.positionWS.xz / max(_EscalaManchas, 0.1)) * 0.65 + Ruido(i.positionWS.xz / max(_EscalaManchas, 0.1) * 3.1) * 0.35;
                float seca = smoothstep(1.0 - _QuantidadeSeca, 1.0 - _QuantidadeSeca + 0.25, mancha) * smoothstep(0.15, 0.8, altura);
                cor = lerp(cor, _CorSeca.rgb * (0.85 + 0.3 * i.dados.y), seca);
                // nervura central um pouco mais clara
                cor *= 0.9 + 0.12 * (1.0 - abs(i.dados.z * 2.0 - 1.0));

                Light sol = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float sombra = sol.shadowAttenuation * sol.distanceAttenuation;
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                float nl = saturate((dot(n, sol.direction) + 0.45) / 1.45);
                float atravessa = pow(saturate(dot(v, -sol.direction)), 3.0) * _Translucidez * (0.3 + 0.7 * altura);
                float oclusao = lerp(0.35, 1.0, saturate(altura * 1.4));

                half3 ambiente = SampleSH(lerp(n, float3(0, 1, 0), 0.5)) * oclusao;
                half3 direta = sol.color * (nl + atravessa * half3(0.9, 1.0, 0.55)) * sombra * oclusao;
                float3 h = normalize(sol.direction + v);
                half brilho = pow(saturate(dot(n, h)), 40.0) * 0.12 * sombra * altura;

                half3 final = cor * (ambiente + direta) + sol.color * brilho;
                final = MixFog(final, i.dados.w);
                return half4(final, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Off

            HLSLPROGRAM
            #pragma vertex vertProf
            #pragma fragment fragProf
            #pragma multi_compile_instancing

            struct VaryingsProf
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            VaryingsProf vertProf(Attributes v)
            {
                VaryingsProf o = (VaryingsProf)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.positionCS = TransformWorldToHClip(PosicaoMundo(v));
                return o;
            }

            half fragProf(VaryingsProf i) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Off

            HLSLPROGRAM
            #pragma vertex vertNorm
            #pragma fragment fragNorm
            #pragma multi_compile_instancing

            struct VaryingsNorm
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            VaryingsNorm vertNorm(Attributes v)
            {
                VaryingsNorm o = (VaryingsNorm)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.positionCS = TransformWorldToHClip(PosicaoMundo(v));
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 fragNorm(VaryingsNorm i) : SV_Target
            {
                return half4(normalize(i.normalWS), 0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
