---
title: "Pisanie skryptów Lua z pomocą AI"
description: "Prompt systemowy, strony dla modelu i lista kontrolna przed publikacją pomagające ograniczyć Claude, Gemini, ChatGPT i modele lokalne do rzeczywistego API Lua w ChilloutVR."
tags: [lua, ai, workflow]
sourceHash: "08177fa872e5"
---

Modele językowe domyślnie piszą kod w standardowym Lua, a gdy nie znają API CVR, wymyślają własne API i sięgają po takie funkcje jak `io.open`, `socket.http` czy `os.execute`. Aby model trzymał się właściwego API, wklej poniższy blok ograniczeń do promptu systemowego, wskaż modelowi strony dokumentacji, a przed publikacją sprawdź każde wywołanie w [katalogu powiązań](/lua/api/bindings/).

## Prompt systemowy [#system-prompt]

Umieść poniższy blok w miejscu przeznaczonym na prompt systemowy danego narzędzia, na przykład w projekcie Claude, w Gemie w Gemini, w instrukcjach niestandardowych ChatGPT lub w wierszu `SYSTEM` pliku Modelfile w Ollama. To minimalny kontekst, który pozwala uniknąć większości przypadków wymyślania funkcji przez model.

```text
You are helping write a Lua script for ChilloutVR (CVR). It runs in the CVR
client under a modified MoonSharp interpreter. Constraints you MUST respect:

1. The interpreter follows Lua 5.2. Only these standard libraries exist:
   basic functions (print, type, pairs, tostring, select, error, assert,
   ...), string, table, math, coroutine, bit32, metatables and os time
   functions (os.time, os.clock, os.date). There is NO io, NO os.execute,
   NO debug, NO load/loadstring/dofile and NO pcall/xpcall: errors cannot
   be caught. An error inside an event stops the script for good, and an
   error in top-level code skips the rest of the file. There are no // or
   bitwise operators; use math.floor and bit32.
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
5. Entry points are global functions defined at the top level of the
   file, with Unity names (Start, Update, FixedUpdate, LateUpdate,
   OnTriggerEnter, ...) and CVR events (OnPlayerJoined, OnPlayerLeft,
   OnLocalPlayerAvatarLoaded, OnRemotePlayerAvatarLoaded,
   OnInstanceConnected, OnSpawnableCreated, ...). Each call has a 1 second
   limit; never loop for long in one frame.
   A script that handles events with Unity arguments (collisions,
   triggers) must load UnityEngine = require("UnityEngine") first.
6. A script can read almost anything but can only change objects inside
   its own avatar, prop or world. Some calls only work for the content's
   owner (IsWornByMe / IsSpawnedByMe) or only in worlds. A denied call
   raises an error and stops the script, so check before calling.
7. Persistence is Storage.Public / Storage.Private (Get*/Set*/HasValue/Clear).
   There is no Save() call; the game saves automatically.
8. Reference documentation lives at https://cvr.wiki/lua. Read those pages
   before answering API questions.

When you are unsure whether a function exists, say so instead of inventing it.
```

## Dokumentacja dla modelu [#pages-to-give-the-model]

Poleć modelowi pobrać treść poniższych stron lub wklej ją do rozmowy.

| Strona | Informacje dla modelu |
| --- | --- |
| `/lua/api/bindings/` oraz strony modułów, do których prowadzą odnośniki | Wszystkie typy dostępne w Lua, pogrupowane według modułów ładowanych przez `require()`, wraz z najczęściej używanymi składowymi. |
| `/lua/api/context-and-permissions/` | Zakres zmian, które może wprowadzić skrypt, oraz warunki jego wykonywania u poszczególnych graczy. Bez tych informacji model tworzy wywołania, które podczas działania powodują błędy i zatrzymują skrypt. |
| `/lua/api/globals/` | Faktycznie dostępne nazwy elementów globalnych. |
| `/lua/api/events/` | Nazwy funkcji obsługi zdarzeń i ich argumenty. |
| `/lua/api/storage/` | Trwały zapis danych, dzięki czemu model nie sięga po `io.open`. |
| `/lua/security/` | Warto wkleić tę stronę, gdy model próbuje „zaszyfrować” hasło wpisane na stałe w kodzie. |
| `/lua/examples/` i `/lua/recipes/` | Przykłady gotowych rozwiązań. |

Jeśli narzędzie ma dostęp do stron internetowych (Claude z funkcją pobierania stron, Gemini z Grounding lub ChatGPT z przeglądaniem), poleć mu otworzyć te adresy i oprzeć się na dokumentacji zamiast na wiedzy z treningu.

## Wskazówki dla poszczególnych narzędzi [#tool-notes]

