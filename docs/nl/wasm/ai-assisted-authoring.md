---
title: "Scripts schrijven met AI"
description: "Laat Claude, Gemini, ChatGPT of een lokaal Ollama-model CVR WASM-scripts schrijven die compileren en draaien. Met de sandboxregels, een systeemprompt die je kunt overnemen en een controlelijst."
tags: [wasm, ai, authoring]
sourceHash: "f7555d36c612"
---

AI-assistenten kunnen CVR WASM-scripts schrijven als je vooraf uitlegt wat de sandbox toestaat. Geef de assistent de systeemprompt hieronder en het overzicht van de CVR-specifieke API. Controleer het resultaat daarna met de controlelijst verderop. Problemen komen meestal door een ontbrekend `[ExternallyVisible]`, aannames uit VRChat of aanroepen in propscripts en avatarscripts die alleen in werelden werken.

NativeAOT compileert de C#-code van een CVR WASM-script tot een `.wasm`-module. Die draait in [Wasmtime](https://wasmtime.dev) in de CVR-client. De host stelt een beperkte, duidelijk afgebakende API beschikbaar. AI-assistenten gaan er vaak van uit dat de hele .NET BCL beschikbaar is. Daardoor schrijven ze code die in een gewoon C#-project compileert, maar bij het bouwen door de CCK-validator wordt afgekeurd of tijdens het uitvoeren stilzwijgend niets doet.

## Geef de assistent de Markdown-bron

Tools die webpagina's ophalen, geven vaak alleen een samenvatting van de gerenderde pagina en laten de codeblokken weg. Geef de assistent daarom de Markdown-versies. Zet `.md` achter het adres van een pagina (bijvoorbeeld https://cvr.wiki/wasm/api/cvr-input.md), of geef https://cvr.wiki/wasm/llms-full.txt en https://cvr.wiki/wasm/api/llms-full.txt voor hele secties en https://cvr.wiki/llms.txt voor het paginaoverzicht. Voor een propscript volstaat meestal [Scripts voor props](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md). Daar staat per lid wat beschikbaar is voor Physics, Camera, Input en de CVR-API's, met een werkend raycastvoorbeeld.

## Wat de AI vooraf moet weten

Plak dit in de systeemprompt van je assistent. Gebruik de projectinstructies in Claude, de context van je Gem in Gemini, de aangepaste instructies in ChatGPT of `SYSTEM` in een Ollama Modelfile.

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

## Overzicht van CVR-specifieke bindings

> Dit overzicht geldt voor CCK 4.0.3-Preview.2-WASM (WASM-module 0.0.86). Loop het bij elke nieuwe CCK-versie opnieuw na. In [Beschikbare bindings](/wasm/api/bindings-surface/) vind je de Unity-bindings, met een label bij typen die alleen in werelden werken.

Het grootste deel van de API komt uit Unity. Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D en de overige typen gedragen zich zoals in de Unity-documentatie staat. Leden die alleen voor werelden beschikbaar zijn, doen in props en avatars niets. De klassen hieronder zijn door CVR toegevoegd en staan daarom buiten de Unity-documentatie. Laat de assistent voor de rest de Unity-documentatie volgen.

De tabellen laten zien welke leden er zijn, welke argumenten ze aannemen en wat ze teruggeven. Geef de assistent voor ingewikkeldere code ook de naslagpagina's van de betreffende API's.

### Naamruimte `WasmScripting` voor de basisklasse en runtimefuncties

Je scripts erven van de basisklasse `WasmBehaviour`.

| Lid | Signatuur | Opmerkingen |
|---|---|---|
| `[ExternallyVisible]` (attribuut voor methoden) | geen | Vereist voor elke openbare methode die wordt aangeroepen vanuit een persistente Unity-gebeurtenis of via `TriggerScriptEvent`. Zonder dit attribuut doet de aanroep niets. |
| `[WasmSerialized]` (attribuut voor velden) | geen | Behoudt de waarde van het veld bij opslaan en laden. Bewaar de toestand tussen callbacks in gewone velden. |

`Networking` verzorgt het berichtenverkeer tussen clients die dezelfde content uitvoeren. Het is beschikbaar in werelden, props en avatars. De aanroepen voeren geen toegangscontrole uit en werken daardoor ook in avatarscripts.

