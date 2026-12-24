---
title: "Paggawa ng Script sa Tulong ng AI"
description: "Gabay sa paggawa ng mga CVR WASM script na nagko-compile at tumatakbo gamit ang Claude, Gemini, ChatGPT o lokal na model ng Ollama, kasama ang mga patakaran ng sandbox, handang i-paste na system prompt at talaan ng mga dapat suriin."
tags: [wasm, ai, authoring]
sourceHash: "74bbd85c48e0"
---

Makagagawa ang mga AI assistant ng mga CVR WASM script kung malinaw na sa kanila ang mga limitasyon ng sandbox bago sila magsulat. Ibigay muna sa assistant ang system prompt at ang buod ng API na partikular sa CVR sa ibaba, saka suriin ang script gamit ang talaan sa bandang dulo ng pahina. Karaniwang pumapalya ang script na gawa ng AI kapag walang `[ExternallyVisible]` kung saan ito kailangan, kapag nadadala sa CVR ang mga paraang ginagamit sa VRChat, o kapag may tawag na para lamang sa world sa script ng prop o avatar.

Kino-compile ng NativeAOT ang mga CVR WASM script na nakasulat sa C# bilang `.wasm` module na tumatakbo sa [Wasmtime](https://wasmtime.dev) sa loob ng CVR client. Maliit at malinaw ang saklaw ng API ng host, ngunit madalas ipagpalagay ng mga AI assistant na magagamit ang buong .NET BCL. Dahil dito, nakagagawa sila ng code na nagko-compile sa karaniwang C# project pero bumabagsak sa validator ng CCK build o walang epekto sa runtime at wala ring abiso.

## Mga kopyang Markdown para sa assistant [#give-the-assistant-the-raw-pages]

