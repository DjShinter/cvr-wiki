---
title: "02. Compteur de clics"
description: Redirection des appels persistants de Unity pour augmenter un compteur TextMeshPro à chaque clic sur un bouton.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "878594afcfe8"
---

Dans cet exemple, un bouton d’interface appelle un script WASM pour incrémenter un compteur. L’appel persistant `UnityEngine.UI.Button.onClick` cible une méthode `public` marquée `[ExternallyVisible]` dans le comportement `ClickCounter`. Le CCK redirige cet appel à la compilation pour que le clic atteigne le module invité WASM par l’intermédiaire de `TriggerScriptEvent("OnClicked")`. La valeur du compteur s’affiche dans un libellé `TextMeshProUGUI`.

## Configuration de la scène dans un monde [#scene-setup-world-context]

Créez un `Canvas` dont le rendu se fait dans le repère du monde, puis ajoutez deux GameObjects enfants, l’un avec un composant `Button` (`UnityEngine.UI.Button`), l’autre avec un composant `TextMeshProUGUI` pour afficher le compteur. Ajoutez au besoin un second `Button` pour la remise à zéro.

Créez un GameObject muni du composant `ClickCounter`, puis faites glisser le libellé du compteur dans le champ `Display`. Dans la liste **OnClick ()** du bouton, choisissez le composant `ClickCounter` comme cible et sélectionnez `OnClicked`. Sélectionnez `OnResetClicked` dans la liste du bouton de remise à zéro. Ajoutez un `CCKWasmProjectDescriptor` à la racine du monde, qui est ici la racine de contenu.

Le lien entre le bouton et le script repose entièrement sur les appels persistants. Le script ne détient aucune référence au bouton, puisque `UnityEngine.UI.Button` ne fait pas partie de l’API Unity exposée.

## Code [#code]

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

L’exemple complet figure dans `examples/02_ClickCounter.cs`.

## Redirection des appels à la compilation [#what-happens-at-build-time]

Lorsqu’un `PersistentCall` associé à `Button.onClick` cible un `WasmBehaviour`, le CCK fait pointer `m_Target` vers le composant `WasmRuntimeBehaviour` qui le remplace sur le même GameObject. Pour une fonction de rappel sans valeur de retour comme `OnClicked`, il remplace `m_MethodName` par `TriggerScriptEvent` et conserve le nom de la méthode d’origine, `"OnClicked"`, dans `m_StringArgument`.

En jeu, un clic déclenche `WasmRuntimeBehaviour.TriggerScriptEvent("OnClicked")`, qui transmet le nom de la méthode à l’export `scripting_call_trigger_script_event` du module invité. Le code généré se sert alors de ce nom pour retrouver et appeler `OnClicked` sur le comportement concerné. Comme ce code expose uniquement les méthodes marquées `[ExternallyVisible]`, appliquez cet attribut à chaque méthode ciblée par un UnityEvent.

La page [Redirection des événements Unity](../unity-events-rewiring.md) décrit l’ensemble du mécanisme, notamment la séquence de deux appels qui transmet les arguments typés.

## Exemples d’arguments typés [#typed-argument-examples]

| Méthode | Redirection |
| --- | --- |
| `AddAmount(int)` | Reliez la méthode dans l’Inspector avec un argument entier statique. Le processeur insère deux appels, `set__InternalEventIntArg(42)` puis `TriggerScriptEventInt("AddAmount")`. |
| `SetLabel(string)` | Même principe avec `set__InternalEventStringArg` puis `TriggerScriptEventString`. |

Pour une méthode qui prend des arguments, la redirection est limitée à un seul argument. Les règles figurent dans la page [Événements](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings).

## Modèle d’autorisation [#permission-model]

Quand Unity reçoit la commande du joueur, il déclenche `Button.onClick`, puis l’appel persistant passe par `WasmRuntimeBehaviour` et l’export du module invité avant d’atteindre la méthode du script. L’écriture dans `TextMeshProUGUI.text` est autorisée si le libellé appartient au même contenu que le script (portée `Self`), comme c’est le cas d’un libellé du même monde.

## Variantes de l’exemple [#things-to-try]

Ajoutez un second composant `TextMeshProUGUI` pour afficher le temps écoulé depuis le dernier clic. Calculez la différence entre la valeur courante de `Time.time` et celle relevée au dernier clic, en renouvelant le calcul dans `Update`. Pour utiliser un curseur, reliez son événement `onValueChanged(float)` à une méthode `public` marquée `[ExternallyVisible]` dont la signature est `void SetStep(float)`. L’appel peut être redirigé parce qu’il ne transmet qu’un argument, de type flottant. Pour conserver la valeur du compteur d’une session à l’autre, reprenez le mécanisme de l’exemple [05. Bloc-notes avec stockage de fichiers](05-file-storage-notepad.md).

Les types d’arguments pris en charge par les méthodes de script sont répertoriés dans [Événements](../events.md).
