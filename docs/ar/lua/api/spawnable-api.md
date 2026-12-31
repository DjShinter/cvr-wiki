---
title: "SpawnableAPI"
description: "المتغيّر العمومي SpawnableAPI وكائن Spawnable لقوائم العناصر القابلة للاستدعاء ومعرّفاتها وصورها ومعرفة من استدعاها."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "a4798356247b"
---

يعرض `SpawnableAPI` العناصر القابلة للاستدعاء الموجودة في الجلسة. ويتيح كل كائن [Spawnable](#spawnable) معرفة معرّفات العنصر واللاعب الذي استدعاه والوصول إلى كائنه الجذري وطلب صورته. لا تتيح الواجهة استدعاء عناصر، لكن يمكن للنصوص البرمجية الاستجابة لاستدعائها وحذفها من خلال [أحداث العناصر القابلة للاستدعاء](./events#spawnable-events).

يمكن لنص برمجي على عنصر قابل للاستدعاء إزالة العنصر نفسه بتحميل وحدة CCK باستخدام `require("CVR.CCK")`، والعثور على مكوّن `CVRSpawnable` الخاص بالعنصر باستخدام `gameObject.GetComponentInParent("ABI.CCK.Components.CVRSpawnable")`، ثم استدعاء `Delete()` عليه. يؤدّي ذلك لدى عميل اللاعب الذي استدعى العنصر إلى حذفه لدى الجميع، أما لدى أي عميل آخر فيؤدّي فقط إلى إخفائه عن ذلك اللاعب.

## الخصائص على مستوى النوع [#static-properties]

| الاسم | الوصف |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | جميع العناصر القابلة للاستدعاء في الجلسة. |
| `MySpawnables : List<Spawnable>` | العناصر التي استدعاها اللاعب المحلي. |
| `OthersSpawnables : List<Spawnable>` | العناصر التي استدعاها اللاعبون البعيدون. |

## Spawnable [#spawnable]

يتاح كائن `Spawnable` من خلال `SpawnableAPI` أو الخاصية `Player.Spawnables` في كائن [Player](./player-api#player).

### الخصائص [#properties]

| الخاصية | الوصف |
| --- | --- |
| `SpawnableID : string` | معرّف أصل العنصر. |
| `SpawnableInstanceID : string` | معرّف المثيل المستدعى، لتمييزه عن النسخ الأخرى من العنصر نفسه. |
| `IsSpawnedByMe : bool` | ما إذا كان اللاعب المحلي هو من استدعى العنصر. |
| `Spawner : Player` | كائن [Player](./player-api#player) الذي يمثّل اللاعب الذي استدعى العنصر. |
| `RootGameObject : GameObject` | كائن GameObject الجذري للعنصر. |
| `RootTransform : Transform` | مكوّن Transform الجذري للعنصر. |

تعدّ اللعبة الكائنات الجذرية لعناصر اللاعبين الآخرين محتوى خارجيًا، فتسمح بقراءتها دون تعديلها. وتوضّح صفحة [السياق والأذونات](./context-and-permissions) هذه القاعدة.

### صورة العنصر القابل للاستدعاء [#spawnable-picture]

| الدالة | الوصف |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | تطلب صورة العنصر. يتيح تمرير `true` تلقّي `Texture` بدلًا من `Texture2D`. |
| `callback(texture, spawnableId)` | تُستدعى مع النسيج (أو `nil` إذا فشل التنزيل) ومعرّف العنصر. |

يُطلب النسيج بالطريقة نفسها المشروحة في [مثال صورة الملف الشخصي للاعب وصورة الأفاتار](../examples/player-profile-picture).
