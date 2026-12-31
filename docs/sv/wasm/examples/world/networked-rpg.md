---
title: Nätverkssynkroniserat rollspel
description: "Rollspel för flera spelare i en värld där spelaren med lägst nätverks-ID leder gruppen och medlemmarna får XP, går upp i nivå och ser varandras spelvärden."
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "24d9ba3af489"
---

I den här flerspelarversionen av [rollspelet](rpg.md) kan upp till 64 spelare bilda en gemensam grupp i en värld. En spelare har skrivrätt, förvaltar gruppens gemensamma tillstånd (`List<PartyMember>`) och behandlar varje åtgärd. Övriga spelare skickar begäranden med `MSG_ATTACK`, `MSG_REST` eller `MSG_JOIN_REQUEST`. Spelaren med skrivrätt validerar och utför åtgärderna och sänder ut en fullständig ögonblicksbild. Skrivrätten tillhör spelaren med lägst nätverks-ID, vilket varje klient själv avgör med `Player.GetAllPlayers()`. Tillståndet finns bara i minnet och bevaras så länge någon med den senaste ögonblicksbilden finns kvar i instansen. När alla lämnar försvinner tillståndet. För längre lagring kan sparning med `FileStorage` läggas till. Skriptet använder `LocalPlayer.PlayerObject`, `Player.GetAllPlayers()` och `Networking` och är avsett för världar.

## Scenkonfiguration [#scene-setup]

Lägg till två TMP-etiketter, `partyLabel` för alla medlemmars spelvärden och `statusLabel` för återkoppling vid åtgärder. Lägg också till knapparna Attackera och Vila och koppla dem till metoderna med attributet `[ExternallyVisible]`, `OnAttackClicked` respektive `OnRestClicked`. Placera komponenten `NetworkedRpg` på ett GameObject i världen och dra in båda etiketterna.

## Tilldelning av skrivrätt [#authority-model]

`Networking.GetInstanceOwner()` vore ett naturligt sätt att utse spelaren med skrivrätt, men i den aktuella spelbuilden är metoden en platshållare som inte returnerar någon faktisk spelare. Ett villkor som `GetInstanceOwner() == LocalPlayer.PlayerObject` blir därför aldrig sant på någon klient. Skriptet utser själv spelaren med skrivrätt. `GetAuthority()` returnerar spelaren med lägst nätverks-ID från `Player.GetAllPlayers()`. Eftersom servern tilldelar nätverks-ID:n och alla klienter ser samma ID:n kommer klienterna överens om samma spelare. Ordningen i `GetAllPlayers()` kan inte användas för detta eftersom den varierar mellan klienterna.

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
| 2 | `MSG_STATE` | Spelaren med skrivrätt → alla | Antal gruppmedlemmar som `int` följt av 18 byte per medlem |
| 3 | `MSG_ATTACK` | Valfri spelare → spelaren med skrivrätt | Inga |
| 4 | `MSG_REST` | Valfri spelare → spelaren med skrivrätt | Inga |

Varje gruppmedlem upptar 18 byte.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

En ögonblicksbild med fyra spelare upptar 77 byte, varav en byte för taggen, fyra för antalet medlemmar och 4 × 18 byte för medlemsuppgifterna. En `BufferWriter` skapas med exakt den kapaciteten (`5 + party.Count * 18`) och växer vid behov.

## Skriptets utformning [#design-notes]

Lagra gruppens tillstånd i en kompakt struktur (`PartyMember`) med enbart de fält som faktiskt synkroniseras. Objektreferenser som `Player` och `Transform` ska hållas utanför det synkroniserade tillståndet eftersom de bara har betydelse på den klient som har dem. Skicka `netId` och slå upp spelaren lokalt via `Player.GetAllPlayers()` vid behov. För att identifiera spelaren används `GetNetworkId()` (inom sessionen) eller `GetUserId()` (beständigt, kräver `AccessUserIdentity`). Använd aldrig `GetUsername()` eftersom användarnamn kan ändras.

