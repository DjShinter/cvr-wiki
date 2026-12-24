---
title: "StateMachineCallbackSender"
description: "Tilstandsatferd som videresender inngang til og utgang fra en Animator-tilstand til en CVR Interactable eller et Lua-skript via en relativ sti fra Animator."
tags: [cck, animator, state-behaviours, interactable, lua]
source: "ABI.CCK.Components.StateMachineCallbackSender (Assembly-CSharp.dll)"
sourceHash: "45e4d01e23eb"
---

StateMachineCallbackSender lar en Animator-tilstand utløse logikk utenfor Animator. Ved inngang til eller utgang fra tilstanden kaller den `OnStateMachineEnter` eller `OnStateMachineExit` på et mottakerobjekt under Animator. Bruk den til å kjøre handlinger i en CVR Interactable eller Lua-kode på et bestemt tidspunkt i en animasjon, for eksempel når en dør er ferdig med å åpne seg eller en tidtakertilstand slutter.

## Felt [#fields]

| Navn | Type | Standardverdi | Beskrivelse |
| --- | --- | --- | --- |
| `localOnly` | `bool` | `true` | Hopper over kallet på andre spilleres avatarkopier og på propper du ikke har satt ut. Se [Synkroniseringsregler](#sync-rules). |
| `receiverPath` | `string` | tom | Stien fra Animator-komponentens GameObject til mottakeren. Senderen slår den opp med `Transform.Find`. |

Inspector har et objektfelt ved siden av stien. Dra mottakerobjektet inn i feltet, så fyller CCK inn den relative stien. Stien fortsetter å virke uavhengig av hvordan objektene deler kontrolleren.

## Mottakere [#receivers]

En mottaker er en komponent som implementerer `ABI.CCK.Components.IStateMachineCallbackReceiver`.

```csharp
public interface IStateMachineCallbackReceiver
{
    void OnStateMachineEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex);
    void OnStateMachineExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex);
}
```

To komponenter implementerer grensesnittet.

| Mottaker | Virkemåte |
| --- | --- |
| [CVR Interactable](/cck/components/cvr-interactable) | Handlinger med utløseren On State Machine Enter eller On State Machine Exit kjører. Handlingens State Tag filtrerer på tilstandens tagg. La feltet stå tomt for å reagere på alle tilstander. |
| [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) | Senderen kaller hendelsesfunksjonen `OnStateMachineEnter(animator, stateInfo, layerIndex)` eller `OnStateMachineExit(...)` i skriptet. Se [Lua-hendelser](/lua/api/events). |

Senderen bruker den første mottakerkomponenten den finner på målobjektet.

## Inngang og utgang [#enter-and-exit]

Senderen slår opp mottakeren én gang, ved første inngang til eller utgang fra tilstanden. Hvis ingen komponent på `receiverPath` da implementerer grensesnittet, sender den ingen flere kall for den Animator-komponenten og gjør ingen nye oppslag. Sørg for at mottakeren finnes før tilstanden kjører første gang. Mottakeren kan være inaktiv. Etter oppslaget kaller senderen `OnStateMachineEnter` ved hver inngang og `OnStateMachineExit` ved hver utgang på samme mottaker.

## Synkroniseringsregler [#sync-rules]

Senderen videresender kall på hver klient for seg og sender ingen data over nettverket selv. Om klienten videresender kallet, avhenger av typen Animator (se [Atferd for Animator-tilstander](/cck/state-behaviours/)) og innstillingen Local Only.

| Animator | Local Only på (standard) | Local Only av |
| --- | --- | --- |
| Hovedanimatoren på din egen avatar | videresender | videresender |
| Hovedanimatoren på en annen spillers avatar | hopper over | videresender |
| Animator på en prop, på klienten til spilleren som satte den ut | videresender | videresender |
| Animator på en prop, på de øvrige klientene | hopper over | videresender |
| Animator i verdenen og sekundære Animator-komponenter på avatarer | videresender | videresender |

Mottakeren må synkronisere det som skal nå andre spillere. Handlinger i CVR Interactable på propper kjører alltid lokalt. Bruk derfor en synkronisert verdi hvis alle skal se resultatet på en prop. CVR Interactable i verdener kan bruke de nettverkssynkroniserte kjøretypene som står på CVR Interactable-siden.

## Avatarer, propper og verdener [#avatars-props-and-worlds]

| Innhold | Støtte |
| --- | --- |
| Avatarer | Ja, med et Lua-skript som mottaker. Spillet tillater ikke CVR Interactable på avatarer og fjerner komponenten. |
| Propper | Ja, med begge mottakere. Handlinger i CVR Interactable kjører lokalt. |
| Verdener | Ja, med begge mottakere. Local Only påvirker ikke Animator-komponenter i verdener. |
