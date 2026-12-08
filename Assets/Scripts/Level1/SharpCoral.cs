using UnityEngine;

namespace OceanEscape
{
    [RequireComponent(typeof(PolygonCollider2D))]
    public sealed class SharpCoral : MonoBehaviour
    {
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.attachedRigidbody != null &&
                other.attachedRigidbody.TryGetComponent(out BeachRun beachRun))
                beachRun.HitSharpCoral();
        }
    }
}
