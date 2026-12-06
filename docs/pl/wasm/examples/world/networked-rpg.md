---
title: Sieciowe RPG
description: W tym wieloosobowym RPG drużyną w świecie zarządza gracz o najniższym identyfikatorze sieciowym. Członkowie drużyny zdobywają XP, awansują na kolejne poziomy i widzą statystyki pozostałych dzięki synchronizacji migawek stanu.
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "6dbf374bdd64"
---

W wieloosobowej wersji [gry RPG](rpg.md) jedna drużyna w świecie może liczyć do 64 graczy. Jeden z nich przechowuje obowiązujący stan drużyny (`List<PartyMember>`) i obsługuje wszystkie akcje. Gdy pozostali wysyłają żądania `MSG_ATTACK`, `MSG_REST` lub `MSG_JOIN_REQUEST`, gracz zarządzający stanem sprawdza je, wykonuje odpowiednią akcję i rozsyła pełną migawkę stanu. Każdy klient samodzielnie wybiera do tej roli gracza o najniższym identyfikatorze sieciowym z listy zwracanej przez `Player.GetAllPlayers()`. Stan jest przechowywany wyłącznie w pamięci, więc utrzymuje się, dopóki w instancji pozostaje ktoś z ostatnią migawką, i przepada, gdy wszyscy wyjdą. Aby zachować go na dłużej, dodaj trwały zapis przez `FileStorage`. Skrypt korzysta z `LocalPlayer.PlayerObject`, `Player.GetAllPlayers()` i `Networking`.

## Konfiguracja sceny [#scene-setup]

Dodaj etykiety TMP. W `partyLabel` będą wyświetlane statystyki wszystkich członków drużyny, a w `statusLabel` komunikaty o wyniku akcji. Dodaj przyciski Attack i Rest, a następnie przypisz im metody z atrybutem `[ExternallyVisible]`, odpowiednio `OnAttackClicked` i `OnRestClicked`. Umieść komponent `NetworkedRpg` na obiekcie głównym świata.

## Wybór gracza zarządzającego stanem [#authority-model]

Naturalnym wyborem byłby właściciel instancji, ale metoda `Networking.GetInstanceOwner()` w obecnym buildzie gry ma jedynie zastępczą implementację, która nie zwraca rzeczywistego gracza. Warunek `GetInstanceOwner() == LocalPlayer.PlayerObject` jest więc fałszywy u każdego klienta. Skrypt sam wybiera gracza zarządzającego stanem. Metoda `GetAuthority()` zwraca gracza o najniższym identyfikatorze sieciowym z listy uzyskanej przez `Player.GetAllPlayers()`. Identyfikatory nadaje serwer i wszyscy klienci otrzymują te same wartości, więc wybór wszędzie pada na tę samą osobę. Przy wyborze pomiń kolejność na liście zwracanej przez `GetAllPlayers()`, ponieważ różni się ona u poszczególnych klientów.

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

## Protokół wiadomości [#message-protocol]

| Znacznik | Nazwa | Nadawca → odbiorca | Dane |
| --- | --- | --- | --- |
| 1 | `MSG_JOIN_REQUEST` | dowolny gracz → gracz zarządzający stanem | (brak) |
| 2 | `MSG_STATE` | gracz zarządzający stanem → wszyscy | liczba członków drużyny jako `int` + 18 bajtów na członka |
| 3 | `MSG_ATTACK` | dowolny gracz → gracz zarządzający stanem | (brak) |
| 4 | `MSG_REST` | dowolny gracz → gracz zarządzający stanem | (brak) |

Dane jednego członka drużyny zajmują 18 bajtów.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

Migawka stanu czteroosobowej drużyny zajmuje 77 bajtów. Na znacznik przypada jeden bajt, na liczbę członków cztery, a na ich dane 4 × 18. Skrypt tworzy `BufferWriter` z buforem o dokładnie takiej pojemności początkowej (`5 + party.Count * 18`), a w razie potrzeby bufor się powiększa.

## Uwagi projektowe [#design-notes]

Przechowuj stan drużyny w zwartej strukturze (`PartyMember`) zawierającej wyłącznie pola, które podlegają synchronizacji. Uchwyty do obiektów Unity, takich jak `Player` czy `Transform`, trzymaj poza synchronizowanym stanem. Przesyłaj `netId`, a gdy potrzebny jest obiekt gracza, odszukaj go po stronie klienta za pomocą `Player.GetAllPlayers()`. Do identyfikacji w obrębie sesji użyj `GetNetworkId()`, a do trwałej identyfikacji `GetUserId()`, które wymaga uprawnienia `AccessUserIdentity`. Metoda `GetUsername()` się do tego nie nadaje, ponieważ nazwy użytkowników mogą się zmieniać.

