---
title: Sieciowe RPG
description: Wieloosobowe RPG w świecie, w którym drużyną zarządza gracz o najniższym identyfikatorze sieciowym, a jej członkowie zdobywają XP, awansują na kolejne poziomy i widzą wzajemnie swoje statystyki dzięki synchronizacji migawek stanu.
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "597ec4b47e64"
---

W wieloosobowej wersji [RPG](rpg.md) do wspólnej drużyny w świecie może należeć maksymalnie 64 graczy. Jeden z nich zarządza drużyną, przechowuje jej obowiązujący stan (`List<PartyMember>`) i obsługuje każdą akcję. Pozostali gracze wysyłają żądania `MSG_ATTACK`, `MSG_REST` lub `MSG_JOIN_REQUEST`, a gracz zarządzający stanem weryfikuje je, wprowadza wynikające z nich zmiany i rozsyła pełną migawkę stanu. Rolę tę pełni gracz o najniższym identyfikatorze sieciowym, którego każdy klient sam wybiera na podstawie listy `Player.GetAllPlayers()`. Stan pozostaje tylko w pamięci, więc zachowuje się go, dopóki w instancji przebywa ktoś z ostatnią migawką. Przepada, gdy wszyscy opuszczą instancję. Aby zachować stan na dłużej, dodaj trwały zapis danych przez `FileStorage`. Skrypt korzysta z `LocalPlayer.PlayerObject`, `Player.GetAllPlayers()` i `Networking` i jest przeznaczony do użycia w świecie.

## Konfiguracja sceny [#scene-setup]

Dodaj dwie etykiety TMP, `partyLabel` do wyświetlania statystyk wszystkich członków drużyny i `statusLabel` do komunikatów o wyniku akcji. Dodaj również przyciski Attack i Rest oraz przypisz im odpowiednio metody z atrybutem `[ExternallyVisible]`, czyli `OnAttackClicked` i `OnRestClicked`. Umieść komponent `NetworkedRpg` na obiekcie GameObject w świecie i przeciągnij do niego obie etykiety.

## Wybór gracza zarządzającego stanem [#authority-model]

Naturalnym wyborem byłby właściciel instancji, ale w obecnym buildzie gry metoda `Networking.GetInstanceOwner()` ma zastępczą implementację, która nie zwraca rzeczywistego gracza. Warunek taki jak `GetInstanceOwner() == LocalPlayer.PlayerObject` jest więc zawsze fałszywy u wszystkich klientów. Skrypt sam wyznacza gracza zarządzającego stanem. Metoda `GetAuthority()` zwraca z listy `Player.GetAllPlayers()` gracza o najniższym identyfikatorze sieciowym. Identyfikatory przydziela serwer i każdy klient widzi te same wartości, więc wszyscy klienci wybierają tę samą osobę. Przy wyborze pomiń kolejność na liście zwracanej przez `GetAllPlayers()`, ponieważ jest inna u poszczególnych klientów.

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

| Znacznik | Nazwa | Nadawca → odbiorca | Dane wiadomości |
| --- | --- | --- | --- |
| 1 | `MSG_JOIN_REQUEST` | dowolny gracz → gracz zarządzający stanem | (brak) |
| 2 | `MSG_STATE` | gracz zarządzający stanem → wszyscy | liczba członków drużyny (`int`) + 18 bajtów na członka |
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

Migawka dla 4 graczy zajmuje 77 bajtów. Na znacznik przypada 1 bajt, na liczbę członków 4 bajty, a na ich dane 4 × 18 bajtów. Przy tworzeniu `BufferWriter` skrypt ustawia dokładnie taką pojemność (`5 + party.Count * 18`), która w razie potrzeby może wzrosnąć.

## Uwagi projektowe [#design-notes]

Przechowuj stan drużyny w zwartej strukturze (`PartyMember`), zawierającej tylko pola podlegające synchronizacji. Pomiń w synchronizowanym stanie referencje do obiektów, takich jak `Player` czy `Transform`, ponieważ mają znaczenie jedynie na kliencie, który je przechowuje. Przesyłaj `netId`, a gdy potrzebny jest gracz, wyszukaj go lokalnie za pomocą `Player.GetAllPlayers()`. Do identyfikowania graczy używaj `GetNetworkId()` (na czas sesji) lub `GetUserId()` (trwały identyfikator, wymaga `AccessUserIdentity`). Unikaj `GetUsername()`, ponieważ nazwy graczy mogą się zmieniać.

Drużyna zachowuje stan po zmianie gracza zarządzającego stanem. Gdy gracz opuszcza instancję, zdarzenie `OnPlayerLeft` wywołuje `IsAuthority(player)` z odchodzącym graczem jako osobą pomijaną, ponieważ w trakcie obsługi zdarzenia może on jeszcze znajdować się na liście. Jeśli wyszedł gracz zarządzający stanem, warunek spełni gracz o kolejnym najniższym identyfikatorze sieciowym. Ma już ostatnią odebraną migawkę, więc w razie potrzeby dodaje siebie do drużyny, usuwa odchodzącego członka i ponownie rozsyła stan. Migawki mogą się wzajemnie nadpisywać. Jeśli wysłane przez gracza, który dołączył później, żądanie `MSG_JOIN_REQUEST` minie się w drodze z wiadomością `MSG_STATE`, gracz otrzyma w krótkim odstępie dwa stany i obowiązywać będzie drugi z nich.

