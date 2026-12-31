---
title: "Händelser"
description: "Funktionerna som spelet anropar i ett Lua-skript i ChilloutVR: Unity-händelser och spelhändelser, när de körs, deras tidsgränser och vad som händer vid fel."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "daa88b16b4de"
---

En händelse hanteras genom att en global funktion med händelsens namn definieras i skriptet. Spelet anropar sedan funktionen när händelsen inträffar. Händelserna delas in i två grupper: Unity-händelser som `Start`, `Update` samt återanrop vid kollisioner och utlösare från själva komponenten `CVR Lua ClientBehaviour`, och spelhändelser för spelare, avatarer, props, instansanslutningen och byten av VR-läge.

```lua
function Start()
    print("Started on " .. name)
end

function OnPlayerJoined(player)
    print(player.Username .. " joined")
end
```

## Registrering av händelsefunktioner [#how-the-game-finds-your-functions]

Spelet letar efter globala funktioner i skriptet en enda gång, direkt efter att koden på skriptets toppnivå har körts. Bara de händelsefunktioner som finns vid det tillfället anropas, så definiera dem på filens toppnivå. En händelsefunktion som ännu inte finns när koden på toppnivån har körts färdigt, till exempel en funktion som definieras inuti `Start`, anropas aldrig. Händelsefunktionerna måste vara globala. En `local function Update()` anropas aldrig.

De flesta händelser körs bara när komponenten är aktiv och aktiverad. `Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy` och `OnApplicationQuit` följer Unitys vanliga regler. Om ett GameObject är inaktivt från början körs dess skript inte alls, inte ens koden på toppnivån, förrän objektet aktiveras för första gången.

Många Unity-händelser skickar med Unity-objekt, till exempel `Collider` i `OnTriggerEnter` eller `Collision` i `OnCollisionEnter`. Läs in modulen som innehåller typerna, vanligtvis med `UnityEngine = require("UnityEngine")` i början av skriptet, så att objekten kan skickas till funktionen.

Skriptet börjar ta emot spelhändelser när komponentens `Start` körs. Spelare som redan finns i instansen vid det tillfället utlöser inte `OnPlayerJoined`. Läs därför `PlayerAPI.RemotePlayers` i `Start` om skriptet behöver uppgifter om alla spelare.

