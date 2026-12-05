---
title: Gra typu clicker
description: Gra typu clicker dla jednego gracza. Po osiągnięciu kolejnych progów licznika odblokowujesz obiekty na scenie.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "8af844f52b72"
---

Każde kliknięcie przycisku zwiększa licznik. Po osiągnięciu ustawionego progu pojawia się przypisany do niego obiekt `GameObject`, na przykład postument, dekoracja albo drzwi. Cały stan jest lokalny, więc każdy gracz ma własny licznik. Progi ustawiasz w panelu Inspector, stan trzymasz w polach `[WasmSerialized]`, a HUD aktualizuje się tylko po zmianie stanu.

## Konfiguracja sceny

Utwórz w świecie Canvas z dwoma przyciskami, „Click” (podepnij `onClick` do `OnClicked`) i „Reset” (podepnij `onClick` do `OnResetClicked`). Dodaj też dwie etykiety `TextMeshProUGUI` o nazwach `countLabel` i `hintLabel`.

Dodaj komponent `Clicker` do głównego obiektu świata, przypisz obie etykiety TMP i uzupełnij tablicę `tiers[]` w panelu Inspector. Każdy wpis zawiera obiekt `GameObject` do włączenia lub wyłączenia, próg licznika i etykietę czytelną dla gracza. Na początku wyłącz wszystkie obiekty przypisane do progów. Skrypt włączy je w miarę osiągania kolejnych progów.

## Kod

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

Plik źródłowy to `examples/world/Clicker.cs`.

`Tier` to struktura oznaczona atrybutem `[Serializable]`, która zawiera `GameObject` i `string`. Generator kodu źródłowego CCK tworzy dla niej kod serializacji. Oznacz takie typy zagnieżdżone jako `partial`, by wygenerowana część mogła do nich dołączyć.

## Wskazówki i częste błędy

Pole `count` powinno mieć atrybut `[WasmSerialized]`, aby skrypt podczas działania dostał wartość początkową z panelu Inspector. Ustaw progi w tym panelu, gdzie możesz przeciągać obiekty bezpośrednio do tablicy.

Zmieniaj scenę tylko po osiągnięciu kolejnego progu. Przejście po tablicy przy każdym kliknięciu kosztuje niewiele, bo odbywa się w module WASM. Wywołania `SetActive` wykonują się tylko wtedy, gdy `newUnlocked` różni się od `unlockedIndex`. Przy zmianie odblokowanego progu wystarczy jedno wywołanie `SetActive(...)`. Do formatowania tekstu licznika wystarczy interpolacja raz na zdarzenie. Mieści się w budżecie obliczeń nawet przy tysiącach kliknięć na sekundę, więc zbędny jest osobny `StringBuilder` dla każdego kliknięcia.

Jeśli chcesz zachować postęp, zapisuj `count` przez `FileStorage` przy resecie, odblokowaniu obiektu lub po krótkiej przerwie w klikaniu. Zapis oparty na czasie pokazuje [Gra typu idle](idle.md). W grze dla jednego gracza zostaw licznik lokalny. Gracze zwykle robią postępy we własnym tempie, a przy synchronizacji trzeba dodatkowo ustalić, kto zarządza stanem.

## Walidator

Wklej `Clicker.cs` do [walidatora](../../validator.mdx) i wybierz kontekst **World**. Skrypt korzysta tylko z funkcji wspólnych dla światów i rekwizytów, więc zadziała też na rekwizycie.

## Jak rozbudować przykład

Jeśli chcesz, by licznik rósł sam z upływem czasu, zajrzyj do przykładu [Gra typu idle](idle.md). Aby dodać płatne ulepszenie, odejmij jego koszt od `count` przy odblokowaniu i zwróć go przy resecie. Jeśli przycisk ma reagować dźwiękiem, dodaj `AudioSource` na obiekcie potomnym i odtwórz klip dźwiękowy w `OnClicked` (metoda `AudioSource.Play()` ma powiązanie).

## Pełny kod źródłowy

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
