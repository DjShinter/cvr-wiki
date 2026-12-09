---
title: "AI 辅助编写脚本"
description: "使用 Claude、Gemini、ChatGPT 或本地 Ollama 模型编写可编译、可运行的 CVR WASM 脚本，附有沙箱规则、可直接粘贴的系统提示词和发布前检查清单。"
tags: [wasm, ai, authoring]
sourceHash: "74bbd85c48e0"
---

AI 助手可以编写 CVR WASM 脚本，前提是事先向它说明沙箱允许哪些操作。先为助手提供下方的系统提示词和 CVR 专用绑定范围的版本快照，再用文末的清单核对生成的脚本。脚本出现问题通常是因为漏加了 `[ExternallyVisible]`、沿用了 VRChat 的写法，或在道具和 avatar 脚本中调用了仅限世界使用的 API。

CVR WASM 脚本用 C# 编写，经 NativeAOT 编译为 `.wasm` 模块后，由 CVR 客户端中的 [Wasmtime](https://wasmtime.dev) 运行。宿主开放的接口不多，范围也很明确，但 AI 助手往往假定整个 .NET 基础类库都可用。这样生成的代码即使能在普通 C# 项目中编译，也可能无法通过 CCK 构建阶段的验证，或在运行时没有效果且不报错。

## Markdown 版参考资料 [#give-the-assistant-the-raw-pages]

网页抓取工具往往只返回渲染页面的摘要，代码块容易随之丢失，因此应把 Markdown 版地址交给助手。在任意页面地址末尾加上 `.md` 即可，例如 https://cvr.wiki/wasm/api/cvr-input.md 。整栏文档可从 https://cvr.wiki/wasm/llms-full.txt 和 https://cvr.wiki/wasm/api/llms-full.txt 读取，页面索引见 https://cvr.wiki/llms.txt 。编写道具脚本时，[道具脚本指南](prop-scripting.md)（https://cvr.wiki/wasm/prop-scripting.md ）可作为最简明且准确的参考资料。指南逐项标明 Physics、Camera、Input 和 CVR API 中各成员是否可用，并给出可实际运行的射线检测写法。

## 系统提示词与脚本约束 [#what-the-ai-must-understand-before-it-writes-a-line]

将下方内容用作助手的系统提示词，按工具分别粘贴到 Claude 的项目指令、Gemini 的 Gem 上下文、ChatGPT 的自定义指令，或 Ollama Modelfile 的 `SYSTEM` 中。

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

## CVR 专用绑定范围（版本快照） [#cvr-specific-binding-surface-snapshot]

> 以下内容以 CCK 4.0.3-Preview.2-WASM（WASM 模块 0.0.86）为准。每次 CCK 更新后都应重新核对。Unity 绑定见[绑定列表](/wasm/api/bindings-surface/)，其中标明了哪些类型仅限世界使用。

大部分 API 来自 Unity，Camera、Mesh、Animator、NavMeshAgent、RectTransform、AudioSource、Material 和 Texture2D 等类型的行为与 Unity 文档所述一致，但其中仅限世界的成员在道具和 avatar 中不会生效。下文列出的类由 CVR 添加，因此 Unity 文档没有收录。其余 API 可让助手按 Unity 文档处理。

下表可用于快速确认成员是否存在，并查阅参数和返回值。各 API 的参考页面有更详细的说明，编写复杂脚本前应先让助手阅读相应页面。

### `WasmScripting` 命名空间的脚本基类与运行时服务 [#wasmscripting-namespace-base-behaviour-and-runtime-services]

脚本类以 `WasmBehaviour` 为基类。

| 成员 | 签名 | 说明 |
|---|---|---|
| `[ExternallyVisible]`（方法特性） | 无 | Unity 持久化事件或 `TriggerScriptEvent` 调用的公共方法必须标记此特性，否则调用不会生效。 |
| `[WasmSerialized]`（字段特性） | 无 | 保存字段值，以便加载时恢复。两次回调之间的运行时状态无须使用此特性。 |

`Networking` 为运行同一内容的客户端提供消息总线，适用于世界、道具和 avatar。由于其中的调用均无需访问检查，avatar 脚本也能使用这些接口。

