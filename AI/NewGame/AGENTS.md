# 《末日远征》项目交接与开发约定

适用于仓库里的 `AI/NewGame/`，也就是本文件所在的 Unity 工程。最近核对于 2026-12-30。**当前可试玩 V3 配装与战斗的 P0 第一阶段，V2 保留用于回归。日常直接在 Unity 里验收，默认不打包。**

## 换电脑或开新对话

1. 同步仓库后，用本目录作为 Codex 工作目录和 Unity Hub 的项目目录。应能同时看到 `Assets/`、`Packages/`、`ProjectSettings/`。所有链接都从这里出发，不依赖旧电脑的盘符、下载目录或聊天附件。
2. Unity 版本看 [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt)，当前为 **6000.3.22f1**。等资源导入和脚本编译结束，打开 [Route07_ArtCheck.unity](Assets/LastConvoy/Scenes/Route07_ArtCheck.unity)，按 Play，点击 Game 视图使其接收键盘输入。编辑态只看到底图是正常的。
3. 先看本次需求涉及的配置和脚本，再查 [README 试玩索引](README.md)。旧录像、原型、设计文档中的示例和历史任务用于对照。当前任务以策划本次明确要求为准，已实现行为以工程和实测为准。

换机时通过 Git 同步代码、资源、配置和本文。旧电脑仅保存在本地的提交，另一台电脑拉取不到。Unity 的 `Library/`、`Temp/` 和 `Logs/` 由本机生成。若从仓库上层开启会话，可直接指定「先读 AI/NewGame/AGENTS.md，再继续《末日远征》」。

## 长期协作方式

- **策划负责**玩法方向、规则取舍、数值决策与效果验收。**开发助手负责**程序、美术资源制作、接入、调试和验证。用中文说明改了什么、在哪里看、如何复现、哪些是暂定值。
- **先复用，再扩展。** 武器、怪物、地图、祭坛、车辆、装备和技能都要让策划能在 Unity 里调整。现有行为的变体优先用配置完成。新增行为时补齐必要的动作、效果、参数、编辑器校验和实测用例。
- **玩法和美术变更在 Unity Play Mode 验证。** 能复现的问题先修再测。交接时区分编译、自动测试和实际画面检查，未验证的部分明确说明。只有策划明确要求时才制作独立试玩包。
- 后续确定长期规则或更换验收入口时，同步更新这里和对应专题说明。数值平衡以配置文件为准，避免把某次试调值长期写死。

## 美术和动作基准

首次接手美术先完整阅读 [START_HERE](Reference/LastConvoy-Art/START_HERE.md)、[ART_DIRECTION](Reference/LastConvoy-Art/ART_DIRECTION.md)、[UNITY_IMPORT](Reference/LastConvoy-Art/UNITY_IMPORT.md)。查看 [美术板](Reference/LastConvoy-Art/ART_BOARD.html)、[农场全景](Reference/LastConvoy-Art/Reference/Farm.jpg)、[时装](Reference/LastConvoy-Art/Reference/Uniforms.png)、[回身](Reference/LastConvoy-Art/Reference/Turn.png)、[工头战](Reference/LastConvoy-Art/Reference/Boss.png) 和 [可操作原型](Reference/LastConvoy-Art/Prototype/Bat.html)。

| 项目 | 已确定的要求 |
| --- | --- |
| 题材与构图 | 美国末日丧尸题材的 PC 刷宝游戏。纯 2D 高俯视，美漫卡通粗深色轮廓、明快色块。保留双黄线、07 路牌、黄色信使和接应皮卡的识别性。 |
| 战斗镜头 | 正交 16∶9，逻辑画面 1280 × 720，每世界单位 32 逻辑像素，视野 40 × 22.5，Orthographic Size 11.25。主角头顶到靴底约 40 逻辑像素。大地图移动镜头时保持比例。 |
| 人物动作 | 沿用自研 22 通道分层换装和共享动作数据。八向移动与八向瞄准独立。验收跑射、突然反瞄、双持、双手斧、换弹和闪避，重点看脚底锚点、握把、枪口、遮挡和命中时机。 |
| 资源接入 | 运行资源在 [Assets/LastConvoy](Assets/LastConvoy/)，原美术包保留在 [Reference](Reference/LastConvoy-Art/)。保留既有 GUID 和引用，新资源连同 `.meta` 入库。不要把参考包再次整套导入。二倍图可按对应管线使用 64 PPU。 |

## 玩法方向与当前进度

- **步战**默认手动攻击，Tab 可切自动。常规枪械需要可辨认的实体弹丸、飞行和命中反馈。保留特殊武器的专属表现。R 或空仓换弹，角色有换弹动作和头顶进度条。外观混搭与战斗配装分开。
- **主线与终局**沿用主线方案 A、终局方案 B 的分工。终局目标是在区域地图上选择城市、农村、森林、荒漠等目的地，进入随机副本自由探索，击败区域首领后撤离。目前以农场验证，小、中、大三档可配，默认中型。完整主线和多区域终局选图尚未接入。方案 A 的详细流程在现有资料中未写明，扩展时由策划确认。
- **农场与祭坛**可直接挑战工头，取得金色中继芯片后回皮卡撤离。中继芯片是任务物品，与配装用的战术芯片分开。祭坛为可选事件，站圈激活，有限波次出怪，清完该祭坛剩余敌人后结束，本局不重复触发。
- **公路战**独立运行。车辆巡航、变道，炮塔独立瞄准，两侧持续形成密集尸群。追求机枪扫射大片敌人的手感，同时保持运动清楚。调速时分开检查步战追击速度、公路追击速度、车速和步态播放速度。涂装、轮胎、装甲、撞角、发动机和主武器可换，实战使用装配结果。

