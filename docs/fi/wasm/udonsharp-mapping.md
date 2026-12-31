---
title: UdonSharpin ja CVR WASM:n vastaavuudet
description: "Sovitusviite VRChatin sisällöntuottajille: UdonSharpin kantaluokkien, tapahtumien, verkkoliikenteen, omistajuuden ja syötteiden vastineet CVR:n WASM:ssa."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "14198d6f7af2"
---

Suurin osa VRChatin UdonSharpista tutuista käytännöistä soveltuu myös CVR:ään. UdonSharp kääntää rajatun C#-kielen osajoukon VRChatin Udon-tavukoodiksi. CVR:n WASM-skripteissä C# on käytettävissä lähes kokonaan, ja skriptit käännetään WebAssemblyksi. Peli suorittaa niitä hiekkalaatikossa, jossa kullekin kutsulle on aikaraja. Molemmissa skriptiluokat periytyvät käyttäytymiskomponentin kantaluokasta, ja käytössä on `Player`-tyyppinen rajapinta, pelaajiin, propeihin ja maailmoihin liittyviä tapahtumia sekä verkkoviestien välitys.

Merkittäviä eroja on kaksi. Udon synkronoi kentät automaattisesti, kun taas WASM:ssa jaetun tilan synkronointi edellyttää erikseen lähetettäviä viestejä. WASM tukee geneerisiä tyyppejä ja metodeja, LINQiä, periytymistä, try/catch-poikkeuskäsittelyä ja binääristä serialisointia, jotka eivät ole käytettävissä Udonissa. Seuraavat vastaavuustaulukot auttavat sovittamaan skriptit osa kerrallaan.

