---
title: Visual novel i storyboard
description: Niewielki silnik visual novel do światów, w którym kwestie pojawiają się znak po znaku, a wybór jednej z dwóch opcji zmienia przebieg dialogu.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "5f00569b5a63"
---

To prosty silnik dialogów z rozgałęzieniami, przeznaczony do tworzenia visual novel lub storyboardów w świecie. Historię konfiguruje się w panelu Inspector jako tablicę struktur `DialogNode`. Każdy węzeł określa, kto mówi, jak brzmi kwestia i dokąd domyślnie prowadzi dialog, a także przechowuje tekst dwóch opcji z indeksami docelowych węzłów. Skrypt odsłania tekst znak po znaku, a po wyświetleniu całej kwestii pokazuje przycisk przejścia dalej lub panel z dwiema opcjami, zależnie od tego, czy bieżący węzeł przewiduje wybór. Całość działa lokalnie na scenie, bez zapisu danych i komunikacji sieciowej.

## Konfiguracja sceny [#scene-setup]

Utwórz w świecie obiekt z komponentem Canvas i umieść w nim elementy wymienione w tabeli.

| Element | Zastosowanie |
| --- | --- |
| `speakerLabel` (TMP) | Nazwa postaci, która mówi. |
| `textLabel` (TMP) | Tekst dialogu odsłaniany stopniowo. |
| `continuePanel` | Przycisk `Advance` (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | Dwa przyciski z etykietami `choiceALabel` i `choiceBLabel`, podpięte odpowiednio do `OnChoiceAClicked` i `OnChoiceBClicked`. |

Dodaj komponent `VisualNovel` do obiektu głównego świata i ułóż historię w tablicy `nodes[]` tego komponentu. W każdym węźle uzupełnij `speaker` i `text`, a następnie ustaw `nextDefault`, jeśli dialog ma przebiegać liniowo, lub pola `choiceA`, `choiceAGoto`, `choiceB` i `choiceBGoto`, jeśli ma się rozgałęziać.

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

Poniższe przykłady pokazują, jak wyglądają węzły po uzupełnieniu pól w panelu Inspector w Unity.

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

Jeśli kwestia nadal się odsłania, `OnAdvanceClicked` natychmiast wyświetla cały tekst, a jeśli jest już w pełni widoczna, przechodzi do węzła wskazanego przez `nextDefault`. Metody `OnChoiceAClicked` i `OnChoiceBClicked` przechodzą do węzłów o indeksach przypisanych do odpowiednich opcji. Wszystkie trzy metody są `public` i mają atrybut `[ExternallyVisible]`, ponieważ przyciski wywołują je przez UnityEvents.

Ponieważ struktura `DialogNode` zawiera ciągi znaków, generator kodu źródłowego CCK tworzy dla niej kod serializacji. Zadeklaruj ją jako `partial`, aby można było dołączyć wygenerowaną część.

Kod źródłowy znajduje się w pliku `examples/world/VisualNovel.cs`.

## Wskazówki i częste błędy [#tips-and-common-mistakes]

Przechowuj wszystkie kwestie w panelu Inspector w jednej tablicy `DialogNode[]`. Skrypt może wtedy korzystać z gotowych danych bez analizowania ich podczas działania i bez odczytu pliku przy każdym węźle. Dialog jest statycznym zasobem, a wczytywanie go przez `FileStorage` wymagałoby zgody użytkownika i wywołania hosta przy każdym odczycie.

Podczas odsłaniania tekstu skrypt od wartości `Time.time` odejmuje w `Update` zapamiętany czas rozpoczęcia `revealStartTime`, aby ustalić, ile znaków ma już pokazać. To operacja o niewielkim koszcie, a odchylenia czasu w trakcie sesji są bez znaczenia dla tempa wyświetlania tekstu. Skrypt nie może tu korzystać z korutyn Unity, ponieważ API WASM nie udostępnia `StartCoroutine`. W trakcie wyświetlania kolejnych znaków `Substring` alokuje jeden ciąg znaków na klatkę. Ten koszt jest do przyjęcia, ale unikaj dodatkowych alokacji ciągów znaków.

Oznacz `currentIndex` atrybutem `[WasmSerialized]`, aby na potrzeby testów móc wybrać węzeł początkowy w panelu Inspector. Przed przejściem do innego węzła sprawdź indeksy `nextDefault`, `choiceAGoto` i `choiceBGoto` względem `nodes.Length`, bo przy nieprawidłowym indeksie skrypt pominie przejście bez komunikatu.

Jeśli ścieżka dialogu zależy od użytkownika, pomiń `Player.GetUsername()` przy ustalaniu jego tożsamości, ponieważ nazwa użytkownika może się zmienić. Do zapisu postępu poszczególnych osób użyj `Player.GetUserId()`, które wymaga uprawnienia `AccessUserIdentity`, lub skorzystaj z `FileStorage`, które przechowuje dane osobno dla każdego użytkownika.

## Walidator [#validator]

Wklej zawartość pliku `VisualNovel.cs` do [walidatora](../../validator.mdx) i wybierz kontekst **World**. Ponieważ dialog działa w całości lokalnie, skrypt nie definiuje funkcji obsługi zdarzeń gry.

## Rozszerzenia [#extending-it]

| Rozszerzenie | Jak to zrobić |
| --- | --- |
| Dźwięk dla każdej kwestii | Dodaj pole `AudioClip` do `DialogNode` i odtwarzaj klip w `ShowNode`. |
| Portrety | Dodaj pole `Sprite` i podmieniaj grafikę w osobnym komponencie `UnityEngine.UI.Image`. |
| Zapis postępu | Użyj sposobu zapisu z [gry typu idle](idle.md), żeby pamiętać ostatni wyświetlony węzeł między sesjami. |
| Rozgałęzienia zależne od flag | Dodaj tablicę `bool[] flags` do stanu i uzależnij przejścia `goto` w `TakeChoice` od wartości flag. |
| Formatowanie tekstu | TMP obsługuje znaczniki osadzone w tekście. Użyj `<color>` lub `<b>` w tekście węzła, żeby wyróżnić wybrane słowa. |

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

Strona [Przechowywanie plików](../../file-storage.md) opisuje mechanizm przydatny przy zapisywaniu postępu, a dokumentacja [zdarzeń](../../events.md) wymienia zdarzenia, które można wykorzystać w miejsce korutyn.
