---
title: "Prop: Tärningskast"
description: En tärningsprop där spelaren som spawnade propen kastar tärningen och alla i instansen ser samma resultat.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "4611e5432470"
---

Den här tärningspropen har ett valfritt antal sidor och visar hur du håller propens tillstånd synkroniserat för alla. Bara spelaren som spawnade propen kan kasta tärningen. Resultatet skickas med `Reliable` och övriga klienter godtar bara meddelanden från spelaren som spawnade propen. En klient som läser in propen senare frågar den spelaren vilket tal tärningen visar. Skriptet använder `WasmUtils.GetOwnerContext()` för att avgöra vem som spawnade propen.

## Förbered scenen (propens rotobjekt)

Du behöver ett GameObject som rotobjekt för propen, med en `DiceRoller`-komponent och ett barnobjekt med `TextMeshProUGUI` för `faceLabel`, som visar talet du slog. Du kan också lägga till ett TMP-fält för återkoppling i `statusLabel`.

Lägg till en `Button` vars `OnClick ()` anropar `Roll()`, eller en `CVRInteractable` som gör det via en `MethodCall`-operation. `Roll` är `public` och märkt med `[ExternallyVisible]`, vilket krävs för metoder som anropas via UnityEvent (se [Omkoppling av Unity-händelser](../../unity-events-rewiring.md)).

## Centrala delar av koden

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

Det fullständiga namnet `UnityEngine.Random` används eftersom `using System;` också gör `System.Random` tillgängligt.

## Meddelandeprotokoll

| Tagg | Namn | Från och till | Meddelandedata |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | från spelaren som spawnade propen till alla eller till den som frågade | talet på tärningen som `int` |
| 2 | `MSG_REQUEST` | från en annan spelare till den som spawnade propen | inga |

## Därför har spelaren som spawnade propen skrivrätt

Propen finns i scenen på varje klient som har läst in den, men bara spelaren som spawnade den ska ändra dess tillstånd. Om varje klient gjorde ett eget kast skulle spelarna se olika tal. När bara spelaren som spawnade propen kastar och sänder ut resultatet ser alla samma tal. Avsändarkontrollen hindrar andra spelare från att förfalska ett kast.

## Synkronisera spelare som ansluter senare

När en spelare ansluter efter ett kast läser spelarens klient in propen senare än klienten som spawnade den. Utsändningen skedde alltså innan spelarens virtuella maskin (VM) fanns. I `Start` skickar den nya klienten `MSG_REQUEST` till nätverks-ID:t för spelaren som spawnade propen. Den spelarens klient svarar med `MSG_RESULT` adresserat bara till den som frågade. Eftersom begäran kommer från den nya klientens egen VM är den redo att ta emot svaret när den skickar frågan.

## Tips och vanliga misstag

Använd `WasmUtils.GetOwnerContext()` för att kontrollera om den lokala spelaren spawnade propen. Jämför sedan avsändaren av varje inkommande `MSG_RESULT` med värdet från `Prop.GetCurrentProp().GetSpawner()`. Om du hoppar över kontrollen för ett meddelande som ändrar tillståndet kan andra spelare ändra det. Validera också meddelandets data. Hanteraren avvisar tärningsvärden utanför `1..sides`. Använd sändningstypen `Reliable` för enskilda händelser som tärningskast. Spelaren utlöser kastet, så skicka ett meddelande per kast och undvik att skicka från varje `Update`. När du svarar på en begäran adresserar du svaret med `new short[] { sender.GetNetworkId() }` så att det bara går till den som frågade.

`prop.Destroy()` kräver ägarkontexten `Self` och kastar därför ett undantag på övriga klienter. Bara den virtuella maskinen hos spelaren som spawnade propen får göra anropet.

Håll koll på gränserna för `Random.Range`. Överlagringen för heltal inkluderar `min` och utesluter `max`, så `Random.Range(1, 7)` ger 1 till 6. Därför använder exemplet `sides + 1`.

## Skriptvalideraren

Klistra in `DiceRoller.cs` i [Skriptvalideraren](../../validator.mdx) och välj kontexten **Prop**. Skriptet fungerar också under **World** eftersom det bara använder funktioner som finns i båda kontexterna.

## Bygg vidare

| Utbyggnad | Så gör du |
| --- | --- |
| Kasta flera tärningar | Kasta N tärningar och skicka resultaten som en `byte[]`. `BufferWriter.Write(byte[])` lägger till längden åt dig. |
| Tärning med fysik | Byt ut klickkastet mot en fysisk tärning och läs av sidan som ligger uppåt när tärningen stannat. |
| Kastanimation | Växla talet på tärningen i 200 ms innan du visar resultatet. |
| Kasthistorik | Spara de senaste 10 resultaten i en ringbuffert och visa dem i en separat etikett. |

## Fullständig källkod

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

## Se även

[Propkontexten](/wasm/examples/prop/) ger en överblick över vad du kan göra. I [Händelser](../../events.md#prop-events) hittar du prophändelsernas signaturer och i [Nätverk](../../networking.md) kan du läsa om `SendType` och adressering.
