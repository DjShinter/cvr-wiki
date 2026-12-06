---
title: Nätverkssynkroniserat rollspel
description: Rollspel för flera spelare i en värld där den med lägst nätverks-ID styr gruppen. Gruppmedlemmarna får XP, går upp i nivå och ser varandras spelvärden i en synkroniserad ögonblicksbild.
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "6dbf374bdd64"
---

I flerspelarversionen av [rollspelet](rpg.md) kan upp till 64 spelare bilda en grupp i samma värld. En spelare har skrivrätt och håller reda på det tillstånd som gäller för hela gruppen (`List<PartyMember>`). Övriga spelare skickar sina begäranden med `MSG_ATTACK`, `MSG_REST` eller `MSG_JOIN_REQUEST`. Spelaren med skrivrätt kontrollerar varje begäran, utför åtgärden om begäran är giltig och sänder ut en fullständig ögonblicksbild av det uppdaterade tillståndet. Varje klient använder `Player.GetAllPlayers()` för att avgöra vem som har lägst nätverks-ID och därmed skrivrätt. Tillståndet finns bara i minnet och bevaras så länge någon med den senaste ögonblicksbilden finns kvar i instansen. När alla lämnar försvinner det. Tillståndet kan sparas längre med `FileStorage`. Exemplet använder `LocalPlayer.PlayerObject`, `Player.GetAllPlayers()` och `Networking`.

## Scenkonfiguration [#scene-setup]

Lägg till två TMP-etiketter, `partyLabel` för alla gruppmedlemmars spelvärden och `statusLabel` för resultatet av en åtgärd. Lägg till knapparna Attackera och Vila och koppla dem till metoderna med attributet `[ExternallyVisible]`, `OnAttackClicked` respektive `OnRestClicked`. Lägg komponenten `NetworkedRpg` på världens rotobjekt.

## Tilldelning av skrivrätt [#authority-model]

Instansägaren vore ett naturligt val för skrivrätten, men i den aktuella spelbuilden är `Networking.GetInstanceOwner()` en stubb som inte returnerar någon verklig spelare. Ett villkor som `GetInstanceOwner() == LocalPlayer.PlayerObject` kan därför aldrig vara sant på någon klient. Skriptet utser i stället spelaren med skrivrätt genom att låta `GetAuthority()` returnera den spelare som har lägst nätverks-ID i listan från `Player.GetAllPlayers()`. Eftersom servern tilldelar nätverks-ID:n och alla klienter ser samma ID:n väljer de samma spelare. Ordningen i listan från `GetAllPlayers()` varierar däremot mellan klienterna och kan därför inte ligga till grund för valet.

```mermaid
sequenceDiagram
  participant P as Player who is not the authority
  participant O as Authority (lowest network id)
  participant E as Everyone else
  P->>O: MSG_ATTACK or MSG_REST
  Note over O: DoAttackLocally(sender) or DoRestLocally(sender)
  O->>E: BroadcastState()
  Note over O: The authority's own actions run DoAttackLocally(me), then BroadcastState()
  Note over E: Check sender == GetAuthority(),<br/>replace party[] with the payload, refresh the UI
```

## Meddelandeprotokoll [#message-protocol]

| Tagg | Namn | Avsändare → mottagare | Meddelandedata |
| --- | --- | --- | --- |
| 1 | `MSG_JOIN_REQUEST` | Valfri spelare → spelaren med skrivrätt | Inga |
| 2 | `MSG_STATE` | Spelaren med skrivrätt → alla spelare | Antal gruppmedlemmar som `int`, följt av 18 byte per medlem |
| 3 | `MSG_ATTACK` | Valfri spelare → spelaren med skrivrätt | Inga |
| 4 | `MSG_REST` | Valfri spelare → spelaren med skrivrätt | Inga |

Uppgifterna om varje gruppmedlem upptar 18 byte.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

