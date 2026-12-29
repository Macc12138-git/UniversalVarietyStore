# WO-003｜3 位测试怪客、中文白盒吐槽 HUD 与一键搭建 M1 场景工具

> **状态**：已完成（主控 AI 审查通过）
> **所属里程碑**：`M1 白盒原型`（第 3 / 3 单 —— 完成后即可在 Unity 里直接开玩 M1！）
> **前置依赖**：`WO-002` 验收通过
> **必读参考文档**：`AGENTS.md`、`docs/02_systems/01_m1_whitebox_spec.md`、`docs/02_systems/02_items_appliances_customers.md`、`docs/03_technical/01_unity_architecture.md`

---

## 1. 本次任务目标

闭环整个 M1 白盒可玩原型：实现 3 位标志性测试怪客（含搞笑捣乱与神吐槽反馈）、店铺波次与停电预览管理、跨 Mac/Windows 零乱码中文白盒 HUD/头顶气泡，以及 **Unity Editor 一键建场景与数据资产菜单工具**，做到点一下菜单＋点 Play 即可立刻爽玩 M1。

## 2. 允许修改 / 新建的文件范围

- 新建脚本（位于 `unity/Assets/_Project/Scripts/`）：
  - `Customers/CustomerDataSO.cs`：ScriptableObject 顾客配置（外观色/透明度、移速、收益倍率、是否打瞌睡、是否发光、是否闪光灯、是否专挑糊了/胶带塔、需求池、完美/部分/错货/惊醒吐槽台词库）
  - `Customers/CustomerAgent.cs`：5 状态轻状态机（`Entering/Waiting/Sleeping/Reacting/Leaving`），实现 `IInteractable`：
    - 黑眼圈程序员：每等 6 秒原地睡着 `Zzz`，可被尖叫鸡声波或右键拿商品砸脸惊醒
    - 怕黑加班幽灵：半透明＋青白柔光，要`[亮]+[热]`，付双倍钱
    - 深夜探店博主：周期相机闪光，专要`[糊了]`或胶带拼装(≥2标签)，层数越高夸奖越炸裂
    - 普通客面对 ≥4 层巨型胶带塔触发特殊惊恐吐槽（不扣钱不 Game Over）
    - 支持右键精准空投成交（完美匹配时直接空中接住并加整活小费！）
  - `Core/ShopManager.cs`：管理 12×8 单屏复古杂货铺舞台边界、营业额与接待数、固定波次测试刷新（按 `R` 可重置一波怪客）、`Tab` 键一键切换“暴雨停电夜”暗角遮罩预览、窗外微雨与红绿复古霓虹氛围
  - `UI/WhiteboxOverlayUI.cs`：使用 `Font.CreateDynamicFontFromOSFont`（自动适配 Mac `PingFang SC` 与 Win `Microsoft YaHei`，彻底杜绝中文方块乱码），绘制顶部极简 HUD、世界投影商品标签/微波炉进度条/顾客需求与吐槽气泡/鼠标悬停交互提示/飘字
  - `Core/M1WhiteboxBootstrap.cs`：挂载在 `Main_Shop.unity` 中的场景启动器（优先读取 Inspector 绑定的 SO 资产，缺省时自动生成运行时配置兜底），搭建单屏复古杂货铺地板、顶部落地玻璃橱窗、5 货架、微波炉、胶带台与纸袋头主角
  - `Editor/M1SceneSetupTool.cs`：Unity Editor 菜单 **`Tools/UniversalVarietyStore/一键搭建 M1 白盒场景与数据`**，自动生成 5 个 `ItemDataSO` 与 3 个 `CustomerDataSO` 资源至 `Assets/_Project/Data/`，创建并保存 `Assets/_Project/Scenes/Main_Shop.unity`（正交主相机＋`M1WhiteboxBootstrap` 完整连线）
- 允许小幅补充衔接：`Items/ItemCard.cs`（补充飞行砸中 `CustomerAgent` 与声波唤醒回调对接）

## 3. 明确禁止事项

- 严禁修改 `docs/`、`ai/`、`AGENTS.md`
- 严禁依赖未导入的中文字体 TMP Asset（白盒文字必须确保开箱即用清晰显示中文）
- 严禁加入 M2 范围的复杂存档、30天日历 UI 或扩店商店界面（保持 M1 干净聚焦核心整活验证）

## 4. 验收标准（DoD）

- [ ] Unity `6000.3.19f1` 零编译错误、零警告
- [ ] 在 Unity 顶部点击 `Tools/UniversalVarietyStore/一键搭建 M1 白盒场景与数据` 能无报错生成全部 SO 资产与 `Main_Shop.unity`
- [ ] 点击 Play 后 2 秒内即可自由跑动、抓放、抛掷、微波炉加热/烤糊/炸电池、胶带无限叠罗汉、尖叫鸡震醒程序员、按 `Tab` 预览复古霓虹停电夜
- [ ] 所有中文名称、属性标签、吐槽气泡在 macOS / Windows 上清晰显示无方块乱码
- [ ] Codex 输出变更清单，交由主控 AI 审查 `git diff` 并更新 `ai/STATUS.md`
