---
title: "Wyszukiwanie komponentów"
description: "Wyszukiwanie z poziomu Lua komponentów według pełnej nazwy typu na obiekcie GameObject oraz jego obiektach podrzędnych lub nadrzędnych."
tags: [lua, recipes]
sourceHash: "62fca6825c37"
---

Każdy obiekt GameObject i większość komponentów udostępniają metody `GetComponent`, `GetComponentInChildren`, `GetComponentInParent`, `GetComponents`, `GetComponentsInChildren`, `GetComponentsInParent` i `TryGetComponent`. Wszystkie przyjmują pełną nazwę typu jako ciąg znaków. Niektóre typy komponentów nie udostępniają tych metod, między innymi komponenty tekstowe TextMeshPro i elementy sterujące interfejsu, takie jak `Button`, `Toggle`, `Slider`, `Dropdown` i `InputField`. W ich przypadku powiąż obiekt GameObject, do którego należą, i wywołaj metody wyszukiwania na nim. Poniższy skrypt sprawdza każdą z metod na bieżącym obiekcie GameObject, jego obiektach podrzędnych i nadrzędnych.

Metody `GetComponentInChildren`, `GetComponentInParent`, `GetComponentsInChildren` i `GetComponentsInParent` przyjmują opcjonalny drugi argument określający, czy wyszukiwanie uwzględnia komponenty na nieaktywnych obiektach GameObject. Wartość domyślna zależy od obiektu, na którym wywołano metodę. Na obiekcie GameObject metody `GetComponentInChildren` i `GetComponentInParent` uwzględniają nieaktywne obiekty, chyba że przekazano `false`. Przy wywołaniu na komponencie takim jak `transform`, a także w przypadku metod `GetComponentsInChildren` i `GetComponentsInParent` na którymkolwiek z tych typów obiektów, nieaktywne obiekty są pomijane, chyba że przekazano `true`. Gdy ma to znaczenie, podaj argument jawnie.

Wielkość liter w nazwie typu nie ma znaczenia. Jeśli nazwa nie pasuje do żadnego typu, w logu skryptu pojawia się `Type <name> not found in game.`, a metoda zwraca `nil` (lub pustą tablicę). Wyszukiwanie może również zwrócić pusty wynik bez wpisu w logu. W przypadku typu istniejącego w grze, lecz pozbawionego powiązania Lua, metoda zwraca `nil` (lub pustą tablicę). Dostępne typy wymienia [Katalog powiązań](../api/bindings). Ponadto metody `GetComponent`, `GetComponentInChildren` i `GetComponentInParent` wywołane na obiekcie GameObject zwracają pustą referencję zamiast `nil`, gdy komponent nie istnieje, więc warunek `if component then` nadal jest spełniony. Sprawdzaj wyniki za pomocą `IsValid(component)`, które we wszystkich tych przypadkach zwraca `false`.

Metody wyszukiwania działają na każdym obiekcie dostępnym dla skryptu. Na komponentach w zawartości zewnętrznej można odczytywać właściwości, ale nie można ich ustawiać. Większość metod wprowadzających zmiany również jest zablokowana, choć niektóre, na przykład `AudioSource.Play` lub `Rigidbody.AddForce`, nadal działają.

Wyszukiwanie może obciążać grę, więc ogranicz jego częstotliwość do niezbędnego minimum. Wykonaj je w `Start` i zachowaj wynik.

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
