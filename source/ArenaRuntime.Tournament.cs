using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Mortal.Combat;
using Mortal.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CricketArena
{
    public static partial class ArenaRuntime
    {
        public static void PrepareTournamentSetup(int size)
        {
            Bracket = null;
            TMatchSeries = false;
            TournamentSetupError = "";
            TMatchStarted = false;
            TMatchLeftWins = TMatchRightWins = 0;
            TPending = false;
            TChampion = null;
            var old = new List<CharacterInfo>(TournamentSetup);
            TournamentSize = size;
            var pool = new List<CharacterInfo>();
            foreach (var c in ArenaData.Characters)
                if (c.VariantIndex == 0 && !c.IsPlayerAsset && !old.Contains(c)) pool.Add(c);
            ShuffleCharacters(pool);
            TournamentSetup = new List<CharacterInfo>();
            int pi = 0;
            for (int i = 0; i < size; i++)
            {
                if (i < old.Count && old[i] != null) TournamentSetup.Add(old[i]);
                else if (pi < pool.Count) TournamentSetup.Add(pool[pi++]);
            }
            // 锦标赛不允许赵活参赛：把上次留下的赵活换掉
            for (int i = 0; i < TournamentSetup.Count; i++)
            {
                if (TournamentSetup[i] != null && TournamentSetup[i].Key != ArenaData.PlayerKey) continue;
                var alt = ArenaData.Characters.FirstOrDefault(c => c.Key != ArenaData.PlayerKey
                    && !c.IsPlayerAsset && !TournamentSetup.Contains(c));
                if (alt != null) TournamentSetup[i] = alt;
            }
            if (TournamentSetupBuilds == null) TournamentSetupBuilds = new List<FighterBuild>();
            while (TournamentSetupBuilds.Count < size) TournamentSetupBuilds.Add(null);
            while (TournamentSetupBuilds.Count > size) TournamentSetupBuilds.RemoveAt(TournamentSetupBuilds.Count - 1);
            for (int i = 0; i < TournamentSetupBuilds.Count; i++)
                if (TournamentSetupBuilds[i] != null && TournamentSetupBuilds[i].CharId == ArenaData.PlayerKey)
                    TournamentSetupBuilds[i] = null;

            if (TournamentSetupTeams == null) TournamentSetupTeams = new List<List<FighterBuild>>();
            while (TournamentSetupTeams.Count < size) TournamentSetupTeams.Add(new List<FighterBuild>());
            while (TournamentSetupTeams.Count > size) TournamentSetupTeams.RemoveAt(TournamentSetupTeams.Count - 1);
            if (TournamentSetupTeamNames == null) TournamentSetupTeamNames = new List<string>();
            while (TournamentSetupTeamNames.Count < size) TournamentSetupTeamNames.Add("");
            while (TournamentSetupTeamNames.Count > size) TournamentSetupTeamNames.RemoveAt(TournamentSetupTeamNames.Count - 1);
            if (SquadMode) FillTeamsRandom();
        }

        private static void ShuffleCharacters(List<CharacterInfo> pool)
        {
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                var t = pool[i]; pool[i] = pool[j]; pool[j] = t;
            }
        }

        /// <summary>把每支小队补满到 SquadSize 人（用不重复的角色随机填充，保留已有成员）。</summary>
        public static void FillTeamsRandom()
        {
            if (TournamentSetupTeams == null) return;
            while (TournamentSetupTeams.Count < TournamentSize) TournamentSetupTeams.Add(new List<FighterBuild>());
            var used = new HashSet<string>();
            foreach (var team in TournamentSetupTeams)
            {
                if (team == null) continue;
                team.RemoveAll(x => x == null);
                // 锦标赛不允许赵活参赛
                team.RemoveAll(x => x != null && x.CharId == ArenaData.PlayerKey);
                if (team.Count > SquadSize) team.RemoveRange(SquadSize, team.Count - SquadSize);
                foreach (var b in team) used.Add(b.CharId);
            }
            var pool = new List<CharacterInfo>();
            foreach (var c in ArenaData.Characters)
                if (c.VariantIndex == 0 && !c.IsPlayerAsset && !used.Contains(c.Key)) pool.Add(c);
            ShuffleCharacters(pool);
            int pi = 0;
            foreach (var team in TournamentSetupTeams)
            {
                if (team == null) continue;
                while (team.Count < SquadSize && pi < pool.Count)
                    team.Add(ArenaData.NewBuild(pool[pi++].Key));
            }
            // 4.23.49：队伍补齐后把「单人位」的角色同步成队伍首名成员，抽签列表才不会把角色名和队伍错开。
            SyncSquadLeads();
        }

        /// <summary>4.23.44：把每支小队的出场顺序随机打乱（队员不变，只换先后；第 1 位就是首发）。</summary>
        public static void ShuffleSquadOrder()
        {
            if (TournamentSetupTeams == null || TournamentSetupTeams.Count == 0)
            {
                ConfigStatus = "队内随机排列：还没有小队";
                return;
            }
            int shuffled = 0;
            foreach (var team in TournamentSetupTeams)
            {
                if (team == null) continue;
                team.RemoveAll(x => x == null);
                if (team.Count < 2) continue;
                for (int i = team.Count - 1; i > 0; i--)
                {
                    int j = UnityEngine.Random.Range(0, i + 1);
                    var t = team[i]; team[i] = team[j]; team[j] = t;
                }
                shuffled++;
            }
            if (shuffled == 0)
            {
                ConfigStatus = "队内随机排列：每队至少要有 2 个人";
                return;
            }
            SyncSquadLeads();
            ConfigStatus = "队内出场顺序已随机打乱（" + shuffled + " 队）";
            Plugin.Log.LogInfo("[tour] squad order shuffled teams=" + shuffled);
        }

        public static void SetSquadSize(int size)
        {
            TournamentSetupError = "";
            SquadSize = Mathf.Clamp(size, 1, 5);
            if (TournamentSetupTeams == null) TournamentSetupTeams = new List<List<FighterBuild>>();
            while (TournamentSetupTeams.Count < TournamentSize) TournamentSetupTeams.Add(new List<FighterBuild>());
            while (TournamentSetupTeams.Count > TournamentSize) TournamentSetupTeams.RemoveAt(TournamentSetupTeams.Count - 1);
            if (TournamentSetupTeamNames == null) TournamentSetupTeamNames = new List<string>();
            while (TournamentSetupTeamNames.Count < TournamentSize) TournamentSetupTeamNames.Add("");
            while (TournamentSetupTeamNames.Count > TournamentSize) TournamentSetupTeamNames.RemoveAt(TournamentSetupTeamNames.Count - 1);
            if (SquadMode) FillTeamsRandom();
            Plugin.Log.LogInfo("[tour] squad size=" + SquadSize);
        }

        public static string TeamCustomName(int index)
        {
            if (TournamentSetupTeamNames == null || index < 0 || index >= TournamentSetupTeamNames.Count) return "";
            return TournamentSetupTeamNames[index] ?? "";
        }

        public static void SetTeamCustomName(int index, string name)
        {
            if (TournamentSetupTeamNames == null) TournamentSetupTeamNames = new List<string>();
            while (TournamentSetupTeamNames.Count <= index) TournamentSetupTeamNames.Add("");
            if (index >= 0 && index < TournamentSetupTeamNames.Count)
                TournamentSetupTeamNames[index] = string.IsNullOrWhiteSpace(name) ? "" : name.Trim();
        }

        public static void SetTournamentFormat(TournamentFormat format)
        {
            TournamentSetupError = "";
            TournamentFormat = format;
            Plugin.Log.LogInfo("[tour] format=" + format);
        }

        public static void RandomizeTournamentSetup()
        {
            var old = new List<CharacterInfo>();
            TournamentSetup = old;
            TournamentSetupBuilds.Clear();
            TournamentSetupTeams = new List<List<FighterBuild>>();
            PrepareTournamentSetup(TournamentSize);
        }

        public static string TournamentSetupError = "";
        public static void StartConfiguredTournament()
        {
            TournamentSetupError = "";
            if (NetSession.Live || TournamentActive)
            {
                ConfigStatus = TournamentSetupError = "请先结束当前联机或锦标赛";
                return;
            }
            if (SquadMode) FillTeamsRandom();
            if (!SquadMode && TournamentSetup.Count < TournamentSize)
            {
                ConfigStatus = TournamentSetupError = "还没选满 " + TournamentSize + " 位参赛者（当前 " + TournamentSetup.Count + " 位）";
                return;
            }
            var teams = BuildTeams(true);
            int shortTeam = teams.FindIndex(team => team.Members.Count != SquadSize);
            if (shortTeam >= 0)
            {
                ConfigStatus = TournamentSetupError = "第 " + (shortTeam + 1) + " 队人数不足，请补齐 " + SquadSize + " 人或降低每队人数";
                return;
            }
            ClearRewardInfo();
            ResetRewardPoolGiven();
            Bracket = new TournamentEngine
            {
                Format = TournamentFormat,
                Size = TournamentSize,
                SquadSize = SquadSize,
                Teams = teams
            };
            Bracket.Start();
            if (Bracket.Current == null)
            {
                ConfigStatus = TournamentSetupError = Bracket.LastWarning;
                Bracket = null;
                return;
            }
            // 独立连战的队首及旧比分不得带入锦标赛。
            ChainMode = ChainActive = SquadPreview = TMatchSeries = false;
            TPaused = false;
            _tourIdleSince = 0f;
            TChampion = null;
            TournamentActive = true;
            TPending = false;
            TMatchStarted = false;
            TMatchLeftWins = TMatchRightWins = 0;
            TMatchBuildId = -1;
            LeftWins = RightWins = 0;
            SeriesPending = false;
            SeriesOver = false;
            Plugin.Log.LogInfo("[tour] start format=" + TournamentFormat + " size=" + TournamentSize
                + " squad=" + SquadSize + " teams=" + teams.Count + " matches=" + Bracket.Matches.Count);
            BeginTournamentMatch();
        }

        /// <summary>按当前设置组装队伍；allowFill=false 用于对阵图预览（不随机补人、不丢空队）。</summary>
        public static List<ArenaTeam> BuildTeams(bool allowFill)
        {
            var teams = new List<ArenaTeam>();
            for (int i = 0; i < TournamentSize; i++)
            {
                var team = new ArenaTeam { Seed = i };
                if (SquadMode)
                {
                    if (i < TournamentSetupTeams.Count && TournamentSetupTeams[i] != null)
                        foreach (var b in TournamentSetupTeams[i])
                            if (b != null && b.CharId != ArenaData.PlayerKey) team.Members.Add(b.Clone());
                    if (allowFill)
                    {
                        int guard = 0;
                        while (team.Members.Count < SquadSize && guard++ < 64)
                        {
                            var c = PickUnusedCharacter(team.Members, teams);
                            if (c == null) break;
                            team.Members.Add(ArenaData.NewBuild(c.Key));
                        }
                    }
                }
                else
                {
                    FighterBuild b = (i < TournamentSetupBuilds.Count) ? TournamentSetupBuilds[i] : null;
                    if (b != null && b.CharId == ArenaData.PlayerKey) b = null;
                    // 4.23.64：自定义配置必须和这一格选中的角色一致，否则会「显示 A、实际打 B」。
                    if (b != null && i < TournamentSetup.Count && TournamentSetup[i] != null
                        && TournamentSetup[i].Key != b.CharId)
                    {
                        Plugin.Log.LogWarning("[tour] slot " + (i + 1) + " build=" + b.CharId + " char=" + TournamentSetup[i].Key + "，改用角色默认配置");
                        b = null;
                    }
                    if (b == null && i < TournamentSetup.Count && TournamentSetup[i] != null
                        && TournamentSetup[i].Key != ArenaData.PlayerKey)
                        b = ArenaData.NewBuild(TournamentSetup[i].Key);
                    if (b == null && allowFill)
                    {
                        var alt = PickUnusedCharacter(new List<FighterBuild>(), teams);
                        // 4.23.95：候选人用尽时以前退回 DefaultLeftId()，而它取的是排在名单最前面的角色 ——
                        // 只要赵活排第一，主角就被「补」进 AI 队伍（锦标赛本来就不许赵活参赛）。
                        if (alt == null) alt = AnyNonPlayerCharacter();
                        if (alt != null) b = ArenaData.NewBuild(alt.Key);
                        else Plugin.Log.LogWarning("[tour] slot " + (i + 1) + " 补不出人：角色都用完了（也不会补赵活）");
                    }
                    if (b != null) team.Members.Add(b.Clone());
                }
                team.Name = TeamDisplayName(i, team);
                teams.Add(team);
            }
            // 4.23.95：兜底 —— 任何路径（手选 / 抽签 / 补人 / 旧配置）都不许赵活进锦标赛。
            for (int t = 0; t < teams.Count; t++)
            {
                int cut = teams[t].Members.RemoveAll(x => x != null && x.CharId == ArenaData.PlayerKey);
                if (cut > 0)
                    Plugin.Log.LogWarning("[tour] team " + (t + 1) + " 里混进了主角，已剔除 " + cut
                        + " 个（锦标赛不允许赵活参赛）");
            }
            return teams;
        }

        /// <summary>配置指纹：用于判断对阵图预览是否需要重建。</summary>
        public static string TeamSignature()
        {
            var sb = new System.Text.StringBuilder(64);
            sb.Append(TournamentFormat).Append('|').Append(TournamentSize).Append('|').Append(SquadSize).Append('|');
            if (SquadMode)
            {
                for (int i = 0; i < TournamentSetupTeams.Count; i++)
                {
                    var t = TournamentSetupTeams[i];
                    if (t == null) { sb.Append("-;"); continue; }
                    foreach (var b in t)
                        if (b != null) sb.Append(b.CharId).Append(',');
                    // 4.23.94：队名也进指纹，否则改名后对阵图预览仍命中旧对象、显示旧队名。
                    sb.Append('#').Append(TeamCustomName(i) ?? "").Append(';');
                }
            }
            else
            {
                for (int i = 0; i < TournamentSize; i++)
                {
                    var b = i < TournamentSetupBuilds.Count ? TournamentSetupBuilds[i] : null;
                    var c = i < TournamentSetup.Count ? TournamentSetup[i] : null;
                    sb.Append(c?.Key).Append(':').Append(b?.CharId).Append(':').Append(b?.DisplayName).Append(';');
                }
            }
            return sb.ToString();
        }

        private static CharacterInfo PickUnusedCharacter(List<FighterBuild> own, List<ArenaTeam> built)
        {
            var used = new HashSet<string>();
            foreach (var b in own) if (b != null) used.Add(b.CharId);
            foreach (var t in built)
                foreach (var b in t.Members) if (b != null) used.Add(b.CharId);
            // 4.23.19：自动补人不能把主角（赵活）塞进 AI 队伍 —— 候选耗尽时以前会把玩家本尊补进去，
            // 既出戏，又会打乱左侧「玩家本尊」的立绘/排序分支。
            foreach (var c in ArenaData.Characters)
            {
                if (c.VariantIndex != 0 || used.Contains(c.Key)) continue;
                if (c.IsPlayerAsset || c.Key == ArenaData.PlayerKey) continue;
                return c;
            }
            return null;
        }

        /// <summary>4.23.95：补人兜底用的角色 —— 只认非主角、非玩家资产的人，绝不返回赵活。</summary>
        private static CharacterInfo AnyNonPlayerCharacter()
        {
            if (ArenaData.Characters == null) return null;
            foreach (var c in ArenaData.Characters)
            {
                if (c == null || c.IsPlayerAsset || c.Key == ArenaData.PlayerKey) continue;
                if (c.VariantIndex == 0) return c;
            }
            foreach (var c in ArenaData.Characters)
                if (c != null && !c.IsPlayerAsset && c.Key != ArenaData.PlayerKey) return c;
            return null;
        }

        /// <summary>4.23.95：这支队伍在本届赛事里还有没有要打的比赛。
        /// 出局 / 赛事已经结束 → false，赛后奖励就不发给它了（发了也没有下一场能用）。</summary>
        public static bool TeamHasNextMatch(TournamentEngine e, int team)
        {
            return e != null && e.HasPendingMatch(team);
        }

        private static string TeamDisplayName(int index, ArenaTeam team)
        {
            if (SquadMode)
            {
                var custom = TeamCustomName(index);
                if (!string.IsNullOrWhiteSpace(custom)) return custom;
                return "第 " + (index + 1) + " 队";
            }
            var lead = team.Lead;
            if (lead != null && !string.IsNullOrEmpty(lead.DisplayName)) return lead.DisplayName;
            if (lead != null) return ArenaData.BaseNameOf(lead.CharId);
            return "第 " + (index + 1) + " 队";
        }

        public static void StartTournament()
        {
            PrepareTournamentSetup(8);
            if (SquadMode) FillTeamsRandom();
            StartConfiguredTournament();
        }

        /// <summary>4.23.76：一场开始时把这个人物身上的词条 / 助战数写进日志，
        /// 方便核对赛后奖励有没有真的带进战斗。</summary>
        private static string BuildBrief(FighterBuild b)
        {
            if (b == null) return "-";
            return ArenaData.BaseNameOf(b.CharId)
                + " 词条" + (b.Specials != null ? b.Specials.Count : 0)
                + "/助战" + (b.Supports != null ? b.Supports.Count : 0);
        }

        private static void BeginTournamentMatch()
        {
            var e = Bracket;
            var match = e != null ? e.Current : null;
            if (match == null)
            {
                if (e != null && e.Finished && string.IsNullOrEmpty(TChampion))
                    TChampion = e.TeamName(e.Champion);
                TournamentActive = false;
                TPending = false;
                SquadMatchActive = false;
                return;
            }
            var ta = (match.A >= 0 && match.A < e.Teams.Count) ? e.Teams[match.A] : null;
            var tb = (match.B >= 0 && match.B < e.Teams.Count) ? e.Teams[match.B] : null;
            if (ta == null || tb == null || ta.Members.Count == 0 || tb.Members.Count == 0)
            {
                // 数据异常：不要用错误的对阵继续打，直接中止本届赛事。
                Plugin.Log.LogWarning("[tour] bad match " + match.Id + " — 中止锦标赛");
                TournamentActive = false;
                TPending = false;
                SquadMatchActive = false;
                return;
            }


            // 4.29.1：决赛三局两胜打到一半时，比分不能被「重新装这一场」清零 ——
            // 以前只靠 TMatchStarted 记比分，配置界面一清它就从 0:0 重来。
            TPaused = false;
            ChainActive = ChainMode = false;
            TMatchSeries = TournamentBoTarget() > 1;
            SquadMatchActive = e.SquadSize > 1;
            if (SquadMatchActive)
            {
                ChainLeft = ta.Members.FindAll(x => x != null).ConvertAll(x => x.Clone());
                ChainRight = tb.Members.FindAll(x => x != null).ConvertAll(x => x.Clone());
                // 4.23.75：三局两胜重打同一场时不能把比分清零（TMatchStarted 仍是 true）。
                if (!TMatchSeries) TMatchLeftWins = TMatchRightWins = 0;
                TMatchStarted = true;
                // 小队对战前先进配置界面：让玩家看阵容、换背景/音乐，点「开战」才开打
                SquadMatchActive = true;
                SquadPreview = true;
                SquadMatchTeamA = match.A;
                SquadMatchTeamB = match.B;
                // 清掉上一场连战残留的自动开场标记，确保停在配置界面
                _rematchPending = false;
                SkipConfigNext = false;
                _squadViewL = 0;
                _squadViewR = 0;
                LeftBuild = ChainLeft.Count > 0 ? ChainLeft[0] : null;
                RightBuild = ChainRight.Count > 0 ? ChainRight[0] : null;
                Plugin.Log.LogInfo("[tour] squad preview " + e.TeamName(match.A) + "(" + ChainLeft.Count + ") vs "
                    + e.TeamName(match.B) + "(" + ChainRight.Count + ")"
                    + " ｜L0=" + BuildBrief(LeftBuild) + " ｜R0=" + BuildBrief(RightBuild));
            }
            else
            {
                // 4.29.32：TMatchStarted 必须放在 if 外面 —— 决赛三局两胜时上面已经把 TMatchSeries 置 true，
                // 以前它永远置不上，结果每一局都不进对阵表，3 秒后重开同一场、冠军永远结算不出来。
                if (!TMatchSeries) TMatchLeftWins = TMatchRightWins = 0;
                TMatchStarted = true;
                LeftBuild = ta.Lead != null ? ta.Lead.Clone() : null;
                RightBuild = tb.Lead != null ? tb.Lead.Clone() : null;
                Plugin.Log.LogInfo("[tour] match " + e.TeamName(match.A) + " vs " + e.TeamName(match.B)
                    + " " + e.RoundLabel + " ｜L=" + BuildBrief(LeftBuild) + " ｜R=" + BuildBrief(RightBuild));
            }
            // 4.23.76：记下这一场的 LeftBuild / RightBuild 属于哪一场。SyncMatchBuilds 用它判断
            // 「继续锦标赛」时手里那份配置还是不是本场的 —— 上一场的旧配置写回下一场会把赛后奖励抹掉。
            TMatchBuildId = match.Id;
            // 每一场都先停在配置界面：可以换人、调数值、加天赋 / 词条 / 助战，点「开战」才开打。
            // （之前单人赛是自动连打，打完立刻下一场，玩家没机会调整。）
            _autoStart = false;
            _startRequested = false;
            SkipConfigNext = false;
            _rematchPending = false;
            _battlePrepared = false;
            try { ArenaOverlay.MarkPreviewDirty(); } catch { }
            SetCharactersVisible(false);
            SceneVeil = true;
            VeilUntil = Time.realtimeSinceStartup + 3f;
            ReloadCombat();
        }

        /// <summary>把一场锦标赛的结果写回对阵表；结束时产冠军，否则 8 秒后打下一场。</summary>
        private static void ReportTournamentResult(int winnerTeam)
        {
            var e = Bracket;
            if (e == null) return;
            // 4.23.46：先记下这一场的败方（Report 之后 Current 就变成下一场了），安慰奖要用。
            var played = e.Current;
            if (played == null || played.Id != TMatchBuildId || (winnerTeam != played.A && winnerTeam != played.B))
            {
                Plugin.Log.LogWarning("[tour] 忽略不属于本场对阵的结算");
                return;
            }
            int loserTeam = winnerTeam == played.A ? played.B : played.A;
            // 4.23.86：结算窗口要写「这一场谁对谁、第几轮」，标题也得在 Report 之前抓。
            string playedLabel = e.TeamName(played.A) + " vs " + e.TeamName(played.B);
            if (!string.IsNullOrEmpty(e.RoundLabel)) playedLabel += " · " + e.RoundLabel;
            e.Report(winnerTeam, TMatchLeftWins, TMatchRightWins);
            TMatchStarted = false;
            TMatchSeries = false;
            TMatchLeftWins = TMatchRightWins = 0;
            // 4.23.76：这一场已经写进对阵表，LeftBuild / RightBuild 不再属于任何待打的场次。
            TMatchBuildId = -1;
            SquadMatchActive = false;
            SquadPreview = false;
            SquadMatchTeamA = -1;
            SquadMatchTeamB = -1;
            // 4.23.76：奖励要在 e.Finished 判断之前发 —— 以前决赛（最后一场）在这里直接 return，
            // 冠军那一场的赛后奖励永远发不出去，看起来就像「某些赛制没有奖励」。
            BuildRewards(winnerTeam, loserTeam, playedLabel);
            if (RotateLead && e.SquadSize > 1)
            {
                RotateNextLead(e, winnerTeam);
                RotateNextLead(e, loserTeam);
            }
            if (e.Finished)
            {
                TChampion = e.TeamName(e.Champion);
                TournamentActive = false;
                TPending = false;
                WriteChampionHonor();
                Plugin.Log.LogInfo("[tour] champion=" + TChampion + " format=" + e.Format);
                return;
            }
            TPending = true;
            TDeadline = Time.realtimeSinceStartup + 8f;
        }

        private static void RotateNextLead(TournamentEngine e, int index)
        {
            if (!TeamHasNextMatch(e, index)) return;
            var members = e.Teams[index].Members;
            if (members.Count < 2) return;
            var first = members[0];
            members.RemoveAt(0);
            members.Add(first);
        }

        private static void FinishSquadMatch(bool leftWon)
        {
            var e = Bracket;
            int winnerTeam = -1;
            if (e != null && e.Current != null)
                winnerTeam = leftWon ? e.Current.A : e.Current.B;
            // 4.23.86：先把这一场真正上场的顺序写回队伍，再清队列 —— 否则赛后奖励会发给
            // 「名单里的人」，刚才真打的那几个反而拿不到（中途换过人时最容易撞上）。
            PersistSquadOrder();
            SquadMatchActive = false;
            ChainLeft.Clear();
            ChainRight.Clear();
            if (winnerTeam >= 0) ReportTournamentResult(winnerTeam);
        }

        /// <summary>
        /// 4.23.75：小队赛的「决赛三局两胜」。
        /// 以前小队赛打完直接 FinishSquadMatch 上报对阵表，三局两胜的判定只写在单挑分支里，
        /// 所以小队模式下这个开关从没生效过。现在一场小队赛打完先记一分，没到 2 分就重打同一场。
        /// 返回 true 表示已经安排了重打（调用方不要再上报对阵表）。
        /// </summary>
        private static bool TrySquadBo3(bool leftWon)
        {
            if (!SquadMatchActive) return false;
            var e = Bracket;
            if (e == null || e.Current == null) return false;
            int tbo = TournamentBoTarget();
            if (tbo <= 1) return false;
            if (leftWon) TMatchLeftWins++; else TMatchRightWins++;
            // 4.29.1：这一场还没分出胜负 → 比分要留住，重新装下一局时不能清零。
            TMatchSeries = true;
            int tneed = tbo / 2 + 1;
            if (TMatchLeftWins >= tneed || TMatchRightWins >= tneed) { TMatchSeries = false; return false; }
            ChainActive = false;
            // 4.23.86：三局两胜重打时也要保住上场顺序（下一局照刚才的阵容继续）。
            PersistSquadOrder();
            ChainLeft.Clear();
            ChainRight.Clear();
            SquadMatchActive = false;
            SquadPreview = false;
            SquadMatchTeamA = -1;
            SquadMatchTeamB = -1;
            TMatchStarted = true;
            TPending = true;
            TDeadline = Time.realtimeSinceStartup + 6f;
            ConfigStatus = "\u2060决赛三局两胜：目前 " + TMatchLeftWins + " : " + TMatchRightWins + "，接着打下一局";
            Plugin.Log.LogInfo("[tour] squad bo" + tbo + " " + TMatchLeftWins + ":" + TMatchRightWins
                + " — 重开本场 " + e.TeamName(e.Current.A) + " vs " + e.TeamName(e.Current.B));
            return true;
        }

        public static void CancelTournament()
        {
            TournamentActive = false;
            TPending = false;
            TChampion = null;
            TPaused = false;
            Bracket = null;
            TMatchSeries = false;
            SquadMatchActive = false;
            SquadPreview = false;
            SquadMatchTeamA = -1;
            SquadMatchTeamB = -1;
            TournamentSetup.Clear();
            TournamentSetupBuilds.Clear();
            TournamentSetupTeams.Clear();
            TMatchStarted = false;
            TMatchLeftWins = TMatchRightWins = 0;
            TMatchBuildId = -1;
            // 4.23.46：取消赛事时一并清掉未领的奖励
            CloseReward();
            // 4.23.86：这一场的奖励记录也一起清掉，下一届结算窗口不挂旧奖励。
            ClearRewardInfo();
            // 4.23.90：赛事取消，奖池去重记录同样重置。
            ResetRewardPoolGiven();
            // 4.29.32：自定义队名一并清空 —— 以前取消后再配赛事，槽位里还挂着上一届的队名。
            for (int i = 0; i < TournamentSetupTeamNames.Count; i++) TournamentSetupTeamNames[i] = "";
        }

        public static void ExitTournament()
        {
            TournamentActive = false;
            TPending = false;
            TChampion = null;
            TMatchStarted = false;
            TMatchSeries = false;
            SquadMatchActive = false;
            _autoStart = false;
            _startRequested = false;
            _leaveRequested = true;
            SceneVeil = false;
            SetTimeScale(1f);
            CancelTournament();
            LeaveArena();
        }

        public static bool TPaused;
        public static int SecondsToNext => Mathf.Max(0, Mathf.CeilToInt(TDeadline - Time.realtimeSinceStartup));

        public static void AdvanceTournamentNow()
        {
            if (!TournamentActive || !TPending || RewardPending || Phase != ArenaPhase.Finished) return;
            TPaused = false;
            TDeadline = 0f;
        }

        public static void ContinueTournamentIfDue(bool readingReport = false)
        {
            if (!TournamentActive || !TPending) return;
            if (TPaused || readingReport || RewardPending)
            {
                TDeadline += Time.unscaledDeltaTime;
                return;
            }
            // 玩家正在配置界面里换人 / 加词条 / 换助战时不要抢场：
            // 等他按「继续锦标赛」（或打完自己那一场）再续上，否则编辑会被强制中断。
            if (Phase == ArenaPhase.Configuring) return;
            if (Time.realtimeSinceStartup < TDeadline) return;
            TPending = false;
            BeginTournamentMatch();
        }

        /// <summary>把当前左右配置写进对阵表里的这一场（锦标赛中途换人/改词条后再续赛用）。</summary>
        private static void SyncMatchBuilds(TournamentEngine e, BracketMatch m)
        {
            if (e == null || m == null) return;
            // 4.23.76：左右配置还停着上一场的克隆时不能往这一场写 —— 那份克隆里没有刚发的赛后奖励，
            // 写回去等于把奖励抹掉（玩家点「继续锦标赛」就会中招，小队赛同样）。
            if (m.Id != TMatchBuildId)
            {
                Plugin.Log.LogInfo("[tour] 跳过旧配置回写：本场 #" + m.Id + "，左右配置还属于 #" + TMatchBuildId);
                return;
            }
            try
            {
                if (m.A >= 0 && m.A < e.Teams.Count && LeftBuild != null)
                {
                    var ta = e.Teams[m.A];
                    if (ta.Members.Count > 0) ta.Members[0] = LeftBuild.Clone();
                    else ta.Members.Add(LeftBuild.Clone());
                    ta.Name = TeamDisplayName(m.A, ta);
                }
                if (m.B >= 0 && m.B < e.Teams.Count && RightBuild != null)
                {
                    var tb = e.Teams[m.B];
                    if (tb.Members.Count > 0) tb.Members[0] = RightBuild.Clone();
                    else tb.Members.Add(RightBuild.Clone());
                    tb.Name = TeamDisplayName(m.B, tb);
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning("[tour] sync builds failed: " + ex.Message);
            }
        }

        /// <summary>
        /// 锦标赛中途改了配置后继续赛事：把当前左右配置写进这一场再立刻开打。
        /// 比「等 8 秒定时器」可靠 —— 配置界面打开时定时器是被暂停的。
        /// </summary>
        public static void ResumeTournamentWithCurrentBuilds()
        {
            if (!TournamentActive) { ConfigStatus = "当前没有进行中的锦标赛"; return; }
            var e = Bracket;
            var m = e != null ? e.Current : null;
            if (m == null) { ConfigStatus = "对阵表已结束"; return; }
            if (e.SquadSize == 1) SyncMatchBuilds(e, m);
            TPending = false;
            // 4.29.1：三局两胜打到一半时不能清 TMatchStarted，否则比分在 BeginTournamentMatch
            // 里被清零，同一对队伍从 0:0 一直重来（看起来就是卡在这一场打不完）。
            if (!TMatchSeries) TMatchStarted = false;
            _battlePrepared = false;
            _autoStart = false;
            _startRequested = false;
            Phase = ArenaPhase.Finished;
            Plugin.Log.LogInfo("[tour] resume with current builds: " + e.TeamName(m.A) + " vs " + e.TeamName(m.B));
            BeginTournamentMatch();
        }

        /// <summary>
        /// 赛事卡住的兜底：既没有待打比赛、也没有已开打的比赛，还在结果界面停着
        /// （例如中途自己打了一场，结果没被记入对阵表）→ 6 秒后自动续上下一场。
        /// 4.29.1：另外补一条「多局制停在配置界面」的兜底 —— 那种状态下 TMatchStarted
        /// 一直是 true，旧判据永远不介入，玩家不点「开战」赛事就死在同一对队伍上。
        /// </summary>
        private static float _tourIdleSince;
        public static void TickTournamentWatchdog()
        {
            if (!TournamentActive) { _tourIdleSince = 0f; return; }
            if (TPending) { _tourIdleSince = 0f; return; }
            var e = Bracket;
            bool hasMatch = e != null && e.Current != null;
            // 多局制打到一半（已经有一方拿到分）：配置界面停太久就自动接着打这一局。
            bool seriesMid = hasMatch && (TMatchSeries || TMatchStarted)
                && (TMatchLeftWins > 0 || TMatchRightWins > 0);
            if (Phase == ArenaPhase.Configuring)
            {
                if (!seriesMid) { _tourIdleSince = 0f; return; }
                if (_tourIdleSince <= 0f) { _tourIdleSince = Time.realtimeSinceStartup; return; }
                if (Time.realtimeSinceStartup - _tourIdleSince < 30f) return;
                _tourIdleSince = 0f;
                Plugin.Log.LogWarning("[tour] 决赛三局两胜停在配置界面 30 秒没开打（目前 "
                    + TMatchLeftWins + ":" + TMatchRightWins + "），自动接着打这一局");
                StartCurrentGame();
                return;
            }
            if (Phase != ArenaPhase.Finished) { _tourIdleSince = 0f; return; }
            if (TMatchStarted || SquadMatchActive) { _tourIdleSince = 0f; return; }
            if (_tourIdleSince <= 0f) { _tourIdleSince = Time.realtimeSinceStartup; return; }
            if (Time.realtimeSinceStartup - _tourIdleSince < 6f) return;
            _tourIdleSince = 0f;
            TPending = true;
            TDeadline = Time.realtimeSinceStartup + 1f;
            Plugin.Log.LogWarning("[tour] 检测到赛事停住（既无待打比赛也无进行中的比赛），自动续上下一场");
        }

        /// <summary>4.29.1：按当前状态把这一局真正开打（界面按钮与看门狗兜底共用）。</summary>
        public static void StartCurrentGame()
        {
            if (!TournamentActive) return;
            var e = Bracket;
            if (e == null || e.Current == null) return;
            TPending = false;
            TDeadline = 0f;
            if (Phase != ArenaPhase.Configuring || (LeftBuild == null && RightBuild == null))
            {
                BeginTournamentMatch();
                return;
            }
            if (!SquadPreview && ChainMode && !ChainActive)
            {
                if (ChainLeft == null || ChainLeft.Count == 0 || ChainRight == null || ChainRight.Count == 0)
                {
                    BeginTournamentMatch();
                    return;
                }
                BeginChain();
            }
            RequestStart();
        }

        /// <summary>4.29.1：手动「重开这一场」—— 配置界面进不去时的逃生口，比分保留。</summary>
        public static void RestartCurrentMatch()
        {
            if (!TournamentActive || Bracket == null || Bracket.Current == null)
            {
                ConfigStatus = "\u2060当前没有进行中的锦标赛";
                return;
            }
            TPending = false;
            TDeadline = 0f;
            _tourIdleSince = 0f;
            Plugin.Log.LogInfo("[tour] 手动重开当前对阵 #" + Bracket.Current.Id + "（比分 "
                + TMatchLeftWins + ":" + TMatchRightWins + " 保留）");
            BeginTournamentMatch();
        }

        /// <summary>4.29.1：遮罩 / 配置界面上的一行提示：决赛三局两胜打到第几局、目前比分。</summary>
        public static string SeriesHint()
        {
            if (!TournamentActive) return "";
            if (TMatchLeftWins <= 0 && TMatchRightWins <= 0) return "";
            int played = TMatchLeftWins + TMatchRightWins;
            return "决赛三局两胜：第 " + (played + 1) + " 局（目前 " + TMatchLeftWins + " : " + TMatchRightWins + "）";
        }

    }
}
