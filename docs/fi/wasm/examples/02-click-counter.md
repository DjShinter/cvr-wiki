---
title: "02: Napsautuslaskuri"
description: Käyttöliittymän painike kasvattaa TextMeshPro-tekstissä näkyvää laskuria. Painike kytketään skriptiin On Click -luettelossa.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "c3506eb6581b"
---

Esimerkissä maailmakoordinaatistoon sijoitettu painike laskee napsautuksia ja näyttää niiden määrän TextMeshPro-tekstissä. Käyttöliittymän painike tai mikä tahansa muu UnityEvent voi kutsua skriptin metodia. Valitse metodi painikkeen On Click -luettelosta. Metodin on oltava `public` ja sillä on oltava attribuutti `[ExternallyVisible]`. Esimerkki on tarkoitettu maailmaan, mutta toimii myös propissa.

## Skenen valmistelu [#scene-setup]

1. Luo maailmaan `Canvas`, jonka renderöintitila on World Space.
2. Lisää sen lapsiobjekteiksi `Button` (`UnityEngine.UI.Button`) ja `TextMeshProUGUI`-tekstikomponentti. Lisää halutessasi toinen `Button` nollausta varten.
3. Luo GameObject, lisää siihen `ClickCounter`-komponentti ja vedä tekstikomponentti kenttään `Display`.
4. Lisää painikkeen On Click () -luetteloon uusi merkintä, vedä siihen GameObject, jossa on `ClickCounter`, ja valitse `ClickCounter > OnClicked`. Tee sama nollauspainikkeelle metodilla `OnResetClicked`.

Skripti ei säilytä viitettä painikkeeseen. `UnityEngine.UI.Button` ei ole skriptien käytettävissä, joten kuuntelijoita ei voi lisätä koodista. Kytkentä tehdään Inspectorissa.

## Koodi [#code]

Skripti toimii maailmassa tai propissa.

```csharp
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class ClickCounter : WasmBehaviour
{
    public TextMeshProUGUI display;

    [WasmSerialized] private int count;

    void Start()
    {
        Refresh();
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        Refresh();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        count = 0;
        Refresh();
    }

    [ExternallyVisible]
    public void AddAmount(int amount)
    {
        count += amount;
        Refresh();
    }

    [ExternallyVisible]
    public void SetLabel(string label)
    {
        if (display != null) display.text = $"{label}: {count}";
    }

    private void Refresh()
    {
        if (display != null) display.text = $"Clicks: {count}";
    }
}
```

Lataa skripti myös tiedostona [/assets/examples/02_ClickCounter.cs](/assets/examples/02_ClickCounter.cs).

## Napsautuksen välittyminen metodille [#how-the-click-reaches-your-method]

Koonnissa CCK kytkee uudelleen jokaisen skriptiin osoittavan UnityEvent-merkinnän, jotta peli voi kutsua metodia nimeltä. Unityn Console-ikkunaan ilmestyy jokaisesta käsitellystä merkinnästä `[RewireUnityEvents]`-rivi. Pelissä napsautus suorittaa metodin kuten minkä tahansa muun tapahtuman.

Kytkennän toimivuus riippuu kahdesta säännöstä. Metodin on oltava `public`, jotta Unity näyttää sen avattavassa valikossa. Lisäksi sillä on oltava attribuutti `[ExternallyVisible]`. CCK sallii tapahtumista vain tällä attribuutilla merkittyjen metodien kutsumisen. Jos merkinnästä kutsuttavalta metodilta puuttuu attribuutti, napsautus ei tee mitään.

| Metodi | Kytkentä |
| --- | --- |
| `OnClicked()`, `OnResetClicked()` | Ei argumenttia. Valitse metodi On Click () -luettelosta. |
| `AddAmount(int)` | Valitse metodi ja kirjoita merkintään luku (kiinteä argumentti), esimerkiksi `5`. |
| `SetLabel(string)` | Sama tapa, mutta kiinteällä merkkijonoargumentilla. |

Metodi voi ottaa joko nolla argumenttia tai yhden argumentin, jonka tyyppi on `int`, `float`, `string`, `bool` tai `UnityEngine.Object`. Merkintään kirjoitetun kiinteän arvon lisäksi argumentti voi tulla itse tapahtumasta, esimerkiksi `Slider`-komponentin On Value Changed -tapahtuman `float`-arvo tai syöttökentän `string`-arvo. Kaikki säännöt ovat sivulla [Tapahtumat](../events.md#calling-your-methods-from-unity-events).

## Käyttökohteet [#where-it-works]

Maailmassa teksti kuuluu maailman skeneen, joten skripti saa muuttaa sitä. Propissa sama toimii, kun teksti kuuluu propiin. Toiseen sisältöön kuuluvan tekstikomponentin `text`-ominaisuuteen kirjoittaminen aiheuttaa poikkeuksen, jonka viestissä kerrotaan, ettei kohde kuulu skriptin omaan sisältöön. Avatarissa tekstin muuttaminen aiheuttaa poikkeuksen pelin nykyisessä buildissa ([Avatarin WASM-esimerkit](avatar/index.md)).

Laskuri on peliasiakaskohtainen. Jokaisella pelaajalla on oma laskurinsa, eivätkä muiden pelaajien napsautukset näy siinä. Sivulla [06: Verkossa synkronoitava laskuri](06-networked-counter.md) laskurin arvo jaetaan pelaajien kesken.

## Testaus [#test-it]

Valitse CCK:n koontityökalussa Build & Test. Napsauta pelissä painiketta laserosoittimella tai hiirellä ja seuraa, kuinka lukema kasvaa. Paina sitten nollauspainiketta. Jos mitään ei tapahdu napsautettaessa, tarkista, että On Click () -merkintä osoittaa edelleen komponenttiin `ClickCounter` ja että metodilla on attribuutti `[ExternallyVisible]`. Etsi sitten pelin lokista ([Pelin lokit](/logs/)) poikkeuksia.

## Esimerkin muokkaaminen [#things-to-try]

Lisää toinen `TextMeshProUGUI`, joka näyttää viimeisimmästä napsautuksesta kuluneen ajan. Laske aika arvon `Time.time` perusteella metodissa `Update`. Kytke `Slider`-komponentin On Value Changed (Single) uuteen metodiin, jonka määreet ovat `public` ja `[ExternallyVisible]` ja allekirjoitus `void SetStep(float)`. Valitse dynaaminen merkintä, jotta liukusäätimen arvo välittyy metodille. Säilytä laskurin arvo istuntojen välillä yhdistämällä tähän esimerkki [05: Tiedostoon tallentava muistio](05-file-storage-notepad.md).

Sivulla [Unity-tapahtumien uudelleenkytkentä](../unity-events-rewiring.md) kuvataan koonnin työvaihe tarkemmin.
