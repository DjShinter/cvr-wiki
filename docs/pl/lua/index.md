---
title: "Skrypty Lua"
description: "ChilloutVR uruchamia skrypty Lua na awatarach, rekwizytach i w światach przez zmodyfikowany interpreter MoonSharp. Skrypt dodajesz za pomocą komponentu CVRLuaClientBehaviour."
tags: [lua, overview]
sourceHash: "9eb49572f3dd"
---

ChilloutVR uruchamia skrypty [Lua](https://lua.org/about.html) przez zmodyfikowany interpreter [MoonSharp](https://moonsharp.org). Skrypt dodajesz do awatara, rekwizytu lub świata za pomocą komponentu `CVRLuaClientBehaviour`. Uruchamia go każdy klient, który wczyta tę zawartość.

Skrypty działają tylko u graczy, którzy na Steam wybrali gałąź public-scripting lub public-nightly. Gałąź public-scripting podąża za wydaniem stabilnym. Domyślna gałąź public nie uruchamia skryptów Lua ani WASM.

## Co może robić skrypt

Skrypt odbiera zdarzenia w stylu Unity, takie jak `Start`, `Update` i kolizje, oraz zdarzenia gry CVR, na przykład dołączenie gracza, wczytanie awatara czy zmianę stanu połączenia z instancją. Ma też zestaw globalnych API (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`), trwały zapis lokalny przez `Storage` i opakowane typy Unity oraz CCK, które wczytujesz za pomocą `require(...)`. Dostęp do każdej składowej udostępnionej przez obiekt opakowujący określa model czterech wymiarów dostępu opisany na stronie [Kontekst i uprawnienia](/lua/api/context-and-permissions/).

Skrypty działają wyłącznie po stronie klienta. Każdy gracz uruchamia własną kopię skryptu, a obecna kompilacja gry nie ma modułu sieciowego dla Lua.

Nazwę zapisuj jako *Lua*. To portugalskie słowo oznaczające księżyc, więc nie jest skrótowcem.

## Od czego zacząć

| Strona | Czego się dowiesz |
| --- | --- |
| [Pierwsze kroki z Lua](/lua/getting-started/) | Jak skonfigurować VSCode do pracy z projektem CCK. |
| [Twój pierwszy skrypt](/lua/hello-world/) | Jak napisać skrypt "Hello, world!" i przesłać rekwizyt, który go uruchamia. |
| [Dokumentacja API](/lua/api/) | Jak działają elementy globalne, zdarzenia, powiązania i uprawnienia. |
| [Bezpieczeństwo skryptów](/lua/security/) | Jakie są możliwości i ograniczenia zabezpieczeń po stronie klienta. |
| [Pisanie skryptów z pomocą AI](/lua/ai-assisted-authoring/) | Jak dopilnować, żeby skrypty pisane przez modele językowe używały dostępnego API. |

## Przykłady i przepisy

W dziale [Przykłady](/lua/examples/) znajdziesz kompletne skrypty, od rzutowania promieni i trwałego zapisu danych po generowanie siatek podczas działania gry. Dział [Przepisy](/lua/recipes/) zawiera krótkie fragmenty kodu do typowych zadań. Zmiany w API między wersjami gry znajdziesz w [Historii zmian](/lua/changelog/).
