---
title: "层"
description: "ChilloutVR 保留的 Unity 层、道具可用的层、世界加载时对保留层的处理、世界碰撞矩阵，以及仅摄像机可见的层。"
tags: [cck, layers, worlds, props, avatars, physics]
source: "ABI_RC.Core.CVRLayers (Assembly-CSharp.dll)"
sourceHash: "f09bd8328f57"
---

ChilloutVR 为 Unity 的 32 个层中的大部分指定了固定用途。游戏会将对象移出其内容类型不允许使用的层。制作世界碰撞、只阻挡玩家的屏障、需要保留特定层的道具，或仅便携摄像机可见的对象时，需要遵循这些规则。

## 层一览 [#the-layer-table]

CCK 会将层名称写入项目的 Tag Manager。第 6 至 15 层始终会恢复为 CCK 指定的名称，第 16 至 31 层会保留自定义名称。游戏在 `ABI_RC.Core.CVRLayers` 中为第 13 至 15 层使用了略有不同的常量名，下表同时列出两套名称。

| 索引 | CCK 项目名称 | 游戏常量 | 用途 | 道具可用 |
|-------|-----------------------|---------------|----------------|---------------|
| 0 | `Default` | `Default` | 普通几何体。不允许使用的层上的对象会移到此层。 | 是 |
| 1 | `TransparentFX` | `TransparentFX` | Unity 内置层。 | 是 |
| 2 | `Ignore Raycast` | `IgnoreRaycast` | 不受射线检测。[Gravity Zone](/cck/components/gravity-zone) 的触发器位于此层。avatar 和道具上的粒子不会与此层碰撞。 | 是 |
| 3 | （空） | `Layer3` | 游戏未使用。 | 否 |
| 4 | `Water` | `Water` | [Fluid Volume](/cck/components/fluid-volume) 的触发器位于此层。 | 是 |
| 5 | `UI` | `UI` | 世界和道具的 UI。便携摄像机有单独的显示开关。 | 是 |
| 6 | `PassPlayer` | `PassPlayer` | 阻挡 `Default`，允许玩家通过。 | 是 |
| 7 | `BlockPlayer` | `BlockPlayer` | 阻挡玩家，允许 `Default` 通过。 | 是 |
| 8 | `PlayerLocal` | `PlayerLocal` | 本地玩家的 avatar 和碰撞体。 | 否 |
| 9 | `PlayerClone` | `PlayerClone` | 游戏保留。 | 否 |
| 10 | `PlayerNetwork` | `PlayerNetwork` | 其他玩家的 avatar。 | 否 |
| 11 | `MirrorReflection` | `MirrorReflection` | 镜子 **Reflect Players** 预设包含此层，玩家摄像机也会渲染。 | 是 |
| 12 | `Camera Only` | `CameraOnly` | 便携摄像机可见，玩家视角不可见，详见下文。 | 是 |
| 13 | `CVRReserved1` | `CVRReserved2` | 游戏自身的后处理体积。 | 否 |
| 14 | `CVRReserved2` | `CVRReserved3` | 世界镜子所在层，用于避免镜子互相反射。 | 否 |
| 15 | `CVRReserved3` | `UIInternal` | 游戏菜单和其他内部 UI。 | 否 |
| 16 至 31 | `CVRContent1` 至 `CVRContent16` | `CVRContent1` 至 `CVRContent16` | 供世界自由使用，由自定义碰撞矩阵控制。 | 否 |

`PassPlayer` 和 `BlockPlayer` 的行为由游戏的物理设置决定，无需额外挂载组件。物理设置不属于游戏代码，因此这里以发行说明为准。自 2024r174 起，`PassPlayer` 还会与 `Ignore Raycast` 碰撞，游戏菜单则不再与这两个通行控制层碰撞，因此这些层上的屏障不会妨碍菜单。第三人称摄像机可穿过 `PassPlayer` 以及第 2、4、8 至 14 层。

## Avatar 层 [#avatars]

avatar 无法自行选择层。过滤 avatar 副本时，游戏会将其中所有 GameObject 移到 `PlayerLocal`（8）或 `PlayerNetwork`（10），分别对应本地玩家和其他玩家。被屏蔽时显示的替代 avatar 也使用相应的层。菜单中的 avatar 预览放在 `Camera Only`（12），预览摄像机仅渲染该层。

