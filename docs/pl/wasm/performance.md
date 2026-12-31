---
title: Wydajność
description: "Wydajność WASM w ChilloutVR: koszt wywołań gry, buforowanie i operacje zbiorcze, unikanie alokacji w każdej klatce i pomiary."
tags: [wasm, performance]
sourceHash: "adf1ab8b0383"
---

Zwykły kod C# wykonywany w skrypcie jest szybki. Czas pochłaniają przede wszystkim wywołania Unity i CVR poza skryptem. Warto więc zachowywać pobrane wartości do ponownego użycia, korzystać z wywołań wykonujących kilka operacji naraz i unikać alokacji pamięci w kodzie wykonywanym co klatkę. Cały ten czas wlicza się do budżetu opisanego na stronie [Limity](limits.md#compute-budget).

## Koszt wywołań do gry [#what-a-call-into-the-game-costs]

Skrypt działa we własnym środowisku izolowanym. Każde odwołanie do składowej Unity lub CVR, w tym odczyt właściwości takiej jak `transform.position`, wymaga wyjścia poza to środowisko. Gra otrzymuje kopię argumentów, sprawdza uprawnienia skryptu do obiektu, wykonuje właściwe wywołanie Unity i przekazuje z powrotem kopię wyniku. Obliczenia na `Vector3`, `Quaternion` i `Mathf`, operacje na ciągach znaków i kolekcjach oraz zapytania LINQ na danych skryptu odbywają się w samym skrypcie.

Skrypt propa lub avatara ma do dyspozycji najwyżej 50 ms na wywołanie i około 50 ms na sekundę, a skrypt świata odpowiednio 200 ms i około 200 ms. Jeśli skrypt zużywa czas szybciej, niż pula się uzupełnia, po jej wyczerpaniu otrzymuje tylko 2 ms (w świecie 10 ms) na wywołanie do czasu uzupełnienia puli.

## Ponowne użycie odczytanych wartości [#cache-what-you-fetched]

Każdy odczyt właściwości z gry wiąże się z kosztem wywołania. Odczytaj wartość raz do zmiennej lokalnej i używaj jej ponownie.

### Wielokrotny odczyt [#bad]

```csharp
void Update()
{
    // Four calls just to find the same camera transform twice.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### Ponowne użycie wartości [#good]

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 2 calls: Camera.current and its transform
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 2 reads and 1 write
}
```

Zachowuj wartości tak długo, jak pozostają przydatne i aktualne.

| Zakres | Wartości do zachowania |
|-------|---------------|
| Raz w `Start` | Komponenty używane przez skrypt (`Rigidbody`, `Animator`, `TextMeshProUGUI`), `transform` obiektu ze skryptem oraz wartości, które się nie zmieniają. |
| Raz na zdarzenie | Dane potrzebne wielokrotnie w jednej funkcji obsługi zdarzenia, np. `gameObject` kolidera lub avatar gracza. |
| Poza kodem klatkowym | Wyniki wyszukiwania przez `GameObject.Find` i `GetComponent`. Wyszukaj obiekt raz i zachowaj wynik. |

Obiekty Unity przechowywane w pamięci podręcznej mogą w międzyczasie zostać zniszczone. Przed użyciem sprawdź je za pomocą `== null` (lub `IsDestroyed()`) i odświeżaj wartości, które mogą się zmienić, na przykład `Camera.main` przy przejściu gracza z trybu desktopowego do VR lub odwrotnie.

## Operacje zbiorcze [#use-calls-that-do-more-at-once]

Jedno wywołanie przekazujące wszystkie dane jest tańsze od kilku osobnych wywołań do gry.

| Zamiast | Zalecane rozwiązanie |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| `a.position.x`, `a.position.y`, `a.position.z` | Odczytaj `a.position` raz do lokalnej zmiennej typu `Vector3`. |
| Zmiana `mesh.vertices[i]` w pętli (każdy odczyt `mesh.vertices` kopiuje całą tablicę) | Zachowaj własną tablicę `Vector3[]` lub listę `List<Vector3>`, zmodyfikuj ją w skrypcie i przekaż raz do `mesh.SetVertices(...)`. |
| `renderer.material.SetFloat(...)` na wielu rendererach (każde odwołanie do `.material` tworzy kopię materiału) | Zachowaj obiekt `MaterialPropertyBlock`, ustaw jego wartości i zastosuj go za pomocą `renderer.SetPropertyBlock(block)`. |

## Obliczenia wewnątrz skryptu [#push-the-work-into-your-script]

Obliczenia matematyczne, operacje na ciągach znaków, sortowanie, parsowanie i zapytania LINQ na kolekcjach skryptu odbywają się w samym skrypcie. Odczytaj potrzebne wartości raz, wykonaj obliczenia i zapisz wynik jednym wywołaniem.

```csharp
// Fast: one read and one write per frame.
Vector3 p = transform.localPosition;            // call into the game
Vector3 p2 = new Vector3(                       // plain C#, no call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // call into the game
```

Dla porównania poniższa wersja odwołuje się do gry osobno przy każdym odczycie współrzędnej.

