Shader "Custom/GradientSkybox"
{
    Properties
    {
        _TopColor ("Top Sky Color", Color) = (0.60, 0.77, 0.96, 1)
        _HorizonColor ("Horizon Color", Color) = (0.88, 0.93, 0.99, 1)
        _BottomColor ("Bottom Color", Color) = (0.75, 0.83, 0.93, 1)
        _TopExp ("Top Falloff", Range(0.2, 4.0)) = 0.75
        _BottomExp ("Bottom Falloff", Range(0.2, 4.0)) = 1.15
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _HorizonColor;
                half4 _BottomColor;
                half _TopExp;
                half _BottomExp;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dir : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.dir = input.positionOS.xyz;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d = normalize(i.dir);
                half3 col = _HorizonColor.rgb;
                col = lerp(col, _TopColor.rgb, pow(saturate(d.y), _TopExp));
                col = lerp(col, _BottomColor.rgb, pow(saturate(-d.y), _BottomExp));
                return half4(col, 1.0h);
            }
            ENDHLSL
        }
    }
}
