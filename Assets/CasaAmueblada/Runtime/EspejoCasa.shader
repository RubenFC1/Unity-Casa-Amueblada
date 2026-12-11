Shader "Casa/Espejo"
{
    Properties { _BaseMap ("Reflejo", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            struct Varyings { float4 position : SV_POSITION; };
            Varyings Vert(float3 position : POSITION)
            {
                Varyings o; o.position = TransformObjectToHClip(position); return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(i.position);
                return half4(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb * .90 + .025, 1);
            }
            ENDHLSL
        }
    }
}
