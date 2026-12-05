---
title: "الأسماء العمومية"
description: "الأسماء العمومية التي تسجّلها اللعبة لنصوص Lua في ChilloutVR، ومنها require والدوال المساعدة وأعلام السياق وكائنات النص البرمجي وواجهات اللعبة."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "58d2b02271f1"
---

يبدأ كل نص برمجي بالمجموعة نفسها من الأسماء العمومية المخصّصة للقراءة فقط، ويهيّئها `LuaScriptFactory.ForLuaBehaviour`. تتوفّر لك `require` و`cast` و`typeof` و`IsValid`، وأعلام السياق `Running*`، و`IsWornByMe` و`IsSpawnedByMe`، وكائنات النص البرمجي `gameObject` و`transform` و`BoundObjects` و`Script`، إضافةً إلى `Storage` وستة كائنات لواجهات اللعبة. لتحميل ما عدا ذلك، استخدم `require(...)`.

## الوحدات

يعيد `require(moduleName)` كائن الوحدة ويسجّل أنواعها المغلّفة لدى المفسّر. إذا استدعيته مرةً أخرى للوحدة نفسها، أعاد الكائن نفسه.

| اسم الوحدة | المحتويات | المرجع |
| --- | --- | --- |
| `System` | `System.ValueType` | [دليل الربط](./bindings#system) |
| `UnityEngine` | أنواع Unity الأساسية والبُنى الرياضية والفيزياء والتصيير والصوت والجسيمات | [ربط UnityEngine](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh` و`NavMeshAgent` والأنواع المرتبطة بهما | [ربط UnityEngine](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | مكوّنات uGUI | [ربط UnityEngine](./bindings-unityengine#unityengineui) |
| `CVR` | `ControllerRay` و`CVRLayers` و`CVRContentType` و`CVRHand` | [دليل الربط](./bindings#cvr) |
| `CVR.CCK` | مكوّنات CCK وتعداداتها | [ربط CCK وRCC](./bindings-cck) |
| `TextMeshPro` | `TMP_Text` و`TextMeshPro` و`TextMeshProUGUI` | [دليل الربط](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [ربط CCK وRCC](./bindings-cck#rcc-realistic-car-controller) |

يعيد أي اسم آخر `nil`، بما في ذلك `CVR.Network`. إذا احتاج أحد إدخالات `BoundObjects` إلى وحدة، كما في حالة `AudioSource` مربوط، تحمّل اللعبة الوحدة تلقائيًا. ومع ذلك، تحتاج إلى `require` للوصول إلى مُنشئاتها وأعضائها على مستوى النوع.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## الدوال المساعدة

| الدالة | الوصف |
| --- | --- |
| `IsValid(object) : bool` | يعيد `false` مع `nil` أو مع كائنات Unity التي دُمّرت أو كائنات الواجهة التي فقدت صلاحيتها، مثل كائن [Player](./player-api#player) للاعب غادر الجلسة. يستخدم التحقق الخاص بـ Unity من القيمة الفارغة مع كائنات Unity. |
| `typeof(object) : string` | يعيد اسم نوع .NET الكامل للقيمة المغلّفة، مثل `"UnityEngine.Transform"`. يعيد `nil` لكائنات Unity التي دُمّرت ولكائنات الواجهة غير الصالحة. |
| `cast(wrapper, typeName) : value` | يعيد تغليف قيمة بنوع آخر، مثل `cast(component, "UnityEngine.Collider")`. مرّر اسم النوع الكامل في `typeName`. |
| `print(...)` | يكتب `print: <text>` في سجل اللعبة ووحدة تحكّم النص البرمجي. |

## أعلام السياق

| الاسم العمومي | الوصف |
| --- | --- |
| `RunningOnClient` | `true` عندما يعمل النص البرمجي على العميل. قيمته دائمًا `true` حاليًا. |
| `RunningOnServer` | `true` عندما يعمل النص البرمجي على الخادم. قيمته دائمًا `false` حاليًا. |
| `RunningInAvatar` | يعمل النص البرمجي على شخصية افتراضية. |
| `RunningInProp` | يعمل النص البرمجي على عنصر قابل للاستدعاء. |
| `RunningInWorld` | يعمل النص البرمجي في عالم. |
| `IsWornByMe` | على الشخصية الافتراضية، تكون القيمة `true` لمن يرتديها و`false` لسائر اللاعبين. وخارج الشخصيات الافتراضية تكون `nil`. |
| `IsSpawnedByMe` | على العنصر القابل للاستدعاء، تكون القيمة `true` لمن استدعاه و`false` لسائر اللاعبين. وخارج هذه العناصر تكون `nil`. |

## كائنات النص البرمجي

| الاسم العمومي | الوصف |
| --- | --- |
| `gameObject` | كائن GameObject الذي يحمل مكوّن `CVRLuaClientBehaviour` (نطاقه `SELF`). |
| `transform` | مكوّن Transform لكائن GameObject نفسه. |
| `name` | اسم المكوّن. |
| `Hash` | قيمة تجزئة SHA-512 للنص البرمجي، مرمّزة بصيغة Base64. |
| `BoundObjects` | جدول للقراءة فقط يضمّ الكائنات التي عيّنتها في حقل Bound Objects للمكوّن في المحرّر، ومفاتيحه هي الأسماء التي اخترتها لها. انظر القسم التالي. |
| [`Script`](./lua-behaviour) | مكوّن `CVRLuaClientBehaviour` الجاري تشغيله. مثال على استخدامه `Script.Destroy("done")`. |
| [`Storage`](./storage) | حفظ بيانات هذا المحتوى محليًا بين الجلسات. |

### Bound Objects

يمكن أن يكون الإدخال كائن GameObject أو مكوّنًا أو كائن Unity آخر، مثل خامة أو نسيج. تتخطّى اللعبة الإدخالات التي بلا أسماء وتكتب تحذيرًا. تظهر قيمة الإدخال على هيئة `nil` إذا كان المرجع فارغًا، أو يشير إلى كائن خارج محتوى النص البرمجي، كشيء خارج شخصيتك الافتراضية أو عنصرك، أو يشير إلى Prefab من نص برمجي خارج العالم، إذ يقتصر ربط Prefab على نصوص العوالم، أو كان نوع الكائن بلا ربط في Lua. تجد سبب ذلك في سجل النص البرمجي.

## واجهات اللعبة

| الاسم العمومي | الوصف | مثال |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | اللاعبون في الجلسة. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | الشخصية المحلية والشخصية الافتراضية التي يعمل عليها النص البرمجي. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | الجلسة الحالية. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | العناصر القابلة للاستدعاء في الجلسة. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | العالم الحالي. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | العلامات المرئية في وقت التشغيل. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## المكتبة القياسية

تتوفّر للنصوص البرمجية وحدات MoonSharp الأساسية التالية، وهي الدوال الأساسية والثوابت العمومية ومكرّرات الجداول والجداول الوصفية، و`string` و`table` و`math` و`coroutine` و`bit32` ودوال الوقت في `os`. ولا تُحمّل دوال التحميل (`load` و`loadstring` و`dofile`) أو دوال معالجة الأخطاء (`pcall` و`xpcall` و`error`) أو `io` أو بقية `os` أو `debug` أو `json`. تستخدم CVR محمّل الوحدات الموضّح أعلاه بدلًا من `require` القياسية.
