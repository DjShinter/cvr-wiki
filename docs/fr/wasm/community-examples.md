---
title: Exemples de la communauté
description: Projets WASM de la communauté CVR, avec les techniques qu’ils illustrent et les adaptations nécessaires à leur compilation avec le CCK actuel.
tags: [wasm, examples, community]
sourceHash: "f3eb3259a961"
---

Ces projets WASM, partagés par des créateurs de la communauté de test de CVR, illustrent différentes façons d’utiliser les scripts en jeu. Chaque exemple présente les techniques employées et les appels à adapter pour le CCK actuel, 4.0.3-Preview.2-WASM.

Les mêmes changements affectent la plupart des anciens scripts. Les propriétés ont cédé la place à des méthodes (l’accès à `Player.Username` devient un appel à `GetUsername()`), tandis que `BufferReaderWriter` a été scindé en `BufferWriter` et `BufferReader`. Les méthodes de déplacement du joueur local relèvent désormais de `LocalPlayer.CharacterController`.

## Appels d’API à mettre à jour [#api-moves-to-check]

| Ancien appel | Appel actuel |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` ou `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | Les mêmes méthodes sur `LocalPlayer.CharacterController` (`SetPosition` prend un indicateur `updateGround`) |

L’accès à `LocalPlayer.PlayerObject` et les appels à `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` et `Respawn()` se font toujours directement sur `LocalPlayer`.

## GB Emulator [#gb-emulator]

| Champ | Valeur |
| --- | --- |
| Identifiant du monde | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Code source | https://github.com/NotAKidoS/chilloutvr-gameboy |
| Dossier des ROM | `%LOCALAPPDATA%/ChilloutVR/LocalStorage/acebfff3-ec94-4d05-bdc0-cd3e72b6eee4/` |
| Utilisation | Déposez les fichiers `.gb` dans le dossier ci-dessus. En jeu, appuyez sur `Insert` pour passer à la ROM détectée suivante. |

Cet émulateur Game Boy complet s’exécute dans des scripts WASM. Il émule le processeur et le rendu du PPU, gère le mapper MBC3 et associe les commandes de la manette à celles de la console. L’ensemble donne une idée de ce que peut prendre en charge l’environnement d’exécution.

Le script recense les ROM avec `FileStorage.GetFiles()`, puis lit le contenu brut des fichiers. Seuls les mondes qui disposent de l’autorisation `FileStorageReadRawFiles` peuvent effectuer cette lecture. À chaque image, le script émule le processeur dans `Update` en respectant le budget de calcul par appel associé à l’interruption par époque (50 ms pour les VM des mondes dans la version actuelle du jeu). Il restitue l’affichage LCD dans une `Texture2D`.

L’émulateur mesure le temps avec `System.Diagnostics.Stopwatch`. Le validateur classe l’espace de noms `System.Diagnostics` parmi les espaces de noms interdits à cause de `Process`. Comme `Stopwatch` sert uniquement de chronomètre, l’avertissement peut être considéré comme un faux positif lorsque le script n’utilise aucun autre type de cet espace de noms.

Avant la compilation, vérifiez les appels à l’aide du tableau ci-dessus. Le monde doit demander les autorisations `FileStorageApiAllowed` et `FileStorageReadRawFiles` et les obtenir. Le nom du dossier `Assets/test_UdonProgramSources/` dans le dépôt remonte au portage Udon (VRChat) dont sont issus les scripts.

## Optime GBA [#optime-gba]

Code source du portage sur GitHub : https://github.com/Exterrata/CVROptimeGBA

Ce portage de l’émulateur Optime GBA contient un dossier `Proxies/` qui lui est propre. Il réunit un `WasmBehaviour` écrit à la main, l’attribut `ExternallyVisibleAttribute` et des adaptateurs de types (`Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop`, `World`), tous écrits avant que le CCK fournisse ses propres implémentations vides.

Dans le fichier `Proxies/WasmBehaviour.cs` fourni avec le projet, les appels à `TriggerScriptEvent` sont transmis par réflexion à l’exécution, ce qui exige le réglage `CCKWasmProjectDescriptor.enableReflection = true` et augmente sensiblement la taille du module compilé `.wasm`.

Pour adapter le projet au CCK actuel, supprimez `Proxies/` et confiez la transmission de ces appels au générateur de code source et aux implémentations vides du CCK. Le module ainsi compilé est plus petit et la réflexion peut rester désactivée. Remplacez l’adaptateur `BufferReadWriter` par `BufferWriter` et `BufferReader`, puis les accès aux propriétés dans le code de l’émulateur, comme `player.Username`, par des appels aux méthodes `Get*()`.

Cette version du projet est antérieure à ces changements d’API et ne peut être compilée correctement avec le CCK actuel qu’après ces adaptations.

## Example Gimmicks World [#example-gimmicks-world]

| Champ | Valeur |
| --- | --- |
| Identifiant du monde | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Paquet source | `WasmExamplesWorld.unitypackage` (nécessite ProBuilder, TextMeshPro et le dernier CCK WASM) |

Ce monde consigne les événements `join`, `leave` et `respawn` des joueurs et propose un chat textuel en réseau. Il comporte une zone de destruction qui soulève les props, les fait tourner, puis les rétrécit avant d’appeler `Prop.Destroy()`. Il montre aussi comment afficher un clone du joueur local avec un effet de miroir ou placer un monde miniature à l’intérieur du monde principal, avec une caméra qui compense la différence d’échelle. Quelques techniques simples de journalisation complètent l’exemple.

