# Outstander 3D 资产双引擎全量生产执行方案（Tripo 3,200 积分 + 腾讯云混元 3D 240 积分）

> **状态**：已获用户确认，供主对话直接读取执行  
> **视觉基准**：严格遵守 [`DESIGN.md`](../DESIGN.md)（Route A：野兽派无面石膏剧场 × 8.5–9 头身瘦长冷峻雕塑，零描边硬切面）与 [`CLAUDE.md`](../CLAUDE.md)  
> **统一后处理底座**：所有来自 Tripo 或腾讯云的 GLB/FBX **统一经过** [`Tools/Hunyuan3D/blender_postprocess.py`](../Tools/Hunyuan3D/blender_postprocess.py) 进行身高归零、平面硬切面减面与规范材质槽映射（`Mat_ActorCoolWhite` / `Mat_ActorCoolSlate` / `Accent_*`），确保双引擎产出 100% 视觉同源。

---

## 1. 当前资产进度与双平台预算盘点

- **已完成样板**：`01_Marie`（腾讯云 Pro 3.0 多视图模型 + 28 骨自动绑骨 + `Marie_Sit_CourtGallery` 动作重定向 + Blender 水平刀切直条纹 QA 验收，暂存于 `Tools/Hunyuan3D/output/01_Marie/`）。
- **待生产资产**：**14 个剩余角色**（13 个人形 + 1 只四足老猎犬）+ **10 件核心英雄道具** + **全员共享 Humanoid 骨骼动作库**。
- **可用积分池**：
  - **Tripo Studio MCP**：**3,200 积分**（主力生产线：覆盖绝大多数角色建模、全员 Unity 规范自动绑骨、手持/穿戴道具、基础动作与抽卡冗余）。
  - **腾讯云混元 3D（`ai3d v20250513`）**：**240 积分**（特种攻坚队：3 件强依赖 `top` 顶视图的大型英雄道具 + 2–3 个高光特写角色 A/B 兜底 + 关键中文文学动作采集）。

> **注**：Tripo 积分消耗引用本地 `tripo-studio-mcp` 文档参考值（`credit-rules.md`），实际扣费与订阅权限（多视图权限、月度导出配额）以 Step 1 首测实测为准；腾讯云调用时**务必省略 `FaceCount` 参数**，使 Pro 多视图成本从 40 积分降至 **30 积分/个**（`Normal 20 + MultiView 10`）。

---

## 2. 积分预算分配总表

### 2.1 Tripo Studio MCP（3,200 积分池 → 预计消耗 ~1,450–1,800，结余 ~1,400+）

| 阶段 | 资产范围 | 推荐 MCP 工具与参数 | 参考单价 | 预估小计 |
| :--- | :--- | :--- | :---: | :---: |
| **Phase 1：14 角色建模** | `02_Nurse` … `15_Chaplain`（含 `06_SalamanoDog`） | `tripo_multiview_to_model`：`family="hd"`, `model_version="v3.1-20260211"`, `texture=true`, `texture_quality="standard"` (2K 供 Blender 自动分槽；**不开启 PBR/4K/Smart LowPoly**) | ~25 | **~350** |
| **Phase 2：14 角色绑骨** | 13 个人形 + 1 只四足猎犬 | `tripo_rig_model`：人形 `spec="unity"`；`06_SalamanoDog` 传 `topology="quadruped", spec="unity"` | ~20 | **~280** |
| **Phase 3：7 件中小型道具** | `01_Revolver`、`02_CanaryMug`、`04_MusaKnife`、`05_RaymondBoater`、`06_PerezHat`、`07_RadioBooklet`、`08_JudgeToque` | `tripo_multiview_to_model` (`hd` + 2K 贴图，供 Blender 自动识别规范材质槽) | ~25 | **~175** |
| **Phase 4：基础动作库** | 优先 `tripo_list_motion_presets` + `tripo_retarget_model`（0 积分）；仅对缺口跑 `tripo_text_to_motion`（约 6–8 条） | `tripo_text_to_motion` + `tripo_retarget_model` | ~20 / 条 | **~160** |
| **Phase 5：返工与精修缓冲** | 复杂特征重跑（垂耳、夹鼻镜、右手缠带等），或对 2–3 个主角升级 Smart Mesh P1（35 积分） | ~40% 质量安全垫 | — | **~450–600** |
| **Tripo 合计** | 全量角色 + 绑骨 + 7 道具 + 基础动作 + 缓冲 | — | — | **~1,415–1,565**（余 ~1,600+ 积分留给后续建筑模块精雕） |

