---
title: "AI 辅助编写脚本"
description: "用 Claude、Gemini、ChatGPT 或本地 Ollama 模型编写能编译、能运行的 CVR WASM 脚本，提供沙箱规则、可直接粘贴的系统提示词和检查清单。"
tags: [wasm, ai, authoring]
sourceHash: "f7555d36c612"
---

用 AI 助手编写 CVR WASM 脚本时，动手前先让它知道沙箱允许做什么。把下面的系统提示词和 CVR 专用 API 的绑定概览交给它，再按文末的清单检查生成的脚本。最常见的问题是漏加 `[ExternallyVisible]`、照搬 VRChat 的写法，以及在道具或角色脚本里调用仅限世界的 API。

CVR WASM 脚本用 C# 编写，由 NativeAOT 编译成 `.wasm` 模块，然后在 CVR 客户端的 [Wasmtime](https://wasmtime.dev) 中运行。宿主提供的接口不多，范围也很明确。AI 助手往往以为整个 .NET 基础类库都能用，结果写出的代码在普通 C# 项目里能编译，却过不了 CCK 构建时的验证，或者运行时没有任何效果。

## 把 Markdown 原文交给助手

网页抓取工具经常只返回渲染后的页面摘要，漏掉其中的代码块。给助手 Markdown 版的地址，就能避开这个问题。在页面地址末尾加上 `.md`，例如 https://cvr.wiki/wasm/api/cvr-input.md 。要读取整个栏目，可以给它 https://cvr.wiki/wasm/llms-full.txt 和 https://cvr.wiki/wasm/api/llms-full.txt ，页面索引则在 https://cvr.wiki/llms.txt 。如果你要写道具脚本，[道具脚本指南](prop-scripting.md)（https://cvr.wiki/wasm/prop-scripting.md ）是最简明的入门资料，逐项说明了 Physics、Camera、Input 和 CVR API 中哪些成员能用，还给出了一种可用的射线检测写法。

## AI 写代码前需要知道的规则

把下面的内容粘贴到助手的系统提示词中。你可以放在 Claude 的项目指令、Gemini 的 Gem 上下文、ChatGPT 的自定义指令，或 Ollama Modelfile 的 `SYSTEM` 中。