```csharp
// Slow: three reads and one write through separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Alokacje pamięci poza kodem klatkowym [#keep-allocations-out-of-per-frame-code]

Każde `new T[]`, łączenie lub interpolacja ciągów znaków i wywołanie LINQ `.ToArray()` wiąże się z alokacją. Mechanizm odśmiecania pamięci działa wewnątrz skryptu na tym samym, jedynym wątku. Dłuższy cykl odśmiecania może doprowadzić do przekroczenia limitu czasu wywołania. Pamięć przydzielona skryptowi w miarę wzrostu zapotrzebowania nie jest zwracana, dopóki zawartość pozostaje wczytana.

| Kod w `Update` lub `FixedUpdate` | Koszt |
|------|------|
| `$"{a} / {b}"` | Alokuje ciąg znaków. Aktualizuj tekst kilka razy na sekundę zamiast co klatkę (zob. [04: System wyścigów](examples/04-racing-system.md)). |
| `list.ToArray()`, `list.ToList()` | Alokuje nową kolekcję. |
| `new` dla klasy | Alokuje pamięć. Do krótkotrwałych wartości lepiej używać struktur. |
| Wyrażenia lambda przechwytujące zmienne lokalne (`() => localVar`) | Za każdym razem alokują domknięcie. |

Jeśli w każdej klatce potrzebny jest bufor roboczy, zaalokuj go raz i przechowuj w komponencie skryptu. Są to dane używane podczas działania, więc nie wymagają atrybutu `[WasmSerialized]`.

```csharp
private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## Zdarzenia wywoływane w każdej klatce [#what-runs-every-frame-anyway]

Dopóki zawartość ma choć jeden włączony komponent skryptu, gra wywołuje w niej `Update`, `PostUpdate`, `LateUpdate` i `PostLateUpdate` w każdej klatce, a `FixedUpdate` i `PostFixedUpdate` w każdym kroku symulacji fizyki. Każde z tych wywołań obejmuje wszystkie włączone komponenty skryptów w danej zawartości, niezależnie od tego, czy definiują daną metodę. Koszt pojedynczego komponentu jest niewielki, lecz przy setkach komponentów się sumuje. Wyłącz więc niepotrzebne w danej chwili komponenty (lub ich obiekty) i skup logikę klatkową w kilku komponentach zamiast rozdzielać ją między wiele.

Pozostałe zdarzenia trafiają tylko do komponentów skryptów, które je definiują. Dotyczy to zdarzeń kolizji i koliderów w trybie Is Trigger (warianty Stay w każdym kroku symulacji podczas kontaktu), `OnWillRenderObject` i `OnRenderObject` dla każdej kamery renderującej obiekt oraz zdarzeń graczy i propów. Nawet pozostawione puste metody `OnTriggerStay` lub `OnCollisionStay` są wywoływane w każdym kroku symulacji. Usuń nieużywane metody obsługi zdarzeń.

## Dobór fazy aktualizacji [#sample-at-the-right-phase]

| Faza | Zastosowanie |
|-------|---------|
| `PostLateUpdate` | Odczyt końcowej pozy gracza po obliczeniach IK avatara i sieciowego IK. W `Update` i `LateUpdate` poza pochodzi sprzed tych obliczeń. |
| `FixedUpdate` | Operacje związane z fizyką. Częstotliwość symulacji zależy od częstotliwości odświeżania u danego gracza (od 30 do 144 kroków na sekundę), więc używaj `Time.fixedDeltaTime` zamiast zakładać 50 Hz. |
| `Update` | Efekty wizualne, sterowanie i pozostałe operacje niezwiązane z fizyką. |

Dla porównania 20 prostych komponentów skryptów z metodą `Update` wykonywaną z częstotliwością 60 Hz i dwoma wywołaniami do gry daje 2400 wywołań na sekundę, co bez trudu mieści się w limicie. Przy 200 komponentach z metodą `Update` i 20 wywołaniach w każdym jest to już 240 000 wywołań na sekundę, których koszt można zmierzyć.

## Pomiar wydajności [#measuring]

Skrypty nie mają profilera, więc do pomiarów służą zegary. Odczyt `Time.realtimeSinceStartup` przed blokiem kodu i po nim kosztuje po jednym wywołaniu, co jest pomijalne w stosunku do mierzonego czasu. `System.Diagnostics.Stopwatch` również działa wewnątrz skryptu i nie wymaga wywołania Unity. Ogranicz użycie `Debug.Log` podczas pomiarów, ponieważ każdy wpis w logu to kolejne wywołanie, które gra musi zapisać w `Player.log`.

Wykonuj pomiary w grze za pomocą Build & Test z wyłączoną opcją Enable Debugging w komponencie `CCKWasmProjectDescriptor`. Tryb testowy CCK w Unity zawsze buduje moduł w konfiguracji Debug, podobnie jak włączenie Enable Debugging. Taki moduł nie jest zoptymalizowany i wykonuje dodatkowe operacje przy każdej instrukcji na potrzeby raportowania błędów, dlatego jest wolniejszy od przesyłanego buildu.

## Przykład optymalizacji [#worked-example]

Poniższy wzorzec pochodzi z zaleceń zespołu CVR.

```csharp
private void OnWillRenderObject()
{
    // 2 calls to find the camera's transform, once
    Transform camTransform = Camera.current.transform;

    // 2 calls to read
    Vector3 pos = camTransform.position;
    Quaternion rot = camTransform.rotation;

    // 2 calls: this object's transform and one write for both values
    transform.SetPositionAndRotation(pos, rot);
}
```

To sześć wywołań w porównaniu z dziesięcioma w prostej wersji, w której po instrukcji `transform.position = Camera.current.transform.position;` następuje analogiczna instrukcja dla `rotation`. Kod jest przy tym czytelniejszy.

## Powiązana dokumentacja [#related]

Strona [Limity](limits.md) opisuje budżet czasu obliczeń oraz skutki przekroczenia limitu wywołania, [Cykl działania skryptu](runtime-lifecycle.md) pokazuje, kiedy następują poszczególne zdarzenia, a [Zdarzenia](events.md) omawiają zdarzenia po zakończeniu fazy i kolejność wykonywania.
