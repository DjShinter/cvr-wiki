---
title: Nätverkssynkroniserat rollspel
description: Ett rollspel för flera spelare i en värld där spelaren med lägst nätverks-ID styr gruppen. Medlemmarna tjänar XP, går upp i nivå och ser varandras spelvärden via en synkroniserad ögonblicksbild.
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "6dbf374bdd64"
---

Det här är flerspelarversionen av [rollspelet](rpg.md). Upp till 64 spelare i en värld kan ingå i samma grupp. En spelare har skrivrätt, håller det gemensamma tillståndet (`List<PartyMember>`) och behandlar alla åtgärder. De andra spelarna skickar begäranden av typen `MSG_ATTACK`, `MSG_REST` eller `MSG_JOIN_REQUEST`. Spelaren med skrivrätt kontrollerar och utför åtgärden och sänder sedan ut en fullständig ögonblicksbild. Den som har lägst nätverks-ID får skrivrätt, och varje klient räknar själv ut vem det är med `Player.GetAllPlayers()`. Tillståndet finns bara i minnet och lever kvar så länge någon i instansen har den senaste ögonblicksbilden. När alla har lämnat försvinner det. Använd `FileStorage` om du vill spara tillståndet längre. Skriptet använder `LocalPlayer.PlayerObject`, `Player.GetAllPlayers()` och `Networking`.

## Förbered scenen

Lägg till två TMP-etiketter. Använd `partyLabel` för alla gruppmedlemmars spelvärden och `statusLabel` för att visa vad en åtgärd gav för resultat. Lägg till knapparna Attack och Rest och koppla dem till metoderna med attributet `[ExternallyVisible]`, `OnAttackClicked` respektive `OnRestClicked`. Lägg till en `NetworkedRpg`-komponent på världens rotobjekt.

## Så tilldelas skrivrätten

Det vore naturligt att ge skrivrätten till den spelare som `Networking.GetInstanceOwner()` returnerar. I det aktuella spelbygget är metoden en stubb som inte returnerar någon riktig spelare, så en kontroll som `GetInstanceOwner() == LocalPlayer.PlayerObject` är alltid falsk på alla klienter. Skriptet väljer därför själv vem som får skrivrätt. `GetAuthority()` väljer spelaren med lägst nätverks-ID från `Player.GetAllPlayers()`. Servern tilldelar ID:n och alla klienter ser samma ID:n, så de kommer fram till samma spelare. Ordningen från `GetAllPlayers()` varierar mellan klienterna, så utgå från nätverks-ID:t när du gör valet.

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

## Meddelandeprotokoll

| Tagg | Namn | Från → till | Meddelandedata |
| --- | --- | --- | --- |
| 1 | `MSG_JOIN_REQUEST` | valfri spelare → spelaren med skrivrätt | (inga) |
| 2 | `MSG_STATE` | spelaren med skrivrätt → alla | antal gruppmedlemmar som `int` + 18 byte per medlem |
| 3 | `MSG_ATTACK` | valfri spelare → spelaren med skrivrätt | (inga) |
| 4 | `MSG_REST` | valfri spelare → spelaren med skrivrätt | (inga) |

Varje medlem tar upp 18 byte.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

En ögonblicksbild för fyra spelare tar 77 byte. Meddelandetypen tar 1 byte, antalet medlemmar tar 4 byte och medlemmarna tar 4 × 18 byte. Skriptet skapar en `BufferWriter` med precis den kapaciteten (`5 + party.Count * 18`). Bufferten växer vid behov.

## Att tänka på

Lagra grupptillståndet i en kompakt struktur (`PartyMember`) med bara de fält du faktiskt synkroniserar. Håll Unity-handtag som `Player` och `Transform` utanför det synkroniserade tillståndet. Skicka `netId` och slå upp spelaren lokalt via `Player.GetAllPlayers()` vid behov. Identifiera spelaren med `GetNetworkId()` inom en session eller `GetUserId()` mellan sessioner (kräver `AccessUserIdentity`). Undvik `GetUsername()` eftersom användarnamn kan ändras.

