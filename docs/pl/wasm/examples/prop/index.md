---
title: Przykłady skryptów w propach
description: "Możliwości, ograniczenia i sprawdzone rozwiązania przy pisaniu skryptów WASM do propów."
tags: [wasm, examples, prop]
sourceHash: "8fc481508a6d"
---

Skrypt propa działa na każdym kliencie, który go wczyta. Zapis jest dozwolony w obrębie hierarchii tego propa, a sprawdzanie zakresu dostępu blokuje próby zmiany świata, avatarów i innych propów. Klient gracza, który przywołał propa, wykonuje skrypt w kontekście właściciela `Self` i dzięki temu może go usunąć. Wraz ze zniknięciem propa resetuje się cały stan skryptu.

## Możliwości skryptów w propach [#what-prop-scripts-can-do]

Skrypt propa może odczytywać i zmieniać jego hierarchię. Odbiera zdarzenia cyklu życia i fizyki Unity oraz zdarzenia gry, takie jak `OnPlayerJoined`, `OnPropSpawned` i `OnPropDespawned`. Dla koliderów propa odbiera również `OnPlayerTriggerEnter(Player)` oraz pozostałe zdarzenia związane z obecnością gracza w strefie wyzwalacza lub z kolizją.

Aby ustalić, kto przywołał propa, wywołaj `Prop.GetCurrentProp().GetSpawner()`. Jeśli wystarczy sprawdzić, czy zrobił to lokalny gracz, użyj warunku `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. Na kliencie gracza, który przywołał propa, skrypt może usunąć własnego propa za pomocą `Prop.Destroy()`.

Propy i światy korzystają ze wspólnego zestawu powiązań, do którego należą `LocalPlayer` i `LocalPlayer.CharacterController`. Dzięki temu prop taki jak platforma do skakania może wyrzucić lokalnego gracza w górę. Skrypt propa może też wysyłać i odbierać wiadomości sieciowe za pomocą `WasmScripting.Networking` oraz odczytywać z `CVR.CVRInput` sygnały sterowania użytkownika na tym kliencie. Poradnik [Pisanie skryptów do propów](../../prop-scripting.md) opisuje wszystkie składowe dostępne w tym kontekście i pokazuje, jak celować, odczytywać kliknięcia i rzutować promienie.

## Ograniczenia skryptów w propach [#what-prop-scripts-cannot-do]

Powiązania `FileStorage`, `WorldPermissions`, `WorldSettings` i `World` są dostępne tylko w światach, więc ich wywołania w module propa trafiają do pustych implementacji. Niedostępne są również typy Unity przeznaczone wyłącznie dla światów (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`), z wyjątkiem jednego przeciążenia `Graphics.DrawMeshInstanced` i `RenderParams.lightProbeProxyVolume`. Ograniczenia obejmują też tworzenie obiektów. `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` oraz konstruktory tekstur mają w tym kontekście puste implementacje. Wyjątki to `new PhysicMaterial(...)` oraz przeciążenie `new Texture2D(...)` z ośmioma argumentami, dla których gra udostępnia powiązania w propach przez importy zapewniające zgodność z Unity 2022.

Na klientach pozostałych graczy nie można wywołać `Prop.Destroy()`, ponieważ powiązanie wymaga kontekstu właściciela `Self`. Wywołanie jest dostępne dla maszyny wirtualnej gracza, który przywołał propa, oraz dla skryptów świata. Skrypt propa nie może też zmieniać transformacji poza hierarchią głównego obiektu ani ustawiać sygnałów sterowania, ponieważ `CVRInput.Set*` działa tylko w maszynach wirtualnych świata.

## Sprawdzone rozwiązania [#patterns-that-work]

Za pomocą `WasmUtils.GetOwnerContext()` można sprawdzić, czy propa przywołał lokalny gracz. Metoda zwraca `Self` na kliencie gracza, który go przywołał, a na wszystkich pozostałych zwraca `Other`. Oznacz atrybutem `[WasmSerialized]` pola stanu propa, których wartości z panelu Inspector mają być dostępne po uruchomieniu skryptu. Metody `prop.GetRootTransform()` i `prop.GetRootObject()` wymagają wywołania hosta, więc zapamiętaj ich wyniki w `Start`.

Powierz zarządzanie stanem synchronizowanym przez sieć graczowi, który przywołał propa, a na pozostałych klientach stosuj zmiany dopiero po sprawdzeniu nadawcy wiadomości. Ponieważ kopia propa na innym kliencie może wczytać się znacznie później niż u gracza, który go przywołał, wyślij w `Start` do tego gracza zapytanie o aktualny stan.

## Typowe błędy [#common-mistakes]

Gdy prop znika, jego stan przepada. Po ponownym przywołaniu prop działa w nowej maszynie wirtualnej i nie ma dostępu do API trwałego zapisu danych.

Zdarzenie `OnPropSpawned` dotyczy każdego propa przywołanego na danym kliencie. Do inicjalizacji propa, do którego należy skrypt, użyj `Start`.

Wywołania dostępne tylko w światach zwracają w propie wartości domyślne bez zgłaszania wyjątku, przez co błąd może umknąć. Przed przeniesieniem kodu świata sprawdź listę na stronie [Przykłady skryptów w światach](../world/index.md). Atrybut `[DefaultExecutionOrder]` ustala kolejność wykonania tylko między komponentami skryptu WASM w obrębie tej samej maszyny wirtualnej, więc nie wpływa na kolejność względem Unity.

## Przykłady w dokumentacji [#included-in-this-book]

W przykładzie [Kostka do gry jako prop](/wasm/examples/prop/dice-roller/) gracz, który przywołał kostkę, rzuca nią, a wszyscy widzą ten sam wynik. Klienci, na których kostka wczyta się później, wysyłają zapytanie o aktualny wynik.

## Powiązane tematy [#related]

Model dostępu opisuje strona [Uprawnienia i kontrola dostępu](/wasm/permissions/), a sygnatury zdarzeń propa podaje strona [Zdarzenia](/wasm/events/#prop-events). Wzorce synchronizacji, w których stanem zarządza gracz będący właścicielem, omawia [Komunikacja sieciowa](/wasm/networking/). Dokładne nazwy powiązań podaje strona [Funkcje hosta CVR](/wasm/api/cvr-bindings/#prop).
