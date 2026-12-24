---
title: "Comportements d’état"
description: "Composants StateMachineBehaviour fournis par le CCK pour les états de l’Animator : Animator Driver, BodyControl et StateMachineCallbackSender, ainsi que leurs règles communes."
tags: [cck, animator, state-behaviours]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "fb239cfa2177"
---

Les comportements d’état sont des scripts associés à un état ou à une sous-machine à états dans un Animator Controller. Attachés à l’état plutôt qu’à un GameObject, ils s’exécutent à l’entrée ou à la sortie de cet état et conviennent aux traitements qui doivent avoir lieu une fois par transition.

Pour en ajouter un, ouvrez le contrôleur dans la fenêtre Animator de Unity, sélectionnez un état et cliquez sur Add Behaviour dans l’Inspector. Un comportement placé sur une sous-machine à états s’applique à tous les états qu’elle contient.

## Comportements du CCK [#behaviours-in-the-cck]

Le CCK fournit trois comportements d’état. Ils appartiennent à l’espace de noms `ABI.CCK.Components` et sont compilés dans `Assembly-CSharp.dll`.

| Comportement | Fonction | Avatars | Props | Mondes |
| --- | --- | --- | --- | --- |
| [Animator Driver](/cck/state-behaviours/animator-driver) | Définit, copie, tire au hasard ou calcule les valeurs de paramètres de l’Animator à l’entrée et à la sortie. | Oui | Oui | Oui |
| [BodyControl](/cck/state-behaviours/body-control) | Active ou désactive l’IK de la tête, du bassin, des bras, des jambes et de la locomotion du joueur local. | Porteur uniquement | Non | Non |
| [StateMachineCallbackSender](/cck/state-behaviours/state-machine-callback-sender) | Transmet l’entrée et la sortie à un CVR Interactable ou à un script Lua. | Récepteurs Lua | Oui | Oui |

Le composant [CVR Animator Driver](/cck/components/cvr-animator-driver) s’attache à un GameObject et copie à chaque image 16 emplacements flottants animés vers d’autres Animator. Le comportement d’état Animator Driver s’attache à un état de l’Animator et exécute une liste de tâches sur les paramètres une fois à l’entrée et une fois à la sortie.

## Entrée et sortie d’état [#enter-and-exit]

Le jeu utilise les fonctions de rappel standard de Unity, `OnStateEnter` et `OnStateExit`. Unity appelle la première au début d’une transition vers l’état, et la seconde à la fin d’une transition depuis cet état. Pendant la transition, l’entrée du nouvel état a donc déjà été appelée tandis que la sortie de l’ancien ne l’a pas encore été. Tenez compte de cet ordre lorsque deux états écrivent dans le même paramètre.

## Type d’Animator [#which-animator-is-running]

À leur première exécution, Animator Driver et StateMachineCallbackSender déterminent le type d’Animator auquel ils sont attachés. Les deux appliquent les vérifications dans le même ordre.

| Type | Critère utilisé par le jeu |
| --- | --- |
| Avatar local | L’Animator est l’Animator principal de l’avatar du joueur local. |
| Avatar distant | L’Animator est l’Animator principal de l’avatar d’un autre joueur sur le client local. |
| Prop | L’Animator se trouve sous un `CVRSpawnable`. |
| Autre | Tous les autres Animator, y compris ceux des mondes et les Animator secondaires des avatars. |

L’option Local Only concerne les avatars distants et les props. Pour un avatar distant, elle réserve l’exécution au porteur. Pour un prop, elle la réserve au joueur qui l’a fait apparaître. Dans les autres cas, y compris pour les Animator de monde et les Animator secondaires d’avatar, l’option est ignorée et le comportement s’exécute sur chaque client qui possède l’Animator.

BodyControl vérifie uniquement que son Animator se trouve sous le joueur local.

## Pages associées [#related]

La page [Écriture des paramètres](/avatars/parameter-setters) détaille les autres mécanismes d’écriture dans les paramètres d’avatar. [Paramètres de l’Animator](/avatars/animator-parameters) recense les paramètres de base que le jeu laisse en lecture seule.
