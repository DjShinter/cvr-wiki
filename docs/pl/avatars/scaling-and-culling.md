---
title: "Skalowanie i ukrywanie avatarów"
description: "Skalowanie avatarów w bieżącym buildzie gry: zakres, sposób stosowania skali, starsze animacje i adresy OSC oraz ukrywanie zdalnych avatarów i ograniczanie ich danych sieciowych."
tags: [avatars, runtime, scaling, culling, network, osc]
source: "ABI_RC.Systems.AvatarScaling.UniversalScaling (Assembly-CSharp.dll)"
sourceHash: "fc184f350df4"
---

Rozmiar każdego avatara można zmienić w grze, również bez osobnego menu przygotowanego przez twórcę. Klient może ukrywać dowolny zdalny avatar i ograniczać ilość otrzymywanych o nim danych, gdy nie są potrzebne oglądającemu. Te mechanizmy wpływają na skalę obiektu głównego, działanie komponentu Animator i animację twarzy u innych graczy.

## Uniwersalne skalowanie [#universal-scaling]

Uniwersalne skalowanie pozwala graczowi wybrać wysokość oczu dowolnego avatara w metrach. Przy wczytywaniu gra przyjmuje składową Y ustawienia View Position w [CVR Avatar](/cck/components/cvr-avatar) za naturalną wysokość oczu i względem niej oblicza skalę. Skalowaniem zajmują się `ABI_RC.Systems.AvatarScaling.UniversalScaling` i `ABI_RC.Core.Player.PlayerSetup` w bibliotece `Assembly-CSharp.dll`.

### Zakres [#range]

Dozwolony zakres zależy od źródła żądania.

| Źródło | Zakres | Zastosowanie |
|--------|-------|---------|
| Użytkownik | Od `0.2` m do `5` m lub węższy zakres z reguł świata | Suwak Avatar Scale, gest skalowania, akcja resetowania wysokości i przycisk Copy Height na stronie gracza |
| Zewnętrzne | Od `0.01` m do `10000` m lub zakres ustawiony w świecie | OSC `/avatar/eyeheight` i mody |
| Świat | Od `0.01` m do `10000` m | Reguły świata |

Reguła świata może wyłączyć ręczne skalowanie lub zawęzić zakres użytkownika. Obie granice muszą mieścić się między `0.2` a `5` m. Po opuszczeniu świata gra usuwa jego reguły. Jeśli świat ustawił wysokość, gra przywraca wartość wybraną przez gracza. W bieżącym buildzie reguły mogą ustawiać wyłącznie mody, ponieważ CCK, Lua i WASM nie udostępniają takiej funkcji. Przy wyłączonym skalowaniu ręcznym gra pomija żądania użytkownika i OSC. Skrypty mogą odczytywać wysokość (Lua `Avatar` `GetHeight`, WASM `GetInitialHeight` i `GetCurrentHeight`, zobacz [Powiązania CVR](/wasm/api/cvr-bindings)), ale nie mogą jej zmienić.

### Stosowanie skali [#how-the-scale-is-applied]

U lokalnego klienta gra w każdej klatce zapisuje `localScale` obiektu głównego avatara.

```csharp
float s = InitialScale.y * (height / initialEyeHeight);
AvatarTransform.localScale = new Vector3(s, s, s);
```

`InitialScale` oznacza skalę obiektu głównego z chwili publikacji avatara. Gra używa tylko składowej Y, więc przy aktywnym uniwersalnym skalowaniu wszystkie osie mają tę samą skalę, nawet jeśli początkowo się różniły. Po zmianie skali gra dostosowuje rozmiar kolidera postaci (nie poniżej `0.05`), przestrzeni gry, przenośnej kamery, menu i promieni kontrolerów.

Gra przesyła wysokość oczu w danych sieciowych obiektu głównego. Pozostali klienci stosują ten sam sposób skalowania, korzystając z wysokości oczu i skali obiektu głównego swojej kopii. Zmieniają też wysokość kapsuły gracza na co najmniej `0.5` m, a promień na `height / 6` (co najmniej `0.05` m). Zdalne skalowanie działa tylko na avatarach humanoidalnych, ponieważ korzysta z sieciowego rigu IK.

