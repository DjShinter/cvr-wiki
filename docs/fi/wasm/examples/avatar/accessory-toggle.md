---
title: "Avatar: Asusteiden vaihto"
description: "Kaksi tapaa vaihtaa avatarin asusteita nykyisessä koontiversiossa. Käytä skriptitöntä vaihtovalintaa kohdassa Advanced Settings tai kiinnitä avatariin skriptattu esine, joka kierrättää asusteita ja synkronoi valinnan kaikille katsojille."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "50a9e356ae9d"
---

Nykyisessä koontiversiossa avatarin oma skripti ei voi näyttää tai piilottaa objekteja. Tässä esimerkissä vaihdat asusteita kahdella toimivalla tavalla. Skriptittömässä toteutuksessa `CVR Avatar` -komponentin Advanced Settings -kohdan vaihtovalinta näyttää tai piilottaa asusteen, ja peli synkronoi valinnan. Skriptatussa toteutuksessa asusteet ovat avatariin kiinnitettävässä esineessä. Esineen maailmaan tuonut pelaaja selaa asusteita juoksupainikkeella, ja valinta lähetetään tyypillä `Reliable`. Jos katsojan kopio esineestä latautuu myöhemmin, se pyytää nykyisen tilan esineen tuoneelta pelaajalta.

## Miksi skripti on esineessä

Nykyisessä koontiversiossa avatarin skriptillä on kolme rajoitusta. Jokainen niistä estää yksinäänkin asusteiden vaihtamisen kaikille katsojille.

Ensinnäkin avatarin juuriobjekti jää ilman omistajakontekstia, joten jokainen käyttöoikeustarkistuksen tekevä jäsen aiheuttaa poikkeuksen `WasmAccessDeniedException`. `GameObject.SetActive`, `Renderer.enabled` ja `transform` tarkistavat kaikki käyttöoikeudet, joten skripti ei voi muuttaa edes omia lapsiobjektejaan.

Toiseksi `WasmUtils.GetOwnerContext()` palauttaa kaikilla peliasiakkailla arvon `None`, joten skripti ei voi erottaa avatarin käyttäjää katsojasta omistajakontekstin perusteella. Voit kuitenkin verrata arvoa `Avatar.GetCurrentAvatar().GetWearer()` arvoon `LocalPlayer.PlayerObject`, sillä kumpikaan kutsu ei tarkista käyttöoikeuksia.

Kolmanneksi avatarin käyttäjän viestit eivät saavuta avatarin muita kopioita. Kunkin virtuaalikoneen verkkotunniste muodostetaan sen juuriobjektin nimestä. Muiden peliasiakkailla avatarisi on pelaajaobjektin alla, jonka nimenä on käyttäjätunnisteesi. Omalla peliasiakkaallasi se on objektin `_PLAYERLOCAL` alla. Omalle kopiolle muodostuu siksi eri verkkotunniste kuin muiden kopioille. Kun avatarin käyttäjä lähettää tällä tunnisteella viestierän, muiden peliasiakkaat hylkäävät sen tai ohjaavat sen vastaanottajan oman avatarin skriptille, jos sellainen on. Katsojat voivat viestiä keskenään, koska heidän kopioillaan on sama tunniste.

