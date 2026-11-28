# CLAUDE.md — Outstander 工程与美术资产开发基准指令

本文件是所有 AI Agent 与协作者在 `Outstander` 仓库中开展 **3D 资产优化、腾讯混元 3D 多视图生成、自动绑骨蒙皮、文生骨骼动画、Blender 精修与 Unity 6 URP 集成**时的强制执行准则。

---

## 1. 权威真相源（Source of Truth）

任何资产修改或代码改动前，必须先核对以下目录与文件：
1. **美术圣经**：[`DESIGN.md`](./DESIGN.md)（最高视觉准则，不可违背）
2. **单角色资产目录（强制规范）**：[`Docs/characters/<character_id>/`](./Docs/characters/)
   - 每个独立角色一个子目录（`01_Marie` … `15_Chaplain`），严禁将多个角色或多视角混在同一张图中直接送入混元 3D。
   - 目录内固定包含：
     - `views/` — 独立单视角 `1024×1024` PNG（`front.png`、`left.png`、`right.png`、`back.png`）
     - `spec.yaml` — 机器可读参数（身高、头身比、混元 3D 参数、绑骨配置、材质槽、动作列表）
     - `motions.md` — 原著考据、蒙皮规范及全部 `HY-Motion-1.0` 动作文本描述（每条 `<= 128` 字符）
3. **单道具资产目录（强制规范）**：[`Docs/props/<prop_id>/`](./Docs/props/)
   - 每个需独立建模的英雄道具一个子目录（`01_Revolver` … `10_VigilLamp`），严禁使用拼在一起的道具合集图作为生成输入。
   - 目录内固定包含：
     - `views/` — 独立单视角 `1024×1024` PNG（`front.png`、`left.png`、`back.png`、`top.png`，可选 `right.png`）
     - `spec.yaml` — 机器可读尺寸、挂点骨骼 Socket、混元 3D 参数与规范材质槽
4. **场景与总览参考库**：[`Docs/ArtBible/Concepts/`](./Docs/ArtBible/Concepts/)（五大幕场景概念图与总览图册）
5. **色彩、着色器与 Unity 管线**：
   - [`Assets/_Project/Scripts/Visuals/Palette.cs`](./Assets/_Project/Scripts/Visuals/Palette.cs)
   - [`Assets/_Project/Shaders/FacetedLowPolyLit.shader`](./Assets/_Project/Shaders/FacetedLowPolyLit.shader)
   - [`Assets/_Project/Shaders/SignatureAccentHDR.shader`](./Assets/_Project/Shaders/SignatureAccentHDR.shader)
   - [`Assets/_Project/Editor/OutstanderModelImporter.cs`](./Assets/_Project/Editor/OutstanderModelImporter.cs)
   - [`Assets/_Project/Scripts/Gameplay/SculptedActorBuilder.cs`](./Assets/_Project/Scripts/Gameplay/SculptedActorBuilder.cs)
   - [`Assets/_Project/Scripts/Gameplay/MarionetteBindings.cs`](./Assets/_Project/Scripts/Gameplay/MarionetteBindings.cs)

---

## 2. 不可违背的美术红线（Route A: 野兽派无面石膏剧场）

1. **严禁描边**：所有材质保持 `_OutlineWidth = 0`，不引入卡通黑边或描边后处理。
2. **严禁五官**：所有人物保持无面冷白雪花石膏雕塑（`Mat_ActorCoolWhite` `#DCE4EE` + 影色 `#6D82A8`），只雕刻眉骨、颧骨、鼻梁与原著明确写出的白髭/垂耳，绝不出现眼睛、瞳孔或嘴唇。
3. **坚持瘦长冷峻比例**：全员保持 **8.5–9 头身**修长骨感雕塑剪影（检察官 9.2 头身最高瘦），同时忠实保留原著体型对比（塞莱斯特圆腹、雷蒙宽肩、自动人偶女人 1.54m 娇小挺直、佩雷斯与萨拉马诺微驼）。
4. **严格单一特征色**：除既定双色特例（玛丽橙红条纹裙、雷蒙钴蓝领带+右手紫红绷带）外，每人只允许 **1 处**高饱和 `Accent_*` HDR 材质槽。
5. **强制平面硬切面**：所有导出 FBX 必须使用 Flat Shading（硬切面法线），不得保留平滑插值法线；禁止把混元 3D 自动生成的写实贴图直接带入 Unity 替代规范材质槽。
6. **严禁私造未登记材质槽**：所有材质槽名必须属于 `OutstanderModelImporter.CanonicalSlotNames`。若确需新增材质槽，必须同步更新 `Palette.cs`、`OutstanderModelImporter.cs` 与 `DESIGN.md`。

---

## 3. 腾讯云混元 3D（`ai3d v20250513`）官方技术规范

以下约束全部核对自腾讯云官方 `tencentcloud-sdk-python-ai3d` v20250513 接口文档，**严禁违反**：

