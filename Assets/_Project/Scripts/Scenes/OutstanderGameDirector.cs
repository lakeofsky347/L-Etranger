using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using Outstander.Core;
using Outstander.Gameplay;
using Outstander.UI;
using Outstander.Visuals;

namespace Outstander.Scenes
{
    public enum GameStage
    {
        Title,
        PrologueVigil,
        AlgiersBalconyCalendar,
        BeachClimax,
        PrisonCollapseAndTrial,
        JudicialDossier
    }

    /// <summary>
    /// Central Vertical-Slice Director orchestrating Prologue Vigil -> 21-Day June Summer Calendar
    /// (Daily Hangouts + Milestone Ideological Forks + Cross-NPC Exclusivity) -> 42°C Beach /
    /// Marionette Puppet Courtroom -> All 4 Macro-Routes / 6 Endings -> Post-Game Judicial Dossier.
    /// </summary>
    public class OutstanderGameDirector : MonoBehaviour
    {
        [Header("Scene Zone Anchors")]
        public Transform vigilPlayerSpawn;
        public Transform vigilNurseTransform;
        public Transform balconyPlayerSpawn;
        public Transform beachPlayerSpawn;
        public Transform courtPlayerSpawn;
        public Transform vigilRoot;
        public Transform algiersRoot;
        public Transform beachRoot;
        public Transform courtRoot;
        public Transform starSkyAnchor;

        [Header("Controllers")]
        public MeursaultFirstPersonController playerController;
        public OrdealController ordealController;
        public GazeTracker gazeTracker;
        public VertigoDistortionDirector vertigoDirector;
        public MarionetteCourtStage marionetteStage;
        public OutstanderUI ui;
        public Transform playerCameraPivot;
        public Light mainDirectionalLight;
        public Material daySkyMaterial;
        public Material nightSkyMaterial;

        public GameStage CurrentStage { get; private set; } = GameStage.Title;
        public EndingId ResolvedEnding { get; private set; } = EndingId.None;
        public HiddenNarrativeEngine Engine { get; private set; } = new HiddenNarrativeEngine();

        private int _vigilStep;
        private int _trialStep;
        private bool _calendarOpen;
        private Vector3 _activeSpeakerWorldPos;
        private bool _checkLookAway;

        private void Awake()
        {
            if (gazeTracker != null)
            {
                gazeTracker.Initialize(playerCameraPivot, Engine);
            }
        }

        private void Start()
        {
            EnterTitle();
        }

        private void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            if (gazeTracker != null)
            {
                ui?.SetGazeIndicator(gazeTracker.CurrentTargetLabel ?? CurrentStageLabel());
            }

            if (kb == null) return;

            if (CurrentStage == GameStage.Title)
            {
                if (kb.spaceKey.wasPressedThisFrame || (mouse != null && mouse.leftButton.wasPressedThisFrame))
                {
                    StartGame();
                }
                return;
            }

            if (CurrentStage == GameStage.JudicialDossier)
            {
                if (kb.rKey.wasPressedThisFrame) RestartRun();
                else if (kb.digit1Key.wasPressedThisFrame) JumpToStage(GameStage.PrologueVigil);
                else if (kb.digit2Key.wasPressedThisFrame) JumpToStage(GameStage.AlgiersBalconyCalendar);
                else if (kb.digit3Key.wasPressedThisFrame) JumpToStage(GameStage.PrisonCollapseAndTrial);
                return;
            }

            // Keyboard 1/2/3/4 shortcuts for dialogue choices
            if (kb.digit1Key.wasPressedThisFrame) ui?.TriggerChoiceByIndex(0);
            else if (kb.digit2Key.wasPressedThisFrame) ui?.TriggerChoiceByIndex(1);
            else if (kb.digit3Key.wasPressedThisFrame) ui?.TriggerChoiceByIndex(2);
            else if (kb.digit4Key.wasPressedThisFrame) ui?.TriggerChoiceByIndex(3);

            // Toggle Algiers 21-Day Calendar on Balcony with Tab or C
            if (CurrentStage == GameStage.AlgiersBalconyCalendar && kb.tabKey.wasPressedThisFrame)
            {
                if (_calendarOpen)
                {
                    _calendarOpen = false;
                    ui.HideCalendar();
                }
                else
                {
                    OpenAlgiersCalendar();
                }
            }
        }

        public void EnterTitle()
        {
            CurrentStage = GameStage.Title;
            ResolvedEnding = EndingId.None;
            Engine.ResetAll();
            Palette.ResetGlobalVisualState();
            vertigoDirector?.ResetImmediate();
            marionetteStage?.ClearPlayerStrings();
            marionetteStage?.SetTheaterActive(false);

            SetZoneActive(vigil: true, algiers: false, beach: false, court: false);
            playerController?.SetControlMode(false, false);
            ui?.ShowTitle(true);
        }

        public void StartGame()
        {
            Engine.ResetAll();
            ResolvedEnding = EndingId.None;
            ui?.ShowTitle(false);
            JumpToStage(GameStage.PrologueVigil);
        }

        public void RestartRun()
        {
            StartGame();
        }

        public void JumpToStage(GameStage stage)
        {
            vertigoDirector?.ResetImmediate();
            marionetteStage?.ClearPlayerStrings();
            marionetteStage?.SetTheaterActive(false);

            switch (stage)
            {
                case GameStage.PrologueVigil:
                    StartVigilStage();
                    break;
                case GameStage.AlgiersBalconyCalendar:
                    Engine.StartJuneSummerCalendar();
                    StartAlgiersStage();
                    break;
                case GameStage.BeachClimax:
                    StartBeachStage();
                    break;
                case GameStage.PrisonCollapseAndTrial:
                    StartPrisonCollapseAndTrial();
                    break;
            }
        }