```text
You are helping write a CVR WASM script — a partial C# class that extends
WasmScripting.WasmBehaviour, compiled by NativeAOT to WebAssembly and run
inside Wasmtime under the ChilloutVR client. Constraints you MUST respect:

1. The class must be declared `public partial class X : WasmBehaviour`.
   The CCK build emits a companion partial; without `partial` the
   serialization plumbing won't compile.
2. Methods invoked from Unity persistent events (Button.onClick, Toggle.
   onValueChanged, CVRInteractable, animation events) MUST be public AND
   carry the [ExternallyVisible] attribute. Without it the call rewires
   to TriggerScriptEvent("X") at build time but the guest dispatcher has
   no entry for the name and the call silently no-ops.
3. Lifecycle methods (Start, Update, LateUpdate, FixedUpdate, OnEnable,
   OnDisable, OnDestroy, OnTrigger*, OnCollision*) and CVR game events
   (OnPlayerJoined, OnPlayerLeft, OnPlayerTriggerEnter, OnInstanceOwnerChange,
   OnInputReady, OnWorldPermissionsChanged, OnPropSpawned/Despawned,
   OnPortalCreated/Destroyed) are picked up by enum-name scan and do
   NOT need [ExternallyVisible].
4. Reflection is disabled by default. No System.Reflection.Emit. No
   dynamic. No `Activator.CreateInstance(typeof(...))` patterns.
5. Bound API surface (rough categories — verify each call against the
   docs):
   - WasmScripting.* (Networking, FileStorage, WorldPermissions,
     BufferWriter, BufferReader, WasmUtils)
   - CVR.* (LocalPlayer, LocalPlayer.CharacterController, Player, Avatar,
     Prop, AvatarPoint, Portal, World, WorldSettings, CVRInput)
   - UnityEngine subset (about 320 bound types across UnityEngine,
     UnityEngine.UI, TMPro, UnityEngine.AI, Unity.AI.Navigation,
     UnityEngine.Animations, UnityEngine.Rendering, UnityEngine.EventSystems,
     UnityEngine.Playables). No SceneManagement, no Audio mixer types.
6. Explicitly NOT exposed: System.IO, System.Net, System.Threading
   (Tasks ok in single-thread mode), System.Reflection.Emit, Application.
   UnityEngine.Input works only in world scripts; prefer CVRInput.
7. State sync between clients is byte-oriented via Networking.SendMessage
   + Networking.OnReceiveMessage. Pack with BufferWriter, unpack with
   BufferReader, and dispatch by a leading byte tag. There is NO automatic
   field sync. A single message must stay under 8113 bytes.
   Networking.GetInstanceOwner() is a placeholder in the current game
   build and returns no real player, so never use it (or
   OnInstanceOwnerChange) to pick an authority. Every client picks the
   player with the lowest GetNetworkId() from Player.GetAllPlayers()
   instead; ids match on every client but the list order does not, so
   never assign roles by list position. In a prop the spawner
   (WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self) is the
   authority.
8. [WasmSerialized] persists private state across save/load — NOT runtime
   state between callbacks. Use plain fields for runtime state.
9. Worlds get the full API. Props and avatars link against a smaller
   surface: no Instantiate/AddComponent/constructors of Unity objects, no
   global RenderSettings/Shader globals/gravity/timeScale, no Input,
   Graphics or compute, no World/WorldSettings/WorldPermissions/FileStorage.
   Those calls compile but do nothing outside worlds (they return 0,
   false or a non-null object with handle 0); wrap them in
   #if CVR_SCRIPTING_CONTEXT_WORLD. new Material/Mesh/Texture2D/
   RenderTexture/GameObject are world-only; small value objects such as
   new MaterialPropertyBlock() or new Keyframe() work in props. Each
   binding also checks owner and scope: you may only modify objects
   inside your own content root. Avatars: the current game build gives
   avatar scripts no owner context, so every member with an access check
   throws there, including transform.position, SetActive and
   GetComponent. Only the CVR getters, Networking, WasmUtils and
   Debug.Log run in an avatar. Check each member's badge on its
   https://cvr.wiki/wasm/api/types/ page.
   Compute budget per call: worlds 10-200 ms, props and avatars 2-50 ms.
10. Authoritative documentation: https://cvr.wiki/wasm
    — fetch and read pages from there before answering API questions.
11. Most of the API is plain UnityEngine; defer to standard Unity
    documentation for those types (Camera, Mesh, NavMeshAgent, etc.).
    Only the CVR-specific surface listed in
    https://cvr.wiki/wasm/ai-assisted-authoring#cvr-specific-binding-surface-snapshot
    needs special treatment.
12. Fetch pages as Markdown by adding .md to the address, for example
    https://cvr.wiki/wasm/prop-scripting.md. Rendered pages may come back
    summarized without code blocks.
13. Props: UnityEngine.Input is not bound (always 0/false) and OnMouse*
    events are never sent. Read clicks from CVRInput (InteractRight is the
    left mouse button or right trigger, GripRight the right mouse button or
    right grip). Aim with Camera.main, falling back to
    LocalPlayer.PlayerObject.GetViewPoint(). Gate input on
    WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self.

When you are unsure whether a binding exists or what its signature is, say
so and refuse to fabricate. Cite the docs page or the CCK stub path that
backs every API call you produce.

If you can reach cvr.wiki (the validate_script tool on the MCP server at
https://cvr.wiki/api/mcp, or POST https://cvr.wiki/api/validate), check the
script with target set to world, prop or avatar, fix every error and check
again. If you cannot reach it (many AI sandboxes block outside sites), do
not keep retrying: give the user the script and ask them to paste it into
https://cvr.wiki/wasm/validator and send you any errors it shows. Tell the
user which content types the script is meant to work in. When the user says it compiles but does
not work in game, ask for Player.log (or Player-prev.log if they restarted)
and follow https://cvr.wiki/wasm/errors-and-debugging.md to read it.
```

