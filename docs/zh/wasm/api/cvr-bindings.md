---
title: CVR API
description: "Player、LocalPlayer、Avatar、Prop、Portal、Networking、World、FileStorage 等类型的签名及适用范围。"
tags: [wasm, api, cvr]
source: "CVR.Player (Assembly-CSharp.dll)"
sourceHash: "3dac43cd83bc"
---

脚本可以通过这些 ChilloutVR 类型查找玩家、道具、avatar 和传送门，移动本地玩家、发送网络消息以及保存文件。下表列出各成员的 C# 签名、返回值或作用、适用的内容类型和调用时需要注意的细节。

本页各表以 CCK 4.0.3-Preview.2-WASM（CCK WASM 模块 0.0.86）搭配游戏的 public-scripting 2026-12-31 版本（构建 ID 27800895）为准。

## 表格说明 [#reading-the-tables]

「适用范围」一列标明调用在哪些内容中有效。「全部」表示世界、道具和 avatar 脚本。「世界、道具」表示成员会执行访问检查，在世界和道具中可用，在 avatar 脚本中则会抛出异常，因为当前游戏版本没有为 avatar 脚本指定所有者，而每次检查都需要所有者（见[脚本所在的内容](index.md#your-own-content)）。「世界」表示仅限世界脚本使用。在道具或 avatar 中调用此类成员仍能编译，但无效果，并返回默认值。

调用仅在当前客户端生效，除非表中另有说明，否则不会向其他玩家发送任何数据。不过，世界脚本会在实例内的每个客户端运行，道具脚本则会在允许其运行的每个客户端执行。因此，一行修改本地玩家状态（重生、传送、速度）的代码会影响所有执行该行代码的客户端上的玩家。如果只应影响某位玩家，先判断条件，例如在触发器事件中检查 `player == LocalPlayer.PlayerObject`，或在道具中检查 `WasmUtils.GetOwnerContext()`。

`Player`、`Prop`、`Avatar` 等对象都是对游戏中对象的引用。指向同一玩家的两个引用用 `==` 比较时相等，引用的对象已不存在时（例如玩家已离开或道具已删除），与 `null` 比较时也相等。游戏会通过异常将错误消息传给脚本，详见[调用在当前内容中不可用的情况](index.md#when-a-call-does-not-work-where-you-are)。

在脚本顶部同时添加 `using CVR;` 和 `using WasmScripting;`。`Networking` 和 `SendType` 在 Unity 编译脚本时位于 `WasmScripting` 命名空间，在 CCK 构建时则位于 `CVR` 命名空间，因此使用完全限定名会导致其中一端编译失败。

## Player [#player]

`CVR.Player` 表示实例中的一名玩家，包括本地玩家和其他玩家。

| 成员 | 返回值或作用 | 适用范围 | 说明 |
| --- | --- | --- | --- |
| `static Player[] GetAllPlayers()` | 实例中的所有玩家 | 全部 | 远端玩家在前，本地玩家位于数组末尾 |
| `static Player[] GetRemotePlayers()` | 除本地玩家外的所有玩家 | 全部 | |
| `string GetUserId()` | 玩家的用户 ID | 世界、道具 | 返回 `00000000-0000-0000-0000-000000000000`，除非该玩家已授予当前世界 `AccessUserIdentity` 权限，见下文 |
| `string GetUsername()` | 玩家的显示名称 | 世界、道具 | 无需额外权限 |
| `short GetNetworkId()` | 指定网络消息接收方时使用的 ID | 全部 | 向其他客户端指明某位玩家时，发送此 ID，无需发送 `Player` 对象 |
| `GameObject GetGameObject()` | 玩家的根对象 | 全部 | 只读，位于脚本所在内容之外 |
| `AvatarPoint GetViewPoint()` | avatar 的眼睛位置 | 全部 | 见 [AvatarPoint](#avatarpoint) |
| `AvatarPoint GetVoicePoint()` | 玩家语音的发声位置 | 全部 | 根据 avatar 的 Voice Parent 设置，位于头部、某只手或髋部 |
| `float GetInitialHeight()` | avatar 上传时的眼睛高度，单位为米 | 全部 | 远端玩家的 avatar 尚未加载时为 1.8 |
| `float GetCurrentHeight()` | 当前眼睛相对玩家脚底的高度，单位为米 | 全部 | 随蹲下、趴下和 avatar 缩放而变化 |
| `Vector3 GetGravity()` | 作用于玩家的重力 | 全部 | 包含重力区域的影响 |
| `Avatar GetWornAvatar()` | 玩家使用的 avatar | 全部 | 该玩家的 avatar 未在当前客户端加载时返回 `null`，包括正在下载或处理、等待佩戴者、因过滤或个人屏蔽设置而被屏蔽或强制显示为 Lookalike、加载失败，以及因距离或显示数量上限持续隐藏 60 秒（默认值）后卸载的情况。此时会显示该玩家的 Lookalike、备用形象，或为通用 avatar 显示通用替代模型。对于本地玩家，avatar 加载中、加载失败、被屏蔽或正在预览 Lookalike 时也返回 `null`。在 2026.6.0 之前，avatar 被屏蔽或加载失败时会返回游戏的备用 avatar |
| `Prop[] GetSpawnedProps()` | 本地玩家生成的道具 | 全部 | 无论在哪位玩家的对象上调用，都返回本地玩家的道具。仍在加载的道具对应的条目为 `null` |
| `void SetOriginPosition(Vector3 targetPos)` | 无 | 世界、道具 | 当前游戏版本尚未实现，调用会抛出 `WasmRemoteException`，消息为 "The method or operation is not implemented."。使用 `LocalPlayer.CharacterController.SetPosition` |
| `void SetOriginRotation(Quaternion targetRot)` | 无 | 世界、道具 | 当前游戏版本尚未实现，调用会抛出 `WasmRemoteException`，消息为 "The method or operation is not implemented."。使用 `LocalPlayer.CharacterController.SetRotation` |

即使在道具脚本中，`GetUserId()` 也遵循玩家为当前所在世界作出的权限选择。玩家刚接受权限提示时，在 `OnWorldPermissionsChanged` 中读取仍会返回空 ID，因为游戏会等到脚本回调结束后才应用新选择。稍后再读取，例如在下一次 `Update` 中。详见[世界权限](../world-permissions.md)。

## LocalPlayer [#localplayer]

`CVR.LocalPlayer` 是对应当前客户端玩家的静态类。移动和物理相关功能集中在 `LocalPlayer.CharacterController` 中，详见 [LocalPlayer.CharacterController](character-controller.md)。

| 成员 | 返回值或作用 | 适用范围 | 说明 |
| --- | --- | --- | --- |
| `static Player PlayerObject { get; }` | 表示本地玩家的 `Player` 对象 | 全部 | 用 `==` 比较即可在事件和列表中识别本地玩家 |
| `static float GetPlaySpaceScale()` | 本地 avatar 的高度与玩家实际身高之比，桌面模式下则除以 1.6 米 | 全部 | |
| `static Vector3 GetPlaySpaceOffset()` | VR 中头显在地面平面上相对活动空间中心的偏移 | 全部 | 桌面模式下为 `Vector3.zero` |
| `static void SetHeadHiddenCamera(Camera camera, bool hideHead)` | 在 `camera` 的画面中隐藏本地 avatar 的头部 | 世界、道具 | 摄像机必须位于脚本所在的内容中。传入 `false` 即可恢复显示头部 |
| `static void Respawn()` | 将本地玩家送到世界的某个出生点 | 世界、道具 | 遵循世界的出生规则和出生半径，使玩家从座位上站起，保持已打开的菜单，并触发 `OnPlayerRespawned` |

`Respawn()` 和所有 `CharacterController` 写入方法都会作用于执行该行代码的客户端上的玩家。道具中，凡运行该道具脚本的客户端（默认是生成者和其好友）都会受到影响。因此，如果道具调用 `LocalPlayer.Respawn()` 的位置是 `Start`，这些玩家都会重生。旧脚本中对 `LocalPlayer.SetPosition`、`SetVelocity`、`SetRotation`、`SetImmobilized` 或 `IgnoreCollision` 的调用需要改为 `LocalPlayer.CharacterController` 下的对应方法。

## Avatar [#avatar]

`CVR.Avatar` 表示实例中已加载的 avatar。Unity 也有一个 `Avatar` 类，因此脚本同时使用 `using CVR;` 和 `using UnityEngine;` 时，需要写成 `CVR.Avatar`，否则构建会报错 CS0104。

| 成员 | 返回值或作用 | 适用范围 | 说明 |
| --- | --- | --- | --- |
| `static Avatar[] GetAllAvatars()` | 所有已加载的 avatar，包括本地玩家的 avatar | 全部 | |
| `static Avatar GetCurrentAvatar()` | avatar 脚本所在的 avatar | 全部 | 世界和道具脚本中返回 `null` |
| `Player GetWearer()` | 使用该 avatar 的玩家 | 全部 | 无人佩戴时返回 `null` |
| `string GetName()` | avatar 发布时的名称 | 全部 | |
| `string GetContentId()` | avatar 的内容 ID | 全部 | |
| `GameObject GetRootObject()` | avatar 的根对象 | 全部 | 只读 |
| `Transform GetRootTransform()` | avatar 根对象的 Transform | 全部 | 只读 |
| `void SetCollisionExcludeLayers(LayerMask layerMask)` | 使 avatar 的所有碰撞体忽略指定层 | 世界、道具 | 可作用于任意 avatar，仅在当前客户端生效。会覆盖每个碰撞体原有的排除层设置，包括非活动碰撞体 |
| `LayerMask GetCollisionExcludeLayers()` | 上一次通过此 API 设置的层遮罩 | 全部 | 设置前为 `0`。不读取碰撞体自身的设置 |
| `void ResetCollisionExcludeLayers()` | 清除 avatar 所有碰撞体的排除层 | 世界、道具 | 清空排除层，并不会恢复 avatar 上传时的设置 |

## AvatarPoint [#avatarpoint]

`CVR.AvatarPoint` 是玩家 avatar 上随追踪数据移动的点，可通过 `Player.GetViewPoint()` 或 `Player.GetVoicePoint()` 获取。这些成员均无访问检查，因此适用于世界、道具和 avatar 脚本。

| 成员 | 返回值 |
| --- | --- |
| `Transform GetPointTransform()` | avatar 上该点的 Transform，尚无已加载的 avatar 时返回 `null`（见下文） |
| `Vector3 GetPointPosition()` | 世界空间位置 |
| `Vector3 GetLocalPointPosition()` | 相对于该点所附着对象的位置（视点以头部骨骼为参照，语音点以语音的父骨骼为参照，非人形 avatar 则以 avatar 根对象为参照） |
| `Vector3 GetRelativePointPosition()` | 世界空间位置减去 avatar 根对象的位置（尚无已加载的 avatar 时减去玩家对象的位置），不作旋转变换 |
| `Quaternion GetPointRotation()` | 世界空间旋转 |
| `Quaternion GetLocalPointRotation()` | 相对于该点所附着对象的旋转 |
| `Quaternion GetRelativePointRotation()` | 相对于 avatar 根对象的旋转（尚无已加载的 avatar 时以玩家对象的旋转为参照） |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | 该点各坐标轴在世界空间中的方向 |

加载 avatar 时，游戏会将视点放在头部骨骼上与 avatar 视点位置对应的地方，并使其前向与 avatar 静止姿势下的前向一致。语音点则位于 avatar 的 Voice Parent 设置指定的骨骼上，对应语音位置。两者都随各自的骨骼移动，因此头部骨骼俯仰多少，视点也会随之俯仰。视点独立于摄像机，如果瞄准方向必须与桌面模式下的准星一致，使用 `Camera.main`（见 [CVR 摄像机](cvr-camera.md#the-players-view-cameramain)）。

非人形 avatar 没有头部骨骼，因此游戏将这两个点附着到 avatar 根对象上，分别对应 avatar 的视点和语音位置。`GetPointTransform()` 仍会返回 Transform，但由于这些点仅随 avatar 根对象旋转，前向向量始终没有俯仰变化。

当前客户端将远端玩家显示为 [Lookalike](/avatars/lookalikes) 或备用形象时（该玩家的 avatar 正在加载、因距离隐藏、被屏蔽或加载失败），除 `GetPointTransform()` 外的所有读取方法都会读取该替代形象的视点或语音点，并随其头部移动。此时局部值便以替代形象的头部为参照。`GetPointTransform()` 仍返回 avatar 自身的点：被隐藏的 avatar 只要仍处于加载状态，就返回其上的点，否则返回 `null`。

如果玩家的 avatar 在网络中标记为通用类型，观看者会看到游戏的通用替代模型，而非人形 Lookalike 或备用形象，但 avatar 加载失败时仍会显示红色备用形象。通用替代模型没有视点或语音点，因此只要隐藏的 avatar 仍处于加载状态，各读取方法就会读取其上的点，否则使用玩家对象上方 1.6 米处的点，并沿用玩家对象的旋转。远端玩家既没有已加载的 avatar，也没有 Lookalike 或备用形象时，同样使用这个 1.6 米高的点。

本地玩家在 avatar 加载中、加载失败或被屏蔽时使用的备用形象，以及预览中的 Lookalike，都按 avatar 的方式设置。因此，本地玩家的视点、语音点及 `GetPointTransform()` 的返回值也随这些形象更新。这些点的 Transform 位于脚本所在内容之外，只能读取，无法移动。

## Prop [#prop]

`CVR.Prop` 表示实例中生成的道具。

| 成员 | 返回值或作用 | 适用范围 | 说明 |
| --- | --- | --- | --- |
| `static Prop[] GetAllProps()` | 实例中的所有道具 | 全部 | 道具在当前客户端没有已加载的对象时（例如仍在下载或已被玩家隐藏），对应条目为 `null` |
| `static Prop GetCurrentProp()` | 道具脚本所在的道具 | 全部 | 世界和 avatar 脚本中返回 `null` |
| `Player GetSpawner()` | 生成该道具的玩家 | 全部 | 该玩家不在实例中时返回 `null` |
| `string GetName()` | 道具发布时的名称 | 全部 | |
| `string GetContentId()` | 道具的内容 ID | 全部 | |
| `GameObject GetRootObject()` | 道具的根对象 | 全部 | 除脚本所在的道具外均为只读 |
| `Transform GetRootTransform()` | 道具根对象的 Transform | 全部 | 除脚本所在的道具外均为只读 |
| `void Destroy()` | 移除道具 | 世界、道具 | 在道具脚本中，仅生成者客户端上的副本可以调用，其他副本调用时均会抛出异常。见下文 |
| `void SetCollisionExcludeLayers(LayerMask layerMask)` | 使道具的所有碰撞体忽略指定层 | 世界、道具 | 可作用于任意道具，仅在当前客户端生效。会覆盖每个碰撞体原有的排除层设置 |
| `LayerMask GetCollisionExcludeLayers()` | 上一次通过此 API 设置的层遮罩 | 全部 | 设置前为 `0` |
| `void ResetCollisionExcludeLayers()` | 清除道具所有碰撞体的排除层 | 世界、道具 | 将排除层清空 |

`Destroy()` 的效果取决于道具的生成者。如果道具由本地玩家生成，就会对所有玩家删除该道具。其他玩家生成的道具只会在当前客户端隐藏，效果等同于在菜单中选择 Hide。世界内置道具或由游戏生成的道具不受影响。世界脚本会在每个客户端运行，因此在所有客户端调用 `Destroy()` 时，生成者的客户端会将道具从所有玩家的客户端移除。

以下道具脚本会在一分钟后移除自身所在的道具。只有生成者客户端上的副本会执行删除操作，因为只有该副本可以调用 `Destroy()`。

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class TimedProp : WasmBehaviour
{
    public float lifetime = 60f;
    float timer;

    void Update()
    {
        // Every client runs this script. Only the spawner's copy may delete the prop.
        if (WasmUtils.GetOwnerContext() != CVRScriptOwnerContext.Self) return;

        timer += Time.deltaTime;
        if (timer < lifetime) return;

        Prop prop = Prop.GetCurrentProp();
        if (prop != null) prop.Destroy();   // spawned by this player: removed for everyone
        enabled = false;
    }
}
```

## Portal [#portal]

`CVR.Portal` 表示实例中的传送门。脚本通过 `OnPortalCreated(Portal portal)` 和 `OnPortalDestroyed(Portal portal)` 接收传送门对象，详见[事件](../events.md)。

| 成员 | 返回值或作用 | 适用范围 | 说明 |
| --- | --- | --- | --- |
| `Player Spawner { get; }` | 放置传送门的玩家 | 全部 | 传送门已消失或该玩家不在实例中时返回 `null` |
| `GameObject RootObject { get; }` | 传送门的根对象 | 全部 | 传送门消失后返回 `null` |
| `Transform RootTransform { get; }` | 传送门根对象的 Transform | 全部 | 传送门消失后返回 `null` |
| `Vector3 GetPosition()` | 传送门的位置 | 全部 | 传送门消失后返回 `Vector3.zero` |
| `Quaternion GetRotation()` | 传送门的旋转 | 全部 | 传送门消失后返回 `Quaternion.identity` |
| `void SetPosition(Vector3 position)` | 移动传送门 | 世界、道具 | 可作用于任意传送门，仅在当前客户端生效。传送门消失后无效果 |
| `void SetRotation(Quaternion rotation)` | 旋转传送门 | 世界、道具 | 同 `SetPosition` |
| `bool IsAnchored()` | 传送门是否附着在父对象上 | 全部 | 通常仅通过 CCK 放置在世界中的传送门返回真 |

与其他类型不同，传送门关闭后，`Portal` 与 `null` 比较仍不相等。改用 `portal.RootObject == null` 判断。

## Networking [#networking]

`Networking` 在不同客户端的脚本副本之间传送字节数据。[网络通信](../networking.md) 介绍了投递规则、发送预算以及权威端的选取与同步方式。

| 成员 | 返回值或作用 | 适用范围 | 说明 |
| --- | --- | --- | --- |
| `static void SendMessage(Span<byte> message, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` | 将发往其他客户端上同一内容的消息加入队列 | 全部 | `playerIds` 为 `null` 或空数组时，发送给其他所有玩家。如果提供列表，会跳过本地玩家和不在实例中的玩家的 ID，若没有剩余 ID 则不发送 |
| `static void SendMessage(BufferWriter writer, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` | 同上，发送 `writer.Span` | 全部 | 见 [BufferReader 与 BufferWriter](buffer-reader-writer.md) |
| `static OnReceiveMessageEvent OnReceiveMessage` | 消息处理方法，`void (Player sender, Span<byte> message)` | 全部 | 普通委托字段，使用 `+=` 添加处理方法，因为 `=` 会替换其他脚本行为已添加的方法。Span 仅在本次调用期间有效，需要保留的数据应先复制 |
| `static bool WillMessageBeDropped(int messageSize)` | 此时发送指定大小的消息是否会被丢弃 | 全部 | |
| `static float NetworkCloggedPercentage()` | 突发发送额度的使用比例 | 全部 | 返回 0 到 1 之间的比例值 |
| `static int Ping { get; }` | 与游戏服务器之间的往返时间，单位为毫秒 | 全部 | |
| `static Player GetInstanceOwner()` | 不对应实际玩家的对象 | 全部 | 当前版本为占位实现，与任何玩家比较都不相等。按[网络通信](../networking.md)中的最小网络 ID 方式选取权威端 |
| `static long GetServerStartTime()` | `0` | 全部 | 当前版本为占位实现 |
| `static long GetServerUptime()` | 当前 Unix 时间，单位为毫秒 | 全部 | 因为启动时间为 `0` |

长度超过 8113 字节的消息，或入队后会使发送队列超过 262144 字节的消息，都会被直接丢弃，且不会报错。客户端未连接时发送的所有消息也一样。`SendType` 有 `Unreliable`、`UnreliableSequenced` 和 `Reliable` 三种取值，当前游戏版本以相同的方式发送 `UnreliableSequenced` 和 `Unreliable`。设置 `loopback: true` 时，本地的 `OnReceiveMessage` 也会立即执行，发送方为本地玩家，无需经过网络。

## WasmUtils [#wasmutils]

`WasmScripting.WasmUtils` 用于查询脚本自身和对象的相关信息。其中所有成员均无访问检查。

| 成员 | 返回值 | 说明 |
| --- | --- | --- |
| `static CVRScriptObjectContext GetObjectContext()` | `World`、`Prop` 或 `Avatar`，即构建脚本时所针对的内容类型 | 构建时已确定，因此没有运行时开销 |
| `static CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` | 脚本所在的内容为 `Self`，其他内容为 `ExternalContent`，预制件资源为 `None` | 修改并非由当前脚本创建的对象前先检查此值。已销毁的对象仍保留原来的值，因此应先判断 `== null` |
| `static CVRScriptOwnerContext GetOwnerContext()` | 道具：生成者客户端为 `Self`，其他客户端为 `Other`。世界：`Any`。当前版本中的 avatar：`None` | 世界中返回 `Any`，与 CCK 注释中的 `Self` 不同。在世界和道具共用的代码中，判断 `(GetOwnerContext() & CVRScriptOwnerContext.Self) != 0` |

各枚举值为 `CVRScriptObjectContext.None` 对应 0，`Avatar` 对应 1，`Prop` 对应 2，`World` 对应 4；`CVRScriptScopeContext.None` 对应 0，`Self` 对应 1，`ExternalContent` 对应 2，`Any` 对应 3；`CVRScriptOwnerContext.None` 对应 0，`Self` 对应 1，`Other` 对应 2，`Any` 对应 3。

`WasmScripting.ProxyExtensions` 提供扩展方法 `bool IsDestroyed(this object obj)`，对象已不存在时返回真，与 `obj == null` 的判断相同。对自定义的 `WasmBehaviour` 类调用 `GameObject.AddComponent<T>()` 进行添加看似可用，但当前游戏版本会抛出异常（见[未开放的 API](not-exposed.md#in-the-module-but-not-callable)）。`CVR.CVRUtils.CrashVM()` 在游戏中可以使用，调用后会停止当前客户端上该世界的所有脚本，或该道具、avatar 副本的所有脚本，直到内容重新加载。此方法仅存在于构建时使用的 API 中，因此须将调用放在 `#if CVR_SCRIPTING_ENVIRONMENT` 内，否则 Unity 编译会失败（见[限制](../limits.md#what-a-call-that-runs-over-does)）。

## World [#world]

`CVR.World` 用于描述当前世界。三个成员均仅为世界脚本提供绑定，且当前游戏版本均未实现。调用会抛出 `WasmRemoteException`，消息为 "The method or operation is not implemented."。`catch (NotImplementedException)` 始终无法捕获此异常，应捕获 `Exception`。

| 成员 | 预期返回值 |
| --- | --- |
| `static World GetCurrentWorld()` | 当前世界 |
| `string Name { get; }` | 世界的名称 |
| `string ContentId { get; }` | 世界的内容 ID |

## WorldSettings [#worldsettings]

`CVR.WorldSettings` 用于对本地玩家隐藏道具或其他玩家。两个成员都仅限世界脚本使用，在道具和 avatar 中调用无效果。[世界设置](world-settings.md) 介绍了玩家实际看到的效果。

| 成员 | 作用 |
| --- | --- |
| `static void SetPropVisibility(bool visibility)` | 传入 `false` 时移除本地玩家生成的道具，隐藏其他玩家生成的道具，并阻止当前客户端生成道具 |
| `static void SetPlayerVisibility(bool visibility)` | 传入 `false` 时在当前客户端隐藏其他所有玩家 |

## WorldPermissions [#worldpermissions]

`WasmScripting.WorldPermissions` 向玩家申请访问用户 ID 和文件存储的权限。只有世界脚本可以申请权限。[世界权限](../world-permissions.md) 展示了权限提示，并说明玩家的选择保存在何处。

| 成员 | 类型和默认值 | 含义 |
| --- | --- | --- |
| `AccessUserIdentity` | `bool`, `false` | `Player.GetUserId()` 返回实际 ID |
| `FileStorageApiAllowed` | `bool`, `false` | `FileStorage` 的各项调用可用 |
| `FileStorageReadRawFiles` | `bool`, `false` | `FileStorage` 可以读取玩家放入世界存储文件夹的文件。当前游戏版本还需要此权限才能创建新文件，见 [FileStorage](#filestorage) |
| `FileStorageStorageLimit` | `long`, `4194304` | 存储配额，以字节计（4 MiB） |
| `HttpApiAllowed` | `bool`, `false` | 预留，当前游戏版本没有 HTTP API |
| `HttpAllowedDomains` | `string[]`, `null` | 预留。每个条目都必须以 `https://` 开头，否则 `Request` 会抛出异常 |
| `static WorldPermissions CurrentPermissions { get; }` | | 玩家已授予的权限，在 `OnWorldPermissionsChanged` 执行之前更新 |
| `static void Request(WorldPermissions permissions)` | | 显示权限提示，每次加载世界最多显示一次，且仅在申请的权限与玩家已有选择不同时显示 |

玩家的选择通过 `void OnWorldPermissionsChanged(WorldPermissions permissions)` 传给世界中的每个脚本行为，无论该行为是否启用。无需使用参数时，也可以定义 `void OnWorldPermissionsChanged()`。

## FileStorage [#filestorage]

`WasmScripting.FileStorage` 读写玩家电脑上属于当前世界的文件。仅限世界脚本使用，在玩家授予文件存储权限前，除 `GetTotalCapacity()` 外的所有调用都会抛出异常，消息为 `File Storage API is currently not permitted.`。[文件存储](../file-storage.md) 介绍了文件命名、配额和错误处理。

| 成员 | 返回值或作用 |
| --- | --- |
| `static CVRFile ReadFile(string fileName)` | 整个文件。文件不存在时抛出异常，因此应先用 `FileExists` 检查 |
| `static CVRFile ReadFile(string fileName, int offset, int length)` | 读取长度为 `length` 个字节、起始偏移为 `offset` 的数据，若该范围超出文件末尾则返回空文件 |
| `static void WriteFile(string fileName, Span<byte> bytes)` | 用 `bytes` 替换文件内容，或创建文件（见下文） |
| `static void WriteFile(string fileName, Span<byte> bytes, int offset)` | 预期将 `bytes` 写入现有文件的 `offset` 处。当前游戏版本中，`offset` 为 0 时覆盖文件开头并保留剩余内容，`offset` 大于 0 时则会将 `bytes` 追加到整个文件的末尾。指定名称的文件尚不存在时抛出异常。需要修改文件中间的字节时，先读取整个文件，修改相应字节，再用 `WriteFile(string, Span<byte>)` 写回完整文件（见[文件存储](../file-storage.md#differences-in-the-current-game-build)） |
| `static void DeleteFile(string fileName)` | 删除文件 |
| `static void RenameFile(string oldFileName, string newFileName)` | 重命名文件。原文件不存在时无效果，新名称已存在时抛出异常 |
| `static bool FileExists(string fileName)` | 文件是否存在 |
| `static string[] GetFiles()` | 世界所属文件的名称 |
| `static int GetFileSize(string fileName)` | 文件在磁盘上的大小。世界脚本写入的文件还包含少量文件头数据，因此文件大小大于实际数据量 |
| `static long GetTotalSize()` | 世界所属文件占用的磁盘空间，以字节计 |
| `static long GetTotalCapacity()` | 玩家授予的配额，以字节计 |

当前游戏版本中，只有玩家同时授予 `FileStorageReadRawFiles` 权限时，才能解析尚无对应文件的名称。没有此权限时，使用 `WriteFile` 写入新名称、使用 `RenameFile` 重命名为新名称，以及对不存在的名称调用 `ReadFile`、`GetFileSize` 或 `DeleteFile`，都会抛出 `ArgumentNullException`。因此应同时申请 `FileStorageReadRawFiles` 和 `FileStorageApiAllowed`，并在读取前检查 `FileExists`。[文件存储](../file-storage.md) 列出了各项差异。

`CVRFile` 包含 `int Length` 和 `Bytes`。`Bytes` 在构建后的脚本中为 `Span<byte>`，在 Unity 中为 `byte[]`，因此按 Span 使用即可（例如 `new BufferReader(file.Bytes)`、`file.Bytes.Length`），两端均可编译。

## CVRInput 及其他 API [#cvrinput-and-the-rest]

`CVR.CVRInput` 用于读取本地玩家的移动、视角和按键输入，世界脚本还可覆盖这些输入，详见 [CVR 输入](cvr-input.md)。`CVR.CVRClone` 和 `CVR.CVRCamera` 存在于部分版本的 API 中，但在当前版本中无法使用，详见[未开放的 API](not-exposed.md#in-the-module-but-not-callable)和 [CVR 摄像机](cvr-camera.md)。

## 相关页面 [#related]

[API 参考](index.md) 介绍了脚本所在内容的访问规则和调用失败时的行为。[类型参考](/wasm/api/types/) 为每个类型提供单独的页面，并标出各项功能的可用性。[权限](../permissions.md) 进一步介绍了访问检查。
