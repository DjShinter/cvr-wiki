---
title: "AI-stöd för WASM-skript"
description: "Vägledning för att skriva WASM-skript som går att kompilera och köra i CVR med hjälp av Claude, Gemini, ChatGPT eller en lokal Ollama-modell, med sandlådans regler, en färdig systemprompt och en checklista."
tags: [wasm, ai, authoring]
sourceHash: "74bbd85c48e0"
---

För att en AI-assistent ska kunna skriva fungerande WASM-skript för CVR behöver den först få veta vad sandlådan tillåter. Ge assistenten systemprompten och ögonblicksbilden av CVR:s API nedan och granska sedan resultatet med checklistan längre ned på sidan. När ett AI-skrivet skript inte fungerar beror det oftast på att `[ExternallyVisible]` saknas, att assistenten har utgått från hur VRChat fungerar eller att ett propskript eller avatarskript gör anrop som bara fungerar i världar.

CVR:s WASM-skript skrivs i C# och kompileras av NativeAOT till en `.wasm`-modul som CVR-klienten kör med [Wasmtime](https://wasmtime.dev). Värdens API är litet och tydligt avgränsat, men AI-assistenter utgår ofta från att hela .NET:s basklassbibliotek finns tillgängligt. Resultatet kan bli kod som går att kompilera i ett vanligt C#-projekt men som valideraren underkänner när CCK bygger innehållet, eller som körs utan att få någon effekt.

## Markdown-sidor som underlag [#give-the-assistant-the-raw-pages]

Verktyg som hämtar webbsidor sammanfattar ofta den renderade sidan och utelämnar kodblocken. Ge därför assistenten Markdown-versionerna. Lägg till `.md` i slutet av adressen för en enskild sida (till exempel https://cvr.wiki/wasm/api/cvr-input.md). Hela avsnitt finns på https://cvr.wiki/wasm/llms-full.txt och https://cvr.wiki/wasm/api/llms-full.txt, medan sidindexet finns på https://cvr.wiki/llms.txt. För propskript är [Guiden till propskript](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md) det kortaste underlaget som täcker det som behövs. Där framgår vilka enskilda medlemmar i Physics, Camera, Input och CVR:s API:er som fungerar i props, och det finns ett fungerande exempel på stråltest.

## Systemprompt inför kodskrivning [#what-the-ai-must-understand-before-it-writes-a-line]

Klistra in blocket som systemprompt i projektinstruktionerna i Claude, i kontexten för en Gem i Gemini, bland de anpassade instruktionerna i ChatGPT eller under `SYSTEM` i en Modelfile för Ollama.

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

## Ögonblicksbild av CVR:s bindningar [#cvr-specific-binding-surface-snapshot]

> Uppgifterna gäller CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86) och behöver kontrolleras på nytt för varje ny CCK-version. Unity-bindningarna finns i [Bindningsöversikten](/wasm/api/bindings-surface/), där det också framgår vilka typer som bara fungerar i världar.

Merparten av API:t kommer från Unity. Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D och övriga Unity-typer fungerar som Unitys dokumentation beskriver, med undantag för medlemmar som bara fungerar i världar och därför inte får någon effekt i props och avatarer. Avsnitten nedan tar upp CVR:s egna klasser, som saknas i Unitys dokumentation. För övriga typer ska assistenten utgå från Unitys dokumentation.

Tabellerna visar vilka medlemmar som finns, vilka argument de tar emot och vad de returnerar. Referenssidan för varje API går igenom detaljerna och bör ges till assistenten innan den skriver mer avancerad kod.

### Basklass och tjänster i namnrymden `WasmScripting` [#wasmscripting-namespace-base-behaviour-and-runtime-services]

Skripten ärver från basklassen `WasmBehaviour`.

| Medlem | Signatur | Anmärkningar |
|---|---|---|
| `[ExternallyVisible]` (attribut på metoder) | ingen | Krävs på alla publika metoder som anropas via en beständig lyssnare för UnityEvent eller via `TriggerScriptEvent`. Saknas attributet får anropet ingen effekt. |
| `[WasmSerialized]` (attribut på fält) | ingen | Bevarar fältets värde när innehållet sparas och läses in. Attributet är inte avsett för tillstånd mellan återanrop. |

`Networking` förmedlar meddelanden mellan klienter som kör samma innehåll. Det stöder världar, props och avatarer, och eftersom anropen inte gör några åtkomstkontroller fungerar de även i avatarskript.

