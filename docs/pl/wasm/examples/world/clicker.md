---
title: Gra typu clicker
description: Jednoosobowa gra typu clicker do światów, w której osiąganie kolejnych progów licznika odblokowuje obiekty na scenie.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "ad2093759bf5"
---

To jednoosobowy clicker przeznaczony do świata. Kliknięcie przycisku zwiększa licznik, a po przekroczeniu każdego skonfigurowanego progu widać przypisany do niego obiekt `GameObject` (na przykład postument, dekorację lub drzwi). Cały stan pozostaje lokalny i nie podlega synchronizacji sieciowej, więc każdy gracz ma własny licznik. Tabelę poziomów konfiguruje się w panelu Inspector, skrypt przechowuje stan w polach, a HUD aktualizuje się tylko przy zmianie stanu. Skrypt nie korzysta z funkcji dostępnych wyłącznie w światach, więc działa również w propie.

## Konfiguracja sceny [#scene-setup]

1. Utwórz obszar interfejsu Canvas w układzie współrzędnych świata z dwoma przyciskami, Click i Reset, oraz dwiema etykietami `TextMeshProUGUI` wyświetlającymi licznik i podpowiedź.
2. Dodaj komponent `Clicker` do obiektu GameObject w świecie i przeciągnij etykiety do pól `Count Label` i `Hint Label`.
3. Powiąż zdarzenie On Click () przycisku Click z `OnClicked`, a przycisku Reset z `OnResetClicked`.
4. Uzupełnij tablicę `Tiers`. Każdy poziom zawiera próg `Threshold`, obiekt GameObject `Unlock` do wyświetlenia i pole `Label` z tekstem podpowiedzi.
5. Dezaktywuj obiekty GameObject przypisane do poziomów. Skrypt będzie je włączał w miarę przekraczania kolejnych progów licznika.

## Kod [#code]

```csharp
public partial class Clicker : WasmBehaviour
{
    [System.Serializable]
    public partial struct Tier
    {
        public int threshold;
        public GameObject unlock;
        public string label;
    }

    public TextMeshProUGUI countLabel;
    public TextMeshProUGUI hintLabel;
    public Tier[] tiers;

    [WasmSerialized] private int count;
    [WasmSerialized] private int unlockedIndex = -1;

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        RefreshCountLabel();
        ApplyTiers();
    }

    // Start, OnResetClicked, ApplyTiers and the label helpers are in the full source below.
}
```

Kod można również pobrać jako plik [/assets/examples/world/Clicker.cs](/assets/examples/world/Clicker.cs).

`Tier` jest strukturą z atrybutem `[Serializable]`, dla której CCK generuje kod zapisujący wartości ustawione w panelu Inspector. Takie typy zagnieżdżone deklaruj jako `partial`, tak samo jak klasę komponentu skryptu. Bez `partial` skrypt nadal się kompiluje, ale CCK nie generuje kodu zapisu struktury. Gdy w `Tiers` znajdzie się choć jeden wpis, budowanie w CCK zatrzymuje się podczas zapisu wartości z panelu Inspector z wyjątkiem `InvalidCastException`.

## Wskazówki i typowe błędy [#tips-and-common-mistakes]

`count` zaczyna od `0` przy każdym wczytaniu. Aby móc ustawić wartość początkową licznika w panelu Inspector, zadeklaruj pole jako `[SerializeField] private int count;`, ponieważ Unity nie wyświetla pola prywatnego oznaczonego `[WasmSerialized]`. Skonfiguruj poziomy w panelu Inspector, bez tworzenia ich w kodzie podczas działania gry. Tabela ma właśnie umożliwiać przypisywanie poziomów przez przeciąganie i upuszczanie obiektów.

Zmieniaj stan sceny tylko przy zmianie poziomu. Przejście przez tablicę poziomów po każdym kliknięciu ma niewielki koszt, a wywołania `SetActive` są wykonywane tylko wtedy, gdy `newUnlocked` różni się od `unlockedIndex`. Dzięki temu jedno wywołanie `SetActive(...)` przypada na zmianę poziomu zamiast na każde kliknięcie. Nie potrzeba też osobnego `StringBuilder` dla każdego kliknięcia. Jedna interpolacja ciągu znaków na zdarzenie mieści się w budżecie obliczeń nawet przy tysiącach kliknięć na sekundę.