## 道具层 [#props]

道具只能使用第 0、1、2、4、5、6、7、11 和 12 层，对应 `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers` 中的遮罩 `6391`。过滤道具资源包时，其他层上的对象都会移到 `Default`。游戏在预制体上执行一次，因此会处理道具内的所有对象。

当前游戏版本的允许列表包含 `MirrorReflection`，较早的发行说明未列出这一层。

## 世界层 [#worlds]

世界可使用所有层，但游戏视为内部层的第 9（`PlayerClone`）、13、14 和 15 层除外。`CVRLayers.IsInternalLayer` 仅对这四层返回 `true`。加载世界时，这些层上的对象均移到 `Default`，涵盖场景对象、世界稍后生成的预制体及地形树原型。世界镜子由镜子组件自行放到第 14 层，详见 [CVR Mirror](/cck/components/cvr-mirror)。

Lua 在运行时遵循同一规则。将 `GameObject.layer` 设为内部层会抛出 `InternalLayerUsedException`。其他层均可由 Lua 设置，道具和 avatar 也适用，因为对这两类内容的检查仅在加载时运行。

## 碰撞矩阵 [#the-collision-matrix]

游戏只会调整至少涉及一个内容层（第 16 至 31 层）的碰撞规则。第 0 至 15 层彼此之间始终使用游戏自身的物理设置，无法自定义。

未提供自定义矩阵时，除 `UI`（5）和 `UIInternal`（15）外，所有层都与第 16 至 31 层碰撞。在 [CVR World](/cck/components/cvr-world) 中同时开启 **Use Advanced Settings** 和 **Use Custom Collision Matrix** 后，游戏会对这些配对应用 `collisionMatrix`。先在 Unity 的 Project Settings 中配置 Physics 碰撞矩阵，再在上传前使用 Capture Collision Matrix 让 CCK 读取项目设置。

| 矩阵中的层配对 | 游戏内效果 |
|------------|----------------|
| 任意层与第 16 至 31 层 | 按自定义矩阵设置 `Physics.IgnoreLayerCollision`。 |
| `PlayerLocal`（8）与第 16 至 31 层 | 同时决定本地玩家控制器和第三人称摄像机是否与该内容层碰撞。 |
| 第 0 至 15 层之间的配对 | 忽略自定义值，沿用游戏设置。 |

世界加载时设置矩阵。之后加载未启用高级设置的世界时，会恢复默认矩阵。

## 摄像机与 Camera Only 层 [#cameras-and-the-camera-only-layer]

世界指定参考摄像机时，游戏会忽略其剔除遮罩。玩家摄像机会渲染除第 12（`Camera Only`）、13 和 15 层以外的所有层。未指定参考摄像机时，使用的默认遮罩也排除这三层。玩家摄像机的后处理始终包含游戏位于第 13 层的体积，且不读取第 12 层的体积。

便携摄像机以玩家摄像机的遮罩为基础，加入第 12 层并移除第 15 层。它有独立的 `UI`（5）、`PlayerLocal`（8）、`PlayerClone`（9）和 `PlayerNetwork`（10）开关，并读取第 12 层的后处理体积。路径摄像机也会加入第 12 层，并排除第 5 和 15 层。

因此，`Camera Only` 上的内容仅在便携摄像机及其路径模式中可见，例如隐藏的辅助对象、拍照背景或仅用于照片的后处理体积。只有镜子的反射遮罩包含此层时，才会反射其内容，CCK 会在这种情况下显示警告。

## 相关内容 [#related]

[内容过滤](/cck/content-filtering)介绍加载时移动对象所在层的处理流程，[CVR Mirror](/cck/components/cvr-mirror)介绍镜子的层处理方式。

## 源码 [#source]

相关类型均位于 `Assembly-CSharp.dll`，包括 `ABI_RC.Core.CVRLayers`、`ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`、`ABI.CCK.Components.CVRWorld`、`ABI_RC.Core.Player.PlayerSetup` 和 `ABI_RC.Systems.Camera.PortableCamera`。
