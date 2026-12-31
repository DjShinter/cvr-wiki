---
title: "Hændelser"
description: "De funktioner, spillet kalder i et Lua-script i ChilloutVR: Unity-hændelser og spilhændelser, deres kørsel og tidsgrænser, og hvad der sker ved fejl."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "daa88b16b4de"
---

Definér en global funktion med hændelsens navn for at håndtere den. Spillet kalder så funktionen. Hændelserne er opdelt i to grupper. Unity-hændelser som `Start`, `Update` og kollisions- og triggercallbacks kommer fra selve komponenten `CVR Lua ClientBehaviour`. Spilhændelserne vedrører spillere, avatarer, props, forbindelsen til instansen og skift mellem VR og skrivebordstilstand.

```lua
function Start()
    print("Started on " .. name)
end

function OnPlayerJoined(player)
    print(player.Username .. " joined")
end
```

## Spillets registrering af hændelsesfunktioner [#how-the-game-finds-your-functions]

Spillet gennemgår scriptets globale funktioner én gang, lige efter at koden på scriptets øverste niveau er kørt. Spillet kalder kun de hændelsesfunktioner, der findes på det tidspunkt, så definér dem på filens øverste niveau. Funktioner, der først defineres, efter at koden på øverste niveau er kørt, f.eks. inde i `Start`, bliver aldrig kaldt som hændelsesfunktioner. Hændelsesfunktionerne skal være globale. Spillet kalder aldrig en `local function Update()`.

De fleste hændelsesfunktioner kører kun, mens komponenten er aktiv og slået til. `Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy` og `OnApplicationQuit` følger Unitys sædvanlige regler. Hvis et GameObject er inaktivt fra starten, kører scriptet på det slet ikke, heller ikke koden på øverste niveau, før objektet aktiveres første gang.

Mange Unity-hændelser medsender Unity-objekter, f.eks. typen `Collider` i `OnTriggerEnter` eller `Collision` i `OnCollisionEnter`. Indlæs det modul, typerne tilhører, normalt med `UnityEngine = require("UnityEngine")` øverst i scriptet, så funktionen kan modtage objekterne.

Scriptet begynder at modtage spilhændelser, når komponentens `Start` kører. Spillere, der allerede befinder sig i instansen på det tidspunkt, udløser ikke `OnPlayerJoined`. Læs derfor `PlayerAPI.RemotePlayers` i `Start`, hvis du har brug for alle spillerne.

