using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using CricketArena;
using Mortal.Combat;

// 两个进程分别跑真正的 NetSession，避免单进程共享静态状态掩盖协议两端不一致。
internal static partial class SessionTest
{
    private static void Require(bool passed, string step)
    {
        if (!passed) throw new InvalidOperationException(step + " / " + NetSession.State + " / " + NetSession.Status);
    }

    private static void WaitFor(Func<bool> condition, string step)
        => Require(PumpUntil(condition, 8000), step);

    private static void PairMoves(bool host)
    {
        ArenaRuntime.RefreshCount = 0;
        var m = CombatManager.Instance = new CombatManager();
        ArenaRuntime.ResetSkillRulesRuntime();
        ArenaRuntime.LeftBuild.Talents[host ? "@skill:main" : "@skill:guest"] = 1;
        ArenaRuntime.RightBuild.Talents[host ? "@skill:guest" : "@skill:main"] = 1;
        ArenaRuntime.Applied.Clear();
        ArenaRuntime.RunSkillRulesOnPrepared();
        Require(string.Join(",", ArenaRuntime.Applied) == (host ? "mainL,guestR" : "mainR,guestL"), "开场技能在镜像两侧均房主先");
        ArenaRuntime.Applied.Clear();
        Require(NetSession.TryGetRuleSeed(out int seed), "共享规则种子");
        for (int i = 0; i < 32; i++)
        {
            // 模拟房主额外检查无关概率，原来共用全局序号时会影响对手的所有规则。
            if (host) ArenaRuntime.TestRoll(m.PlayerAction, "noise");
            bool actual = ArenaRuntime.TestRoll(host ? m.EnemyAction : m.PlayerAction, "guest");
            int position = ArenaRuntime.RulePosition("Cskill|guest|0", 1, i);
            Require(actual == (NetBattle.RuleRoll(seed, position, 100) < 50), "客端概率独立且镜像一致");
        }
        var own = new CombatActionResult { Action = CombatActionType.捅人 };
        var first = host ? m.PlayerAction : m.EnemyAction;
        var second = host ? m.EnemyAction : m.PlayerAction;
        first.Stat.Strength.FinalValue = host ? 20 : 66;
        second.NativeCost = 55;
        var opening = NetBattle.OpenRound(m);
        WaitFor(() => !opening.MoveNext(), "首回合开放出招");
        Require(NetBattle.CanPickRound(1), "首回合已同步");
        Require(!ArenaRuntime.RouteCommand(m, ref own.Action) && NetBattle.HasLocalPick, "双方点击原生指令进入换招");
        Require(NetBattle.LastPickName == (host ? "主招" : "客招"), "联机等待界面显示技能名");
        var exchange = NetBattle.Exchange(m, own);
        WaitFor(() => !exchange.MoveNext(), "换招完成");
        Require(NetBattle.GetCommittedMoves(1, out var h, out var c) && h == "main" && c == "guest", "双方选招同步");
        ArenaRuntime.Applied.Clear();
        m.PlayerAction.CurrentActionResult = own;
        m.EnemyAction.CurrentActionResult = m.EnemyActionSeen();
        ArenaRuntime.ResolveActiveMoves(m, own, m.EnemyActionSeen());
        Patch_CommandResult.Postfix(first);
        Patch_CommandResult.Postfix(second);
        Require(first.CurrentActionResult.Name == "主招" && second.CurrentActionResult.Name == "客招", "双方镜像亮招名称");
        var a = NetBattle.HostOutcome;
        var b = NetBattle.ClientOutcome;
        Require(a.Length == 4 && a[0].Damage == 33 && a[0].Counter && !a[0].Critical
            && a[1].Damage == MoveFormula.Miss && a[2].Damage == 25 && a[2].Critical && a[2].Counter
            && a[3].Damage == MoveFormula.Miss && b.Length == 2 && b[0].Damage == MoveFormula.Miss
            && b[1].Damage == 11 && b[1].Counter, "按段接收命中、克制和暴击");
        Require(string.Join(",", ArenaRuntime.Applied) == (host ? "mainR,guestL" : "mainL,guestR"), "房主先结算且目标镜像");
        ArenaRuntime.Applied.Clear();
        System.Collections.IEnumerator pair = null;
        Require(!Patch_MovePair.Prefix(m, m.PlayerAction, m.EnemyAction, ref pair), "双招替换原版拼招");
        RunRoutine(pair);
        Require(m.AnimationOrder == "weaponweaponweaponweaponultimateultimate", "双方视角均由房主先出手");
        Require(first.Animation == "weapon" && second.Animation == "ultimate" && first.CurrentActionResult.IsHit && second.CurrentActionResult.IsHit && first.Damage == -58 && second.Damage == -11
            && first.Stat.Data.CurrentStamina == 9 && second.Stat.Data.CurrentStamina == 10
            && second.Stat.Data.CurrentHealth == 40 && first.Stat.Data.CurrentHealth == 89, "两端角色属性不同仍按房主结算");
        Require(ArenaRuntime.MoveWait(second, ArenaRuntime.CurrentMove(second).Skill, 2) == 3, "多段独立冷却");
        Require(string.Join(",", ArenaRuntime.Applied) == (host ? "mainL,mainR,mainL,mainR,guestR" : "mainR,mainL,mainR,mainL,guestL"),
            "每段命中、克制冷却和暴击追加效果镜像，落空不触发");
        ArenaRuntime.Applied.Clear();
        m.CurrentRounds = 2;
        Require(ArenaRuntime.IsActionBanned(CombatActionType.捅人), "轮禁规则第 2 回合不可捅人");
        first.NativeCost = 0;
        second.NativeCost = 5;
        for (int round = 2; round <= 4; ++round)
        {
            m.CurrentRounds = round;
            second.Stat.Data.CurrentStamina = host ? 1 : 0;
            if (host) NetBattle.OnRoundResolved(round - 1);
            else
            {
                var state = NetBattle.WaitForAuthoritativeState(m, round);
                WaitFor(() => !state.MoveNext(), "回合末状态");
                Require(second.Stat.Data.CurrentStamina == 1, "上回合结束的气力正确");
            }
            Require(!NetBattle.CanPickRound(round), "回气前禁止抢先提交");
            if (host) second.Stat.Data.CurrentStamina = 10;
            opening = NetBattle.OpenRound(m);
            WaitFor(() => !opening.MoveNext(), "回气完成后才开招");
            Require(NetBattle.CanPickRound(round) && second.Stat.Data.CurrentStamina == 10, "开招气力已同步");
            var guestAction = round == 2 ? CombatActionType.暗器 : CombatActionType.捅人;
            var myAction = host ? CombatActionType.嘴砲 : guestAction;
            var other = host ? guestAction : CombatActionType.嘴砲;
            if (round == 2 && !host)
            {
                NetBattle.LocalPick(CombatActionType.捅人);
                Require(!NetBattle.HasLocalPick, "房规禁招可重选，不锁定闲置");
            }
            own = new CombatActionResult();
            exchange = NetBattle.Exchange(m, own);
            Require(exchange.MoveNext() && NetBattle.WaitingPick, "等待本轮点招");
            if (round == 3 && !host) NetBattle.LocalPick(myAction, "missing_move");
            else Require(!NetBattle.InterceptNativeAction(myAction), "原版按钮进入换招");
            Require(NetBattle.HasLocalPick, "点击后应成功锁定 " + myAction + " " + NetBattle.RetryNotice);
            WaitFor(() =>
            {
                if (!exchange.MoveNext()) return true;
                if (round == 3 && !host && NetBattle.WaitingPick && !NetBattle.HasLocalPick && NetBattle.AttemptFor(round) == 1)
                {
                    Require(NetBattle.RetryNotice.Length > 0, "被拒后提示重选");
                    NetBattle.LocalPick(myAction);
                }
                return false;
            }, "完成出招及必要重选");
            Require(NetBattle.AttemptFor(round) == (round == 3 ? 1 : 0), "重选次数");
            Require(own.Action == myAction && NetBattle.ForcedEnemy == other, "捅人未变闲置且对方指令正确");
            var foe = new CombatActionResult();
            own.Action = CombatActionType.無動作;
            NetBattle.RestoreRoundActions(round, own, foe);
            Require(own.Action == myAction && foe.Action == other, "原版覆盖意图后恢复双方指令");
            Require(!NetBattle.AcceptProposal(round, 0), "已裁定后拒收重复指令");
        }
        Require(ArenaRuntime.RefreshCount == (host ? 4 : 5), "每回合与重选同步后刷新按钮");
        second.UltimateLevel = CombatActionType.絕招3;
        Require(NetBattle.SanitizePick(second, CombatActionType.絕招2, "test") == CombatActionType.絕招3, "绝招按实时等级结算");
        if (!host) NetSession.SendChat("已验证捅人");
        else WaitFor(() => NetChat.LastIn?.EndsWith("|已验证捅人") == true, "对端确认招式已执行");
        CombatManager.Instance = null;
    }

