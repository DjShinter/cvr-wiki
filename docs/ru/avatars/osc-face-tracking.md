---
title: "Отслеживание мимики через OSC"
description: "Мимика аватара через OSC: значения float по /avatar/parameters, имена для глаз и Unified Expressions, префикс v2/, OSCQuery, двоичный блок данных мимики."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "02034ee2f5f5"
---

Приложения для отслеживания мимики на компьютере могут управлять лицом аватара через OSC двумя способами: отправлять отдельные числа с плавающей точкой по адресу `/avatar/parameters/<Name>` или единый двоичный блок из 102 байтов по адресу `/tracking/face/v1`. Если выбран модуль отслеживания мимики OSC, игра принимает данные в обоих форматах, а компоненты [CVR Face Tracking](/cck/components/cvr-face-tracking) воспроизводят мимику на аватаре. Здесь приведены имена параметров и порядок байтов. Порты и остальные возможности протокола описаны на странице [OSC](/avatars/osc/).

## Включение [#turning-it-on]

В разделе Settings > Implementation > Face tracking > Eye Tracking Module и Mouth Tracking Module выберите OSC. Каждый модуль можно выбрать отдельно. Сам OSC тоже должен быть включён (см. [OSC](/avatars/osc/)). Модуль OSC передаёт данные, пока работает сервер OSC. Через 5 секунд после получения последнего распознанного значения передача прекращается до поступления новых данных. Типы [потоков параметров](/avatars/parameter-streams/) Local Player Eye Tracking и Local Player Mouth Tracking считывают то же состояние.

## Передача чисел с плавающей точкой в Animator и модуль отслеживания мимики [#floats-feed-the-animator-and-face-tracking]

Каждое число с плавающей точкой, отправленное по адресу `/avatar/parameters/<Name>`, используется для двух задач. Если на аватаре объявлен параметр Animator с таким точным именем, игра записывает в него значение как при обычной записи через OSC. Кроме того, значение поступает в активные модули отслеживания мимики OSC, которые определяют нужный параметр по части имени после последнего символа `/`. Поэтому адреса `/avatar/parameters/EyeLidRight` и `/avatar/parameters/v2/EyeLidRight` одинаково управляют значением мимики `EyeLidRight`, даже если в Animator нет ни одного из этих параметров.

Для Animator учитывается полное имя: `v2/EyeLidRight` записывает значение только в параметр с точным именем `v2/EyeLidRight`. Поэтому имена с префиксом не конфликтуют с параметрами без префикса. Целые и логические значения, а также сообщения без аргументов меняют только параметры Animator. Для отслеживания мимики принимаются только числа с плавающей точкой.

## Параметры глаз и бровей [#eye-and-brow-parameters]

Модуль отслеживания глаз через OSC распознаёт следующие имена:

| Параметр | Действие |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Направление взгляда каждого глаза, от `-1` до `1`. По этим значениям вычисляется общая точка взгляда, а по знаку определяются выражения взгляда влево, вправо, вверх и вниз. |
| `EyeLidRight`, `EyeLidLeft` | При `0` глаз закрыт, при `0.75` открыт в расслабленном состоянии, при `1` широко открыт. Закрытию глаза соответствует уменьшение значения от `0.75` до `0`, а раскрытию увеличение от `0.75` до `1`. |
| `EyeSquintRight`, `EyeSquintLeft` | Прищур. Значение записывается без изменений. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Размер зрачка каждого глаза. Модуль запоминает наименьшее и наибольшее полученные значения. Значения выше середины диапазона расширяют зрачок, ниже середины сужают его. |
| `BrowPinchRight`, `BrowPinchLeft` | Сведение бровей. |
| `BrowLowererRight`, `BrowLowererLeft` | Опускание бровей. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Подъём внутреннего края брови. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Подъём внешнего края брови. |

Параметры `PupilDiameterRight` и `PupilDiameterLeft` заменяют единый параметр `PupilDilation` из прежних сборок игры. Модуль определяет диапазон в процессе работы, поэтому первые значения после запуска могут давать неравномерные изменения размера зрачка.

## Рот, челюсть и язык (Unified Expressions) [#mouth-jaw-and-tongue-unified-expressions]

В модуле отслеживания рта через OSC каждому имени Unified Expressions v2 соответствует одно выражение рта. Модуль распознаёт следующие имена:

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

В текущей сборке игры появились `SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight` и `NeckFlexLeft`.

### Параметры рта со знаком [#signed-mouth-parameters]

Некоторые параметры передаются одним числом с плавающей точкой. В зависимости от его знака модуль записывает значение в одно из двух выражений:

| Параметр | Положительное значение | Отрицательное значение |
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
| `TongueShape` | Положительное выражение формы языка | Отрицательное выражение формы языка |

Если на аватаре объявлен параметр с одним из этих имён, в Animator всё равно поступает исходное число с плавающей точкой со своим знаком. Разделение происходит только при обработке данных мимики.

## OSCQuery [#oscquery]

