---
title: Przykłady dla avatarów
description: "Możliwości i ograniczenia skryptów WASM na avatarach w obecnym buildzie gry oraz sposoby pracy z tymi ograniczeniami."
tags: [wasm, examples, avatar]
sourceHash: "d8da6dcc54a7"
---

Skrypt avatara uruchamia się u każdego klienta, który wczyta avatar, zarówno u gracza korzystającego z avatara, jak i u pozostałych. Moduły avatarów korzystają z tego samego zestawu powiązań co moduły propów, dlatego `FileStorage`, `WorldPermissions`, `WorldSettings` i `World` mają w nich puste implementacje. W obecnym buildzie gry obiekty główne avatarów w ogóle nie otrzymują kontekstu skryptu, przez co każde wywołanie sprawdzające dostęp zgłasza wyjątek. Przed dodaniem skryptu do avatara przeczytaj następną sekcję.

## Stan w wersji 4.0.3-Preview.2-WASM [#current-state-on-403-preview2-wasm]

W obecnym buildzie gry (public-scripting 2026-12-08, build 27217775, stabilne wydanie 2026.4.0 z obsługą skryptów) `CVRScriptContext` przypisuje kontekst tylko obiektom głównym propów z komponentem `CVRSpawnable` i światów z komponentem `CVRWorld`. W przypadku obiektu głównego avatara (`CVRAvatar`) zarówno kontekst obiektu, jak i kontekst właściciela mają wartość `None`. Każde powiązanie sprawdzające dostęp zgłasza więc wyjątek `WasmAccessDeniedException`, ponieważ `None` nie spełnia żadnego wymagania dotyczącego właściciela, nawet `Any`.

Sprawdzanie dostępu obejmuje wszystkie składowe Unity poza `Debug.Log*`, `Object.ToString` i `Object.GetHashCode`. Wyjątek zgłaszają zatem między innymi `transform.position`, `Time.time` i `GetComponent`, a także wywołania CVR sprawdzające dostęp, takie jak `Player.GetUsername`, `LocalPlayer.Respawn` i `Avatar.SetCollisionExcludeLayers`. Gra nie zalicza obiektów z hierarchii avatara do zakresu `Self`, dlatego odrzuca próby zapisu, w tym wywołania `GameObject.SetActive` na obiektach podrzędnych avatara. Metoda `WasmUtils.GetOwnerContext()` zwraca `None` zamiast `Self` lub `Other`.

Działają nadal `Debug.Log`, `Networking.*`, `Avatar.GetCurrentAvatar()`, `Avatar.GetWearer()`, pozostałe metody odczytu w `Player`, `Avatar`, `AvatarPoint`, `Prop` i `Portal`, a także `LocalPlayer.PlayerObject`, metody odczytu w `LocalPlayer.CharacterController` oraz odczyt z `CVRInput`, ponieważ te operacje nie sprawdzają dostępu. Można więc ustalić, czy lokalny gracz korzysta z danego avatara, porównując `Avatar.GetCurrentAvatar().GetWearer()` z `LocalPlayer.PlayerObject`.

