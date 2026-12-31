---
title: "Przykładowe skrypty Lua"
description: "Kompletne przykłady skryptów Lua dla ChilloutVR wraz z typem zawartości, konfiguracją i sposobem testowania."
tags: [lua, example]
sourceHash: "6b0aeca5daaf"
---

Każdy przykład zawiera kompletny skrypt dla komponentu `CVR Lua ClientBehaviour`, opis wymaganej konfiguracji i oczekiwanego wyniku testu. Przykłady są przeznaczone dla określonych typów zawartości, ponieważ możliwości skryptu zależą od tego, czy działa on w avatarze, propie czy świecie (przyczyny wyjaśnia strona [Kontekst i uprawnienia](/lua/api/context-and-permissions/)). Przed ponownym użyciem skryptu w innym miejscu sprawdź uwagi do przykładu.

| Przykład | Zawartość | Działanie |
|---------|---------|--------------|
| [Wirujący sześcian](/lua/examples/funny-cube/) | Prop | Obraca propa wokół losowo wybranej osi i przemieszcza go. |
| [Wyłączanie obiektu GameObject w instancji domowej](/lua/examples/instances-disable-go-in-home/) | Dowolna | Ukrywa obiekt podczas pobytu gracza w instancji domowej. |
| [Teleportacja z wody](/lua/examples/player-teleport-away-from-water/) | Świat | Teleportuje gracza po całkowitym zanurzeniu w wodzie. |
| [Wybicie gracza gestem kciuka w górę](/lua/examples/player-thumbs-up-launch/) | Świat | Wyrzuca gracza w górę po wykonaniu gestu kciuka w górę obiema dłońmi. |
| [Rzutowanie promienia z punktu widoku gracza](/lua/examples/viewpoint-raycast/) | Avatar | Rzutuje promień z punktu widoku gracza korzystającego z avatara. |
| [Zdjęcie profilowe gracza i obraz avatara](/lua/examples/player-profile-picture/) | Dowolna | Wyświetla zdjęcie profilowe gracza i obraz avatara na dwóch płaszczyznach. |
| [Trwały zapis lokalny](/lua/examples/persistence/) | Świat | Zapisuje i wczytuje ustawienia oraz postępy na komputerze gracza. |
| [Generowanie siatki podczas działania (falujący sześcian)](/lua/examples/runtime-mesh-gen/) | Świat | Tworzy i animuje siatkę za pomocą kodu. |
| [Wysyłanie własnych zdarzeń do skryptu](/lua/examples/sending-events-to-a-script/) | Dowolna | Wywołuje funkcję w innym skrypcie. |

Aby przetestować dowolny przykład, prześlij zawartość za pomocą CCK i wczytaj ją w grze w gałęzi public-scripting lub public-nightly. Komunikaty skryptu z `print` oraz błędy pojawiają się w konsoli Lua w menu głównym i w `Player.log`. Skrypt zatrzymany przez błąd pozostaje nieaktywny aż do ponownego przywołania propa, wczytania avatara lub dołączenia do świata.
