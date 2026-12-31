---
title: "Tilstandsadfærd"
description: "CCK's StateMachineBehaviours til Animator-tilstande, Animator Driver, BodyControl og StateMachineCallbackSender, og deres fælles regler."
tags: [cck, animator, state-behaviours]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "d201a159476d"
---

Tilstandsadfærd består af scripts, som knyttes til en tilstand eller en underordnet tilstandsmaskine i en Animator Controller i stedet for til et GameObject. De kører, når Animator går ind i eller forlader tilstanden, og er velegnede til logik, der skal udføres én gang pr. overgang frem for ved hvert billede.

Åbn controlleren i Unitys Animator-vindue, vælg en tilstand, og tryk på Add Behaviour i Inspector. Tilstandsadfærd på en underordnet tilstandsmaskine gælder for alle dens tilstande.

## Tilstandsadfærd i CCK [#behaviours-in-the-cck]

CCK indeholder tre typer tilstandsadfærd.

| Adfærd | Virkning | Avatarer | Props | Verdener |
| --- | --- | --- | --- | --- |
| [Animator Driver](/cck/state-behaviours/animator-driver) | Sætter eller kopierer værdier for Animator-parametre, vælger tilfældige værdier eller beregner dem ved indgang og udgang. | Ja | Ja | Ja |
| [BodyControl](/cck/state-behaviours/body-control) | Aktiverer eller deaktiverer IK for den lokale spillers hoved, bækken, arme, ben og lokomotion. | Kun spilleren, der bruger avataren | Nej | Nej |
| [StateMachineCallbackSender](/cck/state-behaviours/state-machine-callback-sender) | Giver en CVR Interactable eller et Lua-script besked ved indgang og udgang. | Lua-modtagere | Ja | Ja |

Animator Driver som tilstandsadfærd og komponenten [CVR Animator Driver](/cck/components/cvr-animator-driver) har forskellige funktioner. Komponenten sidder på et GameObject og kopierer værdier fra 16 animerede float-pladser til andre Animator-komponenter ved hvert billede. Tilstandsadfærden sidder på en Animator-tilstand og udfører en liste over parameteropgaver én gang ved indgang og én gang ved udgang.

## Indgang og udgang [#enter-and-exit]

Tilstandsadfærden kører, når Unity går ind i eller forlader tilstanden. Indgangsopgaverne kører, når overgangen til tilstanden begynder, og udgangsopgaverne kører, når overgangen fra tilstanden er færdig. Under en overgang har den nye tilstand derfor allerede kørt sin indgangsadfærd, mens den gamle tilstand endnu ikke har kørt sin udgangsadfærd. Tag højde for rækkefølgen, hvis to tilstande skriver til samme parameter.

## Typer af Animator [#which-animator-is-running]

Første gang Animator Driver eller StateMachineCallbackSender kører, afgør den pågældende tilstandsadfærd, hvilken type Animator den er knyttet til. Begge kontrollerer typerne i følgende rækkefølge.

| Type | Hvilke Animator-komponenter |
| --- | --- |
| Lokal avatar | Den lokale spillers hoved-Animator. |
| Anden spillers avatar | Hoved-Animator på en anden spillers avatar på din klient. |
| Prop | Enhver Animator under en `CVRSpawnable`. |
| Øvrige | Alle andre Animator-komponenter, dvs. komponenter i verdener og underordnede Animator-komponenter på alle avatarer. |

Indstillingen Local Only har kun betydning for typen anden spillers avatar og typen prop. På en anden spillers avatar kører adfærden kun på klienten hos spilleren, der bruger avataren. På en prop kører den kun på klienten hos spilleren, der spawnede proppen. For alle andre Animator-komponenter, herunder i verdener og underordnede Animator-komponenter på avatarer, ignorerer spillet Local Only og kører adfærden på alle klienter med den pågældende Animator.

BodyControl bruger en enklere kontrol og har kun virkning, når dens Animator befinder sig under den lokale spiller.

## Relaterede sider [#related]

Se [Ændring af avatarparametre](/avatars/parameter-setters) for alle de øvrige måder at skrive avatarparametre på og [Animator-parametre](/avatars/animator-parameters) for de kerneparametre, spillet holder skrivebeskyttede.
