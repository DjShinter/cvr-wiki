---
title: "AI-assistert skriptskriving"
description: "Sandkassens regler, en systeminstruks til å lime inn og en sjekkliste for å få Claude, Gemini, ChatGPT eller en lokal Ollama-modell til å skrive WASM-skript som kan kompileres og kjøres i CVR."
tags: [wasm, ai, authoring]
sourceHash: "74bbd85c48e0"
---

En AI-assistent kan skrive WASM-skript for CVR, men den må først få vite hva sandkassen tillater. Gi assistenten systeminstruksen og oversikten over det CVR-spesifikke API-et nedenfor, og bruk sjekklisten mot slutten av siden til å gå gjennom koden den leverer. Når AI-genererte skript svikter, skyldes det som regel at `[ExternallyVisible]` mangler, at assistenten har tatt med seg løsninger fra VRChat, eller at et propskript eller avatarskript gjør kall som bare virker i verdener.

NativeAOT kompilerer C#-koden til en `.wasm`-modul som kjører i [Wasmtime](https://wasmtime.dev) i CVR-klienten. Verten stiller bare et lite, klart avgrenset API til rådighet. En assistent som regner med å ha tilgang til hele standardbiblioteket i .NET (BCL), kan derfor skrive kode som kompilerer i et vanlig C#-prosjekt, men som validatoren avviser under bygging i CCK, eller som ikke får noen virkning når den kjøres.

## Kildesider i Markdown-format [#give-the-assistant-the-raw-pages]

Gi assistenten Markdown-versjonene av sidene, siden verktøy som henter nettsider, ofte oppsummerer den ferdig formaterte siden og hopper over kodeblokkene. Legg til `.md` på slutten av en sideadresse (for eksempel https://cvr.wiki/wasm/api/cvr-input.md). Adressene https://cvr.wiki/wasm/llms-full.txt og https://cvr.wiki/wasm/api/llms-full.txt gir hele seksjoner, mens https://cvr.wiki/llms.txt gir en oversikt over sidene. [Veiledning for propskript](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md) er den korteste innføringen som gir assistenten riktig grunnlag for propskript. Den oppgir hvilke medlemmer av Physics, Camera, Input og CVR-API-ene som er tilgjengelige, og viser en fremgangsmåte for raycast som fungerer i propper.

## Systeminstruks for WASM-skript [#what-the-ai-must-understand-before-it-writes-a-line]

Lim inn teksten nedenfor i prosjektinstruksjonene i Claude, som kontekst for en Gem i Gemini, i Custom Instructions i ChatGPT eller under `SYSTEM` i en Ollama Modelfile.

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

## CVR-spesifikke bindinger [#cvr-specific-binding-surface-snapshot]

> Denne oversikten gjelder CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86), så sjekk den på nytt når det kommer en ny CCK-versjon. Unity-bindingene står i [bindingsoversikten](/wasm/api/bindings-surface/), der typene som bare virker i verdener, er merket.

Det meste av API-et kommer fra Unity. Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D og de øvrige Unity-typene fungerer slik Unity-dokumentasjonen beskriver, med det unntaket at kall som er forbeholdt verdener, ikke får noen virkning i propper eller avatarer. CVR har selv lagt til klassene nedenfor, så dem finner assistenten ikke i Unity-dokumentasjonen. For resten av API-et bør assistenten bruke Unity-dokumentasjonen.

Bruk tabellene til å slå opp hvilke medlemmer som finnes, hvilke argumenter de tar imot, og hva de returnerer. Sidene for hvert API forklarer virkemåten nærmere, så gi assistenten lenker til dem før den skriver mer omfattende kode.

### Basisklasse og tjenester i navnerommet `WasmScripting` [#wasmscripting-namespace-base-behaviour-and-runtime-services]

Alle skriptklassene arver fra `WasmBehaviour`.

| Medlem | Signatur | Merknader |
|---|---|---|
| `[ExternallyVisible]` (metodeattributt) | ingen | Alle offentlige metoder som er mål for lagrede UnityEvent-lyttere eller `TriggerScriptEvent`, må ha attributtet for at kallet skal virke. |
| `[WasmSerialized]` (feltattributt) | ingen | Bevarer feltverdien ved lagring og innlasting. Bruk vanlige felt for tilstand mellom callbacks under kjøring. |

