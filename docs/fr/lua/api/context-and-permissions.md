---
title: "Contexte et autorisations"
description: "BaseScriptedWrapper applique un contrôle d’accès selon quatre axes (environnement × objet × propriétaire × portée) à chaque lecture ou écriture de propriété et à chaque appel de méthode."
tags: [lua, permissions, security]
source: "ABI.Scripting.CVRSTL.Common.BaseScriptedWrapper (Assembly-CSharp.dll)"
sourceHash: "b6ec2b0481d4"
---

Chaque méthode générée d’une enveloppe Lua appelle `CheckIfCanAccess{Property,Method,Constructor}` avant d’accéder à l’objet enveloppé. Pour chacun des quatre axes, le contrôle effectue un ET bit à bit entre le masque requis par l’appel et la valeur courante dans `CVRLuaContext`. L’environnement indique si la machine virtuelle s’exécute sur le client ou le serveur. Le contexte d’objet indique si le script s’exécute sur un avatar, sur un prop, dans un monde ou dans le cadre d’un événement de la liste d’autorisation. Le propriétaire indique si le joueur local porte l’avatar ou a fait apparaître le prop. La portée indique si l’objet enveloppé appartient au contenu du script, à un contenu externe ou au moteur. Si le résultat vaut zéro pour l’un des axes, l’enveloppe lève une exception `ScriptRuntimeException` dont le message vous indique quel contrôle a échoué.

## Les quatre axes

Les quatre axes sont des énumérations `[Flags]`. Un même contrôle peut donc accepter plusieurs valeurs à la fois.

### Environnement de la machine virtuelle

```csharp
[Flags]
public enum CVRLuaEnvironmentContext {
    NONE   = 0,
    CLIENT = 1,
    SERVER = 2,
    ANY    = 3,
}
```

Une autre énumération définit les indicateurs d’environnement. Elle détermine les événements auxquels le script *est autorisé* à s’abonner, indépendamment de ce qu’il exécute à cet instant.

```csharp
[Flags]
public enum CVRLuaEnvironmentFlags {
    NONE      = 0,
    ON_CLIENT = 1,
    ON_SERVER = 2,
}
```

Dans la version actuelle du jeu, toutes les règles `CVRLuaContextPolicy` utilisent `allowOnClient: true, allowOnServer: false`. Les scripts s’exécutent donc uniquement côté client. L’axe d’environnement permet d’ajouter plus tard du Lua réservé au serveur sans devoir republier les enveloppes.

### Type de contenu qui héberge le script

```csharp
[Flags]
public enum CVRLuaObjectContext {
    NONE             = 0,
    AVATAR           = 1,
    PROP             = 2,
    WORLD            = 4,
    EVENT_WHITELIST  = 8,
    ALL_BUT_EVENTS   = 7,
    ANY              = 0xF,
}
```

Le contexte d’objet est défini une seule fois. `LuaScriptFactory.ForLuaBehaviour` examine le contenu racine lors de la création de `CVRLuaContext`.

| Contenu racine | `objContext` |
| --- | --- |
| `CVRAvatar` | `AVATAR` |
| `CVRSpawnable` | `PROP` |
| Scène du monde | `WORLD` |

Le moteur active `EVENT_WHITELIST` uniquement lors d’un appel par le chemin réservé aux événements. Les méthodes ordinaires des enveloppes appliquent le masque `ALL_BUT_EVENTS`, qui exclut ce contexte.

### Propriétaire du contenu

```csharp
[Flags]
public enum CVRLuaOwnerContext {
    NONE  = 0,
    LOCAL = 1,
    OTHER = 2,
    ANY   = 3,
}
```

| Contenu | Valeur du contexte de propriétaire |
| --- | --- |
| Avatar | `LOCAL` uniquement si le joueur local porte l’avatar. Correspond à la variable globale `IsWornByMe`. |
| Prop | `LOCAL` uniquement si le joueur local l’a fait apparaître. Correspond à `IsSpawnedByMe`. |
| Monde | Toujours `LOCAL` en pratique, car seul le joueur local contrôle l’exécution des scripts du monde sur son client. |

### Portée de l’objet utilisé par l’appel

```csharp
[Flags]
public enum CVRLuaScopeContext {
    NONE                  = 0,
    SELF                  = 1,
    EXTERNAL_CONTENT      = 2,
    INTERNAL              = 4,
    NOT_AVAILABLE         = 8,
    ANY_EXCEPT_INTERNAL   = 0xB,
    ANY                   = 0xF,
}
```

L’hôte attribue une portée à l’enveloppe au moment de transmettre l’objet à Lua. Les enveloppes Lua implémentent `IScriptedWrapper`, qui fournit une propriété `ScopeContext`.

