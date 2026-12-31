---
title: "Hendelser"
description: "Funksjonene spillet kaller i et Lua-skript i ChilloutVR: Unity-hendelser og spillhendelser, når de kjøres, tidsgrensene deres og hva som skjer ved feil."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "daa88b16b4de"
---

Definer en global funksjon med hendelsens navn, så kaller spillet den når hendelsen inntreffer. Det finnes to grupper. Unity-hendelser som `Start`, `Update` og callbackene for kollisjoner og triggere kommer fra selve `CVR Lua ClientBehaviour`-komponenten. Spillhendelser gjelder spillere, avatarer, propper, forbindelsen til instansen og bytte av VR-modus.

```lua
function Start()
    print("Started on " .. name)
end

function OnPlayerJoined(player)
    print(player.Username .. " joined")
end
```

## Registrering av hendelsesfunksjoner [#how-the-game-finds-your-functions]

Spillet undersøker skriptets globale funksjoner én gang, rett etter at koden på filens øverste nivå har kjørt. Det kaller bare hendelsesfunksjoner som finnes på dette tidspunktet, så definer dem direkte på øverste nivå i filen. Spillet kaller aldri en hendelsesfunksjon som først defineres senere, for eksempel inne i `Start`. Hendelsesfunksjonene må være globale. En `local function Update()` blir aldri kalt.

De fleste hendelsene kjøres bare mens komponenten er både aktiv og aktivert. `Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy` og `OnApplicationQuit` følger de vanlige reglene i Unity. Hvis et GameObject er inaktivt ved innlasting, kjører ingen del av skriptet, heller ikke koden på øverste nivå, før objektet aktiveres for første gang.

Mange Unity-hendelser sender med Unity-objekter som argumenter, for eksempel `Collider` i `OnTriggerEnter` eller `Collision` i `OnCollisionEnter`. Last inn modulen typene tilhører, vanligvis med `UnityEngine = require("UnityEngine")` øverst i skriptet, slik at funksjonen kan motta objektene.

Spillhendelsene begynner å komme når komponentens `Start` kjøres. Spillere som allerede er i instansen på det tidspunktet, utløser ikke `OnPlayerJoined`. Les derfor `PlayerAPI.RemotePlayers` i `Start` hvis du trenger oversikt over alle.

