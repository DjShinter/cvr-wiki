---
title: "AI 辅助脚本编写"
description: "让 Claude、Gemini、ChatGPT 或本地模型编写可编译运行的 ChilloutVR WASM 脚本：沙箱规则、系统提示词和检查清单。"
tags: [wasm, ai, authoring]
sourceHash: "9bedf9135059"
---

AI 助手可以编写 CVR WASM 脚本，但必须事先告知助手沙箱允许哪些操作。将下方的系统提示词和 CVR 专用 API 的绑定快照交给助手，再按文末的清单检查生成的代码。AI 生成的脚本出错，大多是因为漏写 `[ExternallyVisible]`、沿用了 VRChat 的写法，或者在道具及 avatar 脚本中使用仅限世界的接口。

CVR WASM 脚本是提前编译为 WebAssembly 模块的 C# 代码，由游戏在沙箱中运行。脚本可调用的 API 范围有限，且有明确的定义。AI 助手往往认为完整的 .NET 库和 Unity API 都可使用，因而生成一些能在普通 C# 项目中编译，但无法通过 CCK 构建或运行时没有任何效果的代码。

## 原始文档的获取方式 [#give-the-assistant-the-raw-pages]

网页读取工具常常只返回渲染后页面的摘要，省略其中的代码块。因此，应让助手读取 Markdown 版本。在任意页面地址后加上 `.md`（例如 https://cvr.wiki/wasm/api/cvr-input.md ），也可提供 https://cvr.wiki/wasm/llms-full.txt 和 https://cvr.wiki/wasm/api/llms-full.txt 获取整个章节，或使用 https://cvr.wiki/llms.txt 获取页面索引。编写道具脚本时，[道具脚本指南](prop-scripting.md)（https://cvr.wiki/wasm/prop-scripting.md ）是最简明且准确的参考，其中列出了 Physics、Camera、Input 和 CVR API 各成员的可用性，并给出了可用的射线检测写法。

## AI 编写代码前必须了解的规则 [#what-the-ai-must-understand-before-it-writes-a-line]

将以下内容粘贴到系统提示词中，例如 Claude 的项目指令、Gemini 的 Gem 上下文、ChatGPT 的自定义指令或 Ollama Modelfile 中的 `SYSTEM`。

