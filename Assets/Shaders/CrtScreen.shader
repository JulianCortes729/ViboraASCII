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
        _CurvatureSides ("Costados", Range(0, 0.1)) = 0.035
        _Curvature ("Arriba y abajo", Range(0, 0.1)) = 0

        [Header(Lineas de barrido)]
        [Toggle(_SCANLINES_ON)] _ScanlinesOn ("Prendidas", Float) = 1
        _ScanlineIntensity ("Intensidad", Range(0, 0.7)) = 0.4
        // Conviene un multiplo de 27: asi cada fila de texto lleva las mismas lineas.
        [IntRange] _ScanlineCount ("Cantidad (multiplo de 27)", Range(135, 540)) = 270

        // El marco oscuro del tubo. Los tamanos son pixeles de una pantalla de 1080 de alto.
        [Header(Bordes)]
        [Toggle(_BORDER_ON)] _BorderOn ("Prendidos", Float) = 1
        _BorderDarkness ("Oscuridad (1 es negro)", Range(0, 1)) = 1
        _BorderWidth ("Ancho", Range(0, 200)) = 30
        _BorderSoftness ("Suavidad (0 es un corte)", Range(0, 1)) = 0.8
        _BorderRounding ("Redondeo de las puntas", Range(0, 300)) = 60
        // Arquean el marco, no la imagen: cuanto mas ancho es junto a las puntas que en el medio del lado.
        _BorderBowSides ("Redondeo de izquierda y derecha", Range(0, 200)) = 40
        _BorderBowTop ("Redondeo de arriba y abajo", Range(0, 200)) = 40

        [Header(Halo)]
        [Toggle(_GLOW_ON)] _GlowOn ("Prendido", Float) = 1
        _GlowIntensity ("Intensidad", Range(0, 1)) = 0.4
        _GlowRadius ("Radio (pixeles a 1080p)", Range(1, 8)) = 4

        [Header(Aberracion cromatica)]
        [Toggle(_ABERRATION_ON)] _AberrationOn ("Prendida", Float) = 1
        _Aberration ("Corrimiento en la esquina (pixeles a 1080p)", Range(0, 3)) = 1

        [Header(Ruido)]
        [Toggle(_NOISE_ON)] _NoiseOn ("Prendido", Float) = 1
        _NoiseIntensity ("Intensidad", Range(0, 0.15)) = 0.04

        [Header(Flicker)]
        [Toggle(_FLICKER_ON)] _FlickerOn ("Prendido", Float) = 1
        // El tope queda muy por debajo del 10 % que las pautas de accesibilidad cuentan como destello.
        _FlickerIntensity ("Luz que llega a perder", Range(0, 0.05)) = 0.015
        _FlickerSpeed ("Cambios por segundo", Range(1, 15)) = 8

        [Header(Imagen)]
        // Achica la imagen dentro del vidrio, para que los bordes no tapen el HUD.
        _Margin ("Margen", Range(0, 0.1)) = 0.04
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
            #pragma shader_feature_local_fragment _BORDER_ON
            #pragma shader_feature_local_fragment _GLOW_ON
            #pragma shader_feature_local_fragment _ABERRATION_ON
            #pragma shader_feature_local_fragment _NOISE_ON
            #pragma shader_feature_local_fragment _FLICKER_ON

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _CrtOn;
                float _Intensity;
                float _CurvatureOn;
                float _CurvatureSides;
                float _Curvature;
                float _ScanlinesOn;
                float _ScanlineIntensity;
                float _ScanlineCount;
                float _BorderOn;
                float _BorderDarkness;
                float _BorderWidth;
                float _BorderSoftness;
                float _BorderRounding;
                float _BorderBowSides;
                float _BorderBowTop;
                float _GlowOn;
                float _GlowIntensity;
                float _GlowRadius;
                float _AberrationOn;
                float _Aberration;
                float _NoiseOn;
                float _NoiseIntensity;
                float _FlickerOn;
                float _FlickerIntensity;
                float _FlickerSpeed;
                float _Margin;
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

            // Regla 3: que punto del vidrio se ve en cada punto de la pantalla, los dos de -1 a 1.
            // OJO: es la misma cuenta que CrtCurvature.ToImage (C#), que la usa el mouse. Si cambia
            // una, cambia la otra: CrtShaderTests las compara.
            float2 ToGlass(float2 p)
            {
                #if defined(_CURVATURE_ON)
                    // En x se curvan los costados; en y, los bordes de arriba y de abajo.
                    float2 curvature = float2(_CurvatureSides, _Curvature) * _Intensity;
                    return p * (1.0 + curvature * p.yx * p.yx);
                #else
                    return p;
                #endif
            }

            // Regla 19: cuantas veces mas grande que la imagen es el vidrio. El mouse hace la misma
            // cuenta en AsciiRenderer.ToImagePoint.
            float GlassScale()
            {
                return 1.0 + _Margin * _Intensity;
            }

            // Regla 4: 1 adentro de la imagen, 0 afuera, con un borde suavizado de un pixel. Afuera
            // no hay letras pero el vidrio sigue: cortarlo tambien dibujaba un marco negro.
            // El 0,5 es porque el pixel se mide en su centro: sin el, y sin curvatura, la primera
            // y la ultima fila quedarian a media luz.
            float ImageMask(float2 q)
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
                    float pixelsPerLine = _BlitTexture_TexelSize.w / (max(_ScanlineCount, 1.0) * GlassScale());
                    strength *= saturate((pixelsPerLine - 2.0) / 0.5);

                    return 1.0 - strength * wave;
                #else
                    return 1.0;
                #endif
            }

            // Regla 10: un numero al azar de -1 a 1 por grano de 2 x 2 pixeles, que cambia 24 veces
            // por segundo. El azar sale de numeros enteros: con decimales, en una partida de horas
            // perderia precision y el grano se congelaria.
            float Grain(float2 pixel)
            {
                uint3 cell = uint3(uint2(pixel) / 2u, uint(_Time.y * 24.0));
                return GenerateHashedRandomFloat(cell) * 2.0 - 1.0;
            }

            // Regla 10: el grano multiplica la luz de las letras, asi que sobre el negro no aparece.
            // El vidrio es tan oscuro que con la misma fuerza no cambiaria ni un nivel de color:
            // lleva 10 veces mas. Ahi disimula los escalones de los degrades muy oscuros.
            float3 AddGlassAndNoise(float3 color, float2 pixel)
            {
                float3 glass = _GlassColor.rgb * _Intensity;

                #if defined(_NOISE_ON)
                    float grain = Grain(pixel);
                    float strength = _NoiseIntensity * _Intensity;
                    color *= 1.0 + grain * strength;
                    glass *= 1.0 + grain * saturate(strength * 10.0);
                #endif

                return color + glass;
            }

            // Regla 11: pasa suavemente de un valor al azar al siguiente. Solo quita luz, asi la
            // variacion total nunca supera el parametro.
            float Flicker()
            {
                #if defined(_FLICKER_ON)
                    float time = _Time.y * _FlickerSpeed;
                    uint change = uint(time);
                    float level = lerp(Hash(change), Hash(change + 1u), smoothstep(0.0, 1.0, frac(time)));
                    return 1.0 - _FlickerIntensity * _Intensity * level;
                #else
                    return 1.0;
                #endif
            }

            // Regla 9: 1 en el medio del vidrio y oscuro en el marco. El marco es lo que queda afuera
            // de un rectangulo de puntas redondeadas, y sigue la curva del vidrio.
            float Border(float2 glass)
            {
                #if defined(_BORDER_ON)
                    // Media pantalla en pixeles de referencia (1080 de alto): regla 12.
                    float2 halfScreen = 540.0 * float2(_BlitTexture_TexelSize.z * _BlitTexture_TexelSize.y, 1.0);
                    float2 clearArea = halfScreen - _BorderWidth;
                    float rounding = min(_BorderRounding, min(clearArea.x, clearArea.y));

                    // Los lados se arquean: 0 en el medio de cada uno y todo el parametro en la punta.
                    float2 bow = float2(_BorderBowSides, _BorderBowTop) * glass.yx * glass.yx;

                    // Distancia al rectangulo redondeado: negativa adentro, positiva en el marco.
                    float2 d = abs(glass) * halfScreen + bow - (clearArea - rounding);
                    float outside = length(max(d, 0.0)) + min(max(d.x, d.y), 0.0) - rounding;

                    // Como minimo un pixel de degrade, para que el corte no se vea dentado.
                    float fade = max(_BorderWidth * _BorderSoftness, 1.0);
                    return 1.0 - _BorderDarkness * _Intensity * smoothstep(0.0, fade, outside);
                #else
                    return 1.0;
                #endif
            }

            float4 CrtFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 glass = ToGlass(input.texcoord * 2.0 - 1.0);
                float2 q = glass * GlassScale();
                float mask = ImageMask(q);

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
                color = AddGlassAndNoise(color * mask, input.positionCS.xy);
                color *= Border(glass) * Flicker();

                return float4(color, 1.0);
            }
            ENDHLSL
        }
    }
}
