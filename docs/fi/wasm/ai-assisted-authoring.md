---
title: "Tekoälyavusteinen WASM-skriptaus"
description: "Claude, Gemini, ChatGPT tai paikallinen malli: kääntyvät ja toimivat CVR:n WASM-skriptit, hiekkalaatikon säännöt, järjestelmäkehote ja tarkistuslista."
tags: [wasm, ai, authoring]
sourceHash: "9bedf9135059"
---

Tekoälyavustaja osaa kirjoittaa CVR:n WASM-skriptejä, kunhan se tuntee hiekkalaatikon rajoitukset ennen koodin kirjoittamista. Anna avustajalle alla oleva järjestelmäkehote ja kooste CVR:n omasta rajapinnasta. Tarkasta sen tuottama koodi sivun lopussa olevan tarkistuslistan avulla. Tekoälyn kirjoittamien skriptien yleisimmät ongelmat johtuvat puuttuvasta `[ExternallyVisible]`-attribuutista, VRChatista omaksutuista käytännöistä ja vain maailmoissa toimivien metodien kutsumisesta propien tai avatarien skripteissä.

CVR:n WASM-skriptit kirjoitetaan C#:lla ja käännetään etukäteen WebAssembly-moduuliksi, jonka peli suorittaa hiekkalaatikossa. Skriptin käytettävissä oleva rajapinta on suppea ja tarkasti määritelty. Avustaja olettaa helposti, että käytettävissä on koko .NET-kirjasto ja kaikki Unityn rajapinnat. Näin syntyy koodia, joka kääntyy tavallisessa C#-projektissa, mutta aiheuttaa CCK:n koontivirheen tai jää ajon aikana vaille vaikutusta ilman virheilmoitusta.

## Markdown-sivut avustajan lähteinä [#give-the-assistant-the-raw-pages]

