---
title: Terningekast
description: Spilleren, der spawnede terningen, kaster den, og alle i instansen ser det samme resultat.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "4611e5432470"
---

Terningen er en prop med et justerbart antal sider, og det korte script viser, hvordan proppens tilstand holdes ens på alle klienter. Kun spilleren, der spawnede proppen, kan kaste terningen. Scriptet sender resultatet med `Reliable`, og de andre klienter accepterer kun beskeder om kastet fra den spiller. En klient, der indlæser proppen senere, beder spilleren, der spawnede proppen, om det aktuelle terningetal. Scriptet bruger `WasmUtils.GetOwnerContext()` til at afgøre, om den lokale spiller spawnede proppen.

## Sceneopsætning på proppens rodobjekt [#scene-setup-prop-root]

Sæt komponenten `DiceRoller` på det GameObject, der er proppens rodobjekt, og knyt `faceLabel` til en `TextMeshProUGUI`-komponent på et underobjekt, hvor terningetallet skal vises. Hvis proppen også skal vise en statusbesked, kan du knytte `statusLabel` til et separat TMP-felt.

Tilføj en `Button`, hvis `OnClick ()` kalder `Roll()`, eller en `CVRInteractable`, der kalder metoden via en `MethodCall`-operation. Fordi UnityEvent skal kunne kalde `Roll`, er metoden `public` og har attributten `[ExternallyVisible]`. Siden om [omlægning af Unity-hændelser](../../unity-events-rewiring.md) gennemgår kravene.

## Centrale dele af scriptet [#code-highlights]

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

Koden bruger det fulde navn `UnityEngine.Random`, fordi `using System;` også gør navnet `System.Random` tilgængeligt.

## Beskedprotokol [#message-protocol]

| Mærke | Navn | Afsender og modtager | Nyttedata |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | Fra spilleren, der spawnede proppen, til alle eller kun til den spiller, der bad om resultatet | Terningetallet som `int` |
| 2 | `MSG_REQUEST` | Fra en anden spiller, der ser proppen, til spilleren, der spawnede den | Ingen |

## Styring af terningekast [#why-spawner-authoritative]

Selv om proppen findes i scenen hos alle, der ser den, bør kun spilleren, der spawnede den, ændre dens tilstand. Hvis hver klient slog med terningen for sig, ville spillerne se forskellige tal. Når én spiller kaster og sender resultatet til alle, viser proppen det samme tal på alle klienter. De modtagende klienter kontrollerer afsenderen, så andre spillere ikke kan forfalske et kast.

## Synkronisering ved senere indlæsning [#late-viewer-re-sync]

Når en spiller slutter sig til instansen efter et kast, indlæser klienten proppen senere end klienten hos spilleren, der spawnede den. Den nye spillers virtuelle maskine fandtes derfor ikke, da resultatet blev sendt. Klienten beder selv om resultatet, når den er klar. I `Start` sender den `MSG_REQUEST` til netværks-id'et for den spiller, der spawnede proppen, som svarer med `MSG_RESULT` direkte til afsenderen. Anmodningen kan først nå frem fra den nye spillers virtuelle maskine, når den findes og dermed kan modtage svaret.

## Implementering og typiske fejl [#tips-and-common-mistakes]

Brug `WasmUtils.GetOwnerContext()` til at afgøre, om den lokale spiller spawnede proppen. Ved hver modtaget `MSG_RESULT` skal scriptet kontrollere med `Prop.GetCurrentProp().GetSpawner()`, at beskeden kommer fra den spiller, der spawnede proppen. Hvis blot én besked kan ændre tilstanden uden den kontrol, kan andre spillere ændre den. Kontrollér også nyttedataene, så scriptet afviser terningetal uden for `1..sides`. Brug `Reliable` til enkeltstående hændelser som terningekast, og lad spillerens kast udløse afsendelsen én gang pr. kast frem for ved hvert kald til `Update`. Adressér svaret på en anmodning med `new short[] { sender.GetNetworkId() }`, så kun den spiller, der bad om resultatet, får det.

Da `prop.Destroy()` kræver ejerkonteksten `Self`, må kaldet kun foretages fra den virtuelle maskine hos spilleren, der spawnede proppen. På andre spilleres klienter udløser kaldet en undtagelse.

Heltalsvarianten af `Random.Range` medregner `min` og udelader `max`. Derfor kan `Random.Range(1, 7)` give alle heltal fra 1 til 6, og eksemplet bruger `sides + 1` som øvre grænse.

## Validering [#validator]

Indsæt `DiceRoller.cs` i [validatoren](../../validator.mdx), og vælg **Prop**. Scriptet består også valideringen under **World**, fordi det ikke bruger funktioner, der kun er tilgængelige i verdener.

## Udvidelser af eksemplet [#extending-it]

| Udvidelse | Fremgangsmåde |
| --- | --- |
| Kast med flere terninger | Kast N terninger, og send resultaterne som et `byte[]`. `BufferWriter.Write(byte[])` skriver selv arrayets længde. |
| Terning med fysik | Erstat kastet ved klik med en fysisk terning, og aflæs oversiden, når terningen ligger stille. |
| Animeret visning af kastet | Skift mellem terningetallene i tekstfeltet i 200 ms, inden resultatet vises. |
| Oversigt over tidligere kast | Gem de seneste 10 resultater i en ringbuffer, og vis dem i et separat tekstfelt. |

## Komplet kildekode [#full-source]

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

Siden om [propkontekst](/wasm/examples/prop/) giver et overblik over, hvad scripts på props kan. Siden om [hændelser](../../events.md#prop-events) viser signaturerne for prophændelser, og siden om [netværk](../../networking.md) beskriver `SendType` og adressering af beskeder.
