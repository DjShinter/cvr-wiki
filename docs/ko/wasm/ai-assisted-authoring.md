---
title: "AI를 활용한 WASM 스크립트 작성"
description: "Claude, Gemini, ChatGPT, 로컬 모델로 WASM 스크립트 작성, 컴파일, 실행: 샌드박스 규칙, 시스템 프롬프트, 점검표."
tags: [wasm, ai, authoring]
sourceHash: "9bedf9135059"
---

AI를 활용해 CVR WASM 스크립트를 작성하려면 먼저 샌드박스에서 허용하는 동작을 알려 줘야 합니다. 아래 시스템 프롬프트와 CVR 전용 API 목록을 AI에 제공하고, 작성한 코드는 문서 끝부분의 점검표에 따라 확인합니다. AI가 작성한 스크립트 대부분은 비슷한 이유로 문제가 생깁니다. `[ExternallyVisible]`을 빠뜨리거나, VRChat에서 쓰던 방식을 적용하거나, 프롭과 아바타 스크립트에 월드 전용 API를 호출하는 코드를 넣는 경우입니다.

CVR WASM 스크립트는 미리 WebAssembly 모듈로 컴파일한 C# 코드이며, 게임은 이 모듈을 샌드박스에서 실행합니다. 스크립트에서 호출할 수 있는 API는 범위가 작고 명확합니다. AI 도구는 .NET 라이브러리 전체와 모든 Unity API를 사용할 수 있다고 가정하는 경우가 많아, 일반 C# 프로젝트에서는 컴파일되지만 CCK 빌드에 실패하거나 런타임에 오류 없이 아무 동작도 하지 않는 코드를 작성하기도 합니다.

## AI에 제공할 원시 문서 [#give-the-assistant-the-raw-pages]

