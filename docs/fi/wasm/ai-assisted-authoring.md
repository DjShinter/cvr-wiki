---
title: "Tekoälyavusteinen WASM-skriptaus"
description: "Hiekkalaatikon säännöt, kopioitava järjestelmäkehote ja tarkistuslista, joiden avulla Claude, Gemini, ChatGPT tai paikallinen Ollama-malli voi tuottaa kääntyviä ja toimivia CVR:n WASM-skriptejä."
tags: [wasm, ai, authoring]
sourceHash: "74bbd85c48e0"
---

Tekoälyavustaja voi kirjoittaa toimivia CVR:n WASM-skriptejä vain, jos se saa hiekkalaatikon säännöt ennen koodin kirjoittamista. Anna avustajalle alla oleva järjestelmäkehote sekä kooste CVR:n omasta rajapinnasta ja tarkista valmis skripti sivun lopussa olevan tarkistuslistan avulla. Useimmat ongelmat johtuvat siitä, että `[ExternallyVisible]` puuttuu, avustaja soveltaa VRChatin käytäntöjä tai kutsuu propin tai avatarin skriptissä jäsentä, joka toimii vain maailmoissa.

NativeAOT kääntää C#:lla kirjoitetut CVR:n WASM-skriptit `.wasm`-moduuleiksi, jotka suoritetaan CVR:n peliasiakkaassa [Wasmtime](https://wasmtime.dev)-ajoympäristössä. Isännän tarjoama rajapinta on suppea ja tarkasti määritelty, mutta tekoälyavustajat olettavat helposti, että koko .NETin perusluokkakirjasto (BCL) on käytettävissä. Näin syntyy koodia, joka kääntyy tavallisessa C#-projektissa, vaikka CCK:n koonnin yhteydessä tehtävä tarkistus hylkää sen tai koodilla ei ajon aikana ole vaikutusta eikä siitä tule virheilmoitusta.

## Markdown-sivut avustajan lähteinä [#give-the-assistant-the-raw-pages]

