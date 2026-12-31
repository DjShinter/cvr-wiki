---
title: Skriptien kutsuminen Unity-tapahtumista
description: "CVR:n WASM-metodin kutsu Button-, Toggle-, Slider- tai CVR Interactable -komponentista tai muusta UnityEventistä: argumenttityypit ja vianmääritys."
tags: [wasm, unity-events]
source: "WasmScripting.ExternallyVisibleAttribute (Assembly-CSharp.dll)"
sourceHash: "817bbde9f529"
---

Maailmoissa ja propeissa skriptin metodin voi kytkeä Inspectorissa käyttöliittymän `Button`-, `Toggle`-, `Slider`- tai `Dropdown`-komponenttiin, syötekenttään, CVR Interactable -komponenttiin tai muuhun UnityEvent-tapahtuman sisältävään komponenttiin aivan kuten tavallisen Unity-skriptin metodin. Metodin on oltava `public`, sillä on oltava `[ExternallyVisible]`-attribuutti, ja se saa ottaa enintään yhden argumentin, jonka tyyppi on `int`, `float`, `string`, `bool` tai `UnityEngine.Object`. Animaatiotapahtuma ei voi kutsua metodia suoraan (katso [Kutsun lähteet](#where-the-call-can-come-from)).

## Käyttöönotto [#setting-it-up]

1. Kirjoita `public`-metodi, jolla ei ole parametreja tai jolla on yksi tuetun tyyppinen parametri. Lisää metodiin `[ExternallyVisible]`-attribuutti.
2. Valitse tapahtuman sisältävä komponentti, esimerkiksi `Button`, ja napsauta tapahtuman (On Click) alla olevaa +-painiketta.
3. Vedä skriptin sisältävä GameObject objektikenttään ja valitse sitten skripti ja metodi funktioluettelosta. Jos metodilla on parametri, valitse Dynamic-osion kohta, jolloin metodi saa komponentin arvon (liukusäätimen arvon, vaihtovalinnan tilan tai tekstin). Valitse Static-osion kohta, jos haluat syöttää kiinteän arvon.
4. Kokoa sisältö. CCK ohjaa jokaisen kutsun koonnin aikana skriptiin ja kirjoittaa Unityn Console-ikkunaan yhden `[RewireUnityEvents]`-rivin kutakin kutsua kohti.

```csharp
using UnityEngine;
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible] public void OnButtonClicked()               { Debug.Log("[Panel] clicked"); }
    [ExternallyVisible] public void OnToggled(bool on)              { Debug.Log("[Panel] toggle " + on); }
    [ExternallyVisible] public void OnSliderChanged(float value)    { Debug.Log("[Panel] slider " + value); }
    [ExternallyVisible] public void OnCountSet(int count)           { Debug.Log("[Panel] count " + count); }
    [ExternallyVisible] public void OnNameEntered(string text)      { Debug.Log("[Panel] name " + text); }
    [ExternallyVisible] public void OnObjectPicked(GameObject item) { Debug.Log("[Panel] picked " + item.name); }
}
```

## `[ExternallyVisible]`-attribuutin käyttövaatimus [#externallyvisible-is-required]

Peli kutsuu metodia nimeltä ja löytää näin vain `[ExternallyVisible]`-attribuutilla merkityt metodit. Attribuutin puuttumisesta ei tule virheilmoitusta. Metodi näkyy Inspectorissa, koonti onnistuu ja ajon aikana kutsu jää vaikutuksettomaksi ilman virheilmoitusta. Attribuutti toimii myös yksityisissä metodeissa, mutta Unityn funktioluettelossa näkyvät vain julkiset metodit. Määritä siis metodi `public`-metodiksi.

Anna jokaiselle tällä tavalla kutsuttavalle metodille oma nimi. Moduuli tunnistaa kustakin nimestä vain ensimmäisen luokassa määritellyn metodin, joten muita ylikuormituksia ei koskaan kutsuta. Ylikuormitetun metodin kytkeminen dynaamiseen arvoon voi myös estää koonnin onnistumisen.

Attribuuttia ei tarvita Unityn tapahtumien ja pelitapahtumien, kuten `Update`- ja `OnPlayerJoined`-tapahtumien, käsittelijöissä, `Networking.OnReceiveMessage`-tapahtuman kuuntelijoiksi tilatuissa metodeissa eikä omien skriptien välisissä kutsuissa.

## Argumenttityypit [#argument-types]

| Parametrin tyyppi | Kiinteä arvo Inspectorista | Dynaaminen arvo tapahtumasta |
| --- | --- | --- |
| Ei parametria | Kyllä | Ei sovellu |
| `int` | Kyllä | Kyllä, esimerkiksi tapahtumasta `Dropdown.onValueChanged` |
| `float` | Kyllä | Kyllä, esimerkiksi tapahtumasta `Slider.onValueChanged` |
| `string` | Kyllä, paitsi tyhjä merkkijono | Kyllä, paitsi tyhjä merkkijono |
| `bool` | Kyllä | Kyllä, esimerkiksi tapahtumasta `Toggle.onValueChanged` |
| `UnityEngine.Object` tai sen aliluokka, kuten `GameObject`, `Transform` tai `Material` | Kyllä, paitsi None | Kyllä, paitsi None |
| Muu tyyppi, kuten `Vector2` tapahtumasta `ScrollRect.onValueChanged` | Unity ei tarjoa vaihtoehtoa | Ei |

Kolmessa tapauksessa kutsu epäonnistuu ajon aikana ennen metodin suorittamista ja pelin lokiin tulee virheilmoitus. Tyhjä merkkijono aiheuttaa `ArgumentNullException`-poikkeuksen riippumatta siitä, onko se annettu kiinteänä arvona vai saatu tyhjennetystä syötekentästä. Jos objektiargumentin arvo on None, syntyy `NullReferenceException`-poikkeus. Koonti jättää pois dynaamisen arvon, jonka tyyppiä ei tueta. Peli yrittää tällöin kutsua metodia ilman argumenttia ja kutsu päättyy `IndexOutOfRangeException`-poikkeukseen ennen metodin suorittamista. Käytä tällaisissa tapahtumissa parametritonta metodia ja lue arvo suoraan komponentista.

Skriptin omien metodien lisäksi UnityEvent voi ottaa skriptin käyttöön tai poistaa sen käytöstä sen `enabled`-valintaruudun kautta. Koonti poistaa käytöstä perityt kutsut, joilla ei ole pelissä vaikutusta: `SendMessage`, `SendMessageUpwards`, `BroadcastMessage`, `CancelInvoke`, `StopCoroutine` ja `StopAllCoroutines`.

## Kutsun lähteet [#where-the-call-can-come-from]

| Lähde | Kytkeminen |
| --- | --- |
| Käyttöliittymäkomponentit (`Button`, `Toggle`, `Slider`, `Scrollbar`, `Dropdown` ja syötekentät) maailmoissa ja propeissa | Kytke komponentin tapahtuma Inspectorissa edellä kuvatulla tavalla. Avatarit eivät voi käyttää näitä komponentteja, sillä peli poistaa avatarin latauksen yhteydessä kaikki käyttöliittymäobjektit. |
| CVR Interactable maailmoissa ja propeissa | Lisää toiminto, jonka operaationa on Method Call, ja kytke metodi sen tapahtumaan. |
| Animaatiotapahtumat maailmoissa ja propeissa | Suora kutsu ei onnistu. Sisällön latautuessa peli poistaa kaikki animaatiotapahtumat, joiden funktio ei kuulu CVR-komponenttien sallittujen funktioiden suppeaan luetteloon. Skriptin metodin nimellä määritetty animaatiotapahtuma ei siis välity skriptiin. Käytä CVR Interactable -komponentin mukautettua laukaisinta. Anna animaatiotapahtuman funktiolle nimeksi `CustomTrigger`, lisää CVR Interactable samaan GameObjectiin kuin `Animator` ja lisää siihen On Custom Trigger -toiminto, jonka Method Call kutsuu skriptin metodia. |
| Sisällön muut komponentit | Mikä tahansa UnityEvent sellaisessa komponentissa, jonka peli säilyttää kyseisessä sisältötyypissä. [Sallitut komponentit](/cck/allowed-components) luettelee sisältötyypeittäin säilytettävät komponentit ja tapahtumakutsut. |

## Metodin suorittava peliasiakas [#which-client-runs-the-method]

UnityEvent suoritetaan sillä peliasiakkaalla, jolla tapahtuma laukeaa, eikä muille peliasiakkaille lähetetä mitään. Käyttöliittymän napsautus suorittaa metodin vain napsauttaneen pelaajan peliasiakkaalla. Jos tuloksen on tarkoitus näkyä kaikille, lähetä verkkoviesti ja käsittele se jokaisella peliasiakkaalla.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// A Button calls Ring() only on the client of the player who clicked it.
// The message makes every client run the same reaction.
public partial class ClickBroadcaster : WasmBehaviour
{
    public AudioSource bell;

    void Start()  { Networking.OnReceiveMessage += OnMessage; }
    void OnDestroy() { Networking.OnReceiveMessage -= OnMessage; }

    [ExternallyVisible]
    public void Ring()
    {
        BufferWriter writer = new BufferWriter();
        writer.Write((byte)1);
        Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
    }

    private void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length > 0 && message[0] == 1)
            bell.Play();
    }
}
```

`loopback: true` toimittaa viestin myös lähettäjän omaan skriptikopioon, joten painiketta napsauttanut pelaaja kuulee kellon saman koodin kautta. Viestien koko- ja lähetysmäärärajoitukset kuvataan sivulla [Verkkoliikenne](networking.md).

Kutsu toiseen suuntaan, eli skriptin `UnityEvent`-kentän laukaiseminen koodista, kuvataan kohdassa [UnityEvent-kentät](serialization.md#unityevent-fields). Kentän kuuntelijoita ei nykyisessä CCK:ssa koskaan suoriteta.

## Miksi kutsu ei tee mitään? [#when-the-call-does-nothing]

Tarkista koonnin jälkeen Unityn Console-ikkuna ja napsautuksen jälkeen pelin loki. Koonti kirjaa yhden rivin jokaista uudelleenohjattua kutsua kohti, esimerkiksi `[RewireUnityEvents] Panel.OnButtonClicked() -> TriggerScriptEvent` tai `[RewireUnityEvents] Panel.OnSliderChanged (event-defined, Float) -> setter+trigger`.

| Oire | Syy ja korjaus |
| --- | --- |
| Kutsusta ei ole `[RewireUnityEvents]`-riviä | Tapahtuman kohteena ei ole kyseisen sisällön skripti tai kohde puuttuu. Tarkista tapahtuman objektikenttä. |
| Rivi löytyy, mutta pelin lokissa ei näy mitään | Metodista puuttuu `[ExternallyVisible]` tai metodin nimi on muuttunut kytkemisen jälkeen (Unity näyttää tällöin kohteen puuttuvan). Lisää attribuutti tai valitse metodi uudelleen. |
| `-> no-op (disabled)` | Tapahtuma kutsuu jotakin käytöstä poistettua perittyä metodia, kuten `SendMessage`. |
| `(event-defined, fallback) -> TriggerScriptEvent` parametrilliselle metodille | Tapahtuman arvon tyyppiä ei tueta. Pelin lokiin tulee `IndexOutOfRangeException`-poikkeus. |
| Varoitus `Unhandled argument mode` | Kutsu käyttää argumenttitilaa, jota CCK ei ohjaa uudelleen. Kytke kutsu uudelleen käyttäen tuettua tyyppiä. |
| Pelin lokissa näkyy `ArgumentNullException` tai `NullReferenceException` | Argumenttina välitettiin tyhjä merkkijono tai objekti, jonka arvo oli None. |
| `... threw ..., dispatching to the wasm module to handle.` | Metodi suoritettiin, mutta sen sisällä tehty kutsu estettiin (katso [Skriptin käyttöalue](permissions.md)). |
| Toimii paikallisella pelaajalla, mutta muut eivät näe vaikutusta | Käyttöliittymätapahtuma toimii odotetusti. Lähetä verkkoviesti edellä kuvatulla tavalla. |

Lisää metodin ensimmäiselle riville `Debug.Log`-kutsu, jossa on tunnisteteksti. Pelin lokista voi tällöin tarkistaa, suoritettiinko metodia lainkaan.

## Aiheesta lisää [#related]

Sivulla [Tapahtumat](events.md) luetellaan pelin nimeltä kutsumat tapahtumat, sivulla [Skriptien kirjoittaminen](authoring.md) kuvataan skriptiluokkien vaatimukset ja sivulla [Käännösvirheet ja virheenkorjaus](errors-and-debugging.md) kerrotaan, mistä pelin loki löytyy.
