---
title: "动态模拟：Dynamic Bones、Magica Cloth 与风力"
description: "当前游戏版本在 avatar 和道具上运行动态模拟的方式，包括 Dynamic Bones、Magica Cloth 1 和 2、跨玩家碰撞、风区、重力同步、传送重置及移除相关组件的内容过滤器。"
tags: [avatars, props, dynamics, magica-cloth, dynamic-bones, wind, runtime]
source: "ABI_RC.Core.Player.CVRDynamicsManager (Assembly-CSharp.dll)"
sourceHash: "f9a1d757d40c"
---

动态模拟用于表现头发、尾巴、耳朵、裙摆和布料等部位随动作自然摆动、弹动或飘动的效果。ChilloutVR 使用 Dynamic Bones、Magica Cloth 1 和 Magica Cloth 2 三套系统实现这些效果。本页介绍 avatar 或道具加载完成后，游戏会覆盖哪些剔除设置，其他玩家的手如何与动态组件发生碰撞，风力和重力如何作用于这些组件，以及观看者的内容过滤器会移除哪些组件。

## 支持的系统 [#supported-systems]

CCK 不附带这三套系统。从 Unity Asset Store 将相应软件包导入项目后，即可正常使用其中的组件，CCK 没有对应的扩展模块。游戏内置了各套系统，用于运行内容中保存的组件。

| 系统 | 允许使用的内容 | 说明 |
|--------|------------|-------|
| Dynamic Bones (`DynamicBone`、`DynamicBoneCollider`、`DynamicBonePlaneCollider`) | avatar、道具、世界 | 游戏采用自己的实现，因此部分行为与 Asset Store 版本有所不同，例如具有多个根节点的组件会对每个根节点应用分布曲线。 |
| Magica Cloth 2 (`MagicaCloth`、`MagicaCapsuleCollider`、`MagicaSphereCollider`、`MagicaPlaneCollider`) | avatar、道具、世界 | 支持网格布料、骨骼布料和骨骼弹簧。 |
| Magica Cloth 1 (`MagicaBoneCloth`、`MagicaBoneSpring`、`MagicaMeshCloth`、`MagicaMeshSpring`、`MagicaRenderDeformer`、`MagicaVirtualDeformer` 及其碰撞体) | avatar、道具、世界 | `MagicaAvatar`、`MagicaAvatarParts`、`MagicaPhysicsManager` 和 Magica Cloth 1 的风力组件仅允许在世界中使用。 |
| Unity `Cloth` | 仅世界 | 会从 avatar 和道具中移除。 |

Magica Cloth 2 是需要单独购买的付费资源。游戏通过其常用的程序集名称 `MagicaClothV2` 引用它，因此应按原样导入软件包，不要重命名其程序集定义。更新项目中的 Magica Cloth 2 前，先查看发行说明，确认游戏内置的版本。

## 游戏强制应用的剔除设置 [#culling-settings-the-game-enforces]

avatar 或道具加载时，游戏会重写 Magica 组件的摄像机剔除设置，因此实际运行时的设置可能与 Inspector 中的配置不同。

| 组件 | 本地 avatar | 其他所有副本（其他玩家的 avatar 和所有道具） |
|-----------|-----------------|---------------------------------------------------------|
| Magica Cloth 2 网格布料 | 摄像机剔除设为 `Off` | 摄像机剔除设为 `Keep`（隐藏时暂停），方式为 `ManualRenderer`，以布料自身的源渲染器作为剔除依据 |
| Magica Cloth 2 骨骼布料和骨骼弹簧 | 摄像机剔除设为 `Off` | 保留原有设置 |
| Magica Cloth 1 所有布料 | 覆盖剔除模式 | 覆盖网格布料的剔除模式，其他布料保留原有设置 |

