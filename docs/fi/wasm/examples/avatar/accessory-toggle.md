---
title: "Avatarin asusteiden vaihto"
description: "Avatarin asusteita voi vaihtaa pelin nykyisessä buildissa kahdella tavalla. Advanced Settings -kohdan vaihtovalinta toimii ilman skriptiä. Avatariin kiinnitettävän propin skripti vaihtaa asusteita järjestyksessä ja synkronoi valinnan kaikille katsojille."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "50a9e356ae9d"
---

Pelin nykyisessä buildissa avatarin oma skripti ei voi näyttää eikä piilottaa objekteja, joten esimerkissä asusteita vaihdetaan kahdella muulla tavalla. Ilman skriptiä asuste näytetään tai piilotetaan `CVR Avatar` -komponentin Advanced Settings -kohdan vaihtovalinnalla, jonka tilan peli synkronoi.

Skriptitoteutuksessa asusteet ovat avatariin kiinnitettävässä propissa, ja propin maailmaan tuonut pelaaja siirtyy asusteesta seuraavaan juoksupainikkeella. Skripti lähettää valinnan muille toimitustavalla `Reliable`. Kun katsojan peliasiakas lataa oman kopionsa propista vasta myöhemmin, kopio pyytää senhetkisen tilan propin maailmaan tuoneelta pelaajalta.

## Avatarin skriptin rajoitukset [#why-the-script-is-not-on-the-avatar]

Pelin nykyisessä buildissa avatarin omalla skriptillä on kolme rajoitusta, joista yksikin riittää estämään asusteiden vaihdon.

Avatarin juuriobjektille ei määritetä omistajakontekstia, joten jokainen käyttöoikeudet tarkistava jäsen aiheuttaa poikkeuksen `WasmAccessDeniedException`. Koska tarkistus koskee myös jäseniä `GameObject.SetActive`, `Renderer.enabled` ja `transform`, skripti ei voi muuttaa edes avatarin omia lapsiobjekteja.

Koska `WasmUtils.GetOwnerContext()` palauttaa kaikilla peliasiakkailla arvon `None`, skripti ei voi päätellä omistajakontekstista, onko paikallinen pelaaja avatarin käyttäjä vai katsoja. Käyttäjän voi silti tunnistaa vertaamalla kutsun `Avatar.GetCurrentAvatar().GetWearer()` tulosta arvoon `LocalPlayer.PlayerObject`, sillä kumpikaan kutsu ei tarkista käyttöoikeuksia.

Avatarin käyttäjän lähettämät viestit eivät tavoita avatarin muita kopioita, sillä kunkin virtuaalikoneen verkkotunniste muodostetaan sen juuriobjektin nimen perusteella. Katsojien peliasiakkailla avatar on pelaajaobjektin alla, ja objektin nimi perustuu avatarin käyttäjän käyttäjätunnisteeseen. Käyttäjän omalla peliasiakkaalla vastaavan objektin nimi on `_PLAYERLOCAL`, joten käyttäjän kopio saa eri verkkotunnisteen kuin katsojien kopiot.

Muut peliasiakkaat joko hylkäävät tällä verkkotunnisteella lähetetyt viestierät tai ohjaavat ne vastaanottajan oman avatarin skriptille, jos sellainen on. Katsojien kopiot voivat viestiä keskenään, koska niillä on sama verkkotunniste.

