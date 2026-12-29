# UniversalVarietyStore（暂定名：《巷口25点便利店》）

一款面向 Steam 平台、个人独立开发的 **2D 卡片风即时制深夜奇怪便利店模拟游戏**。
设计思路汲取自《卡片魔王：只剩个头！》的“万物卡片化、低资产高 Juice、规则涌现、构筑组合与反常识彩蛋”，并在即时制日常题材下重构为“自由整活拼装商品 ＋ 奇葩街坊与轻都市怪谈”的轻松搞笑体验。

---

## 目录结构

```text
UniversalVarietyStore/
├── AGENTS.md           # 跨设备 AI 协作总协议（新对话先读此文件）
├── README.md           # 本文件
├── .gitignore          # Unity + macOS/Windows + IDE 忽略规则
├── .gitattributes      # 跨平台换行符与二进制文件规则
├── ai/                 # AI 持久记忆（随 Git 同步的进度存档）
│   ├── STATUS.md       # 当前进度快照（断点续传）
│   ├── TASKS.md        # M0~M4 里程碑任务看板
│   ├── DECISIONS.md    # 重要设计/技术决策记录
│   ├── SESSION_LOG.md  # 简短会话日志
│   └── work_orders/    # 主控 AI 下发给 Codex CLI 的任务派单
├── docs/               # 策划与技术文档
│   ├── 00_NORTH_STAR.md
│   ├── 01_GAME_CONCEPT.md
│   ├── 02_systems/     # 系统细节文档
│   ├── 03_technical/   # Unity 架构与数据规范
│   └── reference/      # 竞品拆解与参考资料
├── raw_assets/         # 原始美术/音频/参考素材（不进入 Unity 工程）
└── unity/              # Unity 6 工程目录（自研内容统一放入 Assets/_Project/）
```

---

## 跨设备 ＋ AI 协作日常流程

### 1. 换设备开工
```bash
git pull
```
然后在新设备的 AI 对话中发送：
> 请先读取 `AGENTS.md`、`ai/STATUS.md` 和 `docs/00_NORTH_STAR.md`，了解当前进度后我们继续推进。

### 2. 当天收工
在对话结束前告诉 AI：
> 请更新 `ai/STATUS.md`、`ai/TASKS.md`、`ai/DECISIONS.md` 和 `ai/SESSION_LOG.md`，准备提交 Git。

随后提交同步：
```bash
git add .
git commit -m "docs/ai: 更新方案进度"
git push
```

---

## 后续创建 Unity 工程的正确方式

为避免 Unity Hub 报“目录非空”错误，仓库初始化阶段**暂不创建 `unity/` 文件夹**（但 `.gitignore` 已提前针对 `unity/` 配置完成）。

等进入 **M1 白盒原型开发阶段** 时：
1. 打开 Unity Hub → 点击 **New Project**（推荐 2D URP 模板）。
2. Project name 填写：`unity`。
3. Location 选择本仓库根目录：`.../UniversalVarietyStore`。
4. 创建完成后，Unity 工程将自动位于 `UniversalVarietyStore/unity/`，且所有缓存目录（`Library/`、`Temp/` 等）会自动被根目录 `.gitignore` 忽略。
