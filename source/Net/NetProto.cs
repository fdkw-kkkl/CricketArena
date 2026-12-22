using System;
using System.Collections.Generic;
using System.Text;

namespace CricketArena
{
    /// <summary>
    /// 联机协议（v2，当前为 TCP 直连，未来可由中继透明转发）。帧格式（全部小端）：
    ///   [u32 长度]  长度 = 后面的 body 字节数（含 8 字节头）
    ///   body: [u16 消息号][u16 协议版本][u32 CRC32(消息号+版本+负载)][负载]
    /// 单帧上限 64 KB；CRC 不过直接断开，不做重传（局域网 TCP 已经可靠，这里只防串包/半包）。
    /// </summary>
    internal static class NetProto
    {
        public const ushort Version = 2;     // 4.26.0：加了「房主设定」与「开战请求」两个消息
        public const int MaxBody = 65536;
        public const int BodyHeadLen = 8;     // u16 消息号 + u16 版本 + u32 CRC
        public const int HeaderLen = 12;      // 4 字节长度前缀 + 8 字节 body 头
        public const int FrameHeadLen = 4;    // u32 长度
        public const int DiscoverPort = 47777;
        public const int DefaultPort = 47778;

        /// <summary>连接超时。走樱花映射（公网节点）比局域网慢，给足 15 秒。</summary>
        public const int ConnectTimeoutMs = 15000;

        // 消息号。新增只往后加，别改旧值。
        public const ushort MsgHello = 1;      // 客户端 → 主机：名字、MOD 版本
        public const ushort MsgHelloAck = 2;   // 主机 → 客户端：接受 / 拒绝原因
        public const ushort MsgBye = 3;
        public const ushort MsgPing = 4;
        public const ushort MsgPong = 5;
        public const ushort MsgTeam = 6;       // 双方各报一次自己的队伍行
        public const ushort MsgStart = 7;      // 主机 → 客户端：开战（配置、模式、i32 请求编号）
        public const ushort MsgRound = 8;      // 主机 → 客户端：本回合双方动作 + 注入数值
        public const ushort MsgRoundAck = 9;   // 4.29.16：已经没人用（4.23.x 老协议的回执），留着占号，别拿 9 当新消息号 —— 老客户端可能还在发
        public const ushort MsgEnd = 10;       // 主机 → 客户端：本场结束 + i32 请求编号
        public const ushort MsgChat = 11;
        public const ushort MsgRules = 12;      // 主机 → 客户端：本局的场景 / 音乐 / 赛制
        public const ushort MsgStartAsk = 13;   // 主机 → 客户端：请求开战（i32 请求编号）
        public const ushort MsgStartOk = 14;    // 客户端 → 主机：同意 / 先等等 + i32 请求编号
        // 4.28.1：联机连战
        public const ushort MsgQueue = 15;      // 双方各报一次自己的连战出场顺序（\n 分隔的配置行）
        public const ushort MsgChainStart = 16; // 主机 → 客户端：这一场是连战（紧挨在 MsgStart 之前发）
        public const ushort MsgChainNext = 17;  // 主机 → 客户端：这一场打完，下一场两边上谁、各带多少残血

        // 4.28.2：房主开关连战，客端跟着开关（客端改不了房主的设定）
        public const ushort MsgChainMode = 18;  // 主机 → 客户端：房主这一侧的「连战」是开还是关

        // 4.29.8：出招禁令 / 回合上限 / 两场之间回血也要跟房主一致，
        // 否则一边到了上限按血量判胜、另一边还在继续打，两边对局就对不上了。
        public const ushort MsgRulesExtra = 19; // 主机 → 客户端：禁令位 + 回合上限 + 回血百分比 + 技能/词条/助战上限

        // 4.29.11：房主能撤回还没被答应的开战请求（以前点了就只能干等）
        public const ushort MsgStartCancel = 20; // 主机 → 客户端：刚才的开战请求取消了

        // 4.29.11：一局打完，两边各自选下一手（0 调整 / 1 再战），选同一样才继续
        public const ushort MsgNextWant = 21;    // 双向：我在结果窗里选了什么

