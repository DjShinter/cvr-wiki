---
title: "الأسماء العمومية"
description: "جميع الأسماء العمومية المتاحة عند بدء نص Lua في ChilloutVR، بما فيها require والدوال المساعدة ومؤشّرات السياق وكائنات النص البرمجي وBound Objects وواجهات اللعبة والمكتبة القياسية."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "abab6e93d630"
---

تتوفّر لكل نص برمجي عند بدء تشغيله المجموعة نفسها من الأسماء العمومية، وهي `require` والدوال المساعدة `cast` و`typeof` و`IsValid`، ومؤشّرات سياق التشغيل، وكائنات النص البرمجي `gameObject` و`transform` و`BoundObjects` و`Script`، ووسيلة حفظ البيانات محليًا بين الجلسات `Storage`، وستة كائنات لواجهات اللعبة البرمجية. ينبغي تجنّب استخدام هذه الأسماء لمتغيّرات أخرى، أما ما عداها فيُحمّل عبر `require(...)`.

## الوحدات [#modules]

تحمّل دالة `require(moduleName)` الوحدة وتعيدها، وتعيد الوحدة نفسها عند استدعائها مجددًا.

| اسم الوحدة | المحتويات | المرجع |
| --- | --- | --- |
| `System` | `System.ValueType` | [دليل الربط](./bindings#system) |
| `UnityEngine` | أنواع Unity الأساسية والبنى الرياضية والفيزياء والتصيير والصوت والجسيمات | [ربط UnityEngine](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh` و`NavMeshAgent` والأنواع ذات الصلة | [ربط UnityEngine](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | مكوّنات uGUI | [ربط UnityEngine](./bindings-unityengine#unityengineui) |
| `CVR` | `CVRLayers` و`CVRContentType` و`CVRHand` و`ControllerRay` | [دليل الربط](./bindings#cvr) |
| `CVR.CCK` | مكوّنات CCK وتعداداتها | [ربط CCK وRCC](./bindings-cck) |
| `TextMeshPro` | `TMP_Text` و`TextMeshPro` و`TextMeshProUGUI` | [دليل الربط](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [ربط CCK وRCC](./bindings-cck#rcc-realistic-car-controller) |

تعيد الدالة `nil` لأي اسم آخر، بما في ذلك `CVR.Network` ومكتبات Lua القياسية غير المحمّلة. وإذا احتاج مدخل في `BoundObjects` إلى وحدة معيّنة، كما في حالة ربط مكوّن `AudioSource`، فتحمّلها اللعبة تلقائيًا. ومع ذلك يظلّ استدعاء `require` ضروريًا للوصول إلى أعضاء الوحدة على مستوى النوع وإلى تعداداتها ومُنشئاتها.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## الدوال المساعدة [#helper-functions]

| الدالة | الوصف |
| --- | --- |
| `IsValid(object) : bool` | تعيد `false` للقيمة `nil`، ولكائنات Unity التي أُزيلت، ولكائنات الواجهات البرمجية التي فقدت صلاحيتها، مثل [Player](./player-api#player) للاعب غادر الجلسة. تُستخدم للتحقّق من صلاحية مراجع الكائنات المحفوظة سابقًا قبل استخدامها. |
| `typeof(object) : string` | تعيد الاسم الكامل لنوع القيمة، مثل `"UnityEngine.Transform"`، أو `nil` لكائنات Unity التي أُزيلت ولكائنات الواجهات البرمجية غير الصالحة. |
| `cast(object, typeName) : value` | تعيد الكائن نفسه بصيغة نوع آخر، مثل `cast(component, "UnityEngine.Collider")`. ويحدّد `typeName` الاسم الكامل للنوع. |
| `print(...)` | تكتب `print: <text>` في سجل النص البرمجي (انظر أدناه). تُحذف فواصل الأسطر ومحارف التحكّم الأخرى، فتقتصر مخرجات كل استدعاء لدالة `print` على سطر واحد. |
| `error(message)`، `assert(value, message)` | تطرحان خطأً في Lua. لا يمكن للنصوص البرمجية التقاط الأخطاء، لذا يتوقّف النص البرمجي عند وقوع خطأ من هذا النوع داخل حدث. ترد التفاصيل في صفحة [الأحداث](./events#when-something-goes-wrong). |

تصل مخرجات `print` وتحذيرات اللعبة وأخطاء النص البرمجي إلى موضعين، هما ملف `Player.log` الخاص باللعبة، حيث يبدأ كل سطر بـ `[Lua]` يليه مسار الكائن الذي يحمل النص البرمجي واسم الكائن، ووحدة تحكّم Lua في القائمة الرئيسية للعبة، التي تعرض جميع النصوص البرمجية قيد التشغيل بأسماء أصولها. توضّح صفحة [سجلات اللعبة](/logs/) مكان ملف `Player.log`.

## مؤشّرات السياق [#context-flags]

| الاسم العمومي | الوصف |
| --- | --- |
| `RunningOnClient` | قيمته `true` إذا كان النص البرمجي يعمل على عميل، وهي دائمًا `true` حاليًا. |
| `RunningOnServer` | قيمته `true` إذا كان النص البرمجي يعمل على خادم، وهي دائمًا `false` حاليًا. |
| `RunningInAvatar` | يدلّ على أن النص البرمجي موجود على أفاتار. |
| `RunningInProp` | يدلّ على أن النص البرمجي موجود على عنصر قابل للاستدعاء. |
| `RunningInWorld` | يدلّ على أن النص البرمجي موجود في عالم. |
| `IsWornByMe` | في الأفاتارات، تكون قيمته `true` لدى اللاعب الذي يستخدم الأفاتار و`false` لدى بقية اللاعبين، و`nil` خارج سياق الأفاتارات. |
| `IsSpawnedByMe` | في العناصر القابلة للاستدعاء، تكون قيمته `true` لدى اللاعب الذي استدعى العنصر و`false` لدى بقية اللاعبين، و`nil` خارج سياق هذه العناصر. |

عند تفعيل خيار التشغيل في المكوّن (وهو الإعداد الافتراضي)، لا يشغّل نص الأفاتار أو العنصر القابل للاستدعاء إلا اللاعب الذي يستخدم الأفاتار أو الذي استدعى العنصر بحسب نوع المحتوى. لذا تكون قيمة `IsWornByMe` و`IsSpawnedByMe` دائمًا `true` في سياقيهما. وتظهر فائدة هذين المؤشّرين عند تعطيل الخيار، الذي تشرحه صفحة [السياق والأذونات](./context-and-permissions#which-players-run-your-script).

## كائنات النص البرمجي [#the-scripts-own-objects]

| الاسم العمومي | الوصف |
| --- | --- |
| `gameObject` | كائن GameObject الذي يحمل مكوّن `CVR Lua ClientBehaviour`. ويمكن تعديله لأنه جزء من محتوى النص البرمجي. |
| `transform` | مكوّن Transform على GameObject نفسه. |
| `name` | اسم GameObject. |
| `Hash` | قيمة تجزئة نص الشيفرة بخوارزمية SHA-512، بترميز Base64. |
| `BoundObjects` | جدول للقراءة فقط يحتوي على الكائنات المعيّنة في Bound Objects في المكوّن، وتُستخدم الأسماء المعيّنة لها مفاتيح للجدول. ترد التفاصيل أدناه. |
| [`Script`](./lua-behaviour) | مكوّن `CVRLuaClientBehaviour` قيد التشغيل. من أمثلة استخدامه `Script.Destroy("done")`. |
| [`Storage`](./storage) | حفظ بيانات هذا المحتوى محليًا بين الجلسات. |

### Bound Objects [#bound-objects]

يتيح حقل Bound Objects للنص البرمجي الوصول إلى كائنات أخرى في المحتوى الذي ينتمي إليه. في المكوّن، يُستخدم زر Add Bound Object، ثم يُكتب اسم في العمود الأيسر ويُسحب الكائن إلى العمود الأيمن. ويتيح الزر C بجوار GameObject اختيار أحد مكوّناته بدلًا من الكائن نفسه. وفي النص البرمجي يمكن الوصول إلى المدخل عبر `BoundObjects.<name>`.

يمكن أن يشير المدخل إلى GameObject أو مكوّن أو كائن Unity آخر، مثل خامة أو نسيج أو مقطع صوتي. ويصل المكوّن المربوط بنوعه الفعلي، لذا يُربط مكوّن `MeshRenderer` نفسه عند الحاجة إلى استدعاء أعضاء مكوّن التصيير. وإذا تكرّر الاسم لمدخلين، يُعتمد المدخل الأخير.

تصل بعض المدخلات بقيمة `nil`، ويبيّن سجل النص البرمجي الحالة التي وقعت:

| الحالة | ما يظهر في السجل |
| --- | --- |
| الاسم فارغ أو لا يحتوي إلا على مسافات. | يُتجاهل المدخل مع تسجيل تحذير. |
| المرجع فارغ. | `Found a null reference assigned to BoundObjects.<name>` |
| كائن GameObject أو المكوّن خارج الأفاتار أو العنصر القابل للاستدعاء الذي ينتمي إليه النص البرمجي. | `You're probably trying to access something you shouldn't, like a prefab, or something outside of your avatar or prop.` |
| الكائن من نوع Prefab والنص البرمجي لا يتبع عالمًا. | لا يمكن ربط أصول Prefab إلا في نصوص العوالم، وتسجّل اللعبة الأصل الذي جرى تخطّيه. |
| نوع الكائن غير مدعوم في Lua. | `There are currently no bindings for <type>.` |

يُفحص المدخل قبل استخدامه، مثل `if not BoundObjects.Door then return end`، حتى لا يؤدّي غياب الربط إلى إيقاف النص البرمجي بخطأ.

## واجهات اللعبة [#game-apis]

| الاسم العمومي | الوصف | مثال |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | لاعبو الجلسة. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | الأفاتار المحلي والأفاتار الذي ينتمي إليه النص البرمجي. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | الجلسة الحالية. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | العناصر القابلة للاستدعاء في الجلسة. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | العالم الحالي. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | العلامات المرئية في وقت التشغيل. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## المكتبة القياسية [#standard-library]

تعمل النصوص البرمجية في MoonSharp، وهو مفسّر للغة Lua 5.2، ويتوفّر فيها جزء من المكتبة القياسية:

| المتاح | الدوال |
| --- | --- |
| الدوال الأساسية | `print`، `type`، `tostring`، `tonumber`، `select`، `assert`، `error`، `collectgarbage`، `ipairs`، `pairs`، `next`، `unpack`، `pack` |
| الجداول الوصفية | `setmetatable`، `getmetatable`، `rawget`، `rawset`، `rawequal`، `rawlen` |
| المكتبات | `string`، `table`، `math`، `coroutine`، `bit32` |
| الوقت | `os.time`، `os.clock`، `os.date`، `os.difftime` |
| الثوابت | `_G`، `_VERSION` |

لا تتوفّر `pcall` و`xpcall`، ولا دوال التحميل (`load` و`loadstring` و`loadfile` و`dofile`)، ولا `io` وبقية دوال `os` و`debug` و`json`. يحلّ محمّل الوحدات الموضّح أعلاه محل دالة `require` القياسية. وبدون `pcall` يتعذّر التقاط الأخطاء، لذا يلزم فحص القيم عبر `IsValid` أو التحقّق مما إذا كانت `nil` قبل استخدامها.
