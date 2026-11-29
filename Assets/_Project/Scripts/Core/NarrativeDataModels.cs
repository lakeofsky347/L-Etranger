using System;
using System.Collections.Generic;
using UnityEngine;

namespace Outstander.Core
{
    /// <summary>
    /// Pure C# data container for physical 3D world inspections triggered by [E].
    /// </summary>
    [Serializable]
    public class WorldInspectionData
    {
        public string interactId;
        public string sensoryLine;
        public string evidenceId;
        public string evidenceDay;
        public string objectiveAction;
        public string prosecutorSpin;
        public string witnessName;
        public int lucidityDelta;
        public int tetherDelta;
        public int maskDelta;
        public int avoidanceDelta;
        public bool triggersCigaretteDraw;
        public bool opensCalendar;
        public bool startsBeachConfrontation;
        public bool marksDrankCoffeeAtVigil;
        public bool marksSmokedAtVigil;
    }

    /// <summary>
    /// Pure C# data container for Algiers street event cards and P5 map pins.
    /// </summary>
    [Serializable]
    public class AlgiersEventMeta
    {
        public string id;
        public string npcName;
        public string landmarkTitle;
        public string summary;
        public bool isMilestone;
        public bool isLocked;
        public string lockedReason;
    }

    /// <summary>
    /// Original, terse Camusian zero-degree Chinese literary prose bank (V2.3 · 18-Day Canonical Edition).
    /// Cool, tactile, sensory, natural Chinese literary voice stripped of melodrama.
    /// </summary>
    public static class CamusNarrativeBank
    {
        public static string NormalizeAlgiersEventId(string rawId)
        {
            if (string.IsNullOrEmpty(rawId)) return "";
            string key = rawId.Trim().ToLowerInvariant();
            if (key.StartsWith("event_")) key = key.Substring(6);

            switch (key)
            {
                case "marie": return "marie";
                case "celeste": return "celeste";
                case "robot":
                case "robotwoman":
                case "robot_woman": return "robot";
                case "salamano": return "salamano";
                case "raymond": return "raymond";
                case "boss": return "boss";
                case "balcony":
                case "balconysleep":
                case "balcony_sleep": return "balcony";
                default: return key;
            }
        }

        public static bool IsAlgiersEventId(string rawId)
        {
            string norm = NormalizeAlgiersEventId(rawId);
            return norm == "marie"
                || norm == "celeste"
                || norm == "robot"
                || norm == "salamano"
                || norm == "raymond"
                || norm == "boss"
                || norm == "balcony";
        }

        public static string GetDayTransitionSubline(int day, int tempC)
        {
            switch (day)
            {
                case 3: return "睡足了十二个小时，地中海的晨风还带着一点清凉。";
                case 4: return "玛丽一早去探望姑妈了。房间安静，漫长的星期天刚刚开始。";
                case 5: return "又到周一。货运行吊机轰鸣，中午和埃马纽埃尔追着卡车跑去吃饭。";
                case 6: return "热气从石板缝里一点点渗出来，街道刚从午休里醒来。";
                case 7: return "海港货轮拉响低沉的汽笛，树影缩在珊瑚色墙根下。";
                case 8: return "午后起了一阵干热的风，蝉鸣在法桐枝叶间断断续续。";
                case 9: return "周五傍晚，街角飘来手风琴声与油炸沙丁鱼的味道。";
                case 10: return "盛夏周末。不用核对提单，今天白天和傍晚都有空闲。";
                case 11: return "气温升至 37°C，正午的砖墙晒得发烫，楼道里隐约传来争吵声。";
                case 12: return "电话里约好了本周日去马松的海边木屋——距离周日还有六天。";
                case 13: return "街坊们还在低声议论周日警车停在楼下的事。";
                case 14: return "百叶窗缝里的日光发白，空气沉得像沾了水。";
                case 15: return "四十度。空气像一块烘热的铁皮压在屋顶上。";
                case 16: return "海面与天空之间没有一丝风，蝉鸣把午后拉得很长。";
                case 17: return "明天就是周日。气温逼近 41°C，今天全城的人似乎都在外头走动。";
                default: return $"气温达到 {tempC}°C，海面与天空之间没有一丝风。";
            }
        }

