---
title: "Pagsulat ng Script sa Tulong ng AI"
description: "Mga WASM script sa ChilloutVR na magko-compile at tatakbo gamit ang Claude, Gemini, ChatGPT o lokal na model: sandbox rules, system prompt at checklist."
tags: [wasm, ai, authoring]
sourceHash: "9bedf9135059"
---

Kayang sumulat ng mga AI assistant ng CVR WASM script kung malinaw sa kanila mula sa simula ang mga pinapayagan ng sandbox. Ibigay sa assistant ang system prompt at ang snapshot ng API na partikular sa CVR sa ibaba, pagkatapos ay suriin ang ginawang script gamit ang talaan sa bandang dulo. Kadalasang pare-pareho ang sanhi ng mga problemang ito: kulang na `[ExternallyVisible]`, mga nakasanayang paraan sa VRChat at mga tawag na para lamang sa world pero ginagamit sa mga script ng prop o avatar.

Ang mga CVR WASM script ay nakasulat sa C# at maagang kino-compile bilang WebAssembly module na pinapatakbo ng laro sa sandbox. Maliit at malinaw ang saklaw ng API na maaaring tawagin ng script. Ipinagpapalagay ng mga AI assistant na magagamit ang buong library ng .NET at lahat ng API ng Unity, kaya nakakagawa sila ng code na nagko-compile sa ordinaryong C# project ngunit pumapalya sa CCK build o walang ginagawa sa runtime nang walang error.

## Mga raw na pahina para sa AI assistant [#give-the-assistant-the-raw-pages]

