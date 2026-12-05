---
title: Sérialisation
description: "Quels champs d’un WasmBehaviour conservent les valeurs de l’Inspector en jeu et comment inclure ou exclure des champs avec des attributs."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "325d825ffc60"
---

La sérialisation transmet à votre script les valeurs que vous réglez sur un `WasmBehaviour` dans l’Inspector de Unity. La compilation enregistre ces valeurs initiales. Elles sont ensuite désérialisées dans le module invité WASM à l’instanciation du comportement. Les champs publics de type pris en charge sont inclus par défaut. Ajoutez `[WasmSerialized]` pour inclure des champs privés ou des classes personnalisées et `[NonWasmSerialized]` pour exclure un champ public.

## Comportement par défaut

Sans attribut, un champ est sérialisé s’il remplit deux conditions. Il doit être un champ d’instance public d’une sous-classe de `WasmBehaviour` (ou se trouver au bout d’une chaîne de classes elles-mêmes admissibles à la sérialisation), et son type doit figurer parmi ceux du tableau. Cette liste provient du commentaire de documentation de `WasmSerializedAttribute`.

| Catégorie | Types |
| --- | --- |
| Types primitifs C# | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `float`, `double`, `decimal`, `char`, `string` |
| Objets Unity | Sous-classes de `UnityEngine.Object` (`GameObject`, `Component`, `ScriptableObject`, ressources) |
| Conteneurs | `T[]`, `IList<T>`, `IDictionary<K,V>`, à condition que `T`, `K` et `V` soient eux-mêmes sérialisables |

Les structures Unity (`Vector3`, `Quaternion`, `Color`, `Bounds`, etc.) sont sérialisées comme types Unity si elles sont exposées dans l’API WASM. C’est le cas des structures standard.

## Les attributs

Tous deux se trouvent dans l’espace de noms `WasmScripting`, sous les noms `WasmScripting.WasmSerializedAttribute` et `WasmScripting.NonWasmSerializedAttribute`.

```csharp
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public class WasmSerializedAttribute : Attribute {}   // include

[AttributeUsage(AttributeTargets.Field)]
public class NonWasmSerializedAttribute : Attribute {} // exclude
```

### `[WasmSerialized]` sur un champ

Sur un champ, cet attribut permet de sérialiser un champ qui n’est pas public.

```csharp
public partial class LapState : WasmBehaviour
{
    [WasmSerialized] private int bestLapMs = int.MaxValue;
}
```

### `[WasmSerialized]` sur une classe

Pour sérialiser les champs d’une classe personnalisée qui ne vient pas de Unity, appliquez l’attribut à la classe elle-même. Sans cet attribut, le sérialiseur parcourt la référence sans traiter les champs de l’objet.

```csharp
[WasmSerialized]
public class Checkpoint
{
    public int  index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;  // array of a WasmSerialized class -> deep serialized
}
```

### `[NonWasmSerialized]` sur un champ public

Utilisez cet attribut pour exclure de la sérialisation un état temporaire de l’interface ou de débogage.

```csharp
public partial class Hud : WasmBehaviour
{
    public int score;
    [NonWasmSerialized] public float debugAnimatedValue;  // not baked
}
```

## Quand la sérialisation intervient

1. À la compilation, `WasmBuildProcessor.BuildScripts` appelle `WasmSerializer.SerializeBehaviour(component, eventContext)` sur chaque `WasmBehaviour` de la scène. Les valeurs de l’Inspector sont enregistrées dans un `WasmSerializedObject` (`references[]` et un bloc de données binaires), stocké dans le champ `WasmRuntimeBehaviour.serializationData` du composant de remplacement.
2. En jeu, pendant l’initialisation de la VM, `AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true)` attribue une référence WASM à chaque comportement. `MarshalSerializedObject(vmData)` copie ensuite le bloc sérialisé dans la mémoire du module invité et renvoie un pointeur. `_deserializeInstance(handle, ptr)` demande au module invité de reconstituer les valeurs de ses champs à partir de ces données.

Comme le bloc contient aussi `references[]` (un tableau de références à des objets Unity), les champs GameObject et Component continuent de référencer des objets utilisables de la compilation jusqu’à l’exécution en jeu.

## Ce que la sérialisation ne conserve pas

| Données | Raison |
| --- | --- |
| Champs de type non pris en charge, sans `[WasmSerialized]` | Leur valeur est toujours null après la désérialisation. |
| Variables locales des méthodes | Elles n’existent qu’à l’exécution. |
| Champs statiques | Ils sont indépendants des instances. Ils font partie de l’état global du module invité et sont donc partagés entre les comportements jusqu’au prochain redémarrage de la VM. |
| Délégués, pointeurs de fonction et pointeurs natifs bruts | La sérialisation ne les transfère pas. |

## UnityEvents

Les appels persistants que vous ajoutez dans l’Inspector de Unity, par exemple sur `Button.onClick`, sont réécrits à la compilation pour appeler `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`. Seule la cible change. L’état sérialisé d’origine de `m_Arguments` et `m_Mode` est conservé. Consultez la page [Redirection des événements Unity](unity-events-rewiring.md) pour les détails.

## Interface

Le sérialiseur repère les objets à traiter grâce à l’interface de marquage `IWasmSerialized` (sous les formes `WasmScripting.IWasmSerialized` et `IWasmSerialized`), que `WasmBehaviour` implémente implicitement.

## Conseils pratiques

| Données | Que faire |
| --- | --- |
| Tout ce que vous voulez afficher dans l’Inspector | Placez-le dans un champ public pour conserver la valeur et pouvoir la modifier facilement. |
| Champs privés auxiliaires à conserver d’une session de jeu à l’autre | `[WasmSerialized]`. |
| Caches ou état de l’interface que vous reconstruisez dans `Start` ou `OnEnable` | Ajoutez `[NonWasmSerialized]` aux champs publics, ou gardez les champs privés sans `[WasmSerialized]`. |
| Types de données personnalisés | Marquez la classe avec `[WasmSerialized]`. Les règles habituelles de visibilité et d’attributs s’appliquent à ses champs. |

## Voir aussi

La page [Écrire un script WASM](authoring.md) montre où utiliser ces attributs dans la procédure habituelle. La page [Cycle de vie à l’exécution](runtime-lifecycle.md) suit le déroulement de l’appel à `_deserializeInstance`. Pour transformer l’état au moment de l’enregistrer ou de le restaurer, consultez les rappels `OnBeforeSerialize` et `OnAfterDeserialize` sur la page [Événements](events.md).
