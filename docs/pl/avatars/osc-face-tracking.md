---
title: "Śledzenie twarzy przez OSC"
description: "Jak wartości OSC trafiają jednocześnie do komponentu Animator i bufora śledzenia twarzy oraz które parametry Unified Expressions (oczy, brwi, usta, żuchwa i język) rozpoznają moduły OSC w ChilloutVR."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "8ac23679be27"
---

Każda wartość zmiennoprzecinkowa wysłana przez OSC na adres `/avatar/parameters/<Name>` trafia do dwóch kolejek. Jedna obsługuje parametry komponentu Animator awatara, a druga parametry śledzenia twarzy. Jeśli aktywnym modułem śledzenia twarzy jest moduł OSC do śledzenia oczu lub ust, nazwy z tej strony sterują mimiką niezależnie od tego, czy deklarujesz je w komponencie Animator. Wartości OSC typu `int` i `bool` aktualizują tylko parametr komponentu Animator. Moduły śledzenia oczu i ust przestają udostępniać dane po 5 s bez rozpoznanego parametru.

## Jak działa zapis do dwóch kolejek

`OSCAvatarModule.HandleIncoming` odczytuje adres i rozpoznaje typ wartości.

```csharp
if (address.StartsWith("/avatar/parameters/"))
{
    string name = address.Substring("/avatar/parameters/".Length);

    if (arg is int   i) _avatarIntParamQueue.Enqueue(...);
    if (arg is float f)
    {
        _avatarFloatParamQueue.Enqueue(...);
        _faceTrackingParamQueue.Enqueue(new FaceTrackingParameterPayload(name, f));
    }
    if (arg is bool  b) _avatarBoolParamQueue.Enqueue(...);
    // a message with no argument goes to _avatarNullParamQueue and is applied as 1.0
}
```

Skrót parametru śledzenia twarzy powstaje z ostatniego członu ścieżki, której separatorem jest `/`.

```csharp
ParameterHash = Animator.StringToHash(
    name.LastIndexOf('/') == -1 ? name : name.Substring(name.LastIndexOf('/') + 1));
```

Adresy `/avatar/parameters/EyeLidRight` i `/avatar/parameters/v2/EyeLidRight` dają więc ten sam skrót na potrzeby śledzenia twarzy. W kolejce komponentu Animator awatara nazwą parametru jest cały człon (`v2/EyeLidRight`). Nazwy z prefiksem w stylu VRC nie kolidują więc z parametrami bez prefiksu. Żeby taka wiadomość zmieniła parametr komponentu Animator, awatar musi deklarować go wraz z prefiksem, na przykład pod nazwą `v2/Foo`.

Po stronie komponentu Animator zapis zawsze przechodzi przez `PlayerSetup.ChangeAnimatorParam(name, value, ParameterChangeSource.OSC)`. Więcej informacji znajdziesz na stronie [Mechanizmy zapisu parametrów](/avatars/parameter-setters/).

## Parametry oczu i brwi

Moduł śledzenia oczu przez OSC (`ABI_RC.Systems.FaceTracking.Impl.OSCEyeTrackingModule`) rozpoznaje poniższe nazwy.

| Parametr | Efekt |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Kierunek patrzenia każdego oka, od `-1` do `1`. Moduł łączy te wartości w punkt skupienia wzroku i według znaku rozdziela je na ruch oczu w lewo, w prawo, w górę i w dół. |
| `EyeLidRight`, `EyeLidLeft` | Stopień przymknięcia oka przy mruganiu to `InverseLerp(0.75, 0, value)` (oko jest całkowicie zamknięte przy `0`). Stopień szerokiego otwarcia oka to `InverseLerp(0.75, 1, value)`. |
| `EyeSquintRight`, `EyeSquintLeft` | Mrużenie oka. Moduł zapisuje wartość bez zmian. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Rozmiar źrenicy każdego oka. Moduł zapamiętuje najmniejszą i największą wartość, jaką odebrał. Wartości powyżej środka zakresu rozszerzają źrenicę, a wartości poniżej go zwężają. |
| `BrowPinchRight`, `BrowPinchLeft` | Ściągnięcie brwi do środka. |
| `BrowLowererRight`, `BrowLowererLeft` | Opuszczenie brwi. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Uniesienie wewnętrznej części brwi. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Uniesienie zewnętrznej części brwi. |

`PupilDiameterRight` i `PupilDiameterLeft` zastępują pojedynczy parametr `PupilDilation` z wcześniejszych kompilacji gry. Moduł ustala zakres podczas działania, więc pierwsze wartości po uruchomieniu mogą się przekładać na nierównomierne zmiany rozmiaru źrenicy.

## Usta, żuchwa i język (Unified Expressions)

Moduł śledzenia ust przez OSC (`ABI_RC.Systems.FaceTracking.Impl.OSCMouthTrackingModule`) przypisuje każdą nazwę Unified Expressions v2 do jednego ruchu w obrębie ust. Rozpoznaje poniższe nazwy.

