using System;
using Mortal.Core;
using UnityEngine;

namespace CricketArena
{
    /// <summary>
    /// 赵活（主角）的嘴攻台词，按「道德」分三档：
    /// 恶（B 组）/ 普（A 组）/ 善（C 组）。
    /// 只影响赵活自己的嘴炮台词，其他人物仍然走各自的原版/自定义台词。
    /// </summary>
    public static partial class ArenaData
    {
        // 通用嘴炮：+恶
        private static readonly string[] ZhaoHuoEvil =
        {
            "待我将你给活活捅死之后，还要把你老婆卖进窑子里！",
            "信不信老子一～刀子戳烂你个大胳膊？",
            "我这把刀子捅死过多少人你知道吗？\n今日这刀上又要多添一条亡魂，那就是你！",
            "你知道刀子要捅哪里，才可以令人死得最痛苦吗？\n我来教教你吧。",
            "捅死你不麻烦，\n麻烦的是等下要怎么处理你的尸体。",
            "事先问一下，你喜欢什么葬法？\n把你的尸首剁碎喂狗可以吗？",
            "我要把你的肝脏挂在你门派的牌匾上！",
            "我要用唐门毒药把你给毁容！",
            "欢迎体验被人残忍杀害的历程，\n好好享受你独一无二的死亡吧。",
            "我该捅你几刀，你才会意识到自己今天会死在这里？",
            "咿嘻嘻嘻嘻嘻杀杀杀杀杀杀杀杀杀杀杀！！！",
            "我要把你搞到后悔出生的地步！",
            "别想死得太轻易，\n我要凿开你的头盖骨灌蜂蜜进去喂苍蝇！",
            "吃屎啦！狗杂种！",
            "大家快来看啊！有个人形大粪在跟我打架！\n大家齐心协力捉了这妖怪去游街！",
        };

        // 通用嘴炮：普
        private static readonly string[] ZhaoHuoNeutral =
        {
            "你不要过来哦，不要冲动哦，我绝招准备好了哦？",
            "听过唐门地鸣雷吗？\n你脚边就有一颗。",
            "我这把刀子可是涂了毒药呀！\n见血封喉你信不信？",
            "你不靠近一点我绝招岂不是打不中你吗？\n过来呀！",
            "你已经进入了我独创绝招\n『龙戳凤捅杀人刺』的攻击范围了！",
            "你后面有鬼！\n是你的祖宗，他说你是不肖的畜牲，竟有龙阳之癖！",
            "我告诉你一个秘密······\n其实我是你失散多年的兄弟呀！哥哥！",
            "你长得真丑。",
            "哦哦哦哦！\n我手中这柄嗜血的妖刀拥有自己的灵魂，已经不听我使唤了！\n你快逃！趁我还能镇住它的时候！",
            "我告诉你一个秘密······\n其实我是你失散多年的祖宗呀！乖孙！",
            "你妈妈跟你老婆是同一个人，你这直娘贼！",
            "我日你个仙人板板！你个短命娃儿！",
            "嘿，嘿，嘿，还动？你再动？\n想干嘛？手爪爪痒了欠揍是吧？",
            "是你逼我使出绝招『远距离空间杀人法』的，喝啊！\n······就在刚才，你老妈死了。",
            "哼，连实力的差距都看不出来吗？想送死的便过来。\n我一记『流星飞燕翎』送你下地狱。",
            "你以为唐门何以人丁凋零？\n······只因见过我这『外·姓·弟·子』真实本领的人，\n都会被我灭口。",
            "你有没有觉得运气时穴道隐隐作痛？没有？\n没有的话，代表你已经中了我的独门剧毒。",
            "你已经中了我的独门剧毒，不立即自宫的话就会死······\n什么？你说你没有中毒？\n这不可能，除非你已经自宫了。",
            "好男不跟女斗，所以本侠不会跟你计较，阴阳人。",
            "喂，你有东西掉地上了，哎唷，是你的脑子哎。",
            "（舔刀子）",
            "竟然有人长得比我还难看，真有你的。",
        };

