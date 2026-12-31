---
title: "StateMachineCallbackSender"
description: "En tilstandsatferd som videresender hendelser ved inngang til og utgang fra en Animator-tilstand til en CVR Interactable eller et Lua-skript via en relativ sti fra Animator."
tags: [cck, animator, state-behaviours, interactable, lua]
source: "ABI.CCK.Components.StateMachineCallbackSender (Assembly-CSharp.dll)"
sourceHash: "2a08e3e5b993"
---

Med StateMachineCallbackSender kan en Animator-tilstand utløse logikk utenfor Animator. Når Animator går inn i eller ut av tilstanden, varsler tilstandsatferden en mottaker under Animator-komponenten, enten en [CVR Interactable](/cck/components/cvr-interactable) eller et Lua-skript. Dermed kan du utløse handlinger i CVR Interactable eller kjøre Lua-kode på bestemte tidspunkter i en animasjon, for eksempel når en dør er helt åpen eller en tilstand med et tidsur tar slutt.

## Felt [#fields]

| Navn | Type | Standardverdi | Beskrivelse |
| --- | --- | --- | --- |
| `localOnly` | `bool` | `true` | Videresender ikke kallet på andre spilleres avatarkopier eller på propper som du ikke har satt ut. Se [Synkroniseringsregler](#sync-rules). |
| `receiverPath` | `string` | tom | Sti fra Animator-komponentens GameObject til mottakeren, som slås opp med `Transform.Find`. |

Ved siden av stien i Inspector er det et objektfelt. Når du drar mottakerobjektet inn i feltet, fyller CCK automatisk inn den relative stien. Siden stien er relativ, fungerer den også når flere objekter bruker samme kontroller.

## Mottakere [#receivers]

Mottakeren må være en av de to CCK-komponentene nedenfor. Spillet fjerner en egendefinert `MonoBehaviour` når innholdet lastes inn, og WASM-skript i skriptbuilden mottar ingen hendelser fra tilstandsmaskinen. Hvis et verdensskript eller propskript skal reagere på en tilstand, kan det sjekke tilstanden i `Update` med `Animator.GetCurrentAnimatorStateInfo`. Du kan også la en [Animator Driver](/cck/state-behaviours/animator-driver) sette en parameter som skriptet leser med `GetBool` eller `GetFloat`.

| Mottaker | Virkemåte |
| --- | --- |
| [CVR Interactable](/cck/components/cvr-interactable) | Handlinger med utløseren On State Machine Enter eller On State Machine Exit kjører. Feltet State Tag for handlingen filtrerer etter tilstandens tagg. La feltet stå tomt for å reagere på alle tilstander. |
| [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) | Skriptets hendelsesfunksjon `OnStateMachineEnter(animator, stateInfo, layerIndex)` eller `OnStateMachineExit(...)` kalles. Se [Lua-hendelser](/lua/api/events). |

Senderen velger den første mottakerkomponenten på målobjektet.

## Inngang og utgang [#enter-and-exit]

Senderen finner mottakeren én gang, første gang Animator går inn i eller ut av tilstanden. Hvis den ikke finner en CVR Interactable- eller CVR Lua Client Behaviour-komponent på `receiverPath` da, videresender den ingen flere hendelser for denne Animator-komponenten og prøver heller ikke å finne mottakeren på nytt. Pass derfor på at mottakeren finnes før tilstanden kjører første gang. Mottakeren kan være inaktiv. Alle senere hendelser ved inngang og utgang går til den samme mottakeren.

## Synkroniseringsregler [#sync-rules]

Senderen videresender kall lokalt på hver klient og sender selv ingenting over nettverket. Hvilke klienter som videresender kallene, avhenger av typen Animator-komponent (se [Atferd for Animator-tilstander](/cck/state-behaviours/)) og om Local Only er på.

| Animator | Local Only på (standard) | Local Only av |
| --- | --- | --- |
| Hovedanimatoren på din egen avatar | videresender | videresender |
| Hovedanimatoren på en annen spillers avatar | hopper over | videresender |
| Animator på en prop, hos spilleren som satte den ut | videresender | videresender |
| Animator på en prop, på alle andre klienter | hopper over | videresender |
| Animator i verdener og sekundære Animator-komponenter på avatarer | videresender | videresender |

Alt som skal nå andre spillere, må mottakeren synkronisere over nettverket. Handlinger i CVR Interactable på propper kjører alltid lokalt, så hvis alle skal se resultatet på en prop, bør du styre en synkronisert verdi. CVR Interactable-komponenter i verdener kan bruke de nettverkssynkroniserte kjøretypene som er beskrevet på siden om CVR Interactable.

## Avatarer, propper og verdener [#avatars-props-and-worlds]

| Innhold | Støtte |
| --- | --- |
| Avatarer | Med et Lua-skript som mottaker. CVR Interactable er ikke tillatt på avatarer, og spillet fjerner komponenten. |
| Propper | Ja, med begge typer mottakere. Handlinger i CVR Interactable kjører lokalt. |
| Verdener | Ja, med begge typer mottakere. Local Only har ingen virkning på Animator-komponenter i verdener. |
