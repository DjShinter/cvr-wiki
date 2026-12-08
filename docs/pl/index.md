---
title: cvr.wiki
description: Nieoficjalna dokumentacja dla twórców zawartości do ChilloutVR, od komponentów CCK i avatarów po pisanie skryptów w WASM i Lua.
tags: [cvr, overview]
sourceHash: "5d5b610eb5d4"
---

cvr.wiki to nieoficjalna dokumentacja dla osób tworzących avatary, propy, światy i skrypty do ChilloutVR. Autorzy sprawdzają treść stron na podstawie aktualnego wydania CCK (4.0.3) oraz bieżącego buildu gry. Wybierz dział odpowiadający rodzajowi tworzonej zawartości.

## Działy dokumentacji [#sections]

| Dział | Zakres |
|---------|--------|
| [ChilloutVR na Linuksie](/linux/) | Rozwiązania problemów z grą pod Protonem i budowaniem zawartości na Linuksie, w tym z odtwarzaczami wideo, odtwarzaniem filmów po aktualizacji yt-dlp, VR i CCK. |
| [Logi gry](/logs/) | Lokalizacja, otwieranie i odczytywanie pliku `Player.log` oraz log edytora Unity przy budowaniu zawartości w CCK. |
| [Avatary](/avatars/) | Parametry komponentu Animator, gesty dłoni, sloty podmiany klipów, śledzenie twarzy przez OSC, strumienie parametrów i synchronizacja Advanced Avatar Settings (AAS). |
| [Komponenty CCK](/cck/) | Właściwości i działanie w grze wszystkich komponentów CCK, z opisem przypadków szczególnych. |
| [Skrypty Lua](/lua/) | Elementy globalne, zdarzenia, powiązania i uprawnienia w środowisku uruchomieniowym Lua opartym na MoonSharp, a także przykłady i dziennik zmian. |
| [Pisanie skryptów WASM](/wasm/) | Dokumentacja API środowiska WASM, które wykonuje skrypty w izolacji, a także przykłady, porty skryptów z UdonSharp i walidator skryptów. |

## Źródła [#sources]

Autorzy weryfikują treść na podstawie udostępnionych pakietów CCK i WASM CCK oraz bieżącego buildu gry. W razie potrzeby podają w polu `source:` pełną nazwę opisywanej klasy, na przykład `ABI.CCK.Components.CVRAvatar (Assembly-CSharp.dll)`, co ułatwia jej samodzielne odszukanie.

cvr.wiki nie jest powiązana z Disconeering LLC, firmą odpowiedzialną za ChilloutVR, ani z zespołem ChilloutVR Team.
