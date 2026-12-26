# 《末日远征》分层动画开发速查

以下路径以 Unity 工程根目录为准。运行使用 `Assets/LastConvoy/Resources/ConvoyLayers/` 的成品，代码在 `Assets/LastConvoy/Runtime/`。日常调参无需重新导图。

## 复用动作和装备

在 Unity 打开 `Tools → Last Convoy → Equipment and Actions`，编辑 `Gear.json`，先「检查参数」再「校验并保存」，重新进入 Play。也可直接编辑 JSON 后在窗口点「从磁盘重新读取」。

- **同类武器**　复制 `weapons` 中的 `twins` 到末尾，换唯一的 `id` 和显示名，保留 `action="akimbo"`、`art=6` 就能复用双枪动作和外观。快捷键填未占用的 5–9，填 0 可用 E 循环选择。相同 `pool` 共用弹匣且容量须一致。改成独立弹匣时分配新编号。保留旧条目顺序，场景和换装使用数组下标。
- **服装**　向对应 `slots[].items` 追加条目，`art` 指向该部件图集编号，背具和披带可用 -1 隐藏。套装 `presets[].pieces` 按五个槽位依次填条目下标。保存与构建时会校验各部件方向数、握持参数和图集范围。
- **近战变体**　武器 `capacity` 填 0。要单独调伤害或帧数，复制 `actions` 中的动作并换 ID，让武器的 `action` 指向它。斧头两段依次为快劈、满蓄重劈，原设蓄满需 0.68 秒。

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

## 调帧与回归

`strikes` 使用 60 Hz 采样，首帧为 0。快劈默认共 29 帧，第 9 号采样点判定，命中停顿 3 帧。`contact + hold < length`，球棒还需 `start + length ≤ 127`。距离采用 1280×720 逻辑像素，角度用度，蓄力、翻滚和冷却用秒。

F3 进训练场，V 切近景，T 切四分之一速，F 冻结。按 7 检查双枪分向、急转和后座，Tab 切自动瞄准。按 8 对比轻点、蓄满松手、命中及挥空。用 C 换装并检查八方向遮挡和空格翻滚。Unity 的 Pause / Step 每次推进一个引擎帧，核对命中时以 `FarmWeapons` 的 `sample` 为准。

关闭该工程的编辑器后执行 `powershell -NoProfile -File Tools/TestUnity.ps1`。在 `Logs/Route07-Play.log` 检查 `[PlayCheck] PASS`。新增动作时同步补充 `Assets/LastConvoy/Editor/` 的实机测试。
