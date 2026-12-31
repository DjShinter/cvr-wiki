---
title: UdonSharp 与 CVR WASM 移植对照
description: "面向 VRChat 创作者的移植参考，介绍 UdonSharp 的基类、事件、网络通信、所有权和输入在 CVR WASM 脚本中的对应关系。"
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "14198d6f7af2"
---

从 VRChat 转到 CVR 时，大部分 UdonSharp 的使用经验仍然适用。UdonSharp 将受限的 C# 子集编译成 VRChat 的 Udon 字节码，CVR WASM 脚本则支持近乎完整的 C#，将代码编译成 WebAssembly，由游戏在沙箱中执行，每次调用都有时间上限。两者都要求脚本继承相应的脚本行为基类，也都提供类似 `Player` 的 API、玩家、道具和世界事件，以及网络消息接口。

两者在状态同步和语言支持方面差异很大。Udon 自动同步字段，而 WASM 需要显式发送消息才能共享状态。WASM 还支持 Udon 不具备的泛型、LINQ、继承、try/catch 和二进制序列化。下列表格逐项列出对应关系，便于分步移植脚本。

对照依据为 UdonSharp（https://github.com/vrchat-community/UdonSharp ），CVR 端则以 CCK 的 WASM 模块附带的、供脚本编译时引用的 `CVR` 和 `WasmScripting` 类为准。

