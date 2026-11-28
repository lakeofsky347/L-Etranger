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
        IntimateFriction = 4,
        // Twisted / ruptured / distanced branches (never shown as numbers to the player)
        FalseEngagement = 10,
        HeartbrokenDistance = 11,
        ViolentComplicity = 12,
        ColdRupture = 13,
        NumbBystander = 14,
        ClockworkAssimilation = 15,
        RegimeConformity = 16,
        PoliteDistance = 17
    }

    public enum EndingId
    {
        None = 0,
        EternalSunday_1A,       // Route 1A: Stays in Algiers checking off radio schedules in faded grey world
        GreyParis_1B,           // Route 1B: Conforms to Boss, leaves sun for grey Paris clockwork
        DarkSea_2,              // Route 2: Lucid despair with zero human tether -> nocturnal sea
        GentleIndifference_3A,  // Route 3A: Canonical novel trial + 1-2 witnesses + chaplain burst -> starry sky acceptance
        IsolatedScapegoat_3B,   // Route 3B: 0 witnesses or no burst -> cold isolated execution
        MarionetteMask_3C,      // Route 3C: Philosophical suicide (weeps or Mask >= 6) -> silver strings hook player wrists
        ThreeYearsLight_3D,     // Route 3D: Regular Good Ending -> all 3 authentic witnesses + chaplain burst -> 3-year sentence -> release & sky tilt-up
        InvincibleSummer_4      // Route 4: Ultra-Hardcore Secret Easter-Egg True Ending -> zero mask, 15-slot mastery, beach spring inspection + 25s tap QTE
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
        public int casualHangouts;          // Counts completed ranks prior to milestone (0 -> 1 -> 2, Marie starts at 1 after Day 3 -> 2 -> 3)
        public int milestoneGateThreshold;  // Marie: 3 (after Day 3 R1 + R2 + R3), Others: 2 (after R1 + R2)
        public RelationshipPhase phase = RelationshipPhase.Initial;
        public bool ideologicalFrictionTriggered;

        public bool IsFinalized =>
            phase == RelationshipPhase.AuthenticBond ||
            phase >= RelationshipPhase.FalseEngagement;

        public bool CanTriggerMilestone =>
            !IsFinalized && casualHangouts >= milestoneGateThreshold;
    }

    /// <summary>
    /// 100% hidden psychological, evidence, and relationship engine (V2.3 · 18-Day Canonical Summer Edition).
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
        public bool Day11IncidentResolved { get; set; }
        public bool Day12InviteReceived { get; set; }
        public bool HelpedRaymondAtPolice { get; set; }
        public bool BlamedTheSunInCourt { get; set; }
        public bool BurstAtChaplain { get; set; }
        public bool WeptForJudge { get; set; }
        public bool InspectedBeachSpringForSecret { get; set; }

        // Objective micro-interactions logged silently
        public readonly Dictionary<string, float> GazeDurations = new Dictionary<string, float>();
        public readonly HashSet<string> InspectedObjects = new HashSet<string>();
        public int SilenceCount { get; private set; }
        public int LookAwayCount { get; private set; }
        public readonly List<EvidenceEntry> Evidence = new List<EvidenceEntry>();

        // 6 NPC Relationship Graph
        public readonly Dictionary<NpcId, NpcBondState> Bonds = new Dictionary<NpcId, NpcBondState>();

        // 18-Day Canonical Summer Calendar (Day 1-2 Prologue, Day 3-4 Forced Story Days, Day 5-17 Free Schedule [15 slots], Day 18 Decision Sunday)
        public int CurrentDay { get; private set; } = 1;
        public int RemainingSlotsToday { get; private set; } = 1;
        public int CurrentTemperatureC { get; private set; } = 32;
        public bool IsInPrisonPhase { get; private set; }
        public int PrisonMonth { get; private set; }

        // Canonical temperature curve Day 3 -> Day 18 (31°C -> 42°C)
        private static readonly int[] DailyTemperatures =
        {
            32, // unused 0
            32, // Day 1 Thu (Vigil)
            37, // Day 2 Fri (Funeral)
            31, // Day 3 Sat (Marie swim)
            32, // Day 4 Sun (Balcony Sunday)
            33, // Day 5 Mon
            33, // Day 6 Tue
            34, // Day 7 Wed
            35, // Day 8 Thu
            35, // Day 9 Fri
            36, // Day 10 Sat (2 slots)
            37, // Day 11 Sun (Incident + Lost dog, 1 night slot)
            38, // Day 12 Mon (Beach invite - 6 days left)
            38, // Day 13 Tue
            39, // Day 14 Wed
            40, // Day 15 Thu
            40, // Day 16 Fri
            41, // Day 17 Sat (2 slots - all NPCs present)
            42  // Day 18 Sun (42°C Beach / Pre-beach endings)
        };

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
            Day11IncidentResolved = false;
            Day12InviteReceived = false;
            HelpedRaymondAtPolice = false;
            BlamedTheSunInCourt = false;
            BurstAtChaplain = false;
            WeptForJudge = false;
            InspectedBeachSpringForSecret = false;

            GazeDurations.Clear();
            InspectedObjects.Clear();
            SilenceCount = 0;
            LookAwayCount = 0;
            Evidence.Clear();

            Bonds.Clear();
            // Marie: R1 forced on Day 3 -> R2, R3 free -> R4 Milestone (threshold = 3)
            // Others: R1, R2 free -> R3 Milestone (threshold = 2)
            Bonds[NpcId.Marie] = new NpcBondState { id = NpcId.Marie, displayName = "玛丽", milestoneGateThreshold = 3 };
            Bonds[NpcId.Raymond] = new NpcBondState { id = NpcId.Raymond, displayName = "雷蒙", milestoneGateThreshold = 2 };
            Bonds[NpcId.Salamano] = new NpcBondState { id = NpcId.Salamano, displayName = "老萨拉马诺", milestoneGateThreshold = 2 };
            Bonds[NpcId.Celeste] = new NpcBondState { id = NpcId.Celeste, displayName = "塞莱斯特", milestoneGateThreshold = 2 };
            Bonds[NpcId.RobotWoman] = new NpcBondState { id = NpcId.RobotWoman, displayName = "自动人偶女人", milestoneGateThreshold = 2 };
            Bonds[NpcId.Boss] = new NpcBondState { id = NpcId.Boss, displayName = "货运行老板", milestoneGateThreshold = 2 };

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
            if (bond.IsFinalized) return;

            if (bond.casualHangouts >= bond.milestoneGateThreshold)
            {
                bond.phase = RelationshipPhase.MilestoneUnlocked;
            }
            else if (bond.casualHangouts >= 2)
            {
                bond.phase = RelationshipPhase.IntimateFriction;
            }
            else if (bond.phase == RelationshipPhase.Initial)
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

        // Cross-NPC ideological exclusivity checks (V2.3 · 15-slot calibrated)
        public bool IsAuthenticMarieLockedByMask()
        {
            return Mask >= 5 || Bonds[NpcId.Boss].phase == RelationshipPhase.RegimeConformity;
        }

        public bool IsMusaRouteLockedByRaymond()
        {
            return Bonds[NpcId.Raymond].phase == RelationshipPhase.ViolentComplicity;
        }

        public int CountAuthenticWitnesses()
        {
            int count = 0;
            if (Bonds[NpcId.Marie].phase == RelationshipPhase.AuthenticBond) count++;
            if (Bonds[NpcId.Salamano].phase == RelationshipPhase.AuthenticBond) count++;
            if (Bonds[NpcId.Celeste].phase == RelationshipPhase.AuthenticBond) count++;
            return count;
        }

        public float ComputePassiveWorldDesaturation()
        {
            float desat = 0f;
            if (Bonds[NpcId.RobotWoman].phase == RelationshipPhase.ClockworkAssimilation) desat += 0.45f;
            if (Bonds[NpcId.Boss].phase == RelationshipPhase.RegimeConformity) desat += 0.25f;
            desat += Mathf.Clamp01(RoutineAvoidance * 0.06f);
            return Mathf.Clamp01(desat);
        }

        // =========================================================================
        // 18-DAY CANONICAL CALENDAR & P5-STYLE WEEKLY NPC AVAILABILITY
        // =========================================================================

        public void StartJuneSummerCalendar()
        {
            CurrentDay = 3; // Day 3: Saturday after funeral (forced Marie beach/cinema beat)
            IsInPrisonPhase = false;
            SetTemperatureAndSlotsForDay(CurrentDay);
        }

        public void AdvanceToNextDay(int jumpDays = 1)
        {
            CurrentDay = Mathf.Min(18, CurrentDay + Mathf.Max(1, jumpDays));
            SetTemperatureAndSlotsForDay(CurrentDay);
        }

        public bool SpendSlot()
        {
            RemainingSlotsToday = Mathf.Max(0, RemainingSlotsToday - 1);
            return RemainingSlotsToday > 0;
        }

        public int GetWeekdayIndex(int day)
        {
            // 0=Mon, 1=Tue, 2=Wed, 3=Thu, 4=Fri, 5=Sat, 6=Sun
            // Day 1 = Thu (3), Day 2 = Fri (4), Day 3 = Sat (5), Day 4 = Sun (6), Day 5 = Mon (0)
            return ((day - 1) + 3) % 7;
        }

        public bool IsNpcAvailableOnDay(NpcId npc, int day, out string unavailableReason)
        {
            unavailableReason = "";
            var bond = Bonds[npc];

            // Day 17 (Saturday, Eve of Decision Sunday): all non-finalized NPCs are present so players never get calendar-screwed
            if (day == 17)
            {
                if (npc == NpcId.Salamano && bond.CanTriggerMilestone && !Day11IncidentResolved)
                {
                    unavailableReason = "老萨拉马诺此刻不在楼梯口。";
                    return false;
                }
                return true;
            }

            int dow = GetWeekdayIndex(day); // 0=Mon..6=Sun

            switch (npc)
            {
                case NpcId.Marie:
                    // Tue(1), Thu(3), Sat(5), Day 11 Sun night(6)
                    if (bond.CanTriggerMilestone && day < 11)
                    {
                        unavailableReason = "玛丽今天和姑妈在一起，约好下周再在海滨栈道见。";
                        return false;
                    }
                    if (dow == 1 || dow == 3 || dow == 5 || (day == 11)) return true;
                    unavailableReason = "玛丽今天在城另一头上班（周二、周四、周六及周日夜在海滨栈道）。";
                    return false;

                case NpcId.Celeste:
                    // Open every day (Mon-Sat + Sun night)
                    return true;

                case NpcId.RobotWoman:
                    // Clockwork schedule: Tue(1), Wed(2), Fri(4), Sat(5)
                    if (dow == 1 || dow == 2 || dow == 4 || dow == 5) return true;
                    unavailableReason = "临窗卡座今天空着（她只在周二、周三、周五与周六准点出现）。";
                    return false;

                case NpcId.Salamano:
                    // Milestone (Lost Dog Night) strictly requires Day 11 incident
                    if (bond.CanTriggerMilestone && day < 11)
                    {
                        unavailableReason = "老萨拉马诺正牵着老狗在屋里午休，眼下没有异样。";
                        return false;
                    }
                    // Mon(0), Tue(1), Thu(3), Sat(5), Day 11 Sun night(6)
                    if (dow == 0 || dow == 1 || dow == 3 || dow == 5 || day == 11) return true;
                    unavailableReason = "楼梯口静悄悄的，老萨拉马诺今天没下楼（周一、二、四、六及失狗之夜在场）。";
                    return false;

                case NpcId.Raymond:
                    // Mon(0), Wed(2), Fri(4), Sat(5)
                    if (dow == 0 || dow == 2 || dow == 4 || dow == 5) return true;
                    unavailableReason = "台球吧里不见雷蒙的踪影（周一、周三、周五与周六傍晚出没）。";
                    return false;

                case NpcId.Boss:
                    if (bond.CanTriggerMilestone && day < 10)
                    {
                        unavailableReason = "老板去码头视察货轮了，巴黎分社的事下周再谈。";
                        return false;
                    }
                    // Mon(0), Wed(2), Fri(4), Sat(5)
                    if (dow == 0 || dow == 2 || dow == 4 || dow == 5) return true;
                    unavailableReason = "港口货运行今天未留加班（周一、周三、周五与周六白天在办事处）。";
                    return false;

                default:
                    return true;
            }
        }

        private void SetTemperatureAndSlotsForDay(int day)
        {
            int clamped = Mathf.Clamp(day, 1, DailyTemperatures.Length - 1);
            CurrentTemperatureC = DailyTemperatures[clamped];

            // Free action slots:
            // Day 3 & Day 4: Forced story days (0 free slots after story completes)
            // Day 5..9: 1 slot/day (5)
            // Day 10 Sat: 2 slots
            // Day 11 Sun: Forced afternoon incident + 1 night slot
            // Day 12..16: 1 slot/day (5)
            // Day 17 Sat: 2 slots
            // Total free action slots = 15!
            if (day == 10 || day == 17)
            {
                RemainingSlotsToday = 2;
            }
            else if (day >= 5 && day <= 16)
            {
                RemainingSlotsToday = 1;
            }
            else
            {
                RemainingSlotsToday = 0;
            }

            float t = Mathf.InverseLerp(3f, 18f, day);
            SensoryHeat = Mathf.Clamp01(0.24f + t * 0.58f);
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
            if (CurrentDay <= 2) return CurrentDay == 1 ? "第 1 日 · 周四 · 守灵夜" : "第 2 日 · 周五 · 烈日出殡";

            string[] weekdays = { "周一", "周二", "周三", "周四", "周五", "周六", "周日" };
            int idx = GetWeekdayIndex(CurrentDay);
            string baseLabel = $"六月第 {CurrentDay} 日 · {weekdays[idx]}";

            if (Day12InviteReceived && CurrentDay >= 12 && CurrentDay < 18)
            {
                int daysLeft = 18 - CurrentDay;
                return $"{baseLabel} · 距马松海滩 {daysLeft} 日";
            }

            return baseLabel;
        }

        /// <summary>
        /// Builds a dynamic courtroom prosecution line quoting the player's ACTUAL recorded micro-behaviors.
        /// </summary>
        public string BuildDynamicProsecutorIndictment()
        {
            var clauses = new List<string>();

            if (RefusedCoffinView) clauses.Add("在母亲灵前连棺盖都拒绝打开");
            if (DrankCoffeeAtVigil) clauses.Add("端着热牛奶咖啡镇定饮下");
            if (SmokedAtVigil) clauses.Add("在遗体旁点燃香烟吞云吐雾");

            float nurseGaze = GetGazeTime("NurseRedBandage");
            if (nurseGaze >= 1.5f)
            {
                clauses.Add($"整整盯着守灵护士脸上的绷带走神 {nurseGaze:F1} 秒");
            }

            if (Bonds[NpcId.Raymond].phase == RelationshipPhase.ViolentComplicity)
            {
                clauses.Add("亲笔替雷蒙写下羞辱诱骗情妇的恶毒信件");
            }
            if (HelpedRaymondAtPolice)
            {
                clauses.Add("在警方面前轻描淡写地替殴打女人的恶棍开脱");
            }
            if (Bonds[NpcId.Marie].casualHangouts > 0)
            {
                clauses.Add("母丧次日便与女子下海游泳看滑稽电影");
            }
            if (Bonds[NpcId.Boss].phase == RelationshipPhase.ColdRupture)
            {
                clauses.Add("冷漠回绝巴黎升迁、毫无正常人的上进与温情");
            }
            if (SilenceCount > 0)
            {
                clauses.Add($"面对庄严询问先后 {SilenceCount} 次冷血缄默");
            }
            if (LookAwayCount > 0)
            {
                clauses.Add($"与人交谈时 {LookAwayCount} 次傲慢地移开视线");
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
            sb.Append("——这名在道义上早已埋葬了自己母亲的怪物，究竟为什么要连补四枪？！");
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
            sb.AppendLine($"清醒度 {Lucidity}  ·  羁绊度 {Tether}  ·  伪装度 {Mask}  ·  逃避惯性 {RoutineAvoidance}  ·  真实证人 {CountAuthenticWitnesses()}/3");

            float nurseGaze = GetGazeTime("NurseRedBandage");
            float coffinGaze = GetGazeTime("CoffinScrews");
            float cupGaze = GetGazeTime("YellowCoffeeCup");
            float marieGaze = GetGazeTime("MarieStreet");
            float robotGaze = GetGazeTime("RobotWomanHat");
            float bladeGaze = GetGazeTime("MusaBladeGlint");
            float sashGaze = GetGazeTime("ProsecutorScarletSash");
            sb.AppendLine($"凝视记录：护士绷带 {nurseGaze:F1}s ｜ 棺木螺丝 {coffinGaze:F1}s ｜ 咖啡杯 {cupGaze:F1}s ｜ 玛丽 {marieGaze:F1}s ｜ 人偶礼帽 {robotGaze:F1}s ｜ 刀锋反光 {bladeGaze:F1}s ｜ 检察官绶带 {sashGaze:F1}s");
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
                int limit = Mathf.Min(Evidence.Count, 10);
                for (int i = 0; i < limit; i++)
                {
                    var e = Evidence[i];
                    sb.AppendLine($"• [{e.dayLabel}] 真实：{e.objectiveAction}  →  <color=#EE5D36>{e.witnessName}构罪：{e.prosecutorSpin}</color>");
                }
            }

            return sb.ToString();
        }

        // =========================================================================
        // 8-ENDING RESOLUTION MATRIX (V2.3 · 15-SLOT CALIBRATED)
        // =========================================================================

        /// <summary>
        /// Evaluates which pre-beach route (Route 1B, 1A, 2, or Beach Confrontation) triggers on Day 18.
        /// </summary>
        public EndingId EvaluatePreBeachRoute()
        {
            var bossPhase = Bonds[NpcId.Boss].phase;
            var robotPhase = Bonds[NpcId.RobotWoman].phase;

            // Priority 1: Grey Paris (Boss conformity + Mask >= 4)
            if (bossPhase == RelationshipPhase.RegimeConformity && Mask >= 4)
            {
                return EndingId.GreyParis_1B;
            }

            // Priority 2: Eternal Sunday (Robot assimilation OR heavy avoidance with low lucidity)
            if (robotPhase == RelationshipPhase.ClockworkAssimilation || (RoutineAvoidance >= 6 && Lucidity <= 4))
            {
                return EndingId.EternalSunday_1A;
            }

            // Priority 3: Dark Sea (High lucidity, very low tether, zero authentic warm bonds)
            if (Lucidity >= 7 && Tether <= 2 && CountAuthenticWitnesses() == 0)
            {
                return EndingId.DarkSea_2;
            }

            // Otherwise proceed to Day 18 42°C Beach Confrontation
            return EndingId.None;
        }

        /// <summary>
        /// Ultra-hardcore Easter-Egg True Ending (Ending 4) prerequisites.
        /// Requires zero mask, all 3 warm authentic bonds, explicit ColdRupture with Raymond,
        /// rejecting RobotWoman OR Boss, MetMusaInOldTown, Lucidity >= 12, Tether >= 10, Avoidance <= 2.
        /// </summary>
        public bool CanReachTrueEndingOnBeach()
        {
            bool rejectedConformityOrClockwork =
                (Bonds[NpcId.RobotWoman].phase == RelationshipPhase.AuthenticBond || Bonds[NpcId.Boss].phase == RelationshipPhase.ColdRupture) &&
                Bonds[NpcId.RobotWoman].phase != RelationshipPhase.ClockworkAssimilation &&
                Bonds[NpcId.Boss].phase != RelationshipPhase.RegimeConformity;

            return MetMusaInOldTown
                && !IsMusaRouteLockedByRaymond()
                && Bonds[NpcId.Raymond].phase == RelationshipPhase.ColdRupture
                && CountAuthenticWitnesses() == 3
                && rejectedConformityOrClockwork
                && Mask == 0
                && Lucidity >= 12
                && Tether >= 10
                && RoutineAvoidance <= 2;
        }

        public bool IsHighMaskPuppetReversal()
        {
            return WeptForJudge || Mask >= 6;
        }

        public EndingId EvaluateTrialEnding()
        {
            if (IsHighMaskPuppetReversal())
            {
                return EndingId.MarionetteMask_3C;
            }

            int witnesses = CountAuthenticWitnesses();
            if (BurstAtChaplain)
            {
                // All 3 authentic witnesses + chaplain catharsis -> Regular Good Ending 3D (3-year sentence -> release & sky tilt)
                if (witnesses >= 3)
                {
                    return EndingId.ThreeYearsLight_3D;
                }
                // 1-2 authentic witnesses + chaplain catharsis -> Canonical Novel Ending 3A
                if (witnesses >= 1)
                {
                    return EndingId.GentleIndifference_3A;
                }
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
                case EndingId.ThreeYearsLight_3D: return "结局 3D ·《三年后的蓝天》（减刑新生 · 好结局）";
                case EndingId.InvincibleSummer_4: return "✦ 隐藏彩蛋结局 4 ·《不可战胜的夏天》（极限真结局）";
                default: return "未决卷宗";
            }
        }
    }
}
