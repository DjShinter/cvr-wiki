---
title: "AI로 WASM 스크립트 작성하기"
description: "Claude, Gemini, ChatGPT 또는 로컬 Ollama 모델로 컴파일되고 실제로 동작하는 CVR WASM 스크립트를 작성할 수 있도록 샌드박스 규칙, 복사해서 쓸 시스템 프롬프트, 결과 점검표를 제공합니다."
tags: [wasm, ai, authoring]
sourceHash: "f7555d36c612"
---

AI 도구로 CVR WASM 스크립트를 작성하려면 먼저 샌드박스에서 허용하는 일을 알려 주세요. 아래 시스템 프롬프트와 CVR 전용 API 목록을 제공한 뒤, 작성된 스크립트를 페이지 끝부분의 점검표로 확인하세요. 문제가 생기는 이유는 대개 비슷합니다. `[ExternallyVisible]`을 빠뜨리거나, VRChat에서 쓰던 방식대로 작성하거나, 프롭이나 아바타 스크립트에서 월드 전용 API를 호출하는 경우입니다.

CVR WASM 스크립트는 NativeAOT로 컴파일한 C# 코드입니다. 컴파일 결과물인 `.wasm` 모듈은 CVR 클라이언트의 [Wasmtime](https://wasmtime.dev)에서 실행됩니다. 호스트가 공개하는 API는 범위가 작고 명확합니다. AI 도구는 .NET BCL 전체를 쓸 수 있다고 가정하는 경우가 많아서, 일반 C# 프로젝트에서는 컴파일되지만 CCK 빌드의 검증을 통과하지 못하거나 런타임에서 아무 반응도 없는 코드를 작성하기도 합니다.

## AI에 Markdown 원문 제공하기

