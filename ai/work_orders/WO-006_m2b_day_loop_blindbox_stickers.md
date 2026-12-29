# WO-006｜M2-B 核心循环骨架：3 晚营业阶段、门口翻牌、每日盲盒与 10 张真实生效经营贴纸

> **状态**：已完成（主控 AI 审查 ＋ Funplay Unity MCP 实机 0 Error / 0 Warning 验收通过）
> **所属里程碑**：`M2-B 公开试玩 Demo 循环与构筑骨架`（第 1 / 2 单）
> **前置依赖**：M1 封版基线 `4db2741`
> **必读参考文档**：`AGENTS.md`、`docs/02_systems/01_core_loop_and_comedy.md`、`docs/02_systems/03_progression_stickers_endings.md`、`ai/DECISIONS.md`（重点 `[D011]~[D015]`）

---

## 1. 本次任务目标

在完全保留 M1 既有手感（`WASD`、`F` 全局交互、胶带台长按 `F`、左键投掷、右键轻放）与正统 Prefab/Scene 资产流的前提下，打通 M2 的**完整 3 晚经营循环与肉鸽贴纸构筑内核**：
1. **每晚三段式状态机（`ShopPhase`）**：
   - `PreOpen`（开店前，无倒计时）：门口刷出当日神秘复古盲盒（默认 1 个，有贴纸可刷 2 个）；玩家可自由拆盲盒、提前加工/预备商品；走到门口对准 `OpenSign` 按 `F` 翻牌「营业中」即开始今晚营业！
   - `Open`（营业中，固定波次）：第 1 晚 4 位怪客、第 2 晚 5 位怪客、第 3 晚 6 位怪客（3 晚通关后若继续无尽则默认 6~8 位）；营业中途可随时回去对 `OpenSign` 按 `F` 提前打烊；全部怪客接待完并离店（或提前打烊）后自动进入 `ClosingSummary`。
   - `ClosingSummary`（打烊手账结算）→ `StickerPick`（3 选 1 经营贴纸）→ `DemoComplete`（第 3 晚结算完展示 3 晚通关总结，可选择「进入无尽模式」或「重新开始 3 晚」）：**模态阶段（非 `PreOpen`/`Open`）期间自动锁定 `PlayerController` 移动、投掷与 `F` 交互！**
2. **双货币与手账记录**：
   - 保留零钱 `Money`（同时记录本晚收入 `NightMoney`、本晚接待 `NightServed`、本晚完美成交 `NightPerfectCount`）；
   - 新增奇谭印章 `WeirdStamps`（完美成交得 `+1` 印章、触发特殊彩蛋如干电池短路成交/精准空投成交/巨塔成交再额外 `+1` 印章）；
   - 记录今晚顾客留下的搞笑手账评语列表 `NightReviews`（包含顾客名、评语、收益与是否完美）。
3. **2 个全新真实可编辑 Prefab（摆进 `Main_Shop.unity`）**：
   - `Prefabs/Appliances/OpenSign.prefab`（挂 `OpenSignStation.cs`，实现 `IInteractable`）：放在店门旁，编辑态清晰可见；`PreOpen` 显示暗红「打烊」牌并提示 `[F] 翻牌开店营业`，`Open` 显示亮绿「营业中」牌并提示 `[F] 提前打烊结算`。
   - `Prefabs/Appliances/MysteryBox.prefab`（挂 `MysteryBoxStation.cs`，实现 `IInteractable`）：`PreOpen` 在门口盲盒区由 `ShopManager` 实例化；靠近按 `F` 伴随挤压＋顿帧＋音效「嘭！」地拆开，弹出 1 件随机“当日限定奇物”（如：已预热的滚烫奇物、随机双标签奇物、或直接送出 2 层神秘胶带塔！），飘字播报盲盒彩蛋，拆完自动销毁。
4. **10 张真实生效的经营贴纸（`StickerDataSO`，落盘至 `Assets/_Project/Data/Stickers/`）**：
   - 覆盖 5 大流派＋跨流派王牌（每张都有真实游戏规则效果，全部通过 `ShopManager.GetModifiers()` 聚合生效，零硬编码 if-else 地狱）：
     1. `tape_premium`【胶带邪教】《胶带溢价定律》：胶带塔每多 1 层额外 `+6元` 售价，且高塔撞墙不再散架；
     2. `tape_lover`【胶带邪教】《社畜也爱斜塔》：普通顾客收到 ≥4 层巨型胶带塔不再嫌弃，收益提升 `1.5x`；
     3. `black_blindbox`【黑心临期】《盲盒批发商》：每晚开店前门口额外多刷 1 个神秘盲盒；
     4. `black_burnt_tip`【黑心临期】《焦糊风味大师》：卖出含 `【糊了】` 标签的商品额外 `+12元` 黑心小费；
     5. `warm_hot_bonus`【深夜暖胃】《热乎加倍》：卖出含 `【热】` 标签的商品收益 `+40%`；
     6. `warm_speed_stamp`【深夜暖胃】《暖心脚步轻》：店长移速 `+18%`，且每次完美成交额外 `+1` 奇谭印章；
     7. `weird_magnet`【奇谭磁铁】《灵异高客单》：幽灵与探店博主出现权重提升，且奇谭客基础收益 `+50%`；
     8. `appliance_turbo_oven`【复古家电】《涡轮微波炉》：微波炉加热速度翻倍（1.5 秒叮，4 秒烤糊）；
     9. `appliance_fast_tape`【复古家电】《工业宽胶带》：胶带台长按 `F` 打包耗时减半（0.32 秒秒捆）；
     10. `combo_giant_hot`【跨流派王牌】《巨无霸深夜套餐》：含 `【热】` 且 ≥3 层的胶带塔，完美成交直接翻倍 `2x` 收益！
   - 提供公开 API 供 `WO-007` 的 uGUI 弹窗无缝对接：`ShopManager.BeginStickerPick()`、`ShopManager.CurrentStickerChoices`、`ShopManager.SelectSticker(StickerDataSO)`、`ShopManager.StartNextNight()`、`ShopManager.EnterEndlessMode()`、`ShopManager.RestartDemo()`，以及状态变更事件 `OnPhaseChanged` / `OnStatsChanged`。
   - **重要**：在 `WO-007` 正式 uGUI 弹窗落地前，保持 `WhiteboxOverlayUI` 能临时用简洁按钮/快捷键（如结算时按 `Enter/Space` 或数字键 `1/2/3` 选贴纸）完成全循环试玩，确保本单独立可玩可测！