Drużyna zachowuje stan także wtedy, gdy zarządzanie nim przechodzi na innego gracza. Gdy ktoś opuszcza instancję, `OnPlayerLeft` wywołuje `IsAuthority(player)` i wskazuje gracza, którego należy pominąć przy wyborze, ponieważ podczas obsługi zdarzenia może on jeszcze figurować na liście. Jeśli odchodzi gracz zarządzający stanem, warunek spełnia gracz z najniższym identyfikatorem sieciowym spośród pozostałych. Ma już ostatnią otrzymaną migawkę, więc dopisuje się do drużyny, jeśli go w niej brakuje, usuwa z niej gracza, który wyszedł, i ponownie rozsyła stan. Migawki mogą się nadpisywać. Jeśli gracz wyśle `MSG_JOIN_REQUEST`, gdy w drodze jest już `MSG_STATE`, otrzyma w krótkim odstępie dwie migawki, z których obowiązuje druga.

Akceptuj `MSG_STATE` wyłącznie od gracza zarządzającego stanem. Przed zmianą stanu sprawdź warunek `sender == GetAuthority()`, a podczas odbioru danych kontroluj granice tablicy. Ponieważ złośliwy nadawca może zadeklarować `count = 2147483647`, przed alokacją ogranicz liczbę członków do rozsądnej wartości, w tym przykładzie do 64.

Rozsyłaj migawki wyłącznie po rzeczywistej zmianie stanu, na przykład po trafieniu, dołączeniu lub wyjściu gracza albo po przejęciu zarządzania stanem. Przy tej liczbie graczy pełna migawka jest wystarczająco mała, a jej obsługa prostsza od przesyłania zmian osobno dla każdej statystyki. Przesyłanie samych zmian względem poprzedniego stanu zaczyna się opłacać przy setkach członków drużyny lub przy szczegółowej synchronizacji pozycji.

Przed wprowadzeniem trwałego zapisu `party` przez `FileStorage` ustal, co ma się dziać z zapisanym stanem, gdy gracz nim zarządzający opuści instancję i ktoś inny będzie musiał go przejąć. Dodaj zapis tylko wtedy, gdy wymaga go projekt gry.

## Walidator [#validator]

Wklej zawartość pliku `NetworkedRpg.cs` do [walidatora](../../validator.mdx) i wybierz kontekst **World**. Skrypt definiuje funkcje obsługi zdarzeń gry `OnPlayerJoined` i `OnPlayerLeft`.

Struktura `PartyMember` zawiera wyłącznie pola typów prostych i ma atrybut `[Serializable]`, dzięki czemu można oznaczyć `List<PartyMember>` atrybutem `[WasmSerialized]`. Podobnie jak inne własne typy z obsługą serializacji, struktura ma deklarację `partial`, która pozwala generatorowi kodu źródłowego CCK ją rozszerzyć.

## Rozszerzenia [#extending-it]

| Rozszerzenie | Pomysł |
| --- | --- |
| Drużyna zachowywana między sesjami | Gracz zarządzający stanem zapisuje `party` do `FileStorage` przy każdym rozesłaniu stanu. Jego następca odczytuje zapis przez `Load()`, gdy przejmuje tę rolę. Ustal, czy stan należy do świata, czy do konkretnych użytkowników. |
| Wrodzy NPC | Symuluj ich u gracza zarządzającego stanem. Umieść NPC w `party` i oznacz ich ujemnym `netId`, traktując bit znaku jako flagę. Akcje klientów nie mogą ich wybierać jako celu. |
| Ekwipunek i łupy | Trzymaj przedmioty w osobnej tablicy dla każdego członka drużyny, bo pole tablicowe sprawiłoby, że `PartyMember` przestałby być prostą strukturą. Gdy wypadnie łup, prześlij samą zmianę. |
| Czat drużynowy | Dodaj znacznik `MSG_CHAT` i zapisuj tekst wiadomości przez `BufferWriter.Write(string)`. Gracz zarządzający stanem rozsyła wiadomość dalej, dzięki czemu może odfiltrować spam. |

## Pełny kod źródłowy [#full-source]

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

## Powiązane strony [#related]

Strona [Komunikacja sieciowa](../../networking.md) omawia SendType, adresowanie i MTU, a sekcja [zdarzeń sieciowych](../../events.md#networking-events) wymienia `OnPlayerJoined` i `OnPlayerLeft`, które umożliwiają przejęcie zarządzania stanem. Prostszy przykład maszyny stanów, w której stanem zarządza jeden gracz, znajduje się w opisie [gry turowej](turn-based.md).
