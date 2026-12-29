# 任务派单模板（WO-XXX）

> 每次由主控 AI 编写并下发给 Codex CLI 执行。Codex 严格按本单边界改动，不得修改 `docs/` 或 `ai/` 下的记忆文件。

- **单号**：`WO-XXX`
- **所属里程碑**：`M1 / M2 / ...`
- **参考文档**：（列出本单必须遵守的 `docs/` 路径）

## 1. 本次任务目标
（用 2~3 句话说明唯一清晰目标）

## 2. 允许修改/新建的文件范围
- `unity/Assets/_Project/...`

## 3. 明确禁止事项
- 不得修改 `docs/`、`ai/`、`AGENTS.md`
- 不得超出本单范围提前实现后续里程碑功能

## 4. 验收标准（DoD）
- [ ] Unity 6 (`6000.3.19f1`) 零编译错误、零废弃 API 警告（使用新 Input System 与 `linearVelocity` 等 Unity 6 API）
- [ ] 如涉及场景/数据配置，已提供 `Tools/UniversalVarietyStore/...` 一键生成工具
- [ ] 输出清晰的变更文件清单与测试步骤供主控 AI 审查
