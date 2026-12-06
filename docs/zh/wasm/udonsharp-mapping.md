---
title: UdonSharp 与 CVR WASM 移植对照
description: "面向 VRChat 创作者的脚本移植参考，说明 UdonSharp 的基类、事件、网络通信、所有权和输入在 CVR WASM 中的对应关系。"
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "73453739e0e9"
---

从 VRChat 转到 CVR 时，大部分 UdonSharp 经验仍然适用。UdonSharp 只接受 C# 的一部分语法和功能，并将代码编译成 VRChat 的 Udon 字节码。CVR WASM 则支持更多 C# 特性，通过 NativeAOT 将代码编译成 WebAssembly，再由 Wasmtime 执行。两者的脚本都继承自脚本行为基类，也都提供类似 `Player` 的 API、玩家、道具和世界相关的事件，以及收发网络消息的接口。

两者的主要差异在于同步方式和语言支持。Udon 会自动同步字段，而在 WASM 中，共享状态都需要通过显式发送消息来同步。WASM 还支持 Udon 不具备的泛型、LINQ、继承、try/catch 和二进制序列化。下文按功能列出对应关系，便于逐项移植脚本。

对照以 UdonSharp（https://github.com/vrchat-community/UdonSharp）和 CCK Wasm 包所附的 `CVR`、`WasmScripting` 存根类（`Assembly-CSharp.dll`）为依据。

## 架构概览 [#high-level-architecture]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| 基类 | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour`（须声明为 `partial`） |
| 运行时 | 自定义的栈式 Udon 虚拟机 | Wasmtime 34，支持通过 epoch 中断抢占执行 |
| 语言支持 | 仅支持 C# 的一部分，不支持泛型、LINQ 和 try/catch，大多数委托也不可用 | 借助 NativeAOT 支持完整的 C#，包括泛型、LINQ、try/catch 和单线程异步 |
| 编译产物 | Udon 汇编代码，保存在 `UdonSharpProgramAsset`（`.asset`）中 | `Assets/WasmModule.wasm` |
| 脚本实例的分配 | 每个组件各有一个 `UdonSharpBehaviour` | 每个内容根对象（avatar、道具或世界）各有一台虚拟机，供多个脚本行为共用 |
| 反射 | 编译器生成存根来模拟反射 | 默认禁用（`<IlcDisableReflection>true</IlcDisableReflection>`），可单独为项目启用 |
| 线程模型 | 单线程 | 单线程（WASM 线程已禁用） |

CVR 端的实现细节可分别查阅[运行时架构](architecture.md)、[运行时生命周期](runtime-lifecycle.md)和[编写 WASM 脚本](authoring.md)。

## 基类对照 [#base-class-mapping]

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

