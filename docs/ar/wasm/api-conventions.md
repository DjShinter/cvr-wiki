---
title: أعراف واجهة WASM البرمجية
description: أسباب استخدام دوال Get وSet في أنواع CVR والإبقاء على الخصائص في أنواع Unity، ومواضع الواجهات التي تغيّرت في WASM.
tags: [wasm, api, conventions]
sourceHash: "a50cd7b5125a"
---

تستخدم واجهات CVR دوال صريحة مثل `Get*()` و`Set*()` لإبراز كلفة تهيئة البيانات ونقلها في كل استدعاء، بينما يظلّ الوصول إلى الخصائص في UnityEngine وواجهات المكتبات بالصورة المعتادة. وما دامت واجهة WASM في مرحلة الاختبار المغلق، فهي عرضة للتغيير، وقد تؤدّي بعض التغييرات إلى تعطّل الشيفرة التي تعتمد على الواجهة السابقة. يُرجع إلى هذه الصفحة مثلًا عند تحوّل خاصية مستخدمة في نص برمجي إلى دالة.

## الواجهات المتاحة لكتابة النصوص البرمجية في CCK 4.0.3-Preview.2-WASM [#author-facing-surface-as-of-cck-403-preview2-wasm]

### استخدام الدوال في أنواع CVR [#methods-not-properties-on-cvr-types]

تُتاح على هيئة دالة كل عملية تُرجع كائنًا مغلّفًا من المضيف أو تعبر حدود الآلة الافتراضية.

```csharp
// Player
string   userId    = player.GetUserId();
string   name      = player.GetUsername();
short    netId     = player.GetNetworkId();
GameObject rootGO  = player.GetGameObject();
AvatarPoint view   = player.GetViewPoint();
AvatarPoint voice  = player.GetVoicePoint();
Avatar   avatar    = player.GetWornAvatar();
Prop[]   spawned   = player.GetSpawnedProps();

// Avatar
Player   wearer    = avatar.GetWearer();
string   aName     = avatar.GetName();
string   aId       = avatar.GetContentId();
GameObject aRoot   = avatar.GetRootObject();
Transform  aT      = avatar.GetRootTransform();
avatar.SetCollisionExcludeLayers(someLayerMask);
LayerMask exclude  = avatar.GetCollisionExcludeLayers();
avatar.ResetCollisionExcludeLayers();

// Prop
Player   spawner   = prop.GetSpawner();
string   pName     = prop.GetName();
string   pId       = prop.GetContentId();
GameObject pRoot   = prop.GetRootObject();
Transform  pT      = prop.GetRootTransform();
prop.Destroy();

// World
World world = World.GetCurrentWorld();
string wName = world.Name;          // one of the few remaining property accessors
string wId   = world.ContentId;
```

يتطلّب كل استدعاء تهيئة البيانات لتمريرها بين المضيف والضيف، وتُبرز صيغة استدعاء الدالة هذه الكلفة التي قد تخفيها صيغة قراءة الخاصية. فقراءة `player.Username` داخل حلقة سريعة التكرار قد تبدو عملية بسيطة، مع أن كل قراءة تتضمّن إرسال طلب إلى المضيف وتلقّي الردّ منه.

### الخصائص القديمة المتبقّية [#legacy-properties-that-remain]

لم يكتمل بعد الانتقال إلى الدوال في أنواع CVR، فبعض خصائص `CVR.Portal` ما زال متاحًا.

```csharp
Player   pSpawner = portal.Spawner;       // still a property
GameObject pRoot  = portal.RootObject;    // still a property
Transform  pT     = portal.RootTransform; // still a property
Vector3  pos      = portal.GetPosition(); // method
portal.SetPosition(newPos);               // method
bool     anchored = portal.IsAnchored();  // method
```

ويحتفظ `CVR.World` أيضًا بخاصيتَي `Name` و`ContentId`، وقد تحلّ محلّهما دوال `Get*()` في نسخة تجريبية لاحقة. وفي نسخة اللعبة من فرع public-scripting بتاريخ 2026-11-28 (معرّف النسخة 27001621)، تطرح دوال المضيف الثلاث في `World` الاستثناء `NotImplementedException`.

### الخصائص في UnityEngine وTMPro [#unityengine--tmpro-unchanged]

يتيح الربط الوصول إلى الخصائص بالصيغة المعتادة في شيفرة Unity.

```csharp
transform.position        // property
transform.localPosition   // property
rigidbody.mass            // property
display.text              // property on TextMeshProUGUI
```

