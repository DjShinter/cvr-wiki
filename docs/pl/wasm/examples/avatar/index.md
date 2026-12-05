---
title: Przykłady dla awatarów
description: "Co skrypt WASM na awatarze może zrobić w obecnej kompilacji gry, jakie ma ograniczenia i jak je obejść."
tags: [wasm, examples, avatar]
sourceHash: "86c3497fd889"
---

Skrypt awatara działa u każdego klienta, który wczyta awatar, w tym u gracza, który go używa. Moduły awatarów używają tego samego zestawu powiązań co rekwizyty, więc `FileStorage`, `WorldPermissions`, `WorldSettings` i `World` mają tu puste implementacje. W obecnej kompilacji gry główne obiekty awatarów nie dostają kontekstu skryptu, więc każde wywołanie, które sprawdza dostęp, zgłasza wyjątek. Przeczytaj następną sekcję, zanim dodasz skrypt do awatara.

## Stan w wersji 4.0.3-Preview.2-WASM

W obecnej kompilacji gry `CVRScriptContext` przypisuje kontekst tylko głównym obiektom z `CVRSpawnable` (rekwizyt) i `CVRWorld` (świat). Główny obiekt awatara (`CVRAvatar`) dostaje `None` zarówno jako kontekst obiektu, jak i kontekst właściciela. Każde powiązanie, które sprawdza dostęp, zgłasza więc `WasmAccessDeniedException`. Wartość `None` nie spełnia żadnego wymagania dotyczącego właściciela, nawet `Any`.

Dotyczy to wszystkich składowych Unity z wyjątkiem `Debug.Log*`, `Object.ToString` i `Object.GetHashCode`. Wyjątek zgłaszają więc między innymi `transform.position`, `Time.time` i `GetComponent`, a także wywołania CVR sprawdzające dostęp, takie jak `Player.GetUsername`, `LocalPlayer.Respawn` i `Avatar.SetCollisionExcludeLayers`. Obiekty wewnątrz awatara nie są traktowane jako część zakresu `Self`, więc próby zapisu, takie jak `GameObject.SetActive` na obiektach potomnych awatara, są odrzucane. `WasmUtils.GetOwnerContext()` zwraca `None` w miejsce `Self` lub `Other`.

Wywołania bez sprawdzania dostępu nadal działają. Należą do nich `Debug.Log`, `Networking.*`, `Avatar.GetCurrentAvatar()`, `Avatar.GetWearer()`, pozostałe metody odczytu w `Player`, `Avatar`, `AvatarPoint`, `Prop` i `Portal`, a także `LocalPlayer.PlayerObject`, metody odczytu w `LocalPlayer.CharacterController` i odczyt z `CVRInput`. Żadna ze stron porównania nie wymaga sprawdzania dostępu, więc możesz ustalić, kto korzysta z awatara, porównując `Avatar.GetCurrentAvatar().GetWearer()` z `LocalPlayer.PlayerObject`.

