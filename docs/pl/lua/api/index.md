---
title: "Dokumentacja API Lua"
description: "Spis dokumentacji API Lua w ChilloutVR. Elementy globalne, zdarzenia, API gry, przechowywanie danych, powiązania i model uprawnień."
tags: [lua, api]
sourceHash: "a82eeb5ff4b9"
---

Tutaj znajdziesz wszystko, z czego może korzystać skrypt Lua w ChilloutVR. Jeśli dopiero zaczynasz, zajrzyj najpierw do [elementów globalnych](./globals), żeby sprawdzić, co każdy skrypt dostaje bez `require`. Potem przejdź do [zdarzeń](./events), gdzie znajdziesz funkcje, które CVR wywołuje w twoim skrypcie. Jeśli wywołanie zgłasza wyjątek i nie wiesz dlaczego, zacznij od strony [Kontekst i uprawnienia](./context-and-permissions).

## Podstawy pisania skryptów

| Strona | Zawartość |
| --- | --- |
| [Elementy globalne](./globals) | Wstępnie zarejestrowane elementy globalne, moduły i funkcje pomocnicze. |
| [Zdarzenia](./events) | Funkcje obsługi zdarzeń Unity i CVR. |
| [Lua Behaviour](./lua-behaviour) | Globalny obiekt `Script` i wywoływanie funkcji innych skryptów. |
| [Kontekst i uprawnienia](./context-and-permissions) | Sprawdzanie dostępu w czterech wymiarach dla każdej składowej udostępnionej przez obiekt opakowujący. |

## API gry

| Strona | Zawartość |
| --- | --- |
| [PlayerAPI](./player-api) | Gracze, parametry podstawowe, sterowanie ruchem i kinematyką odwrotną (IK). |
| [AvatarAPI](./avatar-api) | Awatary, kości, parametry komponentu Animator i obrazy. |
| [InstancesAPI](./instances-api) | Bieżąca instancja. |
| [SpawnableAPI](./spawnable-api) | Rekwizyty. |
| [WorldAPI](./world-api) | Bieżący świat. |
| [DebugAPI](./debug-api) | Gizma wyświetlane podczas działania gry. |
| [Storage](./storage) | Trwały zapis lokalny. |

## Powiązania

| Strona | Zawartość |
| --- | --- |
| [Katalog powiązań](./bindings) | Działanie obiektów opakowujących, `_CVRSpecial`, `System`, `CVR`, `TextMeshPro` i funkcje pomocnicze do obsługi komponentów. |
| [Powiązania UnityEngine](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI` i `UnityEngine.UI`. |
| [Powiązania CCK i RCC](./bindings-cck) | `CVR.CCK` i `RCC`. |
