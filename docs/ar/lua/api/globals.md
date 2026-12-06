---
title: "الأسماء العمومية"
description: "الأسماء العمومية التي تسجّلها ChilloutVR لكل نص برمجي بلغة Lua، بما فيها require والدوال المساعدة ومؤشّرات السياق وكائنات النص البرمجي وواجهات اللعبة."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "58d2b02271f1"
---

عند بدء كل نص برمجي، يهيّئ `LuaScriptFactory.ForLuaBehaviour` المجموعة نفسها من الأسماء العمومية للقراءة فقط. وتشمل `require` و`cast` و`typeof` و`IsValid`، ومؤشّرات السياق `Running*`، إلى جانب `IsWornByMe` و`IsSpawnedByMe`، وكائنات النص البرمجي `gameObject` و`transform` و`BoundObjects` و`Script`، فضلًا عن `Storage` وستة كائنات لواجهات اللعبة. ويُحمَّل ما عدا ذلك بواسطة `require(...)`.

## الوحدات [#modules]

عند استدعاء `require(moduleName)`، تسجّل الدالة أنواع الوحدة المغلّفة لدى المفسّر وتعيد كائن الوحدة، وهو الكائن نفسه الذي تعيده عند استدعائها مجددًا للوحدة ذاتها.

| اسم الوحدة | المحتويات | المرجع |
| --- | --- | --- |
| `System` | `System.ValueType` | [دليل الربط](./bindings#system) |
| `UnityEngine` | أنواع Unity الأساسية، والبُنى الرياضية، وأنواع الفيزياء والتصيير والصوت والجسيمات | [ربط UnityEngine](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh` و`NavMeshAgent` وما يتصل بهما من أنواع | [ربط UnityEngine](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | مكوّنات uGUI | [ربط UnityEngine](./bindings-unityengine#unityengineui) |
| `CVR` | `ControllerRay` و`CVRLayers` و`CVRContentType` و`CVRHand` | [دليل الربط](./bindings#cvr) |
| `CVR.CCK` | مكوّنات CCK والتعدادات الخاصة بها | [ربط CCK وRCC](./bindings-cck) |
| `TextMeshPro` | `TMP_Text` و`TextMeshPro` و`TextMeshProUGUI` | [دليل الربط](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [ربط CCK وRCC](./bindings-cck#rcc-realistic-car-controller) |

تعيد الدالة `nil` عند تمرير أي اسم آخر، بما في ذلك `CVR.Network`. وإذا تطلّب أحد مراجع `BoundObjects` وحدةً بعينها، كما عند ربط مكوّن `AudioSource`، تحمّل اللعبة تلك الوحدة تلقائيًا، لكن الوصول إلى أعضائها على مستوى النوع وإلى مُنشئاتها يظلّ مشروطًا باستدعاء `require`.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## الدوال المساعدة [#helper-functions]

| الدالة | الوصف |
| --- | --- |
| `IsValid(object) : bool` | تعيد الدالة `false` إذا كان الوسيط `nil` أو كان من كائنات Unity التي أُزيلت أو من كائنات الواجهة البرمجية التي فقدت صلاحيتها، مثل كائن [Player](./player-api#player) للاعب غادر الجلسة. وتستخدم الدالة فحص Unity الخاص بالقيمة الفارغة للتحقّق من صلاحية مراجع كائناتها. |
| `typeof(object) : string` | تعيد الدالة الاسم الكامل لنوع .NET الذي تنتمي إليه القيمة المغلّفة، مثل `"UnityEngine.Transform"`، وتعيد `nil` لكائنات Unity التي أُزيلت ولكائنات الواجهة البرمجية غير الصالحة. |
| `cast(wrapper, typeName) : value` | تعيد الدالة تغليف القيمة بنوع آخر، كما في `cast(component, "UnityEngine.Collider")`، حيث يحدّد `typeName` الاسم الكامل للنوع. |
| `print(...)` | تسجّل الدالة `print: <text>` في سجل اللعبة وفي وحدة تحكّم النصوص البرمجية. |

## مؤشّرات السياق [#context-flags]

| الاسم العمومي | الوصف |
| --- | --- |
| `RunningOnClient` | تكون قيمته `true` عند تشغيل النص البرمجي على العميل، وهي دائمًا `true` في النسخة الحالية. |
| `RunningOnServer` | تكون قيمته `true` عند تشغيل النص البرمجي على الخادم، وهي دائمًا `false` في النسخة الحالية. |
| `RunningInAvatar` | يبيّن ما إذا كان النص البرمجي يعمل ضمن أفاتار. |
| `RunningInProp` | يبيّن ما إذا كان النص البرمجي يعمل ضمن عنصر قابل للاستدعاء. |
| `RunningInWorld` | يبيّن ما إذا كان النص البرمجي يعمل في عالم. |
| `IsWornByMe` | في سياق الأفاتار، تكون قيمته `true` لدى اللاعب الذي يستخدم الأفاتار و`false` لدى سائر اللاعبين، وتكون `nil` خارج هذا السياق. |
| `IsSpawnedByMe` | في سياق العنصر القابل للاستدعاء، تكون قيمته `true` لدى اللاعب الذي استدعى العنصر و`false` لدى سائر اللاعبين، وتكون `nil` خارج هذا السياق. |

## كائنات النص البرمجي [#the-scripts-own-objects]

| الاسم العمومي | الوصف |
| --- | --- |
| `gameObject` | يشير إلى GameObject الذي يحمل مكوّن `CVRLuaClientBehaviour`، ونطاقه `SELF`. |
| `transform` | مكوّن Transform على GameObject نفسه. |
| `name` | اسم المكوّن. |
| `Hash` | قيمة تجزئة النص البرمجي بخوارزمية SHA-512، ممثَّلة بترميز Base64. |
| `BoundObjects` | جدول للقراءة فقط يضمّ الكائنات المعيّنة في حقل Bound Objects على المكوّن في المحرّر. تُستخدم الأسماء المعيّنة للكائنات مفاتيح للجدول، وترد تفاصيل الربط في القسم التالي. |
| [`Script`](./lua-behaviour) | مكوّن `CVRLuaClientBehaviour` الذي يشغّل النص البرمجي، ومن أمثلة استخدامه `Script.Destroy("done")`. |
| [`Storage`](./storage) | تخزين محلي يحفظ بيانات هذا المحتوى بين الجلسات. |

### Bound Objects [#bound-objects]

يقبل الحقل مراجع إلى GameObject أو مكوّن أو كائن آخر من كائنات Unity، مثل خامة أو نسيج. وإذا لم يُعيَّن اسم لأحد المراجع، تتخطّاه اللعبة وتسجّل تحذيرًا. تظهر قيمة المدخل في الجدول على هيئة `nil` إذا كان المرجع فارغًا، أو أشار إلى كائن خارج محتوى النص البرمجي، ككائن خارج الأفاتار أو العنصر القابل للاستدعاء. وتظهر القيمة نفسها إذا أشار المرجع إلى أصل من نوع Prefab من نص برمجي لا يتبع عالمًا، لأن ربط هذه الأصول يقتصر على نصوص العوالم، وكذلك إذا أشار المرجع إلى كائن لا يتوفّر ربط لنوعه في Lua. ويبيّن سجل النص البرمجي أيًّا من الحالات الأربع وقع.

## واجهات اللعبة [#game-apis]

| الاسم العمومي | الوصف | مثال |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | لاعبو الجلسة. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | الأفاتار المحلي والأفاتار الذي يتبعه النص البرمجي. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | الجلسة الحالية. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | العناصر القابلة للاستدعاء في الجلسة. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | العالم الحالي. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | العلامات المرئية في وقت التشغيل. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## المكتبة القياسية [#standard-library]

تتيح اللعبة للنصوص البرمجية الدوال الأساسية والثوابت العمومية ومكرّرات الجداول والجداول الوصفية ضمن وحدات MoonSharp الأساسية، إلى جانب `string` و`table` و`math` و`coroutine` و`bit32` ودوال الوقت في `os`. أما دوال التحميل (`load` و`loadstring` و`dofile`) ودوال معالجة الأخطاء (`pcall` و`xpcall` و`error`) فلا تحمّلها اللعبة، وكذلك `io` وبقية `os` و`debug` و`json`. ويحلّ محمّل وحدات ChilloutVR الموضّح أعلاه محل دالة `require` القياسية.
