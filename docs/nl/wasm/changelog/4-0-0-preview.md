---
title: 4.0.0-previewbuilds
description: Wijzigingen in de WASM-previewbuilds van CCK 4.0.0, van Preview.11.WASM.1 tot en met Preview.27-WASM.27.
tags: [wasm, changelog, history]
sourceHash: "b4e4ff841386"
---

Dit overzicht volgt de besloten testreeks van de eerste WASM-build tot de laatste build van `Preview.27`, met de nieuwste builds onderaan.

## 4.0.0-Preview.11.WASM.1 [#400-preview11wasm1]

De besloten WASM-testgroep kreeg deze build als eerste.

**Ontwikkelaarsbericht**

De nieuwe component `CVRDataStore` heeft geen bindings en is alleen bedoeld voor modders. `TimeSinceAFK` is nu beschikbaar in `CVRParameterStream` en `DisplayGroupDetailPage` in `CVRInteractable`. Het buildpaneel toont voortaan een voorbeeld van het panorama en de opname van portaalbeelden is aangepast aan de nieuwe portaalpanorama's met diepte. Voor werelden vervalt de controle op VRAM-gebruik.

De automatische correctie van conflicterende netwerk-ID's in `CVRInteractable` werkt weer. Bij het uploaden houdt de server nu de status van elk bestand apart bij en ondersteunt een nieuw uploadeindpunt zowel het bijwerken van variabelen als gedeeltelijke uploads. De testmodus is zo aangepast dat de content al is verwerkt voordat de levenscyclusgebeurtenissen plaatsvinden. Ook de fout die optrad als de LTCGI-adapter met de nieuwste versie van LTCGI werd gebruikt, is verholpen.

**WASM**

WASM is weer te testen in Play Mode. Roep vanuit `CVRInteractable` voor een WASM-methode `TriggerScriptEvent` aan op de betreffende `WasmBehaviour` en geef de methodenaam mee. De methode moet het attribuut `[ExternallyVisible]` hebben. De CCK downloadt de WASM-module voortaan automatisch en pakt die uit in `%APPDATA%` (in latere versies in `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`).

**[geverifieerd]** De build levert Wasmtime 22.0.0 mee (`Packages/Wasmtime.22.0.0/`), inclusief native bibliotheken voor Windows, Linux, macOS-x64 en macOS-arm64.

## 4.0.0-Preview.11-WASM.2 [#400-preview11-wasm2]

**Ontwikkelaarsbericht**

Het ontladen van de oorspronkelijke scènes verhindert niet langer dat werelden lokaal of in Play Mode worden getest. Voor **WASM** is er een `MenuItem` waarmee de editor een `WasmBehaviour` kan aanmaken op basis van een eenvoudig sjabloon.

## 4.0.0-Preview.11-WASM.3 [#400-preview11-wasm3]

**Ontwikkelaarsbericht**

De bijgewerkte **WASM**-module ondersteunt nu de aanroepen vanuit Interactable.

## 4.0.0-Preview.11-WASM.4 [#400-preview11-wasm4]

WASM-branch, build-ID **20022802**.

**Ontwikkelaarsbericht**

De editor voert `EnvConfig` later uit, zodat een wissel van doelplatform tijdens het opstarten geen crash veroorzaakt. De aanpassing voor **WASM** verhelpt mogelijk de onjuiste initialisatie bij wereldbuilds, zowel voor lokale tests als voor gewone uploads.

**[geverifieerd]** `WasmScriptingBridge` wordt weer geïnitialiseerd. Latere code voor de verwerking van gebeurtenissen verwijst naar die initialisatie.

## 4.0.0-Preview.11-WASM.5 [#400-preview11-wasm5]

WASM-branch, build-ID **20023329**.

**Ontwikkelaarsbericht**

De callbacks `OnBecameVisible` en `OnBecameInvisible` zijn gekoppeld. Daarnaast zijn `LocalPlayer.GetPosition()` en `GetRotation()` toegevoegd.

## 4.0.0-Preview.11-WASM.6 [#400-preview11-wasm6]

**Ontwikkelaarsbericht**

