---
title: "Tekstin näyttäminen käyttöliittymässä Lualla"
description: "Tekstin asettaminen Lualla TextMeshPro- ja TextMeshProUGUI-komponentteihin sekä vanhanmalliseen UI Text -komponenttiin."
tags: [lua, recipes]
sourceHash: "431d6f134f50"
---

Sido tekstiä näyttävä GameObject nimellä `textGameObject`, hae siitä nimellä `TMPro.TextMeshPro`-, `TMPro.TextMeshProUGUI`- tai `UnityEngine.UI.Text`-komponentti ja aseta ominaisuuden `text` arvo. Lataa ensin moduuli, johon komponentti kuuluu (`TextMeshPro` tai `UnityEngine.UI`), jotta haettua komponenttia voi käyttää Luassa. Tekstiobjektin on kuuluttava skriptin omaan sisältöön. Jos skripti yrittää asettaa ominaisuuden `text` arvon muualla, käyttöoikeusvirhe pysäyttää skriptin.

Jos sidot GameObjectin sijaan itse tekstikomponentin (Bound Objects -merkinnän vieressä olevalla C-painikkeella), `GetComponent` voi jättää pois ja asettaa suoraan ominaisuuden `BoundObjects.textGameObject.text` arvon. Peli lataa sidotulle komponentille oikean moduulin.

## TextMeshPro ilman Canvas-komponenttia [#textmeshpro-version-without-canvas]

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

## TextMeshPro Canvas-komponentin kanssa [#textmeshpro-version-with-canvas]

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

## Vanha Unity UI Text -komponentti (käyttöä ei suositella) [#legacy-unity-ui-text-not-recommended]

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

Luassa TextMeshPro-komponenteilla on vain muutamia jäseniä (`text`, `fontSize`, `color`, `alpha`, `alignment`, `outlineColor`, `outlineWidth` ja `SetText`), jotka on lueteltu [sidontaluettelossa](../api/bindings#textmeshpro). Testaa lähettämällä sisältö peliin ja tarkistamalla tekstiobjekti, jossa pitäisi näkyä sana "Success" osana tekstiä. Jos teksti ei näy, päävalikon Lua-konsolista selviää, oliko komponentin arvo `nil` (väärä tyypin nimi tai objekti) vai pysähtyikö skripti virheeseen.
