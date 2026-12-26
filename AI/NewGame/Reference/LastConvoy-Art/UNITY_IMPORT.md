# Unity 2D 导入与验收

项目目标为 PC 纯 2D。包里没有指定 Unity 版本或渲染管线。已有工程优先沿用原配置。新建项目可从 Unity 6 LTS 的 2D 模板开始，这是建议，未在本环境编译过。各 C# 播放组件使用 UnityEngine、SpriteRenderer 和 SortingGroup，不依赖第三方骨骼插件。使用 2D 灯光时检查精灵材质和场景光照，以免颜色发黑。

## 1　复制与检查

1. 建议在项目分支或副本上开始，先搜 `ConvoyLayerPreview`、`ConvoyGrenadePreview`、`ConvoyCelPlayer` 以及全部 `Resources/ConvoyLayers`。若有旧版，先比对并原位合并，保留现有 .meta 和引用。相同类型和相同 Resources 键各保留一份。
2. 对于空项目，把包内 `Assets/LastConvoy` 复制到项目的 `Assets/LastConvoy`，避免 Assets/Assets 双层。无需把原型、参考图或导出脚本加入 Unity。首次导入会生成 .meta，请纳入版本管理。
3. 编译后可选菜单 **Tools → Last Convoy → Prepare 2D Textures**。确认后只处理包内明确列出的 49 张 PNG，修改预览用导入选项，保留平台覆盖，输出实际尺寸告警。菜单不会创建场景、怪物或控制器。已有自定义设置时可跳过并按下表手动检查。该工具是本次新增，尚未在 Unity 里试跑。
4. 确认 Console 无红错、图集完整。主角和怪物预览脚本会在运行时按元数据调用 Sprite.Create，避免对这些图集再次自动切片。先用干净的 16∶9 Game View 核对。

| 目录或贴图 | 用途 | 原图宽 × 高 | 导入设置 |
| --- | --- | --- | --- |
| Resources/ConvoyLayers/Parts | 分层主角及武器 | 2048 × 1552 | Default，Max 2048 |
| 同目录 BatFX | 挥棒、命中 | 2016 × 1904 | Default，Max 2048 |
| 同目录 SweeperFX | 榴弹特效 | 2048 × 1280 | Default，Max 2048 |
| Enemies/Trucker | 夜班司机 | 2048 × 896 | Default，Max 2048 |
| Enemies/Scarecrow | 守田人 | 2560 × 1120 | Default，Max 4096 |
| Enemies/Hound | 刹车犬 | 2048 × 1024 | Default，Max 2048 |
| Enemies/Foreman | 封路工头 | 4096 × 4096 | Default，Max 4096 |
| World/Route07 | 农场底图 | 1672 × 941 | Sprite Single，PPU 32 |
| World/RoadCrew、RoadDrops | 角色车辆图鉴、掉落原画 | 各 1536 × 1024 | Default，见 AtlasRects.json |
| Items/Icons、Items/Shotguns | 32 枚图标及 5 枚枪型对比 | 各 32 × 32 | Sprite Single，Point，PPU 32 |
| Items/Weapons | 球棒与榴弹枪大图 | 1440 × 408、1248 × 624 | Sprite Single，Bilinear |

预览推荐 NPOT None、Alpha Is Transparency 开启、sRGB 开启、Mip Maps 关闭、Compression None、Clamp。除小图标外采用 Bilinear。特别检查平台覆盖是否把 4096 缩到 2048。工头单张 RGBA32 贴图约占 64 MiB，量产前需对比平台压缩、批次、内存和图像质量。

## 2　第一张场景

在项目里新建场景。以下层次与物体名是搭建建议，便于下一步把控制、碰撞和表现分开。

```text
Route07_ArtCheck
  Main Camera               Orthographic   Size 11.25   Z -10
  Ground                    SpriteRenderer   Route07
  Pickup07                  静态车身
  Player                    位移与碰撞留给控制器
    Visual                  ConvoyLayerPreview + ConvoyGrenadePreview
  Trucker / Scarecrow / Hound / Foreman
    Visual                  SpriteRenderer + ConvoyCelPlayer
```

- 坐标原点放在画面中心，镜头位置 (0, 0, -10)，旋转为零。1280 × 720 逻辑像素对应 40 × 22.5 世界单位，保持 16∶9。底图居中，用 SpriteRenderer Simple、居中锚点、PPU 32、Scale = (1280/1672, 720/941, 1)，即约 (0.76555, 0.76514, 1)。分辨率不同的屏幕按统一比例缩放或留边。
- 网页以左上为原点。换算为 `X=(x-640)/32`，`Y=(360-y)/32`。主角默认缩放 1，脚底作定位点。主角组件内部使用 80 绘制单位/世界单位、Parts 比例 2，对应贴图 PPU 160。敌人图集 PPU 64。不要把两者强制改为 32。
- 若要复现全景静帧，黄线信使脚底约为网页 (534,413)，对应 Unity (-3.3125,-1.65625)。工头在 (888,423)，对应 (7.75,-1.96875)。网页开始任务后主角初始脚底改到 (551,421)。
- 将底图放在最下方。地面预警、脚影和落点圈位于角色下方，角色按脚底 Y 排序，空中弹道和 HUD 单独分层。主角已有 SortingGroup，改变组的顺序即可，保留组内的手臂、武器和衣物顺序。
- World/AtlasRects.json 含 12 个不规则框和中心点。每个框有网页左上坐标和 Unity 左下坐标，顺序均为 x、y、w、h。工头手套跨过规则分格线，不能直接等分 3 × 2。静态图鉴中的信使和感染者不承担战斗动画。
- 取 RoadCrew 的 Pickup07，左下原点矩形为 (1028,13,498,476)，底中锚点。预览时可用下面一行创建静态精灵，按 108 逻辑像素高显示。将其脚底放在网页 (134,408)，对应 Unity (-15.8125,-1.5)。停车逻辑中心 (134,369)，撤离点 (221,418)。若在运行时创建，请缓存并在卸载时释放。