        private void StartVigilStage()
        {
            CurrentStage = GameStage.PrologueVigil;
            SetZoneActive(vigil: true, algiers: false, beach: false, court: false);
            if (daySkyMaterial != null) RenderSettings.skybox = daySkyMaterial;
            if (mainDirectionalLight != null)
            {
                mainDirectionalLight.color = new Color(1f, 0.90f, 0.72f);
                mainDirectionalLight.intensity = 1.25f;
                mainDirectionalLight.transform.rotation = Quaternion.Euler(40f, -35f, 0f);
            }

            if (vigilPlayerSpawn != null)
                playerController.TeleportTo(vigilPlayerSpawn.position, vigilPlayerSpawn.eulerAngles.y, 4f);
            playerController.SetControlMode(true, true);
            ordealController.SetOrdealState(true, 0.55f, 0.45f, 0.04f, 1.0f);
            vertigoDirector.SetBaseFov(60f);

            _vigilStep = 0;
            AdvanceVigilBeat();
        }

        private void AdvanceVigilBeat()
        {
            _activeSpeakerWorldPos = vigilNurseTransform != null ? vigilNurseTransform.position : Vector3.zero;
            _checkLookAway = true;

            if (_vigilStep == 0)
            {
                // Mild drowsiness pulse keeping warm saffron/coral vigil room vibrant while Nurse's #E60012 pure red bandage stands out
                vertigoDirector.SetVertigoTarget(0.22f);
                ui.ShowSubtitleBeat(
                    "【序章 · 马朗戈养老院守灵室】\n白炽灯照着明黄的棺木。看门人端着亮黄色热牛奶咖啡杯走来：『先生，喝杯热咖啡吗？要我把棺盖拧开让你最后看一眼吗？』",
                    new List<ChoiceSpec>
                    {
                        new ChoiceSpec
                        {
                            label = "喝热咖啡，但拒绝开棺（诚实）",
                            isHypocriticalMask = false,
                            onSelected = () =>
                            {
                                Engine.DrankCoffeeAtVigil = true;
                                Engine.RefusedCoffinView = true;
                                Engine.AdjustHiddenStats(1, 0, 0);
                                Engine.AddEvidence("E01_VIGIL", "第1日 守灵夜", "在母亲灵柩前喝了牛奶咖啡，并平静拒绝拧开棺盖", "连生母遗容都不愿看一眼，反而在灵前享乐喝咖啡！", "养老院看门人");
                                _vigilStep = 1;
                                AdvanceVigilBeat();
                            }
                        },
                        new ChoiceSpec
                        {
                            label = "强装悲痛要求开棺鞠躬（违心演戏）",
                            isHypocriticalMask = true,
                            onSelected = () =>
                            {
                                Engine.RefusedCoffinView = false;
                                Engine.AdjustHiddenStats(0, 0, 1);
                                Engine.AddEvidence("E01_VIGIL_MASK", "第1日 守灵夜", "迎合看门人目光勉强表演悲伤", "勉强配合了俗套哀悼礼仪", "养老院看门人");
                                _vigilStep = 1;
                                AdvanceVigilBeat();
                            }
                        }
                    },
                    Engine.SensoryHeat,
                    silenceSeconds: 9.0f,
                    onSilence: () =>
                    {
                        Engine.RefusedCoffinView = true;
                        Engine.RecordSilence("第1日 守灵夜", "面对是否开棺的询问保持了长久沉默", "对生母后事毫无情绪波动的冷血缄默", "养老院看门人");
                        _vigilStep = 1;
                        AdvanceVigilBeat();
                    });
            }
            else if (_vigilStep == 1)
            {
                CheckLookAwayPenalty("第1日 守灵夜", "正红绷带护士");
                vertigoDirector.SetVertigoTarget(0.88f); // Peak vertigo: room warps/dims, Nurse's #E60012 pure red bandage blazes!
                ordealController.SetOrdealState(true, 0.36f, 0.78f, 0.08f, 1.4f);

                ui.ShowSubtitleBeat(
                    "【第 2 日 · 烈日黑柏油路出殡】\n太阳把柏油路晒软了，每迈一步都像陷进滚烫的沥青（移动与转身已施加沉重迟滞）。正红绷带护士跟在灵车旁，老佩雷斯攥着蓝手帕喘气哭泣……",
                    new List<ChoiceSpec>
                    {
                        new ChoiceSpec
                        {
                            label = "『太热了，我只想快点回到阿尔及尔睡十二个小时。』",
                            isHypocriticalMask = false,
                            onSelected = () =>
                            {
                                Engine.AdjustHiddenStats(1, 0, 0);
                                Engine.AddEvidence("E03_FUNERAL", "第2日 出殡", "在酷热送葬途中未流一滴泪，只惦记回去睡觉", "对比晕厥的老佩雷斯，被告人简直毫无人性！", "托马·佩雷斯");
                                EnterAlgiersAfterPrologue();
                            }
                        },
                        new ChoiceSpec
                        {
                            label = "用手帕擦额头假装在擦眼泪",
                            isHypocriticalMask = true,
                            onSelected = () =>
                            {
                                Engine.AdjustHiddenStats(0, 0, 1);
                                EnterAlgiersAfterPrologue();
                            }
                        }
                    },
                    0.85f,
                    silenceSeconds: 8.0f,
                    onSilence: () =>
                    {
                        Engine.RecordSilence("第2日 出殡", "酷暑下沉默走完葬礼，一语未发", "麻木冷酷地走完母丧全程", "托马·佩雷斯");
                        EnterAlgiersAfterPrologue();
                    });
            }
        }

        private void EnterAlgiersAfterPrologue()
        {
            Engine.StartJuneSummerCalendar();
            StartAlgiersStage();
        }