        // 4.29.24（P3 内容包）：开局前先对一下两边的自制内容，不一致时房主可以把整包发过去
        public const ushort MsgCustomInfo = 22;  // 双向：自制内容条数 + 指纹
        public const ushort MsgCustomPack = 23;  // 主机 → 客户端：整包自制内容（JSON 文本）

        // 4.29.52：回合采用“先提交、后结算、再确认”的房主权威流程。
        // MsgRound 仍是双方的出招提案，MsgRoundCommit 是房主裁定后的双方最终出招，
        // MsgRoundState 是原版结算完成后的权威血量/气力。新增消息只往后加，兼容旧编号。
        public const ushort MsgRoundCommit = 24; // 房主 → 客户端：本回合最终动作 + 结算前状态
        public const ushort MsgResultAck = 28; // 房主收到客端确认后才放行连战换场
        public const ushort MsgRoundOpen = 26; // 回合准备完毕，房主下发气血、客端可选动作和重选序号
        public const ushort MsgRoundAbort = 27; // 对局同步失败，双方一起结束等待
        public const ushort MsgRoundState = 25;  // 房主 → 客户端：本回合结算后的权威状态

        private static readonly uint[] CrcTable = BuildTable();

        private static uint[] BuildTable()
        {
            var t = new uint[256];
            for (uint i = 0; i < 256; i++)
            {
                uint c = i;
                for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
                t[i] = c;
            }
            return t;
        }

        /// <summary>CRC32（IEEE 802.3）。seed 传上一次的返回值可以接着算。</summary>
        public static uint Crc32(byte[] buf, int off, int len, uint seed = 0)
        {
            uint c = seed ^ 0xFFFFFFFFu;
            for (int i = 0; i < len; i++) c = CrcTable[(c ^ buf[off + i]) & 0xFF] ^ (c >> 8);
            return c ^ 0xFFFFFFFFu;
        }

        public static byte[] Frame(ushort msg, byte[] payload)
        {
            int pl = payload == null ? 0 : payload.Length;
            if (pl > MaxBody - BodyHeadLen) throw new ArgumentException("net payload too big: " + pl);
            int body = BodyHeadLen + pl;     // body 不含 4 字节长度前缀
            var b = new byte[FrameHeadLen + body];
            b[0] = (byte)(body & 0xFF); b[1] = (byte)((body >> 8) & 0xFF);
            b[2] = (byte)((body >> 16) & 0xFF); b[3] = (byte)((body >> 24) & 0xFF);
            b[4] = (byte)(msg & 0xFF); b[5] = (byte)((msg >> 8) & 0xFF);
            b[6] = (byte)(Version & 0xFF); b[7] = (byte)((Version >> 8) & 0xFF);
            if (pl > 0) Buffer.BlockCopy(payload, 0, b, FrameHeadLen + BodyHeadLen, pl);
            uint crc = Crc32(b, FrameHeadLen, 4);   // 只算消息号+版本，CRC 字段本身不参与
            if (pl > 0) crc = Crc32(b, FrameHeadLen + BodyHeadLen, pl, crc);
            b[8] = (byte)(crc & 0xFF); b[9] = (byte)((crc >> 8) & 0xFF);
            b[10] = (byte)((crc >> 16) & 0xFF); b[11] = (byte)((crc >> 24) & 0xFF);
            return b;
        }

        /// <summary>把一帧 body（长度前缀已剥掉）拆成消息号与负载；校验失败返回 false。</summary>
        public static bool TryParse(byte[] body, int len, out ushort msg, out byte[] payload, out string error)
        {
            msg = 0; payload = null; error = null;
            if (body == null || len < BodyHeadLen) { error = "帧太短"; return false; }
            msg = (ushort)(body[0] | (body[1] << 8));
            ushort ver = (ushort)(body[2] | (body[3] << 8));
            if (ver != Version) { error = "协议版本不一致（对方 " + ver + "，本机 " + Version + "）"; return false; }
            uint crc = (uint)(body[4] | (body[5] << 8) | (body[6] << 16) | (body[7] << 24));
            int pl = len - BodyHeadLen;
            uint want = Crc32(body, 0, 4);
            if (pl > 0) want = Crc32(body, BodyHeadLen, pl, want);
            if (crc != want) { error = "校验失败（包坏了）"; return false; }
            payload = new byte[pl];
            if (pl > 0) Buffer.BlockCopy(body, BodyHeadLen, payload, 0, pl);
            return true;
        }
    }

