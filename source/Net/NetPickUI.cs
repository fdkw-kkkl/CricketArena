using System;
using System.Linq;
using Mortal.Combat;
using UnityEngine;

namespace CricketArena
{
    /// <summary>
    /// 4.26.5：联机手操的招式条（按用户要求重新加回来）。
    /// 4.26.6：按钮改成简体、顺序 嘴攻 / 捅人 / 背揍 / 暗器 / 绝招，整条可拖动。
    /// 4.26.7：去掉「建议出招」；选完这一招就锁住按钮，显示「已选 X，等对方出招…」，
    ///         免得玩家以为没点上又点第二下（两边同时出招时最容易踩）。
    /// 只在对局中「轮到我出招」或「等对方出招」时出现，默认在屏幕下方；
    /// 点条上的按钮和点游戏原版下方的出招按钮效果一样（都走 NetBattle.LocalPick）。
    /// </summary>
    internal static class NetPickUI
    {
        // 拖动后的位置（条左上角的屏幕坐标）；_hasPos 为 false 时用默认的「下方居中」。
        private static Vector2 _pos;
        private static bool _hasPos;
        private static bool _dragging;
        private static Vector2 _grab;   // 按下时鼠标相对条左上角的偏移
        private static float _nudgeAt = -99f;   // 4.29.5：「催一下」上次发送时间（5 秒内只发一次）

