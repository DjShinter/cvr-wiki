---
title: "Prop: Terningkast"
description: En terningprop der spilleren som satte den ut, kaster terningen, og alle i instansen ser samme resultat.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "791d921ed5c1"
---

Denne proppen er en terning med valgfritt antall sider. Eksemplet viser med lite kode hvordan en prop kan ha samme tilstand for alle. Bare spilleren som satte ut terningen, kan kaste den. Skriptet sender resultatet i en `Reliable`-melding, og hver kopi godtar bare kastresultater fra spilleren som satte ut proppen. Andre klienter som laster inn terningen senere, ber denne spilleren om å oppgi hvilken side som vender opp.

## Sceneoppsett [#scene-setup]

1. Opprett proppens rotobjekt med en `CVR Spawnable`-komponent og legg til komponenten `DiceRoller`.
2. Legg til en `Canvas` i verdenskoordinater under rotobjektet med en `TextMeshProUGUI` for kastresultatet, og dra den inn i `Face Label`. Et ekstra tekstfelt for `Status Label` er valgfritt.
3. Angi `Sides` (standardverdi `6`).
4. Gi spilleren en måte å kaste terningen på. Bruk en `Button` på Canvas med On Click () koblet til `Roll()`, eller en `CVR Interactable` på en collider med en handling der operasjonen Method Call kaller `DiceRoller.Roll`. `Roll` er `public` og merket med `[ExternallyVisible]`, som begge er påkrevd ([Omkobling av Unity-hendelser](../../unity-events-rewiring.md) forklarer hvorfor).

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
| 1 | `MSG_RESULT` | Fra spilleren som satte ut terningen, til alle eller til én som ba om resultatet | Kastresultatet som `int` |
| 2 | `MSG_REQUEST` | Fra en klient som ser proppen, til spilleren som satte den ut | Uten innhold |

## Styringsrett over terningen [#why-the-spawner-decides]

Proppen finnes i scenen på hver klient som ser den, men bare spilleren som satte den ut, skal endre tilstanden. Hvis hver klient kastet terningen på egen hånd, ville alle sett forskjellige tall. Når bare spilleren som satte ut terningen, kaster og sender resultatet, ser alle det samme. Avsenderkontroll ved mottak hindrer andre spillere i å forfalske kast. Spillet angir hvem som har sendt meldingen, uavhengig av meldingsinnholdet, så avsenderen er til å stole på.

## Synkronisering ved senere innlasting [#late-viewers]

Når en spiller blir med i instansen etter et kast, lastes proppen inn på spillerens klient etter at meldingen er sendt. Klienten ber derfor selv om resultatet når den er klar. I `Start` sender en kopi som kjører hos en annen spiller enn den som satte ut proppen, `MSG_REQUEST` til nettverks-ID-en til spilleren som satte den ut. Den spillerens klient svarer med `MSG_RESULT` adressert bare til avsenderen. Siden forespørselen kommer fra kopien som ber om resultatet, kan den først komme frem når denne kopien kjører.

## Tilgjengelige innholdstyper [#where-it-works]

Skriptet er skrevet for en prop. Det bruker ingen funksjoner som er forbeholdt verdener, og kan derfor også bygges og kjøres i en verden. Der returnerer imidlertid `WasmUtils.GetOwnerContext()` verdien `Any`, `IsSpawner()` er false på alle klienter, og ingen kan kaste terningen før du erstatter kontrollen av hvem som satte ut proppen, med en egen løsning for styringsrett som i [06. Nettverkssynkronisert teller](../06-networked-counter.md). På en avatar fungerer det ikke i gjeldende spillbuild ([Eksempler for avatarer](../avatar/index.md)). På en prop kjører det bare hos spillere der innholdsfilteret Scripts tillater proppens skript, som standard spilleren som satte ut proppen og vennene til denne spilleren. Alle andre ser terningen uten skriptet og får aldri se et kastresultat.

## Testing [#test-it]

Build & Test setter ikke ut propper i gjeldende spillbuild (ChilloutVR viser «Loading local test prop», men ingenting dukker opp), så last opp proppen. Det holder å sette den ut på egen klient for å kontrollere at kastet fungerer. For å teste synkroniseringen må du bli med i samme instans fra en ekstra klient der spilleren er vennen din, eller der filteret Scripts for propper er satt til Show. Ellers har denne klienten ingen kopi av skriptet.

1. Sett ut terningen på den første klienten og kast den. Begge klientene skal vise samme resultat.
2. Kast fra den andre klienten. Statuslinjen viser «only the spawner can roll», og ingenting endres.
3. La den andre klienten bli med i instansen på nytt. Kopien skal vise det siste kastresultatet rett etter innlasting.

## Praktiske råd og vanlige feil [#tips-and-common-mistakes]

Sjekk hvem som satte ut proppen med `WasmUtils.GetOwnerContext()`, og kontroller avsenderen av hver innkommende `MSG_RESULT` mot `Prop.GetCurrentProp().GetSpawner()`. Hvis en melding som endrer tilstanden, slipper gjennom uten denne kontrollen, kan andre spillere endre den. Kontroller også meldingsinnholdet. Hendelsesbehandleren forkaster kastresultater utenfor `1..sides`. `Reliable` passer til enkelthendelser som terningkast. Spilleren utløser kastet, så send én melding per kast og unngå å sende ved hver `Update`. Når du svarer på en forespørsel, adresser svaret med `new short[] { sender.GetNetworkId() }` slik at det bare går til den som spurte.

`Prop.Destroy()` fungerer bare på klienten til spilleren som satte ut proppen. På andre klienter som ser proppen, kaster kallet et unntak.

Pass på grensene for `Random.Range`. Den overlastede varianten for heltall inkluderer `min` og ekskluderer `max`. Dermed returnerer `Random.Range(1, 7)` tall fra 1 til 6, og det er grunnen til at eksemplet bruker `sides + 1`.

## Validering [#validator]

Lim inn skriptet i [validatoren](../../validator.mdx) og velg konteksten Prop. Skriptet bruker ingen funksjoner som er forbeholdt verdener, så det godkjennes også med World.

## Mulige utvidelser [#extending-it]

| Utvidelse | Fremgangsmåte |
| --- | --- |
| Flere terninger | Kast N terninger og send resultatene som en `byte[]`. `BufferWriter.Write(byte[])` legger til lengden automatisk. |
| Terning med fysikk | Bytt ut kast ved klikk med en fysisk terning og les av siden som vender opp når terningen ligger stille. |
| Animasjon før kastresultatet | Vis tallene etter tur i tekstfeltet i 200 ms før resultatet vises. |
| Kasthistorikk | Behold de siste ti resultatene i en ringbuffer og vis dem i et ekstra tekstfelt. |

## Full kildekode [#full-source]

Skriptet er for en prop. Det kan også lastes ned som [/assets/examples/prop/DiceRoller.cs](/assets/examples/prop/DiceRoller.cs).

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

[Eksempler for propper](/wasm/examples/prop/) gir en oversikt over mulighetene, [Hendelser](../../events.md#prop-events) viser signaturene for prophendelser, og [Nettverk](../../networking.md) forklarer `SendType` og adressering av meldinger.
