using UnityEngine;
using YunaLegend.DreamWorld.Core;

namespace YunaLegend.DreamWorld.Runtime
{
    /// <summary>
    /// Camera 2.5D lateral com antecipacao de olhar, enquadramento cinematografico na abertura
    /// e acompanhamento vertical suave durante a escalada e o voo planado na folha.
    /// </summary>
    public sealed class DreamWorldCameraController : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        [SerializeField] private float distanceZ = -11.5f;
        [SerializeField] private float smoothTime = 5.5f;

        private bool initialized;

        public void Configure(Camera cam)
        {
            targetCamera = cam;
        }

        public void SnapTo(DreamWorldSimulation sim)
        {
            if (sim == null)
            {
                return;
            }

            Vector3 desired = ComputeDesiredPosition(sim);
            transform.position = desired;
            transform.rotation = ComputeDesiredRotation(sim);
            initialized = true;
        }

        public void UpdateCamera(DreamWorldSimulation sim, float dt)
        {
            if (sim == null)
            {
                return;
            }

            if (!initialized)
            {
                SnapTo(sim);
                return;
            }

            Vector3 desired = ComputeDesiredPosition(sim);
            float t = 1f - Mathf.Exp(-smoothTime * Mathf.Max(0.001f, dt));
            transform.position = Vector3.Lerp(transform.position, desired, t);
            transform.rotation = Quaternion.Slerp(transform.rotation, ComputeDesiredRotation(sim), t);
        }

        private Vector3 ComputeDesiredPosition(DreamWorldSimulation sim)
        {
            Vector3 yunaPos = DreamWorldCoordinates.ToWorldPoint(sim.X, sim.Y, 0f);
            float lookAheadX = 2.6f;
            float offsetY = 1.6f;
            float z = distanceZ;

            if (sim.Phase == DreamWorldPhase.Opening)
            {
                lookAheadX = -0.35f;
                offsetY = 1.45f;
                z = -8.6f;
            }
            else if (sim.Phase == DreamWorldPhase.Gliding || sim.Phase == DreamWorldPhase.GlideGust)
            {
                lookAheadX = 4.2f;
                offsetY = 0.6f;
                z = -13.5f;
            }
            else if (sim.Phase == DreamWorldPhase.Climbing)
            {
                lookAheadX = 2.8f;
                offsetY = 1.2f;
                z = -12.0f;
            }

            return new Vector3(yunaPos.x + lookAheadX, yunaPos.y + offsetY, z);
        }

        private Quaternion ComputeDesiredRotation(DreamWorldSimulation sim)
        {
            float pitch = sim.Phase == DreamWorldPhase.Opening ? 4.5f : 3.2f;
            float yaw = sim.Phase == DreamWorldPhase.Gliding ? 3.5f : 2.0f;
            return Quaternion.Euler(pitch, yaw, 0f);
        }
    }
}
