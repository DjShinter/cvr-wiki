---
title: "Contexte et autorisations"
description: "BaseScriptedWrapper vérifie l’environnement, le contexte d’objet, le propriétaire et la portée à chaque lecture ou écriture de propriété et à chaque appel de méthode."
tags: [lua, permissions, security]
source: "ABI.Scripting.CVRSTL.Common.BaseScriptedWrapper (Assembly-CSharp.dll)"
sourceHash: "b6ec2b0481d4"
---

Avant d’accéder à l’objet enveloppé, chaque méthode générée d’une enveloppe Lua appelle `CheckIfCanAccess{Property,Method,Constructor}`. Pour chacun des quatre axes, le contrôle effectue un ET bit à bit entre le masque exigé par l’appel et la valeur courante. Le contexte `CVRLuaContext` fournit les valeurs d’environnement, d’objet et de propriétaire, tandis que l’enveloppe porte la valeur de portée.

L’environnement indique si la machine virtuelle tourne côté client ou côté serveur, tandis que le contexte d’objet distingue les scripts d’avatar, de prop et de monde, ainsi que les appels liés à un événement de la liste d’autorisation. Le contexte de propriétaire indique si le joueur local porte l’avatar ou a fait apparaître le prop. La portée précise, quant à elle, si l’objet enveloppé relève du contenu auquel appartient le script, d’un contenu externe ou du moteur.

Dès que le résultat vaut zéro sur l’un de ces axes, l’enveloppe lève une exception `ScriptRuntimeException` dont le message nomme l’axe à l’origine du refus.

## Axes du contrôle d’accès [#the-four-axes]

Les quatre axes sont représentés par des énumérations `[Flags]`, ce qui permet à un même contrôle d’accepter plusieurs valeurs à la fois.

### Environnement de la machine virtuelle [#environment-where-is-the-vm-running]

```csharp
[Flags]
public enum CVRLuaEnvironmentContext {
    NONE   = 0,
    CLIENT = 1,
    SERVER = 2,
    ANY    = 3,
}
```

Une seconde énumération contient les indicateurs d’environnement qui déterminent les événements auxquels le script *peut s’abonner*, indépendamment de l’environnement dans lequel il s’exécute à cet instant.

```csharp
[Flags]
public enum CVRLuaEnvironmentFlags {
    NONE      = 0,
    ON_CLIENT = 1,
    ON_SERVER = 2,
}
```

Dans le build actuel, les scripts s’exécutent uniquement côté client, puisque toutes les règles `CVRLuaContextPolicy` définissent `allowOnClient: true, allowOnServer: false`. Le modèle prévoit déjà le cas du serveur pour que des scripts Lua réservés à cet environnement puissent être ajoutés sans republier les enveloppes.

### Contexte d’objet du script [#object-what-kind-of-content-hosts-the-script]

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

`LuaScriptFactory.ForLuaBehaviour` fixe le contexte d’objet une fois pour toutes en examinant le contenu racine lors de la création de `CVRLuaContext`.

| Contenu racine | `objContext` |
| --- | --- |
| `CVRAvatar` | `AVATAR` |
| `CVRSpawnable` | `PROP` |
| Scène du monde | `WORLD` |

Le moteur utilise `EVENT_WHITELIST` uniquement lors d’un appel qui emprunte le chemin d’exécution réservé aux événements. Les méthodes ordinaires des enveloppes excluent ce contexte en appliquant le masque `ALL_BUT_EVENTS`.

### Propriétaire du contenu [#owner-does-the-local-user-control-the-content]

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

### Portée de l’objet ciblé [#scope-what-object-is-the-call-touching]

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

Lorsque l’hôte transmet un objet à Lua, il attribue une portée à son enveloppe. Celle-ci implémente `IScriptedWrapper`, qui expose la propriété `ScopeContext`.

| Portée | Signification |
| --- | --- |
| `SELF` | Le `GameObject` ou le `Component` enveloppé descend du Transform racine du script. C’est le cas le plus courant. `gameObject`, `transform`, tout objet accessible par `BoundObjects` et tout objet créé par l’enveloppe pour le script ont initialement la portée `SELF`. |
| `EXTERNAL_CONTENT` | La référence enveloppée provient de l’extérieur de la racine du script. Il peut s’agir de l’objet `Avatar` d’un joueur distant, d’un autre prop trouvé via `SpawnableAPI.AllSpawnables` ou d’un Transform externe renvoyé par une fonction utilitaire de l’API du monde. |
| `INTERNAL` | Réservé aux enveloppes internes au moteur, auxquelles le script ne doit jamais accéder. |
| `NONE` | L’objet fait partie d’une ressource de prefab hors de la scène. Seuls les scripts de monde peuvent lier des prefabs. |
| `NOT_AVAILABLE` | Valeur spéciale pour les enveloppes d’API de type singleton (`PlayerAPI`, `InstancesAPI`, entre autres) qui n’ont pas de portée propre. Lorsque l’enveloppe porte la valeur `NOT_AVAILABLE`, le contrôle de portée est *ignoré*, comme le montre le code ci-dessous. |

