# 13_Judge — 庭长（*Le président de la cour*）

- **剧作定位**：第二部法庭主审官（高台端坐，威严而闷热疲惫）
- **直立基准尺寸**：`1.78 m`（8.4 头身（厚重宽袖法袍、小圆光头））
- **骨骼标准**：`Humanoid`（Unity `ModelImporterAnimationType.Human`）
- **目标面数**：`5000` 三角面（强制平面硬切面，零描边）
- **材质槽**：主槽 `Mat_ActorCoolWhite` ｜ 辅槽 `Mat_ActorCoolSlate` ｜ 唯一特征色 `Accent_ProsecutorScarlet`
- **独立拆件道具**：`08_JudgeToque`

## 1. 原著考据与造型要点
加缪 II.3：坐在审判席正中，摘下无檐法帽，拿手帕擦拭小小秃顶。以猩红翻领与宽袖口滚边与检察官的斜绶带区分。

## 2. 腾讯云混元 3D 独立多视图输入（`views/`）
严格遵循腾讯云 `SubmitHunyuanTo3DProJob` 规范（独立单视角 `1024×1024` PNG，单图 < 400KB，总计 < 1.2MB 远低于 Base64 6MB 上限）：
- `back`: [`views/back.png`](./views/back.png)
- `front`: [`views/front.png`](./views/front.png)
- `left`: [`views/left.png`](./views/left.png)
- `right`: [`views/right.png`](./views/right.png)

## 3. 蒙皮与骨骼动画文本描述（`SubmitAutoRiggingJob` + `HY-Motion-1.0`）
> 所有文本描述严格控制在 **128 字符以内**，可直接作为 `hy3d_client.py motion` 的 `Prompt` 参数调用 `SubmitHunyuanTo3DMotionJob` 并重定向至本角色自动绑骨后的 FBX。

### `Judge_Sit_Preside`（第二部 · 审判高台端坐）
- **时长**：`6s` ｜ **绑骨预设**：仅 `HY-Motion-1.0` 文生动作 / Blender 精修
- **腾讯云 `HY-Motion-1.0` 动作文本描述（41/128 字符）**：
  > 穿宽袖法袍的男子端坐高台后方，双手平放在桌面，头部缓慢左右环视法庭，姿态庄严冷漠。
- **Unity 集成备注**：坐面 0.46m；Prop_JudgeToque 置放于桌面一侧。
### `Judge_Sit_WipeBrow`（第二部 · 酷热擦汗 / 敲槌宣判）
- **时长**：`5s` ｜ **绑骨预设**：仅 `HY-Motion-1.0` 文生动作 / Blender 精修
- **腾讯云 `HY-Motion-1.0` 动作文本描述（38/128 字符）**：
  > 端坐法袍男子缓慢抬起右手轻擦额头与光头顶部，稍作停顿后干脆落下手臂轻敲桌面。
- **Unity 集成备注**：结合原著擦汗细节与法庭敲槌节点。

