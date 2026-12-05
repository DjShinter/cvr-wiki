---
title: Sieciowe RPG
description: Wieloosobowa gra RPG w świecie, w której gracz z najniższym identyfikatorem sieciowym zarządza drużyną, a jej członkowie zdobywają XP, awansują i widzą swoje statystyki dzięki synchronizacji migawek stanu.
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "6dbf374bdd64"
---

To wieloosobowa wersja [gry RPG](rpg.md), w której do jednej drużyny w świecie może dołączyć maksymalnie 64 graczy. Jeden z nich zarządza stanem drużyny (`List<PartyMember>`) i przetwarza wszystkie akcje. Pozostali gracze wysyłają mu żądania `MSG_ATTACK`, `MSG_REST` lub `MSG_JOIN_REQUEST`. Gracz zarządzający stanem sprawdza żądania, wykonuje akcje i rozsyła pełną migawkę stanu. Tę rolę pełni gracz z najniższym identyfikatorem sieciowym. Każdy klient ustala to samodzielnie na podstawie `Player.GetAllPlayers()`. Stan jest przechowywany w pamięci. Utrzymuje się, dopóki w instancji pozostaje ktoś z ostatnią migawką, i przepada, gdy wszyscy wyjdą. Jeśli chcesz go zachować na dłużej, dodaj zapis przez `FileStorage`. Skrypt korzysta z `LocalPlayer.PlayerObject`, `Player.GetAllPlayers()` i `Networking`.

## Konfiguracja sceny

Dodaj dwie etykiety TMP: `partyLabel` wyświetla statystyki wszystkich członków drużyny, a `statusLabel` pokazuje wynik akcji. Dodaj przyciski Attack i Rest i podepnij je do metod z atrybutem `[ExternallyVisible]`, odpowiednio `OnAttackClicked` i `OnRestClicked`. Dodaj komponent `NetworkedRpg` do głównego obiektu świata.

## Kto zarządza stanem

Naturalnym wyborem byłby gracz zwrócony przez `Networking.GetInstanceOwner()`, ale w obecnej kompilacji gry ta metoda ma pustą implementację i nie zwraca rzeczywistego gracza. Warunek `GetInstanceOwner() == LocalPlayer.PlayerObject` jest więc fałszywy u każdego klienta. Skrypt sam wybiera gracza zarządzającego stanem. `GetAuthority()` pobiera przez `Player.GetAllPlayers()` listę graczy i zwraca tego z najniższym identyfikatorem sieciowym. Identyfikatory przydziela serwer i wszyscy klienci widzą te same wartości, więc wybierają tego samego gracza. Kolejność na liście z `GetAllPlayers()` różni się między klientami, więc nie opieraj na niej wyboru.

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

## Protokół wiadomości

| Znacznik | Nazwa | Nadawca → odbiorca | Dane |
| --- | --- | --- | --- |
| 1 | `MSG_JOIN_REQUEST` | dowolny gracz → gracz zarządzający stanem | (brak) |
| 2 | `MSG_STATE` | gracz zarządzający stanem → wszyscy | liczba członków drużyny jako `int` + 18 bajtów na członka |
| 3 | `MSG_ATTACK` | dowolny gracz → gracz zarządzający stanem | (brak) |
| 4 | `MSG_REST` | dowolny gracz → gracz zarządzający stanem | (brak) |

Dane każdego członka zajmują 18 bajtów.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

Migawka stanu czteroosobowej drużyny zajmuje 77 bajtów. Jeden bajt przypada na znacznik, cztery na liczbę członków, a pozostałe 4 × 18 na ich dane. `BufferWriter` otrzymuje dokładnie taką pojemność początkową (`5 + party.Count * 18`) i w razie potrzeby powiększa bufor.

## Uwagi projektowe

Przechowuj stan drużyny w zwartej strukturze (`PartyMember`), która zawiera tylko pola przesyłane przez sieć. Zamiast umieszczać w synchronizowanym stanie odwołania do obiektów Unity, takich jak `Player` czy `Transform`, przesyłaj `netId`. Gdy potrzebujesz obiektu gracza, znajdź go lokalnie przez `Player.GetAllPlayers()`. Do identyfikacji użyj `GetNetworkId()` w obrębie sesji albo `GetUserId()`, jeśli potrzebujesz trwałego identyfikatora. Druga metoda wymaga uprawnienia `AccessUserIdentity`. Nazwy użytkowników mogą się zmieniać, więc nie używaj do tego `GetUsername()`.