## Contrôle d’accès `CheckIfCanAccess` [#the-checkifcanaccess-gate]

Pour vérifier un accès, chaque enveloppe générée appelle l’une des trois méthodes utilitaires définies dans sa classe de base.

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

Le même contrôle s’applique dans `CheckIfCanAccessProperty` et `CheckIfCanAccessConstructor`. Seul l’accès aux propriétés fait intervenir l’indicateur `isSet`, qui précise dans le message d’erreur si le refus concerne une lecture (`get`) ou une écriture (`set`).

Lorsque `ScopeContext` vaut `NOT_AVAILABLE`, le jeu omet le contrôle de portée, ce qui permet d’appeler les membres des API de type singleton comme `PlayerAPI` ou `InstancesAPI` quelle que soit la portée.

## Contexte et règles d’exécution [#context--policy]

Chaque machine virtuelle conserve son état dans `CVRLuaContext`.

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

Selon le type de contenu, la propriété `Policy` renvoie la règle d’exécution `CVRLuaContextPolicy.AVATAR`, `...PROP` ou `...WORLD`.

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

Dans `CVRLuaContextTypeExtensions`, chaque valeur de l’énumération qui désigne un type de contenu est associée à sa règle. Les trois règles ont actuellement les mêmes réglages et réservent l’exécution au client.

```csharp
public static CVRLuaContextPolicy toPolicy(this CVRLuaObjectContext ctxType) => ctxType switch {
    CVRLuaObjectContext.AVATAR => CVRLuaContextPolicy.AVATAR,
    CVRLuaObjectContext.PROP   => CVRLuaContextPolicy.PROP,
    CVRLuaObjectContext.WORLD  => CVRLuaContextPolicy.WORLD,
    _ => throw new ArgumentException("Invalid CVRLuaObjectContext in toPolicy()."),
};
```

Comme les règles sont définies uniquement pour les trois types de contenu, cette sélection lève une exception si le contexte vaut `EVENT_WHITELIST`.

## Exemples détaillés [#worked-examples]

Les exemples qui suivent illustrent les contrôles appliqués par le jeu dans l’enveloppe du composant `Camera` (`_LUAINSTANCE_ScriptedCamera`).

### Lecture de la propriété `Camera.allowHDR` (get) [#read-a-property-cameraallowhdr-get]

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

La lecture est autorisée quels que soient l’environnement de la machine virtuelle, le type de contenu et le propriétaire, sauf pendant l’appel d’une fonction de rappel pour un événement de la liste d’autorisation. La portée par défaut est `ANY`, ce qui permet de lire `allowHDR` même sur une caméra repérée dans la hiérarchie de la scène et qui appartient à un contenu externe.

### Écriture de la propriété `Camera.allowHDR` (set) [#write-a-property-cameraallowhdr-set]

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

Les masques des trois premiers axes restent identiques en écriture, mais la portée doit valoir `SELF`. Le réglage HDR est donc lisible sur n’importe quelle caméra. Pour que le script puisse le *modifier*, la caméra doit se trouver sous la racine du contenu auquel il appartient.

Ce principe, qui permet de lire dans toute la scène et réserve l’écriture à la portée `SELF`, s’applique à tout le module `UnityEngine`.

### Accès à la texture de rendu par `Camera.activeTexture` [#read-a-rendertexture-handle-cameraactivetexture]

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

Certains accesseurs en lecture imposent eux aussi une portée précise. L’enveloppe réserve ainsi la lecture de `activeTexture` à la portée `SELF`, car cet accès renvoie une référence à la texture de rendu utilisée en jeu. La nouvelle enveloppe `_LUAINSTANCE_ScriptedRenderTexture` hérite de la portée de `Context`.

## Limites d’un script selon son contexte [#how-a-script-is-narrowed-in-each-context]

| Le script est rattaché à… | `objContext` | Valeur habituelle de `ownerContext` | Remarques |
| --- | --- | --- | --- |
| L’avatar que vous portez | `AVATAR` | `LOCAL` | `IsWornByMe == true`. `PlayerAPI.LocalPlayer` vous désigne. Les enveloppes des visèmes et des paramètres avancés de l’avatar (AAS) limitent les écritures à `SELF`. |
| L’avatar d’un joueur distant | `AVATAR` | `OTHER` | `IsWornByMe == false`. Les appels qui modifient l’état de votre propre joueur (`SetFlight` et les méthodes similaires) échouent au contrôle du propriétaire. |
| Un prop que vous avez fait apparaître | `PROP` | `LOCAL` | `IsSpawnedByMe == true`. Vous pouvez modifier les Transform et les matériaux de votre prop (portée `SELF`). Les props des autres joueurs ne peuvent pas être déplacés par ce script. |
| Un prop qu’un autre joueur a fait apparaître | `PROP` | `OTHER` | Les lectures sont autorisées. Les écritures dans l’état du prop géré par script échouent au contrôle du propriétaire. |
| La racine d’un monde | `WORLD` | `LOCAL` | Toujours `LOCAL` pour le joueur local. Parmi ces cinq cas, c’est celui qui donne accès au plus grand nombre de membres. |

