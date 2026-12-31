---
title: "컴포넌트 조회"
description: "Lua에서 전체 타입 이름으로 게임 오브젝트와 그 자식 또는 부모에 연결된 컴포넌트를 조회하는 방법입니다."
tags: [lua, recipes]
sourceHash: "62fca6825c37"
---

모든 게임 오브젝트와 대부분의 컴포넌트는 `GetComponent`, `GetComponentInChildren`, `GetComponentInParent`, `GetComponents`, `GetComponentsInChildren`, `GetComponentsInParent`, `TryGetComponent` 메서드를 제공합니다. 각 메서드에는 네임스페이스를 포함한 전체 타입 이름을 문자열로 전달합니다. TextMeshPro 텍스트 컴포넌트나 `Button`, `Toggle`, `Slider`, `Dropdown`, `InputField`와 같은 UI 컨트롤 등 일부 컴포넌트 타입에는 이 메서드가 없으므로 해당 게임 오브젝트를 연결하고 그 오브젝트에서 조회 메서드를 호출합니다. 아래 스크립트는 현재 게임 오브젝트와 그 자식 및 부모를 대상으로 각 메서드를 호출합니다.

`GetComponentInChildren`, `GetComponentInParent`, `GetComponentsInChildren`, `GetComponentsInParent`에는 비활성 게임 오브젝트의 컴포넌트까지 찾을지 지정하는 두 번째 인수를 선택적으로 전달할 수 있습니다. 기본값은 호출 대상에 따라 달라집니다. 게임 오브젝트에서 `GetComponentInChildren`이나 `GetComponentInParent`를 호출하면 `false`를 전달하지 않는 한 비활성 오브젝트도 조회합니다. `transform`과 같은 컴포넌트에서 호출할 때는 `true`를 전달해야 비활성 오브젝트를 조회합니다. `GetComponentsInChildren`과 `GetComponentsInParent`는 어느 쪽에서 호출하든 같은 방식으로 비활성 오브젝트를 제외합니다. 비활성 오브젝트의 포함 여부가 중요하다면 인수를 명시합니다.

타입 이름은 대소문자를 구분하지 않습니다. 일치하는 타입이 없으면 스크립트 로그에 `Type <name> not found in game.`이 기록되고 조회 결과로 `nil`(또는 빈 배열)이 반환됩니다. 로그에 아무것도 기록되지 않고 조회 결과가 비어 있을 수도 있습니다. 게임에는 존재하지만 Lua 바인딩이 없는 타입을 조회하면 `nil`(또는 빈 배열)이 반환됩니다. 조회할 수 있는 타입 목록은 [바인딩 목록](../api/bindings)에 나와 있습니다. 게임 오브젝트에서 `GetComponent`, `GetComponentInChildren`, `GetComponentInParent`를 호출할 때 해당 컴포넌트가 없으면 `nil` 대신 빈 참조를 반환하므로 `if component then` 조건도 통과합니다. 이 모든 경우에 `false`를 반환하는 `IsValid(component)`로 결과를 확인합니다.

스크립트에서 접근할 수 있는 모든 오브젝트를 조회할 수 있습니다. 스크립트가 속한 콘텐츠 밖의 컴포넌트에서는 속성을 읽을 수 있지만 설정할 수 없으며, 상태를 변경하는 대부분의 메서드도 차단됩니다. 다만 `AudioSource.Play`나 `Rigidbody.AddForce` 등 일부 메서드는 그곳에서도 사용할 수 있습니다.

컴포넌트 조회에는 처리 비용이 많이 들 수 있으므로 필요한 횟수만큼만 호출합니다. `Start`에서 조회하고 그 결과를 보관해 사용합니다.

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
