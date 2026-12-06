---
title: Sérialisation
description: "Transmission au script des valeurs saisies dans la fenêtre Inspector pour un WasmBehaviour et choix des champs à sérialiser à l’aide d’attributs."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "325d825ffc60"
---

La sérialisation permet au script de retrouver les valeurs définies pour un composant `WasmBehaviour` dans la fenêtre Inspector de Unity. Ces valeurs initiales sont enregistrées à la compilation, puis restaurées dans le module invité WASM à l’instanciation du comportement. Par défaut, la sérialisation inclut les champs publics dont le type est pris en charge. Pour inclure un champ privé ou une classe personnalisée, ajoutez l’attribut `[WasmSerialized]`. Pour exclure un champ public, ajoutez `[NonWasmSerialized]`.

## Champs sérialisés par défaut [#default-behavior]

En l’absence d’attribut, la sérialisation se limite aux champs d’instance publics de type pris en charge. Le champ doit appartenir à une sous-classe de `WasmBehaviour` ou se trouver au bout d’une chaîne de classes qui remplissent elles-mêmes les conditions de sérialisation. Le tableau reprend les types indiqués dans le commentaire de documentation de `WasmSerializedAttribute`.

| Catégorie | Types |
| --- | --- |
| Types primitifs C# | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `float`, `double`, `decimal`, `char`, `string` |
| Objets Unity | Sous-classes de `UnityEngine.Object` (`GameObject`, `Component`, `ScriptableObject`, ressources) |
| Conteneurs | `T[]`, `IList<T>`, `IDictionary<K,V>`, à condition que `T`, `K` et `V` soient eux-mêmes sérialisables |

Le sérialiseur réserve aux structures Unity (`Vector3`, `Quaternion`, `Color`, `Bounds`, etc.) le même traitement qu’aux autres types Unity, à condition qu’une liaison WASM existe pour le type concerné. C’est le cas pour les structures standard.

## Attributs de sérialisation [#the-attributes]

Les deux attributs sont définis dans l’espace de noms `WasmScripting`. Leurs noms qualifiés sont `WasmScripting.WasmSerializedAttribute` et `WasmScripting.NonWasmSerializedAttribute`.

```csharp
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public class WasmSerializedAttribute : Attribute {}   // include

[AttributeUsage(AttributeTargets.Field)]
public class NonWasmSerializedAttribute : Attribute {} // exclude
```

### `[WasmSerialized]` sur un champ [#wasmserialized-on-a-field]

Appliqué à un champ non public, cet attribut l’inclut dans la sérialisation.

```csharp
public partial class LapState : WasmBehaviour
{
    [WasmSerialized] private int bestLapMs = int.MaxValue;
}
```

### `[WasmSerialized]` sur une classe [#wasmserialized-on-a-class]

Pour sérialiser les champs d’une classe personnalisée qui ne fait pas partie de Unity, appliquez l’attribut à la classe elle-même. Sans cet attribut, le sérialiseur atteint la référence à l’objet mais n’en examine pas les champs.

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

### `[NonWasmSerialized]` sur un champ public [#nonwasmserialized-on-a-public-field]

Appliquez cet attribut pour exclure de la sérialisation les données temporaires d’interface ou de débogage.

```csharp
public partial class Hud : WasmBehaviour
{
    public int score;
    [NonWasmSerialized] public float debugAnimatedValue;  // not baked
}
```

## Sérialisation à la compilation et désérialisation à l’exécution [#when-serialization-happens]

1. À la compilation, `WasmBuildProcessor.BuildScripts` appelle `WasmSerializer.SerializeBehaviour(component, eventContext)` pour chaque composant `WasmBehaviour` de la scène. Cet appel enregistre l’état affiché dans la fenêtre Inspector sous forme d’un `WasmSerializedObject` qui réunit `references[]` et un bloc de données binaires. Le composant de remplacement conserve cet objet dans son champ `WasmRuntimeBehaviour.serializationData`.
2. Lors de l’initialisation de la VM en jeu, `AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true)` attribue une référence WASM à chaque comportement. `MarshalSerializedObject(vmData)` copie alors le bloc sérialisé dans la mémoire du module invité et renvoie le pointeur que `_deserializeInstance(handle, ptr)` transmet au module invité pour qu’il reconstitue les valeurs des champs du comportement.

Comme le bloc contient aussi `references[]`, un tableau de références à des objets Unity, les références des champs de type GameObject ou Component restent utilisables de la compilation jusqu’à l’exécution en jeu.

## Données non conservées par la sérialisation [#what-does-not-survive-serialization]

| Données | Raison |
| --- | --- |
| Champs de type non pris en charge, sans `[WasmSerialized]` | Leur valeur est toujours null après la désérialisation. |
| Variables locales des méthodes | Elles n’existent qu’à l’exécution. |
| Champs statiques | Ils sont indépendants des instances. Ils font partie de l’état global du module invité et sont donc partagés entre les comportements jusqu’au prochain redémarrage de la VM. |
| Délégués, pointeurs de fonction et pointeurs natifs bruts | La sérialisation ne les transfère pas. |

## UnityEvents [#unityevents]

À la compilation, les appels persistants configurés dans la fenêtre Inspector de Unity, par exemple sur `Button.onClick`, sont redirigés vers `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`. Seule la cible change, puisque `m_Arguments` et `m_Mode` conservent leur état sérialisé d’origine. La page [Redirection des événements Unity](unity-events-rewiring.md) détaille le mécanisme.

## Interface de marquage [#interface]

Le sérialiseur reconnaît les objets à traiter à l’aide de l’interface de marquage `IWasmSerialized` (sous les formes `WasmScripting.IWasmSerialized` et `IWasmSerialized`), que le type `WasmBehaviour` implémente implicitement.

## Conseils pratiques [#practical-guidance]

| Données | Que faire |
| --- | --- |
| Tout ce que vous voulez afficher dans l’Inspector | Placez-le dans un champ public pour conserver la valeur et pouvoir la modifier facilement. |
| Champs privés auxiliaires à conserver d’une session de jeu à l’autre | `[WasmSerialized]`. |
| Caches ou état de l’interface que vous reconstruisez dans `Start` ou `OnEnable` | Ajoutez `[NonWasmSerialized]` aux champs publics, ou gardez les champs privés sans `[WasmSerialized]`. |
| Types de données personnalisés | Marquez la classe avec `[WasmSerialized]`. Les règles habituelles de visibilité et d’attributs s’appliquent à ses champs. |

## Ressources complémentaires [#related]

Le guide [Écriture de scripts WASM](authoring.md) situe ces attributs dans la procédure habituelle, tandis que la page [Cycle de vie à l’exécution](runtime-lifecycle.md) retrace le chemin de l’appel à `_deserializeInstance`. Pour modifier l’état au moment de son enregistrement ou de sa restauration, consultez les fonctions de rappel `OnBeforeSerialize` et `OnAfterDeserialize` dans la page [Événements](events.md).
