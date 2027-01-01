---
title: Przykłady dla avatarów
description: "Możliwości i ograniczenia skryptów WASM na avatarach w obecnym buildzie gry oraz rozwiązania zastępcze."
tags: [wasm, examples, avatar]
sourceHash: "3f54925fe0f7"
---

Skrypt avatara działa na każdym kliencie, który wczyta avatar i zezwoli na uruchomienie jego skryptów, także u innych graczy. Domyślnie filtr zawartości Scripts pozwala na uruchomienie skryptu tylko wtedy, gdy z avatara korzysta lokalny gracz lub jego znajomy, chyba że oglądający wymusi wyświetlenie avatara (patrz [Uruchamianie kodu na klientach](/wasm/runtime-lifecycle#who-runs-your-code)). W obecnym buildzie gry możliwości skryptów avatarów są bardzo ograniczone. Niemal każde wywołanie operujące na obiekcie Unity kończy się niepowodzeniem, nawet w przypadku obiektów podrzędnych samego avatara. Przed rozpoczęciem pracy nad skryptem avatara przeczytaj następną sekcję, ponieważ zwykle lepiej umieścić skrypt na propie mocowanym do avatara.

## Dostępne operacje na avatarze [#what-runs-on-an-avatar-today]

W obecnym buildzie gry (public-scripting 27823568) gra traktuje skrypt avatara jako skrypt bez właściciela, a każdy obiekt, nawet obiekty podrzędne avatara, jako zawartość należącą do kogoś innego. W rezultacie każde wywołanie odczytujące lub zmieniające obiekt Unity zgłasza wyjątek. Dotyczy to `transform.position`, `Time.time`, `GetComponent`, `GameObject.SetActive` i niemal wszystkich innych składowych Unity, a także wywołań CVR, takich jak `Player.GetUsername`, `Player.GetUserId`, `LocalPlayer.Respawn` oraz metod zapisu w `LocalPlayer.CharacterController`. Komunikat wyjątku zawiera nazwę składowej i przyczynę, na przykład `requires Any owner context, this script runs as None.` przy odczycie lub `requires Self scope, the target object is ExternalContent.` przy zapisie. Ten sam tekst pojawia się w logu gry.

Nadal działają następujące wywołania.

| Dostępne na avatarze | Uwagi |
| --- | --- |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` | Zapisują komunikaty w logu gry. |
| `Avatar.GetCurrentAvatar()`, `Avatar.GetWearer()` i pozostałe metody odczytu w `Player`, `Avatar`, `AvatarPoint`, `Prop` i `Portal` | Działają także `Player.GetAllPlayers`, `GetRemotePlayers` i `GetNetworkId`. Wyjątkiem są `GetUsername` i `GetUserId`. |
| `LocalPlayer.PlayerObject` i metody odczytu w `LocalPlayer.CharacterController` | Metody zapisu zgłaszają wyjątek. |
| Odczyt `CVRInput` | Zawsze dotyczy sterowania gracza na danym kliencie. |
| `Networking.SendMessage` i `Networking.OnReceiveMessage` | Działają z ograniczeniem opisanym poniżej. |
| `WasmUtils.GetObjectContext()` | Zwraca `Avatar`. Wartość jest ustalana w trakcie budowania skryptu przez CCK. |
| `WasmUtils.GetOwnerContext()` | Zwraca `None` na każdym kliencie, więc nie pozwala odróżnić gracza korzystającego z avatara od oglądającego. |

Aby rozpoznać gracza korzystającego z avatara, porównaj `Avatar.GetCurrentAvatar().GetWearer()` z `LocalPlayer.PlayerObject`. Oba wywołania działają na avatarze.

Komunikacja sieciowa ma ograniczony zasięg. Kopia avatara na kliencie gracza korzystającego z niego i kopie u pozostałych graczy nie rozpoznają się jako ten sam obiekt. Wiadomości wysyłane między nimi nie docierają w żadnym kierunku. Kopie u dwóch oglądających mogą się ze sobą komunikować. Strona [Komunikacja sieciowa](/wasm/networking/#batching-and-flushing) opisuje sposób dopasowywania kopii.

Każda strona [dokumentacji typów](/wasm/api/types/) wskazuje, które składowe działają na avatarach. Testuj skrypty avatarów również w samej grze.

## Docelowe możliwości skryptów avatarów [#what-avatar-scripts-are-meant-to-do]

Moduł CCK opisuje skrypty avatarów, które rozróżniają gracza korzystającego z avatara (`Self`) od oglądających (`Other`) i modyfikują obiekty w obrębie własnego avatara. Obecny build gry jeszcze nie udostępnia takiego kontekstu skryptom avatarów, dlatego funkcje widoczne dla graczy lub korzystające z sieci realizuj za pomocą propa, a skrypty avatarów ogranicz do wywołań z powyższej tabeli.

## Ograniczenia skryptów avatarów [#what-avatar-scripts-cannot-do]

`FileStorage`, `WorldPermissions`, `WorldSettings` i `World` są dostępne tylko w światach. Na avatarze wywołania kompilują się, ale nie wykonują żadnych operacji i zwracają wartości domyślne. `OnWorldPermissionsChanged` nigdy nie jest wywoływane w kopiach avatara u innych graczy. W obecnym buildzie gry kopia u gracza korzystającego z avatara otrzymuje decyzje o uprawnieniach świata, ale nadal nie może o nie prosić ani korzystać z `FileStorage` (patrz [Uprawnienia świata](/wasm/world-permissions/#props-and-avatars)). Tak samo zachowuje się tworzenie obiektów (`Instantiate`, `AddComponent`, `new GameObject()` i podobne operacje) oraz typy Unity dostępne tylko w światach, takie jak `Graphics`, `ComputeShader` i `Input`. Pozostałe wywołania operujące na obiektach Unity zgłaszają opisane wyżej wyjątki, dlatego ogranicz skrypty avatarów do wywołań z tabeli.

Nie ma API do przechowywania danych avatara, więc stan skryptu utrzymuje się tylko tak długo, jak długo avatar jest wczytany. Gra nigdy nie wywołuje na żadnym skrypcie metod `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause` ani `OnGUI` (strona [Zdarzenia](/wasm/events/) wymienia dostępne zdarzenia).

## Praca z ograniczeniami [#working-with-these-limits]

Do prostych przełączników wystarczy Advanced Settings avatara, które pozwala pokazywać i ukrywać obiekty. Gra synchronizuje ich stan u wszystkich oglądających.

Funkcje widoczne dla graczy lub korzystające z sieci najlepiej umieścić w propie mocowanym do avatara za pomocą `CVR Attachment`. W propie `SetActive` działa na jego własnych obiektach podrzędnych na każdym kliencie uruchamiającym skrypt, `WasmUtils.GetOwnerContext()` pozwala rozpoznać gracza, który przywołał obiekt, a wiadomości docierają do wszystkich kopii skryptu. Tak działa przykład [Przełącznik akcesoriów](/wasm/examples/avatar/accessory-toggle/).

Jeśli skrypt pozostaje na avatarze, działa na każdym kliencie, który na to zezwala. Operacje, które mają wykonać się tylko raz, uzależnij od opisanego powyżej sprawdzenia gracza korzystającego z avatara. Reaguj na `CVRInput` tylko na jego kliencie, ponieważ u oglądającego wartość ta opisuje sterowanie oglądającego.

## Testowanie [#test-it]

Prześlij avatar (lub użyj Build & Test w CCK, które wczytuje go tylko lokalnie), załóż go i otwórz log gry zgodnie z opisem na stronie [Logi gry](/logs/). Każde nieudane wywołanie pozostawia w logu wpis o wyjątku. Aby sprawdzić efekt u oglądających, dołącz do instancji z drugiego klienta, ponieważ skrypt działa na każdym z nich osobno. Klient znajomego pokazuje działanie kopii skryptu u oglądającego. Klient osoby spoza listy znajomych pokazuje efekt widoczny dla większości oglądających, czyli przy domyślnym filtrze Scripts całkowity brak kopii skryptu.

## Przykład w tej sekcji [#example-in-this-section]

[Przełącznik akcesoriów](/wasm/examples/avatar/accessory-toggle/) pokazuje, jak przełączać akcesoria w obecnym buildzie gry za pomocą przełącznika Advanced Settings bez skryptu lub propa mocowanego do avatara, którego skrypt synchronizuje stan u oglądających, którzy go uruchamiają.

## Powiązane strony [#related]

Strona [Uprawnienia](/wasm/permissions/) opisuje model dostępu, [Komunikacja sieciowa](/wasm/networking/) przesyłanie wiadomości między klientami, a [CVR Input](/wasm/api/cvr-input/) zasady odczytu i zapisu sterowania.