    public static int PairOnly()
    {
        using var temp = new TempContent();
        PairHost();
        return fails;
    }

    private static void PairHost()
    {
        NetSession.Stop();
        var port = FreePort();
        try
        {
            int previousResults = ArenaRuntime.AfterResultCalls;
            ArenaRuntime.LeftBuild = new FighterBuild { CharId = "host" };
            ArenaRuntime.ChainMode = false;
            ArenaRuntime.Rules = ArenaRuleFlags.Rotation;
            ArenaRuntime.MaxTalentSlots = 48;
            ArenaRuntime.MaxSpecialCopies = 5;
            ArenaRuntime.MaxSupports = 6;
            ArenaRuntime.RoundLimit = 15;
            ArenaRuntime.ChainHeal = 80;
            File.WriteAllText(Plugin.CustomContentPath, """
             {"schema":1,"tutorial_examples_v1":1,"specials":[{"id":"pair","name":"合练","steps":[{"key":"def","value":5}]}],
             "books":[{"id":"a","atMaxSpecials":["@pair"]}],"equips":[],
             "skills":[{"id":"main","name":"主招","activeAction":"stab","staminaCost":3,"damageFormula":"5 + str + lv","moveCooldown":1,"animation":"weapon","hitChance":100,
                       "counterAction":"stab","counterPercent":125,"critPercent":200,
                       "extraHits":[{"damageFormula":"999","hitChance":0},{"damageFormula":"10","critChance":100},{"damageFormula":"5","hitChance":0}],
                       "rules":[{"when":"add","op":"heal","target":"self","value":1},{"when":"cast","op":"damage","target":"foe","value":2},
                                {"when":"movehit","op":"stamina","target":"self","value":1},
                                {"when":"movecrit","op":"damage","target":"foe","value":2},
                                {"when":"movecounter","op":"damage","target":"foe","value":1,"cooldown":1}]},
                       {"id":"guest","name":"客招","activeAction":"stab","staminaCost":0,"damageFormula":"30","moveCooldown":3,"animation":"ultimate","hitChance":0,"counterSkill":"main",
                       "extraHits":[{"damageFormula":"7"}],"rules":[{"when":"add","op":"heal","target":"self","value":1},{"when":"cast","op":"damage","target":"foe","value":3},{"when":"movehit","op":"heal","target":"self","value":1}]}],"supports":[{"id":"y","trigger":"hp<50","baseEffects":["C001"]}]}
            """);
            ArenaData.LoadCustomContent();
            var original = new FighterBuild { CharId = "original" };
            Require(ArenaData.TryBattleContent(new[] { original }, out var empty, out _) && empty == 0, "未装配时忽略作品库");
            original.Books["@book:a"] = 1;
            Require(ArenaData.TryBattleContent(new[] { original }, out var mainHash, out _) && mainHash != 0, "已装备的武学进入核对");
            var dep = ArenaData.GetCustomSpecial("@pair");
            dep.name += "!";
            Require(ArenaData.TryBattleContent(new[] { original }, out var newHash, out _) && newHash != mainHash, "武学赠送词条变化影响核对");
            dep.name = "合练";
            var spare = ArenaData.GetCustomSkill("@skill:guest");
            spare.desc = "与本局无关";
            Require(ArenaData.TryBattleContent(new[] { original }, out var unaffected, out _) && unaffected == mainHash, "未使用的额外技能不影响核对");
            spare.desc = "";
            dep.command.move = "guest";
            Require(ArenaData.TryBattleContent(new[] { original }, out var grant, out _) && grant != mainHash, "词条授招进入核对");
            spare.staminaCost++;
            Require(ArenaData.TryBattleContent(new[] { original }, out var changed, out _) && changed != grant, "间接授招气耗变化影响核对");
            spare.staminaCost--;
            dep.command.move = "";
            Require(NetSession.StartHost(port, "主"), "开房");
            var info = new ProcessStartInfo("dotnet") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
            info.ArgumentList.Add(Assembly.GetExecutingAssembly().Location);
            info.ArgumentList.Add("--pair-client");
            info.ArgumentList.Add(port.ToString());
            using var client = Process.Start(info);
            client.OutputDataReceived += (_, e) => { if (e.Data != null) Console.WriteLine("[client] " + e.Data); };
            client.ErrorDataReceived += (_, e) => { if (e.Data != null) Console.WriteLine("[client error] " + e.Data); };
            client.BeginOutputReadLine();
            client.BeginErrorReadLine();
            WaitFor(() => NetSession.PeerBuild?.CharId == "guest" && NetSession.PeerCustomCount == 0, "交换角色");
            Require(NetSession.AskStart(), "仅房主有未使用作品也能开战");
            WaitFor(() => !NetSession.StartAsked && NetSession.State == NetState.Lobby, "客机收到邀请并选择稍候");
            Check("双进程仅一方有未装配作品，无需清空或传包", true);
            Require(NetSession.SendCustomPack(), "发送包");
            WaitFor(() => NetSession.CustomMatched, "合并后两边指纹一致");
            Require(NetSession.AskStart(), "开战请求");
            WaitFor(() => NetSession.InBattle && NetBattle.Active, "房主开局");
            PairMoves(true);
            Check("双进程回气后捅人、失效招式重选、绝招等级、意图覆盖和重复指令", true);
            Check("双进程多段招式同步、暴击克制与附加效果、异端属性、命中伤害、气耗、冷却和动画一致", true);
            NetBattle.HostFinish(true);
            NetSession.SendNextWant(0);
            WaitFor(() => NetSession.State == NetState.Lobby && ArenaRuntime.AfterResultCalls == previousResults + 1, "房主回到候场");
            ArenaRuntime.ChainMode = true;
            ArenaRuntime.ChainLeft.Clear();
            ArenaRuntime.ChainLeft.Add(new FighterBuild { CharId = "host" });
            NetSession.SendChainMode(true);
            WaitFor(() => NetBattle.PeerQueue.Count == 2, "对方连战名单");
            Require(NetSession.AskStart(), "连战开战请求");
            WaitFor(() => NetSession.InBattle && NetBattle.ChainOn, "房主进入连战");
            var cm = Mortal.Combat.CombatManager.Instance = new Mortal.Combat.CombatManager();
            cm.PlayerAction.Stat.Data.CurrentHealth = 40;
            NetSession.SendPick(5, 1, true, 40, 90, 5, 6);
            WaitFor(() => NetSession.HasPeerPick && NetSession.PeerPickRound == 5, "房主首场收到招式");
            NetBattle.HostFinish(true);
            Require(NetBattle.NextOwnHp == 88 && NetBattle.NextPeerLine.StartsWith("guest2|"), "房主连战回血与换人");
            WaitFor(() => !NetSession.AwaitingResultAck, "确认连战换人");
            NetBattle.BeginNextFight();
            NetSession.SendPick(1, 2, true, 88, 100, 5, 6);
            WaitFor(() => NetSession.HasPeerPick && NetSession.PeerPickRound == 1, "房主次场收到招式");
            NetBattle.HostFinish(false);
            Require(NetBattle.ChainOver && NetBattle.SettleReady && !NetBattle.SettleLeftWon, "房主连战结束");
            Require(NetSession.InResult, "连战结束开启投票");
            NetSession.SendNextWant(0);
            WaitFor(() => NetSession.State == NetState.Lobby && ArenaRuntime.AfterResultCalls == previousResults + 2, "连战投票返回");
            Check("双进程连战：换人、回血、第二场首轮出招、反胜和投票", true);
            Require(client.WaitForExit(10000) && client.ExitCode == 0, "客端退出");
            Check("双进程环回：房规、传包、指纹、开战、换招、结算、投票返回、离房还原", true);
        }
        catch (Exception e) { Check("双进程环回", false, e.Message); }
        finally { NetSession.Stop(); }
    }

