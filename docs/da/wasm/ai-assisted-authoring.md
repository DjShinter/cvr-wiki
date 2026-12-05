---
title: "Skriv scripts med AI"
description: "Få Claude, Gemini, ChatGPT eller en lokal Ollama-model til at skrive CVR WASM-scripts, der kan kompileres og køres. Her får du sandboxens regler, en systemprompt, du kan kopiere, og en tjekliste."
tags: [wasm, ai, authoring]
sourceHash: "f7555d36c612"
---

AI-assistenter kan skrive WASM-scripts til CVR, hvis du først fortæller dem, hvad sandboxen tillader. Giv assistenten systemprompten nedenfor og oversigten over CVR's eget API. Kontrollér derefter dens kode med tjeklisten længere nede. Fejlene går ofte igen. En metode mangler `[ExternallyVisible]`, assistenten skriver kode til VRChat, eller den bruger kald i et prop- eller avatarscript, der kun virker i verdener.

CVR's WASM-scripts er skrevet i C#. NativeAOT kompilerer dem til et `.wasm`-modul, der kører i [Wasmtime](https://wasmtime.dev) i CVR-klienten. Værten stiller et lille, afgrænset API til rådighed. AI-assistenter regner ofte med at have adgang til hele .NET BCL og skriver kode, der kan kompileres i et almindeligt C#-projekt, men som CCK's validator afviser, eller som ikke gør noget under kørsel.

## Giv assistenten siderne i Markdown

Værktøjer til at hente websider returnerer ofte et resumé af den viste side og udelader kodeblokkene. Giv derfor assistenten Markdown-udgaverne. Føj `.md` til sidens adresse (f.eks. https://cvr.wiki/wasm/api/cvr-input.md), eller giv den https://cvr.wiki/wasm/llms-full.txt og https://cvr.wiki/wasm/api/llms-full.txt for hele afsnit og https://cvr.wiki/llms.txt for oversigten over siderne. Til et prop-script er [Guiden til scripting på props](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md) den korteste vej til de oplysninger, assistenten skal bruge. Den viser, hvilke medlemmer af Physics, Camera, Input og CVR's API'er der virker, og giver et eksempel på et raycast, der virker på props.

## Det skal assistenten vide, før den skriver kode

Indsæt teksten nedenfor i systemprompten. Brug projektinstruktionerne i Claude, konteksten i en Gem i Gemini, Custom Instructions i ChatGPT eller `SYSTEM` i en Ollama Modelfile.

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

## Oversigt over CVR's egne bindinger

> Oversigten gælder CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86). Kontrollér den igen, hver gang der kommer en ny CCK-version. [Bindingskataloget](/wasm/api/bindings-surface/) viser Unity-typerne og markerer dem, der kun virker i verdener.

Det meste af API'et kommer fra Unity. Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D og de øvrige typer virker som beskrevet i Unitys dokumentation, bortset fra at medlemmer, der kun virker i verdener, intet gør på props og avatarer. Oversigten nedenfor dækker de klasser, CVR selv har tilføjet. Bed assistenten bruge Unitys dokumentation til resten.

Tabellerne viser, hvilke medlemmer der findes, hvilke argumenter de tager, og hvad de returnerer. Giv assistenten et link til dokumentationen for det enkelte API, før du beder den skrive noget mere omfattende.

### Navnerummet `WasmScripting` med basisklasse og funktioner til brug under kørsel

`WasmBehaviour` er basisklassen for dine scripts.

| Medlem | Signatur | Bemærkninger |
|---|---|---|
| `[ExternallyVisible]` (attribut på metoder) | ingen | Påkrævet på alle offentlige metoder, som en fast Unity-hændelseslytter eller `TriggerScriptEvent` kalder. Uden attributten gør kaldet ingenting. |
| `[WasmSerialized]` (attribut på felter) | ingen | Bevarer feltets værdi, når du gemmer og indlæser. Brug almindelige felter til tilstand mellem tilbagekald. |