Madalas na buod lamang ng na-render na pahina ang ibinabalik ng mga tool na kumukuha ng nilalaman sa web, kaya hindi naisasama ang mga code block. Para makuha ang kopyang Markdown ng anumang pahina, idagdag ang `.md` sa address nito (halimbawa, https://cvr.wiki/wasm/api/cvr-input.md). Ibigay ang https://cvr.wiki/wasm/llms-full.txt at https://cvr.wiki/wasm/api/llms-full.txt para sa buong mga seksiyon at https://cvr.wiki/llms.txt para sa index ng mga pahina. Sa paggawa ng script ng prop, ang [Gabay sa pag-script ng prop](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md) ang pinakamaikling reperensiyang nagbibigay ng tamang detalye. Nakasaad doon kung saan gumagana ang bawat member ng Physics, Camera, Input at ng mga API ng CVR, at may pattern din para sa raycast na gumagana sa prop.

## Mga patakaran para sa AI bago magsulat ng code [#what-the-ai-must-understand-before-it-writes-a-line]

I-paste ang system prompt sa ibaba sa project instructions ng Claude, sa context ng Gem sa Gemini, sa Custom Instructions ng ChatGPT o sa `SYSTEM` ng Modelfile sa Ollama.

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

## Talaan ng mga binding na partikular sa CVR [#cvr-specific-binding-surface-snapshot]

> Para sa CCK 4.0.3-Preview.2-WASM (WASM module 0.0.86) ang talaang ito, kaya suriin itong muli sa bawat bagong bersiyon ng CCK. Nasa [Saklaw ng mga Binding](/wasm/api/bindings-surface/) ang mga binding ng Unity, at may marka roon ang mga type na para lamang sa world.

Karamihan sa mga API ay mula sa Unity. Gumagana ang Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D at iba pang type ayon sa dokumentasyon ng Unity, maliban sa mga member na para lamang sa world, na walang epekto sa prop o avatar. Mga class na idinagdag ng CVR ang nasa ibaba, kaya wala ang mga ito sa dokumentasyon ng Unity. Para sa iba pang class, iyon ang dapat sangguniin ng AI.

Makikita sa bawat talahanayan kung aling mga member ang magagamit, kung anong mga argument ang tinatanggap ng mga ito at kung ano ang ibinabalik. Nasa pahina ng bawat API ang mas detalyadong paliwanag, kaya ibigay muna sa AI ang mga link bago ito magsulat ng mas komplikadong script.

### Base behaviour at mga serbisyo sa runtime sa namespace na `WasmScripting` [#wasmscripting-namespace-base-behaviour-and-runtime-services]

`WasmBehaviour` ang base class ng mga script.

| Member | Signature | Paliwanag |
|---|---|---|
| `[ExternallyVisible]` (attribute para sa mga method) | wala | Kailangan sa bawat public na method na target ng persistent na event ng Unity o ng `TriggerScriptEvent`. Walang epekto ang tawag kung wala ang attribute. |
| `[WasmSerialized]` (attribute para sa mga field) | wala | Pinananatili ang value ng field sa pag-save at pag-load. Hindi ito para sa runtime state sa pagitan ng mga callback. |

Sa `Networking` dumaraan ang mga mensahe sa pagitan ng mga client na nagpapatakbo ng iisang content. Magagamit ito sa mga world, prop at avatar, at dahil walang pagsusuri ng access sa alinman sa mga tawag nito, gumagana rin ang lahat ng ito sa mga script ng avatar.

| Member | Signature |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (event na maaaring i-assign) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (placeholder na walang ibinabalik na aktuwal na manlalaro sa kasalukuyang build ng laro, kaya gamitin ang [pattern batay sa pinakamababang network ID](/wasm/networking/#authority-patterns)) |
| `Ping` | property na `int` |
| `GetServerStartTime` | `() → long` (Unix timestamp sa ms) |
| `GetServerUptime` | `() → long` (ms) |
| `SendType` | enum na may mga pagpipiliang `Unreliable`, `UnreliableSequenced`, `Reliable` (unreliable ang paraan ng pagpapadala para sa unang dalawa) |

Pina-pack ng `BufferWriter` (class na `IDisposable`) ang mga byte ng mensahe, at ina-unpack naman ang mga ito ng `BufferReader` (isang `ref struct`). Nasa [BufferReader at BufferWriter](/wasm/api/buffer-reader-writer/) ang buong reperensiya.

| Member | Signature |
|---|---|
| Constructor ng `BufferWriter` | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`, `(T? value)`, `(ReadOnlySpan<T> value)`, `(T[] value)` (constraint sa lahat ng overload ang `T : unmanaged`) |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`, `(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| Constructor ng `BufferReader` | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`, `(out T? value)`, `(out ReadOnlySpan<T> value)`, `(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`, `(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

Ang `FileStorage` ay API para lamang sa mga world. Gumagana ito na parang key-value store at nangangailangan ng pahintulot na `WorldPermissions.FileStorageApiAllowed`. Nasa `ChilloutVR/WorldData/<worldId>/LocalStorage/` ang mga file sa loob ng lokal na folder ng application data. Sa kasalukuyang build ng laro, kailangan din ang `FileStorageReadRawFiles` upang makagawa ng file, at naglalabas ng exception ang `ReadFile` kung walang file na tumutugma sa pangalan. Kapag higit sa 0 ang offset sa `WriteFile`, sa dulo ng buong file idinadagdag ang data. Nasa [Storage ng File](/wasm/file-storage/) ang mga detalye.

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

Sa runtime ginagamit ang `WorldPermissions` upang humingi sa user ng pahintulot para sa mga kakayahan ng script.

| Member | Signature |
|---|---|
| `CurrentPermissions` | static na `WorldPermissions` (mga pahintulot na may bisa sa kasalukuyan) |
| `Request` | `static (WorldPermissions permissions) → void` (isang beses kada session) |
| Mga field na `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (default na 4 MB) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

Sa `WasmUtils` malalaman ng script ang context kung saan ito tumatakbo. Ipinaliliwanag sa `/wasm/permissions/` ang kahulugan ng bawat context.

| Member | Signature |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, na itinatakda ng define na `CVR_SCRIPTING_CONTEXT_*` sa pag-build, nang walang tawag sa host) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / GameInternal / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (`Any` sa world. Sa prop, `Self` para sa kopya ng nag-spawn at `Other` para sa ibang kopya. Sa avatar, `None` sa kasalukuyang build ng laro.) |

### Mga binding ng laro sa namespace na `CVR` [#cvr-namespace-game-side-surface]

Tumutukoy ang `LocalPlayer` (static) sa manlalarong nagpapatakbo ng lokal na client. Magagamit ito sa mga world at prop, ngunit sa avatar ay tanging ang mga member na walang pagsusuri ng access ang gumagana. Ang mga ito ay `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` at ang mga getter ng `CharacterController`.

| Member | Signature |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (kailangang nasa loob ng mismong content ng script ang camera) |
| `Respawn` | `() → void` |

Pinamamahalaan ng `LocalPlayer.CharacterController` (static) ang paggalaw at physics ng lokal na manlalaro. Nakalista ang lahat ng humigit-kumulang 140 member nito sa [LocalPlayer.CharacterController](/wasm/api/character-controller/).

| Member | Signature |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)` at isang overload na walang rotation |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | Tingnan ang pahina ng reperensiya. |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| Pagbasa at pagtatakda ng mga setting ng paglakad, paglipad, paglangoy, pagtalon, gravity at ground | `GetMaxWalkSpeed()`, `SetJumpImpulse(float)`, `SetOverrideGravity(...)`, ... |

Tumutukoy ang handle na `Player` sa isang remote na manlalaro o sa lokal na manlalaro.

| Member | Signature |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string` (kailangan ang pahintulot na `AccessUserIdentity`) |
| `GetUsername` | `() → string` (hindi kailangan ng pahintulot) |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (parehong naglalabas ng `NotImplementedException` sa build na ito) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

Mga handle sa content ng user ang `Avatar`, `Prop` at `Portal`. Sumusunod sa anyong `Get*()` ang mga pangalan ng kanilang mga member.

| Member | Avatar | Prop | Portal |
|---|---|---|---|
| `GetAllAvatars` / `GetAllProps` (static) | `() → Avatar[]` | `() → Prop[]` | Hindi naaangkop |
| `GetCurrentAvatar` / `GetCurrentProp` (static) | `() → Avatar` | `() → Prop` | Hindi naaangkop |
| `GetWearer` / `GetSpawner` | `() → Player` | `() → Player` | property na `Spawner → Player` |
| `GetName` / `GetContentId` | kapwa `() → string` | kapwa `() → string` | Hindi naaangkop |
| `GetRootObject` / `GetRootTransform` | `() → GameObject` / `() → Transform` | pareho | mga property na `RootObject` / `RootTransform` |
| `GetPosition` / `SetPosition` | Hindi naaangkop | Hindi naaangkop | `() → Vector3` / `(Vector3) → void` |
| `GetRotation` / `SetRotation` | Hindi naaangkop | Hindi naaangkop | `() → Quaternion` / `(Quaternion) → void` |
| `IsAnchored` | Hindi naaangkop | Hindi naaangkop | `() → bool` |
| `Destroy` | Hindi naaangkop | `() → void` | Hindi naaangkop |
| `SetCollisionExcludeLayers` | `(LayerMask) → void` | `(LayerMask) → void` | Hindi naaangkop |
| `GetCollisionExcludeLayers` / `ResetCollisionExcludeLayers` | kapwa magagamit | kapwa magagamit | Hindi naaangkop |

Tinutukoy ng `AvatarPoint` ang posisyon ng viewpoint o voice point ng manlalaro. Dahil child ng bone sa ulo ng avatar ang viewpoint, sumusunod ang direksiyon ng harap nito sa bone at hindi laging eksaktong nakatapat sa direksiyon ng camera. Para sa direksiyong tinututukan ng crosshair, gamitin ang `Camera.main`. Nasa [seksiyon ng AvatarPoint sa Mga Host Function ng CVR](api/cvr-bindings.md#avatarpoint) ang mga detalye.

| Member | Signature |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

Para lamang sa mga world ang `World`, ang handle sa kasalukuyang world. Sa build na ito ng laro, naglalabas ng `NotImplementedException` ang bawat member, kaya i-catch ang exception kung kailangan ang tawag, o laktawan ang tawag.

| Member | Signature |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | property na `string` |

Para lamang sa mga world ang static na `WorldSettings`.

| Member | Signature |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

Sa `CVRInput` (static) nakukuha ang input ng manlalaro para sa lahat ng uri ng content. Naipapasa lamang sa laro ang mga override na ginawa ng mga method na `Set*` kapag mula ang mga ito sa world VM sa loob ng `OnInputReady`. Tingnan ang [CVRInput](/wasm/api/cvr-input/).

| Member | Signature |
|---|---|
| `GetButtonDown` / `WasButtonDown` / `WasPressedThisFrame` / `WasReleasedThisFrame` | `(CVRButton) → bool` |
| `Movement` / `LastMovement` / `MovementDelta` | `static Vector3` |
| `Look` / `LastLook` / `LookDelta` | `static Vector2` |
| `InteractRight` / `InteractLeft` / `GripRight` / `GripLeft` (kasama ang mga anyong `Last*` / `*Delta`) | `static float` |
| `SetButton` | `(CVRButton, bool state) → void` |
| `SetAllButtons` | `(CVRButton buttons) → void` |
| `SetMovement` / `SetLook` | `(Vector3) → void` / `(Vector2) → void` |
| `SetInteractRight/Left` / `SetGripRight/Left` | `(float) → void` bawat isa |
| `CVRButton` na enum (mga flag, `ulong`) | `Jump`, `Sprint`, `InteractRight`, `InteractLeft`, `GripRight`, `GripLeft` |

Nananatiling mga stub sa CCK ang `CVRCamera`, `CVRPlayerCamera` at `CVRPortableCamera`, ngunit wala sa mga member ng mga ito ang may binding sa bersiyong ito ng CCK at sa build na ito ng laro, kaya iwasang gamitin ang mga ito. Nasa [CVRCamera](/wasm/api/cvr-camera/) ang karagdagang detalye.

### `WasmScripting.ProxyExtensions` [#wasmscriptingproxyextensions]

| Member | Signature |
|---|---|
| `IsDestroyed` (extension para sa `object`) | `() → bool` (ibinabalik ang true kapag nakaturo ang proxy ng `UnityEngine.Object` sa isang asset na na-destroy na) |

Saklaw ng talaang ito ang lahat ng binding na partikular sa CVR. Para sa iba pang tawag, maaaring gumamit ang AI ng mga karaniwang API ng UnityEngine o ng karaniwang `WasmScripting` na nakalista sa itaas. Kapag wala ang API sa alinman sa mga iyon, kailangang tumanggi ang AI na magsulat ng tawag sa di-umiiral na API.

## Mga reperensiya para sa AI [#urls-to-feed-the-ai-or-have-it-fetch]

Nagbibigay ang mga pahinang ito ng mga detalyeng kapaki-pakinabang na isama sa context ng AI.

| Pahina | Nilalaman para sa AI |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | Kumpletong talaan ng mga host function sa import module na `CVR`, ayon sa kategorya. |
| `/wasm/api/unity-surface/` | Humigit-kumulang 280 binding ng Unity API na magagamit mismo ng mga script. |
| `/wasm/api/not-exposed/` | Mga limitasyon ng sandbox na sumasagot sa mga paulit-ulit na tanong kung bakit hindi gumagana ang mga tawag gaya ng `File.WriteAllText`. |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`, `[ExternallyVisible]` at iba pang attribute. |
| `/wasm/events/` | Mga eksaktong pangalan at signature ng mga event mula sa enum na `ScriptEvent`. |
| `/wasm/permissions/` | Saklaw ng bawat linker at mga pagsusuri sa may-ari at saklaw ng target. |
| `/wasm/world-permissions/` | `FileStorageApiAllowed`, `AccessUserIdentity` at iba pang pahintulot. |
| `/wasm/unity-events-rewiring/` | Detalyadong gamit ng `[ExternallyVisible]` at epekto ng pagkawala ng attribute. |
| `/wasm/serialization/` | Pag-andar ng `[WasmSerialized]` at pagkakaiba ng runtime state at state na pinananatili sa pagitan ng mga session. |
| `/wasm/networking/` | Mga overload ng `Networking.SendMessage`, mga pattern sa paggamit ng `BufferWriter` at `BufferReader`, at mga uri ng pagpapadala. |
| `/wasm/api/buffer-reader-writer/` | Eksaktong syntax ng pag-pack at pag-unpack, dahil madalas magbigay ang mga AI tool ng mga overload na wala sa API. |
| `/wasm/errors-and-debugging/` | Bawat ID ng validator at ang katumbas na solusyon, kasama ang pagbasa sa log ng laro kapag nagko-compile ang script ngunit pumapalya sa laro. |
| `/wasm/examples/` at `/wasm/examples/ports/` | Mga halimbawang nagpapakita ng mga pattern, kabilang ang mga script na inilipat mula sa UdonSharp tungo sa WASM. |

Kung kayang kumuha ng pahina sa web ang tool (Claude na may WebFetch, Gemini na may grounding o ChatGPT na may browsing), ipakuha rito ang nilalaman ng mga URL na ito upang may reperensiya itong magagamit nang hindi na kailangang umasa sa training data.

## Mga tagubilin ayon sa tool [#tool-specific-notes]

### Claude [#claude]

Mainam na ilagay ang buong bloke ng mga patakaran sa mga tagubilin ng project at idagdag ang mga URL sa seksiyong "Mga reperensiya" sa loob ng bloke. I-enable ang WebFetch at ipabasa kay Claude ang pahina ng mga binding bago ito sumagot sa mga tanong tungkol sa API.

Madalas gumawa si Claude ng mga XML doc comment na ilang talata ang haba, kaya itakdang isang linya lamang ang bawat comment at huwag gumamit ng docstring o blokeng `<summary>`. Karaniwan nang nasusundan ni Claude ang mga pattern ng `BufferWriter` at `BufferReader` matapos makakita ng isang halimbawa.

### Gemini [#gemini]

Gumagana sa Gem ang bloke ng mga patakaran. Gayunman, mas mabilis bumalik si Gemini sa paggamit ng `System.Net.Http` kaysa kay Claude, kaya ibalik ang mga reperensiya sa context matapos ang bawat ilang palitan ng mensahe. Maaasahan bilang batayan ang URL ng pampublikong dokumentasyon.

Makabubuting suriin agad ang mga tawag dahil kung minsan, napagpapalit ni Gemini ang mga class na `Player` ng CVR at `VRCPlayerApi` ng VRChat, pati ang mga method ng mga ito.

### ChatGPT (GPT-4o / o1 / o3 / 4.5) [#chatgpt-gpt-4o--o1--o3--45]

Ilagay ang bloke ng mga patakaran sa Custom Instructions o sa isang Project. Mahusay magbalangkas ng talahanayan ng mga tag ng mensahe ang mga reasoning model (o1, o3), kaya ipatukoy muna sa mga model ang eksaktong wire format bago magpasulat ng code. Sapat ang 4o para sa mga script na nasa iisang file, samantalang mas mainam na maglaan muna ng yugto ng pagpaplano kapag mas mahaba ang disenyo at may ilang behaviour.

### Ollama at mga lokal na model [#ollama--local-models]

Ilagay ang bloke ng mga patakaran sa `SYSTEM` ng Modelfile at panatilihin itong maikli dahil mas mabilis mawalan ng context ang mga lokal na model. Kapag mas komplikado na sa payak na script ang kailangang gawin, iwasan ang mga model na wala pang humigit-kumulang 8 bilyong parameter.

Sa mas malaking proyekto, hatiin sa magkakahiwalay na yugto ang pagpaplano sa saklaw ng API, pagsulat ng code at pagsusuri sa resulta. Mas maliit na context window ang kailangan sa bawat yugto kaysa kapag sabay-sabay ipinagawa ang tatlo.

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

Natutukoy ang karamihan sa mga inimbentong API kapag inilista muna ng model ang mga binding at naghintay ito ng kumpirmasyon bago magsulat.

## Mga karaniwang pagkakamali ng mga AI assistant [#common-pitfalls-ai-assistants-fall-into]

Ang pinakakaraniwang pagkakamaling walang inilalabas na error ay ang kawalan ng `[ExternallyVisible]` sa method na target ng Button. Mukhang tama ang code at nagko-compile at naa-upload pa ito, ngunit walang nangyayari kapag nag-click sa button. Sa code na ginawa ng AI, hanapin ang bawat target ng `Button.onClick` at tiyaking may ganoong attribute ang bawat isa.

Sa mga script ng world lamang may binding ang `UnityEngine.Input.GetKey(...)`. Para sa mga prop at avatar, gamitin ang `CVR.CVRInput.GetButtonDown(CVRButton.X)` o basahin ang mga axis na `CVRInput.Movement` at `Look`.

Hindi magagamit ang `System.IO.File`, `StreamReader` at `Path.Combine`, kaya ginagamit ang `WasmScripting.FileStorage` upang mapanatili ang data sa pagitan ng mga session. May mga AI na nag-iimbento ng helper na `FileStorage.WriteAllText` kahit `WriteFile(name, Span<byte>)` at ang overload na may `offset` lamang ang magagamit. Wala rin sa binder ang `HttpClient` at `UnityWebRequest`. May HTTP ang CVR na magagamit kapag may pahintulot sa world, gaya ng nakasaad sa `/wasm/world-permissions/`.

Walang pakinabang ang paggamit ng `async Task` sa maraming bahagi ng script dahil iisa ang thread ng guest. Gumagana ang `async/await`, ngunit walang sabayang pagpapatakbo ng mga gawain at hindi maaaring gumamit ng mga worker thread. May binding ang `UnityEngine.Object.Find` at `GameObject.Find` sa runtime, ngunit mabagal ang mga tawag na ito at hindi inirerekomenda ang paggamit sa mga ito. Mas maayos ang resulta kapag sa Inspector itinatakda ang mga reference.

Nakagagawa ang mga AI tool na sinanay gamit ang UdonSharp ng VRChat ng mga tawag at attribute gaya ng `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` at `SendCustomNetworkEvent`, na pawang hindi magagamit dito. Nasa [Pagtutugma ng UdonSharp at CVR WASM](/wasm/udonsharp-mapping/) ang reperensiya sa paglilipat ng script. Wala rin sa WASM ang `override void Interact()`, ang event ng VRChat para sa interaksiyon, kaya iugnay ang `CVRInteractable` sa method sa pamamagitan ng UnityEvent at `[ExternallyVisible]`.

Ipinagpapalagay din ng mga assistant na pinananatili ng `[WasmSerialized]` ang runtime state sa pagitan ng mga tawag sa method, kahit para lamang ito sa pag-save at pag-load. Sa mga ordinaryong field inilalagay ang runtime state.

## Talaan ng mga dapat suriin bago ilabas ang script [#verification-checklist-before-you-ship]

1. Tiyaking `public partial` ang class at nagmamana ito sa `WasmScripting.WasmBehaviour`.
2. Tiyaking `public` at may `[ExternallyVisible]` ang bawat method na target ng persistent listener ng UnityEvent, at eksaktong tugma sa mga pangalan sa script ang mga target na nakatakda sa Inspector.
3. Suriing walang import ng `System.IO`, `System.Net` o `System.Reflection.Emit` at walang mabibigat na pattern na gumagamit ng `System.Threading.Tasks`.
4. Hanapin sa `/wasm/api/cvr-bindings/` o `/wasm/api/unity-surface/` ang katumbas na entry ng bawat tawag sa Unity o CVR API. Para sa mabilisang pagsusuri, ibigay sa AI ang script at ang mga pahina ng binding bilang context, at ipatukoy ang anumang tawag na wala itong mahanap na batayan sa mga pahina.
5. Tiyaking gumagamit ng `BufferWriter` at `BufferReader` ang code para sa networking at sinusuri nito sa pagtanggap ng mensahe kung tugma ang `sender` sa inaasahang pinagmulan, gaya ng manlalarong may awtoridad dahil siya ang may pinakamababang network ID, ang nag-spawn ng prop o ang ID ng target.
6. Ilagay ang `[WasmSerialized]` sa mga field lamang na kailangang mapanatili ang value sa pag-save at pag-load. Laktawan ang mga counter at mga array na selected[].
7. Tiyaking walang naka-hardcode na secret. Gaya sa Lua ang modelo ng banta dahil ipinapadala ang bawat byte ng script sa bawat client.

## Ano ang dapat gawin kapag hindi makausad ang AI? [#what-to-do-when-the-ai-is-stuck]

Ipakita sa AI ang mga stub ng CCK na tinutukoy sa bawat pahina ng binding, gaya ng `CVR.Player`, dahil naroon ang mga aktuwal na signature ng mga method. Kung kulang pa rin iyon, humingi ng maliit na programang pansubok na gumagamit lamang ng dalawa o tatlong binding na kailangang suriin, saka ito i-upload. Mas mabilis matukoy ang problema kapag mas maliit ang script.

Kapag may problema sa dispatch, i-paste at ipabasa sa AI ang mga linya ng `[RewireUnityEvents]` mula sa log ng build. Karaniwang makikita roon ang palatandaan ng problema kapag nagha-highlight ang button sa pagtapat ng pointer ngunit walang tina-trigger sa pagpindot.

Kung nagko-compile ang script ngunit pumapalya sa laro, ibigay sa AI ang `Player.log` ng laro. Nakasaad sa [seksiyon para sa mga AI assistant sa Mga Error sa Pag-compile at Pag-debug](/wasm/errors-and-debugging/#for-ai-assistants) ang mga hakbang, ang lokasyon ng log at ang mga linyang dapat hanapin.

Kung hindi pa rin makausad ang isang tool, subukan ang iba. Magkakaiba ang mga detalyeng madalas hindi napapansin ng Claude, Gemini at ChatGPT, kaya madalas na nakatutulong ang pagsusuri ng ibang tool.

## Mga kaugnay na pahina [#see-also]

Nasa [Mabilisang pagsisimula](/wasm/quickstart/) ang mga hakbang sa pagsulat ng script nang mano-mano, habang saklaw ng [Pagsulat ng WASM Script](/wasm/authoring/) ang buong lifecycle. Detalyado ang gamit ng `[ExternallyVisible]` sa [Pag-redirect ng mga Event ng Unity](/wasm/unity-events-rewiring/), at tinatalakay sa [Mga Pahintulot at Pagkontrol ng Access](/wasm/permissions/) ang pagkakahati sa mga linker at ang mga pagsusuri sa may-ari at saklaw. Makakatulong ang [Pagtutugma ng UdonSharp at CVR WASM](/wasm/udonsharp-mapping/) sa mga AI at sa mga creator na galing sa VRChat, at may mga pattern sa [Mga Halimbawa](/wasm/examples/) na maaaring pag-aralan ng AI.