### 3.1 多视图输入规范（`SubmitHunyuanTo3DProJob`）
- **单主体单文件原则**：每张输入图只能包含**一个视角、一个独立主体**（严禁把三视图合图或 8 件道具合图直接传给 API）。
- **主图与辅助视角映射**：
  - 正面视图（`views/front.png`）→ 传入 `ImageBase64`（与 `Prompt` 互斥）。
  - 辅助多视角 → 传入 `MultiViewImages`（`ViewImage` 列表，每个 `ViewType` 限传 1 张）：
    - **`Model="3.0"`**（默认推荐，支持 `Geometry` / `LowPoly` / `Normal`）：支持 `left`、`right`、`back`。
    - **`Model="3.1"`**（支持更多俯仰/斜视角，**`LowPoly` 不可用**，需用 `Geometry` + `FaceCount`）：支持 `left`、`right`、`back`、`top`、`bottom`、`left_front`、`right_front`。
  - **非对称角色防翻转红线**：对左右不对称角色（如 `03_Raymond` 右手缠带、`05_Salamano` 腕绳、`08_Celeste` 左腰餐巾、`10_Perez` 左胸手帕、`12_Prosecutor` 斜绶带），**禁止**水平镜像伪造另一侧视图，只传真实存在的准确视角。
  - **【双引擎左右视角朝向强制映射（已实测血泪教训）】**：
    - **腾讯云混元 3D** 遵循工程左视图习惯：`left` = 人物鼻尖朝右（`→`），`right` = 人物鼻尖朝左（`←`）。
    - **Tripo Studio / `tripo` CLI** 遵循角色朝向习惯（且 `tripo make` 会按文件名自动识别槽位）：**`left.png` 必须是鼻尖朝左（`←`）的侧视图，`right.png` 必须是鼻尖朝右（`→`）的侧视图**！
    - 凡调用 Tripo 前必须按实际鼻尖朝向暂存重命名（例如 `02_Nurse` 须将 `Docs/characters/02_Nurse/views/right.png` 映射到 Tripo `left.png`、将 `views/left.png` 映射到 Tripo `right.png`），并用 `tripo make --dry-run` 确认后再提交，严禁直接传反导致头巾结长到下巴或胸领印到后背。
    - Tripo 绑骨后 GLB 需用 `--rotate-z-deg -90`（`rotation_mode='XYZ'`）校正正面朝 `-Y`（Unity `+Z`），并在 Blender 中剔除 `Icosphere` 骨骼辅助网格后执行 `Planar (6.5°–7.5°) + Collapse` 两阶段雕塑切面化，严禁压扁头部比例。
  - **英雄道具规范**：统一提供 `front.png`、`left.png`、`back.png`、`top.png`（调用 `Model="3.1"` `GenerateType="Geometry"` 可吃满顶视图；若用 `Model="3.0"` 则自动忽略 `top` 并使用 `front/left/back`）。
- **分辨率与体积硬限**：
  - 单边分辨率：`128 <= W, H <= 5000`，本项目统一标准化为 **`1024×1024` PNG**（居中留白 8–10%，背景 `#EAE8E4`）。
  - Base64 编码前**所有视角图片体积总和必须 `<= 6 MB`**（编码后 `<= 8 MB`）。
- **结果链接有效期**：腾讯云返回的所有 3D 文件 URL 有效期均为 **24 小时**，生成后必须立即下载归档。

### 3.2 自动绑骨与蒙皮规范（`SubmitAutoRiggingJob`）
- **输入格式**：`File3D` 必须使用 `InputFile3D`（`FBX` 或 `GLB`，体积 `<= 60 MB`）。
- **姿态与几何硬性要求**：
  - **人形角色**：必须为标准 **A-Pose（双臂下展 40° 脱离躯干）或 T-Pose**、完全无动作、**空手**、不包含武器/帽子/咖啡杯等外部拆件，避免过宽大松散飘带粘连躯干。
  - **四足动物（`06_SalamanoDog`）**：支持自动绑骨与蒙皮，但保持中立四足站姿，且**不可传 `MotionType`**（官方不支持非人形动作模板）。
- **预设动作编号（`MotionType`）**：可选 `1..48` 仅用于人形绑骨后快速预览/绑定基础动作（常用：`23/24/25` 走路、`26/27` 待机、`14` 沮丧、`7` 后撤、`11` 倒地、`43` 恐吓、`47` 转身）。

### 3.3 文生骨骼动画规范（`SubmitHunyuanTo3DMotionJob` · `HY-Motion-1.0`）
- **文本长度硬限**：`Prompt` **不得超过 128 个字符**（所有 `Docs/characters/<id>/spec.yaml` 中的 `hy_motion_prompt` 均已由程序校验 `<= 128` 字符）。
- **重定向链路**：`RetargetFile`（`InputFile3D`）接收 `SubmitAutoRiggingJob` 输出的带骨架 FBX URL，输出带蒙皮与骨骼动画的 FBX（`Duration` 范围 `1..12` 秒，`EnableMesh=True`）。
- **四足动物动画**：`HY-Motion-1.0` 仅限人形；`06_SalamanoDog` 的呼吸与慢走循环在 Blender 中基于四足骨架手 K 制作。

