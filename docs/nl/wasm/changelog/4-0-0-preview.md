---
title: 4.0.0-previewbuilds
description: WASM-builds van de CCK, van 4.0.0 Preview.11.WASM.1 tot en met Preview.27-WASM.27.
tags: [wasm, changelog, history]
sourceHash: "b4e4ff841386"
---

Dit zijn de previewbuilds voor de besloten testgroep, van de eerste WASM-build tot de laatste `Preview.27`-build. De nieuwste builds staan onderaan.

## 4.0.0-Preview.11.WASM.1

Dit is de eerste build die de besloten WASM-testgroep kreeg.

**Ontwikkelaarsbericht**

De component `CVRDataStore` is toegevoegd (zonder bindings, alleen voor modders). `TimeSinceAFK` is toegevoegd aan `CVRParameterStream` en `DisplayGroupDetailPage` aan `CVRInteractable`. In het bouwpaneel kun je nu een voorbeeld van het panorama zien. Het vastleggen van portaalbeelden is aangepast voor de nieuwe portaalpanorama's met diepte. Bij werelden slaat de CCK de controle op VRAM-gebruik over.

De automatische correctie voor dubbele netwerk-ID's bij `CVRInteractable` werkt weer. De uploadprocedure geeft nu per bestand een status op de server en gebruikt een nieuw uploadeindpunt dat updates van variabelen en gedeeltelijke uploads ondersteunt. De testmodus verwerkt content nu vóór de levenscyclusgebeurtenissen. Een fout in de LTCGI-adapter met de nieuwste versie van LTCGI is opgelost.

**WASM**

Testen in Play Mode werkt weer. Vanuit `CVRInteractable` kun je een WASM-methode aanroepen. Roep `TriggerScriptEvent` aan op je `WasmBehaviour` met de naam van de methode. De methode moet het attribuut `[ExternallyVisible]` hebben. De CCK downloadt de WASM-module nu automatisch en pakt die uit in `%APPDATA%` (in latere versies in `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`).

**[geverifieerd]** De build bevat Wasmtime 22.0.0 (`Packages/Wasmtime.22.0.0/`), met native bibliotheken voor Windows, Linux, macOS-x64 en macOS-arm64.

## 4.0.0-Preview.11-WASM.2

**Ontwikkelaarsbericht**

Werelden lokaal testen en testen in Play Mode werkt weer. Dat ging mis doordat de oorspronkelijke scènes werden ontladen. **WASM:** een `MenuItem` maakt een `WasmBehaviour` aan op basis van een eenvoudig sjabloon.

## 4.0.0-Preview.11-WASM.3

**Ontwikkelaarsbericht**

**WASM:** de module is bijgewerkt zodat Interactable werkt.

## 4.0.0-Preview.11-WASM.4

Branch WASM, build-ID **20022802**.

**Ontwikkelaarsbericht**

`EnvConfig` wordt later uitgevoerd om een crash te voorkomen als je bij het opstarten van de editor van doelplatform wisselt. **WASM:** mogelijk is opgelost dat WASM bij het bouwen van werelden verkeerd werd geïnitialiseerd, zowel bij lokaal testen als bij gewone uploads.

**[geverifieerd]** De initialisatie van `WasmScriptingBridge` is hersteld. Latere code voor gebeurtenissen verwijst ernaar.

## 4.0.0-Preview.11-WASM.5

Branch WASM, build-ID **20023329**.

**Ontwikkelaarsbericht**

`OnBecameVisible` en `OnBecameInvisible` worden nu aangeroepen. `LocalPlayer.GetPosition()` en `GetRotation()` zijn toegevoegd.

## 4.0.0-Preview.11-WASM.6

**Ontwikkelaarsbericht**

Een build van een wereld beschadigt de lightmapgegevens van de doelscène niet meer. **WASM:** de component voor de projectdescriptor is toegevoegd. Linux werkt mogelijk, maar is nog niet getest.

## 4.0.0-Preview.12-WASM.8

Versie 7 ontbreekt. Volgens het archief is die nooit openbaar uitgebracht.

**Ontwikkelaarsbericht**

**WASM:** `CCKWasmProjectDescriptor` is hersteld. Voeg het toe aan het hoofdobject van je content om debuggen aan te zetten, bepaalde scripts altijd mee te bouwen, definitiesymbolen voor het project in te stellen of een externe projectmap op te geven. Er zijn meer problemen met Linux opgelost. De optie "Verbose Wasm Build" is toegevoegd.

## 4.0.0-Preview.12-WASM.9

**Ontwikkelaarsbericht**

**WASM:** de bindings zijn opnieuw gegenereerd met de gerepareerde `WasmBinder`. De moduleversie is bijgewerkt.