## CVR 专用绑定列表（版本快照）

> 这份列表对应 CCK 4.0.3-Preview.2-WASM（WASM 模块 0.0.86）。每次 CCK 更新后，请重新核对。Unity 相关的绑定见[绑定列表](/wasm/api/bindings-surface/)，其中标出了仅限世界的类型。

大部分 API 来自 Unity。Camera、Mesh、Animator、NavMeshAgent、RectTransform、AudioSource、Material 和 Texture2D 等类型按 Unity 文档所述运行，但仅限世界的成员在道具和角色中不会生效。下面列的是 CVR 自己添加的类，Unity 文档没有收录。其余 API 让助手查 Unity 文档即可。

下面的表格供你快速确认成员是否存在，以及它接受什么参数、返回什么值。各 API 有自己的参考页面。遇到复杂脚本，先把这些页面交给助手阅读。

### `WasmScripting` 命名空间中的脚本基类和运行时服务

你的脚本继承自基类 `WasmBehaviour`。

| 成员 | 签名 | 说明 |
|---|---|---|
| `[ExternallyVisible]`（方法特性） | 无 | Unity 持久化事件或 `TriggerScriptEvent` 指向的任何公共方法，都必须加上此特性。缺少它时，调用不会执行。 |
| `[WasmSerialized]`（字段特性） | 无 | 让字段值可以保存并在加载时恢复。两次回调之间的运行时状态用普通字段保存。 |

`Networking` 是运行同一内容的客户端之间的消息总线。它可用于世界、道具和角色，其中的调用都无需访问检查，因此在角色脚本中也能运行。

