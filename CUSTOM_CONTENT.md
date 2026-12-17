# 自制内容开发说明

## 4.29.44 自制技能战斗规则 · 2026-12-17

自制技能新增 `rules`（战斗规则）。技能学会并进入战斗后，每条规则会在指定战斗事件检查条件、概率和冷却，再执行效果。独立技能与借用原版技能都可配置；借用时原版技能本身的效果保留，`rules` 是额外附加的竞技场规则。旧配置没有 `rules` 也能正常读取。规则随保存、导出/导入内容包和联机内容指纹传递。

### 界面

打开「自制…」→「技能」，选中技能后向下滚动到「战斗规则」：

- 「＋ 添加战斗规则」新增一条，卡片右上角「×」删除；修改后点编辑器上方「保存」写入配置。
- 第一排选触发时机（`round` 时还可选每 N 回合）、目标（自己/对手）、操作。
- 「条件」可填 `hp<50`、`foehp<30`、`mp>foemp`、`round>=3`、`hurt` 等，写法同词条条件；`&` 表示且，`|` 表示或，留空为总是满足。
- 「概率%」0–100；「冷却」0–99 回合。概率在条件与冷却通过后判定，失败不进入冷却。
- 对象右侧按钮可搜索选择：`trigger` 选其他自制技能；`effect` 选原版/自制词条或自制助战；`remove` 还可选要封印的自制技能。

### 触发时机 `when`

| 值 | 含义 |
| --- | --- |
| `add` | 开战时，已入槽并激活的自制技能触发一次 |
| `round` | 每 `every` 回合；`every=1` 为每回合，`every=2` 为第 2、4、6…回合 |
| `hurt` | 受到伤害后 |
| `hit` | 命中敌人后 |
| `kill` | 击倒敌人后 |
| `end` | 回合结束时 |
| `cast` | 被其他技能的 `trigger` 调用时；不会自行触发 |

### 操作 `op`

| 值 | 作用 |
| --- | --- |
| `stat` | 修改目标数值；`key` 为数值键（如 `str`/`hp`/`mp`），`value` 为固定增减，也可在 JSON 用 `pct`（按当前值百分比）或 `from`+`ratio`（按另一数值折算）；`duration>0` 时到回合回退 |
| `heal` / `stamina` / `damage` | 回复气血 / 回复气力 / 扣减气血；`value` 为固定值，`pct` 非 0 时按目标上限的百分比计算；自定义伤害不会把气血降到 1 以下 |
| `effect` | 给目标附加 `key` 指定的原版词条键、自制词条 `@词条id` 或自制助战 `@sup:助战id`；`duration>0` 为限时，否则本场保留 |
| `trigger` | `key` 填 `@skill:技能id`；触发目标的自制技能中所有 `when=cast` 的规则。`target=self` 表示自己施放，`target=foe` 表示对手施放；目标技能的规则仍按它自己的 `target` 与条件结算 |
| `remove` | `key` 填 `@skill:技能id` 时封印该技能的自制战斗规则：`duration>0` 持续对应回合数后解除，`0` 为整场封印。填词条/助战键时立即移除对应效果或整条自制来源，本场不再出现（`duration` 对此无效） |

`target` 可为 `self`（默认，自己）或 `foe`（对手）。`remove` 对 `@skill:` 只封印其 `rules`，不会移除原版技能载体、面板数值或赠予的词条；对原版/自制词条或助战则会实际移除战斗中的对应效果。`trigger` 最多递归 8 层，自触发与互相触发都受该上限约束。

### 通用字段

| 字段 | 默认 | 说明 |
| --- | --- | --- |
| `when` | `add`（导入的技能规则会显式写出） | 上表七种之一；未知值会产生报告警告并保留原文，运行时不执行 |
| `every` | `1` | 仅 `round` 使用，至少 1 |
| `target` | `self` | `self` / `foe` |
| `key` | `""` | 随 `op` 而定，见上表 |
| `value` / `pct` / `from` / `ratio` / `duration` | `0 / 0 / "" / 100 / 0` | 随 `op` 使用，无关字段在读取时会清理 |
| `cond` | `""` | 额外条件表达式，留空为总是满足 |
| `chance` | `100` | 0–100，超出会夹紧；0 永不触发，100 必定通过概率 |
| `cooldown` | `0` | 0–99；0 为无冷却，N>0 表示在第 R 回合触发后，需等到 R+N+1 回合及以后才可再次触发 |

