---
title: "Gebeurtenissen"
description: "Lua-callbacks voor gebeurtenissen van Unity MonoBehaviour en gebeurtenissen uit ChilloutVR."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "e488b9d20509"
---

Wil je op een gebeurtenis reageren, definieer dan een globale functie met dezelfde naam. Het spel roept die functie aan zodra de gebeurtenis plaatsvindt. Er zijn twee groepen. Gebeurtenissen in het spel gaan over spelers, avatars, de verbinding met de instantie, props en het wisselen van VR-modus. De component `CVRLuaClientBehaviour` geeft Unity-gebeurtenissen alleen door zolang de component actief en ingeschakeld is.

Gebeurtenisfuncties moeten globaal zijn. Een ander script kan ze niet via `CallGlobalFunction` aanroepen.

## Spel

### Spelersgebeurtenissen

| Gebeurtenis | Beschrijving |
|---------------------------------------------------------------------------|--------------------------------------------------|
| `OnPlayerJoined(remotePlayer)` <br>(Argumenten: [Player](player-api#player)) | Wanneer een andere speler de instantie binnenkomt. |
| `OnPlayerLeft(remotePlayer)`  <br>(Argumenten: [Player](player-api#player)) | Wanneer een andere speler de instantie verlaat. |

### Avatargebeurtenissen

| Gebeurtenis | Beschrijving |
|-------------------------------------------------------------------------------------------------------------------------------|----------------------------------------------|
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` <br>(Argumenten: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Wanneer de avatar van de lokale speler wordt geladen. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` <br>(Argumenten: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Wanneer de avatar van de lokale speler wordt gewist. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` <br>(Argumenten: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Wanneer de avatar van een andere speler wordt geladen. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` <br>(Argumenten: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Wanneer de avatar van een andere speler wordt gewist. |

:::note[Coming in public-nightly]
Sinds build 27128313 (2026-12-03) blijft de avatar van een andere speler inactief als het spel nog wacht op de eerste pose en de avatarinstellingen van de speler die de avatar draagt. Pas daarna roept het spel `OnRemotePlayerAvatarLoaded` aan. Als tijdens het wachten een volledige set gesynchroniseerde parameters is binnengekomen, vergelijkt het spel die vóór de aanroep met de parameterindeling van de avatar. Het past de set alleen toe als die overeenkomt. Uit deze gebeurtenis kun je dus niet afleiden of de parameters zijn gesynchroniseerd.
:::

### Instantiegebeurtenissen

| Gebeurtenis | Beschrijving |
|-----------------------------------|-------------------------------------------------------|
| `OnInstanceConnected()` | Wanneer je verbinding maakt met een online instantie. |
| `OnInstanceDisconnected()` | Wanneer je de verbinding met een online instantie verbreekt. |
| `OnInstanceConnectionLost()` | Wanneer de verbinding met een online instantie wegvalt. |
| `OnInstanceConnectionRecovered()` | Wanneer de verbinding met de instantie is hersteld. |

### Gebeurtenissen voor spawnables

| Gebeurtenis | Beschrijving |
|--------------------------------------------------------------------------------------------------------------------------------|-------------------------------------|
| `OnSpawnableCreated(spawnable, spawner)` <br>(Argumenten: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Wanneer een spawnable wordt gespawnd. |
| `OnSpawnableDestroyed(spawnable, spawner)` <br>(Argumenten: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Wanneer een spawnable wordt verwijderd. |

### Gebeurtenissen bij het wisselen van VR-modus

| Gebeurtenis | Beschrijving |
|---------------------------------------------|---------------------------------------------------------------------------------------|
| `OnPreVRModeSwitch(switchingToXR : bool)` | In het frame vóór de initialisatie van de XR-loaders. Het wisselen kan nog mislukken. |
| `OnPostVRModeSwitch(switchingToXR: bool)` | In het frame na de initialisatie van de XR-loaders. Het wisselen is dan gelukt. |
| `OnFailedVRModeSwitch(switchingToXR: bool)` | In het frame nadat het wisselen is mislukt. |

## Unity

Unity geeft de meeste MonoBehaviour-gebeurtenissen door aan je Lua-script. Definieer functies met de onderstaande namen om erop te reageren.

### Algemene gebeurtenissen

| Gebeurtenis | Beschrijving |
|-----------------|-----------------------------------------------------------------------------------------------------|
| `Awake()` | Wanneer Unity een ingeschakelde scriptinstantie laadt. |
| `Start()` | In het frame waarin het script wordt ingeschakeld, vóór de eerste aanroep van de `Update`-methoden. |
| `Update()` | Elk frame zolang het script is ingeschakeld. |
| `FixedUpdate()` | Voor fysicaberekeningen. |
| `LateUpdate()` | Elk frame zolang het script is ingeschakeld. |
| `OnEnable()` | Wanneer het object wordt ingeschakeld en actief wordt. |
| `OnDisable()` | Wanneer het script wordt uitgeschakeld. |
| `OnDestroy()` | Wanneer het script wordt vernietigd. |

:::note
ChilloutVR bepaalt `UnityEngine.Time.fixedDeltaTime` op basis van de gewenste verversingsfrequentie. In OpenXR gebruikt het spel de verversingsfrequentie van de headset. Anders gebruikt het de gewenste framerate. Het spel begrenst de frequentie tot 30 à 144 Hz, dus het aantal simulatiestappen per seconde hangt af van de instellingen en apparatuur van de speler.
:::

### Gebeurtenissen met een afwijkende uitvoervolgorde

| Gebeurtenis | Beschrijving |
|-----------------------|------------------------------------------------------------------------------------------------------------------|
| `OnPostFixedUpdate()` | Werkt als `FixedUpdate()`, maar komt in de uitvoervolgorde na alle andere `FixedUpdate()`-gebeurtenissen van Unity. |
| `OnPostUpdate()` | Werkt als `Update()`, maar komt in de uitvoervolgorde na alle andere `Update()`-gebeurtenissen van Unity. |
| `OnPostLateUpdate()` | Werkt als `LateUpdate()`, maar komt in de uitvoervolgorde na alle andere `LateUpdate()`-gebeurtenissen van Unity. |

### Botsingsgebeurtenissen

| Gebeurtenis | Beschrijving |
|---------------------------------|------------------------------------------------------------------------------------------------------------|
| `OnCollisionEnter(collision)` | Wanneer deze Collider of Rigidbody contact maakt met een andere Rigidbody of Collider. |
| `OnCollisionStay(collision)` | Eén keer per frame voor elke Collider of Rigidbody die een andere Collider of Rigidbody raakt. |
| `OnCollisionExit(collision)` | Wanneer deze Collider of Rigidbody geen contact meer maakt met een andere Rigidbody of Collider. |
| `OnCollisionEnter2D(collision)` | Wanneer een collider contact maakt met de collider van dit object (alleen 2D-fysica). |
| `OnCollisionStay2D(collision)` | Elk frame waarin een collider op een ander object de collider van dit object raakt (alleen 2D-fysica). |
| `OnCollisionExit2D(collision)` | Wanneer een collider op een ander object de collider van dit object niet meer raakt (alleen 2D-fysica). |
| `OnControllerColliderHit(hit)` | Wanneer een `CharacterController` op dit object tijdens het bewegen een collider raakt. |

### Triggergebeurtenissen

| Gebeurtenis | Beschrijving |
|-------------------------------|----------------------------------------------------------------------------------------------------------------|
| `OnTriggerEnter(other)` | Wanneer een GameObject met een ander GameObject botst. |
| `OnTriggerStay(other)` | Eén keer per simulatiestap voor elke andere collider die de trigger raakt. |
| `OnTriggerExit(other)` | Wanneer de andere collider de trigger niet meer raakt. |
| `OnTriggerEnter2D(collision)` | Wanneer een ander object een triggercollider van dit object binnengaat (alleen 2D-fysica). |
| `OnTriggerStay2D(collision)` | Elk frame waarin een ander object zich binnen een triggercollider van dit object bevindt (alleen 2D-fysica). |
| `OnTriggerExit2D(collision)` | Wanneer een ander object een triggercollider van dit object verlaat (alleen 2D-fysica). |

### Muisgebeurtenissen

| Gebeurtenis | Beschrijving |
|-----------------------|--------------------------------------------------------------------------------|
| `OnMouseDown()` | Wanneer je de muisknop indrukt terwijl de aanwijzer op de Collider staat. |
| `OnMouseDrag()` | Wanneer je op een Collider klikt en de muisknop ingedrukt houdt. |
| `OnMouseEnter()` | Wanneer de aanwijzer op de Collider komt. |
| `OnMouseExit()` | Wanneer de aanwijzer de Collider verlaat. |
| `OnMouseOver()` | Elk frame waarin de aanwijzer op de Collider staat. |
| `OnMouseUp()` | Wanneer je de muisknop loslaat. |
| `OnMouseUpAsButton()` | Wanneer je de muisknop loslaat op dezelfde Collider waarop je de knop indrukte. |

### Toepassingsgebeurtenissen

| Gebeurtenis | Beschrijving |
|-----------------------------|-----------------------------------------------------------------------------|
| `OnApplicationQuit()` | Voordat de toepassing wordt afgesloten. |
| `OnApplicationPause(pause)` | Wanneer de toepassing pauzeert doordat die de focus verliest, of doorgaat doordat die de focus terugkrijgt. |
| `OnApplicationFocus(focus)` | Wanneer de speler de focus krijgt of verliest. |

### Animator-gebeurtenissen

| Gebeurtenis | Beschrijving |
|----------------------------|----------------------------------------------------------|
| `OnAnimatorMove()` | Wanneer een `Animator` een beweging verwerkt. |
| `OnAnimatorIK(layerIndex)` | Bij het instellen van IK (inverse kinematica) voor de animatie. |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | Wanneer de Animator een toestand binnengaat met een `StateMachineCallbackSender` van de CCK die naar dit script verwijst. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | Wanneer de Animator die toestand verlaat. |

`StateMachineCallbackSender` zoekt het ontvangende script via een pad ten opzichte van de Animator. Bij avatars van andere spelers en props die iemand anders heeft gespawnd, geeft de component de callback alleen door als `localOnly` uitstaat.

### Deeltjesgebeurtenissen

| Gebeurtenis | Beschrijving |
|----------------------------------|-------------------------------------------------------------------------------------------|
| `OnParticleCollision(other)` | Wanneer een deeltje een Collider raakt. |
| `OnParticleSystemStopped()` | Wanneer alle deeltjes in het systeem zijn verdwenen en er geen nieuwe meer bijkomen. |
| `OnParticleTrigger()` | Wanneer er deeltjes in een Particle System aan de voorwaarden van de module Triggers voldoen. |
| `OnParticleUpdateJobScheduled()` | Wanneer Unity de ingebouwde updatetaak van een Particle System heeft ingepland. |

### Transform-gebeurtenissen

| Gebeurtenis | Beschrijving |
|------------------------------------|-------------------------------------------------------------------|
| `OnTransformParentChanged()` | Wanneer een direct of indirect bovenliggend object van de Transform verandert. |
| `OnTransformChildrenChanged()` | Wanneer de lijst met onderliggende objecten van de Transform verandert. |
| `OnBeforeTransformParentChanged()` | Voordat het bovenliggende object van de Transform verandert. |

### Rendergebeurtenissen

| Gebeurtenis | Beschrijving |
|--------------------------------------|------------------------------------------------------------------------------------------|
| `OnBecameVisible()` | Wanneer de renderer zichtbaar wordt voor een camera. |
| `OnBecameInvisible()` | Wanneer de renderer voor geen enkele camera meer zichtbaar is. |
| `OnWillRenderObject()` | Voor elke camera die het object ziet, mits het geen UI-element is. |
| `OnRenderObject()` | Nadat de camera de scène heeft gerenderd. |
| `OnPreCull()` | Voordat de camera bepaalt welke objecten in de scène buiten beeld vallen. |
| `OnPreRender()` | Voordat de camera de scène rendert. |
| `OnPostRender()` | Nadat de camera klaar is met het renderen van de scène. |
| `OnRenderImage(source, destination)` | Nadat de camera klaar is met renderen. Hier kun je het uiteindelijke beeld van de Camera aanpassen. |
| `OnDrawRuntimeGizmos()` | Wanneer het spel runtimegizmo's tekent. De tekenmethoden van [DebugAPI](./debug-api) werken alleen hier. |

### Canvas-gebeurtenissen

| Gebeurtenis | Beschrijving |
|-------------------------------------|---------------------------------------------------------|
| `OnCanvasGroupChanged()` | Wanneer de CanvasGroup verandert. |
| `OnRectTransformRemoved()` | Wanneer de RectTransform wordt verwijderd. |
| `OnRectTransformDimensionsChange()` | Wanneer de afmetingen van de RectTransform veranderen. |

### Joint-gebeurtenissen

| Gebeurtenis | Beschrijving |
|----------------------------|------------------------------------------------------------------|
| `OnJointBreak(breakForce)` | Wanneer een verbinding op hetzelfde GameObject breekt. |
| `OnJointBreak2D(joint)` | Wanneer een `Joint2D` op hetzelfde GameObject breekt. |