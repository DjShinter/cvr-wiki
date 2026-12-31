---
title: Przykłady
description: Sześć przykładów WASM o rosnącym stopniu złożoności, od zapisu do logu po stan sieciowy, oraz zestawy dla avatarów, propów i światów i porty UdonSharp.
tags: [wasm, examples]
sourceHash: "3527be6aa954"
---

Sześć kompletnych skryptów przedstawia najczęściej stosowane rozwiązania w CVR WASM, od prostego zapisu do logu po stan współdzielony przez wszystkich graczy w instancji. Oprócz nich dostępne są zestawy przykładów dla avatarów, propów i światów oraz [porty UdonSharp](/wasm/examples/ports/) dla twórców przechodzących z VRChat. Wszystkie przykłady przeznaczono dla CCK 4.0.3-Preview.2-WASM i sprawdzono względem buildu gry public-scripting 27800895.

## Korzystanie z przykładów [#how-to-use-an-example]

1. Zaimportuj CCK wraz z pakietem `CVR.CCK.Wasm` do projektu Unity.
2. Skopiuj skrypt przykładu do folderu `Assets/` projektu. Każdy skrypt jest również dostępny pod ścieżką `/assets/examples/` i można go pobrać z linku na jego stronie.
3. Dodaj komponent do obiektu GameObject wewnątrz świata, propa lub avatara zgodnie z opisaną na stronie konfiguracją sceny.
4. Uzupełnij pola w panelu Inspector (etykiety, przyciski, transformacje, tablice punktów kontrolnych) i przypisz przyciskom odpowiednie metody skryptu.
5. Zbuduj zawartość za pomocą CCK i przetestuj ją w grze zgodnie z sekcją dotyczącą testowania na stronie przykładu.

Przykłady nie wymagają komponentu `CCK Wasm Project Descriptor`. Podczas budowania CCK kompiluje wszystkie znalezione w zawartości komponenty `WasmBehaviour` do jednego modułu. Dodaj deskryptor do obiektu głównego zawartości tylko wtedy, gdy trzeba skompilować dodatkowe pliki skryptów, ustawić symbole preprocesora projektu lub włączyć Enable Debugging lub Enable Reflection.

## Przykłady [#the-examples]

Każdy kolejny przykład rozwija rozwiązania przedstawione w poprzednim, więc przy nauce pisania skryptów WASM warto zapoznawać się z nimi po kolei.

| # | Przykład | Typ zawartości | Omawiane zagadnienia |
| --- | --- | --- | --- |
| 01 | [Hello World](/wasm/examples/01-hello-world/) | świat, prop | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [Licznik kliknięć](/wasm/examples/02-click-counter/) | świat | Wywoływanie metod skryptu z przycisku interfejsu, `[ExternallyVisible]`, `TextMeshProUGUI` |
| 03 | [Animacja sterowana czasem](/wasm/examples/03-timed-animator/) | świat, prop | Animacja transformacji w `Update`, metody wywoływane z przycisków, modyfikowanie obiektów we własnej zawartości |
| 04 | [System wyścigów z okrążeniami](/wasm/examples/04-racing-system/) | świat | Dwa współpracujące skrypty, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, weryfikacja okrążeń, HUD |
| 05 | [Notatnik z zapisem do pliku](/wasm/examples/05-file-storage-notepad/) | świat | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField`, dalsze działanie po odmowie gracza |
| 06 | [Licznik sieciowy](/wasm/examples/06-networked-counter/) | świat | `Networking.SendMessage` i `OnReceiveMessage`, `BufferWriter` i `BufferReader`, wybór jednego gracza zarządzającego stanem według najniższego identyfikatora sieciowego i przekazywanie tej roli w `OnPlayerJoined` i `OnPlayerLeft` |

## Przykłady według kontekstu [#context-packs]

Krótsze skrypty pogrupowano według typu zawartości, w której działają: [avatary](/wasm/examples/avatar/), [propy](/wasm/examples/prop/) i [światy](/wasm/examples/world/).

## Porty UdonSharp [#udonsharp-ports]

Przy przenoszeniu projektu z VRChat przydaje się [katalog portów](/wasm/examples/ports/), który omawia pięć pakietów społeczności (AAChair, OpenFlight, HnFClimbing, PlayerPicker, UdonChat) oraz [sześć fragmentów kodu z dokumentacji VRChat](/wasm/examples/ports/snippets/) przeniesionych na CVR WASM. Opisano w nim, co udało się zachować i czego nie można było przenieść.

## Wymagania dotyczące budowania [#before-you-build]

Podczas pierwszego budowania na danym komputerze CCK pobiera narzędzia kompilacji do `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`, co zajmuje trochę czasu. Kolejne próby budowania korzystają z już pobranych narzędzi.

Dostępne wywołania zależą od typu zawartości, w której działa skrypt. Największy zakres mają skrypty światów. `FileStorage`, `WorldPermissions`, `WorldSettings`, `World`, tworzenie obiektów (`Instantiate`, `AddComponent`, `new GameObject()`, `new Material()`) oraz typy Unity, takie jak `Graphics`, `ComputeShader` i `Input`, są dostępne tylko w światach. W propie lub avatarze te wywołania nadal się kompilują, ale nie wykonują żadnych operacji i zwracają wartości domyślne, co może maskować błąd. W obecnym buildzie gry avatary podlegają znacznie większym ograniczeniom, opisanym na stronie [Przykłady dla avatarów](/wasm/examples/avatar/).

Modyfikować można tylko obiekty należące do tej samej zawartości co skrypt. Skrypt świata może zmieniać obiekty na scenie tego świata, a skrypt propa obiekty w hierarchii danego propa. Próba zmiany innego obiektu zgłasza wyjątek z informacją o przyczynie. Zasady opisano na stronie [Uprawnienia](/wasm/permissions/).

## Testowanie [#testing]

Polecenie Build & Test w narzędziu do budowania CCK buduje świat lub avatar i otwiera go w lokalnym kliencie ChilloutVR, w razie potrzeby uruchamiając grę. To najszybszy sposób sprawdzenia większości przykładów. Wyjątkiem są propy. W obecnym buildzie gry Build & Test ich nie przywołuje (ChilloutVR wyświetla komunikat "Loading local test prop", po którym nic się nie pojawia), więc prześlij prop i przywołaj go w grze. Przykłady sieciowe wymagają drugiego klienta w tej samej instancji (innego gracza lub drugiego konta), więc prześlij zawartość i dołącz do tej samej instancji z obu klientów. W przypadku propa drugi gracz musi być znajomym gracza, który go przywołał, lub mieć ustawiony filtr Scripts dla propów na Show, aby jego klient uruchomił skrypt. Komunikaty `Debug.Log` i wyjątki skryptów trafiają do logu gry, którego lokalizację opisano na stronie [Logi gry](/logs/).

## Powiązane strony [#related]

Strona [Tworzenie skryptów](/wasm/authoring/) opisuje proces tworzenia skryptów, [Zdarzenia](/wasm/events/) wymienia nazwy metod, które można zdefiniować w skrypcie, a [Przegląd API](/wasm/api/) wskazuje, gdzie udokumentowano typy używane w przykładach.
