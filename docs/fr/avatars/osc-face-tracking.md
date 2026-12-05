---
title: "Suivi du visage par OSC"
description: "Comment les paramètres OSC alimentent à la fois l’Animator et le tampon de suivi du visage, avec la liste des paramètres Unified Expressions reconnus par les modules OSC de ChilloutVR (yeux, sourcils, bouche, mâchoire et langue)."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "8ac23679be27"
---

Chaque valeur flottante OSC envoyée à `/avatar/parameters/<Name>` alimente deux files d’attente, celle des paramètres d’Animator de l’avatar et celle des paramètres de suivi du visage. Quand le module OSC de suivi des yeux ou de la bouche est actif, les noms de cette page pilotent donc le suivi du visage, même si votre Animator ne les déclare pas. Les valeurs OSC de type `int` et `bool` mettent seulement à jour le paramètre d’Animator. Les modules OSC des yeux et de la bouche cessent de signaler des données après 5 s sans paramètre reconnu.

## Fonctionnement de la double écriture

`OSCAvatarModule.HandleIncoming` analyse l’adresse et le type de la valeur.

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

L’empreinte du bloc de données de suivi du visage est calculée à partir du dernier segment du chemin, délimité par `/`.

```csharp
ParameterHash = Animator.StringToHash(
    name.LastIndexOf('/') == -1 ? name : name.Substring(name.LastIndexOf('/') + 1));
```

Les adresses `/avatar/parameters/EyeLidRight` et `/avatar/parameters/v2/EyeLidRight` produisent donc la même empreinte pour le suivi du visage. La file d’attente de l’Animator de l’avatar utilise le segment complet (`v2/EyeLidRight`) comme nom de paramètre. Les noms préfixés au format VRC restent ainsi distincts des paramètres d’Animator sans préfixe, sauf si votre avatar déclare un paramètre qui s’appelle exactement `v2/Foo`.

Côté Animator, l’écriture passe toujours par `PlayerSetup.ChangeAnimatorParam(name, value, ParameterChangeSource.OSC)`, comme expliqué dans [Écriture des paramètres](/avatars/parameter-setters/).

## Paramètres des yeux et des sourcils

Le module OSC de suivi des yeux (`ABI_RC.Systems.FaceTracking.Impl.OSCEyeTrackingModule`) reconnaît les noms suivants.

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

`PupilDiameterRight` et `PupilDiameterLeft` remplacent le paramètre unique `PupilDilation` des versions précédentes du jeu. Comme le module établit la plage de valeurs en cours d’exécution, les premières valeurs reçues après son démarrage peuvent produire des résultats irréguliers.

## Bouche, mâchoire et langue (Unified Expressions)

Le module OSC de suivi de la bouche (`ABI_RC.Systems.FaceTracking.Impl.OSCMouthTrackingModule`) associe chaque nom d’Unified Expressions v2 à une expression de la bouche. Il reconnaît les noms suivants.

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

`SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight` et `NeckFlexLeft` sont nouveaux dans la version actuelle du jeu.

### Paramètres bipolaires de la bouche

Certains paramètres contiennent un seul nombre flottant signé. Selon le signe, le module écrit dans l’un ou l’autre des deux emplacements d’expression correspondants.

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

Le paramètre d’Animator reçoit toujours la valeur flottante signée brute. Seul le suivi du visage répartit la valeur entre les deux expressions.

## Délai d’expiration

Les deux modules mémorisent le moment où ils ont reçu leur dernier paramètre reconnu. Après 5 s sans paramètre reconnu, `IsDataAvailable()` renvoie `false` jusqu’à l’arrivée de nouvelles données. La méthode renvoie aussi `false` tant que le serveur OSC est arrêté.

## Paramètres exposés par OSCQuery

Quand le serveur OSC est lié à une adresse, `OSCAvatarModule.SetupOSCQuery` expose tous les paramètres de l’avatar sous `/avatar/parameters/...`. Si le module OSC de suivi des yeux est actif, il ajoute aussi les noms de suivi des yeux préfixés par `v2/` (`v2/EyeLeftX`, `v2/EyeLidRight`, `v2/PupilDiameterRight`, entre autres), même si l’Animator de l’avatar ne les déclare pas. Il en va de même pour le module de suivi de la bouche. Un client OSCQuery distant peut ainsi envoyer les données de suivi du visage via le canal standard `/avatar/parameters/` sans que vous ayez à déclarer chaque expression sur l’avatar.

:::note[À venir dans public-nightly]
Depuis le build 27002562 (2026-11-29), le jeu accepte aussi les données de suivi du visage dans un seul message OSC à l’adresse `/tracking/face/v1`. Son seul argument est un bloc de données de 102 octets exactement, à raison d’un octet par expression Unified Expressions. Les valeurs de 0 à 255 sont ramenées à une plage de 0 à 1. Le module OSC de suivi des yeux lit les 26 premiers octets et le module OSC de suivi de la bouche lit les 76 autres. Le jeu ignore tout bloc d’une autre taille. OSCQuery expose aussi `/avatar/name`, le nom de l’avatar actuel sous forme de chaîne en lecture seule, et `/avatar/avatarfullfacetracking`, un booléen en lecture seule. Ce booléen est vrai si l’avatar prend en charge le suivi du visage, si aucun de ses paramètres synchronisés ne porte un nom préfixé par `v2/` et si un module OSC de suivi des yeux ou de la bouche est actif. L’application qui envoie les données peut lire ce booléen pour choisir entre le bloc de données et le canal `/avatar/parameters/`.
:::
