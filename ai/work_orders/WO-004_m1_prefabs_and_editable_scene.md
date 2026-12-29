# WO-004｜M1 正统 Unity 资产流重构：真实 Sprite、6 大预制体与所见即所得场景

> **状态**：已完成（主控 AI 审查 ＋ Funplay Unity MCP 实机 0 Error / 0 Warning 验收通过）
> **所属里程碑**：`M1 白盒原型`（架构升级单，遵循 `[D014]`）
> **前置依赖**：`WO-001` ~ `WO-003` 已完成
> **必读参考文档**：`AGENTS.md`、`ai/DECISIONS.md`（重点 `[D014]`）、`docs/03_technical/01_unity_architecture.md`、`docs/02_systems/01_m1_whitebox_spec.md`

---

## 1. 本次任务目标

彻底消除“只有脚本、编辑态场景为空、运行期黑盒 `new GameObject()` 搭店”的问题，按 `[D014]` 升级为**正统 Unity Prefab ＋ 可编辑 Scene 工作流**：
1. 由 Editor 菜单工具在 `Assets/_Project/Art/Sprites/` 真正落盘 10 张 PNG Sprite 贴图资源，并用 `WhiteboxArtSetSO` 资产集中引用；
2. 在 `Assets/_Project/Prefabs/` 生成 6 个真实可编辑 `.prefab` 预制体（`Player`、`ItemCard`、`CustomerCard`、`Appliances/Shelf`、`Appliances/Microwave`、`Appliances/TapeTable`），全部组件、子节点、碰撞体、阴影、高亮框与引用在 Inspector 中清晰序列化可见；
3. 在 `Assets/_Project/Scenes/Main_Shop.unity` 中直接真实摆放地板、窗景霓虹、5 个 `Shelf` Prefab 实例、1 个 `Microwave` 实例、1 个 `TapeTable` 实例、1 个 `Player` 实例、可拖拽的 `Entrance` 与 `Spot_1~3` 节点，以及显式连线的 `HitstopManager` / `ShopManager` / `WhiteboxOverlayUI`；
4. 删除黑盒启动器 `M1WhiteboxBootstrap.cs`，所有运行期生成（货架出货、顾客进店、撞墙甩落顶层）统一基于真实 `Prefab` 实例化（`Instantiate`）。

---

## 2. 允许修改 / 新建 / 删除的文件范围

仅限 `unity/Assets/_Project/Scripts/` 内操作：
- **新建**：
  - `Core/WhiteboxArtSetSO.cs`：集中引用 10 张落盘 Sprite 资产（白边卡片、高亮框、阴影、柔光、声波环、黄胶带、3 张纸袋头表情、停电暗角）的 ScriptableObject，并支持给 `RuntimeSpriteFactory` 提供默认资产引用。
