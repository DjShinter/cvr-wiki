---
title: "Elementy globalne"
description: "Początkowy zestaw elementów globalnych skryptu Lua w ChilloutVR, w tym require, funkcje pomocnicze, flagi kontekstu, obiekty skryptu, lista Bound Objects, API gry i biblioteka standardowa."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "abab6e93d630"
---

Każdy skrypt otrzymuje na początku ten sam zestaw elementów globalnych. Obejmuje on `require`, funkcje pomocnicze `cast`, `typeof` i `IsValid`, flagi określające kontekst działania skryptu, jego własne obiekty `gameObject`, `transform`, `BoundObjects` i `Script`, trwały zapis lokalny w `Storage` oraz sześć obiektów API gry. Nie nadawaj własnym zmiennym tych nazw. Pozostałe elementy udostępnia `require(...)`.

## Moduły [#modules]

`require(moduleName)` wczytuje moduł i go zwraca. Ponowne wywołanie zwraca ten sam moduł.

| Nazwa modułu | Zawartość | Dokumentacja |
| --- | --- | --- |
| `System` | `System.ValueType` | [Katalog powiązań](./bindings#system) |
| `UnityEngine` | Podstawowe typy Unity, struktury matematyczne, fizyka, renderowanie, dźwięk i cząstki | [Powiązania UnityEngine](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` i powiązane typy | [Powiązania UnityEngine](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | Komponenty uGUI | [Powiązania UnityEngine](./bindings-unityengine#unityengineui) |
| `CVR` | `CVRLayers`, `CVRContentType`, `CVRHand`, `ControllerRay` | [Katalog powiązań](./bindings#cvr) |
| `CVR.CCK` | Komponenty CCK i ich typy wyliczeniowe | [Powiązania CCK i RCC](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [Katalog powiązań](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [Powiązania CCK i RCC](./bindings-cck#rcc-realistic-car-controller) |

Każda inna nazwa zwraca `nil`, w tym `CVR.Network` i wszystkie niewczytane biblioteki standardowe Lua. Gdy wpis `BoundObjects` wymaga określonego modułu (na przykład przypisany komponent `AudioSource`), gra wczytuje go automatycznie. Dostęp do składowych statycznych modułu, typów wyliczeniowych i konstruktorów nadal wymaga użycia `require`.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Funkcje pomocnicze [#helper-functions]

| Funkcja | Opis |
| --- | --- |
| `IsValid(object) : bool` | Zwraca `false` dla `nil`, zniszczonych obiektów Unity i obiektów API, które straciły ważność (np. obiektu [Player](./player-api#player) gracza, który opuścił instancję). Używaj tej funkcji przed odwołaniem się do wcześniej zapisanego obiektu. |
| `typeof(object) : string` | Pełna nazwa typu wartości, np. `"UnityEngine.Transform"`. Zwraca `nil` dla zniszczonych obiektów Unity i nieważnych obiektów API. |
| `cast(object, typeName) : value` | Zwraca ten sam obiekt jako inny typ, np. `cast(component, "UnityEngine.Collider")`. Argument `typeName` określa pełną nazwę typu. |
| `print(...)` | Zapisuje `print: <text>` w logu skryptu (patrz niżej). Usuwa znaki nowego wiersza i pozostałe znaki sterujące, dzięki czemu każde wywołanie `print` zajmuje jeden wiersz. |
| `error(message)`, `assert(value, message)` | Zgłaszają błąd Lua. Skrypty nie mogą przechwytywać błędów, więc zgłoszenie błędu w funkcji obsługi zdarzenia zatrzymuje skrypt. Szczegóły na stronie [Zdarzenia](./events#when-something-goes-wrong). |

Wyniki wywołań `print`, ostrzeżenia gry i błędy skryptu trafiają do dwóch miejsc. W pliku `Player.log` gry każdy wpis zaczyna się od `[Lua]`, ścieżki do obiektu z komponentem skryptu i nazwy tego obiektu. Konsola Lua w głównym menu gry wyświetla listę wszystkich działających skryptów według nazw ich zasobów. Strona [Logi gry](/logs/) opisuje lokalizację pliku `Player.log`.

## Flagi kontekstu [#context-flags]

| Element globalny | Opis |
| --- | --- |
| `RunningOnClient` | Ma wartość `true`, gdy skrypt działa po stronie klienta. Obecnie zawsze `true`. |
| `RunningOnServer` | Ma wartość `true`, gdy skrypt działa po stronie serwera. Obecnie zawsze `false`. |
| `RunningInAvatar` | Skrypt działa na avatarze. |
| `RunningInProp` | Skrypt działa na propie. |
| `RunningInWorld` | Skrypt działa w świecie. |
| `IsWornByMe` | Na avatarze ma wartość `true` u gracza korzystającego z avatara i `false` u pozostałych graczy. Poza avatarami ma wartość `nil`. |
| `IsSpawnedByMe` | Na propie ma wartość `true` u gracza, który go przywołał, i `false` u pozostałych graczy. Poza propami ma wartość `nil`. |

Gdy przełącznik uruchamiania skryptu w komponencie jest włączony (domyślnie), skrypt avatara działa tylko u gracza korzystającego z avatara, a skrypt propa tylko u gracza, który go przywołał. Odpowiednio `IsWornByMe` i `IsSpawnedByMe` mają wówczas zawsze wartość `true`. Flagi te nabierają znaczenia po wyłączeniu przełącznika, którego działanie opisuje strona [Kontekst i uprawnienia](./context-and-permissions#which-players-run-your-script).

## Obiekty skryptu [#the-scripts-own-objects]

| Element globalny | Opis |
| --- | --- |
| `gameObject` | Obiekt GameObject z komponentem `CVR Lua ClientBehaviour`. Należy do tej samej zawartości co skrypt, więc skrypt może go zmieniać. |
| `transform` | Transformacja tego obiektu GameObject. |
| `name` | Nazwa obiektu GameObject. |
| `Hash` | Skrót SHA-512 tekstu skryptu zakodowany w formacie Base64. |
| `BoundObjects` | Tablica tylko do odczytu, zawierająca wpisy z listy Bound Objects komponentu. Kluczem każdego wpisu jest przypisana mu nazwa. Szczegóły poniżej. |
| [`Script`](./lua-behaviour) | Działający komponent `CVRLuaClientBehaviour`. Przykładowe wywołanie to `Script.Destroy("done")`. |
| [`Storage`](./storage) | Trwały zapis lokalny dla zawartości, do której należy skrypt. |

### Bound Objects [#bound-objects]

Lista Bound Objects pozwala skryptowi uzyskać dostęp do innych obiektów należących do tej samej zawartości. W komponencie naciśnij Add Bound Object, wpisz nazwę w lewej kolumnie i przeciągnij obiekt do prawej kolumny. Przycisk C obok obiektu GameObject pozwala wybrać jeden z jego komponentów zamiast całego obiektu. W skrypcie wpis jest dostępny jako `BoundObjects.<name>`.

Wpis może wskazywać obiekt GameObject, komponent lub inny obiekt Unity, taki jak materiał, tekstura lub klip dźwiękowy. Przypisany komponent jest dostępny jako obiekt typu tego komponentu. Aby wywoływać składowe renderera, przypisz więc bezpośrednio komponent `MeshRenderer`. Jeśli dwa wpisy mają tę samą nazwę, obowiązuje ostatni z nich.

Niektóre wpisy mają wartość `nil`, a log skryptu wskazuje przyczynę.

| Przypadek | Komunikat w logu |
| --- | --- |
| Nazwa jest pusta lub zawiera wyłącznie spacje. | Gra pomija wpis i zapisuje ostrzeżenie. |
| Referencja jest pusta. | `Found a null reference assigned to BoundObjects.<name>` |
| Obiekt GameObject lub komponent znajduje się poza avatarem lub propem, do którego należy skrypt. | `You're probably trying to access something you shouldn't, like a prefab, or something outside of your avatar or prop.` |
| Wpis wskazuje prefab, a skrypt nie należy do świata. | Prefaby można przypisywać tylko skryptom światów. Log gry zawiera informację o pominiętym prefabie. |
| Lua nie obsługuje typu obiektu. | `There are currently no bindings for <type>.` |

Sprawdź wpis przed jego użyciem, na przykład za pomocą `if not BoundObjects.Door then return end`, aby brak powiązania nie spowodował błędu zatrzymującego skrypt.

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

Skrypty działają w MoonSharp, interpreterze Lua 5.2, który udostępnia część biblioteki standardowej.

| Dostępne elementy | Funkcje |
| --- | --- |
| Funkcje podstawowe | `print`, `type`, `tostring`, `tonumber`, `select`, `assert`, `error`, `collectgarbage`, `ipairs`, `pairs`, `next`, `unpack`, `pack` |
| Metatablice | `setmetatable`, `getmetatable`, `rawget`, `rawset`, `rawequal`, `rawlen` |
| Biblioteki | `string`, `table`, `math`, `coroutine`, `bit32` |
| Czas | `os.time`, `os.clock`, `os.date`, `os.difftime` |
| Stałe | `_G`, `_VERSION` |

Niedostępne są `pcall` i `xpcall`, funkcje wczytywania (`load`, `loadstring`, `loadfile`, `dofile`), `io`, pozostała część biblioteki `os`, `debug` i `json`. Standardową funkcję `require` zastępuje opisany powyżej mechanizm wczytywania modułów. Bez `pcall` skrypt nie może przechwycić błędu, więc przed użyciem wartości sprawdź ją za pomocą `IsValid` lub porównania z `nil`.
