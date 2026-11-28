# 03_Raymond — 雷蒙 · 桑泰斯（*Raymond Sintès*）

- **剧作定位**：同楼邻居（第一部公寓/台球吧/海滩事件导火索、第二部法庭作证）
- **直立基准尺寸**：`1.7 m`（8.4 头身（紧凑宽方肩、粗颈、扁平拳击手鼻））
- **骨骼标准**：`Humanoid`（Unity `ModelImporterAnimationType.Human`）
- **目标面数**：`4800` 三角面（强制平面硬切面，零描边）
- **材质槽**：主槽 `Mat_ActorCoolWhite` ｜ 辅槽 `Mat_ActorCoolSlate` ｜ 唯一特征色 `Accent_RaymondCobalt, Accent_RaymondMagenta`
- **独立拆件道具**：`05_RaymondBoater`

## 1. 原著考据与造型要点
加缪 I.3 / I.6：个子偏矮但肩宽粗颈，拳击手扁鼻，穿白卷袖衬衫、高腰裤；公寓中用布包扎生理右手，周日去海滩戴扁顶草帽。

## 2. 腾讯云混元 3D 独立多视图输入（`views/`）
严格遵循腾讯云 `SubmitHunyuanTo3DProJob` 规范（独立单视角 `1024×1024` PNG，单图 < 400KB，总计 < 1.2MB 远低于 Base64 6MB 上限）：
- `back`: [`views/back.png`](./views/back.png)
- `front`: [`views/front.png`](./views/front.png)
- `left`: [`views/left.png`](./views/left.png)

## 3. 蒙皮与骨骼动画文本描述（`SubmitAutoRiggingJob` + `HY-Motion-1.0`）
> 所有文本描述严格控制在 **128 字符以内**，可直接作为 `hy3d_client.py motion` 的 `Prompt` 参数调用 `SubmitHunyuanTo3DMotionJob` 并重定向至本角色自动绑骨后的 FBX。

### `Raymond_Idle_Brooding`（第一部 · 楼道与公寓）
- **时长**：`5s` ｜ **绑骨预设**：`MotionType=27`
- **腾讯云 `HY-Motion-1.0` 动作文本描述（48/128 字符）**：
  > 宽肩男子双脚微开站立，微微仰头打量对方，包扎着的右手自然护在腰侧，左手轻插裤袋，神态紧绷而自负。
- **Unity 集成备注**：Loop；注意保护生理右手绷带不被躯干遮挡。
### `Raymond_Talk_Gesture`（第一部 · 公寓托写信 / 台球吧）
- **时长**：`6s` ｜ **绑骨预设**：仅 `HY-Motion-1.0` 文生动作 / Blender 精修
- **腾讯云 `HY-Motion-1.0` 动作文本描述（47/128 字符）**：
  > 宽肩男子向前倾身低声交谈，左手摊开比划说服对方，随后拍了拍胸口再收回，动作短促有力带有街头气。
- **Unity 集成备注**：One-shot；交谈循环片段。
### `Raymond_HandOver_Revolver`（第一部 · 海滩交枪）
- **时长**：`4s` ｜ **绑骨预设**：仅 `HY-Motion-1.0` 文生动作 / Blender 精修
- **腾讯云 `HY-Motion-1.0` 动作文本描述（43/128 字符）**：
  > 男子面朝前方，将右手缓缓平伸出去递交一件小物件，停顿一秒后缓缓垂下手臂，肩部略显紧张。
- **Unity 集成备注**：配合 RightHand Socket 挂载/移交 Prop_Revolver。