        public static string GetBalconySolitudeLine(int day, bool clockworkAssimilated = false)
        {
            if (clockworkAssimilated)
            {
                return "【阳台 · 广播时刻表】\n你端正地坐在木椅上，用削尖的铅笔在节目表上逐行画钩：十八点轻音乐，十九点新闻，二十点半熄灯。太阳照在墙上，却不再觉得刺眼。";
            }

            if (day <= 6)
            {
                return "【阳台独处 · 微风与电车】\n你把木椅反过来坐，手臂搭在微烫的铁艺栏杆上。两辆红黄电车叮当驶过珊瑚色街面，街灯亮起时，房间里已经完全黑了。";
            }
            if (day <= 10)
            {
                return "【阳台独处 · 旧报与香烟】\n你剪下一段旧报纸里的浴盐广告夹进笔记本，慢慢抽完两支烟。楼下饭菜和茴香酒的气味散掉后，天色转成深紫。";
            }
            if (day <= 13)
            {
                return "【阳台独处 · 傍晚街影】\n人行道上散步的家庭成群走过，又成群折返。你一直看到最后一家杂货铺哗啦拉下卷帘门，海风才带来一丝凉意。";
            }
            if (day <= 16)
            {
                return "【阳台独处 · 酷暑热浪】\n热风贴着砖墙往上爬，栏杆晒得烫手。楼下卖冰水的小贩扯着沙哑嗓子走过，街影被午后三点的太阳压成一条细线。";
            }
            return "【阳台独处 · 决断前夜】\n四十一度的余热久久不散。远处海港的灯火在水面上晃成碎片，明天就是周日了。";
        }