Andre scripts kan ikke kalde scriptets hændelsesfunktioner via `CallGlobalFunction`. Forsøget stopper scriptet med en fejl som beskrevet under [Lua-komponenten](./lua-behaviour#methods).

En CVR Interactable i en verden eller prop kan også kalde scriptets funktioner. Tilføj en Lua Function Call-handling, træk GameObject med `CVR Lua ClientBehaviour` ind i feltet Lua Behaviour, og skriv funktionens navn i Global Function Name. Spillet kalder den globale funktion uden argumenter og med samme tidsgrænse på 1 sekund som for en hændelse. Et navn, som scriptet ikke har defineret, gør ingenting. Hvis navnet tilhører en af scriptets hændelsesfunktioner, stopper scriptet med fejlen `... is a Game Event function, and can't be manually called!`. [CVR Interactable](/cck/components/cvr-interactable) beskriver de triggere, der kan udføre handlingen.

## Startrækkefølge [#startup-order]

1. Koden på scriptets øverste niveau kører umiddelbart før den første hændelse, scriptet modtager (normalt `Awake`, når objektet bliver aktivt). Placér kald til `require`, konstanter og funktionsdefinitioner her.
2. Først kører `Awake`, derefter `OnEnable` og til sidst `Start`.
3. `Update`, `LateUpdate` og `FixedUpdate` kører pr. billede eller fysiktrin, mens komponenten er slået til. De øvrige hændelser modtages, efterhånden som de udløses.
4. `OnDisable` og `OnDestroy` kører, når objektet deaktiveres, eller spillet fjerner indholdet fra hukommelsen.

## Tidsgrænser [#time-limits]

| Kode | Tidsgrænse |
| --- | --- |
| Koden på scriptets øverste niveau | 5 sekunder |
| Hvert kald til en hændelsesfunktion, f.eks. ét kald til `Update` | 1 sekund |
| Hvert kald til `CallGlobalFunction` | 1 sekund |

Spillet afbryder koden, hvis den overskrider tidsgrænsen, med fejlen `Method <name> took too long to execute.` (`RunScript` for koden på øverste niveau). Reglerne i næste afsnit gælder derefter. Tidsgrænsen giver god plads til normale scripts. Den nås kun ved en uendelig løkke eller en meget stor opgave i ét billede. Fordel store opgaver over flere billeder.

## Fejl under kørsel [#when-something-goes-wrong]

En Lua-fejl i en hændelsesfunktion stopper scriptet helt. Det gælder afviste kald, kald til en `nil`-værdi, `error(...)`, en mislykket `assert` og overskridelser af tidsgrænsen. Spillet skriver `Script Runtime Exception (Deferred): ` efterfulgt af meddelelsen og linjenummeret i loggen, slår komponenten fra og foretager ingen flere kald til scriptet. Scripts kan ikke opfange fejl, fordi `pcall` og `xpcall` ikke er tilgængelige. Scriptet forbliver stoppet, indtil indholdet indlæses igen. Spawn proppen på ny, genindlæs avataren eller tilslut dig verdenen igen.

En fejl i koden på øverste niveau vises i loggen som `Script Runtime Exception: ...` eller som `Syntax Error: ...`, hvis koden har en syntaksfejl. Efter en syntaksfejl kører ingen del af scriptet. Ved en kørselsfejl stopper koden på øverste niveau på den pågældende linje. Funktionerne defineret ovenover kører stadig som hændelsesfunktioner, og det, der står nedenunder, findes ikke.

Spillerne ser ingen meddelelse, når scriptet stopper. Fejlen står i `Player.log` på en linje, der begynder med `[Lua]`, og i Lua-konsollen i spillets hovedmenu. Kontrollér en af dem, når et script tilsyneladende ikke gør noget.

## Spilhændelser [#game]

### Spillerhændelser [#player-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` (argumenter: [Player](player-api#player)) | Kaldes, når en anden spiller tilslutter sig instansen. |
| `OnPlayerLeft(remotePlayer)` (argumenter: [Player](player-api#player)) | Kaldes, når en anden spiller forlader instansen. |

### Avatarhændelser [#avatar-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` (argumenter: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Kaldes, når den lokale spillers avatar er indlæst. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` (argumenter: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Kaldes, når spillet fjerner den lokale spillers avatar. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` (argumenter: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Kaldes, når en anden spillers avatar er indlæst. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` (argumenter: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Kaldes, når spillet fjerner en anden spillers avatar. |

Disse fire hændelser udløses kun for rigtige avatarer. Den [Lookalike](/avatars/lookalikes) eller erstatningsfigur, der vises for en spiller, mens avataren indlæses, eller hvis den er blokeret eller ikke kunne indlæses på din klient, udløser aldrig hændelserne. Hvis en avatar aldrig indlæses på din klient, modtager scriptet derfor ingen hændelse om indlæsningen. Før 2026.6.0 udløste pladsholderen for en blokeret eller fejlslagen avatar også hændelserne. En anden spillers avatar, som skjules på grund af afstanden eller din grænse for antallet af viste avatarer, regnes som indlæst, indtil den har været skjult i 60 sekunder (standardværdien). Derefter fjerner spillet avataren fra hukommelsen og udløser `OnRemotePlayerAvatarClear`. Når avataren vises og er indlæst igen, udløses `OnRemotePlayerAvatarLoaded` på ny.

En anden spillers avatar forbliver inaktiv, mens spillet venter på spillerens første positur og avatarindstillinger. Først når ventetiden er ovre, udløses `OnRemotePlayerAvatarLoaded`. Hvis et komplet sæt synkroniserede parametre er modtaget i ventetiden, kontrollerer spillet inden hændelsen, om det passer til avatarens synkroniseringslayout. Spillet anvender kun parametrene, hvis sættet passer. Hændelsen fortæller derfor ikke i sig selv, om parametrene er blevet synkroniseret.

### Instanshændelser [#instances-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnInstanceConnected()` | Kaldes, når klienten opretter forbindelse til en onlineinstans. |
| `OnInstanceDisconnected()` | Kaldes, når klienten afbryder forbindelsen til en onlineinstans. |
| `OnInstanceConnectionLost()` | Kaldes, når klienten mister forbindelsen til en onlineinstans. |
| `OnInstanceConnectionRecovered()` | Kaldes, når forbindelsen til instansen genoprettes. |

### Prophændelser [#spawnable-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)` (argumenter: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Kaldes, når en prop spawnes. |
| `OnSpawnableDestroyed(spawnable, spawner)` (argumenter: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Kaldes, når en prop slettes. |

### Hændelser ved skift af VR-tilstand [#vr-mode-switch-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | Kaldes i billedet, før skiftet mellem skrivebordstilstand og VR begynder. Skiftet kan stadig mislykkes. |
| `OnPostVRModeSwitch(switchingToXR : bool)` | Kaldes i billedet, efter at skiftet er lykkedes. |
| `OnFailedVRModeSwitch(switchingToXR : bool)` | Kaldes i billedet, efter at skiftet er mislykkedes. |

## Unity [#unity]

Scriptet modtager Unitys `MonoBehaviour`-hændelser med deres oprindelige navne.

### Generelle hændelser [#general-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `Awake()` | Kaldes én gang, når scriptinstansen indlæses. |
| `Start()` | Kaldes én gang før den første `Update`. |
| `Update()` | Kaldes for hvert billede. |
| `FixedUpdate()` | Kaldes for hvert fysiktrin. |
| `LateUpdate()` | Kaldes for hvert billede efter alle kald til `Update`. |
| `OnEnable()` | Kaldes, når komponenten bliver aktiv og er slået til. |
| `OnDisable()` | Kaldes, når komponenten slås fra. |
| `OnDestroy()` | Kaldes, når komponenten destrueres, f.eks. når spillet fjerner indholdet fra hukommelsen. |

:::note
ChilloutVR fastlægger fysikfrekvensen ud fra headsettets opdateringsfrekvens i VR og den ønskede billedfrekvens i skrivebordstilstand. Frekvensen ligger mellem 30 Hz og 144 Hz, og spillet sænker den, når billederne tager længere tid at beregne. Derfor kører `FixedUpdate` med forskellig frekvens hos forskellige spillere. Gang med `UnityEngine.Time.fixedDeltaTime` i stedet for at regne med et fast tidsinterval.
:::

### Hændelser med særlig kørselsrækkefølge [#special-execution-order-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnPostFixedUpdate()` | Svarer til `FixedUpdate()`, men kører efter alle andre `FixedUpdate()` i billedet. |
| `OnPostUpdate()` | Svarer til `Update()`, men kører efter alle andre `Update()` i billedet. |
| `OnPostLateUpdate()` | Svarer til `LateUpdate()`, men kører efter alle andre `LateUpdate()` i billedet. |

### Kollisionshændelser [#collision-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnCollisionEnter(collision)` | En collider eller Rigidbody-komponent på objektet kommer i kontakt med en anden collider eller Rigidbody-komponent. |
| `OnCollisionStay(collision)` | Kaldes for hvert fysiktrin, så længe kontakten varer. |
| `OnCollisionExit(collision)` | Kontakten ophører. |
| `OnCollisionEnter2D(collision)` | 2D-udgaven af `OnCollisionEnter`. |
| `OnCollisionStay2D(collision)` | 2D-udgaven af `OnCollisionStay`. |
| `OnCollisionExit2D(collision)` | 2D-udgaven af `OnCollisionExit`. |
| `OnControllerColliderHit(hit)` | Kan ikke bruges fra Lua i det nuværende build af spillet. Spillet kan ikke overføre oplysningerne om sammenstødet til Lua. Hvis funktionen er defineret, stopper scriptet første gang en `CharacterController` på objektet rammer en collider. |

### Triggerhændelser [#trigger-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnTriggerEnter(other)` | En collider bevæger sig ind i triggeren. |
| `OnTriggerStay(other)` | Kaldes for hvert fysiktrin for hver collider inden for triggeren. |
| `OnTriggerExit(other)` | En collider forlader triggeren. |
| `OnTriggerEnter2D(collision)` | 2D-udgaven af `OnTriggerEnter`. |
| `OnTriggerStay2D(collision)` | 2D-udgaven af `OnTriggerStay`. |
| `OnTriggerExit2D(collision)` | 2D-udgaven af `OnTriggerExit`. |

### Musehændelser [#mouse-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnMouseDown()` | Spilleren trykker på museknappen med markøren over collideren. |
| `OnMouseDrag()` | Spilleren holder museknappen nede efter et tryk over collideren. |
| `OnMouseEnter()` | Markøren bevæger sig ind over collideren. |
| `OnMouseExit()` | Markøren bevæger sig væk fra collideren. |
| `OnMouseOver()` | Kaldes for hvert billede, mens markøren er over collideren. |
| `OnMouseUp()` | Spilleren slipper museknappen. |
| `OnMouseUpAsButton()` | Spilleren slipper museknappen med markøren over samme collider som ved trykket. |

### Programhændelser [#application-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnApplicationQuit()` | Kaldes, før spillet afsluttes. |
| `OnApplicationPause(pause)` | Spillet sættes på pause eller genoptages. |
| `OnApplicationFocus(focus)` | Spillets vindue får eller mister fokus. |

### Animator-hændelser [#animator-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnAnimatorMove()` | Kaldes, når en `Animator` opdaterer bevægelsen. |
| `OnAnimatorIK(layerIndex)` | Kaldes, når `Animator` sætter IK op. |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | Animator-komponenten går ind i en tilstand med en `StateMachineCallbackSender` fra CCK, der peger på dette script. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | Animator-komponenten forlader den tilstand. |

`StateMachineCallbackSender` finder det modtagende script via en sti relativt til Animator-komponenten. På andre spilleres avatarer eller props, som andre spillere har spawnet, videresender den kun callbacken, hvis indstillingen `localOnly` er slået fra.

### Partikelhændelser [#particle-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnParticleCollision(other)` | En partikel rammer en collider. |
| `OnParticleSystemStopped()` | Alle partikler i systemet er udløbet, og der dannes ikke flere. |
| `OnParticleTrigger()` | Partikler opfylder betingelserne i modulet Trigger. |
| `OnParticleUpdateJobScheduled()` | Partikelsystemets opdateringsjob er planlagt. |

### Transform-hændelser [#transform-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnTransformParentChanged()` | Et direkte eller indirekte overordnet objekt til transformen ændres. |
| `OnTransformChildrenChanged()` | Listen over underobjekter ændres. |
| `OnBeforeTransformParentChanged()` | Kaldes, før det overordnede objekt ændres. |

### Renderingshændelser [#rendering-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnBecameVisible()` | Rendereren bliver synlig for et kamera. |
| `OnBecameInvisible()` | Rendereren er ikke længere synlig for noget kamera. |
| `OnWillRenderObject()` | Kaldes for hvert kamera, der renderer objektet. |
| `OnRenderObject()` | Kaldes, efter at et kamera har renderet scenen. |
| `OnPreCull()` | Kaldes, før et kamera frasorterer de dele af scenen, det ikke skal rendere. |
| `OnPreRender()` | Kaldes, før et kamera renderer scenen. |
| `OnPostRender()` | Kaldes, når et kamera er færdigt med renderingen. |
| `OnRenderImage(source, destination)` | Kaldes, når et kamera er færdigt med renderingen, og medsender kameraets kilde- og målrenderteksturer. |
| `OnDrawRuntimeGizmos()` | Kaldes, når spillet tegner gizmoer under kørsel. Tegnekald via [DebugAPI](./debug-api) virker kun her. |

### Canvas-hændelser [#canvas-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnCanvasGroupChanged()` | Der sker ændringer i `CanvasGroup`. |
| `OnRectTransformRemoved()` | `RectTransform` fjernes. |
| `OnRectTransformDimensionsChange()` | Størrelsen på `RectTransform` ændres. |

### Ledhændelser [#joint-events]

| Hændelse | Beskrivelse |
| --- | --- |
| `OnJointBreak(breakForce)` | Et led på samme GameObject knækker. |
| `OnJointBreak2D(joint)` | Et led af typen `Joint2D` på samme GameObject knækker. |
