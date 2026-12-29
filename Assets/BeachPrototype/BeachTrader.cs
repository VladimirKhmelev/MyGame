using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static BeachPrototype.BeachInventoryPanel;

namespace BeachPrototype
{
    [DefaultExecutionOrder(-40)]
    public sealed class BeachTrader : MonoBehaviour
    {
        private static readonly Color32 Gold = new Color32(255,215,139,255);
        private static readonly Color32 Mint = new Color32(159,230,197,255);
        private static readonly Color32 Muted = new Color32(188,201,192,255);
        private static readonly (Key key, BeachResource source, string title)[] Offers =
        {
            (Key.C, BeachResource.PlasticWaste, "3 пластиковых отхода  →  1 пластик"),
            (Key.V, BeachResource.RecycledPlastic, "2 пластика  →  1 верёвка"),
            (Key.G, BeachResource.Glass, "2 стеклобоя  →  1 верёвка"),
            (Key.H, BeachResource.PaperWaste, "3 макулатуры  →  1 удобрение для пальмы")
        };

        private readonly Image[] rows = new Image[Offers.Length];
        private readonly Text[] balances = new Text[Offers.Length];
        private BeachFirstPerson player;
        private BeachInventory bag;
        private Camera view;
        private GameObject overlay;
        private RectTransform prompt;
        private Text feedback;
        private Text stock;

        internal void Initialize(BeachFirstPerson owner, BeachInventory inventory, Camera camera, BeachHotbar hotbar)
        {
            player = owner;
            bag = inventory;
            view = camera;
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            prompt = BeachHotbar.CreateRect("Trader prompt", hotbar.Hud);
            prompt.anchorMin = prompt.anchorMax = Vector2.one * .5f;
            prompt.anchoredPosition = new Vector2(0, -58);
            prompt.sizeDelta = new Vector2(252, 40);
            BeachHotbar.AddImage(prompt, new Color32(16,40,40,225));
            BeachHotbar.AddText("Trade",prompt,font,"E  —  Обмен у купца",18,Vector2.zero,Vector2.one).color = Gold;
            prompt.gameObject.SetActive(false);

            var shade = BeachHotbar.CreateRect("Trader overlay",hotbar.Hud);
            shade.anchorMin = Vector2.zero;
            shade.anchorMax = Vector2.one;
            shade.offsetMin = shade.offsetMax = Vector2.zero;
            BeachHotbar.AddImage(shade,new Color32(6,18,22,128));
            overlay = shade.gameObject;
            var panel = BeachHotbar.CreateRect("Shore market",shade);
            panel.anchorMin = panel.anchorMax = Vector2.one * .5f;
            panel.sizeDelta = new Vector2(560,552);
            BeachHotbar.AddImage(panel,new Color32(20,43,43,252));
            AddLabel("Лавка у берега",panel,font,27,26,13,500,40,TextAnchor.MiddleLeft).color = Gold;
            stock = AddLabel("",panel,font,16,27,56,510,28,TextAnchor.MiddleLeft);
            stock.color = Mint;
            for (int i=0; i<Offers.Length; i++)
            {
                var row = PlaceRect("Offer " + Offers[i].key,panel,24,98+i*88,512,78);
                rows[i] = BeachHotbar.AddImage(row,Color.clear);
                AddLabel(Offers[i].key.ToString(),row,font,23,10,0,50,78,TextAnchor.MiddleCenter).color = Gold;
                AddLabel(Offers[i].title,row,font,19,70,7,435,33,TextAnchor.MiddleLeft);
                balances[i] = AddLabel("",row,font,16,70,39,435,30,TextAnchor.MiddleLeft);
            }
            feedback = AddLabel("",panel,font,17,20,455,520,39,TextAnchor.MiddleCenter);
            feedback.color = Gold;
            AddLabel("ЛКМ или клавиша — обменять     •     E / Esc — уйти",panel,font,16,
                12,499,536,34,TextAnchor.MiddleCenter).color = Muted;
            overlay.SetActive(false);
        }

        private bool InReach()
        {
            Vector3 from = view.transform.position;
            Vector3 target = transform.TransformPoint(0,1.43f,-.5f);
            Vector3 delta = target - from;
            if (delta.sqrMagnitude > 2.5f*2.5f)
                return false;
            if (Vector3.Dot(view.transform.forward,delta.normalized)<.81f)
            {
                target = transform.TransformPoint(0,1.8f,0);
                if (Vector3.Dot(view.transform.forward,(target-from).normalized)<.81f) return false;
            }
            return !Physics.Linecast(from,target,out RaycastHit hit,Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) || hit.transform == transform;
        }

        private void Update()
        {
            if (!overlay || !player) return;
            Keyboard keys = Keyboard.current;
            if (!overlay.activeSelf)
            {
                bool near = !player.ToolsBlocked && Cursor.lockState == CursorLockMode.Locked && InReach();
                prompt.gameObject.SetActive(near);
                if (!near || keys == null || !keys.eKey.wasPressedThisFrame) return;
                player.SetGameplayInputBlocked(true);
                BeachFirstPerson.SetCursorLock(false);
                prompt.gameObject.SetActive(false);
                overlay.SetActive(true);
                feedback.text = "Выбери обмен";
                Refresh();
                return;
            }

            if (keys == null || keys.escapeKey.wasPressedThisFrame || keys.eKey.wasPressedThisFrame
                || keys.tabKey.wasPressedThisFrame || !InReach() || !player.isActiveAndEnabled)
            {
                Close();
                return;
            }

            Mouse mouse = Mouse.current;
            for (int i=0; i<Offers.Length; i++)
            {
                bool hover = mouse != null && RectTransformUtility.RectangleContainsScreenPoint(
                    rows[i].rectTransform,mouse.position.ReadValue());
                rows[i].color = hover ? new Color32(53,99,87,255) : new Color32(37,68,64,255);
                var offer = Offers[i];
                if (!keys[offer.key].wasPressedThisFrame && !(hover && mouse.leftButton.wasPressedThisFrame))
                    continue;
                feedback.text = bag.TryRecycle(offer.source)
                    ? "+1 " + BeachInventory.DisplayName(BeachInventory.Recipe(offer.source).result)
                    : "Не хватает ресурса — " + BeachInventory.DisplayName(offer.source);
                Refresh();
                break;
            }
        }

        private void Refresh()
        {
            stock.text = $"Пластик   {bag.Count(BeachResource.RecycledPlastic)}     •     Верёвки   {bag.Count(BeachResource.Rope)}     •     Удобрение   {bag.Count(BeachResource.Fertilizer)}";
            for (int i=0; i<Offers.Length; i++)
            {
                var source = Offers[i].source;
                int count = bag.Count(source);
                int missing = BeachInventory.Recipe(source).cost - count;
                balances[i].text = $"В наличии {count}    •    " + (missing > 0 ? $"Не хватает {missing}" : "Можно обменять");
                balances[i].color = missing > 0 ? Muted : Mint;
            }
        }

        private void Close()
        {
            overlay.SetActive(false);
            if (!player) return;
            player.SetGameplayInputBlocked(false);
            BeachFirstPerson.SetCursorLock(player.isActiveAndEnabled && Application.isFocused);
        }

        private void OnDisable()
        {
            if (overlay && overlay.activeSelf) Close();
            if (prompt) prompt.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (overlay) Destroy(overlay);
            if (prompt) Destroy(prompt.gameObject);
        }
    }
}