| 成员 | 签名 |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)`（可直接赋值的事件） |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player`（当前游戏版本仅有占位实现，无法返回实际玩家，改按[最小网络 ID 选取权威端](/wasm/networking/#authority-patterns)） |
| `Ping` | `int` 属性 |
| `GetServerStartTime` | `() → long`（Unix 时间戳，单位为毫秒） |
| `GetServerUptime` | `() → long`（毫秒） |
| `SendType` | 枚举值包括 `Unreliable`、`UnreliableSequenced` 和 `Reliable`，前两种均采用不可靠投递。 |

使用 `BufferWriter`（实现 `IDisposable` 的类）将消息打包为字节，再用 `BufferReader`（`ref struct`）解包。完整接口见 [BufferReader 和 BufferWriter](/wasm/api/buffer-reader-writer/)。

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

`FileStorage` 仅供世界脚本使用，用法类似键值存储，须有 `WorldPermissions.FileStorageApiAllowed` 权限。文件存放在本地应用数据目录下的 `ChilloutVR/WorldData/<worldId>/LocalStorage/`。在当前游戏版本中，创建文件还需要 `FileStorageReadRawFiles` 权限，`ReadFile` 读取不存在的文件时会抛出异常，而 `WriteFile` 在偏移量大于 0 时会将数据追加到文件末尾。具体行为见[文件存储](/wasm/file-storage/)。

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

脚本通过 `WorldPermissions` 在运行时向用户申请权限。

| 成员 | 签名 |
|---|---|
| `CurrentPermissions` | 静态 `WorldPermissions`（当前已授予的权限） |
| `Request` | `static (WorldPermissions permissions) → void`（每个会话限请求一次） |
| 字段 `AccessUserIdentity` `bool`、`FileStorageApiAllowed` `bool`、`FileStorageReadRawFiles` `bool`、`FileStorageStorageLimit` `long`（默认 4 MB）、`HttpApiAllowed` `bool`、`HttpAllowedDomains` `string[]` |

脚本可通过 `WasmUtils` 查询当前运行上下文，各项取值的含义见 `/wasm/permissions/`。

| 成员 | 签名 |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext`（World / Prop / Avatar，构建时由编译常量 `CVR_SCRIPTING_CONTEXT_*` 确定，查询时无需调用宿主） |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext`（Self / ExternalContent / GameInternal / None） |
| `GetOwnerContext` | `() → CVRScriptOwnerContext`（世界为 `Any`。道具在生成者的客户端上为 `Self`，在其他客户端上为 `Other`。当前游戏版本中的 avatar 为 `None`） |

### `CVR` 命名空间的游戏接口 [#cvr-namespace-game-side-surface]

静态类 `LocalPlayer` 表示当前客户端上的本地玩家，可在世界和道具脚本中使用。avatar 脚本只能调用其中无需访问检查的成员，包括 `PlayerObject`、`GetPlaySpaceScale`、`GetPlaySpaceOffset` 和 `CharacterController` 的读取方法。

| 成员 | 签名 |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void`（摄像机必须位于脚本所在的内容中） |
| `Respawn` | `() → void` |

静态类 `LocalPlayer.CharacterController` 负责控制本地玩家的移动和物理行为，约有 140 个成员，完整列表见 [LocalPlayer.CharacterController](/wasm/api/character-controller/)。

| 成员 | 签名 |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)`，另提供省略旋转参数的重载 |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | 参见该类型的参考页 |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| 行走、飞行、游泳、跳跃、重力及地面设置的读取和写入方法 | 例如 `GetMaxWalkSpeed()`、`SetJumpImpulse(float)` 和 `SetOverrideGravity(...)` |

`Player` 是玩家句柄，可引用远端玩家或本地玩家。

| 成员 | 签名 |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string`（须授予 `AccessUserIdentity` 权限） |
| `GetUsername` | `() → string`（无权限要求） |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void`（当前游戏版本中均会抛出 `NotImplementedException`） |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

`Avatar`、`Prop` 和 `Portal` 都是用户内容的句柄，读取方法按 `Get*()` 的形式命名。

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

`AvatarPoint` 表示玩家的视点或语音点。视点挂在 avatar 的头部骨骼下，正前方随骨骼转动，未必与摄像机朝向完全一致。要沿准星方向瞄准，应使用 `Camera.main`。详见 [CVR 宿主函数中的 AvatarPoint](api/cvr-bindings.md#avatarpoint)。

| 成员 | 签名 |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World` 是当前世界的句柄，仅供世界脚本使用。当前游戏版本中，该类型的所有成员都会抛出 `NotImplementedException`，因此应避免调用，或在调用时捕获该异常。

| 成员 | 签名 |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | `string` 属性 |

静态类 `WorldSettings` 仅供世界脚本使用。

| 成员 | 签名 |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

各种内容的脚本都可通过静态类 `CVRInput` 读取玩家输入。用 `Set*` 覆盖输入时，只有在世界虚拟机的 `OnInputReady` 回调中执行的写入才会在游戏中生效。详情见 [CVR 输入](/wasm/api/cvr-input/)。

| 成员 | 签名 |
|---|---|
| `GetButtonDown` / `WasButtonDown` / `WasPressedThisFrame` / `WasReleasedThisFrame` | `(CVRButton) → bool` |
| `Movement` / `LastMovement` / `MovementDelta` | `static Vector3` |
| `Look` / `LastLook` / `LookDelta` | `static Vector2` |
| `InteractRight` / `InteractLeft` / `GripRight` / `GripLeft`（含各自的 `Last*` / `*Delta` 变体） | `static float` |
| `SetButton` | `(CVRButton, bool state) → void` |
| `SetAllButtons` | `(CVRButton buttons) → void` |
| `SetMovement` / `SetLook` | `(Vector3) → void` / `(Vector2) → void` |
| `SetInteractRight/Left` / `SetGripRight/Left` | 均为 `(float) → void` |
| `CVRButton` 位标志枚举（`ulong`） | `Jump`、`Sprint`、`InteractRight`、`InteractLeft`、`GripRight`、`GripLeft` |

CCK 仍保留 `CVRCamera`、`CVRPlayerCamera` 和 `CVRPortableCamera` 的存根，但当前 CCK 和游戏版本均未绑定这些类型的任何成员，编写脚本时应避开这些类型。详情见 [CVRCamera](/wasm/api/cvr-camera/)。

### `WasmScripting.ProxyExtensions` [#wasmscriptingproxyextensions]

| 成员 | 签名 |
|---|---|
| `IsDestroyed`（`object` 的扩展方法） | `() → bool`（若 `UnityEngine.Object` 代理指向的资源已销毁，则返回 true） |

以上已覆盖全部 CVR 专用绑定。AI 助手若要调用其他接口，应确认它来自标准 UnityEngine 或上文所列的标准 `WasmScripting` 接口，并拒绝生成凭空编造的调用。

## AI 助手的参考资料 [#urls-to-feed-the-ai-or-have-it-fetch]

优先将下列页面纳入助手的上下文。

| 页面 | 参考内容 |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | `CVR` 导入模块的全部宿主函数，按类别分组。 |
| `/wasm/api/unity-surface/` | 实际向脚本开放的 Unity API，约有 280 项绑定。 |
| `/wasm/api/not-exposed/` | 沙箱禁用的功能。先查阅此页，可减少围绕 `File.WriteAllText` 等接口为何不可用的反复问答。 |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`、`[ExternallyVisible]` 等特性。 |
| `/wasm/events/` | `ScriptEvent` 枚举中定义的事件名称和签名。 |
| `/wasm/permissions/` | 世界和道具链接器的分工，以及所有者和作用域检查。 |
| `/wasm/world-permissions/` | `FileStorageApiAllowed`、`AccessUserIdentity` 等权限。 |
| `/wasm/unity-events-rewiring/` | `[ExternallyVisible]` 在整个调用流程中的作用，以及缺少此特性时的行为。 |
| `/wasm/serialization/` | `[WasmSerialized]` 的工作方式，以及运行时状态与持久化状态的区别。 |
| `/wasm/networking/` | `Networking.SendMessage` 的重载、`BufferWriter` 和 `BufferReader` 的用法，以及投递方式。 |
| `/wasm/api/buffer-reader-writer/` | 打包和解包消息的确切语法，供助手核对重载。 |
| `/wasm/errors-and-debugging/` | 验证器报告的各个诊断 ID 及对应的修复方法，以及脚本能编译却无法正常运行时的游戏日志阅读方法。 |
| `/wasm/examples/` 和 `/wasm/examples/ports/` | 可直接参考的实例，包括从 UdonSharp 迁移到 WASM 的示例。 |

如果工具能访问网页，例如启用了 WebFetch 的 Claude、能以外部资料为依据的 Gemini，或支持网页浏览的 ChatGPT，应让助手读取这些网址，并以文档内容为准，避免仅凭训练数据作答。

## 各工具的配置与用法 [#tool-specific-notes]

### Claude [#claude]

项目级指令适合存放整段约束。可在同一段指令中添加「参考资料」一节，列出这些网址。启用 WebFetch 后，要求 Claude 先查阅绑定页面，再回答 API 问题。

Claude 容易生成长达数段的 XML 文档注释，可明确要求「只写单行注释，省略文档字符串和 `<summary>` 块」。提供一个包含 `BufferWriter` 和 `BufferReader` 用法的示例后，Claude 通常就能正确沿用这些用法。

### Gemini [#gemini]

可以在 Gem 中设置整段约束。Gemini 比 Claude 更容易在对话中偏离约束，例如又尝试直接使用 `System.Net.Http`，因此每隔几轮就应让它重新查阅参考资料。直接提供公开文档的网址作为依据，通常效果稳定。

Gemini 有时会混淆 CVR 的 `Player` 类与 VRChat 的 `VRCPlayerApi`，因此应尽早检查生成的代码是否混用了两者的方法。

### ChatGPT（GPT-4o / o1 / o3 / 4.5） [#chatgpt-gpt-4o--o1--o3--45]

将整段约束放入自定义指令或项目。o1、o3 等推理模型擅长规划消息标签表，可以要求模型先写明消息的传输格式，再编写代码。4o 足以处理单文件脚本，对于涉及多个脚本行为的较长设计，先单独规划一轮，通常效果更好。

### Ollama 和本地模型 [#ollama--local-models]

将约束写入 Modelfile 的 `SYSTEM`，并尽量缩短内容，因为本地模型更容易丢失上下文。除非脚本十分简单，否则宜选用参数量约 80 亿及以上的模型。

任务较大时，可分轮完成 API 规划、代码编写和审查。把三个阶段分别交给模型，每轮所需的上下文窗口就比一次完成全部工作更小。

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

要求模型先列出计划使用的绑定，经确认后再写代码，可以及早发现大部分凭空生成的 API。

## AI 生成脚本中的常见问题 [#common-pitfalls-ai-assistants-fall-into]

Button 的目标方法漏加 `[ExternallyVisible]` 是最常见的无报错故障。代码看起来正常，也能编译和上传，但点击按钮时不会执行绑定的方法。逐一检查助手为 `Button.onClick` 生成的目标方法，确认每个方法均标记了此特性。

`UnityEngine.Input.GetKey(...)` 仅绑定给世界脚本。道具和 avatar 脚本应调用 `CVR.CVRInput.GetButtonDown(CVRButton.X)`，或读取 `CVRInput.Movement` 和 `Look` 输入轴。

`System.IO.File`、`StreamReader` 和 `Path.Combine` 均不可用，持久化存储应通过 `WasmScripting.FileStorage` 实现。有些助手会生成并不存在的 `FileStorage.WriteAllText` 辅助方法，实际提供的写入接口只有 `WriteFile(name, Span<byte>)` 和带 `offset` 的重载。`HttpClient` 和 `UnityWebRequest` 也未绑定，CVR 提供的 HTTP 功能受世界权限控制，具体规则见 `/wasm/world-permissions/`。

模块以单线程运行，使用再多的 `async Task` 也无法让代码并行执行。`async/await` 可以正常使用，但不会提供并行能力，模块也无法启动工作线程。`UnityEngine.Object.Find` 和 `GameObject.Find` 已绑定，可在运行时调用，不过查找开销较大，建议在 Inspector 中预先配置引用。

用 VRChat 的 UdonSharp 资料训练过的 AI 助手，可能会生成 `Networking.LocalPlayer.IsUserInVR()`、`[UdonSynced]`、`RequestSerialization()` 和 `SendCustomNetworkEvent` 等代码，但这些写法均不适用于 CVR WASM。迁移时可查阅 [UdonSharp 对照表](/wasm/udonsharp-mapping/)。WASM 也不提供 VRChat 的交互事件 `override void Interact()`。要处理交互，可通过 `CVRInteractable` 上的 UnityEvent 绑定目标方法，并为方法标记 `[ExternallyVisible]`。

助手也容易误以为在两次方法调用之间保留状态需要 `[WasmSerialized]`。此特性只用于保存和加载，运行时状态用普通字段保存即可。

## 发布前检查清单 [#verification-checklist-before-you-ship]

1. 确认脚本类声明为 `public partial`，并继承 `WasmScripting.WasmBehaviour`。
2. 确认每个 UnityEvent 持久化监听器的目标方法都声明为 `public`，并标记 `[ExternallyVisible]`，且 Inspector 中绑定的方法名与脚本中的名称完全一致。
3. 确认脚本未导入 `System.IO`、`System.Net` 或 `System.Reflection.Emit`，也没有采用复杂的 `System.Threading.Tasks` 写法。
4. 逐一核对 Unity 和 CVR API 调用，确认 `/wasm/api/cvr-bindings/` 或 `/wasm/api/unity-surface/` 中有对应条目。快速抽查时，可将脚本和绑定页面一并交给助手，要求它标出找不到对应条目的调用。
5. 确认网络通信代码使用 `BufferWriter` 和 `BufferReader`，并在收到消息时核对 `sender` 是否为预期的发送方，例如网络 ID 最小的权威端、道具生成者或指定 ID 对应的玩家。
6. 确认 `[WasmSerialized]` 仅用于确实需要保存并在加载时恢复的字段，计数器和 selected[] 数组应使用普通字段。
7. 确认脚本中没有硬编码的机密信息。其威胁模型与 Lua 相同，因为脚本的全部字节都会发给每个客户端。

## AI 辅助排查 [#what-to-do-when-the-ai-is-stuck]

将各绑定页面引用的 CCK 存根交给助手，例如 `CVR.Player`，以便按实际的方法签名核对调用。如果仍无法定位问题，让助手编写一个只调用两三个待确认绑定的小型测试脚本，再将该脚本上传测试。脚本越小，定位问题就越快。

如果事件分发异常，将构建日志中带有 `[RewireUnityEvents]` 的行交给助手分析。鼠标悬停时按钮会高亮，但点击后始终不触发事件的情况，通常能在这些日志中找到线索。

如果脚本能通过编译，但在游戏中运行异常，将游戏的 `Player.log` 交给助手分析。排查流程、日志位置及需搜索的日志行见[编译错误与调试中的 AI 助手一节](/wasm/errors-and-debugging/#for-ai-assistants)。

如果当前工具迟迟无法解决问题，可换用另一个工具重新分析。Claude、Gemini 和 ChatGPT 容易漏掉的问题各不相同，重新分析往往能找到新的线索。

## 另请参阅 [#see-also]

[快速入门](/wasm/quickstart/)介绍如何手动编写脚本，[脚本编写](/wasm/authoring/)涵盖脚本的整个生命周期。[Unity 事件重新绑定](/wasm/unity-events-rewiring/)完整说明 `[ExternallyVisible]` 在调用流程中的作用，[权限](/wasm/permissions/)则说明链接器的分工以及所有者和作用域检查。从 VRChat 迁移时，创作者和 AI 助手均可查阅 [UdonSharp 对照表](/wasm/udonsharp-mapping/)，也可让助手参考[示例](/wasm/examples/)中的写法。
