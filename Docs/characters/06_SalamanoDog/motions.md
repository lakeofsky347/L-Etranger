# 06_SalamanoDog — 萨拉马诺的老猎犬（*L'épagneul de Salamano*）

- **剧作定位**：独立四足动物资产（与老萨拉马诺同行，第一部街区）
- **直立基准尺寸**：`0.48 m`（肩高 0.37 m（枯瘦修长、垂耳低首））
- **骨骼标准**：`GenericQuadruped`（Unity `ModelImporterAnimationType.Generic`）
- **目标面数**：`3200` 三角面（强制平面硬切面，零描边）
- **材质槽**：主槽 `Mat_ActorCoolWhite` ｜ 辅槽 `Mat_ActorCoolSlate` ｜ 唯一特征色 `Accent_Canary`
- **独立拆件道具**：`无`

## 1. 原著考据与造型要点
加缪 I.3：因皮肤病几乎脱毛的老垂耳猎犬，颈背前伸与主人形成呼应斜线。注意腾讯云 SubmitAutoRiggingJob 支持四足自动绑骨，但**不支持**传 MotionType，动画需在 Blender 中用四足骨架 K 帧制作。

## 2. 腾讯云混元 3D 独立多视图输入（`views/`）
严格遵循腾讯云 `SubmitHunyuanTo3DProJob` 规范（独立单视角 `1024×1024` PNG，单图 < 400KB，总计 < 1.2MB 远低于 Base64 6MB 上限）：
- `back`: [`views/back.png`](./views/back.png)
- `front`: [`views/front.png`](./views/front.png)
- `left`: [`views/left.png`](./views/left.png)
- `right`: [`views/right.png`](./views/right.png)

## 3. 蒙皮与骨骼动画文本描述（`SubmitAutoRiggingJob` + `HY-Motion-1.0`）
> 所有文本描述严格控制在 **128 字符以内**，可直接作为 `hy3d_client.py motion` 的 `Prompt` 参数调用 `SubmitHunyuanTo3DMotionJob` 并重定向至本角色自动绑骨后的 FBX。

### `Dog_Idle_Breathe`（第一部 · 街区停驻）
- **时长**：`4s` ｜ **绑骨预设**：仅 `HY-Motion-1.0` 文生动作 / Blender 精修
- **腾讯云 `HY-Motion-1.0` 动作文本描述（53/128 字符）**：
  > 四足老猎犬低头站立（仅作 Blender 四足手K参考，不调文生人形动作接口）：胸腹微弱起伏，长垂耳轻摆。
- **Unity 集成备注**：Generic Quadruped Rig；Blender 手 K 循环 2s 呼吸 + 步态。
### `Dog_Walk_Slow`（第一部 · 与萨拉马诺并肩慢走）
- **时长**：`3s` ｜ **绑骨预设**：仅 `HY-Motion-1.0` 文生动作 / Blender 精修
- **腾讯云 `HY-Motion-1.0` 动作文本描述（48/128 字符）**：
  > 四足老猎犬伸长脖子压低吻部缓慢四足行走（Blender 四足手K参考），步伐小心迟缓，尾巴低垂。
- **Unity 集成备注**：与 Salamano_Walk_Stooped 匹配移动速度；项圈环为狗绳挂点。