Sur les sept scripts du paquet, quatre nécessitent de légères adaptations au CCK actuel.

### Scripts du paquet [#scripts-in-the-package]

| Script | État | Notes |
| --- | --- | --- |
| `CameraDepthHelper.cs` | Compatible | Comportement vide qui sert de marqueur. |
| `NetworkManager.cs` | À corriger | Remplacez `sender.Username` par `sender.GetUsername()`, qui ne demande aucune autorisation. Seule `GetUserId()` exige `AccessUserIdentity`. |
| `PlayerClone.cs` | À corriger | `LocalPlayer.GetPosition()` et `GetRotation()` passent dans `LocalPlayer.CharacterController`. `GetPlaySpaceScale()` reste au même endroit. |
| `PropDestroyer.cs` | À corriger | Remplacez `prop.RootTransform` par `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | Compatible, avec un avertissement | `System.IO.Path.GetFileNameWithoutExtension(filePath)` manipule seulement une chaîne de caractères. Le validateur signale quand même `System.IO.Path` comme interdit. Une petite fonction utilitaire avec `LastIndexOf` suffit à éliminer l’avertissement. |
| `SmallWorld.cs` | Compatible | Utilise déjà `GetPlaySpaceScale()`. |
| `TextWall.cs` | À corriger | Remplacez `player.Username` dans les quatre méthodes `AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage` et `AddPlayerRespawnedMessage` par `player.GetUsername()`. |

### Adaptations au CCK actuel [#required-edits-for-current-cck]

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

L’extrait de `PlayerClone.cs` illustre la forme des appels, même si les noms de variables peuvent différer dans le paquet. Si un script utilise aussi `BufferReaderWriter` pour préparer des messages réseau, appliquez les changements indiqués pour les tampons dans le premier tableau.

### Vérification dans le validateur de scripts [#cross-reference-against-the-sandbox-validator]

Lorsque le fichier `TextWall.cs` est soumis tel quel au [validateur de scripts](validator.mdx), celui-ci affiche quatre fois le diagnostic `` `Player.Username` not found `` et propose `GetUsername` comme correspondance la plus proche. Il affiche aussi le message d’information `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`, qui reste le seul message après correction.

## Liste d’autorisation simple [#simple-whitelist]

Ce modèle conditionne l’accès à un GameObject ou l’exécution d’une fonction de rappel à la présence de l’identifiant du joueur dans une liste. Il peut servir à distribuer des objets de récompense, à afficher une interface d’administration ou à réserver des panneaux de débogage aux développeurs.

### Extrait d’origine (obsolète) [#original-snippet-outdated]

Dans l’extrait publié à l’origine, l’accès à l’ancienne propriété `Player.UserId` empêche la compilation avec le CCK actuel.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

L’accès à l’identifiant passe désormais par la méthode `GetUserId()`, qui exige toujours l’autorisation de monde `AccessUserIdentity`. Tant que cette autorisation n’a pas été accordée, le jeu renvoie un GUID entièrement composé de zéros (`00000000-0000-0000-0000-000000000000`). Le monde doit donc d’abord demander l’autorisation pour lire l’identifiant réel.

### Version corrigée (CCK actuel) [#fixed-version-current-cck]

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

Dans la version corrigée, la propriété `UserId` laisse place à la méthode `GetUserId()`. Un seul appel à `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` suffit pour demander l’autorisation. Une fois celle-ci accordée, `GetUserId()` renvoie l’identifiant réel, là où l’appel renvoyait jusque-là le GUID composé de zéros. Dès que le joueur accepte la demande, `OnWorldPermissionsChanged()` relance la vérification. En cas de refus, le joueur reste non autorisé, sans message. Les contrôles des valeurs nulles, vides ou égales au GUID composé de zéros mettent fin à la vérification sans multiplier les messages dans le journal.

### Utilisation par un autre script [#consuming-from-another-script]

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

Comme `Whitelist.IsWhitelisted` conserve le résultat de la première vérification, les autres scripts peuvent consulter cette valeur sans passer par les liaisons à chaque image.

## Autorisations d’accès à l’identité [#permissions-reminder]

Parmi les exemples qui lisent l’identité du joueur, seule la liste d’autorisation doit demander l’accès. Dans Example Gimmicks World, `NetworkManager` et `TextWall` appellent `GetUsername()` sans autorisation particulière. La liste d’autorisation, elle, appelle `GetUserId()`, qui renvoie un GUID composé de zéros tant que l’autorisation `AccessUserIdentity` n’a pas été accordée. Le monde doit donc la demander. La page [Autorisations de monde](world-permissions.md) décrit toutes les étapes, de la demande à l’approbation.

## Ressources complémentaires [#related]

Collez l’un des scripts ci-dessus dans le [validateur de scripts](validator.mdx) pour connaître les erreurs qu’il signale avec le CCK actuel. La page [Conventions de l’API](api-conventions.md) explique pourquoi les propriétés ont cédé la place aux méthodes `Get*()`, et l’[historique des modifications du CCK](changelog/index.md) indique à quelle version remonte chaque changement d’API. La page [Événements](events.md) présente les événements de joueur, de prop et de réseau utilisés dans ces exemples.
