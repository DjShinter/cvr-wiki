---
title: "Paggawa ng Script sa Tulong ng AI"
description: "Paano gamitin ang Claude, Gemini, ChatGPT o lokal na Ollama model para gumawa ng mga CVR WASM script na nagko-compile at tumatakbo, kasama ang mga patakaran ng sandbox, system prompt na puwedeng i-paste at checklist para sa resulta."
tags: [wasm, ai, authoring]
sourceHash: "f7555d36c612"
---

Puwedeng gumawa ng mga CVR WASM script ang mga AI assistant kung ipapaliwanag mo muna kung ano ang pinapayagan ng sandbox. Ibigay mo sa assistant ang system prompt sa ibaba at ang tala ng API na partikular sa CVR. Pagkatapos, suriin ang ginawa nito gamit ang checklist malapit sa dulo ng page. Karaniwang sablay ang mga script na gawa ng AI kapag kulang ang `[ExternallyVisible]`, nadadala nito ang nakasanayan sa VRChat, o gumagamit ito ng mga tawag na para lang sa world sa prop o avatar script.

Kino-compile ng NativeAOT ang C# ng mga CVR WASM script bilang `.wasm` module na tumatakbo sa [Wasmtime](https://wasmtime.dev) sa loob ng CVR client. Maliit at malinaw ang saklaw ng API na ibinibigay ng host. Madalas ipagpalagay ng AI assistant na available ang buong .NET BCL. Kaya nakakagawa ito ng code na nagko-compile sa ordinaryong C# project pero bumabagsak sa validator ng CCK build o tahimik na walang ginagawa sa runtime.

## Ibigay sa assistant ang raw Markdown

