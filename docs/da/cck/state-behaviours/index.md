---
title: "Tilstandsadfærd"
description: "CCK’s StateMachineBehaviours til Animator-tilstande, herunder Animator Driver, BodyControl og StateMachineCallbackSender samt deres fælles regler."
tags: [cck, animator, state-behaviours]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "fb239cfa2177"
---

Tilstandsadfærd er scripts, der sidder på en tilstand eller en underordnet tilstandsmaskine i en Animator Controller frem for på et GameObject. De kører, når Animator går ind i eller ud af tilstanden, så de egner sig til logik, der skal køre én gang pr. overgang.

Åbn controlleren i Unitys Animator-vindue, vælg en tilstand, og klik på Add Behaviour i Inspector for at tilføje tilstandsadfærd. Adfærd på en underordnet tilstandsmaskine gælder for alle tilstande i den.

## Tilstandsadfærd i CCK [#behaviours-in-the-cck]

CCK indeholder tre typer tilstandsadfærd. De ligger alle i navnerummet `ABI.CCK.Components` og kompileres til `Assembly-CSharp.dll`.

| Adfærd | Virkning | Avatarer | Props | Verdener |
| --- | --- | --- | --- | --- |
| [Animator Driver](/cck/state-behaviours/animator-driver) | Sætter, kopierer, beregner eller genererer tilfældige værdier for Animator-parametre ved indgang og udgang. | Ja | Ja | Ja |
| [BodyControl](/cck/state-behaviours/body-control) | Slår IK til eller fra for den lokale spillers hoved, bækken, arme, ben og lokomotion. | Kun bæreren | Nej | Nej |
| [StateMachineCallbackSender](/cck/state-behaviours/state-machine-callback-sender) | Videresender indgang og udgang til en CVR Interactable eller et Lua-script. | Lua-modtagere | Ja | Ja |

Komponenten [CVR Animator Driver](/cck/components/cvr-animator-driver) sidder på et GameObject og kopierer værdier fra 16 animerede float-pladser til andre Animator-komponenter for hvert billede. Animator Driver som tilstandsadfærd sidder på en Animator-tilstand og kører en liste af parameteropgaver én gang ved indgang og én gang ved udgang.

## Indgang og udgang [#enter-and-exit]

Spillet bruger Unitys almindelige callbacks `OnStateEnter` og `OnStateExit`. Unity kalder indgang, når overgangen til tilstanden begynder, og udgang, når overgangen fra tilstanden er færdig. Under overgangen er den nye tilstands indgang derfor allerede kørt, mens den gamle tilstands udgang endnu ikke er kørt. Tag højde for det, når to tilstande skriver til samme parameter.

## Typer af Animator [#which-animator-is-running]

Første gang Animator Driver eller StateMachineCallbackSender kører, afgør den, hvilken type Animator den sidder på. Begge bruger samme rækkefølge.

| Type | Spillets kriterium |
| --- | --- |
| Lokal avatar | Animator er hoved-Animator på den lokale spillers avatar. |
| Anden spillers avatar | Animator er hoved-Animator for en anden spillers avatar på din klient. |
| Prop | Animator sidder under en `CVRSpawnable`. |
| Øvrige | Alle andre Animator-komponenter, herunder dem i verdener og underordnede Animator-komponenter på avatarer. |

Local Only har kun betydning på andre klienters kopier af avatarer og på props. For avatarer kører adfærden kun på bærerens klient, og for props kun på klienten hos spilleren, der spawnede proppen. På alle andre Animator-komponenter, herunder i verdener og underordnede Animator-komponenter på avatarer, ser spillet bort fra Local Only og kører adfærden på alle klienter med den pågældende Animator.

BodyControl bruger en enklere kontrol og kører kun, hvis dens Animator sidder under den lokale spiller.

## Relaterede sider [#related]

[Ændring af avatarparametre](/avatars/parameter-setters) gennemgår de øvrige måder at skrive avatarparametre på. [Animator-parametre](/avatars/animator-parameters) viser de kerneparametre, som spillet skrivebeskytter.
