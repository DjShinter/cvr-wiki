---
title: "البحث عن المكوّنات"
description: "البحث من Lua عن المكوّنات باسم النوع الكامل في GameObject أو الكائنات المتفرّعة منه أو التي تعلوه في التسلسل الهرمي."
tags: [lua, recipes]
sourceHash: "62fca6825c37"
---

يتيح كل كائن من نوع GameObject ومعظم المكوّنات الدوال `GetComponent` و`GetComponentInChildren` و`GetComponentInParent` و`GetComponents` و`GetComponentsInChildren` و`GetComponentsInParent` و`TryGetComponent`، وتتلقّى كل دالة اسم النوع الكامل في سلسلة نصية. لا تتاح هذه الدوال في بعض أنواع المكوّنات، ومنها مكوّنات النص في TextMeshPro وعناصر الواجهة مثل `Button` و`Toggle` و`Slider` و`Dropdown` و`InputField`، لذا يُربط كائن GameObject الذي يحمل المكوّن وتُستدعى الدوال عليه. يجرّب النص البرمجي الآتي كل دالة للبحث في GameObject الحالي والكائنات المتفرّعة منه والتي تعلوه في التسلسل الهرمي.

تقبل الدوال `GetComponentInChildren` و`GetComponentInParent` و`GetComponentsInChildren` و`GetComponentsInParent` وسيطًا ثانيًا اختياريًا يحدّد ما إذا كان البحث يشمل المكوّنات الموجودة في كائنات GameObject غير النشطة. وتختلف القيمة الافتراضية حسب الكائن الذي تُستدعى عليه الدالة. عند استدعاء `GetComponentInChildren` و`GetComponentInParent` على GameObject، يشمل البحث الكائنات غير النشطة ما لم يُمرَّر `false`. أما عند استدعائهما على مكوّن مثل `transform`، أو استدعاء `GetComponentsInChildren` و`GetComponentsInParent` على أي من النوعين، فتُستبعد الكائنات غير النشطة ما لم يُمرَّر `true`. يُفضّل تمرير الوسيط صراحةً عندما يكون لهذا الفرق أثر في النتيجة.

لا يتأثر اسم النوع بحالة الأحرف. إذا لم يطابق أي نوع، تظهر الرسالة `Type <name> not found in game.` في سجل النص البرمجي وتعيد دالة البحث `nil` (أو مصفوفة فارغة). وقد يعود البحث بنتيجة فارغة دون تسجيل رسالة. فإذا كان النوع موجودًا في اللعبة لكنه غير مربوط بـ Lua، تعيد الدالة `nil` (أو مصفوفة فارغة). وترد الأنواع المتاحة في [دليل الربط](../api/bindings). كذلك عند استدعاء `GetComponent` أو `GetComponentInChildren` أو `GetComponentInParent` على GameObject لا يحمل المكوّن المطلوب ولا يوجد المكوّن في نطاق البحث، تعيد الدالة مرجعًا فارغًا بدلًا من `nil`، لذا يظل الشرط `if component then` متحققًا. وللتحقّق من النتائج تُستخدم `IsValid(component)` التي تعيد `false` في جميع هذه الحالات.

تعمل دوال البحث على أي كائن يمكن للنص البرمجي الوصول إليه. ويمكن قراءة خصائص المكوّنات الموجودة خارج المحتوى الذي يتبعه النص البرمجي دون تعيينها. كما تُحظر معظم الدوال التي تُجري تعديلات، مع بقاء بعض الدوال متاحة مثل `AudioSource.Play` أو `Rigidbody.AddForce`.

قد تستهلك عمليات البحث هذه قدرًا كبيرًا من موارد المعالجة، لذا يُفضّل تنفيذها في `Start` والاحتفاظ بالنتيجة لتجنّب تكرار البحث دون حاجة.

```lua
UnityEngine = require "UnityEngine"

function Start()

    -- Define the source as the current GameObject
    -- You can also use 'transform' as the source since both GameObjects and Components share the same methods
    local source = gameObject;
    -- local source = transform;

    -- Example 1: GetComponent
    -- Attempts to retrieve the Transform component attached to the current GameObject
    local transformComponent = source.GetComponent("UnityEngine.Transform")
    print("component.GetComponent(\"UnityEngine.Transform\"): ", transformComponent, ", IsNull: ", transformComponent == nil)

    -- Example 2: GetComponentInChildren
    -- Attempts to retrieve the Transform component from the current GameObject or any of its children
    -- (on a GameObject this includes inactive children, on a component such as transform it skips them)
    transformComponent = source.GetComponentInChildren("UnityEngine.Transform")
    print("component.GetComponentInChildren(\"UnityEngine.Transform\"): ", transformComponent, ", IsNull: ", transformComponent == nil)

    -- Example 3: GetComponentInChildren (include inactive children)
    -- Attempts to retrieve the Transform component from the current GameObject or any of its children, including inactive ones
    transformComponent = source.GetComponentInChildren("UnityEngine.Transform", true)
    print("component.GetComponentInChildren(\"UnityEngine.Transform\", true): ", transformComponent, ", IsNull: ", transformComponent == nil)

    -- Example 4: GetComponentInParent
    -- Attempts to retrieve the Transform component from the current GameObject or any of its parents
    -- (on a GameObject this includes inactive parents, on a component it skips them)
    transformComponent = source.GetComponentInParent("UnityEngine.Transform")
    print("component.GetComponentInParent(\"UnityEngine.Transform\"): ", transformComponent, ", IsNull: ", transformComponent == nil)

    -- Example 5: GetComponents
    -- Retrieves all Transform components attached to the current GameObject
    local transformComponents = source.GetComponents("UnityEngine.Transform")
    print("source.GetComponents(\"UnityEngine.Transform\"): ", transformComponents, ", IsNull: ", transformComponents == nil, ", Count: ", #transformComponents)
    for index, idxTransform in ipairs(transformComponents) do
        print(string.format(" - Entry %d: Transform: %s, IsNull: %s", index, tostring(idxTransform), tostring(idxTransform == nil)))
    end

    -- Example 6: GetComponentsInChildren
    -- Retrieves all Transform components from the current GameObject and its children
    transformComponents = source.GetComponentsInChildren("UnityEngine.Transform")
    print("source.GetComponentsInChildren(\"UnityEngine.Transform\"): ", transformComponents, ", IsNull: ", transformComponents == nil, ", Count: ", #transformComponents)
    for index, idxTransform in ipairs(transformComponents) do
        print(string.format(" - Entry %d: Transform: %s, IsNull: %s", index, tostring(idxTransform), tostring(idxTransform == nil)))
    end

    -- Example 7: GetComponentsInParent
    -- Retrieves all Transform components from the current GameObject and its parents
    transformComponents = source.GetComponentsInParent("UnityEngine.Transform")
    print("source.GetComponentsInParent(\"UnityEngine.Transform\"): ", transformComponents, ", IsNull: ", transformComponents == nil, ", Count: ", #transformComponents)
    for index, idxTransform in ipairs(transformComponents) do
        print(string.format(" - Entry %d: Transform: %s, IsNull: %s", index, tostring(idxTransform), tostring(idxTransform == nil)))
    end

    -- Example 8: TryGetComponent
    -- Safely attempts to retrieve the Transform component and checks if it was successful
    local hasTransform
    hasTransform, transformComponent = source.TryGetComponent("UnityEngine.Transform")
    print("source.TryGetComponent(\"UnityEngine.Transform\"): ", transformComponent, ", IsNull: ", transformComponent == nil, ", hasComponent: ", hasTransform)
end
```