| Medlem | Signatur |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (en delegat kan tilldelas händelsen) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (en platshållare som inte returnerar någon faktisk spelare i den aktuella spelbuilden, så använd i stället [mönstret med lägst nätverks-ID](/wasm/networking/#authority-patterns)) |
| `Ping` | egenskap av typen `int` |
| `GetServerStartTime` | `() → long` (Unix-tid i millisekunder) |
| `GetServerUptime` | `() → long` (ms) |
| `SendType` | Uppräkningstyp med värdena `Unreliable`, `UnreliableSequenced`, `Reliable` (de två första innebär att meddelandet skickas utan leveransgaranti) |

`BufferWriter` (en klass som implementerar `IDisposable`) packar meddelandedata som en följd av byte, som sedan packas upp med `BufferReader` (en `ref struct`). Den fullständiga referensen finns under [BufferReader och BufferWriter](/wasm/api/buffer-reader-writer/).

| Medlem | Signatur |
|---|---|
| Konstruktor för `BufferWriter` | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`, `(T? value)`, `(ReadOnlySpan<T> value)`, `(T[] value)` där `T : unmanaged` |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`, `(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| Konstruktor för `BufferReader` | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`, `(out T? value)`, `(out ReadOnlySpan<T> value)`, `(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`, `(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

`FileStorage` fungerar ungefär som ett nyckel-värdelager och kan bara användas i världar med behörigheten `WorldPermissions.FileStorageApiAllowed`. Filerna lagras i `ChilloutVR/WorldData/<worldId>/LocalStorage/` under mappen för lokala programdata. I den aktuella spelbuilden krävs även `FileStorageReadRawFiles` för att skapa en fil. Om filen inte finns kastar `ReadFile` ett undantag, och om förskjutningen är större än 0 lägger `WriteFile` till data i slutet av filen. Mer information finns under [Fillagring](/wasm/file-storage/).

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

Skriptet kan begära behörigheter av användaren vid körning via `WorldPermissions`.

| Medlem | Signatur |
|---|---|
| `CurrentPermissions` | statisk `WorldPermissions` (de behörigheter som för närvarande är beviljade) |
| `Request` | `static (WorldPermissions permissions) → void` (en gång per session) |
| Fälten är `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (4 MB som standard) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

Skriptet kan använda `WasmUtils` för att avgöra vilken kontext det körs i. De olika kontexterna beskrivs på `/wasm/permissions/`.

| Medlem | Signatur |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, fastställs under bygget av preprocessorsymbolen `CVR_SCRIPTING_CONTEXT_*` och kräver inget anrop till värden) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / GameInternal / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (`Any` i världar, `Self` hos spelaren som spawnade propen och `Other` hos övriga spelare, `None` i avatarer i den aktuella spelbuilden) |

### Spelets API i namnrymden `CVR` [#cvr-namespace-game-side-surface]

Den statiska klassen `LocalPlayer` representerar spelaren som kör klienten och är tillgänglig i världar och props. I avatarskript fungerar bara medlemmarna som saknar åtkomstkontroll, alltså `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` och läsmetoderna i `CharacterController`.

| Medlem | Signatur |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (kameran måste ingå i skriptets eget innehåll) |
| `Respawn` | `() → void` |

Den statiska klassen `LocalPlayer.CharacterController` hanterar den lokala spelarens rörelser och fysik. Samtliga cirka 140 medlemmar finns i referensen för [LocalPlayer.CharacterController](/wasm/api/character-controller/).

| Medlem | Signatur |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)`, samt en överlagring utan rotationsargument |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | se referenssidan |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| Läs- och skrivmetoder för inställningar för gång, flygning, simning, hopp, gravitation och markkontakt | `GetMaxWalkSpeed()`, `SetJumpImpulse(float)`, `SetOverrideGravity(...)`, ... |

`Player` är ett handtag som kan avse den lokala spelaren eller en annan spelare.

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
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (båda kastar `NotImplementedException` i den aktuella spelbuilden) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

Handtagen `Avatar`, `Prop` och `Portal` ger tillgång till användarinnehåll och följer namnmönstret `Get*()` för sina metoder.

| Medlem | Avatar | Prop | Portal |
|---|---|---|---|
| `GetAllAvatars` / `GetAllProps` (statiska) | `() → Avatar[]` | `() → Prop[]` | saknas |
| `GetCurrentAvatar` / `GetCurrentProp` (statiska) | `() → Avatar` | `() → Prop` | saknas |
| `GetWearer` / `GetSpawner` | `() → Player` | `() → Player` | egenskapen `Spawner → Player` |
| `GetName` / `GetContentId` | båda `() → string` | båda `() → string` | saknas |
| `GetRootObject` / `GetRootTransform` | `() → GameObject` / `() → Transform` | samma | egenskaperna `RootObject` / `RootTransform` |
| `GetPosition` / `SetPosition` | saknas | saknas | `() → Vector3` / `(Vector3) → void` |
| `GetRotation` / `SetRotation` | saknas | saknas | `() → Quaternion` / `(Quaternion) → void` |
| `IsAnchored` | saknas | saknas | `() → bool` |
| `Destroy` | saknas | `() → void` | saknas |
| `SetCollisionExcludeLayers` | `(LayerMask) → void` | `(LayerMask) → void` | saknas |
| `GetCollisionExcludeLayers` / `ResetCollisionExcludeLayers` | båda | båda | saknas |

`AvatarPoint` anger spelarens vypunkt eller röstposition. Eftersom vypunkten ligger under avatarens huvudben i hierarkin följer dess framåtriktning huvudbenet och kan därför avvika från kamerans. För siktning längs hårkorset används `Camera.main`. Mer information finns i [avsnittet om AvatarPoint i CVR:s värdfunktioner](api/cvr-bindings.md#avatarpoint).

| Medlem | Signatur |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World` är ett handtag till den aktuella världen och är endast tillgängligt för världsskript. I den aktuella spelbuilden kastar alla medlemmar `NotImplementedException`, så koden behöver antingen fånga undantaget eller undvika anropen.

