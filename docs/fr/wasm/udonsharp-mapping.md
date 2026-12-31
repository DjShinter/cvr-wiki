---
title: Correspondances entre UdonSharp et CVR WASM
description: "Guide de portage pour les créateurs de VRChat : équivalences entre UdonSharp et CVR WASM pour les classes de base, les événements, les échanges réseau, la propriété des objets et les commandes du joueur."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "14198d6f7af2"
---

Les créateurs qui passent de VRChat à ChilloutVR retrouvent dans CVR WASM la plupart des notions d’UdonSharp. UdonSharp compile un sous-ensemble restreint de C# en bytecode Udon pour VRChat, tandis que CVR WASM compile du code C# avec très peu de restrictions en WebAssembly. Le jeu exécute ce code dans un bac à sable, avec une limite de temps par appel. Dans les deux cas, le script dérive d’une classe de comportement de base et dispose d’une API comparable à `Player`, d’événements de joueur, de prop et de monde, ainsi que d’une messagerie réseau.

Les deux systèmes diffèrent surtout sur deux points. Udon synchronise automatiquement les champs, alors que WASM exige l’envoi explicite de messages pour tout état partagé. WASM prend également en charge les génériques, LINQ, l’héritage, la gestion des exceptions avec try/catch et la sérialisation binaire, autant de possibilités absentes d’Udon. Les tableaux suivants permettent de porter un script élément par élément.

