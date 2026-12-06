---
title: "Parametry komponentu Animator"
description: "Odczyt i zapis parametrów komponentu Animator avatara w ChilloutVR, w tym 25 parametrów podstawowych, przekazywanie ich wartości innym graczom, prefiks # parametrów lokalnych oraz dostęp ze skryptów."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "627de9fda7c4"
---

Gra steruje 25 parametrami komponentu Animator avatara, wymienionymi w `AvatarDefinitions.CoreParameter`. Aby gra aktualizowała taki parametr, zadeklaruj go pod właściwą nazwą i z odpowiednim typem. Skrypty, OSC i menu AAS nie mogą zapisywać tych parametrów. Klienci innych graczy pobierają ich wartości z pakietu ruchu gracza korzystającego z avatara albo obliczają je u siebie, a za synchronizację pozostałych parametrów odpowiada funkcja [Advanced Avatar Settings](/avatars/aas-bookkeeping/) (AAS).

## Parametry podstawowe [#core-parameters]

Wszystkie 25 parametrów podstawowych jest dla [zewnętrznych mechanizmów zapisu](/avatars/parameter-setters/) dostępnych wyłącznie do odczytu. Sama gra zmienia ich wartości za pośrednictwem właściwości o określonych typach w `AvatarAnimatorManager`.

| Nazwa | Typ | Źródło wartości u innych graczy | Uwagi |
| --- | --- | --- | --- |
| `MovementX` | `float` | pakiet ruchu | Sygnał sterowania ruchem w bok. Dla lokalnego gracza gra mnoży sygnał przez mnożnik sprintu, po czym dzieli wynik przez mnożnik sprintu świata, dzięki czemu przy chodzeniu wartość pozostaje poniżej `1.0`, a przy sprincie osiąga `1.0`. |
| `MovementY` | `float` | pakiet ruchu | Sygnał sterowania ruchem do przodu, skalowany tak samo jak przy ruchu w bok. |
| `Grounded` | `bool` | flaga ruchu | Flaga jest ustawiona, gdy gracz ma kontakt z podłożem, pływa, siedzi lub gra jest wstrzymana. |
| `Crouching` | `bool` | flaga ruchu | Stan kucania. |
| `Prone` | `bool` | flaga ruchu | Stan leżenia. |
| `Flying` | `bool` | flaga ruchu | Flaga jest ustawiona podczas lotu lub korzystania ze sterowania w stanie nieważkości. |
| `Sitting` | `bool` | flaga ruchu | Flaga jest ustawiona, gdy gracz zajmuje siedzenie. |
| `Swimming` | `bool` | flaga ruchu | Flaga jest ustawiona, gdy kontroler korzysta z animacji pływania. |
| `GestureLeft` | `float` | pakiet ruchu | Wartość gestu lewej dłoni (zob. [Gesty dłoni](/avatars/hand-gestures/)). |
| `GestureRight` | `float` | pakiet ruchu | Wartość gestu prawej dłoni. |
| `GestureLeftIdx` | `int` | obliczany lokalnie | Wynik `Mathf.RoundToInt(GestureLeft)`, aktualizowany przy każdym zapisie `GestureLeft`. |
| `GestureRightIdx` | `int` | obliczany lokalnie | Wartość dla prawej dłoni, obliczana na tej samej zasadzie. |
| `Toggle` | `int` | pakiet ruchu (bajt) | Indeks wybranego stanu przełącznika, od `0` do `7`. |
| `Emote` | `int` | pakiet ruchu (bajt) | Wartość `0` oznacza brak emotki, a wartości od `1` do `8` uruchamiają odpowiednio animacje od `Emote1` do `Emote8`. U lokalnego gracza parametr wraca do `0` po 0,1 s. |
| `CancelEmote` | `bool` | flaga ruchu | Gra ustawia flagę, gdy ma przerwać emotkę, a w zdalnych kopiach avatara także za każdym razem, gdy gracz się poruszy. |
| `AFK` | `bool` | flaga ruchu | Gra ustawia flagę po użyciu przełącznika AFK lub po zdjęciu gogli, jeśli działa wykrywanie AFK w VR. |
| `IsLocal` | `bool` | obliczany lokalnie | Wartość `true` dla lokalnego avatara i `false` dla każdej zdalnej kopii. |
| `IsFriend` | `bool` | obliczany lokalnie | Informacja, czy gracz oglądający avatar ma na liście znajomych gracza, który z niego korzysta. Dla lokalnego avatara wartość zawsze wynosi `false`. |
| `DistanceTo` | `float` | obliczany lokalnie | Odległość lokalnego gracza od avatara w metrach. Dla lokalnego avatara wynosi `0`. |
| `VisemeIdx` | `int` | obliczany lokalnie | Bieżący wizem o indeksie od `0` do `14`, wyznaczany przez mechanizm synchronizacji ruchu ust u odbiorcy. |
| `VisemeLoudness` | `float` | obliczany lokalnie | Głośność wizemu. Przy synchronizacji ruchu ust opartej na wizemach wynosi `1 - peak`, gdy indeks wizemu to `0` (cisza). Aby uzyskać krzywą odpowiadającą mówieniu, odwróć tę wartość. W trybie pojedynczego blendshape’u oraz w trybie kości żuchwy parametr zawiera wagę bez przeliczenia. |
| `VelocityX` | `float` | obliczany lokalnie | Składowa X prędkości w układzie współrzędnych świata. Dla lokalnego avatara gra odczytuje ją z kontrolera, a dla zdalnej kopii pobiera prędkość obiektu głównego avatara przesyłaną przez sieć. |
| `VelocityY` | `float` | obliczany lokalnie | Pionowa składowa Y prędkości w układzie współrzędnych świata. |
| `VelocityZ` | `float` | obliczany lokalnie | Składowa Z prędkości w układzie współrzędnych świata. |
| `IsAnimatorEnabled` | `bool` | obliczany lokalnie | Gra ustawia `true` po wczytaniu zdalnej kopii avatara, a `false` na czas jej ukrycia z powodu pola widzenia, odległości lub rangi. Ustaw domyślną wartość `true`, ponieważ gra nie zapisuje tego parametru dla lokalnego avatara. |

