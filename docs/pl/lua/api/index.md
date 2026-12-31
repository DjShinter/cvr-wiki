---
title: "Dokumentacja API Lua"
description: "Spis dokumentacji API Lua w ChilloutVR, obejmujący elementy globalne, zdarzenia, API gry, przechowywanie danych, powiązania i model uprawnień."
tags: [lua, api]
sourceHash: "528b7858f4f3"
---

Dokumentacja obejmuje wszystkie funkcje i składowe dostępne dla skryptów Lua w ChilloutVR. Na początek przeczytaj stronę [Elementy globalne](./globals), która opisuje to, co skrypt otrzymuje bez użycia `require`, a następnie stronę [Zdarzenia](./events) poświęconą funkcjom wywoływanym przez grę. Gdy wywołanie zgłasza błąd i skrypt przestaje działać, przyczynę zwykle można ustalić na podstawie strony [Kontekst i uprawnienia](./context-and-permissions).

## Podstawy pisania skryptów [#script-basics]

| Strona | Zawartość |
| --- | --- |
| [Elementy globalne](./globals) | Początkowy zestaw elementów globalnych skryptu, lista Bound Objects, moduły i biblioteka standardowa. |
| [Zdarzenia](./events) | Funkcje obsługi zdarzeń Unity i gry, kolejność uruchamiania, limity czasu i błędy. |
| [Komponent skryptu Lua](./lua-behaviour) | Element globalny `Script` i wywoływanie funkcji innych skryptów. |
| [Kontekst i uprawnienia](./context-and-permissions) | Gracze, u których działa skrypt, zakres dozwolonych zmian, wywołania dostępne tylko dla właściciela i błędy dostępu. |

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
| [Katalog powiązań](./bindings) | Zachowanie typów Unity w Lua, obiekty API gry, wyszukiwanie komponentów oraz moduły `System`, `CVR` i `TextMeshPro`. |
| [Powiązania UnityEngine](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI` i `UnityEngine.UI`. |
| [Powiązania CCK i RCC](./bindings-cck) | `CVR.CCK` i `RCC`. |