Bij het bouwen van een wereld blijven de lightmapgegevens van de doelscène nu intact. Voor **WASM** is de component voor de projectdescriptor toegevoegd. Mogelijk werkt WASM ook onder Linux, al is dat nog niet getest.

## 4.0.0-Preview.12-WASM.8 [#400-preview12-wasm8]

Versie 7 is overgeslagen, omdat die volgens het archief nooit openbaar is uitgebracht.

**Ontwikkelaarsbericht**

De **WASM**-component `CCKWasmProjectDescriptor` werkt weer. Voeg de component toe aan het hoofdobject van de content om foutopsporing in te schakelen, bepaalde scripts verplicht mee te compileren, preprocessorsymbolen voor het project in te stellen of een externe projectmap op te geven. Daarnaast zijn meer problemen onder Linux verholpen en is de optie Verbose Wasm Build toegevoegd.

## 4.0.0-Preview.12-WASM.9 [#400-preview12-wasm9]

**Ontwikkelaarsbericht**

De gecorrigeerde `WasmBinder` is gebruikt om de **WASM**-bindings opnieuw te genereren. Ook de moduleversie is bijgewerkt.

## 4.0.0-Preview.12-WASM.10 [#400-preview12-wasm10]

Tijdelijke branch NAK, build-ID **20249206**.

**Ontwikkelaarsbericht**

De toevoegingen omvatten `LocalPlayer.Get/SetVelocity` en de eigenschappen `LocalPlayer.Get/Set` voor positie, rotatie en snelheid.

Dankzij aanpassingen aan de brongenerator van de serializer werken `WasmBehaviour`-typen in naamruimten en verwerkt de serializer automatische instantie-eigenschappen correct. Ook de fout bij het bouwen van AssetBundles door niet-serialiseerbare typen in de gegenereerde schaduwklasse is verholpen.

**[context]** Door een regressie in de buildconfiguratie van de WASM-branch verscheen deze build tijdelijk op `NAK`.

## 4.0.0-Preview.12-WASM.12 [#400-preview12-wasm12]

Na het overslaan van versie 11 gaat de reeks verder met deze build.

**Ontwikkelaarsbericht**

Nieuw zijn de gebeurtenissen `OnPortalCreated(Portal portal)` en `OnPortalDestroyed(Portal portal)`, evenals de bindings voor `CustomRenderTexture`, `Texture2DArray` en `Texture3D`.

De initialisatie en deserialisatie van WasmBehaviour en de aanroep van methoden zijn zo aangepast dat de module daarvoor **geen reflectie meer nodig heeft**. Schakel op de projectdescriptor zo nodig `Enable Reflection` in om reflectie alsnog toe te staan.

## 4.0.0-Preview.12-WASM.13 [#400-preview12-wasm13]

WASM-branch, build-ID **20599241**.

**Ontwikkelaarsbericht**

De serializer verwerkt `List<Object>` en `List<WasmBehaviour>` weer correct.

## 4.0.0-Preview.12-WASM.14 [#400-preview12-wasm14]

WASM-branch, opnieuw met build-ID **20599241**.

**Ontwikkelaarsbericht**

**Invoering van het rechtensysteem.** Enkele bestaande aanroepen zijn bewust geblokkeerd, waaronder `Instantiate` op props en avatars. De meeste problemen waren onbedoeld en ontstonden doordat de standaardrechten nog niet op elke binding waren afgestemd.

Een uitzondering uit een binding legt de VM niet meer stil. De gastmodule ontvangt de uitzondering en werpt die zelf op. Daarnaast ondersteunt de serializer nu ook structs, die eerder over het hoofd waren gezien, en werkt het attribuut `[SerializeField]` weer correct.

## 4.0.0-Preview.12-WASM.15 [#400-preview12-wasm15]

**Ontwikkelaarsbericht**

`sbyte` wordt weer correct geserialiseerd. Attributen die alleen in de Unity-editor van belang zijn (`ColorUsage`, `HideInInspector`, `Property`, `Space`, `Tooltip`, `Header`), worden uitsluitend meegecompileerd in de WASM-module als het preprocessorsymbool `UNITY_EDITOR_ATTRIBUTES` is ingesteld.