## 装备与技能的版本边界

V2 界面沿用 [第二版原稿](Review/Loadout/Loadout-v2.svg) 和 [交互原型](Review/Loadout/Loadout-v2.html)。同件装备的通用孔互通，辅助按技能标签匹配。技能所在装备与使用的武器可以不同。穿甲连射可装在战靴上，换近战时挂起，换回实弹枪后恢复。试装预览、编辑器与战斗应共用计算结果。

| 对照项 | V2 回归样例 | [V3 设计目标](equipment_skill_framework_v3.md) |
| --- | --- | --- |
| 初始搭配 | 10 个装备位，示例 24 孔、9 枚已装芯片，170 / 180 W。蜘蛛塔与滑铲为固有技能。 | 教学搭配 105 / 120 W。基础攻击和翻滚兜底，滑铲与部署技能通过实例获得。 |
| 供电与触发 | 单部位优先、末端断电。压制扫射、引导触发和强酸毒瓶需同件，成功开火才触发。 | 逐项解释需求、占用、上限及停用原因。支持部位排序、实例绑定、触发归属和战斗能量。 |
| 换装与长期进度 | 农场内可暂停试装，人物和车辆搭配仅保留本次 Play。策划保存的 JSON 是项目配置。 | 营地改装，正式远征只读，玩家实例单独存档。掉装、能力回收、货单、保底、工坊及职业成长按阶段接入。 |

做 V3 时先看 [第 13 节工程差异和交付顺序](equipment_skill_framework_v3.md#delivery) 与 [第 14 节验收用例](equipment_skill_framework_v3.md#tests)。V3 使用独立的 [Circuits.json](Assets/LastConvoy/Resources/Tactics/Circuits.json)。三套流派与供电教学已接入靶场，带方案进入农场后配装只读。当前方案只保留到本次 Play 结束，首次撤离奖励与存档属于 P0 第二阶段。旧美术包中的早期玩法描述、[V2 设计原稿](equipment_skill_framework_v2.md) 和 [早期刷宝提案](Review/Route07Loot/Design.md) 留作历史参考。

## Unity 调参和验收速查

**[F8 技能编排](Tools/Circuits.md#sequence)**　开场按 F8，N 轮换六组示例，I 编辑，F4 试射。原方案在配装页按 Tab 后可逐部位开启编排。普通孔位维持 V3 实例绑定规则，编排顺序独立保存到本次 Play。每段一个主动，最多三段，增幅只作用于本段。命中与落地可携带下一段，不由持续伤害再触发。环境互动暂缓。配置在 [Circuits.json](Assets/LastConvoy/Resources/Tactics/Circuits.json)，用 **Tools → Last Convoy → 检查 V3 芯片与编排** 校验。原四套方案保留回归。

**[V3 配装与战斗](Tools/Circuits.md)**　在开场按 F4 进入流派靶场，1 / 2 / 3 试暴击投瓶、电弧阵地、血刃震地，4 试供电教学。I 或 F7 打开配装，F4 应用并试射。靶场内按 Enter 带当前配装进入农场。

下表菜单都在 **Tools → Last Convoy**。F1 返回开场。测试按当前默认配置列出，改过快捷键时以游戏内显示为准。

| 菜单与配置 | 最短验收路径 |
| --- | --- |
| [武器配置](Tools/AnimationPipeline.md) · [Gear.json](Assets/LastConvoy/Resources/ConvoyLayers/Gear.json) | F3 训练，左 Shift + F4 进入旧实弹靶场，C 换外观。未应用战术配装时 E 换枪，旧靶场 Q 轮换。 |
| [怪物配置](Tools/EnemyProfiles.md) · [Enemies.json](Assets/LastConvoy/Resources/Enemies.json) | F2 训练，V 查看。先区分训练与围猎模板，再核对速度、伤害和攻击前摇。 |
| [地图配置](Tools/FarmMaps.md) · [FarmMaps.json](Assets/LastConvoy/Resources/FarmMaps.json) | 中型、预览种子 707，点「按预览重新开局」，M 看地图。皮卡左下祭坛默认站圈 3 秒，4 波后停刷，清场显示绿勾。 |
| [战术配装配置（V2）](Tools/TacticalLoadout.md) · [Loadout.json](Assets/LastConvoy/Resources/Tactics/Loadout.json) | 开场按左 Shift + I 试装，Tab 总览。战靴加极速会到 185 / 180 W，换 240 W 核心后恢复。F4 试射，按住 Q 验证自动投瓶，X 换枪。 |
| 公路战配置 · [Highway.json](Assets/LastConvoy/Resources/Highway.json) | F5 开战，A / D 变道，W / S 加减速，鼠标瞄准并扫射。 |
| [车辆改装配置](Tools/Vehicles.md) · [Vehicles.json](Assets/LastConvoy/Resources/Vehicles.json) | F6 试装，1 / 2 / 3 比较三套预设。Esc 取消并回原局，Enter 应用并从起点发车。 |

代码入口在 [Runtime](Assets/LastConvoy/Runtime/) 和 [Editor](Assets/LastConvoy/Editor/)。可用 **Check Route 07** 检查资源和场景，用 [FarmPlayCheck](Assets/LastConvoy/Editor/FarmPlayCheck.cs) 做 Unity Play Mode 回归。[CheckCompile.ps1](Tools/CheckCompile.ps1) 只验证编译，换电脑后可用 `-Editor` 指向本机 Unity 的 Editor 目录。
