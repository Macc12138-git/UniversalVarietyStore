# 01｜Unity 6 (URP 正交 2D/2.5D) 技术架构与重构说明

> 原则：**个人独立开发极简实用主义**。
> 本仓库此前已验证 `Unity 6000.3.19f1`（Universal 3D URP ＋ 正交相机 ＋ `Physics2D.gravity = (0,0)` ＋ 新 Input System ＋ Funplay Unity MCP 端口 `25586`）运行稳定，且已沉淀出高 Juice 动态表现基础组件。

---

## 一、底层环境继承（无需推倒重搭）

- **引擎与管线**：继续使用 `Unity 6 (6000.3.19f1)` Universal 3D (URP) ＋ 正交相机做 2D/2.5D 卡片风；
- **现有可复用底层能力（来自原 M1/M2-B 原型）**：
  - `CardJuiceAnimator` / `ThrowPhysics25D` / `HitstopManager`（抛物线高度 `HeightZ`、落地回弹、椭圆阴影、弹性挤压拉伸、短顿帧）；
  - Unity Editor 自动化一键建场景/Prefab/Data 工具规范（`AssetDatabase` + `PrefabUtility`，编辑态所见即所得）；
  - Funplay Unity MCP 实机编译、截图与 Play Mode 验收闭环。

> **遗留代码状态说明**：当前 `unity/Assets/_Project/` 内保留的是原“便利店快餐接单”白盒原型脚本与场景（`Main_Shop.unity` 等）。在启动新立项 M1 白盒开发时，将按新架构单（待拆分）迁移/归档旧便利店业务逻辑，保留并重构通用卡片物理与 Juice 模块。

---

## 二、新立项核心代码模块规划（M1 白盒基准）

```text
unity/Assets/_Project/Scripts/
├── Core/           # 全局游戏时钟、慢动作时间缩放控制器、仓库资源数值管理、周期结算
├── Cards/          # 边缘桌实体卡片（CardPack、DeployableCard、ResourceFlyer、物理推挤弹跳）
├── Grid/           # 场景方格网格系统（高亮可用格、部署落格校验、扩格解锁、搬家移动）
├── Production/     # 场景实体建筑（矿脉、加工机、奇物釜）、有限长度端口连线器、抛物线传料、修/拆状态
├── Combat/         # 恶意卡牌倒计时、集结出征槽、实体入侵怪 AI、连线追击部队 AI、三克制与换位
├── Tech/           # 科技树节点数据 SO、解锁效果（扩距/扩格/加速/自动化）
├── Juice/          # 复用并增强 CardJuiceAnimator、ThrowPhysics25D、HitstopManager
└── UI/             # 极简顶栏状态、恶意卡预警与修拆弹窗（严禁出现底部手牌 UI）
```

---

## 三、M1 新白盒关键技术接口（先验证再扩充）

1. **拖拽状态机（防互动打架）**
   - 统一由全局 `TabletopDragController` 仲裁鼠标拖拽状态：
     - 抓起边缘实体卡 → 进入《明日方舟》慢动作（`Time.timeScale = 0.25f` 等可配）并点亮方格；
     - 按住已部署建筑主体 → 搬家换格；
     - 从建筑**输出端口圆点**拖出 → 绘制有限半径圈与实时贝塞尔/虚线，松手绑定连线；
     - 抓起部队或从部队拖线 → 进入慢动作，落点指派或锁定入侵怪物追击。
2. **有限长度连线传输（`WireLink`）**
   - 只记录 `SourceBuilding` 与 `TargetBuilding` 引用及距离上限校验；成品产出时生成轻量飞料视觉体沿抛物线轨迹飞入目标入口，逻辑上无阻塞死锁。
3. **恶意卡与实体怪无缝切换**
   - 恶意卡在倒计时内仅作为威胁 UI/桌面卡存在；超时瞬间在边缘指定格生成带 `Agent` 移动的实体敌人卡片，锁定最近或指定目标建筑坐标；被部队拦截后进入碰撞互殴状态机。
