# 01_Marie — 玛丽 · 卡尔多纳（*Marie Cardona*）

- **剧作定位**：打字员旧识 / 默尔索恋人（第一部街区约会、海滩、第二部法庭旁听与作证）
- **直立基准尺寸**：`1.68 m`（8.6 头身（瘦长轻盈泳者体态））
- **骨骼标准**：`Humanoid`（Unity `ModelImporterAnimationType.Human`）
- **目标面数**：`4800` 三角面（强制平面硬切面，零描边）
- **材质槽**：主槽 `Mat_ActorCoolWhite` ｜ 辅槽 `Mat_ActorCoolSlate` ｜ 唯一特征色 `Accent_MarieOrange, Accent_MarieCrimson`
- **独立拆件道具**：`无`

## 1. 原著考据与造型要点
加缪 I.2 / I.4：泳者体态，短发波波头常垂落额前，穿条纹连衣裙与平底皮凉鞋。本项目锁定橙红/猩红横条纹作为冷白石膏上的唯一高饱和情感锚点。

## 2. 腾讯云混元 3D 独立多视图输入（`views/`）
严格遵循腾讯云 `SubmitHunyuanTo3DProJob` 规范（独立单视角 `1024×1024` PNG，单图 < 400KB，总计 < 1.2MB 远低于 Base64 6MB 上限）：
- `back`: [`views/back.png`](./views/back.png)
- `front`: [`views/front.png`](./views/front.png)
- `left`: [`views/left.png`](./views/left.png)

## 3. 蒙皮与骨骼动画文本描述（`SubmitAutoRiggingJob` + `HY-Motion-1.0`）
> 所有文本描述严格控制在 **128 字符以内**，可直接作为 `hy3d_client.py motion` 的 `Prompt` 参数调用 `SubmitHunyuanTo3DMotionJob` 并重定向至本角色自动绑骨后的 FBX。

### `Marie_Idle_Stand`（第一部 · 阿尔及尔街区与海滨）
- **时长**：`5s` ｜ **绑骨预设**：`MotionType=26`
- **腾讯云 `HY-Motion-1.0` 动作文本描述（52/128 字符）**：
  > 一名身材修长的年轻女子自然站立待机，微微侧头倾听，重心轻移，双臂自然垂放偶有轻抬理发动作，气质安静舒展。
- **Unity 集成备注**：Loop；挂接 ActorIdleBreathing；用于街区相遇与海滩对话。
### `Marie_Walk_Casual`（第一部 · 阿尔及尔街区漫步）
- **时长**：`4s` ｜ **绑骨预设**：`MotionType=23`
- **腾讯云 `HY-Motion-1.0` 动作文本描述（37/128 字符）**：
  > 年轻女子穿着夏裙轻快自然地向前漫步，步幅匀称，双臂柔和摆动，姿态松弛明朗。
- **Unity 集成备注**：Loop；Root Motion 可选。
### `Marie_Sit_CourtGallery`（第二部 · 提线木偶法庭旁听席）
- **时长**：`6s` ｜ **绑骨预设**：仅 `HY-Motion-1.0` 文生动作 / Blender 精修
- **腾讯云 `HY-Motion-1.0` 动作文本描述（46/128 字符）**：
  > 一名女子端坐在木长椅上，双手交叠轻放于膝前，身体微向前倾，神情专注压抑，偶有克制地抬头张望。
- **Unity 集成备注**：坐面高度 0.46m；LateUpdate 叠加 MarionetteBindings 头部提线定格。
### `Marie_Testify_Restrained`（第二部 · 法庭作证）
- **时长**：`6s` ｜ **绑骨预设**：仅 `HY-Motion-1.0` 文生动作 / Blender 精修
- **腾讯云 `HY-Motion-1.0` 动作文本描述（46/128 字符）**：
  > 女子站在证人席面向前方说话，右手克制地微抬示意随即收回胸前，试图辩解却被压制，最后微微低头。
- **Unity 集成备注**：One-shot + Idle 过渡；避免夸张戏剧化挥臂。

