---
title: "Skriptien kirjoittaminen tekoälyn avulla"
description: "Näin saat Clauden, Geminin, ChatGPT:n tai paikallisen Ollama-mallin kirjoittamaan CVR:n WASM-skriptejä, jotka kääntyvät ja toimivat. Katso hiekkalaatikon säännöt, kopioitava järjestelmäkehote ja tarkistuslista."
tags: [wasm, ai, authoring]
sourceHash: "f7555d36c612"
---

Tekoälyavustaja voi kirjoittaa CVR:n WASM-skriptejä, kun kerrot sille ensin, mitä hiekkalaatikko sallii. Anna avustajalle alla oleva järjestelmäkehote ja kooste CVR:n omasta rajapinnasta. Tarkista sitten sen kirjoittama skripti sivun lopussa olevan listan avulla. Tavallisimpia ongelmia ovat puuttuva `[ExternallyVisible]`, VRChatista periytyvät käytännöt ja vain maailmoissa toimivat kutsut esineiden tai avatarien skripteissä.

CVR:n WASM-skriptit kirjoitetaan C#:lla. NativeAOT kääntää ne `.wasm`-moduuleiksi, jotka ajetaan CVR:n peliasiakkaassa [Wasmtimella](https://wasmtime.dev). Isännän tarjoama rajapinta on pieni ja tarkkaan rajattu. Tekoälyavustajat olettavat koko .NET BCL:n olevan käytössä. Siksi ne kirjoittavat helposti koodia, joka kääntyy tavallisessa C#-projektissa, mutta jonka CCK:n koontitarkistin hylkää tai joka ei ajon aikana tee mitään eikä ilmoita virheestä.

## Anna avustajalle sivut Markdown-muodossa