        public static bool TryGetInspection(string interactId, int currentDay, int tempC, bool canTrueEnding, out WorldInspectionData data)
        {
            data = null;
            if (string.IsNullOrEmpty(interactId)) return false;

            switch (interactId)
            {
                case "vigil_coffin":
                    data = new WorldInspectionData
                    {
                        interactId = interactId,
                        sensoryLine = "【物理观察 · 棺木与螺丝】\n木漆刷得发亮，盖板边缘露出四枚未拧紧的银色螺丝。白炽灯照在上面，反射出干涩的白点，空气里有淡淡的松木油味。",
                        evidenceId = "INSP_COFFIN_BOLTS",
                        evidenceDay = "第1日 守灵夜",
                        objectiveAction = "凑近端详未拧紧的棺木螺丝与松木漆面，神色平静",
                        prosecutorSpin = "面对生母灵柩却像验收家具一般打量螺丝，冷血得令人发指！",
                        witnessName = "养老院看门人",
                        lucidityDelta = 1
                    };
                    return true;

                case "vigil_coffee":
                    data = new WorldInspectionData
                    {
                        interactId = interactId,
                        sensoryLine = "【物理观察 · 亮黄热咖啡杯】\n搪瓷杯壁烫手，表面浮着一层薄薄的奶皮。你抿了一口，温热顺着喉咙滑下去，长途颠簸带来的困意稍稍退了些。",
                        evidenceId = "INSP_VIGIL_COFFEE",
                        evidenceDay = "第1日 守灵夜",
                        objectiveAction = "端起看门人的黄色搪瓷杯喝了一口热牛奶咖啡",
                        prosecutorSpin = "守灵当晚便津津有味地享用牛奶咖啡，全无丧母之痛！",
                        witnessName = "养老院看门人",
                        marksDrankCoffeeAtVigil = true
                    };
                    return true;

                case "vigil_shutter":
                    data = new WorldInspectionData
                    {
                        interactId = interactId,
                        sensoryLine = "【物理观察 · 钴蓝百叶窗】\n木条摸上去还留着午后的余热。窗缝外是泛白的天空和山坡上的柏树，几只蝇虫贴着玻璃低低地嗡响。",
                        evidenceId = "INSP_VIGIL_SHUTTER",
                        evidenceDay = "第1日 守灵夜",
                        objectiveAction = "推开百叶窗缝感受室外的暑气与光线",
                        prosecutorSpin = "在灵堂里心不在焉地张望窗外，急着逃离母亲身边！",
                        witnessName = "养老院院友",
                        lucidityDelta = 1
                    };
                    return true;

                case "vigil_nurse":
                    data = new WorldInspectionData
                    {
                        interactId = interactId,
                        sensoryLine = "【物理观察 · 守灵护士】\n她坐在椅背笔直的位置上织着毛线。整张冷灰白的脸上，横贯鼻梁的正红色绷带格外醒目，除此之外听不见一点多余的声响。",
                        evidenceId = "INSP_VIGIL_NURSE",
                        evidenceDay = "第1日 守灵夜",
                        objectiveAction = "安静注视守灵护士脸上的正红绷带与毛线针的节奏",
                        prosecutorSpin = "在灵堂中不看遗体，反倒一直盯着陌生护士的绷带走神！",
                        witnessName = "马朗戈护士",
                        lucidityDelta = 1
                    };
                    return true;

                case "algiers_railing":
                    data = new WorldInspectionData
                    {
                        interactId = interactId,
                        sensoryLine = $"【物理观察 · 铁艺栏杆 · {tempC}°C】\n栏杆被晒得发烫。楼下红黄电车正叮当驶过珊瑚色立面，穿条纹裙的玛丽、餐馆门前的礼帽女人都在烈日里走动。"
                    };
                    return true;

                case "algiers_table":
                    data = new WorldInspectionData
                    {
                        interactId = interactId,
                        sensoryLine = "【物理观察 · 香烟与旧报】\n你敲出一支烟点上，辛辣的烟草味混进咸湿的海风。烟灰落在褪色的旧报纸上，风一吹就散了。",
                        triggersCigaretteDraw = true
                    };
                    return true;

                case "algiers_calendar":
                    data = new WorldInspectionData
                    {
                        interactId = interactId,
                        sensoryLine = "翻开桌上的六月街区日程地图。",
                        opensCalendar = true
                    };
                    return true;

                case "belcourt_cinema":
                    data = new WorldInspectionData
                    {
                        interactId = interactId,
                        sensoryLine = $"【贝尔库尔 · 费尔南德尔滑稽影院 · {tempC}°C】\n装饰艺术风门廊下贴着褪色的滑稽电影海报，售票亭玻璃沾着海盐水雾。黑暗里的笑声与爆米花味离正午的烈日只有一门之隔。",
                        lucidityDelta = 1
                    };
                    return true;

                case "belcourt_raft":
                    data = new WorldInspectionData
                    {
                        interactId = interactId,
                        sensoryLine = "【贝尔库尔 · 西港海滨浴场与浮筏】\n木栈桥下的松石绿海水轻轻拍打桩柱，晒得发白的浮木筏在浪里一起一伏。那块晒烫的木板与玛丽湿漉漉的头发一样，沾着干净的盐味。",
                        tetherDelta = 1
                    };
                    return true;

                case "belcourt_newsstand":
                    data = new WorldInspectionData
                    {
                        interactId = interactId,
                        sensoryLine = "【贝尔库尔 · 街角八角报刊亭】\n铁皮亭檐下叠着《阿尔及尔晚报》与电台节目单。墨香混着晒热的纸味，头版仍是无关紧要的航运消息与浴盐广告。",
                        lucidityDelta = 1
                    };
                    return true;

                case "belcourt_fountain":
                    data = new WorldInspectionData
                    {
                        interactId = interactId,
                        sensoryLine = $"【贝尔库尔 · 街角石砌饮水泉 · {tempC}°C】\n四根黄铜细管淌下清凉的水线，石槽边缘被手掌磨得发亮。你俯身掬了一捧水拍在后颈，暑气短暂退开了两秒。",
                        lucidityDelta = 1
                    };
                    return true;

                case "belcourt_grocer":
                    data = new WorldInspectionData
                    {
                        interactId = interactId,
                        sensoryLine = "【贝尔库尔 · 街角杂货铺】\n条纹遮阳篷下码着成箱柑橘、橄榄与粗盐，头顶黄铜天平微微晃动。到了傍晚，老板娘便会哗啦拉下松石绿铁卷帘。",
                        tetherDelta = 1
                    };
                    return true;

                case "belcourt_crane":
                    data = new WorldInspectionData
                    {
                        interactId = interactId,
                        sensoryLine = "【贝尔库尔 · 东港货运吊机码头】\n黑色铸铁桁架吊臂斜指向海面，铁钩悬在木箱与蒸汽轮船之间。每天下午，提单、汗水与港口的煤烟都汇在这片码头上。",
                        lucidityDelta = 1
                    };
                    return true;

                case "belcourt_kerosene":
                    data = new WorldInspectionData
                    {
                        interactId = interactId,
                        sensoryLine = "【贝尔库尔 · 老城拱桥与煤油壁灯】\n窄巷上方跨着石拱桥与彩布晾衣绳，右墩铁架上挂着一盏玻璃煤油灯。白昼里它安静无声，入夜后却是老城深处唯一发黄的光点。",
                        tetherDelta = 1
                    };
                    return true;

                case "belcourt_busstop":
                    data = new WorldInspectionData
                    {
                        interactId = interactId,
                        sensoryLine = "【贝尔库尔 · 里昂街电车与海滩巴士站】\n铸铁候车棚里贴着发黄的班次表：红黄电车穿过城南，城郊巴士周日一早直抵马松海滩。马路对面树影深处，总有人靠墙静静抽烟。",
                        lucidityDelta = 1
                    };
                    return true;

                case "beach_spring":
                    data = new WorldInspectionData
                    {
                        interactId = interactId,
                        sensoryLine = canTrueEnding
                            ? "【海滩泉眼 · 煤油灯下的记忆】\n滚烫的空气压得胸口发紧，可就在白光即将吞没视线的一瞬，老城港口那盏摇晃的煤油灯从记忆深处浮了上来——阴影里那个眼神戒备的年轻人不是模糊剪影，而是那晚替老萨拉马诺照亮石阶的穆萨！"
                            : "【海滩泉眼 · 白金刀芒】\n你只想到那块礁石后的阴凉与泉水。刚迈出一步，对面青年抽出折刀，四十二度的烈日瞬间在刀刃上炸成一根刺进瞳孔的白刃。",
                        startsBeachConfrontation = true
                    };
                    return true;

                case "court_dock":
                    data = new WorldInspectionData
                    {
                        interactId = interactId,
                        sensoryLine = "【物理观察 · 木质被告栏】\n红木栏杆被掌心焐得潮热。抬头望去，法官、检察官与陪审团的肩颈都绷着银白提线，唯独你垂在栏杆上的双手空无一物。",
                        evidenceId = "INSP_COURT_DOCK",
                        evidenceDay = "第二部 庭审",
                        objectiveAction = "握着被告栏木沿，抬头观察法庭众人与自己空无一物的双手",
                        prosecutorSpin = "站在被告席上东张西望，对司法威严毫无敬畏！",
                        witnessName = "法庭书记官",
                        lucidityDelta = 1
                    };
                    return true;

                case "prison_window":
                    data = new WorldInspectionData
                    {
                        interactId = interactId,
                        sensoryLine = "【物理观察 · 高窗外的地中海夜空】\n铁栏之外是一整片深蓝星海。夜风把海港的咸味、汽笛的余韵和夏夜草木的气息送进石室，空气终于不再烫手。",
                        lucidityDelta = 1,
                        tetherDelta = 1
                    };
                    return true;

                default:
                    return false;
            }
        }

