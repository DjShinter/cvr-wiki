---
title: "Tillståndsbeteenden"
description: "CCK:s StateMachineBehaviour-skript för Animator-tillstånd, med Animator Driver, BodyControl och StateMachineCallbackSender samt deras gemensamma regler."
tags: [cck, animator, state-behaviours]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "fb239cfa2177"
---

Tillståndsbeteenden är skript som hör till ett tillstånd eller en underordnad tillståndsmaskin i en Animator Controller. De körs när Animator går in i eller lämnar tillståndet och passar för logik som ska köras en gång per övergång.

Öppna kontrollern i Unitys Animator-fönster, välj ett tillstånd och klicka på Add Behaviour i Inspector. Ett beteende på en underordnad tillståndsmaskin gäller samtliga tillstånd i den.

## Beteenden i CCK [#behaviours-in-the-cck]

CCK innehåller tre tillståndsbeteenden. Alla finns i namnrymden `ABI.CCK.Components` och kompileras till `Assembly-CSharp.dll`.

| Beteende | Funktion | Avatarer | Props | Världar |
| --- | --- | --- | --- | --- |
| [Animator Driver](/cck/state-behaviours/animator-driver) | Anger, kopierar, slumpar eller beräknar Animator-parametrar vid inträde och utträde. | ja | ja | ja |
| [BodyControl](/cck/state-behaviours/body-control) | Slår på eller av IK för den lokala spelarens huvud, bäcken, armar, ben och förflyttning. | bara bäraren | nej | nej |
| [StateMachineCallbackSender](/cck/state-behaviours/state-machine-callback-sender) | Vidarebefordrar inträde och utträde till CVR Interactable eller ett Lua-skript. | Lua-mottagare | ja | ja |

Komponenten [CVR Animator Driver](/cck/components/cvr-animator-driver) sitter på ett GameObject och kopierar varje bildruta 16 animerade flyttalsvärden till andra Animator-komponenter. Tillståndsbeteendet Animator Driver sitter på ett Animator-tillstånd och kör en lista med parameteruppgifter en gång vid inträde och en gång vid utträde.

## Inträde och utträde [#enter-and-exit]

Spelet använder Unitys vanliga återanrop `OnStateEnter` och `OnStateExit`. Unity anropar inträdet när övergången till tillståndet börjar och utträdet när övergången från det är färdig. När två tillstånd skriver samma parameter under en övergång körs därför det nya tillståndets inträde före det gamla tillståndets utträde.

## Klassificering av Animator-komponenter [#which-animator-is-running]

Animator Driver och StateMachineCallbackSender avgör vid det första anropet vilken sorts Animator-komponent de körs på. Båda gör kontrollerna i samma ordning.

| Typ | Villkor |
| --- | --- |
| Lokal avatar | Huvudkomponenten Animator på den lokala spelarens avatar. |
| Annan spelares avatar | Huvudkomponenten Animator på en annan spelares avatarkopia på den lokala klienten. |
| Prop | En Animator-komponent någonstans under en `CVRSpawnable`. |
| Övriga | Alla andra, inklusive Animator-komponenter i världen och underordnade Animator-komponenter på avatarer. |

Local Only påverkar bara andra spelares avatarer och props. Med alternativet aktiverat körs beteendet på en avatar bara hos bäraren och på en prop bara hos spelaren som spawnade den. För övriga Animator-komponenter, även i världar och på avatarers underordnade Animator-komponenter, ignoreras Local Only och beteendet körs på varje klient som har komponenten.

BodyControl använder ett enklare villkor. Beteendet har bara effekt när dess Animator-komponent finns under den lokala spelaren i hierarkin.

## Vidare läsning [#related]

[Skrivning till parametrar](/avatars/parameter-setters) beskriver övriga sätt att skriva avatarparametrar. [Animator-parametrar](/avatars/animator-parameters) beskriver spelets skrivskyddade kärnparametrar.