同一技能的多条规则各自独立判定概率与冷却。冷却在对应侧的触发回合记录；开战时（`add`）为第 0 回合，带冷却的规则此后要满足回合间隔。`effect` 挂上的自制词条/助战遵循各自定义与原版生命周期；`remove` 只在本次战斗中生效，下一场重新开始。

### JSON 示例

下面定义一个带冷却与反制的触发链：`battle_cry` 每 3 回合调用 `echo_blade` 的 `cast` 规则；`echo_blade` 被触发且自身气血低于一半时，给自己加 5 点力量，命中时还有 30% 概率封印 `battle_cry`；`battle_cry` 则每 2 回合给对手挂上「寒印」。「寒印」词条需在 `specials` 中定义。

```json
{
  "schema": 1,
  "specials": [
    { "id": "frost_mark", "name": "寒印", "desc": "示例自定义词条" }
  ],
  "skills": [
    {
      "id": "echo_blade", "name": "回响刀意", "borrow": "", "maxLevel": 1,
      "rules": [
        { "when": "cast", "target": "self", "op": "stat", "key": "str", "value": 5, "cond": "hp<50" },
        { "when": "hit", "target": "foe", "op": "remove", "key": "@skill:battle_cry", "chance": 30, "cooldown": 2 }
      ]
    },
    {
      "id": "battle_cry", "name": "战意号令", "borrow": "", "maxLevel": 1,
      "rules": [
        { "when": "round", "every": 3, "target": "self", "op": "trigger", "key": "@skill:echo_blade", "cooldown": 1 },
        { "when": "round", "every": 2, "target": "foe", "op": "effect", "key": "@frost_mark", "duration": 2 }
      ]
    }
  ]
}
```

规则系统是竞技场里的“事件驱动被动/连携规则”，不是新增可手点的原版招式按钮，也不制作新招式动画或命中帧。它复用原版词条、助战资产与竞技场属性读写；原版技能的复杂主动招式仍由原版战斗逻辑负责。

## 4.29.43 自制功能修复与逐级赠技编辑器 · 2026-12-17

- 自制助战 `avatar` 现在显示原版助战栏使用的人物头像（`HeadImage`）；留空或人物不存在时为默认图标。此前会异步换成状态立绘并缩放 1.35 倍，导致助战栏里出现全身小人。
- 自制词条/助战的 `trigger`、`every`、`hold`、`expire` 统一按原版挂载结果执行：只有已挂上的来源才运行 `steps`；`hold` 不满足时整套暂停并可恢复；`when=round/hurt/hit/kill/end` 不再在来源未挂载时偷跑。
- `copies` 对自制词条同时作用于 `baseEffects` 与 `when=add` 步骤；自制助战每次补份同样重新执行 `when=add` 并叠加基础效果。
- `heal` / `stamina` / `damage` 的 `pct` 按战斗中实际最大气血/最大气力计算；实时修改数值不再清空临时加成。
- 武学/技能/装备编辑器新增「逐级赠送技能」区域，可直接读写 `atLevelTalents`；武学预览同步显示各等级解锁的技能；逐级与满级赠技可连锁展开。
- `atLevelTalents` 示例：`"atLevelTalents": { "2": ["原版技能Id"], "5": ["@skill:my_skill"] }`，等级键取 1–30 的整数，达到该等级才授予，高于 `maxLevel` 的等级不生效。

## 4.29.42 逐级赠技、教程页与联机加固 · 2026-12-17

- 自制武学、技能、装备新增 `atLevelTalents` 字段：`{ "等级": ["技能Id"] }`，等级键为 1 至 30 的整数。达到对应等级即授予列出的技能（原版技能 Id 或 `@skill:自制技能编号`），支持自制技能连锁授予，最多展开 8 轮；满级 `atMaxTalents` 规则不变。该字段参与校验、保存、导入/导出包与联机指纹。
- 示例：`"atLevelTalents": { "2": ["原版技能Id"], "5": ["@skill:my_skill"] }`。
- 自制窗口新增「教程」页签，显示原版五类对象机制、当前加载的真实 Id 示例与 JSON 示例。
- 助战头像会等待 Addressables 异步加载完成后自动刷新为高清头像。

## 4.29.41 自制战斗显示与助战头像 · 2026-12-15

