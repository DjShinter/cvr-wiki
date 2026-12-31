---
title: "AI-stöd för WASM-skript"
description: "Claude, Gemini, ChatGPT och lokala modeller för WASM-skript som kan kompileras och köras i ChilloutVR: sandlådans regler, systemprompt och checklista."
tags: [wasm, ai, authoring]
sourceHash: "9bedf9135059"
---

AI-assistenter kan skriva WASM-skript för CVR när de från början får tydliga uppgifter om vad sandlådan tillåter. Ge assistenten systemprompten och översikten över CVR:s egna API nedan och kontrollera sedan resultatet mot checklistan längre ned. De flesta fel i AI-genererade skript beror på ett fåtal saker, som att `[ExternallyVisible]` saknas, att assistenten utgår från VRChat eller att prop- och avatarskript gör anrop som bara fungerar i världar.

CVR:s WASM-skript skrivs i C# och kompileras i förväg till en WebAssembly-modul som spelet kör i en sandlåda. Skripten har tillgång till ett litet, tydligt avgränsat API. AI-assistenter utgår ofta från att hela .NET-biblioteket och alla Unitys API:er finns tillgängliga. Resultatet kan då bli kod som går att kompilera i ett vanligt C#-projekt, men som orsakar byggfel i CCK eller saknar effekt vid körtid utan att ge något felmeddelande.

## Markdown-sidor som underlag [#give-the-assistant-the-raw-pages]

Verktyg som hämtar webbsidor ger ofta en sammanfattning av den renderade sidan och utelämnar kodblocken. Ge därför assistenten Markdown-versionerna. Lägg till `.md` i slutet av en sidas adress (till exempel https://cvr.wiki/wasm/api/cvr-input.md). Hela avsnitt finns på https://cvr.wiki/wasm/llms-full.txt och https://cvr.wiki/wasm/api/llms-full.txt, och sidindexet finns på https://cvr.wiki/llms.txt. För propskript är [Guiden till propskript](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md) det kortaste underlaget som innehåller korrekta uppgifter om vilka medlemmar i Physics, Camera, Input och CVR:s API:er som fungerar, samt ett fungerande exempel på stråltest.

## Förutsättningar för AI-assistenten [#what-the-ai-must-understand-before-it-writes-a-line]

Klistra in följande text i systemprompten, i projektinstruktionerna i Claude, i kontexten för en Gem i Gemini, i Custom Instructions i ChatGPT eller under `SYSTEM` i en Ollama Modelfile.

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

## Översikt över CVR:s egna bindningar [#cvr-specific-binding-surface-snapshot]

> Översikten gäller CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86) och behöver därför kontrolleras vid varje ny CCK-version. Unitys del av API:t finns under [Bindningsöversikten](/wasm/api/bindings-surface/), där typer som bara fungerar i världar är markerade.

Större delen av API:t kommer från Unity. Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D och övriga typer fungerar enligt Unitys dokumentation, med undantag för medlemmar som bara har effekt i världar. Klasserna nedan har lagts till av CVR och finns därför inte i Unitys dokumentation. För resten bör AI-verktyget utgå från Unitys dokumentation. Tabellerna visar vilka medlemmar som finns, vilka argument de tar emot och vad de returnerar. De enskilda API-sidorna beskriver medlemmarna mer ingående, så ge assistenten länkar till dem innan den skriver mer avancerad kod.

### Namnrymden `WasmScripting`, basklass och tjänster vid körtid [#wasmscripting-namespace-base-behaviour-and-runtime-services]

`WasmBehaviour` är basklassen som skriptklasserna ärver från.

| Medlem | Signatur | Kommentar |
|---|---|---|
| `[ExternallyVisible]` (attribut på metoder) | ingen | Krävs på varje publik metod som anropas av beständiga Unity-händelser eller `TriggerScriptEvent`. Utan attributet får anropet ingen effekt. |
| `[WasmSerialized]` (attribut på fält) | ingen | Överför ett privat fälts värde från redigeraren till bygget utan att visa fältet i Inspector. Använd `[SerializeField]` för fält som ska kunna ändras där. Attributet fungerar varken som sparsystem eller för tillstånd vid körtid. |

