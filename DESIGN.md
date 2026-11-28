# DESIGN.md — 《Outstander / 局外人》美术设计理念与视觉圣经（V6 Baseline）

> **权威状态**：已锁定（Route A 升级版：**野兽派无面石膏剧场 × 冷峻瘦长雕塑美学**）  
> **适用引擎**：Unity 6 (`6000.5.9f1`) · URP `17.5.0`  
> **3D 资产管线**：腾讯混元 3D Pro (`ai3d v20250513`) → 云端自动绑骨（`SubmitAutoRiggingJob`）→ 文生动作（`HY-Motion-1.0`）→ Blender 切面化后处理 → Unity Humanoid `SkinnedMeshRenderer`  
> **独立资产目录**：[`Docs/characters/`](./Docs/characters/)（15 个角色独立多视图 + 动作与蒙皮规范）、[`Docs/props/`](./Docs/props/)（10 个英雄道具独立多视图 + 挂点规范）  
> **总览概念图库**：[`Docs/ArtBible/Concepts/`](./Docs/ArtBible/Concepts/)

---

## 1. 核心美术设计哲学（Art Philosophy）

《Outstander》改编自阿尔贝·加缪（Albert Camus）的《局外人》（*L'Étranger*）。美术设计不是为了“复刻 1940 年代的写实老照片”，而是为了**把默尔索的第一人称感官世界具象化**：

1. **灼烈、冷漠而过饱和的感官世界（Fauvist Mediterranean Sun）**  
   在默尔索眼中，阿尔及尔的太阳、海浪、百叶窗、红黄电车和法庭上的光束比世俗道德更加真实且具压迫感。因此世界环境采用**野兽派高饱和地中海色块**（藏红花黄、珊瑚陶土、松石青、钴蓝百叶窗）与**深群青（`#10308C`）硬质投影**，形成极具舞台感与烈日灼烧感的几何世界。
2. **他人即面目模糊的冷白雕塑（Faceless Austere Plaster Mannequins）**  
   所有非玩家角色均为**无五官的冷白雪花石膏雕塑（`#DCE4EE` / `#6D82A8`）**。去除了眼球、嘴唇与俗套表情后，人物不再试图“讨好或煽情”，而是成为默尔索疏离视角下的一排排“电车对面打量陌生人的雕塑”与“法庭上的提线人偶”。
3. **瘦长、冷峻的雕塑比例（8.5–9 头身冷峻体态）**  
   参考贾科梅蒂（Giacometti）与莫迪利亚尼式的修长纵深美学，全员在保持原著体型差异（如塞莱斯特的圆腹、雷蒙的宽肩、自动人偶女人的娇小、检察官的细高）的前提下，整体采用**更瘦长、骨感、克制的 8.5–9 头身雕塑比例**，使人物在强光与长阴影下更具孤立、冷峻与纪念碑般的戏剧张力。
4. **“唯一特征色”视觉锚点与凝视驱动（Single HDR Signature Color-Pop）**  
   每个角色身上**严格只保留一处高饱和 HDR 特征色**（仅玛丽的条纹裙与雷蒙的蓝领带+紫红手绷带为既定双色特例）。这既是高辨识度剪影的视觉锚点，也是与 `GazeTracker`、`HiddenNarrativeEngine` 和**情绪眩晕系统（Emotional Vertigo）**联动的核心机制：
   - **常态**：地中海世界 100% 饱满艳丽。
   - **情绪眩晕 / 高潮（守灵酷热、海滩枪击、法庭定罪）**：通过全局着色器参数 `_GlobalWorldDesaturation`、`_GlobalSpatialSkew`、`_GlobalVertigoHighlight`，普通建筑墙面迅速褪色暗化为冷灰岩并发生透视倾斜，唯独**角色特征色（`SignatureAccentHDR`）与核心叙事物件（六角木棺、松石海面、刺眼刀光）逆势爆亮**。

---

## 2. 不可妥协的视觉红线（Visual Pillars & Non-Negotiables）

