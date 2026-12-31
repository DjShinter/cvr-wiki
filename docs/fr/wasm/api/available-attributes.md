---
title: Attributs C# disponibles
description: Les attributs C# utiles dans les scripts WASM de ChilloutVR, les champs transmis aux scripts, les méthodes accessibles aux boutons et les effets des attributs Unity sur la compilation.
tags: [wasm, api, attributes]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "e26fb788037a"
---

Dans un script WASM, les attributs déterminent quelles valeurs de l’Inspector parviennent au script en jeu et quelles méthodes un bouton ou un autre UnityEvent peut appeler. CVR fournit les attributs `[WasmSerialized]`, `[NonWasmSerialized]` et `[ExternallyVisible]` dans l’espace de noms `WasmScripting`. Plusieurs attributs Unity fonctionnent également. Certains attributs courants empêchent toutefois la compilation.

## Champs transmis au script [#which-fields-reach-your-script]

Les valeurs renseignées dans l’Inspector sont enregistrées à la compilation et affectées aux champs avant l’exécution de `Awake`. Les champs suivants sont enregistrés :

| Champ | Enregistré |
| --- | --- |
| `public` | Oui, sauf avec `[NonWasmSerialized]` ou `[NonSerialized]` |
| `private` avec `[WasmSerialized]` ou `[SerializeField]` | Oui |
| Tout autre champ `private` | Non, il est initialisé à sa valeur par défaut |

| Type de champ | Enregistré |
| --- | --- |
| Nombres, `bool`, énumérations et structures Unity telles que `Vector3`, `Color` ou `LayerMask` | Oui |
| `string` | Oui |
| Références à des objets Unity (composants, GameObjects, matériaux, clips audio et autres ressources) | Oui |
| `UnityEvent` | Oui |
| Classes personnalisées marquées `[WasmSerialized]` ou `[Serializable]`, déclarées `partial` et non génériques | Oui, champ par champ, à condition que tous les champs d’instance de la classe soient enregistrables selon ces règles. Si un seul ne l’est pas (champ privé sans `[SerializeField]` ni `[WasmSerialized]`, champ marqué `[NonSerialized]` ou `[NonWasmSerialized]`, dictionnaire, propriété automatique), tous les champs de ce type de classe sont ignorés sans avertissement |
| Tableaux et `List<T>` des types précédents | Oui |
| Dictionnaires, champs dont le type est une interface comme `IList<T>` et classes sans aucun des deux attributs | Non |

Le commentaire de `[WasmSerialized]` indique que `IList` et `IDictionary` sont enregistrés par défaut. Dans la version actuelle du CCK, un champ de type `List<T>` est effectivement enregistré, mais les champs de type interface, comme `IList<T>`, et tous les dictionnaires sont ignorés. La page [Sérialisation](../serialization.md) détaille ces règles.

## Attributs de CVR [#cvr-attributes]

| Attribut | Cible | Effet |
| --- | --- | --- |
| `[WasmSerialized]` | Champ ou classe | Sur un champ privé, enregistre sa valeur. Sur une classe, permet d’enregistrer les champs de ce type |
| `[NonWasmSerialized]` | Champ | Exclut un champ public de la sérialisation |
| `[ExternallyVisible]` | Méthode | Permet à un UnityEvent, tel que celui d’un bouton (`onClick`), d’appeler la méthode par son nom |

### `[WasmSerialized]` sur une classe [#wasmserialized-on-a-class]

Une classe utilisée comme type de champ doit porter `[WasmSerialized]` ou `[Serializable]` et être déclarée `partial`, car le CCK ajoute le code de sérialisation à la classe elle-même. Sans `partial`, le CCK déclenche une exception `InvalidCastException` à la compilation dès qu’un champ contient une valeur. Or Unity renseigne tous les champs `[Serializable]` qu’il affiche dans l’Inspector. Ajoutez `[Serializable]` pour pouvoir modifier les valeurs dans l’Inspector, car Unity n’y affiche que les classes marquées `[Serializable]`.

