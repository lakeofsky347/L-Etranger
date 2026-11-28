# 12_Prosecutor — 检察官（*Le procureur*）

- **剧作定位**：第二部提线木偶法庭绝对主导者（极具压迫感的道德审判者）
- **直立基准尺寸**：`1.94 m`（9.2 头身（全员最高最瘦长，塔楼般压迫感））
- **骨骼标准**：`Humanoid`（Unity `ModelImporterAnimationType.Human`）
- **目标面数**：`5200` 三角面（强制平面硬切面，零描边）
- **材质槽**：主槽 `Mat_ActorCoolWhite` ｜ 辅槽 `Mat_ActorCoolSlate` ｜ 唯一特征色 `Accent_ProsecutorScarlet`
- **独立拆件道具**：`无`

## 1. 原著考据与造型要点
加缪 II.3 / II.4：身材异常细高、戴无腿夹鼻圆眼镜（pince-nez），滔滔不绝将默尔索塑造成“毫无灵魂的怪物”。本作以深猩红宽斜绶带为最高张力视觉符号。

## 2. 腾讯云混元 3D 独立多视图输入（`views/`）
严格遵循腾讯云 `SubmitHunyuanTo3DProJob` 规范（独立单视角 `1024×1024` PNG，单图 < 400KB，总计 < 1.2MB 远低于 Base64 6MB 上限）：
- `back`: [`views/back.png`](./views/back.png)
- `front`: [`views/front.png`](./views/front.png)
- `left`: [`views/left.png`](./views/left.png)

## 3. 蒙皮与骨骼动画文本描述（`SubmitAutoRiggingJob` + `HY-Motion-1.0`）
> 所有文本描述严格控制在 **128 字符以内**，可直接作为 `hy3d_client.py motion` 的 `Prompt` 参数调用 `SubmitHunyuanTo3DMotionJob` 并重定向至本角色自动绑骨后的 FBX。

### `Prosecutor_Accuse_Point`（第二部 · 法庭咆哮指控）
- **时长**：`5s` ｜ **绑骨预设**：`MotionType=43`
- **腾讯云 `HY-Motion-1.0` 动作文本描述（49/128 字符）**：
  > 极高瘦的法袍男子猛然前倾，左手撑腰，右臂笔直向上前方猛烈伸出用食指直指被告，随后保持凌厉指控定格。
- **Unity 集成备注**：法庭高潮核心动画；LateUpdate 叠加 MarionetteCourtStage 银线提拉抽动。
### `Prosecutor_Adjust_Robe`（第二部 · 发言前整理法袍）
- **时长**：`5s` ｜ **绑骨预设**：仅 `HY-Motion-1.0` 文生动作 / Blender 精修
- **腾讯云 `HY-Motion-1.0` 动作文本描述（41/128 字符）**：
  > 高瘦法袍男子挺直背脊，双手优雅而做作地轻抚整理胸前衣襟与袖口，随后抬头环视陪审团。
- **Unity 集成备注**：还原原著“先仔细整理袍子再发言”的冷酷剧场感。

