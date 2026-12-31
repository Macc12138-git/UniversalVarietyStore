# WO-102B：《冰汽时代》式独立布线视图 ＋ 横平竖直带箭头传送带

- **关联阶段**：`M1 新立项核心玩法白盒原型`
- **关联决策**：`[D020]`、`docs/02_systems/01_cards_deploy_and_production.md`
- **执行目标**：在 `WO-102` 已跑通的加工与经济闭环基础上，重构连线视觉与视角交互——实现 **「正常视角完全干净（无连线与端口） ↔ 布线视图（场景微暗＋建筑/资源格半隐语义方块＋横平竖直双轨流动 `> > >` 传送带）」** 一键切换，彻底分离搬家与布线操作。

---

## 一、明确修改范围（仅限 `unity/Assets/_Project/`）

1. **`WastelandArtSetSO.cs`**
   - 新增字段：`conveyorBelt`（`Texture2D` 或 `Sprite` + 平铺纹理属性，`TextureWrapMode.Repeat`）、`blueprintMat` / `conveyorMaterial`（保存于 `Assets/_Project/Data/Config/WastelandConveyorMat.mat`，使用 `Sprites/Default` 着色器，支持 `LineTextureMode.Tile` 平铺及 `mainTextureOffset` 滚动）、`blueprintBlock`（9-Slice 圆角实心色块 Sprite，用于布线视图中盖在建筑/资源格上的半透明语义方块）。

2. **`WireLink.cs`（重构为正交横平竖直传送带）**
   - 取消下垂斜线，改为 **直角正交路由（Orthogonal Manhattan Routing）**，尽量按玩家手绘草图表现：**双平行轨道边框（`===`）＋ 中心连续滚动方向箭头（`> > >`，竖向段随线段方向自动转成 `v` / `^`）**。
   - **正交拐点与绕行计算**：
     - 根据 `From.Cell` 与 `To.Cell`（以及 `WastelandGridBoard` 占据查询）：
       - 直线（同排或同列且无阻挡）：直接水平或竖直拉直；
       - 同排但中间隔着其他建筑（如 `熔炉(4,2) → 军械台(6,2)` 中间隔着 `反应炉(5,2)`）：自动向相邻空侧偏出 `±0.58 * Pitch` 走 `U` 字形直角绕过中间建筑，不从反应炉正面穿心而过；
       - 异排异列（L 形）：优先选拐角格未被占用的 L 形路径（水平先或竖直先）；
       - 为保证 `LineRenderer` 在 `90°` 拐角处箭头方向不畸变，在每个直角拐点处以极小倒角半径（约 `0.09f`，3 个插值点）平滑过渡直角，同时保留干净的横平竖直视觉观感。
   - **流动动画**：提供静态或组件更新方法（在 `WastelandGridBoard` 中仅当处于布线视图时驱动 `conveyorMaterial.mainTextureOffset` 以 `-Time.unscaledDeltaTime * 1.4f` 匀速滚动，切出布线视图即停止消耗）。
   - **可见性切换**：提供 `SetVisible(bool visible)` 控制 `Line.enabled`；`DistanceTo(Vector2 point)` 复用所有折线采样段，确保点击任意直段/拐角都能精准拆除。

3. **`WirePort.cs` & `GridEntity.cs`（半隐方块 ＋ 视图区分）**
   - **去掉正常视角下的外露圆点**：`WirePort` 不再常驻在正常经营界面显示突兀的 `OutputPort` 圆点；仅在需要时（或统一改为在**布线视图**直接点击/拖出建筑本体即可连线，并仅在布线视图于源建筑中心/格角轻显小徽标）。
   - **布线视图半隐方块（`BlueprintBlock`）**：
     - 为 `GridEntity` 新增子物体 `BlueprintOverlay`（`SpriteRenderer`，`sortingOrder = 50` 或与卡片区分开）：包含一张覆盖本建筑/资源格（`1.68 × 1.68` 略小于 `Pitch=1.92`）的半透明圆角方块 `Block`（颜色按类型语义区分：`Mine` 钢青 `#4E8BB8`、`Furnace` 炽橙 `#DE6C40`、`Armory` 冰青 `#4BA8A3`、`Warehouse` 琥珀金 `#E0A33B`，Alpha 约 `0.58`），并可附简洁短标题或居中图标/状态标签以便一眼辨识类型与接料状态！
     - 切入布线视图时：开启 `BlueprintOverlay`、略微压暗或半隐原卡片白底（例如控制 `GridEntity` 原视觉透明度或让 `BlueprintOverlay` 半透明覆盖在卡面之上呈现“方块半隐在建筑或资源格上”的清晰拓扑感）；
     - 切回正常视角时：彻底隐藏 `BlueprintOverlay` 与全部传送带，卡片恢复 `100%` 原本清晰外观，**桌面无任何连线痕迹**。

