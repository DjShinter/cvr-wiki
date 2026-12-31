---
title: "AI-assisteret scriptudvikling"
description: "Få Claude, Gemini, ChatGPT eller lokale modeller til at skrive CVR WASM-scripts, der kan kompileres og køre: sandboxregler, systemprompt og tjekliste."
tags: [wasm, ai, authoring]
sourceHash: "9bedf9135059"
---

AI-assistenter kan skrive WASM-scripts til CVR, hvis de på forhånd får at vide, hvad sandboxen tillader. Giv assistenten systemprompten nedenfor og oversigten over CVR's egne API'er. Gennemgå derefter koden med tjeklisten sidst på siden. De fleste fejl i AI-genererede scripts skyldes nogle få ting: manglende `[ExternallyVisible]`, vaner fra VRChat eller brug af kald, der er forbeholdt verdener, i prop- eller avatarscripts.

CVR's WASM-scripts er C#-kode, der på forhånd kompileres til et WebAssembly-modul, som spillet kører i en sandbox. Scriptet har adgang til et begrænset og klart defineret API. AI-assistenter antager, at hele .NET-biblioteket og hele Unity er tilgængeligt. Derfor kan de skrive kode, der kompilerer i et almindeligt C#-projekt, men fejler under CCK-buildet eller ikke har nogen virkning i spillet, uden at der vises en fejl.

## Dokumentation i Markdown-format [#give-the-assistant-the-raw-pages]

Værktøjer til at hente websider returnerer ofte et resumé af den viste side uden kodeblokke, så giv assistenten Markdown-udgaverne i stedet. Tilføj `.md` til en sides adresse (f.eks. https://cvr.wiki/wasm/api/cvr-input.md), eller giv assistenten https://cvr.wiki/wasm/llms-full.txt og https://cvr.wiki/wasm/api/llms-full.txt for hele afsnit og https://cvr.wiki/llms.txt for sideoversigten. Til et propscript er [Vejledning i propscripts](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md) den korteste dækkende introduktion. Den viser, hvilke medlemmer af Physics, Camera, Input og CVR's API'er der er tilgængelige, og giver et eksempel på et fungerende raycast.

## Forudsætninger for AI-genereret kode [#what-the-ai-must-understand-before-it-writes-a-line]

Indsæt teksten nedenfor i systemprompten: projektinstruktionerne i Claude, konteksten i en Gem i Gemini, Custom Instructions i ChatGPT eller `SYSTEM` i en Ollama Modelfile.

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

## Oversigt over CVR-specifikke bindinger [#cvr-specific-binding-surface-snapshot]

> Oversigten gælder CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86), så kontrollér den efter hver ny CCK-version. [Bindingskataloget](/wasm/api/bindings-surface/) viser Unitys API og markerer typer, der er forbeholdt verdener.

Størstedelen af API'et kommer fra Unity. Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D og de øvrige typer fungerer som beskrevet i Unitys dokumentation, bortset fra at medlemmer, der er forbeholdt verdener, ikke har nogen virkning i props og avatarer. Klasserne nedenfor er CVR's egne tilføjelser og findes derfor ikke i Unitys dokumentation. For alle andre typer skal AI-værktøjet følge Unitys dokumentation. Tabellerne viser, hvilke medlemmer der findes, hvilke argumenter de tager, og hvad de returnerer. De enkelte API-sider beskriver dem nærmere, så giv assistenten links til dem, inden den skriver mere kompliceret kode.

### Navnerummet `WasmScripting`: basisklasse og tjenester under kørsel [#wasmscripting-namespace-base-behaviour-and-runtime-services]

`WasmBehaviour` er den basisklasse, dine scripts arver fra.

| Medlem | Signatur | Bemærkninger |
|---|---|---|
| `[ExternallyVisible]` (attribut på metoder) | ingen | Kræves på alle offentlige metoder, som faste hændelseslyttere i Unity eller `TriggerScriptEvent` kalder. Uden attributten har kaldet ingen virkning. |
| `[WasmSerialized]` (attribut på felter) | ingen | Overfører et privat felts værdi fra editoren til buildet uden at vise feltet i Inspector. Brug `[SerializeField]` til felter, du indstiller der. Attributten bruges hverken til vedvarende lagring eller tilstand under kørsel. |

