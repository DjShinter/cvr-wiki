---
title: Сборки выпуска 4.0.0
description: Сборки CCK с WASM от 4.0.0 Release-WASM.28 до Release-WASM.34.
tags: [wasm, changelog, history]
sourceHash: "e03ccdc838fc"
---

Здесь собраны сборки `Release-WASM.N` для CCK 4.0.0. Самое заметное изменение в этом ряду вышло в Release-WASM.32, где переработали сериализатор.

## 4.0.0-Release-WASM.28

Первая сборка, вышедшая под именем `CCK_4.0.0_Release-WASM.28.unitypackage` без префикса `Preview.N`. В объявлении не указали ветку и идентификатор сборки.

**Сообщение разработчиков.** Сообщения об исключениях теперь должны стать понятнее. Все исключения оборачиваются в `ScriptException` с более информативным `ToString`. В выводе теперь есть путь к исходному файлу, номер строки, сама строка кода и стек вызовов с деталями по каждому кадру стека.

```text
KeyNotFoundException: Given key was not present in the dictionary
  at Namespace.Script.DoUpdate (C:/Projects/Game/Assets/Script.cs:45)
    'int value = dict[key];'
  at Namespace.Script.Update (C:/Projects/Game/Assets/Script.cs:23)
    'DoUpdate();'
```

**[проверено]** Сравнение `CCK_4.0.0_Preview.27-WASM.27.unitypackage` и `CCK_4.0.0_Release-WASM.28.unitypackage` показало одно существенное изменение в исходном коде CCK. Оно находится в `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.65";
+ private const string CCKWasmModuleVersion = "0.0.66";
```

В CCK только закрепили новую версию модуля среды выполнения. Сама обработка исключений находится в автоматически скачиваемом модуле WASM (`%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`), поэтому в исходном коде пакета класса `ScriptException` нет.

Остальные расхождения хешей (около 194 файлов `*Links` и `RegisterLinks.TMPro`) возникли при повторной генерации привязок. Построчное сравнение с WASM.27 показывает, что изменились только метаданные файлов. Между WASM.27 и WASM.28 файлы не добавлялись и не удалялись. В обоих пакетах по 1135 записей.

**[вне объявления]** Схема имён пакетов сменилась с `CCK_4.0.0_Preview.27-WASM.27.unitypackage` на `CCK_4.0.0_Release-WASM.28.unitypackage`. В объявлении эту смену не отметили, но в архиве это первая сборка без префикса `Preview.N`.

## 4.0.0-Release-WASM.29

Exterrata опубликовал сборку 2026-05-12. Ветку и идентификатор сборки не указал.

**Сообщение разработчиков.** Исправили сбой обработки исключений в проектах с большим объёмом кода.

Это продолжение работы над `ScriptException` из WASM.28. Новая обёртка исключений давала сбой в крупных модулях WASM.

**[проверено]** При сравнении `CCK_4.0.0_Release-WASM.28.unitypackage` и `CCK_4.0.0_Release-WASM.29.unitypackage` разница нашлась только в `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.66";
+ private const string CCKWasmModuleVersion = "0.0.67";
```

На этот раз **ни один** файл `*Links` не сгенерировали заново. Доступный API побайтово совпадает с WASM.28. Например, хеш `AnimatorLinks` остался прежним. Добавлено 0 файлов, удалено 0. В обоих пакетах по 1135 записей. Исправление целиком находится в модуле среды выполнения `0.0.67`, версию которого закрепили в CCK.

## 4.0.0-Release-WASM.30

Exterrata опубликовал сборку 2026-05-12, примерно через три часа после WASM.29. Ветку и идентификатор сборки не указал.

**Сообщение разработчиков.** Исправили множество ошибок в работе математических типов Unity.

Речь о типах `Unity.Mathematics` (`float3`, `quaternion` и других), которые добавили в модуль ещё в Preview.16-WASM.19. Их маршалинг между модулем WASM и хостом перестал работать как следует.

