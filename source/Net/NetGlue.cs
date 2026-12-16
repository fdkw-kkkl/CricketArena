using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace CricketArena
{
    /// <summary>联机功能的每帧驱动与零碎工具，界面与战斗都从这里走。</summary>
    internal static class NetGlue
    {
        /// <summary>面板打开时用来扫房间的那只 UDP（开房时不用它，房间由 NetSession.Discovery 播）。</summary>
        public static NetDiscovery Browser;

        private static string _lastTeamLine;
        private static string _lastRulesSig;
        private static string _lastQueueText;   // 4.28.1：连战名单，变了就报给对面
        private static int _lastChainMode = -1;  // 4.28.2：房主这一侧连战开没开，变了就告诉客端

        private static string RulesSig()
        {
            // 4.29.8：出招禁令 / 回合上限 / 回血也进签名，房主一改就重发
            return (ArenaRuntime.SceneLevelName ?? "") + "|" + ArenaRuntime.MusicIndex + "|" + ArenaRuntime.SeriesTarget
                + "|" + (int)ArenaRuntime.Rules + "|" + ArenaRuntime.RoundLimit + "|" + ArenaRuntime.ChainHeal
                + "|" + ArenaRuntime.MaxTalentSlots + "|" + ArenaRuntime.MaxSpecialCopies + "|" + ArenaRuntime.MaxSupports;
        }

        public static void Tick()
        {
            try { NetSession.Tick(); } catch (Exception e) { Plugin.Log.LogWarning("[net] tick: " + e.Message); }
            if (NetSession.State == NetState.Lobby)
            {
                // 候场时两边都可能换人物：谁的配置变了就重报一次，对面那一侧跟着换
                var b = ArenaRuntime.LeftBuild;
                string line = b == null ? "" : (ArenaData.BuildToLine(b) ?? "");
                if (!string.IsNullOrEmpty(line) && line != _lastTeamLine)
                {
                    _lastTeamLine = line;
                    try { NetSession.SendTeam(); } catch (Exception e) { Plugin.Log.LogWarning("[net] resend team: " + e.Message); }
                }
                // 4.28.1 连战：名单变了就报给对面，对面那侧会摆出来（右侧只读）
                string queue = NetBattle.QueueText();
                if (queue != _lastQueueText)
                {
                    _lastQueueText = queue;
                    try { NetBattle.SetMyQueue(queue); NetSession.SendQueue(queue); }
                    catch (Exception e) { Plugin.Log.LogWarning("[net] send queue: " + e.Message); }
                }
                // 房主改了场景 / 音乐 / 赛制，推给客端
                if (NetSession.IsHost)
                {
                    string sig = RulesSig();
                    if (sig != _lastRulesSig)
                    {
                        _lastRulesSig = sig;
                        try { NetSession.SendRules(); } catch (Exception e) { Plugin.Log.LogWarning("[net] resend rules: " + e.Message); }
                    }
                    // 4.28.2：房主开 / 关连战，客端跟着开 / 关（客端改不了房主的设定）
                    int chainMode = ArenaRuntime.ChainMode ? 1 : 0;
                    if (chainMode != _lastChainMode)
                    {
                        _lastChainMode = chainMode;
                        try { NetSession.SendChainMode(chainMode == 1); } catch (Exception e) { Plugin.Log.LogWarning("[net] send chain mode: " + e.Message); }
                    }
                }
                // 对面那侧永远以对方报来的配置为准：本地任何改法都会被拉回来
                var peer = NetSession.PeerBuild;
                if (peer != null && !ArenaRuntime.Fighting && !ReferenceEquals(ArenaRuntime.RightBuild, peer))
                {
                    try { ArenaOverlay.ApplyPeerBuild(peer); } catch (Exception e) { Plugin.Log.LogWarning("[net] keep peer build: " + e.Message); }
                }
            }
            else
            {
                _lastTeamLine = null;
                _lastRulesSig = null;
                _lastQueueText = null;
                _lastChainMode = -1;
            }
            if (Browser != null)
            {
                try { Browser.Tick(); } catch (Exception e) { Plugin.Log.LogWarning("[net] browse: " + e.Message); }
            }
        }

        /// <summary>一局打完退回候场：把「上次报过的配置 / 设定」清掉，下一帧会重新报一次。</summary>
        public static void OnBattleReturned()
        {
            _lastTeamLine = null;
            _lastRulesSig = null;
            _lastQueueText = null;   // 连战名单在下一帧重报一次
            _lastChainMode = -1;     // 连战开关也重报一次
        }

        public static void OnPanelOpened()
        {
            if (NetSession.State != NetState.Off) return;
            if (Browser != null) return;
            try
            {
                Browser = new NetDiscovery();
                Browser.StartListen();
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[net] browse start failed: " + e.Message);
                Browser = null;
            }
        }

        public static void OnPanelClosed()
        {
            try { if (Browser != null) Browser.Dispose(); } catch { }
            Browser = null;
        }

        public static void PauseBrowse()
        {
            try { if (Browser != null) Browser.Dispose(); } catch { }
            Browser = null;
        }

        public static bool Host(int port, string name)
        {
            PauseBrowse();
            return NetSession.StartHost(port, name);
        }

        public static bool Join(string address, int port, string name)
        {
            PauseBrowse();
            return NetSession.StartJoin(address, port, name);
        }

        /// <summary>4.28.0：按 4 位房间码进房（靠局域网广播找房主的房间）。</summary>
        public static bool JoinByCode(string code, string name)
        {
            PauseBrowse();
            return NetSession.JoinByCode(code, name);
        }

        public static void Leave()
        {
            if (NetSession.Live)
            {
                try { NetSession.SendBye(); } catch { }
            }
            NetSession.Stop();
            OnPanelClosed();
        }

        /// <summary>离场/回标题时收尾，别把对局挂在半路。</summary>
        public static void OnLeaveArena()
        {
            if (NetSession.State == NetState.Off) return;
            Plugin.Log.LogInfo("[net] leaving arena, closing session state=" + NetSession.State);
            Leave();
        }

        /// <summary>本机在局域网里的 IPv4，给对面手输用。</summary>
        public static string LocalAddresses()
        {
            var list = new List<string>();
            try
            {
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    foreach (var ua in ni.GetIPProperties().UnicastAddresses)
                    {
                        if (ua.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                        string s = ua.Address.ToString();
                        if (s.StartsWith("169.254.")) continue;   // 自动私有地址，连不通
                        if (!list.Contains(s)) list.Add(s);
                    }
                }
            }
            catch { }
            if (list.Count == 0) list.Add("127.0.0.1");
            return string.Join(" / ", list.ToArray());
        }

        public static string ActionName(int act)
        {
            try { return ((Mortal.Combat.CombatActionType)act).ToString(); }
            catch { return act.ToString(); }
        }
    }
}
