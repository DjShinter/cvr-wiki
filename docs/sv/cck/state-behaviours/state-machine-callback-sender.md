---
title: "StateMachineCallbackSender"
description: "Tillståndsbeteende som vidarebefordrar inträde i och utträde ur Animator-tillstånd till CVR Interactable eller ett Lua-skript på en sökväg relativ till Animator."
tags: [cck, animator, state-behaviours, interactable, lua]
source: "ABI.CCK.Components.StateMachineCallbackSender (Assembly-CSharp.dll)"
sourceHash: "45e4d01e23eb"
---

StateMachineCallbackSender låter ett Animator-tillstånd utlösa logik utanför Animator. Vid inträde eller utträde anropas `OnStateMachineEnter` eller `OnStateMachineExit` på ett mottagarobjekt under Animator, så att interaktiva åtgärder eller Lua-kod kan köras vid en bestämd punkt i animationen, exempelvis när en dörr har öppnats helt eller ett tidtagartillstånd upphör.

## Fält [#fields]

| Namn | Typ | Standardvärde | Beskrivning |
| --- | --- | --- | --- |
| `localOnly` | `bool` | `true` | Hoppar över återanropet på andra spelares avatarkopior och på props som någon annan har spawnat. Se [synkroniseringsregler](#sync-rules). |
| `receiverPath` | `string` | tom | Sökväg från Animator-komponentens GameObject till mottagaren. Mottagaren söks upp med `Transform.Find`. |

Bredvid sökvägen finns ett objektfält i Inspector. När mottagarobjektet dras dit fyller CCK i den relativa sökvägen, som fortsätter att fungera även när flera objekt delar kontrollern.

## Mottagare [#receivers]

En mottagare är en komponent som implementerar `ABI.CCK.Components.IStateMachineCallbackReceiver`.

```csharp
public interface IStateMachineCallbackReceiver
{
    void OnStateMachineEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex);
    void OnStateMachineExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex);
}
```

Två komponenter implementerar gränssnittet.

| Mottagare | Beteende |
| --- | --- |
| [CVR Interactable](/cck/components/cvr-interactable) | Åtgärder med utlösaren On State Machine Enter eller On State Machine Exit körs. Åtgärdens State Tag filtrerar på tillståndets tagg. Ett tomt fält matchar alla tillstånd. |
| [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) | Skriptets händelsefunktion `OnStateMachineEnter(animator, stateInfo, layerIndex)` eller `OnStateMachineExit(...)` anropas. Se [Lua-händelser](/lua/api/events). |

Sändaren använder den första mottagarkomponenten på målobjektet.

## Inträde och utträde [#enter-and-exit]

Sändaren söker upp mottagaren en gång, första gången tillståndet nås eller lämnas. Om ingen komponent på `receiverPath` implementerar gränssnittet då, gör sändaren inga fler försök för samma Animator-komponent. Mottagaren måste därför finnas innan tillståndet körs första gången, men får vara inaktiv. Därefter anropas `OnStateMachineEnter` vid varje inträde och `OnStateMachineExit` vid varje utträde på samma mottagare.

## Synkroniseringsregler [#sync-rules]

Sändaren vidarebefordrar anrop separat på varje klient och skickar själv inga data över nätverket. Om en klient vidarebefordrar anropet beror på typen av Animator-komponent och på Local Only. Se [tillståndsbeteenden](/cck/state-behaviours/).

| Animator | Local Only på (standard) | Local Only av |
| --- | --- | --- |
| Huvudkomponenten Animator på den egna avataren | vidarebefordras | vidarebefordras |
| Huvudkomponenten Animator på en annan spelares avatar | hoppas över | vidarebefordras |
| Animator på en prop, hos spelaren som spawnade den | vidarebefordras | vidarebefordras |
| Animator på en prop, hos övriga spelare | hoppas över | vidarebefordras |
| Animator i världar och underordnade Animator-komponenter på avatarer | vidarebefordras | vidarebefordras |

Mottagaren ansvarar för att synkronisera sådant som ska nå andra spelare. Åtgärder från CVR Interactable på props körs alltid lokalt, så en prop som ska visa samma resultat för alla behöver styra ett synkroniserat värde. Interaktiva objekt i världar kan använda de nätverkssynkroniserade körlägen som anges på sidan om CVR Interactable.

## Avatarer, props och världar [#avatars-props-and-worlds]

| Innehåll | Stöd |
| --- | --- |
| Avatarer | Ja, med ett Lua-skript som mottagare. CVR Interactable är otillåten på avatarer och tas bort av spelet. |
| Props | Ja, med båda mottagarna. Åtgärder från CVR Interactable körs lokalt. |
| Världar | Ja, med båda mottagarna. Local Only har ingen effekt på Animator-komponenter i världar. |
