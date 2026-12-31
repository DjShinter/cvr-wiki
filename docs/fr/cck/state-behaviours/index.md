---
title: "Comportements d’état"
description: "Les StateMachineBehaviours fournis par le CCK pour les états de l’Animator, Animator Driver, BodyControl et StateMachineCallbackSender, ainsi que leurs règles communes."
tags: [cck, animator, state-behaviours]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "d201a159476d"
---

Les comportements d’état sont des scripts associés à un état ou à une sous-machine à états d’un Animator Controller plutôt qu’à un GameObject. Ils s’exécutent quand l’Animator entre dans cet état ou en sort. Ils conviennent donc aux traitements à effectuer une seule fois par transition, plutôt qu’à chaque image.

Pour en ajouter un, ouvrez le contrôleur d’animation dans la fenêtre Animator de Unity, sélectionnez un état et cliquez sur Add Behaviour dans l’Inspector. Un comportement associé à une sous-machine à états s’applique à chacun des états qu’elle contient.

## Comportements du CCK [#behaviours-in-the-cck]

Le CCK fournit trois comportements d’état.

| Comportement | Fonction | Avatars | Props | Mondes |
| --- | --- | --- | --- | --- |
| [Animator Driver](/cck/state-behaviours/animator-driver) | Définit, copie, tire au hasard ou calcule les valeurs des paramètres de l’Animator à l’entrée et à la sortie d’un état. | Oui | Oui | Oui |
| [BodyControl](/cck/state-behaviours/body-control) | Active ou désactive l’IK de la tête, du bassin, des bras, des jambes et de la locomotion du joueur local. | Porteur uniquement | Non | Non |
| [StateMachineCallbackSender](/cck/state-behaviours/state-machine-callback-sender) | Transmet les événements d’entrée et de sortie à un composant CVR Interactable ou à un script Lua. | Récepteurs Lua | Oui | Oui |

Le composant [CVR Animator Driver](/cck/components/cvr-animator-driver) est distinct du comportement d’état Animator Driver. Le premier se place sur un GameObject et copie à chaque image 16 valeurs flottantes animées vers d’autres Animator. Le second se place sur un état de l’Animator et exécute une liste de tâches sur les paramètres, une fois à l’entrée et une fois à la sortie.

## Entrée et sortie d’état [#enter-and-exit]

Les comportements s’exécutent lorsque Unity entre dans l’état ou en sort. Les tâches d’entrée se lancent au début de la transition vers l’état et les tâches de sortie à la fin de la transition qui le quitte. En cours de transition, le traitement d’entrée du nouvel état a donc déjà eu lieu, tandis que le traitement de sortie de l’ancien état reste à exécuter. Tenez compte de cet ordre lorsque deux états modifient un même paramètre.

## Type d’Animator [#which-animator-is-running]

Animator Driver et StateMachineCallbackSender identifient à leur première exécution le type d’Animator auquel ils sont associés, dans l’ordre suivant.

| Type | Animator concernés |
| --- | --- |
| Avatar local | L’Animator principal de l’avatar du joueur local. |
| Avatar distant | L’Animator principal de l’avatar d’un autre joueur sur le client local. |
| Prop | Tout Animator situé dans la hiérarchie d’un `CVRSpawnable`. |
| Autre | Tous les autres, notamment les Animator de monde et les Animator secondaires de tout avatar. |

L’option Local Only agit uniquement sur les types Avatar distant et Prop. Pour un avatar distant, elle empêche l’exécution du comportement sur les clients autres que celui du porteur. Pour un prop, elle la réserve au joueur qui l’a fait apparaître. Pour les autres Animator, notamment ceux des mondes et les Animator secondaires d’avatar, le comportement s’exécute sur chaque client où l’Animator est présent, quel que soit le réglage Local Only.

BodyControl applique un critère plus simple. Il agit uniquement si son Animator se trouve dans la hiérarchie du joueur local.

## Pages associées [#related]

La page [Écriture des paramètres](/avatars/parameter-setters) présente tous les autres mécanismes qui écrivent dans les paramètres d’avatar. La page [Paramètres de l’Animator](/avatars/animator-parameters) recense les paramètres de base que le jeu maintient en lecture seule.
