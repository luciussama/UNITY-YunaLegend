// FlowerHouse — SPIKE do efeito "grama se abrindo" (protótipo para
// julgamento de Sérgio, decisão de 2026-12-21). NÃO é o efeito final:
// os painéis da fase são PINTURA PLANA (um quad por painel, sem
// geometria de grama). O único deslocamento possível sem trocar a
// arte é ótico, no fragment: amostrar a textura radialmente
// deslocada ao redor dos pés dela, como um "amassado" na pintura.
//
// Limites honestos (ver relatório da rodada):
// - desloca TODA a pintura dentro do raio (pedra, pétalas, sombras),
//   não só a grama — não há máscara dentro do shader;
// - não cria lâminas se abrindo: cria uma depressão ótica suave;
// - nas bordas de canteiro/caminho, deforma a fronteira pintada.
//
// Uniformes por painel (o HerdingPhaseManager preenche):
//   _PanelMin   (x,z) do canto sudoeste do painel no mundo
//   _PanelSize  (largura, profundidade) do painel no mundo
//   _PartCenter (x,z) dos pés da Yuna no mundo
//   _PartRadius raio do efeito em metros
//   _PartStrength deslocamento máximo em metros (já multiplicado
//                 pela intensidade do GirlGrassEffect no CPU)
//
// Base: Sprites/Default (UnitySprites.cginc), como o restante da
// fase. Só é aplicado aos painéis no modo QA do protótipo.
Shader "YunaLegend/FlowerHouse/PanelGrassPart"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _PartCenter ("Part Center (world XZ)", Vector) = (0,0,0,0)
        _PartRadius ("Part Radius (m)", Float) = 0.85
        _PartStrength ("Part Strength (m)", Float) = 0
        _PartShade ("Part Shade", Range(0,0.5)) = 0.15
        _PanelMin ("Panel Min (world XZ)", Vector) = (-15.6,-3,0,0)
        _PanelSize ("Panel Size (world XZ)", Vector) = (31.2,42.4,0,0)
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
            #pragma fragment PanelPartFrag
            #pragma target 2.0
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ PIXELSNAP_ON
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"

            float4 _PartCenter;
            float _PartRadius;
            float _PartStrength;
            float _PartShade;
            float4 _PanelMin;
            float4 _PanelSize;

            fixed4 PanelPartFrag(v2f IN) : SV_Target
            {
                float2 uv = IN.texcoord;
                float shade = 0.0;

                if (_PartStrength > 0.0001 && _PartRadius > 0.0001)
                {
                    // uv -> mundo (u = oeste->leste, v = sul->norte,
                    // igual ao mapeamento da máscara da auditoria)
                    float2 world = float2(
                        _PanelMin.x + uv.x * _PanelSize.x,
                        _PanelMin.y + uv.y * _PanelSize.y);
                    float2 d = world - _PartCenter.xy;
                    float dist = length(d);
                    float fall = 1.0 - smoothstep(0.0, _PartRadius, dist);
                    fall *= fall;

                    if (fall > 0.0001 && dist > 0.0001)
                    {
                        // Amostrar "de dentro para fora": a pintura
                        // parece empurrada para longe dos pés dela.
                        float2 sampleWorld = world - (d / dist) * (fall * _PartStrength);
                        uv = float2(
                            (sampleWorld.x - _PanelMin.x) / _PanelSize.x,
                            (sampleWorld.y - _PanelMin.y) / _PanelSize.y);
                        shade = fall;
                    }
                }

                fixed4 c = SampleSpriteTexture(uv) * IN.color;
                c.rgb *= 1.0 - _PartShade * shade * step(0.0001, _PartStrength);
                c.rgb *= c.a;
                return c;
            }
        ENDCG
        }
    }
}
