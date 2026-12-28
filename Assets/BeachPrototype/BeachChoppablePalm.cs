using UnityEngine;

namespace BeachPrototype
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CapsuleCollider))]
    public sealed class BeachChoppablePalm : MonoBehaviour
    {
        private const float FallDuration = 1.05f;
        private const int BoardsPerPalm = 3;

        [SerializeField] private Transform fallingTree;
        [SerializeField] private Transform notch;
        [SerializeField] private GameObject firstNotch;
        [SerializeField] private GameObject secondNotch;
        [SerializeField] private GameObject stumpTop;
        [SerializeField] private float baseHeight;

        private int hits;
        private float fallTime;
        private Vector3 fallAxis;
        private BeachInventory rewardInventory;
        private BeachLitterCollector rewardNotice;

        public bool CanChop => isActiveAndEnabled && fallingTree != null && hits < 3;

        public void Configure(Transform tree, Transform cut, GameObject mark1, GameObject mark2,
            GameObject exposedStump, float trunkBaseHeight)
        {
            fallingTree = tree;
            notch = cut;
            firstNotch = mark1;
            secondNotch = mark2;
            stumpTop = exposedStump;
            baseHeight = trunkBaseHeight;
        }

        internal void Strike(Vector3 attacker, BeachInventory inventory, BeachLitterCollector feedback)
        {
            if (!CanChop)
                return;

            Vector3 towardAttacker = Vector3.ProjectOnPlane(attacker - notch.position, transform.up).normalized;
            if (towardAttacker == Vector3.zero)
                towardAttacker = transform.forward;
            if (hits == 0)
                notch.rotation = Quaternion.LookRotation(towardAttacker, transform.up);

            hits++;
            firstNotch.SetActive(hits == 1);
            secondNotch.SetActive(hits == 2);
            if (hits != 3)
                return;

            stumpTop.SetActive(true);
            fallAxis = Vector3.Cross(transform.up, -towardAttacker).normalized;
            rewardInventory = inventory;
            rewardNotice = feedback;

            CapsuleCollider collider = GetComponent<CapsuleCollider>();
            float stumpHeight = fallingTree.localPosition.y - baseHeight;
            collider.radius = Mathf.Min(collider.radius, stumpHeight * 0.5f);
            collider.height = stumpHeight;
            collider.center = Vector3.up * (baseHeight + stumpHeight * 0.5f);
        }

        private void Update()
        {
            if (hits != 3 || fallTime >= FallDuration)
                return;

            fallTime = Mathf.Min(fallTime + Time.deltaTime, FallDuration);
            float t = fallTime / FallDuration;
            fallingTree.rotation = Quaternion.AngleAxis(88f * t * t, fallAxis) * transform.rotation;
            if (fallTime < FallDuration)
                return;

            fallingTree.gameObject.SetActive(false);
            if (rewardInventory == null)
                return;
            int total = rewardInventory.Add(BeachResource.Planks, BoardsPerPalm);
            if (rewardNotice != null)
                rewardNotice.ShowNotice(BeachResource.Planks, BoardsPerPalm, total);
        }
    }
}
