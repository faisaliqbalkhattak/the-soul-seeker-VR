Shader "SoulSeeker/EyeOverlay"
{
    Properties { _Fade("Fade",Range(0,1))=0 _Hurt("Hurt",Range(0,1))=0 _Vignette("Vignette",Range(0,1))=0 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Overlay" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZTest Always ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Fade, _Hurt, _Vignette;
            CBUFFER_END
            struct A { float4 pos:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i){ V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.pos=TransformObjectToHClip(i.pos.xyz); o.uv=i.uv*2-1; return o; }
            half4 frag(V i):SV_Target
            {
                float r = length(i.uv);
                float edge = smoothstep(0.25, 0.75, r);
                half4 c = half4(0,0,0, edge * _Vignette);
                half hurt = smoothstep(0.2, 0.9, r) * _Hurt * 0.75;
                c.rgb = lerp(c.rgb, half3(0.85,0.08,0.05), step(0.001, hurt));
                c.a = max(c.a, hurt);
                c = lerp(c, half4(1,1,1,1), _Fade);
                return c;
            }
            ENDHLSL
        }
    }
}
