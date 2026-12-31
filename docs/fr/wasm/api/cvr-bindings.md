---
title: API CVR
description: "API WASM de ChilloutVR par type (Player, LocalPlayer, Avatar, Prop, Portal, Networking, World, FileStorage, etc.), signatures et contextes d’utilisation."
tags: [wasm, api, cvr]
source: "CVR.Player (Assembly-CSharp.dll)"
sourceHash: "3dac43cd83bc"
---

Les scripts utilisent les types de ChilloutVR présentés ici pour trouver des joueurs, des props, des avatars et des portails, déplacer le joueur local, envoyer des messages réseau et enregistrer des fichiers. Pour chaque membre figurent la signature C#, la valeur de retour ou l’action effectuée, les types de contenu compatibles et les précisions nécessaires à son utilisation.

Les tableaux correspondent au CCK 4.0.3-Preview.2-WASM (module WASM du CCK 0.0.86) avec la version public-scripting du 31 décembre 2026 (build 27800895).

## Lecture des tableaux [#reading-the-tables]

La colonne Disponibilité indique les types de contenu dans lesquels un appel produit un effet. « Tous » désigne les scripts de monde, de prop et d’avatar. « Monde, prop » indique que le membre effectue un contrôle d’accès : il fonctionne dans les mondes et les props, mais lève une exception dans les scripts d’avatar, car la version actuelle du jeu n’attribue aucun propriétaire à ces scripts alors que chaque contrôle en exige un (voir [Contenu propre au script](index.md#your-own-content)). « Monde » désigne uniquement les scripts de monde. Dans un prop ou un avatar, un tel appel compile, reste sans effet et renvoie une valeur par défaut.

Un appel agit sur le client local. Rien n’est transmis aux autres joueurs sauf indication dans le tableau. Cependant, les scripts de monde s’exécutent sur chaque client de l’instance et les scripts de prop sur chaque client qui autorise leur exécution. Une ligne qui modifie le joueur local (réapparition, téléportation, vitesse) affecte donc tous les joueurs dont le client l’exécute. Si un seul joueur doit être concerné, effectuez d’abord une vérification, par exemple avec `player == LocalPlayer.PlayerObject` dans un événement de déclenchement ou avec `WasmUtils.GetOwnerContext()` dans un prop.

Les objets `Player`, `Prop`, `Avatar` et les autres objets de cette API sont des références à des objets du jeu. Deux références au même joueur sont égales avec `==`. Une référence à un objet disparu (un joueur qui a quitté l’instance ou un prop supprimé) est égale à `null`. Le script reçoit les erreurs sous forme d’exceptions qui contiennent le message du jeu. Voir [Appels qui échouent selon le contexte](index.md#when-a-call-does-not-work-where-you-are).

Placez `using CVR;` et `using WasmScripting;` en tête des scripts. `Networking` et `SendType` se trouvent dans `WasmScripting` lors de la compilation du script par Unity et dans `CVR` lors de la compilation par le CCK. Leur nom qualifié complet provoque donc une erreur dans l’un des deux cas.

## Player [#player]

`CVR.Player` représente un joueur de l’instance, local ou distant.

| Membre | Valeur de retour ou action | Disponibilité | Notes |
| --- | --- | --- | --- |
| `static Player[] GetAllPlayers()` | Tous les joueurs de l’instance | Tous | Les joueurs distants d’abord, le joueur local en dernier |
| `static Player[] GetRemotePlayers()` | Tous les joueurs sauf le joueur local | Tous | |
| `string GetUserId()` | Identifiant utilisateur du joueur | Monde, prop | `00000000-0000-0000-0000-000000000000` sauf si le joueur a accordé l’autorisation `AccessUserIdentity` au monde actuel, voir ci-dessous |
| `string GetUsername()` | Nom d’affichage du joueur | Monde, prop | Aucune autorisation particulière requise |
| `short GetNetworkId()` | Identifiant utilisé pour adresser les messages réseau | Tous | Pour désigner un joueur aux autres clients, envoyez cet identifiant plutôt que l’objet `Player` |
| `GameObject GetGameObject()` | GameObject racine du joueur | Tous | En lecture seule, car il ne fait pas partie du contenu du script |
| `AvatarPoint GetViewPoint()` | Point de vue de l’avatar au niveau des yeux | Tous | Voir [AvatarPoint](#avatarpoint) |
| `AvatarPoint GetVoicePoint()` | Point d’origine de la voix du joueur | Tous | Tête, main ou hanches, selon le parent de la voix défini sur l’avatar |
| `float GetInitialHeight()` | Hauteur des yeux de l’avatar lors de son envoi, en mètres | Tous | 1,8 pour un joueur distant dont l’avatar n’est pas chargé |
| `float GetCurrentHeight()` | Hauteur actuelle des yeux par rapport aux pieds du joueur, en mètres | Tous | Varie lorsque le joueur s’accroupit, s’allonge au sol ou change l’échelle de son avatar |
| `Vector3 GetGravity()` | Gravité qui agit sur le joueur | Tous | Tient compte des zones de gravité |
| `Avatar GetWornAvatar()` | Avatar du joueur | Tous | `null` tant que l’avatar du joueur n’est pas chargé sur le client local : téléchargement ou traitement en cours, attente du joueur qui le porte, blocage ou remplacement forcé par son Lookalike du fait des filtres du joueur local ou de la modération personnelle, échec du chargement ou déchargement après 60 secondes de masquage (par défaut) en raison de la distance ou de la limite d’avatars affichés. Pendant ce temps, le client affiche son Lookalike, la silhouette de secours ou, pour un avatar générique, le modèle générique de remplacement. Pour le joueur local, la valeur est `null` pendant le chargement de son avatar, après un échec de chargement ou un blocage et pendant la prévisualisation de son Lookalike. Avant la version 2026.6.0, en cas de blocage ou d’échec, la méthode renvoyait l’avatar de secours du jeu |
| `Prop[] GetSpawnedProps()` | Props que le joueur local a fait apparaître | Tous | Renvoie les props du joueur local quel que soit le joueur sur lequel la méthode est appelée. Une entrée vaut `null` tant que le prop correspondant est en cours de chargement |
| `void SetOriginPosition(Vector3 targetPos)` | Aucune valeur | Monde, prop | Non implémenté dans la version actuelle du jeu. L’appel lève une exception et le script reçoit une `WasmRemoteException` avec le message « The method or operation is not implemented. » Utilisez `LocalPlayer.CharacterController.SetPosition` |
| `void SetOriginRotation(Quaternion targetRot)` | Aucune valeur | Monde, prop | Non implémenté dans la version actuelle du jeu. L’appel lève une exception et le script reçoit une `WasmRemoteException` avec le message « The method or operation is not implemented. » Utilisez `LocalPlayer.CharacterController.SetRotation` |

`GetUserId()` tient compte du choix du joueur pour le monde où il se trouve, y compris dans les scripts de prop. Dans `OnWorldPermissionsChanged`, juste après l’acceptation de la demande par le joueur, la méthode renvoie encore l’identifiant vide, car le jeu applique le nouveau choix après avoir appelé les scripts. Lisez l’identifiant plus tard, par exemple dans le prochain appel à `Update`. Voir [Autorisations des mondes](../world-permissions.md).

## LocalPlayer [#localplayer]

`CVR.LocalPlayer` est une classe statique qui représente le joueur sur le client local. Les déplacements et la physique relèvent de `LocalPlayer.CharacterController`, qui fait l’objet de la page [LocalPlayer.CharacterController](character-controller.md).

| Membre | Valeur de retour ou action | Disponibilité | Notes |
| --- | --- | --- | --- |
| `static Player PlayerObject { get; }` | Joueur local sous forme de `Player` | Tous | Utilisez `==` pour retrouver le joueur local dans les événements et les listes |
| `static float GetPlaySpaceScale()` | Taille de l’avatar local divisée par la taille réelle du joueur en VR, ou par 1,6 m en mode bureau | Tous | |
| `static Vector3 GetPlaySpaceOffset()` | En VR, décalage du casque par rapport au centre de l’espace de jeu, dans le plan du sol | Tous | `Vector3.zero` en mode bureau |
| `static void SetHeadHiddenCamera(Camera camera, bool hideHead)` | Masque la tête de l’avatar local dans l’image rendue par `camera` | Monde, prop | La caméra doit appartenir au contenu du script. Passez `false` pour afficher de nouveau la tête |
| `static void Respawn()` | Fait réapparaître le joueur local à l’un des points d’apparition du monde | Monde, prop | Respecte la règle et le rayon d’apparition du monde, fait se lever le joueur s’il occupe un siège, laisse les menus ouverts et déclenche `OnPlayerRespawned` |

`Respawn()` et chaque méthode d’écriture de `CharacterController` agissent sur le joueur dont le client exécute la ligne. Dans un prop, cela concerne chaque joueur dont le client exécute le script du prop (par défaut, le joueur qui l’a fait apparaître et ses amis). Un prop qui appelle `LocalPlayer.Respawn()` dans `Start` les fait donc tous réapparaître. Les anciens scripts qui appellent `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation`, `SetImmobilized` ou `IgnoreCollision` doivent utiliser les méthodes de `LocalPlayer.CharacterController`.

## Avatar [#avatar]

`CVR.Avatar` représente un avatar chargé dans l’instance. Unity possède également une classe `Avatar`. Dans un script qui contient à la fois `using CVR;` et `using UnityEngine;`, écrivez `CVR.Avatar` pour éviter l’erreur de compilation CS0104.

| Membre | Valeur de retour ou action | Disponibilité | Notes |
| --- | --- | --- | --- |
| `static Avatar[] GetAllAvatars()` | Tous les avatars chargés, y compris l’avatar local | Tous | |
| `static Avatar GetCurrentAvatar()` | Dans un script d’avatar, l’avatar auquel il appartient | Tous | `null` dans les scripts de monde et de prop |
| `Player GetWearer()` | Joueur qui porte l’avatar | Tous | `null` si personne ne le porte |
| `string GetName()` | Nom de publication de l’avatar | Tous | |
| `string GetContentId()` | Identifiant de contenu de l’avatar | Tous | |
| `GameObject GetRootObject()` | GameObject racine de l’avatar | Tous | En lecture seule |
| `Transform GetRootTransform()` | Transform racine de l’avatar | Tous | En lecture seule |
| `void SetCollisionExcludeLayers(LayerMask layerMask)` | Fait ignorer les calques indiqués à tous les colliders de l’avatar | Monde, prop | Sur n’importe quel avatar, uniquement sur le client local. Remplace les calques exclus de chaque collider, y compris les colliders inactifs |
| `LayerMask GetCollisionExcludeLayers()` | Dernier masque défini par cette API | Tous | `0` tant qu’aucun masque n’a été défini. La méthode ne lit pas les valeurs des colliders |
| `void ResetCollisionExcludeLayers()` | Efface les calques exclus de tous les colliders de l’avatar | Monde, prop | Vide la sélection de calques exclus, sans rétablir celle de l’avatar lors de son envoi |

## AvatarPoint [#avatarpoint]

`CVR.AvatarPoint` représente un point suivi sur l’avatar d’un joueur. Les méthodes `Player.GetViewPoint()` et `Player.GetVoicePoint()` permettent de l’obtenir. Aucun de ses membres n’effectue de contrôle d’accès. Tous sont donc utilisables dans les scripts de monde, de prop et d’avatar.

| Membre | Valeur de retour |
| --- | --- |
| `Transform GetPointTransform()` | Transform du point sur l’avatar, ou `null` tant qu’aucun avatar n’est chargé (voir ci-dessous) |
| `Vector3 GetPointPosition()` | Position dans le repère du monde |
| `Vector3 GetLocalPointPosition()` | Position relative à l’objet auquel le point est attaché (l’os de la tête pour le point de vue, l’os parent de la voix pour le point vocal, la racine de l’avatar sur un avatar non humanoïde) |
| `Vector3 GetRelativePointPosition()` | Position dans le repère du monde moins la position de la racine de l’avatar (celle de l’objet du joueur tant qu’aucun avatar n’est chargé), sans application de rotation |
| `Quaternion GetPointRotation()` | Rotation dans le repère du monde |
| `Quaternion GetLocalPointRotation()` | Rotation relative à l’objet auquel le point est attaché |
| `Quaternion GetRelativePointRotation()` | Rotation relative à celle de la racine de l’avatar (celle de l’objet du joueur tant qu’aucun avatar n’est chargé) |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | Axes du point dans le repère du monde |

Au chargement d’un avatar, le jeu place le point de vue sur l’os de la tête, à la position de vue définie sur l’avatar. Il l’oriente de sorte que son axe avant corresponde à celui de l’avatar au repos. Le point vocal se situe sur l’os choisi comme parent de la voix, à la position définie pour la voix. Les deux points suivent leur os respectif. Le point de vue suit donc l’inclinaison verticale de l’os de la tête dans la mesure où celui-ci s’incline. Ce point est distinct de la caméra : pour une visée qui doit coïncider avec le réticule en mode bureau, utilisez `Camera.main` (voir [Caméras de CVR](cvr-camera.md#the-players-view-cameramain)).

Sur un avatar non humanoïde, en l’absence d’os de tête, le jeu attache les deux points au GameObject racine de l’avatar, aux positions de vue et de voix définies sur celui-ci. `GetPointTransform()` renvoie toujours un Transform, mais le point suit uniquement la rotation de la racine de l’avatar, de sorte que son axe avant ne s’incline jamais verticalement.

Tant que le client local représente un joueur distant par son [Lookalike](/avatars/lookalikes) ou par la silhouette de secours (avatar en cours de chargement, masqué par la distance, bloqué ou dont le chargement a échoué), toutes les méthodes de lecture sauf `GetPointTransform()` lisent le point de vue ou le point vocal du modèle de remplacement, qui suit la tête de ce modèle. Les valeurs locales sont alors relatives à sa tête. `GetPointTransform()` continue de renvoyer le point de l’avatar lui-même : celui de l’avatar masqué tant qu’il reste chargé, puis `null` lorsqu’aucun avatar n’est chargé.

Si l’avatar d’un joueur est signalé sur le réseau comme générique, les autres joueurs voient le modèle générique de remplacement du jeu au lieu d’un Lookalike humanoïde ou de la silhouette de secours. En cas d’échec du chargement de l’avatar, la silhouette de secours rouge s’affiche néanmoins. Le modèle générique n’a ni point de vue ni point vocal. Pour ce joueur, les méthodes de lecture utilisent donc le point de l’avatar masqué tant que celui-ci reste chargé, puis un point situé à 1,6 m au-dessus de l’objet du joueur, avec la rotation de cet objet. Ce même point à 1,6 m sert pour un joueur distant sans avatar chargé, sans Lookalike et sans silhouette de secours.

Pour le joueur local, la silhouette de secours portée pendant le chargement de son avatar, après un échec de chargement ou un blocage, ainsi que le Lookalike pendant sa prévisualisation, sont configurés comme un avatar. Les points du joueur local et `GetPointTransform()` suivent donc ces modèles. Les Transforms de ces points sont extérieurs au contenu du script et accessibles en lecture seule, sans possibilité de les déplacer.

## Prop [#prop]

`CVR.Prop` représente un prop apparu dans l’instance.

| Membre | Valeur de retour ou action | Disponibilité | Notes |
| --- | --- | --- | --- |
| `static Prop[] GetAllProps()` | Tous les props de l’instance | Tous | Une entrée vaut `null` lorsque le prop correspondant n’a aucun objet chargé sur le client local, par exemple pendant son téléchargement ou après son masquage par le joueur |
| `static Prop GetCurrentProp()` | Dans un script de prop, le prop auquel il appartient | Tous | `null` dans les scripts de monde et d’avatar |
| `Player GetSpawner()` | Joueur qui a fait apparaître le prop | Tous | `null` lorsque ce joueur n’est pas dans l’instance |
| `string GetName()` | Nom de publication du prop | Tous | |
| `string GetContentId()` | Identifiant de contenu du prop | Tous | |
| `GameObject GetRootObject()` | GameObject racine du prop | Tous | En lecture seule sauf si le prop fait partie du contenu propre au script |
| `Transform GetRootTransform()` | Transform racine du prop | Tous | En lecture seule sauf si le prop fait partie du contenu propre au script |
| `void Destroy()` | Retire le prop | Monde, prop | Dans un prop, seul le client du joueur qui l’a fait apparaître peut appeler la méthode. Sur les autres clients, l’appel lève une exception. Voir ci-dessous |
| `void SetCollisionExcludeLayers(LayerMask layerMask)` | Fait ignorer les calques indiqués à tous les colliders du prop | Monde, prop | Sur n’importe quel prop, uniquement sur le client local. Remplace les calques exclus de chaque collider |
| `LayerMask GetCollisionExcludeLayers()` | Dernier masque défini par cette API | Tous | `0` tant qu’aucun masque n’a été défini |
| `void ResetCollisionExcludeLayers()` | Efface les calques exclus de tous les colliders du prop | Monde, prop | Vide la sélection de calques exclus |

L’effet de `Destroy()` dépend du joueur qui a fait apparaître le prop. Si c’est le joueur local, le prop est supprimé pour tout le monde. Dans les autres cas, le prop est seulement masqué sur le client local, comme avec l’option Hide du menu. Les props qui font partie du monde ou que le jeu a fait apparaître ne sont pas affectés. Un script de monde s’exécute sur chaque client. Un appel à `Destroy()` sur tous les clients supprime donc le prop, car le client du joueur qui l’a fait apparaître le retire pour tout le monde.

Ce script de prop retire le prop auquel il appartient au bout d’une minute. Seule la copie du script sur le client du joueur qui a fait apparaître le prop agit, car elle seule peut appeler `Destroy()` :

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class TimedProp : WasmBehaviour
{
    public float lifetime = 60f;
    float timer;

    void Update()
    {
        // Every client runs this script. Only the spawner's copy may delete the prop.
        if (WasmUtils.GetOwnerContext() != CVRScriptOwnerContext.Self) return;

        timer += Time.deltaTime;
        if (timer < lifetime) return;

        Prop prop = Prop.GetCurrentProp();
        if (prop != null) prop.Destroy();   // spawned by this player: removed for everyone
        enabled = false;
    }
}
```

## Portal [#portal]

`CVR.Portal` représente un portail de l’instance. Le script reçoit les portails dans `OnPortalCreated(Portal portal)` et `OnPortalDestroyed(Portal portal)`, voir [Événements](../events.md).

| Membre | Valeur de retour ou action | Disponibilité | Notes |
| --- | --- | --- | --- |
| `Player Spawner { get; }` | Joueur qui a placé le portail | Tous | `null` après la disparition du portail ou lorsque ce joueur n’est pas dans l’instance |
| `GameObject RootObject { get; }` | GameObject racine du portail | Tous | `null` après la disparition du portail |
| `Transform RootTransform { get; }` | Transform racine du portail | Tous | `null` après la disparition du portail |
| `Vector3 GetPosition()` | Position du portail | Tous | `Vector3.zero` après la disparition du portail |
| `Quaternion GetRotation()` | Rotation du portail | Tous | `Quaternion.identity` après la disparition du portail |
| `void SetPosition(Vector3 position)` | Déplace le portail | Monde, prop | Sur n’importe quel portail, uniquement sur le client local. Sans effet après la disparition du portail |
| `void SetRotation(Quaternion rotation)` | Fait pivoter le portail | Monde, prop | Mêmes conditions que pour `SetPosition` |
| `bool IsAnchored()` | Indique si le portail est attaché à un objet parent | Tous | Normalement vrai uniquement pour les portails placés dans le monde avec le CCK |

Contrairement aux autres types, un objet `Portal` n’est jamais égal à `null` après la fermeture du portail. Vérifiez plutôt `portal.RootObject == null`.

## Networking [#networking]

`Networking` transmet des octets entre les copies d’un même script sur différents clients. La page [Réseau](../networking.md) décrit la livraison des messages, les budgets et les méthodes de gestion de l’autorité.

| Membre | Valeur de retour ou action | Disponibilité | Notes |
| --- | --- | --- | --- |
| `static void SendMessage(Span<byte> message, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` | Met en file d’attente un message destiné au même contenu sur d’autres clients | Tous | Si `playerIds` vaut `null` ou est un tableau vide, le message est envoyé à tous les autres joueurs. Dans une liste, l’identifiant du joueur local et ceux des joueurs absents de l’instance sont ignorés. Si aucun identifiant ne reste, rien n’est envoyé |
| `static void SendMessage(BufferWriter writer, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` | Même opération avec l’envoi de `writer.Span` | Tous | Voir [BufferReader et BufferWriter](buffer-reader-writer.md) |
| `static OnReceiveMessageEvent OnReceiveMessage` | Gestionnaire de réception, `void (Player sender, Span<byte> message)` | Tous | Simple champ de type délégué. Ajoutez le gestionnaire avec `+=`, car `=` remplace ceux qu’ont ajoutés les autres comportements. Le span n’est valide que pendant l’appel. Copiez les données à conserver |
| `static bool WillMessageBeDropped(int messageSize)` | Indique si un message de cette taille serait abandonné à cet instant | Tous | |
| `static float NetworkCloggedPercentage()` | Part utilisée du budget d’envoi en pointe | Tous | Fraction comprise entre 0 et 1, et non pourcentage |
| `static int Ping { get; }` | Temps aller-retour jusqu’au serveur de jeu, en millisecondes | Tous | |
| `static Player GetInstanceOwner()` | Objet qui ne représente aucun joueur réel | Tous | Fonction provisoire dans cette version. Le résultat n’est égal à aucun joueur. Utilisez la méthode de l’identifiant réseau le plus bas décrite sur la page [Réseau](../networking.md) |
| `static long GetServerStartTime()` | `0` | Tous | Fonction provisoire dans cette version |
| `static long GetServerUptime()` | Horodatage Unix actuel en millisecondes | Tous | Car l’heure de démarrage vaut `0` |

Un message de plus de 8 113 octets ou qui porterait la taille de la file d’attente à plus de 262 144 octets est abandonné sans erreur, de même que tout envoi lorsque le client est déconnecté. `SendType` propose `Unreliable`, `UnreliableSequenced` et `Reliable`. La version actuelle du jeu traite les envois de type `UnreliableSequenced` de la même manière que ceux de type `Unreliable`. Avec `loopback: true`, le gestionnaire local `OnReceiveMessage` s’exécute aussi immédiatement avec le joueur local comme expéditeur, sans passer par le réseau.

## WasmUtils [#wasmutils]

`WasmScripting.WasmUtils` permet de consulter les informations sur le script lui-même et sur les objets. Aucun de ses membres n’effectue de contrôle d’accès.

| Membre | Valeur de retour | Notes |
| --- | --- | --- |
| `static CVRScriptObjectContext GetObjectContext()` | `World`, `Prop` ou `Avatar` : type de contenu pour lequel le script a été compilé | Déterminé à la compilation, donc sans coût à l’exécution |
| `static CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` | `Self` pour le contenu propre au script, `ExternalContent` pour les autres contenus, `None` pour un prefab en tant que ressource | Vérifiez cette valeur avant de modifier un objet dont le script n’est pas à l’origine. Un objet détruit conserve sa valeur précédente. Faites donc d’abord le test `== null` |
| `static CVRScriptOwnerContext GetOwnerContext()` | Prop : `Self` sur le client du joueur qui l’a fait apparaître, `Other` sur les autres clients. Monde : `Any`. Avatar : `None` dans cette version | Un monde obtient `Any` au lieu de `Self`, contrairement à ce qu’indique le commentaire du CCK. Dans du code commun aux mondes et aux props, utilisez le test `(GetOwnerContext() & CVRScriptOwnerContext.Self) != 0` |

Les valeurs sont `CVRScriptObjectContext.None` 0, `Avatar` 1, `Prop` 2, `World` 4 ; `CVRScriptScopeContext.None` 0, `Self` 1, `ExternalContent` 2, `Any` 3 ; et `CVRScriptOwnerContext.None` 0, `Self` 1, `Other` 2, `Any` 3.

`WasmScripting.ProxyExtensions` ajoute `bool IsDestroyed(this object obj)`, qui renvoie vrai dès que l’objet n’existe plus. Le test est identique à `obj == null`. L’ajout d’un composant issu d’une classe de script dérivée de `WasmBehaviour` avec `GameObject.AddComponent<T>()` semble possible, mais lève une exception dans la version actuelle du jeu (voir [API non exposées](not-exposed.md#in-the-module-but-not-callable)). En revanche, `CVR.CVRUtils.CrashVM()` fonctionne en jeu : la méthode arrête sur le client local tous les scripts du monde auquel le script appartient, ou de la copie du prop ou de l’avatar à laquelle il appartient, jusqu’au prochain chargement du contenu. Elle existe uniquement dans l’API de compilation du CCK. Placez donc l’appel dans un bloc `#if CVR_SCRIPTING_ENVIRONMENT` pour éviter une erreur de compilation dans Unity (voir [Limites](../limits.md#what-a-call-that-runs-over-does)).

## World [#world]

`CVR.World` est destiné à décrire le monde actuel. Ses trois membres sont exposés uniquement aux scripts de monde et aucun n’est implémenté dans la version actuelle du jeu. L’appel lève une exception et le script reçoit une `WasmRemoteException` avec le message « The method or operation is not implemented. » Un bloc `catch (NotImplementedException)` n’intercepte jamais cette exception. Interceptez `Exception`.

| Membre | Valeur de retour prévue |
| --- | --- |
| `static World GetCurrentWorld()` | Monde actuel |
| `string Name { get; }` | Nom du monde |
| `string ContentId { get; }` | Identifiant de contenu du monde |

## WorldSettings [#worldsettings]

`CVR.WorldSettings` permet de masquer les props ou les autres joueurs pour le joueur local. Les deux membres sont réservés aux scripts de monde. Dans les props et les avatars, ils restent sans effet. La page [Paramètres du monde](world-settings.md) décrit ce que voit le joueur.

| Membre | Action |
| --- | --- |
| `static void SetPropVisibility(bool visibility)` | `false` retire les props du joueur local, masque ceux des autres joueurs et empêche de faire apparaître des props sur ce client |
| `static void SetPlayerVisibility(bool visibility)` | `false` masque tous les autres joueurs sur ce client |

## WorldPermissions [#worldpermissions]

`WasmScripting.WorldPermissions` demande au joueur l’accès aux identifiants utilisateur et au stockage de fichiers. Seuls les scripts de monde peuvent demander ces autorisations. La page [Autorisations des mondes](../world-permissions.md) présente la demande affichée et l’emplacement d’enregistrement des choix.

| Membre | Type et valeur par défaut | Signification |
| --- | --- | --- |
| `AccessUserIdentity` | `bool`, `false` | `Player.GetUserId()` renvoie les véritables identifiants |
| `FileStorageApiAllowed` | `bool`, `false` | Les appels à `FileStorage` fonctionnent |
| `FileStorageReadRawFiles` | `bool`, `false` | `FileStorage` peut lire les fichiers que le joueur a placés dans le dossier de stockage du monde. Dans la version actuelle du jeu, cette autorisation est également nécessaire pour créer de nouveaux fichiers, voir [FileStorage](#filestorage) |
| `FileStorageStorageLimit` | `long`, `4194304` | Quota de stockage en octets (4 Mio) |
| `HttpApiAllowed` | `bool`, `false` | Réservé pour une utilisation future : la version actuelle du jeu n’a pas d’API HTTP |
| `HttpAllowedDomains` | `string[]`, `null` | Réservé. Chaque entrée doit commencer par `https://`, sinon `Request` lève une exception |
| `static WorldPermissions CurrentPermissions { get; }` | | Autorisations accordées par le joueur, mises à jour avant l’exécution de `OnWorldPermissionsChanged` |
| `static void Request(WorldPermissions permissions)` | | Affiche la demande d’autorisation, au plus une fois par chargement du monde et seulement si la demande diffère des choix précédents du joueur |

La réponse du joueur arrive dans `void OnWorldPermissionsChanged(WorldPermissions permissions)`, qui s’exécute sur chaque comportement du monde, qu’il soit activé ou non. Si l’argument est inutile, `void OnWorldPermissionsChanged()` fonctionne également.

## FileStorage [#filestorage]

`WasmScripting.FileStorage` permet de lire et d’écrire les fichiers propres au monde sur l’ordinateur du joueur. L’API est réservée aux scripts de monde. Tant que le joueur n’a pas autorisé le stockage de fichiers, chaque appel sauf `GetTotalCapacity()` lève une exception avec le message `File Storage API is currently not permitted.` La page [Stockage de fichiers](../file-storage.md) détaille les noms de fichiers, les quotas et les erreurs.

| Membre | Valeur de retour ou action |
| --- | --- |
| `static CVRFile ReadFile(string fileName)` | Fichier entier. Lève une exception si le fichier n’existe pas. Vérifiez d’abord avec `FileExists` |
| `static CVRFile ReadFile(string fileName, int offset, int length)` | `length` octets à partir de `offset`, ou un fichier vide si cette plage dépasse la fin du fichier |
| `static void WriteFile(string fileName, Span<byte> bytes)` | Remplace le contenu du fichier par `bytes` ou crée le fichier (voir ci-dessous) |
| `static void WriteFile(string fileName, Span<byte> bytes, int offset)` | Prévu pour écrire `bytes` à la position `offset` dans un fichier existant. Dans la version actuelle du jeu, un `offset` de 0 écrase le début du fichier et conserve le reste, alors que tout `offset` supérieur à 0 ajoute `bytes` à la fin du fichier entier. Lève une exception si aucun fichier de ce nom n’existe encore. Pour modifier des octets au milieu, lisez le fichier, modifiez les octets et réécrivez le fichier entier avec `WriteFile(string, Span<byte>)` (voir [Stockage de fichiers](../file-storage.md#differences-in-the-current-game-build)) |
| `static void DeleteFile(string fileName)` | Supprime le fichier |
| `static void RenameFile(string oldFileName, string newFileName)` | Renomme le fichier. Sans effet si le fichier d’origine est absent, lève une exception si le nouveau nom existe déjà |
| `static bool FileExists(string fileName)` | Indique si le fichier existe |
| `static string[] GetFiles()` | Noms des fichiers du monde |
| `static int GetFileSize(string fileName)` | Taille du fichier sur le disque. Pour les fichiers écrits par le monde, elle comprend un petit en-tête et dépasse donc la taille des données |
| `static long GetTotalSize()` | Nombre d’octets occupés par les fichiers du monde sur le disque |
| `static long GetTotalCapacity()` | Quota accordé par le joueur, en octets |

Dans la version actuelle du jeu, un nom de fichier qui n’existe pas encore n’est reconnu que si le joueur a également accordé `FileStorageReadRawFiles`. Sans cette autorisation, les appels à `WriteFile` ou à `RenameFile` avec un nouveau nom, ainsi qu’à `ReadFile`, `GetFileSize` ou `DeleteFile` sur un fichier absent, lèvent une exception `ArgumentNullException`. Demandez donc `FileStorageReadRawFiles` en même temps que `FileStorageApiAllowed` et vérifiez avec `FileExists` avant de lire un fichier. La page [Stockage de fichiers](../file-storage.md) répertorie toutes les différences.

`CVRFile` possède les membres `int Length` et `Bytes`. `Bytes` est de type `Span<byte>` dans le build et `byte[]` dans Unity. Utilisez-le donc comme un span (`new BufferReader(file.Bytes)`, `file.Bytes.Length`), ce qui compile dans les deux cas.

## CVRInput et autres types [#cvrinput-and-the-rest]

`CVR.CVRInput` permet de lire les commandes de déplacement, d’orientation du regard et les boutons du joueur local. Un script de monde peut les remplacer. Ce type fait l’objet de la page [Commandes de CVR](cvr-input.md). `CVR.CVRClone` et `CVR.CVRCamera` figurent dans certaines versions de l’API, mais sont inutilisables dans ce build. Voir [API non exposées](not-exposed.md#in-the-module-but-not-callable) et [Caméras de CVR](cvr-camera.md).

## Pages associées [#related]

La [Référence de l’API](index.md) explique la règle d’accès au contenu propre au script et les effets des appels qui échouent. La [Référence des types](/wasm/api/types/) consacre une page à chaque type avec des indicateurs de disponibilité. La page [Autorisations](../permissions.md) détaille les contrôles d’accès.
