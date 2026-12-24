---
title: "Atferd for Animator-tilstander"
description: "StateMachineBehaviours for Animator-tilstander i CCK, med Animator Driver, BodyControl, StateMachineCallbackSender og reglene de har felles."
tags: [cck, animator, state-behaviours]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "fb239cfa2177"
---

En tilstandsatferd er et skript du legger på en tilstand eller en undertilstandsmaskin i en Animator Controller. Skriptet ligger dermed i kontrolleren og kjører når Animator går inn i eller ut av tilstanden. Bruk det til logikk som skal kjøre én gang per overgang.

Åpne kontrolleren i Animator-vinduet i Unity, velg en tilstand og trykk på Add Behaviour i Inspector. En tilstandsatferd på en undertilstandsmaskin gjelder for alle tilstandene i den.

## Tilstandsatferder i CCK [#behaviours-in-the-cck]

CCK leverer tre tilstandsatferder. Alle ligger i navnerommet `ABI.CCK.Components` og kompileres inn i `Assembly-CSharp.dll`.

| Tilstandsatferd | Virkemåte | Avatarer | Propper | Verdener |
| --- | --- | --- | --- | --- |
| [Animator Driver](/cck/state-behaviours/animator-driver) | Setter, kopierer, trekker eller beregner Animator-parametere ved inngang og utgang. | ja | ja | ja |
| [BodyControl](/cck/state-behaviours/body-control) | Slår av eller på IK for den lokale spillerens hode, bekken, armer, bein og forflytning. | bare for den som bruker avataren | nei | nei |
| [StateMachineCallbackSender](/cck/state-behaviours/state-machine-callback-sender) | Videresender inngang og utgang til en CVR Interactable eller et Lua-skript. | Lua-mottakere | ja | ja |

Tilstandsatferden Animator Driver ligger på en Animator-tilstand og kjører en liste med parameteroppgaver én gang ved inngang og én gang ved utgang. Komponenten [CVR Animator Driver](/cck/components/cvr-animator-driver) ligger på et GameObject og kopierer 16 animerte flyttallsverdier til andre Animator-komponenter for hvert bilde.

## Inngang og utgang [#enter-and-exit]

Spillet bruker de vanlige Unity-callbackene `OnStateEnter` og `OnStateExit`. Unity kaller inngangen når overgangen til tilstanden begynner, og utgangen når overgangen fra tilstanden er ferdig. Under overgangen har Unity derfor allerede kalt inngangen til den nye tilstanden, mens utgangen fra den gamle ennå ikke har kjørt. Ta hensyn til dette når to tilstander skriver til samme parameter.

## Klassifisering av Animator-komponenter [#which-animator-is-running]

Første gang Animator Driver eller StateMachineCallbackSender kjører, finner den ut hvilken type Animator den ligger på. Begge sjekker typene i samme rekkefølge.

| Type | Kjennetegn |
| --- | --- |
| Lokal avatar | Animator er hovedanimatoren på den lokale spillerens avatar. |
| En annen spillers avatar | Animator er hovedanimatoren på en annen spillers avatarkopi på klienten din. |
| Prop | Animator ligger under en `CVRSpawnable` et sted i hierarkiet. |
| Øvrige | Animator-komponenter i verdener og sekundære Animator-komponenter på avatarer. |

Local Only har bare betydning for andre spilleres avatarer og for propper. På en avatar kjører atferden da bare på klienten til spilleren som bruker avataren. På en prop kjører den bare på klienten til spilleren som satte den ut. For øvrige Animator-komponenter, inkludert dem i verdener og sekundære Animator-komponenter på avatarer, ser spillet bort fra Local Only og kjører atferden på alle klienter som har komponenten.

BodyControl bruker en enklere sjekk. Den virker bare når Animator ligger under den lokale spilleren i hierarkiet.

## Relaterte emner [#related]

Se [Parametersettere](/avatars/parameter-setters) for de andre måtene å skrive til avatarparametere på og [Animator-parametere](/avatars/animator-parameters) for kjerneparameterne som spillet holder skrivebeskyttet.
