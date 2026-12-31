---
title: "StateMachineCallbackSender"
description: "Tilstandsadfærd, der giver en CVR Interactable eller et Lua-script besked om indgang i og udgang fra en Animator-tilstand via en sti relativ til Animator."
tags: [cck, animator, state-behaviours, interactable, lua]
source: "ABI.CCK.Components.StateMachineCallbackSender (Assembly-CSharp.dll)"
sourceHash: "2a08e3e5b993"
---

Med StateMachineCallbackSender kan en Animator-tilstand udløse logik uden for Animator. Når Animator går ind i eller forlader tilstanden, sender StateMachineCallbackSender besked til en modtager under Animator, enten en [CVR Interactable](/cck/components/cvr-interactable) eller et Lua-script. Brug tilstandsadfærden til at køre interaktive handlinger eller Lua-kode på et bestemt tidspunkt i en animation, f.eks. når en dør er helt åben, eller en timertilstand slutter.

## Felter [#fields]

| Navn | Type | Standard | Beskrivelse |
| --- | --- | --- | --- |
| `localOnly` | `bool` | `true` | Springer callbacken over på andre klienters kopier af avataren og på props, du ikke selv har spawnet. Se [Regler for synkronisering](#sync-rules). |
| `receiverPath` | `string` | Tom | Stien fra det GameObject, som Animator sidder på, til modtageren. Opslaget bruger `Transform.Find`. |

I Inspector findes et objektfelt ved siden af stien. Træk modtagerobjektet ind i feltet, så udfylder CCK den relative sti. Fordi stien er relativ, virker den også, når flere objekter deler controlleren.

## Modtagere [#receivers]

Modtageren skal være en af de to CCK-komponenter i tabellen. Spillet fjerner en selvskrevet `MonoBehaviour`, når indholdet indlæses, og et WASM-script i buildet med scriptunderstøttelse modtager ingen hændelse fra tilstandsmaskinen. Hvis et verdensscript eller propscript skal reagere på en tilstand, kan det kontrollere tilstanden i `Update` med `Animator.GetCurrentAnimatorStateInfo`. En anden mulighed er at lade en [Animator Driver](/cck/state-behaviours/animator-driver) sætte en parameter, som scriptet læser med `GetBool` eller `GetFloat`.

| Modtager | Virkning |
| --- | --- |
| [CVR Interactable](/cck/components/cvr-interactable) | Kører handlinger med triggeren On State Machine Enter eller On State Machine Exit. Handlingens State Tag filtrerer efter tilstandens tag. Lad feltet stå tomt, hvis handlingen skal reagere på alle tilstande. |
| [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) | Kalder hændelsesfunktionen `OnStateMachineEnter(animator, stateInfo, layerIndex)` eller `OnStateMachineExit(...)` i scriptet. Se [Lua-hændelser](/lua/api/events). |

Senderen vælger den første modtagerkomponent på målobjektet.

## Indgang og udgang [#enter-and-exit]

Senderen finder modtageren ved første indgang i eller udgang fra tilstanden. Hvis der på det tidspunkt hverken findes en CVR Interactable eller en CVR Lua Client Behaviour på `receiverPath`, sender den fremover ingen beskeder for den pågældende Animator og gentager ikke opslaget. Sørg derfor for, at modtageren findes, inden tilstanden kører første gang. Den må gerne være inaktiv. Alle efterfølgende indgange og udgange videresendes til samme modtager.

## Regler for synkronisering [#sync-rules]

Senderen videresender kald lokalt på hver klient uden selv at sende noget over netværket. Typen af Animator (se [Tilstandsadfærd](/cck/state-behaviours/)) og indstillingen Local Only afgør, om en klient videresender kaldet.

| Animator | Local Only slået til (standard) | Local Only slået fra |
| --- | --- | --- |
| Hoved-Animator på din egen avatar | Videresender | Videresender |
| Hoved-Animator på en anden spillers avatar | Springer over | Videresender |
| Animator på en prop på klienten hos spilleren, der spawnede proppen | Videresender | Videresender |
| Animator på en prop på alle andre klienter | Springer over | Videresender |
| Animator i en verden eller underordnet Animator på en avatar | Videresender | Videresender |

Modtageren skal sørge for netværkssynkronisering af alt, der skal nå frem til andre spillere. Interaktive handlinger på props kører altid lokalt, så brug en synkroniseret værdi, hvis alle skal se resultatet. Interaktive objekter i verdener kan bruge de netværkssynkroniserede kørselstyper på siden om CVR Interactable.

## Avatarer, props og verdener [#avatars-props-and-worlds]

| Indhold | Understøttelse |
| --- | --- |
| Avatarer | Med et Lua-script som modtager. CVR Interactable er ikke tilladt på avatarer, og spillet fjerner komponenten. |
| Props | Ja, med begge typer modtagere. Interaktive handlinger kører lokalt. |
| Verdener | Ja, med begge typer modtagere. Local Only har ingen virkning på Animator-komponenter i verdener. |