本地 avatar 的布料始终运行，移开视线或使用镜子时仍会继续模拟。Magica Cloth 2 的骨骼布料采用默认的 `AnimatorLinkage` 剔除模式时，会跟随 avatar 的 `Animator`。游戏将所有 avatar（包括其他玩家的副本）的 `Animator` 设为 Always Animate，Magica 会将其对应到 `Off` 剔除模式。因此，即使其他玩家 avatar 的渲染器全部不可见，骨骼布料仍会继续模拟。距离、视野和排名剔除仍会停用整个 avatar，包括布料（参见[缩放与剔除](/avatars/scaling-and-culling#what-happens-when-an-avatar-is-culled)）。

游戏还会关闭 avatar 上 Magica 自带的传送处理（将 Magica Cloth 2 的 `teleportMode` 设为无，并取消 Magica Cloth 1 的 `ResetAfterTeleport`），因为游戏会自行重置布料，详见下文的[传送](#teleports)。

## 跨玩家碰撞 [#intercollision]

跨玩家碰撞允许一个玩家的碰撞体推动另一玩家的 Dynamic Bones 和 Magica Cloth 2。该功能完全由各观看者在 Settings > Interactions > Dynamic Bone Interaction 下的设置控制，无法通过 avatar 强制开启或关闭。Magica Cloth 1 不参与跨玩家碰撞。

| 设置（键名） | 取值 | 默认值 | 用途 |
|---------------|--------|---------|------------------|
| Enable Interaction (`InteractionDynamicBoneInterCollisionEnabled`) | 开、关 | 开 | 总开关。 |
| I can interact with (`InteractionDynamicBoneInterCollisionRelationFromMe`) | None、Friends、Everyone | Friends | 本地玩家的碰撞体可以接触哪些玩家的动态组件。 |
| Can interact with me (`InteractionDynamicBoneInterCollisionRelationForMe`) | None、Friends、Everyone | Friends | 哪些玩家的碰撞体可以接触本地玩家的动态组件。 |
| Global Interaction (`InteractionDynamicBoneInterCollisionRelationGlobal`) | None、Friends、Everyone | None | 本地玩家之外的双方之间的碰撞。设为 Friends 时，双方都必须是本地玩家的好友。 |
| Collision Placement (`InteractionDynamicBoneInterCollisionPlacement`) | Hands、HandAndFingers、Everything | Hands | 根据碰撞体所属的人形骨骼决定共享哪些碰撞体。 |

碰撞体所属部位取决于沿其父级向上查找到的最近的人形骨骼（最多查找 20 级）。Hands 共享左手或右手骨骼下的碰撞体，HandAndFingers 还包括手指骨骼，Everything 则共享所有碰撞体，包括不位于任何人形骨骼下的碰撞体。

游戏仅将玩家的 avatar 认作本地玩家自身或好友。道具是否属于好友取决于生成者的好友关系，本地玩家生成的道具既不算自身，也不算好友。因此，采用默认的 Friends 关系设置时，本地玩家的手无法接触自己生成的道具上的布料，需设为 Everyone 才能发生碰撞。

### 默认手部碰撞体 [#default-hand-colliders]

为使所有人形 avatar 的手部都能参与碰撞，游戏会检查左右手骨骼，如果某只手下没有对应类型的碰撞体，就会在该手的骨骼上添加 Dynamic Bone 碰撞体和 Magica Cloth 2 胶囊碰撞体中缺少的类型。碰撞体的大小取决于测得的手部骨骼长度。如果手部骨骼下已有对应类型的碰撞体，游戏就会使用现有组件，将其标记为手部碰撞体，无需再添加。通过放置自定义手部碰撞体，可以控制双手与其他玩家的动态组件发生碰撞时的作用范围。

### 共享碰撞体的条件 [#which-colliders-are-shared]

并非所有碰撞体都参与跨玩家碰撞。对于 Dynamic Bones，如果碰撞体的 `Bound` 为 `Inside`、属于平面碰撞体或尺寸超过 `0.5`，游戏就会跳过该碰撞体。尺寸为世界空间缩放各轴中的最大值，乘以半径、第二半径和高度中的最大值。Magica Cloth 2 的平面碰撞体始终不会共享。

如需让 Dynamic Bone 碰撞体仅作用于自身，可在其 GameObject 名称中用方括号包含 `NIC`，例如 `HandCollider [NIC]`。碰撞体启动时，游戏会按区分大小写的模式 `\[.*NIC.*\]` 匹配名称，并关闭该碰撞体的跨玩家碰撞。这样它仍会影响自身的骨骼，但不会影响其他玩家。Magica Cloth 2 碰撞体没有此类名称标记。

### Magica Cloth 2 的全局碰撞 [#global-collisions-for-magica-cloth-2]

自 2026.4.0 起，Magica Cloth 2 的跨玩家碰撞使用共享的碰撞体池，无需再为每个布料组件添加所有允许的碰撞体。每个布料组件仅接收参考点距其自身参考点不超过 3 米的 avatar 和道具的碰撞体，游戏大约每秒刷新一次碰撞体池。这样可避免玩家较多的实例在启用 Global Interaction 后出现卡顿。Dynamic Bone 的跨玩家碰撞没有此距离限制。

## 风力 [#wind]

在道具或世界中放置一个风源，如 Unity 的 `WindZone` 或 Magica Cloth 2 的 `MagicaWindZone`（Magica Cloth 1 的风力组件仅适用于世界），即可同时作用于 Unity 自身的风力系统（地形树木及其他读取 Unity Wind Zones 的对象）、Magica Cloth 1、Magica Cloth 2 和 Dynamic Bones。内容加载时，游戏会按下表的设置在同一个对象上为其他系统添加对应的风力组件，无需为每套系统分别放置风源。使用 Magica 风源时，Unity 的风向也会随对象旋转。

风源仅允许用于道具和世界。avatar 不允许使用 Unity Wind Zones 和 `MagicaWindZone`，因此无法为自身的头发提供风力。旧版的 Dynamic Bone 风力设置已移除，风力始终作用于 Dynamic Bones。如果观看者不希望风力影响动态模拟，可通过 Wind Zones 内容过滤器移除道具上的风区。

| 放置的组件 | 转换后的模式 | 从组件复制的设置 | 不复制的设置 |
|-----------|---------|----------------------------|------------|
| Unity `WindZone`，Directional | 全局定向风 | Main、Turbulence、Pulse Magnitude、Pulse Frequency。风向为对象的前方。 | |
| Unity `WindZone`，Spherical | 球形径向风 | Main、Turbulence、Pulse Magnitude、Pulse Frequency | Radius。风区半径始终为 `10`，游戏也会将 Unity 风区自身的 Radius 设为 `10`。 |
| `MagicaWindZone` | 保留原模式：全局、球形、盒形或球形径向风 | Main、湍流、方向角、衰减、叠加标志和半径或盒形尺寸 | 脉冲幅度和频率 |
| Magica Cloth 1 定向风 | 全局定向风 | Main、湍流、频率、方向 | 脉冲幅度 |
| Magica Cloth 1 区域风 | 盒形定向风或球形定向风 | Main、湍流、频率、方向、区域半径和尺寸 | 衰减 |

未复制的值保留游戏的默认设置：强度 `5`（范围为 `0` 到 `30`）、湍流 `1`、半径 `10`、盒形各轴尺寸 `10`、方向角 `0`、脉冲幅度 `0.5`、脉冲频率 `0.5`，衰减曲线从中心的 `1` 平滑过渡到边缘的 `0`，且不叠加。Dynamic Bones 将球形风区的半径乘以对象 X 轴的缩放值来确定范围，盒形风区则按对象的局部空间计算，因此缩放对象也会改变风区范围。

| 模式 | Unity Wind Zone | Magica Cloth 2 | Magica Cloth 1 |
|------|-----------------|----------------|----------------|
| 全局定向风 | Directional | Global | 定向风 |
| 球形定向风 | Directional | Sphere | 按半径设置的区域风 |
| 盒形定向风 | Directional | Box | 按盒形尺寸设置的区域风 |
| 球形径向风 | Spherical | Sphere radial | 按半径设置的区域风 |

### Dynamic Bones 的风区合成 [#how-dynamic-bones-combine-zones]

Dynamic Bones 沿用 Magica Cloth 2 的风力合成方式。每帧游戏对每组 Dynamic Bones 只在一个位置采样风力（该 avatar 或道具的骨骼中心），而不会逐根骨骼采样。

1. 纳入所有在该位置产生明显作用力的风区。全局风区视为无限大。
2. 取所有非叠加风区中体积最小的一个作为基础风力，因此，如果覆盖整个世界的微风中存在一个小范围的阵风区，该区域内就会以阵风为准。
3. 按启用顺序叠加最多三个叠加风区的作用力，其余叠加风区将被忽略。

## 重力 [#gravity]

重力区和世界重力变化也会让动态组件朝相应方向弯曲。重力方向通过网络同步：佩戴者的客户端将作用于自身玩家的重力方向写入移动数据，其他客户端则将该方向应用于佩戴者 avatar 副本上的 Dynamic Bones、Magica Cloth 1 和 Magica Cloth 2。因此所有玩家看到的头发下垂方向都相同。重力区的配置参见 [Gravity Zone](/cck/components/gravity-zone)。

## 传送 [#teleports]

玩家进行无插值传送时（例如重生），本地和各远端客户端都会重置该玩家 avatar 上的 Dynamic Bones、Magica Cloth 1 和 Magica Cloth 2，同时保留当前姿态。这样，头发和布料会直接移动到新位置，避免跨越地图拉伸或抖动。这也是游戏关闭 avatar 上 Magica 自带传送检测的原因。

## 停用 Dynamic Bones [#disabling-dynamic-bones]

游戏正在模拟的 `DynamicBone` 被停用时，例如通过动画切换组件或其 GameObject 的启用状态，游戏会将骨骼恢复为组件初始化时的局部位置和旋转。根骨骼保留当前位置，且只有在未分叉为多个子骨骼时才恢复旋转。构建版本 27541677（2026-12-20）之前，骨骼会保持最后一次模拟时的姿态。

## 内容过滤器 [#content-filters]

观看者的内容过滤器可以在 avatar 或道具显示前移除动态组件。Settings > Content Filters 中 Removables 下的每项设置均可选择 Hide、Friends 或 Show，默认值见[内容过滤](/cck/content-filtering)。下表列出了各过滤项会从动态模拟系统中移除的组件。

| 过滤项 | 移除的组件 |
|--------|---------|
| Bone Dynamics | `DynamicBone`、Magica Cloth 2 的骨骼布料和骨骼弹簧、Magica Cloth 1 的 `MagicaBoneCloth` 和 `MagicaBoneSpring` |
| Cloth Dynamics | Magica Cloth 2 的网格布料、Magica Cloth 1 的 `MagicaMeshCloth` |
| Bone Dynamics 和 Cloth Dynamics 同时启用 | Magica Cloth 1 的 `MagicaMeshSpring`、`MagicaRenderDeformer` 和 `MagicaVirtualDeformer` |
| Dynamics Colliders | `DynamicBoneCollider`、`DynamicBonePlaneCollider` 及 Magica Cloth 1 和 2 的所有碰撞体 |
| Wind Zones（仅道具） | Unity `WindZone` 和 `MagicaWindZone`，以及游戏为其添加的风力组件 |

2026.4.0 之前，只有同时启用 Bone Dynamics 过滤时，Cloth Dynamics 过滤器才会移除 Magica Cloth 2 的网格布料。现在各过滤器可独立移除对应类型的布料。

制作 avatar 时，应确保动态组件被移除后外观依然正常。例如，如果裙摆只有在布料模拟运行时才呈现出正常的裙形，过滤掉布料的玩家就会看到变形的裙摆。测试时，将 Bone Dynamics 和 Cloth Dynamics 设为 Hide，保持 Filter Own Avatar 开启（该设置会将过滤规则应用于自身 avatar，默认开启），重新加载 avatar 后在镜中检查外观。

## 相关页面 [#related]

[缩放与剔除](/avatars/scaling-and-culling)介绍了远端 avatar 被剔除时动态模拟的表现。[CVR Avatar](/cck/components/cvr-avatar) 是 avatar 的根组件，[CVR Pointer](/cck/components/cvr-pointer) 介绍了为何不应将指针放在 Magica Cloth 下方。