| Klucz ustawienia | Wartość domyślna | Znaczenie |
|-------------|---------|---------|
| `AvatarHeight` | `0` (brak zapisu) | Ostatnia wybrana wysokość w metrach. |
| `AvatarScalingPersistHeight` | `false` | Zachowanie wysokości przy zmianie avatara. Gdy opcja jest wyłączona, każdy avatar zaczyna z własną wysokością oczu. |
| `AvatarScalingSmooth` | `false` | Płynne przejście do nowej wysokości. |
| `GestureAvatarScale` | `2` | Gest skalowania w VR. `0` wyłączony, `1` chwyt, `2` chwyt i spust. |
| `GestureAvatarScaleInvert` | `false` | Odwraca przypisanie ruchów dłoni do powiększania i pomniejszania. |
| `ControlScalingDetectLegacy` | `true` | Wykrywa animacje skali zgodnie z opisem poniżej. |

### Starsze animacje skalowania [#legacy-scaling-animations]

Starsze avatary zmieniają rozmiar przez animowanie `localScale` obiektu głównego przełącznikiem lub suwakiem w menu. Gra wykrywa to, aby uniwersalne skalowanie nie nadpisywało animacji. Gdy wykrywanie jest włączone i po ponad sekundzie od ostatniej zmiany skali przez uniwersalne skalowanie obiekt główny otrzyma wartość inną niż zapisana przez grę, gra przechodzi w tryb zgodności. Przestaje nadpisywać skalę, pozwala zadziałać animacji i przelicza zapamiętaną wysokość (`initialEyeHeight * animatedScale.y / InitialScale.y`). Tę wysokość wysyła przez sieć, więc inni gracze widzą animowaną zmianę rozmiaru.

Przy kolejnym użyciu suwaka, gestu lub OSC uniwersalne skalowanie przejmuje sterowanie i nadpisuje skalę z animacji. Gdy wykrywanie starszych animacji jest wyłączone, ten mechanizm stale nadpisuje skalę obiektu głównego, więc animacja skali nie działa. Wykrywanie jest również zablokowane przez pierwszą sekundę po wczytaniu avatara, dlatego gra nadpisuje skalę zapisaną przez stan domyślny.

### Adresy OSC [#osc-endpoints]

Moduł OSC avatara udostępnia skalę. Wartości tylko do odczytu pokazuje również OSCQuery. Pozostałe adresy opisuje strona [Śledzenie twarzy przez OSC](/avatars/osc-face-tracking).

| Adres | Kierunek | Typ | Znaczenie |
|---------|-----------|------|---------|
| `/avatar/eyeheight` | odbierany i wysyłany | float | Bieżąca wysokość oczu w metrach. Jedna wartość zmiennoprzecinkowa ustawia wysokość jako żądanie zewnętrzne. Gra wysyła wartość przy zmianie wysokości i po zmianie avatara. |
| `/avatar/eyeheightmin` | wysyłany | float | Najmniejsza wysokość dostępna dla użytkownika. |
| `/avatar/eyeheightmax` | wysyłany | float | Największa wysokość dostępna dla użytkownika. |
| `/avatar/eyeheightscalingallowed` | wysyłany | bool | `false`, gdy reguła świata zabrania skalowania. Gra pomija wtedy zapisy do `/avatar/eyeheight`. |

### Przygotowanie avatara do skalowania [#what-to-do-as-a-creator]

1. Ustaw View Position w [CVR Avatar](/cck/components/cvr-avatar) na wysokości oczu. Ten punkt określa wysokość odniesienia, więc zbyt wysoki punkt widoku sprawi, że avatar będzie za mały przy każdej wybranej wysokości.
2. Usuń przełączniki i suwaki animujące skalę obiektu głównego. Uniwersalne skalowanie działa u każdego gracza, a gracze z wyłączonym wykrywaniem starszych animacji i tak nie zobaczą ich efektu.
3. Jeśli efekt ma zmieniać wielkość części avatara, animuj obiekt podrzędny. Gra nadpisuje wyłącznie skalę obiektu głównego.

