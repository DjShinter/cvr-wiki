---
title: "动态模拟：Dynamic Bones、Magica Cloth 与风力"
description: "当前游戏版本在 avatar 和道具上运行动态模拟的方式，涵盖 Dynamic Bones、Magica Cloth 1 和 2、跨玩家碰撞、CVRWindZone 风力系统、重力同步、传送重置及可移除这些组件的内容过滤规则。"
tags: [avatars, props, dynamics, magica-cloth, dynamic-bones, wind, runtime]
source: "ABI_RC.Core.Player.CVRDynamicsManager (Assembly-CSharp.dll)"
sourceHash: "40a9c2c6f8bf"
---

动态模拟用于表现头发、尾巴、耳朵、裙摆和布料等部位的自然摆动、弹动或飘动。ChilloutVR 使用 Dynamic Bones、Magica Cloth 1 和 Magica Cloth 2 实现这些效果。制作带有动态模拟的 avatar 或道具时，需要了解内容加载后的剔除设置、其他玩家的手部碰撞、风力和重力的作用，以及观看者的内容过滤器会移除哪些组件。

## 支持的系统 [#supported-systems]

CCK 不自带这三套系统，也没有对应的扩展模块。从 Unity Asset Store 将相应软件包导入项目后，即可照常使用其组件。游戏使用内置的各套系统运行内容中已序列化的组件。

| 系统 | 允许使用的内容 | 说明 |
|--------|------------|-------|
| Dynamic Bones (`DynamicBone`、`DynamicBoneCollider`、`DynamicBonePlaneCollider`) | avatar、道具、世界 | 游戏通过自有的作业系统实现（`Zettai.DbJobsAvatarManager`）运行这些组件。含有多个根节点的组件会对每个根节点应用其分布曲线。 |
| Magica Cloth 2 (`MagicaCloth`、`MagicaCapsuleCollider`、`MagicaSphereCollider`、`MagicaPlaneCollider`) | avatar、道具、世界 | 无需 CCK 模块，支持网格布料、骨骼布料和骨骼弹簧。 |
| Magica Cloth 1 (`MagicaBoneCloth`、`MagicaBoneSpring`、`MagicaMeshCloth`、`MagicaMeshSpring`、`MagicaRenderDeformer`、`MagicaVirtualDeformer` 及其碰撞体) | avatar、道具、世界 | `MagicaAvatar`、`MagicaAvatarParts`、`MagicaPhysicsManager` 和 Magica Cloth 1 的风力组件仅允许用于世界。 |
| Unity `Cloth` | 仅世界 | 游戏会从 avatar 和道具上移除。 |

Magica Cloth 2 是需要单独购买的付费资源。游戏按常用程序集名称 `MagicaClothV2` 引用它，应按原样导入软件包，保留程序集定义的名称。当前游戏版本未记录自带的 Magica Cloth 2 版本，更新项目中的软件包前应查阅发行说明。

## 游戏强制应用的剔除设置 [#culling-settings-the-game-enforces]

avatar 或道具加载时，游戏会重写 Magica Cloth 组件的摄像机剔除设置，因此实际运行的设置可能与 Inspector 中的配置不同。

| 组件 | 本地玩家自己的 avatar | 其他所有副本（其他玩家的 avatar 和所有道具） |
|-----------|-----------------|---------------------------------------------------------|
| Magica Cloth 2 网格布料 | 摄像机剔除设为 `Off` | 摄像机剔除设为 `Keep`（不可见时暂停），方式为 `ManualRenderer`，以布料自身的源渲染器作为剔除依据 |
| Magica Cloth 2 骨骼布料和骨骼弹簧 | 摄像机剔除设为 `Off` | 保留原有设置 |
| Magica Cloth 1 所有布料 | 覆盖剔除模式 | 仅覆盖网格布料的剔除模式，其他布料保留原有设置 |

本地玩家 avatar 上的布料不会暂停，移开视线或使用镜子时仍会继续模拟。Magica Cloth 2 骨骼布料采用默认的 `AnimatorLinkage` 剔除模式时，会跟随 avatar 的 `Animator`。游戏将远端 avatar 的 Animator 设为 Cull Update Transforms，该设置对应 `Reset`，因此远端 avatar 的布料渲染器全部不可见时，其骨骼布料会重置。