| 视觉维度 | 必须遵守的标准（DO） | 严格禁止的反模式（DON'T） |
| :--- | :--- | :--- |
| **线条与轮廓** | **零描边极净硬切面**（所有材质 `_OutlineWidth = 0.0`），完全靠高精度切面倒角、3 阶赛璐璐明暗与群青硬阴影拉开层次 | 禁止黑边/卡通粗描边、禁止线框叠加、禁止脏污 AO 涂抹 |
| **着色与法线** | 强制**平面硬切面（Flat Faceted Normals）**，配合 [`FacetedLowPolyLit.shader`](./Assets/_Project/Shaders/FacetedLowPolyLit.shader) 的屏幕空间 `ddx/ddy` 平坦法线与三阶受光 | 禁止在石膏角色与道具上使用平滑球面法线（会产生廉价塑料感） |
| **面部处理** | 保留眉骨、颧骨、鼻梁、下颌的干净几何雕刻折面（如雷蒙的扁拳击手鼻、佩雷斯的垂耳、塞莱斯特与门房的石膏白髭） | 严禁生成或绘制眼球、瞳孔、睫毛、嘴唇或写实皮肤毛孔 |
| **表面肌理** | 角色 100% 纯哑光石膏材质槽；场景仅在极少数标志性表面保留克制的几何纹样（如守灵室松石马赛克地砖、百叶窗格栅） | 禁止给石膏角色贴写实布料/皮肤 PBR 贴图，禁止高频噪点纹理 |
| **原著考据融合** | 以加缪《局外人》法文/中文原著服饰剪影为骨，以本作已锁定的戏剧特征色为魂 | 禁止无考据的奇幻/现代服饰（例如不要给自动人偶女人加机械齿轮，不要给检察官加现代眼镜腿） |

---

## 3. 官方色彩圣经与规范材质槽（Canonical Palette）

所有模型在 Blender 导出前必须使用以下冻结的材质槽名，由 [`OutstanderModelImporter.cs`](./Assets/_Project/Editor/OutstanderModelImporter.cs) 自动映射至 [`Palette.cs`](./Assets/_Project/Scripts/Visuals/Palette.cs) 生成的 URP 规范材质。

### 3.1 世界建筑与道具材质（`Outstander/FacetedLowPolyLit`）

| 材质槽名 | 色值 Hex | 视觉用途 | 眩晕抗抽色 (`_DesatResistance`) | 眩晕爆亮 (`_VertigoPopBoost`) |
| :--- | :--- | :--- | :---: | :---: |
| `Mat_SaffronWall` | `#F9BE44` | 守灵室/阿尔及尔藏红花黄墙面 | `0.00` | `0.00` |
| `Mat_CoralTerracotta` | `#F05B32` | 地中海珊瑚陶土立面、海滩赤岩 | `0.00` | `0.00` |
| `Mat_TerracottaDark` | `#B23224` | 暗陶土阴影建筑立面、法庭墙框 | `0.00` | `0.00` |
| `Mat_WarmPlaster` | `#F8D894` | 暖白石灰墙面、雷蒙草帽基底 | `0.00` | `0.00` |
| `Mat_WarmOchre` | `#EA9628` | 暖赭石拱廊、法庭木饰面 | `0.00` | `0.00` |
| `Mat_CreamStone` | `#FBF4E4` | 烈日石板路、电车轨道地面、节目册 | `0.00` | `0.00` |
| `Mat_TurquoiseTile` | `#00BBD6` | 守灵室/法庭松石绿釉面地砖 | `0.18` | `0.00` |
| `Mat_TurquoiseSea` | `#00BBD6` | 地中海松石海浪（海滩核心保留色） | `0.85` | `0.95` |
| `Mat_DeepOcean` | `#0B4AA6` | 深海面浪谷 | `0.65` | `0.55` |
| `Mat_CobaltShutter` | `#154DE0` | 标志性钴蓝百叶窗、蓝铅笔 | `0.78` | `0.75` |
| `Mat_TurquoiseShutter` | `#00BFA5` | 松石绿百叶窗 | `0.75` | `0.70` |
| `Mat_MahoganyWood` | `#A65419` | 法庭被告席/讲台/木偶十字架、折刀木柄 | `0.42` | `0.35` |
| `Mat_AmberCoffin` | `#EB8A1C` | 序章法式六角木棺（核心保留色） | `0.88` | `1.05` |
| `Mat_BrassGold` | `#EAB832` | 棺盖黄铜螺丝、牢房走廊灯罩 | `0.82` | `0.85` |
| `Mat_WroughtIron` | `#1E2028` | 阳台锻铁栏杆、牢房铁窗/铁床 | `0.20` | `0.00` |
| `Mat_PalmEmerald` | `#24BA52` | 棕榈叶 | `0.35` | `0.25` |
| `Mat_PalmTrunk` | `#8C4B1F` | 棕榈树干 | `0.00` | `0.00` |
| `Mat_SunGoldSand` | `#FFB32B` | 灼目金色海滩沙地 | `0.12` | `0.00` |
| `Mat_PrisonStone` | `#273E6E` | 终章牢房冷石墙 | `0.00` | `0.00` |
| `Mat_PrisonFloor` | `#10308C` | 终章牢房深蓝石地 | `0.00` | `0.00` |
| `Mat_Gunmetal` | `#2B3548` | 左轮手枪烤蓝枪身 | `0.65` | `0.00` |
| `Mat_RevolverGrip` | `#6B3818` | 左轮手枪胡桃木握把 | `0.65` | `0.00` |
| `Mat_ActorCoolWhite` | `#DCE4EE` | **全员雪花石膏冷白雕塑主体**（影色 `#6D82A8`） | `0.78` | `0.00` |
| `Mat_ActorCoolSlate` | `#8D9EB8` | **角色冷岩灰辅助块面**（鞋履、裤装、神甫法衣，影色 `#485B82`） | `0.78` | `0.00` |

