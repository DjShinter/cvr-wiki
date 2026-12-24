---
title: "State behaviours"
description: "De StateMachineBehaviours van de CCK voor Animator-toestanden, met Animator Driver, BodyControl, StateMachineCallbackSender en hun gemeenschappelijke regels."
tags: [cck, animator, state-behaviours]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "fb239cfa2177"
---

State behaviours zijn scripts die aan een toestand of subtoestandsmachine in een Animator Controller hangen. Ze worden uitgevoerd wanneer de Animator de toestand betreedt of verlaat en zijn geschikt voor logica die eenmaal per overgang moet draaien.

Open de controller in het venster Animator van Unity, selecteer een toestand en klik in de Inspector op Add Behaviour. Een behaviour op een subtoestandsmachine geldt voor elke toestand daarbinnen.

## Behaviours in de CCK [#behaviours-in-the-cck]

De CCK bevat drie state behaviours. Ze staan alle drie in de naamruimte `ABI.CCK.Components` en compileren naar `Assembly-CSharp.dll`.

| Behaviour | Functie | Avatars | Props | Werelden |
| --- | --- | --- | --- | --- |
| [Animator Driver](/cck/state-behaviours/animator-driver) | Stelt Animator-parameters in, kopieert ze of geeft ze een willekeurige of berekende waarde bij het betreden en verlaten van de toestand. | ja | ja | ja |
| [BodyControl](/cck/state-behaviours/body-control) | Schakelt IK voor hoofd, bekken, armen, benen en voortbeweging in of uit voor de lokale speler. | alleen voor de speler die de avatar draagt | nee | nee |
| [StateMachineCallbackSender](/cck/state-behaviours/state-machine-callback-sender) | Geeft het betreden en verlaten van een toestand door aan een CVR Interactable of Lua-script. | Lua-ontvangers | ja | ja |

De component [CVR Animator Driver](/cck/components/cvr-animator-driver) staat op een GameObject en kopieert elk frame zestien animeerbare floatslots naar andere Animators. Het state behaviour Animator Driver hoort bij een Animator-toestand en voert een lijst parametertaken uit bij het betreden en een bij het verlaten van die toestand.

## Betreden en verlaten van een toestand [#enter-and-exit]

Het spel gebruikt de gebruikelijke Unity-callbacks `OnStateEnter` en `OnStateExit`. Unity roept de eerste aan zodra de overgang naar een toestand begint en de tweede pas zodra de overgang uit de toestand is afgelopen. Tijdens een overgang is de callback bij het betreden van de nieuwe toestand dus al uitgevoerd, terwijl die bij het verlaten van de oude nog moet volgen. Houd rekening met die volgorde als beide toestanden dezelfde parameter schrijven.

## Type Animator [#which-animator-is-running]

Animator Driver en StateMachineCallbackSender bepalen bij hun eerste aanroep op welk type Animator ze staan. Beide voeren de controles in dezelfde volgorde uit.

| Type | Herkenning door het spel |
| --- | --- |
| Lokale avatar | De Animator is de hoofd-Animator van de avatar van de lokale speler. |
| Avatar van een andere speler | De Animator is op de lokale client de hoofd-Animator van de avatar van een andere speler. |
| Prop | De Animator staat ergens onder een `CVRSpawnable`. |
| Overig | Animators in werelden en onderliggende Animators op avatars. |

De optie Local Only heeft alleen invloed op avatars van andere spelers en props. Op een avatar draait het behaviour dan alleen op de client van de speler die de avatar draagt. Op een prop draait het alleen op de client van de speler die de prop heeft gespawnd. Voor andere Animators, waaronder die in werelden en onderliggende Animators op avatars, negeert het spel Local Only en draait het behaviour op elke client waarop de Animator aanwezig is.

BodyControl controleert alleen of de Animator onder de lokale speler staat.

## Verwante onderwerpen [#related]

Zie [Schrijfmogelijkheden voor avatarparameters](/avatars/parameter-setters) voor de overige manieren om avatarparameters in te stellen en [Animator-parameters](/avatars/animator-parameters) voor de alleen-lezen kernparameters.
