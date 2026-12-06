---
title: Сборки Release для CCK 4.0.0
description: История сборок CCK с WASM от 4.0.0 Release-WASM.28 до Release-WASM.34.
tags: [wasm, changelog, history]
sourceHash: "e03ccdc838fc"
---

В журнале собраны сборки CCK 4.0.0 с обозначением `Release-WASM.N`. Главное изменение этого периода вышло в Release-WASM.32, когда переработали сериализатор.

## 4.0.0-Release-WASM.28 [#400-release-wasm28]

Это первая сборка, выпущенная под именем `CCK_4.0.0_Release-WASM.28.unitypackage`, без префикса `Preview.N`. Ветка и идентификатор сборки в объявлении не указаны.

**Сообщение разработчиков.** По сообщениям об исключениях теперь должно быть проще найти причину ошибки. Каждое исключение оборачивается в `ScriptException` с более информативным представлением через `ToString`. В вывод попадают путь к исходному файлу, номер строки, строка кода, вызвавшая исключение, и трассировка с деталями по каждому кадру стека.

```text
KeyNotFoundException: Given key was not present in the dictionary
  at Namespace.Script.DoUpdate (C:/Projects/Game/Assets/Script.cs:45)
    'int value = dict[key];'
  at Namespace.Script.Update (C:/Projects/Game/Assets/Script.cs:23)
    'DoUpdate();'
```

**[проверено]** При сравнении пакетов `CCK_4.0.0_Preview.27-WASM.27.unitypackage` и `CCK_4.0.0_Release-WASM.28.unitypackage` единственное существенное изменение в исходном коде CCK найдено в `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.65";
+ private const string CCKWasmModuleVersion = "0.0.66";
```

Изменение в CCK сводится к фиксации новой версии модуля среды выполнения. Обёртка исключений реализована в модуле WASM, который скачивается автоматически (`%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`), поэтому в исходном коде пакета CCK класса `ScriptException` нет.

Все прочие различия в хешах, в том числе у примерно 194 файлов `*Links` и у `RegisterLinks.TMPro`, возникли при повторной генерации привязок. Построчное сравнение с WASM.27 показывает, что изменились только метаданные файлов. В обоих пакетах по 1135 записей, без добавлений и удалений.

**[вне объявления]** После `CCK_4.0.0_Preview.27-WASM.27.unitypackage` пакет выпустили под именем `CCK_4.0.0_Release-WASM.28.unitypackage`. Смену схемы именования в объявлении не упомянули, хотя это первая сборка в архиве без префикса `Preview.N`.

## 4.0.0-Release-WASM.29 [#400-release-wasm29]

Сборку опубликовал Exterrata 2026-05-12. В публикации нет сведений о ветке и идентификаторе сборки.

**Сообщение разработчиков.** Исправлен сбой, который возникал при обработке исключений в проектах с большим объёмом кода.

Исправление дополняет изменения в `ScriptException` из WASM.28. На крупных модулях WASM новая обёртка исключений давала сбой.

**[проверено]** В пакетах `CCK_4.0.0_Release-WASM.28.unitypackage` и `CCK_4.0.0_Release-WASM.29.unitypackage` различается только файл `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.66";
+ private const string CCKWasmModuleVersion = "0.0.67";
```

На этот раз повторная генерация не затронула **ни одного** файла `*Links`. Набор привязок побайтово совпадает с WASM.28, что видно, например, по хешу `AnimatorLinks`. В обоих пакетах по 1135 записей, без добавленных и удалённых файлов. Исправление целиком реализовано в модуле среды выполнения версии `0.0.67`, которую теперь фиксирует CCK.

## 4.0.0-Release-WASM.30 [#400-release-wasm30]

Сборку опубликовал Exterrata 2026-05-12, примерно через три часа после WASM.29. В публикации нет сведений о ветке и идентификаторе сборки.

**Сообщение разработчиков.** Устранён ряд ошибок при работе с математическими типами Unity.

Исправление касается типов `Unity.Mathematics` (`float3`, `quaternion` и других), которые вошли в модуль ещё в Preview.16-WASM.19. Их маршалинг между модулем WASM и хостом перестал работать корректно.

