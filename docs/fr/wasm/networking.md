---
title: Échanges réseau
description: "Messages d’octets entre copies d’un script WASM de ChilloutVR sur divers clients : livraison fiable ou non, limites, autorité et arrivants tardifs."
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "253f04f45663"
---

Chaque joueur d’une instance exécute sa propre copie du script et les modifications apportées par celle-ci restent locales. `Networking.SendMessage` envoie des octets aux copies du même script sur les clients des autres joueurs, et `Networking.OnReceiveMessage` transmet à la copie locale ce que les autres envoient. Le choix des données à transmettre, du propriétaire de chaque élément de l’état partagé et de la manière de mettre à jour les nouveaux arrivants relève du créateur du script. Le fonctionnement est le même dans les mondes, les props et les avatars, sans autorisation particulière, avec une particularité pour les avatars décrite dans la rubrique [Scripts d’avatar](#avatar-scripts).

## API [#the-api]

Dans le jeu, les membres de `CVR.Networking` sont statiques, et `SendType` appartient aussi à l’espace de noms `CVR`. La copie de l’API du CCK avec laquelle Unity compile les scripts place ces deux types dans `WasmScripting`. Ajoutez donc `using CVR;` et `using WasmScripting;` en tête des scripts qui utilisent le réseau et n’utilisez jamais de noms qualifiés par l’un ou l’autre espace de noms.

```csharp
public delegate void OnReceiveMessageEvent(Player sender, Span<byte> message);
public static OnReceiveMessageEvent OnReceiveMessage;

public static void SendMessage(BufferWriter writer, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);
public static void SendMessage(Span<byte> message, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);

public static bool WillMessageBeDropped(int messageSize);
public static float NetworkCloggedPercentage();
public static int Ping { get; }
public static long GetServerStartTime();
public static long GetServerUptime();
public static Player GetInstanceOwner();

public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

| Membre | Fonctionnement |
| --- | --- |
| `SendMessage` | Met les octets en file d’attente pour les autres copies. La surcharge qui prend un `BufferWriter` envoie les octets déjà écrits. La méthode ne renvoie rien et ne lève jamais d’exception lorsqu’un message est écarté. |
| `OnReceiveMessage` | Déclenché une fois par message reçu, avec le joueur expéditeur. |
| `WillMessageBeDropped(size)` | Renvoie `true` si un message de `size` octets est trop volumineux ou ferait déborder la file d’attente à cet instant. |
| `NetworkCloggedPercentage()` | Fraction du budget d’envoi en pointe utilisée, de 0 à 1. |
| `Ping` | Ping du client vers le serveur de jeu en millisecondes. |
| `GetServerStartTime()` | Renvoie 0 dans la version actuelle du jeu. |
| `GetServerUptime()` | Renvoie l’horodatage Unix actuel en millisecondes d’après l’horloge de chaque joueur dans la version actuelle du jeu. Les clients ne disposent donc pas d’une horloge commune. |
| `GetInstanceOwner()` | Implémentation provisoire dans la version actuelle du jeu. Renvoie un objet qui ne correspond à aucun joueur réel. Voir [Choix du joueur qui fait autorité](#authority-patterns). |

Utilisez [BufferWriter et BufferReader](api/buffer-reader-writer.md) pour préparer et lire les blocs de données. `BufferWriter.Position` indique le nombre d’octets écrits, tandis que `Length` indique la taille du tampon sous-jacent, généralement supérieure. Mesurez donc la taille d’un message avec `Position`.

## Envoi et réception [#sending-and-receiving]

Abonnez-vous à l’événement dans `Start`, désabonnez-vous dans `OnDestroy` et commencez chaque message par un octet marqueur identifiant son type afin que le destinataire sache comment lire la suite.

```csharp
const byte MsgScore = 1;

void Start()  { Networking.OnReceiveMessage += OnMessage; }
void OnDestroy() { Networking.OnReceiveMessage -= OnMessage; }

void SendScore(int score)
{
    using var w = new BufferWriter(8);
    w.Write(MsgScore);
    w.Write(score);
    Networking.SendMessage(w, null, SendType.Reliable);
}

void OnMessage(Player sender, Span<byte> message)
{
    var r = new BufferReader(message);
    if (r.Remaining < 5) return;
    r.Read(out byte tag);
    if (tag != MsgScore) return;
    r.Read(out int score);
    Debug.Log("[Score] " + sender.GetUsername() + " sent " + score);
}
```

`OnReceiveMessage` constitue un canal unique pour l’ensemble du contenu. Chaque comportement d’un monde abonné à l’événement reçoit tous les messages qui arrivent dans ce monde, d’où l’intérêt de l’octet marqueur. Un prop ou un avatar dispose de son propre canal, distinct de celui du monde.

Le span `message` reste valide uniquement pendant l’exécution du gestionnaire, car la mémoire sous-jacente est libérée à son retour. Lisez immédiatement les données nécessaires ou conservez-en une copie avec `message.ToArray()`. Si le gestionnaire lève une exception, le jeu l’intercepte, la consigne dans le journal et n’appelle pas les autres gestionnaires de ce message. Un message provenant d’un joueur encore inconnu du client destinataire est écarté avant d’atteindre le script.

## Destinataires d’un message [#who-receives-a-message]

Un message parvient au même contenu sur les autres clients de l’instance, au script du monde dans le cas d’un monde et aux copies du prop apparu dans le cas d’un prop. Deux exemplaires du même prop apparus séparément ne reçoivent pas les messages l’un de l’autre.

| `playerIds` | Destinataires |
| --- | --- |
| `null` ou un tableau vide | Tous les autres joueurs de l’instance dont le client a chargé le contenu et exécute son script. |
| Identifiants réseau renvoyés par `Player.GetNetworkId()` | Uniquement les joueurs désignés. L’identifiant du joueur local et ceux des joueurs absents de l’instance sont d’abord retirés. S’il ne reste aucun destinataire, le message est écarté. Au-delà de 28 identifiants, le message est envoyé en plusieurs exemplaires qui comptent chacun dans le budget réseau. |

Si le filtre de contenu Scripts d’un client a retiré le script d’un avatar ou d’un prop, ce client n’a aucune copie à laquelle transmettre le message (voir [Clients qui exécutent le code](runtime-lifecycle.md#who-runs-your-code)). Concevez le prop ou l’avatar de manière à ce que son apparence et son fonctionnement restent acceptables en l’absence du script.

La copie locale ne reçoit le message que si l’appel spécifie `loopback: true`. Cette option appelle immédiatement le gestionnaire au sein de `SendMessage`, avec `LocalPlayer.PlayerObject` comme expéditeur, même si le message est écarté pour tous les autres joueurs.

## Livraison fiable et non fiable [#reliable-or-unreliable]

| `SendType` | Livraison dans la version actuelle du jeu |
| --- | --- |
| `Reliable` | Livraison fiable du jeu. Utilisez-la pour les événements et les données d’état qui doivent parvenir à destination, comme l’appui sur un bouton, le résultat d’une manche ou l’état destiné à un nouvel arrivant. |
| `Unreliable` | Livraison non fiable, avec risque de perte du message. Utilisez-la pour les mises à jour fréquentes qui remplacent la précédente, comme une position envoyée plusieurs fois par seconde. |
| `UnreliableSequenced` | Envoi identique à `Unreliable`, sans traitement de l’ordre des messages. |

Si l’ordre des données envoyées en livraison non fiable importe, ajoutez un compteur à chaque message et ignorez ceux qui sont antérieurs au dernier message traité.

## Limites de taille et de débit [#size-and-rate-limits]

Chaque copie chargée d’un contenu dispose de son propre budget, qu’il s’agisse du monde, d’un prop apparu ou d’un avatar.

| Limite | Valeur | En cas de dépassement |
| --- | --- | --- |
| Taille du message | Bloc de données de 8113 octets | Le message est écarté à l’appel de `SendMessage`, sans erreur ni message dans le journal. |
| Débit soutenu | 8 Ko par seconde | Les messages restent en attente tant que le budget disponible est insuffisant. |
| Envoi en pointe | 32 Ko | De même, l’envoi est suspendu jusqu’à la reconstitution du budget. |
| File d’attente | 256 Ko | Les nouveaux messages sont écartés sans notification à l’appel de `SendMessage`. |

Les messages en attente conservent leur ordre. Une accumulation de mises à jour fréquentes retarde donc aussi les événements en livraison fiable placés après elles. `WillMessageBeDropped(size)` permet d’anticiper les rejets de la première et de la dernière ligne du tableau, sans tenir compte du budget d’envoi en pointe. Pour suivre ce dernier, consultez `NetworkCloggedPercentage()` et suspendez les mises à jour non essentielles tant que la valeur reste élevée. La file d’attente est aussi vidée à la déconnexion et au déchargement du contenu.

Limitez la taille des messages fréquents et utilisez la livraison non fiable, envoyez l’état lorsqu’il change plutôt qu’à chaque image et découpez les données de plus de 8 Ko environ en fragments numérotés que le destinataire réassemble.

## Regroupement et envoi des lots [#batching-and-flushing]

`SendMessage` se contente de placer le message en file d’attente. À chaque cycle réseau (40 fois par seconde, sauf si l’instance fonctionne à une autre fréquence), le jeu envoie les messages en attente. Il réunit les messages consécutifs qui utilisent le même mode de livraison et les mêmes destinataires en lots de 8 Ko environ au maximum. Chaque message ajoute 4 octets et chaque lot 11 octets d’en-tête, qui comptent dans le budget.

Chaque lot est adressé au même contenu sur les autres clients, identifié par le nom de son objet racine. Les mondes et les props ont la même racine sur tous les clients, ce qui permet à leurs copies de communiquer.

### Scripts d’avatar [#avatar-scripts]

Dans la version actuelle du jeu, les copies d’un avatar ne parviennent pas à communiquer ainsi. L’avatar est rattaché à l’objet joueur de la personne qui le porte. Les autres clients nomment cet objet d’après l’identifiant utilisateur de cette personne, alors que son propre client le nomme `_PLAYERLOCAL`. La copie locale a donc une adresse différente de toutes les autres. Les messages envoyés par l’avatar local ne parviennent jamais aux autres copies, et les messages destinés à la copie locale n’arrivent jamais. Les copies sur les clients de deux observateurs partagent en revanche une adresse et peuvent communiquer.

Puisque chaque client donne le même nom à son propre objet joueur, les messages envoyés par la copie locale arrivent tout de même quelque part. Sur chacun des autres clients, ils sont transmis à l’avatar que porte le joueur de ce client si cet avatar contient des scripts, même s’il s’agit d’un autre avatar. Un script d’avatar abonné à `OnReceiveMessage` peut donc recevoir des messages d’avatars d’autres personnes. Commencez chaque message d’avatar par un octet marqueur propre à cet avatar, vérifiez la longueur et ignorez tout message inconnu. Pour intégrer une logique réseau à un avatar, placez-la dans un prop que l’avatar fait apparaître, comme dans l’exemple [Bascule des accessoires de l’avatar](/wasm/examples/avatar/accessory-toggle/).

## Choix du joueur qui fait autorité [#authority-patterns]

Le moyen le plus simple de gérer un état partagé consiste à confier son écriture à un seul joueur, les autres se contentant de le lire. Dans un monde, le propriétaire de l’instance serait le choix naturel, mais `Networking.GetInstanceOwner()` renvoie un objet qui ne correspond à aucun joueur réel dans la version actuelle du jeu. La comparaison `GetInstanceOwner() == LocalPlayer.PlayerObject` est donc fausse sur tous les clients. L’événement `OnInstanceOwnerChange` ne permet pas de résoudre ce problème, car il ne se déclenche qu’au changement de propriétaire et le script ne dispose d’aucun moyen de connaître celui-ci auparavant.

Une solution consiste à faire choisir le même joueur par chaque client. `Player.GetAllPlayers()` énumère tous les joueurs distants ainsi que le joueur local. Le serveur attribue les identifiants réseau, qui sont donc identiques sur tous les clients. Choisissez le joueur dont l’identifiant réseau est le plus petit afin que tous les clients désignent le même joueur sans échanger de messages.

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

public void OnPlayerJoined(Player player) { if (IsAuthority()) SendState(new short[] { player.GetNetworkId() }); }
public void OnPlayerLeft(Player player) { if (IsAuthority(player)) SendState(null); }
```

Conditionnez chaque écriture au résultat de `IsAuthority()` et, à la réception, acceptez uniquement un état provenant de l’expéditeur qui vérifie `sender == GetAuthority()`. Dans `OnPlayerLeft`, le joueur qui quitte l’instance peut encore figurer dans la liste. Passez-le donc dans `ignore`. S’il faisait autorité, le joueur dont l’identifiant est désormais le plus petit satisfait immédiatement au contrôle et transmet l’état dont il dispose, ce qui permet à tous les clients de conserver le même état. L’ordre des joueurs renvoyés par `GetAllPlayers()` varie d’un client à l’autre. Pour attribuer des rôles tels que les équipes ou l’ordre des tours, triez ou comparez les joueurs par identifiant réseau, sans utiliser leur position dans la liste.

| Contenu | Joueur qui doit faire autorité | Vérification |
| --- | --- | --- |
| Monde | Le joueur dont l’identifiant réseau est le plus petit | Les fonctions utilitaires ci-dessus. |
| Prop | Le joueur qui l’a fait apparaître | `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` sur le client du joueur qui l’a fait apparaître. À la réception, comparez `sender` à `Prop.GetCurrentProp().GetSpawner()`. |
| Avatar | Le joueur qui le porte, sous réserve de la particularité décrite plus haut | `WasmUtils.GetOwnerContext()` renvoie `None` pour les avatars dans la version actuelle du jeu. Comparez donc `Avatar.GetCurrentAvatar().GetWearer()` à `LocalPlayer.PlayerObject`. |

Deux autres méthodes conviennent mieux à certains états. Lorsque chaque joueur écrit uniquement sa propre donnée (son score, son siège), aucun joueur n’a besoin de faire autorité. Chacun envoie sa valeur et les destinataires acceptent une donnée uniquement si elle provient du joueur auquel elle appartient. Lorsque les joueurs transmettent des actions ponctuelles (« ajouter un point »), envoyez-les en livraison fiable au joueur qui fait autorité, qui les applique dans leur ordre d’arrivée et renvoie le résultat. L’exemple en fin de page illustre ce fonctionnement.

## Joueurs qui rejoignent l’instance plus tard [#late-joiners]

Aucun message antérieur n’est renvoyé. Un client qui rejoint l’instance ou une copie de prop chargée plus tard reçoit uniquement les messages envoyés après son chargement. Les messages destinés à un contenu que le client n’a pas encore chargé sont écartés. Il faut donc qu’un joueur transmette l’état courant à chaque nouvel arrivant.

Dans un monde, le joueur qui fait autorité s’en charge dans `OnPlayerJoined`, qui s’exécute sur tous les clients déjà présents dans l’instance à l’arrivée d’un joueur, comme le montre la fonction utilitaire ci-dessus. La copie d’un prop sur le client d’un nouvel arrivant se charge souvent un peu plus tard, après cet événement. Faites donc partir une demande depuis `Start` vers le joueur qui a fait apparaître le prop, afin que celui-ci réponde à l’expéditeur. L’exemple de prop ci-dessous illustre cette méthode.

## Validation des messages reçus [#checking-what-you-receive]

Tout joueur de l’instance dont le client a chargé le contenu peut lui envoyer des octets arbitraires. Chaque message doit donc être traité comme une entrée à valider.

| Contrôle | Raison |
| --- | --- |
| Expéditeur | Acceptez l’état partagé uniquement du joueur qui fait autorité ou de celui qui a fait apparaître le prop, et les données individuelles d’un joueur uniquement de ce joueur. |
| Longueur et marqueur | `BufferReader` lève une `IndexOutOfRangeException` (« Cannot read 4 byte(s) at position 1; only 0 byte(s) remain. ») lorsque le message est plus court que prévu. Vérifiez `Remaining` avant la lecture ou encadrez les lectures par `try`/`catch (Exception)`. |
| Chaque valeur | Ramenez les nombres dans la plage utilisée et rejetez les indices hors des limites des tableaux. Limitez toute taille de tableau ou de chaîne allouée à partir d’une valeur du message. |
| Actions autorisées pour un message | Vérifiez que le message n’accorde à son expéditeur que les avantages ou droits prévus pour lui. |

## Tests [#testing]

Un monde lancé avec Build & Test fonctionne hors ligne. Le jeu déconnecte le joueur avant de charger le monde et le place dans une instance de test locale (les détails de l’instance indiquent « You are currently in a local test instance. »). Aucun autre joueur ne peut rejoindre cette instance et aucun message envoyé ne quitte le client. Testez les échanges réseau dans le monde publié.

Utilisez deux clients dans la même instance, avec un autre compte sur le second. Consignez chaque envoi et chaque réception avec l’identifiant réseau de l’expéditeur (`sender.GetNetworkId()`), puis testez les situations qui peuvent compromettre les échanges réseau : l’arrivée d’un joueur après une modification de l’état, le départ du joueur qui fait autorité, un prop apparu avant l’arrivée du second client et, pour les scripts d’avatar, la participation effective de la copie locale de l’avatar.

## Exemples [#examples]

Ce script de monde gère un score partagé. Tout joueur peut appuyer sur le bouton. Le joueur qui fait autorité applique la modification, envoie le nouveau score à tous les joueurs, transmet l’état aux nouveaux arrivants et passe le relais lorsqu’il quitte l’instance.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// World script. One authority (the player with the lowest network ID) owns the score.
// Anyone can ask it to add a point; it applies the change and sends the new score to everyone.
public partial class SharedScore : WasmBehaviour
{
    const byte MsgScore = 1;      // authority -> everyone: the current score
    const byte MsgAddPoint = 2;   // anyone -> authority: please add a point

    int score;

    void Start()
    {
        Networking.OnReceiveMessage += OnMessage;
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= OnMessage;
    }

    // Wired to a button.
    [ExternallyVisible]
    public void AddPoint()
    {
        if (IsAuthority())
        {
            score++;
            SendScore(null);
            return;
        }
        Player authority = GetAuthority();
        if (authority == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgAddPoint);
        Networking.SendMessage(w, new short[] { authority.GetNetworkId() }, SendType.Reliable);
    }

    // The authority catches newcomers up. In OnPlayerLeft the leaving player can
    // still be listed, so ignore them: if they were the authority, the next one
    // takes over and sends what it has.
    public void OnPlayerJoined(Player player)
    {
        if (IsAuthority()) SendScore(new short[] { player.GetNetworkId() });
    }

    public void OnPlayerLeft(Player player)
    {
        if (IsAuthority(player)) SendScore(null);
    }

    void SendScore(short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MsgScore);
        w.Write(score);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        switch (tag)
        {
            case MsgScore:
                // Only the authority may set the score, and the message must be complete.
                if (sender != GetAuthority() || r.Remaining != 4) return;
                r.Read(out int value);
                if (value >= 0) score = value;
                break;
            case MsgAddPoint:
                if (!IsAuthority() || r.Remaining != 0) return;
                score++;
                SendScore(null);
                break;
        }
    }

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
}
```

Ce script de prop permet au joueur qui l’a fait apparaître de passer d’un objet enfant à un autre. Seule sa copie modifie l’état. Les copies chargées plus tard lui demandent cet état.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// Prop script. The spawner decides which variant (a child object) is shown. A copy
// that loads late asks the spawner, because nothing sent before it loaded is replayed.
public partial class PropVariant : WasmBehaviour
{
    const byte MsgState = 1;    // spawner -> others: the variant index
    const byte MsgRequest = 2;  // late copy -> spawner: please send the state

    public GameObject[] variants; // children of this prop

    int index;
    bool isSpawner;

    void Start()
    {
        isSpawner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
        Networking.OnReceiveMessage += OnMessage;
        Apply();
        if (!isSpawner) AskSpawner();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= OnMessage;
    }

    // Wired to a CVRInteractable on the prop. Only the spawner's click changes it.
    [ExternallyVisible]
    public void NextVariant()
    {
        if (!isSpawner || variants == null || variants.Length == 0) return;
        index = (index + 1) % variants.Length;
        Apply();
        SendState(null);
    }

    void AskSpawner()
    {
        Player spawner = Prop.GetCurrentProp().GetSpawner();
        if (spawner == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgRequest);
        Networking.SendMessage(w, new short[] { spawner.GetNetworkId() }, SendType.Reliable);
    }

    void SendState(short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MsgState);
        w.Write(index);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        if (tag == MsgRequest && isSpawner && sender != null)
        {
            SendState(new short[] { sender.GetNetworkId() });
        }
        else if (tag == MsgState && !isSpawner && r.Remaining == 4)
        {
            Player spawner = Prop.GetCurrentProp().GetSpawner();
            if (spawner == null || sender != spawner) return;
            r.Read(out int value);
            if (variants != null && value >= 0 && value < variants.Length)
            {
                index = value;
                Apply();
            }
        }
    }

    void Apply()
    {
        if (variants == null) return;
        for (int i = 0; i < variants.Length; i++)
            if (variants[i] != null) variants[i].SetActive(i == index);
    }
}
```

Les exemples [Compteur synchronisé sur le réseau](examples/06-networked-counter.md), [Jeu au tour par tour](examples/world/turn-based.md), [Jeu de rôle en réseau](examples/world/networked-rpg.md) et [Lancer de dé avec un prop](examples/prop/dice-roller.md) reprennent ces méthodes dans des scripts plus complets.

## Voir aussi [#related]

La page [BufferWriter et BufferReader](api/buffer-reader-writer.md) explique comment préparer les blocs de données. La page [Événements](events.md) recense notamment `OnPlayerJoined` et `OnPlayerLeft`, la page [Scripts de props](prop-scripting.md) décrit le rôle du joueur qui a fait apparaître un prop et celui des autres copies, et la page [Limites](limits.md) rassemble tous les budgets.