| Portée | Signification |
| --- | --- |
| `SELF` | Le `GameObject` ou le `Component` enveloppé descend du Transform racine du script. C’est le cas le plus courant. `gameObject`, `transform`, tout objet accessible par `BoundObjects` et tout objet créé par l’enveloppe pour le script ont initialement la portée `SELF`. |
| `EXTERNAL_CONTENT` | La référence enveloppée provient de l’extérieur de la racine du script. Il peut s’agir de l’objet `Avatar` d’un joueur distant, d’un autre prop trouvé via `SpawnableAPI.AllSpawnables` ou d’un Transform externe renvoyé par une fonction utilitaire de l’API du monde. |
| `INTERNAL` | Réservé aux enveloppes internes au moteur, auxquelles le script ne doit jamais accéder. |
| `NONE` | L’objet fait partie d’une ressource de prefab hors de la scène. Seuls les scripts de monde peuvent lier des prefabs. |
| `NOT_AVAILABLE` | Valeur spéciale pour les enveloppes d’API de type singleton (`PlayerAPI`, `InstancesAPI`, entre autres) qui n’ont pas de portée propre. Lorsque l’enveloppe porte la valeur `NOT_AVAILABLE`, le contrôle de portée est *ignoré*, comme le montre le code ci-dessous. |

## Le contrôle d’accès `CheckIfCanAccess`

Chaque enveloppe générée appelle l’une des trois méthodes utilitaires de sa classe de base.

```csharp
protected void CheckIfCanAccessMethod(
    string methodName,
    bool isStatic,
    CVRLuaEnvironmentContext envContextMask,
    CVRLuaObjectContext      objectContextMask,
    CVRLuaOwnerContext       ownerContextMask,
    CVRLuaScopeContext       scopeContextMask = CVRLuaScopeContext.ANY)
{
    if ((envContextMask    & Context.envContext)   == 0) throw new ScriptRuntimeException(...);
    if ((objectContextMask & Context.objContext)   == 0) throw new ScriptRuntimeException(...);
    if ((ownerContextMask  & Context.ownerContext) == 0) throw new ScriptRuntimeException(...);
    if (this is IScriptedWrapper { ScopeContext: not CVRLuaScopeContext.NOT_AVAILABLE } w
        && (scopeContextMask & w.ScopeContext) == 0)
    {
        throw new ScriptRuntimeException(...);
    }
}
```

Les deux autres méthodes, `CheckIfCanAccessProperty` et `CheckIfCanAccessConstructor`, fonctionnent de la même façon. Pour les propriétés, l’indicateur `isSet` permet de préciser dans le message d’erreur s’il s’agissait d’une lecture (`get`) ou d’une écriture (`set`).

Lorsque `ScopeContext` vaut `NOT_AVAILABLE`, le contrôle de portée s’arrête avant de comparer les masques. Vous pouvez donc appeler les enveloppes d’API de type singleton comme `PlayerAPI` ou `InstancesAPI` quelle que soit la portée.

## Contexte et règles d’exécution

`CVRLuaContext` contient l’état propre à chaque machine virtuelle.

```csharp
public class CVRLuaContext {
    public CVRBaseLuaBehaviour behaviour;
    public CVRLuaEnvironmentContext envContext;     // CLIENT | SERVER
    public CVRLuaObjectContext      objContext;     // AVATAR | PROP | WORLD | EVENT_WHITELIST
    public CVRLuaOwnerContext       ownerContext;   // LOCAL | OTHER
    public CVRLuaEnvironmentFlags   environmentFlags;

    public CVRLuaContextPolicy Policy => objContext.toPolicy();
    public bool AllowedOnServer, AllowedOnClient;
    public bool RunningOnServer, RunningOnClient;
    public bool RunningInAvatar, RunningInProp, RunningInWorld;
    public bool IsWornByMe;     public string WearerUserId;
    public bool IsSpawnedByMe;  public string SpawnerUserId;
}
```

La propriété `Policy` correspond à l’une des règles `CVRLuaContextPolicy.AVATAR`, `...PROP` ou `...WORLD`.

```csharp
public class CVRLuaContextPolicy {
    public static readonly CVRLuaContextPolicy AVATAR =
        new(allowOnClient: true, allowOnServer: false, CVRLuaEnvironmentFlags.ON_CLIENT);
    public static readonly CVRLuaContextPolicy PROP   =
        new(allowOnClient: true, allowOnServer: false, CVRLuaEnvironmentFlags.ON_CLIENT);
    public static readonly CVRLuaContextPolicy WORLD  =
        new(allowOnClient: true, allowOnServer: false, CVRLuaEnvironmentFlags.ON_CLIENT);

    public readonly bool allowOnClient, allowOnServer;
    public readonly CVRLuaEnvironmentFlags defaultEnvFlags;
}
```

