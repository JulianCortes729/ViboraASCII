// La pantalla CRT: procesa la imagen terminada del juego. Lo corre el Full Screen Pass de
// Assets/Settings/Renderer2D.asset con el material Assets/Settings/CrtScreen.mat.
// Las reglas y los valores estan en docs/specs/pantalla-crt.md.
Shader "Vibora/CrtScreen"
{
    Properties
    {
        [Header(Efecto CRT)]
        [ToggleUI] _CrtOn ("Efecto CRT", Float) = 1
        _Intensity ("Intensidad general", Range(0, 1)) = 1

        [Header(Curvatura)]
        [Toggle(_CURVATURE_ON)] _CurvatureOn ("Prendida", Float) = 1
        _Curvature ("Curvatura", Range(0, 0.1)) = 0.035

        [Header(Lineas de barrido)]
        [Toggle(_SCANLINES_ON)] _ScanlinesOn ("Prendidas", Float) = 1
        _ScanlineIntensity ("Intensidad", Range(0, 0.7)) = 0.4
        // Conviene un multiplo de 27: asi cada fila de texto lleva las mismas lineas.
        [IntRange] _ScanlineCount ("Cantidad (multiplo de 27)", Range(135, 540)) = 270

        [Header(Vineta)]
        [Toggle(_VIGNETTE_ON)] _VignetteOn ("Prendida", Float) = 1
        _VignetteIntensity ("Luz perdida en la esquina", Range(0, 0.8)) = 0.4

        [Header(Halo)]
        [Toggle(_GLOW_ON)] _GlowOn ("Prendido", Float) = 1
        _GlowIntensity ("Intensidad", Range(0, 1)) = 0.4
        _GlowRadius ("Radio (pixeles a 1080p)", Range(1, 8)) = 4

        [Header(Aberracion cromatica)]
        [Toggle(_ABERRATION_ON)] _AberrationOn ("Prendida", Float) = 1
        _Aberration ("Corrimiento en la esquina (pixeles a 1080p)", Range(0, 3)) = 1

        [Header(Imagen)]
        _Brightness ("Brillo", Range(0.8, 1.5)) = 1.1
        _Tint ("Tono de la pantalla", Color) = (1, 1, 1, 1)
        _GlassColor ("Vidrio apagado", Color) = (0.043, 0.055, 0.063, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "CrtScreen"
            ZTest Always
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex CrtVert
            #pragma fragment CrtFrag

            // Un efecto apagado no se calcula: el shader se compila sin el (regla 15).
            #pragma shader_feature_local_fragment _CURVATURE_ON
            #pragma shader_feature_local_fragment _SCANLINES_ON
            #pragma shader_feature_local_fragment _VIGNETTE_ON
            #pragma shader_feature_local_fragment _GLOW_ON
            #pragma shader_feature_local_fragment _ABERRATION_ON

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _CrtOn;
                float _Intensity;
                float _CurvatureOn;
                float _Curvature;
                float _ScanlinesOn;
                float _ScanlineIntensity;
                float _ScanlineCount;
                float _VignetteOn;
                float _VignetteIntensity;
                float _GlowOn;
                float _GlowIntensity;
                float _GlowRadius;
                float _AberrationOn;
                float _Aberration;
                float _Brightness;
                float4 _Tint;
                float4 _GlassColor;
            CBUFFER_END

            // Como el Vert de Blit.hlsl, pero la coordenada queda de 0 a 1 en la pantalla. La
            // escala de la textura de origen se aplica recien al leerla, en ReadImage.
            Varyings CrtVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                output.positionCS = GetFullScreenTriangleVertexPosition(input.vertexID);
                output.texcoord = GetFullScreenTriangleTexCoord(input.vertexID);
                return output;
            }

            float3 ReadImage(float2 uv)
            {
                return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, DYNAMIC_SCALING_APPLY_SCALEBIAS(uv), 0).rgb;
            }

            // Regla 3: que punto de la imagen se ve en cada punto de la pantalla, los dos de -1 a 1.
            // OJO: es la misma cuenta que CrtCurvature.ToImage (C#), que la usa el mouse. Si cambia
            // una, cambia la otra: CrtShaderTests las compara.
            float2 ToImage(float2 p)
            {
                #if defined(_CURVATURE_ON)
                    float curvature = _Curvature * _Intensity;
                    return p * (1.0 + curvature * p.yx * p.yx);
                #else
                    return p;
                #endif
            }

            // Regla 4: 1 adentro de la imagen, 0 afuera, con un borde suavizado de un pixel.
            // El 0,5 es porque el pixel se mide en su centro: sin el, y sin curvatura, la primera
            // y la ultima fila quedarian a media luz.
            float TubeMask(float2 q)
            {
                float2 inside = saturate((1.0 - abs(q)) / max(fwidth(q), 1e-6) + 0.5);
                return inside.x * inside.y;
            }

            // Regla 12: cuanto de la imagen (de 0 a 1 en cada eje) ocupa un pixel de una pantalla de
            // 1080 de alto. Asi los tamanos se ven iguales en cualquier resolucion.
            float2 ReferencePixel()
            {
                return _BlitTexture_TexelSize.xy * (_BlitTexture_TexelSize.w / 1080.0);
            }

            // Regla 6: el rojo se lee corrido hacia el centro y el azul hacia afuera. En el centro
            // no hay corrimiento, y en la esquina es el del parametro, en cada eje.
            float3 ReadWithAberration(float2 uv, float2 q)
            {
                #if defined(_ABERRATION_ON)
                    float2 shift = q * (dot(q, q) * 0.5 * _Aberration * _Intensity) * ReferencePixel();
                    return float3(ReadImage(uv - shift).r, ReadImage(uv).g, ReadImage(uv + shift).b);
                #else
                    return ReadImage(uv);
                #endif
            }

            // Regla 5: la luz de alrededor, en dos anillos de 6 lecturas. El de afuera esta girado
            // 30 grados, para que sus puntos caigan entre los del de adentro. Solo suma en lo
            // oscuro: el borde de la letra queda definido.
            float3 AddGlow(float2 uv, float3 color)
            {
                #if defined(_GLOW_ON)
                    static const float2 Hexagon[6] =
                    {
                        float2(1.0, 0.0), float2(0.5, 0.8660254), float2(-0.5, 0.8660254),
                        float2(-1.0, 0.0), float2(-0.5, -0.8660254), float2(0.5, -0.8660254)
                    };

                    float2 radius = _GlowRadius * ReferencePixel();
                    float3 inner = 0.0;
                    float3 outer = 0.0;

                    for (int i = 0; i < 6; i++)
                    {
                        // Dar vuelta los ejes equivale a girar el hexagono 30 grados.
                        inner += ReadImage(uv + Hexagon[i] * radius * 0.5);
                        outer += ReadImage(uv + Hexagon[i].yx * radius);
                    }

                    // La luz cae con la distancia: el anillo de adentro pesa casi el doble.
                    float3 halo = (inner * 0.65 + outer * 0.35) / 6.0;
                    return color + halo * _GlowIntensity * _Intensity * (1.0 - saturate(color));
                #else
                    return color;
                #endif
            }

            // Reglas 7 y 8: cuanta luz dejan pasar las lineas. Siguen la curva del vidrio porque
            // se cuentan sobre la imagen (v) y no sobre la pantalla.
            float Scanlines(float v, float3 color)
            {
                #if defined(_SCANLINES_ON)
                    float wave = 0.5 + 0.5 * cos(TWO_PI * v * _ScanlineCount);

                    // En lo brillante la linea se afina, como en un tubo real: cuida las letras.
                    float light = saturate(Max3(color.r, color.g, color.b));
                    float strength = _ScanlineIntensity * _Intensity * (1.0 - 0.5 * light);

                    // Con menos de 2 pixeles por linea aparecen bandas falsas: antes se desvanecen.
                    float pixelsPerLine = _BlitTexture_TexelSize.w / max(_ScanlineCount, 1.0);
                    strength *= saturate((pixelsPerLine - 2.0) / 0.5);

                    return 1.0 - strength * wave;
                #else
                    return 1.0;
                #endif
            }

            // Regla 9: 1 en el centro. Oscurece casi solo las esquinas, para no apagar el HUD.
            float Vignette(float2 q)
            {
                #if defined(_VIGNETTE_ON)
                    float corner = dot(q, q) * 0.5;
                    return 1.0 - _VignetteIntensity * _Intensity * corner * corner;
                #else
                    return 1.0;
                #endif
            }

            float4 CrtFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 q = ToImage(input.texcoord * 2.0 - 1.0);
                float mask = TubeMask(q);

                // Regla 16: apagado, cada pixel sale como entro. Es un valor y no una keyword para
                // poder cambiarlo en el build, donde las variantes que no se usan no existen.
                if (_CrtOn < 0.5)
                    return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, DYNAMIC_SCALING_APPLY_SCALEBIAS(input.texcoord), 0);

                // El orden es el de la regla 13.
                float2 uv = q * 0.5 + 0.5;
                float3 color = ReadWithAberration(uv, q);
                color = AddGlow(uv, color);
                color *= Scanlines(uv.y, color);
                color *= lerp(1.0, _Brightness * _Tint.rgb, _Intensity);
                color += _GlassColor.rgb * _Intensity;
                color *= Vignette(q);

                return float4(color * mask, 1.0);
            }
            ENDHLSL
        }
    }
}
