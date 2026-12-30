using UnityEngine;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Runtime
{
    public sealed class TheatreMovingSupportView : MonoBehaviour
    {
        [SerializeField] private int index;
        [SerializeField] private float baseY;
        [SerializeField] private TheatreActOneController actOne;

        public int SupportIndex => index;

        public void Bind(int supportIndex, TheatreActOneController controller)
        {
            index = supportIndex;
            baseY = transform.position.y;
            actOne = controller;
        }

        private void LateUpdate()
        {
            if (actOne == null || actOne.Clock == null)
            {
                return;
            }
            Vector3 position = transform.position;
            position.y = baseY + TheatreMovingSupport.OffsetAt(index, actOne.Clock, actOne.MusicTimeSeconds);
            transform.position = position;
        }
    }
}