`BufferWriter` (en klasse, `IDisposable`) og `BufferReader` (en `ref struct`) pakker beskedernes bytes og pakker dem ud igen. Se den fulde reference [BufferReader og BufferWriter](/wasm/api/buffer-reader-writer/).

| Medlem | Signatur |
|---|---|
| `BufferWriter` konstruktør | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`, `(T? value)`, `(ReadOnlySpan<T> value)`, `(T[] value)` hvor `T : unmanaged` |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`, `(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| `BufferReader` konstruktør | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`, `(out T? value)`, `(out ReadOnlySpan<T> value)`, `(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`, `(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

`FileStorage` er et API, der er forbeholdt verdener og fungerer omtrent som et nøgle-værdi-lager. Det kræver tilladelsen `WorldPermissions.FileStorageApiAllowed`. Filerne ligger i `ChilloutVR/WorldData/<worldId>/LocalStorage/` under den lokale mappe til programdata. I det aktuelle klientbuild kræver oprettelse af filer også `FileStorageReadRawFiles`. `ReadFile` kaster en undtagelse, hvis filnavnet ikke findes, og `WriteFile` med en forskydning større end 0 tilføjer data i slutningen af hele filen. Se [Fillager](/wasm/file-storage/) for nærmere oplysninger.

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

`WorldPermissions` anmoder spilleren om tilladelser under kørsel.

| Medlem | Signatur |
|---|---|
| `CurrentPermissions` | static `WorldPermissions` (aktuelt tildelte tilladelser) |
| `Request` | `static (WorldPermissions permissions) → void` (højst én anmodning pr. indlæsning af verdenen, se [Verdenstilladelser](/wasm/world-permissions/)) |
| Felter: `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (standard 4 MB) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