Gruppen finns kvar när skrivrätten överlåts. När en spelare lämnar anropar `OnPlayerLeft` metoden `IsAuthority(player)` så att spelaren som lämnar undantas från kontrollen, eftersom spelaren fortfarande kan finnas i listan medan händelsen behandlas. Om spelaren med skrivrätt lämnade instansen är det nu spelaren med näst lägst nätverks-ID som klarar kontrollen. Den spelaren har redan den senast mottagna ögonblicksbilden, lägger till sig själv om posten saknas, tar bort medlemmen som lämnade och sänder ut ögonblicksbilden på nytt. En ögonblicksbild får skriva över en tidigare. Om en spelare som ansluter senare skickar `MSG_JOIN_REQUEST` samtidigt som `MSG_STATE` redan är på väg får spelaren två tillstånd tätt efter varandra och det andra gäller.

Godta bara `MSG_STATE` från den aktuella spelaren med skrivrätt genom att kontrollera `sender == GetAuthority()` innan något tillstånd ändras. Kontrollera även arraygränserna vid mottagning. En illvillig avsändare kan ange `count = 2147483647`, så begränsa antalet till ett rimligt värde (64 här) före allokeringen.

Sänd bara ut tillståndet när det faktiskt ändras (vid en träff, när en spelare ansluter eller lämnar eller när skrivrätten överlåts), aldrig i varje bildruta. En fullständig ögonblicksbild är enklare än separata differenser per spelvärde och tillräckligt liten vid den här gruppstorleken. Protokoll som enbart skickar ändringar börjar löna sig med hundratals medlemmar eller detaljerade positionsdata.

Att spara `party` med `FileStorage` kräver eftertanke eftersom det påverkar överföringen av tillståndet när spelaren med skrivrätt lämnar instansen. Lägg bara till beständig lagring om spelets utformning kräver det och lös först frågan om överföringen.

## Testning [#test-it]

Ladda upp världen och anslut till samma instans med minst två klienter (andra spelare eller extra konton). Build & Test läser bara in världen på den lokala klienten.

1. Kontrollera att gruppetiketten på varje klient listar samtliga medlemmar efter nätverks-ID.
2. Tryck på Attackera på en klient utan skrivrätt. Spelarens XP ökar på alla klienter när spelaren med skrivrätt har utfört åtgärden.
3. Låt en ny spelare ansluta. Spelaren visas i gruppen på nivå 1.
4. Låt spelaren med skrivrätt lämna instansen. Spelaren med näst lägst nätverks-ID tar över, bevarar gruppen och tar bort medlemmen som lämnade.

## Skriptvalideraren [#validator]

Klistra in `NetworkedRpg.cs` i [skriptvalideraren](../../validator.mdx) med kontexten **World**. Skriptet definierar spelhändelserna `OnPlayerJoined` och `OnPlayerLeft`.

`PartyMember` är en struktur med primitiva typer och attributet `[Serializable]`, vilket gör att `List<PartyMember>` kan märkas med `[WasmSerialized]`. Liksom alla egna serialiserbara typer deklareras den som `partial` så att CCK kan generera koden som sparar den.

## Utökningar [#extending-it]

| Utökning | Idé |
| --- | --- |
| Beständig grupp mellan sessioner | Spelaren med skrivrätt skriver `party` till `FileStorage` vid varje utsändning. Nästa spelare som får skrivrätt läser in tillståndet med `Load()` vid övertagandet. Avgör om tillståndet tillhör världen eller enskilda användare. |
| Fientliga NPC:er | Simulera dem på klienten med skrivrätt. NPC:erna ingår i `party` med teckenbiten i `netId` som flagga för negativa ID:n, och klienternas åtgärder kan inte riktas mot dem. |
| Föremålslista och utdelning av byte | Lagra föremålen i en separat array per medlem (ett arrayfält skulle göra att `PartyMember` inte längre är en enkel struktur) och skicka ändringen när byte delas ut. |
| Gruppchatt | Använd taggen `MSG_CHAT` för en sträng som skrivs med `BufferWriter.Write(string)`. Spelaren med skrivrätt sänder meddelandet vidare och kan därmed filtrera skräppost. |

## Fullständig källkod [#full-source]

Källkoden finns också att ladda ned som [/assets/examples/world/NetworkedRpg.cs](/assets/examples/world/NetworkedRpg.cs).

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

[Nätverk](../../networking.md) beskriver SendType, adressering och gränser för meddelandestorlek. Avsnittet om [spelarhändelser](../../events.md#player-events) listar `OnPlayerJoined` och `OnPlayerLeft`, som styr överlåtelsen av skrivrätt. [Turbaserat spel](turn-based.md) visar en enklare tillståndsmaskin med en enda spelare som har skrivrätt.