    public static int PairClient(int port)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        using var temp = new TempContent();
        // 双进程夹具用“无内容”旧基线；显式标记防止自动教程示例影响协议条数。
        File.WriteAllText(Plugin.CustomContentPath,
            """{"schema":1,"tutorial_examples_v1":1,"specials":[],"books":[],"supports":[],"skills":[],"equips":[]}""");
        try
        {
            ArenaData.LoadCustomContent();
            ArenaRuntime.LeftBuild = new FighterBuild { CharId = "guest" };
            Require(NetSession.StartJoin("127.0.0.1", port, "客"), "加入");
            WaitFor(() => NetSession.PeerAskedStart, "不使用自制内容时可收到邀请");
            NetSession.SendStartOk(false);
            WaitFor(() => NetSession.HasPendingPack, "等待内容包");
            Require(ArenaRuntime.MaxTalentSlots == 48 && ArenaRuntime.MaxSpecialCopies == 5 && ArenaRuntime.MaxSupports == 6
                && ArenaRuntime.Rules == ArenaRuleFlags.Rotation && ArenaRuntime.RoundLimit == 15 && ArenaRuntime.ChainHeal == 80, "同步六项房规");
            Require(ArenaRuntime.Local.MaxTalentSlots == 32 && ArenaRuntime.Local.Rules == ArenaRuleFlags.None, "本地设置保持原值");
            NetSession.ResolveCustomPack(true);
            Require(NetSession.CustomMatched && ArenaData.GetCustomSpecial("@pair")?.name == "合练"
                && ArenaData.GetCustomSupport("@sup:y")?.trigger == "hp<50", "客端合并");
            WaitFor(() => NetSession.PeerAskedStart, "等待开战");
            NetSession.SendStartOk(true);
            WaitFor(() => NetSession.InBattle && NetBattle.Active, "客端开局");
            PairMoves(false);
            WaitFor(() => NetSession.InResult && NetBattle.HostWon, "客端结算");
            NetSession.SendNextWant(0);
            WaitFor(() => NetSession.State == NetState.Lobby && ArenaRuntime.AfterResultCalls == 1, "客端回到候场");
            WaitFor(() => ArenaRuntime.ChainMode, "收到连战通知");
            // 后续连战只使用原版角色，私人作品差异不能阻止任何一场。
            ArenaData.GetCustomSkill("@skill:guest").desc = "客机的私人草稿";
            ArenaRuntime.ChainLeft.Add(new FighterBuild { CharId = "guest" });
            ArenaRuntime.ChainLeft.Add(new FighterBuild { CharId = "guest2" });
            NetSession.SendQueue(NetBattle.QueueText());
            WaitFor(() => NetSession.PeerAskedStart, "连战邀请");
            NetSession.SendStartOk(true);
            WaitFor(() => NetBattle.ChainOn && NetSession.HasPeerPick && NetSession.PeerPickRound == 5, "客端首场收到招式");
            NetSession.SendPick(5, 1, false, 0, 0, 0, 0);
            WaitFor(() => NetBattle.NextReady && NetBattle.ChainRound == 2, "客端收到换人");
            Require(NetBattle.NextPeerHp == 88 && NetBattle.NextOwnLine.StartsWith("guest2|"), "客端换人和回血");
            WaitFor(() => NetSession.HasPeerPick && NetSession.PeerPickRound == 1, "客端提前收到次场出招");
            NetBattle.BeginNextFight();
            Require(NetSession.HasPeerPick && NetSession.PeerPickAction == 2 && !NetBattle.HostEnded, "跨场首招未丢失");
            NetSession.SendPick(1, 1, false, 0, 0, 0, 0);
            WaitFor(() => NetBattle.ChainOver && NetBattle.SettleReady && !NetBattle.SettleLeftWon, "客端反胜");
            Require(NetSession.InResult, "连战结束开启投票");
            NetSession.SendNextWant(0);
            WaitFor(() => NetSession.State == NetState.Lobby && ArenaRuntime.AfterResultCalls == 2, "客端连战投票返回");
            Thread.Sleep(200); // 留给异步发送线程送完最后一票
            NetSession.Stop();
            Require(ArenaRuntime.MaxTalentSlots == 32 && ArenaRuntime.MaxSpecialCopies == 3 && ArenaRuntime.MaxSupports == 3
                && ArenaRuntime.Rules == ArenaRuleFlags.None && ArenaRuntime.RoundLimit == 0 && ArenaRuntime.ChainHeal == 0, "离房还原六项房规");
            return 0;
        }
        catch (Exception e) { Console.WriteLine("双进程客端失败 " + e); return 1; }
        finally { NetSession.Stop(); }
    }
}
