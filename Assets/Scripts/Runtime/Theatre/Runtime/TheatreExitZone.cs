using UnityEngine;

namespace YunaLegend.Theatre.Runtime
{
    public sealed class TheatreExitZone : MonoBehaviour
    {
        [SerializeField] private TheatreStageDirector director;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other == null || director == null)
            {
                return;
            }

            if (other.GetComponent<TheatrePlayerController>() != null)
            {
                director.OnPlayerReachedExit();
            }
        }
    }
}