Kadalasang buod lamang ng na-render na pahina ang ibinabalik ng mga tool sa pagkuha ng pahina sa web, kaya nawawala ang mga code block. Ibigay sa assistant ang mga kopya sa Markdown. Idagdag ang `.md` sa address ng anumang pahina (halimbawa, https://cvr.wiki/wasm/api/cvr-input.md), o ibigay ang https://cvr.wiki/wasm/llms-full.txt at https://cvr.wiki/wasm/api/llms-full.txt para sa buong mga seksiyon at https://cvr.wiki/llms.txt para sa talaan ng mga pahina. Para sa script ng prop, ang [Gabay sa pag-script para sa mga prop](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md) ang pinakamaikling wastong panimulang reperensiya. Nakasaad dito kung aling mga member ng Physics, Camera, Input at mga API ng CVR ang magagamit, pati ang gumaganang pattern ng raycast.

## Mga kailangang maunawaan ng AI bago sumulat ng code [#what-the-ai-must-understand-before-it-writes-a-line]

I-paste ang sumusunod sa system prompt, sa mga tagubilin ng project sa Claude, sa context ng Gem sa Gemini, sa Custom Instructions sa ChatGPT o sa `SYSTEM` ng Modelfile sa Ollama.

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

## Saklaw ng mga binding na partikular sa CVR (snapshot) [#cvr-specific-binding-surface-snapshot]

> Para sa CCK 4.0.3-Preview.2-WASM (WASM module 0.0.86) ang snapshot na ito, kaya suriin muli ito sa bawat bagong CCK. Nakalista ang mga binding ng Unity sa [Saklaw ng mga Binding](/wasm/api/bindings-surface/), na may marka para sa mga type na magagamit lamang sa world.

Mula sa Unity ang karamihan sa API. Gumagana ang Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D at iba pa gaya ng nakasaad sa dokumentasyon ng Unity, maliban sa mga member na para lamang sa world at walang ginagawa sa mga prop at avatar. Idinagdag ng CVR ang mga class sa ibaba, kaya wala ang mga ito sa dokumentasyon ng Unity. Para sa iba pang API, sundin ng AI tool ang dokumentasyon ng Unity. Nakasaad sa bawat talahanayan kung aling mga member ang umiiral, kung ano ang tinatanggap ng mga ito at kung ano ang ibinabalik. Mas detalyado ang paliwanag sa pahina ng bawat API, kaya ibigay sa AI ang mga link sa mga iyon bago ito sumulat ng komplikadong script.

### Namespace na `WasmScripting`: base behaviour at mga serbisyo sa runtime [#wasmscripting-namespace-base-behaviour-and-runtime-services]

Ang `WasmBehaviour` ang base class na minamana ng mga script.

| Member | Signature | Mga tala |
|---|---|---|
| `[ExternallyVisible]` (attribute sa mga method) | Wala | Kailangan sa bawat public na method na target ng persistent event ng Unity o ng `TriggerScriptEvent`. Walang epekto ang tawag kung wala ito. |
| `[WasmSerialized]` (attribute sa mga field) | Wala | Isinasama sa build ang value ng private na field sa editor nang hindi ipinapakita ang field sa Inspector. Gamitin ang `[SerializeField]` para sa mga field na itinatakda roon. Hindi ito sistema ng pag-save o para sa runtime state. |

Ang `BufferWriter` (class na `IDisposable`) at `BufferReader` (isang `ref struct`) ang nagpa-pack at nag-a-unpack ng mga byte ng mensahe. Nasa [BufferReader at BufferWriter](/wasm/api/buffer-reader-writer/) ang buong reperensiya.

| Member | Signature |
|---|---|
| Constructor ng `BufferWriter` | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`, `(T? value)`, `(ReadOnlySpan<T> value)`, `(T[] value)` kung `T : unmanaged` |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`, `(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| Constructor ng `BufferReader` | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`, `(out T? value)`, `(out ReadOnlySpan<T> value)`, `(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`, `(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

Ang `FileStorage` ay API para lamang sa world na gumagana na parang key-value store at nangangailangan ng pahintulot na `WorldPermissions.FileStorageApiAllowed`. Nasa `ChilloutVR/WorldData/<worldId>/LocalStorage/` ang mga file, sa ilalim ng folder ng lokal na application data. Sa kasalukuyang build ng laro, kailangan din ang `FileStorageReadRawFiles` para gumawa ng file. Naglalabas ng exception ang `ReadFile` kapag walang file na may ibinigay na pangalan, at nagdaragdag ang `WriteFile` sa dulo ng buong file kapag higit sa 0 ang offset. Nasa [Storage ng file](/wasm/file-storage/) ang mga detalye.

| Member | Signature |
|---|---|
| `ReadFile` | `(string fileName) → CVRFile` / `(string fileName, int offset, int length) → CVRFile` |
| `WriteFile` | `(string fileName, Span<byte> bytes) → void` / `(string fileName, Span<byte> bytes, int offset) → void` |
| `DeleteFile` | `(string fileName) → void` |
| `RenameFile` | `(string oldFileName, string newFileName) → void` |
| `FileExists` | `(string fileName) → bool` |
| `GetFiles` | `() → string[]` |
| `GetFileSize` | `(string fileName) → int` |
| `GetTotalSize` / `GetTotalCapacity` | `() → long` / `() → long` |

Humihingi ang `WorldPermissions` ng mga pahintulot sa user sa runtime.

| Member | Signature |
|---|---|
| `CurrentPermissions` | static na `WorldPermissions` (kasalukuyang mga ipinagkaloob na pahintulot) |
| `Request` | `static (WorldPermissions permissions) → void` (hanggang isang prompt bawat pag-load ng world; tingnan ang [Mga pahintulot sa world](/wasm/world-permissions/)) |
| Mga field: `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (default na 4 MB) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

Tinutukoy ng `WasmUtils` kung saang context tumatakbo ang script. Ipinaliliwanag sa `/wasm/permissions/` ang kahulugan ng bawat context. Natatanggap sa Release build ang mga exception mula sa laro bilang `WasmRemoteException` at may wrapper sa Debug build, kaya saluhin ang `Exception` at basahin ang `GetBaseException()` ([Mga exception sa script](/wasm/errors-and-debugging/#exceptions-in-your-script)).

| Member | Signature |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, itinatakda sa pag-build ng define na `CVR_SCRIPTING_CONTEXT_*`; walang tawag sa laro) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (`Any` sa world, `Self` sa prop sa client ng nag-spawn at `Other` sa ibang client, `None` sa avatar sa kasalukuyang build ng laro) |

### Namespace na `CVR`: API ng laro [#cvr-namespace-game-side-surface]

Dinaraan sa `Networking` ang mga mensahe sa pagitan ng mga client na nagpapatakbo ng iisang content. Kasama ng `SendType` ang API na ito sa namespace na `CVR` sa laro, ngunit nasa `WasmScripting` ang mga ito sa kopya ng CCK na ginagamit ng Unity sa pag-compile, kaya gamitin ang parehong linya ng `using`. Gumagana ito sa mga world, prop at avatar, pati sa mga script ng avatar, bagaman hindi makapagpadala sa ibang kopya ng avatar ang kopya nito sa client ng gumagamit ([Networking](/wasm/networking/#avatar-scripts)).

| Member | Signature |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (event na maaaring i-assign) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (placeholder sa kasalukuyang build ng laro, walang ibinabalik na totoong manlalaro, kaya gamitin ang [pattern ng pinakamababang network ID](/wasm/networking/#authority-patterns)) |
| `Ping` | Property na `int` |
| `GetServerStartTime` | `() → long` (ibinabalik ang 0 sa kasalukuyang build ng laro) |
| `GetServerUptime` | `() → long` (kasalukuyang Unix time sa ms mula sa sariling orasan ng manlalaro sa kasalukuyang build ng laro) |
| `SendType` | Enum: `Unreliable`, `UnreliableSequenced`, `Reliable` (parehong unreliable ang unang dalawa) |

Ang `LocalPlayer` (static) ay ang manlalarong nagpapatakbo sa client na ito. Magagamit ito sa mga world at prop. Sa mga avatar, ito lamang ang mga gumaganang member: `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` at ang mga getter ng `CharacterController`.

| Member | Signature |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (kailangang nasa loob ng sariling content ang camera) |
| `Respawn` | `() → void` |

Pinangangasiwaan ng `LocalPlayer.CharacterController` (static) ang paggalaw at physics ng lokal na manlalaro. May humigit-kumulang 140 member ito na nakalista sa [LocalPlayer.CharacterController](/wasm/api/character-controller/).

| Member | Signature |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)` at isang overload na walang rotation |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | Tingnan ang pahina |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| Pagkuha at pagtatakda ng mga setting para sa paglakad, paglipad, paglangoy, pagtalon, gravity at ground | `GetMaxWalkSpeed()`, `SetJumpImpulse(float)`, `SetOverrideGravity(...)`, ... |

Ang `Player` ay handle sa remote o lokal na manlalaro.

| Member | Signature |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string` (kailangan ang `AccessUserIdentity`) |
| `GetUsername` | `() → string` (walang kailangang pahintulot) |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (naglalabas ng exception sa build na ito; `Exception` ang saluhin sa halip na `NotImplementedException`) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

Ang `Avatar`, `Prop` at `Portal` ay mga handle sa content ng user, at sumusunod ang mga pangalan ng mga member nito sa kumbensiyong `Get*()`.

| Member | Avatar | Prop | Portal |
|---|---|---|---|
| `GetAllAvatars` / `GetAllProps` (static) | `() → Avatar[]` | `() → Prop[]` | Hindi naaangkop |
| `GetCurrentAvatar` / `GetCurrentProp` (static) | `() → Avatar` | `() → Prop` | Hindi naaangkop |
| `GetWearer` / `GetSpawner` | `() → Player` | `() → Player` | Property na `Spawner → Player` |
| `GetName` / `GetContentId` | Parehong `() → string` | Parehong `() → string` | Hindi naaangkop |
| `GetRootObject` / `GetRootTransform` | `() → GameObject` / `() → Transform` | Pareho | Mga property na `RootObject` / `RootTransform` |
| `GetPosition` / `SetPosition` | Hindi naaangkop | Hindi naaangkop | `() → Vector3` / `(Vector3) → void` |
| `GetRotation` / `SetRotation` | Hindi naaangkop | Hindi naaangkop | `() → Quaternion` / `(Quaternion) → void` |
| `IsAnchored` | Hindi naaangkop | Hindi naaangkop | `() → bool` |
| `Destroy` | Hindi naaangkop | `() → void` | Hindi naaangkop |
| `SetCollisionExcludeLayers` | `(LayerMask) → void` | `(LayerMask) → void` | Hindi naaangkop |
| `GetCollisionExcludeLayers` / `ResetCollisionExcludeLayers` | Pareho | Pareho | Hindi naaangkop |

Ang `AvatarPoint` ay ang posisyon ng view o boses ng manlalaro. Ang parent ng viewpoint ay ang bone sa ulo ng avatar, kaya sumusunod ang direksiyon nito sa harap ng bone sa ulo at hindi eksakto sa direksiyon ng camera. Para sa pagpuntirya gamit ang crosshair, gamitin ang `Camera.main`. Nasa [seksiyon ng AvatarPoint sa pahina ng CVR API](api/cvr-bindings.md#avatarpoint) ang mga detalye.

| Member | Signature |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

Ang `World` ang handle sa kasalukuyang world at magagamit lamang sa mga world. Sa kasalukuyang build ng laro, naglalabas ng exception ang bawat member sa mga script ng world (nakasaad ang `NotImplementedException` sa log, ngunit `WasmRemoteException` ang natatanggap ng script, na may wrapper sa Debug build), kaya saluhin ang `Exception` o huwag gamitin ang API na ito.

| Member | Signature |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | Property na `string` |

Static ang `WorldSettings` at magagamit lamang sa world.

| Member | Signature |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

Ang `CVRInput` (static) ang ginagamit para sa input ng manlalaro sa lahat ng uri ng content. Umaabot lamang sa laro ang mga override na `Set*` kapag mula sa script ng world sa loob ng `OnInputReady`. Tingnan ang [CVRInput](/wasm/api/cvr-input/).

| Member | Signature |
|---|---|
| `GetButtonDown` / `WasButtonDown` / `WasPressedThisFrame` / `WasReleasedThisFrame` | `(CVRButton) → bool` |
| `Movement` / `LastMovement` / `MovementDelta` | `static Vector3` |
| `Look` / `LastLook` / `LookDelta` | `static Vector2` |
| `InteractRight` / `InteractLeft` / `GripRight` / `GripLeft` (pati ang mga anyong `Last*` / `*Delta`) | `static float` |
| `SetButton` | `(CVRButton, bool state) → void` |
| `SetAllButtons` | `(CVRButton buttons) → void` |
| `SetMovement` / `SetLook` | `(Vector3) → void` / `(Vector2) → void` |
| `SetInteractRight/Left` / `SetGripRight/Left` | `(float) → void` bawat isa |
| Enum na `CVRButton` (mga flag, `ulong`) | `Jump`, `Sprint`, `InteractRight`, `InteractLeft`, `GripRight`, `GripLeft` |

Sa kopya lamang ng CCK na ginagamit ng Unity sa pag-compile umiiral ang `CVRCamera`, `CVRPlayerCamera` at `CVRPortableCamera`. Wala ang mga ito sa API na ginagamit sa pag-build ng script, kaya nagko-compile sa Unity ang script na bumabanggit sa mga ito ngunit pumapalya sa CCK build (`CS0246` o `CS0103`, o `CS0234` kung isinulat bilang `CVR.CVRCamera`). Gamitin ang `Camera.main` at mga sariling camera ([Mga camera ng CVR](/wasm/api/cvr-camera/) para sa karagdagang detalye). Sinasadyang ihinto ng `CVRUtils.CrashVM()` ang mga script ng content. Sa WASM build lamang ito umiiral, kaya ilagay ito sa loob ng `#if CVR_SCRIPTING_ENVIRONMENT`.

### `WasmScripting.ProxyExtensions` [#wasmscriptingproxyextensions]

| Member | Signature |
|---|---|
| `IsDestroyed` (extension sa `object`) | `() → bool` (true kapag na-destroy na ang object na tinutukoy ng reference; ganoon din ang sinusuri ng `obj == null`) |

Ito ang buong saklaw ng API na partikular sa CVR. Ang anumang iba pang tawag na susubukang gamitin ng AI ay maaaring mula sa karaniwang UnityEngine, sa karaniwang `WasmScripting` (nasa itaas) o inimbento lamang. Kailangang tumanggi ang AI na magsulat ng mga inimbentong tawag.

## Mga URL na maaaring ibigay o ipabasa sa AI [#urls-to-feed-the-ai-or-have-it-fetch]

Sulit na isama sa context ng AI ang mga sumusunod na pahina.

| Pahina | Nilalaman para sa AI |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | Lahat ng member ng CVR API ayon sa kategorya. |
| `/wasm/api/unity-surface/` | Pag-andar ng Unity API sa mga script, kung kaninong mga object ang maaaring baguhin ng script, mga type at member na para lamang sa world, mga limitasyon sa kaligtasan at mga pangalang gagamitin mula sa Unity 2022. |
| `/wasm/api/types/` | Isang pahina para sa bawat type na naglilista ng lahat ng naka-bind na member at kung saan gumagana ang mga ito, halimbawa, `/wasm/api/types/unityengine/transform/`. |
| `/wasm/api/not-exposed/` | Mga hindi pinapayagan ng sandbox. Nababawasan ang paulit-ulit na tanong kung bakit hindi gumagana ang mga tawag gaya ng `File.WriteAllText`. |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`, `[ExternallyVisible]` at iba pa. |
| `/wasm/events/` | Mga eksaktong pangalan at signature ng mga event. |
| `/wasm/permissions/` | Mga maaaring tawagin at mga object na maaaring galawin ng script ng world, prop at avatar. |
| `/wasm/world-permissions/` | Paghingi sa manlalaro ng `AccessUserIdentity`, `FileStorageApiAllowed` at quota ng storage, pati ang paghawak sa mga sagot na bahagi lamang ng kahilingan ang pinayagan. |
| `/wasm/unity-events-rewiring/` | Detalyadong paliwanag sa `[ExternallyVisible]` at kung ano ang mangyayari kapag wala ito. |
| `/wasm/serialization/` | Pag-andar ng `[WasmSerialized]` at kung aling mga value sa Inspector ang umaabot sa script. |
| `/wasm/networking/` | Mga overload ng `Networking.SendMessage`, mga pattern ng `BufferWriter` at `BufferReader`, at mga uri ng pagpapadala. |
| `/wasm/api/buffer-reader-writer/` | Eksaktong syntax ng pag-pack at pag-unpack (madalas mag-imbento ng overload ang mga AI tool). |
| `/wasm/errors-and-debugging/` | Bawat ID ng validator at ang solusyon dito, pati ang pagbasa sa log ng laro kapag nagko-compile ang script ngunit pumapalya. |
| `/wasm/examples/` at `/wasm/examples/ports/` | Mga gumaganang halimbawa ng pattern, kabilang ang paglilipat mula sa UdonSharp tungo sa WASM. |

Kung may kakayahang mag-browse ang tool (Claude na may WebFetch, Gemini na may grounding, ChatGPT na may browsing), ipakuha rito ang nilalaman ng mga URL na ito sa halip na umasa ito sa training data.

## Mga tala ayon sa tool [#tool-specific-notes]

| Tool | Paglalagyan ng bloke ng mga patakaran | Mga dapat bantayan |
| --- | --- | --- |
| Claude | Mga tagubilin ng project, kasama ang mga URL bilang seksiyong "Mga reperensiya" sa loob ng parehong bloke. I-enable ang WebFetch at ipabasa ang pahina ng mga binding bago sumagot ang AI sa mga tanong tungkol sa API. | Mahahaba ang isinusulat nitong mga XML doc comment, kaya humiling ng comment na iisang linya lamang at walang blokeng `<summary>`. Mahusay na nitong nasusundan ang mga pattern ng `BufferWriter` at `BufferReader` matapos makakita ng isang halimbawa. |
| Gemini | Sa isang Gem. Maaasahan ang grounding mula sa URL ng pampublikong dokumentasyon. | Mas mabilis itong bumalik sa ideyang "Gagamit na lang ako ng `System.Net.Http`", kaya ibalik ang mga reperensiya sa context pagkatapos ng ilang palitan ng mensahe. Napagpapalit din nito ang `Player` ng CVR at `VRCPlayerApi` ng VRChat. |
| ChatGPT (GPT-4o, o1, o3, 4.5) | Custom Instructions o isang Project. | Mahusay magplano ng talahanayan ng mga tag ng mensahe ang mga reasoning model, kaya ipatukoy ang wire format bago ipasulat ang code. Sapat ang 4o para sa mga script na nasa iisang file. Mas maayos ang malalaking disenyo kung magpaplano muna. |
| Ollama at mga lokal na model | Sa `SYSTEM` ng Modelfile. Panatilihing maikli dahil mas mabilis mawalan ng context ang mga lokal na model. | Iwasan ang mga model na may mas mababa sa humigit-kumulang 8 bilyong parameter para sa anumang mas komplikado sa payak na script. Hatiin ang mas malalaking gawain sa mga yugto (pagpaplano sa saklaw ng API, pagsulat at pagsusuri) na magkakasya ang bawat isa sa mas maliit na context. |

## Template ng prompt para sa mensahe sa AI [#a-user-message-prompt-template]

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

Natutukoy ang karamihan sa mga inimbentong API kung ipalilista muna sa model ang mga binding at paghihintayin ito ng kumpirmasyon bago sumulat.

## Mga karaniwang pagkakamali ng mga AI assistant [#common-pitfalls-ai-assistants-fall-into]

Ang pinakakaraniwang problema na walang inilalabas na error ay ang kawalan ng `[ExternallyVisible]` sa method na target ng Button. Mukhang tama ang code, nagko-compile at naa-upload, ngunit walang nangyayari kapag pinipindot ang button. Hanapin sa code ng AI ang bawat target ng `Button.onClick` at tiyaking may ganoong attribute ang bawat isa.

Sa mga script ng world lamang may binding ang `UnityEngine.Input.GetKey(...)`. Sa mga prop at avatar, gamitin ang `CVR.CVRInput.GetButtonDown(CVRButton.X)` o basahin ang mga axis na `CVRInput.Movement` at `Look`.

Hindi magagamit ang `System.IO.File`, `StreamReader` at `Path.Combine`. Para mapanatili ang data sa pagitan ng mga session, gamitin ang `WasmScripting.FileStorage`, na para lamang sa mga script ng world. May ilang AI na nag-iimbento ng helper na `FileStorage.WriteAllText`, ngunit `WriteFile(name, Span<byte>)` lamang (pati ang overload na may `offset`) ang umiiral. Hindi rin magagamit ang `HttpClient` at `UnityWebRequest`, at walang HTTP API para sa mga script sa kasalukuyang build ng laro. Sine-save lamang ang pahintulot sa HTTP sa world.

Walang pakinabang ang malawakang paggamit ng `async Task` dahil iisa ang thread ng mga script. Gumagana ang `async/await`, ngunit walang sabayang pagpapatakbo ng mga gawain at hindi magagamit ang mga worker thread. May binding ang `GameObject.Find` at `Transform.Find` (wala naman sa grupo ng `FindObjectOfType`), ngunit mabagal ang paghahanap, at mas maayos ang mga reference na itinakda sa Inspector.

Nakagagawa ang mga AI tool na sinanay gamit ang UdonSharp ng VRChat ng mga tawag at attribute gaya ng `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` at `SendCustomNetworkEvent`, na walang gamit dito. Nasa [Pagtutugma ng mga feature ng UdonSharp at CVR WASM](/wasm/udonsharp-mapping/) ang reperensiya sa paglilipat ng script. Ganoon din ang `override void Interact()`, ang event ng VRChat para sa interaksiyon na wala sa WASM. Iugnay ang `CVRInteractable` sa method gamit ang UnityEvent at `[ExternallyVisible]`.

Ipinagpapalagay din ng mga assistant na pinananatili ng `[WasmSerialized]` ang runtime state sa pagitan ng mga tawag sa method o sine-save ito sa pagitan ng mga pagbisita. Isinasama lamang nito sa build ang value ng private na field mula sa editor. Ilagay ang runtime state sa mga ordinaryong field at gamitin ang `FileStorage` para sa data na kailangang manatili pagkatapos ng pagbisita.

## Talaan ng mga dapat suriin bago ilabas ang script [#verification-checklist-before-you-ship]

1. Tiyaking `public partial` ang class at nagmamana ito sa `WasmScripting.WasmBehaviour`.
2. Tiyaking `public` at may `[ExternallyVisible]` ang bawat method na target ng persistent listener ng UnityEvent, at eksaktong tugma ang mga koneksiyong itinakda sa Inspector sa mga pangalan sa script.
3. Suriing walang import ng `System.IO`, `System.Net` o `System.Reflection.Emit` at walang mabibigat na pattern na gumagamit ng `System.Threading.Tasks`.
4. Hanapin ang katumbas na member ng bawat tawag sa Unity at CVR API sa pahina nito sa ilalim ng `/wasm/api/types/` o sa `/wasm/api/cvr-bindings/`. Para sa mabilisang pagsusuri, ibigay sa AI ang script at ang mga pahinang iyon bilang context, at ipatukoy ang mga tawag na hindi nito matunton sa reperensiya.
5. Tiyaking gumagamit ng `BufferWriter` at `BufferReader` ang code na may networking, at sa pagtanggap ng mensahe, sinusuri muna kung tugma ang `sender` sa inaasahang pinagmulan (ang may awtoridad na may pinakamababang network ID, ang nag-spawn ng prop, ID ng target at iba pa) at kung tama ang haba ng mensahe bago ito basahin.
6. Tiyaking may `[SerializeField]` ang mga private na field na itinatakda ng user sa Inspector, at walang `[WasmSerialized]` ang mga counter o array na selected[].
7. Tiyaking walang naka-hardcode na secret. Pareho sa Lua ang modelo ng banta dahil ipinapadala sa bawat client ang bawat byte ng script.
8. Tiyaking walang script na nagdaragdag ng isa sa mga sariling class na `WasmBehaviour` gamit ang `AddComponent<T>()`, dahil naglalabas ito ng exception sa kasalukuyang build ng laro. Ilagay ang script sa object nito sa Unity, alisin ang check kung dapat itong magsimulang naka-disable, at i-enable ito sa code gamit ang `enabled = true`.
9. Tiyaking nasubukan ang script sa laro bukod sa Play Mode ng Unity. Gumamit ng Build & Test para sa world, i-upload at i-spawn ang prop (hindi nag-i-spawn ng prop ang Build & Test sa kasalukuyang build ng laro), at subukan ang anumang may networking o para lamang sa may-ari gamit ang na-upload na content at ikalawang client.

## Mga paraan kapag hindi makausad ang AI [#what-to-do-when-the-ai-is-stuck]

Ipakita sa AI ang pahina ng CVR API para sa mga type ng CVR (halimbawa, `CVR.Player`) na may eksaktong mga signature. Para sa member ng Unity, ibigay ang pahina ng type na nagsasaad kung may binding ito at may link sa dokumentasyon ng Unity. Kung kulang pa rin iyon, humiling ng maliit na programang pansubok na gumagamit lamang ng dalawa o tatlong binding na kailangang suriin, at i-upload ito. Mas mabilis matutukoy ang problema kung mas maliit ang script.

Kapag may problema sa dispatch, i-paste ang mga linya ng `[RewireUnityEvents]` mula sa log ng build at ipabasa sa AI. Karaniwang makikita roon ang palatandaan ng problema kapag nagha-highlight ang button sa pagtapat ng pointer ngunit walang nati-trigger sa pagpindot.

Kung nagko-compile ang script ngunit hindi gumagana nang tama sa laro, ibigay sa AI ang `Player.log` ng laro. Nasa [seksiyon para sa mga AI assistant sa Mga error sa pag-compile at pag-debug](/wasm/errors-and-debugging/#for-ai-assistants) ang mga hakbang, kung paano hanapin ang log at kung aling mga linya ang dapat hanapin dito.

Kung hindi pa rin makausad ang isang tool, sumubok ng iba. Magkakaiba ang mga detalyeng hindi napapansin ng Claude, Gemini at ChatGPT, kaya madalas nakatutulong ang panibagong pagsusuri ng ibang tool.

## Mga kaugnay na pahina [#see-also]

Saklaw ng [Mabilisang pagsisimula](/wasm/quickstart/) ang pagsulat ng script nang mano-mano, at ng [Paggawa ng WASM script](/wasm/authoring/) ang buong lifecycle. Detalyado ang gamit ng `[ExternallyVisible]` sa [Pag-redirect ng mga UnityEvent](/wasm/unity-events-rewiring/), at saklaw ng [Mga Pahintulot at Pagkontrol sa Access](/wasm/permissions/) ang mga tawag at object na maaaring gamitin ng bawat uri ng content. Makakatulong ang [Pagtutugma ng mga feature ng UdonSharp at CVR WASM](/wasm/udonsharp-mapping/) sa mga AI at mga taong galing sa VRChat, at may mga pattern sa [Mga halimbawa ng WASM](/wasm/examples/) na maaaring pag-aralan ng AI.