```text
You are helping write a CVR WASM script — a partial C# class that extends
WasmScripting.WasmBehaviour, compiled by NativeAOT to WebAssembly and run
inside Wasmtime under the ChilloutVR client. Constraints you MUST respect:

1. The class must be declared `public partial class X : WasmBehaviour`.
   The CCK build emits a companion partial; without `partial` the
   serialization plumbing won't compile.
2. Methods invoked from Unity persistent events (Button.onClick, Toggle.
   onValueChanged, CVRInteractable Method Call actions) MUST be public,
   take no argument or one int/float/string/bool/Object, AND carry the
   [ExternallyVisible] attribute. Without it the call rewires to
   TriggerScriptEvent("X") at build time, but the script has no entry
   for the name and the call silently does nothing. Animation events
   cannot call a script: the game strips all but a few built-in ones.
   Name the event CustomTrigger and put a CVRInteractable on the
   Animator's object with an On Custom Trigger action doing a Method
   Call instead.
3. Lifecycle methods (Start, Update, LateUpdate, FixedUpdate, OnEnable,
   OnDisable, OnDestroy, OnTrigger*, OnCollision*) and CVR game events
   (OnPlayerJoined, OnPlayerLeft, OnPlayerTriggerEnter, OnInstanceOwnerChange,
   OnInputReady, OnWorldPermissionsChanged, OnPropSpawned/Despawned,
   OnPortalCreated/Destroyed) are found by their names and do NOT need
   [ExternallyVisible].
4. Reflection is disabled by default. No System.Reflection.Emit. No
   dynamic. No `Activator.CreateInstance(typeof(...))` patterns.
5. Bound API surface (rough categories — verify each call against the
   docs):
   - WasmScripting.* (FileStorage, WorldPermissions, BufferWriter,
     BufferReader, WasmUtils)
   - CVR.* (LocalPlayer, LocalPlayer.CharacterController, Player,
     Avatar, Prop, AvatarPoint, Portal, World, WorldSettings, CVRInput)
   - Networking and SendType are in CVR in the game but in WasmScripting
     in the CCK copy Unity compiles against: always add both
     `using CVR;` and `using WasmScripting;` and never write either
     namespace out.
   - UnityEngine subset (about 320 bound types across UnityEngine,
     UnityEngine.UI, TMPro, UnityEngine.AI, Unity.AI.Navigation,
     UnityEngine.Animations, UnityEngine.Rendering, UnityEngine.EventSystems,
     UnityEngine.Playables). No SceneManagement, no Audio mixer types.
6. Explicitly NOT exposed: System.IO, System.Net, System.Threading
   (Tasks ok in single-thread mode), System.Reflection.Emit, Application.
   StartCoroutine, Invoke, InvokeRepeating and the WaitFor* types are
   not in the build either; run timers from Update.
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
8. Private fields set in the inspector need [SerializeField], as in
   Unity. [WasmSerialized] on a private field is not shown in the
   inspector; it only carries the value the field holds in the editor
   at build time. Neither attribute is a save system, and neither is
   needed for runtime state between callbacks; use plain fields for
   that, and FileStorage (worlds only) to keep data between visits.
9. Worlds get the full API. Props and avatars get a smaller set of
   calls: no Instantiate/AddComponent/constructors of Unity objects, no
   global RenderSettings/Shader globals/gravity/timeScale, no Input,
   Graphics or compute, no World/WorldSettings/WorldPermissions/FileStorage.
   Those calls compile but do nothing outside worlds (they return 0,
   false or a non-null object that is not real); wrap them in
   #if CVR_SCRIPTING_CONTEXT_WORLD. AddComponent<T>() with one of your
   own WasmBehaviour classes throws in every content type in the current
   game build (it only works in the CCK's test mode in Unity), so put
   that script on its object in Unity, unticked, and set enabled = true
   instead. new Material/Mesh/Texture2D/
   RenderTexture/GameObject are world-only; small value objects such as
   new MaterialPropertyBlock() or new Keyframe() work in props. The game
   also checks what each call may touch: you may only modify objects
   inside your own world, prop or avatar. Avatars: the current game build
   gives avatar scripts no owner, so almost every Unity call throws
   there, including transform.position, SetActive and GetComponent. Only the CVR getters, Networking, WasmUtils and
   Debug.Log run in an avatar. Check each member's badge on its
   https://cvr.wiki/wasm/api/types/ page.
   Compute budget per call: worlds 10-200 ms, props and avatars 2-50 ms.
   Catch Exception and read e.GetBaseException().Message. Never catch a
   specific type: Release builds turn every game error into
   WasmRemoteException, Debug builds wrap every exception,
   WasmRemoteException is missing from the CCK copy Unity compiles
   against, and catch (WasmAccessDeniedException) does not compile in
   the WASM build.
10. Authoritative documentation: https://cvr.wiki/wasm
    — fetch and read pages from there before answering API questions.
11. Most of the API is plain UnityEngine; defer to standard Unity
    documentation for those types (Camera, Mesh, NavMeshAgent, etc.).
    Only the CVR-specific surface listed in
    https://cvr.wiki/wasm/ai-assisted-authoring#cvr-specific-binding-surface-snapshot
    needs special treatment. Write the Unity 2022 member names the CCK
    module offers (Rigidbody.velocity, drag, angularDrag, PhysicMaterial,
    TMP_Text.enableWordWrapping); the game maps them to the Unity 6
    members. Unity 6 names such as linearVelocity, linearDamping or
    PhysicsMaterial do not compile.
12. Fetch pages as Markdown by adding .md to the address, for example
    https://cvr.wiki/wasm/prop-scripting.md. Rendered pages may come back
    summarized without code blocks.
13. Props: UnityEngine.Input is not bound (always 0/false) and OnMouse*
    events are never sent. Read clicks from CVRInput (InteractRight is the
    left mouse button or right trigger, GripRight the right mouse button or
    right grip). Aim with Camera.main, falling back to
    LocalPlayer.PlayerObject.GetViewPoint(). Gate input on
    WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self.
14. Unity compiles every script too, against the CCK's own copy of the
    API and without the WASM build's implicit usings, so write out
    `using System;`, `using System.Linq;` and the rest. CVR.CVRUtils
    (CrashVM) exists only in the WASM build; keep it inside
    #if CVR_SCRIPTING_ENVIRONMENT.
15. Testing: Unity's Play Mode treats every object as the script's own
    and every script as the owner, so access errors, avatar throws and
    the AddComponent failure never show there; test in the game. In the
    current game build Build & Test does not spawn props (the HUD shows
    "Loading local test prop" and nothing appears), so a prop must be
    uploaded and spawned. Build & Test content exists only on the user's
    own client and a test world runs offline, so networking and
    owner-only code need uploaded content and a second client.

When you are unsure whether a binding exists or what its signature is, say
so and refuse to fabricate. Cite the docs page or the CCK type that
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

## CVR 专用绑定范围（快照） [#cvr-specific-binding-surface-snapshot]

> 此快照适用于 CCK 4.0.3-Preview.2-WASM（WASM 模块 0.0.86），每次 CCK 更新后都应重新核对。[绑定列表](/wasm/api/bindings-surface/)列出了 Unity 的绑定，并标明仅限世界的类型。

大部分 API 都来自 Unity。Camera、Mesh、Animator、NavMeshAgent、RectTransform、AudioSource、Material、Texture2D 等类型的行为均符合 Unity 文档的说明，但仅限世界的成员在道具及 avatar 中没有效果。下面这些类由 CVR 添加，因此无法在 Unity 文档中查到。其他 API 则应让 AI 工具以 Unity 文档为准。各表简要列出可用的成员、参数和返回值。各 API 的专门页面有详细说明，在编写较复杂的代码前，应先让 AI 阅读对应页面。

### `WasmScripting` 命名空间：脚本行为基类和运行时服务 [#wasmscripting-namespace-base-behaviour-and-runtime-services]

`WasmBehaviour` 是脚本继承的基类。

| 成员 | 签名 | 说明 |
|---|---|---|
| `[ExternallyVisible]`（方法特性） | 无 | Unity 持久化事件或 `TriggerScriptEvent` 指向的所有公共方法都必须标记此特性，否则调用没有效果。 |
| `[WasmSerialized]`（字段特性） | 无 | 将私有字段在编辑器中的值写入构建结果，无需在 Inspector 中显示该字段。需要在 Inspector 中设置的字段应使用 `[SerializeField]`。此特性不用于存档或保存运行时状态。 |

`BufferWriter`（类，实现 `IDisposable`）和 `BufferReader`（`ref struct`）用于打包和解包消息字节。完整参考见 [BufferReader 和 BufferWriter](/wasm/api/buffer-reader-writer/)。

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

`FileStorage` 是仅限世界的 API，使用方式类似键值存储，受 `WorldPermissions.FileStorageApiAllowed` 权限控制。文件位于本地应用数据文件夹下的 `ChilloutVR/WorldData/<worldId>/LocalStorage/` 中。在当前游戏版本中，创建文件还需要 `FileStorageReadRawFiles` 权限，使用 `ReadFile` 读取不存在的文件名会抛出异常，而 `WriteFile` 指定大于 0 的偏移量时会将数据追加到整个文件的末尾。详情见[文件存储](/wasm/file-storage/)。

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

`WorldPermissions` 用于在运行时向玩家申请权限。

| 成员 | 签名 |
|---|---|
| `CurrentPermissions` | 静态 `WorldPermissions`（当前授权状态） |
| `Request` | `static (WorldPermissions permissions) → void`（每次加载世界时最多弹出一次提示，见[世界权限](/wasm/world-permissions/)） |
| 字段：`AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long`（默认 4 MB） · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

`WasmUtils` 告知脚本当前所处的上下文。`/wasm/permissions/` 说明了各上下文的含义。游戏抛出的异常在 Release 构建中以 `WasmRemoteException` 的形式传入脚本，在 Debug 构建中则会被包装，因此应捕获 `Exception` 并读取 `GetBaseException()`（见[脚本中的异常](/wasm/errors-and-debugging/#exceptions-in-your-script)）。

| 成员 | 签名 |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext`（World / Prop / Avatar，由 `CVR_SCRIPTING_CONTEXT_*` 编译时定义固定，无需调用游戏接口） |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext`（Self / ExternalContent / None） |
| `GetOwnerContext` | `() → CVRScriptOwnerContext`（世界为 `Any`，道具在生成者客户端为 `Self`，其他客户端为 `Other`，avatar 在当前游戏版本中为 `None`） |

### `CVR` 命名空间：游戏 API [#cvr-namespace-game-side-surface]

`Networking` 是运行同一内容的客户端之间的消息总线。在游戏中，它与 `SendType` 均位于 `CVR` 命名空间中，而 Unity 编译时使用的 CCK API 版本仍将它们放在 `WasmScripting` 中，因此应同时写上两条 `using` 语句。世界、道具及 avatar 脚本均可使用此接口，但佩戴者客户端中的 avatar 副本无法向其他客户端中的副本发送消息（见[网络通信](/wasm/networking/#avatar-scripts)）。

| 成员 | 签名 |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)`（可赋值的事件） |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player`（当前游戏版本中仅为占位接口，不会返回真实玩家，因此应采用[网络 ID 最小的权威端选取方式](/wasm/networking/#authority-patterns)） |
| `Ping` | 属性 `int` |
| `GetServerStartTime` | `() → long`（当前游戏版本中返回 0） |
| `GetServerUptime` | `() → long`（当前游戏版本中返回玩家本地时钟的当前 Unix 时间，单位为毫秒） |
| `SendType` | 枚举：`Unreliable`、`UnreliableSequenced`、`Reliable`（前两种均采用不可靠投递） |

静态类 `LocalPlayer` 代表当前客户端的玩家，可在世界和道具中使用。在 avatar 中仅有以下成员可用：`PlayerObject`、`GetPlaySpaceScale`、`GetPlaySpaceOffset` 和 `CharacterController` 的读取方法。

| 成员 | 签名 |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void`（摄像机必须位于脚本所属内容内） |
| `Respawn` | `() → void` |

