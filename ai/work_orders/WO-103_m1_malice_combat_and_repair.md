# WO-103：恶意卡牌预警 × 一键召回出击 vs 爆怪追击 × 受损修拆闭环（含传送带 Shader 升级）

- **关联阶段**：`M1 新立项核心玩法白盒原型（核心循环最后一块拼图）`
- **参考规格**：`docs/02_systems/02_malice_combat_and_units.md`、`docs/03_technical/01_unity_architecture.md`
- **执行目标**：在已有工业前哨与独立布线视图基础上，落地 **「恶意卡倒计时预警 ＋ 红色威胁目标线 → 路线 A（一键召回武装出击无损拦截） vs 路线 B（超时边缘爆怪分散拆产线 → 慢动作拖兵自动追击围剿 → 战后自动回工位 ＋ 受损建筑修复/拆解二选一）」**，并升级传送带为原生 URP Shader 特效与方块边缘对齐。

---

## 一、明确修改范围（仅限 `unity/Assets/_Project/`）

### 1. URP 传送带 Shader 与端点留白优化（承接 `WO-102B`）
- **新建 `Assets/_Project/Shaders/WastelandConveyorScroll.shader`**：
  - 编写兼容 Unity 6 Universal Render Pipeline (`"RenderPipeline" = "UniversalPipeline"`, `Cull Off`, `ZWrite Off`, `Blend SrcAlpha OneMinusSrcAlpha`) 的 Unlit 滚动特效 Shader：
    - 接收 `_MainTex`、`_Color`、`_ScrollSpeed`（默认 `1.4`）与 `_PulseStrength`（微弱流光脉冲），自动结合 `LineRenderer` 顶点色与 `_Time.y` 沿 U 向平滑滚动 `> > >` 箭头并带微光呼吸效果；
    - 淘汰 `WastelandGridBoard` 中每帧 `RenderTexture` + `Graphics.Blit` 的开销，直接让 `WastelandConveyorMat.mat` 使用该 Shader！
- **`WireLink.cs` 端点退让到语义方块外沿**：
  - `DrawOrthogonalCurve` 计算好完整正交折线后，将起点 `0` 与终点 `N-1` 分别沿首/末段方向各内缩约 `0.72f`（仅当对应段长度 `> 0.85f` 时缩进，避免零长退化），使传送带干净接在 `BlueprintOverlay` 方块边缘，不再压住卡面标题字。

### 2. 资源与装备流转闭环（`WastelandResourceBank.cs`、`WastelandArtSetSO.cs`、`TabletopEntityCard.cs`）
- **`WastelandResourceBank.cs`**：
  - 已有 `MonsterMaterials`（`素材`），新增 `DepositMonsterMaterial(int amount, int coinReward = 8)` 与 `TryConsumeGear(int amount)`（供出战/武装幸存者消耗 1 件 `制式装备`）、`TrySpendScrap(int amount)`（供修复受损建筑消耗 `2 废铁`）。
- **`WastelandArtSetSO.cs` & `TabletopEntityCard.cs`**：
  - 新增 `PayloadKind.MonsterMaterial`（紫色图标与标题 `魔物素材`）、`raider`（敌方掠夺者剪影图标，带锯齿/獠牙徽记）、`armedBadge`（武装护盾/剑徽图标，可选），复用 `TabletopEntityCard.LaunchPayload` 实现击败怪物后爆出紫色 `魔物素材` 实卡抛物线飞入「避难所反应炉」并跳字 `素材 +1 (+8币)`。

