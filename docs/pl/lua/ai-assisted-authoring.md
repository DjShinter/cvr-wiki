---
title: "Pisanie skryptów z pomocą AI"
description: "Jak skłonić Claude, Gemini, ChatGPT lub lokalny model do korzystania z funkcji dostępnych w API Lua w ChilloutVR. Instrukcja systemowa, strony referencyjne i lista kontrolna przed publikacją."
tags: [lua, ai, workflow]
sourceHash: "3f5853db64f6"
---

Modele językowe domyślnie piszą w standardowym Lua. Gdy nie znają API CVR, wymyślają je i sięgają po funkcje takie jak `io.open`, `socket.http` czy `os.execute`. Wklej poniższe ograniczenia do instrukcji systemowej, wskaż modelowi strony referencyjne i przed publikacją sprawdź każde wywołanie w [katalogu powiązań](/lua/api/bindings/).

## Instrukcja systemowa

Wklej poniższy blok tam, gdzie twoje narzędzie przyjmuje instrukcje systemowe. Może to być projekt w Claude, Gem w Gemini, instrukcje niestandardowe w ChatGPT albo wiersz `SYSTEM` w pliku Modelfile narzędzia Ollama. Tyle kontekstu zwykle wystarcza, żeby model przestał wymyślać funkcje.

```text
You are helping write a Lua script for ChilloutVR (CVR). It runs in the CVR
client under a modified MoonSharp interpreter. Constraints you MUST respect:

1. Only these standard libraries exist: basic functions (print, type, pairs,
   tostring, select, ...), string, table, math, coroutine, bit32, metatables
   and os time functions (os.time, os.clock, os.date). There is NO io, NO
   os.execute, NO debug, NO load/loadstring/dofile, NO pcall/xpcall/error.
2. require() only loads these modules: "System", "UnityEngine",
   "UnityEngine.AI", "UnityEngine.UI", "CVR", "CVR.CCK", "TextMeshPro", "RCC".
   Anything else returns nil.
3. Globals that exist without require: PlayerAPI, AvatarAPI, InstancesAPI,
   SpawnableAPI, WorldAPI, DebugAPI, Storage, BoundObjects, Script,
   gameObject, transform, name, Hash, IsValid, cast, typeof, RunningOnClient,
   RunningOnServer, RunningInAvatar, RunningInProp, RunningInWorld,
   IsWornByMe (avatars only), IsSpawnedByMe (props only).
4. The script is client-side. Every player runs their own copy. There is no
   Lua networking API; do not invent one.
5. Entry points are global functions with Unity names (Start, Update,
   FixedUpdate, LateUpdate, OnTriggerEnter, ...) and CVR events
   (OnPlayerJoined, OnPlayerLeft, OnLocalPlayerAvatarLoaded,
   OnRemotePlayerAvatarLoaded, OnInstanceConnected, OnSpawnableCreated, ...).
6. Every wrapped member is gated by Environment x Object x Owner x Scope.
   Writes usually require the target to be inside the script's own content.
7. Persistence is Storage.Public / Storage.Private (Get*/Set*/HasValue/Clear).
   There is no Save() call; the game saves automatically.
8. Reference documentation lives at https://cvr.wiki/lua. Read those pages
   before answering API questions.

When you are unsure whether a function exists, say so instead of inventing it.
```

## Strony dla modelu

Poproś model o otwarcie tych stron albo sam wklej ich treść do rozmowy.

| Strona | Co znajdzie tam model |
| --- | --- |
| `/lua/api/bindings/` i podlinkowane strony modułów | Wszystkie typy dostępne w Lua, pogrupowane według modułu ładowanego przez `require()`. |
| `/lua/api/context-and-permissions/` | Zasady dostępu. Bez nich model pisze wywołania, które podczas działania zgłaszają wyjątki. |
| `/lua/api/globals/` | Nazwy dostępnych elementów globalnych. |
| `/lua/api/events/` | Nazwy i argumenty funkcji obsługujących zdarzenia. |
| `/lua/api/storage/` | Trwały zapis danych, dzięki któremu model nie musi sięgać po `io.open`. |
| `/lua/security/` | Przydaje się, gdy model próbuje „zaszyfrować” hasło wpisane na stałe w kodzie. |
| `/lua/examples/` i `/lua/recipes/` | Gotowe przykłady rozwiązań. |

Jeśli twoje narzędzie może otwierać strony (Claude z dostępem do stron, Gemini z Grounding, ChatGPT z przeglądaniem), poproś je o otwarcie tych adresów, żeby odpowiedź opierała się na dokumentacji.

