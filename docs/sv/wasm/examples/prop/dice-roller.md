---
title: "Prop: Tärningskast"
description: En prop där spelaren som spawnade tärningen kastar den och resultatet visas för alla i instansen.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "4611e5432470"
---

Tärningen är en prop med ställbart antal sidor och visar hur ett skript kan hålla propens tillstånd synkroniserat mellan klienterna. Endast spelaren som spawnade propen kan kasta tärningen. Skriptet skickar resultatet med `Reliable`, och övriga klienter godtar bara meddelanden från den spelaren. En klient som läser in propen senare begär det aktuella tärningsvärdet från samma spelare. Skriptet använder `WasmUtils.GetOwnerContext()` för att avgöra om den lokala spelaren spawnade propen.

## Scenkonfiguration och propens rotobjekt [#scene-setup-prop-root]

Propen behöver ett GameObject som rotobjekt med komponenten `DiceRoller`. Resultatet visas i ett barnobjekt med `TextMeshProUGUI` som kopplas till `faceLabel`. En extra TMP-komponent kan kopplas till `statusLabel` för återkoppling.

En `Button` kan utlösa kastet genom att `OnClick ()` anropar `Roll()`. En `CVRInteractable` kan göra samma anrop med operationen `MethodCall`. Metoden `Roll` är `public` och märkt med `[ExternallyVisible]`, vilket krävs för anrop från en Unity-händelse. Kraven förklaras i [Omkoppling av Unity-händelser](../../unity-events-rewiring.md).

## Kodens centrala delar [#code-highlights]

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

Här skrivs `UnityEngine.Random` ut i sin helhet eftersom `using System;` även introducerar namnet `System.Random`.

## Meddelandeprotokoll [#message-protocol]

| Tagg | Namn | Avsändare och mottagare | Meddelandedata |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | Spelaren som spawnade propen skickar till alla eller bara till spelaren som begärde värdet | Tärningsvärdet som `int` |
| 2 | `MSG_REQUEST` | En annan spelare skickar till den som spawnade propen | Inga |

## Skrivrätt för spelaren som spawnade propen [#why-spawner-authoritative]

Propen finns i scenen hos alla klienter som har läst in den, men bara spelaren som spawnade propen ska kunna ändra dess tillstånd. Om varje klient gjorde ett eget kast skulle spelarna se olika tal. När endast den spelaren kastar och sänder ut resultatet ser alla samma tal, och mottagarens avsändarkontroll hindrar andra spelare från att förfalska kast.

## Synkronisering för spelare som ansluter senare [#late-viewer-re-sync]

När en spelare ansluter till instansen efter ett kast läser spelarens klient in propen efter klienten hos den som spawnade propen. Resultatet har då redan sänts ut innan den nya spelarens virtuella maskin (VM) fanns. För att den som kastade ska slippa avgöra när den nya klienten är redo begär den nya klienten värdet själv. I `Start` skickar klienten `MSG_REQUEST` till nätverks-ID:t för spelaren som spawnade propen, vars klient svarar med `MSG_RESULT` endast till avsändaren. Eftersom begäran kommer från den nya spelarens egen VM kan den komma fram först när samma VM kan ta emot svaret.

## Tips och vanliga misstag [#tips-and-common-mistakes]

Kontrollera med `WasmUtils.GetOwnerContext()` om den lokala spelaren spawnade propen och jämför avsändaren av varje inkommande `MSG_RESULT` med värdet från `Prop.GetCurrentProp().GetSpawner()`. Samma kontroll behövs för alla meddelanden som ändrar tillståndet, eftersom andra spelare annars kan ändra det. Validera också meddelandedata. Hanteraren kasserar tärningsvärden utanför `1..sides`. Sändningstypen `Reliable` passar enskilda händelser som tärningskast. Eftersom spelaren utlöser kastet räcker det med ett meddelande per kast i stället för en sändning vid varje `Update`. Adressera svaret med `new short[] { sender.GetNetworkId() }` så att det bara går till den som skickade begäran.

Endast den virtuella maskinen hos spelaren som spawnade propen får anropa `prop.Destroy()`, eftersom metoden kräver ägarkontexten `Self` och kastar ett undantag på övriga klienter.

Överlagringen av `Random.Range` för heltal räknar med `min` men utesluter `max`. Det innebär att `Random.Range(1, 7)` ger värden från 1 till 6 och att exemplet därför använder `sides + 1` som övre gräns.

## Skriptvalideraren [#validator]

Klistra in `DiceRoller.cs` i [Skriptvalideraren](../../validator.mdx) med kontexten **Prop**. Eftersom skriptet saknar anrop som bara fungerar i världar blir det också godkänt i kontexten **World**.

## Vidareutveckling [#extending-it]

| Funktion | Ändring |
| --- | --- |
| Kast med flera tärningar | Kasta N tärningar och skicka resultaten i en `byte[]`. `BufferWriter.Write(byte[])` lägger till arrayens längd automatiskt. |
| Tärning med fysik | Ersätt kastet via ett klick med en fysisk tärning och läs av den sida som ligger uppåt när tärningen har stannat. |
| Kastanimation | Växla mellan tärningsvärden i textfältet i 200 ms innan resultatet visas. |
| Kasthistorik | Behåll de tio senaste resultaten i en ringbuffert och visa dem i ett andra textfält. |

## Fullständig källkod [#full-source]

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

## Vidare läsning [#related]

[Propkontexten](/wasm/examples/prop/) ger en översikt över vad som är möjligt i propskript. Signaturerna för prophändelser finns i [Händelser](../../events.md#prop-events), medan [Nätverk](../../networking.md) beskriver `SendType` och hur meddelanden adresseras.
