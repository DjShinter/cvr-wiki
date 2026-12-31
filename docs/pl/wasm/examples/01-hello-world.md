---
title: "01: Skrypt „Witaj, świecie!”"
description: "Minimalny skrypt WASM, który zapisuje komunikat w logu przy Start, zlicza klatki w Update i ponownie zapisuje komunikat przy OnDestroy."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "5f97828dfec4"
---

Ten skrypt warto zbudować jako pierwszy, aby sprawdzić konfigurację przed rozpoczęciem pracy nad właściwym skryptem. Zapisuje komunikat w logu gry przy uruchomieniu, kolejny co 60 klatek i ostatni przy zniszczeniu. Działa w świecie lub propie.

## Konfiguracja sceny [#scene-setup]

1. Utwórz pusty obiekt GameObject w świecie lub propie (w propie umieść go pod obiektem z komponentem `CVR Spawnable`).
2. Dodaj do niego komponent `HelloWorld`.
3. Pozostaw wartość pola `Log Every N Frames` równą `60` lub ustaw inną.

## Kod [#code]

Skrypt działa w świecie lub propie.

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

Plik można również pobrać bezpośrednio z adresu [/assets/examples/01_HelloWorld.cs](/assets/examples/01_HelloWorld.cs).

## Oczekiwane wpisy w logu [#what-you-should-see]

Po wczytaniu zawartości w logu gry pojawia się `HelloWorld: script started.`, a potem kolejny wpis co `logEveryNFrames` klatek, czyli mniej więcej raz na sekundę przy 60 fps. Aby wyłączyć okresowe wpisy, ustaw wartość pola na `0` lub mniej. Gdy obiekt zostanie zniszczony, na przykład przy zwalnianiu świata z pamięci lub usunięciu propa, w logu pojawia się `HelloWorld: script stopped.`

## Testowanie [#test-it]

W panelu budowania CCK użyj opcji Build & Test dla świata, aby wczytać go do lokalnego klienta ChilloutVR. W bieżącym buildzie gry Build & Test nie przywołuje propów (ChilloutVR wyświetla komunikat "Loading local test prop", ale nic się nie pojawia). Aby przetestować skrypt w propie, prześlij więc propa i przywołaj go w grze. Następnie otwórz log gry zgodnie z instrukcją na stronie [Logi gry](/logs/) i wyszukaj `HelloWorld`. Wpisy skryptów WASM w logu nie mają własnego znacznika, dlatego komunikaty zaczynają się od nazwy skryptu.

Jeśli nie pojawiają się żadne wpisy, sprawdź, czy gra działa na gałęzi z obsługą skryptów (public-scripting lub public-nightly), i poszukaj w logu wyjątku z okolic momentu wczytania zawartości.

## Działanie skryptu [#walkthrough]

Deklaracja `public int logEveryNFrames = 60;` dotyczy pola publicznego, więc podczas budowania wartość ustawiona w panelu Inspector zostaje zapisana i skrypt zaczyna działanie z tą wartością.

Pole `[WasmSerialized] private int frames;` jest prywatne, dlatego jego wartość jest zapisywana wyłącznie dzięki atrybutowi. Przy każdym wczytaniu zawartości pole przyjmuje wartość z momentu budowania. Żadne dane nie są zachowywane między sesjami.

`Debug.Log` zapisuje komunikaty w logu gry. Właściwość `Time.time` odpowiada właściwości `Time.time` z Unity i zwraca liczbę sekund od uruchomienia gry, więc przy wczytaniu zawartości jej wartość nie wynosi zero.

## Obsługiwane typy zawartości [#where-it-works]

W światach i propach skrypt działa bez zmian. W avatarze działa `Debug.Log`, ale `Time.time` zgłasza wyjątek w bieżącym buildzie gry, więc okresowe wpisy nie działają. Przyczynę opisują [Przykłady w kontekście avatara](avatar/index.md).

## Warianty przykładu [#things-to-try]

Zmień `logEveryNFrames` w panelu Inspector, zbuduj zawartość ponownie i sprawdź, czy skrypt korzysta z nowej wartości. Dodaj `void OnEnable() => Debug.Log("Enabled");` oraz `void OnDisable() => Debug.Log("Disabled");`, a następnie włączaj i wyłączaj obiekt GameObject, aby obserwować wywołania tych metod. Po oznaczeniu pola `logEveryNFrames` atrybutem `[NonWasmSerialized]` wartość z panelu Inspector przestaje być zapisywana i skrypt korzysta z domyślnej wartości z kodu.

Strona [Zdarzenia](../events.md) wymienia pozostałe zdarzenia Unity, które można obsłużyć w skrypcie, a [Serializacja](../serialization.md) opisuje zasady stosowania atrybutów.
