---
title: "Получение компонентов"
description: "Поиск компонентов в Lua по полному имени типа на игровом объекте, его дочерних и родительских объектах."
tags: [lua, recipes]
sourceHash: "62fca6825c37"
---

У каждого игрового объекта и большинства компонентов есть методы `GetComponent`, `GetComponentInChildren`, `GetComponentInParent`, `GetComponents`, `GetComponentsInChildren`, `GetComponentsInParent` и `TryGetComponent`. Все они принимают полное имя типа в виде строки. У некоторых типов компонентов, в том числе у текстовых компонентов TextMeshPro и элементов интерфейса вроде `Button`, `Toggle`, `Slider`, `Dropdown` и `InputField`, этих методов нет. В таком случае привяжите игровой объект с компонентом и вызывайте методы поиска на нём. В примере ниже скрипт использует каждый метод для поиска на текущем игровом объекте, его дочерних и родительских объектах.

Методы `GetComponentInChildren`, `GetComponentInParent`, `GetComponentsInChildren` и `GetComponentsInParent` принимают необязательный второй аргумент, который определяет, будут ли найдены компоненты на неактивных игровых объектах. Значение по умолчанию зависит от того, на чём вызван метод. При вызове на игровом объекте `GetComponentInChildren` и `GetComponentInParent` учитывают неактивные объекты, если не передать `false`. При вызове на компоненте, например `transform`, а также при вызове `GetComponentsInChildren` и `GetComponentsInParent` в обоих случаях неактивные объекты пропускаются, если не передать `true`. Когда это различие важно, задавайте аргумент явно.

Регистр символов в имени типа не имеет значения. Если имя не соответствует ни одному типу, в журнал скрипта записывается `Type <name> not found in game.`, а метод возвращает `nil` (или пустой массив). Поиск может вернуть пустой результат и без записи в журнал. Если тип есть в игре, но для него нет привязки Lua, метод возвращает `nil` (или пустой массив). Доступные типы перечислены в [каталоге привязок](../api/bindings). При поиске на игровом объекте `GetComponent`, `GetComponentInChildren` и `GetComponentInParent` возвращают пустую ссылку вместо `nil`, если нужного компонента нет, поэтому условие `if component then` всё равно считается истинным. Проверяйте результат с помощью `IsValid(component)`, который во всех перечисленных случаях возвращает `false`.

Методы поиска работают на любом объекте, к которому у скрипта есть доступ. У компонентов за пределами собственного контента можно читать свойства, но нельзя их изменять. Большинство методов, изменяющих состояние объектов, тоже заблокировано, хотя некоторые, например `AudioSource.Play` и `Rigidbody.AddForce`, доступны и там.

Поиск компонентов может требовать значительных ресурсов, поэтому не выполняйте его чаще необходимого. Найдите компоненты в `Start` и сохраните результат.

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
