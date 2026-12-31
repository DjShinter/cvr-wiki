---
title: "Nopanheitin (prop)"
description: Nopanheitin on prop, jolla noppaa heittää sen maailmaan tuonut pelaaja ja jonka tuloksen kaikki instanssin pelaajat näkevät.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "791d921ed5c1"
---

Tässä noppapropissa tahkojen määrä on säädettävissä. Se havainnollistaa yksinkertaisesti, miten propin tila pidetään samana kaikille. Noppaa voi heittää vain propin maailmaan tuonut pelaaja. Tulos lähetetään `Reliable`-viestinä, ja kukin skriptin kopio hyväksyy tuloksen vain propin maailmaan tuoneelta pelaajalta. Kun prop latautuu toiselle pelaajalle myöhemmin, tämän skripti pyytää samalta pelaajalta senhetkisen silmäluvun.

## Skenen määritys [#scene-setup]

1. Luo propin juuriobjekti, jossa on `CVR Spawnable` -komponentti, ja lisää siihen `DiceRoller`-komponentti.
2. Lisää juuriobjektin alle maailmakoordinaatistossa toimiva `Canvas` ja silmäluvun näyttämiseen `TextMeshProUGUI`-komponentti. Vedä tekstikomponentti kenttään `Face Label`. Kenttään `Status Label` voi haluttaessa lisätä toisen tekstikomponentin.
3. Määritä `Sides` (oletusarvo `6`).
4. Lisää noppaa varten käyttöohjain, esimerkiksi Canvasiin `Button`, jonka On Click () kutsuu metodia `Roll()`, tai törmäyttimeen `CVR Interactable`, jonka toiminnon Method Call -operaatio kutsuu metodia `DiceRoller.Roll`. Metodi `Roll` on määritetty sekä `public`-määreellä että `[ExternallyVisible]`-attribuutilla. Molemmat tarvitaan kutsua varten (katso [Unity-tapahtumien uudelleenkytkentä](../../unity-events-rewiring.md)).

## Koodin keskeiset osat [#code-highlights]

```csharp
[ExternallyVisible]
public void Roll()
{
    if (!IsSpawner()) { SetStatus("only the spawner can roll"); return; }
    int face = UnityEngine.Random.Range(1, Mathf.Max(2, sides + 1));
    ApplyResult(face);
    SendResult(face, null);
}

private bool IsSpawner()
{
    // Ownership context is "Self" on the spawner's client for prop VMs.
    return WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
}
```

Tyypin `UnityEngine.Random` koko nimi tarvitaan, koska `using System;` tuo näkyviin myös tyypin `System.Random`.

## Viestiprotokolla [#message-protocol]

| Viestitunniste | Nimi | Lähettäjä ja vastaanottaja | Viestin sisältö |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | Propin maailmaan tuoneelta pelaajalta kaikille tai yhdelle pyytäjälle | Silmäluku tyyppinä `int` |
| 2 | `MSG_REQUEST` | Katsojalta propin maailmaan tuoneelle pelaajalle | Tyhjä |

## Propin tilan ohjausvastuu [#why-the-spawner-decides]

Prop on jokaisen sitä katsovan pelaajan skenessä, mutta vain sen maailmaan tuoneen pelaajan kuuluu muuttaa propin tilaa. Jos jokainen peliasiakas heittäisi noppaa itse, kaikki näkisivät eri luvun. Kun propin maailmaan tuonut pelaaja yksin heittää noppaa ja lähettää tuloksen muille, kaikki näkevät saman silmäluvun. Lähettäjän tarkistus vastaanoton yhteydessä estää muita pelaajia väärentämästä tuloksia. Lähettäjätiedon asettaa peli viestin sisällöstä riippumatta, joten siihen voi luottaa.

## Tilan synkronointi myöhemmin liittyville pelaajille [#late-viewers]

