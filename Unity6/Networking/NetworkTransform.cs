#if FUSION_2_0_OR_NEWER
#else
using UnityEngine;
namespace QuantumScatter
{
    public class NetworkTransform : MonoBehaviour
    {
        public bool IsValid { get { return true; } }
        public void Teleport(Vector3? position, Quaternion rotation)
        {
            if (position != null)
                transform.position = position ?? Vector3.zero;
            if (rotation != null)
                transform.rotation = rotation;
        }
    }
}
#endif