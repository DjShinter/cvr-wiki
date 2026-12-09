---
title: "Scriptontwikkeling met AI"
description: "Sandboxregels, een systeemprompt en een controlelijst om met Claude, Gemini, ChatGPT of een lokaal Ollama-model WASM-scripts te schrijven die compileren en in ChilloutVR werken."
tags: [wasm, ai, authoring]
sourceHash: "74bbd85c48e0"
---

AI-assistenten kunnen WASM-scripts voor ChilloutVR schrijven, mits vooraf duidelijk is wat de sandbox toestaat. Geef de assistent daarom de systeemprompt en het overzicht van de CVR-specifieke API hieronder en loop het resultaat daarna na met de controlelijst aan het einde van de pagina. De meeste problemen ontstaan doordat `[ExternallyVisible]` ontbreekt, de assistent uitgaat van VRChat of een prop- of avatarscript aanroepen bevat die alleen in werelden werken.

NativeAOT compileert de C#-code van een WASM-script voor ChilloutVR tot een `.wasm`-module die in de CVR-client onder [Wasmtime](https://wasmtime.dev) draait. De host biedt een kleine, duidelijk afgebakende API, maar AI-assistenten gaan er vaak van uit dat de volledige .NET-basisbibliotheek beschikbaar is. Daardoor kunnen ze code schrijven die in een gewoon C#-project compileert, maar die de validator tijdens de CCK-build afkeurt of die bij het uitvoeren zonder foutmelding niets doet.

## Markdown-bronnen voor de assistent [#give-the-assistant-the-raw-pages]