Jos pelaaja liittyy instanssiin heiton jälkeen, tulosviesti on lähetetty jo ennen kuin prop on latautunut tämän peliasiakkaalle. Pelaajan skripti pyytää siksi tilaa itse heti, kun se on valmis. Metodissa `Start` muun kuin propin maailmaan tuoneen pelaajan skriptikopio lähettää viestin `MSG_REQUEST` propin maailmaan tuoneen pelaajan verkkotunnisteeseen. Tämä vastaa viestillä `MSG_RESULT` vain pyynnön lähettäjälle. Koska pyyntö lähtee katsojan omasta skriptikopiosta, se voi saapua vasta skriptin käynnistyttyä.

## Käyttökohteet [#where-it-works]

Skripti on tarkoitettu propiin. Koska se ei käytä vain maailmoissa toimivia rajapintoja, se myös kääntyy ja toimii maailmassa. Siellä `WasmUtils.GetOwnerContext()` kuitenkin palauttaa arvon `Any`, jolloin `IsSpawner()` palauttaa kaikilla peliasiakkailla epätoden arvon eikä kukaan voi heittää noppaa. Korvaa maailmassa propin maailmaan tuoneen pelaajan tarkistus omalla ohjaavan pelaajan valintamenettelyllä, kuten esimerkissä [06: Verkossa synkronoitu laskuri](../06-networked-counter.md). Avatarissa skripti ei toimi nykyisessä pelin buildissa (katso [Avatarien WASM-esimerkit](../avatar/index.md)). Propissa skripti toimii vain niillä katsojilla, joiden Scripts-sisältösuodatin sallii propin skriptien suorituksen. Oletusarvoisesti tämä koskee propin maailmaan tuonutta pelaajaa ja hänen ystäviään. Muut näkevät nopan ilman skriptiä, eivätkä he näe heittotuloksia.

## Testaus [#test-it]

Build & Test ei tuo propeja maailmaan nykyisessä pelin buildissa (ChilloutVR näyttää tekstin "Loading local test prop", mutta prop ei ilmesty), joten lähetä prop. Heiton toiminnan tarkistamiseen riittää propin tuominen maailmaan omalla peliasiakkaalla. Tarkista synkronointi liittymällä samaan instanssiin toisella peliasiakkaalla. Käytä ystävälistalla olevaa pelaajaa tai aseta toisen peliasiakkaan propien Scripts-suodattimen arvoksi Show. Muuten toisella peliasiakkaalla ei ole kopiota skriptistä.

1. Tuo noppa maailmaan ensimmäisellä peliasiakkaalla ja heitä sitä. Kummallakin peliasiakkaalla näkyy sama silmäluku.
2. Heitä noppaa toisella peliasiakkaalla. Tilatekstiksi tulee "only the spawner can roll" eikä mikään muutu.
3. Liity toisella peliasiakkaalla instanssiin uudelleen. Sen nopassa näkyy viimeisin silmäluku heti latauksen jälkeen.

## Toteutusohjeet ja tavalliset virheet [#tips-and-common-mistakes]

Tarkista metodilla `WasmUtils.GetOwnerContext()`, onko paikallinen pelaaja tuonut propin maailmaan. Varmista jokaisesta saapuvasta `MSG_RESULT`-viestistä, että lähettäjä vastaa kutsun `Prop.GetCurrentProp().GetSpawner()` palauttamaa pelaajaa. Jos minkä tahansa tilaa muuttavan viestin lähettäjä jätetään tarkistamatta, muut pelaajat voivat muuttaa tilaa. Tarkista myös viestin sisältö. Käsittelijä hylkää alueen `1..sides` ulkopuoliset silmäluvut. `Reliable` sopii heittojen kaltaisten yksittäisten tapahtumien lähetystyypiksi. Pelaaja käynnistää heiton, joten lähetä tulos vain kerran heittoa kohti, ilman lähetystä jokaisessa `Update`-kutsussa. Osoita vastaus vain pyynnön lähettäjälle lausekkeella `new short[] { sender.GetNetworkId() }`.

`Prop.Destroy()` toimii vain propin maailmaan tuoneen pelaajan peliasiakkaalla. Katsojan peliasiakkaalla kutsu aiheuttaa poikkeuksen.

