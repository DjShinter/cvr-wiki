---
title: "01: Witaj, świecie!"
description: "Minimalny skrypt WASM, który zlicza klatki w Update i zapisuje komunikaty do logu przy wywołaniach Start i OnDestroy."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "09fe27c5dbea"
---

Zacznij od skompilowania tego skryptu, żeby sprawdzić, czy twoje narzędzia działają. Skrypt dziedziczy po `WasmBehaviour`, zapisuje komunikaty przez `Debug.Log`, odczytuje `Time.time` i serializuje jedno prywatne pole typu `int`. Wszystkie te operacje są dostępne dla skryptów światów i rekwizytów.

## Konfiguracja sceny

Potrzebujesz jednego obiektu GameObject w hierarchii zawartości oraz komponentu `CCKWasmProjectDescriptor` na jej głównym obiekcie. Dodaj skrypt `HelloWorld` do obiektu GameObject lub do listy `includedScripts` w deskryptorze.

## Kod

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    public int logEveryNFrames = 60;

    [WasmSerialized] private int frames;

    void Start()
    {
        Debug.Log("HelloWorld: script started.");
    }

    void Update()
    {
        if (logEveryNFrames <= 0) return;
        frames++;
        if (frames % logEveryNFrames == 0)
        {
            Debug.Log($"HelloWorld: frame {frames}, t={Time.time:F2}s");
        }
    }

    void OnDestroy()
    {
        Debug.Log("HelloWorld: script stopped.");
    }
}
```

Plik źródłowy to `examples/01_HelloWorld.cs`.

## Co zobaczysz w konsoli

Po wczytaniu zawartości w konsoli pojawia się `HelloWorld: script started.`, a potem jeden wpis co `logEveryNFrames` klatek. Domyślna wartość to 60, czyli mniej więcej jeden wpis na sekundę przy 60 klatkach na sekundę. Ustaw `0` lub mniej, żeby wyłączyć cykliczne wpisy. Gdy gra zwalnia instancję skryptu, na przykład po teleportacji poza świat lub po zwolnieniu sceny świata, zobaczysz `HelloWorld: script stopped.`

## Jak działa skrypt

`public int logEveryNFrames = 60;` to pole publiczne, więc podlega domyślnej serializacji i możesz je zmienić w panelu Inspector w Unity.

`[WasmSerialized] private int frames;` to pole prywatne, które podlega serializacji dzięki temu atrybutowi. Wartość z chwili kompilacji trafia do modułu. Po ponownym wczytaniu zawartości pole znów przyjmuje tę wartość.

`Debug.Log` to powiązanie zaimplementowane ręcznie w grze (`DebugLinks`). Zapisuje komunikaty do logu CVR. `Time.time` to udostępniona właściwość tylko do odczytu, która zwraca liczbę sekund od wczytania sceny.

## Model uprawnień

`Debug.Log` pomija sprawdzanie dostępu, a przy `Time.time` sprawdzenie przechodzi dla dowolnego właściciela i obiektu docelowego. Dzięki temu `HelloWorld` działa w światach i rekwizytach. Bieżące zasady dla skryptów awatarów opisuje strona [Kontekst awatara](avatar/index.md).

## Co możesz wypróbować

Gdy skrypt zadziała, zmień `logEveryNFrames` w panelu Inspector i sprawdź, czy po ponownej kompilacji skrypt używa nowej wartości. Możesz też dopisać `void OnEnable() => Debug.Log("Enabled");` oraz `void OnDisable() => Debug.Log("Disabled");`, żeby zobaczyć, kiedy komponent się włącza i wyłącza. Jeśli potem oznaczysz `logEveryNFrames` atrybutem `[NonWasmSerialized]`, zmiany z panelu Inspector nie będą trafiać do działającego skryptu.

Na stronie [Zdarzenia](../events.md) znajdziesz inne zdarzenia Unity, które możesz obsłużyć. Zasady używania atrybutów opisuje [Serializacja](../serialization.md).