### 3. 阵营人员武装与战斗 AI（`CampSurvivorAgent.cs`、`RaiderAgent.cs` 新建）
- **新增 `RaiderAgent.cs`（实体入侵怪，配合新建 `Prefabs/Wasteland/RaiderAgent.prefab`）**：
  - 继承/复用 `CardJuiceAnimator` + `SortingGroup` + `BoxCollider2D`（高对比暗红黑卡面，顶部状态头带 `#F4EDE0` 显示 `袭扰` / `破坏中` / `交战`，底部附带实时血条 `HpBar`）。
  - AI 行为：
    - 若出生时指定了目标建筑 `targetSite`（高价值优先：`Armory > Furnace > Mine`），沿途移动至目标工位附近展开攻击（每秒造成 `22` 伤害并触发 `Strike()` 震动与红闪，建筑物满血 `100`）；
    - 当有 `CampSurvivorAgent` 追击贴近交战时，停止拆建筑转为与该幸存者近身互殴（或被围殴）；
    - 目标建筑被拆毁（`Damaged`）后自动转火下一座完好产线，若全毁则进攻 `Warehouse`。
    - 血量归零时：`Juice` 爆裂演出 → 生成 `PayloadKind.MonsterMaterial` 飞向反应炉 → 通知 `WastelandGridBoard` 移除自身。
- **`CampSurvivorAgent.cs` 战斗扩展**：
  - 新增战斗属性：`MaxHp = 100`（`Armed` 武装状态下 `MaxHp = 180`、攻击力 `14 → 32`，显著体现 `军械台` 造出装备的战力价值！）、`HpBar` 实时血条显示（受伤或交战时显示）。
  - **新增战斗状态**：
    - `CommandChase(RaiderAgent enemy)`：在**正常视角**下将幸存者拖到（或拖至距离 `<= 1.35f` 处）某个敌人附近松手，立即锁敌自动追击交战直到消灭目标；消灭当前敌人后若场上仍有其他敌人，自动追击最近残留敌人！
    - `RecallAndSortie(Vector3 rallyPoint, WastelandResourceBank bank)`：响应一键「集结迎战」，记录战前原工位 `lastPostSite`（便于战后自动回岗），若有库存 `ArmoryGear > 0` 自动消耗 1 件装备切为 `Armed`（头带/状态显示 `⚔武装`），跑步集结迎战；
    - `ReturnAfterBattle()`：战斗全清后，未重伤人员直接自动返回战前 `lastPostSite`（矿脉继续采矿，作坊继续驻守加速）；重伤倒地人员（`Downed`，`Hp <= 0`）就地进入 `重伤 · 救治中`（4.5 秒后自动苏醒恢复至 `50%` 血量并回岗，绝不永久删卡劝退）。

### 4. 建筑战损与「修复 / 拆解」二选一（`GridEntity.cs`、`RepairChoicePopup`）
- **`GridEntity.cs`**：
  - 增加耐久度：`MaxHp = 100`（`Warehouse` 仅承伤不损毁，或护盾自动回复），新增状态 `bool IsDamaged`。
  - 正常/受损时在底部复用或独立显示受伤血条（仅受伤 `Hp < MaxHp` 时显示红色血条）；归零时切为 `IsDamaged = true`：
    - 停止采矿与加工、头带显示 `已损毁 · 点此修拆`、卡面泛暗红灰；若绑定了矿工则释放矿工；
  - 新增 `Repair(int cost)`（恢复满血并重新激活继续运行，保留既有传送带）与 `Dismantle()`（返还 `+2 废铁` 飞入反应炉、断连并销毁自身）。
- **受损二选一弹窗（轻量世界/UI 浮层 `DamageChoicePanel`）**：
  - 在正常视角点击任意 `IsDamaged` 建筑时，在其上方弹出两枚清晰可点按钮：**`修复 (2废铁)`** 与 **`拆解 (+2废铁)`**；空格暂停或再次点击空白可关闭弹窗；按钮点击后立即完成修复或拆解并给出飘字反馈。

