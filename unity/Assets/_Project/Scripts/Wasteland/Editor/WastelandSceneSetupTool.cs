using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace UniversalVarietyStore.Wasteland
{
    public sealed partial class WastelandSceneSetupTool
    {
        private const string Root = "Assets/_Project";
        private const string Folder = Root + "/Prefabs/Wasteland";
        private const string ScenePath = Root + "/Scenes/Main_Wasteland.unity";
        private const string SpriteFolder = Root + "/Art/Sprites/Wasteland";
        private const string ArtPath = Root + "/Data/Config/WastelandArtSet.asset";
        private const string EffectsPath = Root + "/Data/Config/WhiteboxArtSet.asset";
        private readonly Color ink = new Color32(36, 29, 24, 255);
        private readonly Color paper = new Color32(244, 237, 224, 255);
        private readonly Color gold = new Color32(244, 187, 83, 255);
        private WastelandArtSetSO art;
        private WhiteboxArtSetSO effectsArt;
        private readonly Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        private const float BoardY = -.65f;
        private const float BoardWidth = WastelandGridBoard.Width;
        private const float BoardHeight = WastelandGridBoard.Height;

        [MenuItem("Tools/UniversalVarietyStore/增量更新工业前哨 (WO-101D)")]
        private static void UpgradeOutpost() => UpgradeScene(true);

        [MenuItem("Tools/UniversalVarietyStore/增量更新恶意卡与战损 (WO-103)")]
        public static void UpgradeCamp() => UpgradeScene(false);

        private static void UpgradeScene(bool includeOutpost)
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath || scene.isDirty ||
                PrefabStageUtility.GetCurrentPrefabStage() != null)
                throw new System.InvalidOperationException("请退出播放和预制体模式，打开并保存 " + ScenePath);
            var grid = GameObject.Find("/_GAMEPLAY/Grid");
            var table = GameObject.Find("/_GAMEPLAY/AirdropTable");
            var stage = GameObject.Find("/_ENVIRONMENT/Stage");
            var notices = GameObject.Find("/_UI");
            var camera = GameObject.Find("/_LIGHTING/Main Camera");
            if (!grid || grid.scene != scene || !grid.TryGetComponent<WastelandGridBoard>(out var board) ||
                !table || table.scene != scene || !notices || notices.scene != scene || !camera || camera.scene != scene ||
                !stage || stage.scene != scene || PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(stage) != Folder + "/Stage.prefab")
                throw new System.InvalidOperationException("请核对 Main_Wasteland 的桌面、网格、空投、相机和飘字节点。");
            using var data = new SerializedObject(board);
            var core = data.FindProperty("warehouse").objectReferenceValue as GridEntity;
            var entity = data.FindProperty("entityPrefab").objectReferenceValue as GridEntity;
            var survivor = data.FindProperty("survivorPrefab").objectReferenceValue as CampSurvivorAgent;
            var card = AssetDatabase.LoadAssetAtPath<TabletopEntityCard>(Folder + "/TabletopEntityCard.prefab");
            if (!core || core.transform.parent != grid.transform || !card || !entity || !survivor ||
                AssetDatabase.GetAssetPath(entity) != Folder + "/GridEntity.prefab" ||
                PrefabUtility.GetCorrespondingObjectFromSource(core) != entity ||
                AssetDatabase.GetAssetPath(survivor) != Folder + "/CampSurvivor.prefab")
                throw new System.InvalidOperationException("请核对反应炉、网格实体、幸存者和散卡预制体。");

            var tool = new WastelandSceneSetupTool();
            var managers = GameObject.Find("/_MANAGERS");
            var hud = notices.GetComponentInChildren<WastelandHudController>();
            if (!managers || managers.scene != scene || !managers.TryGetComponent<TabletopDragController>(out var input) ||
                !hud || PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(hud) != Folder + "/WastelandHUD.prefab")
                throw new System.InvalidOperationException("请核对管理器与 WastelandHUD 预制体。");
            tool.effectsArt = AssetDatabase.LoadAssetAtPath<WhiteboxArtSetSO>(EffectsPath);
            Undo.RegisterFullObjectHierarchyUndo(managers, "恶意卡战役");
            Undo.RegisterFullObjectHierarchyUndo(hud.gameObject, "战役界面");
            Undo.RegisterFullObjectHierarchyUndo(grid, "更新工业前哨产线");
            if (includeOutpost)
                tool.UpdateOutpost(board, core, card, table, notices, camera);
            else
            {
                tool.art = AssetDatabase.LoadAssetAtPath<WastelandArtSetSO>(ArtPath);
                tool.ConfigureConveyorMaterial();
                tool.BuildCombatArt();
                tool.UpdatePrefab("Stage", tool.ConfigureThreat);
                tool.UpdatePrefab("CampSurvivor", root => tool.ConfigureSurvivorHealth(root.GetComponent<CampSurvivorAgent>()));
                tool.UpdatePrefab("GridEntity", root => tool.ConfigurePort(root.GetComponent<GridEntity>()));
                tool.ConfigureWires(board, core);
            }
            tool.UpdatePrefab("WastelandHUD", tool.ConfigureHud);
            tool.ConfigureCombat(board, input, hud, stage.transform);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new System.InvalidOperationException("未能保存 " + ScenePath);
        }

        private void UpdateOutpost(WastelandGridBoard board, GridEntity core, TabletopEntityCard card,
            GameObject table, GameObject notices, GameObject camera)
        {
            var grid = board.transform;
            BuildArt();
            UpdatePrefab("Stage", ConfigureStage);
            UpdatePrefab("GridEntity", root => ConfigureEntity(root.GetComponent<GridEntity>()));
            UpdatePrefab("CampSurvivor", root => ConfigureSurvivor(root.GetComponent<CampSurvivorAgent>()));
            UpdatePrefab("TabletopCardPack", root => root.GetComponent<SortingGroup>().sortingOrder = 420);
            Undo.RegisterFullObjectHierarchyUndo(table, "全桌面空投");
            Undo.RegisterFullObjectHierarchyUndo(notices, "入账飘字层级");
            var worldCamera = camera.GetComponent<Camera>();
            Undo.RecordObject(worldCamera, "工业前哨底色");
            worldCamera.backgroundColor = new Color32(16, 20, 23, 255);
            for (int i = grid.childCount - 1; i >= 0; i--)
            {
                var child = grid.GetChild(i);
                if (child.name.StartsWith("Cell_") || child.name.StartsWith("Corner_") || child.name == "CampBoundary")
                    Undo.DestroyObjectImmediate(child.gameObject);
            }
            ConfigureGrid(board, core, card);
            SetDrops(table.transform);
            for (int i = 0; i < 4; i++)
                notices.transform.Find($"Notice_{i}").GetComponent<MeshRenderer>().sortingOrder = 800;
        }

        private void UpdatePrefab(string name, System.Action<GameObject> configure)
        {
            string path = $"{Folder}/{name}.prefab";
            var prefab = PrefabUtility.LoadPrefabContents(path);
            try
            {
                configure(prefab);
                if (!PrefabUtility.SaveAsPrefabAsset(prefab, path))
                    throw new System.InvalidOperationException("未能保存 " + path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefab);
            }
        }
        [MenuItem("Tools/UniversalVarietyStore/一键生成废土白盒 M1 场景 (Main_Wasteland)")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!Application.isBatchMode && (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) || AssetDatabase.IsValidFolder(Folder))
                && !EditorUtility.DisplayDialog("重建废土白盒", "将重建 Main_Wasteland 及其白盒预制体，手工改动会被覆盖。", "重建", "取消")) return;
            new WastelandSceneSetupTool().CreateScene();
        }

        public static void BuildSilent()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new System.InvalidOperationException("请在编辑模式下重建 Main_Wasteland。");
            new WastelandSceneSetupTool().CreateScene();
        }

        private void CreateScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            effectsArt = AssetDatabase.LoadAssetAtPath<WhiteboxArtSetSO>(EffectsPath);
            if (!effectsArt || !effectsArt.shadow || !effectsArt.vignette)
                throw new System.InvalidOperationException("缺少阴影或暗角贴图，请检查 " + EffectsPath);
            BuildArt();
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder(Root + "/Prefabs", "Wasteland");
            var managers = Node("_MANAGERS");
            var lighting = Node("_LIGHTING");
            var environment = Node("_ENVIRONMENT");
            var gameplay = Node("_GAMEPLAY");
            var ui = Node("_UI");

            var camera = Node("Main Camera", lighting).gameObject.AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.orthographic = true;
            camera.orthographicSize = Mathf.Max(7.2f, 13.4f / camera.aspect);
            camera.transform.localPosition = new Vector3(0, 0, -10);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(16, 20, 23, 255);
            camera.gameObject.AddComponent<AudioListener>();
            if (!camera.TryGetComponent<UniversalAdditionalCameraData>(out _))
                camera.gameObject.AddComponent<UniversalAdditionalCameraData>();

            var effects = managers.gameObject.AddComponent<HitstopManager>();
            Bind(effects, ("artSet", effectsArt));
            var bank = managers.gameObject.AddComponent<WastelandResourceBank>();
            var clock = managers.gameObject.AddComponent<WastelandTimeController>();
            var input = managers.gameObject.AddComponent<TabletopDragController>();
            var events = Node("EventSystem", managers).gameObject;
            events.AddComponent<EventSystem>();
            events.AddComponent<InputSystemUIInputModule>();

            var stage = SavePrefab("Stage", BuildStage);
            var backdrop = Place(stage, environment);
            foreach (var part in backdrop.GetComponentsInChildren<Transform>())
                part.gameObject.isStatic = true;
            var entity = SavePrefab("GridEntity", BuildEntity).GetComponent<GridEntity>();
            var board = Node("Grid", gameplay).gameObject.AddComponent<WastelandGridBoard>();
            var warehouse = Place(entity.gameObject, board.transform).GetComponent<GridEntity>();
            var survivor = SavePrefab("CampSurvivor", BuildSurvivor);
            Bind(board, ("entityPrefab", entity), ("warehouse", warehouse), ("clock", clock),
                ("bank", bank), ("survivorPrefab", survivor.GetComponent<CampSurvivorAgent>()));
            var card = SavePrefab("TabletopEntityCard", BuildCard).GetComponent<TabletopEntityCard>();
            ConfigureGrid(board, warehouse, card);
            var pack = SavePrefab("TabletopCardPack", root => BuildPack(root, card)).GetComponent<TabletopCardPack>();
            var table = Node("AirdropTable", gameplay);
            Place(pack.gameObject, Node("InitialDrop", table));
            Transform[] drops = { Node("Drop_1", table), Node("Drop_2", table), Node("Drop_3", table) };
            SetDrops(table);
            Bind(input, ("worldCamera", camera), ("clock", clock), ("board", board), ("bank", bank),
                ("packPrefab", pack), ("dropPoints", drops));

            var hudPrefab = SavePrefab("WastelandHUD", BuildHud);
            var hud = Place(hudPrefab, ui).GetComponent<WastelandHudController>();
            var labels = new List<TextMesh>(backdrop.GetComponentsInChildren<TextMesh>());
            labels.Add(warehouse.GetComponentInChildren<TextMesh>());
            var notices = new TextMesh[1 + drops.Length];
            for (int i = 0; i < notices.Length; i++)
            {
                notices[i] = Caption(ui, $"Notice_{i}", "", 0, 0, .29f, gold, 800);
                notices[i].gameObject.SetActive(false);
            }
            Bind(hud, ("stageLabels", labels.ToArray()), ("notices", notices), ("bank", bank),
                ("clock", clock), ("board", board), ("input", input), ("effects", effects));
            Bind(clock, ("worldCamera", camera), ("effects", effects), ("warehouse", warehouse),
                ("bank", bank), ("focusMask", hud.transform.Find("FocusMask").gameObject));

            ConfigureCombat(board, input, hud, backdrop.transform);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new System.InvalidOperationException("未能保存场景：" + ScenePath);
            Debug.Log("废土白盒与预制体已生成：" + ScenePath);
        }

        private void BuildArt()
        {
            if (!AssetDatabase.IsValidFolder(SpriteFolder))
                AssetDatabase.CreateFolder(Root + "/Art/Sprites", "Wasteland");
            art = AssetDatabase.LoadAssetAtPath<WastelandArtSetSO>(ArtPath);
            if (!art)
            {
                art = ScriptableObject.CreateInstance<WastelandArtSetSO>();
                AssetDatabase.CreateAsset(art, ArtPath);
            }

            art.tableMat = Export("TableMat9Slice", Mat, true);
            art.concreteGrain = Export("ConcreteGrain", ConcreteGrain, resolution: 512);
            art.hazardStripe = Export("HazardStripe", HazardStripe);
            art.workPad = Export("WorkPad", WorkPad);
            art.progressBack = Export("ProgressBarBack", (x, y) => White(Rounded(x, y, 10)));
            art.progressFill = Export("ProgressBarFill", (x, y) => White(true));
            art.cardBody = Export("CardBody9Slice", Body, true);
            art.cardHeader = Export("CardHeader9Slice", Header, true);
            art.frame = Export("Frame9Slice", Frame, true);
            art.reactor = Export("Icon_Reactor", Reactor);
            art.mine = Export("Icon_Mine", Mine);
            art.furnace = Export("Icon_Furnace", Furnace);
            art.armory = Export("Icon_Armory", Armory);
            art.survivor = Export("Icon_Survivor", Survivor);
            art.scrap = Export("Icon_Scrap", Scrap);
            art.pack = Export("Icon_Pack", Pack);
            BuildWireArt();
            BuildCombatArt();
        }

        private void BuildWireArt()
        {
            art.plate = Export("Icon_Plate", SteelPlate);
            art.gear = Export("Icon_Gear", Gear);
            art.portDot = Export("PortDot", PortDot, pixelsPerUnit: 128f / .28f);
            const string path = Root + "/Data/Config/WastelandWireMat.mat";
            var shader = Shader.Find("Sprites/Default");
            if (!shader || !shader.isSupported)
                throw new System.InvalidOperationException("连线材质需要 Sprites/Default");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else material.shader = shader;
            art.wireMaterial = material;
            BuildConveyorArt();
        }

        private void BuildConveyorArt()
        {
            art.blueprintBlock = Export("BlueprintBlock", (x, y) => White(Rounded(x, y, 14)), true);
            art.blueprintGrid = Export("BlueprintGrid", (x, y) =>
                White(x < 1 || y < 1 || x > 127 || y > 127), pixelsPerUnit: 128f / WastelandGridBoard.Pitch);

            var importer = WriteTexture("ConveyorBelt", ConveyorBelt, 256);
            importer.textureType = TextureImporterType.Default;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            art.conveyorBelt = AssetDatabase.LoadAssetAtPath<Texture2D>(importer.assetPath);
            if (!art.conveyorBelt || art.conveyorBelt.wrapMode != TextureWrapMode.Repeat)
                throw new System.InvalidOperationException("传送带平铺贴图导入失败：" + importer.assetPath);

            ConfigureConveyorMaterial();
        }

        private void ConfigureConveyorMaterial()
        {
            const string path = Root + "/Data/Config/WastelandConveyorMat.mat";
            const string shaderPath = Root + "/Shaders/WastelandConveyorScroll.shader";
            AssetDatabase.ImportAsset(shaderPath, ImportAssetOptions.ForceSynchronousImport);
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(shaderPath);
            if (!shader || ShaderUtil.ShaderHasError(shader))
                throw new System.InvalidOperationException("请检查传送带着色器：" + shaderPath);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.mainTexture = art.conveyorBelt;
            material.mainTextureOffset = Vector2.zero;
            art.conveyorMaterial = material;
            EditorUtility.SetDirty(material);
            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssetIfDirty(art);
            AssetDatabase.SaveAssetIfDirty(material);
        }

        // 每世界单位重复三枚朝 +X 的箭头，两条亮轨沿 U 方向无缝延伸。
        private static Color32 ConveyorBelt(float x, float y)
        {
            float dy = Mathf.Abs(y - 128);
            if (dy > 114) return new Color32(9, 19, 27, 255);
            if (dy > 88) return new Color32(186, 215, 231, 255);
            float u = x * 3 % 256;
            float tip = 204 - dy * 1.65f;
            if (dy < 65 && u <= tip && u >= tip - 71) return White(true);
            return new Color32(24, 40, 52, 255);
        }

        private static TextureImporter WriteTexture(string name, System.Func<float, float, Color32> sample, int resolution)
        {
            string path = $"{SpriteFolder}/{name}.png";
            var texture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false);
            texture.SetPixels32(Rasterize(sample, resolution));
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return (TextureImporter)AssetImporter.GetAtPath(path);
        }

        private Sprite Export(string name, System.Func<float, float, Color32> sample, bool sliced = false,
            int resolution = 128, float pixelsPerUnit = 80)
        {
            var importer = WriteTexture(name, sample, resolution);
            string path = importer.assetPath;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = name == "ConcreteGrain" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            var border = sliced ? new Vector4(24, 24, 24, 24) : Vector4.zero;
            importer.spriteBorder = border;
            importer.SaveAndReimport();
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (!sprite || sprite.border != border)
                throw new System.InvalidOperationException("贴图或九宫格导入失败：" + path);
            return sprite;
        }

        // 以左上角为原点画矢量轮廓。4×4 子像素按覆盖率合成，透明边缘不混入黑色。
        private static Color32[] Rasterize(System.Func<float, float, Color32> sample, int resolution)
        {
            var pixels = new Color32[resolution * resolution];
            for (int y = 0; y < resolution; y++)
            for (int x = 0; x < resolution; x++)
            {
                int count = 0;
                int red = 0;
                int green = 0;
                int blue = 0;
                for (int j = 0; j < 4; j++)
                for (int i = 0; i < 4; i++)
                {
                    var c = sample(x + (i + .5f) / 4, y + (j + .5f) / 4);
                    if (c.a == 0) continue;
                    count++;
                    red += c.r;
                    green += c.g;
                    blue += c.b;
                }
                if (count > 0)
                    pixels[(resolution - 1 - y) * resolution + x] = new Color32((byte)(red / count), (byte)(green / count),
                        (byte)(blue / count), (byte)((count * 255 + 8) / 16));
            }
            return pixels;
        }

        private static Color32 White(bool inside) => inside ? new Color32(255, 255, 255, 255) : default;

        private static bool Disk(float x, float y, float radius) => x * x + y * y <= radius * radius;

        private static bool Rounded(float x, float y, float radius, float inset = 0) =>
            Disk(System.Math.Max(0, System.Math.Abs(x - 64) - 64 + radius),
                System.Math.Max(0, System.Math.Abs(y - 64) - 64 + radius), radius - inset);

        private static Color32 Mat(float x, float y)
        {
            if (!Rounded(x, y, 19)) return default;
            if (!Rounded(x, y, 19, 2)) return new Color32(136, 129, 122, 255);
            if (y > 122) return new Color32(191, 184, 176, 255);
            return White(true);
        }

        // 周期噪声和分叉细缝在四边连续；只让亮度小幅偏离水泥底色。
        private static Color32 ConcreteGrain(float x, float y)
        {
            float u = x / 512;
            float v = y / 512;
            float cloud = TileNoise(u, v, 5);
            float grit = TileNoise(u, v, 64);
            float pores = TileNoise(u, v, 256);
            float seam = TileNoise(u, v, 9) + grit * .13f + pores * .035f;
            float crack = Mathf.Clamp01(1 - Mathf.Abs(seam - .51f) * 48) *
                Mathf.SmoothStep(0, 1, (cloud - .52f) * 7);
            int shade = Mathf.RoundToInt((cloud - .5f) * 13 + (grit - .5f) * 7 + (pores - .5f) * 11 - crack * 19);
            return new Color32((byte)(35 + shade), (byte)(39 + shade), (byte)(42 + shade), 255);
        }

        private static float TileNoise(float u, float v, int frequency)
        {
            float x = u * frequency;
            float y = v * frequency;
            int i = (int)x;
            int j = (int)y;
            float tx = Mathf.SmoothStep(0, 1, x - i);
            float ty = Mathf.SmoothStep(0, 1, y - j);
            return Mathf.Lerp(Mathf.Lerp(Value(i, j), Value(i + 1, j), tx),
                Mathf.Lerp(Value(i, j + 1), Value(i + 1, j + 1), tx), ty);

            float Value(int a, int b)
            {
                uint h = (uint)(a % frequency + b % frequency * frequency);
                h = unchecked((h ^ 2747636419u) * 2654435769u);
                h = unchecked((h ^ (h >> 16)) * 2654435769u);
                return (h >> 16) / 65535f;
            }
        }

        private static Color32 HazardStripe(float x, float y) => White((x + .15f * y) % 29 < 15);

        private static Color32 WorkPad(float x, float y)
        {
            if (!Rounded(x, y, 12)) return default;
            if (!Rounded(x, y, 12, 3)) return new Color32(98, 110, 115, 255);
            if ((x < 20 || x > 108) && y > 13 && y < 115 && (x * 2 + y) % 27 < 12)
                return new Color32(185, 144, 61, 255);
            return new Color32(49, 58, 64, 255);
        }
        private static Color32 Body(float x, float y)
        {
            if (!Rounded(x, y, 14)) return default;
            if (!Rounded(x, y, 14, 2)) return new Color32(36, 29, 24, 255);
            return y > 122 ? new Color32(210, 192, 168, 255) : new Color32(244, 237, 224, 255);
        }

        private static Color32 Header(float x, float y) => White(y >= 12 || Rounded(x, y, 12));

        private static Color32 Frame(float x, float y) =>
            White(Rounded(x, y, 18) && !Rounded(x, y, 18, 3));

        private static bool Polygon(float x, float y, int[] vertices)
        {
            bool inside = false;
            int previous = vertices.Length - 2;
            for (int i = 0; i < vertices.Length; i += 2)
            {
                int left = vertices[i];
                int top = vertices[i + 1];
                int bottom = vertices[previous + 1];
                if ((top > y) != (bottom > y) &&
                    x < left + (y - top) * (vertices[previous] - left) / (bottom - top))
                    inside = !inside;
                previous = i;
            }
            return inside;
        }

        private static Color32 Reactor(float x, float y)
        {
            float dx = Mathf.Abs(x - 64);
            float dy = Mathf.Abs(y - 64);
            bool casing = dx < 50 && dy < 45 && dx + dy < 76;
            bool clamps = dx < 31 && dy > 49 && dy < 58;
            bool vents = dx > 54 && dx < 61 && dy < 26 && (dy < 6 || dy > 13);
            bool ring = Disk(dx, dy, 27) && !Disk(dx, dy, 19) && (dx > 5 || dy < 5);
            return White(clamps || vents || (casing && !Disk(dx, dy, 34)) || ring || Disk(dx, dy, 12));
        }
        private static readonly int[] PickHead = { 25, 15, 53, 14, 75, 22, 86, 11, 101, 26,
            91, 37, 106, 60, 114, 91, 93, 65, 66, 40, 42, 25 };
        private static readonly int[] PickHandle = { 10, 102, 66, 46, 79, 59, 23, 115 };
        private static readonly int[] Crystal = { 67, 111, 82, 79, 93, 97, 110, 88, 101, 111 };

        private static Color32 Mine(float x, float y) =>
            White(Polygon(x, y, PickHead) || Polygon(x, y, PickHandle) || Polygon(x, y, Crystal));

        private static readonly int[] Flame = { 54, 6, 79, 26, 88, 53, 102, 38, 108, 65,
            104, 87, 88, 105, 72, 113, 81, 91, 76, 75, 62, 61, 59, 79, 48, 90,
            55, 113, 36, 104, 23, 87, 19, 66, 29, 42, 38, 59, 54, 36 };

        private static Color32 Furnace(float x, float y) => White(Polygon(x, y, Flame));

        private static readonly int[] Sword = { 11, 9, 34, 14, 85, 69, 98, 56, 106, 65,
            93, 78, 115, 100, 102, 113, 80, 91, 67, 104, 58, 95, 71, 82, 16, 32 };

        private static Color32 Armory(float x, float y) =>
            White(Polygon(x, y, Sword) || (System.Math.Abs(x - y) > 20 && Polygon(128 - x, y, Sword)));

        private static Color32 Survivor(float x, float y)
        {
            float dx = System.Math.Abs(x - 64);
            bool helmet = y <= 46 && Disk(dx, y - 50, 38) && (dx > 5 || y > 33);
            bool brim = dx < 46 && y >= 46 && y < 56;
            bool mask = y > 61 && Disk(dx, y - 55, 34) && (dx > 23 || y > 71);
            bool coat = y > 84 && y < 115 && dx < 52 && y > 76 + .44f * dx && dx > (113 - y) * .85f;
            return White(helmet || brim || mask || coat);
        }

        private static Color32 Scrap(float x, float y)
        {
            x = System.Math.Abs(x - 64);
            y = System.Math.Abs(y - 64);
            bool teeth = (x < 11 && y < 55) || (y < 11 && x < 55)
                || (System.Math.Abs(x - y) < 15 && x + y < 78);
            bool socket = x < 20 && y + .57735f * x < 23;
            return White((teeth || Disk(x, y, 42)) && !socket);
        }

        private static Color32 SteelPlate(float x, float y)
        {
            float dx = Mathf.Abs(x - 64);
            float dy = Mathf.Abs(y - 64);
            bool rivet = Disk(dx - 38, dy - 24, 8) && !Disk(dx - 38, dy - 24, 4);
            return White(dx < 55 && dy < 41 && dx + dy < 87 && !rivet);
        }

        private static Color32 Gear(float x, float y)
        {
            float dx = Mathf.Abs(x - 64);
            bool shield = dx < 49 && y > 9 + .31f * dx && y < 120 - .024f * dx * dx;
            bool chevron = dx < 30 && Mathf.Abs(y - 67 + dx * .55f) < 8;
            return White(shield && !chevron);
        }

        private static Color32 PortDot(float x, float y)
        {
            float radius = new Vector2(x - 64, y - 64).magnitude;
            if (radius > 63 || radius < 24) return default;
            if (radius > 55 || radius < 32) return new Color32(38, 42, 46, 255);
            return y < 88 ? White(true) : new Color32(178, 187, 194, 255);
        }

        private static Color32 Pack(float x, float y)
        {
            float dx = System.Math.Abs(x - 64);
            bool lid = y > 18 && y < 52 && dx < 54 && dx < 37 + (y - 18) * .7f;
            bool box = y > 58 && y < 110 && dx < 50;
            bool strap = dx < 10 && y > 18 && y < 82 - .65f * dx;
            bool stencil = y > 89 && y < 97 && x > 26 && x < 47;
            return White(strap || ((lid || box) && (dx > 16 || y > 88) && !stencil));
        }

        private void BuildStage(GameObject root)
        {
            var stage = root.transform;
            Plate(stage, "TabletopMat", art.tableMat, -14, 0, BoardY, BoardWidth, BoardHeight, Color.white);
            Node("ConcreteGrain", stage).gameObject.AddComponent<SpriteRenderer>();
            Plate(stage, "SteelRim", art.frame, -12, 0, BoardY, BoardWidth, BoardHeight, Color.white);
            var badge = Node("ThreatBadge", stage);
            Plate(badge, "Backing", art.tableMat, -10, 0, 0, 2.70f, .68f, Color.white);
            Plate(badge, "StatusLight", art.tableMat, -9, -1.02f, 0, .14f, .14f, new Color32(227, 132, 96, 255));
            Caption(badge, "Status", "威胁：暂无", .16f, 0, .29f, paper, -8);
            ConfigureStage(root);
        }

        private void ConfigureStage(GameObject root)
        {
            var stage = root.transform;
            var mat = stage.Find("TabletopMat").GetComponent<SpriteRenderer>();
            mat.color = new Color32(35, 39, 42, 255);
            mat.size = new Vector2(BoardWidth + .14f, BoardHeight + .14f);
            var grainNode = stage.Find("DotGrain");
            if (!grainNode) grainNode = stage.Find("ConcreteGrain");
            var grain = grainNode.GetComponent<SpriteRenderer>();
            grain.name = "ConcreteGrain";
            grain.transform.localPosition = Vector3.up * BoardY;
            grain.sprite = art.concreteGrain;
            grain.color = Color.white;
            grain.drawMode = SpriteDrawMode.Tiled;
            grain.size = new Vector2(BoardWidth, BoardHeight);
            grain.sortingOrder = -13;
            var rimNode = stage.Find("CopperRim");
            if (!rimNode) rimNode = stage.Find("SteelRim");
            var rim = rimNode.GetComponent<SpriteRenderer>();
            rim.name = "SteelRim";
            rim.size = mat.size;
            rim.color = new Color32(85, 98, 103, 255);
            var badge = stage.Find("ThreatBadge");
            ConfigureThreat(root);
            badge.localPosition = new Vector3(BoardWidth * .5f - 1.35f, BoardY + BoardHeight * .5f + .51f);
            badge.Find("Backing").GetComponent<SpriteRenderer>().color = new Color32(45, 54, 59, 255);
            for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
            {
                string name = $"Hazard_{x}_{y}";
                if (stage.Find(name)) continue;
                var stripe = Plate(stage, name, art.hazardStripe, -11, x * (BoardWidth * .5f - .70f),
                    BoardY + y * (BoardHeight * .5f - .14f), 1.12f, .13f, new Color32(223, 169, 52, 191));
                stripe.flipX = x == y;
                stripe.gameObject.isStatic = true;
            }
        }

        private static void SetDrops(Transform table)
        {
            table.Find("InitialDrop").localPosition = new Vector3(-6.65f, BoardY + 1.65f);
            table.Find("Drop_1").localPosition = new Vector3(6.65f, BoardY - 1.65f);
            table.Find("Drop_2").localPosition = new Vector3(6.65f, BoardY + 1.65f);
            table.Find("Drop_3").localPosition = new Vector3(-6.65f, BoardY - 1.65f);
        }

        private void ConfigureGrid(WastelandGridBoard board, GridEntity core, TabletopEntityCard card)
        {
            var grid = board.transform;
            grid.localPosition = Vector3.up * BoardY;
            core.transform.localPosition = Vector3.zero;
            core.transform.localScale = Vector3.one * 1.16f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(core.transform);
            var frames = new SpriteRenderer[9];
            for (int i = 0; i < frames.Length; i++)
            {
                string name = $"Guide_{i}";
                var guide = grid.Find(name);
                if (guide) frames[i] = guide.GetComponent<SpriteRenderer>();
                else
                {
                    frames[i] = Plate(grid, name, art.frame, 510, 0, 0, 1.82f, 1.82f, Color.white);
                    Undo.RegisterCreatedObjectUndo(frames[i].gameObject, "局部部署参考格");
                }
                frames[i].enabled = false;
            }
            var preview = grid.Find("Preview");
            var ghost = preview ? preview.GetComponent<SpriteRenderer>() :
                Plate(grid, "Preview", art.tableMat, -1, 0, 0, 1.52f, 1.52f, gold);
            ghost.enabled = false;
            Bind(board, ("art", art), ("frames", frames), ("ghost", ghost), ("orePrefab", card));
            ConfigureWires(board, core);
        }

        private void ConfigureWires(WastelandGridBoard board, GridEntity core)
        {
            var port = core.transform.Find("OutputPort").gameObject;
            port.SetActive(false);
            PrefabUtility.RecordPrefabInstancePropertyModifications(port);
            var backdrop = Layer("BlueprintBackdrop", art.blueprintBlock, 450, new Color32(14, 26, 38, 133));
            var grid = Layer("BlueprintGrid", art.blueprintGrid, 451, new Color32(128, 205, 244, 78));
            grid.tileMode = SpriteTileMode.Continuous;
            var ring = Line("WireRadiusRing", true, .035f, 490);
            ring.startColor = ring.endColor = new Color32(141, 248, 187, 146);
            var preview = Line("WirePreview", false, .34f, 520);
            preview.sharedMaterial = art.conveyorMaterial;
            preview.textureMode = LineTextureMode.Tile;
            Bind(board, ("wireRadiusRing", ring), ("wirePreviewLine", preview),
                ("blueprintBackdrop", backdrop), ("blueprintGrid", grid));

            SpriteRenderer Layer(string name, Sprite sprite, int order, Color tint)
            {
                var node = board.transform.Find(name);
                if (!node)
                {
                    node = Node(name, board.transform);
                    node.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
                    Undo.RegisterCreatedObjectUndo(node.gameObject, "布线视图底板");
                }
                if (!node.TryGetComponent<SpriteRenderer>(out var layer))
                    layer = Undo.AddComponent<SpriteRenderer>(node.gameObject);
                layer.sprite = sprite;
                layer.drawMode = sprite.border == Vector4.zero ? SpriteDrawMode.Tiled : SpriteDrawMode.Sliced;
                layer.size = new Vector2(BoardWidth, BoardHeight);
                layer.sortingOrder = order;
                layer.color = tint;
                layer.enabled = false;
                return layer;
            }

            LineRenderer Line(string name, bool loop, float width, int order)
            {
                var node = board.transform.Find(name);
                if (!node)
                {
                    node = Node(name, board.transform);
                    Undo.RegisterCreatedObjectUndo(node.gameObject, "产线预览");
                }
                if (!node.TryGetComponent<LineRenderer>(out var line))
                    line = Undo.AddComponent<LineRenderer>(node.gameObject);
                line.sharedMaterial = art.wireMaterial;
                line.useWorldSpace = true;
                line.loop = loop;
                line.widthCurve = AnimationCurve.Constant(0, 1, 1);
                line.widthMultiplier = width;
                line.numCapVertices = 0;
                line.numCornerVertices = 0;
                line.sortingOrder = order;
                line.positionCount = 0;
                line.enabled = false;
                return line;
            }
        }

        private void BuildEntity(GameObject root)
        {
            var entity = root.AddComponent<GridEntity>();
            BuildVisual(entity, 1.52f, 1.04f, CardKind.Warehouse, 200);
            Trigger(root, 1.52f, 1.04f);
            ConfigureEntity(entity);
        }

        private void ConfigureEntity(GridEntity entity)
        {
            var root = entity.transform;
            var visual = root.Find("Visual");
            var title = visual.Find("Title").GetComponent<TextMesh>();
            var icon = visual.Find("Icon").GetComponent<SpriteRenderer>();
            var header = visual.Find("Header").GetComponent<SpriteRenderer>();
            (title.text, icon.sprite, header.color) = art.Appearance(CardKind.Warehouse);
            title.characterSize = .205f * 10 / title.fontSize;
            title.transform.localPosition = Vector3.down * .276f;
            icon.transform.localPosition = Vector3.up * .047f;
            icon.transform.localScale = Vector3.one * (.46f / icon.sprite.bounds.size.x);
            header.transform.localPosition = Vector3.up * .365f;
            visual.Find("Face").GetComponent<SpriteRenderer>().size = new Vector2(1.52f, 1.04f);
            visual.Find("Highlight").GetComponent<SpriteRenderer>().size = new Vector2(1.61f, 1.13f);
            root.Find("Shadow").localPosition = Vector3.down * .49f;
            entity.GetComponent<BoxCollider2D>().size = new Vector2(1.52f, 1.04f);
            var status = visual.Find("MiningStatus");
            if (!status) status = Caption(visual, "MiningStatus", "点击开采", 0, .365f, .195f, paper, 5).transform;
            status.localPosition = header.transform.localPosition;
            status.GetComponent<TextMesh>().color = paper;
            status.gameObject.SetActive(false);

            var pad = root.Find("WorkPad");
            var padSize = new Vector2(1.32f, 0.68f);
            if (!pad) pad = Plate(root, "WorkPad", art.workPad, -3, 0, -1.00f, padSize.x, padSize.y, Color.white).transform;
            pad.localPosition = new Vector3(0, -1.00f, 0);
            var padRenderer = pad.GetComponent<SpriteRenderer>();
            padRenderer.size = padSize;
            if (padRenderer.drawMode == SpriteDrawMode.Simple)
            {
                var spriteSize = padRenderer.sprite.bounds.size;
                pad.localScale = new Vector3(padSize.x / spriteSize.x, padSize.y / spriteSize.y, 1);
            }
            pad.gameObject.SetActive(false);
            var bar = visual.Find("ProgressBar");
            if (!bar)
            {
                bar = Node("ProgressBar", visual, 0, -.425f);
                Plate(bar, "Back", art.progressBack, 6, 0, 0, 1.32f, .122f, new Color32(23, 32, 35, 255));
                var pivot = Node("FillOrigin", bar, -.625f, 0);
                Plate(pivot, "Fill", art.progressFill, 7, .625f, 0, 1.25f, .068f, new Color32(92, 235, 178, 255));
            }
            bar.gameObject.SetActive(false);
            Bind(entity, ("miningStatus", status.GetComponent<TextMesh>()), ("sorting", root.GetComponent<SortingGroup>()),
                ("workPad", pad), ("progressBar", bar.gameObject), ("progressFill", bar.Find("FillOrigin")));
            ConfigurePort(entity);
        }

        private void ConfigurePort(GridEntity entity)
        {
            ConfigureHealth(entity, 1.30f, -.54f);
            var node = entity.transform.Find("OutputPort");
            if (!node) node = Node("OutputPort", entity.transform);
            // 端口只保留分流数据，旧预制体上的圆点和触发器不再参与显示与拾取。
            node.gameObject.SetActive(false);
            if (!node.TryGetComponent<WirePort>(out var port)) port = node.gameObject.AddComponent<WirePort>();
            var overlay = entity.transform.Find("BlueprintOverlay");
            if (!overlay) overlay = Node("BlueprintOverlay", entity.transform);
            if (!overlay.TryGetComponent<SpriteRenderer>(out var block))
                block = overlay.gameObject.AddComponent<SpriteRenderer>();
            block.sprite = art.blueprintBlock;
            block.drawMode = SpriteDrawMode.Sliced;
            block.size = Vector2.one * 1.68f;
            block.sortingOrder = 50;
            block.enabled = false;
            Bind(entity, ("outputPort", port), ("blueprintOverlay", block));
        }

        private void BuildSurvivor(GameObject root)
        {
            var agent = root.AddComponent<CampSurvivorAgent>();
            BuildVisual(agent, CampSurvivorAgent.Width, CampSurvivorAgent.Height, CardKind.Survivor, 200);
            Trigger(root, CampSurvivorAgent.Width, CampSurvivorAgent.Height);
            ConfigureSurvivor(agent);
        }

        private void ConfigureSurvivor(CampSurvivorAgent agent)
        {
            var visual = agent.transform.Find("Visual");
            visual.Find("Header").GetComponent<SpriteRenderer>().color = art.Appearance(CardKind.Survivor).tint;
            var status = visual.Find("Status").GetComponent<TextMesh>();
            status.color = paper;
            status.characterSize = .185f * 10 / status.fontSize;
            Bind(agent, ("sorting", agent.GetComponent<SortingGroup>()));
            ConfigureSurvivorHealth(agent);
        }
        private void BuildCard(GameObject root)
        {
            var card = root.AddComponent<TabletopEntityCard>();
            BuildVisual(card, 1.36f, 1.70f, CardKind.Mine, 20);
            var target = Trigger(root, 1.36f, 1.70f);
            target.enabled = false;
            Bind(card, ("target", target), ("sorting", root.GetComponent<SortingGroup>()));
        }

        private void BuildPack(GameObject root, TabletopEntityCard card)
        {
            var pack = root.AddComponent<TabletopCardPack>();
            BuildVisual(pack, 1.48f, 1.88f, CardKind.Pack, 420);
            Bind(pack, ("target", Trigger(root, 1.48f, 1.88f)), ("cardPrefab", card));
        }

        private void BuildVisual(Component owner, float width, float height, CardKind kind, int order)
        {
            var root = owner.gameObject;
            var (title, symbol, tint) = art.Appearance(kind);
            bool pack = kind == CardKind.Pack;
            root.AddComponent<SortingGroup>().sortingOrder = order;
            var shadow = Plate(root.transform, "Shadow", effectsArt.shadow, 0, 0, -height * .47f, width, .36f, Color.white);
            var visual = Node("Visual", root.transform);
            Plate(visual, "Face", art.cardBody, 1, 0, 0, width, height, Color.white);
            float band = pack || kind == CardKind.Malice ? .39f : .26f;
            float top = height * .5f - .025f;
            var header = Plate(visual, "Header", art.cardHeader, 2, 0, top - band * .5f, width - .05f, band, tint);
            float iconSize = height - band - .48f;
            var icon = Plate(visual, "Icon", symbol, 3, 0, (.42f - band) * .5f, iconSize, iconSize, ink);
            var outline = Plate(visual, "Highlight", art.frame, 4, 0, 0, width + .09f, height + .09f, gold);
            var label = Caption(visual, "Title", title, 0, -height * .5f + .28f, pack ? .30f : width * .17f, ink, 5);
            if (pack)
                Bind(owner, ("seal", Caption(visual, "Seal", "点击撕开", 0, top - band * .5f, .202f, ink, 5)));
            else if (kind is CardKind.Survivor or CardKind.Raider)
                Bind(owner, ("status", Caption(visual, "Status", kind == CardKind.Raider ? "袭扰" : "闲逛",
                    0, top - band * .5f, .18f, paper, 5)));
            else if (kind == CardKind.Malice)
                ConfigureWarning((MaliceCard)owner, label, icon, top - band * .5f);
            else
                Bind(owner, ("art", art), ("header", header), ("icon", icon));

            var juice = root.AddComponent<CardJuiceAnimator>();
            if (kind is CardKind.Malice or CardKind.Raider)
            {
                visual.Find("Face").GetComponent<SpriteRenderer>().color = new Color32(58, 25, 31, 255);
                icon.color = new Color32(255, 117, 85, 255);
                label.color = paper;
                ConfigureBurst(root, visual, shadow);
            }
            juice.Bind(visual, shadow, outline);
            Bind(owner, ("juice", juice), ("label", label));
        }

        private void BuildHud(GameObject root)
        {
            root.layer = LayerMask.NameToLayer("UI");
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1;
            root.AddComponent<GraphicRaycaster>();

            var mask = Rect(root.transform, "FocusMask", 0, 0, 0, 0);
            mask.anchorMin = Vector2.zero;
            mask.anchorMax = Vector2.one;
            var dimmer = mask.gameObject.AddComponent<Image>();
            dimmer.raycastTarget = false;
            dimmer.color = new Color32(5, 10, 14, 27);
            var vignette = Rect(mask, "Vignette", 0, 0, 0, 0).gameObject.AddComponent<Image>();
            vignette.rectTransform.anchorMin = Vector2.zero;
            vignette.rectTransform.anchorMax = Vector2.one;
            vignette.raycastTarget = false;
            vignette.sprite = effectsArt.vignette;
            vignette.color = new Color32(7, 13, 19, 82);
            mask.gameObject.SetActive(false);

            var bar = Rect(root.transform, "TopBar", 0, -52, 0, 104);
            bar.anchorMin = Vector2.up;
            bar.anchorMax = Vector2.one;
            bar.gameObject.AddComponent<Image>().color = new Color32(27, 23, 20, 255);
            var rule = Rect(bar, "CopperRule", 0, -51, 0, 2);
            rule.anchorMin = new Vector2(0, .5f);
            rule.anchorMax = new Vector2(1, .5f);
            var copper = rule.gameObject.AddComponent<Image>();
            copper.color = new Color32(92, 75, 59, 255);
            copper.raycastTarget = false;

            var coins = Capsule(bar, "Coins", $"废土币  {WastelandResourceBank.StartingCoins}", 36, 208, gold);
            var scrap = Capsule(bar, "Scrap", "废铁  0", 260, 176, new Color32(232, 175, 134, 255));
            var deployed = Capsule(bar, "Deployed", "建筑0  居民0", 452, 194, new Color32(151, 208, 174, 255));
            var speed = Capsule(bar, "Speed", "正常  1x", 662, 264, paper);

            var slot = Rect(bar, "BuyPack", -182, 1, 292, 76);
            slot.anchorMin = slot.anchorMax = new Vector2(1, .5f);
            var face = Panel(slot, art.tableMat, gold);
            face.raycastTarget = true;
            var buy = slot.gameObject.AddComponent<Button>();
            buy.targetGraphic = face;
            buy.navigation = new Navigation { mode = Navigation.Mode.None };
            var seal = Rect(slot, "Seal", -104, 0, 54, 54).gameObject.AddComponent<Image>();
            seal.sprite = art.pack;
            seal.color = ink;
            seal.raycastTarget = false;
            Label(slot, "Caption", "补给包", -24, 0, 106, 29, ink);
            var price = Rect(slot, "Price", 87, 0, 92, 50);
            Panel(price, art.tableMat, ink);
            Label(price, "Amount", $"{WastelandResourceBank.PackCost}币", 0, 0, 82, 25, paper);
            Bind(root.AddComponent<WastelandHudController>(), ("buy", buy), ("coins", coins), ("scrap", scrap),
                ("deployed", deployed), ("speed", speed));
            ConfigureHud(root);

        }

        private Text Capsule(Transform bar, string name, string value, float left, float width, Color accent)
        {
            var pill = Rect(bar, name, left + width * .5f, 1, width, 58);
            pill.anchorMin = pill.anchorMax = new Vector2(0, .5f);
            Panel(pill, art.tableMat, new Color32(56, 46, 39, 255));
            Panel(Rect(pill, "Marker", 23 - width * .5f, 0, 10, 18), art.tableMat, accent);
            return Label(pill, "Value", value, 10, 0, width - 40, 25, accent);
        }

        private void ConfigureHud(GameObject root)
        {
            var bar = root.transform.Find("TopBar");
            ConfigureCombatHud(root, bar);
            var scrap = (RectTransform)bar.Find("Scrap");
            const float width = 292;
            scrap.sizeDelta = new Vector2(width, scrap.sizeDelta.y);
            scrap.anchoredPosition = new Vector2(260 + width * .5f, 1);
            ((RectTransform)scrap.Find("Marker")).anchoredPosition = new Vector2(23 - width * .5f, 0);
            var label = scrap.Find("Value").GetComponent<Text>();
            label.rectTransform.sizeDelta = new Vector2(width - 40, 52);
            label.fontSize = 22;
            label.text = "废铁 0  钢板 0  装备 0";
            ((RectTransform)bar.Find("Deployed")).anchoredPosition = new Vector2(665, 1);
            ((RectTransform)bar.Find("Speed")).anchoredPosition = new Vector2(910, 1);

            var toggle = (RectTransform)bar.Find("WiringToggle");
            if (!toggle)
            {
                toggle = Rect(bar, "WiringToggle", 1148, 1, 180, 64);
                toggle.anchorMin = toggle.anchorMax = new Vector2(0, .5f);
                var face = Panel(toggle, art.tableMat, new Color32(33, 54, 67, 255));
                face.raycastTarget = true;
                var button = toggle.gameObject.AddComponent<Button>();
                button.targetGraphic = face;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                Panel(Rect(toggle, "Border", 0, 0, 180, 64), art.frame, new Color32(175, 133, 89, 255));
                Label(toggle, "Caption", "布线视图", 0, 0, 158, 26, paper);
            }
            Bind(root.GetComponent<WastelandHudController>(), ("wiringToggle", toggle.GetComponent<Button>()),
                ("wiringLabel", toggle.Find("Caption").GetComponent<Text>()),
                ("wiringBorder", toggle.Find("Border").GetComponent<Image>()));
        }

        private Image Panel(RectTransform rect, Sprite sprite, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = color;
            return image;
        }

        private RectTransform Rect(Transform parent, string name, float x, float y, float width, float height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.gameObject.layer = parent.gameObject.layer;
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, y);
            return rect;
        }

        private Text Label(Transform parent, string name, string value, float x, float y, float width, int size, Color color)
        {
            var text = Rect(parent, name, x, y, width, 52).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.color = color;
            text.text = value;
            return text;
        }

        private Transform Node(string name, Transform parent = null, float x = 0, float y = 0)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            node.localPosition = new Vector3(x, y);
            return node;
        }

        private SpriteRenderer Plate(Transform parent, string name, Sprite sprite, int order, float x, float y,
            float width, float height, Color color)
        {
            var node = Node(name, parent, x, y);
            node.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
            var renderer = node.gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            renderer.color = color;
            if (sprite.border != Vector4.zero)
            {
                renderer.drawMode = SpriteDrawMode.Sliced;
                renderer.size = new Vector2(width, height);
            }
            else
                node.localScale = new Vector3(width / sprite.bounds.size.x, height / sprite.bounds.size.y, 1);
            return renderer;
        }

        private TextMesh Caption(Transform parent, string name, string title, float x, float y,
            float size, Color color, int order = 0)
        {
            var node = Node(name, parent, x, y);
            node.gameObject.AddComponent<MeshRenderer>();
            var label = node.gameObject.AddComponent<TextMesh>();
            label.font = font;
            label.fontSize = 72;
            label.characterSize = size * 10 / label.fontSize;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = color;
            label.text = title;
            var renderer = node.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = font.material;
            renderer.sortingOrder = order;
            return label;
        }

        private BoxCollider2D Trigger(GameObject root, float width, float height)
        {
            var target = root.AddComponent<BoxCollider2D>();
            target.isTrigger = true;
            target.size = new Vector2(width, height);
            return target;
        }

        private void Bind(Component component, params (string field, object value)[] fields)
        {
            using var serialized = new SerializedObject(component);
            foreach (var (field, value) in fields)
            {
                var property = serialized.FindProperty(field) ?? throw new System.MissingFieldException(component.name, field);
                if (value is Object[] array)
                {
                    property.arraySize = array.Length;
                    for (int i = 0; i < array.Length; i++)
                        property.GetArrayElementAtIndex(i).objectReferenceValue = array[i];
                }
                else property.objectReferenceValue = (Object)value;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private GameObject SavePrefab(string name, System.Action<GameObject> build)
        {
            var root = new GameObject(name);
            build(root);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{Folder}/{name}.prefab");
            Object.DestroyImmediate(root);
            if (!prefab) throw new System.InvalidOperationException("未能保存预制体：" + name);
            return prefab;
        }

        private GameObject Place(GameObject prefab, Transform parent, Vector3 offset = default)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.transform.localPosition = offset;
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
            return instance;
        }
    }
}
