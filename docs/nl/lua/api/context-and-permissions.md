---
title: "Context en rechten"
description: "Welke spelers een ChilloutVR Lua-script uitvoeren, wat het script mag uitlezen en wijzigen op avatars, props en werelden, en welke fouten optreden bij niet-toegestane aanroepen."
tags: [lua, permissions, security]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "fbaf00101ae7"
---

Elk Lua-script draait binnen de content waarmee het is geüpload. Bij elke aanroep controleert het spel drie zaken. Het controleert het contenttype (avatar, prop of wereld), het eigenaarschap van de lokale speler en of het aangesproken object tot de eigen content van het script behoort. Leestoegang is bijna overal toegestaan. Wijzigingen zijn meestal beperkt tot de eigen content en voor enkele aanroepen is eigenaarschap vereist. Een niet-toegestane aanroep geeft een fout die het script stopt. Deze pagina beschrijft hoe scripts zulke fouten kunnen voorkomen.

## Uitvoering van scripts per speler [#which-players-run-your-script]

Lua heeft geen netwerkcommunicatie. Elke speler die een script uitvoert, draait dus een eigen kopie op de eigen computer. Welke spelers het script uitvoeren, hangt af van het contenttype en van een schakelaar op de component `CVR Lua ClientBehaviour`.

| Content | Schakelaar aan (standaard) | Schakelaar uit |
| --- | --- | --- |
| Avatar ("Run only for Avatar's Wearer") | Alleen de client van de speler die de avatar draagt, voert het script uit. Op andere clients start het script nooit. | Elke client die de avatar laadt, voert een eigen kopie uit. `IsWornByMe` is alleen `true` op de client van de speler die de avatar draagt. |
| Prop ("Run only for Prop's Spawner") | Alleen de client van de speler die de prop heeft gespawnd, voert het script uit. Andere clients verwijderen de component bij het laden van de prop. | Elke client die de prop laadt, voert een eigen kopie uit. `IsSpawnedByMe` is alleen `true` op de client van de speler die de prop heeft gespawnd. |

Wereldscripts hebben geen schakelaar. Elke speler in de wereld voert een eigen kopie uit.

Laat de schakelaar aanstaan, tenzij alle kijkers de code echt moeten uitvoeren, bijvoorbeeld om lokaal iets te animeren wat de Animator van de avatar niet kan. De CCK geeft een waarschuwing als de schakelaar op een avatar wordt uitgezet.

