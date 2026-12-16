Shader "LifeLine/GrensMuur"
{
    Properties
    {
        _Kleur("Muur", Color) = (0.83, 0.82, 0.80, 1)
        _Voeg("Voegen", Color) = (0.78, 0.36, 0.12, 1)
        _Sterkte("Sterkte", Range(0,1)) = 0
        _Punt("Speler (xyz) en straal (w)", Vector) = (0,0,0,1.5)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Overlay-10" "RenderPipeline"="UniversalPipeline" }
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
            float4 _Kleur, _Voeg, _Punt; float _Sterkte;
            CBUFFER_END
            struct A { float4 pos : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.w = TransformObjectToWorld(i.pos.xyz); o.pos = TransformWorldToHClip(o.w); return o;
            }
            half4 frag(V i) : SV_Target
            {
                // Bakstenen van 50 x 25 cm; de langste horizontale as van de muur bepaalt de richting.
                float langs = abs(ddx(i.w.x)) + abs(ddy(i.w.x)) > abs(ddx(i.w.z)) + abs(ddy(i.w.z)) ? i.w.x : i.w.z;
                float rij = floor(i.w.y / 0.25);
                float2 c = float2(langs / 0.5 + 0.5 * fmod(abs(rij), 2.0), i.w.y / 0.25);
                float2 f = abs(frac(c) - 0.5);
                float voeg = max(smoothstep(0.475, 0.485, f.x), smoothstep(0.45, 0.47, f.y));
                float rond = 1.0 - smoothstep(_Punt.w * 0.5, _Punt.w, distance(i.w, _Punt.xyz));
                float a = _Sterkte * rond * lerp(0.82, 0.97, voeg);
                return half4(lerp(_Kleur.rgb, _Voeg.rgb, voeg), a);
            }
            ENDHLSL
        }
    }
}
