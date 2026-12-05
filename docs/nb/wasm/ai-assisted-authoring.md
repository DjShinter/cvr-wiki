---
title: "Skriptskriving med AI"
description: "Slik får du Claude, Gemini, ChatGPT eller en lokal Ollama-modell til å skrive CVR WASM-skript som kompileres og kjører, med regler for sandkassen, en systeminstruks du kan lime inn og en sjekkliste for resultatet."
tags: [wasm, ai, authoring]
sourceHash: "f7555d36c612"
---

AI-assistenter kan skrive CVR WASM-skript hvis du først forklarer hva sandkassen tillater. Gi assistenten systeminstruksen nedenfor og oversikten over det CVR-spesifikke API-et. Gå deretter gjennom det den skriver, med sjekklisten mot slutten av siden. De fleste feilene går igjen. Attributtet `[ExternallyVisible]` mangler, assistenten tar med seg vaner fra VRChat, eller den bruker kall som bare fungerer i verdener, i rekvisittskript eller avatarskript.

CVR WASM-skript skrives i C# og kompileres av NativeAOT til en `.wasm`-modul. Modulen kjører i [Wasmtime](https://wasmtime.dev) i CVR-klienten. Verten tilbyr et lite, avgrenset sett med funksjoner. AI-assistenter går gjerne ut fra at hele .NET-biblioteket (BCL) er tilgjengelig. Da skriver de kode som kompilerer i et vanlig C#-prosjekt, men som byggevalidatoren i CCK avviser, eller som ikke gjør noe når den kjøres.

## Gi assistenten sidene som Markdown

Nettverktøy gir ofte et sammendrag av den viste siden og utelater kodeblokkene. Gi derfor assistenten Markdown-versjonene. Legg til `.md` i nettadressen til en side (for eksempel https://cvr.wiki/wasm/api/cvr-input.md), eller bruk https://cvr.wiki/wasm/llms-full.txt og https://cvr.wiki/wasm/api/llms-full.txt for hele seksjoner og https://cvr.wiki/llms.txt for sideoversikten. For rekvisittskript er [Veiledning for rekvisittskript](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md) den korteste innføringen som dekker det du trenger. Den viser hvilke medlemmer av Physics, Camera, Input og CVR-API-ene som er tilgjengelige, og hvordan du gjør et strålekast som fungerer.

## Hva assistenten må vite før den skriver kode

Lim inn teksten nedenfor som systeminstruks. Bruk prosjektinstruksjonene i Claude, Gem-konteksten i Gemini, Custom Instructions i ChatGPT eller `SYSTEM` i en Ollama Modelfile.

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

## Oversikt over de CVR-spesifikke bindingene

> Oversikten gjelder CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86). Sjekk den på nytt etter hver CCK-utgivelse. [Bindingsoversikten](/wasm/api/bindings-surface/) viser Unity-bindingene og merker typene som bare fungerer i verdener.

Det meste av API-et kommer fra Unity. Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D og de andre typene oppfører seg som Unity-dokumentasjonen beskriver, med unntak av medlemmer som bare fungerer i verdener. Kall til disse gjør ingenting i rekvisitter og avatarer. Klassene nedenfor er lagt til av CVR og finnes derfor ikke i Unity-dokumentasjonen. Be assistenten bruke Unity-dokumentasjonen for de andre typene.

Tabellene viser hvilke medlemmer som finnes, hvilke argumenter de tar, og hva de returnerer. Gi assistenten lenker til sidene for de aktuelle API-ene før den skriver noe mer omfattende.

### Navnerommet `WasmScripting`, med basisklasse og tjenester i kjøremiljøet

`WasmBehaviour` er basisklassen som skriptene dine arver fra.

| Medlem | Signatur | Merknader |
|---|---|---|
| `[ExternallyVisible]` (attributt på metoder) | ingen | Kreves på alle offentlige metoder som kalles fra lagrede Unity-hendelser eller fra `TriggerScriptEvent`. Uten attributtet gjør kallet ingenting. |
| `[WasmSerialized]` (attributt på felt) | ingen | Beholder feltverdien ved lagring og innlasting. Tilstand mellom tilbakekall lagrer du i vanlige felt. |