Wywołania `Networking` działają, ale nie zapewniają łączności między kopią avatara u gracza, który z niego korzysta, a kopiami u pozostałych. Identyfikator sieciowy powstaje z nazwy obiektu głównego, a obiekt gracza na jego własnym kliencie nosi nazwę `_PLAYERLOCAL`, podczas gdy u pozostałych klientów nosi nazwę zgodną z identyfikatorem tego użytkownika. Kopia avatara na kliencie gracza, który z niego korzysta, ma więc inny identyfikator niż pozostałe, co uniemożliwia wymianę wiadomości z tymi kopiami w obu kierunkach. Sposób użycia identyfikatora opisuje strona [Komunikacja sieciowa](/wasm/networking/#batching-and-flushing).

Każda strona [dokumentacji typów](/wasm/api/types/) wskazuje składowe działające w skryptach avatara. Przed użyciem takiego skryptu sprawdź jego działanie w obecnym buildzie klienta. Dalsza część strony i przykłady przedstawiają sposób pracy przewidziany po wprowadzeniu obsługi kontekstów avatarów.

## Docelowe możliwości skryptów avatarów [#what-avatar-scripts-are-meant-to-do]

Poniższy opis dotyczy docelowego działania skryptów. W obecnym buildzie gry wymienione tu wywołania operujące na hierarchii nadal zgłaszają wyjątki, a `WasmUtils.GetOwnerContext()` zwraca `None` u każdego klienta.

Skrypt avatara może odczytywać i zmieniać dane w hierarchii tego avatara, w tym `transform`, podrzędne obiekty typu `GameObject` oraz ich komponenty. Reaguje na zdarzenia cyklu życia Unity (`Awake`, `Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`) oraz na zdarzenia wyzwalaczy i kolizji na koliderach avatara. Może też obsługiwać zdarzenia gry, takie jak `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnInstanceOwnerChange` (zgłaszane przy zmianie właściciela instancji, choć w obecnym buildzie `Networking.GetInstanceOwner()` nie zwraca żadnego gracza) i `OnInputReady`.

Skrypt ma rozpoznawać, czy lokalny gracz korzysta z avatara, za pomocą metody `WasmUtils.GetOwnerContext()`, która docelowo ma zwracać `Self` na jego kliencie i `Other` u pozostałych graczy. Skrypt wysyła i odbiera wiadomości przez `WasmScripting.Networking`, choć w obecnym buildzie gry wiadomości te nie docierają między kopią avatara u gracza, który z niego korzysta, a kopiami u pozostałych. Z `CVR.CVRInput` skrypt zawsze odczytuje sygnały sterowania lokalnego gracza, natomiast zapis przez `CVRInput.Set*` odnosi skutek wyłącznie w maszynach wirtualnych świata.

## Ograniczenia skryptów avatarów [#what-avatar-scripts-cannot-do]

W zestawie powiązań dla avatarów brakuje `FileStorage`, `WorldPermissions`, `WorldSettings` i `World`, więc ich wywołania pozostają bez skutku i nie zgłaszają błędów. Niedostępne są również typy Unity zarezerwowane dla światów (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`). Linker propa zawiera jedno przeciążenie `Graphics.DrawMeshInstanced` oraz `RenderParams.lightProbeProxyVolume`. Oba powiązania sprawdzają dostęp, więc w avatarach ich wywołania zgłaszają wyjątek, tak jak wywołania składowych o nazwach z Unity 2022 (`Rigidbody.velocity`, `PhysicMaterial` i pozostałe), które działają teraz w propach.

Sprawdzanie zakresu uniemożliwia skryptowi avatara zmianę obiektów spoza jego hierarchii. Skrypt nie odbiera też zdarzenia `OnWorldPermissionsChanged`, ponieważ gra przekazuje je wyłącznie maszynom wirtualnym świata.

## Praca z ograniczeniami skryptów [#working-with-these-limits]

Metoda `WasmUtils.GetOwnerContext()` w obecnym buildzie gry zwraca dla avatara `None`, więc warunek `== Self` nigdy nie jest spełniony. Aby sprawdzić, czy lokalny gracz korzysta z avatara, porównaj `Avatar.GetCurrentAvatar().GetWearer()` z `LocalPlayer.PlayerObject` raz w metodzie `Start` i zachowaj wynik do ponownego użycia.

Zmiany widoczne dla graczy oraz synchronizację sieciową najlepiej obsłużyć w propie. Skrypt propa przymocowanego do avatara za pomocą komponentu `CVR Attachment` może wywoływać `SetActive` na obiektach podrzędnych propa i synchronizować stan między klientami. Do prostych przełączników wystarczy sekcja Advanced Settings avatara, bez skryptu.

Kod odpowiedzialny za wygląd działa u każdego klienta, ale operacje, które mają wykonać się raz, należą do klienta gracza korzystającego z avatara. Użyj opisanego wyżej sprawdzenia, aby tylko ten klient wykonywał kosztowne operacje lub zarządzał wspólnym stanem. Tę samą zasadę zastosuj do sterowania. Ponieważ `CVRInput` u pozostałych graczy odzwierciedla ich własne sterowanie, na te sygnały powinien reagować wyłącznie klient gracza korzystającego z avatara.

Połącz interfejs z metodami `public` oznaczonymi atrybutem `[ExternallyVisible]` za pomocą trwałych wywołań UnityEvent. Oznacz atrybutem `[WasmSerialized]` prywatne pola, których wartości pochodzą z panelu Inspector, na przykład stan przełącznika lub indeks akcesorium.

## Częste błędy [#common-mistakes]

Sprawdzanie zakresu blokuje zmiany stanu świata ze skryptu avatara. Z tego samego powodu sama referencja do komponentu Transform należącego do innej zawartości nie pozwala zmienić jego wartości. To, czy można je choćby odczytać, zależy od maski zakresu danego powiązania.

Skrypt avatara nie ma dostępu do API przechowywania danych, więc jego stan istnieje tylko tak długo, jak długo avatar pozostaje wczytany. Gra nie przekazuje mu również zdarzeń `OnApplicationQuit`, `OnGUI` ani `OnApplicationFocus`. Listę zdarzeń dostępnych dla skryptów avatara zawiera strona [Zdarzenia](/wasm/events/).

## Przykład przełączania akcesoriów [#included-in-this-book]

[Przełączanie akcesoriów avatara](/wasm/examples/avatar/accessory-toggle/) pokazuje dwa sposoby działające w obecnym buildzie gry. Pierwszy polega na skonfigurowaniu przełącznika w Advanced Settings bez skryptu, a drugi wykorzystuje prop mocowany do avatara. Skrypt propa synchronizuje stan u wszystkich graczy, u których prop jest wczytany.

## Powiązane strony [#related]

Model dostępu omawiają [Uprawnienia](/wasm/permissions/), przesyłanie wiadomości do innych klientów opisuje [Komunikacja sieciowa](/wasm/networking/), a zasady odczytu i zapisu sygnałów sterowania zawiera strona [CVR Input](/wasm/api/cvr-input/).
