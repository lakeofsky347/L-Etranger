# 09_Caretaker — 养老院门房（*Le concierge*）

- **剧作定位**：马朗戈养老院 64 岁门房（序章递咖啡抽烟、第二部法庭作证）
- **直立基准尺寸**：`1.72 m`（8.7 头身（瘦直勤务体态、细白小胡））
- **骨骼标准**：`Humanoid`（Unity `ModelImporterAnimationType.Human`）
- **目标面数**：`4600` 三角面（强制平面硬切面，零描边）
- **材质槽**：主槽 `Mat_ActorCoolWhite` ｜ 辅槽 `Mat_ActorCoolSlate` ｜ 唯一特征色 `Accent_Canary`
- **独立拆件道具**：`02_CanaryMug`

## 1. 原著考据与造型要点
加缪 I.1：来自巴黎的 64 岁门房，捻细白小胡子，在守灵夜端来牛奶咖啡并与默尔索抽烟；胸袋巾与独立明黄咖啡杯共用 Accent_Canary。

## 2. 腾讯云混元 3D 独立多视图输入（`views/`）
严格遵循腾讯云 `SubmitHunyuanTo3DProJob` 规范（独立单视角 `1024×1024` PNG，单图 < 400KB，总计 < 1.2MB 远低于 Base64 6MB 上限）：
- `back`: [`views/back.png`](./views/back.png)
- `front`: [`views/front.png`](./views/front.png)
- `left`: [`views/left.png`](./views/left.png)

## 3. 蒙皮与骨骼动画文本描述（`SubmitAutoRiggingJob` + `HY-Motion-1.0`）
> 所有文本描述严格控制在 **128 字符以内**，可直接作为 `hy3d_client.py motion` 的 `Prompt` 参数调用 `SubmitHunyuanTo3DMotionJob` 并重定向至本角色自动绑骨后的 FBX。

### `Caretaker_Sit_OfferCoffee`（序章 · 马朗戈守灵室）
- **时长**：`6s` ｜ **绑骨预设**：仅 `HY-Motion-1.0` 文生动作 / Blender 精修
- **腾讯云 `HY-Motion-1.0` 动作文本描述（42/128 字符）**：
  > 一名清瘦老门房端坐椅上，右手握杯从腰侧缓缓向前举起递送，停留片刻后收回胸前轻啜一口。
- **Unity 集成备注**：坐面 0.46m；RightHand Socket 挂载 Prop_CanaryMug。
### `Caretaker_Sit_Idle`（序章 / 法庭证人席）
- **时长**：`5s` ｜ **绑骨预设**：仅 `HY-Motion-1.0` 文生动作 / Blender 精修
- **腾讯云 `HY-Motion-1.0` 动作文本描述（43/128 字符）**：
  > 清瘦老人端坐在木椅上，身体略微前倾，右手轻搭膝头，偶有轻微抬头打量前方，神态拘谨健谈。
- **Unity 集成备注**：Loop；配合守灵室凝视与法庭作证。