`Networking` formidler meldinger mellom klienter som kjører samme innhold. Det er tilgjengelig i verdener, rekvisitter og avatarer. Ingen av kallene gjør en tilgangskontroll, så de fungerer også i avatarskript.

| Medlem | Signatur |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (hendelse du kan tilordne en behandler til) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (plassholder i det gjeldende spillbygget som ikke returnerer en faktisk spiller. Bruk [spilleren med lavest nettverks-ID](/wasm/networking/#authority-patterns) i stedet.) |
| `Ping` | egenskap av typen `int` |
| `GetServerStartTime` | `() → long` (Unix-tid i ms) |
| `GetServerUptime` | `() → long` (ms) |
| `SendType` | enum med `Unreliable`, `UnreliableSequenced` og `Reliable` (de to første sender begge uten leveringsgaranti) |

`BufferWriter` (en klasse, `IDisposable`) og `BufferReader` (en `ref struct`) pakker og pakker ut meldingene byte for byte. Se [BufferReader og BufferWriter](/wasm/api/buffer-reader-writer/) for hele referansen.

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

`FileStorage` fungerer omtrent som et nøkkel-verdi-lager og er bare tilgjengelig i verdener med tillatelsen `WorldPermissions.FileStorageApiAllowed`. Filene ligger i `ChilloutVR/WorldData/<worldId>/LocalStorage/` under den lokale mappen for programdata. I det gjeldende spillbygget trenger du også `FileStorageReadRawFiles` for å opprette filer. `ReadFile` kaster et unntak hvis filen ikke finnes, og `WriteFile` legger dataene til på slutten av filen hvis forskyvningen er større enn 0. Se [Fillagring](/wasm/file-storage/) for detaljer.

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

Med `WorldPermissions` kan du be brukeren om tillatelser mens skriptet kjører.

| Medlem | Signatur |
|---|---|
| `CurrentPermissions` | statisk `WorldPermissions` (tillatelsene som er gitt) |
| `Request` | `static (WorldPermissions permissions) → void` (én gang per økt) |
| Feltene er `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (standardverdi 4 MB) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

`WasmUtils` forteller skriptet hvilken kontekst det kjører i. På `/wasm/permissions/` ser du hva kontekstene betyr.

| Medlem | Signatur |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, bestemt under bygging av symbolet `CVR_SCRIPTING_CONTEXT_*`, uten vertskall) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / GameInternal / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (verdener får `Any`, rekvisitter får `Self` hos spilleren som satte ut rekvisitten og `Other` hos de andre spillerne, og avatarer får `None` i det gjeldende spillbygget) |

### Navnerommet `CVR`, med API-et til spillet

`LocalPlayer` (statisk) er spilleren som kjører denne klienten. Typen er tilgjengelig i verdener og rekvisitter. I avatarer fungerer bare medlemmer uten tilgangskontroll, altså `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` og lesemetodene i `CharacterController`.

| Medlem | Signatur |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (kameraet må være en del av innholdet ditt) |
| `Respawn` | `() → void` |

`LocalPlayer.CharacterController` (statisk) styrer bevegelse og fysikk for den lokale spilleren. Den har rundt 140 medlemmer. Alle er oppført på [LocalPlayer.CharacterController](/wasm/api/character-controller/).

| Medlem | Signatur |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)` og en overlasting uten rotasjon |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | se referansesiden |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| Les og endre innstillinger for gange, flyging, svømming, hopping, tyngdekraft og bakkekontakt | `GetMaxWalkSpeed()`, `SetJumpImpulse(float)`, `SetOverrideGravity(...)`, ... |

`Player` er et håndtak til en annen spiller eller den lokale spilleren.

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
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (kaster `NotImplementedException` i dette bygget) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

`Avatar`, `Prop` og `Portal` er håndtak til brukerinnhold. Metodenavnene følger mønsteret `Get*()`.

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

`AvatarPoint` er synspunktet eller stemmepunktet til en spiller. Synspunktet er et underobjekt til hodebeinet på avataren, så retningen fremover følger hodebeinet og samsvarer ikke alltid med kameraet. Bruk `Camera.main` når du sikter med trådkorset. Se [AvatarPoint i Vertsfunksjoner i CVR](api/cvr-bindings.md#avatarpoint).

| Medlem | Signatur |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World` er et håndtak til den gjeldende verdenen og er bare tilgjengelig i verdener. I det gjeldende spillbygget kaster alle medlemmene `NotImplementedException`. Fang opp unntaket hvis du bruker dem.

| Medlem | Signatur |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | egenskaper av typen `string` |

`WorldSettings` er statisk og fungerer bare i verdener.

| Medlem | Signatur |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

`CVRInput` (statisk) gir deg spillerens inndata i alle innholdstyper. Overstyringer med `Set*` når bare frem til spillet fra verdens virtuelle maskin, under `OnInputReady`. Se [CVRInput](/wasm/api/cvr-input/).

| Medlem | Signatur |
|---|---|
| `GetButtonDown` / `WasButtonDown` / `WasPressedThisFrame` / `WasReleasedThisFrame` | `(CVRButton) → bool` |
| `Movement` / `LastMovement` / `MovementDelta` | `static Vector3` |
| `Look` / `LastLook` / `LookDelta` | `static Vector2` |
| `InteractRight` / `InteractLeft` / `GripRight` / `GripLeft` (og variantene `Last*` / `*Delta`) | `static float` |
| `SetButton` | `(CVRButton, bool state) → void` |
| `SetAllButtons` | `(CVRButton buttons) → void` |
| `SetMovement` / `SetLook` | `(Vector3) → void` / `(Vector2) → void` |
| `SetInteractRight/Left` / `SetGripRight/Left` | `(float) → void` for hver |
| `CVRButton`, enum (flagg, `ulong`) | `Jump`, `Sprint`, `InteractRight`, `InteractLeft`, `GripRight`, `GripLeft` |

`CVRCamera`, `CVRPlayerCamera` og `CVRPortableCamera` finnes fortsatt som stubber i CCK. Medlemmene har ingen bindinger i denne CCK-versjonen og dette spillbygget, så unngå dem. Se [CVRCamera](/wasm/api/cvr-camera/).

### `WasmScripting.ProxyExtensions`

| Medlem | Signatur |
|---|---|
| `IsDestroyed` (utvidelsesmetode på `object`) | `() → bool` (returnerer sann når et proxyobjekt for `UnityEngine.Object` peker på en ressurs som er ødelagt) |

Dette er hele det CVR-spesifikke API-et. Kall assistenten foreslår utover dette, må komme fra standard UnityEngine eller standard `WasmScripting` som beskrevet ovenfor. Be den utelate kall den ikke kan finne der.

## Nettadresser du kan gi til assistenten

Disse sidene gir assistenten informasjonen den trenger for å velge riktige bindinger.

| Side | Hva assistenten finner der |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | Alle vertsfunksjonene i importmodulen `CVR`, ordnet etter kategori. |
| `/wasm/api/unity-surface/` | De rundt 280 bindingene som er tilgjengelige fra Unity-API-et. |
| `/wasm/api/not-exposed/` | Hva sandkassen sperrer. Da slipper du mange runder med spørsmål om hvorfor for eksempel `File.WriteAllText` ikke fungerer. |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`, `[ExternallyVisible]` og andre attributter. |
| `/wasm/events/` | Nøyaktige hendelsesnavn og signaturer fra enum-typen `ScriptEvent`. |
| `/wasm/permissions/` | Hva lenkerne tilbyr, og hvordan eier og tilgangsområde kontrolleres. |
| `/wasm/world-permissions/` | `FileStorageApiAllowed`, `AccessUserIdentity` og andre tillatelser. |
| `/wasm/unity-events-rewiring/` | Hvordan `[ExternallyVisible]` virker, og hva som skjer når det mangler. |
| `/wasm/serialization/` | Hvordan `[WasmSerialized]` virker, og forskjellen på tilstand mens skriptet kjører og tilstand som blir med ved lagring. |
| `/wasm/networking/` | Overlastinger av `Networking.SendMessage`, eksempler med `BufferWriter` og `BufferReader` og sendetyper. |
| `/wasm/api/buffer-reader-writer/` | Nøyaktig syntaks for pakking og utpakking. AI-verktøy finner ofte på overlastinger. |
| `/wasm/errors-and-debugging/` | Alle validator-ID-ene med tilhørende rettelser, og hvordan du leser spilloggen når et skript kompilerer, men ikke fungerer. |
| `/wasm/examples/` og `/wasm/examples/ports/` | Eksempler på løsninger du kan bruke, blant annet for å gjøre om UdonSharp-skript til WASM. |

Hvis verktøyet ditt har nettilgang, for eksempel Claude med WebFetch, Gemini med nettkilder eller ChatGPT med nettsøk, ber du det hente disse sidene og bruke dem som kilde.

## Råd for de ulike verktøyene

### Claude

Legg systeminstruksen i prosjektinstruksjonene. Samle nettadressene under «References» i samme instruks. Slå på WebFetch og be Claude lese bindingsoversikten før den svarer på spørsmål om API-et.

Claude har lett for å skrive XML-dokumentasjonskommentarer på flere avsnitt. Be om kommentarer på én linje og om å utelate dokumentasjonsstrenger og `<summary>`-blokker. Ett eksempel med `BufferWriter` og `BufferReader` er som regel nok til at Claude følger fremgangsmåten.

### Gemini

Systeminstruksen fungerer i Gem-konteksten, men Gemini faller raskere enn Claude tilbake på forslag som «jeg kan bare bruke `System.Net.Http`». Minn den derfor på kildene med noen meldingers mellomrom. Den offentlige nettadressen til dokumentasjonen fungerer som kilde.

Gemini forveksler noen ganger `Player`-klassen i CVR med `VRCPlayerApi` fra VRChat og blander metodene deres. Sjekk dette tidlig.

### ChatGPT (GPT-4o / o1 / o3 / 4.5)

Legg systeminstruksen i Custom Instructions eller i et prosjekt. Resonneringsmodellene (o1, o3) egner seg til å planlegge tabellen over meldingsmerker. Be dem beskrive formatet for dataene som sendes, før de skriver kode. 4o fungerer fint for skript i én fil. For større oppgaver med flere skriptkomponenter lønner det seg å planlegge først.

### Ollama og lokale modeller

Legg systeminstruksen i `SYSTEM` i Modelfile og hold den kort. Lokale modeller mister sammenhengen raskere. Til annet enn helt enkle skript bør du velge en modell med minst rundt 8 milliarder parametere.

Del opp større oppgaver. Planlegg først hvilke API-er du trenger, skriv skriptet og gå deretter gjennom koden. Hvert steg krever mindre kontekst enn om du ber modellen gjøre alt i én omgang.

## Mal for en melding til assistenten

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

Be modellen oppgi bindingene den vil bruke, og vente på bekreftelse før den skriver kode. Da fanger du opp de fleste API-ene den finner på.

## Vanlige feil i AI-genererte skript

Den vanligste feilen som ikke gir noen feilmelding, er at metoden en Button skal kalle, mangler `[ExternallyVisible]`. Koden ser riktig ut, kompilerer og kan lastes opp, men ingenting skjer når du trykker på knappen. Finn alle metodene som er koblet til `Button.onClick` i koden fra assistenten, og sjekk at de har attributtet.

`UnityEngine.Input.GetKey(...)` er bare bundet for verdensskript. Bruk `CVR.CVRInput.GetButtonDown(CVRButton.X)` i rekvisitter og avatarer, eller les aksene `CVRInput.Movement` og `Look`.

`System.IO.File`, `StreamReader` og `Path.Combine` er utilgjengelige. Bruk `WasmScripting.FileStorage` til varig lagring. Noen assistenter finner på en hjelpemetode kalt `FileStorage.WriteAllText`. Det som finnes, er `WriteFile(name, Span<byte>)` og en overlasting med `offset`. `HttpClient` og `UnityWebRequest` har heller ingen bindinger. CVR tilbyr HTTP gjennom en verdenstillatelse som er beskrevet på `/wasm/world-permissions/`.

WASM-modulen kjører på én tråd, så det hjelper lite å bruke `async Task` overalt. `async/await` fungerer, men gir deg ingen parallell kjøring, og du kan ikke bruke arbeidstråder. `UnityEngine.Object.Find` og `GameObject.Find` har bindinger og kan brukes mens skriptet kjører, men de er trege. Koble heller til referansene i Inspector.

AI-verktøy som har lært VRChats UdonSharp, kan foreslå ting som `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` og `SendCustomNetworkEvent`. Ingen av dem fungerer her. Se [Fra UdonSharp til WASM](/wasm/udonsharp-mapping/) for tilsvarende løsninger. VRChats interaksjonshendelse `override void Interact()` finnes heller ikke i WASM. Koble en `CVRInteractable` til metoden via en UnityEvent og sett `[ExternallyVisible]` på metoden.

Assistenten kan også tro at `[WasmSerialized]` tar vare på tilstanden mellom metodekall. Attributtet gjelder bare lagring og innlasting. Bruk vanlige felt til tilstand mens skriptet kjører.

## Sjekkliste før du publiserer

1. Klassen er `public partial` og arver fra `WasmScripting.WasmBehaviour`.
2. Hver metode som kalles via en lagret UnityEvent-lytter, er `public` og har `[ExternallyVisible]`. Koblingene i Inspector bruker nøyaktig de samme navnene som skriptet.
3. Skriptet importerer verken `System.IO`, `System.Net` eller `System.Reflection.Emit`, og unngår omfattende bruk av `System.Threading.Tasks`.
4. Hvert kall til Unity- og CVR-API-ene har en oppføring i `/wasm/api/cvr-bindings/` eller `/wasm/api/unity-surface/`. Gi assistenten skriptet sammen med bindingssidene og be den merke kall den ikke finner igjen der.
5. Nettverkskoden bruker `BufferWriter` og `BufferReader` og sjekker `sender` mot den forventede kilden når den tar imot en melding. Det kan være spilleren med lavest nettverks-ID, spilleren som satte ut rekvisitten, eller en bestemt mål-ID.
6. `[WasmSerialized]` står bare på felt du faktisk trenger å bevare ved lagring og innlasting. Tellere og selected[]-tabeller trenger det ikke.
7. Koden inneholder ingen hardkodede hemmeligheter. Trusselmodellen er den samme som for Lua, der alle klienter får hver eneste byte av skriptet.

## Når assistenten står fast

Vis den CCK-stubbene som bindingssidene viser til (for eksempel `CVR.Player`). De inneholder de faktiske metodesignaturene. Hvis det ikke holder, ber du om et lite testprogram som bare bruker de to eller tre bindingene du er usikker på. Last det opp. Jo mindre skriptet er, desto raskere finner du feilen.

Hvis et hendelseskall ikke når frem, limer du inn logglinjene med `[RewireUnityEvents]` fra byggingen og lar assistenten lese dem. En knapp som lyser opp når du holder pekeren over den, men som ikke utløser noe, dukker som regel opp der.

Gi assistenten spillets `Player.log` hvis skriptet kompilerer, men oppfører seg feil i spillet. Under [For AI-assistenter i Kompileringsfeil og feilsøking](/wasm/errors-and-debugging/#for-ai-assistants) står det hvordan du finner loggen, hvilke linjer du skal se etter, og hvordan du går frem.

Prøv et annet verktøy hvis du fortsatt står fast. Claude, Gemini og ChatGPT overser forskjellige ting. Et nytt blikk på koden kan hjelpe deg videre.

## Se også

[Hurtigstart](/wasm/quickstart/) viser hvordan du skriver et skript for hånd, og [Skriptskriving](/wasm/authoring/) tar for seg hele livsløpet. [Omkobling av Unity-hendelser](/wasm/unity-events-rewiring/) forklarer hvordan `[ExternallyVisible]` virker, og [Tillatelser](/wasm/permissions/) viser hva de ulike lenkerne tilbyr, og hvordan eier og tilgangsområde kontrolleres. [Fra UdonSharp til WASM](/wasm/udonsharp-mapping/) hjelper både assistenter og innholdsskapere som kommer fra VRChat. [Eksempler](/wasm/examples/) viser løsninger assistenten kan lære av.