---

## 4. 资产目录新增与标准命令手册

新增任何角色或道具时，**必须先按规范建目录与 `spec.yaml` 再调用生成**：
```text
Docs/
├── characters/<NN_Name>/
│   ├── views/{front.png, left.png, [right.png], back.png}
│   ├── spec.yaml          # 混元 3D + 绑骨 + 材质槽 + HY-Motion 动作清单
│   └── motions.md         # 人类可读的原著考据与动作表
└── props/<NN_Name>/
    ├── views/{front.png, left.png, back.png, top.png}
    └── spec.yaml          # 混元 3D + 尺寸 + 挂点骨骼 Socket + 材质槽
```

### 4.1 凭证与安全红线
- 密钥存放在本地 `Tools/Hunyuan3D/.env`（已 `.gitignore`），**严禁**打印、泄露或提交 `TENCENTCLOUD_SECRET_ID` / `TENCENTCLOUD_SECRET_KEY`。

### 4.2 标准执行命令

```bash
# 1. 本地管线自检（SDK + 全部单资产目录校验 + Blender 无头后处理，不消耗 API 额度）
Tools/Hunyuan3D/.venv/bin/python Tools/Hunyuan3D/smoke_test.py

# 2. 按独立角色目录生成多视图白模 + Blender 硬切面后处理
Tools/Hunyuan3D/.venv/bin/python Tools/Hunyuan3D/hy3d_client.py generate \
  --asset-dir Docs/characters/01_Marie --postprocess

# 3. 批量生成指定角色或道具（默认读取 Docs/characters/* 与 Docs/props/*）
Tools/Hunyuan3D/.venv/bin/python Tools/Hunyuan3D/hy3d_client.py batch \
  --kind characters --ids 01_Marie 02_Nurse --postprocess
Tools/Hunyuan3D/.venv/bin/python Tools/Hunyuan3D/hy3d_client.py batch \
  --kind props --ids 01_Revolver 02_CanaryMug --model 3.1 --generate-type Geometry --postprocess

# 4. 云端自动绑骨蒙皮（人形传 --motion-type 26；猎犬省略 --motion-type）
Tools/Hunyuan3D/.venv/bin/python Tools/Hunyuan3D/hy3d_client.py rig \
  --name 01_Marie --url "<RAW_GLB_URL>" --file-type GLB --motion-type 26

# 5. 按角色 spec.yaml 批量生成 HY-Motion-1.0 骨骼动画并重定向到绑骨后的 FBX
Tools/Hunyuan3D/.venv/bin/python Tools/Hunyuan3D/hy3d_client.py motion \
  --char-dir Docs/characters/01_Marie --retarget-url "<RIGGED_FBX_URL>"
```

---

## 5. Unity 6 骨骼集成与验收 QA Gate

1. **Unity 导入规范**（[`OutstanderModelImporter.cs`](./Assets/_Project/Editor/OutstanderModelImporter.cs)）：
   - `Assets/_Project/Models/Characters/Char_*.fbx`：人形统一 `ModelImporterAnimationType.Human`（自动生成 Avatar），`Char_SalamanoDog.fbx` 设为 `Generic`，静态场景/道具设为 `None`。
   - 保持 `importNormals = Import`（保留硬切面），自动映射全部 `Mat_*` / `Accent_*` 规范材质槽。
2. **木偶提线与道具挂点**（[`SculptedActorBuilder.cs`](./Assets/_Project/Scripts/Gameplay/SculptedActorBuilder.cs)）：
   - `MarionetteBindings` 优先从 `Animator.GetBoneTransform(...)` 绑定 `Head / LeftUpperArm / RightUpperArm / LeftHand / RightHand`，保留旧刚体节点兼容。
   - 所有拆件道具（咖啡杯、草帽、毡帽、折刀、节目册与蓝铅笔、法帽）挂载在对应骨骼 Socket 下，不焊死在角色网格里。
3. **每个资产交付前必须全部通过**：
   - [ ] 对应 `Docs/characters/<id>/` 或 `Docs/props/<id>/` 下独立多视图齐全且总计 `<= 6 MB`、`1024×1024`。
   - [ ] 身高误差 `< 1 cm`，脚底归零 `(0,0,0)`，面朝 `+Z`。
   - [ ] 面数达标（人形 `3.5k–5.5k`、猎犬 `<= 3.5k`、道具 `<= 3.2k`），全硬切面、零描边、零未登记材质槽。
   - [ ] Blender QA 预览图与 `views/` 肉眼核对无误；人形 `Avatar` 映射 0 Warning、Unity 0 Error。
   - [ ] Git 清洁：绝不提交 `.env`、`.venv/`、临时 `output/` 大文件。
