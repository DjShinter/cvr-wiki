---
title: "Logi gry"
description: "Lokalizacja logu ChilloutVR, otwieranie go z menu gry i wyszukiwanie wpisów oraz log edytora Unity przy budowaniu zawartości w CCK."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "b2193578d8d3"
---

Gdy avatar wyświetla się jako zablokowany, świat się nie wczytuje albo skrypt działa nieprawidłowo, przyczynę zwykle można ustalić na podstawie logu gry. ChilloutVR zapisuje wszystkie komunikaty w standardowym logu aplikacji Unity, `Player.log`, dlatego osoba udzielająca pomocy w pierwszej kolejności poprosi o ten plik.

## Lokalizacja logu gry [#where-the-log-is]

Gra zapisuje `Player.log` w folderze danych trwałych Unity, którym dla ChilloutVR jest `ChilloutVR\ChilloutVR` w folderze `AppData\LocalLow`.

| System | Folder |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux z Protonem | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` w bibliotece Steam zawierającej grę |

W Windows ścieżkę `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` można wkleić bezpośrednio w pasku adresu Eksploratora plików lub w oknie Uruchamianie (Win+R).

Przy każdym uruchomieniu gra tworzy nowy `Player.log`, a poprzedniemu plikowi nadaje nazwę `Player-prev.log`. Skopiuj log przed ponownym uruchomieniem gry. Jeśli grę uruchomiono ponownie tylko raz, log szukanej sesji jest jeszcze w pliku `Player-prev.log`, ale przy drugim restarcie gra go zastąpi.

## Otwieranie logu z menu gry [#opening-it-from-the-game]

W menu głównym przejdź do sekcji Settings, wybierz kategorię Support i naciśnij przycisk Open Logs Folder. W Windows przycisk otwiera Eksplorator plików i zaznacza `Player.log`, jeśli plik już istnieje. Pod Protonem przycisk uruchamia Eksplorator Wine zamiast systemowego menedżera plików, więc szybciej można otworzyć folder bezpośrednio ze ścieżki podanej w tabeli.

## Zawartość logu [#what-is-in-it]

Na początku logu gra zapisuje swoją wersję, nazwę gałęzi Steam, identyfikator buildu i ścieżki do danych, z których korzysta przy uruchomieniu. Podaj te informacje w zgłoszeniu problemu, ponieważ gra często działa inaczej w gałęzi publicznej niż w gałęziach wymagających ręcznego włączenia, takich jak public-nightly.

Mechanizm logowania gry dodaje do każdego wpisu znacznik czasu i nazwę metody, która zapisała komunikat, jak w przykładzie `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.`. Wpisy generowane bezpośrednio przez Unity nie zawierają znacznika czasu, a często następuje po nich kilka wierszy ze śladem stosu. Najpierw sprawdź błędy i wyjątki, które najłatwiej znaleźć, wyszukując w pliku `Exception` lub `Error`.

W wyszukiwaniu konkretnych wpisów pomagają poniższe oznaczenia.

| Szukany tekst | Znaczenie wpisu |
| --- | --- |
| `[AssetFilter]` | Wpisy filtra zawartości rejestrują początek filtrowania wczytywanego avatara, propa lub świata (`AF0000`), czas filtrowania (`AF0002`), komponenty, których filtr nie zdołał usunąć (`AF0004`), oraz próbę przywrócenia shaderów starszej zawartości (`AF0010`). |
| `[Lua]` | Po komunikacie lub błędzie skryptu Lua pojawia się ścieżka do obiektu, na którym znajduje się skrypt, oraz nazwa skryptu. |
| `threw` | Funkcja hosta WASM zgłosiła wyjątek podczas działania skryptu. Takie wpisy omawia strona [Błędy kompilatora i debugowanie](/wasm/errors-and-debugging/). |

Do tego samego pliku trafiają komunikaty z `Debug.Log`, `Debug.LogWarning` i `Debug.LogError` wywoływanych w skryptach WASM oraz z `print` w skryptach Lua. Ponieważ wpisy ze skryptów WASM nie mają własnego oznaczenia, dodaj na początku komunikatu tekst, który łatwo potem wyszukać, na przykład `[Door]`.

## Udostępnianie logu [#sharing-a-log]

Log jest zwykłym plikiem tekstowym, więc można go otworzyć w dowolnym edytorze i bez konwersji załączyć do zgłoszenia błędu lub wpisu z prośbą o pomoc. Przed publicznym udostępnieniem przejrzyj log, ponieważ może zawierać nazwę użytkownika, identyfikatory wczytanych światów i innej zawartości oraz ścieżki do folderu użytkownika Windows.

## Log edytora Unity przy budowaniu zawartości w CCK [#the-unity-editor-log-cck-builds]

Problemy występujące podczas budowania lub przesyłania zawartości w CCK pojawiają się w oknie Console w Unity, a edytor zapisuje je również we własnym logu. Plik `Player.log` nie zawiera wpisów z tych operacji.

| System | Log edytora |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

Tak jak w przypadku logu gry, log poprzedniej sesji pozostaje w tym samym folderze pod nazwą `Editor-prev.log`. Log zawiera również szczegóły awarii edytora, których okno Console nie zdąży wyświetlić.

## Powiązane strony [#related]

Poradnik [ChilloutVR na Linuksie](/linux/) opisuje rozwiązania typowych problemów z Protonem. Strona [Błędy kompilatora i debugowanie](/wasm/errors-and-debugging/) omawia błędy WASM od etapu budowania po wykonanie skryptu w grze, a dział [Skrypty Lua](/lua/) jest poświęcony pisaniu skryptów w Lua.