## Ukrywanie zdalnych avatarów [#remote-avatar-culling]

Każdy klient osobno ustala dla każdego zdalnego gracza, czy wyświetlać jego avatar i ile danych sieciowych pobierać. Odpowiadają za to `ABI_RC.Systems.NetworkIK.NetworkPlayerSystem` i jego `CullingJob` w bibliotece `Assembly-CSharp.dll`.

### Kamery uwzględniane przy ocenie widoczności [#cameras-that-count]

Gra ocenia położenie każdego zdalnego gracza względem widoku lokalnego gracza (aktywnego odbiornika dźwięku) i maksymalnie ośmiu kamer oznaczonych jako ważne. Przenośna kamera i kamera poruszająca się po ścieżce rejestrują się jako ważne, więc filmowane przez nie avatary są traktowane jako widoczne, nawet gdy gracz patrzy gdzie indziej. Gra uwzględnia tylko aktywne i włączone kamery. Lustra nie należą do tej listy.

Gracz jest w polu widzenia, gdy jego obiekt główny znajduje się do `3` m od dowolnej uwzględnianej kamery albo kierunek do niego tworzy kąt mniejszy niż około 101 stopni z kierunkiem patrzenia kamery (iloczyn skalarny co najmniej `-0.2`). Gra sprawdza szeroki stożek bez testu bryły widzenia kamery. Do dalszych obliczeń bierze odległość od najbliższej z uwzględnianych kamer.

### Dlaczego avatar jest ukrywany? [#why-an-avatar-gets-culled]

Ukrywanie avatarów wymaga włączenia odpowiednich ustawień filtra zawartości u oglądającego. Przy wszystkich trzech opcjach wyłączonych ten mechanizm nie ukrywa żadnego avatara.

| Powód | Klucz ustawienia | Wartość domyślna | Reguła |
|--------|-------------|---------|------|
| `Distance` | `ContentFilterBlockAvatarsAtDistance`, odległość w `ContentFilterBlockAvatarsAtDistanceDistance` | wyłączone, `10` m | Gra ukrywa avatar poza granicą. Pokazuje go ponownie `0.5` m przed granicą. |
| `View` | `ContentFilterBlockAvatarsOutsideView` | wyłączone | Gra ukrywa avatar poza polem widzenia. |
| `Rank` | `ContentFilterBlockAvatarsUseMaximumLimit`, liczba w `ContentFilterBlockAvatarsMaximumLimit` | wyłączone, `10` | Gra pokazuje określoną liczbę najbliższych avatarów. Już widoczne avatary zyskują przewagę `1.5` m, co ogranicza migotanie na granicy. |

Gra wyłącza znajomych z limitów odległości i liczby, chyba że oglądający włączy `ContentFilterBlockAvatarsAtDistanceDistanceFilterFriends`. Znajomi objęci wyjątkiem nie zajmują miejsc w limicie liczby avatarów.

Plakietki z nazwami podlegają osobnym regułom. Plakietka jest widoczna, gdy gracz jest w polu widzenia i w odległości do `25` m.

### Przebieg ukrywania avatara [#what-happens-when-an-avatar-is-culled]

Aby prześledzić kolejność zmian, sprawdź stan avatara na poszczególnych etapach.