## Wskazówki dla poszczególnych narzędzi

| Narzędzie | Wskazówki |
| --- | --- |
| Claude | Wklej blok do instrukcji projektu. Poproś o otwarcie stron referencyjnych przed napisaniem kodu i o dodawanie komentarzy tylko wtedy, gdy powód zastosowania danego rozwiązania jest niejasny. |
| Gemini | Wklej blok do instrukcji Gema. Gemini szybciej wraca do standardowego Lua, więc w długich rozmowach przypominaj mu o ograniczeniach. |
| ChatGPT | Użyj instrukcji niestandardowych albo projektu. Modele rozumujące dobrze sobie radzą, gdy najpierw poprosisz je o wymienienie powiązań, których zamierzają użyć. |
| Modele lokalne | W pliku Modelfile zapisz ograniczenia krótko i wprost. Małe modele często wymyślają API. Pomaga rozbicie zadania na dwa etapy. Poproś najpierw o plan, a potem o kod. |

## Szablon prośby

```text
Goal: <one sentence, for example "a button that teleports the local player to a spot when clicked">

Required behaviour:
- <bullet 1>
- <bullet 2>

Constraints:
- Runs as a CVRLuaClientBehaviour on a <world | avatar | prop>.
- Uses only the bindings listed on /lua/api/bindings/.

Output:
- One Lua file.

Before writing, list the modules you will require() and the events you will
define, and wait for me to confirm.
```

Gdy model najpierw wymieni moduły i zdarzenia i zaczeka na twoje potwierdzenie, możesz wychwycić większość wymyślonych elementów API, zanim trafią do kodu.

## Częste błędy

| Błąd | Co się dzieje |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Żaden z tych modułów się nie załaduje, bo Lua w ChilloutVR nie ma dostępu do sieci. |
| `io.open`, `os.execute` | Te funkcje są niedostępne. Do trwałego zapisu użyj `Storage`, a do odczytu czasu `UnityEngine.Time` albo `os.time()`. |
| `pcall` / `error` | Biblioteka obsługi błędów nie jest ładowana. Sprawdź wartości przed wywołaniem, na przykład za pomocą `IsValid`. |
| `debug.*`, `load`, `loadstring` | Te funkcje są niedostępne. |
| Elementy globalne zapisane małą literą lub wymyślone przez model (`players`, `boundObjects`, `PublicBin`) | Dostępne nazwy znajdziesz na stronie [Elementy globalne](/lua/api/globals/). |
| Długie współprogramy do odmierzania czasu | Skrypt reaguje na zdarzenia, więc czas lepiej odmierzać w `Update()`. |
| Podmienianie działania udostępnionych typów w trakcie działania skryptu | Obiekty Unity i CVR udostępnione przez klasy opakowujące mają typ userdata. Wywołanie na nich `setmetatable` się nie powiedzie. |

## Lista kontrolna przed publikacją

1. Każde wywołanie `require(...)` ładuje jeden z ośmiu dostępnych modułów.
2. Każde wywołanie metody ma odpowiednik w katalogu powiązań. Wklej skrypt z powrotem do rozmowy razem ze stroną katalogu i poproś model o wskazanie wywołań, których nie znalazł w dokumentacji.
3. Na najwyższym poziomie skryptu znajdują się tylko deklaracje i funkcje obsługi zdarzeń.
4. W kodzie nie ma wpisanych na stałe haseł ani innych sekretów (zobacz [Bezpieczeństwo](/lua/security/)).
5. Wywołania dostępne tylko dla właściciela są poprzedzone sprawdzeniem `IsWornByMe` lub `IsSpawnedByMe`.
6. Skrypt zapisuje tylko dane pod tymi kluczami, których zamierzasz używać. Dane w prywatnym magazynie pozostają między sesjami.

## Gdy model utknie

Podaj mu nazwę klasy opakowującej. W katalogu powiązań znajdziesz klasy takie jak `_LUAINSTANCE_ScriptedCamera`. Konkretna nazwa daje modelowi lepszy punkt odniesienia niż sam opis.

Zanim model napisze skrypt, zapytaj go, jak sprawdzić w grze, czy skrypt działa. Jeśli to też nie pomoże, spróbuj innego modelu. Poszczególne modele mylą się w różnych miejscach.

## Zobacz też

[Pierwsze kroki](/lua/getting-started/), [dokumentacja API](/lua/api/), [kontekst i uprawnienia](/lua/api/context-and-permissions/) oraz [wskazówki dotyczące bezpieczeństwa](/lua/security/).
