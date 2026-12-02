# AGENTS.md — 奶茶店模拟器

> 本文件由 DSH 在会话首次请求时自动注入（`dsh-agent-instructions`，65 KB 预算）。
> 目的：让任何新会话先熟悉项目，再动工。

---

## 0. 启动协议（每个新会话必须先执行）

1. 读 `文档/上下文.txt` —— 当前状态、待办、经验教训
2. 读 `文档/00-文档导航.md` —— 文档地图，知道什么在哪
3. 按任务读对应文档（至少读一份，不要凭记忆改）：
   - 数值 / 坐标 / 存档 / 构建 → `文档/03-数据/数据手册.md`
   - 接口 / 系统 / 调用关系 → `文档/03-数据/脚本接口.md`
   - 美术 / 图标 / 风格 → `文档/02-规范/美术风格.md`、`文档/06-Agents/*.md`
   - 3D 模型生产 → `文档/06-Agents/3D模型Agent.md`（Tripo 2D→3D）
   - 文案 / 文本 → `文档/06-Agents/文案Agent.md`、`Assets/Resources/文案/文案表.csv`
   - 音乐 / BGM → `文档/06-Agents/音乐Agent.md`、`Tools/Music/`
   - 素材学习 → `训练素材/README.md`（音乐 / 文案 / 图像，归纳写回各目录）
   - AI 出图 → `训练成果/README.md`、`Tools/ComfyUI/`（本地 ComfyUI）
   - 摆放 / 穿模 → `文档/02-规范/摆放与穿模规范.md`
   - 3D 生成原理 / 本地 TripoSR → `文档/05-3D/3D资产管线-Tripo.md`
4. **用 3–5 条 bullet 向用户复述**：
   - 现在能玩什么、卡在哪
   - 这次要改哪个模块、它依赖谁、谁依赖它
   - 怎么验收（场景里看什么 / 跑什么命令）
5. 复述确认后再动工。信息不足就问，不要猜。

> 跳过第 4 步直接改代码 = 违规。

---

## 1. 项目速览

| 项 | 值 |
|---|---|
| 引擎 | Unity 2022.3.56f1c1，Built-in 渲染管线 |
| 平台 | Android（minSdk 22 / target 35），横屏 |
| 包名 / 版本 | `com.yechen.milktea` / 0.1.0 |
| 主场景 | `Assets/Scenes/奶茶店.unity` |
| 一键出包 | `Unity.exe -batchmode -quit -projectPath <路径> -buildTarget Android -executeMethod BuildScript.BuildAndroid` |
| 仓库 | https://github.com/user-yechen/MilkTeaShopSimulator |

目录：

```
Assets/脚本/     运行时（33 个）
Assets/Editor/   编辑器工具（菜单「奶茶店/…」）
Assets/Scenes/   主场景
文档/            规范与文档（唯一权威）
ArtSource/       不参与 Unity 导入的源文件
Tools/           Art2D / 3D 脚本
Build/           出包产物（gitignore）
```

---

## 2. 文档规则（单一口径）

- **同一事实只写一处**：数值→数据手册，接口→脚本接口，风格→美术风格，状态→上下文
- 上下文只记「状态 / 待办 / 经验 / 变更」，不复制规范
- 改完代码同步改文档；文档与代码冲突时以代码为准，并修正文档
- 新增文档要在 `文档/00-文档导航.md` 登记

---

## 3. 硬规则

| 规则 | 原因 |
|---|---|
| 不改场景物体名字 | 大量逻辑按名查找（营收额/台面/杯位/金额），改名静默失效 |
| 不改色板与美术风格 | 除非用户明确要求；先看 `文档/02-规范/美术风格.md` |
| 新资产先写 spec | 面数/尺寸/轴心/材质按 spec 验收 |
| 不提交 `Library/ Temp/ Build/` | 已在 .gitignore；提交前 `git status` |
| 改 public 接口必须更新脚本接口 | 影响面在文档里有速查表 |
| 大改前先开分支 / 先提交 | 可回滚 |
| 不猜 API / 不臆造字段 | 先读脚本或文档 |

---

## 4. 完成定义

- [ ] 代码能编译（不能验证要明确说明）
- [ ] 相关文档已更新（数据/接口/风格/上下文按需）
- [ ] 给出「怎么验证」一句话（场景里看什么、跑什么命令）
- [ ] 提交信息说明改了什么、为什么

---

## 5. 常用命令

```powershell
# 出包
Unity.exe -batchmode -quit -projectPath D:\UnityProject\milktea -buildTarget Android `
  -executeMethod BuildScript.BuildAndroid -logFile Build/build.log

# 减面（Blender）
& D:\Blender\blender.exe -b -P Tools\3D\decimate_to_budget.py -- --in a.glb --tris 1200 --out b.glb

