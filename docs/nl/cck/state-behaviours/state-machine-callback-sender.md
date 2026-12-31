---
title: "StateMachineCallbackSender"
description: "State behaviour dat het betreden en verlaten van een Animator-toestand doorgeeft aan een CVR Interactable of Lua-script via een pad relatief aan de Animator."
tags: [cck, animator, state-behaviours, interactable, lua]
source: "ABI.CCK.Components.StateMachineCallbackSender (Assembly-CSharp.dll)"
sourceHash: "2a08e3e5b993"
---

StateMachineCallbackSender maakt het mogelijk om vanuit een Animator-toestand logica buiten de Animator te activeren. Bij het betreden of verlaten van de toestand stuurt het behaviour een melding naar een ontvanger onder de Animator. Dat kan een [CVR Interactable](/cck/components/cvr-interactable) of een Lua-script zijn. Zo kunnen acties van een interactable of Lua-code op een bepaald moment in een animatie worden uitgevoerd, bijvoorbeeld wanneer een deur helemaal open is of een toestand met een timer eindigt.

## Velden [#fields]

| Naam | Type | Standaard | Beschrijving |
| --- | --- | --- | --- |
| `localOnly` | `bool` | `true` | Slaat de callback over bij kopieën van avatars op andere clients en bij props die een andere speler heeft gespawnd. Zie [Synchronisatieregels](#sync-rules). |
| `receiverPath` | `string` | leeg | Pad vanaf het GameObject van de Animator naar de ontvanger, opgezocht met `Transform.Find`. |

In de Inspector staat naast het pad een objectveld. Sleep het ontvangende object naar dit veld, waarna de CCK het relatieve pad invult. Doordat het pad relatief is, blijft het werken ongeacht welke objecten dezelfde controller delen.

## Ontvangers [#receivers]

Gebruik een van de volgende twee CCK-componenten als ontvanger. Het spel verwijdert een zelfgeschreven `MonoBehaviour` bij het laden van de content. Een WASM-script op de scriptingbuild ontvangt geen gebeurtenis van de toestandsmachine. Controleer de toestand vanuit een wereld- of propscript in `Update` met `Animator.GetCurrentAnimatorStateInfo`, of laat een [Animator Driver](/cck/state-behaviours/animator-driver) een parameter instellen die het script met `GetBool` of `GetFloat` uitleest.

| Ontvanger | Gedrag |
| --- | --- |
| [CVR Interactable](/cck/components/cvr-interactable) | Voert acties uit met de trigger On State Machine Enter of On State Machine Exit. Het veld State Tag van de actie filtert op de tag van de toestand. Laat het leeg om op alle toestanden te reageren. |
| [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) | Roept de gebeurtenisfunctie `OnStateMachineEnter(animator, stateInfo, layerIndex)` of `OnStateMachineExit(...)` van het script aan. Zie [Lua-gebeurtenissen](/lua/api/events). |

De afzender gebruikt de eerste ontvangende component die op het doelobject wordt aangetroffen.

## Betreden en verlaten van een toestand [#enter-and-exit]

De afzender zoekt de ontvanger eenmaal op, bij het voor het eerst betreden of verlaten van de toestand. Als er op dat moment op `receiverPath` geen CVR Interactable of CVR Lua Client Behaviour aanwezig is, geeft de afzender voor die Animator geen meldingen meer door en zoekt hij ook niet opnieuw. Zorg daarom dat de ontvanger al aanwezig is bij de eerste uitvoering van de toestand. De ontvanger mag inactief zijn. Vanaf dat moment gaan alle meldingen bij het betreden en verlaten naar dezelfde ontvanger.

## Synchronisatieregels [#sync-rules]

De afzender geeft aanroepen afzonderlijk per client door en verstuurt zelf niets over het netwerk. Het type Animator (zie [State behaviours](/cck/state-behaviours/)) en de optie Local Only bepalen of een client de aanroep doorgeeft.

| Animator | Local Only aan (standaard) | Local Only uit |
| --- | --- | --- |
| Hoofd-Animator van de lokale avatar | doorgegeven | doorgegeven |
| Hoofd-Animator van de avatar van een andere speler | overgeslagen | doorgegeven |
| Animator van een prop op de client van de speler die de prop heeft gespawnd | doorgegeven | doorgegeven |
| Animator van een prop op andere clients | overgeslagen | doorgegeven |
| Animators in werelden en onderliggende Animators op avatars | doorgegeven | doorgegeven |

Als het resultaat ook andere spelers moet bereiken, zorgt de ontvanger voor de netwerksynchronisatie. Acties van interactables op props worden altijd lokaal uitgevoerd, zonder netwerksynchronisatie. Stuur op een prop dus een gesynchroniseerde waarde aan als alle spelers het resultaat moeten zien. Interactables in werelden kunnen de netwerkuitvoertypen gebruiken die op de pagina over CVR Interactable staan.

## Avatars, props en werelden [#avatars-props-and-worlds]

| Content | Ondersteuning |
| --- | --- |
| Avatars | Met een Lua-script als ontvanger. CVR Interactable is niet toegestaan op avatars en wordt door het spel verwijderd. |
| Props | Ja, met beide typen ontvangers. Acties van interactables worden lokaal uitgevoerd. |
| Werelden | Ja, met beide typen ontvangers. Local Only heeft geen effect op Animators in werelden. |
