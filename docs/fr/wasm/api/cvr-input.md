---
title: Commandes de CVR
description: "CVR.CVRInput lit les commandes locales de déplacement, regard et boutons dans les mondes, props et avatars. Un script de monde peut les remplacer."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "88d2cd075136"
---

`CVR.CVRInput` permet à un script de lire les commandes du joueur local : déplacement, orientation du regard, interaction, préhension, saut et sprint, ainsi que les valeurs du cycle de mise à jour des commandes précédent. La lecture fonctionne dans les scripts de monde, de prop et d’avatar et ne coûte rien, car le jeu fournit les valeurs au script à chaque cycle de mise à jour des commandes. Un script de monde peut aussi remplacer ces commandes.

## Joueur dont les commandes sont lues [#whose-input-you-read]

`CVRInput` fournit toujours les commandes du joueur local. Un script de prop ou d’avatar s’exécute sur chaque client qui a chargé le prop ou l’avatar et autorise l’exécution de ses scripts. Chaque copie lit donc les commandes de son propre joueur, pas celles du joueur qui a fait apparaître le prop ou qui porte l’avatar. Déterminez quelle copie doit réagir avant de traiter les commandes.

| Script sur | Réagir uniquement pour | Vérification |
| --- | --- | --- |
| Un prop | Le joueur qui l’a fait apparaître | `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` |
| Un avatar | Le joueur qui le porte | `CVR.Avatar.GetCurrentAvatar().GetWearer() == LocalPlayer.PlayerObject` |
| Un monde | Chaque joueur, sur son propre client | Aucune vérification nécessaire |

Ce script de prop compte les pressions sur la gâchette du seul joueur qui l’a fait apparaître.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class ClickCounter : WasmBehaviour
{
    public int presses;

    void Update()
    {
        // Every client runs this prop script and reads its own player's input.
        // Count only the spawner's clicks.
        if (WasmUtils.GetOwnerContext() != CVRScriptOwnerContext.Self) return;

        bool held = CVRInput.GetButtonDown(CVRButton.InteractRight);
        bool pressed = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
        if (pressed) presses++;
    }
}
```

## Correspondance des boutons [#which-button-is-which]

| Champ et bouton | Mode bureau | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Bouton gauche de la souris (Interact) | Gâchette de la manette droite |
| `GripRight`, `CVRButton.GripRight` | Bouton droit de la souris (Grab) | Commande de préhension de la manette droite |
| `InteractLeft`, `GripLeft` | Non utilisés par la souris | Gâchette et commande de préhension de la manette gauche |
| `CVRButton.Jump` | Espace | Commande de saut de la manette |
| `CVRButton.Sprint` | Maj | Commande de sprint de la manette |
| `Movement` | Touches de déplacement | Stick de déplacement |
| `Look` | Mouvement de la souris | Stick de rotation |

En mode bureau, les valeurs d’interaction et de préhension valent `0` ou `1`. En VR, elles sont analogiques, de 0 à 1. La colonne Mode bureau indique les affectations fixes du clavier et de la souris, que la version actuelle du jeu ne permet pas de modifier. Lorsque le joueur règle Keyboard Sprint Mode sur Always, le sprint est actif en permanence et `CVRButton.Sprint` peut donc indiquer que le bouton est maintenu sans que la touche Maj soit enfoncée. `CVRInput` n’indique pas si un menu est ouvert ou si le joueur saisit du texte. Le [guide des scripts de prop](../prop-scripting.md) explique comment empêcher un prop de réagir aux clics destinés à un menu.

## Lecture [#reading]

Les valeurs proviennent du dernier cycle de mise à jour des commandes. Elles sont donc à jour dans `Update` et les événements suivants.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class InputRead : WasmBehaviour
{
    void Update()
    {
        // Buttons (see the caveats below before you use the other helpers)
        bool sprinting    = CVRInput.GetButtonDown(CVRButton.Sprint);    // held now
        bool wasSprinting = CVRInput.WasButtonDown(CVRButton.Sprint);    // held last input frame
        bool jumpPressed  = CVRInput.GetButtonDown(CVRButton.Jump) && !CVRInput.WasButtonDown(CVRButton.Jump);

        // Analog values
        Vector3 move  = CVRInput.Movement;
        Vector2 look  = CVRInput.Look;
        float trigger = CVRInput.InteractRight;   // 0..1
        float grip    = CVRInput.GripLeft;        // 0..1

        // Previous input frame
        Vector3 lastMove = CVRInput.LastMovement;
    }
}
```

