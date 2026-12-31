---
title: Portage d’exemples UdonSharp
description: "Six exemples courts UdonSharp de la documentation VRChat portés en CVR WASM, du cube en rotation à la communication entre comportements."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cafdcfa439c0"
---

Ces six extraits UdonSharp figurent parmi les premiers exemples proposés pour apprendre à écrire des scripts de monde dans VRChat. Chacun est présenté avec son équivalent en CVR WASM et une explication des adaptations.

## 1. Cube en rotation [#1-spinning-cube]

Le cube tourne autour de l’axe Y à 90°/s. C’est le portage le plus simple, puisque seule la classe de base change. Voici la version UdonSharp.

```csharp
using UnityEngine;
using UdonSharp;

public class RotatingCubeBehaviour : UdonSharpBehaviour
{
    private void Update()
    {
        transform.Rotate(Vector3.up, 90f * Time.deltaTime);
    }
}
```

Et son équivalent en CVR WASM.

```csharp
using UnityEngine;
using WasmScripting;

public partial class SpinningCube : WasmBehaviour
{
    void Update()
    {
        transform.Rotate(Vector3.up, 90f * Time.deltaTime);
    }
}
```

`UdonSharpBehaviour` devient `WasmBehaviour`. La classe doit être déclarée `partial`, car le CCK en génère la seconde partie lors de la compilation.

