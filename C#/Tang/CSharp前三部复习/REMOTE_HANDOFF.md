# 唐老狮 C# 四部曲（前三部）会话交接与通关档案 (Session Handoff)

## 致本地 / 远端 Antigravity Agent 的启动指令（必读）

当用户在新会话中引用本文件并要求继续学习时，请你**在第一轮回复中执行以下初始化动作**：

1. **恢复右侧双 Artifacts 面板**：
   - 读取同目录下的 `C#/Tang/CSharp前三部复习/csharp_trilogy_trainer.html`（已更新为 32 模块全通关 `ok` 状态）和 `C#/Tang/CSharp前三部复习/csharp_trilogy_review_guide.md`。
   - 使用文件创建工具（附带 `ArtifactMetadata`: `UserFacing: true`, `RequestFeedback: false`）将这两个文件写入当前会话的 Artifact 目录下，并在回复中附上 `file:///` 链接（独立侧边栏 Artifact，不要用 `<agent-embed>` 内嵌）。
2. **无缝衔接后续阶段（阶段 1 已 100% 通关！）**：
   - 用户已完成**阶段 1：前三部 7 关一对一特训营（7/7 全满贯通关）**，配套手敲练习保存在 `C#/Tang/阶段一总结/`。
   - 请直接询问用户想进入哪一步：
     - **阶段 2（以战代练微改造）**：基于 `C#/Tang/贪吃蛇` 完成 1~2 个脱离视频的微改造（如手写动态扩容 + 索引器容器 `SnakeBodyList` 替换固定 `SnakeBody[200]`，或设计 `BaseFood` 多态道具系统）；
     - **阶段 3（正式开冲第四部《C#进阶》）**：围绕 `ArrayList`/`Hashtable` → 泛型与约束 → `List`/`Dictionary` → 委托/事件/Lambda → 协变逆变 → 反射/特性 → 进阶排序与《俄罗斯方块》提供一对一答疑与代码陪练。

---

## 一、7 关特训营通关总览（7 / 7 已全部完成 ✅）

| 关卡 | 核心攻克模块 | 实战排坑记录 & 掌握要点 | 对应练习工程 |
| :--- | :--- | :--- | :--- |
| **第 1 关 ✅** | `ref`/`out`、引用传参内存、`params`、默认参数、函数重载 | 打通“复印房号纸条 vs `ref` 共享纸条”栈堆模型；掌握 `必填(含out) -> 默认参数 -> params` 排位顺序与重载判别规则 | `C#/Tang/阶段一总结/第一关` |
| **第 2 关 ✅** | 递归函数三要素、冒泡排序、选择排序 | 厘清递归压栈与退栈回弹执行顺序；修复冒泡 `isSort` 每轮重置与 `break` 细节，明确选择排序不能用 `isSort` 提前退出 | `C#/Tang/阶段一总结/第二关_递归和排序` |
| **第 3 关 ✅** | 索引器 `this[]`、拓展方法、内部类/`partial`、静态构造/`:this`、运算符重载 | 手写 `Bag` 索引器（修正区间 `&&` 校验）与 `BagExt` 拓展方法；掌握静态构造全局仅执行 1 次与 `:this` 转调顺序 | `C#/Tang/阶段一总结/第三关_索引器&拓展方法` |
| **第 4 关 ✅** | 继承 `:base` 构造链、`sealed`、里氏替换 `is`/`as`、`object` 装箱拆箱、浅拷贝 | 明确父类无参构造被顶掉后子类必写 `:base(...)`；掌握拆箱类型严格一致、`as` 不可转非空值类型及 `MemberwiseClone` 浅拷贝特征 | `C#/Tang/阶段一总结/第四关_继承` |
| **第 5 关 ✅** | 多态 `vob` vs `new` 隐藏、`abstract` 抽象类、`interface` 与显式实现、OOP 原则 | 结合《贪吃蛇》`Game.cs` 彻底打通 `父类 m = new 子类()`（`override` 看右边真身、`new` 看左边外壳）；手写抽象类 + 显式实现接口 | `C#/Tang/阶段一总结/第五关_多态` |
| **第 6 关 ✅** | `enum` 互转、二维 `[,]` vs 交错 `[][]`、`struct` 规则、`string` vs `StringBuilder` | 区分二维 `Length`(总元素数) 与 `GetLength(0/1)`、交错数组每行需单独 `new` 防空引用；手写二维遍历 + `StringBuilder` 拼接 | `C#/Tang/阶段一总结/第六关_枚举和数组` |
| **第 7 关 ✅** | 字节与 `byte`/`sbyte`、强转/`Parse`/`Convert`、`try-catch-finally`、逻辑短路、位运算、`Random` | 区分 `(int)` 截断与 `Convert` 四舍五入；掌握后置自增配合 `&&`/`||` 短路求值；打通位运算 `1<<n`、叠加 `|`、检测 `(s & Flag) != 0` 与 `Random.Next` 左闭右开 | 会话在线通关 `SafeParseOrRandom` |

---

## 二、第四部《C#进阶》重点关注锚点（备忘）

1. **P2-P9 传统集合 (`ArrayList` / `Hashtable`)** → 回顾第 4 关 `object` **装箱拆箱**性能损耗。
2. **P10-P19 泛型集合 (`List<T>` / `Dictionary<K,V>`)** → 回顾第 3 关 **索引器 `this[]`** 与第 6 关 **数组 2 倍扩容搬家**。
3. **P25-P32 委托 / 事件 / Lambda** → 第四部全新核心重头戏，建议配合小例子重点演练。
4. **P35-P36 协变 `out` 与逆变 `in`** → 回顾第 4/5 关 **里氏替换原则与接口**。
5. **P41-P45 反射与特性** → 回顾 `object.GetType()`、程序集与访问修饰符。
