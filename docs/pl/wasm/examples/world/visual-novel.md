---
title: Visual novel i storyboard
description: Niewielki silnik visual novel z rozgałęzionym dialogiem do światów, w którym tekst pojawia się znak po znaku, a gracz wybiera jedną z dwóch opcji.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "31eecae3d807"
---

Ten niewielki silnik rozgałęzionych dialogów nadaje się do tworzenia visual novel lub storyboardów w świecie. Historię edytuje się w panelu Inspector jako tablicę struktur `DialogNode`. Każdy węzeł zawiera nazwę mówiącej postaci, tekst kwestii, domyślny następny węzeł oraz dwa ciągi znaków z treścią opcji i indeksami węzłów, do których prowadzą. Skrypt pokazuje tekst znak po znaku, a potem wyświetla przycisk przejścia dalej lub panel z dwiema opcjami, zależnie od tego, czy bieżący węzeł przewiduje wybór. Wszystko odbywa się lokalnie na scenie, bez zapisywania danych i komunikacji sieciowej, więc każdy gracz czyta historię we własnym tempie. Skrypt jest przeznaczony do świata, ale nie korzysta z funkcji dostępnych wyłącznie w światach, więc działa również w propie.

## Konfiguracja sceny [#scene-setup]

Utwórz w świecie obiekt z komponentem Canvas, zawierający poniższe elementy.