## 架构概览 [#high-level-architecture]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| 基类 | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour`（须声明为 `partial`） |
| 运行时 | Udon 虚拟机（自定义的栈式虚拟机） | 在沙箱中运行的 WebAssembly，每次调用都有时间上限（见[限制](limits.md#compute-budget)） |
| 语言支持 | C# 子集，不支持泛型、LINQ 和 try/catch，大多数委托也不可用 | 支持近乎完整的 C#，采用提前编译（泛型、LINQ、try/catch、单线程异步） |
| 编译产物 | Udon 汇编代码，保存在 `UdonSharpProgramAsset`（`.asset`）中 | `Assets/WasmModule.wasm` |
| 每个对象的脚本数量 | 每个组件各有一个 `UdonSharpBehaviour` | 每份内容（世界、道具或 avatar）各有一个脚本模块，所有脚本行为共用此模块及同一份时间预算、同一个网络通道 |
| 反射 | 通过编译器生成的存根模拟 | 默认关闭，可启用 `enableReflection`（位于 `CCKWasmProjectDescriptor` 上），但模块体积会增大 |
| 线程模型 | 单线程 | 单线程，无工作线程 |

CVR 端的各项规则详见[脚本的运行方式](architecture.md)、[脚本生命周期](runtime-lifecycle.md)和[编写 WASM 脚本](authoring.md)。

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

移植脚本时尤其容易遗漏 `partial`。继承 `WasmBehaviour` 的类必须采用分部声明，因为 CCK 会生成类的另一部分，用于还原 Inspector 设置值和分发事件（见[编写 WASM 脚本](authoring.md#create-a-behaviour)）。

## 基本概念 [#concepts]

| 概念 | UdonSharp | CVR WASM |
| --- | --- | --- |
| 本地玩家 | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| 远端玩家 | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| 玩家显示名 | `player.displayName` | `player.GetUsername()` |
| 持久用户 ID | `player.userId`（已在公开版本中弃用，跨会话时不稳定） | `player.GetUserId()`，需要取得 `AccessUserIdentity` 世界权限 |
| 网络 ID | `player.playerId`（int） | `player.GetNetworkId()`（short） |
| 已销毁的对象 | `VRC.SDKBase.Utilities.IsValid(...)` | `obj == null` 或 `obj.IsDestroyed()`。世界脚本可以修改所在世界场景中的任何对象。 |
| 所有权判定 | `Networking.IsOwner(gameObject)` 或 `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | 没有按 GameObject 分配的所有权。在世界中，各客户端自行选取网络 ID 最小的玩家为权威端，因此选取结果一致（见[权威端的选取与同步](networking.md#authority-patterns)）。当前游戏版本的 `Networking.GetInstanceOwner()` 不会返回实际玩家。对于道具，`WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` 表示本地玩家为生成者。 |
| 所有权转移 | `Networking.SetOwner(player, gameObject)` | 没有原生的对应机制。以网络 ID 最小的玩家为权威端时，该玩家离开后会在 `OnPlayerLeft` 中自动完成交接。 |
| 日志记录 | `Debug.Log(...)` | `Debug.Log(...)`，写入游戏的 `Player.log`（见[编译错误排查与运行时调试](errors-and-debugging.md#where-the-log-is)） |

完整的玩家 API 见 [CVR API 的 Player 小节](api/cvr-bindings.md#player)，所有权和作用域规则见[脚本的访问范围](permissions.md)。

## 事件回调 [#event-callbacks]

| UdonSharp 事件 | CVR WASM 对应项 | 说明 |
| --- | --- | --- |
| `Start`、`Update`、`LateUpdate`、`FixedUpdate` | 同名事件 | WASM 还提供 `PostUpdate`、`PostLateUpdate`、`PostFixedUpdate`，供脚本在 Unity 和 CVR 系统执行完毕后运行逻辑（见[执行顺序](events.md#execution-order)） |
| `OnEnable`、`OnDisable`、`OnDestroy` | 同名事件 | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | 参数类型不同 |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | 注意 CVR 事件名的 `-ed` 后缀 |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | CVR 只传入一个参数，无法判断玩家进入了哪个碰撞体，Unity 的 `OnTriggerEnter(Collider)` 也不会因玩家碰撞体进入而触发。将每个触发区域分别放在独立的 GameObject 上，并各自挂载脚本（见[玩家事件](events.md#player-events)）。 |
| `OnTriggerEnter(Collider)` | 相同 | Unity 物理事件，行为一致 |
| `OnCollisionEnter(Collision)` | 相同 | |
| `OnPickup`、`OnDrop`（VRCPickup） | 无直接对应事件 | CVR 通过持久化 UnityEvent 将 `CVRPointer` / `CVRInteractable` 的交互绑定到脚本 |
| `OnPreSerialization`、`OnDeserialization` | 无对应事件 | Udon 自动同步，CVR 则通过 `Networking.SendMessage` / `OnReceiveMessage` 显式收发消息 |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | CVR 提供 `OnInstanceOwnerChange(CVR.Player)`，但当前游戏版本的 `Networking.GetInstanceOwner()` 不会返回实际玩家，因此采用网络 ID 最小的玩家作为权威端，并在 `OnPlayerLeft` 中处理交接 |
| `OnInputJump(bool, UdonInputEventArgs)` | `CVRInput`：读取 `CVRInput.GetButtonDown(CVRButton.Jump)`（在 `Update` 中），或订阅 `OnInputReady` |
| `OnAvatarEyeHeightChanged` | 无直接对应事件 | 调用 `LocalPlayer.PlayerObject.GetCurrentHeight()` 读取当前高度，自行计算前后两次的差值 |
| `OnStationEntered(VRCPlayerApi)` | 无直接对应事件 | CVR 使用椅子或座位组件，没有内置的 Station API |
| `VRCPlayerApi.IsUserInVR()` | 无直接对应方法。可通过 `LocalPlayer.GetPlaySpaceOffset()` 粗略判断：桌面模式下游戏始终返回零偏移，VR 玩家在活动空间内移动后则返回非零偏移。VR 玩家恰好静止在追踪中心时，返回值也是零。 |

[事件](events.md)列出了 CVR 提供的全部事件。

## 网络通信 [#networking]

网络通信是两者差异最明显的部分。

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

Udon 会自动处理传输格式、序列化时机以及后加入玩家的同步。CVR 中需要自行实现这些逻辑。

### CVR 的联网状态同步 [#networked-state-cvrs-approach]

```csharp
// CVR WASM: explicit messaging
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Counter : WasmBehaviour
{
    private int count;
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

协议的设计、SendType 的选择以及发送者的权威端校验都需要自行处理。CVR 团队将这种方式视为一项优势，因为带宽占用可预期，后台也不会发生脚本未明确安排的同步，不过需要编写更多样板代码。[联网计数器示例](examples/06-networked-counter.md)提供了完整实现，[BufferReader 与 BufferWriter](api/buffer-reader-writer.md)说明了数据打包方式，[网络通信](networking.md)介绍发送预算及消息丢弃规则。

### 所有权模型 [#ownership-model]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| 粒度 | 按 `GameObject` 分配 | 没有内置机制，由脚本为整个实例选取一个权威端 |
| 取得所有权 | `Networking.SetOwner(player, gameObject)` | 无法主动取得所有权，网络 ID 最小的玩家即为权威端 |
| 释放所有权 | 断开连接时自动释放 | 断开连接时自动释放，网络 ID 次小的玩家在 `OnPlayerLeft` 中接管 |
| 查询 | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | 自行编写 `GetAuthority()` / `IsAuthority()` 辅助方法，从 `Player.GetAllPlayers()` 中选取权威端 |
| 交接事件 | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`，将离开的玩家作为需要排除的玩家传入 |

CVR 确实有实例所有者，但当前游戏版本的脚本 API 无法读取。占位方法 `Networking.GetInstanceOwner()` 不会返回实际玩家，而 `OnInstanceOwnerChange` 只在所有者变更时触发，因此两者都无法用于选取权威端。[权威端的选取与同步](networking.md#authority-patterns)介绍了可替代它们的辅助方法，以网络 ID 最小的玩家为权威端。各客户端读取的网络 ID 一致，但 `Player.GetAllPlayers()` 的列表顺序可能不同，因此切勿根据列表中的位置分配角色。

对于道具，可用 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` 判断该道具是否由本地玩家生成。当前客户端中，avatar 脚本的所有者上下文为 `None`（见[脚本的访问范围](permissions.md)）。

### 跨客户端自定义事件 [#custom-events-across-clients]

```csharp
// UdonSharp
SendCustomNetworkEvent(NetworkEventTarget.All, "MyEvent");
SendCustomNetworkEvent(NetworkEventTarget.Owner, "MyOwnerOnlyEvent");
```

```csharp
// CVR WASM: wrap the event name yourself
using var w = new BufferWriter(32);
w.Write((byte)MSG_CUSTOM_EVENT);
w.Write("MyEvent");
Networking.SendMessage(w,
    playerIds: null,                                 // null = broadcast to all others
    sendType: SendType.Reliable);
```

若只需向权威端发送消息，从自定义的 `GetAuthority()` 辅助方法取得对应玩家，再将 `new short[] { owner.GetNetworkId() }` 作为 `playerIds` 传入。

## 输入 [#input]

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)`（可在 U# 中运行，但 VRC 有限制） | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)`，与 `WasButtonDown` 比较可检测按下动作（当前 CCK 模块的 `WasPressedThisFrame` 在松开时也会触发） |
| VRC 输入事件（`OnInputJump`、`OnInputMoveHorizontal` 等） | 读取 `CVRInput.Movement`、`CVRInput.Look`、`CVRInput.InteractRight` 等（在 `Update` 中） |
| 通过 `UdonInputEventArgs.floatValue` 设置输入 | 通过 `CVRInput.SetMovement(...)` 写入，仅在世界脚本中生效 |

[CVR 输入](api/cvr-input.md)介绍输入值的更新时机，以及哪些脚本可以写入输入值。

## 存储 [#storage]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| 世界持久化存档 | 没有内置机制，可借助外部服务变通使用 URL/VRCString | `WasmScripting.FileStorage`，仅限世界脚本，需要玩家授权，存储量受玩家所选的配额限制 |
| 按玩家持久化存储 | 没有内置机制 | 已包含在上述机制中，文件分别保存在每位玩家的电脑上，因此存档天然按玩家区分 |
| 会话内状态 | `[UdonSynced]` 字段 | 各客户端分别保存普通字段，并通过 `Networking.SendMessage` 共享状态 |

对于单个世界的持久化存储，CVR 提供的存储机制很有优势。见[文件存储](file-storage.md)以及[放置游戏](examples/world/idle.md)和[角色扮演游戏](examples/world/rpg.md)示例。

## HTTP 与外部 I/O [#http--external-io]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Web 请求 | `VRCImageDownloader` / `VRCStringDownloader`，功能有限且受域名限制 | 当前游戏版本未向脚本提供 HTTP API。虽然存在 `HttpApiAllowed` 和 `HttpAllowedDomains` 世界权限，但目前只会保存这些设置。见[世界权限](world-permissions.md)。 |
| 从 URL 加载纹理 | `VRCImageDownloader.DownloadImage` | 暂不可用，需将纹理随世界一起打包 |
| 原始套接字 | 不可用 | 不可用 |

## 语言特性 [#language-features]

| 特性 | UdonSharp | CVR WASM |
| --- | --- | --- |
| 泛型（`List<T>`、`Dictionary<K,V>`） | 部分支持：仅支持内置泛型，不支持自定义泛型 | 完整支持（通过 NativeAOT） |
| LINQ | 不支持 | 完整支持 |
| `try` / `catch` / `finally` | 受限或禁用 | 完整支持。捕获 `Exception` 并读取 `e.GetBaseException()`，因为游戏错误和 Debug 构建会改变异常类型（见[脚本中的异常](errors-and-debugging.md#exceptions-in-your-script)） |
| `async` / `await` | 不支持 | 可以编译，但所有逻辑都在同一线程中运行，无法并行执行 |
| 自定义类（非脚本行为） | 使用 `[System.Serializable]`，须遵守特定规则 | 为类或结构体加上 `[System.Serializable]` 和 `partial`，其中每个字段本身都必须可序列化，否则整个类型都会被跳过（见[序列化](serialization.md#your-own-classes-and-structs)）。类上使用 `[WasmSerialized]` 也能构建，但 Unity 不会显示或保存相应字段。 |
| 接口 | 不支持 | 支持 |
| 继承 | 只能直接继承 `UdonSharpBehaviour`，不允许中间的抽象类型 | 支持任意继承链，包括中间的抽象类 |
| `struct` | 部分支持 | 完整支持，包括只读结构体和记录结构体 |
| 委托 / `Action` / `Func` | 不支持 | 支持 |
| Unsafe 代码 / 指针 | 不支持 | 允许，指针指向脚本自身的内存 |
| 反射 | 只为 `GetProgramVariable` / `SendCustomEvent` 模拟反射 | 默认关闭，可启用 `enableReflection`（位于 `CCKWasmProjectDescriptor` 上） |
| `Span<T>` / `ReadOnlySpan<T>` | 不支持 | 完整支持，收到的网络消息和文件内容均以 span 形式提供 |

一般来说，遇到 UdonSharp 的语言限制时，使用普通 C# 编写的版本很可能在 WASM 中直接可用。反过来的情况则较少见。

## C# 特性 [#attributes]

| UdonSharp 特性 | CVR WASM 对应项 |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | 无对应特性，使用显式网络通信 |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | 不适用 |
| `[FieldChangeCallback("PropertyName")]` | 自行将字段封装为属性，在 setter 中实现相应的副作用 |
| `[RecursiveMethod]` | 无需使用，WASM 支持普通递归 |
| `[SerializeField]` | 与 Unity 中的用法相同，私有字段会显示在 Inspector 中，字段值也会传入脚本 |
| `[HideInInspector]`、`[Header]`、`[Tooltip]`、`[Range]`、`[Space]` | 支持，但除非在项目的编译常量中加入 `UNITY_EDITOR_ATTRIBUTES`，否则这些特性会从 WASM 模块中移除。见[可用特性](api/available-attributes.md)。 |
| `[ExternallyVisible]` | 游戏按方法名调用的方法都必须带有此特性，包括 UnityEvent 持久化监听器（Button.onClick 等）和 `CVRInteractable` 的 Method Call 动作所调用的公共方法。方法须不接收实参，或只接收一个 `int`、`float`、`string`、`bool` 或 `Object` 实参。遗漏此特性时，调用不会生效，也不会报错。动画事件无法直接调用脚本，因为游戏只保留少量内置动画事件。将事件命名为 `CustomTrigger`，在 Animator 所在对象上添加 `CVRInteractable`，再添加执行 Method Call 的 On Custom Trigger 动作。生命周期事件（`Start`、`Update` 等）和游戏事件（`OnPlayerJoined`、`OnPlayerLeft` 等）会按名称识别，无需此特性。见[从 Unity 事件调用脚本](unity-events-rewiring.md#externallyvisible-is-required)。 |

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

CVR（选取网络 ID 最小的玩家为唯一权威端）：

```csharp
using System;
using CVR;
using TMPro;
using WasmScripting;

// World script. Any player can call Bump; the authority applies it and sends the count to everyone.
public partial class Counter : WasmBehaviour
{
    public TMP_Text display;
    private int count;
    private const byte MsgCount = 1, MsgBump = 2;

    void Start() { Networking.OnReceiveMessage += OnNet; Refresh(); }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void Bump()
    {
        if (IsAuthority()) { count++; Broadcast(); return; }
        Player authority = GetAuthority();
        if (authority == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgBump);
        Networking.SendMessage(w, new short[] { authority.GetNetworkId() }, SendType.Reliable);
    }

    // Catch newcomers up, and let the next authority resend when the current one leaves.
    public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
    public void OnPlayerLeft(Player player) { if (IsAuthority(player)) Broadcast(); }

    void OnNet(Player sender, Span<byte> msg)
    {
        var r = new BufferReader(msg);
        if (r.Remaining < 1) return;
        r.Read(out byte tag);
        if (tag == MsgBump && r.Remaining == 0 && IsAuthority()) { count++; Broadcast(); }
        else if (tag == MsgCount && r.Remaining == 4 && sender == GetAuthority()) { r.Read(out count); Refresh(); }
    }

    void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MsgCount);
        w.Write(count);
        Networking.SendMessage(w, null, SendType.Reliable);
        Refresh();
    }

    void Refresh() { if (display != null) display.text = $"{count}"; }

    // The lowest network id authority, as on the Networking page.
    static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
            if (p != null && p != ignore && (best == null || p.GetNetworkId() < best.GetNetworkId())) best = p;
        return best;
    }

    static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore), me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }
}
```

[联网计数器示例](examples/06-networked-counter.md)分步介绍了权威端的选取与同步。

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

`Player.GetAllPlayers()` 在世界、道具和 avatar 中均可使用。如果需要持续维护一份玩家列表，通过 `OnPlayerJoined` / `OnPlayerLeft` 游戏事件更新即可，无需轮询。

### Station 与座位组件 [#station--chair]

Udon 内置了 Station（`VRCStation`），CVR 则提供自己的椅子和座位组件（CCK 的 `CVRSeat`），可通过 UnityEvent 绑定到 `WasmBehaviour`。玩家入座由组件负责，WASM 脚本只需监听相应的 UnityEvent。

## 需要调整的 Udon 功能 [#things-that-dont-port-cleanly]

| Udon 功能 | CVR 中的情况 |
| --- | --- |
| Udon 的同步平滑处理 | `[UdonSynced(UdonSyncMode.Linear)]` 和 `Smooth` 会对同步的浮点数进行插值。CVR 没有对应机制，需要根据本地计时和接收到的状态自行插值。 |
| VRChat 的交互机制（`OnInteract`、`OnPickup`、`OnPickupUseDown`） | CVR 使用 CCK 的 `CVRPointer` / `CVRInteractable` 组件，通过持久化 UnityEvent 绑定交互。 |
| Station | CVR 未内置此机制，使用 CCK 座位组件。 |
| VRChat 的 Quest 兼容机制 | 所有平台使用相同的 WASM 脚本，无需针对不同平台分别提供版本。 |
| URL 加载 | CVR 尚未向脚本提供 HTTP API，目前只有相应的世界权限标志。暂时需要将下载内容改为随内容一起打包。 |
| `OnPlayerHeldItemPickupDrop` | 无对应事件。 |

## CVR 独有功能 [#things-cvr-has-that-udon-doesnt]

| 特性 | 用途 |
| --- | --- |
| `FileStorage` | 按世界保存持久化存档数据。 |
| 更广泛的 C# 语言支持 | 泛型、LINQ、async 和完整的 try/catch。 |
| 更细粒度的事件 | `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate`，在所有 Unity 和 CVR 系统执行完毕后运行。 |
| `BufferWriter` / `BufferReader` | 以紧凑的二进制格式打包网络消息。 |
| `WorldPermissions` API | 由玩家按世界授权的能力，包括访问真实用户 ID、使用文件存储及其配额。 |
| 支持写入的 `CVRInput`（仅限世界脚本） | 通过代码控制本地玩家的输入。 |
| 每份内容一个脚本模块（无需为每个组件单独设置） | 世界内的脚本行为可以直接共享状态，无需为每个组件分别生成程序。 |
| 构建时保存 Inspector 设置值 | Inspector 中设置的字段值无需借助反射即可传入脚本。 |

## 代码自动转换的可行性 [#is-a-translation-layer-feasible]

由于两种运行时存在根本差异，逐句自动将 UdonSharp 代码转换为 WASM 并不现实。Udon 按 GameObject 分配的所有权在 WASM 中没有直接对应机制，合适的替代方案取决于脚本需要选用单一权威端（网络 ID 最小的玩家）、以生成者为权威端，还是采用分布式点对点模式。每个 `[UdonSynced]` 字段都需要确定同步方案（广播频率、发送增量还是快照、如何处理后加入的玩家），这些都无法由转换工具自行推断。Udon 又禁止使用泛型、LINQ 和 try/catch，因此 Udon 代码不会用到这些特性，反向转换则可能导致代码无法正常运行。

实际可行的做法是参考本页和相关示例手动移植。[示例](/wasm/examples/)展示了 Udon 中常见的实现方式，如点击计数器、回合制游戏、联网状态和文件存储。[脚本验证器](validator.mdx)会指出从 UdonSharp 移植时最常见的错误，如属性访问（使用 `player.displayName` 而未使用 `player.GetUsername()`）、所有权调用以及未绑定的类型。

## 相关页面 [#related]

[脚本的运行方式](architecture.md)介绍 WASM 运行时的组织方式，[脚本的访问范围](permissions.md)说明世界、道具和 avatar 脚本可以调用哪些接口、访问哪些对象。[事件](events.md)列出了完整的事件目录和签名，[网络通信](networking.md)介绍如何收发消息。[示例](/wasm/examples/)提供了常见游戏玩法中可直接测试的实现方案，[未开放的 API](api/not-exposed.md)列出了 CVR 端沙箱禁止访问的接口。
