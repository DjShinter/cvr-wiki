---
title: UdonSharpin vastineet CVR:n WASM-skriptauksessa
description: "VRChat-skriptien sovitusopas, joka kokoaa UdonSharpin kantaluokkien, tapahtumien, verkkoliikenteen, omistajuuden ja syötteiden vastineet CVR:n WASM-skriptauksessa."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "73453739e0e9"
---

VRChatissa karttuneesta UdonSharp-osaamisesta on pitkälti hyötyä myös ChilloutVR:ssä. UdonSharp kääntää rajatun osan C#-kielestä VRChatin Udon-tavukoodiksi, kun taas CVR:n WASM-skriptauksessa NativeAOT kääntää laajemman osan C#-kielestä WebAssembly-koodiksi, jonka Wasmtime suorittaa. Kummassakin skripti periytyy käyttäytymiskomponentin kantaluokasta, ja käytettävissä ovat `Player`-tyyppinen rajapinta, pelaaja-, prop- ja maailmatapahtumat sekä verkkoviestit.

Merkittävimmät erot koskevat tilan synkronointia ja kielen ominaisuuksia. Udon huolehtii kenttien synkronoinnista, kun taas WASM-skriptin on välitettävä kaikki jaettu tila verkkoviesteillä. WASM tukee geneerisiä tyyppejä ja metodeja, LINQiä, periytymistä, try/catch-poikkeuskäsittelyä ja binääriserialisointia, jotka Udonista puuttuvat. Sivun taulukot auttavat sovittamaan skriptin osa kerrallaan.

