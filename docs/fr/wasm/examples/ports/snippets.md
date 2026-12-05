---
title: Portages d’extraits UdonSharp
description: "Six exemples courts de la documentation UdonSharp de VRChat et leurs portages vers CVR WASM, du cube qui tourne à la communication entre comportements."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cc8a3dd4f421"
---

Ces six extraits UdonSharp font partie des premiers exemples que vous rencontrez quand vous apprenez à écrire des scripts de monde pour VRChat. Chaque extrait est suivi de son portage vers CVR WASM et des adaptations apportées.

## 1. Cube en rotation

Le cube tourne autour de l’axe Y à 90°/s. C’est le portage le plus simple, car seule la classe de base change. Voici le code UdonSharp d’origine.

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

Voici la version CVR WASM.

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

La classe de base passe de `UdonSharpBehaviour` à `WasmBehaviour`. Déclarez la classe `partial`, car le générateur de liaisons en produit la seconde partie.

Le code source se trouve dans [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. Paramètres du joueur

Le portage est désormais presque direct. Dans VRChat, les scripts de monde règlent le saut, la vitesse de marche et de course et la gravité avec `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` et `SetGravityStrength` sur `VRCPlayerApi`. CVR expose le contrôleur de personnage local via `LocalPlayer.CharacterController`, avec `SetJumpImpulse`, `SetMaxWalkSpeed` et `SetOverrideGravity`. La vitesse de course n’a pas de méthode d’écriture dédiée. Le portage réinitialise aussi le contrôleur dans `OnDestroy`. Voici les appels UdonSharp.

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

Voici l’équivalent le plus proche dans CVR WASM.

```csharp
void Start()
{
    LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
    LocalPlayer.CharacterController.SetMaxWalkSpeed(walkSpeed);

    // alignmentMode 0 = Auto, matching the game's PlayerAlignmentMode.
    LocalPlayer.CharacterController.SetOverrideGravity(Vector3.down * 9.81f * gravityStrength, 0, 0f);

    if (immobilize) LocalPlayer.CharacterController.SetImmobilized(true);
}
```

`SetOverrideGravity` prend le mode d’alignement sous forme d’`int`. Les valeurs de `GravitySystem.PlayerAlignmentMode` dans le jeu sont `Auto` (0), `Disabled` (1), `Instantly` (2) et `Custom` (3).

Le code source se trouve dans [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. Interaction

Un clic sur un GameObject le désactive. Voici le code UdonSharp.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

Voici la version CVR WASM.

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

CVR ne permet pas de redéfinir `Interact()`. Ajoutez à l’objet un composant `CVRInteractable` du CCK, avec une action `OnInteractDown` et une opération `MethodCall` dont le UnityEvent cible `OnInteracted`. Cette méthode doit être `public` et porter l’attribut `[ExternallyVisible]`. La page [Redirection des événements Unity](../../unity-events-rewiring.md) explique comment les appels persistants parviennent au module invité WASM.

Le code source se trouve dans [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. Téléportation du joueur

Un clic téléporte le joueur local à un Transform. Voici le code UdonSharp.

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

Voici la version CVR WASM.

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

`Networking.LocalPlayer.TeleportTo(...)` devient `LocalPlayer.CharacterController.TeleportTo(...)`. CVR n’a pas de paramètre d’orientation à l’arrivée. Vous pouvez choisir d’interpoler le déplacement, de recaler le joueur au sol et de conserver sa vitesse actuelle. Reliez l’appel à un `CVRInteractable` comme dans l’exemple d’interaction.

Le code source se trouve dans [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. Liste des joueurs

Cet exemple récupère la liste de tous les joueurs de l’instance. Voici le code UdonSharp.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

Voici la version CVR WASM.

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

Le tableau présente les différences entre les deux API.

| UdonSharp | CVR WASM |
| --- | --- |
| Le code appelant alloue un tableau dimensionné pour le nombre maximal de joueurs | `Player.GetAllPlayers()` renvoie un nouveau `Player[]` de la taille requise |
| Propriété `.displayName` | Méthode `.GetUsername()` |
| Le code ignore lui-même les entrées nulles | Le tableau ne contient aucune entrée vide. Un test de nullité reste peu coûteux |

Pour obtenir tous les joueurs à l’exception du joueur local, utilisez `Player.GetRemotePlayers()`.

Le code source se trouve dans [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. Communication entre comportements

L’exemple Udon présente quatre opérations. Il lit un champ d’un autre comportement, appelle une méthode de ce comportement, diffuse un événement à tout le monde et cible le propriétaire (dans CVR, le joueur que votre script désigne comme autorité). Les deux premières opérations se font en C# ordinaire. Les deux autres passent toujours par des messages réseau explicites.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (accès direct au champ, puisque les deux comportements se trouvent dans le même module WASM) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` et un marqueur sur un octet |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

Le portage regroupe deux comportements (`CommsExample`, `AnotherExample`) dans un même fichier. Chacun s’abonne à `Networking.OnReceiveMessage` et choisit l’action à exécuter d’après le premier octet du message. `CommsExample.DoStuff()` diffuse `MSG_NETWORK_EVENT_STUFF`. À la réception, `NetworkEventStuff()` modifie `other.publicBoolean`, appelle `other.RunMethod()` et envoie `MSG_DO_OWNER_STUFF` au joueur qui fait autorité. CVR ne définit pas de propriétaire par objet et `Networking.GetInstanceOwner()` ne renvoie aucun joueur réel dans la version actuelle du jeu. `GetAuthority()` choisit donc le joueur qui a le plus petit identifiant réseau parmi ceux renvoyés par `Player.GetAllPlayers()`. Tous les clients choisissent ainsi le même joueur (voir [Réseau](/wasm/networking#authority-patterns)).

La gestion explicite des messages demande plus de code qu’en Udon. Comme la réflexion est désactivée par défaut dans le module, votre code associe chaque marqueur à une méthode sans rechercher celle-ci par son nom. Écrivez les messages avec `BufferWriter` et lisez-les avec `BufferReader`.

Le code source se trouve dans [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).
