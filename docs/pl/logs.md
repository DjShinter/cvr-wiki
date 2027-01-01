---
title: "Logi gry"
description: "Lokalizacja i zawartość pliku logu (Player.log) ChilloutVR, otwieranie go z menu gry oraz log edytora Unity przy budowaniu zawartości w CCK."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "95a54ed3536a"
---

Jeśli avatar wyświetla się jako zablokowany, świat nie chce się wczytać lub skrypt nie działa prawidłowo, przyczynę zwykle można znaleźć w logu gry. ChilloutVR zapisuje wszystkie komunikaty w standardowym logu aplikacji Unity, `Player.log`. To pierwszy plik, o który poprosi osoba udzielająca pomocy.

## Lokalizacja logu [#where-the-log-is]

Gra zapisuje `Player.log` w katalogu danych trwałych Unity. W przypadku ChilloutVR jest to folder `ChilloutVR\ChilloutVR` wewnątrz `AppData\LocalLow`.

| System | Folder |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux z Protonem | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` w bibliotece Steam, w której zainstalowano grę |

W Windows można wkleić `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` bezpośrednio do paska adresu Eksploratora plików lub okna Uruchamianie (Win+R).

Przy każdym uruchomieniu powstaje nowy `Player.log`, a gra zmienia nazwę poprzedniego pliku na `Player-prev.log`. Skopiuj log przed restartem gry. Po jednym restarcie log danej sesji jest jeszcze dostępny w pliku `Player-prev.log`, ale po drugim już go nie ma.

## Otwieranie logu z menu gry [#opening-it-from-the-game]

Otwórz menu główne, przejdź do Settings, wybierz kategorię Support i naciśnij „Open Logs Folder”. W Windows otworzy się Eksplorator plików z zaznaczonym plikiem `Player.log` (lub sam folder, jeśli plik jeszcze nie istnieje). Pod Protonem przycisk uruchamia Eksplorator Wine zamiast menedżera plików środowiska graficznego, więc szybciej można dostać się do katalogu za pomocą ścieżki z powyższej tabeli.

## Zawartość logu [#what-is-in-it]

Pierwsze wiersze zawierają wersję gry, gałąź Steam i identyfikator uruchomionego buildu oraz ścieżki do danych używane przy uruchomieniu. Uwzględnij te informacje w zgłoszeniu problemu, ponieważ zachowanie gry w gałęzi publicznej często różni się od zachowania w gałęziach wymagających ręcznego włączenia, takich jak public-nightly.

Wpisy generowane przez mechanizm logowania gry zawierają znacznik czasu i nazwę metody, która je zapisała, na przykład `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Wpisy pochodzące bezpośrednio z Unity nie mają znacznika czasu, a często towarzyszy im kilkulinijkowy ślad stosu. W pierwszej kolejności warto sprawdzić błędy i wyjątki. Wyszukaj w pliku `Exception` lub `Error`, aby szybko je odnaleźć.

Poniższe oznaczenia ułatwiają wyszukiwanie określonych komunikatów.

| Szukany tekst | Znaczenie wpisu |
| --- | --- |
| `[AssetFilter]` | Sprawdzanie zawartości podczas wczytywania, w tym początek filtrowania avatara, propa lub świata (`AF0000`), czas trwania filtrowania (`AF0002`) i komponenty, których gra nie zdołała usunąć (`AF0004`). |
| `[Lua]` | Komunikaty i błędy skryptów Lua wraz ze ścieżką do obiektu zawierającego skrypt oraz nazwą skryptu. |
| `threw` | Funkcja hosta WASM zgłosiła wyjątek w trakcie wykonywania skryptu. Wpisy te opisuje strona [Błędy kompilatora i debugowanie](/wasm/errors-and-debugging/). |

Komunikaty z `Debug.Log`, `Debug.LogWarning` i `Debug.LogError` w skryptach WASM oraz z `print` w skryptach Lua trafiają do jednego pliku. Komunikaty WASM nie mają osobnego oznaczenia, dlatego warto rozpoczynać je od łatwo wyszukiwalnego tekstu, np. `[Door]`.

## Udostępnianie logu [#sharing-a-log]

Log ma format zwykłego tekstu, można więc otworzyć go w dowolnym edytorze i bezpośrednio załączyć do zgłoszenia błędu lub prośby o pomoc. Przejrzyj go przed publicznym udostępnieniem, ponieważ może zawierać nazwę użytkownika, identyfikatory wczytanych światów i zawartości oraz ścieżki do katalogu użytkownika Windows.

## Log edytora Unity (budowanie w CCK) [#the-unity-editor-log-cck-builds]

Problemy podczas budowania lub przesyłania zawartości za pomocą CCK nie trafiają do `Player.log`. Unity wyświetla je w oknie Console i zapisuje również w logu edytora.

| System | Log edytora |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

Podobnie jak w przypadku logu gry, Unity zachowuje log poprzedniej sesji w tym samym katalogu jako `Editor-prev.log`. W logu edytora znajdują się także szczegóły awarii, których okno Console nie zdąży wyświetlić.

## Powiązane strony [#related]

W przypadku Linuksa rozwiązania typowych problemów z Protonem zawiera strona [ChilloutVR na Linuksie](/linux/). Problemy ze skryptami WASM, od budowania po wykonanie w grze, omawia strona [Błędy kompilatora i debugowanie](/wasm/errors-and-debugging/), a pisaniu skryptów w Lua poświęcony jest [dział Lua](/lua/).
