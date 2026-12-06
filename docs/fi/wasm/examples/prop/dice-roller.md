---
title: Nopanheitin (prop)
description: Nopanheitin on prop, jolla noppaa voi heittää vain sen maailmaan tuonut pelaaja. Kaikki instanssin pelaajat näkevät saman tuloksen.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "4611e5432470"
---

Nopanheittimen tahkojen määrää voi säätää. Esimerkki havainnollistaa, miten propin tila pidetään samana kaikille pelaajille. Noppaa voi heittää vain propin maailmaan tuonut pelaaja, jonka skripti lähettää tuloksen lähetystyypillä `Reliable`. Muiden pelaajien peliasiakkaat hyväksyvät tulosviestin vain tältä pelaajalta. Kun prop latautuu toiselle pelaajalle myöhemmin, tämän peliasiakas pyytää samalta pelaajalta senhetkisen silmäluvun. Skripti tarkistaa kutsulla `WasmUtils.GetOwnerContext()`, onko paikallinen pelaaja tuonut propin maailmaan.

## Propin asetukset skenessä [#scene-setup-prop-root]

Lisää `DiceRoller`-komponentti propin juuriobjektina toimivaan GameObjectiin. Lisää lapsiobjektiin `TextMeshProUGUI` ja kytke se kenttään `faceLabel` näyttämään heitetty silmäluku. Palautetta varten kenttään `statusLabel` voi kytkeä toisen TMP-komponentin.

Lisää `Button` ja kytke sen `OnClick ()` -tapahtuma kutsumaan metodia `Roll()`, tai tee sama kytkentä `CVRInteractable`-komponentin `MethodCall`-operaatiolla. Jotta UnityEvent voi kutsua metodia `Roll`, metodin on oltava `public` ja sillä on oltava attribuutti `[ExternallyVisible]`. Vaatimuksen tausta kuvataan sivulla [Unity-tapahtumien uudelleenkytkentä](../../unity-events-rewiring.md).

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

Esimerkissä käytetään tyypin koko nimeä `UnityEngine.Random`, sillä `using System;` tuo myös tyypin `System.Random` näkyviin.

## Viestiprotokolla [#message-protocol]

| Viestitunniste | Nimi | Lähettäjä ja vastaanottaja | Viestin sisältö |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | Esineen maailmaan tuoneelta pelaajalta kaikille tai yhdelle pyytäjälle | Silmäluku tyyppinä `int` |
| 2 | `MSG_REQUEST` | Katsojalta esineen maailmaan tuoneelle pelaajalle | Tyhjä |

## Propin tilan ohjausvastuu [#why-spawner-authoritative]

Prop latautuu kaikkien sitä katsovien pelaajien skeneen, mutta sen tilaa kuuluu muuttaa vain propin maailmaan tuoneen pelaajan peliasiakkaalla. Jos jokainen peliasiakas heittäisi noppaa erikseen, tulokset vaihtelisivat pelaajasta toiseen. Kaikki näkevät saman silmäluvun, kun vain propin maailmaan tuonut pelaaja heittää noppaa ja lähettää tuloksen kaikille. Vastaanottavat peliasiakkaat tarkistavat tulosviestin lähettäjän, jotta muut pelaajat eivät voi väärentää heittotulosta.

## Tilan synkronointi myöhemmin liittyville pelaajille [#late-viewer-re-sync]

Heiton jälkeen instanssiin liittyvälle pelaajalle prop latautuu vasta, kun propin maailmaan tuonut pelaaja on jo lähettänyt tulosviestin. Liittyneen pelaajan skripti pyytää siksi silmäluvun itse. Jos paikallinen pelaaja ei tuonut propia maailmaan, `Start` osoittaa `MSG_REQUEST`-viestin propin maailmaan tuoneelle pelaajalle tämän verkkotunnisteen perusteella. Tämä vastaa viestillä `MSG_RESULT` vain pyynnön lähettäjälle. Koska pyyntö lähtee liittyneen pelaajan omasta virtuaalikoneesta, vastaus voi saapua vasta, kun virtuaalikone on valmis ottamaan sen vastaan.

## Toteutusohjeet ja tavalliset virheet [#tips-and-common-mistakes]

Tarkista kutsulla `WasmUtils.GetOwnerContext()`, onko paikallinen pelaaja tuonut propin maailmaan. Varmista jokaisesta saapuvasta `MSG_RESULT`-viestistä, että lähettäjä on kutsun `Prop.GetCurrentProp().GetSpawner()` palauttama pelaaja. Jos yksikin tilaa muuttava viesti hyväksytään tarkistamatta lähettäjää, muut pelaajat voivat muuttaa propin tilaa. Tarkista myös viestin sisältö siten, että käsittelijä hylkää alueen `1..sides` ulkopuoliset silmäluvut.

Käytä heittojen kaltaisiin yksittäisiin tapahtumiin lähetystyyppiä `Reliable`. Koska pelaaja käynnistää heiton, riittää, että tulosviesti lähetetään kerran heittoa kohti. Jätä lähetys pois joka ruudulla suoritettavasta metodista `Update`. Osoita vastaus vain pyynnön lähettäjälle lausekkeella `new short[] { sender.GetNetworkId() }`.

Kutsu `prop.Destroy()` edellyttää omistajakontekstia `Self`, joten vain propin maailmaan tuoneen pelaajan virtuaalikone saa tehdä kutsun. Muiden pelaajien peliasiakkailla kutsu aiheuttaa poikkeuksen.

Tarkista metodin `Random.Range` rajat. Kokonaisluvuilla alaraja `min` kuuluu tulosalueeseen ja yläraja `max` jää sen ulkopuolelle. Esimerkiksi `Random.Range(1, 7)` palauttaa luvun yhdestä kuuteen, joten esimerkin yläraja on `sides + 1`.

## Tarkistin [#validator]

Liitä tiedosto `DiceRoller.cs` [tarkistimeen](../../validator.mdx) ja valitse tarkistuskontekstiksi **Prop**. Koska skripti ei käytä vain maailmoille sidottuja toimintoja, se läpäisee myös **World**-kontekstin tarkistuksen.

## Laajennusideoita [#extending-it]

| Laajennus | Toteutus |
| --- | --- |
| Usean nopan heitto | Heitä N noppaa ja lähetä tulokset `byte[]`-taulukkona. `BufferWriter.Write(byte[])` lisää pituuden automaattisesti. |
| Fysiikalla toimiva noppa | Korvaa painikkeen heitto fyysisellä nopalla ja lue ylöspäin osoittava tahko, kun noppa pysähtyy. |
| Heittoanimaatio | Vaihda näytöllä näkyvää silmälukua 200 ms:n ajan ja näytä sitten tulos. |
| Heittohistoria | Pidä 10 viimeisintä tulosta rengaspuskurissa ja näytä ne toisessa tekstikentässä. |

## Koko lähdekoodi [#full-source]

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

Propin skriptien mahdollisuuksia käsitellään sivulla [Propien WASM-esimerkit](/wasm/examples/prop/), ja propien tapahtumien allekirjoitukset löytyvät sivulta [Tapahtumat](../../events.md#prop-events). Lähetystyypin `SendType` arvot ja viestien osoittaminen kuvataan sivulla [Verkkoliikenne](../../networking.md).
