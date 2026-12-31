---
title: Cycle de vie d’un script
description: "Démarrage WASM dans ChilloutVR : ordre du constructeur, Awake, OnEnable et Start, exécution par image et effets du retrait ou du rechargement."
tags: [wasm, lifecycle]
source: "WasmScripting.WasmRuntimeBehaviour (Assembly-CSharp.dll)"
sourceHash: "1db24a98b7f5"
---

Un script WASM suit l’ordre habituel de Unity (`Awake`, `OnEnable`, `Start`, puis les événements par image), précédé de quelques étapes qui appliquent les valeurs définies dans l’Inspector. Les scripts de monde s’exécutent sur tous les clients, tandis que ceux des avatars et des props ne s’exécutent que sur les clients dont le filtre de contenu Scripts les autorise. Cette page décrit le cycle de vie d’un script, du chargement au retrait du contenu, puis la manière de le tester.

## Démarrage des scripts [#when-your-scripts-start]

| Contenu | Moment du démarrage du module |
| --- | --- |
| Monde | Pendant le chargement de la scène du monde, avant que le moindre objet de la scène exécute `Awake`. |
| Prop | Pendant le chargement du prop, avant son apparition. |
| Avatar | Pendant le chargement de l’avatar d’un joueur, avant son apparition. |

Lorsqu’un client charge un module pour la première fois, il le compile et conserve la copie compilée dans son cache, ce qui accélère les chargements ultérieurs du même contenu.

Au démarrage du module, le jeu crée tous les scripts du contenu en même temps, sur les objets actifs comme inactifs. Les fonctions de rappel habituelles de Unity s’exécutent ensuite à mesure que les objets deviennent actifs.

1. Le jeu crée chaque objet script avec `new`, ce qui exécute son constructeur et ses initialiseurs de champs. Les valeurs de l’Inspector ne sont pas encore appliquées.
2. Le jeu applique à chaque script, à tour de rôle, les valeurs de l’Inspector enregistrées à la compilation, puis appelle immédiatement sa méthode `OnAfterDeserialize`. À ce stade, les autres scripts n’ont peut-être pas encore reçu leurs valeurs. Évitez donc de lire les champs d’autres scripts dans `OnAfterDeserialize`.
3. Pour chaque objet actif, `Awake` s’exécute, puis `OnEnable` si le composant est activé.
4. Si le composant est activé, `Start` s’exécute avant le premier `Update` du script.
5. Les événements par image commencent.

Les étapes 1 et 2 se terminent pour tous les scripts avant le premier appel à `Awake`. Chaque script peut donc utiliser des références à d’autres scripts dans `Awake`, puisque leurs champs contiennent déjà les valeurs de l’Inspector. Un script sur un objet inactif passe par les étapes 1 et 2 au chargement, mais son `Awake` attend la première activation de l’objet. Un composant désactivé sur un objet actif reçoit `Awake`, tandis que `OnEnable` et `Start` attendent l’activation du composant. Une désactivation suivie d’une réactivation appelle `OnDisable` et `OnEnable`, sans jamais rappeler `Awake` ni `Start`.