`Networking` sender beskeder mellem klienter, der kører det samme indhold. Det virker i verdener og på props og avatarer. Ingen af kaldene udfører adgangskontrol, så de virker også i avatarscripts.

| Medlem | Signatur |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (hændelse, som du kan tildele en delegat) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (pladsholder i det aktuelle spilbuild, som ikke returnerer en rigtig spiller. Vælg spilleren med det [laveste netværks-id](/wasm/networking/#authority-patterns) i stedet) |
| `Ping` | egenskab af typen `int` |
| `GetServerStartTime` | `() → long` (Unix-tid i ms) |
| `GetServerUptime` | `() → long` (ms) |
| `SendType` | enumtype med værdierne `Unreliable`, `UnreliableSequenced`, `Reliable` (de to første leveres begge uden garanti) |

`BufferWriter` (en klasse, `IDisposable`) og `BufferReader` (en `ref struct`) pakker beskeder som bytes og pakker dem ud igen. Se den fulde reference under [BufferReader og BufferWriter](/wasm/api/buffer-reader-writer/).

| Medlem | Signatur |
|---|---|
| Konstruktør til `BufferWriter` | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`, `(T? value)`, `(ReadOnlySpan<T> value)`, `(T[] value)`, hvor `T : unmanaged` |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`, `(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| Konstruktør til `BufferReader` | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`, `(out T? value)`, `(out ReadOnlySpan<T> value)`, `(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`, `(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

`FileStorage` fungerer omtrent som et lager med nøgler og værdier. Det virker kun i verdener og kræver `WorldPermissions.FileStorageApiAllowed`. Filerne ligger i `ChilloutVR/WorldData/<worldId>/LocalStorage/` under mappen til lokale programdata. I det aktuelle spilbuild kræver oprettelse af filer også `FileStorageReadRawFiles`. `ReadFile` kaster en undtagelse, hvis filnavnet ikke findes, og `WriteFile` med en forskydning større end 0 skriver til sidst i filen. Se [Fillager](/wasm/file-storage/) for flere detaljer.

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

`WorldPermissions` beder brugeren om tilladelser under kørsel.

| Medlem | Signatur |
|---|---|
| `CurrentPermissions` | statisk `WorldPermissions` (de aktuelt tildelte tilladelser) |
| `Request` | `static (WorldPermissions permissions) → void` (én gang pr. session) |
| Felterne `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (standardværdi 4 MB) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

`WasmUtils` fortæller scriptet, hvilken kontekst det kører i. På `/wasm/permissions/` kan du se, hvad hver kontekst betyder.

| Medlem | Signatur |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, fastlagt under build af symbolet `CVR_SCRIPTING_CONTEXT_*` uden kald til værten) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / GameInternal / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (verdener giver `Any`, props giver `Self` hos spilleren, der spawnede proppen, og `Other` hos andre. Avatarer giver `None` i det aktuelle spilbuild) |

### Navnerummet `CVR` med adgang til spillet

`LocalPlayer` (statisk) er spilleren på den aktuelle klient. Klassen er tilgængelig i verdener og på props. På avatarer virker kun de medlemmer, der ikke udfører adgangskontrol. Det gælder `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` og læsemetoderne i `CharacterController`.

| Medlem | Signatur |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (kameraet skal være en del af dit indhold) |
| `Respawn` | `() → void` |

`LocalPlayer.CharacterController` (statisk) styrer den lokale spillers bevægelse og fysik. Du finder alle de ca. 140 medlemmer under [LocalPlayer.CharacterController](/wasm/api/character-controller/).

| Medlem | Signatur |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)` og en overbelastning uden rotation |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | se referencesiden |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| Læs og ændr indstillinger for gang, flyvning, svømning, hop, tyngdekraft og underlag | `GetMaxWalkSpeed()`, `SetJumpImpulse(float)`, `SetOverrideGravity(...)`, ... |

`Player` er en reference til den lokale spiller eller en anden spiller.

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
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (kaster `NotImplementedException` i dette build) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

`Avatar`, `Prop` og `Portal` er referencer til brugerindhold. Du slår oplysninger op med metoder, hvis navne følger mønstret `Get*()`.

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

`AvatarPoint` er en spillers synspunkt eller stemmepunkt. Synspunktet ligger under avatarens hovedknogle i hierarkiet. Retningen fremad følger derfor hovedknoglen og kan afvige fra kameraets retning. Brug `Camera.main` til at sigte med sigtekornet. Se afsnittet [AvatarPoint under CVR-værtsfunktioner](api/cvr-bindings.md#avatarpoint).

| Medlem | Signatur |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World` er en reference til den aktuelle verden og er kun tilgængelig i verdener. Alle medlemmer kaster `NotImplementedException` i det aktuelle spilbuild, så håndtér undtagelsen eller undlad at bruge dem.