Sivu [Avatarin kontekstiesimerkit](index.md#current-state-on-402-preview3-wasm44) luettelee avatarissa toimivat kutsut.

## Vaihtovalinta ilman skriptiä (Advanced Settings)

Käytä tätä tapaa, kun haluat vain näyttää ja piilottaa asusteita. Se toimii millä tahansa määrällä asusteita ilman koodia.

Valitse avatarin juuriobjekti ja avaa `CVR Avatar` -komponentti. Laajenna **Advanced Settings** ja lisää merkintä. Valitse tyypiksi **Toggle** ja anna nimeksi esimerkiksi `Hat`. Jätä **Default Value** pois päältä, jos haluat hatun olevan aluksi piilossa. Lisää hattu kohdassa **Autogeneration Options** kenttään **GameObject Targets**. Toista sama jokaiselle asusteelle ja paina sitten **Create Controller**, jotta CCK luo Animator-tasot ja parametrit.

Pelissä vaihtovalinta näkyy avatarin Advanced Settings -kohdassa Quick Menussa. Peli synkronoi parametrin, joten kaikki katsojat näkevät saman tilan, myös myöhemmin liittyvät pelaajat. Jos haluat näyttää vain yhden asusteen kerrallaan, käytä **Dropdown**-merkintää ja lisää jokaiselle asusteelle oma vaihtoehto.

## Avatariin kiinnitettävä asuste-esine skriptillä

Käytä skriptiä, jos haluat esimerkiksi selata asusteita painikkeella tai ajastimella tai reagoida muihin pelaajiin. Esineen omistajakonteksti on `Self` sen maailmaan tuoneen pelaajan peliasiakkaalla ja `Other` muualla. `SetActive` toimii kaikilla peliasiakkailla esineen omiin lapsiobjekteihin, ja esineen kaikilla kopioilla on sama verkkotunniste.

### Skenen valmistelu (esineen hierarkia)

Luo tyhjä juuriobjekti, lisää siihen `CVR Spawnable` -komponentti ja sijoita asusteet (hatut, lasit ja häntä) sen lapsiobjekteiksi. Jätä asusteet pois käytöstä, kun lähetät esineen peliin. Skripti ottaa käyttöön indeksin osoittaman asusteen. Lisää juureen `CVR Attachment`, valitse kenttään **Attachment Type** arvoksi Bone ja kenttään **Bone Type** arvoksi Head (tai se luu, johon asusteet kuuluvat). Lisää törmäytin ja `CVR Pickup Object`, jotta voit tarttua esineeseen ja pudottaa sen luun kohdalle. Lisää sitten juureen `AccessoryToggle`-komponentti ja täytä `accessories[]`.

Kun olet tuonut esineen maailmaan, tartu siihen ja pidä sitä luun kohdalla, kunnes se kiinnittyy. Sen jälkeen se seuraa avatariasi jokaisella peliasiakkaalla.

### Olennaiset kohdat koodissa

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

### Painalluksen tunnistaminen skriptissä

Nykyisessä CCK-moduulissa `WasPressedThisFrame` ja `WasReleasedThisFrame` palauttavat molemmat arvon tosi aina, kun painikkeen tila muuttuu, sekä painettaessa että vapautettaessa. Yksi painallus vaihtaisi siksi asustetta kahdesti. Skripti tallentaa edellisen ruudun tilan kenttään `_wasDown` ja vaihtaa asustetta vain sillä ruudulla, jolla painike painetaan alas. Katso tarkemmin kohdasta [CVR:n syötteiden rajoitukset](/wasm/api/cvr-input/#caveats-in-module-0086).

### Miksi vain esineen tuonut pelaaja lukee syötettä

Kunkin virtuaalikoneen `CVRInput` sisältää paikallisen pelaajan syötteen. Katsojan peliasiakkaalla juoksupainikkeen painallus on siis katsojan oma. `Update` palaa heti, ellei omistajakonteksti ole `Self`. Tämä ehto toteutuu vain esineen tuoneen pelaajan peliasiakkaalla, joten vain sinä ohjaat asusteitasi.

### Lähettäjän tarkistaminen

Mikä tahansa peliasiakas voi lähettää viestin `MSG_SET_INDEX`. Kukin kopio hyväksyy sen vain metodin `Prop.GetCurrentProp().GetSpawner()` palauttamalta pelaajalta. Näin muut pelaajat eivät voi vaihtaa asusteitasi.

### Miksi katsojat pyytävät tilan

Myöhemmin liittyvän katsojan kopio latautuu viimeisimmän lähetyksesi jälkeen, joten päivitys jää siltä saamatta. Katsojan kopio lähettää `Start`-metodissa viestin `MSG_REQUEST` esineen tuoneelle pelaajalle, joka vastaa vain pyytäjälle. Pyyntö lähtee katsojan omasta virtuaalikoneesta, joten se voi saapua perille vasta, kun katsojan virtuaalikone pystyy vastaanottamaan vastauksen.

## Vinkkejä ja yleisiä virheitä

Lue omistajakonteksti kerran `Start`-metodissa ja käsittele syötettä sen perusteella. Lähetä viestit tyypillä `Reliable`, koska puuttuvan asustepäivityksen huomaa helposti ja sen uudelleenlähetys vie vain vähän kaistaa. Tarkista jokaisen `MSG_SET_INDEX`-viestin lähettäjä ja rajaa indeksi sallittuun väliin ennen käyttöä. Kentän `activeIndex` attribuutti `[WasmSerialized]` välittää Inspectorissa valitsemasi aloitusasusteen ajoympäristöön. Metodilla `Cycle` on attribuutti `[ExternallyVisible]`, joten voit kutsua sitä myös esineen `CVR Interactable` -komponentista tai käyttöliittymän painikkeesta. Vain esineen tuoneen pelaajan kutsu vaikuttaa.

Pidä skripti esineessä. Avatarin juuressa `SetActive` aiheuttaa nykyisessä koontiversiossa poikkeuksen, omistajuustarkistus ei mene läpi ja avatarin käyttäjän viestit hylätään. Käyttöaluetarkistus estää myös esineen ulkopuolisten objektien tilan vaihtamisen. Lähetä viestejä harvoin. Skripti lähettää niitä vain metodissa `Cycle` ja vastatessaan pyyntöön. Jokaisella `Update`-kutsulla lähettäminen olisi turhaa. Vältä `Debug.Log`-kutsuja usein ajettavassa koodissa, sillä jokainen lokimerkintä vaatii isäntäkutsun.

## Tarkistin

Liitä skripti [tarkistimeen](../../validator.mdx) ja valitse kontekstiksi **Prop**. Skripti käyttää vain esineessäkin toimivia jäseniä. Jos vaihdat kontekstiksi **Avatar**, tarkistin ilmoittaa, että `GameObject.SetActive` aiheuttaa poikkeuksen. Siksi skripti kuuluu esineeseen.

## Esimerkin laajentaminen

Jos haluat nimetyt asukokonaisuudet, korvaa `int activeIndex` asun numerolla, joka vastaa lapsiobjektien ryhmää. Jos haluat vaihtaa asustetta eleellä, lue `CVRInput.GripLeft` ja `CVRInput.GripRight` ja kutsu metodia `Cycle` valitsemallasi yhdistelmällä. Jos haluat kullekin asusteelle oman äänen, toista se kerran lapsiobjektin `AudioSource`-komponentilla metodissa `Apply`.

## Koko lähdekoodi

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

## Aiheesta lisää

[Avatarin kontekstiesimerkit](/wasm/examples/avatar/) luettelee avatarin skriptissä tällä hetkellä toimivat kutsut. [Esineiden skriptausopas](/wasm/prop-scripting/) käsittelee esineen syötettä ja omistajuutta. [Nopanheitto](/wasm/examples/prop/dice-roller/) käyttää samaa pyyntöön perustuvaa synkronointia. Syötteiden luku- ja kirjoitussäännöt löydät sivulta [CVR:n syötteet](../../api/cvr-input.md) ja käyttöoikeusmallin sivulta [Käyttöoikeudet](../../permissions.md).
