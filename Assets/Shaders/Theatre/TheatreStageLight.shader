Shader "YunaLegend/TheatreStageLight"
{
    Properties
    {
        [PerRendererData] _MainTex ("Existing white sprite", 2D) = "white" {}
        _Shape ("Cone 0 / radial 1", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "CanUseSpriteAtlas"="False" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha One
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };
            float _Shape;
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }
            float hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }
            half4 frag(Varyings i) : SV_Target
            {
                float alpha;
                if (_Shape > 0.5)
                {
                    float radius = length((i.uv - 0.5) * 2.0);
                    alpha = pow(saturate(1.0 - smoothstep(0.0, 1.0, radius)), 1.5);
                }
                else
                {
                    float distanceFromLens = 1.0 - i.uv.y;
                    float halfWidth = lerp(0.025, 0.5, distanceFromLens);
                    float lateral = abs(i.uv.x - 0.5) / halfWidth;
                    float edge = 1.0 - smoothstep(0.1, 1.0, lateral);
                    float ends = smoothstep(0.0, 0.025, distanceFromLens)
                        * (1.0 - smoothstep(0.72, 1.0, distanceFromLens));
                    float grain = lerp(0.91, 1.0, hash(floor(i.uv * float2(160, 320))));
                    alpha = edge * ends * lerp(1.0, 0.38, distanceFromLens) * grain;
                }
                return half4(i.color.rgb, i.color.a * alpha);
            }
            ENDHLSL
        }
    }
}
