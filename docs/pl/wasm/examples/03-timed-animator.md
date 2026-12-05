---
title: "03: Ruch oscylacyjny"
description: Skrypt porusza obiektem wzdłuż wybranej osi i udostępnia publiczne metody sterowania ruchem podczas gry.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "3cbe304007e8"
---

Ten skrypt przesuwa `Transform` sinusoidalnie wokół pozycji początkowej. Możesz w ten sposób animować unoszące się obiekty do chwytania, kołyszące się platformy i inne obiekty, które mają poruszać się same. Amplituda, częstotliwość i oś ruchu to pola publiczne. Metody `Play`, `Stop`, `SetAmplitude` i `SetFrequency` mają atrybut `[ExternallyVisible]`, więc możesz podłączyć je do przycisków interfejsu lub wyzwalaczy albo wywołać z innych skryptów. Żeby zmienić pozycję, obiekt docelowy musi należeć do twojej zawartości (zakres `Self`).

## Konfiguracja sceny

Dodaj skrypt `TimedAnimator` do jednego obiektu GameObject, a `CCKWasmProjectDescriptor` do głównego obiektu zawartości. Jeśli zostawisz pole `Target` puste, skrypt będzie poruszał obiektem, na którym jest umieszczony. Możesz też wskazać w tym polu komponent Transform obiektu potomnego w hierarchii zawartości.

## Kod

```csharp
using UnityEngine;
using WasmScripting;

public partial class TimedAnimator : WasmBehaviour
{
    public Transform target;
    public Vector3 axis = Vector3.up;
    public float amplitude = 1.0f;
    public float frequencyHz = 0.5f;
    public bool autoStart = true;

    [WasmSerialized] private Vector3 originLocalPosition;
    [WasmSerialized] private Vector3 cachedAxis;
    [WasmSerialized] private bool running;
    [WasmSerialized] private float startTime;

    void Start()
    {
        if (target == null) target = transform;
        originLocalPosition = target.localPosition;
        cachedAxis = axis.normalized;
        if (autoStart) Play();
    }

    void Update()
    {
        if (!running || target == null) return;
        float t = Time.time - startTime;
        float offset = Mathf.Sin(t * frequencyHz * 2f * Mathf.PI) * amplitude;
        target.localPosition = originLocalPosition + cachedAxis * offset;
    }

    [ExternallyVisible]
    public void Play()
    {
        if (running) return;
        cachedAxis = axis.normalized;
        running = true;
        startTime = Time.time;
    }

    [ExternallyVisible]
    public void Stop()
    {
        running = false;
        if (target != null) target.localPosition = originLocalPosition;
    }

    [ExternallyVisible]
    public void SetAmplitude(float a) => amplitude = Mathf.Max(0f, a);

    [ExternallyVisible]
    public void SetFrequency(float hz) => frequencyHz = Mathf.Max(0.01f, hz);
}
```

Pole `cachedAxis` pozwala uniknąć obliczania `sqrt` w `axis.normalized` co klatkę. Pole `axis` jest publiczne, więc możesz zmienić jego wartość w panelu Inspector. Zmiana zacznie działać przy następnym wywołaniu `Play()`.

Plik źródłowy to `examples/03_TimedAnimator.cs`.

## Model uprawnień

| Wywołanie | Właściciel | Zakres |
| --- | --- | --- |
| `Transform.localPosition` (odczyt) | Dowolny | `Self` lub zewnętrzna zawartość |
| `Transform.localPosition` (zapis) | Dowolny | Tylko `Self` |
| `Time.time` | Dowolny | Dowolny |

`Mathf.Sin` i `Vector3.normalized` to zwykły kod C# wykonywany po stronie modułu WASM, bez wywołań hosta. Jeśli do pola `Target` przeciągniesz komponent Transform spoza swojej zawartości (na przykład z innego rekwizytu lub gracza), pierwsze przypisanie zgłosi wyjątek `WasmAccessDeniedException`. Na stronie [Uprawnienia](../permissions.md) znajdziesz wyjaśnienie, dlaczego zapis wymaga zakresu `Self`.

## Po co zapisywać `originLocalPosition`

Bez tego pola obiekt poruszałby się wokół `(0,0,0)` w lokalnym układzie współrzędnych. Zapis pozycji przy pierwszym wywołaniu `Start` pozwala zachować położenie ustawione w edytorze. Atrybut `[WasmSerialized]` uwzględnia to prywatne pole w serializowanym stanie. Zasady dla pól prywatnych opisuje [Serializacja](../serialization.md).

## Co możesz wypróbować

Ustaw `axis` na `new Vector3(1f, 0f, 1f)`, żeby obiekt poruszał się po przekątnej. Jeśli wolisz obrót, zamień zapis do `target.localPosition` na `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. Dodaj `[Range(0.1f, 5f)]` do `frequencyHz`, żeby uzyskać suwak w panelu Inspector. Ten atrybut działa tylko w edytorze. Jeśli podłączysz `SetAmplitude(float)` do suwaka interfejsu, możesz regulować ruch podczas gry.