- 自制词条与助战进入战斗后会在角色旁显示：词条为状态条，助战为头像图标。显示使用自定义键创建，名称与说明通过 `CombatSkill/Name/<key>` 和 `CombatSkill/Desc/<key>` 本地化解析；来源失效或移除时显示同步清除。
- 自制助战定义新增 `avatar` 字段，填人物 Key（留空为默认图标）。可在自制助战编辑器点击「头像」从人物列表选择（支持按名称或编号搜索），「清空」恢复默认。该字段参与保存、导入/导出包与联机指纹。
- 自制技能页的赠送按钮改为技能专属文案，字段与规则不变。

## 4.29.40 自制失效条件与技能上限 · 2026-12-15

- 自制词条与助战的 `expire` 现在会生效，写法与原版失效条件一致：普通条件（`hp<50`、`foehp<30`、`hurt`、`safe` 等）与 `afterN`（获得后 N 回合，从来源挂上时计时）。角色面板单独设置的条件优先于定义里的默认值；`trigger` 为持续生效（`hold`）时跳过失效处理。
- 失效时本场停用该来源：跳过后续的触发、步骤与条件，撤销它添加的数值与属性折算，移除它挂上的原版效果与 `baseEffects`，清掉它的计时器，并在无其它来源共用时摘掉人物标签。失效状态每场战斗重置。
- 独立自制技能的等级上限在计算时同样钳制为 1 至 30，与登记上限一致。没有数值效果的自制技能在说明中显示「没有数值效果」。
- 字段与导入格式不变，已有内容包升级后即可使用 `expire`。

## 4.29.39 武学预览与自制内容 · 2026-12-12

- 武学默认分行显示技能和属性。未学预览满级，已学显示当前等级累计。原版武学合并等级曲线与逐级属性，标出门槛、趋向 50 和负值。技能显示首次授予等级。点「技能属性」可切到「只看技能」，两侧独立切换。
- 自制装备可选防具、武器、平射、抛射、陷阱、制毒、炼丹七种槽位。旧定义缺省为防具。分类文字独立，同槽替换规则与原版装备共用。
- 装备满级可授予技能和词条。技能满级也可再授技能，受技能槽、禁用和循环检查约束。手选与赠送同一技能取较高等级。相同的原版技能载体只向游戏提交一次，各自入槽的自制加成保留。
- 修正词条和助战编辑器中给步骤选择原版词条时误写到基础效果的问题。更换操作时重置不兼容的键，隐藏不适用的参数。
- 旧内容包如在装备或技能中手填了以往无效的满级赠送字段，升级后将按新规则生效。联机双方请更新到相同版本。

装备字段 slot 可填防具、武器、平射、抛射、陷阱、制毒、炼丹，type 是显示分类。slot 和赠送字段均参与内容包保存、导入及联机指纹。
武学、技能、装备共用 perLevel、atMaxStats、atMaxTalents 和 atMaxSpecials。满级赠送技能填原版技能编号或 @skill:编号，词条填原版效果键或 @编号。技能本身的 borrow 填原版技能编号。入槽优先级依次是手选、武学与装备赠送、连锁赠送、人物自带。
自制词条和助战的 effect 步骤填写原版效果键。按属性折算只用于 stat。duration 适用于 stat 和 effect。kill 表示对面倒下。自制定义的 expire 自 4.29.40 起会实际生效。
以下旧版记录及早期设计稿供追溯，当前行为以上文和源码为准。

## 4.29.35 编辑冲突处理 · 2026-12-12

- 保存或合并内容包前检查外部文件变化。草稿不会被自动重读替换。出现冲突先点「导出包」，再检查文件，必要时两次点击「重读」放弃草稿。备份、导入前请核对同编号作品。

## 4.29.34 开发测试版 · 2026-12-12

- 自制武学赠送的技能与手选技能统一按有效等级和技能槽结算，避免重复加成。赠送词条进入本场事件列表，角色单独设置的条件优先于自制词条或助战的默认条件。
- 修正武学加成重复计入覆盖值、战斗中刷新属性丢失自制技能加成的问题。技能编辑器显示载体真实等级上限和缺载体标记。词条、助战步骤保留 27 项属性，武学、技能、装备只列可保存的 19 项。
- 同类条目连续新建不重号。保存检查编号，写盘通过临时文件替换并备份。导入写盘失败保留原目录。错误类型的配置段不会清空已经加载的内容。
- 自制窗口的页签和发包按钮按宽度分配。联机面板持续显示内容核对结果。保存或导入后重新交换指纹，按编号排序后比较，步骤顺序仍参与计算。双方统一限制为 30000 个 UTF-8 字节。
- 房主发包后，客端在联机面板选合并或拒绝。同类同编号用房主版本覆盖，本地额外作品保留。与房主存在差异时会提示，仍允许正常开战。双方均需安装 4.29.34。
- 开战请求、同意、开局和普通对局结算携带同一个请求编号，防止撤回重发串局和迟到的旧结算污染新局。连战换场仍走原有队列协议。
- 安装备份移出 plugins，回退时要求先退出游戏。附可选的“松风试演”内容包，安装器只复制到 packs 目录，导入前不改写自制内容。

