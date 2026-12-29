using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BeachPrototype
{
    [DefaultExecutionOrder(-30)]
    public sealed class BeachBuilder : MonoBehaviour
    {
        private BeachFirstPerson player;
        private BeachInventory bag;
        private BeachHotbar hotbar;
        private Camera view;
        private Collider sand;
        private BeachBench preview;
        private Material tint;
        private Text hint;
        private float yaw;
        private float strikeUntil;
        private readonly Collider[] obstacles = new Collider[16];

        private void Start()
        {
            player = GetComponent<BeachFirstPerson>();
            hotbar = GetComponent<BeachHotbar>();
            bag = GetComponent<BeachInventory>();
            view = GetComponentInChildren<Camera>();
            sand = GameObject.Find("Sand Island")?.GetComponent<MeshCollider>();
            if (!sand || !view || !hotbar || !hotbar.isActiveAndEnabled)
            {
                enabled = false;
                return;
            }
            tint = new Material(Shader.Find("Universal Render Pipeline/Simple Lit"));
            tint.SetColor("_SpecColor", Color.black);
            var panel = BeachHotbar.CreateRect("Construction", hotbar.Hud);
            panel.anchorMin = panel.anchorMax = new Vector2(.5f, .5f);
            panel.anchoredPosition = new Vector2(0, 126);
            panel.sizeDelta = new Vector2(570, 72);
            BeachHotbar.AddImage(panel, new Color32(16, 40, 40, 224));
            hint = BeachHotbar.AddText("Instructions", panel, Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"),
                "", 18, Vector2.zero, Vector2.one);
            panel.gameObject.SetActive(false);
        }

        private void Update()
        {
            var keys = Keyboard.current;
            if (!hint || keys == null) return;
            var panel = hint.transform.parent.gameObject;
            if (strikeUntil > 0)
            {
                if (Time.time < strikeUntil)
                {
                    float t = 1f - (strikeUntil - Time.time) / .42f;
                    hotbar.SetAxePose(Mathf.Sin(Mathf.Clamp01(t * 2.5f) * Mathf.PI),
                        Mathf.Sin(Mathf.Clamp01((t - .32f) / .68f) * Mathf.PI));
                    return;
                }
                EndStrike();
            }
            if (player.GameplayInputBlocked || Cursor.lockState != CursorLockMode.Locked)
            {
                if (preview) Cancel();
                panel.SetActive(false);
                return;
            }

            Ray ray = view.ViewportPointToRay(new Vector3(.5f, .5f, 0));
            if (preview && (keys.bKey.wasPressedThisFrame || keys.escapeKey.wasPressedThisFrame))
            {
                Cancel();
                panel.SetActive(false);
                return;
            }
            if (!preview && keys.bKey.wasPressedThisFrame)
            {
                preview = new GameObject("Beach bench").AddComponent<BeachBench>();
                preview.Create(tint);
                yaw = transform.eulerAngles.y;
                player.Building = true;
                hotbar.ShowHand(false);
            }
            if (!preview)
            {
                BeachBench bench = Physics.Raycast(ray, out var hit, 2.5f, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore) ? hit.collider.GetComponent<BeachBench>() : null;
                bool nearby = bench && !bench.Finished && !bench.Busy;
                panel.SetActive(nearby);
                if (nearby)
                {
                    hint.text = "E — " + bench.NextStep;
                    if (keys.eKey.wasPressedThisFrame)
                    {
                        panel.SetActive(false);
                        player.Building = true;
                        hotbar.ShowMallet(true);
                        strikeUntil = Time.time + .42f;
                        bench.Advance();
                    }
                }
                return;
            }

            if (keys.rKey.wasPressedThisFrame) yaw += 15;
            var rotation = Quaternion.Euler(0, yaw, 0);
            bool clear = FindSite(ray, rotation, out Vector3 point);
            preview.transform.SetPositionAndRotation(point, rotation);
            int boards = bag.Count(BeachResource.Planks);
            int rope = bag.Count(BeachResource.Rope);
            bool ready = clear && boards >= 3 && rope >= 1;
            tint.SetColor("_BaseColor", ready ? new Color32(78, 218, 125, 255) : new Color32(238, 78, 57, 255));
            string action = !clear ? "Нужен ровный свободный песок до 4 м"
                : ready ? "ЛКМ — поставить" : "Не хватает материалов";
            panel.SetActive(true);
            hint.text = $"Лавочка     Доски {boards}/3     Верёвка {rope}/1\n{action}     R — поворот     Esc — отмена";
            if (ready && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && bag.TrySpendBench())
            {
                preview.Place();
                preview = null;
                Cancel();
                panel.SetActive(false);
            }
        }

        private bool FindSite(Ray ray, Quaternion rotation, out Vector3 point)
        {
            point = ray.GetPoint(3.8f);
            if (!Physics.Raycast(ray, out var hit, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return false;
            point = hit.point;
            if (hit.collider != sand || hit.normal.y < .98f || Vector3.Distance(view.transform.position, point) > 4f)
                return false;
            for (int i = 0; i < 4; i++)
            {
                Vector3 corner = point + rotation * new Vector3((i & 1) == 0 ? -.88f : .88f, .35f,
                    i < 2 ? -.32f : .43f);
                if (!sand.Raycast(new Ray(corner, Vector3.down), out var support, .7f)
                    || support.point.y < .23f || Mathf.Abs(point.y - support.point.y) > .115f)
                    return false;
            }
            int count = Physics.OverlapBoxNonAlloc(point + Vector3.up * .5f, new Vector3(.98f, .61f, .48f),
                obstacles, rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            if (count == obstacles.Length) return false;
            for (int i = 0; i < count; i++)
                if (obstacles[i] != sand) return false;
            return true;
        }

        private void EndStrike()
        {
            strikeUntil = 0;
            player.Building = false;
            if (hotbar) hotbar.ShowMallet(false);
        }

        private void Cancel()
        {
            if (preview) Destroy(preview.gameObject);
            preview = null;
            player.Building = false;
            player.BuildActionFrame = Time.frameCount;
            if (hotbar) hotbar.ShowHand(true);
        }

        private void OnDisable()
        {
            if (strikeUntil > 0) EndStrike();
            if (preview) Cancel();
            if (hint) hint.transform.parent.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (tint) Destroy(tint);
            if (hint) Destroy(hint.transform.parent.gameObject);
        }
    }
}
