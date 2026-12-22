using System;
using System.Collections.Generic;
using System.Text;

namespace CricketArena
{
    public static partial class ArenaData
    {
        // 只遍历参战配置可达的作品。循环授招只处理一次，缺少定义不能当成空包。
        internal static bool TryBattleContent(IEnumerable<FighterBuild> fighters, out uint hash, out string reason)
        {
            hash = 0;
            reason = "";
            var visited = new SortedDictionary<string, string>(StringComparer.Ordinal);
            var queue = new Queue<string>();
            void Add(string id)
            {
                if (!string.IsNullOrEmpty(id) && id.StartsWith("@", StringComparison.Ordinal)) queue.Enqueue(id.Trim());
            }
            void AddKeys(IEnumerable<string> ids)
            {
                if (ids != null) foreach (var id in ids) Add(id);
            }
            void Grant(string id)
            {
                if (!string.IsNullOrWhiteSpace(id)) Add(CustomSkillKey(SkillRuleCore.NormalizeSkillId(id)));
            }
            void Steps(CustomStep[] steps)
            {
                if (steps == null) return;
                foreach (var step in steps)
                {
                    if (step == null) continue;
                    if (step.op == "trigger") Grant(step.key);
                    else Add(step.key);
                }
            }
            foreach (var build in fighters)
            {
                if (build == null) continue;
                foreach (var book in build.Books) if (book.Value > 0) Add(book.Key);
                foreach (var skill in build.Talents)
                    if (skill.Value > 0 && !build.DisabledTalents.Contains(skill.Key)) Add(skill.Key);
                foreach (var equip in build.Equips) if (equip.Value > 0) Add(equip.Key);
                AddKeys(build.Specials);
                AddKeys(build.Supports);
            }
            while (queue.Count != 0)
            {
                string key = queue.Dequeue();
                if (visited.ContainsKey(key)) continue;
                var text = new StringBuilder();
                CustomBookDef book = null;
                CustomSpecialDef effect = null;
                if (IsCustomBook(key)) book = GetCustomBook(key);
                else if (IsCustomSkill(key)) book = GetCustomSkill(key);
                else if (IsCustomEquip(key)) book = GetCustomEquip(key);
                else if (IsCustomSupport(key)) effect = GetCustomSupport(key);
                else effect = GetCustomSpecial(key);
                if (book != null)
                {
                    WriteBook(text, book);
                    AddKeys(book.atMaxSpecials);
                    AddKeys(book.atMaxTalents);
                    if (book.atLevelTalents != null)
                        foreach (var list in book.atLevelTalents.Values) AddKeys(list);
                    if (book is CustomSkillDef skill)
                    {
                        AddKeys(skill.onLearnSpecials);
                        Steps(skill.rules);
                    }
                }
                else if (effect != null)
                {
                    WriteSpecial(text, effect);
                    Grant(effect.command?.move);
                    AddKeys(effect.baseEffects);
                    Steps(effect.steps);
                }
                else
                {
                    reason = "出战配置缺少自制内容 " + key + "，请同步所用作品后再开战";
                    return false;
                }
                visited.Add(key, text.ToString());
            }
            var canonical = new StringBuilder();
            foreach (var item in visited)
                canonical.Append(item.Key.Length).Append(':').Append(item.Key).Append(item.Value.Length).Append(':').Append(item.Value);
            if (visited.Count > 0) hash = FingerprintText(canonical.ToString());
            return true;
        }
    }

    internal static partial class NetSession
    {
        private static uint _battleContent;
        private static IEnumerable<FighterBuild> Roster(string peerLine)
        {
            if (ArenaRuntime.ChainMode)
            {
                foreach (var build in ArenaRuntime.ChainLeft) yield return build;
                foreach (string line in NetBattle.PeerQueue) yield return ArenaData.BuildFromLine(line);
            }
            else
            {
                yield return ArenaRuntime.LeftBuild;
                yield return ArenaData.BuildFromLine(peerLine ?? PeerFighter);
            }
        }

        private static bool CustomReadyForStart(out string reason, bool capture = false, string peerLine = null)
        {
            if (!ArenaData.TryBattleContent(Roster(peerLine), out var hash, out reason)) return false;
            if (capture) _battleContent = hash;
            if (_battleContent == hash) return true;
            reason = "出战角色使用的自制内容不一致，请同步所用作品后重新请求";
            return false;
        }
    }
}