## 4.0.0-Preview.13-WASM.16 [#400-preview13-wasm16]

WASM-branch, build-ID **20913710**.

**Ontwikkelaarsbericht**

De verwerking van `WasmBehaviour` door `Instantiate`, `AddComponent` en `GetComponent` is aangepast. Het object dat `GetComponent` teruggeeft, heeft nu ook daadwerkelijk het type van de gevonden component.

**Nieuwe `CVRInput`-API.** WASM heeft nu een eigen invoermodule, waarmee wereldscripts en scripts op de lokale avatar invoer kunnen instellen. Daarnaast maakt `FileStorage` de benodigde werkmappen nu aan.

## 4.0.0-Preview.13-WASM.17 [#400-preview13-wasm17]

WASM-branch, build-ID **20940079**.

**Ontwikkelaarsbericht**

De WASM-invoermodule verwerkt VR-invoer nu correct. De fout waarbij `FileStorage` een bestand met een nullpointer teruggaf, is ook verholpen.

## 4.0.0-Preview.13-WASM.18 [#400-preview13-wasm18]

WASM-branch, build-ID **21097861**.

**Ontwikkelaarsbericht**

De voor compute shaders benodigde bindings voor `GraphicsBuffer` werken weer. Nieuw zijn de bindings voor `GeometryUtility` en `CVRCamera` en de preprocessorsymbolen voor de avatar-, prop- en wereldcontext (`CVR_SCRIPTING_CONTEXT_{AVATAR,PROP,WORLD}`).

## 4.0.0-Preview.13-WASM.18.1 [#400-preview13-wasm181]

**Ontwikkelaarsbericht**

Het conflict tussen de met de CCK meegeleverde assembly `Newtonsoft.Json` en andere `Newtonsoft.Json`-assemblies is opgelost.

## 4.0.0-Preview.16-WASM.18.1 [#400-preview16-wasm181]

**Ontwikkelaarsbericht**

Uploads zijn weer mogelijk in Unity 2022.

## 4.0.0-Preview.16-WASM.19 [#400-preview16-wasm19]

**Ontwikkelaarsbericht**

De WASM-module bevat nu `Unity.Mathematics` en blijft bruikbaar bij serialiseerbare typen die over meerdere partial-declaraties zijn verdeeld. Verschillende codepaden kunnen tijdens het uitvoeren weer zonder reflectie worden doorlopen.

## 4.0.0-Preview.16-WASM.20 [#400-preview16-wasm20]

**Ontwikkelaarsbericht**

Ook scriptinstanties waarvan het type indirect van `WasmBehaviour` erft, werken nu. De correcties voor uitvoering zonder reflectie zijn ook toegepast op `Object.Instantiate`.

## 4.0.0-Preview.16-WASM.20.1 [#400-preview16-wasm201]

**Ontwikkelaarsbericht**

WASM-scripts ontvangen weer spelgebeurtenissen.

## 4.0.0-Preview.16-WASM.20.2 [#400-preview16-wasm202]

**Ontwikkelaarsbericht**

De afhandeling van alle gebeurtenissen van `WasmBehaviour` is hersteld.

## 4.0.0-Preview.16-WASM.21 [#400-preview16-wasm21]

**Ontwikkelaarsbericht**

De serialisatie is opnieuw opgezet, met een testframework om regressies op te sporen. Nieuw is de serialisatie van `UnityEvent` op `WasmBehaviour`-componenten, **uitsluitend voor gebruik binnen de eigen code**. Zo kunnen makers die zelf geen WASM-scripts schrijven zulke prefabs aansluiten door ze te slepen en neer te zetten. Ook de `GetComponent`-methoden die nog reflectie nodig hadden, werken nu zonder reflectie.

## 4.0.0-Preview.22-WASM.22 [#400-preview22-wasm22]

WASM-branch, build-ID **22346714**.

**Ontwikkelaarsbericht**

`ISerializableCallbackReceiver` biedt nu de gebeurtenissen OnBeforeSerialize en OnAfterDeserialize.

