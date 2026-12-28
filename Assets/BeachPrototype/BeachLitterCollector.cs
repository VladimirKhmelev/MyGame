using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BeachPrototype
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BeachHotbar), typeof(BeachInventory))]
    public sealed class BeachLitterCollector : MonoBehaviour
    {
        private const float PickupDistance = 2.2f;
        private const float PickupDuration = 0.35f;
        private const float GripTime = 0.16f;

        [SerializeField] private Camera viewCamera;

        private BeachHotbar hotbar;
        private BeachFirstPerson player;
        private BeachInventory inventory;
        private Image crosshair;
        private Text hint;
        private Text notice;
        private BeachInteractiveLitter pending;
        private bool collecting;
        private bool gripPassed;
        private float elapsed;
        private float noticeUntil;

        private void Awake()
        {
            hotbar = GetComponent<BeachHotbar>();
            player = GetComponent<BeachFirstPerson>();
            inventory = GetComponent<BeachInventory>();
            if (viewCamera == null)
                viewCamera = GetComponentInChildren<Camera>();
        }

        private void Start()
        {
            if (viewCamera == null || !hotbar.enabled)
            {
                enabled = false;
                return;
            }

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            RectTransform dot = CenteredRect("Pickup crosshair", Vector2.zero, new Vector2(5f, 5f));
            crosshair = BeachHotbar.AddImage(dot, new Color32(245, 239, 214, 235));
            hint = BeachHotbar.AddText("Hint", CenteredRect("Pickup prompt", new Vector2(0f, -30f),
                new Vector2(240f, 30f)), font, "ЛКМ — подобрать", 18, Vector2.zero, Vector2.one);
            notice = BeachHotbar.AddText("Count", CenteredRect("Pickup count", new Vector2(0f, -61f),
                new Vector2(330f, 30f)), font, string.Empty, 17, Vector2.zero, Vector2.one);
            hint.enabled = false;
            notice.enabled = false;
        }

        private void OnDisable()
        {
            EndPickup();
            if (crosshair != null)
                crosshair.enabled = false;
            if (hint != null)
                hint.enabled = false;
            if (notice != null)
                notice.enabled = false;
        }

        private void Update()
        {
            if (player == null)
                player = GetComponent<BeachFirstPerson>();
            bool playInput = !player.GameplayInputBlocked && Cursor.lockState == CursorLockMode.Locked
                && !(Keyboard.current?.escapeKey.wasPressedThisFrame ?? false);
            bool canPickUp = playInput && hotbar.isActiveAndEnabled && hotbar.SelectedTool == BeachHotbar.Tool.Grabber;
            crosshair.enabled = playInput;
            notice.enabled = playInput && Time.time < noticeUntil;
            if (!canPickUp)
            {
                EndPickup();
                hint.enabled = false;
                return;
            }

            BeachInteractiveLitter target = FindTarget();
            hint.enabled = !collecting && target != null;
            if (!collecting)
            {
                if (target == null || !(Mouse.current?.leftButton.wasPressedThisFrame ?? false))
                    return;
                pending = target;
                elapsed = 0f;
                gripPassed = false;
                collecting = true;
                hint.enabled = false;
            }

            elapsed += Time.deltaTime;
            if (!gripPassed && elapsed >= GripTime)
            {
                gripPassed = true;
                if (!CanReachPending() || !pending.TryCollect(out BeachResource resource))
                {
                    EndPickup();
                    return;
                }

                int total = inventory.Add(resource, 1);
                ShowNotice(resource, 1, total);
            }

            if (elapsed >= PickupDuration)
            {
                EndPickup();
                return;
            }

            float reach = Mathf.Sin(elapsed / PickupDuration * Mathf.PI);
            float grip = Mathf.SmoothStep(0f, 1f, (elapsed - 0.08f) / (GripTime - 0.08f))
                * (1f - Mathf.SmoothStep(0f, 1f, (elapsed - 0.22f) / 0.13f));
            hotbar.SetGrabberPose(reach, grip);
        }

        internal void ShowNotice(BeachResource resource, int amount, int total)
        {
            if (notice == null)
                return;
            notice.text = $"+{amount}  {BeachInventory.DisplayName(resource)}  ·  Всего {total}";
            noticeUntil = Time.time + 1.25f;
        }

        private bool CanReachPending()
        {
            if (pending == null || !pending.isActiveAndEnabled)
                return false;
            BoxCollider collider = pending.GetComponent<BoxCollider>();
            Vector3 from = viewCamera.transform.position;
            Vector3 offset = collider.bounds.center - from;
            float distance = offset.magnitude;
            if (distance > PickupDistance + 0.15f)
                return false;
            return Physics.Raycast(from, offset.normalized, out RaycastHit hit, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide) && hit.collider == collider;
        }

        private void EndPickup()
        {
            if (!collecting)
                return;
            collecting = false;
            pending = null;
            if (hotbar.SelectedTool == BeachHotbar.Tool.Grabber)
                hotbar.SetGrabberPose(0f, 0f);
        }

        private BeachInteractiveLitter FindTarget()
        {
            Ray ray = viewCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            return Physics.Raycast(ray, out RaycastHit hit, PickupDistance, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Collide)
                && hit.collider.TryGetComponent(out BeachInteractiveLitter litter) && litter.isActiveAndEnabled
                ? litter : null;
        }

        private RectTransform CenteredRect(string name, Vector2 position, Vector2 size)
        {
            RectTransform rect = BeachHotbar.CreateRect(name, hotbar.Hud);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }
    }
}
