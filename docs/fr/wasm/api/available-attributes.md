---
title: Attributs disponibles
description: Les attributs C# qui servent à la sérialisation et aux appels UnityEvent dans les scripts WASM de CVR, et les attributs Unity ignorés en jeu.
tags: [wasm, api, attributes]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "5273d362909f"
---

CVR ajoute quatre attributs dans l’espace de noms `WasmScripting`. Il s’agit de `[WasmSerialized]`, `[NonWasmSerialized]`, `[ExternallyVisible]` et de `[WasmRuntimeInitializeOnLoadMethod]`, qui reste à implémenter. Les trois premiers déterminent ce qui est sérialisé dans votre module et quelles méthodes l’hôte peut appeler par leur nom. Les attributs de l’Inspector de Unity continuent de fonctionner dans l’éditeur, mais l’environnement d’exécution de CVR les ignore. Ce comportement reste le même dans le CCK 4.0.3-Preview.2-WASM.

## Attributs de CVR

Dans le CCK, ces attributs sont définis dans l’espace de noms `WasmScripting` (Assembly-CSharp.dll). Le jeu en reprend les définitions dans son propre espace de noms `WasmScripting`. Il s’agit de `WasmScripting.WasmSerializedAttribute`, `WasmScripting.NonWasmSerializedAttribute`, `WasmScripting.ExternallyVisibleAttribute` et `WasmScripting.WasmRuntimeInitializeOnLoadMethod`.

| Attribut | Cibles | Rôle |
| --- | --- | --- |
| `[WasmSerialized]` | champ, classe | Inclut un champ privé dans la sérialisation. Sur une classe, autorise la sérialisation des champs de ce type. |
| `[NonWasmSerialized]` | champ | Exclut un champ public de la sérialisation. |
| `[ExternallyVisible]` | méthode | Permet à l’hôte d’appeler une méthode par son nom (UnityEvents, événements de script). |
| `[WasmRuntimeInitializeOnLoadMethod]` | sans restriction | Reste à implémenter. Le code contient une mention TODO et aucun système ne lit cet attribut. |

### `[WasmSerialized]`

Cet attribut est défini dans `WasmScripting.allow`. D’après son commentaire de documentation, les types de base de C# (`int`, `bool`, `string`, etc.), les objets Unity, les tableaux, `IList` et `IDictionary` sont sérialisés par défaut. Un champ dont le type est une classe personnalisée sans `[WasmSerialized]` est entièrement ignoré. La valeur que vous lui donnez dans l’Inspector n’atteint donc jamais le module.

```csharp
[WasmSerialized]
public class Checkpoint
{
    public int index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;            // serialized: Checkpoint has the attribute
    [WasmSerialized] private int privateState;  // private field opted in
}
```

Le sérialiseur (`WasmScripting.Serialization.WasmSerializer`) s’exécute à la compilation et écrit les valeurs de chaque comportement dans son `WasmRuntimeBehaviour`. Consultez la page [Sérialisation](../serialization.md).

### `[NonWasmSerialized]`

Cet attribut est lui aussi défini dans `WasmScripting.allow`. Placez-le sur un champ public qui doit rester hors du module, comme une donnée de débogage ou un état utilisé uniquement dans l’éditeur.

```csharp
[NonWasmSerialized] public float debugTimer;
```

### `[ExternallyVisible]`

La classe `WasmScripting.ExternallyVisibleAttribute` déclare cet attribut avec `[AttributeUsage(AttributeTargets.Method)]`.

Placez-le sur chaque méthode que l’hôte appelle par son nom. Cela concerne les gestionnaires persistants de UnityEvent (`Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged`, événements d’animation) et tout événement de script que l’hôte déclenche en utilisant le nom de la méthode. À la compilation, le CCK redirige l’appel même si l’attribut manque. Dans ce cas, le répartiteur du module invité n’a aucune entrée pour le nom de la méthode et l’appel reste sans effet. Le bouton semble correctement configuré dans l’Inspector, mais rien ne se passe quand vous cliquez dessus.

```csharp
public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { }
}
```

L’attribut est superflu pour les méthodes de cycle de vie et de simulation physique de Unity (`Start`, `Update`, `OnTriggerEnter`, etc.), les événements de jeu de CVR (`OnPlayerJoined`, `OnPlayerLeft`, etc.), les abonnements à des délégués tels que `Networking.OnReceiveMessage` et les appels directs entre vos propres comportements. Consultez la page [Redirection des événements Unity](../unity-events-rewiring.md).

### `[WasmRuntimeInitializeOnLoadMethod]`

Le code de `WasmScripting.WasmRuntimeInitializeOnLoadMethod` se limite à une déclaration de classe avec une mention TODO. Le CCK et le jeu ignorent cet attribut, qui ne déclenche donc aucun appel.

## Attributs de Unity

| Attribut | Effet dans un script WASM |
| --- | --- |
| `[SerializeField]` | Affiche un champ privé dans l’Inspector. Pour transmettre sa valeur au module, ajoutez aussi `[WasmSerialized]`, car seuls les champs publics sont sérialisés par défaut. |
| `[Serializable]` | Rend les champs d’une classe personnalisée modifiables dans l’Inspector. Associez-le à `[WasmSerialized]` pour sérialiser leurs valeurs. |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[TextArea]`, `[ColorUsage]`, `[HideInInspector]`, `[FormerlySerializedAs]` | Agissent uniquement dans l’éditeur. Ils règlent l’affichage dans l’Inspector quand vous configurez le `WasmBehaviour`. |
| `[ContextMenu]` | La commande de menu s’exécute uniquement dans l’éditeur. |
| `[DefaultExecutionOrder]` | Ne change jamais le moment où la machine virtuelle s’exécute par rapport aux systèmes de Unity ou de CVR. Pour chacun des événements `Update`, `LateUpdate` et `FixedUpdate`, l’hôte envoie un seul appel par machine virtuelle avec les identifiants de tous les comportements actifs. L’ordre entre les comportements est donc géré dans l’environnement d’exécution du module invité, dont le code ne figure pas dans les sources de référence. Ne comptez pas sur cet attribut. |
| `[RuntimeInitializeOnLoadMethod]` | L’environnement d’exécution WASM ignore la version de Unity. |
| `[DllImport]` | Inutilisable. Un module peut uniquement importer les éléments définis par l’éditeur de liens de CVR. |
| `[Preserve]` | Aucun effet sur la suppression du code inutilisé par NativeAOT. |

## Voir aussi

La page [Écriture de scripts](../authoring.md) indique quand utiliser ces attributs. [Sérialisation](../serialization.md) détaille les éléments sérialisés et le fonctionnement du processus. [Redirection des événements Unity](../unity-events-rewiring.md) explique pourquoi `[ExternallyVisible]` est obligatoire.
