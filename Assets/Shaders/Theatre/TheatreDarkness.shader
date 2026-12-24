Shader "YunaLegend/TheatreDarkness"
{
    Properties { _Color ("Night", Color) = (0.008,0.012,0.035,0.96) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 world : TEXCOORD0; };
            float4 _Color;
            float4 _Fairy;
            float4 _Pools[16];
            int _PoolCount;
            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(v.positionOS.xyz);
                o.world = world.xy;
                o.positionCS = TransformWorldToHClip(world);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float reveal = 1.0 - smoothstep(0.25, 1.0, distance(i.world, _Fairy.xy) / max(_Fairy.z, 0.01));
                for (int p = 0; p < _PoolCount; p++)
                {
                    float2 delta = (i.world - _Pools[p].xy) / _Pools[p].zw;
                    reveal = max(reveal, 0.86 * (1.0 - smoothstep(0.35, 1.0, length(delta))));
                }
                return half4(_Color.rgb, _Color.a * (1.0 - reveal));
            }
            ENDHLSL
        }
    }
}