**[проверено]** Сравнение `CCK_4.0.0_Release-WASM.29.unitypackage` и `CCK_4.0.0_Release-WASM.30.unitypackage` дало тот же результат, что и сравнение .28 с .29. Изменился только `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.67";
+ private const string CCKWasmModuleVersion = "0.0.68";
```

Повторной генерации привязок не было. Добавлено и удалено по 0 файлов, всего 1135 записей. Исправление находится в модуле среды выполнения `0.0.68`.

**[по результатам сравнения]** В WASM.28, .29 и .30 обновлялась только версия модуля среды выполнения (`0.0.66`, затем `0.0.67`, затем `0.0.68`). В исходном коде пакета CCK менялась лишь строка с закреплённой версией, поэтому [каталог привязок](/wasm/api/bindings-surface/) для WASM.28 подходит и для .29, и для .30. Следующей сборкой после .28, в которой изменился доступный API, стала WASM.31.

## 4.0.0-Release-WASM.31

Ветка `feature_wasm`, идентификатор сборки **23402374**. Сборку опубликовал NotAKid.

**Сообщение разработчиков.** Добавили привязки для типов `UnityEngine.JointSpring`, `UnityEngine.WheelFrictionCurve` и `UnityEngine.WheelCollider`, а также для атрибута `UnityEngine.RequireComponent`. Перенастройку событий Unity переделали, чтобы правильно обрабатывать свойства, которые находятся на самом целевом `Behaviour`. На практике это было важно только для `enabled`. Некоторые неподдерживаемые события теперь ничего не делают, поскольку для них больше не создаются нерабочие привязки.

**[проверено]** При сравнении `CCK_4.0.0_Release-WASM.30.unitypackage` и `CCK_4.0.0_Release-WASM.31.unitypackage` нашлись **3 новых файла**.

| Файл | Примечания |
| --- | --- |
| `JointSpringLinks` | Сгенерирован автоматически. Регистрируется через `JointSpringLink.BindFunctions` в `RegisterLinks.UnityEngine`. |
| `WheelColliderLinksManual` | Написан вручную. В нём же находится привязка для `WheelFrictionCurve`, поэтому отдельного файла для `WheelFrictionCurve` нет. |
| `WheelHitLinksManual` | Написан вручную. Содержит привязку для структуры, которую возвращает `WheelCollider.GetGroundHit`. Её **не упомянули** в сообщении разработчиков, но она вошла в сборку. |

Доступный API пополнился **4** типами (`JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit`). В [каталоге привязок](/wasm/api/bindings-surface/) теперь 289 типов вместо 285.

**Помимо повторной генерации, изменился исходный код** `WasmBuildProcessor` (перенастройка событий), `BindingManager`, `TypeMap` и `WasmAccessManager` (регистрация новых типов и атрибута `RequireComponent` и доступ к ним), а также `RegisterLinks.UnityEngine` и `RegisterLinks.CVR`. Появился компонент CCK `ABI.CCK.Components.CVRWheelController` в `Assembly-CSharp.dll`, который использует `WheelFrictionCurve`.

Заново сгенерировали 126 файлов `*Links`. Когда добавляются типы, их идентификаторы сдвигаются и генератор заново создаёт привязки. Файлы не удалялись. Число записей выросло с 1135 до 1138. Закреплённую версию модуля среды выполнения подняли с `0.0.68` до **`0.0.71`**. Версии `0.0.69` и `0.0.70` были внутренними.

**[по результатам сравнения]** Для `WheelCollider` и `WheelHit` используются **написанные вручную** обёртки (`*LinksManual`), как и для `Debug`, `GameObject`, `GraphicsBuffer` и `Object`. Генератор кода не умеет создавать для них привязки автоматически. У WheelCollider есть перегрузки и методы с параметрами `out`, например `GetGroundHit(out WheelHit)`. При проверке обязательных компонентов во время сборки теперь учитывается атрибут `RequireComponent`. В список типов, доступных для вызова, он не входит.

