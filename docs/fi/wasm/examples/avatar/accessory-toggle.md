---
title: "Avatarin asusteiden vaihto"
description: "Kaksi tapaa vaihtaa avatarin asusteita pelin nykyisessä buildissa: Advanced Settings -vaihtovalinta ilman skriptiä tai puettavan propin skripti, joka selaa asusteita ja synkronoi valinnan skriptin suorittaville katsojille."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "c1fd3da0fdae"
---

Tämä esimerkki näyttää ja piilottaa avatarin asusteita, kuten hattuja, silmälaseja ja hännän. Pelin nykyisessä buildissa avatariin liitetty skripti ei voi tehdä tätä, joten sivulla esitellään kaksi toimivaa vaihtoehtoa. Avatarin Advanced Settings -vaihtovalinta toimii täysin ilman koodia. Avatariin kiinnitettävän propin skripti puolestaan vaihtaa asustetta juoksupainikkeella ja synkronoi valinnan skriptin suorittaville katsojille.

## Avatarin skriptin rajoitukset [#why-the-script-is-not-on-the-avatar]

Pelin nykyisessä buildissa kolme rajoitusta estää avatarin skriptiä vaihtamasta asusteita. Yksikin niistä riittäisi estämään toiminnon.

Ensinnäkin kaikki Unity-objektien lukemiseen ja muuttamiseen tarkoitetut kutsut epäonnistuvat avatarin skriptissä, myös avatarin omien lapsiobjektien kohdalla. `GameObject.SetActive`, `Renderer.enabled` ja `transform` aiheuttavat poikkeuksen, jonka viesti kertoo syyn, esimerkiksi kirjoitettaessa `requires Self scope, the target object is ExternalContent.` tai luettaessa `requires Any owner context, this script runs as None.`.

Toiseksi `WasmUtils.GetOwnerContext()` palauttaa kaikilla peliasiakkailla arvon `None`, joten sen perusteella ei voi erottaa avatarin käyttäjää katsojasta. Käyttäjän tunnistaminen vertaamalla arvoa `Avatar.GetCurrentAvatar().GetWearer()` arvoon `LocalPlayer.PlayerObject` kuitenkin toimii.

Kolmanneksi avatarin käyttäjän peliasiakkaalla olevan avatarikopion ja muiden peliasiakkaiden kopioiden väliset verkkoviestit eivät saavu perille kumpaankaan suuntaan. Kahden katsojan kopiot voivat viestiä keskenään, mutta avatarin käyttäjä, jonka kuuluisi päättää valinnasta, ei voi osallistua viestintään niiden kanssa.