| Medlem | Signatur |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | egenskap av typen `string` |

Den statiska klassen `WorldSettings` är bara tillgänglig i världar.

| Medlem | Signatur |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

Den statiska klassen `CVRInput` ger alla innehållstyper tillgång till spelarens insignaler. Åsidosättningar via `Set*` når bara spelet om anropet görs i `OnInputReady` i världens virtuella maskin. Mer information finns under [CVR:s insignaler](/wasm/api/cvr-input/).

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

`CVRCamera`, `CVRPlayerCamera` och `CVRPortableCamera` finns kvar som stubbar i CCK, men deras medlemmar ska undvikas eftersom den aktuella CCK-versionen och spelbuilden saknar bindningar för dem. Begränsningarna beskrivs under [CVRCamera](/wasm/api/cvr-camera/).

### `WasmScripting.ProxyExtensions` [#wasmscriptingproxyextensions]

| Medlem | Signatur |
|---|---|
| `IsDestroyed` (utökningsmetod för `object`) | `() → bool` (returnerar true om proxyn för ett `UnityEngine.Object` pekar på en resurs som har förstörts) |

Tabellerna omfattar alla CVR:s egna bindningar. För övriga anrop ska assistenten hålla sig till standard-API:erna i UnityEngine och `WasmScripting` enligt referensen ovan och utelämna sådant som den har hittat på.

## Referenssidor för assistenten [#urls-to-feed-the-ai-or-have-it-fetch]

De här sidorna ger assistenten mycket användbart underlag i förhållande till hur mycket plats de tar i kontextfönstret.

| Sida | Innehåll |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | En katalog över samtliga värdfunktioner i importmodulen `CVR`, indelade efter funktion. |
| `/wasm/api/unity-surface/` | De delar av Unitys API som skripten kommer åt genom omkring 280 bindningar. |
| `/wasm/api/not-exposed/` | Sandlådans begränsningar, som förklarar varför till exempel `File.WriteAllText` inte fungerar och minskar behovet av följdfrågor. |
| `/wasm/api/available-attributes/` | C#-attribut för WASM-skript, bland annat `[WasmSerialized]` och `[ExternallyVisible]`. |
| `/wasm/events/` | De exakta namnen och signaturerna för händelserna i uppräkningstypen `ScriptEvent`. |
| `/wasm/permissions/` | Fördelningen av innehållstyper mellan länkarna och kontrollerna av ägarkontext och åtkomstomfång. |
| `/wasm/world-permissions/` | `FileStorageApiAllowed`, `AccessUserIdentity` och övriga världsbehörigheter. |
| `/wasm/unity-events-rewiring/` | En genomgång av hur `[ExternallyVisible]` används i hela anropskedjan och vad som händer om attributet saknas. |
| `/wasm/serialization/` | Hur `[WasmSerialized]` fungerar och vad som räknas som tillstånd vid körtid respektive sparat tillstånd. |
| `/wasm/networking/` | Överlagringarna av `Networking.SendMessage`, användningsmönster för `BufferWriter` och `BufferReader` samt sändningstyper. |
| `/wasm/api/buffer-reader-writer/` | Den exakta syntaxen för att packa och packa upp meddelanden, så att assistenten kan undvika överlagringar som den annars kan hitta på. |
| `/wasm/errors-and-debugging/` | Alla validerarens diagnoskoder med tillhörande åtgärder och en genomgång av hur spelloggen läses när koden går att kompilera men skriptet inte fungerar i spelet. |
| `/wasm/examples/` och `/wasm/examples/ports/` | Genomarbetade exempel, bland annat porteringar från UdonSharp till WASM. |

