---
title: "层"
description: "ChilloutVR 保留的 Unity 层、道具可使用的层、世界加载时对保留层的处理、世界碰撞矩阵以及 Camera Only 层。"
tags: [cck, layers, worlds, props, avatars, physics]
source: "ABI_RC.Core.CVRLayers (Assembly-CSharp.dll)"
sourceHash: "085a62459203"
---

ChilloutVR 为 Unity 的 32 个层中的大部分指定了固定用途。如果内容使用了不允许的层，游戏会将对象移到其他层。制作世界碰撞、仅阻挡玩家的屏障、需要保留在特定层上的道具，或仅用于便携摄像机拍摄的对象时，都需要了解这些规则。

## 层对照表 [#the-layer-table]

CCK 会将层名写入项目的标签管理器。第 6 至 15 层始终会恢复为 CCK 指定的名称，第 16 至 31 层则保留自定义名称。脚本通过 `CVRLayers`（Lua 中为 `CVR.CVRLayers`，WASM 中为 `CVR` 命名空间下的 `CVRLayers`）取得层编号。由于第 13 至 15 层在脚本中与 CCK 中的名称不同，下表同时列出两套名称。

| 编号 | CCK 项目中的名称 | 脚本中的 `CVRLayers` 名称 | 用途 | 道具可用 |
|-------|-----------------------|---------------|----------------|---------------|
| 0 | `Default` | `Default` | 普通几何体。不允许使用的层上的对象会移到此层。 | 是 |
| 1 | `TransparentFX` | `TransparentFX` | Unity 的内置层。 | 是 |
| 2 | `Ignore Raycast` | `IgnoreRaycast` | 射线检测不会命中此层。[Gravity Zone](/cck/components/gravity-zone) 的触发器位于此层。avatar 和道具上的粒子始终不会与此层发生碰撞。 | 是 |
| 3 | （空） | `Layer3` | 游戏未使用。 | 否 |
| 4 | `Water` | `Water` | [Fluid Volume](/cck/components/fluid-volume) 的触发器位于此层。 | 是 |
| 5 | `UI` | `UI` | 世界和道具的 UI。便携摄像机有独立的显示开关。 | 是 |
| 6 | `PassPlayer` | `PassPlayer` | 阻挡 `Default` 层上的对象，但允许玩家通过。 | 是 |
| 7 | `BlockPlayer` | `BlockPlayer` | 阻挡玩家，但允许 `Default` 层上的对象通过。 | 是 |
| 8 | `PlayerLocal` | `PlayerLocal` | 本地 avatar 和本地玩家的碰撞体。 | 否 |
| 9 | `PlayerClone` | `PlayerClone` | 游戏保留。 | 否 |
| 10 | `PlayerNetwork` | `PlayerNetwork` | 其他玩家的 avatar。 | 否 |
| 11 | `MirrorReflection` | `MirrorReflection` | 包含在镜子的 Reflect Players 预设中，玩家摄像机也会渲染此层。 | 是 |
| 12 | `Camera Only` | `CameraOnly` | 便携摄像机可见，玩家视角不可见，详见下文。 | 是 |
| 13 | `CVRReserved1` | `CVRReserved2` | 游戏自身的后处理体积。 | 否 |
| 14 | `CVRReserved2` | `CVRReserved3` | 世界镜子所在层，用于避免镜子互相反射。 | 否 |
| 15 | `CVRReserved3` | `UIInternal` | 游戏菜单及其他内部 UI。 | 否 |
| 16 至 31 | `CVRContent1` 至 `CVRContent16` | `CVRContent1` 至 `CVRContent16` | 供世界自由使用，由自定义碰撞矩阵控制。 | 否 |

`PassPlayer` 和 `BlockPlayer` 的碰撞行为由游戏的物理设置决定，无需组件。第三人称摄像机可以穿过 `PassPlayer` 以及第 2、4、8 至 14 层上的对象。

## Avatar 层 [#avatars]

avatar 无法自行选择使用的层。过滤 avatar 副本时，游戏会将其中的每个 GameObject 移到对应的层，本地 avatar 使用 `PlayerLocal`（8），其他玩家的 avatar 使用 `PlayerNetwork`（10）。替代 avatar 显示的 [Lookalike](/avatars/lookalikes) 或备用形象也遵循同一规则。在本地 avatar 加载或玩家预览自己的 Lookalike 时，佩戴的形象使用 `PlayerLocal`（8），其他玩家的替代形象使用 `PlayerNetwork`（10）。菜单中的 avatar 预览放在 `Camera Only`（12），预览摄像机仅渲染这一层。avatar 详情中的 Lookalike 预览也采用同样的方式。