        private void StartAlgiersStage()
        {
            CurrentStage = GameStage.AlgiersBalconyCalendar;
            SetZoneActive(vigil: false, algiers: true, beach: false, court: false);
            if (daySkyMaterial != null) RenderSettings.skybox = daySkyMaterial;
            if (mainDirectionalLight != null)
            {
                mainDirectionalLight.color = new Color(1f, 0.94f, 0.80f);
                mainDirectionalLight.intensity = 1.45f;
                mainDirectionalLight.transform.rotation = Quaternion.Euler(52f, -40f, 0f);
            }

            if (balconyPlayerSpawn != null)
                playerController.TeleportTo(balconyPlayerSpawn.position, balconyPlayerSpawn.eulerAngles.y, 18f);
            playerController.SetControlMode(true, true);
            ordealController.SetOrdealState(false);
            vertigoDirector.SetBaseFov(62f);
            vertigoDirector.SetVertigoTarget(0f);
            vertigoDirector.SetPassiveDesaturation(Engine.ComputePassiveWorldDesaturation());

            OpenAlgiersCalendar();
        }

        public void OpenAlgiersCalendar()
        {
            _calendarOpen = true;
            var cards = BuildCalendarCardsForCurrentDay();
            ui.ShowSubtitleBeat(
                $"【第一部 · {Engine.GetDayWeekdayLabel()} · {Engine.CurrentTemperatureC}°C】\n站在二楼铁艺阳台俯瞰阿尔及尔鲜艳街区。选择今日出行日程（日常相处积累后，将解锁理念抉择突破事件；Tab 可切回阳台观察）。",
                null,
                Engine.SensoryHeat);
            ui.ShowCalendar(Engine, cards, false);
        }

        private List<CalendarCardSpec> BuildCalendarCardsForCurrentDay()
        {
            var list = new List<CalendarCardSpec>();

            // 1. Marie Card
            var marieBond = Engine.Bonds[NpcId.Marie];
            bool marieMilestone = marieBond.CanTriggerMilestone;
            list.Add(new CalendarCardSpec
            {
                id = "Marie",
                locationTitle = marieMilestone ? "【突破】公寓黄昏 · 玛丽的求婚拷问" : "海滨浴场 / 喜剧电影院",
                npcTag = $"玛丽 · {(marieMilestone ? "关系转折" : "日常约会")}",
                summary = marieMilestone
                    ? "历经数次亲近，玛丽凝视你问出：『你到底爱我吗？我们结婚好吗？』"
                    : "与穿橘红条纹裙的玛丽在深蓝海面游泳，或在影院看滑稽戏（积累真实默契）。",
                accentColor = Palette.MarieStripeCrimson,
                locked = marieBond.phase >= RelationshipPhase.AuthenticBond || marieBond.phase == RelationshipPhase.HeartbrokenDistance,
                onSelect = () => PlayCalendarActivity("Marie")
            });

            // 2. Salamano Card
            var salBond = Engine.Bonds[NpcId.Salamano];
            bool salMilestone = salBond.CanTriggerMilestone;
            list.Add(new CalendarCardSpec
            {
                id = "Salamano",
                locationTitle = salMilestone ? "【突破】寻狗之夜 · 老城港口与穆萨" : "公寓楼梯走廊",
                npcTag = $"老萨拉马诺 · {(salMilestone ? "关键共情" : "日常观察")}",
                summary = salMilestone
                    ? "老狗走失了。你听见他隔门痛哭，决定是否陪他去老城港口寻狗。"
                    : "听着走廊里黄色狗绳的拖沓声与老人的咒骂，观察习惯如何掩盖孤独。",
                accentColor = Palette.AccentCanary,
                locked = salBond.phase >= RelationshipPhase.AuthenticBond || salBond.phase == RelationshipPhase.NumbBystander,
                onSelect = () => PlayCalendarActivity("Salamano")
            });

            // 3. Raymond Card
            var rayBond = Engine.Bonds[NpcId.Raymond];
            bool rayMilestone = rayBond.CanTriggerMilestone;
            list.Add(new CalendarCardSpec
            {
                id = "Raymond",
                locationTitle = rayMilestone ? "【突破】雷蒙房间 · 代写设局信" : "街角台球吧与楼道",
                npcTag = $"雷蒙 · {(rayMilestone ? "道德分水岭" : "日常闲聊")}",
                summary = rayMilestone
                    ? "雷蒙摆出红酒血肠，要你执笔写一封羞辱并引诱情妇的恶毒信件。"
                    : "与缠着紫红手绷带、戴亮蓝领带的雷蒙抽烟闲谈。",
                accentColor = Palette.RaymondTieCobalt,
                locked = rayBond.phase >= RelationshipPhase.AuthenticBond || rayBond.phase == RelationshipPhase.ViolentComplicity || rayBond.phase == RelationshipPhase.ColdRupture,
                onSelect = () => PlayCalendarActivity("Raymond")
            });

            // 4. Robot Woman & Celeste Card
            var robotBond = Engine.Bonds[NpcId.RobotWoman];
            bool robotMilestone = robotBond.CanTriggerMilestone;
            list.Add(new CalendarCardSpec
            {
                id = "RobotWoman",
                locationTitle = robotMilestone ? "【突破】塞莱斯特餐馆 · 自动人偶的节目单" : "塞莱斯特餐馆简餐",
                npcTag = "自动人偶 & 塞莱斯特",
                summary = robotMilestone
                    ? "戴柠檬黄礼帽的女人递来精确到分钟的节目单：『按表活着，就不会失控。』"
                    : "在塞莱斯特店里吃顿暖心晚饭，顺便观察邻桌机械勾画电台表的女人。",
                accentColor = Palette.TurquoiseSea,
                locked = robotBond.phase == RelationshipPhase.ClockworkAssimilation,
                onSelect = () => PlayCalendarActivity("RobotWoman")
            });

            // 5. Boss Card
            var bossBond = Engine.Bonds[NpcId.Boss];
            bool bossMilestone = bossBond.CanTriggerMilestone;
            list.Add(new CalendarCardSpec
            {
                id = "Boss",
                locationTitle = bossMilestone ? "【突破】老板办公室 · 巴黎调职提议" : "阿尔及尔货运行加班",
                npcTag = "货运行老板",
                summary = bossMilestone
                    ? "老板抛出体面的巴黎分社升迁机会，要求你展现世俗野心。"
                    : "核对航运单据，与老板应付几句职场寒暄。",
                accentColor = Palette.CobaltSky,
                locked = bossBond.phase == RelationshipPhase.RegimeConformity,
                onSelect = () => PlayCalendarActivity("Boss")
            });

            // 6. Balcony Solitude / Sleep
            list.Add(new CalendarCardSpec
            {
                id = "BalconySleep",
                locationTitle = "留在家中阳台 · 抽烟发呆 / 入睡",
                npcTag = "独处逃避 / 推进日程",
                summary = "不愿去任何地方。反坐椅子看楼下红黄电车驶过，或直接上床睡到下一阶段。",
                accentColor = Palette.ActorCoolSlate,
                locked = false,
                onSelect = () => PlayCalendarActivity("BalconySleep")
            });

            return list;
        }

