---
title: "StateMachineCallbackSender"
description: "Tilstandsadfærd, der videresender indgang i og udgang fra en Animator-tilstand til en CVR Interactable eller et Lua-script via en sti relativ til Animator."
tags: [cck, animator, state-behaviours, interactable, lua]
source: "ABI.CCK.Components.StateMachineCallbackSender (Assembly-CSharp.dll)"
sourceHash: "45e4d01e23eb"
---

StateMachineCallbackSender lader en Animator-tilstand udløse logik uden for Animator. Ved indgang og udgang kalder den `OnStateMachineEnter` eller `OnStateMachineExit` på et modtagerobjekt under Animator. Brug den til at køre interaktive handlinger eller Lua-kode på et bestemt tidspunkt, f.eks. når en dør er helt åben, eller en timertilstand slutter.

## Felter [#fields]

| Navn | Type | Standard | Beskrivelse |
| --- | --- | --- | --- |
| `localOnly` | `bool` | `true` | Springer callbacket over på andre klienters kopier af avataren og på props, som en anden spiller spawnede. Se [Regler for synkronisering](#sync-rules). |
| `receiverPath` | `string` | Tom | Stien fra Animatorens GameObject til modtageren. Opslaget bruger `Transform.Find`. |

Inspector viser et objektfelt ved siden af stien. Træk modtagerobjektet ind i feltet, så udfylder CCK den relative sti. Stien virker fortsat, uanset hvordan objekter deler controlleren.

## Modtagere [#receivers]

En modtager er en komponent, der implementerer `ABI.CCK.Components.IStateMachineCallbackReceiver`.

```csharp
public interface IStateMachineCallbackReceiver
{
    void OnStateMachineEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex);
    void OnStateMachineExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex);
}
```

To komponenter implementerer grænsefladen.

| Modtager | Virkning |
| --- | --- |
| [CVR Interactable](/cck/components/cvr-interactable) | Kører handlinger med triggeren On State Machine Enter eller On State Machine Exit. Handlingens State Tag filtrerer efter tilstandens tag. Lad feltet stå tomt for at reagere på alle tilstande. |
| [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) | Kalder scriptets hændelsesfunktion `OnStateMachineEnter(animator, stateInfo, layerIndex)` eller `OnStateMachineExit(...)`. Se [Lua-hændelser](/lua/api/events). |

Senderen bruger den første modtagerkomponent, den finder på målobjektet.

## Indgang og udgang [#enter-and-exit]

Senderen søger efter modtageren én gang, første gang Animator går ind i eller ud af tilstanden. Hvis ingen komponent på `receiverPath` implementerer grænsefladen på det tidspunkt, sender den fremover ingen kald for den pågældende Animator og søger ikke igen. Sørg for, at modtageren findes, før tilstanden kører første gang. Modtageren må gerne være inaktiv. Senderen kalder derefter altid `OnStateMachineEnter` ved indgang og `OnStateMachineExit` ved udgang på samme modtager.

## Regler for synkronisering [#sync-rules]

Senderen videresender kald separat på hver klient og sender ikke selv noget over netværket. Typen af Animator og indstillingen Local Only afgør, om klienten videresender kaldet. Se [Tilstandsadfærd](/cck/state-behaviours/).

| Animator | Local Only slået til (standard) | Local Only slået fra |
| --- | --- | --- |
| Hoved-Animator på din egen avatar | Videresender | Videresender |
| Hoved-Animator på en anden spillers avatar | Springer over | Videresender |
| Animator på en prop, på klienten der spawnede den | Videresender | Videresender |
| Animator på en prop, på andre klienter | Springer over | Videresender |
| Animator i en verden eller underordnet Animator på en avatar | Videresender | Videresender |

Modtageren skal selv synkronisere alle virkninger, som andre spillere skal se. Interaktive handlinger på props kører altid lokalt, så brug en synkroniseret værdi, hvis alle skal se resultatet. Interaktive objekter i verdener kan bruge de netværkssynkroniserede kørselstyper, som er beskrevet på siden om CVR Interactable.

## Avatarer, props og verdener [#avatars-props-and-worlds]

| Indhold | Understøttelse |
| --- | --- |
| Avatarer | Ja, med et Lua-script som modtager. Spillet tillader ikke CVR Interactable på avatarer og fjerner komponenten. |
| Props | Ja, med begge typer modtagere. Interaktive handlinger kører lokalt. |
| Verdener | Ja, med begge typer modtagere. Local Only har ingen virkning på Animator-komponenter i verdener. |
