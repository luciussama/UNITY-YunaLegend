using UnityEngine;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Runtime
{
    /// <summary>
    /// Facepalm dos atores na interrupção. v4.2: a pose é calculada pela
    /// geometria de cada ator — origem no ombro, escala derivada do tamanho
    /// real da textura e rotação que leva a mão ao centro do rosto.
    /// (No v4 o braço da Yuna era reutilizado com escala fixa 0,6: com a
    /// textura de 345 px a 100 ppu, a mão viajava ~1,86 un a partir do
    /// peito e pousava no meio da testa.)
    /// </summary>
    public sealed class TheatreFacepalmView : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        [SerializeField] private SpriteRenderer facepalmPose;
        private Quaternion restRotation;
        private Vector3 restPosition;
        private float age = -1f;
        private Transform arm;
        private Vector3 armShoulder;
        private float armRestAngle;
        private float armReachAngle;

        public void Bind(Transform target, SpriteRenderer pose)
        {
            Bind(target, pose, 1.55f, true);
        }

        public void Bind(Transform target, SpriteRenderer pose, float actorHeight, bool originAtFeet)
        {
            visual = target;
            facepalmPose = pose;
            float baseOffset = originAtFeet ? 0f : -actorHeight * 0.5f;
            // Ombro e centro do rosto no espaço local do ator, proporcionais
            // à altura dele (atrizes 1,55; maestrina 2,6).
            armShoulder = new Vector3(0.10f * actorHeight, baseOffset + 0.73f * actorHeight, 0f);
            Vector3 faceCenter = new Vector3(0f, baseOffset + 0.84f * actorHeight, 0f);
            Vector2 reach = new Vector2(faceCenter.x - armShoulder.x, faceCenter.y - armShoulder.y);
            float armLength = reach.magnitude * 1.15f;
            // O sprite tem pivô (0,5; 0,9): a mão fica a 0,9 do comprimento
            // da textura a partir da origem, apontando para −Y local.
            // R(θ)·(0,−1) = (sen θ, −cos θ) deve alinhar com o alcance.
            Vector2 direction = reach.normalized;
            armReachAngle = Mathf.Atan2(direction.x, -direction.y) * Mathf.Rad2Deg;
            armRestAngle = 16f;
            ArmLengthWorld = armLength;
        }

        private float ArmLengthWorld { get; set; } = 0.34f;

        public void Play()
        {
            if (age < 0f)
            {
                restRotation = visual.localRotation;
                restPosition = visual.localPosition;
            }
            if (arm == null)
            {
                Texture2D texture = Resources.Load<Texture2D>("Theatre/YunaRig2D/yuna_arm_front");
                if (texture != null)
                {
                    var go = new GameObject("FacepalmArm_ReusedRigPart");
                    arm = go.transform;
                    arm.SetParent(visual, false);
                    var renderer = go.AddComponent<SpriteRenderer>();
                    renderer.sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .9f), 100f);
                    renderer.sortingOrder = 22;
                    // Escala para a mão percorrer exatamente ombro→rosto.
                    float handDistanceAtScaleOne = 0.9f * (texture.height / 100f);
                    float scale = ArmLengthWorld / handDistanceAtScaleOne;
                    arm.localScale = Vector3.one * scale;
                    arm.localPosition = armShoulder;
                    arm.localRotation = Quaternion.Euler(0f, 0f, armRestAngle);
                    go.SetActive(false);
                }
            }
            if (arm != null)
            {
                arm.gameObject.SetActive(true);
                arm.localPosition = armShoulder;
                arm.localRotation = Quaternion.Euler(0f, 0f, armRestAngle);
            }
            age = 0f;
        }

        private void LateUpdate()
        {
            if (age < 0f || visual == null)
            {
                return;
            }
            age += Time.deltaTime;
            if (arm != null)
            {
                float reach = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(age / .65f));
                float arc = Mathf.Sin(reach * Mathf.PI);
                arm.localPosition = armShoulder + new Vector3(0.05f * arc, 0.03f * arc, 0f);
                arm.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(armRestAngle, armReachAngle, reach));
            }
            float envelope = Mathf.Sin(Mathf.Clamp01(age / TheatreRhythmRules.DisturbanceSeconds) * Mathf.PI);
            visual.localRotation = restRotation * Quaternion.Euler(0f, 0f, envelope * (12f + Mathf.Sin(age * 19f) * 7f));
            visual.localPosition = restPosition + Vector3.down * (0.12f * envelope);
            if (facepalmPose != null)
            {
                facepalmPose.enabled = facepalmPose.sprite != null;
            }
            if (age >= TheatreRhythmRules.DisturbanceSeconds)
            {
                visual.localRotation = restRotation;
                visual.localPosition = restPosition;
                if (facepalmPose != null)
                {
                    facepalmPose.enabled = false;
                }
                if (arm != null)
                {
                    arm.gameObject.SetActive(false);
                }
                age = -1f;
            }
        }
    }
}