:::note[Nowości w gałęzi public-nightly]
Od buildu 27075534 (2026-12-02) gra przechowuje własny zestaw wartości parametrów podstawowych. Zapisuje te wartości w komponencie Animator podczas konfiguracji avatara, po podmianie klipu animacji siedzenia lub śmierci, po zmianie przypisanego avatara humanoidalnego w zdalnej kopii oraz gdy ukryta zdalna kopia znów staje się widoczna. Za każdym razem nadpisuje wartości domyślne z kontrolera. W zestawie początkowo `IsAnimatorEnabled` ma wartość `true`, a `DistanceTo` ma wartość `-1`. Podczas konfiguracji lokalnego avatara gra zapisuje więc `IsAnimatorEnabled` jako `true` niezależnie od ustawienia domyślnego zalecanego w tabeli.
:::

:::note[Nowości w gałęzi public-nightly]
Od buildu 27075534 (2026-12-02) gra śledzi wartości `GestureLeftIdx` i `GestureRightIdx` nawet wtedy, gdy kontroler nie deklaruje tych parametrów, więc `Player.Core` zawsze udostępnia je skryptom Lua. Podczas zwykłej aktualizacji zdalnej kopii w każdej klatce gra sama ustala wartość `CancelEmote`. Ustawia `true` tylko przy jednoczesnym odtwarzaniu emotki i aktywnym sygnale sterowania ruchem, o ile nie trwa animacja śmierci w walce, a w każdym innym przypadku ustawia `false`. Wcześniej stosowała flagę otrzymaną od klienta gracza korzystającego z avatara. Gra nadal wymusza `true`, gdy ukryta zdalna kopia znów staje się widoczna oraz na początku i na końcu animacji śmierci. Wymuszona wartość obowiązuje do następnej zwykłej aktualizacji.
:::