## 4.0.0-Release-WASM.32

В объявлении не указали `Build ID`. Сообщение разработчиков дословно не сохранилось. Этот раздел восстановлен по сравнению пакета с WASM.31.

**Изменения по результатам сравнения** `CCK_4.0.0_Release-WASM.31.unitypackage` и `CCK_4.0.0_Release-WASM.32.unitypackage` (полный список).

**Базовая версия CCK изменилась с `4.0.0` на `4.0.1`.** Изменение в `CVRCommon`.

```diff
- public const string BaseVersion = "4.0.0";
- public const string ReleaseType = ReleaseTypes.Release /*+ ".26"*/;
+ public const string BaseVersion = "4.0.1";
+ public const string ReleaseType = ReleaseTypes.Release;
+ public const int PreviewNumber = 1;
```

Статическое свойство `CCK_UNITYPACKAGE_NAME` заменили методом `GetUnityPackageName(bool isWasm = false)`. Он добавляет суффикс `_WASM` при вызове из инструментов WASM и суффикс `.<PreviewNumber>` для выпусков типа `Preview`. Поэтому **следующая предварительная сборка** может выйти под именем `CCK_WASM_4.0.1_Preview.1.unitypackage`, тогда как прежние назывались по схеме `CCK_4.0.0_Preview.N-WASM.M.unitypackage`. Текущие сборки `Release` сохраняют имя `CCK_4.0.0_Release-WASM.<n>.unitypackage`, потому что при `ReleaseType == Release` выбирается вариант без номера предварительной сборки.

**Переписали `WasmSerializer`** с учётом того, как Unity сравнивает объекты с null. Теперь поля объектных типов обрабатываются так.

```csharp
bool isNull = obj is UnityEngine.Object unityObj ? unityObj == null : obj == null;
data.AddRange(BitConverter.GetBytes(isNull));
if (isNull) return;
```

(Обратите внимание на `return`. В WASM.33 его заменили на `continue`.) Прежняя реализация напрямую приводила значение к `UnityEngine.Object` и проверяла `obj == null`. При этом ссылка Unity на уничтоженный объект могла незаметно пройти через сериализацию как ненулевая.

**Изменилась структура `WasmSerializedObject`** (около 40 строк различий). Ссылки теперь хранятся в обёртках. Это видно в следующем изменении обработчика сборки.

**Переназначение ссылок в `WasmBuildProcessor`.** Элементы массива `serializedObject.references[i]` теперь обёрнуты и имеют свойство `.Value`. Код замены ссылок изменился так.

```diff
- Object reference = serializedObject.references[i];
- if (reference is WasmBehaviour && replacementMap.TryGetValue(reference.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
-     serializedObject.references[i] = runtimeBehaviour.Item2;
+ object reference = serializedObject.references[i].Value;
+ if (reference is WasmBehaviour b && replacementMap.TryGetValue(b.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
+     serializedObject.references[i].Value = runtimeBehaviour.Item2;
```

Тип ссылки расширили до `object`. Идентификатор экземпляра читается из найденного `WasmBehaviour b`, а присваивание идёт через `.Value`. Среда выполнения, которая загружает сериализованный объект, тоже должна читать значение через `.Value`.

**Исправили название пункта меню для `CVRLineRendererHelper`.**

```diff
- [AddComponentMenu("ChilloutVR/CVR Leg")]
+ [AddComponentMenu("ChilloutVR/CVR Line Renderer Helper")]
```

В одном из предыдущих выпусков в меню по ошибке оставили название, скопированное из `CVRLeg`.

Обновили **`WasmSourceGenerator.dll`**. Это двоичный файл, поэтому построчно сравнить его нельзя. Вероятно, обновление учитывает новую обёртку с `.Value` и изменения сериализатора.

Хеши следующих файлов различаются, но их строки совпадают. Разница возникла при повторной генерации: `RegisterLinks.UnityEngine`, `RegisterLinks.CVR`, `TypeMap`, `WheelColliderLinksManual`, `WheelHitLinksManual`, `CVRParameterStream`, `CCK_CVRParameterStreamEditorEntries`.

