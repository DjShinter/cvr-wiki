---
title: "Suivi du visage par OSC"
description: "Transmission du suivi du visage à l’avatar par OSC : les flottants sur /avatar/parameters alimentent l’Animator et le suivi du visage, noms reconnus pour les yeux et les Unified Expressions, préfixe v2/, délai de validité, OSCQuery et ordre des octets du bloc de données."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "035d3e909d4f"
---

Les applications de suivi du visage sur le PC peuvent animer le visage de l’avatar par OSC de deux façons, soit en envoyant des flottants individuels à l’adresse `/avatar/parameters/<Name>`, soit en envoyant un seul bloc de données de 102 octets à l’adresse `/tracking/face/v1`. Le jeu accepte les deux formats lorsque OSC est sélectionné comme module de suivi du visage, et l’avatar restitue les expressions grâce à ses composants [CVR Face Tracking](/cck/components/cvr-face-tracking). Cette page recense les noms et l’ordre des octets. Les ports et les autres adresses sont décrits dans la page [OSC](/avatars/osc/).

## Activation [#turning-it-on]

Sélectionnez OSC dans Settings > Implementation > Face tracking > Eye Tracking Module et Mouth Tracking Module. Les deux modules peuvent être choisis indépendamment. OSC doit également être activé (voir [OSC](/avatars/osc/)). Un module OSC fournit des données uniquement lorsque le serveur OSC fonctionne et cesse d’en fournir 5 s après la dernière valeur reconnue, jusqu’à la réception de nouvelles données. Les types de [flux de paramètres](/avatars/parameter-streams/) Local Player Eye Tracking et Local Player Mouth Tracking lisent le même état.

## Transmission des flottants à l’Animator et au suivi du visage [#floats-feed-the-animator-and-face-tracking]

Chaque flottant envoyé à `/avatar/parameters/<Name>` a deux effets. Il est écrit dans le paramètre de l’Animator qui porte exactement ce nom, si l’avatar le déclare, comme pour toute écriture OSC. Il est également transmis aux modules OSC de suivi du visage actifs, qui reconnaissent la partie du nom située après le dernier `/`. Les adresses `/avatar/parameters/EyeLidRight` et `/avatar/parameters/v2/EyeLidRight` pilotent donc toutes deux la valeur de suivi du visage correspondant à `EyeLidRight`, que l’Animator déclare ou non ces paramètres.

Dans l’Animator, c’est le nom complet qui compte. `v2/EyeLidRight` écrit uniquement dans un paramètre nommé exactement `v2/EyeLidRight`. Les noms préfixés ne risquent donc jamais d’entrer en conflit avec les paramètres sans préfixe de l’avatar. Les entiers, les booléens et les messages sans argument agissent uniquement sur le paramètre de l’Animator. Le suivi du visage accepte exclusivement les flottants.

## Paramètres des yeux et des sourcils [#eye-and-brow-parameters]

Le module OSC de suivi oculaire reconnaît les noms suivants.

| Paramètre | Effet |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Direction du regard de chaque œil, de `-1` à `1`. Les valeurs sont combinées pour déterminer le point visé et réparties selon leur signe entre les expressions de regard à gauche, à droite, en haut et en bas. |
| `EyeLidRight`, `EyeLidLeft` | À `0`, l’œil est fermé, à `0.75`, il est ouvert et détendu et à `1`, il est grand ouvert. La fermeture va de `0.75` à `0` et l’ouverture supplémentaire de `0.75` à `1`. |
| `EyeSquintRight`, `EyeSquintLeft` | Plissement de l’œil. La valeur est écrite telle quelle. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Diamètre de la pupille de chaque œil. Le module retient la plus petite et la plus grande valeur reçues. Les valeurs supérieures au milieu de cette plage commandent la dilatation de la pupille et les valeurs inférieures sa contraction. |
| `BrowPinchRight`, `BrowPinchLeft` | Rapprochement des sourcils. |
| `BrowLowererRight`, `BrowLowererLeft` | Abaissement du sourcil. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Haussement de l’extrémité intérieure du sourcil. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Haussement de l’extrémité extérieure du sourcil. |

`PupilDiameterRight` et `PupilDiameterLeft` remplacent le paramètre unique `PupilDilation` des anciens builds du jeu. Le module détermine sa plage de valeurs au fil de son utilisation, de sorte que la conversion des premières valeurs après son démarrage peut être irrégulière.