```text
NoseSneerRight       NoseSneerLeft
NasalDilationRight   NasalDilationLeft
NasalConstrictRight  NasalConstrictLeft
CheekSquintRight     CheekSquintLeft
JawOpen              MouthClosed
JawClench            JawMandibleRaise
LipSuckUpperRight    LipSuckUpperLeft
LipSuckLowerRight    LipSuckLowerLeft
LipSuckCornerRight   LipSuckCornerLeft
LipFunnelUpperRight  LipFunnelUpperLeft
LipFunnelLowerRight  LipFunnelLowerLeft
LipPuckerUpperRight  LipPuckerUpperLeft
LipPuckerLowerRight  LipPuckerLowerLeft
MouthUpperUpRight    MouthUpperUpLeft
MouthLowerDownRight  MouthLowerDownLeft
MouthUpperDeepenRight MouthUpperDeepenLeft
MouthCornerPullRight MouthCornerPullLeft
MouthCornerSlantRight MouthCornerSlantLeft
MouthDimpleRight     MouthDimpleLeft
MouthFrownRight      MouthFrownLeft
MouthStretchRight    MouthStretchLeft
MouthRaiserUpper     MouthRaiserLower
MouthPressRight      MouthPressLeft
MouthTightenerRight  MouthTightenerLeft
TongueOut            TongueRoll
TongueTwistRight     TongueTwistLeft
SoftPalateClose      ThroatSwallow
NeckFlexRight        NeckFlexLeft
```

`SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight` i `NeckFlexLeft` pojawiły się w bieżącej kompilacji gry.

### Parametry ust o wartościach dodatnich i ujemnych

Niektóre parametry przyjmują jedną wartość zmiennoprzecinkową ze znakiem. Moduł na podstawie znaku wybiera jeden z dwóch slotów Unified Expressions.

| Parametr | Zapis dla wartości dodatniej | Zapis dla wartości ujemnej |
|-----------|-----------------------|-----------------------|
| `CheekPuffSuckRight` | nadęcie prawego policzka | wciągnięcie prawego policzka |
| `CheekPuffSuckLeft` | nadęcie lewego policzka | wciągnięcie lewego policzka |
| `JawX` | żuchwa w prawo | żuchwa w lewo |
| `JawZ` | żuchwa do przodu | żuchwa do tyłu |
| `MouthUpperX` | górna warga w prawo | górna warga w lewo |
| `MouthLowerX` | dolna warga w prawo | dolna warga w lewo |
| `TongueX` | język w prawo | język w lewo |
| `TongueY` | język w górę | język w dół |
| `TongueArchY` | wygięcie języka w górę | wygięcie języka w dół |
| `TongueShape` | dodatni wariant kształtu | ujemny wariant kształtu |

Parametr komponentu Animator dostaje surową wartość zmiennoprzecinkową ze znakiem. Rozdzielenie na dwa sloty zachodzi tylko po stronie śledzenia twarzy.

## Limit czasu

Oba moduły zapamiętują, kiedy ostatnio rozpoznały parametr. Po 5 s bez rozpoznanej wartości `IsDataAvailable()` zwraca `false` aż do nadejścia nowych danych. Metoda zwraca `false` również wtedy, gdy serwer OSC nie działa.

## Parametry udostępniane przez OSCQuery

Gdy serwer OSC nasłuchuje, `OSCAvatarModule.SetupOSCQuery` udostępnia wszystkie parametry awatara pod `/avatar/parameters/...`. Jeśli śledzenie oczu obsługuje moduł OSC, metoda dodaje również właściwe mu nazwy z prefiksem `v2/` (`v2/EyeLeftX`, `v2/EyeLidRight`, `v2/PupilDiameterRight` i pozostałe), nawet jeśli Animator awatara ich nie deklaruje. Tak samo działa to dla modułu śledzenia ust. Zdalny klient OSCQuery może wtedy przesyłać dane śledzenia twarzy przez standardowy kanał `/avatar/parameters/` bez deklarowania przez twórcę awatara każdego kształtu mimiki.

:::note[Wkrótce w public-nightly]
Od kompilacji 27002562 (2026-11-29) gra przyjmuje też dane śledzenia twarzy w jednej wiadomości OSC pod adresem `/tracking/face/v1`. Jej jedynym argumentem jest blob o długości dokładnie 102 bajtów. Każdy bajt odpowiada jednemu kształtowi mimiki Unified Expressions, a wartości od 0 do 255 są przeliczane na zakres od 0 do 1. Moduł OSC śledzenia oczu odczytuje pierwsze 26 bajtów, a moduł OSC śledzenia ust pozostałe 76. Gra ignoruje bloby o innej długości. OSCQuery udostępnia też `/avatar/name`, czyli nazwę bieżącego awatara jako ciąg znaków tylko do odczytu, oraz `/avatar/avatarfullfacetracking`, czyli wartość logiczną tylko do odczytu. Ta wartość jest prawdziwa, gdy awatar obsługuje śledzenie twarzy, nie ma synchronizowanego parametru o nazwie z prefiksem `v2/` i działa moduł OSC śledzenia oczu lub ust. Aplikacja wysyłająca dane może odczytać tę flagę, żeby wybrać między blobem a kanałem `/avatar/parameters/`.
:::