## 4.0.0-Preview.12-WASM.10

Branch NAK (tijdelijk), build-ID **20249206**.

**Ontwikkelaarsbericht**

`LocalPlayer.Get/SetVelocity` en de `LocalPlayer.Get/Set`-eigenschappen voor positie, rotatie en snelheid zijn toegevoegd.

De brongenerator van de serializer is aangepast. `WasmBehaviour`-componenten in een naamruimte werken nu en automatische eigenschappen op instanties worden goed verwerkt. De AssetBundle-build loopt ook niet meer vast op "unserializable types" in de gegenereerde schaduwklasse.

**[context]** Deze build verscheen tijdelijk op de branch `NAK`, omdat de buildconfiguratie van de WASM-branch niet meer werkte.

## 4.0.0-Preview.12-WASM.12

Versie 11 is overgeslagen.

**Ontwikkelaarsbericht**

De gebeurtenissen `OnPortalCreated(Portal portal)` en `OnPortalDestroyed(Portal portal)` zijn toegevoegd. Er zijn bindings voor `CustomRenderTexture`, `Texture2DArray` en `Texture3D`.

De initialisatie en deserialisatie van WasmBehaviour en het aanroepen van methoden zijn herwerkt. De module heeft daar **geen reflectie meer voor nodig**. Als je toch reflectie nodig hebt, kun je op de projectdescriptor `Enable Reflection` aanzetten.

## 4.0.0-Preview.12-WASM.13

Branch WASM, build-ID **20599241**.

**Ontwikkelaarsbericht**

De serialisatie van `List<Object>` en `List<WasmBehaviour>` werkt weer.

## 4.0.0-Preview.12-WASM.14

Branch WASM, build-ID **20599241** (hergebruikt).

**Ontwikkelaarsbericht**

**Het rechtensysteem is ingevoerd.** Sommige bestaande aanroepen werken bewust niet meer, zoals `Instantiate` op props en avatars. In de meeste gevallen was dat onbedoeld, doordat de standaardrechten nog niet bij elke binding pasten.

Uitzonderingen uit bindings leggen de VM niet meer stil. Ze worden doorgegeven aan de gastmodule, die ze daar opwerpt. Serialisatie van structs ontbrak en is toegevoegd. Het attribuut `[SerializeField]` werkt weer zoals bedoeld.

## 4.0.0-Preview.12-WASM.15

**Ontwikkelaarsbericht**

De serialisatie van `sbyte` werkt weer. Attributen die alleen voor de Unity-editor bedoeld zijn (`ColorUsage`, `HideInInspector`, `Property`, `Space`, `Tooltip`, `Header`) komen alleen nog in de gebouwde WASM-module terecht als je het definitiesymbool `UNITY_EDITOR_ATTRIBUTES` instelt.

## 4.0.0-Preview.13-WASM.16

Branch WASM, build-ID **20913710**.

**Ontwikkelaarsbericht**

Voor `WasmBehaviour` is de ondersteuning door `Instantiate`, `AddComponent` en `GetComponent` aangepast. `GetComponent` geeft nu een object terug waarvan het werkelijke type overeenkomt met dat van de gevonden component.

**De `CVRInput`-API is toegevoegd.** WASM heeft een eigen invoermodule. Wereldscripts en scripts op je eigen avatar kunnen invoer instellen. `FileStorage` maakt zijn werkmappen nu aan.

## 4.0.0-Preview.13-WASM.17

Branch WASM, build-ID **20940079**.

**Ontwikkelaarsbericht**

VR-invoer werkt nu met de WASM-invoermodule. `FileStorage` geeft geen bestand met een nullpointer meer terug.

## 4.0.0-Preview.13-WASM.18

Branch WASM, build-ID **21097861**.

**Ontwikkelaarsbericht**

De bindings voor `GraphicsBuffer` zijn hersteld. Die zijn nodig voor compute shaders. Er zijn bindings voor `GeometryUtility` en `CVRCamera` toegevoegd. Voor de avatar-, prop- en wereldcontext zijn definitiesymbolen toegevoegd (`CVR_SCRIPTING_CONTEXT_{AVATAR,PROP,WORLD}`).

## 4.0.0-Preview.13-WASM.18.1

**Ontwikkelaarsbericht**

De bij de CCK meegeleverde assembly `Newtonsoft.Json` botst niet meer met andere `Newtonsoft.Json`-assemblies.

## 4.0.0-Preview.16-WASM.18.1

**Ontwikkelaarsbericht**

Uploaden werkt weer in Unity 2022.

## 4.0.0-Preview.16-WASM.19

**Ontwikkelaarsbericht**

