---
title: "Śledzenie twarzy przez OSC"
description: "Przekazywanie danych śledzenia twarzy przez OSC do avatara, wartości zmiennoprzecinkowe pod /avatar/parameters zasilające komponent Animator i śledzenie twarzy, nazwy parametrów oczu i Unified Expressions rozpoznawane przez moduły OSC, prefiks v2/, limit czasu, OSCQuery i kolejność bajtów w bloku danych."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "035d3e909d4f"
---

Aplikacje do śledzenia twarzy działające na komputerze mogą sterować twarzą avatara przez OSC na dwa sposoby: przesyłając osobne wartości zmiennoprzecinkowe pod adresem `/avatar/parameters/<Name>` albo jeden blok 102 bajtów pod adresem `/tracking/face/v1`. Gra odczytuje oba formaty po wybraniu OSC jako modułu śledzenia twarzy, a avatar odwzorowuje ruch za pomocą komponentów [CVR Face Tracking](/cck/components/cvr-face-tracking). Poniżej opisano nazwy i kolejność bajtów. Porty i pozostałe funkcje OSC opisuje strona [OSC](/avatars/osc/).

## Włączanie śledzenia [#turning-it-on]

Wybierz OSC w ustawieniach Settings > Implementation > Face tracking > Eye Tracking Module oraz Mouth Tracking Module. Każdy moduł można wybrać niezależnie. Samo OSC musi być włączone (zobacz [OSC](/avatars/osc/)). Moduł OSC przekazuje dane tylko podczas pracy serwera OSC. Po 5 s od ostatniej rozpoznanej wartości przestaje je zgłaszać aż do otrzymania nowych danych. Typy [strumieni parametrów](/avatars/parameter-streams/) Local Player Eye Tracking i Local Player Mouth Tracking odczytują ten sam stan.

## Wartości zmiennoprzecinkowe w komponencie Animator i śledzeniu twarzy [#floats-feed-the-animator-and-face-tracking]

Każda wartość zmiennoprzecinkowa wysłana pod adresem `/avatar/parameters/<Name>` ma dwa zastosowania. Zapisuje parametr komponentu Animator o dokładnie takiej nazwie, jeśli avatar go deklaruje, tak samo jak przy innych zapisach parametrów przez OSC. Trafia również do aktywnych modułów śledzenia twarzy OSC, które rozpoznają parametr na podstawie ostatniej części nazwy po końcowym znaku `/`. Zarówno `/avatar/parameters/EyeLidRight`, jak i `/avatar/parameters/v2/EyeLidRight` sterują więc wartością śledzenia twarzy dla `EyeLidRight`, niezależnie od tego, czy komponent Animator deklaruje którąkolwiek z tych nazw.

W komponencie Animator liczy się pełna nazwa: `v2/EyeLidRight` zapisuje tylko parametr o dokładnej nazwie `v2/EyeLidRight`. Nazwy z prefiksem nigdy więc nie kolidują z własnymi parametrami bez prefiksu. Wartości całkowite i logiczne oraz komunikaty bez argumentu zapisują tylko parametr komponentu Animator, ponieważ śledzenie twarzy przyjmuje wyłącznie wartości zmiennoprzecinkowe.

## Parametry oczu i brwi [#eye-and-brow-parameters]

Moduł śledzenia oczu przez OSC rozpoznaje następujące nazwy.

| Parametr | Efekt |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Kierunek spojrzenia każdego oka w zakresie od `-1` do `1`. Moduł wyznacza z nich punkt skupienia wzroku, a na podstawie znaku wartości także ekspresje spojrzenia w lewo, w prawo, w górę i w dół. |
| `EyeLidRight`, `EyeLidLeft` | `0` oznacza zamknięte oko, `0.75` otwarte i rozluźnione, a `1` szeroko otwarte. Zamykanie przebiega od `0.75` do `0`, a coraz szersze otwieranie od `0.75` do `1`. |
| `EyeSquintRight`, `EyeSquintLeft` | Przymrużenie oka, wartość zapisywana bez zmian. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Rozmiar źrenicy każdego oka. Moduł zapamiętuje najmniejszą i największą otrzymaną wartość. Wartości powyżej środka tego zakresu sterują rozszerzeniem źrenicy, a poniżej niego jej zwężeniem. |
| `BrowPinchRight`, `BrowPinchLeft` | Ściągnięcie brwi. |
| `BrowLowererRight`, `BrowLowererLeft` | Opuszczenie brwi. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Uniesienie wewnętrznej części brwi. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Uniesienie zewnętrznej części brwi. |