## Bouche, mâchoire et langue (Unified Expressions) [#mouth-jaw-and-tongue-unified-expressions]

Le module OSC de suivi de la bouche associe chaque nom Unified Expressions v2 à une expression de la bouche. Il reconnaît les noms suivants.

```text
NoseSneerRight       NoseSneerLeft
NasalDilationRight   NasalDilationLeft
NasalConstrictRight  NasalConstrictLeft
CheekSquintRight     CheekSquintLeft
JawOpen              MouthClosed
JawClench            JawMandibleRaise
LipSuckUpperRight    LipSuckUpperLeft
LipSuckLowerRight    LipSuckLowerLeft
LipSuckCornerRight   LipSuckCornerLeft
LipFunnelUpperRight  LipFunnelUpperLeft
LipFunnelLowerRight  LipFunnelLowerLeft
LipPuckerUpperRight  LipPuckerUpperLeft
LipPuckerLowerRight  LipPuckerLowerLeft
MouthUpperUpRight    MouthUpperUpLeft
MouthLowerDownRight  MouthLowerDownLeft
MouthUpperDeepenRight MouthUpperDeepenLeft
MouthCornerPullRight MouthCornerPullLeft
MouthCornerSlantRight MouthCornerSlantLeft
MouthDimpleRight     MouthDimpleLeft
MouthFrownRight      MouthFrownLeft
MouthStretchRight    MouthStretchLeft
MouthRaiserUpper     MouthRaiserLower
MouthPressRight      MouthPressLeft
MouthTightenerRight  MouthTightenerLeft
TongueOut            TongueRoll
TongueTwistRight     TongueTwistLeft
SoftPalateClose      ThroatSwallow
NeckFlexRight        NeckFlexLeft
```

`SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight` et `NeckFlexLeft` font leur apparition dans le build actuel du jeu.

### Paramètres signés de la bouche [#signed-mouth-parameters]

Certains paramètres sont constitués d’un seul flottant signé que le module répartit entre deux expressions en fonction de son signe.

| Paramètre | Effet d’une valeur positive | Effet d’une valeur négative |
|-----------|-----------------------|-----------------------|
| `CheekPuffSuckRight` | joue droite gonflée | joue droite creusée |
| `CheekPuffSuckLeft` | joue gauche gonflée | joue gauche creusée |
| `JawX` | mâchoire à droite | mâchoire à gauche |
| `JawZ` | mâchoire vers l’avant | mâchoire vers l’arrière |
| `MouthUpperX` | haut de la bouche vers la droite | haut de la bouche vers la gauche |
| `MouthLowerX` | bas de la bouche vers la droite | bas de la bouche vers la gauche |
| `TongueX` | langue à droite | langue à gauche |
| `TongueY` | langue vers le haut | langue vers le bas |
| `TongueArchY` | langue courbée vers le haut | langue courbée vers le bas |
| `TongueShape` | forme positive | forme négative |

Si l’avatar déclare l’un de ces noms, son paramètre de l’Animator reçoit toujours le flottant brut avec son signe. La répartition entre les expressions intervient uniquement dans le suivi du visage.

## OSCQuery [#oscquery]

OSCQuery répertorie tous les paramètres déclarés par l’avatar sous `/avatar/parameters/`. Tant que le module OSC de suivi oculaire fonctionne, la liste contient aussi `v2/EyeLeftX`, `v2/EyeLeftY`, `v2/EyeRightX`, `v2/EyeRightY`, `v2/EyeLidRight` et `v2/EyeLidLeft`. Si l’avatar possède un composant CVR Face Tracking, OSCQuery ajoute les autres noms de paramètres oculaires préfixés par `v2/` (`v2/EyeSquintRight`, `v2/PupilDiameterRight`, etc.) tant que le module OSC de suivi oculaire fonctionne, ainsi que tous les noms de paramètres de la bouche préfixés par `v2/` tant que le module OSC de suivi de la bouche fonctionne. Un nom est omis lorsqu’un paramètre propre à l’avatar se termine déjà par ce nom. Une application compatible avec OSCQuery trouve ainsi une adresse pour chaque expression, même si l’avatar ne les déclare pas.

OSCQuery répertorie aussi `/avatar/avatarfullfacetracking`, un booléen en lecture seule qui vaut vrai lorsque l’avatar possède un composant CVR Face Tracking, qu’aucun paramètre synchronisé ne porte un nom commençant par `v2/` ou contenant `/v2/`, et qu’un module OSC de suivi oculaire ou de suivi de la bouche fonctionne. L’application émettrice peut lire cet indicateur (le jeu l’envoie également après chaque changement d’avatar) pour choisir entre le bloc de données de suivi du visage et le canal `/avatar/parameters/`.

