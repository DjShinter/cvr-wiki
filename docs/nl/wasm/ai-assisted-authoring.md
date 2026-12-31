---
title: "Scriptontwikkeling met AI"
description: "Claude, Gemini, ChatGPT of een lokaal model werkende ChilloutVR WASM-scripts laten schrijven die compileren: sandboxregels, systeemprompt en controlelijst."
tags: [wasm, ai, authoring]
sourceHash: "9bedf9135059"
---

AI-assistenten kunnen CVR WASM-scripts schrijven als ze vooraf weten wat de sandbox toestaat. Geef de assistent de systeemprompt en het overzicht van de CVR-specifieke API hieronder. Controleer daarna het resultaat aan de hand van de controlelijst verderop. Bij de meeste onbruikbare AI-scripts gaat het om dezelfde problemen: een ontbrekend `[ExternallyVisible]`, gewoonten uit VRChat en aanroepen in prop- of avatarscripts die alleen in werelden werken.

CVR WASM-scripts bestaan uit C#-code die vooraf wordt gecompileerd tot een WebAssembly-module. Het spel voert deze module uit in een sandbox. Scripts hebben toegang tot een beperkte, duidelijk afgebakende API. AI-assistenten gaan vaak uit van de volledige .NET-bibliotheek en Unity-API. De code compileert dan in een gewoon C#-project, maar de CCK-build mislukt of de aanroepen hebben tijdens het uitvoeren zonder foutmelding geen effect.

## Markdown-versies voor de assistent [#give-the-assistant-the-raw-pages]

