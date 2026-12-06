---
title: "SpawnableAPI"
description: "يتيح المتغيّر العمومي SpawnableAPI وكائن Spawnable الوصول إلى قوائم العناصر القابلة للاستدعاء ومعرّفاتها وصورها ومعرفة من استدعاها."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "6c7e2df573be"
---

يعرض `SpawnableAPI` قائمة العناصر القابلة للاستدعاء في الجلسة. ويتيح كل كائن [Spawnable](#spawnable) الوصول إلى معرّفات العنصر وكائنه الجذري، ومعرفة اللاعب الذي استدعاه، وطلب صورته. لا توفّر واجهة Lua دوال لاستدعاء هذه العناصر أو حذفها، لكنّ النصوص البرمجية تستطيع الاستجابة للعمليتين من خلال [أحداث العناصر القابلة للاستدعاء](./events#spawnable-events).

## الخصائص على مستوى النوع [#static-properties]

| الاسم | الوصف |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | جميع العناصر القابلة للاستدعاء الموجودة في الجلسة. |
| `MySpawnables : List<Spawnable>` | العناصر التي استدعاها اللاعب المحلي. |
| `OthersSpawnables : List<Spawnable>` | العناصر التي استدعاها اللاعبون البعيدون. |

## Spawnable [#spawnable]

يأتي كائن `Spawnable` إمّا من `SpawnableAPI` وإمّا من الخاصية `Player.Spawnables` في كائن [Player](./player-api#player).

### الخصائص [#properties]

| الخاصية | الوصف |
| --- | --- |
| `SpawnableID : string` | معرّف أصل العنصر. |
| `SpawnableInstanceID : string` | معرّف المثيل المستدعى لتمييزه عن النسخ الأخرى من العنصر نفسه. |
| `IsSpawnedByMe : bool` | ما إذا كان اللاعب المحلي هو من استدعى العنصر. |
| `Spawner : Player` | كائن [Player](./player-api#player) الذي يمثّل اللاعب الذي استدعى العنصر. |
| `RootGameObject : GameObject` | كائن GameObject الجذري للعنصر. |
| `RootTransform : Transform` | مكوّن Transform للكائن الجذري للعنصر. |

تُعامل اللعبة الكائنات الجذرية لعناصر اللاعبين الآخرين على أنّها محتوى خارجي، لذا تتيح قراءتها فقط. وترد تفاصيل هذه القاعدة في [السياق والأذونات](./context-and-permissions).

### صورة العنصر القابل للاستدعاء [#spawnable-picture]

| الدالة | الوصف |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | تطلب صورة العنصر. مرّر `true` لتلقّي `Texture` بدلًا من `Texture2D`. |
| `callback(texture, spawnableId)` | تتلقّى دالتك النسيج، أو `nil` عند فشل التنزيل، ومعرّف العنصر. |

تُطلب صورة العنصر بالطريقة المبيّنة في [مثال صورة الملف الشخصي للاعب وصورة الأفاتار](../examples/player-profile-picture).

