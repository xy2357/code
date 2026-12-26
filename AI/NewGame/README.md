# 末日远征 · 07 号公路

**实弹靶场试玩版**　[三枪并排动图](Review/Rounds/Compare.gif) · [Unity 实机录像](Review/Rounds/Rounds.mp4) · [试射参数与测试](Review/Rounds/Checks.md)

按 **F4** 直接进入实弹靶场，**Q** 或点击顶部枪名切换双持手枪、荒原长枪、破门双管和原版电弧线圈枪。自动开火，按住左键接管瞄准，**Tab** 切换手动，**T** 慢放，**F** 定格。**回车** 带当前装备进入围猎。站位固定的靶子只在靶场出现。三把实弹枪在围猎和训练中同样生效。

**上一轮动作验收**　双持手枪、双手消防斧、战术翻滚。沿用现有美术、共享骨架和世界相机。

## 从这里开始

- **Windows x64 试玩**　双击 [LastConvoy.exe](Builds/Rounds/LastConvoy.exe)。如果拿到的是独立试玩压缩包，先完整解压，保留同目录的 LastConvoy_Data、MonoBleedingEdge、D3D12 和 DLL。玩游戏无需安装 Unity 编辑器。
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
5. 按 **Tab** 关闭自动攻击，让敌人靠近。观察司机拖步、守田人交替步、犬的直线预警、工头的红色八角区和正读 STOP。按 **F2** 再来一轮，或按 **回车** 开始围猎。
6. 围猎暂用原型的 40 击杀门槛。靠近蓝色闪电或急救箱拾取。击败工头后靠近金色中继芯片，再到左侧皮卡的绿色圈撤离。胜负结算后按回车重开。

| 操作 | 键位 |
| --- | --- |
| 开始围猎 / 回到开场 / 普通训练 / 武器训练 | Enter / F1 / F2 / F3 |
| 行走 / 战术翻滚 | WASD 或方向键 / 空格，站立时沿瞄准方向滚动 |
| 手动指定攻击方向或榴弹落点 | 按住鼠标左键 |
| 切换自动攻击 | Tab，默认开启。松开左键自动攻击最近的活目标，球棒进入距离后才出手 |
| 循环八件武器 / 手动换弹 | E / R，弹匣打空自动换弹 |
| 四套衣装 / 榴弹枪 / 球棒 / 双枪 / 消防斧 | 1–4 / 5 / 6 / 7 / 8 |
| 打开或关闭分层换装 | C，鼠标点击部件，Esc 退出 |
| 暂停 / 慢放 / 隐藏界面 / 特写 | F 或 Esc / T / H / V |

## 工程结构和后续美术

在 **Tools → Last Convoy → Equipment and Actions** 编辑 [Gear.json](Assets/LastConvoy/Resources/ConvoyLayers/Gear.json)。参数检查、保存和构建都会检查关联资源。详见 [分层动画开发速查](Tools/AnimationPipeline.md)。同类武器可复用动作，新增握持方式、全新技能姿势或新轮廓仍需要绘制部件并编写对应的姿态逻辑。

工程使用 Unity 内置渲染管线、正交相机、SpriteRenderer、SortingGroup 和传统输入。未引入第三方骨骼插件。世界相机固定在 (0, 0, −10)，Size 11.25，32 逻辑像素对应 1 世界单位。非 16∶9 窗口留边。换装特写用独立相机，只绘制第 8 层 Courier。战场视野和脚底位置保持原值。

