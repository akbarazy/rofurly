using UnityEngine;

namespace Rofurly.Room
{
    /// <summary>
    /// Menampilkan kotak penanda transparan khusus di Scene View (tidak terlihat saat Play)
    /// agar area larangan bukaan pintu (DoorClearanceZone) mudah dilihat saat mengedit prefab kamar.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class DoorClearanceGizmo : MonoBehaviour
    {
        [SerializeField] private Color fillColor = new Color(1f, 0.45f, 0.1f, 0.18f);
        [SerializeField] private Color wireColor = new Color(1f, 0.55f, 0.15f, 0.85f);

        private void OnDrawGizmos()
        {
            BoxCollider box = GetComponent<BoxCollider>();
            if (box == null)
            {
                return;
            }

            Matrix4x4 previousMatrix = Gizmos.matrix;
            Gizmos.matrix = transform.localToWorldMatrix;

            Gizmos.color = fillColor;
            Gizmos.DrawCube(box.center, box.size);

            Gizmos.color = wireColor;
            Gizmos.DrawWireCube(box.center, box.size);

            Gizmos.matrix = previousMatrix;
        }
    }
}
