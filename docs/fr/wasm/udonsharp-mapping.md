---
title: Correspondances entre UdonSharp et CVR WASM
description: Correspondances entre UdonSharp et CVR WASM pour le portage de scripts VRChat, des classes de base et des événements aux échanges réseau, à la propriété des objets et aux commandes du joueur.
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "73453739e0e9"
---

Les créateurs qui passent de VRChat à ChilloutVR retrouvent dans CVR WASM l’essentiel des notions qu’ils connaissent d’UdonSharp. UdonSharp compile un sous-ensemble restreint de C# en bytecode Udon pour VRChat, tandis que CVR WASM couvre une plus grande partie du langage et s’appuie sur NativeAOT pour compiler les scripts en WebAssembly, puis sur Wasmtime pour les exécuter. Dans les deux cas, les scripts dérivent d’une classe de comportement de base et disposent d’une API de gestion des joueurs comparable à `Player`, d’événements de joueur, de prop et de monde, ainsi que d’une messagerie réseau.

Les principales différences concernent la synchronisation et les possibilités du langage. Udon synchronise les champs automatiquement, tandis qu’en WASM tout état partagé passe par des messages explicites. Les génériques, LINQ, l’héritage, la gestion des exceptions avec try/catch et la sérialisation binaire sont pris en charge par WASM et restent indisponibles dans Udon. Les tableaux de correspondance permettent de porter un script par étapes.