```csharp
var pickup = Sprite.Create(roadCrew, new Rect(1028, 13, 498, 476), new Vector2(0.5f, 0f), 476f * 32f / 108f, 0, SpriteMeshType.FullRect);
```

## 3　主角与装备预览

在 Visual 上挂 `LastConvoy.ConvoyLayerPreview`。它在 Awake 从 Resources/ConvoyLayers 自动读取整套 Parts.png、Catalog.json、Skeleton.bytes、Bat.bytes 和特效图。挂上可选的 `ConvoyGrenadePreview` 再看榴弹。进 Play 后直接改 Inspector。

| 检查 | 操作 | 应观察到 |
| --- | --- | --- |
| 跑射分离 | Weapon = NailGun，Motion = RunFire，Run = E，依次改变 Aim | 朝右跑动，枪口转向八方。Freeze 后 Frame 0–23 |
| 突然回身 | TurnAim、TurnBoth 各一次，设置 Run 为初始方向 | 前者只反瞄，后者连跑向一起变。预录片段 Frame 0–47 |
| 分层穿搭 | 逐项改 Head、Jacket、Trousers、Pack、Scarf、Weapon | 姿势保留，背具与披带可隐藏。可在脚本里调用 preview.Wear(2,1,2,3,0,5) |
| 清道夫 | Weapon = Sweeper，Motion = RunFire，Aim = E | 观察轮转、枪口、抛物线、爆点。预览周期 1.2 秒，固定飞行 0.46 秒 |
| 九局下半 | Weapon = BaseballBat，选 Aim，Freeze 逐帧 | 八向原地三连击。Frame 0–126，第 11、45、90 帧对照接触姿势，Show Bat Contact 可关闭模拟火花 |

看球棒特写可临时将静止角色居中，正交 Size 2.3。榴弹近看可用 Size 3.2。回到实战必须恢复 11.25。

主角 22 条绘制通道共用姿态。枪械为 8 跑向 × 8 射向 × 24 加两种回身 × 8 初始方向 × 48，共 2,304 条，每条 452 字节。球棒另有 8 × 127 条，每条 548 字节。它们是变换和索引。无需为每套时装逐帧重画。MuzzleLocal 表示枪口或棒头的局部坐标。方向序号从 E 开始，顺时针 E、SE、S、SW、W、NW、N、NE。

## 4　敌人

每个显示子对象挂 `LastConvoy.ConvoyCelPlayer`，把同名 PNG 拖到 Sheet，JSON 拖到 Timing。先用 walk，再换成 attack 或 hit。默认脚本自动切片，使用脚底中心锚点，四套共 572 个有效帧。每行 16 格，JSON 的起始行从顶部第 0 行计。

| 文件 | 单格边长 | 脚底距格底 | 帧格数 | Attack 的 Contact 时刻 |
| --- | ---: | ---: | ---: | --- |
| Trucker | 128 | 20 | 100 | 0.34 秒 |
| Scarecrow | 160 | 30 | 100 | 0.34 秒 |
| Hound | 128 | 20 | 124 | 0.63 秒起扑，命中另看位移和碰撞 |
| Foreman | 256 | 21 | 248 | 1.02 秒，落点与红色八角形同步 |

用 `Play("walk", left, false)` 保留同一动作进度，切到 `Play("attack", left)` 只在攻击开始时调用一次。工头左向由独立的 Left 片段播放，避免停牌文字镜像。非循环动作需在 Finished 回调里衔接下一状态。Contact 是时机通知，角色移动、怪物 AI 与伤害仍由游戏逻辑负责。上表按 speed = 1。

## 5　从样片到实际控制

- 三个 Runtime 类都是预览播放组件。现有枪械回身为采样片段，球棒为原地循环。任意方向连续过渡、按距离推进步态、按真实命中停顿、被闪避打断和换弹恢复需控制器驱动。网页的战斗与动作可作为对照，详见 Authoring/README.md。
- 目前方向和播放时间由预览组件更新。接入游戏时建议把预览计时与实际动作时钟分离，优先对齐画面接触时刻、枪口朝向和碰撞，再安排伤害数字。
- 用 16∶9 Game View 实拍一次右跑左射、突然转身、球棒第三击与工头左向重击。包中截图和原型来自浏览器。Unity 的实际播放、材质、排序、收帧和性能需要单独验证。
