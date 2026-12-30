using UnityEngine;

namespace YunaLegend.Theatre.Runtime
{
    /// <summary>Visual cable between a support attachment and the fixed overhead rigging.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class TheatreSuspensionView : MonoBehaviour
    {
        [SerializeField] private Transform support;
        [SerializeField] private Vector3 localAttachment;
        [SerializeField] private float riggingTopY;
        [SerializeField] private SpriteRenderer cable;

        public float RiggingTopY => riggingTopY;
        public Vector3 Attachment => support.TransformPoint(localAttachment);

        public void Bind(Transform anchor, Vector3 attachment, float topY)
        {
            support = anchor;
            localAttachment = support.InverseTransformPoint(attachment);
            riggingTopY = topY;
            cable = GetComponent<SpriteRenderer>();
            Refresh();
        }

        public void Refresh()
        {
            Vector3 attachment = Attachment;
            float length = riggingTopY - attachment.y;
            transform.position = new Vector3(attachment.x, attachment.y + length * 0.5f, attachment.z);
            Vector3 scale = transform.localScale;
            scale.y = length / (cable.sprite.bounds.size.y * support.lossyScale.y);
            transform.localScale = scale;
        }

        private void LateUpdate()
        {
            Refresh();
        }
    }
}