Vertailu perustuu UdonSharpiin (https://github.com/vrchat-community/UdonSharp) ja CVR:n osalta CCK:n WASM-moduulin mukana toimitettaviin `CVR`- ja `WasmScripting`-luokkiin, joita vasten skriptit käännetään.

## Arkkitehtuurin yleiskuva [#high-level-architecture]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Kantaluokka | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (vaatii määreen `partial`) |
| Ajoympäristö | Udon-virtuaalikone (omaa toteutusta, pinopohjainen) | WebAssembly hiekkalaatikossa, jossa kullekin kutsulle on aikaraja (katso [Rajoitukset](limits.md#compute-budget)) |
| Kielen osajoukko | C#:n osajoukko, josta puuttuvat geneeriset tyypit ja metodit, suurin osa delegaattituesta, LINQ ja try/catch | Lähes koko C#, käännetään etukäteen (geneeriset tyypit ja metodit, LINQ, try/catch, asynkroninen suoritus yhdessä säikeessä) |
| Käännöksen tulos | Udonin assembly-koodi, joka tallennetaan resurssiin `UdonSharpProgramAsset` (`.asset`) | `Assets/WasmModule.wasm` |
| Skriptien määrä objektia kohti | Yksi `UdonSharpBehaviour` komponenttia kohti | Yksi skriptimoduuli sisältöä (maailmaa, propia tai avataria) kohti. Kaikki sisällön käyttäytymiskomponentit jakavat moduulin, aikabudjetin ja verkkokanavan. |
| Reflektio | Emuloidaan kääntäjän luomalla apukoodilla | Oletuksena poissa käytöstä. Ota käyttöön `enableReflection` komponentissa `CCKWasmProjectDescriptor`, jolloin moduulin koko kasvaa. |
| Säikeet | Yksi säie | Yksi säie, ei työsäikeitä |

CVR:n toteutusta esitellään tarkemmin sivuilla [Arkkitehtuuri](architecture.md), [Ajonaikainen elinkaari](runtime-lifecycle.md) ja [Skriptien kirjoittaminen](authoring.md).

## Kantaluokkien vastaavuus [#base-class-mapping]

```csharp
// UdonSharp (VRChat)
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

public class Foo : UdonSharpBehaviour
{
    public void Start() { }
    public void Update() { }
}
```

```csharp
// CVR WASM (equivalent shape)
using UnityEngine;
using WasmScripting;

public partial class Foo : WasmBehaviour
{
    public void Start() { }
    public void Update() { }
}
```

Muista lisätä määre `partial` jokaiseen `WasmBehaviour`-aliluokkaan. CCK tuottaa luokan toisen osan, joka palauttaa Inspectorissa asetetut arvot ja välittää tapahtumakutsut (katso [Skriptien kirjoittaminen](authoring.md#create-a-behaviour)).

## Käsitteet [#concepts]

| Käsite | UdonSharp | CVR WASM |
| --- | --- | --- |
| Paikallinen pelaaja | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| Muut pelaajat | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| Pelaajan näyttönimi | `player.displayName` | `player.GetUsername()` |
| Pysyvä käyttäjätunniste | `player.userId` (vanhentunut julkisessa versiossa, ei säily samana istunnosta toiseen) | `player.GetUserId()`, edellyttää maailman käyttöoikeutta `AccessUserIdentity` |
| Verkkotunniste | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| Tuhotut objektit | `VRC.SDKBase.Utilities.IsValid(...)` | `obj == null` tai `obj.IsDestroyed()`. Maailmaskripti voi muuttaa mitä tahansa oman maailmansa skenessä. |
| Omistajuuden tarkistus | `Networking.IsOwner(gameObject)` tai `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | GameObject-kohtaista omistajuutta ei ole. Maailmassa jokainen peliasiakas valitsee tilasta vastaavaksi saman pelaajan, jolla on pienin verkkotunniste (katso [Vastuunjakomallit](networking.md#authority-patterns)). `Networking.GetInstanceOwner()` ei palauta nykyisessä pelibuildissa todellista pelaajaa. Propeissa `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` (propin maailmaan tuonut pelaaja) |
| Omistajuuden siirto | `Networking.SetOwner(player, gameObject)` | Ei suoraa vastinetta. Kun vastuu perustuu pienimpään verkkotunnisteeseen, se siirtyy itsestään tapahtumassa `OnPlayerLeft` tilasta vastaavan pelaajan poistuessa. |
| Loki | `Debug.Log(...)` | `Debug.Log(...)`, kirjoittaa pelin lokitiedostoon `Player.log` (katso [Käännösvirheet ja virheenkorjaus](errors-and-debugging.md#where-the-log-is)) |

Pelaajarajapinta kuvataan kokonaisuudessaan [CVR-rajapinnan Player-osiossa](api/cvr-bindings.md#player). Omistajuuden ja käyttöalueen säännöt on kuvattu sivulla [Käyttöoikeudet](permissions.md).

## Tapahtumien takaisinkutsut [#event-callbacks]

| UdonSharpin tapahtuma | Vastine CVR WASM:ssa | Huomautukset |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | Samat nimet | WASM:ssa on lisäksi tapahtumat `PostUpdate`, `PostLateUpdate`, `PostFixedUpdate`, jotka suoritetaan Unityn ja CVR:n järjestelmien jälkeen (katso [Suoritusjärjestys](events.md#execution-order)) |
| `OnEnable`, `OnDisable`, `OnDestroy` | Samat nimet | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | Parametrin tyyppi on eri |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | Huomaa pääte `-ed` |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | CVR:n tapahtumalla on vain yksi argumentti, joten se ei kerro, mille törmäyttimelle pelaaja saapui. Unityn `OnTriggerEnter(Collider)` ei koskaan laukea pelaajan törmäyttimistä. Sijoita kukin laukaisualue omaan GameObjectiinsa, jolla on oma skripti (katso [Pelaajatapahtumat](events.md#player-events)). |
| `OnTriggerEnter(Collider)` | Sama | Unityn fysiikkatapahtuma toimii samalla tavalla |
| `OnCollisionEnter(Collision)` | Sama | |
| `OnPickup`, `OnDrop` (VRCPickup) | Ei suoraa vastinetta | CVR:n vuorovaikutus kytketään `CVRPointer`- ja `CVRInteractable`-komponenttien sekä pysyvien UnityEvent-kutsujen avulla |
| `OnPreSerialization`, `OnDeserialization` | Ei vastinetta | Udon synkronoi automaattisesti. CVR käyttää erikseen lähetettäviä ja vastaanotettavia viestejä (`Networking.SendMessage` / `OnReceiveMessage`). |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | `OnInstanceOwnerChange(CVR.Player)` on olemassa, mutta `Networking.GetInstanceOwner()` ei palauta nykyisessä pelibuildissa todellista pelaajaa. Perusta vastuunjako pienimpään verkkotunnisteeseen ja siirrä vastuu tapahtumassa `OnPlayerLeft`. |
| `OnInputJump(bool, UdonInputEventArgs)` | `CVRInput`: lue `CVRInput.GetButtonDown(CVRButton.Jump)` metodissa `Update` tai tilaa tapahtuma `OnInputReady` |
| `OnAvatarEyeHeightChanged` | Ei suoraa vastinetta | Lue `LocalPlayer.PlayerObject.GetCurrentHeight()` ja laske muutos edelliseen arvoon verrattuna |
| `OnStationEntered(VRCPlayerApi)` | Ei suoraa vastinetta | CVR:ssä käytetään tuoli- ja istuinkomponentteja, eikä siinä ole sisäänrakennettua asemarajapintaa |
| `VRCPlayerApi.IsUserInVR()` | Ei suoraa vastinetta. Metodilla `LocalPlayer.GetPlaySpaceOffset()` voi arvioida, käyttääkö pelaaja VR-laitteita. Peli ilmoittaa työpöytätilassa aina nollasiirtymän. VR-käyttäjän siirtymä muuttuu nollasta poikkeavaksi, kun hän liikkuu pelialueellaan. Täsmälleen seuranta-alueen keskellä paikallaan seisovan VR-käyttäjän siirtymä on myös nolla. |

Koko CVR:n tapahtumaluettelo on sivulla [Tapahtumat](events.md).

## Verkkoliikenne [#networking]

Suurimmat erot näiden kahden välillä ovat verkkoliikenteessä.

### Jaettu tila Udonissa [#networked-state-udons-approach]

```csharp
// UdonSharp
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class Counter : UdonSharpBehaviour
{
    [UdonSynced(UdonSyncMode.None)] public int count;

    public override void OnDeserialization() { UpdateUi(); }

    public void Increment()
    {
        if (!Networking.IsOwner(gameObject))
            Networking.SetOwner(Networking.LocalPlayer, gameObject);
        count++;
        RequestSerialization();
    }
}
```

Udon huolehtii tavumuodosta, serialisoinnin ajoituksesta ja myöhemmin liittyvien pelaajien synkronoinnista. CVR:ssä nämä asiat toteutetaan skriptissä.

### Jaettu tila CVR:ssä [#networked-state-cvrs-approach]

```csharp
// CVR WASM: explicit messaging
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Counter : WasmBehaviour
{
    private int count;
    private const byte MSG_COUNT = 1;

    void Start()   { Networking.OnReceiveMessage += OnNet; }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void OnClicked()
    {
        if (!IsAuthority()) return;              // only the authority writes
        count++;
        Broadcast();
    }

    // The authority sends the count to newcomers, and the next one takes over
    // when it leaves (the leaving player can still be listed here).
    public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
    public void OnPlayerLeft(Player player)   { if (IsAuthority(player)) Broadcast(); }

    // GetInstanceOwner() returns no real player in the current game build,
    // so every client picks the player with the lowest network id.
    private static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
        {
            if (p == null || p == ignore) continue;
            if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
        }
        return best;
    }

    private static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore);
        Player me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }

    private void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_COUNT);
        w.Write(count);
        Networking.SendMessage(w, null, SendType.Reliable);
    }

    private void OnNet(Player sender, Span<byte> msg)
    {
        var r = new BufferReader(msg);
        r.Read(out byte tag);
        if (tag != MSG_COUNT) return;
        Player authority = GetAuthority();
        if (authority == null || sender != authority) return;
        r.Read(out count);
    }
}
```

Suunnittele viestintäprotokolla, valitse SendType ja tarkista, että viestin lähettäjä vastaa tilasta. CVR:n kehittäjät pitävät tätä etuna, koska kaistan käyttö on ennakoitavaa eikä taustalla siirry tietoa automaattisesti. Toteutus kuitenkin vaatii enemmän koodia. [Verkossa synkronoitavan laskurin esimerkissä](examples/06-networked-counter.md) on kokonainen toteutus, [BufferReader ja BufferWriter](api/buffer-reader-writer.md) käsittelee viestien pakkaamista ja [Verkkoliikenne](networking.md) kertoo budjetit ja viestien hylkäyssäännöt.

### Omistajuusmalli [#ownership-model]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Omistajuuden laajuus | `GameObject`-kohtainen | Ei sisäänrakennettua omistajuutta. Skripti valitsee yhden tilasta vastaavan pelaajan koko instanssille. |
| Omistajuuden ottaminen | `Networking.SetOwner(player, gameObject)` | Ei mahdollista. Tilasta vastaa pelaaja, jolla on pienin verkkotunniste. |
| Omistajuudesta luopuminen | Automaattisesti yhteyden katketessa | Automaattisesti yhteyden katketessa. Seuraavaksi pienimmän verkkotunnisteen pelaaja ottaa vastuun tapahtumassa `OnPlayerLeft`. |
| Tarkistus | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | Oma `GetAuthority()`- tai `IsAuthority()`-apumetodi, joka käyttää metodia `Player.GetAllPlayers()` |
| Vastuun siirtävä tapahtuma | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`, jossa poistuva pelaaja jätetään valinnan ulkopuolelle |