Hulpmiddelen die webpagina’s ophalen, geven vaak een samenvatting van de weergegeven pagina en laten daarbij codeblokken weg. Geef de assistent daarom de Markdown-versies. Voeg `.md` toe aan het adres van een pagina (bijvoorbeeld https://cvr.wiki/wasm/api/cvr-input.md) of gebruik https://cvr.wiki/wasm/llms-full.txt en https://cvr.wiki/wasm/api/llms-full.txt voor volledige rubrieken en https://cvr.wiki/llms.txt voor het paginaoverzicht. Geef de assistent voor een propscript de [Handleiding voor propscripts](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md). Die geeft de benodigde informatie het beknoptst, vermeldt per API-element wat beschikbaar is voor Physics, Camera, Input en de CVR-API’s en bevat een werkend raycastvoorbeeld.

## Systeemprompt met randvoorwaarden [#what-the-ai-must-understand-before-it-writes-a-line]

Neem de tekst hieronder op in de systeemprompt. Gebruik daarvoor de projectinstructies in Claude, de context van een Gem in Gemini, de aangepaste instructies in ChatGPT of `SYSTEM` in een Ollama-Modelfile.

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

## Overzicht van CVR-specifieke bindings [#cvr-specific-binding-surface-snapshot]

> Dit overzicht hoort bij CCK 4.0.3-Preview.2-WASM (WASM-module 0.0.86). Controleer het opnieuw bij elke nieuwe CCK-versie. De pagina [Beschikbare bindings](/wasm/api/bindings-surface/) bevat de bindings voor Unity en markeert de typen die alleen in werelden werken.

Het grootste deel van de API komt uit Unity. Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D en de overige Unity-typen werken zoals in de Unity-documentatie staat. Aanroepen die alleen in werelden werken, doen in props en avatars echter niets. De onderstaande klassen zijn toevoegingen van CVR en staan daarom niet in de Unity-documentatie. Laat de assistent voor de rest van de API de Unity-documentatie volgen.

De tabellen geven per API-element de naam, de argumenten en de retourwaarde. Geef de assistent voor ingewikkeldere code eerst de bijbehorende naslagpagina’s, waar ook de werking van elk API-element wordt toegelicht.

### Basisklasse en runtimefuncties in de naamruimte `WasmScripting` [#wasmscripting-namespace-base-behaviour-and-runtime-services]

Elk script erft van de basisklasse `WasmBehaviour`.

| API-element | Signatuur | Toelichting |
|---|---|---|
| `[ExternallyVisible]` (attribuut op methoden) | geen | Vereist op elke openbare methode die als doel dient voor een opgeslagen UnityEvent-aanroep of voor `TriggerScriptEvent`. Zonder dit attribuut doet de aanroep niets. |
| `[WasmSerialized]` (attribuut op velden) | geen | Behoudt de veldwaarde bij opslaan en laden. Het attribuut dient niet om de toestand tussen callbacks te bewaren. |

`Networking` verzorgt de uitwisseling van berichten tussen clients waarop dezelfde content draait. De API is beschikbaar in werelden, props en avatars. Omdat geen van de aanroepen een toegangscontrole uitvoert, werken ze ook in avatarscripts.

| API-element | Signatuur |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (gebeurtenis waaraan een afhandelingsfunctie kan worden toegewezen) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (in de huidige build een stub die geen echte speler teruggeeft. Laat de [speler met het laagste netwerk-ID](/wasm/networking/#authority-patterns) de toestand bepalen.) |
| `Ping` | eigenschap `int` |
| `GetServerStartTime` | `() → long` (Unix-tijd in milliseconden) |
| `GetServerUptime` | `() → long` (milliseconden) |
| `SendType` | enum `Unreliable`, `UnreliableSequenced`, `Reliable` (bij de eerste twee is aflevering niet gegarandeerd) |

`BufferWriter` (een klasse die `IDisposable` implementeert) zet gegevens om in berichtbytes, terwijl `BufferReader` (een `ref struct`) de gegevens weer uit die bytes leest. De naslagpagina [BufferReader en BufferWriter](/wasm/api/buffer-reader-writer/) behandelt beide typen volledig.

| API-element | Signatuur |
|---|---|
| constructor van `BufferWriter` | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`, `(T? value)`, `(ReadOnlySpan<T> value)`, `(T[] value)` waarbij `T : unmanaged` |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`, `(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| constructor van `BufferReader` | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`, `(out T? value)`, `(out ReadOnlySpan<T> value)`, `(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`, `(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

`FileStorage` werkt ongeveer als een opslag voor sleutel-waardeparen en is alleen beschikbaar in werelden met het recht `WorldPermissions.FileStorageApiAllowed`. Het spel bewaart de bestanden in `ChilloutVR/WorldData/<worldId>/LocalStorage/` onder de lokale map voor toepassingsgegevens. In de huidige build is voor het aanmaken van bestanden ook het recht `FileStorageReadRawFiles` nodig. Een aanroep van `ReadFile` leidt tot een uitzondering als de opgegeven bestandsnaam niet bestaat, terwijl `WriteFile` bij een offset groter dan 0 de bytes aan het eind van het bestand toevoegt. De pagina [Bestandsopslag](/wasm/file-storage/) licht dit gedrag verder toe.

| API-element | Signatuur |
|---|---|
| `ReadFile` | `(string fileName) → CVRFile` / `(string fileName, int offset, int length) → CVRFile` |
| `WriteFile` | `(string fileName, Span<byte> bytes) → void` / `(string fileName, Span<byte> bytes, int offset) → void` |
| `DeleteFile` | `(string fileName) → void` |
| `RenameFile` | `(string oldFileName, string newFileName) → void` |
| `FileExists` | `(string fileName) → bool` |
| `GetFiles` | `() → string[]` |
| `GetFileSize` | `(string fileName) → int` |
| `GetTotalSize` / `GetTotalCapacity` | `() → long` / `() → long` |

Met `WorldPermissions` kan een script tijdens het uitvoeren rechten aanvragen bij de gebruiker.

| API-element | Signatuur |
|---|---|
| `CurrentPermissions` | statische `WorldPermissions` (de rechten die op dat moment zijn verleend) |
| `Request` | `static (WorldPermissions permissions) → void` (één keer per sessie) |
| Velden: `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (standaard 4 MB) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

Een script kan met `WasmUtils` opvragen in welke context het draait. De pagina `/wasm/permissions/` licht de verschillende contexten toe.

| API-element | Signatuur |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, tijdens de build vastgelegd met het definitiesymbool `CVR_SCRIPTING_CONTEXT_*`, zonder hostaanroep) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / GameInternal / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (voor werelden `Any`, voor props `Self` bij de speler die de prop heeft gespawnd en `Other` op andere clients, voor avatars in de huidige build `None`) |

### Spel-API in de naamruimte `CVR` [#cvr-namespace-game-side-surface]

De statische klasse `LocalPlayer` staat voor de speler die deze client gebruikt. In werelden en props is de klasse beschikbaar, terwijl in avatars alleen de API-elementen zonder toegangscontrole werken. Dat zijn `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` en de getters van `CharacterController`.

| API-element | Signatuur |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (de camera moet bij de content van het script horen) |
| `Respawn` | `() → void` |

De statische klasse `LocalPlayer.CharacterController` regelt de beweging en fysica van de lokale speler. De naslagpagina [LocalPlayer.CharacterController](/wasm/api/character-controller/) bevat de volledige lijst van circa 140 API-elementen.

| API-element | Signatuur |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)` plus een overload zonder rotatieparameter |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | zie de naslagpagina |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| Instellingen voor lopen, vliegen, zwemmen, springen, zwaartekracht en grondcontact uitlezen en wijzigen | `GetMaxWalkSpeed()`, `SetJumpImpulse(float)`, `SetOverrideGravity(...)`, ... |

Een `Player` verwijst naar de lokale speler of naar een andere speler.

| API-element | Signatuur |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string` (vereist `AccessUserIdentity`) |
| `GetUsername` | `() → string` (zonder toegangscontrole) |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (in deze build leiden beide aanroepen tot `NotImplementedException`) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

`Avatar`, `Prop` en `Portal` zijn referenties naar content van gebruikers. Voor de namen van hun methoden geldt de conventie `Get*()`.

| API-element | Avatar | Prop | Portal |
|---|---|---|---|
| `GetAllAvatars` / `GetAllProps` (statisch) | `() → Avatar[]` | `() → Prop[]` | n.v.t. |
| `GetCurrentAvatar` / `GetCurrentProp` (statisch) | `() → Avatar` | `() → Prop` | n.v.t. |
| `GetWearer` / `GetSpawner` | `() → Player` | `() → Player` | eigenschap `Spawner → Player` |
| `GetName` / `GetContentId` | beide `() → string` | beide `() → string` | n.v.t. |
| `GetRootObject` / `GetRootTransform` | `() → GameObject` / `() → Transform` | hetzelfde | eigenschappen `RootObject` / `RootTransform` |
| `GetPosition` / `SetPosition` | n.v.t. | n.v.t. | `() → Vector3` / `(Vector3) → void` |
| `GetRotation` / `SetRotation` | n.v.t. | n.v.t. | `() → Quaternion` / `(Quaternion) → void` |
| `IsAnchored` | n.v.t. | n.v.t. | `() → bool` |
| `Destroy` | n.v.t. | `() → void` | n.v.t. |
| `SetCollisionExcludeLayers` | `(LayerMask) → void` | `(LayerMask) → void` | n.v.t. |
| `GetCollisionExcludeLayers` / `ResetCollisionExcludeLayers` | beide | beide | n.v.t. |

`AvatarPoint` vertegenwoordigt het kijkpunt of stempunt van een speler. Het kijkpunt hangt in de hiërarchie onder de hoofdbone van de avatar, waardoor het de richting van die bone volgt en dus niet altijd precies in de richting van de camera wijst. Gebruik `Camera.main` om met het vizier te richten. Zie [AvatarPoint bij CVR-hostfuncties](api/cvr-bindings.md#avatarpoint) voor de precieze werking.

| API-element | Signatuur |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

Alleen wereldscripts kunnen `World` gebruiken als referentie naar de huidige wereld. In de huidige build leidt elke aanroep tot `NotImplementedException`. Vang die uitzondering af of laat de klasse buiten het script.

| API-element | Signatuur |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | eigenschap `string` |

De statische klasse `WorldSettings` is uitsluitend beschikbaar voor wereldscripts.

| API-element | Signatuur |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

De statische klasse `CVRInput` maakt spelersinvoer beschikbaar voor elk contenttype. Het spel neemt wijzigingen via `Set*` alleen over als de VM van de wereld die doorgeeft tijdens `OnInputReady`. De naslagpagina [CVRInput](/wasm/api/cvr-input/) beschrijft deze API.

| API-element | Signatuur |
|---|---|
| `GetButtonDown` / `WasButtonDown` / `WasPressedThisFrame` / `WasReleasedThisFrame` | `(CVRButton) → bool` |
| `Movement` / `LastMovement` / `MovementDelta` | `static Vector3` |
| `Look` / `LastLook` / `LookDelta` | `static Vector2` |
| `InteractRight` / `InteractLeft` / `GripRight` / `GripLeft` (inclusief de varianten `Last*` / `*Delta`) | `static float` |
| `SetButton` | `(CVRButton, bool state) → void` |
| `SetAllButtons` | `(CVRButton buttons) → void` |
| `SetMovement` / `SetLook` | `(Vector3) → void` / `(Vector2) → void` |
| `SetInteractRight/Left` / `SetGripRight/Left` | elk `(float) → void` |
| enum `CVRButton` (vlaggen, `ulong`) | `Jump`, `Sprint`, `InteractRight`, `InteractLeft`, `GripRight`, `GripLeft` |

`CVRCamera`, `CVRPlayerCamera` en `CVRPortableCamera` staan nog als stubs in de CCK, maar deze versies van de CCK en het spel hebben voor geen van hun API-elementen een binding. Gebruik deze klassen daarom niet in een script. De pagina [CVRCamera](/wasm/api/cvr-camera/) licht dit verder toe.

### `WasmScripting.ProxyExtensions` [#wasmscriptingproxyextensions]

| API-element | Signatuur |
|---|---|
| `IsDestroyed` (extensiemethode op `object`) | `() → bool` (geeft true terug wanneer de proxy van een `UnityEngine.Object` naar een vernietigde asset verwijst) |

Dit overzicht bevat alle CVR-specifieke bindings. Een API-aanroep die er niet in staat, moet uit de standaard-API van UnityEngine of de hierboven beschreven standaard-API van `WasmScripting` komen. Laat de assistent weigeren om een aanroep te schrijven die het nergens kan terugvinden.

## Bronnen voor de assistent [#urls-to-feed-the-ai-or-have-it-fetch]

De onderstaande pagina’s zijn de moeite waard om als context aan de assistent mee te geven.

| Pagina | Informatie voor de assistent |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | Overzicht per categorie van alle hostfuncties in de importmodule `CVR`. |
| `/wasm/api/unity-surface/` | Het deel van de Unity-API waarvoor ongeveer 280 bindings beschikbaar zijn. |
| `/wasm/api/not-exposed/` | Overzicht van wat de sandbox blokkeert. Dat voorkomt herhaalde vragen over bijvoorbeeld `File.WriteAllText`. |
| `/wasm/api/available-attributes/` | Beschikbare attributen, waaronder `[WasmSerialized]` en `[ExternallyVisible]`. |
| `/wasm/events/` | De exacte namen en signaturen van de gebeurtenissen in de enum `ScriptEvent`. |
| `/wasm/permissions/` | De verdeling tussen wereldlinker en proplinker en de werking van de eigenaars- en scopecontroles. |
| `/wasm/world-permissions/` | Wereldrechten, waaronder `FileStorageApiAllowed` en `AccessUserIdentity`. |
| `/wasm/unity-events-rewiring/` | De volledige werking van `[ExternallyVisible]`, inclusief het gedrag bij een ontbrekend attribuut. |
| `/wasm/serialization/` | De werking van `[WasmSerialized]` en het onderscheid tussen toestand tijdens het uitvoeren en toestand die bewaard blijft. |
| `/wasm/networking/` | Overloads van `Networking.SendMessage`, manieren om `BufferWriter` en `BufferReader` te gebruiken en de beschikbare verzendtypen. |
| `/wasm/api/buffer-reader-writer/` | De exacte syntaxis voor het schrijven en uitlezen van berichtbytes, omdat AI-assistenten hiervoor soms overloads verzinnen. |
| `/wasm/errors-and-debugging/` | Alle validator-ID’s met hun oplossing en uitleg over het lezen van het logbestand van het spel als een script compileert maar niet werkt. |
| `/wasm/examples/` en `/wasm/examples/ports/` | Uitgewerkte voorbeelden, zoals scripts die van UdonSharp naar WASM zijn omgezet. |

Als de assistent webpagina’s kan ophalen, laat hem dan deze URL’s raadplegen zodat de documentatie als bron dient in plaats van de trainingsgegevens. Gebruik daarvoor bijvoorbeeld WebFetch in Claude, grounding in Gemini of de webfunctie van ChatGPT.

## Instellingen en werkwijze per assistent [#tool-specific-notes]

### Claude [#claude]

Neem de randvoorwaarden op in de projectinstructies en zet de URL’s in een onderdeel ‘Bronnen’ binnen hetzelfde blok. Schakel WebFetch in en laat Claude de pagina met bindings lezen voordat het vragen over de API beantwoordt.

Omdat Claude vaak XML-documentatiecommentaar van meerdere alinea’s schrijft, helpt een expliciete instructie om commentaar tot één regel te beperken en docstrings en `<summary>`-blokken weg te laten. Eén voorbeeld met `BufferWriter` en `BufferReader` volstaat doorgaans om Claude die manier van schrijven en lezen te laten volgen.

### Gemini [#gemini]

Neem de randvoorwaarden op in een Gem. Dat werkt, maar Gemini grijpt eerder dan Claude terug op een aanpak als ‘Ik gebruik wel `System.Net.Http`’. Laat Gemini daarom om de paar gespreksbeurten opnieuw de openbare documentatie raadplegen. De URL van de openbare documentatie werkt goed als bron voor grounding.

Controleer al vroeg of Gemini methoden van `Player` en `VRCPlayerApi` door elkaar haalt. Het model verwart de CVR-klasse soms met die van VRChat.

### ChatGPT (GPT-4o / o1 / o3 / 4.5) [#chatgpt-gpt-4o--o1--o3--45]

Neem de randvoorwaarden op in de aangepaste instructies of in een project. De redeneermodellen o1 en o3 kunnen de tabel met berichttags goed opzetten. Laat het model vóór het schrijven precies beschrijven hoe de berichten als bytes worden opgebouwd. Voor scripts in één bestand volstaat 4o. Bij grotere ontwerpen met meerdere scriptklassen helpt een aparte planningsronde.

### Ollama en lokale modellen [#ollama--local-models]

Zet de randvoorwaarden in het Modelfile onder `SYSTEM` en houd ze beknopt, omdat lokale modellen sneller de samenhang uit het oog verliezen. Vermijd voor werk dat verder gaat dan een eenvoudig script modellen met minder dan ongeveer 8 miljard parameters.

Verdeel omvangrijk werk over drie rondes. Laat het model eerst de benodigde API-elementen bepalen, vervolgens het script schrijven en ten slotte de code nalopen. Per ronde volstaat een kleiner contextvenster dan wanneer het model alles tegelijk moet doen.

## Voorbeeldprompt voor een scriptopdracht [#a-user-message-prompt-template]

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

Laat het model eerst de beoogde bindings opsommen en pas na bevestiging code schrijven. Zo komen de meeste verzonnen API-aanroepen aan het licht.

## Veelvoorkomende fouten van AI-assistenten [#common-pitfalls-ai-assistants-fall-into]

De meest voorkomende fout zonder foutmelding ontstaat wanneer `[ExternallyVisible]` ontbreekt op de methode die een Button moet aanroepen. De code oogt correct en kan worden gecompileerd en geüpload, maar klikken op de knop heeft geen effect. Loop in de gegenereerde code alle methoden na die aan `Button.onClick` zijn gekoppeld en controleer of elke methode het attribuut heeft.

Alleen wereldscripts hebben een binding voor `UnityEngine.Input.GetKey(...)`. Gebruik in props en avatars `CVR.CVRInput.GetButtonDown(CVRButton.X)` of lees de assen `CVRInput.Movement` en `Look` uit.

Omdat `System.IO.File`, `StreamReader` en `Path.Combine` niet beschikbaar zijn, verloopt permanente opslag via `WasmScripting.FileStorage`. Sommige assistenten verzinnen een hulpfunctie `FileStorage.WriteAllText`, terwijl alleen `WriteFile(name, Span<byte>)` en een overload met een `offset` bestaan. Ook voor `HttpClient` en `UnityWebRequest` zijn er geen bindings. CVR stelt HTTP beschikbaar via een wereldrecht, zoals beschreven op `/wasm/world-permissions/`.

Veelvuldig gebruik van `async Task` levert niets op, omdat de gastmodule op één thread draait. `async/await` werkt, maar voert het werk niet parallel uit en workerthreads zijn niet beschikbaar. Voor `UnityEngine.Object.Find` en `GameObject.Find` bestaan wel bindings, maar tijdens het uitvoeren zijn deze zoekopdrachten traag. Koppel de referenties daarom bij voorkeur vooraf in de Inspector.

Assistenten die op VRChat-code met UdonSharp zijn getraind, komen soms met `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` of `SendCustomNetworkEvent`, die hier geen van alle van toepassing zijn. [Van UdonSharp naar WASM](/wasm/udonsharp-mapping/) is de naslag voor zulke omzettingen. Ook de VRChat-interactiegebeurtenis `override void Interact()` bestaat niet in WASM. Koppel voor die interactie een `CVRInteractable` via een UnityEvent aan de methode en voorzie de methode van `[ExternallyVisible]`.

Assistenten gaan er ook wel van uit dat `[WasmSerialized]` de toestand tussen methodeaanroepen bewaart. Omdat het attribuut alleen dient voor het opslaan en laden, hoort de toestand tijdens het uitvoeren thuis in gewone velden.

## Controlelijst voor publicatie [#verification-checklist-before-you-ship]

1. Controleer of de klasse is gedeclareerd als `public partial` en erft van `WasmScripting.WasmBehaviour`.
2. Controleer bij elke opgeslagen UnityEvent-listener of de doelmethode `public` is en `[ExternallyVisible]` heeft, en of de gekoppelde methodenaam in de Inspector exact overeenkomt met de naam in het script.
3. Controleer of het script geen `System.IO`, `System.Net` of `System.Reflection.Emit` importeert en geen complexe constructies met `System.Threading.Tasks` gebruikt.
4. Zoek voor elke aanroep van de Unity- of CVR-API het bijbehorende API-element op in `/wasm/api/cvr-bindings/` of `/wasm/api/unity-surface/`. Geef de assistent voor een snelle steekproef het script en de naslagpagina’s en laat elke aanroep markeren die niet in de naslag te vinden is.
5. Controleer of de netwerkcode `BufferWriter` en `BufferReader` gebruikt en bij ontvangst nagaat of `sender` overeenkomt met de verwachte afzender. Dat kan bijvoorbeeld de speler met het laagste netwerk-ID zijn die de toestand bepaalt, de speler die de prop heeft gespawnd of de speler met een bepaald doel-ID.
6. Gebruik `[WasmSerialized]` alleen voor velden waarvan de waarde bij opslaan en laden behouden moet blijven. Laat het attribuut weg bij tellers en arrays zoals selected[].
7. Controleer of de broncode geen geheimen bevat. Voor WASM geldt hetzelfde dreigingsmodel als voor Lua, omdat elke client elke byte van het script ontvangt.

## Foutopsporing met de assistent [#what-to-do-when-the-ai-is-stuck]

Geef de assistent de CCK-stubs die op de pagina’s over de bindings worden aangehaald, bijvoorbeeld `CVR.Player`, omdat daarin de werkelijke methodesignaturen staan. Als dat niet volstaat, vraag dan om een klein testprogramma dat alleen de twee of drie bindings gebruikt waarover twijfel bestaat en upload dat programma. Hoe kleiner het script, hoe sneller de oorzaak doorgaans te vinden is.

Geef de assistent bij problemen met het doorgeven van gebeurtenissen de `[RewireUnityEvents]`-logregels van de build. Als een knop oplicht zodra de aanwijzer erboven staat maar niets doet bij een klik, is dat meestal in deze regels terug te zien.

Geef de assistent het logbestand `Player.log` van het spel als het script wel compileert maar zich in het spel anders gedraagt dan verwacht. Het [onderdeel voor AI-assistenten bij Compileerfouten en foutopsporing](/wasm/errors-and-debugging/#for-ai-assistants) beschrijft de werkwijze, de locatie van het logbestand en de relevante logregels.

Probeer een andere assistent als het probleem onopgelost blijft. Claude, Gemini en ChatGPT zien elk andere details over het hoofd, waardoor een tweede analyse vaak uitkomst biedt.

## Verwante onderwerpen [#see-also]

[Eerste stappen](/wasm/quickstart/) beschrijft hoe een script handmatig wordt geschreven en [Ontwikkeling van WASM-scripts](/wasm/authoring/) behandelt de hele levenscyclus. [Omleiding van UnityEvent-aanroepen](/wasm/unity-events-rewiring/) licht de volledige werking van `[ExternallyVisible]` toe, terwijl [Rechten](/wasm/permissions/) de verdeling tussen de linkers en de eigenaars- en scopecontroles beschrijft. [Van UdonSharp naar WASM](/wasm/udonsharp-mapping/) helpt makers en assistenten die vertrouwd zijn met VRChat, en [Voorbeelden](/wasm/examples/) bevat uitgewerkte scripts waarvan de assistent kan leren.
