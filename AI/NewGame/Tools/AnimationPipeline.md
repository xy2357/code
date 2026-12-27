# 《末日远征》分层动画开发速查

以下路径以 Unity 工程根目录为准。运行使用 `Assets/LastConvoy/Resources/ConvoyLayers/` 的成品，代码在 `Assets/LastConvoy/Runtime/`。日常调参无需重新导图。

## 复用动作和装备

在 Unity 打开 **Tools → Last Convoy → 武器配置**。原来的 **Equipment and Actions** 菜单也能打开同一个窗口。编辑器和游戏共用 [Gear.json](../Assets/LastConvoy/Resources/ConvoyLayers/Gear.json)，不需要另外导表。开始修改前先退出 Play。

### 试做一把短弹匣步枪

1. 左侧搜索「荒原长枪」，点 **复制为新武器**。副本会使用新的 ID 和独立弹匣，快捷键留空，不会改动原枪。
2. 修改显示名称和唯一 ID。试填单次总伤害 47、弹匣容量 3、换弹时长 0.4 秒。射击间隔越小，每分钟射击次数越高。普通击退与首领击退分开设置。
3. 点击 **加入 F4 靶场**。在「开局与靶场」可把新武器上移至首位，也可以给它分配一个空闲数字键。选择 **校验并保存** 后再进入 Play。
4. 按 **F4**，按 **Q** 循环或点顶部按钮选择新枪。超过四把时可翻页。朝右开一枪，观察弹量从 3 变成 2，按 **R** 看换弹，按 **V** 看特写，按 **T** 慢放。切回原枪，确认弹匣互不影响。
5. 不再需要的试验武器可以从靶场移出，取消开局和 F3 引用后在武器页删除。未保存的改动可撤销，或点击「重新读取」放弃草稿。如果磁盘文件已被外部修改，编辑器会阻止覆盖。

### 参数之间的关系

- **弹道**　「瞬间命中」沿用原有射线表现。手枪弹、步枪弹、霰弹走飞行和碰撞判定，弹速单位为逻辑像素每秒。每发弹丸数最多 32，不能大于总伤害。多弹丸平分总伤害，散布角为整个扇区的角度。榴弹另配爆炸半径、边缘衰减、飞行时长和弧高倍率。
- **弹匣**　原有四把长枪共用弹匣和射击冷却。想单独改其中一把的容量时，选择「独立弹匣」。也可明确将容量同步给同一组武器。重复快捷键、同组容量冲突、引用丢失都会阻止保存。
- **开局和训练**　场景初始武器、F3 默认武器、F4 列表通过 ID 关联。编辑器内改名会更新这些引用。勾选「F3 保留当前武器」时优先保留手中的武器。数字键 5–9 可以分配给武器，不设快捷键也能用 E 循环或按 C 打开换装页选择。
- **外观**　同一种握持方式可共用枪身或者切换兼容的外观。新素材先按原图集管线导入，再在「动作、换装与翻滚」的武器外观列表登记 `family`、`art` 和显示名。外观和换弹配件各自选择。
- **服装**　向对应 `slots[].items` 追加条目，`art` 指向该部件图集编号，背具和披带可用 -1 隐藏。套装 `presets[].pieces` 按五个槽位依次填条目下标。保存与构建时会校验各部件方向数、握持参数和图集范围。
- **近战变体**　复制近战武器时自动深拷贝连击或蓄力动作，可以独立修改伤害、击退、攻击距离、半角、前移、命中帧与停顿帧。主动选择共享动作后，所有引用者会一起变化。再点「创建独立动作」可以分开调整。

## 动作接入与信号

`ConvoyLibrary.cs` 定义数据。现有 `family` 依次为直射 0、榴弹 1、球棒 2、双枪 3、消防斧 4。新增类型时在 `WeaponFamily` 末尾追加，更新 `Melee` 和参数校验，在 `FarmWeapons.cs` 实现计时与判定，再接入 HUD 和测试。

`FarmMission` 将含 `ActionPose` 的 `ActorFrame` 传给 `IActorAnimator.SampleFrame`。在 `ConvoyLayerPreview.cs` 分派姿态，可参照 `WeaponPoses.cs` 复用腿部步态和衣物层，重算双臂与遮挡。翻滚由 `TacticalRoll.cs` 控制，`RollPose.cs` 绘制。