Vertailun pohjana ovat UdonSharp (https://github.com/vrchat-community/UdonSharp) sekä CVR:n osalta CCK Wasm -paketin mukana toimitettavat `CVR`- ja `WasmScripting`-tynkäluokat (`Assembly-CSharp.dll`).

## Arkkitehtuurin yleiskuva [#high-level-architecture]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Kantaluokka | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (edellyttää määrettä `partial`) |
| Ajoympäristö | Udonin oma pinopohjainen virtuaalikone | Wasmtime 34, jossa suoritus voidaan katkaista epookkikeskeytyksellä |
| Tuetut kielen ominaisuudet | C#:n osajoukko. Geneeriset tyypit ja metodit, LINQ ja try/catch puuttuvat. Delegaatteja ei yleensä voi käyttää. | Täysi C# NativeAOT:n kautta (geneeriset tyypit ja metodit, LINQ, try/catch, asynkroninen suoritus yhdessä säikeessä) |
| Käännöstulos | Udon-kokoonpano, joka tallennetaan `UdonSharpProgramAsset`-resurssiin (`.asset`) | `Assets/WasmModule.wasm` |
| Skriptien määrä objektia kohti | Yksi `UdonSharpBehaviour` komponenttia kohti | Yksi virtuaalikone sisältöjuurta kohti (avatar, esine tai maailma). Useat käyttäytymiskomponentit jakavat saman virtuaalikoneen. |
| Reflektio | Jäljitellään kääntäjän luomilla tyngillä | Oletusarvoisesti pois käytöstä (`<IlcDisableReflection>true</IlcDisableReflection>`). Voit ottaa käyttöön projektikohtaisesti. |
| Säikeet | Yksi säie | Yksi säie (WASM-säikeet ovat pois käytöstä) |

CVR:n toteutusta käsitellään tarkemmin sivuilla [Arkkitehtuuri](architecture.md), [Ajonaikainen elinkaari](runtime-lifecycle.md) ja [WASM-skriptin kirjoittaminen](authoring.md).

## Skriptien kantaluokat [#base-class-mapping]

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

Lisää `partial`-määre jokaiseen `WasmBehaviour`-aliluokkaan, sillä lähdekoodigeneraattori tuottaa samalle luokalle toisen osan, joka huolehtii serialisoinnista. Katso [WASM-skriptin kirjoittaminen](authoring.md#create-a-behaviour).

## Käsitteiden vastineet [#concepts]

| Käsite | UdonSharp | CVR WASM |
| --- | --- | --- |
| Paikallinen pelaaja | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| Muut pelaajat | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| Pelaajan näyttönimi | `player.displayName` | `player.GetUsername()` |
| Pysyvä käyttäjätunniste | `player.userId` (poistuva ominaisuus julkisessa käytössä, arvo voi vaihtua istuntojen välillä) | `player.GetUserId()` edellyttää maailman käyttöoikeutta `AccessUserIdentity` |
| Verkkotunniste | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| Maailma / skene | `VRC.SDKBase.Utilities.IsValid(...)` | Maailman skriptille skene kuuluu aina käyttöalueeseen "Self". Maailman tietojen lukumetodit löytyvät luokasta `CVR.World`. |
| Onko omistaja? | `Networking.IsOwner(gameObject)` tai `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | GameObject-kohtaista omistajuutta ei ole. Maailmassa jokainen peliasiakas valitsee ohjaavaksi pelaajaksi sen, jolla on pienin verkkotunniste (katso [Ohjausvastuun jakaminen](networking.md#authority-patterns)). `Networking.GetInstanceOwner()` ei palauta oikeaa pelaajaa nykyisessä pelin koontiversiossa. Tarkista esineessä `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` (esineen maailmaan tuonut pelaaja). |
| Omistajuuden siirto | `Networking.SetOwner(player, gameObject)` | Suoraa vastinetta ei ole. Kun ohjausvastuu on pienimmän verkkotunnisteen pelaajalla, vastuu siirtyy itsestään tapahtumassa `OnPlayerLeft`, kun ohjaava pelaaja poistuu. |
| Loki | `Debug.Log(...)` | `Debug.Log(...)` (sidonta on tehty käsin luokassa `WasmScripting.Bindings.Manual.DebugLinks`) |

Pelaajarajapinta on kuvattu kokonaisuudessaan [CVR:n isäntäfunktioiden Player-osiossa](api/cvr-bindings.md#player). Omistajuutta ja käyttöalueita koskevat säännöt on koottu sivulle [Käyttöoikeudet](permissions.md).

## Tapahtumametodit [#event-callbacks]

| UdonSharpin tapahtuma | Vastine CVR WASM:ssa | Huomioita |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | Samat nimet | WASM tarjoaa myös tapahtumat `PostUpdate`, `PostLateUpdate` ja `PostFixedUpdate`, jotka ajetaan Unityn ja CVR:n järjestelmien jälkeen (katso [Suoritusjärjestys](events.md#execution-order)). |
| `OnEnable`, `OnDisable`, `OnDestroy` | Samat nimet | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | Parametrin tyyppi on eri. |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | Huomaa pääte `-ed`. |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | CVR välittää vain yhden argumentin, josta ei käy ilmi, mikä laukaisin aktivoitui. Jos haluat käsitellä tapahtuman laukaisinkohtaisesti, käytä Unityn metodia `OnTriggerEnter(Collider)` (katso [Pelaajatapahtumat](events.md#player-events)). |
| `OnTriggerEnter(Collider)` | Sama | Unityn fysiikkatapahtuma toimii samalla tavalla. |
| `OnCollisionEnter(Collision)` | Sama | |
| `OnPickup`, `OnDrop` (VRCPickup) | Ei suoraa vastinetta | CVR:ssä vuorovaikutus kytketään komponenttien `CVRPointer` / `CVRInteractable` ja pysyvien UnityEvent-kutsujen avulla. |
| `OnPreSerialization`, `OnDeserialization` | Ei vastinetta | Udon synkronoi tilan automaattisesti. CVR:ssä lähetät ja vastaanotat viestit itse kutsulla `Networking.SendMessage` ja tapahtumalla `OnReceiveMessage`. |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | `OnInstanceOwnerChange(CVR.Player)` on olemassa, mutta `Networking.GetInstanceOwner()` ei palauta oikeaa pelaajaa nykyisessä pelin koontiversiossa. Anna ohjausvastuu pienimmän verkkotunnisteen pelaajalle ja siirrä vastuu tapahtumassa `OnPlayerLeft`. |
| `OnInputJump(bool, UdonInputEventArgs)` | `CVRInput`: lue `CVRInput.GetButtonDown(CVRButton.Jump)` metodissa `Update` tai tilaa `OnInputReady`-tapahtuma. |
| `OnAvatarEyeHeightChanged` | Ei suoraa vastinetta | Lue `LocalPlayer.PlayerObject.GetCurrentHeight()` ja vertaa arvoa itse aiempaan arvoon. |
| `OnStationEntered(VRCPlayerApi)` | Ei suoraa vastinetta | Käytä CVR:n tuoli- ja istuinkomponentteja. Sisäänrakennettua asemarajapintaa ei ole. |
| `VRCPlayerApi.IsUserInVR()` | Ei suoraa sidontaa. Voit käyttää `LocalPlayer.GetPlaySpaceOffset()`-kutsua suuntaa antavaan tunnistukseen, koska `PlayerSetup.GetPlayerPlaySpaceOffset` palauttaa arvon `Vector3.zero`, kun `isUsingVr == false`. Arvo on siis työpöytätilassa aina nolla, ja VR-käyttäjällä se poikkeaa nollasta, kun käyttäjä liikkuu pelialueellaan. Jos VR-käyttäjä on liikkumatta tarkalleen seuranta-alueen keskipisteessä, arvo on myös nolla. |

CVR:n koko tapahtumaluettelo on sivulla [Tapahtumat](events.md).

## Verkkoliikenne [#networking]

UdonSharp ja CVR:n WASM-skriptaus eroavat eniten siinä, miten ne käsittelevät verkkoliikennettä.

### Tilan synkronointi Udonissa [#networked-state-udons-approach]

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

Udon määrittää viestien tavumuodon ja serialisoinnin ajankohdan sekä välittää tilan myös myöhemmin liittyville pelaajille. CVR:ssä nämä tehtävät kuuluvat skriptille.

### Tilan synkronointi CVR:ssä [#networked-state-cvrs-approach]

```csharp
// CVR WASM — explicit messaging
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Counter : WasmBehaviour
{
    [WasmSerialized] private int count;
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

Määritä viestintäprotokolla, valitse SendType-arvo ja tarkista, että viesti tulee jaetusta tilasta vastaavalta pelaajalta. CVR:n kehittäjät pitävät tätä etuna, koska kaistan käyttö on ennakoitavissa ja skripti määrää, mitä verkossa tapahtuu. Toteutus vaatii kuitenkin enemmän toistuvaa koodia. [Verkossa synkronoitavan laskurin esimerkissä](examples/06-networked-counter.md) on kokonainen toteutus, sivulla [BufferReader ja BufferWriter](api/buffer-reader-writer.md) kuvataan viestin sisällön pakkaaminen ja sivulla [Verkkoliikenne](networking.md) käsitellään budjetit ja viestien hylkäysehdot.

### Omistajuusmalli [#ownership-model]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Omistajuuden laajuus | `GameObject`-kohtainen | Sisäänrakennettua mallia ei ole. Skriptisi valitsee yhden ohjaavan pelaajan koko instanssille. |
| Omistajuuden ottaminen | `Networking.SetOwner(player, gameObject)` | Omistajuutta ei voi ottaa. Ohjausvastuu on sillä, jolla on pienin verkkotunniste. |
| Omistajuudesta luopuminen | Automaattisesti yhteyden katketessa | Automaattisesti yhteyden katketessa. Vastuu siirtyy seuraavaksi pienimmän verkkotunnisteen pelaajalle tapahtumassa `OnPlayerLeft`. |
| Tarkistus | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | Oma apumetodi `GetAuthority()` / `IsAuthority()`, joka käyttää metodia `Player.GetAllPlayers()`. |
| Vastuun siirtävä tapahtuma | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`. Jätä poistuva pelaaja valinnan ulkopuolelle. |

CVR:n instanssilla on omistaja, mutta pelin nykyisessä buildissa skriptirajapinnasta ei voi selvittää, kuka se on. `Networking.GetInstanceOwner()` on paikkamerkki, joka ei palauta todellista pelaajaa, ja `OnInstanceOwnerChange` laukeaa vain, kun omistaja vaihtuu. Kumpikaan ei siis sovellu jaetusta tilasta vastaavan pelaajan valintaan. Sivulla [Verkkoliikenne](networking.md#authority-patterns) kuvataan apumetodi, joka valitsee pienimmän verkkotunnisteen pelaajan. Tunnisteet ovat samat kaikissa peliasiakkaissa, mutta `Player.GetAllPlayers()` voi palauttaa pelaajat eri järjestyksessä. Älä jaa rooleja sen perusteella, missä järjestyksessä pelaajat ovat luettelossa.

Propin skriptissä ehto `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` täyttyy sen pelaajan peliasiakkaassa, joka toi propin maailmaan. Nykyinen peliasiakas antaa avatarin skriptille omistajakontekstin `None`. Katso [Käyttöoikeudet](permissions.md).

### Omat tapahtumat peliasiakkaiden välillä [#custom-events-across-clients]

```csharp
// UdonSharp
SendCustomNetworkEvent(NetworkEventTarget.All, "MyEvent");
SendCustomNetworkEvent(NetworkEventTarget.Owner, "MyOwnerOnlyEvent");
```

```csharp
// CVR WASM — wrap the event name yourself
using var w = new BufferWriter(32);
w.Write((byte)MSG_CUSTOM_EVENT);
w.Write("MyEvent");
Networking.SendMessage(w,
    playerIds: null,                                 // null = broadcast to all others
    sendType: SendType.Reliable);
```

Jos viesti on tarkoitettu vain tilasta vastaavalle pelaajalle, hae pelaaja omalla apumetodilla `GetAuthority()` ja anna `new short[] { owner.GetNetworkId() }` parametrin `playerIds` arvoksi.

## Syötteet [#input]

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (toimii U#:ssa, vaikka VRC rajoittaa käyttöä) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)` / `.WasPressedThisFrame(...)` |
| VRC:n syötetapahtumat (`OnInputJump`, `OnInputMoveHorizontal`, ...) | Lue esimerkiksi `CVRInput.Movement`, `CVRInput.Look` ja `CVRInput.InteractRight` metodissa `Update`. |
| Syötteen asettaminen kentän `UdonInputEventArgs.floatValue` kautta | Kirjoita metodilla `CVRInput.SetMovement(...)`. Tämä vaikuttaa vain maailman skriptistä kutsuttuna. |

Sivulla [CVR:n syötteet](api/cvr-input.md) kuvataan, miten kaksoispuskuroitu muistimalli toimii ja mitkä skriptit voivat asettaa syötteitä.

## Tallennus [#storage]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Maailman pysyvä tallennus | Sisäänrakennettua tallennusta ei ole. Voit kiertää rajoituksen käyttämällä URL- tai VRCString-arvoja ulkoisen palvelun kautta. | `WasmScripting.FileStorage` toimii vain maailmoissa. Jokaisella maailmalla on oma tallennuskiintiö, ja tiedostot salataan levyllä. |
| Pelaajakohtainen pysyvä tallennus | Sisäänrakennettua tallennusta ei ole. | Sama kuin edellä. Jaa tallennustiedoston tiedot pelaajittain metodin `Player.GetUserId()` palauttaman tunnisteen perusteella. |
| Istunnonaikainen tila | `[UdonSynced]`-kentät | Attribuutti `[WasmSerialized]` yksityisille kentille ja `Networking.SendMessage` peliasiakkaiden väliseen synkronointiin. |

CVR:n tiedostotallennuksen etuna on, että saman maailman tiedot voi säilyttää istuntojen välillä. Pysyvää tallennusta käsitellään sivulla [Tiedostotallennus](file-storage.md) sekä [joutopelin](examples/world/idle.md) ja [roolipelin](examples/world/rpg.md) esimerkeissä.

## HTTP ja ulkoinen tiedonsiirto [#http--external-io]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Verkkopyynnöt | `VRCImageDownloader` / `VRCStringDownloader`. Toimintoja on rajattu, ja pyynnöt sallitaan vain tietyille verkkotunnuksille. | Tässä koontiversiossa ei ole HTTP-isäntäfunktioita. Maailman käyttöoikeudet `HttpApiAllowed` ja `HttpAllowedDomains` tallennetaan jo. Katso [Maailman käyttöoikeudet](world-permissions.md). |
| Tekstuurien lataaminen URL-osoitteesta | `VRCImageDownloader.DownloadImage` | Ei vielä mahdollista. Sisällytä tekstuurit maailmaan. |
| Raakavastakkeet | Ei mahdollista | Ei mahdollista |

## Kielen ominaisuudet [#language-features]

| Ominaisuus | UdonSharp | CVR WASM |
| --- | --- | --- |
| Geneeriset tyypit ja metodit (`List<T>`, `Dictionary<K,V>`) | Osittainen tuki vain valmiille geneerisille tyypeille ja metodeille. | Täysi tuki NativeAOT:n kautta. |
| LINQ | Ei tuettu | Täysi tuki |
| `try` / `catch` / `finally` | Rajoitettu tai pois käytöstä | Täysi tuki. Poikkeukset välitetään WASM-rajapinnan yli takaisin isännälle. |
| `async` / `await` | Ei tuettu | C# tukee ominaisuutta, mutta ajo tapahtuu yhdessä säikeessä. Jatkot suoritetaan saman kutsun aikana. |
| Omat luokat (muut kuin käyttäytymiskomponentit) | Attribuutilla `[System.Serializable]` määrätyin ehdoin. | Lisää luokkaan attribuutti `[WasmSerialized]`. Kentät serialisoidaan tavallisten sääntöjen mukaan. |
| Rajapinnat | Ei tuettu | Tuettu |
| Periytyminen | Vain suora `UdonSharpBehaviour`-aliluokka, ei abstrakteja väliluokkia. | Vapaamuotoinen periytymisketju, jossa voi olla myös abstrakteja väliluokkia. |
| `struct` | Osittainen tuki | Täysi tuki, myös vain luettaville tietuerakenteille ja record struct -tyypeille. |
| Delegaatit / `Action` / `Func` | Ei tuettu | Tuettu |
| Unsafe-koodi ja osoittimet | Ei tuettu | WASM estää käytön, eikä raakaosoittimia ole käytettävissä. |
| Reflektio | Jäljitelty vain metodeille `GetProgramVariable` / `SendCustomEvent`. | Oletusarvoisesti pois käytöstä (`IlcDisableReflection=true`). Voit ottaa käyttöön projektikohtaisesti. |
| `Span<T>` / `ReadOnlySpan<T>` | Ei tuettu | Täysi tuki. Käytössä eri puolilla hiekkalaatikkoa. |

Jos UdonSharpin rajoitukset estävät tietyn ratkaisun, sen voi todennäköisesti toteuttaa WASM:ssa tavallisella C#:lla. Päinvastainen tilanne on harvinaisempi.

## Attribuutit [#attributes]

| UdonSharpin attribuutti | Vastine CVR WASM:ssa |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | Ei vastinetta. Lähetä verkkoviestit itse. |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | Ei sovellu |
| `[FieldChangeCallback("PropertyName")]` | Tee vastaava toiminto itse. Kääri kenttä ominaisuuteen ja toteuta sivuvaikutukset sen kirjoitusmetodissa. |
| `[RecursiveMethod]` | Tarpeeton, koska WASM tukee tavallista rekursiota. |
| `[SerializeField]` | Toimii samoin kuin Unityssä. |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | Tuettuja. Attribuutit poistetaan WASM-moduulista, ellet lisää projektin esikääntäjän määrittelyihin tunnistetta `UNITY_EDITOR_ATTRIBUTES`. Katso [Käytettävissä olevat attribuutit](api/available-attributes.md). |
| `[ExternallyVisible]` | Pakollinen metodeissa, joita isäntä kutsuu nimeltä. Näitä ovat UnityEventin pysyvät kuuntelijat (Button.onClick ja vastaavat), `CVRInteractable`-kutsut ja animaatiotapahtumat. Ilman attribuuttia kutsu ei tee mitään eikä ilmoita virhettä. Elinkaaritapahtumien (`Start`, `Update`, ...) ja pelitapahtumien (`OnPlayerJoined`, `OnPlayerLeft`, ...) metodit löytyvät luettelotyypin nimien perusteella, joten ne toimivat ilman attribuuttia. Katso [Unity-tapahtumien uudelleenkytkentä](unity-events-rewiring.md#externallyvisible-is-required). |

## Yleisiä sovitusmalleja [#common-porting-patterns]

### Laskurin manuaalinen synkronointi [#manual-sync-counter]

Udon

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

CVR (tilasta vastaa yksi pelaaja, jolla on pienin verkkotunniste)

```csharp
public partial class Counter : WasmBehaviour
{
    [WasmSerialized] private int count;
    public TMPro.TMP_Text display;
    private const byte MSG = 1;

    void Start() { Networking.OnReceiveMessage += OnNet; Refresh(); }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void Bump()
    {
        if (!IsAuthority()) return;   // lowest network id helper from the Networking page
        count++;
        Broadcast();
        Refresh();
    }

    void OnNet(Player sender, System.Span<byte> msg) { /* accept only from GetAuthority(), then apply */ }
    void Broadcast() { /* pack + Networking.SendMessage */ }
    void Refresh()   { display.text = $"{count}"; }
}
```

[Verkossa synkronoitavan laskurin esimerkissä](examples/06-networked-counter.md) on vertailua varten koko CVR-toteutus.

### Tulostaulun pelaajaluettelo [#player-list-scoreboard]

Udon

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

CVR

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

`Player.GetAllPlayers()` toimii maailmoissa, propeissa ja avatareissa. Jos skripti ylläpitää pelaajaluetteloa, päivitä luettelo pelitapahtumien `OnPlayerJoined` ja `OnPlayerLeft` perusteella. Silloin skriptin ei tarvitse hakea luetteloa toistuvasti.

### Asemat ja istuimet [#station--chair]

Udonissa on sisäänrakennettuja asemia (`VRCStation`), joille ei ole suoraa vastinetta CVR:ssä. Käytä CVR:n omia tuoli- ja istuinkomponentteja (CCK:n `CVRSeat`) ja kytke ne Unity-tapahtumien kautta `WasmBehaviour`-komponenttiin. Istuinkomponentti hoitaa istumisen, joten WASM-skriptin tarvitsee vain kuunnella Unity-tapahtumaa.

## Sovittamista vaativat ominaisuudet [#things-that-dont-port-cleanly]

| Udonin ominaisuus | Tilanne CVR:ssä |
| --- | --- |
| Udonin synkronoinnin pehmennys | `[UdonSynced(UdonSyncMode.Linear)]` ja `Smooth` interpoloivat synkronoituja liukulukuja. Tee CVR:ssä interpolointi itse paikallisen ajan ja vastaanotetun tilan perusteella. |
| VRChatin vuorovaikutuskerros (`OnInteract`, `OnPickup`, `OnPickupUseDown`) | CVR käyttää CCK-komponentteja `CVRPointer` / `CVRInteractable`, jotka kytketään pysyvillä UnityEvent-kutsuilla. |
| Asemat | CVR:ssä ei ole sisäänrakennettua vastinetta. Käytä CCK:n istuinkomponentteja. |
| VRChatin Quest-yhteensopivuus | Sama WASM-skripti toimitetaan kaikille alustoille ilman alustakohtaisia versioita. |
| Lataaminen URL-osoitteesta | CVR:ssä on jo HTTP:n maailman käyttöoikeusliput. HTTP-sidonta puuttuu vielä, joten pakkaa ladattava sisältö toistaiseksi maailman mukaan. |
| `OnPlayerHeldItemPickupDrop` | Ei vastinetta. |

## CVR:n ominaisuudet, jotka puuttuvat Udonista [#things-cvr-has-that-udon-doesnt]

| Ominaisuus | Mitä voit tehdä sillä |
| --- | --- |
| `FileStorage` | Tallenna maailman tiedot pysyvästi. |
| Laaja C#-tuki | Käytä geneerisiä tyyppejä ja metodeja, LINQiä, asynkronista suoritusta ja täyttä try/catch-poikkeuskäsittelyä. |
| Tarkasti ajoitetut tapahtumat | `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate` ajetaan kaikkien Unityn ja CVR:n järjestelmien jälkeen. |
| `BufferWriter` / `BufferReader` | Pakkaa verkkoviestit tiiviiseen binäärimuotoon. |
| `WorldPermissions`-rajapinta | Pyydä käyttäjän hyväksyntä tunnistetietojen käyttöön, HTTP-pyyntöihin tai tallennuskiintiöön. |
| `CVRInput` kirjoitusoikeudella (vain maailman skripteissä) | Ohjaa paikallisen pelaajan syötteitä ohjelmallisesti. |
| Yksi virtuaalikone sisältöjuurta kohti | Maailmassa voi olla satoja keskenään toimivia käyttäytymiskomponentteja, jotka jakavat tilan. Jokaiselle komponentille ei tarvitse luoda omaa virtuaalikonetta. |
| Lähdekoodigeneraattoriin perustuva serialisointi | Serialisointi on kevyempää kuin Udonin reflektioon perustuva synkronointi. |

## Automaattisen sovituksen rajat [#is-a-translation-layer-feasible]

UdonSharp-koodin suora muuntaminen WASM-koodiksi ei ole käytännöllistä, koska ajoympäristöt eroavat toisistaan perustavalla tavalla. Udonin GameObject-kohtaiselle omistajuudelle ei ole suoraa vastinetta WASM:ssa. Korvaava toteutus riippuu vastuunjaosta. Tilasta voi vastata pelaaja, jolla on pienin verkkotunniste, tai pelaaja, joka toi propin maailmaan. Vastuun voi myös jakaa vertaisverkossa. Jokaisen `[UdonSynced]`-kentän kohdalla on ratkaistava, kuinka usein viesti lähetetään kaikille, lähetetäänkö vain muutokset vai koko tilannekuva ja miten myöhemmin liittyvät pelaajat otetaan huomioon. Automaattinen muunnin ei voi päätellä näitä valintoja. Koska Udon-koodi ei voi käyttää geneerisiä tyyppejä ja metodeja, LINQiä tai try/catch-poikkeuskäsittelyä, muunnos toiseen suuntaan voi rikkoa näitä ominaisuuksia käyttävän WASM-skriptin.

Sovita skriptit käsin tämän sivun ja siihen liittyvien esimerkkien avulla. [Esimerkeissä](/wasm/examples/) on Udonista tuttuja toteutuksia, kuten napsautuslaskuri, vuoropeli, verkossa synkronoitava tila ja tiedostotallennus. [Skriptien tarkistin](validator.mdx) tunnistaa tavallisimmat sovitusvirheet, kuten ominaisuusviittauksen `player.displayName`, joka on korvattava metodikutsulla `player.GetUsername()`. Tarkistin tunnistaa myös omistajuuskutsut ja tyypit, joille ei ole sidontaa.

## Aiheesta lisää [#related]

Sivulla [Arkkitehtuuri](architecture.md) kuvataan WASM-ajoympäristön rakenne, ja sivulla [Käyttöoikeudet](permissions.md) käsitellään linkittäjien työnjakoa sekä omistajuus- ja käyttöaluetarkistuksia. Sivulla [Tapahtumat](events.md) on koko tapahtumaluettelo metodien allekirjoituksineen, ja sivulla [Verkkoliikenne](networking.md) kuvataan viestien lähetys ja vastaanotto. [Esimerkeissä](/wasm/examples/) on valmiita, kokeiltavia toteutuksia tavallisille pelimekaniikoille. Sivulla [Puuttuvat rajapinnat](api/not-exposed.md) luetellaan, mitä CVR:n hiekkalaatikko estää.
