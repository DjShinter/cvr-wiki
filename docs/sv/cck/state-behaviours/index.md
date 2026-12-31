---
title: "Tillståndsbeteenden"
description: "De StateMachineBehaviour-skript som ingår i CCK för Animator-tillstånd, Animator Driver, BodyControl och StateMachineCallbackSender, samt deras gemensamma regler."
tags: [cck, animator, state-behaviours]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "d201a159476d"
---

Tillståndsbeteenden är skript som kopplas till ett tillstånd eller en underordnad tillståndsmaskin i en Animator Controller i stället för till ett GameObject. Skripten körs när Animator går in i eller lämnar tillståndet och lämpar sig därför för logik som ska köras en gång per övergång i stället för varje bildruta.

Öppna kontrollern i Unitys Animator-fönster, markera ett tillstånd och klicka på Add Behaviour i Inspector för att lägga till ett beteende. Ett beteende på en underordnad tillståndsmaskin gäller alla tillstånd som ingår i den.

## Beteenden i CCK [#behaviours-in-the-cck]

I CCK ingår tre tillståndsbeteenden.

| Beteende | Funktion | Avatarer | Props | Världar |
| --- | --- | --- | --- | --- |
| [Animator Driver](/cck/state-behaviours/animator-driver) | Sätter, kopierar, slumpar fram eller beräknar Animator-parametrar vid inträde och utträde. | ja | ja | ja |
| [BodyControl](/cck/state-behaviours/body-control) | Aktiverar eller inaktiverar IK för den lokala spelarens huvud, bäcken, armar, ben och förflyttning. | bara bäraren | nej | nej |
| [StateMachineCallbackSender](/cck/state-behaviours/state-machine-callback-sender) | Vidarebefordrar händelser vid inträde och utträde till en CVR Interactable-komponent eller ett Lua-skript. | Lua-mottagare | ja | ja |

Tillståndsbeteendet Animator Driver och komponenten [CVR Animator Driver](/cck/components/cvr-animator-driver) har olika funktioner. Komponenten sitter på ett GameObject och kopierar varje bildruta värden från 16 animerade flyttalsfält till andra Animator-komponenter. Tillståndsbeteendet hör till ett Animator-tillstånd och kör en lista med parameteruppgifter en gång vid inträde och en gång vid utträde.

## Inträde och utträde [#enter-and-exit]

Beteendena körs när Unity går in i och lämnar tillståndet. Inträdesuppgifterna körs när övergången till tillståndet börjar och utträdesuppgifterna när övergången från det är färdig. Under en övergång har alltså det nya tillståndets inträde redan utlösts medan det gamla tillståndets utträde ännu inte har utlösts. Ta hänsyn till ordningen när två tillstånd skriver till samma parameter.

## Klassificering av Animator-komponenter [#which-animator-is-running]

Vid det första anropet avgör både Animator Driver och StateMachineCallbackSender vilken typ av Animator-komponent de sitter på. Kontrollerna sker i följande ordning.

| Typ | Animator-komponenter som omfattas |
| --- | --- |
| Lokal avatar | Den lokala spelarens huvudsakliga Animator-komponent på avataren. |
| Annan spelares avatar | Den huvudsakliga Animator-komponenten på en annan spelares avatar på den lokala klienten. |
| Prop | En Animator-komponent någonstans under en `CVRSpawnable`. |
| Övriga | Alla andra, det vill säga Animator-komponenter i världar och underordnade Animator-komponenter på samtliga avatarer. |

Alternativet Local Only har bara betydelse för andra spelares avatarer och props. När alternativet är aktiverat körs beteendet på en avatar bara hos spelaren som bär den, och på en prop bara hos spelaren som spawnade den. För alla andra Animator-komponenter, inklusive komponenter i världar och underordnade Animator-komponenter på avatarer, ignoreras Local Only och beteendet körs på varje klient där komponenten finns.

BodyControl har ett enklare villkor. Beteendet har bara effekt om dess Animator-komponent ligger under den lokala spelaren i hierarkin.

## Vidare läsning [#related]

[Skrivning till parametrar](/avatars/parameter-setters) beskriver alla övriga sätt att skriva till avatarparametrar, och [Animator-parametrar](/avatars/animator-parameters) beskriver de kärnparametrar som spelet håller skrivskyddade.
