---
title: "Recherche de composants"
description: "Recherche depuis Lua des composants d’un GameObject, de ses enfants ou de ses parents par nom de type complet."
tags: [lua, recipes]
sourceHash: "62fca6825c37"
---

Tous les GameObjects et la plupart des composants disposent des méthodes `GetComponent`, `GetComponentInChildren`, `GetComponentInParent`, `GetComponents`, `GetComponentsInChildren`, `GetComponentsInParent` et `TryGetComponent`. Toutes acceptent le nom complet du type sous forme de chaîne de caractères. Certains types de composants en sont dépourvus, notamment les composants de texte TextMeshPro et les contrôles d’interface comme `Button`, `Toggle`, `Slider`, `Dropdown` et `InputField`. Dans ce cas, liez leur GameObject et appelez les méthodes de recherche sur celui-ci. Le script ci-dessous essaie chacune de ces méthodes sur le GameObject courant, ses enfants et ses parents.

`GetComponentInChildren`, `GetComponentInParent`, `GetComponentsInChildren` et `GetComponentsInParent` acceptent un deuxième argument facultatif qui détermine si la recherche inclut les composants des GameObjects inactifs. La valeur par défaut dépend de l’objet sur lequel la méthode est appelée. Sur un GameObject, `GetComponentInChildren` et `GetComponentInParent` incluent les objets inactifs sauf si l’argument vaut `false`. En revanche, sur un composant comme `transform`, ainsi que pour `GetComponentsInChildren` et `GetComponentsInParent` sur les deux types d’objets, la recherche ignore les objets inactifs sauf si l’argument vaut `true`. Précisez explicitement cet argument lorsque le comportement importe.

Le nom du type ne tient pas compte de la casse. S’il ne correspond à aucun type, le journal du script affiche `Type <name> not found in game.` et la recherche renvoie `nil` (ou un tableau vide). Une recherche peut aussi ne donner aucun résultat sans produire de message dans le journal. Un type présent dans le jeu mais dépourvu de liaison Lua donne pour résultat `nil` (ou un tableau vide). Le [Catalogue des liaisons](../api/bindings) répertorie les types accessibles. Sur un GameObject, `GetComponent`, `GetComponentInChildren` et `GetComponentInParent` renvoient une référence vide plutôt que `nil` si le composant est absent, de sorte que la condition `if component then` reste vraie. Vérifiez les résultats avec `IsValid(component)`, qui renvoie `false` dans tous ces cas.

Les méthodes de recherche fonctionnent sur tous les objets auxquels le script peut accéder. Pour les composants extérieurs à son propre contenu, le script peut lire les propriétés, mais ne peut pas les modifier. La plupart des méthodes qui modifient l’état des objets sont également bloquées, à quelques exceptions près, comme `AudioSource.Play` et `Rigidbody.AddForce`.

Ces recherches peuvent être coûteuses. Limitez leur fréquence en les effectuant dans `Start` et en conservant le résultat.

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