OSCQuery перечисляет все объявленные на аватаре параметры в ветке `/avatar/parameters/`. Пока работает модуль отслеживания глаз через OSC, в списке также есть `v2/EyeLeftX`, `v2/EyeLeftY`, `v2/EyeRightX`, `v2/EyeRightY`, `v2/EyeLidRight` и `v2/EyeLidLeft`. Если на аватаре есть компонент CVR Face Tracking, список дополняется остальными именами параметров глаз с префиксом `v2/` (`v2/EyeSquintRight`, `v2/PupilDiameterRight` и другими) во время работы модуля отслеживания глаз через OSC и всеми именами параметров рта с префиксом `v2/` во время работы соответствующего модуля OSC. Имя не добавляется, если на него уже оканчивается имя одного из параметров аватара. Благодаря этому приложение с поддержкой OSCQuery находит канал для каждого выражения, даже если соответствующие параметры на аватаре не объявлены.

OSCQuery также публикует `/avatar/avatarfullfacetracking`, логический флаг только для чтения. Он принимает истинное значение, если на аватаре есть компонент CVR Face Tracking, среди синхронизируемых параметров нет имён, начинающихся с `v2/` или содержащих `/v2/`, и работает модуль OSC для отслеживания глаз или рта. Отправляющее приложение может прочитать этот флаг (игра также отправляет его после каждой смены аватара) и выбрать между блоком данных мимики и каналом `/avatar/parameters/`.

## Двоичный блок данных мимики [#face-blob]

Игра также принимает данные мимики одним сообщением OSC по адресу `/tracking/face/v1` с единственным аргументом, двоичным блоком размером ровно 102 байта. Каждому выражению Unified Expressions соответствует один байт. Значение от `0` до `255` преобразуется в диапазон от `0` до `1`. Модуль отслеживания глаз через OSC читает первые 26 байтов, а модуль отслеживания рта читает остальные 76. Игра игнорирует блоки другого размера и сообщения с несколькими аргументами. Если за один кадр поступает несколько блоков, используется только последний. Направление взгляда вычисляется по четырём выражениям взгляда для каждого глаза.

| Байты | Выражения по порядку |
|-------|------------------|
| `0` по `7` | EyeLookOutRight, EyeLookInRight, EyeLookUpRight, EyeLookDownRight, EyeLookOutLeft, EyeLookInLeft, EyeLookUpLeft, EyeLookDownLeft |
| `8` по `9` | EyeClosedRight, EyeClosedLeft |
| `10` по `13` | EyeDilationRight, EyeDilationLeft, EyeConstrictRight, EyeConstrictLeft |
| `14` по `17` | EyeSquintRight, EyeSquintLeft, EyeWideRight, EyeWideLeft |
| `18` по `25` | BrowPinchRight, BrowPinchLeft, BrowLowererRight, BrowLowererLeft, BrowInnerUpRight, BrowInnerUpLeft, BrowOuterUpRight, BrowOuterUpLeft |
| `26` по `35` | NasalDilationRight, NasalDilationLeft, NasalConstrictRight, NasalConstrictLeft, CheekSquintRight, CheekSquintLeft, CheekPuffRight, CheekPuffLeft, CheekSuckRight, CheekSuckLeft |
| `36` по `43` | JawOpen, JawRight, JawLeft, JawForward, JawBackward, JawClench, JawMandibleRaise, MouthClosed |
| `44` по `57` | LipSuckUpperRight, LipSuckUpperLeft, LipSuckLowerRight, LipSuckLowerLeft, LipSuckCornerRight, LipSuckCornerLeft, LipFunnelUpperRight, LipFunnelUpperLeft, LipFunnelLowerRight, LipFunnelLowerLeft, LipPuckerUpperRight, LipPuckerUpperLeft, LipPuckerLowerRight, LipPuckerLowerLeft |
| `58` по `65` | MouthUpperUpRight, MouthUpperUpLeft, MouthUpperDeepenRight, MouthUpperDeepenLeft, NoseSneerRight, NoseSneerLeft, MouthLowerDownRight, MouthLowerDownLeft |
| `66` по `85` | MouthUpperRight, MouthUpperLeft, MouthLowerRight, MouthLowerLeft, MouthCornerPullRight, MouthCornerPullLeft, MouthCornerSlantRight, MouthCornerSlantLeft, MouthFrownRight, MouthFrownLeft, MouthStretchRight, MouthStretchLeft, MouthDimpleRight, MouthDimpleLeft, MouthRaiserUpper, MouthRaiserLower, MouthPressRight, MouthPressLeft, MouthTightenerRight, MouthTightenerLeft |
| `86` по `101` | TongueOut, TongueUp, TongueDown, TongueRight, TongueLeft, TongueRoll, TongueBendDown, TongueCurlUp, TongueSquish, TongueFlat, TongueTwistRight, TongueTwistLeft, SoftPalateClose, ThroatSwallow, NeckFlexRight, NeckFlexLeft |

## Проверка [#testing]

Включите Settings > Implementation > OSC > Enable Verbose Logging и найдите в журнале игры строку `[Receiving] Found handler and Queued action for /tracking/face/v1` или адреса нужных параметров (см. [OSC](/avatars/osc/#testing-your-setup)). Другие игроки видят движения лица аватара, только пока находятся рядом и смотрят на него. Подробнее на странице [Масштабирование и отсечение](/avatars/scaling-and-culling/#network-ik-interest).
