---
title: "StateMachineCallbackSender"
description: "Tillståndsbeteende som vidarebefordrar inträde i och utträde ur Animator-tillstånd till en CVR Interactable-komponent eller ett Lua-skript som hittas via en sökväg relativ till Animator."
tags: [cck, animator, state-behaviours, interactable, lua]
source: "ABI.CCK.Components.StateMachineCallbackSender (Assembly-CSharp.dll)"
sourceHash: "2a08e3e5b993"
---

Med StateMachineCallbackSender kan ett Animator-tillstånd utlösa logik utanför Animator. När tillståndet nås eller lämnas aviseras en mottagare under Animator-komponenten, antingen en [CVR Interactable](/cck/components/cvr-interactable)-komponent eller ett Lua-skript. På så sätt kan åtgärder i interaktiva objekt eller Lua-kod köras vid en viss punkt i animationen, exempelvis när en dörr har öppnats helt eller ett tillstånd för tidtagning upphör.

## Fält [#fields]

| Namn | Typ | Standardvärde | Beskrivning |
| --- | --- | --- | --- |
| `localOnly` | `bool` | `true` | Hoppar över återanrop på andra klienters kopior av en avatar och på props som en annan spelare har spawnat. Se [Synkroniseringsregler](#sync-rules). |
| `receiverPath` | `string` | tom | Sökväg från Animator-komponentens GameObject till mottagaren, som söks upp med `Transform.Find`. |

I Inspector finns ett objektfält bredvid sökvägen. När mottagarobjektet dras dit fyller CCK automatiskt i den relativa sökvägen. Eftersom sökvägen är relativ fungerar den oavsett hur kontrollern delas mellan olika objekt.

## Mottagare [#receivers]

Mottagaren måste vara en av de två CCK-komponenterna nedan. Ett egenskrivet `MonoBehaviour` tas bort när innehållet läses in, och ett WASM-skript i builden med skriptstöd får ingen händelse från tillståndsmaskinen. För att ett världs- eller propskript ska kunna reagera på ett tillstånd kan skriptet kontrollera tillståndet i `Update` med `Animator.GetCurrentAnimatorStateInfo`. Ett annat sätt är att låta en [Animator Driver](/cck/state-behaviours/animator-driver) sätta en parameter som skriptet läser med `GetBool` eller `GetFloat`.

| Mottagare | Beteende |
| --- | --- |
| [CVR Interactable](/cck/components/cvr-interactable) | Åtgärder med utlösaren On State Machine Enter eller On State Machine Exit körs. Fältet State Tag för åtgärden filtrerar utifrån tillståndets tagg. Lämnas fältet tomt reagerar åtgärden på alla tillstånd. |
| [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) | Skriptets händelsefunktion `OnStateMachineEnter(animator, stateInfo, layerIndex)` eller `OnStateMachineExit(...)` anropas. Se [Lua-händelser](/lua/api/events). |

Avsändaren använder den första mottagarkomponent som hittas på målobjektet.

## Inträde och utträde [#enter-and-exit]

Avsändaren söker upp mottagaren en enda gång, när tillståndet nås eller lämnas för första gången. Om det då saknas en CVR Interactable- eller CVR Lua Client Behaviour-komponent på sökvägen `receiverPath` skickas inga fler återanrop från den aktuella Animator-komponenten och ingen ny sökning görs. Mottagaren måste därför finnas redan när tillståndet körs första gången, men den får vara inaktiv. Därefter går alla inträdes- och utträdeshändelser till samma mottagare.

## Synkroniseringsregler [#sync-rules]

Avsändaren vidarebefordrar anrop separat på varje klient och skickar själv ingenting över nätverket. Om en klient vidarebefordrar anropet beror på typen av Animator-komponent (se [Tillståndsbeteenden](/cck/state-behaviours/)) och inställningen Local Only.

| Animator | Local Only på (standard) | Local Only av |
| --- | --- | --- |
| Den egna avatarens huvudsakliga Animator-komponent | vidarebefordras | vidarebefordras |
| Huvudsaklig Animator-komponent på en annan spelares avatar | hoppas över | vidarebefordras |
| Animator på en prop, klienten som spawnade den | vidarebefordras | vidarebefordras |
| Animator på en prop, alla övriga klienter | hoppas över | vidarebefordras |
| Animator-komponenter i världar och underordnade Animator-komponenter på avatarer | vidarebefordras | vidarebefordras |

Mottagaren måste sköta synkroniseringen av allt som ska nå andra spelare. Åtgärder i interaktiva objekt på props körs alltid lokalt utan nätverkssynkronisering. För att alla spelare ska se resultatet behöver propen därför styra ett synkroniserat värde. Interaktiva objekt i världar kan använda de nätverkssynkroniserade körningstyper som anges på sidan om CVR Interactable.

## Avatarer, props och världar [#avatars-props-and-worlds]

| Innehåll | Stöd |
| --- | --- |
| Avatarer | Med ett Lua-skript som mottagare. Komponenten CVR Interactable är inte tillåten på avatarer och tas bort av spelet. |
| Props | Ja, med båda typerna av mottagare. Åtgärder i interaktiva objekt körs lokalt. |
| Världar | Ja, med båda typerna av mottagare. Local Only har ingen effekt på Animator-komponenter i världar. |