Om verktyget kan hämta webbsidor, exempelvis Claude med WebFetch, Gemini med stöd för webbkällor eller ChatGPT med webbläsning, kan assistenten uppmanas att hämta sidorna från de här adresserna i stället för att utgå från sina träningsdata.

## Inställningar för respektive assistent [#tool-specific-notes]

### Claude [#claude]

Projektinstruktionerna lämpar sig för regelblocket, med adresserna samlade under rubriken ”Referenser” i samma block. Aktivera WebFetch och be Claude att läsa bindningssidan innan modellen svarar på API-frågor.

Eftersom Claude ofta skriver XML-dokumentationskommentarer som sträcker sig över flera stycken behöver instruktionen ange högst en rad per kommentar och att dokumentationssträngar och `<summary>`-block ska utelämnas. Ett exempel med `BufferWriter` och `BufferReader` brukar räcka för att Claude ska följa mönstret.

### Gemini [#gemini]

Regelblocket fungerar i en Gem. Eftersom Gemini snabbare än Claude faller tillbaka på förslag om att använda `System.Net.Http` bör modellen få i uppgift att läsa källorna på nytt med några svar emellan. Webbadressen till den publika dokumentationen brukar fungera bra som källa.

Gemini förväxlar ibland CVR:s klass `Player` med VRChats `VRCPlayerApi`, så kontrollera tidigt att modellen håller isär klassernas metoder.

### ChatGPT (GPT-4o / o1 / o3 / 4.5) [#chatgpt-gpt-4o--o1--o3--45]

Regelblocket kan läggas i Custom Instructions eller i ett projekt. Resonemangsmodellerna (o1, o3) är bra på att planera tabellen med meddelandetaggar och kan ombes att beskriva överföringsformatet innan de skriver koden. För skript som ryms i en enda fil fungerar 4o bra, medan mer omfattande upplägg med flera skriptkomponenter fungerar bättre om modellen först får planera.

### Ollama och andra lokala modeller [#ollama--local-models]

Håll regelblocket under `SYSTEM` i Modelfile kort, eftersom lokala modeller snabbare tappar sammanhanget. För annat än mycket enkla skript bör modeller med färre än cirka 8 miljarder parametrar undvikas.

Dela upp större uppgifter så att modellen först planerar vilka API:er som behövs, sedan skriver koden och till sist granskar den. Varje omgång kräver då ett mindre kontextfönster än om modellen gör allt på en gång.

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

De flesta påhittade API:er går att fånga upp i förväg om modellen först får lista bindningarna den tänker använda och invänta godkännande innan den skriver koden.

## Vanliga fel i AI-genererade skript [#common-pitfalls-ai-assistants-fall-into]

Det vanligaste felet utan felmeddelande uppstår när metoden som är kopplad till en Button saknar `[ExternallyVisible]`. Koden ser korrekt ut och går att både kompilera och ladda upp, men ett klick på knappen får ingen effekt. Sök därför i den genererade koden efter varje metod som `Button.onClick` pekar på och kontrollera att attributet finns.

`UnityEngine.Input.GetKey(...)` har bara en bindning för världsskript. Propskript och avatarskript kan i stället anropa `CVR.CVRInput.GetButtonDown(CVRButton.X)` eller läsa av axlarna `CVRInput.Movement` och `Look`.

Eftersom `System.IO.File`, `StreamReader` och `Path.Combine` saknas sparas data via `WasmScripting.FileStorage`. Vissa assistenter föreslår en påhittad hjälpfunktion, `FileStorage.WriteAllText`. Metoden som finns heter `WriteFile(name, Span<byte>)` och har även en överlagring med `offset`. Bindningar saknas också för `HttpClient` och `UnityWebRequest`. HTTP-stödet i CVR kräver den världsbehörighet som beskrivs på `/wasm/world-permissions/`.