Madalas buod lang ng na-render na page ang ibinabalik ng mga tool na kumukuha ng web page, at nawawala ang mga code block. Ibigay mo ang mga kopyang Markdown. Idagdag ang `.md` sa address ng anumang page (halimbawa, https://cvr.wiki/wasm/api/cvr-input.md). Para sa buong mga seksiyon, ibigay ang https://cvr.wiki/wasm/llms-full.txt at https://cvr.wiki/wasm/api/llms-full.txt. Nasa https://cvr.wiki/llms.txt ang index ng mga page. Kung prop script ang ginagawa mo, ang [Gabay sa Pag-script ng Prop](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md) ang pinakamaikling reperensiyang may tamang detalye. Nandoon kung saan gumagana ang bawat miyembro ng Physics, Camera, Input at mga CVR API, pati isang gumaganang pattern para sa raycast.

## Mga kailangang maintindihan ng AI bago sumulat ng code

I-paste ito bilang system prompt. Ilagay ito sa project instructions ng Claude, sa context ng Gem sa Gemini, sa Custom Instructions ng ChatGPT, o sa `SYSTEM` ng Ollama Modelfile.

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

## Saklaw ng mga binding na partikular sa CVR (snapshot)

> Para sa CCK 4.0.3-Preview.2-WASM (WASM module 0.0.86) ang snapshot na ito, kaya suriin mo ulit tuwing may bagong CCK. Nasa [Saklaw ng mga Binding](/wasm/api/bindings-surface/) ang para sa Unity, na may marka ang mga type na para lang sa world.

Karamihan ng API ay galing sa Unity. Gumagana ang Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D at iba pa ayon sa dokumentasyon ng Unity. Walang epekto sa mga prop at avatar ang mga miyembrong para lang sa world. Idinagdag ng CVR ang mga class sa ibaba kaya wala ang mga ito sa dokumentasyon ng Unity. Para sa iba, ituro mo ang AI sa dokumentasyon ng Unity.

Makikita mo sa bawat table kung anong miyembro ang available, ano ang tinatanggap nito at ano ang ibinabalik nito. Nasa kani-kaniyang page ng API ang buong paliwanag. Ibigay mo muna ang mga link na iyon sa AI bago ito gumawa ng mas komplikadong script.

### Namespace na `WasmScripting` para sa base behaviour at mga serbisyo sa runtime

Ang `WasmBehaviour` ang base class na ine-extend ng mga script mo.

| Miyembro | Signature | Detalye |
|---|---|---|
| `[ExternallyVisible]` (attribute sa mga method) | wala | Kailangan sa bawat public na method na tina-target ng persistent Unity event o ng `TriggerScriptEvent`. Kapag wala ito, walang mangyayari sa tawag. |
| `[WasmSerialized]` (attribute sa mga field) | wala | Pinapanatili ang field kapag nag-save at nag-load ka. Sa ordinaryong field mo ilagay ang runtime state sa pagitan ng mga callback. |

Sa `Networking` dumadaan ang mga mensahe sa pagitan ng mga client na nagpapatakbo ng parehong content. Available ito sa mga world, prop at avatar. Gumagana rin ito sa mga avatar script dahil walang pagsusuri ng access sa alinman sa mga tawag nito.

| Miyembro | Signature |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (event na puwedeng i-assign) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (placeholder sa kasalukuyang build ng laro na walang ibinabalik na totoong manlalaro, kaya gamitin ang [pattern na gumagamit ng pinakamababang network ID](/wasm/networking/#authority-patterns)) |
| `Ping` | property na `int` |
| `GetServerStartTime` | `() → long` (Unix timestamp sa ms) |
| `GetServerUptime` | `() → long` (ms) |
| `SendType` | enum na may `Unreliable`, `UnreliableSequenced`, `Reliable` (parehong ipinapadala bilang unreliable ang unang dalawa) |

Ginagamit ang `BufferWriter` (class na `IDisposable`) para i-pack ang mga byte ng mensahe at ang `BufferReader` (isang `ref struct`) para i-unpack ang mga ito. Nasa [BufferReader at BufferWriter](/wasm/api/buffer-reader-writer/) ang buong reperensiya.

| Miyembro | Signature |
|---|---|
| Constructor ng `BufferWriter` | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`, `(T? value)`, `(ReadOnlySpan<T> value)`, `(T[] value)` na may constraint na `T : unmanaged` |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`, `(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| Constructor ng `BufferReader` | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`, `(out T? value)`, `(out ReadOnlySpan<T> value)`, `(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`, `(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

Ang `FileStorage` ay API na para lang sa world at parang key-value store ang gamit. Kailangan nito ng pahintulot mula sa `WorldPermissions.FileStorageApiAllowed`. Nasa `ChilloutVR/WorldData/<worldId>/LocalStorage/` ang mga file, sa loob ng lokal na folder ng application data. Sa kasalukuyang build ng laro, kailangan mo rin ng `FileStorageReadRawFiles` para makagawa ng file. Nagti-throw ng exception ang `ReadFile` kapag walang file na may ganoong pangalan. Kapag higit sa 0 ang offset sa `WriteFile`, idinadagdag ang data sa dulo ng buong file. Tingnan ang [Storage ng File](/wasm/file-storage/) para sa mga detalye.

| Miyembro | Signature |
|---|---|
| `ReadFile` | `(string fileName) → CVRFile` / `(string fileName, int offset, int length) → CVRFile` |
| `WriteFile` | `(string fileName, Span<byte> bytes) → void` / `(string fileName, Span<byte> bytes, int offset) → void` |
| `DeleteFile` | `(string fileName) → void` |
| `RenameFile` | `(string oldFileName, string newFileName) → void` |
| `FileExists` | `(string fileName) → bool` |
| `GetFiles` | `() → string[]` |
| `GetFileSize` | `(string fileName) → int` |
| `GetTotalSize` / `GetTotalCapacity` | `() → long` / `() → long` |

Humihingi ang `WorldPermissions` ng pahintulot sa user sa runtime.

| Miyembro | Signature |
|---|---|
| `CurrentPermissions` | static na `WorldPermissions` (mga pahintulot na ibinigay sa kasalukuyan) |
| `Request` | `static (WorldPermissions permissions) → void` (isang beses bawat session) |
| Mga field na `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (4 MB ang default) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

Sinasabi ng `WasmUtils` sa script kung saang context ito tumatakbo. Nasa `/wasm/permissions/` ang ibig sabihin ng bawat context.

| Miyembro | Signature |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, itinatakda sa build ng define na `CVR_SCRIPTING_CONTEXT_*` at walang tawag sa host) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / GameInternal / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (`Any` sa world, `Self` sa kopya ng nag-spawn ng prop at `Other` sa ibang kopya, `None` sa avatar sa kasalukuyang build ng laro) |

### Namespace na `CVR` para sa mga binding ng laro

Ang `LocalPlayer` (static) ang tumutukoy sa manlalarong nagpapatakbo ng client na ito. Available ito sa world at prop. Sa avatar, gumagana lang ang mga miyembrong walang pagsusuri ng access. Ito ang `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` at mga getter ng `CharacterController`.

| Miyembro | Signature |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (dapat nasa loob ng content mo ang camera) |
| `Respawn` | `() → void` |

Ang `LocalPlayer.CharacterController` (static) ang namamahala sa galaw at physics ng lokal na manlalaro. May mga 140 itong miyembro na nakalista lahat sa [LocalPlayer.CharacterController](/wasm/api/character-controller/).

| Miyembro | Signature |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)` at isang overload na walang rotation |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | tingnan ang page |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| Pagkuha at pagtatakda ng settings para sa paglakad, paglipad, paglangoy, pagtalon, gravity at ground | `GetMaxWalkSpeed()`, `SetJumpImpulse(float)`, `SetOverrideGravity(...)`, ... |

Ang `Player` ay handle sa isang remote na manlalaro o sa lokal na manlalaro.

| Miyembro | Signature |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string` (kailangan ng `AccessUserIdentity`) |
| `GetUsername` | `() → string` (walang kailangang pahintulot) |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (nagti-throw ng `NotImplementedException` sa build na ito) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

Mga handle sa content ng user ang `Avatar`, `Prop` at `Portal`. Sinusunod ng mga pangalan ng miyembro nila ang convention na `Get*()`.

| Miyembro | Avatar | Prop | Portal |
|---|---|---|---|
| `GetAllAvatars` / `GetAllProps` (static) | `() → Avatar[]` | `() → Prop[]` | n/a |
| `GetCurrentAvatar` / `GetCurrentProp` (static) | `() → Avatar` | `() → Prop` | n/a |
| `GetWearer` / `GetSpawner` | `() → Player` | `() → Player` | property na `Spawner → Player` |
| `GetName` / `GetContentId` | parehong `() → string` | parehong `() → string` | n/a |
| `GetRootObject` / `GetRootTransform` | `() → GameObject` / `() → Transform` | pareho | mga property na `RootObject` / `RootTransform` |
| `GetPosition` / `SetPosition` | n/a | n/a | `() → Vector3` / `(Vector3) → void` |
| `GetRotation` / `SetRotation` | n/a | n/a | `() → Quaternion` / `(Quaternion) → void` |
| `IsAnchored` | n/a | n/a | `() → bool` |
| `Destroy` | n/a | `() → void` | n/a |
| `SetCollisionExcludeLayers` | `(LayerMask) → void` | `(LayerMask) → void` | n/a |
| `GetCollisionExcludeLayers` / `ResetCollisionExcludeLayers` | pareho | pareho | n/a |

Ang `AvatarPoint` ay posisyon ng viewpoint o voice point ng manlalaro. Child ng bone sa ulo ng avatar ang viewpoint, kaya sumusunod ang direksiyon ng harap nito sa bone at puwedeng maiba sa direksiyon ng camera. Gamitin mo ang `Camera.main` para sa tutok ng crosshair. Nasa [seksiyong AvatarPoint ng Mga Host Function ng CVR](api/cvr-bindings.md#avatarpoint) ang mga detalye.

| Miyembro | Signature |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

Ang `World` ang handle sa kasalukuyang world at para lang ito sa world. Nagti-throw ng `NotImplementedException` ang bawat miyembro sa kasalukuyang build ng laro. I-catch mo ang exception kung kailangan mong gamitin ito.

| Miyembro | Signature |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | property na `string` |

Static ang `WorldSettings` at para lang ito sa world.

| Miyembro | Signature |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

Ang `CVRInput` (static) ang nagbibigay ng input ng manlalaro sa bawat uri ng content. Nakakarating lang sa laro ang mga override ng `Set*` mula sa world VM sa loob ng `OnInputReady`. Tingnan ang [CVRInput](/wasm/api/cvr-input/).

| Miyembro | Signature |
|---|---|
| `GetButtonDown` / `WasButtonDown` / `WasPressedThisFrame` / `WasReleasedThisFrame` | `(CVRButton) → bool` |
| `Movement` / `LastMovement` / `MovementDelta` | `static Vector3` |
| `Look` / `LastLook` / `LookDelta` | `static Vector2` |
| `InteractRight` / `InteractLeft` / `GripRight` / `GripLeft` (pati ang mga variant na `Last*` / `*Delta`) | `static float` |
| `SetButton` | `(CVRButton, bool state) → void` |
| `SetAllButtons` | `(CVRButton buttons) → void` |
| `SetMovement` / `SetLook` | `(Vector3) → void` / `(Vector2) → void` |
| `SetInteractRight/Left` / `SetGripRight/Left` | `(float) → void` bawat isa |
| Enum na `CVRButton` (mga flag, `ulong`) | `Jump`, `Sprint`, `InteractRight`, `InteractLeft`, `GripRight`, `GripLeft` |

Nasa CCK pa rin bilang mga stub ang `CVRCamera`, `CVRPlayerCamera` at `CVRPortableCamera`. Walang binding ang alinman sa mga miyembro nila sa bersiyong ito ng CCK at sa build na ito ng laro, kaya huwag mo silang gamitin. May dagdag na detalye sa [CVRCamera](/wasm/api/cvr-camera/).

### `WasmScripting.ProxyExtensions`

| Miyembro | Signature |
|---|---|
| `IsDestroyed` (extension ng `object`) | `() → bool` (nagbabalik ng true kapag tumutukoy sa na-destroy nang asset ang proxy ng `UnityEngine.Object`) |

Ito ang buong saklaw ng mga binding na partikular sa CVR. Ang ibang tawag na isinusulat ng AI ay maaaring galing sa karaniwang UnityEngine o sa karaniwang `WasmScripting` na nakalista sa itaas. Kapag walang ganoong API, dapat sabihin ng AI na wala ito at huwag gumawa ng sariling tawag.

## Mga URL na ibibigay sa AI para mabasa nito

Sulit isama ang mga page na ito sa context ng AI.

| Page | Makukuha ng AI rito |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | Lahat ng host function sa import module na `CVR`, nakaayos ayon sa kategorya. |
| `/wasm/api/unity-surface/` | Ang humigit-kumulang 280 binding ng Unity API na available sa script. |
| `/wasm/api/not-exposed/` | Mga hindi pinapayagan ng sandbox. Dito pa lang, makikita mo na kung bakit hindi gumagana ang mga tawag gaya ng `File.WriteAllText`. |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`, `[ExternallyVisible]`, etc. |
| `/wasm/events/` | Eksaktong mga pangalan at signature ng event mula sa enum na `ScriptEvent`. |
| `/wasm/permissions/` | Paghahati sa mga linker at mga pagsusuri sa may-ari at saklaw. |
| `/wasm/world-permissions/` | `FileStorageApiAllowed`, `AccessUserIdentity`, etc. |
| `/wasm/unity-events-rewiring/` | Buong paliwanag sa `[ExternallyVisible]` at kung ano ang mangyayari kapag wala ito. |
| `/wasm/serialization/` | Paano gumagana ang `[WasmSerialized]` at kung aling state ang pang-runtime o pinapanatili sa pagitan ng mga session. |
| `/wasm/networking/` | Mga overload ng `Networking.SendMessage`, mga pattern ng `BufferWriter` at `BufferReader`, at mga uri ng pagpapadala. |
| `/wasm/api/buffer-reader-writer/` | Eksaktong syntax ng pag-pack at pag-unpack. Madalas mag-imbento ng overload ang mga AI tool. |
| `/wasm/errors-and-debugging/` | Bawat ID ng validator at ang pag-aayos nito, pati kung paano basahin ang log ng laro kapag nagko-compile ang script pero pumapalya. |
| `/wasm/examples/` at `/wasm/examples/ports/` | Mga gumaganang pattern, kasama ang pag-convert mula UdonSharp papuntang WASM. |

Kung nakakabasa ng web page ang tool mo (Claude na may WebFetch, Gemini na may grounding, o ChatGPT na may browsing), ipabasa mo ang mga URL na ito para may pagbabatayan ito bukod sa training data.

## Mga tip para sa bawat tool

### Claude

Puwede mong ilagay sa project instructions ang block ng mga patakaran. Idagdag ang mga URL sa seksiyong "References" sa loob ng parehong block. I-enable ang WebFetch at ipabasa kay Claude ang page ng mga binding bago ito sumagot sa mga tanong tungkol sa API.

Madalas gumawa si Claude ng ilang talatang XML doc comment. Sabihin mong isang linya lang bawat comment at huwag nang maglagay ng docstring o block na `<summary>`. Kapag nakakita na ito ng isang halimbawa ng `BufferWriter` at `BufferReader`, kadalasan ay tama na ang paggamit nito sa pattern.

### Gemini

Gumagana ang Gem na may block ng mga patakaran, pero mas mabilis bumalik si Gemini sa paggamit ng `System.Net.Http` kaysa kay Claude. Ibalik sa context ang mga reperensiya kada ilang palitan ng mensahe. Maaasahan ang grounding mula sa URL ng pampublikong dokumentasyon.

Minsan napagpapalit ni Gemini ang class na `Player` ng CVR at ang `VRCPlayerApi` ng VRChat, pati ang mga method nila. Suriin mo agad kung tama ang ginagamit nito.

### ChatGPT (GPT-4o / o1 / o3 / 4.5)

Ilagay ang block ng mga patakaran sa Custom Instructions o sa isang Project. Magaling magplano ng table ng mga message tag ang mga reasoning model (o1, o3), kaya ipaliwanag muna sa mga ito ang wire format bago sila magsulat ng code. Sapat ang 4o para sa script na nasa isang file. Para sa mas mahahabang disenyo na may ilang behaviour, mas maayos kung magpaplano muna.

### Ollama / local models

Ilagay ang block ng mga patakaran sa `SYSTEM` ng Modelfile. Paikliin mo ito dahil mas mabilis mawalan ng context ang mga lokal na model. Kung may konting komplikasyon ang script, iwasan ang mga model na mas mababa sa humigit-kumulang 8B parameter.

Para sa mas malaking trabaho, hatiin ito sa ilang yugto. Iplano muna kung aling mga API ang gagamitin, saka ipasulat ang code at ipasuri ang resulta. Mas maliit na context window ang kailangan sa bawat yugto kaysa sa sabay-sabay na pagpapagawa ng tatlo.

## Template ng prompt na ipapadala mo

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

Para mahuli ang karamihan ng mga inimbentong API, ipalista muna sa model ang mga binding at pahintayin ito sa kumpirmasyon mo bago magsulat.

## Mga karaniwang sablay ng AI assistant

Ang pinakakaraniwang sablay na walang error ay ang kulang na `[ExternallyVisible]` sa method na tina-target ng Button. Mukhang tama ang code, nagko-compile at naa-upload, pero walang nangyayari sa mga click. Hanapin mo sa output ng AI ang bawat target ng `Button.onClick` at tiyaking may attribute ang bawat isa.

May binding ang `UnityEngine.Input.GetKey(...)` para lang sa world script. Sa prop at avatar, gamitin ang `CVR.CVRInput.GetButtonDown(CVRButton.X)` o basahin ang mga axis na `CVRInput.Movement` at `Look`.

Walang `System.IO.File`, `StreamReader` o `Path.Combine`. Gamitin ang `WasmScripting.FileStorage` para mapanatili ang data sa pagitan ng mga session. May mga AI na nag-iimbento ng helper na `FileStorage.WriteAllText`. Ang available ay `WriteFile(name, Span<byte>)` at ang overload na may `offset`. Wala rin sa binder ang `HttpClient` at `UnityWebRequest`. May HTTP ang CVR na nangangailangan ng pahintulot sa world, gaya ng nakasaad sa `/wasm/world-permissions/`.

Walang pakinabang ang paglalagay ng `async Task` kung saan-saan dahil iisa lang ang thread ng guest. Gumagana ang `async/await` pero hindi nito napapatakbo nang sabay ang mga gawain, at walang worker thread. May binding sa runtime ang `UnityEngine.Object.Find` at `GameObject.Find`, pero mabagal ang mga ito. Mas maayos kung sa Inspector mo ikokonekta ang mga reference.

Ang mga AI tool na na-train sa UdonSharp ng VRChat ay gumagawa ng mga tawag at attribute gaya ng `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` at `SendCustomNetworkEvent`. Walang magagamit sa mga iyon dito. Gamitin ang [Pagtutumbas mula sa UdonSharp](/wasm/udonsharp-mapping/) bilang reperensiya sa pag-convert. Wala rin sa WASM ang `override void Interact()`, ang event ng VRChat para sa interaksiyon. Ikonekta ang `CVRInteractable` sa method gamit ang UnityEvent at `[ExternallyVisible]`.

Ipinagpapalagay din ng mga assistant na pinapanatili ng `[WasmSerialized]` ang runtime state sa pagitan ng mga tawag sa method. Para lang ito sa pag-save at pag-load. Ilagay mo ang runtime state sa ordinaryong mga field.

## Checklist bago mo ilabas ang script

1. Ang class ay `public partial` at ine-extend nito ang `WasmScripting.WasmBehaviour`.
2. Bawat method na tina-target ng persistent listener ng UnityEvent ay `public` at may `[ExternallyVisible]`. Eksaktong tugma sa mga pangalan sa script ang mga pagkakakonekta sa Inspector.
3. Walang import ng `System.IO`, `System.Net` o `System.Reflection.Emit`, at walang mabibigat na pattern na gumagamit ng `System.Threading.Tasks`.
4. May katumbas na entry sa `/wasm/api/cvr-bindings/` o `/wasm/api/unity-surface/` ang bawat tawag sa Unity o CVR API. Para mabilis makapagsuri, ibigay mo sa AI ang script at isama ang mga page ng binding sa context. Ipamarka ang anumang tawag na wala itong mahanap na basehan.
5. Gumagamit ang networked code ng `BufferWriter` at `BufferReader`. Kapag may natanggap na mensahe, tinitingnan nito kung ang `sender` ang inaasahang source, gaya ng manlalarong may pinakamababang network ID na nagsisilbing authority, ang nag-spawn ng prop o ang target ID.
6. Ilagay lang ang `[WasmSerialized]` sa mga field na kailangang mapanatili ang value pagkatapos mag-save at mag-load. Laktawan ito sa mga counter o array na selected[].
7. Walang naka-hardcode na secret. Pareho sa Lua ang threat model. Ipinapadala ang bawat byte ng script mo sa bawat client.

## Ano ang gagawin kapag natigil ang AI

Ipakita sa AI ang mga CCK stub na binabanggit sa bawat page ng binding, gaya ng `CVR.Player`. Nandoon ang totoong signature ng mga method. Kung kulang pa rin iyon, humingi ka ng maliit na test program na gumagamit lang ng dalawa o tatlong binding na pinagdududahan mo, tapos i-upload iyon. Mas mabilis mahanap ang problema kapag mas maliit ang script.

Para sa problema sa dispatch, i-paste ang mga linya ng `[RewireUnityEvents]` sa log ng build at ipabasa sa AI. Karaniwang makikita roon ang button na nagha-highlight kapag tinapatan ng pointer pero walang tina-trigger kapag pinindot.

Kung nagko-compile ang script pero pumapalya sa laro, ibigay mo sa AI ang `Player.log` ng laro. Nasa [seksiyon para sa mga AI assistant sa Mga Error ng Compiler at Pag-debug](/wasm/errors-and-debugging/#for-ai-assistants) ang mga hakbang, kung saan makikita ang log at kung anong mga linya ang hahanapin.

Kung natigil pa rin ang tool, subukan mo ang iba. Iba-iba ang karaniwang sablay ng Claude, Gemini at ChatGPT, kaya madalas nakakatulong ang pangalawang opinyon.

## Mga kaugnay na page

Nasa [Mabilis na Pagsisimula](/wasm/quickstart/) kung paano gumawa ng script nang mano-mano. Saklaw ng [Paggawa ng Script](/wasm/authoring/) ang buong lifecycle. Ipinaliliwanag ng [Pag-rewire ng mga Unity Event](/wasm/unity-events-rewiring/) ang buong gamit ng `[ExternallyVisible]`. Nasa [Mga Pahintulot](/wasm/permissions/) ang paghahati sa mga linker at ang mga pagsusuri sa may-ari at saklaw. Makakatulong ang [Pagtutumbas mula sa UdonSharp](/wasm/udonsharp-mapping/) sa AI at sa mga galing sa VRChat. May mga pattern sa [Mga Halimbawa](/wasm/examples/) na puwedeng pag-aralan ng AI.
