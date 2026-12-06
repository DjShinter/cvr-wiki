---
title: Wydajność
description: "Sposoby na przyspieszenie skryptów WASM w ChilloutVR przez ograniczenie wywołań hosta, ponowne użycie odczytanych wartości i unikanie alokacji w każdej klatce."
tags: [wasm, performance]
sourceHash: "bca39a300405"
---

Największym obciążeniem dla skryptu WASM w ChilloutVR są wywołania hosta, ponieważ przy każdym wywołaniu API Unity lub CVR warstwa powiązań przygotowuje dane do przekazania między modułem a grą. Obliczenia w samym module, na przykład z użyciem `Mathf`, `Vector3` lub zapytań LINQ na kolekcjach modułu, kosztują znacznie mniej. Aby ograniczyć narzut, zachowuj pobrane wartości do ponownego użycia, korzystaj z operacji zbiorczych, gdy API je udostępnia, i unikaj alokacji pamięci w kodzie wykonywanym co klatkę.

## Koszt wywołań między modułem WASM a hostem [#the-interop-cost-model]

Poniższy schemat przedstawia typowy przebieg wywołania API Unity lub CVR ze skryptu.

```text
1. Guest C# calls a method on a shimmed type (e.g. Transform.position)
2. The shim marshals args into guest linear memory and invokes an imported host function
3. Host delegate runs, reads args from guest memory
4. Host calls WasmAccessManager.CheckAccess (owner and scope check)
5. Host calls the real UnityEngine/CVR method
6. Host writes result back into guest memory
7. Guest reads the result

   VM -> CVR Links -> Unity -> CVR Links -> VM
```