La comparaison repose sur UdonSharp (https://github.com/vrchat-community/UdonSharp) et, côté CVR, sur les classes `CVR` et `WasmScripting` fournies avec le module WASM du CCK et utilisées lors de la compilation des scripts.

## Vue d’ensemble de l’architecture [#high-level-architecture]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Classe de base | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (doit être `partial`) |
| Environnement d’exécution | Machine virtuelle Udon (propre à VRChat, à pile) | WebAssembly dans un bac à sable, avec une limite de temps par appel (voir [Limites](limits.md#compute-budget)) |
| Prise en charge de C# | Sous-ensemble de C# sans génériques, LINQ ni try/catch. La plupart des délégués sont également indisponibles. | C# pris en charge presque intégralement, avec compilation à l’avance (génériques, LINQ, try/catch et exécution asynchrone sur un seul thread) |
| Résultat de la compilation | Assembly Udon stockée dans un `UdonSharpProgramAsset` (`.asset`) | `Assets/WasmModule.wasm` |
| Répartition des scripts | Un `UdonSharpBehaviour` par composant | Un module de scripts par contenu (monde, prop ou avatar), commun à tous ses comportements, avec un seul budget de temps et un seul canal réseau |
| Réflexion | Émulation par des implémentations vides générées par le compilateur | Désactivée par défaut. Activez `enableReflection` dans le `CCKWasmProjectDescriptor` si nécessaire, au prix d’un module plus volumineux. |
| Threads | Un seul thread | Un seul thread, sans thread de travail |

Pour CVR, les pages [Architecture](architecture.md), [Cycle de vie à l’exécution](runtime-lifecycle.md) et [Écriture d’un script WASM](authoring.md) détaillent ces aspects.

## Correspondance des classes de base [#base-class-mapping]

```csharp
// UdonSharp (VRChat)
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

public class Foo : UdonSharpBehaviour
{
    public void Start() { }
    public void Update() { }
}
```

```csharp
// CVR WASM (equivalent shape)
using UnityEngine;
using WasmScripting;

public partial class Foo : WasmBehaviour
{
    public void Start() { }
    public void Update() { }
}
```

Le mot-clé `partial` est facile à oublier. Il est obligatoire sur les classes dérivées de `WasmBehaviour`, car le CCK génère l’autre partie de la classe, chargée de restaurer les valeurs de la fenêtre Inspector et de transmettre les événements (voir [Écriture d’un script WASM](authoring.md#create-a-behaviour)).

## Concepts [#concepts]

| Concept | UdonSharp | CVR WASM |
| --- | --- | --- |
| Joueur local | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| Joueurs distants | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| Nom affiché du joueur | `player.displayName` | `player.GetUsername()` |
| Identifiant utilisateur persistant | `player.userId` (obsolète dans l’API publique, instable d’une session à l’autre) | `player.GetUserId()`, nécessite l’autorisation de monde `AccessUserIdentity` |
| Identifiant réseau | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| Objets détruits | `VRC.SDKBase.Utilities.IsValid(...)` | `obj == null` ou `obj.IsDestroyed()`. Un script de monde peut modifier tout élément de la scène de son propre monde. |
| Vérification de la propriété | `Networking.IsOwner(gameObject)` ou `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | Il n’existe pas de propriété individuelle des GameObjects. Dans un monde, chaque client désigne de lui-même le même joueur pour faire autorité, celui dont l’identifiant réseau est le plus bas (voir [Choix du joueur qui fait autorité](networking.md#authority-patterns)). `Networking.GetInstanceOwner()` ne renvoie aucun joueur réel dans la version actuelle du jeu. Dans un prop, `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` indique que le joueur local a fait apparaître le prop. |
| Transfert de propriété | `Networking.SetOwner(player, gameObject)` | Aucun équivalent intégré. Avec le choix de l’identifiant réseau le plus bas, le transfert d’autorité se fait automatiquement dans `OnPlayerLeft` au départ du joueur qui fait autorité. |
| Écriture dans le journal | `Debug.Log(...)` | `Debug.Log(...)`, écrit dans le fichier `Player.log` du jeu (voir [Erreurs de compilation et débogage](errors-and-debugging.md#where-the-log-is)) |

La rubrique [Player dans l’API de CVR](api/cvr-bindings.md#player) présente l’API complète des joueurs. La page [Accès des scripts aux objets](permissions.md) détaille les règles de propriété et de portée.

## Fonctions de rappel des événements [#event-callbacks]

| Événement UdonSharp | Équivalent dans CVR WASM | Remarques |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | Mêmes noms | WASM expose aussi `PostUpdate`, `PostLateUpdate` et `PostFixedUpdate` pour exécuter du code après les systèmes d’Unity et de CVR (voir [Ordre d’exécution](events.md#execution-order)). |
| `OnEnable`, `OnDisable`, `OnDestroy` | Mêmes noms | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | Le type du paramètre change. |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | Notez le suffixe `-ed`. |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | L’unique argument dans CVR ne précise pas dans quel collider le joueur est entré, et l’événement Unity `OnTriggerEnter(Collider)` ne se déclenche jamais pour les colliders des joueurs. Placez chaque zone de déclenchement sur un GameObject distinct avec son propre script (voir [Événements de joueur](events.md#player-events)). |
| `OnTriggerEnter(Collider)` | Identique | Événement physique d’Unity, de même comportement. |
| `OnCollisionEnter(Collision)` | Identique | |
| `OnPickup`, `OnDrop` (VRCPickup) | Aucun équivalent direct | Dans CVR, les interactions passent par les composants `CVRPointer` ou `CVRInteractable` associés à des appels persistants de UnityEvent. |
| `OnPreSerialization`, `OnDeserialization` | Aucun équivalent | Udon synchronise automatiquement les données. CVR utilise explicitement `Networking.SendMessage` et `OnReceiveMessage`. |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | `OnInstanceOwnerChange(CVR.Player)` existe, mais `Networking.GetInstanceOwner()` ne renvoie aucun joueur réel dans la version actuelle du jeu. Désignez donc le joueur dont l’identifiant réseau est le plus bas et transférez l’autorité dans `OnPlayerLeft`. |
| `OnInputJump(bool, UdonInputEventArgs)` | Avec `CVRInput`, lisez `CVRInput.GetButtonDown(CVRButton.Jump)` dans `Update` ou abonnez-vous à `OnInputReady`. |
| `OnAvatarEyeHeightChanged` | Aucun équivalent direct | Lisez `LocalPlayer.PlayerObject.GetCurrentHeight()` et calculez la différence avec la valeur précédente. |
| `OnStationEntered(VRCPlayerApi)` | Aucun équivalent direct | CVR utilise des composants de siège et ne fournit pas d’API de station intégrée. |
| `VRCPlayerApi.IsUserInVR()` | Aucun équivalent direct. `LocalPlayer.GetPlaySpaceOffset()` donne toutefois un indice. Le jeu renvoie toujours un décalage nul en mode bureau, et un décalage non nul dès qu’un joueur en VR se déplace dans son espace de jeu. La valeur reste également nulle si un joueur en VR se tient immobile exactement au centre de la zone de suivi. |

Le catalogue complet des événements de CVR figure dans la page [Événements](events.md).

## Échanges réseau [#networking]

La gestion des échanges réseau constitue la différence la plus marquée entre les deux systèmes.

### Synchronisation de l’état sur le réseau avec Udon [#networked-state-udons-approach]

```csharp
// UdonSharp
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class Counter : UdonSharpBehaviour
{
    [UdonSynced(UdonSyncMode.None)] public int count;

    public override void OnDeserialization() { UpdateUi(); }

    public void Increment()
    {
        if (!Networking.IsOwner(gameObject))
            Networking.SetOwner(Networking.LocalPlayer, gameObject);
        count++;
        RequestSerialization();
    }
}
```

Udon gère le format de données réseau, le calendrier de sérialisation et la synchronisation pour les nouveaux arrivants. Avec CVR, ces opérations sont à implémenter dans le script.

### Synchronisation de l’état sur le réseau avec CVR [#networked-state-cvrs-approach]

```csharp
// CVR WASM: explicit messaging
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Counter : WasmBehaviour
{
    private int count;
    private const byte MSG_COUNT = 1;

    void Start()   { Networking.OnReceiveMessage += OnNet; }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void OnClicked()
    {
        if (!IsAuthority()) return;              // only the authority writes
        count++;
        Broadcast();
    }

    // The authority sends the count to newcomers, and the next one takes over
    // when it leaves (the leaving player can still be listed here).
    public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
    public void OnPlayerLeft(Player player)   { if (IsAuthority(player)) Broadcast(); }

    // GetInstanceOwner() returns no real player in the current game build,
    // so every client picks the player with the lowest network id.
    private static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
        {
            if (p == null || p == ignore) continue;
            if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
        }
        return best;
    }

    private static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore);
        Player me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }

    private void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_COUNT);
        w.Write(count);
        Networking.SendMessage(w, null, SendType.Reliable);
    }

    private void OnNet(Player sender, Span<byte> msg)
    {
        var r = new BufferReader(msg);
        r.Read(out byte tag);
        if (tag != MSG_COUNT) return;
        Player authority = GetAuthority();
        if (authority == null || sender != authority) return;
        r.Read(out count);
    }
}
```

Définissez le protocole, choisissez le mode d’envoi SendType et vérifiez que l’expéditeur fait autorité. L’équipe de CVR considère cette approche comme un avantage, car la consommation de bande passante est prévisible et le script contrôle tous les échanges. Elle demande toutefois plus de code répétitif. L’[exemple de compteur synchronisé](examples/06-networked-counter.md) propose une version complète, la page [BufferReader et BufferWriter](api/buffer-reader-writer.md) explique comment encoder les données et la page [Échanges réseau](networking.md) détaille les budgets d’envoi et les conditions de rejet des messages.

### Propriété des objets et autorité [#ownership-model]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Niveau de propriété | Par `GameObject` | Aucun mécanisme intégré. Le script désigne un joueur qui fait autorité pour toute l’instance. |
| Prise de propriété | `Networking.SetOwner(player, gameObject)` | Impossible. Le joueur dont l’identifiant réseau est le plus bas fait autorité. |
| Abandon de propriété | Implicite à la déconnexion | Implicite à la déconnexion. Le joueur restant dont l’identifiant réseau est le plus bas prend le relais dans `OnPlayerLeft`. |
| Identification du propriétaire | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | Fonctions utilitaires personnalisées `GetAuthority()` et `IsAuthority()` à partir de `Player.GetAllPlayers()` |
| Événement de transfert | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`, en passant le joueur qui quitte l’instance comme joueur à exclure |