**[проверено]** При переходе от `CCK_4.0.0_Release-WASM.29.unitypackage` к `CCK_4.0.0_Release-WASM.30.unitypackage`, как и от .28 к .29, изменился только `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.67";
+ private const string CCKWasmModuleVersion = "0.0.68";
```

Привязки заново не генерировались, файлы не добавлялись и не удалялись. В пакете по-прежнему 1135 записей, а само исправление входит в модуль среды выполнения версии `0.0.68`.

**[по результатам сравнения]** В WASM.28, .29 и .30 менялась только версия модуля среды выполнения (последовательно `0.0.66`, `0.0.67` и `0.0.68`). В исходном коде CCK это отражалось только в строке, которая фиксирует версию. Поэтому [каталог привязок](/wasm/api/bindings-surface/) для WASM.28 также описывает .29 и .30. Впервые после .28 доступный API изменился в WASM.31.

## 4.0.0-Release-WASM.31 [#400-release-wasm31]

NotAKid опубликовал сборку из ветки `feature_wasm` с идентификатором **23402374**.

**Сообщение разработчиков.** Появились привязки для типов `UnityEngine.JointSpring`, `UnityEngine.WheelFrictionCurve` и `UnityEngine.WheelCollider`, а также для атрибута `UnityEngine.RequireComponent`. После переработки перенастройка событий Unity корректно обрабатывает свойства самого целевого компонента `Behaviour`. На практике это имело значение только для свойства `enabled`. Для ряда неподдерживаемых событий перенастройка теперь не выполняется, что позволяет избежать нерабочих связей.

**[проверено]** Сравнение `CCK_4.0.0_Release-WASM.30.unitypackage` и `CCK_4.0.0_Release-WASM.31.unitypackage` показало, что в пакет вошли **3 новых файла**.

| Файл | Примечания |
| --- | --- |
| `JointSpringLinks` | Сгенерирован автоматически. Регистрируется через `JointSpringLink.BindFunctions` в `RegisterLinks.UnityEngine`. |
| `WheelColliderLinksManual` | Написан вручную. В нём же находится привязка для `WheelFrictionCurve`, поэтому отдельного файла для `WheelFrictionCurve` нет. |
| `WheelHitLinksManual` | Написан вручную. Содержит привязку для структуры, которую возвращает `WheelCollider.GetGroundHit`. Её **не упомянули** в сообщении разработчиков, но она вошла в сборку. |

Три файла дают **4** новых типа в доступном API (`JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit`), так что в [каталоге привязок](/wasm/api/bindings-surface/) теперь 289 типов вместо 285.

**Помимо повторной генерации привязок, изменился и исходный код.** За переработку перенастройки событий отвечает `WasmBuildProcessor`, а изменения в `BindingManager`, `TypeMap` и `WasmAccessManager` касаются регистрации новых типов и атрибута `RequireComponent` и доступа к ним. Изменились также `RegisterLinks.UnityEngine` и `RegisterLinks.CVR`. В CCK появился компонент `ABI.CCK.Components.CVRWheelController` в `Assembly-CSharp.dll`, который использует `WheelFrictionCurve`.

При добавлении типов их идентификаторы сдвигаются, поэтому генератор заново создал 126 файлов `*Links`. Из пакета ничего не удаляли, а число записей выросло с 1135 до 1138. CCK перешёл с версии модуля среды выполнения `0.0.68` на **`0.0.71`**, пропустив внутренние версии `0.0.69` и `0.0.70`.

**[по результатам сравнения]** Привязки для `WheelCollider` и `WheelHit` реализованы через **написанные вручную** заглушки (`*LinksManual`), как и для `Debug`, `GameObject`, `GraphicsBuffer` и `Object`. Генератор кода не может создать эти привязки автоматически. Например, у WheelCollider есть перегрузки и методы с параметрами `out`, в том числе `GetGroundHit(out WheelHit)`. Атрибут `RequireComponent` теперь учитывается при проверке обязательных компонентов во время сборки. Список доступных для вызова типов этот атрибут не включает.

## 4.0.0-Release-WASM.32 [#400-release-wasm32]