[Avatarin WASM-esimerkit](index.md#what-runs-on-an-avatar-today) luettelee avatarin skriptissä edelleen toimivat kutsut.

## Advanced Settings -vaihtovalinta ilman skriptiä [#without-a-script-advanced-settings-toggle]

Käytä tätä tapaa, jos tarkoitus on vain näyttää ja piilottaa objekteja. Se toimii asusteiden määrästä riippumatta ilman koodia ja myös pelin oletushaarassa.

1. Valitse avatarin juuriobjekti ja avaa komponentti `CVR Avatar`.
2. Laajenna Advanced Settings -osio ja lisää valikkokohta. Valitse tyypiksi Toggle, anna nimeksi esimerkiksi `Hat` ja jätä Default Value pois käytöstä, jos hatun pitää aluksi olla piilossa.
3. Lisää hattu Autogeneration Options -osion GameObject Targets -kenttään.
4. Toista vaiheet jokaiselle asusteelle ja paina lopuksi Create Controller, jotta CCK luo Animator-tasot ja -parametrit.

Pelissä vaihtovalinta näkyy avatarin Advanced Settings -osiossa Quick Menu -valikossa. Peli synkronoi parametrin, joten kaikki katsojat, myös myöhemmin liittyvät pelaajat, näkevät saman tilan. Jos vain yksi asuste saa näkyä kerrallaan, käytä Dropdown-valikkokohtaa, jossa on oma vaihtoehto jokaiselle asusteelle.

## Asusteiden vaihto propin skriptillä [#with-a-script-a-wearable-accessory-prop]

Käytä skriptiä, kun vaihtoon tarvitaan logiikkaa, esimerkiksi asusteiden selaamista painikkeella, ajastinta tai reagointia muihin pelaajiin. Propissa kaikki tähän tarvittavat toiminnot ovat käytettävissä. `WasmUtils.GetOwnerContext()` palauttaa propin maailmaan tuoneen pelaajan peliasiakkaalla arvon `Self` ja muilla arvon `Other`. `SetActive` toimii propin omille lapsiobjekteille kaikilla peliasiakkailla, ja saman maailmaan tuodun propin kaikki kopiot vastaanottavat muiden kopioiden lähettämät viestit.

Valinnan näkevät vain katsojat, joiden Scripts-sisältösuodatin sallii propin skriptin suorittamisen. Oletusasetuksilla tämä koskee propin maailmaan tuonutta pelaajaa ja hänen ystäviään. Muilla ei ole kopiota skriptistä, joten he näkevät propin sellaisena kuin se on koottu, kaikki asusteet piilotettuina. Jos asusteen pitää näkyä myös muille kuin ystäville, käytä edellä kuvattua Advanced Settings -vaihtovalintaa.

### Propin valmistelu skenessä [#scene-setup-prop]

1. Luo tyhjä GameObject propin juuriobjektiksi ja lisää siihen `CVR Spawnable` -komponentti.
2. Sijoita asusteet sen lapsiobjekteiksi ja jätä ne pois käytöstä. Skripti ottaa käyttöön valitun asusteen.
3. Lisää juuriobjektiin `CVR Attachment`. Aseta Attachment Type -kentän arvoksi Bone, Bone Type -kentän arvoksi Head (tai muu asusteille sopiva luu) ja Max Attachment Distance -kenttään pieni arvo, jotta prop kiinnittyy vain, kun sitä pidetään kyseisen luun kohdalla.
4. Lisää juuriobjektiin törmäytin ja `CVR Pickup Object`, jotta propiin voi tarttua.
5. Lisää `CVR Interactable` ja määritä laukaisimelle `OnPickupDrop` toiminto, jonka Method Call -operaatio kutsuu metodia `CVRAttachment.Attach`, sekä laukaisimelle `OnPickupGrab` toiminto, joka kutsuu metodia `CVRAttachment.DeAttach`. Kentät on kuvattu sivulla [CVR Attachment](/cck/components/cvr-attachment).
6. Lisää juuriobjektiin `AccessoryToggle`-komponentti ja vedä asusteet kenttään `Accessories`. `Active Index` määrittää maailmaan tuotaessa näkyvän asusteen. Arvolla `-1` mikään asuste ei näy.

Kun prop on tuotu maailmaan, tartu siihen, pidä sitä pään kohdalla ja päästä irti. Tämän jälkeen se seuraa avataria kaikilla peliasiakkailla.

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

`CVRInput.GetButtonDown` palauttaa arvon tosi niin kauan kuin painike on pohjassa, kun taas Unityn `Input.GetButtonDown` palauttaa sen vain painalluksen aloitusruudulla. Nykyisessä CCK-moduulissa sekä `CVRInput.WasPressedThisFrame` että `WasReleasedThisFrame` palauttavat arvon tosi aina painikkeen tilan muuttuessa, sekä painettaessa että vapautettaessa. Yksi painallus vaihtaisi siis asustetta kahdesti. Skripti säilyttää edellisen ruudun tilan kentässä `_wasDown` ja reagoi vain ruudulla, jossa painike painuu alas. Lauseke `CVRInput.GetButtonDown(CVRButton.Sprint) && !CVRInput.WasButtonDown(CVRButton.Sprint)` tekee saman ilman kenttää. Lisätietoa on sivun CVR Input kohdassa [Apumetodien toiminta moduulin versiossa 0.0.86](/wasm/api/cvr-input/#caveats-in-module-0086).

### Syötteen rajaus propin maailmaan tuoneelle pelaajalle [#why-only-the-spawner-reads-input]

`CVRInput` sisältää aina kyseisen peliasiakkaan paikallisen pelaajan syötteen, joten katsojan peliasiakkaalla juoksupainikkeen painallus on katsojan oma. `Update` päättyy heti, ellei skriptiä suoriteta propin maailmaan tuoneen pelaajan peliasiakkaalla. Näin vain kyseinen pelaaja voi ohjata asusteita.

### Viestin lähettäjän tarkistus [#why-verify-the-sender]

Mikä tahansa peliasiakas voi lähettää viestin `MSG_SET_INDEX`. Kukin skriptikopio hyväksyy sen vain metodin `Prop.GetCurrentProp().GetSpawner()` palauttamalta pelaajalta, joten muut pelaajat eivät voi vaihtaa asusteita.

### Tilan synkronointi myöhemmin liittyville katsojille [#why-viewers-ask-for-the-state]

Myöhemmin liittyvän katsojan peliasiakas lataa propin vasta viimeisimmän kaikille lähetetyn päivityksen jälkeen, joten päivitys jää saamatta. Lähetyshetkeä ei tarvitse arvailla, sillä katsojan kopio lähettää viestin `MSG_REQUEST` propin maailmaan tuoneelle pelaajalle metodissa `Start`, joka vastaa vain pyynnön lähettäjälle. Koska pyyntö lähtee katsojan omasta kopiosta, se voi saapua perille vasta, kun kyseinen kopio on toiminnassa ja pystyy vastaanottamaan vastauksen.

## Testaus [#test-it]

Pelin nykyisessä buildissa Build & Test ei tuo propeja maailmaan (ChilloutVR näyttää tekstin "Loading local test prop", mutta mitään ei ilmesty), joten lähetä prop peliin. Propin tuominen maailmaan ja kiinnittäminen omalla peliasiakkaalla riittää sen tarkistamiseen, vaihtaako juoksupainike asusteita. Testaa synkronointia liittymällä instanssiin toisella peliasiakkaalla (toinen pelaaja tai toinen käyttäjätili) ja tuo prop maailmaan ja kiinnitä se ensimmäisellä peliasiakkaalla. Toisen pelaajan on oltava ystävä tai hänen on asetettava propien Scripts-suodattimen arvoksi Show, jotta peliasiakas suorittaa propin skriptin.

1. Paina juoksupainiketta propin maailmaan tuoneen pelaajan peliasiakkaalla. Asuste vaihtuu kummallakin peliasiakkaalla.
2. Paina juoksupainiketta toisella peliasiakkaalla. Mikään ei muutu, sillä vain propin maailmaan tuoneen pelaajan syöte vaikuttaa.
3. Poistu toisella peliasiakkaalla instanssista ja liity uudelleen. Sen skriptikopio pyytää tiedon nykyisestä asusteesta ja näyttää sen.

Jos mitään ei tapahdu, avaa pelin loki (katso [Pelin lokit](/logs/)) ja etsi skriptin aiheuttamia poikkeuksia.

## Toteutusohjeet ja tavalliset virheet [#tips-and-common-mistakes]

Lue omistajakonteksti kerran metodissa `Start` ja rajaa syötteen käsittely sen perusteella. Käytä toimitustapaa `Reliable`, sillä puuttuvan asustepäivityksen huomaa helposti ja sen uudelleenlähetys kuormittaa verkkoa vain vähän. Tarkista jokaisen `MSG_SET_INDEX`-viestin lähettäjä ja rajaa indeksi sallitulle välille ennen käyttöä. Kentässä oleva `[WasmSerialized]` välittää kentän `activeIndex` arvon eli Inspectorissa valitun aloitusasusteen peliin. Metodilla `Cycle` on attribuutti `[ExternallyVisible]`, joten myös propin `CVR Interactable` tai käyttöliittymän painike voi kutsua sitä, mutta vain propin maailmaan tuoneen pelaajan kutsu vaikuttaa.

Pidä skripti propissa pelin nykyisessä buildissa. Avatarin juuriobjektissa `SetActive` aiheuttaa poikkeuksen, omistajuustarkistus ei koskaan onnistu eivätkä avatarin käyttäjän viestit tavoita ketään. Myös propin ulkopuolisten objektien tilan vaihtaminen epäonnistuu, sillä propin skripti voi muuttaa vain oman propinsa objekteja. Lähetä viestejä harvoin (esimerkin skripti lähettää viestejä vain metodissa `Cycle` ja vastatessaan pyyntöön, ei jokaisella `Update`-kutsulla). Vältä `Debug.Log`-kutsuja jokaisella ruudulla suoritettavassa koodissa.

## Tarkistin [#validator]

Liitä skripti [tarkistimeen](../../validator.mdx) ja valitse kontekstiksi Prop. Skripti ei tarvitse mitään vain maailmoissa käytettävää toimintoa. Jos kontekstiksi vaihdetaan Avatar, tarkistin ilmoittaa, että `GameObject.SetActive` aiheuttaa poikkeuksen. Tästä syystä skripti on propissa.

## Esimerkin laajennukset [#extending-it]

Nimettyjä asukokonaisuuksia varten korvaa `int activeIndex` asukokonaisuuden numerolla, joka vastaa lapsiobjektien ryhmää. Eleellä vaihtamista varten lue arvot `CVRInput.GripLeft` ja `CVRInput.GripRight` ja kutsu metodia `Cycle` halutun yhdistelmän kohdalla. Asustekohtaista ääntä varten toista lapsiobjektin `AudioSource`-komponentilla kertaääni metodissa `Apply`.

## Koko lähdekoodi [#full-source]

Skripti on tarkoitettu propille. Sen voi myös ladata tiedostona [/assets/examples/avatar/AccessoryToggle.cs](/assets/examples/avatar/AccessoryToggle.cs).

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

[Avatarin WASM-esimerkit](/wasm/examples/avatar/) luettelee avatarin skripteissä tällä hetkellä toimivat kutsut, ja [Propin skriptausopas](/wasm/prop-scripting/) käsittelee propin syötettä ja omistajuutta. [Nopanheitin](/wasm/examples/prop/dice-roller/) käyttää samaa pyyntöihin perustuvaa synkronointia. Syötteen lukemisen ja kirjoittamisen säännöt kuvataan sivulla [CVR Input](../../api/cvr-input.md) ja käyttöoikeusmalli sivulla [Käyttöoikeudet](../../permissions.md).