Gruppen finns kvar när skrivrätten går över till en annan spelare. När någon lämnar anropar `OnPlayerLeft` metoden `IsAuthority(player)` med den spelaren som undantag, eftersom spelaren fortfarande kan finnas med i listan medan händelsen behandlas. Om den som lämnade hade skrivrätten klarar spelaren med näst lägst nätverks-ID nu kontrollen. Den spelaren lägger till sig själv i den senast mottagna ögonblicksbilden om det behövs, tar bort medlemmen som lämnade och sänder ut ögonblicksbilden på nytt. En ögonblicksbild får skriva över en annan. Om en ny spelares `MSG_JOIN_REQUEST` korsar ett `MSG_STATE` på väg genom nätverket får spelaren två ögonblicksbilder tätt efter varandra, och den senaste gäller.

Godta `MSG_STATE` bara från spelaren som har skrivrätt just nu. Kontrollera `sender == GetAuthority()` innan du ändrar något och kontrollera arrayens gränser när du tar emot meddelandet. En avsändare kan ange exempelvis `count = 2147483647`, så sätt en rimlig övre gräns före allokeringen. Här är gränsen 64.

Sänd ut tillståndet först när det faktiskt ändras, till exempel när en attack träffar, någon ansluter eller lämnar, eller skrivrätten överlåts. En fullständig ögonblicksbild är enklare än att skicka ändringar för varje enskilt värde, och i så här små grupper tar den lite plats. Det börjar löna sig att bara skicka ändringarna när gruppen har hundratals medlemmar eller när du synkroniserar detaljerade positionsdata.

Tänk igenom om du behöver spara `party` i `FileStorage`. När spelaren med skrivrätt lämnar måste någon annan ta över tillståndet, och sparningen påverkar hur det går till. Lägg bara till sparning om spelet behöver det och bestäm i så fall först hur övertagandet ska fungera.

## Skriptvalideraren

Klistra in `NetworkedRpg.cs` i [Skriptvalideraren](../../validator.mdx) med kontexten **World**. Skriptet definierar spelhändelserna `OnPlayerJoined` och `OnPlayerLeft`.

`PartyMember` är en struktur med primitiva värden och attributet `[Serializable]`. Det gör att `List<PartyMember>` kan ha attributet `[WasmSerialized]`. Precis som andra egna typer som ska kunna serialiseras deklareras strukturen som `partial` så att CCK:s kodgenerator kan utöka den.

## Bygg vidare

| Utökning | Idé |
| --- | --- |
| Grupp som sparas mellan sessioner | Spelaren med skrivrätt skriver `party` till `FileStorage` vid varje utsändning. När någon tar över läser den spelaren in gruppen med `Load()`. Bestäm om tillståndet tillhör världen eller vissa användare. |
| Fientliga NPC:er | Låt klienten med skrivrätt simulera dem. Lägg in NPC:erna i `party` och använd teckenbiten i `netId` som flagga för negativa ID:n. Klienternas åtgärder kan inte riktas mot dem. |
| Föremålslista och byte | Lagra föremålen i en separat array per medlem (ett arrayfält skulle göra att `PartyMember` inte längre är en enkel struktur). Skicka ändringen när byte delas ut. |
| Gruppchatt | Använd taggen `MSG_CHAT` för en sträng som skrivs med `BufferWriter.Write(string)`. Spelaren med skrivrätt sänder ut meddelandet på nytt och kan filtrera skräppost. |

## Fullständig källkod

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

## Se även

[Nätverk](../../networking.md) går igenom SendType, adressering och MTU. Avsnittet om [nätverkshändelser](../../events.md#networking-events) listar `OnPlayerJoined` och `OnPlayerLeft`, som skriptet använder för att överlåta skrivrätten. I [Turbaserat spel](turn-based.md) finns en enklare tillståndsmaskin där också bara en spelare har skrivrätt.
