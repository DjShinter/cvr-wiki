---
title: UdonSharpin vastineet CVR WASM:ssa
description: "Katso, miten sovitat UdonSharpin kantaluokat, tapahtumat, verkkoliikenteen, omistajuuden ja syötteet VRChatista CVR:n WASM-skripteihin."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "73453739e0e9"
---

Jos olet tehnyt sisältöä VRChatiin, voit hyödyntää suurta osaa UdonSharp-osaamisestasi myös CVR:ssä. UdonSharp kääntää C#:n rajatun osajoukon VRChatin Udon-tavukoodiksi. CVR:n WASM-skriptaus tukee laajempaa osaa C#:sta, kääntää sen NativeAOT:lla WebAssemblyksi ja ajaa sen Wasmtimessa. Kummassakin periytät skriptisi käyttäytymiskomponentin kantaluokasta ja saat käyttöösi `Player`-tyyppisen rajapinnan, pelaaja-, esine- ja maailmatapahtumat sekä verkkoviestit.

Udon synkronoi kentät puolestasi. WASM:ssa lähetät jaetun tilan itse verkkoviesteillä. WASM tukee myös geneerisiä tyyppejä ja metodeja, LINQiä, periytymistä, try/catch-poikkeuskäsittelyä ja binääriserialisointia. Nämä ominaisuudet puuttuvat Udonista. Alla olevien taulukoiden avulla voit sovittaa skriptin osa kerrallaan.

