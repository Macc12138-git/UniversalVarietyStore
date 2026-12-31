# WO-101｜新立项 M1 阶段 1：三区方格舞台、实体卡包弹跳分流与《明日方舟》慢动作落格

> **所属里程碑**：`新立项 M1 核心玩法白盒原型`（关联决策 `[D018]`）
> **前置状态**：`Main_Shop.unity` 为原便利店归档原型，本单新建独立场景与命名空间，**严禁破坏旧场景与通用 Juice 脚本兼容性**。
> **必读参考文档**：`AGENTS.md`、`docs/00_NORTH_STAR.md`、`docs/01_GAME_CONCEPT.md`、`docs/02_systems/01_cards_deploy_and_production.md`、`docs/03_technical/01_unity_architecture.md`

---

## 1. 本次任务目标

在 Unity 6 (`6000.3.19f1`) 中落地新立项 M1 的**第 1 个可实机试玩切片**：
1. 搭建无手牌三区舞台新场景 `Assets/_Project/Scenes/Main_Wasteland.unity`（左侧边缘空投桌面 ＋ 中央 `6×4` 可部署方格基地 ＋ 右侧威胁预警占位区 ＋ 顶部极简状态栏），保留旧 `CardJuiceAnimator` / `ProceduralSfx` 高 Juice 体验；
2. 实现**《堆叠大陆》式实体补给卡包**：摆在左侧空投桌面的实卡，点击撕开后以抛物线高度 `HeightZ` 喷出实体卡片并带轻微桌面推挤；严格执行双轨分流——**零散原料卡（废铁）弹跳后自动抛物线飞入中央核心仓库入账**，**可部署卡（废铁矿脉、熔炉蓝图、军械台蓝图、幸存者）留在空投区等待部署**；
3. 实现**《明日方舟》式慢动作一步落格部署（无方向箭头）**：抓起可部署卡进入 `0.25x` 战术慢放、全屏微暗聚焦与方格绿/红高亮，悬停预览后松手弹性砸落方格转为场景实体；松在无效区则弹回左侧桌面；
4. 实现集中式 `WastelandTimeController`（统一仲裁 `Paused(Space)` > `Hitstop` > `DeploySlowMo` > `Normal`），并给既有 `CardJuiceAnimator.cs` 增补可选 `UseUnscaledTime` 属性，保证慢动作抓卡极度跟手不卡顿。

---

## 2. 允许修改 / 新建的文件范围

仅限 `unity/Assets/_Project/` 内操作：
- **允许微调既有通用脚本（必须 100% 向后兼容旧场景）**：
  - `unity/Assets/_Project/Scripts/Juice/CardJuiceAnimator.cs`：新增 `public bool UseUnscaledTime { get; set; }`（默认 `false`），为 `true` 时 `LateUpdate` 使用 `Time.unscaledDeltaTime`。
