# 01｜Unity 6 (2D URP) 技术架构与工程规范

> 原则：**个人独立开发极简实用主义**。
> 用数据驱动（ScriptableObject ＋ 位运算标签）和接口解耦（`IInteractable`）保证后续扩展几十种商品与怪客不烂尾，绝不引入过度复杂的重型框架。

---

## 一、引擎版本与初始工程设置

- **引擎版本**：`Unity 6 (6000.x LTS)`
- **创建模板**：`Universal 2D (2D URP)`
- **工程路径**：`UniversalVarietyStore/unity/`（Unity Hub 创建时 Project Name 填 `unity`，Location 选仓库根目录）
- **必调 Project Settings（建好工程第一时间检查）**：
  1. `Edit → Project Settings → Editor`：
     - `Asset Serialization Mode` = **Force Text**（文本序列化，Git 合并干净）
     - `Version Control Mode` = **Visible Meta Files**
  2. `Edit → Project Settings → Player → Active Input Handling`：使用 **Input System Package (New)**（原生管理键鼠，后续扩展手柄无缝兼容）。
  3. 2D 物理重力：`Edit → Project Settings → Physics 2D → Gravity` 设为 **`(0, 0)`**（俯视角游戏不需要向下重力；物品抛掷高度用逻辑高度轴 `HeightZ` 模拟）。

---

## 二、Unity 资产目录结构规范

所有自研内容统一收拢在 `Assets/_Project/` 下，与未来引入的第三方插件彻底隔离：

```text
unity/Assets/
├── _Project/
│   ├── Art/
│   │   ├── Sprites/          # 卡片贴图、占位方块、胶带、气泡框
│   │   ├── Materials/        # 2D URP 发光/描边材质
│   │   └── Fonts/            # 中文字体（TMP Font Asset，确保白盒汉字不乱码）
│   ├── Audio/
│   │   ├── SFX/              # 抓放、微波炉叮、胶带刺啦、尖叫鸡、金币声
│   │   └── BGM/
│   ├── Data/                 # ScriptableObject 配置资源（策划数据全放这）
│   │   ├── Items/            # 饭团.asset、冰可乐.asset、尖叫鸡.asset...
│   │   ├── Customers/        # 程序员.asset、幽灵.asset、博主.asset...
│   │   └── Config/           # 全局手感参数（移速、抛掷力度、顿帧时长）
│   ├── Prefabs/
│   │   ├── Player.prefab
│   │   ├── ItemCard.prefab
│   │   ├── CustomerCard.prefab
│   │   ├── Appliances/       # Shelf, Microwave, TapeTable
│   │   └── UI/               # SpeechBubble, DemandBadge, FloatingText
│   ├── Scenes/
│   │   └── Main_Shop.unity   # M1 单屏便利店主场景
│   └── Scripts/
│       ├── Core/             # ItemTag 位标志枚举、GameEvents、MoneyManager
│       ├── Player/           # PlayerController、MouseInteractor、HoldSlot
│       ├── Items/            # ItemDataSO、ItemCard、ItemCombiner
│       ├── Appliances/       # IInteractable、Shelf、Microwave、TapeTable
│       ├── Customers/        # CustomerDataSO、CustomerAgent、CustomerSpawner
│       ├── Juice/            # CardJuiceAnimator、ThrowPhysics25D、HitstopManager
│       └── UI/               # SpeechBubbleView、HUDController
└── Plugins/                  # 第三方工具（如后续需要 DOTween 等）
```

---

## 三、核心代码架构设计（M1 骨架）

### 1. 用位运算 `[Flags]` 驱动“生活属性标签”（极简、零 Bug）

```csharp
[System.Flags]
public enum ItemTag
{
    None   = 0,
    Hot    = 1 << 0, // 【热】
    Cold   = 1 << 1, // 【冷】
    Sweet  = 1 << 2, // 【甜/香】（M2 启用）
    Weird  = 1 << 3, // 【怪/冲】（M2 启用）
    Bright = 1 << 4, // 【亮】
    Loud   = 1 << 5, // 【响】
    Burnt  = 1 << 6, // 【糊了】变异态
}
```

