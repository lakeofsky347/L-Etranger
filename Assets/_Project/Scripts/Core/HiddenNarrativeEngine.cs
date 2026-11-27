using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Outstander.Core
{
    public enum NpcId
    {
        Marie,
        Raymond,
        Salamano,
        Celeste,
        RobotWoman,
        Boss
    }

    public enum RelationshipPhase
    {
        Initial = 0,
        Familiar = 1,
        MilestoneUnlocked = 2,
        AuthenticBond = 3,
        // Twisted / ruptured ideological branches (never shown as numbers to the player)
        FalseEngagement = 10,
        HeartbrokenDistance = 11,
        ViolentComplicity = 12,
        ColdRupture = 13,
        NumbBystander = 14,
        ClockworkAssimilation = 15,
        RegimeConformity = 16
    }

    public enum EndingId
    {
        None = 0,
        EternalSunday_1A,       // Route 1: Stays in Algiers checking off radio schedules in faded grey world
        GreyParis_1B,           // Route 1: Conforms to Boss, leaves sun for grey Paris clockwork
        DarkSea_2,              // Route 2: Lucid despair with zero human tether -> nocturnal sea
        GentleIndifference_3A,  // Route 3: Canonical novel trial + chaplain burst + starry sky acceptance
        IsolatedScapegoat_3B,   // Route 3: Violent complicity & friendless trial -> cold execution
        MarionetteMask_3C,      // Route 3: Philosophical suicide -> weeps on cue, silver strings hook player wrists
        InvincibleSummer_4      // Route 4: True Ending -> refuses trap letter, meets Musa with Salamano, lowers gun on 42°C beach
    }

    [Serializable]
    public class EvidenceEntry
    {
        public string id;
        public string dayLabel;
        public string objectiveAction;
        public string prosecutorSpin;
        public string witnessName;
    }

    [Serializable]
    public class NpcBondState
    {
        public NpcId id;
        public string displayName;
        public int casualHangouts;
        public int milestoneGateThreshold;
        public RelationshipPhase phase = RelationshipPhase.Initial;
        public bool ideologicalFrictionTriggered;

        public bool CanTriggerMilestone =>
            phase < RelationshipPhase.MilestoneUnlocked && casualHangouts >= milestoneGateThreshold;
    }

    /// <summary>
    /// 100% hidden psychological, evidence, and relationship engine.
    /// Zero numeric stats are ever exposed during gameplay; only unlocked in the post-game Judicial Dossier.
    /// </summary>
    public class HiddenNarrativeEngine
    {
        // Hidden psychological state (never displayed in HUD)
        public int Lucidity { get; private set; }
        public int Tether { get; private set; }
        public int Mask { get; private set; }
        public int RoutineAvoidance { get; private set; }
        public float SensoryHeat { get; set; } // 0..1 instantaneous heat/glare oppression

        // Key narrative truth flags
        public bool RefusedCoffinView { get; set; }
        public bool DrankCoffeeAtVigil { get; set; }
        public bool SmokedAtVigil { get; set; }
        public bool MetMusaInOldTown { get; set; }
        public bool BlamedTheSunInCourt { get; set; }
        public bool BurstAtChaplain { get; set; }
        public bool WeptForJudge { get; set; }

        // Objective micro-interactions logged silently
        public readonly Dictionary<string, float> GazeDurations = new Dictionary<string, float>();
        public readonly HashSet<string> InspectedObjects = new HashSet<string>();
        public int SilenceCount { get; private set; }
        public int LookAwayCount { get; private set; }
        public readonly List<EvidenceEntry> Evidence = new List<EvidenceEntry>();

        // 6 NPC Relationship Graph
        public readonly Dictionary<NpcId, NpcBondState> Bonds = new Dictionary<NpcId, NpcBondState>();

        // 21-Day June Summer Calendar + Collapsed Prison Calendar
        public int CurrentDay { get; private set; } = 1; // Day 1-2 Prologue, Day 3-23 Summer Calendar
        public int RemainingSlotsToday { get; private set; } = 1;
        public int CurrentTemperatureC { get; private set; } = 31;
        public bool IsInPrisonPhase { get; private set; }
        public int PrisonMonth { get; private set; }

        public HiddenNarrativeEngine()
        {
            ResetAll();
        }

        public void ResetAll()
        {
            Lucidity = 1;
            Tether = 0;
            Mask = 0;
            RoutineAvoidance = 0;
            SensoryHeat = 0.25f;

            RefusedCoffinView = false;
            DrankCoffeeAtVigil = false;
            SmokedAtVigil = false;
            MetMusaInOldTown = false;
            BlamedTheSunInCourt = false;
            BurstAtChaplain = false;
            WeptForJudge = false;

            GazeDurations.Clear();
            InspectedObjects.Clear();
            SilenceCount = 0;
            LookAwayCount = 0;
            Evidence.Clear();

            Bonds.Clear();
            Bonds[NpcId.Marie] = new NpcBondState { id = NpcId.Marie, displayName = "玛丽", milestoneGateThreshold = 2 };
            Bonds[NpcId.Raymond] = new NpcBondState { id = NpcId.Raymond, displayName = "雷蒙", milestoneGateThreshold = 1 };
            Bonds[NpcId.Salamano] = new NpcBondState { id = NpcId.Salamano, displayName = "老萨拉马诺", milestoneGateThreshold = 1 };
            Bonds[NpcId.Celeste] = new NpcBondState { id = NpcId.Celeste, displayName = "塞莱斯特", milestoneGateThreshold = 1 };
            Bonds[NpcId.RobotWoman] = new NpcBondState { id = NpcId.RobotWoman, displayName = "自动人偶女人", milestoneGateThreshold = 1 };
            Bonds[NpcId.Boss] = new NpcBondState { id = NpcId.Boss, displayName = "货运行老板", milestoneGateThreshold = 1 };

            CurrentDay = 1;
            RemainingSlotsToday = 1;
            CurrentTemperatureC = 32;
            IsInPrisonPhase = false;
            PrisonMonth = 0;
        }

        public bool RecordInspection(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            return InspectedObjects.Add(id);
        }

        public bool HasInspected(string id)
        {
            return !string.IsNullOrEmpty(id) && InspectedObjects.Contains(id);
        }

        public void AddGazeTime(string targetId, float dt)
        {
            if (string.IsNullOrEmpty(targetId) || dt <= 0f) return;
            GazeDurations.TryGetValue(targetId, out float existing);
            GazeDurations[targetId] = existing + dt;
        }

        public float GetGazeTime(string targetId)
        {
            return GazeDurations.TryGetValue(targetId, out float val) ? val : 0f;
        }

        public void RecordSilence(string contextDay, string objectiveAction, string spin, string witness = "法庭书记官")
        {
            SilenceCount++;
            AddEvidence("SILENCE_" + SilenceCount, contextDay, objectiveAction, spin, witness);
        }

        public void RecordLookAway(string contextDay, string objectiveAction, string spin, string witness = "旁听席证人")
        {
            LookAwayCount++;
            AddEvidence("LOOKAWAY_" + LookAwayCount, contextDay, objectiveAction, spin, witness);
        }

        public void AddEvidence(string id, string dayLabel, string objectiveAction, string prosecutorSpin, string witnessName)
        {
            for (int i = 0; i < Evidence.Count; i++)
            {
                if (Evidence[i].id == id)
                {
                    Evidence[i].objectiveAction = objectiveAction;
                    Evidence[i].prosecutorSpin = prosecutorSpin;
                    return;
                }
            }

            Evidence.Add(new EvidenceEntry
            {
                id = id,
                dayLabel = dayLabel,
                objectiveAction = objectiveAction,
                prosecutorSpin = prosecutorSpin,
                witnessName = witnessName
            });
        }

        public void AdjustHiddenStats(int lucidityDelta, int tetherDelta, int maskDelta, int avoidanceDelta = 0)
        {
            Lucidity = Mathf.Max(0, Lucidity + lucidityDelta);
            Tether = Mathf.Max(0, Tether + tetherDelta);
            Mask = Mathf.Max(0, Mask + maskDelta);
            RoutineAvoidance = Mathf.Max(0, RoutineAvoidance + avoidanceDelta);
        }

        public void RecordCasualHangout(NpcId npc)
        {
            if (!Bonds.TryGetValue(npc, out var bond)) return;
            bond.casualHangouts++;
            if (bond.phase == RelationshipPhase.Initial)
            {
                bond.phase = RelationshipPhase.Familiar;
            }
        }

        public void SetRelationshipPhase(NpcId npc, RelationshipPhase newPhase, bool ideologicalFriction = false)
        {
            if (!Bonds.TryGetValue(npc, out var bond)) return;
            bond.phase = newPhase;
            if (ideologicalFriction) bond.ideologicalFrictionTriggered = true;
        }

        // Cross-NPC ideological exclusivity checks (V3 design matrix)
        public bool IsAuthenticMarieLockedByMask()
        {
            return Mask >= 3 || Bonds[NpcId.Boss].phase == RelationshipPhase.RegimeConformity;
        }

        public bool IsMusaRouteLockedByRaymond()
        {
            return Bonds[NpcId.Raymond].phase == RelationshipPhase.ViolentComplicity;
        }

        public float ComputePassiveWorldDesaturation()
        {
            float desat = 0f;
            if (Bonds[NpcId.RobotWoman].phase == RelationshipPhase.ClockworkAssimilation) desat += 0.45f;
            if (Bonds[NpcId.Boss].phase == RelationshipPhase.RegimeConformity) desat += 0.25f;
            desat += Mathf.Clamp01(RoutineAvoidance * 0.08f);
            return Mathf.Clamp01(desat);
        }

        public void StartJuneSummerCalendar()
        {
            CurrentDay = 3; // Day 3: Saturday swim after funeral
            IsInPrisonPhase = false;
            SetTemperatureAndSlotsForDay(CurrentDay);
        }

        public void AdvanceToNextDay(int jumpDays = 1)
        {
            CurrentDay = Mathf.Min(23, CurrentDay + jumpDays);
            SetTemperatureAndSlotsForDay(CurrentDay);
        }

        public bool SpendSlot()
        {
            RemainingSlotsToday = Mathf.Max(0, RemainingSlotsToday - 1);
            return RemainingSlotsToday > 0;
        }

        private void SetTemperatureAndSlotsForDay(int day)
        {
            // Day 3 (Sat) .. Day 23 (Decision Sunday, 42°C)
            float t = Mathf.InverseLerp(3f, 23f, day);
            CurrentTemperatureC = Mathf.RoundToInt(Mathf.Lerp(31f, 42f, t));
            bool isWeekend = (day == 3 || day == 4 || day == 10 || day == 11 || day == 17 || day == 18 || day == 23);
            RemainingSlotsToday = isWeekend ? 2 : 1;
            SensoryHeat = Mathf.Clamp01(0.25f + t * 0.55f);
        }

        public void EnterPrisonCollapse(int month)
        {
            IsInPrisonPhase = true;
            PrisonMonth = month;
        }

        public string GetDayWeekdayLabel()
        {
            if (IsInPrisonPhase)
            {
                return $"铁窗第 {PrisonMonth} 个月";
            }
            if (CurrentDay <= 2) return CurrentDay == 1 ? "周四 · 接获电报" : "周五 · 烈日出殡";

            string[] weekdays = { "周一", "周二", "周三", "周四", "周五", "周六", "周日" };
            // Day 3 is Saturday (index 5)
            int idx = (5 + (CurrentDay - 3)) % 7;
            return $"六月第 {CurrentDay} 日 · {weekdays[idx]}";
        }

        /// <summary>
        /// Builds a dynamic courtroom prosecution line quoting the player's ACTUAL recorded micro-behaviors.
        /// </summary>
        public string BuildDynamicProsecutorIndictment()
        {
            var clauses = new List<string>();

            if (RefusedCoffinView) clauses.Add("在母亲灵前连棺盖都拒绝拧开");
            if (DrankCoffeeAtVigil) clauses.Add("端着热牛奶咖啡镇定饮下");
            if (SmokedAtVigil) clauses.Add("在遗体旁点燃香烟吐雾");

            float nurseGaze = GetGazeTime("NurseRedBandage");
            if (nurseGaze >= 1.5f)
            {
                clauses.Add($"整整盯着守灵护士脸上的绷带走神 {nurseGaze:F1} 秒");
            }

            if (Bonds[NpcId.Raymond].phase == RelationshipPhase.ViolentComplicity)
            {
                clauses.Add("亲笔替雷蒙写下诱骗情妇的恶毒信件");
            }
            if (Bonds[NpcId.Marie].casualHangouts > 0)
            {
                clauses.Add("母丧次日便与女子游泳看滑稽电影");
            }
            if (SilenceCount > 0)
            {
                clauses.Add($"面对庄严盘问先后 {SilenceCount} 次冷血缄默");
            }
            if (LookAwayCount > 0)
            {
                clauses.Add($"交谈时 {LookAwayCount} 次傲慢地将视线移开");
            }

            if (clauses.Count == 0 && Evidence.Count > 0)
            {
                return Evidence[0].prosecutorSpin;
            }
            if (clauses.Count == 0)
            {
                return "在母亲葬礼上未落一滴泪，像旁观陌生人一样走完全程！";
            }

            int take = Mathf.Min(clauses.Count, 3);
            var sb = new StringBuilder();
            for (int i = 0; i < take; i++)
            {
                if (i > 0) sb.Append("，又");
                sb.Append(clauses[i]);
            }
            sb.Append("——这名毫无灵魂的怪物为什么要连补四枪？！");
            return sb.ToString();
        }

        /// <summary>
        /// Produces rich post-game Judicial Dossier prose revealing hidden stats, all 6 NPC branches,
        /// cross-NPC locks, and objective micro-interactions vs Prosecutor spin.
        /// </summary>
        public string BuildDetailedDossierReport(EndingId ending)
        {
            var sb = new StringBuilder();
            sb.AppendLine(CamusNarrativeBank.GetEndingEpigraph(ending));
            sb.AppendLine();

            sb.AppendLine("<b>【隐秘心境轨迹 · 终幕解封】</b>");
            sb.AppendLine($"清醒度 {Lucidity}  ·  羁绊度 {Tether}  ·  伪装度 {Mask}  ·  逃避惯性 {RoutineAvoidance}");

            float nurseGaze = GetGazeTime("NurseRedBandage");
            float coffinGaze = GetGazeTime("CoffinScrews");
            float cupGaze = GetGazeTime("YellowCoffeeCup");
            sb.AppendLine($"凝视记录：护士正红绷带 {nurseGaze:F1}s ｜ 棺木螺丝 {coffinGaze:F1}s ｜ 亮黄咖啡杯 {cupGaze:F1}s");
            sb.AppendLine($"客观微行为：拒绝开棺({(RefusedCoffinView ? "是" : "否")}) · 灵前喝咖啡({(DrankCoffeeAtVigil ? "是" : "否")}) · 灵前抽烟({(SmokedAtVigil ? "是" : "否")}) · 沉默 {SilenceCount} 次 · 移开视线 {LookAwayCount} 次");

            if (InspectedObjects.Count > 0)
            {
                sb.Append("物理触碰与观察：");
                int idx = 0;
                foreach (string id in InspectedObjects)
                {
                    if (idx > 0) sb.Append("、");
                    sb.Append(CamusNarrativeBank.GetInspectedObjectLabel(id));
                    idx++;
                }
                sb.AppendLine();
            }

            sb.AppendLine();
            sb.AppendLine("<b>【六人关系终局与交叉锁死】</b>");
            foreach (var kv in Bonds)
            {
                var bond = kv.Value;
                string lockTag = "";
                if (bond.id == NpcId.Marie && IsAuthenticMarieLockedByMask())
                    lockTag = " <color=#EE5D36>[已被世俗伪装锁死真实羁绊]</color>";
                else if (bond.id == NpcId.Salamano && IsMusaRouteLockedByRaymond())
                    lockTag = " <color=#EE5D36>[因雷蒙共谋信锁死老城穆萨线]</color>";
                else if (bond.id == NpcId.Salamano && MetMusaInOldTown)
                    lockTag = " <color=#00B4D8>[已在老城港口认识青年穆萨]</color>";

                sb.AppendLine($"• {bond.displayName}：{CamusNarrativeBank.GetPhaseDisplayLabel(bond.phase)}（相处 {bond.casualHangouts} 次）{lockTag}");
            }

            sb.AppendLine();
            sb.AppendLine("<b>【司法卷宗对照 · 客观微行为 vs 检方荒诞构罪】</b>");
            if (Evidence.Count == 0)
            {
                sb.AppendLine("• 你几乎彻底避开了人际摩擦，法庭找不到钉死你的证词，阳光的色彩却已悄然褪尽。");
            }
            else
            {
                int limit = Mathf.Min(Evidence.Count, 8);
                for (int i = 0; i < limit; i++)
                {
                    var e = Evidence[i];
                    sb.AppendLine($"• [{e.dayLabel}] 真实：{e.objectiveAction}  →  <color=#EE5D36>{e.witnessName}构罪：{e.prosecutorSpin}</color>");
                }
            }

            return sb.ToString();
        }

        /// <summary>
        /// Evaluates which pre-beach route (Route 1, Route 2, or Beach Confrontation) triggers on Day 23.
        /// </summary>
        public EndingId EvaluatePreBeachRoute()
        {
            var bossPhase = Bonds[NpcId.Boss].phase;
            var robotPhase = Bonds[NpcId.RobotWoman].phase;
            var mariePhase = Bonds[NpcId.Marie].phase;

            if (bossPhase == RelationshipPhase.RegimeConformity && Mask >= 2)
            {
                return EndingId.GreyParis_1B;
            }

            if (robotPhase == RelationshipPhase.ClockworkAssimilation || (RoutineAvoidance >= 4 && Lucidity <= 2))
            {
                return EndingId.EternalSunday_1A;
            }

            if (Lucidity >= 4 && Tether <= 1 &&
                (mariePhase == RelationshipPhase.HeartbrokenDistance || mariePhase == RelationshipPhase.Initial) &&
                Bonds[NpcId.Salamano].phase != RelationshipPhase.AuthenticBond)
            {
                return EndingId.DarkSea_2;
            }

            // Otherwise proceed to Day 23 42°C Beach Confrontation
            return EndingId.None;
        }

        public bool CanReachTrueEndingOnBeach()
        {
            return MetMusaInOldTown
                && !IsMusaRouteLockedByRaymond()
                && Bonds[NpcId.Marie].phase == RelationshipPhase.AuthenticBond
                && Bonds[NpcId.Salamano].phase == RelationshipPhase.AuthenticBond
                && Mask <= 1
                && Lucidity >= 3;
        }

        public EndingId EvaluateTrialEnding()
        {
            if (WeptForJudge || Mask >= 4)
            {
                return EndingId.MarionetteMask_3C;
            }

            bool hasRealWitness =
                Bonds[NpcId.Marie].phase == RelationshipPhase.AuthenticBond ||
                Bonds[NpcId.Salamano].phase == RelationshipPhase.AuthenticBond ||
                Bonds[NpcId.Celeste].phase == RelationshipPhase.AuthenticBond;

            if (hasRealWitness && BurstAtChaplain)
            {
                return EndingId.GentleIndifference_3A;
            }

            return EndingId.IsolatedScapegoat_3B;
        }

        public static string GetEndingDisplayTitle(EndingId ending)
        {
            switch (ending)
            {
                case EndingId.EternalSunday_1A: return "结局 1A ·《永恒的周日》（平庸麻木线）";
                case EndingId.GreyParis_1B: return "结局 1B ·《阴冷巴黎的发条人》（平庸麻木线）";
                case EndingId.DarkSea_2: return "结局 2 ·《坠入暗海》（崩溃绝望线）";
                case EndingId.GentleIndifference_3A: return "结局 3A ·《温柔的冷漠》（原著正典）";
                case EndingId.IsolatedScapegoat_3B: return "结局 3B ·《孤岛替罪羊》（荒诞孤立变体）";
                case EndingId.MarionetteMask_3C: return "结局 3C ·《提线假面》（哲学自杀变体）";
                case EndingId.InvincibleSummer_4: return "结局 4 ·《不可战胜的夏天》（圆满真结局）";
                default: return "未决卷宗";
            }
        }
    }
}
