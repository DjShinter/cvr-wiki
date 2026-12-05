---
title: "Parametry komponentu Animator"
description: "Parametry komponentu Animator awatara, które odczytuje lub zapisuje ChilloutVR: 25 parametrów podstawowych, ich przekazywanie innym graczom, prefiks # dla parametrów lokalnych i dostęp ze skryptów."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "627de9fda7c4"
---

Gra steruje 25 parametrami komponentu Animator twojego awatara. Ich listę znajdziesz w `AvatarDefinitions.CoreParameter`. Dodaj parametr o odpowiedniej nazwie i typie, a gra będzie go aktualizować. Skrypty, OSC i menu AAS mają do niego dostęp tylko do odczytu. Klient innego gracza pobiera te wartości z twojego pakietu ruchu albo oblicza je lokalnie. Za synchronizację pozostałych parametrów odpowiada [Advanced Avatar Settings](/avatars/aas-bookkeeping/).

## Parametry podstawowe

Wszystkie 25 parametrów podstawowych jest dostępnych dla [zewnętrznych mechanizmów zapisu](/avatars/parameter-setters/) tylko do odczytu. Gra zapisuje je przez właściwości o określonych typach w `AvatarAnimatorManager`.

| Nazwa | Typ | Jak dociera do innych graczy | Uwagi |
| --- | --- | --- | --- |
| `MovementX` | `float` | pakiet ruchu | Wartość wejściowa ruchu w bok. U lokalnego gracza gra mnoży ją przez mnożnik sprintu i dzieli przez mnożnik sprintu świata. Przy chodzeniu wynik pozostaje poniżej `1.0`, a przy sprincie osiąga `1.0`. |
| `MovementY` | `float` | pakiet ruchu | Wartość wejściowa ruchu do przodu. Gra skaluje ją tak samo. |
| `Grounded` | `bool` | flaga ruchu | Wartość prawdziwa podczas kontaktu z podłożem, pływania, siedzenia lub pauzy. |
| `Crouching` | `bool` | flaga ruchu | Czy gracz kuca. |
| `Prone` | `bool` | flaga ruchu | Czy gracz leży. |
| `Flying` | `bool` | flaga ruchu | Wartość prawdziwa w trakcie lotu lub sterowania w stanie nieważkości. |
| `Sitting` | `bool` | flaga ruchu | Wartość prawdziwa, gdy gracz korzysta z siedziska. |
| `Swimming` | `bool` | flaga ruchu | Wartość prawdziwa, gdy kontroler używa animacji pływania. |
| `GestureLeft` | `float` | pakiet ruchu | Gest lewej dłoni. Zobacz [Gesty dłoni](/avatars/hand-gestures/). |
| `GestureRight` | `float` | pakiet ruchu | Gest prawej dłoni. |
| `GestureLeftIdx` | `int` | obliczany lokalnie | `Mathf.RoundToInt(GestureLeft)`. Zapisywany przy każdym zapisie `GestureLeft`. |
| `GestureRightIdx` | `int` | obliczany lokalnie | Tak samo dla prawej dłoni. |
| `Toggle` | `int` | pakiet ruchu (bajt) | Wybrany stan przełącznika, od `0` do `7`. |
| `Emote` | `int` | pakiet ruchu (bajt) | `0` oznacza brak emotki. Wartości od `1` do `8` odtwarzają emotki od `Emote1` do `Emote8`. U lokalnego gracza parametr wraca do `0` po 0,1 s. |
| `CancelEmote` | `bool` | flaga ruchu | Ustawiany, gdy odtwarzanie emotki ma się zakończyć. U zdalnych awatarów gra ustawia go też za każdym razem, gdy gracz się poruszy. |
| `AFK` | `bool` | flaga ruchu | Wartość prawdziwa, gdy wykrywanie AFK w VR jest włączone i gracz zdjął gogle lub gdy użyje przełącznika AFK. |
| `IsLocal` | `bool` | obliczany lokalnie | `true` na lokalnym awatarze, `false` na każdej zdalnej kopii. |
| `IsFriend` | `bool` | obliczany lokalnie | Czy gracz oglądający awatar ma jego użytkownika w znajomych. Na lokalnym awatarze zawsze `false`. |
| `DistanceTo` | `float` | obliczany lokalnie | Odległość od lokalnego gracza do tego awatara w metrach. Na lokalnym awatarze `0`. |
| `VisemeIdx` | `int` | obliczany lokalnie | Bieżący wizem od `0` do `14`, wyznaczany przez synchronizację ruchu ust na kliencie odbiorcy. |
| `VisemeLoudness` | `float` | obliczany lokalnie | Głośność wizemu. W trybie synchronizacji ruchu ust opartym na wizemach wynosi `1 - peak`, gdy wizem ma wartość `0` (cisza). Odwróć tę wartość, jeśli chcesz uzyskać krzywą odpowiadającą mówieniu. W trybie pojedynczego blendshape'u i w trybie kości żuchwy jest to surowa waga. |
| `VelocityX` | `float` | obliczany lokalnie | Składowa X prędkości w przestrzeni świata. U lokalnego awatara pochodzi z kontrolera, a u zdalnych z przesyłanej przez sieć prędkości obiektu głównego awatara. |
| `VelocityY` | `float` | obliczany lokalnie | Składowa Y (pionowa) prędkości w przestrzeni świata. |
| `VelocityZ` | `float` | obliczany lokalnie | Składowa Z prędkości w przestrzeni świata. |
| `IsAnimatorEnabled` | `bool` | obliczany lokalnie | Gra ustawia `true` po wczytaniu zdalnego awatara i `false`, gdy wyłącza go ze względu na pole widzenia, odległość albo rangę. Gra nie zapisuje tego parametru na lokalnym awatarze, więc ustaw domyślnie `true`. |

