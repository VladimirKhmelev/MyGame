using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BeachPrototype
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BeachHotbar), typeof(BeachInventory), typeof(BeachFirstPerson))]
    public sealed class BeachPalmChopper : MonoBehaviour
    {
        private const float Reach = 2.5f;
        private const float WindupDuration = 0.16f;
        private const float ImpactTime = 0.27f;
        private const float SwingDuration = 0.57f;

        private BeachHotbar hotbar;
        private BeachFirstPerson player;
        private BeachInventory inventory;
        private BeachLitterCollector feedback;
        private Camera view;
        private Text hint;
        private BeachChoppablePalm pending;
        private bool swinging;
        private bool impactPassed;
        private float elapsed;

        private void Start()
        {
            hotbar = GetComponent<BeachHotbar>();
            player = GetComponent<BeachFirstPerson>();
            inventory = GetComponent<BeachInventory>();
            feedback = GetComponent<BeachLitterCollector>();
            view = GetComponentInChildren<Camera>();
            if (view == null || !hotbar.isActiveAndEnabled)
            {
                enabled = false;
                return;
            }

            RectTransform prompt = BeachHotbar.CreateRect("Palm chopping prompt", hotbar.Hud);
            prompt.anchorMin = prompt.anchorMax = new Vector2(0.5f, 0.5f);
            prompt.anchoredPosition = new Vector2(0f, -30f);
            prompt.sizeDelta = new Vector2(460f, 30f);
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            hint = BeachHotbar.AddText("Hint", prompt, font, "ЛКМ — рубить", 18, Vector2.zero, Vector2.one);
            hint.enabled = false;
        }

        private void OnDisable()
        {
            EndSwing();
            if (hint != null)
                hint.enabled = false;
        }

        private void Update()
        {
            bool canSwing = !player.ToolsBlocked && Cursor.lockState == CursorLockMode.Locked
                && !(Keyboard.current?.escapeKey.wasPressedThisFrame ?? false)
                && hotbar.isActiveAndEnabled;
            bool axe = hotbar.SelectedTool == BeachHotbar.Tool.Axe;
            if (!canSwing || (swinging && !axe))
            {
                EndSwing();
                hint.enabled = false;
                return;
            }

            if (!swinging)
            {
                pending = FindPalm();
                if (pending && pending.CanGrow)
                {
                    hint.enabled = true;
                    hint.text = inventory.Count(BeachResource.Fertilizer) > 0
                        ? "T — вырастить пальму  •  1 удобрение" : "Удобрение у купца  •  3 макулатуры";
                    if (Keyboard.current?.tKey.wasPressedThisFrame == true && pending.Plant(inventory))
                        hint.enabled = false;
                    return;
                }
                hint.enabled = axe && pending && pending.CanChop;
                if (!hint.enabled) return;
                hint.text = $"ЛКМ — рубить  •  {pending.Boards} доски";
                if (!(Mouse.current?.leftButton.wasPressedThisFrame ?? false))
                    return;
                swinging = true;
                impactPassed = false;
                elapsed = 0f;
                hint.enabled = false;
            }

            elapsed += Time.deltaTime;
            if (!impactPassed && elapsed >= ImpactTime)
            {
                impactPassed = true;
                if (pending != null && FindPalm() == pending)
                    pending.Strike(transform.position, inventory, feedback);
            }

            if (elapsed >= SwingDuration)
            {
                EndSwing();
                return;
            }

            float windup = Mathf.SmoothStep(0f, 1f, elapsed / WindupDuration)
                * (1f - Mathf.SmoothStep(0f, 1f, (elapsed - WindupDuration) / (ImpactTime - WindupDuration)));
            float strike = Mathf.SmoothStep(0f, 1f, (elapsed - WindupDuration) / (ImpactTime - WindupDuration))
                * (1f - Mathf.SmoothStep(0f, 1f, (elapsed - ImpactTime) / (SwingDuration - ImpactTime)));
            hotbar.SetAxePose(windup, strike);
        }

        private BeachChoppablePalm FindPalm()
        {
            Ray ray = view.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            return Physics.Raycast(ray, out RaycastHit hit, Reach, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore)
                && hit.collider.TryGetComponent(out BeachChoppablePalm palm) ? palm : null;
        }

        private void EndSwing()
        {
            if (!swinging)
                return;
            swinging = false;
            pending = null;
            if (hotbar.SelectedTool == BeachHotbar.Tool.Axe)
                hotbar.SetAxePose(0f, 0f);
        }
    }
}