**Nieuwe `WorldPermissions`-API.** Scripts kunnen de geldende rechten opvragen en eenmaal per sessie om een wijziging vragen. De nieuwe WasmBehaviour-gebeurtenis `OnWorldPermissionsChanged` meldt wijzigingen in de wereldrechten. **Voor toegang tot `UserId` en `Username` is het recht User Identity nodig.** De toegang tot bestandsopslag hangt af van de rechten File Storage, Read Raw Files en File Storage Limit. Het opslagpad van een wereld is voortaan `AppData\Local\ChilloutVR\WorldData\[guid]\LocalStorage`. De nieuwe interface voor wereldrechten staat onder Permissions in het menu World Details. Met `WorldPermissions.RequestPermissions(...)` kan een wereld eenmaal per sessie om rechten vragen.

Voor spelers op het netwerk gebruikt het spel voortaan de DarkRift-client-ID. Voorheen gebruikte het daarvoor een hash van de GUID van de speler. Het handlebeheer van het WASM-toegangsbeheer is opnieuw opgezet. **De VM stapt voor het begrenzen van de uitvoering over van Wasmtime fuel op epoch interruption**, wat de prestaties verbetert. De aangepaste serialisatie is eenvoudiger en bevat geen onverklaarde numerieke constanten meer.

## 4.0.0-Preview.27-WASM.23 [#400-preview27-wasm23]

Build-ID **22724834** op de branch `feature_wasm`.

**Ontwikkelaarsbericht**

Voor wereldscripts zijn drie nieuwe API-methoden van **Prop** beschikbaar, te weten `SetCollisionExcludeLayers(LayerMask mask)`, `GetCollisionExcludeLayers()` en `ResetCollisionExcludeLayers()`. De methoden zijn ook voor avatars gebouwd, maar daarvoor werken de bindings nog niet goed.

## 4.0.0-Preview.27-WASM.24 [#400-preview27-wasm24]

Build-ID **22727107** op de branch `feature_wasm`.

**Ontwikkelaarsbericht**

De nieuwe **`WasmUtils`-API** bestaat uit de volgende methoden.

| Signatuur |
| --- |
| `CVRScriptObjectContext GetObjectContext()` |
| `CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` |
| `CVRScriptOwnerContext GetOwnerContext()` |

Als een binding een uitzondering veroorzaakt, vermeldt Unity de bindingklasse in het logbestand. Daardoor is een try/catch-blok rond elke aanroep vanuit de gastmodule overbodig.

## 4.0.0-Preview.27-WASM.25 [#400-preview27-wasm25]

Build-ID **22791065** op de branch `feature_wasm`.

**Ontwikkelaarsbericht**

Nieuwe API-elementen van **LocalPlayer**, uitsluitend beschikbaar voor werelden.

| API-element | Toelichting |
| --- | --- |
| `IgnoreCollision(Collider collider, bool ignore)` | Past `Physics.IgnoreCollision` toe tussen de opgegeven collider en alle colliders van de speler. |
| `SetHeadHiddenCamera(Camera camera, bool hideHead)` | Zodra de opgegeven camera `OnPreCull` activeert, verbergt het systeem het hoofd van de lokale speler. |
| `Respawn()` | Geen toelichting. |

Wereldscripts krijgen met de nieuwe **WorldSettings**-API toegang tot `SetPropVisibility(bool)` en `SetPlayerVisibility(bool)`, met hetzelfde effect als respectievelijk `CVRWorld.SetPlayerPropVisibility` en `SetPlayerRemotePlayerVisibility`. De ongebruikte stubs `CanUseFileStorage` en `RequestUseFileStorage` zijn uit `FileStorage` verdwenen.

**[geverifieerd]** In de huidige CCK-shim voor `FileStorage` ontbreken de hulpfuncties `CanUseFileStorage` en `RequestUseFileStorage`. Vraag het recht aan met `WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, ... })` en geef pas toegang als `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` in `OnWorldPermissionsChanged` aangeeft dat het recht is verleend.

## 4.0.0-Preview.27-WASM.26 [#400-preview27-wasm26]

Build-ID **22792582** op de branch `feature_wasm`.

**Ontwikkelaarsbericht**

