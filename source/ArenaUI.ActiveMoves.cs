using System.Linq;
using Mortal.Combat;
using UnityEngine;

namespace CricketArena
{
    public partial class ArenaOverlay
    {
        private static int _movePage;
        private static bool _alternates;
        private static int _alternateRound;
        private static CombatManager _alternateManager;
        private static void DrawActiveMoves(float vw, float vh)
        {
            bool online = NetSession.InBattle;
            if (online ? !NetBattle.WaitingPick || NetBattle.HasLocalPick
                       : !ArenaRuntime.ManualMode || !ArenaRuntime.ActionPanelVisible())
            {
                _alternates = false;
                return;
            }
            var manager = CombatManager.Instance;
            if (manager == null || manager.PlayerAction == null) return;
            var moves = ArenaRuntime.LearnedMoves(true).ToArray();
            if (moves.Length == 0) { _alternates = false; return; }
            if (_alternateManager != manager || _alternateRound != manager.CurrentRounds)
            {
                _alternateManager = manager;
                _alternateRound = manager.CurrentRounds;
                _movePage = 0;
                _alternates = false;
            }
            var originals = moves.Select(d => ArenaRuntime.MoveAction(d.activeAction, manager.PlayerAction))
                .Distinct().Where(a => ArenaRuntime.PrimaryCommand(manager.PlayerAction, a, manager.CurrentRounds)?.Move != null).ToArray();
            // 原版五格始终优先。备选列表只由玩家展开，放在左侧，避开底部指令。
            if (originals.Length == 0 && !moves.Any(d => ArenaRuntime.MoveReady(manager.PlayerAction, d, manager.CurrentRounds)))
            { _alternates = false; return; }
            float y = Mathf.Max(50f, vh * 0.42f);
            if (UiTheme.Btn(new Rect(18f, y - 40f, 116f, 34f), _alternates ? "收起备选" : "备选指令"))
                _alternates = !_alternates;
            if (!_alternates) return;
            const int size = 3;
            int total = moves.Length + originals.Length;
            int pages = (total + size - 1) / size;
            _movePage = Mathf.Clamp(_movePage, 0, pages - 1);
            float w = Mathf.Min(320f, vw - 36f);
            float x = 18f;
            int count = Mathf.Min(size, total - size * _movePage);
            GUI.Box(new Rect(x, y, w, count * 42f + (pages > 1 ? 50f : 14f)), "", UiTheme.Box);
            if (pages > 1)
            {
                if (UiTheme.Btn(new Rect(x + 8f, y + 10f, 102f, 36f), "招式 " + (_movePage + 1) + "/" + pages + " ▶"))
                    _movePage = (_movePage + 1) % pages;
            }
            if (pages > 1) y += 40f;
            for (int i = 0; i < count; i++)
            {
                int index = _movePage * size + i;
                var rect = new Rect(x + 8f, y + 8f + i * 42f, w - 16f, 36f);
                if (index < originals.Length)
                {
                    var action = originals[index];
                    string name = "原指令 · " + manager.PlayerAction.GetActionItem(action)?.Name;
                    if (!ArenaRuntime.ActionUsable(manager.PlayerAction, action)) UiTheme.LabelFit(rect, name + "（不可用）", UiTheme.Small);
                    else if (UiTheme.Btn(rect, name)) { _alternates = false; ArenaRuntime.ChooseOriginal(manager, action); }
                    continue;
                }
                var def = moves[index - originals.Length];
                bool ready = ArenaRuntime.MoveReady(manager.PlayerAction, def, manager.CurrentRounds);
                string label = def.name + " · " + ArenaData.MoveLabel(def.activeAction);
                int wait = ArenaRuntime.MoveWait(manager.PlayerAction, def, manager.CurrentRounds);
                if (def.Direct && def.extraHits.Count > 0) label += " · " + (def.extraHits.Count + 1) + "段";
                if (def.staminaCost >= 0) label += " · 气" + def.staminaCost;
                if (!ready) UiTheme.LabelFit(rect, label + (wait > 0 ? "（冷却 " + wait + "）" : "（不可用）"), UiTheme.Small);
                else if (UiTheme.Btn(rect, label, UiTheme.ButtonOn)) { _alternates = false; ArenaRuntime.ChooseLocalMove(manager, def); }
            }
        }
    }
}
