---
title: "Synchronizacja AAS i profile"
description: "Które parametry komponentu Animator synchronizują się przez Advanced Avatar Settings, jak wykorzystują budżet 3200 bitów, jak wygląda układ danych synchronizacji, jak menu AAS wyznacza nazwy parametrów i co trafia do profili."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "01935c2abc87"
---

Advanced Avatar Settings (AAS) pozwala przekazywać własne parametry komponentu Animator innym graczom. Własne parametry synchronizują się tylko wtedy, gdy włączysz Advanced Avatar Settings na awatarze. Wszystkie dzielą budżet 3200 bitów. Każda synchronizowana wartość zmiennoprzecinkowa lub całkowita zajmuje 32 bity, a każda grupa do ośmiu wartości logicznych zajmuje 8 bitów. Parametry, które się nie zmieszczą, pozostają lokalne. Pozycje menu do wyboru koloru i obsługi joysticka wymagają przyrostków w nazwach parametrów (`-r`/`-g`/`-b`, `-x`/`-y`/`-z`). Do profili trafiają tylko parametry przypisane do pozycji menu.

## Które parametry się synchronizują

Podczas wczytywania awatara gra wywołuje `AvatarAnimatorManager.CreateParameterDefinition` raz dla każdego parametru komponentu Animator. Parametr trafia do układu danych synchronizacji, jeśli spełnia wszystkie warunki. Komponent `CVRAvatar` musi mieć włączone Advanced Avatar Settings (`avatarUsesAdvancedSettings`), a nazwa parametru musi być poprawna i zaczynać się od znaku innego niż `#`. Parametr nie może mieć typu `Trigger`, być [parametrem podstawowym](/avatars/animator-parameters/) ani być sterowany przez krzywą animacji. Musi też mieścić się w budżecie.

Synchronizacja działa niezależnie od menu AAS. Liczy się każdy parametr kontrolera, który spełnia warunki, więc parametry, których już nie używasz, nadal zajmują miejsce w budżecie. Jeśli wyłączysz Advanced Avatar Settings na awatarze, żaden własny parametr nie będzie się synchronizował.

## Budżet bitów

`AvatarDefinitions` definiuje limity.

```csharp
public const int AAS_MAX_SYNCED_BITS = 3200;
public const int AAS_FLOAT_BIT_USAGE = 32;
public const int AAS_INT_BIT_USAGE = 32;
public const int AAS_BOOL_BYTE_BIT_USAGE = 8;
```

| Typ parametru | Koszt |
| --- | --- |
| `Float` | 32 bity |
| `Int` | 32 bity |
| `Bool` | 8 bitów za pierwszą wartość logiczną w każdej grupie ośmiu, po `0` za siedem kolejnych |
| `Trigger` | 0 (zawsze lokalny) |

Gra sprawdza parametry po kolei, w takiej kolejności jak w kontrolerze. Gdy parametr podniósłby sumę powyżej 3200 bitów, gra go pomija i pozostawia lokalnie. Kolejny parametr, który zajmuje mniej miejsca, może się jeszcze zmieścić, na przykład wartość logiczna mieszcząca się w już zajętym bajcie. Gra nie ostrzega o pominięciu parametru, więc zostaw sobie zapas.

## Układ danych synchronizacji

Po zakończeniu konfiguracji gra grupuje synchronizowane parametry. Najpierw umieszcza wartości zmiennoprzecinkowe, potem całkowite, a na końcu logiczne. Każdemu parametrowi przypisuje indeks synchronizacji i pakuje wartości domyślne do pakietu danych AAS. Oblicza też skrót układu na podstawie nazw i typów, żeby odbiorcy mogli sprawdzić, czy utworzyli taki sam układ dla tego samego awatara.

Na kliencie gracza używającego awatara każdy zapis synchronizowanego parametru aktualizuje pakiet danych AAS i oznacza wpis jako zmieniony. Klient wysyła pełny pakiet wraz ze skrótem układu albo aktualizację zawierającą tylko zmienione wpisy, wskazane przez indeksy. Odbiorca przyjmuje pełny pakiet tylko wtedy, gdy skrót układu i rozmiar zgadzają się z jego własnymi. Aktualizacje stosuje wpis po wpisie. Zdalne kopie awatara nigdy nie odsyłają zmian.

