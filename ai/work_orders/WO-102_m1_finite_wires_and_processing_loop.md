# WO-102：有限长度端口连线产线 ＋ 抛物线吐料加工闭环

- **关联阶段**：`M1 新立项核心玩法白盒原型`
- **参考规格**：`docs/02_systems/01_cards_deploy_and_production.md`、`docs/03_technical/01_unity_architecture.md`
- **执行目标**：在现有 `Main_Wasteland.unity` 与 6 个 Prefab 基础上做增量扩展，打通 **「端口拖线（≤2.5格半径圈）→ 抛物线吐料传物 → 熔炉冶炼钢板 → 军械台锻造制式装备 → 反应炉入库换币买包」** 完整加工与经济闭环，并彻底隔离“拖建筑搬家 vs 端口拉连线 vs 点击拆线”交互手感。

---

## 一、明确修改范围（仅限以下目录/文件）

仅修改 `unity/Assets/_Project/Scripts/Wasteland/` 与对应的资源生成/场景增量工具，**严禁改动 `docs/`、`ai/`、`AGENTS.md`**。

1. **`WastelandArtSetSO.cs`**
   - 新增字段：`plate`（钢板图标 Sprite）、`gear`（制式装备图标 Sprite）、`portDot`（输出端口圆环 Sprite）、`wireMaterial`（Unlit 线段材质，保存于 `Assets/_Project/Data/Config/WastelandWireMat.mat`，确保 URP 下不粉红）。
   - 新增只读产物枚举或辅助映射（如 `PayloadKind { Scrap, SteelPlate, Gear }`），提供 `(string label, Sprite icon, Color32 headerColor)` 查找方法。

2. **`WastelandResourceBank.cs`**
   - 保留 `Coins`、`Scrap`、`SteelPlates`，新增 `ArmoryGear`（`装备`）属性及事件通知。
   - 新增 `DepositSteelPlates(int amount)` 与 `DepositGear(int amount, int coinReward = 15)`（装备飞入反应炉后 `+1 装备` 并返还 `+15 废土币`，同时复用 `ScrapReceived` 或新增通用飘字事件驱动反应炉飘字 `+15币 / 装备+1`）。

3. **`WirePort.cs`（新建）与 `WireLink.cs`（新建）**
   - `WirePort`：挂载在 `GridEntity` 右侧边缘子物体 `OutputPort` 上，持有 `GridEntity Owner` 引用；提供 `SetVisualState(bool active, bool wired, bool full)` 以随连线数量变化圆点亮度/颜色。
   - `WireLink`：管理一条持久化产线连线（`GridEntity From`, `GridEntity To`, `LineRenderer Line`）：
     - 每帧/位移时更新平滑下垂弧线（12 段二次贝塞尔，中点微垂 `-0.18f`），随 `From` / `To` 搬家实时跟随。
     - 提供点到线段最近距离方法 `DistanceTo(Vector2 point)`（供点击剪断连线使用，无需增加物理碰撞体）。

4. **`CampSurvivorAgent.cs`**
   - 暴露只读判定：`internal bool IsBoosting(GridEntity site) => !dragging && site == this.site && transform.position == site.WorkPadPosition;`（站在作坊工位垫上即提供 `2x` 加工加速）。

5. **`GridEntity.cs`（核心升级：端口、库存缓冲、加工闭环）**
   - 序列化新增：`[SerializeField] private WirePort outputPort = null;`（仅 `Mine` / `Furnace` / `Armory` 激活，`Warehouse` 隐藏）。
   - **输入缓冲与配方**：
     - `Furnace`（熔炉）：接收 `PayloadKind.Scrap`，缓存上限 `3`，单次加工 `3.0s`（若场上任意 `CampSurvivorAgent.IsBoosting(this)` 则 `2x` 加速为 `1.5s`），产出 `PayloadKind.SteelPlate`。
     - `Armory`（军械台）：接收 `PayloadKind.SteelPlate`，缓存上限 `3`，单次加工 `3.0s`（居民在工位垫驻守时 `2x` 加速为 `1.5s`），产出 `PayloadKind.Gear`。
     - 公开 `CanAccept(PayloadKind payload)` 与 `ReceivePayload(PayloadKind payload)`（加料时触发一次 `juice.Squash()` 与轻微 `Sfx.Place`）。
   - **卡面头带与进度条表现**：
     - `Furnace` 与 `Armory` 放置后同样启用 `miningStatus`（浅米白 `#F4EDE0`），动态展示 `待料 0/3`、`冶炼 2/3`、`⚡冶炼 2/3`（居民加速中）、`锻造 1/3`、`⚡锻造 1/3`；加工期间通过既有 `ReportProgress(...)` 驱动底部绿色进度条。
     - 加工完成一轮时：消耗 1 份缓冲原料、`Strike()` 弹跳，并通知 `WastelandGridBoard` 发射对应产物实卡！

6. **`TabletopEntityCard.cs`**
   - 将既有 `LaunchFlyingOre(...)` 泛化为 `LaunchPayload(PayloadKind payload, WastelandResourceBank resources, GridEntity targetSite, Vector3 fallbackWarehouse)`（保留兼容签名或统一调用）：
     - 飞行中每帧追踪目标最新世界坐标（`targetSite ? targetSite.transform.position : fallbackWarehouse`），确保拖走目标建筑时飞料不落空。
     - 落地瞬间：若目标为 `Furnace`/`Armory` 且仍在格位内，调用 `targetSite.ReceivePayload(payload)`（若缓冲意外已满则退回入总库防止吞料）；若目标为 `Warehouse`（或未指定下游建筑），按 `payload` 分别入库 `DepositScrap(1)` / `DepositSteelPlates(1)` / `DepositGear(1, 15)` 并触发反应炉飘字提示。

