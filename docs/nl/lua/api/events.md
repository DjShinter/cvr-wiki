---
title: "Gebeurtenissen"
description: "De functies die ChilloutVR in een Lua-script aanroept bij gebeurtenissen van Unity en het spel, hun uitvoermomenten, tijdslimieten en de gevolgen van een fout."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "daa88b16b4de"
---

Definieer voor het afhandelen van een gebeurtenis een globale functie met de naam van die gebeurtenis. Het spel roept die functie vervolgens aan. Er zijn twee groepen. Unity-gebeurtenissen zoals `Start`, `Update` en callbacks voor botsingen en triggers komen van de component `CVR Lua ClientBehaviour` zelf. De spelgebeurtenissen hebben betrekking op spelers, avatars, props, de verbinding met de instantie en het wisselen van VR-modus.

```lua
function Start()
    print("Started on " .. name)
end

function OnPlayerJoined(player)
    print(player.Username .. " joined")
end
```

## Registratie van gebeurtenisfuncties [#how-the-game-finds-your-functions]

Het spel bekijkt de globale functies van het script eenmaal, direct nadat de code op het hoogste niveau van het script is uitgevoerd. Alleen gebeurtenisfuncties die op dat moment bestaan worden aangeroepen. Definieer ze daarom op het hoogste niveau van het bestand. Een gebeurtenisfunctie die pas later wordt gedefinieerd, bijvoorbeeld binnen `Start`, wordt nooit aangeroepen. Gebeurtenisfuncties moeten globaal zijn. Een `local function Update()` wordt nooit aangeroepen.

De meeste gebeurtenissen worden alleen afgehandeld zolang de component actief en ingeschakeld is. Voor `Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy` en `OnApplicationQuit` gelden de gebruikelijke regels van Unity. Een script op een aanvankelijk inactief GameObject wordt pas uitgevoerd zodra het object voor het eerst actief wordt. Dat geldt ook voor de code op het hoogste niveau van het script.

Veel Unity-gebeurtenissen geven Unity-objecten door, zoals de `Collider` in `OnTriggerEnter` of de `Collision` in `OnCollisionEnter`. Laad de module waartoe die typen behoren, doorgaans met `UnityEngine = require("UnityEngine")` bovenaan het script, zodat de functie de objecten kan ontvangen.

Spelgebeurtenissen komen binnen vanaf het moment dat `Start` van de component wordt uitgevoerd. Spelers die zich op dat moment al in de instantie bevinden veroorzaken geen `OnPlayerJoined`. Lees daarom indien nodig `PlayerAPI.RemotePlayers` uit in `Start` om alle andere spelers te vinden.

Andere scripts mogen gebeurtenisfuncties niet via `CallGlobalFunction` aanroepen. Zo'n poging stopt het ontvangende script met een fout, zoals beschreven bij [Lua-scriptinstantie](./lua-behaviour#methods).

Ook een CVR Interactable in een wereld of prop kan globale functies van het script aanroepen. Voeg een actie Lua Function Call toe, sleep het GameObject met de component `CVR Lua ClientBehaviour` naar Lua Behaviour en vul bij Global Function Name de naam van de functie in. Het spel roept die globale functie zonder argumenten aan, met dezelfde tijdslimiet van 1 seconde als bij een gebeurtenis. Als het script geen functie met die naam bevat, gebeurt er niets. Bij een bestaande gebeurtenisfunctie stopt het script met de foutmelding `... is a Game Event function, and can't be manually called!`. Bij [CVR Interactable](/cck/components/cvr-interactable) staat welke triggers de actie kunnen uitvoeren.

## Opstartvolgorde [#startup-order]

1. De code op het hoogste niveau van het script draait vlak voordat het script de eerste gebeurtenis ontvangt (normaal gesproken `Awake`, wanneer het object actief wordt). Plaats aanroepen van `require`, constanten en functiedefinities op dit niveau.
2. Eerst draait `Awake`, gevolgd door `OnEnable` en daarna `Start`.
3. Zolang de component ingeschakeld is, draaien `Update`, `LateUpdate` en `FixedUpdate` elk frame of elke simulatiestap. De overige gebeurtenissen komen binnen wanneer ze zich voordoen.
4. `OnDisable` en `OnDestroy` draaien wanneer het object wordt uitgeschakeld of de content uit het geheugen wordt verwijderd.

## Tijdslimieten [#time-limits]

| Code | Limiet |
| --- | --- |
| Code op het hoogste niveau van het script | 5 seconden |
| Elke aanroep van een gebeurtenisfunctie, bijvoorbeeld één `Update` | 1 seconde |
| Elke aanroep van `CallGlobalFunction` | 1 seconde |

