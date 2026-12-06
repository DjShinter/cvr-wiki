---
title: "Skrypty Lua"
description: "ChilloutVR uruchamia skrypty Lua przypisane do avatarów, propów i światów za pomocą komponentu CVRLuaClientBehaviour, korzystając ze zmodyfikowanego interpretera MoonSharp."
tags: [lua, overview]
sourceHash: "9eb49572f3dd"
---

ChilloutVR wykonuje kod [Lua](https://lua.org/about.html) za pomocą zmodyfikowanego interpretera [MoonSharp](https://moonsharp.org). Skrypt przypisany do avatara, propa lub świata za pomocą komponentu `CVRLuaClientBehaviour` uruchamia się na każdym kliencie, który wczyta tę zawartość.

Skrypty działają wyłącznie w dwóch gałęziach Steam wymagających ręcznego włączenia. Gałąź public-scripting jest aktualizowana zgodnie z wydaniem stabilnym, a drugą obsługiwaną gałęzią jest public-nightly. Domyślna gałąź public nie uruchamia skryptów Lua ani WASM.

## Możliwości skryptów [#what-a-script-can-do]

Skrypt odbiera zdarzenia znane z Unity (`Start`, `Update`, kolizje i inne), a także zdarzenia gry CVR, takie jak dołączenie gracza, wczytanie avatara czy zmiana stanu połączenia z instancją. Skrypt ma do dyspozycji globalne interfejsy API (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) oraz trwały zapis lokalny przez `Storage`, a za pomocą `require(...)` może wczytać typy Unity i CCK udostępniane przez obiekty opakowujące. Dostęp do każdej udostępnionej w ten sposób składowej podlega modelowi uprawnień opartemu na czterech wymiarach dostępu, który opisuje strona [Kontekst i uprawnienia](/lua/api/context-and-permissions/).

Skrypty działają wyłącznie po stronie klienta, więc u każdego gracza uruchamia się osobna kopia skryptu. W bieżącym buildzie gry brakuje modułu komunikacji sieciowej dla Lua.

Nazwa *Lua* pochodzi od portugalskiego słowa oznaczającego księżyc i nie jest skrótowcem.

## Pierwsze kroki [#start-here]

| Strona | Zawartość |
| --- | --- |
| [Pierwsze kroki z Lua](/lua/getting-started/) | Konfiguracja VSCode do pracy z projektem CCK. |
| [Pierwszy skrypt Lua](/lua/hello-world/) | Pisanie skryptu „Hello, world!” i przesyłanie propa, który go uruchamia. |
| [Dokumentacja API](/lua/api/) | Elementy globalne, zdarzenia, powiązania i uprawnienia. |
| [Bezpieczeństwo skryptów](/lua/security/) | Możliwości i ograniczenia zabezpieczeń w skryptach działających po stronie klienta. |
| [Pisanie skryptów z pomocą AI](/lua/ai-assisted-authoring/) | Dostosowanie skryptów pisanych przez modele językowe do dostępnego API. |

## Przykłady i przepisy [#examples-and-recipes]

[Przykłady](/lua/examples/) zawierają kompletne skrypty, od rzutowania promieni i trwałego zapisu danych po generowanie siatek podczas działania gry, a [Przepisy](/lua/recipes/) przedstawiają krótkie fragmenty kodu do typowych zadań. Zmiany API w kolejnych wersjach gry opisuje [Dziennik zmian](/lua/changelog/).
