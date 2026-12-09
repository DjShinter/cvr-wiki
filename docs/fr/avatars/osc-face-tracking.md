---
title: "Suivi du visage par OSC"
description: "Transmission des valeurs OSC à l’Animator et au tampon de suivi du visage, avec la liste complète des paramètres Unified Expressions reconnus par les modules OSC de ChilloutVR pour les yeux, les sourcils, la bouche, la mâchoire et la langue."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "171e8157dead"
---

Toute valeur flottante envoyée par OSC à `/avatar/parameters/<Name>` entre dans deux files d’attente, l’une pour les paramètres de l’Animator de l’avatar et l’autre pour le suivi du visage. Lorsque le suivi des yeux ou de la bouche est assuré par le module OSC correspondant, les valeurs reçues sous les noms indiqués ici pilotent le suivi du visage, que l’Animator déclare ou non ces paramètres. Les valeurs OSC de type `int` et `bool` alimentent uniquement l’Animator. Les modules OSC de suivi oculaire et de suivi de la bouche cessent de signaler des données s’ils ne reçoivent aucun paramètre reconnu pendant 5 s.

## Écriture dans l’Animator et le suivi du visage [#how-the-dual-write-works]

`OSCAvatarModule.HandleIncoming` examine l’adresse et le type de la valeur reçue.

```csharp
if (address.StartsWith("/avatar/parameters/"))
{
    string name = address.Substring("/avatar/parameters/".Length);

    if (arg is int   i) _avatarIntParamQueue.Enqueue(...);
    if (arg is float f)
    {
        _avatarFloatParamQueue.Enqueue(...);
        _faceTrackingParamQueue.Enqueue(new FaceTrackingParameterPayload(name, f));
    }
    if (arg is bool  b) _avatarBoolParamQueue.Enqueue(...);
    // a message with no argument goes to _avatarNullParamQueue and is applied as 1.0
}
```

Pour le bloc de données du suivi du visage, le jeu calcule l’empreinte à partir de la partie du chemin qui suit le dernier `/`.

```csharp
ParameterHash = Animator.StringToHash(
    name.LastIndexOf('/') == -1 ? name : name.Substring(name.LastIndexOf('/') + 1));
```

Les adresses `/avatar/parameters/EyeLidRight` et `/avatar/parameters/v2/EyeLidRight` produisent ainsi la même empreinte pour le suivi du visage. La file d’attente de l’Animator conserve comme nom de paramètre tout ce qui suit le préfixe de l’adresse (`v2/EyeLidRight` dans le second exemple). Un nom préfixé de type VRC ne peut donc atteindre qu’un paramètre déclaré sous le nom préfixé exact, par exemple `v2/Foo`.

L’Animator reçoit toujours ces écritures par `PlayerSetup.ChangeAnimatorParam(name, value, ParameterChangeSource.OSC)`, dont le rôle est décrit dans [Écriture des paramètres](/avatars/parameter-setters/).

## Paramètres des yeux et des sourcils [#eye-and-brow-parameters]

Le tableau recense les noms reconnus par le module OSC de suivi oculaire (`ABI_RC.Systems.FaceTracking.Impl.OSCEyeTrackingModule`).

| Paramètre | Effet |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Direction du regard de chaque œil, de `-1` à `1`. Le module combine les valeurs pour obtenir le point visé et les répartit aussi selon leur signe entre les expressions de regard à gauche, à droite, en haut et en bas. |
| `EyeLidRight`, `EyeLidLeft` | Le clignement vaut `InverseLerp(0.75, 0, value)` avec l’œil complètement fermé à `0`. L’ouverture supplémentaire vaut `InverseLerp(0.75, 1, value)`. |
| `EyeSquintRight`, `EyeSquintLeft` | Plissement de l’œil. La valeur est écrite telle quelle. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Diamètre de la pupille de chaque œil. Le module retient la plus petite et la plus grande valeur reçues. Les valeurs au-dessus du milieu de cette plage dilatent la pupille, celles en dessous la contractent. |
| `BrowPinchRight`, `BrowPinchLeft` | Rapprochement des sourcils. |
| `BrowLowererRight`, `BrowLowererLeft` | Abaissement du sourcil. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Haussement de l’extrémité intérieure du sourcil. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Haussement de l’extrémité extérieure du sourcil. |

