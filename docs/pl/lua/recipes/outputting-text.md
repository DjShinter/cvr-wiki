---
title: "Wyświetlanie tekstu w interfejsie"
description: "Ustawianie tekstu z poziomu Lua w komponentach TextMeshPro, TextMeshProUGUI i starszym komponencie UI Text."
tags: [lua, recipes]
sourceHash: "431d6f134f50"
---

Aby wyświetlić tekst ze skryptu, powiąż obiekt GameObject z tekstem pod nazwą `textGameObject`, pobierz jego komponent `TMPro.TextMeshPro`, `TMPro.TextMeshProUGUI` lub `UnityEngine.UI.Text` według nazwy typu i ustaw właściwość `text`. Najpierw wczytaj moduł, z którego pochodzi komponent (`TextMeshPro` lub `UnityEngine.UI`), aby móc korzystać z pobranego komponentu w Lua. Obiekt z tekstem musi znajdować się w zawartości, do której należy skrypt. Ustawienie `text` w zawartości zewnętrznej powoduje błąd dostępu i zatrzymuje skrypt.

Jeśli powiązany jest sam komponent tekstowy zamiast jego obiektu GameObject (za pomocą przycisku C obok wpisu na liście Bound Objects), można pominąć `GetComponent` i ustawić bezpośrednio `BoundObjects.textGameObject.text`. Gra sama wczytuje odpowiedni moduł dla powiązanego komponentu.

## TextMeshPro bez komponentu Canvas [#textmeshpro-version-without-canvas]

```lua
UnityEngine = require("UnityEngine")
TextMeshPro = require("TextMeshPro")

function Start()
    -- Bind the gameObject and use GetComponent
    local textGameObject = BoundObjects.textGameObject
    print(textGameObject)
    local textComponentFromGameObject = textGameObject.GetComponent("TMPro.TextMeshPro")
    print(textComponentFromGameObject)

    -- Change text
    textComponentFromGameObject.text = "TextMeshPro - Success"
end
```

## TextMeshPro z komponentem Canvas [#textmeshpro-version-with-canvas]

```lua
UnityEngine = require("UnityEngine")
TextMeshPro = require("TextMeshPro")

function Start()
    -- Bind the gameObject and use GetComponent
    local textGameObject = BoundObjects.textGameObject
    print(textGameObject)
    local textComponentFromGameObject = textGameObject.GetComponent("TMPro.TextMeshProUGUI")
    print(textComponentFromGameObject)

    -- Change text
    textComponentFromGameObject.text = "TextMeshProUGUI - Success"
end
```

## Starszy komponent Unity UI Text (użycie niezalecane) [#legacy-unity-ui-text-not-recommended]

```lua
UnityEngine = require("UnityEngine")
UI = require("UnityEngine.UI")

function Start()
    -- Bind the gameObject and use GetComponent
    local textGameObject = BoundObjects.textGameObject
    print(textGameObject)
    local textComponentFromGameObject = textGameObject.GetComponent("UnityEngine.UI.Text")
    print(textComponentFromGameObject)

    -- Change text
    textComponentFromGameObject.text = "Text (Legacy) - Success"
end
```

Komponenty TextMeshPro w Lua udostępniają tylko kilka składowych (`text`, `fontSize`, `color`, `alpha`, `alignment`, `outlineColor`, `outlineWidth` i `SetText`), wymienionych w [Katalogu powiązań](../api/bindings#textmeshpro). Aby przetestować skrypt, prześlij zawartość i sprawdź obiekt z tekstem. Powinien wyświetlić wiersz ze słowem „Success”. Jeśli tak się nie stanie, konsola Lua w menu głównym pozwala sprawdzić, czy komponent miał wartość `nil` (niepoprawna nazwa typu lub niewłaściwy obiekt), czy skrypt został zatrzymany z powodu błędu.
