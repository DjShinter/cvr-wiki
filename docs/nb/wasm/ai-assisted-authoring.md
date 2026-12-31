---
title: "Skriptskriving med AI"
description: "Få Claude, Gemini, ChatGPT eller en lokal modell til å skrive WASM-skript for CVR som kompilerer og kjører: sandkasseregler, systeminstruks og sjekkliste."
tags: [wasm, ai, authoring]
sourceHash: "9bedf9135059"
---

AI-assistenter kan skrive WASM-skript for CVR hvis du først forklarer hva sandkassen tillater. Gi assistenten systeminstruksen nedenfor og oversikten over det CVR-spesifikke API-et. Kontroller deretter koden mot sjekklisten mot slutten av siden. De fleste AI-genererte skript som svikter, har noen få feil til felles: manglende `[ExternallyVisible]`, bruk av fremgangsmåter fra VRChat og kall som bare fungerer i verdener, men som brukes i propskript eller avatarskript.

WASM-skript for CVR skrives i C# og kompileres på forhånd til en WebAssembly-modul som spillet kjører i en sandkasse. API-et skriptet har tilgang til, er lite og klart avgrenset. AI-assistenter antar at hele .NET-biblioteket og alle Unity-API-ene er tilgjengelige, og skriver dermed kode som kompilerer i et vanlig C#-prosjekt, men som fører til byggefeil i CCK eller ikke får noen virkning under kjøring.

## Markdown-sider som kildemateriale [#give-the-assistant-the-raw-pages]

Verktøy for å hente nettsider returnerer ofte et sammendrag av den gjengitte siden og utelater kodeblokkene. Gi derfor assistenten Markdown-kopiene. Legg til `.md` på en hvilken som helst sideadresse (for eksempel https://cvr.wiki/wasm/api/cvr-input.md), eller gi den https://cvr.wiki/wasm/llms-full.txt og https://cvr.wiki/wasm/api/llms-full.txt for hele seksjoner og https://cvr.wiki/llms.txt for sideoversikten. For propskript er [Veiledning i skripting for propper](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md) den korteste innføringen som gir riktig informasjon. Den viser hvilke medlemmer i Physics, Camera, Input og CVR-API-ene som er tilgjengelige, og en fremgangsmåte for raycast som fungerer.

## Forutsetninger før assistenten skriver kode [#what-the-ai-must-understand-before-it-writes-a-line]

Lim inn teksten nedenfor som systeminstruks, i prosjektinstruksjonene i Claude, i konteksten til en Gem i Gemini, under Custom Instructions i ChatGPT eller som `SYSTEM` i en Ollama Modelfile.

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

## CVR-spesifikke bindinger (versjonsoversikt) [#cvr-specific-binding-surface-snapshot]

> Oversikten gjelder CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86), så kontroller den på nytt etter hver nye CCK-versjon. [WASM-bindinger](/wasm/api/bindings-surface/) viser Unity-API-et og markerer typer som bare er tilgjengelige i verdener.

Det meste av API-et kommer fra Unity. Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D og de øvrige typene fungerer som beskrevet i Unity-dokumentasjonen, med unntak av medlemmer som bare har virkning i verdener. Klassene nedenfor er lagt til av CVR og finnes derfor ikke i Unity-dokumentasjonen. For resten bør AI-verktøyet følge Unity-dokumentasjonen. Tabellene viser hvilke medlemmer som finnes, hva de tar imot og hva de returnerer. Referansesidene for hvert API forklarer medlemmene i detalj, så gi assistenten lenker til dem før den skriver mer avansert kode.

### Navnerommet `WasmScripting`: basisklasse og tjenester under kjøring [#wasmscripting-namespace-base-behaviour-and-runtime-services]

`WasmBehaviour` er basisklassen som skriptene dine arver fra.

| Medlem | Signatur | Merknader |
|---|---|---|
| `[ExternallyVisible]` (attributt på metoder) | ingen | Påkrevd på alle offentlige metoder som lagrede UnityEvent-lyttere eller `TriggerScriptEvent` kaller. Uten attributtet får kallet ingen virkning. |
| `[WasmSerialized]` (attributt på felt) | ingen | Tar med editorverdien til et privat felt i builden uten å vise feltet i Inspector. Bruk `[SerializeField]` for felt du angir der. Attributtet sørger verken for varig lagring eller for å bevare tilstanden under kjøring. |

