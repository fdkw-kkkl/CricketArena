using System;
using System.Net;
using System.Net.Sockets;
using UnityEngine;

namespace CricketArena
{
    /// <summary>
    /// 4.23.83：联机的游戏侧胶水层 —— 状态机在 ArenaNet.cs（纯 C#），这里只负责
    /// 每帧驱动、开房 / 加入、把日志写进 BepInEx 日志。所有入口都包了 try，出错不会把游戏带崩。
    /// </summary>
    public static partial class ArenaRuntime
    {
        public static NetSession Net = new NetSession();

        /// <summary>本机自称（暂用系统用户名，够区分两个玩家了）。</summary>
        public static string NetWho()
        {
            try
            {
                string n = Environment.UserName;
                if (string.IsNullOrEmpty(n)) n = "玩家";
                n = n.Replace('\n', ' ').Replace('|', '/');
                if (n.Length > 16) n = n.Substring(0, 16);
                return n;
            }
            catch { return "玩家"; }
        }

        public static void NetStartHost(int port)
        {
            try
            {
                Net.Stop();
                Net = new NetSession();
                Net.StartHost(port, Plugin.Version, NetWho());
                Plugin.Log.LogInfo("[net] host port=" + port + " ver=" + Plugin.Version + " name=" + NetWho());
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning("[net] host 失败：" + ex.Message);
            }
        }

        public static void NetStartJoin(string addr, int port)
        {
            try
            {
                string h = (addr ?? "").Trim();
                if (h.Length == 0) { ConfigStatus = "\u2060联机：先填上对方的地址"; return; }
                Net.Stop();
                Net = new NetSession();
                Net.StartJoin(h, port, Plugin.Version, NetWho(), 8000);
                Plugin.Log.LogInfo("[net] join " + h + ":" + port + " ver=" + Plugin.Version);
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning("[net] join 失败：" + ex.Message);
            }
        }

        public static void NetStop()
        {
            try
            {
                if (Net.IsAlive) Net.SendBye();
            }
            catch { }
            try { Net.Stop(); Plugin.Log.LogInfo("[net] stopped"); } catch { }
        }

        public static void TickNet()
        {
            try { Net.Tick(); }
            catch (Exception ex) { Plugin.Log.LogWarning("[net] tick 异常：" + ex.Message); }
        }

        /// <summary>本机在局域网里的 IPv4，给「复制我的地址」用（公网地址要靠端口转发或组网工具）。</summary>
        public static string NetLocalAddress()
        {
            try
            {
                IPHostEntry he = Dns.GetHostEntry(Dns.GetHostName());
                for (int i = 0; i < he.AddressList.Length; i++)
                {
                    IPAddress ip = he.AddressList[i];
                    if (ip.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip))
                        return ip.ToString();
                }
            }
            catch { }
            return "127.0.0.1";
        }

        // 4.23.84：中继（陌生人用）。任何一位玩家都能开一台，别人填地址就能进。
        public static NetRelay Relay = new NetRelay();

        public static bool RelayStart(int port)
        {
            try
            {
                RelayStop();
                Relay = new NetRelay();
                bool ok = Relay.Start(port);
                if (ok) Plugin.Log.LogInfo("[net] 中继已开启 port=" + port);
                else Plugin.Log.LogWarning("[net] 中继开不了：" + Relay.LastError);
                return ok;
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning("[net] 中继异常：" + ex.Message);
                return false;
            }
        }

        public static void RelayStop()
        {
            try { Relay.Dispose(); } catch { }
            Relay = new NetRelay();
        }

        public static string NetShareCode(int port)
        {
            try { return NetShare.Encode(NetLocalAddress(), port); } catch { return ""; }
        }

        public static void NetRelayHost(string relayHost, int relayPort, string roomName)
        {
            try
            {
                string h = (relayHost ?? "").Trim();
                if (h.Length == 0) { ConfigStatus = "\u2060中继：先填中继地址"; return; }
                Net = new NetSession();
                Net.StartRelayHost(h, relayPort, roomName, Plugin.Version, NetWho());
                Plugin.Log.LogInfo("[net] relay host " + h + ":" + relayPort + " room=" + roomName);
            }
            catch (Exception ex) { Plugin.Log.LogWarning("[net] relay host 失败：" + ex.Message); }
        }

        public static void NetRelayBrowse(string relayHost, int relayPort)
        {
            try
            {
                string h = (relayHost ?? "").Trim();
                if (h.Length == 0) { ConfigStatus = "\u2060中继：先填中继地址"; return; }
                Net = new NetSession();
                Net.StartRelayBrowse(h, relayPort, Plugin.Version, NetWho());
            }
            catch (Exception ex) { Plugin.Log.LogWarning("[net] relay browse 失败：" + ex.Message); }
        }

        public static void NetRelayJoin(string relayHost, int relayPort, string roomId)
        {
            try
            {
                string h = (relayHost ?? "").Trim();
                if (h.Length == 0) { ConfigStatus = "\u2060中继：先填中继地址"; return; }
                Net = new NetSession();
                Net.StartRelayJoin(h, relayPort, roomId, Plugin.Version, NetWho());
                Plugin.Log.LogInfo("[net] relay join " + h + ":" + relayPort + " room=" + roomId);
            }
            catch (Exception ex) { Plugin.Log.LogWarning("[net] relay join 失败：" + ex.Message); }
        }

        public static int NetRoundNow()
        {
            try { return RoundNowForUi(); } catch { return 0; }
        }
    }
}