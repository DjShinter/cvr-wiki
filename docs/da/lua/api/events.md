---
title: "Hændelser"
description: "Tilbagekald i Lua for hændelser fra MonoBehaviour i Unity og fra selve ChilloutVR."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "e488b9d20509"
---

Du håndterer en hændelse ved at definere en global funktion med hændelsens navn. Spillet kalder funktionen, når hændelsen indtræffer. Der er to grupper. Spilhændelser dækker spillere, avatarer, forbindelsen til instansen, props og skift af VR-tilstand. Komponenten `CVRLuaClientBehaviour` videresender Unity-hændelser, så længe den er aktiv og slået til.

Hændelsesfunktioner skal være globale. Andre scripts kan ikke kalde dem via `CallGlobalFunction`.

## Spillet

### Spillerhændelser [#player-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` <br>(Argumenter: [Spiller](player-api#player)) | Kaldes, når en anden spiller kommer ind i instansen. |
| `OnPlayerLeft(remotePlayer)`  <br>(Argumenter: [Spiller](player-api#player)) | Kaldes, når en anden spiller forlader instansen. |

### Avatarhændelser [#avatar-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` <br>(Argumenter: [Avatar](avatar-api#avatar), [Spiller](player-api#player)) | Kaldes, når den lokale spillers avatar indlæses. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` <br>(Argumenter: [Avatar](avatar-api#avatar), [Spiller](player-api#player)) | Kaldes, når den lokale spillers avatar fjernes. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` <br>(Argumenter: [Avatar](avatar-api#avatar), [Spiller](player-api#player)) | Kaldes, når en anden spillers avatar indlæses. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` <br>(Argumenter: [Avatar](avatar-api#avatar), [Spiller](player-api#player)) | Kaldes, når en anden spillers avatar fjernes. |

:::note[Coming in public-nightly]
Fra og med build 27128313 (2026-12-03) forbliver en anden spillers avatar inaktiv, hvis spillet venter på den første positur og avatarindstillingerne fra spilleren, der bærer den. `OnRemotePlayerAvatarLoaded` udløses først, når ventetiden er ovre. Hvis et komplet sæt synkroniserede parametre ankommer i mellemtiden, kontrollerer spillet sættet mod avatarens synkroniseringslayout, inden hændelsen udløses. Spillet anvender kun sættet, hvis det passer. Du kan derfor ikke bruge hændelsen som tegn på, at parametrene er synkroniseret.
:::

### Instanshændelser [#instances-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnInstanceConnected()` | Kaldes, når du opretter forbindelse til en onlineinstans. |
| `OnInstanceDisconnected()` | Kaldes, når du afbryder forbindelsen til en onlineinstans. |
| `OnInstanceConnectionLost()` | Kaldes, når du mister forbindelsen til en onlineinstans. |
| `OnInstanceConnectionRecovered()` | Kaldes, når forbindelsen til instansen genoprettes. |

### Spawnable-hændelser [#spawnable-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)` <br>(Argumenter: [Spawnable](spawnable-api#spawnable), [Spiller](player-api#player)) | Kaldes, når en spawnable spawnes. |
| `OnSpawnableDestroyed(spawnable, spawner)` <br>(Argumenter: [Spawnable](spawnable-api#spawnable), [Spiller](player-api#player)) | Kaldes, når en spawnable slettes. |

### Hændelser ved skift af VR-tilstand [#vr-mode-switch-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | Kaldes i billedet inden initialiseringen af XR-loadere. Skiftet kan stadig mislykkes. |
| `OnPostVRModeSwitch(switchingToXR: bool)` | Kaldes i billedet efter initialiseringen af XR-loadere, når skiftet er gennemført. |
| `OnFailedVRModeSwitch(switchingToXR: bool)` | Kaldes i billedet efter et mislykket skift. |

## Unity

Unity videresender de fleste af sine MonoBehaviour-hændelser til dit Lua-script. Du håndterer dem ved at definere funktioner med navnene nedenfor.

### Generelle hændelser

| Hændelse | Beskrivelse |
| --- | --- |
| `Awake()` | Kaldes, når en aktiveret scriptinstans indlæses. |
| `Start()` | Kaldes i det billede, hvor scriptet bliver slået til, inden nogen `Update`-metoder kaldes første gang. |
| `Update()` | Kaldes for hvert billede, mens scriptet er slået til. |
| `FixedUpdate()` | Kaldes ved fysikberegninger. |
| `LateUpdate()` | Kaldes for hvert billede, mens scriptet er slået til. |
| `OnEnable()` | Kaldes, når objektet bliver slået til og er aktivt. |
| `OnDisable()` | Kaldes, når scriptet bliver slået fra. |
| `OnDestroy()` | Kaldes, når scriptet destrueres. |

:::note
ChilloutVR sætter `UnityEngine.Time.fixedDeltaTime` ud fra den ønskede frekvens (headsettets opdateringsfrekvens i OpenXR, ellers den ønskede billedfrekvens), begrænset til intervallet fra 30 Hz til 144 Hz. Hvor ofte fysikken opdateres, afhænger derfor af spillerens opsætning.
:::

### Hændelser med særlig kørselsrækkefølge [#special-execution-order-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnPostFixedUpdate()` | Virker som `FixedUpdate()` og kører efter alle andre `FixedUpdate()`-hændelser i Unitys kørselsrækkefølge. |
| `OnPostUpdate()` | Virker som `Update()` og kører efter alle andre `Update()`-hændelser i Unitys kørselsrækkefølge. |
| `OnPostLateUpdate()` | Virker som `LateUpdate()` og kører efter alle andre `LateUpdate()`-hændelser i Unitys kørselsrækkefølge. |

### Kollisionshændelser

| Hændelse | Beskrivelse |
| --- | --- |
| `OnCollisionEnter(collision)` | Kaldes, når dette objekts Collider eller Rigidbody kommer i kontakt med en anden Collider eller Rigidbody. |
| `OnCollisionStay(collision)` | Kaldes én gang pr. billede for hver Collider eller Rigidbody, der rører en anden Collider eller Rigidbody. |
| `OnCollisionExit(collision)` | Kaldes, når dette objekts Collider eller Rigidbody mister kontakten med en anden Collider eller Rigidbody. |
| `OnCollisionEnter2D(collision)` | Kaldes, når en anden collider kommer i kontakt med dette objekts collider (kun 2D-fysik). |
| `OnCollisionStay2D(collision)` | Kaldes for hvert billede, hvor en collider på et andet objekt rører dette objekts collider (kun 2D-fysik). |
| `OnCollisionExit2D(collision)` | Kaldes, når en collider på et andet objekt mister kontakten med dette objekts collider (kun 2D-fysik). |
| `OnControllerColliderHit(hit)` | Kaldes, når en `CharacterController` på dette objekt rammer en collider under bevægelse. |

### Triggerhændelser

| Hændelse | Beskrivelse |
| --- | --- |
| `OnTriggerEnter(other)` | Kaldes, når et GameObject kolliderer med et andet GameObject. |
| `OnTriggerStay(other)` | Kaldes én gang pr. fysiktrin for hver anden collider, der rører triggeren. |
| `OnTriggerExit(other)` | Kaldes, når den anden collider mister kontakten med triggeren. |
| `OnTriggerEnter2D(collision)` | Kaldes, når et andet objekt kommer ind i en trigger-collider på dette objekt (kun 2D-fysik). |
| `OnTriggerStay2D(collision)` | Kaldes for hvert billede, hvor et andet objekt befinder sig inden for en trigger-collider på dette objekt (kun 2D-fysik). |
| `OnTriggerExit2D(collision)` | Kaldes, når et andet objekt forlader en trigger-collider på dette objekt (kun 2D-fysik). |

### Musehændelser [#mouse-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnMouseDown()` | Kaldes, når du trykker på museknappen, mens markøren er over collideren. |
| `OnMouseDrag()` | Kaldes, mens du holder museknappen nede, efter at du har klikket på en collider. |
| `OnMouseEnter()` | Kaldes, når musemarkøren kommer ind over collideren. |
| `OnMouseExit()` | Kaldes, når musemarkøren forlader collideren. |
| `OnMouseOver()` | Kaldes for hvert billede, mens musemarkøren er over collideren. |
| `OnMouseUp()` | Kaldes, når du slipper museknappen. |
| `OnMouseUpAsButton()` | Kaldes, når du slipper museknappen over den samme collider, som du trykkede på. |

### Programhændelser

| Hændelse | Beskrivelse |
| --- | --- |
| `OnApplicationQuit()` | Kaldes, før programmet lukkes. |
| `OnApplicationPause(pause)` | Kaldes, når programmet sættes på pause, fordi det mister fokus, eller fortsætter, når det får fokus igen. |
| `OnApplicationFocus(focus)` | Kaldes, når spillet får eller mister fokus. |

### Animator-hændelser

| Hændelse | Beskrivelse |
| --- | --- |
| `OnAnimatorMove()` | Kaldes, når en `Animator` flytter sig. |
| `OnAnimatorIK(layerIndex)` | Kaldes for at sætte IK (invers kinematik) op for animationen. |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | Kaldes ved overgang til en Animator-tilstand med en `StateMachineCallbackSender` fra CCK, hvis afsenderen peger på dette script. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | Kaldes, når Animatoren forlader den tilstand. |

`StateMachineCallbackSender` finder det script, der skal modtage tilbagekaldet, via en sti relativt til Animator-komponenten. På andre spilleres avatarer og på props, som andre har spawnet, videresender den kun tilbagekaldet, hvis indstillingen `localOnly` er slået fra.

### Partikelhændelser

| Hændelse | Beskrivelse |
| --- | --- |
| `OnParticleCollision(other)` | Kaldes, når en partikel rammer en collider. |
| `OnParticleSystemStopped()` | Kaldes, når alle partikler i systemet er væk, og der ikke kommer flere. |
| `OnParticleTrigger()` | Kaldes, når en eller flere partikler i et Particle System opfylder betingelserne i Trigger-modulet. |
| `OnParticleUpdateJobScheduled()` | Kaldes, når et Particle Systems indbyggede opdateringsjob er blevet planlagt. |

### Transform-hændelser

| Hændelse | Beskrivelse |
| --- | --- |
| `OnTransformParentChanged()` | Kaldes, når transformens direkte eller indirekte overordnede objekt ændres. |
| `OnTransformChildrenChanged()` | Kaldes, når listen over transformens underobjekter ændres. |
| `OnBeforeTransformParentChanged()` | Kaldes, før transformen skifter overordnet objekt. |

### Renderingshændelser

| Hændelse | Beskrivelse |
| --- | --- |
| `OnBecameVisible()` | Kaldes, når rendereren bliver synlig for mindst ét kamera. |
| `OnBecameInvisible()` | Kaldes, når rendereren bliver usynlig for alle kameraer. |
| `OnWillRenderObject()` | Kaldes for hvert kamera, som objektet er synligt for, hvis objektet ikke er et UI-element. |
| `OnRenderObject()` | Kaldes, efter at kameraet har renderet scenen. |
| `OnPreCull()` | Kaldes, før et kamera frasorterer de dele af scenen, det ikke skal rendere. |
| `OnPreRender()` | Kaldes, før et kamera renderer scenen. |
| `OnPostRender()` | Kaldes, når et kamera er færdigt med at rendere scenen. |
| `OnRenderImage(source, destination)` | Kaldes, når et kamera er færdigt med at rendere, så du kan ændre kameraets færdige billede. |
| `OnDrawRuntimeGizmos()` | Kaldes, når spillet tegner gizmoer under kørsel. Tegnekald med [DebugAPI](./debug-api) virker kun her. |

### Canvas-hændelser

| Hændelse | Beskrivelse |
| --- | --- |
| `OnCanvasGroupChanged()` | Kaldes, når CanvasGroup ændres. |
| `OnRectTransformRemoved()` | Kaldes, når RectTransform fjernes. |
| `OnRectTransformDimensionsChange()` | Kaldes, når målene på RectTransform ændres. |

### Ledhændelser

| Hændelse | Beskrivelse |
| --- | --- |
| `OnJointBreak(breakForce)` | Kaldes, når et led på samme spilobjekt knækker. |
| `OnJointBreak2D(joint)` | Kaldes, når et `Joint2D` på samme spilobjekt knækker. |