1. W klatce, w której gra zaczyna ukrywać avatar, sprawdź wartość parametru podstawowego `IsAnimatorEnabled`. Gra ustawia go na `false`, a Animator wykonuje jeszcze jedną aktualizację z tą wartością. Użyj parametru, aby przełączyć avatar w stan odpowiedni do zatrzymania (zobacz [Parametry komponentu Animator](/avatars/animator-parameters)).
2. W następnej klatce sprawdź obiekt główny GameObject avatara. Gra go dezaktywuje, a Animator zachowuje stan po wyłączeniu.
3. Podczas ukrycia uwzględnij, że klient przestaje stosować parametry podstawowe z pakietu ruchu i wypisuje się ze strumienia [Advanced Avatar Settings](/avatars/aas-bookkeeping) gracza.
4. Po ponownym wyświetleniu sprawdź, czy obiekt główny jest aktywny. Gra przywraca `IsAnimatorEnabled` na `true`, stosuje buforowane wartości AAS, zapisuje na nowo pełny zestaw parametrów podstawowych i wymusza `CancelEmote` na jedną klatkę.

Gdy obiekt główny jest nieaktywny, działanie wstrzymują między innymi Animator, Dynamic Bones i Magica Cloth (zobacz [Dynamika](/avatars/dynamics)), ograniczenia Unity, cząsteczki, źródła dźwięku, światła, skrypty Lua i aktualizacje Custom Render Texture. Poza avatarem nadal działają głos gracza, kolider kapsułowy (wciąż dopasowywany do wysokości przesłanej przez sieć), plakietka z nazwą i aktualizacja pozycji obiektu głównego. Gra nadal odbiera ograniczony zestaw danych sieciowych.

Jeśli avatar pozostaje ukryty z powodu odległości lub limitu liczby dłużej niż `ExperimentalDormantAvatarSeconds` (domyślnie `60`), gra usuwa go z pamięci, a po powrocie w zasięg pobiera i odtwarza ponownie. Ukrycie wyłącznie z powodu pola widzenia nie usuwa avatara z pamięci.

Widoczne zdalne avatary nadal podlegają mechanizmowi widoczności Unity. Gra ustawia w ich komponencie Animator tryb Cull Update Transforms, więc maszyna stanów działa poza ekranem, lecz Animator nie zapisuje transformacji kości, gdy żaden renderer avatara nie jest widoczny.

## Poziom zainteresowania danymi Network IK [#network-ik-interest]

Niezależnie od ukrywania każdy klient informuje serwer gry, w jakim stopniu potrzebuje danych o każdym zdalnym graczu. Poziom zależy od odległości od najbliższej uwzględnianej kamery, wyświetlania avatara i jego położenia w polu widzenia. Histereza `0.5` m ogranicza częste przełączanie. Klient wysyła zmiany najwyżej raz na `0.15` s, a serwer odpowiednio zmniejsza rozmiar i częstotliwość pakietów Network IK gracza, podobnie jak przy sterowaniu przepływem danych głosowych.

Klient żąda danych śledzenia twarzy, oczu i palców tylko dla graczy w polu widzenia. Przy spadku poziomu najpierw odpada śledzenie twarzy i oczu, następnie palców. Przy najniższych poziomach pakiet zawiera głównie dane obiektu głównego, a aktualizacje mięśni ciała mają ograniczoną częstotliwość. Ukryte avatary mają osobny, niższy poziom. Dokładne progi odległości należą do protokołu serwera i nie są dostępne w `Assembly-CSharp.dll`.

Gdy poziom zainteresowania zdalnym avatarem przestaje obejmować dane twarzy, gra wyłącza na nim komponenty synchronizacji ust i ruchu oczu. Wizemy, mruganie, ruch oczu i wartości [śledzenia twarzy przez OSC](/avatars/osc-face-tracking) przestają się aktualizować w tej kopii, dopóki gracz znów nie znajdzie się blisko i w polu widzenia. Uwzględnij to przy tworzeniu efektów zależnych od śledzenia twarzy. Efekty nie będą się poruszać na avatarze znajdującym się daleko lub za oglądającym.

## Powiązane strony [#related]

Strona [Parametry komponentu Animator](/avatars/animator-parameters) wymienia `IsAnimatorEnabled` i pozostałe parametry podstawowe. [Śledzenie twarzy przez OSC](/avatars/osc-face-tracking) opisuje pozostałe związane z tym adresy OSC, a ustawienie View Position znajduje się w [CVR Avatar](/cck/components/cvr-avatar).
