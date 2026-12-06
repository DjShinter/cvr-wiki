---
title: "Hendelser"
description: "Callbacks i Lua for MonoBehaviour-hendelser i Unity og for spillhendelser i ChilloutVR."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "e488b9d20509"
---

Definer en global funksjon med samme navn som hendelsen, så kaller spillet funksjonen når hendelsen inntreffer. Hendelsene er delt i to grupper. Spillhendelser gjelder spillere, avatarer, tilkoblingen til instansen, propper og bytte av VR-modus, mens `CVRLuaClientBehaviour` videresender hendelser fra Unity. Unity-hendelsene utløses bare mens komponenten er både aktiv og aktivert.

Funksjonene som håndterer hendelser, må ligge i det globale virkeområdet, og andre skript kan ikke kalle dem via `CallGlobalFunction`.

## Spillhendelser [#game]

### Spillerhendelser [#player-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` <br>(med et [Player-objekt](player-api#player) som argument) | Når en annen spiller blir med i instansen. |
| `OnPlayerLeft(remotePlayer)` <br>(med et [Player-objekt](player-api#player) som argument) | Når en annen spiller forlater instansen. |

### Avatarhendelser [#avatar-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` <br>(med et [Avatar-objekt](avatar-api#avatar) og et [Player-objekt](player-api#player) som argumenter) | Når spillet laster inn den lokale spillerens avatar. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` <br>(med et [Avatar-objekt](avatar-api#avatar) og et [Player-objekt](player-api#player) som argumenter) | Når spillet fjerner den lokale spillerens avatar. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` <br>(med et [Avatar-objekt](avatar-api#avatar) og et [Player-objekt](player-api#player) som argumenter) | Når spillet laster inn en annen spillers avatar. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` <br>(med et [Avatar-objekt](avatar-api#avatar) og et [Player-objekt](player-api#player) som argumenter) | Når spillet fjerner en annen spillers avatar. |

:::note[Kommer i public-nightly]
Fra build 27128313 (2026-12-03) holder spillet en annen spillers avatar inaktiv hvis det må vente på spillerens første positur og avatarinnstillinger, og kaller først `OnRemotePlayerAvatarLoaded` når ventetiden er over. Hvis spillet mottar et fullstendig sett med synkroniserte parametere mens det venter, sammenligner det settet med avatarens parameteroppsett før hendelsen og tar bare settet i bruk hvis det passer til oppsettet. Hendelsen bekrefter derfor ikke at parameterne er synkronisert.
:::

### Instanshendelser [#instances-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnInstanceConnected()` | Når klienten kobler seg til en nettinstans. |
| `OnInstanceDisconnected()` | Når klienten kobler seg fra en nettinstans. |
| `OnInstanceConnectionLost()` | Når klienten mister forbindelsen til en nettinstans. |
| `OnInstanceConnectionRecovered()` | Når klienten får tilbake forbindelsen til instansen. |

### Hendelser for propper [#spawnable-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)` <br>(med et [Spawnable-objekt](spawnable-api#spawnable) og et [Player-objekt](player-api#player) som argumenter) | Når en prop settes ut. |
| `OnSpawnableDestroyed(spawnable, spawner)` <br>(med et [Spawnable-objekt](spawnable-api#spawnable) og et [Player-objekt](player-api#player) som argumenter) | Når en prop slettes. |

### Hendelser ved bytte av VR-modus [#vr-mode-switch-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | I bildet før initialisering av XR-lasterne, mens byttet fremdeles kan mislykkes. |
| `OnPostVRModeSwitch(switchingToXR: bool)` | I bildet etter at XR-lasterne er initialisert og byttet dermed har lyktes. |
| `OnFailedVRModeSwitch(switchingToXR: bool)` | I det første bildet etter et mislykket bytte. |

## Unity [#unity]

Skriptkomponenten videresender de fleste MonoBehaviour-hendelsene fra Unity til Lua-skriptet, der du kan håndtere dem ved å definere funksjoner med navnene nedenfor.

### Generelle hendelser [#general-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `Awake()` | Når en skriptinstans som er aktivert, lastes inn. |
| `Start()` | I bildet der skriptet aktiveres, før første kall til en `Update`-metode. |
| `Update()` | For hvert bilde så lenge skriptet er aktivert. |
| `FixedUpdate()` | Ved fysikkberegninger. |
| `LateUpdate()` | For hvert bilde så lenge skriptet er aktivert. |
| `OnEnable()` | Når objektet blir både aktivt og aktivert. |
| `OnDisable()` | Når skriptet deaktiveres. |
| `OnDestroy()` | Når skriptet destrueres. |

:::note
ChilloutVR setter `UnityEngine.Time.fixedDeltaTime` ut fra oppdateringsfrekvensen spillet sikter mot. Med OpenXR bruker spillet hodesettets oppdateringsfrekvens, og ellers bruker det ønsket bildefrekvens. Spillet begrenser frekvensen til intervallet fra 30 Hz til 144 Hz, så antallet fysikksteg per sekund avhenger av spillerens oppsett.
:::

### Hendelser med særskilt kjørerekkefølge [#special-execution-order-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnPostFixedUpdate()` | Fungerer som `FixedUpdate()` og kjøres etter alle andre `FixedUpdate()`-hendelser fra Unity i kjørerekkefølgen. |
| `OnPostUpdate()` | Fungerer som `Update()` og kjøres etter alle andre `Update()`-hendelser fra Unity i kjørerekkefølgen. |
| `OnPostLateUpdate()` | Fungerer som `LateUpdate()` og kjøres etter alle andre `LateUpdate()`-hendelser fra Unity i kjørerekkefølgen. |

### Kollisjonshendelser [#collision-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnCollisionEnter(collision)` | Når objektets collider eller Rigidbody-komponent kommer i kontakt med en annen collider eller Rigidbody-komponent. |
| `OnCollisionStay(collision)` | Én gang per bilde for hver collider eller Rigidbody-komponent som er i kontakt med en annen collider eller Rigidbody-komponent. |
| `OnCollisionExit(collision)` | Når objektets collider eller Rigidbody-komponent mister kontakten med en annen collider eller Rigidbody-komponent. |
| `OnCollisionEnter2D(collision)` | Når en annen collider kommer i kontakt med objektets collider (bare med 2D-fysikk). |
| `OnCollisionStay2D(collision)` | For hvert bilde der en collider på et annet objekt fortsatt er i kontakt med objektets collider (bare med 2D-fysikk). |
| `OnCollisionExit2D(collision)` | Når en collider på et annet objekt ikke lenger berører objektets collider (bare med 2D-fysikk). |
| `OnControllerColliderHit(hit)` | Når objektets `CharacterController` treffer en collider under bevegelse. |

### Triggerhendelser [#trigger-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnTriggerEnter(other)` | Når et GameObject kolliderer med et annet. |
| `OnTriggerStay(other)` | Én gang per fysikksteg for hver collider som berører triggercollideren. |
| `OnTriggerExit(other)` | Når den andre collideren ikke lenger berører triggercollideren. |
| `OnTriggerEnter2D(collision)` | Når et annet objekt kommer inn i en triggercollider på dette objektet (bare med 2D-fysikk). |
| `OnTriggerStay2D(collision)` | For hvert bilde der et annet objekt befinner seg innenfor objektets triggercollider (bare med 2D-fysikk). |
| `OnTriggerExit2D(collision)` | Når et annet objekt forlater objektets triggercollider (bare med 2D-fysikk). |

### Musehendelser [#mouse-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnMouseDown()` | Når spilleren trykker ned museknappen med pekeren over Collider-komponenten. |
| `OnMouseDrag()` | Når spilleren har trykket ned museknappen over en Collider-komponent og fortsatt holder knappen nede. |
| `OnMouseEnter()` | Når musepekeren beveger seg inn over Collider-komponenten. |
| `OnMouseExit()` | Når musepekeren ikke lenger er over Collider-komponenten. |
| `OnMouseOver()` | For hvert bilde der musepekeren er over Collider-komponenten. |
| `OnMouseUp()` | Når spilleren slipper museknappen. |
| `OnMouseUpAsButton()` | Når spilleren slipper museknappen med pekeren over samme Collider-komponent som da knappen ble trykket ned. |

### Programhendelser [#application-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnApplicationQuit()` | Før programmet avsluttes. |
| `OnApplicationPause(pause)` | Når programmet settes på pause fordi det mister fokus, eller når det fortsetter etter å ha fått fokus igjen. |
| `OnApplicationFocus(focus)` | Når spillet får eller mister fokus. |

### Animator-hendelser [#animator-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnAnimatorMove()` | Når en `Animator` utfører en bevegelse. |
| `OnAnimatorIK(layerIndex)` | Når Unity setter opp IK (invers kinematikk) for animasjonen. |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | Når Animator går inn i en tilstand med en `StateMachineCallbackSender` fra CCK som viser til dette skriptet. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | Når Animator går ut av den samme tilstanden. |

`StateMachineCallbackSender` bruker en sti med Animator som utgangspunkt for å finne skriptet som skal motta hendelsen. På andre spilleres avatarer og på propper andre spillere har satt ut, videresender den bare callbacken hvis `localOnly` er slått av.

### Partikkelhendelser [#particle-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnParticleCollision(other)` | Når en partikkel treffer en Collider-komponent. |
| `OnParticleSystemStopped()` | Når alle partiklene i systemet har forsvunnet og systemet ikke lenger kommer til å opprette nye. |
| `OnParticleTrigger()` | Når minst én partikkel i en Particle System-komponent oppfyller vilkårene i Triggers-modulen. |
| `OnParticleUpdateJobScheduled()` | Når Unity har planlagt den innebygde oppdateringsjobben til en Particle System-komponent. |

### Transform-hendelser [#transform-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnTransformParentChanged()` | Når et direkte eller indirekte overordnet objekt i Transform-hierarkiet endres. |
| `OnTransformChildrenChanged()` | Når listen over objekter rett under Transform-komponenten i hierarkiet endres. |
| `OnBeforeTransformParentChanged()` | Før det overordnede objektet til Transform-komponenten endres. |

### Gjengivelseshendelser [#rendering-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnBecameVisible()` | Når gjengivelseskomponenten blir synlig for ett eller flere kameraer. |
| `OnBecameInvisible()` | Når gjengivelseskomponenten ikke lenger er synlig for noe kamera. |
| `OnWillRenderObject()` | For hvert kamera der objektet er synlig, så lenge objektet ikke er et grensesnittelement. |
| `OnRenderObject()` | Etter at kameraet har gjengitt scenen. |
| `OnPreCull()` | Før kameraet velger bort objektene det ikke skal gjengi. |
| `OnPreRender()` | Før kameraet gjengir scenen. |
| `OnPostRender()` | Når kameraet er ferdig med å gjengi scenen. |
| `OnRenderImage(source, destination)` | Etter at kameraet har fullført gjengivelsen. Da kan du endre det ferdige kamerabildet. |
| `OnDrawRuntimeGizmos()` | Når spillet tegner gizmoer. Bare denne funksjonen kan gjøre tegnekall med [DebugAPI](./debug-api). |

### Canvas-hendelser [#canvas-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnCanvasGroupChanged()` | Når CanvasGroup endres. |
| `OnRectTransformRemoved()` | Når RectTransform fjernes. |
| `OnRectTransformDimensionsChange()` | Når RectTransform får nye dimensjoner. |

### Leddhendelser [#joint-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnJointBreak(breakForce)` | Når et ledd på samme GameObject brister. |
| `OnJointBreak2D(joint)` | Når en `Joint2D`-komponent på samme GameObject brister. |