| API | API-element | Toelichting |
| --- | --- | --- |
| **LocalPlayer** (alleen voor werelden) | `SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround = false)` | Stelt positie en rotatie efficiënter en voorspelbaarder in dan twee opeenvolgende aanroepen van `SetPosition` en `SetRotation`. Gebruik `updateGround = true` om het grondcontact en de koppeling met het platform opnieuw te bepalen. |
| **LocalPlayer** (alleen voor werelden) | `SignalDiscontinuity()` | Roep deze methode aan na het verplaatsen van de speler. De simulatie van dynamische avataronderdelen en de interpolatie op de clients van andere spelers slaan dan de tussenliggende beweging over, zodat de lokale speler en andere spelers de verplaatsing in één keer zien. |
| **Networking** | `long GetServerStartTime()` | Geeft het starttijdstip van de server terug als Unix-tijdstempel in milliseconden. |
| **Networking** | `long GetServerUptime()` | Geeft aan hoelang de server draait, in milliseconden. |

## 4.0.0-Preview.27-WASM.27 [#400-preview27-wasm27]

Build-ID **22810120** op de branch `feature_wasm`.

> *‘Deze build bevat meerdere niet-compatibele wijzigingen in bestaande API’s. Zoals eerder aangegeven bevinden het ontwerp en de ontwikkeling zich nog in een vroege fase, waarin zulke wijzigingen geregeld zullen voorkomen. Als een API verandert, moet de code doorgaans worden aangepast en opnieuw worden gecompileerd.’*

**Niet-compatibele wijziging van eigenschappen naar `Get*()`-methoden.** Volgens het team maken expliciete methodeaanroepen duidelijk dat het omzetten van gegevens tussen gastmodule en host werk kost. Die afspraak geldt uitsluitend voor de API's van CVR. API's van UnityEngine en andere bibliotheken vallen er dus buiten. Het team overweegt ook om alle CVR-API's het achtervoegsel `Api` te geven, zoals in `PlayerApi`, `AvatarApi`, `PropApi`, `PortalApi` en `CloneApi`, om naamconflicten met `UnityEngine.Avatar` en de component `CVRAvatar` te voorkomen.

**Gewijzigde eigenschappen van Prop**

| Oud | Nieuw |
| --- | --- |
| Eigenschap `Spawner` | `GetSpawner()` |
| Eigenschap `RootObject` | `GetRootObject()` |
| Eigenschap `RootTransform` | `GetRootTransform()` |
| Eigenschap `Name` | `GetName()` |
| Eigenschap `ContentId` | `GetContentId()` |

**Gewijzigde eigenschappen van Player**

| Oud | Nieuw |
| --- | --- |
| `UserId` | `GetUserId()` |
| `Username` | `GetUsername()` |
| `NetworkId` | `GetNetworkId()` |
| `GameObject` | `GetGameObject()` |
| `VoicePoint` | `GetVoicePoint()` |
| `ViewPoint` | `GetViewPoint()` |

**Gewijzigde eigenschappen van Avatar**

| Oud | Nieuw |
| --- | --- |
| `Wearer` | `GetWearer()` |
| `RootObject` | `GetRootObject()` |
| `RootTransform` | `GetRootTransform()` |
| `Name` | `GetName()` |
| `ContentId` | `GetContentId()` |

**Avatar** biedt daarnaast de nieuwe methoden `SetCollisionExcludeLayers(LayerMask)`, `GetCollisionExcludeLayers()` en `ResetCollisionExcludeLayers()`.

De `CVR.Avatar`-API is nu gekoppeld aan de bijbehorende bindings, waardoor bijvoorbeeld `Avatar localAvatar = LocalPlayer.PlayerObject.GetWornAvatar();` werkt. De levenscycluscontroles die sinds de herziening van het handlebeheer voor WASM-toegang niet goed werkten, zijn hersteld. **Voor `Username` vervalt het wereldrecht User Identity.** `GetUsername()` werkt voortaan zonder `AccessUserIdentity`, dat voor `GetUserId()` vereist blijft. De bindings voor Avatar, Prop en Player geven uitzonderingen nu ook door tussen host en gastmodule, en de logregels voor zulke uitzonderingen vermelden voortaan de bindingklasse.
