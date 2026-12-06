---
title: "Pisanie skryptów Lua z pomocą AI"
description: "Prompt systemowy, dokumentacja i lista kontrolna pomagające pisać skrypty zgodne z API Lua w ChilloutVR z pomocą Claude, Gemini, ChatGPT lub lokalnego modelu."
tags: [lua, ai, workflow]
sourceHash: "3f5853db64f6"
---

Modele językowe domyślnie piszą kod w standardowym Lua. Bez znajomości API CVR potrafią wymyślać jego funkcje albo sięgać po niedostępne wywołania, takie jak `io.open`, `socket.http` czy `os.execute`. Wklej poniższe ograniczenia do promptu systemowego, wskaż modelowi dokumentację API, a przed publikacją porównaj każde wywołanie z [katalogiem powiązań](/lua/api/bindings/).

## Prompt systemowy [#system-prompt]

Wklej poniższy blok jako prompt systemowy w instrukcjach projektu w Claude, w Gemie w Gemini, w instrukcjach niestandardowych ChatGPT lub w wierszu `SYSTEM` pliku Modelfile w Ollama. To minimum informacji, które pozwala uniknąć większości przypadków, w których model wymyśla funkcje.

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

## Dokumentacja dla modelu [#pages-to-give-the-model]

Poleć modelowi, żeby otworzył poniższe strony, lub wklej ich treść do rozmowy.

| Strona | Informacje dla modelu |
| --- | --- |
| `/lua/api/bindings/` i wskazane tam strony modułów | Pełny wykaz typów dostępnych w Lua według modułów ładowanych przez `require()`. |
| `/lua/api/context-and-permissions/` | Model dostępu. Bez tych zasad model językowy proponuje wywołania, które podczas działania skryptu zgłaszają wyjątki. |
| `/lua/api/globals/` | Wykaz nazw elementów globalnych faktycznie dostępnych w grze. |
| `/lua/api/events/` | Nazwy funkcji obsługi zdarzeń wraz z argumentami. |
| `/lua/api/storage/` | Trwały zapis danych przez API, dzięki któremu model nie musi używać `io.open`. |
| `/lua/security/` | Zasady bezpieczeństwa przydatne, gdy model próbuje „zaszyfrować” hasło zapisane na stałe w kodzie. |
| `/lua/examples/` i `/lua/recipes/` | Gotowe rozwiązania typowych zadań. |

Jeśli narzędzie obsługuje pobieranie stron (Claude z dostępem do stron WWW, Gemini z Grounding lub ChatGPT z przeglądaniem), poleć modelowi otworzyć te adresy. Dzięki temu model może oprzeć odpowiedź na dokumentacji bez polegania na wiedzy z treningu.

## Wskazówki dla poszczególnych narzędzi [#tool-notes]

| Narzędzie | Wskazówki |
| --- | --- |
| Claude | Umieść blok w instrukcjach projektu i poleć modelowi otworzyć dokumentację przed pisaniem kodu. Poproś o komentarze tylko tam, gdzie z kodu trudno wywnioskować, dlaczego zastosowano dane rozwiązanie. |
| Gemini | Umieść blok w Gemie. W dłuższej rozmowie przypominaj o ograniczeniach, ponieważ Gemini szybciej wraca do standardowego Lua. |
| ChatGPT | Umieść blok w instrukcjach niestandardowych lub w projekcie. Modele rozumujące dają dobre wyniki, gdy najpierw przedstawią listę powiązań, z których zamierzają skorzystać. |
| Modele lokalne | W pliku Modelfile sformułuj ograniczenia krótko i jednoznacznie. Małe modele często wymyślają API, dlatego podziel zadanie na dwa etapy. Poproś najpierw o plan, a dopiero potem o kod. |

## Szablon polecenia dla modelu [#request-template]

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

Jeśli model najpierw wymieni moduły i zdarzenia, a z pisaniem zaczeka na potwierdzenie, większość wymyślonych elementów API można wychwycić, zanim trafią do kodu.

## Typowe błędy [#common-mistakes]

| Błąd | Działanie w grze lub zalecane postępowanie |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Lua w ChilloutVR nie obsługuje komunikacji sieciowej, więc żaden z tych modułów się nie wczyta. |
| `io.open`, `os.execute` | Funkcje są niedostępne. Do trwałego zapisu danych użyj `Storage`, a do odczytu czasu użyj `UnityEngine.Time` lub `os.time()`. |
| `pcall` / `error` | Środowisko uruchomieniowe nie wczytuje biblioteki obsługi błędów, więc zamiast przechwytywać błędy, sprawdź wartości przed wywołaniem funkcji, na przykład za pomocą `IsValid`. |
| `debug.*`, `load`, `loadstring` | Środowisko uruchomieniowe nie udostępnia tych funkcji. |
| Nazwy elementów globalnych zapisane od małej litery lub wymyślone przez model (`players`, `boundObjects`, `PublicBin`) | Poprawne nazwy podaje strona [Elementy globalne](/lua/api/globals/). |
| Długotrwałe korutyny do odmierzania czasu | Skrypt reaguje na zdarzenia, więc do odmierzania czasu lepiej nadaje się `Update()`. |
| Zmiana zachowania typów udostępnianych przez powiązania w trakcie działania skryptu | Obiekty opakowujące typy Unity i CVR mają w Lua typ userdata, dlatego wywołanie na nich `setmetatable` się nie powiedzie. |

## Lista kontrolna przed publikacją [#checklist-before-you-ship]

1. Sprawdź, czy każde wywołanie `require(...)` odwołuje się do jednego z ośmiu dostępnych modułów.
2. Sprawdź, czy dokumentacja powiązań obejmuje każdą wywoływaną metodę. Wklej skrypt ponownie do rozmowy wraz ze stroną katalogu i poproś model o wskazanie wywołań, których nie potrafi odnaleźć w dokumentacji.
3. Pozostaw na najwyższym poziomie skryptu wyłącznie deklaracje i funkcje obsługi zdarzeń.
4. Usuń z kodu wszystkie zapisane na stałe sekrety (omawia je strona [Bezpieczeństwo](/lua/security/)).
5. Przed każdym wywołaniem dostępnym tylko dla właściciela sprawdź warunek `IsWornByMe` lub `IsSpawnedByMe`.
6. Ogranicz zapis do kluczy przewidzianych dla skryptu, ponieważ prywatny magazyn przechowuje wartości między sesjami.

## Co zrobić, gdy model nie radzi sobie z napisaniem skryptu? [#when-the-model-is-stuck]

Podaj modelowi nazwę klasy opakowującej z katalogu powiązań, na przykład `_LUAINSTANCE_ScriptedCamera`. Dokładna nazwa lepiej naprowadza model na właściwe API niż sam opis.

Jeszcze przed napisaniem skryptu poproś model, żeby opisał sposób sprawdzenia jego działania w grze. Jeśli to również nie pomoże, wypróbuj inny model, ponieważ poszczególne modele popełniają różne błędy.

## Powiązane strony [#see-also]

[Pierwsze kroki z Lua](/lua/getting-started/), [dokumentacja API](/lua/api/), [kontekst i uprawnienia](/lua/api/context-and-permissions/) oraz [zasady bezpieczeństwa](/lua/security/).
