---
title: "Skriv WASM-skript med AI-stöd"
description: "Få Claude, Gemini, ChatGPT eller en lokal Ollama-modell att skriva WASM-skript för CVR som går att kompilera och köra, med sandlådans regler, en systemprompt och en checklista."
tags: [wasm, ai, authoring]
sourceHash: "f7555d36c612"
---

AI-assistenter kan skriva WASM-skript för CVR om du först talar om vad sandlådan tillåter. Ge assistenten systemprompten och ögonblicksbilden av CVR:s API nedan. Granska sedan skriptet med checklistan mot slutet av sidan. Problemen brukar vara desamma. `[ExternallyVisible]` saknas, assistenten utgår från VRChat eller så använder ett prop- eller avatarskript anrop som bara fungerar i världar.

NativeAOT kompilerar WASM-skript för CVR från C# till en `.wasm`-modul som körs i [Wasmtime](https://wasmtime.dev) i CVR-klienten. Värden tillhandahåller ett litet, avgränsat API. AI-assistenter brukar räkna med att hela .NET:s basklassbibliotek finns tillgängligt. Koden de skriver kan därför kompilera i ett vanligt C#-projekt men underkännas av CCK:s validerare eller köras utan att göra något.

## Ge assistenten Markdown-sidorna

Verktyg som hämtar webbsidor returnerar ofta en sammanfattning av den renderade sidan utan kodblocken. Ge därför assistenten Markdown-versionerna. Lägg till `.md` på sidadressen (till exempel https://cvr.wiki/wasm/api/cvr-input.md) eller ge den https://cvr.wiki/wasm/llms-full.txt och https://cvr.wiki/wasm/api/llms-full.txt för hela avsnitt och https://cvr.wiki/llms.txt för sidindexet. För ett propskript räcker oftast [Guiden till propskript](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md). Den visar vilka medlemmar i Physics, Camera, Input och CVR:s API:er som är tillgängliga och ger ett fungerande exempel på stråltest.

## Vad AI:n behöver veta innan den skriver kod

Klistra in blocket i systemprompten. Använd projektinstruktionerna i Claude, kontexten för en Gem i Gemini, anpassade instruktioner i ChatGPT eller `SYSTEM` i en Modelfile för Ollama.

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

## Ögonblicksbild av CVR:s bindningar

> Uppgifterna gäller CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86). Kontrollera dem igen vid varje ny CCK-version. Unity-delen finns i [Bindningsöversikten](/wasm/api/bindings-surface/), där typer som bara fungerar i världar är markerade.

Merparten av API:t kommer från Unity. Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D och övriga Unity-typer fungerar som Unitys dokumentation beskriver, med undantaget att medlemmar som bara fungerar i världar saknar effekt i props och avatarer. Klasserna nedan kommer från CVR och finns därför inte i Unitys dokumentation. För övriga typer ska AI-verktyget följa Unitys dokumentation.

I tabellerna ser du vilka medlemmar som finns, vilka argument de tar och vad de returnerar. Ge AI:n referenssidorna för respektive API innan den skriver mer avancerad kod.

### Basklass och tjänster i namnrymden `WasmScripting`

`WasmBehaviour` är basklassen som dina skript ärver från.

| Medlem | Signatur | Anmärkningar |
|---|---|---|
| `[ExternallyVisible]` (attribut på metoder) | ingen | Krävs på alla publika metoder som används som mål för beständiga Unity-händelser eller `TriggerScriptEvent`. Utan attributet får anropet ingen effekt. |
| `[WasmSerialized]` (attribut på fält) | ingen | Bevarar fältet när du sparar och läser in. Tillstånd mellan återanrop lagras i vanliga fält. |

`Networking` förmedlar meddelanden mellan klienter som kör samma innehåll. Det finns tillgängligt i världar, props och avatarer. Anropen gör inga åtkomstkontroller och fungerar därför även i avatarskript.