يتحقّق صنف الربط من النطاق عند استدعاء دالة لضبط خاصية من خصائص Unity المقيّدة بالنطاق، وتتطلّب الكتابة عادةً `CVRScriptScopeContext.Self`. وترد التفاصيل في [القواعد العامة في صفحة الأذونات](permissions.md#rules-of-thumb).

## الأصناف الساكنة في `WasmScripting` [#static-types-in-wasmscripting]

تُعرَّف الأنظمة المساعدة في نطاق الأسماء `WasmScripting` على هيئة أصناف ساكنة. ويوفّر CCK لهذه الأصناف تنفيذات صورية تُصرّف ضمن `Assembly-CSharp.dll`.

| النوع | الأعضاء |
| --- | --- |
| `WasmScripting.Networking` | `SendMessage(Span<byte>, short[], SendType, bool)`، `SendMessage(BufferWriter, ...)`، `WillMessageBeDropped(int)`، `NetworkCloggedPercentage()`، `GetInstanceOwner()` (تنفيذ صوري لا يُرجع لاعبًا فعليًا في بنية اللعبة الحالية، راجع [الاتصال عبر الشبكة](networking.md#authority-patterns))، `Ping` (خاصية)، `GetServerStartTime()`، `GetServerUptime()`، والمفوّض `OnReceiveMessage`. |
| `WasmScripting.FileStorage` | `ReadFile`، `WriteFile`، `DeleteFile`، `RenameFile`، `FileExists`، `GetFiles`، `GetFileSize`، `GetTotalSize`، `GetTotalCapacity`. لا تتوفّر الدالتان المساعدتان `CanUseFileStorage` و`RequestUseFileStorage`، لذا استدعِ `WorldPermissions.Request` مباشرةً. |
| `WasmScripting.WorldPermissions` | `Request(WorldPermissions)`، والخاصية `CurrentPermissions` على مستوى النوع. |
| `WasmScripting.WasmUtils` | `GetObjectContext()` (تُرجع الوحدة الضيفة النتيجة دون استيراد دالة من المضيف)، و`GetScopeContext(UnityEngine.Object)` و`GetOwnerContext()` (كلتاهما تستدعي المضيف). |
| `WasmScripting.BufferWriter`، `WasmScripting.BufferReader` | حزم البيانات بصيغة ثنائية لرسائل الشبكة. راجع [BufferReader وBufferWriter](api/buffer-reader-writer.md). |

ويضمّ نطاق الأسماء `CVR` أنواعًا ساكنة خاصة به.

| النوع | الأعضاء |
| --- | --- |
| `CVR.LocalPlayer` | `PlayerObject`، `GetPlaySpaceScale()`، `GetPlaySpaceOffset()`، `SetHeadHiddenCamera(Camera, bool)`، `Respawn()`. |
| `CVR.LocalPlayer.CharacterController` | حركة اللاعب المحلي وجاذبيته وقفزه ونقله الآني وسرعته المتّجهة. تجد هنا الآن دوال الحركة مثل `TeleportTo` و`SetPosition` و`SetVelocity`. راجع [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVR.WorldSettings` | `SetPropVisibility(bool)` و`SetPlayerVisibility(bool)`. للعوالم فقط. |
| `CVR.CVRInput` | قيم المدخلات وإمكان استبدالها. راجع [CVRInput](api/cvr-input.md). |

## نسخ القوائم والمصفوفات [#lists-and-arrays-are-copies]

إذا أعادت خاصية أو دالة مرتبطة بالمضيف قائمة أو مصفوفة، كما في `Dropdown.options` أو `Mesh.vertices` أو `Renderer.materials`، يتلقّى النص البرمجي نسخة جديدة في كل قراءة أو استدعاء. ولهذا يقتصر أثر التعديل على النسخة (`dropdown.options.Add(...)` أو `mesh.vertices[0] = ...`) من دون أن يظهر في اللعبة، وهو اختلاف يسهل إغفاله عند الاعتياد على شيفرة Unity العادية. ولكي يسري التعديل، يمكن حفظ القيمة في متغيّر وتعديلها، ثم إسنادها مجدّدًا إلى الخاصية (`renderer.materials = mats;`)، أو إجراء التعديل بدالة يوفّرها النوع نفسه (`dropdown.AddOptions(...)` أو `mesh.SetVertices(...)`). وتبقى عناصر القائمة التي تمثّل كائنات مراجع صالحة إلى الكائنات الفعلية، لذا يسري تعديل كائن `Dropdown.OptionData` مباشرةً في اللعبة.

## الواجهات التي أُزيلت أو نُقلت [#known-removed-surface]

بعد إزالة `BufferReaderWriter`، تُستخدم `BufferWriter` للكتابة و`BufferReader` للقراءة. وأصبح موضع `LocalPlayer.SetPosition` و`SetVelocity` و`SetRotation` وسائر دوال الحركة المماثلة في `LocalPlayer.CharacterController`.

تتاح قراءة اسم المستخدم دون إذن `AccessUserIdentity`، إذ يقتصر اشتراط إذن العالم هذا على `GetUserId()`.

## التحقّق من تغيّر موضع واجهة برمجية [#how-to-tell-if-a-surface-has-moved]

إذا كان استدعاء ما يُصرّف سابقًا ثم بدأ المصرّف يُظهر الخطأ `error CS1061: 'Player' does not contain a definition for 'Username'`، يكون التحقّق بالترتيب الآتي.

1. تحقّق في هذه الصفحة من الاسم المعتمد بعد النقل (`GetUsername()`).
2. راجع التنفيذات الصورية في CCK، ومنها `CVR.Player` و`WasmScripting.Networking` وسائر أصناف التنفيذ الصوري في `Assembly-CSharp.dll`، فهي المرجع لتحديد ما يظهر للوحدة الضيفة.
3. ابحث عن الاستيراد من المضيف في أصناف ربط CVR في اللعبة (`PlayerBindings` و`PropBindings` وغيرها) إذا بقي موضع الدالة غير واضح. تُشتق أسماء الاستيرادات من واجهة الوحدة الضيفة، ولذلك يقابل الاستدعاء `player.GetUsername()` اسم الاستيراد `Player_fn_GetUsername_1`.

## صفحات ذات صلة [#related]

تسرد صفحة [دوال مضيف CVR](api/cvr-bindings.md) أسماء الربط بصيغتها التي تستوردها وحدة WASM، فيما تعرض صفحة [كتابة النصوص البرمجية](authoring.md) خطوات العمل العامة، وتوضّح صفحة [الأذونات](permissions.md) أسباب طرح استثناء عند قراءة خاصية.
