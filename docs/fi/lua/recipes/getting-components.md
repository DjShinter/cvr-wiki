---
title: "Komponenttien haku Luassa"
description: "Komponenttien haku Lualla GameObjectista, sen lapsiobjekteista ja hierarkiassa ylempänä olevista objekteista tyypin täydellisellä nimellä."
tags: [lua, recipes]
sourceHash: "62fca6825c37"
---

Kaikissa GameObjecteissa ja useimmissa komponenteissa on hakumetodit `GetComponent`, `GetComponentInChildren`, `GetComponentInParent`, `GetComponents`, `GetComponentsInChildren`, `GetComponentsInParent` ja `TryGetComponent`. Ne kaikki ottavat vastaan tyypin täydellisen nimen merkkijonona. Joistakin komponenttityypeistä metodit puuttuvat, kuten TextMeshPro-tekstikomponenteista ja käyttöliittymän ohjauskomponenteista `Button`, `Toggle`, `Slider`, `Dropdown` ja `InputField`. Sido tällöin niiden GameObject ja kutsu sen hakumetodeja. Alla oleva skripti kokeilee kutakin metodia nykyisestä GameObjectista, sen lapsiobjekteista ja hierarkiassa ylempänä olevista objekteista.

Metodeille `GetComponentInChildren`, `GetComponentInParent`, `GetComponentsInChildren` ja `GetComponentsInParent` voi antaa valinnaisen toisen argumentin, joka määrää, löydetäänkö myös ei-aktiivisten GameObjectien komponentit. Oletus riippuu kutsun kohteesta. GameObjectin metodit `GetComponentInChildren` ja `GetComponentInParent` ottavat mukaan ei-aktiiviset objektit, ellei argumentiksi anneta arvoa `false`. Jos näitä metodeja kutsutaan komponentista, kuten `transform`, tai metodeja `GetComponentsInChildren` ja `GetComponentsInParent` kummastakin kohdetyypistä, haku ohittaa ei-aktiiviset objektit, ellei argumentiksi anneta arvoa `true`. Anna argumentti erikseen, kun sillä on merkitystä.

Tyypin nimessä isot ja pienet kirjaimet ovat samanarvoisia. Jos nimi ei vastaa mitään tyyppiä, skriptin lokiin tulee `Type <name> not found in game.` ja haku palauttaa arvon `nil` (tai tyhjän taulukon). Haku voi palauttaa myös tyhjän tuloksen ilman lokimerkintää. Jos tyyppi on olemassa pelissä mutta sillä ei ole Lua-sidontaa, haku palauttaa arvon `nil` (tai tyhjän taulukon). Saatavilla olevat tyypit on lueteltu sivulla [Sidontaluettelo](../api/bindings). Lisäksi GameObjectin metodit `GetComponent`, `GetComponentInChildren` ja `GetComponentInParent` palauttavat puuttuvasta komponentista tyhjän viitteen arvon `nil` sijaan, joten ehto `if component then` täyttyy silti. Tarkista tulokset kutsulla `IsValid(component)`, joka palauttaa kaikissa näissä tapauksissa arvon `false`.

Hakumetodit toimivat kaikissa objekteissa, joihin skripti pääsee käsiksi. Skripti voi lukea oman sisältönsä ulkopuolisten komponenttien ominaisuuksia, mutta ei asettaa niitä. Myös useimmat tilaa muuttavat metodit on estetty, vaikka muutamat, kuten `AudioSource.Play` ja `Rigidbody.AddForce`, toimivat myös niissä.

Komponenttien haku voi kuormittaa peliä, joten vältä turhia hakuja. Tee haut funktiossa `Start` ja säilytä tulokset myöhempää käyttöä varten.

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