7. **`WastelandGridBoard.cs`（连线管理、半径圈预览与轮询吐料）**
   - 常量 `MaxWireRadius = Pitch * 2.5f`（`4.80f`，对应 2.5 格有限长度）。
   - 维护所有 `WireLink` 与每台机器最多 `2` 条输出连线（轮询索引 `roundRobin` 分流吐料）：
     - `CanConnect(GridEntity from, GridEntity to, out string reason)`：检查同类/自身防呆、配方兼容（`Mine → Furnace/Warehouse`、`Furnace → Armory/Warehouse`、`Armory → Warehouse`）、重复连线、上限 2 条、距离 `<= MaxWireRadius`。
     - `BeginWirePreview(GridEntity from)` / `UpdateWirePreview(Vector3 pointer, GridEntity hoverTarget)` / `EndWirePreview()`：绘制地面有限半径圈 `wireRadiusRing`（64 段闭合圆）与鼠标跟随预览线 `wirePreviewLine`（合法显绿金 `#8DF8BB`，超距/不兼容显红 `#FF796B`）。
     - `TryAddWire(GridEntity from, GridEntity to, out string feedback)` / `RemoveWire(WireLink link)` / `FindWireAt(Vector3 point, float maxDist = 0.28f)`。
     - `CommitRelocate(...)` 时实时检查相连入线与出线：若重落格导致距离 `> MaxWireRadius`，自动断开超距连线并弹出 `"连线超距断开"` + `Sfx.Tape`；拖拽预览 `Preview(...)` 时也更新相连连线颜色提示超距标红。
     - `LaunchProduct(GridEntity source, PayloadKind payload)`：优先从 `source` 的有效出线中按轮询找一个未满缓冲（或为 `Warehouse`）的目标 `GridEntity` 发射抛物线实卡；若无出线或下游全满，则默认飞入 `Warehouse`（反应炉）保底入库不卡死。
   - **重要**：让 `GridEntity` 在 `Place` 时持有 `WastelandGridBoard` 引用，以便 `Furnace`/`Armory` 加工完成时调用 `board.LaunchProduct(this, ...)`。

8. **`TabletopDragController.cs`（交互优先级严格隔离）**
   - `Press(point)` 严格按以下顺序判定命中：
     1. 命中 `WirePort`（且所属建筑已落格且非 `Warehouse`）→ 进入连线拖拽态 `wiringSource`，触发 `0.25x` 慢放与半径圈显示，**绝不触发搬家**；
     2. 命中实体卡 / 卡包 / 居民 / 建筑主体 → 原有拾取、调派、搬家与点击矿脉逻辑；
     3. 未命中以上对象且附近有现有连线（`board.FindWireAt(point)`）→ 记录 `pressedWire`，若松手前未明显拖动则直接剪断该连线并提示 `"断开连线"`。
   - 公开 `public bool IsWiring => wiringSource;` 供 `WastelandHudController` 显示 `"连线规划  0.25x"`。

9. **`WastelandHudController.cs`**
   - 顶栏数值整合展示：`scrap.text = $"废铁 {bank.Scrap}  钢板 {bank.SteelPlates}  装备 {bank.ArmoryGear}";`
   - 当 `input.IsWiring` 时，`speed.text` 显示 `"连线规划  0.25x"`。
   - 订阅反应炉入库/盈利反馈，显示清晰飘字（`废铁 +1`、`钢板 +1`、`装备 +1 (+15币)`）。

10. **`Editor/WastelandSceneSetupTool.cs`**
    - 保持增量更新原则升级 `UpgradeCamp()`：
      - 生成并持久化 `plate`（带铆钉的钢板剪影）、`gear`（盾徽/战备装备剪影）、`portDot`（中空金属环圆点）贴图及 `WastelandWireMat.mat`（`Sprites/Default` 材质），绑定进 `WastelandArtSet.asset`。
      - 为 `GridEntity.prefab` 增量添加/校准子物体 `OutputPort`（位置 `(0.76f, 0f, 0f)`，圆点 `0.28f` 大小，`sortingOrder = 8`，`CircleCollider2D` 半径 `0.26f`）与 `WirePort` 组件，并在场景实例 `避难所反应炉` 上关闭其 `OutputPort`。
      - 在 `/_GAMEPLAY/Grid` 下增量添加/校准 `WireRadiusRing`、`WirePreview`（`LineRenderer`，挂载 `WastelandWireMat.mat`）以及线模板/材质引用并绑定给 `WastelandGridBoard`。
      - 增量调宽 `WastelandHUD` 顶栏 `Scrap` 胶囊宽度（约 `292px`）并右移 `Deployed` / `Speed` 胶囊坐标，保证 `"废铁 0  钢板 0  装备 0"` 完整居中不溢出。
      - 调用 `EditorSceneManager.MarkSceneDirty(scene)` 并 `SaveScene` + `SaveAssets`。

---

## 二、验收标准

1. C# 代码通过 `csc -warn:4 -warnaserror+` 零报错零警告编译。
2. 不可修改 `docs/`、`ai/`、`AGENTS.md`。
3. 不可留空字段或运行时 `null` 引用；不破坏原有开包、全桌面 `11×5` 隐形网格与 `WorkPad` 间距表现。
