# 01｜Unity 6 技术架构与 M2 数据驱动升级路线

> 本文件遵循 `[D020]~[D026]`：明确现有 M1 白盒代码底座（已冻结并通过验收）与未来 **M2 数据驱动正式系统** 之间的演进路径，暂不改代码直至美术需求清单定稿。

---

## 一、Unity 6 工程核心架构与现有 M1 资产底座

- **引擎与渲染**：Unity `6000.3.19f1` + Universal 3D URP + 正交相机（30° 俯斜视角兼顾 2.5D Y 轴排序与卡面清晰度）。
- **已验证并继续沿用的 M1 核心模块（位于 `unity/Assets/_Project/Scripts/Wasteland/`）**：
  - `WastelandTimeController.cs`：`0.25x` 拖拽部署慢动作、`1x / 2x` 倍速与 `Space` 暂停；
  - `TabletopCardPack.cs` / `ThrowPhysics25D.cs` / `CardJuiceAnimator.cs` / `HitstopManager.cs`：无手牌桌面抛物线开包与果冻弹性反馈；
  - `WastelandConveyorScroll.shader` ＋ `WireLink.cs` / `WirePort.cs`：《冰汽时代》式独立布线视图切换、横平竖直 L/Z/U 绕行双轨滚动传送带；
  - `MaliceDirector.cs` / `MaliceCard.cs` / `DamageChoicePanel.cs`：恶意卡脉冲预警、双路线出击/迎敌与受损修拆；
  - `Funplay Unity MCP` 自动化增量构建与场景编辑管线（禁止文本脚本硬改 `.unity` / `.prefab`）。

---

## 二、M2 正式版数据驱动升级规划（适配 20×12 与 182 项图鉴）

为支撑 `26 种资源`、`32 座建筑`、`40 节点科技`、`18 件装备`、`24 种奇物` 与 `50 步任务`，M2 重构将把硬编码逻辑全面抽离为 **Config 注册表 ScriptableObject**：

```
unity/Assets/_Project/
├── Data/                         # M2 数据配置层（全表由策划数值同步）
│   ├── Resources/                # ResourceDefSO × 26 (R01~R26)
│   ├── Buildings/                # BuildingDefSO × 32 + 4个固定遗迹规则
│   ├── Packs/                    # BoosterPackDefSO × 10（槽位权重与保底规则）
│   ├── Expeditions/              # ExpeditionSiteDefSO × 10（二选一事件链）
│   ├── TechTree/                 # TechNodeDefSO × 40 + ReactorLevelDefSO × 5
│   ├── Combat/                   # EquipmentDefSO × 18 + CurioDefSO × 24 + EnemyDefSO × 22
│   └── Quests/                   # QuestStepDefSO × 50 + WeatherDefSO × 4
├── Prefabs/Wasteland/            # 按 Art Bible 拆件组装的 2.5D 方正建筑与角色
└── Scripts/Wasteland/            # 在 M1 基础上增量扩充以下 6 个子系统
```

### 6 大 M2 核心增量改造点
1. **`WastelandGridBoard` 升级为 `20×12` 缩放桌面**：
   - 新增外圈 `废墟阻挡层` 与 `4` 处固定遗迹格位加成标记；
   - 新增 `WastelandCameraPanZoom`（滚轮 `OrthoSize 4.8~9.5` ＋ 右键/中键平移 ＋ `Home` 回中）；
   - 保持“拖拽仅显示指针周遭 `3×3` 局域参考格”，维持桌面清爽。
2. **「方案 2」进驻视觉与 4 项优先级调度器**：
   - `BuildingWorkOrder` 组件管理工单开关、`⚡加急`、持有上限锁与缓存满 `3` 份防堵停产；
   - `CampSurvivorAgent` 接入 `4` 项优先级（`战斗 / 采集 / 加工 / 搬修`）与 `6s` 防抽搐锁；进驻建筑后触发“隐藏模型 ＋ 顶部头像角标 ＋ 激活建筑风扇/冒烟/冒泡 Animator/VFX”。
3. **`DayNightWeatherDirector`（180s/天与 4 种天气）**：
   - `150s` 白昼 ＋ `30s` 日暮自动配给饮食/结算士气；
   - 实时驱动`风力塔`降功率（沙尘暴）、建筑缓掉血与渗井翻倍（酸雨）、发光晶核与奇物釜提速（辐射夜）。
4. **`PowerGridNetwork` 电力负荷网**：
   - 全局统计发电量与耗电量，缺电时平滑降低机器加工倍率（最低 `40%`）而不卡死死锁。
5. **`ModularCombatSystem` 武装与悬赏集火**：
   - 居民/改造人挂载 `Weapon / Armor / Charm` 三槽位；点击敌军触发 `☠️ 优先集火` 标志并重定向全员 AI；
   - 血量 `< 25%` 自动撤回医疗账篷，归 `0` 自动 `6s` 救援倒计时。
6. **`TechTree & Expedition & Curio` 中心管理器**：
   - 维护反应炉 `Lv.1~5` 门控、40 节点前置与研发进度、30 张想法卷轴去重转科技点、24 种奇物即时效果与 50 步任务里程碑。