### 2.2 腾讯云混元 3D（240 积分池 → 精准高价值分配）

| 批次 | 目标资产 | 调用参数（禁止传 `FaceCount`） | 预估消耗 | 选用理由 |
| :--- | :--- | :--- | :---: | :--- |
| **强顶视图大型道具（3 件）** | `03_FrenchCoffin`（法式六角木棺）<br>`09_AlgiersStreetcar`（阿尔及尔电车）<br>`10_VigilLamp`（守灵多面体吊灯） | `Model="3.1"`, `GenerateType="Normal"`, 传入 `front + left + back + top` | 30 × 3 = **90** | Tripo 多视图不支持 `top` 视角，只有混元 3.1 原生吃 `top.png`，保障六角棺形、电车屋顶受电弓、多面体灯罩对称度 |
| **核心特写角色兜底（3 名额）** | 优先留给：`02_Nurse`（平贴鼻梁红绷带）、`12_Prosecutor`（9.2 头身+无腿夹鼻镜），外加 1 个机动替换名额 | `Model="3.0"`, `GenerateType="Normal"`, 传入 `front + left + back` | 30 × 3 = **90** | 若 Tripo 抽卡未达特写要求，立刻用混元 Pro 3.0 兜底（已在 `01_Marie` 验证高还原度） |
| **高戏剧性中文动作（机动）** | `Prosecutor_Accuse_Point`、`Caretaker_Sit_OfferCoffee`、`Chaplain_Sit_LookAtHands`（统一重定向到已绑骨的 `01_Marie` 骨架母体上，导出后在 Unity Humanoid 中全员通用） | `SubmitHunyuanTo3DMotionJob` (`HY-Motion-1.0`) | **~60** | 充分利用中文文学动作语义理解优势，产出标准 28 骨 Unity Humanoid 剪辑全员复用 |

---

## 3. 逐资产生产路由清单

### 3.1 角色（15 个，`Docs/characters/<id>/`）

| 资产 ID | 状态 | 主力建模引擎 | 兜底引擎 | 绑骨方案 | 目标 Unity FBX |
| :--- | :---: | :--- | :--- | :--- | :--- |
| `01_Marie` | ✅ 样板已完成 | 腾讯云 Pro 3.0（已生成） | — | 腾讯云 AutoRig（已完成） | `Assets/_Project/Models/Characters/Char_Marie.fbx` |
| `02_Nurse` | ✅ [Step 1 试件验通](./characters/02_Nurse/STEP1_TRIPO.md) | Tripo HD v3.1 多视图 | 腾讯云 Pro 3.0 | Tripo `spec: unity` | `Assets/_Project/Models/Characters/Char_Nurse.fbx`（正式入库目标） |
| `03_Raymond` | ⏳ Phase 2 | Tripo HD v3.1 多视图 | 腾讯云机动 | Tripo `spec: unity` | `Assets/_Project/Models/Characters/Char_Raymond.fbx` |
| `04_Musa` | ⏳ Phase 2 | Tripo HD v3.1 多视图 | — | Tripo `spec: unity` | `Assets/_Project/Models/Characters/Char_Musa.fbx` |
| `05_Salamano` | ⏳ Phase 2 | Tripo HD v3.1 多视图 | — | Tripo `spec: unity`（Blender 校准黄绳至右手） | `Assets/_Project/Models/Characters/Char_Salamano.fbx` |
| `06_SalamanoDog` | ⏳ Phase 2 | Tripo HD v3.1 多视图 | — | **Tripo `topology: quadruped, spec: unity`** | `Assets/_Project/Models/Characters/Char_SalamanoDog.fbx` |
| `07_RobotWoman` | ⏳ Phase 2 | Tripo HD v3.1 多视图 | — | Tripo `spec: unity` | `Assets/_Project/Models/Characters/Char_RobotWoman.fbx` |
| `08_Celeste` | ⏳ Phase 2 | Tripo HD v3.1 多视图 | — | Tripo `spec: unity` | `Assets/_Project/Models/Characters/Char_Celeste.fbx` |
| `09_Caretaker` | ⏳ Phase 2 | Tripo HD v3.1 多视图 | — | Tripo `spec: unity` | `Assets/_Project/Models/Characters/Char_Caretaker.fbx` |
| `10_Perez` | ⏳ Phase 2 | Tripo HD v3.1 多视图 | 腾讯云机动 | Tripo `spec: unity` | `Assets/_Project/Models/Characters/Char_Perez.fbx` |
| `11_Boss` | ⏳ Phase 2 | Tripo HD v3.1 多视图 | — | Tripo `spec: unity` | `Assets/_Project/Models/Characters/Char_Boss.fbx` |
| `12_Prosecutor` | ⏳ Phase 2 | Tripo HD v3.1 多视图 | 腾讯云 Pro 3.0 | Tripo `spec: unity`（Blender 保持 9.2 头身修长） | `Assets/_Project/Models/Characters/Char_Prosecutor.fbx` |
| `13_Judge` | ⏳ Phase 2 | Tripo HD v3.1 多视图 | — | Tripo `spec: unity` | `Assets/_Project/Models/Characters/Char_Judge.fbx` |
| `14_Juror` | ⏳ Phase 2 | Tripo HD v3.1 多视图 | — | Tripo `spec: unity` | `Assets/_Project/Models/Characters/Char_Juror.fbx` |
| `15_Chaplain` | ⏳ Phase 2 | Tripo HD v3.1 多视图 | — | Tripo `spec: unity` | `Assets/_Project/Models/Characters/Char_Chaplain.fbx` |

