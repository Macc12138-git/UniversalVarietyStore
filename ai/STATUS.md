# 当前项目状态快照（断点续传存档）

> 本文件每次收工覆盖更新，始终保持精简（50 行以内），方便任意设备的 AI 10 秒接手。

- **最后更新**：2026-12-29
- **当前里程碑**：`M1 白盒原型 ＋ 资产流重构 ＋ 首轮实机操控迭代完成（WO-001 ~ WO-005 全部 0 Error/0 Warning）→ 等待开发者二轮试玩`
- **Unity 工程状态**：`Unity 6000.3.19f1`（URP 正交 2D/2.5D，2D 重力归零），Funplay Unity MCP 端口 `25586` 已连通；`Assets/_Project/` 含 10 张真实 PNG Sprite、9 个 SO、6 大可编辑 Prefab、`Main_Shop.unity` 及 18 个 C# 脚本
- **双 AI 协作链路**：新 Windows 设备全链路畅通（Antigravity 主控规划/审查/MCP实机验收 ＋ `codex exec -c 'windows.sandbox="unelevated"'` 编码 ＋ `gpt-image-2` 透明抠图）

---

## 最近完成了什么

1. **M1 白盒开发与正统资产流重构（`WO-001` ~ `WO-004`、`[D014]`）**：落地完整 12×8 单屏复古霓虹便利店、10 张 PNG Sprite、6 大可编辑 Prefab、所见即所得 `Main_Shop.unity`，并通过 Funplay MCP 实机修掉 SO 卸载空引用 Bug。
2. **首轮实机试玩操控手感迭代（`WO-005`、`[D015]`）**：
   - **全局 `F` 键统一交互**：靠近货架点按 `F` 拿取/回收、地上商品点按 `F` 拾取、微波炉点按 `F` 放入加热/取出、胶带台点按 `F` 放入/取回且 2 槽放满后**长按 `F`（0.65s）**缠胶带合成（带明黄进度条＋台面抖动＋音效＋完成松手防误触锁）、顾客点按 `F` 递货；
   - **鼠标左键投掷 ＋ 右键轻放**：持物左键朝鼠标方向抛掷（空手可捏响尖叫鸡），右键平稳放在附近空地；
   - 已通过 Funplay Unity MCP 完成热编译验证（**0 Error / 0 Warning**），零序列化断链，无需重建场景。

---

## 下次开工第一步（Next Action）

1. 开发者切回 Unity 直接点击 **▶ Play** 实机试玩新版 `F` 键交互＋左键投掷手感，继续记录需要调优的点。
2. 验收 M1 核心循环“好玩出笑声”后，确认 `raw_assets/test_new_device_img.png` 与 `unity/Assets/unity-mcp/` 的 Git 策略并提交封版 M1，启动 **M2 公开试玩 Demo**。

---

## 当前阻塞 / 待拍板事项

- [ ] 开发者二轮实机试玩 M1 并确认新版键鼠手感。
- [ ] 决定 M1 提交 Git 时 `raw_assets/test_new_device_img.png` 与 `unity/Assets/unity-mcp/` 的保留/忽略策略。
