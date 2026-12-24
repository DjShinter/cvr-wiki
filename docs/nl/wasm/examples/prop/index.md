---
title: Voorbeelden voor props
description: "De mogelijkheden en beperkingen van WASM-scripts op props, met praktische manieren om ze toe te passen."
tags: [wasm, examples, prop]
sourceHash: "8fc481508a6d"
---

Zodra een client een prop laadt, draait daar ook het propscript. De scopecontrole staat wijzigingen binnen de hiërarchie van de prop toe en weigert wijzigingen aan de wereld, avatars en andere props. Op de client van de speler die de prop heeft gespawnd, draait het script met eigenaarscontext `Self` en kan het de prop vernietigen. Zodra de prop verdwijnt, gaat de volledige toestand van het script verloren.

## Mogelijkheden van propscripts [#what-prop-scripts-can-do]

Een propscript kan objecten binnen de eigen hiërarchie uitlezen en wijzigen. Het ontvangt zowel Unity-gebeurtenissen voor de levenscyclus en de fysica als spelgebeurtenissen, bijvoorbeeld `OnPlayerJoined`, `OnPropSpawned` en `OnPropDespawned`. Voor de eigen colliders ontvangt het ook `OnPlayerTriggerEnter(Player)` en de overige trigger- en botsingsgebeurtenissen waarbij spelers betrokken zijn.

`Prop.GetCurrentProp().GetSpawner()` geeft terug welke speler de prop heeft gespawnd. Met `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` controleert het script of dat de lokale speler is. Op de client van die speler kan het script de eigen prop verwijderen met `Prop.Destroy()`.

Omdat `LocalPlayer` en `LocalPlayer.CharacterController` beschikbaar zijn via de bindings die props en werelden delen, kan een prop zoals een springplatform de lokale speler lanceren. Een propscript kan ook netwerkberichten versturen en ontvangen via `WasmScripting.Networking` en via `CVR.CVRInput` de invoer uitlezen van de gebruiker op die client. De [Handleiding voor propscripts](../../prop-scripting.md) beschrijft de mogelijkheden per API-element en laat zien hoe een prop kan richten, klikken kan uitlezen en raycasts kan uitvoeren.

## Beperkingen van propscripts [#what-prop-scripts-cannot-do]

Alleen werelden hebben bindings voor `FileStorage`, `WorldPermissions`, `WorldSettings` en `World`. Een aanroep vanuit een propmodule komt daarom uit bij een lege stub en heeft geen effect. Ook de Unity-typen die alleen in werelden beschikbaar zijn (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`) ontbreken, met als uitzonderingen één overload van `Graphics.DrawMeshInstanced` en `RenderParams.lightProbeProxyVolume`. Voor het aanmaken van objecten zijn `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` en de textuurconstructors op een prop stubs. Via de compatibiliteitsimports voor Unity 2022 biedt het spel props wel bindings voor `new PhysicMaterial(...)` en de overload van `new Texture2D(...)` met acht argumenten.

De binding voor `Prop.Destroy()` vereist eigenaarscontext `Self`. Daarom mogen alleen de VM van de speler die de prop heeft gespawnd en wereldscripts deze methode aanroepen. Een propscript kan evenmin Transforms buiten de eigen hiërarchie wijzigen of invoer instellen. `CVRInput.Set*` heeft namelijk alleen effect in VM's van wereldscripts.

## Beproefde werkwijzen [#patterns-that-work]

`WasmUtils.GetOwnerContext()` geeft op de client van de speler die de prop heeft gespawnd `Self` terug en op alle andere clients `Other`. Gebruik `[WasmSerialized]` voor gegevens die per prop in de Inspector worden ingesteld en tijdens het uitvoeren beschikbaar moeten zijn. Omdat `prop.GetRootTransform()` en `prop.GetRootObject()` hostaanroepen zijn, kunnen de retourwaarden het best één keer in `Start` worden opgehaald en bewaard.

Laat bij netwerksynchronisatie de speler die de prop heeft gespawnd de gedeelde toestand bepalen. Laat de andere clients elk bericht pas toepassen nadat ze hebben vastgesteld dat het van die speler komt. Een client kan de prop veel later laden en vraagt daarom in `Start` de actuele toestand op bij de speler die de prop heeft gespawnd.

## Veelgemaakte fouten [#common-mistakes]

Als de prop verdwijnt, gaat ook de toestand verloren. Bij een respawn krijgt de prop een nieuwe VM en via een opslag-API is de toestand niet te herstellen, omdat props die API niet hebben.

`OnPropSpawned` treedt op voor elke prop die op de client spawnt, ook als het om een andere prop gaat. Gebruik `Start` voor de initialisatie van de eigen prop.

Aanroepen die alleen in werelden werken, geven op props zonder foutmelding een standaardwaarde terug. Dat kan een fout verhullen, dus raadpleeg de lijst in [Voorbeelden voor werelden](../world/index.md) voordat code uit een wereld wordt overgezet. Ook `[DefaultExecutionOrder]` verandert de volgorde ten opzichte van Unity niet, omdat dit attribuut alleen de uitvoeringsvolgorde van WASM-scriptinstanties binnen dezelfde VM bepaalt.

## Voorbeeld [#included-in-this-book]

In het voorbeeld [Dobbelsteen](/wasm/examples/prop/dice-roller/) gooit de speler die de prop heeft gespawnd, terwijl alle spelers dezelfde uitkomst zien. Spelers die later aansluiten, vragen op welke zijde boven ligt.

## Verwante onderwerpen [#related]

[Rechten](/wasm/permissions/) beschrijft het toegangsmodel en [Gebeurtenissen](/wasm/events/#prop-events) bevat de signaturen van propgebeurtenissen. [Netwerkcommunicatie](/wasm/networking/) laat zien hoe de eigenaar via netwerkberichten de toestand bepaalt. De exacte namen van de bindings staan in [CVR-hostfuncties](/wasm/api/cvr-bindings/#prop).