`PupilDiameterRight` i `PupilDiameterLeft` zastępują pojedynczy parametr `PupilDilation` z wcześniejszych buildów gry. Ponieważ zakres jest ustalany podczas pracy modułu, pierwsze wartości po jego uruchomieniu mogą być przeliczane nierównomiernie.

## Usta, szczęka i język (Unified Expressions) [#mouth-jaw-and-tongue-unified-expressions]

Moduł śledzenia ust przez OSC przypisuje każdą nazwę Unified Expressions v2 do jednej ekspresji w obrębie ust. Rozpoznaje następujące nazwy.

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

`SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight` i `NeckFlexLeft` to nowe parametry w bieżącym buildzie gry.

### Parametry ust z wartościami ze znakiem [#signed-mouth-parameters]

Kilka parametrów przekazuje pojedynczą wartość zmiennoprzecinkową ze znakiem, a moduł rozdziela ją między dwie ekspresje w zależności od znaku.

| Parametr | Zapis przy wartości dodatniej | Zapis przy wartości ujemnej |
|-----------|-----------------------|-----------------------|
| `CheekPuffSuckRight` | nadęcie prawego policzka | wciągnięcie prawego policzka |
| `CheekPuffSuckLeft` | nadęcie lewego policzka | wciągnięcie lewego policzka |
| `JawX` | szczęka w prawo | szczęka w lewo |
| `JawZ` | szczęka do przodu | szczęka do tyłu |
| `MouthUpperX` | górna warga w prawo | górna warga w lewo |
| `MouthLowerX` | dolna warga w prawo | dolna warga w lewo |
| `TongueX` | język w prawo | język w lewo |
| `TongueY` | język w górę | język w dół |
| `TongueArchY` | wygięcie języka w górę | wygięcie języka w dół |
| `TongueShape` | dodatni wariant kształtu | ujemny wariant kształtu |

Jeśli avatar deklaruje jedną z tych nazw, parametr komponentu Animator nadal otrzymuje surową wartość zmiennoprzecinkową ze znakiem. Rozdzielenie zachodzi tylko w module śledzenia twarzy.

## OSCQuery [#oscquery]

OSCQuery udostępnia wszystkie parametry deklarowane przez avatar pod adresem `/avatar/parameters/`. Podczas pracy modułu śledzenia oczu przez OSC udostępnia również `v2/EyeLeftX`, `v2/EyeLeftY`, `v2/EyeRightX`, `v2/EyeRightY`, `v2/EyeLidRight` i `v2/EyeLidLeft`. Jeśli avatar ma komponent CVR Face Tracking, podczas pracy modułu śledzenia oczu przez OSC dodaje pozostałe nazwy parametrów oczu z prefiksem `v2/` (`v2/EyeSquintRight`, `v2/PupilDiameterRight` itd.), a podczas pracy modułu śledzenia ust przez OSC dodaje wszystkie nazwy parametrów ust z prefiksem `v2/`. Pomija nazwę, jeśli któryś z własnych parametrów avatara już się nią kończy. Dzięki temu aplikacja obsługująca OSCQuery znajduje kanał dla każdej ekspresji, nawet jeśli avatar ich nie deklaruje.

OSCQuery udostępnia też `/avatar/avatarfullfacetracking`, wartość logiczną tylko do odczytu. Ma ona wartość prawda, gdy avatar ma komponent CVR Face Tracking, nie ma synchronizowanego parametru o nazwie zaczynającej się od `v2/` lub zawierającej `/v2/`, a moduł śledzenia oczu lub ust przez OSC działa. Aplikacja wysyłająca może odczytać tę flagę (gra przesyła ją także po każdej zmianie avatara), aby wybrać blok danych śledzenia twarzy albo kanał `/avatar/parameters/`.

## Blok danych śledzenia twarzy [#face-blob]

