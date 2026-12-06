---
title: Визуальная новелла и раскадровка
description: Компактный движок визуальной новеллы для миров с посимвольным выводом текста и двумя вариантами выбора на каждой развилке.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "5f00569b5a63"
---

С помощью этого небольшого движка ветвящихся диалогов в мире можно сделать визуальную новеллу или раскадровку. Сюжет хранится в массиве структур `DialogNode`, который редактируется в окне Inspector. В каждом узле указаны имя говорящего, текст реплики, индекс следующего узла по умолчанию и два текстовых варианта выбора с индексами переходов. После посимвольного вывода реплики скрипт показывает панель с двумя вариантами, если в текущем узле задана развилка, или кнопку продолжения, если развилки нет. Весь диалог проходит локально в сцене, без обращения к хранилищу и без сетевого обмена.

## Настройка сцены [#scene-setup]

Создайте в мире Canvas и разместите на нём элементы из таблицы.

| Элемент | Назначение |
| --- | --- |
| `speakerLabel` (TMP) | Имя говорящего. |
| `textLabel` (TMP) | Текст реплики, который появляется постепенно. |
| `continuePanel` | Панель с кнопкой `Advance` (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | Панель с двумя кнопками. Их надписи заданы в `choiceALabel` и `choiceBLabel`, а сами кнопки привязаны к `OnChoiceAClicked` и `OnChoiceBClicked`. |

Разместите компонент `VisualNovel` на корневом объекте мира и опишите сюжет в его массиве `nodes[]`. Для каждого узла укажите `speaker` и `text`, затем заполните `nextDefault` для перехода к следующей реплике или `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto` для развилки.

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

В примере ниже показано, как заполнить поля нескольких узлов в окне Inspector редактора Unity.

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

При нажатии на кнопку продолжения `OnAdvanceClicked` сразу показывает реплику целиком, если она ещё выводится, или переходит к узлу из `nextDefault`, если вывод уже завершён. Методы `OnChoiceAClicked` и `OnChoiceBClicked` переводят диалог к узлу, на который указывает выбранный вариант. Все три метода объявлены с модификатором `public` и помечены атрибутом `[ExternallyVisible]`, поскольку кнопки вызывают их через события UnityEvent.

Так как в структуре `DialogNode` есть строковые поля, генератор кода CCK создаёт для неё код сериализации. Объявите структуру с модификатором `partial`, чтобы генератор мог дополнить её определение.

Исходный файл находится по пути `examples/world/VisualNovel.cs`.

## Рекомендации и типичные ошибки [#tips-and-common-mistakes]

Храните весь диалог в окне Inspector в одном массиве `DialogNode[]`, чтобы во время выполнения не разбирать данные и не читать файл при переходе к каждому узлу. Диалог здесь представляет собой статический ресурс, а его загрузка из `FileStorage` во время выполнения потребовала бы разрешения пользователя и вызова хоста при каждом чтении.

В `Update` скрипт определяет, сколько символов показать, по разнице между текущим `Time.time` и сохранённым `revealStartTime`. Расчёт требует мало ресурсов, а накопленная за сеанс погрешность несущественна для темпа вывода. Использовать корутины Unity здесь нельзя, поскольку для `StartCoroutine` нет привязки. Пока выводится текст, `Substring` создаёт по одной строке на кадр, что допустимо для этой задачи. Избегайте дополнительных выделений памяти под строки.

Благодаря атрибуту `[WasmSerialized]` значение `currentIndex` можно задать в окне Inspector, чтобы при проверке начинать с нужного узла. Перед переходом сверяйте индексы `nextDefault`, `choiceAGoto` и `choiceBGoto` с `nodes.Length`, поскольку при недопустимом индексе скрипт пропускает переход без сообщения об ошибке.

Если ветка сюжета зависит от пользователя, не полагайтесь на `Player.GetUsername()`, поскольку имя пользователя может измениться. Чтобы вести отдельные сохранения, используйте `Player.GetUserId()` (требуется разрешение `AccessUserIdentity`) или `FileStorage`, где данные уже разделены по пользователям.

## Валидатор [#validator]

Для проверки вставьте `VisualNovel.cs` в [валидатор](../../validator.mdx) и выберите контекст **World**. Поскольку весь диалог проходит локально, в скрипте нет обработчиков игровых событий.

## Варианты расширения [#extending-it]

| Что добавить | Как сделать |
| --- | --- |
| Озвучка реплик | Добавьте поле `AudioClip` в `DialogNode` и воспроизводите клип в `ShowNode`. |
| Портреты | Добавьте поле `Sprite` и подставляйте спрайт в отдельный `UnityEngine.UI.Image`. |
| Сохранение прогресса | Возьмите схему сохранения из [игры с пассивным накоплением ресурсов](idle.md), чтобы запоминать последний просмотренный узел между сеансами. |
| Развилки по флагам | Храните флаги в `bool[] flags` и добавьте условные переходы `goto` в `TakeChoice`. |
| Форматирование текста | В TMP можно ставить теги прямо в тексте узла. Используйте `<color>` / `<b>` для оформления отдельных слов. |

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

Описание [файлового хранилища](../../file-storage.md) пригодится при добавлении сохранения прогресса. События, которые можно использовать вместо корутин, перечислены на странице [«События»](../../events.md).
