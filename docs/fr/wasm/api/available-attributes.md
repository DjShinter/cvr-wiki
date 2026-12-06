---
title: Attributs C# disponibles
description: Rôle des attributs C# dans la sérialisation et les appels UnityEvent des scripts WASM de CVR, et liste des attributs Unity ignorés en jeu.
tags: [wasm, api, attributes]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "5273d362909f"
---

CVR définit quatre attributs dans l’espace de noms `WasmScripting`. Les trois premiers, `[WasmSerialized]`, `[NonWasmSerialized]` et `[ExternallyVisible]`, déterminent quelles valeurs sont sérialisées dans le module et quelles méthodes l’hôte peut appeler par leur nom. Le quatrième, `[WasmRuntimeInitializeOnLoadMethod]`, reste à implémenter. Les attributs qui configurent la fenêtre Inspector agissent toujours dans l’éditeur Unity, mais l’environnement d’exécution de CVR les ignore. Le CCK 4.0.3-Preview.2-WASM conserve ce fonctionnement.

## Attributs de CVR [#cvr-attributes]

Le CCK définit ces attributs dans l’espace de noms `WasmScripting` de l’assembly Assembly-CSharp.dll. Le jeu reprend les mêmes définitions dans son propre espace de noms `WasmScripting`, sous les noms `WasmScripting.WasmSerializedAttribute`, `WasmScripting.NonWasmSerializedAttribute`, `WasmScripting.ExternallyVisibleAttribute` et `WasmScripting.WasmRuntimeInitializeOnLoadMethod`.

| Attribut | Cibles | Rôle |
| --- | --- | --- |
| `[WasmSerialized]` | champ, classe | Inclut un champ privé dans la sérialisation. Sur une classe, autorise la sérialisation des champs de ce type. |
| `[NonWasmSerialized]` | champ | Exclut un champ public de la sérialisation. |
| `[ExternallyVisible]` | méthode | Permet à l’hôte d’appeler une méthode par son nom (UnityEvents, événements de script). |
| `[WasmRuntimeInitializeOnLoadMethod]` | sans restriction | Reste à implémenter. Le code contient une mention TODO et aucun système ne lit cet attribut. |

### `[WasmSerialized]` [#wasmserialized]

Le commentaire qui accompagne la définition de l’attribut dans `WasmScripting.allow` indique que les types de base de C# (`int`, `bool`, `string`, etc.), les objets Unity, les tableaux, `IList` et `IDictionary` sont sérialisés par défaut. Si le type d’un champ est une classe personnalisée qui ne porte pas `[WasmSerialized]`, le sérialiseur ignore entièrement ce champ et le module ne reçoit jamais la valeur renseignée dans l’Inspector.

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

À la compilation, le sérialiseur (`WasmScripting.Serialization.WasmSerializer`) inscrit les valeurs de chaque comportement dans le `WasmRuntimeBehaviour` correspondant. La page [Sérialisation](../serialization.md) décrit ce processus.

### `[NonWasmSerialized]` [#nonwasmserialized]

La définition de cet attribut figure aussi dans `WasmScripting.allow`. Appliquez-le aux champs publics dont la valeur doit rester hors du module, par exemple lorsqu’ils contiennent des données de débogage ou un état propre à l’éditeur.

```csharp
[NonWasmSerialized] public float debugTimer;
```

### `[ExternallyVisible]` [#externallyvisible]

Dans la définition de `WasmScripting.ExternallyVisibleAttribute`, la déclaration `[AttributeUsage(AttributeTargets.Method)]` réserve l’attribut aux méthodes.

Ajoutez cet attribut à chaque méthode que l’hôte appelle par son nom. Cela concerne les méthodes qui servent de gestionnaires persistants de UnityEvent (`Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged`, événements d’animation) ainsi que celles que l’hôte appelle par leur nom pour déclencher un événement de script. Lorsque l’attribut manque, le processeur de compilation redirige tout de même le gestionnaire, mais le module invité ne trouve aucune méthode enregistrée sous ce nom et l’appel reste sans effet. Dans l’Inspector, le bouton peut ainsi sembler correctement configuré alors qu’un clic ne déclenche rien.

```csharp
public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { }
}
```

Les méthodes liées au cycle de vie et à la simulation physique dans Unity (`Start`, `Update`, `OnTriggerEnter`, etc.) et les événements de jeu de CVR (`OnPlayerJoined`, `OnPlayerLeft`, etc.) se passent de cet attribut. Il en va de même pour les abonnements à des délégués tels que `Networking.OnReceiveMessage` et les appels directs entre les comportements d’un même projet. Le fonctionnement de ces appels est décrit dans la page [Redirection des événements Unity](../unity-events-rewiring.md).

### `[WasmRuntimeInitializeOnLoadMethod]` [#wasmruntimeinitializeonloadmethod]

`WasmScripting.WasmRuntimeInitializeOnLoadMethod` se résume à une déclaration de classe accompagnée d’une mention TODO. Ni le CCK lors de la compilation ni le jeu ne lisent cet attribut, qui ne déclenche donc aucun appel.

## Attributs de Unity [#unity-attributes]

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

## Références complémentaires [#related]

La page [Écriture de scripts](../authoring.md) situe ces attributs dans les étapes de création d’un script, et la page [Sérialisation](../serialization.md) détaille quelles valeurs sont sérialisées et comment. La page [Redirection des événements Unity](../unity-events-rewiring.md) explique pourquoi l’attribut `[ExternallyVisible]` est indispensable aux appels concernés.
