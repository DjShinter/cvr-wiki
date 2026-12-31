---
title: Визуальная новелла и раскадровка
description: Небольшой движок визуальной новеллы для миров с посимвольным выводом текста и двумя вариантами выбора на каждой развилке.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "31eecae3d807"
---

Этот небольшой движок ветвящихся диалогов подходит для визуальных новелл и раскадровок в мире. Сюжет задаётся в окне Inspector массивом структур `DialogNode`. В каждом узле есть имя говорящего, текст реплики, следующий узел по умолчанию и два варианта ответа с индексами переходов. Скрипт выводит текст по одному символу, а затем показывает кнопку продолжения или панель с двумя вариантами, если в текущем узле предусмотрен выбор. Всё происходит локально в сцене, без хранилища данных и сетевого обмена, поэтому каждый игрок читает историю в своём темпе. Скрипт рассчитан на мир, но все используемые функции доступны и в предметах.

## Настройка сцены [#scene-setup]

Создайте в мире Canvas со следующими элементами.

| Элемент | Назначение |
| --- | --- |
| `speakerLabel` (TMP) | Имя говорящего. |
| `textLabel` (TMP) | Текст диалога, который постепенно появляется на экране. |
| `continuePanel` | Кнопка продолжения `Advance` (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | Две кнопки с надписями `choiceALabel`, `choiceBLabel` и привязками к `OnChoiceAClicked` и `OnChoiceBClicked`. |

Настройте вызовы в списках On Click () кнопок, затем добавьте компонент `VisualNovel` на GameObject в мире. Перетащите в его поля надписи и панели, а сюжет задайте в массиве `Nodes`. Для каждой записи заполните `speaker` и `text`, а также `nextDefault` для последовательного продолжения диалога или `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto` для развилки.

## Структура узла [#shape]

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

Пример заполнения нескольких узлов в окне Inspector редактора Unity:

```text
[0] speaker: "Narrator"  text: "You stand at a crossroads."  nextDefault: 1
[1] speaker: "Guide"     text: "Which way?"
    choiceA: "Left path"  choiceAGoto: 2
    choiceB: "Right path" choiceBGoto: 5
[2] speaker: "Narrator"  text: "You head left."  nextDefault: 3
...
```

## Ключевые фрагменты кода [#code-highlights]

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

Если текст ещё выводится, `OnAdvanceClicked` сразу показывает его целиком. Если реплика уже выведена, метод переходит к узлу из `nextDefault`. Методы `OnChoiceAClicked` и `OnChoiceBClicked` переходят к узлу по индексу выбранного варианта. У всех трёх методов есть модификатор `public` и атрибут `[ExternallyVisible]`, поскольку кнопки вызывают их через события UnityEvent.

CCK генерирует код сохранения значений `DialogNode` из окна Inspector, поэтому объявите структуру с модификатором `partial`, как и сам компонент WASM. Без `partial` скрипт скомпилируется, но код сохранения структуры не будет создан. Как только в массиве `Nodes` появится запись, сборка в CCK прервётся с исключением `InvalidCastException` при сохранении значений из окна Inspector.

Скрипт также можно скачать по ссылке [/assets/examples/world/VisualNovel.cs](/assets/examples/world/VisualNovel.cs).

## Рекомендации и типичные ошибки [#tips-and-common-mistakes]

Храните весь диалог в окне Inspector в одном массиве `DialogNode[]`. Тогда во время выполнения не потребуется разбирать данные или читать файл для каждого узла. Загрузка диалога из `FileStorage` во время выполнения потребовала бы разрешения игрока и чтения файла для каждого узла, хотя диалог представляет собой статический ресурс.

Темп посимвольного вывода определяется по разнице значений `Time.time`: в `Update` скрипт вычитает из текущего времени сохранённое `revealStartTime`. Такой расчёт требует мало ресурсов, а накопленная за сеанс погрешность для вывода текста несущественна. Корутины Unity здесь использовать нельзя, поскольку `StartCoroutine` недоступен скриптам. Во время вывода текста `Substring` выделяет память под строку один раз за кадр. Для этой задачи это допустимо, но избегайте дополнительных выделений памяти под строки.

Чтобы при тестировании выбирать начальный узел в окне Inspector, объявите `currentIndex` с атрибутом `[SerializeField]`. В примере указан атрибут `[WasmSerialized]`, с которым Unity не показывает поле, поэтому история всегда начинается с узла 0. Перед переходом сверяйте `nextDefault`, `choiceAGoto` и `choiceBGoto` с `nodes.Length`, поскольку при недопустимом индексе переход не происходит и сообщения об ошибке нет.

Если выбор ветки сюжета зависит от конкретного пользователя, не используйте `Player.GetUsername()`: имя пользователя может измениться. Для индивидуальных сохранений используйте `Player.GetUserId()` (требуется разрешение `AccessUserIdentity`) или просто `FileStorage`, в котором данные уже разделены по пользователям.

## Проверка работы [#test-it]

Запустите Build & Test в окне сборки CCK. Текст первого узла начнёт появляться по одному символу. Нажмите кнопку продолжения один раз, чтобы сразу вывести реплику целиком, затем ещё раз, чтобы перейти дальше. В узле с развилкой появятся обе кнопки выбора, каждая из которых ведёт к своему узлу. Если кнопка ничего не делает, проверьте, что индекс перехода находится в пределах массива.

## Валидатор [#validator]

Вставьте `VisualNovel.cs` в [валидатор](../../validator.mdx) и выберите контекст **World**. В скрипте нет обработчиков игровых событий, поскольку диалог полностью локален.

## Варианты расширения [#extending-it]

| Что добавить | Как сделать |
| --- | --- |
| Озвучивание реплик | Добавьте поле `AudioClip` в `DialogNode` и воспроизводите клип в `ShowNode`. |
| Портреты | Добавьте поле `Sprite` и подставляйте спрайт в отдельный компонент `UnityEngine.UI.Image`. |
| Сохранение прогресса | Используйте схему сохранения из [игры с пассивным накоплением ресурсов](idle.md), чтобы запоминать последний просмотренный узел между сеансами. |
| Развилки по флагам | Храните состояние флагов в `bool[] flags` и добавьте условные переходы `goto` в `TakeChoice`. |
| Форматированный текст | TMP поддерживает встроенные теги. Добавляйте в текст узла `<color>` / `<b>`, чтобы оформлять отдельные слова. |

## Полный исходный код [#full-source]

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

## См. также [#related]

При добавлении сохранения прогресса пригодится описание [файлового хранилища](../../file-storage.md). На странице [«События»](../../events.md) перечислены события, которые можно использовать вместо корутин.
