---
title: "Händelser"
description: "Återanrop i Lua för Unitys MonoBehaviour-händelser och ChilloutVR:s spelhändelser som vidarebefordras till skriptet."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "e488b9d20509"
---

Om ett Lua-skript definierar en global funktion med händelsens namn anropar spelet funktionen när händelsen inträffar. Spelhändelser gäller spelare, avatarer, anslutningen till instansen, props och byten av VR-läge, medan Unity-händelser vidarebefordras av komponenten `CVRLuaClientBehaviour` bara när den är både aktiv och aktiverad.

Händelsefunktionerna måste vara globala, och andra skript saknar åtkomst till dem via `CallGlobalFunction`.

## Spelhändelser [#game]

### Spelarhändelser [#player-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` <br>(Argument: [Player](player-api#player)) | Anropas när en annan spelare ansluter till instansen. |
| `OnPlayerLeft(remotePlayer)` <br>(Argument: [Player](player-api#player)) | Anropas när en annan spelare lämnar instansen. |

### Avatarhändelser [#avatar-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` <br>(Argument: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Anropas när den lokala spelarens avatar läses in. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` <br>(Argument: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Anropas när spelet tar bort avataren från den lokala spelaren. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` <br>(Argument: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Anropas när en annan spelares avatar läses in. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` <br>(Argument: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Anropas när spelet tar bort avataren från en annan spelare. |

:::note[Kommer i public-nightly]
Sedan build 27128313 (2026-12-03) förblir en annan spelares avatar inaktiv medan spelet väntar på spelarens första pose och avatarinställningar, och `OnRemotePlayerAvatarLoaded` utlöses först när väntan är över. Om en fullständig uppsättning synkroniserade parametrar kommer in under väntan jämför spelet den med avatarens synklayout innan händelsen utlöses. Parametrarna tillämpas bara om de stämmer med layouten, så händelsen i sig bekräftar inte att de har synkroniserats.
:::

### Instanshändelser [#instances-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnInstanceConnected()` | Anropas när klienten ansluter till en onlineinstans. |
| `OnInstanceDisconnected()` | Anropas när klienten kopplar från en onlineinstans. |
| `OnInstanceConnectionLost()` | Anropas när klienten förlorar anslutningen till en onlineinstans. |
| `OnInstanceConnectionRecovered()` | Anropas när anslutningen till instansen återställs. |

### Prophändelser [#spawnable-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)` <br>(Argument: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Anropas när en prop spawnas. |
| `OnSpawnableDestroyed(spawnable, spawner)` <br>(Argument: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Anropas när en prop tas bort. |

### Händelser vid byte av VR-läge [#vr-mode-switch-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | Anropas i bildrutan före initialiseringen av XR-laddarna, då bytet fortfarande kan misslyckas. |
| `OnPostVRModeSwitch(switchingToXR: bool)` | Anropas i bildrutan efter att XR-laddarna har initialiserats och visar att bytet lyckades. |
| `OnFailedVRModeSwitch(switchingToXR: bool)` | Anropas i bildrutan efter ett misslyckat byte. |

## Unity-händelser [#unity]

De flesta av Unitys MonoBehaviour-händelser skickas vidare till Lua-skriptet, som kan hantera dem genom att definiera funktioner med namnen nedan.

### Allmänna händelser [#general-events]

| Händelse | Beskrivning |
| --- | --- |
| `Awake()` | Anropas när spelet läser in en aktiverad skriptinstans. |
| `Start()` | Anropas i den bildruta då skriptet aktiveras, innan någon `Update`-metod anropas för första gången. |
| `Update()` | Anropas i varje bildruta så länge skriptet är aktiverat. |
| `FixedUpdate()` | Anropas när fysiken beräknas. |
| `LateUpdate()` | Anropas i varje bildruta så länge skriptet är aktiverat. |
| `OnEnable()` | Anropas när objektet blir både aktivt och aktiverat. |
| `OnDisable()` | Anropas när skriptet inaktiveras. |
| `OnDestroy()` | Anropas när skriptinstansen förstörs. |

:::note
ChilloutVR ställer in `UnityEngine.Time.fixedDeltaTime` utifrån en målfrekvens, som i OpenXR är headsetets uppdateringsfrekvens och i övriga fall den eftersträvade bildfrekvensen. Spelet begränsar målfrekvensen till mellan 30 och 144 Hz, så hur ofta fysiken uppdateras beror på spelarens konfiguration.
:::

### Händelser med särskild körordning [#special-execution-order-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnPostFixedUpdate()` | Motsvarar `FixedUpdate()` och kommer efter alla andra `FixedUpdate()`-händelser i Unitys körordning. |
| `OnPostUpdate()` | Motsvarar `Update()` och kommer efter alla andra `Update()`-händelser i Unitys körordning. |
| `OnPostLateUpdate()` | Motsvarar `LateUpdate()` och kommer efter alla andra `LateUpdate()`-händelser i Unitys körordning. |

### Kollisionshändelser [#collision-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnCollisionEnter(collision)` | Anropas när objektets collider eller Rigidbody-komponent får kontakt med en annan collider eller Rigidbody-komponent. |
| `OnCollisionStay(collision)` | Anropas en gång per bildruta för varje collider eller Rigidbody-komponent som vidrör en annan collider eller Rigidbody-komponent. |
| `OnCollisionExit(collision)` | Anropas när kontakten bryts mellan objektets collider eller Rigidbody-komponent och en annan collider eller Rigidbody-komponent. |
| `OnCollisionEnter2D(collision)` | Anropas när en annan collider kommer i kontakt med objektets collider (bara i 2D-fysiken). |
| `OnCollisionStay2D(collision)` | Anropas i varje bildruta som objektets collider är i kontakt med en collider på ett annat objekt (bara i 2D-fysiken). |
| `OnCollisionExit2D(collision)` | Anropas när kontakten mellan objektets collider och en collider på ett annat objekt upphör (bara i 2D-fysiken). |
| `OnControllerColliderHit(hit)` | Anropas när objektets `CharacterController` träffar en collider under rörelse. |

### Utlösarhändelser [#trigger-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnTriggerEnter(other)` | Anropas när två GameObject kolliderar. |
| `OnTriggerStay(other)` | Anropas en gång per fysiksteg för varje annan collider som är i kontakt med utlösaren. |
| `OnTriggerExit(other)` | Anropas när kontakten mellan utlösaren och den andra collidern upphör. |
| `OnTriggerEnter2D(collision)` | Anropas när ett annat objekt kommer in i en collider som fungerar som utlösare på det här objektet (bara i 2D-fysiken). |
| `OnTriggerStay2D(collision)` | Anropas i varje bildruta som ett annat objekt befinner sig i en av objektets colliders som fungerar som utlösare (bara i 2D-fysiken). |
| `OnTriggerExit2D(collision)` | Anropas när ett annat objekt lämnar en collider som fungerar som utlösare på det här objektet (bara i 2D-fysiken). |

### Mushändelser [#mouse-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnMouseDown()` | Anropas när musknappen trycks ned med pekaren över collidern. |
| `OnMouseDrag()` | Anropas medan musknappen hålls ned efter ett klick på en collider. |
| `OnMouseEnter()` | Anropas när pekaren hamnar över collidern. |
| `OnMouseExit()` | Anropas när pekaren lämnar collidern. |
| `OnMouseOver()` | Anropas i varje bildruta som pekaren befinner sig över collidern. |
| `OnMouseUp()` | Anropas när musknappen släpps. |
| `OnMouseUpAsButton()` | Anropas när musknappen släpps, om pekaren är över samma collider som när knappen trycktes ned. |

### Programhändelser [#application-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnApplicationQuit()` | Anropas innan programmet stängs. |
| `OnApplicationPause(pause)` | Anropas när programmet tappar fokus och därför pausas, eller när det återfår fokus och fortsätter. |
| `OnApplicationFocus(focus)` | Anropas när spelklienten får eller förlorar fokus. |

### Animator-händelser [#animator-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnAnimatorMove()` | Anropas när en `Animator` bearbetar rörelse. |
| `OnAnimatorIK(layerIndex)` | Anropas när animationens inversa kinematik (IK) ställs in. |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | Anropas när Animator-komponenten går in i ett tillstånd där CCK-beteendet `StateMachineCallbackSender` pekar på det här skriptet. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | Anropas när Animator-komponenten lämnar samma tillstånd. |

`StateMachineCallbackSender` hittar mottagarskriptet med hjälp av en sökväg som utgår från Animator-komponenten. För andra spelares avatarer och props som någon annan har spawnat skickar sändaren återanropet vidare bara om `localOnly` är avstängt.

### Partikelhändelser [#particle-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnParticleCollision(other)` | Anropas när en partikel träffar en collider. |
| `OnParticleSystemStopped()` | Anropas när alla partiklar i systemet har försvunnit och systemet inte längre skapar några nya. |
| `OnParticleTrigger()` | Anropas när någon av partiklarna i en Particle System-komponent uppfyller villkoren i modulen Triggers. |
| `OnParticleUpdateJobScheduled()` | Anropas när en Particle System-komponents inbyggda uppdateringsjobb har schemalagts. |

### Transform-händelser [#transform-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnTransformParentChanged()` | Anropas när Transform-komponenten får ett nytt direkt eller indirekt föräldraobjekt. |
| `OnTransformChildrenChanged()` | Anropas när listan över Transform-komponentens barnobjekt ändras. |
| `OnBeforeTransformParentChanged()` | Anropas innan Transform-komponentens föräldraobjekt ändras. |

### Renderingshändelser [#rendering-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnBecameVisible()` | Anropas när renderaren blir synlig i minst en kamera. |
| `OnBecameInvisible()` | Anropas när renderaren inte längre syns i någon kamera. |
| `OnWillRenderObject()` | Anropas för varje kamera som ser objektet, med undantag för gränssnittselement. |
| `OnRenderObject()` | Anropas när kameran har renderat scenen. |
| `OnPreCull()` | Anropas innan kameran avgör vilka scenobjekt som ska gallras bort. |
| `OnPreRender()` | Anropas innan kameran börjar rendera scenen. |
| `OnPostRender()` | Anropas när kameran är klar med renderingen av scenen. |
| `OnRenderImage(source, destination)` | Anropas när kameran är klar med renderingen och ger skriptet möjlighet att ändra den slutliga bilden från Camera-komponenten. |
| `OnDrawRuntimeGizmos()` | Anropas när spelet ritar gizmos vid körtid. Ritanrop via [DebugAPI](./debug-api) fungerar bara under den här händelsen. |

### Canvas-händelser [#canvas-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnCanvasGroupChanged()` | Anropas när komponenten CanvasGroup ändras. |
| `OnRectTransformRemoved()` | Anropas när komponenten RectTransform tas bort. |
| `OnRectTransformDimensionsChange()` | Anropas när RectTransform-komponentens mått ändras. |

### Ledhändelser [#joint-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnJointBreak(breakForce)` | Anropas när en led på samma spelobjekt brister. |
| `OnJointBreak2D(joint)` | Anropas när en `Joint2D`-led på samma spelobjekt brister. |
