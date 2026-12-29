using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Shape = UniversalVarietyStore.RuntimeSpriteFactory.Shape;

namespace UniversalVarietyStore
{
    public static class M1SceneSetupTool
    {
        private const string Root = "Assets/_Project";
        private const string ScenePath = Root + "/Scenes/Main_Shop.unity";

        [MenuItem("Tools/UniversalVarietyStore/一键生成 M1 贴图、预制体与可编辑场景")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())) return;
            if (!Application.isBatchMode && AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) &&
                !EditorUtility.DisplayDialog("重建 M1", "将覆盖 M1 场景、预制体、白盒贴图和数据。请先备份手工修改。", "重建", "取消")) return;
            BuildCore();
        }

        public static void BuildSilent()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new System.InvalidOperationException("请在编辑模式下重建 M1。");
            for (int index = 0; index < EditorSceneManager.sceneCount; index++)
                if (EditorSceneManager.GetSceneAt(index).isDirty)
                    throw new System.InvalidOperationException("静默重建前请先保存场景修改。");
            BuildCore();
        }

        private static void BuildCore()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EnsureFolder(Root, "Art");
            EnsureFolder(Root + "/Art", "Sprites");
            EnsureFolder(Root, "Prefabs");
            EnsureFolder(Root + "/Prefabs", "Appliances");
            EnsureFolder(Root + "/Prefabs", "UI");
            EnsureFolder(Root, "Data");
            EnsureFolder(Root + "/Data", "Config");
            EnsureFolder(Root + "/Data", "Items");
            EnsureFolder(Root + "/Data", "Customers");
            EnsureFolder(Root + "/Data", "Stickers");
            EnsureFolder(Root, "Scenes");
            var art = SaveArt();
            var items = SaveProfiles("Items", ItemDataSO.CreateWhiteboxStock());
            var customers = SaveProfiles("Customers", CustomerDataSO.CreateWhiteboxCustomers());
            var stickers = SaveProfiles("Stickers", StickerDataSO.CreateDemoStickers());

            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.orthographic = true;
            camera.orthographicSize = 5.4f;
            camera.transform.position = new Vector3(0, .25f, -10);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(20, 18, 36, 255);
            if (!camera.TryGetComponent<UniversalAdditionalCameraData>(out _))
                camera.gameObject.AddComponent<UniversalAdditionalCameraData>();

            var playerPrefab = SavePrefab<PlayerController>("Player", root => BuildPlayer(root, art));
            var itemPrefab = SavePrefab<ItemCard>("ItemCard", root => BuildItem(root, art));
            var customerPrefab = SavePrefab<CustomerAgent>("CustomerCard", root => BuildCustomer(root, art));
            var shelfPrefab = SavePrefab<ShelfStation>("Appliances/Shelf", root => BuildShelf(root, art, itemPrefab, items[0]));
            var ovenPrefab = SavePrefab<MicrowaveStation>("Appliances/Microwave", root => BuildOven(root, art));
            var tablePrefab = SavePrefab<TapeTableStation>("Appliances/TapeTable", root => BuildTable(root, art));
            var signPrefab = SavePrefab<OpenSignStation>("Appliances/OpenSign", root => BuildSign(root, art));
            var boxPrefab = SavePrefab<MysteryBoxStation>("Appliances/MysteryBox", root => BuildBox(root, art, itemPrefab, items));

            var managers = new GameObject("Managers");
            References(managers.AddComponent<HitstopManager>(), ("artSet", art));
            var shop = managers.AddComponent<ShopManager>();
            var navigation = Node("Navigation");
            var entrance = Node("Entrance", navigation, new Vector2(1.1f, 3.25f));
            var boxes = Node("BlindBoxSpots", navigation);
            Transform[] blindBoxSpots =
            {
                Node("BlindBoxSpot_1", boxes, new Vector2(1.25f, 1.7f)),
                Node("BlindBoxSpot_2", boxes, new Vector2(2.75f, 1.7f))
            };
            var destinations = Node("CustomerSpots", navigation);
            Transform[] spots =
            {
                Node("Spot_1", destinations, new Vector2(-2.6f, -1.15f)),
                Node("Spot_2", destinations, new Vector2(0, -.5f)),
                Node("Spot_3", destinations, new Vector2(2.55f, -1.3f))
            };
            var environment = Node("Environment");
            BuildFloor(environment, art);
            BuildWindow(Node("WindowAndStreet", environment), art, shop, entrance.position);
            var stations = Node("Stations");
            var sign = Place(signPrefab, stations, new Vector2(.05f, 2.95f));
            Vector2[] positions = { new(-5, -2.4f), new(-5, -.4f), new(-5, 1.6f), new(-3, 1.6f), new(-1, 1.6f) };
            var shelves = new ShelfStation[items.Length];
            for (int index = 0; index < shelves.Length; index++)
            {
                var shelf = Place(shelfPrefab, stations, positions[index]);
                shelf.name = "Shelf_" + items[index].itemId;
                PrefabUtility.RecordPrefabInstancePropertyModifications(shelf.gameObject);
                References(shelf, ("stock", items[index]));
                shelf.ApplyStockVisual();
                PrefabUtility.RecordPrefabInstancePropertyModifications(shelf.transform.Find("VisualRoot/Stock").GetComponent<SpriteRenderer>());
                shelves[index] = shelf;
            }
            var oven = Place(ovenPrefab, stations, new Vector2(4.8f, 1.45f));
            var table = Place(tablePrefab, stations, new Vector2(4.8f, -1.65f));
            var player = Place(playerPrefab, null, new Vector2(0, -2.55f));
            References(player, ("worldCamera", camera));
            References(shop, ("player", player), ("customerPrefab", customerPrefab), ("profiles", customers),
                ("entrance", entrance), ("spots", spots), ("openSign", sign), ("mysteryBoxPrefab", boxPrefab),
                ("blindBoxSpots", blindBoxSpots), ("stickerPool", stickers), ("itemStockPool", items), ("itemCardPrefab", itemPrefab));
            var overlay = managers.AddComponent<WhiteboxOverlayUI>();
            References(overlay, ("shop", shop), ("shelves", shelves), ("oven", oven), ("table", table));
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var hudPrefab = SavePrefab<Canvas>("UI/M2ShopHUD", canvas => BuildHud(canvas, art));
            var hud = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab.gameObject, scene);
            References(hud.GetComponent<M2ShopHudController>(), ("shop", shop), ("whiteboxOverlay", overlay));

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                Debug.LogError("未能保存 M1 场景：" + ScenePath);
                return;
            }
            var scenes = new List<EditorBuildSettingsScene> { new(ScenePath, true) };
            foreach (var entry in EditorBuildSettings.scenes)
                if (entry.path != ScenePath) scenes.Add(entry);
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("M2-B 白盒场景已保存，已绑定翻牌、盲盒、10 张贴纸、5 件商品和 3 位怪客。");
        }

        private static readonly Color Ink = new Color32(45, 30, 26, 255);
        private static readonly Color Paper = new Color32(246, 236, 213, 255);
        private static readonly Color Gold = new Color32(255, 210, 96, 255);
        private static readonly Color Pine = new Color32(25, 101, 79, 255);
        private static readonly Color Rust = new Color32(157, 57, 36, 255);

        private static void BuildHud(Canvas canvas, WhiteboxArtSetSO art)
        {
            var root = canvas.gameObject;
            root.layer = LayerMask.NameToLayer("UI");
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = .5f;
            root.AddComponent<GraphicRaycaster>();
            var hud = root.AddComponent<M2ShopHudController>();
            BuildTopBar(hud, art);
            BuildClosing(hud, art);
            BuildStickerPick(hud, art);
            BuildSummary(hud, art);
            References(hud, ("allTexts", root.GetComponentsInChildren<Text>(true)));
        }

        private static RectTransform RectNode(Transform parent, string name, float x, float y, float width, float height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.gameObject.layer = parent.gameObject.layer;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, y);
            return rect;
        }

        private static Image Block(Transform parent, string name, float x, float y, float width, float height,
            Color color, Sprite sprite = null)
        {
            var image = RectNode(parent, name, x, y, width, height).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Text Label(Transform parent, string name, string value, float x, float y,
            float width, float height, int size, Color color, FontStyle style = FontStyle.Bold)
        {
            var text = RectNode(parent, name, x, y, width, height).gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.supportRichText = false;
            text.raycastTarget = false;
            text.color = color;
            text.text = value;
            return text;
        }

        private static Button Clickable(Image face)
        {
            face.raycastTarget = true;
            var button = face.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            var colors = button.colors;
            colors.highlightedColor = new Color(1, .93f, .78f);
            colors.pressedColor = new Color(.78f, .75f, .7f);
            button.colors = colors;
            return button;
        }

        private static Button ActionButton(Transform parent, string name, string caption, float x, float y,
            float width, Color color, out Text label)
        {
            Block(parent, name + "Shadow", x + 3, y - 5, width, 68, Ink);
            var face = Block(parent, name, x, y, width, 68, color);
            label = Label(face.transform, name + "Label", caption, 0, 0, width - 16, 60, 28, Color.white);
            return Clickable(face);
        }

        private static void Row(RectTransform rect, float spacing)
        {
            var row = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = row.childControlHeight = false;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            row.spacing = spacing;
        }

        private static void BuildTopBar(M2ShopHudController hud, WhiteboxArtSetSO art)
        {
            var bar = Block(hud.transform, "TopBar", 0, -47, 0, 94, new Color32(30, 24, 47, 246)).rectTransform;
            bar.anchorMin = Vector2.up;
            bar.anchorMax = Vector2.one;
            var line = Block(bar, "BottomRule", 0, -45, 0, 4, Gold).rectTransform;
            line.anchorMin = new Vector2(0, .5f);
            line.anchorMax = new Vector2(1, .5f);
            Block(bar, "DayTicket", -605, 20, 246, 42, Gold, art.card);
            var badges = RectNode(bar, "StickerBadges", 0, -72, 1472, 40);
            Row(badges, 10);
            var roots = new Image[8];
            var labels = new Text[roots.Length];
            for (int index = 0; index < roots.Length; index++)
            {
                roots[index] = Block(badges, $"Badge_{index + 1}", 0, 0, 174, 38, Gold, art.card);
                labels[index] = Label(roots[index].transform, $"BadgeName_{index + 1}", "店规贴纸", 0, 0, 168, 36, 20, Ink);
                roots[index].gameObject.SetActive(false);
            }
            References(hud, ("topBar", bar.gameObject), ("stickerBadgeRoots", roots), ("badgeLabels", labels),
                ("dayPhaseText", Label(bar, "DayPhase", "第 1 晚 · 开店前", -605, 20, 236, 42, 25, Ink)),
                ("moneyText", Label(bar, "Money", "零钱 0 元", -350, 20, 250, 42, 26, Gold)),
                ("stampsText", Label(bar, "Stamps", "奇谭印章 0", -90, 20, 260, 42, 26, Paper)),
                ("servedText", Label(bar, "Served", "接待 0 / 4", 158, 20, 210, 42, 26, Paper)),
                ("weatherText", Label(bar, "Weather", "霓虹夜", 378, 20, 205, 42, 25, Gold)),
                ("stickerCountText", Label(bar, "StickerCount", "店规贴纸 0", 610, 20, 230, 42, 25, Paper)),
                ("controlsText", Label(bar, "Controls", "WASD 移动    F 交互", 0, -21, 1450, 38, 21, Paper, FontStyle.Normal)));
        }

        private static void Tape(Transform parent, string name, Sprite sprite, float x, float y, float angle, float width)
        {
            var strip = Block(parent, name, x, y, width, width / 4, Color.white, sprite);
            strip.transform.localRotation = Quaternion.Euler(0, 0, angle);
        }

        private static RectTransform Page(M2ShopHudController hud, string name, float width, float height,
            Sprite tape, out GameObject modal)
        {
            var root = RectNode(hud.transform, name, 0, 0, 0, 0);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            modal = root.gameObject;
            modal.SetActive(false);
            var scrim = Block(root, "Scrim", 0, 0, 0, 0, new Color32(9, 13, 34, 202));
            scrim.rectTransform.anchorMin = Vector2.zero;
            scrim.rectTransform.anchorMax = Vector2.one;
            scrim.raycastTarget = true;
            Block(root, "PageShadow", 10, -13, width + 12, height + 12, new Color(0, 0, 0, .45f));
            Block(root, "PageBorder", 0, 0, width + 12, height + 12, Ink);
            var page = Block(root, "JournalPage", 0, 0, width, height, Paper).rectTransform;
            float edge = width / 2 - 84;
            Tape(page, "LeftTape", tape, -edge, height / 2 - 7, 16, 162);
            Tape(page, "RightTape", tape, edge, height / 2 - 7, -16, 162);
            Block(page, "HeaderRule", 0, height / 2 - 104, width - 90, 3, Rust);
            return page;
        }

        private static void BuildClosing(M2ShopHudController hud, WhiteboxArtSetSO art)
        {
            var page = Page(hud, "ClosingModal", 980, 680, art.tape, out var modal);
            var cards = new GameObject[4];
            var reviews = new Text[4];
            for (int index = 0; index < cards.Length; index++)
            {
                bool left = index % 2 == 0;
                var note = RectNode(page, $"ReviewCard_{index + 1}", left ? -228 : 228, index < 2 ? 58 : -110, 426, 138);
                note.localRotation = Quaternion.Euler(0, 0, left ? 1.4f : -1.4f);
                cards[index] = note.gameObject;
                Block(note, "Shadow", 4, -5, 426, 138, new Color( .26f, .13f, .08f, .24f), art.card);
                Color paper = index == 0 || index == 3 ? new Color32(255, 239, 152, 255) : new Color32(255, 207, 197, 255);
                Block(note, "Memo", 0, 0, 426, 138, paper, art.card);
                Tape(note, "Tab", art.tape, -2, 66, left ? -5 : 5, 92);
                reviews[index] = Label(note, "Review", "顾客留言", 0, -5, 388, 112, 23, Ink, FontStyle.Normal);
            }
            var next = ActionButton(page, "ClosingNext", "抽取店铺新规贴纸 →", 0, -260, 452, Rust, out var caption);
            References(hud, ("closingModal", modal), ("reviewCards", cards), ("reviewLabels", reviews),
                ("closingNextButton", next), ("closingNextLabel", caption),
                ("closingTitleText", Label(page, "ClosingTitle", "第 1 晚 · 打烊手账", 0, 279, 720, 74, 43, Ink)),
                ("closingStatsText", Label(page, "ClosingStats", "本晚零钱 ｜ 奇谭印章 ｜ 接待", 0, 187, 914, 84, 25, Ink)));
        }

        private static void BuildStickerPick(M2ShopHudController hud, WhiteboxArtSetSO art)
        {
            var page = Page(hud, "StickerPickModal", 1320, 680, art.tape, out var modal);
            Label(page, "PickTitle", "抽取 1 张店铺新规贴纸（永久生效）", 0, 279, 1040, 74, 41, Ink);
            var row = RectNode(page, "Choices", 0, -48, 1212, 470);
            Row(row, 36);
            References(hud, ("stickerPickModal", modal));
            using var serialized = new SerializedObject(hud);
            var slots = serialized.FindProperty("stickerCards");
            slots.arraySize = 3;
            for (int index = 0; index < slots.arraySize; index++)
            {
                var face = Block(row, $"StickerCard_{index + 1}", (index - 1) * 416, 0, 380, 470, Ink);
                var card = face.transform;
                Block(card, "Ivory", 0, 0, 372, 462, new Color32(255, 251, 232, 255));
                var stripe = Block(card, "Stripe", 0, 173, 340, 56, Gold);
                Tape(card, "Tape", art.tape, 0, 227, index == 1 ? 7 : -7, 136);
                Block(card, "RuleLine", 0, 50, 310, 2, new Color32(193, 152, 117, 255));
                slots.GetArrayElementAtIndex(index).boxedValue = new M2ShopHudController.StickerCard
                {
                    card = Clickable(face),
                    stripe = stripe,
                    archetype = Label(stripe.transform, "Archetype", "流派", 0, 0, 320, 52, 25, Ink),
                    title = Label(card, "Title", "店规名称", 0, 98, 348, 76, 36, Ink),
                    rule = Label(card, "Rule", "经营规则", 0, -9, 320, 108, 26, Ink),
                    quip = Label(card, "Quip", "店长批注", 0, -96, 334, 64, 22, new Color32(129, 84, 55, 255), FontStyle.Italic),
                    confirm = ActionButton(card, "Confirm", "贴上店规墙", 0, -172, 284, Pine, out _)
                };
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildSummary(M2ShopHudController hud, WhiteboxArtSetSO art)
        {
            var page = Page(hud, "DemoCompleteModal", 960, 620, art.tape, out var modal);
            Label(page, "SummaryTitle", "3 晚试玩 Demo 通关手账！", 0, 249, 740, 74, 43, Ink);
            Block(page, "Ledger", 0, 30, 850, 292, new Color32(255, 249, 228, 255), art.card);
            Block(page, "Divider", 0, 61, 750, 2, Rust);
            References(hud, ("demoCompleteModal", modal),
                ("summaryText", Label(page, "Summary", "总零钱 ｜ 奇谭印章", 0, 30, 810, 264, 31, Ink)),
                ("endlessButton", ActionButton(page, "Endless", "继续无尽营业 →", -204, -207, 366, Pine, out _)),
                ("restartButton", ActionButton(page, "Restart", "重新开始 3 晚", 204, -207, 366, Rust, out _)));
        }

        private static WhiteboxArtSetSO SaveArt()
        {
            var art = ScriptableObject.CreateInstance<WhiteboxArtSetSO>();
            art.name = "WhiteboxArtSet";
            art.card = Export("WhiteboxCard", Shape.Card);
            art.highlight = Export("WhiteboxHighlight", Shape.Outline);
            art.shadow = Export("WhiteboxShadow", Shape.Shadow);
            art.glow = Export("WhiteboxGlow", Shape.Glow);
            art.soundRing = Export("WhiteboxSoundRing", Shape.Ring);
            art.tape = Export("WhiteboxTape", Shape.Tape);
            art.bagNormal = Export("PaperBag_Normal", Shape.Bag);
            art.bagSweating = Export("PaperBag_Sweating", Shape.Bag, BagExpression.Sweating);
            art.bagHappy = Export("PaperBag_Happy", Shape.Bag, BagExpression.Happy);
            art.vignette = Export("BlackoutVignette", Shape.Vignette);
            return SaveProfiles("Config", new[] { art })[0];
        }

        private static Sprite Export(string name, Shape shape, BagExpression face = default)
        {
            string path = $"{Root}/Art/Sprites/{name}.png";
            var texture = RuntimeSpriteFactory.CreateTexture(shape, face);
            try
            {
                System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = texture.width;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.filterMode = texture.filterMode;
                importer.wrapMode = TextureWrapMode.Clamp;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (!sprite) throw new System.InvalidOperationException("无法导入贴图：" + path);
                return sprite;
            }
            finally { Object.DestroyImmediate(texture); }
        }

        private static void References(Component component, params (string field, object value)[] bindings)
        {
            using var serialized = new SerializedObject(component);
            foreach (var (field, value) in bindings)
            {
                var property = serialized.FindProperty(field) ?? throw new System.MissingFieldException(component.GetType().Name, field);
                if (value is Object[] array) Bind(property, array);
                else property.objectReferenceValue = (Object)value;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static T SavePrefab<T>(string path, System.Action<T> build) where T : Component
        {
            var root = new GameObject(System.IO.Path.GetFileName(path));
            try
            {
                build(root.AddComponent<T>());
                var saved = PrefabUtility.SaveAsPrefabAsset(root, $"{Root}/Prefabs/{path}.prefab");
                if (!saved) throw new System.InvalidOperationException("无法保存预制体：" + path);
                return saved.GetComponent<T>();
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static T Place<T>(T prefab, Transform parent, Vector2 position) where T : Component
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject, parent);
            instance.transform.localPosition = position;
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
            return instance.GetComponent<T>();
        }

        private static Transform Node(string name, Transform parent = null, Vector2 offset = default)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            node.localPosition = offset;
            return node;
        }

        private static SpriteRenderer SpriteNode(Transform parent, string name, Sprite sprite, int order,
            float size, float x = 0, float y = 0, bool visible = true)
        {
            var renderer = Node(name, parent, new Vector2(x, y)).gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            renderer.transform.localScale = Vector3.one * size;
            renderer.enabled = visible;
            return renderer;
        }

        private static CardJuiceAnimator Animate(Component root, Transform visual, SpriteRenderer shadow, SpriteRenderer outline)
        {
            if (!root.TryGetComponent<CardJuiceAnimator>(out var juice)) juice = root.gameObject.AddComponent<CardJuiceAnimator>();
            juice.Bind(visual, shadow, outline);
            return juice;
        }

        private static BoxCollider2D Trigger(Component root, float width)
        {
            var box = root.gameObject.AddComponent<BoxCollider2D>();
            box.size = new Vector2(width, 1);
            box.isTrigger = true;
            return box;
        }

        private static SpriteRenderer Sticker(Transform visual, string label, WhiteboxArtSetSO art, int order,
            Color color, float width, float height, float x = 0, float y = 0)
        {
            var body = SpriteNode(visual, label, art.card, order, 1, x, y);
            body.transform.localScale = new Vector3(width, height, 1);
            body.color = color;
            SpriteNode(body.transform, "WhiteEdge", art.highlight, order + 1, 1);
            return body;
        }

        private static void BuildPlayer(PlayerController player, WhiteboxArtSetSO art)
        {
            var shadow = SpriteNode(player.transform, "Shadow", art.shadow, 0, 1, 0, -.49f);
            var visual = Node("VisualRoot", player.transform);
            Sticker(visual, "Apron", art, 9, new Color(.1f, .5f, .49f), .59f, .56f, 0, -.21f);
            var bag = SpriteNode(visual, "PaperBag", art.bagNormal, 11, .73f, 0, .23f);
            var anchor = Node("HoldAnchor", player.transform, new Vector2(.64f, .35f));
            References(player, ("juice", Animate(player, visual, shadow, null)), ("bag", bag), ("holdAnchor", anchor), ("artSet", art));
        }

        private static void BuildItem(ItemCard item, WhiteboxArtSetSO art)
        {
            var pickup = item.gameObject.AddComponent<CircleCollider2D>();
            pickup.radius = .31f;
            pickup.isTrigger = true;
            var shadow = SpriteNode(item.transform, "Shadow", art.shadow, 1, .7f, 0, -.28f);
            var visual = Node("VisualRoot", item.transform);
            var glow = SpriteNode(visual, "GlowHalo", art.glow, 17, 2.6f, visible: false);
            glow.color = new Color(.65f, 1, .38f);
            var outline = SpriteNode(visual, "Highlight", art.highlight, 18, .72f);
            var tower = Node("Tower", visual);
            References(item, ("pickup", pickup), ("juice", Animate(item, visual, shadow, outline)),
                ("shadow", shadow), ("glow", glow), ("tower", tower), ("artSet", art));
        }

        private static void BuildCustomer(CustomerAgent guest, WhiteboxArtSetSO art)
        {
            var shadow = SpriteNode(guest.transform, "Shadow", art.shadow, 1, 1, 0, -.5f);
            var visual = Node("VisualRoot", guest.transform);
            var glow = SpriteNode(visual, "GlowHalo", art.glow, 5, 3, visible: false);
            var body = Sticker(visual, "Body", art, 6, new Color(.44f, .55f, .7f), .86f, 1);
            var outline = SpriteNode(visual, "Highlight", art.highlight, 8, 1.1f);
            var flash = SpriteNode(visual, "Flash", art.glow, 81, 2.4f, .3f, .25f, false);
            References(guest, ("target", Trigger(guest, .86f)), ("juice", Animate(guest, visual, shadow, outline)),
                ("body", body), ("border", body.transform.GetChild(0).GetComponent<SpriteRenderer>()), ("glow", glow), ("flash", flash));
        }

        private static Transform Station(Component station, WhiteboxArtSetSO art, Color tint, float width)
        {
            Trigger(station, width);
            var visual = Node("VisualRoot", station.transform);
            Sticker(visual, "Body", art, 2, tint, width, 1);
            var outline = SpriteNode(visual, "Highlight", art.highlight, 4, 1);
            outline.transform.localScale = new Vector3(width + .1f, 1.1f, 1);
            References(station, ("juice", Animate(station, visual, null, outline)));
            return visual;
        }

        private static void BuildShelf(ShelfStation shelf, WhiteboxArtSetSO art, ItemCard prefab, ItemDataSO stock)
        {
            var visual = Station(shelf, art, new Color(.49f, .26f, .21f), 1);
            var sample = Sticker(visual, "Stock", art, 5, stock.cardColor, .63f, .63f);
            Sticker(visual, "Lip", art, 7, new Color(.9f, .58f, .3f), .92f, .14f, 0, -.32f);
            References(shelf, ("sample", sample), ("itemCardPrefab", prefab), ("stock", stock));
        }

        private static void BuildOven(MicrowaveStation oven, WhiteboxArtSetSO art)
        {
            var visual = Station(oven, art, new Color(.82f, .49f, .23f), 1.4f);
            Sticker(visual, "Door", art, 5, new Color(.2f, .15f, .19f), .84f, .84f, -.16f);
            Sticker(visual, "Dial", art, 5, Color.red, .23f, .23f, .46f);
            var group = Node("Effects", visual);
            var effects = new SpriteRenderer[8];
            for (int index = 0; index < effects.Length; index++)
                effects[index] = SpriteNode(group, $"Effect_{index}", art.glow, 80, 1, visible: false);
            References(oven, ("visual", visual), ("effects", effects));
        }

        private static void BuildSign(OpenSignStation sign, WhiteboxArtSetSO art)
        {
            var visual = Station(sign, art, new Color(.16f, .1f, .2f), 1.18f);
            var board = Sticker(visual, "Board", art, 5, Color.white, 1.06f, .65f);
            References(sign, ("board", board));
            sign.SetOpen(false);
        }

        private static void BuildBox(MysteryBoxStation box, WhiteboxArtSetSO art, ItemCard prefab, ItemDataSO[] items)
        {
            var visual = Station(box, art, new Color(.6f, .31f, .72f), 1);
            SpriteNode(visual, "Seal", art.tape, 5, 1).transform.localRotation = Quaternion.Euler(0, 0, 90);
            Sticker(visual, "Lid", art, 6, new Color(1, .5f, .26f), 1.04f, .24f, 0, .36f);
            References(box, ("itemCardPrefab", prefab), ("stockPool", items));
        }

        private static void BuildTable(TapeTableStation table, WhiteboxArtSetSO art)
        {
            var visual = Station(table, art, new Color(.14f, .42f, .45f), 1.65f);
            var tint = new Color(.1f, .22f, .26f);
            Sticker(visual, "SlotA", art, 5, tint, .69f, .69f, -.38f);
            Sticker(visual, "SlotB", art, 5, tint, .69f, .69f, .38f);
            SpriteNode(visual, "Tape", art.tape, 7, .58f, 0, -.4f).transform.localRotation = Quaternion.Euler(0, 0, -12);
            References(table, ("visual", visual));
        }

        private static void BuildFloor(Transform environment, WhiteboxArtSetSO art)
        {
            var floor = new GameObject("Floor").transform;
            floor.SetParent(environment, false);
            for (int row = 0; row < 8; row++)
            for (int column = 0; column < 12; column++)
            {
                var tile = SpriteNode(floor, "Tile", art.card, -30, .994f);
                tile.transform.localPosition = new Vector3(column - 5.5f, row - 3.5f);
                tile.color = (row + column) % 2 == 0 ? new Color(.29f, .23f, .31f) : new Color(.24f, .2f, .29f);
            }
        }

        private static void BuildWindow(Transform transform, WhiteboxArtSetSO art, ShopManager shop, Vector3 entrance)
        {
            var rain = new Transform[42];
            var neon = new List<SpriteRenderer>();

            SpriteRenderer Panel(string label, float left, float height, float width, float size, Color color, int order)
            {
                var panel = SpriteNode(transform, label, art.card, order, 1);
                panel.color = color;
                panel.transform.localPosition = new Vector3(left, height);
                panel.transform.localScale = new Vector3(width, size, 1);
                return panel;
            }
            Panel("Glass", 0, 3.35f, 12, 1.35f, new Color(.11f, .18f, .32f), -24);
            for (int index = 0; index < 16; index++)
            {
                float roof = 3.12f + index * 7 % 5 * .14f;
                float center = -5.62f + index * .75f;
                Panel("Skyline", center, roof - .5f, .73f, 1, new Color(.1f, .08f, .2f), -23);
                Panel("Window", center, roof - .2f, .25f, .09f, new Color(.98f, .58f, .32f), -22);
            }
            for (int index = 0; index < rain.Length; index++)
            {
                rain[index] = Panel("Rain", 0, 0, .014f, .18f, new Color(.55f, .84f, 1, .6f), -21).transform;
                rain[index].localPosition = ShopManager.RainPosition(index, 0);
                rain[index].localRotation = Quaternion.Euler(0, 0, -16);
            }
            Panel("Door", entrance.x, 3.26f, 1.55f, 1.5f, new Color(.12f, .57f, .6f, .72f), -20);
            Panel("Handle", entrance.x + .55f, 3.2f, .06f, .48f, Color.white, -19);
            Sign(-3.6f, new Color(1, .16f, .35f), 1);
            Sign(3.6f, new Color(.1f, 1, .67f), -1);
            var dimmer = Panel("NightDimmer", 0, 0, 13, 9, Color.clear, -2);
            var vignette = Panel("BlackoutVignette", 0, 0, 12, 8, new Color(.06f, .02f, .15f, .53f), 16);
            vignette.sprite = art.vignette;
            References(shop, ("dimmer", dimmer), ("vignette", vignette), ("rain", rain), ("neon", neon.ToArray()));

            void Sign(float center, Color color, int side)
            {
                var halo = SpriteNode(transform, "NeonGlow", art.glow, -18, 2);
                halo.transform.localPosition = new Vector3(center, 3.49f);
                halo.transform.localScale = new Vector3(4, 1.8f, 1);
                halo.color = color;
                neon.Add(halo);
                for (int index = 0; index < 3; index++)
                for (int half = -1; half <= 1; half += 2)
                {
                    var tube = Panel("Chevron", center + (index - 1) * .47f, 3.49f + half * .14f, .43f, .07f, color, -17);
                    tube.transform.localRotation = Quaternion.Euler(0, 0, -side * half * 42);
                    neon.Add(tube);
                }
            }

        }

        private static void EnsureFolder(string parent, string folder)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + folder)) AssetDatabase.CreateFolder(parent, folder);
        }

        private static T[] SaveProfiles<T>(string folder, T[] presets) where T : ScriptableObject
        {
            var paths = new string[presets.Length];
            for (int index = 0; index < presets.Length; index++)
            {
                var preset = presets[index];
                string path = $"{Root}/Data/{folder}/{preset.name}.asset";
                paths[index] = path;
                var asset = AssetDatabase.LoadAssetAtPath<T>(path);
                if (!asset) AssetDatabase.CreateAsset(preset, path);
                else
                {
                    EditorUtility.CopySerialized(preset, asset);
                    EditorUtility.SetDirty(asset);
                    Object.DestroyImmediate(preset);
                }
            }
            AssetDatabase.SaveAssets();
            for (int index = 0; index < paths.Length; index++)
            {
                string path = paths[index];
                presets[index] = AssetDatabase.LoadAssetAtPath<T>(path);
                if (!presets[index])
                    throw new System.InvalidOperationException("M1 资产回读失败，已停止生成：" + path);
            }
            return presets;
        }

        private static void Bind(SerializedProperty property, Object[] assets)
        {
            property.arraySize = assets.Length;
            for (int index = 0; index < assets.Length; index++)
                property.GetArrayElementAtIndex(index).objectReferenceValue = assets[index];
        }
    }
}