`Unity.Mathematics` is toegevoegd aan de WASM-module. Serialiseerbare typen met meerdere gedeeltelijke definities maken de module niet meer onbruikbaar. In verschillende codepaden krijg je tijdens het uitvoeren geen melding "reflection must be enabled" meer.

## 4.0.0-Preview.16-WASM.20

**Ontwikkelaarsbericht**

Behaviours die indirect van `WasmBehaviour` erven werken nu ook. De aanpassingen om zonder reflectie te werken gelden nu ook voor `Object.Instantiate`.

## 4.0.0-Preview.16-WASM.20.1

**Ontwikkelaarsbericht**

Spelgebeurtenissen werken weer.

## 4.0.0-Preview.16-WASM.20.2

**Ontwikkelaarsbericht**

Alle gebeurtenissen van `WasmBehaviour` werken weer.

## 4.0.0-Preview.16-WASM.21

**Ontwikkelaarsbericht**

De serialisatie is herwerkt en er is een testframework om regressies op te sporen. Serialisatie van `UnityEvent` op `WasmBehaviour`-componenten werkt **alleen binnen je eigen code**. Het is bedoeld voor prefabs die makers zonder WASM-kennis kunnen aansluiten door ze te slepen en neer te zetten. De aanpassingen om zonder reflectie te werken gelden nu voor alle `GetComponent`-methoden.

## 4.0.0-Preview.22-WASM.22

Branch WASM, build-ID **22346714**.

**Ontwikkelaarsbericht**

De gebeurtenissen van `ISerializableCallbackReceiver` (OnBeforeSerialize / OnAfterDeserialize) zijn toegevoegd.

**De `WorldPermissions`-API is toegevoegd.** Je kunt de huidige rechten opvragen en eenmaal per sessie om wijzigingen vragen. De WasmBehaviour-gebeurtenis `OnWorldPermissionsChanged` is toegevoegd. **Voor `UserId` en `Username` is het recht User Identity vereist.** Voor bestandsopslag gelden de rechten File Storage, Read Raw Files en File Storage Limit. De bestandsopslag van een wereld staat nu in `AppData\Local\ChilloutVR\WorldData\[guid]\LocalStorage`. Je kunt wereldrechten nu bekijken in het menu World Details onder Permissions. Werelden kunnen eenmaal per sessie om rechten vragen met `WorldPermissions.RequestPermissions(...)`.

Spelers op het netwerk worden nu bijgehouden aan de hand van hun DarkRift-client-ID. Voorheen gebeurde dat met een hash van de GUID van de speler. Het beheer van handles in de WASM-toegangsbeheerder is herbouwd. **De VM gebruikt nu epoch interruption in plaats van Wasmtime fuel** om de uitvoering te begrenzen. Dat levert betere prestaties op. De serialisatie is vereenvoudigd en onverklaarde getallen zijn verwijderd.

## 4.0.0-Preview.27-WASM.23

Branch `feature_wasm`, build-ID **22724834**.

**Ontwikkelaarsbericht**

Wereldscripts krijgen toegang tot drie nieuwe **Prop**-API's, namelijk `SetCollisionExcludeLayers(LayerMask mask)`, `GetCollisionExcludeLayers()` en `ResetCollisionExcludeLayers()`. Ze zijn ook voor avatars gebouwd, maar die bindings werken nog niet goed.

## 4.0.0-Preview.27-WASM.24

Branch `feature_wasm`, build-ID **22727107**.

**Ontwikkelaarsbericht**

De **`WasmUtils`-API** is toegevoegd.

| Signatuur |
| --- |
| `CVRScriptObjectContext GetObjectContext()` |
| `CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` |
| `CVRScriptOwnerContext GetOwnerContext()` |

Als een binding een uitzondering opwerpt, vermeldt Unity de bindingklasse in de logregel. Je hoeft dus niet elke aanroep vanuit de gastmodule in een try/catch te zetten.

## 4.0.0-Preview.27-WASM.25

Branch `feature_wasm`, build-ID **22791065**.

**Ontwikkelaarsbericht**

Toegevoegd aan **LocalPlayer** (alleen voor werelden).

| Lid | Opmerkingen |
| --- | --- |
| `IgnoreCollision(Collider collider, bool ignore)` | Roept `Physics.IgnoreCollision` aan voor alle colliders van de speler. |
| `SetHeadHiddenCamera(Camera camera, bool hideHead)` | Verbergt het hoofd van de lokale speler zodra `OnPreCull` van de meegegeven camera wordt aangeroepen. |
| `Respawn()` | Geen opmerkingen. |