| 成员 | 签名 |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)`（可赋值的事件） |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player`（当前游戏版本中是占位实现，无法返回实际玩家。请用[选取最小网络 ID 的做法](/wasm/networking/#authority-patterns)） |
| `Ping` | `int` 属性 |
| `GetServerStartTime` | `() → long`（Unix 时间戳，单位为毫秒） |
| `GetServerUptime` | `() → long`（毫秒） |
| `SendType` | 枚举值为 `Unreliable`、`UnreliableSequenced`、`Reliable`。前两种都以不可靠方式发送。 |

`BufferWriter`（实现了 `IDisposable` 的类）和 `BufferReader`（`ref struct`）用于打包和解包消息字节。完整参考见 [BufferReader 和 BufferWriter](/wasm/api/buffer-reader-writer/)。

| 成员 | 签名 |
|---|---|
| `BufferWriter` 构造函数 | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`、`(T? value)`、`(ReadOnlySpan<T> value)`、`(T[] value)`，其中 `T : unmanaged` |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`、`(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| `BufferReader` 构造函数 | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`、`(out T? value)`、`(out ReadOnlySpan<T> value)`、`(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`、`(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

`FileStorage` 是仅限世界使用的 API，用法类似键值存储，需要 `WorldPermissions.FileStorageApiAllowed` 权限。文件保存在本地应用数据目录下的 `ChilloutVR/WorldData/<worldId>/LocalStorage/`。当前游戏版本中，创建文件还需要 `FileStorageReadRawFiles`。用 `ReadFile` 读取不存在的文件名会抛出异常，且 `WriteFile` 的偏移量大于 0 时会将数据追加到文件末尾。细节见[文件存储](/wasm/file-storage/)。

| 成员 | 签名 |
|---|---|
| `ReadFile` | `(string fileName) → CVRFile` / `(string fileName, int offset, int length) → CVRFile` |
| `WriteFile` | `(string fileName, Span<byte> bytes) → void` / `(string fileName, Span<byte> bytes, int offset) → void` |
| `DeleteFile` | `(string fileName) → void` |
| `RenameFile` | `(string oldFileName, string newFileName) → void` |
| `FileExists` | `(string fileName) → bool` |
| `GetFiles` | `() → string[]` |
| `GetFileSize` | `(string fileName) → int` |
| `GetTotalSize` / `GetTotalCapacity` | `() → long` / `() → long` |

`WorldPermissions` 用于在运行时向用户申请权限。

| 成员 | 签名 |
|---|---|
| `CurrentPermissions` | 静态 `WorldPermissions`（当前授权状态） |
| `Request` | `static (WorldPermissions permissions) → void`（每个会话可请求一次） |
| 字段 `AccessUserIdentity` `bool`、`FileStorageApiAllowed` `bool`、`FileStorageReadRawFiles` `bool`、`FileStorageStorageLimit` `long`（默认 4 MB）、`HttpApiAllowed` `bool`、`HttpAllowedDomains` `string[]` |

脚本可以通过 `WasmUtils` 了解自己运行在哪种上下文中。各上下文的含义见 `/wasm/permissions/`。

| 成员 | 签名 |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext`（World / Prop / Avatar，由 `CVR_SCRIPTING_CONTEXT_*` 编译符号在构建时确定，无需调用宿主） |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext`（Self / ExternalContent / GameInternal / None） |
| `GetOwnerContext` | `() → CVRScriptOwnerContext`（世界为 `Any`。道具在生成者一端为 `Self`，其他端为 `Other`。当前游戏版本中，角色为 `None`） |

### `CVR` 命名空间中的游戏接口

静态类 `LocalPlayer` 代表运行当前客户端的玩家。它可用于世界和道具。角色只能调用无需访问检查的成员，包括 `PlayerObject`、`GetPlaySpaceScale`、`GetPlaySpaceOffset` 和 `CharacterController` 的读取方法。

| 成员 | 签名 |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void`（摄像机必须在你自己的内容中） |
| `Respawn` | `() → void` |

静态类 `LocalPlayer.CharacterController` 负责本地玩家的移动和物理行为。它有约 140 个成员，完整列表见 [LocalPlayer.CharacterController](/wasm/api/character-controller/)。

| 成员 | 签名 |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)`，另有一个不带旋转参数的重载 |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | 见该类型的参考页 |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| 读取和设置行走、飞行、游泳、跳跃、重力和地面相关参数 | 如 `GetMaxWalkSpeed()`、`SetJumpImpulse(float)`、`SetOverrideGravity(...)` |

`Player` 是指向远端玩家或本地玩家的句柄。

| 成员 | 签名 |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string`（需要 `AccessUserIdentity` 权限） |
| `GetUsername` | `() → string`（无需授权） |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void`（在当前版本中抛出 `NotImplementedException`） |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

`Avatar`、`Prop` 和 `Portal` 是指向用户内容的句柄，读取方法沿用 `Get*()` 的命名惯例。

| 成员 | Avatar | Prop | Portal |
|---|---|---|---|
| `GetAllAvatars` / `GetAllProps`（静态） | `() → Avatar[]` | `() → Prop[]` | 不适用 |
| `GetCurrentAvatar` / `GetCurrentProp`（静态） | `() → Avatar` | `() → Prop` | 不适用 |
| `GetWearer` / `GetSpawner` | `() → Player` | `() → Player` | 属性 `Spawner → Player` |
| `GetName` / `GetContentId` | 均为 `() → string` | 均为 `() → string` | 不适用 |
| `GetRootObject` / `GetRootTransform` | `() → GameObject` / `() → Transform` | 同左 | 属性 `RootObject` / `RootTransform` |
| `GetPosition` / `SetPosition` | 不适用 | 不适用 | `() → Vector3` / `(Vector3) → void` |
| `GetRotation` / `SetRotation` | 不适用 | 不适用 | `() → Quaternion` / `(Quaternion) → void` |
| `IsAnchored` | 不适用 | 不适用 | `() → bool` |
| `Destroy` | 不适用 | `() → void` | 不适用 |
| `SetCollisionExcludeLayers` | `(LayerMask) → void` | `(LayerMask) → void` | 不适用 |
| `GetCollisionExcludeLayers` / `ResetCollisionExcludeLayers` | 均可用 | 均可用 | 不适用 |

`AvatarPoint` 表示玩家的视点或语音位置。视点是角色头部骨骼的子对象，前向方向跟随头部骨骼，与摄像机的朝向可能不同。要按准星方向瞄准，请用 `Camera.main`。详情见 [CVR 宿主函数的 AvatarPoint 一节](api/cvr-bindings.md#avatarpoint)。

| 成员 | 签名 |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World` 是指向当前世界的句柄，只能在世界脚本中使用。当前游戏版本中，每个成员都会抛出 `NotImplementedException`。如果要调用，请捕获这个异常，否则就避开这些成员。