示例见 [松风试演](examples/songfeng_4_29_34.json)。技能的 borrow 填原版技能编号，武学的 atMaxTalents 用 @skill:编号，技能的 atMaxSpecials 用 @词条编号。技能等级上限由原版载体决定。

## 早期设计稿（仅供追溯）

面向 4.29.18 起的开发设计稿（2026-12-10）。目标：让玩家在本 MOD 里**造原版不存在的东西**——自定义武学（升级到某级获得 / 减少什么属性）、自定义词条、自定义助战、自定义技能，并且**能存、能分享、能联机**。

## 一、先说结论（能不能做、怎么做）

| 类型 | 可行性 | 主路线 | 关键限制 |
| --- | --- | --- | --- |
| 自定义词条 | 高 | 复合词条：已有 effect key + 我们的条件/触发器 DSL + MOD 自算数值 | 纯新 effect 造不出来（游戏 EffectDatabase 只读） |
| 自定义武学 | 高 | 虚拟书：自造 `BookInfo` + 每级 `MartialModifyStat` 列表 | 必须能构造 `MartialModifyStat`（P0 探针） |
| 自定义助战 | 中 | 先做成「带冷却的词条」；真新 `CombatStateEffectScriptable` 风险高 | 助战资产类型构造 + 分组/叠层规则 |
| 自定义技能 | 低-中 | 已有招式 + 自定义数值/条件包装 | 原版招式绑动画、命中判定、AI 评估 |

一句话：**武学与词条现在就能做**，助战次之，技能要单独评估。不建议一开始就做「造全新招式」。

## 二、现有底座（这些已经写好了，不用重造）

- 人物配置 `FighterBuild`：`ArenaData.cs:138-194`（`Books / Equips / Talents / Supports / Specials / DisabledSpecials / SpecialTriggers / SpecialExpires / SupportTriggers / SupportExpires / SpecialFoe / SupportFoe / Overrides`）。
- 存档与序列化：`SavedBuild`（`ArenaData.cs:39-62`）、`SaveCustomBuild`（`ArenaData.cs:2482`）、`BuildToLine` / `BuildFromLine`（`ArenaData.cs:2418-2429`）、`SavedLine`（`ArenaData.cs:2431`，竖线分隔 18 段，旧版解析靠 `f.Length > N` 容忍多余段）。
- 落盘位置：`Plugin.CustomBuildsPath = Path.Combine(Paths.ConfigPath, "lom.cricketarena_custom_builds.json")`（`Plugin.cs:39`）。自定义**内容**建议单独一个文件 `lom.cricketarena_custom_content.json`，与配置分开。
- 武学链路：`BookInfo`（`ArenaData.cs:81-90`）→ `ArenaData.Compute.cs:1238 ApplyBooks`：逐级读 `info.Levels[i]`，只认 `m.Stat.StatType == 角色數值`（`m.Stat.GetStat() as GameStat`）与 `天賦`（`as PlayerTalentData`），其它类型整条跳过；数值走 `m.Value` + `m.IsMartialStat()` 过滤 + `m.Apply()`；末尾 `info.Book.SetMartial(level, 0)`。**注意 `:1245` 是 `if (info?.Book == null … ) continue;`，虚拟书要么让 `Book` 非空，要么给这一行加分支。**
- 词条链路：`ArenaRuntime.AddSpecial`（`ArenaRuntime.cs:4582` 附近）→ `ResolveEffectKey(key, out eff)`（`:4631`）+ `controller.AddStateEffect(use, 0)`（`:4686`）。没有 key 只会打 `[arena] special missing: <key>`。
- 助战链路：`SupportInfo`（`ArenaData.cs:129-136`，`Effect` 是游戏 `CombatStateEffectScriptable`），来源 `ArenaData.cs:640-663` 扫 `CombatStateEffectDatabase._items`。
- 条件 DSL：`ConditionMet` / `ConditionClause`（4.29.17 起支持 `foehp` / `foemp` 与「指标互比」）+ 触发器 `ParseTrigger`（`ArenaRuntime.Specials.cs:75`）。**自定义词条的条件直接白拿这一套。**
- 数值快照：`ArenaData.Compute` 自带 Snapshot / 还原，改造数值不写脏存档（这是「MOD 自算」路线的合法性来源）。