> **标志性全局阴影色**：`UltramarineShadow = #10308C`（硬质铸影，不可漂白成普通灰影）。

### 3.2 角色与叙事 HDR 特征色材质（`Outstander/SignatureAccentHDR`）

| 材质槽名 | 色值 Hex | HDR 增益 | 归属角色 / 关键物件 |
| :--- | :--- | :---: | :--- |
| `Accent_NurseRed` | `#E60012` | `1.44` | 守灵女护士：平贴鼻梁的正红水平面绷带 |
| `Accent_ProsecutorScarlet` | `#9E0B0F` | `1.44` | 检察官斜绶带；庭长法袍翻领与袖口滚边 |
| `Accent_MarieOrange` | `#F57A1A` | `1.26` | 玛丽：横条纹夏裙（暖橙条） |
| `Accent_MarieCrimson` | `#D92328` | `1.28` | 玛丽：横条纹夏裙（猩红条） |
| `Accent_RaymondCobalt` | `#1D56E8` | `1.34` | 雷蒙钴蓝领带；佩雷斯钴蓝手帕；陪审员克制领带 |
| `Accent_RaymondMagenta` | `#D11760` | `1.40` | 雷蒙：生理右手紫红缠带 |
| `Accent_Canary` | `#F5D316` | `1.38` | 门房明黄咖啡杯与胸袋巾；自动人偶女人明黄钟形帽；老萨拉马诺狗绳与猎犬项圈 |
| `Accent_BossTerracotta` | `#F05B32` | `1.30` | 货运行老板：珊瑚陶土领带 |
| `Accent_MusaCyan` | `#00BBD6` | `1.32` | 海滩男子（Musa）：地中海松石青腰带 |
| `Accent_SunGold` | `#FFA51F` | `1.48` | 监狱神甫小号金十字；塞莱斯特腰间折叠餐巾；烈日圆盘 |
| `Accent_BladeWhite` | `#FFFDF5` | `1.55` | 海滩刺眼刀光星芒、棺盖高光、香烟余烬、热咖啡几何蒸汽 |
| `Accent_TramRed` / `Accent_TramGold` | `#D92328` / `#FFA51F` | `1.22` | 阿尔及尔复古有轨电车 |
| `Accent_SunShaftGold` / `Accent_WindowGlow` | `#FFE078` | `1.32` / `1.48` | 法庭斜射光束、牢房星夜窗光 |

---

## 4. 五大幕场景与英雄道具视觉基准

![五大幕场景与核心英雄道具视觉圣经](./Docs/ArtBible/Concepts/master_scenes_and_props.jpg)

