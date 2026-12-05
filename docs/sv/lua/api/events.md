---
title: "Händelser"
description: "Återanrop i Lua för händelser som vidarebefordras från Unitys MonoBehaviour och från spelet."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "e488b9d20509"
---

Definiera en global funktion med samma namn som händelsen du vill hantera. Spelet anropar funktionen när händelsen inträffar. Händelserna är indelade i två grupper. Spelhändelser gäller spelare, avatarer, anslutningen till instansen, props och byten av VR-läge. Unity-händelser vidarebefordras från komponenten `CVRLuaClientBehaviour` och utlöses bara när den är aktiv och aktiverad.

Händelsefunktionerna måste vara globala. Andra skript kan inte anropa dem via `CallGlobalFunction`.

## Spel

### Spelarhändelser [#player-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` <br>(Argument: [Player](player-api#player)) | Anropas när en fjärrspelare ansluter till instansen. |
| `OnPlayerLeft(remotePlayer)` <br>(Argument: [Player](player-api#player)) | Anropas när en fjärrspelare lämnar instansen. |

### Avatarhändelser [#avatar-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` <br>(Argument: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Anropas när den lokala spelarens avatar laddas in. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` <br>(Argument: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Anropas när den lokala spelarens avatar tas bort. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` <br>(Argument: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Anropas när en fjärrspelares avatar laddas in. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` <br>(Argument: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Anropas när en fjärrspelares avatar tas bort. |

:::note[Coming in public-nightly]
Sedan bygge 27128313 (2026-12-03) förblir en fjärrspelares avatar inaktiv medan spelet väntar på spelarens första pose och avatarinställningar. `OnRemotePlayerAvatarLoaded` utlöses först när väntan är över. Om en fullständig uppsättning synkroniserade parametrar kom in under väntan kontrollerar spelet dem mot avatarens synklayout innan händelsen utlöses. Spelet tillämpar dem bara om de stämmer med synklayouten. Händelsen i sig ger alltså inget besked om att parametrarna har synkroniserats.
:::

### Instanshändelser [#instances-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnInstanceConnected()` | Anropas när du ansluter till en onlineinstans. |
| `OnInstanceDisconnected()` | Anropas när du kopplar från en onlineinstans. |
| `OnInstanceConnectionLost()` | Anropas när du tappar anslutningen till en onlineinstans. |
| `OnInstanceConnectionRecovered()` | Anropas när anslutningen till instansen återupprättas. |

### Spawnable-händelser [#spawnable-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)` <br>(Argument: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Anropas när en spawnable spawnas. |
| `OnSpawnableDestroyed(spawnable, spawner)` <br>(Argument: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Anropas när en spawnable tas bort. |

### Händelser vid byte av VR-läge [#vr-mode-switch-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | Anropas i bildrutan innan XR-laddarna initialiseras. Bytet kan fortfarande misslyckas. |
| `OnPostVRModeSwitch(switchingToXR: bool)` | Anropas i bildrutan efter att XR-laddarna har initialiserats, när bytet har lyckats. |
| `OnFailedVRModeSwitch(switchingToXR: bool)` | Anropas i bildrutan efter att bytet misslyckades. |

## Unity

De flesta av Unitys MonoBehaviour-händelser vidarebefordras till ditt Lua-skript. Hantera dem genom att definiera funktioner med namnen nedan.

### Allmänna händelser

| Händelse | Beskrivning |
| --- | --- |
| `Awake()` | Anropas när en aktiverad skriptinstans läses in. |
| `Start()` | Anropas i bildrutan då skriptet aktiveras, före de första anropen till `Update`. |
| `Update()` | Anropas varje bildruta om skriptet är aktiverat. |
| `FixedUpdate()` | Anropas för fysikberäkningar. |
| `LateUpdate()` | Anropas varje bildruta om skriptet är aktiverat. |
| `OnEnable()` | Anropas när objektet är både aktivt och aktiverat. |
| `OnDisable()` | Anropas när skriptet inaktiveras. |
| `OnDestroy()` | Anropas när skriptet förstörs. |

:::note
ChilloutVR sätter `UnityEngine.Time.fixedDeltaTime` utifrån målfrekvensen, som är headsetets uppdateringsfrekvens i OpenXR och önskad bildfrekvens i övriga fall. Frekvensen begränsas till intervallet 30 Hz till 144 Hz. Hur ofta fysiken uppdateras beror därför på spelarens konfiguration.
:::

### Händelser med särskild körordning [#special-execution-order-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnPostFixedUpdate()` | Fungerar som `FixedUpdate()` och körs efter alla andra `FixedUpdate()`-händelser i Unitys körordning. |
| `OnPostUpdate()` | Fungerar som `Update()` och körs efter alla andra `Update()`-händelser i Unitys körordning. |
| `OnPostLateUpdate()` | Fungerar som `LateUpdate()` och körs efter alla andra `LateUpdate()`-händelser i Unitys körordning. |

### Kollisionshändelser

| Händelse | Beskrivning |
| --- | --- |
| `OnCollisionEnter(collision)` | Anropas när den här collidern eller Rigidbody-komponenten får kontakt med en annan collider eller Rigidbody-komponent. |
| `OnCollisionStay(collision)` | Anropas en gång per bildruta för varje collider eller Rigidbody-komponent som är i kontakt med en annan collider eller Rigidbody-komponent. |
| `OnCollisionExit(collision)` | Anropas när den här collidern eller Rigidbody-komponenten tappar kontakten med en annan collider eller Rigidbody-komponent. |
| `OnCollisionEnter2D(collision)` | Anropas när en inkommande collider får kontakt med objektets collider (enbart 2D-fysik). |
| `OnCollisionStay2D(collision)` | Anropas varje bildruta då en collider på ett annat objekt vidrör det här objektets collider (enbart 2D-fysik). |
| `OnCollisionExit2D(collision)` | Anropas när en collider på ett annat objekt slutar vidröra det här objektets collider (enbart 2D-fysik). |
| `OnControllerColliderHit(hit)` | Anropas när en `CharacterController` på objektet träffar en collider medan den rör sig. |

### Utlösarhändelser

| Händelse | Beskrivning |
| --- | --- |
| `OnTriggerEnter(other)` | Anropas när ett GameObject kolliderar med ett annat GameObject. |
| `OnTriggerStay(other)` | Anropas en gång per fysiksteg för varje collider som vidrör utlösaren. |
| `OnTriggerExit(other)` | Anropas när den andra collidern slutar vidröra utlösaren. |
| `OnTriggerEnter2D(collision)` | Anropas när ett annat objekt kommer in i en collider som sitter på det här objektet och fungerar som utlösare (enbart 2D-fysik). |
| `OnTriggerStay2D(collision)` | Anropas varje bildruta då ett annat objekt befinner sig inuti en collider som sitter på det här objektet och fungerar som utlösare (enbart 2D-fysik). |
| `OnTriggerExit2D(collision)` | Anropas när ett annat objekt lämnar en collider som sitter på det här objektet och fungerar som utlösare (enbart 2D-fysik). |

### Mushändelser

| Händelse | Beskrivning |
| --- | --- |
| `OnMouseDown()` | Anropas när du trycker på musknappen medan pekaren är över en Collider. |
| `OnMouseDrag()` | Anropas när du har klickat på en Collider och fortfarande håller ned musknappen. |
| `OnMouseEnter()` | Anropas när pekaren kommer in över en Collider. |
| `OnMouseExit()` | Anropas när pekaren lämnar en Collider. |
| `OnMouseOver()` | Anropas varje bildruta då pekaren är över en Collider. |
| `OnMouseUp()` | Anropas när du släpper musknappen. |
| `OnMouseUpAsButton()` | Anropas när du släpper musknappen över samma Collider som du tryckte ned den över. |

### Programhändelser

| Händelse | Beskrivning |
| --- | --- |
| `OnApplicationQuit()` | Anropas innan programmet avslutas. |
| `OnApplicationPause(pause)` | Anropas när programmet pausas för att det tappar fokus eller återupptas när det får tillbaka fokus. |
| `OnApplicationFocus(focus)` | Anropas när spelklienten får eller tappar fokus. |

### Animator-händelser

| Händelse | Beskrivning |
| --- | --- |
| `OnAnimatorMove()` | Anropas när en `Animator` hanterar rörelse. |
| `OnAnimatorIK(layerIndex)` | Anropas för att ställa in animationens IK (invers kinematik). |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | Anropas när en Animator går in i ett tillstånd med CCK-beteendet `StateMachineCallbackSender` och sändaren pekar på det här skriptet. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | Anropas när Animator lämnar det tillståndet. |

`StateMachineCallbackSender` hittar det mottagande skriptet via en sökväg relativt Animator-komponenten. På fjärrspelares avatarer och på props som någon annan har spawnat vidarebefordras återanropet bara om inställningen `localOnly` är avstängd.

### Partikelhändelser

| Händelse | Beskrivning |
| --- | --- |
| `OnParticleCollision(other)` | Anropas när en partikel träffar en Collider. |
| `OnParticleSystemStopped()` | Anropas när alla partiklar i systemet har försvunnit och inga nya kommer att skapas. |
| `OnParticleTrigger()` | Anropas när partiklar i ett Particle System uppfyller villkoren i modulen Triggers. |
| `OnParticleUpdateJobScheduled()` | Anropas när det inbyggda uppdateringsjobbet för ett Particle System har schemalagts. |

### Transform-händelser

| Händelse | Beskrivning |
| --- | --- |
| `OnTransformParentChanged()` | Anropas när en direkt eller indirekt förälder till transformkomponenten ändras. |
| `OnTransformChildrenChanged()` | Anropas när listan över transformkomponentens barn ändras. |
| `OnBeforeTransformParentChanged()` | Anropas innan transformkomponentens förälder ändras. |

### Renderingshändelser

| Händelse | Beskrivning |
| --- | --- |
| `OnBecameVisible()` | Anropas när renderaren blir synlig för någon kamera. |
| `OnBecameInvisible()` | Anropas när renderaren inte längre är synlig för någon kamera. |
| `OnWillRenderObject()` | Anropas för varje kamera som ser objektet, om objektet inte är ett gränssnittselement. |
| `OnRenderObject()` | Anropas efter att kameran har renderat scenen. |
| `OnPreCull()` | Anropas innan en kamera gallrar bort objekt i scenen. |
| `OnPreRender()` | Anropas innan en kamera renderar scenen. |
| `OnPostRender()` | Anropas efter att en kamera har renderat klart scenen. |
| `OnRenderImage(source, destination)` | Anropas när en kamera har renderat klart. Här kan du ändra den slutliga bilden från Camera-komponenten. |
| `OnDrawRuntimeGizmos()` | Anropas när spelet ritar gizmos vid körtid. Ritanrop i [DebugAPI](./debug-api) fungerar bara här. |

### Canvas-händelser

| Händelse | Beskrivning |
| --- | --- |
| `OnCanvasGroupChanged()` | Anropas när CanvasGroup ändras. |
| `OnRectTransformRemoved()` | Anropas när RectTransform tas bort. |
| `OnRectTransformDimensionsChange()` | Anropas när måtten på RectTransform ändras. |

### Ledhändelser

| Händelse | Beskrivning |
| --- | --- |
| `OnJointBreak(breakForce)` | Anropas när en led som sitter på samma spelobjekt går sönder. |
| `OnJointBreak2D(joint)` | Anropas när en `Joint2D` som sitter på samma spelobjekt går sönder. |
