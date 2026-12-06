---
title: "Synchronizacja AAS i profile"
description: "Zasady synchronizacji parametrów komponentu Animator przez Advanced Avatar Settings, budżet 3200 bitów, układ danych, nazwy parametrów powiązanych z menu AAS i zapis wartości w profilach."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "01935c2abc87"
---

Gra przekazuje innym graczom wartości własnych parametrów komponentu Animator tylko wtedy, gdy avatar ma włączoną funkcję Advanced Avatar Settings (AAS). Na synchronizację tych parametrów przypada łącznie 3200 bitów. Każda wartość zmiennoprzecinkowa lub całkowita zajmuje 32 bity, a grupa do ośmiu wartości logicznych zajmuje 8 bitów. Parametry, dla których zabraknie miejsca, pozostają lokalne. Pozycje menu służące do wyboru koloru lub obsługi joysticka wymagają nazw parametrów z odpowiednimi przyrostkami (`-r`/`-g`/`-b`, `-x`/`-y`/`-z`), a w profilach gra zapisuje tylko parametry powiązane z pozycjami menu.

## Warunki synchronizacji parametrów [#which-parameters-sync]

Przy wczytywaniu avatara gra wywołuje `AvatarAnimatorManager.CreateParameterDefinition` po jednym razie dla każdego parametru komponentu Animator. Aby uwzględnić parametr w układzie danych synchronizacji, gra wymaga włączenia Advanced Avatar Settings w komponencie `CVRAvatar` (`avatarUsesAdvancedSettings`) oraz poprawnej nazwy bez prefiksu `#`. Pomija wyzwalacze typu `Trigger`, [parametry podstawowe](/avatars/animator-parameters/) i parametry sterowane krzywą animacji. Uwzględnia przy tym tylko te parametry, które mieszczą się w budżecie.

O synchronizacji decydują parametry kontrolera animacji, niezależnie od zawartości menu AAS. Dlatego nawet nieużywany parametr zajmuje miejsce w budżecie, jeśli spełnia warunki synchronizacji. Wyłączenie Advanced Avatar Settings dla avatara wstrzymuje synchronizację wszystkich własnych parametrów.

## Budżet bitów [#bit-budget]

Limity określa `AvatarDefinitions`.

```csharp
public const int AAS_MAX_SYNCED_BITS = 3200;
public const int AAS_FLOAT_BIT_USAGE = 32;
public const int AAS_INT_BIT_USAGE = 32;
public const int AAS_BOOL_BYTE_BIT_USAGE = 8;
```

| Typ parametru | Liczba bitów |
| --- | --- |
| `Float` | 32 bity |
| `Int` | 32 bity |
| `Bool` | 8 bitów na pierwszą wartość w grupie i po `0` dodatkowych bitów na każdą z siedmiu kolejnych |
| `Trigger` | 0 bitów (parametr zawsze jest lokalny) |

Gra sprawdza parametry pojedynczo, w kolejności zapisanej w kontrolerze. Jeśli uwzględnienie parametru przekroczyłoby limit 3200 bitów, parametr pozostaje lokalny, ale gra nadal może uwzględnić kolejny o mniejszym koszcie, na przykład wartość logiczną, dla której jest jeszcze miejsce w przydzielonym już bajcie. Zostaw zapas w budżecie, ponieważ gra nie ostrzega o pominięciu parametru.

## Układ danych synchronizacji [#sync-layout]

Po zakończeniu konfiguracji gra porządkuje synchronizowane parametry według typu, od zmiennoprzecinkowych przez całkowite po logiczne, po czym nadaje każdemu indeks synchronizacji i umieszcza wartości domyślne w pakiecie danych AAS. Z nazw i typów parametrów oblicza też skrót układu, dzięki któremu odbiorcy mogą sprawdzić, czy utworzyli identyczny układ dla tego samego avatara.

Przy każdym zapisie synchronizowanego parametru klient gracza korzystającego z avatara aktualizuje pakiet danych AAS i oznacza odpowiedni wpis jako zmieniony. Wysyła pełny pakiet ze skrótem układu albo aktualizację obejmującą tylko zmienione wpisy, które wskazuje za pomocą indeksów. Klient odbiorcy przyjmuje pełny pakiet pod warunkiem zgodności skrótu układu i rozmiaru z lokalnymi danymi, a aktualizacje stosuje osobno dla każdego wpisu. Zdalne kopie avatara nigdy nie odsyłają zmian.

