---
title: "Rekvisitt: Terningkast"
description: Bare spilleren som satte ut terningen, kan kaste den. Alle i instansen ser samme resultat.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "4611e5432470"
---

Denne terningen har et valgfritt antall sider og viser hvordan du holder tilstanden til en rekvisitt lik for alle. Bare spilleren som satte ut terningen, kan kaste den. Resultatet sendes med `Reliable`, og de andre klientene godtar bare meldingen hvis den kommer fra den spilleren. En klient som laster inn terningen senere, spør spilleren hvilken side som ligger opp. Skriptet bruker `WasmUtils.GetOwnerContext()` for å sjekke hvem som satte ut terningen.

## Sceneoppsett på rekvisittroten

Du trenger et GameObject som rot for rekvisitten, med en `DiceRoller`-komponent. Legg til et underobjekt med `TextMeshProUGUI` for `faceLabel`, som viser tallet du kastet. Hvis du vil vise statusmeldinger, kan du også legge til et TMP-tekstfelt for `statusLabel`.

Legg til en `Button` og koble `OnClick ()` til `Roll()`, eller bruk en `CVRInteractable` med en `MethodCall`-operasjon som gjør kallet. `Roll` er `public` og merket med `[ExternallyVisible]`, slik metoder som kalles fra UnityEvent må være ([Omkobling av Unity-hendelser](../../unity-events-rewiring.md) forklarer hvorfor).

## Utdrag fra koden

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

`UnityEngine.Random` er skrevet fullt ut fordi `using System;` også gjør `System.Random` tilgjengelig i samme virkeområde.

## Meldingsprotokoll

| Meldingskode | Navn | Fra og til | Meldingsinnhold |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | Fra spilleren som satte ut terningen, til alle eller til den som spurte | Tallet på terningen som `int` |
| 2 | `MSG_REQUEST` | Fra en annen klient til spilleren som satte ut terningen | Tomt |

## Hvorfor bare én spiller styrer terningen

Rekvisitten finnes i scenen på hver klient, men bare spilleren som satte den ut, skal endre tilstanden. Hvis hver klient kastet sin egen terning, kunne spillerne sett forskjellige tall. Når den som satte ut terningen, kaster og sender resultatet til alle, ser alle det samme tallet. Ved å sjekke avsenderen ved mottak hindrer du andre spillere i å forfalske et kast.

## Synkronisering for spillere som kommer senere

Når en spiller kommer inn i instansen etter et kast, ble resultatet sendt før spillerens virtuelle maskin fantes. La klienten spørre om resultatet når den er klar. I `Start` sender en klient som ikke satte ut terningen, `MSG_REQUEST` til nettverks-ID-en til spilleren som gjorde det. Svaret, `MSG_RESULT`, sendes bare til klienten som spurte. Siden forespørselen kommer fra den virtuelle maskinen som skal motta svaret, vet du at den allerede er i gang.

## Tips og vanlige feil

Bruk `WasmUtils.GetOwnerContext()` for å sjekke om du satte ut terningen. For hver mottatt `MSG_RESULT` sjekker du avsenderen mot `Prop.GetCurrentProp().GetSpawner()`. Hopper du over sjekken for en melding som endrer tilstanden, kan andre spillere endre den. Sjekk også hva meldingen inneholder. Behandleren forkaster tall utenfor `1..sides`. Bruk `Reliable` for enkelthendelser som terningkast. Spilleren utløser selv kastet, så send én gang per kast. Du trenger ikke sende ved hver `Update`. Når du svarer på en forespørsel, adresserer du svaret med `new short[] { sender.GetNetworkId() }` slik at bare avsenderen får det.

`prop.Destroy()` krever eierkonteksten `Self`. Kallet kaster derfor et unntak på andre klienter. Bare den virtuelle maskinen til spilleren som satte ut terningen, kan gjøre kallet.

Pass på grensene for `Random.Range`. Heltallsoverlastingen tar med `min` og utelater `max`, så `Random.Range(1, 7)` gir tall fra 1 til 6. Derfor bruker eksemplet `sides + 1`.

## Validator

Lim inn `DiceRoller.cs` i [validatoren](../../validator.mdx) og velg konteksten **Prop**. Skriptet bruker ingen kall som er forbeholdt verdener, så det går også gjennom med **World**.

## Bygg videre

| Utvidelse | Slik gjør du det |
| --- | --- |
| Kast flere terninger | Kast N terninger og send resultatene som en `byte[]`. `BufferWriter.Write(byte[])` legger til lengden for deg. |
| Terning med fysikk | La spilleren kaste en fysisk terning og les av siden som vender opp når den ligger stille. |
| Animasjon ved kast | Bla gjennom tallene i tekstfeltet i 200 ms før du viser resultatet. |
| Tidligere kast | Behold de ti siste resultatene i en ringbuffer og vis dem i et eget tekstfelt. |

## Full kildekode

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

## Relatert

[Eksempler for rekvisitter](/wasm/examples/prop/) gir en oversikt over hva rekvisittskript kan gjøre, [Hendelser](../../events.md#prop-events) viser signaturene til rekvisitthendelsene, og [Nettverk](../../networking.md) forklarer `SendType` og adressering.
