# 守灵护士 · Tripo Step 1 验收

2026-11-28，守灵护士在 Tripo Studio 完成三视图建模、双足 Unity 绑骨和带贴图 FBX 导出。Blender 精修后的试件在《局外人》工程副本通过 Unity 6000.5.9f1 的 Humanoid 导入，并成功播放混元玛丽样板的法庭坐姿。[生产计划](../../PRODUCTION_PLAN.md) · [护士造型规格](./spec.yaml)

![护士四视图，下排依次为原始设计稿、校准后的鼻梁绷带、混元玛丽样板及护士播放玛丽坐姿的实测帧](./STEP1_TRIPO_QA.jpg)

## 参考图与上传

护士的设计原稿绘有正面、一个侧面和背面。三个角度里都是同一位空手 A-Pose 的护士，罩衫、头巾结和绷带清晰可辨。三个 PNG 文件分别上传，均收到 HTTP 200。右侧文件与左侧文件的水平翻转逐像素相同，这次使用原稿中的侧面。[角色三视图原稿](../../ArtBible/Concepts/Characters/02_Nurse.jpg) · [全工程上传口径](../../PRODUCTION_PLAN.md#33-tripo-studio-上传视图)

| Studio 方向 | 输入文件 | 分辨率 | 字节 |
| --- | --- | --- | ---: |
| `front` | [正面](./views/front.png) | 1024 × 1024 RGB PNG | 333,701 |
| `left` | [原稿侧面](./views/left.png) | 1024 × 1024 RGB PNG | 134,787 |
| `back` | [背面](./views/back.png) | 1024 × 1024 RGB PNG | 326,556 |

## Studio 实测

| 操作 | 本次结果 | 参考积分 |
| --- | --- | ---: |
| 多视图建模 | HD `v3.1-20260211`，三角面目标 45,000，导出实数 44,704。标准颜色贴图实测 2048 × 2048，PBR 关闭 | 15 + 10 |
| 自动绑骨 | `biped`、`spec=unity`，所得骨架 67 骨 | 20 |
| FBX 导出 | Blender 预设、内嵌 2K 颜色贴图，已下载并在 Blender 打开 | 0 |
| **参考合计** | **一次建模、一次绑骨、一次 FBX 导出** | **45** |

本次调用证明该账号能完成 HD 多视图和这一次 FBX 导出。Studio MCP 未返回逐笔账单、实时余额和剩余月度导出次数。任务 ID、原图与模型校验和保存在本地产出目录。[任务与文件记录](../../../Tools/Hunyuan3D/output/02_Nurse/tripo_step1/step1_manifest.json)

## Blender 与 Unity 验收

| 项目 | 最终 FBX 实测 |
| --- | --- |
| 比例与朝向 | Unity 蒙皮顶点实测高 1.7002 m，根缩放 (1, 1, 1)，人物向前为 +Z，脚底落地。按头顶与正面下颌定位点校准为约 8.7 头身 |
| 几何与法线 | 4,498 个三角面，2,251 个 Blender 网格顶点，退化面、平滑面和无骨骼权重顶点均为 0。重新导入 FBX 后，全部三角面的三个角法线方向一致 |
| 材质 | 冷白石膏 `Mat_ActorCoolWhite` 占 4,003 面，冷灰 `Mat_ActorCoolSlate` 占 182 面，正红 `Accent_NurseRed` 占 313 面。最终 FBX 内嵌图像为 0，Unity 已绑定项目中的三个规范材质 |
| 鼻梁绷带 | 原图红带横跨眼部。按文字规格在 Blender 收平原有隆起、重切水平边界，最终红带宽 20 mm，上缘低于眼骨中心线 13 mm |
| 蒙皮与裙摆 | 1 个 SkinnedMeshRenderer，15/15 个 Unity 必需骨骼均有效，共映射 52 个 Humanoid 骨位。头、左右上臂、左右手 5 个提线挂点齐全。膝前裙摆局部平滑大腿权重，向外补偿最大 13.9 mm |
| 动作互用 | 将混元玛丽的 `Marie_Sit_CourtGallery` 导入为 5.97 秒 Humanoid 动画，通过 Unity PlayableGraph 分别驱动两个模型。四个采样时刻，护士左膝屈曲 109.6°–111.3°，玛丽 114.4°–116.0°。本次导入与采样期间，Unity 记录的警告与错误均为 0 |

对照时使用工程已有的混元 `Char_Marie_rigged_clean.fbx`。它在同一 Unity 实例中的蒙皮高度为 1.839 m，高于[玛丽规格](../01_Marie/spec.yaml)的 1.68 m。两人的冷白与冷灰槽绑定到同一组材质，动作可以互用。图中的两人分别按画幅取景，人物尺度以上表实测为准。[Unity 原始测量](../../../Tools/Hunyuan3D/output/02_Nurse/tripo_step1/unity_humanoid.json)

## 本地交付

试件位于 [Step 1 产出目录](../../../Tools/Hunyuan3D/output/02_Nurse/tripo_step1/)。`Char_Nurse.fbx` 是最终模型，旁边的 `Char_Nurse.fbx.meta` 带有已验通的 Humanoid 设置，沿用工程正式护士路径的 GUID。原工程中正在编辑的护士 FBX 仍在原位，现用导入设置是 Generic。此次在副本中完成了正式路径的替换验证。

同目录保留 Studio 原始模型 `02_Nurse_raw.glb`、带骨模型 `02_Nurse_rigged.glb`、带贴图的 Studio 导出 `02_Nurse_studio.fbx`，以及项目公共后处理生成的[原尺寸四视图](../../../Tools/Hunyuan3D/output/02_Nurse/tripo_step1/02_Nurse_QA.png)。