# 3D→2D 图标
& D:\Blender\blender.exe -b -P Tools\Art2D\render_icon.py -- --model m.glb --out raw.png --yaw 180 --solid 0.92
python Tools\Art2D\icon_post.py --in raw.png --out icon.png --outline --shadow
```

> `python` = `C:\Users\叶尘\.dsh\dsh-runtimes\dsh-primary-runtime\dependencies\python\python.exe`

---

## 6. 会话开始时的自检清单

写代码前，确认自己已经知道：

- [ ] 当前游戏能跑通什么流程
- [ ] 要改的类在哪个文件、公开方法是什么
- [ ] 这个改动会影响到谁（查《脚本接口》影响面）
- [ ] 数据/配置在哪（价格表、存档、场景坐标）
- [ ] 改动后怎么验证、怎么回滚

---

## 7. 快速判断与加速约定（动代码前先过一遍）

> 目的：让「要不要改、改哪里、能不能直接改」在 60 秒内定下来，避免全项目搜、避免改出静默失效。

### 7.1 改动分级（先分级，再动手）

| 级别 | 范围 | 处理方式 |
|---|---|---|
| **A 直接改** | 单个脚本内部逻辑、UI 文案、数值/参数调优、新增编辑器工具、文档 | 改完在回复里报三行变更说明即可 |
| **B 先说方案** | 新增设备/系统、给配置表加列、改 public 方法签名、改 Resources 路径、改预制件结构、接新 UI 面板 | 一句话说清「改哪、动谁、怎么验」再改，无需等确认 |
| **C 必须先问** | 改场景物体命名或层级、改存档字段语义、改包名/版本/构建脚本、删文件、大文件进 LFS | 停下问，不许自行决定 |

**判据一句话**：这个改动会不会让别处「按名字或按接口」静默失效？
会 → B/C；不会 → A。

### 7.2 定位表（先查表，不要全项目搜）

| 要改什么 | 先读 | 常改位置 |
|---|---|---|
| 设备交互（取杯/注液/加热/上台/交付/补料） | 脚本接口 §设备层 | `Assets/脚本/`：TeaMachine / HeaterMachine / IceTray / MachineRefillInteract / CupInteract / PourFluid |
| 杯子、堆叠、台面显示 | 脚本接口 §杯子 | Cup / CupStack / CounterCupDisplay / CounterCupInfo |
| 时间、天数、打烊结算 | 数据手册 §时钟与存档 | GameClock / GameTimeStore |
| 顾客、订单、客流难度 | 数据手册 §客流 | CustomerAgent / CustomerSpawner / OrderBubble |
| 商店、价格、解锁、升级 | 数据手册 §价格表（6 列） | ShopManager / ShopItem / ShopPriceTable / ShopDetailPanel |
| 存档字段 | 数据手册 §存档 | SaveSystem（JSON + persistentDataPath） |
| 摆放 / 吸附 / 穿模 | 摆放与穿模规范 | `Assets/脚本/摆放/` + Editor/PlacementTools / PlacementSelfTest |
| 文案 / 多语言 key | 文案表.csv + 文案 Agent | `Assets/Resources/文案/文案表.csv`、Editor/TextImportTool |
| UI 面板 / 按钮显隐 / 字体 | 脚本接口 §UI | SettingPanelController / PanelCloseButton / UIFont / ComingSoonTip |
| 输入（摇杆/镜头） | 脚本接口 §输入 | PlayerController / VirtualJoystick / JoystickPositionAdjuster / TouchLook |
| 构建 / 包体 / 版本 | 数据手册 §构建、附录 B | `Assets/Editor/BuildScript.cs` |

### 7.3 动代码前三查（命中就照记的修法做，别重新发明）

1. **《脚本接口》§8 坑** 里有没有同症状
2. **《上下文》【已知问题 / 验证债】** 里有没有同症状
3. **《数据手册》** 里这个数值/字段/坐标是否已有既定口径

三查全空 → 才允许按新问题处理，并把结论回写到对应文档。

### 7.4 复用优先（加速的主要来源）

- 先问三句：**能不能配表？能不能用现成工具？能不能复制现有脚本改？** 三者都不行才写新逻辑。
- 现成工具先用（`Assets/Editor/`）：ModelMeasureTool / ModelMeasureBatchTool（量尺寸）、CupMeasureTool、ApplyScaleTool（烘焙缩放）、PivotToBottomCenter（改轴心）、PlacementTools + PlacementSelfTest（摆放与断言）、ScrollViewSetupTool、TextImportTool、BuildScript（出包）。
- **新设备一律复制现有设备脚本改造**，只需实现 `IsNear / HasSlot / PlaceCup / TakeCup` 四个方法；**不许在交互层加设备专属 if**（重构原则见经验 10）。
- 手动调参之前先反算（经验 16）：能算出目标值就不要试三遍。

### 7.5 产出与验证闭环

- 每次改动给**三行变更说明**：改了什么 / 为什么 / 影响哪些模块（可直接进修订记录）。
- 编译验证走《数据手册》附录 B；**只在 Unity 里能验证的不算验证通过**，写「待验证」而不是「已落地」。
- 补一条到《上下文》的【待 Unity 内验证】清单，标明批次日期；勾掉后才移到【当前状态】。
- 新增「已知问题」必须写清：症状 → 根因 → 修法（或「暂不修」的理由）。

### 7.6 推进约束

- **一次最多问一个最关键的问题**，其余按默认假设推进，并在变更说明里写明假设。
- 不问「要不要我继续」「需要我做吗」这类问题；要么做完给结论，要么给出两个可选方案让用户选。
- 单个子任务 30 分钟没有实质进展 → 停下汇报现状 + 给两个替代路径。
- 中途发现约定与现状冲突（文档写了 A，代码是 B）→ 以代码为准，改文档，并在回复里点明冲突点。
