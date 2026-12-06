---
title: "Dokumentacja API Lua"
description: "Spis dokumentacji API Lua w ChilloutVR obejmujący elementy globalne, zdarzenia, API gry, przechowywanie danych, powiązania i model uprawnień."
tags: [lua, api]
sourceHash: "a82eeb5ff4b9"
---

Dokumentacja obejmuje wszystkie funkcje i interfejsy dostępne dla skryptów Lua w ChilloutVR. Na początek przeczytaj o [elementach globalnych](./globals), które każdy skrypt ma do dyspozycji bez `require`, a następnie o [zdarzeniach](./events), przy których gra wywołuje funkcje skryptu. Gdy przyczyna wyjątku nie jest jasna, zwykle wyjaśnia ją strona [Kontekst i uprawnienia](./context-and-permissions).

## Podstawy pisania skryptów [#script-basics]

| Strona | Zawartość |
| --- | --- |
| [Elementy globalne](./globals) | Elementy globalne rejestrowane automatycznie, moduły i funkcje pomocnicze. |
| [Zdarzenia](./events) | Funkcje obsługi zdarzeń Unity i CVR. |
| [Komponent skryptu Lua](./lua-behaviour) | Globalny obiekt `Script` i wywołania funkcji w innych skryptach. |
| [Kontekst i uprawnienia](./context-and-permissions) | Cztery wymiary sprawdzania dostępu do każdej składowej udostępnianej przez obiekt opakowujący. |

## API gry [#game-apis]

| Strona | Zawartość |
| --- | --- |
| [PlayerAPI](./player-api) | Gracze, parametry podstawowe, sterowanie ruchem i kinematyką odwrotną (IK). |
| [AvatarAPI](./avatar-api) | Avatary, kości, parametry komponentu Animator i obrazy avatarów. |
| [InstancesAPI](./instances-api) | Bieżąca instancja. |
| [SpawnableAPI](./spawnable-api) | Propy. |
| [WorldAPI](./world-api) | Bieżący świat. |
| [DebugAPI](./debug-api) | Gizma wyświetlane podczas działania gry. |
| [Storage](./storage) | Trwały zapis lokalny. |

## Powiązania [#bindings]

| Strona | Zawartość |
| --- | --- |
| [Katalog powiązań](./bindings) | Zasada działania obiektów opakowujących, `_CVRSpecial`, `System`, `CVR`, `TextMeshPro` oraz funkcje pomocnicze do pracy z komponentami. |
| [Powiązania UnityEngine](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI` i `UnityEngine.UI`. |
| [Powiązania CCK i RCC](./bindings-cck) | `CVR.CCK` i `RCC`. |
