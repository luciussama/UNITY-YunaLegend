# 03 — Metodologia de trabalho

O projeto é desenvolvido por **um humano (Sérgio) + agentes de IA
coordenados**, em ciclos curtos fechados pelo playtest dele. A metodologia
inteira existe para resolver um problema real: contexto de IA degrada com
o tempo, então **a memória do projeto vive em arquivos e num banco —
nunca na conversa**.

## O rito de cada trabalho (regras 6–8)

1. **Consultar antes de agir:** `cold_start.py`, diário recente
   (`ai_diary.py list`), planos abertos sem resultado e o registro de
   agentes (`agent_registry.py status`).
2. **Claim do assunto** no registro de agentes quando o trabalho é de um
   agente (ver `08`); em caso de reserva travada por sessão morta, o
   precedente é registrar `info` no diário e executar na própria sessão.
3. **Entrada `planned` no diário** antes de executar, descrevendo
   objetivo, abordagem e limites. O `completed` correspondente referencia
   o `--plan-id` e traz a verificação feita. O diário é **append-only**:
   correção é uma entrada `info` nova citando o ID antigo, nunca edição.
4. **Branch própria** para qualquer trabalho de código — nunca direto na
   `main`. Nome descritivo em kebab-case (ex.: `ajuste-cidade-noturna`).
5. **Implementar + testar** (suíte oficial no Mac, ver `06`).
6. **Entregar para o playtest** (APK) e aguardar o veredito.
7. **Push/merge só com aprovação explícita do Sérgio** para aquele
   escopo. Aprovação de um build ("Aprovado", "Deu certo") autoriza o
   push dos commits daquela entrega — e só deles.
8. **Regra nova** que nascer no caminho é gravada **no mesmo trabalho**
   em `docs/ia/REGRAS-CANONICAS.md` (ou no documento da fase).

## Verificação: evidência rápida primeiro (regras 29–30)

- O **playtest do Sérgio é a verificação primária**. A entrega padrão é o
  **APK pronto**, em arquivo único, com link testado (HTTP 200 +
  tamanho exato) na conversa onde ele espera.
- Antes do APK, quando a decisão é visual, vale **print/captura de
  julgamento** — ele decide o desenho olhando.
- **Vídeo de evidência só quando ele pedir explicitamente** (emenda da
  regra 27). Auditoria pesada (bisseção, sondas, suíte estendida) entra
  quando a evidência rápida não decide — não como portão de toda entrega.
- **"Se está difícil demais, é porque está errado"** (regra 28):
  empilhou exceção sobre exceção → pare e discuta a saída com ele.

## Microentregas e congelamento de regras (regras 35 e §10 do AGENTS.md)

- Trabalho visual anda em **microentregas julgáveis**: um trecho, um
  sistema, um piloto — aprovado, só então expande.
- **Regra/fase aprovada não se revisita sem ele pedir.** Regressão
  comprovada é defeito: corrige-se **restaurando** o comportamento
  aprovado, não redesenhando a regra.

## Ciclo de entrega Android (o "jardim N")

Os APKs de playtest da linha atual são nomeados `jardim<N>.apk`
(tradição da fase das flores). O ciclo é sempre:

1. Suíte EditMode verde no Mac.
2. Capturas de julgamento (quando a mudança é visual).
3. Build via `AndroidBuildRunner.BuildApk` no Mac.
4. Link de download testado (túnel temporário) e entregue.
5. Veredito do Sérgio → push dos commits → próximo ciclo.

## Trabalho delegado e vigia

- Ao delegar trabalho longo (outro agente, processo em segundo plano),
  **quem delega vigia**: reporte de status ao dono no máximo a cada
  5 minutos enquanto a frente estiver aberta, mesmo sem mudança.
- **Nunca lançar processo longo "no vazio"**: todo trabalho longo nasce
  com um mecanismo de retorno (conclusão entregue ou vigia agendado) e o
  acompanhamento só é desmontado quando a frente fecha **por inteiro** —
  nunca na primeira entrega parcial.
- Pergunta lateral no meio de uma frente aberta: responde **e retoma a
  frente no mesmo turno**.

## Comunicação com o dono

- Português, direto, com evidência: números conferidos, arquivo e linha
  em código, separação clara entre *verificado*, *só pedido* e *ainda
  não aconteceu*.
- Uma decisão clara por vez; o resto fica em acompanhamento silencioso.
- Quando uma aprovação dele é necessária (login, código, botão), passe
  **imediatamente** o que ele precisa aprovar.