Cette comparaison s’appuie sur UdonSharp (https://github.com/vrchat-community/UdonSharp) et, du côté de CVR, sur les classes `CVR` et `WasmScripting` (`Assembly-CSharp.dll`) fournies sous forme d’implémentations vides dans le package WASM du CCK.

## Vue d’ensemble de l’architecture [#high-level-architecture]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Classe de base | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (doit être `partial`) |
| Environnement d’exécution | Machine virtuelle Udon (propre à VRChat, à pile) | Wasmtime 34 avec interruption par époque |
| Prise en charge de C# | Sous-ensemble de C# sans génériques, LINQ ni try/catch. La plupart des délégués sont indisponibles. | C# complet via NativeAOT (génériques, LINQ, try/catch et exécution asynchrone sur un seul thread) |
| Résultat de la compilation | Assembly Udon stockée dans un `UdonSharpProgramAsset` (`.asset`) | `Assets/WasmModule.wasm` |
| Répartition des scripts | Un `UdonSharpBehaviour` par composant | Une machine virtuelle par racine de contenu (avatar, prop ou monde), partagée entre plusieurs comportements |
| Réflexion | Émulée par des implémentations vides générées par le compilateur | Désactivée par défaut (`<IlcDisableReflection>true</IlcDisableReflection>`), activable par projet |
| Threads | Un seul thread | Un seul thread (threads WASM désactivés) |

Les pages [Architecture](architecture.md), [Cycle de vie à l’exécution](runtime-lifecycle.md) et [Écriture d’un script WASM](authoring.md) détaillent ces aspects pour CVR.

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

Facile à oublier, le mot-clé `partial` est obligatoire pour toute classe dérivée de `WasmBehaviour`, car le générateur de code source produit une autre partie de la classe pour prendre en charge la sérialisation (voir [Écriture d’un script WASM](authoring.md#create-a-behaviour)).

## Concepts [#concepts]

| Concept | UdonSharp | CVR WASM |
| --- | --- | --- |
| Joueur local | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| Joueurs distants | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| Nom affiché du joueur | `player.displayName` | `player.GetUsername()` |
| Identifiant utilisateur persistant | `player.userId` (obsolète dans l’API publique, non stable d’une session à l’autre) | `player.GetUserId()`, nécessite l’autorisation de monde `AccessUserIdentity` |
| Identifiant réseau | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| Monde ou scène | `VRC.SDKBase.Utilities.IsValid(...)` | Dans un script de monde, la scène est toujours de portée « Self ». Les méthodes de lecture du monde se trouvent sur `CVR.World`. |
| Vérifier qui est propriétaire | `Networking.IsOwner(gameObject)` ou `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | La propriété par GameObject n’existe pas. Dans un monde, chaque client désigne le même joueur pour faire autorité, celui dont l’identifiant réseau est le plus bas (voir [Choisir qui fait autorité](networking.md#authority-patterns)). `Networking.GetInstanceOwner()` ne renvoie aucun joueur réel dans la version actuelle du jeu. Dans un prop, testez `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` pour identifier le joueur qui l’a fait apparaître. |
| Transférer la propriété | `Networking.SetOwner(player, gameObject)` | Pas d’équivalent intégré. Si vous désignez le joueur dont l’identifiant réseau est le plus bas, le transfert d’autorité se fait de lui-même dans `OnPlayerLeft` à son départ. |
| Écrire dans le journal | `Debug.Log(...)` | `Debug.Log(...)` (liaison définie à la main par `WasmScripting.Bindings.Manual.DebugLinks`) |

La rubrique [Player dans les fonctions hôtes de CVR](api/cvr-bindings.md#player) présente l’API complète des joueurs. Les règles de propriété et de portée sont détaillées dans [Autorisations et contrôle d’accès](permissions.md).

## Événements et fonctions de rappel [#event-callbacks]

| Événement UdonSharp | Équivalent dans CVR WASM | Remarques |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | Mêmes noms | WASM expose aussi `PostUpdate`, `PostLateUpdate` et `PostFixedUpdate` pour exécuter du code après les systèmes d’Unity et de CVR (voir [Ordre d’exécution](events.md#execution-order)). |
| `OnEnable`, `OnDisable`, `OnDestroy` | Mêmes noms | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | Le type du paramètre change. |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | Notez le suffixe `-ed`. |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | L’unique argument dans CVR ne précise pas quel volume de déclenchement est concerné. Utilisez `OnTriggerEnter(Collider)` d’Unity pour traiter chaque volume séparément (voir [Événements de joueur](events.md#player-events)). |
| `OnTriggerEnter(Collider)` | Identique | Événement physique d’Unity, de même comportement. |
| `OnCollisionEnter(Collision)` | Identique | |
| `OnPickup`, `OnDrop` (VRCPickup) | Aucun équivalent direct | Dans CVR, associez `CVRPointer` ou `CVRInteractable` à des appels persistants de UnityEvent. |
| `OnPreSerialization`, `OnDeserialization` | Aucun équivalent | Udon assure la synchronisation automatique. CVR utilise des appels explicites à `Networking.SendMessage` et le rappel `OnReceiveMessage`. |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | `OnInstanceOwnerChange(CVR.Player)` existe, mais `Networking.GetInstanceOwner()` ne renvoie aucun joueur réel dans la version actuelle du jeu. Désignez le joueur dont l’identifiant réseau est le plus bas et transférez l’autorité dans `OnPlayerLeft`. |
| `OnInputJump(bool, UdonInputEventArgs)` | Avec `CVRInput`, lisez `CVRInput.GetButtonDown(CVRButton.Jump)` dans `Update` ou abonnez-vous à `OnInputReady`. |
| `OnAvatarEyeHeightChanged` | Aucun équivalent direct | Lisez `LocalPlayer.PlayerObject.GetCurrentHeight()` et comparez vous-même la valeur à la précédente. |
| `OnStationEntered(VRCPlayerApi)` | Aucun équivalent direct | CVR utilise des composants de siège et ne fournit pas d’API de station intégrée. |
| `VRCPlayerApi.IsUserInVR()` | Aucune liaison directe. Vous pouvez utiliser `LocalPlayer.GetPlaySpaceOffset()` comme indice. `PlayerSetup.GetPlayerPlaySpaceOffset` renvoie `Vector3.zero` quand `isUsingVr == false`. Le décalage est donc toujours nul en mode bureau et devient non nul dès qu’un joueur en VR se déplace dans son espace de jeu. La valeur est également nulle si un joueur en VR reste exactement au centre de la zone de suivi. |

Le catalogue complet des événements de CVR figure dans la page [Événements](events.md).

## Échanges réseau [#networking]

C’est dans la gestion des échanges réseau que les deux systèmes diffèrent le plus.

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

Udon définit le format de données réseau, détermine quand sérialiser les données et synchronise l’état pour les nouveaux arrivants. Avec CVR, ces trois opérations sont à implémenter dans le script.

### Synchronisation de l’état sur le réseau avec CVR [#networked-state-cvrs-approach]

```csharp
// CVR WASM — explicit messaging
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Counter : WasmBehaviour
{
    [WasmSerialized] private int count;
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

Définissez le protocole et choisissez le mode d’envoi SendType, puis vérifiez que l’expéditeur fait autorité. Cette approche demande davantage de code répétitif. L’équipe de CVR y voit un avantage, puisque le script contrôle tous les échanges et que la consommation de bande passante est prévisible. L’[exemple de compteur synchronisé](examples/06-networked-counter.md) en donne une implémentation complète, tandis que la page [BufferReader et BufferWriter](api/buffer-reader-writer.md) explique comment encoder les données. La page [Échanges réseau](networking.md) détaille les budgets d’envoi et les conditions de rejet des messages.

### Propriété des objets et autorité [#ownership-model]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Niveau de propriété | Par `GameObject` | Aucun mécanisme intégré. Votre script désigne un joueur qui fait autorité pour toute l’instance. |
| Prendre la propriété | `Networking.SetOwner(player, gameObject)` | Impossible. Le joueur dont l’identifiant réseau est le plus bas fait autorité. |
| Céder la propriété | Implicite à la déconnexion | Implicite à la déconnexion. Le joueur suivant par ordre croissant d’identifiant réseau prend le relais dans `OnPlayerLeft`. |
| Identifier le propriétaire | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | Écrivez vos propres fonctions utilitaires `GetAuthority()` et `IsAuthority()` à partir de `Player.GetAllPlayers()`. |
| Événement de transfert | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`, en excluant du choix le joueur qui quitte l’instance. |

CVR a un propriétaire d’instance, que l’API de script ne permet pas d’identifier dans la version actuelle du jeu. La méthode provisoire `Networking.GetInstanceOwner()` ne renvoie aucun joueur réel, et l’événement `OnInstanceOwnerChange` se déclenche uniquement lorsque le propriétaire change. Aucun des deux ne permet donc d’établir qui fait autorité. La section [Choix du joueur qui fait autorité](networking.md#authority-patterns) présente la fonction utilitaire qui les remplace en sélectionnant le joueur dont l’identifiant réseau est le plus bas. Ces identifiants sont les mêmes sur tous les clients. Comme l’ordre de la liste renvoyée par `Player.GetAllPlayers()` peut varier, n’attribuez jamais de rôle en fonction de la position d’un joueur dans cette liste.

Pour un prop, la condition `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` indique si le joueur local l’a fait apparaître. Dans le client actuel, le contexte de propriétaire des scripts d’avatar vaut `None` (voir [Autorisations et contrôle d’accès](permissions.md)).

### Événements personnalisés entre clients [#custom-events-across-clients]

```csharp
// UdonSharp
SendCustomNetworkEvent(NetworkEventTarget.All, "MyEvent");
SendCustomNetworkEvent(NetworkEventTarget.Owner, "MyOwnerOnlyEvent");
```

```csharp
// CVR WASM — wrap the event name yourself
using var w = new BufferWriter(32);
w.Write((byte)MSG_CUSTOM_EVENT);
w.Write("MyEvent");
Networking.SendMessage(w,
    playerIds: null,                                 // null = broadcast to all others
    sendType: SendType.Reliable);
```

Pour envoyer un message au seul joueur qui fait autorité, récupérez ce joueur à l’aide de la fonction utilitaire `GetAuthority()`, puis utilisez `new short[] { owner.GetNetworkId() }` comme valeur de `playerIds`.

## Commandes [#input]

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (fonctionne dans U#, avec les restrictions de VRC) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)` / `.WasPressedThisFrame(...)` |
| Événements de commande VRC (`OnInputJump`, `OnInputMoveHorizontal`, etc.) | Lisez `CVRInput.Movement`, `CVRInput.Look`, `CVRInput.InteractRight`, etc. dans `Update`. |
| Commandes modifiées via `UdonInputEventArgs.floatValue` | Écrivez avec `CVRInput.SetMovement(...)`. La modification ne prend effet que depuis un script de monde. |

La page [Commandes de CVR](api/cvr-input.md) décrit le modèle de mémoire à double tampon et précise quels scripts peuvent y écrire.

## Stockage [#storage]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Sauvegarde persistante par monde | Aucun mécanisme intégré. Vous pouvez détourner URL/VRCString avec des services externes. | `WasmScripting.FileStorage` est réservé aux mondes. Les données sont chiffrées sur disque et chaque monde a son quota. |
| Stockage persistant par joueur | Aucun mécanisme intégré | Utilisez le même stockage et séparez les données par `Player.GetUserId()` dans votre fichier de sauvegarde. |
| État pendant la session | Champs `[UdonSynced]` | `[WasmSerialized]` sur les champs privés et `Networking.SendMessage` pour la synchronisation entre clients. |

Le stockage de CVR permet de conserver les données d’un même monde d’une session à l’autre. La page [Stockage de fichiers](file-storage.md) en décrit le fonctionnement, que les exemples de [jeu à progression passive](examples/world/idle.md) et de [jeu de rôle](examples/world/rpg.md) illustrent.

## HTTP et entrées-sorties externes [#http--external-io]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Requêtes web | `VRCImageDownloader` / `VRCStringDownloader`, avec des restrictions et un contrôle des domaines | Cette version ne fournit aucune fonction hôte HTTP. Les autorisations de monde `HttpApiAllowed` et `HttpAllowedDomains` sont déjà stockées. Voir [Autorisations des mondes](world-permissions.md). |
| Charger des textures depuis une URL | `VRCImageDownloader.DownloadImage` | Impossible pour le moment. Incluez les textures avec le monde. |
| Sockets bruts | Impossible | Impossible |

## Fonctionnalités du langage [#language-features]

| Fonctionnalité | UdonSharp | CVR WASM |
| --- | --- | --- |
| Génériques (`List<T>`, `Dictionary<K,V>`) | Prise en charge partielle, limitée aux génériques intégrés. | Prise en charge complète via NativeAOT. |
| LINQ | Non pris en charge | Pris en charge entièrement |
| `try` / `catch` / `finally` | Limité ou désactivé | Pris en charge entièrement. Les exceptions traversent la frontière WASM pour remonter à l’hôte. |
| `async` / `await` | Non pris en charge | Pris en charge par C# sur un seul thread. Les continuations s’exécutent pendant le même appel. |
| Classes personnalisées hors comportements | Via `[System.Serializable]`, avec des règles particulières. | Via `[WasmSerialized]` sur la classe. Les champs suivent les règles de sérialisation habituelles. |
| Interfaces | Non prises en charge | Prises en charge |
| Héritage | Uniquement par dérivation directe de `UdonSharpBehaviour`, sans classe abstraite intermédiaire. | Chaîne d’héritage libre, y compris avec des classes abstraites intermédiaires. |
| `struct` | Prise en charge partielle | Prise en charge complète, y compris les structures en lecture seule et les record structs. |
| Délégués / `Action` / `Func` | Non pris en charge | Pris en charge |
| Code unsafe et pointeurs | Non pris en charge | Bloqués par WASM, qui ne dispose pas de pointeurs bruts. |
| Réflexion | Émulée uniquement pour `GetProgramVariable` et `SendCustomEvent`. | Désactivée par défaut (`IlcDisableReflection=true`), activable par projet. |
| `Span<T>` / `ReadOnlySpan<T>` | Non pris en charge | Entièrement pris en charge et utilisés dans tout le bac à sable. |

Lorsqu’UdonSharp impose une limite, le code équivalent en C# standard fonctionne généralement en WASM. Le cas inverse est plus rare.

## Attributs [#attributes]

| Attribut UdonSharp | Équivalent dans CVR WASM |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | Aucun équivalent. Synchronisez l’état en envoyant vos propres messages réseau. |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | Sans objet |
| `[FieldChangeCallback("PropertyName")]` | Exposez le champ via une propriété et programmez les effets voulus dans sa méthode d’écriture. |
| `[RecursiveMethod]` | Inutile. WASM prend en charge la récursivité ordinaire. |
| `[SerializeField]` | Fonctionne comme dans Unity. |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | Pris en charge, mais retirés du module WASM sauf si vous ajoutez `UNITY_EDITOR_ATTRIBUTES` aux symboles de préprocesseur du projet. Voir [Attributs disponibles](api/available-attributes.md). |
| `[ExternallyVisible]` | Obligatoire pour toute méthode que l’hôte appelle par son nom, par exemple les gestionnaires persistants de UnityEvent (Button.onClick, etc.), `CVRInteractable` ou les événements d’animation. Sans cet attribut, l’appel reste sans effet et ne signale aucune erreur. Les événements du cycle de vie (`Start`, `Update`, etc.) et les événements de jeu (`OnPlayerJoined`, `OnPlayerLeft`, etc.) sont repérés par leur nom dans les énumérations et n’en ont pas besoin. Voir [Redirection des événements Unity](unity-events-rewiring.md#externallyvisible-is-required). |

## Exemples de portage courants [#common-porting-patterns]

### Compteur à synchronisation manuelle [#manual-sync-counter]

Exemple Udon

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

Exemple CVR, avec un seul joueur faisant autorité, celui dont l’identifiant réseau est le plus bas

```csharp
public partial class Counter : WasmBehaviour
{
    [WasmSerialized] private int count;
    public TMPro.TMP_Text display;
    private const byte MSG = 1;

    void Start() { Networking.OnReceiveMessage += OnNet; Refresh(); }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void Bump()
    {
        if (!IsAuthority()) return;   // lowest network id helper from the Networking page
        count++;
        Broadcast();
        Refresh();
    }

    void OnNet(Player sender, System.Span<byte> msg) { /* accept only from GetAuthority(), then apply */ }
    void Broadcast() { /* pack + Networking.SendMessage */ }
    void Refresh()   { display.text = $"{count}"; }
}
```

L’[exemple de compteur synchronisé](examples/06-networked-counter.md) fournit la version CVR complète pour faciliter la comparaison avec la version Udon.

### Tableau des scores fondé sur la liste des joueurs [#player-list-scoreboard]

Exemple Udon

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

Exemple CVR

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

La méthode `Player.GetAllPlayers()` est disponible dans les mondes, les props et les avatars. Pour tenir une liste à jour sans relire les joueurs en boucle, actualisez-la en réponse aux événements de jeu `OnPlayerJoined` et `OnPlayerLeft`.

### Stations et sièges [#station--chair]

Udon fournit des stations intégrées (`VRCStation`). Dans CVR, ce rôle revient aux composants de siège du CCK (`CVRSeat`). Reliez-les à un `WasmBehaviour` au moyen d’événements Unity. Le composant gère l’action de s’asseoir, de sorte que le script WASM se contente d’écouter l’événement Unity correspondant.

## Fonctionnalités difficiles à porter [#things-that-dont-port-cleanly]

| Fonctionnalité Udon | Situation dans CVR |
| --- | --- |
| Lissage des valeurs synchronisées par Udon | `[UdonSynced(UdonSyncMode.Linear)]` et `Smooth` interpolent les flottants synchronisés. Dans CVR, faites vous-même l’interpolation à partir du temps local et de l’état reçu. |
| Système d’interaction de VRChat (`OnInteract`, `OnPickup`, `OnPickupUseDown`) | CVR utilise les composants `CVRPointer` et `CVRInteractable` du CCK, reliés par des appels persistants de UnityEvent. |
| Stations | Pas de station intégrée à CVR. Utilisez les composants de siège du CCK. |
| Compatibilité Quest dans VRChat | Le même script WASM est distribué sur toutes les plateformes. |
| Chargement depuis une URL | CVR dispose déjà d’indicateurs d’autorisation de monde pour HTTP, mais ne fournit pas encore de liaison HTTP. Pour l’instant, incluez le contenu à télécharger dans le monde. |
| `OnPlayerHeldItemPickupDrop` | Aucun équivalent. |

## Fonctionnalités de CVR sans équivalent dans Udon [#things-cvr-has-that-udon-doesnt]

| Fonctionnalité | Ce qu’elle permet |
| --- | --- |
| `FileStorage` | Conserver des données de sauvegarde par monde. |
| Prise en charge étendue de C# | Utiliser les génériques, LINQ, l’exécution asynchrone et la gestion complète des exceptions avec try/catch. |
| Événements à des phases précises | Utiliser `PostUpdate`, `PostLateUpdate` et `PostFixedUpdate`, qui interviennent après tous les systèmes d’Unity et de CVR. |
| `BufferWriter` / `BufferReader` | Encoder les messages réseau dans un format binaire compact. |
| API `WorldPermissions` | Demander à l’utilisateur d’autoriser l’accès à l’identité, les requêtes HTTP ou un quota de stockage. |
| `CVRInput` accessible en écriture (scripts de monde uniquement) | Piloter les commandes du joueur local par script. |
| Une machine virtuelle par racine de contenu | Faire coopérer des centaines de comportements dans un monde autour d’un état partagé, sans le surcoût d’une machine virtuelle par composant. |
| Sérialisation par générateur de code source | Utiliser un mécanisme de sérialisation plus léger que la synchronisation par réflexion d’Udon. |

## Faisabilité d’une conversion automatique [#is-a-translation-layer-feasible]

Les différences entre les deux environnements d’exécution rendent irréaliste une traduction directe du code UdonSharp vers WASM. La propriété par GameObject d’Udon n’a pas d’équivalent direct en WASM. Un script peut désigner une autorité unique d’après l’identifiant réseau le plus bas, confier ce rôle au joueur qui a fait apparaître le contenu ou le répartir entre pairs. Chaque champ `[UdonSynced]` oblige aussi à choisir la fréquence de diffusion, à décider s’il faut envoyer une mise à jour différentielle ou un instantané de l’état, et à prévoir la synchronisation des nouveaux arrivants. Un outil de conversion ne peut pas déduire ces choix. Comme Udon désactive les génériques, LINQ et la gestion des exceptions avec try/catch, ces fonctionnalités restent absentes du code Udon et peuvent faire échouer un portage dans l’autre sens.

Portez les scripts manuellement en vous appuyant sur cette page et les [exemples](/wasm/examples/), qui reprennent des cas familiers aux créateurs Udon comme le compteur de clics, le jeu au tour par tour, l’état synchronisé sur le réseau et le stockage de fichiers. Le [validateur de scripts](validator.mdx) signale les erreurs les plus courantes lors d’un portage depuis UdonSharp, notamment l’accès à une propriété à la place d’un appel de méthode (`player.displayName` au lieu de `player.GetUsername()`), les appels liés à la propriété des objets et l’utilisation de types non exposés.

## Ressources complémentaires [#related]

La page [Architecture](architecture.md) décrit l’organisation de l’environnement d’exécution WASM, et [Autorisations et contrôle d’accès](permissions.md) détaille la répartition des liaisons entre les éditeurs de liens et les contrôles de propriétaire et de portée. La page [Événements](events.md) répertorie les événements et leurs signatures, et [Échanges réseau](networking.md) détaille l’envoi et la réception des messages. Les [exemples](/wasm/examples/) proposent des scripts prêts à tester pour des situations de jeu courantes, et la page [API non exposées](api/not-exposed.md) recense les restrictions du bac à sable de CVR.
