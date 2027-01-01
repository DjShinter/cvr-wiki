---
title: "Paramètres de l’Animator"
description: "Paramètres d’avatar lus ou écrits par ChilloutVR : les 25 paramètres de base de l’Animator, transmission aux autres joueurs, préfixe local # et scripts."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "804767c9132e"
---

Le jeu pilote 25 paramètres de l’Animator d’un avatar. Il suffit de déclarer un paramètre avec le nom correspondant dans le contrôleur d’animation pour que le jeu le renseigne. Les scripts, OSC et le menu Advanced Settings ne peuvent pas y écrire de valeur. Chez les autres joueurs, les valeurs proviennent des données de mouvement du porteur de l’avatar ou sont calculées par le client destinataire. La synchronisation des autres paramètres passe par [Advanced Avatar Settings](/avatars/aas-bookkeeping/).

## Paramètres de base [#core-parameters]

Les 25 paramètres de base sont en lecture seule pour tous les autres [mécanismes d’écriture](/avatars/parameter-setters/). La colonne Type indique la nature de la valeur écrite par le jeu. Si un paramètre de base est déclaré avec un autre type, le jeu convertit la valeur comme pour toute écriture : il arrondit les Int, fixe les Bool à `true` à partir de `0.5`, et active les Trigger à partir de `0.5` ou les réinitialise en dessous de ce seuil. Le contrôleur `AvatarAnimator` fourni par défaut par le CCK déclare `Emote` et `Toggle` comme Float et `CancelEmote` comme Trigger.

| Nom | Type | Transmission aux autres joueurs | Remarques |
| --- | --- | --- | --- |
| `MovementX` | `float` | données de mouvement | Commande de déplacement latéral. Pour le joueur local, la valeur correspond à la commande multipliée par le multiplicateur de sprint, puis divisée par le multiplicateur de sprint du monde. La marche reste ainsi en dessous de `1.0` et le sprint atteint `1.0`. |
| `MovementY` | `float` | données de mouvement | Commande de déplacement vers l’avant, avec la même mise à l’échelle. |
| `Grounded` | `bool` | indicateur de mouvement | Vrai lorsque le joueur est au sol, nage, est assis ou est en pause. |
| `Crouching` | `bool` | indicateur de mouvement | État accroupi. |
| `Prone` | `bool` | indicateur de mouvement | État allongé. |
| `Flying` | `bool` | indicateur de mouvement | Vrai pendant le vol ou l’utilisation des commandes en apesanteur. |
| `Sitting` | `bool` | indicateur de mouvement | Vrai lorsque le joueur occupe un siège. |
| `Swimming` | `bool` | indicateur de mouvement | Vrai tant que le contrôleur utilise l’animation de nage. |
| `GestureLeft` | `float` | données de mouvement | Geste de la main gauche, voir [Gestes des mains](/avatars/hand-gestures/). |
| `GestureRight` | `float` | données de mouvement | Geste de la main droite. |
| `GestureLeftIdx` | `int` | calcul local | Valeur de `GestureLeft` arrondie à l’entier le plus proche, écrite à chaque écriture de `GestureLeft`. |
| `GestureRightIdx` | `int` | calcul local | Même calcul pour la main droite. |
| `Toggle` | `int` | données de mouvement (octet) | État de bascule sélectionné, de `0` à `7`. |
| `Emote` | `int` | données de mouvement (octet) | `0` ne joue aucune emote et les valeurs de `1` à `8` jouent les animations `Emote1` à `Emote8`. Pour le joueur local, la valeur revient à `0` après 0,1 s. |
| `CancelEmote` | `bool` | calcul local | Activé lorsqu’une emote doit s’arrêter. Les copies distantes le calculent à chaque image (voir ci-dessous). |
| `AFK` | `bool` | indicateur de mouvement | Vrai quand la détection d’absence en VR est activée et que le casque est retiré, ou quand la bascule AFK est utilisée. |
| `IsLocal` | `bool` | calcul local | `true` sur l’avatar local, `false` sur chaque copie distante. |
| `IsFriend` | `bool` | calcul local | Indique si le joueur qui observe l’avatar est ami avec celui qui le porte. Toujours `false` sur l’avatar local. |
| `DistanceTo` | `float` | calcul local | Distance du joueur local à cet avatar, en mètres. `0` sur l’avatar local. |
| `VisemeIdx` | `int` | calcul local | Visème actuel, de `0` à `14`, issu de la synchronisation labiale du client destinataire. |
| `VisemeLoudness` | `float` | calcul local | Intensité du visème. En mode de synchronisation labiale par visèmes, elle vaut `1 - peak` lorsque le visème vaut `0` (silence). Inversez-la pour obtenir une courbe qui monte lorsque le joueur parle. En mode à un seul blendshape ou avec un os de mâchoire, elle correspond au poids brut. |
| `VelocityX` | `float` | calcul local | Vitesse sur l’axe X dans le repère du monde : vitesse du contrôleur sur l’avatar local, vitesse de la racine reçue par le réseau sur les avatars distants. |
| `VelocityY` | `float` | calcul local | Vitesse sur l’axe Y (vertical) dans le repère du monde. |
| `VelocityZ` | `float` | calcul local | Vitesse sur l’axe Z dans le repère du monde. |
| `IsAnimatorEnabled` | `bool` | calcul local | `true` dès l’initialisation. Sur les avatars distants, la valeur passe à `false` tant que le jeu masque l’avatar (hors champ, distance ou rang). |

