# 打猎机台 · Hunting Cabinet

固定机台式光枪打猎游戏，用鼠标瞄准。七张地图各有独立机制：从林间猎场、兽群迁徙，到横风远狙、飞鸟预判、夜猎反光和沼泽惊群。

- **在线试玩（WebGL）**：https://gxggqm.itch.io/hunting-cabinet
- 引擎：Tuanjie 2022.3.62t7（Unity 兼容）

![森林猎场](Assets/Resources/MapThumbs/forest.png)
![峡谷远狙](Assets/Resources/MapThumbs/canyon.png)
![夜猎林场](Assets/Resources/MapThumbs/nighthunt.png)

## 玩法

- 机台固定在台面上：鼠标控制左右转向与俯仰，不能自由走动。
- 每局按阶段推进：在限时内击倒指定数量的猎物，达标进入下一阶段，超时回合结束。
- 命中、击杀、连击都会加分；每局随机一个附加挑战（爆头 / 连击 / 不脱靶 / 双杀）。
- 每张地图按分数评 1~3 星，总星数解锁后续地图；最好成绩与星级存在本地（PlayerPrefs）。

## 七张地图

| 地图 | 解锁 | 核心机制 |
| --- | --- | --- |
| 森林猎场 | 0 星 | 基础玩法。鹿、野猪、猫头鹰、野兔，安静的林间猎场 |
| 动物大迁徙 | 2 星 | 兽群从场地一侧成排横穿，目标密集，连续射击 |
| 雪原猎场 | 3 星 | 冷调雪面、更近的雾；第 2 阶段起风雪收紧视野，猎物留脚印 |
| 峡谷远狙 | 3 星 | 目标 85~175 米，横风会把子弹吹偏；弹着点标记随距离移动，远射加分 |
| 鹰击长空 | 5 星 | 全场只有飞鸟；逐阶段提速并加大蛇形机动，必须打提前量 |
| 夜猎林场 | 5 星 | 几乎无环境光，靠眼睛反光找目标，机台带随枪光柱；一枪毙命加分 |
| 沼泽急猎 | 5 星 | 浓雾近距；打空会惊动整片滩涂，猎物四散数秒后才回来 |

## 操作

| 操作 | 按键 |
| --- | --- |
| 瞄准 | 移动鼠标 |
| 射击 | 鼠标左键 |
| 装填 | R |
| 开镜 / 退镜 | F |
| 释放光标（调试） | Esc |

## 工程结构

```
Assets/
  Scripts/
    Controls/   输入抽象（IShootInput / 鼠标实现）
    Gameplay/   枪械、猎物、生成器、命中反馈，以及各图专属系统
    Game/       回合流程、地图目录与进度存档
    UI/         HUD、选图界面、机台校准
  Editor/       HuntingGroundBuilder：一键生成各张地图场景
  Scenes/       MapSelect / 七张地图 / 试枪靶场
  Resources/MapThumbs/  选图卡缩略图
```

### 场景生成

地图场景由 `Assets/Editor/HuntingGroundBuilder.cs` 生成，菜单：

- `Tools/Shoot/搭建打猎场景（森林 / 大迁徙 / 雪原 / 峡谷远狙 / 鹰击长空 / 夜猎 / 沼泽急猎）`
- `Tools/Shoot/搭建地图选择界面`
- `Tools/Shoot/搭建试枪靶场`

启动场景是 `Assets/Scenes/MapSelect.scene`。

### 构建 WebGL

菜单 `Tools/Shoot/构建 WebGL`，或命令行：

```bash
tuanjie build --target WebGL -o Build/WebGL \
  --execute-method Shoot.EditorTools.BuildScript.BuildWebGL
```

WebGL 压缩设为 Disabled（itch.io 不会为 `.gz` 附加 Content-Encoding）。

## 素材与授权

第三方素材（动物/飞鸟模型、音效、植被低模等）来源与署名见 [CREDITS.md](CREDITS.md)。各素材授权不同，**再分发前请自行核对对应条款**。

仓库使用 Git LFS 托管音频、贴图与模型（见 [.gitattributes](.gitattributes)），克隆后需安装 Git LFS：

```bash
git lfs install
git clone https://github.com/gaoxiaogang/hunting-cabinet.git
```