Akceptuj `MSG_STATE` jedynie od aktualnego gracza zarządzającego stanem. Przed wprowadzeniem zmian sprawdź `sender == GetAuthority()`, a przy odbiorze sprawdź granice tablicy. Nadawca działający w złej wierze mógłby podać `count = 2147483647`, więc przed alokacją ogranicz tę wartość do rozsądnej liczby (w tym przykładzie 64).

Rozsyłaj stan tylko wtedy, gdy rzeczywiście się zmienia (trafienie, dołączenie lub odejście gracza, przekazanie zarządzania stanem), pomijając rozsyłanie w każdej klatce. Jedna pełna migawka jest prostsza od osobnych zmian poszczególnych statystyk i ma wystarczająco mały rozmiar przy tej liczbie graczy. Protokoły przesyłające zmiany względem poprzedniego stanu zaczynają się opłacać przy setkach członków drużyny lub szczegółowych danych o położeniu.

Przed wprowadzeniem trwałego zapisu `party` przez `FileStorage` rozważ sposób działania gry. Trwały zapis komplikuje przekazywanie stanu po wyjściu gracza, który nim zarządza, więc dodawaj go tylko wtedy, gdy wymagają tego założenia gry. Najpierw zaplanuj sposób przekazywania stanu.

## Testowanie [#test-it]

Prześlij świat i dołącz do tej samej instancji z co najmniej dwóch klientów (inni gracze lub drugie konta). Funkcja Build & Test wczytuje świat tylko na lokalnym kliencie.

1. Sprawdź, czy etykieta drużyny u każdego klienta wyświetla wszystkich członków według identyfikatorów sieciowych.
2. Naciśnij Attack na kliencie gracza, który nie zarządza stanem. Po zatwierdzeniu akcji przez gracza zarządzającego stanem XP atakującego wzrasta u wszystkich klientów.
3. Poproś nowego gracza o dołączenie. Pojawia się w drużynie na poziomie 1.
4. Poproś gracza zarządzającego stanem o opuszczenie instancji. Zarządzanie przejmuje gracz o kolejnym najniższym identyfikatorze sieciowym, zachowuje drużynę i usuwa gracza, który wyszedł.

## Walidator [#validator]

Wklej `NetworkedRpg.cs` do [walidatora](../../validator.mdx) i wybierz kontekst **World**. Skrypt definiuje obsługę zdarzeń gry `OnPlayerJoined` i `OnPlayerLeft`.

`PartyMember` jest strukturą oznaczoną atrybutem `[Serializable]`, złożoną z typów prostych, dzięki czemu `List<PartyMember>` można oznaczyć atrybutem `[WasmSerialized]`. Podobnie jak każdy własny typ z obsługą serializacji, struktura jest zadeklarowana jako `partial`, aby CCK mógł wygenerować kod do jej zapisu.

## Rozbudowa przykładu [#extending-it]

| Rozszerzenie | Sposób realizacji |
| --- | --- |
| Zachowanie drużyny między sesjami | Gracz zarządzający stanem zapisuje `party` do `FileStorage` przy każdym rozesłaniu migawki, a kolejny gracz w tej roli wczytuje dane za pomocą `Load()` po jej przejęciu. Ustal, czy stan należy do świata, czy do konkretnych użytkowników. |
| Przeciwnicy NPC | Symuluj ich na kliencie zarządzającym stanem. NPC należą do `party`, a ich wartości `netId` mają ustawiony bit znaku. Żadna akcja klienta nie może być na nich skierowana. |
| Ekwipunek i łupy | Przechowuj przedmioty w osobnej tablicy dla każdego członka (pole tablicowe sprawiłoby, że `PartyMember` przestałaby być prostą strukturą) i wysyłaj zmianę względem poprzedniego stanu po pojawieniu się łupu. |
| Czat drużyny | Użyj znacznika `MSG_CHAT` z ciągiem znaków zapisanym przez `BufferWriter.Write(string)`. Gracz zarządzający stanem rozsyła wiadomość dalej, dzięki czemu może filtrować spam. |

## Pełny kod źródłowy [#full-source]

Plik można też pobrać z [/assets/examples/world/NetworkedRpg.cs](/assets/examples/world/NetworkedRpg.cs).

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

## Powiązane tematy [#related]

Strona [Komunikacja sieciowa](../../networking.md) opisuje SendType, adresowanie i limity rozmiaru wiadomości, a sekcja [Zdarzenia graczy](../../events.md#player-events) wymienia `OnPlayerJoined` i `OnPlayerLeft`, które pozwalają przekazać zarządzanie stanem. Prostszy przykład maszyny stanów z jednym graczem zarządzającym stanem przedstawia [gra turowa](turn-based.md).