Do budżetu czasu obliczeń maszyny wirtualnej wlicza się cały czas od wywołania hosta do odebrania wyniku. W propach i avatarach obowiązują limity 50 ms na wywołanie i 50 ms na sekundę, a w światach 200 ms na wywołanie i 200 ms na sekundę. Gdy skrypt zużywa czas szybciej, niż odnawia się budżet, po jego wyczerpaniu na każde wywołanie przypada jedynie minimalny przydział czasu (2 ms lub 10 ms). Szczegóły zawiera [sekcja o budżecie czasu obliczeń](limits.md#compute-budget).

## Ponowne użycie odczytanych wartości [#cache-what-you-fetched]

Każdy odczyt właściwości z hosta wiąże się z pełnym kosztem wywołania. Odczytaj wartość raz i zapisz ją w zmiennej lokalnej, aby móc z niej korzystać bez kolejnych wywołań hosta.

### Wielokrotny odczyt [#bad]

```csharp
void Update()
{
    // Four host calls for what is the same transform.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### Ponowne użycie transformacji kamery [#good]

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 1 host call to resolve Camera.current
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 1 batched write (see below)
}
```

Przechowuj odczytane wartości w najszerszym zakresie, w którym ich ponowne użycie ma sens.

| Kiedy | Co zachować |
|-------|---------------|
| Raz w Start | Referencje do komponentów należących do skryptu (`Rigidbody`, `Animator`, `TextMeshProUGUI`), `transform` własnego głównego obiektu i pozycję początkową. |
| Raz na zdarzenie | Obiekty potrzebne tylko do obsługi danego zdarzenia, na przykład `gameObject` kolidera lub uchwyt awatara gracza. |
| Nigdy w Update | Unikaj wyszukiwania obiektów za pomocą metod takich jak `GameObject.Find` w każdej klatce. |

## Operacje zbiorcze API [#use-batched-apis]

Przekazanie wszystkich danych w jednym wywołaniu kosztuje mniej niż osobne wywołanie hosta dla każdej wartości.

| Zamiast | Użyj |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| wielokrotnych wywołań `Material.SetFloat` / `SetColor` / `SetVector` | przygotuj raz `MaterialPropertyBlock` i zastosuj go jednym wywołaniem `Renderer.SetPropertyBlock` |
| osobnego odczytu lub zapisu każdego elementu dużej tablicy | jednego wywołania `ReadBlock` / `WriteBlock` z `Span<T>` |
| `a.position.x`, `a.position.y`, `a.position.z` | odczytaj `a.position` raz do lokalnej zmiennej typu `Vector3` |

Przed użyciem właściwości udostępniających pojedyncze wartości sprawdź w [dokumentacji API](/wasm/api/), czy istnieje odpowiednia operacja zbiorcza.

## Obliczenia w module WASM [#push-computation-into-the-guest]

Moduł WASM wykonuje operacje napisane w samym C# z szybkością kodu .NET skompilowanego w trybie AOT. Obliczenia, przetwarzanie ciągów znaków, sortowanie, parsowanie czy zapytania LINQ na kolekcjach modułu nie wymagają żadnego wywołania hosta. Odczytaj potrzebne wartości raz, wykonaj operacje w module i przekaż wynik hostowi jednym zapisem.

```csharp
// Fast: one host read, one host write per frame.
Vector3 p = transform.localPosition;            // host read
Vector3 p2 = new Vector3(                       // guest math, no host call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // host write
```

W poniższym wariancie skrypt odwołuje się do hosta osobno dla każdej składowej.

```csharp
// Slow: three host reads and three host writes via separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Alokacje pamięci w każdej klatce [#watch-per-frame-allocations]

Wyrażenie `new T[]`, interpolacja ciągu znaków typu `string` i wywołanie `.ToArray()` z LINQ za każdym razem alokują pamięć. Mechanizm odśmiecania pamięci działa na jedynym wątku modułu WASM, więc dłuższe odśmiecanie może sprawić, że wywołanie osiągnie limit czasu wyznaczony przez epokę.

### Alokacje do ograniczenia w `Update` i `FixedUpdate` [#allocation-offenders-to-avoid-in-update--fixedupdate]

| Kod | Koszt |
|------|------|
| `$"{a} / {b}"` | Interpolacja napisów alokuje pamięć. Ogranicz odświeżanie HUD-u do około 10 Hz (zobacz [04. System wyścigów](examples/04-racing-system.md)). |
| `list.ToArray()` / `list.ToList()` | Alokuje pamięć. |
| `new` dla typu referencyjnego | Alokuje pamięć. Używaj struktur, które są typami wartościowymi. |
| Domknięcie przechwytujące zmienne lokalne (`() => localVar`) | Alokuje instancję domknięcia. |

Jeśli skrypt w każdej klatce korzysta z pamięci roboczej, zaalokuj bufor jednorazowo i przechowuj go w komponencie skryptu.

```csharp
[WasmSerialized] private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## Koszt subskrypcji zdarzeń [#dont-subscribe-what-you-dont-need]

Podczas budowania projektu mechanizm skanujący ustawia bit dla każdej znalezionej nazwy funkcji obsługi zdarzenia. Ustawienie bitu sprawia, że host przekazuje odpowiadające mu zdarzenie do maszyny wirtualnej skryptu. Sama obecność `OnPlayerTriggerEnter(Player)` wystarczy, aby host przekazał zdarzenie za każdym razem, gdy którykolwiek gracz wejdzie w dowolną strefę wyzwalacza w hierarchii obiektu głównego zawartości, nawet jeśli komponent skryptu nie korzysta z wyzwalaczy. Usuń nieużywane funkcje obsługi zdarzeń, ponieważ nawet pusta funkcja albo pozostałość po wcześniejszej wersji skryptu nadal generuje narzut podczas działania gry.

## Dobór fazy aktualizacji do operacji [#sample-at-the-right-phase]

| Faza | Zastosowanie |
|-------|---------|
| `PostLateUpdate` | Odczyt końcowej pozy gracza po Avatar IK i Network IK. Unikaj tego odczytu w `Update` lub `LateUpdate`. |
| `FixedUpdate` | Operacje zależne od fizyki. W CVR `Time.fixedDeltaTime` zależy od częstotliwości odświeżania ekranu (od 30 Hz do 144 Hz), więc nie zakładaj 50 Hz. |
| `Update` | Aktualizowanie wyglądu, obsługa sterowania i reagowanie na zmiany niezwiązane z fizyką. |

Przy częstotliwości 60 Hz dwadzieścia prostych komponentów skryptu, z których każdy wykonuje po dwa wywołania hosta w `Update`, daje łącznie 2400 wywołań na sekundę. Gra bez problemu radzi sobie z takim obciążeniem, a przy dwustu komponentach wykonujących po 20 wywołań w `Update` liczba rośnie do 240 000 na sekundę i obciążenie staje się mierzalne.

## Profilowanie [#profiling]

Moduł WASM nie ma jeszcze własnego profilera, więc czas wykonania mierzy się pośrednio. Odczyt `Time.realtimeSinceStartup` przed blokiem kodu i po nim wymaga po jednym wywołaniu hosta, ale w porównaniu z czasem wykonania mierzonego bloku jest to pomijalny narzut. Do pomiaru względnego w obrębie jednego wywołania można też użyć `System.Diagnostics.Stopwatch` w module WASM, ponieważ korzysta on z zegara WASI (`clock_time_get`, zdefiniowanego w `WasmStubs`). Podczas profilowania ogranicz wywołania `Debug.Log`, ponieważ zapis do logu również wymaga wywołania hosta.

## Przykład z zaleceń zespołu CVR [#worked-example-official-pattern]

Poniższy wzorzec pochodzi z zaleceń zespołu CVR.

```csharp
private void OnWillRenderObject()
{
    // 1 host call to resolve once
    Transform camTransform = Camera.current.transform;

    // 2 host calls to read
    Vector3 pos = camTransform.position;
    Quaternion rot = camTransform.rotation;

    // 1 host call to write both
    transform.SetPositionAndRotation(pos, rot);
}
```

Ten zapis jest czytelniejszy i wymaga czterech wywołań hosta, podczas gdy osobne odczyty i zapisy wymagałyby co najmniej sześciu.

## Powiązane strony [#related]

[Limity](limits.md) omawiają budżet czasu obliczeń i warunki jego przekroczenia, a [Cykl życia skryptu](runtime-lifecycle.md) wskazuje, kiedy host przekazuje zdarzenia. Strona [Zdarzenia](events.md) opisuje zdarzenia po zakończeniu fazy oraz kolejność wykonywania.
