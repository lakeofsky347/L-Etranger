# 08_Celeste — 塞莱斯特（*Céleste*）

- **剧作定位**：街角餐馆老板与忠厚友人（第一部餐馆、第二部法庭诚挚作证）
- **直立基准尺寸**：`1.75 m`（8.4 头身（修长四肢 + 原著醒目圆腹与全白浓髭））
- **骨骼标准**：`Humanoid`（Unity `ModelImporterAnimationType.Human`）
- **目标面数**：`4800` 三角面（强制平面硬切面，零描边）
- **材质槽**：主槽 `Mat_ActorCoolWhite` ｜ 辅槽 `Mat_ActorCoolSlate` ｜ 唯一特征色 `Accent_SunGold`
- **独立拆件道具**：`无`

## 1. 原著考据与造型要点
加缪 I.3 / II.3：挺着圆腹系白围裙蓄浓白胡子，热心肠的老友；腰间挂日光金折叠餐巾为特征色。

## 2. 腾讯云混元 3D 独立多视图输入（`views/`）
严格遵循腾讯云 `SubmitHunyuanTo3DProJob` 规范（独立单视角 `1024×1024` PNG，单图 < 400KB，总计 < 1.2MB 远低于 Base64 6MB 上限）：
- `back`: [`views/back.png`](./views/back.png)
- `front`: [`views/front.png`](./views/front.png)
- `left`: [`views/left.png`](./views/left.png)

## 3. 蒙皮与骨骼动画文本描述（`SubmitAutoRiggingJob` + `HY-Motion-1.0`）
> 所有文本描述严格控制在 **128 字符以内**，可直接作为 `hy3d_client.py motion` 的 `Prompt` 参数调用 `SubmitHunyuanTo3DMotionJob` 并重定向至本角色自动绑骨后的 FBX。

### `Celeste_Idle_Host`（第一部 · 塞莱斯特餐馆）
- **时长**：`5s` ｜ **绑骨预设**：`MotionType=26`
- **腾讯云 `HY-Motion-1.0` 动作文本描述（46/128 字符）**：
  > 挺着圆腹系围裙的餐馆老板站立待机，双手自然在腹前轻擦围裙或叉腰，微微点头致意，神态温和宽厚。
- **Unity 集成备注**：Loop；餐馆柜台/桌旁待机。
### `Celeste_Testify_Sincere`（第二部 · 法庭为默尔索作证）
- **时长**：`6s` ｜ **绑骨预设**：仅 `HY-Motion-1.0` 文生动作 / Blender 精修
- **腾讯云 `HY-Motion-1.0` 动作文本描述（46/128 字符）**：
  > 中年男子站在证人席面向法官，笨拙而真诚地摊开双手表示无奈，叹息般微微耸肩后垂下手臂望向被告。
- **Unity 集成备注**：还原原著“这是场不幸”的笨拙温情。

