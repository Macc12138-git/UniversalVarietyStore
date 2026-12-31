# AGENTS.md — 跨设备双 AI 协作总协议

欢迎接手 **末日卡片聚落经营项目（仓库代号 UniversalVarietyStore）**。
本仓库采用 **Git 持久化 AI 记忆 ＋ 双 AI 分工协作模式（主控 AI 负责方案/拆单/验收 ＋ Codex CLI 负责 Unity 执行编码）**。无论你在哪台设备打开本仓库，请严格遵循以下协议。

> 注：原《巷口25点便利店》旧方案已由 `[D018]` 正式替代；当前正式立项方向为 **无手牌《堆叠大陆》物理实卡开包 × 《明日方舟》慢动作方格部署 × 有限长度连线产线 × 以人为本恶意卡拦截追击**。

---

## 一、双 AI 角色与写权限隔离（铁律）

为防止两个 AI 互相覆盖记忆或改乱策划方向，严格划分权限边界：

| 角色 | 职责范围 | 允许修改的目录 | 禁止修改的目录 |
|---|---|---|---|
| **主控 AI（架构师 / 主策 / 验收官）** | 与开发者对齐方案、守住北极星红线、拆解任务单（`ai/work_orders/`）、通过 `codex exec` 派单、Review `git diff` 并更新跨设备记忆 | `AGENTS.md`、`README.md`、`ai/`、`docs/`、仓库根配置 | 原则上不直接手写大量 Unity 业务代码，交由 Codex 执行 |
| **Codex CLI（执行工程师）** | 严格按主控 AI 下发的任务单编写 C# 脚本、Unity Editor 自动化工具、修复编译与重构 | `unity/Assets/_Project/`（及任务单明确指定的 `unity/` 配置） | **严禁擅自修改 `docs/`、`ai/STATUS.md`、`ai/DECISIONS.md`、`ai/TASKS.md`、`AGENTS.md`** |

> **Unity 工程执行约定**：凡是涉及场景搭建、预制体挂接或 ScriptableObject 创建的任务，Codex 必须优先提供干净的 **Unity Editor 菜单一键工具**（统一放在 `Tools/UniversalVarietyStore/...`），最大程度减少开发者在 Unity 界面里手工拖拽。
>
> **Codex 生图能力约定**：本机 Codex CLI 已实测支持通过 `imagegen` 技能调用真实 AI 生图 API（`gpt-image-2`，并支持纯色抠图脚本 `remove_chroma_key.py` 及 `gpt-image-1.5` 原生透明背景）。主控 AI 派发美术生图任务时，需为 `codex exec` 附带 `-s workspace-write -c sandbox_workspace_write.network_access=true`，生成原图统一先落盘至 `raw_assets/` 经验收后再导入 `unity/`。

---

## 二、每次开工前必读（按顺序）

1. **`ai/STATUS.md`**：获取当前阶段、上次进度与本次开工第一步。
2. **`docs/00_NORTH_STAR.md`**：重温最终目标、体量上限与 5 条防跑偏红线。
3. **`ai/DECISIONS.md`**：了解已拍板的关键决策，避免重复讨论已被否决的方案。
4. 按当前任务需要，再读取 `ai/TASKS.md` 或 `docs/` 下对应文档。

---

## 三、项目核心红线（绝对不可违背）

- **少键盘统筹 ＋ 慢动作部署**：坚持纯鼠标拖拽/点选＋空格暂停为主，拖卡部署自动触发《明日方舟》式慢动作＋方格高亮，不做高压键盘搬砖。
- **无手牌物理实卡 ＋ 方格连线产线**：边缘桌做《堆叠大陆》式弹跳开包实卡（不做底部手牌栏，不做满桌堆叠卡山），建筑/矿脉/人员一步落格部署，用有限长度连线抛物线传料（不做方向箭头）。
- **以人为本 ＋ 恶意卡双战术**：绝不做防御塔；部队由产线配装驱动、支持一键召回与战后自动回工位；受损产线支持二选一修复或拆解。
- **万物卡片化 ＋ 高密度 Juice**：沿用已验证的 2D/2.5D 卡片化视觉＋弹性形变、抛物线弹跳与顿帧手感，单屏扩张方格（`6×4 → 10×8`）严控个人开发体量。
- **方案与白盒先于量产**：新立项 M1 白盒未验证“开包→慢动作落格→连线产线→恶意卡追击”好玩前，不推进量产美术与庞大内容表。

---

## 四、目录导航

- `ai/`：AI 持久记忆区（进度存档、任务看板、决策账本、会话日志、派单目录 `work_orders/`）。
- `docs/`：游戏策划案、北极星目标、系统设计、技术架构与竞品参考。
- `raw_assets/`：美术/音频草稿与源文件（不放入 Unity 工程）。
- `unity/`：Unity 6 工程目录（自研资产与代码全部放入 `unity/Assets/_Project/`）。

---

## 五、每次收工前必做（仅由主控 AI 执行）