---

## 2. 允许修改 / 新建的文件范围

仅限 `unity/Assets/_Project/Scripts/` 内操作（资产/Prefab/场景通过 `M1SceneSetupTool` 官方 Unity API 生成，绝不手写 YAML）：
- **新建**：
  - `Core/StickerDataSO.cs`（含 `StickerArchetype` 枚举、`StickerModifiers` 聚合结构体、10 张预设贴纸工厂 `CreateDemoStickers()`）
  - `Appliances/OpenSignStation.cs`（门口营业/打烊双面翻牌设施）
  - `Appliances/MysteryBoxStation.cs`（每日门口复古盲盒，按 `F` 拆出随机奇物卡片）
- **升级**：
  - `Core/ShopManager.cs`（完整三段式夜晚循环、第 1~3 晚波次与无尽模式、双货币、顾客手账评价记录、10 张贴纸抽取与 `StickerModifiers` 聚合、盲盒生成、翻牌开店/提前打烊、全部供 uGUI 绑定的公开只读状态与事件）
  - `Player/PlayerController.cs`（当 `ShopManager` 处于模态阶段时自动锁定操控；接入 `Modifiers.PlayerSpeedMultiplier` 移速加成）
  - `Items/ItemCard.cs`（新增 `SpawnMysteryReward(...)` 支持生成预热/双标签/2层神秘胶带塔盲盒奖品；接入 `Modifiers.PreventTowerDrop` 防撞墙散架）
  - `Appliances/MicrowaveStation.cs`（接入 `Modifiers.MicrowaveSpeedMultiplier` 加热提速）
  - `Appliances/TapeTableStation.cs`（接入 `Modifiers.TapeWrapSpeedMultiplier` 打包提速）
  - `Customers/CustomerAgent.cs`（接入贴纸收益加成、巨塔翻倍/不嫌弃、焦糊小费、奇谭印章奖励，并将每次成交评价写入 `ShopManager.RecordReview(...)`）
  - `UI/WhiteboxOverlayUI.cs`（顶部状态栏显示当前晚数/阶段/零钱/奇谭印章/已贴贴纸数；模态阶段隐藏世界提示；临时支持键盘快捷确认结算与 `1/2/3` 选贴纸以便本单独立闭环验证）
  - `Editor/M1SceneSetupTool.cs`（同步升级：生成 10 张 `StickerDataSO` 资产至 `Data/Stickers/`、生成 `Prefabs/Appliances/OpenSign.prefab` 与 `Prefabs/Appliances/MysteryBox.prefab`、在 `Main_Shop.unity` 门口摆放 `OpenSign` 实例与 `Navigation/BlindBoxSpots` 并在 `ShopManager` 中序列化连线全部新资产与引用！保留 `BuildSilent()` 无弹窗入口。）

---

## 3. 明确禁止事项

- 严禁修改 `docs/`、`ai/`、`AGENTS.md`、`README.md`
- 严禁在本单构建复杂 uGUI Canvas（正式手账 uGUI Prefab 留给下一单 `WO-007` 专注做好！）
- 严禁手工修改 `.unity` / `.prefab` / `.asset` YAML 文本
- 严禁使用废弃 API（旧 `UnityEngine.Input`、`Rigidbody2D.velocity`、`FindObjectOfType`）
- 严禁在 `unity/Assets/` 残留临时 `.dll`

---

## 4. 验收标准（DoD）

- [ ] Unity `6000.3.19f1` Roslyn `-warn:4 -warnaserror+` 全量脚本 0 Error / 0 Warning
- [ ] 通过 Funplay Unity MCP 刷新编译 0 Error，调用 `M1SceneSetupTool.BuildSilent()` 落盘 10 张贴纸 `.asset`、2 个新 Prefab 与更新后的 `Main_Shop.unity`
- [ ] Play Mode 实机启动进入 `第 1 晚 · 开店前`，门口刷出 `MysteryBox`、门旁可见 `OpenSign`，Console **0 Error / 0 Warning**
- [ ] 完整三段式状态机与 10 张贴纸修饰器逻辑经审查无死锁、无空引用
