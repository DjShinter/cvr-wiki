---
title: "Elementy globalne"
description: "Wszystkie elementy globalne dostępne w skryptach Lua w ChilloutVR, od require i funkcji pomocniczych po flagi kontekstu, obiekty skryptu i API gry."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "58d2b02271f1"
---

Każdy skrypt zaczyna z tym samym zestawem elementów globalnych tylko do odczytu, które rejestruje `LuaScriptFactory.ForLuaBehaviour`. Masz do dyspozycji `require`, `cast`, `typeof` i `IsValid`, flagi kontekstu `Running*`, `IsWornByMe` i `IsSpawnedByMe`, własne obiekty skryptu `gameObject`, `transform`, `BoundObjects` i `Script`, a także `Storage` oraz sześć obiektów API. Po resztę sięgnij przez `require(...)`.

## Moduły

`require(moduleName)` zwraca obiekt modułu i rejestruje w interpreterze typy udostępniane przez jego obiekty opakowujące. Kolejne wywołanie zwraca ten sam obiekt.

| Nazwa modułu | Zawartość | Dokumentacja |
| --- | --- | --- |
| `System` | `System.ValueType` | [Katalog powiązań](./bindings#system) |
| `UnityEngine` | Podstawowe typy Unity, struktury matematyczne, fizyka, renderowanie, dźwięk i cząstki | [Powiązania UnityEngine](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` i powiązane typy | [Powiązania UnityEngine](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | Komponenty uGUI | [Powiązania UnityEngine](./bindings-unityengine#unityengineui) |
| `CVR` | `ControllerRay`, `CVRLayers`, `CVRContentType`, `CVRHand` | [Katalog powiązań](./bindings#cvr) |
| `CVR.CCK` | Komponenty CCK i ich typy wyliczeniowe | [Powiązania CCK i RCC](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [Katalog powiązań](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [Powiązania CCK i RCC](./bindings-cck#rcc-realistic-car-controller) |

Dla każdej innej nazwy funkcja zwraca `nil`. Dotyczy to także `CVR.Network`. Jeśli wpis w `BoundObjects` wymaga modułu, na przykład gdy powiążesz `AudioSource`, gra automatycznie wczyta ten moduł. Do składowych statycznych i konstruktorów modułu nadal potrzebujesz `require`.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Funkcje pomocnicze

| Funkcja | Opis |
| --- | --- |
| `IsValid(object) : bool` | Zwraca `false` dla `nil`, zniszczonych obiektów Unity i obiektów API, które straciły ważność, takich jak [Player](./player-api#player) po opuszczeniu instancji przez gracza. Dla obiektów Unity używa mechanizmu sprawdzania wartości null w Unity. |
| `typeof(object) : string` | Zwraca pełną nazwę typu .NET opakowanej wartości, na przykład `"UnityEngine.Transform"`. Dla zniszczonych obiektów Unity i nieprawidłowych obiektów API zwraca `nil`. |
| `cast(wrapper, typeName) : value` | Opakowuje wartość ponownie jako inny typ, na przykład `cast(component, "UnityEngine.Collider")`. W `typeName` podaj pełną nazwę typu. |
| `print(...)` | Zapisuje `print: <text>` w logu gry i w konsoli skryptu. |

## Flagi kontekstu

| Element globalny | Opis |
| --- | --- |
| `RunningOnClient` | Przyjmuje `true`, gdy skrypt działa na kliencie. Obecnie zawsze `true`. |
| `RunningOnServer` | Przyjmuje `true`, gdy skrypt działa na serwerze. Obecnie zawsze `false`. |
| `RunningInAvatar` | Skrypt działa na awatarze. |
| `RunningInProp` | Skrypt działa na rekwizycie. |
| `RunningInWorld` | Skrypt działa w świecie. |
| `IsWornByMe` | Na awatarze przyjmuje `true` u gracza, który go używa, i `false` u pozostałych. Poza awatarami przyjmuje `nil`. |
| `IsSpawnedByMe` | Na rekwizycie przyjmuje `true` u gracza, który go przywołał, i `false` u pozostałych. Poza rekwizytami przyjmuje `nil`. |

## Własne obiekty skryptu

| Element globalny | Opis |
| --- | --- |
| `gameObject` | Obiekt GameObject, do którego dodano `CVRLuaClientBehaviour` (zakres `SELF`). |
| `transform` | Transform tego obiektu GameObject. |
| `name` | Nazwa komponentu. |
| `Hash` | Skrót SHA-512 tekstu skryptu zakodowany w Base64. |
| `BoundObjects` | Tablica tylko do odczytu zawierająca obiekty z listy Bound Objects ustawionej na komponencie w edytorze. Kluczami są nadane przez ciebie nazwy. Szczegóły znajdziesz poniżej. |
| [`Script`](./lua-behaviour) | Działający komponent `CVRLuaClientBehaviour`. Na przykład `Script.Destroy("done")`. |
| [`Storage`](./storage) | Trwały zapis lokalny dla tej zawartości. |

### Bound Objects

Wpis może wskazywać obiekt GameObject, komponent albo inny obiekt Unity, na przykład materiał lub teksturę. Gra pomija wpisy z pustą nazwą i zgłasza ostrzeżenie. Wpis ma wartość `nil` w czterech przypadkach. Odwołanie jest puste, wskazuje obiekt spoza zawartości skryptu (na przykład spoza twojego awatara lub rekwizytu), wskazuje prefab, a skrypt działa poza światem (tylko skrypty świata mogą wiązać prefaby), albo dla tego typu brakuje powiązań Lua. W logu skryptu znajdziesz konkretną przyczynę.

## API gry

| Element globalny | Opis | Przykład |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | Gracze w instancji. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | Lokalny awatar i awatar, do którego należy skrypt. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | Bieżąca instancja. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | Rekwizyty w instancji. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | Bieżący świat. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | Gizma wyświetlane podczas działania gry. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## Biblioteka standardowa

Skrypty mają dostęp do podstawowych modułów MoonSharp. Są wśród nich funkcje podstawowe, stałe globalne, iteratory tablic, metatablice, `string`, `table`, `math`, `coroutine`, `bit32` i funkcje czasu z `os`. Środowisko nie wczytuje funkcji ładowania (`load`, `loadstring`, `dofile`), funkcji obsługi błędów (`pcall`, `xpcall`, `error`), `io`, pozostałych funkcji `os`, `debug` ani `json`. Pod nazwą standardowej funkcji `require` działa opisany wyżej mechanizm wczytywania modułów CVR.
