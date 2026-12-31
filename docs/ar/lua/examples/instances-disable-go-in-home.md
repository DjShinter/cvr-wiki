---
title: "تعطيل GameObject في العالم الرئيسي"
description: "إخفاء GameObject في المحتوى أثناء وجود اللاعب المحلي في جلسة غير متّصلة بالشبكة لعالمه الرئيسي، باستخدام InstancesAPI.IsHomeInstance وكائن مربوط."
tags: [lua, example]
sourceHash: "67106baf3dd7"
---

يخفي هذا النص البرمجي كائن GameObject أثناء وجود اللاعب في جلسة غير متّصلة بالشبكة لعالمه الرئيسي، مثل لافتة تدعو إلى زيارة العالم وتنتفي فائدتها داخل العالم نفسه. ويوضّح المثال طريقة الوصول إلى كائن آخر عن طريق عنصر Bound Object والتحقّق من نجاح الربط وقراءة حالة الجلسة من `InstancesAPI`.

يعمل النص على أفاتار أو عنصر قابل للاستدعاء أو عالم، بشرط أن يكون الكائن المراد إخفاؤه داخل المحتوى نفسه، لأنّ `SetActive` لا تعمل إلا على كائنات المحتوى الذي ينتمي إليه النص البرمجي.

## الإعداد [#setup]

1. أضف مكوّن `CVR Lua ClientBehaviour` إلى أي GameObject في المحتوى.
2. اضغط Add Bound Object ضمن Bound Objects واكتب `TargetGameObject` اسمًا له واسحب الكائن المراد إخفاؤه إلى حقل القيمة.
3. أنشئ نصًا برمجيًا من نوع CVR Lua Script يتضمّن الشيفرة أدناه واسحبه إلى Script Asset.

## الشيفرة [#code]

```lua
-- Start is called before the first frame update
function Start()
    -- Get the bound GameObject
    local targetGameObject = BoundObjects.TargetGameObject
    if not targetGameObject then
        print("Error! Target GameObject not bound.")
        return
    end

    -- Check if the current instance is the home instance
    local isHomeInstance = InstancesAPI.IsHomeInstance

    if isHomeInstance then
        targetGameObject.SetActive(false)
        print("The current instance is the home instance. Disabling the target GameObject.")
    else
        print("The current instance is not the home instance. The target GameObject remains active.")
    end
end
```

## آلية العمل [#how-it-works]

تكون قيمة `BoundObjects.TargetGameObject` هي `nil` عندما يكون المدخل فارغًا أو يشير إلى كائن خارج المحتوى، لذا يتحقّق النص البرمجي منها أولًا ويطبع رسالة بدلًا من أن يفشل. وبدون هذا التحقّق، سيؤدّي استدعاء `SetActive` على `nil` إلى خطأ يوقف النص.

تكون قيمة `InstancesAPI.IsHomeInstance` هي `true` فقط في جلسة غير متّصلة بالشبكة للعالم الرئيسي، أي النسخة التي تحمّلها اللعبة من العالم الرئيسي للاعب دون الاتصال بخادم، مثلًا عند ضبط Home Instance Privacy (ضمن Settings ثم General) على Offline أو عندما تتعذّر على اللعبة إقامة جلسة متّصلة بالشبكة للاعب. ومع أي إعداد آخر للخصوصية، يؤدّي بدء اللعبة أو الانتقال إلى العالم الرئيسي إلى إنشاء جلسة متّصلة بالشبكة لذلك العالم، وتكون القيمة فيها `false` كما في أي جلسة أخرى. ويقرأ النص القيمة مرة واحدة في `Start`، لذا تعكس النتيجة الجلسة التي حُمّل فيها المحتوى.

لا يحدث التغيير إلا لدى العملاء الذين ينفّذون النص البرمجي. ففي العالم، يشغّله كل لاعب ويتحقّق من حالة جلسته. أما على أفاتار أو عنصر قابل للاستدعاء مع تفعيل خيار التشغيل، فلا يشغّله إلا المالك، ولا يُخفى الكائن إلا على شاشته.

## الاختبار [#test-it]

يُعيّن عالم يحتوي على الكائن عالمًا رئيسيًا، أو يُحضر إليه الأفاتار أو العنصر القابل للاستدعاء، ثم يُضبط Home Instance Privacy على Offline ويُنتقل إلى العالم الرئيسي. عندها يختفي الكائن وتعرض وحدة تحكّم Lua رسالة "Disabling". وفي أي جلسة متّصلة بالشبكة، بما فيها الجلسة التي تنشأ عند الانتقال إلى العالم الرئيسي مع إعداد خصوصية آخر، يبقى الكائن ظاهرًا وتعرض وحدة التحكّم الرسالة الأخرى. وعند ظهور "Target GameObject not bound"، يلزم التحقّق من المدخل في Bound Objects ومراجعة سجل النص البرمجي لمعرفة السبب.
