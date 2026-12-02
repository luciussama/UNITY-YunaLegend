Shader "YunaLegend/DreamWorld_SpriteMoonlit"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (0.86, 0.92, 1.0, 1.0)
        _RimColor ("Moonlight Rim Color", Color) = (0.68, 0.88, 1.0, 1.0)
        _RimStrength ("Moonlight Rim Strength", Range(0.0, 1.5)) = 0.65
        _RimWidth ("Rim Width (Texels)", Range(0.5, 6.0)) = 2.5
        _ShadowTint ("Nocturnal Shadow Tint", Color) = (0.58, 0.68, 0.92, 1.0)
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
            "RenderPipeline"="UniversalPipeline"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _RimColor;
                half _RimStrength;
                float _RimWidth;
                half4 _ShadowTint;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color * _Color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 col = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half alpha = col.a * input.color.a;
                clip(alpha - 0.01h);

                // Detect upper-right moonlit silhouette edge in alpha
                float2 stepUV = _MainTex_TexelSize.xy * _RimWidth;
                half aUp = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(0.0, stepUV.y)).a;
                half aRight = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(stepUV.x, 0.0)).a;
                half aDiag = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(stepUV.x, stepUV.y)).a;
                half edge = saturate(1.0h - min(min(aUp, aRight), aDiag));

                // Gentle vertical nocturnal gradient (slightly cooler at bottom, moonlit at top)
                half3 lit = col.rgb * input.color.rgb * lerp(_ShadowTint.rgb, half3(1.0h, 1.0h, 1.0h), saturate(input.uv.y * 0.85h + 0.25h));
                lit += _RimColor.rgb * edge * _RimStrength;
                return half4(lit, alpha);
            }
            ENDHLSL
        }
    }
}
