---
title: Gra typu clicker
description: Jednoosobowa gra typu clicker do światów, w której obiekty na scenie odblokowują się po osiągnięciu kolejnych progów licznika.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "8af844f52b72"
---

Kliknięcie przycisku zwiększa licznik, a osiągnięcie kolejnego ustawionego progu odsłania przypisany do niego obiekt `GameObject`, na przykład postument, dekorację albo drzwi. Cały stan pozostaje lokalny i nie podlega synchronizacji sieciowej, więc każdy gracz ma własny licznik. Tabelę progów konfiguruje się w panelu Inspector, a skrypt przechowuje stan w polach oznaczonych `[WasmSerialized]` i aktualizuje HUD tylko po zmianie stanu.

## Konfiguracja sceny [#scene-setup]

Utwórz w świecie obszar interfejsu z komponentem Canvas oraz dwoma przyciskami „Kliknij” i „Wyzeruj”. Skonfiguruj ich zdarzenia tak, aby `onClick` pierwszego przycisku wywoływało `OnClicked`, a `onClick` drugiego wywoływało `OnResetClicked`. Dodaj też dwie etykiety typu `TextMeshProUGUI` o nazwach `countLabel` i `hintLabel`.

Dodaj komponent `Clicker` do głównego obiektu świata, przypisz obie etykiety TMP i uzupełnij tablicę `tiers[]` w panelu Inspector. Każdy wpis zawiera obiekt `GameObject`, którego aktywność ustawia skrypt, wartość progową licznika oraz etykietę z tekstem dla gracza. Na początku pozostaw wszystkie obiekty przypisane do progów nieaktywne, aby skrypt mógł je włączać w miarę osiągania kolejnych progów.

## Fragment kodu [#code]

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

Kod źródłowy znajduje się w pliku `examples/world/Clicker.cs`.

Struktura `Tier` ma atrybut `[Serializable]` i zawiera pola typu `GameObject` oraz `string`, więc CCK generuje dla niej kod serializacji. Takie typy zagnieżdżone deklaruj jako `partial`, aby kompilator mógł połączyć deklarację typu z częścią utworzoną przez generator kodu źródłowego.

## Wskazówki i typowe błędy [#tips-and-common-mistakes]

Pozostaw pole `count` z atrybutem `[WasmSerialized]`, aby skrypt przy uruchomieniu otrzymał wartość początkową z panelu Inspector. Skonfiguruj progi w tym panelu, ponieważ tablica pozwala przypisać obiekty przez przeciąganie i upuszczanie, bez tworzenia wpisów w kodzie w trakcie działania gry.

Zmieniaj stan obiektów na scenie dopiero wtedy, gdy zmieni się odblokowany próg. Przejście przez tablicę progów po każdym kliknięciu ma niewielki koszt, ponieważ odbywa się w module WASM, a skrypt wywołuje `SetActive` tylko wtedy, gdy `newUnlocked` różni się od `unlockedIndex`. W efekcie jedno wywołanie `SetActive(...)` przypada na zmianę progu. Nie potrzeba też osobnego `StringBuilder` dla każdego kliknięcia, ponieważ jedna interpolacja ciągu znaków na zdarzenie mieści się w budżecie obliczeń nawet przy tysiącach kliknięć na sekundę.

Jeśli gra ma zachowywać postęp, zapisuj `count` przez `FileStorage` przy zerowaniu licznika, odblokowaniu obiektu lub po krótkiej przerwie w klikaniu, według wzorca z przykładu [Gra typu idle](idle.md). Zapis po każdym kliknięciu jest zbędny. Dopóki gra nie ma trybu wieloosobowego, pozostaw licznik lokalny, ponieważ w grach typu clicker postęp zwykle należy do poszczególnych graczy, a synchronizacja wymaga dodatkowo ustalenia, kto zarządza stanem.

## Walidator [#validator]

Wklej `Clicker.cs` do [walidatora](../../validator.mdx) i wybierz kontekst **World**. Skrypt zadziała także w propie, ponieważ nie korzysta z funkcji dostępnych wyłącznie w światach.

## Rozbudowa przykładu [#extending-it]

Automatyczne zwiększanie licznika z upływem czasu prowadzi do mechaniki pokazanej w przykładzie [Gra typu idle](idle.md). Aby wprowadzić koszt ulepszenia, odejmij go od `count` w chwili odblokowania i zwróć przy zerowaniu licznika. Jeśli kliknięciu ma towarzyszyć dźwięk, dodaj komponent `AudioSource` na obiekcie podrzędnym i odtwórz klip dźwiękowy w `OnClicked`. Metoda `AudioSource.Play()` ma powiązanie z hostem.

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