Andra skript kan inte anropa skriptets händelsefunktioner via `CallGlobalFunction`. Ett sådant försök stoppar skriptet med ett fel, se [Lua Behaviour](./lua-behaviour#methods).

Även en CVR Interactable i en värld eller prop kan anropa skriptets funktioner. Lägg till en åtgärd av typen Lua Function Call, dra det GameObject som har komponenten `CVR Lua ClientBehaviour` till fältet Lua Behaviour och skriv funktionens namn i Global Function Name. Spelet anropar den globala funktionen utan argument och med samma tidsgräns på 1 sekund som för en händelse. Om namnet inte finns i skriptet händer ingenting. Om namnet avser en händelsefunktion som skriptet definierar stoppas skriptet med felet `... is a Game Event function, and can't be manually called!`. På sidan [CVR Interactable](/cck/components/cvr-interactable) finns de utlösare som kan köra åtgärden.

## Startordning [#startup-order]

1. Lägg kod som ska köras precis före skriptets första händelse (vanligtvis `Awake`, när objektet blir aktivt) på skriptets toppnivå. Placera anrop till `require`, konstanter och funktionsdefinitioner här.
2. Därefter körs `Awake`, följt av `OnEnable` och sedan `Start`.
3. `Update`, `LateUpdate` och `FixedUpdate` körs varje bildruta respektive fysiksteg så länge komponenten är aktiverad. Övriga händelser skickas när de inträffar.
4. `OnDisable` och `OnDestroy` körs när objektet inaktiveras eller innehållet tas ur minnet.

## Tidsgränser [#time-limits]

| Kod | Gräns |
| --- | --- |
| Koden på skriptets toppnivå | 5 sekunder |
| Varje händelseanrop, till exempel ett `Update` | 1 sekund |
| Varje anrop till `CallGlobalFunction` | 1 sekund |

Kod som överskrider tidsgränsen stoppas med felet `Method <name> took too long to execute.` (`RunScript` för koden på toppnivån), och reglerna i nästa avsnitt gäller. Tidsgränsen är väl tilltagen för vanliga skript och nås bara vid en oändlig loop eller en mycket omfattande beräkning i en enda bildruta. Fördela stora arbetsuppgifter över flera bildrutor.

## Felhantering [#when-something-goes-wrong]

Ett Lua-fel inuti en händelse stoppar skriptet helt. Det gäller även nekade anrop, anrop av ett `nil`-värde, `error(...)`, en misslyckad `assert` och en överskriden tidsgräns. Spelet loggar `Script Runtime Exception (Deferred): ` följt av felmeddelandet och radnumret, inaktiverar komponenten och gör inga fler anrop till skriptet. Skript kan inte fånga fel eftersom `pcall` och `xpcall` saknas. Skriptet förblir stoppat tills innehållet läses in igen. Spawna propen på nytt, läs in avataren på nytt eller anslut till världen igen.

Ett fel i koden på toppnivån loggas som `Script Runtime Exception: ...`, eller `Syntax Error: ...` om koden inte går att tolka. Efter ett syntaxfel körs ingenting i skriptet. Vid ett körfel avbryts koden på toppnivån på den aktuella raden. Funktioner som definierats ovanför raden körs fortfarande som händelser, medan ingenting nedanför raden finns tillgängligt.

Spelarna ser inget meddelande när skriptet stoppas. Felet finns i `Player.log` på en rad som börjar med `[Lua]` och i Lua-konsolen i spelets huvudmeny. Kontrollera någon av dem om ett skript verkar vara utan verkan.

## Spelhändelser [#game]

### Spelarhändelser [#player-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` (argument: [Player](player-api#player)) | Anropas när en annan spelare ansluter till instansen. |
| `OnPlayerLeft(remotePlayer)` (argument: [Player](player-api#player)) | Anropas när en annan spelare lämnar instansen. |

### Avatarhändelser [#avatar-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` (argument: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Anropas när den lokala spelarens avatar läses in. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` (argument: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Anropas när den lokala spelarens avatar tas bort. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` (argument: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Anropas när en annan spelares avatar läses in. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` (argument: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Anropas när en annan spelares avatar tas bort. |

De fyra händelserna utlöses bara för riktiga avatarer. Händelserna utlöses aldrig av den [Lookalike](/avatars/lookalikes) eller reservfigur som visas medan spelarens avatar läses in eller när avataren blockeras eller inte går att läsa in på den lokala klienten. En avatar som aldrig läses in på klienten utlöser därför aldrig någon inläsningshändelse där. Före 2026.6.0 utlöstes händelserna även av platshållaren för en blockerad avatar eller en avatar vars inläsning misslyckades. En annan spelares avatar som döljs på grund av avståndet eller den lokala gränsen för antalet synliga avatarer räknas som inläst tills den har varit dold i 60 sekunder (standardvärdet). Då tar spelet avataren ur minnet och `OnRemotePlayerAvatarClear` utlöses. När avataren visas och har lästs in på nytt utlöses `OnRemotePlayerAvatarLoaded` igen.

En annan spelares avatar som väntar på spelarens första pose och avatarinställningar förblir inaktiv under väntetiden. `OnRemotePlayerAvatarLoaded` utlöses först när väntan är över. Om en fullständig uppsättning synkroniserade parametrar kommer in under väntetiden kontrolleras den mot avatarens layout innan händelsen körs, och parametrarna tillämpas bara om layouten stämmer. Händelsen bekräftar därför inte att parametrarna har synkroniserats.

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
| `OnSpawnableCreated(spawnable, spawner)` (argument: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Anropas när en prop spawnas. |
| `OnSpawnableDestroyed(spawnable, spawner)` (argument: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Anropas när en prop tas bort. |

### Händelser vid byte av VR-läge [#vr-mode-switch-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | Anropas i bildrutan innan bytet mellan skrivbordsläge och VR påbörjas. Bytet kan fortfarande misslyckas. |
| `OnPostVRModeSwitch(switchingToXR : bool)` | Anropas i bildrutan efter ett lyckat byte. |
| `OnFailedVRModeSwitch(switchingToXR : bool)` | Anropas i bildrutan efter ett misslyckat byte. |

## Unity-händelser [#unity]

Följande meddelanden från Unitys `MonoBehaviour` vidarebefordras till skriptet under samma namn.

### Allmänna händelser [#general-events]

| Händelse | Beskrivning |
| --- | --- |
| `Awake()` | Anropas en gång när skriptinstansen läses in. |
| `Start()` | Anropas en gång före det första anropet till `Update`. |
| `Update()` | Anropas varje bildruta. |
| `FixedUpdate()` | Anropas varje fysiksteg. |
| `LateUpdate()` | Anropas varje bildruta efter alla anrop till `Update`. |
| `OnEnable()` | Anropas när komponenten blir aktiverad och aktiv. |
| `OnDisable()` | Anropas när komponenten inaktiveras. |
| `OnDestroy()` | Anropas när komponenten förstörs, till exempel när innehållet tas ur minnet. |

:::note
ChilloutVR ställer in fysikens uppdateringsfrekvens utifrån headsetets uppdateringsfrekvens i VR och den eftersträvade bildfrekvensen i skrivbordsläge, mellan 30 och 144 Hz, och sänker den när bildrutorna tar längre tid att rendera. `FixedUpdate` körs därför olika ofta för olika spelare. Multiplicera med `UnityEngine.Time.fixedDeltaTime` i stället för att utgå från ett fysiksteg med fast längd.
:::

### Händelser med särskild körordning [#special-execution-order-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnPostFixedUpdate()` | Motsvarar `FixedUpdate()`, men körs efter alla andra anrop till `FixedUpdate()` i bildrutan. |
| `OnPostUpdate()` | Motsvarar `Update()`, men körs efter alla andra anrop till `Update()` i bildrutan. |
| `OnPostLateUpdate()` | Motsvarar `LateUpdate()`, men körs efter alla andra anrop till `LateUpdate()` i bildrutan. |

### Kollisionshändelser [#collision-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnCollisionEnter(collision)` | Objektets collider eller fysikkropp kommer i kontakt med en annan. |
| `OnCollisionStay(collision)` | Anropas varje fysiksteg så länge kontakten består. |
| `OnCollisionExit(collision)` | Kontakten upphör. |
| `OnCollisionEnter2D(collision)` | Motsvarar `OnCollisionEnter` för 2D-fysik. |
| `OnCollisionStay2D(collision)` | Motsvarar `OnCollisionStay` för 2D-fysik. |
| `OnCollisionExit2D(collision)` | Motsvarar `OnCollisionExit` för 2D-fysik. |
| `OnControllerColliderHit(hit)` | Kan inte användas från Lua i den aktuella spelbuilden. Spelet kan inte skicka information om träffen till Lua. Om funktionen definieras stoppas skriptet därför första gången en `CharacterController` på objektet träffar en collider. |

### Utlösarhändelser [#trigger-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnTriggerEnter(other)` | En collider kommer in i utlösaren. |
| `OnTriggerStay(other)` | Anropas varje fysiksteg för varje collider inuti utlösaren. |
| `OnTriggerExit(other)` | En collider lämnar utlösaren. |
| `OnTriggerEnter2D(collision)` | Motsvarar `OnTriggerEnter` för 2D-fysik. |
| `OnTriggerStay2D(collision)` | Motsvarar `OnTriggerStay` för 2D-fysik. |
| `OnTriggerExit2D(collision)` | Motsvarar `OnTriggerExit` för 2D-fysik. |

### Mushändelser [#mouse-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnMouseDown()` | Musknappen trycks ned med pekaren över collidern. |
| `OnMouseDrag()` | Musknappen hålls ned efter att ha tryckts ned över collidern. |
| `OnMouseEnter()` | Pekaren hamnar över collidern. |
| `OnMouseExit()` | Pekaren lämnar collidern. |
| `OnMouseOver()` | Anropas varje bildruta medan pekaren befinner sig över collidern. |
| `OnMouseUp()` | Musknappen släpps. |
| `OnMouseUpAsButton()` | Musknappen släpps med pekaren över samma collider som när knappen trycktes ned. |

### Programhändelser [#application-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnApplicationQuit()` | Anropas innan spelet stängs. |
| `OnApplicationPause(pause)` | Spelet pausas eller återupptas. |
| `OnApplicationFocus(focus)` | Spelfönstret får eller förlorar fokus. |

### Animator-händelser [#animator-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnAnimatorMove()` | Anropas när en `Animator` bearbetar rörelse. |
| `OnAnimatorIK(layerIndex)` | Anropas när `Animator` ställer in IK. |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | Animator-komponenten går in i ett tillstånd med CCK-beteendet `StateMachineCallbackSender` som pekar på det här skriptet. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | Animator-komponenten lämnar det tillståndet. |

`StateMachineCallbackSender` hittar mottagarskriptet via en sökväg relativt Animator-komponenten. På andra spelares avatarer och på props som en annan spelare har spawnat vidarebefordras återanropet bara när alternativet `localOnly` är avstängt.

### Partikelhändelser [#particle-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnParticleCollision(other)` | En partikel träffar en collider. |
| `OnParticleSystemStopped()` | Alla partiklar i systemet har försvunnit och inga nya kommer att skapas. |
| `OnParticleTrigger()` | Partiklar uppfyller villkoren i modulen Triggers. |
| `OnParticleUpdateJobScheduled()` | Partikelsystemets uppdateringsjobb har schemalagts. |

### Transform-händelser [#transform-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnTransformParentChanged()` | Ett direkt eller indirekt föräldraobjekt till Transform-komponenten ändras. |
| `OnTransformChildrenChanged()` | Listan över barnobjekt ändras. |
| `OnBeforeTransformParentChanged()` | Anropas innan föräldraobjektet ändras. |

### Renderingshändelser [#rendering-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnBecameVisible()` | Renderaren blir synlig i minst en kamera. |
| `OnBecameInvisible()` | Renderaren är inte längre synlig i någon kamera. |
| `OnWillRenderObject()` | Anropas för varje kamera som renderar objektet. |
| `OnRenderObject()` | Anropas efter att en kamera har renderat scenen. |
| `OnPreCull()` | Anropas innan en kamera gallrar bort objekt som inte ska renderas. |
| `OnPreRender()` | Anropas innan en kamera renderar scenen. |
| `OnPostRender()` | Anropas efter att en kamera har renderat färdigt. |
| `OnRenderImage(source, destination)` | Anropas efter att en kamera har renderat färdigt, med kamerans renderingstexturer för källa och mål. |
| `OnDrawRuntimeGizmos()` | Anropas när spelet ritar gizmos vid körtid. Ritanrop via [DebugAPI](./debug-api) fungerar bara under den här händelsen. |

### Canvas-händelser [#canvas-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnCanvasGroupChanged()` | `CanvasGroup` ändras. |
| `OnRectTransformRemoved()` | `RectTransform` tas bort. |
| `OnRectTransformDimensionsChange()` | Storleken på `RectTransform` ändras. |

### Ledhändelser [#joint-events]

| Händelse | Beskrivning |
| --- | --- |
| `OnJointBreak(breakForce)` | En led på samma GameObject brister. |
| `OnJointBreak2D(joint)` | En `Joint2D` på samma GameObject brister. |
