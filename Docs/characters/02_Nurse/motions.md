# 02_Nurse — 守灵的女护士（*L'infirmière*）

- **剧作定位**：马朗戈养老院守灵护士（序章守灵室核心凝视锚点、第二部法庭证人）
- **直立基准尺寸**：`1.7 m`（8.7 头身（修长静默、雕塑般沉稳））
- **骨骼标准**：`Humanoid`（Unity `ModelImporterAnimationType.Human`）
- **目标面数**：`4500` 三角面（强制平面硬切面，零描边）
- **材质槽**：主槽 `Mat_ActorCoolWhite` ｜ 辅槽 `Mat_ActorCoolSlate` ｜ 唯一特征色 `Accent_NurseRed`
- **独立拆件道具**：`无`

## 1. 原著考据与造型要点
加缪 I.1：白罩衫、脑后打结方巾，绷带从两眼下方绕头且在鼻梁处完全平贴。本作锁定正红绷带（Accent_NurseRed）为序章核心凝视锚点。

## 2. 腾讯云混元 3D 独立多视图输入（`views/`）
严格遵循腾讯云 `SubmitHunyuanTo3DProJob` 规范（独立单视角 `1024×1024` PNG，单图 < 400KB，总计 < 1.2MB 远低于 Base64 6MB 上限）：
- `back`: [`views/back.png`](./views/back.png)
- `front`: [`views/front.png`](./views/front.png)
- `left`: [`views/left.png`](./views/left.png)
- `right`: [`views/right.png`](./views/right.png)

## 3. 蒙皮与骨骼动画文本描述（`SubmitAutoRiggingJob` + `HY-Motion-1.0`）
> 所有文本描述严格控制在 **128 字符以内**，可直接作为 `hy3d_client.py motion` 的 `Prompt` 参数调用 `SubmitHunyuanTo3DMotionJob` 并重定向至本角色自动绑骨后的 FBX。

### `Nurse_Sit_Vigil`（序章 · 马朗戈守灵室）
- **时长**：`6s` ｜ **绑骨预设**：仅 `HY-Motion-1.0` 文生动作 / Blender 精修
- **腾讯云 `HY-Motion-1.0` 动作文本描述（49/128 字符）**：
  > 一名女子安静端坐在椅子上，双手叠放膝头做缓慢轻柔的针织微动，身体几乎不动，呼吸极轻，如雕塑般沉静。
- **Unity 集成备注**：坐面 0.46m；凝视触发点挂载在 Head 骨骼（正红绷带）。
### `Nurse_Stand_Still`（序章 / 法庭证人）
- **时长**：`5s` ｜ **绑骨预设**：`MotionType=26`
- **腾讯云 `HY-Motion-1.0` 动作文本描述（40/128 字符）**：
  > 女子静立不动，双手在腹前轻握，头部极缓慢地平视前方，肩背挺直克制，零多余小动作。
- **Unity 集成备注**：Loop；极低振幅呼吸，营造冷峻异化感。