`Networking` formidler meldinger mellom klienter som kjører det samme innholdet, enten det er en verden, en prop eller en avatar. Kallene fungerer også i avatarskript fordi ingen av dem kontrollerer tilgangen.

| Medlem | Signatur |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (skriptet kan tilordne en hendelsesbehandler) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (plassholder som ikke returnerer noen reell spiller i gjeldende spillbuild. La [spilleren med lavest nettverks-ID](/wasm/networking/#authority-patterns) ha styringsretten i stedet.) |
| `Ping` | egenskap av typen `int` |
| `GetServerStartTime` | `() → long` (Unix-tid i ms) |
| `GetServerUptime` | `() → long` (ms) |
| `SendType` | enum med `Unreliable`, `UnreliableSequenced` og `Reliable` (de to første sendetypene gir ingen leveringsgaranti) |

`BufferWriter` er en klasse som implementerer `IDisposable` og pakker meldingsinnholdet som byte, mens `BufferReader` er en `ref struct` som pakker det ut igjen. Den fullstendige referansen står i [BufferReader og BufferWriter](/wasm/api/buffer-reader-writer/).

| Medlem | Signatur |
|---|---|
| Konstruktøren til `BufferWriter` | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`, `(T? value)`, `(ReadOnlySpan<T> value)`, `(T[] value)` der `T : unmanaged` |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`, `(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| Konstruktøren til `BufferReader` | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`, `(out T? value)`, `(out ReadOnlySpan<T> value)`, `(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`, `(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

`FileStorage` fungerer omtrent som et nøkkelverdilager og er bare tilgjengelig i verdener med tillatelsen `WorldPermissions.FileStorageApiAllowed`. Filene ligger i `ChilloutVR/WorldData/<worldId>/LocalStorage/` under den lokale mappen for programdata. I gjeldende spillbuild krever filoppretting også `FileStorageReadRawFiles`. `ReadFile` kaster et unntak hvis det oppgitte filnavnet ikke finnes, mens `WriteFile` alltid legger dataene bakerst i filen når forskyvningen er større enn 0. Disse tilfellene er nærmere beskrevet i [Fillagring](/wasm/file-storage/).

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

Verdensskript kan be brukeren om tillatelser under kjøring med `WorldPermissions`.

| Medlem | Signatur |
|---|---|
| `CurrentPermissions` | statisk `WorldPermissions` (tillatelsene som er gitt) |
| `Request` | `static (WorldPermissions permissions) → void` (én gang per økt) |
| Feltene er `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (standardverdi 4 MB) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

Skriptet kan bruke `WasmUtils` til å finne ut hvilken kontekst det kjører i. Betydningen av hver kontekst er beskrevet på `/wasm/permissions/`.

| Medlem | Signatur |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar. Det betingede kompileringssymbolet `CVR_SCRIPTING_CONTEXT_*` fastsetter verdien under bygging, så metoden trenger ikke vertskall.) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / GameInternal / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (`Any` i verdener. For propper er verdien `Self` hos spilleren som satte ut proppen, og `Other` hos de andre. Avatarer får `None` i gjeldende spillbuild.) |

### Spill-API i navnerommet `CVR` [#cvr-namespace-game-side-surface]

Den statiske klassen `LocalPlayer` representerer spilleren på klienten der skriptet kjører. Verdensskript og propskript har tilgang til klassen, mens avatarskript bare kan bruke medlemmene uten tilgangskontroll, det vil si `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` og lesemetodene i `CharacterController`.

| Medlem | Signatur |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (kameraet må ligge i skriptets eget innhold) |
| `Respawn` | `() → void` |

Den statiske klassen `LocalPlayer.CharacterController` styrer den lokale spillerens bevegelse og fysikk. Referansen for [LocalPlayer.CharacterController](/wasm/api/character-controller/) gir en oversikt over alle de rundt 140 medlemmene.

| Medlem | Signatur |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)` samt en overlastet variant uten rotasjon |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | signaturer på referansesiden |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| Metoder for å lese og endre innstillinger for gange, flyging, svømming, hopp, tyngdekraft og bakkekontakt | `GetMaxWalkSpeed()`, `SetJumpImpulse(float)`, `SetOverrideGravity(...)`, ... |

Med et `Player`-håndtak kan skriptet vise til den lokale spilleren eller til en spiller på en annen klient.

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
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (begge kaster `NotImplementedException` i gjeldende spillbuild) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

`Avatar`, `Prop` og `Portal` gir skriptet håndtak til brukerinnhold og bruker navnemønsteret `Get*()` for metoder som henter verdier.

| Medlem | Avatar | Prop | Portal |
|---|---|---|---|
| `GetAllAvatars` / `GetAllProps` (statiske) | `() → Avatar[]` | `() → Prop[]` | finnes ikke |
| `GetCurrentAvatar` / `GetCurrentProp` (statiske) | `() → Avatar` | `() → Prop` | finnes ikke |
| `GetWearer` / `GetSpawner` | `() → Player` | `() → Player` | egenskapen `Spawner → Player` |
| `GetName` / `GetContentId` | begge `() → string` | begge `() → string` | finnes ikke |
| `GetRootObject` / `GetRootTransform` | `() → GameObject` / `() → Transform` | samme | egenskapene `RootObject` / `RootTransform` |
| `GetPosition` / `SetPosition` | finnes ikke | finnes ikke | `() → Vector3` / `(Vector3) → void` |
| `GetRotation` / `SetRotation` | finnes ikke | finnes ikke | `() → Quaternion` / `(Quaternion) → void` |
| `IsAnchored` | finnes ikke | finnes ikke | `() → bool` |
| `Destroy` | finnes ikke | `() → void` | finnes ikke |
| `SetCollisionExcludeLayers` | `(LayerMask) → void` | `(LayerMask) → void` | finnes ikke |
| `GetCollisionExcludeLayers` / `ResetCollisionExcludeLayers` | begge | begge | finnes ikke |

`AvatarPoint` angir synspunktet eller stemmepunktet til en spiller. Synspunktet ligger under hodebeinet i avatarens hierarki, så retningen fremover følger hodebeinet og kan avvike fra kameraretningen. Bruk derfor `Camera.main` når du skal sikte med trådkorset. Se [avsnittet om AvatarPoint i Vertsfunksjoner i CVR](api/cvr-bindings.md#avatarpoint) for detaljer.

| Medlem | Signatur |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

Bare verdensskript har tilgang til `World`, som er et håndtak til verdenen som er lastet inn. Siden alle medlemmene kaster `NotImplementedException` i gjeldende spillbuild, må du fange opp unntaket hvis du bruker dem.

| Medlem | Signatur |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | egenskaper av typen `string` |

Den statiske klassen `WorldSettings` er bare tilgjengelig for verdensskript.

| Medlem | Signatur |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

Den statiske klassen `CVRInput` gir tilgang til spillerens inndata i alle innholdstyper. Spillet tar bare imot overstyringer med `Set*` fra verdensskriptets virtuelle maskin, og bare under `OnInputReady`. Se [referansen for CVRInput](/wasm/api/cvr-input/).

| Medlem | Signatur |
|---|---|
| `GetButtonDown` / `WasButtonDown` / `WasPressedThisFrame` / `WasReleasedThisFrame` | `(CVRButton) → bool` |
| `Movement` / `LastMovement` / `MovementDelta` | `static Vector3` |
| `Look` / `LastLook` / `LookDelta` | `static Vector2` |
| `InteractRight` / `InteractLeft` / `GripRight` / `GripLeft` (og variantene `Last*` / `*Delta`) | `static float` |
| `SetButton` | `(CVRButton, bool state) → void` |
| `SetAllButtons` | `(CVRButton buttons) → void` |
| `SetMovement` / `SetLook` | `(Vector3) → void` / `(Vector2) → void` |
| `SetInteractRight/Left` / `SetGripRight/Left` | `(float) → void` for alle variantene |
| `CVRButton` (enum med flagg, `ulong`) | `Jump`, `Sprint`, `InteractRight`, `InteractLeft`, `GripRight`, `GripLeft` |

Unngå å bruke `CVRCamera`, `CVRPlayerCamera` og `CVRPortableCamera`. Klassene finnes fortsatt som stubber i CCK, men verken denne CCK-versjonen eller gjeldende spillbuild har bindinger for noen av medlemmene. Detaljene står i [referansen for CVRCamera](/wasm/api/cvr-camera/).

### `WasmScripting.ProxyExtensions` [#wasmscriptingproxyextensions]

| Medlem | Signatur |
|---|---|
| `IsDestroyed` (utvidelsesmetode for `object`) | `() → bool` (returnerer sann hvis et proxyobjekt for `UnityEngine.Object` viser til en ressurs som er ødelagt) |

Oversikten dekker hele det CVR-spesifikke API-et. Utover dette bør assistenten bare skrive kall til standardfunksjonene i UnityEngine og `WasmScripting` som er omtalt ovenfor, og avvise kall til API-er den selv har funnet på.

## Kilder for assistenten [#urls-to-feed-the-ai-or-have-it-fetch]

Prioriter sidene nedenfor når du gir assistenten kildemateriale om bindingene.

| Side | Innhold |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | Kategorisert oversikt over samtlige vertsfunksjoner i importmodulen `CVR`. |
| `/wasm/api/unity-surface/` | Oversikt over den delen av Unity-API-et som har bindinger, omtrent 280 i alt. |
| `/wasm/api/not-exposed/` | Begrensningene i sandkassen. Med denne oversikten slipper du flere runder med feilsøking av kall som `File.WriteAllText`. |
| `/wasm/api/available-attributes/` | Referanse for `[WasmSerialized]`, `[ExternallyVisible]` og de øvrige attributtene. |
| `/wasm/events/` | Hendelsenes nøyaktige navn og signaturer fra enum-typen `ScriptEvent`. |
| `/wasm/permissions/` | Forskjellen mellom lenkerne og hvordan verten kontrollerer eierkontekst og tilgangsområde. |
| `/wasm/world-permissions/` | Verdenstillatelser som `FileStorageApiAllowed` og `AccessUserIdentity`. |
| `/wasm/unity-events-rewiring/` | Virkemåten til `[ExternallyVisible]` fra bygging til kjøring, med eksempler på hva som skjer hvis attributtet mangler. |
| `/wasm/serialization/` | Virkemåten til `[WasmSerialized]` og skillet mellom tilstand under kjøring og tilstand som bevares ved lagring. |
| `/wasm/networking/` | Overlastede varianter av `Networking.SendMessage`, fremgangsmåter med `BufferWriter` og `BufferReader` samt sendetyper. |
| `/wasm/api/buffer-reader-writer/` | Nøyaktig syntaks for pakking og utpakking, slik at assistenten kan slå opp de overlastede variantene den ellers ofte finner på. |
| `/wasm/errors-and-debugging/` | Samtlige validator-ID-er med tilhørende rettelser, samt hjelp til å lese spilloggen når et skript kompilerer, men svikter under kjøring. |
| `/wasm/examples/` og `/wasm/examples/ports/` | Gjennomarbeidede eksempler, blant annet på portering fra UdonSharp til WASM. |

Hvis du bruker et verktøy med nettilgang, som Claude med WebFetch, Gemini med nettkilder eller ChatGPT med nettsøk, ber du det hente sidene og legge dem til grunn for svarene. Da slipper verktøyet å støtte seg på det det har sett under trening.

## Merknader om de enkelte verktøyene [#tool-specific-notes]

### Claude [#claude]

Prosjektinstruksjonene egner seg til å gi Claude reglene for sandkassen. Legg nettadressene under overskriften «Referanser» i den samme instruksen. Aktiver WebFetch og be Claude lese bindingsoversikten før den svarer på spørsmål om API-et.

Claude skriver ofte XML-dokumentasjonskommentarer over flere avsnitt, så be om kommentarer på én linje og om å utelate både dokumentasjonsstrenger og `<summary>`-blokker. Når Claude har sett ett eksempel med `BufferWriter` og `BufferReader`, pleier den å følge samme fremgangsmåte.

### Gemini [#gemini]

Systeminstruksen fungerer som kontekst for en Gem, men Gemini går raskere enn Claude tilbake til forslag som «jeg kan bare bruke `System.Net.Http`». Be derfor Gemini med noen meldingers mellomrom om å ta utgangspunkt i kildene på nytt. Den offentlige dokumentasjonen fungerer godt som nettkilde.

Kontroller metodekallene tidlig, siden Gemini av og til forveksler klassen `Player` i CVR med `VRCPlayerApi` fra VRChat og blander metoder fra de to klassene.

### ChatGPT (GPT-4o / o1 / o3 / 4.5) [#chatgpt-gpt-4o--o1--o3--45]

Legg systeminstruksen i Custom Instructions eller i et prosjekt. Resonneringsmodellene o1 og o3 egner seg til å planlegge tabellen over meldingskoder, så be dem beskrive nettverksformatet før de skriver koden. 4o egner seg for skript i én fil, mens større oppgaver med flere skriptkomponenter fungerer bedre når modellen først lager en plan.

### Ollama og lokale modeller [#ollama--local-models]

Legg systeminstruksen under `SYSTEM` i modellens Modelfile, og hold den kort fordi lokale modeller mister sammenhengen raskere. For skript som krever mer enn det helt grunnleggende, bør du bruke en modell med minst rundt 8 milliarder parametere.

Del større oppgaver i tre omganger. La modellen først planlegge hvilke API-er skriptet skal bruke, så skrive koden og til slutt gå gjennom den. Hver omgang får plass i et mindre kontekstvindu enn det som trengs for å gjøre alt på én gang.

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

Du kan fange opp de fleste API-ene modellen finner på hvis du ber den oppgi hvilke bindinger den vil bruke, og vente til du har godkjent dem før den skriver koden.

## Vanlige feil i AI-genererte skript [#common-pitfalls-ai-assistants-fall-into]

Den vanligste feilen som ikke gir noen feilmelding, er at metoden som en Button-komponent skal kalle, mangler `[ExternallyVisible]`. Koden kan se riktig ut, kompilere og lastes opp selv om knappetrykkene ikke får noen virkning. Gå derfor gjennom alle metodene assistenten har skrevet for `Button.onClick`, og kontroller at hver av dem har attributtet.

Bare verdensskript har en binding for `UnityEngine.Input.GetKey(...)`. I propskript og avatarskript kan du i stedet bruke `CVR.CVRInput.GetButtonDown(CVRButton.X)` eller lese aksene `CVRInput.Movement` og `Look`.

Siden `System.IO.File`, `StreamReader` og `Path.Combine` ikke er tilgjengelige, går varig lagring via `WasmScripting.FileStorage`. Noen assistenter finner på hjelpemetoden `FileStorage.WriteAllText`, men API-et tilbyr bare `WriteFile(name, Span<byte>)` og en overlastet variant med `offset`. Det finnes heller ingen bindinger for `HttpClient` eller `UnityWebRequest`. HTTP i CVR krever verdenstillatelsen som er beskrevet på `/wasm/world-permissions/`.

Omfattende bruk av `async Task` hjelper lite fordi modulen bare kjører på én tråd. `async/await` fungerer uten parallell kjøring, og arbeidstråder er ikke tilgjengelige. Kall til `UnityEngine.Object.Find` og `GameObject.Find` har bindinger og fungerer under kjøring, men oppslagene er trege. Det fungerer bedre å tilordne referansene i Inspector.

Hvis assistentens treningsgrunnlag omfatter UdonSharp-kode fra VRChat, kan den foreslå `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` eller `SendCustomNetworkEvent`, selv om ingen av dem virker her. [Fra UdonSharp til WASM](/wasm/udonsharp-mapping/) viser hva du kan bruke i stedet. Hendelsen for samhandling i VRChat, `override void Interact()`, finnes heller ikke i WASM. Koble i stedet en `CVRInteractable` til metoden via en UnityEvent, og merk metoden med `[ExternallyVisible]`.

En annen vanlig antakelse er at `[WasmSerialized]` bevarer tilstanden mellom metodekall. Attributtet gjelder bare ved lagring og innlasting, så bruk vanlige felt for tilstand som skriptet trenger under kjøring.

## Sjekkliste før publisering [#verification-checklist-before-you-ship]

1. Kontroller at klassen er `public partial` og arver fra `WasmScripting.WasmBehaviour`.
2. Kontroller at hver metode som en lagret UnityEvent-lytter kaller, er `public` og har `[ExternallyVisible]`, og at metodenavnene i Inspector samsvarer nøyaktig med navnene i skriptet.
3. Fjern eventuelle importer av `System.IO`, `System.Net` og `System.Reflection.Emit`, og unngå omfattende bruk av `System.Threading.Tasks`.
4. Slå opp hvert kall til Unity- og CVR-API-ene i `/wasm/api/cvr-bindings/` eller `/wasm/api/unity-surface/`. Du kan ta en rask stikkprøve ved å gi assistenten skriptet sammen med bindingssidene og be den merke kall som mangler en oppføring.
5. Bruk `BufferWriter` og `BufferReader` i nettverkskoden. Kontroller `sender` mot forventet avsender ved mottak, for eksempel spilleren som har styringsrett fordi vedkommende har lavest nettverks-ID, spilleren som satte ut proppen, eller spilleren med angitt mål-ID.
6. Bruk `[WasmSerialized]` bare på felt som må bevare verdien ved lagring og innlasting. Tellere og selected[]-tabeller kan stå uten attributtet.
7. Se etter hardkodede hemmeligheter, og fjern eventuelle treff. Trusselmodellen er den samme som for Lua, siden alle klienter får hver eneste byte av skriptet.

## Feilsøking med assistenten [#what-to-do-when-the-ai-is-stuck]

Gi assistenten CCK-stubbene som bindingssidene viser til, for eksempel `CVR.Player`, slik at den får de faktiske metodesignaturene. Hvis det ikke er nok, be om et minimalt testprogram som bare bruker de to eller tre bindingene du er usikker på, og last det opp. Jo mindre skriptet er, desto raskere kan du finne feilen.

Hvis et hendelseskall ikke når frem til metoden, limer du inn linjene med `[RewireUnityEvents]` fra byggeloggen og ber assistenten gå gjennom dem. Hvis en knapp utheves når pekeren er over den, men likevel ikke utløser hendelsen, er den som regel nevnt i disse linjene.

Når skriptet kompilerer, men oppfører seg feil i spillet, gir du assistenten `Player.log` fra spillet. [Avsnittet for AI-assistenter i Kompileringsfeil og feilsøking](/wasm/errors-and-debugging/#for-ai-assistants) beskriver fremgangsmåten, hvor loggen ligger og hvilke linjer du skal søke etter.

Hvis assistenten fortsatt ikke finner årsaken, kan du prøve et annet verktøy. Claude, Gemini og ChatGPT overser ulike problemer, så en ny gjennomgang med et annet verktøy gir ofte fremdrift.

## Relaterte sider [#see-also]

[Hurtigstart](/wasm/quickstart/) viser hvordan du skriver et skript selv, mens [Skriptskriving](/wasm/authoring/) følger skriptet gjennom hele livssyklusen. [Omkobling av Unity-hendelser](/wasm/unity-events-rewiring/) går gjennom hvordan `[ExternallyVisible]` virker fra bygging til kjøring. [Tillatelser](/wasm/permissions/) beskriver forskjellen mellom lenkerne og hvordan verten kontrollerer eierkontekst og tilgangsområde. [Fra UdonSharp til WASM](/wasm/udonsharp-mapping/) gir en innføring for både assistenter og innholdsskapere som kjenner VRChat, og [Eksempler](/wasm/examples/) viser fremgangsmåter assistenten kan lære av.