Andre skript kan ikke kalle hendelsesfunksjonene dine med `CallGlobalFunction`. Et slikt kall fører til en feil som stopper skriptet, som beskrevet under [Skriptkomponent for Lua](./lua-behaviour#methods).

En CVR Interactable-komponent i en verden eller på en prop kan også kalle funksjonene dine. Legg til en Lua Function Call-handling, dra GameObject-et med `CVR Lua ClientBehaviour`-komponenten inn i Lua Behaviour og skriv funksjonsnavnet i Global Function Name. Spillet kaller den globale funksjonen uten argumenter og med samme tidsgrense på ett sekund som for en hendelse. Hvis skriptet ikke har noen funksjon med det navnet, skjer det ingenting. Angir du navnet på en hendelsesfunksjon som skriptet definerer, stopper skriptet med feilen `... is a Game Event function, and can't be manually called!`. Under [CVR Interactable](/cck/components/cvr-interactable) finner du utløserne som kan kjøre handlingen.

## Oppstartsrekkefølge [#startup-order]

1. Legg oppstartskoden på skriptets øverste nivå. Den kjører like før skriptet mottar sin første hendelse, vanligvis `Awake` når objektet blir aktivt. Plasser `require`-kall, konstanter og funksjonsdefinisjoner her.
2. Merk at `Awake` kjøres, deretter `OnEnable` og til slutt `Start`.
3. Håndter de løpende hendelsene. `Update`, `LateUpdate` og `FixedUpdate` kjøres for hvert bilde eller fysikksteg mens komponenten er aktivert. De øvrige hendelsene kommer etter hvert som de inntreffer.
4. Håndter avslutningen i `OnDisable` og `OnDestroy`, som kjøres når objektet deaktiveres eller innholdet fjernes fra minnet.

## Tidsgrenser [#time-limits]

| Kode | Grense |
| --- | --- |
| Kode på skriptets øverste nivå | 5 sekunder |
| Hvert hendelseskall, for eksempel én `Update` | 1 sekund |
| Hvert kall til `CallGlobalFunction` | 1 sekund |

Når koden overskrider tidsgrensen, stopper den med feilen `Method <name> took too long to execute.` (`RunScript` for kode på øverste nivå). Da gjelder reglene i neste avsnitt. Grensen gir god tid til vanlige skript. Du når den først ved en uendelig løkke eller en svært omfattende oppgave i ett bilde. Fordel store oppgaver over flere bilder.

## Feilhåndtering [#when-something-goes-wrong]

En Lua-feil i en hendelsesfunksjon stopper skriptet helt. Dette gjelder avviste kall, kall til en `nil`-verdi, `error(...)`, en mislykket `assert` og tidsavbrudd. Spillet logger `Script Runtime Exception (Deferred): ` etterfulgt av feilmeldingen og linjen, deaktiverer komponenten og slutter å kalle skriptet. Skript kan ikke fange opp feil, ettersom `pcall` og `xpcall` ikke er tilgjengelige. Skriptet forblir stoppet til innholdet lastes inn på nytt. Sett ut proppen på nytt, last inn avataren igjen eller gå inn i verdenen på nytt.

Ved feil i koden på øverste nivå logger spillet `Script Runtime Exception: ...`, eller `Syntax Error: ...` hvis tolken ikke kan lese koden. Etter en syntaksfeil kjører ingen del av skriptet. Ved en kjøretidsfeil stopper koden på øverste nivå ved linjen der feilen oppstår. Funksjoner definert ovenfor kan fortsatt kjøres som hendelsesfunksjoner, mens alt nedenfor mangler.

Spillerne får ingen melding når skriptet stopper. Feilen står i `Player.log` på en linje som begynner med `[Lua]`, og vises også i Lua-konsollen i spillets hovedmeny. Sjekk en av dem hvis skriptet tilsynelatende ikke gjør noe.

## Spillhendelser [#game]

### Spillerhendelser [#player-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` (argument: [Player](player-api#player)) | Når en annen spiller blir med i instansen. |
| `OnPlayerLeft(remotePlayer)` (argument: [Player](player-api#player)) | Når en annen spiller forlater instansen. |

### Avatarhendelser [#avatar-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` (argumenter: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Når spillet laster inn den lokale spillerens avatar. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` (argumenter: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Når spillet fjerner den lokale spillerens avatar. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` (argumenter: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Når spillet laster inn en annen spillers avatar. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` (argumenter: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Når spillet fjerner en annen spillers avatar. |

Disse fire hendelsene utløses bare for faktiske avatarer. En [Lookalike](/avatars/lookalikes) eller en erstatningsmodell som vises mens avataren lastes inn, eller når den er blokkert eller ikke kunne lastes inn på klienten din, utløser aldri hendelsene. Hvis avataren aldri lastes inn på klienten din, får du derfor ingen hendelse om at den er lastet inn. Før 2026.6.0 utløste også erstatningsmodellen for blokkerte avatarer og avatarer med innlastingsfeil disse hendelsene. En annen spillers avatar som skjules på grunn av avstanden eller grensen for antall synlige avatarer, regnes som innlastet til den har vært skjult i 60 sekunder (standardverdien). Deretter fjerner spillet den fra minnet og utløser `OnRemotePlayerAvatarClear`. Når avataren vises og er lastet inn igjen, utløser spillet `OnRemotePlayerAvatarLoaded` på nytt.

Når spillet venter på den første posituren og avatarinnstillingene fra spilleren som bruker en avatar på en annen klient, holder det avataren inaktiv og utløser først `OnRemotePlayerAvatarLoaded` når ventetiden er over. Hvis det kommer inn et fullstendig sett med synkroniserte parametere i ventetiden, sjekker spillet settet mot avatarens parameteroppsett før hendelsen og bruker det bare hvis oppsettet stemmer. Hendelsen bekrefter derfor ikke at parameterne er synkronisert.

### Instanshendelser [#instances-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnInstanceConnected()` | Når klienten kobler seg til en nettinstans. |
| `OnInstanceDisconnected()` | Når klienten kobler seg fra en nettinstans. |
| `OnInstanceConnectionLost()` | Når klienten mister forbindelsen til en nettinstans. |
| `OnInstanceConnectionRecovered()` | Når forbindelsen til instansen gjenopprettes. |

### Hendelser for propper [#spawnable-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)` (argumenter: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Når en prop settes ut. |
| `OnSpawnableDestroyed(spawnable, spawner)` (argumenter: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Når en prop slettes. |

### Hendelser ved bytte av VR-modus [#vr-mode-switch-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | Bildet før overgangen mellom skrivebordsmodus og VR begynner. Byttet kan fortsatt mislykkes. |
| `OnPostVRModeSwitch(switchingToXR : bool)` | Bildet etter et vellykket bytte. |
| `OnFailedVRModeSwitch(switchingToXR : bool)` | Bildet etter et mislykket bytte. |

## Unity [#unity]

Spillet videresender `MonoBehaviour`-meldingene fra Unity til skriptet under de samme navnene.

### Generelle hendelser [#general-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `Awake()` | Én gang når skriptinstansen lastes inn. |
| `Start()` | Én gang før første `Update`. |
| `Update()` | For hvert bilde. |
| `FixedUpdate()` | For hvert fysikksteg. |
| `LateUpdate()` | For hvert bilde, etter alle kall til `Update`. |
| `OnEnable()` | Når komponenten blir både aktivert og aktiv. |
| `OnDisable()` | Når komponenten deaktiveres. |
| `OnDestroy()` | Når komponenten destrueres, for eksempel når innholdet fjernes fra minnet. |

:::note
ChilloutVR setter frekvensen for fysikksteg ut fra hodesettets oppdateringsfrekvens i VR og ønsket bildefrekvens i skrivebordsmodus, innenfor intervallet 30 til 144 Hz. Spillet senker frekvensen når det tar lang tid å gjengi hvert bilde. `FixedUpdate` kjøres derfor med ulik frekvens hos ulike spillere. Multipliser med `UnityEngine.Time.fixedDeltaTime` fremfor å anta at tidssteget er konstant.
:::

### Hendelser med særskilt kjørerekkefølge [#special-execution-order-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnPostFixedUpdate()` | Som `FixedUpdate()`, men kjøres etter alle andre `FixedUpdate()`-kall i bildet. |
| `OnPostUpdate()` | Som `Update()`, men kjøres etter alle andre `Update()`-kall i bildet. |
| `OnPostLateUpdate()` | Som `LateUpdate()`, men kjøres etter alle andre `LateUpdate()`-kall i bildet. |

### Kollisjonshendelser [#collision-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnCollisionEnter(collision)` | Objektets collider eller Rigidbody-komponent kommer i kontakt med en annen. |
| `OnCollisionStay(collision)` | For hvert fysikksteg så lenge de er i kontakt. |
| `OnCollisionExit(collision)` | Når kontakten opphører. |
| `OnCollisionEnter2D(collision)` | Utgaven av `OnCollisionEnter` for 2D-fysikk. |
| `OnCollisionStay2D(collision)` | Utgaven av `OnCollisionStay` for 2D-fysikk. |
| `OnCollisionExit2D(collision)` | Utgaven av `OnCollisionExit` for 2D-fysikk. |
| `OnControllerColliderHit(hit)` | Kan ikke brukes fra Lua i gjeldende spillbuild. Spillet kan ikke sende treffdataene til Lua. Hvis du definerer funksjonen, stopper skriptet første gang en `CharacterController` på objektet treffer en collider. |

### Triggerhendelser [#trigger-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnTriggerEnter(other)` | En collider kommer inn i triggeren. |
| `OnTriggerStay(other)` | For hvert fysikksteg for hver collider som befinner seg inne i triggeren. |
| `OnTriggerExit(other)` | En collider forlater triggeren. |
| `OnTriggerEnter2D(collision)` | Utgaven av `OnTriggerEnter` for 2D-fysikk. |
| `OnTriggerStay2D(collision)` | Utgaven av `OnTriggerStay` for 2D-fysikk. |
| `OnTriggerExit2D(collision)` | Utgaven av `OnTriggerExit` for 2D-fysikk. |

### Musehendelser [#mouse-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnMouseDown()` | Museknappen trykkes ned med pekeren over collideren. |
| `OnMouseDrag()` | Museknappen holdes nede etter et trykk over collideren. |
| `OnMouseEnter()` | Musepekeren beveger seg inn over collideren. |
| `OnMouseExit()` | Musepekeren forlater collideren. |
| `OnMouseOver()` | For hvert bilde så lenge musepekeren er over collideren. |
| `OnMouseUp()` | Museknappen slippes. |
| `OnMouseUpAsButton()` | Museknappen slippes over samme collider som den ble trykket ned over. |

### Programhendelser [#application-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnApplicationQuit()` | Før spillet avsluttes. |
| `OnApplicationPause(pause)` | Spillet settes på pause eller fortsetter. |
| `OnApplicationFocus(focus)` | Spillvinduet får eller mister fokus. |

### Animator-hendelser [#animator-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnAnimatorMove()` | Når en `Animator` utfører en bevegelse. |
| `OnAnimatorIK(layerIndex)` | Når `Animator` setter opp IK. |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | Animator går inn i en tilstand med en `StateMachineCallbackSender` fra CCK som viser til dette skriptet. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | Animator går ut av den samme tilstanden. |

`StateMachineCallbackSender` finner mottakerskriptet via en sti relativt til Animator. På andre spilleres avatarer og propper andre har satt ut, videresender den bare callbacken hvis `localOnly` er slått av.

### Partikkelhendelser [#particle-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnParticleCollision(other)` | En partikkel treffer en collider. |
| `OnParticleSystemStopped()` | Alle partiklene i systemet har forsvunnet, og det opprettes ingen nye. |
| `OnParticleTrigger()` | Partikler oppfyller vilkårene i triggermodulen. |
| `OnParticleUpdateJobScheduled()` | Oppdateringsjobben for partikkelsystemet er planlagt. |

### Transform-hendelser [#transform-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnTransformParentChanged()` | Et direkte eller indirekte overordnet objekt i Transform-hierarkiet endres. |
| `OnTransformChildrenChanged()` | Listen over underordnede objekter endres. |
| `OnBeforeTransformParentChanged()` | Før det overordnede objektet endres. |

### Gjengivelseshendelser [#rendering-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnBecameVisible()` | Gjengivelseskomponenten blir synlig for minst ett kamera. |
| `OnBecameInvisible()` | Gjengivelseskomponenten er ikke lenger synlig for noe kamera. |
| `OnWillRenderObject()` | For hvert kamera som gjengir objektet. |
| `OnRenderObject()` | Etter at et kamera har gjengitt scenen. |
| `OnPreCull()` | Før et kamera velger bort objektene det ikke skal gjengi. |
| `OnPreRender()` | Før et kamera gjengir scenen. |
| `OnPostRender()` | Etter at et kamera er ferdig med gjengivelsen. |
| `OnRenderImage(source, destination)` | Etter at et kamera er ferdig med gjengivelsen, med kameraets kilde- og målrenderteksturer som argumenter. |
| `OnDrawRuntimeGizmos()` | Når spillet tegner gizmoer under kjøring. Tegnekall med [DebugAPI](./debug-api) fungerer bare i denne funksjonen. |

### Canvas-hendelser [#canvas-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnCanvasGroupChanged()` | `CanvasGroup` endres. |
| `OnRectTransformRemoved()` | `RectTransform` fjernes. |
| `OnRectTransformDimensionsChange()` | Størrelsen på `RectTransform` endres. |

### Leddhendelser [#joint-events]

| Hendelse | Beskrivelse |
| --- | --- |
| `OnJointBreak(breakForce)` | Et ledd på samme GameObject brister. |
| `OnJointBreak2D(joint)` | En `Joint2D`-komponent på samme GameObject brister. |