        public static string GetPhaseDisplayLabel(RelationshipPhase phase)
        {
            switch (phase)
            {
                case RelationshipPhase.Initial: return "擦肩未深交";
                case RelationshipPhase.Familiar: return "日常相熟";
                case RelationshipPhase.IntimateFriction: return "暗流渐起";
                case RelationshipPhase.MilestoneUnlocked: return "临近转折";
                case RelationshipPhase.AuthenticBond: return "真实羁绊";
                case RelationshipPhase.FalseEngagement: return "违心敷衍（假面裂痕）";
                case RelationshipPhase.HeartbrokenDistance: return "冷漠疏离（心碎远去）";
                case RelationshipPhase.ViolentComplicity: return "暴力共谋（替写设局信）";
                case RelationshipPhase.ColdRupture: return "冷静决裂";
                case RelationshipPhase.NumbBystander: return "麻木旁观";
                case RelationshipPhase.ClockworkAssimilation: return "发条同化（时间表囚徒）";
                case RelationshipPhase.RegimeConformity: return "顺从体制（巴黎假面）";
                case RelationshipPhase.PoliteDistance: return "礼貌疏离（客套止步）";
                default: return phase.ToString();
            }
        }

        public static string GetEndingEpigraph(EndingId ending)
        {
            switch (ending)
            {
                case EndingId.EternalSunday_1A:
                    return "阿尔及尔的珊瑚墙与深蓝海面褪成均匀的灰白。你按格勾完所有电台节目，不再觉得炎热，也不再记得太阳的重量。";
                case EndingId.GreyParis_1B:
                    return "轮船鸣笛离港，岸上的人为你体面的前程鼓掌。你戴稳了不会出错的笑容，把烈日与海盐留在了身后。";
                case EndingId.DarkSea_2:
                    return "一切虚饰都在酷暑里剥落，却没有任何人的声音留在你掌心。夜潮安静地漫过石阶，你独自步入深蓝无声的水面，将白昼的喧嚣归还给潮汐。";
                case EndingId.GentleIndifference_3A:
                    return "面对神父的最后一声呐喊掏空了所有滞重与虚妄。你第一次向这片星海与世界温柔的冷漠彻底敞开心扉，感到自己曾经幸福，如今依然幸福。";
                case EndingId.IsolatedScapegoat_3B:
                    return "你没有撒谎，也没有向任何人伸手。庭审像一场与你无关的戏迅速落幕，唯有石墙与黎明前的脚步声陪你走到尽头。";
                case EndingId.MarionetteMask_3C:
                    return "当你按着他们的剧本顺从落泪，两根银白提线从穹顶垂下，精准扣住你的手腕。掌声响起，你终于成了他们满意的同类。";
                case EndingId.ThreeYearsLight_3D:
                    return "三位亲友笨拙而诚恳的证词终究撬动了那台生锈的机器。三年后清晨的铁门缓缓打开，海风、玛丽、塞莱斯特与老萨拉马诺等在阳光里——你仰头望向澄澈的地中海晴空，旧日已付清代价，人生重新开始。";
                case EndingId.InvincibleSummer_4:
                    return "你扛过了整整二十五秒令人窒息的四十二度热浪。你认出了石影中具体的穆萨，压下发颤的手腕垂下左轮，走回海风、玛丽与阿尔及尔的人群——在盛夏最灼热的深处，你亲手触碰到了不可战胜的夏天。";
                default:
                    return "卷宗尚未归档。";
            }
        }

