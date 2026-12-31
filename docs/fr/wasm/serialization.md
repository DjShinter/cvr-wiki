---
title: Sérialisation
description: "Valeurs de l’Inspector transmises aux champs WASM ChilloutVR : types, références aux objets et ressources, champs UnityEvent et données non enregistrées."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "5145a39ff112"
---

Les valeurs définies pour un script dans la fenêtre Inspector de Unity sont enregistrées à la compilation. Le jeu les rétablit dans les champs à chaque chargement du contenu, avant `Awake`. La sérialisation sert uniquement à transmettre les valeurs de l’éditeur au jeu. Les modifications effectuées par le script en jeu ne sont pas enregistrées et chaque chargement repart des valeurs de l’Inspector. Pour conserver des données d’une visite à l’autre, un script de monde doit les écrire avec le [stockage de fichiers](file-storage.md).

## Champs inclus dans la sérialisation [#which-fields-are-included]

| Champ | Inclus |
| --- | --- |
| Champ d’instance `public` de type pris en charge | Oui, sauf s’il porte l’attribut `[NonWasmSerialized]` ou `[System.NonSerialized]`. |
| Champ `private`, `protected` ou `internal` avec `[SerializeField]` | Oui, et Unity l’affiche dans l’Inspector. |
| Champ `private` avec `[WasmSerialized]` | Oui, mais Unity ne l’affiche ni ne l’enregistre. Seule la valeur du champ dans l’éditeur au moment de la compilation est donc transmise. |
| Champs `static` et `const` | Non. |
| Propriétés, y compris les propriétés automatiques | Non. |
| Champ `public readonly` | La compilation échoue avec `CS0192`. Ajoutez `[NonWasmSerialized]` ou retirez `readonly`. |

Pour modifier un champ privé dans l’Inspector, utilisez `[SerializeField]`, exactement comme dans Unity. L’attribut `[WasmSerialized]` ne sert que pour une valeur calculée dans l’éditeur, par exemple dans `OnBeforeSerialize`.

Un champ exclu de la sérialisation n’est pas vide en jeu. Il conserve la valeur que lui attribue son initialiseur de champ ou le constructeur, car le jeu crée le script avec `new` avant d’appliquer les valeurs enregistrées.

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;
using WasmScripting;

[Serializable]
public partial class Checkpoint
{
    public string name;
    public Transform marker;
    public float bonusSeconds;
}

public partial class FieldsDemo : WasmBehaviour
{
    [Header("Race")]
    [Range(1, 10)] public int laps = 3;
    [Tooltip("Seconds before the race starts")]
    public float countdown = 5f;
    public Checkpoint[] checkpoints;
    public List<Color> teamColors;
    public AnimationCurve speedCurve;

    [SerializeField] private Transform startLine;
    [NonWasmSerialized] public float elapsed;
    private int currentLap = 1;