Tous les champs d’instance de la classe doivent eux-mêmes être enregistrables selon les règles ci-dessus. Un seul champ privé auxiliaire, un champ marqué `[NonSerialized]` ou `[NonWasmSerialized]`, ou une propriété automatique suffit pour que le CCK ignore tous les champs de ce type de classe sans avertissement, même si Unity continue d’afficher une classe `[Serializable]` dans l’Inspector. Conservez l’état auxiliaire dans le comportement lui-même. Les méthodes, les champs `static` et les champs `const` restent utilisables (voir [Sérialisation](../serialization.md#your-own-classes-and-structs)).

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

[Serializable, WasmSerialized]
public partial class Checkpoint
{
    public int index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;                // saved: Checkpoint is partial and marked
    [SerializeField] private float lapRecord;       // private, opted in by [SerializeField]
    [WasmSerialized] private int bestLapIndex;      // private, opted in by [WasmSerialized]
    [NonWasmSerialized] public float debugTimer;    // public, left out

#if !CVR_SCRIPTING_ENVIRONMENT
    [TextArea]
#endif
    public string notes;                            // [TextArea] exists only in Unity, so guard it

    [ExternallyVisible]
    public void OnResetPressed()                    // wired to a Button's onClick in the inspector
    {
        bestLapIndex = 0;
        lapRecord = 0f;
    }
}
```

### `[ExternallyVisible]` [#externallyvisible]

Toute méthode appelée par un UnityEvent doit porter cet attribut, qu’elle soit utilisée par un gestionnaire persistant de `Button.onClick`, de `Toggle.onValueChanged`, de `Slider.onValueChanged` ou de tout autre UnityEvent du contenu. À la compilation, le CCK redirige le gestionnaire vers un appel de la méthode par son nom, que l’attribut soit présent ou non. En jeu, seules les méthodes portant cet attribut peuvent être retrouvées par leur nom. Sans lui, le bouton paraît correctement configuré dans l’Inspector, mais une pression ne produit aucun effet ni message d’erreur. La page [Redirection des événements Unity](../unity-events-rewiring.md) indique les types d’arguments que la méthode peut recevoir.

Cet attribut est superflu pour les messages Unity (`Start`, `Update`, `OnTriggerEnter`, etc.), les événements de CVR (`OnPlayerJoined`, `OnInputReady`, etc.), les délégués auxquels le script s’abonne, tels que `Networking.OnReceiveMessage`, et les appels entre comportements du même projet.

### `[WasmRuntimeInitializeOnLoadMethod]` [#wasmruntimeinitializeonloadmethod]

La version de l’API du CCK utilisée par Unity déclare cet attribut à titre provisoire. Il n’est utilisé par aucun mécanisme et ne figure pas dans l’API de compilation WASM. Un script qui l’utilise échoue donc à la compilation avec l’erreur CS0246.

## Attributs de Unity [#unity-attributes]

| Attribut | Effet dans un script WASM |
| --- | --- |
| `[SerializeField]` | Affiche un champ privé dans l’Inspector et enregistre sa valeur, comme `[WasmSerialized]` |
| `[Serializable]` | Affiche la classe dans l’Inspector et permet de l’enregistrer avec `partial` (voir plus haut) |
| `[NonSerialized]` | Exclut un champ public de la sérialisation, comme `[NonWasmSerialized]` |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[ColorUsage]`, `[HideInInspector]`, `[RequireComponent]` | Compatibles avec la compilation, leur effet se limite à l’éditeur Unity. Un champ public marqué `[HideInInspector]` est tout de même enregistré avec la valeur conservée par Unity |
| `[TextArea]`, `[Multiline]`, `[Min]`, `[FormerlySerializedAs]`, `[ContextMenu]` | Disponibles uniquement dans Unity, ils empêchent la compilation WASM. Placez-les dans un bloc `#if !CVR_SCRIPTING_ENVIRONMENT`, comme dans l’exemple |
| `[RuntimeInitializeOnLoadMethod]`, `[Preserve]` | Absents de l’API de compilation WASM, ils provoquent une erreur de compilation. Aucun mécanisme ne les utiliserait de toute façon |
| `[DefaultExecutionOrder]` | Compatible avec la compilation, mais sans effet en jeu. Tous les comportements ont le même ordre d’exécution et aucun ordre relatif fixe n’est garanti entre les comportements d’un même contenu |
| `[DllImport]` | Compatible avec la compilation, mais aucun code natif ne peut être chargé en jeu. L’appel de la méthode déclenche une exception `PlatformNotSupportedException` (`Lazy PInvoke resolution is not supported when targeting WebAssembly.`) |

Si un comportement doit s’exécuter avant un autre, faites appeler le second par le premier. Par exemple, la méthode `Update` d’un comportement peut appeler une méthode de l’autre.

## Références complémentaires [#related]

La page [Sérialisation](../serialization.md) précise ce qui est enregistré et à quel moment, la page [Redirection des événements Unity](../unity-events-rewiring.md) explique pourquoi `[ExternallyVisible]` est nécessaire et la page [Écriture de scripts](../authoring.md) situe ces attributs dans les étapes de création d’un script.