### 3.2 英雄道具（10 件，`Docs/props/<id>/`，均无需绑骨）

| 资产 ID | 主力引擎 | 输入视角 | 目标 Unity FBX |
| :--- | :--- | :--- | :--- |
| `03_FrenchCoffin` | **腾讯云 Pro 3.1** | `front + left + back + top` | `Assets/_Project/Models/Scenes/Vigil_CoffinAssembly.fbx` |
| `09_AlgiersStreetcar` | **腾讯云 Pro 3.1** | `front + left + back + top` | `Assets/_Project/Models/Scenes/Algiers_Streetcar.fbx` |
| `10_VigilLamp` | **腾讯云 Pro 3.1** | `front + left + back + top` | `Assets/_Project/Models/Scenes/Vigil_GeodesicLamp.fbx` |
| `01_Revolver` | **Tripo HD v3.1** | `front + left + back` | `Assets/_Project/Models/Scenes/FP_Revolver.fbx` |
| `02_CanaryMug` | **Tripo HD v3.1** | `front + left + back` | `Assets/_Project/Models/Scenes/Prop_CanaryMug.fbx` |
| `04_MusaKnife` | **Tripo HD v3.1** | `front + left + back` | `Assets/_Project/Models/Scenes/Prop_MusaKnife.fbx` |
| `05_RaymondBoater` | **Tripo HD v3.1** | `front + left + back` | `Assets/_Project/Models/Scenes/Prop_RaymondBoater.fbx` |
| `06_PerezHat` | **Tripo HD v3.1** | `front + left + back` | `Assets/_Project/Models/Scenes/Prop_PerezHat.fbx` |
| `07_RadioBooklet` | **Tripo HD v3.1** | `front + left + back` | `Assets/_Project/Models/Scenes/Prop_RadioBooklet.fbx` |
| `08_JudgeToque` | **Tripo HD v3.1** | `front + left + back` | `Assets/_Project/Models/Scenes/Prop_JudgeToque.fbx` |

### 3.3 Tripo Studio 上传视图

