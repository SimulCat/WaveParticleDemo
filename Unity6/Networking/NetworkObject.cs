#if FUSION_2_0_OR_NEWER
#else
using UnityEngine;
namespace QuantumScatter
{
    public class NetworkObject : MonoBehaviour
    {
        public bool IsValid { get { return true; } }
        public bool HasStateAuthority { get { return true; } }

        public bool RequestStateAuthority()
        {
            return true;
        }

    }
}
#endif