L’hôte renseigne ces valeurs dans `CVRLuaContext` à la création de la machine virtuelle et les conserve pendant toute sa durée de vie. La machine virtuelle redémarre entièrement à chaque changement d’avatar.

## Refus d’accès [#failure-mode]

L’enveloppe C# lève `ScriptRuntimeException`, une exception standard de MoonSharp que Lua reçoit sous la forme d’une erreur d’exécution. Les scripts CVR ne peuvent pas l’intercepter, car ils n’ont pas accès aux fonctions de gestion des erreurs (`pcall`, `xpcall`, `error`). Vérifiez donc le contexte avant l’appel avec `IsWornByMe`, `IsSpawnedByMe` ou `RunningIn*`. Le jeu consigne l’erreur dans le journal avec la trace de la pile d’appels du script.

Dans chaque exemple ci-dessous, le message d’erreur indique l’axe sur lequel l’accès a été refusé.

```text
Access to property allowHDR (set) denied in a AVATAR object context.
Access to method SetPosition denied in a OTHER owner context.
Access to property activeTexture (get) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) UnityEngine.Texture2D denied in a SERVER environment context.
```

Le journal du jeu contient également les valeurs de tous les axes du contexte, car le jeu appelle `Debug.Log(Context)` juste avant de lever l’exception.

## Règles d’accès usuelles [#rules-of-thumb]

Ces règles s’appliquent à environ 95 % des liaisons, même si certaines enveloppes peuvent imposer des restrictions supplémentaires.

| Type d’appel | Masques habituels (environnement × objet × propriétaire × portée) |
| --- | --- |
| Lecture d’une propriété Unity (par exemple `transform.position`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`. Vous pouvez lire les objets de toute la scène. |
| Écriture dans une propriété Unity (par exemple `transform.position =`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. Vous ne pouvez modifier que votre propre contenu. |
| Méthode d’instance qui modifie l’état (`AudioSource:Play`, `Rigidbody:AddForce`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. |
| Fonctions utilitaires statiques (`UnityEngine.Mathf.Sin`, `UnityEngine.Physics.Raycast`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`. Il n’y a pas d’instance `this` dont vérifier la portée. |
| Constructeurs réservés aux mondes (par exemple `UnityEngine.NewMesh()`) | `(ANY, WORLD, ANY, SELF)`. Seul un script de monde peut les appeler. |
| API de type singleton (`PlayerAPI`, `InstancesAPI`, `AvatarAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) | La portée vaut `NOT_AVAILABLE`. Le contrôle de portée est donc ignoré. La plupart des membres de ces API sont réservés à `CLIENT`. |

Comme dans le bac à sable WASM, la lecture est autorisée dans toute la scène. Un script peut ainsi lancer un rayon dans le monde depuis un avatar, lire la position d’un joueur distant ou parcourir les props de l’instance. Il peut uniquement écrire dans le contenu auquel il appartient.

Si un appel à une enveloppe lève une exception `ScriptRuntimeException`, cherchez dans le tableau l’axe nommé dans le message pour connaître la cause du refus et la correction à apporter.

| Axe indiqué dans le message | Cause et correction |
| --- | --- |
| `environment context` | L’appel est interdit dans le contexte actuel (`CLIENT` ou `SERVER`). Ce contrôle n’aura d’effet en pratique que si Lua devient disponible côté serveur. |
| `object context` | L’API est réservée aux mondes, aux avatars ou aux props. Déplacez la logique dans un script hébergé par le bon type de contenu. |
| `owner context` | Vous ne contrôlez pas ce contenu. Conditionnez l’appel à un contrôle du propriétaire comme `if IsWornByMe then ...` ou `if IsSpawnedByMe then ...`. |
| `scope context` | Vous avez accédé à un objet situé hors de la racine de votre contenu. Placez la référence sous votre racine (via `BoundObjects`, un Transform enfant ou l’éditeur du CCK), ou utilisez une API en lecture seule. |

## Source [#source]

Dans le jeu, les types `CVRLuaContext`, `CVRLuaContextPolicy`, `CVRLuaContextTypeExtensions` et les énumérations `CVRLuaEnvironmentContext`, `CVRLuaEnvironmentFlags`, `CVRLuaObjectContext`, `CVRLuaOwnerContext` et `CVRLuaScopeContext` définissent le modèle. La classe `BaseScriptedWrapper` applique les contrôles dans les méthodes `CheckIfCanAccessConstructor`, `CheckIfCanAccessMethod`, `CheckIfCanAccessProperty`.

## Ressources complémentaires [#related]

Le [Catalogue des liaisons](./bindings) recense par module tous les types exposés par une enveloppe, tandis que la page [Sécurité](../security) présente les principes généraux à suivre pour écrire des scripts. La page [Autorisations](/wasm/permissions) décrit le modèle apparenté de l’environnement d’exécution WASM, qui utilise trois axes et ne distingue pas le client du serveur.
