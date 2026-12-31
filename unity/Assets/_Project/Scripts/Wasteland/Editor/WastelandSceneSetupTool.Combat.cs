using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace UniversalVarietyStore.Wasteland
{
    public sealed partial class WastelandSceneSetupTool
    {
        private void BuildCombatArt()
        {
            // 沿用白盒图标的矢量轮廓与抗锯齿导出流程。
            int[] mask = { 8, 15, 36, 32, 48, 21, 64, 31, 80, 21, 92, 32, 120, 15,
                109, 69, 98, 84, 96, 110, 78, 88, 64, 116, 50, 88, 32, 110, 30, 84, 19, 69 };
            int[] eye = { 23, 46, 57, 60, 49, 71, 32, 65 };
            int[] shard = { 13, 65, 33, 20, 54, 39, 74, 6, 111, 31, 104, 79, 62, 122 };
            art.raider = Export("Icon_Raider", (x, y) =>
                White(Polygon(x, y, mask) && !Polygon(Mathf.Min(x, 128 - x), y, eye)));
            art.monsterMaterial = Export("Icon_MonsterMaterial", (x, y) =>
            {
                if (!Polygon(x, y, shard)) return default;
                if (x > 70 - y * .08f) return new Color32(100, 46, 143, 255);
                return y < x ? new Color32(223, 174, 255, 255) : new Color32(163, 76, 222, 255);
            });
            art.armedBadge = art.armory;
            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssetIfDirty(art);
        }

        private void ConfigureThreat(GameObject root)
        {
            var badge = root.transform.Find("ThreatBadge");
            if (!badge.TryGetComponent<BoxCollider2D>(out _)) Trigger(badge.gameObject, 2.7f, .68f);
        }

        private void ConfigureCombat(WastelandGridBoard board, TabletopDragController input,
            WastelandHudController hud, Transform stage)
        {
            var enemy = CombatPrefab("RaiderAgent", BuildRaider);
            var card = CombatPrefab("MaliceCard", BuildMalice);
            if (!input.TryGetComponent<MaliceDirector>(out var director))
                director = Undo.AddComponent<MaliceDirector>(input.gameObject);
            var badge = stage.Find("ThreatBadge");
            Bind(director, ("board", board), ("warningPrefab", card.GetComponent<MaliceCard>()),
                ("raiderPrefab", enemy.GetComponent<RaiderAgent>()));
            Bind(input, ("director", director), ("threatBadge", badge.GetComponent<BoxCollider2D>()),
                ("choices", hud.GetComponentInChildren<DamageChoicePanel>(true)));
            Bind(hud, ("director", director), ("threat", badge.Find("Status").GetComponent<TextMesh>()));
            PrefabUtility.RecordPrefabInstancePropertyModifications(hud);
        }

        private GameObject CombatPrefab(string name, System.Action<GameObject> build)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{name}.prefab");
            return existing ? existing : SavePrefab(name, build);
        }

        private void ConfigureHealth(Component owner, float width, float y)
        {
            if (owner.TryGetComponent<CardHealthView>(out _)) return;
            var health = owner.gameObject.AddComponent<CardHealthView>();
            var visual = owner.transform.Find("Visual");
            var bar = Node("HpBar", visual, 0, y);
            Plate(bar, "Back", art.progressBack, 8, 0, 0, width + .06f, .112f, ink);
            var pivot = Node("FillOrigin", bar, -width / 2, 0);
            Plate(pivot, "Fill", art.progressFill, 9, width / 2, 0, width, .066f, new Color32(247, 72, 63, 255));
            bar.gameObject.SetActive(false);
            Bind(health, ("bar", bar), ("fill", pivot), ("face", visual.Find("Face").GetComponent<SpriteRenderer>()));
            Bind(owner, ("health", health));
        }

        private void ConfigureSurvivorHealth(CampSurvivorAgent agent)
        {
            ConfigureHealth(agent, .87f, -.535f);
            var visual = agent.transform.Find("Visual");
            var badge = visual.Find("ArmedBadge");
            if (!badge)
                badge = Plate(visual, "ArmedBadge", art.armedBadge, 5, .32f, .19f, .32f, .32f,
                    new Color32(164, 64, 23, 255)).transform;
            badge.gameObject.SetActive(false);
            Bind(agent, ("armedBadge", badge.gameObject));
        }

        private void BuildRaider(GameObject root)
        {
            var enemy = root.AddComponent<RaiderAgent>();
            BuildVisual(enemy, 1.05f, 1.25f, CardKind.Raider, 210);
            Trigger(root, 1.05f, 1.25f);
            ConfigureHealth(enemy, .87f, -.535f);
            Bind(enemy, ("sorting", root.GetComponent<SortingGroup>()));
        }

        private void BuildMalice(GameObject root)
        {
            BuildVisual(root.AddComponent<MaliceCard>(), 2.38f, 2.62f, CardKind.Malice, 720);
            Trigger(root, 2.38f, 2.62f);
        }

        private void ConfigureWarning(MaliceCard card, TextMesh label, SpriteRenderer icon, float top)
        {
            var visual = label.transform.parent;
            var countdown = Caption(visual, "Countdown", "尸潮侵袭 · 30s", 0, top, .24f, paper, 5);
            icon.transform.localScale = Vector3.one * (1.08f / icon.sprite.bounds.size.x);
            icon.transform.localPosition = Vector3.up * .32f;
            var strength = Caption(visual, "Strength", "敌军 ×2", 0, -.47f, .29f, paper, 5);
            label.characterSize = .285f * 10 / label.fontSize;
            label.transform.localPosition = Vector3.down * .96f;
            Plate(visual, "Sortie", art.tableMat, 3, 0, -.96f, 2.13f, .48f, new Color32(187, 51, 37, 255));
            var line = Node("TargetLockLine", card.transform).gameObject.AddComponent<LineRenderer>();
            line.sharedMaterial = art.wireMaterial;
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.widthMultiplier = .045f;
            line.sortingOrder = -1;
            Bind(card, ("countdown", countdown), ("strength", strength), ("targetLockLine", line));
        }

        private void ConfigureBurst(GameObject root, Transform visual, SpriteRenderer shadow)
        {
            var burst = root.AddComponent<CardBurst>();
            var shards = new Transform[9];
            for (int i = 0; i < shards.Length; i++)
            {
                var shard = Node("Shard_" + i, root.transform);
                Plate(shard, "Chip", art.progressFill, 10, 0, 0, .13f, .28f,
                    i % 3 == 0 ? gold : new Color32(239, 67, 52, 255));
                shard.gameObject.SetActive(false);
                shards[i] = shard;
            }
            Bind(burst, ("visual", visual.gameObject), ("shadow", shadow.gameObject), ("shards", shards));
            burst.enabled = false;
        }

        private void ConfigureCombatHud(GameObject root, Transform bar)
        {
            var materials = bar.Find("Materials");
            var value = materials ? materials.Find("Value").GetComponent<Text>() :
                Capsule(bar, "Materials", "素材 0", 1254, 150, new Color32(215, 163, 255, 255));
            var rally = bar.Find("Rally");
            if (!rally)
            {
                var button = CombatButton(bar, "Rally", "全员迎敌", 0, 156, new Color32(157, 46, 37, 255));
                var rect = (RectTransform)button.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(1, .5f);
                rect.anchoredPosition = new Vector2(-422, 1);
                rally = rect;
                rally.gameObject.SetActive(false);
            }
            Bind(root.GetComponent<WastelandHudController>(), ("materials", value), ("rally", rally.GetComponent<Button>()));
            if (root.transform.Find("DamageChoicePanel")) return;
            var panel = Rect(root.transform, "DamageChoicePanel", 0, 0, 432, 82);
            Panel(panel, art.tableMat, ink).raycastTarget = true;
            var repair = CombatButton(panel, "Repair", $"修复 ({DamageChoicePanel.Cost}废铁)", -105, 201,
                new Color32(33, 106, 84, 255));
            var dismantle = CombatButton(panel, "Dismantle", "拆解 (+2废铁)", 105, 201,
                new Color32(153, 58, 37, 255));
            Bind(panel.gameObject.AddComponent<DamageChoicePanel>(), ("repair", repair), ("dismantle", dismantle));
            panel.gameObject.SetActive(false);
        }

        private Button CombatButton(Transform parent, string name, string title, float x, float width, Color tint)
        {
            var rect = Rect(parent, name, x, 0, width, 64);
            var face = Panel(rect, art.tableMat, tint);
            face.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            Label(rect, "Caption", title, 0, 0, width - 12, 25, paper);
            return button;
        }
    }
}