`BufferWriter` (en klasse, `IDisposable`) og `BufferReader` (en `ref struct`) pakker og pakker ut bytene i meldinger. Se den fullstendige referansen [BufferReader og BufferWriter](/wasm/api/buffer-reader-writer/).

| Medlem | Signatur |
|---|---|
| `BufferWriter` konstruktør | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`, `(T? value)`, `(ReadOnlySpan<T> value)`, `(T[] value)` der `T : unmanaged` |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`, `(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| `BufferReader` konstruktør | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`, `(out T? value)`, `(out ReadOnlySpan<T> value)`, `(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`, `(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

`FileStorage` er et API som bare er tilgjengelig i verdener. Det fungerer omtrent som et nøkkelverdilager og krever `WorldPermissions.FileStorageApiAllowed`. Filene ligger i `ChilloutVR/WorldData/<worldId>/LocalStorage/` under mappen for lokale programdata. I gjeldende spillbuild krever oppretting av filer også `FileStorageReadRawFiles`. `ReadFile` kaster et unntak hvis filnavnet ikke finnes, og `WriteFile` med en forskyvning større enn 0 legger data til på slutten av hele filen. Se [Fillagring](/wasm/file-storage/) for detaljer.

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

`WorldPermissions` lar skriptet be spilleren om tillatelser under kjøring.

| Medlem | Signatur |
|---|---|
| `CurrentPermissions` | statisk `WorldPermissions` (gjeldende tillatelser) |
| `Request` | `static (WorldPermissions permissions) → void` (spilleren får høyst én forespørsel per innlasting av verdenen, se [Verdenstillatelser](/wasm/world-permissions/)) |
| Felt: `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (standard 4 MB) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

