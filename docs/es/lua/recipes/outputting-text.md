---
title: "Texto en la interfaz"
description: "Uso de Lua para asignar texto a TextMeshPro, TextMeshProUGUI o al componente clásico UI Text."
tags: [lua, recipes]
sourceHash: "431d6f134f50"
---

Para mostrar texto desde un script, se vincula el GameObject de texto con el nombre `textGameObject`, se busca por nombre el componente `TMPro.TextMeshPro`, `TMPro.TextMeshProUGUI` o `UnityEngine.UI.Text` y se asigna el mensaje a `text`. Primero se carga el módulo al que pertenece el componente (`TextMeshPro` o `UnityEngine.UI`) para que el componente devuelto funcione en Lua. El objeto de texto debe pertenecer al mismo contenido que el script, ya que asignar un valor a `text` fuera de ese contenido provoca un error de acceso y detiene el script.

Si se vincula el propio componente de texto en lugar de su GameObject (con el botón C junto a la entrada de Bound Objects), se puede omitir `GetComponent` y asignar el mensaje directamente a `BoundObjects.textGameObject.text`. El juego carga el módulo correspondiente a cada componente vinculado.

## TextMeshPro (sin Canvas) [#textmeshpro-version-without-canvas]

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

## TextMeshPro (con Canvas) [#textmeshpro-version-with-canvas]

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

## Unity UI Text clásico (desaconsejado) [#legacy-unity-ui-text-not-recommended]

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

Los componentes de TextMeshPro ofrecen pocos miembros en Lua (`text`, `fontSize`, `color`, `alpha`, `alignment`, `outlineColor`, `outlineWidth` y `SetText`), recogidos en el [catálogo de enlaces de la API](../api/bindings#textmeshpro). Para probar el script, se sube el contenido y se comprueba que el objeto de texto muestra la línea con «Success». Si no aparece, la consola de Lua del menú principal indica si el componente era `nil` (nombre de tipo u objeto incorrecto) o si el script se detuvo por un error.