En ögonblicksbild med fyra spelare är 77 byte stor. Den första byten anger meddelandetypen, de följande 4 anger antalet medlemmar och resterande 4 × 18 byte innehåller uppgifterna om medlemmarna. Skriptet skapar en `BufferWriter` med exakt den kapacitet som behövs (`5 + party.Count * 18`), och bufferten växer vid behov.

## Skriptets utformning [#design-notes]

Gruppens tillstånd lagras i en kompakt struktur (`PartyMember`) som bara innehåller de fält som synkroniseras. Unity-handtag som `Player` och `Transform` ska hållas utanför det synkroniserade tillståndet. Meddelandet innehåller i stället `netId`, så att mottagaren kan slå upp spelaren lokalt med `Player.GetAllPlayers()` vid behov. För att identifiera spelaren inom en session används `GetNetworkId()`. För en beständig identitet används `GetUserId()`, som kräver `AccessUserIdentity`. Eftersom användarnamn kan ändras ska `GetUsername()` aldrig användas för att identifiera spelaren.

Gruppen finns kvar även när skrivrätten går över till en annan spelare. När någon lämnar instansen anropar `OnPlayerLeft` metoden `IsAuthority(player)`, som bortser från spelaren eftersom den fortfarande kan finnas med i listan medan händelsen behandlas. Om den som lämnar har skrivrätt går den därmed över till spelaren med näst lägst nätverks-ID. Den som tar över utgår från den senast mottagna ögonblicksbilden, lägger till sin egen post om den saknas, tar bort medlemmen som lämnade och sänder ut den uppdaterade ögonblicksbilden. En ögonblicksbild får ersätta en tidigare. Om en spelare som ansluter senare skickar `MSG_JOIN_REQUEST` samtidigt som ett `MSG_STATE` redan är på väg till spelaren får klienten två ögonblicksbilder tätt efter varandra, och den som kommer sist gäller.

Ett `MSG_STATE` får bara godtas från den spelare som för tillfället har skrivrätt. Mottagaren ska kontrollera `sender == GetAuthority()` innan tillståndet ändras och kontrollera arrayens gränser när meddelandet tas emot. Eftersom en illvillig avsändare kan ange exempelvis `count = 2147483647` måste antalet begränsas till ett rimligt värde före allokeringen, i det här fallet högst 64.

Tillståndet ska bara sändas ut när det faktiskt ändras, exempelvis vid en träff, när en spelare ansluter eller lämnar eller när skrivrätten byter innehavare. Det ska aldrig sändas ut vid varje bildruta. En fullständig ögonblicksbild är enklare att hantera än separata ändringar per spelvärde och är tillräckligt liten för en grupp av den här storleken. Att enbart skicka ändringar börjar löna sig först när gruppen har hundratals medlemmar eller när positionsdata synkroniseras med hög detaljnivå.

Lagring av `party` i `FileStorage` påverkar hur tillståndet kan föras över till en annan spelare när den som har skrivrätt lämnar instansen. Lägg bara till sparning om spelets utformning kräver det och bestäm i så fall först hur övertagandet ska gå till.

## Skriptvalideraren [#validator]

Välj kontexten **World** i [Skriptvalideraren](../../validator.mdx) och klistra in `NetworkedRpg.cs`. I skriptet definieras spelhändelserna `OnPlayerJoined` och `OnPlayerLeft`.

`PartyMember` är en struktur med fält av primitiva typer och attributet `[Serializable]`, vilket gör att `List<PartyMember>` kan märkas med `[WasmSerialized]`. Liksom andra egna serialiserbara typer deklareras strukturen som `partial`, så att CCK:s kodgenerator kan utöka den.

## Möjliga utökningar [#extending-it]

