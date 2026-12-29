using UnityEngine;

namespace BeachPrototype
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider))]
    public sealed class BeachInteractiveLitter : MonoBehaviour
    {
        [SerializeField] private BeachResource resource;
        internal BeachResource Resource => resource;

        public void Configure(BeachResource value) => resource = value;

        public bool TryCollect(out BeachResource collectedResource)
        {
            collectedResource = resource;
            if (!isActiveAndEnabled)
                return false;
            gameObject.SetActive(false);
            return true;
        }
    }
}