| 成员 | 签名 |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | `string` 属性 |

`WorldSettings` 是仅限世界脚本使用的静态类。

| 成员 | 签名 |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

静态类 `CVRInput` 为所有内容类型提供玩家输入。通过 `Set*` 覆盖的输入值，只有从世界虚拟机的 `OnInputReady` 回调中发出时才会传到游戏。参见 [CVRInput](/wasm/api/cvr-input/)。

| 成员 | 签名 |
|---|---|
| `GetButtonDown` / `WasButtonDown` / `WasPressedThisFrame` / `WasReleasedThisFrame` | `(CVRButton) → bool` |
| `Movement` / `LastMovement` / `MovementDelta` | `static Vector3` |
| `Look` / `LastLook` / `LookDelta` | `static Vector2` |
| `InteractRight` / `InteractLeft` / `GripRight` / `GripLeft`（以及对应的 `Last*` / `*Delta` 变体） | `static float` |
| `SetButton` | `(CVRButton, bool state) → void` |
| `SetAllButtons` | `(CVRButton buttons) → void` |
| `SetMovement` / `SetLook` | `(Vector3) → void` / `(Vector2) → void` |
| `SetInteractRight/Left` / `SetGripRight/Left` | 均为 `(float) → void` |
| 位标志枚举 `CVRButton`（`ulong`） | `Jump`、`Sprint`、`InteractRight`、`InteractLeft`、`GripRight`、`GripLeft` |

CCK 仍有 `CVRCamera`、`CVRPlayerCamera` 和 `CVRPortableCamera` 的存根，但当前 CCK 和游戏版本没有绑定其中任何成员。写脚本时请避开这些类型，详情见 [CVRCamera](/wasm/api/cvr-camera/)。

### `WasmScripting.ProxyExtensions`

| 成员 | 签名 |
|---|---|
| `IsDestroyed`（`object` 的扩展方法） | `() → bool`（当 `UnityEngine.Object` 代理指向已销毁的资源时返回 true） |

以上就是 CVR 专用接口的完整范围。助手若要调用其他接口，应限于标准 UnityEngine 或上面列出的标准 `WasmScripting` 接口。找不到依据的调用就不要写。

## 可以交给 AI 读取的网址

优先把下面这些页面放进助手的上下文。

