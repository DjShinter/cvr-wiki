---
title: إعدادات العالم
description: "تتيح CVR.WorldSettings لنص العالم إخفاء العناصر القابلة للاستدعاء أو اللاعبين الآخرين عن اللاعب المحلي لعرض أو غرفة هادئة، وما يراه اللاعب حينئذ."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "1ab004f43061"
---

تتيح `CVR.WorldSettings` لنص برمجي في العالم إخفاء العناصر القابلة للاستدعاء أو اللاعبين الآخرين عن اللاعب المحلي، في قاعة سينما أو أثناء عرض أو عند حلّ لغز فردي مثلًا. يقتصر أثر الدالتين على ما يراه العميل المحلي، ولا تعملان إلا في النصوص البرمجية للعوالم.

## الأعضاء [#members]

```csharp
namespace CVR
{
    public static class WorldSettings
    {
        public static void SetPropVisibility(bool visibility);
        public static void SetPlayerVisibility(bool visibility);
    }
}
```

تتضمّن نسخة الصنف في CCK أيضًا `SetPropUsability` و`SetPenVisibility` و`SetPenUsability`، لكن تعريفاتها معطّلة بالتعليقات، فلا تتاح للنص البرمجي.

في نصوص الأفاتارات والعناصر القابلة للاستدعاء، ينجح تصريف الاستدعاءين من دون أي أثر. لا توجد دالة لقراءة قيمة أيّ منهما ولا حدث مرتبط بها، لذا تُحفظ القيم المضبوطة في حقول النص البرمجي نفسه. لا يحدث شيء ولا تظهر رسالة عند استدعاء إحدى الدالتين بقيمتها الحالية.

## إظهار العناصر القابلة للاستدعاء [#prop-visibility]

يترتّب على `SetPropVisibility(false)` أربعة تغييرات لدى العميل المحلي. إذا كان اللاعب قد استدعى عناصر، تُحذف لدى الجميع، وتظهر في شاشة العرض الرسالة "Your props were removed" مع "This world hides props for you". وتتوقّف اللعبة عن عرض عناصر اللاعبين الآخرين مع إبقائها محمّلة، فتعود إلى الظهور فورًا لاحقًا. ويُمنع استدعاء العناصر، وترفض اللعبة العملية بسبب "This world hides props for you". أما العناصر التي يستدعيها الآخرون أثناء الإخفاء، فتؤجّل اللعبة تنزيلها حتى إعادة إظهار العناصر.

تعيد `SetPropVisibility(true)` تفعيل العناصر وتسمح بتنزيل العناصر المنتظرة وإظهارها. لا يستعيد اللاعب عناصره المحذوفة، بل يلزمه استدعاؤها من جديد.

## إظهار اللاعبين [#player-visibility]

تعطّل `SetPlayerVisibility(false)` جميع اللاعبين الآخرين لدى العميل المحلي، بما في ذلك أفاتاراتهم وأصواتهم، ويظلّ مخفيًا كل من ينضمّ إلى الجلسة أو يغيّر أفاتاره لاحقًا. تظهر في شاشة العرض الرسالة "Player visibility changed by world!" مع "Other players are now hidden for you". وتعيد `SetPlayerVisibility(true)` إظهارهم مع الرسالة "Other players are now visible for you".

يظلّ بإمكان اللاعبين الآخرين رؤية هذا اللاعب وسماع صوته، لأن الإعداد يخصّ عميله وحده. ولا تتأثّر العناصر القابلة للاستدعاء.

## اللاعبون الذين يتأثّرون بالإعداد [#who-it-affects]

يعمل النص البرمجي للعالم لدى كل عميل، لذا فإن استدعاء الدالة من دون شرط يخفي العناصر أو اللاعبين لدى جميع من في الجلسة، كلٌّ على جهازه. لقصر الأثر على لاعب واحد، يُتّخذ القرار لدى عميل ذلك اللاعب، عند دخول اللاعب المحلي إلى حيّز تشغيل مثلًا.

يُضاف النص البرمجي التالي إلى مكوّن Collider يعمل بوصفه حيّز تشغيل في العالم، فيخفي اللاعبين الآخرين عن كل من يقف في الحيّز ويعيد إظهارهم عند مغادرته:

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class QuietZone : WasmBehaviour
{
    bool hidden;

    void OnPlayerTriggerEnter(Player player)
    {
        if (player != LocalPlayer.PlayerObject || hidden) return;
        WorldSettings.SetPlayerVisibility(false);
        hidden = true;
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player != LocalPlayer.PlayerObject || !hidden) return;
        WorldSettings.SetPlayerVisibility(true);
        hidden = false;
    }

    void OnDisable()
    {
        if (!hidden) return;
        WorldSettings.SetPlayerVisibility(true);
        hidden = false;
    }
}
```

## الإعداد من دون نص برمجي [#without-a-script]

يضمّ مكوّن `CVRWorld` في العالم دالتين عامّتين تؤدّيان الوظيفة نفسها، وهما `SetPlayerPropVisibility(bool)` و`SetPlayerRemotePlayerVisibility(bool)`. تقبل اللعبة كلتيهما في أحداث UnityEvents في العوالم، لذا يمكن استدعاؤهما من زرّ أو كائن تفاعلي من دون كتابة شيفرة.

## إعادة ضبط الإعدادات [#when-it-resets]

تعود القيمتان إلى وضع الإظهار عند مغادرة اللاعب للعالم، فلا يمتدّ أثرهما إلى العالم التالي. وتظلّ القيم المضبوطة سارية داخل العالم إلى حين تغييرها، لذا ينبغي دائمًا استعادة الإظهار عند انتهاء المشهد الذي استلزم الإخفاء، وكذلك في `OnDisable` كما في المثال السابق.

## الاختبار [#testing]

يضع Build & Test اللاعب وحده في جلسة اختبار محلية، ولا يمكن لعميل ثانٍ الانضمام إليها. يتطلّب الاختبار رفع العالم والانضمام إلى الجلسة نفسها من عميل ثانٍ. ينبغي التحقّق من ظهور رسالة شاشة العرض مرّة واحدة لكل تغيير، ومن اختفاء عنصر استدعاه العميل الثاني ثم عودته، ومن استمرار العميل الثاني في رؤية الأول رغم إخفاء اللاعبين لدى الأول. لا يظهر شيء من ذلك في وضع Play Mode في Unity، لأن العناصر واللاعبين وشاشة العرض لا توجد إلا في اللعبة.

## صفحات ذات صلة [#related]

تغطّي صفحة [واجهة CVR البرمجية](cvr-bindings.md#worldsettings) بقية واجهة ChilloutVR البرمجية، وتشرح صفحة [الأحداث](../events.md) الحدثين `OnPlayerTriggerEnter` و`OnPlayerTriggerExit`.
