# Yuna Legend

> **📖 Documentação completa do projeto: [`docs/manual/`](docs/manual/README.md)**
> Visão geral e estado atual, guia de primeiros passos, metodologia de
> trabalho, arquitetura, padrões e os guias para **desenvolvedores**,
> **designers** e **orquestração de agentes de IA**. Quem chega começa
> por lá; as regras canônicas vivem em
> [`docs/ia/REGRAS-CANONICAS.md`](docs/ia/REGRAS-CANONICAS.md) e o
> protocolo obrigatório em [`AGENTS.md`](AGENTS.md).

---

# Yuna Legend — trabalho atual

A sala escura está migrando para **personagens 2D ilustrados em cenário com profundidade**, na Unity/C#. A identidade da Yuna e a direção conceitual foram aprovadas; Nanda deve ter aparência e luz azuis. A nova apresentação ainda não é uma fase final publicada.

- [Estado e próxima entrega](docs/ia/ESTADO-ATUAL-25D.md)
- [Protocolo obrigatório](AGENTS.md) e [diário](docs/ia/README.md)
- [Plano obrigatório](docs/ia/PLANO-25D-OBRIGATORIO.md), [microentregas](docs/ia/25D-ASSINATURA-E-MICROENTREGAS.md) e [estado estruturado](docs/ia/PLANO-25D-ESTADO.json)
- [Arte aprovada](Evidence/25d/T01/DIRECAO-VISUAL-APROVADA.md)
- [Câmera A estável, em revisão](Evidence/25d/T02.2b/README.md)

Ao retomar: ler `AGENTS.md`, executar `python tools/ai_diary.py list --limit 50` e `python tools/plan_25d.py status`. Registrar plano e resultado de cada passo; aprovação de imagem estática não aprova animação ou a fase inteira.

O [material da direção anterior está arquivado](Archive/pre-25d-2026-11-12/README.md), com caminhos e hashes preservados. Ele não é uma fila ativa de produção. Não é necessário carregá-lo inteiro para trabalhar na implementação atual. O roteiro narrativo em `docs/roteiro-unity`, o código e os assets ainda utilizados permanecem no projeto.