| 页面 | 提供给 AI 的信息 |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | 按类别列出 `CVR` 导入模块中的所有宿主函数。 |
| `/wasm/api/unity-surface/` | Unity API 实际开放的子集，约有 280 项绑定。 |
| `/wasm/api/not-exposed/` | 沙箱禁用的功能。先读这页，就能少来回追问「为什么 `File.WriteAllText` 用不了」。 |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`、`[ExternallyVisible]` 等特性。 |
| `/wasm/events/` | `ScriptEvent` 枚举中各事件的确切名称和签名。 |
| `/wasm/permissions/` | 链接器的划分，以及所有者和作用域检查。 |
| `/wasm/world-permissions/` | `FileStorageApiAllowed`、`AccessUserIdentity` 等权限。 |
| `/wasm/unity-events-rewiring/` | 详细说明 `[ExternallyVisible]` 的工作方式，以及缺少它时会发生什么。 |
| `/wasm/serialization/` | `[WasmSerialized]` 的工作方式，以及如何区分运行时状态和持久化状态。 |
| `/wasm/networking/` | `Networking.SendMessage` 的重载、`BufferWriter` 和 `BufferReader` 的写法，以及发送类型。 |
| `/wasm/api/buffer-reader-writer/` | 消息打包和解包的准确写法，避免助手编造重载。 |
| `/wasm/errors-and-debugging/` | 各验证器错误 ID 及其修复方法，以及脚本能编译却无法正常运行时如何读游戏日志。 |
| `/wasm/examples/` 和 `/wasm/examples/ports/` | 可参考的完整示例，包括从 UdonSharp 迁移到 WASM 的写法。 |

如果你的工具能浏览网页，例如带 WebFetch 的 Claude、能用外部资料作参考的 Gemini，或支持网页浏览的 ChatGPT，就让它读取这些网址，以文档内容为准。

## 各工具的使用建议

### Claude

可以把整段约束放在项目级指令中，在同一段指令中加一节「参考资料」放这些网址。启用 WebFetch，并告诉 Claude 在回答 API 问题前先读绑定页面。

Claude 常写好几段 XML 文档注释。你可以明确要求「只写单行注释，不要写文档字符串或 `<summary>` 块」。给它看一个同时使用 `BufferWriter` 和 `BufferReader` 的示例，它通常就能照着写。

### Gemini

可以把整段约束放进 Gem。Gemini 比 Claude 更容易回到「直接用 `System.Net.Http` 就行」的思路，因此每隔几轮就让它重新参考文档。直接使用公开文档的网址作为资料来源通常很可靠。

Gemini 有时会混淆 CVR 的 `Player` 类和 VRChat 的 `VRCPlayerApi`，把两者的方法混在一起。尽早检查它用的是哪一套。

### ChatGPT（GPT-4o / o1 / o3 / 4.5）

把约束放到自定义指令或项目里。o1、o3 等推理模型擅长规划消息标签表，可以先让它们写清楚消息的传输格式，再开始写代码。4o 适合单文件脚本。设计涉及多个脚本行为时，先做一轮规划更稳妥。

### Ollama 和本地模型

把约束放进 Modelfile 的 `SYSTEM` 中，尽量简短，本地模型更容易丢失上下文。除了非常简单的脚本，尽量选至少约 80 亿参数的模型。

任务较大时，分几轮做。先规划要用的 API，再写代码，最后审查。每轮所需的上下文都比一次做完这三件事要少。

## 用户消息的提示词模板

```text
Goal: <one sentence>

Required behaviour:
- <bullet>

Constraints:
- WasmBehaviour, partial class.
- Methods called from UI buttons must carry [ExternallyVisible].
- All cross-client state via Networking.SendMessage with byte-tag protocol;
  validate sender on receive.
- No reflection, no IO, no Threading.

Output:
- The .cs file(s) ready to drop into Assets/.
- A short table of the message tags this script defines.