В объявлении не указан `Build ID`. Точный текст сообщения разработчиков не сохранился, поэтому изменения восстановлены по сравнению пакета с WASM.31.

**Полный список изменений** получен при сравнении `CCK_4.0.0_Release-WASM.31.unitypackage` и `CCK_4.0.0_Release-WASM.32.unitypackage`.

**Базовая версия CCK обновилась с `4.0.0` до `4.0.1`.** Новая версия указана в `CVRCommon`.

```diff
- public const string BaseVersion = "4.0.0";
- public const string ReleaseType = ReleaseTypes.Release /*+ ".26"*/;
+ public const string BaseVersion = "4.0.1";
+ public const string ReleaseType = ReleaseTypes.Release;
+ public const int PreviewNumber = 1;
```

Вместо статического свойства `CCK_UNITYPACKAGE_NAME` теперь используется метод `GetUnityPackageName(bool isWasm = false)`. Он добавляет суффикс `_WASM`, когда его вызывают инструменты WASM, и суффикс `.<PreviewNumber>` для выпусков типа `Preview`. Поэтому **следующая предварительная сборка** может получить имя `CCK_WASM_4.0.1_Preview.1.unitypackage` вместо прежней схемы `CCK_4.0.0_Preview.N-WASM.M.unitypackage`. Для текущих сборок типа `Release` сохраняется формат имени `CCK_4.0.0_Release-WASM.<n>.unitypackage`, поскольку условие `ReleaseType == Release` выбирает вариант без номера предварительной сборки.

**В `WasmSerializer` изменили проверку на null.** Сериализатор теперь учитывает правила Unity при сравнении с null и обрабатывает поля объектных типов следующим образом.

```csharp
bool isNull = obj is UnityEngine.Object unityObj ? unityObj == null : obj == null;
data.AddRange(BitConverter.GetBytes(isNull));
if (isNull) return;
```

Здесь используется `return`, который в WASM.33 заменили на `continue`. Раньше сериализатор приводил значение напрямую к `UnityEngine.Object` и проверял `obj == null`. Из-за этого ссылка Unity на уничтоженный объект могла незаметно пройти через сериализацию.

**Изменилась структура `WasmSerializedObject`** (около 40 строк различий). Теперь сериализованный объект хранит ссылки в обёртках, как видно из следующего изменения обработчика сборки.

**В `WasmBuildProcessor` изменился способ переназначения ссылок.** В элементах `serializedObject.references[i]` ссылка теперь хранится в свойстве `.Value` обёртки. Код заменяет её следующим образом.

```diff
- Object reference = serializedObject.references[i];
- if (reference is WasmBehaviour && replacementMap.TryGetValue(reference.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
-     serializedObject.references[i] = runtimeBehaviour.Item2;
+ object reference = serializedObject.references[i].Value;
+ if (reference is WasmBehaviour b && replacementMap.TryGetValue(b.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
+     serializedObject.references[i].Value = runtimeBehaviour.Item2;
```

Приведение теперь выполняется к более общему типу `object`, идентификатор экземпляра берётся из найденного `WasmBehaviour b`, а новая ссылка записывается через `.Value`. Среде выполнения, которая загружает сериализованный объект, тоже нужно обращаться к `.Value` при чтении этого поля.

**Исправлена подпись пункта меню для `CVRLineRendererHelper`.**

```diff
- [AddComponentMenu("ChilloutVR/CVR Leg")]
+ [AddComponentMenu("ChilloutVR/CVR Line Renderer Helper")]
```

Ошибочная подпись осталась в одном из предыдущих выпусков после копирования из `CVRLeg`.

В выпуске обновился **`WasmSourceGenerator.dll`**. Это двоичный файл, поэтому построчное сравнение невозможно. Вероятно, генератор адаптировали к обёртке со свойством `.Value` и изменениям сериализатора.

Хеши файлов `RegisterLinks.UnityEngine`, `RegisterLinks.CVR`, `TypeMap`, `WheelColliderLinksManual`, `WheelHitLinksManual`, `CVRParameterStream` и `CCK_CVRParameterStreamEditorEntries` различаются из-за повторной генерации. Построчное сравнение показывает, что содержимое совпадает.

