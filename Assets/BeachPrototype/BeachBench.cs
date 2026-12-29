using System.Collections;
using UnityEngine;
namespace BeachPrototype
{
    public sealed class BeachBench : MonoBehaviour
    {
        private Transform[] stages;
        private BoxCollider footprint;
        private int stage;
        internal bool Busy { get; private set; }
        internal bool Finished => stage == 3;

        internal void Create(Transform[] parts)
        {
            footprint = gameObject.AddComponent<BoxCollider>();
            footprint.enabled = false;
            footprint.center = new Vector3(0, .51f, .05f);
            footprint.size = new Vector3(1.86f, 1.02f, .75f);
            stages = parts;
            foreach (Transform group in stages) group.SetParent(transform, false);
        }

        internal void Place()
        {
            footprint.enabled = true;
            Advance();
        }

        internal void Advance()
        {
            if (!Busy && !Finished) StartCoroutine(Assemble(stages[stage++]));
        }

        private IEnumerator Assemble(Transform group)
        {
            Busy = true;
            group.gameObject.SetActive(true);
            for (float t = 0; t < 1; t += Time.deltaTime / .42f)
            {
                group.localPosition = Vector3.up * (.24f * (1f - Mathf.SmoothStep(0, 1, t)));
                group.localRotation = Quaternion.Euler(0, 0, (1 - t) * 7f);
                yield return null;
            }
            group.localPosition = Vector3.zero;
            group.localRotation = Quaternion.identity;
            Busy = false;
        }
    }
}
