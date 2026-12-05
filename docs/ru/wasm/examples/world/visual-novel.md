---
title: Визуальная новелла / раскадровка
description: Простой движок визуальной новеллы для миров. Текст появляется посимвольно, а на развилках игрок выбирает один из двух вариантов.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "5f00569b5a63"
---

Этот простой движок ветвящихся диалогов пригодится для визуальной новеллы или раскадровки в мире. Сюжет задан массивом структур `DialogNode`, который вы редактируете в Inspector. В каждом узле указаны говорящий, текст реплики, следующий узел по умолчанию и две строки с вариантами выбора и индексами перехода. Скрипт выводит текст посимвольно, после чего показывает кнопку продолжения или панель с двумя вариантами, если в текущем узле есть развилка. Всё происходит локально в сцене, без хранилища и сетевого обмена.

## Настройка сцены

Создайте в мире Canvas со следующими элементами.

| Элемент | Назначение |
| --- | --- |
| `speakerLabel` (TMP) | Имя говорящего. |
| `textLabel` (TMP) | Текст реплики, который появляется постепенно. |
| `continuePanel` | Панель с кнопкой `Advance` (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | Панель с двумя кнопками. Их надписи заданы в `choiceALabel` и `choiceBLabel`, а сами кнопки привязаны к `OnChoiceAClicked` и `OnChoiceBClicked`. |

Добавьте компонент `VisualNovel` на корневой объект мира и задайте сюжет в его массиве `nodes[]`. В каждом элементе заполните `speaker` и `text`. Для линейного продолжения задайте `nextDefault`, а для развилки заполните `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto`.

## Структура узла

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

Вот как можно заполнить несколько узлов в Inspector Unity.

```text
[0] speaker: "Narrator"  text: "You stand at a crossroads."  nextDefault: 1
[1] speaker: "Guide"     text: "Which way?"
    choiceA: "Left path"  choiceAGoto: 2
    choiceB: "Right path" choiceBGoto: 5
[2] speaker: "Narrator"  text: "You head left."  nextDefault: 3
...
```

## Как работает код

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

Если текст ещё появляется, `OnAdvanceClicked` сразу показывает его целиком. Если текст уже виден целиком, метод переходит к `nextDefault`. Методы `OnChoiceAClicked` и `OnChoiceBClicked` переходят к узлам с индексами выбранных вариантов. У всех трёх методов есть модификатор `public` и атрибут `[ExternallyVisible]`, поскольку кнопки вызывают их через UnityEvents.

Поскольку `DialogNode` содержит строки, генератор кода CCK создаёт для него код сериализации. Объявите структуру с модификатором `partial`, чтобы сгенерированный код дополнил её.

Исходный код в `examples/world/VisualNovel.cs`.

## Советы и частые ошибки

Храните весь диалог в Inspector в одном массиве `DialogNode[]`. Тогда во время выполнения не придётся разбирать данные или читать файл на каждом узле. Для загрузки из `FileStorage` понадобилось бы разрешение пользователя, а для каждого чтения пришлось бы вызывать хост. Текст диалога в этом примере представляет собой статический ресурс.

В `Update` скрипт вычисляет время, прошедшее с начала вывода текста, по разнице между `Time.time` и сохранённым `revealStartTime`. Вычисление обходится дёшево, а накопившаяся за сеанс погрешность не влияет заметно на скорость вывода. Корутины Unity здесь недоступны, поскольку у `StartCoroutine` нет привязки. Пока текст появляется, `Substring` создаёт одну строку на кадр. Это допустимо, но старайтесь не создавать дополнительные строки.

Атрибут `[WasmSerialized]` у `currentIndex` позволяет задать начальный узел в Inspector для проверки. Перед переходом сверяйте `nextDefault`, `choiceAGoto` и `choiceBGoto` с `nodes.Length`. При недопустимом индексе перехода не будет, и ошибки вы не увидите.

Если ветка сюжета зависит от пользователя, помните, что `Player.GetUsername()` возвращает имя, которое может измениться. Для отдельных сохранений пользователей используйте `Player.GetUserId()` (требуется разрешение `AccessUserIdentity`) или просто `FileStorage`, где данные и так хранятся отдельно для каждого пользователя.

## Валидатор

Вставьте `VisualNovel.cs` в [валидатор](../../validator.mdx) и выберите контекст **World**. Скрипт не определяет игровых событий, поскольку весь диалог идёт локально.

## Как расширить пример

| Что добавить | Как сделать |
| --- | --- |
| Озвучка реплик | Добавьте поле `AudioClip` в `DialogNode` и воспроизводите клип в `ShowNode`. |
| Портреты | Добавьте поле `Sprite` и подставляйте спрайт в отдельный `UnityEngine.UI.Image`. |
| Сохранение прогресса | Возьмите схему сохранения из [игры с пассивным накоплением ресурсов](idle.md), чтобы запоминать последний просмотренный узел между сеансами. |
| Развилки по флагам | Храните флаги в `bool[] flags` и добавьте условные переходы `goto` в `TakeChoice`. |
| Форматирование текста | В TMP можно ставить теги прямо в тексте узла. Используйте `<color>` / `<b>` для оформления отдельных слов. |

## Полный исходный код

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

## По теме

Если вы добавляете сохранение прогресса, обратитесь к странице [Файловое хранилище](../../file-storage.md). На странице [События](../../events.md) перечислены события, которые можно использовать вместо корутин.
