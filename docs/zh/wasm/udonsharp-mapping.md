---
title: UdonSharp 与 CVR WASM 对照
description: "供 VRChat 创作者移植脚本时查阅，介绍如何在 CVR WASM 脚本中实现 UdonSharp 的基类、事件、网络通信、所有权和输入功能。"
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "73453739e0e9"
---

如果你以前在 VRChat 做内容，大部分 UdonSharp 经验都能用上。UdonSharp 把受限的 C# 子集编译成 VRChat 的 Udon 字节码，而 CVR WASM 脚本通过 NativeAOT 把支持范围更广的 C# 代码编译成 WebAssembly，再交给 Wasmtime 执行。两边都需要继承一个脚本行为基类，都提供类似 `Player` 的 API、玩家、道具和世界事件，以及网络消息功能。

两者的主要差别有两处。Udon 会自动同步字段，而 WASM 中的共享状态都要显式发消息来同步。WASM 还支持泛型、LINQ、继承、try/catch 和二进制序列化，这些在 Udon 中都不支持。下表列出了两边的对应关系，方便你逐项移植脚本。

这里以 UdonSharp（https://github.com/vrchat-community/UdonSharp）为对照。CVR 部分以 CCK Wasm 包提供的 `CVR` 和 `WasmScripting` 存根类（`Assembly-CSharp.dll`）为准。

## 整体架构

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| 基类 | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour`（必须声明为 `partial`） |
| 运行时 | Udon 虚拟机（自定义的栈式虚拟机） | Wasmtime 34，通过 epoch 中断抢占执行 |
| 语言支持 | C# 子集，不支持泛型、LINQ 和 try/catch，大多数委托也不支持 | 通过 NativeAOT 支持完整的 C#（泛型、LINQ、try/catch、单线程异步） |
| 编译产物 | Udon 汇编代码，存放在 `UdonSharpProgramAsset`（`.asset`）中 | `Assets/WasmModule.wasm` |
| 单个对象上的脚本 | 每个组件对应一个 `UdonSharpBehaviour` | 每个内容根对象（角色、道具或世界）有一台虚拟机，多个脚本行为共用 |
| 反射 | 由编译器生成存根来模拟 | 默认禁用（`<IlcDisableReflection>true</IlcDisableReflection>`），可按项目启用 |
| 线程 | 单线程 | 单线程（WASM 线程已禁用） |

想深入了解 CVR 一侧的实现，可以看[运行时架构](architecture.md)、[运行时生命周期](runtime-lifecycle.md)和[编写 WASM 脚本](authoring.md)。

## 基类对照

```csharp
// UdonSharp (VRChat)
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

public class Foo : UdonSharpBehaviour
{
    public void Start() { }
    public void Update() { }
}
```

```csharp
// CVR WASM (equivalent shape)
using UnityEngine;
using WasmScripting;

