---
title: "Exibição de texto na interface"
description: "Definição do texto dos componentes TextMeshPro, TextMeshProUGUI ou UI Text legado em Lua."
tags: [lua, recipes]
sourceHash: "431d6f134f50"
---

Para exibir texto a partir de um script, vincule o GameObject de texto como `textGameObject`, obtenha o componente pelo nome (`TMPro.TextMeshPro`, `TMPro.TextMeshProUGUI` ou `UnityEngine.UI.Text`) e defina `text`. Primeiro, carregue o módulo ao qual o componente pertence (`TextMeshPro` ou `UnityEngine.UI`) para que o componente retornado funcione em Lua. O objeto de texto precisa fazer parte do mesmo conteúdo que o script. Definir `text` em qualquer outro conteúdo gera um erro de acesso e interrompe a execução do script.

Caso o próprio componente de texto seja vinculado, em vez do GameObject ao qual ele pertence (pelo botão C ao lado da entrada em Bound Objects), é possível dispensar `GetComponent` e definir `BoundObjects.textGameObject.text` diretamente. O jogo carrega o módulo correspondente ao componente vinculado.

## TextMeshPro (versão sem canvas) [#textmeshpro-version-without-canvas]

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

## TextMeshPro (versão com canvas) [#textmeshpro-version-with-canvas]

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

## Unity UI Text legado (uso não recomendado) [#legacy-unity-ui-text-not-recommended]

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

Os componentes TextMeshPro em Lua oferecem poucos membros (`text`, `fontSize`, `color`, `alpha`, `alignment`, `outlineColor`, `outlineWidth` e `SetText`), listados no [catálogo de bindings](../api/bindings#textmeshpro). Para testar, envie o conteúdo e observe o objeto de texto, que deve exibir a linha com "Success". Se ela não aparecer, o console Lua no menu principal indica se o componente retornado foi `nil` (nome do tipo ou objeto incorreto) ou se a execução do script foi interrompida por um erro.
