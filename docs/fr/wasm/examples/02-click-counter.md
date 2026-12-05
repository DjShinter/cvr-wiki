---
title: "02. Compteur de clics"
description: Un bouton incrémente un compteur affiché dans un libellé TextMeshPro grâce à la redirection des appels persistants de Unity.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "878594afcfe8"
---

Cet exemple montre comment un bouton d’interface appelle un script WASM. L’appel persistant `UnityEngine.UI.Button.onClick` cible une méthode `public` marquée `[ExternallyVisible]` sur le comportement `ClickCounter`. À la compilation, le CCK redirige l’appel pour que le clic parvienne au module invité WASM sous la forme `TriggerScriptEvent("OnClicked")`. Le compteur s’affiche dans un libellé `TextMeshProUGUI`.

## Configuration de la scène (contexte de monde)

Créez un `Canvas` avec un rendu dans le repère du monde. Ajoutez-lui deux enfants, un `Button` (`UnityEngine.UI.Button`) et un `TextMeshProUGUI` pour l’affichage. Vous pouvez ajouter un deuxième `Button` pour remettre le compteur à zéro.

Ajoutez un GameObject avec le composant `ClickCounter` et faites glisser le texte d’affichage dans le champ `Display`. Dans la liste **OnClick ()** du bouton, ciblez le composant `ClickCounter` et sélectionnez `OnClicked`. Dans la liste du bouton de remise à zéro, sélectionnez `OnResetClicked`. Placez un `CCKWasmProjectDescriptor` à la racine du contenu (le monde).

Le script ne conserve aucune référence au bouton. `UnityEngine.UI.Button` ne fait pas partie de l’API Unity exposée, donc le branchement repose entièrement sur les appels persistants.

## Code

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

Le fichier source est `examples/02_ClickCounter.cs`.

## À la compilation

Pour chaque `PersistentCall` sur `Button.onClick` qui cible un `WasmBehaviour`, le CCK redirige `m_Target` vers le `WasmRuntimeBehaviour` de remplacement sur le même GameObject. Il remplace `m_MethodName` par `TriggerScriptEvent` pour les rappels sans valeur de retour comme `OnClicked`, puis stocke le nom de méthode d’origine `"OnClicked"` dans `m_StringArgument`.

En jeu, le clic appelle `WasmRuntimeBehaviour.TriggerScriptEvent("OnClicked")`, qui transmet le nom de la méthode à l’export `scripting_call_trigger_script_event` du module invité. Le code de distribution généré recherche alors `OnClicked` sur ce comportement et l’appelle. Comme il expose uniquement les méthodes marquées `[ExternallyVisible]`, ajoutez cet attribut à toutes les méthodes ciblées par un UnityEvent.

La page [Redirection des événements Unity](../unity-events-rewiring.md) détaille le mécanisme, y compris la forme à deux appels utilisée pour les arguments typés.

## Exemples d’arguments typés

| Méthode | Redirection |
| --- | --- |
| `AddAmount(int)` | Reliez la méthode dans l’Inspector avec un argument entier statique. Le processeur insère deux appels, `set__InternalEventIntArg(42)` puis `TriggerScriptEventInt("AddAmount")`. |
| `SetLabel(string)` | Même principe avec `set__InternalEventStringArg` puis `TriggerScriptEventString`. |

La redirection accepte au plus un argument par méthode (voir les règles dans [Événements](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings)).

## Modèle d’autorisation

Unity reçoit la commande et déclenche `Button.onClick`. L’appel persistant passe ensuite par `WasmRuntimeBehaviour` et l’export du module invité avant d’atteindre votre méthode. Pour écrire dans `TextMeshProUGUI.text`, le libellé doit faire partie de votre propre contenu (portée `Self`). Un libellé du même monde remplit cette condition.

## À essayer

Ajoutez un deuxième `TextMeshProUGUI` pour afficher le temps écoulé depuis le dernier clic en soustrayant de `Time.time` dans `Update` la valeur relevée au dernier clic. Vous pouvez aussi utiliser un curseur. Reliez son `onValueChanged(float)` à une méthode `public`, `[ExternallyVisible]`, de signature `void SetStep(float)`. Un seul argument flottant peut être redirigé. Pour conserver le compteur d’une session à l’autre, combinez cet exemple avec [05. Bloc-notes avec stockage de fichiers](05-file-storage-notepad.md).

La page [Événements](../events.md) répertorie les types d’arguments acceptés par les méthodes de script.
