using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace CricketArena
{
    /// <summary>
    /// 4.29.49：可滚动、可选择复制的完整自制教程。教程文字是临时草稿，不会写入玩家配置；
    /// 「复制本页 / 复制全部」使用 GUIUtility.systemCopyBuffer，和普通文本框的 Ctrl+C 一样可直接贴到聊天或文本编辑器。
    /// </summary>
    public partial class ArenaOverlay
    {
        private static readonly string[] CustomTutorialPages =
        {
            "入门总览", "条件表达式", "词条·助战·武学·装备", "技能战斗规则", "数值键与示例", "排错·体检·联机"
        };
        private static int _customTutorialPage;
        private static int _customTutorialSynced = -1;
        private static string _customTutorialText = "";
        private static Vector2 _customTutorialScroll;

        private static string CustomTutorialCatalogLine(string label, string name, string id)
        {
            return label + "：" + (string.IsNullOrEmpty(name) ? "（目录未加载）" : name)
                + " [" + (string.IsNullOrEmpty(id) ? "目录未加载" : id) + "]";
        }

        private static string CustomTutorialPageText(int page)
        {
            page = Mathf.Clamp(page, 0, CustomTutorialPages.Length - 1);
            if (page == 0)
            {
                string catalogue = "\n【内置教程参考对象（已放入你的配置，可直接选用/复制后再改）】\n"
                    + "词条：教程词条·调息 [@tutorial_qixi]；教程词条·蚀脉 [@tutorial_duye]\n"
                    + "武学：教程武学·松风剑诀 [@book:tutorial_sword]\n"
                    + "技能：教程技能·回风心法 [@skill:tutorial_skill]（由松风剑诀练到 2 级学会）\n"
                    + "助战：教程助战·青囊随行 [@sup:tutorial_support]\n"
                    + "装备：教程装备·护心软甲 [@equip:tutorial_armor]\n"
                    + "这些条目覆盖 copies/rounds、逐级成长、逐级赠技、自定义技能规则、助战持续回合等常用写法。"
                    + "在选中角色的「词条」页搜索“教程”即可试用；想改造时复制到「自制…」编辑器另存新 id。\n"
                    + "所有内置示例均不借用原版资产，即使客户端没有安装对应内容包也能单独运行。\n";
                return
                    "【电子斗蛐蛐 · 自制内容完整教程】 " + Plugin.Version + "\n"
                    + "本页可滚动、可直接选中复制。下方的编辑框是临时草稿，改字不会写入配置；点「还原本页」可恢复原文。\n\n"
                    + "一、五个页签分别管什么\n"
                    + "· 词条：战斗中的被动状态效果（旧称 Special），可以写触发时机、几份、持续回合和效果步骤。\n"
                    + "· 武学：按等级成长的书。每升一级叠 perLevel，满级再叠 atMaxStats 并送词条/技能；atLevelTalents 可逐级送技能。\n"
                    + "· 助战：和词条共用字段，另可用 avatar 指定战斗中显示的人物头像、用 copies 设置同场叠加份数。\n"
                    + "· 技能：独立技能（borrow 留空，MOD 自算数值），或借用一条原版技能当其载体；onLearnSpecials 是学会时附带词条，rules 是学会后的战斗规则。\n"
                    + "· 装备：和武学共用等级字段，另用 slot 指定槽位；同槽位装备会按原版口径替换。\n\n"
                    + "二、最稳妥的制作流程\n"
                    + "1. 进入竞技场选人界面 → 点「自制…」→ 选页签 → 点「新建」。先填英文 id（内部唯一标识，建议只用小写字母、数字和下划线，例如 my_book）、显示用 name 和说明 desc。\n"
                    + "2. 选对象时可点「借用原版」挑原版技能/词条；自制条目的 key 会成为 @id 或 @skill:id，引用时写完整 @ 开头。\n"
                    + "3. 保存只写 MOD 自己的配置文件；需点右上「保存」才会写盘。改完回到角色/词条列表重新选择才会刷新战斗配置。\n"
                    + "4. 「重读」会放弃未保存修改，需在 5 秒内再点一次确认。换电脑或联机前用「导出包」；自己机器可用「自定义… → 导入包」或把 JSON 放回配置目录后重读。\n"
                    + "5. 右上「保存」→「关闭」，在竞技场角色配置里选用；进战斗后点「状态 → 技能」可核对获得的技能、层数与说明。\n\n"
                    + "三、原版的对应关系（帮助理解字段，不是要你改原版资产）\n"
                    + "原版武学是 Book 资产，按等级加 MartialLevelData 并授予天賦；词条是状态效果脚本（CombatStateEffectScriptable），有触发条件、图标、持续回合和效果单位；助战沿用支援状态类型；技能由 PlayerTalentData 管等级、冷却和战斗效果；装备由 UpgradeItemData 和 UpgradeItemLevel 管槽位与成长。自制功能用 JSON + MOD 运行时层复现代理，不直接修改原版资产。\n"
                    + catalogue + "\n"
                    + "四、先读哪一页\n"
                    + "写条件 → 「条件表达式」；填触发器/步骤/规则 → 「技能战斗规则」；记不清键名或想要可照抄 JSON → 「数值键与示例」；保存失败、规则不触发、联机指纹不一致 → 「排错·体检·联机」。\n\n"
                    + "提醒：教程里所有字段名、枚举值、缩写都按本版本 " + Plugin.Version + " 的解析器为准；旧论坛或旧版本草稿的字段名可能已经不再读取。";
            }
            if (page == 1)
            {
                return
                    "【条件表达式 —— 词条条件、规则 cond、触发器都通用】\n\n"
                    + "一、基本语法\n"
                    + "一个判断式 = 指标 + 比较符 + 数值（或另一个指标，可再偏移）。例：hp<50、round>=3、atk>=150、mp>foemp、hp>foehp+10。\n"
                    + "比较符：< 小于；> 大于；>= 大于等于；<= 小于等于；= 或 == 等于（两项相差 <0.01 当相等）。\n"
                    + "同时满足（且）：用 & 或 &&，也可用中文「且」「并且」「同时」「，」「、」。例 hp<50&round>=3。\n"
                    + "任一满足（或）：用 | 或 ||，也可用中文「或」。例 mp<20|hp<20。\n"
                    + "运算顺序：先算每一段「且」，再把各段用「或」连起来。hp<50&round>=3|hurt 表示（血<50 且回合≥3）或者 本回合受伤。\n"
                    + "留空＝恒成立（开战立即生效）。条件中可夹空格、全角空格和百分号，解析时会去掉；不支持括号和 ! 取反。\n"
                    + "数字可直接写小数，如 0.5；百分比指标用 0~100 的数，不写 %：hp<50 即血量低于五成。\n\n"
                    + "二、全部规范指标（英文键 → 含义）\n"
                    + "· hp → 当前血量百分比（0~100，血量上限为口径）。\n"
                    + "· hpv → 当前血量绝对值；也可简写 v（自己）；例 hpv<100、v<100。\n"
                    + "· maxhp → 最大血量/血量上限。\n"
                    + "· mp → 当前气力百分比（0~100）。  · mpv → 当前气力绝对值。  · maxmp → 最大气力/气力上限。\n"
                    + "· realm → 境界：0=未入境界，1=境界一，2=境界二，3=境界三（原版最高三境）。例 realm>=2。\n"
                    + "· round → 回合数（从 1 起）。  · poison → 中毒累积值。  · para → 麻痹累积值（别名 paralyzed、paralysis）。\n"
                    + "· atk → 攻击力。  · def → 防御力（别名 defence、defense）。\n"
                    + "· wdmg → 暗器伤害（别名 weapon、weapondamage）。  · udmg → 绝招伤害（别名 ult、ultimate、ultimatedamage）。\n\n"
                    + "三、看对手：给上述指标加 foe 前缀，或加中文前缀 对方 / 对手 / 敌方 / 敌人\n"
                    + "例：foehp（对手血量%）、foemp（对手气力%）、foerealm（对手境界）、foehpv、foemaxhp、foeatk、foedef、foewdmg、foeudmg。\n"
                    + "单独写 foe 等于 foehp。中文写法如「对方血量」「对手境界」也认。带 foe 的指标取对手快照；可以和自指标比较，右侧还可 ±常数：hp>foehp+10 表示我血比对面多 10%。\n"
                    + "注意：若词条/助战把「生效对象」设为对方，效果实际挂在对手身上。此时触发条件里的「对手/foe」指标按配置者视角互换，写条件前先确认生效对象。\n\n"
                    + "四、布尔事件与简写\n"
                    + "· hurt（别名 damaged、受伤）→ 本回合受过伤害；safe（别名 nohurt、未受伤）→ 本回合没受伤。\n"
                    + "· once → 只触发一次；once+hp<50 → 第一次血量低于 50 时只触发一次；once:条件 同样认。\n"
                    + "· every3 或 every 3 或 每3回合/每隔3回合 → 第 3、6、9…回合各执行一次；可接 +、# 或 ; 再加条件：every3+hp<50。N 范围 1~99；every1 等同于每回合。词条条件框写 each 表示每回合。\n"
                    + "· while+条件 / keep+条件 / 持续+条件 → 持续生效：条件满足挂上，不满足自动移除，再满足可重新挂上（原文也认 while:条件、持续 等）。\n"
                    + "· after3 / hold3 / 持续3回合 / 获得后3回合 / 3回合后 → 失效条件：从第一次获得起过 3 回合自动移除。N 范围 1~99。\n"
                    + "· 境界简写：境界一/境界1/一境/realm1 → realm>=1；境界二/realm2 → realm>=2；境界三/realm3 → realm>=3。加「及以上」同义。它们是「至少该境界」，例如三境也满足 realm>=1。\n"
                    + "· 其他口语简写：中毒 或 poisoned → poison>0；麻痹 或 paralyzed → para>0；满血 → hp>=100。\n"
                    + "· 旧版数字码仍兼容（不建议新写）：正整数 50 → hp<=50；大于等于200 的整数 220 → mp<=20（实际值减 200）；负整数 -3 → round>=3。\n\n"
                    + "五、规则 cond 的额外限制\n"
                    + "技能规则的 cond 在事件发生后判断。若要观察同一次事件造成的伤害/回合结束后的血量，请以实际战斗内刷新时序为准；词条/助战的触发条件用「条件设置」编辑器，两者共用上面的指标与语法。";
            }
            if (page == 2)
            {
                return
                    "【一、词条 / 助战 / 武学 / 装备 字段词典（JSON 键 → 含义）】\n\n"
                    + "配置文件是 BepInEx/config/lom.cricketarena_custom_content.json。根对象：schema（版本，当前为 1）、specials（词条数组）、books（武学数组）、supports（助战数组）、skills（技能数组）、equips（装备数组）。手工编辑前先备份或导出包。\n\n"
                    + "【词条与助战专用字段】\n"
                    + "· id → 内部唯一键。词条/助战实际游戏键前面会带 @；引用时写 @id。\n"
                    + "· name → 界面显示名。  · desc → 说明文字。\n"
                    + "· copies → 同场允许叠加的份数（1~9，默认 1）。多份各自计时、逐份移除。\n"
                    + "· rounds → 每一份持续几回合（0=永久；1~99=每份独立倒计时，到期撤回那一份）。\n"
                    + "· trigger → 生效条件/触发器，写法见「条件表达式」页。留空＝立即；支持 once、everyN、while+条件 等。\n"
                    + "· expire → 失效条件（到期/条件满足时移除），可写 afterN/holdN。\n"
                    + "· baseEffects → 同时挂上的原版词条 key 数组（如 C301）。不是自制 @ 键时只填原版 key。\n"
                    + "· avatar → 仅助战：战斗中人物头像用的人物 key（来自原版角色名册，如主界面角色）；留空用默认图标。\n"
                    + "· steps → 效果步骤数组，见下。词条与助战共用它；助战也可只用 baseEffects。\n\n"
                    + "【steps 的每一步：字段】\n"
                    + "· when → 时机：add=开战挂上时一次；round=每 N 回合；hurt=本回合挨打；hit=本回合命中；kill=对面倒下时；end=本回合结束。\n"
                    + "· every → when=round 时间隔多少回合（1~99，默认 1）。其他时机忽略。\n"
                    + "· op → 词条/助战 steps 实际支持五种：stat=改数值；heal=回血；stamina=回气；damage=扣血；effect=挂原版或 @自制词条（可带 duration）。trigger/remove 只属于「技能战斗规则 rules」，写在 steps 里会被忽略并在日志报 op 不认识。\n"
                    + "· target → 目标：self=自己；foe=对手。\n"
                    + "· key → 按 op 区分：stat 填数值键（hp/mp/str… 见下页，hp/mp 为百分比）；effect 填原版词条 key 或 @自制词条；steps 不使用 trigger/remove 的 key。\n"
                    + "· value → 固定数值：stat 加多少（可为负）；heal/stamina 回多少绝对值；damage 扣多少绝对值。rules 的 trigger/remove 另有专属语义。\n"
                    + "· pct → 百分比强度：stat 按目标当前值百分比（如 pct 10 当前值的 10%）；heal/stamina/damage 按最大血/最大气百分比。0=不用（用 value）。\n"
                    + "· from → 按另一数值键的当前值缩放（例 from=str 表示用体力）；非空时覆盖 pct。\n"
                    + "· ratio → from 的百分比（默认 100=一比一）；比如 from=str, ratio=50 表示取体力值的 50%。\n"
                    + "· duration → 限时回合数：steps 中 stat/effect 可填（0=本场持续；>0=限时），heal/stamina/damage 忽略此字段；rules 的 effect/remove/trigger 详情见技能规则页。\n"
                    + "· cond → 步骤自己的附加条件；写法见条件页，留空恒真。steps 和 rules 都可用。\n"
                    + "· chance → 触发概率百分数 0~100（100 必触发，0 不触发）。rules 和 steps 都支持，缺省为 100。\n"
                    + "· cooldown → 技能规则、词条和助战步骤均可设置 0~99。各层各步骤独立计时，0 无冷却。\n\n"
                    + "【武学与装备（Book 系）字段】\n"
                    + "· id / name / desc → 唯一标识、名字、说明。\n"
                    + "· type → 分类显示名（如 刀劍、内功、自制）；纯显示，武学编辑器里可填。\n"
                    + "· maxLevel → 等级上限（1~30，默认 10）。\n"
                    + "· curves → 武学、技能和装备的逐级曲线，如 dex 的 [5,8,14] 在 1、2 级分别加 3、9。后续沿用 9，可与每级、满级加成叠加。\n"
                    + "· perLevel → 每级加成的对象：键=数值键，值=每级增加量；重算时乘以等级。\n"
                    + "· atMaxStats → 练满级后再额外加的数值对象（键和值同上）。\n"
                    + "· atMaxSpecials → 满级额外获得的词条 key 数组（可写 @自制词条）。\n"
                    + "· atMaxTalents → 满级额外授予的技能 Id 数组（原版或 @skill:自制技能）。\n"
                    + "· atLevelTalents → 逐级授予技能：键是等级（字符串，如 \"2\"），值是技能 Id 数组；练到该级就学会。\n\n"
                    + "【装备专属】\n"
                    + "· slot → 槽位中文名：防具、武器、平射、抛射、陷阱、制毒、炼丹；槽位相同的装备会互相替换。其余 perLevel/atMaxStats 同武学。\n\n"
                    + "【技能专属（CustomSkillDef，继承武学的全部 Book 字段）】\n"
                    + "· borrow → 留空=独立技能，由 MOD 自算数值与效果；填原版技能 Id=借用那条原版技能当载体/附带其效果。载体合法才能用。\n"
                    + "· onLearnSpecials → 学会这个技能时附带的词条 key 数组（可含 @ 自制词条）。\n"
                    + "· rules → 技能战斗规则数组，字段与 steps 相同，此外完整支持 trigger 与 remove；详情转「技能战斗规则」页。";
            }
            if (page == 3)
            {
                return
                    "【技能战斗规则 rules —— 每条是一个 CustomStep】\n"
                    + "规则在技能学会后按战斗事件自动执行。一条规则的所有限制（when/every/cond/chance/cooldown）都满足才触发；执行成功后开始冷却。rules 按数组顺序逐条检查。\n\n"
                    + "一、when 的七种合法值（枚举名与中文）\n"
                    + "· add → 开战后一次性触发（默认值），通常放常驻增益。\n"
                    + "· round → 每 every 回合触发一次；every=1 每回合，every=3 第3、6、9…回合。\n"
                    + "· hurt → 持有者本回合挨打/受伤时触发。\n"
                    + "· hit → 持有者本回合命中/打中对手时触发。\n"
                    + "· kill → 持有者的对面倒下时触发。\n"
                    + "· end → 本回合结束时触发。\n"
                    + "· cast → 选中主动招式或由 trigger 调用时执行，可带 cond/chance/cooldown。\n· activeAction → 点击主动动作切换，选择捅人、嘴攻、暗器、备揍或绝招，可添加施放规则或启用公式攻击。主动招式默认替换原版按钮。点「备选指令」可选原招或其他招式。\n"
                    + "· staminaCost → -1 沿用原版，0 免费，正数为固定耗气。moveCooldown → 独立冷却，填 2 时第 1 回合用，第 4 回合恢复。选招确定即扣固定气耗并进入冷却，未命中也计入。\n"
                    + "· damageFormula → 例如 12 + str * 0.8 + lv * 3 - foedef * 0.5。读取施放前的数值，lv 是技能等级，hp/mp 是当前血量和气力。还可用 str sta dex sword fist wpn talk def，对手属性加 foe 前缀。\n"
                    + "· 公式攻击单独判定 hitChance（0～100），animation 可跟随动作或选 attack 近战、weapon 暗器、ultimate 绝招。仍需通过原版出手判定。每段公式给出基础伤害，cast 规则在施放时执行，即使未命中也会生效。\n"
                    + "· 自制 → 技能 → 示例招式 → 保存。给角色装备词条「逐翎令」，不要另学「追风双翎」。境界二以上且招式可用时，R 暗器变为追风双翎，扣 12 气。冷却时恢复原指令。\n"
                    + "· 主动技能默认替换对应指令，也可切换为仅备选招式。被动技能和词条可只改名称，保留原版效果与耗气。词条选择授招时，使用该主动技能的动作、公式与冷却，未学时按 1 级结算，词条消失时撤回。\n"
                    + "· 指令条件如 realm>=2 或 hp<50。同槽优先级高者先用，同级按来源编号排序。指令名留空就用招式名或来源名。说明文字不参与判定，请另设规则和条件。\n"
                    + "· 点「添加一段」设置 extraHits。整招最多 8 段，每段可设公式、命中率、暴击率。未命中继续下一段，任一方死亡就停。整招只扣一次气、只进入一次冷却。\n"
                    + "· critChance 为暴击率，critPercent 为暴击倍率百分比。counterAction 克制动作，counterSkill 克制指定招式编号，匹配其一就乘一次 counterPercent。倍率默认 150%，暴击可与克制相乘，不改变原版出手资格。\n"
                    + "· 战斗规则选择 movehit 本招每段命中、movecrit 本招每段暴击、movecounter 本招克制命中。追加回气、挂词条等都可设置条件、概率与冷却。规则冷却 0 可每段触发，正数冷却从第一次触发开始计算。\n\n"
                    + "二、op 的七种合法值\n"
                    + "· stat → 改数值。key=27个数值键之一（hp/mp 是百分比，其他多为绝对值/战斗属性，见下页）；value 为固定加值（可负），或 pct 按当前值百分比、from+ratio 按另一个属性的比例。target=self/foe 指定给谁。\n"
                    + "· heal → 回血（目标血量上限的 pct% 或固定 value 点），不超上限。\n"
                    + "· stamina → 回气（同样用 pct 或 value）。\n"
                    + "· damage → 扣血（pct% 或 value 点），不会把目标打到 1 以下直接杀死；需要击杀请用其他效果组合或原版词条。\n"
                    + "· effect → 给目标挂原版/自制词条 key。key 可写 @自制词条；duration=0 本场保留，duration>0 限时。sourceKey 由 skill id 自动标记来源，用于后续 remove。\n"
                    + "· trigger → 调用另一条自制技能的 cast 规则：key 写 @skill:<id>（如 @skill:my_skill_2）。可递归，但最多深度 8，避免循环；value/duration 不用。\n"
                    + "· remove → 移除词条/助战，或封印技能规则。key 写目标 key 或 @skill:<id>；duration 决定限时：对普通效果，duration=0 立即移除该来源整份；duration>0 移除并在此回合数内阻止来源再挂；对技能 key，duration=0 整场封印其规则，>0 暂时封印。具体按目标类别，不确定时先用短 duration 测试。\n\n"
                    + "三、其余字段的默认值与易错点\n"
                    + "· every 默认 1，只在 when=round 生效（N 限制 1~99）。\n"
                    + "· target 默认 self（自己）；伤害/削弱对手时一定写 foe。\n"
                    + "· pct 与 value 同时为 0 → 不产生实际数值（chance 仍消耗）。\n"
                    + "· 百分比按最终上限/最终战斗值口径计算；stat 施加后会被纳入后续属性重算，不会永久改坏原版基础值。\n"
                    + "· from 非空时 pct 被忽略；ratio 默认 100。from/ratio 只对 op=stat 有意义。\n"
                    + "· cond 留空恒真；多个条件用 & 连接、或组用 |；不支持括号/取反。条件按持有者视角求值，见条件页的对手说明。\n"
                    + "· chance 100 默认必触发，0 不触发；随机抽取已接入联机共享随机流，双方结果一致。\n"
                    + "· cooldown=N 表示触发后要再经过 N 个完整回合才可再次触发：例如 N=1，本轮触发后下一回合仍在冷却，再下一次同事件才可能触发；0 无冷却。\n"
                    + "· effect 的来源：技能挂出的词条/助战会自动记来源，自制技能被移除/封印时要一起收回其赠予效果；联机双方必须指纹一致。\n\n"
                    + "四、可照抄的两条规则（放在技能编辑器「战斗规则」里）\n"
                    + "规则1：when=add，op=stat，target=self，key=str，value=5 → 开场体力/力量属性 +5。\n"
                    + "规则2：when=round，every=3，cond=hp<50，chance=100，cooldown=0，op=damage，target=foe，pct=3 → 每3回合检查，自己血量<50%时对对面造成其最大气血 3% 的伤害。\n"
                    + "规则3：when=round，every=2，cond=foehp<80，op=stat，target=foe，key=wpoison，value=4 → 每2回合在对手气血低于80%时给对手增加4点血毒。\n"
                    + "（想挂原版词条时，op=effect 的 key 必须是当前目录真实存在的原版 key；不确定时先用内置教程词条 @tutorial_duye 试通，再在游戏里用选择器选原版条目。）";
            }
            if (page == 4)
            {
                return
                    "【一、27 个数值键（stat 可用全部，perLevel、curves、atMaxStats 用前 19 个）】\n"
                    + "同一组键也用于技能面板与数值页。hp/mp 在这里表示百分比口径；回复/百分比伤害请看规则页。\n"
                    + "· hp=血量   · mp=气力   · str=体力   · sta=内力   · dex=轻功   · training=修养\n"
                    + "· talk=嘴力   · fate=命运   · def=防御   · karma=道德   · disp=性情   · beh=处世\n"
                    + "· sword=刀剑   · fist=拳掌   · wpn=暗器   · inner=内功   · pres=抗毒   · pares=抗麻\n"
                    + "· mental=心相   · wpoison=血毒   · wnerve=神经毒   · stab=捅人   · blockcut=备揍\n"
                    + "· hdmg=暗器伤害   · hit=命中   · dice=骰子   · atkdice=攻击骰\n\n"
                    + "注意区分：condition 的 mpv=当前气力绝对值，而 stat key 的 mp=气力成长值；condition 的 atk/def/wdmg/udmg 读取战斗即时值，stat key 的 def 是防御成长。填写时按所在输入框的语义，不要混用。\n\n"
                    + "【二、可照抄的自制词条 JSON 片段（仅片段，不是完整文件；手改前先导出备份）】\n"
                    + "{\n"
                    + "  \"id\": \"my_poison\",\n"
                    + "  \"name\": \"测试：见血封喉\",\n"
                    + "  \"desc\": \"对手血量低于五成时，每2回合令其中毒累积增加3；三份上限，每份持续2回合。\",\n"
                    + "  \"copies\": 3,\n"
                    + "  \"rounds\": 2,\n"
                    + "  \"trigger\": \"foehp<50&round>=2\",\n"
                    + "  \"expire\": \"after4\",\n"
                    + "  \"baseEffects\": [],\n"
                    + "  \"steps\": [\n"
                    + "    { \"when\": \"round\", \"every\": 2, \"op\": \"stat\", \"target\": \"foe\", \"key\": \"wpoison\", \"value\": 3, \"pct\": 0, \"from\": \"\", \"ratio\": 100, \"duration\": 0 }\n"
                    + "  ]\n"
                    + "}\n"
                    + "说明：id 在词条命名空间唯一；trigger 用 foehp 按对手血量判定；round>=2 时第2、4、6…回合执行 stat 增加 target=foe 的血毒；rounds 让每份独立计时，copies 允许三份叠加；expire=after4 从首次获得起4回合移除。\n\n"
                    + "【三、可照抄的技能与武学 JSON 片段】\n"
                    + "{\n"
                    + "  \"id\": \"my_book\",\n"
                    + "  \"name\": \"测试：吐纳术\",\n"
                    + "  \"desc\": \"每级增加2点内力；三级起学会技能；练满送词条。\",\n"
                    + "  \"type\": \"内功\",\n"
                    + "  \"maxLevel\": 3,\n"
                    + "  \"perLevel\": { \"str\": 2 },\n"
                    + "  \"atMaxStats\": { \"def\": 5 },\n"
                    + "  \"atMaxSpecials\": [\"@my_poison\"],\n"
                    + "  \"atLevelTalents\": { \"3\": [\"@skill:my_skill\"] }\n"
                    + "}\n"
                    + "{\n"
                    + "  \"id\": \"my_skill\",\n"
                    + "  \"name\": \"测试：回气要领\",\n"
                    + "  \"desc\": \"学会后每回合回复气力，低血量时额外回血。\",\n"
                    + "  \"maxLevel\": 1,\n"
                    + "  \"borrow\": \"\",\n"
                    + "  \"onLearnSpecials\": [],\n"
                    + "  \"rules\": [\n"
                    + "    { \"when\": \"round\", \"every\": 1, \"op\": \"stamina\", \"target\": \"self\", \"pct\": 5, \"chance\": 100, \"cooldown\": 0, \"cond\": \"\" },\n"
                    + "    { \"when\": \"round\", \"every\": 2, \"op\": \"heal\", \"target\": \"self\", \"pct\": 3, \"cond\": \"hp<50\" }\n"
                    + "  ]\n"
                    + "}\n"
                    + "注意：上段技能/武学是独立示意对象；键名/引用须与实际保存后的 key 完全一致。最省事的做法是先在界面新建对应词条与技能，确认生成 id，再粘贴或改值。\n\n"
                    + "【四、装备/助战字段提示】\n"
                    + "助战 JSON 与词条同形，另支持 avatar（人物 key）；装备 JSON 与武学同形，另支持 slot（防具/武器/平射/抛射/陷阱/制毒/炼丹）。类型、冷却、概率都区分大小写：英文键和枚举值统一用小写。";
            }
            return
                "【排错、体检与联机】\n\n"
                + "一、保存/不生效的常见原因\n"
                + "1. 看界面最下方状态栏的「已保存：…」或「保存失败：…」与 ArenaRuntime.ConfigStatus。若有未登记技能载体警告，先为该技能选择合法载体或改独立技能清空 borrow。\n"
                + "2. 保存成功不等于已写进角色配置：要在角色界面选择/装备该词条、武学或技能，并保存角色预设/槽位；进战斗状态页核对已获得技能与层数。\n"
                + "3. 引用 key 要完整：自制词条/助战是 @id（如 @my_poison），自制技能是 @skill:id（如 @skill:my_skill）；少 @、大小写不同或改名后未更新引用都找不到。\n"
                + "4. 改完 JSON 后点「重读」需连续两次确认；或回主界面重新进入。重读失败时看 BepInEx/LogOutput.log 中 [custom]、[cond]、[skillrule] 前缀的日志；配置报告在 BepInEx/config 的 custom_content_report.txt。\n"
                + "5. 条件永远不成立时：用配置体检检查未识别条件；对照条件页确认 hp/mp 是百分比而不是绝对值、foehp 才是对手血量、realm>=1 至少一境、every3 的回合与 hurt/hit 方向。\n"
                + "6. 规则不触发：确认 when 是七种枚举之一、技能已经学会且未被 remove 封印、chance>0、目标冷却已过；cast 规则通过主动招式或其他技能的 trigger 调用。\n\n"
                + "二、配置体检（规则自测）\n"
                + "在竞技场工具里运行「配置体检」会调用 ArenaRuntime.AuditConditions/AuditCustomConds，检查所有词条、助战、自制技能规则的条件语法及 cooldown 等明显可疑设置。体检提示「看不懂」的英文键通常拼错或不属于本版本；不要用未知条件期待它生效。\n\n"
                + "三、远程联机注意\n"
                    + "· 双方必须使用同一版本 MOD（当前 " + Plugin.Version + "），并在开战前由房主发送最新自制内容包；客户端在「自制 → 导入包」合并后让双方指纹一致（CustomMatched）。指纹不一致时会被阻止开局，请先同步内容再开战。\n"
                + "· 随机事件（行动失败检定、反制/先制、伤害骰、限定出招、状态效果触发和规则 chance）走同一回合共享随机流；规则 chance/cooldown 两端必须相同才会算出同一结果。\n"
                + "· 操作前先选好自己的指令；强制限定出招时只点当前高亮允许的按钮。若界面显示与网络日志不一致，按 BepInEx/LogOutput.log 的 [net]、[net-rng]、[action-check]、[skillrule] 行收集双方日志。\n"
                + "· 联机双方不能使用各自不同的自制包版本，也不能指望客户端单端保存的中途改动立刻同步到房主；先停战导出/导入、同步版本后再开。\n\n"
                + "四、反馈问题的模板\n"
                + "请附：MOD 版本、是否联机（房主/客端）、截图、复现步骤、相关自制 id 的 JSON、BepInEx/LogOutput.log 中最后 50 行。说明「期望发生什么 / 实际发生什么」，可最快定位。";
        }

        private static void CopyCustomTutorial(int mode)
        {
            string text;
            if (mode == 0) text = _customTutorialText ?? "";
            else
            {
                var sb = new StringBuilder();
                for (int i = 0; i < CustomTutorialPages.Length; i++)
                {
                    if (i > 0) sb.Append("\n\n");
                    sb.Append("========== ").Append(CustomTutorialPages[i]).Append(" ==========\n");
                    sb.Append(CustomTutorialPageText(i));
                }
                text = sb.ToString();
            }
            GUIUtility.systemCopyBuffer = text;
            _customMsg = mode == 0 ? "已复制当前教程页，可直接 Ctrl+V 粘贴。" : "已复制全部教程，可直接 Ctrl+V 粘贴。";
        }

        private static void DrawCustomTutorial(Rect rect)
        {
            GUI.Box(rect, "", UiTheme.Box);
            float x = rect.x + 14f;
            float y = rect.y + 10f;
            float iw = rect.width - 28f;
            if (_customTutorialSynced != _customTutorialPage || _customTutorialText == null)
            {
                _customTutorialPage = Mathf.Clamp(_customTutorialPage, 0, CustomTutorialPages.Length - 1);
                _customTutorialText = CustomTutorialPageText(_customTutorialPage);
                _customTutorialSynced = _customTutorialPage;
            }
            float gap = 4f;
            float tw = (iw - gap * (CustomTutorialPages.Length - 1)) / CustomTutorialPages.Length;
            for (int i = 0; i < CustomTutorialPages.Length; i++)
            {
                if (UiTheme.Btn(new Rect(x + i * (tw + gap), y, tw, 28f), CustomTutorialPages[i],
                    i == _customTutorialPage ? UiTheme.TabOn : UiTheme.TabOff))
                {
                    _customTutorialPage = i;
                    _customTutorialSynced = -1;
                    _customTutorialScroll = Vector2.zero;
                }
            }
            y += 34f;
            float copyAllW = 106f, copyW = 92f, resetW = 76f;
            float right = x + iw;
            if (UiTheme.Btn(new Rect(right - copyAllW, y, copyAllW, 26f), "复制全部", UiTheme.Button)) CopyCustomTutorial(1);
            right -= copyAllW + 5f;
            if (UiTheme.Btn(new Rect(right - resetW, y, resetW, 26f), "还原本页", UiTheme.Button))
            {
                _customTutorialText = CustomTutorialPageText(_customTutorialPage);
                _customTutorialSynced = _customTutorialPage;
                _customTutorialScroll = Vector2.zero;
            }
            right -= resetW + 5f;
            if (UiTheme.Btn(new Rect(right - copyW, y, copyW, 26f), "复制本页", UiTheme.Button)) CopyCustomTutorial(0);
            right -= copyW + 8f;
            string hint = "可滚轮/拖动；可点入下方编辑框后 Ctrl+A、Ctrl+C 复制，粘贴请用 Ctrl+V。";
            UiTheme.LabelFit(new Rect(x, y + 2f, Mathf.Max(0f, right - x), 22f), hint, UiTheme.Small);
            y += 32f;

            Rect view = new Rect(x, y, iw, Mathf.Max(40f, rect.yMax - 8f - y));
            float scrollW = 24f;
            float editX = 10f;
            float editW = Mathf.Max(80f, view.width - scrollW - editX * 2f);
            var area = new GUIStyle(UiTheme.Field);
            area.wordWrap = true;
            area.alignment = TextAnchor.UpperLeft;
            area.fontSize = 13;
            area.padding = new RectOffset(12, 12, 10, 10);
            area.normal.background = null;
            area.hover.background = null;
            area.active.background = null;
            area.focused.background = null;
            area.normal.textColor = UiTheme.Ink;
            area.hover.textColor = UiTheme.Ink;
            area.active.textColor = UiTheme.Ink;
            area.focused.textColor = UiTheme.Ink;
            area.clipping = TextClipping.Clip;
            float textH = area.CalcHeight(new GUIContent(_customTutorialText ?? ""), editW);
            float contentH = Mathf.Max(view.height - 2f, textH + 40f);
            _customTutorialScroll = GUI.BeginScrollView(view, _customTutorialScroll, new Rect(0f, 0f, view.width - scrollW, contentH));
            _customTutorialText = GUI.TextArea(new Rect(editX, 8f, editW, textH + 24f), _customTutorialText ?? "", area);
            GUI.EndScrollView();
        }
    }
}