:::note[Coming in public-nightly]
Od kompilacji 27075534 (2026-12-02) gra przechowuje własną kopię wartości każdego parametru podstawowego i zapisuje ją w komponencie Animator podczas konfiguracji awatara, po podmianie klipu (animacji siedzenia lub śmierci), po zmianie przypisanego awatara humanoidalnego w zdalnej kopii i po ponownym pokazaniu ukrytego zdalnego awatara. W tych momentach gra nadpisuje wartości domyślne parametrów podstawowych w kontrolerze. W kopii `IsAnimatorEnabled` ma początkowo wartość `true`, a `DistanceTo` ma wartość `-1`. Podczas konfiguracji lokalnego awatara gra zapisuje więc w `IsAnimatorEnabled` wartość `true` niezależnie od ustawienia domyślnego zalecanego w tabeli.
:::

:::note[Coming in public-nightly]
Od kompilacji 27075534 (2026-12-02) gra śledzi `GestureLeftIdx` i `GestureRightIdx` również wtedy, gdy kontroler ich nie deklaruje. Dzięki temu `Player.Core` w Lua zawsze je udostępnia. Przy zwykłej aktualizacji zdalnego awatara w każdej klatce gra ustawia `CancelEmote` na `true` tylko wtedy, gdy odtwarza się emotka, gracz wydaje polecenie ruchu i nie trwa animacja śmierci w walce. W pozostałych przypadkach ustawia `false`. Wcześniej stosowała flagę przesłaną przez gracza używającego awatara. Gra nadal wymusza `true` przy ponownym pokazaniu ukrytego zdalnego awatara oraz na początku i na końcu animacji śmierci. Wartość obowiązuje do następnej zwykłej aktualizacji.
:::

### Co się zmieniło

`Swimming`, `AFK` i `IsAnimatorEnabled` należą teraz do parametrów podstawowych. We wcześniejszych kompilacjach gry `Swimming` i `AFK` były parametrami lokalnymi z możliwością zapisu. Teraz są tylko do odczytu i docierają do innych graczy we flagach ruchu. `IsAnimatorEnabled` to nowy parametr.

## Jak wartości podstawowe docierają do innych graczy

Twój pakiet ruchu przenosi `MovementX`, `MovementY`, `GestureLeft` i `GestureRight` jako wartości zmiennoprzecinkowe, `Emote` i `Toggle` jako bajty, a `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `CancelEmote`, `Swimming` i `AFK` jako pojedyncze bity flag. Klient każdego innego gracza zapisuje te wartości w swojej kopii twojego awatara w każdej klatce.

Pozostałe wartości odbiorca oblicza na podstawie własnego stanu. Są to `GestureLeftIdx`, `GestureRightIdx`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` i `IsAnimatorEnabled`.

Na czas animacji śmierci w walce zdalne awatary wstrzymują stosowanie wartości `Grounded` i `Emote` z pakietu.

:::note[Coming in public-nightly]
Od kompilacji 27075534 (2026-12-02) twój pakiet ruchu nadal zawiera bit `CancelEmote`, ale odbiorcy przestali go stosować. Każdy odbiorca oblicza `CancelEmote` samodzielnie na podstawie tego, czy odtwarzasz emotkę i czy się poruszasz. Ten parametr należy więc do wartości obliczanych lokalnie.
:::

## Prefiks `#` dla parametrów lokalnych

Parametr, którego nazwa zaczyna się od `#`, jest lokalny.

```csharp
public static bool IsLocalParameter(string name) => name.StartsWith("#");
```

Parametry lokalne i parametry typu `Trigger` pozostają na twoim kliencie i nie zużywają budżetu AAS. Dodaj `#` na początku nazw parametrów stanu menu, przełączników debugowania i wszystkiego, co ma pozostać na twoim kliencie.

## Synchronizacja pozostałych parametrów przez AAS

Advanced Avatar Settings synchronizuje parametry, które mieszczą się w budżecie 3200 bitów i spełniają warunki. Parametr musi być dostępny do zapisu, czyli nie może być parametrem podstawowym ani być sterowany przez krzywą animacji. Nazwa nie może oznaczać parametru lokalnego, a typ nie może być wyzwalaczem. Włącz też Advanced Avatar Settings w komponencie `CVRAvatar` (`avatarUsesAdvancedSettings`). Szczegóły znajdziesz na stronie [Synchronizacja AAS i profile](/avatars/aas-bookkeeping/).

## Dostęp ze skryptów

Skrypty Lua mogą odczytać część tych parametrów przez `Player.Core` (zobacz [PlayerAPI](/lua/api/player-api#core-parameters)). Są to `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness` i `AFK`.

`IsLocal`, `IsFriend`, `IsAnimatorEnabled` i `VelocityX/Y/Z` są niedostępne w `Player.Core`. Jeśli awatar je deklaruje, odczytaj je bezpośrednio z awatara za pomocą `Avatar.GetParameterAsBool` lub `GetParameterAsFloat`.
