# 04_Musa — 海滩上的阿拉伯男子（*L'homme de la plage*）

- **剧作定位**：第一部海滩高潮核心对峙人物（原著无名，工程代号 Musa）
- **直立基准尺寸**：`1.82 m`（8.8 头身（高挑清瘦、沉静克制））
- **骨骼标准**：`Humanoid`（Unity `ModelImporterAnimationType.Human`）
- **目标面数**：`4600` 三角面（强制平面硬切面，零描边）
- **材质槽**：主槽 `Mat_ActorCoolWhite` ｜ 辅槽 `Mat_ActorCoolSlate` ｜ 唯一特征色 `Accent_MusaCyan`
- **独立拆件道具**：`04_MusaKnife`

## 1. 原著考据与造型要点
加缪 I.6：穿蓝色机修连体工装（bleu de chauffe）卷起袖口，独卧泉边岩荫下；在烈日压迫下拔出反光小折刀。本作锁定松石青腰带为特征色。

## 2. 腾讯云混元 3D 独立多视图输入（`views/`）
严格遵循腾讯云 `SubmitHunyuanTo3DProJob` 规范（独立单视角 `1024×1024` PNG，单图 < 400KB，总计 < 1.2MB 远低于 Base64 6MB 上限）：
- `back`: [`views/back.png`](./views/back.png)
- `front`: [`views/front.png`](./views/front.png)
- `left`: [`views/left.png`](./views/left.png)
- `right`: [`views/right.png`](./views/right.png)

## 3. 蒙皮与骨骼动画文本描述（`SubmitAutoRiggingJob` + `HY-Motion-1.0`）
> 所有文本描述严格控制在 **128 字符以内**，可直接作为 `hy3d_client.py motion` 的 `Prompt` 参数调用 `SubmitHunyuanTo3DMotionJob` 并重定向至本角色自动绑骨后的 FBX。

### `Musa_Idle_Confront`（第一部高潮 · 灼目海滩岩荫）
- **时长**：`5s` ｜ **绑骨预设**：`MotionType=26`
- **腾讯云 `HY-Motion-1.0` 动作文本描述（45/128 字符）**：
  > 高瘦男子在烈日下沉静站立，面向前方保持戒备距离，双手自然垂于身侧，重心稳固，沉默凝视不动。
- **Unity 集成备注**：Loop；开枪前的静默对峙态。
### `Musa_Draw_Knife`（第一部高潮 · 刀光闪耀瞬间）
- **时长**：`4s` ｜ **绑骨预设**：仅 `HY-Motion-1.0` 文生动作 / Blender 精修
- **腾讯云 `HY-Motion-1.0` 动作文本描述（47/128 字符）**：
  > 男子右手缓慢从腰侧探出并略微抬至胸腹高度亮出手中折刀，动作克制防卫而非猛扑，随即定格保持不动。
- **Unity 集成备注**：RightHand Socket 挂载 Prop_MusaKnife + 触发 BladeStarburst 闪光。
### `Musa_Collapse`（第一部高潮 · 枪响倒地）
- **时长**：`4s` ｜ **绑骨预设**：`MotionType=11`
- **腾讯云 `HY-Motion-1.0` 动作文本描述（39/128 字符）**：
  > 站立男子受冲击后向后踉跄半步，膝盖发软缓慢跪倒并侧身倒在沙地上，四肢松弛静止。
- **Unity 集成备注**：One-shot；不可过于血腥夸张，保持雕塑倒塌般的悲剧静止感。