Before writing, list the bindings (which APIs from /wasm/api/*) and events
(from /wasm/events/) you'll use, and ask me to confirm.
```

让模型先列出要用的绑定，等你确认后再写代码，就能提前发现大部分编造出来的 API。

## AI 助手常犯的错误

最常见的无声失败是 Button 绑定的目标方法漏加 `[ExternallyVisible]`。代码看起来没问题，能编译也能上传，实际点击时却没有反应。找出助手输出中每个 `Button.onClick` 绑定的目标方法，确认它们都加了这个特性。

`UnityEngine.Input.GetKey(...)` 只绑定到世界脚本。道具和角色脚本请用 `CVR.CVRInput.GetButtonDown(CVRButton.X)`，或读取 `CVRInput.Movement` 和 `Look` 输入轴。

`System.IO.File`、`StreamReader` 和 `Path.Combine` 都不可用。需要持久化存储时，用 `WasmScripting.FileStorage`。有些助手会编出 `FileStorage.WriteAllText` 这样的辅助方法，实际只有 `WriteFile(name, Span<byte>)` 和带 `offset` 的重载。`HttpClient` 和 `UnityWebRequest` 也没有绑定。CVR 的 HTTP 功能受世界权限控制，见 `/wasm/world-permissions/`。

模块是单线程的，到处写 `async Task` 也无法并行。可以使用 `async/await`，但它不提供并行能力，也无法启动工作线程。运行时可以调用已绑定的 `UnityEngine.Object.Find` 和 `GameObject.Find`，但查找开销较大，最好在 Inspector 里预先设置引用。

用过 VRChat 的 UdonSharp 资料训练的助手，可能会写出 `Networking.LocalPlayer.IsUserInVR()`、`[UdonSynced]`、`RequestSerialization()` 和 `SendCustomNetworkEvent` 等写法。这些在 CVR WASM 中都不适用。迁移时请查阅 [UdonSharp 对照表](/wasm/udonsharp-mapping/)。WASM 也没有 VRChat 的交互事件 `override void Interact()`。要处理交互，请在 `CVRInteractable` 上通过 UnityEvent 绑定方法，并为该方法加上 `[ExternallyVisible]`。

助手也容易误以为要用 `[WasmSerialized]` 才能在方法调用之间保留状态。这个特性只用于保存和加载，运行时状态放在普通字段里即可。

## 发布前的检查清单

1. 类声明为 `public partial`，并继承 `WasmScripting.WasmBehaviour`。
2. 每个 UnityEvent 持久化监听器的目标方法都是 `public`，并加有 `[ExternallyVisible]`。Inspector 中绑定的方法名与脚本完全一致。
3. 没有导入 `System.IO`、`System.Net` 或 `System.Reflection.Emit`，也没有大量使用 `System.Threading.Tasks` 的复杂写法。
4. 每个 Unity 和 CVR API 调用都能在 `/wasm/api/cvr-bindings/` 或 `/wasm/api/unity-surface/` 中找到对应条目。要快速抽查，可以把脚本和绑定页面一起交给 AI，让它标出所有找不到依据的调用。
5. 网络代码使用 `BufferWriter` 和 `BufferReader`。收到消息时核对 `sender` 是否为预期来源，例如网络 ID 最小的权威端、道具生成者或指定 ID 对应的玩家。
6. `[WasmSerialized]` 只加在确实需要保存并在加载时恢复的字段上。计数器或 selected[] 数组放在普通字段里。
7. 脚本里没有硬编码的机密信息。威胁模型与 Lua 相同，每个客户端都会收到脚本的全部字节。

## AI 卡住时怎么办

把各绑定页面引用的 CCK 存根交给助手，例如 `CVR.Player`。这些存根给出了实际的方法签名。如果仍然查不出问题，让它写一个小测试脚本，只调用你拿不准的两三个绑定，再上传测试。脚本越小，定位问题越快。

如果事件没有正常分发，把构建日志中的 `[RewireUnityEvents]` 日志行贴给助手。鼠标悬停时按钮会高亮、点击却不触发的情况，通常能在这些日志里找到线索。

脚本能编译却在游戏中运行异常时，把游戏的 `Player.log` 交给助手。[编译错误与调试中面向 AI 助手的一节](/wasm/errors-and-debugging/#for-ai-assistants)说明了排查流程、日志位置和该搜索哪些日志行。

如果一个工具迟迟解决不了，换一个试试。Claude、Gemini 和 ChatGPT 容易漏掉的问题各不相同，让另一个工具从头看一遍，往往能找到线索。

## 另请参阅

[快速入门](/wasm/quickstart/)介绍如何手写脚本，[脚本编写](/wasm/authoring/)涵盖完整的编写流程。[Unity 事件重新绑定](/wasm/unity-events-rewiring/)详细说明了 `[ExternallyVisible]` 的工作方式，[权限](/wasm/permissions/)介绍链接器的划分，以及所有者和作用域检查。你和助手都可以用 [UdonSharp 对照表](/wasm/udonsharp-mapping/)了解如何迁移 VRChat 脚本，[示例](/wasm/examples/)也有可供助手参考的写法。
