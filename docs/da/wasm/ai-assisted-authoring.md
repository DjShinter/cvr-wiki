---
title: "Scriptudvikling med AI"
description: "Sandboxens regler, en systemprompt til Claude, Gemini, ChatGPT eller en lokal Ollama-model og en tjekliste til WASM-scripts, der skal kunne kompileres og køre i CVR."
tags: [wasm, ai, authoring]
sourceHash: "74bbd85c48e0"
---

En AI-assistent kan skrive WASM-scripts til CVR, hvis du på forhånd gør det klart, hvad sandboxen tillader. Giv assistenten systemprompten og versionsoversigten over CVR's egne bindinger nedenfor, og kontrollér derefter koden med tjeklisten sidst på siden. Når et AI-genereret script fejler, skyldes det som regel, at en metode mangler `[ExternallyVisible]`, at assistenten bruger en fremgangsmåde fra VRChat, eller at et propscript eller avatarscript bruger kald, der kun virker i verdener.

WASM-scripts til CVR skrives i C# og kompileres med NativeAOT til et `.wasm`-modul, som CVR-klienten kører i [Wasmtime](https://wasmtime.dev). Værten stiller et lille, klart afgrænset API til rådighed, men AI-assistenter går ofte ud fra, at de har adgang til hele .NET's basisbibliotek (BCL). Derfor kan de skrive kode, som kompilerer i et almindeligt C#-projekt, men bliver afvist af validatoren under CCK-buildet eller kører uden synlig virkning.

## Markdown-sider som kildemateriale [#give-the-assistant-the-raw-pages]

Giv assistenten Markdown-udgaverne, da værktøjer til at hente websider ofte giver et resumé af den viste side og springer kodeblokkene over. Føj `.md` til en sides adresse (f.eks. https://cvr.wiki/wasm/api/cvr-input.md), eller brug https://cvr.wiki/wasm/llms-full.txt og https://cvr.wiki/wasm/api/llms-full.txt til hele sektioner og https://cvr.wiki/llms.txt til sideoversigten. Til propscripts er [vejledningen i scriptudvikling til props](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md) den korteste dækkende kilde. Den angiver præcis, hvilke medlemmer af Physics, Camera, Input og CVR's API'er der virker på props, og viser, hvordan et raycast kan laves på en prop.

## Systemprompt med sandboxens regler [#what-the-ai-must-understand-before-it-writes-a-line]

Indsæt teksten nedenfor som systemprompt i projektinstruktionerne i Claude, i konteksten for en Gem i Gemini, i Custom Instructions i ChatGPT eller under `SYSTEM` i en Ollama Modelfile.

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

## CVR's egne bindinger [#cvr-specific-binding-surface-snapshot]

> Oversigten gælder CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86), så kontrollér oplysningerne ved hver ny CCK-version. Unitys del af API'et fremgår af [bindingskataloget](/wasm/api/bindings-surface/), som markerer, hvilke typer der er forbeholdt verdener.

Størstedelen af API'et kommer fra Unity, og Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D og de øvrige typer virker som beskrevet i Unitys dokumentation. Undtagelsen er medlemmer, der er forbeholdt verdener, og som derfor ingen virkning har på props og avatarer. Tabellerne nedenfor dækker de klasser, CVR selv har tilføjet, og som derfor ikke står i Unitys dokumentation. Bed assistenten bruge Unitys dokumentation til de øvrige typer.

Tabellerne giver et kort overblik over, hvilke medlemmer der findes, hvad de tager imod, og hvad de returnerer. De enkelte API-sider går i dybden med medlemmerne, så giv assistenten de relevante links, før den skal skrive mere kompleks kode.

### Basisklasse og kørselsfunktioner i navnerummet `WasmScripting` [#wasmscripting-namespace-base-behaviour-and-runtime-services]

WASM-scripts arver fra basisklassen `WasmBehaviour`.

| Medlem | Signatur | Bemærkninger |
|---|---|---|
| `[ExternallyVisible]` (metodeattribut) | ingen | Alle offentlige metoder, som en fast hændelseslytter i en UnityEvent eller `TriggerScriptEvent` kalder, skal have attributten, ellers har kaldet ingen virkning. |
| `[WasmSerialized]` (feltattribut) | ingen | Bevarer feltets værdi, når indholdet gemmes og indlæses. Tilstand mellem callbacks hører til i almindelige felter. |