Verkkosivuja hakevat työkalut palauttavat usein tiivistelmän selaimessa näkyvästä sivusta ja jättävät koodilohkot pois. Ohjaa avustaja sivujen Markdown-versioihin. Lisää sivun osoitteen loppuun `.md` (esimerkiksi https://cvr.wiki/wasm/api/cvr-input.md) tai anna sille kokonaisten osioiden osoitteet https://cvr.wiki/wasm/llms-full.txt ja https://cvr.wiki/wasm/api/llms-full.txt sekä sivuhakemiston osoite https://cvr.wiki/llms.txt. Propien skripteihin lyhin riittävä ohje on [Propien skriptausopas](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md). Se kuvaa Physics-, Camera-, Input- ja CVR-rajapintojen käytettävyyden jäsenkohtaisesti ja sisältää toimivan sädetestimallin.

## Järjestelmäkehote skriptien kirjoittamiseen [#what-the-ai-must-understand-before-it-writes-a-line]

Kopioi seuraava järjestelmäkehote Clauden projektiohjeisiin, Geminin Gem-kontekstiin, ChatGPT:n mukautettuihin ohjeisiin tai Ollaman Modelfile-tiedoston `SYSTEM`-kohtaan.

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

## CVR:n omien rajapintasidontojen kooste [#cvr-specific-binding-surface-snapshot]

> Kooste koskee CCK-versiota 4.0.3-Preview.2-WASM (WASM-moduuli 0.0.86). Tarkista tiedot uudelleen aina CCK:n päivittyessä. Unityn rajapinnan sidonnat on lueteltu sivulla [Rajapinnan sidonnat](/wasm/api/bindings-surface/), jossa vain maailmoissa toimivat tyypit on merkitty erikseen.

Suurin osa rajapinnasta on Unityn omaa rajapintaa. Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D ja muut tyypit toimivat Unityn dokumentaation mukaisesti, mutta vain maailmoissa käytettävillä jäsenillä ei ole vaikutusta propeissa eikä avatareissa. Alla olevat luokat ovat CVR:n lisäämiä, joten niitä ei käsitellä Unityn dokumentaatiossa. Muilta osin tekoälytyökalun on syytä noudattaa Unityn dokumentaatiota. Taulukoista käy ilmi, mitkä jäsenet ovat olemassa, mitä argumentteja ne ottavat ja mitä ne palauttavat. Rajapintojen omilla sivuilla on tarkemmat kuvaukset. Anna avustajalle linkit niihin ennen vaativampien skriptien kirjoittamista.

### `WasmScripting`-nimiavaruus: käyttäytymiskomponentin kantaluokka ja ajoympäristön palvelut [#wasmscripting-namespace-base-behaviour-and-runtime-services]

Skriptit periytyvät kantaluokasta `WasmBehaviour`.

| Jäsen | Allekirjoitus | Huomautukset |
|---|---|---|
| `[ExternallyVisible]` (metodien attribuutti) | ei ole | Vaaditaan kaikissa julkisissa metodeissa, joita Unityn pysyvät tapahtumakuuntelijat tai `TriggerScriptEvent` kutsuvat. Ilman attribuuttia kutsulla ei ole vaikutusta. |
| `[WasmSerialized]` (kenttien attribuutti) | ei ole | Välittää yksityisen kentän editorissa olevan arvon buildiin näyttämättä kenttää Inspectorissa. Käytä attribuuttia `[SerializeField]` kentissä, joiden arvot asetetaan Inspectorissa. Attribuutti ei sovellu pysyvään tallennukseen eikä ajonaikaisen tilan säilyttämiseen. |

`BufferWriter` (luokka, `IDisposable`) ja `BufferReader` (tyyppiä `ref struct` oleva tietuerakenne) pakkaavat ja purkavat viestien tavut. Kattava rajapintaviite on sivulla [BufferReader ja BufferWriter](/wasm/api/buffer-reader-writer/).

| Jäsen | Allekirjoitus |
|---|---|
| `BufferWriter`-konstruktori | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`, `(T? value)`, `(ReadOnlySpan<T> value)`, `(T[] value)` kun `T : unmanaged` |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`, `(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| `BufferReader`-konstruktori | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`, `(out T? value)`, `(out ReadOnlySpan<T> value)`, `(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`, `(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

`FileStorage` on vain maailmoissa käytettävä, avain-arvovaraston kaltainen rajapinta. Sen käyttö edellyttää käyttöoikeutta `WorldPermissions.FileStorageApiAllowed`. Tiedostot sijaitsevat paikallisten sovellustietojen alikansiossa `ChilloutVR/WorldData/<worldId>/LocalStorage/`. Nykyisessä pelibuildissa tiedoston luominen edellyttää lisäksi käyttöoikeutta `FileStorageReadRawFiles`. Jos tiedostoa ei ole, `ReadFile` aiheuttaa poikkeuksen. Kun `WriteFile`-kutsun siirtymä on suurempi kuin 0, data lisätään koko tiedoston loppuun. Lisätietoja on sivulla [Tiedostotallennus](/wasm/file-storage/).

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

`WorldPermissions` pyytää pelaajalta käyttöoikeuksia ajon aikana.

| Jäsen | Allekirjoitus |
|---|---|
| `CurrentPermissions` | staattinen `WorldPermissions` (tällä hetkellä myönnetyt käyttöoikeudet) |
| `Request` | `static (WorldPermissions permissions) → void` (enintään yksi pyyntö maailman latausta kohti, katso [Maailman käyttöoikeudet](/wasm/world-permissions/)) |
| Kentät: `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (oletus 4 Mt) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

`WasmUtils` kertoo skriptille sen suorituskontekstin. Sivulla `/wasm/permissions/` kuvataan eri kontekstien merkitys. Pelin aiheuttamat poikkeukset välittyvät Release-buildissa tyyppinä `WasmRemoteException` ja Debug-buildissa toiseen poikkeukseen käärittyinä. Sieppaa siis `Exception` ja lue `GetBaseException()`-metodin palauttama poikkeus ([Skriptin poikkeukset](/wasm/errors-and-debugging/#exceptions-in-your-script)).

| Jäsen | Allekirjoitus |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, määräytyy koonnin aikana esikääntäjän määrittelystä `CVR_SCRIPTING_CONTEXT_*`, ei kutsua peliin) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (maailmoissa `Any`, propeissa propin maailmaan tuoneella pelaajalla `Self` ja muilla `Other`, avatareissa nykyisessä pelibuildissa `None`) |

### `CVR`-nimiavaruus: pelin rajapinta [#cvr-namespace-game-side-surface]

`Networking` välittää viestejä samaa sisältöä suorittavien peliasiakkaiden välillä. Pelissä se ja `SendType` ovat nimiavaruudessa `CVR`, mutta Unityn käännöksessä käytettävässä CCK:n rajapintaversiossa ne kuuluvat nimiavaruuteen `WasmScripting`. Käytä siis molempia `using`-rivejä. Rajapinta toimii maailmojen, propien ja avatarien skripteissä, mutta avatarin käyttäjän peliasiakkaassa oleva avatarin kopio ei voi lähettää viestejä muille kopioille ([Verkkoliikenne](/wasm/networking/#avatar-scripts)).

| Jäsen | Allekirjoitus |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (tapahtuma, jolle voi asettaa käsittelijän) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (paikkamerkki nykyisessä pelibuildissa, ei palauta todellista pelaajaa. Käytä sen sijaan [pienimmän verkkotunnisteen mallia](/wasm/networking/#authority-patterns)) |
| `Ping` | ominaisuus `int` |
| `GetServerStartTime` | `() → long` (palauttaa nykyisessä pelibuildissa arvon 0) |
| `GetServerUptime` | `() → long` (nykyisessä pelibuildissa Unix-aika millisekunteina pelaajan omasta kellosta) |
| `SendType` | luettelotyyppi: `Unreliable`, `UnreliableSequenced`, `Reliable` (kaksi ensimmäistä käyttävät epäluotettavaa lähetystä) |

Staattinen `LocalPlayer` tarkoittaa kyseistä peliasiakasta käyttävää pelaajaa. Se on käytettävissä maailmoissa ja propeissa. Avatareissa toimivat vain jäsenet `PlayerObject`, `GetPlaySpaceScale` ja `GetPlaySpaceOffset` sekä tyypin `CharacterController` arvoja lukevat metodit.

| Jäsen | Allekirjoitus |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (kameran on oltava skriptin omassa sisällössä) |
| `Respawn` | `() → void` |

Staattinen `LocalPlayer.CharacterController` käsittelee paikallisen pelaajan liikkumista ja fysiikkaa. Sen noin 140 jäsentä on lueteltu sivulla [LocalPlayer.CharacterController](/wasm/api/character-controller/).

| Jäsen | Allekirjoitus |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)` sekä ylikuormitus ilman kiertoa |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | katso rajapinnan oma sivu |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| Kävelyn, lentämisen, uimisen, hyppäämisen, painovoiman ja maakosketuksen asetusten lukeminen ja muuttaminen | `GetMaxWalkSpeed()`, `SetJumpImpulse(float)`, `SetOverrideGravity(...)`, ... |

`Player` on kahva paikalliseen pelaajaan tai toiseen pelaajaan.

| Jäsen | Allekirjoitus |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string` (edellyttää käyttöoikeutta `AccessUserIdentity`) |
| `GetUsername` | `() → string` (ei edellytä käyttöoikeutta) |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (aiheuttavat poikkeuksen tässä buildissa. Sieppaa `Exception`, älä `NotImplementedException`-poikkeusta) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

`Avatar`, `Prop` ja `Portal` ovat kahvoja käyttäjien sisältöihin, ja niiden metodien nimet noudattavat `Get*()`-käytäntöä.

| Jäsen | Avatar | Prop | Portaali |
|---|---|---|---|
| `GetAllAvatars` / `GetAllProps` (staattinen) | `() → Avatar[]` | `() → Prop[]` | ei ole |
| `GetCurrentAvatar` / `GetCurrentProp` (staattinen) | `() → Avatar` | `() → Prop` | ei ole |
| `GetWearer` / `GetSpawner` | `() → Player` | `() → Player` | ominaisuus `Spawner → Player` |
| `GetName` / `GetContentId` | molemmat `() → string` | molemmat `() → string` | ei ole |
| `GetRootObject` / `GetRootTransform` | `() → GameObject` / `() → Transform` | sama | ominaisuudet `RootObject` / `RootTransform` |
| `GetPosition` / `SetPosition` | ei ole | ei ole | `() → Vector3` / `(Vector3) → void` |
| `GetRotation` / `SetRotation` | ei ole | ei ole | `() → Quaternion` / `(Quaternion) → void` |
| `IsAnchored` | ei ole | ei ole | `() → bool` |
| `Destroy` | ei ole | `() → void` | ei ole |
| `SetCollisionExcludeLayers` | `(LayerMask) → void` | `(LayerMask) → void` | ei ole |
| `GetCollisionExcludeLayers` / `ResetCollisionExcludeLayers` | molemmat | molemmat | ei ole |

`AvatarPoint` tarkoittaa pelaajan katselupisteen tai äänipisteen sijaintia. Katselupiste on avatarin pääluun lapsiobjekti, joten etusuunta seuraa pääluun suuntaa eikä välttämättä kameran tarkkaa katselusuuntaa. Käytä tähtäyssuunnan määrittämiseen `Camera.main`-ominaisuutta. Tarkempi kuvaus on [CVR:n rajapintasivun AvatarPoint-osiossa](api/cvr-bindings.md#avatarpoint).

| Jäsen | Allekirjoitus |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World` on kahva nykyiseen maailmaan, ja se on käytettävissä vain maailmoissa. Nykyisessä pelibuildissa jokaisen jäsenen käyttö aiheuttaa poikkeuksen myös maailmaskriptissä (lokissa lukee `NotImplementedException`, mutta skripti saa poikkeuksen `WasmRemoteException`, Debug-buildissa toiseen poikkeukseen käärittynä). Sieppaa `Exception` tai jätä rajapinta käyttämättä.

| Jäsen | Allekirjoitus |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | ominaisuus `string` |

`WorldSettings` on staattinen ja käytettävissä vain maailmoissa.

| Jäsen | Allekirjoitus |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

Staattinen `CVRInput` välittää pelaajan syötteen kaikkien sisältötyyppien skripteille. `Set*`-metodeilla asetettu korvaava syöte välittyy peliin vain maailmaskriptistä `OnInputReady`-tapahtuman aikana. Katso [CVRInput](/wasm/api/cvr-input/).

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

`CVRCamera`, `CVRPlayerCamera` ja `CVRPortableCamera` ovat käytettävissä vain Unityn käännöksessä käytettävässä CCK:n rajapintaversiossa. Skriptin koonnissa käytettävästä rajapinnasta ne puuttuvat kokonaan, joten niitä käyttävä skripti kääntyy Unityssa, mutta CCK:n koonti epäonnistuu (`CS0246` tai `CS0103`, tai `CS0234`, kun nimeksi kirjoitetaan `CVR.CVRCamera`). Käytä sen sijaan `Camera.main`-ominaisuutta ja omia kameroita (lisätietoja sivulla [CVR:n kamerat](/wasm/api/cvr-camera/)). `CVRUtils.CrashVM()` pysäyttää tarkoituksellisesti sisällön skriptit. Se on käytettävissä vain WASM-buildissa, joten sijoita kutsu ehdon `#if CVR_SCRIPTING_ENVIRONMENT` sisään.

### `WasmScripting.ProxyExtensions` [#wasmscriptingproxyextensions]

| Jäsen | Allekirjoitus |
|---|---|
| `IsDestroyed` (tyypin `object` laajennusmetodi) | `() → bool` (palauttaa toden, kun viitteen kohteena oleva objekti on tuhottu. `obj == null` tekee saman tarkistuksen) |

Tässä on CVR:n oma rajapinta kokonaisuudessaan. Muiden tekoälyn ehdottamien kutsujen on löydyttävä UnityEnginen tai edellä kuvatun `WasmScripting`-rajapinnan tavallisista jäsenistä. Jos vastinetta ei löydy, avustajan tulee kieltäytyä kirjoittamasta keksittyjä kutsuja.

## Tekoälyavustajan lähdesivut [#urls-to-feed-the-ai-or-have-it-fetch]

Seuraavat sivut kannattaa antaa avustajalle, vaikka ne vievät tilaa sen konteksti-ikkunasta.

| Sivu | Mitä tekoäly löytää sivulta |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | CVR:n rajapinnan kaikki jäsenet aihepiireittäin. |
| `/wasm/api/unity-surface/` | Unityn rajapinnan toiminta skripteissä, kenen objekteja skripti saa muuttaa, vain maailmoissa toimivat tyypit ja jäsenet, turvallisuusrajoitukset sekä käytettävät Unity 2022:n nimet. |
| `/wasm/api/types/` | Jokaiselle tyypille oma sivu, joka luettelee kaikki sidotut jäsenet ja niiden käyttökohteet, esimerkiksi `/wasm/api/types/unityengine/transform/`. |
| `/wasm/api/not-exposed/` | Mitä hiekkalaatikko estää. Vähentää esimerkiksi sen selvittämiseen kuluvaa aikaa, miksi `File.WriteAllText` ei toimi. |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`, `[ExternallyVisible]` ja muut attribuutit. |
| `/wasm/events/` | Tapahtumien tarkat nimet ja allekirjoitukset. |
| `/wasm/permissions/` | Mitä metodeja ja ominaisuuksia maailmojen, propien ja avatarien skriptit voivat käyttää ja mitä objekteja ne saavat käsitellä. |
| `/wasm/world-permissions/` | Käyttöoikeuksien `AccessUserIdentity` ja `FileStorageApiAllowed` sekä tallennuskiintiön pyytäminen pelaajalta ja osittaisten hyväksyntöjen käsittely. |
| `/wasm/unity-events-rewiring/` | Attribuutin `[ExternallyVisible]` toiminta koonnista tapahtumakutsuun asti sekä sen puuttumisen seuraukset. |
| `/wasm/serialization/` | Attribuutin `[WasmSerialized]` toiminta ja Inspectorissa asetettujen arvojen välittyminen skriptiin. |
| `/wasm/networking/` | Metodin `Networking.SendMessage` ylikuormitukset, tyyppien `BufferWriter` ja `BufferReader` käyttötavat sekä lähetystavat. |
| `/wasm/api/buffer-reader-writer/` | Tarkka syntaksi viestien pakkaamiseen ja purkamiseen (tekoälytyökalut keksivät helposti ylikuormituksia). |
| `/wasm/errors-and-debugging/` | Tarkistimen kaikki virhetunnisteet ja niiden korjaukset sekä pelin lokin lukeminen, kun skripti kääntyy mutta ei toimi. |
| `/wasm/examples/` ja `/wasm/examples/ports/` | Toimivia toteutusmalleja, myös UdonSharp-skriptien muunnoksia WASM-muotoon. |

Jos työkalulla on verkkolähteiden tuki (Clauden WebFetch, Geminin verkkolähteisiin perustuva haku tai ChatGPT:n verkkohaku), pyydä sitä lukemaan sivut näistä osoitteista koulutusdataan turvautumisen sijaan.

## Työkalukohtaiset ohjeet [#tool-specific-notes]

| Työkalu | Rajoitusten sijainti | Huomioitavaa |
| --- | --- | --- |
| Claude | Projektin ohjeet, osoitteet saman ohjetekstin Lähteet-osiossa. Ota WebFetch käyttöön ja pyydä Claudea lukemaan sidontasivu ennen rajapintoja koskeviin kysymyksiin vastaamista. | Claude kirjoittaa pitkiä XML-dokumentaatiokommentteja, joten pyydä yksirivisiä kommentteja ilman `<summary>`-lohkoja. Yhden `BufferWriter`- ja `BufferReader`-esimerkin jälkeen se osaa soveltaa näitä malleja hyvin. |
| Gemini | Gem. Julkisen dokumentaation osoite toimii luotettavasti verkkolähteenä. | Gemini palaa muita nopeammin ehdottamaan `System.Net.Http`-kutsuja, joten pyydä sitä tarkistamaan tiedot lähteistä muutaman viestin välein. Se myös sekoittaa CVR:n tyypin `Player` VRChatin tyyppiin `VRCPlayerApi`. |
| ChatGPT (GPT-4o, o1, o3, 4.5) | Custom Instructions tai Project. | Päättelymallit suunnittelevat viestitunnisteiden taulukon hyvin, joten pyydä kuvaus viestien tavumuodosta ennen koodia. 4o soveltuu yhden tiedoston skripteihin. Laajemmat toteutukset onnistuvat paremmin, kun malli laatii ensin suunnitelman. |
| Ollama ja paikalliset mallit | Modelfile-tiedoston `SYSTEM`-kohta. Pidä kehote lyhyenä, koska paikalliset mallit kadottavat asiayhteyden muita nopeammin. | Vältä alle noin 8 miljardin parametrin malleja muissa kuin yksinkertaisissa skripteissä. Jaa laajempi työ vaiheisiin (käytettävien rajapintojen suunnittelu, koodin kirjoittaminen ja tarkistus), jotta kukin vaihe mahtuu pienempään konteksti-ikkunaan. |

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

Yleisin virhe, joka ei aiheuta virheilmoitusta, on Button-komponentin kohdemetodista puuttuva `[ExternallyVisible]`. Koodi voi näyttää oikealta, kääntyä ja latautua palvelimelle, vaikka painikkeen painalluksella ei ole vaikutusta. Etsi tekoälyn kirjoittamasta koodista jokainen `Button.onClick`-tapahtuman kohdemetodi ja varmista, että sillä on attribuutti.

`UnityEngine.Input.GetKey(...)` on sidottu vain maailmaskripteille. Käytä propeissa ja avatareissa kutsua `CVR.CVRInput.GetButtonDown(CVRButton.X)` tai lue akseleita `CVRInput.Movement` ja `Look`.

`System.IO.File`, `StreamReader` ja `Path.Combine` eivät ole käytettävissä. Pysyvään tallennukseen käytetään rajapintaa `WasmScripting.FileStorage`, joka toimii vain maailmaskripteissä. Jotkin tekoälyavustajat keksivät apumetodin `FileStorage.WriteAllText`, vaikka kirjoittamiseen on käytettävissä vain `WriteFile(name, Span<byte>)` ja sen ylikuormitus, joka ottaa argumentin `offset`. Myöskään `HttpClient` ja `UnityWebRequest` eivät ole käytettävissä. Nykyisessä pelibuildissa ei ole HTTP-rajapintaa skripteille, vaan maailman HTTP-käyttöoikeus tallennetaan ainoastaan asetuksena.

Rakenteiden `async Task` lisääminen kaikkialle ei auta, sillä skriptit suoritetaan yhdessä säikeessä. `async/await` toimii, mutta ei mahdollista rinnakkaista suoritusta, eivätkä työsäikeet ole käytettävissä. Metodit `GameObject.Find` ja `Transform.Find` ovat sidottuja (metodiperhe `FindObjectOfType` ei ole), mutta haku on hidasta. Inspectorissa määritetyt viitteet toimivat paremmin.

VRChatin UdonSharpilla koulutetut tekoälytyökalut ehdottavat esimerkiksi ilmauksia `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` ja `SendCustomNetworkEvent`, joita ei voi käyttää CVR:n WASM-skripteissä. Niiden vastineet kuvataan sivulla [UdonSharp-vastineet](/wasm/udonsharp-mapping/). Myöskään VRChatin vuorovaikutustapahtumaa `override void Interact()` ei ole WASMissa. Kytke sen sijaan `CVRInteractable` kutsumaan metodia UnityEvent-tapahtuman kautta ja merkitse metodi attribuutilla `[ExternallyVisible]`.

Avustajat olettavat myös, että `[WasmSerialized]` säilyttää ajonaikaisen tilan metodikutsujen tai vierailujen välillä. Attribuutti välittää vain yksityisen kentän editorissa olevan arvon buildiin. Säilytä ajonaikainen tila tavallisissa kentissä ja tallenna vierailusta toiseen säilytettävät tiedot rajapinnalla `FileStorage`.

## Tarkistuslista ennen julkaisua [#verification-checklist-before-you-ship]

1. Tarkista, että luokka on `public partial` ja periytyy luokasta `WasmScripting.WasmBehaviour`.
2. Varmista, että jokainen pysyvän UnityEvent-kuuntelijan kohdemetodi on `public` ja että sillä on attribuutti `[ExternallyVisible]`. Tarkista, että Inspectorin kytkennöissä näkyvät metodien nimet vastaavat täsmälleen skriptin nimiä.
3. Varmista, ettei skripti tuo nimiavaruuksia `System.IO`, `System.Net` tai `System.Reflection.Emit` eikä käytä raskaita `System.Threading.Tasks`-rakenteita.
4. Tarkista, että jokaiselle Unityn ja CVR:n rajapintakutsulle löytyy vastaava jäsen tyypin omalta sivulta kohdasta `/wasm/api/types/` tai sivulta `/wasm/api/cvr-bindings/`. Nopea tapa tarkistaa asia on antaa tekoälylle skripti ja kyseiset sivut ja pyytää sitä merkitsemään kaikki kutsut, joille se ei löydä vastinetta.
5. Varmista, että verkkokoodi käyttää tyyppejä `BufferWriter` ja `BufferReader` ja vertaa viestin saapuessa arvoa `sender` odotettuun lähettäjään (pienimmän verkkotunnisteen perusteella valittu tilasta vastaava pelaaja, propin maailmaan tuonut pelaaja, kohdetunnisteen perusteella tunnistettu pelaaja tai muu odotettu lähettäjä). Tarkista myös viestin pituus ennen sen lukemista.
6. Merkitse Inspectorissa asetettavat yksityiset kentät attribuutilla `[SerializeField]` ja jätä `[WasmSerialized]` pois laskureista ja selected[]-taulukoista.
7. Varmista, ettei skriptissä ole koodiin kirjoitettuja salaisuuksia. Uhkamalli on sama kuin Luassa, sillä skriptin jokainen tavu toimitetaan kaikille peliasiakkaille.
8. Tarkista, ettei yksikään skripti lisää omaa `WasmBehaviour`-luokkaa kutsulla `AddComponent<T>()`, joka aiheuttaa nykyisessä pelibuildissa poikkeuksen. Lisää skripti objektiin Unityssa ja poista komponentin valintamerkki, jos sen on oltava aluksi poissa käytöstä. Kytke se päälle koodissa komennolla `enabled = true`.
9. Testaa skripti Unityn Play Mode -tilan lisäksi myös pelissä. Testaa maailma Build & Test -toiminnolla ja prop lähettämällä se palvelimelle ja tuomalla se maailmaan (Build & Test ei tuo propeja maailmaan nykyisessä pelibuildissa). Testaa verkossa toimiva tai vain omistajalle tarkoitettu koodi palvelimelle lähetetyllä sisällöllä ja toisella peliasiakkaalla.

## Tekoälyavusteisen skriptauksen vianmääritys [#what-to-do-when-the-ai-is-stuck]

Anna avustajalle CVR:n tyyppien (esimerkiksi `CVR.Player`) rajapintasivu, jossa ovat tarkat allekirjoitukset. Anna Unityn jäsenestä tyypin oma sivu, josta käy ilmi, onko jäsen sidottu, ja josta löytyy linkki Unityn dokumentaatioon. Jos tämä ei riitä, pyydä avustajaa kirjoittamaan pieni testiohjelma, joka käyttää vain kahta tai kolmea epäselvää sidontaa, ja lähetä se palvelimelle. Mitä pienempi skripti on, sitä nopeammin ongelma löytyy.

Jos tapahtumakutsu ei välity, kopioi koontilokin `[RewireUnityEvents]`-rivit tekoälylle luettavaksi. Jos painike korostuu osoittimen ollessa sen päällä mutta painallus ei käynnistä tapahtumaa, syy näkyy yleensä näissä riveissä.

Jos skripti kääntyy mutta toimii pelissä väärin, anna tekoälylle pelin `Player.log`-tiedosto. [Käännösvirheet ja virheenkorjaus -sivun ohje tekoälyavustajille](/wasm/errors-and-debugging/#for-ai-assistants) kuvaa työvaiheet, lokin sijainnin ja etsittävät lokirivit.

Jos ongelma ei ratkea yhdellä työkalulla, kokeile toista. Claude, Gemini ja ChatGPT erehtyvät eri asioissa, joten toisen avustajan arvio auttaa usein etenemään.

## Aiheesta lisää [#see-also]

[Pikaopas](/wasm/quickstart/) neuvoo skriptin kirjoittamisen käsin, ja [Skriptien kirjoittaminen](/wasm/authoring/) kattaa skriptin koko elinkaaren. [Unity-tapahtumien uudelleenkytkentä](/wasm/unity-events-rewiring/) kuvaa attribuutin `[ExternallyVisible]` toiminnan koonnista tapahtumakutsuun asti. [Käyttöoikeudet](/wasm/permissions/) kertoo, mitä rajapintoja ja objekteja kukin sisältötyyppi voi käyttää. [UdonSharp-vastineet](/wasm/udonsharp-mapping/) auttaa VRChatista siirtyviä sisällöntuottajia ja tekoälyavustajia. Sivulla [Esimerkit](/wasm/examples/) on toteutusmalleja, joita tekoäly voi käyttää mallina.
