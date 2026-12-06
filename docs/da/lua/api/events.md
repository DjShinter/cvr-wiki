---
title: "Hændelser"
description: "Lua-callbacks til hændelser fra Unitys MonoBehaviour og spilhændelser fra ChilloutVR."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "e488b9d20509"
---

Når du definerer en global funktion med samme navn som en hændelse, kalder spillet den, hver gang hændelsen udløses. Hændelserne falder i to grupper. Spilhændelserne vedrører spillere, avatarer, instansforbindelsen, props og skift af VR-tilstand, mens Unity-hændelserne kommer fra komponenten `CVRLuaClientBehaviour` og kun udløses, når den er aktiv og slået til.

Hændelsesfunktioner skal være globale, og andre scripts kan ikke kalde dem via `CallGlobalFunction`.

## Spilhændelser [#game]

### Spillerhændelser [#player-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` <br>(Argumenter: [Player](player-api#player)) | Kaldes, når en anden spiller tilslutter sig instansen. |
| `OnPlayerLeft(remotePlayer)`  <br>(Argumenter: [Player](player-api#player)) | Kaldes, når en anden spiller forlader instansen. |

### Avatarhændelser [#avatar-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` <br>(Argumenter: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Kaldes, når spillet har indlæst den lokale spillers avatar. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` <br>(Argumenter: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Kaldes, når spillet fjerner den lokale spillers avatar. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` <br>(Argumenter: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Kaldes, når spillet har indlæst en anden spillers avatar. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` <br>(Argumenter: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Kaldes, når spillet fjerner en anden spillers avatar. |

:::note[Kommende ændring i public-nightly]
Fra og med build 27128313 (2026-12-03) holder spillet en anden spillers avatar inaktiv, så længe det venter på spillerens første positur og avatarindstillinger, og kalder først `OnRemotePlayerAvatarLoaded`, når ventetiden er omme. Hvis spillet modtager et komplet sæt synkroniserede parametre i ventetiden, kontrollerer det inden kaldet, om sættet passer til avatarens synkroniseringslayout, og anvender det kun, hvis det passer. Selve kaldet fortæller derfor ikke, om parametrene er synkroniseret.
:::

### Instanshændelser [#instances-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnInstanceConnected()` | Kaldes, når klienten opretter forbindelse til en onlineinstans. |
| `OnInstanceDisconnected()` | Kaldes, når klienten afbryder forbindelsen til en onlineinstans. |
| `OnInstanceConnectionLost()` | Kaldes, når forbindelsen til en onlineinstans går tabt. |
| `OnInstanceConnectionRecovered()` | Kaldes, når klienten genopretter forbindelsen til instansen. |

### Prophændelser [#spawnable-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)` <br>(Argumenter: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Kaldes, når en spiller spawner en prop. |
| `OnSpawnableDestroyed(spawnable, spawner)` <br>(Argumenter: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Kaldes, når en prop bliver slettet. |

### Hændelser ved skift af VR-tilstand [#vr-mode-switch-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | Kaldes i billedet før initialiseringen af XR-loaderne. På det tidspunkt kan skiftet stadig mislykkes. |
| `OnPostVRModeSwitch(switchingToXR: bool)` | Kaldes i billedet efter initialiseringen af XR-loaderne og angiver, at skiftet er lykkedes. |
| `OnFailedVRModeSwitch(switchingToXR: bool)` | Kaldes i billedet umiddelbart efter, at skiftet mislykkedes. |

## Unity [#unity]

Lua-komponenten videresender de fleste af Unitys MonoBehaviour-hændelser til scriptet, hvor du kan håndtere dem ved at definere funktioner med navnene nedenfor.

### Generelle hændelser [#general-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `Awake()` | Kaldes under indlæsningen af en scriptinstans, der er slået til. |
| `Start()` | Kaldes i det billede, hvor scriptet slås til, før de første kald til `Update`-metoderne. |
| `Update()` | Kaldes én gang pr. billede, så længe scriptet er slået til. |
| `FixedUpdate()` | Kaldes i forbindelse med fysikberegningerne. |
| `LateUpdate()` | Kaldes én gang pr. billede, så længe scriptet er slået til. |
| `OnEnable()` | Kaldes, når objektet bliver aktivt og er slået til. |
| `OnDisable()` | Kaldes, når scriptet slås fra. |
| `OnDestroy()` | Kaldes, når spillet destruerer scriptet. |

:::note
ChilloutVR fastlægger `UnityEngine.Time.fixedDeltaTime` ud fra headsettets opdateringsfrekvens i OpenXR eller den ønskede billedfrekvens i andre tilfælde. Spillet holder frekvensen inden for intervallet fra 30 Hz til 144 Hz, så antallet af fysiktrin pr. sekund afhænger af spillerens opsætning.
:::

### Hændelser med særlig kørselsrækkefølge [#special-execution-order-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnPostFixedUpdate()` | Svarer til `FixedUpdate()`, men kommer efter alle andre `FixedUpdate()`-hændelser i Unitys kørselsrækkefølge. |
| `OnPostUpdate()` | Svarer til `Update()`, men kommer efter alle andre `Update()`-hændelser i Unitys kørselsrækkefølge. |
| `OnPostLateUpdate()` | Svarer til `LateUpdate()`, men kommer efter alle andre `LateUpdate()`-hændelser i Unitys kørselsrækkefølge. |

### Kollisionshændelser [#collision-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnCollisionEnter(collision)` | Kaldes, når en collider eller Rigidbody-komponent på dette objekt kommer i kontakt med en anden collider eller Rigidbody-komponent. |
| `OnCollisionStay(collision)` | Kaldes én gang pr. billede for hver collider eller Rigidbody-komponent, der fortsat er i kontakt med en anden collider eller Rigidbody-komponent. |
| `OnCollisionExit(collision)` | Kaldes, når en collider eller Rigidbody-komponent på dette objekt ikke længere er i kontakt med en anden collider eller Rigidbody-komponent. |
| `OnCollisionEnter2D(collision)` | Kaldes, når en collider på et andet objekt rammer dette objekts collider (kun 2D-fysik). |
| `OnCollisionStay2D(collision)` | Kaldes pr. billede, så længe en collider på et andet objekt er i kontakt med dette objekts collider (kun 2D-fysik). |
| `OnCollisionExit2D(collision)` | Kaldes, når kontakten mellem en collider på et andet objekt og dette objekts collider ophører (kun 2D-fysik). |
| `OnControllerColliderHit(hit)` | Kaldes, når objektets `CharacterController` rammer en collider, mens den er i bevægelse. |

### Triggerhændelser [#trigger-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnTriggerEnter(other)` | Kaldes, når to GameObjects kolliderer. |
| `OnTriggerStay(other)` | Kaldes én gang pr. fysiktrin for hver collider, der er i kontakt med triggeren. |
| `OnTriggerExit(other)` | Kaldes, når den anden collider ikke længere er i kontakt med triggeren. |
| `OnTriggerEnter2D(collision)` | Kaldes, når et andet objekt bevæger sig ind i en trigger-collider, der sidder på dette objekt (kun 2D-fysik). |
| `OnTriggerStay2D(collision)` | Kaldes for hvert billede, så længe et andet objekt befinder sig inden for en trigger-collider, der sidder på dette objekt (kun 2D-fysik). |
| `OnTriggerExit2D(collision)` | Kaldes, når et andet objekt bevæger sig ud af en trigger-collider, der sidder på dette objekt (kun 2D-fysik). |

### Musehændelser [#mouse-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnMouseDown()` | Kaldes, når spilleren trykker på museknappen med markøren over collideren. |
| `OnMouseDrag()` | Kaldes, så længe spilleren holder museknappen nede efter et klik på en collider. |
| `OnMouseEnter()` | Kaldes, når markøren bevæger sig ind over collideren. |
| `OnMouseExit()` | Kaldes, når markøren bevæger sig væk fra collideren. |
| `OnMouseOver()` | Kaldes for hvert billede, så længe markøren befinder sig over collideren. |
| `OnMouseUp()` | Kaldes, når spilleren slipper museknappen. |
| `OnMouseUpAsButton()` | Kaldes, når spilleren slipper museknappen, mens markøren er over den samme collider som ved trykket. |

### Programhændelser [#application-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnApplicationQuit()` | Kaldes, inden programmet afsluttes. |
| `OnApplicationPause(pause)` | Kaldes både ved pause, når programmet mister fokus, og ved genoptagelse, når det får fokus igen. |
| `OnApplicationFocus(focus)` | Kaldes, når spillet mister fokus eller får det igen. |

### Animator-hændelser [#animator-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnAnimatorMove()` | Kaldes, når en `Animator` opdaterer bevægelsen. |
| `OnAnimatorIK(layerIndex)` | Kaldes, når animationens inverse kinematik (IK) skal sættes op. |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | Kaldes, når Animator-komponenten går ind i en tilstand med en `StateMachineCallbackSender` fra CCK, der peger på dette script. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | Kaldes, når Animator-komponenten går ud af den samme tilstand. |

`StateMachineCallbackSender` finder det modtagende script ved at slå stien op med udgangspunkt i Animator-komponenten. Hvis senderen sidder på en anden spillers avatar eller på en prop, som en anden spiller har spawnet, videresender den kun callbacken, når indstillingen `localOnly` er slået fra.

### Partikelhændelser [#particle-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnParticleCollision(other)` | Kaldes ved sammenstød mellem en partikel og en collider. |
| `OnParticleSystemStopped()` | Kaldes, når alle partikler har nået slutningen af deres levetid, og systemet ikke længere udsender nye partikler. |
| `OnParticleTrigger()` | Kaldes, så snart partikler i et Particle System opfylder betingelserne i Trigger-modulet. |
| `OnParticleUpdateJobScheduled()` | Kaldes, når det indbyggede opdateringsjob for et Particle System er blevet planlagt. |

### Transform-hændelser [#transform-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnTransformParentChanged()` | Kaldes, når et direkte eller indirekte overordnet objekt til en Transform-komponent ændres. |
| `OnTransformChildrenChanged()` | Kaldes ved ændringer i listen over Transform-komponentens underobjekter. |
| `OnBeforeTransformParentChanged()` | Kaldes, lige før Transform-komponenten skifter overordnet objekt. |

### Renderingshændelser [#rendering-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnBecameVisible()` | Kaldes, så snart rendereren bliver synlig for et kamera. |
| `OnBecameInvisible()` | Kaldes, når rendereren ikke længere er synlig for noget kamera. |
| `OnWillRenderObject()` | Kaldes for hvert kamera, der kan se objektet, medmindre objektet er et UI-element. |
| `OnRenderObject()` | Kaldes efter kameraets rendering af scenen. |
| `OnPreCull()` | Kaldes, inden kameraet frasorterer de dele af scenen, som det ikke skal rendere. |
| `OnPreRender()` | Kaldes, inden kameraet går i gang med at rendere scenen. |
| `OnPostRender()` | Kaldes, når kameraet har afsluttet renderingen af scenen. |
| `OnRenderImage(source, destination)` | Kaldes, når kameraet har afsluttet renderingen, og giver scriptet mulighed for at ændre det færdige billede. |
| `OnDrawRuntimeGizmos()` | Kaldes, når spillet tegner gizmoer under kørsel. Det er kun i denne funktion, at scriptet kan foretage tegnekald via [DebugAPI](./debug-api). |

### Canvas-hændelser [#canvas-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnCanvasGroupChanged()` | Kaldes ved ændringer i komponenten Canvas Group. |
| `OnRectTransformRemoved()` | Kaldes, når komponenten Rect Transform fjernes. |
| `OnRectTransformDimensionsChange()` | Kaldes, når komponenten Rect Transform skifter størrelse. |

### Ledhændelser [#joint-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnJointBreak(breakForce)` | Kaldes, når et led på det samme GameObject knækker. |
| `OnJointBreak2D(joint)` | Kaldes, når et led af typen `Joint2D` på det samme GameObject knækker. |