Spelers kunnen scripts ook blokkeren. Het contentfilter in de spelinstellingen heeft een Scripts-filter voor avatars en een voor props. Standaard staan beide filters alleen scripts toe op content die een vriend draagt of heeft gespawnd. De eigen avatar en props tellen daarbij ook mee als content van een vriend. Als een speler via zelfmoderatie de weergave van een avatar afdwingt (Force Show onder Avatar Visibility in de spelerslijst van het Quick Menu), draaien de scripts ervan ook als het filter ze anders zou blokkeren. Bij het afdwingen van de weergave van een prop geldt dit niet. Op wereldscripts hebben deze filters geen invloed. De pagina [Contentfilters](/cck/content-filtering#filter-settings) vermeldt de filterwaarden.

Bij een geblokkeerd script verschijnt er geen melding voor de speler. Het script start gewoon niet. Scripts draaien bovendien alleen op de optionele Steam-branches public-scripting en public-nightly. De standaardbranch public verwijdert Lua-componenten uit alle content. Zorg dat een avatar of prop er ook zonder het script goed genoeg uitziet en bruikbaar blijft.

Lua kan geen berichten tussen spelers versturen, maar alle spelers kunnen wel hetzelfde resultaat zien. Laat de schakelaar aanstaan, zodat alleen de kopie van de eigenaar de toestand bepaalt. Laat die kopie vervolgens zaken wijzigen die het spel al synchroniseert. Bij een prop bereikt een verplaatsing van het hoofdobject (het object met `CVR Spawnable`) of een onderliggend object waarvoor onderliggende synchronisatie is ingesteld alle spelers. Met `SetValue(index, value)` op de `CVR Spawnable` van de prop verandert een van de synchronisatiewaarden (index `0` is de eerste in de Inspector; laad de module `CVR.CCK` voordat de component wordt opgezocht). De bijbehorende Animator-parameter verandert daardoor bij iedereen. Bij een avatar wijzigt `SetParameter` op de eigen avatar van de speler een gesynchroniseerde parameter voor iedereen, net als het menu ([AvatarAPI](./avatar-api#animator-parameters)).

## Objecten uitlezen en wijzigen [#reading-and-changing-objects]

Een script mag vrijwel alles uitlezen wat het kan bereiken, waaronder de avatar van een andere speler, een prop die iemand anders heeft gespawnd, objecten in de wereld en treffers van raycasts. Afgezien van de methoden die onder de tabel staan, mag het alleen objecten wijzigen die tot de eigen content behoren.

| Locatie van het script | Wijzigbare objecten |
| --- | --- |
| Avatar | Alles onder het hoofdobject van de avatar. |
| Prop | Alles onder het hoofdobject van de prop (het object met `CVR Spawnable`). |
| Wereld | Objecten in de wereldscène. |

Elke setter van een eigenschap op een object buiten de eigen content geeft een fout. Dat geldt ook voor de meeste methoden die iets wijzigen, zoals `SetActive`, de methoden van `Transform` en de setters van `Animator`. Sommige methoden slaan deze controle over en werken op elk bereikbaar object. Voorbeelden zijn `Rigidbody.AddForce` en de andere methoden voor het uitoefenen van krachten, `AudioSource.Play` en `Stop`, `SkinnedMeshRenderer.SetBlendShapeWeight`, `SetText` op TextMeshPro-tekst, `SetParameter` op elke avatar ([AvatarAPI](./avatar-api#animator-parameters)), `CVRSpawnable.SetValue`, de meeste methoden van `CVRPickupObject`, `CVRAttachment.DeAttach` en `CallGlobalFunction`, `Crash` en `Destroy` op de `CVR Lua ClientBehaviour` van een ander script ([Lua-scriptinstantie](./lua-behaviour)). Scripts op andere content kunnen deze methoden ook op de objecten van de eigen content aanroepen. Houd daar bij het bouwen rekening mee, zodat de content blijft werken. Objecten die een script met `UnityEngine.GameObject("name")` aanmaakt, worden samen met de bijbehorende content verwijderd. Ze staan echter bovenaan de scènehiërarchie, buiten het eigen hoofdobject, en vallen voor een avatar- of propscript dus ook buiten de eigen content.

```lua
UnityEngine = require("UnityEngine")

function Update()
    local other = PlayerAPI.GetClosestPlayer(transform.position)
    -- The closest player can be you, so skip the local player.
    if other == nil or other.IsLocal then return end

    -- Reading another player's avatar is fine.
    local head = other.Avatar.GetBonePosition(UnityEngine.HumanBodyBones.Head)
    if head == nil then return end

    -- Changing your own objects is fine.
    transform.LookAt(head)

    -- Changing an object inside someone else's prop raises
    -- "Access to property position (set) denied in a EXTERNAL_CONTENT scope context."
    -- someoneElsesProp.RootTransform.position = head
end
```

Dezelfde regel geldt voor [Bound Objects](./globals#bound-objects). Een koppeling naar een object buiten de eigen content levert `nil` op. In het logbestand van het script staat waarom. Alleen wereldscripts kunnen prefabs koppelen.

## Aanroepen waarvoor eigenaarschap vereist is [#calls-that-need-the-owner]

De eigenaar van een avatar is de speler die de avatar draagt. De eigenaar van een prop is de speler die de prop heeft gespawnd. Bij wereldscripts geldt de lokale speler altijd als eigenaar. Zolang de uitvoeringsschakelaar aanstaat, voert alleen de eigenaar het script uit. Deze beperkingen worden dus pas relevant als de schakelaar uitstaat.

| Aanroep | Wie mag aanroepen |
| --- | --- |
| `Player.Respawn()`, `SetFlight(...)`, `SetImmobilized(...)`, `SwitchAvatar(...)` | De eigenaar. Zie [PlayerAPI](./player-api#who-can-call-what). |
| `Player.SetBodyControlHeadWeight(...)` en de overige `SetBodyControl*`-gewichten | De eigenaar. |
| `Storage.Private`, en `Set*` en `Clear()` op beide soorten opslag | De eigenaar. Iedereen kan `Storage.Public` uitlezen. Zie [Opslag](./storage). |

Voor aanroepen die de beweging beïnvloeden, zoals `TeleportPlayerTo`, `AddForce` en `SetPosition`, is eigenaarschap niet vereist. Het spel voert ze alleen uit als zowel de eigen bewegingsinstelling van de speler als de wereld dit toestaat. Zie de regels onder [Toegestane aanroepen per speler](./player-api#who-can-call-what).

## Aanroepen voor specifieke contenttypen [#calls-that-only-work-on-one-content-type]

Het grootste deel van de API werkt zowel in avatar- en propscripts als in wereldscripts. Voor de volgende onderdelen geldt een beperking.

| Alleen in | API-elementen |
| --- | --- |
| Wereldscripts | Meshes aanmaken (`UnityEngine.Mesh()` of `UnityEngine.NewMesh()`) en alle API-elementen van `Mesh` en `MeshFilter`, `CharacterController`, `RenderSettings`, `GameObject.Instantiate` en `GameObject.CreatePrimitive`, `Physics.IgnoreLayerCollision`, `Physics.RebuildBroadphaseRegions`, `Camera.GetSkyboxMaterial`, de CCK-component `CVRVideoPlayer` met de afspeellijsten, `CVRVariableBuffer` en de façade `RCC`. |
| Avatarscripts | `AvatarAPI.CurrentAvatar` en `UnityEngine.AudioRenderer` (alleen voor de speler die de avatar draagt). |

Een aanroep vanuit het verkeerde contenttype geeft een fout waarin het contenttype staat, bijvoorbeeld `Access to property CurrentAvatar (get) denied in a PROP object context.`

## Geweigerde aanroepen [#when-a-call-is-denied]

Een geweigerde aanroep geeft een Lua-fout met een melding die aangeeft welke controle is mislukt.

```text
Access to method Respawn denied in a OTHER owner context.
Access to property CurrentAvatar (get) denied in a WORLD object context.
Access to property position (set) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) .ctor() denied in a PROP object context.
```

De fout breekt de gebeurtenis waarin de aanroep plaatsvond af en stopt het script definitief. Het spel schrijft `Script Runtime Exception (Deferred): ...` naar het logbestand, gevolgd door de melding en de betreffende regel, en schakelt de component uit. Het script blijft gestopt totdat de content opnieuw wordt geladen. Scripts kunnen fouten niet afvangen omdat `pcall` en `xpcall` niet beschikbaar zijn. Voer de controle daarom vóór de aanroep uit. Vlak voor de fout schrijft het spel ook een regel naar het logbestand die begint met `<CVRLuaContext` en het contenttype en de eigenaarscontext toont waarin het script draaide.

| Tekst in de melding | Betekenis | Oplossing |
| --- | --- | --- |
| `AVATAR`, `PROP` of `WORLD object context` | Het API-element werkt niet bij dit contenttype. | Raadpleeg de bovenstaande tabel of verplaats de code naar content van het juiste type. Controleer eerst `RunningInAvatar`, `RunningInProp` of `RunningInWorld` als meerdere contenttypen het script gebruiken. |
| `OTHER owner context` | De speler op deze client draagt de avatar niet of heeft de prop niet gespawnd. | Beëindig de functie voortijdig tenzij `IsWornByMe` of `IsSpawnedByMe` waar is, of laat de uitvoeringsschakelaar aanstaan. |
| `EXTERNAL_CONTENT scope context` | Het object behoort tot een andere avatar, prop of de wereld. | Lees het object alleen uit. Wijzig eigen objecten. |
| `INTERNAL scope context` | Het object behoort tot het spel zelf, zoals de rig van de speler of de menu's. | Gebruik de API's van het spel (`PlayerAPI`, `AvatarAPI`) in plaats van de objecten. |
| `NONE scope context` | Het object is een prefabasset en geen object in de scène. | Een prefabasset kan vanuit Lua niet worden uitgelezen of gewijzigd. Elk API-element op die asset geeft deze fout. Een wereldscript kan de prefab koppelen, doorgeven aan `GameObject.Instantiate` en vervolgens de kopie gebruiken. |

## Controles in gedeelde code [#guarding-shared-code]

Een script dat mogelijk ook op de clients van kijkers draait of voor meerdere contenttypen wordt gebruikt, hoort vóór de aanroep te controleren of het API-element voor die eigenaar of dat contenttype beschikbaar is.

```lua
UnityEngine = require("UnityEngine")
CVR = require("CVR")

local function IsOwner()
    if RunningInAvatar then return IsWornByMe end
    if RunningInProp then return IsSpawnedByMe end
    return true -- world scripts always count as owner
end

function OnTriggerEnter(other)
    if not IsOwner() then return end
    -- Only react to the local player's own collider.
    if other.gameObject.layer ~= CVR.CVRLayers.PlayerLocal then return end
    PlayerAPI.LocalPlayer.Respawn()
end
```

Door `UnityEngine` te laden kan het spel de collider doorgeven aan `OnTriggerEnter` ([Gebeurtenissen](./events#how-the-game-finds-your-functions)). De laagcontrole voorkomt dat colliders van andere spelers of props de lokale speler laten respawnen.

Deze controles draaien op de computer van elke speler. Ze bepalen het gedrag van het script op die client en hebben geen zeggenschap over de rechten van spelers in de instantie als geheel. De pagina [Beveiliging](../security) behandelt de gevolgen daarvan voor zaken waarbij die rechten van belang zijn.

## Verwante onderwerpen [#related]

[Globale variabelen](./globals) vermeldt de contextvlaggen, [Gebeurtenissen](./events) de functies die het spel aanroept en het [bindingsoverzicht](./bindings) de typen die Lua kan bereiken. WASM-scripts gebruiken een vergelijkbaar model, zoals beschreven op de WASM-pagina [Rechten](/wasm/permissions).
