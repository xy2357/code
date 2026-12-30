# 末日远征 · 07 号公路

**F8 技能编排试验**　在 Unity 打开 [Route07_ArtCheck.unity](Assets/LastConvoy/Scenes/Route07_ArtCheck.unity)，Play 后按 **F8**。瞄准前排中间的靶，左键点射。按 **N** 对比三弹一瓶与一弹三瓶，再试榴弹落地震地、炮塔投瓶和重斧连电。按 **I** 自己编排，拖动「多重投射」跨过「暴击触发」，按 **F4** 应用。[六组示例与自定义步骤](Tools/Circuits.md#sequence)

**换电脑或开新对话，先读 [项目交接与开发约定](AGENTS.md)。** 里面记录了协作分工、美术与镜头基准、当前可玩内容、配置入口，以及 Unity 配装 V2 和 [V3 设计稿](equipment_skill_framework_v3.md) 的差异。日常在 Unity 里验收，默认不打包。

**V3 配装与战斗 · P0 第一阶段**　在 Unity 6000.3.22f1 打开 [Route07_ArtCheck.unity](Assets/LastConvoy/Scenes/Route07_ArtCheck.unity)，按 Play，点「F4 流派靶场」或聚焦 Game 视图按 **F4**。**1** 暴击投瓶，**2** 电弧阵地，**3** 血刃震地，**4** 供电教学。**I / F7** 改配装，**F4** 应用并试射。进入靶场后按 **Enter** 可带当前配装进农场。详见 [V3 试玩与复测](Tools/Circuits.md) · [V3 设计](equipment_skill_framework_v3.md) · [芯片和预设配置](Assets/LastConvoy/Resources/Tactics/Circuits.json)。

**原型兼容入口**　从开场按 **左 Shift + I** 可进入 V2 配装。旧实弹靶场使用 **左 Shift + F4**。V3 的 **1–4** 只在流派靶场切方案，外观换装内仍切衣装。

**角色战术配装 V2**　打开 [Route07_ArtCheck.unity](Assets/LastConvoy/Scenes/Route07_ArtCheck.unity)，Play 后按 **左 Shift + I**。点击装备并用左右箭头换件，拖动芯片，按 **Tab** 查看全部插槽。**F4** 应用并试射，**Enter** 应用并返回。应用后用 **右键** 发射榴弹，按住 **Q** 扫射并引导毒瓶，**E** 部署蜘蛛塔，**空格** 滑铲，**X** 换枪。原来的 **C** 仍是外观换装。编辑入口为 **Tools → Last Convoy → 战术配装配置**。[试装与配置指南](Tools/TacticalLoadout.md) · [20 秒 Unity 实机演示](Review/Loadout/Unity-Loadout.mp4) · [战靴详情](Review/Loadout/Unity-Loadout.png) · [全部插槽](Review/Loadout/Unity-Slots.png)

**车辆改装**　在开场或公路战中按 **F6**。用 **1 / 2 / 3** 试原厂出行、疾速突袭、钢铁堡垒，方向键换件，拖动车身旋转预览。按 **Enter** 用这套搭配从起点出发，**Esc** 取消。选 **Tools → Last Convoy → 车辆改装配置** 可编辑预设、零件和挂点。[21 秒实机演示](Review/Garage.mp4) · [双联机枪](Review/Garage.png) · [钢铁堡垒](Review/Garage-Heavy.png) · [配置与验收说明](Tools/Vehicles.md)

**公路战试玩**　在 Unity 打开 [Route07_ArtCheck.unity](Assets/LastConvoy/Scenes/Route07_ArtCheck.unity)，按 Play 后点「F5 公路战」或聚焦 Game 视图按 **F5**。07 号皮卡自动巡航，**A / D** 变道，**W / S** 加减速，松开恢复巡航。鼠标控制独立炮塔，按住左键扫射。**R** 换弹，打空自动装填。**Tab** 可切换自动瞄准射击，按住左键随时手动接管。**F** 暂停，**H** 隐藏界面，**T** 慢放，**F1** 返回开场。结算后按 **Enter** 按当前参数再跑一次。[Unity 实机录像](Review/Highway-Horde.mp4) · [战斗截图](Review/Highway-Horde.png)

**公路战调参**　打开 **Tools → Last Convoy → 公路战配置**。下列数值以原厂搭配为准。默认目标 900 米，巡航 11.5 米/秒，约 78 秒。按住 W 可加速到 16 米/秒，全程约 56 秒。公路怪物的基础追击速度为 4 米/秒。每批从左右各出 9 只，场上最多 88 只。「巡航出怪间隔」乘以巡航速度即为两批的路程间距，默认 11.5 米。加速也会缩短出怪时间间隔。通关距离填 **0** 为无尽模式。车载机枪每秒 15 发，弹匣 105 发。击杀后子弹可继续穿透 2 次，未击杀时停止，填 0 关闭穿透。撞怪损失耐久，连续碰撞有 0.75 秒保护，耐久耗尽即失败。机枪击杀和碰撞分开统计。可改路宽、车速、耐久、机枪弹道和出怪参数。Play 中点「按草稿重开公路战」可直接试调，点「校验并保存」写入 [Highway.json](Assets/LastConvoy/Resources/Highway.json)。重新按 F5 读取已保存参数。公路战为独立入口，使用怪物配置中的围猎模板，未接入农场撤离或主线。

**随机农场试玩**　在 Unity 打开 [Route07_ArtCheck.unity](Assets/LastConvoy/Scenes/Route07_ArtCheck.unity) 并按 Play。开场选小型、中型或大型，按 **Enter** 或直接移动开始。默认中型。按 **M** 暂停查看路线、种子、补给和目标，再按 **M** 或 **Esc** 返回。击败工头，拾取金色芯片，回到出生地附近的皮卡撤离。按 **F1** 回到开场可换规模重开。

**尸潮祭坛**　在地图配置中选中型、预览种子 707，Play 中点「按预览重新开局」。去皮卡左下方的牛头骨祭坛，站在金圈里 3 秒即可激活。每座默认 4 波，每波最多 3 只。最后一波出完后停止刷怪，按 **M** 找剩余怪物。清场后祭坛显示绿勾，本局不会再次触发。[站圈与刷怪规则](Tools/FarmMaps.md#尸潮祭坛)

**地图调参**　打开 **Tools → Last Convoy → 地图配置**。在 Play 模式用「按预览重新开局」立即试玩当前草稿。可修改各档规模、怪群、补给和杂物，锁定种子后能重复验收同一张图。[配置及验收方法](Tools/FarmMaps.md) · [中型农场实机画面](Review/Farm-Medium-707.png)

**当前 Unity 工程**　默认手动攻击。按住鼠标左键开火，按 **Tab** 切换自动攻击。按 **R** 或打空弹匣后，角色头顶的黄色进度条会显示换弹进度。下方 Windows 包与录像属于此前的实弹验收版本。

**策划调参**　在 Unity 打开 **Tools → Last Convoy → 武器配置**。选中原型后点「复制为新武器」，修改名称和数值，点「加入 F4 靶场」和「校验并保存」。进入 Play 后按 **左 Shift + F4**，松开后按 **Q** 验收。[武器配置与实测示例](Tools/AnimationPipeline.md)

**怪物调参**　在 Unity 打开 **Tools → Last Convoy → 怪物配置**。选中怪物后点击「复制为训练变体」，改数值并「校验并保存」。进入 Play 后按 **F2**、**V** 查看怪物生命与单次伤害。验收后退出 Play，点「用于围猎」并保存。[怪物配置与参数说明](Tools/EnemyProfiles.md)

**实弹靶场试玩版**　[三枪并排动图](Review/Rounds/Compare.gif) · [Unity 实机录像](Review/Rounds/Rounds.mp4) · [试射参数与测试](Review/Rounds/Checks.md)

按 **左 Shift + F4** 直接进入实弹靶场，**Q** 或点击顶部枪名切换双持手枪、荒原长枪、破门双管和原版电弧线圈枪。靶场默认手动射击，**Tab** 可开启自动攻击，**T** 慢放，**F** 定格。**回车** 带当前装备进入围猎。站位固定的靶子只在靶场出现。三把实弹枪在围猎和训练中同样生效。

**上一轮动作验收**　双持手枪、双手消防斧、战术翻滚。沿用现有美术、共享骨架和世界相机。

## 从这里开始

- **上一版 Windows x64 试玩**　双击 [LastConvoy.exe](Builds/Rounds/LastConvoy.exe)。如果拿到的是独立试玩压缩包，先完整解压，保留同目录的 LastConvoy_Data、MonoBleedingEdge、D3D12 和 DLL。玩游戏无需安装 Unity 编辑器。
- **Unity 工程**　用 Unity Hub 添加包含本文件的根目录，选择 **6000.3.22f1**。打开 [Route07_ArtCheck.unity](Assets/LastConvoy/Scenes/Route07_ArtCheck.unity) 后按 Play。编辑状态只显示底图，开始播放后按图集框和动作数据生成皮卡、主角、敌人与掉落。
- **此前动作演示**　[新动作实机短片，约 20 秒](Review/Actions/Actions.mp4) · [双持分向](Review/Actions/Split.png) · [双手握斧](Review/Actions/AxeKit.png) · [蓄力](Review/Actions/Charge.png) · [命中](Review/Actions/Impact.png) · [收腿翻滚](Review/Actions/Roll.png)。

[上一轮验收记录](Review/Actions/Checks.md) 列出 Play 模式检查、Windows 版键鼠操作和独立录制结果。首次验收资料仍保存在 [原版记录](Review/Unity-Checks.md) 和 [原版演示](Review/Route07-Unity.mp4) 中。

## 先用一分钟试新动作

1. 在开场按 **F3** 进入免伤武器训练。默认手动攻击，特写同步显示角色。**7** 拿双枪，按住左键集中射击，按 **Tab** 打开自动攻击，松开左键观察左右手交替攻击不同目标。双枪共用独立的 24 发弹匣。
2. 按 **8** 后再按 **F3**，工头会回到右侧一斧范围内。朝右点左键快劈，按住约 0.68 秒等蓄力条变绿后松开重劈。比较命中和挥空两种收招。
3. 蓄力中按住 **A** 再按 **空格**，能取消攻击向左滚。翻滚位移暂定 90 逻辑像素，持续 0.42 秒，前 0.28 秒免伤，冷却从起滚算 1.4 秒。训练本身全程免伤，需进入围猎才能体会受伤窗口。
4. 用 **V** 切换特写，**T** 慢放，**F** 定格，**C** 混搭衣装。关闭换装后按 **回车** 直接带着当前武器和衣装进入围猎。离开 F3 时恢复此前的自动攻击偏好。

## 农场和原有动作

1. 开始画面先看上方谷仓、左侧皮卡、下方双黄线、右下 07 路牌和黄色主角。默认携带清道夫。按 **F2** 直接进入四种敌人的免伤训练，随时可重置。
2. 按住 **D** 向右跑，把鼠标移到人物左侧并按住左键，沿圆周换靶。突然从右侧换到左侧，比较保持右跑和同时改按 **A** 的转身。可按 **T** 切至四分之一速度。
3. 按 **F** 定格，按 **1–4** 换整套衣装，或按 **C** 打开分层换装。依次点头饰、外套、下装、背具、披带、武器，背具和披带可隐藏。整套换装保留当前武器。再次按 **C** 回到原姿势，按 **F** 继续。
4. **5** 切清道夫，瞄准地面后边移动边开火。检查枪口、转轮、独立飞行的榴弹、落点圈和爆炸。**6** 切球棒，靠近工头按住左键看三段连击，朝空地挥棒比较停顿和火花。按 **空格** 可闪避并取消挥棒。
5. 保持手动攻击，让敌人靠近。如果已经开启自动攻击，按 **Tab** 关闭。观察司机拖步、守田人交替步、犬的直线预警、工头的红色八角区和正读 STOP。按 **F2** 再来一轮，或按 **回车** 开始围猎。
6. 工头从开局就在农场，可以直接挑战。靠近补给箱自动开启，拾取连锁放电或急救箱。击败工头后靠近金色中继芯片，再到皮卡的绿色圈撤离。胜负结算后按回车重开。

| 操作 | 键位 |
| --- | --- |
| 开始随机农场 / 回到开场 / 普通训练 / 武器训练 | Enter / F1 / F2 / F3 |
| 打开或关闭副本地图 | M，打开时暂停 |
| 行走 / 战术翻滚 | WASD 或方向键 / 空格，站立时沿瞄准方向滚动 |
| 手动指定攻击方向或榴弹落点 | 按住鼠标左键 |
| 切换自动攻击 | Tab，默认关闭。开启后松开左键会自动攻击最近的活目标，球棒进入距离后才出手 |
| 循环武器 / 手动换弹 | E / R，弹匣打空自动换弹，换弹时头顶显示进度 |
| 四套衣装 / 榴弹枪 / 球棒 / 双枪 / 消防斧 | 1–4 / 5 / 6 / 7 / 8 |
| 打开或关闭分层换装 | C，鼠标点击部件，Esc 退出 |
| 暂停 / 慢放 / 隐藏界面 / 特写 | F 或 Esc / T / H / V |

## 工程结构和后续美术

在 **Tools → Last Convoy → 武器配置** 编辑 [Gear.json](Assets/LastConvoy/Resources/ConvoyLayers/Gear.json)。参数检查、保存和构建都会检查关联资源。详见 [分层动画开发速查](Tools/AnimationPipeline.md)。同类武器可复用动作，新增握持方式、全新技能姿势或新轮廓仍需要绘制部件并编写对应的姿态逻辑。

工程使用 Unity 内置渲染管线、正交相机、SpriteRenderer、SortingGroup 和传统输入。未引入第三方骨骼插件。开场与训练视角固定，随机副本镜头跟随主角，Size 11.25，32 逻辑像素对应 1 世界单位。非 16∶9 窗口留边。换装特写用独立相机，只绘制第 8 层 Courier。战场视野和脚底位置保持原值。

| 文件 | 作用 |
| --- | --- |
| [FarmMission](Assets/LastConvoy/Runtime/FarmMission.cs) · [FarmMap](Assets/LastConvoy/Runtime/FarmMap.cs) | 输入、目标、行走区域、皮卡碰撞、脚底排序、拾取、任务和敌人复用。场景中 Farm 的 Inspector 暴露移速和开局自动攻击选项 Start With Auto Attack，waveKills 仅供原单屏回归测试 |
| [ConvoyLayerPreview](Assets/LastConvoy/Runtime/ConvoyLayerPreview.cs) | 共享 22 通道、部件排序、握点、按距离迈步、回身和枪口。SampleFrame 接管运行时采样，独立预览仍可使用 |
| [ConvoyLibrary](Assets/LastConvoy/Runtime/ConvoyLibrary.cs) · [WeaponPoses](Assets/LastConvoy/Runtime/WeaponPoses.cs) | 配置解析、动作接口、左右手挂点、双臂位置和武器遮挡。用 ActionTriggered 监听攻击和翻滚事件 |
| [TacticalRoll](Assets/LastConvoy/Runtime/TacticalRoll.cs) · [RollPose](Assets/LastConvoy/Runtime/RollPose.cs) | 翻滚位移、冷却和免伤计时。采样 13 组关节点姿态，保持服装和披带分层 |
| [FarmWeapons](Assets/LastConvoy/Runtime/FarmWeapons.cs) · [FarmWeaponFx](Assets/LastConvoy/Runtime/FarmWeaponFx.cs) | 实际命中和特效。钉枪、双管、长枪与线圈枪仍共用 16 发弹匣，双枪、双管、长枪采用飞行碰撞判定，榴弹枪独立 6 发。球棒命中帧为 11、45、90，挥空跳过停顿 |
| [怪物数值表](Assets/LastConvoy/Resources/Enemies.json) · [敌人预制体](Assets/LastConvoy/Prefabs) · [FarmEnemy](Assets/LastConvoy/Runtime/FarmEnemy.cs) | 围猎和训练分别指定数值配置，复用同一套动作图集。猎犬默认在 0.63 秒起扑，工头默认在 1.02 秒砸地 |
| [FarmArt](Assets/LastConvoy/Runtime/FarmArt.cs) · [FarmHud](Assets/LastConvoy/Runtime/FarmHud.cs) | 读取 AtlasRects 和部件 Catalog，绘制脚影、标记、中文界面和混搭特写 |
| [原始交接包](Reference/LastConvoy-Art/START_HERE.md) · [原绘制与导出说明](Reference/LastConvoy-Art/Authoring/README.md) | 原件放在 Unity 导入范围之外。改动时在副本制作，输出到正式 Assets 并沿用原 .meta。不要用交接包的预览脚本覆盖现有运行脚本 |

原图集含 219 块部件、2,304 组枪械姿态、1,016 组球棒姿态、572 帧敌人动作。沿用 Parts 的 160 PPU 与敌人的 64 PPU。额外的 [Idle.bytes](Assets/LastConvoy/Resources/ConvoyLayers/Idle.bytes) 使用原 Courier.layout 导出 8 × 96 组站立姿态，每组 452 字节，未烘焙衣装。改动骨架时应同步更新 [待机导出器](Tools/export-idle.cjs) 和对照样本。新增的 Arsenal 图集含 40 个图块，绘制源见 [export-arsenal.cjs](Tools/export-arsenal.cjs)。

本轮战斗参数均供动作验收。连锁放电作为当局拾取效果独立于服装，未将技能绑定背具。尚未实现正式装备和技能成长、词缀与存档、截停拳套技能。开场和训练使用原底图，随机农场按模块生成，建筑仅开放外部通行。未制作新音轨。

## 复测

在工程根目录运行以下命令。批处理使用独占的工程目录，先关闭正在打开该工程的 Unity 编辑器。脚本用 Node.js 从原型生成对照坐标，进入真实 Play 模式并按需构建。编辑器在其他位置时，用 `-Editor` 指定 Unity.exe 路径。

```powershell
powershell -NoProfile -File Tools/TestUnity.ps1
```

默认只跑 Play 模式。加上 `-BuildReview` 可单独生成带录制脚本的 Builds/Review/LastConvoy.exe。录制时保持测试窗口可见，程序会自动运行各段动作、切换分辨率、写入 Logs/RoundCapture 后退出。加 `-actions` 可录制此前的动作脚本，输出至 Logs/ActionCapture。测试程序与 Builds/Windows 下的试玩版分开，后者不含录制脚本。本次的实弹版在 Builds/Rounds，此前的 Builds/Actions 和 Builds/Windows 保留作对照。主机实测以窗口初始尺寸 1280 × 720 录制。

以下是辅助检查。离线项目放在 Tools 下，Unity 不会编译其中的替代接口。

```powershell
python Reference/LastConvoy-Art/verify.py
powershell -NoProfile -File Tools/CheckCompile.ps1
node Tools/MissionTest/reference.cjs
dotnet run --project Tools/MissionTest -c Release -- --rig
dotnet publish Tools/Preview -c Release -o Builds/Preview
dotnet Builds/Preview/LastConvoy.Preview.dll --check
```

- 原交接包校验只针对 Reference 原件。独立 C# 编译使用本机 Unity 6.3 引用程序集。动作对照工具从原型源码计算 12,536 个枪口及棒头位置，离线工具另检查原有 9,600 组穿搭，Unity Play 模式检查 12,800 组穿搭、三段接触、敌人预警和完整撤离流程。测试中的 30、60、120、144 Hz 是模拟步长。
- 预览程序的无窗检查会把结果和截图写入 Logs/Preview。重建待机流用 `node Tools/export-idle.cjs`，日常打开工程无须重导出。
- Unity 中用 **Tools → Last Convoy → Check Route 07** 检查场景、预制体和纹理。需要时用 **Prepare 2D Textures** 恢复已知的 51 张贴图设置。**Build Windows x64** 输出至 Builds/Windows。验收时请同时留意 Console、中文显示、枪口首帧、前后遮挡和工头 4096 贴图导入尺寸。
