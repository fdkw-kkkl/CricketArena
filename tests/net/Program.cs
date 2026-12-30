using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using CricketArena;

// 联机协议与链路测试（4.23.96 的新 Net/ 层）：
// 帧格式 / CRC / 版本 / 越界读取 / 真实 TCP 环回收发。
// 全部在本机进程内跑，不依赖 Unity，也不进游戏。
internal static class NetTestProgram
{
    private static int fails;

    private static void Check(string what, bool ok, string detail = "")
    {
        if (ok) { Console.WriteLine("OK   " + what); return; }
        fails++;
        Console.WriteLine("FAIL " + what + (detail.Length > 0 ? "  <- " + detail : ""));
    }

    private static int FreePort()
    {
        var lis = new TcpListener(IPAddress.Loopback, 0);
        lis.Start();
        int port = ((IPEndPoint)lis.LocalEndpoint).Port;
        lis.Stop();
        return port;
    }

    private static NetLink.NetFrame PumpOne(NetLink link, int ms)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < ms)
        {
            NetLink.NetFrame f;
            if (link.TryReceive(out f)) return f;
            Thread.Sleep(10);
        }
        return default(NetLink.NetFrame);
    }

    private static int Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "--pair-only")
            return SessionTest.PairOnly();
        if (args.Length == 2 && args[0] == "--pair-client")
            return SessionTest.PairClient(int.Parse(args[1]));
        ExternalTest.Run((name, ok) => Check(name, ok));
        YosaTest.Run((name, ok) => Check(name, ok));
        // ---- 写入器 / 读取器 ----
        var w = new NetWriter();
        w.U8(7); w.U16(513); w.I32(-123456); w.Bool(true); w.F32(1.5f); w.Str("捅人");
        byte[] body = w.ToArray();
        var r = new NetReader(body);
        Check("reader U8", r.U8() == 7);
        Check("reader U16", r.U16() == 513);
        Check("reader I32 负数", r.I32() == -123456);
        Check("reader Bool", r.Bool());
        Check("reader F32", Math.Abs(r.F32() - 1.5f) < 0.0001f);
        Check("reader Str 中文", r.Str() == "捅人", r.Str());
        Check("reader 读完", r.End && r.Left == 0, "end=" + r.End + " left=" + r.Left);

        var empty = new NetReader(new byte[0]);
        Check("越界读取不抛异常", empty.U8() == 0 && empty.U16() == 0 && empty.I32() == 0 && empty.Str() == "" && empty.Left == 0);
        var cut = new NetReader(new byte[] { 4, 0, 65 });   // 声称 4 字节，实际只有 1 字节
        Check("字符串长度越界不抛异常", cut.Str() == "" && cut.Left == 0);

        // ---- 帧 ----
        byte[] payload = Encoding.UTF8.GetBytes("回合数据");
        byte[] frame = NetProto.Frame(NetProto.MsgRound, payload);
        int bodyLen = frame[0] | (frame[1] << 8) | (frame[2] << 16) | (frame[3] << 24);
        Check("帧长度前缀与内容一致", bodyLen == frame.Length - 4, bodyLen + " vs " + (frame.Length - 4));
        Check("帧总长 = 4 + 8 + 负载", frame.Length == 4 + 8 + payload.Length, frame.Length.ToString());
        var bodyOnly = new byte[bodyLen];
        Buffer.BlockCopy(frame, 4, bodyOnly, 0, bodyLen);
        ushort msg; byte[] back; string err;
        bool ok = NetProto.TryParse(bodyOnly, bodyLen, out msg, out back, out err);
        Check("帧解析成功", ok, err);
        Check("帧消息号", msg == NetProto.MsgRound, msg.ToString());
        Check("帧负载一致", back != null && Encoding.UTF8.GetString(back) == "回合数据");

        // 空负载帧（body 只有 8 字节头）
        byte[] e0 = NetProto.Frame(NetProto.MsgPing, new byte[0]);
        int e0Len = e0[0] | (e0[1] << 8) | (e0[2] << 16) | (e0[3] << 24);
        var e0Body = new byte[e0Len];
        Buffer.BlockCopy(e0, 4, e0Body, 0, e0Len);
        Check("空负载帧能过", e0Len == 8 && NetProto.TryParse(e0Body, e0Len, out msg, out back, out err) && back.Length == 0, e0Len + " " + err);

        // 坏的 CRC
        bodyOnly[bodyLen - 1] ^= 0xFF;
        Check("CRC 不对时拒绝", !NetProto.TryParse(bodyOnly, bodyLen, out msg, out back, out err), err);
        bodyOnly[bodyLen - 1] ^= 0xFF;
        Check("改回来又能过", NetProto.TryParse(bodyOnly, bodyLen, out msg, out back, out err), err);

        // 版本不对
        bodyOnly[2] = 99;
        Check("协议版本不一致时拒绝", !NetProto.TryParse(bodyOnly, bodyLen, out msg, out back, out err), err);
        bodyOnly[2] = (byte)NetProto.Version;

        // 太短
        Check("太短的帧拒绝", !NetProto.TryParse(new byte[4], 4, out msg, out back, out err), err);

        // 超长负载
        bool threw = false;
        try { NetProto.Frame(1, new byte[NetProto.MaxBody]); }
        catch (ArgumentException) { threw = true; }
        Check("超长负载直接拒绝", threw);

        // CRC 链式
        byte[] part = Encoding.UTF8.GetBytes("abcdef");
        uint all = NetProto.Crc32(part, 0, part.Length, 0);
        uint chain = NetProto.Crc32(part, 0, 2, 0);
        chain = NetProto.Crc32(part, 2, part.Length - 2, chain);
        Check("CRC 分段累加一致", all == chain, all.ToString("X8") + " vs " + chain.ToString("X8"));

        // ---- 真实 TCP 环回 ----
        int port = FreePort();
        var listener = new TcpListener(IPAddress.Loopback, port);
        listener.Start(2);
        var client = new NetLink();
        Check("客户端连上监听端", client.Connect("127.0.0.1", port, 3000), client.LastError);
        TcpClient serverTcp = listener.AcceptTcpClient();
        var server = new NetLink();
        server.Adopt(serverTcp);
        Check("两侧都算活着", client.Alive && server.Alive);

        var big = new byte[60000];
        new Random(7).NextBytes(big);
        var list = new List<byte[]> { new byte[0], Encoding.UTF8.GetBytes("hello 联机"), big };
        client.Send(NetProto.MsgPing, list[0]);
        client.Send(NetProto.MsgChat, list[1]);
        client.Send(NetProto.MsgRound, list[2]);

        bool allFrames = true;
        string detail = "";
        for (int i = 0; i < 3; i++)
        {
            var f = PumpOne(server, 4000);
            if (f.Payload == null) { allFrames = false; detail = "第 " + (i + 1) + " 帧没到"; break; }
            ushort wantMsg = i == 0 ? NetProto.MsgPing : (i == 1 ? NetProto.MsgChat : NetProto.MsgRound);
            if (f.Msg != wantMsg) { allFrames = false; detail = "消息号 " + f.Msg + " != " + wantMsg; break; }
            if (f.Payload.Length != list[i].Length) { allFrames = false; detail = "第 " + (i + 1) + " 帧长度 " + f.Payload.Length + " != " + list[i].Length; break; }
            for (int k = 0; k < f.Payload.Length; k++)
                if (f.Payload[k] != list[i][k]) { allFrames = false; detail = "第 " + (i + 1) + " 帧第 " + k + " 字节不一致"; break; }
            if (!allFrames) break;
        }
        Check("连续三帧（含 60KB 大包）原样到达", allFrames, detail);

        server.Send(NetProto.MsgEnd, new byte[] { 1 });
        var rev = PumpOne(client, 4000);
        Check("反向单帧到达", rev.Payload != null && rev.Msg == NetProto.MsgEnd && rev.Payload.Length == 1 && rev.Payload[0] == 1);

        client.Close();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < 3000 && server.Alive) Thread.Sleep(20);
        Check("对端关闭后能发现", !server.Alive, "alive=" + server.Alive);
        server.Close();
        listener.Stop();

        fails += SessionTest.Run();

        Console.WriteLine(fails == 0 ? "ALL OK" : ("FAILURES " + fails));
        return fails == 0 ? 0 : 1;
    }
}