静态类 `LocalPlayer.CharacterController` 负责本地玩家的移动和物理行为。它有约 140 个成员，完整列表见 [LocalPlayer.CharacterController](/wasm/api/character-controller/)。

| 成员 | 签名 |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)` 以及一个不含旋转参数的重载 |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | 见该页面 |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| 读取或设置行走、飞行、游泳、跳跃、重力和地面相关设置 | `GetMaxWalkSpeed()`、`SetJumpImpulse(float)`、`SetOverrideGravity(...)` 等 |

`Player` 是远端玩家或本地玩家的句柄。

| 成员 | 签名 |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string`（受 `AccessUserIdentity` 权限控制） |
| `GetUsername` | `() → string`（无权限要求） |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void`（当前版本中会抛出异常，应捕获 `Exception`，而非 `NotImplementedException`） |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

`Avatar`、`Prop` 和 `Portal` 是用户内容的句柄，其命名遵循 `Get*()` 的形式。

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

`AvatarPoint` 代表玩家的视点或语音点。视点是 avatar 头部骨骼的子对象，因此其正前方随头部骨骼转动，未必与摄像机朝向完全一致。沿准星方向瞄准时应使用 `Camera.main`。详情见 [CVR API 页面的 AvatarPoint 一节](api/cvr-bindings.md#avatarpoint)。

| 成员 | 签名 |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World` 是当前世界的句柄，仅限世界使用。在当前游戏版本中，世界脚本调用其任意成员都会抛出异常（日志中显示 `NotImplementedException`，但脚本收到的是 `WasmRemoteException`，在 Debug 构建中还会被包装），因此应捕获 `Exception` 或避免调用。

