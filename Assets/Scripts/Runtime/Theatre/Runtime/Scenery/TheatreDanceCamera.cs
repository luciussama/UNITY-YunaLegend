using UnityEngine;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Runtime
{
    public sealed class TheatreDanceCamera : MonoBehaviour
    {
        private void LateUpdate()
        {
            Camera view = GetComponent<Camera>();
            view.orthographicSize = TheatreDanceFraming.OrthoSize(view.aspect);
            transform.position = new Vector3(0f, 1.4f, -10f);
        }
    }
}
