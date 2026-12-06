---
title: Échanges réseau
description: Envoi de messages sous forme d’octets aux autres joueurs par les scripts WASM de CVR, regroupement par lots, limites de débit et conditions de rejet.
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "9178d37f6309"
---

`Networking.SendMessage` permet à un script de communiquer avec ses copies sur les autres clients. L’appel met un bloc de données en file d’attente pour tous les autres joueurs ou pour les seuls joueurs dont l’identifiant réseau figure dans la liste fournie. À chaque cycle réseau, CVR regroupe les envois en attente de chaque VM dans des messages réseau de mod. Le débit soutenu est de 8 Ko/s par VM, avec un budget d’envoi en pointe de 32 Ko et une file d’attente de 256 Ko. Un message peut contenir jusqu’à 8 113 octets.

L’API figure dans les deux éditeurs de liens, ce qui la rend accessible aux scripts de monde, de prop et d’avatar. Dans la version actuelle du jeu, les messages que le script d’un avatar envoie depuis le client du joueur qui le porte ne parviennent toutefois jamais aux autres copies de l’avatar (voir [Regroupement et envoi des lots](#batching-and-flushing)).

## API du module invité [#guest-api]

Le type `WasmScripting.Networking` expose les opérations réseau du module invité.

```csharp
public delegate void OnReceiveMessageEvent(Player sender, Span<byte> message);
public static OnReceiveMessageEvent OnReceiveMessage;

public static void SendMessage(BufferWriter writer, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);
public static void SendMessage(Span<byte> message, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);

public static bool WillMessageBeDropped(int messageSize);
public static float NetworkCloggedPercentage();
public static Player GetInstanceOwner();
public static int Ping { get; }
public static long GetServerStartTime();
public static long GetServerUptime();
```

Les blocs de données échangés par `WasmScripting.Networking` se préparent et se relisent généralement à l’aide de [BufferReader et BufferWriter](api/buffer-reader-writer.md).

## Imports hôtes [#host-imports]

Dans le module `CVR`, `NetworkingBindings` fournit tous les imports de ce tableau, dont aucun n’appelle `CheckAccess`.

| Import | Signature | Remarques |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `(msgPtr, msgLen, idsPtr, idsLen, sendType)` | `ids` est un tableau d’identifiants réseau de type `short`. Si sa longueur est nulle, le message est diffusé. |
| `Networking_fn_WillMessageBeDropped_1` | `(size) -> i32` | Voir [Limites en octets](#size-budget). |
| `Networking_fn_NetworkCloggedPercentage_1` | `() -> f32` | `bytesSent / 32768` |
| `Networking_fn_GetInstanceOwner_1` | `() -> i64` | Dans cette version, cette implémentation provisoire renvoie la référence brute `0`. Le module invité reçoit donc une enveloppe `Player` qui ne correspond à aucun joueur réel. Voir [Choisir qui fait autorité](#authority-patterns) pour une autre méthode. |
| `Networking_get_Ping_1` | `() -> i32` | Ping en ms sur la connexion au serveur de jeu. |
| `Networking_fn_GetServerStartTime_1` | `() -> i64` | Renvoie 0 dans cette version. |
| `Networking_fn_GetServerUptime_1` | `() -> i64` | Horodatage Unix actuel en ms moins l’heure de démarrage. Dans cette version, la valeur correspond donc à l’horodatage actuel. |

L’indicateur `loopback` est traité entièrement dans le module invité et ne parvient jamais à l’hôte.

## Modes de livraison [#delivery-modes]

L’énumération `SendType` définit les modes de livraison.

```csharp
public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

L’hôte ramène ces trois modes à deux. Il assure une livraison fiable avec `Reliable` et une livraison non fiable dans les deux autres cas. Choisissez `Reliable` pour les événements ponctuels, comme la fin d’un tour ou l’appui sur un bouton, et `Unreliable` pour les mises à jour fréquentes dont seule la dernière valeur compte. Si l’ordre de ces mises à jour a de l’importance, numérotez-les dans le script.

## Envoi [#sending]

`WasmNetworkManager.SendMessage` écarte le message sans signaler d’erreur si le client ne peut pas émettre à ce moment-là (`TempNetworkManager.CanSendMessage()` renvoie faux), si le bloc de données et ses 15 octets d’en-tête dépassent ensemble 8 128 octets, ou si l’ajout du message ferait dépasser 262 144 octets à la file d’attente de la VM. Il écarte également le message lorsqu’une liste de destinataires est fournie et qu’aucun de ses identifiants ne correspond à un joueur distant connu du client.

Le client expéditeur retire son propre identifiant de la liste des destinataires. Au-delà de 28 joueurs, il répartit les destinataires en plusieurs groupes et met une copie du message en file d’attente pour chacun.

## Regroupement et envoi des lots [#batching-and-flushing]

`FlushMessages` traite la file d’attente de chaque VM pendant la phase `Initialization` de la boucle d’exécution de Unity, dans l’ordre suivant.

1. Le compteur d’octets envoyés diminue à raison de 8 192 octets par seconde.
2. Le traitement attend le prochain envoi, prévu `1 / MetaPort.SystemTickRate` secondes après le précédent.
3. Si le client ne peut pas émettre, tous les messages en attente sont supprimés.
4. Les messages qui se suivent dans la file et qui partagent le même niveau de fiabilité et les mêmes destinataires forment un lot de 8 128 octets au plus, dont 11 octets d’en-tête pour le lot et 4 par message.
5. Si l’envoi du lot porte le compteur au-delà de 32 768 octets, le lot reste en attente et le traitement s’arrête pour ce cycle.

Chaque lot contient le `NetworkId` de la VM qui l’a émis, si bien que, sur les autres clients, seule une VM de même identifiant peut le recevoir. Cet identifiant correspond à l’empreinte du nom de l’objet racine du contenu (`ABI_RC.Systems.WasmScripting.WasmScriptingBridge` dans `Assembly-CSharp.dll`). Les copies d’un monde ou d’un prop ont donc le même identifiant, puisque leur racine porte le même nom sur tous les clients.

Dans la version actuelle du jeu, la copie locale d’un avatar n’a pas le même identifiant que ses copies distantes. L’avatar a pour racine l’objet joueur auquel il est rattaché. Sur les clients distants, cet objet a pour nom l’identifiant utilisateur du joueur qui porte l’avatar. Sur le client de ce joueur, il s’appelle `_PLAYERLOCAL` et, au chargement de l’avatar, son tag est déjà passé de `Player` à `LocalPlayer`. Le code qui utilise l’identifiant utilisateur ne s’exécute donc pas pour la copie locale. Les autres clients ignorent les messages qu’elle envoie ou les transmettent au script de leur propre avatar si celui-ci en possède un. Dans l’autre sens, les messages destinés à la copie locale n’arrivent jamais. Les copies de l’avatar sur les clients de deux autres joueurs ont, elles, le même identifiant et peuvent communiquer entre elles. Pour les échanges réseau d’un avatar, placez le script qui les gère dans un prop attaché à l’avatar, comme dans l’exemple [Bascule des accessoires de l’avatar](/wasm/examples/avatar/accessory-toggle/).

## Réception [#receiving]

Sur le client destinataire, le jeu repère la VM d’après le `NetworkId` et identifie le `Player` qui a envoyé le message. Pour chaque message reçu, il appelle ensuite l’export `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)`, qui déclenche `Networking.OnReceiveMessage` dans le module invité.

```csharp
void Start()
{
    Networking.OnReceiveMessage += (sender, message) => {
        var reader = new BufferReader(message);
        reader.Read(out int score);
    };
}
```

Un message est ignoré tant que son expéditeur est inconnu du client destinataire.

## Limites en octets [#size-budget]

`WasmNetworkManager` fixe les limites suivantes.

| Constante | Valeur | Signification |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Débit soutenu par VM |
| `MaxBytesSendSpike` | 32768 | Plafond du compteur d’octets envoyés en pointe |
| `MaxBytesQueued` | 262144 | Capacité maximale de la file d’attente par VM |
| `MaxBatchBytes` | 8128 | Taille maximale d’un lot. Un bloc de données seul peut contenir jusqu’à 8 113 octets. |

`WillMessageBeDropped(size)` renvoie vrai si l’ajout du message ferait déborder la file d’attente ou si `size + 15 > 8128`. Ce contrôle ignore le compteur qui sert à limiter les envois en pointe. Pour suivre ce compteur, consultez `NetworkCloggedPercentage()` et réduisez la fréquence des envois tant que la valeur renvoyée reste élevée. Cette valeur peut dépasser 1.

Pour les envois fréquents, limitez la taille des messages et choisissez la livraison non fiable. Au-delà d’environ 8 Ko, découpez les données en fragments et ajoutez des marqueurs pour que le destinataire puisse les réassembler. Tant que `NetworkCloggedPercentage()` augmente, suspendez les mises à jour non essentielles.

## Destinataires [#addressing]

Les destinataires sont désignés par leur identifiant réseau, la valeur de type `short` que renvoie `Player.GetNetworkId()`. Les méthodes `Player.GetAllPlayers()` et `Player.GetRemotePlayers()` permettent d’énumérer les joueurs. Une liste d’identifiants vide ou nulle diffuse le message à tous les autres joueurs de l’instance. Pour que le client expéditeur reçoive lui aussi le message, passez `loopback: true`.

## Choix du joueur qui fait autorité [#authority-patterns]

La méthode la plus simple consiste à confier l’écriture de l’état partagé à un seul joueur, les autres se contentant de le lire. Le propriétaire de l’instance serait le choix naturel dans un monde, mais `Networking.GetInstanceOwner()` reste une implémentation provisoire dans la version actuelle du jeu. La fonction hôte de `WasmScripting.NetworkingBindings` (`Assembly-CSharp.dll`) renvoie la référence brute `0`, de sorte que le module invité reçoit une enveloppe `Player` qui ne représente aucun joueur réel. La comparaison `GetInstanceOwner() == LocalPlayer.PlayerObject` n’est donc vraie sur aucun client. Comme `OnInstanceOwnerChange` ne se déclenche que lorsque le propriétaire change, l’événement ne permet pas de connaître le propriétaire initial.

Chaque client peut déterminer de son côté quel joueur fait autorité. `Player.GetAllPlayers()` renvoie les joueurs distants ainsi que le joueur local, et comme le serveur attribue les identifiants réseau, un joueur a le même identifiant sur tous les clients. Choisissez le joueur dont l’identifiant réseau est le plus petit afin que tous les clients désignent le même joueur sans échanger de messages.

```csharp
static Player GetAuthority(Player ignore = null)
{
    Player best = null;
    foreach (Player p in Player.GetAllPlayers())
    {
        if (p == null || p == ignore) continue;
        if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
    }
    return best;
}

static bool IsAuthority(Player ignore = null)
{
    Player authority = GetAuthority(ignore);
    Player me = LocalPlayer.PlayerObject;
    return authority != null && me != null && authority == me;
}

public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
public void OnPlayerLeft(Player player) { if (IsAuthority(player)) Broadcast(); }
```

Autorisez l’écriture locale uniquement si `IsAuthority()` renvoie vrai et, à la réception, acceptez l’état uniquement si `sender == GetAuthority()`. Dans `OnPlayerJoined`, le client du joueur qui fait autorité transmet l’état courant au nouvel arrivant. Dans `OnPlayerLeft`, comme `GetAllPlayers()` peut encore inclure le joueur qui vient de partir, passez ce joueur dans `ignore`. S’il faisait autorité, le joueur dont l’identifiant est le plus petit parmi ceux qui restent prend aussitôt le relais et rediffuse le dernier état dont il dispose, ce qui maintient les clients synchronisés. Comme `GetAllPlayers()` renvoie les joueurs dans un ordre qui varie d’un client à l’autre, ne vous fiez jamais à leur position dans la liste pour attribuer des rôles, par exemple pour composer les équipes ou fixer l’ordre des tours. Triez ou comparez les joueurs par identifiant réseau. Les exemples [Compteur synchronisé sur le réseau](examples/06-networked-counter.md), [Jeu au tour par tour](examples/world/turn-based.md) et [Jeu de rôle en réseau](examples/world/networked-rpg.md) illustrent la méthode de bout en bout.

Dans le cas d’un prop, le rôle revient au joueur qui l’a fait apparaître, puisqu’il en est le propriétaire. Avant l’envoi, vérifiez la condition `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` et, à la réception, comparez l’expéditeur au joueur renvoyé par `Prop.GetCurrentProp().GetSpawner()`.

Une deuxième méthode consiste à limiter chaque joueur à l’écriture de son propre état. Elle coûte peu, mais comme les mises à jour peuvent se croiser, ajoutez un horodatage ou un numéro de séquence. Une troisième méthode consiste à utiliser la livraison fiable pour transmettre des actions ponctuelles que chaque client applique de son côté.

Quelle que soit la méthode retenue, les scripts d’un prop ou d’un avatar s’exécutent sur tous les clients qui ont chargé le contenu. Pour réserver l’envoi de messages au joueur qui a fait apparaître le prop, vérifiez `WasmUtils.GetOwnerContext()`. Comme cet appel renvoie `None` dans un script d’avatar dans la version actuelle du jeu, comparez le résultat de `Avatar.GetCurrentAvatar().GetWearer()` à `LocalPlayer.PlayerObject`.

## Props [#props]

Dans la version actuelle du jeu, le réseau repose sur le même mécanisme pour les props et les mondes. Leurs VM utilisent le même code, celui de `WasmScripting.WasmNetworkManager`, avec les mêmes constantes. En l’absence de contrôle d’accès dans les imports, chaque copie du prop peut émettre, qu’elle s’exécute sur le client du joueur qui l’a fait apparaître ou sur celui d’un autre joueur.

| Question | Réponse dans la version actuelle du jeu |
| --- | --- |
| Limites | Par VM, donc par instance de prop chargée : 8 192 octets par seconde en continu, 32 768 octets en pointe, 262 144 octets en file d’attente et 8 113 octets par message. |
| Qui reçoit les messages | Les copies de la même instance du prop sur les autres clients (le lot contient le `NetworkId` de la VM, une empreinte du nom de la racine de contenu). |
| Joueurs qui rejoignent l’instance plus tard | L’hôte ne conserve aucun historique. Une copie qui se charge plus tard reçoit uniquement les messages envoyés après son chargement. Dans `Start`, demandez l’état au joueur qui a fait apparaître le prop. |
| Déplacement du prop | Le jeu synchronise les props par un système distinct, qui ne passe pas par `WasmNetworkManager` et n’utilise pas ce budget. Il reste à confirmer si ce système prend en compte les déplacements de la racine effectués uniquement par un script. Des créateurs indiquent que la synchronisation fonctionne si le prop exécute aussi un `CVRParameterStream` sur le client du joueur qui l’a fait apparaître. Faites un essai avant de vous y fier. |
| Messages écartés sans erreur | `SendMessage` se termine sans erreur si le client ne peut pas envoyer, si le message dépasse 8 113 octets, si la file d’attente dépasserait 262 144 octets ou si les identifiants fournis désignent uniquement votre propre client ou des joueurs inconnus. La file d’attente est vidée à la déconnexion. |

Puisque toutes les copies peuvent émettre, réservez l’envoi de messages qui font autorité au client pour lequel `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. À la réception, comparez l’expéditeur au joueur renvoyé par `Prop.GetCurrentProp().GetSpawner()`. L’exemple [Lancer de dé avec un prop](examples/prop/dice-roller.md) illustre ces deux vérifications.

## Source [#source]

| Source | Contenu |
| --- | --- |
| `NetworkingBindings` | Imports hôtes |
| `WasmNetworkManager` | File d’attente, regroupement par lots, limites et traitement à la réception |
| `SendType` | Modes de livraison |
| `WasmScripting.Networking` | API du module invité |

## Pages connexes [#related]

La page [BufferReader et BufferWriter](api/buffer-reader-writer.md) explique comment préparer les blocs de données, tandis que la page [Événements](events.md) recense les événements qui servent au transfert d’autorité, dont `OnPlayerJoined` et `OnPlayerLeft`. La page [Limites](limits.md) réunit l’ensemble des quotas.
