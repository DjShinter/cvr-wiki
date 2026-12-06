---
title: Exemples UdonSharp portés vers WASM
description: "Six exemples courts tirés de la documentation UdonSharp de VRChat, avec leurs portages vers CVR WASM, du cube en rotation à la communication entre comportements."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cc8a3dd4f421"
---

Ces six extraits UdonSharp comptent parmi les premiers exemples que rencontrent les créateurs qui apprennent à écrire des scripts pour les mondes VRChat. Chaque exemple est accompagné de son portage vers CVR WASM et d’une explication des adaptations.

## 1. Cube en rotation [#1-spinning-cube]

Le cube tourne autour de l’axe Y à 90°/s. C’est le plus simple des six portages, puisque seule la classe de base change. Le code UdonSharp d’origine figure ci-dessous.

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

La version CVR WASM reprend la même logique.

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

La classe de base `UdonSharpBehaviour` cède la place à `WasmBehaviour`. Déclarez la classe `partial`, car le générateur de liaisons en produit l’autre partie.

Le fichier [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs) contient le portage complet.

## 2. Paramètres du joueur [#2-player-settings]

Le portage est désormais presque direct. Dans VRChat, les scripts de monde règlent l’impulsion du saut, la vitesse de marche, la vitesse de course et la gravité à l’aide des méthodes `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` et `SetGravityStrength` de `VRCPlayerApi`. CVR donne accès au contrôleur du personnage local par `LocalPlayer.CharacterController`, qui expose `SetJumpImpulse`, `SetMaxWalkSpeed` et `SetOverrideGravity`, sans méthode dédiée à la vitesse de course. Le portage réinitialise aussi le contrôleur dans `OnDestroy`. Les appels UdonSharp servent de référence.

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

Le portage ci-dessous donne l’équivalent le plus proche en CVR WASM.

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

La méthode `SetOverrideGravity` reçoit le mode d’alignement sous forme d’un `int`. Dans le jeu, `GravitySystem.PlayerAlignmentMode` définit les valeurs `Auto` (0), `Disabled` (1), `Instantly` (2) et `Custom` (3).

Le fichier [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs) contient le portage complet.

## 3. Interaction [#3-interact]

La version UdonSharp désactive le GameObject au clic.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

En CVR WASM, la désactivation passe par la méthode ci-dessous.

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

CVR ne fournit aucune méthode `Interact()` à redéfinir. Ajoutez à l’objet un composant `CVRInteractable` du CCK, puis configurez une action `OnInteractDown` avec une opération `MethodCall` dont le UnityEvent cible `OnInteracted`. Déclarez cette méthode `public` et ajoutez-lui l’attribut `[ExternallyVisible]`. La page [Redirection des événements Unity](../../unity-events-rewiring.md) décrit comment les appels persistants atteignent le module invité WASM.

Le fichier [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs) contient le portage complet.

## 4. Téléportation du joueur [#4-teleport-player]

Un clic téléporte le joueur local vers le Transform cible, qui fournit la position et l’orientation d’arrivée. Le code ci-dessous montre l’appel en UdonSharp.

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

La version CVR WASM fait appel au contrôleur du personnage local.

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

L’appel à `Networking.LocalPlayer.TeleportTo(...)` est remplacé par `LocalPlayer.CharacterController.TeleportTo(...)`, qui ne prend aucun argument définissant le mode d’orientation à l’arrivée. Les options de CVR permettent de choisir si le déplacement doit être interpolé, si le joueur doit être recalé au sol et si sa vitesse actuelle doit être conservée. Faites passer l’appel par un composant `CVRInteractable`, comme dans l’exemple d’interaction.

Le fichier [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs) contient le portage complet.

## 5. Liste des joueurs [#5-get-players]

L’exemple UdonSharp dresse la liste de tous les joueurs présents dans l’instance.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

Le portage CVR WASM récupère cette liste avec l’appel ci-dessous.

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

Les deux API diffèrent par la façon d’obtenir le tableau, de lire le nom des joueurs et de traiter les entrées vides.

| UdonSharp | CVR WASM |
| --- | --- |
| Le code appelant alloue un tableau dimensionné pour le nombre maximal de joueurs | `Player.GetAllPlayers()` renvoie un nouveau `Player[]` de la taille requise |
| Propriété `.displayName` | Méthode `.GetUsername()` |
| Le code ignore lui-même les entrées nulles | Le tableau ne contient aucune entrée vide. Un test de nullité reste peu coûteux |

Pour obtenir uniquement les autres joueurs, utilisez `Player.GetRemotePlayers()`.

Le fichier [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs) contient le portage complet.

## 6. Communication entre comportements [#6-cross-behaviour-communication]

L’exemple Udon présente quatre opérations. Il montre comment lire un champ d’un autre comportement et appeler une de ses méthodes, puis comment diffuser un événement à tous les joueurs ou cibler le propriétaire. Dans CVR, le script choisit le joueur qui fait autorité. Les deux premières opérations s’expriment directement en C#, tandis que les deux dernières nécessitent des envois explicites sur le réseau.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (accès direct au champ, puisque les deux comportements se trouvent dans le même module WASM) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` et un marqueur sur un octet |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

Le portage regroupe les comportements `CommsExample` et `AnotherExample` dans un même fichier. Chacun s’abonne à `Networking.OnReceiveMessage` et lit le premier octet du message, qui sert de marqueur et détermine la méthode à appeler. Lorsque `CommsExample.DoStuff()` diffuse `MSG_NETWORK_EVENT_STUFF`, la méthode `NetworkEventStuff()` traite le message à la réception. Elle modifie `other.publicBoolean`, appelle `other.RunMethod()` et envoie `MSG_DO_OWNER_STUFF` au joueur qui fait autorité. Comme CVR ne définit pas de propriétaire pour chaque objet et que `Networking.GetInstanceOwner()` ne renvoie aucun joueur réel dans le build actuel du jeu, `GetAuthority()` choisit, parmi les joueurs renvoyés par `Player.GetAllPlayers()`, celui dont l’identifiant réseau est le plus bas. Tous les clients désignent ainsi le même joueur, selon le modèle de la page [Réseau](/wasm/networking#authority-patterns).

En l’absence de réflexion par défaut dans le module, le code de réception doit associer lui-même l’octet marqueur à la méthode à appeler. Cette correspondance explicite prend nécessairement plus de code que la recherche par nom en Udon. Les messages sont écrits avec `BufferWriter` et lus avec `BufferReader`.

Le fichier [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs) contient le portage complet.
