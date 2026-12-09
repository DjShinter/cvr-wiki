---
title: "StateMachineCallbackSender"
description: "State behaviour dat het betreden en verlaten van een Animator-toestand doorgeeft aan een CVR Interactable of Lua-script via een pad relatief aan de Animator."
tags: [cck, animator, state-behaviours, interactable, lua]
source: "ABI.CCK.Components.StateMachineCallbackSender (Assembly-CSharp.dll)"
sourceHash: "45e4d01e23eb"
---

Met StateMachineCallbackSender kan een Animator-toestand logica buiten de Animator activeren. Bij het betreden of verlaten van de toestand roept het behaviour `OnStateMachineEnter` of `OnStateMachineExit` aan op een ontvangend object onder de Animator. Zo kunnen acties van een interactable of Lua-code op een specifiek moment worden uitgevoerd, bijvoorbeeld als een deur helemaal open is of een toestand met een timer eindigt.

## Velden [#fields]

| Naam | Type | Standaard | Beschrijving |
| --- | --- | --- | --- |
| `localOnly` | `bool` | `true` | Slaat de callback over bij kopieën van avatars van andere spelers en bij props die een andere speler heeft gespawnd. Zie [Synchronisatieregels](#sync-rules). |
| `receiverPath` | `string` | leeg | Pad van het GameObject van de Animator naar de ontvanger. Het behaviour zoekt dit pad op met `Transform.Find`. |

Naast het pad staat in de Inspector een objectveld. Sleep het ontvangende object naar dat veld om de CCK het relatieve pad te laten invullen. Dankzij het relatieve pad werkt dit ook wanneer meerdere objecten dezelfde controller gebruiken.

## Ontvangers [#receivers]

Elke component die `ABI.CCK.Components.IStateMachineCallbackReceiver` implementeert, kan als ontvanger dienen.

```csharp
public interface IStateMachineCallbackReceiver
{
    void OnStateMachineEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex);
    void OnStateMachineExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex);
}
```

Twee componenten implementeren deze interface.

| Ontvanger | Gedrag |
| --- | --- |
| [CVR Interactable](/cck/components/cvr-interactable) | Voert acties uit met de trigger On State Machine Enter of On State Machine Exit. State Tag filtert op de tag van de toestand. Laat dit veld leeg om op elke toestand te reageren. |
| [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) | Roept de gebeurtenisfunctie `OnStateMachineEnter(animator, stateInfo, layerIndex)` of `OnStateMachineExit(...)` in het script aan. Zie [Lua-gebeurtenissen](/lua/api/events). |

Het behaviour gebruikt de eerste ontvangende component op het doelobject.

## Betreden en verlaten van een toestand [#enter-and-exit]

Het behaviour zoekt de ontvanger eenmaal op zodra de Animator de toestand voor het eerst betreedt of verlaat. Als op dat moment op `receiverPath` geen component de interface implementeert, geeft het behaviour voor die Animator geen callbacks door en zoekt het ook niet opnieuw. Zorg dat de ontvanger al bestaat wanneer de toestand voor het eerst draait. Het object mag inactief zijn. Daarna roept het behaviour telkens `OnStateMachineEnter` aan bij het betreden en `OnStateMachineExit` bij het verlaten, steeds op dezelfde ontvanger.

## Synchronisatieregels [#sync-rules]

Het behaviour geeft aanroepen per client door en verstuurt zelf niets over het netwerk. Of een client de aanroep doorgeeft, hangt af van het type Animator (zie [State behaviours](/cck/state-behaviours/)) en de optie Local Only.

| Animator | Local Only aan (standaard) | Local Only uit |
| --- | --- | --- |
| Hoofd-Animator van de lokale avatar | doorgegeven | doorgegeven |
| Hoofd-Animator van de avatar van een andere speler | overgeslagen | doorgegeven |
| Animator van een prop op de client van de speler die de prop heeft gespawnd | doorgegeven | doorgegeven |
| Animator van een prop op andere clients | overgeslagen | doorgegeven |
| Animators in werelden en onderliggende Animators op avatars | doorgegeven | doorgegeven |

De ontvanger zorgt zelf voor eventuele netwerksynchronisatie. Interactable-acties op props worden altijd lokaal uitgevoerd. Stuur daarom een gesynchroniseerde waarde aan als het resultaat voor alle spelers zichtbaar moet zijn. Interactables in werelden kunnen de netwerkuitvoertypen gebruiken die op de pagina over CVR Interactable staan.

## Avatars, props en werelden [#avatars-props-and-worlds]

| Content | Ondersteuning |
| --- | --- |
| Avatars | Ja, met een Lua-script als ontvanger. CVR Interactable is op avatars niet toegestaan en wordt door het spel verwijderd. |
| Props | Ja, met beide typen ontvangers. Interactable-acties worden lokaal uitgevoerd. |
| Werelden | Ja, met beide typen ontvangers. Local Only heeft geen effect op Animators in werelden. |
