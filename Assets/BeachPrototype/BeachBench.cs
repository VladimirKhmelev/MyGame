using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BeachPrototype
{
    public sealed class BeachBench : MonoBehaviour
    {
        private readonly Transform[] stages = new Transform[3];
        private BoxCollider footprint;
        private Material wood;
        private readonly List<(MeshRenderer renderer, Color32 color)> parts = new();
        private int stage;
        internal bool Busy { get; private set; }
        internal bool Finished => stage == 3;
        internal string NextStep => stage == 1 ? "собрать каркас" : "закрепить сиденье и спинку";

        internal void Create(Material preview)
        {
            footprint = gameObject.AddComponent<BoxCollider>();
            footprint.enabled = false;
            footprint.center = new Vector3(0, .51f, .05f);
            footprint.size = new Vector3(1.86f, 1.02f, .75f);
            wood = new Material(preview);
            Color32 teak = new Color32(164, 87, 43, 255);
            Color32 honey = new Color32(228, 149, 74, 255);
            Color32 cord = new Color32(244, 211, 142, 255);
            Color32 trim = new Color32(33, 118, 112, 255);
            for (int i = 0; i < 3; i++)
            {
                stages[i] = new GameObject(new[] { "Legs", "Frame", "Slats" }[i]).transform;
                stages[i].SetParent(transform, false);
            }
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * .69f;
                foreach (int end in new[] { -1, 1 })
                {
                    Part(0, x, .14f, end * .216f, .115f, .55f, .114f, teak, -end * 6f);
                    Part(0, x, .30f, end * .199f, .124f, .055f, .124f, cord, -end * 6f);
                }
                Part(1, x, .397f, 0, .14f, .09f, .66f, trim);
                Part(1, x, .70f, .30f, .096f, .73f, .09f, teak, 11);
                Part(1, 0, .34f, side * .20f, 1.48f, .10f, .085f, teak);
                for (int j = 0; j < 3; j++)
                    Part(2, x, .52f + .029f * j, .265f + .006f * j, .11f, .026f, .105f, cord, 11);
            }
            for (int i = 0; i < 4; i++)
                Part(2, 0, .477f, -.24f + i * .155f, 1.86f, .068f, .143f,
                    i % 2 == 0 ? honey : new Color32(210, 128, 62, 255));
            for (int i = 0; i < 2; i++)
                Part(2, 0, .76f + i * .19f, .235f + i * .037f, 1.84f, .17f, .065f, i == 0 ? honey : trim, 11);

            void Part(int group, float x, float y, float z, float w, float h, float d, Color32 color, float tilt = 0)
            {
                var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
                var col = part.GetComponent<Collider>();
                col.enabled = false;
                Destroy(col);
                part.transform.SetParent(stages[group], false);
                part.transform.localPosition = new Vector3(x, y, z);
                part.transform.localScale = new Vector3(w, h, d);
                part.transform.localRotation = Quaternion.Euler(tilt, 0, 0);
                var renderer = part.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = preview;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                parts.Add((renderer, color));
            }
        }

        internal void Place()
        {
            foreach (var (renderer, color) in parts)
            {
                renderer.sharedMaterial = wood;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                var block = new MaterialPropertyBlock();
                block.SetColor("_BaseColor", color);
                renderer.SetPropertyBlock(block);
            }
            parts.Clear();
            foreach (Transform group in stages) group.gameObject.SetActive(false);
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

        private void OnDestroy() => Destroy(wood);
    }
}
