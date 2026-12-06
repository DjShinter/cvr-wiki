---
title: "Prop: Terningkast"
description: Bare spilleren som satte ut terningen, kan kaste den, og alle i instansen ser det samme resultatet.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "4611e5432470"
---

Proppen er en terning med valgfritt antall sider. Eksemplet viser med lite kode hvordan alle kan se samme tilstand for en prop. Bare spilleren som satte ut terningen, kan kaste den. Skriptet sender resultatet med `Reliable`, og hver klient godtar bare meldinger fra spilleren som satte ut terningen. En klient som laster inn proppen senere, ber den spilleren om å oppgi hvilken side som vender opp. Skriptet sjekker om den lokale spilleren satte ut terningen, med `WasmUtils.GetOwnerContext()`.

## Sceneoppsett på proppens rotobjekt [#scene-setup-prop-root]

Bruk et GameObject med en `DiceRoller`-komponent som rotobjekt for proppen. Legg til en `TextMeshProUGUI`-komponent på et underordnet objekt, og koble den til `faceLabel` for å vise kastresultatet. Legg eventuelt til et TMP-tekstfelt for tilbakemeldinger i `statusLabel`.

Legg til en `Button`-komponent og koble `OnClick ()` til `Roll()`, eller bruk en `CVRInteractable`-komponent med en `MethodCall`-operasjon som gjør samme kall. Metoden `Roll` er `public` og merket med `[ExternallyVisible]`, som kreves for at UnityEvent skal kunne kalle metoden i WASM. Se [Omkobling av Unity-hendelser](../../unity-events-rewiring.md).

## Sentrale deler av koden [#code-highlights]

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

Koden bruker det fullstendige navnet `UnityEngine.Random` fordi `using System;` også gjør `System.Random` tilgjengelig i samme virkeområde.

## Meldingsprotokoll [#message-protocol]

| Meldingskode | Navn | Fra og til | Meldingsinnhold |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | Fra spilleren som satte ut terningen, til alle eller bare til den som ba om resultatet | Kastresultatet som `int` |
| 2 | `MSG_REQUEST` | Fra en klient som ser proppen, til spilleren som satte den ut | Uten innhold |

## Styringsrett over terningen [#why-spawner-authoritative]

Selv om proppen finnes i scenen på alle klienter som ser den, skal bare spilleren som satte den ut, kunne endre tilstanden. Hvis hver klient kastet terningen for seg, ville spillerne sett forskjellige tall. Når spilleren som satte ut terningen, står for kastet og sender resultatet til alle, får alle samme resultat. Mottakerne sjekker avsenderen for å hindre at andre spillere forfalsker et kast.

## Synkronisering ved senere innlasting [#late-viewer-re-sync]

Når en spiller kommer inn i instansen etter et kast, laster klienten inn proppen senere enn spilleren som satte den ut. Den opprinnelige meldingen er da sendt før den nye klientens virtuelle maskin er opprettet. Derfor ber den nye klienten selv om resultatet. I `Start` sender en klient som ikke satte ut terningen, `MSG_REQUEST` til nettverks-ID-en til spilleren som satte den ut. Den spillerens klient svarer med `MSG_RESULT` bare til avsenderen. Siden forespørselen kommer fra den virtuelle maskinen som skal ta imot svaret, kan den først komme frem når mottakeren er klar.

## Praktiske råd og vanlige feil [#tips-and-common-mistakes]

Sjekk med `WasmUtils.GetOwnerContext()` om den lokale spilleren satte ut terningen, og kontroller avsenderen av hver `MSG_RESULT` mot `Prop.GetCurrentProp().GetSpawner()`. Hvis én melding får endre tilstanden uten avsenderkontroll, kan andre spillere endre den. Kontroller også meldingsinnholdet. Hendelsesbehandleren forkaster kastresultater utenfor `1..sides`. Bruk `Reliable` for enkelthendelser som terningkast. Kastet utløses av spilleren, så send bare når et kast faktisk skjer, og send én melding per kast. Unngå å sende ved hver `Update`. Bruk `new short[] { sender.GetNetworkId() }` når du svarer på en forespørsel, slik at svaret bare går til den som spurte.

Bare den virtuelle maskinen til spilleren som satte ut terningen, kan kalle `prop.Destroy()`. Kallet krever eierkonteksten `Self` og kaster derfor et unntak på klienter som bare ser proppen.

I den overlastede varianten av `Random.Range` for heltall er `min` med i intervallet, mens `max` er den første verdien utenfor. Kallet `Random.Range(1, 7)` gir dermed tall fra 1 til 6, og derfor bruker eksemplet `sides + 1` som øvre grense.

## Validering [#validator]

Lim inn `DiceRoller.cs` i [validatoren](../../validator.mdx) og velg konteksten **Prop**. Skriptet trenger ingen bindinger som er forbeholdt verdener, så validatoren godtar det også med **World**.

## Mulige utvidelser [#extending-it]

| Utvidelse | Fremgangsmåte |
| --- | --- |
| Flere terninger | Kast N terninger og send resultatene som en tabell av typen `byte[]`. `BufferWriter.Write(byte[])` skriver også lengden. |
| Terning med fysikk | La kastet skje med en fysisk terning, og les av siden som vender opp når terningen ligger stille. |
| Animasjon før kastresultatet | La tekstfeltet vise tallene etter tur i 200 ms før du viser kastresultatet. |
| Kasthistorikk | Lagre de ti siste kastresultatene i en ringbuffer og vis dem i et ekstra tekstfelt. |

## Full kildekode [#full-source]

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

## Videre lesning [#related]

[Eksempler for propper](/wasm/examples/prop/) gir en oversikt over hva propskript kan gjøre. [Hendelser](../../events.md#prop-events) viser signaturene til hendelser for propper, mens [Nettverk](../../networking.md) forklarer `SendType` og hvordan meldinger adresseres.
