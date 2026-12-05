---
title: Przykłady
description: Sześć przykładów WASM o rosnącym stopniu trudności, od logowania po synchronizację stanu przez sieć. Do tego zestawy dla awatarów, rekwizytów i światów oraz porty UdonSharp.
tags: [wasm, examples]
sourceHash: "dd08f47778bc"
---

Znajdziesz tu sześć samodzielnych skryptów WASM do ChilloutVR, od prostego zapisu do logu po synchronizację stanu przez sieć. Są też zestawy przykładów dla awatarów, rekwizytów i światów oraz [porty UdonSharp](/wasm/examples/ports/) dla twórców, którzy przechodzą z VRChat. Wszystkie przykłady są przygotowane dla CCK 4.0.3-Preview.2-WASM.

## Jak używać przykładów

1. W projekcie Unity z pakietem `CVR.CCK.Wasm` dodaj `CCKWasmProjectDescriptor` do głównego obiektu zawartości (świata lub rekwizytu).
2. Skopiuj plik `.cs` przykładu do folderu `Assets/` w projekcie.
3. Dodaj komponent do obiektu GameObject w tej zawartości lub dopisz skrypt do listy `includedScripts` w deskryptorze.
4. W panelu Inspector ustaw serializowane referencje do tekstu TMP, przycisków, komponentów Transform i tablicy punktów kontrolnych.
5. Uruchom kompilację w CCK. Wszystkie uwzględnione skrypty trafią do jednego modułu dla tej zawartości, który gra powiąże z zawartością podczas działania.

## Przykłady

Każdy przykład rozwija poprzedni. Jeśli dopiero zaczynasz pisać skrypty WASM, przerób je po kolei.

| Nr | Przykład | Kontekst | Co pokazuje |
| --- | --- | --- | --- |
| 01 | [Hello World](/wasm/examples/01-hello-world/) | świat, rekwizyt | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [Licznik kliknięć](/wasm/examples/02-click-counter/) | świat | przepinanie `Button.onClick`, `[ExternallyVisible]`, `TextMeshProUGUI` |
| 03 | [Animacja sterowana czasem](/wasm/examples/03-timed-animator/) | świat, rekwizyt | animowanie transformacji przez `Update`, metody sterowania podczas działania, zapis w zakresie `Self` |
| 04 | [System wyścigów z okrążeniami](/wasm/examples/04-racing-system/) | świat | współpraca kilku skryptów, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, sprawdzanie okrążeń, HUD |
| 05 | [Notatnik z zapisem do pliku](/wasm/examples/05-file-storage-notepad/) | świat | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField`, działanie przy ograniczonym dostępie |
| 06 | [Licznik sieciowy](/wasm/examples/06-networked-counter/) | świat | `Networking.SendMessage` i `OnReceiveMessage`, `BufferWriter` i `BufferReader`, wybór gracza zarządzającego stanem według najniższego identyfikatora sieciowego, synchronizacja przy `OnPlayerJoined` i przekazanie roli przy `OnPlayerLeft` |

## Przykłady według kontekstu

Krótsze skrypty są pogrupowane według typu zawartości, w której działają: [awatar](/wasm/examples/avatar/), [rekwizyt](/wasm/examples/prop/) i [świat](/wasm/examples/world/).

## Porty UdonSharp

Jeśli przenosisz projekt z VRChat, w [spisie portów](/wasm/examples/ports/) znajdziesz pięć pakietów społeczności (AAChair, OpenFlight, HnFClimbing, PlayerPicker, UdonChat) oraz [sześć fragmentów kodu z dokumentacji VRChat](/wasm/examples/ports/snippets/) przeniesionych do CVR WASM. Przy każdym opisano, co udało się zachować i co trzeba było zmienić.

## Przed kompilacją

Upewnij się, że pakiet `CVR.CCK.Wasm` jest zaimportowany. Przy pierwszej kompilacji CCK pobiera narzędzia i zapisuje je w pamięci podręcznej pod `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`, dzięki czemu kolejne kompilacje są szybkie.

Awatary i rekwizyty korzystają z tego samego zestawu powiązań. Światy mają osobny zestaw, który obejmuje także `FileStorage`, `WorldPermissions`, `WorldSettings`, `World` i typy Unity dostępne tylko w światach (`Graphics`, `ComputeShader`, `Input` i inne). Gdy moduł rekwizytu lub awatara wywoła coś dostępnego tylko w świecie, uruchomi się pusta implementacja i zwróci wartość domyślną. W obecnej kompilacji gry w awatarach każda składowa, która sprawdza dostęp, zgłasza wyjątek. Dotyczy to większości wywołań Unity. Szczegóły znajdziesz na stronie [Przykłady dla awatarów](/wasm/examples/avatar/).

We wszystkich przykładach obowiązuje model opisany na stronie [Uprawnienia](/wasm/permissions/). Zapisywać możesz tylko w obiektach należących do twojej zawartości, a część wywołań wymaga też określonego kontekstu właściciela.

## Powiązane strony

Na stronie [Tworzenie skryptów](/wasm/authoring/) znajdziesz opis pracy ze skryptami, na stronie [Zdarzenia](/wasm/events/) listę nazw metod rozpoznawanych podczas kompilacji, a w [Przeglądzie API](/wasm/api/) dowiesz się, gdzie szukać typów użytych w przykładach.