        public void SelectCalendarActivity(string activityId)
        {
            PlayCalendarActivity(activityId);
        }

        private void PlayCalendarActivity(string activityId)
        {
            _calendarOpen = false;
            ui.HideCalendar();

            switch (activityId)
            {
                case "Marie":
                    HandleMarieActivity();
                    break;
                case "Salamano":
                    HandleSalamanoActivity();
                    break;
                case "Raymond":
                    HandleRaymondActivity();
                    break;
                case "RobotWoman":
                    HandleRobotWomanActivity();
                    break;
                case "Boss":
                    HandleBossActivity();
                    break;
                default:
                    HandleBalconySleep();
                    break;
            }
        }

        private void HandleMarieActivity()
        {
            var bond = Engine.Bonds[NpcId.Marie];
            if (!bond.CanTriggerMilestone)
            {
                Engine.RecordCasualHangout(NpcId.Marie);
                Engine.AdjustHiddenStats(0, 1, 0);
                Engine.AddEvidence("E04_MARIE_DATE", Engine.GetDayWeekdayLabel(), "在母亲下葬次日与玛丽游泳并看费尔南德尔滑稽电影", "母丧未寒便与女子寻欢作乐，道德败坏至极！", "玛丽");
                ui.ShowSubtitleBeat(
                    "【日常 · 海滨与影院】\n海水清凉，玛丽红橙条纹裙在烈日下耀眼。你们笑着去看了场滑稽电影——此刻身体上的愉悦无比真实。",
                    new List<ChoiceSpec>
                    {
                        new ChoiceSpec { label = "记住海水的清凉与她的温度", onSelected = ConsumeSlotAndContinue }
                    },
                    Engine.SensoryHeat);
                return;
            }

            bool maskLocked = Engine.IsAuthenticMarieLockedByMask();
            var choices = new List<ChoiceSpec>();
            if (!maskLocked)
            {
                choices.Add(new ChoiceSpec
                {
                    label = "坦诚真挚：『爱或许只是个空词，但此刻和你在一起很真实。』",
                    isHypocriticalMask = false,
                    onSelected = () =>
                    {
                        Engine.SetRelationshipPhase(NpcId.Marie, RelationshipPhase.AuthenticBond);
                        Engine.AdjustHiddenStats(1, 2, 0);
                        Engine.AddEvidence("E11_MARIE_HONEST", Engine.GetDayWeekdayLabel(), "诚实回答爱不代表空洞誓言，但仍愿与玛丽真实相处", "竟对未婚妻说出『我不爱你』，毫无人类温情！", "玛丽");
                        ConsumeSlotAndContinue();
                    }
                });
            }
            choices.Add(new ChoiceSpec
            {
                label = maskLocked ? "（因连日违心演戏，你脱口说出标准情话）『我当然永远爱你』" : "违心哄骗：『我爱你，我们会拥有体面的未来。』",
                isHypocriticalMask = true,
                onSelected = () =>
                {
                    Engine.SetRelationshipPhase(NpcId.Marie, RelationshipPhase.FalseEngagement, ideologicalFriction: true);
                    Engine.AdjustHiddenStats(-1, 0, 2);
                    ConsumeSlotAndContinue();
                }
            });
            choices.Add(new ChoiceSpec
            {
                label = "冷漠推开：『结婚和找谁都无所谓，别问了。』",
                isHypocriticalMask = false,
                onSelected = () =>
                {
                    Engine.SetRelationshipPhase(NpcId.Marie, RelationshipPhase.HeartbrokenDistance, ideologicalFriction: true);
                    Engine.AdjustHiddenStats(1, -1, 0);
                    ConsumeSlotAndContinue();
                }
            });

            ui.ShowSubtitleBeat(
                "【突破抉择 · 公寓黄昏】\n历经多次约会，玛丽坐在阳台栏杆边认真望向你：『默尔索，你到底爱不爱我？如果另一个女人提出结婚，你也会答应吗？』",
                choices,
                Engine.SensoryHeat);
        }

