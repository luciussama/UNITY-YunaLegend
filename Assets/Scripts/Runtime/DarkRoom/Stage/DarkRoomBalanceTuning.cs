using UnityEngine;

namespace YunaLegend.DarkRoom
{
    /// <summary>
    /// Presets puros de balanceamento do Quarto Escuro (auditoria de dificuldade
    /// de 2026-12-20, item 9). Fonte unica dos numeros Normal/Easy para que o
    /// controlador, a progressao e os testes leiam exatamente os mesmos valores.
    /// O modo facil vem do toggle global da tela de titulo
    /// (PlayerPrefs "YunaLegend.EasyMode"); aqui so resolvemos os presets.
    /// </summary>
    public static class DarkRoomBalanceTuning
    {
        public const string EasyModePrefKey = "YunaLegend.EasyMode";

        // Auto-mira horizontal do salto: fracao do caminho entre o alcance
        // balistico puro e o pouso ideal. Normal 0,75 -> 0,55 (desafio
        // moderado); Easy mantem 0,75 (perdao maximo, como antes).
        public const float NormalAutoAimStrength = 0.55f;
        public const float EasyAutoAimStrength = 0.75f;

        // Easy: corrida 15% mais lenta e janelas de salto mais generosas.
        public const float EasyRunSpeedMultiplier = 0.85f;

        // Easy: a camera de rolagem anda 22% mais devagar que a corrida
        // efetiva, reduzindo a pressao do esmagamento (multiplicador que ja
        // existia no DarkRoomProgressionManager, agora ligado ao toggle global).
        public const float EasyCameraSpeedMultiplier = 0.78f;
        public const float NormalCoyoteTime = 0.15f;
        public const float NormalJumpBufferTime = 0.15f;
        public const float EasyCoyoteTime = 0.20f;
        public const float EasyJumpBufferTime = 0.20f;

        // Etapa 2 (Fuga, plataformas 10 a 21): rampa continua ancorada na
        // plataforma 9 (Castelinho), onde a etapa comeca. Antes a velocidade
        // ficava plana em 4,0 de 9 para 10 e so entao saltava em degraus a
        // partir da 11; agora cada plataforma soma o mesmo incremento.
        public const int Stage2AnchorPlatform = 9;
        public const int Stage2LastPlatform = 21;
        public const float Stage2StartRunSpeed = 4.0f;
        public const float Stage2EndRunSpeed = 6.0f;
        public const float Stage2StartJumpHeight = 2.5f;
        public const float Stage2EndJumpHeight = 3.4f;

        // Vaos da Etapa 2 medidos entre superficies reais de apoio: rampa
        // monotona do vao inicial ao vao final exato de 4,5 m (20 -> 21).
        public const float Stage2FirstGap = 2.32f;
        public const float Stage2FinalGap = 4.5f;

        // Checkpoint intermediario da Etapa 3 (volta caotica 22 -> 37):
        // pousar na plataforma 29 grava o ponto de retomada, para uma queda
        // tardia nao repetir a volta inteira desde o chao da porta falsa.
        public const int Phase3IntermediateCheckpointPlatform = 29;

        public static bool ResolveGlobalEasyMode()
        {
            return PlayerPrefs.GetInt(EasyModePrefKey, 0) == 1;
        }

        // Assistencia oculta (decisao do jogador, 2026-12-20): falhar 3 vezes
        // no mesmo trecho faz a tentativa seguinte usar o preset Easy so
        // naquele trecho, sem nenhum aviso. Alcancar o proximo checkpoint
        // volta ao Normal. So vale quando o EasyMode global esta desligado.
        public const int AssistFailThreshold = 3;

        public static string AssistFailCountKey(string systemId, string sceneName, int segmentId)
        {
            return $"YunaLegend.AssistFails.{systemId}.{sceneName}.{segmentId}";
        }

        public static int LoadAssistFailCount(string systemId, string sceneName, int segmentId)
        {
            return PlayerPrefs.GetInt(AssistFailCountKey(systemId, sceneName, segmentId), 0);
        }

        public static void SaveAssistFailCount(string systemId, string sceneName, int segmentId, int failCount)
        {
            PlayerPrefs.SetInt(AssistFailCountKey(systemId, sceneName, segmentId), failCount);
            PlayerPrefs.Save();
        }

        public static float AutoAimStrength(bool easyMode)
        {
            return easyMode ? EasyAutoAimStrength : NormalAutoAimStrength;
        }

        public static float RunSpeed(float normalRunSpeed, bool easyMode)
        {
            return easyMode ? normalRunSpeed * EasyRunSpeedMultiplier : normalRunSpeed;
        }

