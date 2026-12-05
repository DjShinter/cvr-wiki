---
title: cvr.wiki
description: Nieoficjalny poradnik tworzenia zawartości do ChilloutVR, od komponentów CCK i awatarów po skrypty WASM i Lua.
tags: [cvr, overview]
sourceHash: "a633c58d0920"
---

cvr.wiki to nieoficjalny poradnik dla twórców zawartości do ChilloutVR. Znajdziesz tu informacje potrzebne do tworzenia awatarów, rekwizytów, światów i skryptów. Weryfikujemy je na podstawie aktualnego CCK (4.0.3) i aktualnej kompilacji gry. Wybierz dział pasujący do tego, nad czym pracujesz.

## Działy

| Dział | Zakres |
|---------|--------|
| [ChilloutVR na Linuksie](/linux/) | Rozwiązania problemów z grą i kompilacją pod Protonem. Odtwarzacze wideo, filmy, które przestały działać po aktualizacji yt-dlp, VR i CCK. |
| [Logi gry](/logs/) | Gdzie gra zapisuje `Player.log`, jak go otworzyć i czego w nim szukać. Gdzie znaleźć log edytora Unity przy kompilacji za pomocą CCK. |
| [Awatary](/avatars/) | Parametry komponentu Animator, gesty dłoni, pola nadpisywania animacji, śledzenie twarzy przez OSC, strumienie parametrów i synchronizacja Advanced Avatar Settings. |
| [Komponenty CCK](/cck/) | Właściwości każdego komponentu, jego zachowanie podczas działania gry i przypadki szczególne. |
| [Pisanie skryptów Lua](/lua/) | Środowisko uruchomieniowe Lua oparte na MoonSharp, elementy globalne, zdarzenia, powiązania, uprawnienia, przykłady i lista zmian. |
| [Pisanie skryptów WASM](/wasm/) | Izolowane środowisko uruchomieniowe WASM, dokumentacja API, przykłady, skrypty przeniesione z UdonSharp i walidator. |

## Źródła

Strony sprawdzamy na podstawie opublikowanych pakietów CCK i WASM CCK oraz aktualnej kompilacji gry. Tam, gdzie to pomaga, w polu `source:` podajemy nazwę opisywanej klasy, na przykład `ABI.CCK.Components.CVRAvatar (Assembly-CSharp.dll)`. Dzięki temu możesz samodzielnie ją odszukać.

Strona działa niezależnie od Alpha Blend Interactive.