Ne comptez pas sur les valeurs par défaut des paramètres de base définies dans le contrôleur d’animation. Le jeu les remplace par ses propres valeurs à l’initialisation de l’avatar, après l’insertion d’une animation de siège ou de mort dans un [emplacement de remplacement](/avatars/override-slots-and-layers/), lorsque le réglage Dehumanize Remote Avatars d’un autre joueur retire ou rétablit le rig humanoïde de l’avatar et lorsqu’un avatar distant masqué redevient visible. À l’initialisation, `IsAnimatorEnabled` vaut `true` pour tous les avatars, y compris l’avatar local, et `DistanceTo` vaut `-1` jusqu’à sa première mise à jour. En Lua, `Player.Core` renvoie `GestureLeftIdx` et `GestureRightIdx` même si le contrôleur ne les déclare pas.

### Évolution des paramètres de base [#what-changed]

`Swimming`, `AFK` et `IsAnimatorEnabled` font désormais partie des paramètres de base. Dans les versions antérieures du jeu, `Swimming` et `AFK` étaient modifiables et restaient locaux. Ils sont maintenant en lecture seule et parviennent aux autres joueurs par les indicateurs de mouvement. `IsAnimatorEnabled` est nouveau.

Le CCK 4.0.4 exclut `IsAnimatorEnabled` du budget de synchronisation des paramètres avancés de l’avatar.

## Transmission des paramètres de base aux autres joueurs [#how-core-values-reach-other-players]

Les données de mouvement du joueur transmettent `MovementX`, `MovementY`, `GestureLeft` et `GestureRight` sous forme de nombres flottants, `Emote` et `Toggle` sous forme d’octets et `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `Swimming` et `AFK` sous forme d’indicateurs codés sur un bit. Chaque client distant écrit ces valeurs dans sa copie de l’avatar à chaque image. Les clients destinataires calculent eux-mêmes `CancelEmote` au lieu d’appliquer la valeur du porteur (voir ci-dessous).

Il existe une exception pendant les animations de mort en combat. Les copies distantes cessent alors d’appliquer les valeurs de `Grounded` et `Emote` issues des données de mouvement jusqu’à la fin de l’animation.

Chaque client destinataire calcule les autres valeurs à partir de son propre état : `GestureLeftIdx`, `GestureRightIdx`, `CancelEmote`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` et `IsAnimatorEnabled`.

Sur l’avatar local, `CancelEmote` vaut `true` lorsqu’une emote est en cours et que le joueur actionne une commande de déplacement. Pour les avatars distants, la mise à jour à chaque image fixe `CancelEmote` à `true` uniquement lorsqu’une emote est en cours, que le joueur actionne une commande de déplacement et qu’aucune animation de mort en combat ne se joue. Dans les autres cas, la valeur est `false`. Le jeu force aussi la valeur à `true` lorsqu’un avatar distant masqué redevient visible, ainsi qu’au début et à la fin d’une animation de mort, jusqu’à la prochaine mise à jour normale. Avant la version 2026.4.0, les clients destinataires appliquaient la valeur de `CancelEmote` issue des données de mouvement du porteur de l’avatar.

## Préfixe `#` des paramètres locaux [#local-only--prefix]