- **新建新立项脚本（统一放入 `unity/Assets/_Project/Scripts/Wasteland/`，命名空间 `UniversalVarietyStore.Wasteland`）**：
  - `WastelandTimeController.cs`：时间缩放仲裁器（Space 空格暂停、`RequestSlowMo(bool)`、短顿帧 `TriggerHitstop(float)`、相机微震与飘字/暗角遮罩控制）。
  - `WastelandResourceBank.cs`：仓库数值管理（废土币、废铁、钢板、魔物素材等，初始给 30 废土币，提供飘字提示与事件通知）。
  - `WastelandGridBoard.cs`：管理 `6×4` 网格坐标映射、格位占用查询、中心避难所核心占位、拖拽期间全网格绿/红高亮及悬停预览虚影。
  - `TabletopCardPack.cs`：左侧空投区的实体补给包卡片（支持点击连续撕开 3 次或一次喷出 3~4 张卡片，带挤压/晃动/音效与物理弹跳抛出）。
  - `TabletopEntityCard.cs`：左侧空投区的可部署/物料实体卡（支持 `HeightZ` 抛物线弹跳、桌面防重叠推挤；零散原料自动飞入中央仓库加数销毁；可部署卡响应鼠标拖拽触发慢动作落格）。
  - `GridEntity.cs`（先做本单所需基类或简洁组件）：落入 `6×4` 方格后的场景实体表现（显示实体名称、底色、占位状态，支持矿脉/熔炉/军械台/幸存者/核心仓库 5 种形态区分，为 `WO-102` 端口连线与 `WO-103` 战斗追击预留清晰字段）。
  - `TabletopDragController.cs`：使用 Unity 新 Input System（`Mouse.current`、`Keyboard.current`）统筹左键抓卡、慢动作方格部署、空格暂停与空投卡包点击（与 uGUI 按钮自动避让，不透穿 UI）。
  - `WastelandHudController.cs`：顶部状态栏与快捷测试按钮（显示废土币/废铁/已部署数/当前时间状态、`[购买补给包 -10币]` 按钮与中文引导提示，确保中文正常显示不乱码）。
  - `Editor/WastelandSceneSetupTool.cs`：提供菜单 **`Tools/UniversalVarietyStore/一键生成废土白盒 M1 场景 (Main_Wasteland)`**，全自动创建所需白盒 Sprite（或复用 `WhiteboxArtSetSO`）、Prefab（`Assets/_Project/Prefabs/Wasteland/`）以及编辑态所见即所得的 `Assets/_Project/Scenes/Main_Wasteland.unity`（并加入 Build Settings，但不破坏 `Main_Shop.unity`）。

---

## 3. 明确禁止事项

- 严禁修改 `docs/`、`ai/`、`AGENTS.md`、`README.md`
- 严禁删除或破坏 `Scripts/Core/`、`Scripts/Appliances/`、`Scripts/Customers/`、`Scripts/Player/`、`Main_Shop.unity` 等既有文件（本单仅扩展 `CardJuiceAnimator` 一个非破坏属性）
- 严禁出现底部手牌栏 UI、严禁出现划朝向箭头（部署必须松手一步落地）
- 严禁提前实现 `WO-102` 的端口连线吐料或 `WO-103` 的恶意卡牌爆怪（保持本单精简聚焦）
- 严禁使用废弃 API（如旧 `UnityEngine.Input`、`FindObjectOfType`、`Rigidbody2D.velocity`）
- 严禁手工硬写 `.unity` / `.prefab` YAML 文本，必须全部由 `WastelandSceneSetupTool.cs` 调用 Unity Editor API 生成

---

## 4. 验收标准（DoD）

- [ ] Unity 6 (`6000.3.19f1`) 零编译错误、零警告编译通过
- [ ] 执行 `Tools/UniversalVarietyStore/一键生成废土白盒 M1 场景 (Main_Wasteland)` 后，自动生成 `Prefabs/Wasteland/*.prefab` 与编辑态可见的 `Main_Wasteland.unity`（场景内直接可见中央 `6×4` 网格、中心核心仓库、左侧初始补给卡包与右侧预警占位框）
- [ ] 进入 Play Mode 实机操作验证：
  1. 点击左侧补给卡包，卡片带抛物线弹跳爆出，零散废铁自动飞入中央仓库涨数字，可部署卡留在左区桌面并互相轻推不叠死；
  2. 点击顶部`[购买补给包 -10币]`可在左区空投生成新卡包；
  3. 鼠标按住左区任意可部署卡（矿脉/熔炉/军械台/幸存者）时，时间自动减速至 `0.25x`、全屏微暗、方格高亮绿/红框、手中卡片保持跟手弹性摇摆；
  4. 拖到绿色空格松手，卡片弹性砸入方格变成实体；拖到已占用红格或场外松手，卡片优雅弹回左侧桌面且慢动作恢复；
  5. 按 `Space` 可正常暂停/恢复时间，Console 全程 **0 Error / 0 Warning**
- [ ] 输出清晰的变更文件清单与自查说明供主控 AI 审查与实机试玩验收