CCK перешёл с версии модуля среды выполнения `0.0.71` на **`0.0.72`**, на этот раз без пропуска версий. Заново сгенерировано 127 файлов `*Links`. В пакете по-прежнему 1138 записей, без добавлений и удалений.

**[по результатам сравнения]** Ни один файл `*Links` не добавлен и не удалён, поэтому доступный API совпадает с WASM.31. [Каталог привязок](/wasm/api/bindings-surface/) для той сборки по-прежнему описывает все 289 доступных типов.

## 4.0.0-Release-WASM.33 [#400-release-wasm33]

В этой сборке исправлены ошибки WASM.32. В объявлении нет `Build ID`, а точный текст сообщения разработчиков не сохранился.

При построчном сравнении пакетов выявлены следующие изменения в двух файлах.

**Исправление в `WasmSerializer` с заменой `return` на `continue`.** В WASM.32 при проверке на null внутри циклов сериализации массивов и списков выполнялся `return`, который досрочно завершал сериализацию.

```diff
- if (isNull) return;
- if (element == null) return;
+ if (isNull) continue;
+ if (element == null) continue;
```

Из-за `return` первый элемент со значением null прерывал *всю* сериализацию списка, и ни один из следующих элементов не записывался. Если в сохраняемом массиве встречался элемент со значением null, запись обрывалась на нём без предупреждения. Теперь `continue` пропускает только этот элемент. **Для пользователей это самое заметное изменение в .32 и .33.** Если после обновления до .32 в сохранённых данных пропадали элементы, причиной была эта ошибка.

**В `WasmBuildProcessor` добавлена предварительная сериализация компонентов WASM.** Прежде обработчик сериализовал компонент на месте для каждой цели.

```csharp
// Pass eventContext to serializer
dst.serializationData = WasmSerializer.SerializeBehaviour(src as IWasmSerialized, eventContext);
```

Теперь обработчик заранее сохраняет результат сериализации каждого компонента и обращается к нему по идентификатору экземпляра.

```csharp
Dictionary<int, WasmSerializedObject> serializedData = new();
foreach (WasmBehaviour behaviour in GetAllComponents<WasmBehaviour>())
    serializedData[behaviour.GetInstanceID()] = WasmSerializer.SerializeBehaviour(behaviour as IWasmSerialized, eventContext);
...
dst.serializationData = serializedData[src.GetInstanceID()];
```

Повторное использование результата позволяет сериализовать каждый компонент WASM ровно один раз. Это сокращает объём работы и исключает расхождения между целями, если состояние сериализатора недетерминировано.

**[проверено]** CCK по-прежнему фиксирует версию модуля среды выполнения **`0.0.72`**. Код `WasmBuildUtility` не изменился. Исправления в WASM.33 затрагивают только редакторскую часть CCK, поэтому для них не требуется новая сборка модуля среды выполнения.

**[по результатам сравнения]** Доступный API совпадает с WASM.31 и .32, поэтому сведения в каталоге привязок по-прежнему актуальны.

## 4.0.0-Release-WASM.34 [#400-release-wasm34]

Сборку опубликовал Exterrata 2026-06-13 без указания её идентификатора.

**Сообщение разработчиков.** В этой сборке исправлена сериализация `UnityEngine.AnimationCurve`. Изменение нарушает совместимость, поэтому весь контент с WASM нужно пересобрать.

В пакете изменены два файла.

**[проверено]** **Ссылки на `AnimationCurve` и `Gradient` теперь сериализуются корректно.** У `WasmSerializedObject.ReferenceEntry` появились отдельные поля с атрибутом `[SerializeField]` для `AnimationCurve` и `Gradient`, а также два новых значения `ReferenceKind`. Раньше эти ссылки попадали в поле управляемого объекта с атрибутом `[SerializeReference]`, через которое Unity не сохраняет данные этих типов. В комментарии к коду это названо «ещё несколькими особыми случаями Unity». Исправление устраняет ошибку, из-за которой поля кривых анимации или градиентов в компоненте `WasmBehaviour` в игре оказывались пустыми.

CCK перешёл с версии модуля среды выполнения `0.0.72` на **`0.0.73`**.
