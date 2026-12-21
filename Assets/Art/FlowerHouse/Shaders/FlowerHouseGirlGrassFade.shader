// FlowerHouse — efeito "ela entrou na grama" (protótipo, decisão de
// Sérgio em 2026-12-21): fade de alfa na parte inferior do sprite da
// Yuna + leve escurecimento, dirigido por _GrassIntensity (0..1),
// que o GirlAIController alimenta a partir da classe do solo sob os
// pés dela (máscara da auditoria, regra canônica 24).
//
// Base: o shader embutido Sprites/Default (mesma estrutura/vert de
// UnitySprites.cginc, que é o que os demais sprites da fase usam
// neste projeto URP). Só o fragment muda: multiplica o alfa por uma
// banda vertical (v = 0 nos pés da tira, v = 1 no topo da célula —
// as tiras da Yuna são horizontais de altura cheia, então o v da
// célula é o v "do corpo": 0 nos pés, ~0,4 nas pernas/saia).
//
// Sem _GrassIntensity (material recém-criado) o efeito é zero e o
// sprite renderiza igual ao padrão — o material só é aplicado ao
// renderer no modo QA do protótipo.
Shader "YunaLegend/FlowerHouse/GirlGrassFade"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _GrassIntensity ("Grass Intensity", Range(0,1)) = 0
        _FadeBandTop ("Fade Band Top (v)", Range(0.05,0.9)) = 0.40
        _FeetMinAlpha ("Feet Min Alpha", Range(0,1)) = 0.22
        _SinkShade ("Sink Shade", Range(0,0.5)) = 0.15
        [MaterialToggle] PixelSnap ("Pixel snap", Float) = 0
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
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
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
        CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment GirlGrassFrag
            #pragma target 2.0
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ PIXELSNAP_ON
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"

            float _GrassIntensity;
            float _FadeBandTop;
            float _FeetMinAlpha;
            float _SinkShade;

            fixed4 GirlGrassFrag(v2f IN) : SV_Target
            {
                fixed4 c = SampleSpriteTexture(IN.texcoord) * IN.color;

                // Banda inferior: 1 nos pés (v=0), 0 a partir de
                // _FadeBandTop. O fade vende "as pernas estão dentro
                // da grama" sem tocar o rosto/tronco.
                float band = 1.0 - smoothstep(0.0, _FadeBandTop, IN.texcoord.y);
                float fade = _GrassIntensity * band;
                c.a *= lerp(1.0, _FeetMinAlpha, fade);
                c.rgb *= 1.0 - _SinkShade * fade;

                c.rgb *= c.a;
                return c;
            }
        ENDCG
        }
    }
}
