---
title: "Logi gry"
description: "Gdzie ChilloutVR zapisuje log, jak otworzyć go z gry, czego w nim szukać i gdzie znaleźć log edytora Unity przy kompilacji za pomocą CCK."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "b2193578d8d3"
---

Jeśli gra blokuje awatar, świat się nie ładuje albo skrypt działa nie tak, jak powinien, przyczynę zwykle znajdziesz w logu gry. ChilloutVR zapisuje wszystko w standardowym logu gry Unity, `Player.log`. Osoba, która pomaga ci rozwiązać problem, najpewniej zacznie od prośby o ten plik.

## Gdzie znaleźć log

Gra zapisuje `Player.log` w folderze danych trwałych Unity. W ChilloutVR jest to folder `ChilloutVR\ChilloutVR` w `AppData\LocalLow`.

| System | Folder |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux z Protonem | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` w bibliotece Steam, w której masz zainstalowaną grę |

W Windows możesz wkleić `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` bezpośrednio w pasku adresu Eksploratora lub w oknie Uruchamianie (Win+R).

Przy każdym uruchomieniu gra tworzy nowy `Player.log`, a poprzedni zapisuje jako `Player-prev.log`. Skopiuj log przed ponownym uruchomieniem gry. Jeśli gra została już uruchomiona ponownie, log szukanej sesji znajdziesz w `Player-prev.log`. Po kolejnym uruchomieniu stracisz ten log.

## Jak otworzyć log z gry

Otwórz menu główne, przejdź do Settings, wybierz kategorię Support i naciśnij „Open Logs Folder”. W Windows otworzy się Eksplorator z zaznaczonym plikiem `Player.log`. Jeśli plik jeszcze nie istnieje, otworzy się sam folder. Pod Protonem przycisk uruchamia Eksplorator Wine, więc szybciej otworzysz folder, korzystając ze ścieżki z tabeli powyżej.

## Co znajdziesz w logu

Pierwsze wiersze zawierają wersję gry, nazwę gałęzi Steam, identyfikator uruchomionej kompilacji i ścieżki do danych odczytane przy starcie. Podaj je w zgłoszeniu, bo zachowanie gry często różni się między gałęzią publiczną a gałęziami wymagającymi ręcznego włączenia, takimi jak public-nightly.

Wiersze zapisane przez system logowania gry zawierają znacznik czasu i nazwę metody, która je zapisała, na przykład `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Wiersze pochodzące bezpośrednio z Unity nie mają znacznika czasu, a po nich często pojawia się kilka wierszy ze śladem stosu. Zacznij od błędów i wyjątków. Szybko je znajdziesz, wyszukując w pliku `Exception` lub `Error`.

Jeśli szukasz konkretnych informacji, skorzystaj z tych oznaczeń.

| Szukaj | Co znajdziesz |
| --- | --- |
| `[AssetFilter]` | Sprawdzanie zawartości podczas wczytywania. Początek filtrowania awatara, rekwizytu lub świata (`AF0000`), czas filtrowania (`AF0002`), komponenty, których nie udało się usunąć (`AF0004`), oraz próbę przywrócenia shaderów starszej zawartości (`AF0010`). |
| `[Lua]` | Komunikaty i błędy skryptów Lua. Po nich zobaczysz ścieżkę do obiektu, na którym znajduje się skrypt, oraz nazwę skryptu. |
| `threw` | Funkcja hosta WASM zgłosiła wyjątek wewnątrz skryptu. Więcej o tych wpisach przeczytasz na stronie [Błędy kompilacji i debugowanie](/wasm/errors-and-debugging/). |

Komunikaty z `Debug.Log`, `Debug.LogWarning` i `Debug.LogError` w skryptach WASM oraz z `print` w skryptach Lua trafiają do tego samego pliku. Wpisy z WASM nie mają własnego oznaczenia, więc zacznij komunikat od czegoś, co łatwo wyszukasz, na przykład `[Door]`.

## Udostępnianie logu

Log to zwykły plik tekstowy. Otworzysz go w dowolnym edytorze i możesz go od razu załączyć do zgłoszenia błędu lub prośby o pomoc. Przejrzyj go przed publicznym udostępnieniem, bo może zawierać twoją nazwę użytkownika, identyfikatory wczytanych światów i zawartości oraz ścieżki do twojego folderu użytkownika Windows.

## Log edytora Unity (kompilacja za pomocą CCK)

Błędy podczas kompilacji lub przesyłania zawartości za pomocą CCK znajdziesz w panelu Console w Unity oraz w logu edytora. `Player.log` nie obejmuje tych operacji.

| System | Log edytora |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

Tak jak w przypadku logu gry, Unity zapisuje poprzednią sesję w tym samym folderze, w pliku `Editor-prev.log`. W logu edytora znajdziesz też szczegóły awarii samego edytora, których panel Console nie zdążył wyświetlić.

## Powiązane strony

W poradniku [ChilloutVR na Linuksie](/linux/) znajdziesz rozwiązania typowych problemów z Protonem. Strona [Błędy kompilacji i debugowanie](/wasm/errors-and-debugging/) omawia błędy WASM od kompilacji po działanie skryptu w grze. [Dział Lua](/lua/) opisuje pisanie skryptów w Lua.