Un paramètre dont le nom commence par `#` reste local. Les paramètres locaux et de type `Trigger` ne sont jamais synchronisés et ne consomment aucune part du budget AAS. Utilisez un nom commençant par `#` pour l’état d’un menu, les bascules de débogage ou toute autre valeur qui doit rester sur le client local.

## Synchronisation des autres paramètres par AAS [#everything-else-aas-sync]

Un paramètre est synchronisé par Advanced Avatar Settings s’il n’est ni local, ni de type Trigger, ni un paramètre de base et qu’aucune courbe d’animation ne le pilote, à condition que la case Advanced Settings du composant [CVR Avatar](/cck/components/cvr-avatar) soit cochée et que le paramètre tienne dans le budget de 3 200 bits. La page [Synchronisation AAS](/avatars/aas-bookkeeping/) détaille ces critères.

## Accès depuis les scripts [#scripting-view]

Les scripts Lua peuvent lire une partie de ces paramètres via `Player.Core` (voir [PlayerAPI](/lua/api/player-api#core-parameters)) : `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness` et `AFK`.

`IsLocal`, `IsFriend`, `IsAnimatorEnabled` et `VelocityX/Y/Z` ne figurent pas dans `Player.Core`. Si l’avatar les déclare, lisez-les directement sur l’avatar avec `Avatar.GetParameterAsBool` ou `GetParameterAsFloat`.

Les scripts WASM des mondes et des props peuvent lire les paramètres de base de n’importe quel joueur sur l’`Animator` à la racine de son avatar, mais ne peuvent pas les modifier. Récupérez l’avatar avec `GetWornAvatar()` sur un `CVR.Player` et sa racine avec `GetRootObject()`, puis appelez `GetComponent<Animator>()` et `GetFloat`, `GetBool` ou `GetInteger`. Vérifiez à chaque étape si le résultat vaut `null`, car l’avatar du joueur peut ne pas être chargé sur ce client. Il peut être en cours de chargement, bloqué ou filtré, remplacé de force par son Lookalike ou déchargé après avoir été masqué un certain temps. Un joueur masqué uniquement en raison de la distance ou du réglage Max Shown Avatar Limit de l’observateur apparaît sous forme de [Lookalike](/avatars/lookalikes), mais `GetWornAvatar()` renvoie toujours son avatar jusqu’à ce que le jeu le décharge (Unload Hidden Avatars After, 60 secondes par défaut). Dans le cas d’un joueur masqué par Cull Avatars by View, la méthode continue de renvoyer l’avatar, car le masquage hors champ ne provoque jamais son déchargement. Dans les deux cas, la racine est inactive et les paramètres de base cessent d’être actualisés jusqu’à ce que l’avatar redevienne visible (voir [Échelle et masquage des avatars](/avatars/scaling-and-culling#what-happens-when-an-avatar-is-culled)). Récupérez de nouveau l’Animator à chaque utilisation, car il est remplacé lorsque le joueur change d’avatar ou qu’un avatar masqué est rechargé. La lecture d’un paramètre absent du contrôleur renvoie `0`. Les méthodes d’écriture lèvent une exception parce que l’avatar est extérieur au contenu du script (`... requires Self scope, the target object is ExternalContent.`). Dans un script d’avatar, `GetComponent` et les méthodes de lecture lèvent également une exception, comme tout appel soumis à un contrôle d’accès (voir [Mécanismes d’écriture des paramètres](/avatars/parameter-setters/#wasm-scripts)).

Ce script de monde ou de prop écrit une ligne dans le journal à chaque image lorsque le joueur local pointe du doigt avec la main gauche et que `Grounded` vaut vrai.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class GestureReader : WasmBehaviour
{
    void Update()
    {
        Player local = LocalPlayer.PlayerObject;
        if (local == null) return;
        CVR.Avatar avatar = local.GetWornAvatar();
        if (avatar == null) return;
        GameObject root = avatar.GetRootObject();
        if (root == null) return;
        Animator animator = root.GetComponent<Animator>();
        if (animator == null) return;

        int left = Mathf.RoundToInt(animator.GetFloat("GestureLeft"));
        if (left == 4 && animator.GetBool("Grounded"))
        {
            Debug.Log("Pointing with the left hand");
        }
    }
}
```

Pour observer les valeurs pendant les tests, utilisez un moniteur OSC sur le port d’envoi du jeu. Le jeu transmet via OSC chaque paramètre déclaré lorsque sa valeur change, y compris les paramètres de base (voir [OSC](/avatars/osc/)).