:::note[Nowości w gałęzi public-nightly]
Od buildu 27128313 (2026-12-03) klient odbiorcy odkłada aktywację i konfigurację zdalnej kopii avatara, jeśli musi poczekać na pierwszą pozę i ustawienia gracza korzystającego z avatara. Wcześniej klient aktywował tę kopię, po czym ponownie ją ukrywał. Pełny pakiet danych AAS odebrany w czasie oczekiwania klient zachowuje do konfiguracji, kiedy przed zgłoszeniem wczytania avatara sprawdza skrót układu i rozmiar pakietu. Stosuje wartości tylko wtedy, gdy oba się zgadzają. Ponieważ aktywacja poprzedza konfigurację, `Awake` i `OnEnable` w komponentach i skryptach avatara nadal wykonują się przed zastosowaniem tych wartości. Gra zgłasza wczytanie avatara także po odrzuceniu pakietu.
:::

## Pozycje menu AAS i nazwy parametrów [#aas-menu-entries-and-parameter-names]

Podczas konfiguracji gra odczytuje każdą pozycję menu (`CVRAdvancedSettingsEntry`) i na podstawie pola `machineName` ustala nazwy parametrów komponentu Animator, którymi steruje ta pozycja.

| Typ pozycji menu | Nazwy parametrów komponentu Animator |
| --- | --- |
| `MaterialColor` | `<machineName>-r`, `<machineName>-g`, `<machineName>-b` |
| `Joystick3D`, `InputVector3` | `<machineName>-x`, `<machineName>-y`, `<machineName>-z` |
| `Joystick2D`, `InputVector2` | `<machineName>-x`, `<machineName>-y` |
| Pozostałe (`Slider`, `Dropdown`, `Toggle`, ...) | `<machineName>` |

Jeśli pole wyboru koloru ma nazwę `HairColor`, dodaj do kontrolera trzy parametry zmiennoprzecinkowe: `HairColor-r`, `HairColor-g` i `HairColor-b`. Pole nie zapisze żadnej wartości do pojedynczego parametru o nazwie `HairColor`.

Gdy pozycja menu wskazuje parametr, gra nadaje mu oznaczenie `IsAAS`, które jest jednym z warunków zapisu w profilu.

## Profile [#profiles]

Metoda `GetAdditionalSettingsCurrent()` zbiera wszystkie parametry, dla których warunek `CanSaveToProfile` jest spełniony.

```csharp
public bool CanSaveToProfile => isValid && !isCore && !IsReadOnly && IsAAS;
```

Do profilu trafiają tylko poprawne parametry powiązane z pozycją menu AAS, z wyłączeniem parametrów podstawowych i sterowanych krzywą animacji. Jeśli parametr obsługuje wyłącznie skrypt, sterownik lub OSC, może on nadal podlegać synchronizacji w granicach budżetu, ale gra nigdy nie zapisze jego wartości w profilu.

Podczas wczytywania profilu metoda `ApplyAdvancedSettingsFileProfile(values)` dla każdej zapisanej wartości wywołuje `SetParameter` i aktualizuje menu przez `SendAdvancedAvatarUpdate(name, value, markChange: false)`. Metoda `ApplyDefaultAASProfile()` tak samo stosuje wartości domyślne avatara.

## Odczyt danych synchronizacji avatara [#inspecting-an-avatar]

Na potrzeby narzędzi i modów `AvatarAnimatorManager` udostępnia dwie właściwości tylko do odczytu.

| Właściwość | Znaczenie |
| --- | --- |
| `SyncedParameterCount` | Liczba parametrów uwzględnionych w układzie danych synchronizacji. |
| `AasLayoutHash` | Skrót układu danych synchronizacji, który u dwóch klientów z tym samym avatarem powinien mieć taką samą wartość. |

Z gry usunięto liczniki poszczególnych typów parametrów (`AASBitUsage`, `AASSyncedFloatCount` i podobne) oraz wspólną flagę zmiany dostępne we wcześniejszych buildach.
