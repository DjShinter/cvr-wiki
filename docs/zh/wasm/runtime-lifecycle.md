---
title: 脚本生命周期
description: "ChilloutVR WASM 脚本的启动时机、构造函数、Awake、OnEnable 和 Start 的执行顺序、每帧执行的内容及移除或重新加载时的行为。"
tags: [wasm, lifecycle]
source: "WasmScripting.WasmRuntimeBehaviour (Assembly-CSharp.dll)"
sourceHash: "1db24a98b7f5"
---

WASM 脚本遵循 Unity 常见的执行顺序（`Awake`、`OnEnable`、`Start`，随后是帧事件），并在此之前通过几个步骤应用 Inspector 中的设置值。世界脚本在所有客户端上运行，avatar 和道具脚本则仅在 Scripts 内容过滤设置允许的客户端上运行。本页介绍脚本从加载到移除的整个生命周期，最后说明测试方法。

## 脚本启动时机 [#when-your-scripts-start]

| 内容 | 模块启动时机 |
| --- | --- |
| 世界 | 加载世界场景期间，在场景中任何对象执行 `Awake` 之前。 |
| 道具 | 加载道具期间，在道具出现之前。 |
| avatar | 为玩家加载 avatar 期间，在 avatar 出现之前。 |

客户端首次加载模块时会进行编译，并将编译结果存入缓存，因此再次加载同一内容时启动速度更快。

模块启动时，游戏会一次性创建该内容中的所有脚本，包括处于活动状态和非活动状态的对象上的脚本。随后，对象进入活动状态时会执行常规的 Unity 回调。

1. 游戏用 `new` 创建各个脚本对象，执行构造函数和字段初始化器。此时还未应用 Inspector 中的设置值。
2. 游戏依次将构建时保存的 Inspector 设置值应用到各个脚本上，每个脚本的值应用完毕后立即调用其 `OnAfterDeserialize`。此时其他脚本可能还未应用设置值，因此不要在 `OnAfterDeserialize` 中读取其他脚本的字段。
3. 对每个处于活动状态的对象执行 `Awake`，如果组件已启用，随后执行 `OnEnable`。
4. 如果组件已启用，则 `Start` 会先于脚本的首次 `Update` 执行。
5. 开始执行帧事件。

由于所有脚本都完成第 1 和第 2 步后才会执行任何 `Awake`，因此在 `Awake` 中可以安全地使用对其他脚本的引用，此时这些脚本的字段已应用 Inspector 中的设置值。非活动对象上的脚本在加载时也会完成第 1 和第 2 步，但要等到对象首次进入活动状态时才会执行 `Awake`。活动对象上已禁用的组件会执行 `Awake`，而 `OnEnable` 和 `Start` 要等组件启用后才会执行。再次禁用和启用时会调用 `OnDisable` 和 `OnEnable`，不会再次执行 `Awake` 或 `Start`。