Gra przyjmuje także dane śledzenia twarzy w pojedynczym komunikacie OSC pod adresem `/tracking/face/v1`, którego jedynym argumentem jest blok dokładnie 102 bajtów. Każdej ekspresji Unified Expressions odpowiada jeden bajt, a wartości od `0` do `255` są przeliczane na zakres od `0` do `1`. Moduł śledzenia oczu przez OSC odczytuje pierwsze 26 bajtów, a moduł śledzenia ust przez OSC pozostałe 76. Gra pomija blok o innej długości lub komunikat z więcej niż jednym argumentem. Jeśli w jednej klatce przyjdzie kilka bloków, wykorzystuje tylko najnowszy. Kierunek spojrzenia każdego oka oblicza na podstawie czterech ekspresji związanych z kierunkiem jego ruchu.

| Bajty | Ekspresje w kolejności |
|-------|------------------|
| `0` do `7` | EyeLookOutRight, EyeLookInRight, EyeLookUpRight, EyeLookDownRight, EyeLookOutLeft, EyeLookInLeft, EyeLookUpLeft, EyeLookDownLeft |
| `8` do `9` | EyeClosedRight, EyeClosedLeft |
| `10` do `13` | EyeDilationRight, EyeDilationLeft, EyeConstrictRight, EyeConstrictLeft |
| `14` do `17` | EyeSquintRight, EyeSquintLeft, EyeWideRight, EyeWideLeft |
| `18` do `25` | BrowPinchRight, BrowPinchLeft, BrowLowererRight, BrowLowererLeft, BrowInnerUpRight, BrowInnerUpLeft, BrowOuterUpRight, BrowOuterUpLeft |
| `26` do `35` | NasalDilationRight, NasalDilationLeft, NasalConstrictRight, NasalConstrictLeft, CheekSquintRight, CheekSquintLeft, CheekPuffRight, CheekPuffLeft, CheekSuckRight, CheekSuckLeft |
| `36` do `43` | JawOpen, JawRight, JawLeft, JawForward, JawBackward, JawClench, JawMandibleRaise, MouthClosed |
| `44` do `57` | LipSuckUpperRight, LipSuckUpperLeft, LipSuckLowerRight, LipSuckLowerLeft, LipSuckCornerRight, LipSuckCornerLeft, LipFunnelUpperRight, LipFunnelUpperLeft, LipFunnelLowerRight, LipFunnelLowerLeft, LipPuckerUpperRight, LipPuckerUpperLeft, LipPuckerLowerRight, LipPuckerLowerLeft |
| `58` do `65` | MouthUpperUpRight, MouthUpperUpLeft, MouthUpperDeepenRight, MouthUpperDeepenLeft, NoseSneerRight, NoseSneerLeft, MouthLowerDownRight, MouthLowerDownLeft |
| `66` do `85` | MouthUpperRight, MouthUpperLeft, MouthLowerRight, MouthLowerLeft, MouthCornerPullRight, MouthCornerPullLeft, MouthCornerSlantRight, MouthCornerSlantLeft, MouthFrownRight, MouthFrownLeft, MouthStretchRight, MouthStretchLeft, MouthDimpleRight, MouthDimpleLeft, MouthRaiserUpper, MouthRaiserLower, MouthPressRight, MouthPressLeft, MouthTightenerRight, MouthTightenerLeft |
| `86` do `101` | TongueOut, TongueUp, TongueDown, TongueRight, TongueLeft, TongueRoll, TongueBendDown, TongueCurlUp, TongueSquish, TongueFlat, TongueTwistRight, TongueTwistLeft, SoftPalateClose, ThroatSwallow, NeckFlexRight, NeckFlexLeft |

## Testowanie [#testing]

Włącz Settings > Implementation > OSC > Enable Verbose Logging i sprawdź w logu gry, czy pojawia się wpis `[Receiving] Found handler and Queued action for /tracking/face/v1` lub wpisy dotyczące adresów parametrów (zobacz [OSC](/avatars/osc/#testing-your-setup)). Inni gracze widzą ruch twarzy avatara tylko wtedy, gdy są blisko i patrzą na gracza korzystającego z tego avatara. Zobacz [Skalowanie i ukrywanie avatarów](/avatars/scaling-and-culling/#network-ik-interest).
