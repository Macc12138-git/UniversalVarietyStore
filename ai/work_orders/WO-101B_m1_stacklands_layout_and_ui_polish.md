# WO-101B｜新立项 M1 桌面布局重构（《堆叠大陆》大桌面）与白盒 UI/美术质感升级

> **所属里程碑**：`新立项 M1 核心玩法白盒原型`（紧接 `WO-101` 实机视觉验收反馈整改）
> **必读参考文档**：`AGENTS.md`、`docs/00_NORTH_STAR.md`、`docs/02_systems/00_art_and_world.md`、`docs/02_systems/01_cards_deploy_and_production.md`

---

## 1. 必须解决的 3 个实机验收问题

1. **改掉“僵硬三栏牢笼”布局，还原《堆叠大陆》式整块开阔大桌面**：
   - 删除左/中/右三个竖条框分割，改为 **顶部紧凑《堆叠大陆》卡包商店与状态横栏 ＋ 下方一整块连续开阔的废土战术大桌面**；
   - 取消右侧常驻巨大空红框，改为右上角紧凑「威胁徽章」（`威胁：暂无`），把宽敞的桌面左右与底边空间彻底释放出来供卡包撕开散落与后续战利品爆落。
2. **放大方格尺寸与桌面落卡空间（解决“格子太小、没地方掉卡”）**：
   - 相机缩放拉舒展：`orthographicSize = 7.2f`（动态适配宽屏 `Mathf.Max(7.2f, 13.4f / aspect)`）；
   - `WastelandGridBoard` 方格 `Pitch` 从 `1.48f` 放大至 **`1.92f`**（格子底板 `1.80 × 1.80`），位于桌面偏中位置，四周留下宽阔桌面空地（左侧 `x: -11.8 ~ -6.4`、右侧 `x: +6.4 ~ +11.8`）；
   - 卡片 `TabletopEntityCard` 尺寸设为 `1.36 × 1.70`，`GridEntity` 设为 `1.52 × 1.52`，宽松落在 `1.80 × 1.80` 方格内，周围保留连线留白。
   - 购买卡包时，新卡包从顶部卡包槽位置附近**抛物线飞落到左侧宽阔桌面空地**；卡包撕开时 4 张卡按扇形宽松弹跳散开（间距拉大，并在桌面边界内自动防重叠推挤），不会挤出边界或盖到中央网格上。
3. **全面升级白盒美术与 UI 质感（告别脏灰方块与模糊拉伸边框）**：
   - 新增 `WastelandArtSetSO`（`Assets/_Project/Data/Config/WastelandArtSet.asset`），由工具在 `Assets/_Project/Art/Sprites/Wasteland/` 下程序化生成高分辨率锐利 PNG（带 **9-Slice `spriteBorder`**，并在 `SpriteRenderer.drawMode = SpriteDrawMode.Sliced` / `Image.type = Image.Type.Sliced` 下使用，**严禁非均匀拉伸细边框导致模糊**）：
     - `TableMat9Slice.png`（`128×128`，带清晰圆角与边线）、`CardBody9Slice.png`（`128×128`，圆角米白纸卡底 `#F3ECE0` ＋ 深墨描边 `#241D18`）、`CardHeader9Slice.png`（`128×64`，圆角顶部色带）、`Frame9Slice.png`（`128×128`，锐利 3px 空心高亮框）；
     - **7 个高对比抗锯齿几何剪影图标 PNG（`128×128` 白色透明底，支持染色）**：`Icon_Warehouse`、`Icon_Mine`、`Icon_Furnace`、`Icon_Armory`、`Icon_Survivor`、`Icon_Scrap`、`Icon_Pack`。
   - **三段式耐看桌面卡片结构**：
     - 顶部彩色分类头带（矿脉 `#6E7F8D` / 熔炉 `#D9653B` / 军械台 `#4889B5` / 幸存者 `#4B9B74` / 核心仓库 `#DF9F35` / 废铁 `#BC8256` / 补给包 `#DFA33A`）＋ 中央锐利剪影图标 ＋ 底部高分辨率清晰中文标题（`fontSize = 72`，合理 `characterSize`，零糊字、零线文字压线）。
   - **顶部《堆叠大陆》风格横栏（`TopBar`，高度 `104`）**：
     - 深炭木底座 `#1B1714` ＋ 底缘 `2px` 暖铜分割线 `#5C4B3B`；
     - 左侧为圆角资源胶囊（`废土币`、`废铁`、`已部署`、`时间状态`）；
     - 右侧为**迷你卡包造型按钮**（带图标与`补给包 10币`角标），点击购买时卡包从顶部向桌面飞落；下方不堆杂乱长文案，仅在角落或胶囊内保持简洁。