| 成员 | 签名 |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | 属性 `string` |

静态类 `WorldSettings` 仅限世界使用。

| 成员 | 签名 |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

静态类 `CVRInput` 可供各类内容读取玩家输入。通过 `Set*` 覆盖输入时，只有在世界脚本的 `OnInputReady` 内调用才会在游戏中生效。详见 [CVRInput](/wasm/api/cvr-input/)。

| 成员 | 签名 |
|---|---|
| `GetButtonDown` / `WasButtonDown` / `WasPressedThisFrame` / `WasReleasedThisFrame` | `(CVRButton) → bool` |
| `Movement` / `LastMovement` / `MovementDelta` | `static Vector3` |
| `Look` / `LastLook` / `LookDelta` | `static Vector2` |
| `InteractRight` / `InteractLeft` / `GripRight` / `GripLeft`（及其 `Last*` / `*Delta` 变体） | `static float` |
| `SetButton` | `(CVRButton, bool state) → void` |
| `SetAllButtons` | `(CVRButton buttons) → void` |
| `SetMovement` / `SetLook` | `(Vector3) → void` / `(Vector2) → void` |
| `SetInteractRight/Left` / `SetGripRight/Left` | `(float) → void`（均为此签名） |
| `CVRButton` 位标志枚举（`ulong`） | `Jump`、`Sprint`、`InteractRight`、`InteractLeft`、`GripRight`、`GripLeft` |