웹 페이지를 가져오는 도구는 렌더링된 페이지를 요약하면서 코드 블록을 빠뜨리는 경우가 많습니다. AI에 Markdown 원문을 제공하세요. 페이지 주소 끝에 `.md`를 붙이면 됩니다 (예를 들어 https://cvr.wiki/wasm/api/cvr-input.md). 섹션 전체를 제공할 때는 두 주소 (https://cvr.wiki/wasm/llms-full.txt 및 https://cvr.wiki/wasm/api/llms-full.txt)를 사용하세요. 페이지 목록은 별도 주소 (https://cvr.wiki/llms.txt)에 있습니다. 프롭 스크립트에는 [프롭 스크립팅 가이드](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md)가 가장 간결한 참고 자료입니다. Physics, Camera, Input, CVR API를 멤버별로 어디에서 쓸 수 있는지 설명하고, 프롭에서 동작하는 레이캐스트 예제도 제공합니다.

## 코드를 쓰기 전에 AI에 알려 줄 내용

아래 내용을 시스템 프롬프트에 붙여넣으세요. Claude에서는 프로젝트 지침, Gemini에서는 Gem 컨텍스트, ChatGPT에서는 맞춤 지침, Ollama에서는 Modelfile의 `SYSTEM`에 넣으면 됩니다.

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

## CVR 전용 바인딩 목록 (스냅샷)

> 이 목록은 CCK 4.0.3-Preview.2-WASM (WASM 모듈 0.0.86) 기준입니다. 새 CCK 버전이 나오면 다시 확인하세요. Unity 쪽 API는 [바인딩 목록](/wasm/api/bindings-surface/)에 있으며, 월드 전용 타입은 따로 표시되어 있습니다.

API 대부분은 Unity API입니다. Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D 등은 Unity 문서의 설명대로 동작합니다. 단, 월드 전용 멤버는 프롭과 아바타에서 호출해도 아무 동작도 하지 않습니다. 아래 클래스는 CVR에서 추가한 것으로 Unity 문서에는 없습니다. 그 밖의 API는 AI가 Unity 문서를 참고하도록 하세요.

각 표에는 어떤 멤버가 있는지, 어떤 값을 받고 무엇을 반환하는지만 정리했습니다. 복잡한 스크립트를 요청하기 전에는 AI에 각 API의 상세 문서 링크도 제공하세요.

### `WasmScripting` 네임스페이스의 기본 동작 클래스와 런타임 서비스

`WasmBehaviour`는 스크립트가 상속하는 기본 클래스입니다.

| 멤버 | 시그니처 | 참고 |
|---|---|---|
| `[ExternallyVisible]` (메서드 특성) | 없음 | Unity의 영구 이벤트나 `TriggerScriptEvent`의 대상인 공개 메서드에는 반드시 붙이세요. 이 특성이 없으면 호출해도 아무 동작도 하지 않습니다. |
| `[WasmSerialized]` (필드 특성) | 없음 | 저장하고 불러올 때 필드 값을 유지합니다. 콜백 사이의 런타임 상태를 유지하는 용도에는 쓰지 않습니다. |

`Networking`은 같은 콘텐츠를 실행하는 클라이언트 사이에서 메시지를 전달합니다. 월드, 프롭, 아바타에서 쓸 수 있습니다. 접근 검사를 하는 호출이 없으므로 아바타 스크립트에서도 동작합니다.

| 멤버 | 시그니처 |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (대입할 수 있는 이벤트) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (현재 게임 빌드에서는 실제 플레이어를 반환하지 않는 자리표시자입니다. [네트워크 ID가 가장 낮은 플레이어를 선택하는 방식](/wasm/networking/#authority-patterns)을 사용하세요.) |
| `Ping` | `int` 속성 |
| `GetServerStartTime` | `() → long` (Unix 시간, 밀리초) |
| `GetServerUptime` | `() → long` (밀리초) |
| `SendType` | 열거형 `Unreliable`, `UnreliableSequenced`, `Reliable` (앞의 두 값 모두 전송을 보장하지 않습니다.) |

`BufferWriter` (`IDisposable` 클래스)로 메시지 데이터를 바이트로 쓰고 `BufferReader` (`ref struct`)로 읽습니다. 전체 레퍼런스는 [BufferReader와 BufferWriter](/wasm/api/buffer-reader-writer/)를 참고하세요.

| 멤버 | 시그니처 |
|---|---|
| `BufferWriter` 생성자 | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`, `(T? value)`, `(ReadOnlySpan<T> value)`, `(T[] value)` (제약 조건은 `T : unmanaged`) |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`, `(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| `BufferReader` 생성자 | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`, `(out T? value)`, `(out ReadOnlySpan<T> value)`, `(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`, `(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

`FileStorage`는 키와 값으로 데이터를 저장하는 방식과 비슷한 월드 전용 API입니다. 사용하려면 `WorldPermissions.FileStorageApiAllowed` 권한이 필요합니다. 파일은 로컬 애플리케이션 데이터 폴더의 `ChilloutVR/WorldData/<worldId>/LocalStorage/`에 저장됩니다. 현재 게임 빌드에서 파일을 만들려면 `FileStorageReadRawFiles` 권한도 필요합니다. 없는 파일 이름으로 `ReadFile`을 호출하면 예외가 발생하며, 오프셋이 0보다 큰 상태로 `WriteFile`을 호출하면 데이터를 파일 끝에 덧붙입니다. 자세한 내용은 [파일 저장소](/wasm/file-storage/)를 참고하세요.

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

`WorldPermissions`로 런타임에 사용자에게 권한을 요청합니다.

| 멤버 | 시그니처 |
|---|---|
| `CurrentPermissions` | 정적 `WorldPermissions` (현재 허용된 권한) |
| `Request` | `static (WorldPermissions permissions) → void` (세션당 한 번) |
| 필드 `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (기본값 4 MB) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

`WasmUtils`로 스크립트가 어느 컨텍스트에서 실행 중인지 확인할 수 있습니다. 각 컨텍스트의 의미는 `/wasm/permissions/`에 설명되어 있습니다.

| 멤버 | 시그니처 |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, 빌드 시 `CVR_SCRIPTING_CONTEXT_*` 전처리기 심볼로 결정되며 호스트를 호출하지 않습니다.) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / GameInternal / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (월드는 `Any`, 프롭은 소환한 플레이어 쪽에서 `Self`, 나머지는 `Other`, 아바타는 현재 게임 빌드에서 `None`) |

### `CVR` 네임스페이스의 게임 API

`LocalPlayer` (정적 클래스)는 이 클라이언트를 실행 중인 플레이어를 나타냅니다. 월드와 프롭에서 사용할 수 있습니다. 아바타에서는 접근 검사가 없는 멤버인 `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset`과 `CharacterController`의 게터만 동작합니다.

| 멤버 | 시그니처 |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (카메라는 자신의 콘텐츠 안에 있어야 합니다.) |
| `Respawn` | `() → void` |

`LocalPlayer.CharacterController` (정적 클래스)는 로컬 플레이어의 이동과 물리를 제어합니다. 약 140개의 멤버가 있으며 전체 목록은 [LocalPlayer.CharacterController](/wasm/api/character-controller/)에 있습니다.

| 멤버 | 시그니처 |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)` 및 회전 파라미터가 없는 오버로드 |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | 상세 페이지 참고 |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| 걷기, 비행, 수영, 점프, 중력 및 지면 설정 조회와 변경 | `GetMaxWalkSpeed()`, `SetJumpImpulse(float)`, `SetOverrideGravity(...)` 등 |

`Player`는 원격 플레이어 또는 로컬 플레이어를 가리키는 핸들입니다.

| 멤버 | 시그니처 |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string` (`AccessUserIdentity` 권한 필요) |
| `GetUsername` | `() → string` (권한 제한 없음) |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (이 빌드에서는 `NotImplementedException`을 던집니다.) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

`Avatar`, `Prop`, `Portal`은 사용자 콘텐츠를 가리키는 핸들입니다. 조회 메서드의 이름은 `Get*()` 형식을 따릅니다.

| 멤버 | Avatar | Prop | Portal |
|---|---|---|---|
| `GetAllAvatars` / `GetAllProps` (정적) | `() → Avatar[]` | `() → Prop[]` | 해당 없음 |
| `GetCurrentAvatar` / `GetCurrentProp` (정적) | `() → Avatar` | `() → Prop` | 해당 없음 |
| `GetWearer` / `GetSpawner` | `() → Player` | `() → Player` | 속성 `Spawner → Player` |
| `GetName` / `GetContentId` | 둘 다 `() → string` | 둘 다 `() → string` | 해당 없음 |
| `GetRootObject` / `GetRootTransform` | `() → GameObject` / `() → Transform` | 왼쪽과 같음 | 속성 `RootObject` / `RootTransform` |
| `GetPosition` / `SetPosition` | 해당 없음 | 해당 없음 | `() → Vector3` / `(Vector3) → void` |
| `GetRotation` / `SetRotation` | 해당 없음 | 해당 없음 | `() → Quaternion` / `(Quaternion) → void` |
| `IsAnchored` | 해당 없음 | 해당 없음 | `() → bool` |
| `Destroy` | 해당 없음 | `() → void` | 해당 없음 |
| `SetCollisionExcludeLayers` | `(LayerMask) → void` | `(LayerMask) → void` | 해당 없음 |
| `GetCollisionExcludeLayers` / `ResetCollisionExcludeLayers` | 둘 다 지원 | 둘 다 지원 | 해당 없음 |

`AvatarPoint`는 플레이어의 시점이나 음성 지점을 나타냅니다. 시점은 아바타의 머리 본 아래에 있으므로 정면 방향이 카메라와 정확히 일치하지 않고 머리 본을 따라갑니다. 조준점 기준으로 방향을 구하려면 `Camera.main`을 사용하세요. 자세한 내용은 [CVR 호스트 함수의 AvatarPoint 섹션](api/cvr-bindings.md#avatarpoint)을 참고하세요.

| 멤버 | 시그니처 |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World`는 현재 월드를 가리키는 월드 전용 핸들입니다. 현재 게임 빌드에서는 모든 멤버가 `NotImplementedException`을 던지므로 예외를 처리하거나 호출을 피하세요.

| 멤버 | 시그니처 |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | `string` 속성 |

`WorldSettings`는 월드 전용 정적 클래스입니다.

| 멤버 | 시그니처 |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

`CVRInput` (정적 클래스)으로 모든 콘텐츠 유형에서 플레이어 입력을 읽을 수 있습니다. `Set*`으로 덮어쓴 입력은 월드 VM의 `OnInputReady` 안에서 호출했을 때만 게임에 전달됩니다. 자세한 내용은 [CVRInput](/wasm/api/cvr-input/)을 참고하세요.

| 멤버 | 시그니처 |
|---|---|
| `GetButtonDown` / `WasButtonDown` / `WasPressedThisFrame` / `WasReleasedThisFrame` | `(CVRButton) → bool` |
| `Movement` / `LastMovement` / `MovementDelta` | `static Vector3` |
| `Look` / `LastLook` / `LookDelta` | `static Vector2` |
| `InteractRight` / `InteractLeft` / `GripRight` / `GripLeft` (`Last*` / `*Delta` 변형 포함) | `static float` |
| `SetButton` | `(CVRButton, bool state) → void` |
| `SetAllButtons` | `(CVRButton buttons) → void` |
| `SetMovement` / `SetLook` | `(Vector3) → void` / `(Vector2) → void` |
| `SetInteractRight/Left` / `SetGripRight/Left` | 각각 `(float) → void` |
| `CVRButton` 열거형 (플래그, `ulong`) | `Jump`, `Sprint`, `InteractRight`, `InteractLeft`, `GripRight`, `GripLeft` |

`CVRCamera`, `CVRPlayerCamera`, `CVRPortableCamera`는 CCK 스텁에 남아 있지만 현재 CCK와 게임 빌드에서는 어떤 멤버도 바인딩하지 않으므로 사용하지 마세요. 자세한 내용은 [CVRCamera](/wasm/api/cvr-camera/)를 참고하세요.

### `WasmScripting.ProxyExtensions`

| 멤버 | 시그니처 |
|---|---|
| `IsDestroyed` (`object` 확장 메서드) | `() → bool` (`UnityEngine.Object` 프록시가 파괴된 에셋을 가리키면 true를 반환합니다.) |

여기까지가 CVR 전용 API의 전체 범위입니다. 그 밖에 AI가 호출하려는 API는 표준 UnityEngine이나 위에 나온 표준 `WasmScripting`에 속하는지 확인하세요. 어느 쪽에도 없는 API는 AI가 만들어 쓸 수 없도록 지시하세요.

## AI에 제공할 문서 주소

아래 문서를 함께 제공하면 AI가 사용할 수 있는 API를 판단하는 데 도움이 됩니다.

| 페이지 | 제공하는 정보 |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | `CVR` 임포트 모듈에 있는 모든 호스트 함수를 분류별로 정리합니다. |
| `/wasm/api/unity-surface/` | 실제로 공개된 약 280개의 Unity API 바인딩을 다룹니다. |
| `/wasm/api/not-exposed/` | 샌드박스에서 허용하지 않는 API를 정리합니다. `File.WriteAllText`가 왜 동작하지 않는지 여러 번 설명할 필요가 줄어듭니다. |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`, `[ExternallyVisible]` 등의 특성을 설명합니다. |
| `/wasm/events/` | `ScriptEvent` 열거형에 있는 정확한 이벤트 이름과 시그니처를 제공합니다. |
| `/wasm/permissions/` | 콘텐츠 유형별 링커 구분과 소유자 및 범위 검사를 설명합니다. |
| `/wasm/world-permissions/` | `FileStorageApiAllowed`, `AccessUserIdentity` 등의 권한을 설명합니다. |
| `/wasm/unity-events-rewiring/` | `[ExternallyVisible]`의 전체 동작과 이 특성이 없을 때 어떤 일이 생기는지 설명합니다. |
| `/wasm/serialization/` | `[WasmSerialized]`의 동작과 런타임 상태 및 저장 상태의 차이를 설명합니다. |
| `/wasm/networking/` | `Networking.SendMessage` 오버로드, `BufferWriter`와 `BufferReader` 사용법, 전송 유형을 설명합니다. |
| `/wasm/api/buffer-reader-writer/` | 메시지를 쓰고 읽는 정확한 문법을 제공합니다. AI 도구는 없는 오버로드를 만들어 쓰기 쉽습니다. |
| `/wasm/errors-and-debugging/` | 검증기 오류 ID별 해결 방법과 스크립트가 컴파일되지만 동작하지 않을 때 게임 로그를 읽는 방법을 설명합니다. |
| `/wasm/examples/` 및 `/wasm/examples/ports/` | UdonSharp에서 WASM으로 이식하는 예제를 포함해 실제로 동작하는 예제를 제공합니다. |

Claude의 WebFetch, Gemini의 그라운딩, ChatGPT의 웹 검색처럼 웹에 접근할 수 있는 기능이 있으면 학습 데이터에 의존하지 말고 이 주소의 문서를 직접 읽도록 지시하세요.

## 도구별 참고 사항

### Claude

프로젝트 지침에 제약 조건을 넣으면 Claude가 잘 따릅니다. 같은 블록에 "References" 섹션을 만들고 문서 주소를 추가하세요. WebFetch를 켜고 API 질문에 답하기 전에 바인딩 목록을 읽도록 지시하세요.

Claude는 XML 문서 주석을 여러 문단에 걸쳐 쓰기도 합니다. 주석은 한 줄로 쓰고 독스트링과 `<summary>` 블록은 만들지 말라고 지시하세요. `BufferWriter`와 `BufferReader`를 함께 쓰는 예제를 하나 보여 주면 같은 방식으로 잘 작성합니다.

### Gemini

Gem에 제약 조건을 넣으면 도움이 되지만, Gemini는 Claude보다 빨리 원래 습관으로 돌아가 `System.Net.Http`를 쓰기도 합니다. 몇 차례 대화할 때마다 그라운딩을 다시 적용하세요. 공개 문서 주소를 그라운딩에 쓰면 안정적입니다.

Gemini는 가끔 CVR의 `Player` 클래스와 VRChat의 `VRCPlayerApi`를 혼동해 두 클래스의 메서드를 섞어 씁니다. 초반에 확인하세요.

### ChatGPT (GPT-4o / o1 / o3 / 4.5)

맞춤 지침이나 프로젝트에 제약 조건을 넣으세요. 추론 모델 (o1, o3)은 메시지 태그 표를 설계하는 데 능숙하므로 코드를 쓰기 전에 전송 형식을 명시해 달라고 하세요. 파일 하나로 끝나는 스크립트에는 4o로 충분합니다. 동작 스크립트가 여러 개 필요한 규모라면 먼저 설계를 요청하세요.

### Ollama / 로컬 모델

로컬 모델은 앞서 제공한 컨텍스트를 더 빨리 놓치므로 Modelfile의 `SYSTEM`에 제약 조건을 짧게 넣으세요. 아주 간단한 스크립트보다 복잡한 작업에는 파라미터가 약 80억 개 미만인 모델을 피하세요.

규모가 큰 작업은 사용할 API 정리, 코드 작성, 검토 순으로 나누세요. 한 번에 세 가지를 모두 맡길 때보다 단계마다 필요한 컨텍스트 창이 작아집니다.

## 사용자 메시지용 프롬프트 템플릿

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

모델에 사용할 바인딩을 먼저 나열하고 확인을 받을 때까지 코드를 쓰지 말라고 하면, 지어낸 API를 대부분 걸러낼 수 있습니다.

## AI 도구에서 자주 나오는 실수

버튼을 눌러도 오류 없이 아무 반응이 없는 가장 흔한 원인은 Button이 호출하는 메서드에 `[ExternallyVisible]`이 빠진 경우입니다. 코드가 맞아 보이고 컴파일과 업로드도 되지만, 버튼을 눌러도 아무 일도 일어나지 않습니다. AI가 작성한 코드에서 `Button.onClick`의 대상 메서드를 모두 찾아 이 특성이 붙어 있는지 확인하세요.

`UnityEngine.Input.GetKey(...)`는 월드 스크립트에만 바인딩됩니다. 프롭과 아바타에서는 `CVR.CVRInput.GetButtonDown(CVRButton.X)`를 사용하거나 `CVRInput.Movement`와 `Look` 축 값을 읽으세요.

`System.IO.File`, `StreamReader`, `Path.Combine`은 사용할 수 없습니다. 데이터는 `WasmScripting.FileStorage`로 저장하세요. AI가 `FileStorage.WriteAllText` 같은 헬퍼를 만들어 쓰기도 하지만, 실제로는 `WriteFile(name, Span<byte>)`과 `offset`을 받는 오버로드만 있습니다. `HttpClient`와 `UnityWebRequest`도 바인딩되지 않습니다. CVR에서 HTTP를 쓰려면 월드 권한이 필요하며, 자세한 내용은 `/wasm/world-permissions/`을 참고하세요.

게스트는 단일 스레드에서 실행되므로 여기저기 `async Task`를 붙여도 도움이 되지 않습니다. `async/await`는 동작하지만 병렬로 실행할 수 없고 작업자 스레드도 사용할 수 없습니다. 런타임에서 `UnityEngine.Object.Find`와 `GameObject.Find`를 호출할 수는 있지만 느립니다. Inspector에서 레퍼런스를 연결해 두는 편이 좋습니다.

VRChat의 UdonSharp를 학습한 AI 도구는 `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()`, `SendCustomNetworkEvent`처럼 CVR에서 쓸 수 없는 코드를 작성하기도 합니다. 이식할 때는 [UdonSharp 대응표](/wasm/udonsharp-mapping/)를 참고하세요. VRChat의 상호작용 이벤트인 `override void Interact()`도 WASM에는 없습니다. UnityEvent로 `CVRInteractable`과 메서드를 연결하고 메서드에 `[ExternallyVisible]`을 붙이세요.

AI는 `[WasmSerialized]`가 메서드 호출 사이에 런타임 상태를 유지한다고 가정하기도 합니다. 이 특성은 저장과 불러오기에만 쓰입니다. 런타임 상태는 일반 필드에 두세요.

## 배포 전 점검표

1. 클래스에 `public partial`이 붙어 있고 `WasmScripting.WasmBehaviour`를 상속합니다.
2. UnityEvent의 영구 리스너가 호출하는 모든 메서드에 `public`과 `[ExternallyVisible]`이 붙어 있고, Inspector에서 연결한 이름은 스크립트의 이름과 정확히 일치합니다.
3. `System.IO`, `System.Net`, `System.Reflection.Emit`을 임포트하지 않으며, `System.Threading.Tasks`에 크게 의존하는 패턴이 없습니다.
4. 모든 Unity 및 CVR API 호출에 대응하는 항목이 `/wasm/api/cvr-bindings/` 또는 `/wasm/api/unity-surface/`에 있습니다. 빠르게 점검하려면 스크립트와 바인딩 문서를 함께 제공하고, 문서에서 찾을 수 없는 호출을 표시해 달라고 하세요.
5. 네트워크 코드는 `BufferWriter`와 `BufferReader`를 사용합니다. 메시지를 받을 때는 `sender`가 예상한 발신자 (네트워크 ID가 가장 낮아 상태를 관리하는 플레이어, 프롭을 소환한 플레이어, 특정 ID의 플레이어 등)인지 확인합니다.
6. `[WasmSerialized]`는 저장했다가 불러온 뒤에도 값이 남아야 하는 필드에만 붙입니다. 카운터나 selected[] 배열에는 붙이지 않습니다.
7. 비밀 정보가 하드코딩되어 있지 않습니다. Lua와 마찬가지로 스크립트 전체가 모든 클라이언트에 전달된다는 위협 모델을 적용합니다.

## AI가 문제를 해결하지 못할 때

각 바인딩 문서에 나오는 CCK 스텁 (예를 들어 `CVR.Player`)을 AI에 보여 주세요. 실제 메서드 시그니처는 스텁에 있습니다. 그래도 해결되지 않으면 확실하지 않은 바인딩 두세 개만 쓰는 작은 테스트 스크립트를 요청해 업로드하세요. 스크립트가 작을수록 문제를 빨리 찾을 수 있습니다.

이벤트가 전달되지 않으면 빌드 로그의 `[RewireUnityEvents]` 줄을 AI에 붙여넣으세요. 포인터를 올렸을 때 강조되지만 눌러도 동작하지 않는 버튼은 대개 이 로그에서 단서를 찾을 수 있습니다.

컴파일은 되는데 게임에서 의도한 대로 동작하지 않으면 AI에 게임의 `Player.log`를 제공하세요. [컴파일러 오류 및 디버깅의 AI 도구 섹션](/wasm/errors-and-debugging/#for-ai-assistants)에 문제를 확인하는 순서, 로그 위치, 검색할 줄이 나와 있습니다.

한 도구로 계속 막히면 다른 도구를 써 보세요. Claude, Gemini, ChatGPT가 놓치는 부분은 서로 달라 다른 도구로 검토하면 해결의 실마리를 찾는 경우가 많습니다.

## 관련 문서

[빠른 시작](/wasm/quickstart/)에서는 스크립트를 직접 작성하는 방법을, [스크립트 작성](/wasm/authoring/)에서는 전체 작업 흐름을 확인할 수 있습니다. [Unity 이벤트 재연결](/wasm/unity-events-rewiring/)에서는 `[ExternallyVisible]`이 적용되는 전 과정을, [권한](/wasm/permissions/)에서는 콘텐츠 유형별 링커 구분과 소유자 및 범위 검사를 설명합니다. [UdonSharp 대응표](/wasm/udonsharp-mapping/)는 VRChat에 익숙한 제작자와 AI 도구가 코드를 이식하는 데 도움이 됩니다. [예제](/wasm/examples/)는 AI에 동작하는 코드의 패턴을 보여 줄 때 쓰세요.