---

## 2. 允许修改 / 新建的文件范围

仅限 `unity/Assets/_Project/` 内 `Wasteland` 相关文件与美术配置：
- **新建**：
  - `Scripts/Wasteland/WastelandArtSetSO.cs`（集中引用 `Art/Sprites/Wasteland/*.png` 九宫格贴图与 7 个剪影图标，提供按 `CardKind` 返回对应图标与分类色的方法）
- **修改升级**：
  - `Scripts/Wasteland/GridEntity.cs`：适配三段式视觉结构（`header` 色带、`icon` 图标、`label` 高清标题）与新 `1.52 × 1.52` 占比
  - `Scripts/Wasteland/TabletopEntityCard.cs`：适配三段式视觉结构（含图标与头带）、开包宽裕散开扇面与桌面边界限制（确保散落卡牌留在左侧空旷桌面不压网格、不出界）
  - `Scripts/Wasteland/TabletopCardPack.cs`：适配卡包封条/图标视觉，支持从顶部买包位置抛物线飞落到左桌面落点
  - `Scripts/Wasteland/WastelandGridBoard.cs`：放大 `Pitch = 1.92f`，`Frame` 使用 `SpriteDrawMode.Sliced` 锐利 9-slice 边框
  - `Scripts/Wasteland/TabletopDragController.cs`：买包落点分布在左侧宽阔桌面空地（多包循环错开不叠死）
  - `Scripts/Wasteland/WastelandTimeController.cs`：同步更新相机缩放公式 `Mathf.Max(7.2f, 13.4f / aspect)`
  - `Scripts/Wasteland/WastelandHudController.cs`：适配新版简洁资源胶囊与卡包按钮刷新逻辑
  - `Scripts/Wasteland/Editor/WastelandSceneSetupTool.cs`：生成高分辨率 9-slice Sprite（写入 `TextureImporter.spriteBorder`）与 7 个干净剪影图标 PNG、落盘 `WastelandArtSet.asset`、重建/更新 `Prefabs/Wasteland/*.prefab` 与 `Main_Wasteland.unity`

---

## 3. 明确禁止事项

- 严禁修改 `docs/`、`ai/`、`AGENTS.md`、`README.md`
- 严禁破坏旧 `Main_Shop.unity` 及原有便利店脚本
- 严禁使用模糊拉伸的普通 `SpriteRenderer` 充当不同长宽比边框（必须用设置好 `spriteBorder` 的 `Sliced` 模式）
- 严禁在卡片上只放光秃秃色块而无图标/排版层次
- 严禁使用废弃 API

---

## 4. 验收标准（DoD）

- [ ] Unity 6 (`6000.3.19f1`) 零报错、零警告编译通过
- [ ] `WastelandArtSet.asset`、`Art/Sprites/Wasteland/*.png`、`Prefabs/Wasteland/*.prefab` 与 `Main_Wasteland.unity` 更新后在 Game View (`16:9` 与 `2340×1080`) 下呈现整块开阔大桌面＋顶部《堆叠大陆》风格横栏＋大尺寸清晰格子＋高质感三段式带图标白盒卡片
- [ ] 汇报变更清单与编译结果，交由主控 AI 通过 MCP 在 Unity 中生成场景、截图目检并汇报实机画面