        private void HandleSalamanoActivity()
        {
            var bond = Engine.Bonds[NpcId.Salamano];
            if (!bond.CanTriggerMilestone)
            {
                Engine.RecordCasualHangout(NpcId.Salamano);
                Engine.AdjustHiddenStats(1, 1, 0);
                ui.ShowSubtitleBeat(
                    "【日常 · 公寓楼道】\n老萨拉马诺牵着柠檬黄狗绳一边骂着癞皮狗一边缓慢下楼。你递过一把椅子，忽然发现他怨恨的习惯底下藏着衰老的恐惧。",
                    new List<ChoiceSpec>
                    {
                        new ChoiceSpec { label = "记下这幅习惯与孤独的镜像", onSelected = ConsumeSlotAndContinue }
                    },
                    Engine.SensoryHeat);
                return;
            }

            bool musaLocked = Engine.IsMusaRouteLockedByRaymond();
            ui.ShowSubtitleBeat(
                "【突破抉择 · 寻狗之夜】\n老狗彻底走失，萨拉马诺隔着门板像孩子一样低声痛哭，他忽然轻声说：『其实你送妈妈去养老院时，她和大家一样也只是习惯了这里……』",
                new List<ChoiceSpec>
                {
                    new ChoiceSpec
                    {
                        label = musaLocked ? "开门安慰老人，但因曾帮雷蒙写恶毒信，老城无人愿搭理你们" : "开门安慰老人，并陪他去老城港口寻狗（偶遇青年穆萨）",
                        isHypocriticalMask = false,
                        onSelected = () =>
                        {
                            Engine.SetRelationshipPhase(NpcId.Salamano, RelationshipPhase.AuthenticBond);
                            Engine.AdjustHiddenStats(2, 2, 0);
                            if (!musaLocked)
                            {
                                Engine.MetMusaInOldTown = true;
                            }
                            Engine.AddEvidence("E10_SALAMANO", Engine.GetDayWeekdayLabel(), "深夜开门安慰痛哭的萨拉马诺，并提起母亲", "连邻居丢狗都要冷眼看笑话（检方歪曲证词）", "老萨拉马诺");
                            ConsumeSlotAndContinue();
                        }
                    },
                    new ChoiceSpec
                    {
                        label = "关灯躺回床上，把哭声隔绝在门外",
                        isHypocriticalMask = false,
                        onSelected = () =>
                        {
                            Engine.SetRelationshipPhase(NpcId.Salamano, RelationshipPhase.NumbBystander, ideologicalFriction: true);
                            Engine.AdjustHiddenStats(0, -1, 0, avoidanceDelta: 1);
                            Engine.AddEvidence("E10_SALAMANO_SLEEP", Engine.GetDayWeekdayLabel(), "听着老邻居丢狗痛哭却未开门", "对老人悲痛充耳不闻，彻头彻尾的冷血怪物！", "老萨拉马诺");
                            ConsumeSlotAndContinue();
                        }
                    }
                },
                Engine.SensoryHeat);
        }

        private void HandleRaymondActivity()
        {
            var bond = Engine.Bonds[NpcId.Raymond];
            if (!bond.CanTriggerMilestone)
            {
                Engine.RecordCasualHangout(NpcId.Raymond);
                ui.ShowSubtitleBeat(
                    "【日常 · 街角台球吧】\n雷蒙用缠着紫红绷带的右手敲着桌面，说他正被那个女人的哥哥盯上，邀你改天去他屋里喝红酒吃血肠。",
                    new List<ChoiceSpec>
                    {
                        new ChoiceSpec { label = "点头离开", onSelected = ConsumeSlotAndContinue }
                    },
                    Engine.SensoryHeat);
                return;
            }

            ui.ShowSubtitleBeat(
                "【突破抉择 · 雷蒙房间】\n雷蒙摆出红酒和血肠，递来钢笔：『帮我写封信激怒并骗她回来，我想狠狠教训她。你文笔好，写不写？』",
                new List<ChoiceSpec>
                {
                    new ChoiceSpec
                    {
                        label = "『没有什么理由不帮这个忙。』—— 执笔代写（并与雷蒙共谋）",
                        isHypocriticalMask = false,
                        onSelected = () =>
                        {
                            Engine.SetRelationshipPhase(NpcId.Raymond, RelationshipPhase.ViolentComplicity, ideologicalFriction: true);
                            Engine.AddEvidence("E08_RAYMOND_LETTER", Engine.GetDayWeekdayLabel(), "受雷蒙之托代写诱骗情妇的信件", "流氓团伙的幕后军师！亲笔设局引诱受害者兄长复仇，铁证如山的预谋杀人！", "雷蒙");
                            ConsumeSlotAndContinue();
                        }
                    },
                    new ChoiceSpec
                    {
                        label = "拒绝动笔：『这是你自己的烂摊子，我不想卷进暴力里。』",
                        isHypocriticalMask = false,
                        onSelected = () =>
                        {
                            Engine.SetRelationshipPhase(NpcId.Raymond, RelationshipPhase.ColdRupture);
                            Engine.AdjustHiddenStats(1, 0, 0);
                            ConsumeSlotAndContinue();
                        }
                    }
                },
                Engine.SensoryHeat);
        }

        private void HandleRobotWomanActivity()
        {
            var bond = Engine.Bonds[NpcId.RobotWoman];
            if (!bond.CanTriggerMilestone)
            {
                Engine.RecordCasualHangout(NpcId.RobotWoman);
                Engine.RecordCasualHangout(NpcId.Celeste);
                Engine.AdjustHiddenStats(1, 1, 0);
                Engine.AddEvidence("E07_CELESTE", Engine.GetDayWeekdayLabel(), "在塞莱斯特餐馆吃饭并好奇观察机械勾画节目表的女人", "连吃饭时都在怪异地盯着旁人", "塞莱斯特");
                ui.ShowSubtitleBeat(
                    "【日常 · 塞莱斯特餐馆】\n塞莱斯特笑着多添了块面包，同时邻桌那位戴亮柠檬黄圆顶礼帽的女人像上紧发条的人偶般迅速勾选广播节目单。",
                    new List<ChoiceSpec>
                    {
                        new ChoiceSpec { label = "安静吃完这一餐", onSelected = ConsumeSlotAndContinue }
                    },
                    Engine.SensoryHeat);
                return;
            }

            ui.ShowSubtitleBeat(
                "【突破抉择 · 餐馆门外】\n自动人偶女人机械地将一份空白广播时间表递到你冷灰白的掌心：『把每一分钟勾满，你就再也不会觉得生活荒诞了。』",
                new List<ChoiceSpec>
                {
                    new ChoiceSpec
                    {
                        label = "看穿她的空洞但温和婉拒，转头感谢塞莱斯特的照顾",
                        isHypocriticalMask = false,
                        onSelected = () =>
                        {
                            Engine.SetRelationshipPhase(NpcId.Celeste, RelationshipPhase.AuthenticBond);
                            Engine.SetRelationshipPhase(NpcId.RobotWoman, RelationshipPhase.AuthenticBond);
                            Engine.AdjustHiddenStats(2, 1, 0);
                            ConsumeSlotAndContinue();
                        }
                    },
                    new ChoiceSpec
                    {
                        label = "接过时间表——从此我也像发条一样按格活着（滑向平庸麻木）",
                        isHypocriticalMask = true,
                        onSelected = () =>
                        {
                            Engine.SetRelationshipPhase(NpcId.RobotWoman, RelationshipPhase.ClockworkAssimilation, ideologicalFriction: true);
                            Engine.AdjustHiddenStats(-2, -1, 1, avoidanceDelta: 2);
                            vertigoDirector.SetPassiveDesaturation(Engine.ComputePassiveWorldDesaturation());
                            ConsumeSlotAndContinue();
                        }
                    }
                },
                Engine.SensoryHeat);
        }