- **重构升级**：
  - `Core/RuntimeSpriteFactory.cs`：支持绑定 `WhiteboxArtSetSO`（优先返回真实落盘 Sprite 资产，仅当极端兜底时再回退程序化生成）；同时提供纯像素数据生成辅助方法供 Editor 工具导出真实 PNG 文件。
  - `Player/PlayerController.cs`：移除 `Awake()` 自动 `new GameObject()` 拼装视觉；所有引用（`holdAnchor`、`bag`、3 张表情 Sprite 或 `artSet`）改为 `[SerializeField]` 序列化绑定，在 `Player.prefab` 中直接连线。
  - `Items/ItemCard.cs`：改为绑定 `ItemCard.prefab` 既有的序列化子节点引用（`pickup`、`juice`、`shadow`、`glow`、`tower`、`cardSprite`、`tapeSprite`），`Spawn(ItemCard prefab, ItemDataSO data, Vector2 pos, Rect bounds)` 使用 `Instantiate(prefab, ...)`（撞墙甩落顶层同样复用当前 `selfPrefab` 实例化）；保留所有既有叠罗汉、抛掷、声波、焦黑化功能！
  - `Appliances/ShelfStation.cs`：移除运行期搭视觉；序列化绑定 `stock`、`itemCardPrefab`、`bounds`、`juice`、`sample`；实现 `OnValidate()` 在编辑态实时同步货架商品预览颜色，方便开发者在 Scene 窗口直接改货架商品！
  - `Appliances/MicrowaveStation.cs`：移除运行期搭视觉；序列化绑定 `juice`、`visual`、`effects`（8 个预制子节点），保留全部加热/烤焦/干电池短路彩蛋。
  - `Appliances/TapeTableStation.cs`：移除运行期搭视觉；序列化绑定 `juice`、`visual`，保留全部双槽与无限叠罗汉功能。
  - `Customers/CustomerAgent.cs`：移除运行期搭视觉；序列化绑定 `target`、`juice`、`body`、`glow`、`flash`，由 `ShopManager` 实例化 `CustomerCard.prefab` 后调用 `Initialize(CustomerDataSO profile, Vector2 door, Vector2 spot)` 赋值外观与需求。
  - `Core/ShopManager.cs`：移除运行期建窗景/雨丝/霓虹/遮罩；改为在 Inspector 显式序列化绑定 `player`、`customerPrefab`、`profiles`、`entrance`（Transform）、`spots`（Transform[]）、`dimmer`、`vignette`、`rain`（Transform[]）、`neon`（SpriteRenderer[]）；在 `Start()` 自动启动首波怪客；新增 `OnDrawGizmos()` 在 Scene 窗口绘制 12×8 店铺边框、店门与顾客站位标记！
  - `UI/WhiteboxOverlayUI.cs`：改为 `[SerializeField]` 显式绑定 `shop`、`shelves`、`oven`、`table`（在 `Awake()` 自动初始化字体与缓存 `GUIStyle`，无需外部调用 `Setup()`）。
  - `Core/HitstopManager.cs`：新增 `[SerializeField] private WhiteboxArtSetSO artSet;`（在 `OnEnable()` 自动注册给 `RuntimeSpriteFactory`，并用于声波环 Sprite）。
  - `Editor/M1SceneSetupTool.cs`：升级为 **`Tools/UniversalVarietyStore/一键生成 M1 贴图、预制体与可编辑场景`**（同时兼容一键导出 PNG Sprite → 导入设置 → 生成/更新 `WhiteboxArtSet.asset`、5 个 `ItemDataSO`、3 个 `CustomerDataSO` → 用 `PrefabUtility.SaveAsPrefabAsset` 生成/更新 6 个 `.prefab` → 用 `PrefabUtility.InstantiatePrefab` 搭建并保存编辑态完全可见的 `Assets/_Project/Scenes/Main_Shop.unity` 并设为首场景）。
- **删除**：
  - `Core/M1WhiteboxBootstrap.cs`（及其 `.meta` 若存在）——已被真实可编辑场景取代。

---

## 3. 明确禁止事项

- 严禁修改 `docs/`、`ai/`、`AGENTS.md`、`README.md`
- 严禁手工硬写 `.prefab` / `.unity` YAML 文本（必须全部由 `M1SceneSetupTool.cs` 调用 Unity 官方 `AssetDatabase` / `PrefabUtility` / `EditorSceneManager` API 生成！）
- 严禁使用废弃 API（旧 `UnityEngine.Input`、`Rigidbody2D.velocity`、`FindObjectOfType`、`Light2D`、`Sprites-Lit`）
- 严禁丢失 `WO-001` ~ `WO-003` 已实现的任何核心整活玩法（无限叠罗汉、撞墙甩落、高塔冒汗、微波炉干电池短路、尖叫鸡声波/砸脸惊醒、精准空投+5元、博主巨塔双倍奖励、Tab 停电夜、R 重置波次、中文无乱码 HUD）

---

## 4. 验收标准（DoD）

- [ ] 全部 Runtime 脚本与 Editor 脚本在 Unity `6000.3.19f1` 真实程序集下以 `-warn:4 -warnaserror+` 零报错、零警告编译通过
- [ ] `M1SceneSetupTool` 无黑盒运行期创建依赖：执行菜单后自动落盘 `Art/Sprites/*.png`、`Data/Config/WhiteboxArtSet.asset`、`Data/Items/*.asset`、`Data/Customers/*.asset`、`Prefabs/*.prefab`（6 个）以及 `Scenes/Main_Shop.unity`
- [ ] 打开 `Main_Shop.unity` 在编辑态（不点 Play）就能清晰看到整个 12×8 复古霓虹便利店、5 个不同颜色货架、微波炉、打包台、纸袋头店长和 Gizmo 站位标记，且支持直接拖拽调整布局与替换贴图
- [ ] 点击 Play 后所有既有 M1 整活玩法 100% 正常工作，Console 零报错
- [ ] Codex 清理全部临时编译产物并汇报完整变更清单，交由主控 AI 审查