        /// <summary>
        /// Velocidade de rolagem da camera a partir da corrida Normal da
        /// secao: no Easy a corrida ja cai para 85% e a camera acompanha a
        /// 78% da corrida efetiva (menos pressao de esmagamento).
        /// </summary>
        public static float CameraScrollSpeed(float normalRunSpeed, bool easyMode)
        {
            float effective = RunSpeed(normalRunSpeed, easyMode);
            return easyMode ? effective * EasyCameraSpeedMultiplier : effective;
        }

        /// <summary>
        /// Velocidade continua da Etapa 2: nunca cai ao pousar na proxima
        /// plataforma. A rampa temporal sobre a plataforma 10 acelera ate
        /// 5,4 m/s; ao pousar na 11 a rampa por plataforma daria 4,18 m/s,
        /// uma queda brusca. A velocidade aplicada e o maximo entre a atual
        /// e a desejada pela rampa, logo e monotona ao longo da etapa.
        /// </summary>
        public static float Stage2ContinuousRunSpeed(float currentNormalSpeed, float desiredNormalSpeed, bool easyMode)
        {
            return RunSpeed(Mathf.Max(currentNormalSpeed, desiredNormalSpeed), easyMode);
        }

        public static float CoyoteTime(bool easyMode)
        {
            return easyMode ? EasyCoyoteTime : NormalCoyoteTime;
        }

        public static float JumpBufferTime(bool easyMode)
        {
            return easyMode ? EasyJumpBufferTime : NormalJumpBufferTime;
        }

        /// <summary>Progresso continuo da Etapa 2: 0 na plataforma 9, 1 na 21.</summary>
        public static float Stage2Progress(int platformIndex)
        {
            float span = Stage2LastPlatform - Stage2AnchorPlatform;
            return Mathf.Clamp01((platformIndex - Stage2AnchorPlatform) / span);
        }

        public static float Stage2RunSpeed(int platformIndex, bool easyMode)
        {
            float normal = Mathf.Lerp(Stage2StartRunSpeed, Stage2EndRunSpeed, Stage2Progress(platformIndex));
            return RunSpeed(normal, easyMode);
        }

        public static float Stage2JumpHeight(int platformIndex)
        {
            return Mathf.Lerp(Stage2StartJumpHeight, Stage2EndJumpHeight, Stage2Progress(platformIndex));
        }

        /// <summary>Vao entre a plataforma indicada e a seguinte (10..20).</summary>
        public static float Stage2GapAfter(int platformIndex)
        {
            float progress = Mathf.Clamp01((platformIndex - 10) / 10f);
            return Mathf.Lerp(Stage2FirstGap, Stage2FinalGap, progress);
        }

        /// <summary>Progresso continuo da Etapa 3: 0 na plataforma 22, 1 na 37.</summary>
        public static float Phase3Progress(int platformIndex)
        {
            return Mathf.Clamp01((platformIndex - 22) / 15f);
        }

        public static float Phase3RunSpeed(int platformIndex, bool easyMode)
        {
            float normal = Mathf.Lerp(
                DarkRoomReturnLayout.RunSpeed,
                DarkRoomReturnLayout.EndRunSpeed,
                Phase3Progress(platformIndex));
            return RunSpeed(normal, easyMode);
        }

        public static float Phase3JumpHeight(int platformIndex)
        {
            return Mathf.Lerp(
                DarkRoomReturnLayout.JumpHeight,
                DarkRoomReturnLayout.EndJumpHeight,
                Phase3Progress(platformIndex));
        }
    }

    /// <summary>
    /// Contador puro da assistencia oculta por trecho (trecho = checkpoint
    /// ativo). Falhas so contam dentro do trecho atual; avancar para um
    /// trecho posterior zera o contador. Retries (morte ou manuais) nao
    /// zeram: quem chama so registra a falha e reaplica o preset efetivo.
    /// </summary>
    public sealed class SegmentAssistTracker
    {
        public int SegmentId { get; private set; }
        public int FailCount { get; private set; }

        public bool AssistActive(bool explicitEasyMode)
        {
            return !explicitEasyMode && FailCount >= DarkRoomBalanceTuning.AssistFailThreshold;
        }

        public bool EffectiveEasyMode(bool explicitEasyMode)
        {
            return explicitEasyMode || AssistActive(explicitEasyMode);
        }

        public void RegisterFailure()
        {
            FailCount++;
        }

        /// <summary>Avanco de checkpoint: so zera ao entrar num trecho posterior.</summary>
        public void AdvanceToSegment(int segmentId)
        {
            if (segmentId > SegmentId)
            {
                SegmentId = segmentId;
                FailCount = 0;
            }
        }

        public void Reset(int segmentId, int failCount)
        {
            SegmentId = segmentId;
            FailCount = Mathf.Max(0, failCount);
        }
    }
}
