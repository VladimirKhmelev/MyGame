using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BeachPrototype
{
    [DefaultExecutionOrder(-50)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BeachInventory), typeof(BeachHotbar), typeof(BeachFirstPerson))]
    public sealed class BeachInventoryPanel : MonoBehaviour
    {
        private static readonly Color32 Accent = new Color32(239, 213, 144, 255);
        private static readonly Color32 Muted = new Color32(168, 188, 178, 255);
        private readonly Dictionary<BeachResource, Text> counts = new Dictionary<BeachResource, Text>();
        private BeachInventory inventory;
        private BeachFirstPerson player;
        private GameObject overlay;
        private bool restoreCursorLock;
        private Text feedback;

        private void Start()
        {
            player = GetComponent<BeachFirstPerson>();
            inventory = GetComponent<BeachInventory>();
            BeachHotbar hotbar = GetComponent<BeachHotbar>();
            if (!hotbar.isActiveAndEnabled)
            {
                enabled = false;
                return;
            }

            CreateOverlay(hotbar.Hud);
            inventory.QuantityChanged += UpdateQuantity;
            foreach (BeachResource resource in counts.Keys)
                UpdateQuantity(resource, inventory.Count(resource));
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return;

            if (overlay.activeSelf)
            {
                if (keyboard.tabKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)
                    Close();
                else if (keyboard.cKey.wasPressedThisFrame) Recycle(BeachResource.PlasticWaste);
                else if (keyboard.vKey.wasPressedThisFrame) Recycle(BeachResource.RecycledPlastic);
                else if (keyboard.gKey.wasPressedThisFrame) Recycle(BeachResource.Glass);
                else if (keyboard.fKey.wasPressedThisFrame)
                {
                    if (inventory.HasAxe) feedback.text = "Топор уже в слоте 2";
                    else if (inventory.TryCraftAxe())
                    {
                        GetComponent<BeachHotbar>().EquipAxe();
                        feedback.text = "Каменный топор готов • слот 2";
                    }
                    else feedback.text = "Нужно 3 камня и 1 верёвка";
                }
            }
            else if (keyboard.tabKey.wasPressedThisFrame)
            {
                restoreCursorLock = Cursor.lockState == CursorLockMode.Locked;
                player.SetGameplayInputBlocked(true);
                BeachFirstPerson.SetCursorLock(false);
                overlay.SetActive(true);
                feedback.text = "B — показать участки   •   E — улучшить рядом";
            }
        }

        private void Recycle(BeachResource source)
        {
            feedback.text = inventory.TryRecycle(source)
                ? (source == BeachResource.PlasticWaste ? "+1 переработанный пластик" : "+1 верёвка")
                : "Не хватает ресурса — " + BeachInventory.DisplayName(source);
        }

        private void OnDisable()
        {
            if (overlay != null && overlay.activeSelf)
                Close();
        }

        private void OnDestroy()
        {
            if (inventory != null)
                inventory.QuantityChanged -= UpdateQuantity;
            if (overlay != null)
                Destroy(overlay);
        }

        private void Close()
        {
            overlay.SetActive(false);
            if (player == null)
                return;
            player.SetGameplayInputBlocked(false);
            BeachFirstPerson.SetCursorLock(restoreCursorLock && player.isActiveAndEnabled && Application.isFocused);
        }

        private void CreateOverlay(Transform hud)
        {
            RectTransform shade = BeachHotbar.CreateRect("Inventory overlay", hud);
            shade.anchorMin = Vector2.zero;
            shade.anchorMax = Vector2.one;
            shade.offsetMin = shade.offsetMax = Vector2.zero;
            BeachHotbar.AddImage(shade, new Color32(7, 17, 18, 115));
            overlay = shade.gameObject;

            RectTransform panel = BeachHotbar.CreateRect("Inventory panel", shade);
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition = new Vector2(0f, 16f);
            panel.sizeDelta = new Vector2(468f, 600f);
            BeachHotbar.AddImage(panel, new Color32(22, 38, 36, 250));
            BeachHotbar.AddImage(PlaceRect("Header rule", panel, 24f, 64f, 420f, 1f),
                new Color32(138, 161, 145, 130));

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            AddLabel("Инвентарь", panel, font, 25, 24f, 13f, 420f, 45f, TextAnchor.MiddleLeft);

            int row = 0;
            foreach (BeachResource resource in Enum.GetValues(typeof(BeachResource)))
            {
                float y = 76f + row * 41f;
                if (row % 2 == 0)
                    BeachHotbar.AddImage(PlaceRect("Resource row", panel, 24f, y, 420f, 37f),
                        new Color32(51, 74, 67, 140));
                AddLabel(BeachInventory.DisplayName(resource), panel, font, 18, 36f, y, 305f, 37f,
                    TextAnchor.MiddleLeft);
                counts.Add(resource, AddLabel("0", panel, font, 19, 350f, y, 81f, 37f, TextAnchor.MiddleRight));
                row++;
            }

            AddLabel("C    3 пластиковых отхода → 1 пластик\nV    2 пластика → 1 верёвка\nG    2 стеклобоя → 1 верёвка\nF    3 камня + 1 верёвка → каменный топор",
                panel, font, 17, 36f, 408f, 408f, 102f, TextAnchor.MiddleLeft);
            feedback = AddLabel("", panel, font, 16, 16f, 510f, 436f, 38f, TextAnchor.MiddleCenter);
            feedback.color = Accent;
            Text footer = AddLabel("Tab / Esc — закрыть", panel, font, 15, 24f, 552f, 420f, 28f,
                TextAnchor.MiddleCenter);
            footer.color = Muted;
            overlay.SetActive(false);
        }

        private void UpdateQuantity(BeachResource resource, int quantity)
        {
            if (!counts.TryGetValue(resource, out Text label))
                return;
            label.text = quantity.ToString();
            label.color = quantity == 0 ? Muted : Accent;
        }

        private static Text AddLabel(string value, Transform parent, Font font, int size,
            float left, float top, float width, float height, TextAnchor alignment)
        {
            RectTransform rect = PlaceRect("Label", parent, left, top, width, height);
            Text label = BeachHotbar.AddText("Text", rect, font, value, size, Vector2.zero, Vector2.one);
            label.alignment = alignment;
            return label;
        }

        private static RectTransform PlaceRect(string name, Transform parent, float left, float top,
            float width, float height)
        {
            RectTransform rect = BeachHotbar.CreateRect(name, parent);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(left, -top);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }
    }
}