| 幕次 | 场景基准概念图 | 核心色调与光影基调 | 关键焦点与眩晕锚点 |
| :--- | :--- | :--- | :--- |
| **序章 · 守灵室** | [`01_vigil_room.jpg`](./Docs/ArtBible/Concepts/Scenes/01_vigil_room.jpg) | 藏红花暖墙 × 钴蓝闭合百叶窗 × 松石几何马赛克地砖 × 顶部冷酷多面体白炽灯 | 琥珀六角木棺与黄铜螺丝、护士正红绷带、门房明黄咖啡杯 |
| **第一部 · 阿尔及尔街区** | [`02_algiers_street_hub.jpg`](./Docs/ArtBible/Concepts/Scenes/02_algiers_street_hub.jpg) | 珊瑚陶土与赭黄拱廊 × 翡翠棕榈 × 奶油白电车道 × 锐利深群青阴影 | 锻铁阳台与指间香烟、红金有轨电车、街角餐馆与群像特征色 |
| **第一部高潮 · 灼目海滩** | [`03_blinding_beach.jpg`](./Docs/ArtBible/Concepts/Scenes/03_blinding_beach.jpg) | 炽橙渐变烈日天穹 × 金沙 × 尖锐赤红海蚀岩 × 爆亮松石碎浪 | 左轮手枪冷金属切面、海滩男子松石腰带、纯白爆裂刀光 |
| **第二部 · 提线木偶法庭** | [`04_marionette_courtroom.jpg`](./Docs/ArtBible/Concepts/Scenes/04_marionette_courtroom.jpg) | 暗陶土壁柱 × 桃花心木被告席 × 深群青地面 × 窗格金色斜射光柱 | 悬空银色提线、9+ 头身高瘦检察官与猩红斜绶带、坐席石膏群像 |
| **终章 · 星夜牢房** | [`05_prison_cell_starry_night.jpg`](./Docs/ArtBible/Concepts/Scenes/05_prison_cell_starry_night.jpg) | 午夜靛蓝与冷岩灰石墙 × 铁栅高窗投射的银金星月光柱 × 门缝暖黄铜灯 | 窗外璀璨地中海星夜、深岩灰神甫与胸前唯一微光金十字 |
| **核心英雄道具（8 件）** | [`hero_props_sheet.jpg`](./Docs/ArtBible/Concepts/Props/hero_props_sheet.jpg) | 全部与角色拆件独立建模，避免手部粘连，确保骨骼动画自由持握/摘戴 | 左轮、黄咖啡杯、六角木棺、反光折刀、雷蒙草帽、佩雷斯毡帽与蓝手帕、节目册与蓝铅笔、庭长法帽与香烟 |

---

## 5. 全员 15 角色美术规格与原著考据（A-Pose 骨骼版）

![全员 15 角色 A-Pose 混元 3D 驱动三视图总览](./Docs/ArtBible/Concepts/master_cast_lineup_15.jpg)

> **统一建模标准**：全员采用 **A-Pose 站姿（双臂自然下斜约 40° 脱离躯干、双手空手张开、双脚微开着地）**，通过腾讯混元 3D 生成后再统一绑定 **Unity Humanoid 骨骼**，彻底取代旧版重复的 `*_Seated.fbx` 静态拆分资产（坐姿、行走、指控、擦汗均由骨骼动画与 `MarionetteBindings` 驱动）。

