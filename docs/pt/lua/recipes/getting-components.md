---
title: "Busca de componentes"
description: "Busca de componentes em um GameObject, seus objetos filhos ou objetos acima dele na hierarquia em Lua pelo nome completo do tipo."
tags: [lua, recipes]
sourceHash: "62fca6825c37"
---

Todos os GameObjects e a maioria dos componentes oferecem os métodos `GetComponent`, `GetComponentInChildren`, `GetComponentInParent`, `GetComponents`, `GetComponentsInChildren`, `GetComponentsInParent` e `TryGetComponent`. Todos recebem o nome completo do tipo como string. Alguns tipos de componente não oferecem esses métodos, entre eles os componentes de texto do TextMeshPro e controles de interface como `Button`, `Toggle`, `Slider`, `Dropdown` e `InputField`. Nesses casos, vincule o GameObject ao script e chame os métodos de busca nele. O script abaixo demonstra cada método em buscas no GameObject atual, nos objetos filhos e nos objetos acima dele na hierarquia.

Os métodos `GetComponentInChildren`, `GetComponentInParent`, `GetComponentsInChildren` e `GetComponentsInParent` recebem um segundo argumento opcional que determina se a busca inclui componentes em GameObjects inativos. O comportamento padrão depende do objeto em que o método é chamado. Em um GameObject, `GetComponentInChildren` e `GetComponentInParent` incluem objetos inativos, a menos que o argumento seja `false`. Quando a chamada é feita em um componente, como `transform`, ou quando se usa `GetComponentsInChildren` ou `GetComponentsInParent` em um GameObject ou componente, a busca ignora objetos inativos, a menos que o argumento seja `true`. Informe o argumento explicitamente quando essa distinção for importante.

O nome do tipo não diferencia maiúsculas de minúsculas. Se nenhum tipo corresponder ao nome, o log do script registra `Type <name> not found in game.` e a busca retorna `nil` (ou um array vazio). A busca também pode retornar um resultado vazio sem registrar nada no log. Um tipo que existe no jogo, mas não tem binding para Lua, retorna `nil` (ou um array vazio). O [catálogo de bindings](../api/bindings) lista os tipos que podem ser obtidos. Além disso, quando chamados em um GameObject, `GetComponent`, `GetComponentInChildren` e `GetComponentInParent` retornam uma referência vazia em vez de `nil` quando o componente não existe, de modo que a condição `if component then` ainda é verdadeira. Verifique os resultados com `IsValid(component)`, que retorna `false` em todos esses casos.

As buscas funcionam em qualquer objeto acessível pelo script. Em componentes fora do conteúdo ao qual o script pertence, é possível ler propriedades, mas não defini-las. A maioria dos métodos que alteram o estado também é bloqueada, embora alguns, como `AudioSource.Play` e `Rigidbody.AddForce`, funcionem nesses componentes.

Como essas buscas podem ter um custo alto, evite repeti-las sem necessidade. Faça-as em `Start` e guarde o resultado.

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