| Medlem | Signatur |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | egenskaber af typen `string` |

`WorldSettings` er statisk og virker kun i verdener.

| Medlem | Signatur |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

`CVRInput` (statisk) giver adgang til spillerens input i alle indholdstyper. Ændringer med `Set*` når kun frem til spillet, hvis de foretages i `OnInputReady` i verdens virtuelle maskine. Se [CVRInput](/wasm/api/cvr-input/).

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

`CVRCamera`, `CVRPlayerCamera` og `CVRPortableCamera` findes stadig som stubklasser i CCK, men deres medlemmer har ingen bindinger i denne version af CCK og spillet. Undlad derfor at bruge dem (se [CVRCamera](/wasm/api/cvr-camera/)).

### `WasmScripting.ProxyExtensions`

| Medlem | Signatur |
|---|---|
| `IsDestroyed` (udvidelsesmetode på `object`) | `() → bool` (returnerer true, hvis en proxy for `UnityEngine.Object` peger på et destrueret asset) |

Det er hele CVR's egen grænseflade. Øvrige kald skal komme fra det almindelige UnityEngine eller de viste dele af `WasmScripting`. Bed assistenten udelade kald, den ikke kan finde dér.

## Adresser, du kan give assistenten

Giv assistenten de sider, der passer til det script, du vil skrive.