        // 通用嘴炮：+善
        private static readonly string[] ZhaoHuoGood =
        {
            "死亡不是终点，你还要在地狱受罚，真可怜。",
            "我们彼此武功都这么低，杂鱼何苦为难杂鱼，\n不如握手言和，你说是吧？",
            "有话好说，何必打打杀杀的呢？\n你也不想被我杀掉不是吗？",
            "一想到你等下会被我捅死，我就不禁动了恻隐之心。",
            "你不觉得我们应该先停战，\n好让你回家向生养你的母亲道别吗？",
            "注意了！我要用飞刀射你环跳、曲泉、三阴交等腿部穴道。\n千万别蹲下，否则你会被爆击而死！",
            "动手之前先等等，你有什么遗言先告诉我，\n我尽力帮你带到便是。",
            "你家人让你习武时，有想过你可能会被人打残打死吗？",
            "你就没想过，其实我武功高得要命，\n只不过是觊觎唐门小师妹的美色才自甘下贱屈居于唐门的吗？",
            "我劝你多呼吸一刻是一刻，毕竟我这一刀戳下去，你可能就死了。",
            "你差不多该适可而止了，我没有不伤你性命就打败你的把握。",
            "无知小辈，就让本座教训教训你。",
            "你家人在等你回家，他们却不知道，你再也回不去了。",
            "唯女子与小人难养也！\n你两者皆是，是谓女小人，极度难养！",
            "老而不死是为贼，你活太久啦！",
        };

        private static int _zhaoBand = -2;
        private static int _zhaoLine = -1;

        /// <summary>道德分档：-1 恶、0 普、1 善。</summary>
        public static int ZhaoHuoKarmaBand()
        {
            string tier = ZhaoHuoKarmaTier();
            if (!string.IsNullOrEmpty(tier))
            {
                if (tier.Contains("恶") || tier.Contains("惡") || tier.Contains("魔")) return -1;
                if (tier.Contains("善") || tier.Contains("侠") || tier.Contains("俠")
                    || tier.Contains("仁") || tier.Contains("圣") || tier.Contains("聖")) return 1;
            }
            // 没有等级文字时按比例兜底（<40% 恶、>60% 善）
            float r = 0.5f;
            try
            {
                int karma = 50, max = 100;
                var m = Mortal.Combat.CombatManager.Instance;
                var d = m?.PlayerAction?.Stat?.Data;
                if (d != null) karma = d.Karma;
                var st = PlayerStatManagerData.Instance?.Stats?.Get(GameStatType.道德);
                if (st != null && st.Max > 0) max = st.Max;
                if (max > 0) r = (float)karma / max;
            }
            catch { }
            if (r < 0.4f) return -1;
            if (r > 0.6f) return 1;
            return 0;
        }

        /// <summary>当前道德等级的显示名（如「侠客」「中庸」）。</summary>
        public static string ZhaoHuoKarmaTier()
        {
            try
            {
                var st = PlayerStatManagerData.Instance?.Stats?.Get(GameStatType.道德);
                if (st == null || st.LevelLength <= 0) return "";
                int karma = 50;
                var d = Mortal.Combat.CombatManager.Instance?.PlayerAction?.Stat?.Data;
                if (d != null) karma = d.Karma;
                int lv = GameStatUtils.GetGameStatLevel(karma, Mathf.Max(1, st.Max), st.LevelLength);
                lv = Mathf.Clamp(lv, 0, Mathf.Max(0, st.LevelLength - 1));
                if (st.LevelText == null || lv >= st.LevelText.Length) return "";
                return Loc("StatLevel/" + st.LevelText[lv], st.LevelText[lv]);
            }
            catch { return ""; }
        }

        /// <summary>按当前道德挑一句嘴炮台词（避免连续重复同一句）。</summary>
        public static string ZhaoHuoMouthLine()
        {
            int band = ZhaoHuoKarmaBand();
            var arr = band < 0 ? ZhaoHuoEvil : (band > 0 ? ZhaoHuoGood : ZhaoHuoNeutral);
            if (arr == null || arr.Length == 0) return null;
            int idx = UnityEngine.Random.Range(0, arr.Length);
            if (arr.Length > 1 && band == _zhaoBand && idx == _zhaoLine)
                idx = (idx + 1) % arr.Length;
            _zhaoBand = band;
            _zhaoLine = idx;
            if (Plugin.DebugMode)
                Plugin.Log.LogInfo("[arena] 赵活嘴炮 band=" + band + " line=" + idx + " tier=" + ZhaoHuoKarmaTier());
            return arr[idx];
        }
    }
}
