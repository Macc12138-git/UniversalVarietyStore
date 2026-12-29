# 当前项目状态快照（断点续传存档）

> 本文件每次收工覆盖更新，始终保持精简（50 行以内），方便任意设备的 AI 10 秒接手。

- **最后更新**：2026-12-29
- **当前里程碑**：`M0 方案收尾 → 即将进入 M1 白盒原型开发`
- **Unity 工程状态**：方案已定（Unity 6 + 2D URP），待在 `unity/` 下新建工程

---

## 最近完成了什么

1. 完成项目结构搭建并已推送至 GitHub 远程仓库 `Macc12138-git/UniversalVarietyStore`（`main` 分支）。
2. 拍板引擎与操控方案：**Unity 6 (2D URP)** ＋ **WASD 移动 ＋ 鼠标指向/左键抓放交付/右键整活丢出**（已记入 `ai/DECISIONS.md` `[D007]`）。
3. 完成 M1 白盒交互规格文档：`docs/02_systems/01_m1_whitebox_spec.md`（键鼠规则、4+1 标签、5 商品、3 设施、3 怪客、交付判定与 5 项必做 Juice）。
4. 完成 Unity 6 技术架构文档：`docs/03_technical/01_unity_architecture.md`（`Assets/_Project/` 目录、`[Flags] ItemTag` 位运算、`IInteractable` 接口、2.5D 抛掷与 2D URP 光照打底）。

---

## 下次开工第一步（Next Action）

1. 将本轮新增的 M1 规格与技术架构文档提交并 `git push` 到远程仓库。
2. 打开 Unity Hub，用 **Unity 6（Universal 2D / 2D URP 模板）** 在仓库根目录下新建名为 `unity` 的工程（最终路径：`UniversalVarietyStore/unity/`）。
3. 工程建好并检查完 `Force Text` 与 `Physics 2D Gravity = (0,0)` 后，开始编写 **M1 第一批核心代码**：
   - `ItemTag` + `ItemDataSO` + `ItemCard`
   - `PlayerController` + `MouseInteractor` + `CardJuiceAnimator`（先跑通店里移动、抓放与抛掷手感！）

---

## 当前阻塞 / 待拍板事项

- [ ] 本机通过 Unity Hub 创建 `UniversalVarietyStore/unity/` 工程（Unity 6, 2D URP）。