Huomioi metodin `Random.Range` rajat. Kokonaislukuylikuormituksessa alaraja `min` sisältyy tulosalueeseen ja yläraja `max` jää sen ulkopuolelle. `Random.Range(1, 7)` palauttaa siis luvun väliltä 1 ja 6, minkä vuoksi esimerkissä käytetään ylärajaa `sides + 1`.

## Tarkistin [#validator]

Liitä skripti [tarkistimeen](../../validator.mdx) ja valitse kontekstiksi Prop. Skripti läpäisee myös World-kontekstin tarkistuksen, koska se ei käytä vain maailmoissa toimivia rajapintoja.

## Laajennusideoita [#extending-it]

| Laajennus | Toteutus |
| --- | --- |
| Usean nopan heitto | Heitä N noppaa ja lähetä tulokset `byte[]`-taulukkona. `BufferWriter.Write(byte[])` lisää pituustiedon automaattisesti. |
| Fysikaalinen noppa | Korvaa napsauttamalla tehtävä heitto fyysisellä nopalla ja lue ylöspäin osoittava tahko nopan pysähdyttyä. |
| Heittoanimaatio | Vaihtele näytöllä näkyvää silmälukua 200 ms:n ajan ennen tuloksen näyttämistä. |
| Heittohistoria | Säilytä 10 uusinta tulosta rengaspuskurissa ja näytä ne toisessa tekstikentässä. |

## Koko lähdekoodi [#full-source]

Skripti on tarkoitettu propiin. Lataa se halutessasi tiedostona [/assets/examples/prop/DiceRoller.cs](/assets/examples/prop/DiceRoller.cs).

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class DiceRoller : WasmBehaviour
{
    public TextMeshProUGUI faceLabel;
    public TextMeshProUGUI statusLabel;
    public int sides = 6;

    [WasmSerialized] private int lastRoll = 0;

    private const byte MSG_RESULT = 1;
    private const byte MSG_REQUEST = 2;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        Refresh();
        // A viewer whose copy of the prop just loaded asks the spawner for the current face.
        if (!IsSpawner()) RequestState();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    // Called from a Unity Button.onClick on the prop.
    [ExternallyVisible]
    public void Roll()
    {
        if (!IsSpawner()) { SetStatus("only the spawner can roll"); return; }
        int face = UnityEngine.Random.Range(1, Mathf.Max(2, sides + 1));
        ApplyResult(face);
        SendResult(face, null);
    }

    private void ApplyResult(int face)
    {
        lastRoll = face;
        Refresh();
        SetStatus($"rolled {face}");
    }

    private void SendResult(int face, short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_RESULT);
        w.Write(face);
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
            if (IsSpawner() && lastRoll > 0) SendResult(lastRoll, new short[] { sender.GetNetworkId() });
            return;
        }

        if (tag != MSG_RESULT) return;

        // Accept results only from the prop's spawner.
        Player spawner = GetSpawner();
        if (spawner == null || sender != spawner) return;

        r.Read(out int face);
        if (face < 1 || face > sides) return;
        ApplyResult(face);
    }

    private static Player GetSpawner()
    {
        Prop current = Prop.GetCurrentProp();
        return current != null ? current.GetSpawner() : null;
    }

    private bool IsSpawner()
    {
        // Ownership context is "Self" on the spawner's client for prop VMs.
        return WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
    }

    private void Refresh()
    {
        if (faceLabel != null) faceLabel.text = lastRoll > 0 ? $"{lastRoll}" : "-";
    }

    private void SetStatus(string s)
    {
        if (statusLabel != null) statusLabel.text = s;
    }
}
```

## Aiheesta lisää [#related]

Prop-skriptien mahdollisuudet kuvataan sivulla [Propien WASM-esimerkit](/wasm/examples/prop/) ja tapahtumien allekirjoitukset sivulla [Tapahtumat](../../events.md#prop-events). Sivulla [Verkkoliikenne](../../networking.md) käsitellään lähetystyyppiä `SendType` ja viestien osoittamista.
