---
title: اصطلاحات الواجهة البرمجية
description: "بنية واجهة WASM في ChilloutVR: دوال Get وSet في أنواع CVR، وخصائص أنواع Unity، ونطاقات الأسماء المطلوب استيرادها، والقوائم المُعادة كنُسخ."
tags: [wasm, api, conventions]
sourceHash: "e685847facf2"
---

تستخدم أنواع CVR في واجهة WASM البرمجية دوال `Get` و`Set`، وتحتفظ أنواع Unity بخصائصها المعتادة في Unity. تشرح هذه الصفحة صيغ الاستدعاءات ونطاقات الأسماء الواجب استيرادها، وبعض الاختلافات عن شيفرة Unity العادية، والأسماء التي تغيّرت في إصدارات CCK الأخيرة. لا تزال الواجهة البرمجية تتغيّر خلال الاختبار المغلق، لذا تفيد هذه الصفحة عند تعذّر تصريف استدعاء كان يعمل سابقًا.

## الدوال في أنواع CVR [#methods-on-cvr-types]

تأتي معظم الأعضاء التي تعيد بيانات اللعبة في أنواع CVR (`Player` و`Avatar` و`Prop` و`AvatarPoint` و`LocalPlayer` وغيرها) على هيئة دوال، ليكون واضحًا في الشيفرة أن كل استدعاء يطلب قيمة من اللعبة. تكفي قراءة القيمة مرّة واحدة في كل إطار وحفظها في متغيّر محلي بدلًا من تكرار استدعاء دالة قراءتها داخل حلقة.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;
using Avatar = CVR.Avatar;   // UnityEngine also has an Avatar type

public partial class ApiShapes : WasmBehaviour
{
    void Start()
    {
        Player player = LocalPlayer.PlayerObject;
        string name    = player.GetUsername();
        short netId    = player.GetNetworkId();
        AvatarPoint view = player.GetViewPoint();
        Avatar avatar  = player.GetWornAvatar();
        Prop[] props   = player.GetSpawnedProps();

        Player wearer  = avatar.GetWearer();
        string avatarId = avatar.GetContentId();
        Transform root = avatar.GetRootTransform();

        foreach (Prop prop in props)
        {
            Player spawner = prop.GetSpawner();
            Debug.Log("[Api] " + prop.GetName() + " by " + spawner.GetNetworkId());
        }

        Debug.Log("[Api] " + name + " " + netId + " " + avatarId + " " + root.position + " " + view.GetPointPosition() + " " + wearer.GetNetworkId());
    }