Wiadomości wysyłane przez `Networking` docierają tylko do kopii awatara o tym samym identyfikatorze sieciowym. Identyfikator sieciowy pochodzi z nazwy głównego obiektu. U gracza, który korzysta z awatara, jego obiekt gracza nazywa się `_PLAYERLOCAL`. Pozostali widzą ten obiekt pod identyfikatorem użytkownika tego gracza. W efekcie jego kopia awatara ma inny identyfikator niż pozostałe. Wiadomości od niego nie trafiają do pozostałych kopii, a wiadomości wysyłane do jego kopii nie docierają. Sposób użycia identyfikatora opisuje strona [Komunikacja sieciowa](/wasm/networking/#batching-and-flushing).

Na każdej stronie [dokumentacji typów](/wasm/api/types/) znajdziesz oznaczenia składowych działających na awatarach. Przetestuj skrypt awatara w obecnej wersji klienta, zanim zaczniesz na nim polegać. Dalsza część strony i przykłady opisują docelowy sposób pracy po dodaniu obsługi kontekstów awatarów.

## Do czego służą skrypty awatarów

Poniżej opisano docelowe działanie. W obecnej kompilacji gry wymienione tu wywołania operujące na hierarchii zgłaszają wyjątki, a `WasmUtils.GetOwnerContext()` zwraca `None` u każdego klienta.

Skrypt awatara odczytuje i zmienia dane w jego własnej hierarchii. Obejmuje ona `transform`, potomne obiekty typu `GameObject` i ich komponenty. Skrypt reaguje na zdarzenia cyklu życia Unity (`Awake`, `Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`) oraz na zdarzenia wyzwalaczy i kolizji na własnych colliderach. Może też obsługiwać zdarzenia gry, takie jak `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnInstanceOwnerChange` (wywoływane przy zmianie właściciela instancji, choć `Networking.GetInstanceOwner()` w obecnej kompilacji gry nie zwraca rzeczywistego gracza) i `OnInputReady`.

Skrypt odróżnia gracza korzystającego z awatara od pozostałych za pomocą `WasmUtils.GetOwnerContext()`. Docelowo metoda ma zwracać `Self` u gracza korzystającego z awatara i `Other` u pozostałych. Do wysyłania i odbierania wiadomości służy `WasmScripting.Networking`. W obecnej kompilacji gry wiadomości nie przechodzą między kopią awatara u gracza, który go używa, a kopiami u pozostałych. Do odczytu sygnałów sterowania służy `CVR.CVRInput`. Wartości zawsze pochodzą od lokalnego gracza, a zapis przez `CVRInput.Set*` działa tylko w maszynach wirtualnych świata.

## Czego skrypty awatarów nie mogą zrobić

`FileStorage`, `WorldPermissions`, `WorldSettings` i `World` nie mają powiązań dla awatarów, więc ich wywołania niczego nie robią i nie zgłaszają błędu. Niedostępne są też typy Unity przeznaczone tylko dla światów (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`).

Skrypt awatara nie może też zmieniać obiektów poza hierarchią własnego głównego obiektu, bo nie przechodzą sprawdzania zakresu. Nie odbiera zdarzenia `OnWorldPermissionsChanged`, które trafia tylko do maszyn wirtualnych świata.

## Jak pracować z tymi ograniczeniami

W obecnej kompilacji gry `WasmUtils.GetOwnerContext()` zwraca na awatarze `None`, więc warunek `== Self` nigdy nie jest spełniony. Żeby ustalić, czy lokalny gracz korzysta z tego awatara, porównaj `Avatar.GetCurrentAvatar().GetWearer()` z `LocalPlayer.PlayerObject` raz w `Start` i zachowaj wynik.

Widoczne zmiany i synchronizację przez sieć obsłuż w rekwizycie. Rekwizyt przymocowany do awatara przez `CVR Attachment` może wywoływać `SetActive` na własnych obiektach potomnych i synchronizować się między klientami. Do zwykłych przełączników wystarczy sekcja Advanced Settings awatara.

Skrypt zmienia wygląd u każdego klienta. Jeśli kosztowna operacja lub zmiana wspólnego stanu ma się wykonać tylko raz, użyj powyższego sprawdzenia i wykonaj ją tylko u gracza korzystającego z awatara. To samo dotyczy sterowania. `CVRInput` u innego gracza odczytuje jego własne sygnały sterowania, więc na te sygnały powinien reagować tylko klient gracza korzystającego z awatara.

Podepnij interfejs przez trwałe wywołania UnityEvent do metod `public` z atrybutem `[ExternallyVisible]`. Dodaj `[WasmSerialized]` do prywatnych pól, których wartości ustawiasz w panelu Inspector, na przykład do pola stanu przełącznika lub indeksu akcesorium.

## Częste błędy

Zmiana stanu świata ze skryptu awatara nie działa, bo sprawdzanie zakresu kończy się niepowodzeniem. Z tego samego powodu referencja do obiektu Transform z innej zawartości nie daje prawa do zapisu. Nawet odczyt zależy od maski zakresu danego powiązania.

Awatar nie ma API do trwałego zapisu. Stan istnieje tylko wtedy, gdy awatar jest wczytany. Zdarzenia `OnApplicationQuit`, `OnGUI` i `OnApplicationFocus` nie trafiają do skryptu awatara. Na stronie [Zdarzenia](/wasm/events/) znajdziesz listę zdarzeń, które możesz obsłużyć.

## Przykłady w tym zestawie

[Przełączanie akcesoriów](/wasm/examples/avatar/accessory-toggle/) pokazuje dwa sposoby działające w obecnej kompilacji gry. Możesz użyć przełącznika w Advanced Settings bez skryptu albo przymocować do awatara rekwizyt ze skryptem, który synchronizuje stan u wszystkich graczy.

## Powiązane strony

Model dostępu opisują [Uprawnienia](/wasm/permissions/). Wysyłanie wiadomości do innych klientów opisuje [Komunikacja sieciowa](/wasm/networking/), a zasady odczytu i zapisu sygnałów sterowania znajdziesz na stronie [CVR Input](/wasm/api/cvr-input/).