| 编号 | 角色（中/法） | 直立身高 | 骨骼 | 面数预算 | 瘦长体型与加缪原著服饰考据 | 唯一特征色槽 | 独立拆件道具 | A-Pose 基准三视图 |
| :---: | :--- | :---: | :---: | :---: | :--- | :--- | :--- | :--- |
| `01` | 玛丽 · 卡尔多纳 (*Marie Cardona*) | `1.68 m` | Humanoid | 4,800 | 8.5–9 头身瘦长泳者肩背、几何短发波波头、宽肩带浅 V 领及膝 A 字夏裙、平底皮凉鞋（I.2 / I.4） | `Accent_MarieOrange` + `Accent_MarieCrimson`（横条纹） | 周日白布裙与油布包（可选变体） | [`01_Marie.jpg`](./Docs/ArtBible/Concepts/Characters/01_Marie.jpg) |
| `02` | 守灵的女护士 (*L'infirmière*) | `1.70 m` | Humanoid | 4,500 | 瘦长静默站姿、1930s 法属阿尔及利亚白罩衫（七分袖、收腰、过膝）、脑后打结方形头巾（I.1） | `Accent_NurseRed`（**平贴鼻梁的水平正红绷带**） | 无 | [`02_Nurse.jpg`](./Docs/ArtBible/Concepts/Characters/02_Nurse.jpg) |
| `03` | 雷蒙 · 桑泰斯 (*Raymond Sintès*) | `1.70 m` | Humanoid | 4,800 | 紧凑但仍具雕塑骨感：宽方肩、粗颈、侧面可见扁平拳击手鼻、后梳发、卷袖衬衫与高腰褶裤（I.3 / I.6） | `Accent_RaymondCobalt`（领带）+ `Accent_RaymondMagenta`（**生理右手缠带**） | 扁顶草帽 `Prop_RaymondBoater` | [`03_Raymond.jpg`](./Docs/ArtBible/Concepts/Characters/03_Raymond.jpg) |
| `04` | 海滩上的男子 (*L'homme de la plage / Musa*) | `1.82 m` | Humanoid | 4,600 | 高挑清瘦、方正颧骨面、1930s 一体式机修连体工装（*bleu de chauffe*）卷至前臂（I.6） | `Accent_MusaCyan`（松石青腰带） | 反光折刀 `Prop_MusaKnife` | [`04_Musa.jpg`](./Docs/ArtBible/Concepts/Characters/04_Musa.jpg) |
| `05` | 老萨拉马诺 (*Le vieux Salamano*) | `1.70 m` | Humanoid | 4,600 | 枯瘦佝偻（上背前倾、颈部前探）、稀疏秃顶发缕、过膝旧长外套与窄裤（I.3） | `Accent_Canary`（腕部狗绳环，后处理校准至**右手**） | 牵绳连接至猎犬项圈 | [`05_Salamano.jpg`](./Docs/ArtBible/Concepts/Characters/05_Salamano.jpg) |
| `06` | 萨拉马诺的老猎犬 (*L'épagneul*) | 肩高 `0.37 m` | Generic 四足 | 3,200 | 瘦骨嶙峋、修长前伸的吻部与颈背、长垂折叠耳片、稀疏无毛的几何肋骨切面（I.3） | `Accent_Canary`（窄项圈与牵绳环） | 无 | [`06_SalamanoDog.jpg`](./Docs/ArtBible/Concepts/Characters/06_SalamanoDog.jpg) |
| `07` | 餐馆里的小个子女人 (*La petite femme automate*) | `1.54 m` | Humanoid | 4,500 | 娇小但脊柱极其笔直、微圆苹果脸切面、1930s 剪裁短外套与直筒裙，纯人形无机械结构（I.5 / II.3） | `Accent_Canary`（明黄钟形呢帽） | 广播节目册与蓝铅笔 `Prop_RadioBooklet` | [`07_RobotWoman.jpg`](./Docs/ArtBible/Concepts/Characters/07_RobotWoman.jpg) |
| `08` | 塞莱斯特 (*Céleste*) | `1.75 m` | Humanoid | 4,800 | 四肢仍遵循修长雕塑语法，但突出原著标志性的**大圆腹、全白浓髭**、卷袖工衫与过膝白围裙（I.3） | `Accent_SunGold`（左腰折叠餐巾） | 无 | [`08_Celeste.jpg`](./Docs/ArtBible/Concepts/Characters/08_Celeste.jpg) |
| `09` | 养老院门房 (*Le concierge*) | `1.72 m` | Humanoid | 4,600 | 比塞莱斯特更瘦直、64 岁整洁勤务马甲与短围身、**细白小胡子**（I.1） | `Accent_Canary`（胸袋巾，呼应明黄咖啡杯） | 明黄珐琅咖啡杯 `Prop_CanaryMug` | [`09_Caretaker.jpg`](./Docs/ArtBible/Concepts/Characters/09_Caretaker.jpg) |
| `10` | 托马 · 佩雷斯 (*Thomas Pérez*) | `1.64 m` | Humanoid | 4,800 | 孱弱瘦削、微前倾、原著核心特征：**明显下垂大耳、过大白衬衫领口配极小领结、鞋面堆褶长裤**（I.1） | `Accent_RaymondCobalt`（左胸袋钴蓝手帕） | 宽檐软毡帽 `Prop_PerezHat` | [`10_Perez.jpg`](./Docs/ArtBible/Concepts/Characters/10_Perez.jpg) |
| `11` | 货运行老板 (*Le patron*) | `1.80 m` | Humanoid | 4,600 | 高挺刻板的办公室姿态、后梳发、清晰的双排扣翻领与双列纽扣浮雕西装（I.1 / I.5） | `Accent_BossTerracotta`（珊瑚陶土领带） | 办公室卷宗夹（可选） | [`11_Boss.jpg`](./Docs/ArtBible/Concepts/Characters/11_Boss.jpg) |
| `12` | 检察官 (*Le procureur*) | `1.94 m` | Humanoid | 5,200 | **全员最高最瘦长（9.2 头身压迫感）**、长椭圆头颅、**无镜腿夹鼻小圆镜（pince-nez）**、白色折褶领片与及踝法袍（II.3） | `Accent_ProsecutorScarlet`（深猩红宽斜绶带） | 无 | [`12_Prosecutor.jpg`](./Docs/ArtBible/Concepts/Characters/12_Prosecutor.jpg) |
| `13` | 庭长 (*Le président de la cour*) | `1.78 m` | Humanoid | 5,000 | 较检察官敦实威严、小巧圆润光头、宽袖重垂法袍与白色司法领带（II.3） | `Accent_ProsecutorScarlet`（法袍翻领与宽袖口猩红滚边） | 庭长无檐法帽 `Prop_JudgeToque` | [`13_Judge.jpg`](./Docs/ArtBible/Concepts/Characters/13_Judge.jpg) |
| `14` | 陪审员 (*Un juré*) | `1.76 m` | Humanoid | 4,200 | 刻意保持瘦长而无个性的对称感：单排扣朴素西装、普通偏分头（群像复用母型，II.3） | `Accent_RaymondCobalt`（极克制的窄领带） | 无 | [`14_Juror.jpg`](./Docs/ArtBible/Concepts/Characters/14_Juror.jpg) |
| `15` | 监狱神甫 (*L'aumônier*) | `1.84 m` | Humanoid | 4,800 | 高瘦、溜肩、着重雕刻原著强调的**修长有力手指与指节**、深岩灰及踝高领神甫法衣（II.5） | `Accent_SunGold`（胸前小号平面金十字） | 无 | [`15_Chaplain.jpg`](./Docs/ArtBible/Concepts/Characters/15_Chaplain.jpg) |

> **第一人称主角默尔索（Meursault FP Hands）**：沿用瘦长冷白石膏手部美学（`Mat_ActorCoolWhite_FP` + `Mat_ActorCoolSlate_FP` 袖口，零描边，`_SkewFactor = 0.20`），配独立骨骼以支持抽烟、握杯、持左轮与海滩眩晕抬手挡光动作。

---

## 6. 3D 资产生产与 Unity 6 集成管线（对齐腾讯云 `ai3d v20250513` 官方规范）

```mermaid
flowchart LR
    A["独立资产目录<br/>Docs/characters/<id>/views/<br/>Docs/props/<id>/views/"] --> B["Tencent Hunyuan 3D Pro<br/>SubmitHunyuanTo3DProJob<br/>(Model 3.0/3.1 · Geometry)"]
    B --> C["云端自动绑骨与蒙皮<br/>SubmitAutoRiggingJob<br/>(InputFile3D · A-Pose 空手)"]
    C --> D["文生骨骼动画<br/>SubmitHunyuanTo3DMotionJob<br/>(HY-Motion-1.0 · <=128字)"]
    D --> E["blender_postprocess.py<br/>校准身高 · 减面 3k-6k · 强制硬切面<br/>分配 Mat_ActorCoolWhite & Accent_*"]
    E --> F["Blender QA 预览<br/>视觉核对原著特征与轮廓"]
    F --> G["Unity 6 URP 导入<br/>OutstanderModelImporter.cs<br/>Humanoid Avatar + Canonical Materials"]
    G --> H["SculptedActorBuilder &<br/>MarionetteBindings<br/>HumanBodyBones 驱动站坐/动作/提线"]
```

### 6.1 腾讯云官方多视图、绑骨与动作输入硬规范
- **严禁合图输入**：所有角色与道具均按单主体拆分为独立单视角 `1024×1024` PNG 存放在 `Docs/characters/<id>/views/` 与 `Docs/props/<id>/views/` 中（单图 `128..5000px`，总原图体积 `<= 6 MB` 以满足 Base64 `<= 8 MB` 上限）。
- **视角映射**：正面图传 `ImageBase64`，辅助视角传 `MultiViewImages`：`Model 3.0` 支持 `left / right / back`；`Model 3.1` 额外支持 `top / bottom / left_front / right_front`（适合需要顶视图的英雄道具如木棺、草帽、电车、吊灯）。
- **自动绑骨与蒙皮（`SubmitAutoRiggingJob`）**：人形严格 A-Pose 空手无武器/帽饰；四足猎犬支持自动绑骨但**不可传 `MotionType`**（四足动画由 Blender 骨架手 K）。
- **文生骨骼动画（`HY-Motion-1.0`）**：每个角色的动作剧本与 `<= 128` 字符标准 Prompt 均沉淀在各自目录的 `spec.yaml` 与 `motions.md` 中，直接重定向至 `SubmitAutoRiggingJob` 返回的带骨架 FBX。

### 6.1 资产交付技术规格（Hard Constraints）

- **坐标系与缩放**：Unity 规范（`+Y` 朝上、`+Z` 为人物正面朝向、脚底中点严格落在 `(0, 0, 0)`、Scale `1.0`、单位米）。
- **面数预算**：
  - 人形主角/重要 NPC：**4,200 – 5,200 三角面**
  - 四足动物（猎犬）：**2,800 – 3,500 三角面**
  - 英雄近景道具（左轮、咖啡杯、木棺）：**900 – 3,200 三角面**
  - 第一人称双手：**2,500 – 4,000 三角面 / 双**
- **材质槽与贴图**：
  - 角色与英雄道具**禁止内嵌多余 AI 漫反射贴图**（仅保留干净的规范材质槽 `Mat_*` / `Accent_*`），由 Unity 端统一注入 `FacetedLowPolyLit` / `SignatureAccentHDR`。
- **骨骼与 `MarionetteBindings` 升级约定**：
  - 全部 14 个人形 FBX 在 Unity `ModelImporter` 中配置 `animationType = Human`（自动生成 Avatar）。
  - `SculptedActorBuilder.cs` 改造为优先从 `Animator.GetBoneTransform(...)` 绑定：
    - `headAnchor` ← `HumanBodyBones.Head`
    - `leftShoulderAnchor` / `rightShoulderAnchor` ← `LeftUpperArm` / `RightUpperArm`
    - `leftWristAnchor` / `rightWristAnchor` ← `LeftHand` / `RightHand`
    - 同时保留对旧版刚体子层级（`HeadGroup` / `RightArmGroup`）的向后兼容兜底。
  - 坐姿角色不再依赖单独的 `*_Seated.fbx`，而是通过共用的人形 `AnimatorController` 切换 `Idle_Standing` / `Idle_Seated` / `Court_Accuse` / `Walk` 状态，并由 `MarionetteCourtStage` 在 `LateUpdate` 叠加定格提线微抖。

---

## 7. 已知单图微调备忘（给 3D 后处理阶段）

在批量生成与 Blender 精修时，注意以下 3 条视觉校验记录（已同步写入 [`roster_manifest.yaml`](./Tools/Hunyuan3D/roster_manifest.yaml)）：
1. **`05_Salamano`**：参考图正/背视图中明黄狗绳环偏在左手腕，Blender 分槽赋色时统一调整到**生理右手腕**（与 `Char_SalamanoDog` 右侧牵引点对接）。
2. **`12_Prosecutor`**：在 Blender 后处理阶段微调纵横比（约 `Y × 1.06` / `XZ × 0.94`），确保检察官在法庭上呈现出全员最具压迫感的 **9.2 头身修长瘦削剪影**，并确认无镜腿夹鼻圆镜与猩红斜绶带清晰分件。
3. **侧视图朝向**：`10_Perez` 与 `11_Boss` 的中间侧视图朝右（`view_order: [front, right, back]`），其余 12 个人形中间侧视图朝左（`view_order: [front, left, back]`），`06_SalamanoDog` 为 `[left, front, back]`——`hy3d_client.py batch` 已按此精确映射，严禁手动覆盖错位。