    void OnPortalCreated(Portal created)
    {
        Player spawner = created.Spawner;         // still a property
        Vector3 where  = created.GetPosition();   // a method
        bool anchored  = created.IsAnchored();
        Debug.Log("[Api] portal by " + spawner.GetNetworkId() + " at " + where + " anchored " + anchored);
    }
}
```

يعمل المثال في نصوص العوالم والعناصر القابلة للاستدعاء. أما في نص برمجي لأفاتار، فيطرح كل من `GetUsername()` و`root.position` استثناءً (انظر [النصوص البرمجية للأفاتارات](permissions.md#avatar-scripts)).

لا تزال هناك بعض الخصائص. يستعلم كل من `LocalPlayer.PlayerObject` و`Networking.Ping` من اللعبة عند كل قراءة. ويحتفظ النوع `Portal` بالخصائص `Spawner` و`RootObject` و`RootTransform` إلى جانب دواله `GetPosition()` و`GetRotation()` و`SetPosition()` و`SetRotation()` و`IsAnchored()`. ويضمّ النوع `World` الدالة `World.GetCurrentWorld()` والخاصيتين `Name` و`ContentId`، لكن استعمال أيٍّ من الثلاثة في نصوص العوالم يفشل في نسخة اللعبة الحالية. تطرح اللعبة `NotImplementedException`، ويصل إلى النص البرمجي على هيئة `WasmRemoteException` بالرسالة `The method or operation is not implemented.`

## الخصائص في أنواع Unity [#properties-on-unity-types]

تحتفظ أنواع Unity المربوطة بخصائصها ودوالها، مثل `transform.position` و`rigidbody.mass` و`light.color` و`text.text` في مكوّن `TextMeshProUGUI`. لا يزال كل وصول إلى أحد الأعضاء استدعاءً للعبة، ولا تعمل دوال الضبط إلا على الكائنات داخل المحتوى الخاص بالنص البرمجي (انظر [الكائنات التي يمكن للنص البرمجي الوصول إليها](permissions.md#reading-and-changing)). لا تتاح جميع أعضاء Unity عبر الربط، وترد الأعضاء المتاحة في [مرجع الأنواع](/wasm/api/types/).

تعمل أنواع القيم مثل `Vector3` و`Quaternion` و`Color` و`Matrix4x4` و`Mathf` بكاملها داخل الوحدة، فلا تستلزم العمليات الحسابية عليها أي استدعاء للعبة.

## نطاقات الأسماء المطلوبة [#namespaces-to-import]

يبدأ كل نص برمجي بكلٍّ من `using CVR;` و`using WasmScripting;`، وتُستخدم أسماء أنواع الواجهة البرمجية دون بادئة نطاق الأسماء. تندرج بعض الأنواع تحت نطاق أسماء في محرّر Unity يختلف عن نطاقها في الوحدة، مثل `Networking` و`SendType`، لذا قد ينجح تصريف الاسم المؤهّل بالكامل في أحد الموضعين ويفشل في الآخر.

| النوع | الاستخدام |
| --- | --- |
| `Networking` | `SendMessage(BufferWriter writer, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` والصيغة نفسها مع `Span<byte>`، و`WillMessageBeDropped(int)` و`NetworkCloggedPercentage()` و`Ping` و`GetServerStartTime()` و`GetServerUptime()` و`GetInstanceOwner()` ومفوّض `OnReceiveMessage`. في نسخة اللعبة الحالية، تعيد `GetServerStartTime()` القيمة 0، فتكون قيمة `GetServerUptime()` هي توقيت Unix الحالي بالملّي ثانية، ولا تعيد `GetInstanceOwner()` لاعبًا فعليًا. انظر [الاتصال عبر الشبكة](networking.md). |
| `BufferWriter` و`BufferReader` | حزم رسائل الشبكة وفكّ حزمها. انظر [BufferReader وBufferWriter](api/buffer-reader-writer.md). |
| `FileStorage` | `ReadFile` و`WriteFile` و`DeleteFile` و`RenameFile` و`FileExists` و`GetFiles` و`GetFileSize` و`GetTotalSize` و`GetTotalCapacity`. لنصوص العوالم فقط بعد موافقة اللاعب. انظر [تخزين الملفات](file-storage.md). |
| `WorldPermissions` | `Request(WorldPermissions)` و`CurrentPermissions`. لنصوص العوالم فقط. انظر [أذونات العالم](world-permissions.md). |
| `WorldSettings` | `SetPropVisibility(bool)` و`SetPlayerVisibility(bool)`. لنصوص العوالم فقط. |
| `WasmUtils` | `GetOwnerContext()` و`GetScopeContext(UnityEngine.Object)` و`GetObjectContext()` التي تعيد نوع المحتوى الذي بُنيت الوحدة له دون الاستعلام من اللعبة. |
| `LocalPlayer` | `PlayerObject` و`GetPlaySpaceScale()` و`GetPlaySpaceOffset()` و`SetHeadHiddenCamera(Camera, bool)` و`Respawn()`. |
| `LocalPlayer.CharacterController` | حركة اللاعب المحلي وجاذبيته وقفزه ونقله الآني وسرعته المتّجهة. انظر [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVRInput` | مدخلات اللاعب المحلي واستبدالها في العوالم. انظر [مدخلات CVR](api/cvr-input.md). |

يوجد النوع `Avatar` بالاسمين `CVR.Avatar` و`UnityEngine.Avatar`، لذا يفشل تصريف الاسم المجرّد `Avatar` عند استيراد نطاقَي الأسماء معًا (`CS0104`). وتُحلّ المشكلة بإضافة `using Avatar = CVR.Avatar;` كما في المثال السابق.

## النسخ المستقلة من القوائم والمصفوفات [#lists-and-arrays-are-copies]

يعيد العضو المربوط الذي يرجع قائمة أو مصفوفة، مثل `Dropdown.options` أو `Mesh.vertices` أو `Renderer.materials`، نسخة جديدة إلى النص البرمجي في كل مرّة. لا يؤثّر تعديل تلك النسخة في اللعبة، مثل `dropdown.options.Add(...)` أو `mesh.vertices[0] = ...`. تُقرأ القيمة في متغيّر وتُعدّل ثم تُسند من جديد (`renderer.materials = mats;`)، أو تُستخدم دالة النوع المخصّصة للتعديل (`dropdown.AddOptions(...)` أو `mesh.SetVertices(...)`). ويختلف الأمر مع الكائنات داخل القائمة، إذ يكون العنصر مثل `Dropdown.OptionData` مرجعًا إلى الكائن الفعلي، ويؤثّر تعديله مباشرةً في اللعبة.

## الاستدعاءات التي ينجح تصريفها بلا أثر [#calls-that-compile-but-do-nothing]

ينجح تصريف `Debug.DrawLine` و`Debug.DrawRay` دون أن ترسما شيئًا. وينجح تصريف الاستدعاءات المخصّصة للعوالم في نصوص العناصر القابلة للاستدعاء والأفاتارات، لكنها تعيد القيم الافتراضية فيها (انظر [كيفية تشغيل النصوص البرمجية](architecture.md#what-only-world-scripts-can-call)). بعض الأعضاء معرّفة في وحدة WASM الخاصة بـ CCK من دون أن تتيحها اللعبة عبر الربط، ومنها جميع أعضاء `CVR.CVRClone`، وترد في صفحة [الأعضاء غير المتاحة](api/not-exposed.md).

## الأسماء التي تغيّرت مواضعها [#names-that-have-moved]

لم يعد `BufferReaderWriter` موجودًا، وتُستخدم `BufferWriter` للكتابة و`BufferReader` للقراءة. وانتقلت `LocalPlayer.SetPosition` و`SetVelocity` و`SetRotation` وسائر استدعاءات الحركة إلى `LocalPlayer.CharacterController`. وأصبحت بيانات اللاعب التي كانت خصائص، مثل `player.Username`، تُقرأ بدوال مثل `player.GetUsername()`.

لا تتطلّب قراءة اسم المستخدم إذنًا. تعتمد `GetUserId()` وحدها على إذن العالم `AccessUserIdentity`، وتعيد من دونه معرّفًا مكوّنًا بالكامل من أصفار.

عندما يفشل استدعاء كان ينجح تصريفه سابقًا بخطأ مثل `error CS1061: 'Player' does not contain a definition for 'Username'`، يُبحث أولًا عن صيغة الدالة المقابلة للاسم (`GetUsername()`)، ثم يُرجع إلى صفحة النوع في [مرجع الأنواع](/wasm/api/types/) أو يُلصق النص البرمجي في [أداة التحقق من النصوص البرمجية](validator.mdx)، التي تعرض الأعضاء الموجودة وتقترح أقرب عضو مطابق.

## صفحات ذات صلة [#related]

تسرد صفحة [واجهة CVR البرمجية](api/cvr-bindings.md) جميع استدعاءات CVR وقواعدها، وتشرح صفحة [كتابة النصوص البرمجية](authoring.md) قواعد أصناف النصوص، وتبيّن صفحة [الكائنات التي يمكن للنص البرمجي الوصول إليها](permissions.md) أسباب طرح الاستثناءات.
