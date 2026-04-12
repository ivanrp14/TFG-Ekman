using UnityEngine;

namespace TfgVrEkman.VR
{
    public sealed class TeleportManager : MonoBehaviour
    {
        [SerializeField] private Transform xrOrigin;

        public void TeleportTo(Transform destination)
        {
            if (xrOrigin != null && destination != null)
            {
                xrOrigin.position = destination.position;
            }
        }
    }
}
