---
title: أعراف الواجهة البرمجية
description: لماذا تستخدم أنواع CVR دوال Get وSet بينما تحتفظ أنواع Unity بخصائصها، وأي أجزاء من واجهة WASM البرمجية تغيّر موضعها.
tags: [wasm, api, conventions]
sourceHash: "a50cd7b5125a"
---

تستخدم الواجهات البرمجية التي يوفّرها CVR دوال صريحة من قبيل `Get*()` و`Set*()` لتذكّرك بأن كل استدعاء يتطلّب تهيئة البيانات لنقلها بين البيئتين. وتحتفظ UnityEngine وواجهات المكتبات بالطريقة المعتادة للوصول إلى الخصائص. لا تزال الواجهات تتغيّر خلال الاختبار المغلق، وتطرأ من حين إلى آخر تغييرات تؤثّر في التوافق. إذا تحوّلت خاصية كنت تستخدمها إلى دالة، فراجع هذه الصفحة.

## الواجهات المتاحة لك في CCK 4.0.3-Preview.2-WASM

### الدوال في أنواع CVR

تستخدم دالةً كلّما طلبت كائنًا مغلّفًا من المضيف أو أجريت عملية تعبر حدود الآلة الافتراضية.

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

تحتاج البيانات في كل استدعاء إلى تهيئة قبل تمريرها بين المضيف والضيف. تُظهر صيغة استدعاء الدالة أن ثمّة كلفة للعملية. فمن السهل أن تقرأ `player.Username` في حلقة سريعة التكرار دون أن تنتبه إلى أن كل قراءة ترسل طلبًا إلى المضيف وتنتظر ردّه.

### الخصائص القديمة التي ما زالت متاحة

لم تنتقل جميع أنواع CVR إلى الدوال بعد، ولا يزال `CVR.Portal` يتيح بعض الخصائص.

```csharp
Player   pSpawner = portal.Spawner;       // still a property
GameObject pRoot  = portal.RootObject;    // still a property
Transform  pT     = portal.RootTransform; // still a property
Vector3  pos      = portal.GetPosition(); // method
portal.SetPosition(newPos);               // method
bool     anchored = portal.IsAnchored();  // method
```

لا يزال `CVR.World` يوفّر `Name` و`ContentId` كخاصيتين، وقد تتحوّلان إلى دوال `Get*()` في إصدار تجريبي لاحق. في بنية اللعبة public-scripting بتاريخ 2026-11-28 (البنية 27001621)، تطرح دوال المضيف الثلاث لـ `World` الاستثناء `NotImplementedException`.

### الخصائص في UnityEngine وTMPro

تستخدم شيفرة Unity الخصائص، ويُبقي الربط عليها كما هي.

```csharp
transform.position        // property
transform.localPosition   // property
rigidbody.mass            // property
display.text              // property on TextMeshProUGUI
```