4. **`WastelandGridBoard.cs`（布线视图总控 ＋ 11×5 蓝图底格 ＋ 正交传送带）**
   - 新增属性：`public bool WiringView { get; private set; }` 与事件 `public event Action WiringViewChanged;`。
   - 场景新增 `BlueprintBackdrop`（覆盖全桌面、低透明深海蓝 `#0E1A26`、`alpha ≈ 0.52` 压暗层，仅在 `WiringView == true` 时启用，营造《冰汽时代》热度视图切换感）与轻量格线/点阵底板 `BlueprintGrid`（`11×5` 淡蓝格框或仅在布线视图启用，平时完全隐藏）。
   - 新增 `SetWiringView(bool enabled)` / `ToggleWiringView()`：
     - 同步切换 `BlueprintBackdrop`、`BlueprintGrid`、所有已落格 `GridEntity` 的半隐方块状态、以及全部 `WireLink.SetVisible(enabled)`！
     - 若退出布线视图时正在拉线预览，自动安全取消预览。
   - `TryAddWire(...)` 传入 `IsCellOccupied` 回调或由 `WastelandGridBoard` 自身提供 `BuildOrthogonalPath(from, to)`，让 `WireLink` 与 `wirePreviewLine` 复用完全一致的横平竖直绕行算法与 `WastelandConveyorMat.mat` 传送带材质！
   - `UpdateWirePreview` 同样使用横平竖直 `WireLink.DrawOrthogonalCurve(...)`（随指针实时显示直角折线＋滚动箭头，合法为绿/青、超距或非法为红），这样玩家在拉线拖拽时就能所见即所得地看到传送带最终拐弯形态！

5. **`TabletopDragController.cs`（按视图彻底分离交互）**
   - 新增 `Tab` 键切换布线视图（同时保留顶栏按钮点击切换）。
   - **`WiringView == true`（布线视图内）**：
     - 禁止拖建筑搬家、禁止调派居民、禁止开包与拖桌边卡（若原本拿着卡先安全放回）；
     - 鼠标按下命中已落格且非反应炉的 `GridEntity` → 直接拖出横平竖直传送带预览 ＋ 显示 `2.5格` 半径圈（可选触发 `0.25x` 战术慢放，松手恢复）；
     - 鼠标点击空白处附近的已有传送带（`board.FindWireAt(point)` 且未拖动）→ 拆除该条传送带并弹出 `"拆除传送带"`；
     - 在布线视图下点选建筑不触发 `ToggleMining`，避免误操作。
   - **`WiringView == false`（正常经营视角）**：
     - `WirePort` / `WireLink` 不响应一切点击与显示；拖建筑 = 搬家、点矿脉 = 开采、拖居民/卡牌 = 部署与调派，手感零干扰。

6. **`WastelandHudController.cs` & `Editor/WastelandSceneSetupTool.cs`**
   - 顶栏右侧（`Speed` 胶囊右侧、买包槽左侧的充裕空白区）新增一颗高亮切换按钮 **`布线视图`**（`ToggleWiring`）：
     - 正常视角时呈深铜蓝质感底板 + 字样 `布线视图`；
     - 激活布线视图时亮起青蓝战术高光边框 + 字样 `退出布线`（或 `布线中 · 点此返回`），并在 `Speed` 或提示区体现状态。
   - 在 `WastelandSceneSetupTool.UpgradeCamp()` 中增量生成：
     - 程序化高清 **传送带平铺贴图**（`ConveyorBelt.png`，双边铁轨线 + 居中锐利 `>` 箭头，`TextureWrapMode.Repeat`）与 **`WastelandConveyorMat.mat`**；
     - **`BlueprintBlock.png`** 半透明圆角语义方块贴图，并增量挂载到 `GridEntity.prefab` 与场景中心 `避难所反应炉`；
     - 在 `/_GAMEPLAY/Grid` 下增量生成 `BlueprintBackdrop`、`BlueprintGrid`（11×5 细线/半隐方格底板，平时禁用），并将 `wirePreviewLine` 换用 `WastelandConveyorMat.mat` + `LineTextureMode.Tile`（线宽约 `0.34f` 以清晰展示双轨边框与滚动 `> > >` 箭头）；
     - 在 `WastelandHUD` 顶栏增量放置 `WiringToggle` 按钮并绑定至 `WastelandHudController`。
   - **重要**：确保 `WastelandGridBoard` 依然把所有实卡、矿脉与 `WorkPad` 放在正确位置；所有新字段无 null 引用并 `SaveScene` + `SaveAssets`。

---

## 二、验收标准

1. C# 通过 Unity Roslyn `csc -warn:4 -warnaserror+` 零报错零警告编译。
2. 正常视角进入游戏：**场上完全看不到任何连线或端口圆点**，开包、落格、居民工位采矿、物料抛物线飞库均清爽流畅。
3. 点击顶栏 `布线视图` 按钮（或按 `Tab`）：
   - 场景立即进入《冰汽时代》式微暗蓝图态，建筑与资源格上清晰显现半隐语义色块，同时显现全部横平竖直双轨动态 `> > >` 传送带；
   - 在布线视图内直接从 `矿脉 → 熔炉 → 军械台 → 反应炉` 拖拽铺设横平竖直传送带（含直角拐弯与同排绕行），点击传送带可拆除，拉出 `2.5格` 圈外变红提示超距；
   - 再次点击按钮切回正常视角后，传送带与蓝图色块**立即全部消失**，且后台产线继续自动按拓扑抛物线吐料加工闭环。
