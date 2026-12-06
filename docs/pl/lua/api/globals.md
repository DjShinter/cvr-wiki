---
title: "Elementy globalne"
description: "Pełny wykaz elementów globalnych rejestrowanych dla skryptów Lua w ChilloutVR, w tym require, funkcje pomocnicze, flagi kontekstu, obiekty skryptu i API gry."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "58d2b02271f1"
---

Przy uruchamianiu każdego skryptu `LuaScriptFactory.ForLuaBehaviour` rejestruje ten sam zestaw elementów globalnych dostępnych tylko do odczytu. Należą do niego funkcje `require`, `cast`, `typeof` i `IsValid`, flagi kontekstu `Running*`, flagi właściciela `IsWornByMe` i `IsSpawnedByMe`, obiekty skryptu `gameObject`, `transform`, `BoundObjects` i `Script`, a także `Storage` i sześć obiektów API. Pozostałe elementy udostępnia `require(...)`.

## Moduły [#modules]

`require(moduleName)` rejestruje w interpreterze typy udostępniane przez warstwę opakowującą modułu i zwraca jego obiekt. Ponowne wywołanie dla tej samej nazwy zwraca ten sam obiekt.

| Nazwa modułu | Zawartość | Dokumentacja |
| --- | --- | --- |
| `System` | `System.ValueType` | [Katalog powiązań](./bindings#system) |
| `UnityEngine` | Podstawowe typy Unity, struktury matematyczne oraz obsługa fizyki, renderowania, dźwięku i cząstek | [Powiązania UnityEngine](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` i typy z nimi związane | [Powiązania UnityEngine](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | Komponenty uGUI | [Powiązania UnityEngine](./bindings-unityengine#unityengineui) |
| `CVR` | `ControllerRay`, `CVRLayers`, `CVRContentType`, `CVRHand` | [Katalog powiązań](./bindings#cvr) |
| `CVR.CCK` | Komponenty CCK i ich typy wyliczeniowe | [Powiązania CCK i RCC](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [Katalog powiązań](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [Powiązania CCK i RCC](./bindings-cck#rcc-realistic-car-controller) |

Funkcja zwraca `nil` dla wszystkich nazw spoza tabeli, w tym `CVR.Network`.

Jeżeli obiekt wskazany we wpisie `BoundObjects` wymaga modułu, jak w przypadku powiązanego komponentu `AudioSource`, gra wczytuje moduł automatycznie. Dostęp do jego składowych statycznych i konstruktorów nadal wymaga wywołania `require`.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Funkcje pomocnicze [#helper-functions]

| Funkcja | Opis |
| --- | --- |
| `IsValid(object) : bool` | Zwraca `false` dla `nil`, zniszczonego obiektu Unity lub obiektu API, który stracił ważność, np. obiektu [Player](./player-api#player) gracza, który opuścił instancję. Przy sprawdzaniu obiektów Unity korzysta z mechanizmu porównania z null dostępnego w Unity. |
| `typeof(object) : string` | Podaje pełną nazwę typu .NET opakowanej wartości, np. `"UnityEngine.Transform"`. Gdy obiekt Unity został zniszczony lub obiekt API stracił ważność, wynikiem jest `nil`. |
| `cast(wrapper, typeName) : value` | Opakowuje tę samą wartość jako wartość innego typu, jak w wywołaniu `cast(component, "UnityEngine.Collider")`. Argument `typeName` przyjmuje pełną nazwę typu. |
| `print(...)` | Wypisuje `print: <text>` w logu gry i konsoli skryptów. |

## Flagi kontekstu [#context-flags]

| Element globalny | Opis |
| --- | --- |
| `RunningOnClient` | Ma wartość `true`, gdy skrypt działa po stronie klienta. Obecnie jest to zawsze `true`. |
| `RunningOnServer` | Ma wartość `true`, gdy skrypt działa po stronie serwera, więc obecnie jest to zawsze `false`. |
| `RunningInAvatar` | Informacja o tym, czy skrypt działa na avatarze. |
| `RunningInProp` | Informacja o tym, czy skrypt działa na propie. |
| `RunningInWorld` | Informacja o tym, czy skrypt działa w świecie. |
| `IsWornByMe` | Na avatarze ma wartość `true` u gracza, który z niego korzysta, i `false` u pozostałych graczy. Poza avatarami ma wartość `nil`. |
| `IsSpawnedByMe` | Na propie ma wartość `true` u gracza, który go przywołał, i `false` u pozostałych graczy. Poza propami ma wartość `nil`. |

## Obiekty skryptu [#the-scripts-own-objects]

| Element globalny | Opis |
| --- | --- |
| `gameObject` | Obiekt GameObject z komponentem `CVRLuaClientBehaviour` (zakres `SELF`). |
| `transform` | Komponent Transform tego obiektu GameObject. |
| `name` | Nazwa komponentu skryptu. |
| `Hash` | Skrót SHA-512 obliczony z tekstu skryptu i zapisany w formacie Base64. |
| `BoundObjects` | Tablica tylko do odczytu z obiektami przypisanymi do komponentu na liście Bound Objects w edytorze. Kluczem każdego wpisu jest nazwa nadana w edytorze. Szczegóły opisano poniżej. |
| [`Script`](./lua-behaviour) | Działający komponent `CVRLuaClientBehaviour`, na którym można wywołać np. `Script.Destroy("done")`. |
| [`Storage`](./storage) | Trwały zapis lokalny dla zawartości, do której należy skrypt. |

### Bound Objects [#bound-objects]

Wpis może wskazywać obiekt GameObject, komponent lub inny obiekt Unity, np. materiał albo teksturę. Jeśli nazwa wpisu jest pusta, gra zgłasza ostrzeżenie i pomija wpis.

Wpis ma wartość `nil`, gdy odwołanie jest puste, prowadzi do obiektu spoza zawartości, do której należy skrypt (np. spoza hierarchii jego avatara lub propa), albo wskazuje obiekt typu, dla którego brakuje powiązań Lua. Tę samą wartość ma wpis wskazujący prefab w skrypcie działającym poza światem, ponieważ prefaby można wiązać wyłącznie w skryptach świata. Log skryptu wskazuje, który z tych czterech przypadków wystąpił.

## API gry [#game-apis]

| Element globalny | Opis | Przykład |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | Gracze w instancji. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | Lokalny avatar i avatar, do którego należy skrypt. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | Bieżąca instancja. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | Propy w instancji. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | Bieżący świat. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | Gizma wyświetlane podczas działania gry. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## Biblioteka standardowa [#standard-library]

Podstawowy zestaw modułów MoonSharp udostępnia skryptom funkcje ogólne, stałe globalne, iteratory tablic, metatablice, `string`, `table`, `math`, `coroutine`, `bit32` oraz funkcje związane z czasem z modułu `os`. Środowisko pomija funkcje wczytujące kod (`load`, `loadstring`, `dofile`), funkcje obsługi błędów (`pcall`, `xpcall`, `error`), `io`, pozostałe funkcje `os`, `debug` i `json`. Standardową funkcję `require` zastępuje opisany wyżej mechanizm wczytywania modułów CVR.
