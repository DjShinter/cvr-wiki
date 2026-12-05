---
title: Exemples de la communauté
description: Projets WASM partagés par les créateurs de CVR, ce qu’ils illustrent et les retouches nécessaires pour les compiler avec le CCK actuel.
tags: [wasm, examples, community]
sourceHash: "f3eb3259a961"
---

Ces projets WASM ont été partagés par des créateurs de la communauté de test de CVR. Vous trouverez pour chacun ce qu’il montre et les appels à mettre à jour pour le CCK actuel, 4.0.3-Preview.2-WASM. La plupart des anciens scripts rencontrent les mêmes incompatibilités. Les membres exposés comme propriétés sont devenus des méthodes (`Player.Username` est devenu `GetUsername()`), `BufferReaderWriter` a été scindé en `BufferWriter` et `BufferReader`, et le déplacement du joueur local passe par `LocalPlayer.CharacterController`.

## Changements d’API à vérifier

| Ancien appel | Appel actuel |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` ou `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | Les mêmes méthodes sur `LocalPlayer.CharacterController` (`SetPosition` prend un indicateur `updateGround`) |

`LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` et `Respawn()` restent sur `LocalPlayer`.

## GB Emulator

| Champ | Valeur |
| --- | --- |
| Identifiant du monde | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Code source | https://github.com/NotAKidoS/chilloutvr-gameboy |
| Dossier des ROM | `%LOCALAPPDATA%/ChilloutVR/LocalStorage/acebfff3-ec94-4d05-bdc0-cd3e72b6eee4/` |
| Utilisation | Déposez les fichiers `.gb` dans le dossier ci-dessus. En jeu, appuyez sur `Insert` pour passer à la ROM détectée suivante. |

Cet émulateur Game Boy tourne entièrement dans des scripts WASM. Il émule le processeur, assure le rendu du PPU, gère le mapper MBC3 et prend en charge les commandes de la manette. Il donne une idée de ce que vous pouvez faire tourner dans cet environnement d’exécution.

Le script repère les ROM avec `FileStorage.GetFiles()` et lit directement le contenu brut des fichiers. Cette lecture est réservée aux mondes et exige l’autorisation `FileStorageReadRawFiles`. Le processeur est émulé à chaque image dans `Update`, dans la limite du budget de temps par appel associé à l’interruption par époque (50 ms pour les VM de monde dans la version actuelle du jeu). L’affichage LCD est dessiné dans une `Texture2D`.

L’émulateur mesure le temps avec `System.Diagnostics.Stopwatch`. Le validateur signale l’espace de noms `System.Diagnostics` à cause de `Process`. Comme `Stopwatch` est un simple chronomètre, vous pouvez considérer cet avertissement comme un faux positif si vous utilisez uniquement Stopwatch.

Avant de compiler, vérifiez les changements d’API ci-dessus. Le monde doit demander et obtenir `FileStorageApiAllowed` et `FileStorageReadRawFiles`. Le nom du dossier `Assets/test_UdonProgramSources/` dans le dépôt vient d’un ancien portage Udon (VRChat) dont les scripts ont été adaptés.

## Optime GBA

Le code source est disponible sur https://github.com/Exterrata/CVROptimeGBA

Ce portage de l’émulateur Optime GBA fournit son propre dossier `Proxies/`. Il contient un `WasmBehaviour` écrit à la main, un `ExternallyVisibleAttribute` et des adaptateurs de types (`Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop`, `World`). Tous datent d’avant les types à implémentation vide fournis par le CCK.

Le fichier `Proxies/WasmBehaviour.cs` distribue les appels à `TriggerScriptEvent` par réflexion à l’exécution. Il nécessite donc `CCKWasmProjectDescriptor.enableReflection = true`, ce qui augmente fortement la taille du fichier compilé `.wasm`.

Si vous adaptez le projet au CCK actuel, supprimez `Proxies/` et laissez le générateur de code source et les implémentations vides du CCK distribuer les appels. Vous obtiendrez un module plus petit et pourrez laisser la réflexion désactivée. Remplacez l’adaptateur `BufferReadWriter` par `BufferWriter` et `BufferReader`. Remplacez aussi les accès aux propriétés dans le code de l’émulateur, comme `player.Username`, par les méthodes `Get*()`.