| Element | Zastosowanie |
| --- | --- |
| `speakerLabel` (TMP) | Nazwa mówiącej postaci. |
| `textLabel` (TMP) | Stopniowo wyświetlany tekst dialogu. |
| `continuePanel` | Przycisk przejścia dalej `Advance` (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | Dwa przyciski z etykietami `choiceALabel` i `choiceBLabel`, wywołujące odpowiednio `OnChoiceAClicked` oraz `OnChoiceBClicked`. |

Ustaw wywołania na listach On Click () przycisków, następnie dodaj komponent `VisualNovel` do obiektu GameObject w świecie, przeciągnij etykiety i panele do odpowiednich pól i ułóż historię w tablicy `Nodes`. W każdym wpisie uzupełnij `speaker` i `text` oraz `nextDefault`, jeśli dialog ma przebiegać liniowo, albo `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto` w przypadku rozgałęzienia.

## Struktura dialogu [#shape]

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

Przykładowe węzły z wartościami, które można wpisać w panelu Inspector w edytorze Unity.

```text
[0] speaker: "Narrator"  text: "You stand at a crossroads."  nextDefault: 1
[1] speaker: "Guide"     text: "Which way?"
    choiceA: "Left path"  choiceAGoto: 2
    choiceB: "Right path" choiceBGoto: 5
[2] speaker: "Narrator"  text: "You head left."  nextDefault: 3
...
```

## Najważniejsze fragmenty kodu [#code-highlights]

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

Metoda `OnAdvanceClicked` natychmiast pokazuje całą kwestię, jeśli tekst jeszcze się odsłania, a gdy jest już w całości widoczny, przechodzi do węzła wskazanego przez `nextDefault`. Metody `OnChoiceAClicked` i `OnChoiceBClicked` przechodzą do węzła o indeksie przypisanym do wybranej opcji. Wszystkie trzy metody są `public` i mają atrybut `[ExternallyVisible]`, ponieważ przyciski wywołują je przez zdarzenia Unity.

CCK generuje kod zapisujący wartości pól struktury `DialogNode` z panelu Inspector, dlatego zadeklaruj ją jako `partial`, podobnie jak klasę samego komponentu skryptu. Bez słowa kluczowego `partial` skrypt nadal się kompiluje, ale kod zapisu dla struktury nie powstaje. Gdy w tablicy `Nodes` znajduje się choć jeden wpis, proces budowania w CCK zatrzymuje się w trakcie zapisywania wartości z panelu Inspector z wyjątkiem `InvalidCastException`.

Plik można też pobrać bezpośrednio z [/assets/examples/world/VisualNovel.cs](/assets/examples/world/VisualNovel.cs).

## Wskazówki i częste błędy [#tips-and-common-mistakes]

Przechowuj cały dialog w panelu Inspector w jednej tablicy `DialogNode[]`. Skrypt nie musi wtedy analizować danych podczas działania ani odczytywać pliku dla każdego węzła. Wczytywanie dialogu z `FileStorage` podczas działania wymagałoby zgody gracza i odczytu pliku przy każdym węźle, mimo że dialog jest zasobem statycznym.

Przy stopniowym wyświetlaniu tekstu skrypt korzysta z różnic wartości `Time.time`, obliczanych w `Update` względem zapamiętanego czasu rozpoczęcia `revealStartTime`. Operacja jest mało kosztowna, a odchylenia czasu w trakcie sesji nie mają znaczenia dla tempa wyświetlania tekstu. Korutyny Unity nie nadają się tutaj do użycia, ponieważ skrypty nie mają dostępu do `StartCoroutine`. Podczas odsłaniania tekstu `Substring` wykonuje jedną alokację na klatkę. Jest to akceptowalne, ale unikaj dodatkowych alokacji ciągów znaków.

Aby podczas testowania wybrać początkowy węzeł w panelu Inspector, zadeklaruj `currentIndex` z atrybutem `[SerializeField]`. W przedstawionym kodzie pole ma atrybut `[WasmSerialized]` i Unity go nie pokazuje, więc historia zawsze zaczyna się od węzła o indeksie 0. Przed przejściem do kolejnego węzła sprawdź indeksy `nextDefault`, `choiceAGoto` i `choiceBGoto` względem `nodes.Length`, ponieważ przy nieprawidłowym indeksie skrypt niczego nie zmienia ani nie wyświetla komunikatu.

Jeżeli przebieg dialogu zależy od użytkownika, nie używaj `Player.GetUsername()` do ustalania jego tożsamości, ponieważ nazwa użytkownika może się zmienić. Do zapisu postępu poszczególnych użytkowników użyj `Player.GetUserId()` (wymaga uprawnienia `AccessUserIdentity`) lub po prostu `FileStorage`, które już przechowuje dane osobno dla każdego użytkownika.

## Testowanie [#test-it]

Użyj Build & Test w narzędziu budowania CCK. Tekst pierwszego węzła pojawia się znak po znaku. Naciśnij przycisk przejścia dalej raz, aby od razu wyświetlić całą kwestię, i jeszcze raz, aby przejść do następnej. W węźle z wyborem pojawiają się oba przyciski opcji i każdy prowadzi do przypisanego mu węzła. Jeśli przycisk niczego nie zmienia, sprawdź, czy jego indeks docelowy mieści się w zakresie tablicy.

## Walidator [#validator]

Wklej zawartość pliku `VisualNovel.cs` do [walidatora](../../validator.mdx) i wybierz kontekst **World**. Skrypt nie definiuje funkcji obsługi zdarzeń gry, ponieważ cały dialog przebiega lokalnie.

## Rozszerzenia [#extending-it]

| Rozszerzenie | Sposób realizacji |
| --- | --- |
| Dźwięk dla każdej kwestii | Dodaj pole typu `AudioClip` do `DialogNode` i odtwarzaj klip w `ShowNode`. |
| Portrety | Dodaj pole typu `Sprite` i podmieniaj grafikę w przeznaczonym do tego komponencie `UnityEngine.UI.Image`. |
| Zapis postępu | Zastosuj sposób zapisu z przykładu [gry typu idle](idle.md), aby zapamiętać ostatnio wyświetlony węzeł między sesjami. |
| Rozgałęzienia zależne od flag | Dodaj do stanu tablicę `bool[] flags` i uzależnij przejścia `goto` w `TakeChoice` od wartości flag. |
| Formatowanie tekstu | TMP obsługuje znaczniki wewnątrz tekstu, więc umieść `<color>` / `<b>` w treści węzła, aby sformatować poszczególne słowa. |

## Pełny kod źródłowy [#full-source]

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

## Powiązane strony [#related]

Strona [Przechowywanie plików](../../file-storage.md) przyda się przy dodawaniu zapisu postępu, a strona [Zdarzenia](../../events.md) zawiera wykaz zdarzeń, z których można korzystać zamiast korutyn.
