using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static BeachPrototype.BeachResource;

namespace BeachPrototype
{
    [DefaultExecutionOrder(-30)]
    public sealed class BeachBuilder : MonoBehaviour
    {
        private sealed class Step
        {
            internal readonly string Name;
            internal readonly Transform Model;
            internal readonly BeachResource First, Second;
            internal readonly int Amount, Extra;

            internal Step(string name, Transform model = null, BeachResource first = Planks,
                int amount = 0, BeachResource second = Rope, int extra = 0)
            {
                Name = name;
                Model = model;
                First = first;
                Second = second;
                Amount = amount;
                Extra = extra;
            }
        }

        private sealed class Site
        {
            internal string Name;
            internal Vector3 Position;
            internal Step[] Steps;
            internal Transform Debris;
            internal int Level;
            internal Text Label;
            internal bool Complete => Level == Steps.Length;
        }

        private BeachFirstPerson player;
        private BeachInventory bag;
        private BeachHotbar hotbar;
        private Camera view;
        private BeachHomestead home;
        private BeachBench bench;
        private Transform stakes;
        private Site[] sites;
        private Text hint;
        private bool markers = true;
        private float strikeUntil;

        private void Start()
        {
            player = GetComponent<BeachFirstPerson>();
            hotbar = GetComponent<BeachHotbar>();
            bag = GetComponent<BeachInventory>();
            view = GetComponentInChildren<Camera>();
            var sand = GameObject.Find("Sand Island")?.GetComponent<MeshCollider>();
            if (!sand || !view || !hotbar || !hotbar.isActiveAndEnabled)
            {
                enabled = false;
                return;
            }

            home = new BeachHomestead(sand);
            home.Grove(FindObjectsByType<BeachChoppablePalm>());
            home.ScatterStones();
            home.TradingPost().gameObject.AddComponent<BeachTrader>().Initialize(player, bag, view, hotbar);
            var oldPath = home.Paths(true);
            var path = home.Paths(false);
            Vector3 house = home.Ground(7,-3.4f) + Vector3.up*.03f;
            Vector3 garden = home.Ground(10.85f,-10.15f);
            Vector3 seat = home.Ground(4.5f,-13.1f);
            Transform[] cabin = home.Cottage(house);
            var ruin = home.Ruin(house);
            oldPath.SetParent(ruin,true);
            path.SetParent(cabin[0],true);
            path.gameObject.SetActive(true);
            Transform[] beds = home.Garden(garden);
            stakes = home.Stakes(seat);
            bench = new GameObject("Shore bench").AddComponent<BeachBench>();
            bench.transform.SetParent(home.Root,false);
            bench.transform.position = seat;
            bench.Create(home.BenchParts());
            bench.gameObject.SetActive(false);

            sites = new[]
            {
                new Site { Name="Лавочка", Position=seat, Steps=new[] {
                    new Step("Установить ножки",null,Planks,3,Rope,1),
                    new Step("Собрать каркас"), new Step("Закрепить сиденье и спинку"),
                    new Step("Поставить зонт",home.Parasol(seat),PaperWaste,4,Rope,1) }},
                new Site { Name="Огород", Position=garden, Debris=beds[2], Steps=new[] {
                    new Step("Высадить рассаду",beds[0],Planks,1,RecycledPlastic,1),
                    new Step("Подвязать томаты",beds[1],MetalScrap,2,Rope,1) }},
                new Site { Name="Домик", Position=home.Ground(7,-8), Debris=ruin, Steps=new[] {
                    new Step("Починить фундамент, дом и настил",cabin[0],Stone,4,Planks,2),
                    new Step("Собрать навес",cabin[1],MetalScrap,2,Rope,1),
                    new Step("Вставить окна и украсить фасад",cabin[2],Glass,2,MetalScrap,2) }}
            };
            hint = Label("Island improvements",620,80,18);
            hint.transform.parent.GetComponent<RectTransform>().anchoredPosition = new Vector2(0,132);
            foreach (var site in sites) site.Label = Label(site.Name,180,34,16);
        }

        private Text Label(string name, int width, int height, int size)
        {
            var panel = BeachHotbar.CreateRect(name,hotbar.Hud);
            panel.anchorMin = panel.anchorMax = new Vector2(.5f,.5f);
            panel.sizeDelta = new Vector2(width,height);
            BeachHotbar.AddImage(panel,new Color32(16,40,40,217));
            panel.gameObject.SetActive(false);
            return BeachHotbar.AddText("Instructions",panel,Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"),
                "",size,Vector2.zero,Vector2.one);
        }

