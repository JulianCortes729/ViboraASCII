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

        [Header(Vidrio)]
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

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _CrtOn;
                float _Intensity;
                float _CurvatureOn;
                float _Curvature;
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

            float4 CrtFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 q = ToImage(input.texcoord * 2.0 - 1.0);
                float mask = TubeMask(q);

                // Regla 16: apagado, cada pixel sale como entro. Es un valor y no una keyword para
                // poder cambiarlo en el build, donde las variantes que no se usan no existen.
                if (_CrtOn < 0.5)
                    return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, DYNAMIC_SCALING_APPLY_SCALEBIAS(input.texcoord), 0);

                float3 color = ReadImage(q * 0.5 + 0.5);
                color += _GlassColor.rgb * _Intensity;

                return float4(color * mask, 1.0);
            }
            ENDHLSL
        }
    }
}
