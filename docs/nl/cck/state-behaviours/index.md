---
title: "State behaviours"
description: "De StateMachineBehaviours van de CCK voor Animator-toestanden: Animator Driver, BodyControl en StateMachineCallbackSender, met de regels die voor alle drie gelden."
tags: [cck, animator, state-behaviours]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "d201a159476d"
---

State behaviours zijn scripts die in een Animator Controller aan een toestand of subtoestandsmachine worden toegevoegd. Ze horen dus bij de controller in plaats van bij een GameObject. Ze worden uitgevoerd zodra de Animator de toestand betreedt of verlaat en zijn geschikt voor logica die eenmaal per overgang moet draaien in plaats van elk frame.

Open de controller in het venster Animator van Unity, selecteer een toestand en klik in de Inspector op Add Behaviour. Een behaviour op een subtoestandsmachine geldt voor alle toestanden daarin.

## Behaviours in de CCK [#behaviours-in-the-cck]

De CCK bevat drie state behaviours.

| Behaviour | Functie | Avatars | Props | Werelden |
| --- | --- | --- | --- | --- |
| [Animator Driver](/cck/state-behaviours/animator-driver) | Stelt Animator-parameters in, kopieert ze of geeft ze een willekeurige of berekende waarde bij het betreden en verlaten van een toestand. | ja | ja | ja |
| [BodyControl](/cck/state-behaviours/body-control) | Schakelt IK voor hoofd, bekken, armen, benen en voortbeweging van de lokale speler in of uit. | alleen voor de speler die de avatar draagt | nee | nee |
| [StateMachineCallbackSender](/cck/state-behaviours/state-machine-callback-sender) | Geeft het betreden en verlaten van een toestand door aan een CVR Interactable of Lua-script. | Lua-ontvangers | ja | ja |

Animator Driver is een state behaviour met een andere functie dan de component [CVR Animator Driver](/cck/components/cvr-animator-driver). De component staat op een GameObject en kopieert elk frame zestien animeerbare floatslots naar andere Animators. Het state behaviour hoort bij een Animator-toestand en voert eenmaal bij het betreden en eenmaal bij het verlaten een lijst met parametertaken uit.

## Betreden en verlaten van een toestand [#enter-and-exit]

Unity start de logica voor het betreden van een toestand zodra de overgang ernaartoe begint, en de logica voor het verlaten zodra de overgang uit de toestand is afgelopen. Tijdens een overgang is de logica voor het betreden van de nieuwe toestand dus al uitgevoerd, terwijl die voor het verlaten van de oude nog moet volgen. Houd rekening met deze volgorde wanneer twee toestanden dezelfde parameter instellen.

## Type Animator [#which-animator-is-running]

Animator Driver en StateMachineCallbackSender bepalen bij de eerste aanroep bij welk type Animator ze horen. Ze hanteren daarbij de volgende volgorde.

| Type | Betreffende Animators |
| --- | --- |
| Lokale avatar | De hoofd-Animator van de avatar van de lokale speler. |
| Avatar van een andere speler | De hoofd-Animator van de avatar van een andere speler op de lokale client. |
| Prop | Een Animator die zich ergens onder een `CVRSpawnable` bevindt. |
| Overig | Alle andere Animators, waaronder Animators in werelden en onderliggende Animators op avatars. |

De optie Local Only heeft alleen effect bij de hoofd-Animator van een avatar van een andere speler en bij props. Bij een avatar slaat het spel het behaviour dan op alle clients over behalve die van de speler die de avatar draagt. Bij een prop gebeurt hetzelfde, maar dan met uitzondering van de client van de speler die de prop heeft gespawnd. Voor alle overige Animators, waaronder Animators in werelden en onderliggende Animators op avatars, negeert het spel Local Only en draait het behaviour op elke client waarop de Animator aanwezig is.

BodyControl werkt uitsluitend als de Animator onder de lokale speler staat.

## Verwante onderwerpen [#related]

Zie [Schrijfmogelijkheden voor avatarparameters](/avatars/parameter-setters) voor alle andere manieren om avatarparameters in te stellen en [Animator-parameters](/avatars/animator-parameters) voor de kernparameters die het spel alleen voor lezen beschikbaar stelt.