    void Start()
    {
        Debug.Log("[Race] lap " + currentLap + ", " + checkpoints.Length + " checkpoints, start at " + startLine.position);
    }
}
```

## Types pris en charge [#supported-types]

| Catégorie | Types |
| --- | --- |
| Valeurs C# | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `char`, `float`, `double`, `string` et tout `enum` |
| Valeurs Unity | `Vector2`, `Vector3`, `Vector4`, `Vector2Int`, `Vector3Int`, `Quaternion`, `Color`, `Color32`, `Rect`, `RectInt`, `Bounds`, `BoundsInt`, `Matrix4x4`, `LayerMask`, `Plane`, `Ray`, `Ray2D` |
| Objets Unity | `GameObject`, tout composant, y compris les autres scripts du contenu, et les ressources telles que `Material`, `Mesh`, `Texture2D` ou `AudioClip` |
| Courbes | `AnimationCurve`, `Gradient` |
| Événements | `UnityEvent` compile et conserve ses gestionnaires dans l’Inspector, mais ceux-ci ne sont jamais exécutés dans le CCK actuel (voir [Champs UnityEvent](#unityevent-fields)) |
| Types personnalisés | Classes et structures marquées `[Serializable]` et `partial` (voir ci-dessous) |
| Collections | `T[]` et `List<T>` de n’importe quel type ci-dessus |

Les types suivants ne sont pas pris en charge et leurs champs sont ignorés sans avertissement : `decimal`, `Dictionary` et les autres types de collections, les tableaux ou listes contenant des tableaux ou des listes (`int[][]`, `List<int[]>`), les classes génériques personnalisées et les champs dont le type est une interface. Le type `UnityEvent<T>` ne compile pas du tout.

## Classes et structures personnalisées [#your-own-classes-and-structs]

Marquez la classe ou la structure avec `[System.Serializable]` et `partial`. Unity a besoin de `[Serializable]` pour afficher le type dans l’Inspector, tandis que la compilation génère le code qui l’enregistre dans l’autre partie de la déclaration `partial`. L’attribut `[WasmSerialized]` sur une classe fonctionne également à la compilation, mais Unity n’affiche ni n’enregistre alors le champ. Cet attribut ne peut pas du tout être appliqué à une structure.

Chaque champ d’instance du type doit lui-même être inclus selon les règles précédentes : être public et de type pris en charge, ou porter l’attribut `[SerializeField]`. Un seul champ privé auxiliaire, un champ marqué `[NonSerialized]` ou `[NonWasmSerialized]`, ou une seule propriété automatique suffit à rendre le type entier incompatible. Tous les champs de ce type sont alors ignorés sans avertissement. Conservez les données auxiliaires dans le script lui-même ou dans un second type qui ne sera pas sérialisé. Les méthodes et les champs `static` et `const` ne posent aucun problème.

## Références aux objets et aux ressources [#references-to-objects-and-assets]

Un champ de référence contient une référence à l’objet en jeu (voir [Fonctionnement des scripts](architecture.md#object-references-are-handles)). Les opérations possibles dépendent de l’objet référencé.

| Objet référencé par le champ | En jeu |
| --- | --- |
| Un objet ou un composant du contenu propre au script | Une référence directe qui permet de lire et de modifier l’objet. |
| Un autre script du contenu | L’objet script lui-même, avec ses champs et ses méthodes. |
| Une ressource telle qu’un matériau, un maillage, une texture ou un clip audio | Une référence qui permet de lire et de modifier la ressource. |
| Une ressource prefab du projet | Inutilisable : tous les appels soumis à un contrôle d’accès échouent, y compris `Instantiate`. Référencez une copie dans la scène ou dans le prop. |
| Un ScriptableObject personnalisé | Non pris en charge. Le module ne contient aucune copie de la classe ni des données de cette ressource. Conservez les données partagées sur un script. |

Les champs `AnimationCurve` et `Gradient` contiennent des références directes aux copies de ces objets dans le jeu. Ainsi, `speedCurve.Evaluate(t)` effectue un appel au jeu. Mettez les résultats en cache si ces évaluations sont fréquentes.

## Champs UnityEvent [#unityevent-fields]

Un champ `public UnityEvent` compile et affiche la liste habituelle des événements dans l’Inspector. Cependant, dans le CCK actuel, la compilation ne raccorde pas les gestionnaires ajoutés dans cette liste. Un appel à `Invoke()` sur le champ ne produit aucun effet, quels que soient les gestionnaires, et ni la compilation ni le jeu ne signalent le problème. Appelez directement les méthodes nécessaires depuis le script, par exemple au moyen d’un champ qui référence l’autre script.

Dans l’autre sens, un bouton d’interface ou un composant CVR Interactable peut appeler le script avec des arguments. La page [Redirection des événements Unity](unity-events-rewiring.md) explique comment procéder.

## Exécution de code lors de la sérialisation [#running-code-around-serialization]

Deux événements permettent d’intervenir à ces étapes. `OnBeforeSerialize` s’exécute dans l’éditeur Unity pendant la compilation, juste avant la lecture des valeurs. Il permet de calculer des données qui seront intégrées au build. `OnAfterDeserialize` s’exécute dans le jeu juste après l’application des valeurs et avant `Awake`. Une exception dans `OnAfterDeserialize` arrête le module entier. Limitez donc cette méthode à des opérations simples.

```csharp
using UnityEngine;
using WasmScripting;

public partial class BuildTimeTable : WasmBehaviour
{
    public float[] sineTable;

    // Runs in the Unity editor when you build, before the values are saved.
    void OnBeforeSerialize()
    {
        sineTable = new float[64];
        for (int i = 0; i < sineTable.Length; i++)
            sineTable[i] = Mathf.Sin(i / 64f * Mathf.PI * 2f);
    }

    // Runs in the game right after the saved values are applied, before Awake.
    void OnAfterDeserialize()
    {
        Debug.Log("[Table] loaded " + sineTable.Length + " entries");
    }
}
```

## Attributs de l’Inspector [#inspector-attributes]

Le module reconnaît les attributs Unity suivants, qui peuvent donc être utilisés sur les champs : `[SerializeField]`, `[HideInInspector]`, `[Header]`, `[Space]`, `[Tooltip]`, `[Range]`, `[ColorUsage]`, ainsi que sur les classes `[RequireComponent]` et `[DefaultExecutionOrder]` (ce dernier compile mais reste sans effet, voir [Ordre d’exécution](events.md#execution-order)). D’autres attributs Unity, tels que `[TextArea]`, `[Min]`, `[ContextMenu]` ou `[FormerlySerializedAs]`, compilent dans Unity mais font échouer la compilation WASM avec `CS0246`. Pour les utiliser dans l’éditeur, placez-les derrière `#if !CVR_SCRIPTING_ENVIRONMENT` (voir [Écriture d’un script WASM](authoring.md#compile-defines)).

## Données non enregistrées [#what-is-not-saved]

| Données | Comportement |
| --- | --- |
| Modifications effectuées par le script en jeu | Perdues au déchargement du contenu. Enregistrez les données du monde avec le [stockage de fichiers](file-storage.md). |
| État des autres clients | Chaque client, y compris celui d’un nouvel arrivant, repart des valeurs de l’Inspector. Transmettez l’état par le [réseau](networking.md). |
| Valeurs des champs de l’original lors d’un appel à `Instantiate` | Les scripts de la copie reçoivent les valeurs de l’Inspector enregistrées à la compilation. Définissez les valeurs nécessaires sur la copie après `Instantiate`. |
| Champs `static` | Partagés par tous les scripts d’un même contenu et réinitialisés à chaque chargement du contenu. |
| Champs de types non pris en charge | La valeur définie par leur initialiseur. |

## Ressources complémentaires [#related]

La page [Écriture d’un script WASM](authoring.md) explique comment employer ces attributs lors de l’écriture d’un script, la page [Cycle de vie d’un script](runtime-lifecycle.md) précise à quel moment les valeurs sont appliquées et la page [Événements](events.md) recense tous les événements.