`BufferWriter` (en klass, `IDisposable`) och `BufferReader` (en `ref struct`) packar och packar upp meddelandenas byte. Hela referensen finns under [BufferReader och BufferWriter](/wasm/api/buffer-reader-writer/).

| Medlem | Signatur |
|---|---|
| `BufferWriter` konstruktor | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`, `(T? value)`, `(ReadOnlySpan<T> value)`, `(T[] value)` där `T : unmanaged` |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`, `(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| `BufferReader` konstruktor | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`, `(out T? value)`, `(out ReadOnlySpan<T> value)`, `(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`, `(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

`FileStorage` är ett API för världar som fungerar ungefär som ett nyckel-värdelager och kräver `WorldPermissions.FileStorageApiAllowed`. Filerna ligger i `ChilloutVR/WorldData/<worldId>/LocalStorage/` under den lokala mappen för programdata. I den aktuella spelbuilden kräver även skapandet av en fil `FileStorageReadRawFiles`. Ett anrop till `ReadFile` med ett filnamn som saknas kastar ett undantag, och `WriteFile` med en förskjutning större än 0 lägger till data i slutet av hela filen. Mer information finns under [Fillagring](/wasm/file-storage/).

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

`WorldPermissions` begär behörigheter från spelaren vid körtid.

| Medlem | Signatur |
|---|---|
| `CurrentPermissions` | statisk `WorldPermissions` (behörigheter som är beviljade för tillfället) |
| `Request` | `static (WorldPermissions permissions) → void` (högst en förfrågan varje gång världen läses in, se [Världsbehörigheter](/wasm/world-permissions/)) |
| Fält: `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (4 MB som standard) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

