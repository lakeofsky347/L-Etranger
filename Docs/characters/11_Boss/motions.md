# 11_Boss — 货运行老板（*Le patron*）

- **剧作定位**：默尔索的上司（第一部办公室请假与巴黎调职谈话）
- **直立基准尺寸**：`1.8 m`（8.8 头身（高挺刻板、双排扣窄肩轮廓））
- **骨骼标准**：`Humanoid`（Unity `ModelImporterAnimationType.Human`）
- **目标面数**：`4600` 三角面（强制平面硬切面，零描边）
- **材质槽**：主槽 `Mat_ActorCoolWhite` ｜ 辅槽 `Mat_ActorCoolSlate` ｜ 唯一特征色 `Accent_BossTerracotta`
- **独立拆件道具**：`无`

## 1. 原著考据与造型要点
加缪 I.1 / I.5：精干冷淡的殖民地商行老板，穿双排扣灰蓝西装，提出派默尔索去巴黎却对其淡漠感到恼火。珊瑚陶土领带为特征色。

## 2. 腾讯云混元 3D 独立多视图输入（`views/`）
严格遵循腾讯云 `SubmitHunyuanTo3DProJob` 规范（独立单视角 `1024×1024` PNG，单图 < 400KB，总计 < 1.2MB 远低于 Base64 6MB 上限）：
- `back`: [`views/back.png`](./views/back.png)
- `front`: [`views/front.png`](./views/front.png)
- `left`: [`views/left.png`](./views/left.png)
- `right`: [`views/right.png`](./views/right.png)

## 3. 蒙皮与骨骼动画文本描述（`SubmitAutoRiggingJob` + `HY-Motion-1.0`）
> 所有文本描述严格控制在 **128 字符以内**，可直接作为 `hy3d_client.py motion` 的 `Prompt` 参数调用 `SubmitHunyuanTo3DMotionJob` 并重定向至本角色自动绑骨后的 FBX。

### `Boss_Idle_Formal`（第一部 · 货运行办公室）
- **时长**：`5s` ｜ **绑骨预设**：`MotionType=26`
- **腾讯云 `HY-Motion-1.0` 动作文本描述（45/128 字符）**：
  > 身穿双排扣西装的高瘦中年男子笔直站立，双手背在身后，肩颈僵直，缓慢审视前方，气场疏离克制。
- **Unity 集成备注**：Loop；办公室对峙站姿。
### `Boss_Offer_Paris`（第一部 · 谈及巴黎差事）
- **时长**：`5s` ｜ **绑骨预设**：仅 `HY-Motion-1.0` 文生动作 / Blender 精修
- **腾讯云 `HY-Motion-1.0` 动作文本描述（43/128 字符）**：
  > 西装男子将右手从身后移至胸前平稳抬掌示意提议，见无回应后略显不耐地收回手臂并微微转头。
- **Unity 集成备注**：One-shot；克制商务手势。