这套设计带来极高开发效率：
- **胶带合并两件商品**：`mergedTags = itemA.Tags | itemB.Tags;`
- **微波炉加热替换冷热**：`tags = (tags & ~ItemTag.Cold) | ItemTag.Hot;`
- **判定顾客需求是否完全满足**：`bool isPerfect = (item.Tags & requiredTags) == requiredTags;`
- **判定是否部分满足**：`bool isPartial = (item.Tags & requiredTags) != ItemTag.None;`

### 2. 数据与实例分离（方便扩展到 40 种商品）

- **`ItemDataSO`（静态配置，ScriptableObject）**：
  - `string itemId`、`string displayName`、`ItemTag baseTags`、`Color placeholderColor`、`Sprite icon`、`bool explodesInMicrowave`、`bool triggersSoundOnLand`。
- **`ItemCard`（场景运行时物体，MonoBehaviour）**：
  - 持有当前动态状态：`ItemTag currentTags`、`string currentName`、`bool isCombined`、`List<ItemDataSO> sourceItems`、`bool isHeld`。
  - 挂接轻量 `Point Light 2D`（当包含 `ItemTag.Bright` 时自动开启照明，天然适配 M2 停电夜！）。

### 3. 统一交互接口 `IInteractable`（彻底解耦主角代码）

玩家脚本 `MouseInteractor` 不关心面前是货架、微波炉、胶带台还是顾客，只面向接口调用：

```csharp
public interface IInteractable
{
    Transform Transform { get; }
    string GetPrompt(ItemCard heldItem);              // 返回高亮提示文案
    bool CanInteract(ItemCard heldItem);              // 是否允许左键交互
    void OnPrimaryInteract(PlayerInteractor player);  // 左键交互
    void OnSecondaryInteract(PlayerInteractor player);// 右键触发（如空手捏尖叫鸡）
}
```

### 4. 2.5D 俯视角抛掷与弹性 Juice 组件

俯视角没有 Y 轴重力，因此为 `ItemCard` 独立设计 `ThrowPhysics25D`：
- 根节点负责平面移动（`Rigidbody2D` 或手动速度衰减＋墙壁反弹）；
- 子节点 `VisualRoot` 负责视觉表现：
  - `localPosition.y` 根据逻辑高度 `heightZ` 抬高（模拟抛物线，落地时 `heightZ = 0` 并反弹减速）；
  - `Shadow` 子节点始终贴在根节点脚底，随 `heightZ` 轻微缩放透明度，立体感瞬间拉满；
  - `CardJuiceAnimator` 负责所有卡片（主角、商品、顾客）通用的**行走摇摆、抓取弹性缩放、受击抖动**。

### 5. 顾客轻量状态机（`CustomerAgent`）

不写复杂行为树，M1 直接用 5 状态枚举即可极其稳定地跑通：
- `Entering`（推门走向货架点）
- `Waiting`（站定冒需求气泡，等待交付）
- `Sleeping`（仅程序员：定时打瞌睡，被声波或物品砸中立刻切回 `Waiting`）
- `Reacting`（收到商品后的 1.2 秒表情/蹦跳/吐槽演出）
- `Leaving`（走向门口并销毁）

---

## 四、2D URP 深夜氛围预留（M1 零成本打底）

在 `Main_Shop.unity` 中从第一天就配置：
- 1 个 `Global Light 2D`（强度 `0.85`，略带暖色调，窗外区域可偏蓝紫冷色）；
- 荧光棒预制体自带 1 个低消耗 `Point Light 2D`（随 `ItemTag.Bright` 自动开关）；
- 这样等到 M2 做**“暴雨停电夜”**时，只需把 `Global Light 2D` 强度平滑降到 `0.15`，全店停电暗角＋发光奇物照明的效果就会自动成立，无需重构任何光照代码。
