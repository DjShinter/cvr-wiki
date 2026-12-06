---
title: Przykłady
description: Sześć przykładów WASM, od zapisu do logu po synchronizację stanu przez sieć, ułożonych tak, by każdy kolejny rozwijał poprzedni. Zestaw uzupełniają skrypty dla avatarów, propów i światów oraz porty UdonSharp.
tags: [wasm, examples]
sourceHash: "dd08f47778bc"
---

Sześć samodzielnych skryptów ilustruje typowe zastosowania WASM w ChilloutVR, od prostego zapisu do logu po synchronizację stanu przez sieć. Zestaw uzupełniają przykłady dla avatarów, propów i światów oraz [porty UdonSharp](/wasm/examples/ports/) dla twórców przechodzących z VRChat. Wszystkie przykłady przygotowano dla CCK 4.0.3-Preview.2-WASM.

## Uruchamianie przykładów [#how-to-use]

1. W projekcie Unity z pakietem `CVR.CCK.Wasm` dodaj komponent `CCKWasmProjectDescriptor` do obiektu głównego świata lub propa.
2. Skopiuj plik `.cs` wybranego przykładu do folderu `Assets/` projektu.
3. Dodaj komponent skryptu do obiektu GameObject należącego do tej zawartości albo umieść skrypt na liście `includedScripts` w deskryptorze.
4. Przypisz w panelu Inspector serializowane referencje do tekstu TMP, przycisków, komponentów Transform i tablicy punktów kontrolnych.
5. Zbuduj zawartość za pomocą CCK. W trakcie budowania CCK skompiluje wszystkie uwzględnione skrypty do jednego modułu, który gra powiąże z tą zawartością podczas działania.

## Przykłady [#the-examples]

Kolejne przykłady rozwijają poprzednie, dlatego przy nauce pisania skryptów WASM warto przechodzić przez nie w podanej kolejności.

| Nr | Przykład | Kontekst | Zagadnienia |
| --- | --- | --- | --- |
| 01 | [Skrypt „Witaj, świecie!”](/wasm/examples/01-hello-world/) | świat, prop | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [Licznik kliknięć](/wasm/examples/02-click-counter/) | świat | przepinanie wywołań w `Button.onClick`, `[ExternallyVisible]`, `TextMeshProUGUI` |
| 03 | [Animacja sterowana czasem](/wasm/examples/03-timed-animator/) | świat, prop | animacja transformacji w `Update`, metody sterowania podczas działania, zapis w zakresie `Self` |
| 04 | [System wyścigów z okrążeniami](/wasm/examples/04-racing-system/) | świat | konfiguracja kilku współpracujących skryptów, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, weryfikacja okrążeń, HUD |
| 05 | [Notatnik z zapisem do pliku](/wasm/examples/05-file-storage-notepad/) | świat | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField`, działanie z ograniczoną funkcjonalnością przy braku dostępu |
| 06 | [Licznik sieciowy](/wasm/examples/06-networked-counter/) | świat | `Networking.SendMessage` i `OnReceiveMessage`, `BufferWriter` i `BufferReader`, zarządzanie stanem przez gracza o najniższym identyfikatorze sieciowym, synchronizacja w `OnPlayerJoined` i przekazanie roli w `OnPlayerLeft` |

## Przykłady według kontekstu [#context-packs]

Krótsze skrypty pogrupowano według typu zawartości. Osobne zestawy obejmują [avatary](/wasm/examples/avatar/), [propy](/wasm/examples/prop/) i [światy](/wasm/examples/world/).

## Porty UdonSharp [#udonsharp-ports]

Przy przenoszeniu projektu z VRChat można skorzystać z [katalogu portów](/wasm/examples/ports/), który obejmuje pięć pakietów społeczności (AAChair, OpenFlight, HnFClimbing, PlayerPicker i UdonChat) oraz [sześć fragmentów kodu z dokumentacji VRChat](/wasm/examples/ports/snippets/). Do każdego przykładu przeniesionego na CVR WASM dołączono opis tego, co udało się zachować i co wymagało zmian.

## Wymagania dotyczące budowania [#before-you-build]

Przed budowaniem sprawdź, czy projekt zawiera zaimportowany pakiet `CVR.CCK.Wasm`. Przy pierwszym budowaniu CCK pobiera narzędzia kompilacji i zachowuje je w pamięci podręcznej pod ścieżką `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`, dzięki czemu następnym razem budowanie trwa krócej.

Avatary i propy korzystają ze wspólnego zestawu powiązań, natomiast odrębny zestaw dla światów obejmuje dodatkowo `FileStorage`, `WorldPermissions`, `WorldSettings`, `World` i typy Unity dostępne wyłącznie w światach (`Graphics`, `ComputeShader`, `Input` i inne). Gdy moduł propa lub avatara korzysta z API zarezerwowanego dla światów, wywołanie zastępuje pusta implementacja, która jedynie zwraca wartość domyślną. W obecnym buildzie gry obowiązuje też dodatkowe ograniczenie avatarów. Każda składowa sprawdzająca dostęp zgłasza wyjątek, więc większość wywołań Unity kończy się niepowodzeniem. Szczegóły omawia strona [Przykłady dla avatarów](/wasm/examples/avatar/).

Wszystkie przykłady stosują model opisany na stronie [Uprawnienia](/wasm/permissions/). Skrypt może zmieniać tylko obiekty należące do tej samej zawartości, a przy niektórych wywołaniach musi też mieć określony kontekst właściciela.

## Powiązane strony [#related]

Strona [Tworzenie skryptów](/wasm/authoring/) opisuje sposób pracy ze skryptami, [Zdarzenia](/wasm/events/) wymieniają nazwy metod wyszukiwanych podczas budowania, a [Przegląd API](/wasm/api/) wskazuje, gdzie udokumentowano typy użyte w przykładach.