| Narzędzie | Wskazówki |
| --- | --- |
| Claude | Dodaj blok do instrukcji projektu. Poleć modelowi otworzyć strony dokumentacji przed pisaniem kodu i dodawać komentarze jedynie tam, gdzie nie da się łatwo ustalić przyczyny zastosowania danego rozwiązania. |
| Gemini | Umieść blok w Gemie. Gemini szybciej wraca do standardowego Lua, więc przypominaj o ograniczeniach w dłuższych rozmowach. |
| ChatGPT | Użyj instrukcji niestandardowych lub projektu. Modele rozumujące dobrze sobie radzą, gdy najpierw wymienią powiązania, z których zamierzają skorzystać. |
| Modele lokalne | W pliku Modelfile sformułuj ograniczenia krótko i jednoznacznie. Mniejsze modele mają tendencję do wymyślania API, więc pomaga prompt dzielący zadanie na dwa etapy, najpierw plan, a następnie pisanie kodu. |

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

Jeśli poprosi się model o podanie listy modułów i zdarzeń oraz odczekanie na zatwierdzenie, większość wymyślonych elementów API można wychwycić, zanim trafią do kodu.

## Typowe błędy [#common-mistakes]

| Błąd | Działanie w grze lub właściwy sposób postępowania |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Żaden z tych modułów się nie wczyta, ponieważ Lua nie obsługuje tu komunikacji sieciowej. |
| `io.open`, `os.execute` | Niedostępne. Użyj `Storage` do trwałego zapisu danych oraz `UnityEngine.Time` lub `os.time()` do odczytu czasu. |
| `pcall` / `xpcall` | Niedostępne. Funkcje `error` i `assert` istnieją, ale błędów, które zgłaszają, nie można przechwycić, więc zatrzymują skrypt. Zamiast tego sprawdzaj wartości przed wywołaniem funkcji (na przykład za pomocą `IsValid`). |
| `debug.*`, `load`, `loadstring` | Niedostępne. |
| Nazwy elementów globalnych pisane od małej litery lub wymyślone przez model (`players`, `boundObjects`, `PublicBin`) | Prawidłowe nazwy zawiera strona [Elementy globalne](/lua/api/globals/). |
| Długie pętle lub korutyny do odmierzania czasu | Każde wywołanie funkcji obsługi zdarzenia ma limit 1 sekundy. Jego przekroczenie zatrzymuje skrypt. Odmierzaj czas w `Update()` za pomocą `UnityEngine.Time.deltaTime`. |
| Modyfikowanie zachowania obiektów Unity lub gry podczas działania skryptu | Obiekty mają typ userdata, a funkcja `setmetatable` działa wyłącznie na tablicach Lua. |

## Lista kontrolna przed publikacją [#checklist-before-you-ship]

1. Sprawdź, czy każde wywołanie `require(...)` wskazuje jeden z ośmiu dostępnych modułów.
2. Sprawdź, czy strony powiązań wymieniają każdy typ używany w skrypcie, i przetestuj w grze wszystkie składowe, których nie ma w dokumentacji. Strony wymieniają najczęściej używane składowe, bez pełnego wykazu. Wywołanie nieistniejącej składowej powoduje błąd widoczny w konsoli Lua.
3. Na najwyższym poziomie skryptu pozostaw wyłącznie deklaracje i funkcje obsługi zdarzeń. Zdefiniuj wszystkie funkcje obsługi zdarzeń na tym poziomie jako funkcje globalne.
4. Usuń sekrety wpisane na stałe w kodzie (patrz [Bezpieczeństwo](/lua/security/)).
5. Zabezpiecz wywołania dostępne tylko dla właściciela za pomocą warunku `IsWornByMe` lub `IsSpawnedByMe`.
6. Ogranicz zapis danych skryptu do przewidzianych w tym celu kluczy, ponieważ dane w prywatnym magazynie pozostają zapisane między sesjami.

## Co zrobić, gdy model nie radzi sobie z napisaniem skryptu? [#when-the-model-is-stuck]

Podaj modelowi dokładne nazwy typów i składowych ze stron powiązań, na przykład `UnityEngine.Camera` wraz z `fieldOfView` lub `Player.TeleportPlayerTo` wraz z listą argumentów. Istniejąca nazwa znacznie lepiej naprowadza model na właściwe API niż opis.

Zanim model napisze skrypt, poproś go o opis sposobu sprawdzenia działania skryptu w grze. Jeśli to również nie pomoże, wypróbuj inny model, ponieważ poszczególne modele mają różne luki w wiedzy.

## Powiązane strony [#see-also]

[Pierwsze kroki z Lua](/lua/getting-started/), [dokumentacja API](/lua/api/), [kontekst i uprawnienia](/lua/api/context-and-permissions/) oraz [zasady bezpieczeństwa](/lua/security/).