CVR:ssä instanssilla on omistaja, mutta skriptirajapinta ei nykyisessä pelibuildissa pysty selvittämään sitä. `Networking.GetInstanceOwner()` on toistaiseksi paikkamerkki, joka ei palauta todellista pelaajaa, ja `OnInstanceOwnerChange` laukeaa vain omistajan vaihtuessa. Kumpikaan ei siten sovellu vastuunjakoon. Kohdassa [Vastuunjakomallit](networking.md#authority-patterns) kuvataan pienintä verkkotunnistetta käyttävä korvaava apumetodi. Verkkotunnisteet ovat samat kaikilla peliasiakkailla, mutta `Player.GetAllPlayers()` voi palauttaa pelaajat eri järjestyksessä. Älä siis jaa rooleja pelaajien sijainnin perusteella luettelossa.

Propin omistajuuden voi tarkistaa ehdolla `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. Ehto täyttyy propin maailmaan tuoneella pelaajalla. Avatarin skriptin omistajakontekstiksi määräytyy nykyisessä peliasiakkaassa `None` (katso [Käyttöoikeudet](permissions.md)).

### Mukautetut tapahtumat peliasiakkaiden välillä [#custom-events-across-clients]

```csharp
// UdonSharp
SendCustomNetworkEvent(NetworkEventTarget.All, "MyEvent");
SendCustomNetworkEvent(NetworkEventTarget.Owner, "MyOwnerOnlyEvent");
```

```csharp
// CVR WASM: wrap the event name yourself
using var w = new BufferWriter(32);
w.Write((byte)MSG_CUSTOM_EVENT);
w.Write("MyEvent");
Networking.SendMessage(w,
    playerIds: null,                                 // null = broadcast to all others
    sendType: SendType.Reliable);
```

Jos viesti on tarkoitus lähettää vain tilasta vastaavalle pelaajalle, hae pelaaja apumetodilla `GetAuthority()` ja anna `new short[] { owner.GetNetworkId() }` argumentiksi `playerIds`.

## Syötteet [#input]

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (toimii U#:ssa VRC:n rajoituksin) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)`, vertaa arvoa arvoon `WasButtonDown` painalluksen tunnistamiseksi (`WasPressedThisFrame` laukeaa nykyisessä CCK:n moduulissa myös painikkeen vapautuessa) |
| VRC:n syötetapahtumat (`OnInputJump`, `OnInputMoveHorizontal`, ...) | Lue `CVRInput.Movement`, `CVRInput.Look`, `CVRInput.InteractRight` ja muut arvot metodissa `Update` |
| Syötteen asettaminen kentän `UdonInputEventArgs.floatValue` kautta | Kirjoita arvo metodilla `CVRInput.SetMovement(...)`. Vaikuttaa vain maailmaskripteissä. |

Sivulla [CVR:n syötteet](api/cvr-input.md) kerrotaan, milloin syötearvot päivittyvät ja mitkä skriptit saavat kirjoittaa niitä.

## Tallennus [#storage]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Maailman pysyvä tallennus | Ei sisäänrakennettua tallennusta. URL/VRCString ja ulkoiset palvelut kiertotapana. | `WasmScripting.FileStorage`: vain maailmaskripteissä pelaajan luvalla ja pelaajan valitseman tallennuskiintiön rajoissa |
| Pelaajakohtainen pysyvä tallennus | Ei sisäänrakennettua tallennusta | Sisältyy edellä mainittuun toteutukseen. Tiedostot sijaitsevat kunkin pelaajan omalla tietokoneella, joten tallennukset ovat aina pelaajakohtaisia. |
| Istunnon aikainen tila | `[UdonSynced]`-kentät | Tavalliset kentät, joista kullakin peliasiakkaalla on oma kopionsa, sekä `Networking.SendMessage` niiden jakamiseen |

CVR:n tiedostotallennus helpottaa huomattavasti pysyvää tallennusta yksittäisessä maailmassa. Katso [Tiedostotallennus](file-storage.md) sekä esimerkit [Joutopeli](examples/world/idle.md) ja [Roolipeli](examples/world/rpg.md).

## HTTP ja ulkoinen tiedonsiirto [#http--external-io]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Verkkopyynnöt | `VRCImageDownloader` / `VRCStringDownloader`, rajoitettu toiminnallisuus ja rajatut verkkotunnukset | Nykyisessä pelibuildissa ei ole skripteille HTTP-rajapintaa. Maailman käyttöoikeudet `HttpApiAllowed` ja `HttpAllowedDomains` ovat olemassa, mutta ne ainoastaan tallennetaan. Katso [Maailman käyttöoikeudet](world-permissions.md). |
| Tekstuurien lataaminen URL-osoitteesta | `VRCImageDownloader.DownloadImage` | Ei vielä mahdollista. Pakkaa tekstuurit maailman mukaan. |
| Suorat verkkopistokkeet | Ei mahdollista | Ei mahdollista |

## Kielen ominaisuudet [#language-features]

| Ominaisuus | UdonSharp | CVR WASM |
| --- | --- | --- |
| Geneeriset tyypit ja metodit (`List<T>`, `Dictionary<K,V>`) | Osittain tuettu, vain valmiit tyypit ja metodit | Täysin tuettu (NativeAOT:n kautta) |
| LINQ | Ei tuettu | Täysin tuettu |
| `try` / `catch` / `finally` | Rajoitettu tai poissa käytöstä | Täysin tuettu. Sieppaa `Exception` ja lue `e.GetBaseException()`, koska pelin virheet ja virheenkorjausbuildit muuttavat poikkeuksen tyyppiä (katso [Skriptin poikkeukset](errors-and-debugging.md#exceptions-in-your-script)). |
| `async` / `await` | Ei tuettu | Kääntyy, mutta kaikki suoritus tapahtuu yhdessä säikeessä, joten rinnakkaista suoritusta ei synny. |
| Omat luokat (muut kuin käyttäytymiskomponentit) | Attribuutilla `[System.Serializable]` tiettyjen sääntöjen mukaisesti | Lisää luokkaan tai tietuerakenteeseen `[System.Serializable]` ja `partial`. Jokaisen kentän on oltava serialisoitavissa, tai koko tyyppi ohitetaan (katso [Serialisointi](serialization.md#your-own-classes-and-structs)). Myös luokan `[WasmSerialized]`-attribuutilla koonti onnistuu, mutta Unity ei silloin näytä eikä tallenna kenttää. |
| Rajapinnat | Ei tuettu | Tuettu |
| Periytyminen | Vain suoraan `UdonSharpBehaviour`-luokasta (ei abstrakteja välikantaluokkia) | Vapaasti määriteltävä periytymisketju, myös abstraktit välikantaluokat |
| `struct` | Osittain tuettu | Täysin tuettu, myös readonly- ja record-tietuerakenteet |
| Delegaatit / `Action` / `Func` | Ei tuettu | Tuettu |
| Unsafe / osoittimet | Ei tuettu | Sallittu. Osoittimet osoittavat skriptin omaan muistiin. |
| Reflektio | Emuloitu vain kutsuille `GetProgramVariable` / `SendCustomEvent` | Oletuksena poissa käytöstä. Ota käyttöön `enableReflection` komponentissa `CCKWasmProjectDescriptor`. |
| `Span<T>` / `ReadOnlySpan<T>` | Ei tuettu | Täysin tuettu. Verkkoviestit ja tiedoston sisältö saapuvat span-arvoina. |

Jos UdonSharpin rajoitus tulee vastaan, tavallinen C#-toteutus toimii nyrkkisääntönä todennäköisesti WASM:ssa. Päinvastainen tilanne on harvinaisempi.

## Attribuutit [#attributes]

| UdonSharpin attribuutti | Vastine CVR WASM:ssa |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | Ei vastinetta. Toteuta synkronointi verkkoviesteillä. |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | Ei sovellu |
| `[FieldChangeCallback("PropertyName")]` | Kapseloi kenttä ominaisuudeksi, jonka kirjoitusmetodi toteuttaa tarvittavat sivuvaikutukset. |
| `[RecursiveMethod]` | Ei tarvita, koska WASM tukee tavallista rekursiota |
| `[SerializeField]` | Toimii samoin kuin Unityssä. Yksityinen kenttä näkyy Inspectorissa, ja sen arvo välittyy skriptiin. |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | Tuettuja, mutta attribuutit poistetaan WASM-moduulista, ellei projektin esikääntäjän määrittelyihin lisätä tunnistetta `UNITY_EDITOR_ATTRIBUTES`. Katso [Käytettävissä olevat attribuutit](api/available-attributes.md). |
| `[ExternallyVisible]` | Pakollinen metodeissa, joita peli kutsuu nimeltä, eli UnityEventin pysyvien kuuntelijoiden (Button.onClick ja vastaavat) ja `CVRInteractable`-komponentin Method Call -toimintojen kohteissa. Metodin on oltava julkinen ja otettava enintään yksi `int`-, `float`-, `string`-, `bool`- tai `Object`-tyyppinen argumentti. Ilman attribuuttia kutsu jää vaikutuksettomaksi ilman virheilmoitusta. Animaatiotapahtuma ei voi kutsua skriptiä suoraan, koska peli poistaa kaikki animaatiotapahtumat lukuun ottamatta muutamia sisäänrakennettuja tapahtumia. Anna tapahtumalle nimeksi `CustomTrigger`, lisää Animator-komponentin objektiin `CVRInteractable` ja määritä sille On Custom Trigger -toiminto, joka suorittaa Method Call -kutsun. Elinkaaritapahtumien (`Start`, `Update`, ...) ja pelitapahtumien (`OnPlayerJoined`, `OnPlayerLeft`, ...) käsittelijät löytyvät nimen perusteella, eikä attribuuttia tarvita. Katso [Skriptien kutsuminen Unity-tapahtumista](unity-events-rewiring.md#externallyvisible-is-required). |

## Yleisiä sovitusmalleja [#common-porting-patterns]

### Manuaalisesti synkronoitava laskuri [#manual-sync-counter]

Udon:

```csharp
[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class Counter : UdonSharpBehaviour
{
    [UdonSynced] public int count;
    public override void OnDeserialization() => display.text = $"{count}";
    public void Bump()
    {
        if (!Networking.IsOwner(gameObject))
            Networking.SetOwner(Networking.LocalPlayer, gameObject);
        count++;
        RequestSerialization();
    }
}
```

CVR (tilasta vastaa yksi pelaaja, jolla on pienin verkkotunniste):

```csharp
using System;
using CVR;
using TMPro;
using WasmScripting;

// World script. Any player can call Bump; the authority applies it and sends the count to everyone.
public partial class Counter : WasmBehaviour
{
    public TMP_Text display;
    private int count;
    private const byte MsgCount = 1, MsgBump = 2;

    void Start() { Networking.OnReceiveMessage += OnNet; Refresh(); }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void Bump()
    {
        if (IsAuthority()) { count++; Broadcast(); return; }
        Player authority = GetAuthority();
        if (authority == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgBump);
        Networking.SendMessage(w, new short[] { authority.GetNetworkId() }, SendType.Reliable);
    }

    // Catch newcomers up, and let the next authority resend when the current one leaves.
    public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
    public void OnPlayerLeft(Player player) { if (IsAuthority(player)) Broadcast(); }

    void OnNet(Player sender, Span<byte> msg)
    {
        var r = new BufferReader(msg);
        if (r.Remaining < 1) return;
        r.Read(out byte tag);
        if (tag == MsgBump && r.Remaining == 0 && IsAuthority()) { count++; Broadcast(); }
        else if (tag == MsgCount && r.Remaining == 4 && sender == GetAuthority()) { r.Read(out count); Refresh(); }
    }

    void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MsgCount);
        w.Write(count);
        Networking.SendMessage(w, null, SendType.Reliable);
        Refresh();
    }

    void Refresh() { if (display != null) display.text = $"{count}"; }

    // The lowest network id authority, as on the Networking page.
    static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
            if (p != null && p != ignore && (best == null || p.GetNetworkId() < best.GetNetworkId())) best = p;
        return best;
    }

    static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore), me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }
}
```

[Verkossa synkronoitavan laskurin esimerkki](examples/06-networked-counter.md) käy vastuunjakomallin läpi vaihe vaiheelta.

### Tulostaulun pelaajaluettelo [#player-list-scoreboard]

Udon:

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

CVR:

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

`Player.GetAllPlayers()` toimii maailmoissa, propeissa ja avatareissa. Jos skripti ylläpitää pelaajaluetteloa, päivitä luettelo pelitapahtumien `OnPlayerJoined` / `OnPlayerLeft` perusteella toistuvan kyselyn sijaan.

### Asemat ja istuimet [#station--chair]

Udonissa on sisäänrakennettuja asemia (`VRCStation`), joille ei ole vastinetta CVR:ssä. Käytä CVR:n tuoli- ja istuinkomponentteja (CCK:n `CVRSeat`) ja kytke ne UnityEvent-tapahtumien kautta `WasmBehaviour`-komponenttiin. Istuinkomponentti hallitsee istumista, ja WASM-skripti vain kuuntelee UnityEvent-tapahtumaa.

## Sovittamista vaativat ominaisuudet [#things-that-dont-port-cleanly]

| Udonin ominaisuus | Tilanne CVR:ssä |
| --- | --- |
| Udonin synkronoinnin pehmennys | `[UdonSynced(UdonSyncMode.Linear)]` ja `Smooth` interpoloivat synkronoituja liukulukuja. CVR:ssä ei ole vastinetta, joten toteuta interpolointi paikallisen ajan ja vastaanotetun tilan perusteella. |
| VRChatin vuorovaikutuskerros (`OnInteract`, `OnPickup`, `OnPickupUseDown`) | CVR käyttää CCK:n `CVRPointer`- ja `CVRInteractable`-komponentteja, jotka kytketään pysyvillä UnityEvent-kutsuilla. |
| Asemat | CVR:ssä ei ole sisäänrakennettua vastinetta. Käytä CCK:n istuinkomponentteja. |
| VRChatin Quest-yhteensopivuus | WASM-skriptit toimitetaan samanlaisina kaikille alustoille ilman alustakohtaisia versioita. |
| Lataaminen URL-osoitteesta | CVR:ssä on vasta HTTP:tä koskevat maailman käyttöoikeusliput. Skriptien HTTP-rajapinta puuttuu vielä. Pakkaa ladattava sisältö toistaiseksi maailman mukaan. |
| `OnPlayerHeldItemPickupDrop` | Ei vastinetta. |

## CVR:n ominaisuudet, jotka puuttuvat Udonista [#things-cvr-has-that-udon-doesnt]

| Ominaisuus | Hyöty |
| --- | --- |
| `FileStorage` | Maailmakohtainen pysyvä tallennus. |
| Laaja C#-tuki | Geneeriset tyypit ja metodit, LINQ, asynkroninen suoritus ja täysi try/catch-poikkeuskäsittely. |
| Tarkasti ajoitetut tapahtumat | `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate` suoritetaan kaikkien Unityn ja CVR:n järjestelmien jälkeen. |
| `BufferWriter` / `BufferReader` | Verkkoviestien pakkaaminen tiiviiseen binäärimuotoon. |
| `WorldPermissions`-rajapinta | Ominaisuudet, jotka pelaaja hyväksyy maailmakohtaisesti: todelliset käyttäjätunnisteet, tiedostotallennus ja sen tallennuskiintiö. |
| `CVRInput` kirjoitusoikeudella (vain maailmaskripteissä) | Paikallisen pelaajan syötteiden ohjelmallinen ohjaus. |
| Yksi skriptimoduuli sisältöä kohti (komponenttikohtaisen moduulin sijaan) | Maailman käyttäytymiskomponentit jakavat tilan suoraan ilman erillistä ohjelmaa kutakin komponenttia kohti. |
| Inspector-arvot sisällytetään koonnissa | Inspectorissa määritetyt kenttien arvot välittyvät skriptiin ilman reflektiota. |

## Automaattisen sovituksen rajat [#is-a-translation-layer-feasible]

Suoraan UdonSharpista WASM:ksi koodia muuntava työkalu ei ole käytännöllinen, sillä ajoympäristöt eroavat toisistaan perustavalla tavalla. Udonin GameObject-kohtaiselle omistajuudelle ei ole suoraa vastinetta WASM:ssa. Sopiva toteutus riippuu siitä, vastaako tilasta yksi pelaaja (pienin verkkotunniste), propin maailmaan tuonut pelaaja vai vertaisverkossa useampi pelaaja yhdessä. Jokainen `[UdonSynced]`-kenttä edellyttää suunnitteluvalintoja, joita muunnin ei voi päätellä. On ratkaistava, kuinka usein viestejä lähetetään kaikille, lähetetäänkö vain muutokset vai koko tilannekuva ja miten myöhemmin liittyvät pelaajat huomioidaan. Udon ei myöskään tue geneerisiä tyyppejä ja metodeja, LINQiä eikä try/catch-poikkeuskäsittelyä, joten Udon-koodi ei käytä näitä ominaisuuksia. Muunnos vastakkaiseen suuntaan voi näin rikkoa skriptin toiminnan.

Sovita skriptit käsin tämän sivun ja siihen liittyvien esimerkkien avulla. [Esimerkeissä](/wasm/examples/) esitellään Udonista tuttuja toteutuksia, kuten napsautuslaskuri, vuoropeli, verkossa synkronoitava tila ja tiedostotallennus. [Skriptien tarkistin](validator.mdx) tunnistaa yleisimmät UdonSharpista sovitettaessa syntyvät virheet, kuten ominaisuuden käytön (ominaisuutta `player.displayName` käytetään metodin `player.GetUsername()` sijaan), omistajuuskutsut ja tyypit, joille ei ole sidontaa.

## Aiheesta lisää [#related]

Sivulla [Arkkitehtuuri](architecture.md) kuvataan WASM-ajoympäristön rakenne ja sivulla [Käyttöoikeudet](permissions.md) kerrotaan, mitä rajapinnan kutsuja ja objekteja maailmojen, propien ja avatarien skriptit voivat käyttää. Sivulla [Tapahtumat](events.md) on koko tapahtumaluettelo allekirjoituksineen, ja sivulla [Verkkoliikenne](networking.md) kuvataan viestien lähettäminen ja vastaanottaminen. [Esimerkeissä](/wasm/examples/) on valmiita, kokeiltavia toteutuksia tavallisille pelimekaniikoille, ja sivulla [Puuttuvat rajapinnat](api/not-exposed.md) luetellaan, mitä CVR:n hiekkalaatikko estää.
