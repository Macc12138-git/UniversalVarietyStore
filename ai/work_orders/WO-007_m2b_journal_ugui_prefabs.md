# WO-007｜M2-B 正式手账风 uGUI 预制体：顶栏 HUD、关店手账、3 选 1 贴纸与 3 晚总结

> **状态**：已完成（主控 AI 审查 ＋ Funplay Unity MCP 实机 0 Error / 0 Warning 验收通过）
> **所属里程碑**：`M2-B 公开试玩 Demo 循环与构筑骨架`（第 2 / 2 单）
> **前置依赖**：`WO-006` 验收通过
> **必读参考文档**：`AGENTS.md`、`.agents/skills/funplay-unity-ui-composition/SKILL.md`、`ai/work_orders/WO-006_m2b_day_loop_blindbox_stickers.md`、`docs/02_systems/03_progression_stickers_endings.md`

---

## 1. 本次任务目标

遵循 `funplay-unity-ui-composition` 规范与 `[D014]` 正统资产流，将 `WO-006` 的顶栏状态与三大模态阶段全面升级为**复古手账贴纸风的真实可编辑 uGUI Prefab**：
1. 落盘 `Assets/_Project/Prefabs/UI/M2ShopHUD.prefab`（标准 `Canvas` + `CanvasScaler(1920×1080, match=0.5)` + `GraphicRaycaster`），全部面板、按钮、卡牌槽、便利贴槽与文本均在 Editor 中构建为规范的 RectTransform 层级并序列化连线，运行时零 `new GameObject()` 拼 UI。
2. 在 `Main_Shop.unity` 中摆放 `EventSystem`（使用新版 `InputSystemUIInputModule`）与 `M2ShopHUD` Prefab 实例，接管顶栏和全部模态弹窗（自动设置 `WhiteboxOverlayUI.SuppressModalAndTopHud = true`，使 `WhiteboxOverlayUI` 专注服务世界空间气泡/进度条/标签）。
3. 完整呈现 4 大复古手账界面（全部使用跨平台系统动态中文字体零乱码，复用 `WhiteboxArtSetSO` 的卡片/黄胶带 Sprite 呈现手账贴纸感）：
   - **顶部复古状态栏 ＋ 已贴店规贴纸徽章条**：实时显示晚数/阶段、零钱、奇谭印章、接待进度、霓虹/停电夜状态、操作提示，以及当前已收集的店规贴纸彩色小条；
   - **关店手账结算弹窗（`ClosingModal`）**：米黄手账页＋斜贴黄胶带装饰、本晚/累计双货币与接待统计、4 条顾客手账便利贴评价槽（显示真实顾客吐槽）、底部「抽取新规贴纸 → / 查看 3 晚总结 →」按钮；
   - **3 选 1 经营贴纸弹窗（`StickerPickModal`）**：3 张并排复古贴纸大卡（斜贴黄胶带、流派色条、名称、中文规则说明、搞笑风味吐槽语、点击直接贴上进入下一晚）；
   - **3 晚 Demo 通关总结弹窗（`DemoCompleteModal`）**：累计营业额/印章/已贴贴纸回顾，提供「继续无尽营业 →」与「重新开始 3 晚」按钮。

---

## 2. 允许修改 / 新建的文件范围

仅限 `unity/Assets/_Project/Scripts/` 内操作：
- **新建**：
  - `UI/M2ShopHudController.cs`：挂载在 `M2ShopHUD.prefab` 根节点，订阅 `ShopManager.OnPhaseChanged` 与 `OnStatsChanged`，绑定全部 uGUI `Text`、`Image`、`Button`、`CanvasGroup`/`GameObject` 引用，在 `Awake()` 统一赋予跨平台中文 OS 字体并注册按钮点击监听，在 `OnDestroy()` 对称解绑所有事件与销毁动态字体。
- **升级**：
  - `Editor/M1SceneSetupTool.cs`：新增生成 `Assets/_Project/Prefabs/UI/M2ShopHUD.prefab`（确保 `Assets/_Project/Prefabs/UI` 目录创建、完整 RectTransform 锚点与排版、装饰性 Image 关闭 `raycastTarget`、按钮 TargetGraphic 与点击区域清晰无重叠），并在 `Main_Shop.unity` 中放置 `EventSystem`（`InputSystemUIInputModule`）与 `M2ShopHUD` Prefab 实例并序列化绑定 `shop` 与 `whiteboxOverlay`！

---

## 3. 明确禁止事项

- 严禁修改 `docs/`、`ai/`、`AGENTS.md`、`README.md`
- 严禁使用旧版 `StandaloneInputModule`（必须用 `UnityEngine.InputSystem.UI.InputSystemUIInputModule`）
- 严禁对未设置 `Sprite.border` 的 Sprite 使用 `Image.Type.Sliced`（统一使用 `Image.Type.Simple` 搭配恰当比例或纯色矩形底板，杜绝 `This Image doesn't have a border` 警告）
- 严禁在运行时动态 `new GameObject()` 拼装 UI 面板
- 严禁使用废弃 API，严禁在 `unity/Assets/` 残留临时 `.dll`

---

## 4. 验收标准（DoD）

- [ ] Unity `6000.3.19f1` Roslyn `-warn:4 -warnaserror+` 全量脚本（含 `UnityEngine.UI`、`Unity.InputSystem`）0 Error / 0 Warning
- [ ] 通过 Funplay Unity MCP 刷新编译 0 Error，调用 `M1SceneSetupTool.BuildSilent()` 成功落盘 `Prefabs/UI/M2ShopHUD.prefab` 与更新后的 `Main_Shop.unity`
- [ ] Play Mode 实机验收并截屏检查：
  1. 开店前界面（新 uGUI 顶栏清晰无重叠、无双顶栏冲突）；
  2. 关店手账结算弹窗（米黄手账页、胶带装饰、文字清晰无溢出、按钮可点）；
  3. 3 选 1 经营贴纸弹窗（3 张大卡排版美观不裁切、文字清晰）；
  4. 控制台全程 **0 Error / 0 Warning**
