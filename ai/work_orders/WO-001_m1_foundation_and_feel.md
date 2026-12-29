# WO-001｜M1 地基、纸袋头移动与桌面玩具手感

> **状态**：已完成（主控 AI 审查通过）
> **所属里程碑**：`M1 白盒原型`（第 1 / 3 单）
> **前置依赖**：无（本单完成后必须可独立零报错编译）
> **必读参考文档**：`AGENTS.md`、`docs/02_systems/01_m1_whitebox_spec.md`、`docs/03_technical/01_unity_architecture.md`

---

## 1. 本次任务目标

搭建 `unity/Assets/_Project/` 代码骨架与核心基础系统，做出**“纸袋头卡片店长在单屏复古杂货铺内顺滑跑动、2.5D 翻面摇摆、鼠标高亮瞄准、左键抓放、右键抛掷弹跳＋程序化拟音”**的桌面玩具级基础手感。

## 2. 允许修改 / 新建的文件范围

- 工程配置（仅 1 处）：`unity/ProjectSettings/Physics2DSettings.asset`（将 `m_Gravity` 设为 `{x: 0, y: 0}`）
- 新建脚本（全部位于 `unity/Assets/_Project/Scripts/`）：
  - `Core/ItemTag.cs`：`[Flags] enum ItemTag`（Hot/Cold/Sweet/Weird/Bright/Loud/Burnt）及中文标签/颜色/位运算工具方法
  - `Core/RuntimeSpriteFactory.cs`：运行时程序化生成带白边圆角卡片、高亮白框、脚底阴影、柔光圆晕、声波环、黄胶带贴条贴图
  - `Core/ProceduralSfx.cs`：纯代码合成桌面玩具音效（抓起、放下、抛掷、落地弹跳、微波炉叮、火花短路、胶带刺啦、尖叫鸡、金币、砸脸咚、吐槽哼声）
  - `Core/HitstopManager.cs`：微顿帧（Hitstop）、镜头轻震、声波扩散圈 VFX、飘字队列管理
  - `Juice/CardJuiceAnimator.cs`：通用 2.5D 卡片演出（走路摇摆＋弹跳、左右朝向 2.5D 水平翻面、抓放弹性缩放、抖动、开心蹦跳）
  - `Appliances/IInteractable.cs`：统一左键主交互 / 右键副交互 / 高亮接口
  - `Player/PlayerController.cs`：基于新版 `UnityEngine.InputSystem`（`Keyboard.current` / `Mouse.current`）实现 WASD 平滑移动、鼠标 1.8~2.1 格范围最近目标高亮、左键智能抓放/交互、右键朝鼠标方向抛掷或触发副交互、纸袋表情动态切换（正常/冒汗/开心）

## 3. 明确禁止事项

- 严禁修改 `docs/`、`ai/`、`AGENTS.md`、`README.md`
- 严禁使用已废弃 API（不得使用旧版 `UnityEngine.Input`、`Rigidbody2D.velocity`、`FindObjectOfType`）
- 严禁使用 URP 2D `Light2D` 或 `Sprites-Lit` 材质（本工程为 Universal 3D URP 正交方案，统一使用默认无光照 Sprite 渲染＋柔光圆晕）
- 本单暂不实现具体商品货架、微波炉、胶带台与顾客 AI（留给 `WO-002` 与 `WO-003`）

## 4. 验收标准（DoD）

- [ ] 所有脚本在 Unity `6000.3.19f1` 下独立零报错、零废弃警告编译通过
- [ ] `PlayerController` 仅面向 `IInteractable` 与轻量占位持有接口解耦，不硬编码具体家电或顾客类型
- [ ] `CardJuiceAnimator` 同时支持移动摇摆、2.5D 水平翻面、弹性形变、额外逻辑高度 `heightZ` 偏移与抖动
- [ ] Codex 汇报完整新建/修改文件清单，供主控 AI 审查 `git diff`