CVR possède bien un propriétaire d’instance, mais l’API de script ne permet pas de le connaître dans la version actuelle du jeu. La méthode provisoire `Networking.GetInstanceOwner()` ne renvoie aucun joueur réel et `OnInstanceOwnerChange` ne se déclenche qu’au changement de propriétaire. Aucun des deux ne permet donc d’établir qui fait autorité. La section [Choix du joueur qui fait autorité](networking.md#authority-patterns) explique la fonction utilitaire qui les remplace en sélectionnant le joueur dont l’identifiant réseau est le plus bas. Les identifiants réseau sont identiques sur tous les clients. L’ordre de la liste renvoyée par `Player.GetAllPlayers()` peut en revanche varier, alors n’attribuez jamais de rôle selon la position d’un joueur dans cette liste.

Pour un prop, la condition `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` permet de savoir si le prop appartient au joueur local, c’est-à-dire si celui-ci l’a fait apparaître. Dans le client actuel, le contexte de propriétaire des scripts d’avatar vaut `None` (voir [Accès des scripts aux objets](permissions.md)).

### Événements personnalisés entre clients [#custom-events-across-clients]

```csharp
// UdonSharp
SendCustomNetworkEvent(NetworkEventTarget.All, "MyEvent");
SendCustomNetworkEvent(NetworkEventTarget.Owner, "MyOwnerOnlyEvent");
```

```csharp
// CVR WASM: wrap the event name yourself
using var w = new BufferWriter(32);
w.Write((byte)MSG_CUSTOM_EVENT);
w.Write("MyEvent");
Networking.SendMessage(w,
    playerIds: null,                                 // null = broadcast to all others
    sendType: SendType.Reliable);
```

Pour envoyer un message au seul joueur qui fait autorité, récupérez-le à l’aide de la fonction utilitaire `GetAuthority()` et passez `new short[] { owner.GetNetworkId() }` comme valeur de `playerIds`.

## Commandes [#input]

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (fonctionne dans U#, malgré les restrictions de VRC) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)`, à comparer avec `WasButtonDown` pour détecter un appui (`WasPressedThisFrame` se déclenche aussi au relâchement dans le module actuel du CCK) |
| Événements de commande VRC (`OnInputJump`, `OnInputMoveHorizontal`, etc.) | Lisez `CVRInput.Movement`, `CVRInput.Look`, `CVRInput.InteractRight`, etc. dans `Update`. |
| Commandes modifiées via `UdonInputEventArgs.floatValue` | Écrivez avec `CVRInput.SetMovement(...)`. La modification ne prend effet que depuis un script de monde. |

La page [Commandes de CVR](api/cvr-input.md) précise quand les valeurs des commandes sont mises à jour et quels scripts peuvent y écrire.

## Stockage [#storage]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Sauvegarde persistante par monde | Aucun mécanisme intégré. Possibilité de détourner URL/VRCString avec des services externes. | `WasmScripting.FileStorage` est réservé aux scripts de monde, après autorisation du joueur et dans la limite du quota qu’il choisit. |
| Stockage persistant par joueur | Aucun mécanisme intégré | Inclus dans le mécanisme précédent. Les fichiers résident sur l’ordinateur de chaque joueur, de sorte que les sauvegardes sont déjà individuelles. |
| État pendant la session | Champs `[UdonSynced]` | Champs ordinaires, conservés séparément par chaque client, et `Networking.SendMessage` pour partager leurs valeurs |

Le stockage de CVR est un véritable avantage pour conserver les données d’un même monde d’une session à l’autre. Voir [Stockage de fichiers](file-storage.md) et les exemples de [jeu à progression passive](examples/world/idle.md) et de [jeu de rôle](examples/world/rpg.md).

## HTTP et entrées-sorties externes [#http--external-io]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Requêtes web | `VRCImageDownloader` / `VRCStringDownloader`, avec des restrictions et un contrôle des domaines | Aucune API HTTP pour les scripts dans la version actuelle du jeu. Les autorisations de monde `HttpApiAllowed` et `HttpAllowedDomains` existent, mais sont seulement enregistrées. Voir [Autorisations des mondes](world-permissions.md). |
| Chargement de textures depuis une URL | `VRCImageDownloader.DownloadImage` | Impossible pour le moment. Incluez les textures dans le monde. |
| Sockets bruts | Impossible | Impossible |

## Fonctionnalités du langage [#language-features]

| Fonctionnalité | UdonSharp | CVR WASM |
| --- | --- | --- |
| Génériques (`List<T>`, `Dictionary<K,V>`) | Prise en charge partielle, limitée aux génériques intégrés, sans génériques personnalisés | Prise en charge complète (via NativeAOT) |
| LINQ | Non pris en charge | Prise en charge complète |
| `try` / `catch` / `finally` | Limité ou désactivé | Prise en charge complète. Interceptez `Exception` et lisez `e.GetBaseException()`, car les erreurs du jeu et les builds Debug modifient le type de l’exception (voir [Exceptions dans un script](errors-and-debugging.md#exceptions-in-your-script)). |
| `async` / `await` | Non pris en charge | Compile, mais tout s’exécute sur un seul thread, sans travail en parallèle. |
| Classes personnalisées hors comportements | Via `[System.Serializable]`, avec des règles particulières | Marquez la classe ou la structure avec `[System.Serializable]` et `partial`. Chaque champ doit lui-même être sérialisable, sinon le type entier est ignoré (voir [Sérialisation](serialization.md#your-own-classes-and-structs)). Une classe portant `[WasmSerialized]` compile aussi, mais Unity n’affiche ni n’enregistre alors le champ. |
| Interfaces | Non prises en charge | Prises en charge |
| Héritage | Uniquement par dérivation directe de `UdonSharpBehaviour` (sans type abstrait intermédiaire) | Chaîne d’héritage libre, y compris avec des classes abstraites intermédiaires |
| `struct` | Prise en charge partielle | Prise en charge complète, y compris les structures en lecture seule et les record structs |
| Délégués / `Action` / `Func` | Non pris en charge | Pris en charge |
| Code unsafe et pointeurs | Non pris en charge | Autorisés. Les pointeurs désignent la mémoire propre au script. |
| Réflexion | Émulée uniquement pour `GetProgramVariable` et `SendCustomEvent` | Désactivée par défaut, activable avec `enableReflection` dans le `CCKWasmProjectDescriptor` |
| `Span<T>` / `ReadOnlySpan<T>` | Non pris en charge | Prise en charge complète. Les messages réseau et le contenu des fichiers sont reçus sous forme de spans. |

En général, lorsqu’UdonSharp impose une limite, le code équivalent en C# standard fonctionne en WASM. Le cas inverse est plus rare.

## Attributs [#attributes]

| Attribut UdonSharp | Équivalent dans CVR WASM |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | Aucun équivalent. Envoyez explicitement les données sur le réseau. |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | Sans objet |
| `[FieldChangeCallback("PropertyName")]` | Encapsulez le champ dans une propriété dont l’accesseur en écriture produit les effets secondaires voulus. |
| `[RecursiveMethod]` | Inutile, WASM prend en charge la récursion ordinaire. |
| `[SerializeField]` | Même fonctionnement que dans Unity. Le champ privé apparaît dans la fenêtre Inspector et sa valeur est transmise au script. |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | Pris en charge, mais retirés du module WASM sauf si `UNITY_EDITOR_ATTRIBUTES` figure parmi les symboles de compilation du projet. Voir [Attributs disponibles](api/available-attributes.md). |
| `[ExternallyVisible]` | Obligatoire sur toute méthode que le jeu appelle par son nom, qu’il s’agisse de gestionnaires persistants de UnityEvent (Button.onClick, etc.) ou d’actions Method Call du composant `CVRInteractable`. La méthode doit être publique, sans argument ou avec un argument de type `int`, `float`, `string`, `bool` ou `Object`. Sans l’attribut, l’appel reste sans effet et sans message d’erreur. Les événements d’animation ne peuvent pas appeler directement un script, car le jeu les retire tous, sauf ceux d’une courte liste intégrée. Nommez l’événement `CustomTrigger` et placez un composant `CVRInteractable` sur le GameObject de l’Animator, avec une action On Custom Trigger qui effectue un Method Call. Les événements du cycle de vie (`Start`, `Update`, etc.) et de jeu (`OnPlayerJoined`, `OnPlayerLeft`, etc.) sont reconnus par leur nom et n’ont pas besoin de cet attribut. Voir [Appels de scripts depuis les événements Unity](unity-events-rewiring.md#externallyvisible-is-required). |

## Exemples de portage courants [#common-porting-patterns]

### Compteur à synchronisation manuelle [#manual-sync-counter]

Udon :

```csharp
[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class Counter : UdonSharpBehaviour
{
    [UdonSynced] public int count;
    public override void OnDeserialization() => display.text = $"{count}";
    public void Bump()
    {
        if (!Networking.IsOwner(gameObject))
            Networking.SetOwner(Networking.LocalPlayer, gameObject);
        count++;
        RequestSerialization();
    }
}
```

CVR (le joueur dont l’identifiant réseau est le plus bas fait autorité) :

```csharp
using System;
using CVR;
using TMPro;
using WasmScripting;

// World script. Any player can call Bump; the authority applies it and sends the count to everyone.
public partial class Counter : WasmBehaviour
{
    public TMP_Text display;
    private int count;
    private const byte MsgCount = 1, MsgBump = 2;

    void Start() { Networking.OnReceiveMessage += OnNet; Refresh(); }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void Bump()
    {
        if (IsAuthority()) { count++; Broadcast(); return; }
        Player authority = GetAuthority();
        if (authority == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgBump);
        Networking.SendMessage(w, new short[] { authority.GetNetworkId() }, SendType.Reliable);
    }

    // Catch newcomers up, and let the next authority resend when the current one leaves.
    public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
    public void OnPlayerLeft(Player player) { if (IsAuthority(player)) Broadcast(); }

    void OnNet(Player sender, Span<byte> msg)
    {
        var r = new BufferReader(msg);
        if (r.Remaining < 1) return;
        r.Read(out byte tag);
        if (tag == MsgBump && r.Remaining == 0 && IsAuthority()) { count++; Broadcast(); }
        else if (tag == MsgCount && r.Remaining == 4 && sender == GetAuthority()) { r.Read(out count); Refresh(); }
    }

    void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MsgCount);
        w.Write(count);
        Networking.SendMessage(w, null, SendType.Reliable);
        Refresh();
    }

    void Refresh() { if (display != null) display.text = $"{count}"; }

    // The lowest network id authority, as on the Networking page.
    static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
            if (p != null && p != ignore && (best == null || p.GetNetworkId() < best.GetNetworkId())) best = p;
        return best;
    }

    static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore), me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }
}
```

L’[exemple de compteur synchronisé](examples/06-networked-counter.md) explique pas à pas ce modèle d’autorité.

### Tableau des scores fondé sur la liste des joueurs [#player-list-scoreboard]

Udon :

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

CVR :

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

`Player.GetAllPlayers()` fonctionne dans les mondes, les props et les avatars. Pour conserver une liste à jour, actualisez-la à la réception des événements de jeu `OnPlayerJoined` et `OnPlayerLeft` plutôt qu’en interrogeant régulièrement le jeu.

### Stations et sièges [#station--chair]

Udon dispose de stations intégrées (`VRCStation`), contrairement à CVR, qui utilise ses propres composants de siège (`CVRSeat` dans le CCK), reliés à un `WasmBehaviour` par des UnityEvents. Le script WASM ne gère pas lui-même l’installation du joueur sur le siège. Il écoute seulement le UnityEvent.

## Fonctionnalités difficiles à porter [#things-that-dont-port-cleanly]

| Fonctionnalité d’Udon | Situation dans CVR |
| --- | --- |
| Lissage de la synchronisation Udon | `[UdonSynced(UdonSyncMode.Linear)]` et `Smooth` interpolent les nombres à virgule flottante synchronisés. CVR n’a pas d’équivalent, alors effectuez l’interpolation à partir du temps local et de l’état reçu. |
| Couche d’interaction de VRChat (`OnInteract`, `OnPickup`, `OnPickupUseDown`) | CVR utilise les composants CCK `CVRPointer` et `CVRInteractable`, reliés par des appels persistants de UnityEvent. |
| Stations | Aucun mécanisme intégré dans CVR. Utilisez les composants de siège du CCK. |
| Principe de compatibilité Quest de VRChat | Les scripts WASM sont distribués à l’identique sur toutes les plateformes, sans variante propre à chacune. |
| Chargement depuis une URL | CVR ne dispose pas encore d’API HTTP pour les scripts, seulement des indicateurs d’autorisation de monde correspondants. Pour le moment, incluez dans le contenu les ressources qui devaient être téléchargées. |
| `OnPlayerHeldItemPickupDrop` | Aucun équivalent. |

## Fonctionnalités de CVR sans équivalent dans Udon [#things-cvr-has-that-udon-doesnt]

| Fonctionnalité | Utilité |
| --- | --- |
| `FileStorage` | Données de sauvegarde persistantes par monde. |
| Prise en charge étendue de C# | Génériques, LINQ, exécution asynchrone et prise en charge complète de try/catch. |
| Événements plus précis | `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate`, exécutés après tous les systèmes d’Unity et de CVR. |
| `BufferWriter` / `BufferReader` | Encodage binaire compact des messages réseau. |
| API `WorldPermissions` | Fonctionnalités que le joueur autorise pour chaque monde, à savoir les véritables identifiants utilisateur, le stockage de fichiers et son quota. |
| `CVRInput` avec accès en écriture (scripts de monde uniquement) | Pilotage des commandes du joueur local par programmation. |
| Un module de scripts par contenu (au lieu d’un par composant) | Les comportements d’un monde partagent directement leur état, sans programme distinct par composant. |
| Intégration des valeurs de la fenêtre Inspector à la compilation | Les valeurs des champs de la fenêtre Inspector parviennent au script sans réflexion. |

## Faisabilité d’une conversion automatique [#is-a-translation-layer-feasible]

Un convertisseur de code qui traduirait littéralement UdonSharp en WASM serait difficilement utilisable, car leurs environnements d’exécution diffèrent sur des points fondamentaux. La propriété par GameObject d’Udon n’a pas d’équivalent direct en WASM. La solution dépend du modèle recherché, qu’il s’agisse d’un seul joueur faisant autorité (celui dont l’identifiant réseau est le plus bas), du joueur qui a fait apparaître le prop ou d’un modèle distribué de pair à pair. Chaque champ `[UdonSynced]` demande des choix de conception (fréquence de diffusion, transmission des variations ou des instantanés de l’état, gestion des nouveaux arrivants) qu’un convertisseur ne peut pas deviner. De plus, comme Udon désactive les génériques, LINQ et try/catch, le code Udon n’y fait jamais appel. La conversion dans l’autre sens risque donc de produire du code qui ne fonctionne pas.

Le portage manuel est réalisable en s’appuyant sur cette page et sur les exemples. Les [exemples](/wasm/examples/) reprennent des modèles familiers aux utilisateurs d’Udon (compteur de clics, jeu au tour par tour, état synchronisé sur le réseau, stockage de fichiers). Le [validateur de scripts](validator.mdx) signale les erreurs de portage les plus courantes depuis UdonSharp, qu’il s’agisse des accès aux propriétés (`player.displayName` au lieu de `player.GetUsername()`), des appels liés à la propriété des objets ou des types sans liaison.

## Ressources complémentaires [#related]

La page [Architecture](architecture.md) explique l’organisation de l’environnement d’exécution WASM, tandis que la page [Accès des scripts aux objets](permissions.md) décrit les appels et accès possibles dans les mondes, les props et les avatars. La page [Événements](events.md) répertorie tous les événements avec leurs signatures, et la page [Échanges réseau](networking.md) traite de l’envoi et de la réception de messages. La rubrique [Exemples](/wasm/examples/) propose des modèles prêts à tester pour des situations de jeu courantes. La page [Éléments non exposés](api/not-exposed.md) répertorie les accès que le bac à sable de CVR refuse.
