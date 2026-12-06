---
title: Commandes de CVR
description: "CVR.CVRInput permet à tous les scripts de lire les commandes de déplacement et d’orientation du regard ainsi que l’état des boutons du joueur local. Les scripts de monde peuvent aussi remplacer ces valeurs."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "ad6a08bdee09"
---

Dans un monde, un prop ou un avatar, un script peut lire les commandes du joueur local avec `CVR.CVRInput`. L’API donne accès aux commandes de déplacement, d’orientation du regard, d’interaction et de préhension ainsi qu’à l’état des boutons, avec les valeurs du cycle précédent et les écarts d’un cycle à l’autre. Les méthodes `Set*` permettent à un script de monde de remplacer ces valeurs. Le jeu applique les valeurs de remplacement uniquement si elles proviennent de la machine virtuelle (VM) du monde et que le monde définit `OnInputReady`.

À chaque cycle de mise à jour des commandes, l’hôte copie une structure `CVRInputStruct` dans la mémoire du module. Le script la lit directement, sans passer par une fonction hôte et donc sans coût d’appel à l’hôte.

## Fonctionnement [#how-it-works]

À chaque image, `CVRInputModuleWasm` récupère les valeurs du gestionnaire de commandes et les place dans une structure `CVRInputStruct`. Le module effectue cette opération dans `Update_Interaction`, puis déclenche `OnInputReady`, que chaque `WasmVM` traite dans `CallOnInputReady` selon les étapes suivantes.

1. À l’initialisation, la VM appelle une seule fois la fonction exportée `CVR_Input_GetInputPointer()` pour obtenir l’adresse où le module invité conserve l’état des commandes.
2. À chaque cycle de mise à jour des commandes, si la VM fonctionne encore et que des comportements sont actifs, l’hôte reporte la structure du cycle précédent dans l’emplacement qui lui est réservé, juste après la structure courante, avant d’écrire les nouvelles valeurs.
3. Si des comportements de la VM définissent `OnInputReady`, l’hôte appelle `CVR_WasmBehaviour_OnInputReady` pour l’ensemble des comportements actifs.
4. Après cet appel, l’hôte relit la structure de la seule VM du monde (`ScriptContext.RunningInWorld`) et l’affecte à `CVRInputModuleWasm.Instance.Input`. Le module écrit ensuite ces valeurs dans le gestionnaire de commandes, de sorte que les valeurs de remplacement pilotent le joueur.

Dans les VM des props et des avatars, le traitement se limite aux étapes 1 à 3. La lecture des commandes reste possible, et les valeurs écrites par les scripts restent dans la mémoire de leur VM, sans effet sur le jeu. Cette API permet notamment aux scripts de prop de lire les clics, puisque `UnityEngine.Input` ne dispose d’aucune liaison pour les props et y renvoie toujours `0` ou `false`.

## Correspondance des boutons [#which-button-is-which]

| Champ et bit du bouton | Mode bureau (affectations par défaut) | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Bouton gauche de la souris (action Interact) | Gâchette de la manette droite |
| `GripRight`, `CVRButton.GripRight` | Bouton droit de la souris (action Grab) | Commande de préhension de la manette droite |
| `InteractLeft`, `GripLeft` | Sans affectation à la souris | Gâchette et commande de préhension de la manette gauche |

En mode bureau, `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse` renseigne les champs d’interaction et de préhension du gestionnaire de commandes à partir des actions `Interact` et `Grab` de `DesktopControls`, associées respectivement à `<Mouse>/leftButton` et `<Mouse>/rightButton`. Tous ces éléments se trouvent dans `Assembly-CSharp.dll`. Les valeurs sont binaires en mode bureau (`0` ou `1`) et analogiques en VR.

