# v4.29.64 标题入口与长信息查看修复 · 2026-12-27（正式稳定版与分享版）

- 标题入口读取原版「归隐山林」的实际 UI 位置，并在其上方显示，修复固定比例定位导致入口漂到左侧的问题。
- 自制目录的长描述支持点击「点击展开」，在独立滚动窗口查看完整文本，Esc 和关闭按钮都能返回。
- 保留 HaRyeongSeoEnhancedMOD 增量目录补扫、原版 / 本 MOD / 其它 MOD 来源标识和图形安装器。
- 稳定版与分享版共用同一 DLL，双方需要同时升级到 4.29.64。

验证包括 Release 编译、engine、conditions、net 三套自动化测试，以及本机装有 HaRyeongSeoEnhancedMOD 和咖啡伴侣时的启动冒烟。

# v4.29.63 远程气力显示、误判死亡、结算与自制内容校验修复 · 2026-12-22（正式稳定版与分享版）

- 修复远程客机“显示 8 气却按 4 气的房主状态锁住捅人、暗器”：回合开场先应用房主下发的双方气血、气力，再刷新原版血条、气力条、绝招等级和按钮；按钮是否可用同步房主记录的出手条件。
- 修复一方已结算、另一方仍卡对战：客机在致命伤害写入死亡标记前等房主确认，房主记录仍存活时恢复并继续本回合；结算与连战换场增加确认回执、重发、重复包补回执，并修复等待结算协程被中断后兜底无法接管的问题。
- 开战不再要求双方整个作品库一致，只核对出战阵容实际装备、授予或引用到的自制武学、技能、装备、词条、助战及其依赖。未使用的作品可不同；实际出战的定义缺失或内容不同仍阻止开战。
- 已发布为正式稳定版和分享版，共用同一 DLL 并可互相联机；联机协议有增补，双方必须更新到 4.29.63。
- 验证：Release 构建 0 警告 0 错误；engine、conditions、net 三套自动化均通过，net 共 485 条断言，包括双进程 TCP 组队、未使用作品差异直接开打、气力刷新、误判死亡确认、结算回执和连战换场。两包独立试装、配置保留、卸载及稳定包回退验证通过；远端 GitHub 附件下载哈希与本地一致。尚未用两台真实客户端做异地对战验收。
- 发布：[v4.29.63](https://github.com/FDKW-KKKL/CricketArena/releases/tag/v4.29.63)，提交 `df00ff9`，标签 `v4.29.63`。
- 附件：`CricketArena_4.29.63_stable.zip` 1351996 字节 SHA256 `7cd935cebfc4ffbab88fc806718a0169d8b617df74e5f4dddd9aeb3362342dd2`；`CricketArena_4.29.63_share.zip` 659271 字节 SHA256 `e0c3678cc5c2c180e286dfffb07b98997e422dfd47dd3656eaccc4dc71904277`。

# v4.29.53 自制内容引用安全与生效链路 · 2026-12-20（开发测试版）

- 载入后统一清理不存在的词条、助战、技能引用，避免坏 key 进入战斗挂载和赠技链路。
- 自制词条与助战的 `baseEffects` 按已扫描的游戏目录校验，目录尚未就绪时保留配置并延后检查。
- 五类自制内容的有效引用自动去重，原有教程、存档和联机指纹格式保持兼容。
- 构建 0 警告 0 错误，engine / conditions / net 自动化测试通过。联机双方必须同为 4.29.53 并使用相同内容包。

# v4.29.51 教程示例与自制规则修复 · 2026-12-19（开发测试版）

- 新配置及旧配置首次升级时自动加入五类教程参考条目：词条、武学、独立技能、助战、装备各一件；玩家删除或修改后不会再次自动塞回，也可在编辑器恢复模板。教程参考对象不自动装备，不改存档。
- 修复自制 `remove` 将限时移除误作永久封印的问题，并补齐规则、教程数值键和编辑器示例说明。
- 修复若干远程联机边界：最终指纹不一致时客户端回传取消；补强非法招式校验；连战失败回滚标志；精确同步房主血量。
- **已知限制**：联机结算的随机流仍按各端本机行动者顺序消费，双方同回合同步掷随机时可能出现逻辑角色随机值镜像错位。该问题尚未完全修复，不建议用于结果敏感的对局。
- 构建 0 警告 0 错误，engine / conditions / net 自动化测试通过。联机双方必须同为 4.29.51 并使用相同内容包。

# v4.29.50 自制条件入口、编辑器与生命周期修复 · 2026-12-19

- 自制条件快捷入口回到「自制…」词条/助战编辑器，补齐境界一/二/三、中毒、麻痹、当前气血/气力的百分比与绝对值、攻防、暗器伤害、绝招伤害、受伤/未受伤与对手指标；条件窗口改为分区滚动布局。
- 教程页扩充为条件表达式、五类内容、技能战斗规则、数值键示例及排错·联机等分页，英文键均有中文释义，支持选中文本和复制本页/全部。
- 自制词条/助战到期、`hold` 中断、`remove` 或来源失效时，只回收自制追加的原版效果份数，不再误删角色/武学/装备自带的同名词条与助战；规则临时授予的原版效果逐笔回收，清理与对账按顺序完成。
- 联机开战前强制验证双方自制内容指纹，未同步或不一致时阻止开战；保持本回合缓存与远程同步一致。
- 构建 0 警告 0 错误，engine / conditions / net 三套自动化测试通过。联机双方必须同为 4.29.50 并使用相同内容包。

# v4.29.48 联机开局随机与「对对方」触发修复 · 2026-12-18

- 联机每回合种子改由整场种子和回合号派生，并在 `StartRound` 入口启用共享流，覆盖回合前事件、初始效果、敌方意图等此前落在共享窗口之外的随机；正式结算前重置到本回合随机流起点。
- 移除客户端对 `IsDead` 的全局改写，让死亡后的结算在两端对称，再由房主终局消息统一收场。
- 修复「对对方」条件把 `self` 和 `foe` 读成同一角色的问题；`hurt/safe` 现在按实际判定对象的本回合受伤状态计算。
- 修复「对对方」的 `hurt / hit / kill` 步骤沿用配置侧事件的问题：按效果实际持有者换算触发时机，`kill` 在配置者的对面（异侧持有者）倒下时仍会触发；助战的受伤/安全快捷触发与词条的安全触发也统一按实际目标判断。
- 新增对应回归断言，构建 0 警告 0 错误，三套测试通过。联机双方必须更新到同一版本并使用相同内容包。

# v4.29.47 自制条件扩展与联机随机全覆盖 · 2026-12-18

- 自制条件新增境界、当前/最大气血与气力绝对值、中毒、麻痹、攻击、防御、暗器伤害、绝招伤害，并支持对方同名指标；补充「境界一」「境界二及以上」等中文写法、编辑器预设和帮助说明。
- 修复 `cast` 预检误跳过、规则概率判定不完整、限时层到期顺序与实际作用对象、空条件判断及条件缺口造成的自制内容不生效等问题；三套自动化测试扩充并通过。
- 联机除行动失败、绝对先制和共享伤害骰外，原版状态效果与事件动作中的 `Random.value`、`Range(float,float)`、`Range(int,int)` 也纳入房主下发的整回合共享随机流；修复 `Single`/`Int32` 反射键不匹配、招式条绕过本回合缓存重新随机等问题。
- 启动日志确认安装 58 个共享随机补丁，扫描 199 个状态效果与事件动作类型，0 个失败。联机双方必须使用同一版本和相同自制内容包。

# v4.29.46 联机动作判定同步与自制限时效果修复 · 2026-12-18

- 修复联机时对方明明选择了「捅人」「绝招」等招式，结算却可能变成「闲置」：原版 `CheckActionResult` 各自用本机 `Random.value` 判定行动失败/绝对先制。现在房主随每回合出招包发送共享种子，双方用同一确定性判定值。
- 联机中自制技能的 `chance` 概率规则改用开战时房主下发的整场共享种子和稳定抽取序号，避免两端一边触发、一边不触发；单机保留原随机手感。
- 修复限时步骤挂上的自制词条/助战到期时整源清除，导致同源永久层或其他份一起消失；助战逐份记账并只撤到期的一份。限时原版效果也改为每次只删一份。
- 修复同批多个限时计时器到期时，被连带注销的计时器仍重复回退/移除，或结算期间新挂计时器被漏掉的问题。
- 同步版本号、说明文档与自动化断言。联机双方必须更新到同一版本。

# v4.29.45 原版面板显示、词条时限/叠层与咖啡伴侣兼容 · 2026-12-18

- 原版战斗状态页的「技能」栏现在会在竞技场中显示已学会的独立自制技能，名称和说明可点击查看；借用原版载体的技能保持原版显示、不重复。只改会话内显示数据，不写原版资产和存档。
- 自制词条新增 `rounds`（持续回合，0 永久、1–99）：每份独立倒计时并从下一回合起递减，到期只移除该份的数值、词条授予、计时器和状态条，其他层不受影响。`copies` 仍为最多可叠份数（1–9）；多层会分别显示状态并可叠层。
- 修复重复列出同一条自制词条时步骤被重复执行的问题。
- 改进与咖啡伴侣（LOMAssistant）的兼容：其启动冲突检测完成前不挂载竞技场会话钩子（12 秒异常兜底）；状态文本补丁避开其互斥启发式；通过公开的 `AnytimeSaveGate` 在竞技场内提示不能存档；原有输入/战斗辅助跳过仍保留。
- 同步版本号、README.txt、CUSTOM_CONTENT 与自动化测试。联机双方需更新到相同版本。暂不推送到 Git，本版为本地构建。

# v4.29.44 自制技能战斗规则 · 2026-12-17

- 自制技能新增「战斗规则」编辑器与 `rules` 数据：在「自制… → 技能」可添加、删除规则，配置触发时机、条件、概率、冷却、目标与效果，并随保存、内容包导入导出和联机指纹同步。旧版没有 `rules` 的技能配置完全兼容。
- 支持 7 种时机：开战 `add`、每 N 回合 `round`、受伤 `hurt`、命中 `hit`、击倒 `kill`、回合结束 `end`，以及供其他技能调用的 `cast`。
- 规则可修改数值、回复气血/气力、造成伤害、挂载原版词条、自制词条或自制助战；新增 `trigger` 可调用另一自制技能的 `cast` 规则（最多 8 层递归），新增 `remove` 可移除词条/助战或封印技能规则（支持限时或整场）。
- 每条规则可单独设 `cond` 条件、`chance` 概率（0–100）与 `cooldown` 冷却；概率失败不消耗冷却。
- 修正技能规则编辑器中 `remove` 的持续回合说明：只有封印技能才显示并按回合恢复，移除词条/助战为立即且本场不再出现。教程页与 `CUSTOM_CONTENT.md` 同步补充字段表和 JSON 示例。
- 联机双方请更新到相同版本并使用相同内容包。规则为竞技场事件驱动效果，不新增手点招式按钮或招式动画。

# v4.29.43 自制功能修复与逐级赠技编辑器 · 2026-12-17

- 自制助战头像改用原版助战栏的人物头像 `HeadImage`，不再异步替换为状态立绘或强行缩放 UI；未选人物时回退默认图标。
- 自制词条/助战的生效条件与挂载状态统一交给原版触发循环；只有已挂上的来源才执行回合、受击、命中、击杀、结束步骤。修复条件不满足仍执行以及 `every` / `hold` 语义不一致；`hold` 中断时完整回退，恢复后可重新挂上。
- 自制词条多份会叠加基础原版效果与获得时步骤；自制助战补份会重新结算获得时步骤并叠加基础效果。修复带条件的 `every` 助战首次到点多补一份。
- 回血/气力/伤害百分比按战斗中实际最大气血/气力计算；直接修改当前值不再调用会重建战斗属性的 `SetStat`。实时改数值时备份并恢复引擎的 `ModifyList`。
- 改善自制来源失效时对共享基础效果的处理；修复 `atLevelTalents` 逐级赠技与满级赠技连锁展开时的丢失问题。
- 自制编辑器（武学、技能、装备）新增「逐级赠送技能」：切换等级、添加/删除原版或自制技能；武学预览和界面摘要同步显示逐级赠技。
- 联机双方请更新到相同版本。

# v4.29.42 逐级赠技、教程页与联机加固 · 2026-12-17

- 自制武学、技能、装备新增 `atLevelTalents` 字段：`{ "等级": ["技能Id"] }`，等级键 1 至 30，达到对应等级即授予技能；支持 `@skill:自制技能编号` 与自制技能之间的连锁授予（最多展开 8 轮）。满级 `atMaxTalents` 规则不变；字段参与校验、保存、导入导出包与联机指纹。
- 自制窗口新增「教程」页签：展示原版五类对象的机制对照、当前加载的真实 Id 示例、JSON 示例与联机提示。
- 自制助战头像在 Addressables 异步资源加载完成后自动刷新为高清头像，保持比例并放大 1.35 倍，不再停留在低清回退图。
- 联机报文加固：字符串按 UTF-8 字节上限截断，不切断多字节字符与代理对；读取越界时标记为无效；开局、回合、结算报文均校验最小长度、模式、阵营、连战回合号与请求号，异常数据包直接拒绝。
- 新增文档 `NETWORK_AUDIT.md`（联机风险审计与中继建议）与 `ORIGINAL_IMPLEMENTATION.md`（原版实现对照与教程页说明）。
- 联机双方请更新到相同版本。

# v4.29.41 自制战斗显示与助战头像 · 2026-12-15

- 自制词条与助战进入战斗后会像原版一样显示在角色旁边：词条显示为状态条、助战显示为头像图标，名称与说明来自自制定义并随本地化解析；来源失效或被移除时显示同步消失，同场不重复叠加。
- 自制助战可选人物头像：定义新增 `avatar` 字段（人物 Key，留空回退默认图标），编辑器提供头像选择与清空按钮，可按名称或编号搜索；头像随保存、导出/导入包和联机指纹传递。
- 自制技能页的赠送区域按钮改为技能专属文案（「技能满级附带词条」「技能满级再授技能」），与武学页区分，功能规则不变。
- 编辑器内容高度按行数向上取整，新增头像行后滚动范围正确。
- 联机双方请更新到相同版本。

# v4.29.40 自制失效条件与技能上限 · 2026-12-15

- 自制词条与助战的失效条件（`expire`）现在会真正生效。条件成立后本场停用该来源：不再触发它的步骤与条件，撤销它给出的数值与属性折算，移除它挂上的原版效果与计时器，并摘掉人物标签。
- 失效条件沿用原版写法：`afterN`（获得后 N 回合，从挂上时开始计时）、`hurt` / `safe` 与 `hp` / `mp` / `foehp` / `foemp` / `round` 等指标条件。角色面板单独填写的失效条件优先于自制定义的默认值；「持续生效」的触发条件仍不会被失效循环移除。失效状态每场战斗重置。
- 独立自制技能的等级上限统一为 1 至 30，与登记上限一致，修正界面能拉到 999 级的问题。没有数值效果的自制技能会明确显示「没有数值效果」。
- 联机双方请更新到相同版本。

# v4.29.39 武学预览与自制内容 · 2026-12-12

- 武学默认分行显示技能和属性。未学预览满级，已学显示当前等级累计。原版武学合并等级曲线与逐级属性，标出门槛、趋向 50 和负值。技能显示首次授予等级。点「技能属性」可切到「只看技能」，两侧独立切换。
- 自制装备可选防具、武器、平射、抛射、陷阱、制毒、炼丹七种槽位。旧定义缺省为防具。分类文字独立，同槽替换规则与原版装备共用。
- 装备满级可授予技能和词条。技能满级也可再授技能，受技能槽、禁用和循环检查约束。手选与赠送同一技能取较高等级。相同的原版技能载体只向游戏提交一次，各自入槽的自制加成保留。
- 修正词条和助战编辑器中给步骤选择原版词条时误写到基础效果的问题。更换操作时重置不兼容的键，隐藏不适用的参数。
- 旧内容包如在装备或技能中手填了以往无效的满级赠送字段，升级后将按新规则生效。联机双方请更新到相同版本。

# v4.29.38 锦标赛抽签与成长 · 2026-12-12

- 「玩法」分为对战规则、赛后成长、奖池名单三页。新增三个开关，默认都关闭。原有选项继续有效。
- 「胜方选牌」允许玩家为本地赛事的胜方从最多三张牌中选择一至两张。选牌暂停计时，可查看受益队员，放弃余牌保留已选奖励。「逐级修炼」让胜方武学每次只升一级，适合循环赛。败方安慰奖单独设置。
- 「轮换首发」让仍有比赛的双方小队在整场结束后把首发移至队尾。单挑和三局两胜的中间局不轮换。
- 奖池可以按名称或编号搜索。发奖检查全队可用名额和禁用词条，修复只看队长、随机漏掉可用奖励和奖池过早重置的问题。
- 抽签按赛制预览首轮对手，指针选中的队伍拿 1 号签。全部随机默认保留队内顺序，也可主动打乱。修正从小队切回单挑时旧队员覆盖单挑签位的问题。
- 转盘成功落位才记录已抽，指定人选同样遵循「仅抽一次」。修复追加队员覆盖首发、配置排序变化抽错人等问题。抽签和转盘各自可在当前窗口撤销最近一次操作。
- 锦标赛仍为本地模式。远程对战请双方更新至相同版本。

# v4.29.36 锦标赛更新 · 2026-12-12

- 新增第六种赛制「瑞士轮擂台」。瑞士轮结束取前四名，第三和第四先战，胜者依次挑战第二和榜首。4、8、16 队分别安排 7、15、35 场对阵，单挑和小队均可玩。开启决赛三局两胜时，仅擂台最后一场采用。
- 新增完整对阵计数、暂停倒计时、立即继续、赛程回顾。回顾显示双方参赛名称和最终比分，最近结束的对阵在最上方。看战报或回顾会暂停推进。冠军结算仍可查看全程记录。
- 四强小组赛改为四队单循环取前二，再打决赛。八强和十六强小组赛交叉出线，同组队分居不同半区。积分表按组显示名次，循环赛和组内同胜场先比同分者互相交锋的胜场，最后比签位。
- 普通瑞士轮及循环赛只在进入最后一轮时确定一次榜首之战。双败调整败者组落位，降低过早重逢的概率，总决赛仍然不设重置赛。
- 防止缺员小队按单挑开战，避免连战旧队列、旧比分影响锦标赛。极速小队战按场次去重。修正随机换人后预览未更新、重开窗口回到八强、弹层误按回车开赛等问题。
- 双方联机需使用同版。锦标赛仍为本地模式，赛程回顾限当前一届，尚无跨重启续赛功能。

# v4.29.35 开发测试版 · 2026-12-12

- 新增「规则 → 轮流封招」。从第 1 回合开始，依次禁嘴攻、捅人、备揍、暗器和绝招，每五回合循环。自动出招、联机手操受限，单机手操和游戏强制动作例外。观战条和联机招式条预告下一轮。
- 手操限时 90 秒，先选一方最多等 120 秒。超时按闲置处理，角色强制动作优先。原版按钮误点禁招可以重选。无合法替代招时自动闲置。
- 联机连战分场传递选招，每场清理已结算标记，保留提前到达的次场首招。客端按房主的结果换人或进入投票。断开连接后清空对方上次报来的队列。
- 房主同步禁令、回合上限、局间回血、技能上限、词条叠加上限和助战上限。客端临时应用这六项，离房自动恢复。双方需同为 4.29.35。
- 限时决胜按未舍入的血量比例比较。首轮不再提前结算「回合结束」与「上轮未受伤」。战报按场清空，记录进入动作结算时的双方招式。
- 保存或合并内容包前检查外部文件变化。草稿不会被自动重读替换。出现冲突先点「导出包」，再检查文件，必要时两次点击「重读」放弃草稿。备份、导入前请核对同编号作品。

# v4.29.34 开发测试版 · 2026-12-12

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

### 产物

- 开发包 CricketArena_4.29.34.zip，1134690 字节，SHA256 `3c3b1076c96d44294586596407fa6edbc232ab326e349371063069c98ff0f197`。
- DLL 1277952 字节，SHA256 `b149a1046083921a5ce27f3556d28724ed968eebbf822eaa7865195ed79506a1`。dist 与 release 相同，稳定回退仍为 4.23.95。
- 指定工作区 source 与 D:/lomcricket/mod/CricketArena 已同步。测试项目默认读工作区 source，仍可指定 LomSrc。运行 `bash run_tests.sh` 或分别执行 `dotnet run --project tests/engine -c Release`、`dotnet run --project tests/conditions -c Release`、`dotnet run --project tests/net -c Release`。

# v4.29.33 开发版（自制内容：练满能挑自制技能与原版词条、列表说明改中文）

发布：2026-12-11（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.29.33.zip`（1130707 字节，SHA256 `25847c0afb754999e626337b0903b0eae2132e9b67005529ce54f972bf5be91c`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1273856 字节，SHA256 `2941f97f34e7c2a7e05dc4c74bc80157b7351d246c1606ddf6fd862b6150c176`）
- README.txt：263202 字节，SHA256 `8241398eeb706c7461a02b629f766664b046fcafef01ff136cb94c20652d3139`
- 三份 .md：README.md（本文件同目录）、RELEASE_NOTES.md（本文件）、HANDOFF.md

来源：用户 m12119（截图 m12118）——「调整自制武学中不能选择自制技能和原版词条的问题」「自制武学效果显示的还是英文（str / disp / hp）而不是中文，技能显示成编号（3118）」「将福缘替换成命运」「检查并修复可能存在的bug」。

## 一、能选得更多了

- **练满送技能：自制技能也能挑**。`ArenaUI.Custom.cs` 的技能选择器原来有一条 `if (pickSkill && ArenaData.IsCustomSkill(ti.Id)) continue;`，本意是「载体技能只能借原版技能」（`AppendCustomSkills` 用 `GetTalent(def.borrow)` 建 `TalentInfo`），却把 mode 6（武学练满送）一起滤掉了，于是自制技能怎么都选不到。本版把限制收回到载体分支，mode 6 里自制技能（`@skill:xxx`）与原版技能同列，标题写「选一条技能（自制 / 原版，武学练满时学会）」。
- **满级送词条：原版词条也能挑**。mode 2 的列表原来只遍历 `ArenaData.CustomSpecials`，本版在其后追加 `for (int i = 0; i < ArenaData.Specials.Count; i++)`（`if (sp == null || ArenaData.IsCustomKey(sp.Key)) continue;`），行文案「名字  [key]」，空列表提示改成「还没有可用的词条（自制词条和游戏原版词条都没有匹配的）。」，`DrawBookBody` 的标题改成「练满时送的词条（自制 / 原版都行）」。
- **两条校验放行**：`NormalizeBook` 里原来那句「（武学）练满时送的技能 `xxx` 不是游戏自带的技能 Id」会把 `@skill:` 误判成错，已删除；原版技能的合法性改由新加的 `ValidateCustomRefs` 在读完之后统一查。

## 二、练满真的学得到（引擎侧）

- `ArenaData.cs AddBookTalentGrants(BookInfo info, int level, Dictionary<string,int> into)` 的自制武学分枝原来写 `into[tid] = cur + 1;` —— 技能等级恒等于 1，而原版技能有 3~5 级，挂上去只有最低档。本版按技能自己 `MaxLevel` 给：`int grant = ArenaData.IsCustomSkill(tid) ? ArenaData.CustomSkillMaxLevel(ArenaData.GetCustomSkill(tid)) : Mathf.Max(1, ArenaData.GetTalent(tid).MaxLevel); if (grant > cur) into[tid] = grant;`，并打 `Plugin.Log.LogInfo("[custom] 武学 " + info.Id + " 练满送技能 " + tid + "（Lv" + grant + "）");`。
- 链路口径与游戏一致：武学 `Levels` 里的 `MartialLevelupStatType.天賦` → `AddBookTalentGrants` → `ArenaRuntime.AddTalents` 用 `item.Data.CombatSkillKey` 走 `controller.AddStateEffect(key, 0)` 挂到人物身上。自制武学的 `BookInfo.Levels == null`（以前在这里被 `if (info?.Levels == null) return;` 早退，一条技能都送不出来），所以由 `atMaxTalents` 在练满那一刻补上。

## 三、界面文案：中文名与真名字

- `ArenaData.Custom.cs` 新增 `public static readonly string[] CustomStatKeys`（27 项）与 `CustomStatNames`（血量 / 气力 / 体力 / 内力 / 轻功 / 修养 / 嘴力 / 命运 / 防御 / 道德 / 性情 / 处世 / 刀剑 / 拳掌 / 暗器 / 内功 / 抗毒 / 抗麻 / 心相 / 血毒 / 神经毒 / 捅人 / 备揍 / 暗器伤害 / 命中 / 骰子 / 攻击骰），以及 `StatDisplayName(string key)`（大小写不敏感，未知 key 原样返回）/ `SpecialDisplayName` / `TalentDisplayName` / `SpecialNameList` / `TalentNameList`。
- `CustomDeltaText` 改走 `StatDisplayName`：列表行从「每级 str+5、disp+5　满级 hp+50　满级学 3118」变成「每级 体力+5、性情+5　满级 血量+50　满级学 擒拿手」；`CustomSkillSummaryText` / `CustomBookSummaryText` 的「满级给 / 满级学」改用 `SpecialNameList` / `TalentNameList`，技能与词条都显示游戏里的名字，查不到才回退到 key / Id。
- `ArenaUI.Custom.cs` 里的 `CustomStatKeys` / `CustomStatNames` 改成引用 `ArenaData` 的那份（同一个 `partial class`，以前两处各存一份字面量，改一处另一处就忘）。
- 「福缘」→「命运」：`fate` 键不动，只改显示名，编辑器按钮、`StepText`、折算说明、条件提示的中文对照行一起变。

## 四、引用校验与测试

- 新增 `ValidateCustomRefs(List<string> warns)` + `CheckAtMaxRefs(string id, string[] specials, string[] talents, int no, string section, List<string> warns)`，在 `LoadCustomContent` 里（`_customInfo` 写报告之前）调用：自制词条 / 自制技能找不到、把 `@sup:` / `@book:` / `@skill:` / `@equip:` 当词条填、原版词条 key 在游戏里不存在、技能栏填了非技能前缀、原版技能 Id 不存在 —— 各给一条中文警告。这类「静默挂空」以前只能进战斗才发现。
- `Plugin.cs` 版本号 → 4.29.33，`tests/net/Stubs.cs` 的 `Plugin.Version` 同步。
- `bash run_tests.sh`：engine 4/8/16 三套 `failures=0`、conditions `ALL OK`、net `SESSION OK / ALL OK`；`dotnet build -c Release -t:Rebuild` 0 警告 0 错误。
- 本轮没加新单元测试：新逻辑全挂在 Unity 类型上（`TalentInfo` / `SpecialInfo` / `BookInfo`），测试工程里没有对应桩，硬写只能测字符串函数。

# v4.29.32 开发版（全项目自查：又修掉 11 个 bug）

发布：2026-12-11（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.29.32.zip`（1129254 字节，SHA256 `a484bc3aa3d8bf8a5e76d04349f86a2a8affdf7df782c0c00b8399886269279a`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1271296 字节，SHA256 `107388b9cfd4882034da5cfcc6ab7f30dae40cc28428ecb9e5a04eaa662197cf`）
- README.txt：261967 字节，SHA256 `5c6e8c3c4511718de47c2fd56b998a98198cb2220cd7291b7d8db064f364a9da`
- 三份 .md：README.md（本文件同目录）、RELEASE_NOTES.md（本文件）、HANDOFF.md

来源：用户 m11813「检查并修复本MOD可能存在的bug」。数据层 / runtime / net / ui 四路通读，逐条核对后修，误报不改。

## 一、战斗与赛制

- **单人赛决赛永远打不完**：`ArenaRuntime.Tournament.cs:413` 的 `TMatchStarted = true;` 写在 `if (!TMatchSeries) { TMatchLeftWins = 0; TMatchRightWins = 0; TMatchStarted = true; }` 里，而 `TMatchSeries` 在 `TournamentBoTarget() > 1` 时已为真 —— 决赛（三局两胜）永远不置位。`ArenaRuntime.cs:4988` 的 `if (TournamentActive && !SquadMatchActive && TMatchStarted)` 因此进不去，落到 `:5063` 的兜底 `TPending = true; TDeadline = … + 3f;`，每 3 秒重开同一场，比分停在 0:0，冠军不写。修法：`TMatchStarted = true;` 移出 `if (!TMatchSeries)`（小队分支本来就在 if 外）。
- **自制步骤一回合结算两次**：`ArenaRuntime.cs:2949`（`WrapStartRound`，`_arenaRounds++` 后无条件 `TickCustomSteps()`）与 `ArenaRuntime.cs:247`（`TickSpecialTriggers` 的 `gr != _lastGameRound` 分支里 `if (gr > _arenaRounds) _arenaRounds = gr;` 之后又调一次）重复，`ArenaRuntime.Custom.cs:202 TickCustomSteps` 没有去重门 → 「每 N 回合」（`_arenaRounds % every`）与 `TickCustomTimers` 的限时步骤各算两遍。修法：新增 `private static int _customStepsRound = -1;`，`TickCustomSteps()` 开头 `if (_customStepsRound == _arenaRounds) return; _customStepsRound = _arenaRounds;`，`ResetCustomRuntime()` 末尾复位。
- **取消赛事后队名残留**：`CancelTournament()` 清了 Setup / Builds / Teams / Bracket / TPending / TMatchSeries / TMatchStarted / TChampion，漏了 `TournamentSetupTeamNames`，下一届还显示上一届的自定义队名。修法：末尾逐项清空。
- **持续型词条 / 助战重复起叠加协程**：`ArenaRuntime.cs:426`（词条）与 `ArenaRuntime.Supports.cs`（助战）的 hold 分支每个 0.35 秒 tick 都可能 `RunCoroutine(AddSpecial(...))`，没有 in-flight 标记。修法：新增 `private static readonly HashSet<string> _whilePending`，包装协程 `AddSpecialTracked(wk, ctl, key, copies, exact)` / `AddSupportTracked(wk, ctl, key)` 在 `finally` 里移除标记；`ResetOnceSpecials()` / `BeginOnceBattle()` 各清一次。

## 二、战报与战绩

- **写盘失败时战绩漏记、行缓存跨场累积**：`ArenaRuntime.Report.cs ReportFinish(bool leftWon)` 里 `:145 if (_reportRows.Count == 0) return;`、`:167 StatsAdd(leftWon, _reportRows.Count);`、`:168 _reportRows.Clear();` 全在写盘成功路径上，`:171 catch` 吞异常时三者都不执行。修法：`FlushReportRow()` + `StatsAdd(...)` 提到 try 前，`_reportRows.Clear()` 放 `finally`。
- **单机连战记成「单场」**：`ArenaRuntime.Stats.cs:74 CurrentModeName()` 只判 `ChainMode`，但单机连战用的是 `ChainActive`（`ChainMode` 只在联机 `NetChainNextRound` 里置真）。`ReportFinish` 在 `ArenaRuntime.cs:4833` 调用，早于 `:4860` 的 `ChainActive` 清理，所以那时它仍为真。修法：`if (ChainActive || ChainMode) return "连战";`。

## 三、联机

- **自制内容发给对面被静默截断**：`Net/NetSession.cs SendCustomPack()` 原来只拦 `ArenaData.PackMaxChars`（24000 **字**），而 `NetWriter.Str` 的上限是 32767 **字节**（汉字 3 字节）→ 约 1 万字的包会被截断，对面必然导入失败。修法：按 `Encoding.UTF8.GetByteCount(text)` 判，超过 30000 直接提示「自制内容太大，先在「自制…」里导出成包手动发」；`Net/NetProto.cs NetWriter.Str` 截断前打一条 `[net] string too long, truncated` 警告。
- **自制技能在繁体环境被改名**（数据层，但只在跟随游戏语言时触发）：`ArenaData.cs:1606 Relocalize()` 的 Talents 循环用 `t.Data.GetIdKey()` / `GetDescKey()` 覆盖名字与说明，而自制技能的 `Data` 是借来的原版载体资产 → 启动后自制技能显示载体名，查不到表时变成 `@skill:xxx`，说明被换成载体说明。修法：`if (IsCustomSkill(t.Id)) continue;`。
- **修好但不影响功能的两处加固**：`Net/NetSession.cs ResetLink()` 补清 `PeerCustomCount / PeerCustomHash / CustomMatched`；`Net/NetRooms.cs NetListener.Dispose()` 把还在等待的 socket 全部关掉。

## 四、界面与性能

- **自制窗口（`ArenaUI.Custom.cs`）**：页签行右侧「导出包 / 导入包 / 发给对面」在 `win.width < 834`（含 1366×768 + 缩放 1.5）时压到「装备 / 技能」页签上抢点击 → 加 `bool packRoom = win.xMax - (win.x + 636f) >= 276f;`，不够宽就不画；效果步骤卡片第三排「持续」一组固定在 `x+246`（右端 `x+474`）会伸出卡片 → 改成 `float dx = Mathf.Max(246f, w - 236f);`；`OpenCustomWindow()` 重开时复位 `_customListScroll / _customBodyScroll / _customPickScroll` 与 `_customPickSearch`；`AddCustomBlank()` / `DeleteCustomSelected()` 复位正文滚动。
- **结算页（`ArenaUI.cs`）**：四颗按钮原来写死 `win.x + 74/268/462/656`（宽 170），窗口宽 < 826 时「返回」跑出窗口 → 改成 `float bslot = (win.width - 40f) / 4f; float bwide = Mathf.Max(120f, bslot - 18f);` 均分。
- **选人窗口**：人物列表高度会算成负数（整块消失）→ `float listH = Mathf.Max(120f, win.height - 112f - (listTop - (sf.yMax + 8f)));`；「加入第 N 队」分支的 `continue;` 跳过 `GUI.enabled = savedPrev;` 还原，同帧后续控件全变灰 → 补还原。
- **其它窗口**：抽奖历史区 `Mathf.Clamp(win.height - 330f, 160f, 340f)`；规则面板 `Mathf.Min(640f, Mathf.Max(vh - 30f, 470f))` 且窗口 < 560 时不画那两行战报提示；雷达图 `chartSide = Mathf.Max(120f, Mathf.Min(chartSide, lx0 - win.x - 40f))`；战报明细列按 `float cs = Mathf.Min(1f, width / 880f);` 等比缩放（新增 `Rect Col(x, w, y, h, s)`）；联机窗「复制我的地址 / 生成邀请码」改右对齐；战斗调整窗在某一方没人物时补一颗「关闭」；对阵图每帧 `new GUIStyle` 改成 `UiTheme.Derived(...)`；规则面板回合上限输入框跟随外部写入同步。
- **列表缓存**：`ArenaUI.cs:2402 ListCached` 与 `:2346 CachedGrantedTalents` 只留一个槽，左右两栏同页签时签名交替、缓存每帧 miss、各做一次全量 `Where/OrderBy/ToList`。修法：改成按「kind|版本号|签名」与 build 分槽的 `Dictionary`，上限 32 / 8 时整体清空。

## 五、判定不改与已知限制

- **误报不改**：`ArenaRuntime.cs:4014 ApplyDebugCharOverride` 没有 `Plugin.DebugMode` 门控 —— `leftchar.txt / rightchar.txt / stats_left.txt` 是 `README.txt:1068 / :1080` 写明的隐藏覆盖入口，加门控会破坏既有功能。
- **已知限制**：房主结算卡超过 20 秒时，迟到的 `MsgEnd` 会被 `Net/NetBattle.cs:818 OnPeerEnd` 当成新一局的结算（该函数只有 `if (!Active || HostEnded) return;` 守卫）；根治需要给协议加局号，本版未做，暂以「结算别卡太久」规避。

## 六、测试与产物

- 构建：`dotnet build -c Release -t:Rebuild`（workdir `D:\lomcricket\mod\CricketArena`）0 警告 0 错误。
- 测试：`bash run_tests.sh`（workdir `lom_cricket_mod`）engine 4/8/16 `failures=0`、conditions `ALL OK`、net `SESSION OK / ALL OK`。
- 产物：DLL 1271296 字节 `107388b9cfd4882034da5cfcc6ab7f30dae40cc28428ecb9e5a04eaa662197cf`（dist / release / 游戏插件三处同哈希）；README.txt 261967 字节 `5c6e8c3c4511718de47c2fd56b998a98198cb2220cd7291b7d8db064f364a9da`（四处同哈希）；开发包 1129254 字节 `a484bc3aa3d8bf8a5e76d04349f86a2a8affdf7df782c0c00b8399886269279a`（11 项）。
# v4.29.31 开发版（自制功能自查：修掉 9 个 bug）

发布：2026-12-11（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.29.31.zip`（1126729 字节，SHA256 `d68e5000cf2462503f6105889e8bf2344a15c3ba74641b47b5a56e13e4c0319e`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1267712 字节，SHA256 `e2186e114d73bcdf0f55f93fa4ccc0c2cfe07b6dde058c04709580cc0e10d3c9`）
- README.txt：259561 字节，SHA256 `7e2700fb7b2bda3b1bc38941c8423c0b008a0ca572ee0e75b5179ddb06eb312b`
- 三份 .md：README.md 396376 字节、RELEASE_NOTES.md（本文件）、HANDOFF.md

来源：用户 m11400「检查并修复自制功能目前可能存在的bug」

## 一、数据安全（最要紧：会把配置清空）

- `ArenaData.Custom.cs` 的 `LoadCustomContent` 一进函数就 `CustomSpecials.Clear()` … `CustomEquipByKey.Clear()`（原 430-440 行）把内存里全部自制内容清空，然后才去读文件；JSON 语法错误那一支（原 466-473 行）只写报告就 `return`。结果：文件被改坏一次（手改漏个逗号、编辑器崩在半路）→ 游戏里自制词条全消失，玩家以为没保存、再点一次「保存」→ 空列表写回磁盘，**内容永久丢失**（只剩 `.before_edit.bak` 那份）。
- 现在先 `JsonLite.TryParse` 成功、`JsonLite.Object(root)` 非空，才执行整段 `Clear()`；读不通就保留上一次的内容，只在 `custom_content_report.txt` 顶部写「JSON 语法错误：…」。

## 二、删掉的条目还在生效

- 游戏目录字典（`TalentById` / `BookById` / `SupportByKey` / `EquipByKey`）在 `ArenaData.cs:572/619/668/1955` 都是「不 Clear、只往里塞」；`AppendCustomSupports` / `AppendCustomSkills` / `AppendCustomEquips` / `AppendCustomBooks` 也只删列表里的旧项、不动字典。于是删掉的自制技能 / 武学 / 助战 / 装备在字典里留着旧对象，`ArenaRuntime.cs:4509 ArenaRuntime` 拿 `ArenaData.GetTalent(kv.Key)` 照样拿得到 → 「删除」看起来生效、战斗里照旧挂效果。
- 新增 `PurgeCustomCatalog(int kind)`（0 助战 / 1 技能 / 2 装备 / 3 武学）：四个 Append 开头把字典里 `IsCustomSupport` / `IsCustomSkill` / `IsCustomEquip` / `IsCustomBook` 的键先收集再 `Remove`，随后循环把还定义着的补回去。`AppendCustomSkills` 的 `PurgeCustomCatalog(1)` 放在 `CustomSkillCarrier.Clear()` 之后、`if (CustomSkills.Count == 0 || Talents.Count == 0) return;` 之前，全删空时字典也会干净。

## 三、保存写不出坏 JSON、when=kill / end 不再被吞

- `ArenaData.Custom.Save.cs:171-188 WriteSpecial`：steps 的逗号按数组下标数（`if (i > 0) sb.Append(",")`），`steps[0]` 是 null 时会写出 `[\n ,{…}]`，整份配置变成非法 JSON（下次启动一条都读不出来）。改成 `bool firstStep` 标志，按真正写出去的条数数逗号。
- 校验 `ArenaData.Custom.cs:621` 只认 `add / round / hurt / hit`，但编辑器 `CustomWhenKeys` 与运行时（`ArenaRuntime.cs:224` 传 `end`、`:264` 传 `kill`）都支持 6 种 → 写 `when = kill` 的步骤保存后重读被改成 `add`（自己被打倒时才触发的效果变成开战就触发）。现在 6 种都认，警告文案与 `WriteReport` 的写法说明一起改。

## 四、联机指纹与天赋槽排序

- 指纹 `ArenaData.Custom.Pack.cs:38-45` 只混 `(byte)(text[i] & 0xFF)`，汉字落在 U+4E00 以上、高字节全丢 → 只改名字（同为两三个汉字、低字节凑巧相同）的两个包指纹相同，握手核对会误判「两边一致」。现在高、低字节都混。
- `CanonicalText` 的 steps 段（`Pack.cs:74-76`、`:93-95`）只写 when / every / op / target / key / value，漏了 `pct` / `from` / `ratio` / `duration` → 折算比例不同、其它都相同的两个包指纹相同。现在四个字段都进指纹。
- 天赋槽排序 `ArenaRuntime.cs:4526`、`ArenaData.Compute.cs:509` 用 `it.Data.Id` 去 `build.Talents` 里判优先级，而自制技能的 `Data.Id` 是借来的载体 Id（`build.Talents` 的键是 `@skill:xxx`）→ 自制技能永远算「其它」排最后，容易被 `MaxTalentSlots` 截掉。两处都改成按 `map` 的键排，并补 `ThenBy(kv.Key, StringComparer.Ordinal)` 让顺序稳定。

## 五、无效配置的提示

- `ToSkillDef` 漏读 `atMaxTalents`（`ArenaData.Custom.cs:911-922`），而 `WriteBook` 对技能也写这个字段 → 导出再导入丢字段；补一行。
- `heal` / `stamina` / `damage` 根本不用 `st.from`（`ArenaRuntime.Custom.cs:333-353` 只看 `pct` / `value`），校验却对任何 op 都收 `from` 也不提示；现在 op≠stat 且 from 非空会警告并清空，from 用 `ArenaData.StepIndex` 校验存在性，`ratio == 0` 归 100。
- `borrow` 填成自制技能（不能拿自制技能当载体，`PurgeCustomCatalog(1)` 也会先把自制技能从字典里清掉）以前静默失效，现在会警告。

## 六、测试与产物

- `tests/conditions/Program.cs` 新增一节「4.29.31：steps 的 kill / end / from 与 skills 的 atMaxTalents」9 条断言：null 槽位仍占位、`when=kill` / `when=end` 读得回来、`from` / `ratio` / `duration` 读得回来、技能 `atMaxTalents` 往返正确（该工程 `Check` 只有两个参数；局部变量名不能碰外层已有的 `st1` / `st2`）。
- `bash run_tests.sh` 三套全绿（engine 4/8/16 `failures=0`、conditions `ALL OK`、net `SESSION OK / ALL OK`）；`dotnet build -c Release -t:Rebuild` 0 警告 0 错误。
- 产物：DLL 1267712 字节 `e2186e11…0e10d3c9`（dist / release/CricketArena / 游戏插件目录三处同哈希）、README.txt 259561 字节 `7e2700fb…06eb312b`（四处）、开发包 1126729 字节 `d68e5000…e4c0319e`（11 项，rollback 仍 4.23.95 / 1071104）；协议仍 v2（`MsgCustomInfo = 22` / `MsgCustomPack = 23` 未变），`Plugin.Version` 与 `tests/net/Stubs.cs` 同步 4.29.31。

# v4.29.30 开发版（小按钮不再显示省略号 + 自制窗口改中文 + 武学送技能）

发布：2026-12-11（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.29.30.zip`（1124887 字节，SHA256 `6979611d31ff10469309c1ebcdbe0969f0fd2432b860a1851207de7037fe092b`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1265152 字节，SHA256 `227ad125e3898175251702a09eaab843e11ab875a95746d03798680b2c15af8e`）
- README.txt：257406 字节，SHA256 `e80e23755150b0f84fc545aed695752d63a144069ecb89ac9a8f02e648813e2c`
- 三份 .md：README.md 391590 字节、RELEASE_NOTES.md（本文件）、HANDOFF.md

来源：用户 m11242 提三条——「修复本MOD部分按钮显示的是省略号的问题；调整自制窗口内的英文，将其替换成对应的中文，例如mp对应气力、HP对应血量；原游戏似乎是通过武学获得技能，通过技能获得词条，检查自制功能有没有出现错误」

## 一、按钮显示省略号（需求①）

- 现场：自制窗口里一排 26 像素宽的小按钮（`＋` / `－` / `×` / `-10` / `+10`）全都只显示一个「…」。
- 根因一：`UiTheme.cs:911` 的 `Button.padding = new RectOffset(8, 8, 4, 4)`，26 宽的按钮扣掉左右 16 只剩 10 像素可用宽。
- 根因二：`UiTheme.cs:811 Btn(Rect, string, GUIStyle)` 先按原字号量，放不下就从 15 起逐级缩（`fsMin = Mathf.Max(9, RoundToInt(fs0 * 0.6f))`）；缩到 9 还放不下、高度又不够两行，就落到 `UiTheme.cs:832 return GUI.Button(r, Ellipsize(s, small, avail), small);`。
- 根因三：`UiTheme.cs:786 Ellipsize`：二分找「前 n 字 + …」，`lo <= 0 ? "…" : ...` —— 单个「＋」都放不下时直接返回「…」。所以按钮不是被裁掉，而是整颗变成了省略号。
- 修法：新增 `private static readonly Dictionary<string, GUIStyle> _btnTight` 与 `BtnTightStyle(GUIStyle baseStyle, int fontSize)`（key = `GetHashCode(baseStyle) + "|t" + fontSize`，`padding = new RectOffset(2, 2, 0, 0)`、`margin = new RectOffset(0, 0, 0, 0)`、`wordWrap = false`）；`Btn` 在省略之前先用紧贴边距量一遍，放得下就画原字；仍放不下但原文长度 ≤ 3 也照样画原字（宁可压着边框，不再显示「…」）。`Build()` 里 `_btnFit.Clear()` 之后补 `_btnTight.Clear()`。

## 二、自制窗口英文换中文（需求②）

- `ArenaUI.Custom.cs` 的 `CustomStatKeys`（27 项，写进 JSON 的键，不能改）旁边新增 `CustomStatNames` 27 项对照：血量 / 气力 / 体力 / 内力 / 轻功 / 修养 / 嘴力 / 福缘 / 防御 / 道德 / 性情 / 处世 / 刀剑 / 拳掌 / 暗器 / 内功 / 抗毒 / 抗麻 / 心相 / 血毒 / 神经毒 / 捅人 / 备揍 / 暗器伤害 / 命中 / 骰子 / 攻击骰（前 19 项与 `ArenaUI.cs:3853 StatRows` 一致，后 8 项取 `ArenaData.Compute.cs:907` 的全名）。
- 四个帮助函数：`StatName(key)` 键 → 中文；`StatLabel(key)` → 「血量 hp」；`SpecialName(key)` 原版词条 → 「名字 [编号]」；`TalentName(id)` 原版技能 → 「名字 [编号]」。
- 落点：效果步骤「数值：」按钮改 `CustomStatNames[ki]`；「＋ 加一项」之后的行首按钮改 `StatLabel`（130 宽，「－」/数值/「＋」/「×」依次排在 134 / 168 / 200 / 234）；折算按钮 `"按 " + StatName(fromKey) + " 折算"`；`StepText` 里数值键、折算属性、原版词条都走中文；载体按钮 `TalentName(sk.borrow)`；「填原版词条编号，例如 C301」；挂原版词条 / 满级送词条的提示消息也带名字。
- 条件写法：引擎只认 `hp<50` / `every3+hp<50` 这套英文键，所以不能改；在示例下面补两行对照 `hp＝血量　mp＝气力　str＝体力　sta＝内力` / `dex＝轻功　round＝回合数　hurt＝本回合挨打`（该处 `y += 40f` 改 `76f`）。

## 三、「武学 → 技能 → 词条」链路（需求③）

- 原版链路：武学每级等级表里的**天賦**项 → `ArenaData.cs:1977 AddBookTalentGrants(BookInfo, int level, Dictionary<string,int> into)` 汇总（只认 `m.Stat.StatType == MartialLevelupStatType.天賦`，`GetNameKey()` 去掉 `"PlayerTalent/Name/"` 前缀得 id）→ `ArenaRuntime.cs:4536 AddTalents` 里 `key = item.Data.CombatSkillKey;` + `controller.AddStateEffect(key, 0)`，技能就是这样挂到人物身上 → 技能自身再带出词条。
- 查到的问题：自制武学的 `BookInfo` 是 `Book = null, Levels = null` 造的，而 `AddBookTalentGrants` 开头 `if (info?.Levels == null || into == null) return;` → **自制武学一条技能也学不到**，只能给数值 + 满级送词条。这就是链路上的断点。
- 修法：`CustomBookDef` 新增 `public string[] atMaxTalents = new string[0];`（练满送的原版技能 Id）；`AddBookTalentGrants` 开头加自制武学分枝 —— `IsCustomBook(info.Id)` → `GetCustomBook(info.Id)` → `level >= Mathf.Max(1, cdef.maxLevel)` 时逐项 `into[id] = cur + 1`，之后才走原来的 Levels 判断。
- 编辑器：武学页（Tab 1）在「练满时送的词条」下面新增「练满时送的技能（原版技能，练满自动学会）」列表 + 「＋ 选一条原版技能」（按钮宽 220，`_customPickMode = 6`，复用原版技能选择器，列表项 204 宽 / 步进 210）；技能页与装备页不显示这一栏。
- 存储 / 校验：`WriteBook` 写 `"atMaxTalents"`；`ToBookDef` 读回；`NormalizeBook` 逐项 trim，空项与「不是游戏自带的技能 Id」写进 `custom_content_report.txt`，零效果判定也把 atMaxTalents 算上；`CustomBookSummaryText` 摘要里补「满级学 …」。
- 内容包 / 联机：`ArenaData.Custom.Pack.cs CanonicalText` 的 books 段加 atMaxTalents（进指纹），`BuildPackJson` / `ImportPackText` 随 `WriteBook` 自动带上。
- 其余环节核查正常：自制技能（`@skill:` 借原版技能当载体，`AddCustomSkillEffect` 叠数值，满级走 `AddCustomBookSpecials` 的 `build.Talents` 分支送词条）、自制词条（`IsCustomKey` → `AddCustomSpecial`）、自制助战（`IsCustomSupport` → `AddCustomSupport`）、自制装备（`EquipInfo.Data = null` + `CustomEquipDelta`）都不依赖 `Levels`。

## 四、测试与协议

- `tests/conditions/Program.cs` 新增「4.29.30：自制武学的 atMaxTalents」7 条断言（`Check(bool, string)` 只有两个参数）：字段存在、两项、顺序、可解析、空数组、旧配置无此字段时为 0 项、`CustomBookSummaryText` 含「满级学」。
- `run_tests.sh`：engine 4/8/16 `failures=0`、conditions `ALL OK`、net `SESSION OK / ALL OK`；构建 0 警告 0 错误。
- 协议仍 v2（`MsgCustomInfo = 22` / `MsgCustomPack = 23` 未变）；`Plugin.Version` 与 `tests/net/Stubs.cs` 同步 4.29.30。
- 已知限制：自制技能仍必须借一条原版技能当载体；自制武学「练满送的技能」也必须是游戏自带技能 Id。

# v4.29.29 开发版（自制装备 + 自制窗口排版 / 点击穿透修复）

发布：2026-12-11（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.29.29.zip`（1123054 字节，SHA256 `8315f01be3e80155eb07c7f2972a0b22ca3fc790f606eb77acca1ef173d9b02c`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1262080 字节，SHA256 `350b59a6c741aabae657716510463c4f9ac088c4d2f62726d0a7142f035c4fa2`）
- README.txt：255620 字节，SHA256 `7c88494c4f329d79bdbdb6ff3cf7b2ea5d0e053b4400a1007151d525a5dad831`
- 三份 .md：README.md 387607 字节、RELEASE_NOTES.md（本文件）、HANDOFF.md

来源：用户 m10964 提四条——「如第1张图所示，调整这个窗口部分文字显示不全的问题；如第2张图所示，修复自制窗口内部分窗口没画底板，会误触背后按钮的问题；在自制功能增加自制装备；检查并修复目前和更新后可能出现的bug」。截图 1：自制窗口标题「自制内容（词条 1、武学 0、助战 0、技…」被右边缘截断、「这一栏空着＝…下面的步…」被截断、步骤卡片右侧「持续」控件压在卡片外；截图 2：挑原版技能的选择器完全没有底板，背后主窗口的「关闭 / 新建 / 保存」透出来。

## 一、自制装备（第六期）

- 数据：新增 `CustomEquipDef : CustomBookDef`（`id` / `name` / `desc` / `type` / `maxLevel` / `perLevel` / `atMaxStats`），前缀 `@equip:`；`ArenaData.Custom.cs` 新增 `CustomEquips` / `CustomEquipByKey` / `CustomEquipKey` / `IsCustomEquip` / `GetCustomEquip` / `AppendCustomEquips` / `CustomEquipDelta` / `CustomEquipText` / `ToEquipDef` / `NormalizeEquip`。
- 目录：`AppendCustomEquips()` 把每条定义包装成 `EquipInfo { Data = null, Key = "@equip:"+id, Name, Desc, TypeName = type 或「自制」, Type = UpgradeItemType.防具, MaxLevel }` 塞进 `ArenaData.Equips` 与 `EquipByKey`，并在 `ArenaData.Load()` 重建目录后补一次。
- 数值：`CustomEquipDelta(build)` 按 `perLevel × level` 求和，练满再加一份 `atMaxStats`；`ArenaData.Compute.cs` 把它合进 `equipEffect` 并写进 `result`，所以战斗里与武学 / 装备 / 天赋一起走覆盖层，互不抹掉。
- 界面：装备页（Tab 2）多一颗「自制…」→ 自制窗口第五个页签「装备」；列表 / 编辑表格复用武学那一套，只是跳过「练满时送的词条」。装备列表对 `IsCustomEquip` 开特例，否则 `Data == null` 会让 `EquipEffectText` 返回空串而被过滤掉。
- 槽位：自制装备一律算「防具」槽（`SetEquip` 会先删同分类的旧装备），同一时间只能穿一件。
- 内容包：`CustomTotal` / `CustomSummaryText` / `CanonicalText`（E 段）/ `BuildPackJson` / `ImportPackText` 全部带上装备；`SaveCustomContentRaw` 也写 `"equips"` 段。

## 二、窗口排版与点击穿透（需求①②）

- 标题截断：原来「自制内容（词条 N、武学 M、助战 K、技能 S）」整句放在 470 宽的 `GUI.Label` 里，五类计数一多就被裁；改成标题只写「自制内容」，计数另起一行用 `UiTheme.LabelFit`（放不下缩字号 / 省略）。
- 提示截断：`hp<50 / mp<30 / foehp<30 / mp>foemp / every3+hp<50，留空＝一直有效` 与「这一栏空着＝…」各拆成两行（单行 `GUI.Label` 不会自动换行）。
- 控件溢出：`ValueCtl` 固定占 188 宽（`rect.width` 参数没用上），原来「按% + 折算按钮 + 折算比例 + 持续」挤一行必然伸出卡片；改成第一行「按%」+ 折算开关、第二行折算比例 + 持续，卡片高度 186 / 步进 194 不变，`StepText` 下移到 `y+154`。
- 点击穿透：`DrawCustomPicker` 漏了 `GUI.Box(win, "", UiTheme.Window)`；更关键的是 IMGUI 里先画的按钮仍然吃点击 —— 现在 `DrawCustomWindow` 画自己控件前 `GUI.enabled = _customPickMode == 0`，画完恢复成 `true` 再画选择器（`关闭` 分支也先恢复）。

## 三、扫描到并修掉的 bug（需求④）

- `EnsureEquipCatalog()` 原来只看 `Equips[0].Data != null` 就 return，否则整表 `Clear()`；自制装备 `Data == null`，一旦排在第一位就会把整张装备表（含全部原版装备）清空。改成「任意一件有资产就直接 return」，清空后也补 `AppendCustomEquips()`。
- 选人界面数值栏：4.29.26 把自制武学 / 技能写进 `result` 却没在 `ownStats` / `addOn` 里扣，「自身」栏把自制加成算进自己那份、三栏对不上；现在 `cc` 参与 `ownStats[i] = max(0, withAll[i] - bk - eq - cc)`、`addOn[i] = bk + eq + cc`。
- 装备零增益告警：自制装备没有 `Data`，原来的「装备没有任何数值变化」告警会刷屏；加 `!IsCustomEquip(k)` 过滤。
- 编译期：`ArenaData.Custom.cs` 新用了 `UpgradeItemType`，补 `using Mortal.Combat;` / `using Mortal.Core;`（第一次 `error CS0103: 当前上下文中不存在名称"UpgradeItemType"`）。

## 四、测试与协议

- `tests/conditions/Program.cs` 新增「4.29.29：自制装备（equips）的 JSON 形状」7 条断言（能解析、1 条定义、id、maxLevel=10、perLevel.def=2、atMaxStats.hp=30）。
- `bash run_tests.sh`：engine 4/8/16 全 `failures=0`、conditions `ALL OK`、net `SESSION OK / ALL OK`；`dotnet build -c Release -t:Rebuild` 0 警告 0 错误。
- 协议仍 v2（`MsgCustomInfo = 22` / `MsgCustomPack = 23` 未变）。
- 已知限制：自制装备没有原版资产，游戏不会替它画图标 / 特效；自测工程不编译 `ArenaData.Custom.cs` / `ArenaRuntime.Custom.cs`，数值叠加只能游戏内实跑验证。
# v4.29.28 开发版（自制内容改用原版内容示范 + 修好助战列表 / 保存刷新 / 头顶标签）

发布：2026-12-10（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.29.28.zip`（1120291 字节，SHA256 `937ef028fe7874e8c894d1ff2c9b73b39b6dd8d7816f9ec82d16c212cab9f365`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1255936 字节，SHA256 `82c7f762101e647bc029362921fca2fb323b8bcfec6c6772a66ab3d68e8d2cfa`）
- README.txt：253687 字节，SHA256 `b6107b5877f5e2b9b4c9a190d957f06150a0e648c6daab51bda0fc12bc3f7cc5`
- 三份 .md：README.md 384125 字节、RELEASE_NOTES.md（本文件）、HANDOFF.md

来源：用户 m10755 提五条——「修复自制助战无法助战列表找到的问题；移除目前用来示例的词条、助战、武学，改用原游戏自带的进行示范；如图所示，修复自制词条仍然不能挂在如图战斗场景般挂在人物旁边的问题；移除战斗里自制词条以米色标签贴在人物头顶；检查并修复本MOD可能存在的bug」。附图为战斗截图：人物左侧一列「特殊 风力 / 特殊 火剑 / 技能 霹雳小弹弓 / 技能 身经百战 / 技能 自信心」，右侧对手同款列。

## 一、根因（现场核实）

- 自制助战消失：`ArenaData.Load()` 每次都会 `Supports.Clear()` 再重建助战目录，末尾只调了 `AppendCustomBooks()` / `AppendCustomSkills()` / `AppendCustomSpecials()`，**没有 `AppendCustomSupports()`**；而它只在 `LoadCustomContent()` 里被调用过 → 目录一刷新，自制助战就从列表里没了（词条 / 武学 / 技能因为在 Load 里重新 Append 所以还在）。
- 自制词条不显示在人物旁边：游戏那一列由 `CombatStateEffect` 实例渲染，而自制词条没有 `CombatStateEffectScriptable`；`AddCustomSpecial` 只跑 MOD 自算步骤，游戏自然不画。唯一能显示的办法是 `baseEffects` 借一条原版 key（`AddSpecial` → `ResolveEffectKey` → `controller.AddStateEffect(key, 0)`），此时名字与图标来自原版。
- 示例条目看不到效果：模板里的 `sample_rage` / `sample_guard` 的 `baseEffects` 都是空数组，所以即使挂上也什么都没显示。
- 现场：配置 `BepInEx/config/lom.cricketarena_custom_content.json` 1597 字节，含 sample_rage / sample_book / sample_guard；`custom_content_report.txt`（4.29.27）报「可用词条 1、武学 1、助战 1、技能 0」。

## 二、改动

- `ArenaData.cs`：`AppendCustomSpecials()` 之后补 `AppendCustomSupports()` —— 目录重建后自制助战重新塞回去。
- `ArenaData.Custom.cs`：新增 `SampleIds`（只认 `sample_rage` / `sample_book` / `sample_guard`）与 `IsSampleId()` / `PruneSamples()`，读配置时把早期自动写进去的示例从内存与索引表删掉，并用 `SaveCustomContentRaw()` 写回一次；`EnsureSections` 补的空段改成空数组（`books: []` / `supports: []` / `skills: []`）；`TemplateText()` 改成四段空数组的干净模板；`AppendCustomSupports()` 的 `Units` 由 0 改成 `Math.Max(1, def.copies)`（列表不再显示「项目 0」）；`WriteReport` 增加两行示范说明，并用第一条非自定义的原版 key 举例。
- `ArenaData.Custom.Save.cs`：`SaveCustomContent` 拆成 `SaveCustomContent`（写盘 + 回读）与 `SaveCustomContentRaw`（只写盘），避免清理示例时 `Save → Load → Save` 互递归；写盘后 `TouchStamp(path)`，自己写的不再触发一次热重载。
- `ArenaUI.Custom.cs`：保存成功后 `MarkDirty()`（列表缓存失效）；新增 `FirstOriginalKey(bool support)` / `DemoCarrier(bool support)`，`AddCustomBlank` 新建词条 / 助战时默认挂一条游戏自带 key 当示范；「借用的原版效果」改成「挂在人物旁边的原版词条 / 助战（名字与图标都来自游戏，战斗里真的会显示）」，并注明这一栏空着就看不到任何图标。
- `ArenaUI.cs`：删掉 4.29.22 的 `DrawCustomTags` / `DrawCustomTagColumn` 及调用点（人物头顶那排米色小标签）。
- `ArenaData.Custom.cs` 的 `LoadCustomContent()` 报数改用目录真实条数（`CustomSpecials.Count` 等），日志同步。

## 三、扫描到并修掉的其他隐患

- 保存后列表不刷新（编辑器 `SaveCustomContent` 只读回配置、没有让 UI 缓存失效）→ 已加 `MarkDirty()`。
- 报告 / 日志条数在清理示例后会偏大 → 改用目录真实条数。
- `SaveCustomContent` 与 `LoadCustomContent` 互递归风险 → 拆出 `SaveCustomContentRaw`。
- 自己写盘会触发一次多余热重载 → `TouchStamp(path)`。
- 示例 id 清理过宽（原本删所有 `sample_` 前缀）→ 只删模板那三条，玩家自己起的名不动。

## 四、测试与协议

- `tests/conditions/Program.cs` 增加「4.29.28：空模板」7 条断言（schema / specials / supports 空数组等）。
- `bash run_tests.sh`：engine 4/8/16 全 `failures=0`、conditions `ALL OK`、net `SESSION OK / ALL OK`。
- `dotnet build -c Release -t:Rebuild`：0 警告 0 错误。
- 协议仍 v2；回退目标仍 4.23.95（`rollback/CricketArena.dll` 1071104 字节 `55FB29A6…D02347E`）。
# v4.29.27 开发版（原版 530 条效果盘点 + 自制能力补齐：27 项数值 / 百分比 / 按属性折算 / 限时 / 新触发）

发布：2026-12-10（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.29.27.zip`（1119738 字节，SHA256 `452d38543ea3f8e041dcb50aa31bcd0739d4cff8bfe8dd0806c9d730fd02ac61`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1256960 字节，SHA256 `0ad150bcdc952fc7dc7a778042e21caae99c074afa44bd6fc9c37f9bc4f83d1d`）
- README.txt：252199 字节，SHA256 `d23139d06b0e8b7a4a526ad987c21cbe2dcb3d22e8deee6faa693283fbd58e52`
- 对照表：`EFFECT_COVERAGE.md`（原版机制 vs 自制能力）

来源：用户要求「检查原游戏各种武学、技能、助战、词条的效果，看看自制功能内能不能复刻，自制功能够不够完善；修复更新后可能出现的bug」。

## 一、盘点结论

- 530 个 key 里，机制分布：按百分比 236、按别的属性折算 133、异常状态 112、备揍 49、绝招 44、命中 35、连击 32、变为 / 替换 31、回避 21、嘴攻 18、爆击 13、抵挡致命 6、反击 / 反震 5、免疫 4、回合结束 3、击败 2、持续 N 回合 2。
- 结论口径：数值与触发时机这一层已经能复刻；备揍 / 回避 / 爆击 / 绝招 / 嘴攻 / 连击这类判定规则，以及异常状态叠层，仍然只能整条借原版词条（baseEffects）。
- 所以本版补的是「数值表达力」和「触发时机」，不是重写原版战斗规则。

## 二、补了什么

- `ArenaData.Compute.cs`：`ExtraStatKeys`（8 项）、`ExtraCount`、`ExtraIndex`、`StepIndex`（19+8=27）、`StepStatKey`、`StepStatName`、`ReadExtraStat`、`WriteExtraStat`（血毒 / 神经毒夹到 ≥0）。
- `ArenaRuntime.Custom.cs`：`DeltaCount = 27`、`_extraBaseL/R`、`CaptureExtraBase`、`CustomTimer` + `_customTimers`、`StepAmount`（from 折算 / pct / 固定值）、`ScheduleStatRevert`、`ScheduleEffectRemove`、`TickCustomTimers`；stat 分支改走 `StepIndex` 与 `AddCustomStatBonus`，heal / stamina / damage 支持上限百分比，effect 支持 duration。
- `ArenaRuntime.Live.cs`：`ApplyLiveOverrides` 19 项之后再写 8 项（`CustomStatBase + CustomStatBonus`）。
- `ArenaRuntime.cs`：`TickSpecialTriggers` 里加 end 触发（`_lastGameRound = gr` 之前）与 kill 触发（血量采样 rhp/lhp ≤ 0）。
- `ArenaData.Custom.cs`：`CustomStep` 新增 `pct` / `from` / `ratio` / `duration`，`ToSpecialDef` 解析。
- `ArenaData.Custom.Save.cs`：`WriteSpecial` 写出这四个字段。
- `ArenaUI.Custom.cs`：`CustomStatKeys` 扩到 27、`CustomWhenKeys` 加 kill / end、卡片高度 148→186、步进 156→194、第三排控件（按% / 按 X 折算 / 持续）、`StepText` 重写。

## 三、顺手扫出来的问题

- `StepAmount` 的 from 分支把控制器传给了布尔参数（`CustomStatTotal(IsLeftCtlFor(left), fi)`），改成 `CustomStatTotal(left, fi)` 并删掉多余的 `IsLeftCtlFor`。
- `CustomStatBonus(bool, string)` 由 `OverrideIndex` 改 `StepIndex`，扩展键在 `SetLiveOverride` 里也能认。
- 旧配置文件没有 pct / from / ratio / duration 也能读：缺省 0 / 空串 / 100。

## 四、测试与协议

- `tests/conditions/Program.cs` 新增「4.29.27：步骤的新字段」10 条断言（kill / end 触发、pct=20、from=hp、ratio=30、duration=3，缺省 duration=0）。
- `bash run_tests.sh`：engine 4 / 8 / 16 全 failures=0，conditions ALL OK，net SESSION OK / ALL OK。
- 构建 0 警告 0 错误；协议仍 v2；自制内容只在本机生效。
# v4.29.26 开发版（P5 自制技能：借原版技能当载体 + 修好自制窗口误触与自制武学数值不上面板）

发布：2026-12-10（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.29.26.zip`（1117006 字节，SHA256 `78001e3197acfee9e44283ea26ade0fbbe00f830791fbc15fc6c8995e507cb6c`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1252352 字节，SHA256 `7962ae98f55a8d22c68cf95784bdda89e75de0d72b695577c3a7a625aa774bdf`）
- README.txt：250663 字节 / 2163 行，SHA256 `0c31a7a9e6209592882cd7e679372c38fad227baa771b75f90c6a2d8668b6f65`
- 来源：用户 m10298「P5；调整打开自制窗口，会误触窗口背后的问题；修复自定义武学不会影响选人界面人物属性栏数值变化的问题；检查并修复更新后可能产生的bug」

## 一、P5 自制技能：借一条原版技能当载体

- 数据：主配置新增 `skills` 段，字段与 `books` 相同（`id` / `name` / `desc` / `type` / `maxLevel` / `perLevel` / `atMaxStats` / `atMaxSpecials`），再加一个 `borrow`（要借的原版技能 id）。
- `ArenaData.Custom.cs`：新增 `CustomSkillDef : CustomBookDef { string borrow; }`、`CustomSkillPrefix = "@skill:"`、`CustomSkills` / `CustomSkillByKey` / `CustomSkillCarrier`、`CustomSkillKey` / `IsCustomSkill` / `GetCustomSkill`、`CustomSkillMaxLevel`、`AddCustomSkillEffect`、`CustomContentDelta(build)`、`CustomSkillSummaryText`、`ToSkillDef` / `NormalizeSkill`。
- `AppendCustomSkills()`：把每条自制技能登记成一条 `TalentInfo`（`Data` 用载体的 `TalentData`、`Id = "@skill:" + id`、`MaxLevel` / `DisplayLevel` / `Priority` 都跟载体），载体找不到只 `LogWarning`，不登记。这样它出现在天赋/技能列表里，选人界面、存档、条件触发器全都不用改。
- 数值：`perLevel` 按当前等级累加、`atMaxStats` 只在练满时给，走 `CustomContentDelta` 由 MOD 自算，不进游戏管线，所以不与载体原本的效果重复计算。
- 满级送词条：`ArenaRuntime.Custom.cs` 的 `AddCustomBookSpecials` 扩展成「自制武学 + 自制技能」都扫，练满的 `atMaxSpecials` 逐条 `AddSpecial`。
- 编辑器：`ArenaUI.Custom.cs` 加第四颗页签「技能」（`_customTab == 3`），复用武学的编辑界面（`CustomSkillDef` 继承 `CustomBookDef`），顶部多一行「载体：…」按钮 → `_customPickMode = 5` 弹窗选原版技能。
- 内容包：`ArenaData.Custom.Pack.cs` 的 `CustomTotal` / `CustomSummaryText` / `CanonicalText`（新增 `K` 段）/ `BuildPackJson` / `ImportPackText`（上限 200 条）全部计入技能。

## 二、两处修复

### 1）打开自制窗口会误触背后的按钮

- 根因：`DrawCustomWindow` 只画了控件，没有画窗口底板，点窗口内部空白处等于点到背后的列表/按钮；`UiModalOpen` 也没把 `_customWindow` 算进去。
- 修法：`var win = UiTheme.Place(...)` 之后补 `GUI.Box(win, "", UiTheme.Window);`；`ArenaUI.cs` 的 `UiModalOpen` 末尾加 `|| _customWindow`。

### 2）勾了自制武学，选人界面属性栏数值不变

- 根因：自制武学在 `ArenaData.Books` 里登记的 `BookInfo.Book == null`，`ApplyBooks` 第一句就 `continue`，所以只走了战斗内那套自算（`AddCustomBookEffect`），选人界面的 `Compute` 完全不知道它。
- 修法：`ArenaData.Compute.cs` 在 `int[] withAll = ReadDeltaStats(result);` 之前叠一层 `ArenaData.CustomContentDelta(build)`（自制武学 + 自制技能），19 项增量用 `WriteDeltaStat(result, i, Mathf.Clamp(beforeCustom[i] + customContent[i], 0, 99999))` 写进面板数值。

## 三、4.29.18–4.29.25 代码扫描（发现并修）

- `IsCustomKey` 只判了首字符 `@`，所以 `@sup:` / `@book:` 会被当成「自制词条」去做 `AddCustomSpecial` —— 收紧为「首字符 `@` 且不是 `@sup:` / `@book:` / `@skill:`」。
- `MergeTalentItems` 里 `GetTalent(kv.Key)` 只判了 `info == null`，没判 `info.Data == null`（自制技能载体缺失时会出现），补 `if (info.Data == null) continue;`。

## 四、测试与协议

- `tests/conditions/Program.cs` 新增「4.29.26（P5）：自制技能（skills）」9 条断言（skills JSON 形状、`borrow`、`maxLevel`、`perLevel.str`、`atMaxStats.hp`、`atMaxSpecials`）；`run_tests.sh` 全绿（engine 4/8/16 `failures=0`、conditions `ALL OK`、net `SESSION OK / ALL OK`）。
- 构建 `dotnet build -c Release -t:Rebuild` 0 警告 0 错误。
- 协议仍 v2；自制内容只在本机生效（联机可用内容包 + 房主「发给对面」同步）。
# v4.29.25 开发版（P4 自制助战：能造原版没有的助战，写条件、借原版效果、进内容包）

发布：2026-12-10（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.29.25.zip`（1113726 字节，SHA256 `8a294fb27c2e58aaff8bbf004cca6fb87b21c30e94888c589e59e85b155b2903`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1244160 字节，SHA256 `4503934c1f75c9feb06dc605e7141533141c6ab9f31aa8ad77c114c201b048c2`）
- README.txt：249189 字节 / 2155 行，SHA256 `9dfc3e5ddcbf844504022d6d2d08650277c97f272f2df8e55682b6e8687d60ee`
- 来源：用户 m10120「P4 → P5」（m09023 第二条 P0–P5 分期里 P0–P3 已完成，本版做 P4 自制助战）

## 一、数据与解析

- `ArenaData.Custom.cs`：新增 `CustomSupportPrefix = "@sup:"`、`CustomSupports`（`List<CustomSpecialDef>`）、`CustomSupportByKey`、`CustomSupportKey` / `IsCustomSupport` / `GetCustomSupport`；主配置新增 `supports` 段，`ToSpecialDef` 与 `Normalize` 复用词条那一套（`Normalize` 加了 `into` / `indexMap` / `keyPrefix` / `kind` 四个可选参数），警告里写「助战第 N 条」。
- `AppendCustomSupports()`：先倒序删掉 `ArenaData.Supports` 里 `IsCustomSupport(Key)` 的旧条目，再追加 `new SupportInfo { Effect = null, Key = "@sup:"+id, Desc = name + "：" + desc, Group = "自制", Units = 0 }` 并写 `SupportByKey`；因为助战列表只用 `Desc / Key / Units`，`Effect = null` 不会空引用。
- `EnsureBooksSection` 升级成 `EnsureSections(path, text, warns)`：缺 `books` 或 `supports` 段就按需插入示例，备份统一叫 `.before_sections.bak`；`TemplateSupportsMember` 给了示例 `sample_guard`「铁壁（示例）」（copies 1、trigger 空、steps = add stat def +10 与 round every3 heal 20）。
- `WriteReport(warns, ok, okBooks = -1, okSupports = -1)` 多一行「可用助战：N 条」与写法提示；`LoadCustomContent()` 日志变成「[custom] 自定义词条 X 条、自制武学 Y 条、自制助战 Z 条（警告 …）」。
- `ArenaData.Custom.Save.cs`：新增 `NewCustomSupportId()`（`my_support_N`）；`SaveCustomContent` 在 books 之后写 `"supports": [`（复用 `WriteSpecial`），编辑器保存不会丢助战。

## 二、生效通道

- `ArenaRuntime.cs` 的 `AddSupport(controller, key)` 顶部加 `if (ArenaData.IsCustomSupport(key)) { yield return AddCustomSupport(controller, key); yield break; }` —— 原版助战的挂载路径不变，自制助战走 MOD 自算。
- `ArenaRuntime.Custom.cs` 新增 `AddCustomSupport(controller, key)`：写头顶标签（`CustomTagsR/L`）、逐条 `yield return AddSupport(controller, k.Trim())` 挂 `baseEffects`（原版效果真的会由游戏画出图标与判定）、最后 `_customAdded.Add("S" + side + "|" + key)` 后执行 `when == "add"` 的步骤。
- `RunCustomSide(ctl, build, when)` 现在同时看 `build.Specials` 与 `build.Supports`：助战按 `SupportTriggers` 取条件、`SupportFoe` 决定挂自己还是对面（`var owner = SupportFoe.Contains(key) ? (FoeOf(ctl) ?? ctl) : ctl`），再 `ApplyCustomSteps`。

## 三、界面

- `ArenaUI.Custom.cs`：`_customTab` 变成 0 词条 / 1 武学 / 2 助战三页，标题动态写「自制内容（词条 N、武学 M、助战 K）」；助战页原版效果小标题写「借用的原版助战（会真的挂上，图标由游戏自己画）」，按钮「＋ 选一条原版助战」把 `_customPickMode` 设成 4，选择器遍历 `ArenaData.Supports`（跳过自制条目）。
- 新建 / 删除都补了助战分支（新条目默认 `add stat def +10`，删除提示 `@sup:编号`）。
- `ArenaUI.cs`：助战页（Tab 3）搜索框按 `w - 270f` 收窄，右侧多一颗「自制…」→ `OpenCustomWindow(2)`。

## 四、内容包与联机

- `ArenaData.Custom.Pack.cs`：`CustomTotal()` 与 `CanonicalText()` 都算上助战，`BuildPackJson` 输出 `"supports": [`，`ImportPackText` 解析并合并（上限 200 条），报告里写「新增助战 N 条、覆盖 M 条」；协议仍是 v2，没有新增消息号。

## 五、测试与协议

- `tests/conditions/Program.cs` 新增「4.29.25」小节：supports 形 JSON 能解析、1 条定义、`trigger` 是空串、steps 一条且 `op=stat` / `key=def` / `value=10`、`baseEffects` 为空数组。
- `bash run_tests.sh` 全绿：engine 4/8/16 `failures=0`、conditions `ALL OK`、net `SESSION OK / ALL OK`；构建 0 警告 0 错误。
- 已知限制：测试工程不编译 `ArenaData.Custom.cs` / `ArenaRuntime.Custom.cs`（依赖 Unity 类型），助战的数值叠加、条件挂载、原版效果图标只能靠游戏内实跑。

# v4.29.24 开发版（P3 内容包：自制词条 / 武学导出成包分享 + 联机核对与同步）

发布：2026-12-10（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.29.24.zip`（1111173 字节，SHA256 `677acbc45cab07307a98cbbbd64f7337cb705667480e44de35cb76062115d925`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1238016 字节，SHA256 `f0863bbb7e5f18603c6998123e480a1669917742dbfe165247a7bf6e75de1b07`）
- README.txt：247867 字节，SHA256 `fb0cd1ee63afbe2ee09a516d3904be0df8b5b0fd2f16f9cace02704ef4619308`
- 来源：用户 m10308「P3 → P4 → P5」（m09023 第二条的 P0–P5 分期里，P0–P2 已完成，本版做 P3 内容包）

## 一、包格式与本地导入导出

- 新文件 `ArenaData.Custom.Pack.cs`（`public static partial class ArenaData`）：`PackKind = "lom-cricketarena-pack"`、`PackMaxChars = 24000`（联机单帧字符串上限 32767 字节，留余量）、`CustomTotal()`、`CustomFingerprint()`（FNV-1a 32）、`FingerprintHex`、`CustomSummaryText()`、`CanonicalText()`、`AppendDeltaKey`、`BuildPackJson(string)`、`ExportPack(path, out error)`、`ExportPackAuto(out path, out error)`（`pack_yyyyMMdd_HHmmss.json`）、`ListPacks()`、`ImportPackText(text, out report)`、`FindSpecial` / `FindBook`。
- 包 JSON = 主配置同形：`{"schema":1,"kind":"lom-cricketarena-pack","name":"…","version":"4.29.24","specials":[…],"books":[…]}`；因此整份 `lom.cricketarena_custom_content.json` 改名就能当包发给别人。
- 导入规则：`JsonLite` 解析 → `ToSpecialDef` / `ToBookDef`（与主配置同一套映射）→ 同 id 用包内定义覆盖、新 id 追加 → 上限词条 200 / 武学 100 → 覆盖 `CustomSpecials` / `CustomBooks` → `SaveCustomContent()` 写回（备份 `.before_edit.bak`）→ `LoadCustomContent()` 当场重读。
- 包目录：`CustomPackDir()` = 配置文件同级的 `packs/`（即 `BepInEx/config/packs/`）。

## 二、界面

- `ArenaUI.Custom.cs`（`using System.IO`）：「自制…」窗口第二排新增「导出包」（`ExportPackAuto`）与「导入包」（`_customPickMode = 3`）；`DrawCustomPicker` 增加 `pickPack` 分支，列出 `ArenaData.ListPacks()` 的文件名，点一条调 `ImportPackFile(path)`（`File.ReadAllText` → `ImportPackText` → 结果写进 `_customMsg`）。
- 房主在联机中（`NetSession.Live && NetSession.IsHost`）时第二排多一颗「发给对面」→ `NetSession.SendCustomPack()`，结果写进 `_customMsg`；标题栏与状态行宽度相应收窄（`win.width - 740f`），三颗按钮在 `xMax-206 / -306 / -406`，y = `win.y + 52`。
- `ImportPackFile` 就放在 `AddPickedKey` 之前；`_customPickMode` 注释更新为「0 关，1 选原版效果，2 选自制词条，3 选内容包」。

## 三、联机核对与同步

- `Net/NetProto.cs` 新增 `MsgCustomInfo = 22`（双向：自制内容条数 + 指纹）与 `MsgCustomPack = 23`（主机 → 客户端：整包 JSON 文本）；协议版本仍 `Version = 2`。
- `Net/NetSession.cs` 新增字段 `PeerCustomCount = -1` / `PeerCustomHash` / `CustomMatched`；新方法 `SendCustomInfo()`（`w.I32(CustomTotal())` + `w.I32((int)CustomFingerprint())`）与 `SendCustomPack()`（`BuildPackJson(MyName + " 的自制内容")`，超过 `PackMaxChars` 只提示「先在「自制…」里导出成包手动发」，否则 `w.Str(text)` 发出并写 `Status`）。
- 握手挂钩：房主 `MsgHello` 分支 `SendTeam(); SendRules(); SendCustomInfo();`；客端 `MsgHelloAck` 分支 `SendTeam(); SendCustomInfo();`。
- `MsgCustomInfo` 处理：读条数与指纹 → `CustomMatched = count == mine && hash == CustomFingerprint()` → 一致写「自制内容一致（N 条）」，不一致按房主 / 客端分别提示「我 N 条 / 对面 M 条」＋操作建议，并打 `[net] custom info peer=… mine=… match=…`。
- `MsgCustomPack` 处理：只在客端生效，空包与超过 `PackMaxChars` 的包直接拒绝，否则 `ImportPackText` 并回 `SendCustomInfo()` 作回执，让房主那边立刻看到「一致」。

## 四、测试与协议

- `tests/net/Stubs.cs` 的 `ArenaData` 桩补 `PackMaxChars` / `LastPackSent` / `LastImportedLength` / `CustomTotal` / `CustomFingerprint` / `CustomSummaryText` / `BuildPackJson` / `ImportPackText`。
- `tests/net/SessionTest.cs` 新增 9 条断言：房主报自制内容（条数 0 / 指纹 0）、互报一致、条数不同报不一致且提示带数字、房主发整包、对面收到整包且内容是打包好的 JSON、客端也报自制内容、客端收下房主的包（`LastImportedLength` 等于原文长度）。
- `bash run_tests.sh`：engine 4/8/16 `failures=0`、conditions `ALL OK`、net `SESSION OK / ALL OK`；构建 `-t:Rebuild` 0 警告 0 错误。
- 版本：`Plugin.cs:17` = `4.29.24`，`tests/net/Stubs.cs` 同步；协议仍 v2（新增消息号 22 / 23，只在 4.29.24 之间使用），联机两边都用 4.29.24。
- 限制：自测工程不编译 `ArenaData.Custom.Pack.cs`（依赖 Unity 类型的 `ArenaData` 主分部），包解析 / 合并 / 指纹只靠编译与游戏内实跑；界面导入导出没有文件对话框，包固定放 `BepInEx/config/packs/`。
# v4.29.23 开发版（选人界面直接改自制词条与武学 + 自制词条可挂原版效果）

发布：2026-12-10（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.29.23.zip`（1108704 字节，SHA256 `3ee424cfe2f80d82fd13af921272f3019c6cc860fbf9d1027c91b9d9d43c7f44`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1231360 字节，SHA256 `fe29a8a52465dd9c93b17f47342a9b794ce9a496f5af3cb50a9148a8f91f4460`）
- README.txt：246832 字节，SHA256 `9566072c4d0a826e814ad53923f4f70261464891880031e88188740d9d673498`
- 来源：用户 m09806 的两条要求（让自制词条也能用游戏原版的效果资产 / 在选人界面加「自制」入口）＋ 询问 P0–P5 进度

## 一、选人界面「自制」编辑器

- 词条页（Tab 5）右上「自制…」→ `OpenCustomWindow(0)`；武学页（Tab 1）右上同样一颗 → `OpenCustomWindow(1)`。
- 窗口 `"customedit"` 940×660：顶部 关闭 / 保存 / 删除这条 / 新建，页签 词条 / 武学；左列 260 宽为条目列表（`DrawCustomList`），右列为字段（`DrawCustomBody`）。
- 词条字段：名字 / id / 说明 / 可叠加份数 / 生效条件（`trigger`）/ 失效条件（`expire`）/ 借用的原版效果（`baseEffects`）/ 效果步骤（`steps`）。
- 一条步骤 = 时机（开战一次 `add` / 每 N 回合 `round` / 挨打时 `hurt` / 打中时 `hit`）× 对象（自己 `self` / 对面 `foe`）× 动作（加数值 `stat` / 回血 `heal` / 回气 `stamina` / 扣血 `damage` / 挂原版词条 `effect`）+ key + 数值；每步下面 `StepText` 用中文复述。
- 武学字段：名字 / id / 类型 / 满级等级 / 每级加什么（`perLevel`，19 项数值键 + 加减按钮）/ 练满再额外加什么（`atMaxStats`）/ 练满送哪条自制词条（`atMaxSpecials`，从自制词条里挑）。
- 保存走 `ArenaData.SaveCustomContent`（新文件 `ArenaData.Custom.Save.cs`）：先 `File.Copy(path, path + ".before_edit.bak", true)`，再用手拼的 JSON 写盘（`JsonWrite.Quote` 负责转义，新文件 `JsonWrite.cs`），最后 `LoadCustomContent()` 当场重读 → 列表与下一场战斗立刻用新值，不用重启。
- 新建 id 自动避重：`NewCustomSpecialId()` → `my_special_1…`，`NewCustomBookId()` → `my_book_N`。

## 二、自制词条接上原版效果资产

- 自制词条原先只有 MOD 自算的效果，游戏那边的 `CombatStateEffectUI` 看不到任何图标（用户 m09654 报的「血怒不挂在人物旁边」）。
- 现在 `baseEffects` 里的每个 key 走现成的 `AddSpecial(controller, key)` → `ResolveEffectKey` → `controller.AddStateEffect(key, 0)`，也就是**直接借原版 `CombatStateEffectScriptable`**：图标、提示、游戏自己的判定都会出现。
- 编辑器里「借用的原版效果」按钮打开挑选窗 `"custompick"`（560×520，带搜索框），列出 `ArenaData.Specials` 里所有原版词条 key，点一条就加进列表。
- 自算步骤仍然照跑（`ArenaRuntime.Custom.cs` 的 `ApplyCustomSteps`），两者可以同时挂在同一条自制词条上。

## 三、测试与协议

- `tests/conditions/ConditionsTest.csproj` 新编译 `JsonWrite.cs`；`Program.cs` 新增 5 条断言：含引号 / 反斜杠 / 换行 / 制表的字符串经 `JsonWrite.Quote` 后再由 `JsonLite` 读回与原值一致、`Quote("a\"b") == "a\\\"b"`、`Quote(null) == ""`、控制字符转成 `\\u0001`。
- `bash run_tests.sh`：engine 4/8/16 全 `failures=0`、conditions `ALL OK`、net `SESSION OK / ALL OK`。
- 构建：`dotnet build -c Release -t:Rebuild` 0 警告 0 错误。
- 协议仍是 v2，联机两边都用 4.29.23 即可；自制内容只在本机生效（联机同步仍是 P3）。
# v4.29.22 开发版（老配置自动补 `books` 段 + 自制词条贴人物头顶）

发布：2026-12-10（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.29.22.zip`（1102631 字节，SHA256 `97f85c3118d2ad1decb758a62e9a7633a51b2c75dd96d12289003eeb3eec4c2f`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1213440 字节，SHA256 `b34bfb0f045a9db98a19edca39cdddb9ac00cd273f732cb73d7c849470bfac4b`）
- README.txt：245713 字节，SHA256 `592feebd1c9e6391ded28f8dda12fcc7f511a94e4051f640e8628a0cb0e9149d`
- 来源：用户 m09654 的三条反馈（武学列表找不到血影心法 / 血怒不挂在人物旁边 / 何时能在选人界面自定义）

## 一、找不到示例武学：模板只写给「没有配置文件」的人

现场：用户的 `BepInEx/config/lom.cricketarena_custom_content.json` 只有 18 行（`schema` 1 + `sample_rage` + 两条 `steps`），**没有 `books` 段**；`custom_content_report.txt` 写「可用词条 1 条；可用武学 0 条」；`LogOutput.log` 第 25 行 `[custom] 自定义词条 1 条、自制武学 0 条（警告 0 条）`，没有任何异常。

原因：`ArenaData.Custom.cs` 的 `TemplateText()` 只在 `!File.Exists(path)` 时写出，4.29.21 新增的 books 段对已有配置的人不会补。

修法：新增 `private static readonly string[] TemplateBooksMember` 与 `private static string EnsureBooksSection(string path, string text, List<string> warns)`，`LoadCustomContent()` 读完文件先过一遍：没有 `"books"` 就在最后一个 `}` 前插入示例书（必要时补逗号），写盘前把原文备份成 `lom.cricketarena_custom_content.json.before_books.bak`，并在日志与报告里各写一句；补过一次之后再也不会动这个文件。`TemplateText()` 与补段共用同一份 books 段，避免两处写歪。

## 二、自制词条贴到人物头顶

自制词条没有游戏原版的效果资产（`CombatStateEffectScriptable`），游戏自己的 `CombatStateEffectUI` 画不出来，所以以前场上完全看不到。现在：

- `ArenaRuntime.Custom.cs` 记 `CustomTagsL` / `CustomTagsR`（`List<string>`），`AddCustomSpecial` 按 `SideOf(controller)` 记名字，`ResetCustomRuntime()` 清空。
- `ArenaUI.cs` 新增 `DrawCustomTags(float vw, float vh)` 与 `DrawCustomTagColumn(...)`，用 `Camera.main.WorldToScreenPoint(人物位置 + Vector3.up * 1.9f)` 定位，米色半透明小条 + `UiTheme.Small`，每边最多 6 条、超过 12 字截断，整段 try/catch，只显示不参与任何判定。
- 没勾选的自制词条不会出现在标签里。

## 三、测试与交付

- `bash run_tests.sh`：engine 4/8/16 `failures=0`、conditions `ALL OK`、net `SESSION OK / ALL OK`。
- 模板 JSON 单独用 JSON.parse 复核：`schema` 1、1 条词条、1 本书、`atMaxSpecials` = `@sample_rage`。
- 部署：DLL 三处同哈希、README.txt 四处同哈希、开发包 11 项（`CricketArena\CricketArena.dll` 1213440 / `CricketArena\README.txt` 245713 / `rollback\CricketArena.dll` 1071104 = 4.23.95 / 5 个脚本 / 3 个 bat）。
- 版本：`Plugin.cs:17` = `4.29.22`；协议仍 v2，两边都用 4.29.22。
# v4.29.21 开发版（自制武学第二期：`books` 造原版没有的武学 + 修好自制词条数值跨局叠加）

发布：2026-12-10（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.29.21.zip`（1101427 字节，SHA256 `b1d4e261331cafe06c80233c8a484cd6bb8b56314bce413d2916cf5f167b2d9a`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1211904 字节，SHA256 `bec0a4c8fc8fefc44106b14a3633ce90d437caec8db56ab140ba59855e08862c`）
- README.txt：244524 字节，SHA256 `c12f2fa8af455dff3cbcc1f3fd5e062caaf2de2d5006070b83254f8a6ecbfb93`
- 来源：`m09023` 第二条（自定义技能 / 武学 / 助战 / 词条）与 `m09487` 回传的运行日志；本版做 P2 第一期，并把日志里发现的数值叠加问题一起修掉

## 一、自制武学：JSON 形状

配置文件仍是 `BepInEx/config/lom.cricketarena_custom_content.json`，在原来的 `specials` 旁边多一个 `books`：

```json
"books": [
  {
    "id": "sample_book",
    "name": "血影心法（示例）",
    "desc": "自己造的内功：每级武力 +3、气力上限 +2，练满十级再给 50 点血与「血怒（示例）」。",
    "type": "自制",
    "maxLevel": 10,
    "perLevel": { "str": 3, "mp": 2 },
    "atMaxStats": { "hp": 50 },
    "atMaxSpecials": ["@sample_rage"]
  }
]
```

- `perLevel` 每升一级加一次（`str` 就是武力上限），`atMaxStats` 只在 `level >= maxLevel` 时加一次；键同「数值」页 19 项。
- `atMaxSpecials` 填满级送的词条：游戏原有 key（如 `C301`）或 `@自定义词条 id` 都行；写进 `DisabledSpecials` 的会被跳过。
- 解析走 `ArenaData.Custom.cs` 的 `ToBookDef` / `ToDeltaMap` / `NormalizeBook`：不认识数值键会写警告并忽略，没有任何效果的条目也会提醒一句。

## 二、为什么走「MOD 自算」而不是真的造 `Book` 资产

`custom_probe.txt` 的反射结果说明：`Mortal.Core.Book` 是 `ScriptableObject` 子类（有 public 无参构造），私有字段 `_martialLevelData` / `_relationStatConvert` 等可以用反射塞进去；但 `Book.Levels` 的元素 `MartialModifyStat` 需要真实的 `MartialStatReference` → `GameStat` / `PlayerTalentData` 资产引用，`ApplyBooks` 还会调 `Book.SetMartial()` 改游戏自己的题库状态。为了不污染存档与题库，本版只借界面列表这一层：

- `AppendCustomBooks()` 把 `@book:<id>` 塞进 `ArenaData.Books`（`Book = null`、`Levels = null`），列表、等级滑块、存档字段 `build.Books` 全部复用，`ApplyBooks` 见到 `Book == null` 直接跳过。
- `AddCustomBookEffect(build, bookEffect)` 在 `ArenaData.Compute.cs` 里量完武学增量后叠加，所以战力、派生数值、战斗里的「武学」那一份都和原版武学同口径。
- `AddCustomBookSpecials()` 在开战挂完 `build.Specials` 之后跑，满级词条走已有的 `AddSpecial`，自定义词条的 `@` 前缀照样生效。

## 三、修好自制词条数值跨局叠加

`m09487` 回传的 `diag_20261210_213313.txt` 里能看到：第一局 `[custom] sample_rage L str 90 -> 110`，第二局开战时已经是 110 再 `-> 130`。

- 根因：`ApplyCustomStep` 的 `op=stat` 调 `SetLiveOverride`，值写进 `build.Overrides`（会进存档人物方案）；下一局 `ApplyLiveOverrides` 用 `Overrides` 顶掉「自身底值」，加成被当成新底值继续叠。
- 现在加成记在 `ArenaRuntime.Custom.cs` 的 `_customStatL / _customStatR`（每侧 19 项）：`CustomStatBonus` 在 `ApplyLiveOverrides` 里作为额外一份加上去，`ResetCustomRuntime()` 每局清零；`SetLiveOverride` 也把这一份减掉，数值页手改仍按「最终值」语义。
- 上一版已经叠进 `Overrides` 的旧值不会自己消失：数值页点一下「取消覆盖」即可。

## 四、测试与协议

- `tests/conditions` 的「自定义内容 JSON 解析」一节追加了 `books` 断言：`perLevel` 是嵌套对象且 `str = 3` / `mp = 2`、`atMaxStats.hp = 50`、`atMaxSpecials` 读到 `@sample_rage`。
- `bash run_tests.sh`：engine 4/8/16 全 `failures=0`、conditions `ALL OK`、net `SESSION OK / ALL OK`。
- 自制武学的数值叠加本身没有单测（测试工程不编译 `ArenaData.Custom.cs` / `ArenaRuntime.Custom.cs`，它们依赖 Unity 类型），靠编译 + 游戏内实跑验证。
- 协议仍是 v2，联机两边都用 4.29.21；自制内容依旧只在本机生效，两边都要各自配一份。
# v4.29.20 开发版（修好「血怒（示例）」不出现：换成 MOD 自带的 JSON 解析器）

发布：2026-12-10（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.29.20.zip`（1097544 字节，SHA256 `0bf4f7d4ce856cb44b908849bb9c2761f88506b69b633967622216b1ed8c785b`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1203712 字节，SHA256 `74e6d1f374b724b3dbcecbd5f2dc1ee4bfdb656b483b6fc048c842d6f038e6bc`）
- README.txt：243135 字节，SHA256 `8c60ef1cf4a56ce4b7fc0b3589b4121a190395e530f119830380fb50468b5050`
- 回退目标：仍 4.23.95（`rollback/CricketArena.dll` 1071104 字节 `55fb29a6…d02347e`）

来源：用户 m09370（截图：词条页搜索「血怒」列表为空、顶部「词条 0 条」；同日还问自定义内容做到哪一步）。

## 一、根因：JsonUtility 静默读出 0 条

- 4.29.19 的加载链路是：File.ReadAllText → JsonUtility.FromJson 得到 CustomContentFile → Normalize 逐条校验 → AppendCustomSpecials。
- 现场证据：LogOutput.log 第 25 行只有「[custom] 自定义词条 0 条（警告 0 条）」，没有「JSON 解析失败」；custom_content_report.txt 写「可用词条：0 条；警告：0 条／没有警告」；配置文件本身 543 字节、18 行、无 BOM，内容就是模板（schema 1 + sample_rage + 两条 steps）。
- 既然没有异常、解析结果非 null、也没有任何警告，就只剩一种可能：JsonUtility 返回了一个 specials 为空数组的新对象 —— 它没报错，也没映射任何字段。
- 结论：不再依赖 UnityEngine.JsonUtility 读这份文件。

## 二、改法：新增 JsonLite.cs

- 新文件 D:/lomcricket/mod/CricketArena/JsonLite.cs（12167 字节，CRLF，纯 System，不 using UnityEngine）：递归下降解析器，对象 → Dictionary(string, object)，数组 → List(object)，字符串 → string，数字 → double，true/false → bool。
- 报错带位置：Fail() 输出「第 N 个字符附近：问题（这里读到前后 24 字）」，玩家手改漏个逗号能自己定位。
- 容错：对象 / 数组允许多余逗号；SkipWs 吃掉 BOM；Get() 先按原样找键、再忽略大小写找一次（Specials / ID 也读得到）；TextArray() 既收数组也收单个字符串。
- ArenaData.Custom.cs：LoadCustomContent() 里 JsonUtility.FromJson 换成 JsonLite.TryParse，新增 ToSpecialDef(object, int, List(string)) 手工映射 id / name / desc / copies / trigger / expire / baseEffects / steps（步骤含 when / every / op / target / key / value）。
- 报告多一行 _customInfo：「文件 N 字；读到 M 条定义」；specials 缺失时会警告「没有读到 specials 数组」。

## 三、测试与协议

- tests/conditions/ConditionsTest.csproj 增加 JsonLite.cs 的 Compile Include（Link=JsonLite.cs）；Program.cs 新增「== 自定义内容 JSON 解析（4.29.20）==」：模板 JSON 能解析、schema=1、读到 1 条定义、id / trigger / 两条 steps 的 every=2 与 value=15、多余逗号与大小写键、数字转文本、缺 } 与缺 ] 会报错且报错含「第 」、空文本会报错。
- bash run_tests.sh：engine 4/8/16 failures=0、conditions ALL OK（新增一节）、net SESSION OK / ALL OK。
- 构建：0 警告 0 错误。协议仍是 v2、消息号没动，联机两边都用 4.29.20。

# v4.29.19 开发版（修好自制词条：首次生成模板、改完 JSON 都当场生效 + 探针 v2）

发布：2026-12-10（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.29.19.zip`（1094049 字节，SHA256 `37b761e1ee5fe0023f5693c896ac691307730e3067f9b96525a70c18345a4752`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1198080 字节，SHA256 `fdd07499f53dd4c4eaee7c41f5f7bfca070d6738898d1201df053cb983f894ea`）
- README.txt：242344 字节，SHA256 `e3b4e3eb8acd8e3746caca2bfabc24d2106fdf12bfb9d5516504a237056834da`
- 回退目标：仍 4.23.95（`rollback/CricketArena.dll` 1071104 字节 `55fb29a6…d02347e`）

来源：用户 m09258「在词条列表找不到血怒；① 等探针日志回来做 P2 自制武学」—— 本条先修这个 bug，P2 自制武学等探针 v2 日志。

## 一、根因：模板写完就 return

- `ArenaData.Custom.cs` 的 `LoadCustomContent()` 在「文件不存在」分支里 `File.WriteAllText(path, TemplateText(), …)` 之后直接 `WriteReport(warns, 0); return;`，同一个游戏进程里刚写出的模板没有被解析。
- 现场证据：`BepInEx/LogOutput.log` 只有 `[custom] 已生成模板文件 …`，没有 `[custom] 自定义词条 N 条`；`custom_content_report.txt` 的读取时间与模板 mtime 同一秒；`lom.cricketarena_custom_content.json` 543 字节就是模板原文。加载器本身没坏（重启一次就会正常），缺的是「建完模板立刻生效」。
- 修复：删掉模板分支的 `WriteReport(warns, 0); return;`，日志改成「首次生成的模板当场读入，不用重启游戏」，随后照常 `File.ReadAllText(path)` 解析。

## 二、热重载：改完 JSON 不用重启

- 新增 `private static DateTime _customStamp`、`private static float _customNextCheck`、`public static int CustomVersion { get; private set; }`、`TouchStamp(path)`（解析前记下 mtime）、`public static bool ReloadIfChanged()`（`Time.realtimeSinceStartup` 节流 1 秒，mtime 变了就 `LoadCustomContent()` 并返回 true）。
- 接入点：`ArenaUI.DrawSpecialList` 开头 `if (ArenaData.ReloadIfChanged()) MarkDirty();`（`MarkDirty()` 里 `_uiVersion++` 让 `ListCached` 失效）；`ArenaRuntime.ChangeBuild()` 开头 `ArenaData.ReloadIfChanged();`。
- `AppendCustomSpecials()` 开头倒序遍历 `Specials`，删掉所有 `IsCustomKey(Key)` 的旧条目再追加当前 `CustomSpecials` —— 热重载不会重复，删掉 / 改名的词条也不会残留。

## 三、探针 v2（为 P2 自制武学补齐数据）

- `ArenaProbe.cs` 追加 dump：`Mortal.Core.Book`、`MartialLevelData`（`Book.LevelData` 元素）、`MartialModifyStat`、`MartialStatReference`（`MartialModifyStat` 的 `_stat` 字段类型）、`Mortal.Core.ItemData`（`Book` 基类）、`BookLevelStatConvertData`、`Mortal.Core.GameStat`；另加 `DumpEnum` 打印 `MartialType` / `MartialFactionType` / `GameStat.StatType` 的成员与数值。
- 新增 `ModifyStat()` / `StatRef()` / `BookLevelData()` / `ConvertData()` / `FieldType(Type, string)`：`FieldType` 遇到数组或单参数泛型自动剥一层，所以 `_martialLevelData`（`MartialLevelData[]`）直接拿到元素类型；`DumpEnum` 对非枚举打印「(不是枚举：…)」不再崩。
- 4.29.18 探针结论仍然有效：`Book` / `MartialModifyStat` 都有公开无参构造器，`MartialLevelupStat` 类型不存在（每级一条就是 `MartialModifyStat`）。

## 四、测试与协议

- `bash run_tests.sh`：engine 4/8/16 全 `failures=0`、conditions `ALL OK`、net `SESSION OK` / `ALL OK`。
- 修复本身没有单测（`JsonUtility` 与 `File.GetLastWriteTimeUtc` 脱离不了 Unity / 游戏环境），靠编译 + 游戏内实跑；已现场验证路径：首次启动写模板 → 同一进程读入 → 词条列表出现 `@sample_rage`。
- 协议未改，仍 v2、消息号不变；联机两边都用 4.29.19 即可，自制内容仍只在本机生效。
# v4.29.18 开发版（自制词条第一期：JSON 造原版没有的词条 + 武学数据探针）

发布：2026-12-10（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.29.18.zip`（1092384 字节，SHA256 `70cbe82dd9d989ee1a357fc23540eeebcf51d8c3ab695c71f7e33f2c75e1e35e`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1195520 字节，SHA256 `2e5c8d6f440ca89e216dd23b5c4506dae1dc4f0ae210c9e6364f04cea98751d0`）
- README.txt：241141 字节，SHA256 `b777a17e1114da4d4aa9b781a1276a41027a06fc762d827df482976e8185b82b`
- 回退目标：仍 4.23.95（`rollback/CricketArena.dll` 1071104 字节 `55fb29a6…d02347e`）

来源：用户 m09023 第二条 —— 「思考怎么样可以让玩家在本MOD内自定义自己的技能、武学、助战、词条，这里的自定义是指创造原游戏内不存在的技能、武学、助战、词条，例如我自定义一部武学，，我可以设置它升到满级可以让人物获得、减少什么属性等」；用户 m09102 答复「② 先做 P0+P1」。完整方案（数据格式 / 编辑器 / 联机三路 / 分期 P0–P5）见 `CUSTOM_CONTENT.md`。

## 一、文件与数据格式

- 位置 `BepInEx/config/lom.cricketarena_custom_content.json`（`Plugin.CustomContentPath`），`schema: 1`，顶层 `specials[]`。首次启动若文件不存在就写一份模板出去（`ArenaData.TemplateText()`），模板里的 `sample_rage` 演示了「血量低于五成时力量 +20」+「每两回合回 15 点气」两个步骤。
- `CustomSpecialDef { id, name, desc, copies, trigger, expire, baseEffects[], steps[] }`：`baseEffects` 直接复用原版状态效果 key（`AddStateEffect`），`trigger` / `expire` 复用现有条件语法（`hp<50`、`foehp<30`、`once+`、`every3+`、`while+`）。
- `CustomStep { when, every, op, target, key, value }`：`when` = `add` / `round` / `hurt` / `hit`；`op` = `stat` / `heal` / `stamina` / `damage` / `effect`；`target` = `self` / `foe`。

## 二、生效通道（为什么不碰原版数据）

- `@id` 词条通过 `ArenaData.AppendCustomSpecials()` 追加到 `ArenaData.Specials` 尾部，条目形状与游戏里扫出来的条目完全一样（`Key` / `Name` / `Desc` / `Repeatable`），所以词条列表、勾选、存档、条件触发器、体检全部零改动。
- `ArenaRuntime.AddSpecial()` 顶部判定 `ArenaData.IsCustomKey(key)` → `yield return AddCustomSpecial(controller, key)` 后 `yield break`，不再走 `ResolveEffectKey` / `AddStateEffect`，因此没有「unknown effect key」的路。
- `op == stat` 走 `SetLiveOverride(side, ovKey, cur + value)`：先减掉武学 / 装备 / 天赋三份再写覆盖值，所以不会把角色算好的数值冲掉；这一步也是战斗中改数值页用的同一条通道。
- `op == heal / stamina / damage` 没有游戏 API 可用（全仓 grep `RecoverHealth` / `.Heal(` 无命中），只能改 `CombatStat.Data.CurrentHealth / CurrentStamina` 再 `ctl.SetStat(d)`；`damage` 会让血量保底 1，避免自己把自己弄成 0 血卡结算。
- 触发时机：`add` 每场一次（`_customAdded` 记 `L|@id` / `R|@id`）；`round` 在 `EvaluateSafeConditions` 之后与 `WrapStartRound` 的 `EvaluateRoundConditions` 之后各跑一次，要求 `_arenaRounds % max(1, every) == 0`；`hurt` / `hit` 在受击采样后按 `lhurt` / `rhurt` 分别派发（两边的 if 必须各判一次，否则一次挨打会两边都跑）。

## 三、校验与报告

- `Normalize()` 逐条清洗：id 去掉非法字符、重名加后缀、`when` / `op` / `target` 不认识就退回默认并记一条警告、`every` 至少 1、`copies` 至少 1。
- 每次开打把结果写进 `BepInEx/plugins/CricketArena/custom_content_report.txt`（`ArenaData.WriteReport`）：成功几条、每条的问题在哪。玩家改坏 JSON 不用翻 `LogOutput.log` 猜。

## 四、P0 探针（为自制武学铺路）

- `ArenaProbe.Run()` 在 `Plugin.Awake` 里 `ArenaRuntime.Init()` 之后调用，只读反射：`Book` 类型与所在程序集、`Book.LevelData` 元素类型、`MartialModifyStat` / `MartialLevelupStat` / `GameStat` 的构造器（含非 public）、字段（含 private）、属性、方法，再扫所有程序集找名字含 `MartialModify` / `MartialLevelup` 的类型。
- 输出 `BepInEx/plugins/CricketArena/custom_probe.txt`，**不做任何写值**，所以不会污染存档。这一份日志决定了 P2「凭空造一部武学」走 `Book` + `MartialModifyStat` 直接构造，还是只能走 MOD 自算通道。

## 五、测试、限制与协议

- `tests/conditions/Stubs.cs` 的 `ArenaRuntime` 桩补 `public static void ResetCustomRuntime() { }`（`ArenaRuntime.Specials.cs` 被测试工程直接编译，桩缺这个符号会 CS0103）。
- `bash run_tests.sh`：engine 4/8/16 全 `failures=0`、conditions `ALL OK`、net `SESSION OK` / `ALL OK`。
- 限制：自制词条没有单测（测试工程不编 `ArenaData.Custom.cs` / `ArenaRuntime.Custom.cs`，`JsonUtility` 脱离不了 Unity），靠编译 + 游戏内实跑；`effect` 只认游戏已有 key，想造全新状态效果要等 P5；游戏内编辑器还没做，本期只能手改 JSON。
- 协议未改，仍 v2、消息号不变；自制内容只在本机生效，对面没装同样配置也能正常开打。

# v4.29.17 开发版（词条 / 助战条件可以判对手的血与气）

发布：2026-12-10（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.29.17.zip`（1083529 字节，SHA256 `96994fd922b6193f7ffef462eb94905c325ecf3c9e258f358b2f642ca5972dcd`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1179648 字节，SHA256 `1691d0730a14dac1cb71a9e94324c44a2f936dca6944ce8033c542b157659c00`）
- README.txt：239472 字节，SHA256 `f4bddc296dbda39f1bbcb9f88a6e5766a1222ee367fb907df8c2af4023a38e67`
- 回退目标：仍 4.23.95（`rollback/CricketArena.dll` 1071104 字节 `55fb29a6…d02347e`）

来源：用户 m09023 第一条需求 —— 「在词条、助战的条件设置窗口增加根据对方的血量、气生效失效的条件，例如当我方气大于对方时生效、当对方血量低于30%时生效等，保证不会破坏原来的按钮与文字排版」。

## 一、条件引擎：新增「对面血量 / 气力」指标

- 原来条件里只有 `hp`（自己血量百分比）、`mp`（自己气力百分比）、`round`、`hurt`。现在多两个：`foehp` / `foemp` = 判定对象对面那一边的血量 / 气力百分比。
- 比较号右边也不再只能是数字：`TryCondValue` 先试数字，不行就按「指标 ± 偏移」解析，于是 `mp>foemp`（我的气比对面多）、`hp>foehp+10`（我的血比对面多一成以上）、`mp>foemp-20`（我的气比对面少两成以内）都成立。
- `foehp` / `foemp` 走 `FoeOf(owner)`：默认（生效对象=自己）就是敌人；勾了「生效对象：对方」时，条件本来就判对面，这时 `foehp` 反而指自己 —— 窗口帮助里已写明「那种情况直接写 `hp<30`」。

## 二、条件窗口：一排「对手条件」按钮

- 生效条件下方新增一排：`我方气>对面`、`我方血>对面`、`对面血<50%`、`对面血<30%`、`对面气<30%`。点一下接到当前条件后面：已经有条件用 `&` 连；如果当前值是 `once` / `each` / `持续` / `every3` 这类纯触发词，就用 `+` 接（`once+foehp<30`）。重复点同一颗不会追加两遍。
- 失效条件那排也补了 `对面血<30%` / `对面气<30%`。

## 三、排版与文案

- 窗口高度 700 → 760，`condK = Mathf.Clamp(h / 760f, 0.7f, 1f)`；新加的一排只占 1 行，下面所有控件按 `r1` / `rF` 顺延，帮助框在最挤的情况下仍有约 92px，底部按钮不动。
- `PreviewCondition` / `TryEvalExpr` / `AuditCondSide` 三处提示同步补 `foehp / foemp`，`UnknownClauses` 不会再把这些写法判成「看不懂」。

## 四、测试与协议

- `tests/conditions/Program.cs` 新增「对手条件」一节 9 条断言；`bash run_tests.sh` 三套（engine 4/8/16、conditions、net）全绿。
- 协议未改动：`NetProto.Version` 仍 2、消息号没增删，本轮纯单机条件判定 + 界面。


# v4.29.16 开发版（联机收尾：聊天输入法、面板提示、延迟与投票兜底）

发布：2026-12-09（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.29.16.zip`（1081674 字节，SHA256 `0d75c24408a99441454e30343084f79a2597fd02b6d4f1ed14e5c14e5c54b354`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1177088 字节，SHA256 `e9270f407d3aac71c2b20e9c7e7211f7d759bfeb2e0414656f8385c058998822`）
- README.txt：237904 字节，SHA256 `fdb19854661fbb0882cf5b95cfb0d18d5f8584e5422698cb698729a3551ac40d`
- 回退目标：仍 4.23.95（`rollback/CricketArena.dll` 1071104 字节 `55fb29a6…d02347e`）

来源：用户 m08641「将剩下发现的问题都修复掉」—— 就是 4.29.15 答复末尾我列出的「还没动」清单：聊天输入法与键盘重挂、面板按钮提示看不见、延迟乱跳、投票发不出去、关闭连接不收尾、死消息号。本轮全部改完；只有两处按原样保留（占号的死消息号、被 csproj 排除的老联机界面代码），理由见第七节。

## 一、聊天按回车会发出半截拼音

**现象**：用中文输入法打字，拼音还没上屏就按回车，聊天框把字母当正文发出去，对面收到一串 `nihao`。

**根因**：`NetChat.TickTyping()` 看到回车键就直接 `Send`，从不看输入法状态。同一个工程里选人界面的搜索框早就判断过组合串（`ArenaUI.cs:190` 用 `UnityEngine.Input.compositionString`），聊天框漏了这一步。

**改法**：新增 `private static bool ImeComposing()` —— `Input.imeCompositionMode != IMECompositionMode.Off && !string.IsNullOrEmpty(Input.compositionString)` 就返回真（整段 try/catch 包住，拿不到就当「没在组字」）；回车分支第一步就是 `if (ImeComposing()) return;`，上屏那一下的回车才发消息。

## 二、键盘换了以后聊天打不进字

**现象**：无线键盘掉线重连、或者游戏里重新枚举了一次输入设备之后，聊天框点进去打什么字都没反应，得重启游戏。

**根因**：`HookKeys()` 只挂一次 —— `if (_keysHooked) return;`，`onTextInput` 挂到当时的 `Keyboard.current` 上。设备被换掉以后 `Keyboard.current` 已经指向新对象，而输入事件还在往旧对象的订阅送。

**改法**：`HookKeys()` 每次都取一次 `Keyboard.current`，只在「已经挂在同一个键盘对象上」时才 early-return；否则先 `UnhookKeys()` 再往新对象挂。新增 `UnhookKeys()`（`-=`、清 `_kb`、`_keysHooked = false`），`Reset()` 里也调一次，退出房间不留订阅。

## 三、面板里的按钮提示一条都看不见

**现象**：联机面板里点「换房间码」「镜像对面」「清空战绩」这类按钮，说明文案一条都不出现，只有默认那句状态。

**根因**：面板里 20 多处提示写的是 `ArenaRuntime.ConfigStatus`，而 `ArenaUI.DrawConfig` 在联机面板打开时就提前 `return` 了 —— 那行字根本没画；面板自己的底部状态行只读 `NetSession.LastError / Status`。

**改法**：`NetUI.DrawNetPanel` 取到 `footStatus` 之后合并一次 —— `ConfigStatus` 非空且跟当前状态行不一样，就换行接在后面。这样按钮提示立刻在面板底部可见，也不用去改 20 多个调用点。

## 四、延迟显示乱跳

**现象**：面板右上角的「延迟 180ms」一跳就变 400、再跳 90，看不出网络到底稳不稳。

**根因**：只显示 `NetSession.Rtt`，那是单次 Ping/Pong 往返，一次卡顿就全跳。

**改法**：新增 `NetSession.RttAvg`，每次收到 Pong 平滑一次：`RttAvg = RttAvg < 0 ? Rtt : (RttAvg * 3 + Rtt) / 4`（四拍指数平滑）；面板显示平滑值，`ResetLink()` 一并清成 -1。

## 五、投票发不出去还照样记成「已选择」

**现象**：结算窗里点「再战」，本机显示已选中，可对面始终没反应，最后只能干等 60 秒兜底回选人界面。

**根因**：`SendNextWant()` 不看 `Link.Send()` 的返回值 —— 链路已经断了或者发送队列爆了，它照样把 `WantNext` 记下并显示已选。

**改法**：改成先发后记：`sent = Link.Send(...)`，发不出去就把 `WantNext` 撤回成 -1，并在状态里写明「这一手没发出去：<原因>；点「不等了」回选人界面」。面板和结算窗都看得到。

## 六、关闭连接没收尾（读线程不 Join）

**根因**：`NetLink.Close()` 关了 socket 就把引用置空，后台读线程只等它自己退出。反复掉线重连会一点一点积线程，旧连接的读线程还可能醒过来往 `_inbox` 塞最后一包。

**改法**：`Close()` 关完 socket 后 `_reader.Join(200)`（不等自己），再把 `_reader = null`。重连不再积线程，旧连接也不会污染新会话的收件箱。

## 七、按原样保留的两处

- `NetProto.MsgRoundAck = 9`：全仓无人收发（4.23.x 老协议的回执）。**保留声明**并注明「占号别复用」—— 老客户端可能还在发这个号，删了常量反而容易被人拿去当新消息号。
- `CricketArena.csproj:50` 排除的 `ArenaNet.cs / ArenaNet.Relay.cs / ArenaRuntime.Net.cs / ArenaUI.Net.cs`：4.23.85 把旧联机界面从菜单上摘掉，代码和 `tests/net` 都留着，csproj 里已写明「恢复时去掉下面这行即可」。`D:\lomcricket` 下没有 git，删掉不可回滚，所以不动。

## 八、验证

- 插件：`dotnet build -c Release -t:Rebuild` → 0 警告 0 错误（顺带确认 `UnityEngine.Input.compositionString` 在 net472 下可用）。
- 四套测试全绿：engine 4/8/16（`failures=0`）、conditions（`ALL OK`）、net（`SESSION OK`）。
- net 新增三条：`结果窗：发不出去就不算选过`、`结果窗：发不出去要说清楚`、`延迟：断开后平滑值清空`。
- 教程文案同步：「一局打完会退回大厅」改成现在的「两边都点「再战」直接再来一局，都点「调整」回选人界面，一边点没反应」。
- 协议仍是 v2、消息号没变；两边都要 4.29.16，版本不一致时握手会提示且房间不毁。
# v4.29.15 开发版（联机修 bug：重连时好时坏、房间列表卡住、结果窗关不掉、聊天抢键盘）

发布：2026-12-09（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.29.15.zip`（1080662 字节，SHA256 `c064fae6c63406b94c0c28946544bf244fc5fd94195ad8578a8839df725b135f`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1176576 字节，SHA256 `39a797ed94419f3c9607e2b2b876d069344d7128c4884a687ce2aa8b3cb2386e`）
- README.txt：235928 字节，SHA256 `7f18523835c6683ff83b502e7a03275536e0e3f892aa2e979f7b77296483401b`
- 回退目标：仍 4.23.95（`rollback/CricketArena.dll` 1071104 字节 `55fb29a6…d02347e`）

来源：用户 m08486「检查并修复更新后可能出现的bug」—— 复查 4.29.11 ~ 4.29.14 改过的联机代码，找出并修掉 6 个真问题（都是这几版新引入或新暴露的）。

## 一、重连时好时坏

**现象**：掉线后自动重连，偶尔刚连上就又被自己关掉，时好时坏、极难复现。

**根因**：4.29.12 把连接搬到后台线程时，连接结果记在两个全局静态量 `_connDone` / `_connOk` 上。上一次的连接线程如果晚一拍收尾，会把刚发起的这条新连接直接标成「已完成且失败」，`TickConnecting` 于是把新链路当超时 `Dispose` 掉。

**改法**：把结果记到每条 `NetLink` 自己身上 —— `Net/NetLink.cs` 新增 `public volatile bool ConnectDone;` 与 `public volatile bool ConnectOk;`；`NetSession.BeginJoin` 的后台线程改成 `link.ConnectOk = ok; link.ConnectDone = true;`；`TickConnecting` 改成读 `link.ConnectDone` / `link.ConnectOk`，并删掉两个全局字段。

## 二、进房失败以后房间列表不再刷新

**现象**：点「加入」连一个不存在的房间之后，联机面板右边的房间列表就再也不更新了（重开面板也一样）。

**根因**：连接失败把 `State` 停在 `NetState.Closed`，而 `Net/NetGlue.cs` 的房间浏览只在 `State == NetState.Off` 时才会建。4.29.14 只修了「开房失败」这一条路径，进房这条没修。

**改法**：`TickConnecting` 失败尾部改成 `State = NetState.Off;`；另外 `Net/NetUI.cs` 的 `DrawNetPanel` 在 `NetRecord.EnsureLoaded();` 之后每帧补调一次 `NetGlue.OnPanelOpened()`（幂等：`State != Off` 或 `Browser != null` 时直接返回），这样任何路径丢掉房间浏览都能自愈。

## 三、结果窗永久关不掉

**现象**：结算窗还开着的时候对面掉线、又重连回来，两边就一起停在一句「马上回到选人界面」上 —— 没有按钮，也不会超时，谁也回不到选人界面。

**根因**：掉线时 `ResetLink()` 清掉了 `InResult`，重连握手成功后状态回到 `Lobby`（`NetSession.Live` 为真）。`ArenaUI.DrawNetResult` 的投票分支要求 `inResult`（已清）、超时兜底 `TickResultTimeout()` 也只在 `InResult` 时跑，于是只剩那句静态文案。

**改法**：`Net/NetSession.cs` 新增 `private static void CloseStaleResultWindow()`（若 `ArenaRuntime.NetResult` 为真，清 `InResult/WantNext/PeerWantNext/_resultDeadline` 后调 `ArenaRuntime.NetAfterResult(false)` 关窗），并在 host `MsgHello` 成功与 client `MsgHelloAck` 成功两处（`State = NetState.Lobby;` 之后）调用；`ArenaUI.DrawNetResult` 三个分支补齐 —— 投票分支改 `if (inResult && NetSession.Live)`；断线分支的按钮改走 `NetSession.LeaveResult(...)`；最后再加一个兜底 `else`（200x44「回到选人界面」按钮 + 提示「这一局已经结算完：点上面回选人界面」），连战仍单独一支显示「连战进行中：马上换人接着打…」。

## 四、房主变成「谁也连不进来的死房间」

**根因**：`NetSession.EndBattleToLobby()` 只挡了 `Role == None / Off / Closed`，链路已经断了但 `State` 还是 `Listening` 时会照样把状态改成 `Lobby` —— 而这个状态没有任何代码去 `accept` 新连接。

**改法**：在 `State = NetState.Lobby;` 之前加 `if (Link == null || !Link.Alive) { Plugin.Log.LogInfo("[net] back to lobby skipped, link gone role=" + Role); return; }`，链路没了就留在 `Listening` 等对方重连。

## 五、聊天抢键盘 / 贴底太强势

- **抢键盘**：`Net/NetChat.cs` 原来是 `if (win.Contains(ev.mousePosition)) _typing = fieldRect.Contains(ev.mousePosition);` —— 点完输入框再去点技能或底栏按钮，`_typing` 还是真，按键继续被聊天吃掉，回车会把半截话发出去。改成 `_typing = win.Contains(ev.mousePosition) && fieldRect.Contains(ev.mousePosition);`。
- **贴底**：4.29.14 的 `Add()` 末尾无条件 `_stick = true;`，对面来一句话就把正在翻旧记录的人拽回最新。现在删掉那行，只有 `Send()` 里自己发出去的话才 `_stick = true;`。

## 六、验证

- 插件：`dotnet build -c Release -t:Rebuild` → 0 警告 0 错误。
- `bash run_tests.sh`：engine 4/8/16 全 `failures=0`、conditions 九组 `ALL OK`、net `SESSION OK`。
- 新增断言（`tests/net/SessionTest.cs`）：连一个没人听的端口 → 状态回到 `Off` 且留下原因 → 此时 `EndBattleToLobby()` 不会假装进房 → 重新开房仍 `Listening`、还没客人时 `EndBattleToLobby()` 不跳 `Lobby`；结果窗开着时重发 `MsgHello`（模拟重连握手）→ `ArenaRuntime.AfterResultCalls` 自增、`NetResult` 清零、状态仍在 `Lobby`。
# v4.29.14 开发版（联机打磨：聊天记录能滚、对手比分查得到、开房失败不再卡死房间列表）

发布：2026-12-09（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.29.14.zip`（1079808 字节，SHA256 `815832adf7df63dce4f57e9c5f678c2e29d8eb271a51e2b2a7ceab62668b52bb`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1175552 字节，SHA256 `807a1ed5dc5f7f6cc3d958e89813c108bdc9fcd0275e81efab89d15c90858458`）
- README.txt：233723 字节，SHA256 `6f0527027cd9d3b5a68027b95fc45beadb43f687aaccdaaef4e11db3635a2854`
- 回退目标：仍 4.23.95（`rollback/CricketArena.dll` 1071104 字节 `55fb29a6…d02347e`）

来源：用户 m08340「继续按顺序完善远程联机」—— 按 m07841 体检报告的第三组「打磨」顺序收尾（P0 四条与战斗一致性五条已在 4.29.12 完成）。

## 一、聊天记录真的能滚了

**现象**：聊天框右边有滚动条，但拖不动；别人前面说的话一旦超过一屏就永远看不回来。

**根因**：`Net/NetChat.cs` 的 `DrawChat` 只把最后 `ShowLines`（5）条排进 `GUI.BeginScrollView`，内容高度也按 5 行算（`show * 19f + 2f`）—— 滚动范围恒等于可视高度，滚动条自然没得拖；`Add()` 里那句 `_scroll.y = 99999f` 也就等于无效。

**改法**：

- 内容高度按整份记录算：`float contentH = _log.Count * 19f + 2f;`，`UI 循环`改成 `for (int i = 0; i < _log.Count; i++)`，一屏 7 行（`ShowLines = 5` → `7`），窗口高 252 → 290。
- 新增 `private static bool _stick = true;`：有新话就贴到底（`Add()` 末尾 `_stick = true;`），你往上翻时自动松开，翻回最底又跟上。

## 二、同一个对手的历史比分查得到

**现象**：结算窗那行「对 XX 几胜几负」对某些对手一直是空的。

**根因**：`Net/NetRecord.cs` 的 `Record` 把对手名截到 16 字再存进 `_vs`，而 `VsSummary` 拿完整 `PeerName` 去查 —— 名字超过 16 字（或带制表符 / 等号）就永远查不到。

**改法**：新增 `private static string PeerKey(string peerName)`（把 `\t` 与 `=` 换成空格、`Trim()`、超 16 字截断再 `Trim()`），`Record` 与 `VsSummary` 共用；`Record` 里空名字兜底为「对面」。

## 三、开房失败后房间列表还能刷新

**现象**：端口被占用导致开房失败一次，之后联机面板的房间列表就再也不刷新。

**根因**：`NetSession.StartHost` 失败分支把 `State` 停在 `NetState.Closed`，而 `Net/NetGlue.cs` 的房间浏览只在 `State == Off` 时才会建 —— 一旦进 `Closed` 就再也不刷新。

**改法**：失败分支改成 `State = NetState.Off;`，房间码与监听依旧释放。

## 四、清空战绩会连文件一起清

`NetRecord.Clear()` 以前只清内存，重启游戏又读回来；现在末尾 `Save();` 一份空文件。

## 五、其它加固与顺手修的

- `AskStart()` 检查 `Link.Send` 的返回值：发不出去直接提示「开战请求没发出去：…」并 `return false`，不再把按钮切成「取消开战请求」让人以为已经请求成功。
- `case NetProto.MsgStartOk` 增加 `if (State != NetState.Lobby) { ... break; }` 守卫：迟到或重复的同意包不会把已经开打的局再 `HostBegin()` 一次。
- `Handle` 加 `default` 分支记日志（`[net] unknown msg N ignored`），以后协议又加新消息时能立刻看出来。
- 房主接受新连接前，若上一条 `Link` 还挂着，先 `Close()` 再换新的，避免两条连接抢同一份状态。

## 六、验证

- 插件 Release `-t:Rebuild`：0 警告 0 错误。
- `bash run_tests.sh`：engine 4/8/16 全 `failures=0`、conditions `ALL OK`、net `SESSION OK`。
- 新增断言：端口被占用时开房失败 / 失败后回到 `Off` / 腾出端口还能再开 / 重开后仍在 `Listening`；长名字（18 字）对手的比分查得到、只算一场、存的时候截到 16 字。
- 联机协议仍是 v2，消息号没变；两边都要 4.29.14，否则握手时提示版本不一致（房间不毁、换好再连）。

# v4.29.13 开发版（联机窗口排版：「请求开战」的说明挪到按钮下面、空房间提示重新折行）

发布：2026-12-09（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.29.13.zip`（1078995 字节，SHA256 `7423f4d82b3b76f1f2c267b18cc9f43369fc5a3a1e6943889f1236c5a0b4637d`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1175040 字节，SHA256 `6737999bb5839acdaab8dbdceb6cbc50028f7c5e30955eecec949be4237239ca`）
- README.txt：231963 字节，SHA256 `478ccf747b90189266ab688ef1e1574f55d771246820f39c855f2c15fc0e77c0`
- 回退目标：仍 4.23.95（`rollback/CricketArena.dll` 1071104 字节 `55fb29a6…d02347e`）

来源：用户 m08168–m08170 的两张截图 —— 「如图所示，将联机窗口这句话放在请求开战按钮的下方；如第2张图所示，调整这句话的排版，使其更加协调；继续下一步」。本版只动界面排版与发送线程调度，联机协议没变。

## 一、「请求开战」的说明挪到按钮下方

**现象**：联机面板左列，`请求开战` 按钮右边那句「对面报角色后就能请求；他要先点「同意开战」，两边都同意才开打」只占 `lw - 200f` 的窄条，被折成三行、紧贴按钮右缘，读起来很挤。

**根因**：`Net/NetUI.cs` 里这行 label 挂在按钮右侧 —— `GUI.Label(new Rect(lx + 200f, win.y + 360f, lw - 200f, 44f), ...)`（按钮本身是 `new Rect(lx, win.y + 354f, ...)`，高 44）。

**改法**：

- Rect 改成 `new Rect(lx, win.y + 402f, lw, 40f)`：落到按钮正下方、整行铺开。
- 文案手动断两行（`\n` + U+2060 开头），保证「他要先点「同意开战」」不被拦腰折开。
- 左列下方新增 `float leftBot = (NetSession.IsHost && !inBattle) ? win.y + 446f : win.y + 398f;`（左列已经用到哪）；「对战模式」的下限由写死的 `win.y + 404f` 改成 `float modeFloor = Mathf.Max(win.y + 404f, leftBot + 8f);` —— 房主非对战时说明占两行，下面的「对战模式」跟着下移，不会再压到说明上；客端 / 对战中没有这段说明，仍然照旧位置。

## 二、空房间提示重新折行

**现象**：房间列表为空时那句「没扫到房间。同一个局域网里会自动出现；异地联机请切到上面的「樱花映射」。」末尾的句号被挤到第二行单独一行。

**改法**：拆成两行语义完整的句子 —— `"\u2060没扫到房间：同一个局域网里会自动出现，\n" + "\u2060异地联机请切到上面的「樱花映射」。"`，label 高度 40 → 44。

## 三、顺手：发包线程有包就立刻醒

**问题**：4.29.12 把发送搬到后台线程后，写线程是 `if (!_outq.TryDequeue(out frame)) { Thread.Sleep(2); continue; }` 轮询。Windows 默认时钟粒度 15.6 毫秒，`Sleep(2)` 实际会睡满一个调度周期 —— 每一包平均白等 7~15 毫秒，ping 的往返、开战握手、换招同步都跟着慢一拍（测试里也能看出写线程常常晚 15 毫秒才落笔）。

**改法**：`Net/NetLink.cs` 新增 `private readonly AutoResetEvent _sendSignal = new AutoResetEvent(false);`；`Send` 入队后 `_sendSignal.Set()`；`WriteLoop` 队列空时 `_sendSignal.WaitOne(50)` —— 有新帧立即醒，50 毫秒只是一次「顺便看一眼 `_closed`」的兜底。

## 四、测试与验证

- 发送变成「先入队、后台线程再写」以后，`tests/net/SessionTest.cs` 的 `ManualFlow()` 有约 3/4 的概率读不到对面的换招（对面那一包还在队列里，测试的轮询循环已经跑完 2000 轮）。诊断结论：`guard=2001 sent=True hasPick=False waiting=True`，即本方的招对端收到了、对端的回招还躺在发送队列里。
- 修法是等它真的到：`peer.Link.Send(NetProto.MsgRound, pick);` 之后补 `PumpUntil(() => NetSession.HasPeerPick, 3000);`（`PumpUntil` 会 tick 会话）。net 测试连跑 5 次全部 `SESSION OK`。
- 插件 Release `-t:Rebuild`：0 警告 0 错误；`bash run_tests.sh`：engine 4/8/16 全 `failures=0`、conditions 九组 `ALL OK`、net `SESSION OK`。
- 部署：`D:\lomcricket\dist\CricketArena\CricketArena.dll` → `D:\lomcricket\release\CricketArena\` → 游戏 `D:\SteamLibrary\steamapps\common\LegendOfMortal\BepInEx\plugins\CricketArena\`，三处同哈希 `6737999b…37239ca`；README.txt 四处同哈希 `478ccf74…e77c0`。
# v4.29.12 开发版（远程联机加固：不卡界面、掉线不毁房、结算窗能退出）

发布：2026-12-09（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.29.12.zip`（1078397 字节，SHA256 `b71f189f8a4c4380d827e4f8debf6fa6effdd4a909ab58cf4bf648f452b98568`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1175040 字节，SHA256 `6a9c6c98c852a39698882d27357d14abfbc75664705490ecbcee2ef1256af13c`）
- README.txt：230707 字节，SHA256 `9646f12e2eece15f2660091d1bfce4aeddc4adfe8c3dc337033a6b1ab20b0928`
- 回退目标：仍 4.23.95（`rollback/CricketArena.dll` 1071104 字节 `55fb29a6…d02347e`）

来源：用户 m07952「按顺序开工」—— 依据 m07951 的联机体检报告（P0 4 条 / P1 11 条 / P2 若干 / 功能建议 5 条），按「P0 → 战斗一致性 → 打磨」的顺序施工。本版完成 P0 四条、战斗一致性四条 + 顺手修的 3 个 bug、以及打磨里的两条（版本不一致不毁房、战绩原子写）。

## 一、P0-1：发包不再卡主线程

- 根因：`Net/NetLink.cs` 的 `Send(ushort, byte[])` 原来在主线程 `lock (_sendLock)` 里直接 `_stream.Write(frame, 0, len); _stream.Flush();`，而 net472 的 `NetworkStream` 默认没有写超时。对面不收数据（切窗口、隧道抖动、进程被系统挂起）时 `Write` 会阻塞到内核缓冲腾出空间，主线程跟着卡，整个游戏假死。
- 修法：发送改成「入队 + 后台写」。删掉 `_sendLock`，加 `ConcurrentQueue<byte[]> _outq`、`Thread _writer`、`MaxQueuedFrames = 128`、`SendTimeoutMs = 5000`；`Adopt` 里设 `tcp.SendTimeout` / `_stream.WriteTimeout` 并起 `WriteLoop` 线程（`Name = "CricketNetWrite"`）；`Send` 只做存活判断 + 入队（队列满则 `LastError = "发送积压太多（对面一直没收数据），连接已断"` 并 `Close()`）；`WriteLoop` 出队写 socket，异常写 `LastError = "发送失败：" + ex.Message`；`Close()` 让写线程先把队列里剩下的 `MsgBye` 发完再关。

## 二、P0-2：连接与自动重连不再冻界面

- 根因：`NetSession.BeginJoin` 在主线程 `new NetLink().Connect(host, port, NetProto.ConnectTimeoutMs)`，`Connect` 里还有同步 `Dns.GetHostAddresses`（`NetLink.cs:54`）与逐地址 `BeginConnect + AsyncWaitHandle.WaitOne`（`:79`），最坏 15 秒；`TickReconnect` 失败还会再僵三次。
- 修法：连接搬到 `CricketNetConnect` 后台线程（`BeginJoin(host, port, name, isRetry)` 立即返回），`Tick` 的 `State == Connecting` 分支交给新 `TickConnecting()` 轮询 `_connDone/_connOk`：连上 → `Link = link; State = Handshaking;` 发 `MsgHello(MyName, Plugin.Version)`、`_retries = 3`；没连上 → 扣次数，还有就 `State = Reconnecting; _retryAt = now + 2f`，否则 `State = Closed; Role = None;`。`Stop()` 会关掉后台线程里那个还没接上的 `_connLink`。

## 三、P0-3：对战中掉线不再毁房

- 根因：`NetSession.OnLinkLost` 一律 `Stop()`（清房间码、停 Listener 与 Discovery），对战中掉线那支还写着「这一局按本机继续算」，双方都只能重开房。
- 修法：房主在 `Lobby / Handshaking / InBattle` 掉线时 `ResetLink(); Role = NetRole.Host; State = NetState.Listening;`，房间码与广播保留，等对方重连；客端 `_retries > 0` 且 `_joinHost` 还在时转 `State = Reconnecting; _retryAt = now + 2f;` 自动重连三次（含对战中）；只有重试耗尽或不该重连时才 `Stop()`。

## 四、P0-4：结算窗不再卡死

- 根因：4.29.11 的 `NetSession.BeginResult()` 只是 `InResult = true; WantNext = PeerWantNext = -1;`，没有任何出口；对面不选（走开、掉线、没看见）就一直停在结算窗。
- 修法：`BeginResult()` 幂等（`if (InResult) return;`）并置 `_resultDeadline = now + ResultTimeoutSec`（60 秒）；新增 `ResultSecondsLeft`、`LeaveResult(string status)`（清标记 + `EndBattleToLobby()` + `ArenaRuntime.NetAfterResult(false)`）与 `TickResultTimeout()`；`Tick` 里 `if (InResult) TickResultTimeout();` 到点自动回选人界面。`ArenaUI.DrawNetResult` 在 `inResult` 时窗口 320 → 352 高，新增 220x36 按钮「不等了，回选人界面（N 秒）」（`win.y + 304f`，调 `LeaveResult(...)`），投票提示行从 `+282f` 上移到 `+274f`。

## 五、战斗一致性（体检报告第二组）

- 换招只校对一次：`Patches.cs` 提交前的 `SanitizePick` 在已经发过招（`NetBattle._submitOpen`）之后还会再改写一次，可能出现「发给对面的」与「自己打出去的」不是同一招。现在 `playerAction = NetBattle.SubmitPending ? playerAction : NetBattle.SanitizePick(__instance != null ? __instance.PlayerAction : null, playerAction, "submit");`，`NetBattle` 新增 `public static bool SubmitPending` 供其判断。
- 超时提示可见：`NetBattle.Exchange` 等不到对面换招的分支补 `NetChat.Notify("第 " + round + " 回合：对面没回招，这一回合各打各的（他可能掉线了）")`。
- 连战换场清残留：`ArenaRuntime.NetChainNextRound()` 在 `RebuildChainQueues();` 之后清 `NetSession.HasPeerPick = false; PeerPickRound = -1; PeerPickAction = -1;`。
- 回合上限只由房主判：`ArenaRuntime.Rules.cs` 的 `CheckRoundLimit` 加 `if (NetSession.InBattle && !NetSession.IsHost) return;`（联机客端等房主的 `MsgEnd` 结算），避免两边各算各的。
- 连战打完也走投票：`ArenaRuntime.OnGameOver` 的 `ChainOn` 分支不再 `EndBattleToLobby()` + `ReturnToLobbyAfterBattle()` 绕过投票窗，改成 `if (NetBattle.ChainOn) ConfigStatus = "\u2060连战结束：有一边没人了"; try { NetSession.BeginResult(); } catch { } NetResult = true;`。

## 六、打磨与顺手修的 bug

- 版本不一致不再毁房：`NetSession.Handle` 的 `MsgHello` 里 `if (!ok)` 分支由 `Stop()` 改成 `ResetLink(); Role = NetRole.Host; State = NetState.Listening; return;`，提示「…请两边换成同一版，房间还开着，换好再让他连」。
- 战绩原子写：`NetRecord.Save()` 改成写 `p + ".tmp"` → `if (File.Exists(p)) File.Delete(p);` → `File.Move(tmp, p);`，断电不会写坏。
- 战绩读失败可重试：`NetRecord.EnsureLoaded()` 的 catch 改成 `_loaded = false`（下次重读）+ `Plugin.Log.LogWarning("[net] 读战绩失败: " + e.Message)`。
- 取消开战与再战的自愈：`MsgStartCancel` 处理里追加清 `AutoRematch / _autoReady`（避免「取消了还在自动再战」）；`MsgNextWant` 把 `PeerWantNext = k;` 移到 `if (!InResult) break;` 之后（结算窗关了还收到对端的投票，只记录不推进）。

## 七、协议与兼容

- `NetProto.Version` 仍为 2，消息号没有增删。改的都是时序与兜底，但两边动作要一致，**两边都要升到 4.29.12**；一旧一新时握手提示版本不一致（房间不毁，换好版本让对面重连即可）。

## 八、验证

- 插件：`"C:/Program Files/dotnet/dotnet.exe" build -c Release -t:Rebuild`（workdir `D:\lomcricket\mod\CricketArena`）→ 0 警告 0 错误。
- 测试：`bash run_tests.sh`（workdir `lom_cricket_mod`）→ engine 4/8/16 全 `failures=0`、conditions `ALL OK`、net `SESSION OK`。
- 测试侧配套改动：`tests/net/SessionTest.cs` 的 `Peer` 类新增 `HasPumping(msg, timeoutMs, out frame)`（循环里带 `NetSession.Tick()` 与 `Time.realtimeSinceStartup += 0.005f`），因为连接与发送搬到后台线程后，光等 socket 不转主循环就发不出 `MsgHello`；三处「打招呼」断言改用它（`MsgHello` 超时 6000/6000/8000 ms），三处 `peer.Has(NetProto.MsgRound, 0, out f)` 的零超时轮询放宽到 3 ms。
# v4.29.11 开发版（联机：开战请求能取消 + 打完一局先问「再战还是调整」）

发布：2026-12-09（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.29.11.zip`（1076368 字节，SHA256 `bb764260112eea76a5cee571df1dd1b75f3d7b9bc04329af7bbae4fe3562e2b2`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1171968 字节，SHA256 `07b0ba850d659ec6b2ca0e0178a5d011d060775ebeaeb39ccbc568498460668d`）
- README.txt：228062 字节，SHA256 `e6a26f304e18a19c830e9eeb1b33ca7bcfa7ad4db9326dcc1882bc319d506c6e`
- 回退目标：仍 4.23.95（`rollback/CricketArena.dll` 1071104 字节 `55fb29a6…d02347e`）

需求原话（用户 m07522）：「修复远程联机，点击请求开战按钮后，就不能取消的问题；调整远程联机，当1局对战结束后不会直接回到选人界面，而是会弹出再战、调整按钮，只有双方都同意才能进行下一步；更新后检查并修复可能存在的bug」

## 一、点了「请求开战」就取消不了

`ArenaUI.cs` 主选人界面底栏那颗按钮与 `NetUI` 联机面板里的「请求开战」点下去只做一件事：`NetSession.AskStart()` —— 里面把 `StartAsked = true` 然后发 `MsgStartAsk`。协议里根本没有「撤回」这条消息，客端的 `PeerAskedStart` 也只有收到 `MsgStartOk` 才会被清 —— 于是房主点下去就只能干等对面，想回去换个人物都没门。

修法：`Net/NetProto.cs` 新增 `MsgStartCancel = 20`（房主 → 客端）。`NetSession.CancelAskStart()` 同时清 `StartAsked` 与 `PeerAskedStart`、关掉 `AutoRematch`，若原本确实在请求中就发一条取消消息、状态写「已取消开战请求：改完再点一次「请求开战」」。host 的按钮在 `StartAsked` 时文案变「取消开战请求」，再点就是撤回；客端收到后 `PeerAskedStart = false`、状态写「房主取消了开战请求」。顺手把客端主选人界面的「随机配置」做成：房主正在请求开战时那颗按钮临时换成「先等等」（`SendStartOk(false)`），不用专门去开联机面板拒人。

## 二、一局打完不再自动弹回选人界面

`ArenaRuntime.OnGameOver` 的联机分支以前是这样的：`NetBattle.HostFinish` / `OnPeerEnd` 里直接 `NetSession.EndBattleToLobby()`，然后 `OnGameOver` 再排一个 `ReturnToLobbyAfterBattle()` —— 2.5 秒后 `ChangeBuild()` 回配置界面。结算窗只是路过，根本没法商量「下一局还打不打、要不要换人」。

修法：非连战不再走 `EndBattleToLobby()`，改走新的 `NetSession.BeginResult()`（置 `InResult = true`，**不切** `State`，战斗场景与结算窗都留着）；`NetBattle.HostFinish` 与 `NetBattle.OnPeerEnd` 的非连战分支同样改成 `BeginResult()`。`OnGameOver` 的对应分支只补 `NetResult = true` 并打一行日志，不再排返回协程；连战（`ChainOn`）那支保持原样（打完仍回候场）。

## 三、两边都选同一样才继续

结算窗 `ArenaUI.DrawNetResult` 高度 254 → 320，底部从一行「马上回到选人界面」换成：一行「你选了 X　·　对面选了 Y」、两颗 150 × 44 的「再 战 / 调 整」（自己选中的那颗高亮）、一行「两边选一样才继续：都选「再战」直接再打一局，都选「调整」回选人界面」。

协议新增 `MsgNextWant = 21`（U8：0 = 调整、1 = 再战）。`NetSession.SendNextWant(kind)` 记下 `WantNext` 并发给对面；收到对面那条写进 `PeerWantNext`。`TryNextAgree()` 只在 `WantNext == PeerWantNext`（且都 ≥ 0）时才动：先 `EndBattleToLobby()` 清战斗状态，再按选择调 `ArenaRuntime.NetAfterResult(again)` —— 都选「调整」就回配置界面换人改数值，都选「再战」额外置 `AutoRematch` 让下一局自动开盘。选不一样的就一直等，谁都能改主意重点一次。

## 四、自动再战（复用已验证的开战握手）

换场时 `ArenaRuntime.OnSceneChanged` 会把 `_startRequested` 清掉，所以「直接 RequestStart」会被吞。做法是绕一圈回到配置界面，再走一次本来就跑通的 `AskStart` / `StartOk`：`OnSceneChanged` 进战斗场景时调 `NetSession.OnArenaSceneReady()`；`NetSession.Tick()` 里 `TickAutoRematch()` 每 0.8 秒让房主重发 `AskStart()`（已经有 `StartAsked` 就跳过），客端见到 `PeerAskedStart` 且自己在 `Configuring` 就自动 `SendStartOk(true)`；6 秒兜底强制认为场景就绪，30 秒对面还没反应就 `CancelAskStart()` 并提示「对面没回应，先停在这里：改完再点「请求开战」」。`HostBegin` / `OnStartReceived` 真正开打时清 `AutoRematch`，`ResetLink` / `EndBattleToLobby` 把 `InResult / WantNext / PeerWantNext / AutoRematch` 一起清干净。

## 五、顺手查出来的 bug

1. 对面在结算窗里掉线会卡死：以前结果窗只靠「2.5 秒自动返回」，现在停在结果窗等投票，对面一断就没人能投票了。`DrawNetResult` 增加 `else if (!NetSession.Live)` 分支，画一颗「返回选人界面」（`ArenaRuntime.NetAfterResult(false)`）与「对面已经断线，这一局就到这里」。
2. 上一局的 `AutoRematch` 会污染下一局：`HostBegin` / `OnStartReceived` 开打时清掉。
3. `CancelAskStart` 顺手也关 `AutoRematch`，免得「取消请求」之后自动再战还在后台重试。
4. 客端 `OnPeerEnd` 里先 `SettleReady = true` 再起 `OnGameOver` 协程，保证客端不会在结算前空等 20 秒（原有逻辑未变，本次复核确认）。

## 六、协议与兼容

`NetProto.Version` 仍是 2，但新增 20（取消开战）与 21（下一手选择）两条消息：老版本收到会静默忽略，所以「取消开战」与新的结算窗要生效，两边都要升到 4.29.11。

## 七、验证

- 构建：`dotnet build -c Release -t:Rebuild` 0 警告 0 错误。
- `bash run_tests.sh` 四套全绿：engine 4/8/16 全 `failures=0`、conditions `ALL OK`、net `SESSION OK`。
- net 新增断言：「取消开战」5 条（`CancelAskStart` 清标记、对面收到 `MsgStartCancel`、仍停在 Lobby、能重新 `AskStart`、对面再收到 `MsgStartAsk`）+ 房主侧自动再战 5 条（`BeginResult` → 双方 `MsgNextWant(1)` → `AutoRematch` → 场景就绪后自动重发 `MsgStartAsk` → `StartAsked`）+ 客端侧结果窗投票（选 1 与对面 0 一直等、对面回 1 后 `!InResult` 且 `ArenaRuntime.NetAfterResult(true)` 被调用、State 回 Lobby 且 `AutoRematch`）。
# v4.29.10 开发版（联机：聊天小球收起后能拖动 + 主选人界面「镜像对面」+ 被「扰乱」只能用「闲置」）

发布：2026-12-09（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.29.10.zip`（1074700 字节，SHA256 `dc033a2c3eeda485588fb2af0c97e18847c26b5e36b049449889882e69057865`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1167872 字节，SHA256 `58ab87a52dcd0f6ce584dd756be3b888f13fc685a1cde3d888d3890b998ba193`）
- README.txt：226364 字节，SHA256 `1ba2b033ab70eba47ab372eaea1bee683b29c572c81490937c276afe9036cbc7`
- 回退目标：仍 4.23.95（`rollback/CricketArena.dll` 1071104 字节 `55fb29a6…d02347e`）

需求原话（用户 m07249）：「如图所示，修复远程联机的聊天窗口收起后不能拖动的问题；修复远程联机没有出现镜像按钮的问题；修复远程联机，当有一方人物被挂上“扰乱”状态仍然能从招式条使用除“闲置”外其他指令的问题」

## 一、聊天窗口收起后拖不动

`ArenaUI.cs` 为了防止点击穿透，在画完配置界面后会把 `GUI.enabled` 压成 false（`GUI.enabled = !modalOpen && !modalSwallow && !NetChat.CapturesMouse(vw, vh);`），而聊天框是最后一层、`NetChat.DrawChat` 就在这之后画 —— 收起状态下那颗「联机聊天」小胶囊上的按钮与拖动守卫（`if (ev != null && GUI.enabled)`）全被关掉，看着就是个死按钮。

修法：`DrawChat` 进函数先 `bool guiPrev = GUI.enabled; GUI.enabled = true;`，所有出口（收起分支末尾、收起按钮、函数末尾）都 `GUI.enabled = guiPrev;` 还回去；收起分支自己按 `_pos`（首次用 `UiTheme.Place(vw, vh, 112f, 32f, "netchatbtn")`）算小球矩形，接管 MouseDown / MouseDrag / MouseUp，拖动时写 `_pos`、置 `_hasPos`、置 `_dragMoved` 并 `cev.Use()`；抬起时若 `_dragMoved` 为真也吞掉这次事件，所以拖完不会顺带把聊天框展开。

## 二、主选人界面看不到「镜像对面」

镜像唯一入口在联机面板里（`Net/NetUI.cs` 的 `DrawNetPanel`，`new Rect(lx + lw - 150f, win.y + 320f, 150f, 26f)`），用户停在主选人界面时右侧卡片只有一行「对面的人物，只能由他自己改」。

修法：`ArenaUI.cs` 的 `netPeer` 分支在那行右侧加一颗「镜像对面 / 镜像对面名单」（`card.x + 274f`、`card.y + 60f`、138 × 26），条件 `netLive && !ArenaRuntime.Fighting && (PeerBuild != null || PeerFighter 非空 || 连战且 PeerQueue 非空)`，点了走 `NetBattle.MirrorPeerTeam(out msg)` 并把结果写进 `ConfigStatus` 与日志 `[net] mirror peer: …`。同时把 `NetUI` 的 `canMirror` 与 `MirrorPeerTeam` 的单场分支都补上「`PeerBuild` 还没同步时用 `NetSession.PeerFighter` 现解析」的兜底，免得对面刚报角色时点不动。

## 三、被「扰乱」的人物还能从招式条出别的招

MOD 的招式条（`Net/NetPickUI.cs`）此前只认两种限制：`p.IsAutoAction()`（愤怒 / 疯狂 / 这一回合不能动）与 `ArenaRuntime.ActionUsable` 里的四条 `CanUseXxxAction` + `IsActionSuppressed`。而原版对「扰乱 / 虛脫」这类状态是把「这回合还能不能出招」交给 `CombatActionController.CanUseAnyAction()`（`StartRound` 里就靠它决定要不要直接结算「無法動作」），我们从来没问过它 —— 于是 CanUseXxx 各自返回 true，按钮全亮。

修法：新增 `NetBattle.GameCanAct(CombatActionController ctl)`：`bool prev = Probing; try { Probing = true; return ctl.CanUseAnyAction(); } catch { return ArenaRuntime.CanAct(ctl); } finally { Probing = prev; }`。`Probing` 是 MOD 自己那条「联机手操时把原版 `CanUseAnyAction` 顶成 true」补丁的旁路开关，探的时候打开它就能拿到原版答案。然后两处用它：`NetPickUI` 在算完 `forced` 之后再 `if (!NetBattle.GameCanAct(p)) { forced = true; forcedAct = CombatActionType.無動作; }`（六颗按钮只留「闲置」）；`SanitizePick` 每次提交前再拦一次，把非法招换成「闲置」并写 `[net] … 这一回合不能出招（扰乱 / 虛脫 之类），把 X 换成「闲置」`。

## 四、协议与兼容

只改客户端行为与界面：`NetProto.Version` 仍 2、没有新增消息号，新旧版本混连不会因为这一版而不通；但没有这一版的机器看不到主界面的镜像按钮、也仍会放出被扰乱的招，两边都升到 4.29.10 最稳。

## 五、验证

- 构建 `dotnet build -c Release -t:Rebuild`（`D:\lomcricket\mod\CricketArena`）：0 警告 0 错误。
- `bash run_tests.sh`：engine 4 / 8 / 16 均 `failures=0` + ALL OK；conditions 九组 ALL OK；net `SESSION OK` / `ALL OK`。
- net 新增 4 条断言：`扰乱：一整回合不能动时按「闲置」提交`、`扰乱：原版说不能动时 GameCanAct 就是假`、`扰乱：能出招时原样放行`、`扰乱：能出招时 GameCanAct 为真`。

---
# v4.29.9 开发版（锦标赛：决赛三局两胜只在决赛生效 + 轮次标签与小组赛标签 + 联机提示排版）

发布：2026-12-09（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.29.9.zip`（1073865 字节，SHA256 `f86fc3d7b270d26dec986884e6bf23ea7e8206e775d28f9e97d895e1dba938d2`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1166848 字节，SHA256 `404996911fbb257b582d90356f9dbe0c678de3a21c811b6bbf86f0c31f4b455d`）
- README.txt：225064 字节，SHA256 `54daa139351fefe04c6bb9255921cab2bce9ca7d6488b25e15985f8ab8fd0303`
- 回退目标：仍 4.23.95（`rollback/CricketArena.dll` 1071104 字节 `55fb29a6…d02347e`）

需求原话（用户 m07087）：「如图所示，调整这句话，使其文字排版更协调一点；修复锦标赛的决赛三局两胜玩法，没有只在决赛生效的问题，并检查此玩法与锦标赛所有模式的适配性；检查并修复可能存在的bug」

## 一、「决赛三局两胜」跑到别的场次上（主问题）
- 根因：`ArenaRuntime.Play.cs` 的 `IsFinalMatch(TournamentEngine e, BracketMatch m)` 只按 `m.Bracket` 与轮次判：`if (m.Bracket == 2) return true;` → `if (m.Bracket != 0) return false;` → `return m.Round >= e.WbRounds - 1;`。双败赛的「胜者组决赛」也是 `Bracket 0` 的最后一轮，于是被判成决赛。
- 证据：独立仿真 `D:\lomcricket\tourtool`（`tourtool.csproj` 直接 `<Compile Include="D:\lomcricket\mod\CricketArena\Tournament.cs" />`，`Program.cs` 复制三谓词）跑 4/8/16 人：修复前双败 `bo3matches=2`，分别是 `id=2 bracket=0 round=1`（胜者组决赛）与 `id=5/13/29 bracket=2`（总决赛）。
- 修法：`IsFinalMatch` 开头加 `if (e.Format == TournamentFormat.DoubleElim) return m.Bracket == 2;`；`ArenaRuntime.Play.cs` 的 `FinalBo3` 注释同步改成「只对锦标赛的决赛生效；单挑与小队都算」。
- 修复后仿真（每格都是 `bo3matches=1`）：单败 4/8/16 最后一轮；双败 4/8/16 只有总决赛；瑞士轮 8 最后一轮榜首那场；循环赛 4 最后一轮榜首那场；小组赛+淘汰 8/16 只有淘汰段决赛。

## 二、轮次标签（显示 bug）
- 「决赛赛」叠字：`Tournament.cs` 的 `RoundLabel` default 分支 `return SizeLabel(remain) + "赛";`，`SizeLabel(2)` 返回「决赛」→「决赛赛」；双败胜者组同理「胜者组 决赛赛」。现在 `remain <= 2` 时分别写「决赛」与「胜者组决赛」。
- 小组赛段标签：`GroupsKnockout` 的小组段（`Bracket == 4`）原来落到 default，按 `Size >> Round` 显示成「八强赛 / 四强赛 / 决赛赛」。新增 `case TournamentFormat.GroupsKnockout:`：小组段「小组赛 第 N / M 轮」（M = `SwissRoundsTotal`），淘汰段「淘汰赛八强 / 淘汰赛四强 / 淘汰赛决赛」。
- 出线人数不是 2 的幂（加固）：3 组 → 6 人出线，`Log2(6)` 向上取整成 3 轮，最后一轮 `6 >> 3 = 0` 场，`Next()` 只找 A/B 都有的场次 → 首轮有 1 人凭空消失、决赛永远等不到。`BuildKoPhase` 现在按小组赛成绩（Wins / Losses / 序号）砍到最大的 2 的幂再建树，`LastWarning` 里写明取前几人。仿真 n=12 由「打完 21 场、无 BO3」变成「21 场、其中淘汰赛决赛 1 场 BO3」。
- 单局场次判胜：`ArenaRuntime.cs` 单挑收尾原 `winnerTeam = TMatchLeftWins > TMatchRightWins ? e.Current.A : e.Current.B;` 用累计比分；比分 1:0 时中途关掉「决赛三局两胜」，对面赢下这一局变成 1:1 就判反。现在 `tbo <= 1` 时按这一局的 `win` 算。

## 三、联机面板那段模式说明的排版
- `Net/NetUI.cs` 的 `modeNote` 原是一整句，靠 `UiTheme.SmallWrap` 自动折行；窗口一窄就把「闲置」的右引号与句号挤到下一行，最后一行只剩标点（用户截图 m07086）。
- 现在按语义断成三行：「每回合两边各点一招：点下方的联机招式条，」/「或点游戏原版按钮，两边都点完才结算。」/「没法行动或想回气，点招式条上的「闲置」。」，每行 20 字左右，行首仍带 U+2060 占位；高度仍由 `CalcHeight` 现算，不会挤坏下面对齐。

## 四、验证
- 构建 `"C:/Program Files/dotnet/dotnet.exe" build -c Release -t:Rebuild`：0 警告 0 错误。
- `bash run_tests.sh`：engine 4/8/16 `failures=0` + ALL OK（新增 `Labels()` / `KoTrim()`）、conditions 九组 ALL OK、net `SESSION OK` / `ALL OK`（143 条）。
- 仿真 `D:\lomcricket\tourtool`：五种赛制 × 4/8/16 全部 `bo3matches=1`，标签里不再出现「赛赛」，小组段统一「小组赛 第 N / 3 轮」。

---

# v4.29.8 开发版（检查并修复可能存在的 bug：联机规则同步 + 规则面板几处）

发布：2026-12-08（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.29.8.zip`（1072643 字节，SHA256 `aa384c8e63ea4333cda072749ec852d934ab3f3cc354f29f7248cd15fab90749`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1165824 字节，SHA256 `6ed6dcd1fafe066ad07870c9b76a749e88903f431c7561aa57b507674f5500ba`）
- README.txt：222748 字节，SHA256 `ab1eff334f046bc9d8414b389808e68e1bd7538b909c4b9c76e89c565e5687ee`
- 回退目标：仍 4.23.95（`rollback/CricketArena.dll` 1071104 字节 `55fb29a6…d02347e`）

需求原话（用户 m06934）：「检查并修复可能存在的bug」

## 一、最重的一条：联机规则不同步（会让两边对局错位）

- 症状：房主设了回合上限（比如 20 回合），客端那边还是「不限」。打到第 21 回合，房主这边 `ArenaRuntime.Rules.cs` 的 `CheckRoundLimit` 按剩余血量百分比判了胜负、把输的一方打死；客端没这条规则，还在继续打 —— 同一局两边结果对不上。出招禁令与「两场之间回血」同理。
- 根因：网络里只有 `NetGlue.RulesSig()` 的三项（`SceneLevelName + MusicIndex + SeriesTarget`）会同步，`NetSession.SendRules()` 也只发这三项；`ArenaRuntime.Rules` / `RoundLimit` / `ChainHeal` 从头到尾只在本机生效。

## 二、修法

- 新消息 `NetProto.MsgRulesExtra = 19`（主机 → 客户端：`U8` 禁令位 + `U16` 回合上限 + `U8` 回血百分比），`NetSession.SendRules()` 末尾多发一包。
- `NetSession.Handle` 新增 `case NetProto.MsgRulesExtra`，只在 `IsClient` 时应用，调新方法 `ArenaRuntime.ApplyPeerExtras(flags, limit, heal)`：值没变直接 return（避免每帧写盘刷屏），变了才写 `ConfigStatus`、存 `ui.cfg`、打 `[net] rules extra from host: …`，并通过 `ArenaOverlay.SyncRoundLimitBox` 把规则面板的输入框一起改过来。
- `NetGlue.RulesSig()` 把这三项拼进签名，房主一改就在同一帧重发 —— 候场里改完，客端面板当场跟着变。
- 客端规则面板改成只读：`DrawRulesPanel` 在 `NetSession.IsClient` 时 `GUI.enabled = false` 锁住禁令 / 回合上限 / 回血，加一行「联机时这些都由房主决定，这边会自动跟着改」。
- 老版本兼容：`NetProto.Version` 仍 2；旧版 `Handle` 的 `switch` 没有 `default`，收到 19 号消息会静默忽略，不会掉线 —— 但两边判定条件要一致，所以**两边都要升 4.29.8**。

## 三、顺手修的五处

1. 「清除全部规则」只清出招禁令、不清回合上限：现在同时 `SetRoundLimit(0)` 并清空 `_roundLimitText`。
2. 回合上限输入框：粘进非数字会留在框里当乱码而数值不动；超过 999 被夹回后框里还显示原数。现在先过滤成数字（最多 3 位）、空＝不限、夹取后按实际值回填。
3. 每次进战斗都刷 `[talk] 台词设定没匹配到人物：???`：`ArenaData.LogUnmatchedTalkOverrides()` 用 `n == kv.Key || n.Contains(kv.Key)` 判命中，而那个人物登记了全角「？？？」和 ASCII「???」两条，ASCII 永远匹配不到。新增 `ArenaData.IsPureAsciiAlias(key)` 跳过纯 ASCII 问号键。
4. 联机系列赛比分写「（房主 : 客端）」，但 `LeftWins` 记的是本机左侧的胜场，客端看到是反的 → 改成「（我方 : 对面）」。
5. 规则面板的输入框在客端被房主设定覆盖后不会自己更新 —— 用 `ArenaOverlay.SyncRoundLimitBox` 同步。

## 四、验证

- 构建 `dotnet build -c Release -t:Rebuild`：0 警告 0 错误。
- `bash run_tests.sh`：engine 4/8/16 `failures=0`、conditions 九组 ALL OK、net `SESSION OK` / 143 条 OK / 0 FAIL（新增 5 条：`规则细项也发了`、`细项里带禁令位`、`细项里带回合上限`、`细项里带回血百分比`、`客端套用房主的规则`）。
- 产物：DLL 1165824 / `6ed6dcd1…f5500ba`（dist、release、游戏插件目录三处同哈希）；README.txt 222748 / `ab1eff33…`（四处同哈希）；`CricketArena_4.29.8.zip` 1072643 / `aa384c8e…b90749`，11 项。

---
# v4.29.7 开发版（联机：三局两胜真的能打完 + 房主能中途换赛制 + 镜像对面）

发布：2026-12-08（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.29.7.zip`（1071442 字节，SHA256 `a7818de957d89620abfcb322524584f40b058f9d44f1082cb7bd0ab463e0eb7b`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1164288 字节，SHA256 `cf935e03b08df04a6403f33213014354283c6b6bd94439165053be5117d019e5`）
- README.txt：220893 字节，SHA256 `5122252febbd172d35a2b9c09f8ec6c84dd66a6023a1ef9595e57f3c9f761f19`
- 回退目标：仍 4.23.95（`rollback/CricketArena.dll` 1071104 字节 `55fb29a6…d02347e`）

需求原话（用户 m06775）：「检查并修复可能存在的bug；检查远程联机是否支持三局两胜等赛制，房主在联机中途切换赛制是否会出现错误；在远程联机增加镜像按钮，双方可以复制对方的人物进行对战」

## 一、远程联机的赛制以前是「看着有、其实不生效」

- `ArenaRuntime.OnGameOver` 的收尾段确实会给 `LeftWins` / `RightWins` 加分，但 4.28.1 起联机分支只做 `SeriesPending = false; _seriesDeadline = 0f;`，**从不置 `SeriesOver`**（当时的注释写明「联机不靠这里的续场」，怕残留的 `SeriesPending` 在 15 秒后把下一场强开起来、和联机流程打架）。结果是：比分一直在加，却永远没人判输赢，`ArenaUI.DrawNetResult` 也不显示比分，打到最后还是单场一场接一场。
- 另外两处也没接上：① 候场里房主根本改不了赛制 —— `ArenaUI.DrawConfig` 顶部 `bool netLockTop = NetSession.Live;` 后一句 `if (netLockTop) GUI.enabled = false;` 把「赛制」整颗按钮锁到联机结束；② 客端 `NetUI.ApplyPeerRules` 收到房主改的赛制时**无条件**把比分清零，哪怕正在打。
- 还有一个隐性污染：连战模式下每一场也会走到那段加分，于是连战和系列赛两套计分互相叠加。

## 二、修法

- **判胜负**：收尾段改成 `bool netChain = netBattle && NetBattle.ChainOn;` 先处理连战（整段跳过、不动比分），其余情况先 `if (win) LeftWins++; else RightWins++;`，再 `bool decided = SeriesTarget <= 1 || LeftWins >= need || RightWins >= need;`。非联机维持原来的 `SeriesPending` / `SeriesOver` 语义；联机时 `SeriesPending = false; _seriesDeadline = 0f; SeriesOver = decided;` —— 赢下系列赛就把「系列赛结束：三局两胜　比分 3 : 1（房主 : 客端）」写进 `ConfigStatus`，由房主 `NetChat.Send(...)` 在聊天里报一声（客端不重发，避免双份）；没打完就写「系列赛 2 : 1，还差 1 局，回候场接着打」。
- **比分跨局保留**：`RequestStart()` 早有 `seriesInProgress` 分支（`SeriesTarget > 1 && !SeriesOver && 比分非 0` 时保留比分并 return），而联机开战前两边都会调它（房主 `HostBegin` 末尾、客端 `OnStartReceived` 末尾），所以 `SeriesOver` 一判对，比分就自然跨局保留；打完一轮下一次开战自动清零重开。
- **新增 `ArenaRuntime.SeriesStatus()`**：单局或 0:0 返回空串，否则「系列赛 2 : 1（三局两胜，还差 1 局）」/「系列赛结束 3 : 1（三局两胜）」。联机面板「本局设定」行、`ArenaUI.DrawNetResult`（窗口 230 → 254 高，新增缓存键 `nr7` 那一行，其余行依次下移到 126 / 150 / 174 / 204）、`NetSession.EndBattleToLobby` 的状态行都用它。
- **房主能换赛制**：锁的条件改成 `if (netLockTop && !(NetSession.IsHost && NetSession.State == NetState.Lobby)) GUI.enabled = false;`；`CycleSeries()` 顺手写 `ConfigStatus`（「赛制换成三局两胜，比分已清零（联机时对面会跟着换）」）与日志 `[arena] series target -> N`，`NetGlue.RulesSig()` 下一秒把新赛制发给客端。
- **客端同步不抹比分**：`ApplyPeerRules` 只在「不在战斗里」才清零，正在打就只换 `SeriesTarget`、比分留到这一局结束，并打 `[net] 赛制在战斗中变了（N），比分保留`。

## 三、新功能：镜像对面（双方可以复制对方的人物）

- 联机面板「对面角色」右边多一颗「镜像对面」，走新方法 `NetBattle.MirrorPeerTeam(out string msg)`：
  - 单场：`ArenaData.BuildToLine(NetSession.PeerBuild)` → `BuildFromLine` 深拷贝一份（技能 / 武学 / 装备 / 词条全带上）放进 `ArenaRuntime.LeftBuild`，再 `ArenaOverlay.MarkPreviewDirty()` 让面板与六维图重算。
  - 连战：按钮变成「镜像对面名单」，把对面整份 `PeerQueue` 逐行 `BuildFromLine` 抄进 `ArenaRuntime.ChainLeft` 与 `NetBattle.MyQueue`（`OnChainQueueChanged()` 收尾），`NetGlue` 下一帧自动把这边的名单报过去。
  - 只在对局外的候场里可用：`!NetSession.Live`、`NetSession.InBattle` / `NetBattle.Active` / `ArenaRuntime.Fighting` 一律拒绝并回一句原因（「这一局已经开打了，回候场再镜像」）。
- 想打同角色对局时很好用：对方报来角色后点一下，自己这边就换成同一个配置，两边数值完全一致。

## 四、协议、验证与产物

- 协议不变：`NetProto.Version` 仍为 2，没有新增消息号；但「判出系列赛胜负」需要两边都有这段逻辑，所以**两边都要升到 4.29.7**。
- 构建：`dotnet build -c Release -t:Rebuild` 0 警告 0 错误。
- 测试：`bash run_tests.sh` 四套全绿 —— engine 4/8/16 `failures=0` + ALL OK、conditions 九组 ALL OK、net `SESSION OK` / `ALL OK`（138 条 OK、0 FAIL，全量日志 `D:/lomcricket/net297.log`），其中新增三条：`镜像：抄到对面的角色`、`镜像：配的是副本不是原对象`、`镜像：已经开打时不给用`。
- 产物：DLL 1164288 字节 `cf935e03…17d019e5`（dist / release / 游戏 BepInEx 三处同哈希）；README.txt 220893 字节 `5122252f…3c9f761f19`（工作区 / release\CricketArena / release 根 / 游戏插件目录四处同哈希）；开发包 `CricketArena_4.29.7.zip` 1071442 字节 `a7818de9…3e0eb7b`，11 项，rollback 仍是 4.23.95。

---

# v4.29.6 开发版（回合上限改成自己填数字 + 联机提示重新排版 + 技能增益算进面板与六维图）

发布：2026-12-08（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.29.6.zip`（1070120 字节，SHA256 `98c46e4020076860a24a0f153d1386695d600813639d4a524bb3a730d9fe8634`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1162240 字节，SHA256 `186aba71b9f840512d4fbf8882248ab6d519c128ac6f2f339c75076d36bc62f7`）
- README.txt：219305 字节，SHA256 `e9221b4de1dfa9b32b29f7a75a9e712452543f8d9487a72682570ca9c131508a`
- 回退目标：仍 4.23.95（`rollback/CricketArena.dll` 1071104 字节 `55fb29a6…d02347e`）

需求原话（2026-12-08）：

> 如第1张图所示，移除回合限制中“不限”按钮以外的其他按钮，调整成文件可以自己输入数字设置回合限制；如第2张图所示，调整这句话，让文字排版更协调一点；如3、4张图所示，修复部分人物属性栏、六维图的数值没有显示其受到技能增益的问题

## 一、回合上限：只留「不限」，其余自己填

- 以前是五颗固定按钮（不限 / 20 / 30 / 50 / 100），要 40 回合就只能选 30 或 50。
- 现在 `ArenaUI.Rules.cs` 里只留「不限」，旁边一个输入框：`GUI.SetNextControlName("roundLimitField")` + `GUI.TextField(..., _roundLimitText, 3, UiTheme.Field)`，`int.TryParse` 成功就调 `ArenaRuntime.SetRoundLimit(int)`（它自己 `Mathf.Clamp(round, 0, 999)`）。填 0 或留空 = 不限。
- 旁边保留 -10 / -1 / +1 / +10 四颗步进按钮（`StepRoundLimit`），万一输入框焦点不好按也能调；行下面实时显示「当前：N 回合」。

## 二、联机面板那句提示重新排版

- 旧文案太长，`UiTheme.SmallWrap` 按面板宽度自动折行时把「4 位房间码」拆成「4」+「位房间码」，最后一行只剩「口。」。
- `Net/NetUI.cs` 里 `joinHintH` 与末尾 `GUI.Label` 两处文案改成手动分行的三句（`…把 4 位房间码告诉你，\n输进去就能进；也可以点上面的房间，\n或手输「局域网地址」加端口。`），高度仍用 `SmallWrap.CalcHeight` 现算，矮窗口也不会压到页脚。

## 三、技能增益没算进面板与六维图

- 面板与六维图的数值来自 `ArenaData.Compute` → `ArenaData.TalentEffect`（天赋被动投影）。投影只把「状态效果」里的 unit 脚本在影子数组上重算一遍，而 `ApplyUnit` 原来只认三种写法：`B_Stat_001`（單一來源）、`B_Stat_012`（複數來源）、`B_Stat_026`（可選補數）。
- 角色技能（炼精化气「根据体力提升内力」、练气神通「根据道学提升内力」、炼气化神「根据内力提升气上限」等）只要挂在别的 unit 脚本上，整段就被静默跳过 —— 表现就是「部分人物」的六维与属性栏只剩基础值：同一只邹博，游戏「增益后」内力 208，MOD 面板写 92。
- 本版补齐（按 Mono.Cecil 读出的 IL 逐条对齐）：`B_Stat_003` / `B_Stat_023` 每项 `AddModify(Round(该项当前值 × _rate))`；`B_Stat_006` 先算係數 `StrategyLevel × _rate`，再让每个「影響數值」按自身值乘係數；`B_Stat_009` 每个「數值」直接加 `_addValue`；`B_Stat_010` 毒 / 麻固定值。
- 另外新增 `IsSelfTarget`：原版资产里 `_character` 常留空（默认 0），以前一律按「不是我方」跳过，现在只有明确写「敵方」才跳过。这条对「單一來源」类技能影响最大。
- 还没见过的 unit 脚本第一次遇到时打一条 `[arena] 技能脚本 B_Stat_XXX（技能名 LvX）没纳入面板计算，需要的数值可能偏低`（每种类型只报一次），方便按日志继续补。

## 四、协议与兼容

- 只改界面与面板数值，战斗里的真实加成算法一点没动；联机协议仍 v2、没有新消息号。
- 两边都升 4.29.6 最稳（`Plugin.Version` = 4.29.6，握手会比对）。

## 五、验证

- `"C:/Program Files/dotnet/dotnet.exe" build -c Release -t:Rebuild`（workdir `D:/lomcricket/mod/CricketArena`）：0 警告 0 错误。
- `bash run_tests.sh`：engine 4/8/16 `failures=0`；conditions 九组 ALL OK；net `SESSION OK` / `ALL OK`。

---
# v4.29.5 开发版（联机：招式条倒计时与「催一下」+ 换房间码 + 按对手看比分 + 几处网络加固）

发布：2026-12-08（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.29.5.zip`（1068934 字节，SHA256 `1e111e79fa3cb1bfb291ac1e00f5b03ab97d62cdff8ab3374d907c4b3e80e677`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1160704 字节，SHA256 `c83dfca91a7c34a990e57cb031ebc6079f75713af59672d9fbf3e047df62ec52`）
- README.txt：217712 字节，SHA256 `a75a4a8d7cfac83500aaa2f684d8a5724c350a69d8323965f3ccbfaabdd89636`（四处一致，首行「电子斗蛐蛐（活侠传 Mod）v4.29.5 开发版（2026-12-08，联机：招式条带倒计时和「催一下」、房间码能换、结算看对这位对手的比分，另修了几处网络小问题；正式稳定版仍是 4.23.95）」）
- 回退目标 = 4.23.95（未变）：`release/rollback/CricketArena.dll`（1071104 字节，`55FB29A6…98D02347E`），`rollback.ps1` 未动

## 需求原文（用户 m06344）

> 思考远程联机还能增加什么玩法、功能，想法要多，仔细想想；检查并修复可能存在的bug

## 一、修掉的真 bug

**1. 房间码与「对面：某某」叠字。** 4.29.4 给房间码加「复制」按钮时，把 `Net/NetUI.cs` 里这行的花括号漏了：

```csharp
if (NetSession.IsHost && !string.IsNullOrEmpty(NetSession.RoomCode))
    GUI.Label(...);
    if (UiTheme.Btn(... "复制" ...)) { ... }   // 缩进骗人，其实是同级语句
else if (!string.IsNullOrEmpty(NetSession.PeerName))
    GUI.Label(... "对面：" + NetSession.PeerName ...);
```

`else` 被中间那颗 `if` 抢走 —— 对面一进房，房间码与「对面：某某」两个 label 画在同一个矩形上叠字。现在整块补上花括号，label 宽 `lw - 140f`，名字跟在码后面，「复制」与「换码」两颗 66 宽的按钮并排。

**2. 按房间码找房时局域网发现每帧 Tick 两次。** `NetSession.Tick()` 顶部已经 `Discovery.Tick()` 一次（收广播、清过期房间），`State == Searching` 分支里的 `TickCodeSearch()` 又 `d.Tick()` 一次。改成 `if (Discovery != null && State != NetState.Searching)`。

**3. Pong 可能空引用。** `case NetProto.MsgPing` 里 `Link.Send(NetProto.MsgPong, w)` 没判 `Link` —— 这一包很可能正好是断线前的最后一包。改成 `if (Link != null) Link.Send(...); else break;`。

**4. 网络包没有范围校验。** `MsgRound` 原来直接 `(CombatActionType)任何 int`、血量气力照抄对端 int、名单行照抄字符串。现在：

- 招式号过 `NetBattle.SafeActionId(int)`：`Enum.IsDefined` 不认就按 `無動作`；
- 血量气力过 `NetBattle.ClampStat(int)`：夹在 0..999999；
- 回合号 `-1..100000` 之外直接 `LogWarning("[net] bad round packet: " + round)` 丢包；
- `MsgChainNext` 的名单行过 `NetBattle.SafeBuildLine(string)`：超过 4096 字截断。

**5. 名字与聊天没有长度限制。** 新增 `NetSession.SafeName(s, fallback)`：去换行、把 `|`（局域网广播的分隔符）换成 `/`、截 16 字。`StartHost` / `BeginJoin` / `JoinByCode` / `MsgHello` / `MsgHelloAck` / `MsgTeam` / `MsgChat` 全部过一遍。

**6. 旧报错不清。** 开房成功、连上成功都补 `LastError = "";`，面板不再挂着上一次的「某某失败」。

## 二、新功能

**① 回合倒计时。** `NetBattle` 新增 `PickAutoAt`（`Exchange` 里算出「90 秒后自动继续」那一刻就记下）与 `PickSecondsLeft`（返回剩余整秒，到点返回 0，没在等返回 -1）。`NetPickUI` 等对面时显示「（还有 N 秒自动跳过）」，自己该点时在提示后面追加「（N 秒不点就自动跳过）」。

**② 催一下。** 等对面出招时招式条中间多一颗「催一下（对面能看到）」，5 秒只能按一次（`_nudgeAt`），点一下走聊天通道 `NetChat.Send("（催一下）就等你出招啦")` —— 对面收到会走 `NetChat.Notify` 在画面顶上飘一行字，战斗中一样看得到。

**③ 换房间码。** `NetSession.RefreshRoomCode()`：房主重新生成 4 位码并 `Discovery.StartAnnounce(...)` 重播广播，已经在房间里的人不受影响。面板房间码旁「复制 / 换码」两颗按钮并排（发错人、或者不想让旧码还能被找到时用）。

**④ 按对手看比分。** `NetRecord` 新增 `Dictionary<string,int[]> _vs` 与 `VsSummary(peer)`（返回「对 小明 3 胜 1 负」，没打过返回空串）；`Record` 里顺手给这个对手记一笔，存档文件追加 `vs=名字\t胜\t负` 行（`ParseVs` 读回，旧的 4 行格式照样能读）。面板状态行与结算界面（`ArenaUI.DrawNetResult` 从 206 加高到 230，“上一场”挪到 `y + 152f`）各显示一行。

## 三、协议与兼容

`NetProto.Version` 仍是 2，**没有新消息号** —— 倒计时、催一下、换码、按对手比分都在原有消息与本机逻辑里做。老版本照旧能连，只是看不到这几样新东西；两边都是 4.29.5 体验最完整。

## 四、验证

- 构建：`dotnet build -c Release -t:Rebuild` → **0 警告 0 错误**。
- 测试：`bash run_tests.sh` → engine 4/8/16 `failures=0`、conditions 九组 `ALL OK`、net `SESSION OK` / `ALL OK`（共 **134 条**断言，0 条 FAIL）。
- 新增断言：`换码后还是 4 位`、`换码后广播里是新码`、`坏包：不认识的招式号折成闲置`、`坏包：血量气力夹进合法范围`、`坏包：超长名单行被截断`、`战绩：对这个对手的比分`、`战绩：没打过的对手不提`（7 条；换码 2 条在 `HostFlow` 里，其余在 `Run()` 收尾前）。
- 测试桩：`tests/net/Stubs.cs` 的 `Mathf` 补 `CeilToInt(float)`；`Plugin.Version` 同步 4.29.5。

## 五、产物

- DLL：1160704 字节，`c83dfca91a7c34a990e57cb031ebc6079f75713af59672d9fbf3e047df62ec52`（dist / release\CricketArena / 游戏插件目录三处同哈希，`strings -el | grep -c "4\.29\.5"` = 8）。
- README.txt：217712 字节，`a75a4a8d7cfac83500aaa2f684d8a5724c350a69d8323965f3ccbfaabdd89636`（四处同哈希）。
- 开发包：`CricketArena_4.29.5.zip` 1068934 字节，`1e111e79fa3cb1bfb291ac1e00f5b03ab97d62cdff8ab3374d907c4b3e80e677`，11 项（release 与工作区各一份）。

---
# v4.29.4 开发版（联机：房间码一直看得见还能一键复制 + 战斗/掉线浮字提示 + 结算看战绩）

发布：2026-12-08（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.29.4.zip`（1067387 字节，SHA256 `c5c3a1f1828f5daa2f73523a2e8d5a404fa9be10040c03fe62343436501b6443`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1158144 字节，SHA256 `c31059b388b3131c0e32c31d13f4ee5ea76c3d486e4e72a10fa601137dd5a03d`）
- README.txt：215976 字节，SHA256 `c66e1e9a4dd179a9be5eaa2c677157c169db1239b4a4887d19ee9d792d5eac29`（四处一致，首行「电子斗蛐蛐（活侠传 Mod）v4.29.4 开发版（2026-12-08，联机：房间码一直看得见还能一键复制、战斗/掉线有浮字提示、结算看战绩；正式稳定版仍是 4.23.95）」）
- 回退目标 = 4.23.95（未变）：`release/rollback/CricketArena.dll`（1071104 字节，`55FB29A6…98D02347E`），`rollback.ps1` 未动

## 需求原文（用户 m06193）

> 思考远程联机模式还能增加什么功能；检查并修复可能存在的bug

## 一、房间码在自己这边看不见（bug）

`Net/NetUI.cs` 左列原本是：

```csharp
if (!string.IsNullOrEmpty(NetSession.PeerName))
if (NetSession.IsHost && !string.IsNullOrEmpty(NetSession.RoomCode))
    GUI.Label(... "房间码 " + ...);
else if (...)
```

外层那圈 `if` 没有花括号，它包的正是里面整个 if/else —— **对面还没进来时 `PeerName` 为空，整段被跳过**，房主刚开房看不到自己的 4 位码（只有对面连上以后才出现）。删掉外层判断，改成开房就显示；顺手在右边加一颗「复制」按钮（`GUIUtility.systemCopyBuffer = NetSession.RoomCode`）。

## 二、聊天框把键盘攥住（bug）

4.29.3 的 `NetChat._typing` 只在自己点「收起」时清掉。`DrawChat` 还有三个提前返回：不在候场（`ArenaRuntime.Phase != Configuring`）、有模态面板（`ArenaOverlay.UiModalOpen`）、窗口收起；这些分支只把 `_hasRect = false` 就 return，`_typing` 一直是 true，于是 `ArenaUI.TextInputFocused()` 恒为真 —— 打开联机 / 换人 / 规则 / 存档位面板或者已经开打之后，r（重建阵容）、回车（开赛）这些快捷键全部失灵。

修法：三个分支都补 `_typing = false;`；`Typing` 属性再加三道闸（`NetSession.Live`、候场、没有模态、窗口展开）。

## 三、新功能：画面顶上的联机浮字

`NetChat` 新增 `Notify(string)` 与 `DrawToast(float vw, float vh)`：半透明黑条 + 居中文案，停 4.5 秒、最后 0.9 秒淡出；`ArenaUI` 在 switch 之后调用一次，任何阶段都画。

接上四处：

- `OnReceive` 时如果不在候场（打起来了 / 已结算），把对面的话浮出来；
- `NetSession.OnLinkLost` 房主分支：「对面断开了，房间还开着（房间码 XXXX），等他重连…」；
- 客端重连分支：`why + "；2 秒后自动重连（还剩 N 次）"`；
- 打到一半断线（`wasFighting`）：「对面掉线了：…；这一局按本机继续算，回候场再连」。

## 四、新功能：结算界面看战绩

`ArenaUI.DrawNetResult` 从 176 高改成 206，多两行：`NetRecord.Summary`（N 胜 M 负 + 连胜 / 连败）和「上一场：时间　对手　胜/负」（`NetRecord.Last`），这一局 `HostFinish` / `OnPeerEnd` 里刚记完就能看到。

## 五、协议与验证

- 协议：`NetProto.Version` 仍 2，没有新消息号；老版本能连，只是收不到新提示。
- 构建：0 警告 0 错误。
- 测试：engine 4/8/16 `failures=0`；conditions 九组 ALL OK；net `SESSION OK` / `ALL OK`，新增断言「重连：候场掉线会提示一句」（`NetChat.LastToast` 里含「重连」）。

---
# v4.29.3 开发版（联机候场聊天框能打字 + 「扰乱」只能用闲置 + 补上战斗音乐「最崎岖的路」）

发布：2026-12-08（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.29.3.zip`（1066551 字节，SHA256 `825741b720f189425fe519234ae80bc874b16525515d50589b0e14b9ed408b0b`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1157120 字节，SHA256 `d7778919affbba1cb9c4723f6028f150b248a72a5be3db567dd63f4938b296e5`）
- README.txt：214599 字节，SHA256 `9bf2e2b0358630c24fab0a902f6cdfa4ec75989fde0266cbd877775967184114`（四处一致，首行「电子斗蛐蛐（活侠传 Mod）v4.29.3 开发版（2026-12-08，联机候场能打字聊天、被「扰乱」的人物只能用闲置、战斗音乐补齐「最崎岖的路」；正式稳定版仍是 4.23.95）」）
- 回退目标 = 4.23.95（未变）：`release/rollback/CricketArena.dll`（1071104 字节，`55FB29A6…98D02347E`），`rollback.ps1` 未动

## 需求原文（用户）

> 修复远程联机的聊天框无法打字发送，只能使用自带短语的问题；修复远程联机，在战斗场景有一方人物被挂上“扰乱”状态，正常来说只能使用闲置指令时，仍然能通过招式条使用其他指令的问题；目前战斗音乐选择窗口还缺少一首音乐，请检查原游戏并将其加入，使其音乐名称显示为“最崎岖的路”

## 一、候场聊天框能真的打字了

- 症状：候场聊天框里那颗输入框点进去打不出字，只有下面 8 个快捷短语能用。
- 根因：聊天框用的是游戏自带的 IMGUI `GUI.TextField`。这游戏换成新输入系统（`UnityEngine.InputSystem`）之后，IMGUI 输入框收不到键盘事件 —— 选人界面那个搜索框当初就是这么绕过去的（`ArenaUI.OnTextInput(char)` 挂在 `Keyboard.current.onTextInput` 上自己拼字符串）。
- 修法（`Net/NetChat.cs`）：点一下输入框就进入「自己接字符」状态 ——
  - `_typing` / `Typing`：点进输入框为真，`ArenaUI.TextInputFocused()` 第一行 `if (NetChat.Typing) return true;`，打字期间 r / 回车这些快捷键让路；
  - `HookKeys()` 把 `Keyboard.current.onTextInput` 挂到 `OnChar(char)`：过滤 `\n` `\r` `\t` 与控制字符，最长 90 字（`TextMax`），每次输入刷新 `_caretAt`；
  - `TickTyping()`：`backspaceKey.wasPressedThisFrame` 删最后一字，`escapeKey` 退出输入，`enterKey` / `numpadEnterKey` 且非空就 `Send` 并清空；
  - 输入框改成 `GUI.Box(fieldRect, "", UiTheme.Field)` + `GUI.Label` 自绘（空的时候显示「点这里打字」，打字时光标闪烁），右边多一颗「粘贴」（`GUIUtility.systemCopyBuffer` 过一遍 `OneLine`）。
- `Reset()` / 断线 / 收起聊天窗都会把 `_typing` 关掉；顺带删掉已经用不上的 `_refocus` 字段（构建 0 警告）。

## 二、被「扰乱」的人物只能用「闲置」

- 症状：联机战斗中一方被挂上「扰乱」，正常这回合只能闲置，但招式条上别的招照样亮着、照样点得下去，点完两边算出来的结果还不一样。
- 根因（`Mortal.Combat.dll` 的 IL）：游戏判定「这一回合还能不能行动」看的是 `CombatStatController.CanAction`（`CanActionCount.FinalValue >= 0`），`CombatActionController.IsAutoAction()` 就是 `!Stat.CanAction || Stat.CrazyMode != None`；但五个 `CanUseTalkAction / CanUseAttackAction / CanUseWeaponAction / CanUseBlockAction / CanUseUltimateAction` **只看** `Stat.CrazyMode`、`Stat.BlockXxx`、`GetActionCost` 与气力，**不看 CanAction**。所以扰乱把 CanAction 关掉之后，`CanUseXxx` 依然返回 true，`ArenaRuntime.ActionUsable` 也就照样放行。
- 修法：
  - `ArenaRuntime.CanAct(CombatActionController ctl)`：`ctl.Stat == null || ctl.Stat.CanAction`；
  - `ArenaRuntime.ActionUsable` 在 `ctl == null` 之后加 `if (action != CombatActionType.無動作 && !CanAct(ctl)) return false;` —— 不能行动的回合，除「闲置」以外一颗按钮都不亮；
  - `Net/NetBattle.cs` 新增 `SanitizePick(ctl, act, tag)`：先看 `ForcedAction(ctl)`（被限定出招），有值就用游戏指定的那一招；否则 `!ArenaRuntime.ActionUsable` 就换成 `無動作`，日志 `[net] round N … 这一回合用不了（无法行动 / 被禁用 / 被抑制），按「闲置」跳过`；
  - `Exchange` 的手操分支与 `Patches.Patch_ActionPublic`（真正 `m.Action(...)` 之前、`Patch_ActionPublic.Prefix` 签名改 `(CombatManager __instance, ref CombatActionType playerAction)`）都走 `SanitizePick`，不管从招式条还是游戏原版面板点，发出去的都是游戏认可的那一招；
  - `Patches.Patch_ForcedEnemyAction`：对面这一回合 `EnemyAction.IsAutoAction()` 为真时直接按 `AutoAction()` 走，不再用同步来的招把它顶掉（否则两边算不同）。
- 兼容：4.29.2 的「被限定出招只亮一颗」行为不变，本版只是把「整回合不能动」这一层补上。

## 三、战斗音乐补上「最崎岖的路」（key = Battle2）

- 游戏里的曲子是 `Mortal.Core.MusicData` 资产（MonoBehaviour，脚本 pathID 1662），name 是繁体分类名（`戰役_002` 等），真正给 `SoundManager.PlayMusic(string)` 用的 key 存在紧跟名字的 `_key` 字段里。
- 把 `Mortal_Data` 下所有 assets 扫一遍（脚本 `D:\lomcricket\unityscan.py`，报告 `D:\lomcricket\music_list.txt`）共 42 首：`Theme1` / `Legend1-2` / `Victory1-2` / `Danger1-3` / `Quirky1-2` / `Old1` / `Serious1` / `Serious3` / `Intro` / `Hope1` / `Happy1-2`(`Funny1`) / `Battle1-2` / `Combat1-2` / `Normal1-5` / `Warm1-2` / `Dawn1` / `Mystery1` / `GameOver1` / `Hopeless1` / `Cool1` / `Mall1` / `Gloomy1-2` / `Sad1` / `Boss1-4`。
- MOD 的选曲目录（`ArenaData.AddMusicCatalog()`，35 条）与 `AddMusic()` 明确跳过 `GameOver1 / Victory1 / Victory2`，所以**唯一漏掉的就是 `戰役_002` = `Battle2`**（在 `sharedassets5.assets`）。
- 修法：`AddMusicCatalog()` 里 `AddCatalog("Battle1", "黄沙起云飞扬");` 之后补 `AddCatalog("Battle2", "最崎岖的路");`，`MusicDisplayNames` 同步补 `["Battle2"] = "最崎岖的路",`。现在「战斗音乐」窗口里能选到它，进战斗也真的会播。
- 备注：中文「最崎岖的路」在原游戏里只是一句剧情台词（`Story/D_8_2_6_7_089`），并不是这首曲子的官方显示名；显示名由 MOD 的目录决定，按用户要求写成「最崎岖的路」。

## 四、协议与兼容

- `NetProto.Version` 仍为 2，没有新增消息号；本版只改招式判定、聊天输入方式、曲目表。
- 两边都要升到 4.29.3（聊天打字与「扰乱」锁招都在本机侧，但招式条提示与日志要对得上）。

## 五、验证

- 构建：`"C:/Program Files/dotnet/dotnet.exe" build -c Release -t:Rebuild`（workdir `D:/lomcricket/mod/CricketArena`）0 警告 0 错误。
- 测试：`bash run_tests.sh`（workdir `lom_cricket_mod`）engine 4/8/16 `failures=0` + ALL OK；conditions 九组 ALL OK；net `SESSION OK` / `ALL OK`。
- 产物：DLL 1157120 字节 `d7778919…38b296e5`（`strings -el | grep -c "4\.29\.3"` = 8、`4.29.2` = 0），三处同哈希（`dist` / `release\CricketArena` / 游戏 `BepInEx\plugins\CricketArena`）；README.txt 四处同哈希；开发包 11 项，`rollback\CricketArena.dll` 仍是 4.23.95（1071104 字节）。

---
# v4.29.2 开发版（连战存档位 + 被限定出招的人物会还手 + 联机招式条不再放出被禁的招）

发布：2026-12-08（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.29.2.zip`（1065211 字节，SHA256 `cbb9119cef02ea839771af8991e982e757ad85d2ddff480c3cbac222ccb5ef9f`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1155584 字节，SHA256 `817fec09be62a4f7e998f931dfab9aca8cf5e9133ca1133176b449cb1695988a`）
- README.txt：212287 字节，SHA256 `7178b12595fd79da87e98eaf6dd9991daa718ada479e61c0381e2ed3b7eba408`（四处一致，首行「电子斗蛐蛐（活侠传 Mod）v4.29.2 开发版（2026-12-08，连战能存整队、被限定出招的人物会自动还手、联机招式条不再放出被禁的招；正式稳定版仍是 4.23.95）」）
- 回退目标 = 4.23.95（未变）：`release/rollback/CricketArena.dll`（1071104 字节，`55FB29A6…98D02347E`），`rollback.ps1` 未动

## 需求原文（用户）

> 修复选人界面的存档位对连战模式无效的问题；修复原游戏更新后人物"申屠龙"自动出招不会进攻的问题；修复远程联机当一方人物被限定出招，例如人物处于愤怒状态，正常来说只能使用捅人指令，但仍然能通过招式条使出其他招式的问题

## 一、存档位对连战模式无效

### 根因

`ArenaUI.Live.DrawSlotTab(Rect win)` 只认「预览的那一位」——`存左` 走 `ArenaData.SaveSlot(i, ArenaRuntime.LeftBuild)`、`读左` 走 `ArenaRuntime.LeftBuild = ArenaData.LoadSlot(i)`，右边同理。而连战名单是另一套数据结构：`ArenaRuntime.ChainLeft` / `ChainRight`（`List<FighterBuild>`），联机时序列化用的是 `NetBattle.QueueText()`（读 `ChainLeft`）。所以在连战模式下按存档位，读写都只动了那一个预览人物，名单一个人没换。

### 修法

- 新增整队存档位（`ArenaData.Slots.cs`）：`private static readonly List<string>[] SquadLines = new List<string>[SlotCount];`、`SquadSlotsPath = Path.Combine(Plugin.DataDir, "squad_slots.txt")`、`private const char SquadSep = '\u0001';`。
- `HasSquadSlot(int)` / `SquadSlotCount(int)` / `LoadSquadSlot(int)`（逐行 `BuildFromLine`）/ `SaveSquadSlot(int, List<FighterBuild>)`（逐人 `BuildToLine`，空队返回 false，写盘失败回滚）/ `ClearSquadSlot(int)` / `SquadSlotSummary(int)`（「整队 N 人：甲 / 乙 …」，最多 4 个名字）。
- 文件格式：`#v=1` 头 + 12 行（`SlotCount`），一行一个槽，行内按 `SquadSep` 分隔每个人物的 build 行；空行占槽；`LoadSquadSlots()` 读失败就 `_squadWriteBlocked = true`，之后不写盘（和单人存档位同一套保守策略）。
- 面板（`ArenaUI.Live.cs`）：新增 `DrawChainSlotTab(Rect win)`，`DrawSlotTab` 开头 `if (ArenaRuntime.ChainMode) { DrawChainSlotTab(win); return; }`。每行「槽 N」+ `ArenaData.SquadSlotSummary(i)` + 五颗按钮：`存我队` / `存右队`（联机时 `GUI.enabled = false`）/ `读我队` / `读右队`（联机时置灰）/ `清空`。读回来写 `ArenaRuntime.ChainLeft` / `ChainRight` 后调 `OnChainQueueChanged()` + `MarkDirty()`，联机时下一次候场同步自然报给对面。
- 整队存档位与单人存档位分文件存（`squad_slots.txt` / `slots.txt`），互不影响，老存档不用迁移。

## 二、申屠龙这类「被限定出招」的人物自动出招不进攻

### 根因

原版 `CombatManager.GetEnemyAction` 的先手是 `IsAutoAction() ? AutoAction() : GetActionByStat()`：人物被「锁定指令」时（`CombatStat.CanAction` 为假，或 `Stat.CrazyMode != CombatCrazyMode.None`）由 `AutoAction()` 给出唯一合法动作。MOD 的自动出招 `ArenaRuntime.AutoPick()` 只调了 `m.PlayerAction.GetActionByStat()`，而五个 `CanUseXxxAction()` 都先看 `Stat.CrazyMode`（`Attack=1` / `AttackWeapon=2` / `Weapon=3` / `Block=4` / `Talk=5` / `Ultimate=6`），不匹配的招全被 `GetActionByStat` 过滤掉，最后落成 `CombatActionType.無動作` —— 看上去就是「一直不还手」。

### 修法

- `ArenaRuntime.AutoPick()`：`bool forced = false; CombatActionResult result = null; try { forced = m.PlayerAction.IsAutoAction(); } catch { } if (forced) { try { result = m.PlayerAction.AutoAction(); } catch { } if (result != null) Plugin.Log.LogInfo("[arena] forced action " + result.Action + "（这一回合人物被限定出招）"); } else result = m.PlayerAction.GetActionByStat();`。
- 被限定出招时不再二次改写：绝招兜底 `if (!forced && m.PlayerAction.CanUseUltimateAction())`，`RebalanceStockAction(...)`、`ApplyRules(..., "L")`、瑞笙连備揍换招都加 `!forced` 前置。
- 敌方侧：`Patches.Patch_EnemyBlockDiversify.Postfix` 在空值 guard 之后 `try { if (__instance.EnemyAction.IsAutoAction()) return; } catch { }`，原版给出的唯一合法动作不再被换招规则改掉。

## 三、联机时被限定出招仍能出别的招

### 根因

`Net/NetPickUI.PickBtn` 的可用性以前只看 `CanUseXxxAction()`，而 `NetBattle.Exchange` 拿到玩家点的 `_pick` 后直接 `own.Action = _pick;` 发出去 —— 两个环节都没有问「这一回合游戏允不允许这一招」。于是愤怒（只能捅人）之类的状态下，玩家还能从招式条点出暗器 / 绝招，甚至从游戏原版面板点，两边按不同动作各结算一次。

### 修法

- `NetPickUI`：新增 `bool forced` / `CombatActionType forcedAct`（`p.IsAutoAction()` → `p.AutoAction().Action`）与 `System.Func<CombatActionType, bool> canUse = act => { if (p == null) return false; if (forced) return act == forcedAct; return ArenaRuntime.ActionUsable(p, act); };`；`anyUsable` 与五颗按钮全部改用它（「闲置」那颗仍是 `!picked`）；提示分三分支（被限定时写明「这一回合被限定出招：只能用 X」）。
- `NetBattle.ForcedAction(CombatActionController ctl)`：`IsAutoAction()` 为真就返回 `AutoAction().Action`，否则 `null`。
- `Exchange`：`own.Action = _pick;` 之后复核 —— 有 `ForcedAction` 且与 `own.Action` 不一致，换回游戏那一招并 `LogWarning("[net] round " + round + " 人物被限定出招，把 " + own.Action + " 换成 " + forcedAct.Value)`；没有被限定但 `!ArenaRuntime.ActionUsable(m.PlayerAction, own.Action)`（被禁用 / 被抑制）则换成 `CombatActionType.無動作` 并警告。

## 四、协议与兼容

- `NetProto.Version` 仍为 2，没有新增消息号；本次只改本地判定，老版本对端照旧能连。
- 两边都要升到 v4.29.2：招式条的可点状态与提交前复核都在本地做，版本不一致时对端仍可能点出被禁的招。
- 存档位新增 `squad_slots.txt`，与 `slots.txt` 并列存在插件目录，删掉就是清空整队存档位。

## 五、验证

- 构建：`dotnet build -c Release -t:Rebuild`（workdir `D:\lomcricket\mod\CricketArena`）**0 警告 0 错误**。
- 四套测试：`bash run_tests.sh`（workdir `lom_cricket_mod`）—— engine 4/8/16 `failures=0` + `ALL OK`；conditions 九组 `ALL OK`；net 171 行 `SESSION OK` / `ALL OK`。
- 新增断言（`tests/net/SessionTest.cs` 的 `ForcedFlow()`，日志 /tmp/net292.log:115-118 全 OK）：`限定出招：没被限定时不拦` / `限定出招：拿到唯一允许的那一招` / `限定出招：整回合不能动时是「闲置」` / `限定出招：解除之后又放开了`。
- 既有断言全绿：连战 6 条、手操、闲置、重连 7 条。
- 产物：DLL 1155584 字节 `817fec09…b1695988a`（dist / release\CricketArena / 游戏插件目录三处同哈希）；README.txt 212287 字节 `7178b125…7eba408`（四处同哈希）；开发包 `CricketArena_4.29.2.zip` 1065211 字节 `cbb9119c…ccb5ef9f`，11 项。

---

# v4.29.1 开发版（锦标赛：开「决赛三局两胜」后不再卡在某两支队伍上）

发布：2026-12-08（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.29.1.zip`（1062722 字节，SHA256 `63605500d42ecf6ad39bbc46cad96436f099882137c4ed97a5a54e601f982c3b`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1149952 字节，SHA256 `ac0eb6ba0ef04443255a3d8c4a6897b6961b86f30cfd7e93481e8fa53a02f295`）
- README.txt：210083 字节，SHA256 `bc22ef654d67c1780e35571253607acb23481fea67ac6262e8daefc91f5e3c2b`（四处一致，首行「电子斗蛐蛐（活侠传 Mod）v4.29.1 开发版（2026-12-08，修锦标赛开「决赛三局两胜」后卡在某两支队伍上打不完；正式稳定版仍是 4.23.95）」）
- 回退目标 = 4.23.95（未变）：`release/rollback/CricketArena.dll`（1071104 字节，`55FB29A6…98D02347E`），`rollback.ps1` 未动

## 需求原文（用户）

> 修复在锦标赛模式开启决赛三局两胜玩法，锦标赛对局会卡在某两支队伍的对战，无法进行下去的问题

## 一、实机日志里的症状

- 4 队小队赛（双败），决赛 06 vs 08：第 1 局 `battle finished, left won=False` → `[tour] squad bo3 0:1 — 重开本场 06 vs 08`；第 2 局 `left won=True` → `[tour] squad bo3 1:1 — 重开本场 06 vs 08`。
- 第 3 局只有 `[tour] squad preview 06(4) vs 08(4)` + 场景加载日志（`[arena] catalog` / `[arena] music -> Boss2`），既没有 `[tour] squad start` 也没有 `[arena] start series target=…`（`RequestStart()` 必打这一条）→ 开战按钮的点击根本没进 `RequestStart()`；随后 1 秒内玩家离场，全程 0 条 Exception。
- 也就是说：配置界面停在「开战」上，玩家等不下去退出了 —— 赛事就停在这两支队伍。

## 二、三个根因

1. **比分只靠 `TMatchStarted` 记**：`ResumeTournamentWithCurrentBuilds()`（`ArenaRuntime.Tournament.cs:639`）里有 `TMatchStarted = false;`，`ChangeBuild()` 也会清掉这一场的运行状态；`BeginTournamentMatch()` 见 `!TMatchStarted` 就把 `TMatchLeftWins` / `TMatchRightWins` 清零。于是「三局两胜打到 1:1 → 换配置 / 继续锦标赛 → 从 0:0 重来」，同一对队伍永远打不完。
2. **看门狗不介入**：`TickTournamentWatchdog()` 旧判据 `if (!TournamentActive || TPending || TMatchStarted || SquadMatchActive) return;`。三局两胜重打时 `TMatchStarted` 恒 true，卡在配置界面也不会被救。
3. **名单变空 + 认领不到结果**：`FinishSquadMatch` / `TrySquadBo3` 会 `ChainLeft.Clear(); ChainRight.Clear();`，`ChangeBuild()` 还 `SquadMatchActive = false;`。名单空了再点「开战」，`ArenaUI` 只走 `ChainMode && ChainLeft.Count > 0` 之外那一支，提示「连战：请先为左右两侧各选择至少 1 人」；`SquadMatchActive` 被清掉后，这一场打完 `TrySquadBo3` 与 `FinishSquadMatch` 都不走，结果没人上报。

## 三、修法

- 新增 `public static bool TMatchSeries;`（`ArenaRuntime.cs`，紧跟 `TMatchStarted`）：专记「这一场还没分出胜负」。`BeginTournamentMatch` 里两处比分清零改判 `!TMatchSeries`，并在开头 `if (TournamentBoTarget() > 1) TMatchSeries = true;`；`TrySquadBo3` 记分前置 true、到 `tneed` 时置 false；单挑三局两胜分支（`ArenaRuntime.cs:4798`）、`ReportTournamentResult`、`CancelTournament`、`ExitTournament` 在分出胜负时清 false。
- `ResumeTournamentWithCurrentBuilds` 改成 `if (!TMatchSeries) TMatchStarted = false;` —— 多局制比赛途中不再丢比分。
- 看门狗重写：`Phase == Configuring` 且 `seriesMid`（有对阵 + `TMatchSeries` 或 `TMatchStarted` + 已有一方得分）时，空闲 30 秒 `StartCurrentGame()` 兜底开这一局；`Finished` 分支维持原 6 秒续场。
- 新增 `StartCurrentGame()`（按当前状态把这一局真正开打：不在配置界面或没有配置 → `BeginTournamentMatch()`；连战队列空 → 重装；否则 `BeginChain()` + `RequestStart()`）、`RestartCurrentMatch()`（手动重开本场、比分保留）、`SeriesHint()`（「决赛三局两胜：第 N 局（目前 N : M）」）。
- `RequestStart()`：小队预览分支发现名单为空 → `BeginTournamentMatch()` 重装再让玩家点；并加诊断日志 `[tour] start request: phase=… squadPreview=… chainMode=… pending=… started=… series=… score=N:M`。
- `ChangeBuild()`：锦标赛小队赛进行中不再清 `SquadMatchActive`（`if (!(TournamentActive && SquadMatchActive)) SquadMatchActive = false;`），否则这一场打完没人认领。
- `ArenaUI` 遮罩黑屏多画一行 `SeriesHint()`，加载慢的时候也知道打到第几局。

## 四、验证

- 构建 `dotnet build -c Release -t:Rebuild`（`D:\lomcricket\mod\CricketArena`）：0 警告 0 错误。
- `bash run_tests.sh`：engine 4/8/16 `failures=0` + ALL OK；conditions 九组 ALL OK；net `SESSION OK` / `ALL OK`。
- 产物：DLL 1149952 字节 `ac0eb6ba0ef04443255a3d8c4a6897b6961b86f30cfd7e93481e8fa53a02f295`（dist / release / 游戏插件目录三处一致，`strings -el | grep -c 4.29.1` = 8、`4.29.0` = 0）。

---

# v4.29.0 开发版（联机掉线自动重连 + 联机战绩 + 启动自检游戏更新后的接口）

发布：2026-12-08（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.29.0.zip`（1061325 字节，SHA256 `ab5e0b9931011fb14ce5635dece243ccd7f294d63e306d18503992422e51f873`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1148416 字节，SHA256 `0f18c006c6b3566b84e65cf558650c135f269b19b1a6beeee70fdb542343cbf8`）
- README.txt：208296 字节，SHA256 `9f273e46f55d0d968f405be4fb5e72e23fa7f479b643752571eb8889c3d3fd76`（四处一致，首行「电子斗蛐蛐（活侠传 Mod）v4.29.0 开发版（2026-12-08，联机掉线能自动重连、候场显示联机战绩、启动时自检游戏更新后的接口；正式稳定版仍是 4.23.95）」）
- 回退目标 = 4.23.95（未变）：`release/rollback/CricketArena.dll`（1071104 字节，`55FB29A6…98D02347E`），`rollback.ps1` 未动

## 需求原文（用户）

> 原游戏更新了，检查与本MOD之间是否会产生bug，思考远程联机还能增加什么功能，将其完善

（同一条需求里「连战开关同步」与「战斗场景」两项已在 4.28.2 交付、「闲置 / 面板排版 / 聊天框」三项已在 4.28.3 与 4.28.4 交付。）

## 一、游戏更新兼容性排查（2026-12-08 13:37）

- 事实：`Mortal_Data/Managed/Mortal.Combat.dll`（629760 字节）、`Mortal.Core.dll`（389120）、`Mortal.Story.dll`（118784）都在 2026-12-08 13:37 被改写，其余 dll 仍是 2026-11-22 17:04；游戏版本 `release_1.0.6001.3`（Steam buildid 27203622）。
- 编译期：`dotnet build -c Release -t:Rebuild` 0 警告 0 错误 —— csproj 直接引用游戏 `Managed` 目录里的程序集，说明 MOD 用到的公开 API 全部还在。
- 运行时：`BepInEx/LogOutput.log`（507 行）里 `Loading [电子斗蛐蛐 4.28.4]`、`[compat] silenced Mortal.Core.GameStat.RaiseValueChangedEvent`、`loaded 79 custom builds` 都正常，整份日志没有因游戏更新引起的 Exception / MissingMethod / MissingField，还跑完一场 5 回合的本地竞技场对局（`[arena] entered combat scene`、rematch）。
- 反射成员：Mono.Cecil 静态读元数据（`D:\lomcricket\checkcompat3.ps1`）核对 34 个反射字段、39 个方法/补丁目标，全部存在。
- 结论：三类依赖（编译期 API、反射字段、Harmony 补丁目标）在新版游戏里都对得上；剩下的风险只有「游戏改了战斗节奏 / 结算语义」这类行为差异，只能靠联机实机验证。

## 二、启动自检落到代码里（GameCompat.cs）

- 新文件 `GameCompat.cs`（`internal static class GameCompat`）：`FieldTable` 34 条、`MethodTable` 39 条，格式 `"类型|成员"`；`Run()` 在 `Plugin.Awake` 的 `_harmony.PatchAll(...)` 之后调用。
- `FindType` 先 `AccessTools.TypeByName(name)`，查不到再把简单类名在 `AppDomain.CurrentDomain.GetAssemblies()` 里找一遍，结果进 `Dictionary<string, Type>` 缓存（避免每次启动几百次类型查找）。
- 全部命中：`[compat] 游戏成员检查：字段 34/34、方法 39/39（游戏程序集 <版本>）`（Info）。
- 有缺失：`LogWarning` 一条列出缺哪个，例如 `[compat] 游戏成员检查：字段 33/34、方法 39/39；缺：CombatManager._enemyActionResult（游戏更新后，用到这些成员的功能可能失效，其余功能不受影响）`。
- 为什么不停用：这些字段只在联机结算 / 竞技场读数值时用，缺一个就整档停用太狠；关键方法缺失仍由 `Plugin.SelfCheck()`（`Need(类型, 方法)` 9 项）走原来的 `LogError` + 停用。

## 三、联机战绩（Net/NetRecord.cs）

- 新文件 `Net/NetRecord.cs`：`Wins` / `Losses` / `Streak`（>0 连胜、<0 连败）/ `Last`；`EnsureLoaded()` 首次读、`Record(iWon, peerName, myName)` 记一笔并 `Save()`，`Summary` 给「联机 N 胜 M 负（K 连胜中）」、`Short` 给「N胜M负」。
- 存盘：插件目录 `net_record.txt`（`wins=` / `losses=` / `streak=` / `last=` 四行，`Encoding.UTF8`）；读写异常只 `LogWarning`，不影响对局。
- 打点：`NetBattle.HostFinish(bool leftWon)` 里 `HostEnded = true; HostWon = leftWon;` 之后 `NetRecord.Record(leftWon, PeerName, MyName)`；`NetBattle.OnPeerEnd(bool hostWon)` 里 `NetRecord.Record(!hostWon, …)`（客端左＝自己）。`HostEnded` 保证一场只记一次，连战的每一场各算一场。
- 显示：`NetUI.DrawNetPanel` 状态行 `状态：房主・Lobby・延迟 12ms` 后面再追加 `・联机 3胜1负`（打过至少一场才出现）；面板开头 `NetRecord.EnsureLoaded()`。

## 四、断线自动重连（NetSession）

- `NetState` 末尾加 `Reconnecting`；新增私有字段 `_joinHost` / `_joinPort` / `_retries` / `_retryAt`。
- `Stop()` 拆两半：`ResetLink()`（关 `Link`、清 `PeerName` / `PeerBuild` / 出招等待 / `Rtt`、`NetBattle.Reset()`、`NetChat.Reset()`）与 `Stop()`（`ResetLink()` + 释放 `Listener` / `Discovery` + `Role = None` + `State = Off` + 清房间码，并把重连计数清掉）。
- `StartJoin(host, port, name)` 保留「先 `Stop()` 再连」，真正建连接的部分抽成 `BeginJoin(host, port, name)`（记 `_joinHost` / `_joinPort`、`_retries = 3`）；重连时直接调 `BeginJoin`，不会把自己取消。
- `OnLinkLost(why)` 取代 `Tick()` 里三处 `Stop()`（`!Link.Alive`、握手超时、30 秒无入站）：
  - 房主 + 候场（`Lobby` / `Handshaking`）+ 监听还在 → `ResetLink()`、`State = Listening`、状态写「…；房间还开着（房间码 XXXX），等对面重连…」，房间码不变。
  - 客端 + 候场 + 还有次数 + 记得地址 → `State = Reconnecting`、`_retryAt = now + 2f`、状态写「…；2 秒后自动重连（还剩 N 次）」。
  - 其它（打到一半断的、房主没监听、次数用完）→ 照旧 `Stop()`。
- `TickReconnect()`：到点就 `_retries--` 并 `BeginJoin`；失败且还有次数则 2 秒后再排一次，否则把 `LastError` 留住再 `Stop()`。
- 连上后（进入 `Lobby` 的两处）`_retries = 3; _retryAt = -1f;`，重连成功次数复原。
- 协议不变：`NetProto.Version` 仍 2，没有新消息号，重连就是重新握手（`MsgHello` / `MsgHelloAck`）。

## 五、验证

- 构建 `"C:/Program Files/dotnet/dotnet.exe" build -c Release -t:Rebuild`（workdir `D:/lomcricket/mod/CricketArena`）：0 警告 0 错误。
- `bash run_tests.sh`（workdir 工作区 `lom_cricket_mod`）：engine 4/8/16 `failures=0` + ALL OK；conditions 九组 ALL OK；net `SESSION OK` / `ALL OK`。
- 新增 `tests/net/SessionTest.cs` 的 `ReconnectFlow()`（`Run()` 里排在 `ClientFlow` 之后）：真 TcpListener 扮演房主，握手进 `Lobby` → `peer1.Link.Close()` 掐线 → 断言进 `Reconnecting` → 2 秒后又连上 → 再握手 → 回 `Lobby`；7 条断言全 OK。
- `tests/net/NetTest.csproj` 加 `$(LomSrc)\Net\NetRecord.cs`；`tests/net/Stubs.cs` 的 `Plugin.Version = "4.29.0"` 并补 `public const string DataDir = ""`（测试里不落盘）。
- 战绩顺带在 `ClientFlow` 里验证到：`[net] record 联机战绩 0 胜 1 负（1 连败中） last=2026-12-08 13:58　客人乙 vs 房主甲　负`。
# v4.28.4 开发版（樱花映射说明讲清楚 + 候场聊天框不再压面板、不再点穿）

发布：2026-12-07（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.28.4.zip`（1056828 字节，SHA256 `dcd3c9370e60d031dcc6ebf13c6a2fe8db3da1963e2c3cd647122f647277a1a0`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1137664 字节，SHA256 `b9fa80b0cac0f30f681cecd84ccac2fe45dd30296ec2d47a985e51625f119090`）
- README.txt：206402 字节，SHA256 `be46b50dc87ad74081e2e075073c382c07e9f034d2bfa3a55f948d142bb71b57`（四处一致，首行「电子斗蛐蛐（活侠传 Mod）v4.28.4 开发版（2026-12-07，樱花映射说明不再含糊、候场聊天框不再压面板也不再点穿；正式稳定版仍是 4.23.95）」）
- 回退目标 = 4.23.95（未变）：`release/rollback/CricketArena.dll`（1071104 字节，`55FB29A6…98D02347E`），`rollback.ps1` 未动

## 需求原文（用户）

> 如图所示，每一个房主的本地地址和端口应该是不同的吧？文字的显示是否会让人产生歧义？；修复更新后可能存在的bug，尤其是远程联机功能

## 一、樱花映射说明的歧义

旧文案是一句：「本地地址 127.0.0.1，本地端口 = 上面开房的端口（默认 47778）」，看起来像「本地地址 / 端口」是每人不同的东西，也没说清哪些值是账号相关的。现在拆成四条写：

- 本地地址固定填 `127.0.0.1`：本机回环地址，哪个房主都一样；明确写「别填 192.168 开头的局域网地址，也别填节点域名」。
- 本地端口填你自己「开房」用的那颗：默认 47778，换过就填换过的。面板这句改成动态显示（`ParsePort(_netPort, NetProto.DefaultPort)`），不再写死 47778。
- 日志里那串「节点域名:端口」是樱花按你的账号和节点分的，每个房主都不一样，发给对方的就是你自己这串；换节点 / 重开隧道会变。
- 排版：说明从 3 行扩到 4 行，用 `UiTheme.SmallWrap.CalcHeight` 实测高度（`sakH`）撑开；「映射地址」「② 客人」各行改由 `pubTop = win.y + 124f + sakH + 8f` 往下推（原来是写死的 206 / 240 / 282 / 312 / 352），窗口矮也不会叠字。教程里的「房主④ / 房主⑤」也同步改了这两句。

## 二、候场聊天框压面板 / 点穿

4.28.3 的聊天框是 `ArenaUI.OnGUI` 里 `DrawConfig(vw, vh);` 之后直接画的，而 `DrawConfig` 遇到模态面板会提前 return（联机、换人、规则、界面、存档位、方案、锦标赛…），于是聊天框浮在它们上面；更麻烦的是 IMGUI 按绘制顺序处理事件，聊天框后画，点它同时也会点中背后那一行（技能 / 词条 / 底栏按钮）。

- `ArenaUI.cs` 新增 `internal static bool UiModalOpen`：汇总 `_netPanel / _radarOpen / _pickerSide / _musicPicker / _scenePicker / _tournamentSetup / _uiPanel / _rulesPanel / _statsPanel / _presetWindow / _matchupWindow / _matchReportOpen / _wheelOpen / _lotOpen / _honorPanel / _playPanel / _queueTarget / _saveNameFor`，任何面板开着就为 true。
- `NetChat.DrawChat` 开头遇到 `ArenaOverlay.UiModalOpen` 直接 `_hasRect = false; return;`，聊天框（和收起后的那颗按钮）都不画。
- `NetChat` 每帧把画出来的矩形记到 `_lastRect`（展开时是整个窗，收起时是那颗按钮）；新增 `internal static bool CapturesMouse(float vw, float vh)` 判断鼠标是否压在它上面。
- `DrawConfig` 里改成 `GUI.enabled = !modalOpen && !modalSwallow && !NetChat.CapturesMouse(vw, vh);` —— 压住聊天框时背后控件全部禁用，点哪都不会误触。

## 三、发不出去的提示

`NetChat.Send` 以前在 `NetSession.SendChat` 返回 false 时直接 return，输入的字留在框里但没有任何提示。现在写 `ArenaRuntime.ConfigStatus = 「还没连上（或对面已经走了），这句没发出去」`，一眼能看出没发出去。

## 四、兼容与产物

- `NetProto.Version` 仍是 2，没有新增消息号（聊天继续用早就留着的 `MsgChat = 11`）；老版本对端收到会静默忽略，不影响握手与开局。
- 开发包 `CricketArena_4.28.4.zip`（1056828 字节 `dcd3c9370e60d031dcc6ebf13c6a2fe8db3da1963e2c3cd647122f647277a1a0`，11 项；`CricketArena\CricketArena.dll` 1137664、`CricketArena\README.txt` 206402、`rollback\CricketArena.dll` 1071104 = 4.23.95、5 个脚本 + 3 个 bat）。
- DLL 三处同哈希：`D:\lomcricket\dist\CricketArena\CricketArena.dll`、`D:\lomcricket\release\CricketArena\CricketArena.dll`、游戏 `BepInEx\plugins\CricketArena\CricketArena.dll`（`strings -el` 里 4.28.4 出现 8 次）。

## 五、验证

- `dotnet build -c Release -t:Rebuild`（workdir `D:/lomcricket/mod/CricketArena`）：0 警告 0 错误。
- `bash run_tests.sh`（workdir 工作区 lom_cricket_mod）：engine 4/8/16 `failures=0` + ALL OK；conditions 九组 ALL OK；net `SESSION OK` / `ALL OK`。
# v4.28.3 开发版（联机：招式条「闲置」按原版走 + 面板排版不再压字 + 候场加了简易聊天框）

发布：2026-12-07（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.28.3.zip`（1055950 字节，SHA256 `999501fb9a6f93536a387889d41b82d86959f8b8ae6e1e711d5c88da1400ed40`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1137152 字节，SHA256 `ed31ee9a3835cf07d3b6a858f224c4ceb95c71c1285a1253903a38ce91ebbd2d`）
- README.txt：205051 字节，SHA256 `08efb3e30c5187a822fad81d8269fd5be77e9d7005d02022c0158cc8e7647ef6`（四处一致，首行「电子斗蛐蛐（活侠传 Mod）v4.28.3 开发版（2026-12-07，联机招式条「闲置」不再乱结算、面板排版不再压字、候场加了简易聊天框；正式稳定版仍是 4.23.95）」）
- 回退目标 = 4.23.95（未变）：`release/rollback/CricketArena.dll`（1071104 字节，`55FB29A6…98D02347E`），`rollback.ps1` 未动

## 需求原文（用户）

> 检查远程联机招式条的闲置指令能不能在战斗场景正常运行；如图所示，调整联机窗口的文字排版；在远程联机的选人界面增加一个简易聊天框，附有“先暂停”等等短语

## 一、招式条「闲置」在战斗里能不能正常运行

- **核实结论**：手动点「闲置」一直可用 —— 招式条第 6 颗按钮 `PickBtn(..., CombatActionType.無動作, "闲置", !picked)` → `NetBattle.LocalPick` → `Exchange` 手操段 `own.Action = _pick` → `ArenaRuntime.AutoPick` 里 `var act = result.Action;`（ArenaRuntime.cs:3189）→ `NetBattle.ArmSubmit(); m.Action(act)`；游戏 `CombatManager.Action` 对 `無動作` 照常 `StartCoroutine(StartAction(...))`，`CheckActionResult` 置 `IsSuccess=false`，`ActionRoundHandle` 给补 15 气力，动作名回退 `"CombatAction/idle"`，两边都闲置就两边各回 15 气力。
- **真出问题的地方**：`NetBattle.Exchange` 里「一方这回合一个按钮都点不了」的兜底分支，原本沿用 AutoPick 的建议招（例如暗器）继续，等于让游戏按一个根本用不出来的招去结算（动画 / 骰子 / 血量都照那个招算），战斗画面就错了。现改成 `own.Action = CombatActionType.無動作;` 并打 `[net] round N 本方无法行动，按「闲置」跳过`，对面照样收到这一包（不会干等一分钟）。

## 二、联机面板右列重排（不再压字、不再切半行）

- **根因**：旧公式 `joinTop = contentBottom - 66f - joinHintH` 比实际占位少了 40 多像素，底部提示压到页脚；房间码行 `codeTop = joinTop - 44f` 加右边 `new Rect(rx + 312f, codeTop + 2f, rw - 316f, 26f)` 的「同一个路由器下用这个最省事」在 809×667 这种矮窗口里被切掉。
- **新布局（自底向上排）**：`float hintTop = contentBottom - joinHintH;` → `float joinTop = hintTop - 38f;`（手输地址 30 高 + 8 间距）→ `float joinLabelTop = joinTop - 26f;` → `float codeTop = joinLabelTop - 40f;`（房间码 30 高 + 10 间距）；房间列表 `var area = new Rect(rx, areaTop, rw, Mathf.Max(60f, codeTop - 12f - areaTop));`。房间码 label / 输入框 / 按钮分别 `new Rect(rx, codeTop + 3f, 70f, 24f)`、`new Rect(rx + 72f, codeTop, 90f, 30f)`、`new Rect(rx + 170f, codeTop, 132f, 30f)`；手输地址 label 用 `joinLabelTop`、输入框 `new Rect(rx, joinTop, rw - 150f, 30f)`、按钮 `new Rect(rx + rw - 142f, joinTop, 142f, 30f)`、提示 `new Rect(rx, hintTop, rw, joinHintH)`。被切的那行整行删掉。

## 三、候场简易聊天框（新功能）

- 新文件 `Net/NetChat.cs`（174 行）：`NetChat.DrawChat(vw, vh)` 由 `ArenaUI` 的 `case ArenaPhase.Configuring:` 在 `DrawConfig(vw, vh);` 之后调用。没连上就什么都不画；不在候场（进战斗 / 结算）也不画。
- 收起态是右下角一颗「联机聊天」按钮；展开是 372×252 的小窗（`Mathf.Min(372f, vw - 40f)`），默认在右下 `(vw - w - 24, vh - h - 96)`，按住 34 像素高的标题条可拖（`MouseDown` 记 `_grab = ev.mousePosition - 位置`、`MouseDrag` 跟手 + `Mathf.Clamp` 夹在窗口内、`MouseUp` 收尾，都 `ev.Use()`），右上「收起」。
- 消息区只显示最后 5 行（`ShowLines = 5`、`listH = ShowLines * 19f + 4f`，`GUI.BeginScrollView` 自动滚到底），自己的发言用 `GUI.contentColor = new Color(0.70f, 0.50f, 0.16f, 1f)` 区分；最多留 60 行（`MaxLines = 60`），断线 / 关房 `NetSession.Stop()` 里 `NetChat.Reset()` 清空。
- 输入框 `GUI.SetNextControlName("netChatField")`，`EventType.KeyDown` 且 Return / KeypadEnter 且焦点在这个框时发送并 `Event.current.Use()`，发完重新 `GUI.FocusControl("netChatField")`。快捷短语 4 列 × 2 行：先暂停 / 等我一下 / 马上开始 / 换个人物 / 开打吧 / 打得漂亮 / 还差一点 / GG，点一下直接发。

## 四、协议与兼容

- 复用 `NetProto.MsgChat = 11`（本来就在协议表里，一直没用过）：`NetSession.SendChat(text)` 发 `w.Str(MyName ?? ""); w.Str(text); Link.Send(NetProto.MsgChat, w);`，`Handle` 里 `case NetProto.MsgChat:` 收 `who` / `chat` 交给 `NetChat.OnReceive` 并打 `[net] chat from 名字: 内容`。
- `NetProto.Version` 仍是 2，没有新消息号：老版本对端 `Handle` 没有 `default:` 分支，收到会静默丢掉，聊天不通不影响开战与回合同步。

## 五、验证

- 构建 `"C:/Program Files/dotnet/dotnet.exe" build -c Release -t:Rebuild`（workdir `D:/lomcricket/mod/CricketArena`）：0 个警告 0 个错误。
- `bash run_tests.sh`（workdir `C:/Users/86136/Documents/deepseek-harness/default-workspace/lom_cricket_mod`）：engine size 4 / 8 / 16 `done, failures=0` + ALL OK；conditions 九组 ALL OK；net 全 OK —— 含 `[net] round 2 本方无法行动，按「闲置」跳过`、`[net] round 2 sync ok action=無動作 peer=劍`、`OK 无法行动：按「闲置」跳过（不死等）`、`[net] chat from 侠客: 先暂停`、`OK 聊天：对面发来的一句收到了`、`OK 聊天：自己这句也发出去了`，结论 `SESSION OK` / `ALL OK`。
# v4.28.2 开发版（联机：修战斗场景错乱 —— 一回合不再出两次招 + 房主开连战客人自动跟着开）

发布：2026-12-07（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.28.2.zip`（1053819 字节，SHA256 `6905342ef47b17d60d4bd86571f4df66e1d4b76b40e97fdb5769cdf5cda75934`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1134080 字节，SHA256 `afea5de8ad4c364cead5e02ea5fe27318ed4f50bf677e87243c223f2efc843f6`）
- README.txt：203294 字节，SHA256 `9c5c07ed16f7d0995bbf1937eeb0b720468c2fb412fd134cbbd409b7d2544053`（四处一致，首行「电子斗蛐蛐（活侠传 Mod）v4.28.2 开发版（2026-12-07，修联机战斗场景错乱（一回合提交两次），房主开连战客人自动跟着开；正式稳定版仍是 4.23.95）」）
- 回退目标 = 4.23.95（未变）：`release/rollback/CricketArena.dll`（1071104 字节，`55FB29A6…98D02347E`），`rollback.ps1` 未动

## 需求原文（用户）

> 在本MOD4.26.8版本远程联机的战斗场景可以正常运行，目前版本却不行，请检查原因并修复；当远程联机房主开启连战模式时，让客人方也自动开启连战模式

## 一、症状：联机战斗场景错乱

实机日志（`D:\SteamLibrary\steamapps\common\LegendOfMortal\BepInEx\LogOutput.log`，4.28.1 房主侧）里同一回合出现了两次同步：

```
8403:[net] round 1 sync ok action=暗器 peer=備揍
8412:[net] round 1 sync ok action=絕招3 peer=嘴砲
8447:[arena] game round=5 … d=5.67
8450:[arena] game round=6 … d=0.13
```

同一回合「sync ok」出现两次，`game round` 还出现过 0.13 秒跳一回合，另外伴随 `[net] round N 没等到对方的出招`。表现就是回合号乱跳、动作放两遍、画面像卡住、两边血量对不上。

## 二、根因：同一回合提交了两次出招

本方每提交一次出招就会起一个原版结算协程（`CombatManager.StartAction`：掷骰、播动作、`_round.NextRound()` 翻回合）。两个结算同时跑，回合号会被推两次，动画成对播放，过期的那一包还会发给对面，对面等不到对应的回合就各打各的。

为什么 4.28.1 才会？4.26.9 加了一条兜底：原版出招面板 1.5 秒没出现就「先往下走」（`ArenaRuntime._netPanelWait`），而在它之前判断「这一回合刚出过招」的窗口只有 1.2 秒。1.5 > 1.2，窗口一过，`TryAuto` 认为这是新的一回合，第二个 AutoPick / `Exchange` 就起来了 —— 而 `m.CurrentRounds` 其实还是同一回合。4.26.8 没有这条兜底，所以那版战斗场景正常。

## 三、修法（三条，都落在出招窗口上）

1. `ArenaRuntime.TryAuto`：联机对局里同一回合只允许提交一次。

```csharp
if (_lastActionRound == m.CurrentRounds)
{
    if (NetBattle.Active) return;                       // 联机：这一回合已经出过招了，绝不再提交第二次
    if (Time.realtimeSinceStartup - LastActionAt < 1.2f) return;
}
```

2. `NetBattle.Exchange` 等对面出招期间，如果回合已经翻页，就把这一包作废（`_pickReady = false; _pickRound = -1;`）直接返回；`ArenaRuntime.AutoPick` 在 `Exchange` 返回后发现 `m.CurrentRounds != round0` 就中止本次出招，不再 `m.Action(...)`。

3. `ArenaRuntime.PrepareAndApply` 每场开打都重置 `_lastActionRound = int.MinValue;` 与 `_netPanelWait = -1f;`：连战第二场回合号从 1 重新数，不重置会整场判成「这一回合已经出过招」而卡死。

顺手改的两处：一方这回合真不能动时立刻按备份招继续（原来是本机先跳过、对面干等一分钟）；等对面出招的上限从 5 分钟改成 1 分钟。

## 四、房主开连战，客人自动跟着开

- 新增协议包 `NetProto.MsgChainMode = 18`（房主 → 客端，1 字节 bool），`NetProto.Version` 仍是 2。
- `NetSession.SendChainMode(bool on)` 由 `NetGlue.Tick` 在候场盯着 `ArenaRuntime.ChainMode`，一变就发；`_lastChainMode` 在离开候场与 `OnBattleReturned()` 时重置。
- 客端 `NetSession.Handle` 收到就 `ArenaRuntime.ChainMode = on; ArenaRuntime.OnChainQueueChanged();`，状态栏提示「房主开了连战：这边也开着，把名单排一排」/「房主关了连战」，日志 `[net] host chain mode -> True/False`。
- `ArenaUI.DrawConfig` 标题栏里，联机候场时客端那颗「连战」按钮 `GUI.enabled = false`（开关由房主定，免得两边不一致），自己的名单照旧在左边排。

## 五、验证

- 构建 `dotnet build -c Release -t:Rebuild`：0 警告 0 错误。
- `bash run_tests.sh`：engine 4/8/16 全 `failures=0`、conditions 九组 `ALL OK`、net 协议 + 手操 + 闲置 + 6 条连战断言 → `SESSION OK` / `ALL OK`。
- 实机建议：打一局后看日志应只有每个回合一条 `[net] round N sync ok`，且相邻 `game round` 的 `d=` 不再是零点几秒。

# v4.28.1 开发版（联机：连战模式也能打了 —— 两边各排一队，输的换人接着打）

发布：2026-12-07（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.28.1.zip`（1052830 字节，SHA256 `0d7ba38457bae70d7330ce8d35e5d7a95bccc193732d94cdd8fdf294e3e9c236`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1133056 字节，SHA256 `87b351f738d873926b962f30a9eff39c6b5288aa453159b4c1c6ecec20ffb750`）
- README.txt：201440 字节，SHA256 `b7c9d61be6e616165fb94ee748aae662ef23a2df8f9d5ff7cce3abdb1c24f30a`（四处一致，首行「电子斗蛐蛐（活侠传 Mod）v4.28.1 开发版（2026-12-07，联机也能开连战：两边各排一队，输的换人接着打；正式稳定版仍是 4.23.95）」）
- 回退目标 = 4.23.95（未变）：`release/rollback/CricketArena.dll`（1071104 字节，`55FB29A6…98D02347E`），`rollback.ps1` 未动

## 需求（用户原话）
> （m04373）…另外远程联机需要适配一下连战模式，如图所示
> （m04530）下一步

## 一、以前联机用不了连战
- 4.27.0 起联机候场把「连战」按钮一起锁死（`netLockTop` 把它 `GUI.enabled = false`），连上后会强行 `ChainMode = false`；原因是 4.26.x 的连战只是单机本地队列，联机时两边各排各的会彻底不同步。
- 这一版把队列做成**两边各自维护、房主统一裁决**：联机连战不再走单机 `ChainActive` 那条路（始终 `ChainActive = false`），改用 `SkipConfigNext` 让 `WrapStartRound`（`ArenaRuntime.cs:2782-2784`）直接开打。

## 二、名单怎么对上
- `NetBattle` 新增 `MyQueue` / `PeerQueue` 两个 `List<string>`（一行一人，格式「角色id|名字」）、`QueueText()` 把本方 `ArenaRuntime.ChainLeft` 编成多行、`SetMyQueue()` 读回来、`SetPeerQueue()` 收对方的。
- `NetGlue.Tick()` 在候场分支里盯着 `QueueText()`：一变就 `SetMyQueue(queue)` + `NetSession.SendQueue(queue)`；离开候场与 `OnBattleReturned()` 都把 `_lastQueueText` 清空，回来时重报。
- `NetUI` 左列「对面」那行之外，右上人物卡就是对方报过来的名单（`MirrorPeerQueue` 填进 `ChainRight`，带「连战队列 N 人」副标题）。

## 三、房主算下一场（`PrepareChainNext`）
- `CombatManager` 的 `Hp` / `St` / `MaxHp` 取两边血量与气力（拿不到就回落 `ArenaRuntime.LastLeftHp/LastRightHp`）；**输的一侧从名单里 `RemoveAt(0)`**，赢的留在队首。
- 任一队列空 → `ChainOver = true`；否则 `NextOwnLine/NextPeerLine` = 两个队首、赢方 `NextOwnHp = ChainHealHp(残血, 上限)`（残血给一点回复，不是满血），随 `MsgChainNext = 17` 发给客端。
- 客端 `OnChainNext` 只照抄房主的结论（`NextOwnLine = peerLine`），完全不自己算，保证两边上的人、带的血一致。

## 四、自动续局与结束
- `ArenaRuntime.NetChainNextRound()`：等 2.5 秒 → 校验会话还在 → `ArenaData.BuildFromLine` 复原两边人物 → 写 `CarryHealth/CarryStamina` → `RebuildChainQueues()` 把名单填回 `ChainLeft/ChainRight` → `SkipConfigNext = true; _rematchPending = true; _autoStart = true;` → `ReloadCombat()` 重载 Combat 场景直接开打。
- 连战是自动接着打的，所以顺手 `if (StartGun) SetStartGun(false)`：发令枪那种「双方各点一下才开始」的流程会让第二局两边互相干等。
- 名单先空的一方 → `NetSession.EndBattleToLobby()` + 状态栏「连战结束：有一边没人了」，再走 4.26.4 的 `ReturnToLobbyAfterBattle()` 回候场（会话不断线，可以换人改数值）。
- 三局两胜的 `SeriesPending` 加 `!netBattle` 闸门，否则残留的 `_seriesDeadline` 15 秒后会强插一场，和连战流程打架。

## 五、候场只读与文案
- `ArenaUI` 的「连战」按钮去掉 `netLockTop` 的禁用；对面那侧的「排序」按钮、「我的捏人」、「加入连战 / 移出连战」都按 `NetSession.Live && 右侧` 置灰（`queueLock` / `savedLock` / `chainLock` 三组存-改-还原），对面只能排他自己的名单。
- 联机时右侧的连战队列编辑器（`_queueTarget == 1`）直接关掉，`NetPickUI` 与战斗控制条的规则不变（招式条照旧、控制条依旧隐藏）。
- `NetUI` 教程新增「# 3b. 连战（两边各排一队，输的换人接着打）」五条，菜单跳转标签同步。

## 六、验证
- 构建 `dotnet build -c Release -t:Rebuild`（`D:/lomcricket/mod/CricketArena`）：0 警告 0 错误。
- 四套测试（`bash run_tests.sh`）：engine 4/8/16 `failures=0` + ALL OK；conditions 九组 ALL OK；net 协议 + 手操 + 闲置 + 连战 6 条断言（名单编排 / 读回 / 收对方名单 / 收房主结果 / 下一场人选与血量 / 输者出局 / 没开连战不报名单）全部 OK → `SESSION OK` / `ALL OK`。
# v4.28.0 开发版（联机：房主开房给 4 位房间码，客人输码直接进）

发布：2026-12-06（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.28.0.zip`（1049161 字节，SHA256 `346b543960046dce9e850bdd81e393e42e036920c8a5797ebae2d5f0d023ea70`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1126400 字节，SHA256 `64285158c0003a939080517a09eb26a9f6bc725cd8861fe0b0de9a292078889a`）
- README.txt：199987 字节，SHA256 `f8ae840fa534f547a57675ab407c53d6da5179bccaff59d21683f1ff8492191e`（四处一致，首行「电子斗蛐蛐（活侠传 Mod）v4.28.0 开发版（2026-12-06，联机房主开房给 4 位房间码，客人输码直接进；正式稳定版仍是 4.23.95）」）
- 回退目标 = 4.23.95（未变）：`release/rollback/CricketArena.dll`（1071104 字节，`55FB29A6…98D02347E`），`rollback.ps1` 未动

## 需求（用户原话）
> （m04373）远程联机还需要加入房间大厅这块，就是号主创建房间后，需要用户输入房间码才可以进入；如果有的话就不用做，没有需要做。另外远程联机需要适配一下连战模式，如图所示

## 一、房间码怎么生成、怎么显示
- `Net/NetSession.cs` 新字段 `public static string RoomCode = "";` 与 `private static string NewRoomCode()`（`System.Random().Next(1000, 10000)`，异常兜底 `"4821"`）。
- `StartHost` 里生成并写状态栏 `房已开在 <port> 端口，房间码 <code>，等对方加入…`，同时把它交给发现：`Discovery.StartAnnounce(MyName, port, NetFighterPreview(), RoomCode);`。
- `NetUI` 左列原本那行「对面：」改成：房主且已有码时显示 `房间码 4821　（对方输这 4 位就能进）`（对面进来后变成 `房间码 4821　对面：某某`），非房主才显示原来的「对面：」。
- `Stop()` 里清空 `RoomCode`，`_codeWant` / `_codeDeadline` 一并复位；关房再开房会换一个新码。

## 二、只改 UDP 发现，不动联机协议
- `Net/NetRooms.cs`：`NetRoomInfo` 加 `Code`；广播行加第 5 段 `A|名字|端口|角色|码`（`AnnounceLine()`，单播回应同格式）；新增 `NetDiscovery.ParseAnnounce(string body, string address, float now)` 统一解析（不是 `A|` 开头 / 段数 < 3 / 端口非法返回 null，`Code = f.Length > 4 ? f[4] : ""`），`ReceiveLoop` 改调它，并顺手忽略自己播出去的那条；`Tick()` 合并时把 `Code` 带进已有记录。
- 老版本 4 段广播照旧解析（`Code` 为空），所以新老版本仍能互相看到房间；房间码只是「帮你找房子」，TCP 仍直连对方 47778，`NetProto.Version` 仍是 2，握手、换人、开战、换招、结算一条都没动。

## 三、客人输码进房
- `NetState` 末尾加 `Searching`（只听广播、不开 `NetListener`、不建 TCP 连接）。
- `NetSession.JoinByCode(string code, string name)`：空码直接 `LastError = "先填房间码（房主开房后，面板上会显示那 4 位数字）"` 返回 false；否则 `Stop()` 后 `Role = Client`、`State = Searching`、6 秒截止、`Discovery = new NetDiscovery(); Discovery.StartListen();`。
- `TickCodeSearch()`：`d.Tick()`，每 1.5 秒 `d.Query()` 一次；在 `d.Rooms` 里找 `r.Code == _codeWant`，命中就 `StartJoin(room.Address, room.Port, MyName)`；超时写 `没找到房间码 XXXX（同一个局域网里，房主要先把房间开着；异地请用「樱花映射」）` 再 `Stop()`。
- `Tick()` 在 Listening 分支之后、`if (Link == null) return;` 之前插 `if (State == NetState.Searching) { TickCodeSearch(); return; }`，所以 Searching 期间不会去 `TryAccept`。
- `Net/NetGlue.cs` 加 `public static bool JoinByCode(string code, string name) { PauseBrowse(); return NetSession.JoinByCode(code, name); }`。

## 四、面板与教程
- `Net/NetUI.cs`：新增字段 `_netCode`；新增 `OnlyDigits(string)`（只留 ASCII 0-9，全角 `U+FF10-U+FF19` 自动折成半角）；「局域网联机」页在「也可以直接填对方的地址」上方加一行 `房间码 [___] [按房间码进房]` 与右侧小字「同一个路由器下用这个最省事」，整块高度用 `codeTop = joinTop - 44f` 往前挪，房间列表 `area` 高度改成 `Mathf.Max(90f, codeTop - 12f - areaTop)`，不会压到列表。
- 点「按房间码进房」：`OnlyDigits(_netCode)` 不是 4 位就提示「房间码是 4 位数字（房主开房后，在他的面板上能看到）」；是 4 位就 `NetGlue.JoinByCode(code, _netName)`，成功提示「正在找房间码 X …（同一个局域网里几秒就能连上）」。
- `joinHint` 与教程同步：客人①改成「填房主说的 4 位房间码点『按房间码进房』」，并新增客人①b「房间列表里也会直接出现房主的房间，点『加入』一样；列表是空的就手输『局域网地址』加端口」。

## 五、验证
- `dotnet build -c Release -t:Rebuild`（`D:/lomcricket/mod/CricketArena`）：0 警告 0 错误。
- `tests/net/SessionTest.cs` 在「开房后状态 Listening」之后加 4 条断言：`NetSession.RoomCode` 是 4 位数字；`NetDiscovery.ParseAnnounce("A|房主甲|47778|丁承烈|<码>", …)` 能解出 `Code` 与 `Port`；老 4 段包 `Code` 为空；`JoinByCode("   ", …)` 返回 false。
- `bash run_tests.sh`：engine 4/8/16 全 `failures=0`、conditions 九组 ALL OK、net `SESSION OK` / `ALL OK`。

# v4.27.2 开发版（联机面板：说明不再多一行 + 修掉四个小毛病）

发布：2026-12-06（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.27.2.zip`（1047286 字节，SHA256 `ecb1c55e08f5e8909ed3c5810b356772d86f726340ceaf0e545342c476c44ad1`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1123840 字节，SHA256 `55582b8b669ee5643aec30426be6b9e744ec9cf9159f9b0db41e1130fa0760c3`）
- README.txt：198611 字节，SHA256 `0fa0e8b690d503fba599c8dae755f42f1f53299dda319c1b2dab751e7a339f39`（四处一致，首行「电子斗蛐蛐（活侠传 Mod）v4.27.2 开发版（2026-12-06，联机面板说明重排、顺手修掉四个小毛病；正式稳定版仍是 4.23.95）」）
- 回退目标 = 4.23.95（未变）：`release/rollback/CricketArena.dll`（1071104 字节，`55FB29A6…98D02347E`），`rollback.ps1` 未动

## 需求（用户原话）
> （m04211）如图所示，移除“自动出招已取消（老版本选过「双方自动」的，这一局也按手操打）”这句话，调整文字排版；检查并修复更新后可能出现的bug

## 一、删掉那行说明，说明区按实际行数排
- `Net/NetUI.cs` 原来在「对战模式（固定：双方手操）」下面还有一行 `自动出招已取消（老版本选过「双方自动」的，这一局也按手操打）`，再下面是 72 像素高的说明。整块重写：只留标题 + 说明，中间那行删掉。
- 说明高度不再写死：`string modeNote = "\u2060每回合两边各点一招…点招式条上的「闲置」。";` → `float modeNoteH = Mathf.Max(58f, UiTheme.SmallWrap.CalcHeight(new GUIContent(modeNote), lw));`，`float modeNoteTop = setTop - 10f - modeNoteH;`、`float modeLabelTop = modeNoteTop - 30f;`。字多了会自己变高，不会再被切掉。
- 矮窗口兜底：`if (modeLabelTop < win.y + 404f) { modeLabelTop = win.y + 404f; modeNoteTop = win.y + 432f; setTop = modeNoteTop + modeNoteH + 10f; }`；`setTop` 仍是「本局设定」的锚点（`contentBottom - 78f`）。

## 二、顺手修的四个竞态（都是 4.27.1 引入或暴露的）
- **等对面出招时点原版按钮会被记成下一招**：`Exchange` 等对面期间 `WaitingPick` 可能还是 true、`_pickReady` 已被消费，`InterceptNativeAction` 就会把这一下记成新的一招（`_pickRound` 记的是当前回合，下一回合不会作废）→ 两边各打各的。修：`NetBattle.LocalPick` 开头加 `if (WaitingPeer) return;`，`InterceptNativeAction` 的守卫改成 `if (WaitingPeer || _pickReady) return false;`（等对面时吞掉，不记）。
- **面板刚亮、`Exchange` 还没接手时点原版按钮没反应**：原守卫要求 `WaitingPick` 为真才记招，出招面板（`ShowAction`）亮得比 `Exchange` 接手早，那零点几秒的点击被丢掉。修：与上一条同一次改动一起放开 —— 不在 `WaitingPeer`、还没 `_pickReady` 就先记下；`_pickRound` 在 `Exchange` 开头会作废上一回合的残留，所以不会串回合。
- **异常路径下可能重放上一回合的招**：`Patch_ForcedEnemyAction` 只看 `HasForcedEnemy`，不看回合。修：加 `var cm = CombatManager.Instance; if (cm == null || NetBattle.ForcedRound != cm.CurrentRounds) return true;`。
- **`Probing` 残留**：`Exchange` 的探针有 `finally`，但异常/中断路径下 `Reset()` 没清它，残留 true 会让 `Patch_PlayerCanUseAnyAction` 一直放行（原版就可能走 `StartRound` 的 `無法動作` 快路）。修：`Reset()` 里补 `Probing = false;`。

## 三、文案
- `Net/NetPickUI.cs` 等对面时的提示从「对方点完这一回合才结算（最多等一分钟）；等不及可以继续用原版按钮出下一招」改成「对方点完这一回合才结算（最多等一分钟），结算完才轮到你出下一招」——上一句是错的，等对面时原版按钮会被吞掉。
- 版本号 `Plugin.cs` 4.27.2；`tests/net/Stubs.cs` 同步（否则握手版本比对失败会挂 5 条断言）。协议没动。

## 四、验证
- 构建 `dotnet build -c Release -t:Rebuild`：0 警告 0 错误。
- `bash run_tests.sh`：engine size 4/8/16 `failures=0` + ALL OK；conditions 九组 ALL OK；net 协议 / 手操 / 闲置 / 无法行动全绿，`SESSION OK` / `ALL OK`。
- `tests/net/SessionTest.cs` 的出招窗口用例按新语义重写：「面板刚亮：原版按钮不直接打出去」+「面板刚亮：这一下先记下（等出手窗口来了就用）」+「等对面出招：原版按钮这一下被吞掉」+「等对面出招：没有记成下一招」。
# v4.27.1 开发版（联机：只剩手操出招 + 战斗中不显示控制条 + 闲置不再出错）

发布：2026-12-06（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.27.1.zip`（1046752 字节，SHA256 `c4a56c1217fd76e1abc7058b414d972605260ff88f9ad251481f9dd125cc90cc`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1123840 字节，SHA256 `e868e376bea162c4648c27d9444a6ccf470421baafca229b035a36f9f8d3ee5f`）
- README.txt：197065 字节，SHA256 `8af6b92f71a05ade32cc7992b974f647539afde26327e6a992c15aedbf3490ef`（四处一致，首行「电子斗蛐蛐（活侠传 Mod）v4.27.1 开发版（2026-12-06，联机只剩手操出招、战斗中不显示控制条、闲置不再出错；正式稳定版仍是 4.23.95）」）
- 回退目标 = 4.23.95（未变）：`release/rollback/CricketArena.dll`（1071104 字节，`55FB29A6…98D02347E`），`rollback.ps1` 未动

## 需求（用户原话）
> （m04306）移除远程联机的自动出招模式，只保留手操出招；开启远程联机时，隐藏战斗场景的控制条；开启远程联机时，修复招式条的闲置指令可能导致战斗场景出现错误的问题

## 一、自动出招整档取消，联机只打手操
- `NetBattle.Mode` 的默认值从 `ModeAuto` 改成 `ModeBothManual`；`HostBegin()` 里加 `Mode = ModeBothManual;`（无论房主面板上是什么），`OnStartReceived(hostLine, mode)` 也直接 `Mode = ModeBothManual;` —— 老版本客端 / 房主发来 0（双方自动）一律按手操打。
- `Net/NetUI.cs`：删掉「双方自动」按钮与 `DrawModeBtn()`，模式区改成「对战模式（固定：双方手操）」+ 一行「自动出招已取消（老版本选过「双方自动」的，这一局也按手操打）」+ 一句说明（每回合各点一招、没法行动或想回气就点「闲置」）；教程 `# 3.` 与战斗条小贴士同步改写。
- `ModeAuto` 常量与协议里的模式字段**留着不动**：握手版本号才是硬门槛，字段保留只为老版本发来的包能解析，不再影响行为。

## 二、联机对局里不显示战斗控制条
- `ArenaUI.cs:575` 的 `DrawBattleBar(vw, vh);` 变成 `if (!NetSession.InBattle) DrawBattleBar(vw, vh);`。
- 那条控制条里有 换人 / 返回 / 暂停 / 资料 / 手操 / 翻转 / 重打 / 收起 / 速度：在联机里点任何一个都会和对面不同步（暂停只停自己、改速度只加快自己、换人直接改了本局阵容），所以对局中整条收掉；`NetSession.InBattle` 一结束（退回候场）就恢复显示。
- 单机、本地对战、锦标赛、连战：`NetSession.InBattle` 恒为 false，控制条照旧。

## 三、「闲置」为什么会让战斗出错
- 玩家点「闲置」时 `own.Action = 無動作`，`Exchange` 把这招发给对面、并把对面同步来的招写进 `CombatManager._enemyActionResult`（`NetBattle.ApplyEnemyField`，反射，`FieldInfo` 已缓存）。
- 然后 `m.Action(無動作)` → `CombatManager.StartAction` 里那句（`CombatManager.cs:602-605`）：
  `if (!CheckPlayerIntention() && _enemyAction.CanUseAnyAction() && _enemyAction.Stat.IntentionRate >= Random.value) _enemyActionResult = _enemyAction.GetActionByPlayerAction(playerActionResult);`
- 而 `CombatActionController.GetActionByPlayerAction`（`CombatActionController.cs:879`）只对 嘴砲 / 捅人 / 暗器 / 備揍 / 絕招 分支，`無動作` 落到 `default:` **随机派一招**（没招可派就还回 `無動作`）。于是刚同步进来的招被顶掉：本机算出「敌方随机出招」，对面还算「敌方闲置」—— 两边血量 / 状态各算各的，屏幕上看就是战斗出错、回合对不上。
- 修法：新增 `Patches.Patch_ForcedEnemyAction`，Harmony 前缀挂在 `CombatActionController.GetActionByPlayerAction` 上，联机对局且 `NetBattle.HasForcedEnemy` 时直接 `__result = new CombatActionResult { Action = NetBattle.ForcedEnemy };` + `return false`，原版不再摇第二次。

## 四、第二条岔路：一方根本没法行动时原版会自己跳过换招
- `CombatManager.StartRound`（`CombatManager.cs:778-785`）在 `!_playerAction.CanUseAnyAction()` 时会自己 `StartAction(無動作 with ResultType = 無法動作)` 然后 `yield break`，**根本不进 `ShowAction`**：联机的 `Exchange` 也就不会跑，本机直接结算这一回合，对面还在等你出招 —— 60 秒后才超时各打各的，看着就是卡死 / 出错。
- 修法：新增 `Patches.Patch_PlayerCanUseAnyAction`（前缀挂在 `CombatActionController.CanUseAnyAction`）：联机手操时，只要问的是**本方**控制器、且不是我们自己那一下探测（`NetBattle.Probing`），就把结果顶成 true —— 原版照常把出招面板亮起来，玩家在招式条上点「闲置」跳过这一回合，两边仍然同步；面板上五个按钮本来就全是灰的，点不出别的招。
- `Exchange` 里探 `CanUseAnyAction()` 的那一行包了 `Probing = true; try { … } finally { Probing = false; }`，所以「本方无法行动就自动按备份招继续」的兜底没被补丁改掉。

## 五、测试跟着改
- 联机只剩手操以后，`tests/net/SessionTest.cs` 里最早那两段（房主 `HostFlow` / 客端 `ClientFlow` 的换招）在 `NetBattle.Exchange` 前补了 `NetBattle.LocalPick(CombatActionType.拳);` —— 否则换招会一直等玩家点招，`HasForcedEnemy` 永远是 false，6 条断言全红。
- 新增/保留的闲置相关断言（`出招窗口` 三条 + `闲置` 两条）依旧全绿。

## 六、验证与产物
- 构建 `dotnet build -c Release -t:Rebuild`：0 警告 0 错误。
- `bash run_tests.sh`：engine 4/8/16 `failures=0` + ALL OK；conditions 九组 ALL OK；net 协议 27 项 + 手操 + 无法行动 + 闲置 → `SESSION OK` / `ALL OK`。
- 产物：DLL 1123840 字节 `e868e376…d3ee5f`（dist / release / 游戏插件三处同哈希）；README.txt 197065 字节 `8af6b92f…bf3490ef`（四处一致）；开发包 1046752 字节 `c4a56c12…25cc90cc`（11 项，rollback 仍 4.23.95）。

---

# v4.27.0 开发版（联机候场：会改到两边人物的按钮全部锁住）

发布：2026-12-06（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.27.0.zip`（1045983 字节，SHA256 `9c2e7266154ac94560af00fb36d99f67eae7329e1a39da601d8151b45b35bc53`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1123328 字节，SHA256 `f4aad2a14da6b9cf692f7af4a02f6ff7d00c41c9a7e987baf558b7c8106848fa`）
- README.txt：195319 字节，SHA256 `b04c8d94bec235c06ac034fbda1e448a06d6457327677f0bb5430f7052f1a0a`（四处一致，首行「电子斗蛐蛐（活侠传 Mod）v4.27.0 开发版（2026-12-06，联机候场会改到两边人物的按钮全部锁住；正式稳定版仍是 4.23.95）」）
- 回退目标 = 4.23.95（未变）：`release/rollback/CricketArena.dll`（1071104 字节，`55FB29A6…98D02347E`），`rollback.ps1` 未动

## 需求（用户原话）
> （m03857，附图 m03856 = 选人界面底栏「随机配置 / 交换左右 / 返回 / 方案 / 对战场景 / 战斗音乐 / 助战上限 / 存档位」）如图所示，调整开启远程联机模式时，让选人界面的交换左右、方案、存档按钮锁定失效；检查并修复可能存在的bug

## 一、以前只弹提示、按钮照样能点
- 4.26.0 起，「随机配置 / 交换左右 / 方案」的点击处理里都有一句 `if (NetSession.Live) ConfigStatus = "联机时不能…"`，但它只是**画个提示**：按钮本身没置灰、也没拦点击，手快连点、或者根本没看左下状态栏，就顺着把对面那侧的人物一起改了（随机配置会重 roll 两边、交换左右直接把两边对调、方案会把左右两侧整套配置一起套用）。
- 现在改成**真锁**：`GUI.enabled = false` 包住整颗按钮 —— `UiTheme.Btn` 内部就是 `GUI.Button`，禁用后既不响应点击也不吃键盘焦点，视觉上也是灰的。
- 四颗：`随机配置`、`交换左右`、`方案`、`存档位`（`OpenPresetWindow(1, null)`）。存档位窗口里的「存右 / 读右」在 4.26.9 已置灰，这次连入口一起封掉。

## 二、顺手锁掉会改整局流程的三个开关
- 「发令枪」（`ArenaRuntime.StartGun`）、「连战」（`ChainMode`）、「锦标赛」（进入）：联机是一局一局、双方同意才开打，场景 / 音乐 / 赛制由房主定，这三个开关留着只会把人带进挂不起的状态（`NetBattle.HostBegin()` 本来就直接拒绝锦标赛 / 连战）。
- 锦标赛进行中的「退出锦标赛」**保留可点**：锁的条件写成 `netLockTop && !ArenaRuntime.TournamentActive`，免得连了房间反而退不出锦标赛。
- 「赛制」保持原样（客端点了只提示「由房主决定」，房主点了会同步给客端）。

## 三、连上那一刻把旧状态收掉
- 连上房间时如果还开着连战，`ChainMode` 自动置 false 并 `OnChainQueueChanged()`（否则按钮锁住以后「连战：开」就关不掉了）。
- 已经打开的「方案」窗口（`_matchupWindow`）与「存档位」窗口（`_presetWindow && _presetTab == 1`）在 `NetSession.Live` 时自动收起，屏幕里不会留一个还能同时改两边的窗口。
- 左下状态栏在没有别的提示时（`ConfigStatus` 为空）常驻一句「联机中：随机配置 / 交换左右 / 方案 / 存档位 / 发令枪 / 连战 / 锦标赛 已锁定，各自只调自己这侧」。

## 四、实现
- `ArenaUI.DrawConfig` 标题栏前：`bool netLockTop = NetSession.Live; bool guiPrevTop = GUI.enabled;`，每颗按钮前 `if (netLockTop) GUI.enabled = false;`、画完 `GUI.enabled = guiPrevTop;`（存-改-还原，与 4.26.2 修弹层穿透同一套写法）。
- 底栏前：`bool netLockCfg = NetSession.Live; bool guiPrevCfg = GUI.enabled;`，四颗按钮各自 set / restore。
- 踩坑：`if (...) { … }` 与 `else if (...)` 之间不能插语句 —— 第一版把 restore 插在 `if (ArenaRuntime.TournamentActive) {…}` 与 `else if (…锦标赛…)` 中间，编译报 `CS8641 「else」不能用在语句的开头`；正确做法是整组的锁放在整个 `if` 之前，并用 `netLockTop && !ArenaRuntime.TournamentActive` 表达「锦标赛进行中不锁」。

## 五、不影响单机
- 所有新分支都以 `NetSession.Live`（`Handshaking || Lobby || InBattle`）为前提，单机 / 本地对战一次都不进；按钮行为与 4.26.9 完全一致。

## 六、验证
- 构建 `dotnet build -c Release -t:Rebuild`：0 警告 0 错误。
- `bash run_tests.sh`：engine 4/8/16 `failures=0` + ALL OK；conditions 九组 ALL OK；net 协议 27 项 + 手操 + 「闲置」两条断言 → `SESSION OK` / `ALL OK`。
- 产物：DLL 1123328 字节 `f4aad2a1…106848fa`（dist / release / 游戏插件三处同哈希）；README.txt 195319 字节 `b04c8d94…052f1a0a`（四处一致）；开发包 1045983 字节 `9c2e7266…5b35bc53`（11 项，rollback 仍 4.23.95）。

# v4.26.9 开发版（联机：打完一局直接回选人界面 + 没法行动也能继续 + 只改自己这侧）

发布：2026-12-06（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.26.9.zip`（1045340 字节，SHA256 `9027F7C47C911BCA32B21F3347C058CE45757686CF4FA48040A784112D3FE4584`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1122816 字节，SHA256 `0b341a096536f58911fbbae203c691769cfa8f248bfa133f14b6f993935a0db4`）
- README.txt：193893 字节，SHA256 `8895061f751714163c8b36c498d7f4d5a28dc4ecd25ba46532bfb514b42d3efd`（四处一致，首行「电子斗蛐蛐（活侠传 Mod）v4.26.9 开发版（2026-12-06，联机打完一局不再弹断线窗、没法行动也能继续；正式稳定版仍是 4.23.95）」）
- 回退目标 = 4.23.95（未变）：`release/rollback/CricketArena.dll`（1071104 字节，`55FB29A6…98D02347E`），`rollback.ps1` 未动

## 需求（用户原话）
> （m03600）联机一局结束点结算窗按钮会双方断连，要求联机时不出现该窗、直接回选人界面；一方只能「闲置」时战斗界面卡死；联机选人界面双方能改对方人物，只能改己方。

## 一、结算窗：为什么一按就断线
- `ArenaUI.DrawResult` 上的「再战 / 更换配置 / 返回」全都改本机 Phase 或直接 `ArenaRuntime.LeaveArena()`；`LeaveArena()` 第一行就是 `NetGlue.OnLeaveArena()` → `SendBye()` → 对面 `MsgBye` 静默 `Stop()`。
- 4.26.4 的 `ReturnToLobbyAfterBattle()` 虽然会自动回大厅，但那 4 秒里玩家点一下按钮就前功尽弃。

## 二、改法
- `ArenaRuntime.NetResult`（新字段）：`OnGameOver` 在 `Phase = ArenaPhase.Finished;` 之前 `NetResult = netBattle;`，`ChangeBuild()` 里清零。
- `ArenaUI.DrawNetResult`（新）：联机结算只画「这一局你赢了 / 输了」+「本局共 N 回合」+「马上回到选人界面：换人、改数值，再点「请求开战」」，不画任何按钮；`DrawResult` 开头 `if (ArenaRuntime.NetResult) { DrawNetResult(vw, vh); return; }`；`OnGUI` 两处 `DrawRewardPopup` 都加 `if (!ArenaRuntime.NetResult)`。
- `ReturnToLobbyAfterBattle()` 4 秒 → 2.5 秒；`ChangeBuild()` 只重载 Combat 场景，不碰 `NetSession`，房间与隧道保留。

## 三、一方只能「闲置」
- 招式条第 6 颗「闲置」（`CombatActionType.無動作`，永远可点；六颗 `bw=112f, gap=8f`，总宽 712）。一回合其他按钮全灰时提示「本回合没法行动：点「闲置」跳过这一回合」。
- 只能闲置时原版出招面板不出现 → `TryAuto` 的 `if (!ActionPanelVisible()) return;` 改成：联机手操且面板 1.5 秒还不出现就继续（新字段 `_netPanelWait`），不再整局不出招、对面干等。
- `Exchange` 等对面 120 秒 → 60 秒（状态栏「最多 1 分钟」）；回合已推进（`m.CurrentRounds != round`）立刻停等。
- 游戏侧确认：`CombatManager` 对 `無動作` 有专门处理（回 15 气力），`CombatActionController.CheckActionResult` 里 `action == 無動作 → IsSuccess = false`，所以点「闲置」等价于原版闲置。

## 四、只改自己这侧
- 已有只读保护（`netPeer`：对面侧不画「更换人物」、粘贴/筛选/预设禁用、`GUI.enabled = false` 包住 `DrawList`）。
- 补两处漏网：`ArenaUI` 的「同血量 / 同气力」联机时只弹提示不执行（`Equalize` 会同时写两侧 `Overrides`）；`ArenaUI.Live.DrawSlotTab` 的「存右 / 读右」联机时 `GUI.enabled = false`，说明改「联机时只能存 / 读自己这一侧」。

## 五、验证
- 构建 0 警告 0 错误；`run_tests.sh`：engine 4/8/16 `failures=0`、conditions 九组 `ALL OK`、net 协议 + 手操 + 新增「闲置」两条断言 → `SESSION OK` / `ALL OK`。
- DLL `strings -el` 里 4.26.9 出现 8 次。
# v4.26.8 开发版（联机窗口：文字不再重叠、也不再被切掉）

发布：2026-12-06（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.26.8.zip`（1044137 字节，SHA256 `65280A526D78BB4CF062A1F6769FAE67D0C2DA67DEC859F5E16125DC6274A80A`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1121792 字节，SHA256 `3fafb6a62b72b782beec9a16c009505cdd23c2efe801402c8c99d027bcbbed5e`）
- README.txt：192274 字节，SHA256 `67e6e419f363d26a2d7e89603e8ebe483b61ae25fbafcde1879aa516b93fc985`（四处一致，首行「电子斗蛐蛐（活侠传 Mod）v4.26.8 开发版（2026-12-06，联机窗口排版重排，文字不再重叠也不再被切掉；正式稳定版仍是 4.23.95）」）
- 回退目标 = 4.23.95（未变）：`release/rollback/CricketArena.dll`（1071104 字节，`55FB29A6…98D02347E`），`rollback.ps1` 未动

## 需求（用户原话）
> 如图所示，重新调整联机窗口的文字排版，不会出现文字重叠、文字显示不全的问题

## 一、根因
- 底部状态/提示块是写死的：`GUI.Label(new Rect(win.x + 20f, win.yMax - 104f, w - 40f, 96f), 状态 + "\n" + 三行长提示, UiTheme.SmallWrap)`。三行长句一撑，它就往上顶。
- 右列局域网页的「也可以直接填对方的地址」在 `win.yMax - 166f`、输入框与「连接这个地址」在 `win.yMax - 140f`，正好落在被顶上去的 96px 里；右列自己的提示又在 `win.yMax - 100f`，与底部块几乎完全重合 —— 截图里看到的两处叠字都是它。
- 左列「本局设定」写在 `win.y + 534f`（高 76），到 610 为止，窗口 720 高、底部块从 616 开始，只剩 6px，字距一挤就贴上。

## 二、底部状态区：先量高，再占位
- `NetUI.DrawNetPanel` 顶部先算：`string footStatus = 状态（有错误就显示错误）`、`string footHint = 一行提示`；`footW = w - 40f`；`footStatusH = Mathf.Max(22f, UiTheme.SmallWrap.CalcHeight(new GUIContent("\u2060" + (footStatus ?? "")), footW))`、`footHintH` 同理；`footH = footStatusH + footHintH + 6f`、`footTop = win.yMax - 14f - footH`、`contentBottom = footTop - 12f`。
- 底部改成两个 label（状态一块、提示一块），不再是一个 96px 的大块；提示文案缩短成「两页切换：同一个路由器用「局域网联机」，异地用「樱花映射（异地）」。第一次开房 Windows 会弹防火墙，记得点允许。」。
- 正文（左右两列）一律排在 `contentBottom` 之上。

## 三、局域网页：房间列表让位给「手输地址」块
- `float joinHintH = Mathf.Max(22f, UiTheme.SmallWrap.CalcHeight(new GUIContent("\u2060同一路由器下：…加端口。"), rw));`、`float joinTop = contentBottom - 66f - joinHintH;`。
- 「也可以直接填对方的地址」移到 `joinTop`，输入框与「连接这个地址」移到 `joinTop + 26f`，提示移到 `joinTop + 62f`（高 `joinHintH`）。
- 房间列表 `area` 从原来的 `win.yMax - 300f` 改成 `Mathf.Max(90f, joinTop - 12f - (win.y + 128f))` —— 窗口拉高时列表跟着变长，窗口矮时也不会压到输入框。

## 四、左列：三块从底部往上排
- `float setTop = contentBottom - 78f; float modeNoteTop = setTop - 8f - 72f; float modeRowTop = modeNoteTop - 36f; float modeLabelTop = modeRowTop - 28f;`。
- `对战模式（房主开局前选）` 用 `modeLabelTop`、两颗模式按钮用 `modeRowTop`（客端的「本局模式：…」也用 `modeRowTop`）、模式说明用 `modeNoteTop`（高 72）、`本局设定` 用 `setTop`（高 78）。
- 720 高窗口下依次约 412 / 440 / 476 / 554，离「对面角色」（`win.y + 324f`）与底部状态区都有余量；窗口特别矮时（`modeLabelTop < win.y + 404f`）退回原来的 404 / 428 / 464 / 534 固定位置。

## 五、验证
- 构建 0 警告 0 错误；改的过程中撞了一次 `CS1056: 意外的字符「⁠」` —— 往 `new GUIContent(...)` 里拼 U+2060 时忘了加引号，补成 `"\u2060"` 后通过。
- 三套测试全绿：engine size 4/8/16 `failures=0`、conditions 九组 `ALL OK`、net 协议 27 项 + 手操 + 无法行动 + 5 条断言 `SESSION OK` / `ALL OK`。
# v4.26.7 开发版（招式条：去掉建议出招 + 选完锁住 + 同时出招更稳）

发布：2026-12-06（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.26.7.zip`（1043708 字节，SHA256 `5D3A966E8B58E09BA41A756C4C83E03D4D0D526B4AFA22E2B171BB32DF160E0E`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1121280 字节，SHA256 `17de460fa997c7052547d244cb592a33d40dd7fefc4cd5aedfd23247410f94a1`）
- README.txt：191143 字节，SHA256 `6e5c541bd1fcab7730e9cf45c22ffc389666fd75e5e79d38cd54a6b7f8fa413f`（四处一致，首行「电子斗蛐蛐（活侠传 Mod）v4.26.7 开发版（2026-12-06，招式条去掉建议出招、选完锁住，同时出招更稳；正式稳定版仍是 4.23.95）」）
- 回退目标 = 4.23.95（未变）：`release/rollback/CricketArena.dll`（1071104 字节，`55FB29A6…98D02347E`），`rollback.ps1` 未动

## 需求（用户原话）
> 去掉招式条的建议出招；确保招式条可以让远程联机能同时出招；检查并修复可能存在的bug

## 一、去掉「建议出招」
- `Net/NetBattle.cs` 删掉 `public static CombatActionType SuggestedAction`（含 `Reset()` 里的清零与 `Exchange` 里 `SuggestedAction = own.Action;` 的赋值）。
- `Net/NetPickUI.cs` 不再用 `ButtonOn` 高亮推荐招，标题下提示改成「点下面的按钮，或点游戏原版下方的出招按钮都行」。

## 二、选完就锁住
- 新增 `public static bool HasLocalPick { get { return _pickReady; } }`、`public static CombatActionType PendingPick { get { return _pick; } }`、`public static CombatActionType LastPick`（`LocalPick` 里与 `_pick` 一起赋值；`Exchange` 每回合开头与 `Reset()` 里清成 `無動作`）。
- `LocalPick` 开头加 `if (!Active || !LocalManualSide) return; if (_pickReady) return;` —— 同一回合只认第一下，后面的点击不会覆盖已经发出去的那一招。
- 条上 `bool picked = mine && NetBattle.HasLocalPick;` 时五颗按钮全部 `usable=false`（全灰），提示「已选 X，等对方出招…」。
- `WaitingPeer` 阶段（条上「等对方出招…」）显示「你已选 X；对方点完这一回合才结算（最多等两分钟）」，一眼能看出本回合自己出过招。

## 三、同时出招不稳的根因与修法
- 根因：`InterceptNativeAction` 以前只判 `!Active || !InBattle || !LocalManualSide` 就直接 `LocalPick(act); WaitingPick = true;` —— 在「等对面出招」这段时间点游戏原版按钮，那一下会被记成「下一招」，条子随即又跳回「轮到你出招」，玩家以为没点上再点一次，两边回合就错位了。
- 另一个隐患：`_submitOpen`（AutoPick 提交本方已选招时的放行开关）原来在判 `Active / InBattle / LocalManualSide` 之后才消费，若守卫提前 return，开关不会被清掉，会残留到下一回合放行一次没同步的出招。
- 现在 `InterceptNativeAction` 顺序：① `if (_submitOpen) { _submitOpen = false; return true; }` ② `if (!Active || !NetSession.InBattle || !LocalManualSide) return true;` ③ `if (!WaitingPick || _pickReady) return false;`（吞掉，不记招也不让原版打出去）④ `LocalPick(act); if (!_pickReady) return false;` ⑤ 记状态栏「已选 X，等对方出招…」并 `return false`。

## 四、简体映射挪到 NetBattle
- `public static string ActionLabel(CombatActionType act)` 放进 `NetBattle`，用字符串比对（`嘴砲→嘴攻`、`備揍→背揍`、`StartsWith("絕招")→绝招`），不直接引用枚举成员 —— 测试工程 `tests/net/Stubs.cs` 里的精简 `CombatActionType`（只有 `無動作/拳/劍/嘴砲/暗器/內功`）也能编过。`NetPickUI.Label` 改成转调它。

## 五、测试
- `tests/net/SessionTest.cs` 新增 5 条断言：不在出招窗口点原版按钮被吞掉（`InterceptNativeAction` 返回 false）且 `!HasLocalPick && !WaitingPick`；出招窗口第一下被记下（`PendingPick == 嘴砲`）；同一回合第二下点 `暗器` 不覆盖（仍是 `嘴砲`）。
- 顺手确认：`NetPickUI` 不在测试工程内编译，`NetBattle` 不再依赖它（`NetPickUI.Label` → `NetBattle.ActionLabel`）。

## 六、版本与验证
- `Plugin.cs` → `4.26.7`；工作区 `tests/net/Stubs.cs` 同步（不同步会让握手版本比对失败、挂 5 条断言）。
- 构建 `"C:/Program Files/dotnet/dotnet.exe" build -c Release -t:Rebuild`（workdir `D:/lomcricket/mod/CricketArena`）：0 警告 0 错误。
- `bash run_tests.sh`（workdir 工作区 `lom_cricket_mod`）：engine 4/8/16 `failures=0`、conditions 九组 `ALL OK`、net 协议 27 项 + 手操 + 无法行动 + 5 条新断言 → `SESSION OK` / `ALL OK`。
# v4.26.6 开发版（招式条：按钮改简体 + 按你定的顺序 + 整条可拖动）

发布：2026-12-06（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.26.6.zip`（1043150 字节，SHA256 `ADCF23282AC3A7347E660260F1F808BF28961988C475AE5FE201BCD9A56FC682`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1121280 字节，SHA256 `5dfacf8685faa7cb698a4de2182edae3d3972d526e4a0cfae403f6f5b2e4e760`）
- README.txt：189707 字节，SHA256 `8e89600c37145f2f424ac2fd036e20e718bdea3fa88e1c4fe9202a30a3f5a79d`（四处一致，首行「电子斗蛐蛐（活侠传 Mod）v4.26.6 开发版（2026-12-06，招式条按钮改简体与顺序、可拖动；正式稳定版仍是 4.23.95）」）
- 回退目标 = 4.23.95（未变）：`release/rollback/CricketArena.dll`（1071104 字节，`55FB29A6…98D02347E`），`rollback.ps1` 未动

## 需求（用户原话）
> 招式条的按钮以嘴攻、捅人、背揍、暗器、绝招排列而且是简体中文，招式条可以拖动

## 一、按钮顺序与简体
- `Net/NetPickUI.cs` 的 `DrawNetPickBar`：五颗按钮重排成 `嘴攻`（`CombatActionType.嘴砲` + `CanUseTalkAction()`）→ `捅人`（`捅人` + `CanUseAttackAction()`）→ `背揍`（`備揍` + `CanUseBlockAction()`）→ `暗器`（`暗器` + `CanUseWeaponAction()`）→ `绝招`（`GetCurrentUltimateLevel()` + `CanUseUltimateAction()`）；尺寸与排布不变（122×34、间距 10、1200 总宽居中）。
- 新增 `internal static string Label(CombatActionType act)`：`嘴砲 → 嘴攻`、`備揍 → 背揍`、`絕招1/2/3 → 绝招`，其余原样。标题下「建议：X」也用它，不会再冒出「嘴砲 / 備揍」。

## 二、可拖动
- 字段：`private static Vector2 _pos; private static bool _hasPos; private static bool _dragging; private static Vector2 _grab;`。
- 输入：`DrawNetPickBar` 里先算出 x/y，再对条顶 34px（标题条）做命中判断 —— `EventType.MouseDown`（左键）→ `_dragging = true; _grab = ev.mousePosition - new Vector2(x, y);`；`EventType.MouseDrag` → `_pos = ev.mousePosition - _grab`，`Mathf.Clamp` 夹进 `[0, vw-w] × [0, vh-h]`，`_hasPos = true`；`EventType.MouseUp` → `_dragging = false`。都给 `ev.Use()`，避免点标题时顺手穿透到下面。
- 默认位置仍是不拖的时候：`(vw - w) / 2f, vh - 286f`；拖过之后就用 `_pos`（同一局内一直记住）。
- 复位：函数开头 `if (!NetBattle.Active) { _hasPos = false; _dragging = false; return; }` —— 一局结束条回到默认位置，下一局不用再拖回来。

## 三、提示文案
- 条上两处提示末尾加「（按住标题可拖动）」（轮到我出招 / 等对方出招两种状态都有）。
- `NetUI.NetHelpLines` 第 3 节改成「…会弹一条联机招式条（嘴攻 / 捅人 / 背揍 / 暗器 / 绝招），点一下就发出去；点游戏原版下方的按钮也行。条可以按住标题拖到顺眼的地方。…」。

## 四、版本与验证
- `Plugin.cs` → `4.26.6`；工作区 `tests/net/Stubs.cs` 同步（不同步会让握手版本比对失败、挂 5 条断言）。
- 构建 `"C:/Program Files/dotnet/dotnet.exe" build -c Release -t:Rebuild`（workdir `D:/lomcricket/mod/CricketArena`）：0 警告 0 错误（确认 `CombatActionType` 里 `絕招1/2/3` 三个都存在）。
- `bash run_tests.sh`（workdir 工作区 `lom_cricket_mod`）：engine 4/8/16 `failures=0`、conditions 九组 `ALL OK`、net 协议 27 项 + 手操 + 无法行动 → `SESSION OK` / `ALL OK`。
# v4.26.5 开发版（联机窗口：文字不再被切 + 场景显示中文名 + 招式条加回来）

发布：2026-12-06（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.26.5.zip`（1042519 字节，SHA256 `F3F328C922B911E08E32D162D2757EA61EE206274D165A63F2FBDB1D9730881C`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1120768 字节，SHA256 `b08cdfe10d6fee6cf495849bee251d385c8c504ab283082955a9143714e27a1b`）
- README.txt：188953 字节，SHA256 `1dc43e11c73c448ee0aed07ff3ca8183a267de7fc8d32ada7655c9082c0a0c04`（四处一致，首行「电子斗蛐蛐（活侠传 Mod）v4.26.5 开发版（2026-12-06，联机窗口排版与场景名修正、招式条加回来；正式稳定版仍是 4.23.95）」）
- 回退目标 = 4.23.95（未变）：`release/rollback/CricketArena.dll`（1071104 字节，`55FB29A6…98D02347E`），`rollback.ps1` 未动

## 需求（用户原话）
> 如图所示，修复联机窗口部分文字显示不全的问题；修复联机窗口场景不显示背景名称的问题；将远程联机的招式条重新加回来

## 一、联机窗口文字显示不全
- 原因：`NetUI.DrawNetPanel` 左列全是「写死 y 偏移 + 固定高度」的 `GUI.Label`。`wordWrap` 会折行，但 Rect 高度不变，多出来的行被下面那一块盖住：「对战模式」说明只有 44px（两行），实际要四行；底部提示 `new Rect(win.x + 20f, win.yMax - 62f, w - 40f, 56f)` 只有 56px，长句要三行。
- 改法：模式说明 44 → 70px；「本局设定」`win.y + 512f`(60) → `win.y + 534f`(76)；底部块 → `win.yMax - 104f`(96)；提示文案缩短到两行；「我出战 / 对面角色 / 对外地址 / 发给对方」的长文本用 `Trim(...)`（`ArenaUI.cs` 里的私有静态方法，`ArenaOverlay` 分部类共用）截断，单行行不会压到下一块。

## 二、场景不显示背景名称
- 原来：`string sScene = (ArenaRuntime.SceneRandom || string.IsNullOrEmpty(ArenaRuntime.SceneLevelName)) ? "随机" : ArenaRuntime.SceneLevelName;` —— 面板里显示的是 `CL_1402_01` 这种关卡内部名。
- 改成：`string sScene = ArenaRuntime.ScenePickLabel();`（`ArenaRuntime.cs:2036`：`SceneRandom` → 「随机」，`ArenaData.GetScene` 找不到 → 「默认」，否则 `Desc` 为空取 `Name`），与配置界面底栏「对战场景」按钮同一口径。

## 三、招式条加回来
- 新文件 `D:\lomcricket\mod\CricketArena\Net\NetPickUI.cs`（`internal static class NetPickUI`；4.26.3 曾把同名文件整份删除）：`DrawNetPickBar(float vw, float vh)` —— `!NetBattle.Active` 或 `!(WaitingPick || WaitingPeer)` 直接 return；`w = Mathf.Min(780f, vw - 60f)`、`h = 116f`、位置 `((vw - w) / 2f, vh - 286f)`；标题「第 N 回合：轮到你出招（双方手操）」/「第 N 回合：等对方出招…」。
- 五颗按钮走 `PickBtn(x, y, w, act, label, usable)`：`GUI.enabled` 存-改-还原，`usable` 由 `CanUseAttackAction()`（捅人）/ `CanUseWeaponAction()`（暗器）/ `CanUseTalkAction()`（嘴砲）/ `CanUseUltimateAction()` + `GetCurrentUltimateLevel()`（絕招）/ `CanUseBlockAction()`（備揍）决定；`NetBattle.SuggestedAction == act` 时用 `UiTheme.ButtonOn` 高亮；点击 → `NetBattle.LocalPick(act)` + `NetSession.Status = "已选 X，等对方出招…"` + 日志 `[net] pick bar -> X`。
- 调用点：`ArenaUI.cs` 的 `case ArenaPhase.Fighting` 里 `SetBlocked(false); DrawBattleBar(vw, vh);` 之后加 `NetPickUI.DrawNetPickBar(vw, vh);`。
- 两条入口并存：原版按钮仍由 `Patches.cs` 的 `Patch_ActionPublic`（bool Prefix）→ `NetBattle.InterceptNativeAction` 拦下记招；条上点 = 直接 `LocalPick`。`Exchange` 只看 `_pickReady`，互不冲突。

## 四、文案与版本
- `NetUI.NetHelpLines` 第 3 节：「· 双方手操：每回合两人各点一招（点屏幕下方弹出来的联机招式条，或游戏原版下方的出招按钮）…」；下一行「轮到你时屏幕下方会弹一条联机招式条（捅人 / 暗器 / 嘴砲 / 絕招 / 備揍），点一下就发出去；点游戏原版下方的按钮也算。」
- 面板左列「对战模式」说明同步改写（提到招式条）。
- `Plugin.cs` → `4.26.5`；工作区 `tests/net/Stubs.cs` 的 `Plugin.Version` 同步（不同步会让握手版本比对失败、挂 5 条断言）。

## 五、验证
- 构建 `"C:/Program Files/dotnet/dotnet.exe" build -c Release -t:Rebuild`（workdir `D:/lomcricket/mod/CricketArena`）：0 警告 0 错误。
- `bash run_tests.sh`（workdir 工作区 `lom_cricket_mod`）：engine 4/8/16 `failures=0`、conditions 九组 `ALL OK`、net 协议 27 项 + 手操 + 「无法行动：照样把建议招发出去（不死等）」→ `SESSION OK` / `ALL OK`。
# v4.26.4 开发版（联机：打完一局不断线 + 没法行动也不卡 + 手操不再白等）

发布：2026-12-06（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.26.4.zip`（1041007 字节，SHA256 `B5E08122CD20ADC978F539F5611A8DEDFFB3B0CF3AA56152B07384C80ADABBAB`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1119232 字节，SHA256 `af4fb3329f5a2015839cac40493de6839bf826efc4a4efc164c01cf44177613d`）
- README.txt：187270 字节，SHA256 `959e2a6b9467ed9f5d493c1193cf5eeb8dac5830a223f8fa40976492a24631e8`（四处一致，首行「电子斗蛐蛐（活侠传 Mod）v4.26.4 开发版（2026-12-06，联机打完一局不断线、没法行动也不卡；正式稳定版仍是 4.23.95）」）
- 回退目标 = 4.23.95（未变）：`release/rollback/CricketArena.dll`（1071104 字节，`55FB29A6…98D02347E`），`rollback.ps1` 未动

## 需求（用户原话）
> 目前远程联机樱花映射，一局对战结束，仍然会断开联机模式，…并不会退回到选人界面，允许双方重新选择人物、调整数值，请修复问题所在；修复远程联机当一方处于无法行动时，比赛会卡死的问题；修复移除招式条后，远程联机战斗场景可能有点卡的问题，找一个妥善的方法解决

## 一、打完一局掉线：客端提前结束 GameOver 协程
- 根因（4.26.3 遗留）：客端本机的战斗往往比房主的结算包先到 —— `ArenaRuntime.OnGameOver` 的客端分支原来写的是 `_settled = false; yield break;`，协程一结束，原版战斗收尾就继续往下跑，客端自己离开 Combat 场景 → `LeaveArena()` → `NetGlue.OnLeaveArena()` → `SendBye` → 房主 `MsgBye` 分支静默 `Stop()`。真机日志里既没有 `[net] leaving arena` 也没有 `link lost`，正是这条不打日志的静默路径。
- 修法：客端在原地等房主结算包，最多 20 秒 —— `while (!NetBattle.SettleReady && NetSession.InBattle && Time.realtimeSinceStartup < endWait) { _settledAt = Time.realtimeSinceStartup; yield return null; }`；循环里滑动 `_settledAt` 是为了让后到的 `MsgEnd`（`OnPeerEnd` 也会调 `OnGameOver`）走「6 秒内已结算」去重，不会重复结算。拿到结果后 `win = !NetBattle.SettleLeftWon`（客端左＝自己）。
- 兜底：20 秒没等到（房主掉线 / 卡死）就按本机结果收场，并把 `netBattle` 置 false —— 不去抢「自动回选人界面」，免得两边各回各的。
- 新字段：`NetBattle.SettleReady` / `SettleLeftWon`（房主口径的结果）。`Reset()` 故意不清这两个 —— `NetSession.EndBattleToLobby()` 会调 `Reset()`，清掉的话客端永远等不到房主结论；只在 `HostBegin` / `OnStartReceived` 里清。

## 二、自动回选人界面：结算完 4 秒重载 Combat 场景
- 新增 `ArenaRuntime.ReturnToLobbyAfterBattle()`：`WaitForSecondsRealtime(4f)` →（`!Enabled || Phase == ArenaPhase.Configuring` 直接退出）→（`NetSession.State != NetState.Lobby` 直接退出）→ `ChangeBuild()` + 状态栏「本局结束：换个人物、改改数值，再点「请求开战」」。
- `ChangeBuild()` 就是「更换配置」走的那条路（`ReloadCombat()` 重载 Combat 场景），全程不碰 `NetSession`，所以房间、隧道、对面连接都留着；重载后 `NetGlue.Tick` 的 Lobby 分支会把人物配置与场景 / 音乐 / 赛制重新同步一次。
- `OnGameOver` 里用 `bool netBattle = NetSession.InBattle || NetBattle.Active;` 判断是不是联机局，只有联机局才排这个协程；单机照旧停在结算画面。

## 三、一方无法行动时卡死
- 现象：某回合一方出招按钮全灰（被定身、气力不够等），`Exchange` 原来死等 5 分钟，对面也在等，看就是卡死。
- 修法：手操等待循环里每 0.2 秒探一次 `m.PlayerAction.CanUseAnyAction()`（不每帧反射），连续 0.8 秒为 false 就 `cantAct = true` 跳出，照样把建议招发给对面（日志 `[net] round N 本方无法行动，自动继续 X`）。
- 等对面从 300 秒缩到 120 秒（自动模式仍是 8 秒），等不到就「先各打各的」继续；面板亮着一直没人点也最多 120 秒自动走。
- 循环里补了两道闸门：`if (!NetSession.InBattle) break;`（对面掉线 / 关房别干等）与手操段之后的 `if (!Active || !ArenaRuntime.Fighting) yield break;`。

## 四、手操卡顿（逐项去掉白等与每回合开销）
- `AutoPick` 的「节奏地板」加 `&& !NetBattle.LocalManualSide`：联机手操本来就等过对面，那段空等纯属白等。
- `AutoPick` 收尾 `WaitForSecondsRealtime(1.5f)` → 联机手操 0.2 秒。
- `ApplyEnemyField` 的反射（`typeof(CombatManager).GetField("_enemyActionResult", …)`）原来每回合都查，改成 `EnemyActionField()` 缓存 `FieldInfo`，只查一次。
- 手操时同一个回合的 `[net] local pick` 日志只记第一下（`_pickLogRound`），原版按钮连点不再刷屏。
- `NetUI` 教程补了两句「没法行动（按钮全灰）时自动按备份招继续，最多等两分钟，不会卡死」。

## 五、协议
- 未变：`NetProto.Version` 仍是 2，无新增消息、无字段变化（`MsgEnd` 语义仍是「本局结束」）。

## 六、验证
- 构建 `dotnet build -c Release -t:Rebuild` 0 警告 0 错误。
- `bash run_tests.sh` 全绿：engine 4/8/16 `failures=0`、conditions 九组、net 协议 + 手操 + 新增两条「无法行动」断言（`[net] round 2 本方无法行动，自动继续 暗器`），`SESSION OK` / `ALL OK`。
- `tests/net/Stubs.cs`：`CombatActionController` 补 `CanAct` / `CanUseAnyAction()`，`Plugin.Version` 同步 4.26.4。
# v4.26.3 开发版（联机：手操点游戏原版按钮 + 打完一局能接着打）

发布：2026-12-06（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.26.3.zip`（1039017 字节，SHA256 `D0A662645A427CA225CE6EDB1C7D8C85C7D6E53703124D70144933BB178744DC`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1116672 字节，SHA256 `a3926e69e1e4c31891346e15096048012542b3212851c158f1fb25af7884f656`）
- README.txt：185297 字节，SHA256 `92df0f971910de5895d6feda184374448b4e57a6b6b6384b806e20c319643b64`（四处一致，首行「电子斗蛐蛐（活侠传 Mod）v4.26.3 开发版（2026-12-06，联机手操用原版按钮、打完一局能接着打；正式稳定版仍是 4.23.95）」）
- 回退目标 = 4.23.95（未变）：`release/rollback/CricketArena.dll`（1071104 字节，`55FB29A6…98D02347E`），`rollback.ps1` 未动

## 需求（用户原话）
> 修复远程联机只能进行一局对战，就会自动退出联机，无法在选人界面重新更换人物、调整人物数值的问题；移除远程联机战斗画面下方弹招式条

追问后确认：保留「双方手操」，但改用游戏原版的手动出招界面，不要 MOD 自绘的弹条。

## 一、招式条下线，改点游戏原版按钮
- 删除 `Net/NetPickUI.cs`（`DrawNetPickBar` 整份）；`ArenaUI.cs` 里 `DrawBattleBar(vw, vh);` 之后那句 `DrawNetPickBar(vw, vh);` 换成一行注释。
- 新的手操入口挂在游戏自己的「执行招式」上：`Patches.cs` 的 `Patch_ActionPublic` 由 `private static void Prefix(CombatActionType playerAction)` 改为 `private static bool Prefix(...)`（Harmony 前缀返回 false 即跳过原方法），先照旧记录 Calls / LastStack / DiagTrace，再 `return NetBattle.InterceptNativeAction(playerAction);`。
- `NetBattle.InterceptNativeAction(CombatActionType act)`：`if (!Active || !NetSession.InBattle || !LocalManualSide) return true;`；`if (_submitOpen) { _submitOpen = false; return true; }`（AutoPick 真正提交那一次放行）；否则 `LocalPick(act); WaitingPick = true; NetSession.Status = "已选 " + act + "，等对方出招…"; return false;`。
- `NetBattle.ArmSubmit()` 新增；`ArenaRuntime` 的 AutoPick 在 `_allowAction = true;` 之后、`m.Action(act)` 之前调用它。

## 二、点早了、连点了都不会出问题
- `LocalPick` 的守卫从 `if (!WaitingPick) return;` 改成 `if (!Active || !LocalManualSide) return;` —— 面板刚亮就点第一下也有效（以前这一下会被丢掉）。
- 新增 `_pickRound`（`LocalPick` 里 `(WaitingPick && WaitingRound > 0) ? WaitingRound : CurrentRoundOr(-1)`）与 `_submitOpen`；`Exchange` 等待段改为 `if (_pickRound > 0 && _pickRound != round) _pickReady = false;`，只作废「明确属于上一回合」的残留点击，`CombatManager.Instance` 为空（未知）时不清。
- `Exchange` 用完把 `_pickReady = false; _pickRound = -1;`；`Reset()` 一并清掉这两个字段与 `_submitOpen`。

## 三、一局打完回候场，不断线
- `NetSession` 新增 `public static void EndBattleToLobby()`：`NetBattle.Reset()`、`HasPeerPick = false`、`PeerPickRound/PeerPickAction = -1`、`PeerAskedStart = false`、`StartAsked = false`、`NetGlue.OnBattleReturned()`；`Role == None || State == Off || State == Closed` 时直接返回，否则 `State = Lobby`、`Status = "本局结束：可以换人、改数值，再点「请求开战」打下一局"`。
- `NetBattle.HostFinish`（原来 `NetSession.SendEnd(leftWon); NetSession.Stop();`）与 `OnPeerEnd`（原来结算后 `Stop()`）都改成调 `EndBattleToLobby()`。
- `NetGlue.OnBattleReturned()`：清 `_lastTeamLine` / `_lastRulesSig`，让候场分支下一帧把人物配置、`SceneLevelName` / `MusicIndex` / `SeriesTarget` 重新发给对面。
- 结果：一局打完两边都回选人界面，可以换人、改数值、改场景 / 音乐 / 赛制，房主点「请求开战」、客端点「同意开战」，接着打下一局。

## 四、面板文案
- 教程第 3 节：「· 双方手操：每回合两人各点一招，用游戏屏幕下方原版的出招按钮点，两边都点完才结算，内置回合同步，不会错位。」
- 原「手操时屏幕下方会弹出一条按钮（捅人 / 暗器 / 嘴砲 / 絕招 / 備揍）…」整行换成「轮到你时游戏下方原版的出招按钮就是亮的，点完等对面出招（联机不再另弹按钮条）；进度写在联机面板的状态栏里。」
- 小贴士：「一局打完会退回大厅，两边都能换人、改数值，再点「请求开战」接着打；樱花隧道一直开着就行。」
- 模式说明那行：「双方手操：两人每回合各点一招（点游戏下方原版的出招按钮），两边都点完才结算。」

## 五、测试
- `tests/net/Stubs.cs`：`CombatManager` 补 `public static CombatManager Instance;`（`CurrentRoundOr` 用）；新增 `internal static class NetGlue { public static void OnBattleReturned() { } }`（测试工程不编 `NetGlue.cs`）。
- `tests/net/SessionTest.cs`：客端结算两条断言由「收场后 `State == Off`」改成「收场后 `State == Lobby`」与「`!NetBattle.Active && NetSession.State == NetState.Lobby && NetSession.Link != null`」。
- 手操流程断言全部保留并仍然通过（发出去的是玩家点的招、确实停下来等过玩家、玩家的选择写回了结果、对面出招照样拿到、结束后不再等出招）。

## 六、验证
- 构建 `dotnet build -c Release -t:Rebuild`（`D:\lomcricket\mod\CricketArena`）0 警告 0 错误。
- `bash run_tests.sh`（工作区 `lom_cricket_mod`）三套全绿：engine size 4/8/16 `failures=0` + ALL OK、conditions 九组 ALL OK、net 协议 + 手操 `SESSION OK` / `ALL OK`（日志 `[net] round 1 sync ok action=嘴砲 peer=劍`）。
- DLL / README.txt / 开发包数字见上面产物行；`strings -el` 里 `4.26.3` 出现 8 次。

# v4.26.2 开发版（修：打开选人界面时误触背后的按钮）

发布：2026-12-06（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.26.2.zip`（1038666 字节，SHA256 `3E1813064BA0991752B8C32CCFB9F3FE37DC524304436FAE980615338DD3C4B8`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1117184 字节，SHA256 `adb11662e29ec8b10fde9a2c2fc0d078f0b08ecae179ab70e0935908da484c7f`）
- README.txt：183679 字节，SHA256 `7e3cf311da333cc50706291d874632e05147fb1175304504672aa3d2933edc2f`（四处一致，首行「电子斗蛐蛐（活侠传 Mod）v4.26.2 开发版（2026-12-06，修选人界面误触背后按钮；正式稳定版仍是 4.23.95）」）
- 回退目标 = 4.23.95（未变）：`release/rollback/CricketArena.dll`（1071104 字节，`55FB29A6…98D02347E`），`rollback.ps1` 未动

## 现象
- 在配置界面点开「更换人物」（以及规则 / 界面 / 统计 / 预设 / 对战场景 / 战斗音乐 / 联机这些弹层）之后，弹层确实盖在配置界面上，选人列表也能点能滚。
- 但选人列表下方那一块是「空的」—— 窗口以外的区域虽然看不见底栏，底栏那一排按钮（开战、随机配置、交换左右、返回、方案、对战场景、战斗音乐、助战上限、存档位、规则、界面）其实全都还活着；点在选人列表下半部分（尤其靠下）时，鼠标事件会落到这些按钮上，常见后果是「点着点着直接把战斗开起来了」。

## 根因
- 外层本来有闸门：`ArenaUI.cs` 的 `DrawConfig` 里 `bool modalOpen = _radarOpen || _pickerSide >= 0 || _musicPicker || _scenePicker || _tournamentSetup || _uiPanel || _rulesPanel || _statsPanel || _presetWindow || _netPanel; GUI.enabled = !modalOpen;`。
- 但 `DrawSide` 画完左右两栏的列表时写的是 `if (netPeer) GUI.enabled = false; DrawList(listRect, build, view, isLeft); GUI.enabled = true;` —— 最后那句无条件置 `true`，把外层为弹层设的 `false` 一起冲掉了。`DrawSide` 在底栏之前调用，所以底栏所有按钮都重新变成可点。

## 修法
- 列表这一段改成存-改-还原：`bool listEnabled = GUI.enabled; if (netPeer) GUI.enabled = false; DrawList(listRect, build, view, isLeft); GUI.enabled = listEnabled;`。弹层开着时底栏一律不动，弹层关掉后自然恢复。
- 关窗那一下也要防：弹层是在「同一次鼠标抬起」时关闭的（点「关闭」或点空白处都算），这一下 `MouseUp` 很容易落到同一位置的底栏按钮上（比如「开战」）。新增两个静态字段 `_cfgModalClosedAt` / `_cfgModalWasOpen`：检测到「上一帧有弹层、这一帧没有」时记下 `Time.unscaledTime`，之后 0.2 秒内继续 `GUI.enabled = false`，并在这 0.2 秒内把 `EventType.MouseUp` 用 `Event.current.Use()` 吞掉。`ResetUi` 里一并复位，避免重进配置界面时误判。
- 同样的关闭保护逻辑参考 4.23.95 锦标赛窗口（`_overlayClosedAt` / `_overlayWasOpen`），两套字段互不干扰（锦标赛窗口在同一帧里 `return`，不会走到配置界面的闸门）。
- `DrawStats` 早退分支（`p == null` 时 `return;`）已经在外层闸门内，不需要单独处理。

## 验证
- 构建 `dotnet build -c Release -t:Rebuild`（`D:\lomcricket\mod\CricketArena`）0 警告 0 错误。
- `bash run_tests.sh`（工作区 `lom_cricket_mod`）三套全绿：engine size 4/8/16 `failures=0` + ALL OK、conditions 九组 ALL OK、net 协议 27 项 + `SESSION OK`。
- DLL / README.txt / 开发包数字见上面产物行；`strings -el` 里 `4.26.2` 出现 8 次。

# v4.26.1 开发版（修连战队列移不掉人）

发布：2026-12-06（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.26.1.zip`（1038037 字节，SHA256 `BEDCB0D874AD8292DDE72D479B96B196A21F7DF4E7219E6D46955D8EE7FB84EC`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1116672 字节，SHA256 `b7312f24a92bafbf57d3f83e70d9fd3749c7220c93a5fc4d8a20fe96ecea9c8a`）
- README.txt：182287 字节，SHA256 `78306a3d636b12047311e18b03a34d8ccf729e11382f2b96756931d62edc63f3`（四处一致，首行「电子斗蛐蛐（活侠传 Mod）v4.26.1 开发版（2026-12-06，修连战队列移不掉人；正式稳定版仍是 4.23.95）」）
- 回退目标 = 4.23.95（未变）：`release/rollback/CricketArena.dll`（1071104 字节，`55FB29A6…98D02347E`），`rollback.ps1` 未动

## 需求（用户原话）
> 修复出现开启连战模式，部分人物选择后无法移除的问题

## 五个根因
- `ArenaData.NewBuild` 不给 `DisplayName` 赋值（`ArenaData.cs:2535-2543` 只设 `CharId`，默认人物一律用角色本名），而「我的捏人」用 `q2.Find(x => x != null && x.DisplayName == sb.Name)` 判在不在队里 → 从人物列表加进队列的条目永远判成「不在队里」，按钮永远显示「加入连战」，只能一直加、移不掉。
- 人物列表的「选择」按钮在连战下无条件 `q.Add(ArenaData.NewBuild(c.Key))`，不去重也不切换 → 同一个人连点两下就进两份。
- 连战卡片上的「排序」（进队列编辑器的唯一入口）要求 `q.Count > 1` → 队列只剩 1 人时进不了编辑器，「移除」入口消失。
- `CycleChainPreview` 用 `(_chainShowX + 1) % Count`，队列缩短后 `_chainShowLeft/_chainShowRight` 停在越界值，`ShownBuild` 只隐式 Clamp 显示，切换会跳人。
- 队列清空后 `ShownBuild` 仍回落到旧的 `LeftBuild/RightBuild`（被移除的那个人），卡片照旧显示他，看起来「移除失败」；赵活（`ArenaData.PlayerKey`）还能经「我的捏人」进右队，而右侧选人列表不列出赵活 → 那一行根本不存在，永远无法移除。

## 修法（`ArenaRuntime.cs`）
- `ShownBuild` 连战分支改为 `if (q.Count > 0) return q[ChainViewIndex(left)];`，队列空 `return null;`。
- 新增 `public static int ChainViewIndex(bool left)`（空队列 0，否则 `Mathf.Clamp`）、`public static int ChainIndexOf(bool left, string charId, string displayName)`（按「角色 + 自定义名字」认人，`(b.DisplayName ?? "") == wantName`）、`public static bool ChainEnqueue(bool left, FighterBuild build)`（拒 null、拒 `!left && build.CharId == ArenaData.PlayerKey`、已存在不重复加）、`public static void OnChainQueueChanged()`（两个预览下标夹回范围 + `MarkPreviewDirty()`）。
- `CycleChainPreview` 改为 `int next = (ChainViewIndex(left) + 1) % q.Count;`。

## 界面（`ArenaUI.cs`）
- 标题栏「连战：开/关」开启时 `ChainRight.RemoveAll(x => x != null && x.CharId == ArenaData.PlayerKey)` 并提示「赵活只能放在左侧，已从右方连战队列移出」。
- `DrawSide` 侧标题在连战下显示「连战队列 N 人（正在看第 i 位）」/「连战队列为空：点「更换人物」加人」；人物锁定分支加 `!ArenaRuntime.ChainMode`，连战下保住「更换人物」入口。
- 连战卡片「排序」条件 `q.Count > 1` → `q.Count > 0`；`DrawQueueEditor` 的换序 / 移除改调 `OnChainQueueChanged()`。
- 人物列表每行在连战下只显示一颗 180×30「加入连战 / 移出连战」（按 `CharId` 判定，移出用 `q.RemoveAll`），原来的「选择」不再出现；「选择」里的连战兜底只调 `ChainEnqueue`。
- 「我的捏人」行按 `sbWantName = string.IsNullOrEmpty(sb.DisplayName) ? (sb.Name ?? "") : sb.DisplayName;` + `CharId` 双匹配算 `sbQueued`，按钮文案跟着它走；点击时 `ChainIndexOf` 找得到就 `q2.RemoveAt(at)` + 提示「已移出连战」，否则 `ChainEnqueue`，再否则提示「赵活只能放在左侧」/「这个人已经在连战队列里了」。

## 验证
- `dotnet build -c Release -t:Rebuild`（`D:\lomcricket\mod\CricketArena`）0 警告 0 错误；DLL `strings -el | grep -c 4.26.1` = 8。
- `bash run_tests.sh`（工作区 `lom_cricket_mod`）：engine size 4/8/16 `failures=0` + ALL OK、conditions 九组 ALL OK、net 协议 27 项 + `SESSION OK` + ALL OK（`tests/net/Stubs.cs` 的 `Plugin.Version` 已同步 4.26.1）。
# v4.26.0 开发版（联机：各看自己这侧 + 对面只读 + 开战要双方同意）

发布：2026-12-06（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.26.0.zip`（1036504 字节，SHA256 `1E5AB0D0A2AD804F7FA38C8915DCCFB680375F4AE96E956101ABF5B501562AE0`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1114624 字节，SHA256 `44aac18189375eea74c11e9a2a31fcf48bdcdd51052930ce59ffc9b5469d66cb`）
- README.txt：180547 字节，SHA256 `8f4213db199ccb54b16d2b1ef2518681bef7e367d489a95a7cf70b8f89c5f248`（四处一致，首行「电子斗蛐蛐（活侠传 Mod）v4.26.0 开发版（2026-12-06，联机视角与选人界面改造；正式稳定版仍是 4.23.95）」）
- 回退目标 = 4.23.95（未变）：`release/rollback/CricketArena.dll`（1071104 字节，`55FB29A6…98D02347E`），`rollback.ps1` 未动

## 需求（用户原话）
> 房主的视角是第1张图，客人的视角是第2张图；远程联机进入房间后，选人界面左右两侧会显示房主、客人的人物信息。房主、客人只可以修改自己那侧的人物属性，不能影响对面。房主可以选择对战场景、对战音乐、赛制等，开战按钮需要双方同意

## 协议与运行时（`Net/`）
- `NetProto`：`Version` 1 → 2；新增 `MsgRules = 12`（主机→客户端：场景 / 音乐 / 赛制）、`MsgStartAsk = 13`（主机→客户端：请求开战）、`MsgStartOk = 14`（客户端→主机：同意 / 先等等）。
- `NetSession`：新增 `public static FighterBuild PeerBuild;`、`bool PeerAskedStart;`、`bool StartAsked;`（`Stop()` 一并复位）；房主握手成功后补 `SendTeam(); SendRules();`；`MsgTeam` 现在会 `ArenaData.BuildFromLine` 解析并通过 `ArenaOverlay.ApplyPeerBuild` 摆到右侧；新增 `SendRules()` / `AskStart()` / `SendStartOk(bool)`；`HostBegin()` 发开局包前先 `SendRules()`；`MsgStartOk` 同意后调 `NetBattle.HostBegin()` 并 `ArenaOverlay.CloseNetPanel()`。
- `NetGlue.Tick`：候场块去掉 `&& IsClient`，房间两端都跑 —— 队伍行变化重发 `MsgTeam`，房主的「场景|音乐|赛制」签名（`RulesSig()`）变化自动 `SendRules()`，并且每帧把 `PeerBuild` 补到右侧（`!Fighting && !ReferenceEquals(RightBuild, peer)`）。

## 界面（`ArenaUI.cs` / `Net/NetUI.cs`）
- `DrawSide` 顶部新增 `bool netLive = NetSession.Live; bool netPeer = netLive && !isLeft;`：卡片副标题后面接身份（`你（房主）/ 你（客人）/ 对方（客人）/ 对方（房主）`）。
- 对面那侧只读：`netPeer` 时「更换人物」位置改成一行提示「对面的人物，只能由他自己改」，「保存人物设置」「粘贴」「筛选」「预设」全部用 `!netPeer &&` 关掉，`DrawList` 前后 `GUI.enabled = false/true`（列表还能滚、页签还能翻）。
- 联机候场禁用整队操作：「随机配置」「交换左右」「方案」「锦标赛」都先判 `NetSession.Live` 给提示；赛制按钮客端只读（房主决定）；「对战场景」「战斗音乐」客端点击只提示「由房主决定」。
- 开战按钮改为三态：房主 `请求开战 / 等对方同意…`、客端 `等房主开战 / 同意开战`；房主点 `NetSession.AskStart()`，客端点 `NetSession.SendStartOk(true)`。
- `NetUI` 新增 `ApplyPeerBuild(FighterBuild)`（设 `ArenaRuntime.RightBuild` + `MarkDirty()`，战斗中忽略）与 `ApplyPeerRules(string scene, int music, int series)`（写 `SceneLevelName` / `MusicIndex` / `SeriesTarget`（夹到 1/3/5）+ `MarkDirty()` + `PlaySelectedMusic()`）。
- 联机面板左列底部新增只读「本局设定（房主定）：场景 … 音乐 … 赛制 …」；客端在 `PeerAskedStart` 时多一个「先等等」按钮（发 `SendStartOk(false)`）。

## 测试（工作区 `lom_cricket_mod/tests/net`）
- `Stubs.cs`：`ArenaRuntime` 补 `SceneLevelName` / `MusicIndex = -1` / `SeriesTarget = 1`；`ArenaOverlay` 补 `ApplyPeerBuild` / `ApplyPeerRules` 与 `LastPeer` / `LastRules` 记录。
- `SessionTest.HostFlow`：新增「对方队伍摆到右侧」「房主请求开战 → 先收到 `MsgRules` → `StartAsked` 置位 → 收到 `MsgStartAsk` → 同意前仍是 Lobby → 收到 `MsgStartOk(true)` 后才发 `MsgStart` → `StartAsked` 复位」。

## 验证
- `dotnet build -c Release -t:Rebuild`（`D:\lomcricket\mod\CricketArena`）0 警告 0 错误。
- `bash run_tests.sh`（工作区 `lom_cricket_mod`）：engine size 4/8/16 `failures=0` + ALL OK、conditions 九组 ALL OK、net 协议 27 项 + `SESSION OK` + ALL OK。
# v4.25.2 开发版（联机教程重写，两台电脑都能照着做）

发布：2026-12-05（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.25.2.zip`（1034111 字节，SHA256 `E05EA5BC42171B68F7CA0E578E30602F0D06548A937CCE1124EA431B3ED88BD8`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1110528 字节，SHA256 `53561c2e4371e813de6a24fde5dcda812a8464a5034f9db9059339e522f39cf5`）
- README.txt：178819 字节，SHA256 `0632A990BFC12A836156AB1FED5E27F014017BEA23E95D283A5291F96910A75F`（四处一致，首行「电子斗蛐蛐（活侠传 Mod）v4.25.2 开发版（2026-12-05，联机教程重写；正式稳定版仍是 4.23.95）」）
- 回退目标 = 4.23.95（未变）：`release/rollback/CricketArena.dll`（1071104 字节，`55FB29A6…98D02347E`），`rollback.ps1` 未动

## 游戏内教程（`Net/NetUI.cs`）
- `NetHelpLines`：37 行 4 节 → 49 行 6 节（`# 0. 开打前` / `# 1. 局域网` / `# 2. 异地联机（樱花映射）` / `# 3. 对战模式` / `# 4. 连不上？照这里查` / `# 5. 小贴士`）。每节按「房主①② / 客人①②」编号，异地一节把「谁要准备什么」放在最前面。
- `DrawNetHelp` 重写：`GUIStyle.CalcHeight` 逐行量高 + `SmallWrap`（`wordWrap = true`）渲染，长句自动折行不再被截断；顶部新增「准备 / 局域网 / 异地联机 / 对战模式 / 报错」五个跳转按钮（按 `# 0. ` ~ `# 4. ` 前缀定位小节，直接改 `_netHelpScroll.y`）；窗口从 720×640 放大到 780×680。
- 因为正文自带 `#` 小节标记，跳转按钮的 key 用 `"# 1. "` 这类前缀匹配，改动小节标题时只要保留编号即可。

## 附带文档（工作区 `樱花映射联机教程.md`，16.6 KB / 274 行）
- 第 0 章：两条路怎么选（同一 Wi-Fi → 局域网；不同城市 → 樱花映射）+「两边都要做的三件事」。
- 第 1 章局域网：房主 3 步 / 客人 3 步 / 「扫不到房间」三种原因表。
- 第 2 章异地：谁准备什么、注册实名（含免费流量说明）、装启动器、先开房、建 TCP 隧道（字段逐项表）、拿地址发邀请、客人三步、双方选人开战。
- 第 3~5 章：对战模式（含手操按钮条）、状态文字含义表（等待连接 / 连接中 / 握手中 / 在大厅里 / 对战中）、9 行报错对照表。
- 第 6~10 章：一局打完之后、十个常见误区、名词解释（IP / 端口 / 为什么家宽直连不行 / 内网穿透 / AP 隔离）、公平性说明（主机算结果，客人只上报选招）、一页速查卡（房主 6 步 / 客人 3 步的纯文本清单）。

## 验证
- `dotnet build -c Release -t:Rebuild`（`D:\lomcricket\mod\CricketArena`）0 警告 0 错误。
- `bash run_tests.sh`（工作区 `lom_cricket_mod`）：engine size 4/8/16 `failures=0` + ALL OK、conditions 九组 ALL OK、net 协议 27 项 + `SESSION OK` + ALL OK。
# v4.25.1 开发版（移除自定义词条）

发布：2026-12-05（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.25.1.zip`（1032349 字节，SHA256 `B59EDCB22D4FC9E8C1B98467E62F22AB1DE9304B6EE90DB48671BE7AC864F83A`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1107968 字节，SHA256 `177209db68d43ace96c90807694ad5a7a79b73759bf65ab7ba0055b66415395c`）
- README.txt：178818 字节，SHA256 `F02A1A1F7445CFD09CDD2896E611E26A90543B50D640F6A18E59D8ECAF013DDC`（四处一致，首行「电子斗蛐蛐（活侠传 Mod）v4.25.1 开发版（2026-12-05，已移除自定义词条；正式稳定版仍是 4.23.95）」）
- 回退目标 = 4.23.95（未变）：`release/rollback/CricketArena.dll`（1071104 字节，`55FB29A6…98D02347E`），`rollback.ps1` 未动

## 删了什么
- 5 个源文件：`ArenaData.Custom.cs`（`CustomEffect` + 21 项数值 / 8 种条件 + 行格式）、`ArenaRuntime.Custom.cs`（`CustomBonusL/R` / `TickCustomEffects` / `FireCustomSide`）、`ArenaUI.Custom.cs`（自定义页签）、`ArenaData.CustomSpecials.cs`（`@c/` 词条定义表 + `custom_specials.txt`）、`ArenaRuntime.CustomSpecials.cs`（份数表 + `RebuildCustomSide`）。
- `ArenaData.cs`：`SavedBuild.Custom`、`FighterBuild.Custom`、`Clone()` 里的深拷贝、`ToSaved` / `SavedLine` 第 19 列、`ParseSavedLine` 的 `f[18]`、`BuildFromSaved` 的解析、`Specials.Sort` 之后的 `LoadCustomSpecials()`。
- `ArenaData.Slots.cs`：`SpecialPreset.Custom`、`CapturePreset` / `ApplyPreset` 的迁移、`PersistPresets` 第 7 列、`LoadPresets` 的 `f[6]`。
- `ArenaRuntime.cs`：`TickSpecialTriggers` 末尾的 `TickCustomEffects`、`PrepareAndApply` 里的 `ResetCustomEffects()`、`HasEffectBase` / `CountEffectExact` / `AddSpecial` / `RemoveDisabledSpecials` 里的 `IsCustomKey` 分支。
- `ArenaRuntime.Live.cs`：`LiveEffectCopies` 分支、`ApplyLiveEditsRoutine` 分支、`ApplyLiveOverrides` 的 `+ CustomBonusAt`、`SetLiveOverride` 的 `- LiveCustomEffect`。
- `ArenaRuntime.Specials.cs`：`RemoveEffectCopies` 的 `IsCustomKey` 分支。
- `ArenaUI.cs`：页签 7 → 6（`tw = (w - 54f) / 6f`）、搜索框判断恢复 `view.Tab != 4`、`DrawList` 的自定义分支、页脚「自定义 N 条」；`ArenaUI.Live.cs`：数值页的「自定义 +N」。

## 兼容
- 存档行仍是 18 列、词条预设仍是 6 列；4.25.0 写出的 19 列存档行 / 7 列预设行多出来的那截直接忽略，不报错、不丢其它字段。
- `BepInEx\plugins\CricketArena\custom_specials.txt` 不再读取（本机那份已删，用户可直接删）。
- 旧档里 `Specials` 残留的 `@c/xxx` 键没有对应定义，开战时按「词条不存在」处理（日志里一条 `[arena] special missing`），不影响战斗。

## 验证
- 构建 0 警告 0 错误；`bash run_tests.sh`：engine 4/8/16 `failures=0`、conditions 九组、net 协议 27 项 + `SESSION OK` 全绿。
- 移除自定义测试工程 `tests/custom` 与 `run_tests.sh` 里对应的两段；`tests/conditions/Stubs.cs` 去掉 `IsCustomKey` / `ClearCustom` 桩件。
# v4.25.0 开发版（自定义词条并入「词条」列表）

发布：2026-12-05（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.25.0.zip`（1040518 字节，SHA256 `A10CB1B7887C01D3A200612BF746A5BBD243BC5EB232FDA3655BB1B52301EB68`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1125376 字节，SHA256 `b03c762a51a219c07aa8f26145716c2c68005195ff6eec440ed768c0e147d7cb`）
- README.txt：178180 字节，SHA256 `946BA62DE389A234A06C9E29CF02D094334465D3239657B50A7047D66C627309`（四处一致，首行「电子斗蛐蛐（活侠传 Mod）v4.25.0 开发版（2026-12-05，自定义词条测试版；正式稳定版仍是 4.23.95）」）
- 回退目标 = 4.23.95（未变）：`release/rollback/CricketArena.dll`（1071104 字节，`55FB29A6…98D02347E`），`rollback.ps1` 未动

## 思路：自定义词条 = 词条目录里的一条
- 4.24 的做法是「独立页签 + 每人一份 `build.Custom`」，效果只在引擎里跑，词条页看不到。用户要的是「像词条列表的词条一样挂在人物身上」，所以改成：定义表 `CustomSpecial`（最多 40 条）在启动时注册进 `ArenaData.Specials`，key = `@c/cN`，`Name` 直接当词条名、`Desc` 显示成「名字：描述」，`Repeatable = true`。
- 战斗侧不碰游戏的效果系统，只在四个原语里拦 `@c/` 前缀：`HasEffectBase`（`CustomCountOf > 0`）、`CountEffectExact`（返回份数）、`AddSpecial`（写份数表）、`RemoveEffectCopies` / `RemoveDisabledSpecials`（清份数表）；战斗内改份数走 `LiveEffectCopies` / `ApplyLiveEditsRoutine`。
- 份数表 `_customActiveL/_customActiveR`（`Dictionary<string,int>`，clamp 到 `MaxSpecialCopies`）；每次变动调 `RebuildCustomSide(left)` 从表重算 `CustomBonusL/R[19]` 再 `ApplyLiveOverrides(left)`。
- `AddSpecial` 的非精确模式：已经够份数就直接 `yield break`，**不能**把已叠的 N 份压回 1 份（否则「每回合触发」会把加倍效果吃掉）。
- `curhp` / `curst` 是即时型：份数增加时 `RunCoroutine(ctl.ModifyHealth/ModifyStamina(n))`，不进增量表。

## 文件与接线
- 新文件：`ArenaData.CustomSpecials.cs`（`CustomSpecial` + 定义表 + `CustomSpecialLine` / `ParseCustomSpecialLine` / `RefreshCustomSpecials` / `AddCustomSpecial` / `DeleteCustomSpecial` / `MigrateLegacyCustom`）、`ArenaRuntime.CustomSpecials.cs`（份数表 / `SetCustomActive` / `ClearCustom` / `RebuildCustomSide` / `CustomBaseStat` / `ApplyCustomInstant`）；`ArenaUI.Custom.cs` 整份重写成「定义页」。
- `ArenaData.cs`：`Specials.Sort(...)` 之后调 `LoadCustomSpecials();`；`BuildFromSaved` 在 `PruneConditions(b);` 之后调 `MigrateLegacyCustom(b);`。
- `ArenaData.Slots.cs`：`ApplyPreset` 末尾调 `MigrateLegacyCustom(build);`（旧词条预设里的 4.24 效果也迁移）。
- `ArenaRuntime.Custom.cs`：`ResetCustomEffects()` 末尾追加 `ResetCustomSpecials();`（每场开战清空份数表与增量）。
- `ArenaRuntime.Specials.cs`：`RemoveEffectCopies` 开头判 `ArenaData.IsCustomKey(key)` → `ClearCustom(ctl, key); return;`。
- `ArenaRuntime.Live.cs`：`LiveEffectCopies` 判自定义返回 `CustomActiveCount`；`ApplyLiveEditsRoutine` 遇到自定义走 `SetCustomActive`。
- `ArenaUI.cs`：页签 6 → 7（`tw = (w - 60f) / 7f`），搜索框只在「数值」「自定义」页不画，`DrawList` 加 `view.Tab == 6` → `DrawCustomList`，页脚加「自定义 N 条」。

## 存储与兼容
- `custom_specials.txt`（`Plugin.DataDir` = `BepInEx\plugins\CricketArena`）：一行一条 6 字段 `Enc(Id)|Enc(Name)|Enc(Desc)|Stat|Amount|Percent`；字段不足 6 或 Id 为空则丢弃，坏 Stat 退回 `str`、坏 Amount 退回 10。
- 存档 / 存档位 / 方案 / 词条预设里只存 `@c/cN` 这个 key，与内置词条混在同一列，**不改存档格式**。
- 迁移：`MigrateLegacyCustom(build)` 把 4.24 的 `build.Custom` 逐条转成词条（同名 + 同 Stat + 同 Amount + 同 Percent 复用同一条定义），`Every` → `every N`、`When` 拼 `+`、`Times == 1` 且无触发 → `once`，转完 `build.Custom.Clear()`。

## 界面
- 第 7 个页签「自定义」= 定义表：每行名字 / 描述 / 数值项循环按钮 / 数值（可勾百分比）/ 删除，以及「＋ 加到本人物」↔「✓ 已加入（点掉）」。
- 数值输入用草稿字典 `_customAmtDraft` 存未完成的输入（只打了「-」时不会被 `Normalize` 覆盖成原值）。
- 「词条」页照旧：`DrawSpecialList` 直接遍历 `ArenaData.Specials`，自定义条目自动出现，搜索 / 份数 / 条件 / 对对方全部沿用内置逻辑。

## 测试
- `tests/custom` 扩到 57 项：6 字段往返（含竖线 / 分号 / 中文）、空行与字段不足返回 null、坏 Stat / Amount 兜底、`Clone` 独立、`RefreshCustomSpecials` 注册进 `Specials` 且重复调用不翻倍、`MigrateLegacyCustom` 同效果复用一条并清空旧列表。
- 四套测试全绿：engine（size 4/8/16）`failures=0`、conditions 九组、net 协议 27 项 + `SESSION OK`、custom ALL OK。

# v4.24.0 开发版（自定义词条：自己写效果）

发布：2026-12-05（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.24.0.zip`（1035558 字节，SHA256 `4E39C2A94FC661BE4DC973AD761D9C0943DD2721DC51EEE84833B86C2033AAFF`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1117696 字节，SHA256 `e612517a28291b78af7a44408a05fcc1a65a33fde0c69197a891cb03c206555f`）
- README.txt：176016 字节，SHA256 `380AD99345A3B448BF8EDD26D2584791B554353B788CFA37E21001FFB7429040`（四处一致，首行「电子斗蛐蛐（活侠传 Mod）v4.24.0 开发版（2026-12-05，自定义词条测试版；正式稳定版仍是 4.23.95）」）
- 回退目标 = 4.23.95（未变）：`release/rollback/CricketArena.dll`（1071104 字节，`55FB29A6…98D02347E`），`rollback.ps1` 未动

## 数据与格式
- 新文件 `ArenaData.Custom.cs`：`public class CustomEffect`（`Name` / `Target` / `Stat` / `Amount` / `Percent` / `Every` / `When` / `Times` + 运行时 `Used` / `LastRound`）与 `ArenaData` 的常量表：`CustomStatKeys` 21 项（19 项基础数值 + `curhp` / `curst`）、`CustomWhenKeys` 8 种条件、`MaxCustomEffects = 12`。
- 存储格式：一条效果一行 8 字段 `Enc(Name),Target,Stat,Amount,Percent,Every,Enc(When),Times`，名字与条件走 Base64（逗号 / 分号不会串行），多条用 `;` 拼接。
- `FighterBuild.Custom`（`List<CustomEffect>`）+ `Clone()` 深拷贝；存档行由 18 列扩到 19 列（下标 18，旧档读回是空列表）；`SpecialPreset` 加第 7 列 `Custom`（`LoadPresets` 用 `f.Length > 6` 兼容旧文件）。

## 触发引擎（`ArenaRuntime.Custom.cs`）
- `ResetCustomEffects()` 每场开战前由 `PrepareAndApply` 在 `ApplyFighters` 之前调用：清零 `CustomBonusL/R` 与每条的 `Used` / `LastRound`。
- `TickCustomEffects(round, lhurt, rhurt)` 挂在 `TickSpecialTriggers` 末尾（0.35 秒节流、回合变化时已算好左右受伤标记），与内置词条共用同一套信号。
- 时机判定：`Every == 0` → `LastRound < 0` 时触发一次；`Every == N` → `round % N == 0` 且本回合没触发过。触发后 `Used++` / `LastRound = round`，`Times > 0 && Used >= Times` 则跳过。
- 两种作用：基础数值 → 累加进 `CustomBonus*[idx]` 再 `ApplyLiveOverrides`（`WriteDeltaStat(d, i, total + add + CustomBonusAt(left, i))`）；`curhp` / `curst` → `RunCoroutine(target.ModifyHealth/ModifyStamina(n))` 立即生效。
- 百分比按 `CustomStatBase` 现值算（`LiveStatValue` + 武学 + 装备 + 已有自定义增量；`fate` 走 `LeftOwnStats/RightOwnStats`）。

## 编辑器（`ArenaUI.Custom.cs` + `ArenaUI.cs`）
- 页签数组从 6 个扩到 7 个（`tw = (w - 60f) / 7f`），搜索框只在「数值」和「自定义」页不画；`DrawList` 新增 `view.Tab == 6` → `DrawCustomList`。
- 每行两排控件：名字 TextField / 目标切换 / 数值项循环按钮 / 数值 TextField / 百分比切换 / 删除；时机（开局一次 ↔ 每 N 回合）/ N TextField / 条件循环 / 次数 TextField / 一句 `CustomSummary` 说明。任何改动都走 `NormalizeCustom` 再 `MarkDirty()`。
- 页脚统计追加「自定义 N 条」。

## 战斗内显示
- `ArenaUI.Live.cs` 的 `DrawLiveStatTab` 每行取 `LiveCustomEffect(left, ovKey)`，两个显示分支都追加「自定义 +N / -N」。

## 测试
- 新增 `tests/custom`（`CustomTest.csproj` 只链接 `ArenaData.Custom.cs`，`Stubs.cs` 提供 `Enc` / `Dec`），34 项断言全过：8 字段往返、名字里带逗号分号、多条拼接不串行、空串 / 字段不足 / null、越界夹取（名字 24 字、数值 ±999、N ≤ 20、次数 ≤ 99、非法数值项与条件回落）、表项与说明文案。
- `run_tests.sh` 追加 custom 一档；engine（size 4/8/16）、conditions（九组）、net（协议 27 项 + SESSION OK）、custom 全绿；模组 `dotnet build -c Release -t:Rebuild` 0 警告 0 错误。
# v4.23.99 开发版（联机模式只留两档 + 局域网 / 樱花映射分页）

发布：2026-12-05（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.23.99.zip`（1030746 字节，SHA256 `800B07FBF8B329BDF7815CAFAD367FBE0D37347A754B155A06EBF49830F93F7F`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1107968 字节，SHA256 `9749903fa0e3e219ea6470ff6eb186b477d9fa5cc440a39c00cb790030bc2144`）
- README.txt：174437 字节，SHA256 `D1BC2F7B0E91A9174F30313D50A917A9F7658EB655D0F23B99EA69E7461D7DE6`（四处一致，首行「电子斗蛐蛐（活侠传 Mod）v4.23.99 开发版（2026-12-05，联机测试版；正式稳定版仍是 4.23.95）」）
- 回退目标 = 4.23.95（未变）：`release/rollback/CricketArena.dll`（1071104 字节，`55FB29A6…98D02347E`），`rollback.ps1` 未动

## 模式收窄为两档
- `Net/NetBattle.cs` 只剩 `ModeAuto = 0`（双方自动）与 `ModeBothManual = 1`（双方手操）；`ModeHostManual` / `ModeClientManual` 已删除。
- `ModeName` 收窄为 `mode == ModeBothManual ? "双方手操" : "双方自动"`；`LocalManualSide` 与 `PeerManualSide` 都只判 `Mode == ModeBothManual`。
- `OnStartReceived` 收端收敛：`Mode = mode == ModeAuto ? ModeAuto : ModeBothManual;` —— 老版本发来的 1/2/3 一律按双方手操处理，模式对不上不会卡住。
- 为什么砍：一边手操那两档在实际对局里就是「一个人点、另一个人干等」，节奏最差；真要等就两人都点，回合同步本来就是两边都点完才结算。

## 面板分页（局域网 / 樱花映射）
- `Net/NetUI.cs` 新增 `_netTab`（0 = 局域网，1 = 樱花映射）。右列顶部两个等宽页签按钮（`win.y + 56f`），选中态用 `UiTheme.ButtonOn`。
- 局域网页：房间标题 + 「重新扫描」、可滚动的房间列表（行高 52，点「加入」直接连）、底部手输地址 + 「连接这个地址」。
- 樱花映射页：① 房主步骤（建 TCP 隧道 → 本地 127.0.0.1 + 开房端口 → 拿「节点域名:端口」）＋ 映射地址输入框 ＋「复制邀请」；② 客人步骤（粘贴地址 → 连接）。
- 两个分支共用 `SplitAddress` / `CleanAddress`（去空格、全角冒号、http 前缀），连接失败统一走 `NetSession.LastError` 提示。
- 模式按钮收成两个（`win.y + 428f` 一行），下面一行说明文字；客端与对局中仍只读显示「本局模式：…」。

## 教程与测试
- `NetHelpLines` 的「对战模式」段删掉房主 / 客端手操两行；底部状态行改成提示「右列顶部切换局域网 / 樱花映射两页」。
- `tests/net/SessionTest.cs` 的 `ManualFlow`：先 `ModeAuto` 断言两边都不手操，再 `ModeBothManual` 断言两边都手操，结尾切回 `ModeAuto` 再断言复位；新增两条 `ModeName` 断言。
- `tests/net/Stubs.cs` 的 `Plugin.Version` 同步改 4.23.99（不改会握手版本比对失败）。

## 验证
- `dotnet build -c Release -t:Rebuild`：0 警告 0 错误。
- `run_tests.sh`：engine（4/8/16 `failures=0`）、conditions（九组 ALL OK）、net（协议 27 项 + `SESSION OK`）全绿。

# v4.23.98 开发版（联机教程内置 + 房主可选对战模式）

发布：2026-12-05（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.23.98.zip`（1030466 字节，SHA256 `76D490427E7DD4BFB01BBF21065C5344CAD8F67F24F5FA10FB0502D39FD8A063`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1107456 字节，SHA256 `5fb17f42b39dd83c32050e41c9c342071fcc5d24340f2df375474e00388d438f`）
- README.txt：173553 字节，SHA256 `825e0e89660229f679f3dc2c36984c0b07d3c849d461c18d4d9d79c6598b0843`（四处一致，首行「电子斗蛐蛐（活侠传 Mod）v4.23.98 开发版（2026-12-05，联机测试版；正式稳定版仍是 4.23.95）」）
- 回退目标 = 4.23.95（未变）：`release/rollback/CricketArena.dll`（1071104 字节，`55FB29A6…98D02347E`），`rollback.ps1` 未动

## 协议与模式
- `NetBattle` 新增四个模式常量与 `Mode` 字段：`ModeAuto=0` 双方自动、`ModeHostManual=1` 房主手操、`ModeClientManual=2` 客端手操、`ModeBothManual=3` 双方手操。`Mode` 由房主在面板里选，`Reset()` 不清它（跨局保留）。
- `MsgStart` 在队伍行之后追加 `U8 mode`；收端 `int mode = r.U8();`，老版本对端没有这个字节 → 读 0，等价「双方自动」，握手不会失败。
- `LocalManualSide` 决定本端要不要等玩家点招：双方手操 → 两边都等；房主手操 → 只有房主等；客端手操 → 只有客端等。`PeerManualSide` 是反向（决定本端愿意等对端多久）。
- `Exchange` 开头新增手操闸门：置 `WaitingPick=true`、`SuggestedAction=own.Action`（电脑本来会出的那招），最多等 300 秒 `_pickReady`；拿到就把 `own.Action = _pick` 交给后面的提交逻辑，超时打日志并用建议招。等对端那段改成 `WaitingPeer=true`，`wait = PeerManualSide ? 300f : 8f`（原来统一 6 秒）。
- 新增 `LocalPick(CombatActionType act)`：界面按钮调它，写 `_pick` 并置 `_pickReady`。

## 界面
- 新文件 `Net/NetPickUI.cs`：`ArenaOverlay.DrawNetPickBar(vw, vh)`，`ArenaUI.cs` 在 `DrawBattleBar(vw, vh);` 之后调用。`WaitingPeer` → 「第 N 回合：等对方出招…」；`WaitingPick` → 「第 N 回合：轮到你出招（模式）　建议：X」+ 五个按钮（捅人 / 暗器 / 嘴砲 / 絕招 / 備揍），按 `CanUseAttackAction` / `CanUseWeaponAction` / `CanUseTalkAction` / `CanUseUltimateAction` / `CanUseBlockAction` 过滤可用的招，建议那招用 `ButtonOn`。
- `Net/NetUI.cs`：标题栏加「教程：开/关」（`win.xMax-226f`，106×32）；左列「开始对战」下方加「对战模式（房主开局前选）」2×2 按钮（`DrawModeBtn`），客端与对局中改为只读「本局模式：…」；末尾 `DrawNetHelp`（720×640，`UiTheme.Place(..., "nethelp")` + `GUI.BeginScrollView`，行高 24）。教程正文 40 行在 `NetHelpLines()` 里，# 开头的行用 `SubTitle` 样式。

## 手操与统计
- `ArenaRuntime.AutoPick`：`if (!NetBattle.LocalManualSide) ReportAction("L", result.Action);`，之后 `if (NetBattle.LocalManualSide) ReportAction("L", result.Action);` —— 战报按玩家真正点的招记。
- 瑞笙「连续備揍随机换招」的条件末尾加 `&& !NetBattle.LocalManualSide`，避免把手操选择随机掉。
- `SetManual(bool on)` 的联机分支文案改成「联机对战的手操由房主在联机面板里选模式（自动 / 房主手操 / 客端手操 / 双方手操），开局后不用再点这个按钮」，且强制 `on = false`。

## 测试
- `tests/net/SessionTest.cs` 新增 `ManualFlow()`：房主手操下跑完整 `Exchange`，循环里检测 `NetBattle.WaitingPick` → `LocalPick(嘴砲)`，断言发出的 `MsgRound` 动作是嘴砲、`own.Action` 被改写、对端出招照样注入、结束后 `WaitingPick` / `WaitingPeer` 都为 false、`ModeBothManual` 时两边都是手操侧。
- Stubs 的 `Plugin.Version` 从写死的 "4.23.96" 改成 "4.23.98"（握手校验版本：改版本号忘了改桩件会让 `State` 直接 Off、5 条断言全挂）。
- `bash run_tests.sh` → engine / conditions / net 全绿（net = 协议 27 项 + SESSION OK）。

## 验证
- `"C:/Program Files/dotnet/dotnet.exe" build -c Release -t:Rebuild`（`D:/lomcricket/mod/CricketArena`）0 警告 0 错误。
- 版本：`Plugin.cs:17` = "4.23.98"。
- 稳定版未动：`release/rollback/CricketArena.dll` 仍是 4.23.95（1071104 字节 `55FB29A6…98D02347E`）。

# v4.23.97 开发版（联机按钮挪到标题栏 + 樱花映射异地联机）

发布：2026-12-05（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.23.97.zip`（1027591 字节，SHA256 `0EEC29F9D7573BFF8112FB7CD1E2F958DBF552D27711E945827134AC9AEE41EC`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1100800 字节，SHA256 `50ff32971f6ebc91dcd79ca4cbda1703a4fcda259141e3d5199d17a8e7b5ed89`）
- README.txt：172148 字节，SHA256 `18756e2f85824daca46594c36214a9fe3e8b8e91dead0ecc1a6a7d0ced670508`（四处一致，首行「电子斗蛐蛐（活侠传 Mod）v4.23.97 开发版（2026-12-05，联机测试版；正式稳定版仍是 4.23.95）」）
- 回退目标 = 4.23.95（未变）：`release/rollback/CricketArena.dll`（1071104 字节，`55FB29A6…98D02347E`），`rollback.ps1` 未动

## 界面：联机按钮挪到标题栏
- 原位置是底栏 `win.x + win.width - 352f`（夹在 存档 / 规则 / 界面 之间，不显眼）。现在挪到标题栏按钮行最左：`win.xMax - 968f`，180×32。
- 同一排四个旧按钮各缩到 180 宽并右移让位：发令枪 `-980f/220f` → `-776f/180f`、连战 `-740f/220f` → `-584f/180f`、锦标赛/退出锦标赛 `-500f/220f` → `-392f/180f`（两处）、赛制 `-260f/240f` → `-200f/180f`；五个按钮右端对齐 `win.xMax - 20f`，间隔 12px。
- 按钮文字仍是 `"\u2060联机"`（U+2060 word-joiner 前缀，和别的按钮一致，用于避免 UI 主题首字被吞）。

## 适配樱花映射（SakuraFrp 内网穿透）
- 面板重写为「联机对战（局域网 / 樱花映射）」双列布局；新增「映射地址」输入框（樱花给的 `节点域名:端口`）与「复制邀请」按钮。
- `NetLink.Connect(host, port, timeoutMs)` 重写：支持域名（`Dns.GetHostAddresses` 只取 `AddressFamily.InterNetwork`，解析失败报「域名解析失败：host（原因）」/「…没有 IPv4 地址」），多地址共享一个 15 秒总预算，不让每个地址各等满。
- `NetLink.ExplainConnect(SocketException, host, port)` 把 SocketError 翻成人话（对方没开房 / 找不到地址 / 隧道没启动 / 网络不通）。
- `NetProto.ConnectTimeoutMs = 15000`；`NetSession` 握手超时 8 → 25 秒。
- `NetSession._lastInbound` + Tick 里 30 秒静默判定，解决「frp 隧道静默掉线但 TCP 状态还是已连接」。

## 验证
- `dotnet build -c Release -t:Rebuild`：0 警告 0 错误（DLL 1100800 字节）。
- `run_tests.sh`：engine（size 4/8/16）`failures=0` + ALL OK；conditions 九组 ALL OK；net 协议 27 项 + 会话端到端 SESSION OK → ALL OK。
# v4.23.96 开发版（局域网联机对战）

发布：2026-12-05（开发版；正式稳定版仍是 4.23.95）

- 开发包：`CricketArena_4.23.96.zip`（1025459 字节，SHA256 `57EA97F093E9092D81997D840E4EEB6B3C95B8E285ACA9CC33AB0E5529BE21DC`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1097216 字节，SHA256 `84a38f97ee46a4bc488797fad2767449af0eee495fa5913b441a87703b3136fd`）
- README.txt：170562 字节，SHA256 `c846960a9eba4d14298f3cfc142581a30804183a7ff44caab2fccc1deaa94aac`（四处一致，首行「电子斗蛐蛐（活侠传 Mod）v4.23.96 开发版（2026-12-05，局域网联机测试版；正式稳定版仍是 4.23.95）」）
- 回退目标 = 4.23.95（未变）：`release/rollback/CricketArena.dll`（1071104 字节，`55FB29A6…98D02347E`），`rollback.ps1` 未动

## 新增：局域网联机对战

1. 竞技场配置界面底部工具条最右新增「联机」按钮，面板分「开房 / 找房 / 手动连接」三块。
2. 房主「开房」启动 TCP 监听（默认 47778），并每秒往 UDP 47777 广播一次自己的房间名与端口；对方面板里的「局域网房间」列表实时显示，4 秒没再听到就自动消失。
3. 手输 `地址:端口` 始终保留作兜底（AP 隔离、跨网段、防火墙拦广播时用）。
4. 握手交换名字与 `Plugin.Version`：版本不一致直接断开并提示「版本不一致：对方 x，本机 y」；另有 8 秒握手超时，不会卡死在「连接中」。
5. 握手成功后自动互发队伍配置行（`ArenaData.BuildToLine`），双方各自用自己的左右两侧开打，视角上「我」总在左。
6. 同步模型 = **房主权威 · 回合粒度**（不是帧同步，也不是 lockstep）：每回合房主先算双方出招与血量，发 `MsgRound{side, round, action, hpOwn, hpPeer, stOwn, stPeer}`；客端先上报自己这回合的出招，再照抄房主的包演出，等双方都到下一回合再继续。
7. 出招强制：房主把对方出招写进 `CombatManager._enemyActionResult`，客端同法，保证同一回合两边打出的招完全一致；血量按房主的数值注入（差 ≤2 不重写，避免抖动）。
8. 联机期间强制自动出招：`ArenaRuntime.SetManual(true)` 会被拒并提示「联机对战中双方都是自动出招（手操会跟对面回合错开）」，否则两边回合对不上、对面干等 6 秒。
9. 局末由房主发 `MsgEnd`（含胜负），客端按房主口径结算；连接随即关闭，同一房间里再打一局需要重新开房。
10. 断线：对方 `bye` / 连接断开都会让会话回到 Off 并提示，不会卡在战斗中。
11. 协议：`NetProto` 帧 = 4 字节长度前缀 + 8 字节头（消息号 u16 / 协议版本 u16 / CRC32 u32）+ 负载，单帧上限 64KB；入站包全部 try/catch + 长度校验。
12. 代码新增 `D:\lomcricket\mod\CricketArena\Net\` 九个文件（`NetProto.cs`、`NetLink.cs`、`NetRooms.cs`、`NetSession.cs`、`NetBattle.cs`、`NetGlue.cs`、`NetUI.cs`、`NetPatches.cs`）；旧的 `ArenaNet.cs` / `ArenaNet.Relay.cs` / `ArenaRuntime.Net.cs` / `ArenaUI.Net.cs` 仍留在 `CricketArena.csproj:50` 的 `Compile Remove` 里不参与编译。

## 修复

1. **帧格式两处致命错**：`NetProto.Frame` 把负载写到数组末尾之外（任何非空负载都抛 `ArgumentException`，握手第一个包就崩）；CRC 把 CRC 字段自己也算进去（`TryParse` 永远校验失败）。已改成只对「消息号 + 版本 + 负载」算 CRC，并按 8 字节 body 头重新布局。
2. **8 字节空负载帧被误判**：`NetLink` 用 12（含 4 字节长度前缀）当下界，空负载帧直接断开；改用 8 字节 body 头长。
3. **`NetSession.Tick` 空引用**：处理「对方 bye / 结算」这类会把连接置空的消息后仍继续用 `Link`，联机一结束就每帧抛 NRE。改用局部引用，连接被换掉就立刻返回。
4. **客端结算被去重挡掉**：客端自己先打完时置了「本场已结算」标记，房主的 `MsgEnd` 紧随其后到达会被 6 秒去重挡掉 → 客端永远停在战斗中。现在延后结算时把标记退回去。
5. **手操与联机冲突**：手操模式下两边回合必然错开，现在联机期间直接拒绝开手操。
6. **`NetReader.Str` 截断**：读字符串越界时把游标推到末尾，后续字段一律读默认值，不再继续解析错位数据。

## 验证

- `tests/net` 协议层 27 项：帧长前缀、CRC、版本校验、越界读取不抛异常、截断字符串、空负载帧、坏 CRC / 坏版本 / 太短帧拒绝、超长负载拒绝、真实 TCP 环回（含 60KB 大包）、断线检测。
- `tests/net` 会话端到端（本进程只跑一方，另一方用裸 TCP + 手写协议扮演）：房主链路走「开房→接受→握手→收队伍→开战→上报出招→收对招→`Exchange` 强制对方出招→结算」，客端链路走「连房→握手→自动报队伍→收开战→`Exchange` 照抄房主血量→收 `MsgEnd` 收场」。
- engine（size 4/8/16）、conditions 九组同时全绿；`dotnet build -c Release -t:Rebuild` 0 警告 0 错误。
# v4.23.95 正式稳定版（2026-12-05 晋升，赛后奖励只发给还有下一场的队伍）

发布：2026-12-05（晋升为正式稳定版，回退目标 = 4.23.95 本身）

- 稳定包 / 开发包（同一份）：`CricketArena_4.23.95_stable.zip` / `CricketArena_4.23.95.zip`（1012288 字节，SHA256 `A37790DEFB6CEF973587F7DA1C419DA1D8726371AF31524E9E984DF280877C2C`，11 项，包内 rollback = 4.23.95）
- DLL：`CricketArena.dll`（1071104 字节，SHA256 `55fb29a620d73dbb45ab7a647155d9a1d7db714e6062f33f82668c098d02347e`）
- README.txt：168739 字节，SHA256 `27515AED7D35CBC26F0AF39FA8CD0B466A98B00AA3725E8EF14991194C54A9D7`（三处一致，首行「电子斗蛐蛐（活侠传 Mod）v4.23.95 正式稳定版（2026-12-05 晋升，回退目标同）」）
- 分享包：`CricketArena_4.23.95_分享版.zip`（501485 字节，SHA256 `A853DEB3EC85B72876690AA536FD6D505CCB98F52DD60ECCDA61D2B4EB40550B`，14 项；包内 DLL 4.23.95、`更新内容.txt` 头部 v4.23.95 / 上一稳定版 v4.23.93）
- 回退目标 = 4.23.95 本身：`release/rollback/CricketArena.dll`（1071104 字节，`55fb29a620d73dbb45ab7a647155d9a1d7db714e6062f33f82668c098d02347e`，与主 DLL 相同）；`rollback.ps1` 顶部文字已改成 `=== 回退到 v4.23.95 稳定版 ===`

## 晋升稳定版（2026-12-05）

1. `release/rollback/CricketArena.dll` 换成 4.23.95（1071104 字节，`55FB29A6…98D02347E`）；
2. `rollback.ps1` 顶部文字改成 `=== 回退到 v4.23.95 稳定版 ===`（1330 字节，`60F0B677…8BB313`）；
3. 重新打包：包内 `rollback/CricketArena.dll` 已是 4.23.95，`CricketArena_4.23.95.zip` 与 `CricketArena_4.23.95_stable.zip` 同一份（1012288 字节同哈希）；
4. 包内 `CricketArena/README.txt` 首行改成「v4.23.95 正式稳定版（2026-12-05 晋升，回退目标同）」，同步到 release / 工作区 / 游戏插件目录三处；
5. 游戏 `BepInEx/plugins/CricketArena/CricketArena.dll` 也是 4.23.95（1071104 字节同哈希）；
6. 分享包同步升到 4.23.95：`CricketArena_4.23.95_分享版.zip`（501485 字节，`A853DEB3…EB40550B`，14 项），包内 DLL / `更新内容.txt` / `MOD介绍.txt` / `README.txt` 全部换成 4.23.95 的内容。

## 清理旧版本（2026-12-05）

按「清理 11 月 26 日之前的 MOD 版本」删掉 **158 项 / 84.2 MB**：

- `D:\lomcricket\release` 与工作区两份：4.19.2 ~ 4.23.40 的全部包（含各版本的 `_stable` / `_上架版` / `_分享版`），共 153 个 zip；
- `D:\lomcricket\_stable_backup_4.17.5 / _4.21.3 / _4.21.8 / _4.23.18 / _4.23.32` 五个旧稳定 DLL 备份目录；
- 保留：4.23.41 起的所有包、`_stable_backup_4.23.39 / _4.23.69 / _4.23.81`、`rollback\`（= 4.23.95）、安装 / 卸载 / 回退脚本、`share\` 与 `publish\` 打包工作目录。

## 需求

用户反馈（截图：锦标赛对阵图的「赛后奖励 04 vs 03 · 败者组第 1 轮」，以及总决赛结算里的「胜方 02 / 败方 01（安慰奖）」）：

1. 锦标赛里「某人物、队伍失去对战机会」以及「锦标赛结束」时仍然会拿到赛后奖励 —— 04 在败者组第 1 轮被淘汰后照样拿安慰奖，总决赛打完双方还各发一份。
2. 锦标赛补人（人数不够自动补位）会把主角赵活补进 AI 队伍。

## 修复

### 赛后奖励按「还有没有下一场」发放

- `Tournament.cs` 新增 `public bool HasPendingMatch(int team)`：遍历 `Matches`，还有 `m.Winner < 0 && (m.A == team || m.B == team)` 就说明这队还有没打的比赛。`Report(...)` 报告时已经立刻把晋级方 `Put` 进 `WNext` / `LNext`，所以报告完再问是准的。
- `ArenaRuntime.Tournament.cs` 新增 `public static bool TeamHasNextMatch(TournamentEngine e, int team)`：`e == null || e.Finished` → `false`；`Format == Swiss` 且 `e.SwissRound < e.SwissRoundsTotal` → `true`；`Format == GroupsKnockout && !e.KoPhase` → `true`；其余走 `e.HasPendingMatch(team)`。
- `ArenaRuntime.Play.cs` `BuildRewards(winnerTeam, loserTeam, matchLabel)` 算出 `winHasNext` / `loseHasNext`：败方没下一场（被淘汰）不发安慰奖，窗口写「本场打完就出局了，不再发安慰奖」，日志 `[tour] reward consolation skipped team=… — 已经出局`；胜方没下一场（本届最后一场）整段奖励跳过，写「本届赛事到此结束，本场不再发赛后奖励」，日志 `[tour] reward skipped team=… — 本届已经没有下一场`。新增 `RewardLoseSkipped` 标记，`ClearRewardInfo` 里复位。
- `ArenaUI.Play.cs` `DrawRewardSummary`：被跳过时败方行写「：」而不是「（安慰奖）：」；玩法面板说明补「已经打完本届最后一场的队伍（被淘汰、或赛事已经结束）不再发 —— 发了也没有下一场能用。」

结果：单败赛制输一场即出局 → 只有胜方还能拿奖励、安慰奖不再出现；双败赛制的败者组队伍照常发。

### 锦标赛不再补进主角

- `ArenaRuntime.Tournament.cs` `BuildTeams(bool allowFill)`：候选人用尽时原来退回 `DefaultLeftId()`，而它取 `ArenaData.Characters[0].Key`（按 `BaseName` 序数排序），赵活排第一就把主角补进 AI 队伍。现改用新增的 `AnyNonPlayerCharacter()`，挑不到就留空并 `LogWarning("[tour] slot N 补不出人：角色都用完了（也不会补赵活）")`。
- 同一方法末尾加兜底剔除：任何来源（手选 / 抽签 / 补人 / 旧配置）混进来的 `ArenaData.PlayerKey` 都被 `Members.RemoveAll(...)` 剔掉并记日志。

## 验证

- `dotnet build -c Release -t:Rebuild` → 0 警告 0 错误。
- `run_tests.sh`：engine 新增 `PendingMatch(size)` 用例（单败 / 双败 × 100 seed × size 4/8/16，断言出局队伍立刻没有待打比赛、胜方一定有下一场、赛事结束时冠军与决赛败者都没有），`failures=0` ALL OK；conditions ALL OK；net ALL OK。

# v4.23.94 开发版（修了一批会悄悄吃掉数据的 bug）

发布：2026-12-05

- 交付包：`CricketArena_4.23.94.zip`（1008203 字节，SHA256 `34e87564cc34f0d4f96874b3b9434b6b796e68a9665e2b95b191e1bc6d33ea9f`，11 项，包内 rollback 仍是 4.23.93 稳定版）
- DLL：`CricketArena.dll`（1069568 字节，SHA256 `c4eebf92a466455257d8316846b53f8c173da41aa3ad726852de7ed8900159ff`）
- README.txt：167498 字节，SHA256 `a748b6118d9a9ef6723dab1bdf7b17fc20b9db51b0757a8984a3488ed4a12f72`（三处一致，首行「电子斗蛐蛐（活侠传 Mod）v4.23.94 开发版（2026-12-05）」）
- 回退目标仍是 4.23.93：`release/rollback/CricketArena.dll`（1065472 字节，`cde2f94f970e462d41e4686d13be9f04271d20754ced8fde041de32966768c76`，未改动）；`rollback.ps1` 未改动

## 修复

### 数据层（会悄悄吃掉存档）

- `ArenaData.Slots.cs` `LoadSlots`：空行被 `continue` 跳过且不推进槽号 → 中间有空槽时后面的存档位整体前移，保存后错位落盘且不可逆。改为「`#` 注释跳过、`i2 >= SlotCount` 跳出、空行 = 空槽占位（`i2++`）」
- `ArenaData.cs` `ToSaved` / `SavedLine` / `ParseSavedLine` / `BuildFromSaved`：存档行补 `DisabledTalents` 与 `DisplayName` 两列（16 → 18 列，旧档按空列表/空串读，向后兼容）。原来存完再读回，自带天赋会复活并挤掉手选天赋
- `LoadSavedBuilds` / `LoadMatchups` / `LoadPresets`：解析失败的行不再静默丢弃，改为局部列表 + `dropped` 计数 + `_savedBuildsLoadFailed` / `_matchupsLoadFailed` / `_presetLoadFailed` 置位 + `BackupBrokenFile`，避免下一次保存把文件写空；也不再先清空内存再解析
- `PersistSavedBuilds` / `PersistMatchups` / `PersistPresets` / `PersistSlots`：`void` 吞异常 → 返回 `bool`；`SaveCustomBuild` / `SaveMatchup` / `SavePreset` / `DeletePreset` / `SaveSlot` / `ClearSlot` 失败时回滚内存并返回 `false`（界面不再「提示已保存但磁盘没写」）

### 运行时

- `ArenaRuntime.Live.cs` 新增 `LiveOwnerCtl(bool left, string key)`：勾了「对对方」的词条，战斗中改份数时挂到对手身上、取消时也能从对手身上摘掉（原来一律按自己一侧取 ctl）
- `ArenaRuntime.Specials.cs` `CheckOnceTriggered(ctl, build, side)`：「对对方」的一次性词条不再被自己一侧的空探测误判为已触发、进而在下一场被跳过
- `Patches.cs` 新增 `Patch_SmokeLeftPrefab.RestoreAll()`，在 `ResetSessionFlags()` 里调用：离开竞技场后共享 `CombatVFXItem` 的 Prefab / Position 能还原
- `Patches.cs` `Patch_CustomKnife`：`new GameObject` 之后抛异常会泄漏，catch 里补 `Destroy`
- `Plugin.cs` `SetSaveGuard`：逐条 try/catch + 幂等判断，`failed == 0` 才置 `_saveGuardOn`，不再半挂半摘永久卡住
- `ArenaRuntime.cs` `EnterArena`：加 `if (Enabled || _inArenaSession) return;` 重入保护（原来几帧内二次触发会把 `_savedSceneKey` 覆写成 CricketArena）
- `ArenaRuntime.cs` 异常离场分支：补 `psmOut.SetSceneKey(_savedSceneKey ?? "")` 与 `SetNextScene(...)`
- `ArenaRuntime.cs`：`_heldTimeScale = Time.timeScale;`（原来写 NaN，离场还原倍速是死代码，恒回 1×）
- `ResetSessionFlags()`：补 `SeriesPending = false; SeriesOver = false; _seriesDeadline = 0f;`
- `PrepareAndApply`：`_arenaRounds = 1;` 后补 `_blockStreak = 0;`（跨场连败不再累计）
- `ArenaData.cs` 背景图时序：`_spriteGen` 世代号 + 回调校验，`ReleaseSpriteHandles()` 之后晚到的加载回调不再把已释放 Sprite 写回 `scene.Back`

### 界面

- `ArenaUI.cs` 新增 `TextInputFocused()`：`_tournamentSetup` 下按 R 不再重建阵容、回车不再直接开赛（文本输入框有焦点时让路）
- `ArenaUI.cs` 新增 `BuildCacheId(FighterBuild)`：列表缓存键带 build 身份哈希，左右同角色时不再串数据
- `ArenaUI.cs` `modalOpen` 补 `_presetWindow`；`ResetUiState` 补复位 `_presetWindow` / `_presetTab` / `_rulesPanel` / `_radarOpen`；`SetTalent` 按 `MaxLevel` 夹紧
- `UiTheme.cs` `KeyPressed`：`GUI.GetNameOfFocusedControl()` 非空时不出快捷键（输入框里按 Esc 不再关窗 / 切暂停）
- `ArenaUI.Play.cs` `OpenPlayPanel` 复位 `_playBookScroll`

### 赛程 / 奖励 / 文案

- `Tournament.cs` `BuildKoPhase`：小组赛出线者改成种子交叉配对，首轮不再永远同组 1 v 2
- `Tournament.cs` `ChampionLabel` / `WriteChampionHonor`：用 `Teams.Count` 而不是被 `koSize` 覆盖的 `Size`，16 人小组赛不再记成「八强冠军」
- `Tournament.cs` `CurrentRoundLabel`：循环赛用 `Current.Round + 1`，不再恒显示「第 1 / N 轮」
- `ArenaRuntime.Tournament.cs` `TeamSignature()`：加入 `TeamCustomName`，改队名后对阵图预览不再命中旧对象
- `ArenaRuntime.Play.cs` `BookRewardOf(info, full)`：「只加 1 级」的安慰奖改为增量哨兵 `-1`，`ApplyRewardTo` / `RewardHelpful` 按 `haveBook + 1` 结算（原来写死绝对 1 级，队员会这本书就判满）
- `ArenaRuntime.Play.cs` `MakeSpecialReward` / `MakeSupportReward`：删掉按队长一人判满的 `return null`，队长满额后整队仍会出该类奖励
- `ArenaRuntime.Play.cs` `ToggleRewardPoolEntry`：取消到 0 项时不再翻转成「全部勾上」，改为至少保留一项并提示
- `ArenaRuntime.Play.cs` 发奖张数：`picks = Mathf.Min(Mathf.Clamp(RewardWinCount,1,2), pool.Count)`，奖池只够 N 张时在 `RewardWinLine` 里注明
- `ArenaRuntime.Play.cs` `AddHonorEntry`：写盘成功后才写内存
- `ArenaRuntime.Rules.cs` `ChainHealLabel`：0 → 不回血、≥100 → 回满、50 → 回一半、其它 → 回 N%

## 验证

- `dotnet build -c Release -t:Rebuild`：0 警告 0 错误
- `tests/engine`（强制重建后 `--no-build`，参数 4）：size 4 / 8 / 16 全部 `failures=0` + ALL OK
- `tests/conditions`：九组 ALL OK（为此在 `tests/conditions/Stubs.cs` 补了 `FighterBuild.SpecialFoe`、`CombatManager.PlayerAction/EnemyAction`、桩 `ArenaRuntime.LeftBuild/RightBuild`）
- `tests/net`：九项 OK + ALL OK
- 四处 DLL 同哈希、三处 README.txt 同哈希；包内 11 项齐全，rollback 未动
# v4.23.93 正式稳定版（2026-12-05 晋升）

发布：2026-12-05

- 本版由开发版晋升为正式稳定版：回退目标、回退脚本与稳定包全部指向 4.23.93 本身
- 交付包：`CricketArena_4.23.93_stable.zip` = `CricketArena_4.23.93.zip`（1004284 字节，SHA256 `f4e04d4c4ec20ce865620392652b0fc55e405690d3e0ec7fae7b0e10f6dfc5a3`，11 项，包内 rollback DLL 已换成 4.23.93）
- DLL：`CricketArena.dll`（1065472 字节，SHA256 `cde2f94f970e462d41e4686d13be9f04271d20754ced8fde041de32966768c76`）
- README.txt：162423 字节，SHA256 `860cfaae11fafe9d1edb6ca2deff68d095b7fb814442d64b44ec612748b75df`（三处一致，首行「电子斗蛐蛐（活侠传 Mod）v4.23.93 正式稳定版（2026-12-05 晋升，回退目标同）」）
- 回退目标 = 4.23.93：`release/rollback/CricketArena.dll`（1065472 字节，同上哈希）；`rollback.ps1` 第 2 行 `=== 回退到 v4.23.93 稳定版 ===`（1330 字节 `6009ce5b…5c9ea2bf`）
- 旧稳定版 4.23.81（1050624 字节 `b495f774…d6df9dfa`）与旧 `rollback.ps1` 已备份到 `D:\lomcricket\_stable_backup_4.23.81\`
- 分享包：`CricketArena_4.23.93_分享版.zip`（498512 字节，`a9e1c4d14855cff9090189ff18ae9a286d724da5190e6d964b3c3b6f32f7e49c`，14 项；`更新内容.txt` 头部改成本包版本 v4.23.93 / 上一稳定版 v4.23.81，补了 4.23.82~4.23.93 共 12 条要点）
- 验证：五处 DLL 一致、三处 README.txt 一致、四个 11 项包同哈希、分享包 14 项、四份文档 BOM+CRLF、source 42 个 .cs 同步；`dotnet build` 0 警告 0 错误，engine size 4/8/16 与 conditions / net 三套测试全绿
# v4.23.93 开发版（奖池设置只在赛后奖励开着的时候出现）

发布：2026-12-05

- 交付包：`CricketArena_4.23.93.zip`（998263 字节，SHA256 `8193d8b0975fe52e954a9c9ae6d9dd200aa64b5e6217421fc2839047ea95d22a`，11 项，包内 rollback 仍是 4.23.81 稳定版）
- DLL：`CricketArena.dll`（1065472 字节，SHA256 `cde2f94f970e462d41e4686d13be9f04271d20754ced8fde041de32966768c76`）
- README.txt：162271 字节，SHA256 `9e5bd8ecc54f9ab54b5405492daae2c2a6a35857c62cf29c9161787db2e8f74c`（三处一致）
- 回退目标仍是 4.23.81（`release/rollback/CricketArena.dll` = 1050624 字节，`b495f7747c1789853d35b8369ce3708ab7ff1d343ddfda34a63056c7d6df9dfa`，未改动）

## 新增

- `ArenaUI.Play.cs` 的 `DrawPlayPanel` 新增 `bool rwOn = ArenaRuntime.RewardCards;`，奖池整块（三类开关 / 奖励名单 / 本届内不重复）与奖励档位整块（胜方 N 张 / 安慰奖开关与力度）都包在 `if (rwOn) { ... }` 里
- 关掉时只画一行提示：「赛后奖励现在是关的，奖池设置先收起来；把上面第一项「赛后奖励」打开就会出现。」
- 窗口高度跟随开关收窄：`poolH = rwOn ? (28f + 36f + 26f + 138f + 36f) : 44f`、`ruleH = rwOn ? 250f : 160f`，关掉后不留一大片空白

## 说明

- 发奖逻辑本来就在 `ArenaRuntime.Play.cs:385` 的 `if (!RewardCards) return;` 处提前返回，关掉后这些设置不生效，藏起来不会改变行为
- 设置仍然存在 ui.cfg（`rewardpoolbooks` / `rewardpoolspecials` / `rewardpoolsupports` / `rewardbooks` / `rewardspecials` / `rewardsupports` / `rewardnorepeat` / `rewardwincount` / `rewardconsolation` / `rewardconsolationfull`），关掉再打开原样恢复
- 回合上限、两场之间回血跟发奖无关，一直显示；条件系统、赛制逻辑、结算窗口都没动

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误
- `tests/engine`（强制重建后 `--no-build`）：size 4 / 8 / 16 全部 `failures=0` + ALL OK
- `tests/conditions`：九组 ALL OK；`tests/net`：25 项 ALL OK
- 三处 DLL / README.txt 一致；source 42 个 .cs 同步；包内 11 项齐全，rollback 未动
# v4.23.92 开发版（词条和助战的奖池也能一样一样挑了）

发布：2026-12-05

- 交付包：`CricketArena_4.23.92.zip`（997869 字节，SHA256 `c67e0dc673d2a5ad80412661c9d8031fcb70aabc24aa8de3da6d276ff33acbdc`，11 项，包内 rollback 仍是 4.23.81 稳定版）
- DLL：`CricketArena.dll`（1065472 字节，SHA256 `3705ab37c803aa9b0571a3883d4e3b08f1980f21bc68521fd653dd4098c46cf9`）
- README.txt：161468 字节，SHA256 `5965dd7556a896352843364efd42590b465cda75ef5a58dbe30de4f3254c8c7e`（三处一致）
- 回退目标仍是 4.23.81（`release/rollback/CricketArena.dll` = 1050624 字节，`b495f7747c1789853d35b8369ce3708ab7ff1d343ddfda34a63056c7d6df9dfa`，未改动）

## 新增

- 词条 / 助战也能逐项挑：`ArenaRuntime.Play.cs` 新增 `RewardSpecialFilter` / `RewardSupportFilter`（`HashSet<string>`，空集合 = 全部），与 4.23.90 的 `RewardBookFilter` 对称
- 候选来源统一：新增 `RewardSpecialCandidates()` / `RewardSupportCandidates()`，`MakeSpecialReward` / `MakeSupportReward` 改从这两个函数取（原来直接遍历 `ArenaData.Specials` / `ArenaData.Supports`）
- 名单通用接口：`RewardFilterOf(int kind)` / `RewardPoolEntries(int kind, List<string> ids, List<string> names)` / `RewardPoolAllowed(int, string)` / `ToggleRewardPoolEntry(int, string)` / `ResetRewardPoolKind(int)`，kind 0 = 武学、2 = 词条、3 = 助战
- 界面：奖池区改成「武学 / 词条 / 助战」三个页签（`_poolPickKind`），三个页签共用一块 132 高滚动列表，条目多也不会把窗口撑破；切页签滚动位置归零
- 助战名显示：新增 `SupportShortName(SupportInfo)`，从 `Desc` 的「名字：说明」取前半段、截 14 字

## 说明

- 新增 2 个 ui.cfg 键：`rewardspecials` / `rewardsupports`（逗号分隔 `Key`）；改名或删档时集合为空即回到「全部都会抽到」
- 勾选语义与武学书单一致：第一次动手先把全部摊开再摘一项，勾满总数就清空回「全部」，不会出现「一类都抽不到」
- 这一类不在奖池里（`RewardPoolSpecials` / `RewardPoolSupports` 关掉）时名单照样能勾，界面会写「这一类现在不在奖池里，勾上面的 XX 才会抽到」
- 武学书单的键（`rewardbooks`）和行为完全不变，老配置照旧

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误
- `tests/engine`（强制重建后 `--no-build`）：size 4 / 8 / 16 全部 `failures=0` + ALL OK
- `tests/conditions`：九组 ALL OK；`tests/net`：25 项 ALL OK
- 三处 DLL / README.txt 一致；source 42 个 .cs 同步；包内 11 项齐全，rollback 未动
# v4.23.91 开发版（玩法窗口能设回合上限、奖励档位和两场之间回多少血了）

发布：2026-12-04

- 交付包：`CricketArena_4.23.91.zip`（996371 字节，SHA256 `2d8c8920b6713e6e1d80d7925554ef47b9a4aeb606ad939137ba03288ad09fe9`，11 项，包内 rollback 仍是 4.23.81 稳定版）
- DLL：`CricketArena.dll`（1062912 字节，SHA256 `a01a2949d9edb57757c66d1eceb91117f4554bafbcb690d5deab332dc7e83162`）
- README.txt：160415 字节，SHA256 `e40fb935b4dfe6ec577fefe6708bbedb572ab0244520ebb23d1fb43c3a0ef36e`（三处一致）
- 回退目标仍是 4.23.81（`release/rollback/CricketArena.dll` = 1050624 字节，`b495f7747c1789853d35b8369ce3708ab7ff1d343ddfda34a63056c7d6df9dfa`，未改动）

## 新增

- 回合上限进玩法窗口：`RoundLimitList` 加 20 回合档（`{ 0, 20, 30, 50, 100 }`），玩法窗口一排按钮直接设；判定仍是 `ArenaRuntime.cs:230` 调用的 `CheckRoundLimit()`，与「玩法与规则」窗口共用同一个 `RoundLimit`
- 奖励档位：`RewardWinCount`（1~2）/ `RewardConsolation` / `RewardConsolationFull`，配 `SetRewardWinCount` / `SetRewardConsolation` / `SetRewardConsolationFull`
- 胜方发多张：`BuildRewards` 的胜方块改成 `while` 循环，最多 `RewardWinCount` 张；每张从 `remaining` 候选里挑，`changed <= 0` 的（全队都满了）换下一张，标题用「；」拼进 `RewardWinLine`、`RewardWinGot` 每张一段
- 安慰奖力度：`BookRewardOf(BookInfo, bool full)` 与 `MakeBookRewardForTeam(ArenaTeam, bool full)` 重载，`full=false` 时 `Value = 1`（只升 1 级）；安慰奖关掉时 `RewardLoseLine` 写「本场没有安慰奖（玩法窗口里可以打开）」
- 两场之间回血：`ArenaRuntime.Rules.cs` 新增 `ChainHeal` / `ChainHealLabel()` / `SetChainHeal(int)` / `ChainHealHp(int hp, int max)`；`ArenaRuntime.cs` 三处 `CarryHealth` 赋值（右侧打穿左侧、左侧 1vN、主分支 `winner`）改用 `ChainHealHp`，日志 `[arena] chain heal = N`

## 说明

- 新增 4 个 ui.cfg 键：`rewardwincount` / `rewardconsolation` / `rewardconsolationfull` / `chainheal`
- 默认值与 4.23.90 完全一致（1 张 / 安慰奖开 / 满级 / 不回血），不改设置的话行为不变
- `ChainHealHp` 对 `max <= hp` 与 `ChainHeal <= 0` 原样返回，不会把血量算出界

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误
- `tests/engine`：size 4 / 8 / 16 三处 `failures=0` + `ALL OK`
- `tests/conditions`：九组 `ALL OK`
- `tests/net`：25 项 `ALL OK`

# v4.23.90 开发版（赛后奖励的奖池可以在玩法窗口里事先设置）

发布：2026-12-04

- 交付包：`CricketArena_4.23.90.zip`（994610 字节，SHA256 `dccc055363b3d6fdeab5921c1943b282cd0e51b305e35e9a683912f82dbe0ab4`，11 项，包内 rollback 仍是 4.23.81 稳定版）
- DLL：`CricketArena.dll`（1059328 字节，SHA256 `aa3443aedd6026dd3021b07f474d158e976ca7605fbdddefdf8afee3484f220e`）
- README.txt：159150 字节，SHA256 `a5613d150192afcd3a1c76fa0ca89caa36b0c70c71d2a9bac515cb538568382c`（三处一致）
- 回退目标仍是 4.23.81（`release/rollback/CricketArena.dll` = 1050624 字节，`b495f7747c1789853d35b8369ce3708ab7ff1d343ddfda34a63056c7d6df9dfa`，未改动）

## 新增

- 玩法窗口「赛后奖励」下新增奖池：`RewardPoolBooks` / `RewardPoolSpecials` / `RewardPoolSupports` 三类开关，`BuildRewards` 只把勾上的类型放进候选池
- 武学书单：`RewardBookFilter`（空集合 = 全部武学），`RewardBookCandidates()` 按它过滤 `ArenaData.Books`；`ToggleRewardBook()` 首次点击先把全部 Id 摊开再摘掉一本，勾满自动回到「全部」
- 本届内不重复：`RewardNoRepeat` + `HashSet<string> RewardGiven`，`PickFromPool()` 先挑没发过的，全发过一轮自动清空；`ResetRewardPoolGiven()` 在开新一届与取消赛事时清空

## 说明

- 新增 5 个 ui.cfg 键：`rewardpoolbooks` / `rewardpoolspecials` / `rewardpoolsupports` / `rewardbooks` / `rewardnorepeat`，与 `rewardcards` / `finalbo3` 一起持久化
- 空奖池文案分两种：「全队都满了」与「一类都没开」，避免静默不发
- 发奖时机、安慰奖、结算窗口显示逻辑未动

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误
- `tests/engine`：size 4 / 8 / 16 三处 `failures=0` + `ALL OK`
- `tests/conditions`：九组 `ALL OK`
- `tests/net`：25 项 `ALL OK`
# v4.23.89 开发版（小队赛后奖励发给整队 + 武学奖励满级）

发布：2026-12-04

- 交付包：`CricketArena_4.23.89.zip`（992587 字节，SHA256 `48dacef01900fad728458624db937602c31a79a89974dcdfd3dee4c66d656946`，11 项，包内 rollback 仍是 4.23.81 稳定版）
- DLL：`CricketArena.dll`（1054720 字节，SHA256 `1ed560c53d264fea19f843513ea0f7f31e58623085edcaceba071653a4cd4f29`）
- README.txt：158087 字节，SHA256 `2eb09c76d9bfb10ac4e6a9474526138fb466f4b02810cc513dea6b6700f87451`（三处一致）
- 回退目标仍是 4.23.81（`release/rollback/CricketArena.dll` = 1050624 字节，`b495f7747c1789853d35b8369ce3708ab7ff1d343ddfda34a63056c7d6df9dfa`，未改动）

## 修复 / 调整

- 根因：小队赛每输一场就把当场队员出队（`ArenaRuntime.cs:4544-4545`），`PersistSquadOrder()`（`ArenaRuntime.Tournament.cs:461` 的 `FinishSquadMatch`、`:486` 的 `TrySquadBo3`）拿这条被消耗过的队列回写 `e.Teams[...].Members` —— 整队被截成 1~2 人，下一场退化成单人赛，赛后奖励自然只发得给一个人
- `PersistSquadOrder()` 改走 `LineupOf(ChainLeft, _chainLeftSnapshot)` / `LineupOf(ChainRight, _chainRightSnapshot)`：`BeginChain()` 拍下的快照才是本场完整阵容
- 新增 `LineupOf(List<FighterBuild> live, List<FighterBuild> snapshot)`：快照里有非 null 项就用快照，否则退回 live；逐项 `Clone()`、跳过 null
- `MakeBookReward(FighterBuild)` 改为满级语义（`cur >= info.MaxLevel` 返回 null，否则 `BookRewardOf(info)`）
- 新增 `MakeBookRewardForTeam(ArenaTeam team)`：16 次随机尝试，挑一本「至少一名队员还没练满」的书
- 新增 `BookRewardOf(BookInfo info)`：`Value = Mathf.Max(1, info.MaxLevel)`，Title「武学：「X」练到满级」、Desc「整队每人都把这本书直接练到满级（N 级）」
- `BuildRewards` 两处调用改为 `MakeBookRewardForTeam`：败方安慰（`loseTeam`）与胜方候选池（`winTeam`）

## 说明

- 安慰奖同样按满级发放（要求是「武学奖励升到满级」，未区分主奖与安慰奖）
- 只改奖励发放与队伍名单回写；赛制判定、对阵表结构、条件系统未动
- 日志保留 `applied=lch/count` 便于核对覆盖人数

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误
- `tests/engine`：size 4 / 8 / 16 三处 `failures=0` + `ALL OK`
- `tests/conditions`：九组 `ALL OK`
- `tests/net`：25 项 `ALL OK`
# v4.23.88 开发版（条件说明重写成问答式 + 抽签「全部随机」）

发布：2026-12-04

- 交付包：`CricketArena_4.23.88.zip`（992015 字节，SHA256 `59363212dd02389db4056cfc80e4b88c69c1270ff1f6a4160ca25a9deee7fe8a`，11 项，包内 rollback 仍是 4.23.81 稳定版）
- DLL：`CricketArena.dll`（1054720 字节，SHA256 `b8f455856f5086cdc1e3406c1178b0a87958c00a4a15bbb6a1e9a752ed6de196`）
- README.txt：156815 字节，SHA256 `a2735641c77d720bd625272055301cec2df22580aa00c3ae18d41a346de5debc`（三处一致）
- 回退目标仍是 4.23.81（`release/rollback/CricketArena.dll` = 1050624 字节，`b495f7747c1789853d35b8369ce3708ab7ff1d343ddfda34a63056c7d6df9dfa`，未改动）

## 新增 / 调整

- 条件窗口说明整段重写：总纲一句（先定何时挂上、再定何时摘掉），下面 ①~⑦ 一条一问一答，`&` / `|` 各配一例（`hp<50&round>=3`、`hurt\|hp<20`）
- `ArenaRuntime.Play.cs` 抽出 `ApplyLotteryPermutation(int[])`（四张并行表重排 + `SyncSquadLeads()` + `MarkPreviewDirty()`），`ApplyLotteryOrder` 改为调它
- 新增 `ShuffleLotteryOrder()`：Fisher-Yates 洗 `TournamentSetup` / `TournamentSetupTeamNames` / `TournamentSetupBuilds` / `TournamentSetupTeams`，日志 `[tour] lottery shuffle n=…`
- `ArenaUI.Lottery.cs` 加 `_lotMode`、`StartLotterySpin(int, bool)`、`ApplyLotteryShuffle()`；底部按钮「抽一个 / 全部随机 / 关闭」，结果行显示首轮对阵
- 小队模式点「全部随机」顺带 `ShuffleSquadOrder()`，队内出场顺序一起打乱

## 说明

- 「抽一个」维持原行为（只定 1 号种子），「全部随机」才是整张表洗牌；两者可反复重抽
- 只动界面文字与排序，战斗、奖励、赛制判定未改

## 验证

- dotnet build：0 警告 0 错误
- tests/engine（size 4 / 8 / 16）、tests/conditions、tests/net 25 项全绿
- `tools/verify_4_23_88.py` 全项一致（三处 DLL、三处 README.txt、两处 zip 11 项、回退目标、四份文档 BOM+CRLF、source 42 个 .cs、DLL 版本串 4.23.88）
# v4.23.87 开发版（结算窗口的赛后奖励看不见 → 修好）

发布：2026-12-04

- 交付包：`CricketArena_4.23.87.zip`（991067 字节，SHA256 `f4618252e74ea2f32fd41dd0e5ba70a7fb470370d158d3feb82edcf27e9e72e6`，11 项，包内 rollback 仍是 4.23.81 稳定版）
- DLL：`CricketArena.dll`（1053184 字节，SHA256 `6b953684669b74850a658121f567dba72492f7d8bdd84c52cc4f0430c887d37a`）
- README.txt：155626 字节，SHA256 `ac65f5d7e7b998267bdd649714794a58d3dd41f19ea373a0c3970916f7a61ba6`（三处一致）
- 回退目标仍是 4.23.81（`release/rollback/CricketArena.dll` = 1050624 字节，`b495f7747c1789853d35b8369ce3708ab7ff1d343ddfda34a63056c7d6df9dfa`，未改动）

## 修复

- 结算窗口的「赛后奖励」整块看不见：`DrawRewardSummary` 用了深色底 + 墨色字（`UiTheme.Label` 的 `Ink`、`UiTheme.Small` 的 `InkSoft`），深底配深字等于没写；改成 `UiTheme.PaperLight` 底色 + 金色左条 + 上下分界线，字回到墨色
- 两行奖励改用 `UiTheme.SmallWrap` 自动换行；行高按剩余空间算（`Mathf.Clamp(avail * 0.5f - 2f, 16f, 26f)`），窗口矮也不溢出

## 验证

- dotnet build：0 警告 0 错误
- tests/engine（size 4 / 8 / 16）、tests/conditions、tests/net 25 项全绿
- `tools/verify_4_23_87.py` 全项一致（三处 DLL、三处 README.txt、两处 zip 11 项、回退目标、四份文档 BOM+CRLF、source 42 个 .cs、DLL 版本串 4.23.87）

# v4.23.86 开发版（赛后奖励覆盖所有赛制 + 结算窗口显示奖励）

发布：2026-12-04

- 交付包：`CricketArena_4.23.86.zip`（990652 字节，SHA256 `6bd3faee938df851d6c661da434e105b6ab5421961c0cba743c6bce173dce754`，11 项，包内 rollback 仍是 4.23.81 稳定版）
- DLL：`CricketArena.dll`（1053184 字节，SHA256 `4f9efa78edd8b3dbdd1547bdf0ab1e38f9b59799856fca68677af7f26d2f987b`）
- README.txt：154694 字节，SHA256 `6ab54edcbfac4b7a7c5143d43c6d85f7a5e7f3b15784245bb51835e1b83c41be`（三处一致）
- 回退目标仍是 4.23.81（`release/rollback/CricketArena.dll` = 1050624 字节，`b495f7747c1789853d35b8369ce3708ab7ff1d343ddfda34a63056c7d6df9dfa`，未改动）

## 新增 / 调整

- 发奖统一在 `ReportTournamentResult` 里：`BuildRewards(winnerTeam, loserTeam, playedLabel)` 紧跟 `e.Report(winnerTeam)`、在 `e.Finished` 之前，单败 / 双败 / 瑞士轮 / 循环赛 / 小组赛、单挑 / 小队、决赛场次全部覆盖
- `ArenaRuntime.Play.cs` 新增 `RewardMatchLabel` / `RewardWinLine` / `RewardWinGot` / `RewardLoseName` / `RewardLoseLine` / `RewardLoseGot` / `HasRewardInfo` / `ClearRewardInfo()`；原两参 `BuildRewards` 保留为转调
- `ArenaUI.Play.cs` 新增 `DrawRewardSummary(Rect r)`；`DrawResult` 按 `HasRewardInfo` 长高（锦标赛 720、普通 470）并画出奖励块

## 修复

- 小队赛中途换人后奖励发到了名单里的替补：`FinishSquadMatch` / `TrySquadBo3` 清 `ChainLeft` / `ChainRight` 之前先 `PersistSquadOrder()`，日志里「reward auto … got=」与开局「squad start」名单不再对不上
- 安慰奖日志补 `applied=N/M`，与胜方那行 `applied=…` 对照即可确认发给了几个人

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误
- `tests/engine`（size 4 / 8 / 16）：failures=0、ALL OK；`tests/conditions`：ALL OK；`tests/net`：ALL OK

# v4.23.85 开发版（条件说明改写 + 联机入口暂时收起）

发布：2026-12-04

- 交付包：`CricketArena_4.23.85.zip`（989337 字节，SHA256 `798493bb48960288a398a36b41d63f292d94443a2ac5460563dad646de495c2d`，11 项，包内 rollback 仍是 4.23.81 稳定版）
- DLL：`CricketArena.dll`（1050624 字节，SHA256 `1e6efaddf2479396da94c5da02325e51210232a2268403d9b6c60c60119f072f`）
- README.txt：152912 字节，SHA256 `241c218c306f65efc16b2bb92162c69da31db62a4208ccccf341e52b9be6d8`（三处一致）
- 回退目标仍是 4.23.81（`release/rollback/CricketArena.dll` = 1050624 字节，`b495f7747c1789853d35b8369ce3708ab7ff1d343ddfda34a63056c7d6df9dfa`，未改动）

## 调整

- `ArenaUI.cs` 条件窗口的输入说明重写：原来一行塞了 `&`、`,`、`|`、中文「或」，改成「同时满足用 `&` 连（也可写「且」）」「满足其一用 `|` 连（也可写「或」）」两条，各带一个例子，再补混写规则（先按 `&` 分组、组间 `|`）与三个例子
- `ArenaRuntime.cs` 两处报错文案同步改成「同时满足用 & 连，满足其一用 | 连」

## 移除

- 配置界面右上角「联机」按钮、`_netPanel` 相关分支（Esc 链、模态判定、面板分派）、`TryAuto` 里的 `TickNet()` 全部移除
- `CricketArena.csproj` 增加 `<Compile Remove="ArenaNet.cs;ArenaNet.Relay.cs;ArenaRuntime.Net.cs;ArenaUI.Net.cs" />`，网络代码不再编进 DLL（DLL 内已搜不到 `NetSession`）
- 源码与 `tests/net`（25 项）保留；恢复时删掉该行并把按钮接回即可

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误
- `tests/engine`（size 4 / 8 / 16）：failures=0、ALL OK；`tests/conditions`：ALL OK；`tests/net`：25 项 ALL OK
- `tools/verify_4_23_85.py`：source 同步、三处 DLL / README.txt、两处 zip 与 11 项、rollback 未动、四份文档 BOM+CRLF、DLL 版本串全项一致
# v4.23.84 开发版（陌生人中继房间 + 熟人邀请码）

发布：2026-12-04

- 交付包：`CricketArena_4.23.84.zip`（1000171 字节，SHA256 `511fed0bfafe4c1417c383d827d520c97aded7e4e02517c59385485d9e0b3dd1`，11 项，包内 rollback 仍是 4.23.81 稳定版）
- DLL：`CricketArena.dll`（1075712 字节，SHA256 `073133d097fb8b60530aae9c43eabecc5ae266e977e791d0309cb39a2f360548`）
- README.txt：151298 字节，SHA256 `d61a318f25b70e37dcab822679a9b622f4bf6f6e290ff3461bfdef8a7c80feb9`（三处一致）
- 回退目标仍是 4.23.81（`release/rollback/CricketArena.dll` = 1050624 字节，`b495f7747c1789853d35b8369ce3708ab7ff1d343ddfda34a63056c7d6df9dfa`，未改动）

## 新增

- `ArenaNet.Relay.cs`：`NetShare`（`CA1` 前缀 base32 邀请码）、`NetRelay`（TCP 中继：`reg` / `list` / `join` / `leave` 控制消息 + 撮合后的双向字节转发）、`NetSession` 中继部分（`StartRelayHost` / `StartRelayBrowse` / `StartRelayJoin`、`RelayMode` 四态、房间列表）
- `ArenaRuntime.Net.cs`：`Relay` 单例、`RelayStart` / `RelayStop` / `NetShareCode` / `NetRelayHost` / `NetRelayBrowse` / `NetRelayJoin`
- `ArenaUI.Net.cs`：联机窗口改双页签 720x620（`DrawNetDirect` / `DrawNetRelay` / `DrawNetStatus` / `DrawNetPick`），新增「复制我的地址」「生成邀请码」「用邀请码连」「连中继看房间」「在中继上开房」「在我这开中继」「进选中的房间」「关掉中继」
- `tests/net`：扩到 25 项（新增邀请码往返 / 域名 / 乱码、中继起服、开房拿号、房间列表、撮合 Ready、互认名字、转发出招、停服）

## 修复

- `ArenaNet.Relay.cs` `Pump()` 里转发给 `Partner.Send(...)` 编译不过（`RelayConn` 没有 `Send`），改为取 `Partner.Link` 判 `Connected` 后转发
- 中继转发路径补空连接保护，避免对端刚断线时取空引用

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误
- `tests/engine`（size 4 / 8 / 16）：failures=0、ALL OK；`tests/conditions`：ALL OK；`tests/net`：25 项 ALL OK（真实 127.0.0.1 TCP）
- `tools/verify_4_23_84.py`：source 同步、三处 DLL / README.txt、两处 zip 与 11 项、rollback 未动、四份文档 BOM+CRLF、DLL 版本串全项一致
# v4.23.83 开发版（条件窗口撤掉试跑、联机直连第一版）

发布：2026-12-04

- 交付包：`CricketArena_4.23.83.zip`（993541 字节，SHA256 `f2e55ed2c85cdc0ea3fe483492bc7e1e5cc6e1c888f572444c92a4e9f9553094`，11 项，包内 rollback 仍是 4.23.81 稳定版）
- DLL：`CricketArena.dll`（1063424 字节，SHA256 `0ccfddaaea97a4dc65a4b1283b833d7945592efe81e704900f22382ceebac488`）
- README.txt：148727 字节，SHA256 `61cd0a90fe81aaacc119ee101e810b0b4b01a4285c9b1e93f896dbeb4a4a0600`（三处一致）
- 回退目标仍是 4.23.81（`release/rollback/CricketArena.dll` = 1050624 字节，`b495f7747c1789853d35b8369ce3708ab7ff1d343ddfda34a63056c7d6df9dfa`，未改动）

## 移除

- 条件设置窗口的试跑一栏整块删除：血量 / 气力 / 回合输入框、`_condTestHp` / `_condTestMp` / `_condTestRound` / `_condTestHurt` / `_condTestMsg` / `_condTestScroll` 六个字段、`ReadBattleForTest()` 方法
- 换成一整块可滚动的规则说明（`_condHelpScroll` + `GUI.BeginScrollView`），把生效条件、持续生效、失效条件、获得后 X 回合、每隔 X 回合、生效对象六类规则写清楚

## 新增

- 配置界面右上角「联机」按钮（`Rect(win.x + win.width - 356f, by + 4f, 104f, 34f)`）
- `ArenaNet.cs`：`NetCodec`（4 字节大端长度前缀 + UTF-8 `类型\n负载`，上限 65535）、`NetLink`（后台读线程 / `Send` / `TryReceive`）、`NetListener`、`NetSession`（6 个状态、hello/ping/pong/pick/bye 五种消息、10 秒握手超时、1.5 秒心跳）
- `ArenaRuntime.Net.cs`：`Net` 单例、`TickNet()`（挂在 `TryAuto` 每帧）、`NetStartHost` / `NetStartJoin` / `NetStop` / `NetLocalAddress` / `NetRoundNow`
- `ArenaUI.Net.cs`：`DrawNetPanel`（640x540）、`_netAddr` / `_netPortText` / `NetPortValue`（1024~65535）
- `tests/net`：13 项测试（编解码、握手、心跳、双向出招、断线、连接超时）

## 修复

- `NetSession.Tick` 收到 bye 后 `_link` 被 `Fail` 置空，原来的 `while (_link.TryReceive(out f))` 下一轮就空引用 —— 改成先抓本地引用 `NetLink link = _link;`，`Handle` 后 `if (_link != link) return;`

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误
- `tests/engine`（build 后 `run --no-build -- 4`，一次含 4/8/16 人）：三处 failures=0 + ALL OK
- `tests/conditions`：九组 ALL OK；`tests/net`：13 项 ALL OK

# v4.23.82 开发版（条件可以按气力设置了）

发布：2026-12-04

- 交付包：`CricketArena_4.23.82.zip`（986895 字节，SHA256 `214d2e8258dd92ce91dde7cd0de20b57d007afa9e8f46aeb3ae4df58f8e2ceb8`，11 项，包内 rollback 仍是 4.23.81 稳定版）
- DLL：`CricketArena.dll`（1051648 字节，SHA256 `918b8979c623761f815cec3ff05f9c19240dc600197fb6149bbf8b92b87a4f78`）
- README.txt：146769 字节，SHA256 `2834899cdeac8fe474fc6b3bb7171094e66668e30c15ec50355be6909fed8cce`（三处一致）
- 回退目标仍是 4.23.81（`release/rollback/CricketArena.dll` = 1050624 字节，`b495f7747c1789853d35b8369ce3708ab7ff1d343ddfda34a63056c7d6df9dfa`，未改动）

## 新增

- 生效条件预设加「气力<50% / 气力<30% / 气力<20%」，写出 `mp<50` / `mp<30` / `mp<20`
- 失效条件预设加「气力<30% / 气力<10%」，写出 `mp<30` / `mp<10`；气力见底时效果自动移除
- `ArenaUI.cs` 新增 `CondChipW`（26 + 中文字 14 / ASCII 7，Clamp 64..180）、`CondChipRows`、`DrawCondChips`（自动换行、返回行数、当前值高亮）

## 说明

- 引擎端无需改动：`ArenaRuntime.cs:562 ConditionClause` 早有 `name == "mp"` 分支（`ctl.Stat.CurrentStamina * 100f / ctl.Stat.MaxStamina.FinalValue`），`ConditionMet` 的 `v >= 200` 编码也是气力；`PreviewCondition` / `PreviewExpire` 一直能算气力，缺的只是按钮
- 排版改成「上一行占几行、下一行往下推几行」：chip 高 28、行距 34；窗口基准高度 640 → 700，`condK = Mathf.Clamp(h / 700f, 0.72f, 1f)`
- 试跑结果框 `tY = CY(yTest + 32f)`、`tH = Mathf.Clamp((win.yMax - 64f) - tY, 20f, 90f)`
- 只改条件窗口的按钮与排版，不改存档格式，老配置照旧读

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误
- `tests/engine -- 4`（一次含 size 4/8/16）：三处 `failures=0` + `ALL OK`
- `tests/conditions`：九组 `ALL OK`
# v4.23.81 正式稳定版（2026-12-04 晋升）

- 稳定交付包：`CricketArena_4.23.81_stable.zip`（986012 字节，SHA256 `D5F3DEAC…32F2A3F5`，11 项，包内两个 DLL 都是 4.23.81）
- 分享包：`CricketArena_4.23.81_分享版.zip`（491784 字节，SHA256 `EFF47B81…089AF465`，14 项；`更新内容.txt` 头部改成本包版本 v4.23.81 / 上一稳定版 v4.23.69，并补了 4.23.70~4.23.81 的要点）
- 回退：`release/rollback/CricketArena.dll` 换成 4.23.81（1050624 字节，`B495F774…DF9DFA`）；`rollback.ps1` 顶部文字改 `=== 回退到 v4.23.81 稳定版 ===`（1330 字节，`83BCB7D8…C07A25AE`）；旧稳定版 4.23.69（1024000 字节，`D1051602…F336785163`）已备份到 `D:\lomcricket\_stable_backup_4.23.69\`
- README.txt 首行改成「v4.23.81 正式稳定版（2026-12-04 晋升，回退目标同）」，4.23.81 段首补晋升说明；开发包同步重打（回退 DLL 换成本版）
- 上架包本轮未重做，仍是 `CricketArena_4.23.39_上架版.zip`（427180 字节，`E45ECAE7…0028FF93`）

# v4.23.81 开发版（条件设置窗口重新排版，顺手修掉几个藏起来的 bug）

发布：2026-12-04

- 交付包：`CricketArena_4.23.81.zip`（975308 字节，SHA256 `8651b71f1f4e92e56265e5b603dda7d6b071812870fa9ff840c610ebb59b01a6`，11 项，包内 rollback 仍是 4.23.69 稳定版）
- DLL：`CricketArena.dll`（1050624 字节，SHA256 `b495f7747c1789853d35b8369ce3708ab7ff1d343ddfda34a63056c7d6df9dfa`）
- README.txt：145230 字节，SHA256 `8c87181333422989a1c9a8cd3bea3efeb3bfb16c555aafe2aa46625d8449c779`（三处一致）
- 回退目标仍是 4.23.69（`release/rollback/CricketArena.dll` = 1024000 字节，`d1051602…f336785163`，未改动）

## 修复

- 底部按钮重叠：`DrawCondEditor` 里「套用到全队」用 `win.xMax - 660f`、宽 200，w=760 时正好盖住 `win.x + 24f` 宽 200 的「保存」。改成按窗口宽度算：`saveR = x+24,200`、`cancelR = xMax-24-140,140`、`midX = saveR.xMax + 12`、`midW = Mathf.Max(110f, (cancelR.x - 12f - midX - 12f) * 0.5f)`，两个快捷按钮均分中段
- 说明文字溢出：`UiTheme.Small` 是 13px 且 `wordWrap = false`，长句顶出窗口；改用 `UiTheme.SmallWrap`（12px、wrap、UpperLeft），高度 34 并重排行距（说明 A 216 / 说明 B 252）
- 窗口高度：600 → 640，`condK = Mathf.Clamp(h / 640f, 0.72f, 1f)`，行偏移整体重排，试跑结果框 `tY = CY(508f)`、`tH = Mathf.Clamp((win.yMax - 64f) - tY, 20f, 74f)`
- 助战文案：失效标题改用 `cn`（`_condKind == "p" ? "助战" : "词条"`）
- 保存写错侧：`trigs` / `exps` 为 null 时原来一律回落到 `SpecialTriggers` / `SpecialExpires`；改成按 `_condKind` 建词典写回同侧，并加 `string.IsNullOrEmpty(_condKey)` 守卫
- 对挂标记：「套用到全队」走 `WriteCondTo`，原 `if (tr.Length > 0 && foe)` 在条件留空时会 `foes.Remove(key)`，与「保存」的 4.23.61 行为不一致；改成 `if (foe)`
- 试跑残留：打开条件编辑器时清空 `_condTestMsg` / `_condTestScroll`

## 说明

- 只改界面布局与条件写入路径，不改存档格式，老配置照旧读
- 未改 `DrawCondEditor` 以外的条件逻辑（`NormCondTrigger` / `ApplyCondToTeam` / `CopyCondToOtherKind` 行为不变，只修提示文案）
- `ArenaRuntime.ConfigStatus` 的两条提示改成「存成预设 / 槽位后才会写进文件」，不再指向不存在的「保存配置」按钮

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误
- `tests/engine`（size 4 / 8 / 16）与 `tests/conditions`（九组）强制重建后全 ALL OK
- `tools/verify_4_23_81.py` 全项一致：source 38 个 .cs、三处 DLL / README.txt、两处 zip 与 11 项、rollback 未动、四份文档 BOM + CRLF
# v4.23.80 开发版（条件能一次套用到全队，配置还能自己体检了）

发布：2026-12-03

- 交付包：`CricketArena_4.23.80.zip`（974515 字节，SHA256 `6858f0a9c4fe6855c97b5b3623f13b604568353c7d6f39ccda95962ff904639b`，11 项，包内 rollback 仍是 4.23.69 稳定版）
- DLL：`CricketArena.dll`（1050112 字节，SHA256 `6c4b2b545e3eb45fa545631d5124831b2ea28b614bcc3cfc9447b42a87b0aac1`）
- README.txt：143597 字节，SHA256 `57032f80576c48cee79901dc31d74000964f439c3c29ae3b16538cca0041a709`（三处一致）
- 回退目标仍是 4.23.69（`release/rollback/CricketArena.dll` = 1024000 字节，`d1051602…f336785163`，未改动）

## 新增

- 套用到全队：`ArenaUI.ApplyCondToTeam()` 先用 `HasEffect` 过滤，再用 `WriteCondTo` 把 `tr` / `ex` / `_condFoe` 写进 `LineOf(_condBuild)` 里每个带该效果的人；一个都没命中时退化成只写当前角色
- 复制到另一侧：`CopyCondToOtherKind()` 把同名效果的条件在 `SpecialTriggers` / `SupportTriggers` 之间搬，目标侧没有这个效果就拒绝并提示
- 折算统一：`NormCondTrigger()` 抽出原保存逻辑（勾「持续生效」= `while+` 前缀，取消就去掉），保存 / 套用 / 复制三处共用
- 配置体检：`ArenaRuntime.AuditConditions()` 汇总 `LeftBuild` / `RightBuild` / `ChainLeft` / `ChainRight`（`AddAuditBuild` 去重），`AuditCondSide` 对每个条件键查「身上还有没有这个效果」，`UnknownClauses` 用 `SplitCond` + `TryEvalClause` 找看不懂的条目
- 界面：条件编辑器右下角两个按钮（`win.xMax - 660f` / `win.xMax - 452f`，`win.yMax - 56f`，与「取消」同排）；规则面板底部多「配置体检」；新窗口 `DrawConditionCheck`（700x520，`UiTheme.Place(..., "condcheck")`，40 字切行 + 滚动）

## 说明

- 体检只提示不改配置：结果写 `ConfigStatus` 与 `Plugin.Log`，窗口里可「重新检查」
- 打开配置界面时 `DrawConfig` 顶部只自动跑一次（`_auditDone`），避免每帧扫描
- Esc 分层：体检窗口在条件编辑器之后、场景选择之前关闭
- 兼容：不改存档格式、不写战斗状态

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误
- `tests/engine`（一次跑 size 4 / 8 / 16）：三处 failures=0，ALL OK
- `tests/conditions`：九组 ALL OK
# v4.23.79 开发版（条件试跑能组合、能读当前战斗了）

发布：2026-12-03

- 交付包：`CricketArena_4.23.79.zip`（971706 字节，SHA256 `acd7b14eccf936018b11b74008bb228f37dab12336e3c245e8a8b82716d9e32c`，11 项，包内 rollback 仍是 4.23.69 稳定版）
- DLL：`CricketArena.dll`（1043456 字节，SHA256 `163a538699fa70b5d3cdcb668d0b273a120ec2e0f39462695ae806fcd066fbf7`）
- README.txt：142188 字节，SHA256 `6a082b815e630046bb4583b20de836fe2647b44d421cf2623ff439650cc67fab`（三处一致）
- 回退目标仍是 4.23.69（`release/rollback/CricketArena.dll` = 1024000 字节，`d1051602…f336785163`，未改动）

## 新增

- 组合条件：`ArenaRuntime.ConditionMet` 先按「或」拆（`||` / `|` / 或），再按「且」拆（`&&` / `&` / `，` / `,` / `、` / 并且 / 同时 / 且），`SplitCond(s, or)` 逐字符 `CompareOrdinal` 匹配；只有一段时仍走原来的 `ConditionClause`
- 试跑重写：`PreviewCondition(raw, hpPct, mpPct, round, hurt)` 与新增的 `PreviewExpire(...)` 用 `TryEvalExpr` 逐条算 ✔ / ✘，多组时写「第 N 组成立（任一组即可）」；看不懂的条件明确写「看不懂」并列出认得的写法
- 气力：`TryEvalClause` 里 `name == "mp"` 用传进来的气力百分比（以前恒 100），数字写法 `215` 判定 `mpPct <= 15`
- 读当前战斗：`ArenaUI.ReadBattleForTest()` 取 `CombatManager.Instance.PlayerAction` 的血量 / 气力 / 回合 / 本回合受伤，新增 `MpPct`、`RoundNowForUi`、`LeftHurtThisRound` 三个助手，填回输入框并立刻算一遍
- 界面：试跑行重排为 血量 / 气力 / 回合 / 受伤 / 试跑 / 读当前战斗，结果框改成可滚动（每行 15px），空时显示用法提示

## 说明

- 试跑是纯算术：除「读当前战斗」按钮外不读战斗状态、不触发词条、不改存档
- `HpPct` 返回 0~1，界面乘 100 后再显示与判断，别混用
- `every` / `after` 在试跑里只解释调度与失效，不改变实际触发逻辑；条件语法没变，老的 `hp<50` / `while+` / `every3` 写法照旧生效
- 测试工程本轮一起修了：`Stubs.cs` 补 `FoeOf` 桩（否则 `tests/conditions` 从 4.23.60 起根本编译不过）、`Hold()` 反射按实际参数个数补 null、`gk qualifiers` 改用小组赛战绩（`e.Wins` / `e.Losses` 到淘汰赛结束已累加）、`SquadLabel` 期望改成「3 人」

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误
- `tests/engine`（先 `build -t:Rebuild` 再 `run --no-build -- 4`）：size 4 / 8 / 16 三处 `failures=0` + ALL OK
- `tests/conditions`（同上强制重建）：九组 ALL OK
# v4.23.78 开发版（转盘编队视图 / 回合节奏条 / 条件试跑）

发布：2026-12-03

- 交付包：`CricketArena_4.23.78.zip`（969576 字节，SHA256 `53d0915b0852d21eac70af040004878f316f81e5b487070fbb9c162f07457654`，11 项，包内 rollback 仍是 4.23.69 稳定版）
- DLL：`CricketArena.dll`（1039872 字节，SHA256 `cb6c5c2d889e6cc431a78abbf6f2140ec9d58c34325785a572dc4f0a05d72ffe`）
- README.txt：140906 字节，SHA256 `0a2dfe3bc0d04ae43769100f37e02dcf2742b50260327d9197c5827e11f682a3`（三处一致）
- 回退目标仍是 4.23.69（`release/rollback/CricketArena.dll` = 1024000 字节，`d1051602…f336785163`，未改动）

## 新增

- 转盘「编队」视图：`ArenaUI.Wheel.cs` 加 `_wheelLineup` 与页签 chip「编队」，新增 `WheelLineupCount()` 与 `DrawWheelLineup(Rect)`；单挑按 `TournamentSetup` / `TournamentSetupBuilds` 画「位次 N 名字」，小队按 `TournamentSetupTeams` 画「第 N 队 A / B（x / SquadSize）」，行尾按钮直接写 `_wheelSlot`
- 回合节奏条：`ArenaRuntime.PacingStage()` 返回「暂停 / 停表 / 可以出招 / 等节奏闸门 / 动画中」，`SinceLastAction` 给距上一招秒数，`CycleActionGap()` 在 1.2 / 1.6 / 2.0 / 2.5 / 3.0 秒之间切换 `MinActionGap`；`ArenaUI.cs` 在战斗条下加 24px 行显示文本 + 进度条 + 切换按钮
- 条件试跑：`ArenaRuntime.PreviewCondition(raw, hpPct, round, hurt)` 复用 `ParseTrigger` 拆 expr / hold / once / every，`TryEvalCondition` 支持 `hp<` `hp>` `mp<` `round>=` `=`、纯整数（`>=200` 气力、`>0` 血量、`<0` 回合）与 `hurt` / `safe`；条件编辑器 CY(468f) 行是输入框 + 受伤开关 + 「试跑」按钮，结果显示在 CY(498f)

## 说明

- 三项都不改进战斗数值：节奏条只读 `_lastActAt` / `MinActionGap`，试跑只做算术，编队视图只写 `_wheelSlot`
- 出招间隔仅本次运行有效，重开游戏回到默认 1.6 秒；`MinActionGap` 仍是 public static，其它代码照旧读它
- 编队视图的行内容画在 ScrollView 坐标系里（`new Rect(0f, i * 30f, ...)`），`contentH` 按 `lineupRows` 计算，切页签会 `FillWheelRows()` 重排
- 气力类条件（数字 ≥ 200）不模拟气力，试跑按「不满足」显示并在依据里说明

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误（2.50s）
- `tests/engine -- 4`：size 4 / 8 / 16 三处 `failures=0` + ALL OK；`tests/conditions`：ALL OK
- 实测建议：转盘点「编队」看空位 → 战斗里看节奏条在动画 / 待出招之间变色 → 条件编辑器填 20% 血量 + 受伤，点试跑看 `hp<50` 与 `hurt` 的判定
# v4.23.77 开发版（转盘方案没保存就退出会还原了）

发布：2026-12-03

- 交付包：`CricketArena_4.23.77.zip`（966609 字节，SHA256 `78ca66af0b53ce90514c3f60d59213aeba59a5105c3089488c97c7c815f3fdfc`，11 项，包内 rollback 仍是 4.23.69 稳定版）
- DLL：`CricketArena.dll`（1034240 字节，SHA256 `04f422248615e5968fd5e6cd97b640e2357a52b7cf8cff4efd1ff2dbef2723c2`）
- README.txt：139346 字节，SHA256 `0925ee49e6b442bfc8a98b33bc75b477c238d939a7c98b3b633246415d8c3512`（三处一致）
- 回退目标仍是 4.23.69（`release/rollback/CricketArena.dll` = 1024000 字节，`d1051602…f336785163`，未改动）

## 修复

- 方案改动不再自动落盘：`ArenaUI.Wheel.cs` 的 `ToggleWheelEntry` 把 `SaveWheelSchemes(true);` 换成 `_wheelSchemeDirty = true;`，加入 / 移出只改内存，状态行提示「方案已修改（还没保存）」
- 关窗 / 重进还原：`CloseTournamentWheel` 开头 `if (_wheelSchemeDirty) { ReloadWheelSchemes(); RefreshWheelPool(); ConfigStatus = "方案没保存，已还原成上次保存的样子"; }`；`OpenTournamentWheel` 里 `if (_wheelSchemeDirty) ReloadWheelSchemes();` 兜底
- 新增 `private static void ReloadWheelSchemes()`：清空 `_wheelSchemes` 后按 `wheel_schemes.txt` 逐行重读（名字 Tab 条目，逗号分隔），重置 `_wheelSchemeDirty`、夹紧 `_wheelScheme`、刷新 `_wheelSchemeNameText`，日志 `[tour] wheel schemes reloaded N`

## 说明

- `SaveWheelSchemes` 写盘成功后清 `_wheelSchemeDirty`，所以「保存方案」仍是唯一的落盘入口
- 方案名右边新增「还原」按钮，等价于放弃未保存改动；dirty 时标题写「转盘抽人（方案有改动未保存）」，「保存方案」按钮换成 `UiTheme.ButtonOn` 高亮
- 改名（`RenameWheelScheme`）、新建方案、删除方案仍然立即写盘
- 抽签、赛程、存档、小队模式都没动；`wheel_schemes.txt` 格式不变

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误
- `tests/engine -- 4`：size 4 / 8 / 16 三处 `failures=0`；`tests/conditions`：ALL OK
- 实测建议：进转盘 → 选一个方案 → 移出一个人（标题出现「方案有改动未保存」、候选人数 -1）→ 点「关闭」→ 再进转盘，候选人数应回到原值；若先点「保存方案」再关，改动会留下

# v4.23.76 开发版（赛后奖励在所有赛制下都真的加上了）

发布：2026-11-30

- 交付包：`CricketArena_4.23.76.zip`（965894 字节，SHA256 `947936097CDE1AD128471ABCBCA142BB69D08CF46C992DA8FECDC6CAC7A8F9E9`，11 项，包内 rollback 仍是 4.23.69 稳定版）
- DLL：`CricketArena.dll`（1033216 字节，SHA256 `2c9afc545a7332f86af4b17edeb2e1a6c9672d5a5342d96a7c50904ab05f1cb5`）
- README.txt：138334 字节，SHA256 `95480cb1261aeba572e99ad0e2549592bb5f910bdebd4637e0cac60788aca04d`（三处一致）
- 回退目标仍是 4.23.69（`release/rollback/CricketArena.dll` = 1024000 字节，`d1051602…f336785163`，未改动）

## 修复

- 决赛不发奖：`ArenaRuntime.Tournament.cs` 的 `ReportTournamentResult` 原来先 `if (e.Finished) { … WriteChampionHonor(); return; }` 再 `BuildRewards(winnerTeam, loserTeam);`，最后一场直接返回；现在把 `BuildRewards(winnerTeam, loserTeam);` 提到 `if (e.Finished)` 之前，冠军那场也发奖（`TPending = true` 仍排在结束分支之后）。
- 陈旧配置回写：`ArenaRuntime.cs` 新增 `public static int TMatchBuildId = -1;`（LeftBuild / RightBuild 属于哪一场）；`BeginTournamentMatch` 末尾 `TMatchBuildId = match.Id;`，`ReportTournamentResult` 里 `e.Report(winnerTeam);` 之后置 -1，`StartConfiguredTournament` 与 `CancelTournament` 也置 -1；`SyncMatchBuilds` 开头加 `if (m.Id != TMatchBuildId) { Plugin.Log.LogInfo("[tour] 跳过旧配置回写：本场 #" + m.Id + "，左右配置还属于 #" + TMatchBuildId); return; }`。

## 说明

- 新增 `private static string BuildBrief(FighterBuild b)`（`ArenaData.BaseNameOf(b.CharId) + " 词条" + Specials.Count + "/助战" + Supports.Count`），`[tour] match` 与 `[tour] squad preview` 两行日志尾巴加 `｜L=… ｜R=…`；下一场开打时看一眼就知道上一场的奖励有没有带进来。
- `BuildRewards` 的 `[tour] reward auto` 日志追加 `got=`（真正加上的人名）与 `lead=名字 词条n/助战n`。
- 单挑与小队、单败 / 双败 / 瑞士轮 / 循环赛 / 小组赛都走 `ReportTournamentResult` → `BuildRewards` 这一条路径，赛制差异不再绕过发奖。
- 不动选人界面、存档格式与手动模式。

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误（DLL 1033216 字节）。
- tests/engine（size 4 / 8 / 16）：failures=0，ALL OK。
- tests/conditions（九组）：ALL OK。
# v4.23.75 开发版（玩法开关对小队模式和所有赛制都生效了）

发布：2026-11-29

- 交付包：`CricketArena_4.23.75.zip`（965190 字节，SHA256 `62F6A2D0…EBA4BFAB`，11 项，包内 rollback 仍是 4.23.69 稳定版）
- DLL：`CricketArena.dll`（1032192 字节，SHA256 `89abfa75ca3a26bbb4ac40d6ab1e4e1bca32275061864a805c4d5208d7a20853`）
- README.txt：137255 字节，SHA256 `b034c87d8b66ec14358cf6e6c8e6a59b25f778ab4597422c22bedc9f9a92300b`（三处一致）
- 回退目标仍是 4.23.69（`release/rollback/CricketArena.dll` = 1024000 字节，`d1051602…f336785163`，未改动）

## 修复

- 小队赛的「决赛三局两胜」：`ArenaRuntime.Tournament.cs` 新增 `private static bool TrySquadBo3(bool leftWon)` —— `tbo = TournamentBoTarget()`，`tneed = tbo / 2 + 1`，记 1 分后未到 2 分就清 `ChainActive` / `ChainLeft` / `ChainRight` / `SquadMatchActive` / `SquadPreview` / `SquadMatchTeamA`·`B`，置 `TMatchStarted = true; TPending = true; TDeadline = Time.realtimeSinceStartup + 6f;` 重开同一场；`ArenaRuntime.cs` 两处结算改成 `if (SquadMatchActive && !TrySquadBo3(LeftWon)) FinishSquadMatch(LeftWon);`。
- 瑞士轮 / 循环赛：`ArenaRuntime.Play.cs` 的 `TournamentBoTarget()` 原来对 `TournamentFormat.Swiss` 与 `RoundRobin` 直接 `return 1;`，现在改成 `return IsSwissFinalMatch(e, e.Current) ? 3 : 1;`；新增 `public static bool IsSwissFinalMatch(TournamentEngine e, BracketMatch m)`（`int lastRound = e.SwissRoundsTotal - 1;`，`m.Round != lastRound` 直接 false，然后看 `e.Standings()[0]` 是否在 `m.A` / `m.B` 里）。
- 小队赛比分清零时机：`BeginTournamentMatch` 小队分支的 `TMatchLeftWins = TMatchRightWins = 0;` 改成 `if (!TMatchStarted) …`，否则三局两胜重开时会把刚记的分清掉。
- 赛后奖励看起来没生效：`BuildRewards` 里 `pool.RemoveAll(delegate (ArenaReward c) { return !TeamMemberHelped(winTeam, c); });`，池空时写 `RewardLastNote` + `ConfigStatus`「全队都满了，本场没有可加的奖励」+ 日志 `[tour] reward skipped`；`ApplyRewardTo` 改成返回 bool，只有数值真的变了才计数，状态行追加「（全队 N 人里 M 人真的加上了，其余已满）」。

## 说明

- 新增 `private static bool RewardHelpful(FighterBuild b, ArenaReward card)` 与 `private static bool TeamMemberHelped(ArenaTeam team, ArenaReward card)`：书按 `Mathf.Max(1, card.Value) > haveBook`、装备按 `haveEq < 1`、词条 / 助战按 `MaxSpecials`（30）/ `MaxSupports`（3）容量判断。
- 「决赛三局两胜」的适用范围：淘汰赛 / 双败的总决赛（`IsFinalMatch`）、小组赛的淘汰段、瑞士轮与循环赛最后一轮的榜首之战；小队模式按整场小队赛算。
- `ArenaUI.Play.cs` 玩法面板的说明文字重写：讲清两项对所有赛制生效、满了的队员会被跳过。
- 不动选人界面、存档格式与手动模式；日志新增 `[tour] squad bo3 X:Y — 重开本场 A vs B` 与 `applied=M/N`。

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误。
- tests/engine（size 4 / 8 / 16）：failures=0，ALL OK。
- tests/conditions（九组）：ALL OK。


## 修复

- 补时长加上限：`MinActionGap` 从 2.5f 降到 1.6f，新增 `private const float MaxPacingWait = 1.2f;`；`AutoPick()` 里 `if (gapLeft > MaxPacingWait) gapLeft = MaxPacingWait;` —— 每回合最多只补 1.2 秒。
- 删掉「按上一回合时长的 85% 补」的逻辑（`TempoKeepRatio` 常量与 `Mathf.Max(gapWant, _prevRoundSeconds * TempoKeepRatio)` 那一行）：8 秒慢回合之后干等 6 秒就是卡顿的根。
- 同回合放行窗口 `6f` → `1.2f`（`TryAuto()`）：仍能挡住「同一回合重复出招」，但不会再挡住短动画回合之后的正常出招。

## 说明

- 短动画回合（備揍 / 嘴攻 / 两侧都没动）仍然不会连着几帧闪过去，节奏保持均匀，只是停顿缩成「一拍」（≤1.2 秒）。
- 不动动画速度、不动 `timeScale`、不影响手动模式，回合上限与胜负判定也没改。
- 日志 `[arena] pacing wait X.XXs prev=… round=…` 依旧保留，现在这个值最大约 1.2 秒，可以直接对照判断还有没有卡顿。

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误。
- tests/engine（size 4 / 8 / 16）：failures=0，ALL OK。
- tests/conditions（九组）：ALL OK。

# v4.23.73 开发版（自动战斗不会再突然加快了）

发布：2026-11-29

- 交付包：`CricketArena_4.23.73.zip`（963509 字节，SHA256 `210B4C1C…4CADCFB9`，11 项，包内 rollback 仍是 4.23.69 稳定版）
- DLL：`CricketArena.dll`（1030144 字节，SHA256 `dba4973a67cbff04d84243cf6b7c31db46a1b17348e4277dbb72373d1cfb83f0`）
- README.txt：135063 字节，SHA256 `396f88661f22edd7841258d05bb5ab3c1ff1522e960c292f52b415afe080431a`（三处一致）
- 回退目标仍是 4.23.69（`release/rollback/CricketArena.dll` = 1024000 字节，`d1051602…f336785163`，未改动）

## 修复

- 节奏地板：`ArenaRuntime.cs` 新增 `public static float MinActionGap = 2.5f;`、`private const float TempoKeepRatio = 0.85f;`、`private static float _lastActAt;`、`private static float _prevRoundSeconds;`；`AutoPick()` 在真正 `m.Action(act)` 之前算 `gapWant = Mathf.Max(MinActionGap, _prevRoundSeconds * TempoKeepRatio)`，不足就用 `WaitForSecondsRealtime` 分片补足，中途 `!Fighting || Paused` 或面板已隐藏则退出。
- 同回合守卫：`TryAuto()` 加 `if (_lastActionRound == m.CurrentRounds && Time.realtimeSinceStartup - LastActionAt < 6f) return;`（`_lastActionRound` 以前只在 `AutoPick` 里写、全文件不读）。
- 诊断修正：`TempoGateOpen` 改用自己的 `_gateAt`（原来与 `TickSpecialTriggers` 共用 `_roundAt`，谁先看到新回合谁清零，日志里的 `d=` 恒为 0.00）；回合日志尾巴加 `act=<上一回合出招到现在的秒数>`。
- 复位：`ResetBattleTempo()` 清 `_gateAt` / `_lastActAt` / `_prevRoundSeconds`。

## 说明

- 只改「多久之后才出下一招」，不改动画速度、不改 `timeScale`、不改 `Speed`（速度按钮）与 `EnforceVanillaSpeed` 的既有保护。
- 慢回合（捅人 / 暗器 / 绝招，实测 5~8 秒）不受影响：地板只有 2.5 秒，通常早就满足了。
- 手动模式完全不受影响（`TryAuto` 在 `ManualMode` 时直接返回）。
- 想更慢 / 更快就改 `MinActionGap`；`TempoKeepRatio` 越小，快回合越容易跟着上一回合的慢节奏。

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误。
- tests/engine（size 4 / 8 / 16）：failures=0，ALL OK。
- tests/conditions（九组）：ALL OK。

# v4.23.72 开发版（转盘抽到的人按队伍排到名单最上面）

发布：2026-11-29

- 交付包：`CricketArena_4.23.72.zip`（962671 字节，SHA256 `CAF6AFEE…CA4C01D1`，11 项，包内 rollback 仍是 4.23.69 稳定版）
- DLL：`CricketArena.dll`（1029120 字节，SHA256 `82a1bc0fafaa5ff11a85784ec1f0657cec6a2e72bb4193cd7cf83c3720d7448d`）
- README.txt：133918 字节，SHA256 `a7ee0e08960925fc9b013c616535e3f7576c62fc4bbdb0681b946ee983eb7017`（三处一致）
- 回退目标仍是 4.23.69（`release/rollback/CricketArena.dll` = 1024000 字节，`d1051602…f336785163`，未改动）

## 调整

- 名单两段显示：`BuildWheelView()` 把 `_wheelRows` 排成「已经抽进赛程的人在前（按 `WheelUsedSlot` 升序，同队的人相邻）+ 还没抽的人在后」，结果放 `_wheelView`，`_wheelViewSplit` 记分段位置。
- 分隔提示：第一段与第二段之间画一条分隔线和一行提示「上面是已经抽进赛程的人（按队伍 / 位次排），下面是还没抽的」，滚动内容高度加上这段间隔（24px）。
- 抽完回顶：`ApplyWheelPick` 末尾把 `_wheelScroll` 归零，刚入位的人就在最上面那段里。

## 说明

- 只改显示顺序：`_wheelRows`（名单原始顺序）、`_wheelPool`（转盘候选池）、方案 `Entries`、`_wheelDrawn`（仅抽一次的记录）都不动，抽签结果不变。
- 小队模式下 `WheelUsedSlot` 返回队号，同队成员会紧挨着排在一起；1v1 模式返回位次，按「第 N 位」升序。
- 空的`_wheelView` 兜底与原来一致：方案里还没选人时仍提示去「全部候选」挑人。

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误。
- tests/engine（size 4 / 8 / 16）：failures=0，ALL OK。
- tests/conditions（九组）：ALL OK。


# v4.23.71 开发版（立绘缩小只对两张群像素材生效）

发布：2026-11-29

- 交付包：`CricketArena_4.23.71.zip`（961969 字节，SHA256 `6a4a95e12551c77d95961fbb4e65f9698513b919299ef7de68694beb24ff9d11`，11 项，包内 rollback 仍是 4.23.69 稳定版）
- DLL：`CricketArena.dll`（1028096 字节，SHA256 `4e5271f825c178131eed4a39209127fa12a8ca99363fafc2e87334258e18432f`）
- README.txt：133186 字节，SHA256 `1384d1b09c568ec6ffb9329805138a0b31aac0e0d9d72d18872e8265fd326b71`（三处一致）
- 回退目标仍是 4.23.69（`release/rollback/CricketArena.dll` = 1024000 字节，`d1051602…f336785163`，未改动）

## 修复

- 立绘缩放只对群像生效：`FitSides` 先判 `FitGroupChar(LeftBuild)`，只有「武林盟群侠」「崆峒弟子众」才走 `NormalizeOversized` 与 `RefitLater`，其他左侧角色一律保持原尺寸。
- 判定来源：`FitGroupChar(FighterBuild)` 依次比对 `build.DisplayName`、`ArenaData.GetCharacter(CharId).Name`、`.BaseName` 里是否含 `FitGroupNames = { "武林盟群侠", "崆峒弟子众" }`（`Contains` 匹配，带变体后缀也能命中）。
- 复核收窄：不在名单里时清空 `_fitL` / `_fitR`，`RefitLater` 不会为这些角色再启动。

## 说明

- 右侧（敌方）依旧完全不缩放，与 4.23.69 一致；宽度只在宽到对手 3 倍以上时才兜底收到 2.8 倍。
- 日志：比对手大但不属于群像时打 `[fit] left 不缩放（只对群像生效）char=… k=…`，属预期行为。
- 扩展：想让别的角色也参与缩放，把名字加进 `ArenaRuntime.cs` 的 `FitGroupNames` 数组即可。

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误。
- tests/engine（size 4 / 8 / 16）：failures=0，ALL OK。
- tests/conditions（九组）：ALL OK。


# v4.23.70 开发版（随机音乐可存方案 + 转盘可「仅抽一次」）

发布：2026-11-29

- 交付包：`CricketArena_4.23.70.zip`（961377 字节，SHA256 `e71115a5d4888eeb4ed935f1254d7be0fd75b25cfe3b16016f494b2cdb1c7cf0`，11 项，包内 rollback 仍是 4.23.69 稳定版）
- DLL：`CricketArena.dll`（1027584 字节，SHA256 `ec2b243f0ab0dc49324ca73dfbbffd1d006bdebf08a7e1cdd9d401a39e7cf725`）
- README.txt：132344 字节，SHA256 `44080168de28fdff67fc354832604d5d329a069686fca2f038b6e10a9858a1a9`（三处一致）
- 回退目标仍是 4.23.69（`release/rollback/CricketArena.dll` = 1024000 字节，`d1051602…f336785163`，未改动）

## 新增

- 随机曲目方案：战斗音乐选择窗口新增一行「方案」。输入名字点「存为方案」把当前随机池（哪些曲目参与随机）存成一套，之后点上方 chip 一键套用；「删方案」只删方案、不改当前池。
- 方案文件：`music_schemes.txt`（`Plugin.DataDir`，每行 `方案名<TAB>key1,key2,…`）。新增 `MusicPoolScheme` / `MusicSchemes` / `MusicSchemeIndex`、`EnsureMusicSchemes` / `SaveMusicSchemes` / `SaveMusicScheme` / `ApplyMusicScheme` / `DeleteMusicScheme`；池是「全部」时保存 = 全部曲目。
- 方案与手动池的关系：手动点行内「移出池 / 加入池」或点「随机池：全部」都会退出方案状态（`MusicSchemeIndex = -1`），避免以为还在方案里。
- 转盘抽取模式：锦标赛转盘底部新增「重复抽取」「仅抽一次」两个按钮。重复抽取是默认模式，点一下清空已抽记录；仅抽一次时抽过的条目（`b:` 配置 / `c:` 角色）不再进候选。
- 转盘细节：`_wheelNoRepeat` + `_wheelDrawn`（HashSet，键 = `WheelEntryOf`）；抽满一轮提示「这个方案的人已经全抽过一遍了：点「重复抽取」清空记录」；名单里点名「抽他」不受模式限制；换方案/页签后已抽记录按人保留。

## 说明

- 音乐方案的 chip 从「存为方案」右边开始排，最多排到窗口右边界（放不下就换行显示不了，先删掉旧方案即可）。
- 转盘两个模式只影响「抽一个」的随机结果，不改转盘动画、不改点名抽、不影响已填进赛程的条目。
- 老配置不受影响：没有 `music_schemes.txt` 就是零个方案；`music_pool.txt` 仍是当前池。

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误。
- tests/engine（size 4 / 8 / 16）：failures=0，ALL OK。
- tests/conditions（九组）：ALL OK。


# v4.23.69 正式稳定版（2026-11-29 晋升）

晋升时间：2026-11-29

- 稳定包：`CricketArena_4.23.69_stable.zip`（959462 字节，SHA256 `4381d83aebd71fdfb3f8c582c60ca45bf8b48f42aab16987429470865b6feeaa`，11 项，包内 rollback DLL 已是 4.23.69）
- 开发包：`CricketArena_4.23.69.zip`（959462 字节，同哈希）
- DLL：`CricketArena.dll`（1024000 字节，SHA256 `d1051602f3d68049e321e0eb44a5732a2b98280884f1a9eff92047f336785163`）
- README.txt：131406 字节，SHA256 `f9b76b7b46921a71a3a22e37edc54ba3bf178a2e095e85a3a1b8774407a9329c`（首行已改为「v4.23.69 正式稳定版（2026-11-29 晋升，回退目标同）」）
- 回退目标：`release/rollback/CricketArena.dll` = 4.23.69 本身（1024000 字节）；`rollback.ps1` 文字 `=== 回退到 v4.23.69 稳定版 ===`
- 旧稳定 DLL：4.23.39（965632 字节，`245ca15b…f79175b2`）已备份到 `D:\lomcricket\_stable_backup_4.23.39\`（含当时的 `rollback.ps1`）
- 分享包：`CricketArena_4.23.69_分享版.zip`（480490 字节，SHA256 `8247d8917edaf48806f209f7c0fa6399d71d3eef5129dd420285f552f6ab9737`，14 项；`更新内容.txt` 头部改成本包版本 v4.23.69、上一稳定版 v4.23.39，并补了 4.23.40~4.23.69 的要点）
- 上架包：本轮未重做，仍是 `CricketArena_4.23.39_上架版.zip`（427180 字节，`e45ecae7…0028ff93`）

## 说明

- 本次晋升没有新增功能改动：稳定版内容 = 4.23.39~4.23.69 累积的全部内容，源码版本号 `Plugin.cs` 仍是 4.23.69。
- 稳定包与开发包内容完全一致（同大小同哈希），区别只是 README.txt 首行写「正式稳定版」、包内 rollback 指向 4.23.69。
- 回退脚本现在回退到 4.23.69 本身（等价于「还原成稳定版」）；要回到更旧的版本请用 `_stable_backup_*` 里的备份 DLL。
- 分享版只换了 DLL 与说明文件，`install.ps1`（默认保留个人数据、`-Clean` 才全新安装）未改。

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误。
- tests/engine（size 4 / 8 / 16）：failures=0，ALL OK。
- tests/conditions（九组）：ALL OK。
- 稳定包 / 开发包 / 分享包 / rollback DLL / rollback.ps1 均按哈希核对过；source 38 个 .cs 与工程源一致。


# v4.23.69 开发版（立绘缩放只作用在左侧）

发布：2026-11-29

- 交付包：`CricketArena_4.23.69.zip`（935437 字节，SHA256 `e66f86021adaab51a2a03eb4d688c6274135562f4c2f6dea2994aace83850954`，11 项，包内 rollback 仍是 4.23.39）
- DLL：`CricketArena.dll`（1024000 字节，SHA256 `d1051602f3d68049e321e0eb44a5732a2b98280884f1a9eff92047f336785163`）
- README.txt：131254 字节，SHA256 `fa796c0ee8bb9a4d3c484c583d2cccff0b5b3c0a2dfed16a06e2ec5bdecc5d11`（三处一致）
- 回退目标仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245ca15b…f79175b2`，未改动）

## 修复

- 4.23.66~4.23.68 的过大兜底是左右对称的：武林盟群侠 / 崆峒弟子众 放到右侧当对手时也被压小 → `NormalizeOversized` 现在只算左侧系数，右侧的 `kR` 与 `ShrinkTo` 调用整段删除，右侧恢复原始尺寸。
- 左侧判据不变：高度超过对手 1.15 倍压到一样高，宽度只在宽到对手 3 倍以上时兜底收到 2.8 倍。

## 说明

- `RefitLater` 复核保留，只作用在左侧；右侧即便被原版重设也不干预。
- 日志只会出现 `[fit] left …`，不会再有 `[fit] right`。
- 只改显示缩放与贴地位置；数值、命中判定、词条与存档格式都没动。

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误。
- tests/engine（size 4 / 8 / 16）：failures=0，ALL OK。
- tests/conditions（九组）：ALL OK。


# v4.23.68 开发版（群像立绘和对手一样高）

发布：2026-11-29

- 交付包：`CricketArena_4.23.68.zip`（935296 字节，SHA256 `581b8bf87adafa2c311b0af5c21030819670b19552482d0de673d0a80adafc9b`，11 项，包内 rollback 仍是 4.23.39）
- DLL：`CricketArena.dll`（1024000 字节，SHA256 `89daef3eee49e70916dbd365fd156d7a26f32940701459fce90e80f24e99e320`）
- README.txt：130511 字节，SHA256 `d2b6212a928ac1d3f6182bf96811c0662793967099f527355e91f342200050aa`（三处一致）
- 回退目标仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245ca15b…f79175b2`，未改动）

## 修复

- 4.23.67 把宽度也当成判据：群像图是四个人并排，宽度天然是单人的两三倍，压到「对手宽度的 1.15 倍」后每个人都变得极小 → 改回以高度为主：`maxRatio = 1.15`、`fitRatio = 1`，超过对手 1.15 倍就压到和对手一样高。
- 宽度保留但只做「离谱」兜底：只有宽到对手 3 倍以上时才收到 2.8 倍（正常的群像不会触发），避免再次出现按宽度把人压小。
- `RefitLater` 复核保留（0.6 / 1.6 / 3.2 秒），被原版重设顶回来就再压回去。

## 说明

- 群像里最高的人和对手齐平，其余人按原画的排布横着展开 —— 既不压过对手，也不会缩成一片小人。
- 左右对称、`k > 0.99` 不动、只改显示缩放与贴地位置；数值、命中判定、词条与存档格式都没动。
- 日志 `[fit] left 立绘过大 x0.48 (L=210x95 R=60x45)`，x 现在基本落在 0.45…0.85。

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误。
- tests/engine（size 4 / 8 / 16）：failures=0，ALL OK。
- tests/conditions（九组）：ALL OK。


# v4.23.67 开发版（群像立绘按宽高一起压）

发布：2026-11-29

- 交付包：`CricketArena_4.23.67.zip`（935053 字节，SHA256 `34f26ab746d3da567f9244fc466066fb118be27909e028834d3d99623d849ee8`，11 项，包内 rollback 仍是 4.23.39）
- DLL：`CricketArena.dll`（1024000 字节，SHA256 `c24d4cbc7d464c0768ceb179afc2c4f55e51b267e5cf3944cd23ec9d6cebe6e0`）
- README.txt：129695 字节，SHA256 `63f4b8bab2664b085e5bcb20454fb3cffe499df45a200b257a16cc1b69c63cb4`（三处一致）
- 回退目标仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245ca15b…f79175b2`，未改动）

## 修复

- 4.23.66 只按可见高度压，武林盟群侠 / 崆峒弟子众 这种「四个人并排」的群像图高度虽然合适了，横向还是铺满半个屏幕 → `NormalizeOversized` 改成同时量「可见宽 × 可见高」，任一方向超过对手 1.5 倍就整体压到对手的 1.15 倍，`FitFactor` 在两个方向都超时取更狠的那个系数。群像图宽度通常是高度的两倍多，所以实际压缩比明显比只压高度更狠。
- 加开战后复核：新增 `RefitLater` 协程，在 0.6 / 1.6 / 3.2 秒各再量一次，比例被原版重设顶回来就再压回去。
- 日志从 `(h=… foe=…)` 改成 `(L=210x95 R=60x45)`，两边宽高都写出来，便于核对是不是按宽度压的。

## 说明

- `BoundsBox` 取 `SpriteRenderer.bounds` 的并集（只算 enabled 且有 sprite 的），比原来的 `BoundsHeight` 多一个宽度分量。
- 左右对称、`k > 0.99` 不动、只改显示缩放与贴地位置；数值、命中判定、词条与存档格式都没动。
- 复核协程在 `!KeyActive` 或 wrapper 已销毁时自动退出，不会跨局残留。

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误。
- tests/engine（size 4 / 8 / 16）：failures=0，ALL OK。
- tests/conditions（九组）：ALL OK。


# v4.23.66 开发版（群像角色的立绘不再撑满半个屏幕）

发布：2026-11-29

- 交付包：`CricketArena_4.23.66.zip`（934028 字节，SHA256 `1af787d8f066085c1e3b09438563bd3e24b8c59ba4fe248478ce54517b1d7d3f`，11 项，包内 rollback 仍是 4.23.39）
- DLL：`CricketArena.dll`（1022464 字节，SHA256 `dc9bbf1d3479b621920cce6e3d82d1dc7b356e76e542a62bde44e2bf65a6c1fa`）
- README.txt：128845 字节，SHA256 `f6d5de8c2df909ba1ad66a0a492cee6fd256e9e07814ece855cb92413d5ad25b`（三处一致）
- 回退目标仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245ca15b…f79175b2`，未改动）

## 修复

- 群像角色立绘过大：`ArenaRuntime.cs` 的 `FitSides` 以前只把两侧世界缩放统一到「对手容器的 lossyScale」，不看素材本身画得有多大 → 武林盟群侠 / 崆峒弟子众 这种「一张图里好几个人」的素材高度接近对手两倍，统一缩放后直接撑满左半屏。现在 `FitSides` 末尾调 `NormalizeOversized(...)`：用 `BoundsHeight` 取左右可见高度，超过对手 1.5 倍就把该侧 `ShrinkTo` 压到对手的 1.2 倍，并按 `BoundsMinY` 重新贴回地面。
- 删掉原来只对「玩家本尊」生效的那段兜底（`leftIsPlayer && skipLeft` 里手写的 1.5 倍 → 1.25 倍），统一走新逻辑，玩家本尊也照同一套规则处理。

## 说明

- 左右对称：把群像角色放到右边当对手，同样会被压回 1.2 倍。
- 不动正常角色：`ShrinkTo` 里 `k > 0.99f` 直接返回（`Mathf.Clamp` 到 0.05…1），左右高度接近的组合完全不受影响。
- 命中会打日志 `[fit] left 立绘过大 x0.63 (h=… foe=…)`；`Plugin.DebugMode` 下另有 `[fit] left target=… local=…`。
- 只改开战时的显示缩放与贴地位置，数值、命中判定、词条与存档格式都没动。

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误。
- tests/engine（size 4 / 8 / 16）：failures=0，ALL OK。
- tests/conditions（九组）：ALL OK。


# v4.23.65 开发版（词条 / 助战的条件可以设成「持续生效」）

发布：2026-11-29

- 交付包：`CricketArena_4.23.65.zip`（933528 字节，SHA256 `0d5d0dff394bebfae8e6ac05ef9f2ac502719e13fece85a87052ba256a8fc545`，11 项，包内 rollback 仍是 4.23.39）
- DLL：`CricketArena.dll`（1022464 字节，SHA256 `573082ceba07b3ce63009efbb1e1fd7a0981abd70b39b4f0c519f4e412b78af7`）
- README.txt：128007 字节，SHA256 `c7c0d36af7acde39a9418ee16eabb64b089d39298d6bf7a35934188d6a23c0b5`（三处一致）
- 回退目标仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245ca15b…f79175b2`，未改动）

## 新增

- 持续生效条件：`ArenaRuntime.Specials.cs` 的 `TriggerSpec` 加 `hold`；`ParseTrigger` 先试 `TryParseHold`（`while:` / `while+` / `while` / `keep:` / `keep` / `持续:` / `持续+`），带条件就 `hold = true, expr = 条件`，条件留空回落 `immediate`。
- 词条运行时（`ArenaRuntime.cs` 的 `CheckTriggers`）：`spec.hold` 分支按 `ConditionMet(tgt, spec.expr)` 判定；满足时 `want = Max(1, DesiredCopies(build, key))`、`have = CountEffectExact(tgt, key)`，不足就 `RunCoroutine(AddSpecial(tgt, key, wwant, true))` 补齐；不满足且身上有就 `RemoveEffectCopies(tgt, key)` 移除。
- 助战运行时（`ArenaRuntime.Supports.cs` 的 `CheckSupportTriggers`）：同型分支，满足挂一份 `AddSupport`，不满足 `RemoveEffectCopies`。
- 新增 `RemoveEffectCopies(ctl, key)`：遍历 `GetEffectKeyList()`，把 `key` 与 `key_N` 变体都 `InstantlyRemoveEffectByKey(ak, notify: false)`。
- 界面：条件编辑器把原来的「（整局只生效一次）」提示换成「持续生效：开 / 关」按钮（`_condHold`）；打开编辑器时从条件串回读勾选状态、输入框只显示条件本身；保存时按勾选加 / 去 `while+` 前缀。

## 说明

- 防重复移除：新增 `_whilePurging`（键 = `侧:键`），发出移除后等效果真的消失再解锁，避免引擎 `InstantlyRemoveEffectByKey` 动画期间每帧重复发。
- 持续键不被「获得后 N 回合失效」移除：`CheckHoldExpireSide` 增加可选 `triggers` 参数并在 `ParseTrigger(...).hold` 时跳过；`CheckTriggers` 的 `SpecialExpires` 循环与 `CheckSupportTriggers` 的 `SupportExpires` 循环也各加同款跳过。
- 兼容：不勾「持续生效」的配置行为完全不变；`saved_builds.txt` 格式没动，持续标记写在条件串前缀里（老版本读到会当普通条件串，不会崩）。
- `_whileHold` / `_whilePurging` 在 `BeginOnceBattle` 与 `ResetOnceSpecials` 里清空。

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误。
- tests/engine（size 4 / 8 / 16）：failures=0，ALL OK。
- tests/conditions（九组 + 新增 `while+hp<30` / `while:` / `持续 hp<30` / `持续3回合` / `while+` 空条件 / CondText 等 8 例）：ALL OK。


# v4.23.64 开发版（把审计出来的几个真 bug 修了）

发布：2026-11-29

- 交付包：`CricketArena_4.23.64.zip`（931946 字节，SHA256 `06405ed83801575e5ab62abd791fb42a3c67ec84a77c9f427f3f3939578fd5ed`，11 项，包内 rollback 仍是 4.23.39）
- DLL：`CricketArena.dll`（1019904 字节，SHA256 `be66dc4277198fb87b44dbe0600aff3e65dfa1490bfa111b8556ed474b75c844`）
- README.txt：126786 字节，SHA256 `3944dc09e22cfe08e8925627c312d932bd49bc78ad6ef0ec9ac65ec0dc69661c`（三处一致）
- 回退目标仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245ca15b…f79175b2`，未改动）

## 修复

- 赛后奖励写低队员等级：`ArenaRuntime.Play.cs` 的 `ApplyRewardTo` 原来 `b.Books[card.Key] = Mathf.Max(1, card.Value);`，而卡片等级是按队长算的（`MakeBookReward` 读 `winTeam.Lead`）→ 小队里队员这本书更高时会被打回队长的级别。现在改成 `Mathf.Max(have, Mathf.Max(1, card.Value))`，装备同理，只升不降。
- 词条预设丢「对对方」：`ArenaData.Slots.cs` 的 `ApplyPreset` 会 `SpecialFoe.Remove(k)`，但 `CapturePreset` 从来没采集、预设文件也只有 5 列 → 一存一取标记就没了。现在 `SpecialPreset` 加 `Foes`，文件加第 6 列，存与套对称处理。
- 淘汰赛战绩恒为 0 胜 0 负：`Tournament.cs` 的 `Report` 只在瑞士轮 / 循环赛 / 小组轮累加胜负，单败、双败和小组赛淘汰段从不记 → 冠军墙与对阵图都显示「0 胜 0 负」。现在任何赛制都累加。
- Esc 不成体系：配置界面的 `_scenePicker` / `_musicPicker` / `_pickerSide` / `_condBuild` 按 Esc 关不掉；锦标赛 Esc 链不清 `_honorPanel` / `_playPanel`（下次打开又冒出来）；战报与暂停抢同一个 Esc（一次按键两个动作）。现在按弹层从外到里退，关窗时清干净子面板，战报优先。
- 竞技场内存档静默失败：`Patches.cs` 的存档守卫只写日志 → 现在同时设 `ConfigStatus` 提示。
- 开始比赛静默失败：`StartConfiguredTournament` 的三条早退（人数没满 / 队伍不足 / 某队没人）现在都写明原因。
- 队伍与配置错位：`BuildTeams` 增加「自定义配置的 CharId 必须与这一格选中的角色一致」校验，不一致就回退角色默认配置并记日志。
- 同名保存静默覆盖：保存对话框会提示「已覆盖同名配置「名字」」。
- 文案：`TournamentEngine.SquadLabel` 的 `"3 v 3"` 改回 `"3 人"`，与 4.23.49 的改动一致。

## 说明

- 存档向后兼容：老 `special_presets.txt` 只有 5 列时第 6 列按空处理（等于「全部对自己」），`saved_builds.txt` 未改格式。
- 赛制、数值公式、奖励种类、条件语义、转盘与抽签逻辑都没有改动，本轮只修上面这些行为错误。
- 审计里还留了一批「体验 / 隐患」项（队伍方案落盘、满员奖励提示、存档行加版本头、角色列表每帧重建、诊断包导出）没有动，留到后续版本。

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误。
- tests/engine（size 4 / 8 / 16）：failures=0，ALL OK。
- tests/conditions（九组）：ALL OK。


# v4.23.63 开发版（助战的「每隔 X 回合」会真的往上叠）

发布：2026-11-28

- 交付包：`CricketArena_4.23.63.zip`（930757 字节，SHA256 `252a9c951d557c7368b4edd3d45980030eddcf2b76015e6b1de4115e66245301`，11 项，包内 rollback 仍是 4.23.39）
- DLL：`CricketArena.dll`（1018368 字节，SHA256 `8439a1bf70ba4eb7f3aaada2b42e5c2fbab85dd33fbba21e5588111b40bb75f5`）
- README.txt：125388 字节，SHA256 `f626e6a5c3375f7abfe9cb5f4c0f3d810255d8fa3306065a48bcf88c316af5cd`（三处一致）
- 回退目标仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245ca15b…f79175b2`，未改动）

## 修复

- 助战条件设成「每隔 X 回合」后不叠加：`ArenaRuntime.Supports.cs` 的 every 分支原本在 `HasEffectBase(tgt, kv.Key)` 为真时 `continue`，只补第一次，之后永远跳过。现在改成按「开战 1 个 + 每次到点 +1」维护目标份数：`_supportEveryHits` 记本场补了几次，`CountEffectExact` 比对手上实际份数并补足差额，第 6 回合（每 3 回合）共 3 个。
- 开战那一个：`ApplySupports` 原先只处理 `spec.immediate`，设了 every 的助战开战是 0 个；现在「everyN 且没有额外条件」时会先挂一个，和第 3、6、9… 回合补上的份数对齐。
- 封顶与诊断：同一条助战最多叠 9 份（`SupportStackCap`）；原版声明 `NoRepeat` 的助战叠不上去时记 `[arena] support no-repeat`，不再静默失败。

## 说明

- 助战行条件显示改走 `ArenaRuntime.SupportCondText`，显示「条件：每3回合再+1」；条件编辑器里助战的文案是「回合再补一个（叠加）」并带例子，词条仍是原来的「重新生效一次」。
- 词条的 every 行为不变（已在身上就跳过、不叠份）；助战的失效判定与「对对方」仍按整份生效。
- 日志 `[arena] support every N rounds KEY side= round= hits= have= want=` 可核对每回合份数；带额外条件（如 `every3+hp<50`）时不预挂开战那一个，到点且满足条件才补。

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误。
- tests/engine（size 4 / 8 / 16）：failures=0，ALL OK。
- tests/conditions（九组）：ALL OK。

# v4.23.62 开发版（随机池能调了 + 取消词条 / 助战会清掉旧条件）

发布：2026-11-28

- 交付包：`CricketArena_4.23.62.zip`（929914 字节，SHA256 `bb8002a44cf84b1a583cca81f05725d9521db64547358144692e0e4e1d206380`，11 项，包内 rollback 仍是 4.23.39）
- DLL：`CricketArena.dll`（1017344 字节，SHA256 `759c4c5463c78f645e4cbec8786e3180e694d9528e686bdc0259fa503f0b4750`）
- README.txt：124434 字节，SHA256 `18dc5b8924a28c7f57601158c3ba00a137cf0059a985d4bf440d710e9542576c`（三处一致）
- 回退目标仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245ca15b…f79175b2`，未改动）

## 修复

- 音乐 / 背景选择窗口的随机池按钮点不动：列表整行是一个 `UiTheme.Btn(r, "", …)`，宽 `r.width`，把右侧 `r.xMax - 106f` / `r.xMax - 128f` 的池按钮整块盖住了；IMGUI 里先画的控件先 `Event.Use()`，后面的池按钮收不到点击。整行按钮改成 `new Rect(r.x, r.y, r.width - 116f, r.height)`（音乐）与 `… r.width - 146f …`（背景）。
- 池按钮文案 `入池 / 出池` 是「当前状态」语义，与点击后的动作相反，容易误判；改成 `移出池 / 加入池`（点一下即切换），并把顶部提示改成「池默认是全部；点右侧『移出池』缩小范围，点『加入池』放回来」。
- 取消勾选词条 / 助战后旧条件不失效：新增 `ArenaData.PruneConditions(FighterBuild)`，把不在当前选择里的 key 从 `SpecialTriggers` / `SpecialExpires` / `SpecialFoe` / `SupportTriggers` / `SupportExpires` / `SupportFoe` 清掉；自带词条被点「移除」（进 `DisabledSpecials`）同样算取消。

## 说明

- 调用点：选人界面词条 / 助战每次勾选变化、`ArenaUI.Live.cs` 的 −1 与「移除」、`ArenaRuntime.Live.cs` 的取消助战、`ArenaData.ToSaved` 存档前、`BuildFromSaved` 读档后、`ArenaData.Slots.ApplyPreset` 换预设。
- `ApplyPreset` 另外把被替换 key 的 `SpecialFoe` 标记一并删掉（原来只删 triggers / expires）。
- 老存档里残留的孤立条件会在读档时被 `PruneConditions` 丢掉，不会带进下一场；池子的语义、抽签、赛制、数值都没动。

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误。
- tests/engine（size 4 / 8 / 16）：failures=0，ALL OK。
- tests/conditions（九组）：ALL OK。

# v4.23.61 开发版（「对对方」的效果真的会生效）

发布：2026-11-28

- 交付包：`CricketArena_4.23.61.zip`（928889 字节，SHA256 `285eb4e3afa23214f0a5b527e18f2505cbdcf25154039af3fa84ba58809295e6`，11 项，包内 rollback 仍是 4.23.39）
- DLL：`CricketArena.dll`（1015808 字节，SHA256 `6d1f5f60a431929d9e3b6d90638f7d3824cfabccd45781bd4cedf178c0f557a1`）
- README.txt：123528 字节，SHA256 `2d3191417cb4021223067712b43d581ad7d1f93ac73bbf45a1c346f232740bf1`（三处一致）
- 回退目标仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245ca15b…f79175b2`，未改动）

## 修复

- 勾「生效对象：对方」但触发条件留空（= 开战立即挂给对方）时，`DrawCondEditor` 的保存逻辑要求 `tr` 或 `ex` 非空才写入 `SpecialFoe` / `SupportFoe`，标记被丢掉，整条功能等于没开；改成只看开关本身。
- 配置列表的「条件设置」按钮以前只在写了条件时才显示「对对方 · 」前缀，现在勾了对方就一定显示（无条件时写「对对方 · 立即挂上」），状态可见。
- `RemoveDisabledSpecials(controller, build, HashSet<string> skip = null)` 增 `skip` 参数；开战收尾调用时传对手那边的 `SpecialFoe`，对手的「禁用自带词条」列表不会再删掉刚挂过去的效果。

## 说明

- 新增诊断日志：`[arena] foe specials L=[…] R=[…]`、`AddSpecial` 的 `-> L` / `-> R`、`AddSupport` 的 `-> L` / `-> R`、`special not applied … side=R`，便于判断「没生效」是没配好还是被后续流程抹掉。
- 触发条件语法、份数叠加、`afterN` 计时、存档两列（索引 14 / 15）全部沿用 4.23.60；老存档缺列 = 全部「对自己」。
- 只改目标解析的写入时机与禁用列表的清理范围，不动词条 / 助战数值与赛制。

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误。
- tests/engine（size 4 / 8 / 16）：failures=0，ALL OK。
- tests/conditions（九组）：ALL OK。

# v4.23.60 开发版（词条 / 助战的条件可以挂给对方）

发布：2026-11-28

- 交付包：`CricketArena_4.23.60.zip`（928116 字节，SHA256 `475e1fdf5dbd727cd9848ce5aaa34ef942b1d523f53aaf4482a4bafc09a3bce8`，11 项，包内 rollback 仍是 4.23.39）
- DLL：`CricketArena.dll`（1014784 字节，SHA256 `bf0679ef97361594ffad6e4fb304888427767ce639fa391ff8ec015d08c51b2b`）
- README.txt：122528 字节，SHA256 `e57292521d6259e9a97715438f917193cc4130db4279b5a40f51f2e4fd010f9a`（三处一致）
- 回退目标仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245ca15b…f79175b2`，未改动）

## 新增

- 条件设置窗口（词条 / 助战两个入口共用）右上角新增「生效对象：自己 / 对方」开关；选「对方」时，`ArenaData.FighterBuild` 的 `SpecialFoe` / `SupportFoe` 记下这条键。
- 触发时目标重定向：`ArenaRuntime` 新增 `FoeOf(ctl)` / `SpecialTarget(...)` / `SupportTarget(...)`；`CheckTriggers`、`EvaluateRoundSide`、`EvaluateSafeSide`、`CheckSupportTriggers`、`ApplySupports`、开战 `immediate` 段与 `AddDefaultSpecials` 全部按目标取控制器，`ConditionMet` 也按目标判定（`hp<50` = 对方血量）。
- 失效同样按目标：`CheckHoldExpireSide(..., HashSet<string> foeSet = null)` 按侧别传入 `LeftBuild?.SpecialFoe` / `RightBuild?.SupportFoe`，只移除对方身上的同名效果。
- 配置列表显示「对对方 · 条件：…」前缀，一眼能看出这条是给对方准备的。

## 说明

- 存档只追加两列（`SavedLine` 末尾索引 14 / 15，`ParseSavedLine` 用 `f.Length > 14` / `> 15` 保护）：老存档缺列 = 空集合 = 全部对自己，行为完全不变。
- 触发条件语法、份数叠加、`afterN` 计时口径都沿用原实现；`Clone()` 会一并复制两个集合（镜像对打 / 随机大乱斗不受影响）。
- 自己与对方可以各挂同名词条 / 助战，互不覆盖（键相同但控制器不同）。

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误。
- tests/engine（size 4 / 8 / 16）：failures=0，ALL OK。
- tests/conditions（九组）：ALL OK。

# v4.23.59 开发版（随机音乐 / 随机背景可以圈定范围）

发布：2026-11-28

- 交付包：`CricketArena_4.23.59.zip`（926820 字节，SHA256 `a77357dc0455dc1aba1634c63eefeeedce1e09c37b14b1c9adbcf7d2143ff5ba`，11 项，包内 rollback 仍是 4.23.39）
- DLL：`CricketArena.dll`（1012736 字节，SHA256 `aaf2e4269ad2aef0515e495f6b4f50671bd920e3f50ab9353236d08d7983d462`）
- README.txt：121595 字节，SHA256 `a72a3f674b58fa8a00b4a3ba73a9fcf3407b7887430089afe10fb8d4ef8072d1`（三处一致）
- 回退目标仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245ca15b…f79175b2`，未改动）

## 新增

- 战斗音乐窗口：每首曲子右侧加「入池 / 出池」，决定它参不参加「随机」；列表上方一行显示当前随机池（如 `12 / 38 首`）。
- 对战背景窗口：每个背景右侧同样有「入池 / 出池」，只把想轮换的几个放进去即可。
- 两个窗口都有「随机池：全部」按钮，一键恢复整库参与。
- 随机池落盘：`ArenaRuntime` 的 `MusicPoolKeys` / `ScenePoolKeys` 存 `BepInEx/plugins/CricketArena/music_pool.txt` 与 `scene_pool.txt`（一行一个曲目 Key / 背景名）；「全部参与」开关写 `ui.cfg` 的 `musicpoolall` / `scenepoolall`。

## 说明

- 默认全部参与，老存档行为不变；只影响「随机：开」时的抽取范围，手选曲目 / 背景、静音、自动下一项都不变。
- 池子被清空或条目已不存在时自动退回全部候选，不会一场都没背景 / 没音乐。
- 界面上池子为空也能继续调：点「随机池：全部」即恢复。

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误。
- tests/engine（size 4 / 8 / 16）：failures=0，ALL OK。
- tests/conditions（九组）：ALL OK。

# v4.23.58 开发版（修好选曲窗口的「静音」按钮）

发布：2026-11-27

- 交付包：`CricketArena_4.23.58.zip`（925013 字节，SHA256 `29f915313fd8cd41f7553f119fc08456e4ca3b7f9932afb4a537c80de935f5ed`，11 项，包内 rollback 仍是 4.23.39）
- DLL：`CricketArena.dll`（1008640 字节，SHA256 `9d27f1619d12ae1ea40462b7a725cadaf8546014c6c12172ca16c644c4b6ce73`）
- README.txt：120807 字节，SHA256 `6e5609cbf318b90d68300b2ce6359e50a99c513de5e71a040fc9aed1e703b2e6`（三处一致）
- 回退目标仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245ca15b…f79175b2`，未改动）

## 修复

- 「静音」按钮点不动：`UiTheme.TitleBar` 的拖动区默认宽 340，从 `win.x + 6` 起；选曲窗口的静音按钮画在 `win.x + 264`（96 宽），整块落在拖动区里。`HandleDrag` 在 MouseDown 里先 `e.Use()`，事件被吞掉，按钮既收不到点击也不写日志（整场 `LogOutput.log` 里没有一行 `[arena] music muted`，正是这个原因）。
- 修法：`HandleDrag` 改成按下只记候选（`_dragPending` / `_dragPressPos` / `_dragPressOffset`），只有拖动距离 `sqrMagnitude > 36`（6 像素）才进入拖动；MouseDown 不再 `e.Use()`，标题栏覆盖到的按钮都能点到。
- 静音期间拦截所有来源：`Patch_MusicLock` 前缀加 `if (ArenaRuntime.KeyActive && ArenaRuntime.MusicMuted) return false;`，原版 / 其它 MOD 也不会把音乐重新拉起来。
- 静音时点曲目行会提示「已静音：先把「静音：开」关掉才能试听」，不再像点了没反应。

## 说明

- 选择对战背景窗口的「随机」等同类按钮（画在标题栏范围内）一并修好。
- 只动窗口标题栏的鼠标处理与音乐播放拦截，赛制 / 存档格式 / 战斗数值不变。

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误。
- tests/engine（size 4 / 8 / 16）：failures=0，ALL OK。
- tests/conditions（九组）：ALL OK。
# v4.23.57 开发版（自动战斗不再「忽然变快」+ 移除锦标赛事件卡）

发布：2026-11-27

- 交付包：`CricketArena_4.23.57.zip`（924508 字节，SHA256 `b88adeb671f38c019f27d923b2ae04059a03a705d2403e51a08ba82541f69d07`，11 项，包内 rollback 仍是 4.23.39）
- DLL：`CricketArena.dll`（1008640 字节，SHA256 `022292172cfab939a1841e397497a21a4619dcdb8dd8eea75c569ec04a93e076`）
- README.txt：119823 字节，SHA256 `b553dca8b2ad0ac9d63274efd66052b05b23bde39bfceb484b833d8c03c6bfc6`（三处一致）
- 回退目标仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245ca15b…f79175b2`，未改动）

## 变更

- 自动战斗「忽然变快」：`TickAutoTimeScale` 在压完 `Time.timeScale` 之后再调新增的 `EnforceVanillaSpeed(want)`，每帧核对原版 `_currentSpeedTime` / `_speedTime`，漂了就 `SetVanillaSpeed(want)` 并限频写 `[arena]` 日志。以前只压 `timeScale`，本体把原版字段改回 2 倍时，回合动画与出招间隔仍按快的跑。
- 回合节奏：`TempoGateOpen` 改成按 `CombatManager.Instance.CurrentRounds` 自同步，回合号一变就把 `_roundAt` 归零并返回 false，至少停满 0.45 秒，堵住日志里 d=0.13 那种两回合连推；`ResetBattleTempo` 一并清 `_gateRound`。
- 事件卡下线：开关、事件池、命中后的规则追加（`MatchEventRules` / `EnsureMatchRules` / `ApplyExtraRule` / `RestoreMatchRules`）、满场观众与名医义诊的数值加成、玩法面板里的那一行、`ui.cfg` 的 `eventcards` 全部删除；`ArenaRuntime.Tournament.cs` / `ArenaRuntime.Rules.cs` / `ArenaRuntime.cs` / `ArenaUI.cs` / `ArenaUI.Play.cs` / `UiTheme.cs` 的引用同步清理。

## 说明

- 老 `ui.cfg` 里的 `eventcards` 行会被直接忽略，不需要手动清理。
- 保留：赛后奖励（胜方自动挑一个）、冠军墙、决赛三局两胜、抽签、转盘。
- 只改倍速核对与回合闸门，不动赛制 / 存档格式 / 战斗数值公式。

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误。
- tests/engine（size 4 / 8 / 16）：failures=0，ALL OK。
- tests/conditions（九组）：ALL OK。
# v4.23.56 开发版（赛后奖励改成赢家自动挑 + 修好事件卡不生效）

发布：2026-11-27

- 交付包：`CricketArena_4.23.56.zip`（925496 字节，SHA256 `c4a823c962f7bd00a00981ad77766aeb3062e424da5143e137840bc373cdf3e2`，11 项，包内 rollback 仍是 4.23.39）
- DLL：`CricketArena.dll`（1011712 字节，SHA256 `d85cd7bde00aa7e9d32ae963e54acdb0d6c1640a37a3326389d43c2ef5f68c88`）
- README.txt：118488 字节，SHA256 `2b14451f1fca935a25cdfeafbf17e7318465c6749368b0cf1f45497bb555fc9c`（三处一致）
- 回退目标仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245ca15b…f79175b2`，未改动）

## 变更

- 赛后奖励不再弹「三选一」窗口：`BuildRewards` 改成建 武学 / 词条 / 助战 三张候选，`PlayRnd` 随机挑一张，`ApplyRewardTo` 当场发给胜方全体成员；`RewardPending` 保持 false，下一场按原来 8 秒节奏自动续上。
- 新增 `RewardLastNote`，奖励结果同时写进 `ConfigStatus`（窗口底部状态栏）与日志 `[tour] reward auto team=… card=… pool=…`。

## 修复

- 事件卡「开了没效果」：`ArenaRuntime.Rules.SetRules` 现在先清 `_rulePatched`、写入玩家规则后再 `EnsureMatchRules()` 把本场事件禁令补回去，规则面板点一下不会再把事件禁令整份冲掉。
- 「官府查械」（`OnlyAttack`）与玩家「只准嘴攻」（`OnlyTalk`）同时挂时会把所有动作全禁掉、`PickWeightedAction` 返回 null 导致禁令失效：`ApplyExtraRule` 改成以 `_ruleBaseline | add` 为准，并在两条「只准」之间互斥清除。
- 本场事件现在显示在窗口底部状态栏：`ArenaUI.cs` 状态行改成 `MatchEventLine()` 在前、`ConfigStatus` 在后并用 `UiTheme.LabelFit` 画；`PrepareAndApply` 收尾 `ConfigStatus = MatchEventLine();`，`MatchBegin()` 之后补 `EnsureMatchRules();` 兜底。
- 玩法面板「事件卡 / 赛后奖励」两段说明同步成新行为（去掉「三选一」，写明自动挑与状态栏可见）。

## 说明

- 只改赛后奖励与事件规则的处理；赛制、存档格式、战斗数值计算未动。
- 奖励依旧是「本届有效」：写进参赛队伍成员的配置，导出存档后才进存档位。

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误。
- `tests/engine` size 4 / 8 / 16：`failures=0` + `ALL OK`。
- `tests/conditions`：九组 `ALL OK`。

# v4.23.55 开发版（转盘提示改「下面」+ 选择对战背景加随机）

发布：2026-11-27

- 交付包：`CricketArena_4.23.55.zip`（924819 字节，SHA256 `45e3b8f9b95161fd7d8b34f7c594cc8ce1a76d59abf461e646e2eacf57c6cc53`，11 项，包内 rollback 仍是 4.23.39）
- DLL：`CricketArena.dll`（1010688 字节，SHA256 `7f9b26c974cb9f80d5bb00bffbe73865302ebc7949f7a8044a7d4970d5693bf7`）
- README.txt：117292 字节，SHA256 `6078b8a9f12653ee88875dd6012f21462b8fdad8d64bd5675ea0b309bf4df435`（三处一致）
- 回退目标仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245ca15b…f79175b2`，未改动）

## 修复

- 转盘名册视图那行提示的「上面是这个方案已选的人」改成「下面是…」：名单确实在这行文字下面，原来的「上面」是笔误。

## 新增

- 选择对战背景窗口顶排新增「随机：开 / 关」（`new Rect(win.xMax - 620f, win.y + 14f, 140f, 32f)`）→ `ArenaRuntime.SetSceneRandom(!ArenaRuntime.SceneRandom)`；打开后每场开打前从可选场景里重抽一个。
- `ArenaRuntime` 新增 `SceneRandom`、`_sceneRandPick`、`EffectiveSceneName()`、`ScenePickLabel()`、`SetSceneRandom(bool)`、`RerollSceneRandom()`；`ApplySceneVisuals` 与「场景自带音乐」回退改读 `EffectiveSceneName()`；`MatchBegin` 里 `RerollSceneRandom(); ApplySceneVisuals(manager); RerollMusicRandom();`。
- 主界面背景按钮随机时显示「对战场景：随机」，关掉随机回到手选的那个场景。

## 说明

- 随机开着时「自动下一项」不再顺移场景；点具体某个场景或「使用默认背景」会自动关掉随机；`scenerandom` 记进 `ui.cfg`。
- 随机池取 `AddressKey == null` 的场景（与列表里能选的一致）；战斗数值 / 赛制 / 存档格式未改。

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误。
- `tests/engine` size 4 / 8 / 16：`failures=0` + `ALL OK`。
- `tests/conditions`：九组 `ALL OK`。

# v4.23.54 开发版（撤掉锦标赛静音钮 + 转盘提示整行显示 + 助战奖励显示效果 + 音乐随机）

发布：2026-11-27

- 交付包：`CricketArena_4.23.54.zip`（924158 字节，SHA256 `e6f674884f62f666aaadd4bc036e3412efbb25b7a38b98f2ed32df95b7e34f8d`，11 项，包内 rollback 仍是 4.23.39）
- DLL：`CricketArena.dll`（1009664 字节，SHA256 `8bdbe2b8c3827b773475f704c8ecfa23c1417443f257eea8792fc6921dc75d40`）
- README.txt：116513 字节，SHA256 `a7013fb94340101ed6341745fe7287cb2a54a44cd86c89c29bcebaa8aa062642`（三处一致）
- 回退目标仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245ca15b…f79175b2`，未改动）

## 修复

- 锦标赛设置窗口底部的「静音：开 / 关」撤掉（只留「战斗音乐：X」）；两处音乐按钮文案统一走 `ArenaRuntime.MusicPickLabel()`，静音仍在选曲窗口里切。
- 转盘右侧提示被省略号吃掉：提示改成独占一整行（`listTop = win.y + 212f`、页签与模式 chip 上移到 `listTop - 52f`、`new Rect(listX, listTop - 26f, listW, 24f)`），整句交给 `UiTheme.LabelFit`。
- 助战奖励显示成内部 key（「助战：第 C939_1 位」）：`MakeSupportReward` 改读 `info.Desc` 取「：」前的效果名，标题 `助战：「名字」`，说明带完整效果（超 70 字截断）。
- 奖励卡排版：`DrawRewardPopup` 窗口 900×470、`cardH = Mathf.Min(212f, win.height - 196f)`，标题与说明改换行排版（`rewtitle` 样式），长名字不裁也不压「选这个」。

## 新增

- 选曲窗口新增「随机：开 / 关」（`win.x + 366f, 96x32`）→ `ArenaRuntime.SetMusicRandom()`；`PlaySelectedMusic()` 随机时用 `_musicRandPick`，`MatchBegin` 里 `RerollMusicRandom()` 每场重抽；随机开着时 `AdvanceAutoNext()` 不再顺移。
- `ArenaRuntime.MusicPickLabel()`：静音 / 随机 / 曲名 / 关卡默认，一处给主界面与锦标赛共用。

## 说明

- 点具体某一首或「使用关卡默认音乐」会自动关掉随机；`musicrandom` 记进 `ui.cfg`。
- 赛制 / 数值 / 存档格式未改，只动界面排版与选曲逻辑。

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误。
- `tests/engine` size 4 / 8 / 16：`failures=0` + `ALL OK`。
- `tests/conditions`：九组 `ALL OK`。

# v4.23.53 开发版（锦标赛窗口能选战斗音乐 + 文字不再被裁）

发布：2026-11-27

- 交付包：`CricketArena_4.23.53.zip`（923355 字节，SHA256 `7cdcf0fdfe9147f052b9d4b56a4166dcea20b603aa81de3f0a295afb5928c9fe`，11 项，包内 rollback 仍是 4.23.39）
- DLL：`CricketArena.dll`（1009152 字节，SHA256 `2730e9040ccf77dfea10e9db9ecc0e4e64288be5438d2da5d0222d9b126712de`）
- README.txt：115240 字节，SHA256 `04acd6663a1ed0d765e1ca9c846cb6056f899873497e52c8da0fb8d01885a3f3`（三处一致）
- 回退目标仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245ca15b…f79175b2`，未改动）

## 新增

- 锦标赛设置窗口底部多了「战斗音乐：X」按钮（`new Rect(mux, win.yMax - 70f, 250f, 44f)`，`mux = Mathf.Max(win.x + 448f, win.xMax - 572f)`）：不用先退回主界面，直接打开原来的选曲窗口（860×720，可试听、可选「使用关卡默认音乐」、可选自动下一项）。
- 同一排右侧「静音：开 / 关」（`mux + 258f, 130f, 44f`）→ `ArenaRuntime.SetMusicMuted(!ArenaRuntime.MusicMuted)`，锦标赛里直接切静音。
- `UiTheme.LabelFit(Rect, string, GUIStyle)`：单行文字放不下时先按比例缩字号（`fsMin = Mathf.Max(9, Mathf.RoundToInt(fs0 * 0.72f))`），缩到下限仍放不下才 `Ellipsize()` 加「…」。

## 修复

- 转盘右侧提示被裁：名册视图里「上面是这个方案已选的人，点「移出」去掉」只显示到「点『」——原来是固定宽 + `TextClipping.Clip`。`ArenaUI.Wheel.cs` 的名册提示与「全部角色直接抽；想自选先点「新建方案」」都改用 `UiTheme.LabelFit`，文案不变也能整句读完。
- 弹层收口：`overlayOpen` 加 `|| _musicPicker`（选曲窗口打开时背景控件一起禁用），`DrawTournamentSetup` 末尾改成 `if (_musicPicker) DrawMusicPicker(vw, vh); else if (_pickerSide >= 0 || _squadTeam >= 0) DrawCharacterPicker(vw, vh);`；关闭按钮 /「开始比赛」/ Esc / 进锦标赛入口都会复位 `_musicPicker`。

## 说明

- 选曲、静音、自动下一项、关卡默认这些逻辑与主界面完全共用（`ArenaRuntime.MusicIndex`、`MusicMuted`、`PlaySelectedMusic()`），本轮只加了入口，没有第二套状态。
- `LabelFit` 不改任何样式的 `wordWrap`，也不改布局尺寸，只在放不下时临时换一个缩了字号的派生样式画这一行。

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误。
- `tests/engine` size 4 / 8 / 16：`failures=0` + `ALL OK`。
- `tests/conditions`：九组 `ALL OK`。

# v4.23.52 开发版（转盘方案只显示已选人物 + 配置列表不再出现赵活）

发布：2026-11-27

- 交付包：`CricketArena_4.23.52.zip`（922802 字节，SHA256 `59e113dcf61b7fca95c84c5be4ee545fe96268e44d52062530a304c5e0739378`，11 项，包内 rollback 仍是 4.23.39）
- DLL：`CricketArena.dll`（1008128 字节，SHA256 `859f550479aec69977737e18a26aa076c983aa9ef5dc14cc73ea9cf887b49045`）
- README.txt：114140 字节，SHA256 `3ef3ca75a3884334e280d0b344acb039cc9d5828c1fa92db7c9a6dbe7e970d4e`（三处一致）
- 回退目标仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245ca15b…f79175b2`，未改动）

## 新增

- 方案名册视图：选中方案时右侧名单默认只列这个方案里已经选好的人，顺序与 `wheel_schemes.txt` 存盘一致；名单页签行新增「全部候选 / 只看已选」chip（`new Rect(listX + 194f, listTop - 28f, 104f, 26f)`）随时切换。
- 空名册提示：「这个方案里还没选人，点「全部候选」去挑」，不再只留一片空白。
- 顺手：在名册视图里点「角色 / 配置」页签会直接跳到全量列表的对应页签（`_wheelShowAll = true`），先切页签再挑人，不用先去找开关。

## 修复

- 转盘「配置」列表里出现赵活：「配置」候选统一过新增的 `WheelBuildEligible(SavedBuild sb)`——名字为空、或 `sb.CharId == ArenaData.PlayerKey` 的一律排除；`ResolveWheelEntry()` 的 `b:` 分支、`RefreshWheelPool()`、`FillWheelRows()` 三处都过这道闸，`buildCount`（配置页签 chip 的计数）也只数合格项。老方案里存过的赵活配置项在加载时被自动跳过。
- 视图复位：`NewWheelScheme()`、点最左「全部角色」chip、点方案 chip 三处都设 `_wheelShowAll = false`，不会切完方案还停在「全部候选」。

## 说明

- 只改转盘界面的名单筛选与候选过滤：`wheel_schemes.txt` / `wheel_alias.txt` 格式、抽人逻辑（`StartWheelSpin` / `ApplyWheelPick`）、写入 `TournamentSetup*` 的方式、存档格式都没动。
- `WheelItem.Label` 语义保持不变（`WheelUsedSlot()` 匹配仍靠它），名册视图只是换了一层筛选与展示。

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误。
- `tests/engine` size 4 / 8 / 16：`failures=0` + `ALL OK`。
- `tests/conditions`：九组 `ALL OK`。

# v4.23.51 开发版（按钮文字不再被切掉）

发布：2026-11-26

- 交付包：`CricketArena_4.23.51.zip`（922096 字节，SHA256 `7079063a5e9b2530ebed40790535ce208423cb8c1653cd839c9910aedfc14be2`，11 项，包内 rollback 仍是 4.23.39）
- DLL：`CricketArena.dll`（1007616 字节，SHA256 `d0c90a2322eb9a846458cf068d2dd5c6af9e95ce44ae173291da749693845b70`）
- README.txt：112810 字节，SHA256 `4cad4bf4c8d9cd05baf4cb5e73abb902983f68f1559d3127d2e24c6ad3943fef`（三处一致）
- 回退目标仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245ca15b…f79175b2`，未改动）

## 修复

- 按钮文字被硬切：以前所有样式统一 `clipping = TextClipping.Clip`，按钮又是固定宽高，字号一调大或名字一长就只剩半句话。新增 `UiTheme.Btn(Rect, string)` / `UiTheme.Btn(Rect, string, GUIStyle)`，界面里 219 处 `GUI.Button(...)` 全部改走它。
- 自适应顺序：放得下照原样画 → 逐级缩小字号（`fsMin = Mathf.Max(9, Mathf.RoundToInt(fs0 * 0.6f))`）→ 仍然放不下且按钮够高（`r.height >= fsMin * 2.15f + 2f`）就换成换行样式排两行 → 最后才 `Ellipsize()` 截断加「…」。
- 小队成员按钮的名字从 `Trim(ArenaRuntime.NameOfBuild(mem), 5)` 放宽到 `Trim(..., 8)`，剩下的交给自适应，不再先砍一刀。

## 说明

- 只改按钮怎么画：矩形尺寸、布局、交互逻辑都没动；字号回到 1.0 时观感与以前一致。
- 新增样式缓存 `_btnFit`（key = `RuntimeHelpers.GetHashCode(baseStyle)` + 字号 + 是否换行），`Build()` 里随 `_derived` 一起清空；无存档 / 配置格式改动。

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误。
- `tests/engine` size 4 / 8 / 16：`failures=0` + `ALL OK`。
- `tests/conditions`：九组 `ALL OK`。

# v4.23.50 开发版（自定义配置名不再污染默认人物列表）

发布：2026-11-26

- 交付包：`CricketArena_4.23.50.zip`（921165 字节，SHA256 `abf1e00cc70ffb04dcbb2c371a01e892cf4b96ea151fc9f6ed322fe2d0529448`，11 项，包内 rollback 仍是 4.23.39）
- DLL：`CricketArena.dll`（1006592 字节，SHA256 `3ca684210143a7de11406c77e9b93c41e0418f9f6ad303970f992b2655e48c7f`）
- README.txt：111925 字节，SHA256 `edc6149305a4b79a7ddd0ebc17c93b975abceb2aab56157872f5d2493d20fe8f`（三处一致）
- 回退目标仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245ca15b…f79175b2`，未改动）

## 修复

- 默认人物不再继承自定义配置名：`ArenaData.NewBuild()` 里那句 `var saved = SavedBuilds.FindLast(x => x != null && !string.IsNullOrEmpty(x.Name) && x.CharId == charId); if (saved != null) build.DisplayName = saved.Name;` 删掉，默认人物只带 `CharId`。以前把某人物另存为配置并改成「1」，之后从默认人物列表选同一个人物就会显示成「1」。
- 界面取名字的第二层兜底一起删掉：`ArenaData.CustomNameFor()` 整份移除，`ArenaUI.TournamentName()` 改成只返回 `c.Name`，`ArenaRuntime.NameOfBuild()` 回退 `NameOf(CharId)`。以前就算 build 没被回灌，名字栏 / 对阵图 / 战报与统计也会被顶成配置名。

## 移除

- `ArenaData.CustomNameFor(string charId)`：全仓唯一语义就是「按角色 Key 复用配置名」，与「配置名只属于配置」冲突。

## 说明

- 自定义名字仍然只属于「保存下来的配置」：`ToSaved()` / `SavedLine()` 里的 `Name` 是 `SavedBuild` 的独立字段，`BuildFromSaved()` 照旧 `DisplayName = sb.Name`，从配置页签或转盘选中该配置时仍显示配置名。
- `saved_builds.txt` 无需迁移：之前被带偏的默认人物显示名，下次进界面就恢复正常，配置名本身不会丢。
- 只改名字来源，数值覆盖、存档格式、战斗逻辑都没动。

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误。
- `tests/engine` size 4 / 8 / 16：`failures=0` + `ALL OK`。
- `tests/conditions`：九组 `ALL OK`。

# v4.23.49 开发版（转盘配置只显示自定义名 + 转盘改名生效 + 抽签对小队模式生效）

发布：2026-11-26

- 交付包：`CricketArena_4.23.49.zip`（921049 字节，SHA256 `04c2d4f5627b865362daaf30441546478405d604324f89bca44e1bd899bac02b`，11 项，包内 rollback 仍是 4.23.39）
- DLL：`CricketArena.dll`（1007104 字节，SHA256 `ef3b60605e7d0e17e819242f8e7f30a1cc3ed169397fcbd97d8ba9aa6811995a`）
- README.txt：110917 字节，SHA256 `9f5be25e0cef76ac32674728a1fa0676bbc97806e45fd6686d904bc269bcc342`（三处一致）
- 回退目标仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245ca15b…f79175b2`，未改动）

## 修复

- 转盘「配置」名单只显示自定义名：`WheelBuildLabel()` 在没有自定义名时会拼成「角色名 · 配置名」，同一个配置看两遍名字。新增 `WheelBuildDisplay()`（DisplayName → 配置名 → 角色名），`WheelItem` 加 `Show` 字段。
- 转盘改名真正生效：`WheelLabelWithAlias()` 写好后全仓零调用，显示处一律读 `it.Label`。新增 `WheelShown()`（先取 `Show` 再叠别名），名单、圆心铭牌、抽中提示、改名面板标题统一走它。
- 抽签对小队模式生效：`RotateList()` 的 `list.Count != expect` 守卫在并行表长度对不上时整份跳过，`TournamentSetupTeams` 常常对不上 → 队伍顺序原地不动。改成先 `PadLotteryParallel(n)` 补齐裁平、再 `ReorderList<T>()` 按 `order[]` 整体重建四张表。
- 抽签落定的指针：`ApplyLotteryPick()` 抽完不更新 `_lotLastPick` / `_lotAngle`，中签队伍已被转到第 1 位而圆心还指旧号位。改成 `_lotLastPick = 0` + 指针转到第 1 格。

## 新增

- `SyncSquadLeads()`：小队模式下把「单人位」的 `TournamentSetup[i]` 同步成队伍第一名成员，`FillTeamsRandom()` 收尾也调一次，抽签列表与队伍不再错位。
- `LotteryLabel()` 小队分支改成「第 N 队（成员…）」，不再拿单人赛那个孤立角色名冒充整支队伍。

## 说明

- 只改显示与抽签排序：抽到谁、队伍成员、战斗公式都没有动；`Label` 保留原语义，供 `WheelUsedSlot()` 的 `tb.DisplayName == it.Label` 匹配，避免「第 N 队」标记回归。
- 抽签提示原来写「首轮是 1 号种子对最后一位」，实际 `BuildElim()` 是 `first[s].A = s*2; first[s].B = s*2+1;`（1 对 2、3 对 4），文案一并改对。
- 顺带修「每队人数」显示 `3 v 3` → `3 人`。

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误。
- `tests/engine` size 4 / 8 / 16：`failures=0` + `ALL OK`。
- `tests/conditions`：九组 `ALL OK`。


# v4.23.48 开发版（锦标赛玩法窗口文字不再被裁 + 移除场地 / 天候 + 修好输入法退格误删）

发布：2026-11-26

- 交付包：`CricketArena_4.23.48.zip`（920022 字节，SHA256 `9d295202b02e802551a6b5ab6f9dfd55fa99b83c14ff526052bdce9c6d8c7a6e`，11 项，包内 rollback 仍是 4.23.39）
- DLL：`CricketArena.dll`（1005568 字节，SHA256 `e539a20baca071b3daca94a27ac1bbaad0e3b0d576bfda94c442f14b91380a62`）
- README.txt：109862 字节，SHA256 `7670bb28945d5b9f2eaa60d1983e0841ad81a425ffe6dcb6422d7cdf3321ed79`（三处一致）
- 回退目标仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245ca15b…f79175b2`，未改动）

## 修复

- 「锦标赛玩法」窗口里的说明只显示半句：`PlayToggle()` 把描述画在固定 24px 高的矩形里，而 `UiTheme.Hint` 不换行，字体一放大就更明显。改成派生 `wordWrap` 的 `playhint` 样式，先用 `CalcHeight()` 算每段描述的高度，行高与窗口高度都按当前字号动态计算。
- 保存人物设置时输入法删拼音字母会把已上屏的字一起删掉、退格像删两个字：`Update()` 里又手动 `Substring()` 删了最后一个字符，而 `GUI.TextField` 自己已经处理过退格 → 双重删除。删掉手动退格。
- 回车保存加了输入法判断：只在 `UnityEngine.Input.compositionString.Length == 0`（没有候选串）时才保存，选字时按回车不会把名字提前存掉。

## 移除

- 场地 / 天候整块功能删除：`ArenaRuntime.Field.cs` 整份（毒雾每回合 1% 掉血、泥地轻功 -15、夜战暗器 +10 / 命中 -10、擂台伤害 +20%）、`ArenaUI.Rules.cs` 里的场地按钮行、按轮次自动换场地（`FieldRotation` / `RotationFieldFor()` / `MatchFieldOverride` / `ActiveField`）、`ui.cfg` 的 `field` 与 `fieldrot` 两项。
- 事件卡只剩六张：禁绝招令、禁暗器令、禁嘴攻令、官府查械（只准捅人）、满场观众（嘴力 +20）、名医义诊（抗毒抗麻 +50）；原来四张只用来换场地的牌（暴雨 / 夜袭 / 毒雾弥漫 / 擂台大会）一并删除。

## 说明

- 只改界面与手感：战斗数值公式、事件卡 / 三选一奖励 / 决赛三局两胜的判定、抽签与转盘的抽取逻辑、存档格式都没动。
- `ArenaRuntime.cs` 不再每回合调 `TickFieldRound()`，也不再在 `SetStat` 之前调 `ApplyFieldStats()`。

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild` → 0 警告 0 错误（强制重建，避免增量假成功）。
- `tests/engine` size 4 / 8 / 16 → `failures=0` + `ALL OK`；`tests/conditions` 九组 → `ALL OK`。
- 装机：`dist` / `release\CricketArena` / 游戏 `BepInEx\plugins\CricketArena` 三处 DLL 同哈希，README.txt 三处同为 109862 字节。

# v4.23.47 开发版（转盘绕圆心转 + 12 格减速旋转 + 整格高亮 + 圆心名牌）

发布：2026-11-26

- 交付包：`CricketArena_4.23.47.zip`（921109 字节，SHA256 `6a7a9fcd9b14649674573c6ff0c0502d97dc2c8f001c50d150ec54d9eb0e69c9`，11 项，包内 rollback 仍是 4.23.39）
- DLL：`CricketArena.dll`（1009152 字节，SHA256 `bb1cddbc0b4aff8e7f4fbf582ba7190bda26b3f792e47f3bf2812bfc141ad475`）
- README.txt：108985 字节，SHA256 `f660054afbd769b10078935ae6d2257f2ccce5cd83f9e70d3aa481e3053b688d`（三处一致）
- 回退目标仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245ca15b…f79175b2`，未改动）

## 修复

- 转盘不再绕着窗口里某个点公转：界面全局有 `GUI.matrix` 缩放，`GUIUtility.RotateAroundPivot` 按屏幕坐标旋转，传进去的圆心被多缩了一次，支点就漂了。改成在当前坐标系里 `mat * T(pivot) * R(angle) * T(-pivot)`，转盘与抽签盘同时改。
- 「看起来不像在转」：扇区数等于候选人数，107 人就是 107 条 3.36° 的发丝细扇区，60fps 开转每帧约 15°，远大于半格，于是频闪 / 倒转（车厢轮效应）。改成视觉扇区最多 12 格。
- 中奖高亮只有 3° 一条细针，看着像第二根指针；改成中奖者所在整格染暗红（`WheelHighlightSlice()`）。
- 圆心名字压在饼图径向线上、还会溢出盘边；改成圆心浅色名牌 `DrawWheelCenterPlate()` + `WheelShortLabel()`（12 字截断）。
- 指针尖端压在盘沿上；下移 22px 贴住盘沿；转速 3 圈 / 2.8 秒、ease-out 二次。

## 变更

- 移除「随机大乱斗」按钮（`ArenaUI.Rules.cs` 的 `RandomBrawl()` 与 `BrawlBuild()` 一并删掉），「玩法与规则」里的「一键布置」只留「镜像对打」。
- 抽签盘 `ArenaUI.Lottery.cs` 同口径（`LotteryTexture()` + `LotHighlightSlice()`）。

## 说明

- 只改画面与入口：抽取逻辑（先随机定中奖者再反推角度）、方案、改名、写入第 N 位 / 第 N 队都没动。

## 验证

- `dotnet build -c Release -t:Rebuild` → 0 警告 0 错误。
- `tests/engine` size 4/8/16 → `failures=0` + ALL OK；`tests/conditions` 九组 ALL OK。
- 另用 numpy + PIL 按同样算法离线复刻贴图，核对 12 格交替、整格高亮与指针落点一致。


# v4.23.46 开发版（锦标赛：轮次场地 + 事件卡 + 赛后奖励 + 冠军墙 + 决赛三局两胜 + 抽签）

发布：2026-11-26

- 交付包：`CricketArena_4.23.46.zip`（920812 字节，SHA256 `7f82f7f4b893cdba43433224b23fa232d5a9904fdb8e11d6cb89c0e16b90605c`，11 项，包内 rollback 仍是 4.23.39）
- DLL：`CricketArena.dll`（1009664 字节，SHA256 `b83486325d2aefa57f3ce4a2dfa77f3d5212dec44336414190431a46ad00b416`）
- README.txt：107601 字节，SHA256 `c8a893103934d6f6ddc0c3094ee1499faecaac3cbdc2eb85481815ad05622f2e`（三处一致）
- 回退目标仍是 4.23.39（`release/rollback/CricketArena.dll` = 965632 字节，`245ca15b…f79175b2`，未改动）

## 新增

- 锦标赛玩法面板（新文件 `ArenaUI.Play.cs`）：四个开关写进 `ui.cfg`（`fieldrot` / `eventcards` / `rewardcards` / `finalbo3`）。
- 轮次场地：`ArenaRuntime.Play.cs` 的 `RotationFieldFor()` 按本轮队伍数给场地（16 强毒雾、8 强泥地、4 强夜战、决赛擂台），`ActiveField` 统一给 `ArenaRuntime.Field.cs` 的 `ApplyFieldStats / TickFieldRound` 用。
- 事件卡：`ArenaEventKind` 11 种（暴雨 / 夜袭 / 毒雾 / 擂台大会 / 禁绝招 / 禁暗器 / 禁嘴攻 / 官府查械 / 满场观众 / 名医义诊），禁招类临时加 `ArenaRuleFlags`，数值类 `ApplyEventStats` 直接改本场 `CombatStat`。
- 赛后三选一（`ArenaReward`）：胜方最多 3 张（武学升级 / 装备 / 词条 / 助战，整队生效），败方拿一本武学当安慰；`RewardPending` 期间不自动开下一场。
- 冠军墙：`champions.txt` + 锦标赛设置「荣誉室」（新文件 `ArenaUI.Honor.cs`，按时间倒序）。
- 决赛三局两胜：`TournamentBoTarget()` 只对决赛返回 3，其它场次 1；计数走 `TMatchLeftWins/TMatchRightWins`。
- 抽签（新文件 `ArenaUI.Lottery.cs`）：转盘决定 1 号种子，`ApplyLotteryOrder()` 旋转四条队伍列表，决定首轮对阵。

## 说明

- 场地 / 事件卡都只改「本场」数值（`Compute` 之后、`SetStat` 之前），`ClearMatchModifiers()` 打完还原，不写存档。
- 奖励写进本届参赛队伍的 `FighterBuild`（导出存档后才落盘），不影响已有存档。
- `CancelTournament()` / `ExitTournament()` 同时 `ClearMatchModifiers()` + `CloseReward()`，中途退出不会把场地 / 禁招规则留到下一局。

## 验证

- `dotnet build -c Release -t:Rebuild`：0 警告 0 错误。
- `tests/engine` size 4/8/16：`failures=0` + `ALL OK`；`tests/conditions` 九组 `ALL OK`。
- 装机：DLL 与 README.txt 已复制到 `release/CricketArena/` 与游戏插件目录（三处同哈希）。
# v4.23.45 开发版（场地 / 天候 + 随机大乱斗 + 镜像对打 + 只准捅人）

发布：2026-11-26

- 交付包：`CricketArena_4.23.45.zip`（912215 字节，SHA256 `4eec224b65023222e7835780379d40dcc68a02e858289b3fa6e624d987bd274e`，11 项，包内 rollback 仍是 4.23.39）
- DLL：`CricketArena.dll`（990208 字节，SHA256 `faac4acbd4b9a165808bdf6654fa6e139a9cd79a97a20fda72116a14fb319dab`）
- 回退目标仍是 4.23.39（`release\rollback\CricketArena.dll` = 965632 字节，`245ca15b…f79175b2`，未改动）

## 新增

- 场地 / 天候，新文件 `ArenaRuntime.Field.cs`：`ArenaFieldKind { None, Poison, Mud, Night, Ring }`；`SetField()` 把 `field=` 写进 `ui.cfg`，下次启动沿用。
- 毒雾 = 每回合双方各掉 `Max(3, 1% 最大血量)`；泥地 = 双方轻功 -15；夜战 = 双方暗器 +10、`WeaponHitAddition` -10；擂台 = 攻 / 暗器 +20%。
- 随机大乱斗：一键让双方角色、数值、武学、天赋、装备、词条、助战全随机（`BrawlBuild` + `ArenaData.NewBuild`），直接开战。
- 镜像对打：把一侧整套 `FighterBuild` 用 `Clone()` 复制到另一侧，用于左右对照。
- `ArenaRuleFlags.OnlyAttack`（只准捅人 = 裸拳局），与 `OnlyTalk` 互斥，`IsActionBanned()` 里与单项禁令叠加。
- 「规则」窗口改叫「玩法与规则」：出招禁令 / 场地 / 一键布置 / 回合上限 / 清除全部规则 分区。

## 说明

- 场地在 `PrepareAndApply` 里 `Compute` 之后、`SetStat` 之前调 `ApplyFieldStats(left, right, manager)`，只改本场 `CombatStat`，人物存档数值不变。
- 毒雾在 `TickSpecialTriggers` 的 `CheckRoundLimit(gr)` 之后调 `TickFieldRound(gr)`，每回合开头结算，不改 `Time.timeScale`（4.23.34 的暂停跟随不受影响）。
- 擂台 +20% 只加 `AttackDamageAddition` / `WeaponDamageAddition`；绝招共用 `AttackDamageAddition`，所以也一并 +20%。
- 镜像对打：赵活只能站左侧，所以左侧是赵活时改成反向复制到左侧。

## 验证

- `dotnet build CricketArena.csproj -c Release -t:Rebuild`：0 警告 0 错误。
- `tests/engine` 4 / 8 / 16 人：`failures=0`、`ALL OK`；`tests/conditions` 九组 `ALL OK`。

# v4.23.44 开发版（小队模式「队内随机排列」）

发布：2026-11-26

- 交付包：`CricketArena_4.23.44.zip`（910190 字节，SHA256 `1a87c97f5d39e2de0891a1d1e6b22af61b340e89e93076eb7091769c2e29c02c`，11 项，包内 rollback 仍是 4.23.39）
- DLL：`CricketArena.dll`（985600 字节，SHA256 `19dbf69b3c550a3bdc5bae1d9dfa3d0491228b15479319a771af611945d741a4`）
- 回退目标仍是 4.23.39（`release\rollback\CricketArena.dll` = 965632 字节，`245ca15b…f79175b2`，未改动）

## 新增

- 锦标赛设置的小队模式里，「随机填充」右边新增「队内随机排列」按钮，调 `ArenaRuntime.ShuffleSquadOrder()`。
- 每支队伍各自洗一遍出场顺序（Fisher-Yates），队员不换队、不增减；第 1 位就是连战首发。
- 结果写进状态栏：「队内出场顺序已随机打乱（N 队）」；每队不足 2 人时提示「每队至少要有 2 个人」。

## 说明

- 单挑模式（每队 1 人）不显示这个按钮；想手动微调顺序仍用每队右边的「排序」。
- 洗的是配置里的 `TournamentSetupTeams[队]` 列表顺序，`BuildTeams` 依次 `Members.Add`，`Members[0]` 即首发，所以开赛后阵容与顺序一致。

## 验证

- `dotnet build CricketArena.csproj -c Release`：0 警告 0 错误。
- `tests/engine` 4 / 8 / 16 人：`failures=0`、`ALL OK`；`tests/conditions` 九组 `ALL OK`。

# v4.23.43 开发版（转盘动画修好 + 方案名和人物名都能自己起）

发布：2026-11-26

- 交付包：`CricketArena_4.23.43.zip`（909655 字节，SHA256 `d8629cf689c53f35c959ad632978b04b6002e4a1c9643efe3a59bcfba49a639f`，11 项，包内 rollback 仍是 4.23.39）
- DLL：`CricketArena.dll`（985088 字节，SHA256 `7e29735abe449e3840c9d63df0de75205a5d17475f4bba1843492df57943ad6c`）
- 回退目标仍是 4.23.39（`release\rollback\CricketArena.dll` = 965632 字节，`245ca15b…f79175b2`，未改动）

## 修复

- 饼图不再按人数关掉交替色与分隔线：100 多号人也深浅交替、一直画分隔线，转起来看得出在转；落定后中奖扇区染成暗红（`pickCol`）。
- 抽完不再把结果清掉：新增 `_wheelLastPick`（只在 `RefreshWheelPool` 时清），中心文字与名单高亮都读它，换方案或重抽才刷新。
- 窗口 900x700 → 900x760（`Mathf.Min(760f, vh - 24f)`，小屏自适应），圆盘 `side = Mathf.Min(340f, win.height - 330f)`，名单起点下移，圆盘 / 名单 / 按钮不再互相压住。
- 方案多于 4 个时分页（`<` `>` + 页码），以前第 6 个方案点不到的问题没有了。
- 「清空本队」同时把 `TournamentSetupBuilds[队]` 置空，不会再把旧的整套配置留在队里。

## 新增

- 方案改名：`RenameWheelScheme`，最长 12 字、重名自动补编号，写回 `wheel_schemes.txt`。
- 人物显示名：`wheel_alias.txt`（每行 `条目<TAB>别名`），名单每行「改名」→ 起外号 → 「确定」/`还原`；只改转盘上的显示，不影响抽到谁，也不影响方案与存档。

## 说明

- 条目 id 仍是 `c:<角色 key>` / `b:<配置名>`，别名单独存一个文件，旧方案文件可直接继续用。
- 转盘仍然只决定谁上场，不改数值 / 词条 / 助战。

## 验证

- `dotnet build CricketArena.csproj -c Release`：0 警告 0 错误。
- `tests/engine` 4 / 8 / 16 人：`failures=0`、`ALL OK`；`tests/conditions` 九组 `ALL OK`。

# v4.23.42 开发版（转盘支持锦标赛小队模式）

发布：2026-11-26

- 交付包：`CricketArena_4.23.42.zip`（908107 字节，SHA256 `903b7611eec3dc629f7c5cd9d5178d91435afca8dffcb49658e4e7c2a0d6b0c8`，11 项，包内 rollback 仍是 4.23.39）
- DLL：`CricketArena.dll`（981504 字节，SHA256 `4a89b903175c91f8b9918fa204ffc21b4a0e6bead416c5de89d31d1b39521225`）
- 回退目标仍是 4.23.39（`release\rollback\CricketArena.dll` = 965632 字节，`245ca15b…f79175b2`，未改动）

## 新增

- 小队模式（每队 2~5 人）下，转盘抽中的人作为「队员」加进当前队伍：从目标队开始找第一支没满的队伍追加，满员自动顺延到下一队，抽完目标推到下一队。
- 顶部目标位在小队模式下显示「第 N 队（x / 每队人数）」，旁边新增「清空本队」按钮（`ClearWheelTeam`），一键清空当前队伍重抽。
- 名单右侧标记在小队模式下从「第 N 位」改成「第 N 队」。

## 说明

- 「配置」页签（保存的人物设置）抽中时仍用 `ArenaData.BuildFromSaved` 把整套设置（武学 / 装备 / 数值 / 词条 / 助战）带进队伍。
- 转盘只决定谁上场，不改动已经设好的数值 / 词条 / 助战；关窗口不改变任何东西。
- 单挑模式（每队 1 人）行为不变，仍然写进第 N 位。

## 验证

- build 0 警告 0 错误。
- `tests/engine`（4 / 8 / 16）`failures=0`，`tests/conditions` 九组 `ALL OK`。
- 小队模式转盘的加入 / 顺延 / 清空行为待实机确认。

# v4.23.41 开发版（转盘抽人：修好旋转 + 可存方案 + 可抽自定义人物）

发布：2026-11-26

- 交付包：`CricketArena_4.23.41.zip`（907014 字节，SHA256 `b01cc62d2ea2c111ad276b58e2bb9014b85104d413f154881fdb208a714143aa`，11 项，包内 rollback 仍是 4.23.39）
- DLL：`CricketArena.dll`（979968 字节，SHA256 `1c641ab841656b7854c338b054f3d658fd3d03cde0c890a2029a0bc80f388b4b`）
- 回退目标仍是 4.23.39（`release\rollback\CricketArena.dll` = 965632 字节，`245ca15b…f79175b2`，未改动）

## 修复

- 转盘旋转时整张方形贴图一起转，方图圆外是不透明底色，看起来像一块斜着的黑方块压在窗口上：饼图圆外改成 alpha 0，窗口里那层深色底也去掉，现在只有圆盘在转。
- 扇形数量多的时候（默认 107 个角色）纯两色交替太碎：超过 16 片改用近似色，超过 32 片不再画分隔线。

## 新增

- 「方案」：窗口顶部一排 chip，默认「全部角色」，可「新建方案 / 保存方案 / 删除方案」；方案存 `BepInEx\plugins\CricketArena\wheel_schemes.txt`，每行 `方案名<TAB>条目,条目`，条目格式 `c:<角色 key>`、`b:<配置名>`。
- 「配置」页签：右侧名单可在「角色」与「配置」之间切换，配置页列出「保存的人物设置」，抽中时用 `ArenaData.BuildFromSaved` 把整套配置（武学 / 装备 / 数值 / 词条 / 助战）带进赛程。
- 方案里逐行「加入 / 移出」决定谁进这张转盘；「抽他」点名时若不在当前方案会提示先加入。

## 说明

- 抽中仍然写进「填入第 N 位」（可用 −/+ 改目标位）并自动跳到下一位。
- 转盘只决定谁上场，不改已设好的数值 / 词条 / 助战；关窗口不改变任何东西。

## 验证

- `dotnet build -c Release`：0 警告 0 错误。
- `tests/engine`（4 / 8 / 16）：`failures=0`；`tests/conditions` 九组：`ALL OK`。
- 未实机验证旋转观感，转盘观感需要进游戏看一次。
# v4.23.40 开发版（限时决胜 + 锦标赛转盘抽人）

发布：2026-11-25

- 开发包：`CricketArena_4.23.40.zip`（903974 字节，SHA256 `45f74123c61c82b58927873e887e41695977cc6fb824c00b27e02ef44a4e87f1`，11 项，包内 rollback 仍是 4.23.39）
- DLL：973312 字节，SHA256 `093e9d2e081c68317c4a9961e70998377ff1b5a2b8217de844df5e954c37482a`
- 回退目标仍是 4.23.39（`release\rollback\CricketArena.dll` = 965632 字节 `245ca15b…f79175b2`，未改动）

## 新增
- 规则面板「回合上限」：不限 / 30 / 50 / 100 回合，写进 `ui.cfg` 的 `roundlimit=`；打到上限还没人倒下就按剩余血量百分比判胜（百分比相同比剩余血量，再相同判我方胜），输的一方走 `CombatActionController.ModifyHealth` 正常战死结算，连战 / 锦标赛的血量、气力继承不变。
- 锦标赛设置「转盘抽人」：转盘用程序生成的饼图纹理 + `GUIUtility.RotateAroundPivot` 旋转，先定中奖者再反推角度；抽中的人写进赛程第 N 位，抽完自动跳下一位；可点 − / + 指定位置，也可点名单里的「抽他」点名。

## 说明
- 回合上限只在真正打的时候计数（原版暂停、查看面板不算）；`ResetRoundLimit()` 每场开战时清一次。
- 转盘候选是全部默认形态角色（不含赵活、变体、特殊资产）；已经在赛程里的会标出位置，允许重复抽取。

## 验证
- build 0 警告 0 错误；`tests/engine`（4/8/16 failures=0）、`tests/conditions` 全 ALL OK。

# v4.23.39 正式稳定版（2026-11-25 晋升）

晋升日期：2026-11-25（把当前开发版 4.23.39 设为正式稳定版）

- 稳定包：`CricketArena_4.23.39_stable.zip`（899786 字节，SHA256 `ea826f43b8b18e58dde65f3fd94eb5f3e883e17162c4ab82be0f2c9ec621dfa9`）
- DLL：965632 字节，SHA256 `245ca15b63a99cd084847e2967559351d19631b70afcd2612de50c23f79175b2`
- 上架包：`CricketArena_4.23.39_上架版.zip`（427180 字节，`E45ECAE7902422C7D169430087BB72AC77F184FCB00E327C23AF13F50028FF93`，只含 `BepInEx/plugins/CricketArena/CricketArena.dll`）
- 分享包：`CricketArena_4.23.39_分享版.zip`（454637 字节，`6B2720B82ABC26B8AE66A6922B13430B7C06A20C6980606B5697F02C71A68496`，`更新内容.txt` 补了 4.23.33~4.23.39 的要点）
- 回退目标 = **4.23.39 本身**：`release\rollback\CricketArena.dll` 已换成 4.23.39（965632 字节），`rollback.ps1` 顶部文字改为 `=== 回退到 v4.23.39 稳定版 ===`
- 旧稳定版 4.23.32 的 rollback DLL 已备份到 `D:\lomcricket\_stable_backup_4.23.32\`（953856 字节，`665b9cb8…6e61fcd`）

## 晋升内容

4.23.39 相对上一稳定版 4.23.32 累积的改动（功能上没有新增改动，都是 4.23.33~4.23.39 的开发内容）：

- 4.23.33 选人界面数值标签改得更直白（体力→血量、体魄→体力）
- 4.23.34 原版暂停时自动战斗也跟着停 + 选人界面六维图
- 4.23.35 选人界面显示攻击 / 防御 / 绝招 / 爆发 / 暗器威力 / 暗器爆发
- 4.23.36 属性栏排版重做 + 毒药 / 麻痹
- 4.23.37 六维图修正 + 天赋被动计入面板
- 4.23.38 把「天赋」统一改称「技能」
- 4.23.39 「防御」拆成「防御加成」与「防御总值」

## 验证

- build 0 警告 0 错误；`tests/engine`（size 4/8/16 failures=0）与 `tests/conditions`（九组）全 ALL OK。
- 三处 DLL（dist / release / 游戏插件目录）同为 `245ca15b63a99cd0`；三处 README.txt 同为 100531 字节 `7c4599a42d48e10d930e21ded77212d361965bca1b4fc584fea1f1d7486d3b2b`。


# v4.23.39 开发版（「防御」拆成「防御加成」与「防御总值」）

发布日期：2026-11-25　|　交付包：`CricketArena_4.23.39.zip`（894232 字节，SHA256 `0c371821a9d580d953b0d0d3689d68388e7122b8322eea73b396b44840ae0de1`）　|　DLL 965632 字节 SHA256 `245ca15b63a99cd084847e2967559351d19631b70afcd2612de50c23f79175b2`

- 回退目标仍是 **4.23.32**：`release\rollback\CricketArena.dll` 未改动（953856 字节，`665b9cb88d3eca9e107fb3e63866f43985952372b45d95f2e654e9eed6e61fcd`）；稳定包 / 上架包 / 分享包都还是 4.23.32

## 修改
- 选人界面数值列表里的「防御」改叫「防御加成」（`ArenaUI.cs` 的 `StatRows` 里 `def` 那一行；战斗中调整的「数值」页复用同一份表，自动跟随）。
- 属性栏左列与「对战资料」里的同一项同步改叫「防御加成」。
- 决斗数值里的防御（属性栏第二行「防御」、六维图右侧「防御」）改叫「防御总值」。
- 六维图底部提示补一句关系说明，提示框高度从 22 改成 44，两行不再被截断。

## 说明
- 公式与数值一点没动：`ArenaData.Compute.cs` 的 `DerivedOf` 里仍是 `conv.GetBlockDefence(str, fist) + s.DefenceAddition + def`，只是把两个来源的显示名字分开了。
- 改数值页里的「防御加成」依然只影响防御总值，不会去动体力 / 拳掌。

## 验证
- build 0 警告 0 错误；`tests/engine`（size 4/8/16 failures=0）与 `tests/conditions`（九组）全 ALL OK。


# v4.23.38 开发版（把「天赋」统一改称「技能」）

发布日期：2026-11-25　|　交付包：`CricketArena_4.23.38.zip`（893976 字节，SHA256 `68fcc33415d13024b15e0014d4e2bed4e7b3591ccbac5a46231b5c05650342f5`）　|　DLL 965632 字节 SHA256 `1ad86d02b046a02f1397de2a13c33dcbdc4ff7ee543f39727cc7c5d19913c0e3`

- 回退目标仍是 **4.23.32**：`release\rollback\CricketArena.dll` 未改动（953856 字节，`665b9cb88d3eca9e107fb3e63866f43985952372b45d95f2e654e9eed6e61fcd`）；稳定包 / 上架包 / 分享包都还是 4.23.32

## 修改
- MOD 界面里所有玩家可见的「天赋」字样统一改成「技能」，与游戏本体的说法一致。
- 涉及：选人界面的页签与计数、数值行的「技能 +N」、书本授予提示、「技能上限」、对战资料标题与分隔标题、中文日志与状态提示、战斗中调整的数值页、六维图行与底部提示。

## 说明
- 只改显示文字：内部数据结构（`build.Talents` / `MaxTalentSlots` / 存档键）、生效逻辑、评分规则全部不变，老存档照常读取。
- 统计口径不变：技能带来的加成仍然单独列成「技能 +N」，不写进人物自身数值。

## 验证
- build 0 警告 0 错误；`tests/engine`（size 4/8/16 failures=0）与`tests/conditions` 全 ALL OK。
- DLL 965632 字节 `1AD86D02…9913C0E3`，dist / `release/CricketArena/` / 游戏插件目录三处一致；README.txt 99796 字节 `0704837C…338B9018`。

# v4.23.37 开发版（六维图修正 + 天赋被动计入面板）

发布日期：2026-11-25　|　交付包：`CricketArena_4.23.37.zip`（893610 字节，SHA256 `1452fe5c3db17ec066e933de7689e5bd9bbceb8778e0feaeb6fedd0a2415c531`）　|　DLL 965120 字节 SHA256 `524ae6751cbf00d309bf58763dbbfaa1b7ce340cdecf3195d9bdcd134c3a39cb`

- 回退目标仍是 **4.23.32**：`release\rollback\CricketArena.dll` 未改动（953856 字节，`665b9cb88d3eca9e107fb3e63866f43985952372b45d95f2e654e9eed6e61fcd`）；稳定包 / 上架包 / 分享包都还是 4.23.32

## 修复
- 六维图多边形上下画反：Unity 的 `Texture2D` 第 0 行在底部，手绘时按屏幕坐标写进缓冲区就会纵向镜像（用 `radar_fit.py` 对红色描边做网格搜索，identity 误差 15.43 / vflip 3.47 / hflip 15.79 / rot180 8.51，确认是纵向翻转）。改成 `int idx = (size - 1 - y) * size + x;` 后正确。
- 六维图窗口不显示「毒药 / 麻痹」：`DrawRadarWindow` 的 `rows` 里补上两项（`p.Poison / p.Para`）。
- 六维图被拉伸：图表原来用非正方形矩形铺满，改成 `chartSide = Min(360, Min(width * 0.42, height - 110))` 的正方形。

## 新增
- `ArenaData.Talent.cs`：天赋被动的数值投影。原版天赋资产只有 `_combatSkillKey / _level / _priority`，被动全在状态效果脚本里；这里按 `CombatActionController.InitSkill` 的顺序（`Data.Priority` 升序、`DisplayLevel` 时取 `key + "_" + Level`）取 `EffectDatabase.GetByKey`，再逐条跑 `B_Stat_001`（單一來源：`Round(来源值 × rate)` 加到「影響數值」）、`B_Stat_012`（複數來源：每个来源各算一次全部累加）、`B_Stat_026`（可選補數：`Max(0, 100 - 来源值) × rate`）。三者都要求目标为「我方」。
- 投影结果分两个数组：`LastTalentEffect`（28 项，含 `ExtAllDamage / ExtWeaponDamage / ExtAttackDice / ExtWeaponDice / ExtMeleeDamage / ExtUltimateDamage / ExtPoison / ExtPara / ExtTalkDamage`）与 `LastDisplayStats`（19 项面板口径 = 自身 + 武学 + 装备 + 天赋）。
- 决斗六项换算带上天赋：`DerivedOf(stat, manager, displayStats)` 里六维、`Defence`、`AttackDamageAddition`、`AttackDiceAddition`、`WeaponDamageAddition`、`WeaponDiceAddition` 以及捅人 / 绝招倍率都改为投影值（对应 `CombatStatController` 的 `MeleeAttackDamageMultiplier / UltimateAttackDamageMultiplier`）。
- 数值栏与战斗内「数值」页都显示「天赋 +N」，改数值时传「总量」，存的是 `总量 − 武学 − 装备 − 天赋`。

## 说明
- 天赋只用于显示，不写回 `CombatStat`：战斗里 `AddTalents` 会真的给 `CombatStatItem` 加一遍，写回会重复叠加。
- 天赋效果资产找不到时按原版规则视为没有加成（原版 `AddStateEffect` 会打「技能 X 未定義」），面板只 Warning 一次便于排查。
- 与游戏「状态」面板对齐的验证点：万里鹏程 体力 88 / 内力 78 / 轻功 89 / 刀剑 20 / 拳掌 76 / 暗器 50、攻击 113 / 防御 72 / 绝招 387 / 暗器威力 10 / 暗器爆发 25。

## 验证
- `dotnet build CricketArena.csproj -c Release` → 0 警告 0 错误。
- `tests/engine`（size 4 / 8 / 16）→ `failures=0` + `ALL OK`；`tests/conditions` 九组用例 → `ALL OK`。

---

# v4.23.36 开发版（属性栏排版重做 + 毒药 / 麻痹）

发布日期：2026-11-25　|　交付包：`CricketArena_4.23.36.zip`（891186 字节，SHA256 `ea790880d496e2696cb56728b881a9c9fed4181d5a568b423d03b639d10b5981`）　|　DLL 960512 字节 SHA256 `786a3444649328b1b1c749aa0044085c3aeb95a83634d778eeb939cd97f365f0`

- 回退目标仍是 **4.23.32**：`release\rollback\CricketArena.dll` 未改动（953856 字节，`665b9cb88d3eca9e107fb3e63866f43985952372b45d95f2e654e9eed6e61fcd`）；稳定包 / 上架包 / 分享包都还是 4.23.32

## 修改
- 属性栏排版重做：改成两列自适应布局 —— 左列「血量 / 气力、体力 / 内力 / 轻功、嘴力 / 防御、刀剑 / 拳掌 / 暗器、心相 / 阴阳」，右列「道德 / 性情、处世 / 修养、抗毒 / 抗麻、毒药 / 麻痹、助战 / 词条 / 天赋」。
- 行高按字号算：`Mathf.Max(20f, UiTheme.Label.fontSize + 5f)`；属性框高度 = `22 + 8 + 5行 + 6 + 2行 + 8`，用户在设置里把字体调大也不会再把最后一行切掉（原来的 134 固定高度 + 18 固定行距就是这么溢出的）。
- 决斗数值拆成两行：`攻击 / 防御 / 绝招` 与 `爆发 / 暗器威力 / 暗器爆发`，每行最多三项。

## 新增
- 「抗毒 / 抗麻」下面新增一行「毒药 / 麻痹」：`Preview.Poison` = `stat.WeaponPoisonValue + ArenaData.LastWeaponPoisonAddition`，`Preview.Para` = `stat.WeaponParalyzedValue + ArenaData.LastWeaponParalyzedAddition`。
- 这两个值和战斗内状态栏同一口径：`CombatStatController.SetStat` 里 `WeaponPoisonValue = new CombatStatItem(_statData.WeaponPoisonValue + WeaponPoisonValueAddition)`（`CombatStatController.cs:369`），所以天赋 / 武学 / 装备给的加成都会算进来。

## 说明
- 只做展示，不改战斗计算；属性栏每次预览重算都会重跑同一套 `ArenaData.Compute` 管线，装备、天赋、武学、数值页的调整都会立刻反映。

## 验证
- `dotnet build CricketArena.csproj -c Release` → 0 警告 0 错误。
- `tests/engine`（size 4 / 8 / 16）→ `failures=0` + `ALL OK`；`tests/conditions` 九组用例 → `ALL OK`。

---

# v4.23.35 开发版（选人界面显示攻击 / 防御 / 绝招 / 爆发 / 暗器威力 / 暗器爆发）

发布日期：2026-11-25　|　交付包：`CricketArena_4.23.35.zip`（890806 字节，SHA256 `1eb54beb8499cf13f1b1c0f61dabc2ca3ae6871e687913513c1aaccd5746a0ac`）　|　DLL 960512 字节 SHA256 `2cdfd7074b29f61103034e8ee815e0e1e4149cfb7505ef82124059d785825e95`

- 回退目标仍是 **4.23.32**：`release\rollback\CricketArena.dll` 未改动（953856 字节，`665b9cb88d3eca9e107fb3e63866f43985952372b45d95f2e654e9eed6e61fcd`）；稳定包 / 上架包 / 分享包都还是 4.23.32，没有重新生成

## 新增
- 选人界面左右两侧数值卡片底部多一行「决斗数值」：攻击、防御、绝招、爆发、暗器威力、暗器爆发（与原版属性面板的六项同序同名）；六维图窗口右侧也一并列出。
- 这六项不是估算：`ArenaData.DerivedOf` 通过反射取 `CombatActionController._combatStatConvert`（游戏自己的 `CombatStatConvertData` 资产，取一次缓存），直接调 `GetAttackDamage / GetWeaponDamage / GetWeaponDice / GetBlockDefence / GetUltimateDamage`，与原版面板同一套换算曲线。

## 联动
- `ArenaData.Compute` 每次算完最终数值都会刷新 `LastDerived`；数值页改体力 / 内力 / 轻功 / 刀剑 / 拳掌 / 暗器 / 防御、换装备、加武学、加天赋，这六项都会立刻跟着变（预览每 0.35 秒重算一次）。
- 战斗中改数值走原来的 `ApplyLiveOverrides`，不改这里的行为。

## 口径
- 攻击 = 捅人伤害补正 + 转换(内力, 刀剑, 拳掌)
- 防御 = 备揍防御(体力, 拳掌) + 防御补正 + 防御
- 绝招 = 捅人伤害补正 + 转换(内力, 体力, 轻功, 刀剑, 拳掌, 暗器) × 绝招补正倍率
- 爆发 = 捅人骰子数；暗器威力 = 暗器伤害补正 + 转换(暗器)；暗器爆发 = 转换(暗器骰) + 暗器骰子数

## 说明
- 只做展示，不改战斗计算；转换资产取不到时（极端情况）显示 0 并写一条 Warning，不影响战斗。

## 验证
- `dotnet build CricketArena.csproj -c Release` → 0 警告 0 错误。
- `tests/engine`（size 4 / 8 / 16）→ `failures=0` + `ALL OK`；`tests/conditions` 九组用例 → `ALL OK`。

---

# v4.23.34 开发版（原版暂停时自动战斗也跟着停 + 选人界面六维图）

发布日期：2026-11-25　|　交付包：`CricketArena_4.23.34.zip`（889537 字节，SHA256 `d89966b1e10409cbc2d4d79960f7aad64a923e8f05eb6f67d3ce663ee14a1492`）　|　DLL 958464 字节 SHA256 `e9aa60e5bb566c93c1232d418efe1f15e45c0260d408844ce6422e91b1e8df32`

- 回退目标仍是 **4.23.32**：`release\rollback\CricketArena.dll` 未改动（953856 字节，`665b9cb88d3eca9e107fb3e63866f43985952372b45d95f2e654e9eed6e61fcd`）；稳定包 / 上架包 / 分享包都还是 4.23.32，没有重新生成

## 修复
- 原版暂停（打开属性面板或暂停菜单）是把 `Time.timeScale` 设成 0（`CombatManager.ShowCharacterPanel`:295-301、`OnPanelOpen`:1772-1780）。MOD 的 `TickAutoTimeScale` 以前把 ts=0 当异常，超过 1.5 秒就自己把倍速捞回去，于是原版还在暂停、自动战斗继续推进。
- 现在 ts=0 一律不抢、不再自动恢复；关掉面板后游戏会把倍速恢复成 `_currentSpeedTime`，MOD 只把超过设定值的部分当帧压回设定值。
- 自动喂输入的三条来源都加了「游戏真的在走」判断（新增 `ArenaRuntime.TempoRunning` = `Time.timeScale > 0.001f`）：`CoroLog.WrapWait` 的闸门等待、`ArenaUI` 的 1.2 秒兜底喂送与追击自动点、`TickFullAutoDialog` 的 0.6 秒全自动。暂停期间不会偷偷攒输入，恢复后也不会瞬间连推好几回合。
- 顺带清掉不再使用的 `_tsZeroSince` 字段，避免 CS0414 警告。

## 新增
- 选人界面左右两侧的数值卡片右上角新增「六维图」按钮（`ArenaUI.Radar.cs`，新文件）。点开后是一张雷达图：上 → 右上 → 右下 → 下 → 左下 → 左上依次为体力 / 内力 / 拳掌 / 暗器 / 刀剑 / 轻功，与原版属性面板同序，按 0～100 缩放。
- 六维图窗口右侧同时列出 20 项数值：血量、气力上限、体力、内力、轻功、嘴力、防御、刀剑、拳掌、暗器、抗毒、抗麻、阴阳、修养、道德、性情、处世、心相、命运、天赋数；标题栏可切换「左侧 / 右侧」，也能直接关闭。
- 雷达贴图按数值哈希缓存，数值变化才重建（256×256 RGBA32 手绘：底色 + 4 圈网格 + 6 条轴线 + 三角扇填充）。

## 说明
- 六维图只是展示，不参与任何数值计算；数值页的加减、装备与武学的叠加规则（4.23.30 / 4.23.31）完全没动。
- 选人界面的「六维图」与音乐选择 / 场景选择窗口互斥，打开一个会关掉另一个。

## 验证
- `dotnet build CricketArena.csproj -c Release` → 0 警告 0 错误。
- `tests/engine`（size 4 / 8 / 16）→ `failures=0` + `ALL OK`；`tests/conditions` 九组用例 → `ALL OK`。

---

# v4.23.33 开发版（选人界面数值标签改得更直白）

发布日期：2026-11-24　|　交付包：`CricketArena_4.23.33.zip`（886691 字节，SHA256 `bdbdebd237061ea9cd062e004b00fce8afb5ce7440aabbeaf5f06a2bdfcf9bb8`）　|　DLL 953856 字节 SHA256 `ab3e53cb45bfa390dba0a0816377425ba7fc79c9e6da57199dc108d2b9dc2564`

- 回退目标仍是 **4.23.32**：`release\rollback\CricketArena.dll` 未改动（953856 字节，`665b9cb88d3eca9e107fb3e63866f43985952372b45d95f2e654e9eed6e61fcd`）；稳定包 / 上架包 / 分享包都还是 4.23.32，没有重新生成

## 修改
- 选人界面里最大生命原来叫「体力」、體魄也叫「体力」（其实是两个东西），现在改成：**最大生命 → 血量**，**體魄 → 体力**。落点包括选人界面的属性条、属性状态行、数值页行标签、让分按钮（「同血量」）与让分提示。
- 战斗里「暂停 → 战斗调整 → 数值」页复用同一份 `ArenaUI.StatRows`，标签一起换了，不需要另外改。
- 只改显示文字，不动数据：`ArenaData.Compute.cs` 里解析游戏装备 / 秘笈 / 词条说明的关键词表（`EquipDeltaNames` 的「体力」、`DeclaredKeywords` 的「体力」「体魄」）保持原样，导入的装备与秘笈一条都不受影响。

## 说明
- 数值覆盖的键（`hp / mp / str / sta …`）没有变，旧存档、旧预设、分享字符串都不用重存。
- 数值的实际作用没有改：血量只决定能扛多少；「体力（原体魄）」+ 拳掌经转换曲线得到防御，同时进绝招基数；内力（氣）进捅人 / 绝招基数；轻功进绝招基数与闪避；嘴力管嘴攻伤害与对手愤怒；性情管出招气力消耗 / 回复与备揍收益；修养管愤怒阈值。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine` size 4 / 8 / 16 `failures=0`、`tests\conditions` 九组用例全过，均 `ALL OK`。
- 三处 DLL 同哈希（`dist` / `release\CricketArena\` / 游戏 `BepInEx\plugins\CricketArena\`）；三处 README.txt 同为 94804 字节 `C3F3A0EC…216967E1F4`。

# v4.23.32 正式稳定版（2026-11-24 晋升）

晋升日期：2026-11-24　|　稳定包：`CricketArena_4.23.32_stable.zip`（886347 字节，SHA256 `d41319fc53c574627a16aba1cc09f1f8af0271308f55f8234355c6bddee00a12`）　|　DLL 953856 字节 SHA256 `665b9cb88d3eca9e107fb3e63866f43985952372b45d95f2e654e9eed6e61fcd`

- 上架包：`CricketArena_4.23.32_上架版.zip`（421635 字节，SHA256 `c7a88fb7d453a864eddda42b54ddb3bd31f95cf32bed110afb49fa776fbd2dc4`，只含 `BepInEx/plugins/CricketArena/CricketArena.dll`）
- 分享包：`CricketArena_4.23.32_分享版.zip`（448674 字节，SHA256 `577c3874d8e9591a12e389a2662a6e60742573436587943cf98cb054c92927f2`；`更新内容.txt` 补了 4.23.19~4.23.32 的要点）
- 回退目标改为 **4.23.32** 本身：`release\rollback\CricketArena.dll` = 本版 DLL；`rollback.ps1` 顶部文字改为 `=== 回退到 v4.23.32 稳定版 ===`；4.23.18 的旧稳定 DLL 备份在 `D:\lomcricket\_stable_backup_4.23.18\CricketArena.dll`（941568 字节，`B12BFA17…297406F7`）
- 开发包 `CricketArena_4.23.32.zip` 重新打包过（886347 字节，与稳定包同一份哈希）：上一版 4.23.32 开发包里的 rollback 还是 4.23.18，这次一起对齐

## 晋升内容
- 正式稳定版从 **4.23.18** 升到 **4.23.32**，功能上没有新增改动，是这 14 个开发版的累积：
  4.23.19 稳定版后的第一批修正、4.23.20 可叠加词条、4.23.21 战斗中改词条 / 词条预设 / 存档位、
  4.23.22 界面设置面板重排、4.23.23 结算战报、4.23.24 战斗倍速、4.23.25 简体嘴攻台词归一、
  4.23.26 回合节奏锁定、4.23.27 界面显示作者信息 + 毒麻 / 抗毒抗麻不再凭空提高、
  4.23.28 战斗音乐静音 + 战斗中调整（助战 / 数值）、4.23.29 简体「於」归一、
  4.23.30 装备效果不被数值列表覆盖、4.23.31 武学效果不被数值列表覆盖、4.23.32 负加成显示 + 简体界面归一。
- 回退口径不变：双击 `回退稳定版.bat`（或 `rollback.ps1`）会把插件目录里的 DLL 换回 `rollback\CricketArena.dll`（现在是 4.23.32）。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine` size 4 / 8 / 16 `failures=0`、`tests\conditions` 七组用例全过，均 `ALL OK`。
- 三处 DLL 同哈希（dist / `release\CricketArena\` / 游戏 `BepInEx\plugins\CricketArena\`），实机已是 4.23.32。

# v4.23.32 开发版（负加成显示 + 简体界面不再漏繁体字）

发布日期：2026-11-24　|　交付包：`CricketArena_4.23.32.zip`（882782 字节，SHA256 `59d2f45a86395a346f648cabe847180561aa87056921eeda1ebe7fcc7207b72b`）　|　DLL 953856 字节 SHA256 `665b9cb88d3eca9e107fb3e63866f43985952372b45d95f2e654e9eed6e61fcd`

- 回退目标仍是 4.23.18（`release\rollback\CricketArena.dll` 未改动）。

## 修复
- **负加成显示成「+-30」**：`ArenaUI.cs` 的 `DrawStatList` 与 `ArenaUI.Live.cs` 的 `DrawLiveStatTab` 都用 `"武学 +" + bookVal` / `"装备 +" + equipVal` 拼字符串，武学或装备是减项时就拼出了「含武学 +-30」。
- **统一符号**：`Zh` 新增 `public static string Sign(int value)` = `(value > 0 ? "+" : "-") + (value > 0 ? value : -value)`；两处数值行改成「已改：自身 20　武学 -30　装备 +8」/「含武学 -30／装备 +8」，分隔符换成全角空格，正负一目了然。
- **简体模式漏繁体字**：`Zh.Table(string key, string language)` 之前直接返回本地化表里读到的原文；原版 Lean 表里**没翻译的条目会沿用源语言（繁体）原文**，所以查 `ChineseSimplified` 表也可能拿到「刀劍 / 體魄 / 內力」。
- **按请求语言归一**：新增 `private static string ToLanguage(string language, string text)`（`language` 含 `Trad` / `Hant` 或以 `zh-tw` 开头 → `UiLang.ToTraditional`，否则 `ToSimplifiedRaw`），`Table` 的两个返回分支（CombatTalking 专用表与通用表）都改成经它输出。
- **兜底**：`ArenaData.Compute.Loc(key, fallback)` 的「官方表」分支从 `Zh.Wrap(official)` 改成 `Zh.Wrap(Zh.Dlg(official))`，按当前模式再归一一次。

## 说明
- 台词（`Zh.Dlg`）、词条 / 装备效果（`EquipEffectText`）、秘笈效果（`BookEffectSummary`）、状态等级（`TierSuffix` → `StatLevel/…`）、天赋名 / 描述都走 `ArenaData.Loc` → `Zh.Table` 这条路，所以这一处修完全部覆盖。
- 繁体模式行为不变：请求繁体时用 `UiLang.ToTraditional` 归一，本来已是繁体的文本基本保持原样。
- 其它数值 / 装备 / 武学叠加（4.23.30 / 4.23.31）、词条、助战、战报、音乐静音等逻辑均未改动。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine` size 4 / 8 / 16 `failures=0`、`tests\conditions` 七组用例全过，均 `ALL OK`。
- 已装机（`BepInEx\plugins\CricketArena\CricketArena.dll` 与 dist 同哈希）。

# v4.23.31 开发版（武学（秘笈）效果不再被数值列表覆盖）

发布日期：2026-11-24　|　交付包：`CricketArena_4.23.31.zip`（882380 字节，SHA256 `65af827907fb7c723b25baa7f0f7ee68acb0ef5e52c02c05fe3387e5632f1f43`）　|　DLL 953856 字节 SHA256 `dbcce937f5ca71710fbb7b318177b1c37d55b3f08214e56d9922dbe264070fa7`

- 回退目标仍是 4.23.18（`release\rollback\CricketArena.dll` 未改动）。

## 修复
- **武学加成被数值覆盖吞掉**：`ArenaData.Compute` 里 `ApplyOverrides(result, build)` 在叠完武学 / 装备之后整值覆盖，所以「自带体魄 60 + 秘笈 20」在数值页写到 80 之后，这 80 里秘笈那 20 等于被吃掉，点掉秘笈还是 80。
- **武学增量单独度量**：在 `ApplyBooks` 之前插一遍「武学基线」（`bookBase` + `_setPlayerStat` 反射调用），算完与最终值相减得到 `LastBookEffect`（19 项，顺序同 `EquipDeltaNames`）。测量必须在 `try` 内做——`baseScratch` / `bookBase` 在 `finally` 就被 `Destroy`，放外面编译不过（CS0103）。
- **三层叠加写回**：尾部先叠装备 delta / declared，再按 `ownStats[i] = Mathf.Max(0, withAll[i] - book[i] - equip[i])` 反推自身值，然后 `ApplyOverrides(result, build, addOn)` 把「自身 + 武学 + 装备」一次写完；记 `LastOwnStats` / `LastBookEffect` / `LastEquipEffect`。
- **非赵活不看血量 / 气力那份**：`bookEffect[0] = 0; bookEffect[1] = 0;`（`!initialStat` 时），血量 / 气力由游戏资产与 `RestoreBaseMinimum` 决定，避免重复计入。
- **数值页显示总量**：`Preview` 加 `int[] Book`；`DrawStatList` 改过的行写「已改：自身 X ＋武学 B ＋装备 Y」、没改的写「含武学 +B／装备 +Y」；`Delta` 起点改成 `baseValue - BookValue(...) - EquipValue(...)`；`Equalize` 两侧各减自己的武学 + 装备。
- **战斗中改数值同步**：`SetLiveOverride` 存 `value - LiveBookEffect(left, ovKey) - LiveEquipEffect(left, ovKey)`；`ApplyLiveOverrides` 逐项按「自身底值 / 覆盖 + 武学 + 装备」重建，日志与「自身 X ＋武学 B ＋装备 Y」提示同步。

## 说明
- 数值页看到的仍是「战斗中实际生效的总量」；写进存档 / `build.Overrides` 的是「自身」那一份。
- 旧存档里的数值按「自身值」读入，总量 = 旧值 + 武学 + 装备；要精确复现旧总量，把该行重置后重新加减即可。
- 4.23.30 的装备语义、词条 / 助战 / 战报 / 静音等行为均未改动。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine` size 4 / 8 / 16 `failures=0`、`tests\conditions` 九组用例全过，均 `ALL OK`。
- 已装机（`BepInEx\plugins\CricketArena\CricketArena.dll` 与 dist 同哈希）。

# v4.23.30 开发版（装备效果不再被数值列表覆盖）

发布日期：2026-11-24　|　交付包：`CricketArena_4.23.30.zip`（881738 字节，SHA256 `65f51f24e73d4a2e217adb562de6877e41543a0301a34e9b21002bc58d0d42bf`）　|　DLL 952320 字节 SHA256 `5424c71e913a199dbcbe596b325e1d94e70f356a7cebcc6dcb2ed0fd6b9da77f`

- 回退目标仍是 4.23.18（`release\rollback\CricketArena.dll` 未改动）。

## 修复
- **装备加成被数值覆盖吞掉**：`ArenaData.Compute` 末尾原来直接 `ApplyOverrides(result, build)` 整值覆盖，所以「自带 600 + 防具 200」在数值页改成 600 之后，这 600 里装备那 200 等于被吃掉，脱 / 换防具血量都不变。
- **覆盖改存自身数值**：`build.Overrides` 现在代表「人物自身（不含装备）」。Compute 里先 `int[] ownBase = ReadDeltaStats(result);`、`ApplyOverrides(result, build);`，再叠装备 delta / declared，结束记 `LastOwnStats = ownBase;` 与 `LastEquipEffect = EquipEffectOf(ownWithOv, result);`（19 项，顺序同 `EquipDeltaNames`）。
- **拆分工具**：新增 `ArenaData.OverrideIndex` / `DeltaStatKey` / `ReadDeltaStats` / `WriteDeltaStat` / `EquipEffectOf`；`ApplyOverrides` 增加可选参数 `int[] addEquip = null`。
- **数值页显示总量**：`Preview` 增加 `int[] Equip`；`DrawStatList` 改过的行写「已改：自身 X ＋装备 Y」、没改的写「含装备 +Y」；`Delta` 起点改成 `baseValue - EquipValue(...)`；`Equalize`（让分）按总量对齐后两侧各减自己的装备那份；重置按钮改用 `ovKey`（顺带修掉「阴阳」重置无效）。
- **战斗中改数值同步**：`SetLiveOverride` 把面板总量换成自身值存储（`value - LiveEquipEffect(left, ovKey)`），`ApplyLiveOverrides` 逐项按 自身底值 / 覆盖 + 装备增量 重建；`WriteDeltaStat` 会夹住当前血量与气力。
- **血量补满**：覆盖了血量又带装备时装备是后叠上去的，Compute 末尾把 `CurrentHealth` 补到 `MaxHealth`，避免开局残血。

## 说明
- 数值页看到的数字仍是「战斗中实际生效的总量」；显示里的「自身」才是写进存档 / `build.Overrides` 的值。
- 旧存档里存的数值是按「总量」写的，读进新版本会被当成「自身值」（总量 = 旧值 + 装备那份）；要精确复现旧数值，把该行重置后重新加减即可。
- `stats_left.txt` / `stats_right.txt`（调试用）同样按自身值读取。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine` size 4 / 8 / 16 `failures=0`、`tests\conditions` 九组用例全过，均 `ALL OK`。
- 已装机（`BepInEx\plugins\CricketArena\CricketArena.dll` 与 dist 同哈希）。

# v4.23.29 开发版（简体模式下「於」显示成「于」）

发布日期：2026-11-24　|　交付包：`CricketArena_4.23.29.zip`（879840 字节，SHA256 `540c9cdb99105bde888b4b956f3cda0df6d5a491d32d0c6a65378773f1d95a12`）　|　DLL 949248 字节 SHA256 `6a42588915368047f729a4161af2f9f1dbfe349cc31dde0b4ea8adc2ee29e91e`

- 回退目标仍是 4.23.18（`release\rollback\CricketArena.dll` 未改动）。

## 修复
- **简体模式残留繁体「於」**：内置台词表（`ArenaTalkTable`，官方 zh-tw 原文）在简体模式下走 `Zh.ToSimplifiedRaw` → `LCMapStringEx("zh-CN", LCMAP_SIMPLIFIED_CHINESE)`。Windows 这张映射表只处理字形不同的字（關→关、說→说），凡是「一个简体字对应多个繁体字」的合并字它一律不动 —— 於/于、後/后、屍/尸、摺/折、癒/愈、夥/伙、麼/麽 都属于这一类，所以简体模式会原样显示「於」「後」「这麽」。
- **补一张合并表**：新增 `Zh.FixSimplified(string)` + `MergeTrad` / `MergeSimp` 两条常量（21 组：於→于、後→后、屍→尸、摺→折、癒→愈、夥→伙、麽→么、牠→它、鬪/鬭→斗、峯→峰、羣→群、牀→床、擡→抬、眞→真、敎→教、竝→并、臢→臜、鐧→锏、祂→他、祢→你）。只走繁→简方向，单方向没有歧义，不会把简体里本来就对的「干 / 后 / 折」改坏；「乾」故意不收（乾坤在简体里仍写乾坤），「幺麽」保留原字。
- **统一入口**：`Zh.S`（界面文字）与 `Zh.Key`（名字 / 资产名匹配）原来各自写了一份 `LCMapStringEx` 调用，会绕开补转，现在统一调 `ToSimplifiedRaw`；`Zh.Dlg`（台词）与 `Zh.Table`（内置台词表）本来就走它，自动受益。

## 说明
- 只影响「繁→简」方向；繁体模式仍然原样返回官方繁体原文，不受影响。
- 转换结果没有新增缓存层，仍复用 `Cache` / `KeyCache` / `DlgCache` / `TableCache`，性能与之前一致。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine` size 4 / 8 / 16 `failures=0`、`tests\conditions` 九组用例全过，均 `ALL OK`。
- 离线核对：把 `ArenaTalkTable` 全部 1143 条台词按「LCMap + 合并表」跑一遍，合并表命中 於→于 21 处、後→后 23 处、屍→尸 9 处、摺→折 4 处、牠→它 2 处、夥/癒/鐧/臢 各 1 处，转换后不再残留任何一个繁体合并字。
- 已装机（`BepInEx\plugins\CricketArena\CricketArena.dll` 与 dist 同哈希）。

# v4.23.28 开发版（战斗音乐静音 + 战斗中调整）

发布日期：2026-11-24　|　交付包：`CricketArena_4.23.28.zip`（879025 字节，SHA256 `bfe97dfed23841cb413446055016fe7277cea4099bd7ab26c5808e0ff5210e95`）　|　DLL 949248 字节 SHA256 `33dc092d73da4f53063d90668800db1a9c97dc2f157f2c9f2d89a868d3e5d7cc`

- 回退目标仍是 4.23.18（`release\rollback\CricketArena.dll` 未改动）。

## 新增
- **战斗音乐静音**：`ArenaRuntime.MusicMuted` + `SetMusicMuted(bool)`；`PlaySelectedMusic()` 首行 `if (MusicMuted) { SilenceMusic(); return; }`（静音时连关卡默认音乐也不放）；`UiTheme` 读写 `ui.cfg` 的 `musicmute`；`DrawMusicPicker` 头部加「静音：开 / 关」按钮，选人底栏音乐按钮文案随状态变。
- **战斗中调整三页签**：`ArenaRuntime.Live.cs` 重写（`LiveEdit` 增加 `Kind`，0 = 词条 / 1 = 助战；`EnqueueLive` / `QueueLiveSupportEdit` / `ApplyLiveEditsRoutine` 按类型分支）；`ArenaUI.Live.cs` 重写（`_liveTab` + `DrawLiveSpecialTab` / `DrawLiveSupportTab` / `DrawLiveStatTab`）。
- **战斗中改数值**：`LiveStatValue` / `LiveHasOverride` / `SetLiveOverride` / `ApplyLiveOverrides`，与选人「数值」页共用 `build.Overrides`（键 hp / mp / str / sta / dex / talk / def / sword / fist / wpn / inner / pres / pares / karma / disp / beh / training / mental），改完 `ArenaData.ApplyOverrides` + `ctl.SetStat` 立刻生效。

## 说明
- 助战改动与词条改动一样先排队，继续战斗后才对齐（暂停时 `Time.timeScale = 0`，协程的 `WaitForSeconds` 不推进）。
- 数值覆盖不排队：直接改 `build.Overrides` 再 `SetStat`，所以暂停中也能看到状态条变化。
- 离场或换角色会 `ResetSessionFlags` 清空队列；配置本身（`Overrides` / `Supports`）保留。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine` size 4 / 8 / 16 `failures=0`、`tests\conditions` 九组用例全过，均 `ALL OK`。
- 已装机（`BepInEx\plugins\CricketArena\CricketArena.dll` 与 dist 同哈希）。

# v4.23.27 开发版（作者信息 + 毒麻 / 抗毒抗麻不再凭空提高）

发布日期：2026-11-24　|　交付包：`CricketArena_4.23.27.zip`（875936 字节，SHA256 `7105c6d1d800ddc6390293f52593b1aca98abd7b7af64d9893971d7b1e933570`）　|　DLL 942080 字节 SHA256 `cd04f015c61e0bcf3cd81dc45254c865eb2163647ff7bfcdb21ee037123d2d78`

- 回退目标仍是 4.23.18（`release\rollback\CricketArena.dll` 未改动）。
- 界面：界面设置窗口滚动区底部新增「作者」一栏（B 站「芬达口味的可口可乐」/ UID 291226379，可一键复制）。
- 现象：斗蛐蛐时间长了，敌我双方的毒麻 / 抗毒抗麻会凭空提高，我方尤其明显。

## 排查
- 游戏侧只有 `CombatManager.SetPlayerStat()`（`CombatManager.cs:486-487`）在开战时按存档绝对值写 `PoisonResist` / `ParalyzedResist`；战斗中的增益走 `CombatStatItem.ModifyList`，不改 `CombatStat` 的这四个字段；`CombatStatController.GetStatItem` 也没有 抗毒 / 抗麻 分支 ⇒ 这四项在一场战斗里本就该是常量。
- 真因：`SetPlayerStat` 顺带写 `_playerAction.Stat.WeaponPoisonValueAddition` / `WeaponParalyzedValueAddition`（`CombatManager.cs:496-497`），只写玩家那侧，值是「最后一次 `Compute`（通常是右方对手）」算出来的，本 MOD 算完只还原 psm、不还原这两个控制器属性 ⇒ 玩家显示的血毒 / 麻毒跟着对手的制毒 / 毒術数值走，逐场变化。

## 修复
- **加成串场**：`ArenaData.Compute` 记录 `LastWeaponPoisonAddition` / `LastWeaponParalyzedAddition`；`ArenaRuntime.ApplyFighters` 扩成带四个加成，在 `p.SetStat(left)` / `e.SetStat(right)` 之前分别写回各自控制器。
- **守卫**：新增 `ArenaRuntime.Guard.cs` —— `StatGuardArm`（开战拍快照 + `[guard] 开战 …`）、`StatGuardTick`（0.5 秒限频核对，漂移按快照纠正并 `WarnStamp`）、`StatGuardReport`（结束 `[guard] 结束 … 纠正 N 次`）、`StatGuardDisarm`（`ResetSessionFlags` 调用）。
- **作者信息**：`ArenaUI.UiPanel.cs` 正文末尾新增作者块（`UiTheme.Small` + 「复制 UID」按钮写 `GUIUtility.systemCopyBuffer`），位于滚动区内，不参与底部固定区排版。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine` size 4 / 8 / 16 `failures=0`、`tests\conditions` 九组用例全过，均 `ALL OK`。
- 已装机（`BepInEx\plugins\CricketArena\CricketArena.dll` 与 dist 同哈希）。

# v4.23.26 开发版（多场单场战斗后节奏忽然变快）

发布日期：2026-11-23　|　交付包：`CricketArena_4.23.26.zip`（873623 字节，SHA256 `9ba781bde6d8558f5c4160ab5b49402949e895996e4a4e31fb4f9fbf384a6885`）　|　DLL 937472 字节 SHA256 `12f0ab7cdcc2400be954a3b05dee5139742a1885c032ab0f9554816eb88e90f5`

- 回退目标仍是 4.23.18（`release\rollback\CricketArena.dll` 未改动）。
- 现象：连续打多场「单场」战斗后，战斗节奏忽然变快。

## 排查
- 4.23.24 加的逐回合日志（`ts=` / `speed=`）证明：5 场单场共 173 回合，`Time.timeScale` 与设定倍速全程 1.00、「超过设定」告警 0 条 ⇒ 变快不是倍速造成的，而是回合被提前推进。

## 修复
- **回合节奏闸门**：`ArenaRuntime.MinRoundSeconds`（默认 0.45 秒）+ `TempoGateOpen`；`Patches.CoroLog.WrapWait` 在喂输入前先等闸门，`ArenaUI` 的 1.2 秒兜底与追击自动点、`TickFullAutoDialog` 的 0.6 秒也都加了这个判断。
- **看门狗扩大范围**：`TickAutoTimeScale` 覆盖 `Preparing / Fighting / Finished`（`Configuring` 除外）；目标值 = 暂停 / 查看 / 等出枪 ? 0 : `Speed`，实际值比目标值高就当帧压回 —— 准备阶段游戏本体把 ts 写成硬编码 2 倍也会被压回。
- **等待判断修正**：`CoroLog.WaitingNextInput`（进入次数 − 退出次数）+ `CoroLog.ClearStale()`（每场开战由 `ResetBattleTempo` 调用），修掉协程被 StopCoroutine / 切场景杀掉时 finally 不执行导致的跨场残留。
- **日志**：每回合日志新增 `d=`（与上一回合的真实间隔秒数）。

## 说明
- 无玩法改动；1× 时每回合至少停留 0.45 秒，2× 只影响动画与游戏内部等待，不改变回合停留下限。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine` size 4 / 8 / 16 `failures=0`、`tests\conditions` 七组用例全过，均 `ALL OK`。
- 已装机（`BepInEx\plugins\CricketArena\CricketArena.dll` 与 dist 同哈希）。

# v4.23.25 开发版（简体嘴攻台词归一）

发布日期：2026-11-23　|　交付包：`CricketArena_4.23.25.zip`（872650 字节，SHA256 `23ca2b8f881d4ebcad99208391595993c63a7569e75c398d3351f2773f8f806c`）　|　DLL 936960 字节 SHA256 `8f41dffe112858c4ee252ba6f84bf279468ad51e75294d1f55d55db1ced32310`

- 回退目标仍是 4.23.18（`release\rollback\CricketArena.dll` 未改动）。
- 现象：简体中文模式下，人物偶尔会冒出一句繁体嘴攻台词。

## 修复
- **数据**：赵活「恶」档嘴炮台词表里那句写死的繁体改成简体；「唐布衣」的脚本台词「吶」→「呐」。
- **台词归一（根因）**：`Zh.Dlg` 以前只在繁体模式转换、简体模式原样放行；改为按当前模式双向归一（`UiLang.ToTraditional` / `ToSimplifiedRaw`），带缓存（`DlgCache`，模式切换清空，超 2 万条清空）。
- **出口兜底**：`Patch_CombatTalkDialog` 增加 `Postfix` 归一（Harmony 在 `Prefix` 返回 false 时也执行 Postfix），原生 zh-cn 表里残留的繁体条目也一并转；`Patch_TalkFallback` 四条返回路径（赵活台词 / 覆盖表 / 脚本台词 / 通用嘴炮）各自 `Zh.Dlg` 归一，并在 try 结尾统一再归一一次，不再依赖补丁执行顺序。

## 说明
- 本版无玩法改动，词条 / 赛制 / 连战 / 锦标赛 / 战报 / 倍速的行为与 4.23.24 一致。
- 内置官方繁体台词表、词条名、界面文字不受影响；繁体模式下仍显示官方繁体原文。

## 验证
- `dotnet build CricketArena.csproj -c Release`：0 警告 0 错误（产物 `D:\lomcricket\dist\CricketArena\CricketArena.dll`，936960 字节）。
- `tests\engine`：`== size 4/8/16 == done, failures=0` + `ALL OK`。
- `tests\conditions`：七组条件用例全过 + `ALL OK`。
- 已安装到游戏 `BepInEx\plugins\CricketArena`（DLL 与 README.txt 哈希与 `dist` / `release` 一致）。

---

# v4.23.24 开发版（战斗倍速被外部改快）

发布日期：2026-11-23　|　交付包：`CricketArena_4.23.24.zip`（872135 字节，SHA256 `cbde7605e4f528115d754170d880dbccf491ec1416aa62f8c69efd6393bc25fa`）　|　DLL 936960 字节 SHA256 `78896936097fe6ea8f9b01ec4e874c7d1c681e1700b390353a53fad0f9a79195`

- 回退目标仍是 4.23.18（`release\rollback\CricketArena.dll` 未改动）。
- 现象：战斗打到几十回合后倍速会「忽然变快」，像是被切到了双倍速。

## 修复
- **倍速每帧校验**：`TickAutoTimeScale` 里 `ts > Speed + 0.05f` 持续 0.4 秒才纠正 → 改为 `ts > Speed + 0.001f` 当帧压回；`ts≈0` 持续 1.5 秒的恢复逻辑不变，暂停 / 查看 / 等枪仍不干预。
- **根因收口**：新增 `ArenaRuntime.SetVanillaSpeed(float)`，`SetTimeScale` 与 `SetSpeed` 都改走它——同时写 `CombatManager._currentSpeedTime`（当前倍速）与 `CombatManager._speedTime`（加速目标值，原版硬编码 2f）。本体 `EnableSpeedTime(true)`（战斗加速开关在 PlayerPrefs 里持久为开，每场战斗开始 `CombatUIManager.Start()` 会打开它）再触发时只会拿到竞技场设定倍速，不会跳成 2 倍。
- **诊断**：每回合日志追加 `ts=` 与 `speed=`；纠正时打 `[arena] timeScale=X 超过设定 Y，已纠正（round=N）`，每秒最多一条（`WarnTimeScale`）；`ExportDiagnostics` 新增 `speeds ts= / arenaSpeed= / currentSpeedTime= / speedTime=`。

## 说明
- 本版无玩法改动，词条 / 赛制 / 连战 / 锦标赛 / 战报的行为与 4.23.23 一致；默认仍是 1 倍速，2 倍速要自己在战斗条上切。
- 排查结论：全仓没有「回合数超过 50 就改倍速」的代码（原版 `CombatRound` 只有 `Value / Reset / NextRound`，`CurrentRounds` 的十几处引用全是武学与词条条件；本 MOD 只有顶栏按钮改 `Speed`），所以加快只能来自 `Time.timeScale` 被外部写；本版把倍速写入收口到竞技场自己的设定值，并在纠正时留日志，方便复现定位。

## 验证
- `dotnet build CricketArena.csproj -c Release`：0 警告 0 错误（产物 `D:\lomcricket\dist\CricketArena\CricketArena.dll`，936960 字节）。
- `tests\engine`：`== size 4/8/16 == done, failures=0` + `ALL OK`。
- `tests\conditions`：九个条件用例全过 + `ALL OK`。
- 已安装到游戏 `BepInEx\plugins\CricketArena\`（DLL 与 README.txt 哈希与 `dist` / `release` 一致）。

---

# v4.23.23 开发版（结算战报）

发布日期：2026-11-23　|　交付包：`CricketArena_4.23.23.zip`（871482 字节，SHA256 `97a6273ea3232b92c772d3bb2ef5d58a93bb74c331af8869469b8425b66a962c`）　|　DLL 935936 字节 SHA256 `f3aea2ded0a48d755640107b23707bd8eb8e344be057240493b8a38312aba6fd`

- 回退目标仍是 4.23.18（`release\rollback\CricketArena.dll` 未改动）。
- 需求：结算界面加「战报」按钮，能看到这一局打了多少回合、用了多久、打 / 挨了多少伤害，锦标赛也要能用。

## 新增
- **结算战报**：结算界面新增「战报」按钮。单场结算排在「更换配置」和「返回」之间（沿用 `armed` 0.8s 防误触），系列赛待续页与锦标赛对阵图页各加一个；打开后结算界面原样留在下面但不可点（`GUI.enabled = false` 后重画），Esc 或「关闭」退出，战报关掉仍可再打开回看。
- **战报内容**：双方名字与胜负；总回合数、实际用时（`MatchClock` 只累加 `Phase == Fighting` 且未暂停 / 未查看 / 未等枪的时间，单帧上限 0.25s）、开始时间 `MM-dd HH:mm`、所处赛制（锦标赛写清赛制 + 第几轮 + 第几场，连战 / 系列赛 / 小队各有标注）；伤害输出与承受、治疗回血、最高单次伤害及其回合、平均每回合输出、结束时双方血量与百分比；双方出招次数统计；逐回合明细表（回合结束血量 / 该回合双方输出 / 双方出的招）与当次 CSV 路径。
- **与 CSV 开关解耦**：`MatchNoteAction` 在 `ReportAction` 的 `ReportEnabled` 判断之前调用，`MatchEnd` 在 `ReportFinish` 首部 `try { } catch { }` 调用——关掉「导出战斗记录」也能看战报。
- **数据层新文件** `ArenaRuntime.Match.cs`：`MatchReport` / `MatchRoundRow` / `MatchBegin` / `MatchClock` / `MatchNoteAction` / `MatchNoteHp` / `MatchNoteRound` / `MatchEnd` / `MatchClear` / `LastMatch`；逐回合行最多 400 条，总数与总伤害仍完整累计。
- **窗口层新文件** `ArenaUI.Report.cs`：`DrawMatchReport`（`Mathf.Min(1020f, vw - 40f)` × `Mathf.Min(780f, vh - 40f)`，正文 `BeginScrollView` + `ScrollWheelFallback`）+ `OpenMatchReport` / `CloseMatchReport`。

## 说明
- 战报只统计当前这一局；退出竞技场 / 重进场景时 `ResetSessionFlags` 会 `MatchClear`，`LastMatch` 保留但只在当前进程内。
- 本版无玩法改动，词条、赛制、连战、锦标赛的行为与 4.23.22 一致。

## 验证
- `dotnet build CricketArena.csproj -c Release`：0 警告 0 错误（产物 `D:\lomcricket\dist\CricketArena\CricketArena.dll`，935936 字节）。
- `tests\engine`：`== size 4/8/16 == done, failures=0` + `ALL OK`。
- `tests\conditions`：九个条件用例全过 + `ALL OK`。
- 已安装到游戏 `BepInEx\plugins\CricketArena\`（DLL 与 README.txt 哈希与 `dist` / `release` 一致）。

---

# v4.23.22 开发版（界面设置窗口重排 / 可叠加词条修复）

发布日期：2026-11-23　|　交付包：`CricketArena_4.23.22.zip`（868209 字节，SHA256 `303F28838ADF976F8F13B50698C389D65C4084A54F73F0BF65E89D4B3FC705A2`）　|　DLL 928256 字节 SHA256 `ce509801f6f59ef7c7b314dfe647ada6229e9bf4f9c790228a29b1021f43a813`

- 回退目标仍是 4.23.18（`release\rollback\CricketArena.dll` 未改动）。
- 需求：界面设置窗口重排、不要文字压叠；修掉可叠加词条带来的各种错误。

## 修复
- **界面设置窗口重排**：`ArenaUI.UiPanel.cs` 整篇重写。窗口从 580 加宽到 640（`Mathf.Min(640f, vw - 40f)`），正文改成滚动区，底部「恢复所有窗口位置 / 战绩统计」与固定提示各自成段、按实测高度定位，不再互相压叠、也不会被窗口下沿切掉（用户截图里就是这个重叠）。
- **排版按实际文字高度量**：新增 `HintHeight(string, float)`（`UiTheme.Hint.CalcHeight`）、`DrawHint`、`DrawSmallLine`、`DrawStepper`，全部返回下一行的 y；正文由 `DrawUiPanelBody(bool draw, float x, float y0, float width)` 先 `draw = false` 量总高、再 `draw = true` 画一遍，滚动内容高度与真实排版一致。
- **快捷键段独立**：原来「进入竞技场 / 暂停 / 继续」两个输入框和「应用」按钮挤在同一行说明文字上，现在单独占一段，下面留一行示例（`例：P / Escape / F5 …`）。
- **可叠加词条份数滚雪球**：4.23.20 让「每回合」「每次受伤」「条件触发」这些路径按份数补挂，触发一次就再补一遍，一场下来份数无限增长。现在五处触发路径（`EvaluateSafeSide`、`EvaluateRoundSide` 的 safe / expire、`CheckTriggers` 的 each / every / 条件）一律只补 1 份，份数只在开战瞬间（`PrepareAndApply`）与「战斗改词条」（`ApplyLiveEditsRoutine`）里生效。
- **「次数型」词条按份数生效**：`AddSpecial` 原来每挂一份都无条件把 `RemainRounds` 写回 `eff.Rounds`，而游戏侧 `AddEffect` 对 `次數` 型效果只保留一条、把次数累加——这两件事互相抵消，就是「人海战术选 3 份却只当 1 份」的根因。现在只在次数为空时补写，并在 `want > 1` 时按 `eff.Rounds * want` 写足次数。
- **份数口径统一**：新增 `ArenaRuntime.DesiredCopies(FighterBuild, string)`（手选份数 + 角色自带且未 `DisabledSpecials` 关掉的 1 份，再 clamp 到 `MaxSpecialCopies`），开战与战斗内改词条共用；删除原来的 `CopiesInBuild`（它只数手选、不含自带，两份代码口径不同）。
- **自带的、可叠加的词条能再叠一份**：`DrawSpecialList` 行内控件改为从左顺排——自带先「移除 / 恢复」50 宽，可叠加再「＋1 ×N」66 宽、「−」26 宽；名字后缀显示「•自带」「×N 份」「•可叠加」，名字与说明宽度按指针实际位置算（`lw = Mathf.Max(80f, r.xMax - 206f - 4f - lx)`），不再和右侧「条件设置」按钮抢位置。
- **信息面板同名词条合并**：战斗信息面板「—— 词条 ——」段按 key 分组，重复的显示成「名称 ×N」，不再一条条重复刷屏。
- **预设保留份数**：`ArenaData.Slots.ApplyPreset` 去掉了 `!build.Specials.Contains(k)` 的去重，套用预设时重复份数原样灌回（仍受 `MaxSpecials` 截断）。

## 说明
- 本版无玩法改动，词条份数上限、预设、存档位的行为与 4.23.21 一致，只是把份数对齐的逻辑修对。
- 「标了不可重复」的词条依旧不叠：游戏侧 `AddEffect` 对 `NoRepeat` 直接 `yield break`，界面只给 `Repeatable` 的行显示「＋1」。

## 验证
- `dotnet build CricketArena.csproj -c Release`：0 警告 0 错误（产物 `D:\lomcricket\dist\CricketArena\CricketArena.dll`，928256 字节）。
- `tests\engine`：`== size 4/8/16 == done, failures=0` + `ALL OK`。
- `tests\conditions`：九个条件用例全过 + `ALL OK`。
- 已安装到游戏 `BepInEx\plugins\CricketArena\`（DLL 与 README.txt 哈希与 `dist` / `release` 一致）。

---

# v4.23.21 开发版（战斗中改词条 / 词条预设 / 存档位）

发布日期：2026-11-23　|　交付包：`CricketArena_4.23.21.zip`（866771 字节，SHA256 `2305A21C2CA48F54F8F62982D94BFBB88AA59548D17B2C3A6B5DB54ED8F2BB38`）　|　DLL 926720 字节 SHA256 `7bc968e9676d6787e7294189bb722be4d98e93daa4abc6f894c5b12ffdfe7e45`

- 回退目标仍是 4.23.18（`release\rollback\CricketArena.dll` 未改动）。
- 需求：战斗中也能改词条；把词条组合与整套配置存起来复用。

## 新增
- **战斗中改词条**：战斗里按 Esc 暂停后，暂停窗口最右多了「改词条」。窗口左右两方都能改，每行「＋1」加一份、「−1」减一份、「移除」整条拿掉，并显示场上实际挂着的份数 / 目标份数。改动先入队（`ArenaRuntime.QueueLiveEdit`），点「继续战斗（应用改动）」时才真正生效。
- **为什么要排队**：暂停时 `Time.timeScale = 0`，协程里的 `WaitForSeconds` 不推进，立刻应用会卡在半路；所以 `SetPaused(false)` 恢复时间流之后才 `FlushLiveEdits()`，由 `ApplyLiveEditsRoutine` 沿 `AddSpecial(ctl, key, 1, true)` / `InstantlyRemoveEffectByKey` 把份数对齐。
- **移除不会被自动补回**：整条拿掉会写进 `DisabledSpecials`，并给五处触发循环加了 `SpecialBlocked(build, key)` 守卫（`EvaluateSafeSide`、`EvaluateRoundSide` 的 safe 与 expire、`CheckTriggers` 的 each / 条件 / expire），否则一受伤或下一回合条件触发又会把词条挂回来。
- **词条预设**（`ArenaData.Slots.cs`）：词条页搜索行的「预设」按钮打开。`SavePreset` 把当前角色的词条勾选、自带词条开关、以及这些 key 的条件与失效条件存成命名预设（同名覆盖，最多 40 条），`ApplyPreset` 一键套用。只接管词条部分，天赋 / 武学 / 装备 / 助战不动。
- **存档位**：配置界面底栏的「存档位」按钮打开，12 个槽。`SaveSlot` / `LoadSlot` / `ClearSlot` 走的是和自定义方案同一套 `ToSaved` / `BuildFromSaved`（`SavedLine` 的 14 段格式），整套配置都能存；读回左边还是右边由两个按钮分别决定。
- **数据文件**：`BepInEx\plugins\CricketArena\special_presets.txt` 与 `slots.txt`，纯文本、首行 `#v=1`；删掉即恢复默认，不碰游戏存档。

## 说明
- Esc 在有弹窗时只关弹窗：先关预设 / 存档位窗或改词条窗，再按一次才恢复战斗。
- 改词条窗里的「＋1」仍受「界面设置 → 词条叠加」的份数上限（`MaxSpecialCopies`，1~9）限制；标了不可重复的词条即使加进去，游戏侧也不会多挂一份（和 4.23.20 的行为一致）。
- 预设只保存「当前选中的词条」的条件，角色自带词条的条件不会被一起存进来，避免套到别人身上时多挂一堆效果。

## 验证
- `dotnet build CricketArena.csproj -c Release`：0 警告 0 错误（产物 `D:\lomcricket\dist\CricketArena\CricketArena.dll`，926720 字节）。
- `tests\engine`：`== size 4/8/16 == done, failures=0` + `ALL OK`。
- `tests\conditions`：九个条件用例全过 + `ALL OK`。
- 已安装到游戏 `BepInEx\plugins\CricketArena\`（DLL 与 README.txt 哈希与 `dist` / `release` 一致）。

---

# v4.23.20 开发版（可叠加词条）

发布日期：2026-11-23　|　交付包：`CricketArena_4.23.20.zip`（860011 字节，SHA256 `D701670B83965A7B458DD653AAD69EE9B631FDF0752B22E1FADBE65EF78B3B5F`）　|　DLL 910336 字节 SHA256 `22f15cf4830762d7ca8a6cfae7555e8cb6f548d383d3aad40c00f2389fc4b5a1`

- 回退目标仍是 4.23.18（`release\rollback\CricketArena.dll` 未改动）。
- 需求：让「重名词条」可以重复存在（例如「人海战术」）。

## 新增
- **可叠加词条**：`ArenaData.SpecialInfo` 加 `Repeatable`（加载时取 `!e.NoRepeat`）。词条列表里可叠加的行显示「•可叠加」，按钮变「＋1 ×N」，左侧「−」减一份；份数上限 `ArenaRuntime.MaxSpecialCopies`（1~9，默认 3），可在「界面设置 → 词条叠加」调整，写进 `ui.cfg` 的 `specialcopies`。
- **同名不同 key 共存**：`AddSpecial(CombatActionController controller, string key, int copies = 1, bool exact = false)` 增加份数与精确计数；`CountEffectExact(controller, key)` 数精确 key，`CopiesInBuild(build, key)` 数配置里的份数（未选返回 1，最多 `MaxSpecialCopies`）。玩家手选的立即生效词条走 `exact: true`，所以 C301 / C302 / C302_10 三条「人海战术」可以同时挂；自带词条仍走原来的 `HasEffectBase`（同 base 去重）。
- **触发路径按份数补齐**：`EvaluateSafeSide` / `EvaluateRoundSide` / `CheckTriggers` 的 each、every N、条件触发共五处，改用 `CopiesInBuild(build, key)` + `NeedMoreCopies(controller, key, copies)`，并按 `AddSpecial(ctl, key, copies, copies > 1)` 补挂。
- **开战循环去重**：`PrepareAndApply` 里 `LeftBuild.Specials` / `RightBuild.Specials` 用 `HashSet` 按 key 去重，同 key 的多份交给 `AddSpecial` 一次挂满（原来同一 key 出现两次会各挂一次、互相被 base 判重挡掉）。

## 说明
- 「只生效一次」（`once`）词条不叠加，仍整局一次。
- 同一 key 能否真的多实例取决于游戏该效果自身的 `NoRepeat`；`NoRepeat = true` 的词条游戏侧会拒绝第二份，所以界面只对 `Repeatable` 的行提供「＋1」，其余仍是「选择 / 已选」开关。
- 存档格式不变：`Specials` 本来就是 `;` 分隔的列表，多份能完整存读，旧档照旧。
- 界面设置窗口多了一行「词条叠加」（− / N 份 / +），位置在「天赋上限」与「装备页显示」之间。

## 验证
- `dotnet build CricketArena.csproj -c Release`：0 警告 0 错误（产物 `D:\lomcricket\dist\CricketArena\CricketArena.dll`，910336 字节）。
- `tests\engine`：`== size 4/8/16 == done, failures=0` + `ALL OK`。
- `tests\conditions`：九个条件用例全过 + `ALL OK`。
- 已安装到游戏 `BepInEx\plugins\CricketArena\`（DLL 与 README.txt 哈希与 `dist` / `release` 一致）。

---

# v4.23.19 开发版（稳定性收尾）

发布日期：2026-11-23　|　交付包：`CricketArena_4.23.19.zip`（858112 字节，SHA256 `4DBFB54F306EF315D71C5096F359DA92B3EA92347F51AD3FC073137AD73795AF`）　|　DLL 907264 字节 SHA256 `f4e04670ef2f79cf2ed259ce8df439b59ec5e0e85dc64afcd7e6b782130e98e0`

- 回退目标仍是 4.23.18（`release\rollback\CricketArena.dll` 未改动）；本版无玩法改动，只做 AUDIT_2026-11-17 里的稳定性收尾。

## 修复
- **进场软锁（AUDIT #16）**：`PrepareAndApply` 里数值快照为 null 时原来只写 `ConfigStatus` 就 `yield break`，界面停在加载态什么都点不了。现在写「数值建立失败，已退出竞技场」+ `Plugin.Log.LogError("[arena] compute returned null, leaving arena")` + `RequestLeave()`；`WrapStartRound` 在 `yield return PrepareAndApply(manager);` 之后加 `if (_leaveRequested || !Enabled) { LeaveArena(); yield break; }`，不会再被推到 Fighting 阶段。
- **离场状态残留（AUDIT #8）**：新增 `private static void ResetSessionFlags()`，统一复位 `Paused / InspectOpen / GunWaiting / ChainActive / SquadMatchActive / SquadPreview / SquadMatchTeamA / SquadMatchTeamB / TournamentActive / TPending / TChampion / _autoRunning / _settled / SkipConfigNext / _startRequested` 并调 `ResetOnceSpecials()`；`LeaveArena()` 里原来那 16 行逐个复位改为调用它，`OnSceneChanged` 的异常离场分支也补调一次。
- **玩家本尊排序 / 缩放（AUDIT #13）**：`ArenaData.cs` 里建完 `PlayerCharacterId = playerStat != null ? PlayerKey : null;` 之后又跟了一行 `PlayerCharacterId = null;`，导致 `FitSides` 的 `leftIsPlayer` 永远为 false。删掉那行，玩家侧不再被强行 `AddSortingOrder(leftWrap, 10)`，玩家缩放兜底也恢复。
- **样式贴图泄漏（AUDIT #26）**：`UiTheme.Style()` 每次都 `Solid(bg)` 造一张 `Texture2D`，从不释放。新增 `_styleTextures` 列表记账，`ReleaseTextures()` 里统一 `Object.Destroy` 再 `Clear()`。
- **裁剪与死代码（AUDIT #27 / #15）**：`UiTheme.FixClipping()` 的样式数组补上漏掉的 `SmallRight`，并把上方乱码注释重写成「所有样式统一裁剪：字体放大后长文本只会被截断，不会溢出压到相邻控件（避免文字重叠）。」；`ArenaRuntime.Tournament.cs` 的 `PickUnusedCharacter` 删掉从未使用的 `fallback`，循环里补 `if (c.IsPlayerAsset || c.Key == ArenaData.PlayerKey) continue;`。
- 另修 `ArenaRuntime.cs` 里 `MaxSpecials` 上方的一处历史乱码注释。

## 验证
- `dotnet build CricketArena.csproj -c Release`：0 警告 0 错误（产物 `D:\lomcricket\dist\CricketArena\CricketArena.dll`，907264 字节）。
- `tests\engine`：`== size 4/8/16 == done, failures=0` + `ALL OK`。
- `tests\conditions`：九个条件用例全过 + `ALL OK`。
- 已安装到游戏 `BepInEx\plugins\CricketArena\`（DLL + README.txt 同步）。

---

# v4.23.18 正式稳定版（晋升）

发布日期：2026-11-23　|　稳定包：`CricketArena_4.23.18_stable.zip`（872581 字节，SHA256 `1F110370…E762F449`）　|　DLL 941568 字节 SHA256 `B12BFA17…297406F7`

- 4.23.18 已设为**正式稳定版**：`release\rollback\CricketArena.dll` 与回退脚本同步指向它，旧稳定版 4.21.8 备份在 `D:\lomcricket\_stable_backup_4.21.8\`。
- 分享包同步到 4.23.18：`CricketArena_4.23.18_分享版.zip`（442601 字节，SHA256 `89683821…1EDB99C60`），新增 `更新内容.txt`（4.21.8 → 4.23.18 全部更新说明），仍不含任何个人配置。
- 版本内容同下：

# v4.23.18 开发版（界面设置窗口排版修正）

发布日期：2026-11-23　|　交付包：`CricketArena_4.23.18.zip`（641963 字节，SHA256 ad2262b72199a69c7f0eec42d5f12a9d0b1b4da3ea373fa192a09cb852659170）　|　DLL 941568 字节 SHA256 b12bfa178636d3414149fd5064738d56b693bb8f9c28127c5621cecb297406f7

## 修复
- 界面设置窗口里「半自动：出招自动，嘴攻台词要…」被窗口右边缘截断 → 说明改为单独一行（`bx + 100`，宽 `win.width - 140`）。
- 窗口底部说明被下沿切掉 → 改为固定贴在 `win.yMax - 66`、高 52，文案缩成两行。
- 窗口高度 706 → 768（`Mathf.Min(768f, vh - 24f)`），整套内容 690 高，底部留 12px 间隙。

## 验证
- `dotnet build` 0 警告 0 错误；`tests/engine` + `tests/conditions` 均 `ALL OK`。

---

# v4.23.17 开发版（修「污」字错字 + 移除 4 倍速 + 唐门女弟子/唐芳 台词）

发布日期：2026-11-23　|　交付包：`CricketArena_4.23.17.zip`（641692 字节，SHA256 3a880d417248cfc8229fb862b808a0c4e212920e248f19e39ff9506c24a87981）　|　DLL 941568 字节 SHA256 628d4d0f02b47d56a11377c2eebb531c2ae1d286124837990797fa1605937ad2

## 修复
- 繁体「淨化這個污濁的世間」里的「污」显示成怪字：简繁表把「污」转成台湾异体「汙」，战斗对话框字体缺该字形；
  现按游戏官方 zh-tw 一律用「污」（`gen_lang.py` 的 `OVERRIDE_CHAR` 加 `"污": "污"`）。

## 调整
- 战斗控制条倍速只保留 1× / 2×（`ArenaRuntime.SpeedSteps = { 1f, 2f }`），4× 移除。
- 「唐门女弟子」「唐芳」嘴攻台词改用官方 `CombatTalking/Trainee1_001~004`。

## 验证
- `dotnet build` 0 警告 0 错误；`tests/engine` + `tests/conditions` 均 `ALL OK`。

---

# v4.23.16 开发版（修繁体错字 + 倍速稳定 + 半自动 / 全自动）

发布日期：2026-11-23　|　交付包：`CricketArena_4.23.16.zip`（525993 字节，SHA256 `9150178F…F112E98A9`）　|　DLL 688640 字节 SHA256 `DFF9AB36…F0DBAE07FF`

## 修复
1. **繁体错字**：全真弟子/长老台词出现「諶道 / 儂化 / 標濁」。根因是游戏运行时把简体台词用一张有错字的表转繁体，
   经 Lean / `LocaleResolver` 取文本就会命中。现在 MOD 内置原版 `CombatTalking_zh-tw` 的 1141 条官方文本
   （`ArenaTalkTable.cs`），`Zh.Table` 对 `CombatTalking/*` 优先用它：繁体给官方原文、简体由官方繁体转回简。
2. **倍速稳定性**：`SetTimeScale` 同步写 `CombatManager._speedTime/_currentSpeedTime`，避免「2 倍掉回 1 倍 / 突然狂飙」；
   `TickAutoTimeScale` 增加看门狗（超出设定 0.4 秒纠正、停 0 超过 1.5 秒恢复）。
3. **半自动 / 全自动**：界面设置新增「自动程度」。半自动＝出招自动、嘴攻台词点一下；全自动＝连台词也自动
   （反射置 `CombatManager._triggerNextInput`，每 0.6 秒）。设置存 `ui.cfg` 的 `autofull`。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine`（4/8/16 强 × 100 seed）+ `tests\conditions` 均 `ALL OK`；
- 实机日志应出现 `[lang] 本地化表查询：… 内置官方台词表 1141 条`。

---

# v4.23.15 开发版（各门派弟子 / 长老嘴攻台词）

发布日期：2026-11-23　|　交付包：`CricketArena_4.23.15.zip`（457512 字节，SHA256 `D348E6B7…DF541C1AA`）　|　DLL 525824 字节 SHA256 `6C0E16C1…89C240A77`

## 改动
1. 夺魄弟子 / 余麟 / 第三香 → `Trainee7_001~003`；玄功弟子 / 鞠冬音 → `Trainee9_001~003`；
2. 嵩山弟子 → `Trainee2_001~004`；青城弟子 → `Trainee5_001~004`；点苍弟子 / 听海生 → `Trainee3_001~005`；
3. 全真弟子 / 全真长老 → `Trainee4_001~003`；南宫家丁 → `Trainee10_001~005`；南宫己 → `Special835_001~005`；
   锦香弟子 → `Trainee11_001~004`。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine`、`tests\conditions` 均 `ALL OK`。

---

# v4.23.14 开发版（补齐各门派杂兵嘴攻台词）

发布日期：2026-11-23　|　交付包：`CricketArena_4.23.14.zip`（456985 字节，SHA256 `E9879D8C…EAABAD02`）　|　DLL 524288 字节 SHA256 `472D7E48…3DDAA194`

## 改动
1. 狄傲 补 `Trainee1_001`；颜疆 / 飞天弟子 → `Trainee6_001~003`；铁拳弟子 → `Trainee8_001~004`；
2. 新增 丐帮弟子 / 丐帮长老 → `Trainee12_001~005`；袁无宪 / 江湖少侠 → `Ranger1_001~004`；
3. 其余人物默认 被打断 `E001`、被嘴攻 `F001`（狼 / 野猪 仅 `P001`，火闪电三处 `FireBird_001`）。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine`、`tests\conditions` 均 `ALL OK`。

---

# v4.23.13 开发版（唐门四兄弟嘴攻台词改用官方表）

发布日期：2026-11-23　|　交付包：`CricketArena_4.23.13.zip`（456581 字节，SHA256 `410D7B67…C0B6D200F87`）　|　DLL 523776 字节 SHA256 `DCF0AFC8…C1073DDF`

## 改动
1. 唐布衣 / 唐铮 / 唐升 / 唐惟元 的嘴攻、被嘴攻、嘴攻被打断台词改为官方 `CombatTalking` 表键
   （`Brother1_100~109`、`Brother2_001~005`、`Brother3_001~007/201~204/100~105`、`Brother4_001~004/100~102`
   与 `F003/F004`、`F005`、`F014/F015`、`F005/F006`、`E002`、`E005`、`E007`、`E003`）。
2. 简体显示 zh-cn、繁体显示 zh-tw，不再依赖简繁转换硬转。
3. `FindTalkOverride` 先用 `Zh.Key()` 把名字转成简体再匹配，修好繁中下「唐陞」匹配不到「唐升」的问题。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine`、`tests\conditions` 均 `ALL OK`；
- 已装到 `D:\SteamLibrary\steamapps\common\LegendOfMortal\BepInEx\plugins\CricketArena\`。

---

# v4.23.12 开发版（繁体改用游戏官方用字）

发布日期：2026-11-23　|　交付包：`CricketArena_4.23.12.zip`　|　稳定版：`CricketArena_4.21.8_stable.zip`（回退目标 = 4.21.8）

## 背景
用户实机对照原版繁体界面后指出：MOD 的繁体是 OpenCC 转出来的，用字 / 用词与游戏官方 zh-tw 不一致
（郁竹→鬱竹、唐升 应为 唐陞、设置 应为 設定、界面 应为 介面）。

## 改动
1. `D:/lomcricket/probe/extract_talk_tables.py` 之外新增 `dump_lang_text.py` / `pick_official_pairs.py`：
   从 `Mortal_Data/*.assets` 抽 40 个语言资产（60 张表）建立 cn→tw 对照 10723 对，过滤后留 1427 条。
2. `D:/lomcricket/probe/gen_lang.py`：把官方对照并入短语表（cn 与 tw 相同的也收，用来挡住 OpenCC 错转），
   `FIX_PHRASES` 补 设置→設定 / 界面→介面 / 界面设置→介面設定；重新生成 `UiLang.cs`
   （全量单字 2785、本 MOD 用字 452、短语 2485，其中官方对照 1427）。
3. `D:/lomcricket/mod/CricketArena/UiLang.cs`：把简→繁拆成 `T()`（看 Traditional）与 `ToTraditional()`（无条件），
   后者最多迭代 2 次到不动点，保证幂等；同时补回 4.23.8 的「跟随游戏」成员
   （`FollowGame` / `ModeName` / `SyncFollowGame` / `SetFollowGame` / `SetByName("auto")` / `ToCfg()` 的 auto）。

## 验证
- `dotnet build` 0 警告 0 错误；`tests/engine`、`tests/conditions` 均 `ALL OK`；
- `D:/lomcricket/probe/check_idem_all2.py`：3120 条中文字面量，changed 1528，**non-idempotent 0**；
- 抽样：郁竹→郁竹、唐升→唐陞、余麟→余麟、修练秘籍→修練秘笈、太白仙迹→太白仙跡、
  万里鹏程→萬里鵬程、界面设置→介面設定、战绩统计→戰績統計、存档→存檔、天赋上限→天賦上限。

# v4.23.11 开发版（台词与词条都跟随语言）

发布日期：2026-11-23　|　交付包：`CricketArena_4.23.11.zip`　|　稳定版：`CricketArena_4.21.8_stable.zip`（回退目标 = 4.21.8）

## 修复
1. `ScriptedTalk` 的 19 个人物台词反查官方表得到 key（`ScriptedTalkKeys`），取台词时走 `Zh.Table`，
   繁体显示 `CombatTalking_zh-tw` 原文；16 条自己编的台词保留中文兜底；万里鹏程自动攻击台词走 `G008`。
2. 新增 `Patch_EffectTipDialect`：战斗界面悬停词条的提示跟随 MOD 语言。
3. 新增 `ArenaData.Relocalize()`：切换语言后词条/天赋/武学/装备文案立刻重取。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine` 4/8/16 强 + `tests\conditions` 均 `ALL OK`；
- 实机：MOD 切繁體 → 唐布衣/唐升/万里鹏程嘴攻台词为繁体官方原文；悬停词条提示为繁体。

---

﻿# v4.23.10 开发版（人物台词改用官方 zh-tw / zh-cn 原文）

发布日期：2026-11-23　|　交付包：`CricketArena_4.23.10.zip`（423093 字节 SHA256 FF66BBF7…33D6BD1FD）　|　DLL：434176 字节 SHA256 4F80BEE4…2B793D58

## 修复
- 人物台词（嘴攻 / 被嘴攻 / 嘴攻被打断 / 自动攻击 / 停手）在 `CombatStatController.GetCombatTalkDialog` 处直接按当前模式语言查原游戏官方表：
  繁体 → `ChineseTraditional`（`CombatTalking_zh-tw`），简体 → `ChineseSimplified`（`CombatTalking_zh-cn`）。
- 因此唐布衣、唐铮、唐升、万里鹏程等被 4.23.x 改过的台词，现在显示官方繁体原文，例如 `Special_105 = 小心啦，我這鷹爪手連槍頭都擰得下來！`；
  简体模式显示 `小心啦，我这鹰爪手连枪头都拧得下来！`。
- 表里查不到的 key 才回退「游戏当前语言 + 简繁归一」。

## 验证
- `dotnet build` 0 警告 0 错误；`tests/engine`（4/8/16 强）与 `tests/conditions` 均 `ALL OK`。

---

# v4.23.9 开发版（繁体模式改用原游戏官方台词表）

发布日期：2026-11-23　|　交付包：`CricketArena_4.23.9.zip`（422521 字节 SHA256 31DA0E81…530B451E）　|　DLL：433152 字节 SHA256 4BF0975A…B67C106

## 修复
- 繁体模式下人物台词、名字、说明改为直接读原游戏对应语言的本地化表（原游戏繁体表 `CombatTalking_zh-tw`，LeanLocalization 语言名 `ChineseTraditional`），不再用 OpenCC 从简体硬转。
- 简体模式同理优先读 `ChineseSimplified`（`_zh-cn`），两边用词与游戏本体一致。
- 只有表里查不到的 key（本 MOD 自己新增的文案）才退回「游戏当前语言 + 简繁归一」。
- 繁体字体候选增加 `Microsoft JhengHei UI`、`MingLiU_HKSCS`；`PickFont` 仍按 `Covers()` 覆盖率选择，缺字会在日志里列出具体字符。

## 自检
- 进竞技场后 `BepInEx/LogOutput.log` 会出现：`[lang] 本地化表查询：ChineseTraditional 命中 N 条，缺失 M 条（缺失的退回游戏当前语言 + 简繁转换）`。

## 验证
- `dotnet build` 0 警告 0 错误；`tests/engine`（4/8/16 强）与 `tests/conditions` 均 `ALL OK`。

---

# v4.23.8 开发版（界面语言跟随原游戏）

发布日期：2026-11-22　|　交付包：`CricketArena_4.23.8.zip`（420848 字节 SHA256 0A1024F2…9365DE69）　|　DLL：430592 字节 SHA256 858FEBF9…54FA03D6F

## 新增
- 界面设置 → 界面语言 增加「跟随游戏」模式（默认开启）：原游戏语言设成繁体中文时，本 MOD 的界面文字与人物台词自动变繁体；游戏改回简体也自动跟随。
- 手动点「简体中文 / 繁體中文」即锁定为显式选择，不再跟随；点「跟随游戏」可恢复。
- 旧版 `ui.cfg`（只有 `lang=t/s`）升级后自动迁移为「跟随游戏」（`lang=auto` + 新键 `langmode=auto`）。

## 验证
- `dotnet build` 0 警告 0 错误；`tests/engine`（4/8/16 强）与 `tests/conditions` 均 `ALL OK`。

---

# v4.23.7 开发版（台词跟随语言显示繁体）

发布日期：2026-11-22　|　交付包：`CricketArena_4.23.7.zip`　|　稳定版：`CricketArena_4.21.8_stable.zip`

## 修复
- 台词（嘴攻 / 被嘴攻 / 嘴攻被打断 / 愤怒自动攻击 / 停手）跟随语言显示繁体：
  「MOD 界面设置选繁体」或「原游戏语言选繁体」任一为繁体即显示繁体。
- 根因是 `Zh.S()` 无条件把游戏文案转简体；现在按当前语言决定方向，并新增 `Dlg()` 专门处理战斗台词。
- 名字 / 台词资产名匹配改用 `Zh.Key()`（永远简体）比较，切换语言后不会丢台词表。

## 产物
- `CricketArena.dll` = 429568 字节，SHA256 `96AEA83A…D5D90AA`
- `CricketArena_4.23.7.zip` = 420281 字节，SHA256 `E41FEBD9…A8D05CD66`

---

# v4.23.6 开发版（万里鹏程 被嘴攻 / 被打断 / 愤怒自动攻击台词）

发布日期：2026-11-22　|　交付包：`CricketArena_4.23.6.zip`（AAC46B70…F89EA54E，419259 字节）　|　DLL：DB8EF4CA…1A1ED86（427520 字节）
稳定版：`CricketArena_4.21.8_stable.zip`（回退目标同）

## 修改
- 万里鹏程（`ArenaData.TalkOverrides`）改为显式指定三处：
  - 被嘴攻：`F012`（打就打，废话恁地多！）/ `F013`（废话连篇，看招！）；
  - 嘴功被打断：`E006`（唔，好样的，瞧准了我换气的空档吗？）；
  - 愤怒时自动攻击：`G008`（佛也发火！）。

## 新增机制
- `TalkOverride.Auto`（构造函数 `Ov(normal, stop, attacked, auto)`）与 `ArenaData.TalkOverrideAuto(name)`；
  `Patch_AutoTalkScript`（`CombatStatController.GetAutoAttackDialog`）在脚本台词之前先查覆盖表；
  `ApplyTalkOverride` 把 `Auto` 写进 `CombatTalkingDialog.AutoAttack`。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine`、`tests\conditions` 均 `ALL OK`。

---

# v4.23.5 开发版（万里鹏程台词回调原版）

发布日期：2026-11-22　|　交付包：`CricketArena_4.23.5.zip`（F0091A96…C14C2330，418876 字节）　|　DLL：FB601191…A2D5BB87（427008 字节）
稳定版：`CricketArena_4.21.8_stable.zip`（回退目标同）

## 修改
- 万里鹏程的被嘴攻 / 嘴功被打断台词**回调为原版**（不再使用 4.23.3 引入的全局默认 `F001` 呜…… / `E001` 看我的……呜挖！！）；
  嘴攻部分仍保留 `Special_105 / Special_106 / Special_107`。
- 新增覆盖标记：`TalkOverride.KeepOriginal` 与 `OvKeep(normal)`，配套 `ArenaData.TalkKeepOriginal(name)`；
  `Patch_StopTalkScript` / `Patch_AttackedScript` 在该标记下直接 `return true` 交给游戏原逻辑，
  `ApplyTalkOverride` 也不再给这个角色填默认值。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine`、`tests\conditions` 均 `ALL OK`。

---

# v4.23.4 开发版（唐布衣 / 唐升 台词）

发布日期：2026-11-22　|　交付包：`CricketArena_4.23.4.zip`（B6ABDC07…A0007621，418544 字节）　|　DLL：D2737C98…726CCCD（426496 字节）
稳定版：`CricketArena_4.21.8_stable.zip`（回退目标同）

## 新增
- `ArenaData.TalkOverrides` 新增两条（`Normal = null` 表示嘴攻保持原版 ScriptedTalk）：
  - `唐布衣`：被嘴攻 `F003`（哈哈哈！）/ `F004`（还真会说啊！），被打断 `E002`（师弟我跟你讲噢噢噢噢！！\n你竟然趁我讲话暗算我！）；
  - `唐升`：被嘴攻 `F014`（不学诗，无以言，师弟你还是说人话吧。）/ `F015`（人而无仪，不死何为？），被打断 `E007`（我、我还在说话，师弟你干甚么！）。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine`、`tests\conditions` 均 `ALL OK`。

---

# v4.23.3 开发版（「？？？」嘴攻台词 + 默认被嘴攻 / 被打断台词）

发布日期：2026-11-22　|　交付包：`CricketArena_4.23.3.zip`（8E97C0D3…CEAE7FB，418096 字节）　|　DLL：60D7EC34…7EAFB34（426496 字节）
稳定版：`CricketArena_4.21.8_stable.zip`（回退目标同）

## 新增
1. **「？？？」人物**：`ArenaData.TalkOverrides` 新增 `？？？` / `???` 两条，嘴攻台词固定为
   `C001`（死亡不是终点，你还要在地狱受罚，真可怜。）、`A008`（你长得真丑。）、
   `C010`（我劝你多呼吸一刻是一刻，毕竟我这一刀戳下去，你可能就死了。）、
   `C012`（无知小辈，就让本座教训教训你。）、`C007`（动手之前先等等，你有什么遗言先告诉我，我尽力帮你带到便是。）。
2. **默认台词**：新增 `TalkDefaultAttacked = K("F001")`（呜……）与 `TalkDefaultStop = K("E001")`（看我的……呜挖！！）。
   `TalkOverrideLine(name, kind)` 在 kind = 1（被中断）/ 2（被嘴攻）且覆盖表没单独指定时回落到这两个默认；
   `ApplyTalkOverride` 现在对每个非赵活角色都跑一遍（造独立 `CombatTalkingDialog`，不动共享资源），
   把默认值填进 `StopTalk` / `TalkAttacked`，从而覆盖「大部分人物」。

## 保持原样
- 赵活（`PlayerKey`）跳过覆盖，继续用原版台词；
- 表里显式指定的人物仍用自己的：狼 / 野猪 / 蛇（`P001` 呼噜噜﹍ / `P002` 嘶嘶）、火闪电（`FireBird_001`）、
  唐铮（`E005` / `F005`）、唐默铃（`E005` / `F010`、`F011`）、石公远（`E004` / `F007..F009`）等。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine`、`tests\conditions` 均 `ALL OK`。

---

# v4.23.2 开发版（布局修复 + 按人物覆盖嘴攻台词）

发布日期：2026-11-22　|　交付包：`CricketArena_4.23.2.zip`（44A69043…B37C41，417263 字节）　|　DLL：6FED44EF…6EFECF（425984 字节）
稳定版：`CricketArena_4.21.8_stable.zip`（回退目标同）

## 修复
1. **「整场配置方案」按钮压字**：`导出文本` / `从剪贴板导入` 与列表第一行的 `载入` / `删除`、行内说明互相重叠。
   `ArenaUI.DrawMatchupWindow` 的列表区域改到 `win.y + 132`（高 `h - 214`），窗口 560 → 600，行内第三行宽度 `r.width - 200`。
2. **「界面设置 → 快捷键」被裁**：`应用` 按钮与 `例：…` 提示超出窗口宽度。重排为一行控件 + 一行提示
   （`bx` / `+96` / `+228` / `+362`，行高 `y += 92`）。

## 新增
- **按人物覆盖嘴攻台词**（用户清单）：`ArenaData.TalkOverrides` + `ApplyTalkOverride` + `TalkOverrideLine/TalkOverrideSilent`；
  狼 / 野猪 / 蛇 移除嘴攻台词（被中断 / 被嘴攻用 `P001` 呼噜噜﹍ / `P002` 嘶嘶），火闪电统一 `FireBird_001`，
  其余人物（许大鲸、唐大鲸、唐娇娇、唐铮、狄傲、唐默铃、龙渊、火龙仙君、丹霞子、万里鹏程、石公远、唐衫、铁拳老弟子）
  各自换成指定的原游戏台词键。优先级高于 `ScriptedTalk`（写死的中文），且不改共享 `CombatTalkingDialog` 资源。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine`、`tests\conditions` 均 `ALL OK`。

---

# v4.23.1 开发版（修锦标赛配置不生效 / 繁体补全 / 移除对手预览）

发布日期：2026-11-22　|　交付包：`CricketArena_4.23.1.zip`（3E2055D1…5D4E31，415042 字节）　|　DLL：C53F091A…4390682（421376 字节）
稳定版：`CricketArena_4.21.8_stable.zip`（回退目标同）

## 修复
1. **锦标赛中途改配置不生效**（用户实测：8 强给某人加天赋，晋级 4 强后天赋丢失）：
   `ArenaRuntime.SyncTournamentBuildsIfNeeded` 原来有 `if (TMatchStarted) return;`，
   而 `BeginTournamentMatch()` 在开赛前就把 `TMatchStarted = true`（用于停到配置界面），
   所以点「开战」时同步被跳过，`Bracket.Teams[..].Members[0]` 仍是开局那份配置。
   现在改为只在 `SquadMatchActive || SquadPreview` 时跳过，其余情况每场开战前都写回。
2. **繁体模式补全**：`gen_lang.py` 模板补上 4.21.6 的前缀拷贝修复与 `UiTheme.SetLanguage`、
   `ProbeChars()`；重新生成 `UiLang.cs`（2785 字 / 51 词组），覆盖 4.23.0 新增文案；
   新增 `板→板`、`老板→老闆`、`剪贴板→剪貼板` 等修正，离线 57 条样例 `bad=0` 且幂等。

## 移除
- 「对手配置（只读）」预览面板（`ArenaUI.Opponent.cs` 及配置界面 / 锦标赛设置两个入口）。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine`、`tests\conditions` 均 `ALL OK`。

---

# v4.23.0 开发版（七项体验改进 + 锦标赛中途改配置会带进后面几场）

发布日期：2026-11-22　|　交付包：`CricketArena_4.23.0.zip`（6AD05EDC…7726CFF，415865 字节）　|　DLL：18BDE58B…AA45CB1（424960 字节）
稳定版：`CricketArena_4.21.8_stable.zip`（回退目标同）

## 新增
1. **动作抑制**：`ArenaRuntime.IsSuppressed` / `ActionUsable` 接新版 `CombatActionController.IsActionSuppressed`，`PickWeightedAction` 全程过滤；
2. **战报可用动作列**：`ReportRow.LeftUsable/RightUsable` + `UsableActionsText`；
3. **战绩统计**：`ArenaRuntime.Stats.cs`（`stats.txt`，最多 500 条）+ `ArenaUI.Stats.cs` 面板（界面设置入口）；
4. **配置导出/导入**：`CA1` 文本格式走剪贴板；
5. **小组赛+淘汰**：`TournamentFormat.GroupsKnockout`（`BuildGroupsKnockout` / `BuildKoPhase`），UI 5 个赛制按钮；
6. **对手配置预览**：`ArenaUI.Opponent.cs`（只读：数值/武学/天赋/装备/助战/词条 + 条件）；
7. **快捷键可配置**：`UiTheme.KeyEnterArena/KeyPause` + `TryParseKey/KeyPressed`，`ui.cfg` 的 `key.enter`/`key.pause`。

## 修复 / 改进
- 装备目录持久缓存（`ArenaData.EnsureEquipCatalog` 不再每次进战重扫）；
- 锦标赛中途改配置写回对阵表（`RequestStart` → `SyncTournamentBuildsIfNeeded` → `SyncMatchBuilds`）；
- 关掉战报时战绩仍然记录（`ReportFinish` 的 `!ReportEnabled` 分支也调 `StatsAdd`）。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine`（含新增 `GroupsKnockout` 断言：100 seed × 4/8/16 强）与 `tests\conditions` 均 `ALL OK`。

---

# v4.22.4 开发版（适配游戏新版本 release_1.0.6001.2）

发布日期：2026-11-22　|　交付包：`CricketArena_4.22.4.zip`（SHA256 `BC7C242A…2B4B466`，408334 字节）　|　稳定版：`CricketArena_4.21.8_stable.zip`

## 背景
原游戏在 2026-11-22 更新（`Mortal_Data\globalgamemanagers` 422044 字节；Managed 下
`Mortal.Core.dll` 355328 / `Mortal.Combat.dll` 626688 / `Mortal.Battle.dll` 388608 / `Assembly-CSharp.dll` 50688，
游戏版本 `release_1.0.6001.2`，Unity 2020.3.49f1）。

## 兼容性结论：无冲突
1. **源码级**：Mono.Cecil 抽取本 MOD 用到的 27 个游戏类型、21 个成员，逐个在新版程序集里查找 —— 全部存在；
2. **深层**：再查 88 项属性与私有字段（`_hpBar` / `_mpBar` / `_normalImage` / `_backImage` / `_statUI` / `_gameTimeData` /
   `_currentUpdradePoison1` / `_upgradeItemBackups` / `_currentLoadingScene` 等）—— 全部存在；
3. **二进制级**：已安装 DLL 的 292 处游戏侧类型/成员引用逐条解析 —— 全部可解析（4.21.8 稳定版同样通过，299 处）；
4. **实机**：新版游戏 + 本 MOD 正常进战斗（`autopick enter` / `auto action` / 多回合），无异常、无 Harmony 报错；
   咖啡伴侣 3.7.8 冲突检测输出「没有发现和本 Mod 冲突的 Mod」。

新版**移除**的接口（`CombatActionController.SetActionCost`、`SetConsumeAllStamina`、`CombatStat.FloatMaxHealth`、
`FloatMaxStamina`、`CombatManager.Update`）本 MOD 均未使用（grep 计数 0）。

## 修复
- 插件目录同时存在 `CricketArena.dll`(4.21.8) 与 `CricketArena.before_rollback.dll`(4.22.3)：
  BepInEx 日志 `Skipping [电子斗蛐蛐 4.21.8] because a newer version exists (电子斗蛐蛐 4.22.3)`
  → 实际加载的是回退备份。现已只保留一个 DLL，回退备份移到 `D:\lomcricket\probe\plugin_backup_20261122\`；
- 移除旧路径残留 `plugins\CricketArena\custom_builds.json`（4820 字节，11-15 的遗留，本来就被忽略）。

## 上游问题（不是本 MOD）
- 咖啡伴侣 3.7.8 的 `FlagNotifyPatch` 在新版游戏上失效：`Could not load type Mortal.Core.TestGameStatPanel`
  （该类型已被官方移除）→ 它的「标记变化提示」功能不可用，其它功能正常。

## 验证
`dotnet build` 0 警告 0 错误；`tests\engine` / `tests\conditions` 均 `ALL OK`；DLL 407552 字节，SHA256 `DC655C93…5DFDEAF243`。

---

# v4.21.8 正式稳定版（晋升）

发布日期：2026-11-21　|　稳定包：`CricketArena_4.21.8_stable.zip`（405347 字节，SHA256 `9E416540…5719E65`）　|　回退目标：本版

- `release\rollback\CricketArena.dll` 已更新为 4.21.8（SHA256 `71CF7DAC…D402984E`，399872 字节）；
- `rollback.ps1` 顶部文字改为 v4.21.8；旧稳定版 4.21.3 备份到 `D:\lomcricket\_stable_backup_4.21.3\`；
- `release\CricketArena\CricketArena.dll` 同步为 4.21.8，`README.txt` 顶部改为「v4.21.8 正式稳定版」；
- 4.21.8 的组成：4.21.3 稳定版 + 简繁切换（4.21.4）+ 字体修正（4.21.5/4.21.6）+ 锦标赛选人点击穿透（4.21.7）+ 取消 1/2/3 快捷键（4.21.8）；
- 不含 4.21.9~4.22.3 的锦标赛续赛 / 血条兜底 / 准备遮罩改动（那些仍属开发线，需要时可装 `CricketArena_4.22.3.zip`）。

---

# v4.22.3 开发版（战斗准备就绪前不再露出战斗场景）

发布日期：2026-11-21　|　交付包：`CricketArena_4.22.3.zip`（379754 字节，SHA256 `096072B1…6EF95A9`）　|　稳定版：`CricketArena_4.21.3_stable.zip`

## 修复
- 准备阶段全程黑底「战斗准备中…」：`WrapStartRound` 在 `Phase = Preparing` 时打开 `SceneVeil`（15 秒兜底），
  准备流程做完 `ApplySceneVisuals` / `SetCharactersVisible(true)` / `PlaySelectedMusic()` 才解除；
- 去掉原来「换场后固定 1.5 秒就撤遮罩」的提前解除（那是露出半成品画面的原因）；
- `ArenaUI` 只做兜底解除，超时会打 `[arena] 场景遮罩兜底解除（phase=…）`。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine`、`tests\conditions` 均 `ALL OK`；
- DLL 407552 字节 SHA256 `C22D54B1…82149E3EE`；稳定版/rollback 仍是 4.21.3。

---

# v4.22.2 开发版（锦标赛每场前回到配置界面）

发布日期：2026-11-21　|　交付包：`CricketArena_4.22.2.zip`（379407 字节，SHA256 `42F17BD3…7A9B5CA5`）　|　稳定版：`CricketArena_4.21.3_stable.zip`

## 修复
- `BeginTournamentMatch()` 不再自动开战（原来 `_autoStart = !squadPreview;`，单人赛会连打）：
  现在每场都先停在配置界面，玩家可以换人 / 调数值 / 加天赋词条助战 / 换场景音乐，点「开  战」才开始；
  同时清 `_startRequested`、`SkipConfigNext`、`_rematchPending`，避免旧标记把配置界面直接跳过。
- 打完一场后：结算界面 8 秒 → `ContinueTournamentIfDue()` → 下一场配置界面。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine`、`tests\conditions` 均 `ALL OK`；
- DLL 407040 字节 SHA256 `19BC5B91…35916A`（dist / release / 游戏 plugins 三处一致）；稳定版/rollback 仍是 4.21.3。

---

# v4.22.1 开发版（修「锦标赛加天赋/词条后卡死在战斗界面」+ 对阵图胜者显示）

发布日期：2026-11-21　|　交付包：`CricketArena_4.22.1.zip`（378854 字节，SHA256 `016A85D9…F0D40BF9`）　|　稳定版：`CricketArena_4.21.3_stable.zip`

## 修复
1. **卡死在战斗准备界面**：准备阶段每帧被界面层把 `Time.timeScale` 压回 0（`_autoStart` 已消费、`Phase` 仍是 `Configuring`），
   血条动画与 `WaitForSeconds` 停住 → 在 `WrapStartRound` 里先把 `Phase` 标成 `ArenaPhase.Preparing`；
2. **血条超时不再只是跳过**：`WaitStatUi` 超时后 `ForceBarInstant` 直接把 `fillAmount` 设为目标比例，
   让游戏自己的 `CombatManager.StartRound`（同样在等这个协程）立刻结束；
3. **timeScale 看门狗**：`TickAutoTimeScale()` 在战斗中出现 `timeScale=0` 超过 1.5 秒（非暂停/查探/枪）时自动恢复倍速；
4. **对阵图胜者显示错误**：单败淘汰列 `x.Slot == (i >> 1)` → `x.Slot == i`。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine`、`tests\conditions` 均 `ALL OK`；
- DLL 407040 字节 SHA256 `BC7A9816…CBDF96EC`（dist / release / 游戏 plugins 三处一致）；稳定版/rollback 仍是 4.21.3 未动。

---

# v4.22.0 开发版（修「点开始比赛后卡在战斗准备界面」）

发布日期：2026-11-21　|　交付包：`CricketArena_4.22.0.zip`　|　稳定版：`CricketArena_4.21.3_stable.zip`

## 根因
`UpdateStat()` 里的血条动画按 `当前值 / 上限(FinalValue)` 做比例；天赋 / 词条 / 装备把上限算成 0
（+∞）或低于当前值（>1）时，`while (fillAmount < newAmount)` 永远不结束（fillAmount 被夹在 0~1），
准备流程停在 `apply: update stat`，无异常、无日志。

## 修复
1. `GuardBarValues()`：上限 < 1 兜底为 1（`SetBaseValue` + `UpdateFinalValue`），当前值夹进上限；
2. `WaitStatUi()` / `WrapStatUi()`：血条刷新加 2 秒超时，超时停止协程并继续准备；
3. 日志新增 `[arena] bars L … R …`，便于确认数值。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine` / `tests\conditions` 均 `ALL OK`；
- DLL 405504 字节 `A0CF8286…14D28BD`；`CricketArena_4.22.0.zip` 377909 字节 `D6DD0B6F…29776D4`。

---

# v4.21.9 开发版（修「锦标赛中途换人 / 加词条助战后比赛打不下去」）

发布日期：2026-11-21　|　交付包：`CricketArena_4.21.9.zip`　|　稳定版：`CricketArena_4.21.3_stable.zip`

## 修复
1. `ChangeBuild()`：锦标赛进行中把 `TPending = false`，配置界面打开时不再「8 秒后自动开下一场」；
2. `ContinueTournamentIfDue()`：`Phase == Configuring` 时不再推进；
3. `OnGameOver()`：锦标赛分支增加 `TMatchStarted` 判定，非赛事对局不写对阵表，结束后自动续赛；
4. `ResumeTournamentWithCurrentBuilds()` + `SyncMatchBuilds()`：把当前配置写进这一场再开打；
5. `TickTournamentWatchdog()`：赛事停住 6 秒自动续上。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine` / `tests\conditions` 均 `ALL OK`；
- DLL 401408 字节 `9D865DE3…0561318`；`CricketArena_4.21.9.zip` 376048 字节 `72472867…279069214`。

---

# v4.21.8 开发版（取消锦标赛设置界面的 1 / 2 / 3 快捷键）

发布日期：2026-11-21　|　交付包：`CricketArena_4.21.8.zip`　|　稳定版：`CricketArena_4.21.3_stable.zip`

## 变更
- 移除 `ArenaUI.cs` 中 `kb.digit1Key / digit2Key / digit3Key → PrepareTournamentSetup(4/8/16)` 三行：
  数字键不再切换锦标赛规模（原来会连带重排已填好的参赛者）。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine` / `tests\conditions` 均 `ALL OK`；
- 实机：设置界面按 1/2/3 无反应；R/Enter/Esc 仍正常。

---

# v4.21.7 开发版（修「锦标赛选人时点到背后的设置」）

发布日期：2026-11-21　|　交付包：`CricketArena_4.21.7.zip`　|　稳定版：`CricketArena_4.21.3_stable.zip`

## 修复
1. `UiTheme.HandleDrag` 开头加 `if (!GUI.enabled) return;`：弹层打开时不再能拖动背景窗口；
2. `ArenaUI.DrawTournamentSetup`：`overlayOpen` 补 `_queueTarget >= 0 || _condBuild != null`；
   新增 `_overlayClosedAt` / `_overlayWasOpen`，弹层关闭后 0.2 秒内禁用背景控件并 `Event.Use()` 掉这次 `MouseUp`；
3. `ArenaUI.ResetUiState()` 复位上述两个新字段。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine` / `tests\conditions` 均 `ALL OK`；
- 实机：锦标赛里点「更换」→ 选人 → 背后的规模/随机填充/赛制不应被改动；弹层打开时拖不动背景窗口。

---

# v4.21.6 开发版（修「开启繁体后部分文字丢失」）

发布日期：2026-11-21　|　交付包：`CricketArena_4.21.6.zip`　|　稳定版：`CricketArena_4.21.3_stable.zip`

## 根因
`UiLang.T()` 里逐字转换时，第一个被替换的字之前的原文没有拷贝进结果：
`字体缩放 → 體縮放`、`界面设置 → 設置`、`默认 1.0 → 認 1.0`、`全部类型（推荐）→ 類型（推薦）`。
截图里那些「缺字」都是这样丢掉的，与字体无关。

## 修复
1. `T()` 建 StringBuilder 时先 `sb.Append(s, 0, i)` 拷贝前缀；
2. 新增 `UiTheme.SetLanguage(bool)`：语言真的切换时才重选字体 + 重建样式，
   `Ensure()` 不再每帧比较 `UiLang.Traditional`（日志里 `[lang] …繁体/简体` 每帧交替的问题消失）。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine` / `tests\conditions` 均 `ALL OK`；
- 离线回归 `probe/lang_verify2.txt`：43 组界面文案长度不变、繁体幂等，`bad=0`；
- 实机：切「繁體中文」后所有面板文字完整，不再出现「體縮放/認 1.0」这类丢字。

---

# v4.21.5 开发版（修复繁体缺字导致文字丢失）

发布日期：2026-11-21　|　交付包：`CricketArena_4.21.5.zip`（374316 字节，SHA256 `10BAD7DE…70E21CC`）
DLL：399872 字节，SHA256 `5216196E…A768269F`　|　稳定版仍为 4.21.3（回退 DLL `2A32C949…AF0161CB` 未动）

## 修复
1. 开「繁體中文」后部分文字丢失 —— 根因是**字体缺字**：Unity 的字体没有该字形时直接画空白；
2. 新增 `UiTheme.PickFont(bool traditional)`：用 `Font.HasCharacter`（反射调用，老版本没有该 API 时按「有字」处理）
   逐字检查 `UiLang.ProbeChars()` 的样本（441 个映射目标字 + 全量表每 23 字抽样 + 常用繁体字），
   游戏自带字体按名称打分优先（`SourceHanSerifTC` 6 分 > `SourceHanSerif` 5 > `DFT` 3 > `TC`/`Han` 2），
   全都不通过就退回 `Font.CreateDynamicFontFromOSFont`（PMingLiU/MingLiU/Microsoft JhengHei/Microsoft YaHei/SimHei/SimSun）；
3. `UiTheme.Ensure()` 每帧检查 `_fontTraditional != UiLang.Traditional`，变化时重选字体并 `Build()`（`_derived` 缓存清理）；
4. 新增字体诊断日志：无缺字 `[lang] 界面字体 = <名字>（繁體，无缺字）`；有缺字则警告并列出最多 16 个缺字。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine`、`tests\conditions` 均 `ALL OK`；
- 实机切「繁體中文」后看 `BepInEx\LogOutput.log` 里那行 `[lang] 界面字体 = …`：应为「无缺字」。

---

# v4.21.4 开发版（界面简繁切换）

发布日期：2026-11-21　|　交付包：`CricketArena_4.21.4.zip`（360241 字节，SHA256 `832366E0…89AC476`）
DLL：397312 字节，SHA256 `4F8DCA53…4FF659F`　|　稳定版仍为 4.21.3（回退 DLL `2A32C949…AF0161CB` 未动）

## 新增
1. 界面设置面板顶部新增「界面语言：简体中文 / 繁體中文」，点击即时生效，写入 `ui.cfg` 的 `lang=t/s`；
2. 新增 `CricketArena/UiLang.cs`（转换表 + `T()`）与 `CricketArena/UiLang.Patch.cs`
   （Harmony 前缀拦 `GUI.Label/Button/Box` 的 string 与 GUIContent 重载，仅在 `UiLang.Active` 时转换）。

## 实现要点
- 只在 `ArenaOverlay.OnGUI` 自绘期间置 `UiLang.Active = true`，`finally` 还原：同帧其它 MOD、游戏原版 IMGUI 不受影响；
- 表用 OpenCC `s2tw` 生成：本 MOD 字符串按整串转换与逐字对齐做多数表决（441 字），
  一简对多繁用人工词表（45 条：`家伙→傢夥`、`一只→一隻`、`制作→製作`、`复制→複製`、`重复→重複`、`准备→準備`、
  `销毁→銷毀`、`只准→只准`…），再加 2782 字全量兜底覆盖游戏里的人名与天赋名；
- 转换幂等（繁体串再过一遍不变），不会二次变形；不改存档、角色 key、配置键与日志。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine`、`tests\conditions` 均 `ALL OK`；
- 离线校验 52 组样例（`probe/lang_verify.txt`）：`只准嘴攻→只准嘴攻`、`销毁→銷毀`、`银两→銀兩`、
  `装备页显示→裝備頁顯示`、`武学 3 门／12 级→武學 3 門／12 級`、人名 `无相祖师→無相祖師`、`慕容追风→慕容追風`，
  non-idempotent = 0。

---

# v4.21.3 正式稳定版（晋升）

发布日期：2026-11-20　|　稳定包：`CricketArena_4.21.3_stable.zip`　|　回退目标：本版

- `release\rollback\CricketArena.dll` 已更新为 4.21.3（SHA256 `2A32C949…AF0161CB`，361984 字节）；
- `rollback.ps1` 顶部文字改为 v4.21.3；
- 稳定包 `CricketArena_4.21.3_stable.zip`，内容与开发包 `CricketArena_4.21.3.zip` 完全一致；
- 旧稳定版 4.17.5 备份在 `D:\lomcricket\_stable_backup_4.17.5\`。

4.21.3 相对 4.17.5 的主要变化：装备页（原版开发装备直连战斗）、武学授予天赋、天赋上限可调、
移除爬塔模式、规则修饰与战报、咖啡伴侣共存修整、存档拦截改为竞技场内动态挂载、
修复「从竞技场返回后标题一直读取中」。

---

# v4.21.3 开发版（彻底修复「从竞技场返回后标题一直读取中」）

发布日期：2026-11-20　|　交付包：`CricketArena_4.21.3.zip`　|　稳定版：本版（已晋升，见上）

## 修复
1. **存档异常打断原版战斗初始化**：`CombatManager.Start` 开头调用 `SaveSystem.AutoSaveBattleData()`，
   竞技场里这次存档必然失败（无存档 → `PlayerStatManagerData.Save` 空引用；已读档 → `ShopDatabase.Save` 空引用），
   异常使 `Start` 协程中断，后续 `_round.Reset()` 等全部跳过。
   4.21.1/4.21.2 的「已读档就跳过拦截」判定被实测否决 → 现在**竞技场内始终拦截 6 个存档入口**。
2. **Loading1 场景残留**：返回标题前先 `CleanupLoadingScenes("before-title")`（卸载所有 Loading1/Loading 并清空
   `SceneController._currentLoadingScene`），切到 Title 后再延迟清理一次（`after-title`），避免「讀取中」永久盖住标题。
3. `LeaveArena()` 改走 `Plugin.Instance.StartCoroutine(LeaveToTitle())`，异常时回退直接 `LoadNewScene("Title")`。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine`、`tests\conditions` 均 ALL OK；
- 实机：进竞技场 → 打架 → 返回标题，标题正常显示并可点；`BepInEx/LogOutput.log` 中不再出现
  `AutoSaveBattleData ← CombatManager.Start` 的空引用堆栈。

---

# v4.21.2 开发版（修复「从竞技场返回标题画面卡住」）

发布日期：2026-11-20　|　交付包：`CricketArena_4.21.2.zip`　|　稳定版：`CricketArena_4.17.5_stable.zip`（回退目标 = 4.17.5）

## 缺陷（4.21.1 回归）
在选人界面「退出 → 确定返回」后标题画面卡住/黑屏。`Player.log` 栈：
`NullReferenceException at PlayerStatManagerData.Save ← SaveSystem.CreateSaveData ← AutoSaveData ← AutoSaveBattleData ← CombatManager.Start`。

## 根因
4.21.1 用 `_gameTimeData` 是否为空判断「已读档」，但它启动时就有值；真正为空的是
`_gameTimeData.GameTime`（新游戏/读档时才 `new GameTime(...)`，`PlayerStatManagerData.cs:353`），
而 `Save()` 第一行 `gameSave.CurrentYear = _gameTimeData.GameTime.Year`（`:772`）就空引用。
于是：判定错成「已读档」→ 不挂写档拦截 → 咖啡伴侣闸门在 `ExecuteSaveData`（太晚）→ `CombatManager.Start` 协程被打断
→ 战斗场景初始化不完整 → 离开后标题卡住。

## 修复
1. `Plugin.GameDataLoaded()` 改判 `_gameTimeData.GameTime != null`；
2. 新增 `Patch_PlayerStatSave`：竞技场内跳过 `PlayerStatManagerData.Save`（咖啡伴侣不补此方法，无双边冲突）；
3. 泛型定义方法不再尝试补丁（`FindPatchableMethod` 返回 null），消除 `IL Compile Error`。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine` / `tests\conditions` 均 `ALL OK`；
- 实机：标题 → P → 选人 → 退出 → 确定返回，应正常回到原版标题；`Player.log` 不再出现该 NullReferenceException；
  咖啡伴侣冲突提示仍只剩 `CombatManager.GameOver` 一处。

---

# v4.21.1 开发版（修掉日志里的警告）

发布日期：2026-11-20　|　交付包：`CricketArena_4.21.1.zip`　|　稳定版：`CricketArena_4.17.5_stable.zip`（回退目标 = 4.17.5）

## 修复
1. HarmonyX 警告「You should only patch implemented methods/constructors」：
   `TrySilenceEvent` 按名字命中了泛型具体化 `GenericGameEvent<MartialModifyStat>` 上的方法；
   新增 `Plugin.FindPatchableMethod`，改补泛型定义上 `MetadataToken` 相同的方法。
2. 与咖啡伴侣的冲突提示（原「5 处 SaveSystem」）：新增 `Plugin.GameDataLoaded()`；
   `SetSaveGuard` 在「已读档 + 咖啡伴侣写盘闸门在线」时跳过自己补丁 SaveSystem，
   未读档（从标题直接进竞技场，原版存档会空引用）时才补。`CombatManager.GameOver` 1 处冲突保留。
3. `UiTheme.Hint` 缓存样式替换 8 处每帧 `new GUIStyle(UiTheme.Small) { wordWrap = true }`。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine` / `tests\conditions` 均 `ALL OK`；
- 实机：`BepInEx/LogOutput.log` 不再有 HarmonyX 泛型补丁警告；咖啡伴侣日志「检测到冲突的 Mod」应只剩
  `CombatManager.GameOver`；进竞技场打一场后确认存档未被写入（文件时间不变）。

---

# v4.21.0 开发版（移除爬塔模式）

发布日期：2026-11-19　|　交付包：`CricketArena_4.21.0.zip`　|　稳定版：`CricketArena_4.17.5_stable.zip`（回退目标 = 4.17.5）

## 变更
1. 删除爬塔相关源码：`ArenaRuntime.Tower.cs`、`ArenaRuntime.TowerMap.cs`、`ArenaUI.TowerMap.cs`；
2. `ArenaUI.cs`：右上角「爬塔」按钮移除，`supRight` 从 `xMax-366` 收到 `xMax-266`；
   `modalOpen` 只保留 `_rulesPanel`；面板分发删掉 `DrawTowerPoolPanel/DrawTowerPanel/DrawTowerMapOverlay`；
   `DrawResult` 删掉「地图早退」与「爬塔结算」两个分支，高度回到 `TournamentActive ? 640 : 360`；
   `ResetUiState` 删掉 `_towerMapPanel/_towerMapFocus/_towerMapScrollY` 复位；
3. `ArenaUI.Rules.cs`：删除 `DrawTowerPanel / DrawTowerPoolPanel / DrawTowerResult` 与 `_towerPanel / _towerPoolPanel / _towerPoolScroll`；
4. `ArenaRuntime.cs`：删掉 `TowerOnBattleEnd(win)` 调用；`Plugin.cs`：删掉 `ArenaRuntime.TowerLoad()`；
5. 游戏目录里的 `tower.txt` 已删除，不再生成。

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` / `tests\conditions` 均 `ALL OK`；
- 实机：主界面右上角只有「规则」「界面」；单场 / 连战 / 小队 / 锦标赛 / 规则 / 战报全部照旧。

---

# v4.20.3 开发版（爬塔地图界面重画 + 对手强度重做）

发布日期：2026-11-19　|　交付包：`CricketArena_4.20.3.zip`　|　稳定版：`CricketArena_4.17.5_stable.zip`（回退目标 = 4.17.5）

## 界面
1. `DrawTowerMapOverlay` 窗口改为 `Min(1130, vw-24) × Min(830, vh-20)`，地图区与侧栏按比例分配；
2. `DrawTowerMapBoard`：`step = Clamp((area.height - 60) / (layers - 1), 34, 84)`、`size = Clamp(step*0.58, 28, 44)`、
   `maxScroll = contentH - area.height`；层数少时一屏排满不滚动，层数多时滚轮翻页，最底层不再被裁；
3. 连线：`TowerRectEdge(rect, toward)` 取边缘交点外推 3px，`TowerLine()` 画实线（走过 = 金色 2.5px，未走 = 深灰 2px）；
   每层加一条 alpha 0.05 的淡横线，层号贴在左侧；
4. `DrawTowerMapSide`：图例 7 行、位置、`TowerStatus`、银两、`此行对手 +N%` 全部用 `CalcHeight` 动态高度，
   提示文字只占「图例底 → 按钮上沿」的剩余高度，按钮贴底（`稍后再来` / `放弃本次爬塔`）。

## 平衡
5. 删除 `TowerBaseMult{0.85,1.00,1.18,1.35}` 与 `TowerGrowthPer{1.04,1.06,1.09,1.12}`（指数成长在 50 层时严重失衡）；
6. 新增 `TowerStartRatio{0.75,0.85,0.95,1.05}` / `TowerEndRatio{1.00,1.20,1.40,1.65}`，
   `climb = (floor-1)/(TowerFloors-1)`、`ratio = Lerp(start, end, climb)`，精英 `+0.08`、Boss `+0.18`；
7. 新增 `TowerBuildPower(FighterBuild)`（`hp + def*3 + str*2 + sta*1.5 + 剑/拳/兵/内`，读取 `Overrides`，不含天赋/装备）与
   `TowerHeroPowerStart`（`tower.txt` 的 `p0=`），`grown = sqrt(max(1, heroNow / TowerHeroPowerStart))`——
   玩家每层加点后对手只按 0.5 次方跟随，加强始终是净赚；
8. 爬塔面板难度说明同步改成「按当前战力换算」的描述，高度用 `CalcHeight` 自适应，不再压住下面的行。

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` / `tests\conditions` 均 `ALL OK`；
- 实机：开爬塔 → 地图一屏排满、连线贴方块边缘、侧栏文字完整；逐层打上去看难度曲线是否线性上升。

---

# v4.20.2 开发版（爬塔：14 种事件 / 对手随机 / 银两）

发布日期：2026-11-19　|　交付包：`CricketArena_4.20.2.zip`　|　稳定版：`CricketArena_4.17.5_stable.zip`（回退目标 = 4.17.5）

## 新增
1. 事件从 5 种扩展到 14 种（`ArenaRuntime.TowerMap.cs` `TowerEventOpen()`，`public const int TowerEventCount = 14`）：
   破庙躲雨 / 黑店 / 山贼拦路 / 江湖郎中 / 林中野兽 / 无名高人 / 废弃镖局 / 竹林隐士 / 阴雨客栈；
2. 江湖赌局增加「押 20（稳一点）」，三种选项；
3. `TowerEnemyBonusPct`（本次爬塔对手 +N%，存 `bonus=`），事件代价走它，`TowerMapBuild()` 里清零。

## 修复
- **每层对手固定**：`TowerEnemy` 原来 `idx = RoundToInt(f*(count-1))` 直接取强度排序后的固定下标，
  每局同一层永远是同一个人。现在用 `pickRnd = new System.Random(TowerSeed*733 + floor*6151 + (int)TowerCurNodeType*97 + 29)`
  在 `idx ± window`（`window = Clamp(pool.Count/5,1,3)`）里两次抽样取更接近档位的那个，并用 `TowerLastEnemy` 避免连续两层撞人；
  送天赋/装备的随机源也改为 `TowerSeed*101 + floor*7919 + (int)TowerCurNodeType*37 + 13`。

## 改名
- 金币 → 银两（界面/事件文字全部替换；存档键仍为 `gold=`，旧档可直接读）。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine` / `tests\conditions` 均 `ALL OK`；
- 实机：连开两局爬塔，同一层对手应不同；事件应出现新的 9 种之一。

---

# v4.20.1 开发版（爬塔地图连线重做 + 流程修复）

发布日期：2026-11-19　|　交付包：`CricketArena_4.20.1.zip`　|　稳定版：`CricketArena_4.17.5_stable.zip`（回退目标 = 4.17.5）

## 修复
1. 连线交叉成「一团乱」：`TowerMapBuild` 改为按横向比例把相邻两层切成连续、不重叠的区间对接
   （`cn <= nn` / `cn > nn` 两支，用 `cut[]` 边界 + 前向后向修正），一个节点最多 2 条出边，零交叉；
2. 相邻两层节点数最多差 1（`prevCount` 平滑，Boss 前一层收窄为 2），地图结构更整齐；
3. 地图虚线两端各缩短 27px，不再压在节点方块上；
4. `TowerPickNode` 的休整/宝箱分支补 `TowerShowResult = false`，加点面板得以显示；
5. 地图 overlay 的子面板改为 `TowerShopNodeOpen()` / `TowerEventNodeOpen()` / `TowerDraftPending && TowerMapStep` 判定，
   商店买空仍显示「货架空了 + 离开」，事件送的加点走地图加点面板；
6. 新增 `TowerBusy()`：子面板开着时地图不响应点击、不给「关闭 / 稍后再来」，避免留下半截状态；
   结算阶段（`Phase == ArenaPhase.Finished`）也不显示这两个按钮；
7. 加点候选为空时面板给「继续」按钮（`TowerNodeDone`）兜底，避免死局。

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` / `tests\conditions` 均 `ALL OK`；
- 连线算法用 Python 复刻穷举校验：`cn,nn ∈ 1..8` 全覆盖 + 无交叉，3000 组随机 3~50 层地图全部可达；
- 实机：开始爬塔 → 地图连线应整齐不交叉 → 依次点战斗/商店/事件/休整/宝箱 → 走到 Boss 通关。

---

# v4.20.0 开发版（爬塔改成地图分支模式）

发布日期：2026-11-19　|　交付包：`CricketArena_4.20.0.zip`　|　稳定版：`CricketArena_4.17.5_stable.zip`（回退目标 = 4.17.5）

## 新增：杀戮尖塔式爬塔地图
- `ArenaRuntime.TowerMap.cs`：`TowerNodeType{Battle,Elite,Shop,Event,Rest,Treasure,Boss}`、`TowerNode{Layer,Index,Type,Next}`、
  `TowerMap`/`TowerLayer`/`TowerNodeIndex`/`TowerGold`/`TowerCleared`/`TowerMapStep`、`TowerMapBuild()`（层 0 三选一、每层 2~4 个节点、最后一层 Boss，
  `TowerSeed*17+3` 决定形状）、`TowerNodeReachable/PickNode/NodeDone`、`TowerShop*`（3 件，价格随层数）、`TowerEvent*`（5 个事件各 2 个选项）、
  `TowerMapSerialize/Parse`（tower.txt `map=`）。
- `ArenaUI.TowerMap.cs`：`DrawTowerMapOverlay()` 全屏地图（虚线连线、可达/已过/当前节点着色、滚轮翻层、右侧图例与金币）+ 商店/事件/休整宝箱子面板。
- 战斗奖励：胜利给金币（普通 `32+层*8`、精英 `70+层*12`、Boss 160），精英多 1 个加点选项；休整 +1、宝箱 +2（上限 7）。
- 精英/Boss 敌人额外 ×1.22 / ×1.45 强度。
- 接线：右上按钮在爬塔进行中变「爬塔地图」；`TowerStartNew`/`TowerResume` 都先进地图；结算界面 `TowerMapStep` 时直接画地图。

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` / `tests\conditions` 均 `ALL OK`；
- 实机：开始爬塔 → 地图选战斗节点 → 打赢拿金币 + 三选一 → 回地图选商店/事件/休整 → 走到 Boss 通关。

---

# v4.19.7 开发版（爬塔界面重排版）

发布日期：2026-11-19　|　交付包：`CricketArena_4.19.7.zip`　|　稳定版：`CricketArena_4.17.5_stable.zip`（回退目标 = 4.17.5）

## 修复
1. 爬塔面板标题过长被窗口右边缘裁掉 → 拆成「爬塔敌人属性（百分比 50~300）」+ 右侧「每层奖励：2 / 3 / 4 / 5 选 1（按难度）」两段；
2. 底部说明原来被 `Mathf.Min(yHint, win.yMax-116)` 往上夹，反而压在「开始新爬塔 / 继续上次进度」上、第三行被裁 →
   改为固定贴底 `win.yMax-112`、高 80、`wordWrap`，与按钮不再抢位置；
3. 按钮宽度：「继承上次增强（推荐）」230、难度按钮 104×4、`-`/`+` 44、「开始新爬塔 / 继续上次进度」176×2，文字全部完整。

## 参数
- 窗口 `h = Min(640, vh-24)`、`w = Min(700, vw-40)`；行距 34（属性三行）/ 38（其它行）。

## 验证
- `dotnet build` 0 警告 0 错误；`tests\engine` / `tests\conditions` 均 ALL OK；
- 实机：打开爬塔面板 → 标题行完整、底部两行说明完整显示、所有按钮文字无裁切；矮屏也不重叠。

---

# v4.19.6 开发版（面板排版 + 偏执毅力次数）

发布日期：2026-11-19　|　交付包：`CricketArena_4.19.6.zip`　|　稳定版：`CricketArena_4.17.5_stable.zip`（回退目标 = 4.17.5）

## 修复
1. 爬塔面板 / 规则面板底部说明被窗口下边缘裁掉：说明改为贴底两行、高度预留，`关闭` 固定右下角；规则面板高度 380 → 400。
2. 词条「偏执」（S148）不再只依赖 `AddStateEffect` 叠加：毅力 `B4104` 是 `次數` 型（`RemainRounds` 即次数，触发后 -1），
   叠加未真正发生时直接补足到「原次数 + 3」，并 `UI.UpdateEffect()` 刷新图标；日志输出次数变化。

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` / `tests\conditions` 均 ALL OK；
- 实机：配「偏执」后进战斗，日志应出现「毅力次数 1 → 4（叠加 3 次，兜底补足）」，可连续 4 次免死。

---

# v4.19.5 开发版（文字遮挡 / 面板误触 / 每局奖励固定）

发布日期：2026-11-19　|　交付包：`CricketArena_4.19.5.zip`　|　稳定版：`CricketArena_4.17.5_stable.zip`（回退目标 = 4.17.5）

## 修复
1. 爬塔面板「进度保存在 …tower.txt」与规则面板「战报会写到 …」不再被「关闭」按钮挡住；
2. `DrawConfig` 的 `modalOpen` 补上 `_rulesPanel/_towerPanel/_towerPoolPanel`，爬塔/规则/对手池面板打开时禁用底层选人界面，
   解决「点面板里的按钮会误触背景角色选择」；
3. `TowerBuildOptions()` 的随机源由「仅层数」改为「本次爬塔种子 + 层数」，`TowerStartNew()` 每次重掷 `TowerSeed`（存 `seed=`），
   每局奖励不再完全一样，同一层仍稳定。

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` / `tests\conditions` 均 ALL OK；
- DLL 375296 字节 SHA256 `3F2C0D3F…042CB1C`；zip `402FE7E5…BFEDB68`。

---

# v4.19.4 开发版（爬塔继承上次增强 / 完全重新开始）

发布日期：2026-11-19　|　交付包：`CricketArena_4.19.4.zip`　|　稳定版：`CricketArena_4.17.5_stable.zip`（回退目标 = 4.17.5）

## 新增
1. 爬塔面板「重新爬塔」切换：`TowerCarryOver`（`SetTowerCarryOver`），默认「继承上次增强」；
2. `TowerOrigin` + tower.txt `origin=`：记录上次爬塔开始前的配置，供「完全重新开始」使用；
3. `Plugin.Awake` 调 `ArenaRuntime.TowerLoad()`，启动即恢复爬塔设置。

## 修复
- `TowerStartNew()` 原来固定用 `LeftBuild`，而 `TowerStartFloor()` 会把 LeftBuild 换成爬塔角色，
  导致爬塔结束后左侧配置被永久覆盖、无法真正「重新开始」；
  现在 `CleanLeft()` 在 LeftBuild == TowerHero 时退回 `TowerOrigin`，且 `TowerRestoreLeft()` 在通关/失败/放弃后还原。

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` / `tests\conditions` 均 ALL OK；
- DLL 375296 字节 SHA256 `EDB2589D…3C67A885`；zip `CCC14DC6…CC81B1FB`。

---

# v4.19.3 开发版（爬塔奖励随难度 / 对手池 / 自动下一项修复）

发布日期：2026-11-19　|　交付包：`CricketArena_4.19.3.zip`　|　稳定版：`CricketArena_4.17.5_stable.zip`（回退目标 = 4.17.5）

## 新增
1. `TowerOptionCount = 2 + 难度`：简单 2 选 1 / 普通 3 选 1 / 困难 4 选 1 / 噩梦 5 选 1；
2. `TowerPool`（指定对手池）：`TowerPoolToggle/Clear/Label`，爬塔面板「编辑对手池」，
   `TowerEnemy` 只从池内挑选（空 = 全部角色），存 `tower.txt` 的 `pool=a;b`。

## 修复
- `AdvanceAutoNext()`（场景/音乐「自动下一项」）从 `OnGameOver` 末尾挪到开头：
  连战 / 小队 / 锦标赛 / 爬塔这些会提前 `return` 的模式现在也会推进。

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` / `tests\conditions` 均 ALL OK；
- 实机：场景选择里开「自动下一项」→ 连战/锦标赛打完后自动换背景；噩梦难度每层给 5 个加点选项。

---

# v4.19.2 开发版（爬塔完善：难度 / 敌人属性 / 流程修复）

发布日期：2026-11-19　|　交付包：`CricketArena_4.19.2.zip`　|　稳定版：`CricketArena_4.17.5_stable.zip`（回退目标 = 4.17.5）

## 新增
1. `TowerDifficulty`（简单/普通/困难/噩梦），基础倍率 0.85/1.00/1.18/1.35，每层成长 1.04/1.06/1.09/1.12；
2. `TowerEnemyHpPct / TowerEnemyAtkPct / TowerEnemyDefPct`（50~300%），在爬塔面板设置；
   实际倍率 = 难度基础 × 成长^层 × 百分比；
3. 以上与层数、当前层、最高层一起写进 `tower.txt`。

## 修复
- **准备界面一闪战斗场景**：`TowerStartFloor()` 的启动序列改为与 `Rematch()` 一致（`ReloadCombat()` 前后各设一次
  `_autoStart/SkipConfigNext/_rematchPending`），并删除 `TowerReturnPending` 与 `Update()` 里的自动 `ChangeBuild()`；
- **打完一层跳出选人界面**：改为在结算界面直接渲染爬塔结果——过关给三选一按钮（`DrawTowerResult`），
  失败/通关给「返回配置 / 再爬一次」，不再离开战斗场景。

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` / `tests\conditions` 均 ALL OK；
- 实机：爬塔第 1 层打完 → 结算界面直接出现三选一 → 选完立刻进第 2 层（不再闪回配置界面）。

---

# v4.19.1 开发版（修复底部文字与控件重叠）

发布日期：2026-11-18　|　交付包：`CricketArena_4.19.1.zip`　|　稳定版：`CricketArena_4.17.5_stable.zip`（回退目标 = 4.17.5）

## 修复
- 主界面底部状态提示（如「装备页：显示全部类型」）与「助战上限」步进器叠字：状态行改为独立一整行（最底部，横跨窗口）；
- 侧栏底部 `bottom` 与按钮行 `by` 同步上移，腾出状态行空间；
- 「助战上限」组窄窗口下自动左移，避开右上「爬塔/规则/界面」按钮。

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` / `tests\conditions` 均 ALL OK；
- 实机：切换任意开关（如装备页显示范围）后，底部提示应单独一行、不与任何控件重叠。

---

# v4.19.0 开发版（循环赛 / 规则修饰符 / 战报 CSV / 爬塔）

发布日期：2026-11-18　|　交付包：`CricketArena_4.19.0.zip`　|　稳定版：`CricketArena_4.17.5_stable.zip`（回退目标 = 4.17.5）

## 新增
1. **循环赛**：`TournamentFormat.RoundRobin`；`BuildRoundRobin()` 用 circle 法生成单循环赛程（n(n-1)/2 场），
   `Next()/Report()` 复用瑞士轮的积分逻辑，积分表复用 `DrawSwissTable`（显示每轮对手）；
2. **规则修饰符**：`ArenaRuleFlags`（禁绝招/禁备揍/禁捅人/禁暗器/禁嘴攻/只准嘴攻），
   `PickWeightedAction` 过滤被禁动作，`ApplyRules` 在左右两边的自动出招处兜底；ui.cfg `rules` 持久化；
3. **战报 CSV**：`ArenaRuntime.Report.cs`，`WrapStartRound` 重置、`ActionRoundHandle` 每回合快照、
   出招处记动作、`OnGameOver` 写 `reports/battle_日期.csv`；
4. **爬塔**：`ArenaRuntime.Tower.cs`（层数 3~50、按强度递增选对手、每层 +6%、每 2 层天赋 / 每 3 层装备、
   三选一加点、`tower.txt` 独立存档）+ `ArenaUI.Rules.cs`（规则面板、爬塔面板）；
   过关后自动回到配置界面弹加点。
5. 三局两胜 BO3/BO5 与随机配置为原有功能，本次未改。

## 验证
- `dotnet build` 0 错误 0 警告；
- `tests\engine` 新增循环赛场次/对局数/积分断言，`ALL OK`；`tests\conditions` `ALL OK`。

---

# v4.18.6 开发版（装备页精简 + 默认全部类型）

发布日期：2026-11-18　|　交付包：`CricketArena_4.18.6.zip`　|　稳定版：`CricketArena_4.17.5_stable.zip`（回退目标 = 4.17.5）

## 变更
- `DrawEquipList` 第二行去掉原版简介，只显示「效果：…」；
- `ArenaData.ShowAllEquipTypes` 默认 `true`（全部类型）；「界面」设置可切「仅常用类型」（防具 + 暗器 + 陷阱）；
- 设置面板文案同步（全部类型（推荐）/ 仅常用类型）。

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` / `tests\conditions` 均 ALL OK；
- 实机：装备页只剩名字/类型/等级/效果；切换开关后只保留常用类型。

---

# v4.18.5 开发版（装备的战斗专用词条接上数值）

发布日期：2026-11-18　|　交付包：`CricketArena_4.18.5.zip`　|　稳定版：`CricketArena_4.17.5_stable.zip`（回退目标 = 4.17.5）

## 修复
- 装备声明数值此前只映射到基础属性，`血毒 / 神经毒 / 捅人伤害 / 备揍减免 / 暗器伤害 / 命中 / 骰子` 等词条被跳过；
- 现在映射到真正参与战斗计算的字段：
  `WeaponPoisonValue`、`WeaponParalyzedValue`、`AttackDamageAddition`、`DefenceAddition`、
  `WeaponDamageAddition`、`WeaponHitAddition`、`WeaponDiceAddition`、`AttackDiceAddition`；
- 新增 `DeclaredMatchOrder`：特定词优先于泛用词（神经毒 vs 毒、暗器伤害 vs 暗器、抗毒/抗麻 vs 毒/麻）；
- 装备页默认范围改为「防具 + 暗器·平射/抛射 + 陷阱」（按实测可正常生效），其余在「界面」里切「全部类型（实验）」；
- debug 新增逐条关系诊断：`[equip] 关系 <key>："<效果文字>" 值=… → 识别=<属性>`。

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` / `tests\conditions` 均 ALL OK；
- 实机：给角色选一件带「血毒/捅人伤害/备揍减免」的装备，战斗中应能看到毒伤/伤害/减免变化；
  debug 日志里的「→ 识别=」应与预期一致。

---

# v4.18.4 开发版（气力只改上限 + 装备页默认仅防具）

发布日期：2026-11-18　|　交付包：`CricketArena_4.18.4.zip`　|　稳定版：`CricketArena_4.17.5_stable.zip`（回退目标 = 4.17.5）

## 变更
1. **气力覆盖语义**：`ApplyOverrides` 的 `"mp"` 从「上限+默认+开局一起设」改为**只设上限**；
   开局气力沿用角色默认（≤0 时取上限 1/3），超出上限自动夹取；数值页标签改为「气力上限」；
2. **装备页默认只显示防具**（`ArenaData.ShowAllEquipTypes=false`）：
   防具走「等级 → 旗标 → 战斗数值」稳定生效；武器/暗器/陷阱/制毒属于武器预制体行为，竞技场无法套用；
   「界面」设置新增「装备页显示」切换（仅防具（推荐）/ 全部类型（实验）），写入 `ui.cfg` 的 `equipall`；
3. 声明数值新增「毒/麻痹」→ `WeaponPoisonValue` / `WeaponParalyzedValue` 的兜底映射。

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` / `tests\conditions` 均 ALL OK；
- 实机：数值页把气力上限设为 100 → 开局气力不再是 100（保持角色默认）；装备页只出现防具；
  「界面」里切到「全部类型（实验）」后其它类型重新出现。

---

# v4.18.3 开发版（修复准备界面卡死 + 非防具类装备生效）

发布日期：2026-11-18　|　交付包：`CricketArena_4.18.3.zip`　|　稳定版：`CricketArena_4.17.5_stable.zip`（回退目标 = 4.17.5）

## 修复 1：进入战斗准备界面卡死
- `EnsureEquipCatalog()` 被 OnGUI 每帧调用，目录为空时每帧全量 `Resources.FindObjectsOfTypeAll<UpgradeItemData>()`，
  现改为最多 3 次、间隔 2 秒；
- 目录构建时逐件求值 `EquipEffectText` 的开销移除，过滤改到列表构建（`ListCached` 缓存）；
- `Snapshot.CaptureUpgradeItems()` 只记被选中的装备（不再全量扫所有装备资产）。

## 修复 2：除防具外的装备不生效
- 装备加成有两套来源：等级→旗标→战斗数值（防具），以及装备自身声明的「决斗关联数值」（武器/暗器）；
- 新增 `ApplyEquipDeclared()`：按等级把声明数值算出来并按效果文字识别属性名，只在游戏管线增量为 0 时补入；
- 统一算法：`result = 基线 + equipDelta + 声明数值`，赵活与 NPC 同规则；debug 日志
  `[equip] 声明数值补入 <装备>：<文字> = <值>`、`[arena] 装备增量 <角色>：…`。

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` / `tests\conditions` 均 ALL OK；
- 实机：进战斗准备界面应立即响应（不再卡）；给角色选武器/暗器类装备后数值框应有变化；
  装备页只保留有数值效果的装备。

---

# v4.18.2 开发版（装备对所有角色生效 + 只列有数值效果的装备）

发布日期：2026-11-18　|　交付包：`CricketArena_4.18.2.zip`　|　稳定版：`CricketArena_4.17.5_stable.zip`（回退目标 = 4.17.5）

## 修复
1. **NPC 吃不到装备加成**：装备走全局（玩家）数值管线，NPC 的体力/气力最后会被 `baseStat` 覆盖，
   所以之前只有赵活有效。现在 `Compute` 里对非赵活角色先算「不带装备」的基线（`baseScratch`），
   再算「带装备」的数值，取差值 `equipDelta`，在血量/气力池覆盖之后统一加到结果上；
   日志（debug）会打印 `[arena] 装备增量 <角色>：体力+80 防御+12`；
2. **武器/暗器类装备无效果**：这类装备在原版决斗里靠武器预制体（`WeaponReferenceData`）起作用，
   竞技场不重建武器，改装备状态无效。装备目录现在只保留「决斗里有数值效果」的装备
   （用 `ArenaData.EquipEffectText` 判断），日志写 `跳过无决斗数值的 N 件`；
3. 零增量兜底：选上装备但数值完全没变时，日志给一次 `[arena] 装备「XXX」在这次决斗里没有产生任何数值变化`；
4. 装备页空列表时显示提示文字（资产未加载 / 无有数值效果的装备）。

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` / `tests\conditions` 均 ALL OK；
- 实机待验：给一个 NPC 选乌蚕宝衣 → 该 NPC 的数值框体力/防御应变高；装备页不再出现暗器/陷阱类；
  日志 `[equip] 装备目录：N 件（新增 N，跳过无决斗数值的 M 件）`。

---

# v4.18.1 开发版（修复装备效果不生效 + 列表显示效果）

发布日期：2026-11-18　|　交付包：`CricketArena_4.18.1.zip`　|　稳定版：`CricketArena_4.17.5_stable.zip`（回退目标 = 4.17.5）

## 修复
- 装备加成走的是「等级 → 旗标 → 战斗数值曲线」：`UpgradeItemLevel.ModifyFlag()` 才真正改旗标；
  4.18.0 只改了 `CurrentLevel`/当前装备 key，所以防具不加血量、属性也不变；
- 新增 `ApplyEquipFlags()`：按选中等级逐级套用 `ModifyFlag()`；
- `Snapshot.TrackFlag()` 记录被改旗标的 `FlagData.State`，`Restore()` 里还原（不污染存档进度）；
- 装备列表第二行显示「效果：…」（装备自己的决斗关联数值按等级换算 + 本地化模板），后面接原版说明；
  结果按 (key, level) 缓存，不额外增加每帧开销。

## 诊断（debug.flag）
- `[equip] <key> LvN 旗标 <flag>=<value>`
- `[equip] 战斗加成 _playerXXX 第N组 <ConvertType> flag=… / item=…`
- `[equip] stat <StatType> flag=… / item=…`（GameStat 自己的加成集合）

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` / `tests\conditions` 均 ALL OK；
- 实机待验：给角色选乌蚕宝衣（满级），看「数值」里 体力/防御 是否变化；退出竞技场后查看旗标进度未被改动。

---

# v4.18.0 开发版（选人界面新增「装备」页）

发布日期：2026-11-18　|　交付包：`CricketArena_4.18.0.zip`　|　稳定版：`CricketArena_4.17.5_stable.zip`（回退目标 = 4.17.5）

## 新增
1. 标签页：天赋 / 武学 / **装备** / 助战 / 数值 / 词条；
2. 装备页列出原版「開發項目」的 7 类战斗装备（防具、近战武器、暗器·平射、暗器·抛射、陷阱、制毒、炼丹），
   名称/说明读游戏本地化，行内显示类型与等级；支持搜索与「筛选：已选」；
3. 每种类型一个槽位（原版规则）：选新装备自动顶掉同类型旧装备；点「选」默认满级，−/+ 调等级，「×」卸下；
4. 选人页摘要与人物卡片显示「装备 N 件」；配置随自定义人物保存/读取（存档行尾追加第 14 段，旧存档兼容）。

## 实现
- `ArenaData.cs`：`EquipInfo` + `Equips` 目录（`Resources.FindObjectsOfTypeAll<UpgradeItemData>()` 扫描，按 `ItemType` 过滤）、
  `GetEquip()`、`IsCombatEquipType()`、`EquipTypeName()`、`BuildEquipCatalog()` / `EnsureEquipCatalog()`；
  `FighterBuild.Equips`、`SavedBuild.Equips`、`ToSaved`/`BuildFromSaved`/`SavedLine`/`ParseSavedLine`；
- `ArenaData.Compute.cs`：`ApplyEquips()`（换等级 + 设当前装备，先校验 psm 登记表）、
  `Snapshot.CaptureUpgradeItems()` + `Restore()`（所有装备资产的等级/点数/已开发 + 七条「当前装备」字符串，全量还原）；
  `[calc]` 日志加 `equips=N`；
- `ArenaUI.cs`：页签扩容到 6 个、`DrawEquipList()`、`SetEquip()`、摘要行加装备数。

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` / `tests\conditions` 均 ALL OK；
- 实机待验：给角色选一件高级防具/武器（如乌蚕宝衣），对比选与不选时「数值」框里的对应属性变化；
  日志应出现 `[equip] 装备目录：N 件` 与 `[arena] 临时装备：<名字>@<等级>`；
  退出竞技场后存档里的装备等级/当前装备不应有任何变化（快照还原）。

---

# v4.17.5 正式稳定版（晋升）

发布日期：2026-11-18　|　稳定包：`CricketArena_4.17.5_stable.zip`　|　回退目标：本版

本次把开发版 **4.17.5** 提升为正式稳定版：

- `release\rollback\CricketArena.dll` 已更新为 4.17.5（SHA256 `372BB5A1…C5FA872`，329216 字节）；
  与 `release\CricketArena\CricketArena.dll`、游戏目录里安装的那份哈希一致；
- `rollback.ps1` 顶部文字改为 v4.17.5；
- 稳定包 `CricketArena_4.17.5_stable.zip`（SHA256 `77FD688D…5CA8E849`），与开发包 `CricketArena_4.17.5.zip` 内容完全一致；
- 上一稳定版 4.15.5 的包（`CricketArena_4.15.5_stable.zip`）保留，未删除。

本轮从 4.15.5 到 4.17.5 的内容摘要（各版细节见下方）：

| 版本 | 关键改动 |
|---|---|
| 4.16.0 | 稳定性专项：秘笈不再写存档、`Computing` 自保护、配置原子写/备份、`once` 词条记账、`_autoRunning` 复位、结算幂等、空引用兜底、timeScale 还原、界面夹取/缓存/滚轮/UI 复位 |
| 4.16.1 | 修复战斗控制条收起后无法展开/拖动（坐标翻转回归 + 拖动状态兜底） |
| 4.16.2 | 修复右侧悬停提示出现在左边（按侧别贴边 + 单坐标系判定） |
| 4.17.0 | 适配咖啡伴侣 3.7.x：改写档拦截避免冲突检测点名 |
| 4.17.1 | 修复 4.17.0 的「进不了战斗」（写档拦截必须在 CreateSaveData 之前；改为进竞技场动态挂载） |
| 4.17.2 | 赵活出招权重只作用于赵活一人 |
| 4.17.3 | 赵活「均衡」改为五动作等权（各约 20%） |
| 4.17.4 | 修复选武学只涨数值、拿不到武学自带的天赋/词条 |
| 4.17.5 | 天赋上限 16 → 32，可在界面设置调 16~64（存 ui.cfg） |
| 4.17.5 稳定版 | 本版晋升：回退目标 = 4.17.5 |

---

# v4.17.5 开发版（提高天赋上限 16 → 32，可调 16~64）

发布日期：2026-11-18　|　交付包：`CricketArena_4.17.5.zip`　|　稳定版：`CricketArena_4.15.5_stable.zip`（回退目标 = 4.15.5）

## 变更
1. 新增 `ArenaRuntime.MaxTalentSlots`（默认 **32**），替换 `TalentsForBuild()` / `MergeTalentItems()` 里写死的 `.Take(16)`；
2. `ArenaRuntime.SetTalentSlotLimit(int)`：夹取 16~64，写 `ui.cfg`（`talentslots`），并更新状态提示；
3. 「界面」设置面板新增「天赋上限 − N ＋（默认 32）」一行，窗口高度 392 → 504；
4. `UiTheme.LoadSettings/SaveSettings` 支持 `talentslots` 键；
5. 选人页顶部状态行改为 `天赋 N/上限 项`。

## 说明
- 武学（秘笈）本身没有数量上限，可任意选；之前「像有上限」是武学授予的天赋被 16 项战斗上限截断；
- 优先级仍是 手选 > 武学 > 自带，超限时从低优先级截断。

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` / `tests\conditions` 均 ALL OK；
- 实机：界面设置里把天赋上限调到 40，选一堆武学 + 天赋，进战斗看「资料」里的天赋条数应超过 16；
  `ui.cfg` 里应出现 `talentslots=40`，重开游戏仍是 40；日志 `[arena] 天赋上限 = 40`。

---

# v4.17.4 开发版（修复武学授予的天赋不生效）

发布日期：2026-11-18　|　交付包：`CricketArena_4.17.4.zip`　|　稳定版：`CricketArena_4.15.5_stable.zip`（回退目标 = 4.15.5）

## 问题
选人界面选「武学」后只有数值提升，武学自带的**天赋**（及其战斗效果）没有生效。
原因：秘笈等级表的 `天賦` 条目只被 `ApplyBooks` 写进全局数值（用于算属性），
而战斗角色的天赋列表 `ArenaRuntime.TalentsForBuild()` 只包含「角色自带 + 手选天赋」，武学授予的天赋从未加入。

## 修复
1. `ArenaData.AddBookTalentGrants(BookInfo, level, dict)` / `ArenaData.BookTalentGrants(FighterBuild)`：
   按已选等级累加每本秘笈的 `天賦` 条目（`PlayerTalent/Name/<id>`，等级按 `MartialModifyStat.Value` 累加）；
2. `ArenaRuntime.TalentsForBuild()` 合并武学天赋（受 `DisabledTalents` 约束），优先级：手选 > 武学 > 自带，上限 16；
3. `ArenaData.Compute.MergeTalentItems()` 同口径合并，预览面板与实战一致；
4. `ArenaUI.GrantedTalents()` 改为调用同一 helper，天赋页 `•武学` 显示实际授予等级（`武学 2/4`、`Lv 1+2`）；
5. 天赋的 `CombatSkillKey` 会由 `AddTalents` 挂成状态效果，所以这些"词条式"效果随天赋一起生效。

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` / `tests\conditions` 均 ALL OK；
- 实机：给一个本来没天赋的角色选一本带天赋的秘笈（如金钟罩类），进战斗后「资料」里应出现该天赋，
  且日志 `[arena] talents <CharId> build=N books=M total=K` 的 `books` 应大于 0；战斗中该天赋对应的效果应可见。

---

# v4.17.3 开发版（赵活「均衡」出招更均衡）

发布日期：2026-11-18　|　交付包：`CricketArena_4.17.3.zip`　|　稳定版：`CricketArena_4.15.5_stable.zip`（回退目标 = 4.15.5）

## 变更
1. 赵活的均衡权重由 `捅 0.40 / 暗 0.20 / 絕 0.20 / 嘴 0.15 / 揍 0.25`（≈ 33/17/17/12/21%）改为**五种等权 1.0**
   → 全可用时各约 20%，部分动作不可用时在可用动作里均分；
2. 新增 `WeightPct()`：日志把权重换算成百分比打印；
3. 界面设置里的说明文字同步改为「在可用动作里均分（约各 20%）」。

## 说明
- 只影响赵活（4.17.2 的规则不变）；
- 常量集中在 `ArenaRuntime.cs` 顶部（`RateAttack/RateWeapon/RateUltimate/RateTalk/RateBlock`），相对值即可，便于后续微调。

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` / `tests\conditions` 均 ALL OK；
- 实机：左边赵活打一场，日志出现「在可用动作里均分：捅20%/暗20%/絕20%/嘴20%/揍20%」；
  统计十几回合的出招分布，应比之前明显更平均（捅人不再接近 1/3）。

---

# v4.17.2 开发版（出招权重只作用于赵活）

发布日期：2026-11-18　|　交付包：`CricketArena_4.17.2.zip`　|　稳定版：`CricketArena_4.15.5_stable.zip`（回退目标 = 4.15.5）

## 变更
1. 界面设置的「自动出招权重」改名为 **「赵活出招权重」**（均衡 / 原版数据），语义收窄为只影响主角；
2. `RebalanceStockAction(ref result, ctl, FighterBuild build, string side)` 增加角色判定：
   只有 `build.CharId == ArenaData.PlayerKey`（赵活）才替换，其它角色即使出招概率是原版默认值也不动；
3. 敌方侧调用（`Patch_EnemyBlockDiversify`）传入 `RightBuild`，同样只对赵活生效；
4. `LogActionRates()` 增加 build 参数，debug 日志区分三种情况：赵活→均衡 / 原版默认但不调整 / 角色专用。

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` / `tests\conditions` 均 ALL OK；
- 实机：左边放赵活 → 日志出现「赵活的出招概率是原版默认值…」；左边换成别的角色（出招概率也是默认值）→ 不应出现该行，
  该角色出招分布保持原版比例。

---

# v4.17.1 开发版（修复 4.17.0 的「进不了战斗」回归）

发布日期：2026-11-18　|　交付包：`CricketArena_4.17.1.zip`　|　稳定版：`CricketArena_4.15.5_stable.zip`（回退目标 = 4.15.5）

## 现象
4.17.0 后点开战卡住，BepInEx 日志停在 `[arena] start series …`；`Player.log` 里：

```text
NullReferenceException
  at Mortal.Core.PlayerStatManagerData.Save(GameSave)
  at Mortal.Core.SaveSystem.CreateSaveData(...)
  at Mortal.Core.SaveSystem.AutoSaveData(string)
  at Mortal.Core.SaveSystem.AutoSaveBattleData()
  at Mortal.Combat.CombatManager+<Start>d__75.MoveNext()
```

## 根因
从标题进竞技场时游戏还没读档，`PlayerStatManagerData` 的 `_gameTimeData` 等为空；`CombatManager.Start` 开头调用
`AutoSaveBattleData()` → `CreateSaveData` → `PlayerStatManagerData.Save` 空引用，异常从协程抛出使 `Start` 中断，
战斗初始化没跑完。4.17.0 把拦截交给咖啡伴侣的 `ExecuteSaveData` 闸门，位置在 `CreateSaveData` **之后**，拦不住。

## 修复
1. `Patch_SaveGuard` 去掉 `[HarmonyPatch]` 静态挂载，改为 `Plugin.SetSaveGuard(bool)`：
   `EnterArena` 挂载 6 个写档入口前缀（`AutoSaveBattleData/AutoSaveStoryData/AutoSaveFreeData/SaveGameData/SaveGameData(string)/SaveCurrentSlotData`），
   `LeaveArena` 与被动离场分支摘除；
2. 启动阶段不再有任何 SaveSystem 补丁 → 咖啡伴侣 5 秒冲突检测依旧看不到我们；非竞技场期间完全不影响原版存档；
3. 咖啡伴侣的写盘闸门（`AnytimeSavePatches` 的两个 `*_Prefix`）保留为第二层，覆盖 `Legend`/`Universe` 写档；
4. 删除已无用的 `EnsureSaveGuard / InstallClassicSaveGuard / DetachClassicSaveGuard / SaveGuardViaLom / LomGateUsable`。

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` / `tests\conditions` 均 ALL OK；
- 实机：从**标题**直接进竞技场 → 能正常开打（不再有 NullReferenceException）；日志出现
  `[arena] 竞技场写档拦截已挂载（6 处）`，离开后 `已摘除（6 处）`；启动仍无「检测到冲突的 Mod：电子斗蛐蛐」。

---

# v4.17.0 开发版（适配咖啡伴侣 LOMAssistant 3.7.x）

发布日期：2026-11-17　|　交付包：`CricketArena_4.17.0.zip`　|　稳定版：`CricketArena_4.15.5_stable.zip`（回退目标 = 4.15.5）

## 问题
咖啡伴侣 3.7.6 的 `ConflictDetector` 会把自己补丁过、且被其他插件也补丁过的方法列为冲突。它为了存档历史/备注/
随时存档，补丁了 `SaveSystem.AutoSaveBattleData / AutoSaveStoryData / AutoSaveFreeData / SaveGameData /
SaveCurrentSlotData`；本 MOD 为「竞技场内禁止写档」也补了同一批，于是日志出现
「检测到冲突的 Mod：电子斗蛐蛐（lom.cricketarena）…5 处游戏代码」。

## 适配
1. 启动检测到 LOM → 摘除本 MOD 的 SaveSystem 补丁（`Patch_SaveGuard` 的 6 个目标，含 `AutoSaveBattleData`；
   原先独立的 `Patch_AutoSave` 已合并进 `Patch_SaveGuard.TargetMethods()`），冲突检测不再点名；
2. 改为给 LOM 的写盘闸门挂后缀：`LOMAssistant.Features.AnytimeSave.AnytimeSavePatches` 的
   `ExecuteSaveData_Prefix` / `ExecuteSaveJsonData_Prefix`，竞技场内 `__result = false`；
3. `Plugin.EnsureSaveGuard()`（进竞技场时调用）校验 LOM 闸门是否真的作用于 `SaveSystem.ExecuteSaveData`，
   不可用则回退到本 MOD 自己的补丁（`InstallClassicSaveGuard`）；
4. `TryLomCompat()` 改为约 4 秒重试一次类型查找，避免每帧反射。

## 实现
- `Plugin.cs`：`LomInstalled` / `SaveGuardViaLom`、`DetectLomInstalled()`、`TryHookLomSaveGate()`、
  `LomGateUsable()`、`LomBlockWrite()`、`EnsureSaveGuard()`、`InstallClassicSaveGuard()`、`DetachClassicSaveGuard()`；
  `_harmony` 改为静态（供动态挂/摘使用）；
- `Patches.cs`：`Patch_SaveGuard.TargetMethods()` 公开化并加入 `AutoSaveBattleData`，删除 `Patch_AutoSave`；
- `ArenaRuntime.cs`：`EnterArena()` 调用 `Plugin.EnsureSaveGuard()`（`LeaveArena` 不需要还原——只管写入拦截）。

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` / `tests\conditions` 均 ALL OK；
- 实机验证：启动日志应出现「已摘除本 MOD 的 SaveSystem 补丁（6 处）」「LOMAssistant 写盘闸门已接通」，
  且**不再出现**「检测到冲突的 Mod：电子斗蛐蛐」；进竞技场后存档（含咖啡伴侣的随时存档）应被拒绝。

---

# v4.16.2 开发版（修复右侧悬停提示出现在左边）

发布日期：2026-11-17　|　交付包：`CricketArena_4.16.2.zip`　|　稳定版：`CricketArena_4.15.5_stable.zip`（回退目标 = 4.15.5）

## 问题
血条左右半区悬停提示都固定锚在血条左端（`DrawHoverTip(side, new Vector2(pr.x, pr.yMax + 4f), …)`），
悬停右半区时内容是【右方】，整块提示却贴在屏幕左边。

## 修复
1. `DrawHoverTip(int side, Rect barRect, float vw, float vh)`：左半贴左 `barRect.x`，右半右对齐 `barRect.xMax - width`；
   超高时移到血条上方，并夹在屏幕内；
2. 新增 `HoverSide(Rect, Vector2)`：在同一坐标系内判定「在血条内 + 左/右半」，
   不再用「一半 GUI 空间、一半屏幕空间」的混算（这正是 4.16.1 修过的那类问题的同类）；
3. 两侧判定改为基于血条整体矩形，不再用两个半矩形分别做 `HitGui`（避免两次判定落在不同坐标系）。

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` / `tests\conditions` 均 ALL OK；
- 实机待验：悬停血条左半 → 左对齐显示【左方】资料；悬停右半 → 右对齐显示【右方】资料。

---

# v4.16.1 开发版（修复战斗控制条收起后点不动）

发布日期：2026-11-17　|　交付包：`CricketArena_4.16.1.zip`　|　稳定版：`CricketArena_4.15.5_stable.zip`（回退目标 = 4.15.5）

## 问题
4.16.0 修「坐标镜像」时，在 `ToScreenRect` 里多做了一次 `Screen.height - y` 翻转。但这版 Unity 的
`GUIUtility.GUIToScreenPoint` 与 `MouseTopLeft()` 本来就是同一个左上原点空间（对照 4.7.95 备份代码可证），
翻转后命中区被镜像：「≡ 展开控制条」看得见点不到，于是收起后既不能展开也不能拖动。

## 修复
1. `ToScreenRect` 恢复旧行为（不翻转）；
2. 新增 `HitGui()`：先按标准 IMGUI 语义用 `Event.mousePosition` 与绘制矩形比较，再退回屏幕坐标比较，任一命中即算命中；
3. 三个拖动状态（`_draggingBar` / `_draggingExpand` / `_draggingPauseWidget`）增加「松开兜底」：
   `MouseUp` 丢失时用 InputSystem 轮询结束拖动（`DragReleasedByPolling()`，0.2s 宽限），避免永久卡在拖动状态吞掉点击；
4. 血条悬停左右半区、暂停挂件拖动一并恢复；`ResetUiState()` 复位三个拖动标志；
5. `debug.flag` 下首次命中打印 `[ui] hit diag …` 便于后续定位坐标约定。

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` / `tests\conditions` 均 ALL OK；
- 实机待验：战斗中点「收起」→ 再点「≡ 展开控制条」应恢复；按住它可拖动移动位置；暂停挂件同样可拖。

---

# v4.16.0 开发版（稳定性专项：不再改存档）

发布日期：2026-11-17　|　交付包：`CricketArena_4.16.0.zip`　|　稳定版：`CricketArena_4.15.5_stable.zip`（回退目标 = 4.15.5）

本版按 `AUDIT_2026-11-17.md` 的结论实施第 1 批（P0 + 4 个 P1）与第 2 批（界面/性能），无新玩法。

## 数据安全（P0）
1. **`ApplyBooks` 不再调用 `Book.DirectLevelUp()`**：原版会经 `MartialStatReference.AddValue` 写好感度 / 書籍 / 貴重品 / 雜物 /
   天赋等级，而快照还原不到。现在按 `MartialLevelupStatType` 分流——`角色數值`、`天賦` 在内存应用并纳入快照，
   其余类型跳过并在日志列出；复刻了原版的 `Value`（中心值）与 `CanModifyMartialStat` 过滤，数值结果不变。
2. **`Computing` 自保护**：`finally` 每一步单独 try、`Computing` 按「进入前保存 / 退出还原」；
   `Snapshot.Restore` 逐项兜底；`PrepareAndApply` 与 `EnterArena` 强制复位。
3. **配置写盘保护**：加载失败先备份 `*.bad<时间戳>` 且本次拒绝写盘；写盘 `tmp → File.Replace(.bak)`；
   内容未变不写；`#v=N` 版本头高于 v2 时拒绝覆盖。
4. `Snapshot` 增加 `TrackStat/TrackTalent`：书本授予的隐藏天赋（不在 `psm.Talents.List` 里）也会被还原。

## 正确性 / 稳定性（P1）
5. `once` 词条：6 处查询统一用 `OnceOwner(build, side)`（原来记账用 CharId、查询用 "L"/"R"，等于永不命中）。
6. `AutoPick` 整体 try/finally 复位 `_autoRunning`；`ReloadCombat`/`LeaveArena`/`PrepareAndApply` 兜底复位。
7. 结算幂等：`OnGameOver` 顶部加「本场已结算」守卫（6 秒窗口），锦标赛/系列赛重复结算不再多记一胜。
8. 空引用兜底：`Compute` 检查 manager/psm/PlayerAction；`OnGameOver` 检查 `CombatManager`；`ReloadCombat` 检查 psm/SceneController；
   新增 `RunCoroutine()` 统一安全启动协程（替换 17 处 `CombatManager.Instance.StartCoroutine`）。
9. `Time.timeScale`：进入竞技场记录原值，离开还原（暂停态 0 不还原，避免卡死）。

## 界面 / 性能（P2）
10. 结果窗口、条件窗口按屏幕夹取；条件窗口高度不足时行距按比例压缩（`CY()`）。
11. `ToScreenRect` 统一成左上原点，修正战斗条拖动 / 血条悬停的镜像错位。
12. `UiTheme.Derived()` 派生样式缓存（替换 34 处每帧 `new GUIStyle`）；样式重建时清空。
13. 天赋/秘笈/助战/词条列表筛选排序结果缓存（`ListCached<T>`，键 = 版本号 + 角色 + 搜索 + 筛选）；书本授予天赋缓存。
14. 资料窗口补滚轮兜底；`ScrollWheelFallback` 在 `GUI.enabled=false`（弹窗期）直接返回。
15. `ArenaOverlay.ResetUiState()`：进出竞技场复位搜索词/滚动/弹窗/条件编辑目标。

## 验证
- `dotnet build` 0 错误 0 警告；
- `tests\engine` ALL OK（4/8/16 队 × 200 次随机模拟）；
- `tests\conditions` ALL OK（`Stubs.cs` 补了 `RunCoroutine` 桩）；
- 实机待验：进一次竞技场后检查 `custom_builds.json` 的 `.bak`、好感度/背包有没有变化；
  小窗口 + 界面缩放 1.8 下结果窗口/条件窗口按钮是否都在屏幕内；战斗条能否拖动。

---

# v4.15.8 开发版（修复赵活自动出招一直嘴攻）

发布日期：2026-11-17　|　交付包：`CricketArena_4.15.8.zip`　|　稳定版：`CricketArena_4.15.5_stable.zip`（回退目标 = 4.15.5）

## 原因
自动出招调用原版 `GetActionByStat()`，它按 `CombatStat` 里的「NPC 攻击机率」加权采样：
嘴攻 0.9 / 捅人 0.25 / 暗器 0.25 / 绝招 0.25 / 备揍 0.5。赵活是玩家角色，预制体没调过这组值，
于是嘴攻接近一半；NPC 大多被单独调过，嘴攻只有 5~24%，对比之下特别明显
（59 场日志统计：#player 嘴 49.7 / 揍 21.3 / 捅 13.2 / 暗 11.2 / 絕 4.6）。

## 修复
1. 「出招概率仍是原版默认值」的角色改用均衡权重：捅人 0.40 / 暗器 0.20 / 绝招 0.20 / 嘴攻 0.15 / 备揍 0.25
   （全部可用时 ≈ 捅 33% / 暗 17% / 絕 17% / 嘴 12% / 揍 21%）；
2. 被单独调过概率的角色完全不受影响（保留各自手感）；
3. 左右两侧都生效：我方在 `AutoPick`，敌方在 `Patch_EnemyBlockDiversify`（`GetEnemyAction` 后缀）；
4. 「界面」面板新增开关「自动出招权重：均衡（推荐）/ 原版角色数据」，持久化到 `ui.cfg`（新键 `autofix`）；
5. `debug.flag` 下每场打印双方出招概率 `[arena] rates L/R …`，首次替换打印 `[arena] 出招概率是原版默认值（…）→ 改用均衡权重 …`。

## 实现
- `ArenaRuntime.cs`：`FixStockAutoRates`、`UsesStockActionRates()`、`PickWeightedAction()`、`RebalanceStockAction()`、`LogActionRates()`，
  `AutoPick()` 中调用替换；每场 `PrepareAndApply` 重置 `_rebalanceLogged`；
- `Patches.cs`：`Patch_EnemyBlockDiversify.Postfix` 先尝试替换，再走原来的「瑞笙连续备揍」逻辑；
- `ArenaUI.UiPanel.cs`：界面设置面板新增「自动出招权重」开关（窗口 330 → 392 高）；
- `UiTheme.cs`：`ui.cfg` 读写 `autofix` 键（旧配置没有该键时默认开启）。

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK；`tests\conditions` ALL OK；
- 行为验证需实机：打一场后看日志是否出现 `改用均衡权重`，并观察赵活捅人/嘴攻比例。

---

# v4.15.7 开发版（自带词条可设条件 + 双败赛去掉重置赛）

发布日期：2026-11-17　|　交付包：`CricketArena_4.15.7.zip`　|　稳定版：`CricketArena_4.15.5_stable.zip`（回退目标 = 4.15.5）

## 新增 / 修改
1. **人物自带词条也能设条件**：词条列表里标 •自带 的条目右侧出现「条件设置」，生效 / 失效条件与普通词条一致
   （立即、血量、回合、每回合、每隔 X 回合、只生效一次、获得后 X 回合失效）；
   不设条件仍是开战直接挂上，行为与之前完全一致；
2. **双败淘汰删除重置赛**：总决赛（胜者组冠军 vs 败者组冠军）谁赢谁是冠军，不再加赛一场；
   总场次固定 `2×队伍数−2`，打完总决赛立即出冠军并结束；对阵图中间栏去掉重置赛格子，赛制说明同步改写。

## 实现
- `ArenaRuntime.cs`：`AddDefaultSpecials(controller, build, side)` 改为按 `ParseTrigger` 分流：
  立即（含 `once`）照旧开战挂上，带条件的留给 `CheckTriggers` / 周期分支 / `CheckHoldExpireSide`；
- `ArenaUI.cs`：`DrawSpecialList` 的条件按钮对 `isDefault` 行也显示（启用状态下），`SetupHint()` 双败说明改写；
- `ArenaUI.Bracket.cs`：`DrawFinalsColumn` 去掉重置赛格子与对应高度（blockH），只画总决赛 + 冠军；
- `Tournament.cs`：删除 `ResetNeeded` 与 `Bracket == 3` 的生成 / 筛选，`Report()` 结束时 `Champion = m.Winner`；
- `tests\engine`：双败断言改为「无重置赛、场次 = 2n−2、冠军 = 总决赛胜者、除冠军外 1~2 负」。

## 验证
- `dotnet build` 0 错误 0 警告；
- `tests\engine` ALL OK（4/8/16 队 × 200 次随机模拟，含新断言）；
- `tests\conditions` ALL OK（条件解析与计时回归）。

---

# v4.15.6 开发版（助战 / 词条：每隔 X 回合生效、获得后 X 回合失效）

发布日期：2026-11-17　|　交付包：`CricketArena_4.15.6.zip`　|　稳定版：`CricketArena_4.15.5_stable.zip`（回退目标 = 4.15.5）

## 新增
1. **生效条件**：`everyN`（`every3` / `每3回合` / `每隔3回合`，可写 `every3+hp<50`）——
   第 N、2N、3N… 回合检查一次，效果不在身上就补上，已经在身上就跳过（不叠层）；
2. **失效条件**：`afterN`（`after3` / `hold3` / `3回合后` / `获得后3回合` / `持续2回合`）——
   从第一次获得（观察到在身上）算起，满 N 回合后的下一回合移除；
   期间被消耗或自己消失会重新计时，重新获得后重新计 N 回合；
3. 词条与助战**都支持**这两种写法，也能和原有条件组合；
4. 条件编辑器新增两个回合数输入框 +「设为每隔X回合生效」「设为获得后X回合失效」按钮，
   列表按钮上的标签显示成「条件：每3回合 / 获得后2回合」。

## 实现
- `ArenaRuntime.Specials.cs`：`TriggerSpec.every`、`TryParseEvery()`、`ParseAfter()`、`ExpireText()`、
  `EveryValue()/AfterValue()`；以 `side:效果键 → 获得回合` 的 `_holdSince` 计时，`CheckHoldExpireSide()` 统一处理词条与助战的到期移除；
- `ArenaRuntime.cs`：`CheckTriggers()` 增加周期分支（`side:键@回合` 去重）；每 tick 调用 `CheckHoldExpireSide()`（词条 + 助战各两侧）；
  原有的 `each` / `round>=N` / `hp<` / `once+` 分支行为不变；`afterN` 在旧的失效分支里直接让位；
- `ArenaRuntime.Supports.cs`：助战周期分支（`every:side:键@回合` 去重）与 `afterN` 让位；
- `ArenaUI.cs`：条件编辑器高度 520 → 600，新增 `_condEveryX` / `_condAfterX` 回填与两个设置按钮；
- 计时每场战斗 `BeginOnceBattle()` 重置，离开竞技场 `ResetOnceSpecials()` 清空（连战 / 锦标赛小队每场重算）。

## 验证
- `dotnet build` 0 错误 0 警告；
- `tests\engine` ALL OK（4/8/16 队）；
- 新增 `tests\conditions` ALL OK：解析表（含中文与非法写法）、每隔 N 回合的触发回合、
  获得后 N 回合到期、被消耗后重新计时、`S905_1` 变体连带移除、非 afterN 条件不受影响。

---

# v4.15.5 正式稳定版（晋升）

发布日期：2026-11-17　|　稳定包：`CricketArena_4.15.5_stable.zip`　|　回退目标：本版

本次把开发版 **4.15.5** 提升为正式稳定版：
- `release\rollback\CricketArena.dll` 已更新为 4.15.5（`A8944A6E…326FC006`）；
- `rollback.ps1` 顶部文字改为 v4.15.5；
- 新增稳定包 `CricketArena_4.15.5_stable.zip`（`6B6D2D3D…2DE495E`）；
- 上一个稳定版 4.9.9 的包与回退包都保留，未删除。

功能面：本轮开发到此为止的内容见下方 4.15.5 / 4.15.4 / 4.15.3 … 各节。

---

# v4.15.5 开发版（左侧体积对齐 1.15×）

发布日期：2026-11-17　|　交付包：`CricketArena_4.15.5.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. 新增 LeftScale = 1.15

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.15.4 开发版（修复左侧毒烟变弱）

发布日期：2026-11-17　|　交付包：`CricketArena_4.15.4.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 修复
1. 不再覆盖粒子速度/关闭限速，恢复原素材浓度

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.15.3 开发版（右侧素材旋转 180° 放左侧）

发布日期：2026-11-17　|　交付包：`CricketArena_4.15.3.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. 左侧改用 EnemyPrefab 克隆
2. RotY=180

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.15.2 开发版（-150/0/0）

发布日期：2026-11-17　|　交付包：`CricketArena_4.15.2.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. RotX -180 → -150

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.15.1 开发版（-180/0/0）

发布日期：2026-11-17　|　交付包：`CricketArena_4.15.1.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. RotY/RotZ 归零

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.15.0 开发版（-180/-180/-180）

发布日期：2026-11-17　|　交付包：`CricketArena_4.15.0.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. RotX/RotY/RotZ = -180

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.14.9 开发版（左侧 0/0/0）

发布日期：2026-11-17　|　交付包：`CricketArena_4.14.9.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. RotX/RotY/RotZ = 0

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.14.8 开发版（RotX 135°/RotZ 0°）

发布日期：2026-11-16　|　交付包：`CricketArena_4.14.8.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. RotX 180 → 135
2. RotZ -45 → 0

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.14.7 开发版（RotZ = -45°）

发布日期：2026-11-16　|　交付包：`CricketArena_4.14.7.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. RotZ -90 → -45

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.14.6 开发版（RotZ = -90°）

发布日期：2026-11-16　|　交付包：`CricketArena_4.14.6.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. RotZ 0 → -90

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.14.5 开发版（恢复 4.14.3 + 轴向说明）

发布日期：2026-11-16　|　交付包：`CricketArena_4.14.5.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. 移除整体漂移，恢复 Euler(180,0,0)
2. RotX/RotY/RotZ 常量 + 注释说明哪个轴能改左右方向

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.14.4 开发版（毒烟整体漂移）

发布日期：2026-11-16　|　交付包：`CricketArena_4.14.4.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. 播放期间整团烟平移 (+9, +3.2)
2. 角度保持 180°

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.14.3 开发版（角度恢复 4.13.8）

发布日期：2026-11-16　|　交付包：`CricketArena_4.14.3.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. rotation 恢复 Euler(180,0,0)
2. 移除 scale 翻转

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.14.2 开发版（垂直+水平翻转）

发布日期：2026-11-16　|　交付包：`CricketArena_4.14.2.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. 保持 X=310°，额外 localScale.x/y 取反

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.14.1 开发版（X 轴顺时针 +90°）

发布日期：2026-11-16　|　交付包：`CricketArena_4.14.1.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. X 轴 220° → 310°

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.14.0 开发版（X 轴逆时针 40°）

发布日期：2026-11-16　|　交付包：`CricketArena_4.14.0.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. X 轴 260° → 220°

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.13.9 开发版（X 轴再转 80°）

发布日期：2026-11-16　|　交付包：`CricketArena_4.13.9.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. X 轴 180° → 260°

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.13.8 开发版（左侧毒烟绕 X 轴 180°）

发布日期：2026-11-16　|　交付包：`CricketArena_4.13.8.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. 左侧克隆绕 X 轴旋转 180°

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.13.7 开发版（毒烟方向改用粒子速度）

发布日期：2026-11-16　|　交付包：`CricketArena_4.13.7.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. 用世界空间速度实现方向（x 5~7，y 4~6）
2. 移除无效的旋转补丁
3. 尺寸/颜色/材质不变

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.13.6 开发版（上斜 48°）

发布日期：2026-11-16　|　交付包：`CricketArena_4.13.6.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. 仅上斜角 36° → 48°

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.13.5 开发版（上斜 36°）

发布日期：2026-11-16　|　交付包：`CricketArena_4.13.5.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. 上斜角 24° → 36°

## 验证
- `dotnet build` 0 错误 0 警告

---

# v4.13.4 开发版（上斜角 24°）

发布日期：2026-11-16　|　交付包：`CricketArena_4.13.4.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. 上斜角 12° → 24°

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.13.3 开发版（世界 X 轴水平翻转）

发布日期：2026-11-16　|　交付包：`CricketArena_4.13.3.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. 毒烟朝向 Y 轴 90° → -90°（世界 X 轴镜像）

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.13.2 开发版（左侧毒烟水平翻转）

发布日期：2026-11-16　|　交付包：`CricketArena_4.13.2.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. 左侧克隆 right=false（水平翻转）

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.13.1 开发版（右对齐文字 + 毒烟前移）

发布日期：2026-11-16　|　交付包：`CricketArena_4.13.1.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. 「右 XX%」右对齐贴在控制条右端
2. 左侧毒烟生成点前移 0.8 身高

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.13.0 开发版（控制条文字 + 毒烟换轴）

发布日期：2026-11-16　|　交付包：`CricketArena_4.13.0.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. 「右 XX%」文字内移，血条相应缩短
2. 左侧毒烟旋转轴改为 Y 轴 90° + Z 轴 12°

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.12.9 开发版（左侧毒烟恢复 4.12.1 做法）

发布日期：2026-11-16　|　交付包：`CricketArena_4.12.9.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. 移除自制粒子特效与诊断补丁
2. 恢复「克隆原版烟雾 + 镜像 + 18° 倾斜」
3. 保留烟雾素材白名单与自身头部锚点

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.12.8 开发版（毒烟更远更大）

发布日期：2026-11-16　|　交付包：`CricketArena_4.12.8.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. 横向速度 6~9 → 8~11，存活 1.8 → 2.0 秒
2. 起始尺寸 1.8 → 2.6，成长至 2.0 倍
3. 发射率 350 → 420，上限 900 → 1500

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.12.7 开发版（毒烟加初速 + 诊断）

发布日期：2026-11-16　|　交付包：`CricketArena_4.12.7.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. startSpeed 4 + 开播爆发 50 颗
2. 粒径 2.4 → 1.8
3. 新增 PoisonJet 播放诊断日志

## 验证
- `dotnet build` 0 错误 0 警告

---

# v4.12.6 开发版（左侧毒烟完全自制粒子）

发布日期：2026-11-16　|　交付包：`CricketArena_4.12.6.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. 不再克隆原版粒子，改为自建 ParticleSystem（借用材质）
2. 锥形朝 +X、速度 6~9、粒径 2.4→4、350/秒

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.12.5 开发版（修复毒烟原地成团）

发布日期：2026-11-16　|　交付包：`CricketArena_4.12.5.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 修复
1. 关闭 limitVelocity/noise/inheritVelocity/externalForces
2. 锥口旋转修正为 +90（朝 +X）
3. 粒径 1.0~2.0、发射率 500/秒

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.12.4 开发版（左侧毒烟加大、喷更远）

发布日期：2026-11-16　|　交付包：`CricketArena_4.12.4.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. 尺寸 2.2 → 3.6，成长上限 1.8 → 2.2
2. 横向速度 2.6~4.0 → 5.5~8.5，存活 1.4 → 1.9 秒
3. 密度 300 → 460/秒，上限 600 → 1400

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.12.3 开发版（左侧毒烟朝右上斜喷）

发布日期：2026-11-16　|　交付包：`CricketArena_4.12.3.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. 移除旋转倾斜补丁，改为粒子朝右上飞
2. 缩放归一化 + 尺寸/密度加大
3. 锚点改自身头部

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.12.2 开发版（修复绝招被替换成满屏毒烟）

发布日期：2026-11-16　|　交付包：`CricketArena_4.12.2.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 修复
1. HandleVfxItem 替换只针对含 Smoke 的烟雾素材
2. 绝招/攻击等特效不再被换成毒烟

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.12.1 开发版（修复左侧毒烟倾斜无效）

发布日期：2026-11-16　|　交付包：`CricketArena_4.12.1.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 修复
1. 克隆识别改为 Contains("_Left")，倾斜补丁真正生效
2. CreateVFX 侧同步修正

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.12.0 开发版（左侧毒烟斜线喷出）

发布日期：2026-11-16　|　交付包：`CricketArena_4.12.0.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. 生成点上抬 0.45 身高、朝敌人偏 0.15 身高
2. 播放时整体倾斜 18°（Patch_LeftSmokeTilt）
3. 烟团仍为原版镜像克隆

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.11.9 开发版（左侧毒烟位置修正）

发布日期：2026-11-16　|　交付包：`CricketArena_4.11.9.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. 左侧毒烟锚点改为自身头部 + 身高 0.15 倍上抬
2. 烟团仍为原版镜像克隆

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.11.8 开发版（左侧毒烟用原版烟团镜像）

发布日期：2026-11-16　|　交付包：`CricketArena_4.11.8.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. 停止自制小粒子，改为克隆原版烟雾素材 + 横向镜像
2. 只对 S117_3 屠杀型态的左侧播放生效
3. 清理自制小特效代码

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.11.7 开发版（毒烟放大 + 触发收紧）

发布日期：2026-11-16　|　交付包：`CricketArena_4.11.7.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. 仅 S117_3 屠杀型态触发左侧毒烟（迷烟 S116_3 单独限定）
2. 毒烟尺寸/密度/存活时间放大，速度更聚拢
3. 锚点改自身头部，强制不镜像

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.11.6 开发版（重做屠杀型态左侧毒烟）

发布日期：2026-11-16　|　交付包：`CricketArena_4.11.6.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. 自制左侧毒烟：锥形朝 +X 喷射、世界空间速度、绿色渐隐
2. 仅在左侧 + S117 时替换，非 S117 自动还原
3. 粒子池回调组件保留，不影响对象池

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.11.5 开发版（恢复铁拂尘/迷烟左侧处理）

发布日期：2026-11-16　|　交付包：`CricketArena_4.11.5.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. S906 铁拂尘 / S116 迷烟型态 恢复旧的左侧粉末烟雾做法
2. S117 机关箧笥（含屠杀型态）保留新的左侧镜像 + 朝敌人发射

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.11.4 开发版（左侧毒烟朝敌人发射）

发布日期：2026-11-16　|　交付包：`CricketArena_4.11.4.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. 左侧毒烟粒子改世界空间 + 朝 +X 发射（3.2），Z 轴速度归零
2. 力场不再把烟往镜头推

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.11.3 开发版（左侧毒烟移到右上）

发布日期：2026-11-16　|　交付包：`CricketArena_4.11.3.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. 左侧毒烟生成点按角色身高抬高（0.85 倍）并右移（0.12 倍）
2. 通过 ref position 回写，真正影响引擎生成的坐标

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.11.2 开发版（修复特效被替换成烟雾）

发布日期：2026-11-16　|　交付包：`CricketArena_4.11.2.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 修复
1. CreateVFX 只处理烟雾素材，非烟雾特效一律放行
2. 移除 FindSmokePrefab 兜底替换
3. 左侧毒烟（克隆 + 横向镜像）行为不变

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.11.1 开发版（机关箧笥左侧毒烟）

发布日期：2026-11-16　|　交付包：`CricketArena_4.11.1.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 新增 / 修复
1. 左侧毒烟：缓存克隆右侧素材 + 引擎横向镜像
2. 只有右侧素材时自动补左侧版，避免左侧没有毒烟
3. 覆盖 S117 机关箧笥（含屠杀型态）/ S906 / S116

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.11.0 开发版（助战支持生效/失效条件）

发布日期：2026-11-16　|　交付包：`CricketArena_4.11.0.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 新增
1. 助战列表新增「条件设置」按钮（与词条同一套编辑器）
2. 助战支持生效条件 / 失效条件 / once 前缀
3. 条件随自定义配置保存读取，旧配置兼容

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.10.9 开发版（小队模式一次性词条按角色记账）

发布日期：2026-11-16　|　交付包：`CricketArena_4.10.9.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 修复
1. 一次性词条改为按 CharId 记账，修正小队模式换边后重复补词条
2. 修正同一侧换人后新角色被上一人记录误挡的问题

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.10.8 开发版（一次性词条按「触发过」判定）

发布日期：2026-11-15　|　交付包：`CricketArena_4.10.8.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. 「一局只生效一次」= 真正触发（被消耗）过才算用掉
2. 没触发的词条保留到连战/锦标赛下一场，触发过的才不再补
3. GameOver 时补一次检查，避免同帧消耗漏判

## 验证
- `dotnet build` 0 错误 0 警告

---

# v4.10.7 开发版（修复一次性词条误判）

发布日期：2026-11-15　|　交付包：`CricketArena_4.10.7.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 修复
1. 一次性词条改为「添加成功后才记录已用」
2. 添加失败（缺失/同类冲突）不再被误记为已用，连战下一场会重试
3. 日志区分「已记录」与「未生效」

## 验证
- `dotnet build` 0 错误 0 警告

---

# v4.10.6 开发版（词条新条件：一局只生效一次）

发布日期：2026-11-15　|　交付包：`CricketArena_4.10.6.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 新增
1. 词条条件支持 `once` / `once+条件`：整局（竞技场会话）只生效一次
2. 条件设置窗口新增「只生效一次」「只一次+血量<50%」快捷按钮
3. 连战 / 锦标赛小队多场之间不会重复添加；进出竞技场重置

## 验证
- `dotnet build` 0 错误 0 警告

---

# v4.10.5 开发版（偏执改为无条件）

发布日期：2026-11-15　|　交付包：`CricketArena_4.10.5.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 变更
1. 偏执(S148) 无条件生效：开战即补 3 次毅力(B4104)，不再要求对手是夏侯兰
2. 日志标注「无条件」，便于确认

## 验证
- `dotnet build` 0 错误 0 警告

---

# v4.10.4 开发版（修复词条「偏执」）

发布日期：2026-11-15　|　交付包：`CricketArena_4.10.4.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 修复
1. 偏执(S148) 在竞技场里按描述生效：对手为夏侯兰时，毅力(B4104) 追加 3 次
2. 对手不是夏侯兰时不生效（与描述一致），日志会说明原因
3. 新增 `ArenaRuntime.PianZhi.cs`（条件词条的特例实现）

## 验证
- `dotnet build` 0 错误 0 警告

---

# v4.10.3 开发版（timeScale / Addressables / 写盘 收尾）

发布日期：2026-11-15　|　交付包：`CricketArena_4.10.3.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 修复
1. timeScale 所有权 + 异常兜底恢复（不干扰原版暂停/剧情）
2. Addressables 背景/头像句柄离开竞技场时统一 Release 并清悬空引用
3. 自定义人物设置只写一处，旧文件仍可读取迁移

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.10.2 开发版（词条上限 + 稳定性审计）

发布日期：2026-11-15　|　交付包：`CricketArena_4.10.2.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 新增 / 修复
1. 词条上限 12 → 30，超限提示
2. 修复预览计算的 CombatStat 内存泄漏（临时对象立即销毁）
3. 修复「存档残留 CricketArena 键 → 自动存档被永久屏蔽」的风险
4. 写档拦截日志 10 秒节流；specials_dump 仅 debug 产生；样式纹理重建时释放

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.10.1 开发版（字体缩放不再造成文字重叠）

发布日期：2026-11-15　|　交付包：`CricketArena_4.10.1.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`

## 修复
1. 所有文字样式开启裁剪：字体放大后长文本被截断，不会压到相邻控件
2. 字体缩放范围收紧为 0.80~1.15（更大字号用界面缩放）
3. 设置面板补充说明

## 验证
- `dotnet build` 0 错误 0 警告

---

# v4.10.0 开发版（界面缩放 / 字体缩放 / 窗口拖动）

发布日期：2026-11-15　|　交付包：`CricketArena_4.10.0.zip`　|　稳定版：`CricketArena_4.9.9_stable.zip`（回退 4.9.9）

## 新增
1. 「界面」按钮：界面缩放 0.6~1.8、字体缩放 0.8~1.6、恢复窗口位置
2. 全部窗口支持按住标题区域拖动，位置限制在屏幕内并持久化到 `ui.cfg`
3. 缩放/字体设置重启游戏后保留

## 验证
- `dotnet build` 0 错误 0 警告

---

# v4.9.9 正式稳定版（嘴攻台词归属修复）

发布日期：2026-11-15　|　稳定包：`CricketArena_4.9.9_stable.zip`　|　开发包：`CricketArena_4.9.9.zip`　|　回退：4.9.9

## 说明
本版已转正为正式稳定版：回退 DLL 同步为 4.9.9；历史稳定包（4.7.94 / 4.7.88 / 4.7.69）仍保留在 release 目录。


## 修复
1. 赵活判定改为依据 `#player` 配置（不再按名字），普通角色不会再说主角台词
2. 无特殊台词的角色统一说 `Common_001~015`（按原版文案校正：换行/错字/重复项）
3. debug 下打印 `[talk]` 便于核对

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.9.8 开发版（选人窗口误触关闭）

发布日期：2026-11-14　|　交付包：`CricketArena_4.9.8.zip`　|　回退：4.7.94

## 修复
1. 弹出层（选人/添加队员）打开时禁用锦标赛设置窗口控件，避免两个「关闭」重叠一起触发
2. 关闭弹出层后设置窗口恢复交互

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.9.7 开发版（选人界面排版与名字）

发布日期：2026-11-14　|　交付包：`CricketArena_4.9.7.zip`　|　回退：4.7.94

## 修复
1. 赵活在选人列表的说明文字与右侧数值重叠（缩短 + 截断）
2. 自定义名字污染其他人物：捏人匹配改为仅完全相同的角色 Key；卡片标题不再走 BaseName 兜底

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.9.6 开发版（数值自检与修复）

发布日期：2026-11-14　|　交付包：`CricketArena_4.9.6.zip`　|　回退：4.7.94

## 修复
1. 「数值」页「阴阳」覆盖不生效（键 `yinyang` 未处理）
2. 计算值以角色自带数值为下限，避免被 GameStat 上限压低
3. 面板天赋数与实际生效上限（16）对齐
4. 新增 `[check]` 数值自检（debug.flag）
5. 清理未使用的 `StatMap`

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.9.5 开发版（赵活改为初始属性）

发布日期：2026-11-14　|　交付包：`CricketArena_4.9.5.zip`　|　回退：4.7.94

## 变更
1. 赵活计算前把全部 `GameStat` 还原为默认值（`_default`），得到「新游戏初始」属性；
2. 血量/气力也取新游戏算出的值，不再用存档里的基数；
3. 天赋/武学/数值覆盖/助战/词条仍可自由配置。

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.9.4 开发版（移除装备功能）

发布日期：2026-11-14　|　交付包：`CricketArena_4.9.4.zip`　|　回退：4.7.94

## 变更
1. 移除「装备」页签、装备加成计算、装备等级/旗标读写、存档装备字段（旧存档多余字段忽略）；
2. 人物数值回到 4.8.3 算法：`Compute` 不再归零/套用装备状态；
3. 由此修复 4.9.1~4.9.3 期间「部分人物数值异常」（当时对所有角色都做了装备归零重算）。

## 验证
- `dotnet build` 0 错误 0 警告；`tests\engine` ALL OK

---

# v4.8.3 开发版（修复小队排序不生效）

发布日期：2026-11-14　|　交付包：`CricketArena_4.8.3.zip`　|　回退：4.7.94

## 修复
1. 小队赛前「排序」调整后，开战时不再被旧引用覆盖首名（排序真正生效）；
2. 调整后的出场顺序写回锦标赛队伍，同一队伍后续比赛沿用；
3. 开战日志打印实际出场顺序（`[tour] squad start … 顺序：A>B>C`）。

---

# v4.8.2 开发版（小队成员切换）

## 新增
- 小队赛前配置界面「切换」按钮：逐位查看队员的立绘/属性/天赋/武学/助战/词条；
- 标题显示「小队 N 人：…（第 X 位）」，「排序」可调整出场顺序。

---

# v4.8.1 开发版（小队赛前配置）

## 新增
- 锦标赛小队模式：每场对战前进入配置界面（显示阵容、人物锁定、可改背景/音乐）；
- 点「开战」才进入连战，首战使用队列第一位；
- 清掉上一场连战残留的自动开场标记，保证停在配置界面。

---

# v4.8.0 开发版（方案界面 / 人物栏 / 载入音乐）

## 调整
1. 方案列表显示：方案名 / 左 vs 右 / 场景·音乐·系列·赛制与规模·小队；
2. 人物栏摘要移到「数值」框顶部，不再被卡片边缘截断；
3. 载入方案后立即切换 BGM 并应用战斗场景。

---

# v4.7.99 开发版（赵活嘴炮按道德分档）

- 赵活嘴攻台词按道德三档：恶（15）/ 普（22）/ 善（15），优先按等级名判断，否则按比例；
- 修复「交换左右」把赵活换到右侧。

---

# v4.7.98 开发版（赵活台词与暗器）

- 赵活暗器动画使用原版主角自带（跳过自定义飞刀与拖尾），其他角色不变；
- 锦标赛完全排除赵活（随机池/随机配置/默认右方/选人列表/旧设置自动替换）。

---

# v4.7.97 开发版（赵活）

- 修复赵活模型显示异常（不再套用 NPC 的包裹/缩放/贴地）；
- 「我的角色」改名「赵活」，取消读取存档，天赋/武学/数值/助战/词条自由配置。

---

# v4.7.94 正式稳定版（回退目标）

1. 双败对阵图重画（胜者组/败者组镜像 + 中央总决赛区）；
2. 设置页说明换行、属性栏「修养」移到处世之后；
3. 与原版隔离、咖啡伴侣兼容、锦标赛三赛制 + 小队模式。