Ohjaa avustaja sivujen Markdown-versioihin, sillä verkkohakutyökalut palauttavat usein selaimessa näkyvästä sivusta tiivistelmän, josta koodilohkot puuttuvat. Lisää minkä tahansa sivun osoitteen loppuun `.md` (esimerkiksi https://cvr.wiki/wasm/api/cvr-input.md) tai anna avustajalle kokonaisten osioiden osoitteet https://cvr.wiki/wasm/llms-full.txt ja https://cvr.wiki/wasm/api/llms-full.txt sekä sivuhakemiston osoite https://cvr.wiki/llms.txt. Lyhin propin skriptiin riittävä ohje on [Propien skriptausopas](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md), joka kertoo, mitä Physics-, Camera-, Input- ja CVR-rajapintojen jäseniä propeissa voi käyttää, ja sisältää toimivan sädetestimallin.

## Järjestelmäkehote skriptien kirjoittamiseen [#what-the-ai-must-understand-before-it-writes-a-line]

Kopioi alla oleva järjestelmäkehote Clauden projektiohjeisiin, Geminin Gem-kontekstiin, ChatGPT:n mukautettuihin ohjeisiin tai Ollaman Modelfile-tiedoston `SYSTEM`-kohtaan.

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

## Kooste CVR:n oman rajapinnan sidonnoista [#cvr-specific-binding-surface-snapshot]

> Kooste perustuu CCK-versioon 4.0.3-Preview.2-WASM (WASM-moduuli 0.0.86), joten tarkista tiedot jokaisen uuden CCK-version ilmestyessä. Unityn tyypit luetellaan sivulla [Rajapinnan sidonnat](/wasm/api/bindings-surface/), jossa on merkitty erikseen vain maailmoissa käytettävät tyypit.

Valtaosa rajapinnasta on Unityn omaa. Esimerkiksi Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material ja Texture2D toimivat Unityn ohjeiden mukaisesti, mutta vain maailmoissa toimivien jäsenten kutsuilla ei ole vaikutusta propeissa eikä avatareissa. Alla luetellaan CVR:n lisäämät luokat, joita Unityn ohjeet eivät käsittele. Ohjaa avustaja käyttämään muiden luokkien osalta Unityn dokumentaatiota.

Taulukoissa luetellaan jäsenet ja kerrotaan lyhyesti, mitä argumentteja ne ottavat ja mitä ne palauttavat. Anna avustajalle linkit tarkempiin rajapintakohtaisiin ohjeisiin ennen kuin pyydät monimutkaisempaa koodia.

### `WasmScripting`-nimiavaruuden kantaluokka ja ajoympäristön palvelut [#wasmscripting-namespace-base-behaviour-and-runtime-services]

Skriptiluokat periytyvät kantaluokasta `WasmBehaviour`.

| Jäsen | Allekirjoitus | Huomautukset |
|---|---|---|
| `[ExternallyVisible]` (metodin attribuutti) | ei ole | Lisää jokaiseen julkiseen metodiin, jota Unityn pysyvä tapahtuma tai `TriggerScriptEvent` kutsuu. Ilman attribuuttia kutsulla ei ole vaikutusta. |
| `[WasmSerialized]` (kentän attribuutti) | ei ole | Säilyttää kentän arvon tallennuksen ja latauksen yli. Ajonaikainen tila säilyy takaisinkutsujen välillä tavallisissa kentissä. |

`Networking` välittää viestejä niiden peliasiakkaiden välillä, joissa sama sisältö on käynnissä. Rajapinta on käytettävissä maailmoissa, propeissa ja avatareissa, ja sen kutsut toimivat myös avatarin skriptissä, koska niihin ei liity käyttöoikeustarkistuksia.

| Jäsen | Allekirjoitus |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (tapahtuma, jolle voi asettaa käsittelijän) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (nykyisessä pelin koontiversiossa paikkamerkki, joka ei palauta oikeaa pelaajaa. Käytä [pienimpään verkkotunnisteeseen perustuvaa ratkaisua](/wasm/networking/#authority-patterns).) |
| `Ping` | ominaisuus, tyyppi `int` |
| `GetServerStartTime` | `() → long` (Unix-aika millisekunteina) |
| `GetServerUptime` | `() → long` (ms) |
| `SendType` | Luettelotyyppi. Arvot ovat `Unreliable`, `UnreliableSequenced` ja `Reliable`. Kahdella ensimmäisellä lähetystavalla toimitusta ei taata. |

`BufferWriter` on luokka, joka toteuttaa rajapinnan `IDisposable` ja pakkaa viestin tavuiksi. `BufferReader` on puolestaan `ref struct`, joka purkaa viestin tavuista. Molemmat tyypit kuvataan kokonaisuudessaan sivulla [BufferReader ja BufferWriter](/wasm/api/buffer-reader-writer/).

| Jäsen | Allekirjoitus |
|---|---|
| `BufferWriter`-konstruktori | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`, `(T? value)`, `(ReadOnlySpan<T> value)`, `(T[] value)`, tyyppirajoitteena `T : unmanaged` |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`, `(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| `BufferReader`-konstruktori | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`, `(out T? value)`, `(out ReadOnlySpan<T> value)`, `(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`, `(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

`FileStorage` toimii pitkälti avain-arvovaraston tapaan, ja sitä voi käyttää vain maailmoissa, joissa on käyttöoikeus `WorldPermissions.FileStorageApiAllowed`. Peli tallentaa tiedostot paikallisten sovellustietojen alikansioon `ChilloutVR/WorldData/<worldId>/LocalStorage/`. Pelin nykyisessä buildissa tiedoston luominen edellyttää lisäksi käyttöoikeutta `FileStorageReadRawFiles`. Jos annetulla nimellä ei löydy tiedostoa, `ReadFile` aiheuttaa poikkeuksen. Kun `WriteFile` saa nollaa suuremman siirtymän, se kirjoittaa tiedot tiedoston loppuun. Yksityiskohdat kuvataan sivulla [Tiedostotallennus](/wasm/file-storage/).

| Jäsen | Allekirjoitus |
|---|---|
| `ReadFile` | `(string fileName) → CVRFile` / `(string fileName, int offset, int length) → CVRFile` |
| `WriteFile` | `(string fileName, Span<byte> bytes) → void` / `(string fileName, Span<byte> bytes, int offset) → void` |
| `DeleteFile` | `(string fileName) → void` |
| `RenameFile` | `(string oldFileName, string newFileName) → void` |
| `FileExists` | `(string fileName) → bool` |
| `GetFiles` | `() → string[]` |
| `GetFileSize` | `(string fileName) → int` |
| `GetTotalSize` / `GetTotalCapacity` | `() → long` / `() → long` |

Skripti pyytää käyttäjältä käyttöoikeuksia ajon aikana `WorldPermissions`-rajapinnan kautta.

| Jäsen | Allekirjoitus |
|---|---|
| `CurrentPermissions` | Staattinen `WorldPermissions` (tällä hetkellä myönnetyt käyttöoikeudet) |
| `Request` | `static (WorldPermissions permissions) → void` (kerran istunnossa) |
| Kentät: `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (oletus 4 Mt) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

`WasmUtils` antaa skriptille tiedon sen suorituskontekstista. Eri kontekstit kuvataan sivulla `/wasm/permissions/`.

| Jäsen | Allekirjoitus |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, määräytyy koonnissa `CVR_SCRIPTING_CONTEXT_*`-määrittelystä ilman isäntäkutsua) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / GameInternal / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (maailmoissa `Any`, esineissä `Self` esineen maailmaan tuoneelle pelaajalle ja `Other` muille, avatareissa `None` nykyisessä pelin koontiversiossa) |

### `CVR`-nimiavaruuden pelinpuoleinen rajapinta [#cvr-namespace-game-side-surface]

Staattinen `LocalPlayer` viittaa paikalliseen pelaajaan, jonka peliasiakkaassa skripti suoritetaan. Rajapinta on käytettävissä maailmoissa ja propeissa, kun taas avatareissa toimivat ainoastaan jäsenet, joille ei tehdä käyttöoikeustarkistusta. Näitä ovat `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` ja `CharacterController`-luokan lukumetodit.

| Jäsen | Allekirjoitus |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (kameran on oltava oman sisältösi sisällä) |
| `Respawn` | `() → void` |

Paikallisen pelaajan liikkeestä ja fysiikasta huolehtii staattinen `LocalPlayer.CharacterController`, jonka kaikki noin 140 jäsentä luetellaan sivulla [LocalPlayer.CharacterController](/wasm/api/character-controller/).

| Jäsen | Allekirjoitus |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)` sekä ylikuormitus ilman kiertoa |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | katso viitesivu |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| Kävelyn, lentämisen, uimisen, hyppäämisen, painovoiman ja maakosketuksen asetusten luku ja kirjoitus | `GetMaxWalkSpeed()`, `SetJumpImpulse(float)`, `SetOverrideGravity(...)`, ... |

`Player`-kahva voi viitata paikalliseen pelaajaan tai toiseen pelaajaan.

| Jäsen | Allekirjoitus |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string` (vaatii käyttöoikeuden `AccessUserIdentity`) |
| `GetUsername` | `() → string` (ei vaadi käyttöoikeutta) |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (aiheuttavat tässä koontiversiossa poikkeuksen `NotImplementedException`) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

`Avatar`, `Prop` ja `Portal` toimivat kahvoina käyttäjien sisältöön, ja niiden hakumetodit noudattavat nimeämiskäytäntöä `Get*()`.

| Jäsen | Avatar | Prop | Portal |
|---|---|---|---|
| `GetAllAvatars` / `GetAllProps` (staattinen) | `() → Avatar[]` | `() → Prop[]` | ei ole |
| `GetCurrentAvatar` / `GetCurrentProp` (staattinen) | `() → Avatar` | `() → Prop` | ei ole |
| `GetWearer` / `GetSpawner` | `() → Player` | `() → Player` | ominaisuus `Spawner → Player` |
| `GetName` / `GetContentId` | molemmat `() → string` | molemmat `() → string` | ei ole |
| `GetRootObject` / `GetRootTransform` | `() → GameObject` / `() → Transform` | samat | ominaisuudet `RootObject` / `RootTransform` |
| `GetPosition` / `SetPosition` | ei ole | ei ole | `() → Vector3` / `(Vector3) → void` |
| `GetRotation` / `SetRotation` | ei ole | ei ole | `() → Quaternion` / `(Quaternion) → void` |
| `IsAnchored` | ei ole | ei ole | `() → bool` |
| `Destroy` | ei ole | `() → void` | ei ole |
| `SetCollisionExcludeLayers` | `(LayerMask) → void` | `(LayerMask) → void` | ei ole |
| `GetCollisionExcludeLayers` / `ResetCollisionExcludeLayers` | molemmat | molemmat | ei ole |

`AvatarPoint` kuvaa pelaajan katselu- tai äänipistettä. Koska katselupiste on avatarin pään luun lapsiobjekti, katselupisteen etusuunta seuraa luun asentoa ja voi siksi poiketa kameran suunnasta. Määritä tähtäimen suunta ominaisuuden `Camera.main` avulla. Tarkempi kuvaus on [CVR:n isäntäfunktioiden AvatarPoint-osiossa](api/cvr-bindings.md#avatarpoint).

| Jäsen | Allekirjoitus |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

Kahva `World` viittaa nykyiseen maailmaan ja on käytettävissä vain maailmoissa. Koska jokainen sen jäsen aiheuttaa pelin nykyisessä buildissa poikkeuksen `NotImplementedException`, käsittele poikkeus tai jätä jäsenet kutsumatta.

| Jäsen | Allekirjoitus |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | ominaisuus, tyyppi `string` |

Vain maailmaskriptit voivat käyttää staattista rajapintaa `WorldSettings`.

| Jäsen | Allekirjoitus |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

Staattinen `CVRInput`-rajapinta välittää pelaajan syötteen kaikkien sisältötyyppien skripteille. Peli vastaanottaa `Set*`-metodeilla asetetun korvaavan syötteen vain, jos kutsu tulee maailman virtuaalikoneesta `OnInputReady`-tapahtuman aikana. Rajapinta kuvataan sivulla [CVRInput](/wasm/api/cvr-input/).

| Jäsen | Allekirjoitus |
|---|---|
| `GetButtonDown` / `WasButtonDown` / `WasPressedThisFrame` / `WasReleasedThisFrame` | `(CVRButton) → bool` |
| `Movement` / `LastMovement` / `MovementDelta` | `static Vector3` |
| `Look` / `LastLook` / `LookDelta` | `static Vector2` |
| `InteractRight` / `InteractLeft` / `GripRight` / `GripLeft` (sekä muodot `Last*` / `*Delta`) | `static float` |
| `SetButton` | `(CVRButton, bool state) → void` |
| `SetAllButtons` | `(CVRButton buttons) → void` |
| `SetMovement` / `SetLook` | `(Vector3) → void` / `(Vector2) → void` |
| `SetInteractRight/Left` / `SetGripRight/Left` | kullekin `(float) → void` |
| `CVRButton`-luettelotyyppi (liput, `ulong`) | `Jump`, `Sprint`, `InteractRight`, `InteractLeft`, `GripRight`, `GripLeft` |

`CVRCamera`, `CVRPlayerCamera` ja `CVRPortableCamera` ovat yhä mukana CCK:ssa tynkäluokkina. Älä käytä niitä, sillä tässä CCK-versiossa ja pelin buildissa ei ole sidottu yhtäkään niiden jäsentä. Lisätietoja on sivulla [CVRCamera](/wasm/api/cvr-camera/).

### `WasmScripting.ProxyExtensions` [#wasmscriptingproxyextensions]

| Jäsen | Allekirjoitus |
|---|---|
| `IsDestroyed` (tyypin `object` laajennusmetodi) | `() → bool` (palauttaa toden, kun `UnityEngine.Object`-väliobjekti viittaa tuhottuun resurssiin) |

Kooste kattaa CVR:n oman rajapinnan kokonaan. Muissa kutsuissa avustajan tulee käyttää UnityEnginen tai yllä kuvatun `WasmScripting`-rajapinnan tavallisia jäseniä ja kieltäytyä kirjoittamasta kutsuja, joille ei löydy vastinetta näistä rajapinnoista.

## Tekoälyavustajan lähdesivut [#urls-to-feed-the-ai-or-have-it-fetch]

Seuraavien sivujen tiedot ovat hyödyllisiä silloinkin, kun avustajan kontekstiin mahtuu vain rajallinen määrä lähdeaineistoa.

| Sivu | Mitä tekoäly löytää sivulta |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | Tuontimoduulin `CVR` kaikki isäntäfunktiot ryhmiteltyinä. |
| `/wasm/api/unity-surface/` | Unityn rajapinnan käytettävissä oleva osa, noin 280 sidontaa. |
| `/wasm/api/not-exposed/` | Mitä hiekkalaatikko estää. Näin vältyt pitkältä selvittelyltä siitä, miksi esimerkiksi `File.WriteAllText` ei toimi. |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`, `[ExternallyVisible]` ja muut attribuutit. |
| `/wasm/events/` | Tapahtumien tarkat nimet ja allekirjoitukset luettelotyypistä `ScriptEvent`. |
| `/wasm/permissions/` | Eri sisältötyyppien linkittäjät sekä omistajan ja käyttöalueen tarkistukset. |
| `/wasm/world-permissions/` | `FileStorageApiAllowed`, `AccessUserIdentity` ja muut käyttöoikeudet. |
| `/wasm/unity-events-rewiring/` | Miten `[ExternallyVisible]` toimii ja mitä tapahtuu, jos se puuttuu. |
| `/wasm/serialization/` | Miten `[WasmSerialized]` toimii ja miten ajonaikainen tila eroaa tallennettavasta tilasta. |
| `/wasm/networking/` | `Networking.SendMessage`-metodin ylikuormitukset, `BufferWriter`- ja `BufferReader`-esimerkit sekä lähetystavat. |
| `/wasm/api/buffer-reader-writer/` | Tarkka syntaksi viestien pakkaamiseen ja purkamiseen. Tekoälytyökalut keksivät helposti ylikuormituksia. |
| `/wasm/errors-and-debugging/` | Tarkistimen kaikki virhetunnisteet ja niiden korjaukset sekä ohjeet pelin lokin lukemiseen, jos skripti kääntyy mutta ei toimi. |
| `/wasm/examples/` ja `/wasm/examples/ports/` | Käytännössä toimivia esimerkkejä, myös UdonSharp-skriptien muunnoksia WASM-muotoon. |

Jos työkalussa on verkkohaku, pyydä sitä hakemaan sivut näistä osoitteista ja perustamaan vastauksensa niihin. Tähän käy Clauden WebFetch, Geminin verkkolähteitä hyödyntävä haku tai ChatGPT:n verkkohaku, jolloin avustajan ei tarvitse turvautua koulutusdataan.

## Työkalukohtaiset ohjeet [#tool-specific-notes]

### Claude [#claude]

Rajoitukset sopivat hyvin projektin ohjeisiin. Lisää ne sinne ja kokoa osoitteet samaan ohjetekstiin Lähteet-otsikon alle. Ota WebFetch käyttöön ja pyydä Claudea lukemaan sidontasivu ennen kuin se vastaa rajapintoja koskeviin kysymyksiin.

Koska Claude kirjoittaa usein usean kappaleen mittaisia XML-dokumentaatiokommentteja, pyydä siltä vain yksirivisiä kommentteja ilman dokumentaatiomerkkijonoja tai `<summary>`-lohkoja. Yksi esimerkki `BufferWriter`- ja `BufferReader`-tyyppien käytöstä riittää yleensä siihen, että Claude osaa soveltaa mallia.

### Gemini [#gemini]

Lisää rajoitukset Gemin ohjeisiin. Gemini alkaa kuitenkin Claudea nopeammin ehdottaa jälleen esimerkiksi `System.Net.Http`-kutsuja, joten pyydä sitä tarkistamaan tiedot lähteistä muutaman viestin välein. Julkisen dokumentaation osoite toimii tarkistuksen lähteenä luotettavasti.

Tarkista heti alkuvaiheessa, että Gemini käyttää oikean luokan metodeja, sillä se sekoittaa toisinaan CVR:n `Player`-luokan VRChatin `VRCPlayerApi`-luokkaan.

### ChatGPT (GPT-4o / o1 / o3 / 4.5) [#chatgpt-gpt-4o--o1--o3--45]

Lisää rajoitukset mukautettuihin ohjeisiin tai projektiin. Päättelymallit o1 ja o3 suunnittelevat viestitunnisteiden taulukot hyvin, joten pyydä niitä kuvaamaan viestien tavumuoto ennen koodin kirjoittamista. 4o sopii yhden tiedoston skripteihin, mutta jos kokonaisuuteen kuuluu useita käyttäytymiskomponentteja, pyydä mallilta ensin suunnitelma.

### Ollama ja paikalliset mallit [#ollama--local-models]

Lisää rajoitukset Modelfile-tiedoston `SYSTEM`-kohtaan ja muotoile ne lyhyesti, sillä paikalliset mallit kadottavat asiayhteyden muita malleja nopeammin. Yksinkertaisimpia skriptejä lukuun ottamatta vältä malleja, joissa on alle noin 8 miljardia parametria.

Jaa laajempi työ vaiheisiin. Suunnittele ensin, mitä rajapintoja skripti käyttää, kirjoita sitten koodi ja tarkista se lopuksi. Mallille riittää kussakin vaiheessa pienempi konteksti-ikkuna kuin silloin, kun kaikki kolme vaihetta tehdään kerralla.

## Käyttäjän kehotepohja [#a-user-message-prompt-template]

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

Pyydä mallia luettelemaan sidonnat ja odottamaan vahvistusta ennen koodin kirjoittamista. Näin useimmat keksityt rajapinnat voi havaita jo ennen kuin malli käyttää niitä koodissa.

## Tekoälyavustajien yleiset virheet [#common-pitfalls-ai-assistants-fall-into]

Yleisin syy siihen, ettei skripti toimi eikä ilmoita virheestä, on Button-komponentin kohdemetodista puuttuva `[ExternallyVisible]`. Koodi voi näyttää oikealta, kääntyä ja latautua palvelimelle, vaikka painikkeen painallus ei käynnistä metodia. Etsi avustajan kirjoittamasta koodista jokainen `Button.onClick`-kutsun kohdemetodi ja varmista, että sillä on attribuutti.

`UnityEngine.Input.GetKey(...)` on käytettävissä vain maailmaskripteissä, joten käytä propeissa ja avatareissa kutsua `CVR.CVRInput.GetButtonDown(CVRButton.X)` tai lue akseleita `CVRInput.Movement` ja `Look`.

Koska `System.IO.File`, `StreamReader` ja `Path.Combine` eivät ole käytettävissä, käytä pysyvään tallennukseen rajapintaa `WasmScripting.FileStorage`. Jotkin avustajat ehdottavat olematonta apumetodia `FileStorage.WriteAllText`, vaikka kirjoittamiseen on käytettävissä vain `WriteFile(name, Span<byte>)` ja sen ylikuormitus, joka ottaa argumentin `offset`. Myöskään tyyppejä `HttpClient` ja `UnityWebRequest` ei ole sidottu. CVR:n HTTP-kutsut edellyttävät maailman käyttöoikeutta, joka kuvataan sivulla `/wasm/world-permissions/`.

`async Task`-rakenteiden lisääminen kaikkialle ei auta, sillä WASM-moduuli suoritetaan yhdessä säikeessä. `async/await` toimii, mutta se ei mahdollista rinnakkaista suoritusta, eikä työsäikeitä voi käyttää. Ajonaikaiset kutsut `UnityEngine.Object.Find` ja `GameObject.Find` ovat käytettävissä, mutta hitautensa vuoksi niitä kannattaa välttää. Määritä objektiviitteet mieluummin valmiiksi Inspectorissa.

VRChatin UdonSharp-koodilla koulutetut työkalut voivat ehdottaa esimerkiksi tunnisteita `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` ja `SendCustomNetworkEvent`, joita ei voi käyttää CVR:n WASM-skripteissä. Niiden vastineet kuvataan sivulla [UdonSharp-vastineet](/wasm/udonsharp-mapping/). Myöskään VRChatin vuorovaikutustapahtumaa `override void Interact()` ei ole WASMissa, joten kytke `CVRInteractable` kutsumaan metodia UnityEvent-tapahtuman kautta ja merkitse metodi attribuutilla `[ExternallyVisible]`.

Avustajat saattavat olettaa, että `[WasmSerialized]` säilyttää ajonaikaisen tilan metodikutsujen välillä, vaikka attribuutti koskee vain tallennusta ja latausta. Säilytä ajonaikainen tila tavallisissa kentissä.

## Tarkistuslista ennen julkaisua [#verification-checklist-before-you-ship]

1. Tarkista, että skriptiluokan määrittelyssä on `public partial` ja että luokka periytyy luokasta `WasmScripting.WasmBehaviour`.
2. Varmista, että jokainen pysyvän UnityEvent-kuuntelijan kohdemetodi on `public` ja että sillä on `[ExternallyVisible]`. Tarkista myös, että Inspectorin kytkennöissä näkyvät metodien nimet vastaavat täsmälleen skriptissä käytettyjä nimiä.
3. Varmista, ettei skripti tuo nimiavaruuksia `System.IO`, `System.Net` tai `System.Reflection.Emit` eikä käytä raskaita `System.Threading.Tasks`-rakenteita.
4. Tarkista, että jokaiselle Unityn tai CVR:n rajapintakutsulle löytyy vastine sivulta `/wasm/api/cvr-bindings/` tai `/wasm/api/unity-surface/`. Nopeassa tarkistuksessa anna avustajalle sekä skripti että sidontasivut ja pyydä sitä merkitsemään kutsut, joille se ei löydä vastinetta.
5. Varmista, että verkkokoodi käyttää tyyppejä `BufferWriter` ja `BufferReader` ja vertaa viestin saapuessa arvoa `sender` odotettuun lähettäjään. Lähettäjä voi olla esimerkiksi pienimmän verkkotunnisteen perusteella valittu ohjaava pelaaja, propin maailmaan tuonut pelaaja tai kohteen tunnisteen perusteella tunnistettu pelaaja.
6. Käytä attribuuttia `[WasmSerialized]` vain kentissä, joiden arvon on säilyttävä, kun sisältö tallennetaan ja ladataan uudelleen. Jätä attribuutti pois laskureista ja selected[]-taulukoista.
7. Varmista, ettei skriptiin ole kirjoitettu salaisuuksia suoraan. Uhkamalli on sama kuin Luassa, sillä skriptin jokainen tavu toimitetaan kaikille peliasiakkaille.

## Tekoälyavusteisen skriptauksen vianmääritys [#what-to-do-when-the-ai-is-stuck]

Näytä avustajalle sidontasivuilla mainitut CCK:n tynkäluokat, kuten `CVR.Player`, sillä niistä käyvät ilmi metodien todelliset allekirjoitukset. Jos se ei riitä, pyydä avustajaa kirjoittamaan pieni testiskripti, joka käyttää vain kahta tai kolmea tarkistettavaa sidontaa, ja lähetä skripti palvelimelle. Mitä pienempi skripti on, sitä nopeammin ongelma löytyy.

Jos tapahtumakutsu ei välity, kopioi koontilokin `[RewireUnityEvents]`-rivit avustajalle luettavaksi. Jos painike korostuu, kun osoitin on sen päällä, mutta painallus ei käynnistä kutsua, ongelma näkyy yleensä näillä riveillä.

Jos skripti kääntyy mutta toimii pelissä väärin, anna avustajalle pelin `Player.log`-tiedosto. [Käännösvirheet ja virheenkorjaus -sivun ohje tekoälyavustajien käyttöön](/wasm/errors-and-debugging/#for-ai-assistants) kuvaa työvaiheet ja kertoo, mistä loki löytyy ja mitä rivejä siitä kannattaa etsiä.

Jos ongelma ei ratkea yhdellä työkalulla, kokeile toista. Claude, Gemini ja ChatGPT erehtyvät eri asioissa, joten toisen avustajan arvio auttaa usein löytämään seuraavan vaiheen.

## Aiheesta lisää [#see-also]

[Pikaopas](/wasm/quickstart/) neuvoo skriptin kirjoittamisen käsin, ja sivu [Skriptien kirjoittaminen](/wasm/authoring/) kattaa skriptin koko elinkaaren. Sivulla [Unity-tapahtumien uudelleenkytkentä](/wasm/unity-events-rewiring/) kuvataan, miten `[ExternallyVisible]` vaikuttaa koonnista tapahtumakutsuun asti. Sivulla [Käyttöoikeudet](/wasm/permissions/) käsitellään eri sisältötyyppien linkittäjiä sekä omistajan ja käyttöalueen tarkistuksia. [UdonSharp-vastineet](/wasm/udonsharp-mapping/) palvelee sekä VRChatista siirtyviä sisällöntuottajia että tekoälyavustajia, ja sivulla [Esimerkit](/wasm/examples/) on toteutuksia, joita avustaja voi käyttää mallina.