:::note[Coming in public-nightly]
Od kompilacji 27128313 (2026-12-03), gdy zdalny awatar czeka na pierwszą pozę i ustawienia gracza, który go używa, klient odbiorcy pozostawia awatar nieaktywny i odkłada jego konfigurację do czasu odebrania danych. Wcześniej klient aktywował awatar, po czym znowu go ukrywał. Jeśli w tym czasie dotrze pełny pakiet danych AAS, klient zachowa go i sprawdzi w trakcie konfiguracji, zanim zgłosi wczytanie zdalnego awatara. Zastosuje dane tylko wtedy, gdy skrót układu i rozmiar będą się zgadzać. Awatar jest aktywowany przed konfiguracją, więc `Awake` i `OnEnable` w jego komponentach i skryptach nadal wykonują się przed zastosowaniem tych wartości. Gra zgłasza wczytanie awatara również wtedy, gdy odrzuci pakiet.
:::

## Pozycje menu AAS i nazwy parametrów

Podczas konfiguracji gra odczytuje każdy wpis `CVRAdvancedSettingsEntry` i na podstawie jego `machineName` ustala, którymi parametrami komponentu Animator steruje.

| Typ wpisu | Parametry komponentu Animator |
| --- | --- |
| `MaterialColor` | `<machineName>-r`, `<machineName>-g`, `<machineName>-b` |
| `Joystick3D`, `InputVector3` | `<machineName>-x`, `<machineName>-y`, `<machineName>-z` |
| `Joystick2D`, `InputVector2` | `<machineName>-x`, `<machineName>-y` |
| Pozostałe (`Slider`, `Dropdown`, `Toggle`, ...) | `<machineName>` |

Jeśli pole wyboru koloru nazywa się `HairColor`, dodaj do kontrolera parametry zmiennoprzecinkowe `HairColor-r`, `HairColor-g` i `HairColor-b`. Sam parametr `HairColor` nie otrzyma z tego pola żadnych wartości.

Gdy pozycja menu wskazuje parametr, gra oznacza go jako `IsAAS`. Dzięki temu może go zapisać w profilu.

## Profile

`GetAdditionalSettingsCurrent()` zbiera wszystkie parametry, dla których `CanSaveToProfile` ma wartość prawdziwą.

```csharp
public bool CanSaveToProfile => isValid && !isCore && !IsReadOnly && IsAAS;
```

Gra zapisuje w profilu tylko poprawne parametry przypisane do pozycji menu AAS. Pomija parametry podstawowe i te sterowane przez krzywą animacji. Parametr, którym sterujesz wyłącznie przez skrypt, sterownik lub OSC, nadal się synchronizuje, jeśli mieści się w budżecie. Jego wartość nie jest zapisywana w profilu.

Żeby wczytać profil, `ApplyAdvancedSettingsFileProfile(values)` wywołuje `SetParameter` dla każdej zapisanej wartości i powiadamia menu przez `SendAdvancedAvatarUpdate(name, value, markChange: false)`. `ApplyDefaultAASProfile()` w ten sam sposób stosuje wartości domyślne awatara.

## Sprawdzanie parametrów awatara

Jeśli piszesz narzędzie albo mod, w `AvatarAnimatorManager` masz dostęp do dwóch wartości tylko do odczytu.

| Właściwość | Znaczenie |
| --- | --- |
| `SyncedParameterCount` | Liczba parametrów w układzie danych synchronizacji. |
| `AasLayoutHash` | Skrót układu danych synchronizacji. Dwie kopie tego samego awatara na różnych klientach powinny mieć tę samą wartość. |

Wcześniejsze kompilacje gry udostępniały osobne liczniki dla poszczególnych typów (`AASBitUsage`, `AASSyncedFloatCount` i podobne) oraz jedną flagę zmiany. Te elementy zostały usunięte.