Code source : [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. Paramètres du joueur [#2-player-settings]

Cet exemple se porte désormais presque tel quel. Les scripts de monde VRChat règlent les déplacements avec `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` et `SetGravityStrength` sur `VRCPlayerApi`. CVR donne accès au contrôleur du personnage local par `LocalPlayer.CharacterController`, qui propose `SetJumpImpulse`, `SetMaxWalkSpeed` et `SetOverrideGravity`, sans méthode d’écriture distincte pour la vitesse de course. Le portage réinitialise aussi le contrôleur dans `OnDestroy`. Voici les appels UdonSharp pour référence.

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

L’équivalent le plus proche en CVR WASM est le suivant.

```csharp
void Start()
{
    LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
    LocalPlayer.CharacterController.SetMaxWalkSpeed(walkSpeed);

    // alignmentMode: 0 Auto, 1 Disabled, 2 Instantly, 3 Custom.
    LocalPlayer.CharacterController.SetOverrideGravity(Vector3.down * 9.81f * gravityStrength, 0, 0f);

    if (immobilize) LocalPlayer.CharacterController.SetImmobilized(true);
}
```

`SetOverrideGravity` reçoit le mode d’alignement sous forme d’un `int`. Les valeurs `0`, `1`, `2` et `3` correspondent respectivement à Auto, Disabled, Instantly et Custom. Le dernier argument définit la vitesse d’alignement utilisée en mode Custom. Ces paramètres sont accessibles aux scripts de monde et de prop. Appelez `LocalPlayer.CharacterController.Reset()` à la fin de la séquence de jeu pour rétablir les déplacements habituels du joueur.

Code source : [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. Interaction [#3-interact]

Un clic sur un GameObject le désactive. Voici le code UdonSharp.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

En CVR WASM, le code devient le suivant.

```csharp
public partial class ClickMe : WasmBehaviour
{
    [ExternallyVisible]
    public void OnInteracted()
    {
        gameObject.SetActive(false);
    }
}
```

CVR ne propose aucune méthode `Interact()` à redéfinir. Ajoutez à l’objet un composant `CVRInteractable` du CCK avec une action `OnInteractDown` et une opération `MethodCall` dont le UnityEvent cible `OnInteracted`. Cette méthode doit être `public` et porter l’attribut `[ExternallyVisible]`. La page [Redirection des événements Unity](../../unity-events-rewiring.md) explique comment les événements configurés dans l’Inspector appellent les méthodes du script.

Code source : [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. Téléportation du joueur [#4-teleport-player]

Un clic téléporte le joueur local jusqu’à un Transform cible. Voici la version UdonSharp.

```csharp
public override void Interact()
{
    Networking.LocalPlayer.TeleportTo(
        targetPosition.position,
        targetPosition.rotation,
        VRC_SceneDescriptor.SpawnOrientation.Default,
        false);
}
```

En CVR WASM, l’appel passe par le contrôleur du personnage.

```csharp
[ExternallyVisible]
public void OnInteracted()
{
    if (targetPosition == null) return;
    LocalPlayer.CharacterController.TeleportTo(
        targetPosition.position,
        targetPosition.rotation,
        interpolate: false,
        updateGround: true,
        preserveVelocity: false);
}
```

`Networking.LocalPlayer.TeleportTo(...)` devient `LocalPlayer.CharacterController.TeleportTo(...)`. CVR ne prend pas d’argument pour le mode d’orientation à l’apparition. Les options permettent de choisir si le déplacement est interpolé, si le joueur est recalé au sol et si sa vitesse actuelle est conservée. Configurez l’appel avec un composant `CVRInteractable`, comme dans l’exemple d’interaction.

Code source : [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. Liste des joueurs [#5-get-players]

Cet exemple recense tous les joueurs de l’instance. Voici le code UdonSharp.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

En CVR WASM, il s’écrit comme suit.

```csharp
Player[] players = Player.GetAllPlayers();
if (players == null) return;
for (int i = 0; i < players.Length; i++)
{
    Player p = players[i];
    if (p == null) continue;
    Debug.Log(p.GetUsername());
}
```

Les différences portent sur le tableau, les noms et les entrées nulles.

| UdonSharp | CVR WASM |
| --- | --- |
| Le code appelant alloue un tableau de la taille maximale prévue | `Player.GetAllPlayers()` renvoie un nouveau tableau `Player[]` de la taille exacte |
| Propriété `.displayName` | Méthode `.GetUsername()` |
| Le code ignore explicitement les entrées nulles | Aucune entrée vide, mais un test de nullité reste peu coûteux |

Pour obtenir uniquement les joueurs distants, utilisez `Player.GetRemotePlayers()`.

Code source : [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. Communication entre comportements [#6-cross-behaviour-communication]

L’exemple Udon illustre quatre techniques courantes. Il lit le champ d’un autre comportement, appelle une de ses méthodes, diffuse un événement à tous les joueurs et cible le propriétaire (dans CVR, un joueur désigné par le script pour faire autorité). En WASM, les deux premières opérations relèvent du C# standard. Les opérations réseau nécessitent toujours des appels explicites.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (accès direct au champ, les deux comportements se trouvent dans le même module WASM) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` et un octet marqueur |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

Le portage réunit deux comportements (`CommsExample` et `AnotherExample`) dans un fichier. Chacun s’abonne à `Networking.OnReceiveMessage` et détermine l’action à exécuter selon le premier octet du message. `CommsExample.DoStuff()` diffuse `MSG_NETWORK_EVENT_STUFF`. À la réception, `NetworkEventStuff()` modifie `other.publicBoolean`, appelle `other.RunMethod()` et envoie `MSG_DO_OWNER_STUFF` au joueur qui fait autorité. CVR ne définit aucun propriétaire par objet, et `Networking.GetInstanceOwner()` ne renvoie aucun joueur réel dans le build actuel du jeu. `GetAuthority()` sélectionne donc parmi les joueurs renvoyés par `Player.GetAllPlayers()` celui dont l’identifiant réseau est le plus faible. Tous les clients choisissent ainsi le même joueur (voir le modèle présenté dans la page [Réseau](/wasm/networking#authority-patterns)).

Cette adaptation demande nécessairement plus de code que la version Udon. Le module ne dispose pas de la réflexion par défaut. Il faut donc associer explicitement dans le code chaque octet marqueur à la méthode correspondante lors de la réception, à la place de la recherche par nom. Les messages sont écrits avec `BufferWriter` et lus avec `BufferReader`.

Code source : [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).

## Essai des exemples [#testing-the-snippets]

Chaque extrait est un script de monde. Placez-le sur un GameObject dans un monde de test, configurez le composant `CVR Interactable` ou les champs nécessaires, puis lancez Build & Test dans l’outil de compilation du CCK. Les exemples de rotation du cube, de paramètres du joueur, d’interaction et de téléportation produisent un effet immédiat. Celui de la liste des joueurs écrit dans le journal du jeu (voir [Journaux du jeu](/logs/)). Pour observer la partie réseau de l’exemple de communication entre comportements, envoyez le monde et rejoignez la même instance avec un second client.