Le constructeur, les initialiseurs de champs et `OnAfterDeserialize` sont les étapes les plus sensibles, car une exception à ce stade arrête tout le module (voir [Fonctionnement des scripts](architecture.md#when-your-script-throws)). Limitez ces étapes à des opérations simples et effectuez les traitements dans `Awake` ou `Start`.

Le script suivant inscrit chaque étape dans le journal du jeu afin de vérifier leur ordre d’exécution.

```csharp
using UnityEngine;
using WasmScripting;

public partial class LifecycleLogger : WasmBehaviour
{
    public string label = "A";
    private int frames;

    public LifecycleLogger()  { Debug.Log("[Life] constructor, label is still the default"); }
    void OnAfterDeserialize() { Debug.Log("[Life] OnAfterDeserialize, label = " + label); }
    void Awake()              { Debug.Log("[Life] Awake " + label); }
    void OnEnable()           { Debug.Log("[Life] OnEnable " + label); }
    void Start()              { Debug.Log("[Life] Start " + label); }

    void Update()
    {
        if (frames++ < 2) Debug.Log("[Life] Update " + label);
    }

    void OnDisable()          { Debug.Log("[Life] OnDisable " + label); }
    void OnDestroy()          { Debug.Log("[Life] OnDestroy " + label); }
}
```

## Événements par image [#every-frame]

Chaque script activé sur un objet actif reçoit les événements par image qu’il définit.

| Événement | Moment |
| --- | --- |
| `FixedUpdate` | Zéro ou plusieurs fois par image, à chaque pas de simulation physique. La durée du pas dépend du réglage de fréquence d’images du joueur ou de la fréquence de rafraîchissement du casque. Lisez donc `Time.fixedDeltaTime` au lieu de supposer une durée de 0,02 s. |
| `PostFixedUpdate` | Après chaque pas de simulation physique, une fois que le jeu et tous les autres scripts ont terminé leur `FixedUpdate`. |
| `Update` | Une fois par image. |
| `PostUpdate` | Après que le jeu et tous les autres scripts ont terminé `Update`. |
| `LateUpdate` | Une fois par image, après les animations. |
| `PostLateUpdate` | Après `LateUpdate`, une fois que le jeu a déterminé la pose de tous les joueurs pour cette image. Lisez à ce stade les positions finales des os et des points de vue. |
| `OnInputReady` | Une fois par image, lorsque le jeu a recueilli les commandes du joueur pour cette image. |

Les événements de jeu tels que `OnPlayerJoined`, `OnPropSpawned` ou la réception d’un message réseau surviennent entre ces événements, au moment où le jeu les déclenche. Les événements par image et la plupart des événements de jeu ne parviennent qu’aux scripts activés sur des objets actifs. En revanche, `OnWorldPermissionsChanged` parvient à tous les scripts d’un monde et les événements de déclenchement et de collision atteignent aussi les scripts désactivés, comme dans Unity. La page [Événements](events.md) recense chaque événement et son moment de déclenchement.

Pour un même événement, l’ordre d’exécution des scripts n’est pas garanti. L’attribut `[DefaultExecutionOrder]` compile, mais reste sans effet dans le CCK actuel (voir [Ordre d’exécution](events.md#execution-order)).

## Clients qui exécutent les scripts [#who-runs-your-code]

Chaque client de l’instance charge le monde ainsi que les props et avatars que les filtres du joueur ne bloquent pas. Les scripts de monde s’exécutent sur tous les clients. Les scripts d’avatar et de prop ne s’exécutent que lorsque le filtre de contenu Scripts du joueur les autorise. Ce filtre se règle dans Settings, sous l’onglet Content Filters, séparément pour les avatars et les props. Par défaut, il autorise les scripts de l’avatar et des props du joueur lui-même et de ses amis. Un joueur qui n’est pas ami avec celui qui porte l’avatar ou a fait apparaître le prop ne dispose donc d’aucune copie du script. Lorsqu’un joueur force l’affichage d’un avatar dans la modération personnelle, il en exécute les scripts quel que soit le réglage du filtre. Forcer l’affichage d’un prop ne produit pas cet effet. Les mondes ne sont jamais filtrés.

Aucune notification ne signale au créateur ou au joueur le retrait d’un script. Sur le client concerné, l’avatar ou le prop fonctionne sans ce script, ne reçoit aucun de ses messages réseau et n’en envoie aucun. Concevez donc le contenu pour qu’il reste présentable et utilisable sans le script. Lorsque l’option Enable Verbose Logging sous Content Filter (Experimental settings) est activée, le journal du joueur affiche des lignes telles que `Destroying WasmRuntimeBehaviour on <name>.` et `Destroying WasmVMAnchor on <name>.`

Les actions effectuées par la copie du script sur un client ne se répercutent sur les autres qu’en les transmettant par le [réseau](networking.md). `WasmUtils.GetOwnerContext()` permet à chaque copie de connaître son contexte de propriétaire.

| Contenu | `GetOwnerContext()` sur le client du propriétaire | Sur tous les autres clients |
| --- | --- | --- |
| Monde | `Any` | `Any` |
| Prop | `Self` sur le client du joueur qui l’a fait apparaître | `Other` |
| Avatar | `None` dans la version actuelle du jeu, y compris pour le joueur qui porte l’avatar | `None` |

Pour un prop, confiez les décisions à la copie du joueur qui l’a fait apparaître et transmettez-les aux autres. Pour un monde, tous les clients exécutent le même script. Il faut donc choisir le joueur qui fait autorité. Le choix habituel est celui dont l’identifiant réseau est le plus bas, car tous les clients le déterminent de la même manière (voir [Modèles d’autorité](networking.md#authority-patterns)). Dans la version actuelle du jeu, `Networking.GetInstanceOwner()` ne renvoie aucun joueur réel. Évitez de vous appuyer sur cette méthode.

Un joueur qui rejoint l’instance plus tard charge le contenu depuis le début. Sa copie repart de l’étape 1 avec les valeurs de l’Inspector, sans connaître l’état atteint par les autres clients. Prévoyez donc que les nouveaux arrivants demandent l’état actuel au joueur qui fait autorité. Dans un monde, `OnPlayerJoined` se déclenche également pour chaque joueur déjà présent dans l’instance, car le client charge le monde avant de se connecter à l’instance. Un prop ou un avatar se charge après l’arrivée de ces joueurs et ne reçoit donc pas `OnPlayerJoined` pour eux. Constituez sa liste initiale de joueurs à partir de `Player.GetAllPlayers()` dans `Start`. Dans les deux cas, ignorez les joueurs déjà présents dans la liste.

## Création de scripts en jeu [#scripts-created-while-running]

Un script de monde peut copier des objets avec `Instantiate`. Chaque script de la copie est créé avec les valeurs de l’Inspector enregistrées à la compilation, indépendamment des valeurs actuelles des champs de l’original, puis exécute `Awake`, `OnEnable` et `Start` comme tout autre script. L’original doit être un objet du contenu lui-même. Les ressources prefab du projet ne conviennent pas.

Dans la version actuelle du jeu, `gameObject.AddComponent<MyScript>()` lève une exception dans les scripts de monde et de prop lorsqu’il s’agit d’une classe de script personnalisée (cela fonctionne uniquement dans le mode de test du CCK dans l’éditeur). Ajoutez le script à l’objet dans Unity avec son composant désactivé, puis activez-le au moment voulu. `OnEnable` s’exécute alors, suivi de `Start` avant le prochain `Update`.

## Arrêt des scripts [#when-scripts-stop]

`SetActive(false)` sur un objet ou `enabled = false` sur un script appelle `OnDisable`. Le script ne reçoit plus d’événements par image jusqu’à sa réactivation. Dans les scripts de monde et de prop, `Destroy` sur un objet du contenu appelle `OnDisable` et `OnDestroy` sur ses scripts à la fin de l’image.

Le contenu entier est retiré dans les cas suivants.

| Contenu | Conditions de retrait |
| --- | --- |
| Prop | Le prop est supprimé par le joueur qui l’a fait apparaître, par un script qui appelle `Prop.Destroy()` ou par le jeu, ainsi que lorsque le joueur quitte l’instance. |
| Avatar | Le joueur qui porte l’avatar change d’avatar ou quitte l’instance. Sur le client d’un autre joueur, cela se produit aussi lorsque l’avatar reste masqué pendant 60 secondes (par défaut) en raison de la distance ou de la limite du nombre d’avatars affichés définie par ce joueur. Il se recharge depuis l’étape 1 lorsqu’il s’affiche de nouveau. |
| Monde | Le joueur quitte le monde, rejoint une autre instance ou recharge le monde. |

Unity détruit alors les objets du contenu et le jeu retire le module au cours de la même étape. Réservez à ce stade `OnDisable` et `OnDestroy` à la libération des ressources du module lui-même. Les messages encore dans la file d’attente d’envoi au moment du retrait du module sont perdus. Transmettez donc plus tôt toute information importante aux autres joueurs. Les valeurs des champs, y compris les champs `static`, disparaissent avec le module. Pour conserver des données jusqu’à la prochaine visite, un script de monde doit les enregistrer avec le [stockage de fichiers](file-storage.md).

Lors du déchargement d’un monde, le jeu rétablit aussi les paramètres globaux que les scripts du monde ont pu modifier, comme `Time.timeScale`, la gravité, les paramètres d’ombres, les valeurs globales des shaders et les données du NavMesh (voir [Limites](limits.md#guards)). Au prochain chargement du monde, le module repart de l’étape 1 avec les valeurs de l’Inspector, comme lors du premier chargement. Les choix effectués par le joueur dans la demande d’autorisation du monde restent mémorisés d’une visite à l’autre (voir [Autorisations des mondes](world-permissions.md)).

## Test du cycle de vie [#testing-the-lifecycle]

Utilisez Build & Test dans le panneau de contrôle du CCK pour compiler un monde ou un avatar et le charger dans ChilloutVR sur le client local, où les règles du jeu s’appliquent. Dans la version actuelle du jeu, Build & Test ne fait pas apparaître les props. Pour tester un script de prop, envoyez le prop puis faites-le apparaître en jeu. Le mode de test du CCK dans l’éditeur Unity permet également d’exécuter les scripts. Dans l’onglet Builder du panneau de contrôle du CCK, cliquez sur le petit bouton fléché à droite de la liste déroulante Selected Content, choisissez Test in PlayMode, puis Exit PlayMode dans le même menu pour arrêter le test. Les messages produits par `Debug.Log` apparaissent dans la fenêtre Console de Unity. Toutefois, dans l’éditeur, chaque script s’exécute en tant que propriétaire avec un accès complet. Une erreur d’accès ou une exception levée en jeu par un script d’avatar ne se manifeste donc pas dans l’éditeur.

Le contenu de Build & Test existe uniquement sur le client local. Un monde de test place le joueur seul dans une instance de test locale et les autres joueurs ne reçoivent jamais un avatar de test. Pour tout essai qui dépend du client sur lequel le code s’exécute, envoyez le contenu, puis rejoignez la même instance depuis un second client, par exemple avec un deuxième compte ou l’aide d’un ami. Un prop renvoie `Self` sur le client du joueur qui l’a fait apparaître et `Other` sur celui de l’autre joueur. Seul le second client permet d’observer ce que voit un nouvel arrivant. Avec le filtre Scripts par défaut, le client d’un ami exécute les scripts d’avatar et de prop du joueur, tandis que celui d’un inconnu ne les exécute pas. Testez les autres copies depuis le client d’un ami (ou d’un joueur dont le filtre Scripts est réglé sur Show), puis vérifiez ce que voient les autres joueurs depuis le client d’un joueur qui n’est pas ami avec le propriétaire du contenu ou dont le filtre Scripts est réglé sur Hide.

Récupérez le journal du jeu avant de le redémarrer, car chaque lancement remplace le journal. La page [Erreurs de compilation et débogage](errors-and-debugging.md) indique où il se trouve et quelles lignes rechercher.

## Ressources complémentaires [#related]

La page [Événements](events.md) recense tous les événements et leurs signatures, la page [Fonctionnement des scripts](architecture.md) décrit ce que les scripts partagent et le traitement des exceptions, la page [Sérialisation](serialization.md) précise quelles valeurs de l’Inspector sont transmises aux champs et la page [Échanges réseau](networking.md) explique comment maintenir les clients synchronisés.