在结束本轮有效工作、准备提交 Git 前，主控 AI 必须同步更新以下文件：

1. **覆盖更新 `ai/STATUS.md`**：保持在 50 行以内，写清当前阶段、刚完成什么、**下次开工第一步是什么**、待拍板事项。
2. **勾选更新 `ai/TASKS.md`**：将已完成项标为 `[x]`，必要时补充细化子任务。
3. **追加 `ai/DECISIONS.md`**：只要本轮拍板了重要设计/技术决策，按编号追加记录（写清决定内容与原因）。
4. **追加 `ai/SESSION_LOG.md`**：用 3~5 行记录日期、完成事项与产出的关键文件。

---

## 六、文档与代码风格约定

- 文件夹与代码路径统一使用**英文**（保障 Mac/Windows 与 Unity 跨平台兼容），文档正文与代码注释使用**简体中文**。
- 策划讨论优先用**“玩家在屏幕上看到的实际画面与操作”**来说明，避免空洞术语堆砌。

<!-- Funplay Unity MCP managed project skills -->
<!-- Funplay Unity MCP project skill versions: unity-mcp-workflow@1.1.1, unity-ui-composition@1.1.1 -->

# Funplay Unity MCP Project Guidance

This section is managed by Funplay MCP for Unity. Everything between the begin and end markers is regenerated on each sync; edit outside this block.

## Installed project skills

- `funplay-unity-mcp-workflow` v1.1.1 - Efficient workflow for using Unity MCP to edit, import, compile, inspect, and test Unity projects, including screenshot and Game View recording verification.
- `funplay-unity-ui-composition` v1.1.1 - Build and revise Unity UI, primarily uGUI mobile page prefabs, with framework-aware routing, Sprite import safety, text effects, localization and visual verification.

## Agent workflow rules

- Prefer project-local Funplay skills: `.codex/skills/` for Codex, `.opencode/skills/` for OpenCode, `.dsh/skills/` for DeepSeek Harness, `.agents/skills/` for Antigravity.
- Prefer structured MCP tools; use `execute_code` for project-specific gaps. For new snippets, include `using Funplay.Editor.Tools.Scripting;`, implement `IFunplayCommand`, and use `ctx.RegisterObjectCreation` / `RegisterObjectModification` / `DestroyObject` so changes participate in Undo automatically.
- Confirm the Unity project root, active scene, and real object/prefab/asset path before edits. Treat user-provided object names as hints, not paths.
- Inspect Unity objects through MCP before changing user-named scene or prefab targets. Carry the returned `instanceId` into follow-up calls (`find_method=by_id`) instead of re-resolving by name.
- Tool returns are structured JSON (`{success, message, data}` / `{success: false, code, error, data}`). Branch on `code`, not free-form text.
- Set component fields with `set_component_property(ies)` — it picks up `[SerializeField] private` fields and accepts Object references as `{"fileID": <instanceId>}` or `{"assetPath": "Assets/..."}`.
- For field-only prefab asset edits, use `set_prefab_property(ies)` with a verified `Assets/**/*.prefab` path. If it reports duplicate paths or components, retry only with an index from that response; use Prefab Mode for structural edits.
- Read editor state through dedicated tools (`get_selection`, `get_prefab_stage`, `get_tags`, `get_layers`, `get_build_settings`); use `execute_menu_item` before falling back to ad-hoc `execute_code`.
- Never edit `.unity`, `.prefab`, or `.asset` files with shell text tools or patches; use Unity MCP / Editor APIs for scenes, prefabs, and ScriptableObject assets.
- Save only the scene or prefab assets intentionally modified, then read back exact values.
- Prefer structured query/audit/edit tools in Core; low-frequency configuration and preview management remain in Full. Use `get_tool_capabilities` to check exposure; respect customized allowlists.
- `execute_code` refreshes by default; use skip_refresh only after verifying the intended assemblies are ready.
- In `execute_code`, null-guard every lookup and return explicit missing path/object/component messages; do not run self-healing fallback loops.
- For Unity object references, do not use `??=` for lazy rebinding; use explicit `if (field == null) field = Resolve();`.
- After edits use `prepare_editor` with the intended mode and a unique request_key; use the returned task_id with `get_task`, wait_seconds and after_revision until operation.status=ready and current_editor confirms readiness and mode, then check console errors. Honor poll_after_ms on unchanged results.
- `request_recompile` is rejected while Unity is in Play Mode. Call `exit_play_mode` first, then retry.
- On disconnect, retry the same operation status read by ID/key. Historical reload recovery or HTTP reachability alone does not establish current readiness.
- An interrupted arbitrary mutation has unknown outcome until exact object/asset readback confirms it; never automatically replay it.
- Avoid changing `Library/`, `Temp/`, `Logs/`, or `obj/`.

## Project

- Project root: `D:\Backup\桌面\MyUnityJob\UniversalVarietyStore\unity`
- Product name: `unity`

## Notes

- Re-run `Funplay > Project Skills` after changing selected skills or platforms.
<!-- /Funplay Unity MCP managed project skills -->