Verkkosivuja hakevat työkalut palauttavat usein yhteenvedon selaimessa näkyvästä sivusta ja jättävät koodilohkot pois. Ohjaa avustaja siksi Markdown-versioihin. Lisää minkä tahansa sivun osoitteen loppuun `.md` (esimerkiksi https://cvr.wiki/wasm/api/cvr-input.md). Osoitteista https://cvr.wiki/wasm/llms-full.txt ja https://cvr.wiki/wasm/api/llms-full.txt saat kokonaiset osiot, ja osoitteesta https://cvr.wiki/llms.txt saat sivuhakemiston. Esineskriptiä varten lyhin riittävä ohje on [Esineiden skriptausopas](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md). Siinä kerrotaan jäsenkohtaisesti, mitä Physics-, Camera-, Input- ja CVR-rajapinnoista voi käyttää, ja näytetään toimiva esimerkki sädetestistä.

## Mitä tekoälyn pitää tietää ennen koodin kirjoittamista

Liitä seuraava teksti järjestelmäkehotteeksi. Käytä Clauden projektiohjeita, Geminin Gem-kontekstia, ChatGPT:n mukautettuja ohjeita tai Ollaman Modelfile-tiedoston `SYSTEM`-kohtaa.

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

## CVR:n oman rajapinnan sidonnat tässä versiossa

> Tämä kooste koskee versiota CCK 4.0.3-Preview.2-WASM (WASM-moduuli 0.0.86). Tarkista tiedot aina uuden CCK-version ilmestyttyä. Unityn osuus on sivulla [Rajapinnan sidonnat](/wasm/api/bindings-surface/), jossa vain maailmoissa käytettävät tyypit on merkitty erikseen.

Valtaosa rajapinnasta tulee Unitystä. Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D ja muut toimivat Unityn dokumentaation mukaan, sillä poikkeuksella, että vain maailmoissa käytettävillä jäsenillä ei ole vaikutusta esineissä ja avatareissa. Alla olevat luokat ovat CVR:n lisäämiä, joten niitä ei löydy Unityn dokumentaatiosta. Muiden luokkien kohdalla tekoälytyökalun kannattaa seurata Unityn dokumentaatiota.

Taulukoista näet, mitkä jäsenet ovat olemassa, mitä argumentteja ne ottavat ja mitä ne palauttavat. Kunkin rajapinnan omalta sivulta löydät tarkemmat tiedot. Anna avustajalle linkit niihin ennen kuin pyydät sitä kirjoittamaan monimutkaisempaa koodia.

### `WasmScripting`-nimiavaruuden kantaluokka ja ajonaikaiset palvelut

`WasmBehaviour` on kantaluokka, josta skriptisi periytyvät.

| Jäsen | Allekirjoitus | Huomautukset |
|---|---|---|
| `[ExternallyVisible]` (metodin attribuutti) | ei ole | Lisää jokaiseen julkiseen metodiin, jota Unityn pysyvä tapahtuma tai `TriggerScriptEvent` kutsuu. Ilman attribuuttia kutsulla ei ole vaikutusta. |
| `[WasmSerialized]` (kentän attribuutti) | ei ole | Säilyttää kentän arvon tallennuksen ja latauksen yli. Ajonaikainen tila säilyy takaisinkutsujen välillä tavallisissa kentissä. |

`Networking` välittää viestejä samaa sisältöä ajavien peliasiakkaiden välillä. Se on käytettävissä maailmoissa, esineissä ja avatareissa. Sen kutsut toimivat myös avatarien skripteissä, koska ne eivät tee käyttöoikeustarkistuksia.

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

`BufferWriter` (luokka, `IDisposable`) pakkaa viestin tavuiksi ja `BufferReader` (`ref struct`) purkaa sen. Koko rajapintaviite on sivulla [BufferReader ja BufferWriter](/wasm/api/buffer-reader-writer/).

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

`FileStorage` on vain maailmoissa käytettävä rajapinta, joka toimii pitkälti avain-arvoparien tallennustilan tavoin. Se vaatii käyttöoikeuden `WorldPermissions.FileStorageApiAllowed`. Tiedostot ovat paikallisten sovellustietojen kansion alla polussa `ChilloutVR/WorldData/<worldId>/LocalStorage/`. Pelin nykyisessä koontiversiossa tiedoston luominen vaatii lisäksi käyttöoikeuden `FileStorageReadRawFiles`. Jos nimettyä tiedostoa ei ole, `ReadFile` aiheuttaa poikkeuksen. Jos annat `WriteFile`-metodille nollaa suuremman siirtymän, se lisää datan tiedoston loppuun. Katso [Tiedostotallennustila](/wasm/file-storage/).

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

`WorldPermissions` pyytää käyttäjältä käyttöoikeuksia ajon aikana.

| Jäsen | Allekirjoitus |
|---|---|
| `CurrentPermissions` | Staattinen `WorldPermissions` (tällä hetkellä myönnetyt käyttöoikeudet) |
| `Request` | `static (WorldPermissions permissions) → void` (kerran istunnossa) |
| Kentät: `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (oletus 4 Mt) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

`WasmUtils` kertoo skriptille, missä kontekstissa se toimii. Sivulla `/wasm/permissions/` kerrotaan, mitä kukin konteksti tarkoittaa.

| Jäsen | Allekirjoitus |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, määräytyy koonnissa `CVR_SCRIPTING_CONTEXT_*`-määrittelystä ilman isäntäkutsua) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / GameInternal / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (maailmoissa `Any`, esineissä `Self` esineen maailmaan tuoneelle pelaajalle ja `Other` muille, avatareissa `None` nykyisessä pelin koontiversiossa) |

### `CVR`-nimiavaruuden pelirajapinta

Staattinen `LocalPlayer` edustaa tämän peliasiakkaan pelaajaa. Se on käytettävissä maailmoissa ja esineissä. Avatareissa toimivat vain jäsenet, joille ei tehdä käyttöoikeustarkistusta. Näitä ovat `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` ja `CharacterController`-luokan lukumetodit.

| Jäsen | Allekirjoitus |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (kameran on oltava oman sisältösi sisällä) |
| `Respawn` | `() → void` |

Staattinen `LocalPlayer.CharacterController` hoitaa paikallisen pelaajan liikkumisen ja fysiikan. Sen noin 140 jäsentä on lueteltu sivulla [LocalPlayer.CharacterController](/wasm/api/character-controller/).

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

`Player` on kahva paikalliseen tai toiseen pelaajaan.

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

`Avatar`, `Prop` ja `Portal` ovat kahvoja käyttäjien sisältöön. Niiden hakumetodit noudattavat nimeämistapaa `Get*()`.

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

`AvatarPoint` tarkoittaa pelaajan katselu- tai äänipistettä. Katselupiste on avatarin pään luun lapsiobjekti. Sen etusuunta seuraa siis pään luuta ja voi poiketa kameran suunnasta. Käytä tähtäimen suuntaan `Camera.main`-ominaisuutta. Katso [CVR:n isäntäfunktioiden AvatarPoint-osio](api/cvr-bindings.md#avatarpoint).

| Jäsen | Allekirjoitus |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World` on kahva nykyiseen maailmaan, ja sitä voi käyttää vain maailmoissa. Pelin nykyisessä koontiversiossa jokainen jäsen aiheuttaa poikkeuksen `NotImplementedException`. Käsittele poikkeus tai jätä jäsen kutsumatta.

| Jäsen | Allekirjoitus |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | ominaisuus, tyyppi `string` |

Staattinen `WorldSettings` on käytettävissä vain maailmoissa.

| Jäsen | Allekirjoitus |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

Staattisella `CVRInput`-rajapinnalla voit lukea pelaajan syötettä kaikissa sisältötyypeissä. `Set*`-metodien korvaavat syötteet välittyvät peliin vain maailman virtuaalikoneesta `OnInputReady`-tapahtuman aikana. Katso [CVRInput](/wasm/api/cvr-input/).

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

`CVRCamera`, `CVRPlayerCamera` ja `CVRPortableCamera` ovat edelleen CCK:n tynkiä. Tässä CCK-versiossa ja pelin koontiversiossa niiden jäseniä ei ole sidottu, joten jätä ne käyttämättä. Katso [CVRCamera](/wasm/api/cvr-camera/).

### `WasmScripting.ProxyExtensions`

| Jäsen | Allekirjoitus |
|---|---|
| `IsDestroyed` (tyypin `object` laajennusmetodi) | `() → bool` (palauttaa toden, kun `UnityEngine.Object`-väliobjekti viittaa tuhottuun resurssiin) |

Tässä ovat kaikki CVR:n omat sidonnat. Jos avustaja yrittää kutsua jotain muuta, sen on löydyttävä UnityEnginen tai yllä kuvatun `WasmScripting`-rajapinnan tavallisista jäsenistä. Avustajan pitää jättää keksityt kutsut pois.

## Osoitteet, jotka voit antaa tekoälylle luettavaksi

Anna avustajalle nämä sivut taustatiedoksi.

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

Jos työkalusi voi hakea tietoa verkosta, pyydä sitä lukemaan nämä osoitteet koulutusdataansa turvautumisen sijaan. Tähän käy Clauden WebFetch, Geminin verkkolähteisiin tukeutuva haku tai ChatGPT:n verkkohaku.

## Työkalukohtaiset ohjeet

### Claude

Laita rajoitukset projektin ohjeisiin ja lisää samaan lohkoon osoitteet omaan ”References”-osioonsa. Ota WebFetch käyttöön ja käske Claudea lukemaan sidontasivu ennen rajapintakysymyksiin vastaamista.

Claude lisää usein usean kappaleen mittaisia XML-dokumentaatiokommentteja. Pyydä sitä kirjoittamaan vain yksirivisiä kommentteja ja jättämään dokumentaatiomerkkijonot ja `<summary>`-lohkot pois. Kun Claude näkee yhden esimerkin `BufferWriter`- ja `BufferReader`-tyyppien käytöstä, se osaa yleensä soveltaa mallia.

### Gemini

Rajoitukset voi lisätä Gemin ohjeisiin. Gemini palaa kuitenkin Claudea nopeammin kirjoittamaan esimerkiksi `System.Net.Http`-kutsuja. Pyydä sitä tarkistamaan tiedot uudelleen muutaman viestin välein. Julkisen dokumentaation osoite toimii tähän hyvin.

Gemini sekoittaa välillä CVR:n `Player`-luokan VRChatin `VRCPlayerApi`-luokkaan ja käyttää väärän luokan metodeja. Tarkista tämä ajoissa.

### ChatGPT (GPT-4o / o1 / o3 / 4.5)

Laita rajoitukset mukautettuihin ohjeisiin tai projektiin. Päättelymallit o1 ja o3 osaavat suunnitella viestitunnisteiden taulukon hyvin. Pyydä niitä kuvaamaan viestien tavumuoto ennen koodin kirjoittamista. 4o sopii yhden tiedoston skripteihin. Usean käyttäytymiskomponentin kokonaisuus sujuu paremmin, kun pyydät mallia ensin tekemään suunnitelman.

### Ollama ja paikalliset mallit

Laita rajoitukset Modelfile-tiedoston `SYSTEM`-kohtaan ja pidä teksti lyhyenä, koska paikalliset mallit kadottavat asiayhteyden nopeammin. Jos skripti on vähänkään monimutkaisempi, vältä malleja, joissa on alle noin 8 miljardia parametria.

Jaa suurempi työ vaiheisiin. Suunnittele ensin käytettävät rajapinnat, kirjoita sitten skripti ja tarkista se lopuksi. Kukin vaihe mahtuu pienempään konteksti-ikkunaan kuin kaikki kolme yhdessä.

## Mallipohja käyttäjän kehotteelle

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

Kun pyydät mallia luettelemaan sidonnat ja odottamaan vahvistustasi ennen koodin kirjoittamista, huomaat useimmat keksityt rajapinnat ajoissa.

## Tekoälyavustajien yleiset virheet

Yleisin tapa, jolla skripti lakkaa toimimasta ilman virheilmoitusta, on puuttuva `[ExternallyVisible]` Button-komponentin kutsumassa metodissa. Koodi näyttää oikealta, kääntyy ja latautuu palvelimelle, mutta painikkeen painaminen ei tee mitään. Etsi tekoälyn tuloksesta kaikki `Button.onClick`-kutsujen kohteet ja varmista, että niissä on attribuutti.

`UnityEngine.Input.GetKey(...)` on sidottu vain maailmojen skripteille. Käytä esineissä ja avatareissa `CVR.CVRInput.GetButtonDown(CVRButton.X)`-kutsua tai lue akseleita `CVRInput.Movement` ja `Look`.

`System.IO.File`, `StreamReader` ja `Path.Combine` eivät ole käytettävissä. Käytä pysyvään tallennukseen `WasmScripting.FileStorage`-rajapintaa. Jotkut avustajat keksivät apumetodin `FileStorage.WriteAllText`. Käytettävissä on `WriteFile(name, Span<byte>)` sekä sen ylikuormitus, joka ottaa argumentin `offset`. Myöskään `HttpClient` ja `UnityWebRequest` eivät kuulu sidontoihin. CVR:n HTTP-kutsut vaativat maailman käyttöoikeuden, josta kerrotaan sivulla `/wasm/world-permissions/`.

`async Task`-rakenteen lisääminen kaikkialle ei auta, koska WASM-moduuli toimii yhdessä säikeessä. `async/await` toimii, mutta se ei tuo rinnakkaisuutta, eikä työsäikeitä voi käyttää. Ajonaikaiset `UnityEngine.Object.Find`- ja `GameObject.Find`-kutsut on sidottu, mutta ne ovat hitaita. Kytke objektiviitteet mieluummin Inspectorissa.

VRChatin UdonSharp-koodilla koulutetut työkalut voivat ehdottaa esimerkiksi tunnisteita `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` ja `SendCustomNetworkEvent`. Niitä ei voi käyttää täällä. Katso muunnosohjeet sivulta [UdonSharp-vastineet](/wasm/udonsharp-mapping/). Myös VRChatin vuorovaikutustapahtuma `override void Interact()` puuttuu WASMista. Kytke `CVRInteractable` metodiin UnityEvent-tapahtumalla ja lisää metodiin `[ExternallyVisible]`.

Avustajat olettavat myös, että `[WasmSerialized]` säilyttää ajonaikaisen tilan metodikutsujen välillä. Attribuuttia tarvitaan vain tallennukseen ja lataukseen. Pidä ajonaikainen tila tavallisissa kentissä.

## Tarkistuslista ennen julkaisua

1. Luokan määrittelyssä on `public partial`, ja se periytyy luokasta `WasmScripting.WasmBehaviour`.
2. Jokainen pysyvän UnityEvent-kuuntelijan kutsuma metodi on `public`, ja sillä on `[ExternallyVisible]`. Inspectorin kytkentöjen nimet vastaavat täsmälleen skriptin nimiä.
3. Skripti ei tuo nimiavaruuksia `System.IO`, `System.Net` tai `System.Reflection.Emit` eikä käytä raskaita `System.Threading.Tasks`-rakenteita.
4. Jokaiselle Unityn tai CVR:n rajapintakutsulle löytyy vastine sivulta `/wasm/api/cvr-bindings/` tai `/wasm/api/unity-surface/`. Voit tarkistaa tämän nopeasti antamalla tekoälylle skriptin ja sidontasivut ja pyytämällä sitä merkitsemään kutsut, joille se ei löydä vastinetta.
5. Verkkokoodi käyttää `BufferWriter`- ja `BufferReader`-tyyppejä. Tarkista viestin saapuessa, että `sender` vastaa odotettua lähettäjää (esimerkiksi pelaajaa, jolla on pienin verkkotunniste, esineen maailmaan tuonutta pelaajaa tai kohteen tunnistetta).
6. `[WasmSerialized]` on vain kentissä, joiden arvon täytyy säilyä tallennuksen ja latauksen yli. Jätä attribuutti pois laskureista ja selected[]-taulukoista.
7. Skriptiin ei ole kirjoitettu salaisuuksia suoraan. Uhkamalli on sama kuin Luassa. Skriptisi jokainen tavu toimitetaan kaikille peliasiakkaille.

## Kun tekoäly jää jumiin

Näytä avustajalle kullakin sidontasivulla mainitut CCK:n tyngät, kuten `CVR.Player`. Niissä ovat metodien todelliset allekirjoitukset. Jos se ei riitä, pyydä avustajaa kirjoittamaan pieni testiskripti, joka käyttää vain kahta tai kolmea sidontaa, joista olet epävarma. Lataa se palvelimelle. Mitä pienempi skripti on, sitä nopeammin löydät ongelman.

Jos tapahtumakutsu ei välity, anna tekoälyn lukea koonnin `[RewireUnityEvents]`-lokirivit. Jos painike korostuu osoittimen alla mutta ei laukaise kutsua, syy näkyy yleensä näillä riveillä.

Jos skripti kääntyy mutta toimii pelissä väärin, anna tekoälylle pelin `Player.log`. [Käännösvirheet ja virheenkorjaus -sivun ohje tekoälyavustajien käyttöön](/wasm/errors-and-debugging/#for-ai-assistants) kertoo, miten etenet, mistä löydät lokin ja mitä rivejä siitä kannattaa etsiä.

Jos yksi työkalu jää jumiin, kokeile toista. Claude, Gemini ja ChatGPT kompastuvat eri asioihin, ja toinen tulkinta auttaa usein eteenpäin.

## Katso myös

[Pikaopas](/wasm/quickstart/) näyttää, miten kirjoitat skriptin itse, ja [Skriptien kirjoittaminen](/wasm/authoring/) kattaa koko elinkaaren. [Unity-tapahtumien uudelleenkytkentä](/wasm/unity-events-rewiring/) kuvaa `[ExternallyVisible]`-attribuutin toiminnan alusta loppuun. [Käyttöoikeudet](/wasm/permissions/) kertoo eri sisältötyyppien linkittäjistä sekä omistajan ja käyttöalueen tarkistuksista. [UdonSharp-vastineet](/wasm/udonsharp-mapping/) auttaa VRChatista tulevia sisällöntuottajia ja tekoälyavustajia, ja [Esimerkeissä](/wasm/examples/) on toteutuksia, joista avustaja voi ottaa mallia.