### Zmiany w zestawie parametrów podstawowych [#what-changed]

Do parametrów podstawowych należą teraz `Swimming`, `AFK` i `IsAnimatorEnabled`. Wcześniej można było zmieniać wartości `Swimming` i `AFK` wyłącznie lokalnie, a teraz gra przekazuje je innym graczom we flagach ruchu i udostępnia oba parametry tylko do odczytu. `IsAnimatorEnabled` to parametr wprowadzony w bieżącym buildzie.

## Wartości parametrów podstawowych u innych graczy [#how-core-values-reach-other-players]

Pakiet ruchu gracza zawiera `MovementX`, `MovementY`, `GestureLeft` i `GestureRight` w postaci wartości zmiennoprzecinkowych, `Emote` i `Toggle` w postaci bajtów, a `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `CancelEmote`, `Swimming` i `AFK` jako osobne bity flag. W każdej klatce klient odbiorcy zapisuje wartości z pakietu w swojej kopii avatara tego gracza.

Na podstawie własnego stanu klient odbiorcy oblicza pozostałe wartości, czyli `GestureLeftIdx`, `GestureRightIdx`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` oraz `IsAnimatorEnabled`.

Podczas animacji śmierci w walce gra nie stosuje wartości `Grounded` i `Emote` z pakietu w zdalnej kopii avatara. Wznawia ich stosowanie po zakończeniu animacji.

:::note[Nowości w gałęzi public-nightly]
Od buildu 27075534 (2026-12-02) odbiorcy pomijają bit `CancelEmote`, chociaż gra nadal wysyła go w pakiecie ruchu. Każdy klient odbiorcy sam oblicza `CancelEmote` na podstawie tego, czy avatar odtwarza emotkę i czy gracz się porusza, więc parametr należy do wartości obliczanych lokalnie.
:::

## Prefiks `#` dla parametrów lokalnych [#local-only--prefix]

Prefiks `#` w nazwie oznacza parametr lokalny.

```csharp
public static bool IsLocalParameter(string name) => name.StartsWith("#");
```

Gra nigdy nie synchronizuje parametrów lokalnych ani parametrów typu `Trigger`, więc nie zajmują one miejsca w budżecie AAS. Dodaj `#` na początku nazw parametrów stanu menu, przełączników debugowania oraz innych parametrów, których wartości mają pozostać na kliencie lokalnego gracza.

## Synchronizacja pozostałych parametrów przez AAS [#everything-else-aas-sync]

Aby parametr podlegał synchronizacji przez AAS, musi mieścić się w budżecie 3200 bitów, a komponent `CVRAvatar` musi mieć włączoną funkcję Advanced Avatar Settings (`avatarUsesAdvancedSettings`). Gra wyklucza z tej synchronizacji parametry lokalne, wyzwalacze, parametry podstawowe oraz parametry sterowane krzywą animacji. Szczegółowe zasady opisuje strona [Synchronizacja AAS i profile](/avatars/aas-bookkeeping/).

## Dostęp ze skryptów [#scripting-view]

Interfejs `Player.Core` opisany na stronie [PlayerAPI](/lua/api/player-api#core-parameters) udostępnia skryptom Lua część parametrów podstawowych: `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness` oraz `AFK`.

Parametry `IsLocal`, `IsFriend`, `IsAnimatorEnabled` i `VelocityX/Y/Z` pozostają poza zakresem `Player.Core`. Jeśli avatar je deklaruje, odczytaj ich wartości bezpośrednio z avatara za pomocą `Avatar.GetParameterAsBool` lub `GetParameterAsFloat`.
