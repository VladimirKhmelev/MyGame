using UnityEngine;

namespace BeachPrototype
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CapsuleCollider))]
    public sealed class BeachChoppablePalm : MonoBehaviour
    {
        private const float FallDuration = 1.05f;
        private const float GrowDuration = 5f;
        [SerializeField] private int boards = 3;
        public int Boards => boards;

        [SerializeField] private Transform fallingTree;
        [SerializeField] private Transform notch;
        [SerializeField] private GameObject firstNotch;
        [SerializeField] private GameObject secondNotch;
        [SerializeField] private GameObject stumpTop;
        [SerializeField] private float baseHeight;

        private int hits;
        private float fallTime;
        private float growth;
        private CapsuleCollider trunk;
        private Vector3 originalCenter;
        private float originalRadius, originalHeight;
        private Vector3 fallAxis;
        private BeachInventory rewardInventory;
        private BeachLitterCollector rewardNotice;

        public bool CanChop => isActiveAndEnabled && fallingTree != null && hits < 3;
        public bool CanGrow => hits == 3 && fallTime >= FallDuration && growth == 0;

        private void Awake()
        {
            trunk = GetComponent<CapsuleCollider>();
            originalCenter = trunk.center;
            originalRadius = trunk.radius;
            originalHeight = trunk.height;
        }

        public void Configure(Transform tree, Transform cut, GameObject mark1, GameObject mark2,
            GameObject exposedStump, float trunkBaseHeight, int yieldCount)
        {
            fallingTree = tree;
            notch = cut;
            firstNotch = mark1;
            secondNotch = mark2;
            stumpTop = exposedStump;
            baseHeight = trunkBaseHeight;
            boards = yieldCount;
        }

        internal bool Plant(BeachInventory inventory)
        {
            if (!CanGrow || !inventory.UseFertilizer()) return false;
            growth = .001f;
            notch.localRotation = Quaternion.identity;
            firstNotch.SetActive(false);
            secondNotch.SetActive(false);
            stumpTop.SetActive(false);
            fallingTree.localRotation = Quaternion.identity;
            fallingTree.localScale = Vector3.one * .09f;
            fallingTree.gameObject.SetActive(true);
            return true;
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

            float stumpHeight = fallingTree.localPosition.y - baseHeight;
            trunk.radius = Mathf.Min(trunk.radius, stumpHeight * 0.5f);
            trunk.height = stumpHeight;
            trunk.center = Vector3.up * (baseHeight + stumpHeight * 0.5f);
        }

        private void Update()
        {
            if (growth > 0)
            {
                growth = Mathf.Min(1, growth + Time.deltaTime / GrowDuration);
                float height = Mathf.SmoothStep(.09f, 1, growth);
                float spread = Mathf.SmoothStep(.09f, 1, Mathf.Sqrt(growth));
                fallingTree.localScale = new Vector3(spread,height,spread);
                if (growth >= 1)
                {
                    trunk.height = originalHeight;
                    trunk.radius = originalRadius;
                    trunk.center = originalCenter;
                    growth = fallTime = 0;
                    hits = 0;
                }
                return;
            }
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
            int total = rewardInventory.Add(BeachResource.Planks, boards);
            if (rewardNotice != null)
                rewardNotice.ShowNotice(BeachResource.Planks, boards, total);
        }
    }
}
