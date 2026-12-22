using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using CricketArena;
using Mortal.Combat;

// 联机会话的端到端测试：本进程里只跑「一方」，另一方用裸 TCP 手写协议扮演，
// 这样既能跑真实的 NetSession/NetBattle 代码（它们是 static 的，一个进程只能有一方），
// 又不用两台机器。
internal static partial class SessionTest
{
    private static int fails;

    private static void Check(string what, bool ok, string why = "")
    {
        if (ok) { Console.WriteLine("OK   " + what); return; }
        fails++;
        Console.WriteLine("FAIL " + what + (why.Length > 0 ? "  <- " + why : ""));
    }

    private static int FreePort()
    {
        var lis = new TcpListener(IPAddress.Loopback, 0);
        lis.Start();
        int port = ((IPEndPoint)lis.LocalEndpoint).Port;
        lis.Stop();
        return port;
    }

    private static bool PumpUntil(Func<bool> done, int ms)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds <= ms)
        {
            NetSession.Tick();
            UnityEngine.Time.realtimeSinceStartup += 0.005f;
            if (done()) return true;
            Thread.Sleep(3);
        }
        return done();
    }

    private sealed class Peer
    {
        public NetLink Link;
        private readonly List<NetLink.NetFrame> _pending = new List<NetLink.NetFrame>();

        public void Attach(TcpClient c)
        {
            Link = new NetLink();
            Link.Adopt(c);
        }

        /// <summary>4.29.12：连接和发送都搬到后台线程了，等对端消息时主循环得一起转，否则 Hello 发不出去。</summary>
        public bool HasPumping(ushort msg, int timeoutMs, out NetLink.NetFrame frame)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds <= timeoutMs)
            {
                for (int i = 0; i < _pending.Count; i++)
                    if (_pending[i].Msg == msg) { frame = _pending[i]; _pending.RemoveAt(i); return true; }
                NetSession.Tick();
                UnityEngine.Time.realtimeSinceStartup += 0.005f;
                NetLink.NetFrame f;
                if (Link != null && Link.TryReceive(out f))
                {
                    if (f.Msg == msg) { frame = f; return true; }
                    _pending.Add(f);
                }
                Thread.Sleep(2);
            }
            frame = default(NetLink.NetFrame);
            return false;
        }

        public bool Has(ushort msg, int timeoutMs, out NetLink.NetFrame frame)
        {
            for (int i = 0; i < _pending.Count; i++)
                if (_pending[i].Msg == msg) { frame = _pending[i]; _pending.RemoveAt(i); return true; }
            var sw = System.Diagnostics.Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds <= timeoutMs)
            {
                NetLink.NetFrame f;
                if (Link.TryReceive(out f))
                {
                    if (f.Msg == msg) { frame = f; return true; }
                    _pending.Add(f);
                }
                else Thread.Sleep(2);
            }
            frame = default(NetLink.NetFrame);
            return false;
        }
    }

    public static int Run()
    {
        fails = 0;
        using var temp = new TempContent();
        ArenaData.LoadCustomContent();
        // 新模板会自带六条教程示例；旧流程测试需要一个不含示例的稳定夹具。
        // 教程示例本身的迁移/保留行为由 TutorialExamplesFlow 单独覆盖。
        ResetCustomContentForCoreTests();
        RuleFlow();
        ActionRollFlow();
        RuleRollFlow();
        SharedRngFlow();
        AuthoritativeStateFlow();
        RandomPolicyFlow();
        try { HostFlow(); }
        catch (Exception e) { Check("房主流程不抛异常", false, e.GetType().Name + ": " + e.Message); NetSession.Stop(); }
        try { ClientFlow(); }
        catch (Exception e) { Check("客端流程不抛异常", false, e.GetType().Name + ": " + e.Message); NetSession.Stop(); }
        try { ReconnectFlow(); }
        catch (Exception e) { Check("重连流程不抛异常", false, e.GetType().Name + ": " + e.Message); NetSession.Stop(); }
        try { ForcedFlow(); }
        catch (Exception e) { Check("限定出招流程不抛异常", false, e.GetType().Name + ": " + e.Message); NetSession.Stop(); }
        try { ManualFlow(); }
        catch (Exception e) { Check("手操流程不抛异常", false, e.GetType().Name + ": " + e.Message); NetSession.Stop(); }
        PairHost();
        CustomFlow();
        SkillRuleTests();
        TutorialExamplesFlow();
        Console.WriteLine(fails == 0 ? "SESSION OK" : ("SESSION FAILURES " + fails));
        return fails;
    }

    private static void AuthoritativeStateFlow()
    {
        bool oldFighting = ArenaRuntime.Fighting;
        NetSession.Stop();
        NetBattle.Reset();
        NetSession.Role = NetRole.Client;
        NetSession.State = NetState.InBattle;
        NetBattle.Active = true;
        ArenaRuntime.Fighting = true;
        var cm = new CombatManager { CurrentRounds = 2 };
        cm.PlayerAction.Stat.Data.MaxHealth = 100;
        cm.PlayerAction.Stat.Data.CurrentHealth = 99;
        cm.PlayerAction.Stat.Data.MaxStamina = 100;
        cm.PlayerAction.Stat.Data.CurrentStamina = 1;
        cm.EnemyAction.Stat.Data.MaxHealth = 100;
        cm.EnemyAction.Stat.Data.CurrentHealth = 98;
        cm.EnemyAction.Stat.Data.MaxStamina = 100;
        cm.EnemyAction.Stat.Data.CurrentStamina = 2;

        NetBattle.OnRoundState(1, 70, 80, 5, 6);
        var wait = NetBattle.WaitForAuthoritativeState(cm, 2);
        bool more = wait.MoveNext();
        Check("客户端进入下一回合前应用房主权威状态", !more
            && cm.PlayerAction.Stat.Data.CurrentHealth == 80
            && cm.EnemyAction.Stat.Data.CurrentHealth == 70
            && cm.PlayerAction.Stat.Data.CurrentStamina == 6
            && cm.EnemyAction.Stat.Data.CurrentStamina == 5,
            cm.PlayerAction.Stat.Data.CurrentHealth + "/" + cm.EnemyAction.Stat.Data.CurrentHealth);
        cm.PlayerAction.Stat.Data.CurrentHealth = 0;
        var ko = NetBattle.ConfirmLethal(cm, cm.PlayerAction, 2, NetSession.MatchId, NetSession.FightId);
        Check("客机提前判死先等房主", ko.MoveNext());
        NetBattle.OnRoundState(2, 69, 78, 4, 5);
        Check("房主确认存活时解除误判，不写入永久死亡", !ko.MoveNext() && cm.PlayerAction.Stat.Data.CurrentHealth > 0);
        NetBattle.OnRoundState(3, 66, 75, 3, 4);
        NetBattle.OnRoundState(2, 1, 1, 1, 1);
        Check("连续空过回合的快照按序消费，重复包不能覆盖", !NetBattle.WaitForAuthoritativeState(cm, 3).MoveNext()
            && cm.PlayerAction.Stat.Data.CurrentHealth == 78 && !NetBattle.WaitForAuthoritativeState(cm, 4).MoveNext()
            && cm.PlayerAction.Stat.Data.CurrentHealth == 75);
        var opening = NetBattle.OpenRound(cm);
        Check("未收到开招包不开放选招", opening.MoveNext() && !NetBattle.CanPickRound(2));
        UnityEngine.Time.realtimeSinceStartup += 31;
        Check("开招超时结束等待并禁止提交", !opening.MoveNext() && !NetBattle.Active && !NetBattle.SubmitPending);
        NetBattle.Reset();
        NetSession.State = NetState.InBattle;
        NetBattle.Active = true;
        cm.CurrentRounds = 10;
        cm.PlayerAction.NativeCost = 7;
        cm.PlayerAction.Stat.Data.CurrentStamina = 8;
        ArenaRuntime.RefreshCount = 0;
        NetBattle.ReceiveOpening(10, 0, 5, 434, 285, 18, 4);
        Check("截图复现：本地8气按房主4气刷新，7气捅人锁定", !NetBattle.OpenRound(cm).MoveNext()
            && cm.PlayerAction.Stat.Data.CurrentStamina == 4 && ArenaRuntime.RefreshCount == 1
            && !NetBattle.NativeSelectable(cm.PlayerAction, CombatActionType.捅人, 10));
        cm.CurrentRounds = 11;
        NetBattle.ReceiveOpening(11, 0, 15, 434, 285, 18, 8);
        Check("实际8气可用7气捅人", !NetBattle.OpenRound(cm).MoveNext()
            && cm.PlayerAction.Stat.Data.CurrentStamina == 8 && ArenaRuntime.RefreshCount == 2
            && NetBattle.NativeSelectable(cm.PlayerAction, CombatActionType.捅人, 11));
        wait = NetBattle.WaitForAuthoritativeState(cm, 5);
        Check("快照缺失等待同步", wait.MoveNext());
        NetSession.Stop();
        Check("等待期间断线立即退出且不提交动作", !wait.MoveNext() && !NetBattle.Active && !NetBattle.SubmitPending);
        NetBattle.Reset();
        ArenaRuntime.Fighting = oldFighting;
    }

    private static void ActionRollFlow()
    {
        float h1 = NetBattle.ActionRoll(12345, 1, true);
        float c1 = NetBattle.ActionRoll(12345, 1, false);
        Check("共享动作判定值稳定", h1 == NetBattle.ActionRoll(12345, 1, true)
            && c1 == NetBattle.ActionRoll(12345, 1, false));
        Check("共享动作判定值在 [0,1)", h1 >= 0f && h1 < 1f && c1 >= 0f && c1 < 1f);
        Check("共享动作判定区分双方角色", h1 != c1, h1 + "/" + c1);
        bool varies = false;
        for (int round = 2; round <= 30; round++)
            if (NetBattle.ActionRoll(12345, round, true) != h1) { varies = true; break; }
        Check("共享动作判定逐回合独立", varies);
        Check("共享动作判定使用共享种子", NetBattle.ActionRoll(12345, 1, true) != NetBattle.ActionRoll(12346, 1, true));
    }

    private static void RuleRollFlow()
    {
        int a = NetBattle.RuleRoll(12345, 0, 100);
        Check("规则随机数稳定且不越界", a == NetBattle.RuleRoll(12345, 0, 100) && a >= 0 && a < 100, a.ToString());
        Check("规则随机数跟随共享种子", a != NetBattle.RuleRoll(12346, 0, 100));
        Check("规则随机数逐次抽取", a != NetBattle.RuleRoll(12345, 1, 100) && a != NetBattle.RuleRoll(12345, 2, 100));
        bool varied = false;
        for (int i = 0; i < 16; i++) if (NetBattle.RuleRoll(777, i, 100) != NetBattle.RuleRoll(777, 0, 100)) varied = true;
        Check("规则随机数覆盖多种结果", varied);
        Check("规则随机数只有一种结果时固定返回零", NetBattle.RuleRoll(1, 2, 1) == 0 && NetBattle.RuleRoll(1, 2, 0) == 0);
    }

    private static void SharedRngFlow()
    {
        var a = new CombatRngCore();
        var b = new CombatRngCore();
        a.Seed(12345, 7);
        b.Seed(12345, 7);
        bool same = true, variedFloat = false, variedInt = false;
        float first = a.NextValue();
        float firstB = b.NextValue();
        if (firstB != first) same = false;
        for (int i = 0; i < 40; i++)
        {
            float fa = a.NextValue(), fb = b.NextValue();
            int ia = a.NextRange(1, 7), ib = b.NextRange(1, 7);
            float ra = a.NextRange(0.25f, 0.75f), rb = b.NextRange(0.25f, 0.75f);
            if (fa != fb || ia != ib || ra != rb) same = false;
            if (fa != first) variedFloat = true;
            if (ia != 1) variedInt = true;
        }
        Check("整场战斗随机流双方逐次完全一致", same);
        Check("整场战斗随机流连续抽取不重复", variedFloat && variedInt);
        var c = new CombatRngCore(); c.Seed(12345, 8);
        var d = new CombatRngCore(); d.Seed(12346, 7);
        Check("整场战斗随机流区分种子和回合", c.NextValue() != first && d.NextValue() != first);
        a.Seed(12345, 7);
        Check("同种子重开回合同样从头生成", a.NextValue() == first);
        int roundSeed1 = CombatRngCore.DeriveRoundSeed(987654, 1);
        Check("回合种子可由整场种子和回合号确定的派生", roundSeed1 != 0
            && roundSeed1 == CombatRngCore.DeriveRoundSeed(987654, 1));
        Check("回合种子逐回合不同且随整场种子变化", roundSeed1 != CombatRngCore.DeriveRoundSeed(987654, 2)
            && roundSeed1 != CombatRngCore.DeriveRoundSeed(987655, 1));
        var e = new CombatRngCore(); var f = new CombatRngCore();
        e.Seed(roundSeed1, 1); f.Seed(CombatRngCore.DeriveRoundSeed(987654, 1), 1);
        Check("开场阶段与结算阶段共用同一派生种子起点", e.NextValue() == f.NextValue()
            && e.NextRange(1, 7) == f.NextRange(1, 7));
        bool bounds = true;
        for (int i = 0; i < 500; i++)
        {
            int n = a.NextRange(-3, 5);
            float fv = a.NextValue();
            float r = a.NextRange(2f, 9f);
            if (n < -3 || n >= 5 || fv < 0f || fv >= 1f || r < 2f || r >= 9f) bounds = false;
        }
        Check("整场战斗随机流范围正确", bounds);
    }

    private static void RandomPolicyFlow()
    {
        var value = typeof(UnityEngine.Random).GetProperty("value").GetGetMethod();
        var rangeFloat = typeof(UnityEngine.Random).GetMethod("Range", new[] { typeof(float), typeof(float) });
        var rangeInt = typeof(UnityEngine.Random).GetMethod("Range", new[] { typeof(int), typeof(int) });
        Check("共享随机识别 value", NetRandomPolicy.Classify(value) == NetRandomCall.Value);
        Check("共享随机识别 float Range（反射名称 Single）", rangeFloat != null
            && rangeFloat.GetParameters()[0].ParameterType.Name == "Single"
            && NetRandomPolicy.Classify(rangeFloat) == NetRandomCall.RangeFloat);
        Check("共享随机识别 int Range（反射名称 Int32）", rangeInt != null
            && rangeInt.GetParameters()[0].ParameterType.Name == "Int32"
            && NetRandomPolicy.Classify(rangeInt) == NetRandomCall.RangeInt);
        Check("共享随机不误认其它方法或空方法", NetRandomPolicy.Classify(null) == NetRandomCall.None
            && NetRandomPolicy.Classify(typeof(Math).GetMethod("Abs", new[] { typeof(float) })) == NetRandomCall.None);
    }

    private static void RuleFlow()
    {
        var cm = CombatManager.Instance = new CombatManager();
        ArenaRuntime.Fighting = true;
        ArenaRuntime.Rules = ArenaRuleFlags.Rotation;
        var moves = new[] { CombatActionType.嘴砲, CombatActionType.捅人, CombatActionType.備揍, CombatActionType.暗器, CombatActionType.絕招1 };
        for (int round = 1; round <= 10; round++)
        {
            cm.CurrentRounds = round;
            bool ok = !ArenaRuntime.IsActionBanned(CombatActionType.無動作);
            for (int i = 0; i < moves.Length; i++)
                ok &= ArenaRuntime.IsActionBanned(moves[i]) == (i == (round - 1) % 5);
            ok &= ArenaRuntime.IsActionBanned(CombatActionType.絕招3) == (round % 5 == 0);
            Check("轮流封招第" + round + "轮 " + ArenaRuntime.RotationHint(round), ok);
        }
        var p = cm.PlayerAction;
        var locked = new CombatActionResult { Action = CombatActionType.絕招1 };
        Check("无可替代招式时闲置", ArenaRuntime.ApplyRules(locked, p, "L").Action == CombatActionType.無動作);
        p.ForcedMode = true;
        p.ForcedAct = CombatActionType.絕招1;
        Check("禁令或闲置不覆盖游戏强制动作", NetBattle.SanitizePick(p, CombatActionType.無動作, "test") == p.ForcedAct);
        ArenaRuntime.Rules = ArenaRuleFlags.None;
        ArenaRuntime.RoundLimit = 1;
        ArenaRuntime.ResetRoundLimit();
        p.Stat.Data.CurrentHealth = 500;
        p.Stat.Data.MaxHealth = 1000;
        cm.EnemyAction.Stat.Data.CurrentHealth = 251;
        cm.EnemyAction.Stat.Data.MaxHealth = 500;
        ArenaRuntime.CheckRoundLimit(1);
        Check("最后一轮仍可行动", !p.IsDead && !cm.EnemyAction.IsDead);
        ArenaRuntime.CheckRoundLimit(2);
        Check("50.2% 胜过 50%，即使后者血量绝对值更高", p.IsDead && !cm.EnemyAction.IsDead);
        p.Stat.Data.CurrentHealth = 500;
        cm.EnemyAction.Stat.Data.CurrentHealth = 250;
        ArenaRuntime.ResetRoundLimit();
        ArenaRuntime.CheckRoundLimit(2);
        Check("再次限时决胜，比例完全相同才比较剩余血量", !p.IsDead && cm.EnemyAction.IsDead);
        ArenaRuntime.RoundLimit = 0;
        Plugin.DataDir = System.IO.Path.GetDirectoryName(Plugin.CustomContentPath);
        try
        {
            ArenaRuntime.ReportReset();
            var left = new CombatActionResult { Action = CombatActionType.嘴砲 };
            var right = new CombatActionResult { Action = CombatActionType.捅人 };
            ArenaRuntime.ReportResolvedRound(1, left, right);
            ArenaRuntime.ReportResolvedRound(2, right, left);
            ArenaRuntime.ReportResolvedRound(3, new CombatActionResult(), right);
            ArenaRuntime.ReportFinish(true);
            var rows = System.IO.File.ReadAllLines(ArenaRuntime.ReportLastFile);
            Check("战报保留三轮实际动作和胜负", ArenaRuntime.ReportedRounds == 3 && rows.Length == 4
                && rows[1].StartsWith("1,嘴攻,") && rows[1].Contains(",捅人,") && rows[2].StartsWith("2,捅人,")
                && rows[3].StartsWith("3,闲置,") && rows[3].EndsWith("左胜"));
        }
        finally { Plugin.DataDir = ""; }
        CombatManager.Instance = null;
    }

    // ===== 房主侧：开房 → 接受 → 握手 → 收队伍 → 开战 → 换回合 → 结算 =====
    private static void HostFlow()
    {
        int port = FreePort();
        NetSession.Stop();
        // 4.29.8：开房前就设成非默认规则，握手时的「规则细项」包会带上这些值
        CricketArena.ArenaRuntime.Rules = (ArenaRuleFlags)3;
        CricketArena.ArenaRuntime.RoundLimit = 20;
        CricketArena.ArenaRuntime.ChainHeal = 50;
        Check("房主开房", NetSession.StartHost(port, "房主甲"), NetSession.LastError);
        Check("开房后状态 Listening", NetSession.State == NetState.Listening, NetSession.State.ToString());

        // 4.29.14：端口被占用时开房失败，状态要回到 Off（以前停在 Closed，房间浏览就再也不刷新）
        var busy = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Any, 0);
        busy.Server.ExclusiveAddressUse = true;
        busy.Start();
        int busyPort = ((System.Net.IPEndPoint)busy.LocalEndpoint).Port;
        Check("端口被占用时开房失败", !NetSession.StartHost(busyPort, "房主甲"), "竟然开成了");
        Check("开房失败后回到 Off", NetSession.State == NetState.Off, NetSession.State.ToString());
        busy.Stop();
        Check("腾出端口后还能再开", NetSession.StartHost(port, "房主甲"), NetSession.LastError);
        Check("重开后仍在 Listening", NetSession.State == NetState.Listening, NetSession.State.ToString());

        // 4.29.15：连一个没人听的端口。连接失败要回到 Off（以前停在 Closed，右边房间列表就再也不刷新），
        // 而且失败之后 EndBattleToLobby 不能把状态假装改成 Lobby（那样谁也没法再连进来）。
        NetSession.Stop();
        int deadPort = FreePort();
        Check("连一个没人听的端口", NetSession.StartJoin("127.0.0.1", deadPort, "客人乙"), NetSession.LastError);
        Check("连不上会回到 Off", PumpUntil(() => NetSession.State == NetState.Off, 15000), NetSession.State.ToString());
        Check("连不上要留下原因", !string.IsNullOrEmpty(NetSession.LastError), "(空)");
        NetSession.EndBattleToLobby();
        Check("链路没了时不会假装进房", NetSession.State == NetState.Off, NetSession.State.ToString());
        Check("重新开房给后面用", NetSession.StartHost(port, "房主甲"), NetSession.LastError);
        Check("重开后又回到 Listening", NetSession.State == NetState.Listening, NetSession.State.ToString());
        NetSession.EndBattleToLobby();
        Check("还没客人时 EndBattleToLobby 不会跳进 Lobby", NetSession.State == NetState.Listening, NetSession.State.ToString());

        // 4.28.0：开房会发一个 4 位房间码，局域网广播里带着它，客人输这 4 位就能进来
        Check("开房带 4 位房间码", NetSession.RoomCode != null && NetSession.RoomCode.Length == 4, "code=" + NetSession.RoomCode);
        var annNew = NetDiscovery.ParseAnnounce("A|房主甲|47778|丁承烈|" + NetSession.RoomCode, "192.168.1.5", 1f);
        Check("广播里能解析出房间码", annNew != null && annNew.Code == NetSession.RoomCode && annNew.Port == 47778 && annNew.Name == "房主甲", annNew == null ? "null" : annNew.Code);
        var annOld = NetDiscovery.ParseAnnounce("A|老版本房主|47778|丁承烈", "192.168.1.6", 1f);
        Check("老版本广播没有房间码", annOld != null && annOld.Code == "" && annOld.Name == "老版本房主", annOld == null ? "null" : "'" + annOld.Code + "'");
        Check("空房间码不给进", !NetSession.JoinByCode("   ", "客人乙"), NetSession.LastError);

        // 4.29.5：房主可以换一个房间码（发错人，或不想让旧码还能被找）
        NetSession.RefreshRoomCode();
        Check("换码后还是 4 位", NetSession.RoomCode != null && NetSession.RoomCode.Length == 4, "code=" + NetSession.RoomCode);
        var annCode = NetDiscovery.ParseAnnounce("A|房主甲|47778|丁承烈|" + NetSession.RoomCode, "192.168.1.5", 1f);
        Check("换码后广播里是新码", annCode != null && annCode.Code == NetSession.RoomCode, annCode == null ? "null" : annCode.Code);
        NetSession.LastError = "";

        var tcp = new TcpClient();
        tcp.Connect(IPAddress.Loopback, port);
        var peer = new Peer();
        peer.Attach(tcp);
        Check("房主接受连接", PumpUntil(() => NetSession.State == NetState.Handshaking, 4000), NetSession.State.ToString());

        var hello = new NetWriter();
        hello.Str("客人乙");
        hello.Str(CricketArena.Plugin.Version);
        peer.Link.Send(NetProto.MsgHello, hello);

        NetLink.NetFrame f;
        Check("握完进 Lobby", PumpUntil(() => NetSession.State == NetState.Lobby, 4000), NetSession.State.ToString());
        Check("房主回 HelloAck", peer.Has(NetProto.MsgHelloAck, 4000, out f));
        var r = new NetReader(f.Payload);
        Check("版本一致放行", r.Bool());
        Check("HelloAck 带了房主名字", r.Str() == "" && r.Str() == "房主甲");
        Check("记住对方名字", NetSession.PeerName == "客人乙", NetSession.PeerName);

        var team = new NetWriter();
        team.Str("foe|路人");
        team.Str("客人乙");
        peer.Link.Send(NetProto.MsgTeam, team);
        Check("收到对方队伍", PumpUntil(() => NetSession.PeerFighter == "foe|路人", 4000), NetSession.PeerFighter);
        Check("对方队伍摆到右侧", CricketArena.ArenaOverlay.LastPeer != null
            && CricketArena.ArenaOverlay.LastPeer.CharId == "foe",
            CricketArena.ArenaOverlay.LastPeer == null ? "null" : CricketArena.ArenaOverlay.LastPeer.CharId);

        // 4.29.24（P3 内容包）：握手后房主顺手报一次自制内容，两边一对就知道对不对得上
        Check("房主报自制内容", peer.Has(NetProto.MsgCustomInfo, 4000, out f));
        var rc = new NetReader(f.Payload);
        Check("自制内容条数", rc.I32() == 0, "");
        Check("自制内容指纹", unchecked((uint)rc.I32()) == ArenaData.CustomFingerprint(), "");
        var ci = new NetWriter();
        ci.I32(0);
        ci.I32(unchecked((int)ArenaData.CustomFingerprint()));
        peer.Link.Send(NetProto.MsgCustomInfo, ci);
        Check("两边自制内容一致", PumpUntil(() => NetSession.CustomMatched, 4000), NetSession.Status);
        var ci2 = new NetWriter();
        ci2.I32(3);
        ci2.I32(1234);
        peer.Link.Send(NetProto.MsgCustomInfo, ci2);
        Check("条数不同就报不一致", PumpUntil(() => !NetSession.CustomMatched && NetSession.PeerCustomCount == 3, 4000), NetSession.Status);
        Check("不一致时提示带条数", (NetSession.Status ?? "").Contains("3"), NetSession.Status);
        Check("未装备时对方多出作品仍能请求开战", NetSession.AskStart() && NetSession.StartAsked, NetSession.Status);
        Check("纯原版请求发出", peer.Has(NetProto.MsgStartAsk, 4000, out f));
        int plainRequest = new NetReader(f.Payload).I32();
        NetSession.CancelAskStart();
        Check("测试请求已取消", peer.Has(NetProto.MsgStartCancel, 4000, out f));
        Check("作品库不同但仍只有原版角色时可再次请求", NetSession.AskStart() && NetSession.StartAsked, NetSession.Status);
        bool plainSent = peer.Has(NetProto.MsgStartAsk, 4000, out f);
        var plainReader = new NetReader(f.Payload);
        int plainAgain = plainReader.I32();
        Check("请求带出战阵容指纹（纯原版为零）", plainSent && plainAgain != plainRequest
            && plainReader.I32() == 0, NetSession.Status);
        var acceptPlain = new NetWriter();
        acceptPlain.Bool(true);
        acceptPlain.I32(plainAgain);
        acceptPlain.I32(0);
        peer.Link.Send(NetProto.MsgStartOk, acceptPlain);
        Check("作品库不同但未使用自制作品时对方同意即可开打",
            PumpUntil(() => NetSession.InBattle && NetBattle.Active, 4000), NetSession.Status);
        Check("未合并作品库也发出了开战包", peer.Has(NetProto.MsgStart, 4000, out f), NetSession.Status);
        NetSession.EndBattleToLobby();
        Check("开战试用结束回到候场", NetSession.State == NetState.Lobby && !NetBattle.Active, NetSession.Status);
        ArenaData.CustomBooks.Add(new CustomBookDef { id = "test" });
        Check("未保存的包不会发出", !NetSession.SendCustomPack());
        Check("房主保存内容", ArenaData.SaveCustomContent(out var saveError), saveError);
        NetSession.Tick();
        Check("保存后自动更新对端指纹", peer.Has(NetProto.MsgCustomInfo, 4000, out f) && new NetReader(f.Payload).I32() == 1);
        Check("房主能发整包", NetSession.SendCustomPack(), NetSession.Status);
        Check("对面收到整包", peer.Has(NetProto.MsgCustomPack, 4000, out f), "");
        Check("整包内容是打包好的 JSON", new NetReader(f.Payload).Str() == ArenaData.BuildPackJson(NetSession.MyName + " 的自制内容"), "");

        ArenaData.CustomBooks[0].desc = new string('中', 10001);
        Check("保存超出联网容量的本地作品", ArenaData.SaveCustomContent(out saveError), saveError);
        Check("超出 30000 字节的中文包不会发出", !NetSession.SendCustomPack() && NetSession.Status.Contains("太大"));
        ArenaData.CustomBooks[0].desc = "";
        Check("恢复正常包", ArenaData.SaveCustomContent(out saveError), saveError);
        NetSession.Tick();
        ArenaRuntime.LeftBuild.Talents["@skill:missing"] = 1;
        Check("实际选中的自制技能缺失时阻止开战", !NetSession.AskStart() && NetSession.Status.Contains("缺少"));
        ArenaRuntime.LeftBuild.Talents.Remove("@skill:missing");
        var matchedInfo = new NetWriter();
        matchedInfo.I32(ArenaData.CustomTotal());
        matchedInfo.I32(unchecked((int)ArenaData.CustomFingerprint()));
        peer.Link.Send(NetProto.MsgCustomInfo, matchedInfo);
        Check("对方回报同一份新指纹后允许开战", PumpUntil(() => NetSession.CustomMatched, 4000), NetSession.Status);

        // 4.29.15：结果窗还开着的时候对面掉线又连回来 —— 重连握手成功要把那张旧窗收掉，
        // 否则两边都停在一句「马上回到选人界面」上，没按钮也没超时（重连后状态是 Lobby，超时兜底走不到）
        CricketArena.ArenaRuntime.NetResult = true;
        int resultCalls = CricketArena.ArenaRuntime.AfterResultCalls;
        var hello2 = new NetWriter();
        hello2.Str("客人乙");
        hello2.Str(CricketArena.Plugin.Version);
        peer.Link.Send(NetProto.MsgHello, hello2);
        Check("重连握手后收掉旧结果窗", PumpUntil(() => CricketArena.ArenaRuntime.AfterResultCalls > resultCalls, 6000),
            "calls=" + CricketArena.ArenaRuntime.AfterResultCalls);
        Check("收窗后结果窗标记清零", !CricketArena.ArenaRuntime.NetResult, "仍为真");
        Check("重连后仍在 Lobby", NetSession.State == NetState.Lobby, NetSession.State.ToString());

        // 4.26.0：房主先「请求开战」→ 客人同意 → 才真的发开局包
        Check("房主请求开战", NetSession.AskStart(), NetSession.Status);
        Check("请求先把本局设定发过去", peer.Has(NetProto.MsgRules, 4000, out f));
        var rr = new NetReader(f.Payload);
        Check("设定里带了场景名", rr.Str() != null);
        rr.I32();
        // 4.29.8：出招禁令 / 回合上限 / 回血跟在后面单独一个包，两边判定条件才能一致
        Check("规则细项也发了", peer.Has(NetProto.MsgRulesExtra, 4000, out f));
        var rex = new NetReader(f.Payload);
        int rxFlags = rex.U8();
        int rxLimit = rex.U16();
        int rxHeal = rex.U8();
        Check("细项里带禁令位", rxFlags == 3, rxFlags.ToString());
        Check("细项里带回合上限", rxLimit == 20, rxLimit.ToString());
        Check("细项里带回血百分比", rxHeal == 50, rxHeal.ToString());
        Check("细项带三项配置上限", rex.U8() == 32 && rex.U8() == 3 && rex.U8() == 3);
        ArenaRuntime.ApplyPeerExtras(1, 30, 100, 80, 0, 20);
        Check("客端套用规则且约束上限范围", ArenaRuntime.Rules == ArenaRuleFlags.NoUltimate && ArenaRuntime.RoundLimit == 30
            && ArenaRuntime.ChainHeal == 100 && ArenaRuntime.MaxTalentSlots == 64 && ArenaRuntime.MaxSpecialCopies == 1 && ArenaRuntime.MaxSupports == 8);
        ArenaRuntime.ClearPeerExtras();
        ArenaRuntime.Rules = ArenaRuleFlags.None;
        ArenaRuntime.RoundLimit = ArenaRuntime.ChainHeal = 0;
        Check("请求开战置了 StartAsked", NetSession.StartAsked);
        Check("发出开战请求", peer.Has(NetProto.MsgStartAsk, 4000, out f));
        int cancelled = new NetReader(f.Payload).I32();
        Check("同意前还没开打", NetSession.State == NetState.Lobby, NetSession.State.ToString());

        // 4.29.11：请求开战之后还能反悔，取消完可以重新请求
        NetSession.CancelAskStart();
        Check("取消开战请求：本端标记清掉", !NetSession.StartAsked, NetSession.Status);
        Check("取消开战请求：对面收到通知", peer.Has(NetProto.MsgStartCancel, 4000, out f));
        Check("取消开战请求：还没开打", NetSession.State == NetState.Lobby, NetSession.State.ToString());
        Check("取消后能重新请求", NetSession.AskStart() && NetSession.StartAsked, NetSession.LastError);
        Check("重新请求又发一次", peer.Has(NetProto.MsgStartAsk, 4000, out f));

        int current = new NetReader(f.Payload).I32();
        var late = new NetWriter();
        late.Bool(true);
        late.I32(cancelled);
        peer.Link.Send(NetProto.MsgStartOk, late);
        peer.Link.Send(NetProto.MsgCustomInfo, ci);
        Check("撤回后的旧同意不能开启下一次请求", PumpUntil(() => NetSession.PeerCustomCount == 0, 4000)
            && NetSession.StartAsked && NetSession.State == NetState.Lobby
            && current != cancelled && !NetSession.CustomMatched);

        // 4.29.50：请求发出后对方内容变了，即使同意包带着正确请求编号，房主也不能开局。
        var agreeWhileMismatch = new NetWriter();
        agreeWhileMismatch.Bool(true);
        agreeWhileMismatch.I32(current);
        agreeWhileMismatch.I32(12345);
        peer.Link.Send(NetProto.MsgStartOk, agreeWhileMismatch);
        Check("指纹不一致时房主取消本次同意并停在候场",
            PumpUntil(() => !NetSession.StartAsked && NetSession.State == NetState.Lobby, 4000)
            && peer.Has(NetProto.MsgStartCancel, 4000, out f) && !NetBattle.Active, NetSession.Status);

        peer.Link.Send(NetProto.MsgCustomInfo, matchedInfo);
        Check("对方重新报匹配指纹后恢复一致", PumpUntil(() => NetSession.CustomMatched, 4000), NetSession.Status);
        Check("被内容校验拦下后可以重新请求开战", NetSession.AskStart() && NetSession.StartAsked, NetSession.Status);
        Check("重新请求又发了一次开战请求", peer.Has(NetProto.MsgStartAsk, 4000, out f));
        int currentAfterRetry = new NetReader(f.Payload).I32();
        Check("新请求编号不同于被取消的请求", currentAfterRetry != current && currentAfterRetry != cancelled);
        var agree = new NetWriter();
        agree.Bool(true);
        agree.I32(currentAfterRetry);
        agree.I32(0);
        peer.Link.Send(NetProto.MsgStartOk, agree);
        Check("对方同意后才开打", PumpUntil(() => !NetSession.StartAsked, 4000), NetSession.Status);
        Check("同意后发出开战包", peer.Has(NetProto.MsgStart, 4000, out f));
        Check("开战包带房主配置", new NetReader(f.Payload).Str() == "hero|我");
        var startReader = new NetReader(f.Payload);
        startReader.Str();
        startReader.U8();
        Check("开战包还带模式、请求编号和规则种子", startReader.I32() == currentAfterRetry && startReader.Left == 4
            && startReader.I32() != 0 && startReader.Valid);
        int hostRuleSeed = 0;
        Check("房主开战时保存整场规则种子", NetSession.TryGetRuleSeed(out hostRuleSeed) && hostRuleSeed != 0);

        NetSession.SendPick(1, 1, true, 90, 80, 3, 4);
        Check("房主上报出招", peer.Has(NetProto.MsgRound, 4000, out f));
        var rp = new NetReader(f.Payload);
        Check("上报 side=房主", rp.U8() == 0);
        Check("上报回合号", rp.I32() == 1);
        Check("上报出招", rp.U16() == 1);
        Check("上报双方血量体力", rp.I32() == 90 && rp.I32() == 80 && rp.I32() == 3 && rp.I32() == 4);
        int sentSeed = rp.I32();
        Check("房主出招带本回合共享种子", rp.Valid && NetSession.TryGetRoundSeed(1, out int hostSeed) && hostSeed == sentSeed);

        var pick = new NetWriter();
        pick.U8(1);
        pick.I32(1);
        pick.U16(2);
        pick.I32(0); pick.I32(0); pick.I32(0); pick.I32(0);
        pick.I32(0);   // 客端发招的回传种子不使用；房主只认自己的本回合种子
        pick.Str("unknown");
        pick.I32(NetSession.MatchId); pick.I32(NetSession.FightId); pick.I32(0);
        peer.Link.Send(NetProto.MsgRound, pick);
        Check("收到对方出招", PumpUntil(() => NetSession.HasPeerPick && NetSession.PeerPickRound == 1, 4000),
            "round=" + NetSession.PeerPickRound);
        Check("房主收到自制招式编号", NetSession.PeerMove == "unknown");
        Check("对方出招解析正确", NetSession.PeerPickAction == 2, NetSession.PeerPickAction.ToString());

        NetSession.State = NetState.InBattle;
        NetBattle.Reset();
        NetBattle.Active = true;
        var cm = new CombatManager { CurrentRounds = 1 };
        cm.PlayerAction.Stat.Data.CurrentHealth = 90;
        cm.EnemyAction.Stat.Data.CurrentHealth = 80;
        // 4.27.1：联机只剩手操了，先替玩家点一招，换招流程才会往下走
        NetBattle.LocalPick(CombatActionType.拳);
        var e = NetBattle.Exchange(cm, new CombatActionResult { Action = CombatActionType.拳 });
        int guard = 0;
        while (guard++ < 100 && e.MoveNext())
        {
            NetSession.Tick();
            UnityEngine.Time.realtimeSinceStartup += 0.005f;
            Thread.Sleep(2);
        }
        Check("交换后拿到了对方出招", NetBattle.HasForcedEnemy && NetBattle.ForcedEnemy == CombatActionType.劍,
            NetBattle.ForcedEnemy.ToString());
        Check("房主裁定剔除未学招式", NetBattle.GetCommittedMoves(1, out var hm, out var cmove) && hm == "" && cmove == "");
        var forced = cm.EnemyActionSeen();
        Check("对方出招写进 _enemyActionResult", forced != null && forced.Action == CombatActionType.劍,
            forced == null ? "null" : forced.Action.ToString());

        NetSession.SendEnd(true);
        Check("房主发出结算", peer.Has(NetProto.MsgEnd, 4000, out f) && new NetReader(f.Payload).Bool());

        UnityEngine.Time.realtimeSinceStartup += 2.1f;
        NetSession.Tick();
        Check("未收到结算确认时重发", NetSession.AwaitingResultAck && peer.Has(NetProto.MsgEnd, 4000, out f));
        var ack = new NetWriter();
        ack.I32(NetSession.MatchId);
        ack.I32(0);
        peer.Link.Send(NetProto.MsgResultAck, ack);
        Check("收到匹配确认停止重发", PumpUntil(() => !NetSession.AwaitingResultAck, 4000));
        // 4.29.11：两边都选「再战」之后，房主回到配置界面会自动重发一次开战请求（不用手点）
        NetSession.BeginResult();
        NetSession.SendNextWant(1);
        var wantAgree = new NetWriter();
        wantAgree.U8(1);
        peer.Link.Send(NetProto.MsgNextWant, wantAgree);
        Check("房主：两边都选再战就往下走", PumpUntil(() => !NetSession.InResult, 4000), NetSession.Status);
        Check("房主：置了自动再战", NetSession.AutoRematch, NetSession.Status);
        ArenaRuntime.Phase = ArenaPhase.Configuring;
        NetSession.OnArenaSceneReady();
        NetLink.NetFrame af;
        // 桩里的时钟只随 Tick 往前挪 0.005，重试间隔 0.8 要攒 160 次 Tick，给足时间
        Check("房主：自动再请求开战", PumpUntil(() => peer.Has(NetProto.MsgStartAsk, 0, out af), 12000), NetSession.Status);
        Check("房主：这次请求也记了 StartAsked", NetSession.StartAsked, NetSession.Status);
        NetSession.CancelAskStart();
        NetSession.AutoRematch = false;

        // 4.29.16：结果窗里链路已经断了的时候，不许假装「我已经选了」—— 以前发不出去也照写，
        // 对面看不到你这一票，两边只能干等到 60 秒兜底。
        NetSession.BeginResult();
        var keepLink = NetSession.Link;
        NetSession.Link = null;
        NetSession.SendNextWant(1);
        Check("结果窗：发不出去就不算选过", NetSession.WantNext == -1, NetSession.WantNext.ToString());
        Check("结果窗：发不出去要说清楚", NetSession.Status.Contains("没发出去"), NetSession.Status);
        NetSession.Link = keepLink;
        NetSession.LeaveResult("");

        NetSession.Stop();
        Check("延迟：断开后平滑值清空", NetSession.RttAvg == -1, NetSession.RttAvg.ToString());
        Check("收房后状态 Off", NetSession.State == NetState.Off, NetSession.State.ToString());
        peer.Link.Close();
        tcp.Close();
    }

    // ===== 客端侧：连房 → 握手 → 报队伍 → 收开战 → 换回合（照抄房主血量）→ 收结算 =====
    private static void ClientFlow()
    {
        int port = FreePort();
        var lis = new TcpListener(IPAddress.Loopback, port);
        lis.Start();

        NetSession.Stop();
        NetBattle.Reset();
        ArenaRuntime.RightBuild = null;
        Check("客端连房", NetSession.StartJoin("127.0.0.1", port, "客人乙"), NetSession.LastError);

        var tcp = lis.AcceptTcpClient();
        lis.Stop();
        var peer = new Peer();
        peer.Attach(tcp);

        NetLink.NetFrame f;
        Check("客端先打招呼", peer.HasPumping(NetProto.MsgHello, 6000, out f));
        var rh = new NetReader(f.Payload);
        Check("客端报名字", rh.Str() == "客人乙");
        Check("客端报版本", rh.Str() == CricketArena.Plugin.Version);

        var ack = new NetWriter();
        ack.Bool(true);
        ack.Str("");
        ack.Str("房主甲");
        peer.Link.Send(NetProto.MsgHelloAck, ack);

        Check("客端进 Lobby", PumpUntil(() => NetSession.State == NetState.Lobby, 4000), NetSession.State.ToString());
        Check("客端自动报队伍", peer.Has(NetProto.MsgTeam, 4000, out f), "");
        Check("队伍行是我的配置", new NetReader(f.Payload).Str() == "hero|我");
        // 4.29.24（P3 内容包）：客端也报自制内容；收到房主的整包就地合并
        Check("客端也报自制内容", peer.Has(NetProto.MsgCustomInfo, 4000, out f), "");
        string packText = "{\"schema\":1,\"specials\":[{\"id\":\"p1\",\"desc\":\"" + new string('x',24500) + "\"}],\"books\":[]}";
        var pack = new NetWriter();
        pack.Str(packText);
        peer.Link.Send(NetProto.MsgCustomPack, pack);
        Check("大于 24000 字但不足 30000 字节的包进入待确认", PumpUntil(() => NetSession.HasPendingPack, 4000));
        Check("确认前不写入", ArenaData.GetCustomSpecial("@p1") == null);
        NetSession.ResolveCustomPack(false);
        Check("拒绝不改变目录", !NetSession.HasPendingPack && ArenaData.GetCustomSpecial("@p1") == null);
        peer.Link.Send(NetProto.MsgCustomPack, pack);
        Check("再次收到内容包", PumpUntil(() => NetSession.HasPendingPack, 4000));
        ArenaData.CustomBooks[0].name = "编辑中";
        NetSession.ResolveCustomPack(true);
        Check("未保存作品不会被覆盖", NetSession.HasPendingPack && ArenaData.GetCustomSpecial("@p1") == null);
        ArenaData.LoadCustomContent();
        int refreshesBeforeImport = ArenaOverlay.Refreshes;
        NetSession.ResolveCustomPack(true);
        Check("同意后读回完整内容并刷新界面", ArenaData.GetCustomSpecial("@p1")?.desc.Length == 24500
            && ArenaData.GetCustomBook("@book:test") != null && ArenaOverlay.Refreshes == refreshesBeforeImport + 1);
        Check("合并后向房主回报新条数", peer.Has(NetProto.MsgCustomInfo, 4000, out f));
        var mergedInfo = new NetReader(f.Payload);
        int mergedCount = mergedInfo.I32();
        uint mergedHash = unchecked((uint)mergedInfo.I32());
        Check("客端回报的是合并后的2条及当前指纹", mergedCount == 2 && mergedHash == ArenaData.CustomFingerprint()
            && NetSession.PeerCustomCount != mergedCount, NetSession.Status);

        // 4.29.50：房主指纹不同/尚未回报时，开战请求和同意都必须被拒。
        var hostOldInfo = new NetWriter();
        hostOldInfo.I32(2);
        hostOldInfo.I32(12345);
        peer.Link.Send(NetProto.MsgCustomInfo, hostOldInfo);
        Check("房主指纹不同不算匹配", PumpUntil(() => NetSession.PeerCustomCount == 2
            && NetSession.PeerCustomHash == 12345u && !NetSession.CustomMatched, 4000), NetSession.Status);
        var ask = new NetWriter();
        ask.I32(123);
        ask.I32(12345);
        peer.Link.Send(NetProto.MsgStartAsk, ask);
        Check("指纹不一致时客端自动拒绝开战请求", PumpUntil(() => peer.Has(NetProto.MsgStartOk, 0, out f), 4000), NetSession.Status);
        var refused = new NetReader(f.Payload);
        Check("自动拒绝包带请求编号且 ok=false", !refused.Bool() && refused.I32() == 123 && !NetSession.PeerAskedStart,
            NetSession.Status);

        var hostCurrentInfo = new NetWriter();
        hostCurrentInfo.I32(mergedCount);
        hostCurrentInfo.I32(unchecked((int)mergedHash));
        peer.Link.Send(NetProto.MsgCustomInfo, hostCurrentInfo);
        Check("房主回报同一份合并后指纹才匹配", PumpUntil(() => NetSession.CustomMatched, 4000), NetSession.Status);
        ask = new NetWriter();
        ask.I32(123);
        ask.I32(0);
        peer.Link.Send(NetProto.MsgStartAsk, ask);
        Check("内容匹配后客端收到开战请求", PumpUntil(() => NetSession.PeerAskedStart, 4000));
        NetSession.SendStartOk(true);
        Check("客端发送同意", peer.Has(NetProto.MsgStartOk, 4000, out f));
        var answer = new NetReader(f.Payload);
        Check("客端回传对应的请求编号", answer.Bool() && answer.I32() == 123);
        // 4.29.7：镜像对面的角色（只在对局外的候场里能用）
        var teamMsg = new NetWriter();
        teamMsg.Str("foe|房主将");
        peer.Link.Send(NetProto.MsgTeam, teamMsg);
        Check("客端收到对面的角色", PumpUntil(() => NetSession.PeerBuild != null, 4000), NetSession.PeerFighter);
        ArenaRuntime.Fighting = false;
        NetBattle.Active = false;
        string mirrorMsg;
        bool mirrored = NetBattle.MirrorPeerTeam(out mirrorMsg);
        Check("镜像：抄到对面的角色", mirrored && ArenaRuntime.LeftBuild != null && ArenaRuntime.LeftBuild.CharId == "foe", mirrorMsg);
        Check("镜像：配的是副本不是原对象", !object.ReferenceEquals(ArenaRuntime.LeftBuild, NetSession.PeerBuild), "");
        ArenaRuntime.Fighting = true;
        Check("镜像：已经开打时不给用", NetBattle.MirrorPeerTeam(out mirrorMsg) == false, mirrorMsg);
        ArenaRuntime.LeftBuild = new FighterBuild { CharId = "hero", DisplayName = "我" };

        var start = new NetWriter();
        start.Str("foe|房主将");
        start.U8(0);
        start.I32(123);
        start.I32(13579);   // 4.29.46：整场自制技能规则共享种子
        peer.Link.Send(NetProto.MsgStart, start);
        Check("客端开战", PumpUntil(() => NetBattle.Active, 4000), NetSession.State.ToString());
        Check("客端收到房主的整场规则种子", NetSession.TryGetRuleSeed(out int peerRuleSeed) && peerRuleSeed == 13579);
        Check("客端状态 InBattle", NetSession.State == NetState.InBattle, NetSession.State.ToString());
        Check("客端右侧换成房主", ArenaRuntime.RightBuild != null && ArenaRuntime.RightBuild.CharId == "foe");

        var cm = new CombatManager { CurrentRounds = 1 };
        cm.PlayerAction.Stat.Data.CurrentHealth = 100;
        cm.PlayerAction.Stat.Data.MaxHealth = 100;
        cm.EnemyAction.Stat.Data.CurrentHealth = 100;
        // 4.27.1：同上，手操模式要先有玩家点的招
        NetBattle.LocalPick(CombatActionType.捅人, "客招");
        var e = NetBattle.Exchange(cm, new CombatActionResult { Action = CombatActionType.拳 });
        bool sentPick = false;
        int guard = 0;
        while (guard++ < 400)
        {
            bool more = e.MoveNext();
            NetSession.Tick();
            UnityEngine.Time.realtimeSinceStartup += 0.005f;
            if (!sentPick && peer.Has(NetProto.MsgRound, 3, out f))
            {
                var r0 = new NetReader(f.Payload);
                bool sideOk = r0.U8() == 1;
                bool roundOk = r0.I32() == 1;
                Check("客端上报 side=客端、回合号", sideOk && roundOk);
                bool moveAct = r0.U16() == (int)CombatActionType.捅人;
                for (int k = 0; k < 5; k++) r0.I32();
                Check("客端提案附带选中招式", moveAct && r0.Str() == "客招" && r0.I32() == NetSession.MatchId
                    && r0.I32() == NetSession.FightId && r0.I32() == 0 && r0.End);
                sentPick = true;

                // 4.29.52：客户端只接受房主裁定后的 canonical commit，不能再把
                // 房主的原始提案直接当成最终出招。
                var host = new NetWriter();
                host.I32(123);      // 当前开战请求编号
                host.I32(1);
                host.U16(3);       // 房主最终出招
                host.U16((ushort)CombatActionType.拳); // 客端最终出招
                host.I32(24680);   // 本回合共享种子
                host.I32(70);      // 房主结算前血量
                host.I32(90);      // 客端结算前血量
                host.I32(5);
                host.I32(6);
                host.Str(""); host.Str("");
                host.U8(0); host.U8(0);
                peer.Link.Send(NetProto.MsgRoundCommit, host);
            }
            if (!more) break;
            Thread.Sleep(2);
        }
        Check("客端发出了出招", sentPick);
        Check("客端接受房主清除无效招式", NetBattle.GetCommittedMoves(1, out var hmove, out var cmove) && hmove == "" && cmove == "");
        Check("客端拿到房主出招", NetBattle.HasForcedEnemy && NetBattle.ForcedEnemy == (CombatActionType)3,
            NetBattle.ForcedEnemy.ToString());
        Check("客端拿到本回合共享种子", NetSession.TryGetRoundSeed(1, out int clientSeed) && clientSeed == 24680);
        Check("客端血量照房主（左=客端 90，右=房主 70）",
            cm.PlayerAction.Stat.Data.CurrentHealth == 90 && cm.EnemyAction.Stat.Data.CurrentHealth == 70,
            cm.PlayerAction.Stat.Data.CurrentHealth + "/" + cm.EnemyAction.Stat.Data.CurrentHealth);
        Check("客端右侧出招写进 _enemyActionResult",
            cm.EnemyActionSeen() != null && cm.EnemyActionSeen().Action == (CombatActionType)3,
            cm.EnemyActionSeen() == null ? "null" : cm.EnemyActionSeen().Action.ToString());

        var stale = new NetWriter();
        stale.Bool(false);
        stale.I32(122);
        peer.Link.Send(NetProto.MsgEnd, stale);
        var marker = new NetWriter();
        marker.I32(19);
        marker.I32(0);
        peer.Link.Send(NetProto.MsgCustomInfo, marker);
        Check("迟到的上一局结算不影响本局", PumpUntil(() => NetSession.PeerCustomCount == 19, 4000) && !NetSession.InResult && NetBattle.Active);
        var end = new NetWriter();
        end.Bool(true);
        end.I32(123);
        peer.Link.Send(NetProto.MsgEnd, end);
        // 4.29.11：结算后不再直接弹回选人界面，而是停在结果窗等两边各自选「再战 / 调整」
        Check("客端收场先进结果窗", PumpUntil(() => NetSession.InResult, 4000), NetSession.Status);
        Check("客端确认结算", peer.Has(NetProto.MsgResultAck, 4000, out f));
        peer.Link.Send(NetProto.MsgEnd, end);
        Check("重复结算补发确认且不再投票", PumpUntil(() => peer.Has(NetProto.MsgResultAck, 0, out f), 4000) && NetSession.InResult);
        Check("结果窗里还留在对局状态", NetSession.State == NetState.InBattle, NetSession.State.ToString());
        Check("结果窗刚开始两边都没选", NetSession.WantNext == -1 && NetSession.PeerWantNext == -1,
            NetSession.WantNext + "/" + NetSession.PeerWantNext);
        int beforeResult = ArenaRuntime.AfterResultCalls;

        NetSession.SendNextWant(1);
        Check("客端选「再战」发给房主", peer.Has(NetProto.MsgNextWant, 4000, out f) && new NetReader(f.Payload).U8() == 1);
        Check("对面没选之前不往下走", NetSession.InResult && ArenaRuntime.AfterResultCalls == beforeResult, NetSession.Status);

        var wantOther = new NetWriter();
        wantOther.U8(0);
        peer.Link.Send(NetProto.MsgNextWant, wantOther);
        Check("两边选的不一样也继续等", PumpUntil(() => NetSession.PeerWantNext == 0, 4000) && NetSession.InResult, NetSession.Status);
        Check("选不一样不会落地", ArenaRuntime.AfterResultCalls == beforeResult, ArenaRuntime.AfterResultCalls.ToString());

        var wantAgain = new NetWriter();
        wantAgain.U8(1);
        peer.Link.Send(NetProto.MsgNextWant, wantAgain);
        Check("两边都选「再战」才往下走", PumpUntil(() => !NetSession.InResult, 4000), NetSession.Status);
        Check("都选再战：落地一次且是「再战」", ArenaRuntime.AfterResultCalls == beforeResult + 1 && ArenaRuntime.AfterResultAgain,
            ArenaRuntime.AfterResultCalls + "/" + ArenaRuntime.AfterResultAgain);
        Check("都选再战：回候场并置自动再战", NetSession.State == NetState.Lobby && NetSession.AutoRematch);
        NetSession.AutoRematch = false;
        peer.Link.Close();
        tcp.Close();
    }
    // ===== 手操模式：房主手操时，玩家点的那一招要真的发给对面并用于结算 =====
    // ===== 4.29.0：客端候场掉线 → 自动重连（房主那头换个 socket 接住，等同对面重开了一步） =====
    // ===== 4.29.2：人物被限定出招时，招式条与提交前都只认游戏指定的那一招 =====
    private static void ForcedFlow()
    {
        var ctl = new CombatActionController();
        Check("限定出招：没被限定时不拦", !NetBattle.ForcedAction(ctl).HasValue, "");
        ctl.ForcedMode = true;
        ctl.ForcedAct = CombatActionType.劍;
        var fa = NetBattle.ForcedAction(ctl);
        Check("限定出招：拿到唯一允许的那一招", fa.HasValue && fa.Value == CombatActionType.劍,
            fa.HasValue ? fa.Value.ToString() : "null");
        ctl.ForcedAct = CombatActionType.無動作;
        var idle = NetBattle.ForcedAction(ctl);
        Check("限定出招：整回合不能动时是「闲置」", idle.HasValue && idle.Value == CombatActionType.無動作,
            idle.HasValue ? idle.Value.ToString() : "null");
        ctl.ForcedMode = false;
        Check("限定出招：解除之后又放开了", !NetBattle.ForcedAction(ctl).HasValue, "");
        // 4.29.10：「扰乱」这类原版状态不管走哪条机制，只要 CanUseAnyAction() 说没招可用就只准闲置
        var stuck = new CombatActionController();
        stuck.CanAct = false;
        Check("扰乱：一整回合不能动时按「闲置」提交",
            NetBattle.SanitizePick(stuck, CombatActionType.劍, "test") == CombatActionType.無動作,
            NetBattle.SanitizePick(stuck, CombatActionType.劍, "test").ToString());
        Check("扰乱：原版说不能动时 GameCanAct 就是假", !NetBattle.GameCanAct(stuck), "true");
        stuck.CanAct = true;
        Check("扰乱：能出招时原样放行",
            NetBattle.SanitizePick(stuck, CombatActionType.劍, "test") == CombatActionType.劍, "");
        Check("扰乱：能出招时 GameCanAct 为真", NetBattle.GameCanAct(stuck), "false");

    }

    private static void ReconnectFlow()
    {
        int port = FreePort();
        var lis = new TcpListener(IPAddress.Loopback, port);
        lis.Start();

        NetSession.Stop();
        NetBattle.Reset();
        Check("重连：客端连房", NetSession.StartJoin("127.0.0.1", port, "客人丙"), NetSession.LastError);

        var tcp1 = lis.AcceptTcpClient();
        var peer1 = new Peer();
        peer1.Attach(tcp1);
        NetLink.NetFrame f;
        Check("重连：第一次打招呼", peer1.HasPumping(NetProto.MsgHello, 6000, out f));
        var ack1 = new NetWriter();
        ack1.Bool(true);
        ack1.Str("");
        ack1.Str("房主甲");
        peer1.Link.Send(NetProto.MsgHelloAck, ack1);
        Check("重连：先到 Lobby", PumpUntil(() => NetSession.State == NetState.Lobby, 4000), NetSession.State.ToString());

        // 房主那头把线掐了：客端该进重连，2 秒后自己再连一次
        peer1.Link.Close();
        tcp1.Close();
        Check("重连：掉线后进入重连状态",
            PumpUntil(() => NetSession.State == NetState.Reconnecting || NetSession.State == NetState.Connecting, 4000),
            NetSession.State.ToString());
        Check("重连：候场掉线会提示一句", NetChat.LastToast != null && NetChat.LastToast.Contains("重连"), NetChat.LastToast);

        TcpClient tcp2 = null;
        int guard = 0;
        while (guard++ < 4000 && tcp2 == null)
        {
            if (lis.Pending()) tcp2 = lis.AcceptTcpClient();
            else { NetSession.Tick(); UnityEngine.Time.realtimeSinceStartup += 0.005f; Thread.Sleep(2); }
        }
        Check("重连：隔 2 秒又连上来了", tcp2 != null);
        if (tcp2 != null)
        {
            var peer2 = new Peer();
            peer2.Attach(tcp2);
            Check("重连：第二次打招呼", peer2.HasPumping(NetProto.MsgHello, 8000, out f));
            var ack2 = new NetWriter();
            ack2.Bool(true);
            ack2.Str("");
            ack2.Str("房主甲");
            peer2.Link.Send(NetProto.MsgHelloAck, ack2);
            Check("重连：接回来又是 Lobby", PumpUntil(() => NetSession.State == NetState.Lobby, 4000), NetSession.State.ToString());
            NetSession.Stop();
            peer2.Link.Close();
            tcp2.Close();
        }
        lis.Stop();
    }
    private static void ManualFlow()
    {
        NetBattle.Mode = NetBattle.ModeAuto;
        Check("双方自动时本方不用手操", !NetBattle.LocalManualSide);
        Check("双方自动时对面也不手操", !NetBattle.PeerManualSide);
        Check("模式名（手操）", NetBattle.ModeName(NetBattle.ModeBothManual) == "双方手操", NetBattle.ModeName(NetBattle.ModeBothManual));
        Check("模式名（自动）", NetBattle.ModeName(NetBattle.ModeAuto) == "双方自动", NetBattle.ModeName(NetBattle.ModeAuto));

        int port = FreePort();
        NetSession.Stop();
        NetBattle.Reset();
        Check("手操：房主开房", NetSession.StartHost(port, "房主甲"), NetSession.LastError);
        var tcp = new TcpClient();
        tcp.Connect(IPAddress.Loopback, port);
        var peer = new Peer();
        peer.Attach(tcp);
        Check("手操：接受连接", PumpUntil(() => NetSession.State == NetState.Handshaking, 4000), NetSession.State.ToString());

        var hello = new NetWriter();
        hello.Str("客人乙");
        hello.Str(CricketArena.Plugin.Version);
        peer.Link.Send(NetProto.MsgHello, hello);
        NetLink.NetFrame f;
        Check("手操：握完进 Lobby", PumpUntil(() => NetSession.State == NetState.Lobby, 4000), NetSession.State.ToString());
        Check("手操：HelloAck", peer.Has(NetProto.MsgHelloAck, 4000, out f));

        NetSession.State = NetState.InBattle;
        NetBattle.Reset();
        NetBattle.Active = true;
        NetBattle.Mode = NetBattle.ModeBothManual;
        ArenaRuntime.Fighting = true;
        Check("双方手操：本方是手操方", NetBattle.LocalManualSide);
        Check("双方手操：对面也是手操方", NetBattle.PeerManualSide);

        var cm = new CombatManager { CurrentRounds = 1 };
        cm.PlayerAction.Stat.Data.CurrentHealth = 100;
        cm.EnemyAction.Stat.Data.CurrentHealth = 100;
        var own = new CombatActionResult { Action = CombatActionType.拳 };
        var e = NetBattle.Exchange(cm, own);

        bool sawWait = false;
        bool sentManual = false;
        int guard = 0;
        while (guard++ < 2000)
        {
            bool more = e.MoveNext();
            NetSession.Tick();
            UnityEngine.Time.realtimeSinceStartup += 0.005f;
            if (NetBattle.WaitingPick)
            {
                sawWait = true;
                Check("等手操时回合号正确", NetBattle.WaitingRound == 1, NetBattle.WaitingRound.ToString());
                NetBattle.LocalPick(CombatActionType.嘴砲);
            }
            if (!sentManual && peer.Has(NetProto.MsgRound, 3, out f))
            {
                var r = new NetReader(f.Payload);
                r.U8(); r.I32();
                Check("手操：发出去的是玩家点的招", r.U16() == (ushort)CombatActionType.嘴砲, r.U16().ToString());
                sentManual = true;
                var pick = new NetWriter();
                pick.U8(1);
                pick.I32(1);
                pick.U16(2);
                pick.I32(0); pick.I32(0); pick.I32(0); pick.I32(0);
                pick.I32(13579); pick.Str(""); pick.I32(NetSession.MatchId); pick.I32(NetSession.FightId); pick.I32(0);
                peer.Link.Send(NetProto.MsgRound, pick);
                // 4.29.13：发送改成后台线程了，这一包可能还在队列里；等它真的到对面再往下走
                PumpUntil(() => NetSession.HasPeerPick, 3000);
            }
            if (!more) break;
        }
        Check("手操：确实停下来等过玩家", sawWait);
        Check("手操：玩家的选择写回了结果", own.Action == CombatActionType.嘴砲, own.Action.ToString());
        Check("手操：对面出招照样拿到", NetBattle.HasForcedEnemy && NetBattle.ForcedEnemy == CombatActionType.劍,
            NetBattle.ForcedEnemy.ToString());
        Check("手操：结束后不再等出招", !NetBattle.WaitingPick && !NetBattle.WaitingPeer);
        // 4.26.4 / 4.28.3：本方「无法行动」（出招按钮全灰）时不能死等 —— 按「闲置」跳过这一回合，照样把这一包发出去
        NetBattle.Reset();
        NetBattle.Active = true;
        NetSession.State = NetState.InBattle;
        ArenaRuntime.Fighting = true;
        cm.CurrentRounds = 2;
        cm.PlayerAction.CanAct = false;
        var own2 = new CombatActionResult { Action = CombatActionType.暗器 };
        var e2 = NetBattle.Exchange(cm, own2);
        bool cantSent = false;
        int g2 = 0;
        while (g2++ < 4000)
        {
            bool more = e2.MoveNext();
            NetSession.Tick();
            UnityEngine.Time.realtimeSinceStartup += 0.005f;
            if (peer.Has(NetProto.MsgRound, 3, out f))
            {
                var r2 = new NetReader(f.Payload);
                r2.U8(); r2.I32();
                cantSent = r2.U16() == (ushort)CombatActionType.無動作;
                var pick2 = new NetWriter();
                pick2.U8(1);
                pick2.I32(2);
                pick2.U16(2);
                pick2.I32(0); pick2.I32(0); pick2.I32(0); pick2.I32(0);
                pick2.I32(13579); pick2.Str(""); pick2.I32(NetSession.MatchId); pick2.I32(NetSession.FightId); pick2.I32(0);
                peer.Link.Send(NetProto.MsgRound, pick2);
            }
            if (!more) break;
        }
        Check("无法行动：按「闲置」跳过（不死等）", cantSent && own2.Action == CombatActionType.無動作, own2.Action.ToString());
        Check("无法行动：结束后不再等出招", !NetBattle.WaitingPick && !NetBattle.WaitingPeer);
        cm.PlayerAction.CanAct = true;

        var savedTime = UnityEngine.Time.realtimeSinceStartup;
        CombatManager.Instance = cm;
        cm.CurrentRounds = 3;
        ArenaRuntime.Rules = ArenaRuleFlags.Rotation;
        var own3 = new CombatActionResult { Action = CombatActionType.暗器 };
        var e3 = NetBattle.Exchange(cm, own3);
        Check("正常回合等待玩家", e3.MoveNext() && NetBattle.WaitingPick);
        NetBattle.InterceptNativeAction(CombatActionType.備揍);
        Check("原版按钮点到本轮禁招还能重选", !NetBattle.HasLocalPick && NetBattle.WaitingPick);
        UnityEngine.Time.realtimeSinceStartup += 89;
        Check("第89秒依然可以出招", e3.MoveNext() && NetBattle.WaitingPick);
        UnityEngine.Time.realtimeSinceStartup += 2;
        Check("超时按闲置发出，不沿用AI建议", e3.MoveNext() && NetBattle.WaitingPeer
            && own3.Action == CombatActionType.無動作 && NetBattle.LastPick == own3.Action);
        Check("超时同步到网络", peer.Has(NetProto.MsgRound, 2000, out f));
        var timeoutReader = new NetReader(f.Payload);
        timeoutReader.U8();
        Check("发给对方的是本轮闲置", timeoutReader.I32() == 3 && timeoutReader.U16() == 0);
        UnityEngine.Time.realtimeSinceStartup += 91;
        Check("先选方能等满对方90秒", e3.MoveNext() && NetBattle.WaitingPeer);
        NetSession.PeerPickRound = 3;
        NetSession.PeerPickAction = (int)CombatActionType.嘴砲;
        NetSession.HasPeerPick = true;
        Check("迟到但仍在等待窗口的招能结算", !e3.MoveNext() && NetBattle.ForcedEnemy == CombatActionType.嘴砲);
        UnityEngine.Time.realtimeSinceStartup = savedTime;
        ArenaRuntime.Rules = ArenaRuleFlags.None;

        // 4.28.3：候场聊天（MsgChat）—— 对面发来的一句要记下来，自己发的要真的写进连接
        NetChat.Reset();
        var chatIn = new NetWriter();
        chatIn.Str("侠客");
        chatIn.Str("先暂停");
        peer.Link.Send(NetProto.MsgChat, chatIn);
        bool gotChat = PumpUntil(() => NetChat.LastIn != null, 2000);
        Check("聊天：对面发来的一句收到了", gotChat && NetChat.LastIn.EndsWith("|先暂停"), NetChat.LastIn ?? "(没收到)");
        bool chatOut = NetSession.SendChat("马上开始");
        Check("聊天：自己这句也发出去了", chatOut && peer.Has(NetProto.MsgChat, 2000, out f), "");

        // 4.27.2：招式条选完就锁住；等对面出招时点原版按钮不能记成下一招；
        // 面板刚亮、Exchange 还没接手的零点几秒允许先记下（以前点了没反应）
        NetBattle.Reset();
        NetBattle.Active = true;
        NetSession.State = NetState.InBattle;
        ArenaRuntime.Fighting = true;
        bool passIdle = NetBattle.InterceptNativeAction(CombatActionType.嘴砲);
        Check("面板刚亮：原版按钮不直接打出去", !passIdle && !NetBattle.WaitingPick);
        Check("面板刚亮：这一下先记下（等出手窗口来了就用）", NetBattle.HasLocalPick && NetBattle.PendingPick == CombatActionType.嘴砲,
            NetBattle.PendingPick.ToString());

        // 等对面出招时再点：吞掉，不能变成下一招
        NetBattle.Reset();
        NetBattle.Active = true;
        NetSession.State = NetState.InBattle;
        ArenaRuntime.Fighting = true;
        NetBattle.WaitingPeer = true;
        bool passPeer = NetBattle.InterceptNativeAction(CombatActionType.暗器);
        Check("等对面出招：原版按钮这一下被吞掉", !passPeer);
        Check("等对面出招：没有记成下一招", !NetBattle.HasLocalPick,
            NetBattle.PendingPick.ToString());
        NetBattle.WaitingPeer = false;
        NetBattle.WaitingPick = true;
        NetBattle.WaitingRound = 3;
        bool passFirst = NetBattle.InterceptNativeAction(CombatActionType.嘴砲);
        Check("出招窗口：原版按钮被拦下（不直接打出去）", !passFirst);
        Check("出招窗口：第一下被记下", NetBattle.HasLocalPick && NetBattle.PendingPick == CombatActionType.嘴砲,
            NetBattle.PendingPick.ToString());
        NetBattle.InterceptNativeAction(CombatActionType.暗器);
        Check("出招窗口：第二下不覆盖已经选的招", NetBattle.PendingPick == CombatActionType.嘴砲,
            NetBattle.PendingPick.ToString());
        NetBattle.WaitingPick = false;
        NetBattle.WaitingRound = -1;

        // 4.26.9：只能闲置的回合 —— 招式条上的「闲置」也要能选中，作为这一回合的选择发出去
        NetBattle.Reset();
        NetBattle.Active = true;
        NetSession.State = NetState.InBattle;
        ArenaRuntime.Fighting = true;
        NetBattle.WaitingPick = true;
        NetBattle.WaitingRound = 4;
        bool passIdleBtn = NetBattle.InterceptNativeAction(CombatActionType.無動作);
        Check("闲置：原版「闲置」按钮被拦下", !passIdleBtn);
        Check("闲置：记下了这一回合的选择", NetBattle.HasLocalPick && NetBattle.PendingPick == CombatActionType.無動作,
            NetBattle.PendingPick.ToString());
        NetBattle.WaitingPick = false;
        NetBattle.WaitingRound = -1;

        // 4.28.1 联机连战：名单上报 / 收下 / 房主发来的下一场
        NetBattle.Reset();
        NetBattle.Active = true;
        ArenaRuntime.ChainMode = true;
        ArenaRuntime.ChainLeft.Clear();
        ArenaRuntime.ChainLeft.Add(new FighterBuild { CharId = "a", DisplayName = "甲" });
        ArenaRuntime.ChainLeft.Add(new FighterBuild { CharId = "b", DisplayName = "乙" });
        string qtext = NetBattle.QueueText();
        Check("连战：本方的名单编成两行", qtext.Split('\n').Length == 2, qtext.Replace('\n', '/'));
        NetBattle.SetMyQueue(qtext);
        Check("连战：本方名单读回来 2 人", NetBattle.MyQueue.Count == 2, NetBattle.MyQueue.Count.ToString());
        NetBattle.SetPeerQueue("c|丙");
        Check("连战：对面的名单收下了", NetBattle.PeerQueue.Count == 1 && NetBattle.PeerQueue[0] == "c|丙",
            string.Join("/", NetBattle.PeerQueue.ToArray()));
        NetBattle.OnChainNext(false, false, "c|丙", 120, 9, "x|丁", 40, 2);
        Check("连战：房主的结果收下了", NetBattle.SettleReady && !NetBattle.ChainHostWon && !NetBattle.ChainOver,
            "settle=" + NetBattle.SettleReady + " hostWon=" + NetBattle.ChainHostWon + " over=" + NetBattle.ChainOver);
        Check("连战：下一场两边上谁、带多少血按房主的来",
            NetBattle.NextOwnLine == "x|丁" && NetBattle.NextOwnHp == 40 && NetBattle.NextOwnSt == 2
                && NetBattle.NextPeerLine == "c|丙" && NetBattle.NextPeerHp == 120 && NetBattle.NextPeerSt == 9,
            NetBattle.NextOwnLine + "@" + NetBattle.NextOwnHp + " vs " + NetBattle.NextPeerLine + "@" + NetBattle.NextPeerHp);
        Check("连战：输的那位从名单里移出去了", NetBattle.PeerQueue.Count == 0, NetBattle.PeerQueue.Count.ToString());
        NetBattle.Reset();
        NetBattle.Active = NetBattle.ChainOn = true;
        NetBattle.ChainRound = 1;
        NetBattle.SetMyQueue("a|甲");
        NetBattle.SetPeerQueue("b|乙\nc|丙");
        cm.PlayerAction.Stat.Data.CurrentHealth = 34;
        cm.PlayerAction.Stat.Data.MaxHealth = 100;
        ArenaRuntime.ChainHeal = 50;
        NetBattle.HostFinish(true);
        Check("连战首胜，半回缺血并换对方第二人", NetBattle.NextReady && NetBattle.NextOwnHp == 67
            && NetBattle.NextPeerLine == "c|丙" && NetBattle.ChainRound == 2 && !NetSession.HasPeerPick);
        NetBattle.HostFinish(true);
        Check("重复结算不再剔除队员", NetBattle.PeerQueue.Count == 1);
        NetBattle.BeginNextFight();
        Check("次场清除上一场的结算并保留队列", !NetBattle.HostEnded && !NetBattle.SettleReady
            && !NetBattle.NextReady && NetBattle.ChainOn && NetBattle.PeerQueue.Count == 1);
        NetBattle.HostFinish(false);
        Check("第二场房主落败，连战可以结束", NetBattle.HostEnded && NetBattle.ChainOver
            && !NetBattle.SettleLeftWon && NetBattle.MyQueue.Count == 0 && !NetBattle.NextReady);
        ArenaRuntime.ChainHeal = 0;
        ArenaRuntime.ChainMode = false;
        Check("连战：没开连战就不报名单", NetBattle.QueueText() == "", NetBattle.QueueText());
        ArenaRuntime.ChainLeft.Clear();
        NetBattle.SetMyQueue("");
        NetBattle.SetPeerQueue("");
        NetBattle.Active = false;
        NetBattle.Reset();

        // 4.29.5：坏包 / 超长数据的兜底
        Check("坏包：不认识的招式号折成闲置", NetBattle.SafeActionId(12345) == 0, NetBattle.SafeActionId(12345).ToString());
        Check("坏包：血量气力夹进合法范围",
            NetBattle.ClampStat(-5) == 0 && NetBattle.ClampStat(999999999) == 999999,
            NetBattle.ClampStat(-5) + "/" + NetBattle.ClampStat(999999999));
        Check("坏包：超长名单行被截断", NetBattle.SafeBuildLine(new string('a', 5000)).Length == 4096,
            NetBattle.SafeBuildLine(new string('a', 5000)).Length.ToString());

        // 4.29.5：按对手记比分（测试桩里 DataDir 是空的，不会落盘）
        NetRecord.Clear();
        NetRecord.Record(true, "小明", "我");
        NetRecord.Record(false, "小明", "我");
        Check("战绩：对这个对手的比分", NetRecord.VsSummary("小明") == "对 小明 1 胜 1 负", NetRecord.VsSummary("小明"));
        Check("战绩：没打过的对手不提", NetRecord.VsSummary("路人") == "", NetRecord.VsSummary("路人"));
        NetRecord.Clear();

        // 4.29.14：名字长的对手也要查得到（以前记的时候截 16 字，查的时候用全名，永远查不到）
        string longName = "一个特别特别特别特别特别长长的对手名字";
        NetRecord.Record(true, longName, "我");
        Check("战绩：长名字对手也查得到", NetRecord.VsSummary(longName) != "", NetRecord.VsSummary(longName));
        Check("战绩：长名字对手只算一场", NetRecord.VsSummary(longName).Contains("1 胜 0 负"), NetRecord.VsSummary(longName));
        Check("战绩：长名字截到 16 字", longName.Length > 16 && NetRecord.VsSummary(longName).Contains(longName.Substring(0, 16)), NetRecord.VsSummary(longName));
        NetRecord.Clear();

        NetBattle.Mode = NetBattle.ModeAuto;
        Check("切回自动：本方不用手操", !NetBattle.LocalManualSide);
        Check("切回自动：对面也不手操", !NetBattle.PeerManualSide);
        NetBattle.Active = false;
        NetSession.Stop();
        peer.Link.Close();
        tcp.Close();
    }
}