`WasmUtils` forteller skriptet hvilken kontekst det kjører i. Betydningen av hver kontekst er beskrevet på `/wasm/permissions/`. I en Release-build mottar skriptet unntak fra spillet som `WasmRemoteException`, mens i en Debug-build kommer unntaket i en innpakning. Fang derfor `Exception` og les `GetBaseException()` (se [Unntak i skriptet](/wasm/errors-and-debugging/#exceptions-in-your-script)).

| Medlem | Signatur |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, fastsatt under bygging av kompileringssymbolet `CVR_SCRIPTING_CONTEXT_*`, uten kall til spillet) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (verdener `Any`, propper `Self` hos spilleren som satte ut proppen og `Other` ellers, avatarer `None` i gjeldende spillbuild) |

### Navnerommet `CVR`: spill-API [#cvr-namespace-game-side-surface]

`Networking` formidler meldinger mellom klienter som kjører samme innhold. I spillet ligger både denne klassen og `SendType` i navnerommet `CVR`, mens CCK-versjonen som Unity kompilerer mot, har dem i `WasmScripting`. Ta derfor med begge `using`-linjene. Nettverkskommunikasjon fungerer i verdener, propper og avatarer, også i avatarskript, men kopien av avataren på klienten til spilleren som bruker den, kan ikke nå de andre kopiene ([Nettverkskommunikasjon](/wasm/networking/#avatar-scripts)).

| Medlem | Signatur |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (hendelse som kan tilordnes) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (plassholder i gjeldende spillbuild, returnerer ingen reell spiller, så bruk [fremgangsmåten med lavest nettverks-ID](/wasm/networking/#authority-patterns) i stedet) |
| `Ping` | egenskap `int` |
| `GetServerStartTime` | `() → long` (returnerer 0 i gjeldende spillbuild) |
| `GetServerUptime` | `() → long` (gjeldende Unix-tid i ms fra spillerens egen klokke i gjeldende spillbuild) |
| `SendType` | enum-type: `Unreliable`, `UnreliableSequenced`, `Reliable` (begge de første bruker upålitelig levering) |

`LocalPlayer` (statisk) viser til spilleren som kjører klienten. Klassen er tilgjengelig i verdener og propper. I avatarer fungerer bare `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` og lesemetodene til `CharacterController`.

| Medlem | Signatur |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (kameraet må ligge i ditt eget innhold) |
| `Respawn` | `() → void` |

`LocalPlayer.CharacterController` (statisk) håndterer bevegelse og fysikk for den lokale spilleren. Alle de rundt 140 medlemmene er oppført på [LocalPlayer.CharacterController](/wasm/api/character-controller/).

| Medlem | Signatur |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)` og en overlastet variant uten rotasjon |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | se referansesiden |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| Lese og endre innstillinger for gange, flyging, svømming, hopping, tyngdekraft og bakkekontakt | `GetMaxWalkSpeed()`, `SetJumpImpulse(float)`, `SetOverrideGravity(...)`, ... |

`Player` er et håndtak til en spiller på en annen klient eller til den lokale spilleren.

| Medlem | Signatur |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string` (krever `AccessUserIdentity`) |
| `GetUsername` | `() → string` (krever ingen tillatelse) |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (kaster unntak i denne builden, fang `Exception` fremfor `NotImplementedException`) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

`Avatar`, `Prop` og `Portal` er håndtak til brukerinnhold, og medlemsnavnene følger mønsteret `Get*()`.

| Medlem | Avatar | Prop | Portal |
|---|---|---|---|
| `GetAllAvatars` / `GetAllProps` (statisk) | `() → Avatar[]` | `() → Prop[]` | finnes ikke |
| `GetCurrentAvatar` / `GetCurrentProp` (statisk) | `() → Avatar` | `() → Prop` | finnes ikke |
| `GetWearer` / `GetSpawner` | `() → Player` | `() → Player` | egenskap `Spawner → Player` |
| `GetName` / `GetContentId` | begge `() → string` | begge `() → string` | finnes ikke |
| `GetRootObject` / `GetRootTransform` | `() → GameObject` / `() → Transform` | samme | egenskaper `RootObject` / `RootTransform` |
| `GetPosition` / `SetPosition` | finnes ikke | finnes ikke | `() → Vector3` / `(Vector3) → void` |
| `GetRotation` / `SetRotation` | finnes ikke | finnes ikke | `() → Quaternion` / `(Quaternion) → void` |
| `IsAnchored` | finnes ikke | finnes ikke | `() → bool` |
| `Destroy` | finnes ikke | `() → void` | finnes ikke |
| `SetCollisionExcludeLayers` | `(LayerMask) → void` | `(LayerMask) → void` | finnes ikke |
| `GetCollisionExcludeLayers` / `ResetCollisionExcludeLayers` | begge | begge | finnes ikke |

`AvatarPoint` angir synspunktet eller stemmepunktet til en spiller. Synspunktet er underordnet hodebeinet i avatarens hierarki, så retningen fremover følger hodebeinet og kan avvike fra kameraretningen. Bruk `Camera.main` når du skal sikte med trådkorset. Se [avsnittet om AvatarPoint på siden om CVR-API-et](api/cvr-bindings.md#avatarpoint) for detaljer.

| Medlem | Signatur |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World` er et håndtak til verdenen som er lastet inn, og er bare tilgjengelig i verdener. I gjeldende spillbuild kaster alle medlemmene unntak i verdensskript (loggen viser `NotImplementedException`, men skriptet mottar et `WasmRemoteException`, med en innpakning i en Debug-build). Fang derfor `Exception` eller unngå å bruke klassen.

| Medlem | Signatur |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | egenskap `string` |

`WorldSettings` er statisk og bare tilgjengelig i verdener.

| Medlem | Signatur |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

`CVRInput` (statisk) gir tilgang til spillerens inndata i alle innholdstyper. Overstyringer med `Set*` når bare spillet fra et verdensskript, under `OnInputReady`. Se [CVRInput](/wasm/api/cvr-input/).

| Medlem | Signatur |
|---|---|
| `GetButtonDown` / `WasButtonDown` / `WasPressedThisFrame` / `WasReleasedThisFrame` | `(CVRButton) → bool` |
| `Movement` / `LastMovement` / `MovementDelta` | `static Vector3` |
| `Look` / `LastLook` / `LookDelta` | `static Vector2` |
| `InteractRight` / `InteractLeft` / `GripRight` / `GripLeft` (og variantene `Last*` / `*Delta`) | `static float` |
| `SetButton` | `(CVRButton, bool state) → void` |
| `SetAllButtons` | `(CVRButton buttons) → void` |
| `SetMovement` / `SetLook` | `(Vector3) → void` / `(Vector2) → void` |
| `SetInteractRight/Left` / `SetGripRight/Left` | `(float) → void` for hver variant |
| `CVRButton` enum-type (flagg, `ulong`) | `Jump`, `Sprint`, `InteractRight`, `InteractLeft`, `GripRight`, `GripLeft` |

`CVRCamera`, `CVRPlayerCamera` og `CVRPortableCamera` finnes bare i CCK-versjonen av API-et som Unity kompilerer mot. API-et som skriptet bygges mot, har ingen av disse klassene. Skript som nevner dem, kompilerer derfor i Unity, men får byggefeil i CCK (`CS0246` eller `CS0103`, eller `CS0234` ved bruk av `CVR.CVRCamera`). Bruk `Camera.main` og dine egne kameraer i stedet (se [CVR-kameraer](/wasm/api/cvr-camera/) for detaljer). `CVRUtils.CrashVM()` stopper skriptene i innholdet med hensikt. Metoden finnes bare i WASM-builden, så legg den innenfor `#if CVR_SCRIPTING_ENVIRONMENT`.

### `WasmScripting.ProxyExtensions` [#wasmscriptingproxyextensions]

| Medlem | Signatur |
|---|---|
| `IsDestroyed` (utvidelsesmetode for `object`) | `() → bool` (sann når objektet referansen peker på, er ødelagt. `obj == null` gjør samme kontroll) |

Dette er hele det CVR-spesifikke API-et. Alle andre kall assistenten foreslår, tilhører enten standard UnityEngine eller standard `WasmScripting` (ovenfor), eller er oppdiktet. Assistenten bør avstå fra å skrive oppdiktede kall.

## Nettadresser som kildemateriale for assistenten [#urls-to-feed-the-ai-or-have-it-fetch]

Disse sidene gir relevant informasjon som er verdt plassen de tar i kontekstvinduet.

| Side | Innhold for assistenten |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | Alle medlemmer i CVR-API-et, ordnet etter kategori. |
| `/wasm/api/unity-surface/` | Hvordan Unity-API-et fungerer i skript, hvilke objekter skriptet kan endre, typer og medlemmer som bare fungerer i verdener, sikkerhetsgrensene og hvilke Unity 2022-navn koden skal bruke. |
| `/wasm/api/types/` | Én side per type med alle medlemmer som har binding, og hvor de fungerer, for eksempel `/wasm/api/types/unityengine/transform/`. |
| `/wasm/api/not-exposed/` | Hva sandkassen nekter tilgang til. Sparer mange runder med spørsmål om hvorfor `File.WriteAllText` ikke fungerer. |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`, `[ExternallyVisible]` og andre attributter. |
| `/wasm/events/` | Nøyaktige navn og signaturer for hendelser. |
| `/wasm/permissions/` | Hvilke kall skript i verdener, propper og avatarer kan gjøre, og hvilke objekter de har tilgang til. |
| `/wasm/world-permissions/` | Hvordan skriptet ber spilleren om `AccessUserIdentity`, `FileStorageApiAllowed` og lagringskvoten, og håndterer at spilleren bare gir noen av tillatelsene. |
| `/wasm/unity-events-rewiring/` | Forklarer `[ExternallyVisible]` fra bygging til kjøring og viser hva som skjer uten attributtet. |
| `/wasm/serialization/` | Hvordan `[WasmSerialized]` fungerer og hvilke verdier fra Inspector skriptet får. |
| `/wasm/networking/` | Overlastede varianter av `Networking.SendMessage`, fremgangsmåter med `BufferWriter` og `BufferReader` samt sendetyper. |
| `/wasm/api/buffer-reader-writer/` | Nøyaktig syntaks for pakking og utpakking (AI-verktøy finner ofte på overlastede varianter). |
| `/wasm/errors-and-debugging/` | Alle validator-ID-er med tilhørende rettelser, og hvordan du leser spilloggen når et skript kompilerer, men svikter. |
| `/wasm/examples/` og `/wasm/examples/ports/` | Gjennomarbeidede eksempler, blant annet portering fra UdonSharp til WASM. |

Hvis verktøyet har nettilgang (Claude med WebFetch, Gemini med nettkilder, ChatGPT med nettsøk), ber du det hente disse nettadressene og bruke innholdet som grunnlag for svarene fremfor treningsdataene.

## Merknader om de enkelte verktøyene [#tool-specific-notes]

| Verktøy | Plassering av systeminstruksen | Vanlige utfordringer |
| --- | --- | --- |
| Claude | Prosjektinstruksjonene, med nettadressene under en egen overskrift for referanser i samme instruks. Aktiver WebFetch og be Claude lese bindingsoversikten før den svarer på API-spørsmål. | Claude skriver lange XML-dokumentasjonskommentarer. Be derfor om kommentarer på én linje uten `<summary>`-blokker. Etter ett eksempel med `BufferWriter` og `BufferReader` klarer den som regel å følge fremgangsmåten. |
| Gemini | En Gem. Den offentlige dokumentasjonen fungerer godt som nettkilde. | Gemini faller raskere tilbake på forslag om å bruke `System.Net.Http`, så be modellen ta utgangspunkt i kildene på nytt med noen meldingers mellomrom. Den blander også sammen `Player` fra CVR og `VRCPlayerApi` fra VRChat. |
| ChatGPT (GPT-4o, o1, o3, 4.5) | Custom Instructions eller et prosjekt. | Resonneringsmodellene er gode til å planlegge en tabell over meldingskoder, så be om nettverksformatet før koden. 4o egner seg til skript i én fil. Ved større oppgaver får du bedre resultat hvis modellen først lager en plan. |
| Ollama og lokale modeller | `SYSTEM` i modellens Modelfile. Hold instruksen kort, fordi lokale modeller mister sammenhengen raskere. | Bruk helst modeller med minst rundt 8 milliarder parametere til annet enn helt enkle skript. Del større oppgaver i omganger (planlegg hvilke API-er skriptet skal bruke, skriv koden, gå gjennom den) som hver får plass i et mindre kontekstvindu. |

## Mal for brukermeldinger [#a-user-message-prompt-template]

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

Be modellen oppgi bindingene den vil bruke og vente på godkjenning fra deg før den skriver koden. Slik fanger du opp de fleste API-ene modellen finner på.

## Vanlige feil i AI-genererte skript [#common-pitfalls-ai-assistants-fall-into]

Den vanligste feilen som ikke gir noen feilmelding, er at metoden som en Button-komponent skal kalle, mangler `[ExternallyVisible]`. Koden ser riktig ut, kompilerer og kan lastes opp, men knappetrykkene får ingen virkning. Finn alle metodene assistenten har skrevet for `Button.onClick`, og kontroller at de har attributtet.

Bare verdensskript har en binding for `UnityEngine.Input.GetKey(...)`. Bruk `CVR.CVRInput.GetButtonDown(CVRButton.X)` i propper og avatarer, eller les aksene `CVRInput.Movement` og `Look`.

`System.IO.File`, `StreamReader` og `Path.Combine` er ikke tilgjengelige. Varig lagring går via `WasmScripting.FileStorage` og fungerer bare i verdensskript. Enkelte assistenter finner på hjelpemetoden `FileStorage.WriteAllText`, men API-et har bare `WriteFile(name, Span<byte>)` og en overlastet variant med `offset`. Verken `HttpClient` eller `UnityWebRequest` er tilgjengelig. Gjeldende spillbuild har heller ikke noe HTTP-API for skript, og verdenstillatelsen for HTTP blir bare lagret.

Omfattende bruk av `async Task` hjelper lite, fordi skriptene kjører på én tråd. `async/await` fungerer, men gir ingen parallell kjøring, og arbeidstråder er ikke tilgjengelige. `GameObject.Find` og `Transform.Find` har bindinger (metodene i `FindObjectOfType`-familien har det ikke), men søkene er trege. Det fungerer bedre å tilordne referansene i Inspector.

AI-verktøy som er trent på UdonSharp fra VRChat, skriver blant annet `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` og `SendCustomNetworkEvent`, som alle er utilgjengelige her. [Fra UdonSharp til WASM](/wasm/udonsharp-mapping/) viser hva du kan bruke i stedet. Det samme gjelder `override void Interact()`, hendelsen for samhandling i VRChat, som ikke finnes i WASM. Koble heller en `CVRInteractable` til metoden via en UnityEvent og `[ExternallyVisible]`.

Assistenter antar også at `[WasmSerialized]` bevarer tilstanden mellom metodekall eller lagrer den mellom besøk. Attributtet tar bare med editorverdien til et privat felt i builden. Bruk vanlige felt for tilstand under kjøring og `FileStorage` for data som skal bevares mellom besøk.

## Sjekkliste før publisering [#verification-checklist-before-you-ship]

1. Kontroller at klassen er `public partial` og arver fra `WasmScripting.WasmBehaviour`.
2. Kontroller at hver metode som en lagret UnityEvent-lytter kaller, er `public` og har `[ExternallyVisible]`, og at koblingene i Inspector bruker nøyaktig de samme navnene som skriptet.
3. Kontroller at skriptet ikke importerer `System.IO`, `System.Net` eller `System.Reflection.Emit`, og at det ikke gjør omfattende bruk av `System.Threading.Tasks`.
4. Slå opp hvert kall til Unity- og CVR-API-ene på medlemmenes sider under `/wasm/api/types/` eller på `/wasm/api/cvr-bindings/`. Du kan ta en rask stikkprøve ved å gi assistenten skriptet sammen med disse sidene og be den merke alle kall den ikke finner en oppføring for.
5. Kontroller at nettverkskoden bruker `BufferWriter` og `BufferReader`, og at den ved mottak sjekker `sender` mot forventet avsender (spilleren med styringsrett fordi vedkommende har lavest nettverks-ID, spilleren som satte ut proppen, en mål-ID og lignende) og kontrollerer meldingslengden før den leser innholdet.
6. Kontroller at private felt brukeren angir i Inspector, har `[SerializeField]`, og at tellere og selected[]-tabeller ikke har `[WasmSerialized]`.
7. Se etter hardkodede hemmeligheter og fjern eventuelle treff. Trusselmodellen er den samme som for Lua, der alle klienter får hver eneste byte av skriptet.
8. Kontroller at ingen skript legger til en av dine egne `WasmBehaviour`-klasser med `AddComponent<T>()`, som kaster et unntak i gjeldende spillbuild. Legg skriptet på objektet i Unity, fjern avkrysningen hvis det skal være deaktivert fra start, og aktiver det i koden med `enabled = true`.
9. Test i selve spillet i tillegg til Play Mode i Unity. Test en verden med Build & Test, og last opp en prop og sett den ut (Build & Test setter ikke ut propper i gjeldende spillbuild). Test nettverkskommunikasjon og kode som bare kjører for eieren, med opplastet innhold og en ekstra klient.

## Feilsøking med assistenten [#what-to-do-when-the-ai-is-stuck]

Gi assistenten siden for CVR-API-et når det gjelder CVR-typer (for eksempel `CVR.Player`), slik at den får de nøyaktige signaturene. For Unity-medlemmer gir du den siden for den aktuelle typen, som viser om medlemmet har binding og lenker til Unity-dokumentasjonen. Hvis dette ikke er nok, be om et minimalt testprogram som bare bruker de to eller tre bindingene du er usikker på, og last det opp. Jo mindre skriptet er, desto raskere finner du feilen.

Hvis et hendelseskall ikke når frem, limer du inn linjene med `[RewireUnityEvents]` fra byggeloggen og ber assistenten gå gjennom dem. En knapp som utheves når pekeren er over den, men aldri utløser hendelsen, er vanligvis nevnt der.

Når et skript kompilerer, men oppfører seg feil i spillet, gir du assistenten spillets `Player.log`. [Avsnittet for AI-assistenter i Kompileringsfeil og feilsøking](/wasm/errors-and-debugging/#for-ai-assistants) beskriver fremgangsmåten, hvor du finner loggen og hvilke linjer du skal søke etter.

Prøv et annet verktøy hvis assistenten fortsatt ikke finner årsaken. Claude, Gemini og ChatGPT overser ulike problemer, så en ny vurdering fra en annen assistent kan hjelpe deg videre.

## Relaterte sider [#see-also]

[Hurtigstart](/wasm/quickstart/) viser hvordan du skriver et skript selv, mens [Skriptskriving](/wasm/authoring/) følger hele livssyklusen. [Omkobling av Unity-hendelser](/wasm/unity-events-rewiring/) forklarer `[ExternallyVisible]` fra bygging til kjøring, og [Tillatelser](/wasm/permissions/) beskriver hvilke kall og objekter hver innholdstype har tilgang til. [Fra UdonSharp til WASM](/wasm/udonsharp-mapping/) hjelper både assistenter og personer som kjenner VRChat, og [Eksempler](/wasm/examples/) viser fremgangsmåter assistenten kan lære av.