Cette version du projet est ancienne. Appliquez cette refonte pour la compiler avec le CCK actuel.

## Example Gimmicks World

| Champ | Valeur |
| --- | --- |
| Identifiant du monde | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Paquet source | `WasmExamplesWorld.unitypackage` (nécessite ProBuilder, TextMeshPro et le dernier CCK WASM) |

Ce monde consigne les événements `join`, `leave` et `respawn` des joueurs et propose un chat textuel en réseau. Il contient aussi une zone de destruction qui soulève les props, les fait tourner et les rétrécit avant d’appeler `Prop.Destroy()`. Vous y trouverez un clone qui affiche le joueur local comme dans un miroir, un monde miniature avec une caméra qui compense la différence d’échelle, et quelques astuces de journalisation.

Quatre des sept scripts du paquet demandent de petites retouches pour le CCK actuel.

### Scripts du paquet

| Script | État | Notes |
| --- | --- | --- |
| `CameraDepthHelper.cs` | Compatible | Comportement vide qui sert de marqueur. |
| `NetworkManager.cs` | À corriger | Remplacez `sender.Username` par `sender.GetUsername()`, qui ne demande aucune autorisation. Seule `GetUserId()` exige `AccessUserIdentity`. |
| `PlayerClone.cs` | À corriger | `LocalPlayer.GetPosition()` et `GetRotation()` passent dans `LocalPlayer.CharacterController`. `GetPlaySpaceScale()` reste au même endroit. |
| `PropDestroyer.cs` | À corriger | Remplacez `prop.RootTransform` par `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | Compatible, avec un avertissement | `System.IO.Path.GetFileNameWithoutExtension(filePath)` manipule seulement une chaîne de caractères. Le validateur signale quand même `System.IO.Path` comme interdit. Une petite fonction utilitaire avec `LastIndexOf` suffit à éliminer l’avertissement. |
| `SmallWorld.cs` | Compatible | Utilise déjà `GetPlaySpaceScale()`. |
| `TextWall.cs` | À corriger | Remplacez `player.Username` dans les quatre méthodes `AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage` et `AddPlayerRespawnedMessage` par `player.GetUsername()`. |

### Retouches nécessaires pour le CCK actuel

```csharp
// NetworkManager.cs
-  SimpleLogger.Info($"Received message from {sender.Username}: {message.Length} bytes");
+  SimpleLogger.Info($"Received message from {sender.GetUsername()}: {message.Length} bytes");
```

```csharp
// PropDestroyer.cs
-  Transform rootTransform = prop.RootTransform;
+  Transform rootTransform = prop.GetRootTransform();
```

```csharp
// TextWall.cs — apply to every Username reference
-  InternalAddMessage($"\n<color=#4ECDC4><b>{player.Username}</b></color> {text}");
+  InternalAddMessage($"\n<color=#4ECDC4><b>{player.GetUsername()}</b></color> {text}");
```

```csharp
// PlayerClone.cs
-  Vector3 position = LocalPlayer.GetPosition();
-  Quaternion rotation = LocalPlayer.GetRotation();
+  Vector3 position = LocalPlayer.CharacterController.GetPosition();
+  Quaternion rotation = LocalPlayer.CharacterController.GetRotation();
```

L’extrait de `PlayerClone.cs` montre comment appeler les méthodes. Les noms de variables peuvent différer dans le paquet. Si un script prépare aussi des messages réseau avec `BufferReaderWriter`, suivez les lignes du premier tableau qui concernent les tampons.

### Vérification avec le validateur du bac à sable

Si vous collez `TextWall.cs` sans modification dans le [validateur de scripts](validator.mdx), il signale `` `Player.Username` not found `` pour les quatre occurrences, suggère `GetUsername` comme correspondance et affiche le message d’information `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`. Après correction, seul le message sur les événements s’affiche.

## Liste d’autorisation simple

Ce modèle permet de réserver un GameObject ou un rappel aux utilisateurs dont l’identifiant figure dans une liste. Vous pouvez vous en servir pour des objets de récompense, des éléments d’interface d’administration ou des panneaux de débogage réservés aux développeurs.

### Extrait d’origine (obsolète)

L’extrait publié utilisait l’ancienne propriété `Player.UserId`, qui provoque une erreur de compilation avec le CCK actuel.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

La propriété est devenue `GetUserId()` et exige toujours l’autorisation de monde `AccessUserIdentity`. Sans cette autorisation, le jeu renvoie un GUID composé de zéros (`00000000-0000-0000-0000-000000000000`). Le monde doit donc demander l’autorisation avant de lire l’identifiant réel.

### Version corrigée (CCK actuel)

```csharp
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Whitelist : WasmBehaviour
{
    [SerializeField] private string[] _whitelist;
    [SerializeField] private GameObject _rewardObject;

    public bool IsWhitelisted { get; private set; }

    private Player _localPlayer;
    private bool _permissionRequested;

    private void Start()
    {
        _localPlayer = LocalPlayer.PlayerObject;

        // GetUserId() requires AccessUserIdentity. Request it once, then re-check on change.
        if (!WorldPermissions.CurrentPermissions.AccessUserIdentity && !_permissionRequested)
        {
            WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true });
            _permissionRequested = true;
            return;
        }

        WhitelistCheck();
    }

    public void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.AccessUserIdentity) WhitelistCheck();
    }

    private void WhitelistCheck()
    {
        if (_localPlayer == null) { Debug.LogError("Whitelist: _localPlayer null"); return; }
        if (_whitelist == null || _whitelist.Length == 0) return;

        // Without AccessUserIdentity the game returns an all-zero GUID.
        string userId = _localPlayer.GetUserId();
        if (string.IsNullOrEmpty(userId) || userId == "00000000-0000-0000-0000-000000000000") return;

        foreach (string entry in _whitelist)
        {
            if (entry == userId)
            {
                IsWhitelisted = true;
                RewardPlayer();
                return;
            }
        }
        IsWhitelisted = false;
    }

    private void RewardPlayer()
    {
        if (_rewardObject != null) _rewardObject.SetActive(true);
    }
}
```

`UserId` est devenu la méthode `GetUserId()`. Un seul appel à `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` demande l’autorisation pour que `GetUserId()` renvoie l’identifiant réel au lieu du GUID composé de zéros. `OnWorldPermissionsChanged()` relance la vérification dès que l’utilisateur accepte la demande. S’il la refuse, l’utilisateur reste exclu de la liste sans message. Une valeur nulle, vide ou égale au GUID composé de zéros interrompt la vérification sans saturer le journal.

### Utilisation depuis un autre script

```csharp
public partial class AdminPanel : WasmBehaviour
{
    public Whitelist whitelist;

    private void Start()
    {
        if (whitelist != null && whitelist.IsWhitelisted)
            ShowAdminUi();
    }
}
```

`Whitelist.IsWhitelisted` garde en mémoire le résultat de la première vérification. Les autres scripts peuvent le lire sans appeler les liaisons à chaque image.

## Rappel sur les autorisations

Seul le modèle de liste d’autorisation a besoin d’une autorisation. Dans le monde Gimmicks, `NetworkManager` et `TextWall` appellent `GetUsername()`, accessible sans autorisation. La liste d’autorisation utilise `GetUserId()`, qui exige `AccessUserIdentity`. Sans cette autorisation, vous obtenez un GUID composé de zéros. Le monde doit donc la demander. La page [Autorisations de monde](world-permissions.md) décrit les étapes de demande et d’approbation.

## Voir aussi

Collez l’un de ces scripts dans le [validateur de scripts](validator.mdx) pour voir quelles erreurs il signale avec le CCK actuel. La page [Conventions de l’API](api-conventions.md) explique pourquoi les propriétés sont devenues des méthodes `Get*()`. L’[historique des modifications du CCK](changelog/index.md) indique quand chaque API a changé. La page [Événements](events.md) décrit les événements de joueur, de prop et de réseau utilisés dans les exemples.
