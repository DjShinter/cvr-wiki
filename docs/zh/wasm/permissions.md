---
title: 脚本的访问范围
description: "ChilloutVR WASM 脚本在世界、道具和 avatar 中可读取及修改的对象、仅限所有者的调用和调用被拒绝时抛出的异常。"
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "e08ab2fd2623"
---

脚本可以读取大多数能够获取引用的对象，但只能修改脚本所在内容中的对象。其中，`Prop.Destroy()` 只能在内容所有者的客户端调用。本页介绍世界、道具和 avatar 脚本各自的内容范围、调用被拒绝时的行为，以及如何编写符合访问规则的代码。

这些规则独立于[世界权限](world-permissions.md)。世界权限通过提示框让玩家决定是否允许世界使用文件存储、玩家的用户 ID 或网页请求。

## 访问规则概览 [#the-rules-at-a-glance]

| | 世界脚本 | 道具脚本 | avatar 脚本（当前游戏版本） |
| --- | --- | --- | --- |
| 可用 API | 全部 | 不支持创建对象、全局设置、输入或世界服务（见[仅限世界脚本调用的接口](architecture.md#what-only-world-scripts-can-call)） | 与道具相同 |
| 可修改的对象 | 世界场景内的所有对象 | 道具自身的对象 | 无 |
| 可读取的对象 | 能够访问的任意对象，预制件资源除外 | 同左 | 只能通过无需访问检查的 CVR 读取方法读取 |
| `Prop.Destroy()`，唯一仅限所有者调用的接口 | 所有客户端均可调用 | 仅限生成者的客户端 | 不可调用 |
| `WasmUtils.GetOwnerContext()` | `Any` | 生成者为 `Self`，其他客户端为 `Other` | `None` |

## 脚本所在内容的范围 [#what-counts-as-your-own-content]

对世界脚本而言，世界场景中的每个对象都属于脚本所在的内容。玩家、玩家的 avatar、道具、传送门以及游戏为菜单和各项系统添加的对象，即使位于世界中，也不属于世界场景。因此世界脚本可以读取这些对象，但不能修改它们。

对道具脚本而言，挂有 CVR Spawnable 组件的对象及其下的所有子对象都属于脚本所在的内容。世界、其他道具、玩家和 avatar 均在此范围之外。

在 Inspector 中分配给字段的资源，如材质、网格、纹理和音频片段，也属于脚本所在的内容。项目中的预制件资源不属于任何内容，对它执行的所有带访问检查的调用都会失败，因此无法读取或通过 `Instantiate` 实例化它。将需要复制的对象放入场景或道具中（可以保持未激活状态），改为引用该对象。通过 `Instantiate` 创建的副本与原对象属于同一内容。

脚本首次获取对象引用时，游戏就会确定该对象是否属于脚本所在的内容。即使之后更改对象的父对象，这一判定也不会改变。`WasmUtils.GetScopeContext(obj)` 返回判定结果：脚本所在内容的对象为 `CVRScriptScopeContext.Self`，其他能够访问的对象为 `ExternalContent`，预制件资源为 `None`。

## 读取与修改 [#reading-and-changing]

Unity 对象上的大多数读取方法，例如 `transform.position`、`renderer.enabled` 或 `light.color`，既可用于脚本所在内容的对象，也可用于其他能够访问的对象。写入方法及其他修改方法，例如设置 `transform.position`、调用 `SetActive`、`Destroy` 或 `AudioSource.Play`，则只能用于脚本所在内容的对象。少数成员的规则有所不同，可在[类型参考](/wasm/api/types/)中查看对应页面。

大多数 CVR 读取方法（`Player`、`Avatar`、`AvatarPoint`、`Prop`、`Portal` 以及 `LocalPlayer.CharacterController` 的读取方法）和 `Networking` 调用均不进行访问检查。少数 CVR 调用可以作用于任意目标，无论对象属于哪个内容：世界和道具脚本均可在每个客户端调用 `LocalPlayer.Respawn()`、`LocalPlayer.CharacterController` 上的移动方法、`Portal.SetPosition` 和 `SetRotation`，以及 `Avatar` 和 `Prop` 的碰撞层相关方法。道具脚本会在所有已加载该道具且允许其脚本运行的客户端上执行（默认是生成者及其好友的客户端），因此如果在道具中直接调用 `LocalPlayer.CharacterController.MoveTo(...)` 而不加限制，就会移动这些客户端各自的本地玩家。这类调用应仅在需要执行操作的客户端运行，例如通过按钮按下事件触发（只有按下按钮的玩家会执行），或先检查 `WasmUtils.GetOwnerContext()`。

## 调用被拒绝时的行为 [#when-a-call-is-refused]

调用被拒绝时会抛出异常。游戏先记录以下日志。

```text
Transform_set_position_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.
```

随后向脚本抛出异常。当前游戏版本中的异常类型为 `WasmScripting.WasmRemoteException`（而非 `WasmAccessDeniedException`），因此应捕获 `Exception` 并读取异常消息。消息会标明被调用的成员及阻止调用的规则。

| 消息 | 含义 |
| --- | --- |
| `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` | 尝试修改脚本所在内容之外的对象。 |
| `Transform_get_position_1 requires Self or ExternalContent scope, the target object is None.` | 该对象是无法访问的预制件资源。 |
| `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.` | 只有所有者的客户端才能执行该调用，此处指道具生成者的客户端。 |
| `Transform_get_position_1 requires Any owner context, this script runs as None.` | avatar 脚本触发了访问检查（见下文）。 |

每条消息开头的名称对应游戏中的被调用成员，末尾的数字用于区分重载。`Transform_set_position_1` 对应 `transform.position` 的写入方法，`Transform_get_position_1` 对应其读取方法，`Prop_fn_Destroy_1` 对应 `Prop.Destroy()`。

如果没有捕获异常，本次事件剩余的代码会被跳过，模块还会将该异常作为错误再次写入日志（见[脚本的运行方式](architecture.md#when-your-script-throws)）。玩家不会看到任何提示。

对于当前内容类型不提供的调用，例如在道具中调用 `FileStorage.WriteFile` 或设置 `RenderSettings.fog`，情况有所不同：调用不会抛出异常、记录日志或产生效果，有返回值的调用则返回默认值。应在调用前检查内容类型，避免依赖调用后的返回值判断是否成功。

## avatar 脚本 [#avatar-scripts]

在当前游戏版本中，avatar 脚本在所有客户端上运行，包括佩戴者的客户端，但没有所有者。任何访问检查都无法通过，因此所有执行这类检查的成员都会抛出异常。这包括几乎所有 Unity 成员，甚至 `transform.position`、`Time.deltaTime` 等读取方法，以及 `Player.GetUsername()`。读取时会出现 `... requires Any owner context, this script runs as None.`，修改 avatar 自身的对象时会出现 `... requires Self scope, the target object is ExternalContent.`，因为 avatar 的对象也不属于脚本所在内容的范围。CCK 的编辑器测试模式无法复现这一行为，因此在编辑器中正常运行的 avatar 脚本可能会在游戏中失败。

仍可使用的接口包括 `Debug.Log` 及同类方法、`Object.ToString` 和 `Object.GetHashCode`、无需检查的 CVR 读取方法（`Player.GetAllPlayers`、`Player.GetNetworkId`、`Player.GetViewPoint`、`Avatar`、`AvatarPoint`、`Prop` 和 `Portal` 的读取方法，以及 `LocalPlayer.PlayerObject`）、`WasmUtils.GetOwnerContext()`、`Networking` 调用，以及使用 `Vector3`、`Quaternion` 和 `Mathf` 的纯 C# 数学运算。凡是需要产生可见效果或通过网络同步的逻辑，可将其放到由佩戴者生成或附着的道具中（见[avatar 配饰切换](/wasm/examples/avatar/accessory-toggle/)）。

下面的 avatar 脚本只使用当前可用的接口。

```csharp
using CVR;
using UnityEngine;
using WasmScripting;
using Avatar = CVR.Avatar;

// Avatar script: only CVR getters without an access check work in the current game build.
public partial class AvatarReader : WasmBehaviour
{
    private int frames;

    void Update()
    {
        if (++frames % 600 != 0) return;   // counting frames needs no game call

        Avatar avatar = Avatar.GetCurrentAvatar();
        Player wearer = avatar.GetWearer();
        Vector3 head = wearer.GetViewPoint().GetPointPosition();
        Debug.Log("[AvatarReader] " + avatar.GetName() + " worn by " + wearer.GetNetworkId() + ", head at " + head);

        // transform.position, SetActive, Time.deltaTime and GetUsername throw here.
    }
}
```

## 实例 [#worked-examples]

### 道具移动自身部件 [#a-prop-moving-its-own-parts]

道具可以移动自己的子对象，也可以读取其他对象。下例中的道具脚本会在写入前检查对象是否属于自身，并捕获异常，以防检查结果有误。

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class PropMover : WasmBehaviour
{
    public Transform lid;           // a child of this prop
    public Transform somethingElse; // any object, maybe outside the prop

    void Start()
    {
        lid.localPosition += Vector3.up * 0.1f;   // allowed: inside your own content

        Vector3 seen = somethingElse.position;     // reading works on any object you can reach
        if (WasmUtils.GetScopeContext(somethingElse) != CVRScriptScopeContext.Self)
        {
            Debug.Log("[Mover] not ours, only reading it at " + seen);
            return;
        }

        try
        {
            somethingElse.position = seen + Vector3.forward;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Mover] " + e.GetBaseException().Message);
        }
    }
}
```

### 仅限所有者的调用 [#owner-only-calls]

`Prop.Destroy()` 是唯一仅限所有者执行的调用，只有生成者客户端上的道具脚本副本或世界脚本可以调用它。在生成者的客户端调用时，所有客户端上的该道具都会被删除。在其他任何客户端调用时，例如世界脚本响应某个玩家的按钮操作，只会在该客户端隐藏道具。先检查所有者上下文，避免其他客户端抛出异常。

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PropCleaner : WasmBehaviour
{
    [ExternallyVisible]
    public void DeleteThisProp()
    {
        // Only the spawner's copy may delete the prop. Other clients would throw.
        if (WasmUtils.GetOwnerContext() != CVRScriptOwnerContext.Self) return;

        Prop.GetCurrentProp().Destroy();
    }
}
```

### 世界读取玩家数据并移动自身对象 [#a-world-reading-players-and-moving-its-own-objects]

世界脚本可以读取每位玩家的数据，但只能移动世界中的对象。下面的脚本会将箭头指向位置最高的玩家。

```csharp
using System.Collections.Generic;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PlayerTracker : WasmBehaviour
{
    public Transform pointer;   // an object in this world
    private readonly List<Player> players = new List<Player>();

    void Start()
    {
        // In a world, OnPlayerJoined also reports the players who were already in the
        // instance when you joined, so OnPlayerJoined skips anyone already in the list.
        players.AddRange(Player.GetAllPlayers());
    }

    void OnPlayerJoined(Player player) { if (!players.Contains(player)) players.Add(player); }
    void OnPlayerLeft(Player player)   { players.Remove(player); }

    void Update()
    {
        Player highest = null;
        float best = float.MinValue;
        foreach (Player p in players)
        {
            if (p == null) continue;
            float y = p.GetViewPoint().GetPointPosition().y;   // reading another player is allowed
            if (y > best) { best = y; highest = p; }
        }

        if (highest != null)
            pointer.position = highest.GetViewPoint().GetPointPosition() + Vector3.up * 0.5f;   // writing your own object
    }
}
```

## 常见问题排查 [#rules-of-thumb]

| 现象 | 原因及处理方式 |
| --- | --- |
| `requires Self scope, the target object is ExternalContent` | 修改了脚本所在内容之外的对象。改为引用自身世界或道具中的子对象，或者通过网络向对象的所有者发送请求。 |
| `the target object is None` | 引用指向预制件资源。改为引用场景或道具内的对象。 |
| `requires Self owner context, this script runs as Other` | 只有生成者的客户端可以执行此调用。先检查 `WasmUtils.GetOwnerContext()`，或向生成者发送消息。 |
| `this script runs as None` | avatar 脚本触发了访问检查。仅使用 [avatar 脚本](#avatar-scripts)中列出的接口，或者将逻辑移入道具。 |
| 没有异常，也没有效果 | 道具或 avatar 脚本调用了仅限世界使用的接口。使用 `#if CVR_SCRIPTING_CONTEXT_WORLD`（见[编写 WASM 脚本](authoring.md#compile-defines)）。 |
| 编辑器中正常，游戏中失败 | 编辑器测试模式以所有者身份运行每个脚本，并授予完整的访问权限。应在游戏中测试，并使用已上传的构建产物和第二个客户端测试仅限所有者的代码，因为 Build & Test 的内容仅存在于本地客户端。 |

## 相关文档 [#related]

[脚本的运行方式](architecture.md)介绍内容类型和对象引用，[世界权限](world-permissions.md)介绍需要玩家授权的功能，[CVR API](api/cvr-bindings.md)说明各项 CVR 调用的规则。