        private void Update()
        {
            if (!hint || sites == null || !bench) return;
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
            var keys = Keyboard.current;
            bool playing = keys != null && !player.GameplayInputBlocked && Cursor.lockState == CursorLockMode.Locked;
            hint.transform.parent.gameObject.SetActive(false);
            if (!playing) return;
            if (keys.bKey.wasPressedThisFrame) markers = !markers;
            foreach (var site in sites)
            {
                Vector3 delta = site.Position - transform.position;
                if (site == sites[0] && bench.Busy) continue;
                if (site.Complete || delta.magnitude > 2.55f || Vector3.Dot(view.transform.forward,
                    (site.Position + Vector3.up*.65f - view.transform.position).normalized) < .48f) continue;
                bool standingOnBench = site == sites[0] && site.Level == 0 &&
                    Mathf.Abs(delta.x) < 1.28f && Mathf.Abs(delta.z) < .76f;
                var step = site.Steps[site.Level];
                bool substitute = step.First == Glass && bag.Count(Glass) < 2;
                BeachResource first = substitute ? RecycledPlastic : step.First;
                int amount = substitute ? 3 : step.Amount;
                bool ready = bag.Count(first) >= amount && bag.Count(step.Second) >= step.Extra;
                string cost = amount == 0 ? "Материалы уже внесены" :
                    $"{BeachInventory.DisplayName(first)} {bag.Count(first)}/{amount}   •   " +
                    $"{BeachInventory.DisplayName(step.Second)} {bag.Count(step.Second)}/{step.Extra}";
                string action = standingOnBench ? "Отойди на шаг" : ready ? "E — улучшить" : "Не хватает материалов";
                hint.transform.parent.gameObject.SetActive(true);
                hint.text = $"{site.Name}   /   {step.Name}\n{cost}     {action}";
                if (!standingOnBench && keys.eKey.wasPressedThisFrame && bag.TrySpend(first,amount,step.Second,step.Extra))
                {
                    hint.transform.parent.gameObject.SetActive(false);
                    player.Building = true;
                    hotbar.ShowMallet(true);
                    strikeUntil = Time.time + .42f;
                    site.Level++;
                    if (site.Level == 1 && site.Debris) site.Debris.gameObject.SetActive(false);
                    if (step.Model) StartCoroutine(Reveal(step.Model));
                    else if (site.Level == 1)
                    {
                        stakes.gameObject.SetActive(false);
                        bench.gameObject.SetActive(true);
                        bench.Place();
                    }
                    else bench.Advance();
                }
                break;
            }
        }

        private void LateUpdate()
        {
            if (sites == null) return;
            foreach (var site in sites)
            {
                Vector3 point = view.WorldToViewportPoint(site.Position + Vector3.up*1.65f);
                var rect = (RectTransform)site.Label.transform.parent;
                bool show = markers && !player.GameplayInputBlocked && point.z > 2.5f &&
                    point.x > .06f && point.x < .94f && point.y > .18f && point.y < .95f;
                rect.gameObject.SetActive(show);
                if (!show) continue;
                rect.anchoredPosition = Vector2.Scale(((RectTransform)hotbar.Hud).rect.size,new Vector2(point.x-.5f,point.y-.5f));
                site.Label.text = $"{site.Name}   {site.Level}/{site.Steps.Length}";
            }
        }

        private static IEnumerator Reveal(Transform model)
        {
            Vector3 start = model.localPosition;
            model.gameObject.SetActive(true);
            for (float t=0; t<1; t+=Time.deltaTime/.42f)
            {
                model.localPosition = start + Vector3.up * (.24f * (1f - Mathf.SmoothStep(0,1,t)));
                yield return null;
            }
            model.localPosition = start;
        }

        private void EndStrike()
        {
            strikeUntil = 0;
            player.Building = false;
            if (hotbar) hotbar.ShowMallet(false);
        }

        private void OnDisable()
        {
            if (strikeUntil > 0) EndStrike();
            if (hint) hint.transform.parent.gameObject.SetActive(false);
            if (sites != null) foreach (var site in sites)
                if (site.Label) site.Label.transform.parent.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            home?.Dispose();
            if (hint) Destroy(hint.transform.parent.gameObject);
            if (sites != null) foreach (var site in sites)
                if (site.Label) Destroy(site.Label.transform.parent.gameObject);
        }
    }
}