## Bloc de données de suivi du visage [#face-blob]

Le jeu accepte également les données de suivi du visage dans un seul message OSC à l’adresse `/tracking/face/v1`, dont l’unique argument est un bloc de données de 102 octets exactement, à raison d’un octet par expression Unified Expressions. Les valeurs de `0` à `255` sont ramenées à l’intervalle de `0` à `1`. Le module OSC de suivi oculaire lit les 26 premiers octets et celui de suivi de la bouche les 76 suivants. Le jeu ignore les blocs de toute autre longueur et les messages qui contiennent plusieurs arguments. Lorsque plusieurs blocs arrivent au cours d’une même image, seul le plus récent est utilisé. La direction du regard est calculée à partir des quatre expressions d’orientation du regard de chaque œil.

| Octets | Expressions, dans l’ordre |
|-------|------------------|
| `0` à `7` | EyeLookOutRight, EyeLookInRight, EyeLookUpRight, EyeLookDownRight, EyeLookOutLeft, EyeLookInLeft, EyeLookUpLeft, EyeLookDownLeft |
| `8` à `9` | EyeClosedRight, EyeClosedLeft |
| `10` à `13` | EyeDilationRight, EyeDilationLeft, EyeConstrictRight, EyeConstrictLeft |
| `14` à `17` | EyeSquintRight, EyeSquintLeft, EyeWideRight, EyeWideLeft |
| `18` à `25` | BrowPinchRight, BrowPinchLeft, BrowLowererRight, BrowLowererLeft, BrowInnerUpRight, BrowInnerUpLeft, BrowOuterUpRight, BrowOuterUpLeft |
| `26` à `35` | NasalDilationRight, NasalDilationLeft, NasalConstrictRight, NasalConstrictLeft, CheekSquintRight, CheekSquintLeft, CheekPuffRight, CheekPuffLeft, CheekSuckRight, CheekSuckLeft |
| `36` à `43` | JawOpen, JawRight, JawLeft, JawForward, JawBackward, JawClench, JawMandibleRaise, MouthClosed |
| `44` à `57` | LipSuckUpperRight, LipSuckUpperLeft, LipSuckLowerRight, LipSuckLowerLeft, LipSuckCornerRight, LipSuckCornerLeft, LipFunnelUpperRight, LipFunnelUpperLeft, LipFunnelLowerRight, LipFunnelLowerLeft, LipPuckerUpperRight, LipPuckerUpperLeft, LipPuckerLowerRight, LipPuckerLowerLeft |
| `58` à `65` | MouthUpperUpRight, MouthUpperUpLeft, MouthUpperDeepenRight, MouthUpperDeepenLeft, NoseSneerRight, NoseSneerLeft, MouthLowerDownRight, MouthLowerDownLeft |
| `66` à `85` | MouthUpperRight, MouthUpperLeft, MouthLowerRight, MouthLowerLeft, MouthCornerPullRight, MouthCornerPullLeft, MouthCornerSlantRight, MouthCornerSlantLeft, MouthFrownRight, MouthFrownLeft, MouthStretchRight, MouthStretchLeft, MouthDimpleRight, MouthDimpleLeft, MouthRaiserUpper, MouthRaiserLower, MouthPressRight, MouthPressLeft, MouthTightenerRight, MouthTightenerLeft |
| `86` à `101` | TongueOut, TongueUp, TongueDown, TongueRight, TongueLeft, TongueRoll, TongueBendDown, TongueCurlUp, TongueSquish, TongueFlat, TongueTwistRight, TongueTwistLeft, SoftPalateClose, ThroatSwallow, NeckFlexRight, NeckFlexLeft |

## Vérification [#testing]

Activez Settings > Implementation > OSC > Enable Verbose Logging et recherchez la ligne `[Receiving] Found handler and Queued action for /tracking/face/v1` ou les adresses des paramètres utilisés dans le journal du jeu (voir [OSC](/avatars/osc/#testing-your-setup)). Les autres joueurs voient les mouvements du visage uniquement lorsqu’ils sont proches du joueur qui porte l’avatar et le regardent, voir [Échelle et masquage des avatars](/avatars/scaling-and-culling/#network-ik-interest).
