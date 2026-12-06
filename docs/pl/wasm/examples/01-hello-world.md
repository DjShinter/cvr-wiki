---
title: "01: Skrypt „Witaj, świecie!”"
description: "Minimalny skrypt WASM z licznikiem klatek w Update i wpisami w logu przy wywołaniach Start i OnDestroy."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "09fe27c5dbea"
---

Zbuduj najpierw ten przykład, aby sprawdzić narzędzia kompilacji przed pracą nad właściwym skryptem. Skrypt dziedziczy po `WasmBehaviour`, zapisuje komunikaty do logu przez `Debug.Log`, odczytuje `Time.time` i serializuje jedno prywatne pole typu `int`. Wszystkie te operacje są dostępne zarówno w świecie, jak i w propie.

## Konfiguracja sceny [#scene-setup]

Przygotuj obiekt GameObject w hierarchii zawartości i umieść komponent `CCKWasmProjectDescriptor` na jej głównym obiekcie. Dołącz skrypt `HelloWorld` do przygotowanego obiektu albo dodaj go do listy `includedScripts` w deskryptorze.

## Kod [#code]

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

Kod źródłowy znajduje się w pliku `examples/01_HelloWorld.cs`.

## Komunikaty w konsoli [#what-to-look-for]

Po wczytaniu zawartości konsola pokazuje `HelloWorld: script started.`, a następnie wyświetla wpis co `logEveryNFrames` klatek (domyślnie co 60 klatek, czyli mniej więcej raz na sekundę przy 60 fps). Aby wyłączyć okresowe wpisy, ustaw wartość `0` lub mniejszą. Przy zwalnianiu instancji skryptu, na przykład po teleportacji do innego świata lub wyładowaniu sceny świata, w konsoli pojawia się `HelloWorld: script stopped.`

## Działanie skryptu [#walkthrough]

Ponieważ `public int logEveryNFrames = 60;` deklaruje pole publiczne, podlega ono domyślnie serializacji i można je edytować w panelu Inspector w Unity.

Prywatne pole zadeklarowane jako `[WasmSerialized] private int frames;` podlega serializacji wyłącznie dzięki temu atrybutowi. Podczas budowania wartość pola trafia do modułu, więc po ponownym wczytaniu zawartości skrypt zaczyna od tej samej wartości.

Za zapis komunikatów do logu CVR odpowiada `Debug.Log`, którego powiązanie zaimplementowano ręcznie w grze (`DebugLinks`). Przez powiązanie `Time.time` można odczytać, ile sekund upłynęło od wczytania sceny. Właściwość jest dostępna wyłącznie do odczytu.

## Model uprawnień [#permission-model]

`Debug.Log` nie sprawdza dostępu, a `Time.time` dopuszcza dowolnego właściciela i dowolny obiekt docelowy, dlatego `HelloWorld` działa w światach i propach. Obecne zasady działania skryptów w avatarach opisuje strona [Kontekst avatara](avatar/index.md).

## Warianty przykładu [#things-to-try]

Gdy skrypt już działa, zmień `logEveryNFrames` w panelu Inspector i sprawdź, czy kolejny build uwzględnia nową wartość. Aby rejestrować moment włączenia i wyłączenia komponentu, dodaj `void OnEnable() => Debug.Log("Enabled");` i `void OnDisable() => Debug.Log("Disabled");`. Po oznaczeniu pola `logEveryNFrames` atrybutem `[NonWasmSerialized]` zmiany w panelu Inspector przestaną trafiać do skryptu uruchamianego w grze.

Strona [Zdarzenia](../events.md) wymienia pozostałe zdarzenia Unity, które może obsłużyć skrypt, a [Serializacja](../serialization.md) opisuje zasady stosowania atrybutów.
