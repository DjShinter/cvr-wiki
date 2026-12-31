---
title: "02. Compteur de clics"
description: Un bouton d’interface qui incrémente un compteur affiché dans un libellé TextMeshPro, associé au script dans la liste On Click du bouton.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "c3506eb6581b"
---

Cet exemple crée un bouton dans le repère du monde qui compte les clics et affiche le total dans un libellé TextMeshPro. Il illustre comment un bouton d’interface, ou tout autre UnityEvent, appelle une méthode d’un script. La méthode se sélectionne dans la liste On Click du bouton et doit être `public` et porter l’attribut `[ExternallyVisible]`. L’exemple est conçu pour un monde et fonctionne aussi dans un prop.

## Configuration de la scène [#scene-setup]

1. Dans le monde, créez un `Canvas` configuré en mode de rendu World Space.
2. Ajoutez un composant `Button` (`UnityEngine.UI.Button`) et un libellé `TextMeshProUGUI` en tant qu’enfants du Canvas. Un second `Button` peut servir à la remise à zéro.
3. Créez un GameObject, ajoutez-lui le composant `ClickCounter` et faites glisser le libellé dans le champ `Display`.
4. Dans la liste On Click () du bouton, ajoutez une entrée, faites glisser le GameObject portant `ClickCounter` et sélectionnez `ClickCounter > OnClicked`. Procédez de même sur le bouton de remise à zéro avec `OnResetClicked`.

Le script ne contient aucune référence au bouton. Le type `UnityEngine.UI.Button` n’est pas accessible aux scripts, si bien qu’il est impossible d’ajouter des fonctions d’écoute depuis le code. L’association se configure dans l’Inspector.

## Code [#code]

Ce script fonctionne dans un monde ou un prop.

```csharp
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class ClickCounter : WasmBehaviour
{
    public TextMeshProUGUI display;

    [WasmSerialized] private int count;

    void Start()
    {
        Refresh();
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        Refresh();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        count = 0;
        Refresh();
    }

    [ExternallyVisible]
    public void AddAmount(int amount)
    {
        count += amount;
        Refresh();
    }

    [ExternallyVisible]
    public void SetLabel(string label)
    {
        if (display != null) display.text = $"{label}: {count}";
    }

    private void Refresh()
    {
        if (display != null) display.text = $"Clicks: {count}";
    }
}
```

Le fichier [/assets/examples/02_ClickCounter.cs](/assets/examples/02_ClickCounter.cs) est également disponible au téléchargement.

## Appel de la méthode lors d’un clic [#how-the-click-reaches-your-method]

Lors de la compilation, le CCK redirige chaque entrée UnityEvent ciblant un script pour que le jeu puisse appeler la méthode par son nom. La fenêtre Console de Unity affiche une ligne `[RewireUnityEvents]` pour chaque entrée traitée. En jeu, le clic déclenche alors la méthode comme n’importe quel autre événement.

Deux conditions doivent être remplies. La méthode doit être `public` pour que Unity la propose dans la liste déroulante. Elle doit également porter l’attribut `[ExternallyVisible]`, car le CCK ne rend accessibles depuis les événements que les méthodes munies de cet attribut. Un clic associé à une méthode qui en est dépourvue reste sans effet.

| Méthode | Configuration de l’appel |
| --- | --- |
| `OnClicked()`, `OnResetClicked()` | Aucun argument. Sélectionnez la méthode dans la liste On Click (). |
| `AddAmount(int)` | Sélectionnez-la et saisissez un nombre dans l’entrée (argument statique), par exemple `5`. |
| `SetLabel(string)` | Même principe, avec une chaîne de caractères comme argument statique. |

Une méthode peut ne prendre aucun argument ou en prendre un seul de type `int`, `float`, `string`, `bool` ou `UnityEngine.Object`. Outre une valeur statique saisie dans l’entrée, l’argument peut être fourni par l’événement lui-même, par exemple le `float` de l’événement On Value Changed d’un composant `Slider` ou le `string` d’un champ de saisie. La page [Événements](../events.md#calling-your-methods-from-unity-events) détaille les règles.

## Types de contenu compatibles [#where-it-works]

Dans un monde, le libellé fait partie de la scène du monde et le script peut donc le modifier. Dans un prop, le fonctionnement est identique tant que le libellé fait partie du prop. L’écriture dans `text` sur un libellé qui appartient à un autre contenu lève une exception indiquant que la cible ne fait pas partie du contenu propre au script. Sur un avatar, l’écriture du libellé lève une exception dans la version actuelle du jeu ([Exemples dans le contexte d’un avatar](avatar/index.md)).

Le compteur est propre à chaque client. Chaque joueur possède son propre compteur et ses clics sont invisibles aux autres. L’exemple [06. Compteur synchronisé sur le réseau](06-networked-counter.md) montre comment partager la valeur.

## Test en jeu [#test-it]

Utilisez Build & Test dans l’outil de compilation du CCK. En jeu, cliquez sur le bouton avec le laser ou la souris, observez le compteur augmenter, puis appuyez sur le bouton de remise à zéro. Si le clic reste sans effet, vérifiez que l’entrée On Click () cible toujours `ClickCounter` et que la méthode porte l’attribut `[ExternallyVisible]`, puis recherchez une exception dans le journal du jeu ([Journaux du jeu](/logs/)).

## Variantes de l’exemple [#things-to-try]

Ajoutez un second composant `TextMeshProUGUI` pour afficher le temps écoulé depuis le dernier clic, calculé à partir de `Time.time` dans `Update`. Associez l’événement On Value Changed (Single) d’un composant `Slider` à une nouvelle méthode `public` portant l’attribut `[ExternallyVisible]`, de signature `void SetStep(float)`, et sélectionnez l’entrée dynamique pour que la valeur du curseur soit transmise. Pour conserver le compteur d’une session à l’autre, combinez cet exemple avec [05. Bloc-notes avec stockage de fichiers](05-file-storage-notepad.md).

La page [Redirection des événements Unity](../unity-events-rewiring.md) détaille davantage l’étape de compilation.
