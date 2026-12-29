using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace BeachPrototype
{
    [RequireComponent(typeof(BeachFirstPerson))]
    [DisallowMultipleComponent]
    public sealed class BeachHotbar : MonoBehaviour
    {
        public enum Tool { None, Grabber, Axe }

        private readonly Tool[] Slots = { Tool.Grabber, Tool.None, Tool.None, Tool.None };
        private static readonly Key[] SlotKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 };
        private static readonly string[] SlotLabels = { "Хваталка", "—", "—", "—" };
        private Text axeLabel;
        private static readonly Color32 ActiveColor = new Color32(239, 213, 144, 255);
        private static readonly Color32 InactiveColor = new Color32(50, 67, 63, 225);
        private static readonly Color32 PanelColor = new Color32(21, 33, 32, 235);
        private static readonly Color32 TextColor = new Color32(245, 239, 214, 255);

        [SerializeField] private Camera viewCamera;

        private readonly Image[] borders = new Image[SlotLabels.Length];
        private readonly Text[] numbers = new Text[SlotLabels.Length];
        private readonly GameObject[] models = new GameObject[SlotLabels.Length];
        private readonly Material[] toolMaterials = new Material[5];
        private GameObject hud;
        private BeachFirstPerson player;
        private Transform hand;
        private GameObject mallet;
        private Mesh axeHead;
        private Transform leftJaw;
        private Transform rightJaw;
        private static readonly Vector3 RestHand = new Vector3(0.39f, -0.27f, 0.68f);
        private int selectedSlot;

        public Tool SelectedTool => Slots[selectedSlot];
        internal Transform Hud => hud.transform;

        private void Awake()
        {
            player = GetComponent<BeachFirstPerson>();
            if (viewCamera == null)
                viewCamera = GetComponentInChildren<Camera>();
            if (viewCamera == null)
            {
                Debug.LogError("The beach hotbar requires a player camera.", this);
                enabled = false;
                return;
            }

            CreateHud();
            CreateToolModels();
            SelectSlot(0);
        }

        private void OnEnable() => SetPresentationVisible(true);

        private void OnDisable() => SetPresentationVisible(false);

        private void OnDestroy()
        {
            if (axeHead) Destroy(axeHead);
            if (hud != null)
                Destroy(hud);
            if (hand != null)
                Destroy(hand.gameObject);
            foreach (Material material in toolMaterials)
                if (material != null)
                    Destroy(material);
        }

        private void Update()
        {
            if (player == null)
                player = GetComponent<BeachFirstPerson>();
            if (player.ToolsBlocked || Cursor.lockState != CursorLockMode.Locked)
                return;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                for (int i = 0; i < SlotKeys.Length; i++)
                {
                    if (!keyboard[SlotKeys[i]].wasPressedThisFrame)
                        continue;
                    SelectSlot(i);
                    return;
                }
            }

            Mouse mouse = Mouse.current;
            if (mouse == null)
                return;
            float wheel = mouse.scroll.ReadValue().y;
            if (wheel != 0f)
                SelectSlot((selectedSlot + (wheel > 0f ? -1 : 1) + Slots.Length) % Slots.Length);
        }

        internal void EquipAxe()
        {
            Slots[1] = Tool.Axe;
            axeLabel.text = "Топор";
            SelectSlot(1);
        }

        private void SelectSlot(int index)
        {
            SetGrabberPose(0f, 0f);
            selectedSlot = index;
            for (int i = 0; i < Slots.Length; i++)
            {
                bool selected = i == index;
                borders[i].color = selected ? ActiveColor : InactiveColor;
                numbers[i].color = selected ? ActiveColor : TextColor;
                if (models[i] != null)
                    models[i].SetActive(selected && Slots[i] != Tool.None);
            }
        }

        internal void SetGrabberPose(float reach, float grip)
        {
            if (hand == null)
                return;
            hand.localPosition = RestHand + new Vector3(0f, -0.045f, 0.17f) * reach;
            hand.localRotation = Quaternion.Euler(-9f * reach, 0f, 5f * reach);
            leftJaw.localRotation = Quaternion.Euler(0f, 22f * grip, 0f);
            rightJaw.localRotation = Quaternion.Euler(0f, -22f * grip, 0f);
        }

        internal void SetAxePose(float windup, float strike)
        {
            if (hand == null)
                return;
            hand.localPosition = RestHand + new Vector3(0.14f, 0.12f, -0.07f) * windup
                + new Vector3(-0.19f, -0.10f, 0.20f) * strike;
            hand.localRotation = Quaternion.Euler(-36f * windup + 32f * strike, -20f * strike,
                -32f * windup + 24f * strike);
        }

        internal void ShowMallet(bool visible)
        {
            if (!mallet) return;
            mallet.SetActive(visible);
            if (models[selectedSlot]) models[selectedSlot].SetActive(!visible && SelectedTool != Tool.None);
            SetAxePose(0, 0);
        }

        private void SetPresentationVisible(bool visible)
        {
            if (hud != null)
                hud.SetActive(visible);
            if (hand != null)
                hand.gameObject.SetActive(visible);
        }

        private void CreateHud()
        {
            hud = new GameObject("Beach Hotbar", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            hud.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = hud.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            var bar = CreateRect("Slots", hud.transform);
            bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.anchoredPosition = new Vector2(0f, 22f);
            bar.sizeDelta = new Vector2(402f, 58f);

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            for (int i = 0; i < Slots.Length; i++)
            {
                RectTransform frame = CreateRect("Slot " + (i + 1), bar);
                frame.anchorMin = frame.anchorMax = new Vector2(0f, 0.5f);
                frame.pivot = new Vector2(0f, 0.5f);
                frame.anchoredPosition = new Vector2(i * 102f, 0f);
                frame.sizeDelta = new Vector2(96f, 58f);
                borders[i] = AddImage(frame, InactiveColor);

                RectTransform fill = CreateRect("Background", frame);
                fill.anchorMin = Vector2.zero;
                fill.anchorMax = Vector2.one;
                fill.offsetMin = new Vector2(2f, 2f);
                fill.offsetMax = new Vector2(-2f, -2f);
                AddImage(fill, PanelColor);

                numbers[i] = AddText("Key", fill, font, (i + 1).ToString(), 13,
                    new Vector2(0f, 0.53f), Vector2.one);
                var label = AddText("Tool", fill, font, SlotLabels[i], 17,
                    Vector2.zero, new Vector2(1f, 0.55f));
                if (i == 1) axeLabel = label;
            }
        }

        private void CreateToolModels()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (shader == null)
            {
                Debug.LogWarning("URP Simple Lit was not found. The hotbar will display without held tools.", this);
                return;
            }

            toolMaterials[0] = CreateMaterial(shader, new Color32(49, 64, 65, 255));
            toolMaterials[1] = CreateMaterial(shader, new Color32(196, 126, 62, 255));
            toolMaterials[2] = CreateMaterial(shader, new Color32(172, 191, 188, 255));
            toolMaterials[3] = CreateMaterial(shader, new Color32(32, 152, 144, 255));
            toolMaterials[4] = CreateMaterial(shader, new Color32(245, 181, 74, 255));

            hand = new GameObject("Held Tool").transform;
            hand.SetParent(viewCamera.transform, false);
            hand.localPosition = RestHand;

            Transform grabber = CreateTool("Grabber", 0);
            AddBar(grabber, "Shaft", new Vector3(0.12f, -0.12f, -0.17f),
                new Vector3(-0.09f, 0.12f, 0.14f), 0.026f, toolMaterials[2]);
            Vector3 shaft = new Vector3(.12f,-.12f,-.17f);
            Vector3 pivot = new Vector3(-.09f,.12f,.14f);
            AddBar(grabber, "Grip", shaft, Vector3.Lerp(shaft,pivot,.39f), .047f, toolMaterials[3]);
            for(int i=1;i<=4;i++)
                AddBar(grabber,"Grip band",Vector3.Lerp(shaft,pivot,i*.09f),
                    Vector3.Lerp(shaft,pivot,i*.09f+.019f),.05f,i==4?toolMaterials[4]:toolMaterials[0]);
            AddBar(grabber,"Socket",Vector3.Lerp(shaft,pivot,.865f),pivot,.042f,toolMaterials[3]);
            AddPart(grabber,"Hinge",pivot,new Vector3(.073f,.062f,.061f),
                Quaternion.identity,toolMaterials[4],PrimitiveType.Sphere);
            leftJaw = CreateJaw(grabber, "Left jaw", new Vector3(-0.101f, 0.13f, 0.14f),
                new Vector3(-0.073f, 0.049f, 0.066f));
            rightJaw = CreateJaw(grabber, "Right jaw", new Vector3(-0.081f, 0.13f, 0.14f),
                new Vector3(0.048f, 0.049f, 0.075f));

            Transform axe = CreateTool("Axe", 1);
            AddBar(axe, "Handle", new Vector3(0.14f, -0.18f, -0.16f),
                new Vector3(-0.055f, 0.16f, 0.06f), 0.041f, toolMaterials[1]);
            CreateAxeHead(axe);
            for (int i = -1; i <= 1; i++)
                AddPart(axe, "Lashing", new Vector3(-.052f + i*.014f,.147f + i*.004f,.08f),
                    new Vector3(.016f,.119f,.091f), Quaternion.Euler(0,-12,14),toolMaterials[4],PrimitiveType.Sphere);

            mallet = new GameObject("Building mallet");
            mallet.transform.SetParent(hand, false);
            AddBar(mallet.transform, "Grip", new Vector3(.10f, -.16f, -.13f),
                new Vector3(-.06f, .13f, .07f), .04f, toolMaterials[1]);
            Vector3 head = new Vector3(-.06f, .13f, .07f);
            Vector3 axis = Quaternion.Euler(-22,0,24)*Vector3.forward;
            AddBar(mallet.transform,"Head",head-axis*.105f,head+axis*.105f,.122f,toolMaterials[0]);
            AddBar(mallet.transform,"Band",head-axis*.062f,head-axis*.04f,.125f,toolMaterials[4]);
            mallet.SetActive(false);
        }

        private void CreateAxeHead(Transform parent)
        {
            // Octagonal poll tapering to a flared, slightly curved cutting edge.
            var profile = new (float x, float height, float depth, float drop)[] {
                (.089f,0,0,0),(.085f,.033f,.021f,0),(.055f,.045f,.031f,0),
                (-.024f,.043f,.033f,0),(-.066f,.047f,.025f,.006f),
                (-.105f,.068f,.015f,.013f),(-.131f,.074f,0,.014f)
            };
            const int sides = 8;
            Vector3 Point(int i,int j)
            {
                var p = profile[i];
                float a = (j+.5f)*Mathf.PI/4;
                float curve = Mathf.Abs(Mathf.Cos(a)) * Mathf.Max(0,i-4)*.009f;
                return new Vector3(p.x+curve,p.height*Mathf.Cos(a)-p.drop,p.depth*Mathf.Sin(a));
            }
            var points = new System.Collections.Generic.List<Vector3>();
            var stone = new System.Collections.Generic.List<int>();
            var edge = new System.Collections.Generic.List<int>();
            for(int i=1;i<profile.Length;i++)
            for(int j=0;j<sides;j++)
            {
                var faces=i==profile.Length-1?edge:stone;
                int n=points.Count;
                points.Add(Point(i-1,j));
                points.Add(Point(i,j));
                points.Add(Point(i,j+1));
                points.Add(Point(i-1,j+1));
                faces.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
            }
            axeHead = new Mesh { name="Hewn stone", subMeshCount=2 };
            axeHead.SetVertices(points);
            axeHead.SetTriangles(stone,0);
            axeHead.SetTriangles(edge,1);
            axeHead.RecalculateNormals();
            var head = new GameObject("Axe head",typeof(MeshFilter),typeof(MeshRenderer));
            head.transform.SetParent(parent,false);
            head.transform.localPosition = new Vector3(-.069f,.142f,.076f);
            head.transform.localRotation = Quaternion.Euler(0,-12,14);
            head.GetComponent<MeshFilter>().sharedMesh = axeHead;
            var renderer = head.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = new[]{toolMaterials[0],toolMaterials[2]};
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private Transform CreateJaw(Transform parent, string name, Vector3 hingePosition, Vector3 tip)
        {
            Transform hinge = new GameObject(name).transform;
            hinge.SetParent(parent, false);
            hinge.localPosition = hingePosition;
            AddBar(hinge, "Jaw", Vector3.zero, tip, 0.025f, toolMaterials[0]);
            Vector3 pad = tip + new Vector3(-tip.x*.38f,.017f,.023f);
            AddBar(hinge,"Rubber tip",tip,pad,.031f,toolMaterials[3]);
            AddPart(hinge,"End",tip,Vector3.one*.031f,Quaternion.identity,toolMaterials[3],PrimitiveType.Sphere);
            return hinge;
        }

        private Transform CreateTool(string name, int slot)
        {
            var tool = new GameObject(name);
            tool.transform.SetParent(hand, false);
            models[slot] = tool;
            return tool.transform;
        }

        private static void AddBar(Transform parent, string name, Vector3 start, Vector3 end,
            float thickness, Material material)
        {
            Vector3 direction = end - start;
            AddPart(parent, name, (start + end) * 0.5f, new Vector3(thickness, direction.magnitude*.5f, thickness),
                Quaternion.FromToRotation(Vector3.up, direction), material,PrimitiveType.Cylinder);
        }

        private static void AddPart(Transform parent, string name, Vector3 position, Vector3 scale,
            Quaternion rotation, Material material, PrimitiveType shape)
        {
            GameObject part = GameObject.CreatePrimitive(shape);
            part.name = name;
            Collider collider = part.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localRotation = rotation;
            part.transform.localScale = scale;
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        private static Material CreateMaterial(Shader shader, Color color)
        {
            var material = new Material(shader);
            material.SetColor("_BaseColor", color);
            material.SetColor("_SpecColor", Color.black);
            return material;
        }

        internal static RectTransform CreateRect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        internal static Image AddImage(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        internal static Text AddText(string name, Transform parent, Font font, string value,
            int size, Vector2 min, Vector2 max)
        {
            RectTransform rect = CreateRect(name, parent);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var label = rect.gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = TextColor;
            label.raycastTarget = false;
            label.text = value;
            return label;
        }
    }
}
