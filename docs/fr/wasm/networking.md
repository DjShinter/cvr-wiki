---
title: Réseau
description: Comment les scripts WASM de CVR envoient des messages sous forme d’octets aux autres joueurs, et comment le jeu les regroupe, limite leur débit et les écarte.
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "9178d37f6309"
---

Avec `Networking.SendMessage`, un script communique avec ses copies sur les autres clients. L’appel met un bloc de données en file d’attente pour tous les autres joueurs ou pour une liste d’identifiants réseau de joueurs. À chaque cycle réseau, CVR regroupe les envois de chaque VM dans des messages réseau de mod. Chaque VM dispose d’un débit soutenu de 8 Ko/s, d’une marge de 32 Ko en pointe et d’une file d’attente de 256 Ko. Un message peut contenir jusqu’à 8 113 octets.

L’API est disponible dans les deux éditeurs de liens. Les mondes, les props et les avatars peuvent donc l’appeler. Dans la version actuelle du jeu, les messages émis par la copie de l’avatar sur le client du joueur qui le porte ne parviennent jamais aux autres copies (voir [Regroupement et envoi des lots](#batching-and-flushing)).

## API du module invité

Côté invité, l’API est exposée par `WasmScripting.Networking` (`WasmScripting.Networking`).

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

Pour préparer les blocs de données, utilisez généralement [BufferWriter et BufferReader](api/buffer-reader-writer.md).

## Imports hôtes

Tous ces imports se trouvent dans le module `CVR` et sont fournis par `NetworkingBindings`. Aucun n’appelle `CheckAccess`.

| Import | Signature | Remarques |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `(msgPtr, msgLen, idsPtr, idsLen, sendType)` | `ids` est un tableau d’identifiants réseau de type `short`. Si sa longueur est nulle, le message est diffusé. |
| `Networking_fn_WillMessageBeDropped_1` | `(size) -> i32` | Voir [Limites en octets](#size-budget). |
| `Networking_fn_NetworkCloggedPercentage_1` | `() -> f32` | `bytesSent / 32768` |
| `Networking_fn_GetInstanceOwner_1` | `() -> i64` | Dans cette version, cette implémentation provisoire renvoie la référence brute `0`. Le module invité reçoit donc une enveloppe `Player` qui ne correspond à aucun joueur réel. Voir [Choisir qui fait autorité](#authority-patterns) pour une autre méthode. |
| `Networking_get_Ping_1` | `() -> i32` | Ping en ms sur la connexion au serveur de jeu. |
| `Networking_fn_GetServerStartTime_1` | `() -> i64` | Renvoie 0 dans cette version. |
| `Networking_fn_GetServerUptime_1` | `() -> i64` | Horodatage Unix actuel en ms moins l’heure de démarrage. Dans cette version, la valeur correspond donc à l’horodatage actuel. |

Le module invité traite lui-même l’indicateur `loopback`. L’hôte ne le reçoit jamais.

## Modes de livraison

Les modes sont définis dans l’énumération `SendType`.

```csharp
public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

L’hôte distingue deux modes de livraison. `Reliable` utilise la livraison fiable et les deux autres modes utilisent la livraison non fiable. Utilisez `Reliable` pour les événements ponctuels, par exemple la fin d’un tour ou un appui sur un bouton. Utilisez `Unreliable` pour les mises à jour fréquentes dont seule la dernière valeur compte. Si l’ordre de ces mises à jour compte, ajoutez votre propre numéro de séquence.

## Envoi

`WasmNetworkManager.SendMessage` écarte le message sans signaler d’erreur dans quatre cas. Le client ne peut pas envoyer de message à cet instant (`TempNetworkManager.CanSendMessage()` vaut false), le bloc de données dépasse 8 128 octets avec ses 15 octets d’en-têtes, la file d’attente de la VM dépasserait 262 144 octets ou aucun des identifiants fournis ne correspond à un joueur distant connu.

Votre propre identifiant client est retiré de la liste des destinataires. Si la liste dépasse 28 joueurs, le message est copié et mis en file d’attente pour chaque groupe de destinataires.

## Regroupement et envoi des lots

`FlushMessages` s’exécute pendant la phase `Initialization` de la boucle d’exécution de Unity et effectue les opérations suivantes pour chaque VM.

1. Décrémente le compteur d’octets envoyés à raison de 8 192 octets par seconde.
2. Attend le prochain envoi de lots, prévu `1 / MetaPort.SystemTickRate` secondes après le précédent.
3. Vide toute la file d’attente si le client ne peut pas envoyer.
4. Regroupe les messages consécutifs qui ont le même niveau de fiabilité et les mêmes destinataires dans un lot de 8 128 octets au maximum (11 octets d’en-tête par lot et 4 octets par message).
5. Reporte l’envoi du lot si le compteur dépasserait 32 768 octets comptabilisés et arrête le traitement pour ce cycle.

Chaque lot contient le `NetworkId` de sa VM. Sur les autres clients, seule la VM qui porte le même identifiant reçoit le lot. Cet identifiant est une empreinte du nom de l’objet racine du contenu (`ABI_RC.Systems.WasmScripting.WasmScriptingBridge` dans `Assembly-CSharp.dll`). Le nom de la racine d’un monde ou d’un prop est le même sur tous les clients, ce qui permet de retrouver ses copies.

Dans la version actuelle du jeu, l’identifiant de la copie locale d’un avatar diffère de celui de ses copies distantes. La racine d’un avatar est l’objet joueur dont il dépend. Sur les clients distants, cet objet porte l’identifiant utilisateur du joueur qui porte l’avatar. Sur le client de ce joueur, l’objet s’appelle `_PLAYERLOCAL`. Lorsque l’avatar se charge, le tag de l’objet est déjà passé de `Player` à `LocalPlayer`. La branche qui utilise l’identifiant utilisateur ne s’exécute donc jamais et la copie locale se retrouve avec un identifiant différent. Les autres clients ignorent les messages émis par cette copie, à moins qu’ils ne les remettent au script de leur propre avatar, s’il en possède un. Les messages destinés à la copie locale ne lui parviennent jamais. Deux copies distantes ont le même identifiant et peuvent communiquer entre elles. Si vous avez besoin d’une logique réseau pour un avatar, placez-la dans un prop qui lui est attaché, comme dans l’exemple [Afficher ou masquer les accessoires](/wasm/examples/avatar/accessory-toggle/).

## Réception

Sur le client qui reçoit le message, le jeu retrouve la VM à partir du `NetworkId`, retrouve le `Player` correspondant à l’expéditeur, puis appelle l’export du module invité `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` une fois par message. Cet export déclenche `Networking.OnReceiveMessage` dans le module invité.

```csharp
void Start()
{
    Networking.OnReceiveMessage += (sender, message) => {
        var reader = new BufferReader(message);
        reader.Read(out int score);
    };
}
```

Le client ignore les messages des joueurs qu’il ne connaît pas encore.

## Limites en octets

Voici les constantes de `WasmNetworkManager`.

| Constante | Valeur | Signification |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Débit soutenu par VM |
| `MaxBytesSendSpike` | 32768 | Plafond du compteur d’octets envoyés en pointe |
| `MaxBytesQueued` | 262144 | Capacité maximale de la file d’attente par VM |
| `MaxBatchBytes` | 8128 | Taille maximale d’un lot. Un bloc de données seul peut contenir jusqu’à 8 113 octets. |

`WillMessageBeDropped(size)` renvoie true si la file d’attente déborderait ou si `size + 15 > 8128`. Pour surveiller le compteur d’octets envoyés en pointe, consultez `NetworkCloggedPercentage()` et réduisez la fréquence des envois tant que sa valeur reste élevée. Elle peut dépasser 1.

En pratique, gardez les messages fréquents courts et envoyez-les en mode non fiable. Au-delà d’environ 8 Ko, découpez les données en fragments munis de marqueurs que le destinataire pourra réassembler. Sautez les mises à jour facultatives lorsque `NetworkCloggedPercentage()` augmente.

## Destinataires

Utilisez l’identifiant réseau de type `short` renvoyé par `Player.GetNetworkId()` pour désigner un joueur. Vous pouvez obtenir la liste des joueurs avec `Player.GetAllPlayers()` ou `Player.GetRemotePlayers()`. Si la liste d’identifiants est vide ou nulle, le message est diffusé à tous les autres joueurs de l’instance. Pour que l’expéditeur reçoive aussi son propre message, passez `loopback: true`.

## Choisir qui fait autorité

La méthode la plus simple consiste à confier l’écriture de l’état partagé à un seul joueur. Les autres joueurs le consultent en lecture seule. Dans un monde, on pourrait choisir le propriétaire de l’instance, mais `Networking.GetInstanceOwner()` reste à implémenter dans la version actuelle du jeu. La fonction hôte de `WasmScripting.NetworkingBindings` (`Assembly-CSharp.dll`) renvoie la référence brute `0`. Le module invité reçoit donc une enveloppe `Player` qui ne correspond à aucun joueur réel, et `GetInstanceOwner() == LocalPlayer.PlayerObject` n’est jamais vrai, quel que soit le client. `OnInstanceOwnerChange` se déclenche uniquement quand le propriétaire change. Avant ce premier changement, le script n’a aucun moyen de savoir qui possède l’instance.

Faites en sorte que chaque client choisisse lui-même le même joueur pour faire autorité. `Player.GetAllPlayers()` renvoie les joueurs distants et le joueur local. Le serveur attribue les identifiants réseau, qui sont donc identiques sur tous les clients. Choisissez le joueur dont l’identifiant réseau est le plus bas pour que tous les clients arrivent au même résultat sans échanger de messages.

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

Vérifiez `IsAuthority()` avant chaque écriture locale. À la réception, n’acceptez l’état que si `sender == GetAuthority()`. Dans `OnPlayerJoined`, le joueur qui fait autorité envoie l’état courant au nouvel arrivant. Dans `OnPlayerLeft`, `GetAllPlayers()` peut encore renvoyer le joueur qui vient de partir. Passez-le dans `ignore`. Si ce joueur faisait autorité, celui qui a l’identifiant suivant prend aussitôt le relais et rediffuse l’état dont il dispose. Tous les clients conservent ainsi le même état. `GetAllPlayers()` peut renvoyer les joueurs dans un ordre différent d’un client à l’autre. Pour attribuer les équipes ou l’ordre des tours, triez ou comparez les identifiants réseau. Les exemples [Compteur synchronisé sur le réseau](examples/06-networked-counter.md), [Jeu au tour par tour](examples/world/turn-based.md) et [Jeu de rôle en réseau](examples/world/networked-rpg.md) montrent la méthode complète.

Pour un prop, le joueur qui l’a fait apparaître en est le propriétaire. Vérifiez-le avec `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` et, à la réception, comparez l’expéditeur au résultat de `Prop.GetCurrentProp().GetSpawner()`.

Une deuxième méthode consiste à laisser chaque joueur écrire uniquement son propre état. Elle est peu coûteuse, mais les mises à jour peuvent se croiser. Ajoutez un horodatage ou un numéro de séquence. Une troisième méthode consiste à envoyer des actions ponctuelles en mode fiable et à laisser chaque client les appliquer lui-même.

Les scripts d’un prop ou d’un avatar s’exécutent sur tous les clients qui ont chargé le contenu. Dans un prop, vérifiez `WasmUtils.GetOwnerContext()` si seul le joueur qui l’a fait apparaître doit envoyer des messages. Dans un avatar, cet appel renvoie `None` dans la version actuelle du jeu. Comparez alors le résultat de `Avatar.GetCurrentAvatar().GetWearer()` à `LocalPlayer.PlayerObject`.

## Props

Dans la version actuelle du jeu, le réseau fonctionne de la même façon pour les props et pour les mondes. Leurs VM exécutent le même code de `WasmScripting.WasmNetworkManager` et utilisent les mêmes constantes. Comme aucun des imports n’effectue de contrôle d’accès, toutes les copies peuvent envoyer des messages, autant celle du joueur qui a fait apparaître le prop que celles des autres joueurs.

| Question | Réponse dans la version actuelle du jeu |
| --- | --- |
| Limites | Par VM, donc par instance de prop chargée : 8 192 octets par seconde en continu, 32 768 octets en pointe, 262 144 octets en file d’attente et 8 113 octets par message. |
| Qui reçoit les messages | Les copies de la même instance du prop sur les autres clients (le lot contient le `NetworkId` de la VM, une empreinte du nom de la racine de contenu). |
| Joueurs qui rejoignent l’instance plus tard | L’hôte ne conserve aucun historique. Une copie qui se charge plus tard reçoit uniquement les messages envoyés après son chargement. Dans `Start`, demandez l’état au joueur qui a fait apparaître le prop. |
| Déplacement du prop | Le jeu synchronise les props par un système distinct, qui ne passe pas par `WasmNetworkManager` et n’utilise pas ce budget. Il reste à confirmer si ce système prend en compte les déplacements de la racine effectués uniquement par un script. Des créateurs indiquent que la synchronisation fonctionne si le prop exécute aussi un `CVRParameterStream` sur le client du joueur qui l’a fait apparaître. Faites un essai avant de vous y fier. |
| Messages écartés sans erreur | `SendMessage` se termine sans erreur si le client ne peut pas envoyer, si le message dépasse 8 113 octets, si la file d’attente dépasserait 262 144 octets ou si les identifiants fournis désignent uniquement votre propre client ou des joueurs inconnus. La file d’attente est vidée à la déconnexion. |

Puisque toutes les copies peuvent émettre, vérifiez `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` avant d’envoyer un message qui fait autorité. À la réception, comparez l’expéditeur au résultat de `Prop.GetCurrentProp().GetSpawner()`. L’exemple [Prop pour lancer un dé](examples/prop/dice-roller.md) fait les deux vérifications.

## Source

| Source | Contenu |
| --- | --- |
| `NetworkingBindings` | Imports hôtes |
| `WasmNetworkManager` | File d’attente, regroupement par lots, limites et traitement à la réception |
| `SendType` | Modes de livraison |
| `WasmScripting.Networking` | API du module invité |

## Voir aussi

La page [BufferWriter et BufferReader](api/buffer-reader-writer.md) explique comment préparer les blocs de données. La page [Événements](events.md) décrit `OnPlayerJoined` et `OnPlayerLeft`, qui servent au transfert d’autorité. La page [Limites](limits.md) rassemble tous les quotas.