public partial class Foo : WasmBehaviour
{
    public void Start() { }
    public void Update() { }
}
```

最容易漏写的是 `partial`。`WasmBehaviour` 的子类必须加上它，因为源代码生成器还要为同一个类生成另一部分来处理序列化（见[编写 WASM 脚本](authoring.md#create-a-behaviour)）。

## 基本概念

| 概念 | UdonSharp | CVR WASM |
| --- | --- | --- |
| 本地玩家 | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| 远端玩家 | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| 玩家显示名 | `player.displayName` | `player.GetUsername()` |
| 持久用户 ID | `player.userId`（公开接口中已弃用，跨会话时不稳定） | `player.GetUserId()`，需要取得 `AccessUserIdentity` 世界权限 |
| 网络 ID | `player.playerId`（int） | `player.GetNetworkId()`（short） |
| 世界或场景 | `VRC.SDKBase.Utilities.IsValid(...)` | 对世界脚本来说，场景始终在“Self”作用域内。可通过 `CVR.World` 的读取方法获取世界信息 |
| 是否为所有者 | `Networking.IsOwner(gameObject)` 或 `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | 没有按 GameObject 分配的所有权。世界中，各客户端自行选出同一个权威端，也就是网络 ID 最小的玩家（见[权威端的选取与同步](networking.md#authority-patterns)）。当前游戏构建版本中的 `Networking.GetInstanceOwner()` 不会返回实际的玩家。道具中，用 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` 判断当前客户端是否为生成者 |
| 转移所有权 | `Networking.SetOwner(player, gameObject)` | 没有内置的对应操作。采用网络 ID 最小的玩家作为权威端时，该玩家一离开，就会在 `OnPlayerLeft` 中自动完成交接。 |
| 日志 | `Debug.Log(...)` | `Debug.Log(...)`（由 `WasmScripting.Bindings.Manual.DebugLinks` 手动绑定） |

完整的玩家 API 见[CVR 宿主函数中的 Player](api/cvr-bindings.md#player)，所有权和作用域的规则见[权限与访问控制](permissions.md)。

## 事件回调

| UdonSharp 事件 | CVR WASM 对应项 | 说明 |
| --- | --- | --- |
| `Start`、`Update`、`LateUpdate`、`FixedUpdate` | 同名 | WASM 还提供 `PostUpdate`、`PostLateUpdate`、`PostFixedUpdate`，用于在 Unity 和 CVR 系统更新之后运行代码（见[执行顺序](events.md#execution-order)） |
| `OnEnable`、`OnDisable`、`OnDestroy` | 同名 | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | 参数类型不同 |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | 注意后缀 `-ed` |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | CVR 只传一个参数，因此无法从回调中得知是哪个触发器。要按触发器分别处理，请用 Unity 的 `OnTriggerEnter(Collider)`（见[玩家事件](events.md#player-events)）。 |
| `OnTriggerEnter(Collider)` | 相同 | Unity 物理事件，含义相同 |
| `OnCollisionEnter(Collision)` | 相同 | |
| `OnPickup`、`OnDrop`（VRCPickup） | 无直接对应项 | CVR 通过 `CVRPointer` 或 `CVRInteractable` 配合 UnityEvent 的持久化调用来设置交互 |
| `OnPreSerialization`、`OnDeserialization` | 无对应项 | Udon 会自动同步。CVR 则显式调用 `Networking.SendMessage`，再通过 `OnReceiveMessage` 接收 |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | CVR 有 `OnInstanceOwnerChange(CVR.Player)`，但当前游戏构建版本中的 `Networking.GetInstanceOwner()` 不会返回实际的玩家。请选择网络 ID 最小的玩家作为权威端，在 `OnPlayerLeft` 中处理交接 |
| `OnInputJump(bool, UdonInputEventArgs)` | 用 `CVRInput`：在 `Update` 中读取 `CVRInput.GetButtonDown(CVRButton.Jump)`，或订阅 `OnInputReady` |
| `OnAvatarEyeHeightChanged` | 无直接对应项 | 读取 `LocalPlayer.PlayerObject.GetCurrentHeight()`，自行比较前后的值 |
| `OnStationEntered(VRCPlayerApi)` | 无直接对应项 | CVR 使用椅子或座位组件，没有内置的 Station API |
| `VRCPlayerApi.IsUserInVR()` | 无直接绑定。可以用 `LocalPlayer.GetPlaySpaceOffset()` 粗略判断，因为当 `isUsingVr == false` 时，`PlayerSetup.GetPlayerPlaySpaceOffset` 返回 `Vector3.zero`。所以桌面模式下始终为零，VR 玩家在活动空间中一移动，结果就会变成非零。VR 玩家如果刚好停在追踪中心，读到的同样是零。 |

CVR 的完整事件列表见[事件](events.md)。

## 网络通信

网络通信是两者差异最大的地方。

### 联网状态：Udon 的做法

```csharp
// UdonSharp
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class Counter : UdonSharpBehaviour
{
    [UdonSynced(UdonSyncMode.None)] public int count;

    public override void OnDeserialization() { UpdateUi(); }

    public void Increment()
    {
        if (!Networking.IsOwner(gameObject))
            Networking.SetOwner(Networking.LocalPlayer, gameObject);
        count++;
        RequestSerialization();
    }
}
```

Udon 会处理传输格式、序列化时机，以及如何把状态同步给后来加入的玩家。到了 CVR，这些都要你自己实现。

### 联网状态：CVR 的做法

```csharp
// CVR WASM — explicit messaging
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Counter : WasmBehaviour
{
    [WasmSerialized] private int count;
    private const byte MSG_COUNT = 1;

    void Start()   { Networking.OnReceiveMessage += OnNet; }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void OnClicked()
    {
        if (!IsAuthority()) return;              // only the authority writes
        count++;
        Broadcast();
    }

    // The authority sends the count to newcomers, and the next one takes over
    // when it leaves (the leaving player can still be listed here).
    public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
    public void OnPlayerLeft(Player player)   { if (IsAuthority(player)) Broadcast(); }

    // GetInstanceOwner() returns no real player in the current game build,
    // so every client picks the player with the lowest network id.
    private static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
        {
            if (p == null || p == ignore) continue;
            if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
        }
        return best;
    }

    private static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore);
        Player me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }

    private void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_COUNT);
        w.Write(count);
        Networking.SendMessage(w, null, SendType.Reliable);
    }

    private void OnNet(Player sender, Span<byte> msg)
    {
        var r = new BufferReader(msg);
        r.Read(out byte tag);
        if (tag != MSG_COUNT) return;
        Player authority = GetAuthority();
        if (authority == null || sender != authority) return;
        r.Read(out count);
    }
}
```

你需要设计协议、选择 SendType，并确认发送者是权威端。CVR 团队把这看作一种优势，因为带宽用量可预估，也没有后台的隐式同步，代价是要多写一些代码。[联网计数器示例](examples/06-networked-counter.md)提供了完整实现。[BufferReader 与 BufferWriter](api/buffer-reader-writer.md)介绍如何打包数据，[网络通信](networking.md)则说明发送预算和消息丢弃规则。

### 所有权模型

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| 所有权粒度 | 按 `GameObject` 分配 | 没有内置机制，由脚本为整个实例选出一个权威端 |
| 取得所有权 | `Networking.SetOwner(player, gameObject)` | 无法主动取得，网络 ID 最小的玩家就是权威端 |
| 放弃所有权 | 断开连接时自动放弃 | 断开连接时自动放弃，由网络 ID 次小的玩家在 `OnPlayerLeft` 中接手 |
| 查询 | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | 自己编写 `GetAuthority()` / `IsAuthority()` 辅助方法，用 `Player.GetAllPlayers()` 查询 |
| 交接事件 | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`，把离开的玩家传进去，选权威端时排除该玩家 |

CVR 有实例所有者，但当前游戏构建版本的脚本 API 无法读取它。`Networking.GetInstanceOwner()` 是占位实现，不会返回实际的玩家，而 `OnInstanceOwnerChange` 只在所有者变更时触发，所以两者都无法用来确定权威端。[权威端的选取与同步](networking.md#authority-patterns)介绍了如何改用网络 ID 最小的玩家。各客户端看到的网络 ID 相同，但 `Player.GetAllPlayers()` 的返回顺序可能不同，因此不要按玩家在列表中的位置分配职责。

要判断道具是否由你生成，用 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`。当前客户端中，角色脚本的所有者上下文会被判定为 `None`（见[权限与访问控制](permissions.md)）。

### 跨客户端发送自定义事件

```csharp
// UdonSharp
SendCustomNetworkEvent(NetworkEventTarget.All, "MyEvent");
SendCustomNetworkEvent(NetworkEventTarget.Owner, "MyOwnerOnlyEvent");
```

```csharp
// CVR WASM — wrap the event name yourself
using var w = new BufferWriter(32);
w.Write((byte)MSG_CUSTOM_EVENT);
w.Write("MyEvent");
Networking.SendMessage(w,
    playerIds: null,                                 // null = broadcast to all others
    sendType: SendType.Reliable);
```

如果只想发给权威端，从你写的 `GetAuthority()` 辅助方法取得玩家，再把 `new short[] { owner.GetNetworkId() }` 传给 `playerIds`。

## 输入

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)`（在 U# 中能运行，但 VRC 有限制） | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)` / `.WasPressedThisFrame(...)` |
| VRC 输入事件（`OnInputJump`、`OnInputMoveHorizontal` 等） | 在 `Update` 中读取 `CVRInput.Movement`、`CVRInput.Look`、`CVRInput.InteractRight` 等 |
| 通过 `UdonInputEventArgs.floatValue` 设置输入 | 用 `CVRInput.SetMovement(...)` 写入。只有世界脚本中的写入才会生效 |

[CVR 输入](api/cvr-input.md)介绍了采用双缓冲的内存模型，以及哪些脚本可以写入输入。

## 存储

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| 世界持久化存档 | 没有内置功能，可以借用 URL/VRCString 对接外部服务 | `WasmScripting.FileStorage`：仅世界可用，配额按世界计算，数据加密后写入磁盘 |
| 按玩家持久化存储 | 没有内置功能 | 同上，在存档文件中按 `Player.GetUserId()` 分开保存 |
| 会话内状态 | `[UdonSynced]` 字段 | 用 `[WasmSerialized]` 标记私有字段，再用 `Networking.SendMessage` 跨客户端同步 |

如果你的数据只需要在同一个世界中持久保存，CVR 的文件存储用起来更方便。参阅[文件存储](file-storage.md)、[放置游戏](examples/world/idle.md)和[角色扮演游戏（单人）](examples/world/rpg.md)示例。

## HTTP 与外部 I/O

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| 网络请求 | `VRCImageDownloader` / `VRCStringDownloader`，功能受限，且只允许访问特定域名 | 当前构建版本没有 HTTP 宿主函数，但已经会保存 `HttpApiAllowed` 和 `HttpAllowedDomains` 世界权限。参阅[世界权限](world-permissions.md)。 |
| 从 URL 加载纹理 | `VRCImageDownloader.DownloadImage` | 暂不支持，请把纹理随世界一起打包 |
| 原始套接字 | 不支持 | 不支持 |

## 语言特性

| 特性 | UdonSharp | CVR WASM |
| --- | --- | --- |
| 泛型（`List<T>`、`Dictionary<K,V>`） | 部分支持，只能用内置泛型，不能自定义 | 完全支持（通过 NativeAOT） |
| LINQ | 不支持 | 完全支持 |
| `try` / `catch` / `finally` | 受限或禁用 | 完全支持，异常会跨过 WASM 边界传回宿主 |
| `async` / `await` | 不支持 | C# 层面支持，但只在单线程上运行（后续代码在同一次调用中继续执行） |
| 自定义类（非脚本行为） | 通过 `[System.Serializable]` 支持，有专门的规则 | 在类上加 `[WasmSerialized]`，字段按常规规则序列化 |
| 接口 | 不支持 | 支持 |
| 继承 | 只支持直接继承 `UdonSharpBehaviour`，不能插入中间抽象类 | 支持任意继承链，包括中间抽象类 |
| `struct` | 部分支持 | 完全支持，包括 readonly struct 和 record struct |
| 委托、`Action`、`Func` | 不支持 | 支持 |
| Unsafe 代码和指针 | 不支持 | 不支持（WASM 会阻止这类操作，也没有裸指针） |
| 反射 | 仅为 `GetProgramVariable` 和 `SendCustomEvent` 提供模拟 | 默认禁用（`IlcDisableReflection=true`），可按项目启用 |
| `Span<T>` / `ReadOnlySpan<T>` | 不支持 | 完全支持，沙箱中广泛使用 |

遇到 UdonSharp 的限制时，可以先试试常规的 C# 写法，在 WASM 中多半能用。反过来移植时，能直接用的情况就少一些。

## 特性

| UdonSharp 特性 | CVR WASM 对应项 |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | 无对应项，请显式发送网络消息 |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | 不适用 |
| `[FieldChangeCallback("PropertyName")]` | 自己用属性封装字段，把额外的处理放进属性的写入方法 |
| `[RecursiveMethod]` | 无需添加，WASM 支持普通递归 |
| `[SerializeField]` | 用法与 Unity 相同 |
| `[HideInInspector]`、`[Header]`、`[Tooltip]`、`[Range]`、`[Space]` | 支持，但必须将 `UNITY_EDITOR_ATTRIBUTES` 加到项目的编译常量中，否则构建时会从 WASM 模块中移除这些特性。参阅[可用的特性](api/available-attributes.md)。 |
| `[ExternallyVisible]` | 宿主按名称调用的方法都要加上它，例如 UnityEvent 持久化监听器（Button.onClick 等）、`CVRInteractable` 和动画事件调用的方法。漏加时，调用没有效果，也不会报错。生命周期事件（`Start`、`Update` 等）和游戏事件（`OnPlayerJoined`、`OnPlayerLeft` 等）按枚举名称扫描，无需添加。参阅[Unity 事件重新绑定](unity-events-rewiring.md#externallyvisible-is-required)。 |

## 常见移植写法

### 手动同步计数器

Udon：

```csharp
[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class Counter : UdonSharpBehaviour
{
    [UdonSynced] public int count;
    public override void OnDeserialization() => display.text = $"{count}";
    public void Bump()
    {
        if (!Networking.IsOwner(gameObject))
            Networking.SetOwner(Networking.LocalPlayer, gameObject);
        count++;
        RequestSerialization();
    }
}
```

CVR（只设一个权威端，由网络 ID 最小的玩家担任）：

```csharp
public partial class Counter : WasmBehaviour
{
    [WasmSerialized] private int count;
    public TMPro.TMP_Text display;
    private const byte MSG = 1;

    void Start() { Networking.OnReceiveMessage += OnNet; Refresh(); }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void Bump()
    {
        if (!IsAuthority()) return;   // lowest network id helper from the Networking page
        count++;
        Broadcast();
        Refresh();
    }

    void OnNet(Player sender, System.Span<byte> msg) { /* accept only from GetAuthority(), then apply */ }
    void Broadcast() { /* pack + Networking.SendMessage */ }
    void Refresh()   { display.text = $"{count}"; }
}
```

[联网计数器示例](examples/06-networked-counter.md)提供了完整的 CVR 版本，便于对照。

### 用玩家列表做计分板

Udon：

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

CVR：

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

`Player.GetAllPlayers()` 在世界、道具和角色中都能使用。如果你要长期保留这份列表，就在 `OnPlayerJoined` 和 `OnPlayerLeft` 游戏事件中更新，无需轮询。

### Station 与座椅

Udon 内置了 Station（`VRCStation`）。在 CVR 中，用 CCK 的椅子或座位组件（`CVRSeat`），再通过 UnityEvent 接到 `WasmBehaviour`。坐下的逻辑由座位组件处理，你的 WASM 脚本只需要监听 UnityEvent。

## 需要调整写法的功能

| Udon 功能 | CVR 中的做法 |
| --- | --- |
| Udon 的平滑同步 | `[UdonSynced(UdonSyncMode.Linear)]` 和 `Smooth` 会对同步的浮点数做插值。CVR 没有对应功能，需要你根据本地时间和收到的状态自行插值。 |
| VRChat 的交互层（`OnInteract`、`OnPickup`、`OnPickupUseDown`） | CVR 用 `CVRPointer` 或 `CVRInteractable` CCK 组件，通过 UnityEvent 的持久化调用设置交互。 |
| Station | CVR 没有内置的对应功能，请用 CCK 的座位组件。 |
| VRChat 的 Quest 兼容机制 | 各平台发布的是同一份 WASM 脚本。 |
| 从 URL 加载 | CVR 还没有 HTTP 绑定，目前只有对应的世界权限标志。暂时把原本要下载的内容随世界一起打包。 |
| `OnPlayerHeldItemPickupDrop` | 无对应项。 |

## CVR 提供而 Udon 没有的功能

| 功能 | 用途 |
| --- | --- |
| `FileStorage` | 按世界持久保存存档数据。 |
| 更完整的 C# 支持 | 支持泛型、LINQ、异步和完整的 try/catch。 |
| 更细的事件划分 | `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate` 会在所有 Unity 和 CVR 系统更新之后运行。 |
| `BufferWriter` / `BufferReader` | 把网络消息打包成紧凑的二进制数据。 |
| `WorldPermissions` API | 由用户批准脚本可用的能力，例如身份信息、HTTP 和存储配额。 |
| 可写的 `CVRInput`（仅限世界脚本） | 通过脚本控制本地玩家的输入。 |
| 每个内容根对象一台虚拟机（多个组件共用） | 同一世界中的几百个脚本行为可以共享状态并协同工作，省去为每个组件运行一台虚拟机的开销。 |
| 通过源代码生成器实现序列化 | 相比 Udon 基于反射的同步方式，实现更紧凑。 |

## 能做一层自动转换吗？

把 UdonSharp 代码逐句转成 WASM 并不现实，因为两者的运行时有根本差异。Udon 按 GameObject 分配所有权，WASM 没有直接对应的机制。该怎么替换，要看你打算采用单一权威端（网络 ID 最小的玩家）、以生成者为权威端，还是采用分布式的点对点模式。每个 `[UdonSynced]` 字段都需要你决定多久广播一次、发送增量还是快照，以及怎么处理后来加入的玩家，转换工具无法替你决定。Udon 禁用了泛型、LINQ 和 try/catch，所以 Udon 代码本来就不会用到这些功能，反向移植时则可能因为用了这些功能而出错。

比较可行的做法是对照本页和示例手动移植。[示例](/wasm/examples/)里有你在 Udon 中就熟悉的写法，例如点击计数、回合制逻辑、联网状态和文件存储。[脚本验证器](validator.mdx)可以标出从 UdonSharp 移植时的常见问题，例如属性访问（在 CVR 中仍沿用 `player.displayName`，漏换成 `player.GetUsername()`）、所有权相关调用，以及未绑定的类型。

## 相关页面

[运行时架构](architecture.md)说明 WASM 运行时如何组织，[权限与访问控制](permissions.md)介绍链接器的划分以及所有者和作用域检查。[事件](events.md)列出了完整的事件和签名，[网络通信](networking.md)介绍如何收发消息。[示例](/wasm/examples/)提供了可直接测试的常见玩法写法，[未开放的 API](api/not-exposed.md)列出了 CVR 沙箱禁止访问的内容。
