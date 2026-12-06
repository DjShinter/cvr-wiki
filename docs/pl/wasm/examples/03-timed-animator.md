---
title: "03: Ruch oscylacyjny"
description: Ruch oscylacyjny obiektu wzdłuż ustawionej osi z publicznymi metodami sterowania ruchem podczas gry.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "3cbe304007e8"
---

Skrypt zmienia pozycję komponentu `Transform` zgodnie z przebiegiem sinusoidy, dzięki czemu obiekt porusza się tam i z powrotem względem położenia początkowego. Wystarcza to do prostych animacji spoczynkowych, takich jak unoszenie się obiektów do chwytania czy kołysanie platform. Amplitudę, częstotliwość i oś ruchu określają pola publiczne, a metody `Play`, `Stop`, `SetAmplitude` i `SetFrequency` dzięki atrybutowi `[ExternallyVisible]` można przypisać do przycisków interfejsu lub wyzwalaczy albo wywołać z innych skryptów. Skrypt może zmienić pozycję obiektu docelowego tylko w obrębie zawartości, do której należy (zakres `Self`).

## Konfiguracja sceny [#scene-setup]

Umieść skrypt `TimedAnimator` na obiekcie GameObject, a komponent `CCKWasmProjectDescriptor` na głównym obiekcie zawartości. Pozostaw pole `Target` puste, aby skrypt poruszał obiektem, na którym się znajduje, albo wskaż w tym polu komponent Transform obiektu podrzędnego względem głównego obiektu zawartości.

## Kod [#code]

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

Dzięki polu `cachedAxis` skrypt nie oblicza w każdej klatce pierwiastka (`sqrt`) używanego przez `axis.normalized`. Publiczne pole `axis` można zmienić w panelu Inspector, ale skrypt uwzględni nową wartość dopiero przy następnym wywołaniu `Play()`.

Kod źródłowy znajduje się w pliku `examples/03_TimedAnimator.cs`.

## Model uprawnień [#permission-model]

| Wywołanie | Właściciel | Zakres |
| --- | --- | --- |
| `Transform.localPosition` (odczyt) | Dowolny | `Self` lub zawartość zewnętrzna |
| `Transform.localPosition` (zapis) | Dowolny | Tylko `Self` |
| `Time.time` | Dowolny | Dowolny |

`Mathf.Sin` i `Vector3.normalized` wykonują się w module WASM jako zwykły kod C#, bez wywołań hosta. Jeśli w polu `Target` znajdzie się komponent Transform spoza zawartości, do której należy skrypt (na przykład z innego propa lub z obiektu gracza), już pierwsza próba zmiany pozycji zgłosi wyjątek `WasmAccessDeniedException`. Wymóg zakresu `Self` przy zapisie wyjaśnia strona [Uprawnienia](../permissions.md).

## Pozycja początkowa w polu `originLocalPosition` [#why-store-originlocalposition]

Bez zapamiętanej pozycji początkowej obiekt oscylowałby wokół punktu `(0,0,0)` w lokalnym układzie współrzędnych. Przy pierwszym wywołaniu `Start` skrypt zapisuje więc położenie obiektu ustawione w edytorze, aby wyznaczyć środek ruchu. Atrybut `[WasmSerialized]` pozwala uwzględnić to prywatne pole w serializowanym stanie, zgodnie z zasadami opisanymi na stronie [Serializacja](../serialization.md).

## Warianty przykładu [#things-to-try]

Aby obiekt poruszał się po przekątnej, ustaw `axis` na `new Vector3(1f, 0f, 1f)`. Aby uzyskać obrót, zastąp zapis do `target.localPosition` instrukcją `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. Dodaj atrybut `[Range(0.1f, 5f)]` do pola `frequencyHz`, aby w panelu Inspector pojawił się suwak. Atrybut działa wyłącznie w edytorze i nie wpływa na działanie skryptu w grze. Ruch podczas gry można regulować suwakiem interfejsu, do którego przypisano `SetAmplitude(float)`.
