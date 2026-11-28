# 15_Chaplain — 监狱神甫（*L'aumônier*）

- **剧作定位**：终章星夜牢房探访者（存在主义终极对峙）
- **直立基准尺寸**：`1.84 m`（8.9 头身（高瘦溜肩、修长有力双手））
- **骨骼标准**：`Humanoid`（Unity `ModelImporterAnimationType.Human`）
- **目标面数**：`4800` 三角面（强制平面硬切面，零描边）
- **材质槽**：主槽 `Mat_ActorCoolSlate` ｜ 辅槽 `Mat_ActorCoolWhite` ｜ 唯一特征色 `Accent_SunGold`
- **独立拆件道具**：`无`

## 1. 原著考据与造型要点
加缪 II.5：不请自来探访死囚牢房，坐床边垂头端详自己细长结实的双手，胸前一枚小金十字在星夜暗影中成为唯一微光。

## 2. 腾讯云混元 3D 独立多视图输入（`views/`）
严格遵循腾讯云 `SubmitHunyuanTo3DProJob` 规范（独立单视角 `1024×1024` PNG，单图 < 400KB，总计 < 1.2MB 远低于 Base64 6MB 上限）：
- `back`: [`views/back.png`](./views/back.png)
- `front`: [`views/front.png`](./views/front.png)
- `left`: [`views/left.png`](./views/left.png)
- `right`: [`views/right.png`](./views/right.png)

## 3. 蒙皮与骨骼动画文本描述（`SubmitAutoRiggingJob` + `HY-Motion-1.0`）
> 所有文本描述严格控制在 **128 字符以内**，可直接作为 `hy3d_client.py motion` 的 `Prompt` 参数调用 `SubmitHunyuanTo3DMotionJob` 并重定向至本角色自动绑骨后的 FBX。

### `Chaplain_Stand_Vigil`（终章 · 牢房星夜静立）
- **时长**：`5s` ｜ **绑骨预设**：`MotionType=26`
- **腾讯云 `HY-Motion-1.0` 动作文本描述（44/128 字符）**：
  > 身穿深色及踝法衣的高瘦神甫安静站立，修长双手在腹前轻轻合拢交握，头颅微低，气场沉静哀悯。
- **Unity 集成备注**：Loop；牢房开场站在铁窗光柱边缘。
### `Chaplain_Sit_LookAtHands`（终章 · 坐于铁床边交谈）
- **时长**：`6s` ｜ **绑骨预设**：仅 `HY-Motion-1.0` 文生动作 / Blender 精修
- **腾讯云 `HY-Motion-1.0` 动作文本描述（46/128 字符）**：
  > 高瘦法衣男子坐在低床边，前臂搭在双膝上，低头安静端详自己修长合拢的双手，再缓缓抬头望向对方。
- **Unity 集成备注**：还原原著 II.5 经典身体观察细节。
### `Chaplain_Recoil_Shock`（终章 · 默尔索爆发怒吼）
- **时长**：`4s` ｜ **绑骨预设**：`MotionType=7`
- **腾讯云 `HY-Motion-1.0` 动作文本描述（43/128 字符）**：
  > 高瘦神甫面对情绪爆发略微向后退避半步，双手微抬护于胸前安抚，肩背显出克制的震动与哀痛。
- **Unity 集成备注**：终章高潮情绪触发。