`Networking` formidler beskeder mellem klienter, der kører det samme indhold, og er tilgængelig i verdener, på props og på avatarer. Kaldene virker også i avatarscripts, fordi de ikke udfører adgangskontrol.

| Medlem | Signatur |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (hændelse med mulighed for at tildele en delegat) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (pladsholder i det aktuelle klientbuild, som ikke returnerer nogen spiller. Brug mønstret med det [laveste netværks-id](/wasm/networking/#authority-patterns) til at vælge en spiller) |
| `Ping` | egenskab af typen `int` |
| `GetServerStartTime` | `() → long` (Unix-tid i millisekunder) |
| `GetServerUptime` | `() → long` (ms) |
| `SendType` | enumtype med værdierne `Unreliable`, `UnreliableSequenced`, `Reliable` (ved de to første er der ingen garanti for levering) |

`BufferWriter` (en klasse, der implementerer `IDisposable`) pakker dataene i en besked som bytes, og `BufferReader` (en `ref struct`) pakker dem ud igen. Se [BufferReader og BufferWriter](/wasm/api/buffer-reader-writer/) for en fuld API-reference.

| Medlem | Signatur |
|---|---|
| Konstruktør for `BufferWriter` | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`, `(T? value)`, `(ReadOnlySpan<T> value)`, `(T[] value)`, hvor `T : unmanaged` |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`, `(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| Konstruktør for `BufferReader` | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`, `(out T? value)`, `(out ReadOnlySpan<T> value)`, `(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`, `(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

`FileStorage` fungerer omtrent som et nøgle-værdi-lager og er forbeholdt verdener med tilladelsen `WorldPermissions.FileStorageApiAllowed`. Spillet gemmer filerne i `ChilloutVR/WorldData/<worldId>/LocalStorage/` under mappen til lokale programdata. I det aktuelle klientbuild kræver det desuden `FileStorageReadRawFiles` at oprette en fil. `ReadFile` kaster en undtagelse, hvis filen ikke findes, og `WriteFile` føjer dataene til slutningen af hele filen, hvis forskydningen er større end 0. Se [Fillager](/wasm/file-storage/) for nærmere oplysninger.

| Medlem | Signatur |
|---|---|
| `ReadFile` | `(string fileName) → CVRFile` / `(string fileName, int offset, int length) → CVRFile` |
| `WriteFile` | `(string fileName, Span<byte> bytes) → void` / `(string fileName, Span<byte> bytes, int offset) → void` |
| `DeleteFile` | `(string fileName) → void` |
| `RenameFile` | `(string oldFileName, string newFileName) → void` |
| `FileExists` | `(string fileName) → bool` |
| `GetFiles` | `() → string[]` |
| `GetFileSize` | `(string fileName) → int` |
| `GetTotalSize` / `GetTotalCapacity` | `() → long` / `() → long` |

Med `WorldPermissions` kan et script bede brugeren om tilladelser under kørsel.

| Medlem | Signatur |
|---|---|
| `CurrentPermissions` | statisk `WorldPermissions` (de tilladelser, der er givet på det tidspunkt) |
| `Request` | `static (WorldPermissions permissions) → void` (én gang pr. session) |
| Felterne `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (standardværdi 4 MB) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

`WasmUtils` oplyser, hvilken kontekst scriptet kører i. Betydningen af de enkelte kontekster fremgår af `/wasm/permissions/`.

| Medlem | Signatur |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, som fastlægges under build af præprocessorsymbolet `CVR_SCRIPTING_CONTEXT_*` og kan aflæses uden kald til værten) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / GameInternal / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (i verdener `Any`, på props `Self` hos spilleren, der spawnede proppen, og `Other` hos de øvrige spillere. På avatarer `None` i det aktuelle klientbuild) |

### Spillets API i navnerummet `CVR` [#cvr-namespace-game-side-surface]

Den statiske klasse `LocalPlayer` repræsenterer spilleren, der kører klienten, og er tilgængelig i verdener og på props. På avatarer virker kun medlemmerne uden adgangskontrol, nemlig `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` og læsemetoderne i `CharacterController`.

| Medlem | Signatur |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (kameraet skal høre til scriptets eget indhold) |
| `Respawn` | `() → void` |

Den statiske klasse `LocalPlayer.CharacterController` styrer den lokale spillers bevægelse og fysik. Alle ca. 140 medlemmer fremgår af [referencen for LocalPlayer.CharacterController](/wasm/api/character-controller/).

| Medlem | Signatur |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)`. Findes også i en overbelastning uden rotation |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | se referencesiden |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| Læse- og skrivemetoder til indstillinger for gang, flyvning, svømning, hop, tyngdekraft og underlag | `GetMaxWalkSpeed()`, `SetJumpImpulse(float)`, `SetOverrideGravity(...)`, ... |

`Player` refererer enten til den lokale spiller eller til en anden spiller.

| Medlem | Signatur |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string` (kræver `AccessUserIdentity`) |
| `GetUsername` | `() → string` (kræver ingen tilladelse) |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (begge kaster `NotImplementedException` i det aktuelle klientbuild) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