### 5. 恶意卡牌预警与战役管理（`MaliceDirector.cs` 新建）
- 挂在 `/_MANAGERS` 上管理恶意卡牌周期与波次：
  - **触发条件**：部署任意生产建筑 `10 秒` 后（或点击右上角处于待机状态的 `ThreatBadge` 主动立即侦察迎敌），生成一张位于桌面右上角威胁区的 **`MaliceCard` 实体预警卡**（`Prefabs/Wasteland/MaliceCard.prefab`），同时在地图上拉出一条轻质脉冲红线 `TargetLockLine` 指向被锁定的高价值产线！
  - **倒计时（默认 `30s`）与双路线**：
    - **`MaliceCard` 显示**：`尸潮侵袭 · 30s`、`敌军 ×2`（随波次微增至 3）、底部清晰按钮 **`集结迎战`**（`BoxCollider2D` 或 HUD 同步按钮可点）；
    - **路线 A（倒计时内点击「集结迎战」）**：`MaliceCard` 立即碎裂并在营地右侧空地集中生成该波 `RaiderAgent` 抱团迎战，同时召回全部健康幸存者穿甲上阵正面拦截（产线无损，直接开打）；
    - **路线 B（倒计时归零）**：`MaliceCard` 碎裂并在桌面左右/上下边缘分散抛物线空投出 `RaiderAgent`，分别锁定不同产线建筑奔去破坏，玩家利用拖人 `0.25x` 慢动作拖兵追击各个击破！
    - 场上敌人清空时：通知所有幸存者 `ReturnAfterBattle()`，刷新 `ThreatBadge` 为 `威胁：暂无` 并开启下一波安全冷却（`25s`，期间点击 `ThreatBadge` 可提前拉起下一波）。

### 6. 交互与 HUD 整合（`TabletopDragController.cs`、`WastelandHudController.cs`、`Editor/WastelandSceneSetupTool.cs`）
- **`TabletopDragController.cs`**（仅在 `WiringView == false` 正常视角响应）：
  - 点击待机 `ThreatBadge` → 提前拉起下一波恶意预警；
  - 点击 `MaliceCard`（或 HUD 集结按钮） → 执行一键 `集结迎战`；
  - 场上存在活敌人且已有幸存者时，支持拖起幸存者靠近任意敌人松手触发 `CommandChase(enemy)`（慢动作中可高亮最近敌人）；
  - 点击 `IsDamaged` 受损建筑 → 弹出「修复 / 拆解」二选一浮层（禁用其普通搬家与采矿，直到修好或拆掉）。
- **`WastelandHudController.cs` & `WastelandSceneSetupTool.cs`**：
  - 顶栏 `WiringToggle` 右侧增量新增紫色徽标 **`素材 0`** 胶囊（展示 `bank.MonsterMaterials`）；
  - 威胁区 `ThreatBadge` 动态联动当前状态（`威胁：暂无` / `倒计时 XXs` / `敌袭交战中`），并在有敌人入场时显示一颗便捷的 **`全员迎敌`** 按钮；
  - `UpgradeCamp()` 增量生成 `WastelandConveyorScroll.shader` 并切换 `WastelandConveyorMat.mat`、生成 `RaiderAgent.prefab`、`MaliceCard.prefab`、`DamageChoicePanel`（UI 浮层）与 `ThreatBadge` 碰撞体及绑定全部新序列化引用，保存场景与资产。

---

## 二、验收标准

1. `Assembly-CSharp` 与 `Assembly-CSharp-Editor` 通过 Roslyn `csc -warn:4 -warnaserror+` 零报错零警告编译；URP Shader 在 Unity Editor 导入无编译错误、场景与预制体无粉红材质与 null 引用。
2. 正常视角与 `WO-102B` 布线视图保持完全兼容：`> > >` 传送带在布线视图下干净对齐语义方块边缘并平滑滚动，切回正常视角彻底隐藏。
3. 实机 Play Mode 完整跑通：
   - 恶意卡预警出现（倒计时 + 锁线指向产线）→ 验证 **路线 A（一键集结迎战 → 交战爆 `魔物素材` → 战后自动回工位）** 与 **路线 B（倒计时归零爆怪拆毁产线 → 拖兵慢动作追击清怪 → 点击受损建筑弹出「修复 / 拆解」并完成修复或拆解）**，全程 Console **0 Error / 0 Warning**。
