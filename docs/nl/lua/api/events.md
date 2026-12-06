---
title: "Gebeurtenissen"
description: "Lua-callbacks voor spelgebeurtenissen van ChilloutVR en MonoBehaviour-gebeurtenissen van Unity."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "e488b9d20509"
---

Definieer voor de afhandeling van een gebeurtenis een globale functie met de naam van die gebeurtenis. Het spel roept die functie aan zodra de gebeurtenis plaatsvindt. Spelgebeurtenissen betreffen spelers, avatars, de verbinding met de instantie, props en wisselingen van VR-modus. De tweede groep bestaat uit Unity-gebeurtenissen, die de component `CVRLuaClientBehaviour` alleen doorgeeft zolang die actief en ingeschakeld is.

De afhandelingsfuncties moeten globaal zijn en kunnen vanuit een ander script niet via `CallGlobalFunction` worden aangeroepen.

## Spelgebeurtenissen [#game]

### Spelersgebeurtenissen [#player-events]

| Gebeurtenis | Beschrijving |
|---------------------------------------------------------------------------|--------------------------------------------------|
| `OnPlayerJoined(remotePlayer)` <br>(Argumenten: [Player](player-api#player)) | Wanneer een andere speler zich bij de instantie aansluit. |
| `OnPlayerLeft(remotePlayer)`  <br>(Argumenten: [Player](player-api#player)) | Bij het vertrek van een andere speler uit de instantie. |

### Avatargebeurtenissen [#avatar-events]

| Gebeurtenis | Beschrijving |
|-------------------------------------------------------------------------------------------------------------------------------|----------------------------------------------|
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` <br>(Argumenten: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Zodra het spel de avatar van de lokale speler heeft geladen. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` <br>(Argumenten: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Wanneer het spel de avatar van de lokale speler verwijdert. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` <br>(Argumenten: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Zodra het spel de avatar van een andere speler heeft geladen. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` <br>(Argumenten: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Wanneer het spel de avatar van een andere speler verwijdert. |

:::note[Vooruitblik op public-nightly]
Vanaf build 27128313 (2026-12-03) blijft de avatar van een andere speler inactief zolang het spel wacht op de eerste pose en avatarinstellingen van de speler die de avatar draagt. Pas als het wachten voorbij is, roept het spel `OnRemotePlayerAvatarLoaded` aan. Is tijdens het wachten een volledige set gesynchroniseerde parameters binnengekomen, dan controleert het spel vóór de aanroep of die set bij de parameterindeling van de avatar past. Het past de set alleen toe als de indeling overeenkomt. De gebeurtenis geeft daarom geen uitsluitsel over de synchronisatie van de parameters.
:::

### Instantiegebeurtenissen [#instances-events]

| Gebeurtenis | Beschrijving |
|-----------------------------------|-------------------------------------------------------|
| `OnInstanceConnected()` | Zodra de client verbinding maakt met een online instantie. |
| `OnInstanceDisconnected()` | Wanneer de client de verbinding met een online instantie verbreekt. |
| `OnInstanceConnectionLost()` | Bij verlies van de verbinding met een online instantie. |
| `OnInstanceConnectionRecovered()` | Zodra de verbinding met de instantie is hersteld. |

### Gebeurtenissen voor spawnables [#spawnable-events]

| Gebeurtenis | Beschrijving |
|--------------------------------------------------------------------------------------------------------------------------------|-------------------------------------|
| `OnSpawnableCreated(spawnable, spawner)` <br>(Argumenten: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Wanneer het spel een spawnable spawnt. |
| `OnSpawnableDestroyed(spawnable, spawner)` <br>(Argumenten: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Wanneer het spel een spawnable verwijdert. |

### Gebeurtenissen bij een wissel van VR-modus [#vr-mode-switch-events]

| Gebeurtenis | Beschrijving |
|---------------------------------------------|---------------------------------------------------------------------------------------|
| `OnPreVRModeSwitch(switchingToXR : bool)` | In het frame voordat de XR-loaders worden geïnitialiseerd. Op dat moment kan de wissel nog mislukken. |
| `OnPostVRModeSwitch(switchingToXR: bool)` | In het frame nadat de XR-loaders zijn geïnitialiseerd, wat aangeeft dat de wissel is gelukt. |
| `OnFailedVRModeSwitch(switchingToXR: bool)` | In het eerste frame na een mislukte wissel. |

## Unity-gebeurtenissen [#unity]

De meeste MonoBehaviour-gebeurtenissen van Unity komen ook bij het Lua-script terecht. Definieer functies met de onderstaande namen om deze gebeurtenissen af te handelen.

### Algemene gebeurtenissen [#general-events]

| Gebeurtenis | Beschrijving |
|-----------------|-----------------------------------------------------------------------------------------------------|
| `Awake()` | Bij het laden van een ingeschakelde scriptinstantie. |
| `Start()` | In het frame waarin het script wordt ingeschakeld, voordat Unity voor het eerst `Update` aanroept. |
| `Update()` | In elk frame waarin het script is ingeschakeld. |
| `FixedUpdate()` | Voor de berekeningen van de fysicasimulatie. |
| `LateUpdate()` | In elk frame waarin het script is ingeschakeld. |
| `OnEnable()` | Zodra het object zowel actief als ingeschakeld is. |
| `OnDisable()` | Bij het uitschakelen van het script. |
| `OnDestroy()` | Bij het vernietigen van het script. |

:::note
ChilloutVR stelt `UnityEngine.Time.fixedDeltaTime` in op basis van de beoogde verversingsfrequentie, waarvoor het bij OpenXR de verversingsfrequentie van de headset gebruikt en anders de beoogde framerate. Het spel houdt die frequentie tussen 30 en 144 Hz, waardoor het aantal simulatiestappen per seconde afhangt van de configuratie van de speler.
:::

### Gebeurtenissen na een updatefase [#special-execution-order-events]

| Gebeurtenis | Beschrijving |
|-----------------------|------------------------------------------------------------------------------------------------------------------|
| `OnPostFixedUpdate()` | Werkt als `FixedUpdate()`, met als verschil dat de aanroep in de uitvoeringsvolgorde van Unity pas na alle andere `FixedUpdate()`-gebeurtenissen komt. |
| `OnPostUpdate()` | Werkt als `Update()`, met als verschil dat de aanroep in de uitvoeringsvolgorde van Unity pas na alle andere `Update()`-gebeurtenissen komt. |
| `OnPostLateUpdate()` | Werkt als `LateUpdate()`, met als verschil dat de aanroep in de uitvoeringsvolgorde van Unity pas na alle andere `LateUpdate()`-gebeurtenissen komt. |

### Botsingsgebeurtenissen [#collision-events]

| Gebeurtenis | Beschrijving |
|---------------------------------|------------------------------------------------------------------------------------------------------------|
| `OnCollisionEnter(collision)` | Zodra de collider of Rigidbody voor het eerst een andere collider of Rigidbody raakt. |
| `OnCollisionStay(collision)` | Eenmaal per frame voor elke collider of Rigidbody die contact houdt met een andere collider of Rigidbody. |
| `OnCollisionExit(collision)` | Zodra het contact tussen deze collider of Rigidbody en de andere collider of Rigidbody ophoudt. |
| `OnCollisionEnter2D(collision)` | Zodra een andere collider de collider van dit object raakt (alleen 2D-fysica). |
| `OnCollisionStay2D(collision)` | In elk frame waarin de collider van een ander object de collider van dit object raakt (alleen 2D-fysica). |
| `OnCollisionExit2D(collision)` | Zodra de collider van een ander object het contact met de collider van dit object verliest (alleen 2D-fysica). |
| `OnControllerColliderHit(hit)` | Als een `CharacterController` op dit object tijdens een beweging tegen een collider botst. |

### Triggergebeurtenissen [#trigger-events]

| Gebeurtenis | Beschrijving |
|-------------------------------|----------------------------------------------------------------------------------------------------------------|
| `OnTriggerEnter(other)` | Bij een botsing tussen een GameObject en een ander GameObject. |
| `OnTriggerStay(other)` | Eenmaal per simulatiestap voor elke andere collider die contact heeft met de trigger. |
| `OnTriggerExit(other)` | Zodra de andere collider het contact met de trigger verliest. |
| `OnTriggerEnter2D(collision)` | Zodra een ander object het gebied van een triggercollider op dit object binnenkomt (alleen 2D-fysica). |
| `OnTriggerStay2D(collision)` | In elk frame waarin een ander object zich in het gebied van een triggercollider op dit object bevindt (alleen 2D-fysica). |
| `OnTriggerExit2D(collision)` | Zodra een ander object het gebied van een triggercollider op dit object verlaat (alleen 2D-fysica). |

### Muisgebeurtenissen [#mouse-events]

| Gebeurtenis | Beschrijving |
|-----------------------|--------------------------------------------------------------------------------|
| `OnMouseDown()` | Bij het indrukken van de muisknop terwijl de aanwijzer zich boven de collider bevindt. |
| `OnMouseDrag()` | Wanneer de speler op een collider klikt en de muisknop ingedrukt houdt. |
| `OnMouseEnter()` | Zodra de aanwijzer boven de collider komt. |
| `OnMouseExit()` | Zodra de aanwijzer zich buiten de collider bevindt. |
| `OnMouseOver()` | In elk frame waarin de aanwijzer zich boven de collider bevindt. |
| `OnMouseUp()` | Bij het loslaten van de muisknop. |
| `OnMouseUpAsButton()` | Bij het loslaten van de muisknop boven dezelfde collider als bij het indrukken. |

### Gebeurtenissen van de toepassing [#application-events]

| Gebeurtenis | Beschrijving |
|-----------------------------|-----------------------------------------------------------------------------|
| `OnApplicationQuit()` | Vóór het afsluiten van de toepassing. |
| `OnApplicationPause(pause)` | Als de toepassing pauzeert bij verlies van focus of verdergaat zodra die de focus terugkrijgt. |
| `OnApplicationFocus(focus)` | Als het spel de focus krijgt of verliest. |

### Animator-gebeurtenissen [#animator-events]

| Gebeurtenis | Beschrijving |
|----------------------------|----------------------------------------------------------|
| `OnAnimatorMove()` | Wanneer een `Animator` een beweging uitvoert. |
| `OnAnimatorIK(layerIndex)` | Bij de voorbereiding van IK (inverse kinematica) voor de animatie. |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | Wanneer de Animator overgaat naar een toestand met een `StateMachineCallbackSender` van de CCK die naar dit script verwijst. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | Zodra de Animator die toestand verlaat. |

`StateMachineCallbackSender` zoekt het ontvangende script via een relatief pad met de Animator als vertrekpunt. Voor avatars van andere spelers en props die een andere speler heeft gespawnd, geeft deze de callback alleen door als `localOnly` uitstaat.

### Gebeurtenissen van deeltjessystemen [#particle-events]

| Gebeurtenis | Beschrijving |
|----------------------------------|-------------------------------------------------------------------------------------------|
| `OnParticleCollision(other)` | Bij een botsing tussen een deeltje en een collider. |
| `OnParticleSystemStopped()` | Zodra alle deeltjes in het systeem verdwenen zijn en er geen nieuwe meer ontstaan. |
| `OnParticleTrigger()` | Zodra een of meer deeltjes in een Particle System aan de voorwaarden van de module Triggers voldoen. |
| `OnParticleUpdateJobScheduled()` | Nadat Unity de ingebouwde updatetaak van een Particle System heeft ingepland. |

### Transform-gebeurtenissen [#transform-events]

| Gebeurtenis | Beschrijving |
|------------------------------------|-------------------------------------------------------------------|
| `OnTransformParentChanged()` | Bij een wijziging in een direct of indirect bovenliggend object van de Transform. |
| `OnTransformChildrenChanged()` | Bij een wijziging in de lijst met onderliggende objecten van de Transform. |
| `OnBeforeTransformParentChanged()` | Vóór een wijziging van het bovenliggende object van de Transform. |

### Rendergebeurtenissen [#rendering-events]

| Gebeurtenis | Beschrijving |
|--------------------------------------|------------------------------------------------------------------------------------------|
| `OnBecameVisible()` | Zodra de renderer voor een camera zichtbaar wordt. |
| `OnBecameInvisible()` | Zodra de renderer voor geen enkele camera meer in beeld is. |
| `OnWillRenderObject()` | Voor elke camera waarvoor het object zichtbaar is, mits het geen UI-element is. |
| `OnRenderObject()` | Na het renderen van de scène door de camera. |
| `OnPreCull()` | Voordat een camera bepaalt welke objecten in de scène buiten beeld vallen. |
| `OnPreRender()` | Voordat een camera begint met het renderen van de scène. |
| `OnPostRender()` | Zodra een camera het renderen van de scène heeft voltooid. |
| `OnRenderImage(source, destination)` | Nadat een camera klaar is met renderen. Deze callback maakt het mogelijk het uiteindelijke camerabeeld aan te passen. |
| `OnDrawRuntimeGizmos()` | Tijdens het tekenen van runtimegizmo's door het spel. De tekenmethoden van [DebugAPI](./debug-api) werken alleen binnen deze callback. |

### Canvas-gebeurtenissen [#canvas-events]

| Gebeurtenis | Beschrijving |
|-------------------------------------|---------------------------------------------------------|
| `OnCanvasGroupChanged()` | Bij een wijziging in de CanvasGroup. |
| `OnRectTransformRemoved()` | Bij het verwijderen van de RectTransform. |
| `OnRectTransformDimensionsChange()` | Bij een wijziging van de afmetingen van de RectTransform. |

### Gebeurtenissen bij gewrichtsbreuk [#joint-events]

| Gebeurtenis | Beschrijving |
|----------------------------|------------------------------------------------------------------|
| `OnJointBreak(breakForce)` | Als een gewricht op hetzelfde GameObject breekt. |
| `OnJointBreak2D(joint)` | Als een `Joint2D` op hetzelfde GameObject breekt. |