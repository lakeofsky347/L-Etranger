# 10_Perez — 托马 · 佩雷斯（*Thomas Pérez*）

- **剧作定位**：母亲生前挚友 / 送葬老人（序章守灵出殡、第二部法庭作证）
- **直立基准尺寸**：`1.64 m`（8.5 头身（孱弱窄肩、垂耳微驼））
- **骨骼标准**：`Humanoid`（Unity `ModelImporterAnimationType.Human`）
- **目标面数**：`4800` 三角面（强制平面硬切面，零描边）
- **材质槽**：主槽 `Mat_ActorCoolWhite` ｜ 辅槽 `Mat_ActorCoolSlate` ｜ 唯一特征色 `Accent_RaymondCobalt`
- **独立拆件道具**：`06_PerezHat`

## 1. 原著考据与造型要点
加缪 I.1 / II.3：体弱年迈、明显下垂大耳、宽大白领配极小黑领结、裤脚堆褶、携宽檐软毡帽；钴蓝手帕为特征色。

## 2. 腾讯云混元 3D 独立多视图输入（`views/`）
严格遵循腾讯云 `SubmitHunyuanTo3DProJob` 规范（独立单视角 `1024×1024` PNG，单图 < 400KB，总计 < 1.2MB 远低于 Base64 6MB 上限）：
- `back`: [`views/back.png`](./views/back.png)
- `front`: [`views/front.png`](./views/front.png)
- `right`: [`views/right.png`](./views/right.png)

## 3. 蒙皮与骨骼动画文本描述（`SubmitAutoRiggingJob` + `HY-Motion-1.0`）
> 所有文本描述严格控制在 **128 字符以内**，可直接作为 `hy3d_client.py motion` 的 `Prompt` 参数调用 `SubmitHunyuanTo3DMotionJob` 并重定向至本角色自动绑骨后的 FBX。

### `Perez_Sit_Mourn`（序章 · 守灵室哭泣）
- **时长**：`6s` ｜ **绑骨预设**：仅 `HY-Motion-1.0` 文生动作 / Blender 精修
- **腾讯云 `HY-Motion-1.0` 动作文本描述（44/128 字符）**：
  > 瘦弱老人低垂着头坐在椅上，双肩微耸沉重呼吸，右手缓慢抬起拿着手帕轻拭脸颊后缓缓落回膝头。
- **Unity 集成备注**：坐面 0.46m；RightHand 可挂钴蓝手帕，膝头可放置 Prop_PerezHat。
### `Perez_Walk_Exhausted`（序章 · 酷暑送葬）
- **时长**：`5s` ｜ **绑骨预设**：`MotionType=24`
- **腾讯云 `HY-Motion-1.0` 动作文本描述（39/128 字符）**：
  > 虚弱老人跛行般缓慢向前挪步，上半身疲惫前倾，左手垂于身侧，走几步微微停顿喘息。
- **Unity 集成备注**：Loop；表现烈日下送葬昏厥前的体弱感。

