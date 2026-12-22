using UnityEngine;

namespace CricketArena
{
    internal static partial class NetSession
    {
        private static byte[] _pendingResult;
        private static ushort _resultType;
        private static int _resultMatch, _resultFight, _receivedMatch = -1, _receivedFight = -1;
        private static float _resendAt, _ackLimit;

        internal static bool AwaitingResultAck => _pendingResult != null && IsHost && InBattle;
        private static void ClearResultSync()
        {
            _pendingResult = null;
            _receivedMatch = _receivedFight = -1;
        }

        private static void SendResult(ushort type, NetWriter packet, int fight)
        {
            _resultMatch = MatchId;
            _resultFight = fight;
            _resultType = type;
            _pendingResult = packet.ToArray();
            _resendAt = Time.realtimeSinceStartup + 2f;
            _ackLimit = Time.realtimeSinceStartup + 30f;
            if (Link == null || !Link.Send(type, _pendingResult))
                Plugin.Log.LogWarning("[net] result send failed, awaiting retry");
        }

        private static void TickResultSync()
        {
            if (!AwaitingResultAck || Time.realtimeSinceStartup < _resendAt) return;
            if (_resultMatch != MatchId) { ClearResultSync(); return; }
            if (Time.realtimeSinceStartup >= _ackLimit)
            {
                _pendingResult = null;
                NetBattle.AbortSync("对方未确认结算，请回到配置重新连接");
                return;
            }
            _resendAt = Time.realtimeSinceStartup + 2f;
            if (Link != null) Link.Send(_resultType, _pendingResult);
            Plugin.Log.LogWarning("[net] retransmit result match=" + _resultMatch + " fight=" + _resultFight);
        }

        private static void ConfirmResult(int match, int fight)
        {
            _receivedMatch = match;
            _receivedFight = fight;
            var ack = new NetWriter();
            ack.I32(match);
            ack.I32(fight);
            if (Link != null) Link.Send(NetProto.MsgResultAck, ack);
        }

        private static bool FirstResult(int match, int fight)
        {
            if (!InBattle || !IsClient || match != MatchId) return false;
            if (_receivedMatch == match && _receivedFight == fight)
            {
                ConfirmResult(match, fight);
                return false;
            }
            return fight == FightId && NetBattle.Active && !NetBattle.HostEnded;
        }

        private static void ReceiveResultAck(int match, int fight)
        {
            if (!AwaitingResultAck || match != _resultMatch || fight != _resultFight) return;
            _pendingResult = null;
            Plugin.Log.LogInfo("[net] result acknowledged match=" + match + " fight=" + fight);
        }
    }
}