        internal static void DrawNetPickBar(float vw, float vh)
        {
            if (!NetBattle.Active)
            {
                // 一局结束就回到默认位置，下一局不会停在上一局拖到的地方
                _hasPos = false;
                _dragging = false;
                return;
            }
            if (!NetBattle.WaitingPick && !NetBattle.WaitingPeer) return;
            var m = CombatManager.Instance;
            if (m == null) return;

            float w = Mathf.Min(780f, vw - 60f);
            float h = 116f;
            float x = _hasPos ? _pos.x : (vw - w) / 2f;
            float y = _hasPos ? _pos.y : vh - 286f;
            x = Mathf.Clamp(x, 0f, Mathf.Max(0f, vw - w));
            y = Mathf.Clamp(y, 0f, Mathf.Max(0f, vh - h));

            // 拖动：按住标题那一行（34px）拖，拖到哪里就停在哪里，夹在屏幕内
            var ev = Event.current;
            if (ev != null)
            {
                var handle = new Rect(x, y, w, 34f);
                if (ev.type == EventType.MouseDown && ev.button == 0 && handle.Contains(ev.mousePosition))
                {
                    _dragging = true;
                    _grab = ev.mousePosition - new Vector2(x, y);
                    ev.Use();
                }
                else if (ev.type == EventType.MouseDrag && _dragging)
                {
                    var np = ev.mousePosition - _grab;
                    np.x = Mathf.Clamp(np.x, 0f, Mathf.Max(0f, vw - w));
                    np.y = Mathf.Clamp(np.y, 0f, Mathf.Max(0f, vh - h));
                    _pos = np;
                    _hasPos = true;
                    x = np.x;
                    y = np.y;
                    ev.Use();
                }
                else if (ev.type == EventType.MouseUp && _dragging)
                {
                    _dragging = false;
                    ev.Use();
                }
            }

            var r = new Rect(x, y, w, h);
            GUI.Box(r, "", UiTheme.Box);

            int round = NetBattle.WaitingRound > 0 ? NetBattle.WaitingRound : m.CurrentRounds;
            bool mine = NetBattle.WaitingPick;
            bool picked = mine && NetBattle.HasLocalPick;
            bool waitingCommit = !mine && NetSession.IsClient && NetSession.HasPeerPick && NetSession.PeerPickRound == round;
            string head = mine
                ? "\u2060第 " + round + " 回合：轮到你出招（" + NetBattle.ModeName(NetBattle.Mode) + "）"
                : "\u2060第 " + round + (waitingCommit ? " 回合 · 双方已选招" : " 回合 · 等对方出招…");
            if (ArenaRuntime.Rules == ArenaRuleFlags.Rotation)
                head += "　" + ArenaRuntime.RotationHint(round);
            UiTheme.LabelFit(new Rect(r.x + 16f, r.y + 8f, w - 32f, 26f), head, UiTheme.SubTitle);

            if (waitingCommit)
            {
                UiTheme.LabelFit(new Rect(r.x + 16f, r.y + 42f, w - 32f, 24f),
                    "等待房主确认本回合指令，请勿重复点击", UiTheme.Small);
                return;
            }
            if (!mine)
            {
                UiTheme.LabelFit(new Rect(r.x + 16f, r.y + 42f, w - 32f, 24f),
                    "你已出「" + Label(NetBattle.LastPick) + "」，等对方选完再结算　（按住标题可拖动）", UiTheme.Small);
                // 4.29.5：等太久可以催一下（走聊天通道，对面画面上会飘一行字）
                // 4.29.32：按钮总是画出来，只把「5 秒内不重复发」放在点击判定里 —— 以前节流期内整颗按钮消失。
                if (UiTheme.Btn(new Rect(r.x + (w - 150f) / 2f, r.y + 70f, 150f, 30f), "\u2060催一下（对面能看到）", UiTheme.Button)
                    && Time.realtimeSinceStartup - _nudgeAt > 5f)
                {
                    _nudgeAt = Time.realtimeSinceStartup;
                    NetChat.Send("（催一下）就等你出招啦");
                }
                return;
            }

            var p = m.PlayerAction;
            var ultimate = p != null ? p.GetCurrentUltimateLevel() : CombatActionType.絕招1;
            // 4.29.2：人物被游戏限定出招时（愤怒 / 疯狂只准某一招，或者 CanAction 把整回合关掉），
            // 招式条只放行游戏指定的那一招 —— 以前只看 CanUseXxx，被限定的角色照样能点别的招，
            // 提交上去和对面按规则算出来的结果就对不上。其余情况也改按 ActionUsable 判（含被禁用 / 被抑制）。
            bool forced = false;
            CombatActionType forcedAct = CombatActionType.無動作;
            try
            {
                if (p != null)
                {
                    // 4.29.47：不要在这里直接 p.AutoAction()——它在「限武器」模式会抽 Random，
                    // 每帧重绘都可能换一个显示，提交时又抽到别的招。统一用回合缓存，
                    // 让招式条显示、提交前规范化、敌招补丁拿到的是同一个结果。
                    var fa = NetBattle.ForcedAction(p);
                    if (fa.HasValue)
                    {
                        forced = true;
                        forcedAct = fa.Value;
                    }
                }
            }
            catch { forced = false; }
            // 4.29.10：不管「扰乱」在原版里走哪条机制，只要 CanUseAnyAction() 说这回合没招可用，就只留「闲置」
            if (!NetBattle.GameCanAct(p) && (p == null || !ArenaRuntime.LearnedMoves(true).Any(d => ArenaRuntime.MoveReady(p, d, m.CurrentRounds)))) { forced = true; forcedAct = CombatActionType.無動作; }
            System.Func<CombatActionType, bool> canUse = act =>
            {
                if (p == null) return false;
                if (forced) return act == forcedAct;
                return NetBattle.NativeSelectable(p, act, m.CurrentRounds) || ArenaRuntime.PrimaryCommand(p, act, m.CurrentRounds)?.Move != null;
            };
            // 4.26.9：这一回合有没有任何一个招能用？全是灰的时候只留「闲置」一颗，别让玩家没路走
            bool anyUsable = p != null &&
                (canUse(CombatActionType.嘴砲) || canUse(CombatActionType.捅人) || canUse(CombatActionType.備揍) ||
                 canUse(CombatActionType.暗器) || canUse(ultimate));
            // 4.26.7：不再提示「建议出招」，只写清楚该干什么 / 已经选了什么
            string hint = picked
                ? "已选 " + Label(NetBattle.PendingPick) + "，等对方出招…"
                : (forced
                    ? (forcedAct == CombatActionType.無動作
                        ? "本回合没法行动（人物被限制出招）：点「闲置」跳过这一回合"
                        : "人物被限制出招：这一回合只能出「" + Label(forcedAct) + "」，别的按钮是灰的")
                    : (anyUsable
                        ? "点下面的按钮，或点游戏原版下方的出招按钮都行"
                        : "本回合没法行动（别的按钮都是灰的）：点「闲置」跳过这一回合，对面不会干等"));
            if (!picked && NetBattle.RetryNotice.Length > 0) hint = NetBattle.RetryNotice;
            if (p?.Stat?.Data != null) hint = "气力 " + p.Stat.Data.CurrentStamina + "　" + hint;
            int pickLeft = NetBattle.PickSecondsLeft;
            if (!picked && pickLeft >= 0) hint += "（" + pickLeft + " 秒后" + (forced ? "自动提交" : "闲置") + "）";
            UiTheme.LabelFit(new Rect(r.x + 16f, r.y + 42f, w - 32f, 22f),
                "\u2060" + hint + "　（按住标题可拖动）", UiTheme.Small);

            float bw = Mathf.Min(112f, (w - 64f) / 6f);
            float gap = 8f;
            float total = 6f * bw + 5f * gap;
            float bx = r.x + (w - total) / 2f;
            float by = r.y + 72f;

            // 顺序按用户要求 —— 嘴攻 / 捅人 / 背揍 / 暗器 / 绝招；选完这一招后全部锁住。
            // 4.26.9：最后加一颗「闲置」，只能闲置的回合也有出口（对面不用干等回合超时）。
            PickBtn(bx, by, bw, CombatActionType.嘴砲, "嘴攻", !picked && canUse(CombatActionType.嘴砲));
            PickBtn(bx + (bw + gap), by, bw, CombatActionType.捅人, "捅人", !picked && canUse(CombatActionType.捅人));
            PickBtn(bx + 2f * (bw + gap), by, bw, CombatActionType.備揍, "背揍", !picked && canUse(CombatActionType.備揍));
            PickBtn(bx + 3f * (bw + gap), by, bw, CombatActionType.暗器, "暗器", !picked && canUse(CombatActionType.暗器));
            PickBtn(bx + 4f * (bw + gap), by, bw, ultimate, "绝招", !picked && canUse(ultimate));
            PickBtn(bx + 5f * (bw + gap), by, bw, CombatActionType.無動作, "闲置", !picked && (!forced || forcedAct == CombatActionType.無動作));
        }

        /// <summary>按钮与提示里用的简体名字（游戏内部枚举名是繁体）。</summary>
        internal static string Label(CombatActionType act)
        {
            return string.IsNullOrEmpty(NetBattle.LastPickName) ? NetBattle.ActionLabel(act) : NetBattle.LastPickName;
        }


        private static void PickBtn(float x, float y, float w, CombatActionType act, string label, bool usable)
        {
            var m = CombatManager.Instance;
            var cmd = m == null ? null : ArenaRuntime.PrimaryCommand(m.PlayerAction, act, m.CurrentRounds);
            if (cmd != null) label = cmd.Name;
            bool prev = GUI.enabled;
            GUI.enabled = prev && usable;
            if (UiTheme.Btn(new Rect(x, y, w, 34f), "\u2060" + label, UiTheme.Button))
            {
                NetBattle.LocalPick(act, cmd?.Move?.id ?? "");
                if (NetBattle.HasLocalPick) NetSession.Status = "已选 " + label + "，等对方出招…";
                Plugin.Log.LogInfo("[net] pick bar -> " + act);
            }
            GUI.enabled = prev;
        }
    }
}