| Lid | Signatuur |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (gebeurtenis waaraan je een handler kunt toewijzen) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (voorlopige stub in de huidige build van het spel, die geen echte speler teruggeeft. Gebruik de [speler met het laagste netwerk-ID](/wasm/networking/#authority-patterns)) |
| `Ping` | eigenschap `int` |
| `GetServerStartTime` | `() → long` (Unix-tijd in milliseconden) |
| `GetServerUptime` | `() → long` (ms) |
| `SendType` | enum `Unreliable`, `UnreliableSequenced`, `Reliable` (de eerste twee worden allebei onbetrouwbaar verzonden) |

Met `BufferWriter` (een klasse, `IDisposable`) schrijf je gegevens naar de berichtbuffer. Met `BufferReader` (een `ref struct`) lees je ze weer uit. Zie [BufferReader en BufferWriter](/wasm/api/buffer-reader-writer/) voor alle leden.

| Lid | Signatuur |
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

`FileStorage` werkt ongeveer als een opslag voor sleutel-waardeparen. De API werkt alleen in werelden en vereist `WorldPermissions.FileStorageApiAllowed`. Bestanden staan in `ChilloutVR/WorldData/<worldId>/LocalStorage/` onder de lokale map voor toepassingsgegevens. In de huidige build van het spel heb je ook `FileStorageReadRawFiles` nodig om een bestand aan te maken. `ReadFile` gooit een uitzondering als het bestand met die naam ontbreekt. `WriteFile` voegt de bytes bij een offset groter dan 0 toe aan het einde van het hele bestand. Zie [Bestandsopslag](/wasm/file-storage/) voor de details.

| Lid | Signatuur |
|---|---|
| `ReadFile` | `(string fileName) → CVRFile` / `(string fileName, int offset, int length) → CVRFile` |
| `WriteFile` | `(string fileName, Span<byte> bytes) → void` / `(string fileName, Span<byte> bytes, int offset) → void` |
| `DeleteFile` | `(string fileName) → void` |
| `RenameFile` | `(string oldFileName, string newFileName) → void` |
| `FileExists` | `(string fileName) → bool` |
| `GetFiles` | `() → string[]` |
| `GetFileSize` | `(string fileName) → int` |
| `GetTotalSize` / `GetTotalCapacity` | `() → long` / `() → long` |

Via `WorldPermissions` vraag je de gebruiker tijdens het uitvoeren om rechten.

| Lid | Signatuur |
|---|---|
| `CurrentPermissions` | statische `WorldPermissions` (op dit moment verleende rechten) |
| `Request` | `static (WorldPermissions permissions) → void` (één keer per sessie) |
| Velden: `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (standaard 4 MB) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

Met `WasmUtils` achterhaal je in welke context je script draait. Op `/wasm/permissions/` staat wat elke context betekent.

| Lid | Signatuur |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, tijdens het bouwen vastgelegd met het definitiesymbool `CVR_SCRIPTING_CONTEXT_*`, zonder aanroep naar de host) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / GameInternal / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (werelden `Any`, props `Self` bij de speler die de prop heeft gespawnd en anders `Other`, avatars `None` in de huidige build van het spel) |

### Naamruimte `CVR` voor de API van het spel

`LocalPlayer` is een statische klasse voor de speler die deze client gebruikt. De klasse is beschikbaar in werelden en props. In avatars werken alleen leden zonder toegangscontrole. Dat zijn `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` en de getters van `CharacterController`.

| Lid | Signatuur |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (de camera moet deel uitmaken van je eigen content) |
| `Respawn` | `() → void` |

`LocalPlayer.CharacterController` is een statische klasse voor de beweging en fysica van de lokale speler. De klasse heeft ongeveer 140 leden. Ze staan allemaal op [LocalPlayer.CharacterController](/wasm/api/character-controller/).

| Lid | Signatuur |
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
| Instellingen voor lopen, vliegen, zwemmen, springen, zwaartekracht en grondcontact lezen en schrijven | `GetMaxWalkSpeed()`, `SetJumpImpulse(float)`, `SetOverrideGravity(...)`, ... |

Met `Player` verwijs je naar de lokale speler of een andere speler.

| Lid | Signatuur |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string` (vereist `AccessUserIdentity`) |
| `GetUsername` | `() → string` (zonder toegangscontrole) |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (gooien `NotImplementedException` in deze build) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

`Avatar`, `Prop` en `Portal` verwijzen naar content van gebruikers. Hun methoden volgen de naamconventie `Get*()`.

| Lid | Avatar | Prop | Portal |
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

`AvatarPoint` geeft het kijkpunt of stempunt van een speler aan. Het kijkpunt hangt in de hiërarchie onder de hoofdbone van de avatar. De kijkrichting volgt daardoor die bone en kan afwijken van de camerarichting. Gebruik `Camera.main` om met het vizier te richten. Zie [AvatarPoint bij CVR-hostfuncties](api/cvr-bindings.md#avatarpoint) voor de details.

| Lid | Signatuur |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World` verwijst naar de huidige wereld en is alleen beschikbaar in werelden. Elk lid gooit in de huidige build van het spel `NotImplementedException`. Vang die uitzondering af of gebruik de klasse voorlopig niet.

| Lid | Signatuur |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | eigenschap `string` |

`WorldSettings` is statisch en alleen beschikbaar in werelden.

| Lid | Signatuur |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

Met de statische klasse `CVRInput` lees je spelersinvoer uit voor elk contenttype. Wijzigingen via `Set*` bereiken het spel alleen vanuit de VM van de wereld binnen `OnInputReady`. Zie [CVRInput](/wasm/api/cvr-input/).

| Lid | Signatuur |
|---|---|
| `GetButtonDown` / `WasButtonDown` / `WasPressedThisFrame` / `WasReleasedThisFrame` | `(CVRButton) → bool` |
| `Movement` / `LastMovement` / `MovementDelta` | `static Vector3` |
| `Look` / `LastLook` / `LookDelta` | `static Vector2` |
| `InteractRight` / `InteractLeft` / `GripRight` / `GripLeft` (en de varianten `Last*` / `*Delta`) | `static float` |
| `SetButton` | `(CVRButton, bool state) → void` |
| `SetAllButtons` | `(CVRButton buttons) → void` |
| `SetMovement` / `SetLook` | `(Vector3) → void` / `(Vector2) → void` |
| `SetInteractRight/Left` / `SetGripRight/Left` | elk `(float) → void` |
| enum `CVRButton` (vlaggen, `ulong`) | `Jump`, `Sprint`, `InteractRight`, `InteractLeft`, `GripRight`, `GripLeft` |

`CVRCamera`, `CVRPlayerCamera` en `CVRPortableCamera` bestaan nog als CCK-stubs. In deze versies van de CCK en het spel zijn geen van hun leden gebonden, dus laat deze klassen buiten je script. Zie [CVRCamera](/wasm/api/cvr-camera/) voor meer informatie.

### `WasmScripting.ProxyExtensions`

| Lid | Signatuur |
|---|---|
| `IsDestroyed` (extensiemethode voor `object`) | `() → bool` (geeft true terug als een proxy van `UnityEngine.Object` naar een vernietigde asset verwijst) |

Wil de assistent iets aanroepen dat hier ontbreekt, laat hem dan controleren of de aanroep uit de standaard-API van UnityEngine of uit `WasmScripting` hierboven komt. Laat hem alleen code schrijven voor API's die hij kan terugvinden.

## Pagina's die de AI kan lezen

Geef de assistent de pagina's die bij je script passen.

| Pagina | Wat de AI er vindt |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | Alle hostfuncties van de importmodule `CVR`, per categorie. |
| `/wasm/api/unity-surface/` | De circa 280 bindings van Unity die daadwerkelijk beschikbaar zijn. |
| `/wasm/api/not-exposed/` | Wat de sandbox blokkeert. Zo voorkom je heen en weer vragen over bijvoorbeeld `File.WriteAllText`. |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`, `[ExternallyVisible]`, etc. |
| `/wasm/events/` | De exacte namen en signaturen van de gebeurtenissen uit de enum `ScriptEvent`. |
| `/wasm/permissions/` | Welke linker elk contenttype gebruikt en hoe de eigenaars- en scopecontroles werken. |
| `/wasm/world-permissions/` | `FileStorageApiAllowed`, `AccessUserIdentity`, etc. |
| `/wasm/unity-events-rewiring/` | Hoe `[ExternallyVisible]` werkt en wat er gebeurt als het ontbreekt. |
| `/wasm/serialization/` | Hoe `[WasmSerialized]` werkt, welke toestand alleen tijdens het uitvoeren bestaat en welke toestand wordt opgeslagen. |
| `/wasm/networking/` | De overloads van `Networking.SendMessage`, voorbeelden met `BufferWriter` en `BufferReader` en de verzendtypen. |
| `/wasm/api/buffer-reader-writer/` | De exacte syntaxis voor het schrijven en lezen van berichtbytes. AI-tools verzinnen hier weleens overloads. |
| `/wasm/errors-and-debugging/` | Elke validator-ID met de bijbehorende oplossing, en hoe je het logbestand van het spel leest als een script wel compileert maar niet werkt. |
| `/wasm/examples/` en `/wasm/examples/ports/` | Uitgewerkte voorbeelden, waaronder omzettingen van UdonSharp naar WASM. |

Kan je tool webpagina's lezen, laat hem dan deze URL's ophalen. Dat kan met WebFetch in Claude, grounding in Gemini of de webfunctie van ChatGPT. Zo baseert de assistent zich op de documentatie in plaats van op zijn trainingsgegevens.

## Instructies per tool

### Claude

Zet de randvoorwaarden in de projectinstructies en voeg daar een onderdeel ‘Bronnen’ met de URL's aan toe. Zet WebFetch aan en vraag Claude de pagina met bindings te lezen voordat hij vragen over de API beantwoordt.

Claude schrijft vaak XML-documentatiecommentaar van meerdere alinea's. Vraag om commentaar van hooguit één regel per keer, zonder docstrings of `<summary>`-blokken. Eén voorbeeld met `BufferWriter` en `BufferReader` is meestal genoeg om Claude die aanpak te laten volgen.

### Gemini

Neem de randvoorwaarden op in een Gem. Gemini valt sneller dan Claude terug op oplossingen als ‘Ik gebruik wel `System.Net.Http`’. Laat Gemini daarom om de paar gespreksbeurten opnieuw de openbare documentatie raadplegen. Grounding via de URL van de documentatie werkt daarvoor goed.

Gemini verwart de CVR-klasse `Player` soms met `VRCPlayerApi` uit VRChat en haalt dan hun methoden door elkaar. Controleer dat vroeg.

### ChatGPT (GPT-4o / o1 / o3 / 4.5)

Zet de randvoorwaarden in Custom Instructions of in een Project. De redeneermodellen (o1, o3) kunnen de tabel met berichttags goed opzetten. Laat ze precies beschrijven welke bytes er over het netwerk gaan voordat ze code schrijven. 4o werkt prima voor scripts in één bestand. Laat bij grotere ontwerpen met meerdere gedragingen eerst een plan maken.

### Ollama en lokale modellen

Zet de randvoorwaarden in `SYSTEM` in het Modelfile. Houd de tekst kort, want lokale modellen verliezen eerder de samenhang van de context. Voor meer dan een eenvoudig script kun je modellen met minder dan ongeveer 8 miljard parameters beter vermijden.

Splits groter werk op. Laat het model eerst bepalen welke delen van de API het nodig heeft, dan de code schrijven en daarna de code nalopen. Elke stap past in een kleiner contextvenster dan wanneer je alles tegelijk vraagt.

## Voorbeeldprompt voor je eigen opdracht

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

Laat het model vóór het schrijven opsommen welke bindings het wil gebruiken en op je bevestiging wachten. Daarmee vang je de meeste verzonnen API-aanroepen af.

## Veelgemaakte fouten van AI-assistenten

De meest voorkomende fout zonder foutmelding is een ontbrekend `[ExternallyVisible]` op de methode die een Button aanroept. De code ziet er goed uit, compileert en kan worden geüpload, maar klikken doet niets. Zoek in de code van de assistent elke methode op die aan `Button.onClick` gekoppeld is en controleer of ze het attribuut heeft.

`UnityEngine.Input.GetKey(...)` is alleen gebonden voor wereldscripts. Gebruik in props en avatars `CVR.CVRInput.GetButtonDown(CVRButton.X)` of lees de assen `CVRInput.Movement` en `Look` uit.

`System.IO.File`, `StreamReader` en `Path.Combine` zijn niet beschikbaar. Gebruik `WasmScripting.FileStorage` om gegevens blijvend op te slaan. Sommige assistenten verzinnen een hulpfunctie `FileStorage.WriteAllText`. Beschikbaar zijn `WriteFile(name, Span<byte>)` en een overload met een `offset`. Ook `HttpClient` en `UnityWebRequest` zijn niet gebonden. Voor HTTP gebruikt CVR een wereldrecht, beschreven op `/wasm/world-permissions/`.

Overal `async Task` gebruiken helpt niet, want de WASM-module draait op één thread. `async/await` werkt, maar levert geen parallelle uitvoering op. Workerthreads zijn niet beschikbaar. `UnityEngine.Object.Find` en `GameObject.Find` zijn gebonden, maar zijn traag tijdens het uitvoeren. Koppel de referenties liever in de Inspector.

AI-tools die VRChat en UdonSharp kennen, schrijven soms `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` of `SendCustomNetworkEvent`. Die werken hier niet. In [Van UdonSharp naar WASM](/wasm/udonsharp-mapping/) vind je de equivalenten. Ook `override void Interact()`, de interactiegebeurtenis van VRChat, bestaat niet in WASM. Koppel een `CVRInteractable` via een UnityEvent aan de methode en zet er `[ExternallyVisible]` op.

Assistenten denken soms dat `[WasmSerialized]` de toestand tussen methodeaanroepen bewaart. Het attribuut is bedoeld voor opslaan en laden. Bewaar de toestand tijdens het uitvoeren in gewone velden.

## Controlelijst voor je publiceert

1. De klasse is `public partial` en erft van `WasmScripting.WasmBehaviour`.
2. Elke methode die een persistente UnityEvent-listener aanroept, is `public` en heeft `[ExternallyVisible]`. De koppelingen in de Inspector gebruiken precies dezelfde namen als het script.
3. Het script importeert geen `System.IO`, `System.Net` of `System.Reflection.Emit` en leunt niet zwaar op `System.Threading.Tasks`.
4. Voor elke aanroep van de Unity- of CVR-API staat een overeenkomstig lid op `/wasm/api/cvr-bindings/` of `/wasm/api/unity-surface/`. Voor een snelle controle geef je de AI het script en de pagina's met bindings. Vraag hem elke aanroep te markeren die hij niet kan terugvinden.
5. Netwerkcode gebruikt `BufferWriter` en `BufferReader` en controleert bij ontvangst of `sender` overeenkomt met de verwachte afzender, bijvoorbeeld de gezaghebbende speler met het laagste netwerk-ID, de speler die de prop heeft gespawnd of een doel-ID.
6. `[WasmSerialized]` staat alleen op velden die behouden moeten blijven bij opslaan en laden. Tellers en arrays zoals selected[] hebben het attribuut niet nodig.
7. Het script bevat geen hardgecodeerde geheimen. Het dreigingsmodel is hetzelfde als bij Lua. Elke client ontvangt elke byte van je script.

## Als de AI vastloopt

Laat de assistent de CCK-stubs zien die op de pagina van elke binding worden genoemd, zoals `CVR.Player`. Daar staan de werkelijke methodesignaturen. Als dat niet helpt, vraag dan om een klein testprogramma dat alleen de twee of drie bindings gebruikt waarover je twijfelt. Upload dat programma. Hoe kleiner het script, hoe sneller je het probleem vindt.

Plak bij problemen met het doorgeven van gebeurtenissen de `[RewireUnityEvents]`-logregels van de build en laat de assistent ze lezen. Als een knop oplicht wanneer je hem aanwijst maar bij het klikken niets doet, vind je de oorzaak meestal daar.

Als een script compileert maar in het spel niet goed werkt, geef de AI dan het logbestand `Player.log` van het spel. In [de sectie voor AI-assistenten bij Compileerfouten en debuggen](/wasm/errors-and-debugging/#for-ai-assistants) staat hoe je te werk gaat, waar je het logbestand vindt en welke regels je moet zoeken.

Blijft een tool vastlopen, probeer dan een andere. Claude, Gemini en ChatGPT lopen tegen verschillende dingen aan. Een tweede blik helpt vaak om verder te komen.

## Zie ook

In [Snel aan de slag](/wasm/quickstart/) schrijf je met de hand een script. [Scripts schrijven](/wasm/authoring/) behandelt de hele levenscyclus. [Unity-gebeurtenissen omleiden](/wasm/unity-events-rewiring/) legt uit hoe `[ExternallyVisible]` werkt. [Toegangsrechten](/wasm/permissions/) beschrijft de linkers en de eigenaars- en scopecontroles. [Van UdonSharp naar WASM](/wasm/udonsharp-mapping/) helpt jou en de assistent als je van VRChat komt. In [Voorbeelden](/wasm/examples/) staan uitgewerkte scripts waar de assistent van kan leren.
