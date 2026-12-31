---
title: "Prop: Terningekast"
description: En prop til terningekast, hvor spilleren, der spawnede proppen, kaster terningen, og alle i instansen ser samme resultat.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "791d921ed5c1"
---

Eksemplet er en terning med et valgfrit antal sider og viser, hvordan en props tilstand kan holdes ens for alle. Kun spilleren, der spawnede proppen, kan kaste terningen. Resultatet sendes som en `Reliable`-besked, og hver kopi accepterer kun resultater fra spilleren, der spawnede proppen. Når en anden spillers kopi af proppen indlæses senere, beder den denne spiller om det aktuelle terningetal.

## Sceneopsætning [#scene-setup]

1. Opret proppens rodobjekt med en `CVR Spawnable`-komponent, og tilføj komponenten `DiceRoller`.
2. Tilføj et `Canvas` i verdensrummet under rodobjektet med en `TextMeshProUGUI` til terningetallet, og træk komponenten ind i `Face Label`. Et ekstra tekstfelt til `Status Label` er valgfrit.
3. Indstil `Sides` (standardværdien er `6`).
4. Giv spilleren mulighed for at kaste terningen med en `Button` på Canvas, hvis On Click () kalder `Roll()`, eller en `CVR Interactable` på en collider med en handling, hvis Method Call-operation kalder `DiceRoller.Roll`. `Roll` er både `public` og `[ExternallyVisible]`, hvilket begge komponenter kræver (siden om [omlægning af Unity-hændelser](../../unity-events-rewiring.md) forklarer hvorfor).

## Centrale dele af koden [#code-highlights]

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

`UnityEngine.Random` skrives med det fulde navn, fordi `using System;` også gør `System.Random` tilgængelig.

## Beskedprotokol [#message-protocol]

| Mærke | Navn | Fra, til | Nyttedata |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | Fra spilleren, der spawnede proppen, til alle eller til én spiller, der har bedt om resultatet | Terningetal som `int` |
| 2 | `MSG_REQUEST` | Fra en anden spiller til spilleren, der spawnede proppen | Ingen |

## Styring af terningekastet [#why-the-spawner-decides]

Proppen findes i scenen hos alle spillere, der ser den, men kun spilleren, der spawnede den, bør ændre dens tilstand. Hvis hver klient kastede terningen selv, ville alle se forskellige tal. Når kun spilleren, der spawnede proppen, kaster terningen og sender resultatet, ser alle det samme. Kontrollen af afsenderen ved modtagelsen forhindrer andre spillere i at forfalske et kast. Spillet angiver beskedens afsender uafhængigt af beskedens indhold, så scriptet kan stole på afsenderen.

## Spillere, der kommer senere [#late-viewers]

Når en spiller tilslutter sig instansen efter et kast, indlæser klienten proppen senere end klienten hos spilleren, der spawnede den. Resultatet er derfor allerede sendt, før kopien findes. Den nye spillers klient beder selv om resultatet, så afsenderen ikke skal gætte på, hvornår kopien er klar. I `Start` sender en kopi på en anden spillers klient `MSG_REQUEST` til netværks-id'et for spilleren, der spawnede proppen. Denne svarer med `MSG_RESULT` adresseret udelukkende til afsenderen af anmodningen. Fordi anmodningen sendes fra spillerens egen kopi, kan den først ankomme, når kopien kører.

## Tilgængelige kontekster [#where-it-works]

Scriptet er skrevet til en prop. Det bruger ingen funktioner, der er forbeholdt verdener, og kan derfor også bygges og køres i en verden. Her returnerer `WasmUtils.GetOwnerContext()` dog `Any`, så `IsSpawner()` er false på alle klienter. Ingen kan kaste terningen, før du erstatter kontrollen af, hvem der spawnede proppen, med din egen styring som i [06: Netværkssynkroniseret tæller](../06-networked-counter.md). På en avatar virker scriptet ikke i det aktuelle klientbuild (se [WASM-eksempler i avatarkontekst](../avatar/index.md)). På en prop kører scriptet kun hos spillere, hvis indholdsfilter Scripts tillader proppens scripts. Som standard gælder det spilleren, der spawnede proppen, og dennes venner. Alle andre ser terningen uden scriptet og ser aldrig et kast.

## Afprøvning [#test-it]

Build & Test spawner ikke props i det aktuelle klientbuild (ChilloutVR viser "Loading local test prop", og intet dukker op), så upload proppen. Spawn den på din egen klient for at kontrollere, at kastet virker. Ved afprøvning af synkroniseringen skal du tilslutte en anden klient til samme instans med en spiller, som er din ven, eller hvis Scripts-filter for props står på Show. Ellers har den klient ingen kopi af scriptet.

1. Spawn terningen på den første klient, og kast den. Begge klienter viser samme terningetal.
2. Kast terningen fra den anden klient. Statuslinjen viser "only the spawner can roll", og intet ændrer sig.
3. Tilslut den anden klient til instansen igen. Dens kopi viser det seneste terningetal umiddelbart efter indlæsning.

## Implementering og typiske fejl [#tips-and-common-mistakes]

Brug `WasmUtils.GetOwnerContext()` til at kontrollere, om den lokale spiller spawnede proppen, og kontrollér afsenderen af hver indgående `MSG_RESULT` mod `Prop.GetCurrentProp().GetSpawner()`. Udelades kontrollen på en besked, der ændrer tilstanden, kan andre spillere ændre den. Kontrollér også nyttedataene. Hændelsesmetoden afviser terningetal uden for `1..sides`. `Reliable` er den passende afsendelsestype til enkeltstående hændelser som terningekast. Spilleren udløser kastet, så send kun én besked pr. kast frem for ved hvert kald til `Update`. Adressér svaret på en anmodning med `new short[] { sender.GetNetworkId() }`, så kun den spiller, der bad om resultatet, får det.

`Prop.Destroy()` virker kun på klienten hos spilleren, der spawnede proppen. På andre spilleres klienter udløser kaldet en undtagelse.

Vær opmærksom på grænserne for `Random.Range`. Heltalsvarianten medregner `min` og udelader `max`, så `Random.Range(1, 7)` returnerer et tal fra 1 til 6. Derfor bruger eksemplet `sides + 1`.

## Validering [#validator]

Indsæt scriptet i [validatoren](../../validator.mdx), og vælg propkonteksten Prop. Scriptet bruger ingen funktioner, der er forbeholdt verdener, så det består også valideringen under World.

## Udvidelser af eksemplet [#extending-it]

| Udvidelse | Fremgangsmåde |
| --- | --- |
| Kast med flere terninger | Kast N terninger, og send resultaterne som et `byte[]`. `BufferWriter.Write(byte[])` tilføjer selv længden. |
| Terning med fysik | Erstat kastet ved klik med en fysisk terning, og aflæs oversiden, når den ligger stille. |
| Animeret visning af kastet | Skift mellem terningetallene i tekstfeltet i 200 ms, inden resultatet vises. |
| Oversigt over tidligere kast | Gem de seneste 10 resultater i en ringbuffer, og vis dem i et ekstra tekstfelt. |

## Komplet kildekode [#full-source]

Scriptet er beregnet til en prop. Det kan også hentes som [/assets/examples/prop/DiceRoller.cs](/assets/examples/prop/DiceRoller.cs).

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

## Relaterede sider [#related]

Siden om [propkontekst](/wasm/examples/prop/) giver et overblik over mulighederne, siden om [hændelser](../../events.md#prop-events) viser signaturerne for prophændelser, og siden om [netværk](../../networking.md) beskriver `SendType` og adressering af beskeder.
