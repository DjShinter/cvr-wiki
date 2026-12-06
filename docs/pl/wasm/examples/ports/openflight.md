---
title: Port OpenFlight
description: Port OpenFlight autorstwa Mattshark89 z VRChat Udon na CVR WASM zachowuje logikę trybów lotu. Pomija model lotu, w którym siła nośna zależy od prędkości dłoni podczas machnięcia.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "fce75bdfb1be"
---

W OpenFlight skrypt śledzi zmiany położenia dłoni i po wykryciu machnięcia nadaje graczowi impuls w górę proporcjonalny do prędkości dłoni. CVR WASM nie udostępnia skryptom transformacji dłoni, więc tego modelu lotu nie da się odtworzyć. Port zachowuje logikę określającą, kto i kiedy może latać, czyli maszynę stanów `FlightMode`, sprawdzanie avatara na liście dozwolonych oraz punkty wywołania `CanFly` i `CannotFly`. Za sam lot odpowiada zastępczy skrypt `SimpleHoverFlight`, który steruje ruchem na podstawie osi z `CVRInput`.

## Zakres portu [#what-ports-and-what-doesnt]

| Element | Obsługa w porcie | Uwagi |
| --- | --- | --- |
| Typ wyliczeniowy `FlightMode` i maszyna stanów | Tak | Działanie bez zmian. |
| Lista dozwolonych avatarów w `AvatarDetection` | Tak | Komponent używa identyfikatora zwracanego przez `Player.GetWornAvatar().GetContentId()` w miejsce identyfikatora avatara VRChat. |
| Zmiana aktywności obiektu podrzędnego GameObject przez `SwitchFlight(bool)` | Tak | Komponent nadal korzysta z `SetActive(bool)`. |
| Siła nośna z machnięć w `WingFlightPlusGlide` | Nie | Obliczenia wymagają prędkości dłoni, której skrypt nie może odczytać. |
| Ograniczenie lotu do trybu VR | Częściowo | Brak bezpośredniego odpowiednika `IsUserInVR()`, ale do przybliżonego rozpoznania trybu można użyć wyniku `LocalPlayer.GetPlaySpaceOffset()`. W trybie desktopowym metoda zawsze zwraca `Vector3.zero`, a w VR zwykle zwraca niezerowe przesunięcie obszaru gry. Jeśli gracz VR znajduje się dokładnie w środku obszaru śledzenia, metoda również zwróci zero, dopóki gracz się nie poruszy. |
| Pobieranie listy dozwolonych avatarów w formacie JSON w trakcie gry | Nie | Uprawnienia świata obejmują flagę HTTP (`HttpApiAllowed`), ale obsługę pobierania listy pozostawiono twórcy. |

## Sposób działania portu [#port-strategy]

Oryginał zawiera trzy skrypty potrzebne podczas gry (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`) oraz skrypty pomocnicze do obsługi interfejsu, integracji i zapisu do logu. Port również składa się z trzech skryptów. W `OpenFlight` zachowano strukturę maszyny stanów i sposób połączenia z pozostałymi komponentami. Skrypt `AvatarDetection` nadal udostępnia publiczną metodę `ReevaluateFlight()`, a listę dozwolonych avatarów przechowuje w tablicy `string[]` wypełnianej z góry w panelu Inspector. Skrypt `SimpleHoverFlight`, który zastępuje `WingFlightPlusGlide`, odczytuje `CVRInput.Movement` oraz stany przycisków `Jump` i `Sprint`. Następnie ustawia prędkość za pomocą `LocalPlayer.CharacterController.SetVelocity()`, przekazując wektor obrócony zgodnie z wynikiem `LocalPlayer.CharacterController.GetRotation()`.

Port pomija pozostałe elementy (`PoolController`, `PlayerInfoStore`, warstwę interfejsu i integrację z `CyanPlayerObjectPool`), ponieważ służą do synchronizacji pul graczy w VRChat i nie mają bezpośrednich odpowiedników w CVR.

## Konfiguracja [#wiring]

1. Dodaj komponent `OpenFlight` do pustego obiektu głównego o skali 1 w układzie współrzędnych świata.
2. Dodaj komponent `SimpleHoverFlight` do obiektu podrzędnego GameObject i przypisz ten obiekt do pola `OpenFlight.wingedFlight`.
3. Dodaj komponent `AvatarDetection` do osobnego obiektu GameObject, przypisz go do pola `OpenFlight.avatarDetection` i wpisz identyfikatory zasobów avatarów do `flightWhitelist`.
4. Wywołaj `avatarDetection.ReevaluateFlight()` po zmianie avatara. Skrypty nie otrzymują zdarzenia zmiany avatara, więc przypisz tę metodę do przycisku, uruchamiaj ją cyklicznie albo wywołaj w `OnPlayerRespawned`.

## Kod źródłowy [#source]

Kod portu znajduje się w plikach [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) oraz [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