## 三、三条生效通道

| 通道 | 做法 | 能做什么 | 代价 / 风险 |
| --- | --- | --- | --- |
| A 借原版资产 | 只引用已存在的 `GameStat`、`PlayerTalentData`、effect key、招式 | 任意组合原版数值与效果；零兼容风险；联机天然可用 | 造不出原版没有的机制 |
| B MOD 自算 | 定义「第几回合 + 满足什么条件 + 给哪个数值 ±N / 回血 / 扣气」 | 能造负数、定时、条件触发、按对面数值反制 | 只影响竞技场算出的那份 `CombatStat`；中途改数值要复用现有 live 写回路径 |
| C 复合组装（推荐主路线） | A 打底 + B 兜底 + 条件 DSL | 覆盖 90% 的玩家设想 | 定义格式要同时容纳两种步骤 |

**建议：词条 / 助战走 C，武学走 A+（每级 = `MartialModifyStat` 列表），需要「原版做不到的效果」时才落 B。**

### 关于「降属性」
- 武学：`MartialModifyStat.Value` 是 int 且带「中心值」计算（`ArenaData.Compute.cs:1260`）。负值能否直接生效取决于 `GameStat` 有没有 clamp —— **这是 P0 第一件要验的事**。若被 clamp，武学条目额外带 `mods` 段由自算步骤减。
- 词条：走 B 时可以直接写负数（改的是我们自己算出来的那份 stat）。

## 四、数据格式（草案 v1）

文件：`BepInEx/config/lom.cricketarena_custom_content.json`（UTF-8，无 BOM，`schema: 1`）。

```json
{
  "schema": 1,
  "books": [
    { "id": "custom_book_1", "name": "《九幽断岳诀》", "type": "刀剑", "maxLevel": 5,
      "levels": [
        [{ "stat": "武力", "value": 2 }],
        [{ "stat": "武力", "value": 3 }, { "stat": "体力", "value": -2 }],
        [{ "stat": "防御", "value": 4 }],
        [{ "stat": "内力", "value": 5 }],
        [{ "talent": "talent_id_here" }]
      ],
      "notes": "满级给天赋，中途掉体力换武力" }
  ],
  "specials": [
    { "id": "custom_special_1", "name": "逆血杀意",
      "desc": "对面血量低于三成时，我方攻击 +15，每回合递减 5",
      "copies": 1, "trigger": "once+foehp<30", "expire": "",
      "baseEffects": [],
      "steps": [
        { "when": "add",   "op": "stat", "target": "self", "key": "攻击", "value": 15 },
        { "when": "round", "every": 1, "op": "stat", "target": "self", "key": "攻击", "value": -5 }
      ] }
  ],
  "supports": [
    { "id": "custom_support_1", "name": "护心诀", "desc": "每 3 回合回气 10", "cooldown": 3,
      "steps": [ { "when": "round", "every": 3, "op": "stamina", "target": "self", "value": 10 } ] }
  ],
  "skills": []
}
```

- `when`：`add`（获得时一次）/ `round`（每 N 回合）/ `hit`（被打中）/ `hurt`（受伤状态）/ `end`（失效时）。
- `op`：`stat`（改 `CombatStat` 某项）/ `heal` / `stamina` / `damage` / `effect`（挂原版 effect key，等价通道 A）。
- `target`：`self` / `foe`（与现有 `SpecialFoe` 同一套语义）。
- `baseEffects`：通道 A 的 effect key 列表，空数组表示纯自算。
- 名字（「武力」/「攻击」）载入时映射到现有 `GameStat` 引用表，映射失败在日志点名，不静默忽略。

## 五、编辑器（UI）

原则：**复用现有 chips + 缩放布局**，不新造视觉语言。

