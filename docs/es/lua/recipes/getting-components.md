---
title: "Búsqueda de componentes"
description: "Búsqueda desde Lua de componentes por el nombre completo del tipo en un GameObject, sus hijos o sus antecesores."
tags: [lua, recipes]
sourceHash: "62fca6825c37"
---

Todos los GameObject y la mayoría de los componentes ofrecen los métodos `GetComponent`, `GetComponentInChildren`, `GetComponentInParent`, `GetComponents`, `GetComponentsInChildren`, `GetComponentsInParent` y `TryGetComponent`. Todos reciben una cadena con el nombre completo del tipo. Algunos tipos de componentes carecen de estos métodos, entre ellos los componentes de texto de TextMeshPro y controles de interfaz como `Button`, `Toggle`, `Slider`, `Dropdown` e `InputField`. En esos casos se vincula su GameObject y se realizan las búsquedas desde él. El siguiente script prueba cada método en el GameObject actual, sus hijos y sus antecesores.

Los métodos `GetComponentInChildren`, `GetComponentInParent`, `GetComponentsInChildren` y `GetComponentsInParent` admiten un segundo argumento opcional que determina si la búsqueda encuentra componentes de GameObject inactivos. El valor predeterminado depende del objeto desde el que se hace la llamada. En un GameObject, `GetComponentInChildren` y `GetComponentInParent` incluyen los objetos inactivos salvo que se pase `false`. En un componente como `transform`, y en las llamadas a `GetComponentsInChildren` y `GetComponentsInParent` desde cualquiera de los dos, quedan excluidos los objetos inactivos salvo que se pase `true`. Cuando esta distinción es importante, conviene especificar el argumento.

El nombre del tipo no distingue entre mayúsculas y minúsculas. Si no coincide con ningún tipo, en el registro del script aparece `Type <name> not found in game.` y la búsqueda devuelve `nil` (o un arreglo vacío). Una búsqueda también puede devolver un resultado vacío sin escribir nada en el registro. Si un tipo existe en el juego pero carece de un enlace de Lua, se devuelve `nil` (o un arreglo vacío). El [catálogo de enlaces de la API](../api/bindings) recoge los tipos disponibles. Además, en un GameObject, `GetComponent`, `GetComponentInChildren` y `GetComponentInParent` devuelven una referencia vacía en lugar de `nil` cuando el componente no existe, por lo que la condición `if component then` se sigue cumpliendo. Los resultados se comprueban con `IsValid(component)`, que devuelve `false` en todos estos casos.

Las búsquedas funcionan en cualquier objeto al que tenga acceso el script. En los componentes ajenos a su propio contenido se pueden leer las propiedades, pero no modificarlas, y también se bloquea la mayoría de los métodos que realizan cambios, aunque algunos, como `AudioSource.Play` o `Rigidbody.AddForce`, siguen funcionando.

Estas búsquedas pueden ser costosas, por lo que conviene realizarlas solo cuando sean necesarias, por ejemplo en `Start`, y guardar el resultado para reutilizarlo.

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
