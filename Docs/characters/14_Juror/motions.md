# 14_Juror — 陪审员（*Un juré*）

- **剧作定位**：第二部陪审席与旁听席群演母型（同质化审视者）
- **直立基准尺寸**：`1.76 m`（8.6 头身（瘦长对称、去个性化））
- **骨骼标准**：`Humanoid`（Unity `ModelImporterAnimationType.Human`）
- **目标面数**：`4200` 三角面（强制平面硬切面，零描边）
- **材质槽**：主槽 `Mat_ActorCoolWhite` ｜ 辅槽 `Mat_ActorCoolSlate` ｜ 唯一特征色 `Accent_RaymondCobalt`
- **独立拆件道具**：`无`

## 1. 原著考据与造型要点
加缪 II.3：“像刚上电车，迎面坐着一排审视新乘客的陌生人”。单排扣素西装配克制窄领带，靠轻微错位播放实现群像冰冷一致感。

## 2. 腾讯云混元 3D 独立多视图输入（`views/`）
严格遵循腾讯云 `SubmitHunyuanTo3DProJob` 规范（独立单视角 `1024×1024` PNG，单图 < 400KB，总计 < 1.2MB 远低于 Base64 6MB 上限）：
- `back`: [`views/back.png`](./views/back.png)
- `front`: [`views/front.png`](./views/front.png)
- `left`: [`views/left.png`](./views/left.png)
- `right`: [`views/right.png`](./views/right.png)

## 3. 蒙皮与骨骼动画文本描述（`SubmitAutoRiggingJob` + `HY-Motion-1.0`）
> 所有文本描述严格控制在 **128 字符以内**，可直接作为 `hy3d_client.py motion` 的 `Prompt` 参数调用 `SubmitHunyuanTo3DMotionJob` 并重定向至本角色自动绑骨后的 FBX。

### `Juror_Sit_Stare`（第二部 · 陪审团席位）
- **时长**：`6s` ｜ **绑骨预设**：仅 `HY-Motion-1.0` 文生动作 / Blender 精修
- **腾讯云 `HY-Motion-1.0` 动作文本描述（48/128 字符）**：
  > 普通西装男子端坐长椅上，双手规矩垂放膝头，上身微倾一动不动地凝视正前方，偶有整齐划一的轻微偏头。
- **Unity 集成备注**：坐面 0.46m；实例间给 0.1–0.4s 相位差 + 法庭提线同步齐转头。
### `Juror_Sit_Whisper`（第二部 · 陪审席窃窃私语）
- **时长**：`4s` ｜ **绑骨预设**：仅 `HY-Motion-1.0` 文生动作 / Blender 精修
- **腾讯云 `HY-Motion-1.0` 动作文本描述（39/128 字符）**：
  > 坐着的西装男子将头小幅度侧向邻座低声倾听两秒，随即迅速转回正前方继续冷漠凝视。
- **Unity 集成备注**：配合法庭窃语音效触发。