| 文件 | 作用 |
| --- | --- |
| [FarmMission](Assets/LastConvoy/Runtime/FarmMission.cs) · [FarmMap](Assets/LastConvoy/Runtime/FarmMap.cs) | 输入、目标、行走区域、皮卡碰撞、脚底排序、拾取、任务和敌人复用。场景中 Farm 的 Inspector 暴露围猎门槛、移速和自动攻击 |
| [ConvoyLayerPreview](Assets/LastConvoy/Runtime/ConvoyLayerPreview.cs) | 共享 22 通道、部件排序、握点、按距离迈步、回身和枪口。SampleFrame 接管运行时采样，独立预览仍可使用 |
| [ConvoyLibrary](Assets/LastConvoy/Runtime/ConvoyLibrary.cs) · [WeaponPoses](Assets/LastConvoy/Runtime/WeaponPoses.cs) | 配置解析、动作接口、左右手挂点、双臂位置和武器遮挡。用 ActionTriggered 监听攻击和翻滚事件 |
| [TacticalRoll](Assets/LastConvoy/Runtime/TacticalRoll.cs) · [RollPose](Assets/LastConvoy/Runtime/RollPose.cs) | 翻滚位移、冷却和免伤计时。采样 13 组关节点姿态，保持服装和披带分层 |
| [FarmWeapons](Assets/LastConvoy/Runtime/FarmWeapons.cs) · [FarmWeaponFx](Assets/LastConvoy/Runtime/FarmWeaponFx.cs) | 实际命中和特效。钉枪、双管、长枪与线圈枪仍共用 16 发弹匣，双枪、双管、长枪采用飞行碰撞判定，榴弹枪独立 6 发。球棒命中帧为 11、45、90，挥空跳过停顿 |
| [敌人预制体](Assets/LastConvoy/Prefabs) · [FarmEnemy](Assets/LastConvoy/Runtime/FarmEnemy.cs) | PNG 和 JSON 成对绑定，ConvoyCelPlayer 共享切片。犬在 0.63 秒起扑，工头在 1.02 秒砸地，左向有专用素材 |
| [FarmArt](Assets/LastConvoy/Runtime/FarmArt.cs) · [FarmHud](Assets/LastConvoy/Runtime/FarmHud.cs) | 读取 AtlasRects 和部件 Catalog，绘制脚影、标记、中文界面和混搭特写 |
| [原始交接包](Reference/LastConvoy-Art/START_HERE.md) · [原绘制与导出说明](Reference/LastConvoy-Art/Authoring/README.md) | 原件放在 Unity 导入范围之外。改动时在副本制作，输出到正式 Assets 并沿用原 .meta。不要用交接包的预览脚本覆盖现有运行脚本 |

原图集含 219 块部件、2,304 组枪械姿态、1,016 组球棒姿态、572 帧敌人动作。沿用 Parts 的 160 PPU 与敌人的 64 PPU。额外的 [Idle.bytes](Assets/LastConvoy/Resources/ConvoyLayers/Idle.bytes) 使用原 Courier.layout 导出 8 × 96 组站立姿态，每组 452 字节，未烘焙衣装。改动骨架时应同步更新 [待机导出器](Tools/export-idle.cjs) 和对照样本。新增的 Arsenal 图集含 40 个图块，绘制源见 [export-arsenal.cjs](Tools/export-arsenal.cjs)。

本轮战斗参数均供动作验收。连锁放电作为当局拾取效果独立于服装，未将技能绑定背具。尚未实现正式装备和技能成长、词缀与存档、车辆驾驶、截停拳套技能、场景物件拆层及独立遮挡。农场仍是整张底画，通行区域由边界与皮卡椭圆定义。未制作新音轨。

## 复测

在工程根目录运行以下命令。批处理使用独占的工程目录，先关闭正在打开该工程的 Unity 编辑器。脚本用 Node.js 从原型生成对照坐标，进入真实 Play 模式并按需构建。编辑器在其他位置时，用 `-Editor` 指定 Unity.exe 路径。

```powershell
powershell -NoProfile -File Tools/TestUnity.ps1 -BuildWindows
```

去掉 `-BuildWindows` 可单独跑 Play 模式。加上 `-BuildReview` 可单独生成带录制脚本的 Builds/Review/LastConvoy.exe。录制时保持测试窗口可见，程序会自动运行各段动作、切换分辨率、写入 Logs/RoundCapture 后退出。加 `-actions` 可录制此前的动作脚本，输出至 Logs/ActionCapture。测试程序与 Builds/Windows 下的试玩版分开，后者不含录制脚本。本次的实弹版在 Builds/Rounds，此前的 Builds/Actions 和 Builds/Windows 保留作对照。主机实测以窗口初始尺寸 1280 × 720 录制。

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
