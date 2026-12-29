# WO-005｜M1 实机手感迭代：全局 F 键交互（胶带台长按 F）与左键投掷

> **状态**：已完成（主控 AI 审查 ＋ Unity MCP 实机 0 Error / 0 Warning 重编译通过）
> **所属里程碑**：`M1 白盒原型`（实机试玩反馈调优，遵循 `[D015]`）
> **前置依赖**：`WO-004` 验收通过
> **必读参考文档**：`AGENTS.md`、`ai/DECISIONS.md`（重点 `[D015]`）、`docs/02_systems/01_m1_whitebox_spec.md`

---

## 1. 本次任务目标

落实开发者实机试玩后的核心操控统一方案：
1. **全局统一 `F` 键交互 / 工作**：
   - **货架（物品箱）**：空手靠近点按 `F` 拿取商品；持物靠近点按 `F` 回收商品（不做触碰自动吸货，避免走过误拿）；
   - **地上商品卡片**：空手靠近点按 `F` 拾取；
   - **老式微波炉**：靠近微波炉时，持物点按 `F` 放入加热，空手点按 `F` 取出商品（同时保留左键隔空投篮入炉）；
   - **黄胶带打包台**：靠近胶带台时，持物点按 `F` 放入卡槽，仅 1 槽且空手点按 `F` 取回商品；当 2 槽放满后，靠近**长按 `F` 键**（约 `0.65s`）持续工作缠胶带（显示缠胶带进度条＋台面抖动＋胶带音效），长按满后完成无限叠罗汉合成（空手则自动抓起成品，持物则留在台面；中途松开或走离则安全取消进度，不卡状态）；
   - **顾客**：持物靠近顾客点按 `F` 递货成交（同时保留左键直接投掷空投成交/砸醒）。
2. **鼠标左键投掷 ＋ 鼠标右键轻放**：
   - **鼠标左键**改为朝鼠标方向**投掷手中商品**（空手时靠近/瞄准尖叫鸡仍可左键捏响）；**鼠标右键**改为平稳放下手中商品到附近空地（或空手捏响）。
3. **UI 与提示文案同步**：
   - 更新顶部控制提示栏、全部 `[F]` / `[长按F]` / `[左键]` 交互提示文案，并在胶带台长按 `F` 打包期间于胶带台头顶绘制清晰的缠胶带进度条。

---

## 2. 允许修改的文件范围

仅限 `unity/Assets/_Project/Scripts/` 下相关脚本（严禁改动 Prefab/Scene 资产结构，不破坏既有序列化引用）：
- `Appliances/IInteractable.cs`（可按需扩展轻量长按交互接口或保持接口干净，如增加 `IHoldInteractable`：`bool CanHoldInteract(IHoldableCard heldItem)`、`float HoldProgress01`、`void TickHoldInteract(PlayerController player, float deltaTime)`、`void CancelHoldInteract()`）
- `Player/PlayerController.cs`（实现触碰自动拾取 + 冷却防粘手、左键投掷、右键轻放、`F` 键点按与长按工作逻辑、就近高亮 `F` 目标）
- `Items/ItemCard.cs`（支持被玩家触碰自动拾取并加短暂拾取冷却 `pickupCooldown` 防扔出/放下瞬吸；更新提示文案）
- `Appliances/ShelfStation.cs`（支持空手触碰自动生成并交给玩家，并设置短暂货架触碰冷却防粘手；持物点按 `F` 回收；更新提示文案）
- `Appliances/MicrowaveStation.cs`（更新提示文案为 `[F] 放入微波炉` / `[F] 取出...`，保持点按 `F` 放入/取出与投篮接球）
- `Appliances/TapeTableStation.cs`（实现长按 `F` 键约 `0.65s` 打包合成逻辑、进度属性 `WrapProgress01` / `IsWrapping`、台面抖动与音效、松手/远离安全重置；更新提示文案为 `[长按F] 缠胶带打包`）
- `Customers/CustomerAgent.cs`（更新提示文案为 `[F] 递给...`，保持点按 `F` 递货与左键投掷空投成交/砸醒）
- `UI/WhiteboxOverlayUI.cs`（更新顶部操作说明栏；胶带台 `IsWrapping` 时在台面头顶绘制缠胶带进度条；把交互提示稳妥显示在当前高亮目标附近或鼠标旁）

---

## 3. 明确禁止事项

- 严禁修改 `docs/`、`ai/`、`AGENTS.md`、`README.md`
- 严禁破坏 `Main_Shop.unity` 与 6 个 `.prefab` 的既有序列化字段名（确保零断链、无需重建场景即可直接 Play 生效！）
- 严禁使用废弃 API（旧 `UnityEngine.Input`、`Rigidbody2D.velocity`、`FindObjectOfType`）
- 严禁在 `unity/Assets/` 下残留任何临时 `.dll`

---

## 4. 验收标准（DoD）

- [ ] Unity `6000.3.19f1` Roslyn `-warn:4 -warnaserror+` 全量 18 脚本 0 Error / 0 Warning
- [ ] Funplay Unity MCP 刷新重编译 0 Error，Play Mode 实机运行 0 Error / 0 Warning
- [ ] 保持既有序列化字段完全兼容，无需重建 Prefab/Scene 即可直接生效
- [ ] 新操作闭环手感自然无粘手死循环：空手触碰货架/商品直接拿到手 → 左键朝鼠标投掷 → 靠近微波炉点按 `F` 放入/取出 → 靠近胶带台点按 `F` 放两件后长按 `F` 读条合成