`CVRInput` ne signale ni qu’un menu est ouvert ni qu’une saisie de texte est en cours. Il reste à confirmer si le jeu remet déjà à zéro les valeurs d’interaction et de préhension lorsqu’un menu a le focus. Pour qu’un prop ignore les clics destinés à un menu, consultez le [guide des scripts de props](../prop-scripting.md#read-clicks-on-desktop-and-in-vr).

## Lecture des commandes [#reading]

```csharp
// Buttons
// WasPressedThisFrame and WasReleasedThisFrame both fire on any change, see Caveats
bool jumpPressed = CVRInput.GetButtonDown(CVRButton.Jump) && !CVRInput.WasButtonDown(CVRButton.Jump);
bool sprinting = CVRInput.GetButtonDown(CVRButton.Sprint);     // held now
bool wasSprinting = CVRInput.WasButtonDown(CVRButton.Sprint);  // held last frame

// Analog
Vector3 move  = CVRInput.Movement;
Vector2 look  = CVRInput.Look;
float trigger = CVRInput.InteractRight;   // 0..1
float grip    = CVRInput.GripLeft;        // 0..1

// Previous frame and delta
Vector3 lastMove  = CVRInput.LastMovement;
Vector3 moveDelta = CVRInput.MovementDelta;
```

| Valeur actuelle | Valeur précédente | Écart |
| --- | --- | --- |
| `Movement` (`Vector3`) | `LastMovement` | `MovementDelta` |
| `Look` (`Vector2`) | `LastLook` | `LookDelta` |
| `InteractRight` / `InteractLeft` (`float`) | `LastInteractRight` / `LastInteractLeft` | `InteractRightDelta` / `InteractLeftDelta` |
| `GripRight` / `GripLeft` (`float`) | `LastGripRight` / `LastGripLeft` | `GripRightDelta` / `GripLeftDelta` |

Les lectures effectuées dans `Update` et les événements suivants renvoient les valeurs du dernier cycle de mise à jour des commandes.

## Comportement des méthodes et des écarts dans le module 0.0.86 [#caveats-in-module-0086]

Dans le module WASM 0.0.86 du CCK, les méthodes et propriétés du tableau renvoient des valeurs différentes de celles que leur nom laisse attendre.

| Membre | Valeur renvoyée |
| --- | --- |
| `GetButtonDown(b)` | `true` tant que le bouton est enfoncé, dès le cycle où il a été pressé |
| `WasButtonDown(b)` | `true` si le bouton était enfoncé à la mise à jour précédente |
| `WasPressedThisFrame(b)` | `true` si le bouton a changé d’état depuis la dernière mise à jour, à l’appui comme au relâchement |
| `WasReleasedThisFrame(b)` | La même valeur que `WasPressedThisFrame(b)` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` et les autres écarts | La valeur précédente moins la valeur actuelle, ce qui inverse le signe par rapport à un écart classique |

Pour détecter un appui ou un relâchement, comparez les états du bouton au cycle précédent et au cycle en cours.

```csharp
bool held     = CVRInput.GetButtonDown(CVRButton.InteractRight);
bool pressed  = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool released = !held && CVRInput.WasButtonDown(CVRButton.InteractRight);
```

## Valeurs des boutons [#buttons]

```csharp
[Flags]
public enum CVRButton : ulong
{
    Jump          = 1ul << 0,
    Sprint        = 1ul << 1,
    InteractRight = 1ul << 2,
    InteractLeft  = 1ul << 3,
    GripRight     = 1ul << 4,
    GripLeft      = 1ul << 5,
}
```

Dans le jeu, l’énumération `CVRButton` reprend ces mêmes valeurs.

## Remplacement des commandes (scripts de monde) [#overriding-world-scripts]

```csharp
CVRInput.SetMovement(new Vector3(0f, 0f, 1f));
CVRInput.SetLook(new Vector2(0.2f, 0f));
CVRInput.SetInteractRight(1f);
CVRInput.SetGripLeft(0f);
CVRInput.SetButton(CVRButton.Jump, true);
CVRInput.SetAllButtons(CVRButton.Sprint | CVRButton.Jump);
```

Les méthodes d’écriture modifient la structure dans la mémoire du module invité. Le jeu ne reprend les valeurs que si le script s’exécute dans la VM du monde et qu’au moins un comportement du monde définit `OnInputReady`, puisque l’hôte ne relit la structure qu’après avoir transmis cet événement.

Écrivez les valeurs de remplacement dans `OnInputReady`. Comme l’hôte écrit les nouvelles commandes dans la structure avant chaque appel, toute valeur écrite dans `Update` est écrasée au cycle de mise à jour suivant.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class AutoWalk : WasmBehaviour
{
    public bool active;

    void OnInputReady()
    {
        if (!active) return;
        CVRInput.SetMovement(Vector3.forward);
        CVRInput.SetButton(CVRButton.Jump, false);   // block jumping
    }
}
```

Le module de commandes se fonde sur les changements d’état des boutons d’interaction et de préhension pour détecter les appuis et les relâchements. Forcer l’état enfoncé pendant un cycle puis l’état relâché au cycle suivant produit donc un appui suivi d’un relâchement.

## OnInputReady [#oninputready]

Malgré son nom, `void OnInputReady()` s’exécute une fois par cycle de mise à jour des commandes, dans chaque VM, pour chaque comportement qui le définit. Prévoyez un traitement court, car l’événement se déclenche pendant cette mise à jour et dispose du même budget de calcul par appel que les autres événements (voir [Limites](../limits.md)).

## CVRInputStruct [#cvrinputstruct]

```csharp
public struct CVRInputStruct
{
    public CVRButton Buttons;
    public Vector3   Move;
    public Vector2   Look;
    public float     InteractRightValue;
    public float     InteractLeftValue;
    public float     GripRightValue;
    public float     GripLeftValue;
}
```

L’hôte copie cette structure dans la mémoire du module invité et place celle du cycle précédent juste à sa suite. En pratique, les scripts lisent généralement les commandes par l’intermédiaire des propriétés de `CVRInput`.

## Pages associées [#related]

La page [Événements](../events.md) présente `OnInputReady` et son mode de transmission. Pour modifier la physique des déplacements, utilisez [LocalPlayer.CharacterController](character-controller.md). La page [Liaisons disponibles](bindings-surface.mdx) précise que seuls les scripts de monde disposent d’une liaison pour `UnityEngine.Input`.