`Avatar`, `Prop` og `Portal` refererer til brugerindhold, og metoderne til opslag følger navnemønstret `Get*()`.

| Medlem | Avatar | Prop | Portal |
|---|---|---|---|
| `GetAllAvatars` / `GetAllProps` (statiske) | `() → Avatar[]` | `() → Prop[]` | findes ikke |
| `GetCurrentAvatar` / `GetCurrentProp` (statiske) | `() → Avatar` | `() → Prop` | findes ikke |
| `GetWearer` / `GetSpawner` | `() → Player` | `() → Player` | egenskab `Spawner → Player` |
| `GetName` / `GetContentId` | begge `() → string` | begge `() → string` | findes ikke |
| `GetRootObject` / `GetRootTransform` | `() → GameObject` / `() → Transform` | samme | egenskaberne `RootObject` / `RootTransform` |
| `GetPosition` / `SetPosition` | findes ikke | findes ikke | `() → Vector3` / `(Vector3) → void` |
| `GetRotation` / `SetRotation` | findes ikke | findes ikke | `() → Quaternion` / `(Quaternion) → void` |
| `IsAnchored` | findes ikke | findes ikke | `() → bool` |
| `Destroy` | findes ikke | `() → void` | findes ikke |
| `SetCollisionExcludeLayers` | `(LayerMask) → void` | `(LayerMask) → void` | findes ikke |
| `GetCollisionExcludeLayers` / `ResetCollisionExcludeLayers` | begge | begge | findes ikke |

