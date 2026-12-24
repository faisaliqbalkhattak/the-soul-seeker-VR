// Unlit soft shapes: a disc that fades outward (blob shadows) or a column that fades upward (leap beacons).
Shader "SoulSeeker/Glow"
{
    Properties
    {
        _BaseColor ("Colour", Color) = (0.25, 0.72, 1, 0.6)
        [Toggle] _Disc ("Fade outward instead of upward", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _Blend ("Destination blend", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off Cull Off Blend SrcAlpha [_Blend]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half _Disc, _Blend;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.uv = i.uv;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half fade = _Disc > 0.5 ? saturate(1 - 2 * length(i.uv - 0.5)) : saturate(1 - i.uv.y);
                return half4(_BaseColor.rgb, _BaseColor.a * fade * fade);
            }
            ENDHLSL
        }
    }
}
