---
title: Przykłady skryptów w propach
description: "Możliwości i ograniczenia skryptów WASM w propach oraz sprawdzone rozwiązania."
tags: [wasm, examples, prop]
sourceHash: "1d7cd358201d"
---

Skrypt propa działa na każdym kliencie, który wczytał propa i dopuszcza wykonywanie jego skryptów (domyślnie u gracza, który przywołał propa, oraz jego znajomych). Może zmieniać obiekty wyłącznie wewnątrz własnego propa i sprawdzać, czy działa na kliencie gracza, który go przywołał. Usunięcie propa powoduje utratę całego stanu skryptu.

## Możliwości skryptów w propach [#what-prop-scripts-can-do]

Skrypt propa może odczytywać i zmieniać obiekty w hierarchii głównego obiektu tego propa. Odbiera zdarzenia cyklu życia i fizyki Unity, zdarzenia gry takie jak `OnPlayerJoined`, `OnPropSpawned` i `OnPropDespawned` oraz `OnPlayerTriggerEnter(Player)` i inne zdarzenia związane z wejściem gracza w strefę wyzwalacza lub z kolizją gracza, dotyczące własnych koliderów.

Aby ustalić, kto przywołał propa, wywołaj `Prop.GetCurrentProp().GetSpawner()`. Aby sprawdzić, czy dana kopia działa na kliencie gracza, który przywołał propa, użyj warunku `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. Kontekst ma wartość `Self` na kliencie tego gracza i `Other` na wszystkich pozostałych. Kopia na kliencie gracza, który przywołał propa, może usunąć własnego propa za pomocą `Prop.Destroy()`.

W propach dostępne są także `LocalPlayer` i `LocalPlayer.CharacterController`, dzięki czemu prop taki jak platforma wybijająca może wyrzucić lokalnego gracza w górę. Prop może wysyłać i odbierać wiadomości sieciowe przez `Networking`, a każda kopia tego samego przywołanego propa odbiera wiadomości wysyłane przez pozostałe kopie. Skrypt może odczytywać wartości `CVR.CVRInput`, które zawsze opisują sterowanie gracza na danym kliencie. Poradnik [Pisanie skryptów do propów](../../prop-scripting.md) omawia wszystkie te możliwości i pokazuje, jak celować, odczytywać kliknięcia i rzutować promienie.

## Ograniczenia skryptów w propach [#what-prop-scripts-cannot-do]

`FileStorage`, `WorldPermissions`, `WorldSettings` i `World` są dostępne tylko w światach. W propach wywołania kompilują się, lecz niczego nie wykonują i zwracają wartości domyślne bez zgłaszania błędu. Tworzenie obiektów również jest dostępne tylko w światach. `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` i większość konstruktorów `Texture2D` w propach nie wykonują żadnej operacji, a wywołanie, które powinno zwrócić obiekt, zwraca obiekt różny od `null`, który nie jest żądanym obiektem. Przygotuj w Unity wszystkie elementy potrzebne propowi i włączaj je lub wyłączaj za pomocą `SetActive`. `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input` oraz wywołania `Graphics` również są dostępne tylko w światach, więc sygnały sterowania gracza odczytuj za pomocą `CVRInput` w miejsce `Input`. Wyjątki działające w propach to `new PhysicMaterial(...)`, ośmioargumentowe `new Texture2D(width, height, textureFormat, mipCount, linear, createUninitialized, ignoreMipmapLimit, mipmapLimitGroupName)` oraz dwunastoargumentowe `Graphics.DrawMeshInstanced` z ostatnim argumentem typu `LightProbeProxyVolume`. Na każdej stronie [dokumentacji typów](/wasm/api/types/) zaznaczono, które składowe działają w propach.

`Prop.Destroy()` działa tylko na kliencie gracza, który przywołał propa. Na każdym innym kliencie zgłasza wyjątek z komunikatem o konieczności użycia kontekstu właściciela `Self`. Skrypt propa nie może też zmieniać obiektów poza własnym propem (świata, avatarów lub innych propów), a `CVRInput.Set*` w propie nie ma żadnego efektu, ponieważ tylko skrypty świata mogą zmieniać sterowanie gracza.

## Sprawdzone rozwiązania [#patterns-that-work]

Odczytaj `WasmUtils.GetOwnerContext()` raz w `Start`, aby ustalić, czy propa przywołał lokalny gracz. Dodaj `[SerializeField]` do pól prywatnych, które mają być konfigurowane w panelu Inspector. Przy samym `[WasmSerialized]` pole zachowuje wartość z kodu, ponieważ Unity go nie wyświetla ani nie zapisuje. Zapamiętaj wyniki `prop.GetRootTransform()` i `prop.GetRootObject()` w `Start`, aby nie pobierać ich w każdej klatce.

Powierz zarządzanie stanem widocznym dla wszystkich graczowi, który przywołał propa, a pozostałym kopiom pozwól stosować zmiany z wiadomości dopiero po sprawdzeniu nadawcy. Kopia propa u oglądającego może wczytać się znacznie później niż u gracza, który go przywołał, więc skonfiguruj ją tak, aby z własnej metody `Start` wysyłała do tego gracza zapytanie o aktualny stan.

## Typowe błędy [#common-mistakes]

Usunięcie propa powoduje utratę jego stanu. Po ponownym przywołaniu prop zaczyna od stanu początkowego i nie ma dostępu do API przechowywania danych.

`OnPropSpawned` nie oznacza przywołania własnego propa. Zdarzenie jest wywoływane dla każdego propa przywołanego podczas działania skryptu, więc do inicjalizacji własnego propa użyj `Start`.

Wywołania dostępne tylko w światach nie zgłaszają wyjątków w propie. Zwracają po cichu wartości domyślne, przez co błąd może umknąć. Przed przeniesieniem kodu świata sprawdź listę na stronie [Przykłady skryptów w światach](../world/index.md). Kod z atrybutem `[DefaultExecutionOrder]` można zbudować, ale w obecnym CCK atrybut nie ma żadnego efektu. Jeśli kolejność ma znaczenie, wywołuj jeden skrypt z drugiego.

## Testowanie [#test-it]

Build & Test nie przywołuje propów w obecnym buildzie gry. ChilloutVR pokazuje „Loading local test prop” i nic się nie pojawia. Prześlij propa i przywołaj go. W przypadku logiki widocznej tylko dla gracza, który przywołał propa, wystarczy jeden klient. Test synchronizacji wymaga drugiego klienta. Dołącz z niego do tej samej instancji, przywołaj propa na jednym kliencie i sprawdź, co widać na drugim, również po jego ponownym dołączeniu. Użyj konta znajomego lub ustaw filtr Scripts dla propów na drugim kliencie na Show, ponieważ w przeciwnym razie skrypt propa w ogóle się tam nie uruchomi.

## Przykłady w tej sekcji [#examples-in-this-section]

W przykładzie [Kostka do gry jako prop](/wasm/examples/prop/dice-roller/) rzut wykonuje gracz, który przywołał kostkę, wszyscy widzą ten sam wynik, a oglądający, u których kostka wczyta się później, pytają o aktualny wynik.

## Powiązane tematy [#related]

Model dostępu opisuje strona [Uprawnienia](/wasm/permissions/), a sygnatury zdarzeń propa podaje strona [Zdarzenia](/wasm/events/#prop-events). Wzorce, w których stanem zarządza gracz, który przywołał propa, omawia [Komunikacja sieciowa](/wasm/networking/), a składowe `Prop` opisuje strona [API CVR](/wasm/api/cvr-bindings/#prop).