`CVRCamera`、`CVRPlayerCamera` 和 `CVRPortableCamera` 仅存在于 Unity 编译时使用的 CCK API 版本中。WASM 脚本构建所用的 API 不包含这些类型，因此引用它们的脚本能在 Unity 中编译，却无法通过 CCK 构建（错误为 `CS0246` 或 `CS0103`，或 `CS0234`（写成 `CVR.CVRCamera` 时））。应改用 `Camera.main` 和内容中的摄像机（详情见 [CVR 摄像机](/wasm/api/cvr-camera/)）。`CVRUtils.CrashVM()` 用于主动停止内容中的脚本，仅存在于 WASM 构建中，因此应将其放在 `#if CVR_SCRIPTING_ENVIRONMENT` 内。

### `WasmScripting.ProxyExtensions` [#wasmscriptingproxyextensions]

| 成员 | 签名 |
|---|---|
| `IsDestroyed`（`object` 的扩展方法） | `() → bool`（引用指向的对象已销毁时返回 true，`obj == null` 也会执行相同的检查） |

以上就是 CVR 专用 API 的全部绑定范围。如果 AI 尝试调用其他接口，该接口必须来自标准 UnityEngine 或上述标准 `WasmScripting` API，否则便是凭空编造的接口，AI 应拒绝生成此类调用。

## 供 AI 查阅的文档地址 [#urls-to-feed-the-ai-or-have-it-fetch]

以下页面值得纳入 AI 助手的上下文。