- 入口：现有「词条」列表（`ArenaUI.cs:2136`）、「助战」列表（`ArenaUI.cs:1605`）、「武学」列表（`ArenaUI.cs:1473`）各加一个页签「自制」。
- 编辑器骨架照抄 `DrawCondEditor`（`ArenaUI.cs:1743`）：`w = Mathf.Min(760f, vw - 60f)`、`h = Mathf.Min(760f, vh - 40f)`、`condK` 缩放、`DrawCondChips` 自动换行、底部四颗按钮在 `yMax - 56f`。
- 自定义武学编辑器：左等级下拉（1..maxLevel），右「属性 → 数值」小表格（+/- 按钮，不调输入法）；底部「加天赋」复用现有天赋选择器。
- 自定义词条编辑器：名字 / 描述输入 + 条件 chip 行（直接复用 4.29.17 的「对手条件」chips）+ 效果步骤列表（时机下拉、数值、删除）。
- 校验：保存前跑现有体检（`AuditConditions` / `UnknownClauses`），看不懂只红字提示、不阻止保存（与现状一致）。

## 六、联机怎么带过去

现状：握手只发名字 + 版本（`NetSession.cs:184-186` 的 `MsgHello`），人物配置走 `BuildToLine` 单行文本（`SavedLine` 18 段）。自定义内容不在里面，**对方机器上要么有同样定义，要么看不见这条内容**。三条路：

1. **内容哈希校验（最省事）**：握手多带 `crc32(内容文件)`，不一致时提示「两边自制内容不同」，不阻止开战。
2. **内容随包发送**：`MsgHello` 之后新增 `MsgCustomPack`（JSON 压缩 + base64，限 64KB），接收方存进「对面包」临时表，对方 build 引用的 id 只在临时表里查。
3. **导出 / 导入**（先做）：`导出内容包.txt` / `导入内容包.txt`，玩家自己发文件。

**建议顺序：先 3（独立可用），再加 1（防误伤），最后 2。** 引用了对面没有的 id 时降级成「这条不生效 + 日志点名」，不要静默变强或变弱。

## 七、分期落地

| 期 | 内容 | 预估 | 判据 |
| --- | --- | --- | --- |
| P0 | 探针：`MartialModifyStat` 能否运行时构造、负值是否被 clamp、`BookInfo.Book == null` 影响面 | 半天 | `custom_probe.txt` + 结论 |
| P1 | **自定义词条 MVP**（通道 C：条件 + 步骤 + 自算数值） | 2-3 天 | 造一条「对面血 <30% 时攻击 +15，每回合 -5」并用它打赢一局 |
| P2 | **自定义武学**（虚拟书 + 每级属性/天赋 + 满级奖励） | 2-3 天 | 造一本 5 级书，满级拿到指定天赋、同时掉 2 点体力 |
| P3 | 内容包导出 / 导入 + 内容哈希校验 | 1 天 | 两台机器导入同一份包后开战结果一致 |
| P4 | 自定义助战（带冷却的词条形态） | 2 天 | 造一个「每 3 回合回气 10」的助战 |
| P5 | 自定义技能（已有招式 + 数值/条件包装） | 待评估 | 先出可行性结论再排期 |

## 八、已知风险清单

1. `MartialModifyStat` 可能是 struct 且无公开构造：需要反射 / `ScriptableObject.CreateInstance` 造 `MartialLevelupStat` 资产 —— **P0 第一件要验的事**。Unity 对象必须在主线程创建，且**绝不能进存档**。
2. `ArenaData.Compute.cs:1245` 的 `info.Book == null` 早退：虚拟书必须先改这一行，否则整本书不生效且不报错。
3. `GameStat` 对负值的 clamp：决定「减属性」走 A 还是必须走 B。
4. `BookMartialLevel` + `m.IsMartialStat()` 过滤（`ArenaData.Compute.cs:1263`）：虚拟书 `_martialLevel` 读不到按 0 处理，过滤恒不触发（等价全部生效）—— 需确认这是想要的。
5. 天赋 id 必须是真的 `PlayerTalentData.Id`（`ArenaData.cs:603-608` 用 `PlayerTalent/Name/` 前缀反推），乱写静默无效。
6. `CombatStateEffectDatabase._items` 是私有数组（`ArenaData.cs:626` 反射取），**只能读不能加**，「全新 effect」走不通，纯新机制必须自算。
7. 联机：引用了对方没有的自定义 id 时必须降级而不是崩 —— 与现有 `BuildFromLine` 的「解析失败返回 null」策略对齐。

## 九、需要你定的一件事

按上表，**主推 P1（自定义词条）→ P2（自定义武学）**：这两期合起来就能覆盖「自定义一部武学，满级让人物获得/减少什么属性」，而且不用碰游戏资产的构造风险。请选：

- 先做 P1（最快看到效果，2-3 天）；
- 先做 P0+P1（多半天，先把风险验掉）；
- 直接 P1+P2 一起做（约 5 天，武学和词条同批交付）。
