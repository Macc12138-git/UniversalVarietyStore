# WO-101C｜隐形参考网格、建筑拎起搬家与《浮游世界》式居民自主生活/指令采矿

> **所属里程碑**：`新立项 M1 核心玩法白盒原型`（紧接 `WO-101B` 实机体验反馈）
> **必读参考文档**：`AGENTS.md`、`docs/02_systems/01_cards_deploy_and_production.md`

---

## 1. 本次任务目标

落实两点核心体验升级，使营地从“死板棋盘格”变成“会呼吸的《浮游世界》活聚落”，同时严格遵守**居民不参与搬运**（后续 `WO-102` 由连线负责物流）：
1. **隐藏常态明显砖块网格（保留底层隐形参考格防卡死）**：
   - 平时彻底隐藏 `WastelandGridBoard` 24 格的 `Ground` / `Bevel` / `Frame`，改为中央营地仅保留极淡的营地边界角标或微弱范围标示，让整张废土大桌面干净自然；
   - 仅当抓起可部署建筑/矿脉卡、或拎起已部署建筑搬家进入《明日方舟》慢动作时，参考网格框才显示出来引导落位，松手落地后立刻隐去；
   - **建筑自由搬家**：在场上按住已部署的矿脉/熔炉/军械台拖动超过小阈值，即可进入慢动作拎起移到其他空格。
2. **落地居民《浮游世界》式自主跑动生活 ＋ 作坊工作 ＋ 指令跑向矿物开采**：
   - 幸存者部署时不锁死在格子占位表内，而是根据松手位置落地为自由移动的 `CampSurvivorAgent`（沿用三段式卡面＋`CardJuiceAnimator.SetMovement` 摇摆行走动画与小跳）；
   - **平时生活感**：无指令时在营地内自主走动闲逛、偶尔走进已有作坊（熔炉/军械台）旁驻留工作；
   - **响应开采指令**：玩家左键点击场上的`废铁矿脉`下达/切换开采指令（矿脉显示高亮开采标志）时，立刻调度最近幸存者跑向该矿物格，抵达后持续开采并产生挤压敲击反馈与 `废铁 +1` 入库（若场内无幸存者则飘字提示“需要幸存者”）。

---

## 2. 允许修改 / 新建的文件范围

仅限 `unity/Assets/_Project/` 内 `Wasteland` 相关文件：
- **新建**：
  - `Scripts/Wasteland/CampSurvivorAgent.cs`：自由移动的居民组件（`Wandering` 闲逛生活 / `WorkingInWorkshop` 作坊工作 / `MovingToMine` 跑向矿脉 / `Mining` 开采产出，带轻度防重叠避让与 `CardJuiceAnimator` 行走摇摆）。
- **修改升级**：
  - `Scripts/Wasteland/WastelandGridBoard.cs`：常态隐藏 `Ground`/`Bevel`/`Frame`，仅拖拽建筑/矿脉时显示参考格（拖拽 `Survivor` 时只显示营地可用边界光环，不占格子）；增加 `TryBeginRelocate` / `CommitRelocate` 支持已部署建筑拎起搬家、建筑查询（供居民找作坊）与营地活动范围接口。
  - `Scripts/Wasteland/GridEntity.cs`：添加 `BoxCollider2D`（用于点击矿脉下达开采指令或按住搬家）及开采开关/进度状态视觉（如高亮开采指示框、工作提示小字）。
  - `Scripts/Wasteland/TabletopDragController.cs`：区分点击矿脉（下达开采指令）vs 拖动建筑（搬家）vs 拖左桌卡部署（建筑落格 / 幸存者落地生成 `CampSurvivorAgent`）vs 拖动场上居民手动调派。
  - `Scripts/Wasteland/WastelandHudController.cs`：同步更新底部/提示或状态计数（部署建筑与在场居民数正常显示，支持新操作提示）。
  - `Scripts/Wasteland/Editor/WastelandSceneSetupTool.cs`：生成 `CampSurvivor.prefab`（复用三段式高清卡面与 `CardJuiceAnimator`）、为 `GridEntity.prefab` 补充 `BoxCollider2D` 与开采状态标示、将 `Main_Wasteland.unity` 中常态网格隐藏并在营地四角增加极淡营地角标，更新并保存 Prefab 与场景。

---

## 3. 明确禁止事项

- 严禁修改 `docs/`、`ai/`、`AGENTS.md`、`README.md`
- **严禁让居民参与物料搬运**（居民只负责生活走动、作坊工作、跑向矿脉开采；物料跨机器传输留给 `WO-102` 连线实现）
- 严禁保留平时一直可见的 24 个厚重棋盘方格
- 严禁破坏旧 `Main_Shop.unity` 与既有便利店脚本
- 严禁使用废弃 API

---

## 4. 验收标准（DoD）

- [ ] Unity 6 (`6000.3.19f1`) 零报错、零警告编译通过
- [ ] `CampSurvivor.prefab`、`GridEntity.prefab` 与 `Main_Wasteland.unity` 正常保存，常态下桌面无明显网格划分
- [ ] 实机验证（通过 MCP 进入 Play Mode 截屏与模拟操作）：
  1. 常态下开阔桌面无死板方格，仅居中显示核心仓库与淡淡营地角标；
  2. 抓起建筑/矿脉卡拖入营地时才浮现方格高亮，松手落地后网格立即隐去；
  3. 部署`幸存者`后，居民在营地内自主走动摇摆（有生活感），有作坊时会主动靠近工作；
  4. 部署`废铁矿脉`并点击它下达开采指令后，可见居民明显跑向矿物位置并开采出废铁；
  5. 按住已部署建筑拖动可顺利慢动作搬家换位；Console 全程 **0 Error / 0 Warning**。