`WasmUtils` fortæller scriptet, hvilken kontekst det kører i. `/wasm/permissions/` forklarer de enkelte kontekster. Undtagelser fra spillet når et Release-build som `WasmRemoteException` og er indpakket i et Debug-build. Fang derfor `Exception`, og læs `GetBaseException()` ([Undtagelser i dit script](/wasm/errors-and-debugging/#exceptions-in-your-script)).

| Medlem | Signatur |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, fastlagt under build med præprocessorsymbolet `CVR_SCRIPTING_CONTEXT_*`, uden kald til spillet) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (verdener `Any`, props `Self` hos spilleren, der spawnede proppen, og `Other` hos andre, avatarer `None` i det aktuelle klientbuild) |

### Navnerummet `CVR`: spillets API [#cvr-namespace-game-side-surface]

`Networking` er beskedbussen mellem klienter, der kører samme indhold. I spillet ligger den og `SendType` i navnerummet `CVR`, men i den udgave af API'et, som Unity kompilerer mod i CCK, ligger begge i `WasmScripting`. Brug derfor begge `using`-linjer. API'et virker i verdener, props og avatarer, også i avatarscripts, men den kopi af avataren, som spilleren selv bruger, kan ikke nå de øvrige kopier ([Netværk](/wasm/networking/#avatar-scripts)).

| Medlem | Signatur |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (hændelse, der kan tildeles en lytter) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (pladsholder i det aktuelle klientbuild, returnerer ingen reel spiller. Brug i stedet [fremgangsmåden med laveste netværks-id](/wasm/networking/#authority-patterns)) |
| `Ping` | egenskab `int` |
| `GetServerStartTime` | `() → long` (returnerer 0 i det aktuelle klientbuild) |
| `GetServerUptime` | `() → long` (den aktuelle Unix-tid i ms fra spillerens eget ur i det aktuelle klientbuild) |
| `SendType` | enumtype: `Unreliable`, `UnreliableSequenced`, `Reliable` (begge de første sendes uden garanti for levering) |

`LocalPlayer` (statisk) er spilleren, der kører denne klient. Klassen er tilgængelig i verdener og props. I avatarer virker kun følgende medlemmer: `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` og læsemetoderne i `CharacterController`.

| Medlem | Signatur |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (kameraet skal være i dit eget indhold) |
| `Respawn` | `() → void` |

`LocalPlayer.CharacterController` (statisk) styrer den lokale spillers bevægelse og fysik. Klassen har ca. 140 medlemmer, som alle er beskrevet under [LocalPlayer.CharacterController](/wasm/api/character-controller/).

| Medlem | Signatur |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)` og en overbelastning uden rotation |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | se siden |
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
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (kaster en undtagelse i dette build, fang `Exception` frem for `NotImplementedException`) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

`Avatar`, `Prop` og `Portal` er referencer til brugernes indhold. Metodernes navne følger konventionen `Get*()`.

| Medlem | Avatar | Prop | Portal |
|---|---|---|---|
| `GetAllAvatars` / `GetAllProps` (statisk) | `() → Avatar[]` | `() → Prop[]` | ikke relevant |
| `GetCurrentAvatar` / `GetCurrentProp` (statisk) | `() → Avatar` | `() → Prop` | ikke relevant |
| `GetWearer` / `GetSpawner` | `() → Player` | `() → Player` | egenskab `Spawner → Player` |
| `GetName` / `GetContentId` | begge `() → string` | begge `() → string` | ikke relevant |
| `GetRootObject` / `GetRootTransform` | `() → GameObject` / `() → Transform` | samme | egenskaber `RootObject` / `RootTransform` |
| `GetPosition` / `SetPosition` | ikke relevant | ikke relevant | `() → Vector3` / `(Vector3) → void` |
| `GetRotation` / `SetRotation` | ikke relevant | ikke relevant | `() → Quaternion` / `(Quaternion) → void` |
| `IsAnchored` | ikke relevant | ikke relevant | `() → bool` |
| `Destroy` | ikke relevant | `() → void` | ikke relevant |
| `SetCollisionExcludeLayers` | `(LayerMask) → void` | `(LayerMask) → void` | ikke relevant |
| `GetCollisionExcludeLayers` / `ResetCollisionExcludeLayers` | begge | begge | ikke relevant |

`AvatarPoint` er en spillers synsposition eller stemmeposition. Synspositionen er et underobjekt til avatarens hovedknogle, så fremadvektoren følger hovedknoglen og svarer ikke helt til kameraets retning. Brug `Camera.main` til at sigte med sigtekorset. Se [afsnittet om AvatarPoint i CVR's API-reference](api/cvr-bindings.md#avatarpoint) for nærmere oplysninger.

| Medlem | Signatur |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World` er en reference til den aktuelle verden og er forbeholdt verdener. I det aktuelle klientbuild kaster alle medlemmer en undtagelse i verdensscripts (loggen viser `NotImplementedException`, men scriptet modtager en `WasmRemoteException`, som er indpakket i et Debug-build). Fang derfor `Exception`, eller undlad at bruge klassen.

| Medlem | Signatur |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | egenskab `string` |

`WorldSettings` er statisk og forbeholdt verdener.

| Medlem | Signatur |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

`CVRInput` (statisk) giver adgang til spillerens input for alle indholdstyper. Ændringer via `Set*` når kun frem til spillet, når et verdensscript foretager kaldet i `OnInputReady`. Se [CVRInput](/wasm/api/cvr-input/).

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
| `CVRButton` enumtype (flag, `ulong`) | `Jump`, `Sprint`, `InteractRight`, `InteractLeft`, `GripRight`, `GripLeft` |

`CVRCamera`, `CVRPlayerCamera` og `CVRPortableCamera` findes kun i den udgave af API'et, som Unity kompilerer mod i CCK. Ingen af klasserne findes i det API, scriptet bygges mod. Et script, der bruger navnene, kompilerer derfor i Unity, men fejler under CCK-buildet (`CS0246` eller `CS0103`, eller `CS0234` ved brug af `CVR.CVRCamera`). Brug `Camera.main` og dine egne kameraer i stedet (se [CVR-kameraer](/wasm/api/cvr-camera/)). `CVRUtils.CrashVM()` stopper bevidst indholdets scripts. Metoden findes kun i WASM-buildet, så placér kaldet inden for `#if CVR_SCRIPTING_ENVIRONMENT`.

### `WasmScripting.ProxyExtensions` [#wasmscriptingproxyextensions]

| Medlem | Signatur |
|---|---|
| `IsDestroyed` (udvidelsesmetode til `object`) | `() → bool` (returnerer true, når objektet, som en reference peger på, er destrueret. `obj == null` udfører samme kontrol) |

Her slutter oversigten over CVR's egne bindinger. Alle andre kald, som assistenten foreslår, skal stamme fra det almindelige UnityEngine-API eller de ovenstående dele af `WasmScripting`. Assistenten skal afvise at skrive kald til opdigtede medlemmer.

## Referencer til assistenten [#urls-to-feed-the-ai-or-have-it-fetch]

Følgende sider giver assistenten den mest relevante kontekst til arbejdet med scripts.

| Side | Indhold |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | Alle medlemmer af CVR's API, grupperet efter kategori. |
| `/wasm/api/unity-surface/` | Unitys API i scripts: hvilke objekter scriptet må ændre, typer og medlemmer forbeholdt verdener, sikkerhedsgrænser og de Unity 2022-navne, der skal bruges. |
| `/wasm/api/types/` | En side pr. type med alle bundne medlemmer og deres tilgængelighed, f.eks. `/wasm/api/types/unityengine/transform/`. |
| `/wasm/api/not-exposed/` | API'er, som sandboxen afviser. Det sparer gentagne afklaringer af, hvorfor f.eks. `File.WriteAllText` ikke virker. |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`, `[ExternallyVisible]` og de øvrige attributter. |
| `/wasm/events/` | Nøjagtige hændelsesnavne og signaturer. |
| `/wasm/permissions/` | Hvilke kald scripts i verdener, props og avatarer må foretage, og hvilke objekter de må tilgå. |
| `/wasm/world-permissions/` | Anmodning til spilleren om `AccessUserIdentity`, `FileStorageApiAllowed` og lagerkvoten samt håndtering af delvise godkendelser. |
| `/wasm/unity-events-rewiring/` | Gennemgang af `[ExternallyVisible]` fra opsætning til kørsel, også af hvad der sker uden attributten. |
| `/wasm/serialization/` | Virkningen af `[WasmSerialized]` og hvilke værdier fra Inspector der når scriptet. |
| `/wasm/networking/` | Overbelastninger af `Networking.SendMessage`, eksempler på `BufferWriter` og `BufferReader` samt leveringsmåder. |
| `/wasm/api/buffer-reader-writer/` | Nøjagtig syntaks til at pakke data og pakke dem ud igen (AI-værktøjer opfinder ofte overbelastninger). |
| `/wasm/errors-and-debugging/` | Alle validatorens fejl-id'er med løsninger samt læsning af spillets log, når et script kompilerer, men fejler. |
| `/wasm/examples/` og `/wasm/examples/ports/` | Gennemarbejdede eksempler, herunder porteringer fra UdonSharp til WASM. |

Hvis værktøjet kan hente kilder på nettet (Claude med WebFetch, Gemini med kildeopslag eller ChatGPT med websøgning), så bed det hente disse adresser, så det ikke behøver at basere sig på sine træningsdata.

## Anvisninger for de enkelte værktøjer [#tool-specific-notes]

| Værktøj | Placering af reglerne | Typiske problemer |
| --- | --- | --- |
| Claude | Projektinstruktionerne med adresserne i et referenceafsnit samme sted. Slå WebFetch til, og bed Claude læse bindingssiden, før den svarer på spørgsmål om API'et. | Claude skriver lange XML-dokumentationskommentarer, så bed den holde kommentarer på én linje uden `<summary>`-blokke. Efter ét eksempel med `BufferWriter` og `BufferReader` håndterer den som regel typerne korrekt. |
| Gemini | En Gem. Opslag på dokumentationens offentlige adresse fungerer godt. | Gemini falder hurtigere tilbage på løsninger med `System.Net.Http`, så bed den slå op i dokumentationen igen efter nogle få beskeder. Den forveksler også CVR's `Player` med VRChats `VRCPlayerApi`. |
| ChatGPT (GPT-4o, o1, o3, 4.5) | Custom Instructions eller et Project. | Modeller med ræsonnement kan planlægge en tabel over beskedernes mærkebytes, så bed om netværksformatet før koden. 4o fungerer fint til scripts i én fil. Ved større løsninger hjælper det at planlægge først. |
| Ollama og lokale modeller | Under `SYSTEM` i en Modelfile. Hold teksten kort, fordi lokale modeller hurtigere mister overblikket over konteksten. | Undgå modeller med under ca. 8 milliarder parametre til andet end helt enkle scripts. Del større opgaver op i etaper (planlæg brugen af API'et, skriv koden, gennemgå den), så hver etape kan rummes i et mindre kontekstvindue. |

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

Bed modellen angive, hvilke bindinger den vil bruge, og vente på din godkendelse. Så kan du opdage de fleste opdigtede API'er, før den skriver koden.

## Hyppige fejl i AI-genereret kode [#common-pitfalls-ai-assistants-fall-into]

Den hyppigste fejl uden fejlmeddelelse er, at en metode, som en Button er knyttet til, mangler `[ExternallyVisible]`. Koden ser korrekt ud, kan kompileres og uploades, men tryk på knappen har ingen virkning. Find alle metoder i den genererede kode, som `Button.onClick` peger på, og kontrollér, at de har attributten.

`UnityEngine.Input.GetKey(...)` er kun bundet i verdensscripts. Brug `CVR.CVRInput.GetButtonDown(CVRButton.X)` i props og avatarer, eller aflæs akserne `CVRInput.Movement` og `Look`.

`System.IO.File`, `StreamReader` og `Path.Combine` er utilgængelige. Brug `WasmScripting.FileStorage` til vedvarende lagring, som kun er mulig i verdensscripts. Nogle assistenter opfinder hjælpefunktionen `FileStorage.WriteAllText`, men der findes kun `WriteFile(name, Span<byte>)` (samt en overbelastning med `offset`). Hverken `HttpClient` eller `UnityWebRequest` er tilgængelige, og det aktuelle klientbuild har intet HTTP-API til scripts. Spillet gemmer blot HTTP-verdenstilladelsen.

Udbredt brug af `async Task` giver ingen gevinst, fordi scripts kører på én tråd. `async/await` virker, men giver ingen parallel kørsel, og arbejdstråde er utilgængelige. `GameObject.Find` og `Transform.Find` er bundet (det er metoderne i `FindObjectOfType`-familien ikke), men opslag er langsomme. Referencer, der er tildelt i Inspector, fungerer bedre.

AI-værktøjer, der er trænet på VRChats UdonSharp, foreslår f.eks. `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` og `SendCustomNetworkEvent`. Ingen af disse virker her. [Fra UdonSharp til WASM](/wasm/udonsharp-mapping/) viser, hvordan koden porteres. Det gælder også VRChats interaktionshændelse `override void Interact()`, som WASM ikke har. Knyt en `CVRInteractable` til metoden via en UnityEvent og `[ExternallyVisible]`.

AI-assistenter antager også, at `[WasmSerialized]` bevarer tilstanden mellem metodekald eller gemmer den mellem besøg. Attributten overfører kun et privat felts værdi fra editoren til buildet. Brug almindelige felter til tilstand under kørsel og `FileStorage` til data, der skal bevares mellem besøg.

## Tjekliste før udgivelse [#verification-checklist-before-you-ship]

1. Kontrollér, at klassen er erklæret `public partial` og arver fra `WasmScripting.WasmBehaviour`.
2. Kontrollér, at alle metoder, som faste hændelseslyttere i en UnityEvent kalder, er `public` og har `[ExternallyVisible]`, og at tilknytningerne i Inspector stemmer nøjagtigt overens med navnene i scriptet.
3. Kontrollér, at koden hverken importerer `System.IO`, `System.Net` eller `System.Reflection.Emit` eller bruger tunge konstruktioner med `System.Threading.Tasks`.
4. Slå alle kald til Unitys og CVR's API'er op på den relevante side under `/wasm/api/types/` eller på `/wasm/api/cvr-bindings/`. Som en hurtig stikprøve kan du give assistenten scriptet og de pågældende sider som kontekst og bede den markere alle kald, den ikke kan finde.
5. Kontrollér, at netværkskoden bruger `BufferWriter` og `BufferReader`, og at den ved modtagelse kontrollerer `sender` mod den forventede afsender (den styrende spiller med det laveste netværks-id, spilleren, der spawnede proppen, et bestemt mål-id osv.) og kontrollerer beskedens længde, inden den læser.
6. Kontrollér, at private felter, som brugeren indstiller i Inspector, har `[SerializeField]`, og at tællere og selected[]-arrays ikke har `[WasmSerialized]`.
7. Fjern hemmeligheder, der står direkte i koden. Trusselsmodellen er som i Lua: hver byte af dit script sendes til alle klienter.
8. Kontrollér, at intet script tilføjer en af dine egne `WasmBehaviour`-klasser med `AddComponent<T>()`, som kaster en undtagelse i det aktuelle klientbuild. Placér scriptet på dets objekt i Unity, fjern markeringen i afkrydsningsfeltet, hvis det skal starte deaktiveret, og aktivér det fra koden med `enabled = true`.
9. Test i selve spillet ud over Unitys Play Mode. Test en verden med Build & Test, en prop efter upload og spawn (Build & Test spawner ikke props i det aktuelle klientbuild), og netværkskode eller kode, der kun kører hos ejeren, med uploadet indhold og en anden klient.

## Hvad gør du, hvis assistenten ikke kan løse problemet? [#what-to-do-when-the-ai-is-stuck]

Vis assistenten CVR's API-side for CVR-typerne (f.eks. `CVR.Player`), hvor de nøjagtige signaturer står, og typesiden for et Unity-medlem, som angiver, om det er bundet, og linker til Unitys dokumentation. Hvis det ikke er nok, så bed assistenten om et lille testprogram, der kun bruger de to eller tre bindinger, du er i tvivl om, og upload programmet. Jo mindre scriptet er, desto hurtigere finder du fejlen.

Hvis hændelser ikke når frem til scriptet, så indsæt buildets loglinjer mærket `[RewireUnityEvents]`, så assistenten kan læse dem. Hvis en knap fremhæves, når markøren er over den, men aldrig udløser et kald, fremgår årsagen som regel af disse linjer.

Hvis et script kompilerer, men opfører sig forkert i spillet, så giv assistenten spillets `Player.log`. [Afsnittet om AI-assistenter under Kompileringsfejl og fejlfinding](/wasm/errors-and-debugging/#for-ai-assistants) gennemgår fremgangsmåden, viser hvor loggen ligger, og angiver hvilke linjer du skal søge efter.

Prøv et andet værktøj, hvis assistenten fortsat sidder fast. Claude, Gemini og ChatGPT har forskellige svagheder, så en gennemgang med en anden assistent kan ofte hjælpe dig videre.

## Relaterede sider [#see-also]

[Introduktionen til WASM](/wasm/quickstart/) viser, hvordan du skriver et script i hånden, og [Scriptudvikling](/wasm/authoring/) dækker hele forløbet. [Omlægning af Unity-hændelser](/wasm/unity-events-rewiring/) gennemgår, hvordan `[ExternallyVisible]` fungerer fra opsætning til kørsel. [Tilladelser](/wasm/permissions/) beskriver, hvilke kald den enkelte indholdstype kan foretage, og hvilke objekter den kan få adgang til. [Fra UdonSharp til WASM](/wasm/udonsharp-mapping/) hjælper både assistenter og indholdsskabere, der kommer fra VRChat, og [Eksempler](/wasm/examples/) viser fremgangsmåder, assistenten kan lære af.