游戏还会关闭 avatar 上 Magica Cloth 自带的传送处理，将 Magica Cloth 2 的 `teleportMode` 设为无，并清除 Magica Cloth 1 的 `ResetAfterTeleport`，由游戏统一重置布料，详见下文的[传送](#teleports)。

## 跨玩家碰撞 [#intercollision]

跨玩家碰撞允许一个玩家的碰撞体推动另一个玩家的 Dynamic Bones 或 Magica Cloth 2。该功能由 `CVRDynamicsManager` 处理，完全取决于各观看者的设置，avatar 无法强制启用或关闭。Magica Cloth 1 不参与此类碰撞。

| 设置键 | 取值 | 设置迁移后的值 | 用途 |
|-------------|--------|-------------------------------------|------------------|
| `InteractionDynamicBoneInterCollisionEnabled` | 开、关 | 开 | 总开关。 |
| `InteractionDynamicBoneInterCollisionRelationFromMe` | `None`、`Friends`、`Everyone` | `Friends` | 本地玩家的碰撞体可以接触哪些玩家的动态组件。 |
| `InteractionDynamicBoneInterCollisionRelationForMe` | `None`、`Friends`、`Everyone` | `Friends` | 哪些玩家的碰撞体可以接触本地玩家的动态组件。 |
| `InteractionDynamicBoneInterCollisionRelationGlobal` | `None`、`Friends`、`Everyone` | `None` | 本地玩家之外的双方能否发生碰撞。设为 `Friends` 时，双方都必须是本地玩家的好友。 |
| `InteractionDynamicBoneInterCollisionPlacement` | `Hands`、`HandAndFingers`、`Everything` | `Hands` | 按碰撞体所在的人形骨骼决定共享哪些碰撞体。 |

游戏沿碰撞体的父级向上搜索，最多检查 20 级，以找到最近的人形骨骼并确定碰撞体所属部位。`Hands` 共享左右手部骨骼下的碰撞体，`HandAndFingers` 还包括手指骨骼，`Everything` 则包括所有碰撞体，即使其上方没有人形骨骼。

游戏仅将玩家的 avatar 认作本地玩家自己或好友。道具的好友关系取决于其生成者，而本地玩家生成的道具既不算自身，也不算好友。在默认的 `Friends` 设置下，本地玩家的手不会接触自己生成的道具上的布料，需设为 `Everyone` 才能发生碰撞。

### 默认手部碰撞体 [#default-hand-colliders]

为使每个人形 avatar 的双手都能参与碰撞，游戏会检查左右手骨骼。若某只手下没有对应类型的碰撞体，就根据测得的手部骨骼长度，在该手的骨骼上添加 Dynamic Bone 碰撞体或 Magica Cloth 2 胶囊碰撞体。如果手部骨骼下已有相应类型的碰撞体，游戏会将现有组件标为手部碰撞体。自定义手部碰撞体可控制其对其他玩家动态组件的作用范围。

### 共享碰撞体的条件 [#which-colliders-are-shared]

对于 Dynamic Bones，`Bound` 为 `Inside` 的碰撞体、平面碰撞体以及尺寸超过 `0.5` 的碰撞体不会共享。尺寸按世界缩放三个轴的最大值乘以半径、第二半径和高度三者的最大值计算。Magica Cloth 2 的平面碰撞体也不会共享。

如需将 Dynamic Bone 碰撞体仅用于自身，在其 GameObject 名称内用方括号包含 `NIC`，例如 `HandCollider [NIC]`。碰撞体启动时，游戏按区分大小写的模式 `\[.*NIC.*\]` 匹配名称，并关闭该碰撞体的跨玩家碰撞，因此它仍会作用于自身骨骼。Magica Cloth 2 碰撞体没有对应的名称标记。

### Magica Cloth 2 的全局碰撞 [#global-collisions-for-magica-cloth-2]

自 2026.4.0 起，Magica Cloth 2 通过共用的碰撞体池处理跨玩家碰撞，无需将所有允许的碰撞体加入每个布料组件。每个布料组件只接收参考点与自身参考点相距 3 米以内的 avatar 和道具的碰撞体，游戏约每秒刷新一次碰撞体池。这可避免拥挤实例在启用全局碰撞关系后出现卡顿。Dynamic Bone 的跨玩家碰撞没有这一距离限制。

## 风力 [#wind]

游戏中的风力统一由 `Assembly-CSharp.dll` 中的 `ABI.CCK.Components.CVRWindZone` 处理。CCK 不提供此组件。加载世界或道具时，游戏会在找到的每个 Unity `WindZone`、Magica Cloth 2 `MagicaWindZone` 和 Magica Cloth 1 风力组件旁添加 `CVRWindZone`，复制其设置，再在同一对象上补齐缺少的对应组件。一个风区便可同时驱动 Unity 自身的风力（用于地形树木及其他读取 Unity Wind Zones 的对象）、Magica Cloth 1、Magica Cloth 2 和 Dynamic Bones。

风源仅允许用于道具和世界。avatar 已不能使用 Unity Wind Zones，也不能使用 `MagicaWindZone` 或 `CVRWindZone`，因此无法为自身头发提供风力。原有的 Dynamic Bone 风力设置已移除，风力始终会作用于 Dynamic Bones。观看者可通过风区内容过滤器移除道具上的风区。

| `CVRWindZone` 字段 | 默认值 | 范围 | 说明 |
|---------------------|---------|-------|-------|
| `mode` | `GlobalDirectional` | | 取值见下表。 |
| `windMain` | `5` | `0` 到 `30` | 强度。 |
| `windTurbulence` | `1` | `0` 到 `1` | |
| `radius` | `10` | | 用于球形模式。 |
| `boxSize` | `(10, 10, 10)` | | 用于盒形模式。 |
| `directionAngleX`、`directionAngleY` | `0` | `-180` 到 `180` | 定向模式下相对于对象的风向。 |
| `windPulseMagnitude` | `0.5` | `0` 到 `1` | 传给 Unity 的风力系统。 |
| `windPulseFrequency` | `0.5` | `0` 到 `10` | 传给 Unity 的风力系统和 Magica Cloth 1。 |
| `attenuation` | 从 `1` 缓入缓出至 `0` | | 风力由区域中心向边缘衰减。 |
| `isAddition` | `false` | | 是否为叠加风区，详见下文。 |

| 模式 | Unity Wind Zone | Magica Cloth 2 | Magica Cloth 1 |
|------|-----------------|----------------|----------------|
| `GlobalDirectional` | Directional | Global | `MagicaDirectionalWind` |
| `SphereDirectional` | Directional | Sphere | 使用 `radius` 的 `MagicaAreaWind` |
| `BoxDirectional` | Directional | Box | 使用 `boxSize` 的 `MagicaAreaWind` |
| `SphereRadial` | Spherical | Sphere radial | 使用 `radius` 的 `MagicaAreaWind` |

转换现有组件时，游戏将设为 Directional 的 Unity Wind Zone 转为 `GlobalDirectional`，将设为 Spherical 的组件转为 `SphereRadial`，同时保留强度、湍流和两个脉冲值。`MagicaWindZone` 保留模式、强度、湍流、风向、衰减、尺寸和叠加标志。Magica Cloth 1 的定向风转为 `GlobalDirectional`，区域风则转为 `BoxDirectional` 或 `SphereDirectional`。源组件没有的字段使用上表中的默认值。

### Dynamic Bones 的风区合成 [#how-dynamic-bones-combine-zones]

Dynamic Bones 沿用 Magica Cloth 2 的风力合成方式。游戏每帧对每组 Dynamic Bones 采样一次，采样点位于所属 avatar 或道具的骨骼中心。

1. 纳入在该点产生明显作用力的所有风区。全局风区视为无限大。
2. 取体积最小的非叠加风区作为基础风力。因此，覆盖整个世界的微风遇到其中的小范围阵风区时，以阵风区为准。
3. 按启用顺序叠加最多三个叠加风区的作用力。其余叠加风区不参与计算。

## 重力 [#gravity]

重力区和世界重力变化也会影响动态模拟。客户端在移动数据包中发送当前作用于本地玩家的重力方向，其他客户端则将该方向应用于各自 avatar 副本上的 Dynamic Bones、Magica Cloth 1 和 Magica Cloth 2。这样，每个客户端都无需为实例中的所有 avatar 分别采样重力，所有玩家也能看到头发朝相同的方向下垂。重力区的配置见 [Gravity Zone](/cck/components/gravity-zone)。

## 传送 [#teleports]

玩家执行无插值传送时，例如重生，客户端会递增移动数据包中的连续性计数器。本地和远端客户端随后都会重置该 avatar 上的 Dynamic Bones、Magica Cloth 1 和 Magica Cloth 2，同时保留当前姿态。头发和布料因此会立即移动到新位置，避免跨越地图拉伸或抖动。游戏也因此关闭了 avatar 上 Magica Cloth 自带的传送检测。

## 内容过滤器 [#content-filters]

观看者的内容过滤器可在 avatar 或道具显示前移除动态组件。各过滤项及默认值见[内容过滤](/cck/content-filtering)。下表列出各项会移除的动态组件。

| `Removable` 标志 | 移除的组件 |
|------------------|---------|
| `DynamicBones` | `DynamicBone`、Magica Cloth 2 的骨骼布料和骨骼弹簧、Magica Cloth 1 的 `MagicaBoneCloth` 和 `MagicaBoneSpring` |
| `DynamicMesh` | Magica Cloth 2 的网格布料、Magica Cloth 1 的 `MagicaMeshCloth` |
| `DynamicBones` 与 `DynamicMesh` 同时启用 | Magica Cloth 1 的 `MagicaMeshSpring`、`MagicaRenderDeformer` 和 `MagicaVirtualDeformer` |
| `DynamicsColliders` | `DynamicBoneCollider`、`DynamicBonePlaneCollider` 以及 Magica Cloth 1 和 2 的所有碰撞体 |
| `WindZone` | 道具上的 Unity `WindZone`、`MagicaWindZone` 和 `CVRWindZone` |

2026.4.0 之前，只有 Dynamic Mesh 和 Dynamic Bones 过滤器同时启用时，游戏才会移除 Magica Cloth 2 的网格布料。现在各过滤器可独立移除对应类型的布料。

制作 avatar 时，应确保移除动态组件后外观依然正常。例如，如果裙摆只有在布料模拟运行时才能保持裙形，启用过滤的观看者就会看到变形的裙摆。

## 相关内容 [#related]

[缩放与剔除](/avatars/scaling-and-culling)介绍远端 avatar 被剔除时对动态模拟的影响。[CVR Avatar](/cck/components/cvr-avatar) 是 avatar 的根组件，[CVR Pointer](/cck/components/cvr-pointer) 说明为何应避免将指针放在 Magica Cloth 下方。