Eftersom modulen körs på en enda tråd finns det ingen vinst med att använda `async Task` överallt. `async/await` fungerar, men ger ingen parallell körning, och det går inte att starta arbetstrådar. `UnityEngine.Object.Find` och `GameObject.Find` går att anropa vid körning, men anropen är långsamma. Referenser bör därför kopplas direkt i Inspector.

AI-verktyg som har tränats på VRChats UdonSharp föreslår ofta sådant som saknas här, exempelvis `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` och `SendCustomNetworkEvent`. Motsvarigheterna vid portering finns under [Från UdonSharp till CVR WASM](/wasm/udonsharp-mapping/). VRChats interaktionshändelse `override void Interact()` saknas också i WASM, så koppla i stället en `CVRInteractable` till metoden via ett UnityEvent och märk metoden med `[ExternallyVisible]`.

Assistenter antar ibland att `[WasmSerialized]` bevarar tillstånd mellan metodanrop, trots att attributet bara gäller när innehåll sparas och läses in. Tillstånd vid körtid lagras i vanliga fält.

## Checklista inför publicering [#verification-checklist-before-you-ship]

1. Kontrollera att skriptklassen deklareras som `public partial` och ärver från `WasmScripting.WasmBehaviour`.
2. Se till att varje metod som en beständig lyssnare för UnityEvent pekar på är `public` och har attributet `[ExternallyVisible]`. Kontrollera också att metodnamnen i Inspector stämmer exakt med dem i skriptet.
3. Kontrollera att skriptet inte importerar `System.IO`, `System.Net` eller `System.Reflection.Emit` och att det inte använder `System.Threading.Tasks` i större omfattning.
4. Slå upp varje anrop till Unitys och CVR:s API:er i `/wasm/api/cvr-bindings/` eller `/wasm/api/unity-surface/`. En snabb kontroll är att ge assistenten skriptet tillsammans med bindningssidorna och be den markera varje anrop som den inte hittar där.
5. Kontrollera att nätverkskoden använder `BufferWriter` och `BufferReader` och att mottagaren jämför `sender` med den förväntade avsändaren. Det kan exempelvis vara spelaren med skrivrätt enligt mönstret med lägst nätverks-ID, spelaren som spawnade propen eller en spelare med angivet ID.
6. Begränsa `[WasmSerialized]` till de fält vars värden verkligen behöver finnas kvar efter att innehållet har sparats och lästs in. Behåll räknare och selected[]-arrayer som vanliga fält.
7. Kontrollera att inga hemligheter är hårdkodade. Hotbilden är densamma som i Lua, eftersom hela skriptet skickas byte för byte till varje klient.

## Vad kan göras när AI-assistenten kör fast? [#what-to-do-when-the-ai-is-stuck]

Visa assistenten de CCK-stubbar som respektive bindningssida hänvisar till, till exempel `CVR.Player`, eftersom de innehåller de faktiska metodsignaturerna. Om det inte räcker, be assistenten skriva ett litet testprogram som bara använder de två eller tre bindningar som behöver undersökas. Ladda sedan upp programmet och prova det. Ju mindre skriptet är, desto snabbare går det att hitta felet.

Om en händelse inte når fram, ge assistenten raderna märkta `[RewireUnityEvents]` från byggloggen. Där brukar det till exempel framgå varför en knapp markeras när pekaren är över den men ändå aldrig utlöser något anrop.

Om skriptet går att kompilera men inte fungerar som avsett i spelet, ge assistenten spelets `Player.log`. [Avsnittet för AI-assistenter i Kompileringsfel och felsökning](/wasm/errors-and-debugging/#for-ai-assistants) beskriver arbetsgången, var loggen finns och vilka rader som är relevanta.

Om verktyget fortfarande inte kommer vidare kan en annan assistent vara värd att prova. Claude, Gemini och ChatGPT har olika kunskapsluckor, så en ny genomgång kan ofta få arbetet att gå vidare.

## Vidare läsning [#see-also]

[Introduktion till WASM](/wasm/quickstart/) visar hur ett skript skrivs för hand, och [Skriptarbete i WASM](/wasm/authoring/) går igenom hela skriptets livscykel. [Omkoppling av Unity-händelser](/wasm/unity-events-rewiring/) förklarar hur `[ExternallyVisible]` fungerar genom hela anropskedjan, medan [Behörigheter](/wasm/permissions/) beskriver uppdelningen mellan länkarna och kontrollerna av ägarkontext och åtkomstomfång. [Från UdonSharp till CVR WASM](/wasm/udonsharp-mapping/) hjälper både skapare och assistenter att portera kod från VRChat. Under [Exempel](/wasm/examples/) finns mönster som assistenten kan lära sig av.