        private void HandleBossActivity()
        {
            var bond = Engine.Bonds[NpcId.Boss];
            if (!bond.CanTriggerMilestone)
            {
                Engine.RecordCasualHangout(NpcId.Boss);
                ui.ShowSubtitleBeat(
                    "【日常 · 货运行办公室】\n枯燥核对了四小时提单。老板打量着你，暗示下周有一次重要的人事谈话。",
                    new List<ChoiceSpec>
                    {
                        new ChoiceSpec { label = "下班离开", onSelected = ConsumeSlotAndContinue }
                    },
                    Engine.SensoryHeat);
                return;
            }

            ui.ShowSubtitleBeat(
                "【突破抉择 · 巴黎调职】\n老板靠在椅背上：『公司要在巴黎设分社，这是年轻人梦寐以求的跃迁！你怎么看？』",
                new List<ChoiceSpec>
                {
                    new ChoiceSpec
                    {
                        label = "诚实淡然：『人是不可能改变生活的，留在这儿或去巴黎都一样。』",
                        isHypocriticalMask = false,
                        onSelected = () =>
                        {
                            Engine.SetRelationshipPhase(NpcId.Boss, RelationshipPhase.ColdRupture);
                            Engine.AdjustHiddenStats(1, 0, 0);
                            Engine.AddEvidence("E06_PARIS", Engine.GetDayWeekdayLabel(), "拒绝老板的巴黎升迁提议，坦言生活怎么过都行", "毫无世俗上进心与人类正常情感的怪物！", "货运行老板");
                            ConsumeSlotAndContinue();
                        }
                    },
                    new ChoiceSpec
                    {
                        label = "违心表态：『太感谢栽培了！我渴望去巴黎大展宏图！』",
                        isHypocriticalMask = true,
                        onSelected = () =>
                        {
                            Engine.SetRelationshipPhase(NpcId.Boss, RelationshipPhase.RegimeConformity, ideologicalFriction: true);
                            Engine.AdjustHiddenStats(-1, 0, 3);
                            ConsumeSlotAndContinue();
                        }
                    }
                },
                Engine.SensoryHeat);
        }

        private void HandleBalconySleep()
        {
            Engine.AdjustHiddenStats(0, 0, 0, avoidanceDelta: 1);
            ui.ShowSubtitleBeat(
                "【阳台独处】\n又是一个无所事事的下午。你看着街上红黄电车开过又空着回来，直到影子把街道吞没，倒头睡去。",
                new List<ChoiceSpec>
                {
                    new ChoiceSpec { label = "睡到下一个日程", onSelected = ConsumeSlotAndContinue }
                },
                Engine.SensoryHeat);
        }

        private void ConsumeSlotAndContinue()
        {
            bool moreSlotsToday = Engine.SpendSlot();
            if (!moreSlotsToday)
            {
                if (Engine.CurrentDay >= 23)
                {
                    ResolveDay23Gate();
                    return;
                }
                // Advance cleanly across the 21-day summer arc (4-5 condensed leaps in vertical slice, reaching Day 23)
                int jump = Engine.CurrentDay < 9 ? 5 : Engine.CurrentDay < 17 ? 5 : (23 - Engine.CurrentDay);
                Engine.AdvanceToNextDay(Mathf.Max(1, jump));
            }
            vertigoDirector.SetPassiveDesaturation(Engine.ComputePassiveWorldDesaturation());
            OpenAlgiersCalendar();
        }

        private void ResolveDay23Gate()
        {
            EndingId earlyRoute = Engine.EvaluatePreBeachRoute();
            if (earlyRoute != EndingId.None)
            {
                if (earlyRoute == EndingId.DarkSea_2)
                {
                    // Route 2 climax with severe vertigo before fading into dark sea
                    vertigoDirector.SetVertigoTarget(0.95f);
                    ordealController.SetOrdealState(true, 0.30f, 0.85f, 0.08f, 1.5f);
                    ui.ShowSubtitleBeat(
                        "【崩溃绝望线 · 孤立无援的清醒】\n你彻底看穿了一切社会仪式的荒诞，却在盛夏阿尔及尔找不到哪怕一个真实的人间锚点。世界在眩晕中倾斜，你独自走向午夜漆黑的海浪……",
                        new List<ChoiceSpec>
                        {
                            new ChoiceSpec { label = "走入静默的黑海（进入终幕卷宗）", onSelected = () => FinishWithEnding(EndingId.DarkSea_2) }
                        },
                        0.95f);
                }
                else if (earlyRoute == EndingId.GreyParis_1B)
                {
                    vertigoDirector.SetPassiveDesaturation(0.95f);
                    ui.ShowSubtitleBeat(
                        "【平庸麻木线 · 阴冷巴黎】\n你彻底避开了海滩与失控的烈日，乖顺地登上开往阴雨巴黎的轮船。人群为你鼓掌，你却弄丢了所有的太阳与真实。",
                        new List<ChoiceSpec>
                        {
                            new ChoiceSpec { label = "合上灰白船票（进入终幕卷宗）", onSelected = () => FinishWithEnding(EndingId.GreyParis_1B) }
                        },
                        0.2f);
                }
                else
                {
                    vertigoDirector.SetPassiveDesaturation(1.0f);
                    ui.ShowSubtitleBeat(
                        "【平庸麻木线 · 永恒的周日】\n所有鲜艳的色彩从阿尔及尔褪成冷灰白。你坐在阳台椅子上，一天又一天机械地勾画着广播节目单，再也不问『为什么』。",
                        new List<ChoiceSpec>
                        {
                            new ChoiceSpec { label = "继续勾画下一个周日（进入终幕卷宗）", onSelected = () => FinishWithEnding(EndingId.EternalSunday_1A) }
                        },
                        0.15f);
                }
                return;
            }

            StartBeachStage();
        }