移植基类时容易漏写 `partial`。`WasmBehaviour` 的子类必须采用分部声明，因为源代码生成器会为同一个类生成另一部分，用来实现序列化所需的逻辑（见[编写 WASM 脚本](authoring.md#create-a-behaviour)）。

## 基本概念 [#concepts]

| 概念 | UdonSharp | CVR WASM |
| --- | --- | --- |
| 本地玩家 | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| 远端玩家 | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| 玩家显示名 | `player.displayName` | `player.GetUsername()` |
| 持久用户 ID | `player.userId`（已在公开版本中弃用，跨会话时不稳定） | `player.GetUserId()`，需要取得 `AccessUserIdentity` 世界权限 |
| 网络 ID | `player.playerId`（int） | `player.GetNetworkId()`（short） |
| 世界与场景 | `VRC.SDKBase.Utilities.IsValid(...)` | 对世界脚本而言，场景始终属于“Self”作用域。通过 `CVR.World` 的读取方法获取世界信息 |
| 所有权判定 | `Networking.IsOwner(gameObject)` 或 `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | CVR 不按 GameObject 分配所有权。世界中的各个客户端都自行选出网络 ID 最小的玩家作为权威端，因此选择结果一致（见[权威端的选取与同步](networking.md#authority-patterns)）。当前游戏版本中的 `Networking.GetInstanceOwner()` 不会返回实际的玩家。道具脚本可用 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` 判断当前客户端是否为生成者所在端 |
| 所有权转移 | `Networking.SetOwner(player, gameObject)` | 没有对应的原生机制。若采用网络 ID 最小的玩家作为权威端，该玩家离开时会在 `OnPlayerLeft` 中自动完成交接 |
| 日志记录 | `Debug.Log(...)` | `Debug.Log(...)`（`WasmScripting.Bindings.Manual.DebugLinks` 提供手动绑定） |

完整的玩家 API 见 [CVR 宿主函数的 Player 小节](api/cvr-bindings.md#player)，所有权与作用域规则见[权限与访问控制](permissions.md)。

## 事件回调 [#event-callbacks]

| UdonSharp 事件 | CVR WASM 对应项 | 说明 |
| --- | --- | --- |
| `Start`、`Update`、`LateUpdate`、`FixedUpdate` | 同名事件 | WASM 另有 `PostUpdate`、`PostLateUpdate` 和 `PostFixedUpdate`，供脚本在 Unity 和 CVR 的系统完成更新后运行相应逻辑（见[执行顺序](events.md#execution-order)） |
| `OnEnable`、`OnDisable`、`OnDestroy` | 同名事件 | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | 两者接收的参数类型不同 |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | CVR 事件名带有 `-ed` 后缀 |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | CVR 只传入玩家参数，因此回调无法判断是哪个触发器触发了事件。要分别处理各触发器的事件，使用 Unity 的 `OnTriggerEnter(Collider)`（见[玩家事件](events.md#player-events)） |
| `OnTriggerEnter(Collider)` | 同一事件 | 两边使用相同的 Unity 物理事件，行为一致 |
| `OnCollisionEnter(Collision)` | 同一事件 | |
| `OnPickup`、`OnDrop`（VRCPickup） | 无直接对应事件 | CVR 通过 UnityEvent 的持久化调用，将 `CVRPointer` 或 `CVRInteractable` 的交互接到脚本 |
| `OnPreSerialization`、`OnDeserialization` | 无对应事件 | Udon 自动同步状态，而 CVR 需要显式调用 `Networking.SendMessage` 发送消息，并在 `OnReceiveMessage` 中接收 |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | CVR 提供 `OnInstanceOwnerChange(CVR.Player)`，但当前游戏版本的 `Networking.GetInstanceOwner()` 不会返回实际的玩家，因此应以网络 ID 最小的玩家为权威端，并在 `OnPlayerLeft` 中处理交接 |
| `OnInputJump(bool, UdonInputEventArgs)` | 通过 `CVRInput` 处理跳跃输入。可在 `Update` 中调用 `CVRInput.GetButtonDown(CVRButton.Jump)`，也可订阅 `OnInputReady` |
| `OnAvatarEyeHeightChanged` | 无直接对应事件 | 调用 `LocalPlayer.PlayerObject.GetCurrentHeight()` 读取当前高度，再自行比较前后两次的值 |
| `OnStationEntered(VRCPlayerApi)` | 无直接对应事件 | CVR 使用椅子或座位组件，没有内置的 Station API |
| `VRCPlayerApi.IsUserInVR()` | 没有直接对应的绑定，可通过 `LocalPlayer.GetPlaySpaceOffset()` 的返回值粗略判断。当 `isUsingVr == false` 时，`PlayerSetup.GetPlayerPlaySpaceOffset` 会返回 `Vector3.zero`，因此桌面模式下的偏移始终为零，而 VR 玩家在活动空间中移动后，偏移会变为非零。若 VR 玩家恰好停在追踪中心，读到的偏移也是零 |

[事件](events.md)列出了 CVR 提供的全部事件。

## 网络通信 [#networking]

两者的差异在状态同步和消息收发上最为明显。

### Udon 的联网状态同步 [#networked-state-udons-approach]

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

Udon 会处理网络传输格式、安排序列化时机，并向后加入的玩家同步状态。在 CVR 中，这些逻辑都由脚本实现。

### CVR 的联网状态同步 [#networked-state-cvrs-approach]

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

脚本需要自行定义通信协议、选择 SendType，并验证消息是否由权威端发出。CVR 团队认为，这种做法能让带宽用量可预估，也省去了后台的隐式同步，虽然需要多写一些代码。完整实现见[联网计数器示例](examples/06-networked-counter.md)，数据打包方式见 [BufferReader 与 BufferWriter](api/buffer-reader-writer.md)，发送预算和消息丢弃规则见[网络通信](networking.md)。

### 所有权模型 [#ownership-model]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| 所有权粒度 | 每个 `GameObject` 各自有所有者 | 没有内置的分配机制，由脚本为整个实例选出一个权威端 |
| 获取所有权 | `Networking.SetOwner(player, gameObject)` | 无法主动取得所有权，由网络 ID 最小的玩家担任权威端 |
| 释放所有权 | 所有者断开连接时自动释放 | 权威端断开连接即触发交接，由网络 ID 次小的玩家在 `OnPlayerLeft` 中接管 |
| 所有权查询 | `Networking.GetOwner(gameObject)` 或 `IsOwner(gameObject)` | 通过自定义的 `GetAuthority()` 或 `IsAuthority()` 查询，这些辅助方法使用 `Player.GetAllPlayers()` 获取玩家列表 |
| 交接事件 | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`，将离开的玩家传入回调，供选取权威端时排除 |

虽然 CVR 有实例所有者，当前游戏版本的脚本 API 却无法读取这项信息。`Networking.GetInstanceOwner()` 只是占位实现，不会返回实际的玩家，而 `OnInstanceOwnerChange` 只在所有者变更时触发，因此两者都无法用来确定权威端。可采用[权威端的选取与同步](networking.md#authority-patterns)中的辅助方法，按最小网络 ID 选取权威端。网络 ID 在各客户端上是一致的，但 `Player.GetAllPlayers()` 的返回顺序可能不同，因此切勿按玩家在列表中的位置分配职责。

对于道具，若 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` 成立，当前客户端就是生成该道具的一端。当前客户端会将 avatar 脚本的所有者上下文判定为 `None`（见[权限与访问控制](permissions.md)）。

### 跨客户端自定义事件 [#custom-events-across-clients]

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

若消息只发给权威端，先通过自定义的 `GetAuthority()` 辅助方法取得对应玩家，再将 `new short[] { owner.GetNetworkId() }` 作为 `playerIds` 传入。

## 输入 [#input]

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)`（可在 U# 中运行，但受 VRC 限制） | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)` 或 `.WasPressedThisFrame(...)` |
| VRC 输入事件（如 `OnInputJump` 和 `OnInputMoveHorizontal`） | 在 `Update` 中读取 `CVRInput.Movement`、`CVRInput.Look` 或 `CVRInput.InteractRight` 等输入 |
| 通过 `UdonInputEventArgs.floatValue` 设置输入 | 通过 `CVRInput.SetMovement(...)` 写入，只有世界脚本的写入才会生效 |

[CVR 输入](api/cvr-input.md)介绍了双缓冲内存模型及各类脚本的写入权限。

## 存储 [#storage]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| 世界存档的持久化存储 | 没有内置功能，可借助 URL 或 VRCString 对接外部服务 | `WasmScripting.FileStorage` 仅供世界脚本使用，按世界分配配额，数据加密后写入磁盘 |
| 玩家数据的持久化存储 | 没有内置功能 | 使用同一存储机制，在存档文件中按 `Player.GetUserId()` 分开保存各玩家的数据 |
| 会话内状态 | 声明为 `[UdonSynced]` 的字段 | 用 `[WasmSerialized]` 标记私有字段，再通过 `Networking.SendMessage` 在客户端之间同步 |

对于只需在单个世界内长期保留的数据，CVR 提供了更直接的存储方式。相关用法见[文件存储](file-storage.md)、[放置游戏](examples/world/idle.md)和[角色扮演游戏（单人）](examples/world/rpg.md)示例。

## HTTP 与外部 I/O [#http--external-io]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Web 请求 | `VRCImageDownloader` 或 `VRCStringDownloader`，功能有限，且只能访问获准的域名 | 当前游戏版本没有 HTTP 宿主函数，但已能保存 `HttpApiAllowed` 和 `HttpAllowedDomains` 两项世界权限的设置。参阅[世界权限](world-permissions.md) |
| URL 纹理加载 | `VRCImageDownloader.DownloadImage` | 暂不支持，需将纹理随世界一起打包 |
| 原始套接字 | 不支持 | 不支持 |

## 语言特性 [#language-features]

| 特性 | UdonSharp | CVR WASM |
| --- | --- | --- |
| 泛型（`List<T>`、`Dictionary<K,V>`） | 仅支持内置泛型，无法自定义 | 通过 NativeAOT 完整支持 |
| LINQ | 不支持 | 完全支持 |
| `try` / `catch` / `finally` | 支持受限或已禁用 | 完整支持，异常可跨过 WASM 边界传回宿主 |
| `async` / `await` | 不支持 | C# 层面支持，但只在单线程上运行，挂起后会在同一次调用中继续执行 |
| 自定义类（脚本行为类以外） | 通过 `[System.Serializable]` 支持，需遵循特定规则 | 在类上添加 `[WasmSerialized]`，其中的字段按常规规则序列化 |
| 接口 | 不支持 | 支持 |
| 继承 | 只能直接继承 `UdonSharpBehaviour`，不能通过抽象类间接继承 | 支持任意继承层级，也可在继承链中加入抽象类 |
| `struct` | 部分支持 | 完整支持，包括只读结构体和记录结构体 |
| 委托、`Action`、`Func` | 不支持 | 支持 |
| 不安全代码与指针 | 不支持 | WASM 禁止这类操作，也不提供裸指针 |
| 反射 | 只在 `GetProgramVariable` 和 `SendCustomEvent` 中模拟反射 | 默认禁用（`IlcDisableReflection=true`），可单独为项目启用 |
| `Span<T>` / `ReadOnlySpan<T>` | 不支持 | 完整支持，沙箱中广泛使用这两种类型 |

如果某种写法受 UdonSharp 限制，改用常规 C# 写法后通常可在 WASM 中运行。反向移植时，能直接沿用的写法相对较少。

## C# 特性 [#attributes]

| UdonSharp 特性 | CVR WASM 对应项 |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | 没有对应特性，需显式发送网络消息来同步 |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | 不适用 |
| `[FieldChangeCallback("PropertyName")]` | 用属性封装字段，在该属性的写入方法中执行赋值之外的逻辑 |
| `[RecursiveMethod]` | WASM 支持普通递归，无需添加此特性 |
| `[SerializeField]` | 沿用 Unity 中的用法 |
| `[HideInInspector]`、`[Header]`、`[Tooltip]`、`[Range]`、`[Space]` | 支持这些特性，但只有将 `UNITY_EDITOR_ATTRIBUTES` 加入项目的编译常量，构建时才会将它们保留在 WASM 模块中。参阅[可用特性](api/available-attributes.md) |
| `[ExternallyVisible]` | 宿主按名称调用的方法都必须标记此特性，包括 UnityEvent 的持久化监听器（如 Button.onClick）、`CVRInteractable` 和动画事件调用的方法。漏加时，调用不会执行，也没有错误提示。运行时根据枚举名称查找生命周期事件（如 `Start`、`Update`）和游戏事件（如 `OnPlayerJoined`、`OnPlayerLeft`）的处理方法，因此无需标记。参阅[Unity 事件重新绑定](unity-events-rewiring.md#externallyvisible-is-required) |

## 常见移植方案 [#common-porting-patterns]

### 手动同步计数器 [#manual-sync-counter]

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

CVR（由网络 ID 最小的玩家担任唯一的权威端）：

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

[联网计数器示例](examples/06-networked-counter.md)提供了可与 Udon 实现对照的完整 CVR 版本。

### 基于玩家列表的计分板 [#player-list-scoreboard]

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

世界、道具和 avatar 脚本都可调用 `Player.GetAllPlayers()`。如果需要维护一份玩家列表，可在 `OnPlayerJoined` 和 `OnPlayerLeft` 游戏事件中更新，无需轮询。

### Station 与座位组件 [#station--chair]

Udon 内置 Station（`VRCStation`）。CVR 没有内置的 Station 机制，可使用其椅子或座位组件（CCK 中的 `CVRSeat`），通过 UnityEvent 将座位事件接到 `WasmBehaviour`。入座由座位组件处理，WASM 脚本只需监听 UnityEvent。

## 需要调整的 Udon 功能 [#things-that-dont-port-cleanly]

| Udon 功能 | CVR 中的支持情况与用法 |
| --- | --- |
| Udon 的平滑同步 | `[UdonSynced(UdonSyncMode.Linear)]` 和 `Smooth` 会对同步的浮点值进行插值。CVR 没有对应机制，需在脚本中根据本地时间和接收到的状态计算插值 |
| VRChat 的交互层（`OnInteract`、`OnPickup`、`OnPickupUseDown`） | CVR 使用 CCK 的 `CVRPointer` 或 `CVRInteractable` 组件，并通过 UnityEvent 的持久化调用接入交互逻辑 |
| Station | CVR 没有内置的 Station 机制，可用 CCK 的座位组件实现 |
| VRChat 的 Quest 兼容机制 | 各平台发布的 WASM 脚本完全相同，没有按平台区分的版本 |
| URL 内容加载 | CVR 目前只有相应的世界权限标志，尚未开放 HTTP 绑定。现阶段可将原本要下载的内容随世界一起打包 |
| `OnPlayerHeldItemPickupDrop` | 无对应事件 |

## CVR 独有功能 [#things-cvr-has-that-udon-doesnt]

| 功能 | 用途 |
| --- | --- |
| `FileStorage` | 为各个世界分别持久保存存档数据 |
| 更广的 C# 支持范围 | 支持泛型、LINQ、异步和完整的 try/catch |
| 粒度更细的事件 | `PostUpdate`、`PostLateUpdate` 和 `PostFixedUpdate` 在 Unity 和 CVR 的所有系统完成更新后运行 |
| `BufferWriter` / `BufferReader` | 以紧凑的二进制格式打包网络消息 |
| `WorldPermissions` API | 由用户批准脚本请求的权限，例如访问身份信息、使用 HTTP 或提高存储配额 |
| 可写的 `CVRInput`（仅限世界脚本） | 由脚本控制本地玩家的输入 |
| 每个内容根对象对应一台共享虚拟机 | 同一世界中的数百个脚本行为可以共享状态、协同运行，省去为每个组件单独运行虚拟机的开销 |
| 由源代码生成器实现的序列化 | 比 Udon 通过反射实现的同步更紧凑 |

## 代码自动转换的可行性 [#is-a-translation-layer-feasible]

由于两者的运行时有根本差异，逐句将 UdonSharp 代码转换成 WASM 并不现实。WASM 没有与 Udon 按 GameObject 分配所有权直接对应的机制，需要根据设计选择合适的替代方案，例如由网络 ID 最小的玩家担任唯一权威端、由道具生成者担任权威端，或采用分布式点对点模式。对于每个 `[UdonSynced]` 字段，仍需确定广播频率、发送增量还是快照，以及如何为后加入的玩家同步状态，这些都无法由转换工具推断。此外，Udon 禁用了泛型、LINQ 和 try/catch，Udon 代码不会用到这些功能，反向移植时却可能因依赖这些功能而失败。

实际移植时，可参考本页和配套示例逐项改写脚本。[示例](/wasm/examples/)包含 Udon 创作者熟悉的实现方式，例如点击计数器、回合制逻辑、联网状态和文件存储。[脚本验证器](validator.mdx)则可指出从 UdonSharp 移植时的常见问题，包括属性访问（例如在 CVR 中沿用 `player.displayName`，未改用 `player.GetUsername()`）、所有权相关调用和未绑定的类型。

## 相关页面 [#related]

[运行时架构](architecture.md)介绍 WASM 运行时的组成，[权限与访问控制](permissions.md)说明链接器的划分以及所有者和作用域检查。完整的事件清单及签名见[事件](events.md)，消息的收发方式见[网络通信](networking.md)。[示例](/wasm/examples/)提供了可直接测试的常见玩法实现，[未开放的 API](api/not-exposed.md)则列出 CVR 沙箱禁止访问的接口。