## 道具层 [#props]

道具只能使用第 0、1、2、4、5、6、7、11 和 12 层。加载道具时，游戏会将其他层上的所有对象移到 `Default`。游戏仅对道具制作时的层设置执行一次检查，因此脚本之后设置的层不会再次接受检查。

当前游戏版本的允许列表包含 `MirrorReflection`，早期的发行说明未列出此层。

## 世界层 [#worlds]

世界可以使用除游戏内部四个层以外的所有层，内部层为第 9 层（`PlayerClone`）、13、14 和 15 层。在脚本中，`CVRLayers.IsInternalLayer(layer)` 仅对这四层返回 `true`。世界加载时，位于这些层上的对象都会移到 `Default`，包括场景中的对象、世界之后生成的预制件和地形树原型。世界镜子由镜子组件本身放到第 14 层，详见 [CVR Mirror](/cck/components/cvr-mirror)。

Lua 在运行时遵循相同的规则，将 `GameObject.layer` 设为内部层会抛出 `InternalLayerUsedException`。其他层都可以通过 Lua 设置，道具和 avatar 也适用，因为游戏仅在加载这两类内容时检查层。WASM 脚本的 `GameObject.layer` 写入方法没有这项检查。在世界和道具脚本中，该方法可以修改脚本所在内容中的对象，并接受任意层，因此设置前应先用 `CVRLayers.IsInternalLayer` 检查。在 avatar 脚本中，此写入方法会像其他带访问检查的调用一样抛出异常，详见[权限](/wasm/permissions#avatar-scripts)。

## 碰撞矩阵 [#the-collision-matrix]

游戏只会更改至少涉及一个内容层（第 16 至 31 层）的碰撞规则。第 0 至 15 层之间的碰撞始终遵循游戏自身的物理设置，无法自定义。

未提供自定义矩阵时，除 `UI`（5）和 `UIInternal`（15）外，所有层都会与第 16 至 31 层发生碰撞。在 [CVR World](/cck/components/cvr-world) 中同时开启 Use Advanced Settings 和 Use Custom Collision Matrix 后，游戏会针对这些层配对改用自定义的 `collisionMatrix`。CCK 通过 Capture Collision Matrix 从项目的 Physics 设置中读取矩阵数据，因此需要先在 Unity 的 Project Settings 中配置碰撞矩阵，再在上传前采集该矩阵。

| 矩阵中的层配对 | 游戏内效果 |
|------------|----------------|
| 任意层与第 16 至 31 层 | 按自定义矩阵决定是否发生碰撞。 |
| `PlayerLocal`（8）与第 16 至 31 层 | 同时决定本地玩家控制器和第三人称摄像机是否与该内容层发生碰撞。 |
| 第 0 至 15 层之间的配对 | 忽略自定义值，沿用游戏设置。 |

游戏在世界加载时设置碰撞矩阵，之后加载未启用高级设置的世界时，会恢复默认矩阵。

## 摄像机与 Camera Only 层 [#cameras-and-the-camera-only-layer]

世界指定参考摄像机时，游戏会忽略其剔除遮罩。玩家摄像机会渲染除第 12 层（`Camera Only`）、13 和 15 层以外的所有层。未指定参考摄像机时，游戏会使用默认遮罩，同样排除这三层。玩家摄像机的后处理始终包含游戏在第 13 层上的后处理体积，且不会读取第 12 层上的后处理体积。

便携摄像机在玩家摄像机的遮罩基础上添加第 12 层，移除第 15 层。它为 `UI`（5）、`PlayerLocal`（8）、`PlayerClone`（9）和 `PlayerNetwork`（10）保留各自独立的显示开关，并读取第 12 层的后处理体积。路径摄像机也会加入第 12 层，并排除第 5 和 15 层。

因此，`Camera Only` 层上的内容仅在便携摄像机及其路径模式中可见，例如隐藏的辅助对象、拍照背景或仅作用于照片的后处理体积。只有镜子的反射遮罩包含这一层时，才会反射此层的内容，CCK 会在这种情况下显示警告。

## 相关内容 [#related]

[内容过滤](/cck/content-filtering)介绍加载时更改对象所在层的处理过程，[CVR Mirror](/cck/components/cvr-mirror) 介绍镜子所在层的处理方式。
