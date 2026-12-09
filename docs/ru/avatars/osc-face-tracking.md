---
title: "Отслеживание мимики через OSC"
description: "Запись параметров OSC в Animator и буфер отслеживания мимики, полный список параметров Unified Expressions для глаз, бровей, рта, челюсти и языка, которые распознают модули OSC ChilloutVR."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "171e8157dead"
---

Каждое число с плавающей точкой, полученное по OSC по адресу `/avatar/parameters/<Name>`, игра помещает как в очередь параметров Animator аватара, так и в очередь параметров отслеживания мимики. Поэтому, когда для отслеживания глаз или рта активен модуль OSC, перечисленные здесь параметры управляют мимикой, даже если их нет в Animator. Значения типов `int` и `bool` меняют только параметры Animator. Каждый из модулей OSC для глаз и рта перестаёт сообщать о наличии данных, если за 5 секунд не получает ни одного распознаваемого параметра.

## Запись в две очереди [#how-the-dual-write-works]

Метод `OSCAvatarModule.HandleIncoming` разбирает адрес сообщения и определяет тип переданного значения.

```csharp
if (address.StartsWith("/avatar/parameters/"))
{
    string name = address.Substring("/avatar/parameters/".Length);

    if (arg is int   i) _avatarIntParamQueue.Enqueue(...);
    if (arg is float f)
    {
        _avatarFloatParamQueue.Enqueue(...);
        _faceTrackingParamQueue.Enqueue(new FaceTrackingParameterPayload(name, f));
    }
    if (arg is bool  b) _avatarBoolParamQueue.Enqueue(...);
    // a message with no argument goes to _avatarNullParamQueue and is applied as 1.0
}
```

Для блока данных отслеживания мимики игра вычисляет хеш по последней части пути, выделяя её по разделителю `/`.

```csharp
ParameterHash = Animator.StringToHash(
    name.LastIndexOf('/') == -1 ? name : name.Substring(name.LastIndexOf('/') + 1));
```

Поэтому для отслеживания мимики адреса `/avatar/parameters/EyeLidRight` и `/avatar/parameters/v2/EyeLidRight` дают одинаковый хеш, а в очереди Animator именем параметра служит вся часть адреса после общего префикса (`v2/EyeLidRight`). Имя с префиксом в стиле VRC не совпадёт с именем параметра Animator без этого префикса. Чтобы запись дошла до Animator, параметр должен быть объявлен под полным именем, например `v2/Foo`.

Для записи в Animator игра всегда вызывает `PlayerSetup.ChangeAnimatorParam(name, value, ParameterChangeSource.OSC)`. Порядок записи описан на странице [Запись параметров](/avatars/parameter-setters/).

## Параметры глаз и бровей [#eye-and-brow-parameters]

Имена, которые распознаёт модуль отслеживания глаз через OSC (`ABI_RC.Systems.FaceTracking.Impl.OSCEyeTrackingModule`), приведены в таблице.

| Параметр | Действие |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Направление взгляда каждого глаза, от `-1` до `1`. По этим значениям вычисляется общая точка взгляда, а по знаку определяются выражения взгляда влево, вправо, вверх и вниз. |
| `EyeLidRight`, `EyeLidLeft` | Моргание вычисляется как `InverseLerp(0.75, 0, value)` (при `0` глаз полностью закрыт), а широкое раскрытие глаза вычисляется как `InverseLerp(0.75, 1, value)`. |
| `EyeSquintRight`, `EyeSquintLeft` | Прищур. Значение записывается без изменений. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Диаметр зрачка каждого глаза. Модуль запоминает наименьшее и наибольшее полученные значения. Значения выше середины диапазона расширяют зрачок, а значения ниже середины сужают его. |
| `BrowPinchRight`, `BrowPinchLeft` | Сведение бровей. |
| `BrowLowererRight`, `BrowLowererLeft` | Опускание бровей. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Подъём внутреннего края брови. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Подъём внешнего края брови. |

Параметры `PupilDiameterRight` и `PupilDiameterLeft` заменили единый параметр `PupilDilation`, который использовался в прежних сборках игры. Поскольку модуль уточняет диапазон по мере поступления данных, первые значения после запуска могут давать неравномерные изменения размера зрачка.

## Рот, челюсть и язык (Unified Expressions) [#mouth-jaw-tongue-unified-expressions]

В модуле отслеживания рта через OSC (`ABI_RC.Systems.FaceTracking.Impl.OSCMouthTrackingModule`) каждому имени из приведённого ниже списка Unified Expressions v2 соответствует одно выражение рта.

