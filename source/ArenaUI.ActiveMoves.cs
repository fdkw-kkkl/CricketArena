using System.Linq;
using Mortal.Combat;
using UnityEngine;

namespace CricketArena
{
    public partial class ArenaOverlay
    {
        private static int _movePage;
        private static bool _alternates;
        private static void DrawActiveMoves(float vw, float vh)
        {
            if (!string.IsNullOrEmpty(ArenaRuntime.StrikeNotice))
            {
                float width = Mathf.Min(450f, vw - 40f);
                var notice = new Rect((vw - width) / 2f, vh - 116f, width, 36f);
                GUI.Box(notice, "", UiTheme.Box);
                UiTheme.LabelFit(new Rect(notice.x + 12f, notice.y + 6f, width - 24f, 24f), ArenaRuntime.StrikeNotice, UiTheme.Label);
                return;
            }
            bool online = NetSession.InBattle;
            if (online ? !NetBattle.WaitingPick || NetBattle.HasLocalPick
                       : !ArenaRuntime.ManualMode || !ArenaRuntime.ActionPanelVisible()) return;
            var manager = CombatManager.Instance;
            if (manager == null || manager.PlayerAction == null) return;
            var moves = ArenaRuntime.LearnedMoves(true).ToArray();
            if (moves.Length == 0) return;
            var originals = moves.Select(d => ArenaRuntime.MoveAction(d.activeAction, manager.PlayerAction))
                .Distinct().Where(a => ArenaRuntime.PrimaryCommand(manager.PlayerAction, a, manager.CurrentRounds)?.Move != null).ToArray();
            float y = Mathf.Max(0f, vh - (online ? 350f : 314f));
            if (originals.Length > 0)
            {
                if (UiTheme.Btn(new Rect(18f, y + 10f, 116f, 36f), _alternates ? "收起备选" : "备选指令"))
                    _alternates = !_alternates;
                if (!_alternates) return;
            }
            const int size = 3;
            int total = moves.Length + originals.Length;
            int pages = (total + size - 1) / size;
            _movePage = Mathf.Clamp(_movePage, 0, pages - 1);
            float w = Mathf.Min(780f, vw - 164f);
            float x = Mathf.Max(140f, (vw - w) / 2f);
            GUI.Box(new Rect(x, y, w, 56f), "", UiTheme.Box);
            if (pages > 1)
            {
                if (UiTheme.Btn(new Rect(x + 8f, y + 10f, 102f, 36f), "招式 " + (_movePage + 1) + "/" + pages + " ▶"))
                    _movePage = (_movePage + 1) % pages;
            }
            else GUI.Label(new Rect(x + 16f, y + 16f, 96f, 26f), "主动招式", UiTheme.Small);
            int count = Mathf.Min(size, total - size * _movePage);
            float cell = (w - 122f) / count;
            for (int i = 0; i < count; i++)
            {
                int index = _movePage * size + i;
                var rect = new Rect(x + 118f + i * cell, y + 10f, cell - 5f, 36f);
                if (index < originals.Length)
                {
                    var action = originals[index];
                    string name = "原指令 · " + manager.PlayerAction.GetActionItem(action)?.Name;
                    if (!ArenaRuntime.ActionUsable(manager.PlayerAction, action)) UiTheme.LabelFit(rect, name + "（不可用）", UiTheme.Small);
                    else if (UiTheme.Btn(rect, name)) ArenaRuntime.ChooseOriginal(manager, action);
                    continue;
                }
                var def = moves[index - originals.Length];
                bool ready = ArenaRuntime.MoveReady(manager.PlayerAction, def, manager.CurrentRounds);
                string label = def.name + " · " + ArenaData.MoveLabel(def.activeAction);
                int wait = ArenaRuntime.MoveWait(manager.PlayerAction, def, manager.CurrentRounds);
                if (def.Direct && def.extraHits.Count > 0) label += " · " + (def.extraHits.Count + 1) + "段";
                if (def.staminaCost >= 0) label += " · 气" + def.staminaCost;
                if (!ready) UiTheme.LabelFit(rect, label + (wait > 0 ? "（冷却 " + wait + "）" : "（不可用）"), UiTheme.Small);
                else if (UiTheme.Btn(rect, label, UiTheme.ButtonOn)) ArenaRuntime.ChooseLocalMove(manager, def);
            }
        }
    }
}