| Valeur actuelle | Cycle de mise à jour des commandes précédent | Variation |
| --- | --- | --- |
| `Vector3 Movement` | `LastMovement` | `MovementDelta` |
| `Vector2 Look` | `LastLook` | `LookDelta` |
| `float InteractRight`, `float InteractLeft` | `LastInteractRight`, `LastInteractLeft` | `InteractRightDelta`, `InteractLeftDelta` |
| `float GripRight`, `float GripLeft` | `LastGripRight`, `LastGripLeft` | `GripRightDelta`, `GripLeftDelta` |

## Particularités du module 0.0.86 [#caveats-in-module-0086]

Dans le module WASM du CCK 0.0.86, les méthodes de lecture des boutons et les variations ne se comportent pas comme leur nom le laisse penser.

| Membre | Valeur réellement renvoyée |
| --- | --- |
| `bool GetButtonDown(CVRButton button)` | `true` tant que le bouton est maintenu, y compris après le cycle où il a été enfoncé |
| `bool WasButtonDown(CVRButton button)` | `true` si le bouton était maintenu au cycle de mise à jour des commandes précédent |
| `bool WasPressedThisFrame(CVRButton button)` | `true` si l’état du bouton a changé durant ce cycle, à la pression comme au relâchement |
| `bool WasReleasedThisFrame(CVRButton button)` | La même valeur que `WasPressedThisFrame` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` et les autres variations | La valeur précédente moins la valeur actuelle, donc avec un signe inverse de celui d’une variation habituelle |

Pour détecter les pressions et les relâchements, comparez les deux états du bouton.

```csharp
bool held     = CVRInput.GetButtonDown(CVRButton.InteractRight);
bool pressed  = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool released = !held && CVRInput.WasButtonDown(CVRButton.InteractRight);
```

## Boutons [#buttons]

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

## Remplacement des commandes (scripts de monde) [#overriding-world-scripts]

```csharp
public static void SetButton(CVRButton button, bool state);
public static void SetAllButtons(CVRButton buttons);
public static void SetMovement(Vector3 movement);
public static void SetLook(Vector2 look);
public static void SetInteractRight(float interact);
public static void SetInteractLeft(float interact);
public static void SetGripRight(float grip);
public static void SetGripLeft(float grip);
```

Les valeurs définies par le script remplacent les commandes réelles du joueur pour ce cycle de mise à jour : déplacement, orientation du regard, saut, sprint et valeurs d’interaction et de préhension. Trois conditions s’appliquent. Le script doit être un script de monde, au moins un comportement du monde doit définir `OnInputReady`, et les valeurs doivent être définies dans `OnInputReady`, car le jeu actualise les commandes avant chaque appel et ne récupère les valeurs du script que juste après. Dans les props et les avatars, les méthodes d’écriture compilent mais ne modifient que la copie des valeurs propre au script. Le jeu ne reçoit jamais ces modifications.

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

Le jeu interprète les changements d’état des boutons d’interaction et de préhension comme des pressions et des relâchements. Forcer un bouton à l’état enfoncé pendant un cycle puis le relâcher au suivant produit donc un clic.

## OnInputReady [#oninputready]

`void OnInputReady()` s’exécute une fois par cycle de mise à jour des commandes pour chaque comportement activé qui le définit, dans tous les scripts de monde, de prop et d’avatar du client. Malgré son nom, cet événement ne sert donc pas à une initialisation unique. Il s’exécute pendant la mise à jour des commandes du jeu, avec le même budget de temps que les autres événements (voir [Limites](../limits.md)). Limitez la durée du traitement.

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

Cette structure représente les données d’un cycle de mise à jour des commandes. En pratique, la lecture se fait généralement via les propriétés de `CVRInput`.

## Pages associées [#related]

La page [Événements](../events.md) présente `OnInputReady` avec les autres événements. Pour agir sur la physique des déplacements plutôt que sur les commandes, utilisez [LocalPlayer.CharacterController](character-controller.md). `UnityEngine.Input` ne fonctionne que dans les scripts de monde, voir [API UnityEngine disponible](unity-surface.md#input).