Drużyna zachowuje stan po zmianie gracza, który nim zarządza. Gdy ktoś opuszcza instancję, `OnPlayerLeft` wywołuje `IsAuthority(player)` z odchodzącym graczem jako argumentem. Sprawdzenie pomija tego gracza, bo podczas obsługi zdarzenia wciąż może on figurować na liście. Jeśli wyjdzie gracz zarządzający stanem, warunek spełni ten z kolejnym najniższym identyfikatorem sieciowym. Ma już ostatnią otrzymaną migawkę, więc dopisuje do niej siebie, jeśli go w niej brakuje, usuwa odchodzącego gracza i rozsyła zaktualizowany stan. Kolejne migawki mogą się nadpisywać. Jeśli `MSG_JOIN_REQUEST` nowego gracza minie się z wysłaną już wiadomością `MSG_STATE`, klient dostanie dwie migawki w krótkim odstępie i zastosuje drugą.

Przyjmuj `MSG_STATE` wyłącznie od gracza, który obecnie zarządza stanem. Zanim cokolwiek zmienisz, sprawdź `sender == GetAuthority()`, a przy odbiorze danych sprawdź też granice tablicy. Złośliwy nadawca może zadeklarować `count = 2147483647`, więc przed przydzieleniem pamięci zastosuj rozsądny limit, tutaj 64.

Rozsyłaj stan tylko wtedy, gdy rzeczywiście się zmienia, na przykład po trafieniu, dołączeniu lub wyjściu gracza albo po przekazaniu zarządzania stanem. Przy tej skali pełna migawka jest wystarczająco mała i prostsza w obsłudze niż osobne aktualizacje każdej statystyki. Przesyłanie samych różnic zaczyna się opłacać przy setkach członków lub gdy synchronizujesz pozycje z dużą szczegółowością.

Zanim zaczniesz zapisywać `party` w `FileStorage`, ustal, co powinno się dziać z zapisem, gdy gracz zarządzający stanem wychodzi i ktoś musi przejąć jego rolę. Dodaj trwały zapis tylko wtedy, gdy wymaga tego projekt gry.

## Walidator

Wklej `NetworkedRpg.cs` do [walidatora](../../validator.mdx) i wybierz kontekst **World**. Skrypt definiuje funkcje obsługi zdarzeń gry `OnPlayerJoined` i `OnPlayerLeft`.

`PartyMember` to struktura `[Serializable]` złożona z typów prostych. Dzięki temu możesz oznaczyć `List<PartyMember>` atrybutem `[WasmSerialized]`. Tak jak każdy własny typ z obsługą serializacji, struktura jest zadeklarowana jako `partial`, żeby generator kodu źródłowego CCK mógł ją rozszerzyć.

## Rozszerzenia

| Rozszerzenie | Pomysł |
| --- | --- |
| Drużyna zachowywana między sesjami | Gracz zarządzający stanem zapisuje `party` do `FileStorage` przy każdym rozesłaniu stanu. Jego następca odczytuje zapis przez `Load()`, gdy przejmuje tę rolę. Ustal, czy stan należy do świata, czy do konkretnych użytkowników. |
| Wrodzy NPC | Symuluj ich u gracza zarządzającego stanem. Umieść NPC w `party` i oznacz ich ujemnym `netId`, traktując bit znaku jako flagę. Akcje klientów nie mogą ich wybierać jako celu. |
| Ekwipunek i łupy | Trzymaj przedmioty w osobnej tablicy dla każdego członka drużyny, bo pole tablicowe sprawiłoby, że `PartyMember` przestałby być prostą strukturą. Gdy wypadnie łup, prześlij samą zmianę. |
| Czat drużynowy | Dodaj znacznik `MSG_CHAT` i zapisuj tekst wiadomości przez `BufferWriter.Write(string)`. Gracz zarządzający stanem rozsyła wiadomość dalej, dzięki czemu może odfiltrować spam. |

## Pełny kod źródłowy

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

## Powiązane strony

[Komunikacja sieciowa](../../networking.md) opisuje SendType, adresowanie i MTU. Sekcja [zdarzeń sieciowych](../../events.md#networking-events) wymienia `OnPlayerJoined` i `OnPlayerLeft`, które obsługują przekazanie zarządzania stanem. Prostszy przykład maszyny stanów, w której stanem zarządza jeden gracz, znajdziesz w opisie [gry turowej](turn-based.md).