De nieuwe **WorldSettings**-API (alleen voor werelden) biedt `SetPropVisibility(bool)` en `SetPlayerVisibility(bool)`. Ze hebben hetzelfde effect als `CVRWorld.SetPlayerPropVisibility` en `SetPlayerRemotePlayerVisibility`. De ongebruikte stubs `CanUseFileStorage` en `RequestUseFileStorage` zijn verwijderd uit `FileStorage`.

**[geverifieerd]** De huidige CCK-shim voor `FileStorage` bevat geen hulpfuncties `CanUseFileStorage` of `RequestUseFileStorage`. Roep `WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, ... })` aan en controleer `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` in `OnWorldPermissionsChanged`.

## 4.0.0-Preview.27-WASM.26

Branch `feature_wasm`, build-ID **22792582**.

**Ontwikkelaarsbericht**

| API | Lid | Opmerkingen |
| --- | --- | --- |
| **LocalPlayer** (alleen voor werelden) | `SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround = false)` | Efficiënter en voorspelbaarder dan `SetPosition` en `SetRotation` direct na elkaar aanroepen. Stel `updateGround = true` in om het grondcontact en de koppeling met het platform opnieuw te bepalen. |
| **LocalPlayer** (alleen voor werelden) | `SignalDiscontinuity()` | Roep dit aan nadat je de speler hebt verplaatst. De dynamische onderdelen van de avatar en de interpolatie voor andere spelers slaan de tussenliggende beweging over. Zo zien jij en andere spelers de verplaatsing direct. |
| **Networking** | `long GetServerStartTime()` | Unix-tijdstempel (ms) van het moment waarop de server startte. |
| **Networking** | `long GetServerUptime()` | Tijd (ms) dat de server draait. |

## 4.0.0-Preview.27-WASM.27

Branch `feature_wasm`, build-ID **22810120**.

> *"Deze build bevat een aantal niet-compatibele wijzigingen aan bestaande API's. Zoals eerder gezegd zitten we nog in de eerste fase van het ontwerp en de ontwikkeling. Dit soort wijzigingen zal dan ook regelmatig voorkomen. Als een API verandert, moet je meestal je code aanpassen en opnieuw compileren."*

**Niet-compatibele wijziging: eigenschappen zijn nu `Get*()`-methoden.** Volgens het team maakt dit de kosten van het omzetten van gegevens tussen gastmodule en host zichtbaar. De afspraak geldt alleen voor API's van CVR. De API's van UnityEngine en andere bibliotheken vallen erbuiten. Het team bespreekt ook of alle CVR-API's het achtervoegsel `Api` moeten krijgen, bijvoorbeeld `PlayerApi`, `AvatarApi`, `PropApi`, `PortalApi` en `CloneApi`. Zo kunnen ze naamconflicten met `UnityEngine.Avatar` en de component `CVRAvatar` voorkomen.

**Wijzigingen aan Prop**

| Oud | Nieuw |
| --- | --- |
| Eigenschap `Spawner` | `GetSpawner()` |
| Eigenschap `RootObject` | `GetRootObject()` |
| Eigenschap `RootTransform` | `GetRootTransform()` |
| Eigenschap `Name` | `GetName()` |
| Eigenschap `ContentId` | `GetContentId()` |

**Wijzigingen aan Player**

| Oud | Nieuw |
| --- | --- |
| `UserId` | `GetUserId()` |
| `Username` | `GetUsername()` |
| `NetworkId` | `GetNetworkId()` |
| `GameObject` | `GetGameObject()` |
| `VoicePoint` | `GetVoicePoint()` |
| `ViewPoint` | `GetViewPoint()` |

**Wijzigingen aan Avatar**

| Oud | Nieuw |
| --- | --- |
| `Wearer` | `GetWearer()` |
| `RootObject` | `GetRootObject()` |
| `RootTransform` | `GetRootTransform()` |
| `Name` | `GetName()` |
| `ContentId` | `GetContentId()` |

Aan **Avatar** zijn ook `SetCollisionExcludeLayers(LayerMask)`, `GetCollisionExcludeLayers()` en `ResetCollisionExcludeLayers()` toegevoegd.

De `CVR.Avatar`-API en de bijbehorende bindings werken nu (bijvoorbeeld `Avatar localAvatar = LocalPlayer.PlayerObject.GetWornAvatar();`). De levenscycluscontroles werken weer na de eerdere wijzigingen aan het beheer van handles in de toegangsbeheerder. **Voor `Username` is het wereldrecht User Identity niet meer nodig.** `GetUsername()` werkt nu zonder `AccessUserIdentity`. Voor `GetUserId()` is dat recht nog steeds nodig. De bindings voor Avatar, Prop en Player geven uitzonderingen nu correct door tussen host en gastmodule. Logregels voor uitzonderingen uit bindings vermelden nu de bindingklasse.