`WasmUtils` ger skriptet information om vilken kontext det körs i. På `/wasm/permissions/` förklaras vad varje kontext innebär. Undantag från spelet når en Release-build som `WasmRemoteException` och kapslas in vid en Debug-build. Fånga därför `Exception` och läs `GetBaseException()` ([Undantag i skriptet](/wasm/errors-and-debugging/#exceptions-in-your-script)).

| Medlem | Signatur |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, fastställs vid bygget av preprocessorsymbolen `CVR_SCRIPTING_CONTEXT_*` utan anrop till spelet) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (världar `Any`, props `Self` hos spelaren som spawnade propen och `Other` hos övriga, avatarer `None` i den aktuella spelbuilden) |

### Namnrymden `CVR`, spelets API [#cvr-namespace-game-side-surface]

`Networking` är meddelandebussen mellan klienter som kör samma innehåll. I spelet finns den och `SendType` i namnrymden `CVR`, medan CCK-versionen av API:t som Unity kompilerar mot har dem i `WasmScripting`. Använd därför båda `using`-satserna. API:t fungerar i världar, props och avatarer, inklusive avatarskript, men kopian på klienten hos spelaren som bär avataren kan inte nå kopiorna hos övriga klienter ([Nätverkssynkronisering](/wasm/networking/#avatar-scripts)).

| Medlem | Signatur |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (händelse som kan tilldelas) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (platshållare i den aktuella spelbuilden som inte returnerar någon verklig spelare, så använd i stället [mönstret med lägst nätverks-ID](/wasm/networking/#authority-patterns)) |
| `Ping` | egenskap av typen `int` |
| `GetServerStartTime` | `() → long` (returnerar 0 i den aktuella spelbuilden) |
| `GetServerUptime` | `() → long` (aktuell Unix-tid i ms från spelarens egen klocka i den aktuella spelbuilden) |
| `SendType` | uppräkningstyp: `Unreliable`, `UnreliableSequenced`, `Reliable` (de två första skickas båda utan leveransgaranti) |

`LocalPlayer` (statisk klass) representerar spelaren som kör den lokala klienten och är tillgänglig i världar och props. I avatarer fungerar endast följande medlemmar: `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` och läsmetoderna i `CharacterController`.

| Medlem | Signatur |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (kameran måste finnas i det egna innehållet) |
| `Respawn` | `() → void` |

`LocalPlayer.CharacterController` (statisk klass) hanterar den lokala spelarens rörelser och fysik. Alla cirka 140 medlemmar finns under [LocalPlayer.CharacterController](/wasm/api/character-controller/).

| Medlem | Signatur |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)` och en överlagring utan rotation |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | se referenssidan |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| Läs- och skrivmetoder för gång, flygning, simning, hopp, gravitation och markkontakt | `GetMaxWalkSpeed()`, `SetJumpImpulse(float)`, `SetOverrideGravity(...)`, ... |

`Player` är ett handtag till en annan spelare eller den lokala spelaren.

| Medlem | Signatur |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string` (kräver `AccessUserIdentity`) |
| `GetUsername` | `() → string` (kräver ingen behörighet) |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (kastar undantag i den aktuella builden, fånga `Exception` i stället för `NotImplementedException`) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

`Avatar`, `Prop` och `Portal` är handtag till användarskapat innehåll. Metodnamnen följer mönstret `Get*()`.

| Medlem | Avatar | Prop | Portal |
|---|---|---|---|
| `GetAllAvatars` / `GetAllProps` (statisk) | `() → Avatar[]` | `() → Prop[]` | ej tillämpligt |
| `GetCurrentAvatar` / `GetCurrentProp` (statisk) | `() → Avatar` | `() → Prop` | ej tillämpligt |
| `GetWearer` / `GetSpawner` | `() → Player` | `() → Player` | egenskapen `Spawner → Player` |
| `GetName` / `GetContentId` | båda `() → string` | båda `() → string` | ej tillämpligt |
| `GetRootObject` / `GetRootTransform` | `() → GameObject` / `() → Transform` | samma | egenskaperna `RootObject` / `RootTransform` |
| `GetPosition` / `SetPosition` | ej tillämpligt | ej tillämpligt | `() → Vector3` / `(Vector3) → void` |
| `GetRotation` / `SetRotation` | ej tillämpligt | ej tillämpligt | `() → Quaternion` / `(Quaternion) → void` |
| `IsAnchored` | ej tillämpligt | ej tillämpligt | `() → bool` |
| `Destroy` | ej tillämpligt | `() → void` | ej tillämpligt |
| `SetCollisionExcludeLayers` | `(LayerMask) → void` | `(LayerMask) → void` | ej tillämpligt |
| `GetCollisionExcludeLayers` / `ResetCollisionExcludeLayers` | båda | båda | ej tillämpligt |

`AvatarPoint` är spelarens vypunkt eller röstposition. Vypunkten är ett barn till avatarens huvudben, så dess framåtriktning följer huvudbenet och stämmer inte exakt överens med kamerans riktning. Använd `Camera.main` för att sikta utifrån hårkorset. Mer information finns i [avsnittet om AvatarPoint på sidan om CVR:s API](api/cvr-bindings.md#avatarpoint).

| Medlem | Signatur |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World` är handtaget till den aktuella världen och finns bara för världsskript. I den aktuella spelbuilden kastar alla medlemmar undantag i världsskript (loggen anger `NotImplementedException`, men skriptet får `WasmRemoteException`, som dessutom kapslas in vid en Debug-build). Fånga därför `Exception` eller undvik anropen.

| Medlem | Signatur |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | egenskap av typen `string` |

`WorldSettings` är en statisk klass som bara är tillgänglig i världar.

| Medlem | Signatur |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

`CVRInput` (statisk klass) ger alla innehållstyper tillgång till spelarens insignaler. Åsidosättningar via `Set*` når bara spelet vid anrop i `OnInputReady` från ett världsskript. Se [CVR:s insignaler](/wasm/api/cvr-input/).

| Medlem | Signatur |
|---|---|
| `GetButtonDown` / `WasButtonDown` / `WasPressedThisFrame` / `WasReleasedThisFrame` | `(CVRButton) → bool` |
| `Movement` / `LastMovement` / `MovementDelta` | `static Vector3` |
| `Look` / `LastLook` / `LookDelta` | `static Vector2` |
| `InteractRight` / `InteractLeft` / `GripRight` / `GripLeft` (och varianterna `Last*` / `*Delta`) | `static float` |
| `SetButton` | `(CVRButton, bool state) → void` |
| `SetAllButtons` | `(CVRButton buttons) → void` |
| `SetMovement` / `SetLook` | `(Vector3) → void` / `(Vector2) → void` |
| `SetInteractRight/Left` / `SetGripRight/Left` | `(float) → void` för alla |
| Uppräkningstypen `CVRButton` (flaggor, `ulong`) | `Jump`, `Sprint`, `InteractRight`, `InteractLeft`, `GripRight`, `GripLeft` |

`CVRCamera`, `CVRPlayerCamera` och `CVRPortableCamera` finns bara i CCK-versionen av API:t som Unity kompilerar mot. De saknas i API:t som används vid bygget av skriptet, så ett skript som använder namnen går att kompilera i Unity men orsakar byggfel i CCK (`CS0246` eller `CS0103`, eller `CS0234` om namnet skrivs som `CVR.CVRCamera`). Använd i stället `Camera.main` och egna kameror (se [CVR:s kameror](/wasm/api/cvr-camera/)). `CVRUtils.CrashVM()` stoppar avsiktligt innehållets skript och finns bara i WASM-bygget, så placera anropet innanför `#if CVR_SCRIPTING_ENVIRONMENT`.

### `WasmScripting.ProxyExtensions` [#wasmscriptingproxyextensions]

| Medlem | Signatur |
|---|---|
| `IsDestroyed` (utökningsmetod för `object`) | `() → bool` (true när objektet som en referens pekar på har förstörts. `obj == null` gör samma kontroll) |

Tabellerna täcker hela CVR:s egna API. Andra anrop som assistenten föreslår måste finnas i UnityEngine eller i `WasmScripting` enligt referensen ovan. Assistenten ska avstå från att skriva kod som använder påhittade API:er.

## Referenssidor för assistenten [#urls-to-feed-the-ai-or-have-it-fetch]

Följande sidor ger assistenten mycket användbart underlag i förhållande till hur mycket plats de tar i kontextfönstret.

| Sida | Underlag för assistenten |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | Alla medlemmar i CVR:s API, indelade efter funktion. |
| `/wasm/api/unity-surface/` | Hur Unitys API fungerar i skript, vilka objekt skript får ändra, vilka typer och medlemmar som bara fungerar i världar, säkerhetsgränserna och vilka Unity 2022-namn som ska användas. |
| `/wasm/api/types/` | En sida per typ med alla medlemmar som har bindningar och uppgifter om var de fungerar, till exempel `/wasm/api/types/unityengine/transform/`. |
| `/wasm/api/not-exposed/` | Vad sandlådan förhindrar. Minskar behovet av följdfrågor om varför exempelvis `File.WriteAllText` inte fungerar. |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`, `[ExternallyVisible]` med flera. |
| `/wasm/events/` | De exakta namnen och signaturerna för händelserna. |
| `/wasm/permissions/` | Vilka anrop och objekt världar, props och avatarer har tillgång till. |
| `/wasm/world-permissions/` | Hur skript begär `AccessUserIdentity`, `FileStorageApiAllowed` och lagringskvoten från spelaren och hanterar svar där bara en del av begäran beviljas. |
| `/wasm/unity-events-rewiring/` | Hur `[ExternallyVisible]` fungerar genom hela anropskedjan och vad som händer om attributet saknas. |
| `/wasm/serialization/` | Hur `[WasmSerialized]` fungerar och vilka värden från Inspector som når skriptet. |
| `/wasm/networking/` | Överlagringar av `Networking.SendMessage`, användningsmönster för `BufferWriter` och `BufferReader` samt sändningstyper. |
| `/wasm/api/buffer-reader-writer/` | Exakt syntax för att packa och packa upp meddelanden (AI-verktyg hittar ofta på överlagringar). |
| `/wasm/errors-and-debugging/` | Alla validerarens diagnoskoder med tillhörande åtgärder och hur spelloggen läses när ett skript går att kompilera men inte fungerar. |
| `/wasm/examples/` och `/wasm/examples/ports/` | Genomarbetade exempel, bland annat porteringar från UdonSharp till WASM. |

Om verktyget kan hämta webbsidor (Claude med WebFetch, Gemini med stöd för webbkällor eller ChatGPT med webbläsning), be det hämta sidorna från adresserna ovan i stället för att utgå från sina träningsdata.

## Inställningar för respektive assistent [#tool-specific-notes]

| Verktyg | Plats för regelblocket | Att tänka på |
| --- | --- | --- |
| Claude | Projektinstruktionerna, med adresserna samlade under rubriken ”Referenser” i samma block. Aktivera WebFetch och be assistenten läsa bindningssidan innan den svarar på API-frågor. | Assistenten skriver långa XML-dokumentationskommentarer, så be om kommentarer på en rad utan `<summary>`-block. Ett exempel med `BufferWriter` och `BufferReader` brukar räcka för att assistenten ska kunna följa mönstret. |
| Gemini | En Gem. Den publika dokumentationens webbadress fungerar bra som källa. | Assistenten faller snabbt tillbaka på förslag om att använda `System.Net.Http`, så be den läsa källorna igen med några svar emellan. Den förväxlar också CVR:s `Player` med VRChats `VRCPlayerApi`. |
| ChatGPT (GPT-4o, o1, o3, 4.5) | Custom Instructions eller ett projekt. | Resonemangsmodellerna är bra på att planera tabeller med meddelandetaggar, så be om överföringsformatet innan koden skrivs. 4o fungerar bra för skript i en enda fil, medan större upplägg fungerar bättre om modellen får planera först. |
| Ollama och lokala modeller | `SYSTEM` i Modelfile. Håll texten kort eftersom lokala modeller snabbare tappar sammanhanget. | Undvik modeller med färre än cirka 8 miljarder parametrar för annat än mycket enkla skript. Dela upp större uppgifter i omgångar (planera vilka API:er som behövs, skriv kod, granska) så att varje omgång ryms i ett mindre kontextfönster. |

## Mall för användarmeddelandet [#a-user-message-prompt-template]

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

De flesta påhittade API:er upptäcks tidigt om modellen först får lista bindningarna och sedan invänta godkännande innan den skriver koden.

## Vanliga fel i AI-genererade skript [#common-pitfalls-ai-assistants-fall-into]

Det vanligaste felet som inte ger något felmeddelande är att metoden som en Button anropar saknar `[ExternallyVisible]`. Koden ser korrekt ut och går att kompilera och ladda upp, men knapptryckningarna får ingen effekt. Sök efter varje metod som `Button.onClick` pekar på i assistentens kod och kontrollera att attributet finns.

`UnityEngine.Input.GetKey(...)` har bara en bindning för världsskript. I props och avatarer används i stället `CVR.CVRInput.GetButtonDown(CVRButton.X)` eller axlarna `CVRInput.Movement` och `Look`.

`System.IO.File`, `StreamReader` och `Path.Combine` saknas. Data som ska bevaras mellan besök lagras via `WasmScripting.FileStorage`, som bara fungerar i världsskript. Vissa AI-assistenter hittar på en hjälpmetod, `FileStorage.WriteAllText`, men den tillgängliga metoden är `WriteFile(name, Span<byte>)` (med ytterligare en överlagring som tar `offset`). Även `HttpClient` och `UnityWebRequest` saknas. Den aktuella spelbuilden har inget HTTP-API för skript, utan HTTP-behörigheten för världar sparas bara.

Det finns ingen vinst med att använda `async Task` överallt, eftersom skripten körs på en enda tråd. `async/await` fungerar men ger ingen parallell körning, och arbetstrådar kan inte startas. `GameObject.Find` och `Transform.Find` har bindningar (metodfamiljen `FindObjectOfType` saknar dem), men sökningarna är långsamma. Referenser som kopplas direkt i Inspector fungerar bättre.

AI-verktyg som tränats på VRChats UdonSharp föreslår ofta `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` och `SendCustomNetworkEvent`, som alla saknar motsvarighet i den här formen. En referens för portering finns under [Från UdonSharp till CVR WASM](/wasm/udonsharp-mapping/). VRChats interaktionshändelse `override void Interact()` saknas också i WASM. Koppla i stället en `CVRInteractable` till metoden via ett UnityEvent och märk metoden med `[ExternallyVisible]`.

Assistenter antar också att `[WasmSerialized]` bevarar tillstånd mellan metodanrop eller sparar det mellan besök. Attributet överför bara ett privat fälts värde från redigeraren till bygget. Tillstånd vid körtid lagras i vanliga fält och data som behöver bevaras mellan besök lagras via `FileStorage`.

## Checklista inför publicering [#verification-checklist-before-you-ship]

1. Kontrollera att klassen deklareras som `public partial` och ärver från `WasmScripting.WasmBehaviour`.
2. Kontrollera att varje metod som en beständig lyssnare för UnityEvent pekar på är `public`, har `[ExternallyVisible]` och att kopplingarna i Inspector stämmer exakt med metodnamnen i skriptet.
3. Kontrollera att inga importer av `System.IO`, `System.Net` eller `System.Reflection.Emit` förekommer och att `System.Threading.Tasks` inte används i större omfattning.
4. Slå upp varje anrop till Unitys och CVR:s API:er på motsvarande sida under `/wasm/api/types/` eller på `/wasm/api/cvr-bindings/`. En snabb stickprovskontroll är att ge skriptet och sidorna till assistenten och be den markera varje anrop den inte kan hitta i referensen.
5. Kontrollera att nätverkskoden använder `BufferWriter` och `BufferReader`. Vid mottagning ska koden jämföra `sender` med den förväntade avsändaren (spelaren med skrivrätt enligt mönstret med lägst nätverks-ID, spelaren som spawnade propen, ett angivet ID och så vidare) och kontrollera meddelandets längd innan det läses.
6. Kontrollera att privata fält som anges i Inspector har `[SerializeField]` och att `[WasmSerialized]` inte används på räknare eller selected[]-arrayer.
7. Kontrollera att inga hemligheter är hårdkodade. Hotbilden är densamma som i Lua, eftersom hela skriptet skickas byte för byte till varje klient.
8. Kontrollera att inget skript lägger till någon av de egna `WasmBehaviour`-klasserna med `AddComponent<T>()`, som kastar undantag i den aktuella spelbuilden. Skriptkomponenten ska sitta på sitt objekt i Unity, med kryssrutan avmarkerad om komponenten ska vara inaktiverad från början. Aktivera den från kod med `enabled = true`.
9. Testa i spelet utöver Play Mode i Unity. Testa en värld med Build & Test, ladda upp och spawna en prop (Build & Test spawnar inte props i den aktuella spelbuilden) och testa nätverksfunktioner och kod som bara körs för ägaren med uppladdat innehåll och en andra klient.

## Felsökning med AI-assistenten [#what-to-do-when-the-ai-is-stuck]

Visa assistenten sidan om CVR:s API för CVR-typer (exempelvis `CVR.Player`), där de exakta signaturerna finns. För en Unity-medlem, visa typens sida, där det framgår om medlemmen har en bindning och där det finns länkar till Unitys dokumentation. Om det inte räcker, be assistenten skriva ett litet testprogram som bara använder de två eller tre bindningar som behöver undersökas och ladda upp det. Ju mindre skriptet är, desto snabbare går det att hitta problemet.

Om ett händelseanrop inte når fram, ge assistenten raderna märkta `[RewireUnityEvents]` i byggloggen. Där brukar orsaken framgå när en knapp markeras medan pekaren är över den men aldrig utlöser något anrop.

Om ett skript går att kompilera men inte fungerar som avsett i spelet, ge assistenten spelets `Player.log`. [Avsnittet för AI-assistenter i Kompileringsfel och felsökning](/wasm/errors-and-debugging/#for-ai-assistants) beskriver arbetsgången, var loggen finns och vilka rader som är relevanta.

Prova en annan assistent om den första inte kommer vidare. Claude, Gemini och ChatGPT har olika kunskapsluckor, så en ny bedömning kan ofta lösa problemet.

## Vidare läsning [#see-also]

[Introduktion till WASM](/wasm/quickstart/) visar hur ett skript skrivs för hand, och [Skriptarbete i WASM](/wasm/authoring/) beskriver hela livscykeln. [Omkoppling av Unity-händelser](/wasm/unity-events-rewiring/) förklarar hur `[ExternallyVisible]` fungerar genom hela anropskedjan. [Behörigheter](/wasm/permissions/) beskriver vilka anrop och objekt varje innehållstyp har tillgång till. [Från UdonSharp till CVR WASM](/wasm/udonsharp-mapping/) hjälper både assistenter och skapare som kommer från VRChat. Under [Exempel](/wasm/examples/) finns mönster som assistenten kan lära sig av.
