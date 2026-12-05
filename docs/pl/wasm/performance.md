---
title: Wydajność
description: "Przyspiesz skrypty WASM w ChilloutVR. Ogranicz wywołania między gościem a hostem, zachowuj odczytane wartości i unikaj alokacji w każdej klatce."
tags: [wasm, performance]
sourceHash: "bca39a300405"
---

Skrypty WASM w ChilloutVR najwięcej czasu tracą na wywołania między gościem a hostem, bo każde wywołanie Unity lub CVR przechodzi przez warstwę powiązań, która przygotowuje i przekazuje dane. Obliczenia po stronie gościa, na przykład z użyciem `Mathf`, `Vector3` lub LINQ na lokalnych kolekcjach, są w porównaniu z tym tanie. Zachowuj odczytane wartości do ponownego użycia, korzystaj z operacji zbiorczych API i unikaj alokacji w kodzie wykonywanym w każdej klatce.

## Koszt wywołań między gościem a hostem

Każde wywołanie API Unity lub CVR przez skrypt przebiega mniej więcej tak.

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

Każde takie wywołanie w obie strony zużywa budżet czasu wykonywania maszyny wirtualnej. Dla rekwizytów i awatarów limit wynosi 50 ms na wywołanie i 50 ms na sekundę, a dla światów 200 ms na wywołanie i 200 ms na sekundę. Jeśli skrypt zużywa budżet szybciej, niż ten się odnawia, po jego wyczerpaniu obowiązuje minimalny limit na wywołanie (2 ms lub 10 ms). Szczegóły znajdziesz w sekcji [Limity czasu wykonywania](limits.md#compute-budget).

## Zachowuj odczytane wartości

Gdy za każdym razem odczytujesz właściwość z hosta, za każdym razem ponosisz koszt pełnego wywołania. Odczytaj ją raz do zmiennej lokalnej i używaj tej zmiennej.

### Wielokrotny odczyt

```csharp
void Update()
{
    // Four host calls for what is the same transform.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### Jeden odczyt transformacji

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 1 host call to resolve Camera.current
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 1 batched write (see below)
}
```

Przechowuj odczytane wartości tak długo, jak są aktualne i przydatne.

| Kiedy | Co zachować |
|-------|---------------|
| Raz w Start | Referencje do komponentów należących do skryptu (`Rigidbody`, `Animator`, `TextMeshProUGUI`), `transform` własnego głównego obiektu i pozycję początkową. |
| Raz na zdarzenie | Obiekty potrzebne tylko do obsługi danego zdarzenia, na przykład `gameObject` kolidera lub uchwyt awatara gracza. |
| Nigdy w Update | Unikaj wyszukiwania obiektów za pomocą metod takich jak `GameObject.Find` w każdej klatce. |

## Używaj operacji zbiorczych API

Taniej przekazać wszystkie dane w jednym wywołaniu niż osobno przekazywać każdą wartość przez granicę między gościem a hostem.

| Zamiast | Użyj |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| wielokrotnych wywołań `Material.SetFloat` / `SetColor` / `SetVector` | przygotuj raz `MaterialPropertyBlock` i zastosuj go jednym wywołaniem `Renderer.SetPropertyBlock` |
| osobnego odczytu lub zapisu każdego elementu dużej tablicy | jednego wywołania `ReadBlock` / `WriteBlock` z `Span<T>` |
| `a.position.x`, `a.position.y`, `a.position.z` | odczytaj `a.position` raz do lokalnej zmiennej typu `Vector3` |

Zanim zaczniesz odczytywać każdą właściwość z osobna, sprawdź w [Dokumentacji API](/wasm/api/), czy jest dostępna operacja zbiorcza.

## Wykonuj obliczenia po stronie gościa

Operacje w samym C#, takie jak obliczenia, operacje na napisach, sortowanie, parsowanie i LINQ na kolekcjach gościa, wykonują się w całości w module WASM. Nie wymagają wywołań hosta i działają tak szybko jak .NET skompilowany w trybie AOT. Odczytaj potrzebne wartości raz, wykonaj obliczenia po stronie gościa i zapisz wynik jednym wywołaniem.

```csharp
// Fast: one host read, one host write per frame.
Vector3 p = transform.localPosition;            // host read
Vector3 p2 = new Vector3(                       // guest math, no host call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // host write
```

Porównaj to z wersją, która odwołuje się do hosta przy każdej składowej.

```csharp
// Slow: three host reads and three host writes via separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Uważaj na alokacje w każdej klatce

Każde `new T[]`, interpolacja napisu typu `string` czy wywołanie LINQ `.ToArray()` alokuje pamięć. Mechanizm odśmiecania pamięci działa na jedynym wątku gościa. Jeśli odśmiecanie potrwa zbyt długo, wywołanie może przekroczyć limit czasu wyznaczony przez epokę.

### Alokacje, których warto unikać w `Update` i `FixedUpdate`

| Kod | Koszt |
|------|------|
| `$"{a} / {b}"` | Interpolacja napisów alokuje pamięć. Ogranicz odświeżanie HUD-u do około 10 Hz (zobacz [04. System wyścigów](examples/04-racing-system.md)). |
| `list.ToArray()` / `list.ToList()` | Alokuje pamięć. |
| `new` dla typu referencyjnego | Alokuje pamięć. Używaj struktur, które są typami wartościowymi. |
| Domknięcie przechwytujące zmienne lokalne (`() => localVar`) | Alokuje instancję domknięcia. |

Jeśli co klatkę potrzebujesz pamięci roboczej, zaalokuj bufor raz i zachowaj go w komponencie skryptu.

```csharp
[WasmSerialized] private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## Subskrybuj tylko potrzebne zdarzenia

Podczas kompilacji mechanizm skanujący ustawia bit dla każdej znalezionej nazwy metody obsługi zdarzenia. Każdy ustawiony bit oznacza, że host przekazuje dane zdarzenie do twojej maszyny wirtualnej. Jeśli zdefiniujesz `OnPlayerTriggerEnter(Player)` w komponencie skryptu niezwiązanym z triggerami, nadal poniesiesz koszt przekazania zdarzenia za każdym razem, gdy gracz wejdzie w dowolny trigger w obrębie głównego obiektu twojej zawartości. Puste lub pozostawione po zmianach metody też kosztują podczas działania skryptu, więc usuń te, których nie używasz.

## Odczytuj dane we właściwej fazie

| Faza | Zastosowanie |
|-------|---------|
| `PostLateUpdate` | Odczyt końcowej pozy gracza po Avatar IK i Network IK. Unikaj tego odczytu w `Update` lub `LateUpdate`. |
| `FixedUpdate` | Operacje zależne od fizyki. W CVR `Time.fixedDeltaTime` zależy od częstotliwości odświeżania ekranu (od 30 Hz do 144 Hz), więc nie zakładaj 50 Hz. |
| `Update` | Aktualizowanie wyglądu, obsługa sterowania i reagowanie na zmiany niezwiązane z fizyką. |

Dwadzieścia prostych komponentów skryptu, z których każdy przy 60 Hz wykonuje w `Update` dwa wywołania hosta, daje 2400 wywołań na sekundę. Z takim obciążeniem gra radzi sobie bez problemu. Dwieście komponentów po 20 wywołań hosta w `Update` daje 240 000 wywołań na sekundę. To obciążenie da się już zmierzyć.

## Profilowanie

Po stronie gościa nie ma jeszcze profilera, więc mierz czas pośrednio. Odczyt `Time.realtimeSinceStartup` na początku i końcu bloku kodu kosztuje jedno wywołanie hosta na odczyt. Ten koszt jest zwykle pomijalny wobec tego, co mierzysz. Możesz też użyć `System.Diagnostics.Stopwatch` po stronie gościa do pomiaru czasu w obrębie jednego wywołania. Korzysta z zegara WASI (`clock_time_get`, zdefiniowanego w `WasmStubs`). Podczas profilowania ogranicz użycie `Debug.Log`, bo zapis do logu też jest wywołaniem hosta.

## Przykład z zaleceń zespołu CVR

Tak wygląda wzorzec zalecany przez zespół CVR.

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

Kod wykonuje cztery wywołania hosta. Osobne odczyty i zapisy wymagałyby co najmniej sześciu, a całość trudniej byłoby przeczytać.

## Zobacz też

[Limity](limits.md) opisują budżet czasu wykonywania i warunki jego przekroczenia. [Cykl życia skryptu](runtime-lifecycle.md) wyjaśnia, w którym momencie host przekazuje zdarzenia, a [Zdarzenia](events.md) opisują zdarzenia wykonywane po poszczególnych fazach i kolejność wykonywania.
