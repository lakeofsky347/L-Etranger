# 05_Salamano — 老萨拉马诺（*Le vieux Salamano*）

- **剧作定位**：孤僻老邻居（第一部楼梯间遛狗与失犬、第二部法庭作证）
- **直立基准尺寸**：`1.7 m`（8.6 头身（枯瘦佝偻、颈部前探））
- **骨骼标准**：`Humanoid`（Unity `ModelImporterAnimationType.Human`）
- **目标面数**：`4600` 三角面（强制平面硬切面，零描边）
- **材质槽**：主槽 `Mat_ActorCoolWhite` ｜ 辅槽 `Mat_ActorCoolSlate` ｜ 唯一特征色 `Accent_Canary`
- **独立拆件道具**：`无`

## 1. 原著考据与造型要点
加缪 I.3 / I.4：八年相伴使老人与猎犬共享背弯颈探的剪影；穿长旧外套，右手握明黄牵绳。注意 Blender 后处理将腕部黄绳校准至生理右手腕。

## 2. 腾讯云混元 3D 独立多视图输入（`views/`）
严格遵循腾讯云 `SubmitHunyuanTo3DProJob` 规范（独立单视角 `1024×1024` PNG，单图 < 400KB，总计 < 1.2MB 远低于 Base64 6MB 上限）：
- `back`: [`views/back.png`](./views/back.png)
- `front`: [`views/front.png`](./views/front.png)
- `left`: [`views/left.png`](./views/left.png)

## 3. 蒙皮与骨骼动画文本描述（`SubmitAutoRiggingJob` + `HY-Motion-1.0`）
> 所有文本描述严格控制在 **128 字符以内**，可直接作为 `hy3d_client.py motion` 的 `Prompt` 参数调用 `SubmitHunyuanTo3DMotionJob` 并重定向至本角色自动绑骨后的 FBX。

### `Salamano_Walk_Stooped`（第一部 · 公寓楼梯与街角遛狗）
- **时长**：`5s` ｜ **绑骨预设**：`MotionType=24`
- **腾讯云 `HY-Motion-1.0` 动作文本描述（44/128 字符）**：
  > 一名驼背枯瘦的老人微曲双膝缓缓拖步前行，颈部前探，右手微向前下垂牵着狗绳，步态僵硬迟缓。
- **Unity 集成备注**：Loop；与 Char_SalamanoDog 步频同步，RightHand 连接动态狗绳。
### `Salamano_Idle_Grief`（第一部 · 失犬后的楼道敲门）
- **时长**：`5s` ｜ **绑骨预设**：`MotionType=14`
- **腾讯云 `HY-Motion-1.0` 动作文本描述（38/128 字符）**：
  > 佝偻老人低头站立，双肩内收微微颤抖，双手局促地搓动并垂在身前，神态孤立失落。
- **Unity 集成备注**：Loop；失犬后空手无牵绳状态。