Functies voor het ophalen van webpagina’s geven vaak een samenvatting van de gerenderde pagina terug waarbij codeblokken wegvallen. Verwijs de assistent daarom naar de Markdown-versies. Voeg `.md` toe aan het pagina-adres (bijvoorbeeld https://cvr.wiki/wasm/api/cvr-input.md), geef https://cvr.wiki/wasm/llms-full.txt en https://cvr.wiki/wasm/api/llms-full.txt mee voor volledige secties, of https://cvr.wiki/llms.txt voor het paginaoverzicht. Voor propscripts biedt de [Handleiding voor propscripts](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md) de kortste betrouwbare instructie voor de assistent, met de beschikbaarheid per API-element van Physics, Camera, Input en de CVR-API’s en een werkend raycastvoorbeeld.

## Randvoorwaarden voor de AI [#what-the-ai-must-understand-before-it-writes-a-line]

Plak de volgende tekst in de systeemprompt: de projectinstructies van Claude, de context van een Gem in Gemini, Custom Instructions in ChatGPT of `SYSTEM` in een Ollama-Modelfile.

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

## Beschikbare CVR-specifieke bindings (momentopname) [#cvr-specific-binding-surface-snapshot]

> Dit overzicht geldt voor CCK 4.0.3-Preview.2-WASM (WASM-module 0.0.86). Controleer het opnieuw bij elke nieuwe CCK-versie. [Beschikbare bindings](/wasm/api/bindings-surface/) beschrijft de Unity-API en geeft aan welke typen alleen in werelden beschikbaar zijn.

De API bestaat grotendeels uit Unity-typen. Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D en de overige typen werken zoals de Unity-documentatie beschrijft, met als uitzondering dat API-elementen die uitsluitend voor werelden beschikbaar zijn in props en avatars geen effect hebben. CVR voegt de onderstaande klassen toe. Deze ontbreken in de Unity-documentatie. Voor de rest kan een AI-assistent de Unity-documentatie volgen. De tabellen geven per API-element aan dat het bestaat, welke argumenten het verwacht en wat het teruggeeft. Verwijs de assistent bij complexere scripts vooraf naar de afzonderlijke naslagpagina’s voor de volledige uitleg.

### Naamruimte `WasmScripting`: basisklasse en runtimevoorzieningen [#wasmscripting-namespace-base-behaviour-and-runtime-services]

`WasmBehaviour` is de basisklasse waarvan de scripts erven.

| API-element | Signatuur | Toelichting |
|---|---|---|
| `[ExternallyVisible]` (attribuut voor methoden) | geen | Vereist voor elke openbare methode die vanuit opgeslagen Unity-gebeurtenissen of via `TriggerScriptEvent` wordt aangeroepen. Zonder dit attribuut heeft de aanroep geen effect. |
| `[WasmSerialized]` (attribuut voor velden) | geen | Neemt de waarde die een privéveld in de editor heeft op in de build, zonder het veld in de Inspector te tonen. Gebruik `[SerializeField]` voor velden die daar worden ingesteld. Het attribuut dient niet voor permanente opslag of toestand tijdens het uitvoeren. |

`BufferWriter` (een klasse, `IDisposable`) en `BufferReader` (een `ref struct`) schrijven en lezen de bytes van berichten. De volledige naslag staat op [BufferReader en BufferWriter](/wasm/api/buffer-reader-writer/).

| API-element | Signatuur |
|---|---|
| `BufferWriter` constructor | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`, `(T? value)`, `(ReadOnlySpan<T> value)`, `(T[] value)` waarbij `T : unmanaged` |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`, `(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| `BufferReader` constructor | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`, `(out T? value)`, `(out ReadOnlySpan<T> value)`, `(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`, `(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

`FileStorage` is een API die alleen voor werelden beschikbaar is, vergelijkbaar met opslag op basis van sleutel-waardeparen. Hiervoor is het recht `WorldPermissions.FileStorageApiAllowed` nodig. Bestanden staan in `ChilloutVR/WorldData/<worldId>/LocalStorage/` in de map met lokale toepassingsgegevens. In de huidige build van het spel is voor het aanmaken van een bestand ook `FileStorageReadRawFiles` nodig. `ReadFile` leidt bij een ontbrekend bestand tot een uitzondering en `WriteFile` met een offset groter dan 0 voegt gegevens toe aan het einde van het volledige bestand. Zie [Bestandsopslag](/wasm/file-storage/) voor de details.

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

Met `WorldPermissions` vraagt het script tijdens het uitvoeren rechten aan bij de speler.

| API-element | Signatuur |
|---|---|
| `CurrentPermissions` | statische `WorldPermissions` (momenteel verleende rechten) |
| `Request` | `static (WorldPermissions permissions) → void` (maximaal één verzoek aan de speler per keer dat de wereld wordt geladen, zie [Wereldrechten](/wasm/world-permissions/)) |
| Velden: `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (standaard 4 MB) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

Met `WasmUtils` bepaalt een script in welke context het wordt uitgevoerd. `/wasm/permissions/` beschrijft wat elke context betekent. Een uitzondering uit het spel bereikt een Release-build als `WasmRemoteException` en een Debug-build als verpakte uitzondering. Vang daarom `Exception` af en lees `GetBaseException()` uit ([Uitzonderingen in scripts](/wasm/errors-and-debugging/#exceptions-in-your-script)).

| API-element | Signatuur |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, tijdens de build bepaald door het preprocessorsymbool `CVR_SCRIPTING_CONTEXT_*`, zonder aanroep naar het spel) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (werelden: `Any`, props: `Self` bij de speler die de prop heeft gespawnd en elders `Other`, avatars: `None` in de huidige build van het spel) |

### Naamruimte `CVR`: API van het spel [#cvr-namespace-game-side-surface]

`Networking` verzorgt het berichtenverkeer tussen clients die dezelfde content uitvoeren. In het spel valt deze klasse samen met `SendType` onder de naamruimte `CVR`, terwijl de CCK-versie van de API waartegen Unity compileert beide onder `WasmScripting` heeft staan. Gebruik daarom beide `using`-regels. De API werkt in werelden, props en avatars, inclusief avatarscripts. De avatarkopie van de speler die de avatar draagt, kan de andere kopieën echter niet bereiken ([Netwerkcommunicatie](/wasm/networking/#avatar-scripts)).

| API-element | Signatuur |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (gebeurtenis waaraan een delegate kan worden toegewezen) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (tijdelijke aanduiding in de huidige build van het spel die geen echte speler teruggeeft, gebruik daarom [het laagste netwerk-ID](/wasm/networking/#authority-patterns)) |
| `Ping` | eigenschap `int` |
| `GetServerStartTime` | `() → long` (geeft 0 terug in de huidige build van het spel) |
| `GetServerUptime` | `() → long` (in de huidige build van het spel de actuele Unix-tijd in ms volgens de eigen klok van de speler) |
| `SendType` | enum: `Unreliable`, `UnreliableSequenced`, `Reliable` (de eerste twee verzenden beide zonder aflevergarantie) |

De statische klasse `LocalPlayer` vertegenwoordigt de speler die deze client gebruikt. De klasse is beschikbaar in werelden en props. In avatars werken alleen de volgende API-elementen: `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` en de getters van `CharacterController`.

| API-element | Signatuur |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (de camera moet zich binnen de eigen content bevinden) |
| `Respawn` | `() → void` |

De statische klasse `LocalPlayer.CharacterController` regelt de beweging en fysica van de lokale speler. De circa 140 API-elementen staan allemaal op [LocalPlayer.CharacterController](/wasm/api/character-controller/).

| API-element | Signatuur |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)` en een overload zonder rotatie |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | zie de naslagpagina |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| Instellingen voor lopen, vliegen, zwemmen, springen, zwaartekracht en ondergrond uitlezen en wijzigen | `GetMaxWalkSpeed()`, `SetJumpImpulse(float)`, `SetOverrideGravity(...)`, ... |

`Player` is een referentie naar een andere speler of de lokale speler.

| API-element | Signatuur |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string` (vereist `AccessUserIdentity`) |
| `GetUsername` | `() → string` (geen recht vereist) |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (leiden in deze build tot een uitzondering. Vang `Exception` af, niet `NotImplementedException`) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

`Avatar`, `Prop` en `Portal` zijn referenties naar gebruikerscontent. De methoden volgen de naamgevingsconventie `Get*()`.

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

`AvatarPoint` geeft de positie van het kijkpunt of stempunt van een speler aan. Het kijkpunt is een onderliggend object van de hoofdbone van de avatar. De voorwaartse richting volgt daardoor de hoofdbone en komt niet exact overeen met die van de camera. Gebruik `Camera.main` om met het richtkruis te richten. Zie het [onderdeel AvatarPoint in de CVR-API-naslag](api/cvr-bindings.md#avatarpoint) voor de details.

| API-element | Signatuur |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World` is een referentie naar de huidige wereld en is alleen beschikbaar in werelden. In de huidige build van het spel leidt elk API-element tot een uitzondering in wereldscripts (het logbestand vermeldt `NotImplementedException`, maar het script ontvangt een `WasmRemoteException`, in een Debug-build verpakt). Vang daarom `Exception` af of gebruik deze klasse niet.

| API-element | Signatuur |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | eigenschap `string` |

De statische klasse `WorldSettings` is alleen beschikbaar in werelden.

| API-element | Signatuur |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

De statische klasse `CVRInput` stelt spelersinvoer beschikbaar voor elk contenttype. Wijzigingen via `Set*` bereiken het spel alleen vanuit een wereldscript tijdens `OnInputReady`. Zie [CVRInput](/wasm/api/cvr-input/).

| API-element | Signatuur |
|---|---|
| `GetButtonDown` / `WasButtonDown` / `WasPressedThisFrame` / `WasReleasedThisFrame` | `(CVRButton) → bool` |
| `Movement` / `LastMovement` / `MovementDelta` | `static Vector3` |
| `Look` / `LastLook` / `LookDelta` | `static Vector2` |
| `InteractRight` / `InteractLeft` / `GripRight` / `GripLeft` (en de varianten `Last*` / `*Delta`) | `static float` |
| `SetButton` | `(CVRButton, bool state) → void` |
| `SetAllButtons` | `(CVRButton buttons) → void` |
| `SetMovement` / `SetLook` | `(Vector3) → void` / `(Vector2) → void` |
| `SetInteractRight/Left` / `SetGripRight/Left` | `(float) → void` per methode |
| `CVRButton` enum (vlaggen, `ulong`) | `Jump`, `Sprint`, `InteractRight`, `InteractLeft`, `GripRight`, `GripLeft` |

`CVRCamera`, `CVRPlayerCamera` en `CVRPortableCamera` bestaan alleen in de CCK-versie van de API waartegen Unity compileert. In de API voor de WASM-build ontbreken ze. Een script dat deze typen noemt, compileert dus in Unity, maar de CCK-build mislukt (`CS0246` of `CS0103`, of `CS0234` bij gebruik van `CVR.CVRCamera`). Gebruik `Camera.main` en eigen camera’s (zie [CVR-camera’s](/wasm/api/cvr-camera/)). `CVRUtils.CrashVM()` stopt doelbewust de scripts van de content. Deze methode bestaat alleen in de WASM-build en hoort daarom binnen `#if CVR_SCRIPTING_ENVIRONMENT`.

### `WasmScripting.ProxyExtensions` [#wasmscriptingproxyextensions]

| API-element | Signatuur |
|---|---|
| `IsDestroyed` (extensiemethode op `object`) | `() → bool` (true als het object waarnaar een referentie verwijst is vernietigd. `obj == null` voert dezelfde controle uit) |

Dit is de volledige CVR-specifieke API. Andere aanroepen van de AI moeten uit de standaard-API van UnityEngine of de hierboven beschreven standaard-API van `WasmScripting` komen. Laat de assistent weigeren om verzonnen API-aanroepen te schrijven.

## Bronnen voor de assistent [#urls-to-feed-the-ai-or-have-it-fetch]

De volgende pagina’s zijn geschikt om als context aan de assistent mee te geven.

| Pagina | Informatie voor de assistent |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | Alle CVR-API-elementen, per categorie. |
| `/wasm/api/unity-surface/` | Werking van de Unity-API in scripts: welke objecten een script mag wijzigen, typen en API-elementen die alleen in werelden werken, veiligheidslimieten en de te gebruiken Unity 2022-namen. |
| `/wasm/api/types/` | Per type een pagina met alle API-elementen met een binding en waar ze werken, bijvoorbeeld `/wasm/api/types/unityengine/transform/`. |
| `/wasm/api/not-exposed/` | Wat de sandbox blokkeert. Voorkomt herhaalde vragen waarom bijvoorbeeld `File.WriteAllText` niet werkt. |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`, `[ExternallyVisible]` en dergelijke. |
| `/wasm/events/` | Exacte namen en signaturen van gebeurtenissen. |
| `/wasm/permissions/` | Welke aanroepen wereld-, prop- en avatarscripts mogen doen en welke objecten ze mogen benaderen. |
| `/wasm/world-permissions/` | De speler om `AccessUserIdentity`, `FileStorageApiAllowed` en het opslagquotum vragen, en omgaan met gedeeltelijke toestemming. |
| `/wasm/unity-events-rewiring/` | Volledige uitleg van `[ExternallyVisible]` en wat er gebeurt als het attribuut ontbreekt. |
| `/wasm/serialization/` | De werking van `[WasmSerialized]` en welke waarden uit de Inspector het script bereiken. |
| `/wasm/networking/` | Overloads van `Networking.SendMessage`, gebruik van `BufferWriter` en `BufferReader` en verzendtypen. |
| `/wasm/api/buffer-reader-writer/` | Exacte syntaxis voor het schrijven en uitlezen van bytes (AI-assistenten verzinnen soms overloads). |
| `/wasm/errors-and-debugging/` | Alle validator-ID’s met hun oplossing en uitleg over het lezen van het logbestand van het spel wanneer een script wel compileert, maar niet werkt. |
| `/wasm/examples/` en `/wasm/examples/ports/` | Uitgewerkte voorbeelden, waaronder omzettingen van UdonSharp naar WASM. |

Laat een assistent met webtoegang (Claude met WebFetch, Gemini met grounding of ChatGPT met de webfunctie) deze URL’s ophalen en de documentatie als bron gebruiken in plaats van de trainingsgegevens.

## Instellingen en aandachtspunten per assistent [#tool-specific-notes]

| Assistent | Plaats van de randvoorwaarden | Aandachtspunten |
| --- | --- | --- |
| Claude | Projectinstructies, met de URL’s in een onderdeel 'Bronnen' binnen hetzelfde blok. Schakel WebFetch in en laat de assistent de pagina met bindings lezen voordat deze API-vragen beantwoordt. | Claude schrijft lange XML-documentatiecommentaren. Vraag daarom om commentaar van één regel zonder `<summary>`-blokken. Eén voorbeeld met `BufferWriter` en `BufferReader` volstaat doorgaans om die werkwijze goed te volgen. |
| Gemini | Een Gem. Grounding op basis van de URL van de openbare documentatie werkt betrouwbaar. | Gemini valt sneller terug op een aanpak als 'Ik gebruik wel `System.Net.Http`'. Laat de assistent daarom om de paar gespreksbeurten opnieuw de bronnen raadplegen. Ook haalt Gemini de CVR-klasse `Player` en de VRChat-klasse `VRCPlayerApi` door elkaar. |
| ChatGPT (GPT-4o, o1, o3, 4.5) | Custom Instructions of een Project. | De redeneermodellen kunnen een tabel met berichttags goed opstellen. Vraag daarom eerst naar de byte-indeling van de netwerkberichten. Voor scripts in één bestand volstaat 4o. Bij grotere ontwerpen helpt een afzonderlijke planningsronde. |
| Ollama en lokale modellen | `SYSTEM` in het Modelfile, zo beknopt mogelijk, omdat lokale modellen sneller context verliezen. | Vermijd modellen met minder dan ongeveer 8 miljard parameters voor scripts die meer dan een eenvoudige taak uitvoeren. Verdeel grotere opdrachten in rondes (benodigde API bepalen, schrijven en controleren) die elk in een kleiner contextvenster passen. |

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

Laat het model de bindings opsommen en op bevestiging wachten voordat het code schrijft. Zo vallen de meeste verzonnen API-aanroepen vroeg op.

## Veelvoorkomende fouten van AI-assistenten [#common-pitfalls-ai-assistants-fall-into]

De meest voorkomende fout zonder foutmelding is een ontbrekend `[ExternallyVisible]` op een methode die een Button aanroept. De code ziet er correct uit, compileert en kan worden geüpload, maar bij het klikken gebeurt er niets. Zoek in de gegenereerde code alle doelmethoden van `Button.onClick` op en controleer of ze het attribuut hebben.

`UnityEngine.Input.GetKey(...)` heeft alleen voor wereldscripts een binding. Gebruik in props en avatars `CVR.CVRInput.GetButtonDown(CVRButton.X)` of lees de assen `CVRInput.Movement` en `Look` uit.

`System.IO.File`, `StreamReader` en `Path.Combine` zijn niet beschikbaar. Permanente opslag verloopt via `WasmScripting.FileStorage`, uitsluitend in wereldscripts. Sommige assistenten verzinnen de hulpfunctie `FileStorage.WriteAllText`, terwijl alleen `WriteFile(name, Span<byte>)` en een overload met een `offset` bestaan. Ook `HttpClient` en `UnityWebRequest` zijn niet beschikbaar. De huidige build van het spel heeft geen HTTP-API voor scripts en slaat het wereldrecht voor HTTP alleen op.

Veelvuldig gebruik van `async Task` heeft weinig nut, omdat scripts op één thread draaien. `async/await` werkt, maar voert geen werk parallel uit en workerthreads zijn niet beschikbaar. `GameObject.Find` en `Transform.Find` hebben een binding (de methoden uit de `FindObjectOfType`-familie niet), maar zoeken kost relatief veel tijd. Koppel referenties daarom vooraf in de Inspector.

AI-assistenten die op VRChat-code met UdonSharp zijn getraind, komen soms met `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` en `SendCustomNetworkEvent`. In WASM zijn deze niet van toepassing. [Van UdonSharp naar WASM](/wasm/udonsharp-mapping/) is de naslag voor zulke omzettingen. Ook `override void Interact()`, de interactiegebeurtenis van VRChat, bestaat niet in WASM. Koppel voor die interactie een `CVRInteractable` via een UnityEvent aan de methode en geef de methode `[ExternallyVisible]`.

Assistenten veronderstellen ook dat `[WasmSerialized]` de toestand tussen methodeaanroepen bewaart of deze tussen bezoeken opslaat. Het attribuut neemt alleen de waarde van een privéveld uit de editor op in de build. Toestand tijdens het uitvoeren hoort in gewone velden. Gebruik `FileStorage` voor gegevens die bij een volgend bezoek nog beschikbaar moeten zijn.

## Controlelijst voor publicatie [#verification-checklist-before-you-ship]

1. Controleer of de klasse als `public partial` is gedeclareerd en van `WasmScripting.WasmBehaviour` erft.
2. Controleer of elke doelmethode van een opgeslagen UnityEvent-listener `public` is en `[ExternallyVisible]` heeft, en of de koppelingen in de Inspector exact overeenkomen met de methodenamen in het script.
3. Controleer of het script geen `System.IO`, `System.Net` of `System.Reflection.Emit` importeert en geen complexe constructies met `System.Threading.Tasks` gebruikt.
4. Zoek bij elke aanroep van de Unity- en CVR-API het bijbehorende API-element op de pagina onder `/wasm/api/types/` of op `/wasm/api/cvr-bindings/` op. Geef voor een snelle steekproef het script en de naslagpagina’s aan de assistent en laat deze elke niet-terugvindbare aanroep markeren.
5. Controleer of de netwerkcode `BufferWriter` en `BufferReader` gebruikt en bij ontvangst `sender` vergelijkt met de verwachte afzender (de speler met het laagste netwerk-ID die de toestand bepaalt, de speler die de prop heeft gespawnd, een doel-ID of vergelijkbaar) en de berichtlengte controleert voordat de bytes worden uitgelezen.
6. Voorzie privévelden die in de Inspector worden ingesteld van `[SerializeField]` en zorg dat `[WasmSerialized]` niet op tellers of arrays zoals selected[] staat.
7. Controleer of de code geen ingebouwde geheimen bevat. Het dreigingsmodel is hetzelfde als bij Lua, want elke client ontvangt elke byte van het script.
8. Controleer of geen enkel script een eigen `WasmBehaviour`-klasse toevoegt via `AddComponent<T>()`, want dat leidt in de huidige build van het spel tot een uitzondering. Plaats het script in Unity op het bijbehorende object, zet het vinkje uit als het uitgeschakeld moet beginnen en activeer het later vanuit de code met `enabled = true`.
9. Test ook in het spel, naast Unity’s Play Mode. Gebruik Build & Test voor een wereld, upload en spawn een prop (Build & Test spawnt in de huidige build van het spel geen props) en test netwerkfuncties of code die alleen bij de eigenaar mag draaien met geüploade content en een tweede client.

## Foutopsporing met de assistent [#what-to-do-when-the-ai-is-stuck]

Geef de assistent voor CVR-typen (bijvoorbeeld `CVR.Player`) de CVR-API-pagina met de exacte signaturen. Voor een Unity-API-element geeft de pagina van het type aan of er een binding is en verwijst die naar de Unity-documentatie. Vraag, als dat niet volstaat, om een klein testprogramma met alleen de twee of drie bindings waarover twijfel bestaat en upload het. Hoe kleiner het script, hoe sneller de oorzaak te vinden is.

Geef bij problemen met het doorgeven van gebeurtenissen de `[RewireUnityEvents]`-logregels van de build aan de assistent. Als een knop oplicht wanneer de aanwijzer erboven staat, maar bij klikken niets doet, is dat meestal in deze regels terug te zien.

Geef de assistent het logbestand `Player.log` van het spel als een script wel compileert, maar zich in het spel anders gedraagt dan verwacht. Het [onderdeel voor AI-assistenten bij Compileerfouten en foutopsporing](/wasm/errors-and-debugging/#for-ai-assistants) beschrijft de werkwijze, waar het logbestand staat en naar welke regels gezocht moet worden.

Probeer een andere assistent als het probleem onopgelost blijft. Claude, Gemini en ChatGPT zien verschillende details over het hoofd, waardoor een tweede analyse vaak uitkomst biedt.

## Verwante onderwerpen [#see-also]

[Eerste stappen](/wasm/quickstart/) beschrijft hoe een script handmatig wordt geschreven en [Ontwikkeling van WASM-scripts](/wasm/authoring/) behandelt de volledige levenscyclus. [Omleiding van UnityEvent-aanroepen](/wasm/unity-events-rewiring/) legt de werking van `[ExternallyVisible]` volledig uit en [Rechten](/wasm/permissions/) beschrijft welke aanroepen elk contenttype mag doen en welke objecten het mag benaderen. [Van UdonSharp naar WASM](/wasm/udonsharp-mapping/) helpt assistenten en makers die vanuit VRChat overstappen, en [Voorbeelden](/wasm/examples/) bevat uitgewerkte scripts waarvan de assistent kan leren.
