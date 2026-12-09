---
title: "Śledzenie twarzy przez OSC"
description: "Zapis wartości OSC w komponencie Animator i buforze śledzenia twarzy oraz pełny wykaz parametrów Unified Expressions rozpoznawanych przez moduły OSC w ChilloutVR (oczy, brwi, usta, żuchwa i język)."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "171e8157dead"
---

Każda wartość zmiennoprzecinkowa wysłana przez OSC na adres `/avatar/parameters/<Name>` trafia zarówno do kolejki parametrów komponentu Animator avatara, jak i do kolejki parametrów śledzenia twarzy. Gdy za śledzenie oczu lub ust odpowiada moduł OSC, parametry wymienione na tej stronie sterują mimiką nawet wtedy, gdy kontroler animacji ich nie deklaruje. Wartości OSC typu `int` i `bool` zmieniają wyłącznie parametr komponentu Animator. Każdy z modułów OSC przestaje zgłaszać dostępność danych, jeśli przez 5 s nie otrzyma żadnego rozpoznawanego parametru.

## Zapis do dwóch kolejek [#how-the-dual-write-works]

Metoda `OSCAvatarModule.HandleIncoming` odczytuje adres wiadomości i ustala typ przesłanej wartości.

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

Skrót parametru śledzenia twarzy moduł oblicza z ostatniego segmentu ścieżki, w której separatorem jest `/`.

```csharp
ParameterHash = Animator.StringToHash(
    name.LastIndexOf('/') == -1 ? name : name.Substring(name.LastIndexOf('/') + 1));
```

Adresy `/avatar/parameters/EyeLidRight` i `/avatar/parameters/v2/EyeLidRight` dają więc ten sam skrót na potrzeby śledzenia twarzy. W kolejce komponentu Animator obowiązuje pełna nazwa parametru (`v2/EyeLidRight`), więc prefiks w stylu VRC pozwala uniknąć kolizji z parametrami bez prefiksu. Wiadomość z takim prefiksem zmienia parametr komponentu Animator tylko wtedy, gdy avatar deklaruje go pod identyczną nazwą, na przykład `v2/Foo`.

Do zapisu w komponencie Animator gra zawsze używa metody `PlayerSetup.ChangeAnimatorParam(name, value, ParameterChangeSource.OSC)`, opisanej na stronie [Mechanizmy zapisu parametrów](/avatars/parameter-setters/).

## Parametry oczu i brwi [#eye-and-brow-parameters]

W tabeli zebrano nazwy rozpoznawane przez moduł śledzenia oczu przez OSC (`ABI_RC.Systems.FaceTracking.Impl.OSCEyeTrackingModule`).

| Parametr | Działanie |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Kierunek spojrzenia każdego oka w zakresie od `-1` do `1`. Moduł wyznacza z tych wartości punkt, na którym skupia się wzrok, a na podstawie ich znaku wyznacza też ekspresje spojrzenia w lewo, w prawo, w górę i w dół. |
| `EyeLidRight`, `EyeLidLeft` | Przy mruganiu stopień przymknięcia oka wyznacza `InverseLerp(0.75, 0, value)` (przy `0` oko jest całkowicie zamknięte), a intensywność szerokiego otwarcia oka wynika z `InverseLerp(0.75, 1, value)`. |
| `EyeSquintRight`, `EyeSquintLeft` | Wartość mrużenia oka, zapisywana bez zmian. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Średnica źrenicy każdego oka. Moduł zapamiętuje skrajne odebrane wartości. Powyżej środka tak ustalonego zakresu źrenica się rozszerza, a poniżej zwęża. |
| `BrowPinchRight`, `BrowPinchLeft` | Zsunięcie brwi ku środkowi twarzy. |
| `BrowLowererRight`, `BrowLowererLeft` | Opuszczenie brwi. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Uniesienie wewnętrznej części brwi. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Uniesienie zewnętrznej części brwi. |

Para `PupilDiameterRight` i `PupilDiameterLeft` zastępuje pojedynczy parametr `PupilDilation` ze starszych buildów gry. Ponieważ moduł ustala zakres na podstawie otrzymywanych wartości, tuż po uruchomieniu może przeliczać je nierównomiernie na zmiany średnicy źrenicy.

## Usta, żuchwa i język (Unified Expressions) [#mouth-jaw-tongue-unified-expressions]

Moduł śledzenia ust przez OSC (`ABI_RC.Systems.FaceTracking.Impl.OSCMouthTrackingModule`) wiąże każdą z poniższych nazw Unified Expressions v2 z jedną ekspresją w obrębie ust.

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

Parametry `SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight` i `NeckFlexLeft` dodano w bieżącym buildzie gry.

### Parametry ust o wartościach dodatnich i ujemnych [#bipolar-mouth-parameters]

Niektóre parametry przekazują jedną wartość zmiennoprzecinkową ze znakiem, który rozstrzyga, do którego z dwóch slotów Unified Expressions moduł zapisze wynik.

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

Podział według znaku dotyczy wyłącznie śledzenia twarzy. Do parametru komponentu Animator trafia pierwotna wartość zmiennoprzecinkowa wraz ze znakiem.

## Limit czasu oczekiwania na dane [#timeout]

Każdy moduł zapamiętuje czas otrzymania ostatniego rozpoznanego parametru. Jeśli od tego momentu minie 5 s, `IsDataAvailable()` zwraca `false` do chwili odebrania nowych danych. Wynik to również `false`, gdy serwer OSC nie działa.

## Parametry udostępniane przez OSCQuery [#oscquery-surface]

Po powiązaniu serwera OSC z adresem nasłuchu metoda `OSCAvatarModule.SetupOSCQuery` udostępnia wszystkie parametry avatara pod ścieżką `/avatar/parameters/...`. Jeśli aktywny jest moduł śledzenia oczu przez OSC, metoda dodaje też nazwy parametrów oczu z prefiksem `v2/` (`v2/EyeLeftX`, `v2/EyeLidRight`, `v2/PupilDiameterRight` i pozostałe), nawet gdy kontroler animacji avatara ich nie deklaruje. Ta sama zasada dotyczy parametrów aktywnego modułu śledzenia ust przez OSC. Zdalny klient OSCQuery może dzięki temu przesyłać dane śledzenia twarzy standardowym kanałem `/avatar/parameters/`, bez konieczności deklarowania każdej ekspresji z osobna przez twórcę avatara.

OSCQuery udostępnia też `/avatar/name`, czyli nazwę bieżącego avatara jako ciąg znaków tylko do odczytu, oraz `/avatar/avatarfullfacetracking`, czyli wartość logiczną tylko do odczytu. Flaga przyjmuje wartość prawdziwą, gdy avatar obsługuje śledzenie twarzy, żaden synchronizowany parametr nie ma nazwy zaczynającej się od `v2/` ani zawierającej `/v2/`, a moduł OSC oczu lub ust jest aktywny. Aplikacja wysyłająca dane może na tej podstawie wybrać między opisanym niżej blokiem danych a kanałem `/avatar/parameters/`.

## Blok danych śledzenia twarzy [#face-blob]

Gra przyjmuje także dane śledzenia twarzy w pojedynczym komunikacie OSC pod adresem `/tracking/face/v1`, którego jedynym argumentem jest blok dokładnie 102 bajtów (blob). Każdej ekspresji Unified Expressions odpowiada jeden bajt, a wartości od 0 do 255 są przeliczane na zakres od 0 do 1. Moduł OSC oczu odczytuje pierwsze 26 bajtów, a moduł OSC ust pozostałe 76. Gra pomija blok o innej długości lub komunikat z więcej niż jednym argumentem.
