---
title: "Prop: Tärningskast"
description: En tärningsprop där spelaren som spawnade propen kastar tärningen och alla i instansen ser samma resultat.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "791d921ed5c1"
---

En tärningsprop med inställbart antal sidor ger ett kort exempel på hur propens tillstånd hålls synkroniserat för alla spelare. Bara spelaren som spawnade propen kan kasta tärningen. Resultatet sänds ut som ett `Reliable`-meddelande, och varje kopia godtar bara resultat från den som spawnade propen. En betraktare vars kopia läses in senare begär det aktuella tärningsvärdet från samma spelare.

## Scenkonfiguration [#scene-setup]

1. Skapa propens rotobjekt med komponenten `CVR Spawnable` och lägg till komponenten `DiceRoller`.
2. Lägg till en `Canvas` i världskoordinater under rotobjektet med en `TextMeshProUGUI` för tärningsvärdet och dra in den i `Face Label`. En andra etikett för `Status Label` är valfri.
3. Ställ in `Sides` (standardvärdet är `6`).
4. Lägg till ett sätt att kasta tärningen, antingen en `Button` på Canvas vars On Click () anropar `Roll()` eller en `CVR Interactable` på en collider med en åtgärd vars Method Call-operation anropar `DiceRoller.Roll`. `Roll` är både `public` och märkt med `[ExternallyVisible]`, vilket båda alternativen kräver (se [Omkoppling av Unity-händelser](../../unity-events-rewiring.md)).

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

Hela namnet `UnityEngine.Random` används eftersom `using System;` också gör namnet `System.Random` tillgängligt.

## Meddelandeprotokoll [#message-protocol]

| Tagg | Namn | Avsändare och mottagare | Meddelandedata |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | Från spelaren som spawnade propen till alla eller till en enskild spelare som begärt värdet | Tärningsvärde som `int` |
| 2 | `MSG_REQUEST` | Från en betraktare till spelaren som spawnade propen | Inga |

## Skrivrätt för spelaren som spawnade propen [#why-the-spawner-decides]

Propen finns i varje betraktares scen, men bara spelaren som spawnade den ska kunna ändra dess tillstånd. Om varje klient kastade tärningen på egen hand skulle alla se olika tal. Genom att låta den som spawnade propen kasta och sända ut resultatet får alla se samma värde, och kontrollen av avsändaren vid mottagning hindrar andra spelare från att förfalska kast. Spelet anger meddelandets avsändare oberoende av meddelandedata, så avsändaruppgiften är tillförlitlig.

## Betraktare som ansluter senare [#late-viewers]

När en betraktare ansluter till instansen efter ett kast läses propen in senare än på klienten hos den som spawnade propen. Kastet har alltså skickats innan betraktarens kopia fanns. Betraktaren begär därför värdet själv när kopian är redo. I `Start` skickar en kopia som körs hos en betraktare `MSG_REQUEST` till nätverks-ID:t för spelaren som spawnade propen. Den spelarens klient svarar med `MSG_RESULT` adresserat enbart till avsändaren. Eftersom begäran kommer från betraktarens egen kopia kan den komma fram först när kopian körs.

## Innehållstyper [#where-it-works]

Skriptet är skrivet för en prop. Det använder inga funktioner som bara finns i världar, så det går även att bygga och köra i en värld. Där returnerar dock `WasmUtils.GetOwnerContext()` värdet `Any` och `IsSpawner()` är falskt på varje klient, så ingen kan kasta förrän kontrollen av vem som spawnade propen har ersatts med en egen regel för skrivrätt, som i [06: Nätverkssynkroniserad räknare](../06-networked-counter.md). På en avatar fungerar skriptet inte i den aktuella spelbuilden ([Exempel för avatarkontexten](../avatar/index.md)). På en prop körs det bara hos betraktare vars innehållsfilter Scripts tillåter propens skript, som standard spelaren som spawnade propen och den spelarens vänner. Alla andra ser tärningen utan skriptet och ser aldrig något kast.

## Testning [#test-it]

Build & Test spawnar inga props i den aktuella spelbuilden (ChilloutVR visar "Loading local test prop" och ingenting visas). Ladda därför upp propen. För att kontrollera att tärningskast fungerar räcker det att spawna den på den egna klienten. För att testa synkroniseringen behövs en andra klient i samma instans vars spelare är vän med den första spelaren eller vars Scripts-filter för props är inställt på Show. Annars saknar den klienten en kopia av skriptet.

1. Spawna tärningen på den första klienten och kasta den. Båda klienterna visar samma tärningsvärde.
2. Kasta från den andra klienten. Statusraden visar "only the spawner can roll" och ingenting ändras.
3. Anslut den andra klienten till instansen igen. Kopian visar det senaste tärningsvärdet direkt efter inläsningen.

## Tips och vanliga misstag [#tips-and-common-mistakes]

Kontrollera med `WasmUtils.GetOwnerContext()` om den lokala spelaren spawnade propen och jämför avsändaren för varje inkommande `MSG_RESULT` med `Prop.GetCurrentProp().GetSpawner()`. Utan den kontrollen på varje meddelande som ändrar tillståndet kan andra spelare ändra det. Validera även meddelandedata. Hanteraren kasserar tärningsvärden utanför `1..sides`. Sändningstypen `Reliable` passar enskilda händelser som tärningskast. Eftersom spelaren utlöser varje kast ska meddelandet skickas en gång per kast i stället för vid varje `Update`. Adressera svar på begäran med `new short[] { sender.GetNetworkId() }` så att svaret bara går till den som begärde värdet.

`Prop.Destroy()` fungerar bara på klienten hos spelaren som spawnade propen. På en betraktares klient kastar metoden ett undantag.

Var uppmärksam på gränsvärdena för `Random.Range`. Överlagringen för heltal inkluderar `min` och utesluter `max`, så `Random.Range(1, 7)` returnerar värden från 1 till 6. Därför används `sides + 1` i exemplet.

## Skriptvalideraren [#validator]

Klistra in skriptet i [valideraren](../../validator.mdx) och välj kontexten Prop. Skriptet använder inga funktioner som bara finns i världar och blir därför även godkänt med World.

## Utökningar [#extending-it]

| Utökning | Genomförande |
| --- | --- |
| Kast med flera tärningar | Kasta N tärningar och skicka resultaten som en `byte[]`. `BufferWriter.Write(byte[])` lägger till längden automatiskt. |
| Fysisk tärning | Ersätt kast vid klick med en fysisk tärning och läs av den översta sidan när tärningen ligger still. |
| Kastanimation | Växla det visade tärningsvärdet i 200 ms innan resultatet visas. |
| Kasthistorik | Spara de 10 senaste resultaten i en ringbuffert och visa dem i en andra etikett. |

## Fullständig källkod [#full-source]

Skriptet är avsett för en prop och kan även laddas ner som [/assets/examples/prop/DiceRoller.cs](/assets/examples/prop/DiceRoller.cs).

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

[Propkontexten](/wasm/examples/prop/) ger en översikt över tillgängliga funktioner, [Händelser](../../events.md#prop-events) innehåller signaturerna för prophändelser och [Nätverk](../../networking.md) beskriver `SendType` och adressering.