| Side | Hvad assistenten får ud af den |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | Alle værtsfunktioner i importmodulet `CVR`, opdelt efter kategori. |
| `/wasm/api/unity-surface/` | Den del af Unitys API, du har adgang til, med ca. 280 bindinger. |
| `/wasm/api/not-exposed/` | Det, sandboxen afviser. Det sparer dig for flere omgange med spørgsmål om, hvorfor f.eks. `File.WriteAllText` ikke virker. |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`, `[ExternallyVisible]` og de øvrige attributter. |
| `/wasm/events/` | De præcise navne og signaturer for hændelser fra enumtypen `ScriptEvent`. |
| `/wasm/permissions/` | Forskellen på linkerne og kontrollen af ejer og adgangsområde. |
| `/wasm/world-permissions/` | `FileStorageApiAllowed`, `AccessUserIdentity` og de øvrige tilladelser. |
| `/wasm/unity-events-rewiring/` | Hvordan `[ExternallyVisible]` virker, og hvad der sker, hvis attributten mangler. |
| `/wasm/serialization/` | Hvordan `[WasmSerialized]` virker, og forskellen på tilstand under kørsel og gemt tilstand. |
| `/wasm/networking/` | Overbelastninger af `Networking.SendMessage`, brug af `BufferWriter` og `BufferReader` samt måder at sende beskeder på. |
| `/wasm/api/buffer-reader-writer/` | Den præcise syntaks til at pakke data og pakke dem ud igen, så assistenten kan undgå at opfinde overbelastninger. |
| `/wasm/errors-and-debugging/` | Alle validatorens fejl-id'er med løsninger, og hvordan du læser spillets log, når et script kan kompileres, men fejler. |
| `/wasm/examples/` og `/wasm/examples/ports/` | Gennemarbejdede eksempler, bl.a. omskrivninger fra UdonSharp til WASM. |

Hvis dit værktøj kan slå op på nettet (Claude med WebFetch, Gemini med grounding eller ChatGPT med websøgning), så bed det hente siderne og bruge dem som kilde.

## Bemærkninger til de enkelte værktøjer

### Claude

Brug projektinstruktionerne til systemprompten, og tilføj adresserne som et referenceafsnit samme sted. Slå WebFetch til, og bed Claude læse bindingskataloget, før den besvarer spørgsmål om API'et.

Claude skriver let flere afsnit med XML-dokumentationskommentarer. Bed den holde hver kommentar på én linje og udelade docstrings og `<summary>`-blokke. Ét eksempel med `BufferWriter` og `BufferReader` er som regel nok til, at den kan bruge dem korrekt.

### Gemini

Du kan lægge reglerne i en Gem. Gemini falder dog hurtigere end Claude tilbage på løsninger som `System.Net.Http`, så bed den med jævne mellemrum om at slå op i dokumentationen igen. Du kan bruge adresserne på de offentlige dokumentationssider som kilder til grounding.

Gemini forveksler nogle gange CVR's `Player` med VRChats `VRCPlayerApi` og blander deres metoder sammen. Fang det, inden den skriver videre.

### ChatGPT (GPT-4o / o1 / o3 / 4.5)

Læg reglerne i Custom Instructions eller i et Project. Modellerne o1 og o3 er gode til at planlægge tabellen over beskedtyper. Bed dem beskrive byteformatet, før de skriver kode. 4o fungerer fint til scripts i én fil. Hvis dit script har flere komponenter, så få modellen til at lægge en plan først.

### Ollama og lokale modeller

Læg reglerne i `SYSTEM` i din Modelfile, og hold dem korte. Lokale modeller mister hurtigere overblikket over konteksten. Til andet end helt enkle scripts bør du undgå modeller med under ca. 8 milliarder parametre.

Del større opgaver op i flere omgange. Planlæg først, hvilke dele af API'et du skal bruge, skriv derefter koden, og gennemgå den til sidst. Modellen skal holde styr på mindre kontekst pr. omgang, når du deler arbejdet op.

## Skabelon til din besked til assistenten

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

Bed modellen oplyse, hvilke bindinger den vil bruge, og vente på din godkendelse. Så kan du fange de fleste opdigtede API'er, før den skriver koden.

## Typiske fejl i kode fra AI-assistenter

Den hyppigste fejl, der ikke giver en fejlmeddelelse, er en metode til en Button, som mangler `[ExternallyVisible]`. Koden ser rigtig ud, kompilerer og kan uploades, men der sker intet, når du trykker på knappen. Find alle metoder, som `Button.onClick` er koblet til, og kontrollér, at de har attributten.

`UnityEngine.Input.GetKey(...)` er kun bundet til verdensscripts. På props og avatarer kan du bruge `CVR.CVRInput.GetButtonDown(CVRButton.X)` eller aflæse akserne `CVRInput.Movement` og `Look`.

`System.IO.File`, `StreamReader` og `Path.Combine` er ikke tilgængelige. Brug `WasmScripting.FileStorage` til vedvarende lagring. Nogle assistenter opfinder hjælpefunktionen `FileStorage.WriteAllText`, selv om API'et kun har `WriteFile(name, Span<byte>)` og en overbelastning med `offset`. Linkeren har heller ingen binding til `HttpClient` eller `UnityWebRequest`. CVR's HTTP-adgang kræver en verdenstilladelse, som er beskrevet på `/wasm/world-permissions/`.

Det hjælper ikke at sætte `async Task` på det hele, for gæstens kode kører på én tråd. `async/await` virker, men giver ingen parallel kørsel, og du kan ikke bruge arbejdstråde. `UnityEngine.Object.Find` og `GameObject.Find` har bindinger og kan kaldes under kørsel, men opslagene er langsomme. Brug helst referencer, du har tildelt i Inspector.

AI-værktøjer, der har lært VRChats UdonSharp, skriver f.eks. `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` eller `SendCustomNetworkEvent`, som du ikke kan bruge her. Se [Fra UdonSharp til WASM](/wasm/udonsharp-mapping/) for tilsvarende løsninger. Det samme gælder `override void Interact()`, VRChats interaktionshændelse. Kobl i stedet en `CVRInteractable` til metoden via en UnityEvent og `[ExternallyVisible]`.

Assistenter antager også, at `[WasmSerialized]` bevarer tilstand mellem metodekald. Attributten bruges, når du gemmer og indlæser. Brug almindelige felter til tilstand under kørsel.

## Tjekliste før du udgiver

1. Klassen er `public partial` og arver fra `WasmScripting.WasmBehaviour`.
2. Alle metoder, som faste UnityEvent-lyttere kalder, er `public` og har `[ExternallyVisible]`. Navnene i Inspector skal svare nøjagtigt til navnene i scriptet.
3. Koden importerer hverken `System.IO`, `System.Net` eller `System.Reflection.Emit` og bruger ingen tunge konstruktioner med `System.Threading.Tasks`.
4. Hvert kald til Unitys eller CVR's API findes i `/wasm/api/cvr-bindings/` eller `/wasm/api/unity-surface/`. Til en hurtig stikprøve kan du give assistenten scriptet og bindingssiderne og bede den markere alle kald, den ikke kan finde.
5. Netværkskoden bruger `BufferWriter` og `BufferReader`. Når den modtager en besked, kontrollerer den, om `sender` er den forventede spiller, f.eks. den ansvarlige spiller med det laveste netværks-id, spilleren, der spawnede proppen, eller spilleren med et bestemt id.
6. `[WasmSerialized]` sidder kun på felter, der skal bevare deres værdier, når du gemmer og indlæser. Lad tællere og selected[]-arrays være almindelige felter.
7. Koden indeholder ingen hardkodede hemmeligheder. Sikkerhedsmodellen er den samme som for Lua. Hver eneste byte i dit script sendes til hver klient.

## Når assistenten sidder fast

Vis assistenten de CCK-stubklasser, der henvises til på bindingssiderne, f.eks. `CVR.Player`. Der finder den de faktiske metodesignaturer. Hvis det ikke er nok, så bed den om et lille testscript, der kun bruger de to eller tre bindinger, du er i tvivl om, og upload det. Jo mindre scriptet er, desto hurtigere finder du fejlen.

Hvis hændelser ikke når frem til scriptet, så giv assistenten loglinjerne mærket `[RewireUnityEvents]` fra buildet. Hvis en knap fremhæves, når du holder markøren over den, men aldrig udløser noget, kan du som regel se hvorfor i loggen.

Hvis et script kan kompileres, men opfører sig forkert i spillet, så giv assistenten spillets `Player.log`. [Afsnittet om AI-assistenter under kompileringsfejl og fejlfinding](/wasm/errors-and-debugging/#for-ai-assistants) forklarer, hvordan du finder loggen, hvilke linjer du skal lede efter, og hvordan du bruger dem til at finde fejlen.

Prøv et andet værktøj, hvis det første stadig sidder fast. Claude, Gemini og ChatGPT overser forskellige ting, så en ny gennemgang kan bringe dig videre.

## Se også

[Kom hurtigt i gang](/wasm/quickstart/) viser, hvordan du skriver et script i hånden, og [Sådan skriver du scripts](/wasm/authoring/) gennemgår hele forløbet. [Omkobling af Unity-hændelser](/wasm/unity-events-rewiring/) viser, hvordan `[ExternallyVisible]` virker. [Tilladelser](/wasm/permissions/) gennemgår forskellen på linkerne og kontrollen af ejer og adgangsområde. [Fra UdonSharp til WASM](/wasm/udonsharp-mapping/) hjælper både dig og assistenten med at overføre kode fra VRChat. Under [Eksempler](/wasm/examples/) finder du løsninger, assistenten kan lære af.
