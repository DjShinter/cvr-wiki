---
title: "Gesty dłoni"
description: "Wartości parametrów GestureLeft i GestureRight, zasady rozpoznawania gestów na poszczególnych kontrolerach VR i zastosowanie tych wartości w zablokowanych avatarach."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "da6f53ec3c80"
---

Każdej dłoni odpowiada osobny parametr, `GestureLeft` lub `GestureRight`, w którym gra zapisuje gest jako wartość zmiennoprzecinkową od `-1` do `6`. Wartość `-1` oznacza otwartą dłoń, `0` oznacza pozycję neutralną, a zakres od `0` do `1` określa stopień zaciśnięcia pięści. Wartości od `2` do `6` odpowiadają kolejno gestom kciuka w górę, pistoletu, wskazania palcem, znaku zwycięstwa i rock and rolla. To, jakie przyciski lub stopnie zgięcia palców dają poszczególne wartości, zależy od typu kontrolera.

## Wartości gestów [#gesture-values]

Nazwy gestów w CCK określa `ABI.CCK.Scripts.CVRCommon.GestureIndex`.

| Wartość | Gest |
| --- | --- |
| `-1` | Otwarta dłoń |
| `0` | Pozycja neutralna |
| Od `0` do `1` | Pięść o zmiennym stopniu zaciśnięcia (`1` oznacza pełne zaciśnięcie) |
| `2` | Kciuk w górę |
| `3` | Pistolet |
| `4` | Wskazanie palcem |
| `5` | Znak zwycięstwa (znak pokoju) |
| `6` | Rock and roll |

Parametry `GestureLeftIdx` i `GestureRightIdx` zawierają wartości gestów zaokrąglone do liczb całkowitych (zob. [Parametry komponentu Animator](/avatars/animator-parameters/)). Skrypty Lua odczytują je przez `Player.Core` (zob. [PlayerAPI](/lua/api/player-api#gesture-values)).

## Rozpoznawanie gestów na poszczególnych urządzeniach [#per-device-behaviour]

W zależności od typu kontrolera metoda `CVRXRModule.Update_Gestures()` wybiera jeden z trzech sposobów rozpoznawania gestów.

```csharp
case eXRControllerType.Index:
case eXRControllerType.XRHand:
    Update_Gestures_Index(Type == eXRControllerType.Index);
    break;
case eXRControllerType.Vive:
case eXRControllerType.MixedReality:
    Update_Gestures_Vive();
    break;
default:
    Update_Gestures_Default();
    break;
```

### Schemat domyślny (kontrolery typu Touch) [#default-touch-style-controllers]

Gra stosuje schemat domyślny, jeśli nie rozpozna kontrolera Index, Vive lub Mixed Reality ani trybu śledzenia dłoni. Sprawdza wtedy, czy kontroler wykrywa dotyk kciuka (wystarczy jeden z sygnałów `Primary2DAxisTouch`, `PrimaryTouch`, `SecondaryTouch`), oraz czy aktywny jest spust (`TriggerTouch` lub `Trigger > 0`) i chwyt (`GripTouch` lub `Grip > 0`).

| Dotyk kciuka | Spust | Chwyt | Gest |
| --- | --- | --- | --- |
| nie | nie | nie | `-1` otwarta dłoń |
| tak | tak | tak | pięść o stopniu zaciśnięcia zależnym od wartości chwytu |
| nie | tak | `> 0.5` | `2` kciuk w górę |
| nie | nie | `> 0.5` | `3` pistolet |
| tak | nie | `> 0.5` | `4` wskazanie palcem |
| tak | nie | nie | `5` znak zwycięstwa |
| tak | `> 0.5` | nie | `6` rock and roll |

Przy każdej innej kombinacji gra zwraca `0`. Gest pięści o zmiennym stopniu zaciśnięcia wymaga dotyku kciuka oraz aktywnego spustu i chwytu, przy czym o stopniu zaciśnięcia decyduje wyłącznie oś chwytu.

### Vive i Windows Mixed Reality [#vive-and-windows-mixed-reality]

Gra przelicza położenie kciuka na panelu dotykowym na kąt i wybiera gest na podstawie sektora, w którym znajduje się kciuk. Do obliczeń używa `Primary2DAxis` albo wartości zastępczej obowiązującej podczas przytrzymywania emotki. W obrębie martwej strefy `VrViveGestureDeadZone` stopień zaciśnięcia pięści zależy od spustu. Jeśli wartość chwytu przekracza `0.5`, a panel dotykowy nie został kliknięty, gra zwraca `-1`.

| Sektor panelu dotykowego | Lewa dłoń | Prawa dłoń |
| --- | --- | --- |
| `(252°, 324°]` | `2` | `5` |
| `(180°, 252°]` | `3` | `6` |
| `(324°, 360°]` i `[0°, 36°]` | `4` | `4` |
| `(36°, 108°]` | `5` | `2` |
| `(108°, 180°]` | `6` | `3` |
| w martwej strefie, bez kliknięcia | wartość spustu | wartość spustu |
| chwyt `> 0.5`, bez kliknięcia | `-1` | `-1` |

### Kontrolery Index i śledzenie dłoni XR [#index-and-xr-hand-tracking]

Metoda `Update_Gestures_Index` porównuje znormalizowany stopień zgięcia każdego z pięciu palców z dwoma progami. Za niskie uznaje wartości poniżej `VrIndexLowerBound`, a za wysokie wartości równe `VrIndexUpperBound` lub większe.

| Kciuk | Wskazujący | Środkowy | Serdeczny | Mały | Gest |
| --- | --- | --- | --- | --- | --- |
| niska | niska | niska | niska | niska | `-1` otwarta dłoń |
| co najmniej jeden palec o wysokim stopniu zgięcia | | | | | wartość spustu określająca stopień zaciśnięcia pięści, jeśli układ palców nie odpowiada żadnemu z poniższych wierszy |
| niska | wysoka | wysoka | wysoka | wysoka | `2` kciuk w górę |
| niska | niska | wysoka | wysoka | wysoka | `3` pistolet |
| wysoka | niska | wysoka | wysoka | wysoka | `4` wskazanie palcem |
| wysoka | niska | niska | wysoka | wysoka | `5` znak zwycięstwa |
| wysoka | wysoka | niska | wysoka | wysoka | `6` |
| wysoka | poniżej górnego progu | co najmniej dolny próg | wysoka | poniżej górnego progu | `6` rock and roll |

Gra zapisuje wynik w `GestureRaw` i na kontrolerach Index przyjmuje go jako wartość gestu, jeśli działa śledzenie szkieletu dłoni lub rozpoznawanie gestów na podstawie śledzenia palców. Przy śledzeniu dłoni XR gra korzysta z `GestureRaw`, gdy śledzenie szkieletu dłoni jest włączone, a gracz nie używa tej dłoni do obsługi przycisku.

## Gesty zablokowanych avatarów [#blocked-avatars]

Dla zablokowanego avatara `CVRBlockedAvatarController` wyświetla siatkę dłoni z siedmioma blendshape’ami i steruje nią na podstawie `GestureLeft` i `GestureRight`. Gra przelicza wartości gestów na indeksy blendshape’ów zgodnie z tabelą.

| Gest | Indeks blendshape’u |
| --- | --- |
| `-1` otwarta dłoń | `0` |
| `4` wskazanie palcem | `1` |
| `3` pistolet | `2` |
| `5` znak zwycięstwa | `3` |
| pozostałe wartości niezerowe (na przykład stopień zaciśnięcia pięści) | `4` |
| `2` kciuk w górę | `5` |
| `6` rock and roll | `6` |
