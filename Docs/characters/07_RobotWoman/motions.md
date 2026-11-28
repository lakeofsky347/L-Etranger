# 07_RobotWoman — 餐馆里的小个子女人（*La petite femme automate*）

- **剧作定位**：塞莱斯特餐馆里的神秘女客（第一部餐馆、第二部法庭旁听）
- **直立基准尺寸**：`1.54 m`（8.5 头身娇小挺直（纯人形、零机械件））
- **骨骼标准**：`Humanoid`（Unity `ModelImporterAnimationType.Human`）
- **目标面数**：`4500` 三角面（强制平面硬切面，零描边）
- **材质槽**：主槽 `Mat_ActorCoolWhite` ｜ 辅槽 `Mat_ActorCoolSlate` ｜ 唯一特征色 `Accent_Canary`
- **独立拆件道具**：`07_RadioBooklet`

## 1. 原著考据与造型要点
加缪 I.5 / II.3：苹果圆脸、脊背笔直、动作一下一下像发条般停顿；脱外套坐下用蓝铅笔勾选广播节目表。本作以明黄钟形帽为核心符号。

## 2. 腾讯云混元 3D 独立多视图输入（`views/`）
严格遵循腾讯云 `SubmitHunyuanTo3DProJob` 规范（独立单视角 `1024×1024` PNG，单图 < 400KB，总计 < 1.2MB 远低于 Base64 6MB 上限）：
- `back`: [`views/back.png`](./views/back.png)
- `front`: [`views/front.png`](./views/front.png)
- `left`: [`views/left.png`](./views/left.png)
- `right`: [`views/right.png`](./views/right.png)

## 3. 蒙皮与骨骼动画文本描述（`SubmitAutoRiggingJob` + `HY-Motion-1.0`）
> 所有文本描述严格控制在 **128 字符以内**，可直接作为 `hy3d_client.py motion` 的 `Prompt` 参数调用 `SubmitHunyuanTo3DMotionJob` 并重定向至本角色自动绑骨后的 FBX。

### `RobotWoman_Sit_CheckRadio`（第一部 · 塞莱斯特餐馆）
- **时长**：`6s` ｜ **绑骨预设**：仅 `HY-Motion-1.0` 文生动作 / Blender 精修
- **腾讯云 `HY-Motion-1.0` 动作文本描述（49/128 字符）**：
  > 小个子女子笔直端坐，左手稳托小册子，右手持铅笔以精确短促的停顿节奏逐行快速勾选，每下之间明显顿住。
- **Unity 集成备注**：坐面 0.46m；LeftHand 挂节目册、RightHand 挂蓝铅笔；适合 12fps 抽帧强化机械感。
### `RobotWoman_Walk_Precise`（第一部 · 离开餐馆）
- **时长**：`4s` ｜ **绑骨预设**：`MotionType=23`
- **腾讯云 `HY-Motion-1.0` 动作文本描述（43/128 字符）**：
  > 娇小女子脊背极其笔直地快速小步行走，双肘紧贴身侧，转头动作利落而突兀，如精准钟表节奏。
- **Unity 集成备注**：Loop；配合 ActorIdleBreathing(mechanical=true)。