构造函数、字段初始化器和 `OnAfterDeserialize` 中一旦出现异常，整个模块都会停止运行（见[脚本的运行方式](architecture.md#when-your-script-throws)）。这些步骤应尽量简单，具体的业务逻辑放在 `Awake` 或 `Start` 中执行。

以下脚本会记录每个步骤，可在游戏日志中观察执行顺序。

```csharp
using UnityEngine;
using WasmScripting;

public partial class LifecycleLogger : WasmBehaviour
{
    public string label = "A";
    private int frames;

    public LifecycleLogger()  { Debug.Log("[Life] constructor, label is still the default"); }
    void OnAfterDeserialize() { Debug.Log("[Life] OnAfterDeserialize, label = " + label); }
    void Awake()              { Debug.Log("[Life] Awake " + label); }
    void OnEnable()           { Debug.Log("[Life] OnEnable " + label); }
    void Start()              { Debug.Log("[Life] Start " + label); }

    void Update()
    {
        if (frames++ < 2) Debug.Log("[Life] Update " + label);
    }

    void OnDisable()          { Debug.Log("[Life] OnDisable " + label); }
    void OnDestroy()          { Debug.Log("[Life] OnDestroy " + label); }
}
```

## 逐帧执行 [#every-frame]

活动对象上每个已启用的脚本都会收到自身定义的帧事件。

| 事件 | 执行时机 |
| --- | --- |
| `FixedUpdate` | 每帧随物理步执行零次或多次。物理步的时长取决于玩家的帧率设置或头显刷新率，因此应读取 `Time.fixedDeltaTime`，不能假定为 0.02 秒。 |
| `PostFixedUpdate` | 每个物理步之后，游戏和其他所有脚本均执行完 `FixedUpdate` 时。 |
| `Update` | 每帧一次。 |
| `PostUpdate` | 游戏和其他所有脚本均执行完 `Update` 后。 |
| `LateUpdate` | 每帧一次，在动画更新之后。 |
| `PostLateUpdate` | 在 `LateUpdate` 之后，游戏已更新完本帧所有玩家的姿势。此时可读取最终的骨骼和视点位置。 |
| `OnInputReady` | 每帧一次，在游戏收集完本帧的输入时。 |

游戏触发 `OnPlayerJoined`、`OnPropSpawned` 或网络消息等游戏事件时，相应事件就会在这些帧事件之间送达。帧事件和多数游戏事件只会传给活动对象上已启用的脚本。`OnWorldPermissionsChanged` 则会传给世界中的所有脚本，触发器和碰撞事件也和 Unity 一样会传给已禁用的脚本。[事件](events.md)列出了所有事件及其执行时机。

同一个事件内，各脚本的执行顺序不固定。当前 CCK 中，`[DefaultExecutionOrder]` 可以编译，但没有效果（见[执行顺序](events.md#execution-order)）。

## 脚本运行端 [#who-runs-your-code]

实例中的每个客户端都会加载世界，以及各自玩家的内容过滤设置未屏蔽的所有道具和 avatar。世界脚本在每个客户端上运行。avatar 和道具脚本仅在玩家的 Scripts 内容过滤设置允许的客户端上运行。每位玩家可在 Settings 的 Content Filters 选项卡中分别为 avatar 和道具设置此选项。默认情况下，允许玩家自身及好友的 avatar 和道具上的脚本运行，因此佩戴者或生成者的非好友客户端上完全没有该脚本的副本。玩家通过个人屏蔽设置对 avatar 使用 Force Show 时，不论过滤设置如何，avatar 上的脚本都会在该玩家的客户端运行。对道具使用 Force Show 则没有这种效果。世界不受内容过滤限制。

脚本被移除时，创作者和玩家都不会收到通知。相应客户端上的 avatar 或道具会直接在没有该脚本的情况下运行，既不会收到脚本的任何网络消息，也不会发送消息。因此，制作内容时应保证其在没有脚本的情况下仍有合理的外观和功能。如果在 Content Filter（Experimental 设置）下启用了 Enable Verbose Logging，该玩家的日志会显示类似 `Destroying WasmRuntimeBehaviour on <name>.` 和 `Destroying WasmVMAnchor on <name>.` 的记录。

在一个客户端的副本中执行的操作只有通过[网络通信](networking.md)发送后，才能传到其他客户端。`WasmUtils.GetOwnerContext()` 可供副本判断自身的所有者上下文。

| 内容 | 所有者客户端上的 `GetOwnerContext()` | 其他所有客户端 |
| --- | --- | --- |
| 世界 | `Any` | `Any` |
| 道具 | 生成者的客户端上为 `Self` | `Other` |
| avatar | 当前游戏版本中为 `None`，佩戴者客户端上也一样 | `None` |

对于道具，由生成者客户端上的副本决定状态，再通知其他客户端。对于世界，每个客户端都会运行同一脚本，因此应自行选定权威端。通常选择网络 ID 最小的玩家，每个客户端都能得出相同的结果（见[权威端选取方式](networking.md#authority-patterns)）。当前游戏版本中，`Networking.GetInstanceOwner()` 不会返回有效的玩家，因此不要以此为依据。

后加入的玩家会重新加载内容，其客户端副本从上述第 1 步开始，使用 Inspector 中的设置值，无法直接获得其他客户端已更新的状态，因此应让后加入的玩家向权威端请求当前状态。在世界中，`OnPlayerJoined` 也会对实例中已有的每位玩家触发，因为客户端会先加载世界，再连接到实例。道具或 avatar 加载时，这些玩家已存在，因此不会为他们收到 `OnPlayerJoined`。通过 `Player.GetAllPlayers()` 建立初始玩家列表，在 `Start` 中执行即可。无论哪种方式，都应跳过列表中已有的玩家。

## 运行时创建脚本 [#scripts-created-while-running]

世界脚本可用 `Instantiate` 复制对象。副本上的每个脚本都会被创建，并取得构建时保存的 Inspector 设置值，原对象当前的字段值不会传给副本。随后与其他脚本一样执行 `Awake`、`OnEnable` 和 `Start`。原对象必须是内容中的对象，不能是项目中的预制件资源。

当前游戏版本中，用 `gameObject.AddComponent<MyScript>()` 添加自定义脚本类的组件时，世界和道具脚本都会抛出异常（只有 CCK 在编辑器中的测试模式支持这种调用）。在 Unity 中预先将脚本添加到对象上并禁用组件，需要时再启用。启用时会执行 `OnEnable`，随后 `Start` 会先于下一次 `Update` 执行。

## 脚本停止运行 [#when-scripts-stop]

对对象调用 `SetActive(false)` 或将脚本设为 `enabled = false` 时，会调用 `OnDisable`，该脚本的帧事件也会停止，直到再次启用。世界和道具脚本对所在内容中的对象调用 `Destroy` 时，该对象上的脚本会在帧末执行 `OnDisable` 和 `OnDestroy`。

以下情况会移除整个内容。

| 内容 | 移除时机 |
| --- | --- |
| 道具 | 生成者删除道具、脚本调用 `Prop.Destroy()` 或游戏删除道具时，以及玩家离开实例时。 |
| avatar | 佩戴者更换 avatar 或离开实例时。在观看者的客户端上，avatar 因距离或该玩家设置的 avatar 显示数量上限而持续隐藏 60 秒（默认值）时也会被移除，再次显示时从第 1 步开始加载。 |
| 世界 | 玩家离开世界、加入其他实例或重新加载世界时。 |

此时 Unity 会销毁内容中的对象，游戏也会同时移除模块。此阶段的 `OnDisable` 和 `OnDestroy` 应用于模块内部的清理工作。移除模块时，发送队列中尚未发出的消息会被丢弃，因此重要信息应提前通知其他玩家。字段值和 `static` 字段都会随模块一起消失。要保留数据供下次访问时使用，世界脚本必须通过[文件存储](file-storage.md)保存数据。

世界卸载时，游戏也会重置世界脚本可能修改过的全局设置，例如 `Time.timeScale`、重力、阴影设置、全局着色器值和 NavMesh 数据（见[限制](limits.md#guards)）。再次加载世界时，模块会像首次加载一样，从第 1 步开始使用 Inspector 中的设置值。玩家在世界权限提示框中作出的选择会保留到下次访问（见[世界权限](world-permissions.md)）。

## 生命周期测试 [#testing-the-lifecycle]

在 CCK 控制面板中使用 Build & Test 构建世界或 avatar，并在本地客户端的 ChilloutVR 中加载，使脚本按实际游戏规则运行。当前游戏版本中 Build & Test 无法生成道具，因此需要上传道具并生成后再测试其脚本。CCK 在 Unity 编辑器中的测试模式也能运行脚本。在 CCK 控制面板的 Builder 选项卡中，点击 Selected Content 下拉菜单右侧的小箭头按钮，选择 Test in PlayMode。停止测试时，在同一菜单中选择 Exit PlayMode。脚本的 `Debug.Log` 输出会显示在 Unity 的 Console 中，但此模式下所有脚本都以所有者身份运行，拥有完整访问权限，因此游戏中的访问错误或 avatar 脚本抛出的异常在编辑器中不会出现。

Build & Test 的内容仅存在于本地客户端。测试世界会将本地玩家单独置于本地测试实例，其他玩家也不会收到测试 avatar。测试任何取决于脚本运行端的功能时，应上传内容，并通过另一个客户端加入同一实例，例如使用第二个账号或请好友协助。本地玩家生成的道具在本地客户端上返回 `Self`，在另一个客户端上返回 `Other`。只有通过第二个客户端才能观察后加入的玩家所见的状态。使用默认 Scripts 过滤设置时，好友的客户端会运行本地玩家的 avatar 和道具脚本，陌生玩家的客户端则不会运行。使用好友的客户端（或 Scripts 过滤设置为 Show 的客户端）测试其他副本，再通过非好友的客户端（或将 Scripts 过滤设置为 Hide）检查其他玩家所见的效果。

重启游戏前收集游戏日志，因为每次启动都会覆盖日志。[编译错误排查与运行时调试](errors-and-debugging.md)说明了日志位置及需要关注的内容。

## 相关页面 [#related]

[事件](events.md)列出了全部事件及其签名，[脚本的运行方式](architecture.md)介绍脚本共享的内容和异常处理方式，[序列化](serialization.md)说明 Inspector 中哪些设置值会传给字段，[网络通信](networking.md)介绍如何保持各客户端的状态同步。