```text
NoseSneerRight       NoseSneerLeft
NasalDilationRight   NasalDilationLeft
NasalConstrictRight  NasalConstrictLeft
CheekSquintRight     CheekSquintLeft
JawOpen              MouthClosed
JawClench            JawMandibleRaise
LipSuckUpperRight    LipSuckUpperLeft
LipSuckLowerRight    LipSuckLowerLeft
LipSuckCornerRight   LipSuckCornerLeft
LipFunnelUpperRight  LipFunnelUpperLeft
LipFunnelLowerRight  LipFunnelLowerLeft
LipPuckerUpperRight  LipPuckerUpperLeft
LipPuckerLowerRight  LipPuckerLowerLeft
MouthUpperUpRight    MouthUpperUpLeft
MouthLowerDownRight  MouthLowerDownLeft
MouthUpperDeepenRight MouthUpperDeepenLeft
MouthCornerPullRight MouthCornerPullLeft
MouthCornerSlantRight MouthCornerSlantLeft
MouthDimpleRight     MouthDimpleLeft
MouthFrownRight      MouthFrownLeft
MouthStretchRight    MouthStretchLeft
MouthRaiserUpper     MouthRaiserLower
MouthPressRight      MouthPressLeft
MouthTightenerRight  MouthTightenerLeft
TongueOut            TongueRoll
TongueTwistRight     TongueTwistLeft
SoftPalateClose      ThroatSwallow
NeckFlexRight        NeckFlexLeft
```

В текущей сборке игры добавлены `SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight` и `NeckFlexLeft`.

### Параметры рта со знаком [#bipolar-mouth-parameters]

Некоторые параметры передаются одним числом с плавающей точкой. По его знаку модуль выбирает, в какой из двух слотов Unified Expressions записать значение.

| Параметр | Куда записывается положительное значение | Куда записывается отрицательное значение |
|-----------|-----------------------|-----------------------|
| `CheekPuffSuckRight` | Надувание правой щеки | Втягивание правой щеки |
| `CheekPuffSuckLeft` | Надувание левой щеки | Втягивание левой щеки |
| `JawX` | Челюсть вправо | Челюсть влево |
| `JawZ` | Челюсть вперёд | Челюсть назад |
| `MouthUpperX` | Верхняя губа вправо | Верхняя губа влево |
| `MouthLowerX` | Нижняя губа вправо | Нижняя губа влево |
| `TongueX` | Язык вправо | Язык влево |
| `TongueY` | Язык вверх | Язык вниз |
| `TongueArchY` | Изгиб языка вверх | Изгиб языка вниз |
| `TongueShape` | Положительная форма языка | Отрицательная форма языка |

В параметр Animator по-прежнему записывается исходное число с плавающей точкой вместе со знаком, поскольку распределение по слотам происходит только при обработке данных мимики.

## Тайм-аут [#timeout]

Оба модуля отсчитывают время с момента получения последнего распознанного параметра. По истечении 5 секунд `IsDataAvailable()` возвращает `false` до поступления новых данных. Этот метод также возвращает `false`, пока сервер OSC не запущен.

## Параметры, доступные через OSCQuery [#oscquery-surface]

После привязки сервера OSC к адресу метод `OSCAvatarModule.SetupOSCQuery` публикует все параметры аватара по адресам вида `/avatar/parameters/...`. При активном модуле отслеживания глаз через OSC в списке появляются и имена параметров глаз с префиксом `v2/` (`v2/EyeLeftX`, `v2/EyeLidRight`, `v2/PupilDiameterRight` и другие). То же правило действует для модуля отслеживания рта. В обоих случаях имена публикуются, даже если соответствующих параметров в Animator аватара нет. Благодаря этому удалённый клиент OSCQuery может отправлять данные мимики через стандартный канал `/avatar/parameters/`, и создателю аватара не приходится объявлять параметры для каждого выражения.

OSCQuery также публикует имя текущего аватара по адресу `/avatar/name` в виде строки, доступной только для чтения. По адресу `/avatar/avatarfullfacetracking` доступен только для чтения логический флаг. Он принимает истинное значение, если на аватаре есть отслеживание мимики, среди синхронизируемых параметров нет имён, начинающихся с `v2/` или содержащих `/v2/`, и работает модуль OSC для отслеживания глаз или рта. По этому флагу отправляющее приложение может выбрать между двоичным блоком, описанным ниже, и каналом `/avatar/parameters/`.

## Двоичный блок данных мимики [#face-blob]

Игра также принимает данные мимики в одном сообщении OSC по адресу `/tracking/face/v1`. Сообщение содержит единственный аргумент, двоичный блок размером ровно 102 байта. Каждому выражению Unified Expressions соответствует один байт, значение которого преобразуется из диапазона от 0 до 255 в диапазон от 0 до 1. Модуль OSC для отслеживания глаз читает первые 26 байт, а модуль отслеживания рта читает остальные 76. Игра игнорирует блоки другого размера и сообщения с несколькими аргументами.
