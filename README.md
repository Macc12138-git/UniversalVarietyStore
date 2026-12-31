# UniversalVarietyStore（项目已转型立项：末日卡片聚落与连线产线经营）

一款面向 Steam 平台、个人独立开发的 **2D 卡片风末日聚落经营与危机拦截游戏**。
> 本仓库原为《巷口25点便利店》原型（旧便利店方案已按 `[D018]` 正式归档替代，保留现有 Unity 6 URP 卡片物理 Juice 底座并开启新立项）。

核心体验结合了：
- **《堆叠大陆》式无手牌实体卡开包**：桌面边缘撕开补给/探索包，物理弹跳爆卡（只出矿脉、蓝图、人员、引子与危机，不直接爆高阶成品）；
- **《明日方舟》式慢动作方格部署**：抓卡触发慢动作与方格高亮，松手一步落格（矿脉、建筑、人员）；
- **有限长度连线抛物线产线**：机器输出端口拉出有限长度流光线，成品沿抛物线飞入下游机器，支撑常规军工＋魔物奇物反应釜双轨制造；
- **以人为本的恶意卡牌倒计时与追击**：无防御塔；倒计时内主动配装集结硬碰，或放怪入城借建筑格局拆散敌阵后拖兵追击；受损产线可自由选「修复」或「拆解」。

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
│   ├── TASKS.md        # 新立项 M0~M4 里程碑任务看板
│   ├── DECISIONS.md    # 重要设计/技术决策记录（含 [D018] 转型决策）
│   ├── SESSION_LOG.md  # 简短会话日志
│   └── work_orders/    # 主控 AI 下发给 Codex CLI 的任务派单
├── docs/               # 新立项策划与技术文档
│   ├── 00_NORTH_STAR.md
│   ├── 01_GAME_CONCEPT.md
│   ├── 02_systems/     # 00世界观美术 / 01开包部署产线 / 02恶意卡追击 / 03科技与终局
│   ├── 03_technical/   # Unity 6 URP 架构与重构说明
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