يفحص صنف الربط النطاق قبل السماح بدوال ضبط خصائص Unity الخاضعة لقيود النطاق. وتتطلّب الكتابة عادةً `CVRScriptScopeContext.Self`. راجع [القواعد العامة في صفحة الأذونات](permissions.md#rules-of-thumb).

## الأصناف ذات الأعضاء على مستوى النوع في `WasmScripting`

الأنظمة المساعدة أصناف أعضاؤها على مستوى النوع في نطاق الأسماء `WasmScripting`. وهي أصناف ذات تنفيذ صوري في CCK تُصرّف إلى `Assembly-CSharp.dll`.

| النوع | الأعضاء |
| --- | --- |
| `WasmScripting.Networking` | `SendMessage(Span<byte>, short[], SendType, bool)`، `SendMessage(BufferWriter, ...)`، `WillMessageBeDropped(int)`، `NetworkCloggedPercentage()`، `GetInstanceOwner()` (تنفيذ صوري لا يُرجع لاعبًا فعليًا في بنية اللعبة الحالية، راجع [الاتصال عبر الشبكة](networking.md#authority-patterns))، `Ping` (خاصية)، `GetServerStartTime()`، `GetServerUptime()`، والمفوّض `OnReceiveMessage`. |
| `WasmScripting.FileStorage` | `ReadFile`، `WriteFile`، `DeleteFile`، `RenameFile`، `FileExists`، `GetFiles`، `GetFileSize`، `GetTotalSize`، `GetTotalCapacity`. لا تتوفّر الدالتان المساعدتان `CanUseFileStorage` و`RequestUseFileStorage`، لذا استدعِ `WorldPermissions.Request` مباشرةً. |
| `WasmScripting.WorldPermissions` | `Request(WorldPermissions)`، والخاصية `CurrentPermissions` على مستوى النوع. |
| `WasmScripting.WasmUtils` | `GetObjectContext()` (تُرجع الوحدة الضيفة النتيجة دون استيراد دالة من المضيف)، و`GetScopeContext(UnityEngine.Object)` و`GetOwnerContext()` (كلتاهما تستدعي المضيف). |
| `WasmScripting.BufferWriter`، `WasmScripting.BufferReader` | حزم البيانات بصيغة ثنائية لرسائل الشبكة. راجع [BufferReader وBufferWriter](api/buffer-reader-writer.md). |

ولنطاق الأسماء `CVR` أصناف أخرى تُستخدم أعضاؤها على مستوى النوع.

| النوع | الأعضاء |
| --- | --- |
| `CVR.LocalPlayer` | `PlayerObject`، `GetPlaySpaceScale()`، `GetPlaySpaceOffset()`، `SetHeadHiddenCamera(Camera, bool)`، `Respawn()`. |
| `CVR.LocalPlayer.CharacterController` | حركة اللاعب المحلي وجاذبيته وقفزه ونقله الآني وسرعته المتّجهة. تجد هنا الآن دوال الحركة مثل `TeleportTo` و`SetPosition` و`SetVelocity`. راجع [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVR.WorldSettings` | `SetPropVisibility(bool)` و`SetPlayerVisibility(bool)`. للعوالم فقط. |
| `CVR.CVRInput` | قيم المدخلات وإمكان استبدالها. راجع [CVRInput](api/cvr-input.md). |

## القوائم والمصفوفات نسخ

عندما تقرأ خاصية مربوطة أو تستدعي دالة مربوطة تُرجع قائمة أو مصفوفة، مثل `Dropdown.options` أو `Mesh.vertices` أو `Renderer.materials`، يحصل نصّك البرمجي على نسخة جديدة في كل مرة. لا يغيّر تعديل النسخة (`dropdown.options.Add(...)` أو `mesh.vertices[0] = ...`) شيئًا في اللعبة، وهو سلوك قد يفاجئك إذا اعتدت كتابة الشيفرة في Unity مباشرةً. اقرأ القيمة في متغيّر وعدّلها ثم أسندها إلى الخاصية من جديد (`renderer.materials = mats;`)، أو استخدم دالة النوع لإجراء التعديل (`dropdown.AddOptions(...)` أو `mesh.SetVertices(...)`). أما الكائنات داخل القائمة فتبقى مراجع إلى الكائنات الأصلية، فتعديل كائن `Dropdown.OptionData` مباشرةً يسري في اللعبة.

## الواجهات التي أُزيلت

أُزيل `BufferReaderWriter`. استخدم `BufferWriter` للكتابة و`BufferReader` للقراءة. وانتقلت `LocalPlayer.SetPosition` و`SetVelocity` و`SetRotation` ودوال الحركة المماثلة إلى `LocalPlayer.CharacterController`.

يمكنك قراءة اسم المستخدم دون إذن `AccessUserIdentity`. وحدها `GetUserId()` تتطلّب إذن العالم هذا.

## كيف تعرف ما إذا تغيّر موضع واجهة برمجية

إذا كان الاستدعاء يُصرّف سابقًا وأصبح يفشل بالخطأ `error CS1061: 'Player' does not contain a definition for 'Username'`، فاتّبع الخطوات بالترتيب.

1. ابحث في هذه الصفحة عن الاسم الجديد (`GetUsername()`).
2. افحص أصناف التنفيذ الصوري في CCK، ومنها `CVR.Player` و`WasmScripting.Networking` وغيرها في `Assembly-CSharp.dll`. فهي المرجع لما يتاح للوحدة الضيفة.
3. إذا بقي الأمر غير واضح، فابحث عن الاستيراد من المضيف في أصناف الربط الخاصة بـ CVR في اللعبة (`PlayerBindings` و`PropBindings` وغيرها). تتبع أسماء الاستيرادات أسماء واجهة الضيف، لذا يقابل `player.GetUsername()` الاسم `Player_fn_GetUsername_1`.

## صفحات ذات صلة

تجد في [دوال مضيف CVR](api/cvr-bindings.md) أسماء الربط كما تستوردها وحدة WASM. وتشرح صفحة [كتابة النصوص البرمجية](authoring.md) خطوات العمل، وتبيّن صفحة [الأذونات](permissions.md) متى قد تطرح قراءة خاصية استثناءً.
