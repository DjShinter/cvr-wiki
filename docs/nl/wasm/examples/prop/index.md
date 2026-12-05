---
title: Voorbeelden voor props
description: "Wat een WASM-script op een prop kan doen, welke beperkingen er zijn en welke aanpak goed werkt."
tags: [wasm, examples, prop]
sourceHash: "e6a9eda3d479"
---

Een propscript draait op elke client die de prop laadt. De scopecontrole staat schrijfacties binnen de eigen hiërarchie toe en weigert wijzigingen aan de wereld, avatars en andere props. De client van de speler die de prop heeft gespawnd, draait met eigenaarscontext `Self` en kan de prop vernietigen. De toestand van het script wordt gewist zodra de prop verdwijnt.

## Wat propscripts kunnen

Een propscript kan zijn eigen hiërarchie uitlezen en wijzigen. Het ontvangt Unity-gebeurtenissen voor de levenscyclus en de fysica, spelgebeurtenissen zoals `OnPlayerJoined`, `OnPropSpawned` en `OnPropDespawned`, en `OnPlayerTriggerEnter(Player)` en andere trigger- en botsingsgebeurtenissen voor spelers op de eigen colliders.

Met `Prop.GetCurrentProp().GetSpawner()` vraag je op wie de prop heeft gespawnd. Met `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` controleer je of dat de lokale speler is. Op de client van die speler kan het script `Prop.Destroy()` op zijn eigen prop aanroepen.

`LocalPlayer` en `LocalPlayer.CharacterController` horen bij de bindings voor zowel props als werelden. Zo kan een prop, bijvoorbeeld een springplatform, de lokale speler lanceren. Een prop kan ook netwerkberichten versturen en ontvangen met `WasmScripting.Networking` en via `CVR.CVRInput` de invoer van de lokale speler uitlezen. In de [handleiding voor propscripts](../../prop-scripting.md) lees je per lid wat je kunt doen en zie je hoe je richt, klikken uitleest en raycasts uitvoert.

## Wat propscripts niet kunnen

`FileStorage`, `WorldPermissions`, `WorldSettings` en `World` zijn alleen gebonden voor werelden. Aanroepen in een propmodule komen uit bij lege stubs die niets doen. De Unity-typen voor werelden (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`) zijn ook onbeschikbaar. Je kunt evenmin objecten aanmaken. `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` en alle textuurconstructors zijn stubs op een prop.

De binding voor `Prop.Destroy()` vereist eigenaarscontext `Self`. De aanroep is dus voorbehouden aan de VM van de speler die de prop heeft gespawnd en aan wereldscripts. Een propscript kan ook geen transforms buiten het hoofdobject van de prop wijzigen. Invoer schrijven kan evenmin, want `CVRInput.Set*` heeft alleen effect in wereld-VM's.

## Aanpak die werkt

`WasmUtils.GetOwnerContext()` geeft `Self` terug op de client van de speler die de prop heeft gespawnd en `Other` op alle andere clients. Gebruik `[WasmSerialized]` voor toestand die je per prop in de Inspector instelt en tijdens het uitvoeren wilt gebruiken. `prop.GetRootTransform()` en `prop.GetRootObject()` zijn hostaanroepen, dus bewaar hun retourwaarden in `Start`.

Laat de speler die de prop heeft gespawnd de gedeelde toestand beheren. Laat andere clients een ontvangen bericht pas toepassen nadat ze de afzender hebben gecontroleerd. Een andere client kan de prop veel later laden. Laat die client daarom in `Start` de actuele toestand opvragen bij de speler die de prop heeft gespawnd.

## Veelgemaakte fouten

Zodra de prop verdwijnt, gaat de toestand verloren. Als de prop opnieuw spawnt, krijgt die een nieuwe VM. Props hebben geen opslag-API.

`OnPropSpawned` wordt aangeroepen voor elke prop die op deze client spawnt. Gebruik `Start` om je eigen prop te initialiseren.

Aanroepen die alleen in werelden werken, geven op een prop stilzwijgend standaardwaarden terug. Daardoor kun je een fout over het hoofd zien. Bekijk de lijst in [Voorbeelden voor werelden](../world/index.md) voordat je code uit een wereld overzet. `[DefaultExecutionOrder]` bepaalt alleen de volgorde van WASM-behaviours binnen dezelfde VM. De volgorde ten opzichte van Unity ligt daarbuiten.

## Het voorbeeld

Bij de [dobbelsteen](/wasm/examples/prop/dice-roller/) gooit de speler die de prop heeft gespawnd. Iedereen ziet dezelfde uitkomst en spelers die later aansluiten vragen op welke zijde boven ligt.

## Zie ook

[Rechten](/wasm/permissions/) behandelt het toegangsmodel en [Gebeurtenissen](/wasm/events/#prop-events) geeft de signaturen van propgebeurtenissen. In [Netwerkcommunicatie](/wasm/networking/) lees je hoe je de eigenaar de toestand laat beheren. [CVR-hostfuncties](/wasm/api/cvr-bindings/#prop) geeft de exacte namen van de bindings.
