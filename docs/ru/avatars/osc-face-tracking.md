---
title: "Отслеживание мимики через OSC"
description: "Как параметры OSC попадают в Animator и буфер отслеживания мимики и какие параметры Unified Expressions для глаз, бровей, рта, челюсти и языка распознают модули OSC в ChilloutVR."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "8ac23679be27"
---

Каждое число с плавающей точкой, отправленное по OSC на `/avatar/parameters/<Name>`, попадает в две очереди: очередь параметров Animator аватара и очередь параметров отслеживания мимики. Когда активен модуль отслеживания глаз или рта через OSC, он использует перечисленные здесь параметры, даже если ваш Animator их не объявляет. Значения OSC типов `int` и `bool` обновляют только параметр Animator. Если модули OSC для глаз и рта не получают ни одного распознаваемого параметра в течение 5 секунд, они перестают сообщать о наличии данных.

## Как значения попадают в две очереди

`OSCAvatarModule.HandleIncoming` разбирает адрес и определяет тип значения:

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

Хеш параметра в блоке данных для отслеживания мимики вычисляется по последнему сегменту пути после разделителя `/`:

```csharp
ParameterHash = Animator.StringToHash(
    name.LastIndexOf('/') == -1 ? name : name.Substring(name.LastIndexOf('/') + 1));
```

Поэтому `/avatar/parameters/EyeLidRight` и `/avatar/parameters/v2/EyeLidRight` дают один и тот же хеш для отслеживания мимики. Очередь Animator аватара использует в качестве имени параметра всю часть адреса после префикса (`v2/EyeLidRight`). Поэтому имена с префиксом в стиле VRC не совпадут с параметрами Animator без префикса. Чтобы значение попало в Animator, на аватаре нужно объявить параметр с полным именем, например `v2/Foo`.

Запись в Animator всегда идёт через `PlayerSetup.ChangeAnimatorParam(name, value, ParameterChangeSource.OSC)`, как описано на странице [Запись параметров](/avatars/parameter-setters/).

## Параметры глаз и бровей

Модуль отслеживания глаз через OSC (`ABI_RC.Systems.FaceTracking.Impl.OSCEyeTrackingModule`) распознаёт следующие имена:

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

`PupilDiameterRight` и `PupilDiameterLeft` заменили общий параметр `PupilDilation` из предыдущих сборок игры. Диапазон определяется во время выполнения, поэтому первые значения после запуска модуля могут давать неравномерную реакцию.

## Рот, челюсть и язык (Unified Expressions)

Модуль отслеживания рта через OSC (`ABI_RC.Systems.FaceTracking.Impl.OSCMouthTrackingModule`) сопоставляет каждому имени Unified Expressions v2 одно выражение рта. Он распознаёт следующие имена:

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

`SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight` и `NeckFlexLeft` появились в текущей сборке игры.

### Параметры рта со знаком

Некоторые параметры передаются одним числом с плавающей точкой со знаком. В зависимости от знака модуль записывает значение в один из двух слотов Unified Expressions:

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

Параметр Animator получает исходное число с плавающей точкой со знаком. Значения распределяются по слотам только в модуле отслеживания мимики.

## Тайм-аут

Оба модуля запоминают, когда в последний раз получали распознаваемый параметр. Через 5 секунд без такого параметра `IsDataAvailable()` возвращает `false` до поступления новых данных. Метод также возвращает `false`, пока сервер OSC не запущен.

## Параметры, доступные через OSCQuery

Когда сервер OSC привязан к адресу, `OSCAvatarModule.SetupOSCQuery` публикует все параметры аватара по адресам вида `/avatar/parameters/...`. Если активен модуль отслеживания глаз через OSC, он добавляет и параметры глаз с префиксом `v2/` (`v2/EyeLeftX`, `v2/EyeLidRight`, `v2/PupilDiameterRight` и другие), даже если Animator аватара их не объявляет. То же относится к модулю отслеживания рта. Удалённый клиент OSCQuery может отправлять данные отслеживания мимики через стандартный канал `/avatar/parameters/`, и создателю аватара не нужно объявлять каждый параметр выражения.

:::note[В ветке public-nightly]
Начиная со сборки 27002562 (2026-11-29) игра также принимает данные отслеживания мимики одним сообщением OSC по адресу `/tracking/face/v1`. Единственный аргумент сообщения представляет собой двоичный блок длиной ровно 102 байта. Каждому выражению Unified Expressions соответствует один байт, а значения от 0 до 255 преобразуются в диапазон от 0 до 1. Модуль отслеживания глаз через OSC читает первые 26 байт, а модуль отслеживания рта через OSC читает оставшиеся 76. Блок любой другой длины игнорируется. OSCQuery также публикует `/avatar/name` (имя текущего аватара, строка только для чтения) и `/avatar/avatarfullfacetracking` (логическое значение только для чтения). Флаг установлен, если аватар поддерживает отслеживание мимики, у него нет синхронизируемых параметров с префиксом `v2/` и работает модуль отслеживания глаз или рта через OSC. Приложение может прочитать этот флаг, чтобы выбрать, отправлять ли данные двоичным блоком или через канал `/avatar/parameters/`.
:::