Als code langer draait dan toegestaan, stopt het spel de uitvoering met de foutmelding `Method <name> took too long to execute.` (`RunScript` bij code op het hoogste niveau). Dan gelden de regels in de volgende sectie. Voor gewone scripts is de limiet ruim. Die wordt alleen bereikt bij een oneindige lus of een zeer omvangrijke taak binnen één frame. Verdeel grote taken over meerdere frames.

## Foutafhandeling [#when-something-goes-wrong]

Een Lua-fout binnen een gebeurtenisfunctie stopt het script definitief. Dit geldt voor een geweigerde aanroep, het aanroepen van een `nil`-waarde, `error(...)`, een mislukte `assert` en het overschrijden van de tijdslimiet. Het spel schrijft `Script Runtime Exception (Deferred): ` naar het logbestand, gevolgd door de foutmelding en het regelnummer, schakelt de component uit en roept geen enkele functie van het script meer aan. Scripts kunnen fouten niet opvangen, omdat `pcall` en `xpcall` niet beschikbaar zijn. Het script blijft gestopt totdat de content opnieuw wordt geladen. Spawn de prop opnieuw, herlaad de avatar of betreed de wereld opnieuw.

Een fout in de code op het hoogste niveau verschijnt in het logbestand als `Script Runtime Exception: ...`, of als `Syntax Error: ...` bij ongeldige syntaxis. Na een syntaxisfout wordt niets in het script uitgevoerd. Bij een runtimefout stopt de uitvoering van de code op het hoogste niveau op die regel. Functies die daarboven zijn gedefinieerd draaien nog wel bij gebeurtenissen. Alles wat daaronder staat bestaat niet.

Spelers zien geen melding wanneer een script stopt. De fout staat in `Player.log` op een regel die begint met `[Lua]` en in de Lua-console in het hoofdmenu van het spel. Controleer een van beide als een script niets lijkt te doen.

## Spel [#game]

### Spelergebeurtenissen [#player-events]