Les trois règles sont actuellement identiques et autorisent l’exécution uniquement côté client. `CVRLuaContextTypeExtensions` associe chaque valeur de l’énumération à sa règle.

```csharp
public static CVRLuaContextPolicy toPolicy(this CVRLuaObjectContext ctxType) => ctxType switch {
    CVRLuaObjectContext.AVATAR => CVRLuaContextPolicy.AVATAR,
    CVRLuaObjectContext.PROP   => CVRLuaContextPolicy.PROP,
    CVRLuaObjectContext.WORLD  => CVRLuaContextPolicy.WORLD,
    _ => throw new ArgumentException("Invalid CVRLuaObjectContext in toPolicy()."),
};
```

Le bloc de sélection lève une exception si le contexte vaut `EVENT_WHITELIST`. Les règles s’appliquent uniquement aux trois types de contenu.

## Exemples détaillés

Ces exemples sont tous tirés de l’enveloppe du composant `Camera` dans le jeu (`_LUAINSTANCE_ScriptedCamera`).

### Lire la propriété `Camera.allowHDR` (get)

```csharp
public bool allowHDR {
    get {
        CheckIfCanAccessProperty("allowHDR",
            isStatic: false, isSet: false,
            CVRLuaEnvironmentContext.ANY,
            CVRLuaObjectContext.ALL_BUT_EVENTS,
            CVRLuaOwnerContext.ANY);
        return _wrapped.allowHDR;
    }
}
```

Cet appel est autorisé pour toute machine virtuelle, tout type de contenu (sauf pendant un rappel d’événement de la liste d’autorisation) et tout propriétaire. La portée vaut `ANY` par défaut. Vous pouvez donc lire `allowHDR` même sur une caméra de contenu externe que vous venez de trouver dans la hiérarchie de la scène.

### Écrire dans la propriété `Camera.allowHDR` (set)

```csharp
set {
    CheckIfCanAccessProperty("allowHDR",
        isStatic: false, isSet: true,
        CVRLuaEnvironmentContext.ANY,
        CVRLuaObjectContext.ALL_BUT_EVENTS,
        CVRLuaOwnerContext.ANY,
        CVRLuaScopeContext.SELF);   // tightened
    _wrapped.allowHDR = value;
}
```

Les trois premiers axes gardent les mêmes valeurs. En écriture, la portée doit valoir `SELF`. Vous pouvez lire le réglage HDR de n’importe quelle caméra. Pour le *modifier*, la caméra doit se trouver sous la racine de votre propre contenu.

Les lectures sont ouvertes et les écritures sont limitées à la portée `SELF` dans tout le module `UnityEngine`.

### Lire une référence RenderTexture avec `Camera.activeTexture`

```csharp
public _LUAINSTANCE_ScriptedRenderTexture activeTexture {
    get {
        CheckIfCanAccessProperty("activeTexture",
            isStatic: false, isSet: false,
            CVRLuaEnvironmentContext.ANY,
            CVRLuaObjectContext.ALL_BUT_EVENTS,
            CVRLuaOwnerContext.ANY,
            CVRLuaScopeContext.SELF);
    return new _LUAINSTANCE_ScriptedRenderTexture(base.Context, _wrapped.activeTexture);
    }
}
```

Certaines lectures sont aussi soumises au contrôle de portée. La lecture de `activeTexture` renvoie une référence à la texture utilisée en jeu. L’enveloppe réserve donc cet accès à la portée `SELF`. La nouvelle enveloppe `_LUAINSTANCE_ScriptedRenderTexture` hérite de sa portée depuis `Context`.

## Limites d’un script selon son contexte

| Le script est rattaché à… | `objContext` | Valeur habituelle de `ownerContext` | Remarques |
| --- | --- | --- | --- |
| L’avatar que vous portez | `AVATAR` | `LOCAL` | `IsWornByMe == true`. `PlayerAPI.LocalPlayer` vous désigne. Les enveloppes des visèmes et des paramètres avancés de l’avatar (AAS) limitent les écritures à `SELF`. |
| L’avatar d’un joueur distant | `AVATAR` | `OTHER` | `IsWornByMe == false`. Les appels qui modifient l’état de votre propre joueur (`SetFlight` et les méthodes similaires) échouent au contrôle du propriétaire. |
| Un prop que vous avez fait apparaître | `PROP` | `LOCAL` | `IsSpawnedByMe == true`. Vous pouvez modifier les Transform et les matériaux de votre prop (portée `SELF`). Les props des autres joueurs ne peuvent pas être déplacés par ce script. |
| Un prop qu’un autre joueur a fait apparaître | `PROP` | `OTHER` | Les lectures sont autorisées. Les écritures dans l’état du prop géré par script échouent au contrôle du propriétaire. |
| La racine d’un monde | `WORLD` | `LOCAL` | Toujours `LOCAL` pour le joueur local. Parmi ces cinq cas, c’est celui qui donne accès au plus grand nombre de membres. |

