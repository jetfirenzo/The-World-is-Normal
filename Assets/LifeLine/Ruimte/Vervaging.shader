Shader "LifeLine/Vervaging"
{
    Properties { _BaseColor("Kleur", Color) = (1,1,1,0) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Overlay" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            CBUFFER_END
            struct A { float4 pos : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                // Alleen voor de ogen van de speler: andere camera's (publiek) zijn verder weg en zien niets.
                float3 w = TransformObjectToWorld(i.pos.xyz);
                bool ver = distance(_WorldSpaceCameraPos, TransformObjectToWorld(float3(0,0,0))) > 0.5;
                o.pos = ver ? float4(2,2,2,1) : TransformWorldToHClip(w); return o;
            }
            half4 frag(V i) : SV_Target { return _BaseColor; }
            ENDHLSL
        }
    }
}
