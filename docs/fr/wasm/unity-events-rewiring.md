---
title: Appels de scripts depuis les événements Unity
description: Appel d’une méthode de script WASM dans ChilloutVR depuis un composant d’interface Button, Toggle, Slider ou un champ de saisie, un composant CVR Interactable ou un autre UnityEvent, types d’arguments acceptés et débogage des appels sans effet.
tags: [wasm, unity-events]
source: "WasmScripting.ExternallyVisibleAttribute (Assembly-CSharp.dll)"
sourceHash: "48e545845276"
---

Dans un monde ou un prop, un composant d’interface `Button`, `Toggle`, `Slider`, `Dropdown` ou un champ de saisie, un composant CVR Interactable ou tout autre composant doté d’un UnityEvent peut être relié à une méthode de script dans la fenêtre Inspector, comme avec un script Unity ordinaire. La méthode doit être `public`, porter l’attribut `[ExternallyVisible]` et ne prendre aucun argument ou un seul argument de type `int`, `float`, `string`, `bool` ou `UnityEngine.Object`. Les événements d’animation ne peuvent pas l’appeler directement (voir [Sources d’appel possibles](#where-the-call-can-come-from)).

## Configuration [#setting-it-up]

1. Écrivez une méthode `public` sans paramètre ou avec un paramètre d’un type pris en charge, puis ajoutez-lui l’attribut `[ExternallyVisible]`.
2. Sélectionnez le composant qui contient l’événement, par exemple le `Button`, puis cliquez sur + sous son événement (On Click).
3. Faites glisser le GameObject qui contient le script dans le champ réservé à l’objet, puis sélectionnez le script et la méthode dans la liste des fonctions. Pour une méthode avec un paramètre, choisissez l’entrée sous Dynamic pour recevoir la valeur du composant (valeur du curseur, état de bascule, texte), ou l’entrée sous Static pour saisir une valeur fixe.
4. Compilez. Lors de la compilation, le CCK redirige chaque appel vers le script et inscrit une ligne `[RewireUnityEvents]` par appel dans la fenêtre Console d’Unity.

```csharp
using UnityEngine;
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible] public void OnButtonClicked()               { Debug.Log("[Panel] clicked"); }
    [ExternallyVisible] public void OnToggled(bool on)              { Debug.Log("[Panel] toggle " + on); }
    [ExternallyVisible] public void OnSliderChanged(float value)    { Debug.Log("[Panel] slider " + value); }
    [ExternallyVisible] public void OnCountSet(int count)           { Debug.Log("[Panel] count " + count); }
    [ExternallyVisible] public void OnNameEntered(string text)      { Debug.Log("[Panel] name " + text); }
    [ExternallyVisible] public void OnObjectPicked(GameObject item) { Debug.Log("[Panel] picked " + item.name); }
}
```

## Attribut obligatoire `[ExternallyVisible]` [#externallyvisible-is-required]

Le jeu appelle la méthode par son nom et ne reconnaît de cette manière que les méthodes portant l’attribut `[ExternallyVisible]`. En l’absence de cet attribut, aucun avertissement ne s’affiche. La méthode apparaît dans la fenêtre Inspector, la compilation réussit et l’appel reste sans effet ni message d’erreur en jeu. L’attribut fonctionne également sur les méthodes privées, mais la liste des fonctions d’Unity ne propose que les méthodes publiques. Déclarez donc la méthode `public`.

Donnez un nom distinct à chaque méthode appelée de cette manière. Le module ne connaît qu’une méthode par nom, la première déclarée dans la classe. Les autres surcharges ne sont donc jamais appelées, et associer une méthode surchargée à une valeur dynamique peut faire échouer la compilation.

Les méthodes que le jeu appelle automatiquement se passent de cet attribut. Cela vaut pour les événements Unity et les événements de jeu comme `Update` ou `OnPlayerJoined`, pour les méthodes abonnées à `Networking.OnReceiveMessage` et pour les appels entre scripts d’un même contenu.

## Types d’arguments [#argument-types]

| Type de paramètre | Valeur statique issue de la fenêtre Inspector | Valeur dynamique fournie par l’événement |
| --- | --- | --- |
| Aucun | Oui | Sans objet |
| `int` | Oui | Oui, par exemple depuis `Dropdown.onValueChanged` |
| `float` | Oui | Oui, par exemple depuis `Slider.onValueChanged` |
| `string` | Oui, sauf chaîne vide | Oui, sauf chaîne vide |
| `bool` | Oui | Oui, par exemple depuis `Toggle.onValueChanged` |
| `UnityEngine.Object` ou toute classe dérivée, comme `GameObject`, `Transform` ou `Material` | Oui, sauf None | Oui, sauf None |
| Tout autre type, comme `Vector2` de `ScrollRect.onValueChanged` | Non proposé par Unity | Non |

Trois cas provoquent un échec en jeu, avec une erreur dans le journal du jeu et sans appel à la méthode. Une chaîne vide, qu’elle soit saisie comme valeur statique ou envoyée par un champ de saisie vidé, provoque une `ArgumentNullException`. Un argument objet qui vaut None provoque une `NullReferenceException`. Une valeur dynamique d’un type non pris en charge est écartée à la compilation. Le jeu tente alors d’appeler la méthode sans son argument, ce qui déclenche une `IndexOutOfRangeException` avant l’exécution de la méthode. Pour ces événements, utilisez une méthode sans paramètre et lisez directement la valeur du composant dans le script.

En plus d’appeler les méthodes du script, un UnityEvent peut activer ou désactiver le script au moyen de sa case à cocher `enabled`. Les appels hérités qui n’ont pas de sens en jeu, `SendMessage`, `SendMessageUpwards`, `BroadcastMessage`, `CancelInvoke`, `StopCoroutine` et `StopAllCoroutines`, sont désactivés à la compilation.

## Sources d’appel possibles [#where-the-call-can-come-from]

| Source | Configuration de l’appel |
| --- | --- |
| Composants d’interface (`Button`, `Toggle`, `Slider`, `Scrollbar`, `Dropdown`, champs de saisie), dans les mondes et les props | Configurez leur événement dans la fenêtre Inspector comme indiqué plus haut. Ces composants sont inutilisables sur les avatars, car le jeu supprime tous les objets d’interface d’un avatar lors de son chargement. |
| CVR Interactable, dans les mondes et les props | Ajoutez une action avec l’opération Method Call et associez la méthode à son événement. |
| Événements d’animation, dans les mondes et les props | Aucun appel direct. Au chargement du contenu, le jeu supprime tous les événements d’animation dont la fonction ne figure pas dans sa courte liste de fonctions des composants CVR. Un événement d’animation qui porte le nom de la méthode du script ne lui parvient donc jamais. La seule solution passe par le déclencheur personnalisé du composant CVR Interactable. Nommez la fonction de l’événement d’animation `CustomTrigger`, placez un composant CVR Interactable sur le même GameObject que l’`Animator`, puis ajoutez-lui une action On Custom Trigger avec une opération Method Call qui appelle la méthode. |
| Autres composants du contenu | Tout UnityEvent d’un composant que le jeu conserve pour ce type de contenu. La page [Composants autorisés](/cck/allowed-components) indique quels composants sont conservés pour chaque type de contenu et quels appels d’événements sont maintenus. |

## Client qui exécute la méthode [#which-client-runs-the-method]

Un UnityEvent s’exécute sur le client où il se déclenche, sans rien transmettre aux autres clients. Un clic sur un élément d’interface n’exécute la méthode que chez le joueur qui a cliqué. Pour que tous les joueurs constatent le résultat, envoyez un message réseau et traitez-le sur chaque client.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// A Button calls Ring() only on the client of the player who clicked it.
// The message makes every client run the same reaction.
public partial class ClickBroadcaster : WasmBehaviour
{
    public AudioSource bell;

    void Start()  { Networking.OnReceiveMessage += OnMessage; }
    void OnDestroy() { Networking.OnReceiveMessage -= OnMessage; }

    [ExternallyVisible]
    public void Ring()
    {
        BufferWriter writer = new BufferWriter();
        writer.Write((byte)1);
        Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
    }

    private void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length > 0 && message[0] == 1)
            bell.Play();
    }
}
```

`loopback: true` transmet également le message à la copie du script de l’expéditeur. Le joueur qui a cliqué entend donc la cloche grâce au même code que les autres. La page [Échanges réseau](networking.md) détaille les limites de taille et de fréquence des messages.

Le sens inverse, avec un champ `UnityEvent` dans le script que le code déclenche, est décrit dans la rubrique [Champs UnityEvent](serialization.md#unityevent-fields). Les gestionnaires de ces événements ne s’exécutent jamais dans la version actuelle du CCK.

## Pourquoi l’appel reste-t-il sans effet ? [#when-the-call-does-nothing]

Consultez la fenêtre Console d’Unity après la compilation et le journal du jeu après le clic. La compilation inscrit une ligne par appel redirigé, comme `[RewireUnityEvents] Panel.OnButtonClicked() -> TriggerScriptEvent` ou `[RewireUnityEvents] Panel.OnSliderChanged (event-defined, Float) -> setter+trigger`.

| Symptôme | Cause et solution |
| --- | --- |
| Aucune ligne `[RewireUnityEvents]` pour l’appel | L’événement ne cible pas un script de ce contenu, ou la cible est introuvable. Vérifiez le champ de l’objet dans l’événement. |
| Ligne présente, aucune indication dans le journal du jeu | L’attribut `[ExternallyVisible]` manque sur la méthode ou celle-ci a été renommée après la configuration de l’appel (Unity indique alors que la cible est introuvable). Ajoutez l’attribut ou sélectionnez à nouveau la méthode. |
| `-> no-op (disabled)` | L’événement appelle une des méthodes héritées désactivées, comme `SendMessage`. |
| `(event-defined, fallback) -> TriggerScriptEvent` pour une méthode avec un paramètre | Le type de la valeur de l’événement n’est pas pris en charge. Une `IndexOutOfRangeException` apparaîtra dans le journal du jeu. |
| Avertissement `Unhandled argument mode` | L’appel utilise un mode d’argument que le CCK ne redirige pas. Reconfigurez l’appel avec un type pris en charge. |
| `ArgumentNullException` ou `NullReferenceException` dans le journal du jeu | Une chaîne vide ou un objet None a été transmis. |
| `... threw ..., dispatching to the wasm module to handle.` | La méthode s’est exécutée, mais un appel dans son code a été refusé (voir [Accès des scripts aux objets](permissions.md)). |
| Fonctionne chez le joueur qui a déclenché l’événement, sans effet chez les autres | Comportement normal des événements d’interface. Envoyez un message réseau comme dans l’exemple précédent. |

Ajoutez un `Debug.Log` avec un marqueur distinctif dès la première ligne de la méthode. Le journal du jeu indiquera ainsi si la méthode s’est exécutée.

## Ressources complémentaires [#related]

La page [Événements](events.md) répertorie les événements que le jeu appelle par leur nom, la page [Écriture d’un script WASM](authoring.md) décrit les règles applicables aux classes de scripts et la page [Erreurs de compilation et débogage](errors-and-debugging.md) indique où trouver le journal du jeu.
