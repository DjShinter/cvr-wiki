---
title: "AI를 활용한 WASM 스크립트 작성"
description: "Claude, Gemini, ChatGPT 또는 로컬 Ollama 모델로 CVR WASM 스크립트를 작성할 때 필요한 샌드박스 규칙과 바로 쓸 수 있는 시스템 프롬프트, 컴파일과 실행을 확인하는 점검표를 제공합니다."
tags: [wasm, ai, authoring]
sourceHash: "74bbd85c48e0"
---

AI 도구로 CVR WASM 스크립트를 작성하려면 코드 작성을 요청하기 전에 샌드박스에서 허용하는 작업부터 알려야 합니다. 아래 시스템 프롬프트와 CVR 전용 API 목록을 제공한 뒤, 생성된 코드를 문서 끝부분의 점검표에 따라 검토합니다. AI가 작성한 스크립트가 동작하지 않는 경우는 대개 `[ExternallyVisible]`을 빠뜨렸거나 VRChat에서 쓰던 방식을 그대로 적용했거나 프롭이나 아바타에서 월드 전용 API를 호출했기 때문입니다.

CVR WASM 스크립트는 C#으로 작성하며, NativeAOT로 컴파일한 `.wasm` 모듈은 CVR 클라이언트의 [Wasmtime](https://wasmtime.dev)에서 실행됩니다. 호스트가 제공하는 API는 범위가 좁고 명확하지만, AI 도구는 .NET BCL 전체를 쓸 수 있다고 가정하는 경우가 많습니다. 그 결과 일반 C# 프로젝트에서는 컴파일되더라도 CCK 빌드에서 검증을 통과하지 못하거나 런타임에서 오류 없이 아무 동작도 하지 않는 코드가 나올 수 있습니다.

## AI에 제공할 Markdown 원문 [#give-the-assistant-the-raw-pages]

