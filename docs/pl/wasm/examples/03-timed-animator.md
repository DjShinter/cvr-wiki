---
title: "03: Ruch oscylacyjny"
description: Ruch oscylacyjny transformacji wzdłuż konfigurowalnej osi z publicznymi metodami sterowania podczas gry.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "e03f6d5cd6b1"
---

Skrypt przesuwa komponent `Transform` zgodnie z przebiegiem sinusoidy wokół pozycji początkowej, co wystarcza do animowania unoszących się obiektów do chwytania, kołyszących się platform i podobnych ruchów spoczynkowych. Amplitudę, częstotliwość i oś określają pola w panelu Inspector. Metody `Play`, `Stop`, `SetAmplitude` i `SetFrequency` mają atrybut `[ExternallyVisible]`, więc można je wywoływać z przycisków interfejsu, komponentu `CVR Interactable` lub innych skryptów. Skrypt działa w świecie lub propie.

## Konfiguracja sceny [#scene-setup]

1. Dodaj komponent `TimedAnimator` do obiektu GameObject w świecie lub propie.
2. Pozostaw pole `Target` puste, aby poruszać tym obiektem GameObject, lub przeciągnij do pola inny komponent Transform należący do tego samego świata lub propa.
3. Ustaw pola `Axis`, `Amplitude` (w metrach) i `Frequency Hz`. Odznacz opcję `Auto Start`, jeśli ruch ma się rozpoczynać po naciśnięciu przycisku.
4. Opcjonalnie przypisz metody `Play` i `Stop` do przycisków na ich listach On Click (), zgodnie z przykładem [02: Licznik kliknięć](02-click-counter.md).

## Kod [#code]

Skrypt działa w świecie lub propie.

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

Plik można również pobrać bezpośrednio z adresu [/assets/examples/03_TimedAnimator.cs](/assets/examples/03_TimedAnimator.cs).

Pole `cachedAxis` pozwala uniknąć normalizowania wektora osi w każdej klatce. Pole `axis` pozostaje publiczne, aby można było regulować oś w panelu Inspector, ale zmiana zaczyna obowiązywać dopiero przy kolejnym wywołaniu `Play()`.

## Pozycja początkowa w polu `originLocalPosition` [#why-store-originlocalposition]

Bez tego pola obiekt poruszałby się wokół punktu `(0,0,0)` w lokalnym układzie współrzędnych, zamiast wokół pozycji obiektu ustawionej w edytorze. Zapis pozycji początkowej w `Start` pozwala zachować ustawienie obiektu. Atrybut `[WasmSerialized]` oznacza jedynie, że wartość pola z momentu budowania jest zapisywana. Przy każdym wczytywaniu skrypt nadal zaczyna działanie od nowa (zasady opisuje [Serializacja](../serialization.md)).

## Obsługiwane typy zawartości [#where-it-works]

Transformację można odczytywać na dowolnym obiekcie, ale zapis do `localPosition` działa tylko na obiektach w obrębie zawartości, do której należy skrypt. W przypadku skryptu świata są to obiekty na scenie świata, a skryptu propa obiekty w hierarchii propa. Jeśli do pola `Target` trafi komponent Transform z innej zawartości, na przykład z propa innego gracza lub avatara, już pierwsza próba zapisu zgłosi wyjątek informujący, że obiekt docelowy nie należy do zawartości skryptu. Błąd pojawi się w logu gry. Funkcja `Mathf.Sin` i obliczenia na wektorach wykonują się wewnątrz skryptu i działają we wszystkich typach zawartości, a `Time.time` działa w światach i propach. W avatarze `Time.time` i wywołania dotyczące transformacji zgłaszają wyjątki w bieżącym buildzie gry ([Przykłady w kontekście avatara](avatar/index.md)).

Każdy klient uruchamia własną kopię skryptu, więc ruch nie jest synchronizowany między graczami. U każdego z nich ruch rozpoczyna się z chwilą wczytania zawartości, dlatego dwaj gracze mogą widzieć obiekt w różnych fazach ruchu. W przypadku świata zwykle nie stanowi to problemu. Jeśli ma to znaczenie, steruj fazą na podstawie wspólnej wartości przesyłanej przez [komunikację sieciową](../networking.md).

## Testowanie [#test-it]

Użyj opcji Build & Test w panelu budowania CCK i obserwuj ruch obiektu. Jeśli przyciski zostały skonfigurowane, naciśnij Stop, aby przywrócić pozycję początkową obiektu, a potem Play, aby ponownie uruchomić ruch.

## Warianty przykładu [#things-to-try]

Ustaw `axis` na `new Vector3(1f, 0f, 1f)`, aby uzyskać ruch po przekątnej, lub zastąp zapis do `target.localPosition` obrotem za pomocą instrukcji `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. Dodanie atrybutu `[Range(0.1f, 5f)]` do pola `frequencyHz` powoduje pojawienie się suwaka w panelu Inspector (działa tylko w edytorze, podobnie jak `[Header]` i `[Tooltip]`, natomiast `[Min]` i `[TextArea]` powodują błąd budowania w bieżącym module CCK). Przypisanie metody `SetAmplitude(float)` do suwaka interfejsu pozwala regulować ruch podczas gry.
