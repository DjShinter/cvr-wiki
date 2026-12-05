---
title: "SpawnableAPI"
description: "المتغيّر العمومي SpawnableAPI وكائن Spawnable للوصول إلى قوائم العناصر القابلة للاستدعاء ومعرّفاتها وصورها واللاعبين الذين استدعوها."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "6c7e2df573be"
---

يسرد `SpawnableAPI` العناصر القابلة للاستدعاء الموجودة في الجلسة. يتيح لك كل كائن [Spawnable](#spawnable) قراءة معرّفات العنصر ومعرفة اللاعب الذي استدعاه والوصول إلى كائنه الجذري وطلب صورته. تتيح لك [أحداث العناصر القابلة للاستدعاء](./events#spawnable-events) الاستجابة لاستدعاء العناصر وحذفها. لا توفّر واجهة Lua دوال لاستدعاء العناصر أو حذفها.

## خصائص على مستوى النوع

| الاسم | الوصف |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | جميع العناصر القابلة للاستدعاء الموجودة في الجلسة. |
| `MySpawnables : List<Spawnable>` | العناصر التي استدعاها اللاعب المحلي. |
| `OthersSpawnables : List<Spawnable>` | العناصر التي استدعاها اللاعبون البعيدون. |

## Spawnable

تحصل على كائن `Spawnable` من `SpawnableAPI` أو من `Player.Spawnables` على كائن [Player](./player-api#player).

### الخصائص

| الخاصية | الوصف |
| --- | --- |
| `SpawnableID : string` | معرّف أصل العنصر. |
| `SpawnableInstanceID : string` | معرّف المثيل المستدعى لتمييزه عن النسخ الأخرى من العنصر نفسه. |
| `IsSpawnedByMe : bool` | ما إذا كان اللاعب المحلي هو من استدعى العنصر. |
| `Spawner : Player` | كائن [Player](./player-api#player) الذي يمثّل اللاعب الذي استدعى العنصر. |
| `RootGameObject : GameObject` | كائن GameObject الجذري للعنصر. |
| `RootTransform : Transform` | مكوّن Transform للكائن الجذري للعنصر. |

تُعامل الكائنات الجذرية لعناصر اللاعبين الآخرين على أنها محتوى خارجي، لذا يمكنك الوصول إليها للقراءة فقط. تجد تفاصيل هذه القاعدة في [السياق والأذونات](./context-and-permissions).

### صورة العنصر القابل للاستدعاء

| الدالة | الوصف |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | تطلب صورة العنصر. مرّر `true` لتلقّي `Texture` بدلًا من `Texture2D`. |
| `callback(texture, spawnableId)` | تتلقّى دالتك النسيج، أو `nil` عند فشل التنزيل، ومعرّف العنصر. |

تتبع العملية الخطوات الواردة في [مثال الملف الشخصي للاعب وصورة شخصيته الافتراضية](../examples/player-profile-picture).