웹 문서를 가져오는 도구는 렌더링된 페이지를 요약하면서 코드 블록을 누락하는 경우가 많으므로 Markdown 사본을 읽도록 지시합니다. 페이지 주소 끝에 `.md`를 붙입니다(예: https://cvr.wiki/wasm/api/cvr-input.md). 섹션 전체를 읽으려면 다음 주소(https://cvr.wiki/wasm/llms-full.txt 및 https://cvr.wiki/wasm/api/llms-full.txt )를, 페이지 목록을 보려면 페이지 색인(https://cvr.wiki/llms.txt )을 제공합니다. 프롭 스크립트를 작성할 때는 [프롭 스크립팅 가이드](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md )가 필요한 내용을 가장 간결하고 정확하게 정리합니다. Physics, Camera, Input, CVR API에서 사용할 수 있는 멤버와 실제로 동작하는 레이캐스트 방식을 다룹니다.

## 코드 작성 전에 AI가 알아야 할 제약 조건 [#what-the-ai-must-understand-before-it-writes-a-line]

아래 내용을 시스템 프롬프트에 붙여 넣습니다. Claude의 프로젝트 지침, Gemini의 Gem 컨텍스트, ChatGPT의 맞춤 지침 또는 Ollama Modelfile의 `SYSTEM`에 넣으면 됩니다.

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

## CVR 전용 바인딩 목록(스냅샷) [#cvr-specific-binding-surface-snapshot]

> 이 목록은 CCK 4.0.3-Preview.2-WASM(WASM 모듈 0.0.86)을 기준으로 하므로 CCK가 업데이트될 때마다 다시 확인합니다. Unity 쪽 API는 [바인딩 목록](/wasm/api/bindings-surface/)에 정리되어 있으며 월드 전용 타입도 표시되어 있습니다.

API 대부분은 Unity API입니다. Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D 등은 Unity 문서에 나오는 대로 동작하지만 월드 전용 멤버는 프롭과 아바타에서 아무 동작도 하지 않습니다. 아래 클래스는 CVR에서 추가했으므로 Unity 문서에 나오지 않습니다. 그 외 API는 AI 도구가 Unity 문서를 기준으로 사용하도록 합니다. 각 표에는 멤버의 존재 여부와 받는 인수, 반환값을 확인하는 데 필요한 정보만 담았습니다. 상세한 동작은 각 API 문서에서 설명하므로 복잡한 코드를 작성하기 전에 AI에 해당 문서의 링크를 제공합니다.

### `WasmScripting` 네임스페이스: 기본 비헤이비어와 런타임 기능 [#wasmscripting-namespace-base-behaviour-and-runtime-services]

`WasmBehaviour`는 스크립트가 상속하는 기본 클래스입니다.

| 멤버 | 시그니처 | 참고 |
|---|---|---|
| `[ExternallyVisible]` (메서드 특성) | 없음 | Unity 영구 이벤트나 `TriggerScriptEvent`의 대상인 공개 메서드에 필요합니다. 빠뜨리면 호출해도 아무 동작도 하지 않습니다. |
| `[WasmSerialized]` (필드 특성) | 없음 | 비공개 필드를 Inspector에 표시하지 않고 에디터의 값을 빌드에 포함합니다. Inspector에서 설정할 필드에는 `[SerializeField]`를 사용합니다. 데이터 저장이나 런타임 상태 유지에 쓰는 특성은 아닙니다. |

`BufferWriter`(클래스, `IDisposable`)와 `BufferReader`(`ref struct`)는 메시지의 바이트 데이터를 쓰고 읽습니다. 전체 레퍼런스는 [BufferReader와 BufferWriter](/wasm/api/buffer-reader-writer/)에 나와 있습니다.

| 멤버 | 시그니처 |
|---|---|
| `BufferWriter` 생성자 | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`, `(T? value)`, `(ReadOnlySpan<T> value)`, `(T[] value)` (제약 조건 `T : unmanaged`) |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`, `(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| `BufferReader` 생성자 | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`, `(out T? value)`, `(out ReadOnlySpan<T> value)`, `(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`, `(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

`FileStorage`는 키-값 저장소와 비슷하게 동작하는 월드 전용 API로, `WorldPermissions.FileStorageApiAllowed` 권한이 필요합니다. 파일은 로컬 애플리케이션 데이터 폴더의 `ChilloutVR/WorldData/<worldId>/LocalStorage/`에 저장됩니다. 현재 게임 빌드에서는 파일을 생성할 때 `FileStorageReadRawFiles` 권한도 필요합니다. 존재하지 않는 파일 이름으로 `ReadFile`을 호출하면 예외가 발생하며, `WriteFile`에 0보다 큰 오프셋을 넘기면 파일 끝에 데이터를 추가합니다. 자세한 내용은 [파일 저장소](/wasm/file-storage/)에 나와 있습니다.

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

`WorldPermissions`는 런타임에 사용자에게 기능별 권한을 요청합니다.

| 멤버 | 시그니처 |
|---|---|
| `CurrentPermissions` | 정적 `WorldPermissions` (현재 허용된 권한) |
| `Request` | `static (WorldPermissions permissions) → void` (월드 로드당 권한 요청 창을 최대 한 번 표시합니다. [월드 권한](/wasm/world-permissions/) 참조) |
| 필드: `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (기본값 4 MB) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

`WasmUtils`로 스크립트가 실행되는 컨텍스트를 확인할 수 있습니다. 각 컨텍스트의 의미는 `/wasm/permissions/`에 나와 있습니다. 게임에서 발생한 예외는 Release 빌드에서 `WasmRemoteException`으로 전달되고 Debug 빌드에서는 다른 예외에 래핑되어 전달되므로 `Exception`을 잡아 `GetBaseException()`으로 확인합니다([스크립트의 예외 처리](/wasm/errors-and-debugging/#exceptions-in-your-script) 참조).

| 멤버 | 시그니처 |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, 빌드 시 `CVR_SCRIPTING_CONTEXT_*` 전처리기 기호로 결정되며 게임 쪽을 호출하지 않습니다.) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (월드는 `Any`, 프롭은 소환한 플레이어에게서 `Self`, 나머지에게서 `Other`, 아바타는 현재 게임 빌드에서 `None`) |

### `CVR` 네임스페이스: 게임 API [#cvr-namespace-game-side-surface]

`Networking`은 같은 콘텐츠를 실행하는 클라이언트 간의 메시지 버스입니다. 게임에서는 이 타입과 `SendType`이 `CVR` 네임스페이스에 있지만, Unity에서 컴파일할 때 참조하는 CCK API에는 `WasmScripting`에 있으므로 두 `using` 문을 모두 사용합니다. 월드와 프롭뿐 아니라 아바타 스크립트에서도 동작하지만, 착용자 클라이언트의 아바타에서는 다른 클라이언트의 같은 아바타로 메시지를 보낼 수 없습니다([네트워킹](/wasm/networking/#avatar-scripts) 참조).

| 멤버 | 시그니처 |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (할당 가능한 이벤트) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (현재 게임 빌드에서는 자리표시자로 실제 플레이어를 반환하지 않으므로 [네트워크 ID가 가장 낮은 플레이어를 사용하는 방식](/wasm/networking/#authority-patterns)을 따릅니다.) |
| `Ping` | 속성 `int` |
| `GetServerStartTime` | `() → long` (현재 게임 빌드에서는 0 반환) |
| `GetServerUptime` | `() → long` (현재 게임 빌드에서는 플레이어 자신의 시계에 따른 현재 Unix 시간을 밀리초 단위로 반환) |
| `SendType` | 열거형: `Unreliable`, `UnreliableSequenced`, `Reliable` (앞의 두 값은 모두 비신뢰 전송) |

`LocalPlayer`(정적)는 현재 클라이언트를 실행하는 플레이어입니다. 월드와 프롭에서 사용할 수 있습니다. 아바타에서는 `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset`과 `CharacterController`의 읽기 접근자만 동작합니다.

| 멤버 | 시그니처 |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (카메라가 스크립트와 같은 콘텐츠에 속해야 함) |
| `Respawn` | `() → void` |

`LocalPlayer.CharacterController`(정적)는 로컬 플레이어의 이동과 물리를 처리합니다. [LocalPlayer.CharacterController](/wasm/api/character-controller/)에 전체 멤버 약 140개가 정리되어 있습니다.

| 멤버 | 시그니처 |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)` 및 회전 인수가 없는 오버로드 |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | 해당 페이지 참조 |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| 걷기, 비행, 수영, 점프, 중력, 지면 설정 읽기 및 변경 | `GetMaxWalkSpeed()`, `SetJumpImpulse(float)`, `SetOverrideGravity(...)`, ... |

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
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (현재 빌드에서는 예외 발생. `Exception`을 잡아야 하며 `NotImplementedException`을 잡으면 안 됩니다.) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

`Avatar`, `Prop`, `Portal`은 사용자 콘텐츠를 가리키는 핸들이며, 메서드 이름은 `Get*()` 규칙을 따릅니다.

| 멤버 | Avatar | Prop | Portal |
|---|---|---|---|
| `GetAllAvatars` / `GetAllProps` (정적) | `() → Avatar[]` | `() → Prop[]` | 해당 없음 |
| `GetCurrentAvatar` / `GetCurrentProp` (정적) | `() → Avatar` | `() → Prop` | 해당 없음 |
| `GetWearer` / `GetSpawner` | `() → Player` | `() → Player` | 속성 `Spawner → Player` |
| `GetName` / `GetContentId` | 둘 다 `() → string` | 둘 다 `() → string` | 해당 없음 |
| `GetRootObject` / `GetRootTransform` | `() → GameObject` / `() → Transform` | 동일 | 속성 `RootObject` / `RootTransform` |
| `GetPosition` / `SetPosition` | 해당 없음 | 해당 없음 | `() → Vector3` / `(Vector3) → void` |
| `GetRotation` / `SetRotation` | 해당 없음 | 해당 없음 | `() → Quaternion` / `(Quaternion) → void` |
| `IsAnchored` | 해당 없음 | 해당 없음 | `() → bool` |
| `Destroy` | 해당 없음 | `() → void` | 해당 없음 |
| `SetCollisionExcludeLayers` | `(LayerMask) → void` | `(LayerMask) → void` | 해당 없음 |
| `GetCollisionExcludeLayers` / `ResetCollisionExcludeLayers` | 둘 다 | 둘 다 | 해당 없음 |

`AvatarPoint`는 플레이어의 시점 또는 음성 송출 위치입니다. 시점은 아바타의 머리 본 아래에 있으므로 전방 방향도 카메라와 정확하게 일치하지 않고 머리 본을 따라갑니다. 조준점 방향을 구할 때는 `Camera.main`을 사용합니다. 자세한 내용은 [CVR API 문서의 AvatarPoint 항목](api/cvr-bindings.md#avatarpoint)에 나와 있습니다.

| 멤버 | 시그니처 |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World`는 현재 월드를 가리키는 월드 전용 핸들입니다. 현재 게임 빌드에서는 월드 스크립트에서 모든 멤버가 예외를 발생시킵니다. 로그에는 `NotImplementedException`이 나오지만 스크립트에는 `WasmRemoteException`이 전달되며 Debug 빌드에서는 다른 예외에 래핑됩니다. 따라서 `Exception`을 잡거나 이 API를 사용하지 않습니다.

| 멤버 | 시그니처 |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | 속성 `string` |

`WorldSettings`는 정적 월드 전용 API입니다.

| 멤버 | 시그니처 |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

`CVRInput`(정적)은 모든 콘텐츠 유형에서 플레이어의 입력을 읽는 API입니다. `Set*` 계열로 입력을 재정의하려면 월드 스크립트의 `OnInputReady` 안에서 호출해야 게임에 반영됩니다. [CVRInput](/wasm/api/cvr-input/)을 참조합니다.

| 멤버 | 시그니처 |
|---|---|
| `GetButtonDown` / `WasButtonDown` / `WasPressedThisFrame` / `WasReleasedThisFrame` | `(CVRButton) → bool` |
| `Movement` / `LastMovement` / `MovementDelta` | `static Vector3` |
| `Look` / `LastLook` / `LookDelta` | `static Vector2` |
| `InteractRight` / `InteractLeft` / `GripRight` / `GripLeft` (및 `Last*` / `*Delta` 계열) | `static float` |
| `SetButton` | `(CVRButton, bool state) → void` |
| `SetAllButtons` | `(CVRButton buttons) → void` |
| `SetMovement` / `SetLook` | `(Vector3) → void` / `(Vector2) → void` |
| `SetInteractRight/Left` / `SetGripRight/Left` | 각각 `(float) → void` |
| `CVRButton` 열거형(플래그, `ulong`) | `Jump`, `Sprint`, `InteractRight`, `InteractLeft`, `GripRight`, `GripLeft` |

`CVRCamera`, `CVRPlayerCamera`, `CVRPortableCamera`는 Unity에서 컴파일할 때 참조하는 CCK API에만 있습니다. 스크립트 빌드용 API에는 세 타입 모두 없으므로 코드에 쓰면 Unity에서는 컴파일되지만 CCK 빌드에 실패합니다(`CS0246` 또는 `CS0103`, 또는 `CS0234`(`CVR.CVRCamera`로 쓴 경우)). `Camera.main`과 직접 설정한 카메라를 사용합니다(자세한 내용은 [CVR 카메라](/wasm/api/cvr-camera/) 참조). `CVRUtils.CrashVM()`은 콘텐츠의 스크립트를 의도적으로 중지합니다. WASM 빌드에만 있으므로 `#if CVR_SCRIPTING_ENVIRONMENT` 안에서 사용합니다.

### `WasmScripting.ProxyExtensions` [#wasmscriptingproxyextensions]

| 멤버 | 시그니처 |
|---|---|
| `IsDestroyed` (`object` 확장 메서드) | `() → bool` (참조가 가리키는 오브젝트가 파괴되었으면 true를 반환합니다. `obj == null`로도 같은 검사를 할 수 있습니다.) |

위 목록은 CVR 전용 API 전체를 다룹니다. AI가 이 밖의 API를 호출하려 한다면 표준 UnityEngine이나 앞에서 설명한 표준 `WasmScripting` API인지 확인하고, 실제로 존재하지 않는 API를 임의로 만들어 쓰지 않도록 지시합니다.

## AI에 제공할 참고 문서 주소 [#urls-to-feed-the-ai-or-have-it-fetch]

아래 문서는 컨텍스트를 차지하는 분량만큼 참고할 가치가 있습니다.

| 문서 | AI가 참고할 내용 |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | 모든 CVR API 멤버를 기능별로 정리합니다. |
| `/wasm/api/unity-surface/` | 스크립트에서 Unity API가 어떻게 동작하는지 설명합니다. 변경할 수 있는 오브젝트의 범위, 월드 전용 타입과 멤버, 안전 제한, 코드에서 쓸 Unity 2022 이름을 다룹니다. |
| `/wasm/api/types/` | 타입마다 바인딩된 모든 멤버와 사용 가능한 콘텐츠 유형을 정리한 페이지가 있습니다. 예를 들어 `/wasm/api/types/unityengine/transform/`이 있습니다. |
| `/wasm/api/not-exposed/` | 샌드박스가 차단하는 API를 다룹니다. `File.WriteAllText`가 왜 동작하지 않는지 AI와 여러 번 확인할 필요가 줄어듭니다. |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`, `[ExternallyVisible]` 등의 특성을 설명합니다. |
| `/wasm/events/` | 정확한 이벤트 이름과 시그니처를 확인할 수 있습니다. |
| `/wasm/permissions/` | 월드, 프롭, 아바타에서 호출할 수 있는 API와 접근할 수 있는 대상을 설명합니다. |
| `/wasm/world-permissions/` | 플레이어에게 `AccessUserIdentity`, `FileStorageApiAllowed` 권한과 저장소 할당량을 요청하는 방법, 일부만 허용된 경우의 처리 방법을 다룹니다. |
| `/wasm/unity-events-rewiring/` | `[ExternallyVisible]`이 적용되는 전 과정을 설명하고 특성이 없을 때의 동작을 보여 줍니다. |
| `/wasm/serialization/` | `[WasmSerialized]`의 동작과 스크립트에 전달되는 Inspector 값을 설명합니다. |
| `/wasm/networking/` | `Networking.SendMessage`의 오버로드와 `BufferWriter`, `BufferReader` 사용 방식, 전송 유형을 다룹니다. |
| `/wasm/api/buffer-reader-writer/` | 메시지를 쓰고 읽는 정확한 문법을 확인합니다(AI 도구가 없는 오버로드를 만들어 쓰기 쉽습니다). |
| `/wasm/errors-and-debugging/` | 검증기의 진단 ID별 해결 방법과 컴파일된 스크립트가 동작하지 않을 때 게임 로그를 읽는 방법을 설명합니다. |
| `/wasm/examples/` 및 `/wasm/examples/ports/` | UdonSharp에서 WASM으로의 이식을 포함해 실제 구현 예제를 제공합니다. |

사용하는 도구가 웹에 접근할 수 있다면(Claude의 WebFetch, Gemini의 그라운딩, ChatGPT의 웹 검색 등) AI가 학습 데이터에 의존하지 않고 위 주소의 문서를 직접 읽도록 지시합니다.

## 도구별 참고 사항 [#tool-specific-notes]

| 도구 | 제약 조건을 넣을 위치 | 주의할 점 |
| --- | --- | --- |
| Claude | 프로젝트 지침. 같은 블록에 참고 문서 항목을 만들어 주소를 추가합니다. WebFetch를 활성화하고 API 질문에 답하기 전에 바인딩 목록 페이지를 읽도록 합니다. | 긴 XML 문서 주석을 작성하는 경향이 있으므로 `<summary>` 블록 없이 한 줄로 주석을 작성하도록 요청합니다. `BufferWriter`와 `BufferReader` 예제를 한 번 제공하면 해당 방식을 잘 따릅니다. |
| Gemini | Gem. 공개 문서 주소를 그라운딩의 근거로 제공하면 안정적으로 동작합니다. | `System.Net.Http`를 그대로 사용하려는 경향이 더 빨리 나타나므로 대화가 몇 차례 오갈 때마다 그라운딩을 다시 적용합니다. CVR의 `Player`와 VRChat의 `VRCPlayerApi`를 혼동하기도 합니다. |
| ChatGPT (GPT-4o, o1, o3, 4.5) | 맞춤 지침 또는 프로젝트 | 추론 모델은 메시지 태그 표를 잘 설계하므로 코드를 작성하기 전에 메시지의 전송 형식을 정하도록 요청합니다. 파일 하나로 끝나는 스크립트에는 4o로 충분하며, 규모가 큰 작업은 설계부터 진행하는 편이 좋습니다. |
| Ollama 및 로컬 모델 | Modelfile의 `SYSTEM`. 로컬 모델은 컨텍스트를 더 빨리 놓치므로 간결하게 작성합니다. | 아주 간단한 스크립트가 아니라면 파라미터가 약 80억 개 미만인 모델은 피합니다. 규모가 큰 작업은 각 단계가 작은 컨텍스트에 들어가도록 API 계획, 작성, 검토로 나눕니다. |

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

모델에 사용할 바인딩을 먼저 나열하고 확인을 받을 때까지 코드 작성을 기다리도록 요청하면, 임의로 만들어 낸 API를 대부분 걸러낼 수 있습니다.

## AI가 생성한 스크립트의 흔한 오류 [#common-pitfalls-ai-assistants-fall-into]

오류가 드러나지 않는 가장 흔한 원인은 Button의 대상 메서드에 `[ExternallyVisible]`이 빠진 경우입니다. 코드가 올바르게 보이고 컴파일과 업로드가 끝나도 버튼을 누르면 아무 반응이 없습니다. AI가 작성한 코드에서 `Button.onClick`의 대상 메서드를 모두 찾아 이 특성이 붙어 있는지 확인합니다.

`UnityEngine.Input.GetKey(...)`는 월드 스크립트 전용 바인딩입니다. 프롭과 아바타에서는 `CVR.CVRInput.GetButtonDown(CVRButton.X)`를 사용하거나 `CVRInput.Movement`와 `Look`의 축 값을 읽습니다.

`System.IO.File`, `StreamReader`, `Path.Combine`은 사용할 수 없습니다. 데이터 저장에는 `WasmScripting.FileStorage`를 사용하며 월드 스크립트에서만 가능합니다. 일부 AI는 `FileStorage.WriteAllText`라는 헬퍼를 임의로 만들어 쓰지만, 쓰기에는 `WriteFile(name, Span<byte>)`과 `offset`을 받는 오버로드만 제공됩니다. `HttpClient`와 `UnityWebRequest`도 사용할 수 없으며 현재 게임 빌드에는 스크립트용 HTTP API가 없습니다. 월드의 HTTP 권한은 저장만 됩니다.

스크립트는 단일 스레드에서 실행되므로 곳곳에 `async Task`를 사용해도 도움이 되지 않습니다. `async/await`는 동작하지만 병렬 실행은 불가능하며 작업자 스레드도 사용할 수 없습니다. `GameObject.Find`와 `Transform.Find`는 바인딩되어 있지만(`FindObjectOfType` 계열은 바인딩되지 않음), 검색 속도가 느리므로 Inspector에서 미리 참조를 연결해 두는 편이 좋습니다.

VRChat의 UdonSharp를 학습한 AI 도구는 CVR에서 사용할 수 없는 `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()`, `SendCustomNetworkEvent` 같은 코드를 만들기도 합니다. 이식 시 대응하는 API는 [UdonSharp ↔ CVR WASM 대응표](/wasm/udonsharp-mapping/)에서 확인할 수 있습니다. VRChat의 상호작용 이벤트인 `override void Interact()`도 WASM에 없습니다. UnityEvent로 `CVRInteractable`을 대상 메서드에 연결하고 `[ExternallyVisible]`을 붙입니다.

AI 도구는 `[WasmSerialized]`가 메서드 호출 사이의 런타임 상태를 유지하거나 월드를 다시 방문할 때까지 데이터를 보존한다고 가정하기도 합니다. 이 특성은 비공개 필드의 에디터 값을 빌드에 포함하는 역할만 합니다. 런타임 상태는 일반 필드에 두고, 재방문 시에도 유지할 데이터는 `FileStorage`로 저장합니다.

## 배포 전 점검표 [#verification-checklist-before-you-ship]

1. 클래스가 `public partial`로 선언되어 있고 `WasmScripting.WasmBehaviour`를 상속하는지 확인합니다.
2. UnityEvent의 영구 리스너가 호출하는 메서드가 모두 `public`으로 선언되어 있고 `[ExternallyVisible]`이 붙어 있는지, Inspector에 연결한 이름이 스크립트의 이름과 정확히 일치하는지 확인합니다.
3. `System.IO`, `System.Net`, `System.Reflection.Emit`을 임포트하는 코드나 `System.Threading.Tasks`를 과도하게 사용하는 코드가 없는지 확인합니다.
4. 모든 Unity 및 CVR API 호출에 대응하는 멤버가 `/wasm/api/types/` 아래의 해당 페이지 또는 `/wasm/api/cvr-bindings/`에 있는지 확인합니다. 빠르게 점검하려면 스크립트와 해당 문서를 AI의 컨텍스트에 제공하고 근거를 찾지 못한 호출을 표시하도록 요청합니다.
5. 네트워크 코드에서 `BufferWriter`와 `BufferReader`를 사용하고, 메시지를 받으면 데이터를 읽기 전에 `sender`가 예상 발신자(네트워크 ID가 가장 낮아 처리 권한을 가진 플레이어, 프롭을 소환한 플레이어, 대상 ID의 플레이어 등)와 일치하는지 및 메시지 길이를 검사하는지 확인합니다.
6. 사용자가 Inspector에서 설정하는 비공개 필드에는 `[SerializeField]`가 붙어 있는지, 카운터나 selected[] 배열에는 `[WasmSerialized]`가 붙어 있지 않은지 확인합니다.
7. 비밀 정보를 하드코딩하지 않았는지 확인합니다. Lua와 마찬가지로 스크립트의 모든 바이트가 모든 클라이언트에 전달되므로 같은 위협 모델을 적용합니다.
8. 직접 작성한 `WasmBehaviour` 클래스를 `AddComponent<T>()`로 추가하는 코드가 없는지 확인합니다. 현재 게임 빌드에서는 이 호출이 예외를 발생시킵니다. Unity에서 스크립트를 대상 오브젝트에 미리 붙이고 비활성 상태로 시작하려면 체크를 해제한 뒤 코드에서 `enabled = true`로 활성화합니다.
9. Unity의 Play Mode 외에도 게임에서 테스트했는지 확인합니다. 월드는 Build & Test로 테스트하고, 프롭은 업로드한 뒤 소환합니다(현재 게임 빌드에서는 Build & Test로 프롭이 소환되지 않습니다). 네트워크 코드나 소유자 전용 코드는 업로드한 콘텐츠와 두 번째 클라이언트로 테스트합니다.

## AI가 스크립트 문제를 해결하지 못합니까? [#what-to-do-when-the-ai-is-stuck]

CVR 타입(예: `CVR.Player`)은 정확한 시그니처가 나오는 CVR API 문서를, Unity 멤버는 바인딩 여부와 Unity 문서 링크가 나오는 해당 타입 페이지를 AI에 제공합니다. 그래도 해결되지 않으면 동작이 확실하지 않은 바인딩 두세 개만 사용하는 작은 테스트 프로그램을 요청해 업로드합니다. 스크립트가 작을수록 문제를 빨리 찾을 수 있습니다.

이벤트 전달에 문제가 있으면 빌드 로그에서 `[RewireUnityEvents]`가 찍힌 줄을 복사해 AI가 읽도록 합니다. 포인터를 올리면 강조되지만 눌러도 이벤트가 발생하지 않는 버튼은 대개 이 로그에서 확인할 수 있습니다.

스크립트가 컴파일되지만 게임에서는 의도대로 동작하지 않으면 게임의 `Player.log`를 AI에 제공합니다. 로그를 찾는 방법과 조사 순서, 검색할 로그 줄은 [컴파일러 오류와 디버깅의 AI 도구 항목](/wasm/errors-and-debugging/#for-ai-assistants)에 나와 있습니다.

한 도구에서 계속 문제를 해결하지 못하면 다른 도구로 검토합니다. Claude, Gemini, ChatGPT가 놓치는 부분은 서로 다르므로 다른 도구의 의견을 받아 해결의 실마리를 찾는 경우가 많습니다.

## 관련 문서 [#see-also]

[빠른 시작](/wasm/quickstart/)에서는 스크립트를 직접 작성하는 방법을, [WASM 스크립트 작성](/wasm/authoring/)에서는 작성부터 실행까지 전체 과정을 다룹니다. [Unity 이벤트 재연결](/wasm/unity-events-rewiring/)에서는 `[ExternallyVisible]`이 적용되는 전 과정을 설명하고, [권한](/wasm/permissions/)에서는 콘텐츠 유형마다 호출할 수 있는 API와 접근할 수 있는 대상을 다룹니다. [UdonSharp ↔ CVR WASM 대응표](/wasm/udonsharp-mapping/)는 VRChat 방식에 익숙한 AI와 제작자가 코드를 이식할 때 도움이 되며, [예제](/wasm/examples/)에는 AI가 참고할 수 있는 구현 방식이 나와 있습니다.