2026-11-28 核对了 15 个角色与 10 件道具的 100 张独立视图，均为 1024 × 1024 RGB PNG。Studio 多视图接口需要正面和至少一个其他方向，接受 `front / left / back / right`。每张图申请独立上传凭据，按原文件字节完成 PUT，再把上传结果按方向提交。接口每张接受 PNG、JPEG 或 WebP，文件上限为 20 MiB。[Tripo Studio 多视图指南](https://www.tripo3d.ai/help/features/how-to-use-multi-view-input-effectively)

- 角色按同一张角色原稿辨认正、侧、背。8 组角色的左右图互为逐像素水平镜像，选用原稿实际绘制的一侧。护士原稿的中图对应 `left.png`。佩雷斯与老板的原稿侧图在资产清单登记为 `right`，猎犬原稿的侧面排在第一格。[角色原稿与方向清单](../Tools/Hunyuan3D/roster_manifest.yaml)
- 道具原稿标注为 `front / left / back / top`。其中 7 组的 `right.png` 是 `left.png` 的镜像。表中 Tripo 道具采用三个原始水平方向，木棺、电车和吊灯继续使用支持顶视图的混元路线。[道具原稿](./ArtBible/Concepts/Props/props_multiview_gallery.jpg)

---

## 4. 共享 Humanoid 动作母库策略（最大化省积分）

Unity 6 的 `ModelImporterAnimationType.Human` 允许**任意一条 Humanoid 动画剪辑在全部 14 个人形角色之间零成本跨骨架复用**。因此不按角色逐个重复生成通用动作，而是采集以下 **10–12 条核心母库剪辑**：

1. **通用基础动作（优先 Tripo 预设 + 0 积分重定向，缺口用 `tripo_text_to_motion`）**：
   - `Shared_Idle_Stand`（冷静克制站立呼吸）
   - `Shared_Walk_Casual`（常速自然行走）
   - `Shared_Walk_Stooped`（佝偻缓慢拖步 — 萨拉马诺 / 佩雷斯）
   - `Shared_Sit_Still`（端坐凝视 — 陪审员 / 守灵室 / 旁听席）
   - `Shared_Talk_Restrained`（克制交谈与作证手势）
2. **高戏剧性专属动作（用腾讯云 `HY-Motion-1.0` 重定向至 `01_Marie` 骨架采集，或 Tripo `text_to_motion`）**：
   - `Marie_Sit_CourtGallery`（✅ 已完成）
   - `Prosecutor_Accuse_Point`（检察官猛然前倾指控）
   - `Caretaker_Sit_OfferCoffee`（门房坐姿递咖啡杯）
   - `Judge_Sit_WipeBrow`（庭长擦汗/落槌）
   - `Musa_Draw_Knife` + `Musa_Collapse`（海滩拔刀与倒地）
   - `Chaplain_Sit_LookAtHands`（神甫床边垂头看手）
3. **四足动物（`06_SalamanoDog`）**：使用 Tripo 四足绑骨骨架，在 Blender 中手 K 制作 `Dog_Idle_Breathe` 与 `Dog_Walk_Slow` 循环剪辑。
4. **裙装/法袍坐姿防穿模**：对 `01_Marie`、`02_Nurse`、`07_RobotWoman`、`13_Judge`，在 Blender 后处理阶段对膝前裙摆执行大腿权重平滑 + 约 `1.5 cm` 外扩偏置，消除 90° 坐姿膝盖穿出裙摆问题。

---

## 5. 分步执行检查清单（供主对话按序推进）

- [x] **Step 1：Tripo 单角色验通测试（参考 45 积分）**
  - 先用 Tripo 跑 `02_Nurse`（多视图 HD + 2K 贴图 → `tripo_rig_model(spec="unity")`）→ 送入 `blender_postprocess.py` 渲染四视图 QA。
  - 验证：① 账号多视图权限与导出额度正常；② 与混元 `01_Marie` 切面质感、材质槽及 Unity Humanoid 骨架 100% 兼容。
  - 2026-11-28 完成护士的 Studio 建模、Unity 规格绑骨和 FBX 导出。试件在工程副本通过 Humanoid 导入，并播放了混元玛丽的法庭坐姿。实际账单与剩余月度导出次数未由 Studio MCP 返回。[试件、四视图与验收数据](./characters/02_Nurse/STEP1_TRIPO.md)
- [ ] **Step 2：Tripo 分批跑完剩余 13 个角色 + 绑骨**
  - 每批 3–4 个角色，逐批跑 Blender 四视图 QA 留档；若某个特写角色（如 `02_Nurse` / `12_Prosecutor` / `10_Perez`）剪影未达预期，动用腾讯云预留的 90 积分做 Pro 3.0 替换。
- [ ] **Step 3：10 件英雄道具双线收尾**
  - 腾讯云 Pro 3.1 跑 3 件强顶视图道具（`03_FrenchCoffin`、`09_AlgiersStreetcar`、`10_VigilLamp`）；Tripo 跑其余 7 件小道具；全部过 `blender_postprocess.py`。
- [ ] **Step 4：共享动作母库采集 + Unity 6 集成**
  - 完成上述共享动作母库采集并全部入库 `Assets/_Project/Models/`。
  - 同步升级 `OutstanderModelImporter.cs`（人形 `Human` / 猎犬 `Generic` / 静态 `None` + 规范材质槽自动绑定）与 `SculptedActorBuilder.cs` / `MarionetteBindings.cs`（接入 `Animator.GetBoneTransform(HumanBodyBones.*)` 与道具挂点 Socket），运行 Unity 实机编译与场景渲染验收。
