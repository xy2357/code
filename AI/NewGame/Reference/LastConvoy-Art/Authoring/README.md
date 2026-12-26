# 美术源文件与重建

**已提供可直接导入的资源。** 只有修改动作、衣物、武器或特效后才需要重建。该目录保留网页原型源文件及导出工具，保持在 Unity 的 Assets 外。

## 从哪里改

| Source 文件 | 内容 |
| --- | --- |
| kit.js、patterns.js | 名称、四套预设、握点与部件绘图 |
| courier.js、range.js、studio.js | 跑向与瞄准分离、转身和关节求解、靶场交互 |
| closet.js | 分层混搭和穿搭预览 |
| melee.js、volley.js、demo.js | 球棒动作、清道夫弹道与火花、放大分镜 |
| motion.js | 四类敌人的关键姿态及动作绘制。内部还含历史侧视主角 |
| atlas.js、draw.js、battle.js | 场景图框、配色与特效、动作事件和网页战斗规则 |

## 离线重建原型

在本目录运行 Node.js 命令。prepare.cjs 从同级包中的 Assets/LastConvoy 取用现成图集和地图，补齐导出器期待的相对路径，遇到本地不一致的副本会停止。输出放在 Authoring 目录，不修改正式 Assets 或 Prototype。

```sh
node prepare.cjs
node Source/build.cjs
```

双击新生成的 Bat.html 检查。也可直接打开包中的 ../Prototype/Bat.html。导航页提供挥棒试打、分层换装、八向训练、农场围猎、同屏测试和图鉴。农场内回车开局，WASD 移动，鼠标左键瞄准，空格闪避，C 换装，1–4 整套，5 切榴弹枪，6 切球棒，E 循环换武器。网页按键仅供复核原型。

## 重新导出美术数据

本次复核使用 Node.js 24.22.3、Playwright 1.62.1 和 Chromium 156。需要 Node.js、可被 require 加载的 Playwright 及 Chromium。若使用系统浏览器，可将 CHROMIUM 环境变量指向其可执行文件。先运行 prepare.cjs，再在本目录依次执行。

```sh
node Source/make-atlas.cjs
node Source/export-rig.cjs
node Source/make-effects.cjs
node Source/export-bat.cjs
node Source/export-motion.cjs
node Source/build.cjs
```

1. 查看 Unity/Resources/ConvoyLayers 下的 6 个资源。整套比较并更新 Assets 中的对应文件，保留 Unity 生成的 .meta。若 Parts 的尺寸或武器 ID 改变，同步核对导入菜单、运行时代码和校验脚本。
2. Unity/ 下的 Trucker、Scarecrow、Hound、Foreman 各取 PNG 与 JSON 一对。导出器还会产生合层 Runner，忽略该旧主角。不要直接复制整个临时 Unity 文件夹。
3. 两个武器大图会输出在 Authoring 下。Sweeper-16.png 供看样，Bat-Icon.png 与 Sweeper-Icon.png 为装备大图。新增武器需同步扩展 Kit、图集导出列表、Unity 枚举、姿态和校验用例。
4. 角色和装备图鉴、美术底画、小物品图标以已有 PNG 交接，未附原始分层绘画工程。网页的文字、装备数值与玩法逻辑仅用于展示。

本包交付前在隔离目录实际运行了上述命令，验证默认版本可以复现主角、特效、敌人和原型。不同 Chromium 版本可能产生细微的抗锯齿差异。Unity Editor 仍须单独编译、运行。