| 页面 | 参考内容 |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | 按类别整理的全部 CVR API 成员。 |
| `/wasm/api/unity-surface/` | Unity API 在脚本中的行为，包括可修改哪些内容中的对象、仅限世界的类型和成员、安全限制及应使用的 Unity 2022 名称。 |
| `/wasm/api/types/` | 每种类型各有一个页面，列出所有已绑定成员及其适用范围，例如 `/wasm/api/types/unityengine/transform/`。 |
| `/wasm/api/not-exposed/` | 沙箱禁止的功能。可省去反复询问 `File.WriteAllText` 等接口为何无法使用的时间。 |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`、`[ExternallyVisible]` 等特性。 |
| `/wasm/events/` | 确切的事件名称和签名。 |
| `/wasm/permissions/` | 世界、道具及 avatar 可以调用哪些接口和访问哪些对象。 |
| `/wasm/world-permissions/` | 向玩家申请 `AccessUserIdentity`、`FileStorageApiAllowed` 及存储配额，并处理仅获部分授权的情况。 |
| `/wasm/unity-events-rewiring/` | 完整说明 `[ExternallyVisible]` 的用途，以及缺少此特性时的行为。 |
| `/wasm/serialization/` | `[WasmSerialized]` 的作用，以及 Inspector 中的哪些值会传入脚本。 |
| `/wasm/networking/` | `Networking.SendMessage` 的重载、`BufferWriter` 和 `BufferReader` 的用法及投递方式。 |
| `/wasm/api/buffer-reader-writer/` | 打包和解包消息的确切语法（AI 工具容易编造不存在的重载）。 |
| `/wasm/errors-and-debugging/` | 验证器的各个诊断 ID 及对应的修复方法，以及脚本能编译却无法正常运行时如何查看游戏日志。 |
| `/wasm/examples/` 和 `/wasm/examples/ports/` | 可直接参考的实例，包括从 UdonSharp 迁移到 WASM 的示例。 |

如果工具支持网页浏览，例如启用了 WebFetch 的 Claude、能检索外部资料的 Gemini 或支持网页浏览的 ChatGPT，应要求它读取上述网址，避免仅凭训练数据作答。

## 各工具的配置与注意事项 [#tool-specific-notes]

| 工具 | 约束内容的设置位置 | 注意事项 |
| --- | --- | --- |
| Claude | 项目指令，将网址作为同一段指令中的参考资料。启用 WebFetch，让助手先阅读绑定页面再回答 API 问题。 | 容易生成很长的 XML 文档注释，可要求只写单行注释，不使用 `<summary>` 块。给出一个 `BufferWriter` 和 `BufferReader` 的示例后，通常就能正确沿用相关写法。 |
| Gemini | Gem。直接提供公开文档的网址作为回答依据，效果通常较稳定。 | 较容易重新尝试使用 `System.Net.Http`，因此每隔几轮就应让它重新查阅文档。它也容易混淆 CVR 的 `Player` 和 VRChat 的 `VRCPlayerApi`。 |
| ChatGPT (GPT-4o, o1, o3, 4.5) | 自定义指令或项目。 | 推理模型擅长规划消息标签表，可先要求模型写明传输格式，再编写代码。4o 足以应对单文件脚本，规模较大的设计宜先单独规划一轮。 |
| Ollama 和本地模型 | Modelfile 中的 `SYSTEM`，尽量缩短内容，因为本地模型更容易丢失上下文。 | 除了极简单的脚本之外，尽量避免使用参数量低于约 80 亿的模型。将较大的任务分成规划 API 范围、编写代码和审查等阶段，使每个阶段都能在较小的上下文中完成。 |

## 用户消息提示词模板 [#a-user-message-prompt-template]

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

要求模型先列出计划使用的绑定，等待确认后再编写代码，可以及早发现大部分凭空编造的 API。

## AI 生成脚本中的常见问题 [#common-pitfalls-ai-assistants-fall-into]

最常见的无报错故障是 Button 的目标方法漏加 `[ExternallyVisible]`。代码看起来正常，也能编译和上传，但点击按钮时没有任何反应。检查 AI 生成的代码中每个 `Button.onClick` 指向的方法，确认均标记了此特性。

`UnityEngine.Input.GetKey(...)` 仅绑定给世界脚本。在道具和 avatar 中应使用 `CVR.CVRInput.GetButtonDown(CVRButton.X)`，或读取 `CVRInput.Movement` 和 `Look` 输入轴。

`System.IO.File`、`StreamReader` 和 `Path.Combine` 均不可用，需要持久化存储时应使用 `WasmScripting.FileStorage`，且仅限世界脚本。有些 AI 会编造 `FileStorage.WriteAllText` 辅助方法，实际只有 `WriteFile(name, Span<byte>)` 及带 `offset` 参数的重载。`HttpClient` 和 `UnityWebRequest` 也不可用。当前游戏版本没有供脚本使用的 HTTP API，HTTP 世界权限仅会被保存。

到处使用 `async Task` 也无法提升并行能力，因为脚本以单线程运行。`async/await` 可以使用，但不会并行执行，也无法启动工作线程。`GameObject.Find` 和 `Transform.Find` 已绑定（`FindObjectOfType` 系列未绑定），但查找操作较慢，最好在 Inspector 中预先绑定引用。

基于 VRChat 的 UdonSharp 资料训练的 AI 工具可能会生成 `Networking.LocalPlayer.IsUserInVR()`、`[UdonSynced]`、`RequestSerialization()` 和 `SendCustomNetworkEvent` 等代码，这些写法在此均不适用。迁移时可参考 [UdonSharp 对照表](/wasm/udonsharp-mapping/)。WASM 也没有 VRChat 的交互事件 `override void Interact()`。应使用 `CVRInteractable`，通过 UnityEvent 绑定标记了 `[ExternallyVisible]` 的目标方法。

AI 助手还容易误以为 `[WasmSerialized]` 可以在方法调用之间保留运行时状态，或在两次访问之间保存状态。此特性只会将私有字段在编辑器中的值写入构建结果。运行时状态应保存在普通字段中，需要在下次访问时保留的数据则应通过 `FileStorage` 保存。

## 发布前检查清单 [#verification-checklist-before-you-ship]

1. 确认类声明为 `public partial`，并继承 `WasmScripting.WasmBehaviour`。
2. 确认 UnityEvent 持久化监听器指向的每个方法均声明为 `public`，并标记 `[ExternallyVisible]`，且 Inspector 中绑定的方法名与脚本中的名称完全一致。
3. 确认脚本未导入 `System.IO`、`System.Net` 或 `System.Reflection.Emit`，也没有大量使用 `System.Threading.Tasks` 的写法。
4. 逐一核对 Unity 和 CVR API 调用，确认在 `/wasm/api/types/` 下的相应类型页面或 `/wasm/api/cvr-bindings/` 中有对应的成员。快速抽查时，可将脚本和这些页面一并交给 AI，让它标出查不到来源的调用。
5. 确认联网代码使用 `BufferWriter` 和 `BufferReader`，并在收到消息时核对 `sender` 是否为预期发送方（例如网络 ID 最小的权威端、道具生成者或指定 ID 对应的玩家），在读取前检查消息长度。
6. 确认需要在 Inspector 中设置的私有字段均标记 `[SerializeField]`，且计数器或 selected[] 数组未标记 `[WasmSerialized]`。
7. 确认脚本没有硬编码的机密信息。其威胁模型与 Lua 相同，脚本的每个字节都会发送给所有客户端。
8. 确认脚本没有将自定义的 `WasmBehaviour` 类通过 `AddComponent<T>()` 添加到对象上，这种调用在当前游戏版本中会抛出异常。在 Unity 中预先将脚本挂到对应对象上，如果初始状态应为禁用，则取消勾选，由代码通过 `enabled = true` 启用。
9. 确认已在游戏中测试。世界可用 Build & Test 测试，道具需上传并生成后测试（当前游戏版本中的 Build & Test 不会生成道具），涉及联网或仅所有者可执行的代码需上传内容并使用第二个客户端测试。仅在 Unity 的 Play Mode 下测试是不够的。

## AI 辅助故障排查 [#what-to-do-when-the-ai-is-stuck]

将 CVR API 中对应类型的页面交给助手（例如 `CVR.Player`），其中列有确切签名。对于 Unity 成员，则提供对应的类型页面，页面会说明成员是否已绑定，并附有 Unity 文档链接。如果仍无法解决问题，让助手编写一个仅使用两三个待确认绑定的小型测试脚本，再上传测试。脚本越小，越容易迅速定位问题。

如果事件分发异常，将构建日志中包含 `[RewireUnityEvents]` 的行交给 AI 分析。按钮在鼠标悬停时会高亮，却始终无法触发事件的情况，通常能从这些日志中找到线索。

如果脚本能通过编译，但在游戏中运行异常，将游戏的 `Player.log` 交给 AI 分析。[编译错误与调试中的 AI 助手一节](/wasm/errors-and-debugging/#for-ai-assistants)介绍了排查流程、日志位置及需要搜索的日志行。

如果某个工具始终无法解决问题，可换用另一个工具重新分析。Claude、Gemini 和 ChatGPT 容易忽略的问题各不相同，多一个独立的分析结果往往能帮助定位问题。

## 另请参阅 [#see-also]

[快速入门](/wasm/quickstart/)介绍如何手动编写脚本，[脚本编写](/wasm/authoring/)涵盖整个脚本生命周期。[Unity 事件重新绑定](/wasm/unity-events-rewiring/)完整说明 `[ExternallyVisible]` 的作用，[权限](/wasm/permissions/)则介绍各类内容可以调用哪些接口和访问哪些对象。来自 VRChat 的创作者和 AI 助手均可查阅 [UdonSharp 对照表](/wasm/udonsharp-mapping/)，也可让 AI 参考[示例](/wasm/examples/)中的写法。