        public static string GetInspectedObjectLabel(string id)
        {
            switch (id)
            {
                case "vigil_coffin": return "守灵室棺木与螺丝";
                case "vigil_coffee": return "看门人的亮黄咖啡杯";
                case "vigil_shutter": return "钴蓝百叶窗";
                case "vigil_nurse": return "正红绷带守灵护士";
                case "algiers_railing": return "二楼阳台铁艺栏杆";
                case "algiers_table": return "阳台香烟与旧报";
                case "algiers_calendar": return "阿尔及尔六月日程图";
                case "belcourt_cinema": return "费尔南德尔滑稽影院";
                case "belcourt_raft": return "西港浴场栈桥与浮筏";
                case "belcourt_newsstand": return "街角八角报刊亭";
                case "belcourt_fountain": return "街角石砌饮水喷泉";
                case "belcourt_grocer": return "街角柑橘杂货铺";
                case "belcourt_crane": return "东港货运吊机码头";
                case "belcourt_kerosene": return "老城拱桥与煤油壁灯";
                case "belcourt_busstop": return "里昂街电车与巴士站";
                case "beach_spring": return "42°C海滩礁石泉眼";
                case "court_dock": return "红木被告栏";
                case "prison_window": return "死囚牢房星空铁窗";
                default: return id;
            }
        }
    }
}