`AvatarPoint` angiver en spillers synsposition eller stemmeposition. Synspositionen ligger under avatarens hovedknogle i hierarkiet, så dens fremadretning følger knoglen og kan afvige fra kameraets. Brug `Camera.main` til at bestemme sigteretningen for et sigtekorn. Se afsnittet [AvatarPoint under CVR-værtsfunktioner](api/cvr-bindings.md#avatarpoint).

| Medlem | Signatur |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World` refererer til den aktuelle verden og er forbeholdt verdensscripts. I det aktuelle klientbuild kaster alle medlemmer `NotImplementedException`. Undlad derfor at kalde dem, medmindre scriptet håndterer undtagelsen.

| Medlem | Signatur |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | egenskaber af typen `string` |

Den statiske klasse `WorldSettings` er forbeholdt verdener.

| Medlem | Signatur |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

Den statiske klasse `CVRInput` giver adgang til spillerens input for alle indholdstyper. Spillet anvender kun ændringer via `Set*`, når kaldet sker i `OnInputReady` i verdens virtuelle maskine. Se [CVRInput](/wasm/api/cvr-input/).

| Medlem | Signatur |
|---|---|
| `GetButtonDown` / `WasButtonDown` / `WasPressedThisFrame` / `WasReleasedThisFrame` | `(CVRButton) → bool` |
| `Movement` / `LastMovement` / `MovementDelta` | `static Vector3` |
| `Look` / `LastLook` / `LookDelta` | `static Vector2` |
| `InteractRight` / `InteractLeft` / `GripRight` / `GripLeft` (og varianterne `Last*` / `*Delta`) | `static float` |
| `SetButton` | `(CVRButton, bool state) → void` |
| `SetAllButtons` | `(CVRButton buttons) → void` |
| `SetMovement` / `SetLook` | `(Vector3) → void` / `(Vector2) → void` |
| `SetInteractRight/Left` / `SetGripRight/Left` | `(float) → void` for hver |
| Enumtypen `CVRButton` (flag, `ulong`) | `Jump`, `Sprint`, `InteractRight`, `InteractLeft`, `GripRight`, `GripLeft` |

CCK har stadig stubklasserne `CVRCamera`, `CVRPlayerCamera` og `CVRPortableCamera`. Den aktuelle CCK-version og det aktuelle klientbuild binder ingen af deres medlemmer, så undlad at bruge klasserne. Se [CVRCamera](/wasm/api/cvr-camera/) for nærmere oplysninger.

### `WasmScripting.ProxyExtensions` [#wasmscriptingproxyextensions]

| Medlem | Signatur |
|---|---|
| `IsDestroyed` (udvidelsesmetode til `object`) | `() → bool` (returnerer true, når en proxy for `UnityEngine.Object` peger på et asset, der er blevet destrueret) |

Her slutter oversigten over CVR's egne bindinger. Øvrige kald skal komme fra det almindelige UnityEngine-API eller de viste dele af `WasmScripting`. Bed assistenten om kun at skrive kald, den kan finde i de relevante referencer.

## Referencer til assistenten [#urls-to-feed-the-ai-or-have-it-fetch]

Siderne nedenfor giver assistenten den kontekst, der er mest relevant for scriptarbejdet.

| Side | Indhold |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | Samtlige værtsfunktioner i importmodulet `CVR`, grupperet efter funktion. |
| `/wasm/api/unity-surface/` | De ca. 280 bindinger, der giver scripts adgang til en del af Unitys API. |
| `/wasm/api/not-exposed/` | De API'er, sandboxen afviser, så du undgår at skulle afklare flere gange, hvorfor f.eks. `File.WriteAllText` ikke virker. |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`, `[ExternallyVisible]` og de øvrige attributter. |
| `/wasm/events/` | Nøjagtige hændelsesnavne og signaturer fra enumtypen `ScriptEvent`. |
| `/wasm/permissions/` | Fordelingen af bindinger mellem verdenslinkeren og proplinkeren samt adgangskontrol ud fra ejerkontekst og adgangsområde. |
| `/wasm/world-permissions/` | `FileStorageApiAllowed`, `AccessUserIdentity` og de øvrige tilladelser. |
| `/wasm/unity-events-rewiring/` | En fuld gennemgang af `[ExternallyVisible]`, også af, hvad der sker, når attributten mangler. |
| `/wasm/serialization/` | Virkningen af `[WasmSerialized]` og forskellen på tilstand under kørsel og den tilstand, der gemmes. |
| `/wasm/networking/` | Overbelastninger af `Networking.SendMessage`, eksempler på brug af `BufferWriter` og `BufferReader` samt de forskellige måder at sende beskeder på. |
| `/wasm/api/buffer-reader-writer/` | Den nøjagtige syntaks til at pakke data og pakke dem ud igen, så assistenten kan slå de faktiske overbelastninger op. |
| `/wasm/errors-and-debugging/` | Alle validatorens fejl-id'er og tilhørende løsninger samt hjælp til at læse spillets log, når et script kompilerer, men fejler under kørsel. |
| `/wasm/examples/` og `/wasm/examples/ports/` | Gennemarbejdede eksempler, herunder porteringer fra UdonSharp til WASM. |

Hvis værktøjet kan hente kilder på nettet (Claude med WebFetch, Gemini med kildeopslag eller ChatGPT med websøgning), så bed det hente siderne, så det har dokumentationen at gå ud fra. Det mindsker afhængigheden af træningsdataene.

## Anvisninger for de enkelte værktøjer [#tool-specific-notes]

### Claude [#claude]

Projektinstruktionerne egner sig til systemprompten. Tilføj adresserne i et referenceafsnit samme sted, og slå WebFetch til, så du kan bede Claude læse bindingskataloget, før den svarer på spørgsmål om API'et.

Claude har tendens til at skrive XML-dokumentationskommentarer på flere afsnit, så bed den begrænse hver kommentar til én linje og udelade både dokumentationsstrenge og `<summary>`-blokke. Når Claude har set et eksempel med `BufferWriter` og `BufferReader`, bruger den som regel de to typer korrekt.

### Gemini [#gemini]

En Gem kan rumme systemprompten, men Gemini falder hurtigere end Claude tilbage på løsninger som `System.Net.Http`. Bed derfor Gemini slå op i dokumentationen igen efter nogle få beskeder. Adresserne på de offentlige dokumentationssider fungerer som kilder til opslagene.

Gemini kan forveksle CVR's `Player` med VRChats `VRCPlayerApi` og blande metodernes navne sammen, så kontrollér tidligt, at den bruger metoder fra den rigtige klasse.

### ChatGPT (GPT-4o / o1 / o3 / 4.5) [#chatgpt-gpt-4o--o1--o3--45]

Læg reglerne i Custom Instructions eller i et Project. Modellerne o1 og o3 er gode til at planlægge tabellen over beskedtyper og deres mærkebytes, så bed dem beskrive netværksformatet, før de skriver koden. 4o fungerer fint til scripts i én fil. Ved større løsninger med flere scriptkomponenter hjælper det at lade modellen lægge en plan først.

### Ollama og lokale modeller [#ollama--local-models]

Læg reglerne under `SYSTEM` i din Modelfile, og hold teksten kort, fordi lokale modeller hurtigere mister overblikket over konteksten. Vælg en model med mindst ca. 8 milliarder parametre, hvis du skal skrive andet end et helt enkelt script.

Del større opgaver op i etaper, så modellen kan nøjes med et mindre kontekstvindue til hver del. Få først modellen til at planlægge, hvilke dele af API'et der skal bruges, derefter til at skrive koden og til sidst til at gennemgå den.

## Skabelon til en brugerbesked [#a-user-message-prompt-template]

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

Bed modellen angive, hvilke bindinger den vil bruge, og vente på din godkendelse, så du kan opdage de fleste opdigtede API'er, før den skriver koden.

## Hyppige fejl i AI-genereret kode [#common-pitfalls-ai-assistants-fall-into]

Den hyppigste fejl uden fejlmeddelelse opstår, når den metode, en Button er knyttet til, mangler `[ExternallyVisible]`. Koden ser korrekt ud og kan både kompileres og uploades, men et tryk på knappen har ingen virkning. Find alle metoder i den genererede kode, som `Button.onClick` peger på, og kontrollér, at de har attributten.

Kun verdensscripts har en binding til `UnityEngine.Input.GetKey(...)`. Brug `CVR.CVRInput.GetButtonDown(CVRButton.X)` til props og avatarer, eller aflæs akserne `CVRInput.Movement` og `Look`.

`System.IO.File`, `StreamReader` og `Path.Combine` er utilgængelige, så brug `WasmScripting.FileStorage` til vedvarende lagring. Nogle assistenter opfinder en hjælpefunktion ved navn `FileStorage.WriteAllText`, selv om skrivning sker med `WriteFile(name, Span<byte>)` eller overbelastningen med `offset`. Bindingskoden omfatter heller ingen af typerne `HttpClient` og `UnityWebRequest`. CVR har sit eget HTTP-API, som kræver den verdenstilladelse, der beskrives på `/wasm/world-permissions/`.

Gæstens kode kører på én tråd, så udbredt brug af `async Task` giver ingen gevinst. `async/await` virker stadig, men kørslen bliver ikke parallel, og arbejdstråde er utilgængelige. Der er bindinger til `UnityEngine.Object.Find` og `GameObject.Find` under kørsel, men de opslag er langsomme og bør undgås. Brug helst referencer, du har tildelt i Inspector.

AI-værktøjer, der er trænet på VRChats UdonSharp, kan foreslå `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` eller `SendCustomNetworkEvent`, som alle hører til VRChat. [Fra UdonSharp til WASM](/wasm/udonsharp-mapping/) viser, hvordan koden kan porteres. Det gælder også VRChats interaktionshændelse `override void Interact()`, som WASM ikke har. Knyt en `CVRInteractable` til metoden med en UnityEvent, og giv metoden attributten `[ExternallyVisible]`.

AI-assistenter kan også tro, at `[WasmSerialized]` bevarer tilstanden mellem metodekald, men attributten har kun betydning, når indholdet gemmes og indlæses. Brug almindelige felter til tilstand under kørsel.

## Tjekliste før udgivelse [#verification-checklist-before-you-ship]

1. Kontrollér, at klassen er erklæret som `public partial` og arver fra `WasmScripting.WasmBehaviour`.
2. Kontrollér, at alle metoder, som faste hændelseslyttere i UnityEvents kalder, er `public` og har `[ExternallyVisible]`. Sammenhold navnene i Inspector med navnene i scriptet, så de stemmer nøjagtigt overens.
3. Kontrollér, at koden hverken importerer `System.IO`, `System.Net` eller `System.Reflection.Emit` eller bruger tunge konstruktioner med `System.Threading.Tasks`.
4. Slå alle kald til Unitys og CVR's API'er op på `/wasm/api/cvr-bindings/` eller `/wasm/api/unity-surface/`. Som en hurtig stikprøve kan du give assistenten både scriptet og bindingssiderne og bede den markere de kald, den ikke kan finde på siderne.
5. Kontrollér, at netværkskoden bruger `BufferWriter` og `BufferReader`, og at den ved modtagelse kontrollerer `sender` mod den forventede afsender. Det kan f.eks. være den styrende spiller med det laveste netværks-id, spilleren, der spawnede proppen, eller spilleren med et bestemt id.
6. Brug kun `[WasmSerialized]` på felter, hvis værdier faktisk skal bevares, når indholdet gemmes og indlæses. Lad tællere og arrays som selected[] være almindelige felter.
7. Fjern eventuelle hemmeligheder, der står direkte i koden. Ligesom ved Lua sendes hver byte af dit script til alle klienter, så trusselsmodellen er den samme.

## Hvad gør du, hvis assistenten ikke kan løse problemet? [#what-to-do-when-the-ai-is-stuck]

Vis assistenten de stubklasser fra CCK, som bindingssiderne henviser til, f.eks. `CVR.Player`, så den kan læse de faktiske metodesignaturer. Hvis det ikke er nok, så bed assistenten om et lille testscript med kun de to eller tre bindinger, du er i tvivl om, og upload scriptet. Jo mindre scriptet er, desto hurtigere er fejlen at finde.

Hvis hændelserne ikke når frem til scriptet, så indsæt buildets loglinjer mærket `[RewireUnityEvents]`, så assistenten kan gennemgå dem. Bliver en knap fremhævet, når markøren er over den, uden at et tryk udløser noget, fremgår årsagen som regel af de linjer.

Hvis scriptet kompilerer, men opfører sig forkert i spillet, så giv assistenten spillets `Player.log`. [Afsnittet om AI-assistenter under kompileringsfejl og fejlfinding](/wasm/errors-and-debugging/#for-ai-assistants) gennemgår fremgangsmåden, viser, hvor loggen ligger, og angiver, hvilke linjer du skal søge efter.

Prøv en anden assistent, hvis problemet fortsætter. Claude, Gemini og ChatGPT har forskellige svagheder, så en gennemgang med en anden assistent kan ofte hjælpe dig videre.

## Relaterede sider [#see-also]

[Introduktionen til WASM](/wasm/quickstart/) viser, hvordan du skriver et script i hånden, mens [Scriptudvikling](/wasm/authoring/) dækker hele forløbet. [Omlægning af Unity-hændelser](/wasm/unity-events-rewiring/) gennemgår, hvordan `[ExternallyVisible]` virker fra opsætning til kørsel, og [Tilladelser](/wasm/permissions/) beskriver fordelingen af bindinger mellem linkerne samt kontrollen af ejerkontekst og adgangsområde. [Fra UdonSharp til WASM](/wasm/udonsharp-mapping/) hjælper både dig og assistenten med at portere kode fra VRChat, og [Eksempler](/wasm/examples/) viser fremgangsmåder, assistenten kan lære af.
