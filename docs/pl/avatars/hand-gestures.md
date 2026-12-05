---
title: "Gesty dłoni"
description: "Wartości, które gra zapisuje do GestureLeft i GestureRight, sposób ich wyznaczania dla poszczególnych typów kontrolerów VR i ich zastosowanie w zablokowanych awatarach."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "da6f53ec3c80"
---

Gra zapisuje gest każdej dłoni w `GestureLeft` i `GestureRight` jako wartość zmiennoprzecinkową od `-1` do `6`. Wartość `-1` oznacza otwartą dłoń, `0` to pozycja neutralna, a zakres od `0` do `1` odpowiada stopniowi zaciśnięcia pięści. Wartości od `2` do `6` oznaczają kolejno kciuk w górę, pistolet, wskazanie palcem, znak zwycięstwa i rock and roll. To, które przyciski lub ułożenia palców dają określoną wartość, zależy od typu kontrolera.

## Wartości gestów

CCK definiuje nazwy gestów w `ABI.CCK.Scripts.CVRCommon.GestureIndex`.

| Wartość | Gest |
| --- | --- |
| `-1` | Otwarta dłoń |
| `0` | Pozycja neutralna |
| Od `0` do `1` | Pięść o zmiennym stopniu zaciśnięcia (`1` to w pełni zaciśnięta pięść) |
| `2` | Kciuk w górę |
| `3` | Pistolet |
| `4` | Wskazanie palcem |
| `5` | Znak zwycięstwa (znak pokoju) |
| `6` | Rock and roll |

`GestureLeftIdx` i `GestureRightIdx` przechowują te same wartości zaokrąglone do liczby całkowitej (zobacz [Parametry komponentu Animator](/avatars/animator-parameters/)). W Lua odczytasz je przez `Player.Core` (zobacz [PlayerAPI](/lua/api/player-api#gesture-values)).

## Rozpoznawanie gestów według urządzenia

`CVRXRModule.Update_Gestures()` wybiera jeden z trzech schematów zależnie od typu kontrolera.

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

### Schemat domyślny (kontrolery typu Touch)

Gra stosuje domyślny schemat dla urządzeń, które nie należą do grup Index, śledzenia dłoni, Vive ani Mixed Reality. Sprawdza dotyk kciuka (dowolny z sygnałów `Primary2DAxisTouch`, `PrimaryTouch`, `SecondaryTouch`), aktywność spustu (`TriggerTouch` lub `Trigger > 0`) oraz aktywność chwytu (`GripTouch` lub `Grip > 0`).

| Dotyk kciuka | Spust | Chwyt | Gest |
| --- | --- | --- | --- |
| nie | nie | nie | `-1` otwarta dłoń |
| tak | tak | tak | pięść, stopień zaciśnięcia według wartości chwytu |
| nie | tak | `> 0.5` | `2` kciuk w górę |
| nie | nie | `> 0.5` | `3` pistolet |
| tak | nie | `> 0.5` | `4` wskazanie palcem |
| tak | nie | nie | `5` znak zwycięstwa |
| tak | `> 0.5` | nie | `6` rock and roll |

Każda inna kombinacja daje `0`. Żeby uzyskać gest pięści o zmiennym stopniu zaciśnięcia, uaktywnij wszystkie trzy sygnały. Stopień zaciśnięcia wyznacza oś chwytu.

### Vive i Windows Mixed Reality

Gra wyznacza kąt z położenia kciuka na panelu dotykowym (`Primary2DAxis` lub wartość zastępcza, gdy przytrzymujesz emotkę) i wybiera gest według sektora. W obrębie martwej strefy `VrViveGestureDeadZone` spust reguluje stopień zaciśnięcia pięści. Ściśnięcie chwytu powyżej `0.5` bez kliknięcia panelu dotykowego daje `-1`.

| Sektor panelu dotykowego | Lewa dłoń | Prawa dłoń |
| --- | --- | --- |
| `(252°, 324°]` | `2` | `5` |
| `(180°, 252°]` | `3` | `6` |
| `(324°, 360°]` i `[0°, 36°]` | `4` | `4` |
| `(36°, 108°]` | `5` | `2` |
| `(108°, 180°]` | `6` | `3` |
| w martwej strefie, bez kliknięcia | wartość spustu | wartość spustu |
| chwyt `> 0.5`, bez kliknięcia | `-1` | `-1` |

### Index i śledzenie dłoni XR

`Update_Gestures_Index` porównuje znormalizowany stopień zgięcia każdego z pięciu palców z dwoma progami. Wartość poniżej `VrIndexLowerBound` liczy się jako niska, a wartość równa `VrIndexUpperBound` lub wyższa jako wysoka.

| Kciuk | Wskazujący | Środkowy | Serdeczny | Mały | Gest |
| --- | --- | --- | --- | --- | --- |
| niska | niska | niska | niska | niska | `-1` otwarta dłoń |
| dowolny palec z wysoką wartością | | | | | wartość spustu (stopień zaciśnięcia pięści), o ile nie pasuje żaden z poniższych wierszy |
| niska | wysoka | wysoka | wysoka | wysoka | `2` kciuk w górę |
| niska | niska | wysoka | wysoka | wysoka | `3` pistolet |
| wysoka | niska | wysoka | wysoka | wysoka | `4` wskazanie palcem |
| wysoka | niska | niska | wysoka | wysoka | `5` znak zwycięstwa |
| wysoka | wysoka | niska | wysoka | wysoka | `6` |
| wysoka | poniżej górnego progu | co najmniej dolny próg | wysoka | poniżej górnego progu | `6` rock and roll |

Gra zapisuje wynik w `GestureRaw`. Na kontrolerach Index gest przyjmuje tę wartość, gdy jest włączone śledzenie szkieletu dłoni lub rozpoznawanie gestów na podstawie śledzenia palców. W trybie śledzenia dłoni XR gest przyjmuje wartość `GestureRaw`, gdy śledzenie szkieletu dłoni jest włączone, a dłoń nie obsługuje przycisku.

## Zablokowane awatary

Gdy awatar jest zablokowany, `CVRBlockedAvatarController` pokazuje siatkę dłoni z siedmioma blendshape'ami i steruje nią za pomocą `GestureLeft` i `GestureRight`. Gra przypisuje każdej wartości gestu indeks blendshape'u według tabeli.

| Gest | Indeks blendshape'u |
| --- | --- |
| `-1` otwarta dłoń | `0` |
| `4` wskazanie palcem | `1` |
| `3` pistolet | `2` |
| `5` znak zwycięstwa | `3` |
| dowolna inna wartość różna od zera (na przykład stopień zaciśnięcia pięści) | `4` |
| `2` kciuk w górę | `5` |
| `6` rock and roll | `6` |