        private void StartBeachStage()
        {
            CurrentStage = GameStage.BeachClimax;
            SetZoneActive(vigil: false, algiers: false, beach: true, court: false);
            if (daySkyMaterial != null) RenderSettings.skybox = daySkyMaterial;
            if (mainDirectionalLight != null)
            {
                mainDirectionalLight.color = new Color(1f, 0.78f, 0.38f);
                mainDirectionalLight.intensity = 1.9f;
                mainDirectionalLight.transform.rotation = Quaternion.Euler(76f, -20f, 0f);
            }

            if (beachPlayerSpawn != null)
                playerController.TeleportTo(beachPlayerSpawn.position, beachPlayerSpawn.eulerAngles.y, 2f);
            playerController.SetControlMode(true, true);
            ordealController.SetOrdealState(true, 0.35f, 0.80f, 0.08f, 1.5f);
            vertigoDirector.SetBaseFov(66f);
            vertigoDirector.SetVertigoTarget(0.92f);

            bool canTrueEnding = Engine.CanReachTrueEndingOnBeach();
            var choices = new List<ChoiceSpec>();

            if (canTrueEnding)
            {
                choices.Add(new ChoiceSpec
                {
                    label = "【顶住烈日阻尼】你看清他正是老城认识的『穆萨』——狠狠甩掉眩晕，放下左轮走回海风",
                    isHypocriticalMask = false,
                    onSelected = () =>
                    {
                        ordealController.TriggerCatharsisBreak();
                        vertigoDirector.SetVertigoTarget(0f);
                        FinishWithEnding(EndingId.InvincibleSummer_4);
                    }
                });
            }

            choices.Add(new ChoiceSpec
            {
                label = "太阳灼烧着双眼，刀光如白刃刺来——沉重地扣下第一枪，接着又补了四枪",
                isHypocriticalMask = false,
                onSelected = () =>
                {
                    Engine.AddEvidence("E12_BEACH_SHOTS", "六月第23日 42°C 海滩", "在极度刺眼眩晕中扣下第一枪，停顿后连补四枪", "仿佛在敲响不幸之门上的四声沉重叩击——铁石心肠的蓄意补枪！", "法医与检察官");
                    StartPrisonCollapseAndTrial();
                }
            });

            string extraHint = canTrueEnding
                ? "\n<color=#00B4D8>（因你在老城见过穆萨且守住了本心，你第一次看清了这个被阳光遮蔽的具体的人。）</color>"
                : "";

            ui.ShowSubtitleBeat(
                $"【第 23 日 · 42°C 马松海滩烈日对峙】\n汗水灌进眼眶，赤红礁石前的青年举起折刀，迸出刺眼白金星芒。热浪如气墙般推拒你的每一步……{extraHint}",
                choices,
                0.98f);
        }

        private void StartPrisonCollapseAndTrial()
        {
            CurrentStage = GameStage.PrisonCollapseAndTrial;
            Engine.EnterPrisonCollapse(11);
            SetZoneActive(vigil: false, algiers: false, beach: false, court: true);
            if (daySkyMaterial != null) RenderSettings.skybox = daySkyMaterial;
            if (mainDirectionalLight != null)
            {
                mainDirectionalLight.color = new Color(1f, 0.85f, 0.56f);
                mainDirectionalLight.intensity = 1.45f;
                mainDirectionalLight.transform.rotation = Quaternion.Euler(46f, -52f, 0f);
            }

            if (courtPlayerSpawn != null)
                playerController.TeleportTo(courtPlayerSpawn.position, courtPlayerSpawn.eulerAngles.y, 10f);
            playerController.SetControlMode(false, true);
            ordealController.SetOrdealState(true, 0.4f, 0.72f, 0.04f, 1.2f);
            vertigoDirector.SetBaseFov(62f);
            vertigoDirector.SetVertigoTarget(0.22f);

            // Activate the Absurd Marionette Theater Stage! Player's own hands remain stringless.
            marionetteStage?.SetTheaterActive(true, 1.0f);

            _trialStep = 0;
            AdvanceTrialBeat();
        }

