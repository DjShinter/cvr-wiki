---
title: Commandes de CVR
description: "CVR.CVRInput permet à tout script de lire les commandes de déplacement et de regard ainsi que l’état des boutons du joueur local. Un script de monde peut aussi remplacer ces valeurs."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "ad6a08bdee09"
---

Utilisez `CVR.CVRInput` pour lire les commandes du joueur local dans un monde, un prop ou un avatar. Vous pouvez consulter le déplacement, le regard, l’interaction, la préhension et l’état des boutons, ainsi que les valeurs de la mise à jour précédente et leurs écarts. Les méthodes `Set*` permettent de remplacer ces commandes, mais le jeu ne prend en compte les nouvelles valeurs que si elles viennent de la machine virtuelle du monde et que le monde définit `OnInputReady`.

L’hôte copie une structure `CVRInputStruct` dans la mémoire de votre module à chaque mise à jour des commandes. La lecture se fait directement en mémoire, sans appel à une fonction hôte.

## Fonctionnement

À chaque image, le jeu utilise `CVRInputModuleWasm` pour construire une structure `CVRInputStruct` à partir du gestionnaire de commandes dans `Update_Interaction`, puis déclenche `OnInputReady`. Chaque `WasmVM` traite cet événement dans `CallOnInputReady`.

1. À l’initialisation, la machine virtuelle appelle une seule fois la fonction exportée `CVR_Input_GetInputPointer()` pour repérer où le module invité stocke l’état des commandes.
2. À chaque mise à jour des commandes, si la machine virtuelle fonctionne encore et contient des comportements actifs, l’hôte déplace l’ancienne structure vers l’emplacement réservé aux valeurs précédentes, juste après la structure courante, puis écrit la nouvelle structure.
3. Si des comportements de la machine virtuelle définissent `OnInputReady`, l’hôte appelle `CVR_WasmBehaviour_OnInputReady` pour tous les comportements actifs.
4. Après cet appel, l’hôte intervient uniquement dans la machine virtuelle du monde (`ScriptContext.RunningInWorld`). Il relit la structure et l’affecte à `CVRInputModuleWasm.Instance.Input`. Le module transmet alors ces valeurs au gestionnaire de commandes. Les valeurs que vous avez écrites pilotent ainsi le joueur.

Dans les machines virtuelles des props et des avatars, seules les étapes 1 à 3 s’exécutent. Les valeurs écrites restent dans leur propre mémoire. La lecture fonctionne dans les deux cas. Dans un script de prop, c’est ainsi que vous lisez les clics, car `UnityEngine.Input` n’a aucune liaison pour les props et y renvoie toujours `0` ou `false`.

## Correspondance des boutons

| Champ et bit du bouton | Mode bureau (affectations par défaut) | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Bouton gauche de la souris (action Interact) | Gâchette de la manette droite |
| `GripRight`, `CVRButton.GripRight` | Bouton droit de la souris (action Grab) | Commande de préhension de la manette droite |
| `InteractLeft`, `GripLeft` | Sans affectation à la souris | Gâchette et commande de préhension de la manette gauche |

En mode bureau, `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse` alimente les champs d’interaction et de préhension du gestionnaire de commandes à partir des actions `Interact` et `Grab` de `DesktopControls` (associées à `<Mouse>/leftButton` et `<Mouse>/rightButton`). Tous ces éléments se trouvent dans `Assembly-CSharp.dll`. En mode bureau, les valeurs sont `0` ou `1`. En VR, elles sont analogiques.

`CVRInput` n’indique ni l’ouverture d’un menu ni la saisie de texte. Il reste à confirmer si le jeu remet déjà les valeurs d’interaction et de préhension à zéro lorsqu’un menu a le focus. Si un prop doit ignorer les clics destinés à un menu, consultez le [Guide des scripts de props](../prop-scripting.md#read-clicks-on-desktop-and-in-vr).

## Lecture des commandes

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

Les valeurs proviennent de la dernière mise à jour des commandes. Elles sont donc à jour dans `Update` et dans les événements qui suivent.

## Particularités du module 0.0.86

Dans le module WASM 0.0.86 du CCK, les noms de ces méthodes et propriétés peuvent prêter à confusion. Voici les valeurs qu’elles renvoient.

| Membre | Valeur renvoyée |
| --- | --- |
| `GetButtonDown(b)` | `true` tant que le bouton est enfoncé, dès le cycle où il a été pressé |
| `WasButtonDown(b)` | `true` si le bouton était enfoncé à la mise à jour précédente |
| `WasPressedThisFrame(b)` | `true` si le bouton a changé d’état depuis la dernière mise à jour, à l’appui comme au relâchement |
| `WasReleasedThisFrame(b)` | La même valeur que `WasPressedThisFrame(b)` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` et les autres écarts | La valeur précédente moins la valeur actuelle, ce qui inverse le signe par rapport à un écart classique |

Pour détecter un appui ou un relâchement, comparez l’état du bouton entre les deux mises à jour.

```csharp
bool held     = CVRInput.GetButtonDown(CVRButton.InteractRight);
bool pressed  = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool released = !held && CVRInput.WasButtonDown(CVRButton.InteractRight);
```

## Boutons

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

L’énumération `CVRButton` du jeu utilise les mêmes valeurs.

## Remplacement des commandes (scripts de monde)

```csharp
CVRInput.SetMovement(new Vector3(0f, 0f, 1f));
CVRInput.SetLook(new Vector2(0.2f, 0f));
CVRInput.SetInteractRight(1f);
CVRInput.SetGripLeft(0f);
CVRInput.SetButton(CVRButton.Jump, true);
CVRInput.SetAllButtons(CVRButton.Sprint | CVRButton.Jump);
```

Les méthodes d’écriture modifient la structure dans la mémoire du module invité. Pour que le jeu lise ces valeurs, le script doit s’exécuter dans la machine virtuelle du monde et au moins un comportement du monde doit définir `OnInputReady`. L’hôte ne relit la structure qu’après avoir transmis cet événement.

Écrivez aussi vos valeurs dans `OnInputReady`. L’hôte actualise la structure avec les nouvelles commandes avant chaque appel. Toute valeur écrite dans `Update` est donc écrasée à la mise à jour suivante.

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

Le module de commandes détecte l’appui et le relâchement des boutons d’interaction et de préhension à partir de leurs changements d’état. Si vous forcez un bouton à l’état enfoncé sur un cycle, puis à l’état relâché sur le suivant, le jeu enregistre un appui puis un relâchement.

## OnInputReady

Dans chaque machine virtuelle, `void OnInputReady()` s’exécute une fois par cycle de mise à jour des commandes pour chaque comportement qui le définit. L’événement se répète donc tout au long de l’exécution. Gardez ce traitement court. L’appel a lieu pendant cette mise à jour et dispose du même budget de calcul que les autres événements (voir [Limites](../limits.md)).

## CVRInputStruct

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

L’hôte copie cette structure dans la mémoire du module invité, suivie immédiatement de celle du cycle précédent. En pratique, lisez directement les propriétés de `CVRInput`.

## Voir aussi

La page [Événements](../events.md) décrit `OnInputReady` et la façon dont le jeu le transmet. Pour agir sur la physique des déplacements, utilisez [LocalPlayer.CharacterController](character-controller.md). La page [Liaisons disponibles](bindings-surface.mdx) indique que la liaison de `UnityEngine.Input` est réservée aux scripts de monde.
