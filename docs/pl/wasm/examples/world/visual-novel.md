---
title: Visual novel i storyboard
description: Prosty silnik visual novel do światów, który odsłania tekst znak po znaku i pozwala wybierać między dwiema ścieżkami dialogu.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "5f00569b5a63"
---

To prosty silnik rozgałęzionych dialogów. Możesz go użyć do stworzenia visual novel lub storyboardu w świecie. Historię układasz w panelu Inspector jako tablicę struktur `DialogNode`. Każdy węzeł zawiera nazwę postaci, tekst, domyślny następny węzeł oraz tekst dwóch opcji i indeksy węzłów, do których prowadzą. Skrypt odsłania tekst znak po znaku, a potem pokazuje przycisk przejścia dalej albo panel z dwiema opcjami, zależnie od tego, czy w bieżącym węźle jest wybór. Całość działa lokalnie na scenie, bez zapisu do pliku i bez komunikacji sieciowej.

## Konfiguracja sceny

Utwórz w świecie Canvas z elementami z tabeli.

| Element | Zastosowanie |
| --- | --- |
| `speakerLabel` (TMP) | Nazwa postaci, która mówi. |
| `textLabel` (TMP) | Tekst dialogu odsłaniany stopniowo. |
| `continuePanel` | Przycisk `Advance` (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | Dwa przyciski z etykietami `choiceALabel` i `choiceBLabel`, podpięte odpowiednio do `OnChoiceAClicked` i `OnChoiceBClicked`. |

Dodaj komponent `VisualNovel` do głównego obiektu świata i ułóż historię w jego tablicy `nodes[]`. W każdym wpisie ustaw `speaker` oraz `text`. Jeśli dialog ma iść prosto dalej, ustaw `nextDefault`. Jeśli ma się rozgałęziać, użyj pól `choiceA`, `choiceAGoto`, `choiceB` i `choiceBGoto`.

## Struktura dialogu

```csharp
[Serializable]
public partial struct DialogNode
{
    public string speaker;
    public string text;
    public int    nextDefault;
    public string choiceA;
    public int    choiceAGoto;
    public string choiceB;
    public int    choiceBGoto;
}
```

Poniżej znajdziesz przykładowe węzły do wpisania w panelu Inspector w Unity.

```text
[0] speaker: "Narrator"  text: "You stand at a crossroads."  nextDefault: 1
[1] speaker: "Guide"     text: "Which way?"
    choiceA: "Left path"  choiceAGoto: 2
    choiceB: "Right path" choiceBGoto: 5
[2] speaker: "Narrator"  text: "You head left."  nextDefault: 3
...
```

## Najważniejsze fragmenty kodu

```csharp
void Update()
{
    if (revealed || nodes == null || nodes.Length == 0 || textLabel == null) return;
    string full = nodes[currentIndex].text ?? "";
    float t = Time.time - revealStartTime;
    int chars = Mathf.Clamp(Mathf.FloorToInt(t * charsPerSecond), 0, full.Length);
    textLabel.text = full.Substring(0, chars);
    if (chars >= full.Length) EndReveal();
}
```

`OnAdvanceClicked` pokazuje cały tekst od razu, jeśli skrypt nadal go odsłania. Gdy tekst jest już w całości widoczny, metoda przechodzi do `nextDefault`. `OnChoiceAClicked` i `OnChoiceBClicked` przechodzą do węzła o indeksie przypisanym do danej opcji. Wszystkie trzy metody są `public` i mają atrybut `[ExternallyVisible]`, bo przyciski wywołują je przez UnityEvents.

`DialogNode` zawiera ciągi znaków, więc generator kodu źródłowego CCK tworzy dla niego kod serializacji. Zadeklaruj strukturę jako `partial`, żeby można było dołączyć wygenerowaną część.

Kod źródłowy znajdziesz w `examples/world/VisualNovel.cs`.

## Wskazówki i częste błędy

Trzymaj cały dialog w panelu Inspector jako jedną tablicę `DialogNode[]`. Dzięki temu podczas działania skryptu nie trzeba analizować danych ani odczytywać pliku dla każdego węzła. To statyczny zasób, a pobieranie go przez `FileStorage` wymagałoby uprawnienia użytkownika i wywołania hosta przy każdym odczycie.

Skrypt bierze bieżący czas z `Time.time` i w `Update` odejmuje od niego zapisaną wartość `revealStartTime`, żeby ustalić, ile tekstu już odsłonić. To tania operacja, a drobne rozbieżności czasu w trakcie sesji nie mają znaczenia dla tempa wyświetlania tekstu. Korutyny Unity są tu niedostępne, bo `StartCoroutine` nie należy do udostępnionych powiązań. Podczas odsłaniania tekstu `Substring` tworzy jeden ciąg znaków na klatkę. Taki koszt jest do przyjęcia, ale unikaj tworzenia dodatkowych ciągów znaków.

Oznacz `currentIndex` atrybutem `[WasmSerialized]`, żeby podczas testów móc ustawić początkowy węzeł w panelu Inspector. Zanim przejdziesz do innego węzła, sprawdź `nextDefault`, `choiceAGoto` i `choiceBGoto` względem `nodes.Length`. Przy nieprawidłowym indeksie przejście nie nastąpi i skrypt nie zgłosi błędu.

Jeśli przebieg dialogu zależy od użytkownika, nie używaj `Player.GetUsername()` jako identyfikatora, bo nazwa użytkownika może się zmienić. Do zapisu postępu konkretnego użytkownika użyj `Player.GetUserId()` (wymaga uprawnienia `AccessUserIdentity`) lub po prostu `FileStorage`, które już przechowuje zapis osobno dla każdego użytkownika.

## Walidator

Wklej `VisualNovel.cs` do [walidatora](../../validator.mdx) i wybierz kontekst **World**. Skrypt nie definiuje funkcji obsługi zdarzeń gry, bo dialog działa w całości lokalnie.

## Rozszerzenia

| Rozszerzenie | Jak to zrobić |
| --- | --- |
| Dźwięk dla każdej kwestii | Dodaj pole `AudioClip` do `DialogNode` i odtwarzaj klip w `ShowNode`. |
| Portrety | Dodaj pole `Sprite` i podmieniaj grafikę w osobnym komponencie `UnityEngine.UI.Image`. |
| Zapis postępu | Użyj sposobu zapisu z [gry typu idle](idle.md), żeby pamiętać ostatni wyświetlony węzeł między sesjami. |
| Rozgałęzienia zależne od flag | Dodaj tablicę `bool[] flags` do stanu i uzależnij przejścia `goto` w `TakeChoice` od wartości flag. |
| Formatowanie tekstu | TMP obsługuje znaczniki osadzone w tekście. Użyj `<color>` lub `<b>` w tekście węzła, żeby wyróżnić wybrane słowa. |

## Pełny kod źródłowy

```csharp
using System;
using UnityEngine;
using TMPro;
using WasmScripting;

public partial class VisualNovel : WasmBehaviour
{
    [Serializable]
    public partial struct DialogNode
    {
        public string speaker;
        public string text;
        public int    nextDefault;
        public string choiceA;
        public int    choiceAGoto;
        public string choiceB;
        public int    choiceBGoto;
    }

    public DialogNode[] nodes;
    public TextMeshProUGUI speakerLabel;
    public TextMeshProUGUI textLabel;
    public TextMeshProUGUI choiceALabel;
    public TextMeshProUGUI choiceBLabel;
    public GameObject choicePanel;
    public GameObject continuePanel;

    public float charsPerSecond = 40f;

    [WasmSerialized] private int currentIndex;
    [WasmSerialized] private float revealStartTime;
    [WasmSerialized] private bool revealed;

    void Start()
    {
        if (nodes == null || nodes.Length == 0) return;
        currentIndex = Mathf.Clamp(currentIndex, 0, nodes.Length - 1);
        ShowNode(currentIndex);
    }

    void Update()
    {
        if (revealed || nodes == null || nodes.Length == 0 || textLabel == null) return;
        string full = nodes[currentIndex].text ?? "";
        float t = Time.time - revealStartTime;
        int chars = Mathf.Clamp(Mathf.FloorToInt(t * charsPerSecond), 0, full.Length);
        textLabel.text = full.Substring(0, chars);
        if (chars >= full.Length) EndReveal();
    }

    [ExternallyVisible]
    public void OnAdvanceClicked()
    {
        if (nodes == null || nodes.Length == 0) return;
        if (!revealed)
        {
            if (textLabel != null) textLabel.text = nodes[currentIndex].text;
            EndReveal();
            return;
        }
        int next = nodes[currentIndex].nextDefault;
        if (next < 0 || next >= nodes.Length) return;
        ShowNode(next);
    }

    [ExternallyVisible]
    public void OnChoiceAClicked()
    {
        if (nodes == null || nodes.Length == 0) return;
        TakeChoice(nodes[currentIndex].choiceAGoto);
    }

    [ExternallyVisible]
    public void OnChoiceBClicked()
    {
        if (nodes == null || nodes.Length == 0) return;
        TakeChoice(nodes[currentIndex].choiceBGoto);
    }

    private void TakeChoice(int goTo)
    {
        if (nodes == null || goTo < 0 || goTo >= nodes.Length) return;
        ShowNode(goTo);
    }

    private void ShowNode(int idx)
    {
        currentIndex = idx;
        revealed = false;
        revealStartTime = Time.time;

        DialogNode n = nodes[idx];
        if (speakerLabel != null) speakerLabel.text = n.speaker ?? "";
        if (textLabel != null) textLabel.text = "";

        bool hasChoices = !string.IsNullOrEmpty(n.choiceA) || !string.IsNullOrEmpty(n.choiceB);
        if (choicePanel != null) choicePanel.SetActive(false);
        if (continuePanel != null) continuePanel.SetActive(!hasChoices);

        if (choiceALabel != null) choiceALabel.text = n.choiceA ?? "";
        if (choiceBLabel != null) choiceBLabel.text = n.choiceB ?? "";
    }

    private void EndReveal()
    {
        revealed = true;
        DialogNode n = nodes[currentIndex];
        bool hasChoices = !string.IsNullOrEmpty(n.choiceA) || !string.IsNullOrEmpty(n.choiceB);
        if (choicePanel != null) choicePanel.SetActive(hasChoices);
        if (continuePanel != null) continuePanel.SetActive(!hasChoices);
    }
}
```

## Powiązane strony

[Przechowywanie plików](../../file-storage.md) przyda się, jeśli dodajesz zapis postępu. Na stronie [Zdarzenia](../../events.md) znajdziesz zdarzenia, których możesz użyć zamiast korutyn.