웹 페이지를 가져오는 도구는 렌더링된 페이지를 요약하면서 코드 블록을 빼는 경우가 많으므로, AI에는 Markdown 원문을 제공합니다. 개별 페이지의 주소 끝에 `.md`를 붙이면 원문을 열 수 있습니다(예를 들어 https://cvr.wiki/wasm/api/cvr-input.md). 섹션 전체는 https://cvr.wiki/wasm/llms-full.txt와 https://cvr.wiki/wasm/api/llms-full.txt에서, 페이지 목록은 https://cvr.wiki/llms.txt에서 확인할 수 있습니다. 프롭 스크립트를 작성할 때는 [프롭 스크립팅 가이드](prop-scripting.md)(https://cvr.wiki/wasm/prop-scripting.md)가 가장 간결하면서도 정확한 자료입니다. Physics, Camera, Input, CVR API를 멤버별로 어디에서 쓸 수 있는지 보여 주며, 프롭에서 실제로 동작하는 레이캐스트 구현 방식도 다룹니다.

## 코드 작성 전 AI에 전달할 제약 조건 [#what-the-ai-must-understand-before-it-writes-a-line]

아래 내용을 시스템 프롬프트에 붙여 넣습니다. Claude에서는 프로젝트 지침에, Gemini에서는 Gem의 컨텍스트에, ChatGPT에서는 맞춤 지침에, Ollama에서는 Modelfile의 `SYSTEM`에 넣습니다.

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

## CVR 전용 바인딩 목록 [#cvr-specific-binding-surface-snapshot]

> 이 목록은 CCK 4.0.3-Preview.2-WASM(WASM 모듈 0.0.86)을 기준으로 정리했으므로 CCK가 새로 나올 때마다 다시 확인합니다. Unity API는 [바인딩 목록](/wasm/api/bindings-surface/)에 정리되어 있으며, 월드 전용 타입에는 별도 표시가 있습니다.

제공되는 API의 대부분은 Unity API입니다. Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D 등은 Unity 문서에 나온 대로 동작하되, 월드 전용 멤버를 프롭이나 아바타에서 호출하면 아무 동작도 하지 않습니다. 아래 클래스는 CVR이 추가했기 때문에 Unity 문서에는 나오지 않으며, 나머지 API는 AI 도구가 Unity 문서를 기준으로 사용하도록 합니다.

각 표에는 사용할 수 있는 멤버와 멤버가 받는 값, 반환값만 간략히 정리했습니다. 구체적인 동작은 API별 문서에 나와 있으므로 복잡한 코드를 요청하기 전에 해당 링크를 AI에 함께 제공합니다.

### `WasmScripting` 네임스페이스의 기본 클래스와 런타임 서비스 [#wasmscripting-namespace-base-behaviour-and-runtime-services]

WASM 스크립트는 기본 클래스인 `WasmBehaviour`를 상속합니다.

| 멤버 | 시그니처 | 참고 |
|---|---|---|
| `[ExternallyVisible]` (메서드 특성) | 없음 | Unity의 영구 리스너나 `TriggerScriptEvent`에서 호출하는 모든 공개 메서드에 필요하며, 이 특성이 없으면 호출해도 아무 동작도 하지 않습니다. |
| `[WasmSerialized]` (필드 특성) | 없음 | 저장한 뒤 다시 로드해도 필드 값이 유지됩니다. 한 콜백에서 다음 콜백까지 런타임 상태를 유지하는 데는 이 특성을 사용하지 않습니다. |

`Networking`은 같은 콘텐츠를 실행하는 클라이언트 사이에서 메시지를 전달하는 통로입니다. 월드와 프롭은 물론 아바타에서도 사용할 수 있으며, 어느 호출에서도 접근 검사를 하지 않으므로 아바타 스크립트에서도 동작합니다.

| 멤버 | 시그니처 |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (델리게이트를 대입할 수 있는 이벤트) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (현재 게임 빌드의 자리표시자로 실제 플레이어를 반환하지 않으므로, [네트워크 ID가 가장 낮은 플레이어를 선택하는 방식](/wasm/networking/#authority-patterns)을 사용합니다.) |
| `Ping` | `int` 속성 |
| `GetServerStartTime` | `() → long` (밀리초 단위의 Unix 시간) |
| `GetServerUptime` | `() → long` (밀리초) |
| `SendType` | 열거형 값은 `Unreliable`, `UnreliableSequenced`, `Reliable`이며, 앞의 두 값은 모두 비신뢰 전송을 지정합니다. |

`BufferWriter`는 `IDisposable`을 구현하는 클래스로, 메시지를 바이트 단위로 기록합니다. `BufferReader`는 기록된 바이트를 읽는 `ref struct`입니다. 전체 멤버와 사용법은 [BufferReader와 BufferWriter](/wasm/api/buffer-reader-writer/)에 정리되어 있습니다.

| 멤버 | 시그니처 |
|---|---|
| `BufferWriter` 생성자 | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`, `(T? value)`, `(ReadOnlySpan<T> value)`, `(T[] value)` (제네릭 제약 조건은 `T : unmanaged`) |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`, `(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| `BufferReader` 생성자 | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`, `(out T? value)`, `(out ReadOnlySpan<T> value)`, `(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`, `(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

`FileStorage`는 키-값 저장소와 비슷하게 동작하는 월드 전용 API로, 사용하려면 `WorldPermissions.FileStorageApiAllowed` 권한이 필요합니다. 파일은 로컬 애플리케이션 데이터 폴더 아래의 `ChilloutVR/WorldData/<worldId>/LocalStorage/`에 저장됩니다. 현재 게임 빌드에서 파일을 생성하려면 `FileStorageReadRawFiles` 권한도 필요하며, 존재하지 않는 파일 이름으로 `ReadFile`을 호출하면 예외가 발생합니다. `WriteFile`에 0보다 큰 오프셋을 넘기면 지정한 위치에 쓰는 대신 파일 끝에 데이터를 덧붙입니다. 세부 동작은 [파일 저장소](/wasm/file-storage/)에서 설명합니다.

| 멤버 | 시그니처 |
|---|---|
| `ReadFile` | `(string fileName) → CVRFile` / `(string fileName, int offset, int length) → CVRFile` |
| `WriteFile` | `(string fileName, Span<byte> bytes) → void` / `(string fileName, Span<byte> bytes, int offset) → void` |
| `DeleteFile` | `(string fileName) → void` |
| `RenameFile` | `(string oldFileName, string newFileName) → void` |
| `FileExists` | `(string fileName) → bool` |
| `GetFiles` | `() → string[]` |
| `GetFileSize` | `(string fileName) → int` |
| `GetTotalSize` / `GetTotalCapacity` | `() → long` / `() → long` |

런타임에 사용자에게 권한을 요청할 때는 `WorldPermissions`를 사용합니다.

| 멤버 | 시그니처 |
|---|---|
| `CurrentPermissions` | 정적 `WorldPermissions` (현재 부여된 권한 상태) |
| `Request` | `static (WorldPermissions permissions) → void` (세션당 한 번) |
| 필드 `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (기본값 4 MB) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

`WasmUtils`는 스크립트가 어떤 컨텍스트에서 실행되는지 알려 줍니다. 컨텍스트별 의미는 `/wasm/permissions/`에 정리되어 있습니다.

| 멤버 | 시그니처 |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar. 반환값은 빌드 시 `CVR_SCRIPTING_CONTEXT_*` 전처리기 기호로 정해지므로 호스트를 호출하지 않습니다.) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / GameInternal / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (월드는 `Any`, 프롭은 소환한 플레이어의 클라이언트에서 `Self`, 다른 클라이언트에서 `Other`, 아바타는 현재 게임 빌드에서 `None`) |

### `CVR` 네임스페이스의 게임 API [#cvr-namespace-game-side-surface]

정적 클래스 `LocalPlayer`는 현재 클라이언트를 실행하는 플레이어를 나타내며 월드와 프롭에서 사용할 수 있습니다. 아바타에서는 접근 검사가 없는 `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset`과 `CharacterController`의 읽기 접근자만 동작합니다.

| 멤버 | 시그니처 |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (카메라가 이 메서드를 호출하는 스크립트와 같은 콘텐츠에 속해야 합니다.) |
| `Respawn` | `() → void` |

정적 클래스 `LocalPlayer.CharacterController`는 로컬 플레이어의 이동과 물리 동작을 제어합니다. 약 140개 멤버의 전체 목록은 [LocalPlayer.CharacterController](/wasm/api/character-controller/)에 정리되어 있습니다.

| 멤버 | 시그니처 |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)`와 회전 매개변수를 받지 않는 오버로드 |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | 위의 전체 멤버 목록 참조 |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| 걷기, 비행, 수영, 점프, 중력, 지면 설정의 읽기 및 변경 | `GetMaxWalkSpeed()`, `SetJumpImpulse(float)`, `SetOverrideGravity(...)` 등 |

`Player` 핸들은 원격 플레이어 또는 로컬 플레이어를 참조합니다.

| 멤버 | 시그니처 |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string` (호출에 `AccessUserIdentity` 권한 필요) |
| `GetUsername` | `() → string` (별도 권한 없이 호출 가능) |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (현재 게임 빌드에서 호출하면 `NotImplementedException`이 발생합니다.) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

사용자 콘텐츠는 `Avatar`, `Prop`, `Portal` 핸들로 참조하며, 조회 메서드는 `Get*()` 형식으로 이름을 붙입니다.

| 멤버 | Avatar | Prop | Portal |
|---|---|---|---|
| `GetAllAvatars` / `GetAllProps` (정적) | `() → Avatar[]` | `() → Prop[]` | 해당 없음 |
| `GetCurrentAvatar` / `GetCurrentProp` (정적) | `() → Avatar` | `() → Prop` | 해당 없음 |
| `GetWearer` / `GetSpawner` | `() → Player` | `() → Player` | 속성 `Spawner → Player` |
| `GetName` / `GetContentId` | 둘 다 `() → string` | 둘 다 `() → string` | 해당 없음 |
| `GetRootObject` / `GetRootTransform` | `() → GameObject` / `() → Transform` | Avatar와 동일 | 속성 `RootObject` / `RootTransform` |
| `GetPosition` / `SetPosition` | 해당 없음 | 해당 없음 | `() → Vector3` / `(Vector3) → void` |
| `GetRotation` / `SetRotation` | 해당 없음 | 해당 없음 | `() → Quaternion` / `(Quaternion) → void` |
| `IsAnchored` | 해당 없음 | 해당 없음 | `() → bool` |
| `Destroy` | 해당 없음 | `() → void` | 해당 없음 |
| `SetCollisionExcludeLayers` | `(LayerMask) → void` | `(LayerMask) → void` | 해당 없음 |
| `GetCollisionExcludeLayers` / `ResetCollisionExcludeLayers` | 둘 다 지원 | 둘 다 지원 | 해당 없음 |

`AvatarPoint`는 플레이어의 시점이나 음성 송출 위치를 나타냅니다. 시점은 아바타의 머리 본에 자식으로 연결되어 있어 전방 벡터가 카메라 방향과 정확히 일치하지 않고 머리 본의 방향을 따릅니다. 따라서 조준점 기준으로 방향을 구할 때는 `Camera.main`을 사용합니다. 세부 동작은 [CVR 호스트 함수의 AvatarPoint 항목](api/cvr-bindings.md#avatarpoint)에 나와 있습니다.

| 멤버 | 시그니처 |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World`는 월드 전용으로, 현재 월드를 가리키는 핸들입니다. 현재 게임 빌드에서 이 타입의 멤버를 호출하면 모두 `NotImplementedException`이 발생하므로 호출을 피하거나 예외를 처리합니다.

| 멤버 | 시그니처 |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | `string` 속성 |

정적 클래스 `WorldSettings`는 월드에서만 사용할 수 있습니다.

| 멤버 | 시그니처 |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

정적 클래스 `CVRInput`을 사용하면 모든 콘텐츠 유형에서 플레이어 입력을 읽을 수 있습니다. `Set*`으로 재정의한 입력은 월드 VM에서 `OnInputReady`를 처리하는 동안 설정해야 게임에 반영됩니다. 전체 API는 [CVR 입력](/wasm/api/cvr-input/)에서 다룹니다.

| 멤버 | 시그니처 |
|---|---|
| `GetButtonDown` / `WasButtonDown` / `WasPressedThisFrame` / `WasReleasedThisFrame` | `(CVRButton) → bool` |
| `Movement` / `LastMovement` / `MovementDelta` | `static Vector3` |
| `Look` / `LastLook` / `LookDelta` | `static Vector2` |
| `InteractRight` / `InteractLeft` / `GripRight` / `GripLeft` (`Last*` / `*Delta` 계열 포함) | `static float` |
| `SetButton` | `(CVRButton, bool state) → void` |
| `SetAllButtons` | `(CVRButton buttons) → void` |
| `SetMovement` / `SetLook` | `(Vector3) → void` / `(Vector2) → void` |
| `SetInteractRight/Left` / `SetGripRight/Left` | 각각 `(float) → void` |
| `CVRButton` 열거형 (플래그, `ulong`) | `Jump`, `Sprint`, `InteractRight`, `InteractLeft`, `GripRight`, `GripLeft` |

`CVRCamera`, `CVRPlayerCamera`, `CVRPortableCamera`는 CCK에 스텁으로 남아 있습니다. 현재 CCK와 게임 빌드에서는 어느 멤버도 바인딩되지 않으므로 이 클래스는 사용하지 않습니다. 바인딩 상태는 [CVR 카메라](/wasm/api/cvr-camera/)에서 설명합니다.

### `WasmScripting.ProxyExtensions` [#wasmscriptingproxyextensions]

| 멤버 | 시그니처 |
|---|---|
| `IsDestroyed` (`object` 확장 메서드) | `() → bool` (`UnityEngine.Object` 프록시가 이미 파괴된 에셋을 가리키면 true를 반환합니다.) |

위 목록은 CVR 전용 API 전체를 다룹니다. AI가 이 밖의 API를 호출하려 한다면 표준 UnityEngine API나 앞서 설명한 표준 `WasmScripting` API에 해당하는지 확인하고, 어느 쪽에도 없는 호출은 생성하지 않도록 지시합니다.

## AI에 제공할 참고 문서 주소 [#urls-to-feed-the-ai-or-have-it-fetch]

아래 문서가 차지하는 컨텍스트 분량을 감안하더라도 AI에 함께 제공할 만합니다.

| 문서 | AI가 참고할 내용 |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | `CVR` 임포트 모듈이 제공하는 호스트 함수 전체를 기능별로 정리합니다. |
| `/wasm/api/unity-surface/` | Unity API 가운데 실제로 스크립트에 제공되는 바인딩 약 280개를 정리합니다. |
| `/wasm/api/not-exposed/` | 샌드박스에서 차단하는 API를 설명하므로, `File.WriteAllText`가 동작하지 않는 이유를 AI와 여러 번 확인하는 일을 줄일 수 있습니다. |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`, `[ExternallyVisible]` 등 스크립트에 쓰이는 특성을 다룹니다. |
| `/wasm/events/` | `ScriptEvent` 열거형에 정의된 이벤트 이름과 시그니처를 그대로 확인할 수 있습니다. |
| `/wasm/permissions/` | 콘텐츠 유형에 따라 사용하는 링커가 어떻게 나뉘고 소유자와 범위를 어떻게 검사하는지 설명합니다. |
| `/wasm/world-permissions/` | `FileStorageApiAllowed`, `AccessUserIdentity` 등 월드에서 요청하는 권한을 정리합니다. |
| `/wasm/unity-events-rewiring/` | `[ExternallyVisible]`이 이벤트 호출 과정에서 하는 일과 특성을 빠뜨렸을 때의 동작을 설명합니다. |
| `/wasm/serialization/` | `[WasmSerialized]`가 어떻게 동작하는지, 런타임 상태와 저장 후에도 유지되는 상태를 어떻게 구분하는지 설명합니다. |
| `/wasm/networking/` | `Networking.SendMessage`의 오버로드와 `BufferWriter`, `BufferReader`를 사용하는 방식, 전송 유형을 다룹니다. |
| `/wasm/api/buffer-reader-writer/` | AI 도구가 없는 오버로드를 만들어 쓰기 쉬우므로, 메시지를 바이트로 쓰고 읽는 정확한 문법을 확인할 때 사용합니다. |
| `/wasm/errors-and-debugging/` | 검증기의 진단 ID별 해결 방법과 스크립트가 컴파일된 뒤에도 동작하지 않을 때 게임 로그를 읽는 방법을 설명합니다. |
| `/wasm/examples/` 및 `/wasm/examples/ports/` | UdonSharp 코드를 WASM으로 옮기는 예제 등 실제로 동작하는 구현을 보여 줍니다. |

Claude의 WebFetch, Gemini의 그라운딩, ChatGPT의 웹 검색처럼 웹에 접근할 수 있는 기능이 있다면, AI가 학습 데이터에 의존하지 않고 위 주소에서 문서를 직접 읽도록 지시합니다.

## 도구별 참고 사항 [#tool-specific-notes]

### Claude [#claude]

Claude는 프로젝트 지침에 제약 조건을 넣으면 잘 따르므로, 같은 블록에 ‘참고 문서’ 항목을 두고 문서 주소도 추가합니다. WebFetch를 활성화한 뒤 API 관련 질문에 답하기 전에 바인딩 목록을 읽도록 지시합니다.

Claude는 XML 문서 주석을 여러 문단에 걸쳐 작성하는 경향이 있으므로 주석은 한 줄로 쓰고 독스트링과 `<summary>` 블록은 쓰지 않도록 지시합니다. `BufferWriter`와 `BufferReader`를 함께 쓰는 예제는 한 번만 제공해도 그 방식을 잘 따릅니다.

### Gemini [#gemini]

Gem에 제약 조건을 넣으면 효과가 있지만, Gemini는 Claude보다 일찍 제약에서 벗어나 `System.Net.Http`를 쓰려는 경향이 있으므로 대화가 몇 차례 오갈 때마다 그라운딩을 다시 적용합니다. 공개 문서의 주소를 근거로 제공하면 안정적으로 동작합니다.

Gemini가 CVR의 `Player` 클래스와 VRChat의 `VRCPlayerApi`를 혼동해 두 클래스의 메서드를 섞어 쓰는 경우가 있으므로, 작업 초기에 호출하는 메서드를 확인합니다.

### ChatGPT (GPT-4o / o1 / o3 / 4.5) [#chatgpt-gpt-4o--o1--o3--45]

제약 조건은 맞춤 지침이나 프로젝트에 넣습니다. 추론 모델(o1, o3)은 메시지 태그 표를 잘 설계하므로, 코드를 작성하기 전에 네트워크에서 주고받을 메시지의 형식을 명시하도록 요청합니다. 파일 하나로 끝나는 스크립트에는 4o로 충분하지만, 여러 비헤이비어가 필요한 긴 작업은 설계부터 요청하는 편이 좋습니다.

### Ollama와 로컬 모델 [#ollama--local-models]

로컬 모델은 앞서 제공한 컨텍스트를 더 빨리 놓치므로 Modelfile의 `SYSTEM`에는 제약 조건을 간결하게 넣습니다. 아주 간단한 스크립트가 아니라면 모델 파라미터가 약 80억 개 미만인 모델은 피합니다.

규모가 큰 작업은 사용할 API를 먼저 정리하고 코드 작성과 검토를 차례로 요청합니다. 이렇게 나누면 세 가지를 한 번에 맡길 때보다 각 단계에서 필요한 컨텍스트 창이 작아집니다.

## 사용자 메시지용 프롬프트 양식 [#a-user-message-prompt-template]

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

모델이 사용할 바인딩을 먼저 열거하게 하고 확인을 받을 때까지 코드 작성을 미루도록 요청하면, 실제로 제공되지 않는 API를 대부분 걸러낼 수 있습니다.

## AI가 생성한 스크립트의 흔한 오류 [#common-pitfalls-ai-assistants-fall-into]

Button이 호출하는 메서드에 `[ExternallyVisible]`이 빠지면 코드가 올바르게 보이고 컴파일과 업로드도 끝나지만, 버튼을 눌러도 오류 없이 아무 반응이 없습니다. 오류가 드러나지 않는 가장 흔한 실패 원인이므로 AI가 만든 코드에서 `Button.onClick`의 대상 메서드를 모두 찾아 이 특성이 붙어 있는지 확인합니다.

`UnityEngine.Input.GetKey(...)`는 월드 스크립트 전용 바인딩입니다. 프롭과 아바타에서 입력을 처리할 때는 `CVR.CVRInput.GetButtonDown(CVRButton.X)`로 버튼 상태를 확인하거나 `CVRInput.Movement`와 `Look`의 축 값을 읽습니다.

`System.IO.File`, `StreamReader`, `Path.Combine`은 사용할 수 없으므로 데이터를 저장할 때는 `WasmScripting.FileStorage`를 사용합니다. AI가 `FileStorage.WriteAllText` 같은 헬퍼를 임의로 만들어 쓰기도 하지만, 쓰기에는 `WriteFile(name, Span<byte>)`과 `offset`을 받는 오버로드만 제공됩니다. `HttpClient`와 `UnityWebRequest`도 바인딩되지 않으며, CVR에서 HTTP를 사용하려면 `/wasm/world-permissions/`에 설명된 월드 권한이 필요합니다.

게스트는 단일 스레드에서 실행되므로 `async Task`를 여러 곳에 적용해도 도움이 되지 않습니다. `async/await`는 지원하지만 병렬 실행이나 작업자 스레드는 사용할 수 없습니다. 런타임에서 `UnityEngine.Object.Find`와 `GameObject.Find`를 호출할 수 있도록 바인딩되어 있지만 검색이 느려 권장하지 않으며, Inspector에서 참조를 미리 연결해 두는 편이 좋습니다.

VRChat의 UdonSharp를 학습한 AI 도구가 `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()`, `SendCustomNetworkEvent`처럼 CVR에 없는 호출이나 특성을 쓰기도 합니다. 이식할 때 어떤 API에 대응하는지는 [UdonSharp ↔ CVR WASM 대응표](/wasm/udonsharp-mapping/)에서 확인할 수 있습니다. VRChat의 상호작용 이벤트인 `override void Interact()`도 WASM에는 없으므로, UnityEvent를 통해 `CVRInteractable`을 대상 메서드에 연결하고 그 메서드에 `[ExternallyVisible]`을 붙입니다.

AI 도구는 `[WasmSerialized]`가 메서드 호출 사이의 런타임 상태까지 보존한다고 가정하기도 합니다. 이 특성은 저장과 로드에만 사용하므로, 실행 중에 유지할 상태는 일반 필드에 둡니다.

## 배포 전 점검표 [#verification-checklist-before-you-ship]

1. 클래스가 `public partial`로 선언되어 있으며 `WasmScripting.WasmBehaviour`를 상속하는지 확인합니다.
2. UnityEvent의 영구 리스너가 호출하는 메서드를 모두 찾아 `public`으로 선언되어 있고 `[ExternallyVisible]`이 붙어 있는지, Inspector에 연결한 메서드 이름이 스크립트의 이름과 정확히 일치하는지 확인합니다.
3. `System.IO`, `System.Net`, `System.Reflection.Emit`을 임포트하는 코드나 `System.Threading.Tasks`에 크게 의존하는 코드가 없는지 확인합니다.
4. Unity 및 CVR API 호출마다 `/wasm/api/cvr-bindings/` 또는 `/wasm/api/unity-surface/`에 대응하는 항목이 있는지 확인합니다. 빠르게 점검하려면 AI에 스크립트와 바인딩 문서를 함께 제공하고 문서에서 근거를 찾지 못한 호출을 표시하도록 요청합니다.
5. 네트워크 코드에서 `BufferWriter`와 `BufferReader`를 사용하는지 확인합니다. 메시지를 받는 코드에서는 `sender`를 예상 발신자와 대조하는지 확인합니다. 예상 발신자는 네트워크 ID가 가장 낮아 처리 권한을 가진 플레이어, 프롭을 소환한 플레이어, 대상 ID가 가리키는 플레이어 등입니다.
6. `[WasmSerialized]`는 저장한 뒤 로드할 때 값이 꼭 남아야 하는 필드에만 붙이고, 카운터나 selected[] 배열에는 붙이지 않습니다.
7. 비밀 정보를 하드코딩하지 않았는지 확인합니다. Lua와 마찬가지로 스크립트의 모든 바이트가 모든 클라이언트에 전달되므로 같은 위협 모델을 적용합니다.

## AI가 스크립트 문제를 해결하지 못합니까? [#what-to-do-when-the-ai-is-stuck]

각 바인딩 문서에서 인용하는 CCK 스텁(예: `CVR.Player`)에 실제 메서드 시그니처가 있으므로 해당 정의를 AI에 제공합니다. 그래도 해결되지 않으면 동작이 확실하지 않은 바인딩 두세 개만 사용하는 작은 테스트 스크립트를 요청해 업로드합니다. 스크립트가 작을수록 문제를 빨리 찾을 수 있습니다.

이벤트 전달에 문제가 있으면 빌드 로그에서 `[RewireUnityEvents]`가 찍힌 줄을 복사해 AI에 제공합니다. 포인터를 올리면 버튼이 강조되지만 클릭해도 이벤트가 발생하지 않는 경우는 대개 이 로그에 흔적이 남습니다.

스크립트가 컴파일되지만 게임에서 의도대로 동작하지 않으면 게임의 `Player.log`를 AI에 제공합니다. 문제를 조사하는 순서와 로그 위치, 로그에서 찾을 줄은 [컴파일러 오류와 디버깅의 AI 도구 항목](/wasm/errors-and-debugging/#for-ai-assistants)에 나와 있습니다.

한 도구에서 계속 해결하지 못하면 다른 도구로 검토합니다. Claude, Gemini, ChatGPT가 놓치는 부분은 서로 다르므로, 다른 도구의 의견에서 해결의 실마리를 찾는 경우가 많습니다.

## 관련 문서 [#see-also]

[빠른 시작](/wasm/quickstart/)에서는 스크립트를 직접 작성하는 방법을, [WASM 스크립트 작성](/wasm/authoring/)에서는 스크립트 작성부터 실행까지의 전체 과정을 다룹니다. [Unity 이벤트 재연결](/wasm/unity-events-rewiring/)에서는 `[ExternallyVisible]`이 적용되는 전 과정을 설명하고, [권한](/wasm/permissions/)에서는 콘텐츠 유형별 링커 구분과 소유자 및 범위 검사를 설명합니다. [UdonSharp ↔ CVR WASM 대응표](/wasm/udonsharp-mapping/)는 VRChat 방식에 익숙한 제작자와 AI 도구가 코드를 이식하는 데 도움이 되며, [예제](/wasm/examples/)에는 AI가 참고할 수 있는 구현 방식이 나와 있습니다.