Vertailu perustuu UdonSharpiin (https://github.com/vrchat-community/UdonSharp) sekä CCK:n Wasm-paketin mukana tuleviin `CVR`- ja `WasmScripting`-tynkäluokkiin (`Assembly-CSharp.dll`).

## Arkkitehtuurin yleiskuva

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Kantaluokka | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (edellyttää määrettä `partial`) |
| Ajoympäristö | Udonin oma pinopohjainen virtuaalikone | Wasmtime 34, jossa suoritus voidaan katkaista epookkikeskeytyksellä |
| Tuetut kielen ominaisuudet | C#:n osajoukko. Geneeriset tyypit ja metodit, LINQ ja try/catch puuttuvat. Delegaatteja ei yleensä voi käyttää. | Täysi C# NativeAOT:n kautta (geneeriset tyypit ja metodit, LINQ, try/catch, asynkroninen suoritus yhdessä säikeessä) |
| Käännöstulos | Udon-kokoonpano, joka tallennetaan `UdonSharpProgramAsset`-resurssiin (`.asset`) | `Assets/WasmModule.wasm` |
| Skriptien määrä objektia kohti | Yksi `UdonSharpBehaviour` komponenttia kohti | Yksi virtuaalikone sisältöjuurta kohti (avatar, esine tai maailma). Useat käyttäytymiskomponentit jakavat saman virtuaalikoneen. |
| Reflektio | Jäljitellään kääntäjän luomilla tyngillä | Oletusarvoisesti pois käytöstä (`<IlcDisableReflection>true</IlcDisableReflection>`). Voit ottaa käyttöön projektikohtaisesti. |
| Säikeet | Yksi säie | Yksi säie (WASM-säikeet ovat pois käytöstä) |

Sivut [Arkkitehtuuri](architecture.md), [Ajonaikainen elinkaari](runtime-lifecycle.md) ja [WASM-skriptin kirjoittaminen](authoring.md) käsittelevät näitä kohtia tarkemmin CVR:n näkökulmasta.

## Kantaluokan vastine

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

Muista lisätä `partial`. Jokainen `WasmBehaviour`-aliluokka tarvitsee sen, koska lähdekoodigeneraattori luo luokalle toisen osan, joka hoitaa serialisoinnin (katso [WASM-skriptin kirjoittaminen](authoring.md#create-a-behaviour)).

## Käsitteet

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

Koko pelaajarajapinta löytyy [CVR:n isäntäfunktioiden Player-osiosta](api/cvr-bindings.md#player). Omistajuuden ja käyttöalueiden säännöt käydään läpi sivulla [Käyttöoikeudet](permissions.md).

## Tapahtumien takaisinkutsut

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

CVR:n kaikki tapahtumat löydät sivulta [Tapahtumat](events.md).

## Verkkoliikenne

Verkkoliikenteen toteutus eroaa näissä kahdessa eniten.

### Verkon yli synkronoitava tila Udonissa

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

Udon hoitaa tavumuodon, serialisoinnin ajoituksen ja tilan synkronoinnin myöhemmin liittyville pelaajille. CVR:ssä kirjoitat tämän osan itse.

### Verkon yli synkronoitava tila CVR:ssä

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

Suunnittelet itse protokollan, valitset SendType-arvon ja tarkistat, että lähettäjällä on ohjausvastuu. CVR:n kehittäjät pitävät tätä etuna, sillä kaistan käyttö on ennakoitavissa ja kaikki verkkoliikenne on skriptin hallinnassa. Siihen tarvitaan kuitenkin enemmän toistuvaa koodia. [Verkossa synkronoitava laskuri](examples/06-networked-counter.md) sisältää kokonaisen esimerkin. Sivulla [BufferReader ja BufferWriter](api/buffer-reader-writer.md) kerrotaan, miten pakkaat viestin sisällön. Sivulta [Verkkoliikenne](networking.md) löydät budjetit ja ehdot, joilla viestejä pudotetaan.

### Omistajuusmalli

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Omistajuuden laajuus | `GameObject`-kohtainen | Sisäänrakennettua mallia ei ole. Skriptisi valitsee yhden ohjaavan pelaajan koko instanssille. |
| Omistajuuden ottaminen | `Networking.SetOwner(player, gameObject)` | Omistajuutta ei voi ottaa. Ohjausvastuu on sillä, jolla on pienin verkkotunniste. |
| Omistajuudesta luopuminen | Automaattisesti yhteyden katketessa | Automaattisesti yhteyden katketessa. Vastuu siirtyy seuraavaksi pienimmän verkkotunnisteen pelaajalle tapahtumassa `OnPlayerLeft`. |
| Tarkistus | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | Oma apumetodi `GetAuthority()` / `IsAuthority()`, joka käyttää metodia `Player.GetAllPlayers()`. |
| Vastuun siirtävä tapahtuma | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`. Jätä poistuva pelaaja valinnan ulkopuolelle. |

CVR:ssä instanssilla on omistaja. Nykyisen pelin koontiversion skriptirajapinnasta omistajaa ei voi lukea. `Networking.GetInstanceOwner()` on paikkamerkki, joka ei palauta oikeaa pelaajaa, ja `OnInstanceOwnerChange` käynnistyy vain omistajan vaihtuessa. Kumpikaan ei siis sovellu ohjausvastuun määrittämiseen. Sivun [Ohjausvastuun jakaminen](networking.md#authority-patterns) apumetodi valitsee pelaajan, jolla on pienin verkkotunniste. Verkkotunnisteet ovat samat kaikissa peliasiakkaissa, mutta `Player.GetAllPlayers()` voi palauttaa pelaajat eri järjestyksessä. Älä siis jaa rooleja listan järjestyksen perusteella.

Tarkista ehdolla `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, toitko esineen itse maailmaan. Avatarin skriptin omistajakonteksti on nykyisessä peliasiakkaassa `None` (katso [Käyttöoikeudet](permissions.md)).

### Omat tapahtumat peliasiakkaiden välillä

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

Jos haluat lähettää viestin vain ohjaavalle pelaajalle, hae pelaaja omalla `GetAuthority()`-apumetodillasi ja anna `new short[] { owner.GetNetworkId() }` argumenttina `playerIds`.

## Syötteet

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (toimii U#:ssa, vaikka VRC rajoittaa käyttöä) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)` / `.WasPressedThisFrame(...)` |
| VRC:n syötetapahtumat (`OnInputJump`, `OnInputMoveHorizontal`, ...) | Lue esimerkiksi `CVRInput.Movement`, `CVRInput.Look` ja `CVRInput.InteractRight` metodissa `Update`. |
| Syötteen asettaminen kentän `UdonInputEventArgs.floatValue` kautta | Kirjoita metodilla `CVRInput.SetMovement(...)`. Tämä vaikuttaa vain maailman skriptistä kutsuttuna. |

Sivulla [CVR:n syötteet](api/cvr-input.md) kerrotaan, miten kaksoispuskuroitu muistimalli toimii ja mistä skripteistä voit kirjoittaa syötteitä.

## Tallennus

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Maailman pysyvä tallennus | Sisäänrakennettua tallennusta ei ole. Voit kiertää rajoituksen käyttämällä URL- tai VRCString-arvoja ulkoisen palvelun kautta. | `WasmScripting.FileStorage` toimii vain maailmoissa. Jokaisella maailmalla on oma tallennuskiintiö, ja tiedostot salataan levyllä. |
| Pelaajakohtainen pysyvä tallennus | Sisäänrakennettua tallennusta ei ole. | Sama kuin edellä. Jaa tallennustiedoston tiedot pelaajittain metodin `Player.GetUserId()` palauttaman tunnisteen perusteella. |
| Istunnonaikainen tila | `[UdonSynced]`-kentät | Attribuutti `[WasmSerialized]` yksityisille kentille ja `Networking.SendMessage` peliasiakkaiden väliseen synkronointiin. |

CVR:n tallennustilan avulla voit säilyttää yhden maailman tiedot istuntojen välillä. Katso [Tiedostotallennustila](file-storage.md) sekä [joutopelin](examples/world/idle.md) ja [roolipelin](examples/world/rpg.md) esimerkit.

## HTTP ja ulkoinen syöttö ja tulostus

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Verkkopyynnöt | `VRCImageDownloader` / `VRCStringDownloader`. Toimintoja on rajattu, ja pyynnöt sallitaan vain tietyille verkkotunnuksille. | Tässä koontiversiossa ei ole HTTP-isäntäfunktioita. Maailman käyttöoikeudet `HttpApiAllowed` ja `HttpAllowedDomains` tallennetaan jo. Katso [Maailman käyttöoikeudet](world-permissions.md). |
| Tekstuurien lataaminen URL-osoitteesta | `VRCImageDownloader.DownloadImage` | Ei vielä mahdollista. Sisällytä tekstuurit maailmaan. |
| Raakavastakkeet | Ei mahdollista | Ei mahdollista |

## Kielen ominaisuudet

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

Jos UdonSharpin rajoitus estää jonkin ratkaisun, tavallinen C#-toteutus toimii todennäköisesti WASM:ssa. Päinvastainen tilanne on harvinaisempi.

## Attribuutit

| UdonSharpin attribuutti | Vastine CVR WASM:ssa |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | Ei vastinetta. Lähetä verkkoviestit itse. |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | Ei sovellu |
| `[FieldChangeCallback("PropertyName")]` | Tee vastaava toiminto itse. Kääri kenttä ominaisuuteen ja toteuta sivuvaikutukset sen kirjoitusmetodissa. |
| `[RecursiveMethod]` | Tarpeeton, koska WASM tukee tavallista rekursiota. |
| `[SerializeField]` | Toimii samoin kuin Unityssä. |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | Tuettuja. Attribuutit poistetaan WASM-moduulista, ellet lisää projektin esikääntäjän määrittelyihin tunnistetta `UNITY_EDITOR_ATTRIBUTES`. Katso [Käytettävissä olevat attribuutit](api/available-attributes.md). |
| `[ExternallyVisible]` | Pakollinen metodeissa, joita isäntä kutsuu nimeltä. Näitä ovat UnityEventin pysyvät kuuntelijat (Button.onClick ja vastaavat), `CVRInteractable`-kutsut ja animaatiotapahtumat. Ilman attribuuttia kutsu ei tee mitään eikä ilmoita virhettä. Elinkaaritapahtumien (`Start`, `Update`, ...) ja pelitapahtumien (`OnPlayerJoined`, `OnPlayerLeft`, ...) metodit löytyvät luettelotyypin nimien perusteella, joten ne toimivat ilman attribuuttia. Katso [Unity-tapahtumien uudelleenkytkentä](unity-events-rewiring.md#externallyvisible-is-required). |

## Tavallisia sovitustapoja

### Käsin synkronoitava laskuri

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

CVR (yksi ohjaava pelaaja, jolla on pienin verkkotunniste)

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

[Verkossa synkronoitavan laskurin esimerkistä](examples/06-networked-counter.md) näet koko CVR-version vertailua varten.

### Pelaajalista tulostaulua varten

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

`Player.GetAllPlayers()` toimii maailmoissa, esineissä ja avatareissa. Jos pidät pelaajalistaa yllä itse, päivitä se pelitapahtumista `OnPlayerJoined` / `OnPlayerLeft`. Näin sinun ei tarvitse kysellä listaa toistuvasti.

### Asema tai tuoli

Udonissa on sisäänrakennettuja asemia (`VRCStation`). Käytä CVR:ssä CCK:n omia tuoli- ja istuinkomponentteja (`CVRSeat`) ja kytke ne `WasmBehaviour`-komponenttiin UnityEventeillä. Istumisen hoitaa istuinkomponentti. WASM-skriptisi tarvitsee vain kuunnella UnityEventiä.

## Mitkä ominaisuudet vaativat muokkausta

| Udonin ominaisuus | Tilanne CVR:ssä |
| --- | --- |
| Udonin synkronoinnin pehmennys | `[UdonSynced(UdonSyncMode.Linear)]` ja `Smooth` interpoloivat synkronoituja liukulukuja. Tee CVR:ssä interpolointi itse paikallisen ajan ja vastaanotetun tilan perusteella. |
| VRChatin vuorovaikutuskerros (`OnInteract`, `OnPickup`, `OnPickupUseDown`) | CVR käyttää CCK-komponentteja `CVRPointer` / `CVRInteractable`, jotka kytketään pysyvillä UnityEvent-kutsuilla. |
| Asemat | CVR:ssä ei ole sisäänrakennettua vastinetta. Käytä CCK:n istuinkomponentteja. |
| VRChatin Quest-yhteensopivuus | Sama WASM-skripti toimitetaan kaikille alustoille ilman alustakohtaisia versioita. |
| Lataaminen URL-osoitteesta | CVR:ssä on jo HTTP:n maailman käyttöoikeusliput. HTTP-sidonta puuttuu vielä, joten pakkaa ladattava sisältö toistaiseksi maailman mukaan. |
| `OnPlayerHeldItemPickupDrop` | Ei vastinetta. |

## CVR:n ominaisuudet, jotka puuttuvat Udonista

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

## Voiko sovituksen automatisoida?

UdonSharp-koodin suora muunnos WASM-koodiksi ei ole käytännöllinen, koska ajoympäristöt eroavat toisistaan. Udonin GameObject-kohtaiselle omistajuudelle ei ole suoraa WASM-vastinetta. Sopiva ratkaisu riippuu siitä, haluatko antaa ohjausvastuun pienimmän verkkotunnisteen pelaajalle tai esineen maailmaan tuoneelle pelaajalle vai jakaa sen vertaisverkossa. Jokaisen `[UdonSynced]`-kentän kohdalla pitää päättää, kuinka usein viesti lähetetään kaikille, lähetätkö vain muutokset vai koko tilannekuvan ja miten käsittelet myöhemmin liittyvät pelaajat. Näitä valintoja muunnin ei voi päätellä koodista. Udon-koodi ei käytä geneerisiä tyyppejä ja metodeja, LINQiä tai try/catch-poikkeuskäsittelyä, koska Udon ei tue niitä. Muunnos WASM:sta Udoniin voi siis rikkoa näitä ominaisuuksia käyttävän skriptin.

Sovita skriptit käsin tämän sivun ja esimerkkien avulla. [Esimerkeissä](/wasm/examples/) näet Udonista tuttuja toteutuksia, kuten napsautuslaskurin, vuoropelin, verkon yli synkronoitavan tilan ja tiedostotallennuksen. [Skriptien tarkistin](validator.mdx) huomauttaa yleisimmistä virheistä, kun sovitat UdonSharp-koodia. Niitä ovat ominaisuuden käyttäminen (`player.displayName` metodin `player.GetUsername()` sijaan), omistajuuteen liittyvät kutsut ja tyypit, joilta puuttuu sidonta.

## Aiheeseen liittyvää

[Arkkitehtuuri](architecture.md) kuvaa WASM-ajoympäristön rakenteen. Sivulla [Käyttöoikeudet](permissions.md) käsitellään linkittäjien eroja sekä omistajuus- ja käyttöaluetarkistuksia. Sivulta [Tapahtumat](events.md) löydät kaikki tapahtumat allekirjoituksineen. Sivulta [Verkkoliikenne](networking.md) saat ohjeet viestien lähettämiseen ja vastaanottamiseen. [Esimerkeissä](/wasm/examples/) on valmiita, kokeiltavia ratkaisuja tavallisiin pelimekaniikkoihin. Sivulla [Puuttuvat rajapinnat](api/not-exposed.md) luetellaan, mitä CVR:n hiekkalaatikko estää.