Закреплённую версию модуля среды выполнения подняли с `0.0.71` до **`0.0.72`**, на этот раз на один шаг. Заново сгенерировали 127 файлов `*Links`. Добавлено 0 файлов, удалено 0. Число записей осталось прежним, 1138.

**[по результатам сравнения]** Доступный API остался таким же, как в WASM.31. Файлы `*Links` не добавляли и не удаляли. [Каталог привязок](/wasm/api/bindings-surface/) для WASM.31 (289 типов) по-прежнему актуален.

## 4.0.0-Release-WASM.33

Исправление для WASM.32. В объявлении не указали `Build ID`. Сообщение разработчиков дословно не сохранилось.

**Изменения по результатам построчного сравнения** двух файлов.

**В `WasmSerializer` заменили `return` на `continue`.** В WASM.32 при обработке null внутри цикла сериализации массивов и списков выполнялся `return`.

```diff
- if (isNull) return;
- if (element == null) return;
+ if (isNull) continue;
+ if (element == null) continue;
```

Из-за `return` первый элемент со значением null прерывал *всю* сериализацию списка. Следующие элементы пропадали без предупреждения. Если в массиве сохраняемых данных встречался null, данные обрезались на этом месте. Теперь `continue` пропускает только текущий элемент. **Это самое заметное изменение для пользователей** в .32 и .33. Если после обновления до .32 из сохранённых данных пропадали элементы, причиной была эта ошибка.

**`WasmBuildProcessor` сериализует каждый компонент поведения заранее и затем берёт готовый результат.** Раньше при обработке каждой цели выполнялся такой код.

```csharp
// Pass eventContext to serializer
dst.serializationData = WasmSerializer.SerializeBehaviour(src as IWasmSerialized, eventContext);
```

Теперь используется такой код.

```csharp
Dictionary<int, WasmSerializedObject> serializedData = new();
foreach (WasmBehaviour behaviour in GetAllComponents<WasmBehaviour>())
    serializedData[behaviour.GetInstanceID()] = WasmSerializer.SerializeBehaviour(behaviour as IWasmSerialized, eventContext);
...
dst.serializationData = serializedData[src.GetInstanceID()];
```

Каждый компонент поведения сериализуется ровно один раз, и результат используется повторно. Это убирает лишнюю работу и исключает расхождения между целями, если состояние сериализатора меняется непредсказуемо.

**[проверено]** Закреплённая версия модуля среды выполнения **осталась `0.0.72`**. `WasmBuildUtility` не менялся. WASM.33 исправляет код CCK, который работает в редакторе. Новая сборка модуля среды выполнения для этих исправлений не нужна.

**[по результатам сравнения]** Доступный API остался таким же, как в WASM.31 и .32. Каталог привязок по-прежнему актуален.

## 4.0.0-Release-WASM.34

Exterrata опубликовал сборку 2026-06-13. Идентификатор сборки не указан.

**Сообщение разработчиков.** На этот раз сериализация `UnityEngine.AnimationCurve` действительно исправлена. Изменение нарушает совместимость. Весь контент с WASM нужно пересобрать.

Изменились два файла.

**[проверено]** **Теперь ссылки на `AnimationCurve` и `Gradient` сериализуются правильно.** В `WasmSerializedObject.ReferenceEntry` появились отдельные поля с `[SerializeField]` для `AnimationCurve` и `Gradient` и два новых значения `ReferenceKind`. Раньше эти значения попадали в поле управляемого объекта с `[SerializeReference]`, через которое Unity не сохраняет данные этих типов. В комментарии к исходному коду это названо «ещё парой особых случаев Unity». Если поля с кривыми анимации или градиентами в вашем `WasmBehaviour` оказывались пустыми во время выполнения, это исправление решает проблему.

Закреплённую версию модуля среды выполнения подняли с `0.0.72` до **`0.0.73`**.
