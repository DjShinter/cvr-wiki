---
title: "Hendelser"
description: "Lua-tilbakekall som videresendes fra MonoBehaviour-hendelser i Unity og spillhendelser i CVR."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "e488b9d20509"
---

For å håndtere en hendelse definerer du en global funksjon med samme navn som hendelsen. Spillet kaller funksjonen for deg. Spillhendelser gjelder spillere, avatarer, tilkoblingen til instansen, rekvisitter og bytte av VR-modus. Unity-hendelser videresendes fra komponenten `CVRLuaClientBehaviour` og utløses bare mens den er aktiv og aktivert.

Hendelsesfunksjoner må være globale. Andre skript kan ikke kalle dem via `CallGlobalFunction`.

## Spill

### Spillerhendelser [#player-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` <br>(Argumenter: [Player-objekt](player-api#player)) | Kalles når en annen spiller kommer inn i instansen. |
| `OnPlayerLeft(remotePlayer)` <br>(Argumenter: [Player-objekt](player-api#player)) | Kalles når en annen spiller forlater instansen. |

### Avatarhendelser [#avatar-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` <br>(Argumenter: [Avatar](avatar-api#avatar), [Player-objekt](player-api#player)) | Kalles når avataren til den lokale spilleren lastes inn. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` <br>(Argumenter: [Avatar](avatar-api#avatar), [Player-objekt](player-api#player)) | Kalles når avataren til den lokale spilleren fjernes. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` <br>(Argumenter: [Avatar](avatar-api#avatar), [Player-objekt](player-api#player)) | Kalles når en annen spillers avatar lastes inn. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` <br>(Argumenter: [Avatar](avatar-api#avatar), [Player-objekt](player-api#player)) | Kalles når en annen spillers avatar fjernes. |

:::note[Coming in public-nightly]
Fra bygg 27128313 (2026-12-03) forblir en annen spillers avatar inaktiv mens spillet venter på spillerens første positur og avatarinnstillinger. Først når ventetiden er over, kalles `OnRemotePlayerAvatarLoaded`. Hvis spillet mottok et fullstendig sett med synkroniserte parametere i ventetiden, sjekker det settet mot avatarens parameteroppsett før hendelsen og tar det bare i bruk hvis de samsvarer. Hendelsen gir deg derfor ingen bekreftelse på at parameterne ble synkronisert.
:::

### Instanshendelser [#instances-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnInstanceConnected()` | Kalles når du kobler til en nettinstans. |
| `OnInstanceDisconnected()` | Kalles når du kobler fra en nettinstans. |
| `OnInstanceConnectionLost()` | Kalles når du mister tilkoblingen til en nettinstans. |
| `OnInstanceConnectionRecovered()` | Kalles når tilkoblingen til instansen gjenopprettes. |

### Rekvisitthendelser [#spawnable-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)` <br>(Argumenter: [Spawnable-objekt](spawnable-api#spawnable), [Player-objekt](player-api#player)) | Kalles når et objekt settes ut. |
| `OnSpawnableDestroyed(spawnable, spawner)` <br>(Argumenter: [Spawnable-objekt](spawnable-api#spawnable), [Player-objekt](player-api#player)) | Kalles når et slikt objekt slettes. |

### Hendelser ved bytte av VR-modus [#vr-mode-switch-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | Kalles i bildet før XR-lasterne initialiseres. Byttet kan fortsatt mislykkes. |
| `OnPostVRModeSwitch(switchingToXR: bool)` | Kalles i bildet etter at XR-lasterne er initialisert. Da har byttet lyktes. |
| `OnFailedVRModeSwitch(switchingToXR: bool)` | Kalles i bildet etter at byttet mislyktes. |

## Unity

De fleste MonoBehaviour-hendelsene i Unity videresendes til Lua-skriptet ditt. For å håndtere en av dem definerer du en funksjon med det aktuelle navnet.

### Generelle hendelser

| Hendelse | Beskrivelse |
| --- | --- |
| `Awake()` | Kalles når en aktivert skriptinstans lastes inn. |
| `Start()` | Kalles i bildet der skriptet aktiveres, før noe `Update`-kall kjøres for første gang. |
| `Update()` | Kalles for hvert bilde hvis skriptet er aktivert. |
| `FixedUpdate()` | Kalles for fysikkberegninger. |
| `LateUpdate()` | Kalles for hvert bilde hvis skriptet er aktivert. |
| `OnEnable()` | Kalles når objektet blir aktivert og aktivt. |
| `OnDisable()` | Kalles når skriptet deaktiveres. |
| `OnDestroy()` | Kalles når skriptet fjernes. |

:::note
ChilloutVR setter `UnityEngine.Time.fixedDeltaTime` ut fra ønsket oppdateringsfrekvens. I OpenXR bruker spillet hodesettets oppdateringsfrekvens, ellers bruker det ønsket bildefrekvens. Frekvensen begrenses til mellom 30 Hz og 144 Hz, så hvor ofte fysikken oppdateres, avhenger av spillerens oppsett.
:::

### Hendelser med særskilt kjørerekkefølge [#special-execution-order-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnPostFixedUpdate()` | Fungerer som `FixedUpdate()`, men kjøres etter alle andre `FixedUpdate()`-hendelser fra Unity. |
| `OnPostUpdate()` | Fungerer som `Update()`, men kjøres etter alle andre `Update()`-hendelser fra Unity. |
| `OnPostLateUpdate()` | Fungerer som `LateUpdate()`, men kjøres etter alle andre `LateUpdate()`-hendelser fra Unity. |

### Kollisjonshendelser

| Hendelse | Beskrivelse |
| --- | --- |
| `OnCollisionEnter(collision)` | Kalles når objektets kolliderer eller Rigidbody kommer i kontakt med en annen kolliderer eller Rigidbody. |
| `OnCollisionStay(collision)` | Kalles én gang per bilde for hver kolliderer eller Rigidbody som er i kontakt med en annen kolliderer eller Rigidbody. |
| `OnCollisionExit(collision)` | Kalles når kontakten mellom objektets kolliderer eller Rigidbody og en annen kolliderer eller Rigidbody opphører. |
| `OnCollisionEnter2D(collision)` | Kalles når en annen kolliderer kommer i kontakt med kollidereren på dette objektet (bare for 2D-fysikk). |
| `OnCollisionStay2D(collision)` | Kalles for hvert bilde der en kolliderer på et annet objekt er i kontakt med kollidereren på dette objektet (bare for 2D-fysikk). |
| `OnCollisionExit2D(collision)` | Kalles når en kolliderer på et annet objekt mister kontakten med kollidereren på dette objektet (bare for 2D-fysikk). |
| `OnControllerColliderHit(hit)` | Kalles når en `CharacterController` på dette objektet treffer en kolliderer mens den beveger seg. |

### Triggerhendelser

| Hendelse | Beskrivelse |
| --- | --- |
| `OnTriggerEnter(other)` | Kalles når et GameObject kolliderer med et annet GameObject. |
| `OnTriggerStay(other)` | Kalles én gang per fysikksteg for hver kolliderer som berører triggeren. |
| `OnTriggerExit(other)` | Kalles når den andre kollidereren slutter å berøre triggeren. |
| `OnTriggerEnter2D(collision)` | Kalles når et annet objekt kommer inn i en triggerkolliderer på dette objektet (bare for 2D-fysikk). |
| `OnTriggerStay2D(collision)` | Kalles for hvert bilde der et annet objekt er inne i en triggerkolliderer på dette objektet (bare for 2D-fysikk). |
| `OnTriggerExit2D(collision)` | Kalles når et annet objekt forlater en triggerkolliderer på dette objektet (bare for 2D-fysikk). |

### Musehendelser

| Hendelse | Beskrivelse |
| --- | --- |
| `OnMouseDown()` | Kalles når du trykker på museknappen mens pekeren er over Collider-komponenten. |
| `OnMouseDrag()` | Kalles når du har trykket på museknappen over en Collider og fortsatt holder knappen nede. |
| `OnMouseEnter()` | Kalles når musepekeren kommer inn over Collider-komponenten. |
| `OnMouseExit()` | Kalles når musepekeren ikke lenger er over Collider-komponenten. |
| `OnMouseOver()` | Kalles for hvert bilde mens musepekeren er over Collider-komponenten. |
| `OnMouseUp()` | Kalles når du slipper museknappen. |
| `OnMouseUpAsButton()` | Kalles når du slipper museknappen over samme Collider som da du trykket den ned. |

### Programhendelser

| Hendelse | Beskrivelse |
| --- | --- |
| `OnApplicationQuit()` | Kalles før programmet avsluttes. |
| `OnApplicationPause(pause)` | Kalles når programmet settes på pause fordi det mister fokus eller fortsetter når det får fokus igjen. |
| `OnApplicationFocus(focus)` | Kalles når spillvinduet får eller mister fokus. |

### Animator-hendelser

| Hendelse | Beskrivelse |
| --- | --- |
| `OnAnimatorMove()` | Kalles ved bevegelse fra en `Animator`. |
| `OnAnimatorIK(layerIndex)` | Kalles når IK (invers kinematikk) for animasjonen settes opp. |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | Kalles når Animator går inn i en tilstand med en `StateMachineCallbackSender` fra CCK som peker på dette skriptet. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | Kalles når Animator forlater den tilstanden. |

`StateMachineCallbackSender` finner skriptet som skal motta hendelsen, via en sti relativ til Animator. På andre spilleres avatarer og på rekvisitter andre har satt ut, videresendes tilbakekallet bare hvis innstillingen `localOnly` er slått av.

### Partikkelhendelser

| Hendelse | Beskrivelse |
| --- | --- |
| `OnParticleCollision(other)` | Kalles når en partikkel treffer en Collider. |
| `OnParticleSystemStopped()` | Kalles når alle partiklene i systemet er borte og ingen nye blir opprettet. |
| `OnParticleTrigger()` | Kalles når én eller flere partikler i et Particle System oppfyller vilkårene i trigger-modulen. |
| `OnParticleUpdateJobScheduled()` | Kalles når den innebygde oppdateringsjobben til et Particle System er lagt i kø. |

### Transform-hendelser

| Hendelse | Beskrivelse |
| --- | --- |
| `OnTransformParentChanged()` | Kalles når en direkte eller indirekte forelder til transformen endres. |
| `OnTransformChildrenChanged()` | Kalles når lista over transformens barn endres. |
| `OnBeforeTransformParentChanged()` | Kalles før transformen får en ny forelder. |

### Gjengivelseshendelser

| Hendelse | Beskrivelse |
| --- | --- |
| `OnBecameVisible()` | Kalles når gjengivelseskomponenten blir synlig for minst ett kamera. |
| `OnBecameInvisible()` | Kalles når gjengivelseskomponenten ikke lenger er synlig for noe kamera. |
| `OnWillRenderObject()` | Kalles for hvert kamera hvis objektet er synlig og ikke er et grensesnittelement. |
| `OnRenderObject()` | Kalles etter at kameraet har gjengitt scenen. |
| `OnPreCull()` | Kalles før kameraet sorterer bort objekter som ikke skal gjengis. |
| `OnPreRender()` | Kalles før kameraet gjengir scenen. |
| `OnPostRender()` | Kalles etter at kameraet er ferdig med å gjengi scenen. |
| `OnRenderImage(source, destination)` | Kalles når et kamera er ferdig med gjengivelsen. Her kan du endre det ferdige kamerabildet. |
| `OnDrawRuntimeGizmos()` | Kalles når spillet tegner gizmoer. Tegnekall fra [DebugAPI](./debug-api) fungerer bare her. |

### Canvas-hendelser

| Hendelse | Beskrivelse |
| --- | --- |
| `OnCanvasGroupChanged()` | Kalles når CanvasGroup endres. |
| `OnRectTransformRemoved()` | Kalles når RectTransform fjernes. |
| `OnRectTransformDimensionsChange()` | Kalles når dimensjonene til RectTransform endres. |

### Leddhendelser

| Hendelse | Beskrivelse |
| --- | --- |
| `OnJointBreak(breakForce)` | Kalles når et ledd på samme GameObject ryker. |
| `OnJointBreak2D(joint)` | Kalles når et `Joint2D` på samme GameObject ryker. |