- 双臂读取世界方向 `rightAim/leftAim` 和各自开火后经过的秒数。右枪口、左枪口分别写入 `MuzzleLocal`、`OffMuzzleLocal`，斧刃用前者。挂点为角色局部坐标，Y 向上，转世界坐标用 `rig.transform.TransformPoint`。
- 音效和特效订阅 `FarmMission.ActionTriggered`。信号含来源 ID、世界位置、索引。开火 `Fire` 的索引 0 为右手、1 为左手。近战 `Contact/Miss` 的索引为挥击段号。另有 `Charge/Reload/Roll/Recover`。伤害和事件由战斗逻辑触发，暂停重采样时只更新显示。

## 图集和原稿

双枪和斧头的绘制源在 `Tools/export-arsenal.cjs`。工程根目录运行以下 PowerShell 命令会覆盖 `Arsenal.png` 与 `Arsenal.json`，两者一起提交。

```powershell
npm install --prefix "$env:TEMP\ConvoyArmsCanvas" @napi-rs/canvas@1.1.1
$env:NODE_PATH = "$env:TEMP\ConvoyArmsCanvas\node_modules"
node Tools/export-arsenal.cjs
```

图集 1024×1024，绘图 Y 向下，每绘图单位 2 像素，枢轴相对裁剪框。双枪左右各 16 个角度，`pistol` 的 ID 0、1 区分两只手。新增外观须扩展导出器、`InitWeaponPoses`、`DrawWeaponPose` 和图标映射。仅修改 `art` 无法生成新皮肤。改尺寸时同步 `Editor/ConvoyArtImport.cs`，执行 `Tools → Last Convoy → Prepare 2D Textures`。

原角色按 `Reference/LastConvoy-Art/Authoring/README.md` 在副本用 Node、Playwright 和 Chromium 导出。成套核对 `Parts.png`、`Catalog.json`、`Skeleton.bytes` 和 `Bat.bytes` 等文件，保留 Unity 的 `.meta`。原枪械握点在 `Catalog.guns[art]`。共享骨架改动后，先同步 `Authoring/Source`，再运行 `node Tools/export-idle.cjs` 更新待机数据。原包的部分图鉴和底画只有成品 PNG。

## 换弹

六把枪共用 `FarmWeapons.ReloadProgress`，头顶进度条和 `ActionPose.reloadProgress` 读取同一个值。手动和空仓换弹走同一条曲线。移动时保留下肢步态，换装时按当前进度重采样。切枪取消换弹，翻滚期间收枪并继续计时，起身时按剩余进度恢复。补弹只由 `FarmWeapons.Tick` 处理。

`Runtime/ReloadPoses.cs` 使用归一化时间，0 和 1 均为原姿。长枪抬起到 28%，副手在 20% 到 40% 之间回腰，55% 后送弹，约 71% 压紧，然后回到前握点。清道夫的独立弹鼓在 18% 到 72% 之间转一圈。双枪右手先动，左手默认延迟总时长的 14%，各自按握把底部定位弹匣。

沿用上面的 Node 环境运行 `node Tools/export-reload.cjs` 可重绘 `ReloadKit.png`。图集 256×128，左上起每格 64×64，中心为枢轴，入枪端朝上。前四格分别是钉枪弹盒、成对霰弹、步枪弹匣和能量电芯，后四格为右匣、左匣、榴弹与卡入短线。在武器页用「装入部件」「插入点占枪长」「抬枪角度」调整长枪，双枪可调左手延迟占比。Unity 里按 F4 进靶场，左键打一发后按 R，按 V 看特写，T 慢放。

## 调帧与回归

`strikes` 使用 60 Hz 采样，首帧为 0。快劈默认共 29 帧，第 9 号采样点判定，命中停顿 3 帧。`contact + hold < length`，球棒还需 `start + length ≤ 127`。距离采用 1280×720 逻辑像素，角度用度，蓄力、翻滚和冷却用秒。

F3 进训练场，V 切近景，T 切四分之一速，F 冻结。按 7 检查双枪分向、急转和后座，Tab 切自动瞄准。按 8 对比轻点、蓄满松手、命中及挥空。用 C 换装并检查八方向遮挡和空格翻滚。Unity 的 Pause / Step 每次推进一个引擎帧，核对命中时以 `FarmWeapons` 的 `sample` 为准。

关闭该工程的编辑器后执行 `powershell -NoProfile -File Tools/TestUnity.ps1`。在 `Logs/Route07-Play.log` 检查 `[PlayCheck] PASS`。新增动作时同步补充 `Assets/LastConvoy/Editor/` 的实机测试。
