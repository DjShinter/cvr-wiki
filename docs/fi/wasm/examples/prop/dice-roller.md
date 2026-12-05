---
title: "Esine: Nopanheitin"
description: Vain esineen maailmaan tuonut pelaaja voi heittää noppaa, ja kaikki instanssin pelaajat näkevät saman tuloksen.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "4611e5432470"
---

Tässä esineessä voit valita nopan tahkojen määrän. Esimerkki näyttää, miten pidät esineen tilan samana kaikille. Vain esineen maailmaan tuonut pelaaja voi heittää noppaa. Skripti lähettää tulokset lähetystyypillä `Reliable`, ja jokainen katsoja hyväksyy viestin vain esineen maailmaan tuoneelta pelaajalta. Jos esine latautuu katsojalle myöhemmin, tämän skripti pyytää senhetkisen silmäluvun samalta pelaajalta. Skripti tunnistaa esineen maailmaan tuoneen pelaajan kutsulla `WasmUtils.GetOwnerContext()`.

## Skeneasetukset esineen juuriobjektissa

Tarvitset esineen GameObject-juuriobjektin, jossa on `DiceRoller`-komponentti. Lisää lapsiobjektiin `TextMeshProUGUI` ja kytke se kenttään `faceLabel`, jotta heiton tulos näkyy. Voit kytkeä kenttään `statusLabel` toisen TMP-komponentin palautetta varten.

Lisää `Button`, jonka `OnClick ()` kutsuu metodia `Roll()`. Voit myös käyttää `CVRInteractable`-komponentin `MethodCall`-operaatiota samaan kutsuun. UnityEventin kohdemetodilla `Roll` pitää olla määreet `public` ja `[ExternallyVisible]`. [Unity-tapahtumien uudelleenkytkentä](../../unity-events-rewiring.md) kertoo, miksi.

## Keskeiset koodikohdat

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

`UnityEngine.Random` on kirjoitettu kokonaan, koska `using System;` tuo myös tyypin `System.Random` näkyviin.

## Viestiprotokolla

| Viestitunniste | Nimi | Lähettäjä ja vastaanottaja | Viestin sisältö |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | Esineen maailmaan tuoneelta pelaajalta kaikille tai yhdelle pyytäjälle | Silmäluku tyyppinä `int` |
| 2 | `MSG_REQUEST` | Katsojalta esineen maailmaan tuoneelle pelaajalle | Tyhjä |

## Miksi esineen maailmaan tuonut pelaaja ohjaa tilaa

Esine on jokaisen katsojan skenessä, mutta sen tilaa saa muuttaa vain pelaaja, joka toi sen maailmaan. Jos jokainen peliasiakas heittäisi noppaa itse, pelaajat näkisivät eri lukuja. Kun esineen tuoja heittää ja lähettää tuloksen kaikille, kaikki näkevät saman silmäluvun. Lähettäjän tarkistus estää muita pelaajia väärentämästä heittoa.

## Tilan synkronointi myöhemmin saapuville katsojille

Heiton jälkeen instanssiin liittyvälle katsojalle esine latautuu myöhemmin kuin sen tuoneelle pelaajalle. Tulosviesti on jo lähetetty ennen kuin katsojan virtuaalikone käynnistyy. Kun esine latautuu katsojalla, `Start` lähettää viestin `MSG_REQUEST` esineen maailmaan tuoneen pelaajan verkkotunnisteeseen. Tämä vastaa viestillä `MSG_RESULT` vain pyynnön lähettäjälle. Pyyntö lähtee katsojan omasta virtuaalikoneesta, joten se on silloin jo valmis vastaanottamaan vastauksen.

## Vinkit ja tavalliset virheet

Tarkista esineen maailmaan tuonut pelaaja kutsulla `WasmUtils.GetOwnerContext()`. Vertaa jokaisen saapuvan `MSG_RESULT`-viestin lähettäjää kutsun `Prop.GetCurrentProp().GetSpawner()` tulokseen. Jos jätät tarkistuksen väliin yhdessäkin tilaa muuttavassa viestissä, muut pelaajat voivat muuttaa tilaa. Tarkista myös viestin sisältö. Käsittelijä hylkää silmäluvut alueen `1..sides` ulkopuolelta. Käytä yksittäisille tapahtumille, kuten heitoille, lähetystyyppiä `Reliable`. Lähetä viesti kerran heittoa kohti, sillä heitto käynnistyy pelaajan toiminnasta. Metodia `Update` ei tarvita lähettämiseen. Osoita vastaus vain pyytäjälle lausekkeella `new short[] { sender.GetNetworkId() }`.

`prop.Destroy()` vaatii omistajakontekstin `Self`. Vain esineen maailmaan tuoneen pelaajan virtuaalikone saa kutsua sitä. Katsojan peliasiakkaalla kutsu aiheuttaa poikkeuksen.

Huomioi metodin `Random.Range` rajat. Kokonaislukuylikuormassa `min` kuuluu alueeseen ja `max` jää sen ulkopuolelle. Kutsu `Random.Range(1, 7)` palauttaa jonkin luvuista 1, 2, 3, 4, 5 tai 6, joten esimerkissä yläraja on `sides + 1`.

## Tarkistin

Liitä `DiceRoller.cs` [tarkistimeen](../../validator.mdx) ja valitse kontekstiksi **Prop**. Skripti läpäisee myös **World**-tarkistuksen, koska se toimii samoilla sidonnoilla kummassakin kontekstissa.

## Jatkoideoita

| Laajennus | Toteutus |
| --- | --- |
| Usean nopan heitto | Heitä N noppaa ja lähetä tulokset `byte[]`-taulukkona. `BufferWriter.Write(byte[])` lisää pituuden automaattisesti. |
| Fysiikalla toimiva noppa | Korvaa painikkeen heitto fyysisellä nopalla ja lue ylöspäin osoittava tahko, kun noppa pysähtyy. |
| Heittoanimaatio | Vaihda näytöllä näkyvää silmälukua 200 ms:n ajan ja näytä sitten tulos. |
| Heittohistoria | Pidä 10 viimeisintä tulosta rengaspuskurissa ja näytä ne toisessa tekstikentässä. |

## Koko lähdekoodi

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

## Katso myös

[Esineen kontekstiesimerkit](/wasm/examples/prop/) kertoo esineskriptien mahdollisuuksista. [Tapahtumat](../../events.md#prop-events) kuvaa esineiden tapahtumien allekirjoitukset, ja [Verkkoliikenne](../../networking.md) käsittelee `SendType`-arvoja ja viestien osoittamista.