L’hôte renseigne toutes ces valeurs dans `CVRLuaContext` à la création de la machine virtuelle. Elles restent fixes. Un changement d’avatar redémarre entièrement la machine virtuelle.

## En cas de refus d’accès

`ScriptRuntimeException` est une exception MoonSharp ordinaire. L’enveloppe C# la lève et Lua la reçoit sous forme d’erreur d’exécution. Les scripts CVR ne disposent pas des fonctions de gestion des erreurs (`pcall`, `xpcall`, `error`) qui permettraient de l’intercepter. Vérifiez d’abord le contexte avec `IsWornByMe`, `IsSpawnedByMe` ou `RunningIn*`. Le journal enregistre l’erreur et la trace de la pile d’appels du script.

Le message indique quel axe a entraîné le refus, comme dans les exemples ci-dessous.

```text
Access to property allowHDR (set) denied in a AVATAR object context.
Access to method SetPosition denied in a OTHER owner context.
Access to property activeTexture (get) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) UnityEngine.Texture2D denied in a SERVER environment context.
```

Juste avant de lever l’exception, le jeu appelle `Debug.Log(Context)`. Le journal du joueur contient donc aussi les valeurs de tous les axes du contexte.

## Règles générales

Ces cas couvrent environ 95 % des liaisons. Certaines enveloppes peuvent appliquer des règles plus strictes.

| Type d’appel | Masques habituels (environnement × objet × propriétaire × portée) |
| --- | --- |
| Lecture d’une propriété Unity (par exemple `transform.position`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`. Vous pouvez lire les objets de toute la scène. |
| Écriture dans une propriété Unity (par exemple `transform.position =`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. Vous ne pouvez modifier que votre propre contenu. |
| Méthode d’instance qui modifie l’état (`AudioSource:Play`, `Rigidbody:AddForce`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. |
| Fonctions utilitaires statiques (`UnityEngine.Mathf.Sin`, `UnityEngine.Physics.Raycast`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`. Il n’y a pas d’instance `this` dont vérifier la portée. |
| Constructeurs réservés aux mondes (par exemple `UnityEngine.NewMesh()`) | `(ANY, WORLD, ANY, SELF)`. Seul un script de monde peut les appeler. |
| API de type singleton (`PlayerAPI`, `InstancesAPI`, `AvatarAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) | La portée vaut `NOT_AVAILABLE`. Le contrôle de portée est donc ignoré. La plupart des membres de ces API sont réservés à `CLIENT`. |

Comme dans le bac à sable WASM, vous pouvez lire des données dans toute la scène. Vous pouvez par exemple lancer un rayon dans le monde depuis un avatar, lire la position d’un joueur distant ou parcourir les props de l’instance. Les écritures sont limitées à votre propre contenu.

Si un appel à une enveloppe lève une exception `ScriptRuntimeException`, repérez l’axe indiqué dans le message et consultez le tableau.

| Axe indiqué dans le message | Cause et correction |
| --- | --- |
| `environment context` | L’appel est interdit dans le contexte actuel (`CLIENT` ou `SERVER`). Ce contrôle n’aura d’effet en pratique que si Lua devient disponible côté serveur. |
| `object context` | L’API est réservée aux mondes, aux avatars ou aux props. Déplacez la logique dans un script hébergé par le bon type de contenu. |
| `owner context` | Vous ne contrôlez pas ce contenu. Conditionnez l’appel à un contrôle du propriétaire comme `if IsWornByMe then ...` ou `if IsSpawnedByMe then ...`. |
| `scope context` | Vous avez accédé à un objet situé hors de la racine de votre contenu. Placez la référence sous votre racine (via `BoundObjects`, un Transform enfant ou l’éditeur du CCK), ou utilisez une API en lecture seule. |

## Source

Le modèle repose sur les types `CVRLuaContext`, `CVRLuaContextPolicy`, `CVRLuaContextTypeExtensions` et les énumérations `CVRLuaEnvironmentContext`, `CVRLuaEnvironmentFlags`, `CVRLuaObjectContext`, `CVRLuaOwnerContext` et `CVRLuaScopeContext`. Les contrôles sont définis dans `BaseScriptedWrapper` (`CheckIfCanAccessConstructor`, `CheckIfCanAccessMethod`, `CheckIfCanAccessProperty`).

## Voir aussi

Le [Catalogue des liaisons](./bindings) répertorie les types enveloppés par module. La page [Sécurité](../security) donne des conseils généraux pour écrire vos scripts. L’environnement d’exécution WASM utilise une variante à trois axes de ce modèle, sans distinction d’environnement, décrite dans la page [Autorisations](/wasm/permissions) de WASM.