    /// <summary>协议负载写入器（小端 + UTF-8 短字符串）。</summary>
    internal sealed class NetWriter
    {
        private readonly List<byte> _b = new List<byte>(64);
        public int Length => _b.Count;

        public void U8(byte v) { _b.Add(v); }
        public void U16(ushort v) { _b.Add((byte)(v & 0xFF)); _b.Add((byte)((v >> 8) & 0xFF)); }
        public void I32(int v) { U16((ushort)(v & 0xFFFF)); U16((ushort)((v >> 16) & 0xFFFF)); }
        public void Bool(bool v) { _b.Add(v ? (byte)1 : (byte)0); }
        public void F32(float v) { I32(BitConverter.ToInt32(BitConverter.GetBytes(v), 0)); }
        public void Str(string s)
        {
            byte[] raw = string.IsNullOrEmpty(s) ? Array.Empty<byte>() : Encoding.UTF8.GetBytes(s);
            if (raw.Length > 0x7FFF)
            {
                // 4.29.32：截断不该静默发生，至少留一条日志（调用方应按字节数提前拦）。
                Plugin.Log.LogWarning("[net] string too long, truncated: " + s.Length + " chars / " + raw.Length + " bytes");
                int chars = 0;
                int bytes = 0;
                while (chars < s.Length)
                {
                    int take = char.IsHighSurrogate(s[chars]) && chars + 1 < s.Length && char.IsLowSurrogate(s[chars + 1]) ? 2 : 1;
                    int next = Encoding.UTF8.GetByteCount(s.ToCharArray(), chars, take);
                    if (bytes + next > 0x7FFF) break;
                    bytes += next;
                    chars += take;
                }
                raw = Encoding.UTF8.GetBytes(s.Substring(0, chars));
            }
            U16((ushort)raw.Length);
            if (raw.Length > 0) _b.AddRange(raw);
        }
        public byte[] ToArray() { return _b.ToArray(); }
    }

    /// <summary>协议负载读取器。越界读取一律返回默认值，绝不抛异常（Mono 下未捕获异常会崩游戏）。</summary>
    internal sealed class NetReader
    {
        private readonly byte[] _b;
        private int _i;
        private bool _valid = true;
        public NetReader(byte[] b) { _b = b ?? Array.Empty<byte>(); }
        public bool End => _i >= _b.Length;
        public int Left => _b.Length - _i;
        public bool Valid => _valid;

        public byte U8() { if (_i + 1 > _b.Length) { _valid = false; return 0; } return _b[_i++]; }
        public ushort U16()
        {
            if (_i + 2 > _b.Length) { _valid = false; return 0; }
            ushort v = (ushort)(_b[_i] | (_b[_i + 1] << 8)); _i += 2; return v;
        }
        public int I32()
        {
            if (_i + 4 > _b.Length) { _valid = false; return 0; }
            int v = _b[_i] | (_b[_i + 1] << 8) | (_b[_i + 2] << 16) | (_b[_i + 3] << 24);
            _i += 4; return v;
        }
        public bool Bool() { return U8() != 0; }
        public float F32() { return BitConverter.ToSingle(BitConverter.GetBytes(I32()), 0); }
        public string Str()
        {
            int n = U16();
            if (n <= 0) return "";
            if (_i + n > _b.Length) { _i = _b.Length; _valid = false; return ""; }   // 包坏了：吃掉剩余字节，后面字段一律读默认值
            string s = Encoding.UTF8.GetString(_b, _i, n);
            _i += n;
            return s;
        }
    }
}