Jeśli gra ma zachowywać postęp, zapisuj `count` w `FileStorage` przy zerowaniu, odblokowaniu obiektu lub po krótkim czasie bezczynności, tak jak w przykładzie [Gra typu idle](idle.md). Zapis po każdym kliknięciu jest zbędny. Jeśli gra nie ma trybu wieloosobowego, pozostaw licznik lokalny. W grach typu clicker postęp zwykle jest indywidualny, a komunikacja sieciowa rodzi dodatkowe problemy z ustaleniem właściciela stanu.

## Testowanie [#test-it]

Użyj Build & Test w narzędziu budowania CCK. Klikaj aż licznik przekroczy pierwszy próg i sprawdź, czy pojawia się obiekt pierwszego poziomu, a podpowiedź zaczyna dotyczyć następnego poziomu. Naciśnij Reset, aby ponownie ukryć wszystkie obiekty. Licznik zaczyna od zera przy każdym wczytaniu, ponieważ żadne dane nie są zapisywane.

## Walidator [#validator]

Wklej `Clicker.cs` do [walidatora](../../validator.mdx) i wybierz kontekst **World**. Skrypt działa również w propie, ponieważ nie korzysta z funkcji dostępnych wyłącznie w światach.

## Rozbudowa przykładu [#extending-it]

Automatyczne zwiększanie licznika z upływem czasu prowadzi do mechaniki przedstawionej w przykładzie [Gra typu idle](idle.md). Aby wprowadzić koszt ulepszenia, odejmij go od `count` w chwili odblokowania ulepszenia i zwróć przy zerowaniu licznika. Aby dodać dźwięk po kliknięciu, umieść komponent `AudioSource` na obiekcie podrzędnym i odtwórz klip w `OnClicked` (metoda `AudioSource.Play()` ma powiązanie).

## Pełny kod źródłowy [#full-source]

```csharp
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Clicker : WasmBehaviour
{
    [System.Serializable]
    public partial struct Tier
    {
        public int threshold;
        public GameObject unlock;
        public string label;
    }

    public TextMeshProUGUI countLabel;
    public TextMeshProUGUI hintLabel;
    public Tier[] tiers;

    [WasmSerialized] private int count;
    [WasmSerialized] private int unlockedIndex = -1;

    void Start()
    {
        ApplyTiers(force: true);
        RefreshCountLabel();
        RefreshHintLabel();
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        RefreshCountLabel();
        ApplyTiers();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        count = 0;
        unlockedIndex = -1;
        ApplyTiers(force: true);
        RefreshCountLabel();
        RefreshHintLabel();
    }

    private void ApplyTiers(bool force = false)
    {
        if (tiers == null) return;
        int newUnlocked = unlockedIndex;
        for (int i = 0; i < tiers.Length; i++)
        {
            if (count >= tiers[i].threshold) newUnlocked = i;
        }
        if (newUnlocked == unlockedIndex && !force) return;

        for (int i = 0; i < tiers.Length; i++)
        {
            if (tiers[i].unlock == null) continue;
            tiers[i].unlock.SetActive(i <= newUnlocked);
        }
        unlockedIndex = newUnlocked;
        RefreshHintLabel();
    }

    private void RefreshCountLabel()
    {
        if (countLabel != null) countLabel.text = $"{count}";
    }

    private void RefreshHintLabel()
    {
        if (hintLabel == null || tiers == null) return;
        int next = unlockedIndex + 1;
        if (next >= tiers.Length)
        {
            hintLabel.text = "All unlocked!";
            return;
        }
        int need = tiers[next].threshold - count;
        hintLabel.text = need > 0
            ? $"{need} more for \"{tiers[next].label}\""
            : $"Next: {tiers[next].label}";
    }
}
```
