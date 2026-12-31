---
title: "Atferd for Animator-tilstander"
description: "StateMachineBehaviours som følger med CCK for Animator-tilstander, med Animator Driver, BodyControl, StateMachineCallbackSender og felles regler for dem."
tags: [cck, animator, state-behaviours]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "d201a159476d"
---

Tilstandsatferder er skript som du knytter til en tilstand eller undertilstandsmaskin i en Animator Controller, i stedet for å legge dem på et GameObject. Skriptene kjører når Animator går inn i eller ut av tilstanden. De egner seg til logikk som skal kjøre én gang per overgang fremfor for hvert bilde.

Åpne Animator Controller i Animator-vinduet i Unity, velg en tilstand og trykk på Add Behaviour i Inspector for å legge til en tilstandsatferd. Hvis du legger den på en undertilstandsmaskin, gjelder den for samtlige tilstander i denne.

## Tilstandsatferder i CCK [#behaviours-in-the-cck]

CCK inneholder tre tilstandsatferder.

| Tilstandsatferd | Virkemåte | Avatarer | Propper | Verdener |
| --- | --- | --- | --- | --- |
| [Animator Driver](/cck/state-behaviours/animator-driver) | Setter, kopierer, trekker tilfeldige verdier for eller beregner Animator-parametere ved inngang og utgang. | ja | ja | ja |
| [BodyControl](/cck/state-behaviours/body-control) | Aktiverer eller deaktiverer IK for hode, bekken, armer, bein og forflytning hos den lokale spilleren. | bare for spilleren som bruker avataren | nei | nei |
| [StateMachineCallbackSender](/cck/state-behaviours/state-machine-callback-sender) | Videresender hendelser ved inngang og utgang til en CVR Interactable-komponent eller et Lua-skript. | Lua-mottakere | ja | ja |

Tilstandsatferden Animator Driver har en annen funksjon enn komponenten [CVR Animator Driver](/cck/components/cvr-animator-driver). Komponenten ligger på et GameObject og kopierer 16 animerte flyttallsverdier til andre Animator-komponenter for hvert bilde. Tilstandsatferden ligger på en Animator-tilstand og kjører en liste med parameteroppgaver én gang ved inngang og én gang ved utgang.

## Inngang og utgang [#enter-and-exit]

Unity kjører inngangsoppgavene når overgangen til en tilstand begynner, og utgangsoppgavene når overgangen ut av tilstanden er ferdig. Under en overgang har inngangen til den nye tilstanden altså allerede utløst atferden der, mens utgangen fra den gamle ennå ikke har gjort det. Husk på dette dersom to tilstander skriver til samme parameter.

## Klassifisering av Animator-komponenter [#which-animator-is-running]

Både Animator Driver og StateMachineCallbackSender avgjør første gang de utløses hvilken type Animator-komponent de ligger på, i følgende rekkefølge.

| Type | Kjennetegn |
| --- | --- |
| Lokal avatar | Hovedanimatoren for den lokale spillerens avatar. |
| En annen spillers avatar | Hovedanimatoren for en annen spillers avatar på klienten din. |
| Prop | Animator-komponenten ligger et sted under en `CVRSpawnable` i hierarkiet. |
| Øvrige | Alle andre Animator-komponenter, både i verdener og sekundære Animator-komponenter på avatarer. |

Innstillingen Local Only har bare betydning for andre spilleres avatarer og for propper. Med Local Only aktiv kjører atferden på en avatar bare hos spilleren som bruker den. På en prop kjører den bare hos spilleren som satte ut proppen. For alle andre Animator-komponenter, inkludert dem i verdener og sekundære Animator-komponenter på avatarer, har Local Only ingen virkning, og atferden kjører på alle klienter som har Animator-komponenten.

BodyControl virker bare dersom Animator-komponenten ligger under den lokale spilleren i hierarkiet, og trenger derfor bare å sjekke dette ene vilkåret.

## Relaterte emner [#related]

[Parametersettere](/avatars/parameter-setters) beskriver alle de øvrige måtene å skrive til avatarparametere på, og [Animator-parametere](/avatars/animator-parameters) beskriver de skrivebeskyttede kjerneparameterne som spillet styrer.
