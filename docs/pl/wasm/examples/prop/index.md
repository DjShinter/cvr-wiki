---
title: Przykłady skryptów rekwizytów
description: "Możliwości i ograniczenia skryptów WASM na rekwizytach oraz sprawdzone sposoby ich pisania."
tags: [wasm, examples, prop]
sourceHash: "e6a9eda3d479"
---

Skrypt rekwizytu działa u każdego klienta, który wczyta rekwizyt. Sprawdzanie zakresu pozwala zmieniać tylko obiekty z własnej hierarchii rekwizytu. Świat, awatary i inne rekwizyty leżą poza tym zakresem. Klient gracza, który przywołał rekwizyt, ma kontekst właściciela `Self` i może go usunąć. Gdy rekwizyt znika, cały stan skryptu przepada.

## Co mogą robić skrypty rekwizytów

Skrypt może odczytywać i zmieniać własną hierarchię rekwizytu. Odbiera zdarzenia cyklu życia i fizyki Unity oraz zdarzenia gry, takie jak `OnPlayerJoined`, `OnPropSpawned` i `OnPropDespawned`. Dostaje też `OnPlayerTriggerEnter(Player)` i inne zdarzenia kontaktu gracza z triggerami i koliderami rekwizytu.

Aby ustalić, kto przywołał rekwizyt, wywołaj `Prop.GetCurrentProp().GetSpawner()`. Aby sprawdzić, czy zrobił to lokalny gracz, użyj `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. Na kliencie tego gracza skrypt może wywołać `Prop.Destroy()` na swoim rekwizycie.

Powiązania `LocalPlayer` i `LocalPlayer.CharacterController` są wspólne dla rekwizytów i światów, więc rekwizyt taki jak platforma do skakania może wyrzucić lokalnego gracza w górę. Rekwizyt może też wysyłać i odbierać wiadomości sieciowe przez `WasmScripting.Networking` oraz odczytywać sygnały sterowania lokalnego gracza przez `CVR.CVRInput`. [Poradnik pisania skryptów rekwizytów](../../prop-scripting.md) omawia poszczególne składowe i pokazuje, jak celować, odczytywać kliknięcia i rzutować promienie.

## Czego skrypty rekwizytów nie mogą robić

`FileStorage`, `WorldPermissions`, `WorldSettings` i `World` mają powiązania tylko w światach. W module rekwizytu te wywołania mają puste implementacje. Dotyczy to też typów Unity dostępnych tylko w światach (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`). Rekwizyt nie może tworzyć obiektów. `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` i wszystkie konstruktory tekstur mają w nim puste implementacje.

Powiązanie `Prop.Destroy()` wymaga kontekstu właściciela `Self`, więc mogą je wywołać tylko maszyna wirtualna gracza, który przywołał rekwizyt, oraz skrypty świata. Skrypt rekwizytu nie może zmieniać transformacji poza hierarchią głównego obiektu rekwizytu ani zapisywać sygnałów sterowania. `CVRInput.Set*` działa tylko w maszynach wirtualnych świata.

## Sprawdzone rozwiązania

`WasmUtils.GetOwnerContext()` zwraca `Self` na kliencie gracza, który przywołał rekwizyt, a `Other` na wszystkich pozostałych klientach. Dodaj `[WasmSerialized]` do pól, których wartości ustawione w panelu Inspector mają trafiać do skryptu podczas działania gry. `prop.GetRootTransform()` i `prop.GetRootObject()` wywołują hosta, więc zachowaj ich wyniki w `Start`.

Niech stanem synchronizowanym przez sieć zarządza gracz, który przywołał rekwizyt. Pozostali klienci powinni stosować zmiany z wiadomości dopiero po sprawdzeniu nadawcy. Kopia rekwizytu u innego gracza może się wczytać znacznie później, dlatego niech w `Start` poprosi gracza, który przywołał rekwizyt, o aktualny stan.

## Częste błędy

Stan rekwizytu przepada po jego zniknięciu. Po ponownym przywołaniu rekwizyt dostaje nową maszynę wirtualną, a rekwizyty nie mają API do zapisywania danych.

`OnPropSpawned` uruchamia się dla każdego rekwizytu przywołanego na danym kliencie. Do inicjalizacji własnego rekwizytu użyj `Start`.

Wywołania dostępne tylko w światach zwracają w rekwizycie wartości domyślne bez zgłaszania wyjątku, więc łatwo przeoczyć błąd. Przed przeniesieniem kodu świata sprawdź listę na stronie [Kontekst świata](../world/index.md). Atrybut `[DefaultExecutionOrder]` ustala kolejność tylko między komponentami skryptu WASM w tej samej maszynie wirtualnej. Kolejność względem Unity pozostaje bez zmian.

## Przykłady w tym poradniku

W przykładzie [Kostka do gry](/wasm/examples/prop/dice-roller/) rzuca gracz, który przywołał kostkę. Wszyscy widzą ten sam wynik, a gracze, u których kostka wczyta się później, proszą o aktualny wynik.

## Zobacz też

[Uprawnienia](/wasm/permissions/) opisują zasady dostępu, [Zdarzenia](/wasm/events/#prop-events) podają sygnatury zdarzeń rekwizytu, a [Komunikacja sieciowa](/wasm/networking/) omawia rozwiązania, w których stanem zarządza jeden gracz. Dokładne nazwy powiązań znajdziesz na stronie [Funkcje hosta CVR](/wasm/api/cvr-bindings/#prop).