Sivulla [Avatarin WASM-esimerkit](index.md#current-state-on-402-preview3-wasm44) luetellaan kaikki avatarin skriptissä toimivat kutsut.

## Advanced Settings -vaihtovalinta ilman skriptiä [#without-a-script-advanced-settings-toggle]

Jos asusteita tarvitsee vain näyttää ja piilottaa, käytä vaihtovalintoja. Ne toimivat asusteiden määrästä riippumatta ilman koodia.

Valitse avatarin juuriobjekti ja avaa `CVR Avatar` -komponentin asetukset. Laajenna **Advanced Settings** -osio, lisää siihen valikkokohta ja valitse sen tyypiksi **Toggle**. Anna nimeksi esimerkiksi `Hat` ja jätä **Default Value** pois käytöstä, jos hatun on tarkoitus olla aluksi piilossa. Lisää hattu **Autogeneration Options** -osion **GameObject Targets** -kenttään. Toista vaiheet jokaiselle asusteelle ja napsauta lopuksi **Create Controller** -painiketta, jotta CCK luo Animator-tasot ja -parametrit.

Pelissä vaihtovalinta näkyy Quick Menu -valikon avatarikohtaisessa Advanced Settings -osiossa. Peli synkronoi parametrin arvon, joten myös myöhemmin liittyvät pelaajat näkevät saman tilan kuin muut katsojat. Jos näkyvissä saa olla vain yksi asuste kerrallaan, valitse tyypiksi **Dropdown** ja lisää valikkoon yksi vaihtoehto kutakin asustetta varten.

## Asusteiden vaihto propin skriptillä [#with-a-script-a-wearable-accessory-prop]

Käytä skriptiä, jos asusteiden on tarkoitus vaihtua esimerkiksi painikkeella, ajastimella tai muiden pelaajien toiminnan perusteella. Propin omistajakonteksti on `Self` sen maailmaan tuoneen pelaajan peliasiakkaalla ja `Other` kaikilla muilla. Propin omien lapsiobjektien tilaa voi muuttaa metodilla `SetActive` kaikilla peliasiakkailla, ja propin kaikilla kopioilla on sama verkkotunniste.

### Propin hierarkia skenessä [#scene-setup-prop-hierarchy]

Luo tyhjä juuriobjekti, lisää siihen `CVR Spawnable` -komponentti ja sijoita asusteet, kuten hatut, lasit ja häntä, juuriobjektin lapsiobjekteiksi. Jätä asusteobjektit pois käytöstä, kun lähetät propin peliin, sillä skripti ottaa käyttöön aktiivista indeksiä vastaavan asusteen.

Lisää juuriobjektiin `CVR Attachment` -komponentti ja valitse **Attachment Type** -kentän arvoksi **Bone**. Valitse **Bone Type** -kentässä **Head** tai muu luu, johon asusteet kuuluvat. Lisää törmäytin ja `CVR Pickup Object` -komponentti, jotta propiin voi tarttua ja sen voi pudottaa luun kohdalle. Lisää lopuksi juuriobjektiin `AccessoryToggle`-komponentti ja täytä `accessories[]`-taulukko.

Tartu propiin, kun se on tuotu maailmaan, ja pidä sitä luun kohdalla, kunnes se kiinnittyy. Kiinnityksen jälkeen prop seuraa avataria kaikilla peliasiakkailla.

### Koodin keskeiset osat [#code-highlights]

```csharp
void Update()
{
    if (!_isSpawner) return;
    // Detect the press from this frame and the last, see the note below.
    bool down = CVRInput.GetButtonDown(CVRButton.Sprint);
    if (down && !_wasDown) Cycle();
    _wasDown = down;
}

private void HandleMessage(Player sender, Span<byte> message)
{
    if (message.Length < 1 || sender == null) return;
    var r = new BufferReader(message);
    r.Read(out byte tag);
    if (tag == MSG_REQUEST)
    {
        if (_isSpawner) SendIndex(activeIndex, new short[] { sender.GetNetworkId() });
        return;
    }
    if (tag != MSG_SET_INDEX) return;
    Player spawner = GetSpawner();
    if (spawner == null || sender != spawner) return;
    r.Read(out int idx);
    Apply(idx);
}
```

### Painalluksen tunnistaminen painikkeen tilasta [#why-the-press-is-detected-by-hand]

Nykyisessä CCK-moduulissa `WasPressedThisFrame` ja `WasReleasedThisFrame` palauttavat kumpikin arvon tosi aina, kun painiketta painetaan tai se vapautetaan. Kumpaa tahansa metodia käytettäessä asuste vaihtuisi siis kahdesti yhdellä painalluksella. Skripti säilyttää kentässä `_wasDown` tiedon siitä, oliko painike edellisessä ruudussa alhaalla, ja vaihtaa asustetta vain siinä ruudussa, jossa painike painuu alas. Tarkempi kuvaus syötteiden apumetodeista on kohdassa [Apumetodien toiminta moduulin versiossa 0.0.86](/wasm/api/cvr-input/#caveats-in-module-0086).

### Syötteen rajaus omistajakontekstin perusteella [#why-only-the-spawner-reads-input]

Koska `CVRInput` välittää kussakin virtuaalikoneessa paikallisen pelaajan syötteen, katsojan peliasiakkaalla havaittu juoksupainikkeen painallus on katsojan oma. `Update` päättyy heti, ellei omistajakonteksti ole `Self`. Tämä arvo on käytössä vain propin maailmaan tuoneen pelaajan peliasiakkaalla, joten asusteita voi vaihtaa vain kyseinen pelaaja.

### Viestin lähettäjän tarkistus [#why-verify-the-sender]

Vaikka mikä tahansa peliasiakas voi lähettää viestin `MSG_SET_INDEX`, kukin skriptikopio hyväksyy sen vain kutsun `Prop.GetCurrentProp().GetSpawner()` palauttamalta pelaajalta. Näin muut pelaajat eivät voi vaihtaa asusteita.

### Tilan synkronointi myöhemmin liittyville pelaajille [#why-viewers-ask-for-the-state]

Myöhemmin liittyvä katsoja jää ilman viimeisintä päivitystä, koska prop latautuu hänen peliasiakkaallaan vasta sen jälkeen, kun päivitys on lähetetty kaikille. Katsojan skriptikopio lähettää siksi `Start`-metodissa viestin `MSG_REQUEST` propin maailmaan tuoneelle pelaajalle, joka vastaa vain pyynnön lähettäneelle katsojalle. Pyyntö saapuu katsojan omasta virtuaalikoneesta vasta, kun virtuaalikone pystyy vastaanottamaan vastauksen, joten vastaajan ei tarvitse arvioida sopivaa lähetyshetkeä.

## Toteutusohjeet ja tavalliset virheet [#tips-and-common-mistakes]

Lue omistajakonteksti kerran `Start`-metodissa ja käytä sen arvoa syötteen käsittelyn ehtona. Lähetä viestit toimitustavalla `Reliable`, sillä väliin jääneen asustepäivityksen huomaa helposti ja sen lähettäminen uudelleen kuormittaa verkkoa vain vähän. Tarkista jokaisen `MSG_SET_INDEX`-viestin lähettäjä ja rajaa indeksin arvo sallitulle välille ennen käyttöä.

Kentän `activeIndex` attribuutti `[WasmSerialized]` välittää Inspectorissa valitun aloitusasusteen indeksin ajoympäristöön. Metodilla `Cycle` on attribuutti `[ExternallyVisible]`, joten sitä voi kutsua myös propin `CVR Interactable` -komponentista tai propin käyttöliittymän painikkeesta. Kutsu vaikuttaa vain propin maailmaan tuoneen pelaajan peliasiakkaalla.

Pidä skripti propissa. Jos skripti liitetään avatarin juuriobjektiin, `SetActive` aiheuttaa pelin nykyisessä buildissa poikkeuksen, omistajuustarkistuksen ehto ei koskaan täyty ja avatarin käyttäjän viestit hylätään. Käyttöaluetarkistus estää myös propin ulkopuolisten objektien tilan vaihtamisen.

Lähetä viestejä harvoin. Esimerkin skripti lähettää viestejä vain metodissa `Cycle` ja vastatessaan pyyntöön, joten viestiä ei lähetetä jokaisella `Update`-kutsulla. Vältä `Debug.Log`-kutsuja usein suoritettavassa koodissa, sillä jokainen lokimerkintä vaatii isäntäkutsun.

## Tarkistin [#validator]

Liitä skripti [tarkistimeen](../../validator.mdx) ja valitse kontekstiksi **Prop**, sillä skripti ei tarvitse mitään vain maailmoissa käytettävissä olevaa toimintoa. Kun kontekstiksi valitaan **Avatar**, tarkistin ilmoittaa, että `GameObject.SetActive` aiheuttaa poikkeuksen. Tämän vuoksi skripti liitetään propiin.

## Esimerkin laajennukset [#extending-it]

Jos käyttöön tarvitaan nimettyjä asukokonaisuuksia, korvaa `int activeIndex` asukokonaisuuden numerolla, joka vastaa tiettyä lapsiobjektien ryhmää. Eleohjausta varten lue arvot `CVRInput.GripLeft` ja `CVRInput.GripRight` ja kutsu metodia `Cycle`, kun haluttu yhdistelmä tunnistetaan. Jos asusteille tarvitaan omat äänet, käytä lapsiobjektin `AudioSource`-komponenttia ja toista asusteen ääni kerran metodissa `Apply`.

## Koko lähdekoodi [#full-source]

```csharp
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class AccessoryToggle : WasmBehaviour
{
    public GameObject[] accessories;

    [WasmSerialized] private int activeIndex = -1;

    private const byte MSG_SET_INDEX = 1;
    private const byte MSG_REQUEST = 2;

    private bool _isSpawner;
    private bool _wasDown;

    void Start()
    {
        // Self on the spawner's client, Other on every viewer.
        _isSpawner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
        Networking.OnReceiveMessage += HandleMessage;
        Apply(activeIndex);
        // A viewer whose copy of the prop just loaded asks the spawner for the current accessory.
        if (!_isSpawner) RequestState();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    void Update()
    {
        if (!_isSpawner) return;
        // WasPressedThisFrame also fires on release in the current module, so detect the press here.
        bool down = CVRInput.GetButtonDown(CVRButton.Sprint);
        if (down && !_wasDown) Cycle();
        _wasDown = down;
    }

    [ExternallyVisible]
    public void Cycle()
    {
        if (!_isSpawner || accessories == null || accessories.Length == 0) return;
        int next = activeIndex + 1;
        if (next >= accessories.Length) next = -1; // -1 means nothing is shown
        Apply(next);
        SendIndex(next, null);
    }

    private void Apply(int idx)
    {
        if (accessories == null) return;
        if (idx < -1 || idx >= accessories.Length) return;
        activeIndex = idx;
        for (int i = 0; i < accessories.Length; i++)
        {
            if (accessories[i] != null) accessories[i].SetActive(i == idx);
        }
    }

    private void SendIndex(int idx, short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_SET_INDEX);
        w.Write(idx);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    private void RequestState()
    {
        Player spawner = GetSpawner();
        if (spawner == null) return;
        using var w = new BufferWriter(4);
        w.Write(MSG_REQUEST);
        Networking.SendMessage(w, new short[] { spawner.GetNetworkId() }, SendType.Reliable);
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1 || sender == null) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);

        if (tag == MSG_REQUEST)
        {
            // Only the spawner answers, and only to the player who asked.
            if (_isSpawner) SendIndex(activeIndex, new short[] { sender.GetNetworkId() });
            return;
        }

        if (tag != MSG_SET_INDEX) return;

        // Accept changes only from the prop's spawner.
        Player spawner = GetSpawner();
        if (spawner == null || sender != spawner) return;

        r.Read(out int idx);
        Apply(idx);
    }

    private static Player GetSpawner()
    {
        Prop current = Prop.GetCurrentProp();
        return current != null ? current.GetSpawner() : null;
    }
}
```

## Aiheesta lisää [#related]

Sivulla [Avatarin WASM-esimerkit](/wasm/examples/avatar/) luetellaan avatarin skriptissä tällä hetkellä toimivat kutsut, ja [Propin skriptausopas](/wasm/prop-scripting/) käsittelee propin syötettä ja omistajuutta. [Nopanheitin](/wasm/examples/prop/dice-roller/) synkronoi tilan samalla tavalla pyyntöjen perusteella. Syötteen lukemisen ja kirjoittamisen säännöt kuvataan sivulla [CVR:n syötteet](../../api/cvr-input.md) ja käyttöoikeusmalli sivulla [Käyttöoikeudet](../../permissions.md).