| Utökning | Idé |
| --- | --- |
| Gruppens tillstånd mellan sessioner | Spelaren med skrivrätt skriver `party` till `FileStorage` varje gång en ögonblicksbild sänds ut. Den spelare som sedan tar över läser in gruppen med `Load()`. Avgör om tillståndet ska höra till världen eller till vissa användare. |
| Fientliga NPC:er | Simulera NPC:erna på klienten med skrivrätt och lägg in dem i `party`. Använd teckenbiten i `netId` som flagga så att deras ID:n är negativa. Klienternas åtgärder kan inte riktas mot NPC:erna. |
| Föremålslista och utdelning av byte | Lagra föremålen i en separat array för varje gruppmedlem, eftersom ett arrayfält skulle göra att `PartyMember` inte längre är en enkel struktur. Skicka bara ändringen när byte delas ut. |
| Gruppchatt | Låt taggen `MSG_CHAT` beteckna ett meddelande med en sträng som skrivs med `BufferWriter.Write(string)`. Spelaren med skrivrätt sänder meddelandet vidare och kan därmed filtrera skräppost. |

## Fullständig källkod [#full-source]

```csharp
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class NetworkedRpg : WasmBehaviour
{
    [Serializable]
    public partial struct PartyMember
    {
        public short netId;
        public int hp;
        public int maxHp;
        public int level;
        public int xp;
    }

    public TextMeshProUGUI partyLabel;
    public TextMeshProUGUI statusLabel;

    [WasmSerialized] private List<PartyMember> party = new();

    private const byte MSG_JOIN_REQUEST = 1;
    private const byte MSG_STATE        = 2;
    private const byte MSG_ATTACK       = 3;
    private const byte MSG_REST         = 4;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        if (IsAuthority()) EnsureSelfInParty();
        else SendJoinRequest();
        Refresh();
    }
    void OnDestroy() { Networking.OnReceiveMessage -= HandleMessage; }

    public void OnPlayerJoined(Player player)
    {
        if (!IsAuthority()) return;
        BroadcastState();
    }
    public void OnPlayerLeft(Player player)
    {
        // If the authority left, the next lowest network id takes over here.
        if (player == null || !IsAuthority(player)) return;
        EnsureSelfInParty();
        RemoveMember(player.GetNetworkId());
        BroadcastState();
    }

    [ExternallyVisible]
    public void OnAttackClicked()
    {
        if (IsAuthority())
        {
            DoAttackLocally(LocalPlayer.PlayerObject);
            BroadcastState();
        }
        else
        {
            SendTag(MSG_ATTACK);
        }
    }

    [ExternallyVisible]
    public void OnRestClicked()
    {
        if (IsAuthority())
        {
            DoRestLocally(LocalPlayer.PlayerObject);
            BroadcastState();
        }
        else
        {
            SendTag(MSG_REST);
        }
    }

    // --- owner-side logic ---

    private void DoAttackLocally(Player actor)
    {
        if (actor == null) return;
        int idx = FindIndex(actor.GetNetworkId());
        if (idx < 0) return;
        PartyMember pm = party[idx];
        int xpGain = UnityEngine.Random.Range(10, 26);
        pm.xp += xpGain;
        while (pm.xp >= 100 + (pm.level - 1) * 50)
        {
            pm.xp -= 100 + (pm.level - 1) * 50;
            pm.level++;
            pm.maxHp += 10;
            pm.hp = pm.maxHp;
        }
        party[idx] = pm;
        SetStatus($"{actor.GetUsername()} +{xpGain} xp");
    }

    private void DoRestLocally(Player actor)
    {
        if (actor == null) return;
        int idx = FindIndex(actor.GetNetworkId());
        if (idx < 0) return;
        PartyMember pm = party[idx];
        pm.hp = pm.maxHp;
        party[idx] = pm;
        SetStatus($"{actor.GetUsername()} rested");
    }

    private void EnsureSelfInParty()
    {
        Player me = LocalPlayer.PlayerObject;
        if (me == null) return;
        EnsureMember(me.GetNetworkId());
    }

    private void EnsureMember(short netId)
    {
        if (FindIndex(netId) >= 0) return;
        party.Add(new PartyMember { netId = netId, hp = 100, maxHp = 100, level = 1, xp = 0 });
    }

    private void RemoveMember(short netId)
    {
        int idx = FindIndex(netId);
        if (idx >= 0) party.RemoveAt(idx);
    }

    private int FindIndex(short netId)
    {
        for (int i = 0; i < party.Count; i++) if (party[i].netId == netId) return i;
        return -1;
    }

    // --- networking ---

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1 || sender == null) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        switch (tag)
        {
            case MSG_JOIN_REQUEST:
                if (!IsAuthority()) return;
                EnsureMember(sender.GetNetworkId());
                BroadcastState();
                break;

            case MSG_ATTACK:
                if (!IsAuthority()) return;
                DoAttackLocally(sender);
                BroadcastState();
                break;

            case MSG_REST:
                if (!IsAuthority()) return;
                DoRestLocally(sender);
                BroadcastState();
                break;

            case MSG_STATE:
                if (IsAuthority()) return;
                Player owner = GetAuthority();
                if (owner == null || sender != owner) return;
                r.Read(out int count);
                if (count < 0 || count > 64) return;
                party.Clear();
                for (int i = 0; i < count; i++)
                {
                    r.Read(out short nid);
                    r.Read(out int hp);
                    r.Read(out int maxHp);
                    r.Read(out int lvl);
                    r.Read(out int xp);
                    party.Add(new PartyMember { netId = nid, hp = hp, maxHp = maxHp, level = lvl, xp = xp });
                }
                Refresh();
                break;
        }
    }

    private void SendTag(byte tag)
    {
        Player owner = GetAuthority();
        if (owner == null) return;
        using var w = new BufferWriter(4);
        w.Write(tag);
        Networking.SendMessage(w,
            new short[] { owner.GetNetworkId() }, SendType.Reliable);
    }

    private void SendJoinRequest() => SendTag(MSG_JOIN_REQUEST);

    private void BroadcastState()
    {
        using var w = new BufferWriter(5 + party.Count * 18);
        w.Write(MSG_STATE);
        w.Write(party.Count);
        for (int i = 0; i < party.Count; i++)
        {
            PartyMember pm = party[i];
            w.Write(pm.netId);
            w.Write(pm.hp);
            w.Write(pm.maxHp);
            w.Write(pm.level);
            w.Write(pm.xp);
        }
        Networking.SendMessage(w, null, SendType.Reliable);
        Refresh();
    }

    // Networking.GetInstanceOwner() returns no player in the current game build, so every
    // client picks the same authority itself: the player with the lowest network id.
    // Pass the player who is leaving as ignore, because they can still be listed in OnPlayerLeft.
    private static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
        {
            if (p == null || p == ignore) continue;
            if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
        }
        return best;
    }

    private static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore);
        Player me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }

    // --- UI ---

    private void Refresh()
    {
        if (partyLabel == null) return;
        var sb = new System.Text.StringBuilder(party.Count * 48);
        for (int i = 0; i < party.Count; i++)
        {
            PartyMember pm = party[i];
            sb.Append('#').Append(pm.netId)
              .Append("  Lvl ").Append(pm.level)
              .Append("  HP ").Append(pm.hp).Append('/').Append(pm.maxHp)
              .Append("  XP ").Append(pm.xp)
              .Append('\n');
        }
        partyLabel.text = sb.ToString();
    }

    private void SetStatus(string s) { if (statusLabel != null) statusLabel.text = s; }
}
```

## Vidare läsning [#related]

[Nätverk](../../networking.md) beskriver SendType, adressering och MTU. Bland [nätverkshändelserna](../../events.md#networking-events) finns `OnPlayerJoined` och `OnPlayerLeft`, som ligger till grund för överlåtelsen av skrivrätt. Exemplet [Turbaserat spel](turn-based.md) använder en enklare tillståndsmaskin där en enda spelare har skrivrätt.
