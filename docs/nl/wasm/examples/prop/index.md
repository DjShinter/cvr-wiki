---
title: Voorbeelden voor props
description: "De mogelijkheden en beperkingen van WASM-scripts op props, met beproefde werkwijzen."
tags: [wasm, examples, prop]
sourceHash: "1d7cd358201d"
---

Een propscript draait op elke client die de prop heeft geladen en de scripts ervan toestaat (standaard de speler die de prop heeft gespawnd en diens vrienden). Het script kan uitsluitend objecten binnen de eigen prop wijzigen en vaststellen of het op de client van de speler draait die de prop heeft gespawnd. Zodra de prop wordt verwijderd, gaat de volledige toestand verloren.

## Mogelijkheden van propscripts [#what-prop-scripts-can-do]

Een propscript kan objecten onder het eigen hoofdobject uitlezen en wijzigen. Het ontvangt Unity-gebeurtenissen voor de levenscyclus en fysica, spelgebeurtenissen zoals `OnPlayerJoined`, `OnPropSpawned` en `OnPropDespawned`, en voor de eigen colliders ook `OnPlayerTriggerEnter(Player)` en de overige trigger- en botsingsgebeurtenissen waarbij spelers betrokken zijn.

Roep `Prop.GetCurrentProp().GetSpawner()` aan om vast te stellen welke speler de prop heeft gespawnd. Controleer met `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` of de kopie op de client van die speler draait. De eigenaarscontext is daar `Self` en op alle andere clients `Other`. De kopie van de speler die de prop heeft gespawnd kan de eigen prop verwijderen met `Prop.Destroy()`.

`LocalPlayer` en `LocalPlayer.CharacterController` zijn ook beschikbaar voor props, zodat een prop zoals een springplatform de lokale speler kan lanceren. Een prop kan via `Networking` netwerkberichten versturen en ontvangen. Elke kopie van dezelfde gespawnde prop ontvangt de berichten van de andere kopieën. Een prop kan ook `CVR.CVRInput` uitlezen, waarvan de waarden altijd de invoer van de speler op die client beschrijven. De [Handleiding voor propscripts](../../prop-scripting.md) behandelt alle mogelijkheden en laat zien hoe een prop kan richten, klikken kan uitlezen en raycasts kan uitvoeren.

## Beperkingen van propscripts [#what-prop-scripts-cannot-do]

`FileStorage`, `WorldPermissions`, `WorldSettings` en `World` zijn alleen beschikbaar in werelden. De aanroepen compileren in een prop, maar hebben geen effect en geven zonder foutmelding standaardwaarden terug. Ook het aanmaken van objecten kan alleen in werelden. `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` en de meeste constructors van `Texture2D` hebben geen effect in een prop. Een aanroep die een object hoort terug te geven, geeft een object terug dat weliswaar niet `null` is, maar ook niet het gevraagde object is. Bouw alles wat de prop nodig heeft vooraf in Unity in de prop en schakel onderdelen aan of uit met `SetActive`. Ook `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input` en de aanroepen van `Graphics` zijn alleen beschikbaar in werelden. Lees de bediening van de speler daarom uit met `CVRInput` in plaats van `Input`. Uitzonderingen die wel werken in props zijn `new PhysicMaterial(...)`, de overload `new Texture2D(width, height, textureFormat, mipCount, linear, createUninitialized, ignoreMipmapLimit, mipmapLimitGroupName)` met acht argumenten en de overload van `Graphics.DrawMeshInstanced` met twaalf argumenten, waarvan het laatste een `LightProbeProxyVolume` is. Elke pagina in het [typenoverzicht](/wasm/api/types/) geeft aan welke API-elementen op props werken.

`Prop.Destroy()` werkt alleen op de client van de speler die de prop heeft gespawnd. Op elke andere client leidt de aanroep tot een uitzondering met een melding dat eigenaarscontext `Self` vereist is. Een propscript kan ook geen objecten buiten de eigen prop wijzigen (de wereld, avatars of andere props). `CVRInput.Set*` heeft geen effect in een prop, omdat alleen wereldscripts de invoer van de speler kunnen wijzigen.

## Beproefde werkwijzen [#patterns-that-work]

Lees `WasmUtils.GetOwnerContext()` één keer uit in `Start` om te bepalen of de lokale speler de prop heeft gespawnd. Voorzie privévelden die in de Inspector instelbaar moeten zijn van `[SerializeField]`. Met alleen `[WasmSerialized]` behoudt het veld de waarde uit de code, omdat Unity het veld niet toont of opslaat. Bewaar de resultaten van `prop.GetRootTransform()` en `prop.GetRootObject()` in `Start`, zodat de aanroepen niet elk frame nodig zijn.

Laat de speler die de prop heeft gespawnd de gedeelde toestand bepalen die iedereen moet zien. Laat de andere kopieën ontvangen berichten pas toepassen nadat ze de afzender hebben gecontroleerd. Een andere client kan de prop veel later laden dan de client van de speler die de prop heeft gespawnd. Laat daarom die kopie in de eigen `Start` de actuele toestand bij die speler opvragen.

## Veelgemaakte fouten [#common-mistakes]

De toestand van een prop gaat verloren als de prop wordt verwijderd. Een opnieuw gespawnde prop begint van voren af aan. Props hebben geen opslag-API.

`OnPropSpawned` wil niet zeggen dat de eigen prop zojuist is gespawnd. De gebeurtenis treedt op voor elke prop die spawnt terwijl het script draait. Gebruik `Start` voor de initialisatie van de eigen prop.

Aanroepen die uitsluitend in werelden werken, leiden op een prop niet tot een uitzondering. Ze geven zonder melding standaardwaarden terug, waardoor een fout verborgen kan blijven. Raadpleeg daarom de lijst in [Voorbeelden voor werelden](../world/index.md) voordat code uit een wereld wordt overgezet. Ook `[DefaultExecutionOrder]` compileert maar heeft geen effect in de huidige CCK. Roep het ene script vanuit het andere aan als de volgorde van belang is.

## Test [#test-it]

Build & Test spawnt in de huidige build van het spel geen props. ChilloutVR toont "Loading local test prop", maar er verschijnt niets. Upload de prop en spawn deze. Voor logica die alleen zichtbaar is voor de speler die de prop heeft gespawnd, volstaat een test op de eigen client. Voor synchronisatie is een tweede client nodig. Betreed op een tweede client dezelfde instantie, spawn de prop op de ene client en controleer wat de andere ziet, ook nadat de andere client opnieuw is aangesloten. Gebruik een account dat bevriend is met de eerste speler of zet op de tweede client het filter Scripts voor props op Show. Anders draait het propscript helemaal niet op die client.

## Voorbeelden in deze rubriek [#examples-in-this-section]

In het voorbeeld [Dobbelsteen](/wasm/examples/prop/dice-roller/) gooit de speler die de prop heeft gespawnd, ziet iedereen dezelfde uitkomst en vragen spelers die later aansluiten de huidige waarde op.

## Verwante onderwerpen [#related]

[Rechten](/wasm/permissions/) behandelt het toegangsmodel, [Gebeurtenissen](/wasm/events/#prop-events) de signaturen van propgebeurtenissen, [Netwerkcommunicatie](/wasm/networking/) de werkwijzen waarbij de speler die de prop heeft gespawnd de toestand bepaalt en [CVR-API](/wasm/api/cvr-bindings/#prop) de API-elementen van `Prop`.
