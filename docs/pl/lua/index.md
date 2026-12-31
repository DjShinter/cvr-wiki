---
title: "Skrypty Lua"
description: "ChilloutVR uruchamia skrypty Lua na avatarach, propach i w światach za pomocą zmodyfikowanego interpretera MoonSharp i komponentu CVR Lua ClientBehaviour."
tags: [lua, overview]
sourceHash: "3cf935876c5e"
---

ChilloutVR uruchamia skrypty [Lua](https://lua.org/about.html) za pomocą zmodyfikowanego interpretera [MoonSharp](https://www.moonsharp.org/). Wystarczy napisać plik `.lua`, przypisać go do avatara, propa lub świata za pomocą komponentu `CVR Lua ClientBehaviour` i przesłać zawartość przez CCK. Lua sprawdza się przy prostych zachowaniach reagujących na graczy i zdarzenia, na przykład w drzwiach otwieranych dla właściciela, propie podążającym za graczem lub świecie zapamiętującym ustawienie.

## Miejsce wykonywania skryptów [#where-scripts-run]

Skrypty działają tylko u graczy korzystających z gałęzi Steam wymagających ręcznego włączenia: public-scripting, aktualizowanej zgodnie z wydaniem stabilnym, oraz public-nightly. Domyślna gałąź public usuwa komponenty Lua z całej zawartości, dlatego zawartość powinna działać również bez skryptu.

Każdy gracz uruchamia własną kopię skryptu na swoim komputerze. W bieżącym buildzie gry brakuje komunikacji sieciowej dla Lua, więc kopie skryptu na różnych komputerach nie mogą się ze sobą komunikować. To, u których graczy skrypt działa, zależy od typu zawartości.

| Zawartość | Kto uruchamia skrypt |
| --- | --- |
| Avatar | Domyślnie tylko gracz korzystający z avatara. Wyłącz „Run only for Avatar's Wearer” w komponencie, aby uruchamiać skrypt na każdym kliencie, który wczyta avatar. |
| Prop | Domyślnie tylko gracz, który przywołał prop. Wyłącz „Run only for Prop's Spawner”, aby uruchamiać skrypt na każdym kliencie, który wczyta prop. |
| Świat | Każdy gracz w świecie. |

Gracze mogą też blokować skrypty avatarów i propów za pomocą filtra Scripts w ustawieniach filtrów zawartości. Domyślnie zezwala on na skrypty tylko w avatarach używanych i propach przywołanych przez znajomych. Własna zawartość podlega tym samym regułom co zawartość znajomych. W ten sposób nie można blokować skryptów światów. Szczegóły opisuje strona [Kontekst i uprawnienia](/lua/api/context-and-permissions/).

## Możliwości skryptów [#what-a-script-can-do]

Skrypt definiuje funkcje wywoływane przez grę w odpowiedzi na zdarzenia Unity, takie jak `Start`, `Update` i kolizje, oraz zdarzenia gry, takie jak dołączenie gracza, wczytanie avatara czy zmiana stanu połączenia z instancją. W tych funkcjach może korzystać z globalnych interfejsów API gry (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`), trwałego zapisu lokalnego przez `Storage` oraz typów Unity i CCK wczytywanych za pomocą `require(...)`.

Skrypt może odczytać niemal wszystko na scenie. Może jednak ustawiać właściwości wyłącznie na obiektach w zawartości, do której należy. Większość metod wprowadzających zmiany podlega temu samemu ograniczeniu, ale niektóre działają również w zawartości zewnętrznej, na przykład `AudioSource.Play`, `Rigidbody.AddForce`, zmiany materiałów przez `renderer.material` i wywołania funkcji innego skryptu. Niektóre wywołania działają tylko u właściciela zawartości lub w jednym typie zawartości. Niedozwolone wywołanie powoduje błąd i zatrzymuje skrypt. Gra nie pokazuje graczom powiadomienia o błędzie, ale można go odczytać w logu gry lub konsoli Lua w menu głównym.

Skrypty nie mogą przechwytywać błędów, ponieważ funkcje `pcall` i `xpcall` są niedostępne. Sprawdzaj więc wartości (na przykład za pomocą `IsValid`) przed ich użyciem. Zatrzymany skrypt pozostaje w tym stanie do ponownego wczytania zawartości. Interpreter jest zgodny z Lua 5.2, dlatego zamiast operatorów bitowych z Lua 5.3 należy korzystać z biblioteki `bit32`. Dostępne elementy biblioteki standardowej opisuje strona [Elementy globalne](/lua/api/globals#standard-library).

Nazwę zapisuje się jako *Lua*, od portugalskiego słowa oznaczającego księżyc. Nie jest to skrótowiec.

## Pierwsze kroki [#start-here]

| Strona | Zawartość |
| --- | --- |
| [Pierwsze kroki z Lua](/lua/getting-started/) | Konfiguracja VSCode do pracy z projektem CCK. |
| [Pierwszy skrypt Lua](/lua/hello-world/) | Pisanie skryptu „Hello, world!”, przesyłanie i testowanie propa. |
| [Dokumentacja API](/lua/api/) | Elementy globalne, zdarzenia, interfejsy API gry, powiązania i uprawnienia. |
| [Bezpieczeństwo skryptów](/lua/security/) | Możliwości i ograniczenia zabezpieczeń w skryptach działających po stronie klienta. |
| [Pisanie skryptów z pomocą AI](/lua/ai-assisted-authoring/) | Dostosowanie skryptów pisanych przez modele językowe do dostępnego API. |

## Przykłady i przepisy [#examples-and-recipes]

[Przykłady](/lua/examples/) zawierają kompletne skrypty wraz z opisem konfiguracji, od rzutowania promieni i trwałego zapisu danych po generowanie siatek podczas działania gry. [Przepisy](/lua/recipes/) przedstawiają krótkie fragmenty kodu do typowych zadań. Zmiany API w kolejnych wersjach gry opisuje [Dziennik zmian](/lua/changelog/).