| Medlem | Signatur |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (händelse som kan tilldelas en delegat) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (platshållare i det aktuella spelbygget som saknar en riktig spelare som returvärde, så använd [spelaren med lägst nätverks-ID](/wasm/networking/#authority-patterns)) |
| `Ping` | egenskap av typen `int` |
| `GetServerStartTime` | `() → long` (Unix-tid i millisekunder) |
| `GetServerUptime` | `() → long` (ms) |
| `SendType` | Uppräkningstyp med värdena `Unreliable`, `UnreliableSequenced`, `Reliable` (de två första skickar utan leveransgaranti) |

`BufferWriter` (en klass som implementerar `IDisposable`) och `BufferReader` (en `ref struct`) packar och packar upp meddelandets byte. Hela referensen finns i [BufferReader och BufferWriter](/wasm/api/buffer-reader-writer/).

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

`FileStorage` fungerar ungefär som lagring av nyckel-värde-par. API:t är bara tillgängligt i världar och kräver `WorldPermissions.FileStorageApiAllowed`. Filerna ligger i `ChilloutVR/WorldData/<worldId>/LocalStorage/` under mappen för lokala programdata. I det aktuella spelbygget behövs också `FileStorageReadRawFiles` för att skapa en fil. `ReadFile` kastar ett undantag om filnamnet inte finns, och `WriteFile` med en förskjutning större än 0 lägger till data sist i filen. Se [Fillagring](/wasm/file-storage/).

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

Med `WorldPermissions` ber du användaren om behörigheter vid körtid.

| Medlem | Signatur |
|---|---|
| `CurrentPermissions` | statisk `WorldPermissions` (de behörigheter som är beviljade för tillfället) |
| `Request` | `static (WorldPermissions permissions) → void` (en gång per session) |
| Fälten är `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (standardvärde 4 MB) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

Med `WasmUtils` tar skriptet reda på vilken kontext det körs i. På `/wasm/permissions/` står vad de olika kontexterna innebär.

| Medlem | Signatur |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, bestäms vid bygget med symbolen `CVR_SCRIPTING_CONTEXT_*` utan anrop till värden) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / GameInternal / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (`Any` i världar, `Self` hos spelaren som spawnade propen och `Other` hos övriga, `None` i avatarer i det aktuella spelbygget) |

### Spelets API i namnrymden `CVR`

`LocalPlayer` är en statisk klass för spelaren som kör klienten. Den är tillgänglig i världar och props. I avatarskript fungerar bara medlemmar utan åtkomstkontroll, det vill säga `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` och läsmetoderna i `CharacterController`.

| Medlem | Signatur |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (kameran måste finnas i ditt innehåll) |
| `Respawn` | `() → void` |

`LocalPlayer.CharacterController` är statisk och hanterar den lokala spelarens rörelser och fysik. Du hittar alla cirka 140 medlemmar i referensen för [LocalPlayer.CharacterController](/wasm/api/character-controller/).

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
| Läs och ändra inställningar för gång, flygning, simning, hopp, gravitation och markkontakt | `GetMaxWalkSpeed()`, `SetJumpImpulse(float)`, `SetOverrideGravity(...)`, ... |

`Player` är ett handtag till en fjärrspelare eller den lokala spelaren.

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
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (kastar `NotImplementedException` i det här bygget) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

`Avatar`, `Prop` och `Portal` är handtag till användarinnehåll. Metodnamnen följer mönstret `Get*()`.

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

`AvatarPoint` är spelarens blickpunkt eller röstpunkt. Blickpunkten är ett barnobjekt till avatarens huvudben och följer därför huvudbenets riktning, som kan skilja sig från kamerans. Använd `Camera.main` om du vill sikta längs hårkorset. Se [avsnittet om AvatarPoint bland CVR:s värdfunktioner](api/cvr-bindings.md#avatarpoint).

| Medlem | Signatur |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World` är handtaget till den aktuella världen och är bara tillgängligt i världar. Alla medlemmar kastar `NotImplementedException` i det aktuella spelbygget. Fånga därför undantaget eller undvik anropen.

| Medlem | Signatur |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | egenskap av typen `string` |

`WorldSettings` är statisk och fungerar bara i världar.

| Medlem | Signatur |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

`CVRInput` är statisk och ger tillgång till spelarens inmatning för alla innehållstyper. Ändringar via `Set*` når bara spelet om du gör anropet i `OnInputReady` i världens virtuella maskin. Se [CVRInput](/wasm/api/cvr-input/).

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

`CVRCamera`, `CVRPlayerCamera` och `CVRPortableCamera` finns kvar som stubbar i CCK. Ingen av deras medlemmar har bindningar i den här versionen av CCK eller i det aktuella spelbygget, så undvik dem. Se [CVRCamera](/wasm/api/cvr-camera/).

### `WasmScripting.ProxyExtensions`

| Medlem | Signatur |
|---|---|
| `IsDestroyed` (utökningsmetod för `object`) | `() → bool` (returnerar true när en proxy för `UnityEngine.Object` pekar på en förstörd resurs) |

Det här är hela det CVR-specifika API:t. Övriga anrop ska komma från vanliga UnityEngine eller `WasmScripting` enligt referensen ovan. Assistenten ska avstå från att hitta på andra anrop.

## Sidor att ge assistenten

Ge assistenten de här adresserna eller be den hämta sidorna.

| Sida | Vad assistenten får veta |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | Alla värdfunktioner i importmodulen `CVR`, ordnade efter kategori. |
| `/wasm/api/unity-surface/` | Den del av Unitys API som exponeras, omkring 280 bindningar. |
| `/wasm/api/not-exposed/` | Vad sandlådan spärrar. Det sparar följdfrågor om till exempel varför `File.WriteAllText` inte fungerar. |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`, `[ExternallyVisible]` och övriga attribut. |
| `/wasm/events/` | Exakta händelsenamn och signaturer från uppräkningstypen `ScriptEvent`. |
| `/wasm/permissions/` | Vilken länkare varje innehållstyp använder och hur ägare och åtkomstomfång kontrolleras. |
| `/wasm/world-permissions/` | `FileStorageApiAllowed`, `AccessUserIdentity` och övriga världsbehörigheter. |
| `/wasm/unity-events-rewiring/` | Hur `[ExternallyVisible]` fungerar och vad som händer när attributet saknas. |
| `/wasm/serialization/` | Hur `[WasmSerialized]` fungerar och skillnaden mellan tillstånd vid körtid och sparat tillstånd. |
| `/wasm/networking/` | Överlagringar av `Networking.SendMessage`, exempel med `BufferWriter` och `BufferReader` samt sändningslägen. |
| `/wasm/api/buffer-reader-writer/` | Exakt syntax för att packa och packa upp meddelanden. AI-verktyg hittar gärna på överlagringar. |
| `/wasm/errors-and-debugging/` | Varje ID från valideraren med tillhörande åtgärd och hur du läser spelloggen när skriptet kompilerar men krånglar i spelet. |
| `/wasm/examples/` och `/wasm/examples/ports/` | Fungerande exempel, bland annat omskrivningar från UdonSharp till WASM. |

Om verktyget kan hämta webbsidor, till exempel Claude med WebFetch, Gemini med webbkällor eller ChatGPT med webbläsning, be det att öppna adresserna. Då behöver det inte förlita sig på sina träningsdata.

## Så ställer du in verktyget

### Claude

Lägg regelblocket i projektets instruktioner och lägg till adresserna i ett avsnitt som heter ”References” i samma block. Slå på WebFetch och be Claude läsa bindningssidan innan den svarar på frågor om API:t.

Claude skriver gärna XML-dokumentationskommentarer på flera stycken. Be om högst en rad per kommentar och säg åt den att utelämna dokumentationssträngar och `<summary>`-block. När den har sett ett exempel med `BufferWriter` och `BufferReader` brukar den kunna följa mönstret.

### Gemini

Lägg regelblocket i en Gem. Gemini återgår snabbare än Claude till förslag som ”jag använder `System.Net.Http`”, så be den läsa källorna igen efter några turer. Det brukar fungera bra att ge den adressen till den publika dokumentationen som webbreferens.

Gemini förväxlar ibland CVR:s klass `Player` med VRChats `VRCPlayerApi` och blandar ihop deras metoder. Kontrollera det tidigt.

### ChatGPT (GPT-4o / o1 / o3 / 4.5)

Lägg regelblocket i Custom Instructions eller i ett projekt. Resonemangsmodellerna (o1, o3) är bra på att planera tabellen med meddelandetaggar. Be dem beskriva formatet för nätverksmeddelandena innan de skriver koden. 4o fungerar för skript i en enda fil. Om skriptet behöver flera skriptkomponenter, be modellen planera först.

### Ollama och andra lokala modeller

Lägg ett kort regelblock under `SYSTEM` i Modelfile. Lokala modeller tappar sammanhanget snabbare. Undvik modeller med färre än cirka 8 miljarder parametrar om skriptet är mer än ett enkelt test.

Dela upp större uppgifter i omgångar. Planera först vilka API:er du behöver, skriv sedan koden och granska den till sist. Varje omgång ryms i ett mindre kontextfönster än om du ber modellen göra allt på en gång.

## Mall för en förfrågan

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

Be modellen lista bindningarna den tänker använda och vänta på att du godkänner dem innan den skriver koden. Då fångar du de flesta påhittade API:er i förväg.

## Vanliga misstag när du använder en AI-assistent

Det vanligaste felet som inte ger något felmeddelande är att metoden som en Button anropar saknar `[ExternallyVisible]`. Koden ser rätt ut, kompilerar och går att ladda upp, men sedan händer inget när du klickar. Sök i koden som assistenten gav dig efter varje metod som används som mål för `Button.onClick` och kontrollera att den har attributet.

`UnityEngine.Input.GetKey(...)` är bara bunden för världsskript. I props och avatarer kan du använda `CVR.CVRInput.GetButtonDown(CVRButton.X)` eller läsa av axlarna `CVRInput.Movement` och `Look`.

`System.IO.File`, `StreamReader` och `Path.Combine` är inte tillgängliga. Använd `WasmScripting.FileStorage` för att spara data. Vissa assistenter hittar på en hjälpfunktion som heter `FileStorage.WriteAllText`. Det som finns är `WriteFile(name, Span<byte>)` och en överlagring med `offset`. Bindningarna saknar också `HttpClient` och `UnityWebRequest`. HTTP-stödet i CVR kräver en världsbehörighet som beskrivs på `/wasm/world-permissions/`.

Du vinner inget på att använda `async Task` överallt, eftersom modulen körs på en enda tråd. `async/await` fungerar utan parallell körning och du kan inte starta arbetstrådar. `UnityEngine.Object.Find` och `GameObject.Find` är bundna vid körtid men långsamma. Koppla helst referenserna direkt i Inspector.

AI-verktyg som har tränats på VRChats UdonSharp föreslår bland annat `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` och `SendCustomNetworkEvent`, som saknas här. Se [Motsvarigheter till UdonSharp](/wasm/udonsharp-mapping/) när du skriver om kod. VRChats interaktionshändelse `override void Interact()` finns inte heller i WASM. Koppla en `CVRInteractable` till metoden via ett UnityEvent och `[ExternallyVisible]`.

Assistenter antar också att `[WasmSerialized]` bevarar tillståndet mellan metodanrop. Attributet gäller när du sparar och läser in. Använd vanliga fält för tillstånd vid körtid.

## Checklista inför publicering

1. Kontrollera att klassen är `public partial` och ärver från `WasmScripting.WasmBehaviour`.
2. Kontrollera att varje metod som en beständig UnityEvent-lyssnare pekar på är `public` och har `[ExternallyVisible]`. Kopplingarna i Inspector ska använda exakt samma namn som skriptet.
3. Kontrollera att skriptet saknar importer från `System.IO`, `System.Net` och `System.Reflection.Emit` och att det inte bygger på omfattande användning av `System.Threading.Tasks`.
4. Kontrollera att varje anrop till Unitys och CVR:s API:er har en motsvarighet i `/wasm/api/cvr-bindings/` eller `/wasm/api/unity-surface/`. För en snabb kontroll kan du ge assistenten skriptet och bindningssidorna och be den markera alla anrop den inte hittar där.
5. Kontrollera att nätverkskoden använder `BufferWriter` och `BufferReader` och att den vid mottagning jämför `sender` med den förväntade avsändaren. Det kan vara spelaren som bestämmer tillståndet och har lägst nätverks-ID, spelaren som spawnade propen eller en spelare med ett visst ID.
6. Sätt `[WasmSerialized]` bara på fält som verkligen behöver bevaras när du sparar och läser in. Låt räknare och selected[]-arrayer vara vanliga fält.
7. Kontrollera att skriptet saknar hårdkodade hemligheter. Hotbilden är densamma som för Lua. Varje byte av ditt skript skickas till varje klient.

## När assistenten kör fast

Visa stubbarna i CCK som bindningssidorna hänvisar till, till exempel `CVR.Player`. Där finns de faktiska metodsignaturerna. Om det inte räcker, be assistenten skriva ett litet testprogram som bara använder de två eller tre bindningar du är osäker på. Ladda upp det och prova. Ju mindre skriptet är, desto snabbare hittar du felet.

Om en händelse inte når fram, klistra in byggets loggrader märkta `[RewireUnityEvents]` så att assistenten kan läsa dem. Där brukar du hitta förklaringen till varför en knapp markeras när du för pekaren över den men aldrig utlöser något anrop.

Ge assistenten spelets `Player.log` om skriptet kompilerar men krånglar i spelet. [Avsnittet för AI-assistenter i Kompileringsfel och felsökning](/wasm/errors-and-debugging/#for-ai-assistants) visar hur du gör, var loggen finns och vilka rader du ska leta efter.

Prova ett annat verktyg om det första kör fast. Claude, Gemini och ChatGPT har olika kunskapsluckor, så en annan assistent kan se något den första missade.

## Se även

[Kom igång](/wasm/quickstart/) visar hur du skriver ett skript för hand och [Arbeta med skript](/wasm/authoring/) går igenom hela livscykeln. [Omkoppling av Unity-händelser](/wasm/unity-events-rewiring/) förklarar hur `[ExternallyVisible]` fungerar, och [Behörigheter](/wasm/permissions/) beskriver länkarnas uppdelning och kontrollerna av ägare och åtkomstomfång. [Motsvarigheter till UdonSharp](/wasm/udonsharp-mapping/) hjälper dig och assistenten att skriva om kod från VRChat. I [Exempel](/wasm/examples/) hittar du mönster som assistenten kan följa.
