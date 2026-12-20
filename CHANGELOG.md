# 电子斗蛐蛐（CricketArena）— 活侠传竞技场 Mod

## 4.29.57 主动招式气耗、公式、命中、冷却与动画 · 2026-12-20

- 技能编辑器加入固定气耗和独立冷却。公式攻击可独立使用，支持等级和双方属性、命中率、近战／暗器／绝招动画。附「落星式」可导入示例。
- 招式确定时扣固定气耗、进入冷却、执行施放规则。公式攻击沿用出手资格，单段替换原版打击。双方均可出手时，含公式攻击的对招按回合奇偶交替先手。
- 房主裁定双方公式命中与伤害，客端校验招式归属、动作和数值。双方须更新到 4.29.57 并使用相同内容包。旧内容不填公式时保留原版攻击。

## 4.29.56 动态曲线、步骤冷却与主动招式 · 2026-12-20

- 武学、装备与技能支持逐级曲线 `curves`，预览与战斗共用相对 0 级的增量。
- 词条和助战步骤按持有方、叠加层和步骤独立冷却。修复技能首次触发被误判冷却的问题。
- 自制技能可选 `activeAction` 和 `cast` 规则，手操出现独立招式按钮。普通动作不会自动带出全部同类技能。单机自动模式按编号选一招。
- 房主校验并同步招式编号，两端按房主先、客端后的顺序执行施放规则，战报记录招式名。联机请双方都使用 4.29.56 和相同内容包。

## 4.29.55 自制步骤编辑器补全 · 2026-12-20

- 词条与助战的步骤卡片新增 `chance` 概率和 `cond` 条件输入框。
- 编辑器与 JSON、运行时使用同一套字段，概率步骤无需手动修改配置文件。

## 4.29.54 词条与助战步骤概率触发 · 2026-12-20

- `specials` / `supports` 的 `steps` 开始读取 `chance` 字段，支持命中、受击、回合等事件按概率执行。
- 联机概率判定复用共享随机流，双方不会出现一边触发、一边不触发。
- 旧配置省略 `chance` 时保持 100% 行为。

## 4.29.53 自制内容引用安全与生效链路 · 2026-12-20

- 载入后统一清理不存在的词条、助战、技能引用，避免坏 key 进入战斗挂载和赠技链路。
- 自制词条与助战的 `baseEffects` 按已扫描的游戏目录校验，目录尚未就绪时保留配置并延后检查。
- 五类自制内容的有效引用自动去重，原有教程、存档和联机指纹格式保持兼容。
- 构建、engine、conditions、net 自动化测试通过。双方联机必须同为 4.29.53 并使用相同自制内容包。

**开发版 4.29.52**　正式稳定版 4.23.95。标题画面按 P 进入。安装后，在「自制…」→「导入包」选择 songfeng_4_29_34.json 体验示例。详见 README.txt。

## 4.29.52 远程联机权威回合同步 · 2026-12-19

- **房主裁定唯一出招**：双方先发送提案，房主按当前角色状态、禁招和可用资源重新校验，广播双方最终动作。客户端不再根据本机状态猜测房主的动作。
- **结算状态校正**：原版回合动画和伤害结算结束后，房主发送双方最终血量、气力。客户端在下一回合开始前等待并注入权威状态，避免微小漂移累积成不同伤害或不同胜负。
- **同步失败安全停止**：最终动作或结算状态缺失、过期、请求编号不符、连战场次不符时，本局暂停并回到候场，避免双方继续各自演算。
- **协议新增消息 24 / 25**：双方必须升级到 4.29.52，并使用相同自制内容包。

## 4.29.51 教程示例、自制规则修复与联机安全校验 · 2026-12-19

- **内置五类可运行教程示例**：首次打开自制编辑器自动补充《教程示例》词条、武学、独立技能、助战和装备各一件；每件在名称、说明或战斗规则中写明复刻的原版机制、关键字段及限制。示例不自动装备、不改存档；删光后可恢复默认模板。
- **自制规则与联机修复**：强化客端自制指纹不一致时的开局取消回包；修复限定出招重复随机导致界面与提交不一致；修复“换血/反震/禁招”等 `remove` 将限时移除误作永久封印的问题；补齐联机开战时对最终自制指纹的校验并修复若干边界条件。具体条款与验证以发布说明为准。
- **历史已知限制（4.29.52 已处理）**：战斗结算随机流曾按两端各自的行动顺序读取，可能让同一随机值落在不同逻辑角色上。4.29.52 改为房主裁定指令并在结算后校正权威状态。

自动化测试与构建详情见下方历史记录；本次变更的完整测试结果见发布说明。

## 4.29.50 自制条件入口、编辑器与生命周期修复 · 2026-12-19

- **补齐自制条件入口并重新排版条件窗口**：条件快捷入口回到「自制…」的词条/助战编辑器，不再只藏在原版出战前的「条件设置」弹窗；补上境界一/二/三、中毒、麻痹、当前气血/气力（百分比与绝对值）、攻击、防御、暗器伤害、绝招伤害、受伤/未受伤、对手气血与境界等快捷项，可在已有条件后追加并自动去重。通用条件弹窗改为分区滚动布局，避免按钮拥挤和文字重叠。
- **完善内置教程**：教程页扩充为「入门总览 / 条件表达式 / 词条·助战·武学·装备 / 技能战斗规则 / 数值键与示例 / 排错·体检·联机」等分页，补充每个英文键与操作名的含义、完整示例及可复制文本；文档可直接选中或一键复制本页/全部。
- **修复自制来源拆除与基础原版效果冲突**：自制词条/助战带有的原版 `baseEffects` 改为按“首次接管前的原版份数 + 当前活跃自制层需求”对账；到期、`hold` 中断或 `remove` 时只撤回自制增加的份数，不再误删人物、武学、装备原本自带或其它来源追加的同名词条/助战。规则临时授予的原版效果按一笔一份回收，自制授予改走逐层到期逻辑，并串行完成清理再对账。
- **修复自制内容并非真正生效的若干路径**：补齐规则触发预检、条件判断与生命周期处理；对远程联机开战前强制校验双方自制内容指纹，只要任一方未收到或不同意，就会阻止开战并提示先同步/合并内容包，不再等到进入战斗后才发现技能或规则缺失。回合随机、远程同步和界面状态保持同一本回合缓存。
- 构建 0 警告 0 错误，engine / conditions / net 自动化测试通过。联机双方仍须使用同一版本且相同的自制内容包。

## 4.29.48 联机开局随机与「对对方」触发修复 · 2026-12-18

- **修复联机回合开始前各端仍各自随机**：原先本回合种子要到双方选完招才下发，`StartRound` 内的回合前事件、初始效果、敌人意图和随机状态分支可能只在一端发生；这些分支还会让后续共享随机流的消耗次数不同。现在以整场规则种子和回合号派生确定性的每回合种子，并在 `CombatManager.StartRound` 入口即启用共享流；正式结算前用同一回合种子重置一次抽取起点。旧局没有整场种子的异常路径仍保留原来的随机回退。
- **修复客户端强制屏蔽死亡造成的终局分歧**：移除 `get_IsDead` 的全局拦截，让双方按同一真实血量走完死亡结算和随机消耗；客端仍由已有终局同步逻辑等待房主宣告结果，不抢跑退出。
- **修复「对对方」自制内容的指标读错角色**：条件中的 `self` 始终取实际判定对象，`foe` 始终取它的对面；`hurt` 也按实际判定对象本回合是否掉血计算，不再重复取配置者的状态。`foe*` 指标现在能正确读取效果目标对面的数据。
- **修复「对对方」的 `when=hurt/hit/kill` 步骤方向**：步骤时机按效果实际持有者换算，异侧时 `hurt` 与 `hit` 互换；`kill` 仍表示配置者的对面倒下，对对方来源的持有者（即配置者的对面）倒下时照常触发。助战的 `hurt/safe/damaged/nohurt` 快捷触发和词条的 `safe` 触发也统一按实际目标判断，`nohurt` 并入条件核心作为 `safe` 的兼容别名。
- 新增相对事件映射、每回合种子派生和三套自动化回归；构建 0 警告 0 错误，engine / conditions / net 全部通过。联机双方必须同为 4.29.48 并使用相同内容包。

## 4.29.47 自制条件扩展与战场状态条件 · 2026-12-18

- **自制条件新增大量战场指标**：在原有的 `hp` / `mp` / `round` / `hurt` / `safe` 和对方百分比等条件之外，新增 `realm`（境界）、`hpv` / `maxhp`（当前 / 最大气血绝对值）、`mpv` / `maxmp`（当前 / 最大气力绝对值）、`poison`（中毒累积）、`para`（麻痹累积）、`atk`（攻击）、`def`（防御）、`wdmg`（暗器伤害）、`udmg`（绝招伤害）。支持 `foe` 或「对方 / 对手 / 敌方 / 敌人」前缀查看对方；如 `realm>=2`、`poison>=3`、`foeatk>=150`、`foehp<30`。
- **支持原版写法的境界条件**：可直接写「境界一 / 境界二 / 境界三」「一境 / 二境 / 三境」「realm1 / realm2 / realm3」或「境界二及以上」等；也支持 `realm>=2` 比较。词条、助战、技能规则与失效条件共用同一套条件解析，新增可用的中文指标名与常用别名。
- **自制编辑器补充入口与说明**：触发条件预设新增境界一至三、中毒、麻痹与对面境界二；各条件输入处的说明补充新指标和写法。扩展只使用实际战斗状态，不修改原版存档，旧内容包与联机协议保持兼容。
- **联机战斗随机判定进一步同步**：修复接收方忽略已同步的限定出招并重新随机的问题；每回合只生成一次限定动作，招式条显示与实际提交共用，不再因界面重绘而抽到不同招式。正式结算中的行动失败、绝对先制、四类伤害骰、连击/命中/格挡等共享判定以及愤怒、懦弱判定，改用房主下发的整回合共享随机流，双方按相同顺序取值。台词和界面装饰仍保持各自本地随机，不消耗战斗随机流。
- **补齐状态效果与事件动作的共享随机**：除行动控制与战斗管理器的核心判定外，原版状态效果子类（如攻击后随机分支、随机选取目标、移除效果等）和事件动作的 `UnityEngine.Random.value` / `Range` 也纳入共享流；修正浮点、整数 `Range` 重载因反射类型名不一致而从未替换的问题。招式条显示改为读取回合缓存，不再绕过缓存直接重抽。自动化测试增加 `value` / 两个 `Range` 重载的反射分类断言、共享随机流连续抽取值域与重开一致性断言；启动日志确认 4.29.47 成功安装 58 个共享随机补丁（含 9 个核心动作/管理器补丁），扫描 199 个状态效果与事件动作类型，0 个失败。
- 新增条件核心的自动化测试，覆盖境界、百分比与绝对值、异常累积、攻防与暗器/绝招伤害、对方指标、复合逻辑和未知条件汇报；构建与 engine / conditions / net 三套测试全部通过。

## 4.29.46 联机动作判定同步与自制限时效果修复 · 2026-12-18

- **修复联机中对方出的招可能变成「闲置」**：原版结算前会用 `Random.value` 判定「行动失败 / 绝对先制」，房主和客端原来各抽各的，可能一方判定成功、另一方判定失败并被改成「無動作」，界面就显示为闲置。现在房主随每回合出招包发送本回合共享种子，双方对同一逻辑角色使用同一判定值；除「行动失败」外，也复刻并同步原版的「绝对先制」分支。单机仍用原版随机。
- **联机自制技能的概率规则同步**：开战时房主额外发送整场共享种子，双方的自制技能规则概率按相同的稳定序号抽取（覆盖 `when/op/chance` 规则）；不再出现同一事件房主触发了效果、客端却没有触发。单机随机手感不变，旧式不带种子的开战包自动回退本机随机。
- **自制限时层只撤这一份**：限时步骤挂上的自制词条/助战到期时只撤销一份，不再把同一来源的永久层或其他份一起清掉；自制助战每次补份分别记账。限时原版效果也只删一份，同类状态有多份时不再一次全删或漏删。
- **限时计时器结算更稳**：每回合先统一递减/收集到期项，再逐项处理；被前一个到期层连带注销的计时器不会重复回退，处理过程中新产生的计时器从下一回合开始计时。
- 新增自动化断言覆盖共享动作判定、规则随机、带种子的开战包与本回合出招包；构建与 engine / conditions / net 三套测试全部通过。联机双方必须同为 4.29.46。

## 4.29.45 原版面板显示、词条时限/叠层与咖啡伴侣兼容 · 2026-12-18

- **原版战斗状态页显示自制技能**：保留原版 `CombatCharacterStatusUI.UpdateSkill` 的排版，在独立自制技能（没有原版 `PlayerTalentData` 载体）已学会且显示等级大于 0 时，追加同款技能条。名称和说明走原版 `PlayerTalent/Name|Desc` 界面取文；借用原版载体的技能仍按原版显示，不会重复。该显示只影响竞技场会话，不修改原版天赋资产或存档。
- **自制词条可逐份倒计时、可叠层**：词条编辑器新增 `rounds`（持续回合：0 为永久，1–99 回合），`copies`（叠加上限 1–9）仍控制最多份数。每份词条有自己的倒计时和显示条目；从下一回合开始递减，到期只撤回该份的数值/词条授予、计时器和状态显示，其他层继续有效；已到期的层不会继续触发步骤。叠层显示改为多条状态，不再只显示一份。
- 修复同一条自制词条因词条列表重复而被重复执行 N×N 次的问题；回合、受伤、命中、击倒等时机现在每个实际层只处理一次。
- **咖啡伴侣（LOMAssistant）兼容**：等待其启动后的 5 秒冲突检测完成后再挂载竞技场会话用的 `GameOver` 与 `SaveSystem` 临时钩子（检测异常时 12 秒兜底，避免卡住入口）；状态/技能文本补丁改用 Harmony Finalizer，避开其把双方 Postfix 当作互斥的启发式误报；通过其公开的 `AnytimeSaveGate.Register/Unregister` 报告“竞技场内不能存档”，并在退出时注销；已有输入守卫与战斗辅助跳过逻辑保留。
- 新增对应自动化断言；版本号、说明文档与安装包同步到 4.29.45。本版仍为竞技场事件驱动扩展，未新增主动招式按钮、动画或命中帧。

## 4.29.44 自制技能战斗规则 · 2026-12-17

- 自制技能新增 `rules` 战斗规则与编辑器卡片区：可配置开战、每 N 回合、受伤、命中、击倒、回合结束、被其他技能触发（`cast`）七种时机，以及数值/回血/回气/伤害/挂词条与助战/触发技能/移除与封印等操作。
- 每条规则可设置目标（自己/对手）、额外条件、触发概率 0–100 与冷却 0–99 回合；同一技能的多条规则独立判定。`trigger` 调用另一自制技能的 `cast` 规则，带 8 层递归保护；`remove` 可移除词条/助战或封印技能规则，封印技能可设持续回合或整场。
- JSON 的技能对象新增 `rules`，规则项新增 `cond`、`chance`、`cooldown`，`op` 新增 `trigger`、`remove`；沿用 `when/every/target/key/value/pct/from/ratio/duration`。保存、重读、导出/导入包、校验报告、摘要与联机指纹全部接入，旧 JSON 无 `rules` 仍兼容。
- 技能编辑器、教程页、`CUSTOM_CONTENT.md` 同步补充规则说明与示例；修正移除词条/助战的持续回合提示，只有封印技能显示限时。联机双方请更新到 4.29.44 并使用相同内容包。

## 4.29.43 自制功能修复与逐级赠技编辑器 · 2026-12-17

- 自制助战头像改用原版助战栏同一来源的人物头像（`HeadImage`），不再异步替换成状态立绘，也不再强行缩放 UI；未选头像或人物不存在时使用默认图标。
- 自制词条 / 助战的生效条件与挂载状态统一交给原版触发循环判定，只有真正挂上的来源才执行 `round` / `hurt` / `hit` / `kill` / `end` 步骤；修复条件不满足仍执行、`every` / `hold` 语义不一致的问题。`hold` 条件不成立时整套暂停（回退数值、移除效果、摘标签），条件恢复后可重新挂上。
- 自制词条份数（`copies`）现在同时作用于基础原版效果与获得时步骤；自制助战每次补份都会重新结算获得时步骤、叠加基础效果。修复自制 `every` 助战开战未挂时首次到点会多补一份的问题。
- 自制步骤 `heal` / `stamina` / `damage` 的百分比按战斗中实际上限（含武学、装备与临时加成）计算；直接改血/气力后不再调用会清空战斗加成的 `SetStat`。实时改数值时改为保留并恢复引擎的 `ModifyList`。
- 修复自制词条的 `hold` 暂停、到期回退与同名/同基础效果共用时的移除逻辑；`atLevelTalents` 的逐级赠技与满级赠技现在可互相连锁展开，直到不再产生新技能。
- 自制编辑器新增「逐级赠送技能」区域：可切换等级、为武学/技能/装备逐级选择原版或自制技能、删除已选技能；武学预览与界面摘要同步显示逐级赠技。

## 4.29.42 逐级赠技、教程页与联机加固 · 2026-12-17

- 自制武学、技能、装备新增 `atLevelTalents` 字段：`{ "等级": ["技能Id"] }`，等级键 1 至 30，达到对应等级即授予技能；支持 `@skill:自制技能编号` 与自制技能之间的连锁授予（最多展开 8 轮）。满级 `atMaxTalents` 规则不变；字段参与校验、保存、导入导出包与联机指纹。
- 自制窗口新增「教程」页签：展示原版五类对象的机制对照、当前加载的真实 Id 示例、JSON 示例与联机提示。
- 自制助战头像在 Addressables 异步资源加载完成后自动刷新为高清头像，保持比例并放大 1.35 倍，不再停留在低清回退图。
- 联机报文加固：字符串按 UTF-8 字节上限截断，不切断多字节字符与代理对；读取越界时标记为无效；开局、回合、结算报文均校验最小长度、模式、阵营、连战回合号与请求号，异常数据包直接拒绝。
- 新增文档 `NETWORK_AUDIT.md`（联机风险审计与中继建议）与 `ORIGINAL_IMPLEMENTATION.md`（原版实现对照与教程页说明）。
- 联机双方请更新到相同版本。

## 4.29.41 自制战斗显示与助战头像 · 2026-12-15

- 自制词条与助战进入战斗后会显示在角色旁边：词条作为状态条、助战作为头像图标，名称与说明来自自制定义；来源失效或被移除时显示一并消失，同场不重复叠加。
- 自制助战可选人物头像：新增 `avatar` 字段（人物 Key，留空为默认图标），编辑器提供头像选择与清空按钮，支持按人物名称或编号搜索；头像随保存、导入导出包与联机指纹传递。
- 自制技能页的赠送按钮改为技能专属文案，与武学页区分（「技能满级附带词条」「技能满级再授技能」），功能规则不变。
- 修正编辑器内容高度计算：按实际行数向上取整，新增头像行后滚动范围正确。
- 联机双方请更新到相同版本。

## 4.29.40 自制失效条件与技能上限 · 2026-12-15

- 自制词条与助战的失效条件（`expire`）现在会真正生效。条件成立后本场停用该来源：不再触发它的步骤与条件，撤销它给出的数值与属性折算，移除它挂上的原版效果与计时器，并摘掉人物标签。
- 失效条件沿用原版写法：`afterN`（获得后 N 回合，从挂上时开始计时）、`hurt` / `safe` 与 `hp` / `mp` / `foehp` / `foemp` / `round` 等指标条件。角色面板单独填写的失效条件优先于自制定义的默认值；「持续生效」的触发条件仍不会被失效循环移除。失效状态每场战斗重置。
- 独立自制技能的等级上限统一为 1 至 30，与登记上限一致，修正界面能拉到 999 级的问题。没有数值效果的自制技能会明确显示「没有数值效果」。
- 联机双方请更新到相同版本。

## 4.29.39 武学预览与自制内容 · 2026-12-13

- 武学默认分行显示技能和属性。未学预览满级，已学显示当前等级累计。原版武学合并等级曲线与逐级属性，标出门槛、趋向 50 和负值。技能显示首次授予等级。点「技能属性」可切到「只看技能」，两侧独立切换。
- 自制装备可选防具、武器、平射、抛射、陷阱、制毒、炼丹七种槽位。旧定义缺省为防具。分类文字独立，同槽替换规则与原版装备共用。
- 装备满级可授予技能和词条。技能满级也可再授技能，受技能槽、禁用和循环检查约束。手选与赠送同一技能取较高等级。相同的原版技能载体只向游戏提交一次，各自入槽的自制加成保留。
- 修正词条和助战编辑器中给步骤选择原版词条时误写到基础效果的问题。更换操作时重置不兼容的键，隐藏不适用的参数。
- 旧内容包如在装备或技能中手填了以往无效的满级赠送字段，升级后将按新规则生效。联机双方请更新到相同版本。

## 4.29.38 锦标赛抽签与成长 · 2026-12-13

- 「玩法」分为对战规则、赛后成长、奖池名单三页。新增三个开关，默认都关闭。原有选项继续有效。
- 「胜方选牌」允许玩家为本地赛事的胜方从最多三张牌中选择一至两张。选牌暂停计时，可查看受益队员，放弃余牌保留已选奖励。「逐级修炼」让胜方武学每次只升一级，适合循环赛。败方安慰奖单独设置。
- 「轮换首发」让仍有比赛的双方小队在整场结束后把首发移至队尾。单挑和三局两胜的中间局不轮换。
- 奖池可以按名称或编号搜索。发奖检查全队可用名额和禁用词条，修复只看队长、随机漏掉可用奖励和奖池过早重置的问题。
- 抽签按赛制预览首轮对手，指针选中的队伍拿 1 号签。全部随机默认保留队内顺序，也可主动打乱。修正从小队切回单挑时旧队员覆盖单挑签位的问题。
- 转盘成功落位才记录已抽，指定人选同样遵循「仅抽一次」。修复追加队员覆盖首发、配置排序变化抽错人等问题。抽签和转盘各自可在当前窗口撤销最近一次操作。
- 锦标赛仍为本地模式。远程对战请双方更新至相同版本。

## 4.29.36 锦标赛更新 · 2026-12-13

- 新增第六种赛制「瑞士轮擂台」。瑞士轮结束取前四名，第三和第四先战，胜者依次挑战第二和榜首。4、8、16 队分别安排 7、15、35 场对阵，单挑和小队均可玩。开启决赛三局两胜时，仅擂台最后一场采用。
- 新增完整对阵计数、暂停倒计时、立即继续、赛程回顾。回顾显示双方参赛名称和最终比分，最近结束的对阵在最上方。看战报或回顾会暂停推进。冠军结算仍可查看全程记录。
- 四强小组赛改为四队单循环取前二，再打决赛。八强和十六强小组赛交叉出线，同组队分居不同半区。积分表按组显示名次，循环赛和组内同胜场先比同分者互相交锋的胜场，最后比签位。
- 普通瑞士轮及循环赛只在进入最后一轮时确定一次榜首之战。双败调整败者组落位，降低过早重逢的概率，总决赛仍然不设重置赛。
- 防止缺员小队按单挑开战，避免连战旧队列、旧比分影响锦标赛。极速小队战按场次去重。修正随机换人后预览未更新、重开窗口回到八强、弹层误按回车开赛等问题。
- 双方联机需使用同版。锦标赛仍为本地模式，赛程回顾限当前一届，尚无跨重启续赛功能。

## 4.29.35 开发测试版 · 2026-12-13

- 新增「规则 → 轮流封招」。从第 1 回合开始，依次禁嘴攻、捅人、备揍、暗器和绝招，每五回合循环。自动出招、联机手操受限，单机手操和游戏强制动作例外。观战条和联机招式条预告下一轮。
- 手操限时 90 秒，先选一方最多等 120 秒。超时按闲置处理，角色强制动作优先。原版按钮误点禁招可以重选。无合法替代招时自动闲置。
- 联机连战分场传递选招，每场清理已结算标记，保留提前到达的次场首招。客端按房主的结果换人或进入投票。断开连接后清空对方上次报来的队列。
- 房主同步禁令、回合上限、局间回血、技能上限、词条叠加上限和助战上限。客端临时应用这六项，离房自动恢复。双方需同为 4.29.35。
- 限时决胜按未舍入的血量比例比较。首轮不再提前结算「回合结束」与「上轮未受伤」。战报按场清空，记录进入动作结算时的双方招式。
- 保存或合并内容包前检查外部文件变化。草稿不会被自动重读替换。出现冲突先点「导出包」，再检查文件，必要时两次点击「重读」放弃草稿。备份、导入前请核对同编号作品。

## 4.29.34 开发测试版 · 2026-12-13

- 自制武学赠送的技能与手选技能统一按有效等级和技能槽结算，避免重复加成。赠送词条进入本场事件列表，角色单独设置的条件优先于自制词条或助战的默认条件。
- 修正武学加成重复计入覆盖值、战斗中刷新属性丢失自制技能加成的问题。技能编辑器显示载体真实等级上限和缺载体标记。词条、助战步骤保留 27 项属性，武学、技能、装备只列可保存的 19 项。
- 同类条目连续新建不重号。保存检查编号，写盘通过临时文件替换并备份。导入写盘失败保留原目录。错误类型的配置段不会清空已经加载的内容。
- 自制窗口的页签和发包按钮按宽度分配。联机面板持续显示内容核对结果。保存或导入后重新交换指纹，按编号排序后比较，步骤顺序仍参与计算。双方统一限制为 30000 个 UTF-8 字节。
- 房主发包后，客端在联机面板选合并或拒绝。同类同编号用房主版本覆盖，本地额外作品保留。与房主存在差异时会提示，仍允许正常开战。双方均需安装 4.29.34。
- 开战请求、同意、开局和普通对局结算携带同一个请求编号，防止撤回重发串局和迟到的旧结算污染新局。连战换场仍走原有队列协议。
- 安装备份移出 plugins，回退时要求先退出游戏。附可选的“松风试演”内容包，安装器只复制到 packs 目录，导入前不改写自制内容。

### 测试和后续实机检查

- Release 插件依照本机游戏 Managed 与 BepInEx 依赖编译，0 警告、0 错误。engine、conditions、net 三套通过。net 有 241 项通过，包含双进程 TCP 环回、内容包真实写入再读、合并失败、重复编号、技能槽和赠送条件。测试中的游戏资产、战斗控制器和界面为替身。
- 房主和客端双进程已交换人物与内容包，确认指纹相同，互换一次选招，按房主判定结算并投票回候场。另有单端对模拟对手的重连和撤回测试。未验证实际公网映射、跨设备时延、Unity 画面及原版技能协程。
- 安装脚本和回退脚本在模拟目录测试了复制、备份与回退，路径探测替换为测试目录。未启动或改动已安装的游戏。联机断线后可回候场，不能恢复到断线时的回合。
- 进一步测试时，两台电脑都用 4.29.34，先比对“松风试演”面板数值，再验证每两回合回气和半血助战。特别检查“对对方”、被消耗后的补挂、持续效果解除和连战残血。自制技能仍借用原版技能，不能单独定义新招式动画。JSON 中的自制定义 expire 字段会保留，未实现完整的自制效果撤销，限时加成请使用步骤 duration。

## 旧版资料

**正式稳定版：v4.23.95**（2026-12-05 晋升，回退目标同）　|　**开发版：v4.29.33**（2026-12-11，自制内容第二轮：武学练满能挑自制技能、满级送词条能挑原版词条，列表说明去掉英文键名与技能编号，福缘改称命运）

- 入口：标题画面按 **P**
- 模式：半自动（自动出招，嘴攻台词点一下）/ 全自动（连台词也自动）——「界面」面板可切换
- 稳定交付包：`CricketArena_4.23.95_stable.zip`（1012288 字节，SHA256 `A37790DE…80877C2C`；回退目标 = 4.23.95 本身，包内 rollback DLL 已换成 4.23.95）；上一版稳定包 `CricketArena_4.23.93_stable.zip`（1004284 字节，`F4E04D4C…F6DFC5A3`）
- 上架包（第三方平台用，仅含 `BepInEx/plugins/CricketArena/CricketArena.dll`，无说明文件）：`CricketArena_4.23.39_上架版.zip`（427180 字节，SHA256 `E45ECAE7…0028FF93`；2026-12-05 清理 11-26 之前的版本时已删除，要用得按 `release\publish\` 重打）
- 分享包：`CricketArena_4.23.95_分享版.zip`（501485 字节，SHA256 `A853DEB3…EB40550B`，14 项，包内 DLL 1071104 字节 `55FB29A6…D02347E`；`更新内容.txt` 头部改成 v4.23.95 / 上一稳定版 v4.23.93 并补了 4.23.94~4.23.95 的要点）；含 BepInEx 安装说明 + `更新内容.txt`；安装脚本**默认保留个人数据**，`-Clean` 才全新安装
- 开发包：`CricketArena_4.29.33.zip`（1130707 字节，SHA256 `25847C0A…BF5BE91C`，11 项，包内 rollback = 4.23.95）；上一版 `CricketArena_4.29.32.zip`（1129254 字节，SHA256 `A484BC3A…86269279A`，11 项，包内 rollback = 4.23.95）；上一版 `CricketArena_4.29.31.zip`（1126729 字节，SHA256 `D68E5000…E4C0319E`，11 项，包内 rollback = 4.23.95）；上一版 `CricketArena_4.29.30.zip`（1124887 字节，SHA256 `6979611D…0737FE092B`，11 项，包内 rollback = 4.23.95）；上一版 `CricketArena_4.29.29.zip`（1123054 字节，SHA256 `8315F01B…73D9B02C`，11 项，包内 rollback = 4.23.95）；上一版 `CricketArena_4.29.28.zip`（1120291 字节，SHA256 `937EF028…CAB9F365`，11 项，包内 rollback = 4.23.95）；上一版 `CricketArena_4.29.27.zip`（1119738 字节，SHA256 `452D3854…FD02AC61`，11 项，包内 rollback = 4.23.95）；上一版 `CricketArena_4.29.26.zip`（1117006 字节，SHA256 `78001E31…E507CB6C`，11 项，包内 rollback = 4.23.95）；上一版 `CricketArena_4.29.25.zip`（1113726 字节，SHA256 `8A294FB2…155B2903`，11 项，包内 rollback = 4.23.95）；上一版 `CricketArena_4.29.24.zip`（1111173 字节，SHA256 `677ACBC4…2115D925`，11 项，包内 rollback = 4.23.95）；上一版 `CricketArena_4.29.23.zip`（1108704 字节，SHA256 `3EE424CF…D43C7F44`，11 项，包内 rollback = 4.23.95）；上一版 `CricketArena_4.29.22.zip`（1102631 字节，SHA256 `97F85C31…EEC4C2F`，11 项，包内 rollback = 4.23.95）；上一版 `CricketArena_4.29.21.zip`（1101427 字节，SHA256 `B1D4E261…F167B2D9A`，11 项，包内 rollback = 4.23.95）；上一版 `CricketArena_4.29.20.zip`（1097544 字节，SHA256 `0BF4F7D4…ED8C785B`，11 项，包内 rollback = 4.23.95）；上一版 `CricketArena_4.29.19.zip`（1094049 字节，SHA256 `37B761E1…A70C18345A4752`，11 项，包内 rollback = 4.23.95）；上一版 `CricketArena_4.29.18.zip`（1092384 字节，SHA256 `70CBE82D…5E1E35E`，11 项，包内 rollback = 4.23.95）；上一版 `CricketArena_4.29.17.zip`（1083529 字节，SHA256 `96994FD9…72DCD`，11 项，包内 rollback = 4.23.95）；上一版 `CricketArena_4.29.16.zip`（1081674 字节，SHA256 `0D75C244…C54B354`，11 项，包内 rollback = 4.23.95）；上一版 `CricketArena_4.29.15.zip`（1080662 字节，SHA256 `C064FAE6…725B135F`，11 项，包内 rollback = 4.23.95）；上一版 `CricketArena_4.29.14.zip`（1079808 字节，SHA256 `815832AD…668B52BB`，11 项，包内 rollback = 4.23.95）；上一版 `CricketArena_4.29.13.zip`（1078995 字节，SHA256 `7423F4D8…0B4637D`，11 项，包内 rollback = 4.23.95）；上一版 `CricketArena_4.29.12.zip`（1078397 字节，SHA256 `B71F189F…52B98568`，11 项，包内 rollback = 4.23.95）；上一版 `CricketArena_4.29.11.zip`（1076368 字节，SHA256 `BB764260…E3562E2B2`，11 项，包内 rollback = 4.23.95）；上一版 `CricketArena_4.29.10.zip`（1074700 字节，`DC033A2C…E69057865`，11 项）、`CricketArena_4.29.9.zip`（1073865 字节，`F86FC3D7…1DBA938D2`，11 项）、`CricketArena_4.29.8.zip`（1072643 字节，`AA384C8E…B90749`，11 项）、`CricketArena_4.29.7.zip`（1071442 字节，`A7818DE9…463E0EB7B`，11 项）、`CricketArena_4.29.6.zip`（1070120 字节，`98C46E40…9FE8634`，11 项）、`CricketArena_4.29.5.zip`（1068934 字节，`1E111E79…4B3E80E677`，11 项）、`CricketArena_4.29.4.zip`（1067387 字节，`C5C3A1F1…6501B6443`，11 项）、`CricketArena_4.29.3.zip`（1066551 字节，`825741B7…9ED408B0B`，11 项）、`CricketArena_4.29.2.zip`（1065211 字节，`CBB9119C…CCB5EF9F`，11 项）、`CricketArena_4.29.1.zip`（1062722 字节，`63605500…F982C3B`，11 项）、`CricketArena_4.29.0.zip`（1061325 字节，`AB5E0B99…2E51F873`，11 项）、`CricketArena_4.28.4.zip`（1056828 字节，`DCD3C937…7277A1A0`，11 项）、`CricketArena_4.28.3.zip`（1055950 字节，`999501FB…1400ED40`，11 项）、`CricketArena_4.28.2.zip`（1053819 字节，`6905342E…CDA75934`）、`CricketArena_4.28.1.zip`（1052830 字节，`0D7BA384…E3E9C236`）、`CricketArena_4.28.0.zip`（1049161 字节，`346B5439…023EA70`）、`CricketArena_4.27.2.zip`（1047286 字节，`ECB1C55E…76C44AD1`）、`CricketArena_4.27.1.zip`（1046752 字节，`C4A56C12…25CC90CC`）、`CricketArena_4.27.0.zip`（1045983 字节，`9C2E7266…5B35BC53`）、`CricketArena_4.26.9.zip`（1045340 字节，`9027F7C4…D3FE4584`）、`CricketArena_4.26.8.zip`（1044137 字节，`65280A52…6274A80A`）、`CricketArena_4.26.7.zip`（1043708 字节，`5D3A966E…DF160E0E`）、`CricketArena_4.26.6.zip`（1043150 字节，`ADCF2328…A56FC682`）、`CricketArena_4.26.5.zip`（1042519 字节，`F3F328C9…9730881C`）、`CricketArena_4.26.4.zip`（1041007 字节，`B5E08122…0ADABBAB`）、`CricketArena_4.26.3.zip`（1039017 字节，`D0A66264…178744DC`）、`CricketArena_4.26.2.zip`（1038666 字节，`3E181306…33DD3C4B8`）、`CricketArena_4.26.1.zip`（1038037 字节，`BEDCB0D8…FB84EC`）、`CricketArena_4.26.0.zip`（1036504 字节，`1E5AB0D0…1562AE0`）、`CricketArena_4.25.2.zip`（1034111 字节，`E05EA5BC…3ED88BD8`）、`CricketArena_4.25.1.zip`（1032349 字节，`B59EDCB2…C864F83A`）、`CricketArena_4.25.0.zip`（1040518 字节，`A10CB1B7…2301EB68`）、`CricketArena_4.24.0.zip`（1035558 字节，`4E39C2A9…2033AAFF`）、`CricketArena_4.23.99.zip`（1030746 字节，`800B07FB…0F93F7F`）、`CricketArena_4.23.98.zip`（1030466 字节，`76D49042…FD8A063`）、`CricketArena_4.23.97.zip`（1027591 字节，`0EEC29F9…AEE41EC`）、`CricketArena_4.23.96.zip`（1025459 字节，`57EA97F0…BE21DC`）、`CricketArena_4.23.95.zip`（1012288 字节，`A37790DE…80877C2C`，与稳定包同一份）、`CricketArena_4.23.94.zip`（1008203 字节，`34E87564…6D33EA9F`）
- 审查报告：[AUDIT_2026-11-17.md](AUDIT_2026-11-17.md)（38 项问题 + 12 项功能提案，含修复进度）

## 4.29.33 自制内容：练满能挑自制技能与原版词条、列表说明改中文（开发版）

| 项目 | 内容 |
| --- | --- |
| 需求来源 | m12119：① 自制武学里选不了自制技能和原版词条 ② 武学 / 技能列表说明还是英文键名（str / disp / hp）与编号（3118）③「福缘」改称「命运」④ 检查并修复 bug |
| ① 练满送技能能挑自制技能 | 「练满时送的技能」选择器里原来 `if (pickSkill && ArenaData.IsCustomSkill(ti.Id)) continue;` 把自制技能全滤掉了，只剩原版。本版把这条限制收回到「载体技能」分支，mode 6 里自制技能（`@skill:`，名字取 `GetCustomSkill(...).name`）与原版技能同列 |
| ② 练满送词条能挑原版词条 | 以前「满级送词条」只能挑自制词条（mode 2 只遍历 `CustomSpecials`），本版追加整份游戏原版词条（`ArenaData.Specials`，跳过 `IsCustomKey`），行文案「名字  [key]」，标题改成「练满时送的词条（自制 / 原版都行）」 |
| ③ 练满真的学得到（引擎） | `ArenaData.cs AddBookTalentGrants` 的自制武学分枝原来一律 `into[tid] = cur + 1`（技能等级恒为 1），本版按技能自身等级给：自制技能取 `CustomSkillMaxLevel`、原版取 `GetTalent(tid).MaxLevel`，`grant > cur` 才写，并打日志 `[custom] 武学 <id> 练满送技能 <tid>（LvN）` |
| ④ 列表说明改中文 | `ArenaData.Custom.cs` 新增 `CustomStatKeys` / `CustomStatNames`（27 项）与 `StatDisplayName` / `SpecialDisplayName` / `TalentDisplayName` / `SpecialNameList` / `TalentNameList`；`CustomDeltaText` 不再拼英文键，列表行变成「每级 体力+5、性情+5　满级 血量+50　满级学 擒拿手」。`ArenaUI.Custom.cs` 的两个数组改成直接引用 `ArenaData` 那份，避免两处对不上 |
| ⑤ 福缘 → 命运 | 27 项里第 8 项（`fate`）的中文名改成「命运」，编辑器按钮、折叠说明、条件提示的中文对照行一起变（键名不动，老配置照读） |
| ⑥ 引用不存在会报警 | 新增 `ValidateCustomRefs` + `CheckAtMaxRefs`：自制词条 / 自制技能找不到 → 报「战斗里会挂空 / 练满也学不到」；把 `@sup:` / `@book:` / `@skill:` / `@equip:` 当词条填 → 报「不是词条」；原版 key 游戏里没有 → 报「游戏里没有这个词条 key」；技能栏填了非技能前缀 → 报「不是技能」。只汇总进读取报告，不阻止加载 |

## 4.29.32 全项目自查：又修掉 11 个 bug（开发版）

| 项目 | 内容 |
| --- | --- |
| 需求来源 | m11813：「检查并修复本MOD可能存在的bug」。分数据层 / runtime / net / ui 四路通读，逐条核对后落地 |
| ① 决赛永远打不完（最要紧） | `ArenaRuntime.Tournament.cs:413` 的 `TMatchStarted = true` 只在 `if (!TMatchSeries) { … }` 分支里置位，而 `TMatchSeries` 在 `TournamentBoTarget() > 1` 时已为真 → 三局两胜的决赛永远不置位；`ArenaRuntime.cs:4988` 的 `if (TournamentActive && !SquadMatchActive && TMatchStarted)` 进不去，落到 `:5063` 兜底每 3 秒重开同一场，比分停 0:0、冠军不写。修法：`TMatchStarted = true;` 移出 `if (!TMatchSeries)` |
| ② 自制步骤一回合算两次 | `ArenaRuntime.cs:2949 WrapStartRound` 与 `:247 TickSpecialTriggers` 都会调 `TickCustomSteps()`，而 `ArenaRuntime.Custom.cs:202` 没有「本回合已结算」去重门 → 「每 N 回合」与限时 duration 走两遍。修法：新增 `private static int _customStepsRound = -1;`，`TickCustomSteps()` 里同回合直接返回，`ResetCustomRuntime()` 复位 |
| ③ 战报失败时战绩漏记 | `ArenaRuntime.Report.cs:145` 的 `if (_reportRows.Count == 0) return;` 与 `:167 StatsAdd(leftWon, _reportRows.Count);`、`:168 _reportRows.Clear();` 都在写盘成功路径上，`:171 catch` 吞异常时三者都不执行 → 战绩少记一场、行缓存跨场累积。修法：`FlushReportRow()` + `StatsAdd` 提到 try 前，`_reportRows.Clear()` 放 `finally` |
| ④ 单机连战记成单场 | `ArenaRuntime.Stats.cs:74 CurrentModeName()` 只判 `ChainMode`，而单机连战的标志是 `ChainActive`（`ChainMode` 只有联机 `NetChainNextRound` 才置真）。修法：`if (ChainActive \|\| ChainMode) return "连战";` |
| ⑤ 取消赛事后队名残留 | `ArenaRuntime.Tournament.cs:556 CancelTournament()` 清了 Setup / Builds / Teams / Bracket / TPending / TMatchSeries / TMatchStarted / TChampion，漏 `TournamentSetupTeamNames` → 下一届还显示上一届的队名。修法：末尾逐项清空 |
| ⑥ 叠加协程重复起 | `ArenaRuntime.cs:426` 的 hold 分支每 0.35 秒 tick 都可能再起一条 `AddSpecial` 协程（`AddSpecial` 是同帧不完成的协程），持续型词条会越叠越多。修法：新增 `_whilePending` 集合 + `AddSpecialTracked` / `AddSupportTracked` 包装协程（`finally` 里移除标记），purge 分支同步移除，`ResetOnceSpecials()` / `BeginOnceBattle()` 清空 |
| ⑦ 自制内容发给对面被截断 | `Net/NetSession.cs SendCustomPack()` 原来只按字数 24000 放行，而 `NetWriter.Str` 的上限是 32767 **字节**（汉字 3 字节）→ 1 万字左右的包被静默截断，对面必然导入失败。修法：按 UTF-8 字节数 30000 拦下并提示「先导出成包手动发」；`NetWriter.Str` 截断前也打一条警告日志 |
| ⑧ 自制技能被改成载体名 | `ArenaData.cs:1606 Relocalize()` 的 Talents 循环用 `t.Data.GetIdKey()` 覆盖名字与说明，而自制技能的 `Data` 是借来的原版载体资产 → 繁体（跟随游戏语言）启动后自制技能显示成载体名，查不到表时变成 `@skill:xxx`。修法：`if (IsCustomSkill(t.Id)) continue;` |
| ⑨ 攻击骰被认成骰子 | `ArenaData.Compute.cs:874 DeclaredMatchOrder` 里 26（攻擊骰加成）排在 25（骰子加成）之前，`MapDeclaredStat` 按顺序匹配时先命中 `WeaponDiceAddition`。修法：26 挪到 25 之前并加注释 |
| ⑩ 窄窗口界面越界 / 变灰 | 自制窗口：页签行「导出包 / 导入包 / 发给对面」压到页签上抢点击（加 `packRoom` 判据）、步骤卡片「持续」一组伸出卡片外（改成相对右边界 `dx = Mathf.Max(246f, w - 236f)`）、重开窗口滚动位置与选择器搜索词不归零、删除 / 新建后正文停在上一条；结算页四颗按钮写死 x=74/268/462/656（改成按窗口宽均分）、选人列表高度算成负数（加 `Mathf.Max(120f, …)`）、抽奖历史区（`Mathf.Clamp(…, 160f, 340f)`）、规则面板（`Mathf.Max(vh - 30f, 470f)`，太矮时不画那两行提示）、雷达图压到数值列、战报明细列写死到 x=880（按 `width / 880f` 等比缩放）、联机窗「复制我的地址 / 生成邀请码」越界（改右对齐）、选人窗口「加入第 N 队」的 `continue` 跳过 `GUI.enabled` 还原导致整片控件变灰、战斗调整窗在某一方没人物时没有关闭入口 |
| ⑪ 列表缓存只有单槽 | `ArenaUI.cs:2402 ListCached` 与 `:2346 CachedGrantedTalents` 都只留一个槽，左右两栏同页签时签名 A→B→A 交替、每帧两次全量 LINQ（技能页上百条）。修法：改成按「kind\|版本号\|签名」与 build 分槽的字典，超过上限整体清空 |
| 判定不改 | `ArenaRuntime.cs:4014 ApplyDebugCharOverride` 没加 `Plugin.DebugMode` 门控是**误报**：`leftchar.txt / rightchar.txt / stats_left.txt` 是 README 写明的隐藏覆盖入口，加门控会破坏功能 |
| 已知限制 | net-audit 中危：房主结算卡超过 20 秒时，迟到的 `MsgEnd` 会被 `Net/NetBattle.cs:818 OnPeerEnd`（只有 `if (!Active \|\| HostEnded) return;` 守卫）当成新一局的结算；根治要给协议加局号，本版未做 |
| 产物 | DLL 1271296 字节 `107388b9cfd4882034da5cfcc6ab7f30dae40cc28428ecb9e5a04eaa662197cf`；README.txt 261967 字节 `5c6e8c3c4511718de47c2fd56b998a98198cb2220cd7291b7d8db064f364a9da`；开发包 1129254 字节 `a484bc3aa3d8bf8a5e76d04349f86a2a8affdf7df782c0c00b8399886269279a` |
| 测试 | 构建 0 警告 0 错误；`run_tests.sh` 三套全绿（engine 4/8/16 failures=0、conditions ALL OK、net SESSION OK / ALL OK） |
## 4.29.31 自制功能自查：修掉 9 个 bug（开发版）

| 项目 | 内容 |
| --- | --- |
| 需求来源 | m11400：「检查并修复自制功能目前可能存在的bug」 |
| ① 数据丢失 | `ArenaData.Custom.cs` 的 `LoadCustomContent` 一进函数就 `Clear()` 全部自制列表与索引表（原 430-440 行），随后 JSON 解析失败只写报告就 `return`（466-473）→ 内存里内容全空、游戏里词条消失；玩家再点一次「保存」就把空列表写回磁盘，**配置被永久清空**。修法：把整段 `Clear()` 挪到「确认 JSON 能读通、根节点是对象」之后，读不通就保留上一次的内容，只在 `custom_content_report.txt` 里写警告 |
| ② 删除残留 | `ArenaData.cs:572/619/668/1955` 填 `TalentById` / `BookById` / `SupportByKey` / `EquipByKey` 时从不 `Clear`，`AppendCustom*` 只改列表不动字典（`ArenaData.Custom.cs:154/219/326/741`）→ 删掉的自制技能 / 武学 / 助战 / 装备仍留在字典里，`ArenaRuntime.cs:4509 ArenaData.GetTalent` 照样取得到、战斗里照样生效。修法：新增 `PurgeCustomCatalog(int kind)`（0 助战 / 1 技能 / 2 装备 / 3 武学），四个 Append 开头先把字典里的自制条目清干净，循环里再补回还活着的 |
| ③ when=kill / end 被吞 | 编辑器 `CustomWhenKeys` 与运行时（`ArenaRuntime.cs:224` 传 `end`、`:264` 传 `kill`）都支持 6 种时机，但校验 `ArenaData.Custom.cs:621` 只认 add / round / hurt / hit → 保存后重读被改成 `add`。修法：补 `kill` / `end`，警告文案与 `WriteReport` 的写法说明同步 |
| ④ 非法 JSON | `ArenaData.Custom.Save.cs:171-188 WriteSpecial` 的逗号按「数组下标」数（`if (i > 0)`），`steps[0]` 为 null 时会写出 `[\n ,{…}]` 前导逗号 → 下次启动整个配置文件读不进来。修法：换成 `firstStep` 标志，按真正写出去的条数数逗号 |
| ⑤ 指纹漏中文 | `ArenaData.Custom.Pack.cs:38-45` 的 FNV 只混 `(byte)(text[i] & 0xFF)`，汉字高字节全丢 → 只改名字的两个包指纹相同，联机核对误判「两边一致」。修法：高、低两个字节都混（`(text[i] >> 8) & 0xFF` 也乘一次 16777619） |
| ⑥ 指纹漏折算 | `CanonicalText` 的 steps 段（`Pack.cs:74-76`、`:93-95`）只写 when / every / op / target / key / value，漏掉 `pct` / `from` / `ratio` / `duration` → 折算比例不同、其他都相同的两条内容指纹相同。修法：四个字段都进指纹 |
| ⑦ 天赋槽排序 | `ArenaRuntime.cs:4526` 与 `ArenaData.Compute.cs:509` 用 `it.Data.Id` 去 `build.Talents` 里查优先级，而自制技能的 `Data.Id` 是借用的载体 Id、`build.Talents` 的键是 `@skill:xxx` → 永远 rank 2，容易被 `MaxTalentSlots` 截掉。修法：两处都改成按字典键排（`map` 的 key），并加 `ThenBy(kv.Key)` 保顺序稳定 |
| ⑧ 往返丢字段 | `ToSkillDef`（`ArenaData.Custom.cs:911-922`）漏读 `atMaxTalents`，而 `WriteBook` 对技能也写它 → 导出再导入丢字段。修法：补一行 `def.atMaxTalents = JsonLite.TextArray(...)` |
| ⑨ 无效折算无提示 | `heal` / `stamina` / `damage` 完全不看 `st.from`（`ArenaRuntime.Custom.cs:333-353` 只用 `pct` / `value`），但校验对任何 op 都收 `from` 且不警告；`borrow` 填成自制技能也没有提示。修法：`Normalize` 里 op≠stat 且 from 非空时警告并清空、from 用 `StepIndex` 校验、`ratio == 0` 归 100；`NormalizeSkill` 对 `@` 开头的 `borrow` 给警告 |
| 已核查没问题 | `ResetCustomRuntime`（`ArenaRuntime.Custom.cs:45-56`）确实在进出竞技场与每场开战被调用；`ApplyCustomSteps` 的 when 过滤与 `_arenaRounds % every` 正确；`SaveCustomContentRaw` 五个段都用 first 标志 + 写前备份 `.before_edit.bak`；`ImportPackText` 同 id 覆盖 / 新 id 追加与上限都对；`NormalizeEquip` 会拒绝零数值装备 |
| 测试 | `tests/conditions/Program.cs` 新增「4.29.31：steps 的 kill / end / from 与 skills 的 atMaxTalents」9 条断言（含 null 槽位、`from` / `ratio` / `duration` 往返、技能 atMaxTalents 往返）；`bash run_tests.sh` 三套全绿（engine 4/8/16 failures=0、conditions ALL OK、net SESSION OK / ALL OK），构建 0 警告 0 错误 |
| 产物 | DLL 1267712 字节 SHA256 `E2186E11…0E10D3C9`（dist / release / 游戏插件目录三处同哈希）；README.txt 259561 字节 `7E2700FB…06EB312B`（四处）；开发包 1126729 字节 `D68E5000…E4C0319E`（11 项）；协议仍 v2（`MsgCustomInfo = 22` / `MsgCustomPack = 23` 未变） |

## 4.29.30 小按钮不再显示省略号 + 自制窗口改中文 + 武学送技能（开发版）

| 项目 | 内容 |
| --- | --- |
| 需求来源 | m11242：「修复本MOD部分按钮显示的是省略号的问题；调整自制窗口内的英文，将其替换成对应的中文，例如mp对应气力、HP对应血量；原游戏似乎是通过武学获得技能，通过技能获得词条，检查自制功能有没有出现错误」 |
| 省略号根因 | `UiTheme.cs:911` 的 `Button.padding = new RectOffset(8, 8, 4, 4)` 让 26 像素宽的按钮只剩 10 像素可用宽；`UiTheme.cs:811 Btn` 逐级缩字号到 9 仍放不下、高度又不够两行，就落到 `UiTheme.cs:786 Ellipsize`，单字（「＋」「×」）连一个字都放不下时直接返回「…」 |
| 省略号修法 | 新增 `_btnTight` 缓存与 `BtnTightStyle(baseStyle, fontSize)`（padding 2/2、margin 0）；`Btn` 在省略前先按紧贴边距量一遍，放得下就画原字；仍放不下但原文 ≤3 字也直接画（宁可压边框，不再显示「…」）；`Build()` 里一并 `_btnTight.Clear()` |
| 中文名 | `ArenaUI.Custom.cs` 新增 `CustomStatNames` 27 项（血量 / 气力 / 体力 / 内力 / 轻功 / 修养 / 嘴力 / 福缘 / 防御 / 道德 / 性情 / 处世 / 刀剑 / 拳掌 / 暗器 / 内功 / 抗毒 / 抗麻 / 心相 / 血毒 / 神经毒 / 捅人 / 备揍 / 暗器伤害 / 命中 / 骰子 / 攻击骰）与 `StatName` / `StatLabel` / `SpecialName` / `TalentName` 四个帮助函数 |
| 中文名落点 | 数值键按钮 → 中文；「加一项」后的行首按钮 → 「血量 hp」（认字看左、填配置按右）；折算按钮 → 「按 血量 折算」；`StepText` 的数值 / 折算 / 原版词条 / 挂载说明全部中文；载体按钮 → 技能名 + 编号；提示「填原版词条编号，例如 C301」 |
| 条件中文对照 | 生效条件示例下面补两行：`hp＝血量　mp＝气力　str＝体力　sta＝内力` / `dex＝轻功　round＝回合数　hurt＝本回合挨打`（引擎仍只认英文键，这两行是对照表） |
| 链路断点 | 原版是「武学等级表里的天賦项 → `AddBookTalentGrants` → `ArenaRuntime.AddTalents` 用 `item.Data.CombatSkillKey` 挂 `AddStateEffect`」；自制武学的 `BookInfo.Levels == null`，`AddBookTalentGrants` 在入口 `if (info?.Levels == null) return;` 直接退掉 —— 一条技能都学不到 |
| 链路修法 | `CustomBookDef` 新增 `atMaxTalents`（练满送的原版技能 Id 列表）；`ArenaData.cs AddBookTalentGrants` 开头加自制武学分枝（`IsCustomBook` → `GetCustomBook` → `level >= maxLevel` 时逐项 `into[id] += 1`），再走原来的 Levels 判断 |
| 编辑器 | 武学页新增「练满时送的技能（原版技能，练满自动学会）」列表 + 「＋ 选一条原版技能」（`_customPickMode = 6`，复用原版技能选择器）；技能 / 装备页不显示这一栏 |
| 存储 / 包 | `WriteBook` 写 `"atMaxTalents"`；`ToBookDef` 读回；`NormalizeBook` 逐项 trim、空项与「不是游戏自带的技能 Id」写进 `custom_content_report.txt`；`CanonicalText` 把 atMaxTalents 计入指纹（内容包 / 联机核对同步） |
| 代码 | `UiTheme.cs`（Btn 兜底）、`ArenaUI.Custom.cs`（中文名 / 对照表 / 新一栏 / picker mode 6）、`ArenaData.Custom.cs`（字段 + 解析 + 校验 + 摘要）、`ArenaData.Custom.Save.cs`、`ArenaData.Custom.Pack.cs`、`ArenaData.cs`（AddBookTalentGrants 分支） |
| 限制 | 自制技能仍必须借一条原版技能当载体（引擎层限制）；自制武学「练满送的技能」也必须是游戏自带的技能 Id |
| 测试 | `tests/conditions` 新增 atMaxTalents JSON 形状 7 条断言；engine 4/8/16 `failures=0`、conditions ALL OK、net SESSION OK / ALL OK；构建 0 警告 0 错误 |
| 协议 | 仍 v2（`MsgCustomInfo = 22` / `MsgCustomPack = 23` 未变） |

## 4.29.29 自制装备（第六期）+ 自制窗口排版 / 点击穿透修复（开发版）

| 项目 | 内容 |
| --- | --- |
| 需求来源 | m10964：「调整这个窗口部分文字显示不全的问题」「修复自制窗口内部分窗口没画底板，会误触背后按钮的问题」「在自制功能增加自制装备」「检查并修复目前和更新后可能出现的bug」 |
| 自制装备 | 装备页多一颗「自制…」→ 自制窗口第五个页签「装备」。字段：id / 名字 / 说明 / 分类 / 满级 / 每级数值 / 满级额外数值（没有「练满时送的词条」那一栏，因为装备不挂战前词条）。 |
| 数值怎么算 | 练到几级乘几级（perLevel × level），练满再加一份 atMaxStats；走覆盖层（与武学 / 装备 / 天赋叠加时不会互相抹掉），战斗里由 MOD 自己写进 CombatStat。 |
| 槽位 | 自制装备一律算「防具」槽（分类只用来显示），同一时间只能穿一件 —— 和原版防具一样互斥。 |
| 目录重建 | 游戏每次重建装备目录都会把自制装备冲掉，且原来的判断只看第一件有没有资产（自制装备 Data == null，会被整表清空）；现在改成看任意一件，并在每轮扫描后补回自制装备。 |
| 窗口标题截断 | 标题原来是一整句「自制内容（词条 N、武学 M、助战 K、技能 S）」塞在 470 宽里；现在标题只写「自制内容」，五类计数另起一行，放不下自动缩字号 / 省略。 |
| 提示文字截断 | 生效条件的写法提示、「这一栏空着＝战斗里看不到任何图标…」两句各拆成两行，不再被右边缘裁掉。 |
| 控件溢出 | 效果步骤卡片右侧的「持续」控件原来伸出卡片外（ValueCtl 固定占 188 宽，一行塞四个控件装不下）；改成两行：第一行「按%」+ 折算开关，第二行折算比例 + 持续。 |
| 点击穿透 | 挑原版内容的选择器原来完全没有底板，背后主窗口的「保存 / 新建 / 关闭」会透出来还能点；现在补上底板，并在选择器打开时 `GUI.enabled = false` 关掉主窗口自己的所有控件，只能点选择器。 |
| 数值栏归属 | 选人界面「自身」那栏原来把自制武学 / 技能的加成算进自己一份，导致「自身 / 武学 / 装备」三栏对不上；现在扣掉，加成统一算进「武学 / 装备」栏。 |
| 内容包 / 联机 | 内容包现在也带装备（条数、指纹、导出导入、房主「发给对面」都算）。 |
| 代码 | 新增 `CustomEquipDef`（: `CustomBookDef`）+ `@equip:` 前缀；`ArenaData.Custom.cs` 的 AppendCustomEquips / CustomEquipDelta / CustomEquipText / ToEquipDef / NormalizeEquip；`ArenaData.Compute.cs` 把装备增量合进 equipEffect 并写回 result；`ArenaUI.Custom.cs` 第五个页签与排版修复；`ArenaUI.cs` 装备页「自制…」入口与列表特例 |
| 限制 | 自制装备没有原版资产，游戏不会替它画图标或特效；数值全部 MOD 自算。 |
| 测试 | `tests/conditions` 新增 equips JSON 形状 7 条断言；engine 4/8/16 全绿、conditions ALL OK、net SESSION OK / ALL OK；构建 0 警告 0 错误 |
| 协议 | 仍 v2（`MsgCustomInfo = 22` / `MsgCustomPack = 23` 未变） |

## 4.29.28 自制内容改用原版内容示范 + 修好助战列表 / 保存刷新 / 头顶标签（开发版）

| 项 | 说明 |
| --- | --- |
| 自制助战找不到 | 修好：游戏每次重建助战目录后没把自制助战塞回去（`ArenaData.Load()` 只补了词条 / 武学 / 技能），现在补上 `AppendCustomSupports()`；列表第二行的「项目」也不再显示 0 |
| 保存后列表不刷新 | 修好：编辑器保存成功后调用 `MarkDirty()` 让列表缓存失效，助战 / 词条 / 武学 / 技能立刻更新 |
| 报告条数偏大 | 修好：`custom_content_report.txt` 与日志改成按目录里的真实条数报（清理示例后旧口径会多算） |
| 移除示例 | 早期模板自动写的 `sample_rage`（血怒）/ `sample_book`（血影心法）/ `sample_guard`（铁壁）在读配置时清掉并写回一次；只认这三个 id，玩家自己起的名不动 |
| 改用原版示范 | 新建自制词条 / 助战默认挂一条游戏自带的词条 / 助战（`DemoCarrier`），战斗里立刻能看到人物旁边那一行；编辑器「挂在人物旁边的原版词条 / 助战」一栏就是干这个的 |
| 头顶米色标签 | 移除 4.29.22 加的 `DrawCustomTags` / `DrawCustomTagColumn`（人物头顶那排米色小条），现在只靠原版效果资产显示 |
| 引擎限制 | 自制词条没有 `CombatStateEffectScriptable`，游戏不会替它画图标；要显示必须借一条原版 key —— 写进报告与编辑器提示里 |
| 代码 | `ArenaData.Custom.cs`（`SampleIds` / `IsSampleId` / `PruneSamples` / `EnsureSections` 空段 / `TemplateText` 空模板 / `WriteReport` 示范行）、`ArenaData.Custom.Save.cs`（`SaveCustomContent` 与 `SaveCustomContentRaw` 拆开、`TouchStamp`）、`ArenaData.cs`（补 `AppendCustomSupports()`）、`ArenaUI.Custom.cs`（`FirstOriginalKey` / `DemoCarrier`、保存后 `MarkDirty`、文案）、`ArenaUI.cs`（删头顶标签） |
| 测试 | `tests/conditions/Program.cs` 加空模板 7 条断言；`run_tests.sh` 全绿 |
| 协议 | 仍 v2，DLL 1255936 字节，README.txt 253687 字节 |
## 4.29.27 原版效果盘点 + 自制能力补齐（开发版）

| 项 | 说明 |
| --- | --- |
| 盘点对象 | 游戏内 dump 的 530 个词条 key（武学 / 技能 / 助战 / 词条四类），按描述里的机制关键词计数 |
| 高频机制 | 按百分比 236 条、按别的属性折算 133 条、异常状态 112 条、备揍 49、绝招 44、命中 35、连击 32 |
| 数值项 19 → 27 | 新增血毒 wpoison、神经毒 wnerve、捅人 stab、备揍 blockcut、暗器伤害 hdmg、命中 hit、骰子 dice、攻击骰 atkdice |
| 新增 pct | stat 按当前值百分比；heal / stamina / damage 按上限百分比（「恢复 30% 气血」） |
| 新增 from + ratio | 按另一项属性的百分比折算，例如按力量的 50% 加攻击 |
| 新增 duration | 限时 N 回合：数值到点自动退回、词条到点自动摘掉；0 = 永久 |
| 新增触发时机 | kill（对面倒下时）、end（本回合结束时） |
| 界面 | 步骤卡片多一排：按% / 按 X 折算 + 比例 / 持续 N 回合 |
| 做不到的 | 备揍 / 回避 / 爆击 / 绝招 / 嘴攻 / 连击的判定规则、异常状态叠层、抵挡致命 / 免疫 —— 只能整条借原版 |
| 对照表 | 同目录 `EFFECT_COVERAGE.md`（逐条写能不能做、怎么做） |
| 顺手扫 bug | from 折算分支取错左右侧（已修）、血毒 / 神经毒夹到 ≥0、旧配置缺新字段照常读 |
| 测试 | run_tests.sh 全绿；新增 4.29.27 步骤字段解析断言 10 条 |
| 协议 | 仍 v2 |
## 4.29.26 自制技能（第五期）+ 两处修复（开发版）

| 项 | 说明 |
| --- | --- |
| 需求 | m10298 四条：P5 自制技能；打开自制窗口误触背后；勾了自制武学但属性栏数值不变；更新后 bug 扫描 |
| 载体 | 自制技能没有自己的技能资产，所以借一条原版技能当「载体」（`borrow`）：游戏照常执行载体原本的招式，等级上限也跟着载体走 |
| 入口 | 「自制…」窗口第四颗页签「技能」；技能列表（选人界面第 1 页）右侧也多一颗「自制…」 |
| 数据 | 配置 JSON 新增 `skills` 段，字段与 `books` 一样（id / name / desc / type / maxLevel / perLevel / atMaxStats / atMaxSpecials）再加一个 `borrow` |
| 选载体 | 技能页顶部「载体：…」按钮 → 弹窗里搜索 / 挑一条原版技能；`borrow` 写的是原版技能 id |
| 数值 | 每级 `perLevel`、练满 `atMaxStats` 都由 MOD 自算（`CustomContentDelta`）叠进空手数值，不走游戏管线，所以不会和载体自身的效果打架 |
| 满级送词条 | 和自制武学一样：`atMaxSpecials` 里的 key 在练满后开战自动挂上 |
| 内容包 | 包格式 / 条数 / 指纹都含技能：导出、导入、房主「发给对面」都带上 |
| 修复① | 打开「自制…」窗口时没有画底板，点到窗口内部空白处会穿透到背后的按钮 —— 已补 `GUI.Box` 底板，并把窗口计入「有弹层打开」（背后按钮不再响应） |
| 修复② | 勾了自制武学、选人界面属性栏数值不跟着变 —— 原来自制武学没有 Book 资产，只进了战斗内计算；现在 `Compute` 里把自制武学 + 自制技能的 19 项增量直接叠进面板数值 |
| 修复③ | 扫 4.29.18–4.29.25 新代码：`IsCustomKey` 会把 `@sup:` / `@book:` / `@skill:` 误判成自制词条；`MergeTalentItems` 里天赋 Data 为空会空引用 —— 都已修 |
| 代码 | `ArenaData.Custom.cs` 的 skills 解析与 `AppendCustomSkills` / `CustomContentDelta`、`ArenaData.Custom.Save.cs` 写回、`ArenaData.Compute.cs` 叠加、`ArenaRuntime.Custom.cs` 满级送词条、`ArenaUI.Custom.cs` 技能页签与载体选择器 |
| 测试 | `tests/conditions/Program.cs` 新增 4.29.26 节（skills JSON 形状）；`run_tests.sh` 全绿 |
| 协议 | 仍 v2；自制内容只在本机生效 |

## 4.29.25 自制助战（第四期）：能造原版没有的助战（开发版）

| 项 | 说明 |
| --- | --- |
| 需求 | 「P3 → P4 → P5」里的 P4（自制助战），来源 m10120 |
| 入口 | 「自制…」窗口顶部页签「助战」；助战列表（第 3 页）右侧也多一颗「自制…」 |
| 数据 | 配置 JSON 里新增 `supports` 段，写法与 `specials` 完全一样（id / name / desc / copies / trigger / expire / baseEffects / steps） |
| 触发 | `trigger` 留空＝开战就挂上；写 `hp<50`、`foehp<30`、`once+…`、`every3+…` 等＝条件满足才挂 |
| 目标 | 勾「对对方」＝挂到对手身上（按对面那一边算），否则挂自己 |
| 原版效果 | `baseEffects` 里填原版助战 / 词条的 key，会真的通过 `AddStateEffect` 挂上，图标由游戏自己画 |
| 步骤 | 与自制词条共用步骤引擎：加数值（走覆盖层不抹武学装备天赋）/ 回血 / 回气 / 扣血 / 挂原版词条 |
| 老配置 | 没有 `supports` 段时自动补示例「铁壁（示例）」（原文备份 `.before_sections.bak`），当场生效 |
| 内容包 | 包格式 / 条数 / 指纹都含助战：导出、导入、房主「发给对面」都带上 |
| 代码 | 新增 `ArenaData.Custom.cs` 的 supports 解析与 `AppendCustomSupports`、`ArenaRuntime.Custom.cs` 的 `AddCustomSupport`、`ArenaUI.Custom.cs` 的助战页签与「原版助战」选择器 |
| 测试 | `tests/conditions/Program.cs` 新增 4.29.25 节（supports JSON 形状）；`run_tests.sh` 全绿 |
| 协议 | 仍 v2；自制内容只在本机生效 |
## 4.29.24 内容包：自制词条 / 武学能导出分享，联机自动核对（开发版）

| 项 | 说明 |
| --- | --- |
| 入口 | 「自制…」窗口第二排「导出包」「导入包」；导出写到 `BepInEx/config/packs/pack_日期_时间.json`，导入从同一目录挑 |
| 包格式 | 与主配置同形（`schema` / `specials` / `books`，另加 `kind`、`name`）——整份配置文件改名也能当包发 |
| 导入规则 | 同 id 以包内为准（覆盖）、新 id 追加；写回配置前备份 `.before_edit.bak`，写完当场重读 |
| 联机核对 | 握手时互报条数 + 指纹（新消息 `MsgCustomInfo = 22`），不一致时状态栏写「我 N 条 / 对面 M 条」 |
| 联机同步 | 房主点「发给对面」→ `MsgCustomPack = 23` 整包（上限 24000 字）；客端收到直接合并进本地配置，当场生效 |
| 代码 | 新文件 `ArenaData.Custom.Pack.cs`（`BuildPackJson` / `ImportPackText` / `CustomFingerprint` / `ExportPackAuto` / `ListPacks`）；`NetSession.SendCustomInfo` / `SendCustomPack` |
| 测试 | net 工程新增 9 条断言（互报条数指纹、一致 / 不一致、整包收发）；`run_tests.sh` 全绿 |
| 协议 | 仍是 v2，新增消息号 22 / 23，仅 4.29.24 之间使用 |

## 4.29.23 选人界面「自制」编辑器 + 自制词条能挂原版效果（开发版）

| 项 | 说明 |
| --- | --- |
| 入口 | 词条页右上「自制…」、武学页右上同样的「自制…」；弹窗里左列是条目，右边是字段 |
| 能做什么 | 新建 / 修改 / 删除自制词条与自制武学：名字、id、说明、可叠加、生效条件、效果步骤、每级加什么、满级送什么 |
| 保存 | 写回 `BepInEx/config/lom.cricketarena_custom_content.json`，写前备份 `.before_edit.bak`；保存后当场重读，不用重启 |
| 原版效果资产 | 自制词条新增「借用的原版效果」：从原版词条列表挑一条挂上，游戏自己的词条图标与生效逻辑就会出现（`baseEffects` 走 `AddSpecial` → `AddStateEffect`） |
| 效果步骤 | 开战一次 / 每 N 回合 / 挨打时 / 打中时 × 自己 / 对面 × 加数值 / 回血 / 回气 / 扣血 / 挂原版词条，每步下面有中文复述 |
| 自制武学 | 每级加的数值、练满再额外加的数值、练满送哪条自制词条都用按钮加减，不再手写 JSON |
| 代码 | 新文件 `ArenaUI.Custom.cs`（编辑器窗口 `DrawCustomWindow` / `DrawCustomBody` / `DrawCustomPicker`）、`ArenaData.Custom.Save.cs`（`SaveCustomContent`、`NewCustomSpecialId`、`NewCustomBookId`）、`JsonWrite.cs`（`JsonWrite.Quote` 转义） |
| 测试 | conditions 工程新增「JsonWrite 转义能被 JsonLite 原样读回」5 条断言；`run_tests.sh` 全绿 |
| 协议 | 仍 v2，联机两边都用 4.29.23 |
## 4.29.22 修好「升级后看不到示例武学」+ 自制词条贴上人物头顶（开发版）

| 项 | 说明 |
| --- | --- |
| 现象 | 4.29.21 升级后「武学」列表空着、报告写「可用武学 0 条」，找不到「血影心法（示例）」 |
| 根因 | 模板只在「配置文件不存在」时写；老玩家的文件早就存在，里面没有 `books` 段 |
| 修法 | 启动时发现没有 `books` 段就自动补一段示例，原文先备份成 `lom.cricketarena_custom_content.json.before_books.bak` |
| 补一次即止 | 补过之后不再动文件；自己写的书照常生效 |
| 头顶标签 | 自制词条没有原版效果资产，游戏画不出图标；现在战斗里在人物头顶画米色小标签（左你 / 右对面，每边最多 6 个） |
| 只显示 | 标签不影响任何数值与判定；没勾选的自制词条不出现 |
| 搜完记得清 | 列表右上那行是搜索框，搜过「血影」要清掉才看得到全部条目 |
| 产物 | DLL 1213440 `b34bfb0f…7c849470bfac4b`；README.txt 245713 `592feebd…0cb0e9149d`；包 `CricketArena_4.29.22.zip` 1102631 `97f85c31…33eec4c2f` |
| 协议 | 仍 v2，两边都用 4.29.22 |
## 4.29.21 自制武学（第二期）+ 修好自制词条数值跨局叠加（开发版）

| 项目 | 内容 |
| --- | --- |
| 需求 | 玩家能造原版没有的武学，并设置「练到满级获得 / 减少什么」（`m09023` 第二条） |
| 配置 | 还是 `BepInEx/config/lom.cricketarena_custom_content.json`，新增 `books` 数组 |
| 字段 | `id` / `name` / `desc` / `type` / `maxLevel` / `perLevel` / `atMaxStats` / `atMaxSpecials` |
| 每级 | `perLevel` 每升一级加一次；键同「数值」页 19 项（hp / mp / str / sta / dex / training / talk / fate / def / karma / disp / beh / sword / fist / wpn / inner / pres / pares / mental） |
| 满级 | `atMaxStats` 只在练满时加；`atMaxSpecials` 是满级送的词条，可填原版 key，也可填 `@自制词条` |
| 生效通道 | 「MOD 自算」：`AddCustomBookEffect` 在算数值时叠进「武学那一份」；不写游戏题库、不写存档里的原版武学数据 |
| 满级词条 | `AddCustomBookSpecials` 在开战挂完 `build.Specials` 之后、去掉禁用词条之前跑，禁用列表一样管得住 |
| 列表 | 自制的书以 `@book:<id>` 进 `ArenaData.Books`，武学列表照旧显示名字与 `Lv 0/10`，说明行由 `CustomBookSummaryText` 拼 |
| 修 bug | 自制词条 `op=stat` 的加成以前走 `SetLiveOverride` → `build.Overrides`（跨局累积：武力 90 → 110 → 130）；现在记在 `_customStatL/_customStatR`，每局 `ResetCustomRuntime()` 清零 |
| 旧值 | 上一版叠进 `Overrides` 的值还在人物方案里，数值页点「取消覆盖」清掉即可 |
| 模板 | 新增 `sample_book`（血影心法：每级武力 +3、气力上限 +2，满级 +50 血并送「血怒（示例）」） |
| 测试 | tests/conditions 的 JSON 一节新增 books 断言（嵌套对象 / `atMaxSpecials` 字符串数组），ALL OK；engine 4/8/16 与 net 全绿 |
| 协议 | 仍是 v2，联机两边都用 4.29.21 |
## 4.29.20 修好「血怒（示例）」不出现：换成 MOD 自带的 JSON 解析器（开发版）

| 项目 | 内容 |
| --- | --- |
| 现象 | 词条页输入「血怒」列表是空的，顶部统计「词条 0 条」；报告写「可用词条：0 条；警告：0 条」 |
| 根因 | 模板交给 Unity 自带的 JsonUtility 解析，这台机器上它读出了 0 条定义又不抛异常（日志只剩「自定义词条 0 条（警告 0 条）」），所以列表空白 |
| 修法 | 新增 JsonLite.cs（MOD 自带解析器，纯 System，不依赖 Unity），LoadCustomContent 改成用它手工映射；JsonUtility 只剩「保存的人物方案」那一处 |
| 报错 | 语法错会写「第 N 个字符附近：xxx（这里读到「…」）」，报告里多一行「文件 N 字；读到 M 条定义」 |
| 容错 | 手写常见的多余逗号、键名大小写写成 Specials / ID、数字当文本都能读 |
| 测试 | tests/conditions 新增「自定义内容 JSON 解析（4.29.20）」一节（模板 JSON 形状 / 容错 / 报错带字符位置），ALL OK |
| 顺带 | 这个解析器后面给「内容包」导入导出（P3）复用 |
| 协议 | 仍是 v2，联机两边都用 4.29.20 即可 |

## 4.29.19 修好自制词条：首次生成模板 / 改完 JSON 都当场生效（开发版）

| 项 | 内容 |
| --- | --- |
| 问题 | 4.29.18 第一次启动只把模板写出来就 `return` 了，同一个游戏进程里刚写出的那份模板没有被读进来 —— 词条列表里自然找不到示例「血怒（示例）」。 |
| 修复 | `LoadCustomContent()` 的模板分支去掉 `WriteReport(warns, 0); return;`，写完模板继续 `File.ReadAllText` 走正常解析。 |
| 热重载 | 新增 `ArenaData.ReloadIfChanged()`（比 `_customStamp` 与文件 mtime，`Time.realtimeSinceStartup` 节流 1 秒）、`CustomVersion`；`ArenaUI.DrawSpecialList` 开头重读并 `MarkDirty()`，`ArenaRuntime.ChangeBuild()` 也顺手查一次 —— 改完 JSON 不用重启游戏。 |
| 去残留 | `AppendCustomSpecials()` 先清掉 `Specials` 里 `IsCustomKey(Key)` 的旧条目再追加，热重载后不会重复、已删掉的词条也不会留在列表里。 |
| 探针 v2 | `custom_probe.txt` 追加 `MartialLevelData`、`MartialStatReference`、`ItemData`、`BookLevelStatConvertData`，以及 `MartialType` / `MartialFactionType` / `GameStat.StatType` 三个枚举的取值；`FieldType()` 自动剥数组 / 泛型一层，`DumpEnum()` 打印成员与值。 |
| 测试 | `bash run_tests.sh` 三套全绿（engine 4/8/16 `failures=0`、conditions `ALL OK`、net `SESSION OK / ALL OK`）；修复本身无单测（`JsonUtility` 脱离不了 Unity），靠游戏内实跑。 |
| 协议 | 未改，仍 v2、消息号不变；两边都用 4.29.19 即可。 |
| 产物 | DLL 1198080 字节 `FDD07499…C983F894EA`；README.txt 242344 字节 `E3B4E3EB…23856834DA` 四处同哈希；开发包 `CricketArena_4.29.19.zip` 1094049 字节 `37B761E1…A70C18345A4752`（11 项，包内 rollback 仍 4.23.95）。 |
## 4.29.18 自制词条（第一期）：能造原版没有的词条（开发版）

| 项 | 说明 |
| --- | --- |
| 需求 | 用户 m09023 第二条：让玩家在本 MOD 内自定义原游戏里不存在的技能 / 武学 / 助战 / 词条（例：自己定一部武学，满级让人物获得 / 减少某些属性）；用户 m09102 指定先做 P0（调研）+ P1（词条 MVP）。方案全文见 [CUSTOM_CONTENT.md](CUSTOM_CONTENT.md)。 |
| 配置文件 | `BepInEx/config/lom.cricketarena_custom_content.json`（`Plugin.CustomContentPath`）。首次启动自动写出模板，里面带示例词条 `sample_rage`（血量低于五成时力量 +20，每两回合回 15 点气）。 |
| 词条命名 | `@` 开头即自制（`ArenaData.CustomPrefix` / `IsCustomKey`）。加载后以 `SpecialInfo { Key = "@id" }` 追加进 `ArenaData.Specials`，列表、存档、生效 / 失效条件触发器全部复用现有通道，不用改界面。 |
| 步骤字段 | `when`：`add`（开打一次）/ `round`（每 `every` 回合）/ `hurt`（挨打那回合）/ `hit`（打中对面那回合）；`op`：`stat` / `heal` / `stamina` / `damage` / `effect`；`target`：`self` / `foe`；另有 `key` / `value` / `every`。 |
| stat 语义 | 走 `ArenaData.OverrideIndex` + `ArenaRuntime.SetLiveOverride`，只改 MOD 覆盖层，武学 / 装备 / 天赋三份加成不会被冲掉；值夹取 0~99999，改血量时当前血量跟着夹。 |
| heal / stamina / damage | 直接写 `ctl.Stat.Data.CurrentHealth` / `CurrentStamina` 后 `ctl.SetStat(d)`；游戏没有可用的回血 API；`damage` 血量保底 1。 |
| effect | `ResolveEffectKey(key, out eff)` 后 `RunCoroutine(tgt.AddStateEffect(use, 0))`，只认游戏里已有的状态效果 key。 |
| 报告 | 每次开打写 `BepInEx/plugins/CricketArena/custom_content_report.txt`：加载几条、哪条错（id 重复 / 未知数值名 / 未知 op / 未知 when / 未知 target）。 |
| 代码 | 新增 `ArenaData.Custom.cs`（定义 / 加载 / 校验 / 报告 / 模板）、`ArenaRuntime.Custom.cs`（步骤执行 + 回合与受击钩子）、`ArenaProbe.cs`（P0 探针）；接入 `Plugin.Awake`、`ArenaData.Build`、`ArenaRuntime.AddSpecial` / `EvaluateSafeConditions` / 受击采样 / `WrapStartRound`、`ArenaRuntime.Specials.cs` 的两个重置函数。 |
| 探针（P0） | 启动时写 `BepInEx/plugins/CricketArena/custom_probe.txt`：反射 dump `Book`、`Book.LevelData` 元素类型、`MartialModifyStat`、`MartialLevelupStat`、`GameStat` 的构造器与字段清单，只读不写，供下一期「自制武学」判断可行性。 |
| 测试 | `tests/conditions/Stubs.cs` 补 `ArenaRuntime.ResetCustomRuntime()` 桩；`bash run_tests.sh` engine 4/8/16 `failures=0`、conditions `ALL OK`、net `SESSION OK / ALL OK`。自制词条本身没有单测（测试工程不编这两个新文件，`JsonUtility` 也脱离不了 Unity）。 |
| 协议 | 未改，仍 v2、消息号不变；自制内容只在本机生效。 |
| 产物 | DLL 1195520 字节 `2E5C8D6F…98751D0`；README.txt 241141 字节 `B777A17E…185B82B`；开发包 `CricketArena_4.29.18.zip` 1092384 字节 `70CBE82D…5E1E35E`（11 项，包内 rollback 仍 4.23.95）。 |
## 4.29.17 条件窗口能判「对手」的血与气（开发版）

| 项 | 说明 |
| --- | --- |
| 一句话 | 用户 m09023「在词条、助战的条件设置窗口增加根据对方的血量、气生效失效的条件……」—— 条件引擎新增 `foehp` / `foemp` 两个指标并允许「指标与指标互相比较」，条件窗口加一排「对手条件」按钮，原有按钮与文字排版未动。 |
| 来源 | 用户 m09023（第一条需求） |
| 引擎 | `ArenaRuntime.cs`：`ConditionMet(ctl, expr, hurt, owner)` / `ConditionClause(ctl, expr, hurt, owner)` 多带一个 `owner`，判的是「判定对象」时仍能取回发起者；新增 `StaminaPct(c)`、`MetricPct(ctl, name, owner, out v)`（hp / mp / round / foehp / foemp / foe）、`TryCondValue(rhs, ctl, owner, out val)`。`ArenaRuntime.Supports.cs` 四处调用同步补 `owner`。 |
| 两边互相比 | 比较号右边不再只能是数字：`mp>foemp`、`hp>foehp+10`、`mp>foemp-20`、`foehp<30` 都认（`TryCondValue` 解析「指标±偏移」）。这些写法可跟 `&` / `|` 混写，也可跟 `once+` / `every3+` / `while+` 前缀组合。 |
| 「对面」指哪边 | `foehp` / `foemp` = `FoeOf(owner)` 的另一侧：默认（生效对象=自己）就是敌人；勾了「生效对象：对方」时条件本来判的就是对面，这时 `foehp` 反而指自己 —— 帮助框已写明「那种情况直接写 `hp<30`」。 |
| 界面 | `ArenaUI.DrawCondEditor`：窗口高度 `700 → 760`（`condK` 分母同步、小窗口仍按比例压缩）；新增 `IsCondPrefix` / `CondAppend`，点「对手条件」按钮时按「纯触发词（once / each / 持续 / everyN…）用 `+`、其它用 `&`」接到生效条件后面，已包含该写法就不重复追加。 |
| 新按钮 | 生效条件下方一排：`我方气>对面`→`mp>foemp`、`我方血>对面`→`hp>foehp`、`对面血<50%`→`foehp<50`、`对面血<30%`→`foehp<30`、`对面气<30%`→`foemp<30`（5 颗合计约 560px，可用宽 640px，固定 1 行）；失效条件那排另加 `对面血<30%` / `对面气<30%`。 |
| 排版 | 新增行只占 1 行（`yFoe = 112f + r1 * 34f`、`yHold = yFoe + rF * 34f + 6f`），其余控件全部由 `r1` / `rF` 顺延；失效按钮由 1 行变 2 行后帮助框仍有约 106px（h=760）、约 92px（h=700），底部四个按钮仍在 `yMax-56`，无重叠。 |
| 文案 | `PreviewCondition` / `TryEvalExpr` / `AuditCondSide` 三处提示补 `foehp / foemp`，体检不再把新写法当「看不懂」；帮助框补「怎么写」与「生效对象=对方时的反直觉之处」两段。 |
| 测试 | `tests/conditions` 新增「对手条件」9 条断言（`foehp<30` / `mp>foemp` / `mp>foemp+20` / `once+foehp<30` / `every3+mp>foemp` / `while+hp>foehp` / `CondText` 两条 / 不被误认成 afterN）；engine 4/8/16、conditions、net 全绿。 |
| 协议 | 未改动：联机仍是 v2、消息号没变，单机直接生效。 |

## 4.29.16 联机收尾：输入法、面板提示、延迟与投票兜底（开发版）

| 项 | 说明 |
| --- | --- |
| 一句话 | 用户 m08641「将剩下发现的问题都修复掉」—— 把上一轮体检里剩下没动的聊天输入法、面板提示、延迟显示、投票发送失败、关闭连接收尾一次清掉。 |
| 来源 | 用户 m08641 |
| 聊天回车发半截拼音（根因） | `NetChat.TickTyping()` 收到回车直接 `Send`，从不看输入法状态。选人界面的搜索框早有 `UnityEngine.Input.compositionString` 判断（`ArenaUI.cs:190`），聊天框漏了。现在新增 `ImeComposing()`，组字中回车直接 return。 |
| 键盘换了打不进字（根因） | `HookKeys()` 用 `_keysHooked` 只挂一次；`Keyboard.current` 换对象（蓝牙键盘掉线重连、InputSystem 重新枚举设备）后字符还往旧键盘的事件送。现在 `_kb != Keyboard.current` 就 `UnhookKeys()` 再重挂，`Reset()` 时也退订。 |
| 面板按钮提示看不见（根因） | 面板里 20 多处提示写的是 `ArenaRuntime.ConfigStatus`，而 `ArenaUI.DrawConfig` 在面板打开时提前 return，那行根本不画。现在 `DrawNetPanel` 把它并进底部状态行（跟 `LastError` / `Status` 并列）。 |
| 延迟乱跳 | `Rtt` 是单次往返，网络抖一下就跳几百毫秒。新增 `RttAvg`（四拍平滑：`RttAvg = RttAvg < 0 ? Rtt : (RttAvg * 3 + Rtt) / 4`），面板显示平滑值，`ResetLink()` 清空。 |
| 投票发不出去（根因） | `SendNextWant()` 以前不看 `Link.Send` 的返回值，链路断了也把 `WantNext` 记下，两边干等 60 秒兜底。现在发不出去就撤回选择，并写明「这一手没发出去…点「不等了」回选人界面」。 |
| 关闭连接 | `NetLink.Close()` 关完 socket 后 `Join(200)` 读线程并清掉 `_reader`；反复重连不再积线程，旧连接也不会往 `_inbox` 里塞包。 |
| 死消息号 | `MsgRoundAck = 9` 全仓无人收发，保留声明并注明「占号别复用」。 |
| 教程文案 | 联机教程里「一局打完会退回大厅」改成现在的「两边都选一样才继续」。 |
| 死代码 | `CricketArena.csproj:50` 排除的 `ArenaNet.cs / ArenaNet.Relay.cs / ArenaRuntime.Net.cs / ArenaUI.Net.cs` 是 4.23.85 摘掉的老联机界面，注释已写明「恢复时去掉这行即可」—— 保留不动。 |
| 测试 | 新增「结果窗：发不出去就不算选过 / 要说明白」「延迟：断开后平滑值清空」三条断言；engine 4/8/16、conditions、net 全绿。 |
| 协议 | 仍是 v2，消息号没变；两边都要 4.29.16，否则握手提示版本不一致（房间不毁）。 |
## 4.29.15 联机修 bug：重连误判、房间列表卡住、结果窗关不掉、聊天抢键盘（开发版）

| 项 | 说明 |
| --- | --- |
| 一句话 | 用户要求「检查并修复更新后可能出现的bug」—— 重点复查 4.29.11~4.29.14 动过的联机代码，找出并修掉 6 个真问题。 |
| 来源 | 用户 m08486「检查并修复更新后可能出现的bug」 |
| 重连时好时坏（根因） | 4.29.12 把连接搬到后台线程后，连接结果记在两个全局静态量 `_connDone/_connOk` 上；上一次的连接线程晚一拍收尾，会把刚发起的新连接标成「已完成且失败」，`TickConnecting` 于是把新链路当超时关掉。现在结果记在每条 `NetLink` 自己身上（`ConnectDone`/`ConnectOk`）。 |
| 房间列表卡住（根因） | 4.29.14 只修了开房失败（`Closed`→`Off`），进房连不上仍然停在 `Closed`，而房间浏览只在 `Off` 时才会建。现在连不上也回 `Off`，并在 `NetUI.DrawNetPanel` 里补调一次 `NetGlue.OnPanelOpened()`（幂等，每帧调也安全）。 |
| 结果窗关不掉（根因） | 结算窗开着时对面掉线又重连：`ResetLink()` 清掉了 `InResult`，重连后状态回到 `Lobby`（`Live` 为真）—— 投票按钮不显示，60 秒兜底又只在 `InResult` 时跑，两边永久停在「马上回到选人界面」。新增 `NetSession.CloseStaleResultWindow()`（握手成功即收窗），`DrawNetResult` 分支补齐：投票要求 `Live`，断线给「返回选人界面」，其它情况给「回到选人界面」按钮。 |
| 死房间（根因） | `EndBattleToLobby` 只挡 `Role==None / Off / Closed`，链路断了但状态是 `Listening` 时照样改成 `Lobby` —— 这个状态没人去 accept，房主就成了谁也连不进来的死房间。现在链路没了就留在 `Listening` 等重连。 |
| 聊天抢键盘 | `NetChat` 的 `_typing` 只在「点在窗内」时更新，点完聊天框再去点技能 / 底栏，键盘输入仍被聊天吃掉，回车会把半截话发出去。改成点聊天窗外面就交还键盘。 |
| 聊天贴底 | 4.29.14 的「来新话就贴底」会把正在翻旧记录的人拽回最新；现在只有自己发出去的话才贴底。 |
| 协议 | 仍是 v2，消息号没变；两边都要 4.29.15，否则握手提示版本不一致（房间不毁）。 |
## 4.29.14 联机打磨：聊天记录能滚、对手比分查得到、开房失败不再卡死房间列表（开发版）

| 项 | 说明 |
| --- | --- |
| 一句话 | 按体检报告的第三组「打磨」收尾：聊天框的滚动条以前是假的、跟同一个对手的历史比分遇到长名字就查不到、开房失败一次房间列表就再也不刷新；本版把这批都修掉。 |
| 来源 | 用户 m08340「继续按顺序完善远程联机」（延续 m07841 的联机体检报告与 m07952「按顺序开工」） |
| 聊天滚动（根因） | `Net/NetChat.cs` 的 `DrawChat` 只把最后 `ShowLines`（5）条排进 `GUI.BeginScrollView`，内容高度也按 5 行算（`show * 19f + 2f`），滚动范围恒等于可视高度 —— 滚动条拖不动，前面说的话永远看不到。现在内容高度按整份记录算（`_log.Count * 19f + 2f`），全部条目都排进去，一屏 7 行；新增 `_stick`：来新话自动贴底，你往上翻时自动松开，翻回最底又跟上。 |
| 战绩查不到（根因） | `Net/NetRecord.cs` 的 `Record` 把对手名截到 16 字再存进 `_vs`，而 `VsSummary` 拿完整 `PeerName` 去查 —— 名字超过 16 字（或带制表符）就永远查不到，结算窗那行「对 XX 几胜几负」一直空着。新增 `PeerKey`（去空白 / 去分隔符 / 截 16 字），记录与查询共用。 |
| 清空战绩 | `NetRecord.Clear()` 以前只清内存，重启游戏又读回来；现在顺手 `Save()` 一份空文件。 |
| 开房失败卡列表（根因） | `NetSession.StartHost` 端口被占用时把 `State` 停在 `Closed`，而 `Net/NetGlue.cs` 的房间浏览只在 `State == Off` 时才会建 —— 失败一次，联机面板的房间列表就再也不刷新。改成回 `NetState.Off`。 |
| 其它加固 | 开战请求发不出去（连接刚好断）时直接提示「没发出去」，不再把按钮切成「取消开战请求」；`MsgStartOk` 增加 `State != Lobby` 守卫（迟到 / 重复的同意包不会把已开打的局再开一次）；`Handle` 加 `default` 分支记日志；房主接受新连接前先关掉上一条残留连接。 |
| 协议 | 仍是 v2，消息号没变；两边都要 4.29.14，否则握手提示版本不一致（房间不毁）。 |

## 4.29.13 联机窗口排版：「请求开战」说明挪到按钮下面、空房间提示重新折行（开发版）

| 项 | 说明 |
| --- | --- |
| 一句话 | 按用户给的两张截图，把联机面板里两处挤着显示的说明重新排了一遍；顺手把发包线程的唤醒方式改掉（不再每包白等 15 毫秒）。 |
| 来源 | 用户 m08168–m08170 的两张截图 + 「将联机窗口这句话放在请求开战按钮的下方；如第2张图所示，调整这句话的排版，使其更加协调；继续下一步」 |
| 开战说明（根因） | `Net/NetUI.cs` 里那句「对面报角色后就能请求；他要先点「同意开战」，两边都同意才开打」原先挂在按钮右侧的窄条里（`new Rect(lx + 200f, win.y + 360f, lw - 200f, 44f)`），宽度只剩 `lw - 200f`，被折成三行还紧贴按钮。 |
| 修法一 | 说明挪到按钮正下方整行铺开：`new Rect(lx, win.y + 402f, lw, 40f)`，文案手动断两行；同时新增 `leftBot`（房主非对战时 `win.y + 446f`，其余 `win.y + 398f`），「对战模式」的下限改成 `Mathf.Max(win.y + 404f, leftBot + 8f)`，不会再和说明叠在一起。 |
| 空房间提示 | 房间列表里「没扫到房间。同一个局域网里会自动出现；异地联机请切到上面的「樱花映射」。」改成两行（`\u2060没扫到房间：同一个局域网里会自动出现，\n\u2060异地联机请切到上面的「樱花映射」。」），高度 40 → 44，末尾句号不再单独掉一行。 |
| 发包唤醒 | `Net/NetLink.cs` 的写线程原来是 `Thread.Sleep(2)` 轮询队列，Windows 上实际会睡满 15 毫秒，每一包都白等一个调度周期（ping 往返、开战握手都慢一拍）。改成 `AutoResetEvent _sendSignal`：`Send` 入队后 `Set()`，写线程 `WaitOne(50)`，有包立刻醒。 |
| 测试 | 发送改异步后 `SessionTest.ManualFlow` 有时读不到对面的换招（包还在队列里），补了 `PumpUntil(() => NetSession.HasPeerPick, 3000)`；net 连跑 5 次 `SESSION OK`。 |
| 协议 | 消息号与 `NetProto.Version` 都没变（仍 v2），只改界面与发送线程调度；两边都要 4.29.13（一旧一新时握手会提示版本不一致，房间不毁）。 |
| 验证 | 插件 Release `-t:Rebuild` 0 警 0 错；`bash run_tests.sh` 全绿（engine 4/8/16 `failures=0`、conditions `ALL OK`、net `SESSION OK`）。 |
## 4.29.12 远程联机加固：不卡界面、掉线不毁房、结算窗能退出（开发版）

| 项 | 说明 |
| --- | --- |
| 一句话 | 按联机体检报告的 P0 → 战斗一致性 → 打磨顺序，把远程联机的底盘加固了一遍：发包与连接都不再卡界面；对战中掉线不再把房间关掉；结算窗 60 秒兜底并能手动退出；换招一致性、回合上限判定、连战换场等几处一致性问题一并修掉。 |
| 来源 | 用户 m07952「按顺序开工」（依据 m07951 交付的联机体检报告：P0 四条 → 战斗一致性四条 → 打磨若干） |
| 发包卡顿（根因） | `NetLink.Send` 原来在主线程 `lock (_sendLock)` 里直接 `_stream.Write` + `Flush`，net472 默认无写超时：对面不收数据（切窗口、隧道抖动、后台化）时主线程跟着卡住，游戏假死。 |
| 修法一 | 发送改成 `ConcurrentQueue<byte[]>` + `CricketNetWrite` 后台线程；`Send` 只入队（队列上限 128 帧，超了判「发送积压太多」并 Close），`Adopt` 时设 `SendTimeoutMs = 5000` 的 `WriteTimeout`；`Close()` 让写线程把队列里剩下的 `MsgBye` 发完再关。 |
| 连接冻界面（根因） | `NetSession.BeginJoin` 在主线程 `new NetLink().Connect(..., ConnectTimeoutMs)`（含同步 DNS，最多 15 秒），失败后重连还要再僵三次。 |
| 修法二 | 连接搬到 `CricketNetConnect` 后台线程，`BeginJoin` 立即返回；`Tick` 的 `State == Connecting` 分支走新 `TickConnecting()`：成功 → 发 `MsgHello` 进握手；失败 → 扣重试次数、`Reconnecting` 退 2 秒再连，次数用完才 `Closed`；`Stop()` 会关掉后台还在连的那个 Link。 |
| 掉线毁房（根因） | `OnLinkLost` 以前一律 `Stop()`：房间码、Listener、Discovery 全丢，只能重开房；对战中掉线时那句提示还写着「这一局按本机继续算」。 |
| 修法三 | 对战中掉线：房主 `ResetLink(); Role = Host; State = Listening;`（房间码保留、继续广播）等对方重连；客端 `_retries > 0` 且还记着 `_joinHost` 时转 `Reconnecting` 自动重连三次，都不成才 `Stop()`。 |
| 结算窗卡死（根因） | 4.29.11 的 `BeginResult()` 既没超时也没出口，对面不选（走开、掉线、没看见）就一直停在结算窗。 |
| 修法四 | `BeginResult()` 幂等 + 置 `_resultDeadline`（`ResultTimeoutSec = 60f`）；新增 `ResultSecondsLeft` 与 `LeaveResult(status)`；`Tick` 里 `TickResultTimeout()` 到点自动回候场；`DrawNetResult` 在 `inResult` 时多一颗 220x36 的「不等了，回选人界面（N 秒）」按钮（窗口 320 → 352 高）。 |
| 换招一致性 | `Patches.cs` 提交前那层 `SanitizePick` 以前在已经发过招之后还会再改写一次，可能导致「发给对面的」和「自己打出去的」不是同一招；现在只在还没发包时（`NetBattle.SubmitPending` 为假）才校正，`NetBattle` 为此新增 `public static bool SubmitPending`。 |
| 超时可见 | `NetBattle.Exchange` 等不到对面换招时补一条 `NetChat.Notify("第 N 回合：对面没回招，这一回合各打各的（他可能掉线了）")`，不再是悄悄各打各的。 |
| 连战残留 | `ArenaRuntime.NetChainNextRound()` 换场时清 `NetSession.HasPeerPick / PeerPickRound / PeerPickAction`，避免上一场没被消费的那一手被下一场拿去比。 |
| 回合上限 | `ArenaRuntime.Rules.cs` 的 `CheckRoundLimit` 在联机里只由房主判（`if (NetSession.InBattle && !NetSession.IsHost) return;`），客端等房主的 `MsgEnd` 结算，避免两边各判各的。 |
| 连战打完 | `OnGameOver` 的 `ChainOn` 分支不再绕过投票窗直接 `ReturnToLobbyAfterBattle()`，改成 `NetSession.BeginResult()` + `NetResult = true`，与其他结算一致。 |
| 版本不一致 | `Handle` 的 `MsgHello` 版本不等分支由 `Stop()` 改成 `ResetLink(); Role = Host; State = Listening;`：房间保留，提示「两边换成同一版，房间还开着，换好再让他连」。 |
| 战绩 | `NetRecord.EnsureLoaded` 读失败改成 `_loaded = false` 下次重读；`Save()` 改成先写 `p + ".tmp"` 再 `File.Move` 覆盖（原子写，断电不会写坏）。 |
| 协议 | 消息号与 `NetProto.Version` 都没变（仍 v2），改的都是时序与兜底；但两边都要 4.29.12 —— 一旧一新时握手会提示版本不一致（房间不毁）。 |
| 验证 | 插件 Release `-t:Rebuild` 0 警 0 错；`bash run_tests.sh` 全绿（engine 4/8/16、conditions 九组、net「SESSION OK」；测试侧 `Peer` 新增 `HasPumping` 以适配后台线程发送）。 |

## 4.29.11 联机：开战请求能取消 + 打完一局先问「再战还是调整」（开发版）

| 项 | 说明 |
| --- | --- |
| 一句话 | 联机两处体验 + 顺带查 bug：房主点「请求开战」以后那颗按钮变成「取消开战请求」，点一下就能撤回、回去改人物；一局打完不再 2.5 秒自动弹回选人界面，改成停在结算窗里，两边各选「再战 / 调整」，选同一样才继续。 |
| 取消开战（根因） | `ArenaUI.cs` 主选人界面底栏与 `NetUI` 联机面板里的开战按钮点下去只走 `NetSession.AskStart()`（`StartAsked = true`），协议里没有任何「撤回」消息，客端的 `PeerAskedStart` 也只有 `MsgStartOk` 能清 —— 所以点了就只能干等。 |
| 修法一 | `NetProto` 新增 `MsgStartCancel = 20`；`NetSession.CancelAskStart()` 清 `StartAsked / PeerAskedStart / AutoRematch` 并给客端发取消消息；host 按钮在 `StartAsked` 时文案变「取消开战请求」；客端收到后 `PeerAskedStart = false`、状态写「房主取消了开战请求」。顺带客端主界面的「随机配置」在房主请求期间变成「先等等」（`SendStartOk(false)`）。 |
| 结果窗（根因） | `ArenaRuntime.OnGameOver` 的联机分支以前直接 `NetSession.EndBattleToLobby()` 再排 `ReturnToLobbyAfterBattle()`（2.5 秒后 `ChangeBuild()`），结算窗只是路过，没机会商量下一局。 |
| 修法二 | 非连战改走 `NetSession.BeginResult()`（`InResult = true`，不切 State）；`NetBattle.HostFinish` / `OnPeerEnd` 也改成 `BeginResult`；`ArenaUI.DrawNetResult` 窗口 254→320 高，底部加「再 战 / 调 整」两颗按钮（`SendNextWant(1/0)`）+ 一行「你选了 X　·　对面选了 Y」+ 一行提示。 |
| 双方同意 | `NetProto.MsgNextWant = 21`（U8：0 = 调整、1 = 再战）；`NetSession.TryNextAgree()` 只在 `WantNext == PeerWantNext` 才动：都选「调整」就 `EndBattleToLobby()` + `ArenaRuntime.NetAfterResult(false)` 回选人界面；都选「再战」额外置 `AutoRematch` 并 `ArenaRuntime.NetAfterResult(true)`。 |
| 自动再战 | 换场会把 `_startRequested` 清掉，所以不直接重开：`ArenaRuntime.OnSceneChanged` 进战斗场景时调 `NetSession.OnArenaSceneReady()`，`NetSession.Tick()` 里 `TickAutoRematch()` 让房主每 0.8 秒重发 `AskStart()`、客端见到 `PeerAskedStart` 就自动 `SendStartOk(true)`；6 秒兜底强制就绪、30 秒没回应就取消请求并提示改完再点。 |
| 顺手修的 bug | ① 对面在结算窗里掉线时已经没人能投票 —— `DrawNetResult` 增加 `!NetSession.Live` 分支，画「返回选人界面」按钮与「对面已经断线，这一局就到这里」；② `HostBegin` / `OnStartReceived` 开新一局时清 `AutoRematch`，避免上一局的标记污染；③ `ResetLink` / `EndBattleToLobby` 都把 `InResult / WantNext / PeerWantNext / AutoRematch` 清干净。 |
| 协议与兼容 | `NetProto.Version` 仍 2，但新增 20、21 两条消息：老版本收到会静默忽略，要用「取消开战」和新的结算窗，两边都得升到 4.29.11。 |
| 产物 | DLL 1171968 字节 `07B0BA85…8460668D`；README.txt 228062 字节 `E6A26F30…19D506C6E`；开发包 `CricketArena_4.29.11.zip` 1076368 字节 `BB764260…3562E2B2`（11 项，包内 rollback 仍 4.23.95）。 |
| 验证 | 构建 0 警 0 错；`bash run_tests.sh` 四套全绿（engine 4/8/16 全 `failures=0`、conditions `ALL OK`、net `SESSION OK`）；net 新增「取消开战」5 条断言与「再战投票」一组（房主侧自动再战、客端侧两边选不一样一直等 / 选一样才继续）。 |

## 4.29.10 联机：聊天小球能拖动 + 主选人界面就能「镜像对面」+ 被「扰乱」只能用「闲置」（开发版）

| 项 | 说明 |
| --- | --- |
| 一句话 | 联机三处：聊天框收起成小胶囊以后能拖走；「镜像对面」在主选人界面右侧就能点，不用先进联机面板；被「扰乱 / 虛脫」的人物只能用「闲置」，从招式条点不出别的招。 |
| 聊天小球拖不动（根因） | `ArenaUI.cs` 为防止点穿会在 `DrawConfig` 之后把 `GUI.enabled` 压成 false，而 `NetChat.DrawChat` 恰好在这之后画 —— 收起状态下的小球按钮与拖动守卫（`if (ev != null && GUI.enabled)`）全被关掉。 |
| 修法一 | `NetChat.DrawChat` 开头 `bool guiPrev = GUI.enabled; GUI.enabled = true;`、末尾还回去；收起分支按 `_pos`（首次用 `UiTheme.Place(..., "netchatbtn")`）自绘，接管 MouseDown / MouseDrag / MouseUp，拖动过就用 `_dragMoved` 吞掉这次抬起，不会误展开。 |
| 镜像按钮看不见（根因） | 唯一入口在联机面板 `Net/NetUI.cs` 的 `DrawNetPanel`（`win.y + 320f`），而用户停在主选人界面；那一屏右卡片只写「对面的人物，只能由他自己改」。 |
| 修法二 | `ArenaUI.cs` 右侧卡片那行加「镜像对面 / 镜像对面名单」（`card.x + 274f`、138 宽），点了 `NetBattle.MirrorPeerTeam`；`NetUI` 的 `canMirror` 在 `PeerBuild == null` 时用 `NetSession.PeerFighter` 兜底，`MirrorPeerTeam` 单场分支同样先回退解析 `PeerFighter`。 |
| 扰乱还能出别的招（根因） | 4.29.2 / 4.29.3 只认 `IsAutoAction()`（愤怒 / 疯狂 / 无法行动）与四条 `CanUseXxxAction`，而原版对「扰乱 / 虛脫」这类状态是把「这回合能不能出招」交给 `CombatActionController.CanUseAnyAction()`，我们没问它。 |
| 修法三 | 新增 `NetBattle.GameCanAct(ctl)`：临时把 `Probing = true`（绕开 MOD 自己那条「联机手操把 `CanUseAnyAction` 顶成 true」的补丁）后问一次原版；`Net/NetPickUI.cs` 里它说假就把 `forced` 定成「闲置」，`SanitizePick` 提交前再拦一次并写警告。 |
| 协议与兼容 | 只改客户端行为与界面，`NetProto.Version` 仍 2、无新消息号；两边都升到 4.29.10 最稳。 |
| 产物 | DLL 1167872 字节 `58AB87A5…998BA193`；README.txt 226364 字节 `1BA2B033…036CBC7`；开发包 `CricketArena_4.29.10.zip` 1074700 字节 `DC033A2C…E69057865`（11 项，包内 rollback 仍 4.23.95）。 |
| 验证 | 构建 0 警 0 错；`bash run_tests.sh` 四套全绿（engine / conditions / net 均 ALL OK）；net 新增 4 条断言：`扰乱：一整回合不能动时按「闲置」提交`、`扰乱：原版说不能动时 GameCanAct 就是假`、`扰乱：能出招时原样放行`、`扰乱：能出招时 GameCanAct 为真`。 |
## 4.29.9 锦标赛：决赛三局两胜只在决赛生效 + 轮次标签 + 联机提示排版（开发版）

| 项 | 说明 |
| --- | --- |
| 一句话 | 修「决赛三局两胜」跑到别的场次上：双败赛的「胜者组决赛」以前也被当成决赛打三局两胜，一届双败会有两场；顺手修轮次标签「决赛赛」叠字、小组赛段标签错乱、单局场次判胜判反，并把联机面板那段模式说明断成三行。 |
| 决赛三局两胜没只在决赛生效（根因） | `ArenaRuntime.Play.cs` 的 `IsFinalMatch` 只看 `m.Bracket`：先 `if (m.Bracket == 2) return true;`（总决赛），再 `if (m.Bracket != 0) return false; return m.Round >= e.WbRounds - 1;` —— 双败胜者组的最后一轮同样是 `Bracket 0` 的最后一轮，于是「胜者组决赛」也被判成决赛。仿真（4/8/16 人）确认原来双败每届有 2 场 BO3：`bracket=0 round=1`（胜者组决赛）与 `bracket=2`（总决赛）。 |
| 修法 | `IsFinalMatch` 里先判赛制：`if (e.Format == TournamentFormat.DoubleElim) return m.Bracket == 2;`，胜者组决赛回到一局定胜负；单败 / 瑞士轮 / 循环赛 / 小组赛+淘汰 的判定不变。 |
| 全赛制核对 | 用独立仿真 `release\tourtool`（直接编译真实 `Tournament.cs`）跑 4 / 8 / 16 人 × 五种赛制：单败只有最后一轮 1 场；双败只有总决赛 1 场；瑞士轮与循环赛只有最后一轮里榜首所在那场；小组赛+淘汰只有淘汰段决赛；小队模式走同一谓词、按整场小队赛算。改后每种组合都恰好 1 场三局两胜。 |
| 轮次标签「决赛赛」 | `RoundLabel` 的 default 分支 `return SizeLabel(remain) + "赛";`，而 `SizeLabel(2)` 已经返回「决赛」→「决赛赛」；双败胜者组同款「胜者组 决赛赛」。现在 `remain <= 2` 时直接写「决赛」/「胜者组决赛」。 |
| 小组赛段标签 | 小组段（`Bracket == 4`）原来也走 default，按 `Size >> Round` 显示成「八强赛 / 四强赛 / 决赛赛」。新增 `case TournamentFormat.GroupsKnockout:` → 小组段「小组赛 第 N / M 轮」（M 取 `SwissRoundsTotal`），淘汰段「淘汰赛八强 / 淘汰赛四强 / 淘汰赛决赛」。 |
| 出线人数不是 2 的幂 | 3 组 → 6 人出线时 `Log2(6)` 向上取整出 3 轮，最后一轮 `6 >> 3 = 0` 场，`Next()` 只认 A/B 都有的场次 → 首轮有 1 人凭空消失、决赛永远等不到。现在 `BuildKoPhase` 按小组赛成绩砍到最大的 2 的幂（4 人）再建树，`LastWarning` 写「原出线 6 人不是 2 的幂，按小组赛成绩取前 4 人」。（界面只允许 4 / 8 / 16，这条是加固。） |
| 单局场次判胜用错分数 | `ArenaRuntime.cs` 单挑收尾 `winnerTeam = TMatchLeftWins > TMatchRightWins ? A : B;` 用的是累计比分：比分 1:0 时中途关掉「决赛三局两胜」，对面赢下这一局变成 1:1，于是判成左边胜（判反）。现在 `tbo <= 1` 时按这一局的 `win` 定胜负。 |
| 联机面板模式说明 | `Net/NetUI.cs` 的 `modeNote` 以前是一整句自动折行，窗口一窄就把「闲置」的引号与句号挤成孤零零一行。现在按语义断成三行（每行 20 字左右、行首仍带 U+2060），高度仍由 `UiTheme.SmallWrap.CalcHeight` 现算。 |
| 协议与兼容 | 只改赛程判定与显示，`NetProto.Version` 仍 2、无新消息号；两边都升到 4.29.9 最稳。 |
| 产物 | DLL 1166848 字节 `40499691…1F4B455D`；README.txt 225064 字节 `54DAA139…8FD0303`；开发包 `CricketArena_4.29.9.zip` 1073865 字节 `F86FC3D7…1DBA938D2`（11 项，包内 rollback 仍 4.23.95）。 |
| 验证 | 构建 0 警 0 错；`bash run_tests.sh` 四套全绿。engine 新增 `Labels()`（五种赛制 × 4/8/16：不出现「赛赛」、小组段必是「小组赛 第 N / M 轮」、双败必有「胜者组决赛」与「总决赛」）与 `KoTrim()`（12 人小组赛 → 砍到 4 人、21 场打完）；net 仍 143 条 OK。 |
## 4.29.8 检查并修复联机与规则面板上的几处 bug（开发版）

| 项 | 说明 |
| --- | --- |
| 一句话 | 这一版是「查 bug」：修掉联机规则（出招禁令 / 回合上限 / 两场之间回血）不同步、客端规则面板能点却被顶回去、「清除全部规则」没清回合上限、回合上限输入框能塞进非数字、台词 `???` 每次开战刷警告、联机系列赛比分方向写反六处。 |
| 联机规则不同步（最重） | 房主的 `ArenaRuntime.Rules` / `RoundLimit` / `ChainHeal` 以前只在本机生效：`NetGlue.RulesSig()` 只签名 `SceneLevelName + MusicIndex + SeriesTarget`，`SendRules()` 也只发这三项。两边回合上限不同时，`ArenaRuntime.Rules.cs` 的 `CheckRoundLimit` 只在一边到点按血量判胜，另一台机器还在继续打 —— 同一局两边结果对不上。 |
| 修法：新消息 19 | `NetProto.MsgRulesExtra = 19`（主机 → 客户端：`U8` 禁令位 + `U16` 回合上限 + `U8` 回血百分比）；`NetSession.SendRules()` 末尾多发一包；`NetSession.Handle` 新增 `case NetProto.MsgRulesExtra`（只 `IsClient` 时应用）→ 新方法 `ArenaRuntime.ApplyPeerExtras(flags, limit, heal)`（值没变直接 return，变了才写 `ConfigStatus` / 存档 / 日志，并把规则面板的输入框一起改过来）；`NetGlue.RulesSig()` 把这三项拼进签名，房主一改就在同一帧重发。 |
| 客端规则面板只读 | `ArenaUI.Rules.cs` 的 `DrawRulesPanel` 在 `NetSession.IsClient` 时用 `GUI.enabled = false` 锁住出招禁令、回合上限与回血，并加一行提示「联机时这些都由房主决定，这边会自动跟着改」；战报开关这些本机设置照旧能点。以前客端能点，改完一秒被房主的设定顶回去，看着像按钮坏了。 |
| 「清除全部规则」没清干净 | 那颗按钮以前只 `ArenaRuntime.SetRules(ArenaRuleFlags.None)`，回合上限还留着。现在同时 `ArenaRuntime.SetRoundLimit(0)` 并清空 `_roundLimitText`。 |
| 回合上限输入框 | 以前 `int.TryParse` 失败时文本留在框里当乱码、数值却不动；超过 999 被 `Mathf.Clamp` 夹回后框里还显示原数。现在先把输入过滤成数字（最多 3 位），空＝不限，夹取之后按 `ArenaRuntime.RoundLimit` 回填。 |
| 台词 ??? 每次开战刷警告 | `ArenaData.LogUnmatchedTalkOverrides()` 用 `n == kv.Key || n.Contains(kv.Key)` 判命中，那个人物登记了全角「？？？」与 ASCII「???」两条，ASCII 那条永远匹配不到。新增 `ArenaData.IsPureAsciiAlias(key)` 跳过纯 ASCII 问号键，这条警告不再出现。 |
| 系列赛比分方向 | `ArenaRuntime.OnGameOver` 的联机结算写「（房主 : 客端）」，但 `LeftWins` 记的是本机左侧的胜场，客端看到的顺序是反的 → 统一改成「（我方 : 对面）」。 |
| 协议与兼容 | 仍是 `NetProto.Version = 2`；新增的 19 号消息老版本 `switch` 没有 `default`，会静默忽略。但要让两边判定条件一致，**两边都要升到 4.29.8**。 |
| 产物 | DLL 1165824 字节 `6ed6dcd1…f5500ba`；README.txt 222748 字节 `ab1eff33…`；开发包 `CricketArena_4.29.8.zip` 1072643 字节 `AA384C8E…B90749`（11 项，包内 rollback 仍 4.23.95）。 |
| 验证 | 构建 0 警 0 错；`bash run_tests.sh` 四套全绿（engine 4/8/16 `failures=0`、conditions 九组 ALL OK、net `SESSION OK` 143 条 OK / 0 FAIL）。新增断言：`规则细项也发了` / `细项里带禁令位` / `细项里带回合上限` / `细项里带回血百分比` / `客端套用房主的规则`。 |
## 4.29.7 联机：三局两胜真的能打完 + 房主能中途换赛制 + 镜像对面（开发版）

| 项 | 说明 |
| --- | --- |
| 一句话 | 远程联机的「三局两胜 / 五局三胜」以前形同虚设（比分只加不判），现在真的能打完整轮、判出胜负并写进结算窗；房主在候场里能随时改赛制；双方多了一颗「镜像对面」按钮，可以把对方的人物原样抄过来打同角色对局。 |
| 三局两胜以前为什么不生效 | `ArenaRuntime.OnGameOver` 收尾段虽然给 `LeftWins` / `RightWins` 加分，但联机分支（4.28.1 起）只把 `SeriesPending` 清掉，从不置 `SeriesOver`，也没有任何地方宣判「系列赛谁赢」；结算窗 `DrawNetResult` 更是完全不显示比分。 |
| 现在怎么判 | 同一段改成先算 `decided = SeriesTarget <= 1 || LeftWins >= need || RightWins >= need;`：联机时 `SeriesOver = decided`，赢下系列赛就把「系列赛结束 3 : 1（三局两胜）」写进 `ConfigStatus`，房主再发一条聊天；没打完就写「系列赛 2 : 1，还差 1 局，回候场接着打」。 |
| 比分怎么保留 | `ArenaRuntime.RequestStart()` 本来就有 `seriesInProgress` 分支（`SeriesTarget > 1 && !SeriesOver && 比分非 0` 时保留比分直接 return），两边开战前都会调它 —— 所以只要 `SeriesOver` 判对了，比分就自然跨局保留，打完一轮下一次开战自动清零重开。 |
| 新增 SeriesStatus() | `ArenaRuntime.SeriesStatus()`：单局或 0:0 返回空串，否则「系列赛 2 : 1（三局两胜，还差 1 局）」/「系列赛结束 3 : 1（三局两胜）」。联机面板「本局设定」行、`ArenaUI.DrawNetResult`（窗口 230→254 高，新增 `nr7` 那一行）、`NetSession.EndBattleToLobby` 的状态行都用它。 |
| 房主中途换赛制 | 以前 `ArenaUI.DrawConfig` 顶部 `if (netLockTop) GUI.enabled = false;` 把「赛制」连同发令枪一起锁死，联机期间谁点都没反应。现在锁的条件加了「房主且在候场（`NetSession.IsHost && NetSession.State == NetState.Lobby`）不锁」，房主点一下轮换单局 / 三局两胜 / 五局三胜，`CycleSeries()` 顺手写 `ConfigStatus` 和日志 `[arena] series target -> N`，`NetGlue.RulesSig()` 下一秒把新赛制发给客端。 |
| 客端同步不再抹比分 | `NetUI.ApplyPeerRules` 收到新赛制时，以前无条件 `LeftWins = RightWins = 0`；现在只有「不在战斗里」才清零，正在打就只换 `SeriesTarget`、比分留到这一局结束，并打一条 `[net] 赛制在战斗中变了（N），比分保留` 的警告。 |
| 连战不再污染赛制 | 连战自己就是多局制，以前每一场都会给系列赛比分 +1。现在 `netBattle && NetBattle.ChainOn` 时整段跳过，不碰 `LeftWins` / `RightWins`。 |
| 镜像对面（新功能） | 联机面板「对面角色」右边多一颗「镜像对面」→ `NetBattle.MirrorPeerTeam(out msg)`：单场用 `ArenaData.BuildToLine(NetSession.PeerBuild)` 再 `BuildFromLine` 深拷贝一份（技能 / 武学 / 装备 / 词条全带上）放进 `ArenaRuntime.LeftBuild`；连战模式按钮变成「镜像对面名单」，把对面整份 `PeerQueue` 抄进 `ChainLeft` 与 `MyQueue`。只在对局外的候场可用（`NetSession.InBattle` / `Active` / `ArenaRuntime.Fighting` 一律拒绝并说明原因）。 |
| 协议与兼容 | 只动 MOD 自己的流程，`NetProto.Version` 仍 2、没有新增消息号；但「判出系列赛胜负」两边都要有，所以**两边都要升到 4.29.7**。 |
| 验证 | 构建 0 警 0 错；`bash run_tests.sh` 四套全绿（engine 4/8/16 failures=0、conditions 九组 ALL OK、net `SESSION OK` 138 条 OK / 0 FAIL），其中新增三条断言：`镜像：抄到对面的角色` / `镜像：配的是副本不是原对象` / `镜像：已经开打时不给用`。 |

## 4.29.6 回合上限自己填数字 + 联机提示重新排版 + 技能增益算进面板与六维图（开发版）

| 项 | 内容 |
| --- | --- |
| 一句话 | 回合上限只剩「不限」+ 一个能自己填数字的框；联机面板那句提示手动分成三行不再拆词；角色技能的增益现在算进面板与六维图。 |
| 回合上限 | `ArenaUI.Rules.cs` 删掉 20 / 30 / 50 / 100 四颗固定按钮，改成「不限」+ `GUI.TextField`（`GUI.SetNextControlName("roundLimitField")`，`_roundLimitText` 存内容，`int.TryParse` 后走 `ArenaRuntime.SetRoundLimit`，沿用 0~999 夹取）；旁边留 -10 / -1 / +1 / +10 四颗步进（`StepRoundLimit`），行下实时显示「当前：N 回合」。 |
| 联机提示排版 | `Net/NetUI.cs` 的 `joinHintH` 与末尾那个 `GUI.Label` 文案改成三段短句（`…告诉你，\n输进去就能进；也可以点上面的房间，\n或手输「局域网地址」加端口。`），`SmallWrap.CalcHeight` 按新文案算高度，不会再出现「4」和「位房间码」被拆到两行、末行只剩「口。」。 |
| 技能增益 | 根因：面板的被动投影（`ArenaData.Talent.cs`）只实现了三种 unit 脚本（`B_Stat_001` 單一來源 / `B_Stat_012` 複數來源 / `B_Stat_026` 可選補數），角色技能用别的写法就整段被跳过 → 同一个人物游戏里「增益后」内力 208、MOD 面板还是 92。 |
| 新增脚本 | `ApplyUnit` 补 003 / 023（按自身比例抬高）、006（兵法等級 × `_rate` 作係數）、009（固定 `_addValue`）、010（毒 / 麻固定值）；新增 `IsSelfTarget`：`_character` 留空（原版资产常见）不再被当成「不是自己」跳过，只有明确「敵方」才跳。 |
| 兜底日志 | 还没见过的 unit 脚本第一次遇到时打一条 `[arena] 技能脚本 B_Stat_XXX（技能名 LvX）没纳入面板计算，需要的数值可能偏低`（每种只报一次），把日志发来就能继续补。 |
| 兼容 | 只改界面与面板数值，战斗里的加成算法没动；联机协议仍 v2，两边都升 4.29.6 最稳。 |
| 产物 | DLL 1162240 字节 `186aba71…d36bc62f7`；README.txt 219305 字节 `e9221b4d…c131508a`；开发包 1070120 字节 `98c46e40…9fe8634`。 |
| 验证 | `dotnet build -c Release -t:Rebuild` 0 警告 0 错误；`bash run_tests.sh` engine 4/8/16 failures=0、conditions 九组 ALL OK、net `SESSION OK` / `ALL OK`。 |
## 4.29.5 联机：招式条倒计时与「催一下」+ 换房间码 + 按对手看比分 + 网络加固（开发版）

| 项 | 内容 |
| --- | --- |
| 一句话 | 招式条上能看到「还有几秒自动跳过」，等不及可以「催一下」；房间码能换；面板与结算会报「对 某某 几胜几负」；顺手把几处网络小问题补上。 |
| 回合倒计时 | `NetBattle.PickAutoAt` + `PickSecondsLeft`：`Exchange` 里记下「90 秒后自动继续」的时刻，招式条等对面时显示「（还有 N 秒自动跳过）」、自己该点时显示「（N 秒不点就自动跳过）」。 |
| 催一下 | 等对面出招时招式条上多一颗「催一下（对面能看到）」，5 秒节流（`_nudgeAt`），走聊天通道 `NetChat.Send("（催一下）就等你出招啦")`，对面画面上飘 `NetChat.Notify` 浮字。 |
| 换房间码 | 新增 `NetSession.RefreshRoomCode()`：房主重新生成 4 位码并重播局域网广播（已经在房间里的人不受影响）；面板「复制」旁边多一颗「换码」。 |
| 按对手看比分 | `NetRecord` 新增 `Dictionary<string,int[]> _vs` 与 `VsSummary(peer)`（「对 小明 3 胜 1 负」），文件里多写一行 `vs=名字	胜	负`（旧 4 行格式照样能读）；面板状态行与 `DrawNetResult` 各显示一行。 |
| 叠字 bug | 4.29.4 加「复制」时把 `if (IsHost && RoomCode != "")` 的花括号漏了，`else if (PeerName != "")` 被它抢走 —— 对面一进房「对面：某某」与房间码画在同一行上叠字。整块加花括号，label 宽 `lw-140f`，复制 / 换码两颗按钮并排。 |
| 发现双 Tick | `NetSession.Tick()` 顶部已经 `Discovery.Tick()` 一次，`TickCodeSearch()` 里又 Tick 一次；改成 `if (Discovery != null && State != NetState.Searching)`。 |
| 坏包兜底 | `MsgRound` 里招式号过 `NetBattle.SafeActionId`（不认识就 `無動作`）、血量气力过 `ClampStat`（0..999999）、回合号 `-1..100000` 之外直接丢包并 `LogWarning`；`MsgChainNext` 的名单行过 `SafeBuildLine`（≤4096 字）。 |
| Pong 空引用 | `MsgPing` 里 `Link.Send(...)` 先判 `Link != null`，断线那一瞬间不再空引用。 |
| 名字与聊天 | 新增 `NetSession.SafeName(s, fallback)`：去换行、`|` 换 `/`、截 16 字；`StartHost` / `BeginJoin` / `JoinByCode` / `MsgHello` / `MsgHelloAck` / `MsgTeam` / `MsgChat` 全部过它。 |
| 旧红字 | 开房成功、连上成功都 `LastError = "";`，不再挂着上一次的「某某失败」。 |
| 协议 | `NetProto.Version` 仍 2，没有新消息号；老版本照旧能连，两边都是 4.29.5 才看得到倒计时 / 催一下 / 换码 / 比分。 |
| 产物 | DLL 1160704 / `C83DFCA9…DF62EC52`；README.txt 217712 / `A75A4A8D…ABDD89636`；开发包 1068934 / `1E111E79…4B3E80E677`。 |
| 验证 | 构建 0 警告 0 错误；engine 4/8/16、conditions 九组、net 全绿（新增 8 条：换码 2 条、坏包 3 条、按对手比分 2 条，共 134 条断言）。 |
## 4.29.4 联机：房间码一直显示 + 战斗/掉线提示 + 结算看战绩（开发版）

| 项 | 内容 |
| --- | --- |
| 一句话 | 房主开好房就能看见 4 位房间码（还能一键复制）；战斗中对面说话、掉线、重连都会在屏幕上方浮一句；结算界面直接显示联机战绩。 |
| 房间码看不到 | `Net/NetUI.cs` 里「房间码」那行外面多包了一层 `if (!string.IsNullOrEmpty(NetSession.PeerName))`（没花括号），对面还没进来时整段被跳过，房主自己也看不到自己的码。删掉外层判断即可。 |
| 一键复制 | 房间码右边加了一颗「复制」，点一下 `GUIUtility.systemCopyBuffer = NetSession.RoomCode`，微信 / QQ 直接粘。 |
| 聊天框抢键盘 | `NetChat._typing` 以前只在点「收起」时清掉；模态面板盖上来、进入战斗、已结算这些分支只 `_hasRect = false; return;`，键盘还捏在聊天框手里 —— `ArenaUI.TextInputFocused()` 恒为真，r / 回车这些快捷键全失灵。现在这些分支都补 `_typing = false;`，`Typing` 还要求「连上 + 候场 + 没有模态 + 窗口展开」。 |
| 浮字提示 | 新增 `NetChat.Notify(msg)` / `DrawToast(vw, vh)`：画面顶上一块半透明条，停 4.5 秒、最后 0.9 秒淡出，任何阶段都画。战斗中收到的话、房主「房间还开着等他重连」、客端「2 秒后自动重连（还剩 N 次）」、打到一半掉线都走它。 |
| 打到一半断线 | `NetSession.OnLinkLost` 先记 `bool wasFighting = State == NetState.InBattle;`，掉线时提示「这一局按本机继续算，回候场再连」（回合状态在两边各自的进程里，接不上是设计如此）。 |
| 结算看战绩 | `ArenaUI.DrawNetResult` 窗口 176 → 206 高，多两行：`NetRecord.Summary`（N 胜 M 负 + 连胜 / 连败）与「上一场：时间　对手　胜/负」。 |
| 协议 | `NetProto.Version` 仍 2，没有新消息号；两边都要 4.29.4（旧版能连，只是收不到新提示）。 |
| 产物 | DLL 1158144 / `C31059B3…7DD5A03D`；README.txt 215976 / `C66E1E9A…2D5EAC29`；开发包 1067387 / `C5C3A1F1…6501B6443`。 |
| 验证 | 构建 0 警告 0 错误；engine 4/8/16、conditions 九组、net 全绿（新增「重连：候场掉线会提示一句」）。 |
## 4.29.3 聊天框能打字 + 「扰乱」只能用闲置 + 补上战斗音乐「最崎岖的路」（开发版）

| 项 | 内容 |
| --- | --- |
| 一句话 | 候场聊天框终于能真的打字；被「扰乱 / 虛脫」的人物只能用「闲置」；战斗音乐补上游戏里漏掉的「最崎岖的路」（key = `Battle2`）。 |
| 聊天框为什么打不了字 | 聊天框用的是游戏自带的 IMGUI `GUI.TextField`，这游戏换了新输入系统后它收不到键盘（选人界面的搜索框当初也是自己从 `Keyboard.current.onTextInput` 收字符的），所以只能点那 8 个快捷短语。 |
| 现在怎么打字 | 点一下输入框就进入输入状态，字符由 MOD 自己接：退格删字、回车发送、Esc 退出输入；旁边多一颗「粘贴」把剪贴板里的一行贴进来；输入框右下角光标闪烁。`NetChat.Typing` 为真时 `ArenaUI.TextInputFocused()` 直接返回 true，打字不会再被 r / 回车这些快捷键抢走。 |
| 扰乱为什么能钻空子 | 游戏里被扰乱 / 虛脫时，整回合的「还能不能行动」是关掉的（`Stat.CanAction` = false），但五个 `CanUseXxxAction` 只查疯狂模式（`CrazyMode`）、封招计数（`BlockTalk/BlockAttack/BlockWeapon/BlockDefence/BlockUltimate`）和气力，**不看 CanAction** —— 所以招式条照样亮、照样能点，点下去两边算出来的结果还不同。 |
| 修法 | `ArenaRuntime` 新增 `CanAct(ctl)`（读 `Stat.CanAction`），`ActionUsable` 开头加一条「不能行动时除了「闲置」什么都不给用」；`NetPickUI` 本来就按 `ActionUsable` 判亮不亮，于是自然只剩「闲置」可点。 |
| 提交前再核一遍 | 新增 `NetBattle.SanitizePick(ctl, act, tag)`：被限定出招就换成游戏 `AutoAction()` 指定的那一招；这一回合根本用不了就换成「闲置」；`Exchange` 与 `Patches.Patch_ActionPublic`（原版面板点招、真正 `m.Action(...)` 之前）都走它，日志 `[net] round N … 这一回合用不了（无法行动 / 被禁用 / 被抑制），按「闲置」跳过`。 |
| 对面那一侧 | `Patch_ForcedEnemyAction` 先看对面这一回合是不是被限定 / 不能动（`EnemyAction.IsAutoAction()`），是就按游戏自己的 `AutoAction()` 走，不再用同步来的招顶掉它。 |
| 战斗音乐「最崎岖的路」 | 游戏里共 42 首 `MusicData`（key 从 `Theme1` 到 `Combat2`，其中 `GameOver1/Victory1/Victory2` 本来就不进选曲表），MOD 目录只列了 35 首，漏的正是 `戰役_002` = `Battle2`；现在 `ArenaData.AddMusicCatalog()` / `MusicDisplayNames` 都补成「最崎岖的路」，能在「战斗音乐」里直接选、直接放（`SoundManager.PlayMusic("Battle2")`）。 |
| 协议与兼容 | 只改招式判定 / 聊天输入 / 曲目表，联机协议不变（`NetProto.Version` 仍 2、无新消息号）；两边都要升到 4.29.3。 |
| 产物 | 开发包 `CricketArena_4.29.3.zip`（1066551 字节，`825741B7…9ED408B0B`）、DLL 1157120 字节 `D7778919…38B296E5`、README.txt 214599 字节 `9BF2E2B0…7184114`；回退仍 4.23.95。 |
| 验证 | 构建 0 警告 0 错误；engine 4/8/16 `failures=0`、conditions 九组、net `SESSION OK` 全绿。 |
## 4.29.2 连战存档位 + 被限定出招的人物会还手 + 联机招式条不再放出被禁的招（开发版）

| 项 | 内容 |
| --- | --- |
| 一句话 | 连战也能用存档位存整队了；被限定出招的人物（例如愤怒状态只能捅人）自动出招会还手；联机时招式条不再让你点出被禁的招，提交前还会再复核一次 |
| 连战存档位 | `ArenaData.Slots.cs` 新增「整队存档位」：12 槽、单独文件 `squad_slots.txt`（`#v=1` 头 + 12 行，行内 `\u0001` 分隔、每人一条 build 行），`SaveSquadSlot` / `LoadSquadSlot` / `ClearSquadSlot` / `SquadSlotSummary` / `HasSquadSlot`；`ArenaUI.Live.cs` 新增 `DrawChainSlotTab`，`DrawSlotTab` 开头 `if (ArenaRuntime.ChainMode) { DrawChainSlotTab(win); return; }`，每行五颗按钮「存我队 / 存右队 / 读我队 / 读右队 / 清空」，联机时「右队」那两颗置灰 |
| 以前为什么无效 | `DrawSlotTab` 只读写 `ArenaRuntime.LeftBuild` / `RightBuild`（预览的那一位），连战名单是 `ChainLeft` / `ChainRight`，读回来只改预览、名单一点没动 |
| 限定出招会还手 | `ArenaRuntime.AutoPick` 先 `m.PlayerAction.IsAutoAction()`：为真就用 `AutoAction()` 的结果，并跳过 `RebalanceStockAction` / `ApplyRules` / 瑞笙换招 / 绝招兜底，日志 `[arena] forced action X（这一回合人物被限定出招）`；`Patch_EnemyBlockDiversify` Postfix 见 `EnemyAction.IsAutoAction()` 直接返回 |
| 以前为什么不进攻 | 原版 `CombatManager.GetEnemyAction` 是 `IsAutoAction() ? AutoAction() : GetActionByStat()`；MOD 只调 `GetActionByStat()`，而各 `CanUseXxx` 先看 `CombatCrazyMode`，被限定时抽到的招全被过滤成「無動作」 |
| 联机招式条 | `NetPickUI` 新增 `canUse` 委托：`p.IsAutoAction()` 时只亮 `AutoAction()` 那一颗（「闲置」照旧可点），否则走 `ArenaRuntime.ActionUsable(p, act)`（含 `IsActionSuppressed` / `IsActionBanned`）；提示分三分支写明「这一回合被限定出招：只能用 X」 |
| 提交前复核 | `NetBattle.ForcedAction(ctl)`（`IsAutoAction()` → `AutoAction().Action`，否则 null）；`Exchange` 拿到 `_pick` 后：限定招不一致就换成游戏那一招（`[net] round N 人物被限定出招，把 X 换成 Y`），被禁用/抑制就换「闲置」 |
| 协议 | 仍 `NetProto.Version = 2`，无新消息号；两边都要升到 v4.29.2 |
| 产物 | DLL 1155584 字节 `817FEC09…B1695988A`；README.txt 212287 字节 `7178B125…7EBA408`；开发包 `CricketArena_4.29.2.zip` 1065211 字节 `CBB9119C…CCB5EF9F`，11 项 |
| 验证 | 构建 0 警 0 错；`bash run_tests.sh` engine 4/8/16 + conditions 九组 + net（含新增 `ForcedFlow()` 4 条断言、`ReconnectFlow()` 7 条）全绿 `SESSION OK` / `ALL OK` |

## 4.29.1 锦标赛：决赛三局两胜不再卡住（开发版）

| 项 | 内容 |
| --- | --- |
| 一句话 | 开了「决赛三局两胜」的锦标赛，决赛打到决胜局会停在配置界面，点「开战」没反应、赛事再也推不动；现在比分不会丢、名单不会空、真卡住也会自动续上。 |
| 症状（实机日志） | 4 队小队赛双败，决赛 06 vs 08：第 1 局 0:1、第 2 局 1:1，第 3 局 `[tour] squad preview 06(4) vs 08(4)` 之后既没有 `[tour] squad start` 也没有 `[arena] start series`，玩家等了不到一秒就退出了游戏（全程 0 条报错）。 |
| 根因一：比分被清零 | 一局的比分只靠 `TMatchStarted` 记。配置界面点「继续锦标赛」（`ResumeTournamentWithCurrentBuilds` 里 `TMatchStarted = false`）或者换人 / 换词条，`BeginTournamentMatch` 就把比分清零 —— 同一对队伍从 0:0 反复重来，永远打不完。 |
| 根因二：看门狗不救 | `TickTournamentWatchdog` 的判据是「`TMatchStarted` 或 `SquadMatchActive` 就返回」。三局两胜重打时 `TMatchStarted` 恒 true，游戏真卡在配置界面也没人管。 |
| 根因三：名单变空 | 上一局收尾和 `ChangeBuild` 都会清空 `ChainLeft` / `ChainRight`，`ChangeBuild` 还清 `SquadMatchActive`。这时点「开战」只会走 `ChainMode` 分支提示「请先为左右两侧各选择至少 1 人」，开不了打；而且这一场打完也没人认领结果。 |
| 修法①：新标志 `TMatchSeries` | `ArenaRuntime.TMatchSeries` 专记「这一场还没分出胜负」。`BeginTournamentMatch` 两处比分清零改判 `!TMatchSeries`，且 `TournamentBoTarget() > 1` 时先置 true；`TrySquadBo3` 记分前置 true、到 2 分置 false；单挑三局两胜分支、`ReportTournamentResult`、`CancelTournament`、`ExitTournament` 分出胜负时清 false；`ResumeTournamentWithCurrentBuilds` 只在 `!TMatchSeries` 时才清 `TMatchStarted`。 |
| 修法②：看门狗兜底 | `Phase == Configuring` 且「有对阵 + `TMatchSeries` 或 `TMatchStarted` + 已有一方得分」时，空闲 30 秒自动 `StartCurrentGame()`，日志写「[tour] 决赛三局两胜停在配置界面 30 秒没开打（目前 N:M），自动接着打这一局」；结果界面那条 6 秒续场逻辑不变。 |
| 修法③：开战前自检 | `RequestStart` 在小队预览分支里发现名单为空就按对阵表重新装这一场；并加日志「[tour] start request: phase=… squadPreview=… chainMode=… pending=… started=… series=… score=N:M」。`ChangeBuild` 在锦标赛小队赛进行中不再清 `SquadMatchActive`。 |
| 界面 | 黑屏遮罩多一行 `ArenaRuntime.SeriesHint()`：「决赛三局两胜：第 N 局（目前 N : M）」，场景加载慢的时候也知道打到第几局了。 |
| 兼容 | 只改本机赛事流程，联机协议仍是 v2；两边都要升到 4.29.1。 |
| 验证 | 构建 0 警 0 错；四套测试全绿（engine 4/8/16、conditions 九组、net `SESSION OK`）。 |

## 4.29.0 联机：断线自动重连 + 联机战绩 + 启动自检（开发版）

| 项 | 内容 |
| --- | --- |
| 一句话 | 联机候场掉线能自己连回来（客端最多重试 3 次、房主不关房）、面板显示联机战绩、启动时把游戏更新后可能改名的 34 个字段 / 39 个方法点一遍；协议仍 v2。 |
| 启动自检 | 新 `GameCompat.cs`：`[compat] 游戏成员检查：字段 34/34、方法 39/39（游戏程序集版本）`；缺的只 `LogWarning` 列出，关键方法缺失仍由 `Plugin.SelfCheck` 走原来的停用 |
| 联机战绩 | 新 `Net/NetRecord.cs`：一场记一笔，写插件目录 `net_record.txt`（`wins=` / `losses=` / `streak=` / `last=`）；候场状态行追加「・联机 3胜1负」；只记本机 |
| 客端重连 | 候场掉线 → 状态 `Reconnecting`，2 秒后重试，最多 3 次；回到 Lobby 后次数复原 |
| 房主不掉房 | 房主候场掉线不关监听、房间码不变，退回 `Listening` 等对面重连；打到一半断的不硬接，照旧 `Stop()` |
| 协议 | `NetProto.Version` 仍 2，没有新消息号；重连就是重新握手（`MsgHello` / `MsgHelloAck`） |
| 兼容 | 两边都要 4.29.0；老版本对端照旧能连，只是没有重连与战绩 |
| 产物 | DLL 1148416 字节 `0F18C006…2343CBF8`；开发包 `CricketArena_4.29.0.zip` 1061325 字节 `AB5E0B99…2E51F873`（11 项，包内 rollback = 4.23.95） |
| 验证 | 构建 0 警 0 错；四套测试全绿；新增 `ReconnectFlow()` 7 条断言全 OK |
## 4.28.4 樱花映射说明讲清楚 + 候场聊天框不再压面板、不再点穿（开发版）

| 项 | 内容 |
| --- | --- |
| 一句话 | 樱花映射那页把「本地地址 / 本地端口 / 节点:端口」三件事分别讲清楚（以前一句「本地地址 127.0.0.1，本地端口 = 上面开房的端口（默认 47778）」容易被读成每个房主的地址端口都不同）；候场聊天框不再浮在面板上面，也不会再点穿到背后的技能列表。 |
| 本地地址 | 固定填 `127.0.0.1`：这是本机回环地址，哪个房主都一样，不是各人不同的局域网地址；面板上写明「别填 192.168 开头的地址，也别填节点域名」。 |
| 本地端口 | 填你自己「开房」用的端口（默认 47778，换过就填换过的）。面板这句改成动态显示：`ParsePort(_netPort, NetProto.DefaultPort)` 取当前设置，不再写死 47778。 |
| 节点:端口 | 日志里那串 `frp-xxx.top:23456` 是樱花按你的账号和节点分的，每个房主都不一样；发给对方的就是你自己这串，换节点 / 重开隧道会变。 |
| 排版 | 说明从 3 行改成 4 行并按 `UiTheme.SmallWrap.CalcHeight` 实测高度撑开（`sakH`），下面「映射地址 / ② 客人」各行全部由 `pubTop = win.y + 124f + sakH + 8f` 往下推，窗口再矮也不会叠字。 |
| 聊天框让位 | 新增 `ArenaOverlay.UiModalOpen`（汇总 `_netPanel / _radarOpen / _pickerSide / _musicPicker / _scenePicker / _tournamentSetup / _uiPanel / _rulesPanel / _statsPanel / _presetWindow / _matchupWindow / _matchReportOpen / _wheelOpen / _lotOpen / _honorPanel / _playPanel / _queueTarget / _saveNameFor`），`NetChat.DrawChat` 见到它就整块不画（以前会浮在联机面板、换人、规则窗上面）。 |
| 聊天框点穿 | 新增 `NetChat.CapturesMouse(vw, vh)`：用上一帧记下的窗口矩形（`_lastRect`）判鼠标是否压在聊天框上；`DrawConfig` 里改成 `GUI.enabled = !modalOpen && !modalSwallow && !NetChat.CapturesMouse(vw, vh);` —— IMGUI 是按绘制顺序处理事件的，聊天窗后画，不这样就可能同时点中背后那一行的技能 / 词条 / 底栏按钮。 |
| 发不出去 | `NetChat.Send` 在 `NetSession.SendChat` 返回 false（没连上 / 对面已走）时写 `ConfigStatus` 提示「还没连上（或对面已经走了），这句没发出去」，不再静默丢字。 |
| 协议 | 不变：`NetProto.Version = 2`，没有新增消息号（聊天仍用 `MsgChat = 11`）。 |
| 产物 | 开发包 `CricketArena_4.28.4.zip`（1056828 字节，`DCD3C937…7277A1A0`，11 项，包内 rollback = 4.23.95）；DLL 1137664 字节 `B9FA80B0…5F119090`；README.txt 206402 字节 `BE46B50D…2BB71B57`。 |
| 验证 | `dotnet build -c Release -t:Rebuild` 0 警告 0 错误；engine 4/8/16 `failures=0`、conditions 九组 ALL OK、net `SESSION OK` / `ALL OK`。 |
## 4.28.3 联机：招式条「闲置」按原版走 + 面板排版不再压字 + 候场能聊天（开发版）

| 项 | 内容 |
| --- | --- |
| 一句话 | 招式条「闲置」不再拿一个用不出来的招去骗游戏结算；联机面板右列改成从底往上排，矮窗口不再压字、不再切掉半行；候场多了个可拖动的小聊天框。 |
| 闲置指令 | 「闲置」现在走原版 `CombatActionType.無動作` 的合法路径：`CombatActionController.CheckActionResult` → `IsSuccess = false`，`CombatManager.ActionRoundHandle` 给补 15 气力，动作名回退 `"CombatAction/idle"`；两边都闲置就两边各回 15 气力。 |
| 手动闲置 | 想主动回气随时能点「闲置」。一回合一个按钮都点不了（全灰）时，`NetBattle.Exchange` 每 0.2 秒探 `CanUseAnyAction()`，连续 0.8 秒 false 就自动按「闲置」跳过 —— 以前这里会拿 AutoPick 的建议招（比如暗器）去提交，游戏按一个用不出来的招结算，画面就乱了。 |
| 右列排版 | 局域网页从底往上排：`hintTop = contentBottom - joinHintH` → `joinTop = hintTop - 38f`（手输地址）→ `joinLabelTop = joinTop - 26f` → `codeTop = joinLabelTop - 40f`（房间码行），房间列表高度按剩下的空间收缩 `Mathf.Max(60f, codeTop - 12f - areaTop)`；删掉被右边的切掉的「同一个路由器下用这个最省事」。 |
| 聊天框 | 新文件 `Net/NetChat.cs`：连上以后候场右下角出现「联机聊天」按钮，展开是 372×252 的小窗，按住标题可拖、右上「收起」，回车发送，最多留 60 行、只显示最后 5 行。 |
| 快捷短语 | 先暂停 / 等我一下 / 马上开始 / 换个人物 / 开打吧 / 打得漂亮 / 还差一点 / GG（点一下就发出去）。 |
| 协议 | 复用 `NetProto.MsgChat`(11)：`NetSession.SendChat` 发 `名字 + 正文`，收到走 `NetChat.OnReceive`；`NetProto.Version` 仍是 2，老版本对端没有 `default:` 分支会静默忽略，聊天不通不影响开战。 |
| 产物 | DLL 1137152 字节 `ed31ee9a…91ebbd2d`；开发包 `CricketArena_4.28.3.zip` 1055950 字节 `999501FB…1400ED40`；README.txt 205051 字节 `08efb3e3…7647ef6`。 |
| 验证 | 构建 0 警 0 错；engine 4/8/16 `failures=0`、conditions 九组 ALL OK、net 出现 `[net] round 2 本方无法行动，按「闲置」跳过` / `[net] round 2 sync ok action=無動作 peer=劍`，聊天两条断言 OK，`SESSION OK` / `ALL OK`。 |

## 4.28.2 联机：修战斗场景错乱（一回合出两次招）+ 房主开连战客人自动跟着开（开发版）

| 项 | 内容 |
| --- | --- |
| 一句话 | 4.28.1 联机打起来回合乱跳、动作放两遍、画面像卡住 —— 根子是同一回合本方连着提交了两次出招；本版按「一回合只提交一次」重排了出招窗口，顺手让房主的「连战」开关自动同步给客人。 |
| 症状（来自实机日志） | `[net] round 1 sync ok action=暗器 peer=備揍` 之后又出现 `[net] round 1 sync ok action=絕招3 peer=嘴砲`；`game round=5 … d=5.67` 下一行就是 `game round=6 … d=0.13`（0.13 秒跳一回合）；还会出现 `[net] round N 没等到对方的出招`。 |
| 根因 | 一次提交就会起一个原版结算（掷骰 / 播动作 / 翻回合），两个结算并行 → 回合号乱跳、动画成对播放、过期出招发给对面。4.26.9 加的「原版出招面板 1.5 秒没出现就先往下走」比「同一回合 1.2 秒内不重复出招」的窗口更长，窗口一过第二个出招协程就起来了；4.26.8 没有这条兜底，所以那版正常。 |
| 修法① | `ArenaRuntime.TryAuto`：联机对局里同一回合只允许提交一次 —— `if (_lastActionRound == m.CurrentRounds) { if (NetBattle.Active) return; … }`，不再看 1.2 秒窗口。 |
| 修法② | `NetBattle.Exchange` 等对面出招期间，如果 `m.CurrentRounds != round` 就把这一包作废（`_pickReady = false`）直接返回；`ArenaRuntime.AutoPick` 在 `Exchange` 回来后发现回合已翻页就中止，不提交。 |
| 修法③ | `ArenaRuntime.PrepareAndApply` 每场开打都 `_lastActionRound = int.MinValue;` + `_netPanelWait = -1f;`（连战第二场回合号从 1 重新数，不清会整场卡住）。 |
| 顺手 | 本方这回合真不能动时立刻按备份招继续（原来本机先跳过、对面干等）；等对面出招改成最多 1 分钟（原 5 分钟）。 |
| 连战开关同步 | 房主按「连战：开」，客端收到 `MsgChainMode`(18) 就自动 `ChainMode = true` + `OnChainQueueChanged()`，并提示「房主开了连战：这边也开着，把名单排一排」；房主关，客人跟着关。联机时候场里客端那颗「连战」按钮置灰（开关归房主定），自己的名单照样在左边排。 |
| 兼容 | 协议仍是 `NetProto.Version = 2`；房主 4.28.2、客人 4.28.1 时能连能打，只是连战开关不同步（客人得自己按一下）。 |
| 验证 | 构建 0 警告 0 错误；engine 4/8/16、conditions 九组、net 协议 + 手操 + 闲置 + 6 条连战断言全绿（`SESSION OK`）。 |
## 4.28.1 联机：连战模式也能打了（两边各排一队，输的换人接着打）（开发版）

| 项 | 内容 |
| --- | --- |
| 一句话 | 联机时「连战」不再锁死：两边各自排自己的名单（左侧＝自己那列），房主开战后打完一局自动接着打，输的那位换人、赢的带着残血继续。 |
| 名单怎么排 | 候选界面按「连战：开」，用人物列表每行的「加入连战 / 移出连战」加人减人；右上那侧是对方报过来的名单，只读（「排序」「我的捏人」「加入连战」全灰）。 |
| 怎么同步 | `NetGlue.Tick` 在候场盯着 `NetBattle.QueueText()`，名单一变就 `SetMyQueue` 并 `SendQueue`（新增 `MsgQueue = 15`，一行一人，格式「角色id|名字」）。 |
| 开战 | 房主要求开战时把连战标记与名单一起发（`MsgChainStart = 16`），客端也按连战开局；两边各上名单第一个人。 |
| 下一场 | 房主 `PrepareChainNext` 把输的一侧 `RemoveAt(0)`、算好下一场两边上谁、分别带多少血/气力（`ChainHealHp`），随 `MsgChainNext = 17` 发过去；客端只照抄。 |
| 自动续局 | 两边 `ArenaRuntime.NetChainNextRound()` 等 2.5 秒重载 Combat 场景（`SkipConfigNext` 直接开打，不用回选人界面点开战），发令枪自动关掉免得双方各点一下卡住。 |
| 结束 | 某一方名单先空 → 「连战结束：有一边没人了」，两边都退回候场界面（`EndBattleToLobby`），可以换人改数值再开一局。 |
| 赛制隔离 | 联机时不走三局两胜的 `SeriesPending`（那条只对单机 / 锦标赛生效），不会中途强插一场。 |
| 兼容 | 协议仍是 `NetProto.Version = 2`；老版本对端不会发名单，房主拿不到对方名单就直接拒绝开战，不会打出两边不一致的一局。 |
| 验证 | 构建 0 警告 0 错误；engine 4/8/16、conditions 九组、net 协议 + 手操 + 闲置 + 6 条连战断言全绿（`SESSION OK`）。 |
## 4.28.0 联机：房主开房给 4 位房间码，客人输码直接进（开发版）

| 项 | 说明 |
| --- | --- |
| 一句话 | 房主点「开房」就得到 4 位房间码（1000-9999），念给对方；客人在「局域网联机」页填这 4 位、点「按房间码进房」就连上，不用再问局域网地址。 |
| 码从哪来 | `NetSession.StartHost` 里 `RoomCode = NewRoomCode()`（`System.Random().Next(1000, 10000)`），状态栏与左列都显示；关房 / 离开时清空，再开房换新码。 |
| 怎么找 | 只走局域网 UDP 发现（47777）：广播行从 `A|名字|端口|角色` 扩成 `A|名字|端口|角色|码`，新增 `NetDiscovery.ParseAnnounce` 解析出 `Code`；老版本 4 段包照旧能收，`Code` 为空。 |
| 客人怎么进 | `NetUI` 局域网页新增「房间码」输入框（`OnlyDigits` 只收 4 位、全角自动折半角）+「按房间码进房」→ `NetGlue.JoinByCode` → `NetSession.JoinByCode`：`State = NetState.Searching`（新增枚举值），每 1.5 秒 `Query()`，6 秒内在 `d.Rooms` 里找到同码房间就 `StartJoin(address, port, MyName)`。 |
| 找不到 | 6 秒后 `LastError = "没找到房间码 XXXX（同一个局域网里，房主要先把房间开着；异地请用「樱花映射」）"`。 |
| 兼容 | 协议不动（`NetProto.Version` 仍 2，TCP 仍直连对方 47778）；房间码只是发现手段。老版本房主不播码，老版本客人仍能看到新房主的房间（只是没有码）。 |
| 产物 | `CricketArena_4.28.0.zip`（1049161 字节，`346B5439…023EA70`，11 项）；DLL 1126400 字节 `64285158…078889A`；README.txt 199987 字节 `f8ae840f…492191e`。 |
| 验证 | 四套测试全绿；新增 4 条断言：开房带 4 位房间码 / 广播里能解析出房间码 / 老版本广播没有房间码 / 空房间码不给进。 |
## 4.27.2 联机面板：说明不再多一行 + 修掉四个小毛病（开发版）

| 项 | 内容 |
| --- | --- |
| 一句话 | 删掉面板左列那句「自动出招已取消…」，说明改成按实际行数占位；顺手修了四个跟出招窗口有关的竞态 |
| 删哪一行 | `Net/NetUI.cs` 原 218-236 行整块重写：去掉「自动出招已取消（老版本选过「双方自动」的，这一局也按手操打）」这一行 label，标题「对战模式（固定：双方手操）」下面直接接说明；`setTop = contentBottom - 78f` 仍是本局设定的锚点，说明区往上排 |
| 排版 | 说明文字用 `UiTheme.SmallWrap.CalcHeight(new GUIContent(modeNote), lw)` 实测行数（下限 58 像素），`modeNoteTop = setTop - 10f - modeNoteH`、`modeLabelTop = modeNoteTop - 30f`；窗口特别矮时才退回固定位置（`win.y + 404f` / `+432f`） |
| 修 1：等对面仍记招 | `NetBattle.LocalPick` 与 `InterceptNativeAction` 都加 `WaitingPeer` 判断：等对面出招时点原版按钮一律吞掉，不再被记成下一招（以前会回合错位、两边各打各的） |
| 修 2：刚亮就点没反应 | `InterceptNativeAction` 原来要求 `WaitingPick` 才记招，面板刚亮、`Exchange` 还没接手的那零点几秒点的会被丢掉；现在改成 `if (WaitingPeer || _pickReady) return false;`，先记下，等窗口开了就用上（`_pickRound` 保证上一回合的残留会作废） |
| 修 3：重放上一回合 | `Patches.Patch_ForcedEnemyAction` 加回合校验：`var cm = CombatManager.Instance; if (cm == null \|\| NetBattle.ForcedRound != cm.CurrentRounds) return true;`，回合号对不上就不插手 |
| 修 4：Probing 残留 | `NetBattle.Reset()` 里补 `Probing = false;`（以前异常路径下可能一直是 true，导致 `Patch_PlayerCanUseAnyAction` 一直放行） |
| 文案 | `Net/NetPickUI.cs` 等对面时改「对方点完这一回合才结算（最多等一分钟），结算完才轮到你出下一招」——以前写「等不及可以继续用原版按钮」，实际那会儿点了不算 |
| 验证 | 构建 0 警告 0 错误；engine 4/8/16 `failures=0`、conditions 九组、net 协议 / 手操 / 闲置 / 无法行动全绿；`tests/net/SessionTest.cs` 的出招窗口用例按新语义重写（面板刚亮先记下 / 等对面时吞掉） |
| 产物 | DLL 1123840 字节 `55582B8B…FA0760C3`；README.txt 198611 字节 `0FA0E8B6…7A339F39`；开发包 1047286 字节 `ECB1C55E…76C44AD1`（11 项，包内 rollback 仍 4.23.95） |
## 4.27.1 联机：只剩手操出招 + 战斗中不显示控制条 + 闲置不再出错（开发版）

| 项 | 内容 |
| --- | --- |
| 一句话 | 联机固定双方手操；对局里不再显示那条会跟对面不同步的控制条；招式条的「闲置」不会再让两边各打各的 |
| 自动出招取消 | `Net/NetBattle.cs` 的 `Mode` 默认值、`HostBegin()`、`OnStartReceived()` 全部固定 `ModeBothManual`；`Net/NetUI.cs` 删掉「双方自动」按钮和 `DrawModeBtn`，模式区改成一行只读说明；`ModeAuto` 常量与协议字段保留，只为跟老版本握手说得通——老版本发来的 0 也按双方手操打 |
| 控制条 | `ArenaUI.cs:575` 的 `DrawBattleBar(vw, vh);` 改成 `if (!NetSession.InBattle) DrawBattleBar(vw, vh);`：换人 / 返回 / 暂停 / 资料 / 手操 / 翻转 / 重打 / 收起 / 速度这些按钮在联机里都会和对面不同步；单机、本地对战照旧 |
| 闲置出错（根因） | 原版 `CombatManager.StartAction`（`CombatManager.cs:602-605`）在「玩家没表露意图 + 敌方能动 + 命中率过随机」时会 `_enemyActionResult = _enemyAction.GetActionByPlayerAction(playerActionResult)`，而 `CombatActionController.GetActionByPlayerAction`（`CombatActionController.cs:879`）对 `無動作` 落到 `default:` 随机派招 → 把 `NetBattle.ApplyEnemyField` 刚同步进来的招顶掉 |
| 闲置出错（修法） | 新增 `Patches.Patch_ForcedEnemyAction`（Harmony 前缀挂在 `CombatActionController.GetActionByPlayerAction`）：联机对局且 `NetBattle.HasForcedEnemy` 时直接 `__result = new CombatActionResult { Action = NetBattle.ForcedEnemy };` 并返回 false，敌方一律按同步下来的招走 |
| 没法行动（第二条路） | 原版 `StartRound`（`CombatManager.cs:778-785`）在 `!_playerAction.CanUseAnyAction()` 时自己 `StartAction(無動作)` 再 `yield break`，完全绕过联机换招 → 两边分叉（对面还在等，你已进下一回合）。新增 `Patches.Patch_PlayerCanUseAnyAction` 把本方「能不能动」顶成 true，出招面板照常亮，玩家在招式条上点「闲置」跳过这一回合，两边仍然同步 |
| 探测不受影响 | `NetBattle.Probing` 在 `Exchange` 探 `CanUseAnyAction()` 的那一下置 true，补丁直接放行；超时兜底（等对面最多 1 分钟）不变 |
| 验证 | 构建 0 警告 0 错误；engine 4/8/16 `failures=0`、conditions 九组、net 协议 / 手操 / 闲置 / 无法行动全绿。`tests/net/SessionTest.cs` 的房主与客端换招用例补了 `NetBattle.LocalPick(CombatActionType.拳);`（联机只剩手操，换招前要有一招玩家点的招） |
| 产物 | DLL 1123840 字节 `E868E376…D3EE5F`；README.txt 197065 字节 `8AF6B92F…BF3490EF`；开发包 1046752 字节 `C4A56C12…25CC90CC`（11 项，包内 rollback 仍 4.23.95） |

## 4.27.0 联机候场：会改到两边人物的按钮全部锁住（开发版）

| 项 | 内容 |
| --- | --- |
| 一句话 | 房间连着的时候，「随机配置 / 交换左右 / 方案 / 存档位」直接变灰点不动；「发令枪 / 连战 / 锦标赛」也一并锁住，联机只能改自己这一侧。 |
| 锁哪四颗 | 随机配置（`RandomizeBuilds`）、交换左右（换 `LeftBuild` / `RightBuild`）、方案（`_matchupWindow`）、存档位（`OpenPresetWindow(1, null)`）——以前只弹一句提示、按钮照样能点，手快就把对面那侧也改了。 |
| 还锁三颗 | 发令枪（`ArenaRuntime.StartGun`）、连战（`ChainMode`）、锦标赛（只锁「进入」；进行中的「退出锦标赛」仍可点）：它们改的是整局流程，而联机是一局一局、双方都同意才开打。 |
| 收掉旧状态 | 连上时若还开着连战自动关掉（`ChainMode = false` + `OnChainQueueChanged()`）；已打开的「方案」「存档位」窗口一并收起（`_matchupWindow = false`、`_presetWindow && _presetTab == 1` → false）。 |
| 状态栏 | `ConfigStatus` 为空时常驻「联机中：随机配置 / 交换左右 / 方案 / 存档位 / 发令枪 / 连战 / 锦标赛 已锁定，各自只调自己这侧」。 |
| 实现 | `ArenaUI.DrawConfig` 标题栏一组 `netLockTop` / `guiPrevTop`、底栏一组 `netLockCfg` / `guiPrevCfg`，用 `GUI.enabled = false` 包住整颗按钮、画完立刻还原（`UiTheme.Btn` 内部就是 `GUI.Button`，尊重 `GUI.enabled`）。 |
| 不影响单机 | `NetSession.Live` 为假时这些分支一次都不进，单机 / 本地对战行为完全不变。 |
| 产物 | DLL 1123328 字节 `F4AAD2A1…106848FA`；开发包 1045983 字节 `9C2E7266…5B35BC53`；README.txt 195319 字节（首行 v4.27.0）。 |
| 验证 | 构建 0 警 0 错；engine 4/8/16 `failures=0`、conditions 九组、net 协议 + 手操 + 闲置，`SESSION OK`。 |
## 4.26.9 联机：打完一局直接回选人界面 + 没法行动也能继续 + 只改自己这侧（开发版）

| 项 | 内容 |
| --- | --- |
| 一句话 | 一局打完不再弹那个「再战 / 更换配置 / 返回」的结算窗（联机时按哪个都会离场断线），改成自动回选人界面；只能闲置的回合也有「闲置」可点，不再卡住；联机选人界面只能改自己这一侧。 |
| 断线根因 | 结算窗的按钮都会走 `LeaveArena()` → `NetGlue.OnLeaveArena()` → `SendBye` → 对方 `MsgBye` 静默 `Stop()`。 |
| 结算界面 | 新增 `ArenaRuntime.NetResult`（`OnGameOver` 里 `Phase = Finished` 之前置位、`ChangeBuild()` 里清除）与 `ArenaUI.DrawNetResult`：联机时只显示「这一局你赢了 / 输了」「本局共 N 回合」「马上回到选人界面…」，不画任何按钮，也不弹奖励窗。 |
| 自动回界面 | `ReturnToLobbyAfterBattle()` 的等待 4 秒 → 2.5 秒，`ChangeBuild()` 重载 Combat 场景 → 两边回到选人界面，房间与樱花隧道都留着。 |
| 没法行动 | 招式条加第 6 颗「闲置」（`CombatActionType.無動作`，始终可点，六颗 `bw=112f, gap=8f`）；原版出招面板 1.5 秒不出现时 `TryAuto` 也照样自动出招（新增 `_netPanelWait`），不再整局干等。 |
| 等待上限 | 等对面出招 120 秒 → 60 秒（状态栏改「最多 1 分钟」）；回合已推进（`m.CurrentRounds != round`）立刻停止等待。 |
| 只改自己 | 联机时禁用「同血量 / 同气力」（会同时改对面）；存档位窗口「存右 / 读右」置灰，说明改「联机时只能存 / 读自己这一侧」。 |
| 产物 | DLL 1122816 字节 `0B341A09…35A0DB4`；开发包 1045340 字节 `9027F7C4…D3FE4584`；README.txt 193893 字节 `8895061F…42D3EFD`。 |
| 验证 | 构建 0 警 0 错；engine 4/8/16 `failures=0`、conditions 九组、net 协议 + 手操 + 新增两条「闲置」断言，`SESSION OK`。 |
## 4.26.8 联机窗口：文字不再重叠、也不再被切掉（开发版）

发布：2026-12-06（开发版；正式稳定版仍是 4.23.95）

| 项 | 内容 |
| --- | --- |
| 一句话 | 联机面板改成「先占位再排字」：底部状态区按实际行数量高，正文一律排在它上面；右列房间列表也自动让位给下方的「手输地址」块，不再叠字、不再被盖住 |
| 根因 | 底部状态/提示块写死 `win.yMax - 104f` 高 96px，提示又是三行长句 → 往上顶到右列「也可以直接填对方的地址」（`win.yMax - 166f`）与「连接这个地址」按钮（`win.yMax - 140f`），左列「本局设定」（`win.y + 534f` 高 76）也被压住；右列自己的提示（`win.yMax - 100f`）几乎与它完全重合 |
| 底部 | `NetUI.DrawNetPanel` 先算 `footStatusH` / `footHintH`（`UiTheme.SmallWrap.CalcHeight(new GUIContent("\u2060" + 文本), footW)`，各 `Mathf.Max(22f, …)`）→ `footH = 两者之和 + 6f` → `footTop = win.yMax - 14f - footH` → `contentBottom = footTop - 12f`；提示缩短成「两页切换：同一个路由器用「局域网联机」，异地用「樱花映射（异地）」。第一次开房 Windows 会弹防火墙，记得点允许。」，状态一行、说明一块 |
| 局域网页 | 新增 `joinHintH` 与 `joinTop = contentBottom - 66f - joinHintH`：「也可以直接填对方的地址」（`joinTop`）、输入框与「连接这个地址」（`joinTop + 26f`）、提示（`joinTop + 62f` 高 `joinHintH`）当成一个整块；房间列表 `area` 高度改成 `Mathf.Max(90f, joinTop - 12f - (win.y + 128f))`，列表再长也压不到输入框 |
| 左列 | `对战模式` 标题 / 模式按钮 / 模式说明 / 本局设定 四块从底部往上算：`setTop = contentBottom - 78f`、`modeNoteTop = setTop - 8f - 72f`、`modeRowTop = modeNoteTop - 36f`、`modeLabelTop = modeRowTop - 28f`（720 高窗口下 ≈ 554 / 476 / 440 / 412）；窗口特别矮时退回原来的固定位置，保证还能点 |
| 产物 | DLL 1121792 字节 `3fafb6a6…cbbed5e`；开发包 `CricketArena_4.26.8.zip`（1044137 字节，`65280A52…6274A80A`，11 项，包内 rollback 仍 4.23.95）；README.txt 192274 字节 `67e6e419…b93fc985` |
| 验证 | 构建 0 警告 0 错误；三套测试全绿：engine 4/8/16 `failures=0`、conditions 九组 `ALL OK`、net 协议 27 项 + 手操 + 无法行动 + 5 条断言 `SESSION OK` / `ALL OK` |
## 4.26.7 招式条：去掉建议出招 + 选完锁住 + 同时出招更稳（开发版）

发布：2026-12-06（开发版；正式稳定版仍是 4.23.95）

| 项 | 内容 |
| --- | --- |
| 一句话 | 招式条不再给「建议招」，点完这一招五颗按钮锁住；顺手修了「等对面出招时点原版按钮会被误记成下一招」这个让两边回合错位的根因 |
| 去建议 | `NetBattle` 删掉 `SuggestedAction`（`Exchange` 里的赋值与 `Reset()` 里的清零一起去掉）；`Net/NetPickUI.cs` 不再高亮推荐招，提示行改成「点下面的按钮，或点游戏原版下方的出招按钮都行」 |
| 选完锁住 | 新增 `NetBattle.HasLocalPick`（= `_pickReady`）、`PendingPick`（= `_pick`）、`LastPick`；`LocalPick` 开头先 `if (_pickReady) return;` —— 同一回合只认第一下。条上 `picked` 时五颗按钮 `usable=false` 全灰，提示「已选 X，等对方出招…」；`WaitingPeer` 阶段显示「你已选 X；对方点完这一回合才结算（最多等两分钟）」 |
| 同时出招 | `InterceptNativeAction` 重排判断顺序：① 先消费 `_submitOpen`（AutoPick 提交本方已选的招，先于其它判断，不会漏消费残留到下一回合）② 再判 `Active / InBattle / LocalManualSide` ③ `if (!WaitingPick \|\| _pickReady) return false;` —— 不在出招窗口、或这一回合已经选过，这一下直接吞掉：既不记招，也不让原版把它直接打出去 |
| 简体 | 简体映射挪进 `NetBattle.ActionLabel(...)`（用字符串比对：`嘴砲→嘴攻`、`備揍→背揍`、`StartsWith("絕招")→绝招`，不直接引用枚举成员，测试工程的精简枚举也能编过）；`NetPickUI.Label` 改成转调它 |
| 测试 | `tests/net/SessionTest.cs` 加 5 条断言：不在出招窗口点原版按钮被吞掉且不记招；出招窗口第一下被记下；同一回合第二下不覆盖已选的招 |
| 产物 | DLL 1121280 字节 `17de460f…8694a1`；开发包 `CricketArena_4.26.7.zip`（1043708 字节，`5D3A966E…DF160E0E`，11 项，包内 rollback 仍 4.23.95）；README.txt 191143 字节 `6e5c541b…8fa413f` |
| 验证 | 构建 0 警告 0 错误；三套测试全绿：engine 4/8/16 `failures=0`、conditions 九组 `ALL OK`、net 协议 27 项 + 手操 + 无法行动 + 5 条新断言 `SESSION OK` / `ALL OK` |
## 4.26.6 招式条：按钮改简体 + 按你定的顺序 + 整条可拖动（开发版）

发布：2026-12-06（开发版；正式稳定版仍是 4.23.95）

| 项 | 内容 |
| --- | --- |
| 一句话 | 招式条五颗按钮换成简体、顺序改成 嘴攻 / 捅人 / 背揍 / 暗器 / 绝招，整条可以按住标题拖到任意位置 |
| 按钮 | `Net/NetPickUI.cs` 的 `DrawNetPickBar` 里五颗按钮重排：`嘴攻`（`CombatActionType.嘴砲` + `CanUseTalkAction`）/ `捅人`（`捅人` + `CanUseAttackAction`）/ `背揍`（`備揍` + `CanUseBlockAction`）/ `暗器`（`暗器` + `CanUseWeaponAction`）/ `绝招`（`GetCurrentUltimateLevel()` + `CanUseUltimateAction`）；按钮宽度与位置算法不变（122×34、间距 10） |
| 简体 | 新增 `internal static string Label(CombatActionType)`：`嘴砲→嘴攻`、`備揍→背揍`、`絕招1/2/3→绝招`，其余原样；标题下的「建议：X」也走这个映射，不再出现「嘴砲 / 備揍」 |
| 拖动 | 新增 `private static Vector2 _pos; private static bool _hasPos; private static bool _dragging; private static Vector2 _grab;`；按住条顶 34px（标题那一条）`MouseDown` 开始拖，`MouseDrag` 时 `_pos = ev.mousePosition - _grab` 并 `Mathf.Clamp` 夹进 `[0, vw-w] × [0, vh-h]`，`MouseUp` 结束；`_hasPos` 为 false 时用默认位置（下方居中 `(vw-w)/2, vh-286f`） |
| 复位 | `DrawNetPickBar` 开头 `if (!NetBattle.Active) { _hasPos = false; _dragging = false; return; }` —— 一局结束条回到默认位置，下一局不用再拖回来 |
| 提示 | 条上两处提示末尾加「（按住标题可拖动）」；`NetUI.NetHelpLines` 第 3 节改成「（嘴攻 / 捅人 / 背揍 / 暗器 / 绝招）…条可以按住标题拖到顺眼的地方」 |
| 产物 | DLL 1121280 字节 `5dfacf86…b2e4e760`；开发包 `CricketArena_4.26.6.zip`（1043150 字节，`ADCF2328…A56FC682`，11 项，包内 rollback 仍 4.23.95）；README.txt 189707 字节 `8e89600c…a3f5a79d` |
| 验证 | 构建 0 警告 0 错误（`絕招2` / `絕招3` 枚举确认存在）；三套测试全绿：engine 4/8/16 `failures=0`、conditions 九组 `ALL OK`、net 协议 + 手操 + 无法行动 `SESSION OK` / `ALL OK` |
## 4.26.5 联机窗口：文字不再被切 + 场景显示中文名 + 招式条加回来（开发版）

发布：2026-12-06（开发版；正式稳定版仍是 4.23.95）

| 项 | 内容 |
| --- | --- |
| 一句话 | 修联机面板里长句被下一块盖掉、场景显示成 `CL_1402_01`，并把远程联机手操的招式条加回来 |
| 排版 | `NetUI.DrawNetPanel` 左列原是「写死 y 偏移 + 固定高度」的 `GUI.Label`，折行后多出的行被下一块盖住。现在「对战模式」说明 44 → 70px（4 行）、「本局设定」`win.y + 512f`(60) → `win.y + 534f`(76)、底部状态/提示区 `win.yMax - 62f`(56) → `win.yMax - 104f`(96)，提示文案缩短成两行；「我出战 / 对面角色 / 对外地址 / 发给对方」的长名字与长地址用 `Trim(...)` 截断 |
| 场景名 | `NetUI` 里原来 `string sScene = (SceneRandom || string.IsNullOrEmpty(SceneLevelName)) ? "随机" : SceneLevelName;` 直接显示关卡内部名；改成 `ArenaRuntime.ScenePickLabel()`（`ArenaRuntime.cs:2036`：随机 → 「随机」，找不到 → 「默认」，否则 `Desc` 空就 `Name`） |
| 招式条 | 重新加回 `Net/NetPickUI.cs`（4.26.3 曾整份删除）：`DrawNetPickBar(vw, vh)` 在 `NetBattle.Active && (WaitingPick || WaitingPeer)` 时画 780×116 的条，位置 `(vw - w) / 2f, vh - 286f`；标题「第 N 回合：轮到你出招（双方手操）」/「第 N 回合：等对方出招…」；五颗 122×34 按钮（捅人 / 暗器 / 嘴砲 / 絕招 / 備揍）按 `CanUseAttackAction` / `CanUseWeaponAction` / `CanUseTalkAction` / `CanUseUltimateAction` + `GetCurrentUltimateLevel` / `CanUseBlockAction` 置灰，建议招用 `ButtonOn` 高亮，点击走 `NetBattle.LocalPick` |
| 入口 | `ArenaUI.cs` 的 `case ArenaPhase.Fighting` 里 `DrawBattleBar(vw, vh);` 之后加 `NetPickUI.DrawNetPickBar(vw, vh);`。条上按钮与原版出招按钮并存：原版按钮仍由 `Patches.cs` 的 `Patch_ActionPublic` → `NetBattle.InterceptNativeAction` 拦截 |
| 文案 | `NetUI.NetHelpLines` 第 3 节改成「点屏幕下方弹出来的联机招式条，或游戏原版下方的出招按钮」；面板「对战模式」说明同步改写 |
| 产物 | DLL 1120768 字节 `b08cdfe1…14e27a1b`；开发包 `CricketArena_4.26.5.zip`（1042519 字节，`F3F328C9…9730881C`，11 项，包内 rollback 仍 4.23.95） |
| 验证 | 构建 0 警告 0 错误；`bash run_tests.sh` engine 4/8/16 `failures=0`、conditions 九组、net 协议 27 项 + 手操 + 无法行动全 OK（`SESSION OK` / `ALL OK`） |
## 4.26.4 联机：打完一局不断线 + 没法行动也不卡 + 手操不再白等（开发版）

发布：2026-12-06（开发版；正式稳定版仍是 4.23.95）

| 项 | 内容 |
| --- | --- |
| 一句话 | 修「一局打完还是掉线、回不到选人界面」+「一方无法行动时比赛卡死」+「移除招式条后联机手操发卡」 |
| 掉线根因 | 客端本机常比房主先打出「战斗结束」。`ArenaRuntime.OnGameOver` 的客端分支原来 `_settled = false; yield break;`，协程一结束原版收尾继续跑 → 客端离开 Combat 场景 → `LeaveArena()` → `NetGlue.OnLeaveArena()` → `SendBye` → 房主 `MsgBye` 分支静默 `Stop()`（真机日志里既无 `[net] leaving arena` 也无 `link lost`，正是这条不打日志的路径） |
| 客端等结果 | 改成在原地等房主结算包最多 20 秒（循环里滑动 `_settledAt`，让后到的 `MsgEnd` 走「6 秒内已结算」去重），拿到后 `win = !NetBattle.SettleLeftWon`；超时才按本机结果收场并 `netBattle = false` |
| 结果字段 | `NetBattle` 新增 `SettleReady` / `SettleLeftWon`；`Reset()` 故意不清（`EndBattleToLobby()` 会调 `Reset()`），只在 `HostBegin` / `OnStartReceived` 里清 |
| 自动回界面 | 新增 `ArenaRuntime.ReturnToLobbyAfterBattle()`：结算后 `WaitForSecondsRealtime(4f)` → 校验 `Enabled` / `Phase != Configuring` / `NetSession.State == Lobby` → `ChangeBuild()`（与「更换配置」同一条路：`ReloadCombat()` 重载 Combat 场景，不碰 `NetSession`） |
| 无法行动 | `Exchange` 手操段每 0.2 秒探一次 `m.PlayerAction.CanUseAnyAction()`，连续 0.8 秒为 false 就跳出，照样把建议招发出去（日志 `[net] round N 本方无法行动，自动继续 X`）；等对面 300 秒 → 120 秒，等不到就「先各打各的」 |
| 卡顿 | ① `AutoPick` 的节奏地板加 `&& !NetBattle.LocalManualSide`；② 收尾 `WaitForSecondsRealtime(1.5f)` → 联机手操 0.2 秒；③ `ApplyEnemyField` 的反射改 `EnemyActionField()` 缓存 `FieldInfo`；④ `_pickLogRound` 让同回合日志只记一下 |
| 界面文案 | `NetUI` 教程补「没法行动（按钮全灰）时自动按备份招继续，最多等两分钟，不会卡死」 |
| 协议 | 未变（`NetProto.Version` 仍是 2，无新增消息） |
| 产物 | DLL 1119232 字节 `af4fb332…4177613d`；开发包 `CricketArena_4.26.4.zip`（1041007 字节，`B5E08122…0ADABBAB`，11 项，包内 rollback 仍 4.23.95） |
| 验证 | 构建 0 警告 0 错误；`bash run_tests.sh` engine 4/8/16 `failures=0`、conditions 九组、net 新增「无法行动：照样把建议招发出去（不死等）」与「无法行动：结束后不再等出招」两条断言，`SESSION OK` / `ALL OK` |
## 4.26.3 联机：手操点游戏原版按钮 + 打完一局能接着打（开发版）

发布：2026-12-06（开发版；正式稳定版仍是 4.23.95）

| 项 | 内容 |
| --- | --- |
| 一句话 | 修「联机手操时屏幕下方多一条 MOD 自绘的招式条」+「一局打完就断线，回不到选人界面换人 / 改数值」 |
| 招式条 | `Net/NetPickUI.cs` 整份删除；`ArenaUI.cs` 里 `DrawBattleBar(vw, vh);` 之后的 `DrawNetPickBar(vw, vh);` 换成一行注释。轮到谁出招，直接点游戏原版最下方那排出招按钮 |
| 拦截入口 | `Patches.cs` 的 `Patch_ActionPublic` 从 `private static void Prefix(CombatActionType playerAction)` 改成 `private static bool Prefix(...)`：先照旧记录 Calls / LastStack / DiagTrace，再 `return NetBattle.InterceptNativeAction(playerAction);` |
| 拦截与放行 | `NetBattle.InterceptNativeAction`：非联机手操返回 `true`；`_submitOpen` 那次（AutoPick 真正提交）返回 `true` 并清标记；其余情况 `LocalPick(act)` 记招、`WaitingPick = true`、状态栏「已选 XX，等对方出招…」，返回 `false`（这一下不执行）。`ArenaRuntime` 的 AutoPick 在 `m.Action(act)` 之前调 `NetBattle.ArmSubmit()` |
| 不误吃不误清 | `LocalPick` 不再要求 `WaitingPick`（面板刚亮就点也有效）；新增 `_pickRound` 记住这一下属于哪一回合，`Exchange` 只作废「明确属于上一回合」的残留点击，`CombatManager.Instance` 为空时视为未知、不误清 |
| 打完一局 | `HostFinish` / `OnPeerEnd` 里的 `NetSession.Stop()` 换成新增的 `NetSession.EndBattleToLobby()`：`NetBattle.Reset()`、清握手残留（`PeerAskedStart` / `StartAsked` / `PeerPick*`）、`State = Lobby`、状态栏「本局结束：可以换人、改数值，再点「请求开战」打下一局」——连接不断，客端也照样收到房主的 MsgEnd 后结算 |
| 候场同步 | 新增 `NetGlue.OnBattleReturned()` 清空 `_lastTeamLine` / `_lastRulesSig`，下一帧把改过的人物配置、对战场景、战斗音乐、赛制重新报给对面 |
| 面板文案 | `NetUI` 教程第 3 节与模式说明改成「用游戏屏幕下方原版的出招按钮点」；「一局打完连接会断开」的小贴士改成「一局打完退回大厅，两边都能换人、改数值，樱花隧道一直开着就行」 |
| 协议 | 未变（`NetProto.Version` 仍是 2，无新增消息；`MsgEnd` 语义从「断开」变成「本局结束回候场」，旧版客户端收到仍按原样结算） |
| 产物 | DLL 1116672 字节 `a3926e69…7884f656`；开发包 `CricketArena_4.26.3.zip`（1039017 字节，`D0A66264…178744DC`，11 项，包内 rollback 仍 4.23.95） |
| 验证 | 构建 0 警告 0 错误；`bash run_tests.sh` engine 4/8/16 `failures=0`、conditions 九组、net 协议 + 手操 `SESSION OK` 全绿（客端结算断言改成「回到 Lobby 且连接还在」；`tests/net/Stubs.cs` 补了 `CombatManager.Instance` 与 `NetGlue.OnBattleReturned` 桩） |
## 4.26.2 修：打开选人界面时误触背后的按钮（开发版）

发布：2026-12-06（开发版；正式稳定版仍是 4.23.95）

| 项 | 内容 |
| --- | --- |
| 一句话 | 修「点开更换人物 / 规则 / 界面这些弹层之后，点选人列表的下半部分会顺手触发底栏按钮（最常见的是直接把战斗开起来了）」 |
| 根因 | 弹层打开时外层确实禁用了配置界面（`GUI.enabled = !modalOpen`），但画完左右两栏的列表之后有一句无条件 `GUI.enabled = true`（`DrawSide` 里 `if (netPeer) GUI.enabled = false; DrawList(listRect, build, view, isLeft); GUI.enabled = true;`），把外层那道闸门抬掉了 —— 之后画的底栏按钮全部重新可点 |
| 修法 | 改成「存 → 改 → 还原」：`bool listEnabled = GUI.enabled; if (netPeer) GUI.enabled = false; DrawList(...); GUI.enabled = listEnabled;` |
| 覆盖范围 | 更换人物（选人）、添加队员（`_tourSlot`）、规则（`_rulesPanel`）、界面（`_uiPanel`）、统计（`_statsPanel`）、预设（`_presetWindow`）、对战场景（`_scenePicker`）、战斗音乐（`_musicPicker`）、联机面板（`_netPanel`）一起修好 |
| 关窗穿透 | 弹层是在「同一次鼠标抬起」时关闭的，那一下很容易落到同一位置的底栏按钮上。新增 `_cfgModalClosedAt`：关闭后 0.2 秒内背景继续禁用，并 `Event.current.Use()` 吞掉这一次 `MouseUp`（与 4.23.95 锦标赛窗口同一做法） |
| 不受影响 | 战斗中的暂停窗口、战斗中调整、联机面板本身不受影响；列表在正常状态下照旧可点可滚 |
| 产物 | DLL 1117184 字节 `adb11662…8da484c7f`；开发包 `CricketArena_4.26.2.zip`（1038666 字节，`3E181306…33DD3C4B8`，11 项，包内 rollback 仍 4.23.95） |
| 验证 | 构建 0 警告 0 错误；`bash run_tests.sh` engine 4/8/16 `failures=0`、conditions 九组、net 协议 27 项 + `SESSION OK` 全绿 |
## 4.26.1 连战队列：选错了人能移掉了（开发版）

发布：2026-12-06（开发版；正式稳定版仍是 4.23.95）

| 项 | 内容 |
| --- | --- |
| 一句话 | 修「开了连战之后，有些人加进队列就再也移不掉」 |
| 根因 | 「我的捏人」用 `DisplayName == sb.Name` 判在不在队里，而 `ArenaData.NewBuild` 不设 `DisplayName` → 从人物列表加进队列的人永远判成「不在队里」，按钮永远写「加入连战」，只能一直加、移不掉 |
| 认人方式 | 改成按「角色 + 自定义名字」认人（`ChainIndexOf(left, charId, displayName)`），同一个角色可以挂多套捏人 |
| 单一入口 | 连战下人物列表每行只留一颗「加入连战 / 移出连战」；以前还有一颗「选择」也会无条件 `q.Add(...)`，同一个人点两下就进两份 |
| 我的捏人 | 按钮状态跟着队列走（加进去之后显示「移出连战」），点第二下就是移出，底部状态栏回一句「已移出连战」 |
| 只剩 1 人 | 卡片「排序」条件 `q.Count > 1` → `q.Count > 0`：队列编辑器是唯一的移除入口，以前人数 ≤ 1 就不给进，等于把最后一个人关在队伍里 |
| 队列空 | `ShownBuild` 不再回落到旧的 `LeftBuild / RightBuild`（被删的人不会继续显示），卡片写「连战队列为空：点「更换人物」加人」 |
| 赵活 | 只能在左队：开连战时自动把右队里的赵活移出并提示；从「我的捏人」往右队加赵活会被拦下（右侧列表本来不列赵活，加进去界面上找不到那一行） |
| 不跳人 | `ChainViewIndex` 把 `_chainShowLeft / _chainShowRight` 夹回各自队列范围，`CycleChainPreview` 用它取模，队列变短后「正在看第 N 位」不会再越界 |
| 产物 | DLL 1116672 字节 `b7312f24…ecea9c8a`；开发包 `CricketArena_4.26.1.zip`（1038037 字节，`BEDCB0D8…FB84EC`，11 项，包内 rollback 仍 4.23.95） |
| 验证 | 构建 0 警告 0 错误；`bash run_tests.sh` engine 4/8/16 `failures=0`、conditions 九组、net 协议 27 项 + `SESSION OK` 全绿 |
## 4.26.0 联机：各看自己这侧 + 对面只读 + 开战要双方同意（开发版）

发布：2026-12-06（开发版；正式稳定版仍是 4.23.95）

| 项 | 内容 |
| --- | --- |
| 一句话 | 远程联机从「能连上」推进到「像单机一样各看自己这侧」：视角、选人界面、只读保护、房主定设定、双方同意开战 |
| 视角 | 开打后房主始终是「自己在左、对面在右」；客人这边自动翻转成「自己在左、房主在右」。两边各自的左下角血条/气力条都是自己的，绝招按钮也在自己这侧 |
| 选人界面 | 进房间后左右两栏分别显示房主和客人的人物卡；卡片副标题标「你（房主）/ 你（客人）/ 对方（客人）/ 对方（房主）」，对面换了人这边立刻刷新 |
| 只读保护 | 对面那栏：「更换人物」「保存人物设置」「粘贴」「筛选」「预设」全部禁用，列表整块 `GUI.enabled = false`（还能滚动、能翻页签看配置，就是改不动） |
| 禁用的整队操作 | 联机候场时「随机配置」「交换左右」「方案」「锦标赛」都会提示不可用，避免一方操作把两边配置一起改掉 |
| 房主定设定 | 对战场景、战斗音乐、赛制由房主选，改动即时同步给客人；面板左列显示只读「本局设定：场景・音乐・赛制」，客人点这几项只有提示 |
| 开战同意 | 房主「请求开战」→ 客人出现「同意开战 / 先等等」→ 同意后房主才发开局包；房主按钮变「等对方同意…」，不会单方面把对面拖进战斗 |
| 协议 | `NetProto.Version` 升到 2；新增 `MsgRules`(12) / `MsgStartAsk`(13) / `MsgStartOk`(14)。`NetSession` 新增 `PeerBuild` / `PeerAskedStart` / `StartAsked` 与 `SendRules()` / `AskStart()` / `SendStartOk(bool)`；`NetGlue.Tick` 在候场时同步队伍与本局设定 |
| 实现 | 新增 `ArenaOverlay.ApplyPeerBuild` / `ApplyPeerRules`（NetUI.cs）；`NetSession.MsgStartOk` 同意后 `HostBegin()` 并收起面板；`tests/net` 新增「请求开战 → 设定包 → 同意 → 开局包」与「对方队伍摆到右侧」断言 |
| 兼容 | 两边 MOD 版本必须一致（握手比对）；老版本对端不认识新消息号，会在握手阶段就因版本不同被拦下 |
| 验证 | 构建 0 警告 0 错误；engine 4/8/16 `failures=0`、conditions 九组、net 协议 27 项 + `SESSION OK` 全绿 |
## 4.25.2 联机教程重写（开发版）

发布：2026-12-05（开发版；正式稳定版仍是 4.23.95）

| 项 | 内容 |
| --- | --- |
| 一句话 | 把「两台不同电脑怎么连上」写全：游戏内教程扩成 6 节 + 顶部跳转按钮，另附一份可以直接发给朋友的完整图文教程 |
| 游戏内 | 联机面板右上「教程：开/关」：分成 **开打前 / 局域网 / 异地联机 / 对战模式 / 报错 / 小贴士** 六节，窗口顶部「准备 / 局域网 / 异地联机 / 对战模式 / 报错」五个按钮直接跳到对应小节 |
| 排版 | `DrawNetHelp` 改成先按当前宽度用 `GUIStyle.CalcHeight` 量高度、长句自动折行（原来单行不折、超出被截断成半句）；窗口 780×680，内容可滚动 |
| 开打前 | 两边装同一版本（版本号在面板底部）、两边都按 `P` 进竞技场（停在标题画面收不到连接）、两边各自选人；写清不一致会报「版本不一致：对方 x，本机 y」 |
| 局域网 | 按「房主①② / 客人①②」分步：开房 → 防火墙允许 → 客人从「局域网里的房间」加入或手输 `192.168.x.x:47778`；扫不到房间＝不在同一网段 / AP 隔离 / 端口写错 |
| 异地 | 先讲「谁要准备什么」（只有房主要樱花账号+实名+启动器，客人只要一行地址）；房主 6 步（注册实名 / 装启动器 / **先开房** / 建 TCP 隧道 `127.0.0.1:47778` / 日志拿 `域名:端口` / 填「映射地址」复制邀请）；客人 4 步；强调「先开房、再开隧道」 |
| 对战模式 | 双方自动 / 双方手操分别说明；手操时屏幕下方按钮条怎么点、标「建议」的是哪一招 |
| 报错 | 7 条常见提示逐条「什么意思 + 怎么修」（版本不一致 / 域名解析失败 / 连接超时 / 对方没开房 / 握手超时 / 30 秒没数据 / 端口开不了） |
| 小贴士 | 一局打完要重新开房（樱花隧道不用重建）、中途退出会自动断开、别在同一台电脑开两个游戏测试、局域网与异地共用 47778 端口 |
| 附 | 工作区 `樱花映射联机教程.md` 重写成完整版：两条路对照表、局域网 / 异地分章、名词解释（IP / 端口 / 内网穿透 / AP 隔离）、公平性说明、十个常见误区、一页速查卡 |
| 验证 | 构建 0 警告 0 错误；engine 4/8/16 `failures=0`、conditions 九组、net 协议 27 项 + `SESSION OK` 全绿 |
## 4.25.1 移除自定义词条（开发版）

发布：2026-12-05（开发版；正式稳定版仍是 4.23.95）

| 项 | 内容 |
| --- | --- |
| 一句话 | 4.24.0 / 4.25.0 的「自定义词条」整块下线，其余功能不变 |
| 界面 | 页签栏回到 6 个（技能 / 武学 / 装备 / 助战 / 数值 / 词条），不再有「自定义」页；页脚不再显示「自定义 N 条」 |
| 战斗 | 战斗内数值页不再出现「自定义 +N」；`@c/xxx` 词条键不再挂载、不再参与份数表与增量计算 |
| 存档 | 人物配置 / 存档位 / 方案 / 词条预设仍按原格式读写（18 列 / 6 列），旧文件里多出来的自定义字段被忽略 |
| 旧档 | 残留的 `@c/xxx` 词条键按「词条不存在」跳过（日志一条 `[arena] special missing`），其它配置照常 |
| 数据文件 | `BepInEx\plugins\CricketArena\custom_specials.txt` 不再读取，可以直接删 |
| 代码 | 删掉 5 个源文件（`ArenaData.Custom.cs` / `ArenaRuntime.Custom.cs` / `ArenaUI.Custom.cs` / `ArenaData.CustomSpecials.cs` / `ArenaRuntime.CustomSpecials.cs`）与 11 处接线 |
| 验证 | 构建 0 警告 0 错误；engine（4/8/16）、conditions（9 组）、net（协议 27 项 + 会话端到端）全绿 |
## 4.25.0 自定义词条就是「词条」页签里的一条（开发版）

发布：2026-12-05（开发版；正式稳定版仍是 4.23.95）

| 项 | 内容 |
| --- | --- |
| 一句话 | 自己写的词条和内置词条一起出现在「词条」页签，能搜、能选、能叠份数、能配条件、能勾「对对方」 |
| 在哪儿写 | 「自定义」页签（第 7 个）只负责定义：名字 / 描述 / 改哪一项（19 项基础数值 + 当前血量 / 当前气力）/ 数值（可勾百分比） |
| 怎么挂上去 | 每条定义右边「＋ 加到本人物」→ 再去「词条」页签像内置词条一样选中它；已挂的显示「✓ 已加入（点掉）」 |
| 效果怎么算 | 每 1 份 = 那一项的固定值或百分比；份数可叠加（和内置词条同一套上限） |
| 条件 / 时机 | 完全走内置词条那套：`once` / `every3` / `hold` / 组合条件、条件设置、「对对方」 |
| 数值页 | 战斗中数值页对应行注记「自定义 +N」，与「武学 / 装备 / 技能」并列 |
| 即时型 | 改「当前血量 / 当前气力」是即时增减，可以填负数 |
| 存档兼容 | 存档 / 存档位 / 方案 / 词条预设都只记 `@c/cN` 这个 key；旧档里 4.24 的自定义效果读档时自动迁移成词条 |
| 上限 | 定义表最多 40 条；每个人物能挂多少条仍受词条上限限制 |
| 文件 | `BepInEx\plugins\CricketArena\custom_specials.txt`，一行一条，可手改 |
| 联机 | 以房主那边的数值为准，客端只演不判 |
| 代码 | `ArenaData.CustomSpecials.cs`（定义表 / 注册进 `ArenaData.Specials` / 迁移）、`ArenaRuntime.CustomSpecials.cs`（份数表 + 增量 + 即时型）、`ArenaUI.Custom.cs`（定义页） |
| 拦截点 | `HasEffectBase` / `CountEffectExact` / `AddSpecial` / `RemoveEffectCopies` / `RemoveDisabledSpecials` / `LiveEffectCopies` / `ApplyLiveEditsRoutine` 里对 `@c/` 前缀走自定义份数表 |
| 测试 | `tests/custom` 扩到 57 项（6 字段往返、坏字段兜底、注册去重、迁移复用一条）；四套测试全绿 |

## 4.24.0 自定义词条：自己写效果（开发版）

发布：2026-12-05（开发版；正式稳定版仍是 4.23.95）

| 项 | 内容 |
| --- | --- |
| 入口 | 「词条」页签右边多出第 7 个页签「自定义」 |
| 条数 | 一个人物最多 12 条；跟着人物配置 / 存档位 / 方案 / 词条预设一起存 |
| 一条效果 | 名字 → 目标（自己 / 对方）→ 改哪一项（19 项基础数值 + 当前血量 / 当前气力）→ 数值（可勾百分比，按该项当前值算） |
| 时机 | 开局触发一次，或第 N、2N、3N… 回合各一次（N = 1~20） |
| 条件 | 无条件 / 自己血量低于 50% / 自己血量不低于 50% / 自己气力低于 30% / 每被打中一次 / 第 3 回合起 / 对方血量低于 50% / 对方气力低于 30% |
| 次数 | 0 = 不限，最多 99 |
| 生效 | 基础数值走本场增量（和武学 / 装备 / 技能一起算进数值页）；当前血量 / 当前气力是即时增减，可以填负数 |
| 看得见 | 战斗中数值页每行的注记多出「自定义 +N」，与「武学 / 装备 / 技能」并列 |
| 联机 | 以房主那边的数值为准，客端的自定义效果只演不判 |
| 代码 | `ArenaData.Custom.cs`（格式 / 校验 / 说明文案）、`ArenaRuntime.Custom.cs`（触发引擎）、`ArenaUI.Custom.cs`（编辑器页） |
| 测试 | 新增 `tests/custom`（34 项：8 字段往返 / 名字含逗号分号 / 多条拼接 / 非法输入 / 范围夹取 / 表项 / 说明文案） |
## 4.23.99 联机模式只留两档 + 局域网 / 樱花映射分页（开发版）

发布：2026-12-05（开发版；正式稳定版仍是 4.23.95）

| 项 | 内容 |
|---|---|
| 对战模式 | 只留 **双方自动**、**双方手操** 两档。原来的一边手操（房主手操 / 客端手操）并入「双方手操」——要手操就两人都点，回合节奏才对得齐，也不会出现一边干等。 |
| 兼容 | 老版本对端发来的模式号 1/2/3 一律按「双方手操」处理，模式对不上不会卡住。 |
| 面板分页 | 右列顶部两个页签「局域网联机 / 樱花映射（异地）」。局域网页＝房间列表 + 重新扫描 + 手输地址；樱花映射页＝①房主建隧道 → 填映射地址 → 复制邀请，②客人填地址连接。 |
| 教程 | 面板内置教程同步改写，只讲这两种模式、两页怎么用；常见报错对照保留。 |
| 协议 | `MsgStart` 尾部的模式字节语义收窄为 0/1；`NetBattle.ModeName` 只剩「双方自动 / 双方手操」两个返回值，`LocalManualSide` / `PeerManualSide` 都只判 `Mode == ModeBothManual`。 |
| 测试 | `tests/net` 的 `ManualFlow` 改成两档断言：自动时两边都不手操、手操时两边都手操、切回自动后复位；`ModeName` 两个返回值各断言一次。 |

### 验证
- `dotnet build -c Release -t:Rebuild`（release\mod\CricketArena）：0 警告 0 错误。
- `run_tests.sh`：engine（size 4/8/16 `failures=0`）、conditions（九组）、net（协议 27 项 + `SESSION OK`）全绿。

## 4.23.98 联机教程内置 + 房主可选对战模式（开发版）

发布：2026-12-05（开发版；正式稳定版仍是 4.23.95）

| 项 | 内容 |
|---|---|
| 教程内置 | 联机面板标题栏新增「教程：开/关」，弹出 720×640 可滚动窗口，分「局域网」「樱花映射」「对战模式」「手操怎么点」「常见报错对照」「小贴士」六段，不用再翻外部文档 |
| 对战模式 | 房主开局前在面板里选：双方自动 / 房主手操 / 客端手操 / 双方手操；客端面板显示只读「本局模式：…」，跟着房主走 |
| 手操条 | 轮到你出招时战斗画面下方弹出招式按钮（捅人 / 暗器 / 嘴砲 / 絕招 / 備揍），只亮能用的招并标出「建议」；点完立即发给对面 |
| 等待提示 | 对面还没点时显示「第 N 回合：等对方出招…」；对端等待上限自动 8 秒、手操 5 分钟，超时用建议招顶上，不会锁死对局 |
| 协议 | `MsgStart` 尾部追加 1 字节模式（老对端缺这一字节按「双方自动」处理，向下兼容）；`MsgRound` 回合包不变 |
| 统计修正 | 联机手操时战报按玩家点的招记，不再记自动建议那一招；瑞笙连续備揍不再把手操选择随机掉 |
| 手操按钮文案 | 联机中点战斗条的「手操」会提示「由房主在联机面板里选模式」，不再说「联机期间不支持手操」 |

新文件 `Net/NetPickUI.cs`（招式条）；`Net/NetBattle.cs` 加 `Mode` / `LocalManualSide` / `PeerManualSide` / `WaitingPick` / `WaitingPeer` / `LocalPick`；`Net/NetUI.cs` 加模式按钮与教程窗口。

### 验证

- `dotnet build -c Release -t:Rebuild` → 0 警告 0 错误。
- 三套测试全绿：engine（size 4/8/16 `failures=0`）、conditions（九组）、net（协议 27 项 + `SessionTest.ManualFlow` 端到端手操）。
- 开发包 `CricketArena_4.23.98.zip`（1030466 字节，`76D49042…FD8A063`，11 项）。

## 4.23.97 联机按钮挪到标题栏 + 樱花映射异地联机（开发版）

发布：2026-12-05（开发版；正式稳定版仍是 4.23.95）

| 项 | 内容 |
| --- | --- |
| 联机按钮 | 从配置界面底栏挪到标题栏，和 发令枪 / 连战 / 锦标赛 / 赛制 同一排、放在最左边（180 宽，5 个按钮右端对齐）；底栏那个 100×34 的按钮删掉，底栏只剩 规则 / 界面 |
| 面板重做 | 880×720：左列 开房 / 关房 / 状态 / 对面 / 局域网地址 / 对外地址 / 我出战 / 开始对战；右列 局域网房间列表（自适应高度）+ 手输地址 + 「异地联机 · 樱花映射」小节。`Net/NetUI.cs` 整份重写，新增 `_netPublic`（映射地址）、`CleanAddress`、`SplitAddress` |
| 樱花映射 | 面板新增「映射地址」输入框和「复制邀请」按钮（剪贴板：`来打蛐蛐！地址 节点:端口　版本 4.23.97（活侠传·电子斗蛐蛐）`）。隧道把公网 `节点域名:端口` 转到本机 `127.0.0.1:47778`，所以顺序是「先开房 → 再建 TCP 隧道 → 填映射地址 → 复制邀请给对方」 |
| 域名支持 | `NetLink.Connect` 用 `Dns.GetHostAddresses` 只取 IPv4，按 `DateTime` 总预算逐个地址试；`http(s)://` 前缀、空格、全角冒号由 `CleanAddress` 清掉 |
| 超时 | 连接 4 秒 → `NetProto.ConnectTimeoutMs = 15000`；握手 8 秒 → 25 秒，提示补上「或穿透隧道只通了 TCP 没通数据」 |
| 断线兜底 | `NetSession` 新增 `_lastInbound`（建连、accept、`Handle` 首行各刷新），30 秒没收到任何入站包就判定断线并提示「30 秒没收到对方任何数据」（樱花节点静默掉线时 `Link.Alive` 仍为真，旧代码看不出来） |
| 错误文案 | `NetLink.ExplainConnect` 区分 ConnectionRefused（对方没开房/端口错）、HostNotFound+NoData（找不到地址）、TimedOut（隧道没启动）、NetworkUnreachable+HostUnreachable（网络不通），其余带 SocketErrorCode |

`Net/NetLink.cs` 顺带加了 `using System.Collections.Generic; using System.Net;`。

## 4.23.96 局域网联机对战（开发版）

发布：2026-12-05（开发版；正式稳定版仍是 4.23.95）

| 项 | 内容 |
| --- | --- |
| 入口 | 竞技场配置界面底部工具条最右「联机」按钮 |
| 开房 | 房主点「开房」（TCP 默认 47778），每秒往 UDP 47777 广播一次自己的房间 |
| 找房 | 对方面板「局域网房间」列表（4 秒没再听到就消失），点房间即加入；列表为空可手输 `192.168.1.20:47778` |
| 握手 | 交换名字 + `Plugin.Version`；版本不一致直接断开并提示「版本不一致：对方 x，本机 y」，另有 8 秒握手超时 |
| 队伍 | 握手后自动把「左侧人物」的配置行（`ArenaData.BuildToLine`）发给对方 |
| 同步模型 | **房主权威 · 回合粒度**：每回合房主先算双方出招与血量（`MsgRound`：side / round / action / hpOwn / hpPeer / stOwn / stPeer），客端照抄后再演 |
| 客端视角 | 客端左侧＝自己、右侧＝房主（与房主左右互换），血量按房主口径注入（差 ≤2 不重写，避免抖动） |
| 出招强制 | 房主把对方出招写进 `CombatManager._enemyActionResult`，客端同法，所以两边这一回合打的招一定一样 |
| 手操 | 联机期间强制自动出招（`SetManual(true)` 会被拒并提示），否则两边回合对不上、对面干等 6 秒 |
| 局末 | 房主发 `MsgEnd`（含胜负），客端按房主口径结算；连接随即关闭，再打一局要重新开房 |
| 未做 | 陌生人联机（中继服务器 / NAT 打洞） |
| 防火墙 | 第一次开房弹窗选允许；选了取消会显示「端口开不了」，需到防火墙删掉 CricketArena 的阻止规则 |
| AP 隔离 | 路由器开「AP 隔离」或用访客网络时房间列表看不到，这时只能手输 IP |

代码在 `release\mod\CricketArena\Net\`：`NetProto.cs`（帧格式 = 4 字节长度 + 8 字节头「消息号 u16 / 协议版本 u16 / CRC32 u32」+ 负载，上限 64KB）、`NetLink.cs`（TCP 收发线程 + 帧队列）、`NetRooms.cs`（TCP 监听 + UDP 局域网发现）、`NetSession.cs`（会话状态机 Off/Listening/Connecting/Handshaking/Lobby/InBattle/Closed）、`NetBattle.cs`（回合同步与结算）、`NetGlue.cs`（每帧驱动与离场清理）、`NetUI.cs`（面板）、`NetPatches.cs`。旧的 `ArenaNet.cs` / `ArenaNet.Relay.cs` / `ArenaRuntime.Net.cs` / `ArenaUI.Net.cs` 仍在 `CricketArena.csproj:50` 的 `Compile Remove` 里，不参与编译。

本版同时修掉三个会让联机直接不可用的问题：

- 帧格式两处致命错：负载被写到数组末尾之外（任何非空负载都抛 `ArgumentException`，握手第一个包就崩）、CRC 把自己也算了进去（永远校验失败）；顺带修掉「8 字节空负载帧被误判成长度异常」。
- `NetSession.Tick` 在处理「对方 bye / 结算」这类会把连接置空的消息后仍继续用 `Link`：联机一结束就每帧抛 NRE。改用局部引用，连接被换掉时立刻返回。
- 客端自己先打完会置「本场已结算」，房主的结算包紧随其后到达时被去重挡掉 → 客端永远停在战斗里。现在延后结算时把标记退回去。

### 验证

`tests/net` 两套测试全绿：协议层（帧长 / CRC / 版本 / 越界读取不抛异常 / TCP 环回含 60KB 大包 / 断线检测）与会话端到端（本进程只跑一方，另一方用裸 TCP 手写协议扮演 —— 房主链路：开房→接受→握手→收队伍→开战→上报出招→收对招→`Exchange` 强制对方出招→发结算；客端链路：连房→握手→自动报队伍→收开战→`Exchange` 照抄房主血量→收 `MsgEnd` 收场）。

## 4.23.95 正式稳定版（2026-12-05 晋升）

发布：2026-12-05（**已晋升为正式稳定版**，回退目标 = 4.23.95 本身；稳定包与开发包同一份 1012288 字节）

| 项 | 内容 |
|---|---|
| 版本 | v4.23.95（2026-12-05 晋升为正式稳定版）；`Plugin.cs` = 4.23.95；回退目标 = 4.23.95 本身（`release/rollback/CricketArena.dll` 1071104 字节 `55FB29A6…98D02347E`） |
| 赛后奖励 | 已经打完本届最后一场的队伍不再发奖励：被淘汰的一方不发安慰奖（结算窗口写「本场打完就出局了，不再发安慰奖」），本届最后一场的胜方也不发（写「本届赛事到此结束，本场不再发赛后奖励」）。判定用 `TournamentEngine.HasPendingMatch(team)` + `ArenaRuntime.TeamHasNextMatch(e, team)` |
| 各赛制 | 单败输一场就出局 → 只有胜方能拿奖励、安慰奖不再出现；双败赛制的败者组队伍仍有机会，照常发；小组赛 / 循环赛 / 瑞士轮还有下一轮的一律照常发（瑞士轮最后一轮、小组赛出线后落到「未决比赛」扫描） |
| 补人 | `BuildTeams(allowFill)` 候选人用尽时不再退回 `DefaultLeftId()`（= 名单第一个角色，赵活排第一就把主角补进 AI 队伍），改用 `AnyNonPlayerCharacter()`，挑不到就留空并记日志；方法末尾再按 `ArenaData.PlayerKey` 兜底剔除 |
| 界面 | 结算窗口败方行在被跳过时写「：」而不是「（安慰奖）：」；玩法面板说明补一句「已经打完本届最后一场的队伍不再发」 |
| 分享包 | `CricketArena_4.23.95_分享版.zip`（501485 字节，`A853DEB3…EB40550B`，14 项）：包内 DLL 换成 4.23.95，`更新内容.txt` 头部改成本包 v4.23.95 / 上一稳定版 v4.23.93，`MOD介绍.txt` 与 `README.txt` 里的版本号同步 |

## 4.23.94 修了一批会悄悄吃掉数据的 bug

发布：2026-12-05（开发版）

| 项 | 内容 |
|---|---|
| 存档位错位 | 保存时对空槽写空行，读档时空行被跳过且**不推进槽号** —— 只要中间有空槽，后面的存档位整体前移，再保存就永久错位。现在空行算占位，按槽号对齐 |
| 自定义配置丢「屏蔽天赋」 | 存档行里少了 `DisabledTalents` / `DisplayName` 两列，读回来自带天赋复活并挤掉手选天赋。现在存 18 列，旧档照常读 |
| 坏行静默丢弃 | 预设 / 存档位 / 自定义配置 / 对局记录里有解析不了的行时，旧代码直接跳过且不置保护标志，下一次保存就把文件写空。现在统计 dropped 条数、备份原文件并跳过该次写盘 |
| 保存假成功 | 预设、存档位、自定义配置、对局、冠军墙的写盘是 `void` 且吞异常，界面一律提示「已保存」。现在返回 `bool`，失败回滚内存并给出提示 |
| 进场重入 | 换场景生效前的几帧里再按 P / 点标题按钮，`_savedSceneKey` 会被覆写成 CricketArena，离场回不到原场景。`EnterArena` 加了重入保护 |
| 异常离场不还原场景 | 异常离场分支补上 `SetSceneKey(_savedSceneKey)` 与 `SetNextScene`，不再把场景键永久停在竞技场 |
| 输入框抢键 | 队名 / 搜索框 / 方案名里打拼音含 r 会重建阵容、按回车直接开赛，按 Esc 会关窗。现在文本框有焦点时热键让路（`TextInputFocused()` / `GUI.GetNameOfFocusedControl()`） |
| 列表串数据 | 词条 / 秘籍 / 装备 / 助战 / 词条列表缓存只按角色 ID 做键，左右都是同一角色时右侧显示左侧数据。现在键里带 build 身份哈希 |
| 战斗中改「对对方」词条 | 改份数会挂到自己身上、取消时摘不掉对方身上的；「一次性」词条还会被误判成已触发，下一场直接跳过 |
| 幻影烟雾不还原 | 改共享 `CombatVFXItem` 的 Prefab / Position 后离开竞技场再也恢复不了。新增 `RestoreAll()` 并在离场清理时调用 |
| 写档拦截半挂 | `SetSaveGuard` 中途失败会半挂半摘并永久卡住。现在逐条 try/catch，全部成功才置标志，否则下次进出竞技场重试 |
| 赛程 | 小组赛出线者按组连续排列，首轮永远同组 1 v 2（改成种子交叉）；16 人小组赛冠军墙记成「八强冠军」；循环赛轮次恒显示「第 1 轮」 |
| 赛后奖励 | 「只加 1 级」的武学安慰奖写死成绝对 1 级 → 队员只要会这本书就判满；队长满额后整队不再出该类奖励卡；取消奖池最后一项会翻成「全部勾上」；奖池只够 N 张时提示张数 |
| 界面 | 预设窗开着时背景可点、配置窗可拖；重开界面不复位预设窗 / 规则面板 / 六维图；天赋等级可显示超过上限 |
| 数值文案 | 两场之间回血 0 < x < 100 一律写「回一半」，实际按比例算。现在 0 / 50 / 100 / 其它四档 |

## 4.23.93 奖池设置只在赛后奖励开着的时候出现

| 项 | 内容 |
| --- | --- |
| 版本 | v4.23.93 开发版（2026-12-05 已晋升为正式稳定版，回退目标就是 4.23.93 本身）；`Plugin.cs` = 4.23.93 |
| 显示条件 | `ArenaUI.Play.cs` 的 `DrawPlayPanel` 新增 `bool rwOn = ArenaRuntime.RewardCards;`，奖池（三类开关 / 奖励名单 / 本届内不重复）与奖励档位（胜方张数 / 安慰奖）只在 `rwOn` 为真时绘制 |
| 关掉时 | 只画一行提示「赛后奖励现在是关的，奖池设置先收起来；把上面第一项「赛后奖励」打开就会出现。」，窗口高度按 `poolH = 44f`、`ruleH = 160f` 收窄，不留空白 |
| 不受影响 | 回合上限、两场之间回血一直显示（跟发奖无关）；`BuildRewards` 开头本来就有 `if (!RewardCards) return;`，关掉时发奖逻辑不执行 |
| 设置保留 | 关掉再打开，之前的勾选 / 书单 / 档位都还在（存在 ui.cfg，与显示与否无关） |
| 晋升 | 2026-12-05 由开发版晋升为正式稳定版：`release/rollback/CricketArena.dll` 与稳定包内的 rollback 都换成 4.23.93（1065472 字节 `CDE2F94F…6768C76`），`rollback.ps1` 第 2 行改为 `=== 回退到 v4.23.93 稳定版 ===`；旧稳定版 4.23.81 备份到 `release\_stable_backup_4.23.81\` |
| 稳定包 | `CricketArena_4.23.93_stable.zip`（1004284 字节，SHA256 `F4E04D4C…F6DFC5A3`，11 项，与开发包同哈希） |
| README.txt | 162423 字节，SHA256 `860CFAAE…748B75DF`；首行「电子斗蛐蛐（活侠传 Mod）v4.23.93 正式稳定版（2026-12-05 晋升，回退目标同）」 |
## 4.23.92 词条和助战的奖池也能一样一样挑了

| 项 | 内容 |
| --- | --- |
| 版本 | v4.23.92 开发版（回退目标仍是 4.23.81）；`Plugin.cs` = 4.23.92 |
| 三类名单 | 玩法窗口奖池区改成「武学 / 词条 / 助战」三个页签（`ArenaUI.Play.cs` 的 `_poolPickKind` = 0 / 2 / 3），三类各有一份逐项名单 |
| 候选过滤 | 新增 `RewardSpecialFilter` / `RewardSupportFilter`，与 `RewardBookFilter` 对称；`RewardSpecialCandidates()` / `RewardSupportCandidates()` 按名单过滤 `ArenaData.Specials` / `ArenaData.Supports`，`MakeSpecialReward` / `MakeSupportReward` 改从这两个函数取 |
| 名单操作 | `RewardPoolEntries(int, List<string>, List<string>)` 摊平三类条目、`RewardPoolAllowed(int, string)`、`ToggleRewardPoolEntry(int, string)`（第一次勾选先把全部摊开再摘一项，勾满即清空回「全部」）、`ResetRewardPoolKind(int)`（「全部勾上」） |
| 空名单语义 | 名单为空 = 这一类全部都会抽到，不会出现「一类都抽不到」的死角 |
| 界面 | 三个页签共用一块 132 高滚动列表（每格 244x24、每行 28）；切页签滚动位置归零；空列表显示「这一类现在没有可选的条目。」 |
| ui.cfg | 新增 2 个键：`rewardspecials` / `rewardsupports`（逗号分隔 `Key`） |
| 兼容 | 武学书单的键与行为同 4.23.90，老配置照旧 |
## 4.23.91 玩法窗口能设回合上限、奖励档位和两场之间回多少血了

| 项 | 内容 |
| --- | --- |
| 版本 | v4.23.91 开发版（回退目标仍是 4.23.81）；`Plugin.cs` = 4.23.91 |
| 回合上限 | `RoundLimitList = { 0, 20, 30, 50, 100 }`，玩法窗口新增一排按钮；判定仍是 `CheckRoundLimit()`（调用点 `ArenaRuntime.cs:230`），与「玩法与规则」窗口共用同一个 `RoundLimit` |
| 奖励档位 | 新增 `RewardWinCount`（1~2）/ `RewardConsolation` / `RewardConsolationFull` + `SetRewardWinCount` / `SetRewardConsolation` / `SetRewardConsolationFull` |
| 胜方发多张 | `BuildRewards` 的胜方块改成 `while` 循环，最多 `RewardWinCount` 张，每张从 `remaining` 里挑；抽到「全队都满」的那张 `changed <= 0` 直接换下一张 |
| 安慰奖 | `MakeBookRewardForTeam(ArenaTeam, bool full)` / `BookRewardOf(BookInfo, bool full)` 重载：`full=false` 时 `Value = 1` 只升 1 级；关掉安慰奖时结算窗口写「本场没有安慰奖（玩法窗口里可以打开）」 |
| 两场之间回血 | `ArenaRuntime.Rules.cs` 新增 `ChainHeal`（0/50/100）、`ChainHealLabel()`、`SetChainHeal(int)`、`ChainHealHp(int hp, int max)`；`ArenaRuntime.cs` 三处 `CarryHealth` 赋值（右侧打穿左侧 / 左侧 1vN / 主分支 winner）改用 `ChainHealHp` |
| ui.cfg | 新增 4 个键：`rewardwincount` / `rewardconsolation` / `rewardconsolationfull` / `chainheal` |
| 默认值 | 全部与 4.23.90 一致：1 张 / 安慰奖开 / 满级 / 不回血 |

## 4.23.90 赛后奖励的奖池可以在玩法窗口里事先设置了

| 项目 | 内容 |
| --- | --- |
| 新增 | 玩法窗口「赛后奖励」下新增奖池设置：武学 / 词条 / 助战三类开关（`RewardPoolBooks` / `RewardPoolSpecials` / `RewardPoolSupports`），`BuildRewards` 只把勾上的类型放进候选池 |
| 新增 | 武学书单：`RewardBookFilter`（`HashSet`，空集合 = 全部武学），`RewardBookCandidates()` 按它过滤 `ArenaData.Books`；`ToggleRewardBook()` 首次点击先把全部 Id 摊开再摘掉一本，勾满自动回到「全部」，`ResetRewardBooks()` 一键还原 |
| 新增 | 「本届内不重复」：`RewardNoRepeat` + `HashSet<string> RewardGiven`（键 `kind:key`），`PickFromPool()` 先挑没发过的、全发过一轮自动清空；`ResetRewardPoolGiven()` 在 `StartConfiguredTournament()` 与 `CancelTournament()` 里调用 |
| 调整 | 空奖池文案分两种：有类型但都满了 →「奖池里的内容全队都满了」；一类都没开 →「奖池里没有开启任何奖励类型（玩法窗口里可以把武学 / 词条 / 助战放回去）」 |
| 说明 | 设置与 `rewardcards` / `finalbo3` 一起存进 `ui.cfg`（新增 `rewardpoolbooks` / `rewardpoolspecials` / `rewardpoolsupports` / `rewardbooks` / `rewardnorepeat` 五个键），改完从下一次发奖起生效 |
| 交付包 | `CricketArena_4.23.90.zip`（994610 字节，SHA256 `DCCC0553…2DBE0AB4`，11 项） |
| DLL | 1059328 字节，`AA3443AE…484F220E`（dist / release / 游戏 三处一致） |
| README.txt | 159150 字节，`A5613D15…8568382C`（首行 v4.23.90 开发版） |
| 回退目标 | 仍是 4.23.81（1050624 字节，`B495F774…D6DF9DFA`） |
## 4.23.89 小队赛后奖励不再只发一个人，武学奖励直接练到满级

| 项目 | 内容 |
| --- | --- |
| 修复 | 锦标赛小队模式赛后奖励有时只发给一个人：每输一场就把当场队员从出场队列 `ChainLeft` / `ChainRight` 出队（`ArenaRuntime.cs:4544-4545`），`PersistSquadOrder()` 又拿这条被消耗过的队列回写 `e.Teams[...].Members` —— 整队被截成 1~2 人，下一场退化成单人 |
| 修复 | `PersistSquadOrder()` 改用 `BeginChain()` 拍下的 `_chainLeftSnapshot` / `_chainRightSnapshot`（新增 `LineupOf(live, snapshot)`：有快照用快照、逐项 `Clone`、跳过 null），队伍人数不再缩水 |
| 调整 | 武学奖励不再「当前 +1 级」：新增 `BookRewardOf(BookInfo)`，`Value` 直接给到 `MaxLevel`，标题「武学：「书名」练到满级」，说明「整队每人都把这本书直接练到满级」 |
| 调整 | 新增 `MakeBookRewardForTeam(ArenaTeam)`：16 次尝试挑一本「至少还有人没练满」的书；`BuildRewards` 的胜方候选与败方安慰奖都改用它（以前只看队首，抽到已满级的书白占一个候选位） |
| 说明 | 安慰奖也是武学，同样按满级发；若要恢复「只加一级」需要另加参数 |
| 交付包 | `CricketArena_4.23.89.zip`（992587 字节，SHA256 `48DACEF0…6D656946`，11 项） |
| DLL | 1054720 字节，`1ED560C5…A4CD4F29`（dist / release / 游戏 三处一致） |
| README.txt | 158087 字节，`2EB09C76…00F87451`（首行 v4.23.89 开发版） |
| 回退目标 | 仍是 4.23.81（1050624 字节，`B495F774…D6DF9DFA`） |
## 4.23.88 条件说明改成人话，抽签能整张表重新洗牌

| 项目 | 内容 |
| --- | --- |
| 重写 | 条件设置窗口的说明换成「一句总纲 + 一问一答」：先定什么时候挂上（生效条件），再定什么时候摘掉（失效条件），其余都是可选项 |
| 写法 | ③ 条单独讲怎么填：`hp` 血量 / `mp` 气力 / `round` 回合数 / `hurt` 本回合受伤；同时满足用 `&`（例 `hp<50&round>=3`），满足其一用 `\|`（例 `hurt\|hp<20`），例子贴在句子后面 |
| 新增 | 抽签窗口加「全部随机」：`ShuffleLotteryOrder()` 用 Fisher-Yates 把 `TournamentSetup` / `TeamNames` / `Builds` / `Teams` 四张表一起洗牌，首轮对阵跟着变 |
| 调整 | 小队模式点「全部随机」时顺带 `ShuffleSquadOrder()`，队内出场顺序也重排 |
| 保留 | 「抽一个」仍是老玩法：转盘定 1 号种子，其余按转盘顺序排；两种可以反复重抽 |
| 交付包 | `CricketArena_4.23.88.zip`（992015 字节，SHA256 `59363212…EEE7FE8A`，11 项） |
| DLL | 1054720 字节，`B8F45585…ED6DE196`（dist / release / 游戏 三处一致） |
| README.txt | 156815 字节，`A2735641…6DE5DEBC`（首行 v4.23.88 开发版） |
| 回退目标 | 仍是 4.23.81（1050624 字节，`B495F774…D6DF9DFA`） |
## 4.23.87 结算窗口的「赛后奖励」现在真的看得见了

| 项目 | 内容 |
| --- | --- |
| 修复 | 奖励块原来用深色底（new Color(0.09f, 0.09f, 0.11f, 0.78f)）+ 墨色字（`UiTheme.Label` / `Small` 的 `Ink` / `InkSoft`），深底深字在游戏里几乎看不见 —— 结算窗口只剩一条黑带 |
| 调整 | `DrawRewardSummary` 改成纸色底 `UiTheme.PaperLight` + 4px 金色左条 + 上下 `PaperDeep` 分界线，和窗口其它区域一致 |
| 调整 | 两行奖励改用 `UiTheme.SmallWrap`（自动换行），行高按剩余空间算（`Mathf.Clamp(avail * 0.5f - 2f, 16f, 26f)`），窗口矮时不会被挤出框外 |
| 数据 | 发放与显示内容没变：`RewardMatchLabel`（谁 vs 谁 · 轮次）/ `RewardWinLine` + `RewardWinGot` / `RewardLoseLine` + `RewardLoseGot` |
| 交付包 | `CricketArena_4.23.87.zip`（991067 字节，SHA256 `F4618252…7E9E72E6`，11 项） |
| DLL | 1053184 字节，`6B953684…C887D37A`（dist / release / 游戏 三处一致） |
| README.txt | 155626 字节，`AC65F5D7…F7A61BA6`（首行 v4.23.87 开发版） |
| 回退目标 | 仍是 4.23.81（1050624 字节，`B495F774…D6DF9DFA`） |

## 4.23.86 赛后奖励对所有赛制都生效了

| 项目 | 内容 |
| --- | --- |
| 调整 | 发奖收成一处：每场结果写回对阵表之后立刻发，单败 / 双败 / 瑞士轮 / 循环赛 / 小组赛、单挑与小队、决赛那一场全走同一条路 |
| 修复 | 小队赛中途换人时奖励发到「名单里的人」而不是刚才上场的人 —— 发奖前先 `PersistSquadOrder()` 把本场阵容写回队伍（`FinishSquadMatch` 与 `TrySquadBo3` 两处） |
| 新增 | 结算窗口新增「赛后奖励」块：`DrawRewardSummary(Rect)` 在 `ArenaUI.Play.cs`，标题写「谁 vs 谁 · 轮次」，两行写胜方奖励与败方安慰奖 |
| 布局 | 锦标赛结算 640 → 720（对阵表 `win.height - 276f`，奖励块 `win.yMax - 178f`）；带奖励的普通结算 360 → 470（系列赛 `y+286`、冠军 `y+262`、其余 `y+210`） |
| 数据 | `ArenaRuntime.Play.cs` 新增 `RewardMatchLabel` / `RewardWinLine` / `RewardWinGot` / `RewardLoseName` / `RewardLoseLine` / `RewardLoseGot` / `HasRewardInfo` / `ClearRewardInfo()`；`BuildRewards(int,int,string matchLabel)` 三参重载 |
| 文案 | 人数写「3/4 人：甲、乙、丙」，超 4 个折「等 N 人」；全队满写「本场没有可加的奖励」并记 `0/N` |
| 清理 | `StartConfiguredTournament` / `CancelTournament` 各调一次 `ClearRewardInfo()`，新一届不挂上一届的奖励 |
| 交付包 | `CricketArena_4.23.86.zip`（990652 字节，SHA256 `6BD3FAEE…DCE754`，11 项） |
| DLL | 1053184 字节，`4F9EFA78…D2F987B`（dist / release / 游戏 三处一致） |
| README.txt | 154694 字节，`6AB54EDC…B83C41BE`（首行 v4.23.86 开发版） |
| 回退目标 | 仍是 4.23.81（1050624 字节，`B495F774…D6DF9DFA`）；`rollback.ps1` 1330 字节 `83BCB7D8…C07A25AE` |

## 4.23.85 条件说明改写成人话，联机入口先收起来

| 项目 | 内容 |
| --- | --- |
| 调整 | 条件窗口那句「多条同时成立用 & 或 ，，任一条成立用 | 或「或」」拆成两条：同时满足用 `&` 连（也可写中文「且」），满足其一用 `|` 连（也可写中文「或」），各配一个能照抄的例子 |
| 补充 | 加一句混写规则：先按 `&` 分组、组与组之间用 `|`，并给 `hp<50&round>=3`、`mp<20\|hp<20`、`hp<50&round>=3\|hurt` 三个例子 |
| 移除 | 配置界面的「联机」按钮与联机窗口（直连 / 中继两个页签）暂时收起，也不再编进 DLL；csproj 加一条 `Compile Remove`（`ArenaNet.cs` / `ArenaNet.Relay.cs` / `ArenaRuntime.Net.cs` / `ArenaUI.Net.cs`） |
| 保留 | 联机源码与 `tests/net`（25 项）都留在仓库里，恢复时去掉那条 `Compile Remove` 并把按钮接回去即可 |
| 不变 | 条件解析逻辑没动：`&` 与 `|` 的优先级、中文「且」「或」、`hp` / `mp` / `round` / `hurt` / `safe` 写法全部照旧 |
| 交付包 | `CricketArena_4.23.85.zip`（989337 字节，SHA256 `798493BB…DE495C2D`，11 项） |
| DLL | 1050624 字节，`1E6EFADD…019F072F`（dist / release / 游戏 三处一致；DLL 内已无网络类型） |
| README.txt | 152912 字节，`241C218C…2B9BE6D8`（首行 v4.23.85 开发版） |
| 回退目标 | 仍是 4.23.81（1050624 字节，`B495F774…D6DF9DFA`） |
## 4.23.84 陌生人也能联机了：中继房间 + 邀请码

| 项目 | 内容 |
| --- | --- |
| 新增 | 「联机」窗口分成两个页签：「直连（熟人）」与「中继房间（陌生人）」 |
| 中继 | 任意一台大家都能访问的机器上点「在我这开中继」即可当服务器（`NetRelay`，只做 TCP 字节转发）；开房方「在中继上开房」，另一方「连中继看房间」→ 选中 → 「进选中的房间」，撮合后照常握手、心跳、出招 |
| 规则 | 中继不参与战斗、不存任何东西；房间列表每 2 秒刷新，版本不一致在握手阶段就被挡下 |
| 邀请码 | 「生成邀请码」把 `地址:端口` 编码成 `CA1…` 短码（字母表去掉 I / O / 0 / 1），对方粘贴点「用邀请码连」即可；乱写的码会被识别并提示重新生成 |
| 测试 | `tests/net` 扩到 25 项：邀请码往返 / 带域名 / 乱码，中继起服、开房拿号、列表可见、撮合后 Ready、互认名字、转发出招、停服 |
| 修复 | 联机会话收到 bye 后 `_link` 已被清空，下一轮收包会空引用；改为先取本地引用，连接被换掉就退出循环 |
| 说明 | 仍是传输层，远端出招还没接进战斗；陌生人路线需要一台公网可达的中继机（或 ZeroTier / Radmin 组网） |
| 交付包 | `CricketArena_4.23.84.zip`（1000171 字节，SHA256 `511FED0B…9E0B3DD1`，11 项） |
| DLL | 1075712 字节，`073133D0…2F360548`（dist / release / 游戏 三处一致） |
| README.txt | 151298 字节，`D61A318F…7C80FEB9`（首行 v4.23.84 开发版） |
| 回退目标 | 仍是 4.23.81（1050624 字节，`B495F774…D6DF9DFA`） |
## 4.23.83 条件窗口的试跑撤掉了，联机直连的第一版也进来了

| 项目 | 内容 |
| --- | --- |
| 问题 | 条件设置窗口下半截被「试跑」一栏（血量 / 气力 / 回合 / 受伤 + 试跑 + 读当前战斗 + 结果框）占满，「保存 / 取消」和条件本身都被挤得看不见；而且容易让人误以为试跑通过才会生效 |
| 修法 | 整块试跑删掉（连 `ReadBattleForTest` 与 6 个 `_condTest*` 字段），换成一块可滚动的规则说明：生效条件 / 持续生效 / 失效条件 / 获得后 X 回合 / 每隔 X 回合 / 生效对象，写法一次讲清楚 |
| 新增 | 配置界面右上角「联机」按钮 → 远程联机（熟人直连）窗口：建房间 / 填地址加入 / 复制我的地址 / 断开，显示对方玩家名、MOD 版本、实时延迟；「出招测试」四个按钮可互发一次出招验证通道 |
| 传输层 | `ArenaNet.cs`（`NetCodec` / `NetLink` / `NetListener` / `NetSession`，状态 Off/Waiting/Connecting/Handshake/Ready/Closed）+ `ArenaRuntime.Net.cs`（每帧 `TickNet`、`NetStartHost` / `NetStartJoin` / `NetLocalAddress`）+ `ArenaUI.Net.cs`（`DrawNetPanel`） |
| 测试 | 新增 `tests/net`：编解码往返、建房握手、心跳延迟、双向出招、断线检测、连不上超时，13 项全过（顺带修掉 `NetSession.Tick` 收到 bye 后解引用空 `_link` 的空引用） |
| 说明 | 这一版只做连接与消息通道，还没把对方出招接进战斗；真正同时对战要接管随机数与回合同步，放下一版 |
| 说明 | 家宽直连通常要在路由器把端口转发到开房那台机器，或双方用 ZeroTier / Radmin 组网；两人 MOD 版本必须一致，不一致在握手阶段就断开 |
| 交付包 | `CricketArena_4.23.83.zip`（993541 字节，SHA256 `F2E55ED2…F9553094`，11 项） |
| DLL | 1063424 字节，`0CCFDDAA…EBAC488`（dist / release / 游戏 三处一致） |
| README.txt | 148727 字节，`61CD0A90…4A0600`（首行 v4.23.83 开发版） |
| 回退目标 | 仍是 4.23.81（1050624 字节，`B495F774…D6DF9DFA`） |

## 4.23.82 条件可以按气力设置了

| 项目 | 内容 |
| --- | --- |
| 新增 | 生效条件预设多了「气力<50% / 气力<30% / 气力<20%」，写出 `mp<50` / `mp<30` / `mp<20` |
| 新增 | 失效条件预设多了「气力<30% / 气力<10%」（`mp<30` / `mp<10`），气力见底时效果自动移除 |
| 修法 | 预设按钮改成按文字长度量宽（`CondChipW`）、按窗口宽度自动换行（`DrawCondChips`），当前值对应的按钮高亮 |
| 修法 | 条件编辑器窗口基准高度 640 → 700（`condK = Mathf.Clamp(h / 700f, 0.72f, 1f)`），各行 y 按上一行实际行数往后推，结果框上限 74 → 90 |
| 说明 | 引擎其实早就认 `mp`（`ConditionClause` 的 mp 分支、`ConditionMet` 的 `v >= 200` 编码），试跑一栏也能算气力，缺的只是按钮 |
| 说明 | `mp` 是气力百分比（当前气力 ÷ 最大气力）；可与血量 / 回合并用：`mp<30&hp<50`、`mp<20\|round>=5` |
| 交付包 | `CricketArena_4.23.82.zip`（986895 字节，SHA256 `214D2E82…F8E2CEB8`，11 项，包内 rollback 仍是 4.23.81 稳定版） |
| DLL | 1051648 字节，SHA256 `918B8979…B87A4F78` |
| README.txt | 146769 字节，SHA256 `2834899C…9FED8CCE` |
| 回退目标 | 4.23.81（1050624 字节 `B495F774…DF9DFA`，本轮未动） |
## 4.23.81 条件设置窗口重新排版，顺手修掉几个藏起来的 bug

| 项目 | 内容 |
| --- | --- |
| 问题 | 底部「套用到全队」写死坐标（`win.xMax - 660f`），760 宽窗口里正好压在「保存」上，只露出一条金边点不到 |
| 问题 | 说明文字用 13px 不换行样式，长句顶出窗口被裁（截图里「…（如 hp<50&roun」就是它），两行只隔 20px |
| 问题 | 结果框只剩十几像素高；助战下「失效」标题写死「词条」；助战条件首次保存会写进词条侧；「套用到全队」清掉「挂给对方」标记；换效果后试跑结果不清空 |
| 修法 | 底部按钮按窗口宽度算位置（保存贴左、取消贴右、两个快捷均分中间）；说明改 `UiTheme.SmallWrap` 自动换行并给足两行高度；窗口 600 → 640 并重排行距（结果框 70 像素）；标题与词典按词条 / 助战分侧；`WriteCondTo` 的对挂标记与「保存」统一；打开编辑器清空试跑结果 |
| 说明 | 只改界面与条件写入，不改存档格式，老配置照旧读 |
| 交付包 | `CricketArena_4.23.81.zip`（986012 字节，SHA256 `D5F3DEAC…32F2A3F5`，11 项，包内 rollback 已随晋升换成 4.23.81） |
| 稳定包 | `CricketArena_4.23.81_stable.zip`（986012 字节，同 SHA256，11 项；两个 DLL 都是 4.23.81） |
| 晋升 | 2026-12-04 由开发版设为正式稳定版，回退目标就是 4.23.81 本身 |
| DLL | 1050624 字节，SHA256 `B495F774…DF9DFA` |
| README.txt | 145382 字节，SHA256 `614CE543…6A99D50E` |
| 回退目标 | 4.23.81（本版本，1050624 字节；旧稳定版 4.23.69 已备份到 `_stable_backup_4.23.69\`） |
## 4.23.80 条件能一次套用到全队，配置还能自己体检了

| 项目 | 内容 |
| --- | --- |
| 问题 | 一队人（小队 3~4 人）要用同一条条件得逐个角色手打；写错的条件、挂在已删效果上的条件只能靠打一场才发现 |
| 新增 | 条件编辑器右下角「套用到全队」：当前填的生效条件 / 失效条件 / 挂给对方一次写进本队所有带该效果的人，没有的自动跳过 |
| 新增 | 「复制到助战 / 复制到词条」：同名效果在词条与助战之间一键复制条件 |
| 新增 | 规则面板多「配置体检」按钮；打开配置界面也会自动体检一次，有问题状态行提示，点按钮看详情 |
| 体检 | 三类：看不懂的条件写法、看不懂的失效条件、条件挂在身上已经没有的效果上（只在列表占位、打起来不生效） |
| 修法 | `ArenaUI.cs` 新增 `NormCondTrigger` / `HasEffect` / `WriteCondTo` / `LineOf` / `ApplyCondToTeam` / `CopyCondToOtherKind` 与体检窗口 `DrawConditionCheck`；`ArenaRuntime.cs` 新增 `AuditConditions` / `AuditCondSide` / `UnknownClauses` |
| 说明 | 体检只提示不改配置，可「重新检查」；一条问题都没有时明确写「没发现问题」 |
| 说明 | 兼容：不改存档格式、不写入战斗状态，老配置照旧读 |
| 交付包 | `CricketArena_4.23.80.zip`（974515 字节，SHA256 `6858F0A9…04639B`，11 项，包内 rollback 仍是 4.23.69） |
| DLL | 1050112 字节，SHA256 `6C4B2B54…7B0AAC1` |
| README.txt | 143597 字节，SHA256 `57032F80…0041A709` |
| 回退目标 | 4.23.69（未改动，1024000 字节） |
## 4.23.79 条件试跑能组合、能读当前战斗了

| 项目 | 内容 |
| --- | --- |
| 问题 | 试跑只能填血量 / 回合 / 受伤，气力条件一律按「不满足」显示；`hp<50 & round>=3` 这种组合条件只会整串看不懂 |
| 新增 | 组合判定：同时成立用 `&` 或 `,`（也认「并且」「同时」「且」「、」），任一条成立用 `|` 或「或」；结果逐条标 ✔ / ✘ 并写依据，多组时写明第几组成立 |
| 新增 | 「气力」输入框 + 数字写法的气力条件（`215` = 气力 ≤ 15%）现在真的按气力算 |
| 新增 | 「读当前战斗」按钮：战斗中一点，把当前血量 / 气力 / 回合数 / 本回合是否受伤填进输入框，并立刻把生效条件与失效条件各算一遍 |
| 修法 | `ArenaRuntime.cs` 的 `ConditionMet` 拆出 `SplitCond`（或 / 且两层）；`TryEvalCondition` 改名 `TryEvalClause` 并加 `mp` 分支；新增 `TryEvalExpr`、`PreviewExpire`、`MpPct`、`RoundNowForUi`、`LeftHurtThisRound`；`ArenaUI.cs` 试跑行重排（血量 / 气力 / 回合 / 受伤 / 试跑 / 读当前战斗），结果改成可滚动框 |
| 说明 | 试跑只做算术，不触发词条、不改战斗状态；新增输入框与按钮都不写入配置 |
| 说明 | 失效条件试跑区分「获得后 N 回合」（到点失效，连战每场重算）与普通条件（成立就移除） |
| 交付包 | `CricketArena_4.23.79.zip`（971706 字节，SHA256 `ACD7B14E…16D9E32C`，11 项，包内 rollback 仍是 4.23.69） |
| DLL | 1043456 字节，SHA256 `163A5386…066FBF7` |
| README.txt | 142188 字节，SHA256 `6A082B81…0CC67FAB` |
| 回退目标 | 4.23.69（未改动，1024000 字节） |
## 4.23.78 转盘编队视图 / 回合节奏条 / 条件试跑

| 项目 | 内容 |
| --- | --- |
| 新增 | 转盘名单页签多一个「编队」页：单挑按位次、小队按队伍列出整个赛程，空位也显示，行尾按钮一次把抽签目标挪过去 |
| 新增 | 战斗界面多一条「节奏」条：显示「动画中 / 可以出招 / 等节奏闸门 / 暂停 / 停表」与距上一招的秒数，进度条按 `MinActionGap` 填充，右侧按钮循环切换出招间隔 1.2 / 1.6 / 2.0 / 2.5 / 3.0 秒 |
| 新增 | 词条 / 助战条件编辑器多一行「试跑」：填血量 %、回合数、是否受伤，直接算出「生效条件 / 失效条件」此刻会不会成立、依据是什么 |
| 修法 | `ArenaRuntime.cs` 新增 `PreviewCondition` / `TryEvalCondition` / `PacingStage` / `SinceLastAction` / `CycleActionGap`；`ArenaUI.cs` 画节奏条与试跑行；`ArenaUI.Wheel.cs` 新增 `_wheelLineup`、`WheelLineupCount()`、`DrawWheelLineup()` |
| 说明 | 三项都是只读 / 纯界面功能，不改存档、赛程与战斗数值；出招间隔只在本次运行有效 |
| 交付包 | `CricketArena_4.23.78.zip`（969576 字节，SHA256 `53D0915B…F457654`，11 项，包内 rollback 仍是 4.23.69） |
| DLL | 1039872 字节，SHA256 `CB6C5C2D…05D72FFE` |
| README.txt | 140906 字节，SHA256 `0A2DFE3B…7E11F682A3` |
| 回退目标 | 4.23.69（未改动，1024000 字节） |
## 4.23.77 转盘方案没保存就退出会还原了

| 项目 | 内容 |
| --- | --- |
| 问题 | 方案里点「加入 / 移出」是立刻写进 `wheel_schemes.txt` 的；没点「保存方案」就关窗退出，重新进来改动还在，候选人数回不来 |
| 修法 | `ArenaUI.Wheel.cs` 的 `ToggleWheelEntry` 不再落盘，只置 `_wheelSchemeDirty`；`CloseTournamentWheel` 与 `OpenTournamentWheel` 见到 dirty 就调新增的 `ReloadWheelSchemes()` 从文件重读，等于放弃这次改动 |
| 新增 | 方案名右边「还原」按钮（`ReloadWheelSchemes()` + `RefreshWheelPool()`）；dirty 时标题写「转盘抽人（方案有改动未保存）」，「保存方案」按钮高亮，状态行提示「点保存方案写入，直接关窗会还原」 |
| 说明 | 改名 / 新建方案 / 删除方案仍立即生效；`wheel_schemes.txt` 格式没变，老方案文件照旧读取 |
| 交付包 | `CricketArena_4.23.77.zip`（966609 字节，SHA256 `78CA66AF…815F3FDFC`，11 项，包内 rollback 仍是 4.23.69 稳定版） |
| DLL | 1034240 字节，SHA256 `04F42224…EF2723C2`（含 "4.23.77"） |
| README.txt | 139346 字节，SHA256 `0925EE49…5D8C3512`（三处一致） |
| 回退目标 | 仍是 4.23.69（`release/rollback/CricketArena.dll` = 1024000 字节，`D1051602…F336785163`，未改动） |

## 4.23.76 赛后奖励在所有赛制下都真的加上了

| 项目 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.76.zip`（965894 字节，SHA256 `94793609…7A8F9E9`，11 项，包内 rollback 仍是 4.23.69 稳定版） |
| DLL | 1033216 字节，SHA256 `2C9AFC54…B05F1CB5`（含 "4.23.76"） |
| README.txt | 138334 字节，SHA256 `95480CB1…88ACA04D`（三处一致） |
| 回退目标 | 仍是 4.23.69（`release/rollback/CricketArena.dll` = 1024000 字节，`D1051602…F336785163`，未改动） |
| 现象一 | 最后一场（决赛）的赛后奖励永远发不出去：`ReportTournamentResult` 里「赛事结束 → 写冠军墙 → return」排在发奖前面 |
| 现象二 | 每场结束的 8 秒里点「继续锦标赛」，会用上一场开打时的左右配置回写下一场，刚发的赛后奖励被 `ta.Members[0] = LeftBuild.Clone()` 抹掉（小队赛更明显） |
| 改法一 | `BuildRewards(winnerTeam, loserTeam);` 提到 `if (e.Finished)` 之前 —— 决赛也走同一条发奖路径 |
| 改法二 | 新增 `public static int TMatchBuildId`：`BeginTournamentMatch` 记下本场 `match.Id`、结算置 -1；`SyncMatchBuilds` 开头 `if (m.Id != TMatchBuildId) { 记「跳过旧配置回写」; return; }` |
| 改法三 | 新增 `BuildBrief(build)`：开打与小队预览日志打双方队长的词条 / 助战数（`[tour] match … ｜L=名字 词条3/助战1`） |
| 日志 | 发奖写 `[tour] reward auto … applied=M/N got=名字 lead=名字 词条4/助战1`；跳过旧配置写 `[tour] 跳过旧配置回写：本场 #N，左右配置还属于 #M` |
| 范围 | 单败 / 双败 / 瑞士轮 / 循环赛 / 小组赛，单挑与小队模式都走同一条发奖路径 |
| 兼容 | 只改赛事发奖时机、回写守卫与日志，选人界面、存档格式、手动模式不变 |
## 4.23.75 玩法开关对小队模式和所有赛制都生效了

| 项目 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.75.zip`（965190 字节，SHA256 `62F6A2D0…EBA4BFAB`，11 项，包内 rollback 仍是 4.23.69 稳定版） |
| DLL | 1032192 字节，SHA256 `89ABFA75…D7A20853`（含 "4.23.75"） |
| README.txt | 137255 字节，SHA256 `B034C87D…9A92300B`（三处一致） |
| 回退目标 | 仍是 4.23.69（`release/rollback/CricketArena.dll` = 1024000 字节，`D1051602…F336785163`，未改动） |
| 现象一 | 玩法面板的「决赛三局两胜」在小队模式下完全无效：小队赛打完直接上报对阵表，永远只打 1 局 |
| 现象二 | 瑞士轮 / 循环赛打开「决赛三局两胜」也没反应（`TournamentBoTarget()` 对这两种赛制固定返回 1） |
| 现象三 | 小队赛的「赛后奖励」看起来没生效：队伍词条 / 助战满了也照抽照发，数值一点没变 |
| 改法一 | 小队赛结算前先问 `TrySquadBo3(LeftWon)`：记 1 分，没到 2 分就重开同一场（`TPending = true; TDeadline = now + 6f`），到 2 分才上报对阵表 |
| 改法二 | `TournamentBoTarget()`：Swiss / RoundRobin 最后一轮的榜首之战按决赛算，返回 3（新增 `IsSwissFinalMatch`） |
| 改法三 | 奖励池先剔除「全队都没用」的卡（`TeamMemberHelped` / `RewardHelpful`），全队都满就明说「本场没有可加的奖励」；`ApplyRewardTo` 改成返回 bool，状态行写「全队 N 人里 M 人真的加上了」 |
| 日志 | 小队重开写 `[tour] squad bo3 X:Y — 重开本场 A vs B`；发奖写 `[tour] reward auto … applied=M/N`，全满写 `[tour] reward skipped` |
| 范围 | 单败 / 双败 / 瑞士轮 / 循环赛 / 小组赛，单挑与小队模式都算 |
| 兼容 | 只影响「开始比赛」之后的赛事流程，选人界面与存档格式不变 |

## 4.23.74 自动战斗不再一顿一顿了

| 项目 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.74.zip`（963774 字节，SHA256 `5F1717BF…A9893B4`，11 项，包内 rollback 仍是 4.23.69 稳定版） |
| DLL | 1030144 字节，SHA256 `2E70478F…21F30A46`（含 "4.23.74"） |
| README.txt | 136015 字节，SHA256 `5490BB44…C699D2A8`（三处一致） |
| 回退目标 | 仍是 4.23.69（`release/rollback/CricketArena.dll` = 1024000 字节，`D1051602…F336785163`，未改动） |
| 现象 | 4.23.73 之后自动战斗「一顿一顿」：动画放完就停住不动，过一会儿才突然跳一下 |
| 根因一 | 节奏地板按「上一回合时长的 85%」补时长：8 秒的慢回合之后要干等 6 秒，表现就是长时间卡住 |
| 根因二 | 同回合放行窗口 6 秒：短动画回合的面板 1 秒后就出现，却被这 6 秒挡住，看起来像「停一下再突然动」 |
| 改法 | 等待只补到「本回合满 1.6 秒」（`MinActionGap` 2.5 → 1.6），且最多补 1.2 秒（新增 `MaxPacingWait`）；删掉按上一回合比例补时长的逻辑（`TempoKeepRatio`） |
| 改法 | 同回合放行窗口 6 秒 → 1.2 秒，仍能挡住「同一回合重复出招」，但不再挡住正常出招 |
| 保留 | 短动画回合（備揍 / 嘴攻 / 两侧都没动）仍然不会连着几帧闪过去；不动动画速度、不动 `timeScale`、不影响手动模式 |
| 验证 | `dotnet build -c Release -t:Rebuild` 0 警告 0 错误；tests/engine（size 4/8/16）failures=0 + ALL OK；tests/conditions 九组 ALL OK |
## 4.23.73 自动战斗不会再突然加快了

| 项目 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.73.zip`（963509 字节，SHA256 `210B4C1C…4CADCFB9`，11 项，包内 rollback 仍是 4.23.69 稳定版） |
| DLL | 1030144 字节，SHA256 `DBA4973A…1CFB83F0`（含 "4.23.73"） |
| README.txt | 135063 字节，SHA256 `396F8866…E080431A`（三处一致） |
| 回退目标 | 仍是 4.23.69（`release/rollback/CricketArena.dll` = 1024000 字节，`D1051602…F336785163`，未改动） |
| 现象 | 自动战斗看着会「突然加快」：一连几个回合几乎没停顿就过去了，之后又慢下来 |
| 根因 | 出招节奏只受「0.45 秒输入闸门」限制：`AutoPick` 在出招面板出现 0.35 秒后就出招，`_autoRunning` 在 `m.Action()` 之后立刻清掉，所以回合时长完全由动画长度决定——備揍 / 嘴攻 / 两侧都没动的回合没有长动画，连着几回合就闪过去了；另外 `_lastActionRound` 只写不读，出招抛异常时同一回合会被再选一次 |
| 改法 | `ArenaRuntime.cs` 新增 `MinActionGap = 2.5f`、`TempoKeepRatio = 0.85f`、`_lastActAt`、`_prevRoundSeconds`；`AutoPick` 真正出招前按「距上一回合出招 ≥ 2.5 秒，且 ≥ 上一回合时长的 85%」等待，必要时打 `[arena] pacing wait …` |
| 改法 | `TryAuto` 加同回合守卫：`_lastActionRound == m.CurrentRounds` 且距上次出招 < 6 秒时不再起新的 `AutoPick` |
| 诊断 | `TempoGateOpen` 改用独立字段 `_gateAt`（以前和 `_roundAt` 共用，谁先看到新回合谁清零，日志 `d=` 恒为 0.00）；回合日志新增 `act=`＝上一回合出招到现在的秒数 |
| 不变 | 不改 `timeScale`、不改动画速度、不动 `Speed`（速度按钮）与手动模式；回合上限、胜负判定、锦标赛流程都没动 |
| 可调 | 节奏地板由 `MinActionGap` 控制（默认 2.5 秒），`TempoKeepRatio` 越小快回合越跟着上一回合的节奏 |
| 验证 | `dotnet build -c Release -t:Rebuild` 0 警告 0 错误；tests/engine（size 4/8/16）failures=0 + ALL OK；tests/conditions 九组 ALL OK |
## 4.23.72 转盘抽到的人按队伍排到名单最上面

| 项目 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.72.zip`（962671 字节，SHA256 `CAF6AFEE…CA4C01D1`，11 项，包内 rollback 仍是 4.23.69 稳定版） |
| DLL | 1029120 字节，SHA256 `82A1BC0F…20D7448D`（含 "4.23.72"） |
| README.txt | 133918 字节，SHA256 `A7EE0E08…83EB7017`（三处一致） |
| 回退目标 | 仍是 4.23.69（`release/rollback/CricketArena.dll` = 1024000 字节，`D1051602…F336785163`，未改动） |
| 问题 | 转盘抽完一个人，右侧名单顺序不变，抽过谁、进了哪一队看不出来 |
| 改法 | `ArenaUI.Wheel.cs` 新增 `_wheelView` / `_wheelViewSplit` 与 `BuildWheelView()`：名单拆成「已抽进赛程（按 `WheelUsedSlot` 升序，同队相邻）」+「还没抽」两段 |
| 显示 | 两段之间画分隔线与提示「上面是已经抽进赛程的人（按队伍 / 位次排），下面是还没抽的」；滚动高度按两段加间隔重算 |
| 交互 | 每次 `ApplyWheelPick` 结束时把 `_wheelScroll` 归零，抽完自动回到顶部 |
| 不变 | 只改显示顺序：`_wheelRows`、转盘候选池 `_wheelPool`、方案 `Entries`、`_wheelDrawn`（仅抽一次）都不动 |
| 验证 | `dotnet build -c Release -t:Rebuild` 0 警告 0 错误；tests/engine（size 4/8/16）failures=0 + ALL OK；tests/conditions 九组 ALL OK |

## 4.23.71 立绘缩小只对两张群像素材生效

| 项目 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.71.zip`（961969 字节，SHA256 `6A4A95E1…24FF9D11`，11 项，包内 rollback 仍是 4.23.69 稳定版） |
| DLL | 1028096 字节，SHA256 `4E5271F8…8E18432F`（含 "4.23.71"） |
| README.txt | 133186 字节，SHA256 `1384D1B0…FD326B71`（三处一致） |
| 回退目标 | 仍是 4.23.69（`release/rollback/CricketArena.dll` = 1024000 字节，`D1051602…F336785163`，未改动） |
| 问题 | 4.23.66~4.23.69 的「左侧立绘过大自动压小」对所有左侧角色都生效，比例正常的人物也被一起压小 |
| 修复 | `FitSides` 里先判角色：`if (FitGroupChar(LeftBuild))` 才调 `NormalizeOversized` 并挂 `RefitLater`；否则清空 `_fitL` / `_fitR`，不再复核 |
| 判定 | 新增 `FitGroupChar(FighterBuild)`：看「显示名 / 角色名 / 基础名」里是否含 `FitGroupNames = { "武林盟群侠", "崆峒弟子众" }` |
| 行为 | 不在名单里的角色完全不动（不缩放、不贴地补偿）；右侧（敌方）本来就不缩放，保持不变 |
| 日志 | 比对手大但不属于群像时打 `[fit] left 不缩放（只对群像生效）char=… k=…`；命中时仍是 `[fit] left 立绘过大 x0.48 (L=210x95 R=60x45)` |
| 扩展 | 想让别的角色也参与缩放，把名字加进 `ArenaRuntime.cs` 的 `FitGroupNames` 数组即可 |
| 验证 | `dotnet build -c Release -t:Rebuild` 0 警告 0 错误；tests/engine（size 4/8/16）failures=0 + ALL OK；tests/conditions 九组 ALL OK |

## 4.23.70 随机音乐可存方案 + 转盘可「仅抽一次」

| 项目 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.70.zip`（961377 字节，SHA256 `E71115A5…DB1C7CF0`，11 项，包内 rollback 仍是 4.23.69 稳定版） |
| DLL | 1027584 字节，SHA256 `EC2B243F…9E7CF725`（含 "4.23.70"） |
| README.txt | 132344 字节，SHA256 `44080168…9858A1A9`（三处一致） |
| 回退目标 | 仍是 4.23.69（`release/rollback/CricketArena.dll` = 1024000 字节，`D1051602…F336785163`，未改动） |
| 音乐方案 | 战斗音乐窗口新增「方案」行：输入名字点「存为方案」，把当前随机池（哪些曲目参与随机）存成一套；点上方 chip 一键套用，「删方案」只删方案不改当前池 |
| 方案存储 | 新文件 `music_schemes.txt`（`Plugin.DataDir` 下，每行 `方案名<TAB>key1,key2,…`）；`EnsureMusicSchemes` / `SaveMusicSchemes` / `SaveMusicScheme` / `ApplyMusicScheme` / `DeleteMusicScheme`，池是「全部」时存全量曲目 |
| 方案交互 | 手动点行内「移出池 / 加入池」会自动退出方案状态（`MusicSchemeIndex = -1`），点「随机池：全部」也退出；chip 最多显示到右边界为止 |
| 转盘模式 | 锦标赛转盘底部新增「重复抽取」与「仅抽一次」两个按钮：重复抽取是默认（点一下清空已抽记录）；仅抽一次时抽过的条目（`b:` 配置 / `c:` 角色）不再进候选 |
| 转盘边界 | 仅抽一次抽满一轮提示「这个方案的人已经全抽过一遍了：点「重复抽取」清空记录」；名单里点名「抽他」不受模式限制；换方案后已抽记录仍按人保留 |
| 验证 | `dotnet build -c Release -t:Rebuild` 0 警告 0 错误；tests/engine（size 4/8/16）failures=0 + ALL OK；tests/conditions 九组 ALL OK |

## 4.23.69 正式稳定版（2026-11-29 晋升）

| 项 | 内容 |
| --- | --- |
| 稳定包 | `CricketArena_4.23.69_stable.zip`（959462 字节，`4381D83A…A7B519D1`；包内 rollback 已是 4.23.69，回退目标就是本版） |
| 开发包 | `CricketArena_4.23.69.zip`（959462 字节，同哈希，与稳定包内容一致） |
| 上架包 | `CricketArena_4.23.39_上架版.zip`（427180 字节，`E45ECAE7…0028FF93`，本轮未重做；只含 `BepInEx/plugins/CricketArena/CricketArena.dll`） |
| 分享包 | `CricketArena_4.23.69_分享版.zip`（480490 字节，`8247D891…F6AB9737`，14 项；`更新内容.txt` 补了 4.23.40~4.23.69 的要点） |
| 回退目标 | `release\rollback\CricketArena.dll` = 1024000 字节 `D1051602…36785163`（与当前 DLL 相同）；`rollback.ps1` 文字 `=== 回退到 v4.23.69 稳定版 ===`（1330 字节 `D152D887…DB628F8`） |
| 旧稳定版 | 4.23.39 的 rollback DLL 已备份到 `release\_stable_backup_4.23.39\`（965632 字节，`245CA15B…F79175B2`） |
| 包内 README.txt | 首行 `电子斗蛐蛐（活侠传 Mod）v4.23.69 正式稳定版（2026-11-29 晋升，回退目标同）`；131406 字节 `F9B76B7B…07A9329C` |
| 说明 | 功能上没有新增改动，就是把 4.23.39~4.23.69 累积的内容（转盘、锦标赛、音乐/背景随机、条件系统、群像立绘等）晋升为稳定版 |
| 验证 | build 0 警告 0 错误；tests/engine（4/8/16 failures=0）、tests/conditions 全 ALL OK |

## 4.23.69 立绘缩放只作用在左侧

| 项目 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.69.zip`（935437 字节，SHA256 `E66F8602…83850954`，11 项，包内 rollback 仍是 4.23.39） |
| DLL | 1024000 字节，SHA256 `D1051602…36785163`（含 "4.23.69"） |
| README.txt | 131254 字节，SHA256 `FA796C0E…DECC5D11`（三处一致） |
| 回退目标 | 仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245CA15B…F79175B2`，未改动） |
| 问题 | 4.23.66~4.23.68 的立绘缩放是左右对称的，武林盟群侠 / 崆峒弟子众 放到右侧当对手时也被一并缩小 |
| 修复 | `NormalizeOversized` 只算左侧系数：去掉 `kR` 与右侧 `ShrinkTo` 调用，右侧完全保持原尺寸 |
| 左侧判据 | 高度超过对手 1.15 倍就压到和对手一样高；宽度只在宽到对手 3 倍以上时兜底收到 2.8 倍 |
| 复核 | `RefitLater` 保留，只影响左侧；右侧即便被原版重设也不干预 |
| 日志 | 只在左侧命中时出现 `[fit] left 立绘过大 x0.48 (L=210x95 R=60x45)`，不会再有 `[fit] right` |
| 不变 | 只改显示缩放与贴地，数值、命中判定、词条与存档都没动 |
| 验证 | `dotnet build -c Release -t:Rebuild` 0 警告 0 错误；tests/engine（size 4/8/16）failures=0 + ALL OK；tests/conditions 九组 ALL OK |

## 4.23.68 群像立绘改成「和对手一样高」

| 项目 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.68.zip`（935296 字节，SHA256 `581B8BF8…0ADAFC9B`，11 项，包内 rollback 仍是 4.23.39） |
| DLL | 1024000 字节，SHA256 `89DAEF3E…4E99E320`（含 "4.23.68"） |
| README.txt | 130511 字节，SHA256 `D2B6212A…200050AA`（三处一致） |
| 回退目标 | 仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245CA15B…F79175B2`，未改动） |
| 问题 | 4.23.67 改成按宽度压：群像图是四个人并排，宽度天然是单人的两三倍，压到对手宽度的 1.15 倍后每个人都变得极小 |
| 修复 | 改回「高度为主」：超过对手 1.15 倍就压到和对手一样高（`fitRatio = 1`）；宽度只在「宽到对手 3 倍以上」时兜底收到 2.8 倍 |
| 效果 | 群像里最高的人和对手齐平，整体横着排开——既不压过对手，也不缩成一片小人 |
| 复核 | `RefitLater` 保留：开战后 0.6 / 1.6 / 3.2 秒各再量一次，被原版重设顶回来就再压回去 |
| 日志 | `[fit] left 立绘过大 x0.48 (L=210x95 R=60x45)`，x 现在基本落在 0.45…0.85 |
| 不变 | 只改显示缩放与贴地，数值、命中判定、词条与存档都没动 |
| 验证 | `dotnet build -c Release -t:Rebuild` 0 警告 0 错误；tests/engine（size 4/8/16）failures=0 + ALL OK；tests/conditions 九组 ALL OK |

## 4.23.67 群像立绘这次连「宽度」一起压

| 项目 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.67.zip`（935053 字节，SHA256 `34F26AB7…3D849EE8`，11 项，包内 rollback 仍是 4.23.39） |
| DLL | 1024000 字节，SHA256 `C24D4CBC…6CEBE6E0`（含 "4.23.67"） |
| README.txt | 129695 字节，SHA256 `63F4B8BA…69C63CB4`（三处一致） |
| 回退目标 | 仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245CA15B…F79175B2`，未改动） |
| 问题 | 4.23.66 只按可见高度压：高度合适了，但武林盟群侠 / 崆峒弟子众 这种四个人并排的图，横向还是铺满半个屏幕 |
| 修复 | `NormalizeOversized` 改成按「可见宽 × 可见高」两个方向比较，任一方向超过对手 1.5 倍就整体压到 1.15 倍（`FitFactor` 在两个方向都超时取更狠的系数） |
| 复核 | 新增 `RefitLater`：开战后 0.6 / 1.6 / 3.2 秒各再量一次，比例被原版重设顶回来就再压回去 |
| 日志 | `[fit] left 立绘过大 x0.33 (L=210x95 R=60x45)`，两边宽高都写出来 |
| 不变 | 只改开战显示缩放与贴地，数值、命中判定、词条与存档都没动 |
| 验证 | `dotnet build -c Release -t:Rebuild` 0 警告 0 错误；tests/engine（size 4/8/16）failures=0 + ALL OK；tests/conditions 九组 ALL OK |

## 4.23.66 群像角色的立绘不再撑满半个屏幕

| 项目 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.66.zip`（934028 字节，SHA256 `1AF787D8…7B1D7D3F`，11 项，包内 rollback 仍是 4.23.39） |
| DLL | 1022464 字节，SHA256 `DC9BBF1D…65A6C1FA`（含 "4.23.66"） |
| README.txt | 128845 字节，SHA256 `F6D5DE8C…3D5AD25B`（三处一致） |
| 回退目标 | 仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245CA15B…F79175B2`，未改动） |
| 问题 | 武林盟群侠 / 崆峒弟子众 这类群像素材（一张图里挤了好几个人）开战后立绘把左半屏全挡住，比对面大出近一倍 |
| 原因 | `ArenaRuntime.cs` 的 `FitSides` 只把两侧世界缩放统一到「对手容器的 lossyScale」，不看素材本身画得有多大；群像图高度接近对手两倍，统一缩放后就显得巨大 |
| 修复 | `FitSides` 末尾新增 `NormalizeOversized(leftWrap, rightWrap, leftGround, rightGround)`：按实际可见高度比较，谁超过对手 1.5 倍就 `ShrinkTo` 压回对手的 1.2 倍并重新贴回地面 |
| 生效范围 | 左右对称（群像放到右边当对手同样会压）；正常角色左右高度接近，`k > 0.99` 直接不动 |
| 日志 | 命中时打 `[fit] left 立绘过大 x0.63 (h=… foe=…)`，方便确认落在哪一侧 |
| 不变 | 只改开战时的显示缩放（`localScale` + 贴地位置），数值、命中判定、词条与存档都没动 |
| 验证 | `dotnet build -c Release -t:Rebuild` 0 警告 0 错误；tests/engine（size 4/8/16）failures=0 + ALL OK；tests/conditions 九组 ALL OK |

## 4.23.65 词条 / 助战的条件可以设成「持续生效」

| 项目 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.65.zip`（933528 字节，SHA256 `?ZIP?`，11 项，包内 rollback 仍是 4.23.39） |
| DLL | 1022464 字节，SHA256 `573082CE…12B78AF7`（含 "4.23.65"） |
| README.txt | 128007 字节，SHA256 `C7C0D36A…6A23C0B5`（三处一致） |
| 回退目标 | 仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245CA15B…F79175B2`，未改动） |
| 新功能 | 条件编辑器新增「持续生效」开关：勾上后只有条件满足时这条词条 / 助战才在身上，条件一不满足就自动移除（`TriggerSpec.hold`） |
| 语法 | `ParseTrigger` 新增 `TryParseHold`：`while+hp<30` / `while:hp<30` / `keep:` / `持续 hp<30` 都按持续条件解析；条件留空回落到「立即」 |
| 运行时 | `CheckTriggers` / `CheckSupportTriggers` 各加 hold 分支：满足就按份数补齐（`AddSpecial(tgt,key,want,true)` / `AddSupport`），不满足就 `RemoveEffectCopies`（`_whilePurging` 防每帧重复发移除） |
| 互斥 | 持续那条不受「获得后 X 回合失效」影响：`CheckHoldExpireSide` 加 `triggers` 参数，两个 SpecialExpires / SupportExpires 循环都跳过 hold 键 |
| 显示 | `CondText` / `SupportCondText` 新增「持续·条件」；编辑器里开关显示「持续生效：开（条件不满足就移除）」，列表行跟着显示 |
| 兼容 | 老配置不变（不勾持续＝原来的「到点挂一次」）；`saved_builds.txt` 格式未改，持续标记就写在条件串的 `while+` 前缀里 |
| 验证 | `dotnet build -c Release -t:Rebuild` 0 警告 0 错误；tests/engine（size 4/8/16）failures=0 + ALL OK；tests/conditions（九组 + 新增持续解析 8 例）ALL OK |

## 4.23.64 把审计出来的几个真 bug 修了

| 项目 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.64.zip`（931946 字节，SHA256 `06405ED8…578FD5ED`，11 项，包内 rollback 仍是 4.23.39） |
| DLL | 1019904 字节，SHA256 `BE66DC42…4B75C844`（含 "4.23.64"） |
| README.txt | 126786 字节，SHA256 `3944DC09…DC69661C`（三处一致） |
| 回退目标 | 仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245CA15B…F79175B2`，未改动） |
| 修复一 | 赛后奖励按队长等级算、却对整队每人直接赋值，队员这本书原本更高会被写低 → `ApplyRewardTo` 改成「只升不降」，武学与装备都取两人里更高的那一级 |
| 修复二 | 词条预设丢「对对方」标记 → `SpecialPreset` 加 `Foes`，`special_presets.txt` 加第 6 列，`CapturePreset` / `ApplyPreset` 对称处理（老文件缺列按空处理） |
| 修复三 | 单败 / 双败 / 小组赛淘汰段战绩恒为「0 胜 0 负」→ `TournamentEngine.Report` 改成任何赛制都累加胜负，冠军墙与对阵图恢复 |
| 修复四 | Esc 键按层退：配置界面的选曲 / 背景 / 角色选择 / 条件编辑器都能关；锦标赛窗口关窗时顺手清掉荣誉室、玩法面板、转盘、抽签，不会再下次自己冒出来；战报打开时 Esc 只关战报，不再同时切暂停 |
| 修复五 | 竞技场内点存档以前只写日志 → 界面提示「竞技场内不能存档」；开始比赛失败（人数没满 / 某队没人 / 组队失败）在界面上写明原因 |
| 修复六 | 自定义配置与所选角色不一致时回退该角色默认配置并记日志；同名保存提示「已覆盖同名配置」；对阵窗口小队人数文案「3 v 3」改回「3 人」 |
| 不变 | 存档向后兼容（老 `special_presets.txt` / `saved_builds.txt` 照读）；赛制、数值公式、奖励种类与条件语义都没动 |
| 验证 | `dotnet build -c Release -t:Rebuild` 0 警告 0 错误；tests/engine（size 4/8/16）failures=0 + ALL OK；tests/conditions 九组 ALL OK |

## 4.23.63 助战的「每隔 X 回合」会真的往上叠

| 项目 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.63.zip`（930757 字节，SHA256 `252A9C95…E66245301`，11 项，包内 rollback 仍是 4.23.39） |
| DLL | 1018368 字节，SHA256 `8439A1BF…40BB75F5`（含 "4.23.63"） |
| README.txt | 125388 字节，SHA256 `F626E6A5…316AF5CD`（三处一致） |
| 回退目标 | 仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245CA15B…F79175B2`，未改动） |
| 问题 | 助战条件设成「每隔 3 回合」时，只有身上没有这条助战才会补一次；挂上之后就永远跳过，份数停在 1 |
| 修复一 | `ArenaRuntime.Supports.cs` 的 every 分支去掉 `HasEffectBase(...) continue`，改成按「开战 1 个 + 每次到点 +1」维护目标份数：`_supportEveryHits` 记本场补过几次，`CountEffectExact` 比对后补足差额 |
| 修复二 | 开战时 `ApplySupports` 对「everyN 且没有额外条件」的助战先挂一个，所以「每3回合」到第 6 回合正好 3 个（开战 1 + 第 3 回合 1 + 第 6 回合 1） |
| 修复三 | 同一条助战最多叠 9 份（`SupportStackCap`）；原版 `NoRepeat` 的助战叠不上去时记 `[arena] support no-repeat`，不再静默失败 |
| 显示 | 助战行条件改走 `ArenaRuntime.SupportCondText`，显示「条件：每3回合再+1」；条件编辑器里助战文案是「回合再补一个（叠加）」并带例子，词条仍写「重新生效一次」 |
| 日志 | `[arena] support every N rounds KEY side= round= hits= have= want=`，可直接核对每回合的份数 |
| 不变 | 词条的 every 行为不动（已在身上就跳过、不叠份）；助战的失效判定与「对对方」整份生效照旧 |
| 验证 | `dotnet build -c Release -t:Rebuild` 0 警告 0 错误；tests/engine（size 4/8/16）failures=0 + ALL OK；tests/conditions 九组 ALL OK |
## 4.23.62 随机池能调了 + 取消词条 / 助战会清掉旧条件

| 项目 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.62.zip`（929914 字节，SHA256 `BB8002A4…1D206380`，11 项，包内 rollback 仍是 4.23.39） |
| DLL | 1017344 字节，SHA256 `759C4C54…3F0B4750`（含 "4.23.62"） |
| README.txt | 124434 字节，SHA256 `18DC5B89…9542576C`（三处一致） |
| 回退目标 | 仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245CA15B…F79175B2`，未改动） |
| 问题一 | 曲目 / 背景列表里点「入池 / 出池」没有任何反应，随机池调不了 |
| 修复一 | 列表的整行按钮（宽 `r.width`）压在池按钮上，IMGUI 里先画的控件先吃掉 MouseDown，后面的池按钮永远收不到点击；现在整行按钮让开右侧（音乐 `r.width - 116f`、背景 `r.width - 146f`） |
| 修复二 | 池按钮文案改成按状态显示「移出池 / 加入池」，点一下即切换；顶部提示改成「池默认是全部，点『移出池』缩小范围，点『加入池』放回来」 |
| 问题二 | 取消勾选词条 / 助战后，之前存的条件、失效回合、「对对方」标记还留着，重新选中就被旧设置带出来 |
| 修复三 | 新增 `ArenaData.PruneConditions(FighterBuild)`：把不在当前选择里的 key 从 `SpecialTriggers` / `SpecialExpires` / `SpecialFoe` / `SupportTriggers` / `SupportExpires` / `SupportFoe` 一并清掉；自带词条点「移除」（进 `DisabledSpecials`）同样算取消 |
| 调用点 | 选人界面词条 / 助战每次勾选变化、战斗中实时编辑（`ArenaUI.Live.cs` 的 −1 / 移除、`ArenaRuntime.Live.cs` 取消助战）、`ToSaved` 存档前、`BuildFromSaved` 读档后、`ApplyPreset` 换预设 |
| 说明 | 触发 / 失效 / 对对方的其余口径不变；条件清掉只影响「这条还在不在」，不影响其它词条；老存档里的孤立条件读入时自动丢弃 |
| 验证 | `dotnet build -c Release -t:Rebuild` 0 警告 0 错误；tests/engine（size 4/8/16）failures=0 + ALL OK；tests/conditions 九组 ALL OK |
## 4.23.61 「对对方」的效果这次真的会生效

| 项目 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.61.zip`（928889 字节，SHA256 `285EB4E3…809295E6`，11 项，包内 rollback 仍是 4.23.39） |
| DLL | 1015808 字节，SHA256 `6D1F5F60…C0F557A1`（含 "4.23.61"） |
| README.txt | 123528 字节，SHA256 `2D319141…32740BF1`（三处一致） |
| 回退目标 | 仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245CA15B…F79175B2`，未改动） |
| 问题 | 上一版把「生效对象」开关做出来了，但勾「对方」后实际没有效果 |
| 修复一 | 条件设置里勾「对方」但**触发条件留空**（= 开战立即挂给对方）时，这个标记会被丢掉，整条功能等于没开；现在留空也照样记住 |
| 修复二 | 配置列表里该条现在一定显示「对对方 · 立即挂上」或「对对方 · 条件：…」，不必写了条件才看得出它是给对方配的 |
| 修复三 | 对手那份「禁用自带词条」列表以前会在开战收尾时把刚从你这边挂过去的效果一起删掉；`RemoveDisabledSpecials(..., HashSet<string> skip)` 现在跳过这类 key |
| 诊断 | 开战记 `[arena] foe specials L=[…] R=[…]`；每条词条 / 助战挂载记 `-> L` / `-> R`；挂不上记 `special not applied … side=R` |
| 说明 | 触发与失效口径不变（每 N 回合、血量阈值、受伤都按效果实际挂在谁身上算）；老存档读进来一律「对自己」 |
| 验证 | `dotnet build -c Release -t:Rebuild` 0 警告 0 错误；tests/engine（size 4/8/16）failures=0 + ALL OK；tests/conditions 九组 ALL OK |
## 4.23.60 词条 / 助战的条件可以挂给对方了

| 项目 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.60.zip`（928116 字节，SHA256 `475E1FDF…09A3BCE8`，11 项，包内 rollback 仍是 4.23.39） |
| DLL | 1014784 字节，SHA256 `BF0679EF…08C51B2B`（含 "4.23.60"） |
| README.txt | 122528 字节，SHA256 `E5729252…FD010F9A`（三处一致） |
| 回退目标 | 仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245CA15B…F79175B2`，未改动） |
| 需求 | 在词条、助战的条件设置里，增加对自身不生效、但能对对方人物生效的条件（如「每过 X 回合」或「对方血量达到 X%」时对对方生效） |
| 新增一 | 条件设置窗口右上角多一个「生效对象：自己 / 对方」开关；点成「对方」后，这条词条 / 助战的触发效果挂到对手身上，自己不会获得 |
| 新增二 | 触发条件照常写：留空 = 开战立即挂给对方；`every3` = 每 3 回合挂一次；`hp<50` 这类血量判断按**对方**血量算 |
| 新增三 | 失效条件（`afterN` 等）同样按对方判定与移除，不会误删自己身上的同名效果 |
| 显示 | 配置列表里该条显示「对对方 · 条件：…」前缀 |
| 存储 | 每个配置独立记（`saved_builds.txt` 行尾追加两列 `SpecialFoe` / `SupportFoe`，键名用分号分隔）；老存档缺这两列 = 空 = 全部「对自己」，行为不变 |
| 说明 | 只加一个目标开关，触发条件语法、词条 / 助战本身的数值与挂载份数都不变；转盘 / 小队 / 排阵共用同一份配置 |
| 验证 | `dotnet build -c Release -t:Rebuild` 0 警告 0 错误；tests/engine（size 4/8/16）failures=0 + ALL OK；tests/conditions 九组 ALL OK |
## 4.23.59 随机音乐 / 随机背景可以圈定范围了

| 项目 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.59.zip`（926820 字节，SHA256 `A77357DC…143FF5BA`，11 项，包内 rollback 仍是 4.23.39） |
| DLL | 1012736 字节，SHA256 `AAF2E426…7983D462`（含 "4.23.59"） |
| README.txt | 121595 字节，SHA256 `A72A3F67…EF8072D1`（三处一致） |
| 回退目标 | 仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245CA15B…F79175B2`，未改动） |
| 需求 | 战斗音乐 / 对战背景两个窗口的「随机」按钮，增加能设置随机范围的功能 |
| 新增一 | 战斗音乐窗口：每首曲子右侧多一个「入池 / 出池」按钮，点一下决定它参不参加随机；列表上方显示当前随机池（如 `12 / 38 首`） |
| 新增二 | 对战背景窗口：每个背景右侧同样有「入池 / 出池」，只把想轮换的几个放进去即可 |
| 新增三 | 「随机池：全部」按钮一键恢复整库参与；默认就是全部参与，老存档行为不变 |
| 存储 | 池子存在 `BepInEx/plugins/CricketArena/music_pool.txt` 与 `scene_pool.txt`（一行一个曲目 Key / 背景名）；「全部参与」开关写 `ui.cfg` 的 `musicpoolall` / `scenepoolall` |
| 兜底 | 池子被清空（或里面的条目已不存在）时自动退回全部候选，不会一场都没背景 / 没音乐 |
| 说明 | 只影响「随机：开」时的抽取范围：手选曲目 / 背景、静音、自动下一项、锦标赛选的音乐都不变 |
| 验证 | `dotnet build -c Release -t:Rebuild` 0 警告 0 错误；tests/engine（size 4/8/16）failures=0 + ALL OK；tests/conditions 九组 ALL OK |

## 4.23.58 修好选曲窗口的「静音」按钮（点不动）

| 项目 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.58.zip`（925013 字节，SHA256 `29F91531…DE935F5ED`，11 项，包内 rollback 仍是 4.23.39） |
| DLL | 1008640 字节，SHA256 `9D27F161…C4B6CE73`（含 "4.23.58"） |
| README.txt | 120807 字节，SHA256 `6E5609CB…1E703B2E6`（三处一致） |
| 回退目标 | 仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245CA15B…F79175B2`，未改动） |
| 需求 | 修好选曲窗口里「静音」按钮按了没反应 |
| 根因 | `UiTheme.TitleBar` 的拖动区默认宽 340（`win.x + 6` 起），而「静音」按钮画在 `win.x + 264`（宽 96），整块落在拖动区里；`HandleDrag` 在 MouseDown 里先 `e.Use()` 把事件吞了，按钮既收不到点击、也不会写 `[arena] music muted` 日志 —— 日志里 62 分钟整场都没有这行，正是这个原因 |
| 修法一 | `HandleDrag` 改成「按下只记候选、拖动超过 6 像素（`sqrMagnitude > 36`）才进入拖动状态」，MouseDown 不再 `e.Use()`：标题栏覆盖到的按钮都能正常点到。新增 `_dragPending` / `_dragPressPos` / `_dragPressOffset` |
| 修法二 | `Patches.cs` 的 `Patch_MusicLock` 前缀加 `if (ArenaRuntime.KeyActive && ArenaRuntime.MusicMuted) return false;`：静音开着时竞技场里任何来源的 `PlayMusic`（本 MOD / 原版 / 其它 MOD）都不再被拉起 |
| 修法三 | 静音状态下点曲目行不再像「没反应」：`ConfigStatus = 已静音：先把「静音：开」关掉才能试听` |
| 说明 | 同类按钮（选择对战背景窗口的「随机」等画在标题栏范围内的）一并修好；只动窗口标题栏的鼠标处理与音乐播放拦截，赛制 / 存档 / 数值不变 |
| 验证 | `dotnet build -c Release -t:Rebuild` 0 警告 0 错误；tests/engine（size 4/8/16）failures=0 + ALL OK；tests/conditions 九组 ALL OK |
## 4.23.57 自动战斗不再「忽然变快」+ 移除锦标赛事件卡

| 项目 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.57.zip`（924508 字节，SHA256 `B88ADEB6…41F69D07`，11 项，包内 rollback 仍是 4.23.39） |
| DLL | 1008640 字节，SHA256 `02229217…4A93E076`（含 "4.23.57"） |
| README.txt | 119823 字节，SHA256 `B553DCA8…03C6BFC6`（三处一致） |
| 回退目标 | 仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245CA15B…F79175B2`，未改动） |
| 需求 | 修自动战斗有时会突然加快；移除锦标赛的事件卡玩法 |
| 修法一 | `ArenaRuntime.cs` 新增 `EnforceVanillaSpeed(float want)`：每帧核对原版 `_currentSpeedTime`（`_speedField`）/ `_speedTime`（`_baseSpeedField`），任一与设定倍速差 > 0.01 就 `SetVanillaSpeed(want)` 并限频写日志。以前只把 `Time.timeScale` 压回设定值，原版字段被本体改回 2 倍时回合动画与出招间隔仍按快的跑，所以看起来「打着打着忽然变快」 |
| 修法二 | `TempoGateOpen` 改成按游戏回合号自同步：新增 `_gateRound`，`CombatManager.Instance.CurrentRounds` 一变就把 `_roundAt` 归零并返回 false，堵住「回合已推进、回合检测还没跑到」那几帧提前放行造成的两回合连推（日志里 d=0.13 那种）；`ResetBattleTempo` 里一并清 `_gateRound` |
| 修法三 | 事件卡整体下线：`ArenaRuntime.Play.cs` 删掉 `ArenaEventKind`、`EventCards`、`SetEventCards()`、`EventPool`、`PickEvent`、`PrepareMatchModifiers`、`ApplyEvent`、`MatchEventRules`、`EnsureMatchRules`、`ApplyExtraRule`、`RestoreMatchRules`、`ClearMatchModifiers`、`MatchEventLine`、`ApplyEventStats`、`ApplyEventSide` 与 `_ruleBaseline` / `_rulePatched` / `_lastEvent` |
| 修法四 | 引用清理：`ArenaRuntime.Tournament.cs` 删 `PrepareMatchModifiers()` 与三处 `ClearMatchModifiers()`；`ArenaRuntime.Rules.cs` 的 `SetRules` 恢复单行；`ArenaRuntime.cs` 删 `EnsureMatchRules()`、`ApplyEventStats(...)`、`ConfigStatus = MatchEventLine()`；`ArenaUI.cs` 状态行只画 `ConfigStatus`、锦标赛提示不再拼 `MatchEventLine()`；`ArenaUI.Play.cs` 玩法面板只剩「赛后奖励」「决赛三局两胜」；`UiTheme.cs` 删 `eventcards` 配置读写 |
| 说明 | 老 `ui.cfg` 里的 `eventcards` 行会被直接忽略，不用手动清理；赛后奖励（胜方自动挑一个）、冠军墙、决赛三局两胜、抽签、转盘都不受影响；赛制 / 存档格式 / 战斗数值公式未动 |
| 验证 | `dotnet build -c Release -t:Rebuild` 0 警告 0 错误；tests/engine（size 4/8/16）failures=0 + ALL OK；tests/conditions 九组 ALL OK |
## 4.23.56 赛后奖励改成赢家自动挑 + 修好事件卡不生效

| 项目 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.56.zip`（925496 字节，SHA256 `C4A823C9…73CDF3E2`，11 项，包内 rollback 仍是 4.23.39） |
| DLL | 1011712 字节，SHA256 `D85CD7BD…F5F68C88`（含 "4.23.56"） |
| README.txt | 118488 字节，SHA256 `2B14451F…B555FC9C`（三处一致） |
| 回退目标 | 仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245CA15B…F79175B2`，未改动） |
| 需求 | 让赢家自动选择武学 / 词条 / 助战；修好锦标赛事件卡开启后没有生效 |
| 修法一 | `ArenaRuntime.Play.cs` 的 `BuildRewards` 胜方改成自动发奖：候选只有 武学 / 词条 / 助战 三张，`PlayRnd` 随机挑一张，`ApplyRewardTo` 当场发给 `winTeam.Members` 全体；`RewardPending` 保持 false，原来那个三选一弹窗不再出现 |
| 修法二 | 新增 `RewardLastNote`：奖励结果同时写进 `ConfigStatus`（窗口底部状态栏「赛后奖励：X 队自动挑了 Y」）与日志 `[tour] reward auto team=… card=… pool=…`；败方安慰奖不变 |
| 修法三 | 事件卡不生效的根因有两处：`SetRules` 会把事件追加的禁令整份冲掉；「只准嘴攻」+「官府查械」（`OnlyAttack`）同时挂又把所有动作全禁掉、`PickWeightedAction` 返回 null 使禁令失效。新增 `MatchEventRules()` / `EnsureMatchRules()`，`ApplyExtraRule` 改以 `_ruleBaseline \| add` 为准并在两条「只准」之间互斥清除；`SetRules` 写完玩家规则后补挂事件禁令 |
| 修法四 | 可见性：`ArenaUI.cs` 底部状态行改成 `MatchEventLine()` 在前、`ConfigStatus` 在后（`UiTheme.LabelFit` 自适应）；`PrepareAndApply` 收尾 `ConfigStatus = MatchEventLine();`，`MatchBegin()` 之后补 `EnsureMatchRules();` 兜底，战斗中也能看到本场事件 |
| 说明 | 玩法面板两段说明同步成新行为；赛制 / 存档格式 / 战斗数值计算未动；奖励仍是「本届有效」 |
| 验证 | `dotnet build -c Release -t:Rebuild` 0 警告 0 错误；tests/engine（size 4/8/16）failures=0 + ALL OK；tests/conditions 九组 ALL OK |
## 4.23.55 转盘提示改「下面」+ 选择对战背景加随机

| 项目 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.55.zip`（924819 字节，SHA256 `45E3B8F9…57C6CC53`，11 项，包内 rollback 仍是 4.23.39） |
| DLL | 1010688 字节，SHA256 `7F9B26C9…D5693BF7`（含 "4.23.55"） |
| README.txt | 117292 字节，SHA256 `6078B8A9…BF4DF435`（三处一致） |
| 回退目标 | 仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245CA15B…F79175B2`，未改动） |
| 需求 | 转盘那行提示的「上面」改成「下面」；选择对战背景窗口也要有随机开关 |
| 修法一 | `ArenaUI.Wheel.cs` 名册提示文案：「上面是这个方案已选的人，点「移出」去掉」→「下面是这个方案已选的人，点「移出」去掉」（名单确实在这行字下方） |
| 修法二 | `DrawScenePicker` 顶排新增「随机：开 / 关」（`new Rect(win.xMax - 620f, win.y + 14f, 140f, 32f)`）→ `ArenaRuntime.SetSceneRandom(!ArenaRuntime.SceneRandom)`；「自动下一项」仍在 `win.xMax - 470f`，「保存设置」「关闭」不动 |
| 修法三 | `ArenaRuntime` 新增 `SceneRandom` + `_sceneRandPick` + `EffectiveSceneName()` + `ScenePickLabel()` + `SetSceneRandom(bool)` + `RerollSceneRandom()`；`ApplySceneVisuals` 与「场景自带音乐」回退都改读 `EffectiveSceneName()`；`MatchBegin` 里改为 `RerollSceneRandom(); ApplySceneVisuals(manager); RerollMusicRandom();`，每场重抽一个 |
| 修法四 | 主界面背景按钮随机时显示「对战场景：随机」；点具体某个场景或「使用默认背景」自动把随机关掉；随机开着时 `AdvanceAutoNext()` 不再顺移场景（与音乐随机同口径） |
| 说明 | `scenerandom` 记进 `ui.cfg`；随机池取 `AddressKey == null` 的那些场景（与列表里能选的一致）；战斗数值 / 赛制 / 存档格式未动 |
| 验证 | `dotnet build -c Release -t:Rebuild` 0 警告 0 错误；tests/engine（size 4/8/16）failures=0 + ALL OK；tests/conditions 九组 ALL OK |
## 4.23.54 撤掉锦标赛静音钮 + 转盘提示整行显示 + 助战奖励显示效果 + 音乐随机

| 项目 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.54.zip`（924158 字节，SHA256 `E6F67488…B7E34F8D`，11 项，包内 rollback 仍是 4.23.39） |
| DLL | 1009664 字节，SHA256 `8BDBE2B8…1DC75D40`（含 "4.23.54"） |
| README.txt | 116513 字节，SHA256 `A7013FB9…AA062642`（三处一致） |
| 回退目标 | 仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245CA15B…F79175B2`，未改动） |
| 需求 | 撤掉锦标赛设置窗口的静音开关；转盘右侧提示文字显示不全；助战奖励显示成「助战：第 C939_1 位」；选曲界面增加「随机」开关 |
| 修法一 | `DrawTournamentSetup` 底部删掉「静音：开 / 关」（`mux + 258f, 130f, 44f` 那个按钮），只留「战斗音乐：X」；两处音乐按钮文案统一改走新增的 `ArenaRuntime.MusicPickLabel()`（静音 / 随机 / 曲名 / 关卡默认） |
| 修法二 | 转盘右侧提示改成独占一整行：`listTop = win.y + 212f`、页签与模式 chip 上移到 `listTop - 52f`、提示 `new Rect(listX, listTop - 26f, listW, 24f)`，整句用 `UiTheme.LabelFit` 画，不再被省略号截断（文案没改短） |
| 修法三 | `MakeSupportReward` 不再拿 `info.Key` 当名字：读 `info.Desc`（词条说明）取「：」前的效果名，`Title = "助战：「名字」"`、`Desc` 带完整效果（超 70 字截断）；`DrawRewardPopup` 标题与说明改换行排版（`cardH = Mathf.Min(212f, win.height - 196f)`），长名字不裁也不压按钮 |
| 修法四 | 选曲窗口新增「随机：开 / 关」（`win.x + 366f, 96x32`）→ `ArenaRuntime.SetMusicRandom()`；`PlaySelectedMusic()` 随机时用 `_musicRandPick`，`MatchBegin` 里 `RerollMusicRandom()` 每场重抽；随机开着时 `AdvanceAutoNext()` 不再顺移；点具体某一首或「使用关卡默认音乐」自动关掉随机 |
| 说明 | `musicrandom` 记进 `ui.cfg`；赛制 / 数值 / 存档格式都没动，只改界面排版与选曲逻辑 |
| 验证 | `dotnet build -c Release -t:Rebuild` 0 警告 0 错误；tests/engine（size 4/8/16）failures=0 + ALL OK；tests/conditions 九组 ALL OK |
## 4.23.53 锦标赛窗口能选战斗音乐 + 文字不再被裁

| 项目 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.53.zip`（923355 字节，SHA256 `7CDCF0FD…5928C9FE`，11 项，包内 rollback 仍是 4.23.39） |
| DLL | 1009152 字节，SHA256 `2730E904…126712DE`（含 "4.23.53"） |
| README.txt | 115240 字节，SHA256 `04ACD666…1885A3F3`（三处一致） |
| 回退目标 | 仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245CA15B…F79175B2`，未改动） |
| 需求 | 锦标赛设置窗口也要能选战斗背景音乐；转盘右侧提示文字显示不全；顺带修其它发现的小错 |
| 修法一 | `DrawTournamentSetup` 底部新增「战斗音乐：X」按钮（`new Rect(mux, win.yMax - 70f, 250f, 44f)`，`mux = Mathf.Max(win.x + 448f, win.xMax - 572f)`），点开复用现成的 `DrawMusicPicker`（860×720 选曲窗，可试听、可选「使用关卡默认音乐」、可选自动下一项） |
| 修法二 | 同一排右侧新增「静音：开 / 关」（`mux + 258f, 130f, 44f`）→ `ArenaRuntime.SetMusicMuted(!ArenaRuntime.MusicMuted)`，锦标赛里直接切，不用回主界面 |
| 修法三 | `overlayOpen` 加 `|| _musicPicker`；末尾改成 `if (_musicPicker) DrawMusicPicker(vw, vh); else if (_pickerSide >= 0 || _squadTeam >= 0) DrawCharacterPicker(vw, vh);`；关闭按钮 /「开始比赛」/ Esc / 进锦标赛入口都会复位 `_musicPicker`，不会留一个关不掉的弹层 |
| 修法四 | 新增 `UiTheme.LabelFit(Rect, string, GUIStyle)`：放得下照原样画 → 逐级缩字号（`fsMin = Mathf.Max(9, Mathf.RoundToInt(fs0 * 0.72f))`）→ 仍放不下才 `Ellipsize()` 加「…」；转盘的名册提示与「全部角色」提示改用它，文案不用改短 |
| 说明 | 选曲 / 静音 / 自动下一项 / 关卡默认与主界面共用同一套逻辑（`ArenaRuntime.MusicIndex`、`MusicMuted`、`PlaySelectedMusic()`），只多了入口；`LabelFit` 不改任何样式的 `wordWrap`，只在必要时临时缩字号 |
| 验证 | `dotnet build -c Release -t:Rebuild` 0 警告 0 错误；tests/engine（size 4/8/16）failures=0 + ALL OK；tests/conditions 九组 ALL OK |
## 4.23.52 转盘方案只显示已选人物 + 配置列表不再出现赵活

| 项目 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.52.zip`（922802 字节，SHA256 `59E113DC…0739378`，11 项，包内 rollback 仍是 4.23.39） |
| DLL | 1008128 字节，SHA256 `859F5504…87B49045`（含 "4.23.52"） |
| README.txt | 113995 字节，SHA256 `59E2683C…2820BF4A`（三处一致） |
| 回退目标 | 仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245CA15B…F79175B2`，未改动） |
| 现象一 | 建好方案、往里挑了几个人，右侧名单还是把全部候选列着，选没选过完全分不清 |
| 修法一 | `FillWheelRows()` 加名册分支：选中方案且 `_wheelShowAll == false` 时按 `sc.Entries` 顺序用 `ResolveWheelEntry` 出一条名单，`return` 不再排序 |
| 修法二 | 名单页签行新增「全部候选 / 只看已选」chip（`listX + 194f, listTop - 28f, 104f, 26f`），点一下切视图；空方案提示「这个方案里还没选人，点「全部候选」去挑」 |
| 修法三 | `NewWheelScheme()`、点最左「全部角色」chip、点方案 chip 三处都复位 `_wheelShowAll = false`；在名册视图里点「角色 / 配置」页签也会跳去全量列表（`_wheelShowAll = true`） |
| 现象二 | 「配置」页签里会冒出赵活的配置，抽到也没用（主角只能站左侧） |
| 修法四 | 新增 `WheelBuildEligible(SavedBuild)`：`CharId == ArenaData.PlayerKey` 或名字为空的一律排除；`ResolveWheelEntry` 的 `b:` 分支、`RefreshWheelPool()`、`FillWheelRows()` 与 `buildCount` 全部过这道闸，老方案里存过的赵活配置项也会被自动跳过 |
| 说明 | 只改转盘界面的名单筛选与候选过滤；`wheel_schemes.txt`、`wheel_alias.txt`、抽人逻辑、存档格式都没动 |
| 验证 | `dotnet build -c Release -t:Rebuild` 0 警告 0 错误；tests/engine（size 4/8/16）failures=0 + ALL OK；tests/conditions 九组 ALL OK |

## 4.23.51 按钮文字不再被切掉（自适应字号 + 必要时换行）

| 项目 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.51.zip`（922096 字节，SHA256 `7079063A…DFC14BE2`，11 项，包内 rollback 仍是 4.23.39） |
| DLL | 1007616 字节，SHA256 `D0C90A23…93845B70`（含 "4.23.51"） |
| README.txt | 112810 字节，SHA256 `4CAD4BF4…D3943FEF`（三处一致） |
| 回退目标 | 仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245CA15B…F79175B2`，未改动） |
| 现象 | 界面字号调大、或者名字一长，部分按钮上就只剩半句话 |
| 原因 | 所有样式统一 `clipping = TextClipping.Clip`，按钮又是固定宽高，文字超宽就被硬切，既不缩字号也不换行 |
| 修法一 | 新增 `UiTheme.Btn(Rect, string)` / `UiTheme.Btn(Rect, string, GUIStyle)`；界面里 219 处 `GUI.Button(...)` 全部改走它，放得下时与原来完全一致 |
| 修法二 | 放不下先逐级缩小字号（`fsMin = Mathf.Max(9, Mathf.RoundToInt(fs0 * 0.6f))`），仍不行且按钮够高（`r.height >= fsMin * 2.15f + 2f`）就自动排成两行，最后才 `Ellipsize()` 截断加「…」 |
| 修法三 | 小队成员按钮的名字从 `Trim(..., 5)` 放宽到 `Trim(..., 8)`，剩下的交给自适应 |
| 说明 | 只改按钮怎么画：矩形尺寸、布局、交互逻辑都没动；新增 `_btnFit` 样式缓存随 `Build()` 一起清空；存档与配置格式无变化 |
| 验证 | `dotnet build -c Release -t:Rebuild` 0 警告 0 错误；tests/engine（size 4/8/16）failures=0 + ALL OK；tests/conditions 九组 ALL OK |

## 4.23.50 自定义配置名不再污染默认人物列表

| 项目 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.50.zip`（921165 字节，SHA256 `ABF1E00C…D0529448`，11 项，包内 rollback 仍是 4.23.39） |
| DLL | 1006592 字节，SHA256 `3CA68421…55E48C7F`（含 "4.23.50"） |
| README.txt | 111925 字节，SHA256 `EDC61493…3D20FE8F`（三处一致） |
| 回退目标 | 仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245CA15B…F79175B2`，未改动） |
| 现象 | 把某个人物「保存人物设置」另存为配置、名字改成「1」，之后从默认人物列表选同一个人物，界面上也显示成「1」 |
| 原因一 | `ArenaData.NewBuild()` 会按角色 Key 找同 Key 的已保存配置，把 `SavedBuild.Name` 回灌进 `FighterBuild.DisplayName`——默认人物也走这条路 |
| 原因二 | `ArenaData.CustomNameFor()` 是同一套「按角色 Key 取配置名」的逻辑，被 `ArenaUI.TournamentName()`（对阵图 / 队伍名单）和 `ArenaRuntime.NameOfBuild()`（名字栏、战报、统计）当兜底用 |
| 修法一 | 删掉 `NewBuild()` 里的回灌：默认人物只有 `CharId`，名字一律取角色本名 |
| 修法二 | 删掉 `CustomNameFor()`；`TournamentName()` 只返回 `c.Name`，`NameOfBuild()` 回退 `NameOf(CharId)` |
| 保留 | 自定义名字仍属于「保存下来的配置」这一条：`BuildFromSaved()` 照旧 `DisplayName = sb.Name`，从配置页签 / 转盘选中该配置时仍显示配置名 |
| 说明 | 只改名字来源：`saved_builds.txt` 无需迁移，之前被带偏的显示名立刻恢复；数值、存档格式、战斗逻辑均未动 |
| 验证 | `dotnet build -c Release -t:Rebuild` 0 警告 0 错误；tests/engine（size 4/8/16）failures=0 + ALL OK；tests/conditions 九组 ALL OK |

## 4.23.49 转盘配置只显示自定义名 + 转盘改名生效 + 抽签对小队模式生效

| 项目 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.49.zip`（921049 字节，SHA256 `04C2D4F5…99BAC02B`，11 项，包内 rollback 仍是 4.23.39） |
| DLL | 1007104 字节，SHA256 `EF3B6060…6811995A`（含 "4.23.49"） |
| README.txt | 110917 字节，SHA256 `9F5BE25E…69BCC342`（三处一致） |
| 回退目标 | 仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245CA15B…F79175B2`，未改动） |
| 现象一 | 转盘「配置」名单每行写成「角色名 · 配置名」，同一个人的配置要看两遍名字 |
| 现象二 | 在转盘里给某人起了显示名，界面照样显示原名 |
| 现象三 | 锦标赛小队模式下按「抽签」，队伍顺序原地不动 |
| 原因一 | `WheelBuildLabel()` 在没有自定义名时 `return 角色名 + " · " + 配置名` |
| 原因二 | `WheelLabelWithAlias()` 写好之后全仓零调用，显示处一律 `it.Label` |
| 原因三 | `RotateList()` 的守卫 `list.Count != expect` 直接 return —— 小队模式下 `TournamentSetupTeams` 长度对不上就整份跳过；另外 `ApplyLotteryPick()` 抽完不更新指针，圆心还指旧号位 |
| 修法一 | `WheelItem` 加 `Show` 字段 + `WheelBuildDisplay()`（DisplayName → 配置名 → 角色名）+ `WheelShown()`（Show 再叠别名）；名单 / 圆心 / 结果 / 提示统一走 `WheelShown()` |
| 修法二 | 抽签前先 `PadLotteryParallel(n)` 把四张并行表补齐裁平，再用 `order[]` + `ReorderList<T>()` 整体重建；`SyncSquadLeads()` 让「单人位」跟着队伍首名成员走（`FillTeamsRandom()` 收尾也调一次） |
| 修法三 | `LotteryLabel()` 小队分支改成「第 N 队（成员…）」；抽完 `_lotLastPick = 0` 且指针转到第 1 格；提示改成真实的「1 号对 2 号、3 号对 4 号」 |
| 顺带 | 「每队人数」显示从 `3 v 3` 改成 `3 人` |
| 说明 | 只改显示与抽签排序：抽到谁、队伍成员、战斗公式都没动；`Label` 保留原语义供 `WheelUsedSlot()` 匹配，避免「第 N 队」标记回归 |
| 验证 | `dotnet build -c Release -t:Rebuild` 0 警告 0 错误；tests/engine（size 4/8/16）failures=0 + ALL OK；tests/conditions 九组 ALL OK |


## 4.23.48 锦标赛玩法窗口文字不再被裁 + 移除场地 / 天候 + 修好输入法退格误删

| 项目 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.48.zip`（920022 字节，SHA256 `9D295202…6D8C7A6E`，11 项，包内 rollback 仍是 4.23.39） |
| DLL | `CricketArena.dll`（1005568 字节，SHA256 `E539A20B…B91380A62`） |
| 回退目标 | 仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245CA15B…F79175B2`，未改动） |
| 现象一 | 「锦标赛玩法」窗口里事件卡 / 赛后奖励的说明文字只显示半句（「…只影」「词条 /」被截断） |
| 原因一 | `PlayToggle` 把描述画在固定 `24f` 高的矩形里，且 `UiTheme.Hint` 不换行；字体放大后更明显 |
| 修法一 | 派生 `wordWrap` 的 `playhint` 样式，`CalcHeight` 先算每段描述高度，行高与窗口高都按字体缩放动态算（`ArenaUI.Play.cs` 重写） |
| 现象二 | 场地 / 天候功能不需要了 |
| 修法二 | 删掉 `ArenaRuntime.Field.cs` 整份（毒雾每回合掉血、轻功 / 暗器 / 伤害加成）、界面场地按钮、按轮次自动换场地、`ui.cfg` 的 `field` / `fieldrot`；事件卡只留禁招令 / 官府查械 / 满场观众 / 名医义诊 |
| 现象三 | 保存人物设置时，输入法删拼音字母会把已上屏的字一起删掉，退格也像删两个字 |
| 原因三 | `Update()` 里又手动 `Substring` 删了最后一个字符，`GUI.TextField` 自己已经处理过退格 → 双重删除 |
| 修法三 | 删掉手动退格；回车保存改成只在 `UnityEngine.Input.compositionString.Length == 0`（没有输入法候选）时才触发 |
| 说明 | 抽取 / 奖励 / 三局两胜 / 事件卡的判定逻辑没动；战斗公式与存档格式不变 |
| 验证 | `dotnet build -c Release -t:Rebuild` 0 警告 0 错误；`tests/engine` size 4/8/16 `failures=0` + ALL OK；`tests/conditions` 九组 ALL OK |

## 4.23.47 转盘绕圆心转 + 12 格减速旋转 + 整格高亮 + 圆心名牌

| 项目 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.47.zip`（921109 字节，SHA256 `6A7A9FCD…0E69C9`，11 项，包内 rollback 仍是 4.23.39） |
| DLL | `CricketArena.dll`（1009152 字节，SHA256 `BB1CDDBC…141AD475`） |
| 回退目标 | 仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245CA15B…F79175B2`，未改动） |
| 现象一 | 转盘不是绕自己的圆心转，整块盘绕着窗口里某个点公转 |
| 原因一 | 界面有全局 `GUI.matrix` 缩放，`GUIUtility.RotateAroundPivot` 按屏幕坐标旋转，传进去的圆心被多缩了一次 → 支点漂移 |
| 修法一 | 改成在当前坐标系里自己绕 `box.center` 旋转：`GUI.matrix = mat * T(pivot) * R(angle) * T(-pivot)`；转盘与抽签盘都改 |
| 现象二 | 转起来像一团抖动的条纹，看不出在转；落定后名字压线、溢出盘边 |
| 原因二 | 扇区数 = 人数（107 条 3.36°），60fps 每帧约 15° → 频闪 / 倒转；高亮只有 3° 细针；名字直接画在饼图上 |
| 修法二 | `WheelVisualSlices()` 视觉格最多 12；中奖者所在整格染暗红（`WheelHighlightSlice()`）；圆心浅色名牌 + 12 字截断（`WheelShortLabel()`）；3 圈 / 2.8 秒、ease-out 二次；指针下移 22px 贴盘沿 |
| 修法三 | 移除「随机大乱斗」按钮（`RandomBrawl()` / `BrawlBuild()` 一并删掉），一键布置只留「镜像对打」 |
| 说明 | 抽取逻辑（先随机定中奖者再反推角度）、方案、改名、写入第 N 位 / 第 N 队都没动 |
| 验证 | `dotnet build -c Release -t:Rebuild` 0 警告 0 错误；`tests/engine` size 4/8/16 `failures=0` + ALL OK；`tests/conditions` 九组 ALL OK；另用 numpy + PIL 离线复刻贴图核对 12 格与高亮位置 |

## 4.23.46 锦标赛：轮次场地 + 事件卡 + 赛后奖励 + 冠军墙 + 决赛三局两胜 + 抽签

| 项 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.46.zip`（920812 字节，SHA256 `7F82F7F4…16B90605`，11 项，包内 rollback 仍是 4.23.39 稳定版） |
| DLL | `CricketArena.dll`（1009664 字节，SHA256 `B8348632…00B416`） |
| README.txt | 107601 字节，SHA256 `C8A89310…5622F2E`（工作区 / release / 游戏三处一致） |
| 回退目标 | 仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245CA15B…F79175B2`，未改动） |
| 新增 | `ArenaRuntime.Play.cs`：事件卡 `ArenaEventKind`、奖励 `ArenaReward`、冠军墙 `champions.txt`、`TournamentBoTarget()`、`ApplyLotteryOrder()`；新 UI `ArenaUI.Play.cs` / `ArenaUI.Honor.cs` / `ArenaUI.Lottery.cs` |
| 轮次场地 | `RotationFieldFor()`：16 强毒雾 / 8 强泥地 / 4 强夜战 / 决赛擂台；`PrepareMatchModifiers()` 在 `BeginTournamentMatch()` 里套用，`ReportTournamentResult()` 里 `ClearMatchModifiers()` 还原 |
| 事件卡 | 每场抽一张（避开上一张）：暴雨 / 夜袭 / 毒雾 / 擂台大会 / 禁绝招 / 禁暗器 / 禁嘴攻 / 官府查械 / 满场观众 / 名医义诊；禁招类走 `ApplyExtraRule` 临时加 `ArenaRuleFlags`，数值类走 `ApplyEventStats` |
| 赛后奖励 | `BuildRewards()` 给胜方最多 3 张（武学 / 装备 / 词条 / 助战，整队生效）+ 败方安慰；`RewardPending` 期间 `TDeadline` 推到 9999 秒不自动开打，`CloseReward()` 再给 3 秒 |
| 冠军墙 | `WriteChampionHonor()` 读 `Bracket.FormatLabel/Size/SquadSize/TeamName(Champion)/RecordText(Champion)` 写 `Plugin.DataDir/champions.txt`（制表符分隔），设置里「荣誉室」按时间倒序看 |
| 决赛三局两胜 | `IsFinalMatch()` = `Bracket == 2` 或 `Bracket == 0 && Round >= WbRounds - 1`；瑞士 / 循环 / 小组赛阶段恒为 1 局；计数沿用 `TMatchLeftWins/TMatchRightWins` |
| 抽签 | 自绘 384px 饼图 + 指针，2.4 秒 ease-out；落定 `ApplyLotteryOrder()` 旋转四条队伍列表（角色 / 队名 / build / 小队成员），1 号种子在最前 |
| 说明 | 五件都只影响赛程：不改存档格式、不动战斗公式；场地与事件卡在 `Compute` 之后、`SetStat` 之前改本场数值，打完还原 |
| 验证 | `-t:Rebuild` 0 警告 0 错误；`tests/engine` size 4/8/16 `failures=0` + `ALL OK`；`tests/conditions` 九组 `ALL OK` |
## 4.23.45 场地 / 天候 + 随机大乱斗 + 镜像对打 + 只准捅人

| 项 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.45.zip`（912215 字节，SHA256 `4EEC224B…BD274E`，11 项，包内 rollback 仍是 4.23.39 稳定版） |
| DLL | `CricketArena.dll`（990208 字节，SHA256 `FAAC4ACB…FB319DAB`） |
| 回退目标 | 仍是 4.23.39（`release\rollback\CricketArena.dll` = 965632 字节，`245CA15B…F79175B2`，未改动） |
| 场地 / 天候 | 新增 `ArenaRuntime.Field.cs`：`ArenaFieldKind { None, Poison, Mud, Night, Ring }`；`ApplyFieldStats()` 在本场 `Compute` 之后、`SetStat` 之前改数值；`SetField()` 把 `field=` 写进 `ui.cfg`，下次启动沿用 |
| 四种场地 | 毒雾 = `TickFieldRound()` 每回合双方各掉 `Max(3, 1% 最大血量)`；泥地 = 双方轻功 -15；夜战 = 双方暗器 +10、`WeaponHitAddition` -10；擂台 = 攻 / 暗器 +20%（取 `DerivedOf` 的 0 / 4 项，绝招跟着吃 `AttackDamageAddition`） |
| 随机大乱斗 | 「玩法与规则」里一键让双方角色、数值、武学、天赋、装备、词条、助战全随机（`BrawlBuild` + `ArenaData.NewBuild`），直接开战 |
| 镜像对打 | 把一侧整套 `FighterBuild` 用 `Clone()` 复制到另一侧；赵活只能站左侧，所以左侧是赵活时改成反向复制到左侧 |
| 规则扩容 | 新增 `ArenaRuleFlags.OnlyAttack`（只准捅人 = 裸拳局），与 `OnlyTalk` 互斥；`IsActionBanned()` 里它与单项禁令叠加判断 |
| 说明 | 场地只改这一场算出来的数值，不动原版公式，也不改人物存档里的数值；毒雾在每回合开头结算，不干扰暂停与回合上限 |
| 验证 | `dotnet build -c Release -t:Rebuild` 0 警告 0 错误；`tests/engine` 4/8/16 `failures=0` + `ALL OK`；`tests/conditions` 九组 `ALL OK` |

## 4.23.44 小队模式「队内随机排列」

| 项 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.44.zip`（910190 字节，SHA256 `1A87C97F…2E29C02C`，11 项，包内 rollback 仍是 4.23.39 稳定版） |
| DLL | `CricketArena.dll`（985600 字节，SHA256 `19DBF69B…45D741A4`） |
| 回退目标 | 仍是 4.23.39（`release\rollback\CricketArena.dll` = 965632 字节，`245CA15B…F79175B2`，未改动） |
| 新增 | 锦标赛设置 → 小队模式下，「随机填充」右边多一个「队内随机排列」按钮 → `ArenaRuntime.ShuffleSquadOrder()`：每支队伍各自做一遍 Fisher-Yates（`for (i = count-1; i > 0; i--) swap(i, Random.Range(0, i+1))`） |
| 说明 | 只换队内出场顺序，队员不换队、不增减；第 1 位就是连战首发；单挑模式（每队 1 人）不显示按钮；结果写进状态栏「队内出场顺序已随机打乱（N 队）」，每队不足 2 人时提示「每队至少要有 2 个人」；想手动微调仍用每队右边的「排序」 |
| 验证 | `dotnet build -c Release` 0 警告 0 错误；`tests/engine` 4/8/16 `failures=0` + `ALL OK`；`tests/conditions` 九组 `ALL OK` |

## 4.23.43 转盘动画修好 + 方案名和人物名都能自己起

| 项 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.43.zip`（909655 字节，SHA256 `D8629CF6…A49A639F`，11 项，包内 rollback 仍是 4.23.39 稳定版） |
| DLL | `CricketArena.dll`（985088 字节，SHA256 `7E29735A…7943AD6C`） |
| 回退目标 | 仍是 4.23.39（`release\rollback\CricketArena.dll` = 965632 字节，`245CA15B…F79175B2`，未改动） |
| 现象 | 人一多（100+）整张饼几乎同一个颜色，转起来看不出在转；抽完中心文字与名单高亮立刻被清掉，看不到抽到谁；方案超过 5 个点不到；方案名只能叫「方案N」 |
| 修法一 | 饼图不再按人数关掉交替色与分隔线：所有人数都深浅交替 + 画分隔线；落定后中奖那一扇单独染暗红（`pickCol` 168,66,42），指针指着它 |
| 修法二 | 新增 `_wheelLastPick` 记住上一次结果（只在 `RefreshWheelPool` 时清），中心文字与名单高亮都读它，转完一直看得到抽到谁 |
| 修法三 | 窗口 900x700 → 900x760（`Mathf.Min(760f, vh - 24f)`），圆盘 `side = Min(340, height - 330)`，名单起点下移，圆盘 / 名单 / 按钮不再互相压住；方案 chip 改成每页 4 个 + `<` `>` 翻页 |
| 新增一 | 方案改名：选中方案后「方案名」框里改，点「改名」（最长 12 字，重名自动补编号，写回 `wheel_schemes.txt`） |
| 新增二 | 人物显示名：名单每行「改名」→ 起外号 → 「确定」/`还原`，存 `BepInEx\plugins\CricketArena\wheel_alias.txt`（每行 `条目<TAB>别名`，条目仍是 `c:角色key` / `b:配置名`）；只改转盘上的显示，不影响抽到谁、不影响方案与存档 |
| 说明 | 「清空本队」同时把 `TournamentSetupBuilds[队]` 置空，不会再把旧的整套配置留在队里；转盘仍然只决定谁上场 |
| 验证 | `dotnet build -c Release` 0 警告 0 错误；`tests/engine` 4/8/16 `failures=0` + `ALL OK`；`tests/conditions` 九组 `ALL OK` |

## 4.23.42 转盘支持锦标赛小队模式

| 项 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.42.zip`（908107 字节，SHA256 `903B7611…A0D6B0C8`，11 项，包内 rollback 仍是 4.23.39 稳定版） |
| DLL | 981504 字节，SHA256 `4A89B903…39521225`（dist / release / 游戏插件三处一致） |
| 回退目标 | 仍是 4.23.39（`release\rollback\CricketArena.dll` 未改动） |
| 问题 | 小队模式（每队 2~5 人）下转盘抽中的人只写进「第 N 位」那一个角色，队伍的其它成员位用不到转盘 |
| 修法一 | 小队模式下抽中的人改成「队员」：`ApplyWheelPick` 走 `WheelTeamWithRoom`，从目标队开始找第一支没满的队伍，`TournamentSetupTeams[team].Add(...)` 追加，抽满一队自动顺延下一队 |
| 修法二 | 顶部目标位改成「第 N 队（x / 每队人数）」，新增「清空本队」按钮（`ClearWheelTeam`）一键清空当前队伍重抽 |
| 修法三 | `WheelUsedSlot` 小队模式下先扫各队成员，名单右侧标记由「第 N 位」变成「第 N 队」 |
| 说明 | 抽中仍只决定谁上场，不动数值 / 词条 / 助战；「配置」页签的整套设置照旧带进队伍；单挑模式（每队 1 人）行为完全不变 |
| 验证 | build 0 警告 0 错误；`tests/engine`（4/8/16）`failures=0`、`tests/conditions` 九组 `ALL OK`；小队转盘待实机确认 |

## 4.23.41 转盘抽人：修好旋转 + 可存方案 + 可抽自定义人物

| 项 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.41.zip`（907014 字节，SHA256 `B01CC62D…414143AA`，11 项，包内 rollback 仍是 4.23.39 稳定版） |
| DLL | 979968 字节，SHA256 `1C641AB8…0F388B4B`（dist / release / 游戏插件三处一致） |
| 回退目标 | 仍是 4.23.39（`release\rollback\CricketArena.dll` 未改动） |
| 现象 | 转盘一转，整张方形贴图跟着转，像一块斜着的黑方块压在窗口上，标题和按钮被挡住；而且只能在全部默认角色里抽 |
| 原因一 | 饼图圆外像素被填成不透明底色（alpha 255），旋转的是整张方图，方图四角就压到界面上 |
| 原因二 | 候选池写死「全部默认形态角色」，没有方案概念，也没法用「保存的人物设置」 |
| 修法一 | 圆外改成 alpha 0（`dist > half - 1f` 写透明），窗口里那层深色底也去掉，只剩圆盘在转；扇形超过 16 片改用近似色，避免 100 多片细碎扇形看着像万花筒 |
| 修法二 | 新增「方案」：`BepInEx\plugins\CricketArena\wheel_schemes.txt` 每行一个方案，条目 `c:<角色 key>` / `b:<配置名>`；顶部一排 chip 切换，新建 / 保存 / 删除 |
| 修法三 | 右侧名单分「角色 / 配置」两个页签，配置页列「保存的人物设置」，抽中时 `BuildFromSaved` 把整套配置带进赛程；方案里逐行「加入 / 移出」挑人 |
| 说明 | 抽中仍写进「填入第 N 位」并自动跳到下一位；点名的人不在方案里会提示先加入；转盘只决定谁上场，不改数值 / 词条 / 助战 |
| 验证 | build 0 警告 0 错误；`tests/engine`（4/8/16）`failures=0`、`tests/conditions` 九组 `ALL OK`；旋转观感待实机确认 |
## 4.23.40 限时决胜 + 锦标赛转盘抽人

| 项 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.40.zip`（903974 字节，`45F74123…4A4E87F1`，11 项，包内 rollback 仍是 4.23.39） |
| DLL | 973312 字节，`093E9D2E…C37482A` |
| 回退目标 | 仍是 4.23.39（`release\rollback\CricketArena.dll` = 965632 字节 `245CA15B…F79175B2`，未改动） |
| 限时决胜 | 规则面板新增「回合上限」：不限 / 30 / 50 / 100 回合（`ui.cfg` 的 `roundlimit=`）；打到上限还没人倒下就按剩余血量百分比判胜 |
| 判胜规则 | 百分比高者胜；百分比相同比剩余血量；再相同判我方胜。输的一方走 `ModifyHealth` 正常战死结算，所以连战 / 锦标赛的血量与气力继承逻辑不变 |
| 转盘抽人 | 锦标赛设置右上新增「转盘抽人」：转盘在全部默认形态角色里抽，抽中直接写进赛程第 N 位，抽完自动跳下一位；可点 − / + 指定位置，也可点名单「抽他」点名 |
| 转盘实现 | 程序生成饼图纹理 + `GUIUtility.RotateAroundPivot` 旋转；先定中奖者再反推角度，停下时一定指着中奖者 |
| 说明 | 转盘只决定谁上场，不改数值 / 词条 / 助战；关窗口不改变任何东西。回合上限只在真正打的时候计数（暂停、查看不算） |
| 验证 | build 0 警告 0 错误；tests/engine（4/8/16 failures=0）、tests/conditions 全 ALL OK |

## 4.23.39 正式稳定版（2026-11-25 晋升）

| 项 | 内容 |
| --- | --- |
| 稳定包 | `CricketArena_4.23.39_stable.zip`（899786 字节，`EA826F43…C621DFA9`；包内 rollback 已是 4.23.39，回退目标就是本版） |
| 开发包 | `CricketArena_4.23.39.zip`（899786 字节，同哈希，与稳定包内容一致） |
| 上架包 | `CricketArena_4.23.39_上架版.zip`（427180 字节，`E45ECAE7…0028FF93`，只含 `BepInEx/plugins/CricketArena/CricketArena.dll`） |
| 分享包 | `CricketArena_4.23.39_分享版.zip`（454637 字节，`6B2720B8…71A68496`，`更新内容.txt` 补了 4.23.33~4.23.39 的要点） |
| 回退目标 | `release\rollback\CricketArena.dll` = 965632 字节 `245CA15B…F79175B2`（与当前 DLL 相同）；`rollback.ps1` 文字 `=== 回退到 v4.23.39 稳定版 ===` |
| 旧稳定版 | 4.23.32 的 rollback DLL 已备份到 `release\_stable_backup_4.23.32\`（953856 字节，`665B9CB8…D6E61FCD`） |
| 说明 | 功能上没有新增改动，就是把 4.23.32~4.23.39 累积的内容晋升为稳定版 |
| 验证 | build 0 警告 0 错误；tests/engine（4/8/16 failures=0）、tests/conditions 全 ALL OK |


## 4.23.39 「防御」拆成「防御加成」与「防御总值」

| 项 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.39.zip`（894232 字节，`0C371821…40AE0DE1`） |
| DLL | 965632 字节，`245CA15B…F79175B2` |
| 回退目标 | 仍是 4.23.32（`release\rollback\CricketArena.dll` 未动） |
| 现象 | 人物数值栏里有两个「防御」，分不清哪个是哪个 |
| 原因 | 一个是数值列表里直接加到防御上的固定值（`CombatStat.Defence`），另一个是原版面板的防御总值，两边都叫「防御」 |
| 改动一 | 数值列表里的改叫「防御加成」（选人界面、战斗中调整、对战资料同步） |
| 改动二 | 决斗数值里的改叫「防御总值」（属性栏、六维图） |
| 关系 | 防御总值 = 体力、拳掌换算的备揍防御 + 防御加成（含装备 / 武学 / 技能那一份） |
| 说明 | 只改名称，公式与数值不变；六维图底部加了一行说明 |
| 验证 | build 0 警告 0 错误；tests/engine（4/8/16 failures=0）、tests/conditions 全 ALL OK |


## 4.23.38 把「天赋」统一改称「技能」

| 项 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.38.zip`（893976 字节，`68FCC334…650342F5`） |
| DLL | 965632 字节，`1AD86D02…9913C0E3` |
| 回退目标 | 仍是 4.23.32（`release\rollback\CricketArena.dll` 未动） |
| 改动 | 选人界面、战斗中调整、六维图、界面设置里的「天赋」全部改叫「技能」 |
| 范围 | 页签、计数（技能 N/M 项）、行文本（技能 +N）、上限、对战资料标题、状态提示、日志 |
| 不变 | 数据结构、存档、生效逻辑；技能加成仍单独显示、不写进自身数值 |
| 验证 | build 0 警告 0 错误；tests/engine（4/8/16 failures=0）、tests/conditions 全 ALL OK |

## 4.23.37 六维图修正 + 天赋被动计入面板

## 4.23.37 六维图修正 + 天赋被动计入面板

| 项目 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.37.zip`（893610 字节，SHA256 `1452FE5C…2415C531`，11 项） |
| DLL | 965120 字节，SHA256 `524AE675…4C3A39CB` |
| 回退目标 | 仍是 4.23.32（`release\rollback\CricketArena.dll` 未改动，953856 字节） |
| 六维图 | 补上「毒药 / 麻痹」两项；修正多边形上下画反（Unity 纹理第 0 行在底部，改成 `(size - 1 - y) * size + x` 后不再镜像）；图表改成正方形绘制，不再被窗口拉伸 |
| 天赋投影 | 新增 `ArenaData.Talent.cs`：按 `InitSkill` 的顺序（Priority 升序）把 `B_Stat_001 / B_Stat_012 / B_Stat_026` 三个脚本的加成在影子数组上重算，得到「面板口径」的 19 项 + 9 项扩展（伤害 / 骰 / 倍率 / 毒麻） |
| 显示 | 数值栏 19 项全部改读投影值，天赋那部分用「天赋 +N」标出；决斗六项（攻击 / 防御 / 绝招 / 爆发 / 暗器威力 / 暗器爆发）也带上天赋的伤害 / 骰 / 倍率 |
| 战斗内 | 「数值」页的当前值 + 传值都含天赋；`SetLiveOverride` 存的是「总量 − 武学 − 装备 − 天赋」 |
| 说明 | 天赋只参与显示，不写回 `CombatStat`（战斗里 `AddTalents` 会自己加一遍，写回就重复）；天赋效果资产找不到时按原版规则视为无加成，并只 Warning 一次 |
| 验证 | build 0 警告 0 错误；`tests/engine`（4/8/16）与 `tests/conditions`（九组）全 ALL OK |

## 4.23.36 属性栏排版重做 + 毒药 / 麻痹

| 项目 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.36.zip`（891186 字节，SHA256 `EA790880…D10B5981`，11 项） |
| DLL | 960512 字节，SHA256 `786A3444…F365F0` |
| 回退目标 | 仍是 4.23.32（`release\rollback\CricketArena.dll` 未改动，953856 字节） |
| 排版 | 属性栏改成按字号自适应的两列：左列自身六维＋心相阴阳，右列心性＋抗性＋毒麻＋决斗计数；行高 = `max(20, Label.fontSize + 5)`，字号调大也不截断 |
| 新增 | 「抗毒 / 抗麻」下面新增一行「毒药 / 麻痹」（`Preview.Poison / Para`） |
| 口径 | 毒药 = `CombatStat.WeaponPoisonValue + ArenaData.LastWeaponPoisonAddition`，麻痹同理；和 `CombatStatController.SetStat` 里 `基础值 + Addition` 的组合一致 |
| 决斗数值 | 攻击 / 防御 / 绝招、爆发 / 暗器威力 / 暗器爆发 拆成两行，不再顶到属性框下边缘 |
| 说明 | 只做展示，不改战斗计算；每次预览重算都会重跑同一套管线 |
| 验证 | build 0 警告 0 错误；`tests/engine`（4/8/16）与 `tests/conditions`（九组）全 ALL OK |

## 4.23.35 选人界面显示攻击 / 防御 / 绝招 / 爆发 / 暗器威力 / 暗器爆发

| 项目 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.35.zip`（890806 字节，SHA256 `1EB54BEB…746A0AC`，11 项） |
| DLL | 960512 字节，SHA256 `2CDFD707…825E95` |
| 回退目标 | 仍是 4.23.32（`release\rollback\CricketArena.dll` 未改动，953856 字节） |
| 界面一 | 选人界面每个数值卡片底部多一行「决斗数值」：攻击、防御、绝招、爆发、暗器威力、暗器爆发 |
| 界面二 | 六维图窗口右侧同步列出这六项 |
| 换算 | 直接调游戏自己的 `CombatStatConvertData`（`CombatActionController` 的私有序列化字段，反射取一次后缓存），与原版属性面板同一套曲线，不是估算 |
| 联动 | 每次重算都重跑这套公式，所以数值页改任何一项、换装备、加武学、加天赋，六项都会立刻跟着变 |
| 口径 | 攻击 = 捅人伤害补正 + 转换(内力, 刀剑, 拳掌)；防御 = 备揍防御(体力, 拳掌) + 防御补正 + 防御；绝招 = 捅人伤害补正 + 转换(六维) × 绝招补正倍率；爆发 = 捅人骰子数；暗器威力 = 暗器伤害补正 + 转换(暗器)；暗器爆发 = 转换(暗器骰) + 暗器骰子数 |
| 说明 | 只做展示，不改战斗计算；战斗中改数值仍走原来的生效逻辑（`ApplyLiveOverrides`） |
| 验证 | build 0 警告 0 错误；`tests/engine`（4/8/16）与 `tests/conditions`（九组）全 ALL OK |

## 4.23.34 原版暂停时自动战斗也跟着停 + 选人界面六维图

| 项目 | 内容 |
| --- | --- |
| 交付包 | `CricketArena_4.23.34.zip`（889537 字节，SHA256 `D89966B1…14A1492`，11 项） |
| DLL | 958464 字节，SHA256 `E9AA60E5…B1E8DF32` |
| 回退目标 | 仍是 4.23.32（`release\rollback\CricketArena.dll` 未改动，953856 字节） |
| 现象 | 原版开着属性面板 / 暂停菜单时，MOD 的自动战斗照样往下打 |
| 原因 | 原版暂停就是把 `Time.timeScale` 设成 0（`CombatManager.ShowCharacterPanel` / `OnPanelOpen`），MOD 的看门狗把 ts=0 当成「卡死」，1.5 秒后强行恢复倍速 |
| 修法一 | ts=0 一律不抢、不再自动恢复；关掉面板后游戏自己恢复倍速，MOD 只把超过设定值的部分当帧压回 |
| 修法二 | 自动喂输入的三条来源（协程包装 / 1.2 秒兜底 / 全自动 0.6 秒）都加「游戏真的在走」（`TempoRunning`）判断，暂停期间不攒输入 |
| 修法三 | 新增 `VanillaPaused`（判定原版是否在暂停）供界面与日志使用 |
| 界面 | 选人界面左右数值卡片右上角新增「六维图」按钮：雷达图（体力 / 内力 / 轻功 / 刀剑 / 拳掌 / 暗器，按 0～100 缩放，口径同原版属性面板）+ 右侧 20 项数值，可切换左侧 / 右侧 |
| 说明 | 六维图只是展示，不参与任何计算；数值页加减、装备与武学的叠加规则都没动 |
| 验证 | build 0 警告 0 错误；`tests/engine`（4/8/16）与 `tests/conditions`（九组）全 ALL OK |

## 4.23.33 选人界面数值标签改得更直白

| 项目 | 内容 |
|---|---|
| 交付包 | `CricketArena_4.23.33.zip`（886691 字节，SHA256 `BDBDEBD2…DFCF9BB8`，11 项，包内 rollback 仍是 4.23.32） |
| DLL | 953856 字节，SHA256 `AB3E53CB…D2B9DC2564` |
| 回退目标 | 仍是 4.23.32（`release\rollback\CricketArena.dll` = 953856 字节 `665B9CB8…D6E61FCD`，未改动） |
| 现象 | 最大生命原来叫「体力」，而「體魄」是另一个属性、也靠近「体力」的说法，容易看混 |
| 改法一 | 选人界面「体力」→「血量」、「体魄」→「体力」：属性条、属性状态行、数值页、让分按钮一起换 |
| 改法二 | 战斗里「战斗调整 → 数值」页用的是同一份 `StatRows`，自动跟着换，无需另外改 |
| 改法三 | 只改显示文字：`ArenaData.Compute` 里解析装备 / 秘笈 / 词条的关键词表（「体力」「体魄」）保持原样，导入数据不受影响；覆盖键 `hp / str …` 不变，旧存档不用重存 |
| 说明 | 数值作用没有任何改动：血量只决定能扛多少；「体力（原体魄）」+ 拳掌经转换曲线得防御，也进绝招基数 |
| 验证 | build 0 警告 0 错误；`tests\engine` size 4 / 8 / 16 `failures=0`、`tests\conditions` 全 `ALL OK` |

## 4.23.32 正式稳定版（2026-11-24 晋升）

| 项目 | 内容 |
|---|---|
| 稳定包 | `CricketArena_4.23.32_stable.zip`（886347 字节，SHA256 `D41319FC…DEE00A12`，11 项） |
| 开发包 | `CricketArena_4.23.32.zip`（同哈希：两包内容完全一致，包内 rollback 也已是 4.23.32） |
| 上架包 | `CricketArena_4.23.32_上架版.zip`（421635 字节，SHA256 `C7A88FB7…6FBD2DC4`；只含 `BepInEx/plugins/CricketArena/CricketArena.dll`，无说明文件） |
| 分享包 | `CricketArena_4.23.32_分享版.zip`（448674 字节，SHA256 `577C3874…C92927F2`；`更新内容.txt` 里补了 4.23.19~4.23.32 的更新要点） |
| 回退目标 | 已是 **4.23.32**：`release\rollback\CricketArena.dll` = 本版 DLL（953856 字节，`665B9CB8…D6E61FCD`），`rollback.ps1` 顶部 `=== 回退到 v4.23.32 稳定版 ===` |
| 旧稳定版 | 4.23.18 的 DLL 备份在 `release\_stable_backup_4.23.18\CricketArena.dll`（941568 字节，`B12BFA17…297406F7`）；`CricketArena_4.23.18_stable.zip` / `_上架版` / `_分享版` 都保留未删 |
| 说明 | 晋升只改版本与打包，不改功能：4.23.32 的功能就是下一条目（负加成显示 + 简体界面归一）。回退目标语义与 4.23.18 晋升时一致 —— rollback 就是当前稳定版本身 |
| 验证 | build 0 警告 0 错误；`tests\engine`（4 / 8 / 16）、`tests\conditions`（七组）全 `ALL OK`；实机已装 4.23.32 |

## 4.23.32 负加成显示 + 简体界面不再漏繁体字

| 项目 | 内容 |
|---|---|
| 交付包 | `CricketArena_4.23.32.zip`（882782 字节，SHA256 `59D2F45A…7207B72B`） |
| DLL | 953856 字节，SHA256 `665B9CB8…D6E61FCD` |
| 回退目标 | 已成 4.23.32（见上一条「正式稳定版」；4.23.18 的 rollback DLL 备份在 `release\_stable_backup_4.23.18\`） |
| 现象一 | 数值页出现「性情 20（含武学 +-30）」：武学 / 装备是减项时拼出了「+-30」 |
| 现象二 | 简体模式下界面里仍偶尔冒出「刀劍 / 體魄 / 內力」这类繁体字 |
| 原因一 | `ArenaUI.DrawStatList` 与 `ArenaUI.Live.DrawLiveStatTab` 都用 `"武学 +" + 数值` 拼字符串，负数就变成「+-30」 |
| 原因二 | `Zh.Table` 直接返回本地化表原文；原版 Lean 表里没翻译的条目会沿用源语言（繁体）原文，所以「查简体表（ChineseSimplified）」也可能拿到繁体字 |
| 修法一 | 新增 `Zh.Sign(int)`（正负输出 `+30` / `-30`），两处数值行改用它，分隔符换成全角空格：改过的行写「已改：自身 20　武学 -30」，没改的写「含武学 -30／装备 +8」 |
| 修法二 | `Zh.Table` 新增 `ToLanguage(language, text)`：简体方向走 `ToSimplifiedRaw`（含合并字补转）、繁体方向走 `UiLang.ToTraditional`；台词 / 词条 / 装备效果 / 秘笈效果 / 状态等级文字都走同一条表读取路径，一并修好 |
| 修法三 | `ArenaData.Loc` 的「官方表」分支再按当前模式归一一次（`Zh.Wrap(Zh.Dlg(official))`）兜底 |
| 兼容 | 繁体模式不受影响（仍显示原汁原味的繁体原文）；数值 / 装备 / 武学叠加、词条、助战、战报、静音等行为均未改动 |
| 验证 | build 0 警告 0 错误；`tests\engine`（4 / 8 / 16）、`tests\conditions`（九组）全 `ALL OK`；已装机 |

## 4.23.31 武学（秘笈）效果不再被数值列表覆盖

| 项目 | 内容 |
|---|---|
| 交付包 | `CricketArena_4.23.31.zip`（882380 字节，SHA256 `65AF8279…632F1F43`） |
| DLL | 953856 字节，SHA256 `DBCCE937…64070FA7` |
| 回退目标 | 仍是 4.23.18（`release\rollback\CricketArena.dll` 未改动） |
| 现象 | 数值页改体魄 / 血量后武学（秘笈）那一份被整值覆盖：自带 60 + 秘笈 20 = 80，数值页写到 80 之后这 80 里含秘笈 20，点掉 / 换掉秘笈还是 80 |
| 原因 | `ArenaData.Compute` 里 `ApplyOverrides` 在叠装备 / 武学之后整值覆盖，`build.Overrides` 只有一个总值，分不清哪一份是武学 |
| 设计 | 三层分解「自身 + 武学 + 装备 = 总量」：`build.Overrides` 只存自身数值，武学与装备各自单独度量成 19 项数组后叠回去 |
| 修法一 | Compute 里在 `ApplyBooks` 之前先算一遍「只算武学、不算装备」的基线（`bookBase` + `_setPlayerStat` 反射调用），再和最终值相减得到 `LastBookEffect`；try 内取（`baseScratch` / `bookBase` 在 finally 就销毁）；非赵活把血量 / 气力两项归零，免得和 `RestoreBaseMinimum` 打架 |
| 修法二 | 数值页仍显示总量：改过的行写「已改：自身 X ＋武学 B ＋装备 Y」、没改的写「含武学 +B／装备 +Y」（0 的那份不显示）；`Delta` 起点改成 `baseValue - BookValue - EquipValue`；`Equalize`（让分）按总量对齐后两侧各减自己的武学 + 装备 |
| 修法三 | 战斗中改数值（`SetLiveOverride`）存 `value - LiveBookEffect - LiveEquipEffect`；`ApplyLiveOverrides` 逐项按「自身底值 / 覆盖 + 武学 + 装备」重建（`WriteDeltaStat` 会夹住当前血量与气力） |
| 兼容 | 4.23.30 的装备行为不变；旧存档位 / 词条预设里的数值仍按「自身值」读入（总量 = 旧值 + 武学 + 装备） |
| 验证 | build 0 警告 0 错误；`tests\engine`（4 / 8 / 16）、`tests\conditions`（九组）全 `ALL OK`；已装机 |

## 4.23.30 装备效果不再被数值列表覆盖

| 项目 | 内容 |
|---|---|
| 交付包 | `CricketArena_4.23.30.zip`（881738 字节，SHA256 `65F51F24…8D0D42BF`） |
| DLL | 952320 字节，SHA256 `5424C71E…6B9DA77F` |
| 回退目标 | 仍是 4.23.18（`release\rollback\CricketArena.dll` 未改动） |
| 现象 | 数值页改血量 / 气力后装备那一份被整值覆盖：自带 600 + 防具 200 = 800，数值改成 600 之后这 600 里含装备 200，脱掉 / 换掉防具还是 600 |
| 原因 | `ArenaData.Compute` 末尾先叠装备再 `ApplyOverrides` 整值覆盖，`build.Overrides` 存的是「总量」 |
| 修法一 | `build.Overrides` 语义改为「人物自身的数值」：Compute 里先 `ReadDeltaStats` 拍自身底值、再 `ApplyOverrides`，然后叠装备 delta / declared，结束记 `LastOwnStats` 与 `LastEquipEffect`（19 项，顺序同 `EquipDeltaNames`） |
| 修法二 | 数值页仍显示总量：改过的行写「已改：自身 X ＋装备 Y」、没改的写「含装备 +Y」；`Delta` 以 总量 − 装备 为起点；`Equalize`（让分）按总量对齐后两侧各减自己的装备那份；重置按钮改用 `ovKey` |
| 修法三 | 战斗中改数值（`SetLiveOverride` / `ApplyLiveOverrides`）同样按 自身 + 装备 逐项重建（`WriteDeltaStat` 会夹住当前血量与气力，改上限不会突然满血）；覆盖了血量又带装备时补满血量，避免开局残血 |
| 兼容 | 存档位 / 词条预设 / `stats_left.txt` / `stats_right.txt` 里的数值按新语义（自身数值）读取 |
| 验证 | build 0 警告 0 错误；`tests\engine`（4 / 8 / 16）、`tests\conditions`（九组）全 `ALL OK`；已装机 |

## 4.23.29 简体模式下「於」显示成「于」

| 项目 | 内容 |
|---|---|
| 交付包 | `CricketArena_4.23.29.zip`（879840 字节，SHA256 `540C9CDB…F1D95A12`） |
| DLL | 949248 字节，SHA256 `6A425889…C2EE29E91E` |
| 回退目标 | 仍是 4.23.18（`release\rollback\CricketArena.dll` 未改动） |
| 现象 | 简体中文模式下战斗嘴攻台词偶尔出现繁体的「於」（「藏木於林」「必败於我手」「至於」「於瞬息之间」…）；顺带「麼→麽」（「这麽」「甚麽」）也漏 |
| 定位 | 内置台词表存的是官方 zh-tw 原文，简体模式靠 `LCMapStringEx(zh-CN, LCMAP_SIMPLIFIED_CHINESE)` 转；Windows 这张表只转字形不同的字（關→关），凡是「一个简体字对应多个繁体字」的合并字（於/于、後/后、屍/尸、摺/折、癒/愈、夥/伙、麼/麽）它一律不动，于是简体模式原样漏出来 |
| 修法 | `Zh.FixSimplified` 补一张繁→简合并表（21 组：於→于、後→后、屍→尸、摺→折、癒→愈、夥→伙、麽→么、牠→它、鬪/鬭→斗、峯→峰、羣→群、牀→床、擡→抬、眞→真、敎→教、竝→并、臢→臜、鐧→锏、祂→他、祢→你），只走繁→简方向，不会改坏简体的「干 / 后 / 折」；「乾」故意不收（乾坤保持原样），「幺麽」保留 |
| 收口 | `Zh.S` / `Zh.Key` 里各自那份 LCMap 副本删掉，统一调 `ToSimplifiedRaw`，界面文字 / 名字匹配 / 台词与内置台词表四条路都过同一张表 |
| 繁体模式 | 完全不受影响，仍是官方繁体原文 |
| 验证 | build 0 警告 0 错误；`tests\engine`（4 / 8 / 16）、`tests\conditions`（九组）全 `ALL OK`；已装机 |


## 4.23.28 战斗音乐静音 + 战斗中调整（助战 / 数值）

| 项目 | 内容 |
|---|---|
| 交付包 | `CricketArena_4.23.28.zip`（879025 字节，SHA256 `BFE97DFE…F5210E95`） |
| DLL | 949248 字节，SHA256 `33DC092D…D3E5D7CC` |
| 回退目标 | 仍是 4.23.18（`release\rollback\CricketArena.dll` 未改动） |
| 静音 | 战斗音乐选择窗口头部新增「静音：开 / 关」；开启后选人界面与战斗场景都不放音乐（`PlaySelectedMusic` 首行直接静音返回，连关卡默认音乐也不放），关掉立刻按当前选择恢复；状态写 `ui.cfg` 的 `musicmute=1`，下次启动仍有效；选人底栏音乐按钮在静音时显示「战斗音乐：静音」 |
| 战斗中调整 | 暂停窗口第四个按钮改名「战斗调整」，窗口扩成 词条 / 助战 / 数值 三个页签（标题「战斗中调整」，搜索框只在词条 / 助战页显示） |
| 助战 | 列出 `ArenaData.Supports`，按已选优先 + 分组排序，行内显示「已选 · 场上 N」；「添加 / 移除」写 `build.Supports` 并入队（`LiveKindSupport`），继续战斗后按「配置里有没有这条」对齐场上效果（多摘 `InstantlyRemoveEffectByKey`、少 `AddSupport`）；被移除的不会再被生效条件补回 |
| 数值 | 18 项（体力 / 气力上限 / 体魄 / 内力 / 轻功 / 嘴力 / 防御 / 刀剑 / 拳掌 / 暗器 / 阴阳 / 抗毒 / 抗麻 / 道德 / 性情 / 处世 / 修养 / 心相），每行 −10 / −1 / +1 / +10 / 重置；写的是与选人「数值」页同一套 `build.Overrides`，改完立刻 `ApplyLiveOverrides`（`ArenaData.ApplyOverrides` + `ctl.SetStat`）刷新状态条，不用等继续战斗 |
| 收尾 | 离场 / 换场清空排队队列（`ResetSessionFlags`），数值覆盖与助战勾选留在人物配置里 |
| 验证 | build 0 警告 0 错误；`tests\engine`（4 / 8 / 16）、`tests\conditions`（九组）全 `ALL OK`；已装机 |

## 4.23.27 作者信息 + 毒麻 / 抗毒抗麻不再凭空提高

| 项目 | 内容 |
|---|---|
| 交付包 | `CricketArena_4.23.27.zip`（875936 字节，SHA256 `7105C6D1…1E933570`） |
| DLL | 942080 字节，SHA256 `CD04F015…3D2D78` |
| 回退目标 | 仍是 4.23.18（`release\rollback\CricketArena.dll` 未改动） |
| 界面 | 界面设置窗口滚动区最下方新增「作者」：B 站「芬达口味的可口可乐」、UID 291226379，附「复制 UID」按钮 |
| 现象 | 斗蛐蛐时间长了，敌我双方的毒麻 / 抗毒抗麻会凭空提高（我方尤其明显） |
| 排查 | 游戏侧只有 `CombatManager.SetPlayerStat`（`CombatManager.cs:486-487`）在开战按存档绝对值写这四项；战斗增益走 `CombatStatItem.ModifyList`，不改 `CombatStat` 的这四个字段；`CombatStatController.GetStatItem` 也没有 抗毒 / 抗麻 分支 ⇒ 一场战斗里本就该是常量 |
| 根因 | `SetPlayerStat` 顺带写 `_playerAction.Stat.WeaponPoisonValueAddition` / `WeaponParalyzedValueAddition`（`CombatManager.cs:496-497`），只写玩家那侧、且值是最后一次 `Compute`（通常是右方对手）算出来的，算完不还原 ⇒ 玩家显示的毒麻跟着对手的制毒 / 毒術跑 |
| 修法一 | `ArenaData.Compute` 记录 `LastWeaponPoisonAddition` / `LastWeaponParalyzedAddition`；`ApplyFighters` 多收四个加成，在 `p.SetStat(left)` / `e.SetStat(right)` 之前分别写回各自控制器（右方也拿到本该有的加成） |
| 修法二 | 新增 `ArenaRuntime.Guard.cs`：开战给双方四项拍快照、每 0.5 秒核对，发现漂移按快照纠正并记 `[guard] … → …（round=N）`；开战 / 结束各一条 `[guard]` 日志（含 psm 原始值） |
| 验证 | build 0 警告 0 错误；`tests\engine`（4 / 8 / 16）、`tests\conditions`（九组）全 `ALL OK`；已装机 |

## 4.23.26 多场单场战斗后节奏忽然变快

| 项目 | 内容 |
|---|---|
| 交付包 | `CricketArena_4.23.26.zip`（873623 字节，SHA256 `9BA781BD…384A6885`） |
| DLL | 937472 字节，SHA256 `12F0AB7C…B88E90F5` |
| 回退目标 | 仍是 4.23.18（`release\rollback\CricketArena.dll` 未改动） |
| 现象 | 连续打多场「单场」战斗后，节奏忽然变快（像被调成 2 倍速） |
| 排查 | 用 4.23.24 加的逐回合日志（`ts=` / `speed=`）：5 场单场共 173 回合，`Time.timeScale` 与设定倍速全程 1.00、「超过设定」告警 0 条 ⇒ 变快不是倍速，而是回合被提前推进 |
| 修法一 | 回合节奏闸门 `ArenaRuntime.MinRoundSeconds`（默认 0.45 秒）+ `TempoGateOpen`：新回合开始后这段时间内，协程包装 / 1.2 秒兜底 / 全自动 0.6 秒 / 追击自动点 都不推进 |
| 修法二 | `TickAutoTimeScale` 从「只在 Fighting 管」扩到整段战斗流程（`Configuring` 除外）：目标值 = 暂停 / 查看 / 等出枪 ? 0 : 设定倍速，实际值更高就当帧压回 |
| 修法三 | 「是否在等输入」改按 `Entered − Exited` 计数（`CoroLog.WaitingNextInput`）；每场开战 `CoroLog.ClearStale()`（`ResetBattleTempo`），修掉协程被杀导致的跨场残留 |
| 日志 | 每回合多一个 `d=`（与上一回合的真实间隔秒数），配 `ts=` / `speed=` 就能区分「倍速变了」和「回合间隔塌了」 |
| 验证 | build 0 警告 0 错误；`tests\engine`（4 / 8 / 16）、`tests\conditions`（七组）全 `ALL OK`；已装机 |

## 4.23.25 简体模式下偶尔冒出繁体嘴攻台词

| 项目 | 内容 |
|---|---|
| 交付包 | `CricketArena_4.23.25.zip`（872650 字节，SHA256 `23CA2B8F…3F8F806C`） |
| DLL | 936960 字节，SHA256 `8F41DFFE…CED32310` |
| 回退目标 | 仍是 4.23.18（`release\rollback\CricketArena.dll` 未改动） |
| 现象 | 简体中文模式下，人物偶尔会冒出一句繁体嘴攻台词（不是每局都有） |
| 根因一 | 赵活「恶」档的嘴炮台词表里混进了一句写死的繁体，抽到它才会出现 |
| 根因二 | 台词归一函数 `Zh.Dlg` 以前只在繁体模式下转换，简体模式原样放行；来源带繁体（写死文案 / 游戏简体表残留）就会直接显示 |
| 修法 | `Zh.Dlg` 改为按当前模式双向归一（带 `DlgCache` 缓存，模式切换清空）；`Patch_CombatTalkDialog` 加 `Postfix` 归一（Harmony 在 Prefix 返回 false 时也执行 Postfix）；`Patch_TalkFallback` 四条返回路径各自归一，并在 try 结尾统一再归一一次 |
| 数据修正 | 那句写死的繁体台词改简体；「唐布衣」的脚本台词「吶」改成「呐」 |
| 行为不变 | 内置官方繁体台词表 / 词条名 / 界面文字不受影响；繁体模式下仍显示官方繁体原文 |
| 验证 | build 0 警告 0 错误；`tests\engine`（4 / 8 / 16 全过）、`tests\conditions`（七组用例全过）都 `ALL OK`；已装机 |

## 4.23.24 战斗倍速被外部改快

| 项目 | 内容 |
|---|---|
| 交付包 | `CricketArena_4.23.24.zip`（872135 字节，SHA256 `CBDE7605…93BC25FA`） |
| DLL | 936960 字节，SHA256 `78896936…F9A79195` |
| 回退目标 | 仍是 4.23.18（`release\rollback\CricketArena.dll` 未改动） |
| 现象 | 战斗打到几十回合后会「忽然变快」，像是被切到了双倍速 |
| 排查结论 | 全仓没有「回合数达到某个值就改倍速」的代码：原版 `CombatRound` 只有 `Value / Reset / NextRound`，`CurrentRounds` 的十几处引用全是武学与词条条件；本 MOD 改 `Speed` 的只有顶栏「倍速」按钮。加快只能来自 `Time.timeScale` 被外部写。 |
| 根因 | 游戏本体的战斗加速开关（PlayerPrefs `System_CombatSpeedup` 持久为开）在每场战斗开始 `CombatUIManager.Start()` 时把 `Time.timeScale` 设成 `CombatManager._speedTime`，而这个「加速目标值」硬编码 2f；以前只写 `_currentSpeedTime`，`_speedTime` 一直是 2。 |
| 修法一（根因） | 新增 `ArenaRuntime.SetVanillaSpeed(float)`，`SetTimeScale` 与 `SetSpeed` 都改走它：`_currentSpeedTime` 与 `_speedTime` 一起写成竞技场设定倍速，本体再触发加速也只会回到设定值 |
| 修法二（兜底） | `TickAutoTimeScale` 从「超过设定 0.05 持续 0.4 秒才纠正」改成「高于设定 0.001 当帧压回」；`ts≈0` 的 1.5 秒恢复逻辑不变 |
| 诊断 | 每回合日志追加 `ts=` / `speed=`；纠正时打 `timeScale=X 超过设定 Y，已纠正（round=N）`（`WarnTimeScale`，每 1 秒最多一条）；`ExportDiagnostics` 新增 `speeds ts= / arenaSpeed= / currentSpeedTime= / speedTime=` |
| 行为不变 | 默认 1×，2× 仍要在战斗条上手动切；暂停 / 查看 / 等枪时看门狗不干预 |
| 验证 | build 0 警告 0 错误；`tests\engine`（4 / 8 / 16 全过）、`tests\conditions`（9 用例全过）都 `ALL OK`；已装机 |

## 4.23.23 结算战报

| 项目 | 内容 |
|---|---|
| 交付包 | `CricketArena_4.23.23.zip`（871482 字节，SHA256 `97A6273Eâ¦B66A962C`） |
| DLL | 935936 字节，SHA256 `F3AEA2DE…12ABA6FD` |
| 回退目标 | 仍是 4.23.18（`release\rollback\CricketArena.dll` 未改动） |
| 数据层 | 新增 `ArenaRuntime.Match.cs`：`MatchReport`（双方、胜负、回合、用时、伤害 / 承受 / 治疗 / 最高单次 / 结束血量 / 出招统计 / 逐回合 `MatchRoundRow`）、`LastMatch`、`MatchBegin` / `MatchClock` / `MatchNoteAction` / `MatchNoteHp` / `MatchNoteRound` / `MatchEnd` |
| 窗口层 | 新增 `ArenaUI.Report.cs`：`DrawMatchReport`（1020x780 上限窗口 + 滚动正文）+ `OpenMatchReport` / `CloseMatchReport`；`case ArenaPhase.Finished` 里战报打开时把结算界面 `GUI.enabled = false` 后重画，避免透点 |
| 入口 | 单场结算四按钮改 170 宽（`win.x+74/268/462/656`：再战 / 更换配置 / 战报 / 返回，战报仍受 `armed` 防误触）；系列赛待续页 `win.y+220f` 的「战 报」；锦标赛对阵图页 `win.yMax-52f` 左「战 报」右「退出锦标赛」 |
| 用时口径 | `MatchClock` 只在 `Phase == Fighting` 且未暂停 / 未查看 / 未等枪时累加 `Time.unscaledDeltaTime`（单帧上限 0.25s），暂停时间不计 |
| 伤害口径 | 复用心跳伤害 `DamageL / DamageR`（左方掉血算右方输出），每个回合用 `_matchBaseDmgL/_matchBaseDmgR` 取差值，逐回合行最多 400 条 |
| 与 CSV 无关 | `MatchNoteAction` 放在 `ReportAction` 的 `ReportEnabled` 判断之前，`MatchEnd` 在 `ReportFinish` 首部 `try/catch` 调用，关掉 CSV 也照样出战报 |
| 验证 | build 0 警告 0 错误；`tests\engine`（4 / 8 / 16 全过）、`tests\conditions`（9 用例全过）都 `ALL OK`；已装机 |

## 4.23.22 界面设置窗口重排 / 可叠加词条修复

| 项目 | 内容 |
|---|---|
| 交付包 | `CricketArena_4.23.22.zip`（868209 字节，SHA256 `303F2883…C705A2`） |
| DLL | 928256 字节，SHA256 `CE509801…1F43A813` |
| 回退目标 | 仍是 4.23.18（`release\rollback\CricketArena.dll` 未改动） |
| 界面设置窗口 | `ArenaUI.UiPanel.cs` 整篇重写：窗口 640 宽（`Mathf.Min(640f, vw - 40f)`，高 `Mathf.Min(880f, vh - 24f)`），正文改滚动区，底部按钮与固定提示各占一段，不再互相压叠 |
| 排版怎么量 | `DrawUiPanelBody(bool draw, float x, float y0, float width)` 先 `draw = false` 量一遍总高再画；`DrawStepper` / `DrawHint` / `DrawSmallLine` 都返回下一行的 y；说明文字高度用 `UiTheme.Hint.CalcHeight` 实测 |
| 份数不再滚雪球 | 五处触发路径（`EvaluateSafeSide`、`EvaluateRoundSide` 的 safe / expire、`CheckTriggers` 的 each / every / 条件）一律只补 1 份；份数只在 `PrepareAndApply` 与 `ApplyLiveEditsRoutine` 生效 |
| 次数型词条 | `AddSpecial` 不再无条件改写 `RemainRounds`（4.23.20「人海战术 ×N 无效」的根因），改为按份数写足次数；`LiveEffectCopies` 用「剩余次数 ÷ 每次次数」折算份数 |
| 份数口径统一 | 新增 `ArenaRuntime.DesiredCopies(build, key)` = 手选份数 + 自带未关的 1 份，开战与「战斗改词条」共用；`CopiesInBuild` 删除 |
| 自带可叠加 | `DrawSpecialList` 行内控件改为从左顺排：自带「移除 / 恢复」→ 可叠加「＋1 ×N」→「−」；战斗信息面板同名词条合并成「名称 ×N」 |
| 预设去重 | `ArenaData.Slots.ApplyPreset` 不再按 `Contains` 去重，套用预设保留重复份数 |
| 验证 | build 0 警告 0 错误；`tests\engine`（4 / 8 / 16 全过）、`tests\conditions`（9 用例全过）都 `ALL OK`；已装机 |

## 4.23.21 战斗中改词条 / 词条预设 / 存档位

| 项目 | 内容 |
|---|---|
| 交付包 | `CricketArena_4.23.21.zip`（866771 字节，SHA256 `2305A21C…D8F2BB38`） |
| DLL | 926720 字节，SHA256 `7BC968E9…DFE7E45` |
| 回退目标 | 仍是 4.23.18（`release\rollback\CricketArena.dll` 未改动） |
| 战斗中改词条 | 暂停窗口（Esc）最右新增「改词条」按钮 → 编辑窗；`ArenaRuntime.Live.cs` 的 `QueueLiveEdit` / `ApplyLiveEditsRoutine` 按「目标份数」对齐场上效果 |
| 为什么排队 | 暂停时 `Time.timeScale = 0`，协程里的 `WaitForSeconds` 不推进；所以在 `SetPaused(false)` 里才 `FlushLiveEdits()` |
| 移除不许回来 | 整条拿掉时写进 `DisabledSpecials`，并给五处触发循环（`EvaluateSafeSide` / `EvaluateRoundSide` 的 safe 与 expire / `CheckTriggers` 的 each、条件与 expire）加 `SpecialBlocked(build, key)` 守卫 |
| 词条预设 | `ArenaData.Slots.cs`：`CapturePreset` / `ApplyPreset` / `SavePreset` / `DeletePreset`，最多 40 条，存 `special_presets.txt`；只接管词条勾选、自带开关与这些 key 的条件 |
| 存档位 | 12 个槽 `ArenaData.SlotBuilds`，`SaveSlot` / `LoadSlot` / `ClearSlot`，存 `slots.txt`；写盘沿用 `SavedLine` 的 14 段格式（与自定义方案同源） |
| 界面 | `ArenaUI.Live.cs`：`DrawLiveWindow`（左右切换 + 搜索 + ＋1 / −1 / 移除）、`DrawPresetWindow`（页签「词条预设 / 存档位」）；入口：词条页搜索行「预设」、底栏「存档位」、暂停窗「改词条」 |
| Esc 行为 | 有弹窗时 Esc 只关弹窗，不会一按就从暂停回到战斗 |
| 验证 | build 0 警告 0 错误；`tests\engine`（4 / 8 / 16 全过）、`tests\conditions`（9 用例全过）都 `ALL OK`；已装机 |

## 4.23.20 可叠加词条（重名词条可重复选 / 同一条可选多份）

| 项目 | 内容 |
|---|---|
| 交付包 | `CricketArena_4.23.20.zip`（860011 字节，SHA256 `D701670B…8B3B5F`） |
| DLL | 910336 字节，SHA256 `22F15CF4…9FC4B5A1` |
| 回退目标 | 仍是 4.23.18（`release\rollback\CricketArena.dll` 未改动） |
| 可叠加词条 | `ArenaData.SpecialInfo` 新增 `Repeatable`（加载时取 `!e.NoRepeat`）；词条行标「•可叠加」，按钮变「＋1 ×N」、左侧「−」减一份 |
| 份数上限 | `ArenaRuntime.MaxSpecialCopies`（默认 3，1~9）；「界面设置 → 词条叠加」可调，存 `ui.cfg` 的 `specialcopies` |
| 同名共存 | `ArenaRuntime.AddSpecial(controller, key, copies, exact)` + `CountEffectExact`：玩家手选词条按精确 key 计数，C301 / C302 / C302_10 三条「人海战术」可同时挂；自带词条仍走 `HasEffectBase` 去重 |
| 触发路径 | `safe` / `round` / `each` / `every N` / 条件触发五处改用 `CopiesInBuild` + `NeedMoreCopies`，按所选份数补齐 |
| 不叠加 | 「只生效一次」（`once`）词条仍整局一次；存档格式不变（`;` 分隔列表，多份可完整往返） |
| 验证 | build 0 警告 0 错误；`tests\engine`（4/8/16 全过）、`tests\conditions`（9 用例全过）都 `ALL OK` |


## 4.23.19 稳定性收尾（软锁 / 状态残留 / 贴图泄漏）

| 项目 | 内容 |
|---|---|
| 交付包 | `CricketArena_4.23.19.zip`（858112 字节，SHA256 `4DBFB54F…73795AF`） |
| DLL | 907264 字节，SHA256 `F4E04670…130E98E0` |
| 回退目标 | 仍是 4.23.18（`release\rollback\CricketArena.dll` 未改动） |
| 进场软锁（AUDIT #16） | 数值快照为 null 时提示「数值建立失败，已退出竞技场」并 `RequestLeave()`；`WrapStartRound` 在 `PrepareAndApply` 之后检查 `_leaveRequested`，不再把 Phase 推到 Fighting 卡死 |
| 状态残留（AUDIT #8） | 新增 `ArenaRuntime.ResetSessionFlags()`：暂停 / 查看面板 / 残局 / 连战 / 小队战 / 锦标赛 / 自动战斗 / 跳过配置等标记统一复位；`LeaveArena()` 与 `OnSceneChanged` 异常离场都调用 |
| 玩家本尊（AUDIT #13） | 删掉 `ArenaData.cs` 里提前赋的 `PlayerCharacterId = null;`，`FitSides` 的 `leftIsPlayer` 排序 / 缩放分支恢复生效 |
| 贴图泄漏（AUDIT #26） | `UiTheme` 记录每个 `Style()` 生成的 `Texture2D`，`ReleaseTextures()` 统一 `Destroy` |
| 其他（#15 / #27） | `FixClipping` 补 `SmallRight`；`PickUnusedCharacter` 排除玩家角色并删死变量；两处乱码注释重写 |
| 验证 | build 0 警告 0 错误；`tests/engine` + `tests/conditions` 全 `ALL OK` |

## 4.23.18 正式稳定版（晋升）

| 项目 | 内容 |
|---|---|
| 晋升时间 | 2026-11-23 |
| 回退 DLL | `release\rollback\CricketArena.dll` = 4.23.18（941568 字节，`B12BFA17…297406F7`） |
| 回退脚本 | `release\rollback.ps1` 顶部文字 = 「回退到 v4.23.18 稳定版」 |
| 稳定包 | `CricketArena_4.23.18_stable.zip`（872581 字节，`1F110370…E762F449`） |
| 旧稳定版备份 | `release\_stable_backup_4.21.8\`（4.21.8 DLL + rollback.ps1） |
| 分享包 | `CricketArena_4.23.18_分享版.zip`（444376 字节，`19C8722D…953F8A4228`；含 MOD介绍.txt / BepInEx安装说明.txt / 更新内容.txt，无任何个人数据；install.ps1 默认保留 `BepInEx\config` 里的自定义人物与方案） |

## 4.23.18 界面设置窗口排版修正

| 项目 | 内容 |
|---|---|
| 窗口高度 | 706 → 768（窄屏按 `vh - 24` 收） |
| 自动程度说明 | 从按钮右侧挪到单独一行，不再被右边缘截断 |
| 底部说明 | 固定贴在 `win.yMax - 66`，不会被窗口下沿切掉；文案精简为两行 |
| 验证 | build 0 警告 0 错误；tests/engine + tests/conditions 全 ALL OK |

## 4.23.17 修「污」字错字 + 移除 4 倍速 + 唐门女弟子/唐芳 台词

| 项目 | 内容 |
|---|---|
| 错字根因 | 简繁转换把「污」转成台湾异体「汙」，战斗对话框字体无此字形 → 显示成怪字 |
| 处理 | `gen_lang.py` 的 `OVERRIDE_CHAR` 加 `污 → 污`（与游戏官方 zh-tw 一致），其余官方对照 3234 条继续生效 |
| 倍速 | `ArenaRuntime.SpeedSteps = { 1f, 2f }`，控制条只保留 1× / 2× |
| 台词 | `唐门女弟子`、`唐芳` 嘴攻 = `CombatTalking/Trainee1_001~004` |
| 验证 | build 0 警告 0 错误；tests/engine（4/8/16 强 × 100 seed）+ tests/conditions 全 ALL OK |

## 4.23.16 修繁体错字（内置官方台词表）+ 倍速稳定 + 半自动 / 全自动

| 问题 | 原因 | 修法 |
|---|---|---|
| 繁体出现「諶道 / 儂化 / 標濁」 | 游戏运行时用一张有错字的表把简体转繁体 | 内置原版 `CombatTalking_zh-tw` 1141 条官方文本（`ArenaTalkTable.cs`），`Zh.Table` 直接给官方原文，简体由官方繁体转回 |
| 2 倍速偶尔卡死 / 突然狂飙 | 只改 `Time.timeScale`，游戏本体又用 `_currentSpeedTime` 覆盖 | `SetTimeScale` 同步写 `_currentSpeedTime`；看门狗：超出设定 0.4 秒纠正、停 0 超 1.5 秒恢复 |
| 战斗对话要手点 | 没有自动跳过 | 界面设置「自动程度：半自动 / 全自动」（全自动反射置 `_triggerNextInput`，每 0.6 秒） |

- ui.cfg 新增 `autofull=0/1`；日志新增 `[lang] … 内置官方台词表 1141 条`。

## 4.23.15 各门派弟子 / 长老嘴攻台词

| 人物 | 嘴攻台词键 |
|---|---|
| 夺魄弟子、余麟、第三香 | `Trainee7_001`~`003` |
| 玄功弟子、鞠冬音 | `Trainee9_001`~`003` |
| 嵩山弟子 | `Trainee2_001`~`004` |
| 青城弟子 | `Trainee5_001`~`004` |
| 点苍弟子、听海生 | `Trainee3_001`~`005` |
| 全真弟子、全真长老 | `Trainee4_001`~`003` |
| 南宫家丁 | `Trainee10_001`~`005` |
| 南宫己 | `Special835_001`~`005` |
| 锦香弟子 | `Trainee11_001`~`004` |

- 全部读官方 zh-cn / zh-tw 原文；其余人物默认 被打断 `E001`、被嘴攻 `F001`；
- 验证：`tests\engine` / `tests\conditions` 均 `ALL OK`；DLL 525824 字节 SHA256 `6C0E16C1…89C240A77`。

## 4.23.14 补齐各门派杂兵嘴攻台词

| 人物 | 嘴攻台词键 |
|---|---|
| 狄傲 | `Trainee1_001`~`004`（补上 001） |
| 颜疆、飞天弟子 | `Trainee6_001`~`003` |
| 铁拳弟子 | `Trainee8_001`~`004` |
| 丐帮弟子、丐帮长老 | `Trainee12_001`~`005`（新增） |
| 袁无宪、江湖少侠 | `Ranger1_001`~`004`（新增） |

- 其余人物默认：被打断 `E001`「看我的……呜挖！！」、被嘴攻 `F001`「呜……」；
- 狼 / 野猪 不喊嘴攻（`P001` 呼噜噜），火闪电三处 `FireBird_001`（嘎～～！）；
- 验证：`tests\engine` / `tests\conditions` 均 `ALL OK`；DLL 524288 字节 SHA256 `472D7E48…3DDAA194`。

## 4.23.13 唐门四兄弟的嘴攻台词改用官方表

| 人物 | 嘴攻（CombatTalking 键） | 被嘴攻 | 被打断 |
|---|---|---|---|
| 唐布衣 | `Brother1_100`~`Brother1_109` | `F003`/`F004` | `E002` |
| 唐铮 | `Brother2_001`~`Brother2_005` | `F005` | `E005` |
| 唐升 | `Brother3_001`~`007`、`201`~`204`、`100`~`105` | `F014`/`F015` | `E007` |
| 唐惟元 | `Brother4_001`~`004`、`100`~`102` | `F005`/`F006` | `E003` |

- 台词全部走官方 `CombatTalking` 表：简体读 zh-cn、繁体读 zh-tw（游戏或 MOD 任一为繁体即繁体）；
- 繁中模式下人物名显示成「唐陞」也能匹配到「唐升」的台词（`FindTalkOverride` 先转简体再查表）；
- 验证：`tests\engine` / `tests\conditions` 均 `ALL OK`；DLL 523776 字节 SHA256 `DCF0AFC8…C1073DDF`
。

## 4.23.12 繁体改用游戏官方用字

对照原版繁体界面（用户截图）后，把简→繁从「OpenCC 硬转」换成「以游戏官方 zh-tw 表为准」。

| 项 | 之前（OpenCC） | 现在（官方） |
|---|---|---|
| 郁竹 | 鬱竹 ❌ | 郁竹 ✅ |
| 唐升 | 唐升 | 唐陞 ✅ |
| 余麟 | 餘麟 ❌ | 余麟 ✅ |
| 修练秘籍 | 修練秘籍 | 修練秘笈 ✅ |
| 太白仙迹 | 太白仙跡 | 太白仙跡 ✅ |
| 万里鹏程 | 萬里鵬程 | 萬里鵬程 ✅ |
| 设置 / 界面 | 設置 / 界面 | 設定 / 介面 ✅ |

- 从 40 个语言资产（60 张表）抽 10723 对 cn→tw，过滤后 1427 条并入 `gen_lang.py` 短语表；
  「cn 与 tw 相同」的条目也收，用来挡住 OpenCC 错转；
- `UiLang` 拆出 `ToTraditional()`（无条件、迭代到不动点 → 幂等）与 `T()`；
- 验证：3120 条中文字面量 `non-idempotent 0`，`tests/engine` + `tests/conditions` 均 `ALL OK`。

## 4.23.11 台词与词条都跟随语言

- **手调台词自动对上繁体**：`ScriptedTalk` 里 19 个人物写死的中文台词，逐一反查 `CombatTalking_zh-cn`
  得到官方 key，存进新的 `ScriptedTalkKeys`；`ScriptedLine` 取台词时先 `Zh.Table("CombatTalking/<key>")`
  拿当前语言的官方原文（繁体 = `CombatTalking_zh-tw`），查不到才用中文兜底。万里鹏程的自动攻击台词同样走 `G008`。
- **战斗界面词条跟随语言**：新增 `Patch_EffectTipDialect`（Postfix `CombatStateEffectUI.OnPointerEnter`），
  鼠标移到词条图标上时先查本地化表的对应语言，再交给原逻辑兜底。
- **切语言立即生效**：新增 `ArenaData.Relocalize()`，按 key 重新取 `Talents` / `Books` / `Equips` / `Specials`
  的名字与说明并清 `_equipEffectCache`，由 `UiLang.SetTraditional` 与 `SyncFollowGame` 在切换成功后调用。

## 4.23.10 人物台词在繁体下改用官方 zh-tw 原文

| 项目 | 内容 |
|---|---|
| 问题 | 4.23.9 只改了 `Loc()`（名字/说明），人物台词走的是游戏 `GetCombatTalkDialog`，仍按游戏当前语言取值再由 OpenCC 硬转 → 用词与官方繁体不同 |
| 做法 | 新增 Prefix `Patch_CombatTalkDialog`（`CombatStatController.GetCombatTalkDialog(string key)`），按当前模式语言直接查原游戏表（繁体 `ChineseTraditional`，简体 `ChineseSimplified`），命中即返回，不再让游戏取当前语言 |
| 覆盖 | 嘴攻 / 被嘴攻 / 嘴攻被打断 / 自动攻击 / 停手台词全部走这一条路径 |
| 示例 | `CombatTalking/Special_105` 繁体显示「小心啦，我這鷹爪手連槍頭都擰得下來！」，简体显示「小心啦，我这鹰爪手连枪头都拧得下来！」 |
| 兜底 | 表里没有的 key 才回退游戏原文 + `Zh.S()` 简繁归一 |

验证：`dotnet build` 0 警告 0 错误；`tests/engine`、`tests/conditions` 均 `ALL OK`；DLL 434176 字节 SHA256 4F80BEE4…2B793D58；开发包 `CricketArena_4.23.10.zip`（423093 字节 SHA256 FF66BBF7…33D6BD1FD）。

## 4.23.9 繁体模式改用原游戏官方台词表（zh-tw）

| 项目 | 内容 |
|---|---|
| 问题 | 之前是拿简体原文用 OpenCC 硬转繁体，用词/人名与游戏本体不一致，还会转出字体里没有的生僻字 |
| 做法 | 直接读原游戏对应语言的本地化表：繁体 = `ChineseTraditional`（资产 `CombatTalking_zh-tw` 等），简体 = `ChineseSimplified`（`_zh-cn`） |
| 实现 | `Zh.Table(key)` / `Zh.Table(key, language)`：反射 `LeanLocalization.GetTranslation` → `LeanTranslation.Entries` → `LeanPhrase.TryFindTranslation(language)`，带缓存与命中统计 |
| 兜底 | 表里没有的 key（本 MOD 新增文案）才用「游戏当前语言 + `Zh.S()` 简繁归一」 |
| 自检 | 进竞技场日志：`[lang] 本地化表查询：ChineseTraditional 命中 N 条，缺失 M 条` |
| 字体 | 繁体候选补 `Microsoft JhengHei UI` / `MingLiU_HKSCS`，`PickFont` 按 `Covers()` 选覆盖最全的 |

验证：`dotnet build` 0 警告 0 错误；`tests/engine`、`tests/conditions` 均 `ALL OK`；DLL 433152 字节 SHA256 4BF0975A…B67C106；开发包 `CricketArena_4.23.9.zip`（422521 字节 SHA256 31DA0E81…530B451E）。

## 4.23.8 界面语言跟随原游戏

| 项目 | 内容 |
|---|---|
| 默认行为 | 界面语言 = **跟随游戏**（游戏选繁体，本 MOD 自动繁体；游戏选简体，自动简体） |
| 手动覆盖 | 界面设置 → 界面语言 →「简体中文 / 繁體中文」点一下就锁定，不再跟随 |
| 恢复跟随 | 点「跟随游戏」按钮 |
| 配置 | `ui.cfg` 的 `lang=auto` + 新键 `langmode=auto`；老档只有 `lang=t/s` 时自动升级为跟随 |
| 实现 | `UiLang.FollowGame` / `SyncFollowGame()`（每帧同步，`Zh.GameTraditional` 有 500ms 缓存）/ `UiTheme.Ensure()` 调用 / 设置面板三个按钮 |

验证：`dotnet build` 0 警告 0 错误；`tests/engine`、`tests/conditions` 均 `ALL OK`；DLL 430592 字节 SHA256 858FEBF9…54FA03D6F；开发包 `CricketArena_4.23.8.zip`（420848 字节 SHA256 0A1024F2…9365DE69）。

## 4.23.7 台词跟随语言显示繁体

**问题**：游戏里把语言切成繁体后，竞技场里人物的嘴攻 / 被嘴攻 / 嘴攻被打断 / 愤怒自动攻击台词仍是简体。
**根因**：`Zh.S()` 是「无条件繁→简」，`Loc()` 取到的所有游戏文案都被它转成简体。
**修复**：

| 位置 | 改动 |
|---|---|
| `Zh.cs` | `S()` 改成按语言决定方向：`TraditionalMode`（MOD 选繁体 **或** 游戏语言是繁体）时往繁体转，两边都简体才转简体；缓存按模式分桶 |
| `Zh.cs` | 新增 `GameTraditional`（读 `LocalizationManager.LocaleResolver.GetCurrentLang()`，兜底反射 `SystemSettings.Language == 0`，0.5 秒缓存） |
| `Zh.cs` | 新增 `Dlg()`：战斗台词专用（不加 ZWSP 前缀），已繁体的句子幂等 |
| `Zh.cs` | 新增 `Key()`：名字 / 台词资产名匹配永远按简体比较，避免「一繁一简」匹配失败 |
| `UiLang.cs` | 拆出 `ToTraditional()`（无条件简→繁），`T()` = 开启时调用它 |
| `Patches.cs` | 新增 5 个 Postfix（`GetTalkingDialog` / `GetStopTalkDialog` / `GetTalkAttackedDialog` / `GetAutoAttackDialog` / `GetStopActionDialog`）统一过一遍 `Zh.Dlg` |

**验证**：`dotnet build` 0 警告 0 错误；`tests/engine`、`tests/conditions` 均 `ALL OK`。

## 4.23.6 万里鹏程 三处台词

| 场景 | 台词键 |
|---|---|
| 被嘴攻 | `F012` 打就打，废话恁地多！ / `F013` 废话连篇，看招！ |
| 嘴功被打断 | `E006` 唔，好样的，瞧准了我换气的空档吗？ |
| 愤怒时自动攻击 | `G008` 佛也发火！ |

`TalkOverride` 新增 `Auto` 字段（`Ov(..., auto)`），`TalkOverrideAuto(name)` 供 `GetAutoAttackDialog` 前缀优先使用；`ApplyTalkOverride` 同时把 `AutoAttack` 写进角色自己的台词资产。

验证：`dotnet build` 0 警告 0 错误；`tests\engine`、`tests\conditions` 均 `ALL OK`。

## 4.23.5 万里鹏程台词回调原版

| 项目 | 内容 |
|---|---|
| 嘴攻 | 仍用 `Special_105 / Special_106 / Special_107` |
| 被嘴攻 / 嘴功被打断 | 不再走 4.23.3 的全局默认（`F001` / `E001`），回到原版台词 |
| 机制 | `TalkOverride.KeepOriginal` + `OvKeep(...)`；`TalkKeepOriginal(name)` 在 `GetStopTalkDialog` / `GetTalkAttackedDialog` 两个前缀里直接放过，`ApplyTalkOverride` 也不再填默认 |

验证：`dotnet build` 0 警告 0 错误；`tests\engine`、`tests\conditions` 均 `ALL OK`。

## 4.23.4 唐布衣 / 唐升 台词

| 人物 | 被嘴攻 | 嘴功被中断 |
|---|---|---|
| 唐布衣 | `F003` 哈哈哈！ / `F004` 还真会说啊！ | `E002` 师弟我跟你讲噢噢噢噢！！\n你竟然趁我讲话暗算我！ |
| 唐升 | `F014` 不学诗，无以言，师弟你还是说人话吧。 / `F015` 人而无仪，不死何为？ | `E007` 我、我还在说话，师弟你干甚么！ |

均写进 `ArenaData.TalkOverrides`（`Normal = null` → 嘴攻保持原版 `ScriptedTalk`）。

验证：`dotnet build` 0 警告 0 错误；`tests\engine`、`tests\conditions` 均 `ALL OK`。

## 4.23.3 「？？？」嘴攻台词 + 默认被嘴攻 / 被打断台词

| 项目 | 内容 |
|---|---|
| 「？？？」 | 覆盖表新增 `？？？` 与 `???` 两条，嘴攻 = `C001 / A008 / C010 / C012 / C007` |
| 默认台词 | `TalkDefaultAttacked = K("F001")`（呜……）、`TalkDefaultStop = K("E001")`（看我的……呜挖！！）；`TalkOverrideLine` 在 kind 1/2 且表内未指定时用默认，`ApplyTalkOverride` 对每个非赵活角色建独立台词资产并填默认 |
| 例外 | 赵活（`PlayerKey`）直接跳过；表里显式指定的（狼/野猪/蛇 `P001`/`P002`、火闪电 `FireBird_001`、唐铮 `E005`/`F005`、唐默铃 `E005`/`F010,F011`、石公远 `E004`/`F007..F009` 等）保持各自的设定 |

验证：`dotnet build` 0 警告 0 错误；`tests\engine`、`tests\conditions` 均 `ALL OK`。

## 4.23.2 布局修复 + 按人物覆盖嘴攻台词

| 项目 | 内容 |
|---|---|
| 整场配置方案 | 头部两排按钮（名称/保存当前/清空名字 + 导出文本/从剪贴板导入）各占一行，列表从 `win.y+132` 开始，窗口高 560 → 600，行内说明宽度收窄，不再钻到「载入 / 删除」下面 |
| 快捷键行 | 「快捷键 + 进入竞技场输入框 + 暂停/继续输入框 + 应用」一行排布，`例：P / Escape / F5（字母、数字、F1–F12…）` 单独一行，不再被窗口右边缘裁掉 |
| 嘴攻台词 | `ArenaData.TalkOverrides`（名字 → 嘴攻/被中断/被嘴攻的台词键），`ApplyTalkOverride` 造独立 `CombatTalkingDialog` 不动共享资源；`Patches` 的 `GetTalkingDialog` / `GetStopTalkDialog` / `GetTalkAttackedDialog` 三处优先查覆盖表；匹配不上的名字打 `[talk] 台词设定没匹配到人物：…` |

验证：`dotnet build` 0 警告 0 错误；`tests\engine`、`tests\conditions` 均 `ALL OK`。

## 4.23.1 修锦标赛配置不生效 / 繁体补全 / 移除对手预览

| 项目 | 内容 |
|---|---|
| 锦标赛配置 | `SyncTournamentBuildsIfNeeded` 去掉「`TMatchStarted` 就返回」的判定（`BeginTournamentMatch` 开赛前就会把它置 true，导致配置永远写不回去）；现在每场开战前都 `SyncMatchBuilds`，晋级后沿用改过的配置 |
| 繁体模式 | 重新生成 `UiLang.cs`：2785 个常用字 + 51 条词组，覆盖 4.23.0 新增文字（战绩统计 / 导出导入 / 小组赛+淘汰 / 可用动作 / 快捷键 …）；顺带修 `剪贴板→剪貼板`、`老板→老闆` 等误转 |
| 对手预览 | 移除 `ArenaUI.Opponent.cs` 与全部入口（配置界面「对手配置（只读）」、锦标赛设置「对手」按钮） |

验证：`dotnet build` 0 警告 0 错误；`tests\engine` 与 `tests\conditions` 均 `ALL OK`；离线转换校验 57 条样例 `bad=0`、幂等。
DLL C53F091A…4390682，421376 字节。

## 4.23.0 七项体验改进 + 锦标赛中途改配置会带进后面几场

| 项目 | 内容 |
|---|---|
| 动作抑制 | 自动出招调用新版 `CombatActionController.IsActionSuppressed`，被封招的动作不再硬出 |
| 战报 | CSV 新增两列「可用动作」（嘴/捅/暗/揍/绝） |
| 战绩统计 | 新面板：总场次 / 左侧胜率 / 平均回合 / 最近 30 场，数据 `plugins\CricketArena\stats.txt`，与战报开关无关 |
| 配置分享 | 「方案」面板「导出文本 / 从剪贴板导入」（`CA1` 文本格式） |
| 锦标赛 | 新增赛制「小组赛+淘汰」（小组单循环 → 每组前 2 进单败）；新增「对手配置（只读）」预览 |
| 性能 | 装备目录持久缓存，不再每次进战斗场景重新扫描 |
| 快捷键 | 进入竞技场 / 暂停继续 可配置，存 `ui.cfg` 的 `key.enter` / `key.pause` |
| 锦标赛配置 | 点「开战」时把当前双方配置写回对阵表（`SyncTournamentBuildsIfNeeded`），中途改的天赋/词条/助战会带进后面几场 |

验证：`dotnet build` 0 警告 0 错误；`tests\engine`（新增 `GroupsKnockout` 断言，4/8/16 强 × 100 seed）与 `tests\conditions` 均 `ALL OK`；
DLL 18BDE58B…AA45CB1，424960 字节。

## 4.22.4 适配游戏新版本（release_1.0.6001.2）

原游戏更新后（`globalgamemanagers` 422044 字节、`Mortal.Combat.dll` 626688 字节），做了三层校验并重新发布：

| 校验 | 方法 | 结果 |
|---|---|---|
| 源码用到但不存在的接口 | Mono.Cecil 扫 `[HarmonyPatch]`/`AccessTools` 目标（27 类型 21 成员） | 全部存在 ✅ |
| 属性 / 私有字段 | 88 项深查（含 `_hpBar` `_normalImage` `_gameTimeData` 等） | 全部存在 ✅ |
| 二进制引用 | 已编译 DLL 的 292 处游戏侧引用逐条解析 | 全部可解析 ✅ |

- 新版游戏**移除**的 `CombatActionController.SetActionCost`/`SetConsumeAllStamina`、`CombatStat.FloatMaxHealth`/`FloatMaxStamina`、
  `CombatManager.Update`，本 MOD 一个都没用（grep 计数 0）；新增的 `IsActionSuppressed`/`IsPrimaryVariant`/`SetActionCostOverride`
  等接口暂未使用（后续可用来让「禁绝招 / 只准嘴攻」更贴合新版动作变体逻辑）；
- 插件目录里两个 DLL 会互相盖（BepInEx「跳过旧版本、只加载新的」）→ 已清理为单文件，并移除旧路径残留的
  `plugins\CricketArena\custom_builds.json`（真正的自定义人物在 `BepInEx\config\lom.cricketarena_custom_builds.json`）。

战斗准备就绪前不再露出战斗场景

- `WrapStartRound` 在把 `Phase` 标成 `ArenaPhase.Preparing` 的同时打开场景遮罩（`SceneVeil = true; VeilUntil = now + 15f;`），
  准备流程在 `ApplySceneVisuals` + `SetCharactersVisible(true)` + `PlaySelectedMusic()` 之后才 `SceneVeil = false`。
- `ArenaUI` 不再按固定时间提前撤遮罩：只认准备流程的解除，另有 15 秒兜底（触发时打
  `[arena] 场景遮罩兜底解除（准备流程可能没走到收尾，phase=…）`）。
- 换场瞬间仍保留 1 秒遮罩盖住空场景，之后配置界面正常可见。

## 4.22.2 锦标赛每场前回到配置界面

- `ArenaRuntime.Tournament.cs` 的 `BeginTournamentMatch()` 里 `_autoStart = !squadPreview;` 改成 `_autoStart = false;`，
  并清掉 `_startRequested` / `SkipConfigNext` / `_rematchPending`：
  单人赛每场开打前都会停在配置界面（可换人、调数值、加天赋/词条/助战、换场景音乐），点「开  战」才开打。
- 打完一场：结算界面停 8 秒 → `ContinueTournamentIfDue()` → 下一场的配置界面。
- 小队锦标赛原本就是这样，现在两种赛制一致。

## 4.22.1 修「锦标赛加天赋/词条后卡死在战斗界面」+ 对阵图胜者显示

- **卡死根因**：`WrapStartRound` 里 `_autoStart` 在准备开始前就被消费掉，而 `Phase` 直到准备结束才变 `Fighting`；
  `ArenaUI.cs:274` 的「配置界面未开战就暂停」只看 `Phase == Configuring`，于是准备协程跨的每一帧都把 `Time.timeScale` 压回 0，
  血条动画（`Time.deltaTime` 驱动）与 `DecreaseBackAmount` 里的 `WaitForSeconds` 全部停住 → 卡在准备界面；
  动作面板要等 `StartRound` 完成才显示 → 自动出招不启动 → 彻底停住。
- **修复**：① 准备阶段前面插入 `Phase = ArenaPhase.Preparing;`，界面层不再抢 `timeScale`；
  ② `WaitStatUi` 超时后调用 `ForceBarInstant`，直接把血条/气力条的 `fillAmount` 设成目标比例（游戏自己的 `StartRound` 也在等同一个协程）；
  ③ `TryAuto` 里加 `TickAutoTimeScale()` 看门狗：战斗中出现 `timeScale=0` 超过 1.5 秒（非暂停）自动恢复倍速。
- **对阵图**：`ArenaUI.Bracket.cs` 的单败淘汰列把 `x.Slot == (i >> 1)` 改成 `x.Slot == i`，胜者不再重复、其余正常显示「待定」。

## 4.22.0 修「点开始比赛后卡在战斗准备界面」

- **症状**：锦标赛中途给左右人物加天赋 / 词条后点开战，卡在战斗准备界面；日志停在
  `[arena] apply: update stat`，没有任何异常。
- **根因**：`CombatActionController.UpdateStat()` → `CombatStatUI.UpdateHealth()` →
  `CombatStatBar.Setup(value, max)` 用 `value / max` 算填充比例（`max` 是
  `CombatStatItem.FinalValue`）。天赋 / 词条 / 装备把上限算成 **0**（除以 0 = +∞）或压低到
  低于当前值（比例 > 1）时，`IncreaseNormalAmount` 的
  `while (_normalImage.fillAmount < newAmount)` 追不上（`fillAmount` 被 Unity 夹在 0~1），
  协程永远不返回 → 准备流程停住。
- **修复**（`ArenaRuntime.cs`）：
  1. `GuardBarValues(CombatStatController, tag)`：上限 < 1 时用
     `SetBaseValue(1 - ModifyValue)` + `UpdateFinalValue()` 兜底，并把当前气血 / 气力夹进
     `FinalValue` 以内；
  2. `WaitStatUi(ctl, tag, 2f)` + `WrapStatUi`：血条刷新限时等待，超时 `StopCoroutine` 并继续；
  3. 日志新增 `[arena] bars L cur/max mp … R …`。

## 4.21.9 修「锦标赛中途换人 / 加词条助战后比赛打不下去」

- **原因**：锦标赛中途点「更换配置」后，`ReportTournamentResult` 设的 8 秒「自动开下一场」定时器
  仍在跑（`ContinueTournamentIfDue`）；玩家正在编辑时被强制换场，或自己开的一场被
  `OnGameOver` 当成赛事对局写进对阵表（胜者对不上 `Bracket.Current`，`TournamentEngine.Report`
  直接 return）——赛事就停在那里。
- **修复**：
  1. `ChangeBuild()` 在 `TournamentActive` 时把 `TPending = false`，配置界面打开期间不再自动开打；
  2. `ContinueTournamentIfDue()` 在 `Phase == ArenaPhase.Configuring` 时直接 return；
  3. `OnGameOver` 的锦标赛分支增加 `TMatchStarted` 条件——只有真赛事对局才写对阵表；
     非赛事对局打完会重新 `TPending = true`（3 秒）把赛事续上；
  4. 新增 `ArenaRuntime.ResumeTournamentWithCurrentBuilds()`：把当前左右配置写进这一场
     （`SyncMatchBuilds`）并立刻开打；配置界面底部按钮在锦标赛待打时显示「继续锦标赛」；
  5. 新增 `TickTournamentWatchdog()`：既无待打比赛也无进行中对局且停在结果界面 6 秒 → 自动续上。

## 4.21.8 取消锦标赛设置界面的 1 / 2 / 3 快捷键

- 删掉 `ArenaUI.cs` 键盘处理里 `kb.digit1Key/digit2Key/digit3Key` 调 `PrepareTournamentSetup(4/8/16)` 的三行 ——
  以前按 1/2/3 会直接改规模并重排参赛者，输入框打字时极易误触（`wasPressedThisFrame` 不看输入焦点）；
- 保留 `R`（按当前规模重新随机填充）、`Enter`（开始比赛）、`Esc`（关闭设置）。

## 4.21.7 修「锦标赛选人时点到背后的设置」

- **拖动标题栏也遵守禁用状态**：`UiTheme.HandleDrag` 开头加 `if (!GUI.enabled) return;` ——
  以前弹层打开时点背景窗口标题栏仍会拖动它（`GUI.enabled` 只对按钮/输入框有效，拖动是手写事件处理）；
- **关闭弹层后 0.2 秒吞点击**：`DrawTournamentSetup` 记录 `_overlayClosedAt`，
  弹层关闭后 0.2 秒内 `GUI.enabled = false` 并 `Event.current.Use()` 掉这次 `MouseUp` ——
  选人窗口是在「同一次鼠标抬起」时关闭的，抬起事件原本会落到同坐标的设置按钮上（规模/随机填充/赛制被顺手改掉）；
- **弹层判定补全**：`overlayOpen` 加上 `_queueTarget >= 0 || _condBuild != null`（连战队列、条件编辑器也是弹层）。

## 4.21.6 修「开启繁体后部分文字丢失」

- **根因**：`UiLang.T()` 逐字转换时，先把「第一个被替换的字」写进新字符串，**却漏了它前面的原有字**。
  于是 `字体缩放 → 體縮放`、`界面设置 → 設置`、`默认 1.0 → 認 1.0`、`全部类型 → 類型`——看起来像缺字，其实是转换时把前缀丢了；
- **修复**：建 StringBuilder 时先 `sb.Append(s, 0, i)` 拷贝前缀；离线用 43 组界面文案回归（长度不变、繁体幂等，`bad=0`）；
- **附带修复**：`UiTheme.SetLanguage()` 取代 `Ensure()` 里每帧比较 `UiLang.Traditional` 的写法，字体与样式只在语言真的切换时重建
  （此前日志里能看到 `[lang] 界面字体 = …（繁体/简体）` 每帧交替刷新）。

## 4.21.5 修复开繁体时部分文字丢失（字体缺字）

- **原因**：Unity 的字体没有某个字形时会直接画成空白 —— 繁体的字形（個/為/這/麼…）如果不在游戏字体里就是「字丢了」；
- **修复**：`UiTheme.PickFont(bool traditional)` 按当前语言挑字体：
  先用 `Font.HasCharacter` 逐字检查「本 MOD 要画的字」（`UiLang.ProbeChars()`：441 个映射目标字 + 全量表抽样 + 常用繁体字），
  游戏自带字体按名称打分优先（`SourceHanSerifTC` > `SourceHanSerif` > `DFT` > `Han`），全都不行就退回系统动态字体
  （`PMingLiU`/`MingLiU`/`Microsoft JhengHei`/`Microsoft YaHei`/…）；
- 切换语言时 `UiTheme.Ensure()` 发现 `_fontTraditional` 变了就重选字体并 `Build()` 重建全部样式（`_derived` 缓存一并清掉）；
- 日志会打一行 `[lang] 界面字体 = <名字>（繁體，无缺字）`；万一仍缺字会改成警告并列出缺的字，便于定位。

## 4.21.4 界面设置新增简繁切换

- 界面设置面板顶部新增「界面语言」：**简体中文 / 繁體中文**，点击即时生效（`UiLang.SetTraditional`）；
- 只转换画到界面上的文字：`UiLang.Patch.cs` 用 Harmony 拦 `UnityEngine.GUI` 的 Label/Button/Box
  字符串与 `GUIContent` 重载，只在 `ArenaOverlay.OnGUI` 绘制期间（`UiLang.Active`）生效，
  同帧其它 MOD 与游戏自身 IMGUI 不受影响；
- 转换表由 `probe/gen_lang.py` 用 OpenCC `s2tw` 生成：本 MOD 字面量按上下文多数表决（`SrcChars/DstChars`）、
  一简对多繁用 45 条短语表（只准/隻、制作/製作、复制/複製、重复/重複、准备/準備…），
  外加 2782 字全量兜底（`FullSrc/FullDst`），游戏里的人名/天赋名也能正确转；
- 选择持久化到 `ui.cfg` 的 `lang=t/s`；不改存档、角色 key、配置文件键名与日志。

## 4.21.8 正式稳定版（晋升）

2026-11-21 晋升：把开发版 **4.21.8** 提升为正式稳定版，回退目标同步为 4.21.8。
4.21.8 = 4.21.3 稳定版 + 简繁切换（4.21.4）+ 字体修正（4.21.5/4.21.6）+ 锦标赛选人点击穿透修复（4.21.7）+ 取消 1/2/3 快捷键（4.21.8），
不包含 4.21.9~4.22.3 的锦标赛续赛/血条/遮罩改动。

| 项目 | 结果 |
|---|---|
| 回退 DLL | `release\rollback\CricketArena.dll` = 4.21.8（SHA256 `71CF7DAC…D402984E`，399872 字节） |
| 回退脚本 | `rollback.ps1` 顶部文字改为 v4.21.8 |
| 稳定包 | `CricketArena_4.21.8_stable.zip`（405347 字节，SHA256 `9E416540…5719E65`） |
| 旧稳定版 | 4.21.3 备份在 `release\_stable_backup_4.21.3\`（`2A32C949…AF0161CB`，361984 字节） |

晋升理由：用户实测 4.22.x 的锦标赛流程仍有反复，回退到 4.21.3 稳定版后又发现简繁切换、选人点击穿透、1/2/3 误触这三项体验修复丢失，
因此把「稳定版 + 这三项（及其依赖的字体修正）」定为新的正式稳定版，兼顾稳定与体验。

## 4.21.3 正式稳定版（晋升）

2026-11-20 晋升：把开发版 **4.21.3** 提升为正式稳定版，回退目标同步为 4.21.3。

| 项目 | 内容 |
|---|---|
| 回退 DLL | `release\rollback\CricketArena.dll` = 4.21.3（SHA256 `2A32C949…AF0161CB`，361984 字节） |
| 回退脚本 | `rollback.ps1` 顶部文字改为 v4.21.3 |
| 稳定包 | `CricketArena_4.21.3_stable.zip`，与开发包 `CricketArena_4.21.3.zip` 内容一致 |
| 旧稳定版 | 4.17.5（329216 字节 `372BB5A1…C5FA872`）已备份到 `release\_stable_backup_4.17.5\` |

晋升理由：4.21.0~4.21.3 连续修掉了「进不了战斗」「标题一直读取中」「HarmonyX 泛型补丁警告」「每帧 GUIStyle 分配」等问题，
并已实机验证从标题进入、打完、返回标题的完整闭环。

## 4.21.3 彻底修复「从竞技场返回后标题一直读取中」

- **根因 a（存档异常打断战斗初始化）**：原版 `CombatManager.Start` 第一件事是 `AutoSaveBattleData()`；
  竞技场里存档数据不完整（无存档时 `PlayerStatManagerData.Save`、已读档时 `ShopDatabase.Save` 都可能空引用），
  异常让 `Start` 协程当场中断。4.21.1/4.21.2 试过「已读档就让咖啡伴侣的写盘闸门兜住」，实测挡不住，
  现已改回：**竞技场内 6 个存档入口一律由本 MOD 拦下**（`SetSaveGuard`）。
- **根因 b（Loading1 残留）**：回标题时若已有一份 `Loading1` 场景，`LoadNewScene("Title")` 会再叠一份，
  而 `TitleManager.Start()` 的 `UnloadLoading()` 只按名字关一份，剩下的把标题永久盖在「讀取中」上。
  现在离开竞技场改走 `LeaveToTitle()`：先 `CleanupLoadingScenes("before-title")` 卸掉残留并清空
  `SceneController._currentLoadingScene`，切到标题后延迟 ~1.4s 再清一次（`after-title`）。
- 顺带：`CleanupLoadingScenes` 不能在带 catch 的 try 里 yield（CS1626），先收集 Scene 列表再逐个卸。

## 4.21.2 修复「从竞技场返回标题画面卡住」（4.21.1 回归）

**现象**：在选人界面点「退出 → 确定返回」后，标题画面载入但卡住/黑屏。`Player.log` 里是
`NullReferenceException at PlayerStatManagerData.Save ← SaveSystem.CreateSaveData ← AutoSaveData ← AutoSaveBattleData ← CombatManager.Start`。

**根因**：4.21.1 的「已读档」判定看的是 `_gameTimeData` 是否为空，但它在启动时就有值；真正为空的是
`_gameTimeData.GameTime`（只有新游戏/读档才 `new GameTime(...)`，见 `PlayerStatManagerData.cs:353`），
而 `Save()` 第一行就写 `_gameTimeData.GameTime.Year`（`:772`）。判定错成「已读档」→ 不挂写档拦截 →
咖啡伴侣的闸门在 `ExecuteSaveData`（更晚）→ 空引用先把 `CombatManager.Start` 协程打断 → 战斗场景
初始化不完整 → 离开后标题卡住。

**修复**：
1. `Plugin.GameDataLoaded()` 改为检查 `_gameTimeData.GameTime != null`；
2. 新增 `Patch_PlayerStatSave`（`PlayerStatManagerData.Save` 前缀，竞技场内跳过）——咖啡伴侣没补这个方法，
   静态挂载不会引起冲突告警，是「判定再出错也不会打断战斗开始」的双保险；
3. `FindPatchableMethod` 遇到泛型定义直接返回 null（不再尝试补丁），日志里不会再出现
   `IL Compile Error`，`MartialModifyStatEvent.Raise` 的屏蔽按 Info 跳过。

## 4.21.1 修掉日志里的警告（泛型补丁 / 咖啡伴侣误报 / 每帧分配）

- **HarmonyX 泛型补丁警告**：`Plugin.TrySilenceEvent` 原来按名字取第一个同名方法，正好命中
  `GenericGameEvent<MartialModifyStat>` 上的具体化方法，HarmonyX 会警告「只该补已实现的方法」。
  新增 `Plugin.FindPatchableMethod(Type, string)`：沿基类链找有方法体的声明，遇到泛型具体化时
  改取泛型定义上 `MetadataToken` 相同的方法（对所有具体化生效），警告消失且补丁更可靠。
- **咖啡伴侣的 SaveSystem 冲突误报**：新增 `Plugin.GameDataLoaded()`（反射 `PlayerStatManagerData.Instance`
  与 `_gameTimeData`）。`SetSaveGuard(true)` 在「装了咖啡伴侣 + 它的写盘闸门已挂上 + 已读档」时不再补丁
  SaveSystem —— 文件由它的闸门拦住，同样不会写进 CricketArena 场景键；只有「从标题直接进竞技场」
  （未读档，原版 `PlayerStatManagerData.Save` 会空引用、打断 `CombatManager.Start`）才由本 MOD 自己补。
  与 `CombatManager.GameOver` 那 1 处冲突仍是设计必然（游戏只提供这一个结束信号）。
- **每帧 GUIStyle 分配**：`UiTheme` 新增缓存的 `Hint` 样式（13px + wordWrap），替换 8 处
  `new GUIStyle(UiTheme.Small) { wordWrap = true }`（`ArenaUI.cs` ×3、`ArenaUI.Rules.cs` ×1、`ArenaUI.UiPanel.cs` ×4）。

## 4.21.0 移除爬塔模式

- 删除 `ArenaRuntime.Tower.cs`、`ArenaRuntime.TowerMap.cs`、`ArenaUI.TowerMap.cs` 三个文件；
- 主界面右上角去掉「爬塔」按钮（现在只剩「规则」「界面」），`modalOpen`、面板分发、结算界面的爬塔分支一并移除；
- `ArenaRuntime.cs` 的 `TowerOnBattleEnd` 结算钩子、`Plugin.cs` 的 `TowerLoad()` 启动读取删除；
- 不再生成/读取 `tower.txt`；其它模式（单场 / 连战 / 小队 / 锦标赛 / 规则 / 战报）不受影响。

## 4.20.3 爬塔地图界面重画 + 对手强度重做

- **地图不再被裁切**：格子间距按层数自动缩放（`step = Clamp((h-60)/(层数-1), 34, 84)`，格子 `size = step×0.58`），
  10 层左右一屏排满；层数多时滚轮上下翻，最底层始终完整；
- **连线改成实线**：`TowerRectEdge()` 求方块边缘交点、`TowerLine()` 画实线，不再有碎线/悬空线；
  走过的路线用金色；
- **右侧栏自适应**：图例、位置、状态、银两、提示都用 `CalcHeight` 动态排布，提示只占剩余空间，
  按钮贴底，文字再长也不会被切或压住按钮；
- **对手强度重做**：删掉「基础倍率 × 每层指数成长」（困难 50 层会到 60 倍以上），改成
  `ratio = Lerp(开局 0.75/0.85/0.95/1.05, Boss 前 1.00/1.20/1.40/1.65)`，精英 +8%、Boss +18%；
  再加 `grown = sqrt(当前战力 / 开局战力)`——玩家攒的加强仍然净赚，但对手不会掉队；
  `TowerBuildPower()` 估算战力（hp + def×3 + str×2 + sta×1.5 + 剑/拳/兵/内，不含天赋/装备）。

## 4.20.2 爬塔：14 种事件 / 对手不再固定 / 金币改名银两

- **事件扩到 14 种**：新增破庙躲雨、黑店、山贼拦路、江湖郎中、林中野兽、无名高人、废弃镖局、竹林隐士、阴雨客栈，
  每个事件 2~3 个选项，有得有失（`ArenaRuntime.TowerMap.cs` 的 `TowerEventOpen()`，`TowerEventCount = 14`）；
- **修复每层对手固定**：`TowerEnemy` 原来直接取「强度排序后固定下标」，现在按档位就近**随机**挑（`pickRnd` 用
  `TowerSeed`），同一局不会连续撞同一个人（`TowerLastEnemy`），每局重新掷骰；送天赋/送装备的随机也跟着 `TowerSeed` 走；
- **金币 → 银两**（存档键仍是 `gold=`，老进度兼容）；
- 事件代价改成「此行对手 +N%」（`TowerEnemyBonusPct`，存 `bonus=`，重开新爬塔清零），地图右侧显示该加成，
  不再改设置面板里的敌人百分比。

## 4.20.1 爬塔地图连线重做 + 流程稳定性

- **连线不再交叉**：相邻两层按横向比例切成「连续、不重叠」的区间对接，一个节点最多连出 2 条线，
  不再有穿过好几层的长斜线，也不再有一格连出三四条；
- **层宽平滑**：相邻两层节点数最多差 1，Boss 前一层收窄成 2 个，视觉上像一棵连贯的树；
- **虚线两端留空**：不再压到节点方块上；
- **修复卡流程**：休整/宝箱的加点面板打不开、商店买空后无法离开、事件送的加点面板不显示、
  商店/事件面板背后仍能误点地图格子；加点候选为空时给「继续」按钮兜底。

## 4.20.0 爬塔改成「地图分支」模式（杀戮尖塔式）

- **新文件**：`ArenaRuntime.TowerMap.cs`（地图数据与逻辑）、`ArenaUI.TowerMap.cs`（地图 overlay 与子面板）；
- **节点类型**：战斗 / 精英战斗 / 商店 / 事件 / 休整 / 宝箱 / Boss（最后一层）；
  地图分层、虚线相连的节点才是下一步可选的分支，第 0 层三选一，最后一层 Boss；
- **战斗奖励**：胜利给金币（普通 `32+层*8`、精英 `70+层*12`、Boss 160）+ 原有加点三选一；
  精英多 1 个选项、休整 +1、宝箱 +2（上限 7）；精英 / Boss 敌人额外 ×1.22 / ×1.45；
- **商店**：3 件商品（词条 55 / 天赋 45 / 装备 55 / 助战 60 / 数值 32 起，价格随层数上涨），金币不足时按钮禁用；
- **事件**：路遇乞丐 / 荒废营地 / 苦修石碑 / 江湖赌局 / 无名剑冢，各两个选项（给或扣金币，或直接换加强）；
- **持久化**：`tower.txt` 新增 `gold= / layer= / node= / cleared= / map=`，退出重进可接着走（事件不存档，重进会重新掷）；
- **接线**：右上角按钮在爬塔进行中变「爬塔地图」；`TowerStartNew` / `TowerResume` 都先进地图；结算界面在地图阶段直接画地图。

## 4.19.7 重新排版爬塔界面（文字/按钮不再被裁切）

- 标题行拆成两段：「爬塔敌人属性（百分比 50~300）」+ 右侧「每层奖励：2 / 3 / 4 / 5 选 1（按难度）」，不再被窗口右边缘切断；
- 底部说明固定贴底（`win.yMax-112`，高 80，`wordWrap`），不再压住「开始新爬塔 / 继续上次进度」按钮，也不会被下边缘裁一半；
- 按钮宽度：「继承上次增强（推荐）」230、难度按钮 104×4、`-`/`+` 44、「开始新爬塔 / 继续上次进度」176×2，文字全部完整；
- 窗口 `h = Min(640, vh-24)`、`w = Min(700, vw-40)`，行距 34（属性三行）/ 38（其它）。

## 4.19.6 修复词条「偏执」（不生效 → 毅力次数 +3）

- 原因：`B4104`（毅力）是「次數」型状态效果（type=4、rounds=1、不可重复），`AddStateEffect("B4104", 0)` 三次等值叠加在很多情况下不会把 `RemainRounds` 抬到 +3；
- 修复见 [ArenaRuntime.PianZhi.cs](source/ArenaRuntime.PianZhi.cs)：先记原值，再叠 3 次，最后兜底
  `want = 原值 + 3`，`次數` 型把 `ge.RemainRounds` 抬到 `want`、脚本化计数把 `DisplayCount` 抬到 `want`，并 `UI.UpdateEffect()` 刷新显示；
- 日志：`[special] 偏执 生效（无条件）：对手 X，毅力次数 N → M（叠加 3 次，兜底补足）`。

## 4.19.5 文字遮挡 / 爬塔面板误触 / 每局奖励固定

- **文字被「关闭」压住**：爬塔面板底部「进度保存在 tower.txt」改为 `Rect(x, win.yMax - 72f, win.width - 240f, 44f)`，
  「关闭」移到右下 `win.xMax - 140f`；规则面板窗口 `Mathf.Min(380f, vh - 40f)`，
  「战报会写到 …」改到 `win.yMax - 100f`，与 `win.yMax - 44f` 的关闭按钮分离；
- **爬塔面板误触背景**：`DrawConfig` 的 `modalOpen` 增加 `_rulesPanel || _towerPanel || _towerPoolPanel`
  （原来只含选人/场景/音乐/锦标赛/界面面板），打开这些面板时 `GUI.enabled = false`，点击不再穿透到后面的角色列表；
- **每局奖励固定**：`TowerBuildOptions()` 原来用 `new System.Random(TowerFloor * 104729 + 7)`（只和层数有关，必然固定）；
  新增 `TowerSeed`，`TowerStartNew()` 里 `unchecked(Environment.TickCount * 31 + Guid.NewGuid().GetHashCode())` 重新掷，
  随机源改 `TowerSeed * 7919 + TowerFloor * 104729 + 7`，存 `tower.txt` 的 `seed=`；
  同一局同一层仍固定（关面板重开不会刷出别的奖励）。

## 4.19.4 爬塔「继承上次增强 / 完全重新开始」切换

- **切换按钮**：爬塔面板新增「重新爬塔」一栏 ——
  「继承上次增强（推荐）」= 新爬塔以上次那身（天赋/武学/装备/助战都算）角色为起点；
  「完全重新开始」= 回到上次爬塔开始前的配置；
- `TowerCarryOver`（默认开）存 `tower.txt` 的 `carry=1`；起点存 `origin=`（`TowerOrigin`），重启游戏后仍有效；
- `TowerStartNew()`：继承 → `TowerHero.Clone()`；全新 → `CleanLeft()`（LeftBuild 若已被爬塔角色覆盖则退回 `TowerOrigin`）；
- 新增 `TowerRestoreLeft()`：通关 / 失败 / 放弃后把 LeftBuild 还原成爬塔开始前的配置，不再永久覆盖左侧配置；
- `Plugin.Awake` 增加 `ArenaRuntime.TowerLoad()`：难度、层数、敌人属性百分比、对手池、继承开关启动即恢复。

## 4.19.3 爬塔奖励随难度 + 指定对手池 + 修复「自动下一项」

- **奖励数量随难度**：简单 2 选 1、普通 3 选 1、困难 4 选 1、噩梦 5 选 1（`TowerOptionCount = 2 + 难度`）；
- **指定对手池**：爬塔面板 →「编辑对手池」，勾选的人才会出现在爬塔里（一个都不选 = 全部角色），
  池内仍按强度递增挑选；保存到 `tower.txt` 的 `pool=...`；
- **修复「自动下一项」**：原来只在普通单场结算末尾推进场景/音乐，连战 / 小队 / 锦标赛 / 爬塔会因为提前 `return` 而失效；
  现在把 `AdvanceAutoNext()` 挪到 `OnGameOver` 最前面，每场结算只推进一次，所有模式一致。

## 4.19.2 爬塔模式完善（难度 / 敌人属性 / 流程修复）

- **4 档难度**：简单 ×0.85 / 普通 ×1.00 / 困难 ×1.18 / 噩梦 ×1.35（对手基础强度），
  每层再乘 1.04 / 1.06 / 1.09 / 1.12（难度越高成长越快）；
- **爬塔敌人属性预设**：血量 / 攻击 / 防御 三项百分比（50~300%），先设好再开始；
  实际强度 = 难度基础 × 层数成长 × 对应百分比；
- **修复「准备界面一闪战斗场景」**：开始下一层的启动序列改为与「重打」完全一致（`ReloadCombat` 前后各设一次标记），
  并去掉准备期间触发的「返回配置」（`TowerReturnPending` 整段删除）；
- **修复「打完一层跳出选人界面」**：过关后**停留在战斗结算界面**，就在结算里显示「第 N 层通过 → 三选一」，
  选完立即进入下一层；失败/通关时同一界面给「返回配置 / 再爬一次」；
- 难度、三项百分比、层数、当前层、最高层一并写入 `tower.txt`。

## 4.19.1 修复主界面底部文字与控件重叠

截图里的「装备页：显示全部类型」压在「助战上限 − 3 ＋」上，是因为状态提示原来和按钮画在同一行。
修复：
- 状态提示改为**单独一行**（横跨窗口，位于最底部），不再压到任何按钮/数值；
- 侧栏底部与按钮行同步上移（`bottom -92`、`by -86`），给状态行留出高度；
- 「助战上限」控件在窄窗口下自动左移，避免与右侧「爬塔 / 规则 / 界面」三个按钮叠字。

## 4.19.0 新模式：循环赛 / 规则修饰符 / 战报 CSV / 爬塔

| 模式 | 入口 | 说明 |
|---|---|---|
| **循环赛** | 锦标赛设置 → 赛制 → 循环赛 | 单循环人人对打（n(n-1)/2 场），胜场排名 + 布霍尔茨决胜；对阵区显示积分表 |
| **BO3 / BO5** | 「方案」→ 三局两胜/五局三胜 | 原本就有，沿用；锦标赛与单场都生效 |
| **规则修饰符** | 主界面右上「规则」 | 禁绝招/禁备揍/禁捅人/禁暗器/禁嘴攻/只准嘴攻，对双方自动出招生效；写 ui.cfg `rules` |
| **战报 CSV** | 「规则」面板里的战报开关 | 每场写到 `reports/battle_日期.csv`：每回合双方动作、血量/上限、气力/上限、胜负 |
| **爬塔** | 主界面右上「爬塔」 | 3~50 层（默认 10），用左侧配置当主角逐层打强敌（全属性 +6%/层，每 2 层送天赋、每 3 层送装备），每层通过后从 3 个随机加点里选 1 个（词条/天赋/装备/助战/数值），进度存 `tower.txt`（不碰游戏存档） |

实现：
- `Tournament.cs`：`TournamentFormat.RoundRobin` + `BuildRoundRobin()`（circle 轮转排程）+ 积分/名次；`Next()/Report()` 与瑞士轮同构；
- `ArenaRuntime.Rules.cs`：`ArenaRuleFlags` + `PickWeightedAction` 过滤 + `ApplyRules`（左右自动出招都套）；
- `ArenaRuntime.Report.cs`：`ReportReset/ReportAction/ReportTick/ReportFinish`，挂在 `WrapStartRound`、`ActionRoundHandle`、`GetEnemyAction`、`AutoPick`、`OnGameOver`；
- `ArenaRuntime.Tower.cs` + `ArenaUI.Rules.cs`：爬塔状态机、对手生成、加点三选一、`tower.txt` 读写、两个新面板；
- `ArenaData.BuildToLine/BuildFromLine` 供独立存档复用配置序列化。

## 4.18.6 装备页精简 + 默认显示全部装备类型

- 装备行只保留「效果：…」，**去掉原版简介**（简介在本体装备面板里仍可查看）；
- 装备效果已确认都能正常运行，因此「装备页显示」默认改为**全部类型**；
  只想看常用的（防具 + 暗器·平射/抛射 + 陷阱）可在「界面」设置切「仅常用类型」，写入 `ui.cfg` 的 `equipall`。

## 4.18.5 装备的「血毒/神经毒/捅人伤害/备揍减免」等接上战斗数值

装备的「决斗关联数值」里有一批战斗专用词条，之前只识别体力/内力/刀剑等属性名，这些词条认不出就被跳过。现已补齐并接到真正的战斗字段：

| 效果文字 | 落到 | 字段 |
|---|---|---|
| 血毒 +X | 武器血毒值（命中附加毒） | `CombatStat.WeaponPoisonValue` |
| 神经毒 +X | 武器神经毒值（麻痹） | `CombatStat.WeaponParalyzedValue` |
| 捅人伤害 +X | 捅人伤害加成 | `CombatStat.AttackDamageAddition`（`GetAttackBaseDamage` 直接相加） |
| 备揍减免 +X | 备揍减免 | `CombatStat.DefenceAddition`（`GetBaseDefence` 直接相加） |
| 暗器伤害 / 武器伤害 +X | 暗器伤害加成 | `CombatStat.WeaponDamageAddition` |
| 命中 +X / 骰子 +X / 攻击骰 +X | 命中、骰子 | `WeaponHitAddition` / `WeaponDiceAddition` / `AttackDiceAddition` |

同时修正关键词优先级：「神经毒」不再被「毒」抢走、「暗器伤害」不再被「暗器」抢走、「抗毒/抗麻」优先于「毒/麻」。
装备页默认范围改为「防具 + 暗器（平射/抛射）+ 陷阱」（这些能正常生效），其余仍可在「界面」里切「全部类型（实验）」。
debug 下 `[equip] 关系 …："血毒 +5" 值=5 → 识别=武器血毒值` 可直接核对识别结果。

## 4.18.4 修正「气力」覆盖语义 + 装备页默认只显示防具

**气力**：数值页的「气力」改成只改**上限**（标签改为「气力上限」）。以前把 50 调到 100 会同时把
默认气力/开局气力设成 100 → 开局满气；现在开局气力仍按角色自身默认值（过低时按上限 1/3 兜底），
上限调低则自动夹取。

**装备页范围**：默认**只显示防具**（唯一能稳定作用到战斗数值的类型）。近战武器/暗器/陷阱/制毒的效果
在原版是武器预制体与发射物行为（`WeaponReferenceData`），竞技场不重建武器 → 改了装备也不生效，故默认隐藏。
「界面」设置新增「装备页显示」开关（仅防具（推荐）/ 全部类型（实验）），持久化在 `ui.cfg` 的 `equipall`。

另：制毒类的「毒」「麻痹」声明数值会尝试补到武器毒/麻痹值（仅当游戏管线没给到时）。

## 4.18.3 修复进入战斗准备界面卡死 + 非防具类装备不生效

**卡死**：装备目录为空时会**每帧**全量扫描 `Resources.FindObjectsOfTypeAll<UpgradeItemData>()`（`EnsureEquipCatalog` 在 OnGUI 里），
再叠加逐件求值效果文本 → 界面直接卡住。修复：
- `EnsureEquipCatalog` 限流：最多 3 次、间隔 2 秒；数值计算里不再触发补扫；
- 「只列有数值效果的装备」的过滤从 `BuildEquipCatalog` 挪到列表构建（`ListCached` 有缓存，不会每帧重算）；
- 装备状态快照只记被选中的那几件（`Snapshot.CaptureUpgradeItems` 不再全量扫描）。

**非防具类装备不生效**：原版装备加成有两条来源——「等级 → 旗标 → 战斗数值」（防具走的这条），
以及装备自己声明的「决斗关联数值」（`CombatRelationItem`，武器/暗器类多数只写这套）。4.18.3 起：
- 新增 `ApplyEquipDeclared()`：按等级把声明数值换算出来，识别效果文字里的属性名
  （体力/内力/轻功/修养/嘴力/命运/防御/道德/性情/处世/刀剑/拳掌/暗器/内功/抗毒/抗麻/心相/气血上限/气力上限），
  **只在该属性游戏管线没给到（增量为 0）时才补**，避免与防具重复；
- 统一「基线 + 装备增量 + 声明数值」的算法，赵活与 NPC 一致。

## 4.18.2 装备加成对所有角色生效 + 只列真正有数值效果的装备

**问题 1**：防具只对「赵活」生效，其他角色选了没反应。
原因：装备加成走的是**全局（玩家）数值管线**，而 NPC 的体力/气力最后会被自己的原始数值覆盖回来。

**修复**：对非赵活角色，先算一份「不带所选装备」的基线，再算「带装备」的数值，取差值得出装备增量，
最后加到该角色的战斗数值上（体力/气力/体魄/内力/轻功/防御/刀剑/拳掌/暗器/抗毒/抗麻/心相…）。
现在**所有角色都吃同样的装备加成**。

**问题 2**：近战武器、暗器类装备选了没效果。
原因：这类装备在原版决斗里是靠武器预制体/发射物（`WeaponReferenceData`）起作用，不是数值链路；
竞技场里改装备状态不会重建武器，所以单纯「选上」没有意义。

**修复**：装备页现在**只列「决斗里有数值效果」的装备**（用装备自己的决斗关联数值判断），
暗器/陷阱/纯外观类不再列出，避免误导；日志会显示 `跳过无决斗数值的 N 件`。
若某件装备选上后数值仍无变化，日志会给出 `[arena] 装备「XXX」在这次决斗里没有产生任何数值变化`。

## 4.18.1 修复装备效果不生效 + 列表直接显示效果

**问题**：4.18.0 选上装备后只有名字变了，防具不涨血量、其它属性也不动。

**原因**：原版装备的加成链是「装备等级 → 旗标 → 战斗数值曲线」——真正改数值的是升级时的
`UpgradeItemLevel.ModifyFlag()`（改旗标），4.18.0 只改了 `CurrentLevel` 和「当前装备」key，没套旗标，所以没效果。

**修复**
- `ApplyEquipFlags()`：按选中等级把每一级的 `ModifyFlag()` 依次套上（等价于原版逐级升级）；
- `Snapshot.TrackFlag()` / 还原：把被动到的 `FlagData.State` 原值记下来，算完在 `finally` 里还原，**不污染存档进度**；
- 装备列表第二行改为「**效果：氣血 +80、防禦 +12**」——用装备自己的决斗关联数值（`CombatRelationItem` 的
  `UpgradeItemStatConvertData` 按等级求值 + 本地化模板）算出来，选之前就能看到会加什么，后面再跟原版说明；
- 新增 `debug.flag` 诊断：`[equip] <key> LvN 旗标 <flag>=<value>` 与
  `[equip] 战斗加成 _playerXXX 第N组 FlagDataRateConvertData flag=… rate=…`，可判断战斗数值到底读旗标还是读装备等级。

## 4.18.0 选人界面新增「装备」页（原游戏自带的开发装备）

标签页顺序变成：**天赋 / 武学 / 装备 / 助战 / 数值 / 词条**。

**列什么**：原版「開發項目」里能在战斗里用的 7 类装备——防具、近战武器、暗器·平射、暗器·抛射、陷阱、制毒、炼丹
（乌蚕宝衣、彼岸仙香这类都在里面）。名字与说明直接读游戏本地化（`Equip/Name/<key>`、`Equip/Desc/<key>`），行内显示类型标签与等级。

**怎么用**：每种类型只有一个槽位（原版就是如此），所以选新装备会自动顶掉同类型的旧装备；点「选」默认装到**满级**，
之后用 −/+ 调等级，点「×」卸下。选人页底部摘要和人物卡片显示「装备 N 件」。

**怎么生效（关键）**：在计算该角色战斗数值之前，临时把选中的装备换成指定等级、并设为「当前装备」，
让原版那套「装备等级 → 战斗数值」的转换曲线（`UpgradeItemStatConvertData`）把它算进去；算完在 `finally` 里立刻还原，
**不写存档、不影响原版**。左右两侧各自独立：左边选什么只影响左边那次计算，右边同理。

**实现要点**
- `ArenaData`：`Equips` 目录（扫描 `Resources.FindObjectsOfTypeAll<UpgradeItemData>()`，按 `ItemType` 过滤、按类型+名字排序），
  `EquipInfo`（Key/Name/Desc/TypeName/MaxLevel）；`EnsureEquipCatalog()` 支持从标题进入时资产晚加载后补扫；
- `FighterBuild.Equips`（key → 等级）+ `Clone` + 自定义配置序列化（行尾追加第 14 段，旧存档照常读取）；
- `ArenaData.Compute`：`ApplyEquips()` 换装备 → `SetPlayerStat` → `Snapshot` 还原（等级/点数/已开发 + 七条「当前装备」字符串全量快照）；
- `ArenaUI`：新页签 + `DrawEquipList()` + `SetEquip()`（同类型互斥、默认满级）。

**已知限制**：装备的**数值**效果会算进战斗数值；装备自带的武器/发射物外观仍沿用角色预制体自身的配置
（那部分由 `WeaponReferenceData` 在模型上决定，不随临时装备改动）。

## 4.17.5 正式稳定版（晋升）

2026-11-18 晋升：把开发版 **4.17.5** 提升为正式稳定版，回退目标同步为 4.17.5。

| 项目 | 值 |
|---|---|
| DLL | `CricketArena.dll` 329216 字节，SHA256 `372BB5A1…C5FA872` |
| 回退 DLL | `release\rollback\CricketArena.dll` = 4.17.5（同一份，哈希一致） |
| 回退脚本 | `rollback.ps1` 顶部文字改为 v4.17.5 |
| 稳定包 | `CricketArena_4.17.5_stable.zip`（SHA256 `77FD688D…5CA8E849`），与开发包同内容 |
| 上一稳定版 | `CricketArena_4.15.5_stable.zip` 保留未删 |

从 4.15.5 到 4.17.5 这一轮修的东西（详见下方各节与 [RELEASE_NOTES.md](RELEASE_NOTES.md)）：
存档安全（不再改存档 / 配置原子写）、`once` 词条、自动出招卡死与重复结算、时间缩放还原、
咖啡伴侣 3.7.x 的冲突与「进不了战斗」回归、界面对齐/性能、赵活出招权重（五动作等权）、
武学授予天赋生效、天赋上限 16→32 可调。

## 4.17.5 提高人物「天赋」上限（16 → 32，可调 16~64）

- 之前战斗里真正生效的天赋写死最多 **16 项**（`TalentsForBuild` / `MergeTalentItems` 两处 `.Take(16)`），
  数据来源是「手选 + 武学授予 + 角色自带」合并后的列表 —— 武学选多了就会被截断，看起来像「加了不生效」；
- 现在改成 `ArenaRuntime.MaxTalentSlots`，默认 **32**，可在「界面」设置面板用「天赋上限 − N ＋」调整（16~64，步进 4，可一键回默认 32）；
  设置写入 `ui.cfg` 的 `talentslots` 键，重开游戏保留；
- 优先级不变：**手选天赋 > 武学授予 > 角色自带**，超出上限时从最低优先级截断；
- 选人页顶部状态行改为显示 `天赋 N/上限 项`，能直接看出是否顶到上限。

**关于「武学上限」**：武学（秘笈）本身**没有数量上限**，可以选任意多本，每本的可升等级由该秘笈数据决定
（`BookInfo.MaxLevel`）。之前「武学也像有上限」是因为武学带来的天赋被上面那 16 项挤掉了——现在上限提高且可调。

## 4.17.4 修复「选武学只涨数值、拿不到武学自带的天赋/词条」

**原因**：秘笈每一级的「調整數值」里除了角色數值，还可能带 **天賦** 条目（金钟罩、折花手这类）。
选武学时只把等级表的**数值**算进了属性，而战斗角色的天赋列表 `TalentsForBuild()` 只从「角色自带 + 手选天赋」生成，
**武学授予的天赋从来没被加进去** —— 所以表现为：数值涨了，武学自带的天赋（以及天赋对应的战斗效果）一个都没有。

**修复**：新增统一口径 `ArenaData.BookTalentGrants(build)`（id → 累计等级，按已选等级把每本秘笈的 `天賦` 条目累加），三处共用：

| 使用处 | 作用 |
|---|---|
| `ArenaRuntime.TalentsForBuild()` | 战斗时真的把这些天赋加到角色身上（`AddTalents` 会按 `CombatSkillKey`+等级挂状态效果） |
| `ArenaData.Compute.MergeTalentItems()` | 数值预览面板显示的天赋数与真正生效的一致 |
| `ArenaUI.GrantedTalents()` | 选人界面「天赋」页的 `•武学` 标记改用同一口径，并显示实际授予等级（`武学 2/4`，手选叠加显示 `Lv 1+2`） |

- 优先级：**手选天赋 > 武学授予 > 角色自带**，总数仍上限 16 项（与之前的规则一致）；
- 仍受「禁用天赋」列表约束：在天赋页点 `×` 就能把武学授予的某个天赋关掉；
- 游戏数据里武学只有 `天賦` 条目、没有直接给「词条」的字段；天赋的战斗效果本身就是以状态/词条形式生效，
  所以天赋修好后这些效果会一起出现（要额外加词条请在「词条」页单独勾选）。

## 4.17.3 赵活「均衡」出招更均衡（五动作等权）

| | 4.17.2 | 4.17.3 |
|---|---|---|
| 权重 | 捅 0.40 / 暗 0.20 / 絕 0.20 / 嘴 0.15 / 揍 0.25 | **五种全部 1.0（等权）** |
| 全可用时比例 | 捅 33% / 暗 17% / 絕 17% / 嘴 12% / 揍 21% | **各约 20%** |
| 部分不可用时 | 按剩余权重归一 | 在「当前能用的动作」里均分（没气力就轮不到绝招，没暗器就轮不到暗器） |

- 只影响赵活（4.17.2 定下的规则不变），其它角色完全不碰；
- 想微调直接改 `ArenaRuntime.cs` 顶部五个 `Rate*` 常量（相对值即可，不必凑成 1），例如想让捅人略多就调回 `RateAttack = 0.28f`；
- 日志会把当前权重换成百分比打印：`改用均衡权重（在可用动作里均分：捅20%/暗20%/絕20%/嘴20%/揍20%）`。

## 4.17.2 「出招权重」只作用于赵活一个人

- 界面设置里那一项从「自动出招权重」改名为 **「赵活出招权重」**：开 = 均衡（推荐），关 = 原版数据；
- 判定改成按**角色身份**（`#player`）而不是左右侧，`RebalanceStockAction()` 多加一个 `FighterBuild` 参数：
  ```csharp
  if (!IsPlayerBuild(build)) return false;   // 只调赵活
  if (!UsesStockActionRates(ctl)) return false;
  ```
- 于是：赵活 → 均衡权重；其它角色（哪怕出招概率也是原版默认值）→ **一律保持原版**，不再被悄悄改掉；
  敌方侧那条同样调用（`Patch_EnemyBlockDiversify`）也随之变成「只对赵活生效」；
- 日志：`[arena] 赵活的出招概率是原版默认值（…）→ 改用均衡权重`；
  `debug.flag` 下 `[arena] rates L/R …` 会标注「（赵活·原版默认 → 均衡权重）」「（原版默认，但不调整：只改赵活）」「（角色专用）」。

## 4.17.1 修复「更新后进不了战斗场景」

**现象**：点开战后卡在战斗场景之外，日志停在 `[arena] start series …`。

**根因**（`Player.log` 里的空引用，一次就锁定了）：

```text
NullReferenceException
  at Mortal.Core.PlayerStatManagerData.Save(Mortal.Core.GameSave gameSave)
  at Mortal.Core.SaveSystem.CreateSaveData(...)
  at Mortal.Core.SaveSystem.AutoSaveData(string slot)
  at Mortal.Core.SaveSystem.AutoSaveBattleData()
  at Mortal.Combat.CombatManager+<Start>d__75.MoveNext()
```

从**标题画面**直接进竞技场时游戏还没读档，`PlayerStatManagerData` 里的时间/剧情数据是空的；
原版 `CombatManager.Start` 一开头就会调 `AutoSaveBattleData()`，于是空引用 → 异常从 Start 协程里抛出 →
Start 中断、战斗初始化没跑完 → 进不了战斗。

4.17.0 把这层拦截"委托"给了咖啡伴侣的写盘闸门，而那个闸门挂在 `ExecuteSaveData` 上，**比 `CreateSaveData` 更晚**，
所以拦不住这个异常——这就是 4.17.0 的回归。

**修复**

1. 写档拦截回到"拦在 `AutoSave*` / `SaveGameData` 这些入口"，`CombatManager.Start` 的自动存档直接跳过，不会再有空引用；
2. 真正的改动是**挂载时机**：`Patch_SaveGuard` 不再用 `[HarmonyPatch]` 静态挂载，而是
   **进竞技场时挂 6 个前缀、离开时全部摘掉**（`Plugin.SetSaveGuard`，和 GameOver 钩子同一模式）：
   - 启动时没有任何 SaveSystem 补丁 → 咖啡伴侣 5 秒一次的冲突检测看不到我们（4.17.0 的"无冲突"目标保住）；
   - 平时（非竞技场）完全不碰 SaveSystem → 原版存档、咖啡伴侣的存档历史/备注零影响；
   - 竞技场内仍然能拦在 `CreateSaveData` 之前 → 不再空引用、也不会写坏存档。
3. 咖啡伴侣的写盘闸门保留为**第二层**，覆盖 `Legend`/`Universe` 这类我们没逐个拦的写路径。

日志可以确认：启动 `[compat] 检测到咖啡伴侣：SaveSystem 写档拦截改为进竞技场时动态挂载…`；
进竞技场 `[arena] 竞技场写档拦截已挂载（6 处）`；离开 `已摘除（6 处）`。

## 4.17.0 适配咖啡伴侣（LOMAssistant）3.7.x

**新版本带来的问题**：LOMAssistant 3.7.6 新增/加强了 `ConflictDetector`：它遍历"自己补丁过的方法"，把 owner 不是自己的补丁都算冲突。
它自己补丁了 `SaveSystem` 的 5 个存档入口（`AutoSaveBattleData` / `AutoSaveStoryData` / `AutoSaveFreeData` /
`SaveGameData` / `SaveCurrentSlotData`，用于存档历史、备注、随时存档），而本 MOD 为了"竞技场内禁止写档"
也补了同一批方法，于是它的日志里出现：

```text
[Warning: 咖啡伴侣] 检测到冲突的 Mod：电子斗蛐蛐（lom.cricketarena），和本 Mod 同时修改了 5 处游戏代码：
SaveSystem.AutoSaveBattleData、SaveSystem.AutoSaveStoryData、SaveSystem.AutoSaveFreeData、SaveSystem.SaveGameData、SaveSystem.SaveCurrentSlotData
```

**适配做法（不再抢同一个方法）**

1. 启动时检测到咖啡伴侣 → **摘掉本 MOD 的 SaveSystem 补丁**（6 处，含战斗自动存档），它的冲突检测自然看不到我们；
2. 改为在**咖啡伴侣自己的写盘闸门**上加后缀：`AnytimeSavePatches.ExecuteSaveData_Prefix` /
   `ExecuteSaveJsonData_Prefix`（内部就是 `AllowWrite()`），竞技场内强制 `__result = false`；
   所有存档路径（含 `SaveCurrentSlotData → SaveUniverseData`）最终都走这两个方法，一处就够；
3. 进竞技场前再校验一次"咖啡伴侣的闸门真的挂在 `SaveSystem.ExecuteSaveData` 上"：
   - 挂上了 → 用它拦截（日志 `竞技场写档拦截：使用咖啡伴侣的写盘闸门`）；
   - 没挂上（它的存档功能被关掉 / 改版改名）→ **自动回退**到本 MOD 自己的 SaveSystem 补丁，并打一条警告；
4. 顺带把 `TryLomCompat()` 从「每帧查类型」改成约 4 秒一次，减少每帧反射开销。

**预期日志**

```text
[compat] 检测到咖啡伴侣：已摘除本 MOD 的 SaveSystem 补丁（6 处），避免它的冲突检测误报
[compat] LOMAssistant 写盘闸门已接通（竞技场内禁止写档，本 MOD 不再自行补丁 SaveSystem）
[compat] LOMAssistant input guard bypass enabled
[compat] LOMAssistant combat assist/pace guarded in arena
（不应再出现「检测到冲突的 Mod：电子斗蛐蛐」）
```

## 4.16.2 修复「右侧悬停提示出现在左边」

- **原因**：血条左右半区的悬停提示，两半都固定锚在血条左端（`DrawHoverTip(side, new Vector2(pr.x, …))`），
  所以悬停右半区时内容是对的（【右方】），整块却贴在屏幕左边；截图里正好是这个现象。
- **修复**：
  1. `DrawHoverTip` 改成接收血条矩形：左半 → 贴左（`barRect.x`），右半 → 右对齐贴右（`barRect.xMax - width`）；
  2. 新增 `HoverSide()`：**在同一个坐标系里**同时判断「是否在血条内」和「左半还是右半」，
     避免一半用 GUI 空间、一半用屏幕空间导致左右颠倒；
  3. 提示过高时会自动移到血条上方，且始终夹在屏幕内。

## 4.16.1 修复「战斗控制条收起后无法再展开 / 拖动」

**原因**：4.16.0 修「坐标镜像」时，我把 `ToScreenRect` 里的 GUI→屏幕换算多做了一次上下翻转（`Screen.height - y`），
但这一版 Unity 的 `GUIUtility.GUIToScreenPoint` 和 `MouseTopLeft()` 本来就在同一个「左上原点」空间
（对比 `release\_backup_4795\ArenaUI.cs` 里 4.7.95 的旧实现可以确认）。翻转后命中区被镜像到屏幕另一侧：
「≡ 展开控制条」看得见但点不到，于是既不能展开也不能拖。

**修复**：
1. `ToScreenRect` 恢复旧行为（不翻转）；
2. 命中判定改成双保险 `HitGui()`：先用 `Event.mousePosition`（与绘制同一 GUI 坐标系，标准 IMGUI 语义）比较，
   再退回 `ToScreenRect` + `MouseTopLeft()` 比较 —— 两条路任一命中即可，换 Unity 版本或改界面缩放都不会再「看得见点不到」；
3. 三个拖动状态（控制条 / 收起按钮 / 暂停挂件）加「松开兜底」：`MouseUp` 事件丢失时用 InputSystem 轮询
   （带 0.2s 宽限，防止与 IMGUI 事件顺序打架）自动结束拖动，不再永久卡在「正在拖动」把后续点击全吞掉；
4. 血条左右半区悬停提示、暂停挂件拖动一并恢复；
5. `debug.flag` 下第一次命中会打印 `[ui] hit diag gui=… screenTL=… rect=…`，若仍有问题可直接据此定位。

## 4.16.0 稳定性专项：不再改存档 + 一批长期潜伏的 bug

这一版没有加新玩法，全部是深读+复核之后修的坑（详见 `AUDIT_2026-11-17.md`）。

**最重要的三条（都会造成实质损失）**

1. **秘笈等级不再写进存档**（`ArenaData.Compute.cs`）
   原来走 `Book.DirectLevelUp()` 真实升级，游戏的 `MartialStatReference.AddValue` 会顺手写**好感度 / 書籍 / 貴重品 / 雜物 / 天赋等级**，
   而竞技场快照只备份了数值、玩家天赋列表和秘笈等级点 —— 这些修改还原不回来，等于每打一场都在悄悄改存档。
   现在改成在内存里按类型分流：`角色數值` / `天賦` 照旧（并纳入快照），其余类型跳过并记日志。
2. **数值计算失败不再让全游戏「失声」**（`Computing` 开关）
   `finally` 里每一步单独兜底、`Computing` 用「进入前保存 / 退出还原」的写法，且进出竞技场强制复位；
   以前快照还原抛一次异常就会让 `GameStat.RaiseValueChangedEvent`、`MartialModifyStatEvent.Raise` 永久被跳过。
3. **自定义配置不会再被清空**
   读失败先把原文件备份成 `*.bad<时间戳>` 并拒绝本次写盘；写盘改为 `tmp → File.Replace(..., .bak)` 原子写；内容未变不写。

**同时修掉的**

| 问题 | 影响 |
|---|---|
| `once`（整局只生效一次）记账键与查询键不一致 | 一次性词条在连战/锦标赛下一场会重新挂上 |
| `_autoRunning` 中途异常不复位 | 自动出招永久卡死，只能重启游戏 |
| 锦标赛/系列赛结算无幂等守卫 | `GameOver` 重复触发 → 多记一胜、对阵表提前推进 |
| 5 处 `CombatManager` / `PlayerStatManagerData` 未判空 | 结算瞬间空引用 → 卡在结算画面 |
| `Time.timeScale` 离开固定回 1 | 进场前的倍速/暂停状态被覆盖（现在还原进场的正倍速） |

**界面对性能**

- 结果窗口（900×640）与条件窗口（600 高）都按屏幕夹取，小窗口 / 界面缩放 1.8 不再有按钮掉出屏幕；条件窗口高度不够时按比例压缩行距。
- 战斗条拖动 / 血条悬停的命中测试原来是「左上原点 vs 左下原点」混用，已统一。
- 天赋/秘笈/助战/词条列表的筛选排序结果按「版本号 + 角色 + 搜索词 + 筛选」缓存；`new GUIStyle` 改走 `UiTheme.Derived` 缓存（对阵图每场比赛一个的分配没了）；书本授予天赋也不再每帧重算。
- 资料（查看）窗口补上滚轮；弹窗期间背景列表不再跟着滚。
- 进出竞技场调用 `ArenaOverlay.ResetUiState()`，搜索词/滚动/弹窗状态不再带到下一场。

## 4.15.8 修复赵活自动出招「一直嘴攻」

**现象与证据**

自动出招调用原版 `GetActionByStat()`，它按角色数据里的「NPC 攻击机率」加权采样：
`嘴攻 0.9 / 捅人 0.25 / 暗器 0.25 / 绝招 0.25 / 备揍 0.5`（`CombatStat` 默认值）。
赵活是玩家角色，战斗预制体从来没调过这组值 → 嘴攻自然占大头。

用 `BepInEx\LogOutput.log` 里最近的 59 场竞技场对局统计（`[arena] auto action …` 按左侧角色归类）：

| 左侧角色 | 嘴攻 | 备揍 | 捅人 | 暗器 | 绝招 |
|---|---|---|---|---|---|
| **#player（赵活）** | **49.7%** | 21.3% | 13.2% | 11.2% | 4.6% |
| special826 | 14.1% | 46.5% | 32.4% | 5.6% | 1.4% |
| soldier1 | 24.4% | 31.7% | 29.3% | 12.2% | 2.4% |
| sister1 | 15.4% | 23.1% | 11.5% | 46.2% | 3.8% |

复现分析的脚本留在 `analysis_action_mix.py`（改成读别的日志路径即可）。

**修复**

- 对「出招概率仍是原版默认值」的角色改用 MOD 的均衡权重：
  **捅人 0.40 / 暗器 0.20 / 绝招 0.20 / 嘴攻 0.15 / 备揍 0.25**（全部可用时 ≈ 33/17/17/12/21%）；
- 被单独调过概率的角色（绝大多数 NPC）**完全不动**，各自手感（例如瑞笙爱备揍）保留；
- 左右两侧都生效：我方在 `AutoPick` 里替换，敌方在 `Patch_EnemyBlockDiversify` 的 `GetEnemyAction` 后缀里替换；
- 「界面」面板新增开关「自动出招权重：均衡（推荐）/ 原版角色数据」，写进 `ui.cfg`；
- `debug.flag` 下每场打印 `[arena] rates L/R 嘴=… 捅=… 暗=… 絕=… 揍=…（原版默认 → 均衡权重 / 角色专用）`。

## 4.15.7 自带词条也能设条件 + 双败赛去掉重置赛

**自带词条可设条件**

- 「词条」列表里标 **•自带** 的条目（人物默认词条）现在也能点右侧「条件设置」：左边仍是「移除 / 恢复」，右边多出条件按钮；
- 生效 / 失效条件与普通词条**完全一致**：`立即`、`hp<50`、`round>=3`、`each`、`every3`（每隔 3 回合）、`once`（整局一次）、`after3`（获得后 3 回合失效）等；
- 不设条件 = 开战直接挂上（与之前行为一模一样）；设了条件就按条件生效 / 失效。
- 实现：`AddDefaultSpecials(controller, build, side)` 不再「有条件就整条跳过」，而是按 `ParseTrigger` 分流——
  立即的照旧开战挂上（含 `once`），带条件的交给 `CheckTriggers` / 周期分支 / `CheckHoldExpireSide`。

**双败淘汰不再有重置赛**

- 总决赛（胜者组冠军 vs 败者组冠军）**谁赢谁是冠军**，即使败者组冠军夺冠也不再「加赛一场」；
- 总场次固定 `2 × 队伍数 − 2`，打完总决赛立刻产生冠军并结束锦标赛；
- 对阵图中间栏只剩「两组冠军对决 + 冠军」，锦标赛设置面板的赛制说明同步改写；
- 引擎侧：`Tournament.cs` 不再生成 `Bracket == 3` 的重置赛、删除 `ResetNeeded`，
  `Report()` 结束时直接 `Champion = m.Winner`；`tests\engine` 相应改成「没有重置赛、冠军 = 总决赛胜者」。

## 4.15.6 助战 / 词条：每隔 X 回合生效、获得后 X 回合失效

选人界面「助战」「词条」列表右侧的「条件设置」窗口新增两个按回合数设置的条件，词条与助战都支持：

| 设置 | 写法 | 语义 |
|---|---|---|
| 生效：**每隔 X 回合重新生效一次** | `every3`、`每3回合`、`每隔3回合`、`every3+hp<50` | 第 X、2X、3X… 回合检查一次，效果不在身上就补上，已经在身上就跳过（不叠层） |
| 失效：**获得后 X 回合自动失效** | `after3`、`hold3`、`3回合后`、`获得后3回合`、`持续2回合` | 从第一次获得（观察到在身上）算起，满 X 回合后的下一回合移除 |

- 两个输入框 +「设为每隔X回合生效」「设为获得后X回合失效」按钮，X 取 1~99；输入非法时回落到 3 / 2；
- 列表按钮上的标签会显示成「条件：每3回合 / 获得后2回合」，关掉窗口也能一眼看到；
- 与原有条件可组合：`every3+hp<50`（每 3 回合、且血量低于 50% 时才补）、`once+hp<50` 等照旧可用；
- 计时规则：**每场战斗开始时重置**（连战、锦标赛小队每场都重新计时），离开竞技场整体清空；
  效果中途被消耗/移除后，再获得会重新计 X 回合（不是从第一次算）；
- 实现：`ArenaRuntime.Specials.cs`（`TriggerSpec.every` / `TryParseEvery` / `ParseAfter` / `_holdSince` / `CheckHoldExpireSide`）、
  `ArenaRuntime.cs`（`CheckTriggers` 周期分支 + 每 tick 到期检查）、`ArenaRuntime.Supports.cs`（助战周期分支）、`ArenaUI.cs`（条件编辑器）；
- 新增测试 `tests\conditions`：`dotnet run -c Release` 输出 `ALL OK`。

## 4.15.5 左侧毒烟体积对齐右侧（1.15×）

- 新增 `LeftScale = 1.15f`，左侧克隆播放时 `localScale = (1.15, 1.15, 1)`；
- 这是纯视觉缩放，粒子密度/寿命仍与原素材一致；想再大或更小只改这一个数（`1.0` = 不放大）。

## 4.15.4 修复左侧毒烟比右侧「弱」

- 原因：4.13.7 起为了改方向覆盖了粒子速度（`x 5~7` / `y 4~6`）并关闭了 `limitVelocity`、力场，粒子被快速吹散，密度和体积都明显低于右侧；
- 修复：`ConfigureLeftSmoke()` 不再修改任何粒子参数，只保留原素材的浓度、尺寸与寿命；方向已由 `RotY = 180°` 解决；
- 现在左侧 = 右侧素材 + 绕 Y 轴 180°，观感应与右侧一致。

## 4.15.3 用右侧素材旋转 180° 放到左侧

- 左侧屠杀型态烟雾素材改为**始终取右侧素材** `EnemyPrefab`（原来取 `Prefab`）的克隆；
- 朝向改为 **绕 Y 轴 180°**（`RotX=0, RotY=180, RotZ=0`），不再用 X 轴翻转；
- 其它（生成点、粒子速度、尺寸）不变。

## 4.15.2 左侧毒烟 rotation = (-150, 0, 0)

- `RotX`：`-180f` → `-150f`；`RotY`、`RotZ` 仍为 0。

## 4.15.1 左侧毒烟 rotation = (-180, 0, 0)

- `RotY`、`RotZ` 归零，仅保留 `RotX = -180f`（与 `180f` 等价）。

## 4.15.0 左侧毒烟 rotation = (-180, -180, -180)

- `RotX/RotY/RotZ` 全部设为 `-180f`（与 `180f` 等价）。

## 4.14.9 左侧毒烟改为与右侧同基准（0/0/0）

- `RotX/RotY/RotZ` 全部设为 `0f`，左侧克隆的 `rotation` 等同 `Quaternion.identity`，与右侧原版基准一致；
- 其余（素材、位置、粒子速度）不变。

## 4.14.8 RotX = 135°，RotZ = 0

- `RotX`：`180f` → `135f`；`RotZ`：`-45f` → `0f`；`RotY` 仍为 `0f`。

## 4.14.7 RotZ = -45°

- `RotZ`：`-90f` → `-45f`（朝右上斜）；`RotX = 180f`、`RotY = 0f` 不变。

## 4.14.6 RotZ = -90°

- 只改 `RotZ`：`0f` → `-90f`（`RotX = 180f`、`RotY = 0f` 不变），在屏幕平面内把方向由「朝上」转向「朝右」。

## 4.14.5 恢复 4.14.3 + 轴向说明

- 移除 4.14.4 的整团平移动画；`rotation` 仍为 `Euler(180, 0, 0)`；
- 三个轴拆成常量并注释：
  ```csharp
  private const float RotX = 180f;
  private const float RotY = 0f;
  private const float RotZ = 0f;   // ← 要让「朝上」变「朝右」，改这个：-90 或 270
  ```
- 原因：屏幕坐标里 +X 向右、+Y 向上、+Z 朝镜头；绕 X / Y 轴旋转只会把方向压向镜头（画面上看起来仍是竖的），只有绕 **Z 轴** 才是在屏幕平面内转方向。

## 4.14.4 左侧毒烟改为「整体朝右上漂移」

- 烟雾是 billboard，改粒子速度/旋转在画面上看不出方向，所以改为**移动整团对象**：
  - 起始点保持不变；
  - 播放期间 0.8 秒内平移 `(+9, +3.2, 0)`（`DriftDistance` / `DriftHeight` 常量）；
- 粒子角度仍是 4.13.8 的 `X = 180°`。

## 4.14.3 左侧毒烟角度恢复 4.13.8

- `rotation` 回到 `Quaternion.Euler(180f, 0f, 0f)`；
- 去掉 4.14.2 加的 `localScale.x / y` 翻转；
- 粒子速度方向（4.13.7：x 5~7 / y 4~6）与其它参数保持不变。

## 4.14.2 左侧毒烟先垂直再水平翻转

- 保持 X 轴 310° 不变；
- 额外把 `localScale` 的 `x`、`y` 同时取反：`s.x = -|s.x|; s.y = -|s.y|;`，即先垂直翻转、再水平翻转（等价画面内 180°）。

## 4.14.1 左侧毒烟绕 X 轴顺时针 +90°

- `Quaternion.Euler(220f,0f,0f)` → `Quaternion.Euler(310f,0f,0f)`（220 + 90）；
- 仅改这一处。

## 4.14.0 左侧毒烟绕 X 轴再逆时针 40°

- `Quaternion.Euler(260f,0f,0f)` → `Quaternion.Euler(220f,0f,0f)`（260 − 40）；
- 仅改这一处。

## 4.13.9 左侧毒烟绕 X 轴再顺时针 80°

- `Quaternion.Euler(180f,0f,0f)` → `Quaternion.Euler(260f,0f,0f)`（180 + 80）；
- 仅改这一处，其它参数不变。

## 4.13.8 左侧毒烟绕 X 轴旋转 180°

- 新增 `Patch_LeftSmokeTilt`：左侧克隆播放时 `rotation = Quaternion.Euler(180f, 0f, 0f)`；
- 方向仍由 4.13.7 的粒子世界速度（x 5~7、y 4~6）驱动，尺寸/材质/颜色不变。

## 4.13.7 毒烟方向改用粒子速度实现

- 原因：烟雾粒子是 **billboard**（永远面向镜头），旋转整个特效对象在画面上看不出角度变化，所以前几版调 12°/24°/36°/48° 都没效果；
- 现在改为在克隆时给粒子一个**世界空间速度**：`x = 5~7`、`y = 4~6`（约 40° 上斜）、`z = 0`，并关掉限速/力场；
- **尺寸、颜色、材质、密度、位置全部保持原版不动**；
- 移除了无效的旋转补丁 `Patch_LeftSmokeTilt`。

## 4.13.6 上斜角 48°

- 仅调整角度：`Quaternion.Euler(0f, -90f, 48f)`，其它参数一律未动。

## 4.13.5 上斜角度再加大（36°）

- `Quaternion.Euler(0f, -90f, 36f)`：上斜角 24° → 36°。

## 4.13.4 左侧毒烟上斜角度加大

- 上斜角 `12° → 24°`：`Quaternion.Euler(0f, -90f, 24f)`，朝 +X 右上更明显；
- 其它参数（位置、镜像、尺寸）不变。

## 4.13.3 左侧毒烟做「世界 X 轴」水平翻转

- `right` 控制的是**局部 X** 缩放，叠加 Y 轴 90° 旋转后翻的是深度方向，视觉上不是左右翻转；
- 改为直接改朝向：`Quaternion.Euler(0f, 90f, 12f)` → `Quaternion.Euler(0f, -90f, 12f)`，在世界 X 轴上做真正的左右镜像，仍保留 12° 上斜。

## 4.13.2 左侧毒烟水平翻转

- `_Left` 克隆不再做横向镜像（`right = false`），等于把 4.13.1 的效果做了一次水平翻转；
- 涉及两处：`Prefix` 的 `_Left` 分支、屠杀分支；Y 轴 90° + Z 轴 12° 的朝向逻辑不变。

## 4.13.1 修正「右 100%」位置 + 毒烟不再从背后冒出

- 「右 XX%」改为**右对齐**（新增 `UiTheme.SmallRight`，与左侧同字号），贴在控制条**右侧末端**（`pr.xMax - 190`，宽 178，文字右端距边缘 12px）；
- 血条宽度恢复为 `pr.width - 358`；
- 左侧毒烟生成点再往角色**身前**挪 `0.8 × 身高`（原来是 0.15），修掉「绕 Y 轴旋转后从背后冒烟」。

## 4.13.0 控制条文字位置 + 毒烟换轴

- **战斗控制条**：「右 XX%」文字原来贴在右边缘（小队模式加「余 N」时会被裁切），现在从距右边缘 `232px` 处开始排，血条宽度也相应缩短（`pr.width - 358` → `pr.width - 412`）；
- **左侧毒烟**：旋转轴从 Z 轴换成「绕 **Y 轴 90°** + Z 轴 12°」——烟原本是朝镜头（Z）漂移的，绕 Y 轴 90° 正好把这份漂移转到 **+X（敌人方向）**，再抬 12° 形成上斜。

## 4.12.9 左侧毒烟恢复为 4.12.1 的做法

- 自制粒子违和感太重，**已整体移除**（`LeftPoisonJet` / `ConfigurePoisonJet` / `FindSmokeMaterial` / `Patch_PoisonJetProbe` 全部删除）；
- 回到 4.12.1 方案：**克隆原版烟雾素材 + 横向镜像 + 18° 倾斜**（`Patch_LeftSmokeTilt` 恢复）；
- 保留 4.12.2 的两个保护，避免旧问题复现：
  - 只替换「烟雾素材」，绝招/攻击特效不受影响；
  - 锚点取 `自身頭部`，不再贴地。

## 4.12.8 毒烟喷得更远、更大

| 参数 | 4.12.7 | 4.12.8 |
| --- | --- | --- |
| 横向速度 | 6 ~ 9 | **8 ~ 11** |
| 上斜速度 | 2.6 ~ 3.8 | **3.2 ~ 4.4**（约 22°） |
| 存活 | 1.8s | **2.0s** |
| 起始尺寸 | 1.8 | **2.6** |
| 成长 | 0.8 → 1.7 | **0.85 → 2.0** |
| 每秒粒子 | 350 | **420** |
| 上限 | 900 | **1500** |

含初速 `4` 后总射程约 24~30 世界单位，单颗最终约 5 单位。

## 4.12.7 毒烟加初速 + 诊断日志

- 粒子开播即给 `startSpeed = 4`（沿锥口 +X 方向），并额外爆发 50 颗，避免开头几帧糊成一团；
- 粒径 `2.4 → 1.8`，单颗不再遮住整束；
- 新增诊断补丁 `Patch_PoisonJetProbe`：每次播放打印
  - `[vfx] jet play pos=(...) scale=(...) size=1.8`
  - `[vfx] jet particles=NNN playing=True`
  用于确认实例位置、缩放比例与实际粒子数。

## 4.12.6 左侧毒烟改为「完全自制粒子」

- 克隆原版粒子系统的路走不通：它自带的限速、缩放、子节点层级会把效果压成一坨小球，参数怎么调都不走；
- 现在**完全自己搭**：新建 `ParticleSystem` + 只借用原版烟雾的材质，锥形朝 `+X`、速度 `x=6~9` / `y=2.6~3.8`、粒径 `2.4 → 4`、`350/秒`、存活 `1.8s`；
- 根节点带 `CallbackParticleSystem`，兼容游戏的粒子对象池；
- 仍只对 `S117_3` 屠杀型态的左侧烟雾生效。

## 4.12.5 修复左侧毒烟「团成一坨、喷不出去」

- 关掉模板自带的 `limitVelocity` / `noise` / `inheritVelocity` / `externalForces`（会把粒子速度钳住，看起来就是原地一坨）；
- 锥口朝向修正：`shape.rotation` 由 `-90` 改为 `+90`（原来的方向其实是 -X）；
- 粒径改为 `1.0 → 2.0`，发射率提高到 `500/秒`，让烟柱由一颗颗烟团连成而不是糊成一团；
- 速度 `5.5~8.5`（+ `2.4~3.6` 上斜）、存活 `1.7s`，射程保持很远。

## 4.12.4 左侧毒烟加大、喷更远

| 参数 | 4.12.3 | 4.12.4 |
| --- | --- | --- |
| 起始尺寸 | 2.2 | **3.6** |
| 成长曲线 | 0.5 → 1.8 | **0.6 → 2.2** |
| 横向速度 | 2.6 ~ 4.0 | **5.5 ~ 8.5** |
| 上斜速度 | 0.9 ~ 1.5 | **2.4 ~ 3.6**（约 23°） |
| 存活 | 1.4s | **1.9s** |
| 每秒粒子 | 300 | **460** |
| 上限 | 600 | **1400** |
| 锥角 | 20° | **24°** |

射程约 10~16 个世界单位，最终粒径约 8 单位。

## 4.12.3 左侧毒烟改为「朝右上斜喷」

- 去掉旋转倾斜（`Patch_LeftSmokeTilt` 已删除）——旋转会把烟团转向镜头，这正是「朝屏幕喷」的来源；
- 改为粒子本身朝右上飞：世界空间速度 `x=2.6~4.0`、`y=0.9~1.5`（约 20°）、`z=0`；
- 修正「粒子过小」的根因：模板自带缩放会把粒子压小，现在把根节点与粒子节点的 `localScale` 归一化为 1，起始尺寸 `2.2`、成长约 `4`、每秒 `300` 个、存活 `1.4s`；
- 生成锚点 = `自身頭部`，只对 `S117_3` 屠杀型态的左侧烟雾生效；`CreateVFX` 遇到自制烟直接放行不镜像。

## 4.12.2 修复「绝招等特效被替换成满屏毒烟」

- 原因：屠杀型态生效期间，左侧角色的**所有** `HandleVfxItem` 特效（包括绝招、攻击）都被替换成毒烟克隆，大烟团贴近镜头就糊满整个画面；
- 现在只有素材名含 `Smoke` 的烟雾素材才会被替换，绝招/攻击等特效一律保持原样；
- 左侧毒烟的镜像 + 18° 倾斜逻辑不变。

## 4.12.1 修复左侧毒烟倾斜无效

- 原因：粒子池实例化出来的对象名是 `xxx_Left(Clone)`，`EndsWith("_Left")` 判断不成立，`Patch_LeftSmokeTilt` 从未触发；
- 改为 `IndexOf("_Left") >= 0` 判断，18° 倾斜现在会真正生效；
- `CreateVFX` 里对克隆的识别也同步改成包含判断。

## 4.12.0 左侧毒烟按「角色 → 敌人」斜线喷出

- 生成点：`+0.45 × 身高` 的高度、`+0.15 × 身高` 朝敌人方向；
- 播放时整个烟团绕 Z 轴**倾斜 18°**（新补丁 `Patch_LeftSmokeTilt`，挂在 `CallbackParticleSystem.PlayParticle`），沿「角色 → 敌人」的斜线扩散；
- 烟团仍是原版素材的镜像克隆，大小/浓度与右侧一致；
- 仍只对 `S117_3`（屠杀型态）的左侧播放生效。

## 4.11.9 左侧毒烟位置修正（不再跑到屏幕左下角）

- 现象：4.11.8 的镜像烟团锚点仍在「脚边」（`自身防禦點`），整团贴着地面往右下角漂；
- 修复：屠杀型态左侧播放时把 `vfxItem.Position` 改成 **`自身頭部`**，并在 `CreateVFX` 的 `_Left` 分支里再按身高上抬 `0.15 × 身高`；
- 烟团素材仍是原版镜像克隆（大小/浓度与右侧一致），只调整了生成位置；
- 其它型态与右侧播放不受影响。

## 4.11.8 左侧毒烟改为「原版烟团的镜像」

- 4.11.6/4.11.7 用自制小粒子，实际效果是一小团绿点，和右侧原版大烟团完全不像；
- 现在改为：**直接克隆原版烟雾素材**（保留全部粒子参数：尺寸/密度/形态），播放时用引擎的 `localScale.x = -1` 做横向镜像，让烟团朝敌人方向扩散；
- 只对「机关箧笥·屠杀型态」`S117_3` 的左侧播放生效；
- 移除了自制小特效（`LeftPoisonSmoke` / `ConfigurePoisonJet` / `LeftPoisonJet`），`CreateVFX` 遇到 `_Left` 克隆时只做镜像，不再改粒子。

## 4.11.7 毒烟放大 + 触发范围收紧

- **只有**「机关箧笥·屠杀型态」`S117_3` 才触发左侧毒烟；狩猎 `S117_1`、斩马 `S117_2`、圣衣 `S117_4`、捕鸟 `S116_1`、拌马 `S116_2` 都不再触发（迷烟限定 `S116_3`）；
- 毒烟放大：起始尺寸 `0.7 → 1.2`、成长曲线 `0.35~2.6 → 0.8~3.0`、发射率 `150 → 220`、存活 `1.1 → 1.6` 秒、前进速度 `3.6~5.6 → 2.5~4.0`、透明度 `0.55/0.40 → 0.70/0.50`；
- 生成锚点改到**自身头部**（`vfxItem.Position = 自身頭部`），不再从脚下/敌人身上冒出来；
- 自制毒烟强制 `right=false`，避免被引擎横向镜像后朝反方向喷。

## 4.11.6 重做「机关箧笥·屠杀型态」的左侧毒烟

- 不再复用原版烟雾素材的朝向：左侧角色带 `S117`（机关箧笥）时，改播**运行时自制**的毒烟粒子：
  - 锥形（Cone，16°）朝 **+X（右侧敌人）** 喷射；
  - 世界空间速度 `3.6 ~ 5.6`，轻微上飘 `0.15 ~ 0.7`，Z 轴速度 0；
  - 绿色渐隐（alpha 0.55 → 0）与逐渐放大（0.35 → 2.6）；
- 以原版烟雾素材为模板克隆（保留 `CallbackParticleSystem`），不破坏粒子对象池；
- 替换只发生在「左侧 + 来源角色带 S117」，非 S117 角色会自动还原原始素材，不会污染共享配置；
- `S906` 铁拂尘 / `S116` 迷烟型态仍沿用之前的「粉末烟雾」做法。

## 4.11.5 恢复铁拂尘 / 迷烟型态的左侧处理

- `S906` 铁拂尘、`S116` 机关箧笥·迷烟型态：恢复本 MOD 之前的做法——左侧改播粉末烟雾素材 `Combat_VFX_SmokeAttack_001`，`right=false` 不做横向镜像；
- `S117` 机关箧笥（狩猎/斩马/屠杀型态）：保留 4.11.3 / 4.11.4 的新做法（左侧缓存克隆 + 抬到右上 + 朝敌人方向发射）；
- 其它特效保持 4.11.2 的修复（非烟雾素材一律放行）。

## 4.11.4 左侧毒烟改为朝敌人方向发射

- 现象：原素材按右侧角色制作，左侧播放时整片烟朝镜头（Z 轴）铺开，糊满屏幕；
- 修复：左侧克隆的粒子系统统一改成**世界空间**，速度写死为 `x=+3.2`（朝敌人）、`y=+0.45`（轻微上飘）、`z=0`，并把已启用的力场 X/Z 归零；
- 只影响「左侧 + 烟雾素材 + S117/S906/S116」，右侧和其它特效不变；
- 想调强弱改 `ConfigureLeftSmoke()` 里的 `3.2f` / `0.45f` 即可。

## 4.11.3 左侧毒烟位置：右下 → 右上

- 毒烟素材的锚点在角色右下方，左侧播放时看起来贴在脚下；
- 现在生成前按角色身高修正：`position.y += 身高 * 0.85`、`position.x += 身高 * 0.12`（身高 = 头部点与防御点的 Y 距离，取不到时按 1.6 估算）；
- 只影响「左侧 + 烟雾素材 + 角色带 S117/S906/S116」的情况，右侧和其它特效完全不动；
- 该修正通过 `ref Vector3 position` 回写给引擎的 `CreateVFX`。

## 4.11.2 修复「所有特效都变成烟雾」

- 4.11.1 的替换逻辑过于激进：只要左侧角色带 `S117/S906/S116`，就把左半场创建的**任何**特效都换成烟雾素材，导致刀光、暗器、绝招特效全变烟雾；
- 现在先判断传入的 `prefab` 本身是否是烟雾（名字含 `Smoke`），不是就**直接放行**，绝不替换；
- 左侧毒烟能力保留：仅对烟雾素材做缓存克隆 + `right=true` 横向镜像；
- 同时移除不再需要的 `FindSmokePrefab()` 兜底（它正是「换素材」的来源）。

## 4.11.1 机关箧笥·屠杀型态的左侧毒烟

- 原版毒烟素材按「右侧角色」制作，左侧角色播放时朝向/横向漂移是反的；
- 现在为左侧准备**缓存克隆**（同一素材只克隆一次，离开竞技场销毁），播放时用引擎的 `right=true` 做横向镜像；
- 有些状态效果只配了右侧 `EnemyPrefab`、左侧 `Prefab` 为空，原版会直接跳过播放；现在在 `HandleVfxItem` 播放前自动补上左侧版，左侧不会再「没有毒烟」；
- 覆盖范围：`S117`（机关箧笥：狩猎/斩马/屠杀型态）、`S906`（铁布衫）、`S116`（迷雾），判定会同时看左右两侧角色；
- 调试：`debug.flag` 下会输出 `smoke left <素材> S117=... S906=... S116=...` 与 `[vfx] 左侧毒烟已准备：<素材>`。

## 4.11.0 助战也支持生效 / 失效条件

- 选人界面「助战」列表里，**已选**的助战右下角出现「条件设置」按钮，打开的是同一个条件编辑器（标题显示「助战条件设置」）；
- 条件语法与词条一致：`hp<50`、`hp>70`、`mp<30`、`round>=3`、`safe`(未受伤)、`hurt`(受伤)、`each`；前缀 `once+` 表示整局只一次（助战同样支持）；
- 留空 = 开战立即挂上；填了生效条件则满足时才挂上；填了失效条件则满足时自动移除该助战；
- 条件会随「自定义人物设置」保存/读取（旧存档/旧配置仍能读，新字段追加在行尾）；
- 每场战斗开始会重置本场的触发记录。

## 4.10.9 修复锦标赛小队模式一次性词条重复出现

- 原因：一次性词条原来按「左/右侧 + 词条」记账。锦标赛小队模式下同一个人可能在不同场次换到另一侧（A 队打 & 打赢后进下一轮可能变成 B 侧），换边后记录对不上，于是又补了一次；
- 现在按「角色身份 CharId + 词条」记账，换边、换场次都不影响；
- 同时修掉隐性 bug：同一侧中途换人后，新角色的同名词条不再被上一名角色的记录挡掉；
- 日志里的键会显示成 `角色ID:词条`，例如 `[special] 一次性词条已触发并消耗：S9112#0:S9112`。

## 4.10.8 「一局只生效一次」改为按「真正触发过」判定

- 语义（按你的例子）：给角色配「九转轮回 + 只生效一次」，连战第 1 场**没触发**→ 这个词条**保留到第 2 场**；第 1 场**触发过**→ 第 2 场**不再补**；
- 判定方式：词条挂上后进入监控，只有它**被消耗/从身上消失**时才算「这一局用过」；一直挂着没触发的不算；
- 战斗结束（GameOver）时再补一次检查，避免同帧消耗来不及发现；
- 锦标赛小队多场、连战多场同样生效；进出竞技场整体重置；
- 日志：
  - `[special] 一次性词条已挂上，等待触发：L:S9112`
  - `[special] 一次性词条已触发并消耗：L:S9112`
  - `[special] 跳过一次性词条(已用过) S9112`

## 4.10.7 修复「一次性词条」被误判为已用

- 原因：4.10.6 是「先记录已用 → 再添加」。若第 1 场添加失败（词条缺失、已有同类、状态冲突），仍被记为已用，连战后续几场就永久跳过；
- 现在改为 **加完并确认真的挂上（`HasEffectBase`）才记录**；添加失败只打警告、不记录，下一场会重新尝试；
- 日志便于核对：
  - `[special] 一次性词条已记录 L:S148`
  - `[special] 一次性词条未生效（不记录，下一场还会尝试）：L:S148`

## 4.10.6 新条件：一局只生效一次

- 词条条件设置新增两个快捷按钮：**「只生效一次」**（`once`）与**「只一次+血量<50%」**（`once+hp<50`）；
- 也支持手写：`once`、`once+hp<50`、`once+round>=3`、`once+safe`、`once+mp<30` 等（`once+` 前缀 = 整局只一次）；
- **语义**：同一次竞技场会话（连战的多场、锦标赛小队的多场）里，只要该词条生效过一次，后续对战**不再重新添加**；进入/离开竞技场时记录清空；
- 词条列表的条件按钮会把 `once` 显示成「只生效一次」/「只一次·hp<50」，一眼能看出；
- 触发路径（开战立即 / 血量气力 / 回合 / 未受伤）都支持该前缀。

## 4.10.5 「偏执」改为无条件生效

- 原版「偏执」只在「对手为夏侯兰」时生效，竞技场没有这份剧情数据；上一版是按描述在对手为夏侯兰时补 3 次毅力；
- **现在改为无条件**：只要角色配了「偏执」(S148)，开战就给持有者补 3 次「毅力」(B4104)，不再检查对手；
- 日志：`[special] 偏执 生效（无条件）：对手 X，毅力 a → b`；
- 若原版状态不允许叠加毅力，仍会退化为增加现有毅力的可用次数。

## 4.10.4 修复词条「偏执」

- 原版「偏执」(S148) 的描述是「当对手为夏侯兰时，毅力的次数提升3次」，触发依赖剧情数据，竞技场里没有这些数据，所以效果挂上了却不起作用；
- 现在竞技场按描述直接实现：**持有偏执 且 对手是夏侯兰** 时，额外补 3 次「毅力」(B4104)；对手不是夏侯兰则保持原样（与描述一致）；
- 战斗日志会打印 `[special] 偏执 生效：对手 X，毅力 a → b` 或 `偏执 未触发：对手是 Y（需要夏侯兰）`，便于确认；
- 若原版状态不允许叠加毅力，会退化为增加现有毅力的可用次数。

## 4.10.3 稳定性收尾（timeScale / Addressables / 写盘）

- **timeScale 所有权**：竞技场把 `Time.timeScale` 压到 0 时记录所有权；若没走正常复位路径（异常、被别的 MOD 读档/换场景打断），`Update` 里会自动恢复为 1。原版自己暂停/剧情设的 0 不会被误改（标志只由我们设置）；所有设置 timeScale 的地方统一走 `SetTimeScale()`；
- **Addressables 句柄**：背景与头像的 `LoadAssetAsync` 句柄统一登记，离开竞技场时 `Release`，并把 `SceneInfo.Back` / `CharacterInfo.AvatarSprite` 置空，避免悬空引用与反复进出累积；
- **写盘收敛**：自定义人物设置只写一处（`BepInEx` 配置目录），不再同时写插件目录；旧位置的 `custom_builds.json` 仍会被读取用于迁移。

## 4.10.2 词条上限与稳定性审计

- 词条上限由 12 提升到 **30**（超限会提示「词条已达上限」）；
- **修复预览计算的内存泄漏**：每次计算产生的临时 `CombatStat` 现在用完立即销毁，长时间停留在配置界面不会再累积；
- **修复自动存档被永久屏蔽的风险**：旧逻辑只要存档里残留 `CricketArena` 场景键就会一直跳过自动存档，现在以「是否真的在竞技场」为准；
- 竞技场禁止写档的警告改为 10 秒节流，避免刷屏；
- 无条件的 `specials_dump.txt` 写入改为仅 `debug.flag` 下产生；
- 界面样式重建时销毁旧纹理，避免反复调整缩放造成纹理泄漏。

## 4.10.1 字体缩放不再造成文字重叠

- 所有文字样式统一开启**裁剪**（`TextClipping.Clip`）：文字超出自身矩形时被截断，不会再压到相邻控件上；
- 字体缩放范围收紧为 **0.80~1.15**（更大字号请用「界面缩放」0.6~1.8，整体放大不会重叠）；
- 设置面板补充说明：「字体放大后过长文本会被截断（不会重叠）」。

## 4.10.0 界面缩放 / 字体缩放 / 窗口拖动

- 主界面右下角新增「界面」按钮：
  - **界面缩放** 0.6~1.8（在分辨率自动缩放之上再乘）
  - **字体缩放** 0.80~1.15（只放大文字，窗口尺寸不变；超出部分裁剪，不重叠）
  - 「恢复所有窗口位置」一键居中
- 所有窗口（配置 / 锦标赛 / 选人 / 场景 / 音乐 / 方案 / 排序 / 词条 / 结果 / 暂停 / 查看 / 改名）都可以按住**左上角标题区域**拖动，窗口被限制在屏幕内
- 设置与窗口位置写入插件目录 `ui.cfg`，重开游戏也保留

## 4.9.9 正式稳定版 —— 嘴攻台词归属修复

- 「赵活专属嘴炮」改为按**这一侧是不是 `#player` 配置**判定（原来按名字比，重名/同名会被误判成主角）；
- 没有特殊台词的人物一律使用 `Common_001~015` 通用嘴炮，且已按原版文案校正（补回换行、修正错字、去掉重复项）；
- 带自己台词表的角色（原版 `EnemyTalking`/脚本台词）保持原样；
- `debug.flag` 下会打印 `[talk] 角色 -> 通用嘴炮`，便于核对。

## 4.9.8 修复选人窗口误触关闭

- 打开「添加队员 / 更换人物」等弹出层时，**背景的锦标赛设置窗口被禁用**（`GUI.enabled = false`），其「关闭」等按钮不再接收点击；
- 之前两个窗口的「关闭」按钮位置几乎重叠，同一次点击会先把设置窗口也关掉；
- 关闭弹出层后设置窗口立即恢复可点。

## 4.9.7 选人界面排版与名字修复

- **赵活文字重叠**：选人列表里的说明文字缩短为「主角（初始属性）：天赋·武学·数值·词条自由配置」，并对名字/说明统一做宽度截断，不再压到右侧的体魄/内力等数值；
- **自定义名字不再串到别人身上**：捏人配置的匹配从「CharId 或 BaseName」改为**只认完全相同的角色 Key**，同一角色的其它形态不会被套名；人物卡片的标题也从「自定义名 → 原名」的两级兜底改为只显示该配置自己的名字。

## 4.9.6 数值自检与修复

审计了「选人配置 → 全局数值 → SetPlayerStat → 面板显示」整条链路，修掉三处问题：

1. **「阴阳」改不动**：数值页那一行用的键是 `yinyang`，而 `ApplyOverrides` 只处理 `inner`，所以填了也无效；现已支持；
2. **属性可能被全局上限压低**：原版 `GameStat` 有 `_min/_max`（按玩家设计），NPC 自带属性可能超过上限，走一遍公式后反而变小；现在计算值以「角色自带值」为**下限**兜住（`RestoreBaseMinimum`）；
3. **天赋数对不上**：面板显示合并后的全部天赋，实际战斗只应用前 16 项；现在面板也按同一规则截断，显示即生效。

另外新增 `debug.flag` 下的 `[check]` 自检：每名计算过的角色都会输出血量/气力/六维，异常时写 Warning（负值、低于自带、默认值超上限）。

## 4.9.5 赵活使用「游戏初始属性」

- 赵活的体力/气力/六维/各项数值改为**新游戏初始值**：计算前把所有 `GameStat` 还原成默认值（`_default`），再走原版 `SetPlayerStat`；
- 不再受当前存档进度影响；天赋/武学/数值覆盖/助战/词条仍可自由配置，加成叠加在初始属性之上；
- 卡面说明改为「主角（初始属性）」。

## 4.9.4 移除装备功能

- 应要求整体移除「装备」页签与相关实现：
  - 不再读取/修改原版「開發項目」的等级与旗标；
  - 人物数值回到 4.8.3 的算法（`Compute` 不再做装备归零/应用）；
  - 存档不再写入装备字段（旧存档多余字段会被忽略，仍可正常读取）。
- 由此修复了 4.9.1~4.9.3 期间「部分人物数值异常」的问题：当时为了测装备加成，把所有角色的装备等级/旗标归零后重算，波及了未装备的角色。

## 功能一览

| 模块 | 内容 |
|---|---|
| 选人 | 左右两侧独立配置：天赋 / 武学 / 助战 / 数值 / 词条，支持搜索与「筛选：已选」 |
| 对局 | 系列赛（单局 / 三局两胜 / 五局三胜）、让分（同血量 / 同气力）、倍速 1×/2×/4× |
| 连战 | 队列排序（↑↓）、切换预览、战斗结束按队列续战 |
| 锦标赛 | 单败 / 双败 / 瑞士轮，4/8/16 强；小队模式（赛前配置界面 + 「切换」逐位查看队员 + 排序） |
| 方案 | 保存/载入整场配置（左右配置 + 场景 + 音乐 + 赛制），载入后立即切换背景与 BGM |
| 其它 | 战报（回合数 + 伤害）、小队队名、下一位提示、逐场记录 |
| 赵活 | 自由配置（不读存档）；嘴炮台词按道德分档（恶 15 / 普 22 / 善 15）；暗器用原版；不参加锦标赛，只能放左侧 |

## 与原版的隔离（4.7.92 起的硬性规则）

- 所有 Harmony 补丁都以 `ArenaRuntime.KeyActive`（或场景名）为第一道 guard；
- 不在启动时挂 `CombatManager.GameOver`（避免与「咖啡伴侣」冲突），进出竞技场动态挂/摘；
- 竞技场内禁止存档（`Patch_SaveGuard`），离开时恢复 IME、EventSystem、音乐等全局状态；
- 数值计算期间静默 `GameStat.RaiseValueChangedEvent` / `MartialModifyStatEvent.Raise`，算完还原全局存档状态。

## 目录

- `source\`：当前完整的 17 个源文件（与 `release\mod\CricketArena` 一致）
- `tests\engine\`：锦标赛引擎测试（`dotnet run -c Release`，期望 `ALL OK`）
- `tests\conditions\`：助战 / 词条条件解析与「每隔 N 回合 / 获得后 N 回合」测试（`dotnet run -c Release`，期望 `ALL OK`）
- `release` 交付结构：`CricketArena\`（DLL + README.txt）、`rollback\`（4.15.5 稳定 DLL，回退目标）、`rollback.ps1`、安装/卸载脚本

## 构建与打包

```powershell
# 构建（输出到 release\dist\CricketArena\CricketArena.dll）
cd release\mod\CricketArena
dotnet build -v q -nologo

# 打包
cd release\release
Compress-Archive -Path 'CricketArena','rollback','rollback.ps1','install.ps1','uninstall.ps1',
  '安装MOD.bat','卸载MOD.bat','回退稳定版.bat','INSTALL.bat','UNINSTALL.bat' `
  -DestinationPath 'CricketArena_4.9.4.zip' -Force
```

安装：`安装MOD.bat`（或 `INSTALL.bat`）；回退：`回退稳定版.bat`（恢复 4.7.94）；卸载：`卸载MOD.bat`。