        private void AdvanceTrialBeat()
        {
            if (_trialStep == 0)
            {
                ui.ShowSubtitleBeat(
                    "【第二部 · 铁窗坍缩日历】\n十一个月过去，重罪法庭开庭。所有人都挂着银白提线，唯独你被告栏上的双手空无一物。",
                    new List<ChoiceSpec>
                    {
                        new ChoiceSpec
                        {
                            label = "步入木偶戏法庭",
                            onSelected = () =>
                            {
                                ui.HideCalendar();
                                _trialStep = 1;
                                AdvanceTrialBeat();
                            }
                        }
                    },
                    0.45f);

                // Brief Collapsed Prison Calendar beat
                ui.ShowCalendar(Engine, new List<CalendarCardSpec>
                {
                    new CalendarCardSpec
                    {
                        id = "PrisonTrial",
                        locationTitle = "铁窗坍缩日历：十一个月转瞬翻过 → 重罪法庭开庭",
                        npcTag = "点击步入木偶被告席",
                        summary = "海滩、餐馆、阳台均已被黑色铁栏锁死。庭审席上，顶棚的木偶提线正缓缓降下。",
                        accentColor = Palette.ProsecutorScarlet,
                        locked = false,
                        onSelect = () =>
                        {
                            ui.HideCalendar();
                            _trialStep = 1;
                            AdvanceTrialBeat();
                        }
                    }
                }, true);
                return;
            }

            if (_trialStep == 1)
            {
                vertigoDirector.SetVertigoTarget(0.38f);
                string spinSummary = Engine.Evidence.Count > 0
                    ? Engine.Evidence[0].prosecutorSpin
                    : "他在母亲葬礼后漠然无泪！";

                ui.ShowSubtitleBeat(
                    $"【提线木偶戏法庭 · 猩红绶带检察官咆哮】\n高空银线猛然拉起检察官指着你的手臂：『诸位陪审团！{spinSummary} 这名毫无灵魂的怪物为什么要开枪？！』",
                    new List<ChoiceSpec>
                    {
                        new ChoiceSpec
                        {
                            label = "诚实开口：『是因为太阳……太阳太刺眼了。』",
                            isHypocriticalMask = false,
                            onSelected = () =>
                            {
                                Engine.BlamedTheSunInCourt = true;
                                _trialStep = 2;
                                AdvanceTrialBeat();
                            }
                        },
                        new ChoiceSpec
                        {
                            label = "屈服演戏：扑在被告栏前痛哭，高喊自己有罪忏悔！",
                            isHypocriticalMask = true,
                            onSelected = () =>
                            {
                                Engine.WeptForJudge = true;
                                marionetteStage?.AttachStringsToPlayerHands(); // Silver strings drop and hook the player's own wrists!
                                FinishWithEnding(EndingId.MarionetteMask_3C);
                            }
                        }
                    },
                    0.85f,
                    silenceSeconds: 8.5f,
                    onSilence: () =>
                    {
                        Engine.RecordSilence("第二部 庭审", "面对动机质询彻底保持沉默", "狂妄拒绝为自己辩护的铁石心肠", "猩红绶带检察官");
                        _trialStep = 2;
                        AdvanceTrialBeat();
                    });
                return;
            }

            if (_trialStep == 2)
            {
                // Final Chaplain burst -> Starry night acceptance or isolated scapegoat
                if (nightSkyMaterial != null) RenderSettings.skybox = nightSkyMaterial;
                if (mainDirectionalLight != null)
                {
                    mainDirectionalLight.color = new Color(0.55f, 0.70f, 1.0f);
                    mainDirectionalLight.intensity = 0.65f;
                }
                marionetteStage?.SetTheaterActive(false);
                vertigoDirector.SetVertigoTarget(0.45f);

                ui.ShowSubtitleBeat(
                    "【死囚牢房 · 黎明前的神父】\n满堂哄笑后死刑判决已下。神父强行闯入牢房逼你仰望十字架祈祷救赎——此刻你压抑许久的阻尼彻底碎裂！",
                    new List<ChoiceSpec>
                    {
                        new ChoiceSpec
                        {
                            label = "【唯一爆发】一把揪住神父领口怒吼！挣脱一切谎言，向星空温柔的冷漠敞开心扉",
                            isHypocriticalMask = false,
                            onSelected = () =>
                            {
                                Engine.BurstAtChaplain = true;
                                ordealController.TriggerCatharsisBreak();
                                vertigoDirector.SetVertigoTarget(0f);
                                FinishWithEnding(Engine.EvaluateTrialEnding());
                            }
                        },
                        new ChoiceSpec
                        {
                            label = "不再争辩，沉默地独自面向墙壁等待黎明脚步声",
                            isHypocriticalMask = false,
                            onSelected = () =>
                            {
                                Engine.BurstAtChaplain = false;
                                vertigoDirector.SetVertigoTarget(0f);
                                FinishWithEnding(Engine.EvaluateTrialEnding());
                            }
                        }
                    },
                    0.45f);
            }
        }

        private void FinishWithEnding(EndingId ending)
        {
            ResolvedEnding = ending;
            CurrentStage = GameStage.JudicialDossier;
            playerController?.SetControlMode(false, false);
            ordealController?.SetOrdealState(false);
            ui?.ShowJudicialDossier(ending, Engine);
        }

        private void CheckLookAwayPenalty(string dayLabel, string speaker)
        {
            if (!_checkLookAway || playerController == null) return;
            float angle = playerController.CurrentLookAngleOffsetFrom(_activeSpeakerWorldPos);
            if (angle > 45f)
            {
                Engine.RecordLookAway(dayLabel, $"对话时将视线移开 {speaker} {angle:F0}° 看向别处", "连审视直视都不愿，心不在焉的轻蔑姿态", speaker);
            }
        }

        private void SetZoneActive(bool vigil, bool algiers, bool beach, bool court)
        {
            if (vigilRoot != null) vigilRoot.gameObject.SetActive(vigil);
            if (algiersRoot != null) algiersRoot.gameObject.SetActive(algiers);
            if (beachRoot != null) beachRoot.gameObject.SetActive(beach);
            if (courtRoot != null) courtRoot.gameObject.SetActive(court);
        }

        private string CurrentStageLabel()
        {
            switch (CurrentStage)
            {
                case GameStage.PrologueVigil: return "序章 · 马朗戈养老院 [1/2 抉择 · 沉默亦有效]";
                case GameStage.AlgiersBalconyCalendar: return $"第一部 · {Engine.GetDayWeekdayLabel()} · {Engine.CurrentTemperatureC}°C [Tab 打开日程]";
                case GameStage.BeachClimax: return "第23日 · 42°C 马松海滩 [1/2 抉择]";
                case GameStage.PrisonCollapseAndTrial: return "第二部 · 提线木偶戏法庭 [1/2 抉择]";
                default: return "";
            }
        }
    }
}
