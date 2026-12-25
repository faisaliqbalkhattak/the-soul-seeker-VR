// The reach of the Soul Blast. Seen from inside and outside: a light blue shell with slow bands and a bright rim.
Shader "SoulSeeker/SoulSphere"
{
    Properties { _BaseColor ("Colour", Color) = (0.4, 0.8, 1, 0.5) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 local : TEXCOORD0; half3 normal : TEXCOORD1; half3 view : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 world = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(world);
                o.local = i.positionOS.xyz * 2;
                o.normal = TransformObjectToWorldNormal(i.normalOS);
                o.view = GetWorldSpaceViewDir(world);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half rim = pow(1 - abs(dot(normalize(i.normal), normalize(i.view))), 3);
                float wave = sin(i.local.y * 22 + sin(i.local.x * 5 + _Time.y * 2) * 1.2 + _Time.y * 3) * 0.5 + 0.5;
                half bands = pow(wave, 8) * 0.55;
                half a = _BaseColor.a * saturate(0.42 + bands + rim);
                return half4(lerp(_BaseColor.rgb, half3(0.85, 0.96, 1), saturate(bands * 1.3)), a);
            }
            ENDHLSL
        }
    }
}