| Gebeurtenis | Beschrijving |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` (argumenten: [Player](player-api#player)) | Wanneer een andere speler de instantie betreedt. |
| `OnPlayerLeft(remotePlayer)` (argumenten: [Player](player-api#player)) | Wanneer een andere speler de instantie verlaat. |

### Avatar-gebeurtenissen [#avatar-events]

| Gebeurtenis | Beschrijving |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` (argumenten: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Wanneer de avatar van de lokale speler geladen wordt. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` (argumenten: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Wanneer de avatar van de lokale speler wordt verwijderd. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` (argumenten: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Wanneer de avatar van een andere speler geladen wordt. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` (argumenten: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Wanneer de avatar van een andere speler wordt verwijderd. |

Deze vier gebeurtenissen worden alleen geactiveerd voor echte avatars. De [Lookalike](/avatars/lookalikes) of het vervangende model dat een speler voorstelt terwijl de avatar laadt, geblokkeerd is of niet kon worden geladen op de lokale client, veroorzaakt deze gebeurtenissen nooit. Een avatar die op de lokale client nooit laadt, leidt daar dus nooit tot een laadgebeurtenis. Vóór 2026.6.0 veroorzaakte het vervangende model bij een geblokkeerde avatar of een avatar die niet kon worden geladen deze gebeurtenissen ook. Een avatar van een andere speler die wegens afstand of de ingestelde limiet voor zichtbare avatars verborgen is, geldt nog als geladen totdat die 60 seconden (de standaardwaarde) verborgen is gebleven. Het spel verwijdert de avatar dan uit het geheugen en `OnRemotePlayerAvatarClear` treedt op. Zodra de avatar weer wordt weergegeven en opnieuw geladen is, volgt opnieuw `OnRemotePlayerAvatarLoaded`.

Een avatar van een andere speler blijft inactief zolang het spel wacht op de eerste pose en de avatarinstellingen van de speler die de avatar draagt. Pas daarna treedt `OnRemotePlayerAvatarLoaded` op. Als tijdens het wachten een volledige set gesynchroniseerde parameters is binnengekomen, vergelijkt het spel die vóór de gebeurtenis met de parameterindeling van de avatar. Het past de parameters alleen toe als de indeling overeenkomt. De gebeurtenis geeft dus geen uitsluitsel over de synchronisatie van parameters.

### Instantiegebeurtenissen [#instances-events]

| Gebeurtenis | Beschrijving |
| --- | --- |
| `OnInstanceConnected()` | Zodra de client verbinding maakt met een online instantie. |
| `OnInstanceDisconnected()` | Wanneer de client de verbinding met een online instantie verbreekt. |
| `OnInstanceConnectionLost()` | Wanneer de client de verbinding met een online instantie verliest. |
| `OnInstanceConnectionRecovered()` | Zodra de verbinding met de instantie is hersteld. |

### Propgebeurtenissen [#spawnable-events]

| Gebeurtenis | Beschrijving |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)` (argumenten: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Wanneer een prop wordt gespawnd. |
| `OnSpawnableDestroyed(spawnable, spawner)` (argumenten: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Wanneer een prop wordt verwijderd. |

### Gebeurtenissen bij het wisselen van VR-modus [#vr-mode-switch-events]

| Gebeurtenis | Beschrijving |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | In het frame voordat de wissel tussen desktop en VR begint. De wissel kan nog mislukken. |
| `OnPostVRModeSwitch(switchingToXR : bool)` | In het frame na een geslaagde wissel. |
| `OnFailedVRModeSwitch(switchingToXR : bool)` | In het frame na een mislukte wissel. |

## Unity [#unity]

Dit zijn de berichten van Unity's `MonoBehaviour`, die onder dezelfde namen aan het script worden doorgegeven.

### Algemene gebeurtenissen [#general-events]

| Gebeurtenis | Beschrijving |
| --- | --- |
| `Awake()` | Eenmaal bij het laden van de scriptinstantie. |
| `Start()` | Eenmaal vóór de eerste `Update`. |
| `Update()` | Elk frame. |
| `FixedUpdate()` | Elke simulatiestap. |
| `LateUpdate()` | Elk frame na alle aanroepen van `Update`. |
| `OnEnable()` | Zodra de component ingeschakeld en actief is. |
| `OnDisable()` | Zodra de component wordt uitgeschakeld. |
| `OnDestroy()` | Wanneer de component wordt vernietigd, bijvoorbeeld als de content uit het geheugen wordt verwijderd. |

:::note
ChilloutVR stemt de frequentie van de fysicasimulatie in VR af op de verversingsfrequentie van de headset en op desktop op de beoogde framerate, tussen 30 Hz en 144 Hz. Bij een lage framerate verlaagt het spel de simulatiefrequentie. Daardoor kan de frequentie van `FixedUpdate` van speler tot speler verschillen. Vermenigvuldig met `UnityEngine.Time.fixedDeltaTime` in plaats van uit te gaan van een vaste stapgrootte.
:::

### Gebeurtenissen met een bijzondere uitvoervolgorde [#special-execution-order-events]

| Gebeurtenis | Beschrijving |
| --- | --- |
| `OnPostFixedUpdate()` | Werkt als `FixedUpdate()`, maar draait na alle andere aanroepen van `FixedUpdate()` in het frame. |
| `OnPostUpdate()` | Werkt als `Update()`, maar draait na alle andere aanroepen van `Update()` in het frame. |
| `OnPostLateUpdate()` | Werkt als `LateUpdate()`, maar draait na alle andere aanroepen van `LateUpdate()` in het frame. |

### Botsingsgebeurtenissen [#collision-events]

| Gebeurtenis | Beschrijving |
| --- | --- |
| `OnCollisionEnter(collision)` | Deze collider of Rigidbody komt in contact met een andere. |
| `OnCollisionStay(collision)` | Elke simulatiestap zolang beide contact houden. |
| `OnCollisionExit(collision)` | Zodra het contact wordt verbroken. |
| `OnCollisionEnter2D(collision)` | De 2D-versie van `OnCollisionEnter`. |
| `OnCollisionStay2D(collision)` | De 2D-versie van `OnCollisionStay`. |
| `OnCollisionExit2D(collision)` | De 2D-versie van `OnCollisionExit`. |
| `OnControllerColliderHit(hit)` | In de huidige spelbuild niet bruikbaar vanuit Lua. Het spel kan de botsingsgegevens niet aan Lua doorgeven. Als deze functie is gedefinieerd, stopt het script zodra een `CharacterController` op dit object voor het eerst tegen een collider botst. |

### Triggergebeurtenissen [#trigger-events]

| Gebeurtenis | Beschrijving |
| --- | --- |
| `OnTriggerEnter(other)` | Een collider betreedt dit triggergebied. |
| `OnTriggerStay(other)` | Elke simulatiestap voor elke collider in het triggergebied. |
| `OnTriggerExit(other)` | Een collider verlaat dit triggergebied. |
| `OnTriggerEnter2D(collision)` | De 2D-versie van `OnTriggerEnter`. |
| `OnTriggerStay2D(collision)` | De 2D-versie van `OnTriggerStay`. |
| `OnTriggerExit2D(collision)` | De 2D-versie van `OnTriggerExit`. |

### Muisgebeurtenissen [#mouse-events]

| Gebeurtenis | Beschrijving |
| --- | --- |
| `OnMouseDown()` | Bij het indrukken van de muisknop terwijl de aanwijzer zich boven de collider bevindt. |
| `OnMouseDrag()` | Zolang de muisknop ingedrukt blijft na een klik op de collider. |
| `OnMouseEnter()` | De muisaanwijzer komt boven de collider. |
| `OnMouseExit()` | De muisaanwijzer verlaat de collider. |
| `OnMouseOver()` | Elk frame zolang de muisaanwijzer zich boven de collider bevindt. |
| `OnMouseUp()` | De muisknop wordt losgelaten. |
| `OnMouseUpAsButton()` | De muisknop wordt boven dezelfde collider losgelaten als waar die werd ingedrukt. |

### Gebeurtenissen van de toepassing [#application-events]

| Gebeurtenis | Beschrijving |
| --- | --- |
| `OnApplicationQuit()` | Vóór het afsluiten van het spel. |
| `OnApplicationPause(pause)` | Het spel pauzeert of gaat verder. |
| `OnApplicationFocus(focus)` | Het spelvenster krijgt of verliest de focus. |

### Animator-gebeurtenissen [#animator-events]

| Gebeurtenis | Beschrijving |
| --- | --- |
| `OnAnimatorMove()` | Wanneer een `Animator` een beweging uitvoert. |
| `OnAnimatorIK(layerIndex)` | Wanneer de `Animator` IK voorbereidt. |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | De Animator gaat over naar een toestand met een state behaviour van de CCK `StateMachineCallbackSender` dat naar dit script verwijst. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | De Animator verlaat die toestand. |

`StateMachineCallbackSender` zoekt het ontvangende script via een relatief pad vanaf de Animator. Bij avatars van andere spelers en props die door een andere speler zijn gespawnd, geeft het de callback alleen door als de optie `localOnly` uitstaat.

### Gebeurtenissen van deeltjessystemen [#particle-events]

| Gebeurtenis | Beschrijving |
| --- | --- |
| `OnParticleCollision(other)` | Een deeltje raakt een collider. |
| `OnParticleSystemStopped()` | Alle deeltjes in het systeem zijn verdwenen en er ontstaan geen nieuwe meer. |
| `OnParticleTrigger()` | Deeltjes voldoen aan de voorwaarden van de triggermodule. |
| `OnParticleUpdateJobScheduled()` | De updatetaak van het deeltjessysteem is ingepland. |

### Transform-gebeurtenissen [#transform-events]

| Gebeurtenis | Beschrijving |
| --- | --- |
| `OnTransformParentChanged()` | Bij een wijziging in een direct of indirect bovenliggend object van de Transform. |
| `OnTransformChildrenChanged()` | De lijst met onderliggende objecten verandert. |
| `OnBeforeTransformParentChanged()` | Vóór een wijziging van het bovenliggende object. |

### Rendergebeurtenissen [#rendering-events]

| Gebeurtenis | Beschrijving |
| --- | --- |
| `OnBecameVisible()` | De renderer komt in beeld bij een camera. |
| `OnBecameInvisible()` | De renderer is bij geen enkele camera meer in beeld. |
| `OnWillRenderObject()` | Voor elke camera die het object rendert. |
| `OnRenderObject()` | Nadat een camera de scène heeft gerenderd. |
| `OnPreCull()` | Voordat een camera bepaalt welke objecten in de scène buiten beeld vallen. |
| `OnPreRender()` | Voordat een camera de scène rendert. |
| `OnPostRender()` | Nadat een camera klaar is met renderen. |
| `OnRenderImage(source, destination)` | Nadat een camera klaar is met renderen, met de bron- en doelrendertextuur als argumenten. |
| `OnDrawRuntimeGizmos()` | Wanneer het spel runtimegizmo's tekent. De tekenmethoden van [DebugAPI](./debug-api) werken alleen binnen deze functie. |

### Canvas-gebeurtenissen [#canvas-events]

| Gebeurtenis | Beschrijving |
| --- | --- |
| `OnCanvasGroupChanged()` | De `CanvasGroup` verandert. |
| `OnRectTransformRemoved()` | De `RectTransform` wordt verwijderd. |
| `OnRectTransformDimensionsChange()` | De afmetingen van de `RectTransform` veranderen. |

### Gebeurtenissen bij gewrichtsbreuk [#joint-events]

| Gebeurtenis | Beschrijving |
| --- | --- |
| `OnJointBreak(breakForce)` | Een gewricht op hetzelfde GameObject breekt. |
| `OnJointBreak2D(joint)` | Een `Joint2D` op hetzelfde GameObject breekt. |