Les paramètres `PupilDiameterRight` et `PupilDiameterLeft` remplacent `PupilDilation`, qui était le seul paramètre de dilatation des pupilles dans les anciens builds. Le module établit la plage de valeurs à mesure qu’il reçoit des données, de sorte que la conversion des premières valeurs peut être irrégulière.

## Bouche, mâchoire et langue (Unified Expressions) [#mouth-jaw-tongue-unified-expressions]

Le module OSC de suivi de la bouche (`ABI_RC.Systems.FaceTracking.Impl.OSCMouthTrackingModule`) associe chacun des noms Unified Expressions v2 ci-dessous à une expression de la bouche.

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

Le build actuel introduit `SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight` et `NeckFlexLeft`.

### Paramètres bipolaires de la bouche [#bipolar-mouth-parameters]

Certains paramètres fournissent une seule valeur flottante signée. En fonction du signe, le module écrit dans l’une ou l’autre des deux entrées d’expression Unified Expressions associées au paramètre.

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

Le paramètre de l’Animator reçoit la valeur flottante brute avec son signe. La répartition entre les expressions intervient uniquement dans le suivi du visage.

## Délai de validité des données [#timeout]

Les deux modules gardent en mémoire le moment de la réception du dernier paramètre reconnu. Au bout de 5 s sans nouveau paramètre reconnu, `IsDataAvailable()` renvoie `false` jusqu’à l’arrivée de nouvelles données. La méthode renvoie aussi `false` tant que le serveur OSC est à l’arrêt.

## Paramètres exposés par OSCQuery [#oscquery-surface]

Dès qu’un serveur OSC est lié à une adresse, `OSCAvatarModule.SetupOSCQuery` expose tous les paramètres de l’avatar sous `/avatar/parameters/...`. Si le module actif de suivi oculaire est le module OSC, la méthode ajoute les noms des paramètres oculaires préfixés par `v2/` (`v2/EyeLeftX`, `v2/EyeLidRight`, `v2/PupilDiameterRight`, entre autres), même lorsque l’Animator de l’avatar ne les déclare pas. Le même principe s’applique au module OSC de suivi de la bouche lorsqu’il est actif. Un client OSCQuery distant peut ainsi envoyer les données de suivi du visage par le canal standard `/avatar/parameters/`, sans qu’il soit nécessaire de déclarer chaque expression sur l’avatar.

OSCQuery expose aussi `/avatar/name`, le nom de l’avatar actuel sous forme de chaîne en lecture seule, et `/avatar/avatarfullfacetracking`, un booléen en lecture seule. Celui-ci vaut vrai si l’avatar dispose du suivi du visage, si aucun de ses paramètres synchronisés ne porte un nom qui commence par `v2/` ou contient `/v2/`, et si un module OSC de suivi oculaire ou de suivi de la bouche est en cours d’exécution. L’application émettrice peut consulter ce booléen pour choisir entre le bloc de données décrit ci-dessous et le canal `/avatar/parameters/`.

## Bloc de données de suivi du visage [#face-blob]

Le jeu accepte aussi les données de suivi du visage dans un seul message OSC à l’adresse `/tracking/face/v1`. Son unique argument est un bloc de données de 102 octets exactement, à raison d’un octet par expression Unified Expressions. La plage de 0 à 255 est ramenée à l’intervalle de 0 à 1. Le module OSC de suivi oculaire lit les 26 premiers octets et celui de suivi de la bouche les 76 suivants. Le jeu ignore les blocs de toute autre longueur et les messages qui contiennent plusieurs arguments.
