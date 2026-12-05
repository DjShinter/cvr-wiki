---
title: "Prop: Terningekast"
description: En prop, hvor spilleren, der spawnede den, kaster terningen, og alle i instansen ser samme resultat.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "4611e5432470"
---

Denne prop er en terning med et antal sider, du selv kan indstille. Eksemplet viser, hvordan du holder en props tilstand ens for alle. Kun spilleren, der spawnede proppen, kan kaste terningen. Resultaterne sendes med `Reliable`, og de andre klienter accepterer kun resultater fra spilleren, der spawnede proppen. En klient, der indlæser proppen senere, beder den spiller om det aktuelle terningetal. Scriptet bruger `WasmUtils.GetOwnerContext()` til at afgøre, om den lokale spiller spawnede proppen.

## Opsætning af scenen (proppens rodobjekt)

Du skal bruge et GameObject som proppens rodobjekt med komponenten `DiceRoller` og et underobjekt med `TextMeshProUGUI` til `faceLabel`, der viser terningetallet. Du kan også tilføje et TMP-felt til `statusLabel`, der viser status.

Tilføj en `Button`, hvis `OnClick ()` kalder `Roll()`, eller en `CVRInteractable`, der foretager kaldet med en `MethodCall`-operation. `Roll` er `public` og har attributten `[ExternallyVisible]`, som metoder, der kaldes fra UnityEvent, skal have. Siden om [omlægning af Unity-hændelser](../../unity-events-rewiring.md) forklarer hvorfor.

## Centrale dele af koden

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

`UnityEngine.Random` står med hele navnet, fordi `using System;` også gør `System.Random` tilgængelig.

## Beskedprotokol

| Mærke | Navn | Fra og til | Datapakke |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | Fra spilleren, der spawnede proppen, til alle eller til den, der bad om resultatet | Terningetal som `int` |
| 2 | `MSG_REQUEST` | Fra en anden spiller til spilleren, der spawnede proppen | Ingen |

## Hvorfor spilleren, der spawnede proppen, styrer kastet

Proppen findes i hver spillers scene, men kun spilleren, der spawnede den, bør ændre dens tilstand. Hvis hver klient kastede terningen selv, kunne spillerne se forskellige tal. Når kun spilleren, der spawnede proppen, kaster og sender resultatet til alle, ser alle samme tal. Kontrollen af afsenderen ved modtagelse forhindrer andre i at forfalske et kast.

## Synkronisering for spillere, der kommer senere

Når en spiller slutter sig til instansen efter et kast, indlæser spillerens klient proppen, efter resultatet er sendt. Spillerens virtuelle maskine fandtes endnu ikke, da beskeden blev sendt. I `Start` sender klienten derfor selv `MSG_REQUEST` til netværks-id'et for spilleren, der spawnede proppen. Den spiller svarer med `MSG_RESULT` direkte til afsenderen. Fordi anmodningen kommer fra modtagerens egen virtuelle maskine, er den allerede klar til at modtage svaret.

## Tips og almindelige fejl

Afgør med `WasmUtils.GetOwnerContext()`, om den lokale spiller spawnede proppen. For hver modtaget `MSG_RESULT` skal du kontrollere afsenderen mod `Prop.GetCurrentProp().GetSpawner()`. Springer du kontrollen over for en besked, der ændrer tilstanden, kan andre spillere ændre den. Kontrollér også datapakken. Håndteringen afviser terningetal uden for `1..sides`. Brug `Reliable` til enkeltstående hændelser som kast. Spilleren udløser selv kastet, så send kun én besked pr. kast i stedet for ved hvert `Update`. Når du besvarer en anmodning, skal du adressere svaret med `new short[] { sender.GetNetworkId() }`, så kun afsenderen får det.

`prop.Destroy()` kræver ejerkonteksten `Self` og kaster derfor en undtagelse på andre spilleres klienter. Kun den virtuelle maskine hos spilleren, der spawnede proppen, må foretage kaldet.

Hold øje med grænserne for `Random.Range`. Overbelastningen til heltal medregner `min` og udelader `max`. Derfor giver `Random.Range(1, 7)` værdier fra 1 til 6, og det er grunden til, at eksemplet bruger `sides + 1`.

## Validator

Indsæt `DiceRoller.cs` i [validatoren](../../validator.mdx), og vælg konteksten **Prop**. Scriptet bruger kun funktioner, der også er tilgængelige for props, så det går også igennem under **World**.

## Sådan kan du udvide eksemplet

| Udvidelse | Fremgangsmåde |
| --- | --- |
| Kast med flere terninger | Kast N terninger, og send resultaterne som et `byte[]`. `BufferWriter.Write(byte[])` tilføjer længden for dig. |
| Terning med fysik | Brug en fysisk terning i stedet for at kaste med et klik. Aflæs oversiden, når terningen ligger stille. |
| Animation af kastet | Lad tekstfeltet skifte mellem terningetal i 200 ms, før du viser resultatet. |
| Tidligere kast | Gem de seneste 10 resultater i en ringbuffer, og vis dem i et andet tekstfelt. |

## Hele kildekoden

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

## Relaterede sider

Se [propkontekst](/wasm/examples/prop/) for en oversigt over mulighederne, [hændelser](../../events.md#prop-events) for signaturerne på prophændelser og [netværk](../../networking.md) for detaljer om `SendType` og adressering.
