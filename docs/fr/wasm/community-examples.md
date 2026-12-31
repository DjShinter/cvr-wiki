---
title: Exemples de la communauté
description: Projets WASM partagés par les créateurs de CVR, techniques illustrées et modifications nécessaires à leur compilation avec le CCK actuel.
tags: [wasm, examples, community]
sourceHash: "452207720110"
---

Ces projets WASM proviennent de la communauté de test de CVR. Pour chacun, cette page présente les techniques employées et les appels à mettre à jour pour le CCK actuel, 4.0.3-Preview.2-WASM. La plupart des anciens scripts se heurtent aux mêmes incompatibilités. Les propriétés sont devenues des méthodes (l’accès à `Player.Username` passe désormais par `GetUsername()`), `BufferReaderWriter` a été scindé en `BufferWriter` et `BufferReader`, et la gestion des déplacements du joueur local relève désormais de `LocalPlayer.CharacterController`.

## Appels d’API à vérifier [#api-moves-to-check]

| Ancien appel | Appel actuel |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` ou `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | Mêmes méthodes sur `LocalPlayer.CharacterController` (`SetPosition` prend un indicateur `updateGround`) |

Les membres `LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` et `Respawn()` restent accessibles sur `LocalPlayer`.

## GB Emulator [#gb-emulator]

| Champ | Valeur |
| --- | --- |
| Identifiant du monde | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Code source | https://github.com/NotAKidoS/chilloutvr-gameboy |
| Dossier des ROM | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\LocalStorage\` dans la version actuelle du jeu. Le bouton Open Storage Folder sur la page des autorisations du monde ouvre ce dossier. |
| Utilisation | Placez les fichiers `.gb` dans le dossier indiqué. En jeu, appuyez sur `Insert` pour passer à la ROM détectée suivante. |

Cet émulateur Game Boy complet fonctionne à l’aide de scripts WASM. Il simule le processeur, assure le rendu du PPU, prend en charge le mapper MBC3 et associe les commandes de la manette à celles de la console. Il donne une idée des capacités de l’environnement d’exécution.

Le script recense les ROM avec `FileStorage.GetFiles()` et les lit en tant que fichiers personnels du joueur. Cette opération est réservée aux mondes et nécessite l’autorisation Read User Files (`FileStorageReadRawFiles`). Le processeur est émulé à chaque image dans `Update`, dans la limite du budget de temps des mondes, soit au plus 200 ms par appel et environ 200 ms par seconde (voir [Limites](limits.md#compute-budget)). L’affichage LCD est dessiné dans une `Texture2D`.

Pour mesurer le temps, l’émulateur utilise `System.Diagnostics.Stopwatch`, dont l’utilisation dans un script fonctionne à la compilation et à l’exécution. Le validateur signale toutefois `using System.Diagnostics;` avec l’erreur `CVR0002`, ce qui entraîne un échec de la validation. Écrivez `System.Diagnostics.Stopwatch` en toutes lettres et omettez la directive `using`. Le validateur ne signale alors plus rien à ce sujet.

Avant la compilation, vérifiez les appels à l’aide du tableau précédent. Le monde doit demander et obtenir les autorisations `FileStorageApiAllowed` et `FileStorageReadRawFiles`. Le nom du dossier `Assets/test_UdonProgramSources/` est un vestige de l’histoire du dépôt, les scripts ayant été adaptés à partir d’un ancien portage Udon (VRChat).

## Optime GBA [#optime-gba]

Code source : https://github.com/Exterrata/CVROptimeGBA

Ce portage de l’émulateur Optime GBA fournit son propre dossier `Proxies/`, qui contient un `WasmBehaviour` écrit à la main, un attribut `ExternallyVisibleAttribute` et des adaptateurs de types (`Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop`, `World`). Tous ces éléments datent d’avant l’ajout des implémentations vides au CCK.

Le fichier `Proxies/WasmBehaviour.cs` fourni transmet les appels à `TriggerScriptEvent` par réflexion à l’exécution. Il requiert donc le réglage `CCKWasmProjectDescriptor.enableReflection = true`, ce qui augmente considérablement la taille du module compilé `.wasm`.

Pour adapter le projet au CCK actuel, supprimez `Proxies/` et laissez le générateur de code source et les implémentations vides du CCK transmettre les appels. Le module devient plus petit et la réflexion peut rester désactivée. Remplacez l’adaptateur `BufferReadWriter` par `BufferWriter` et `BufferReader`, puis les accès aux propriétés dans le code de l’émulateur (`player.Username`, par exemple) par des appels aux méthodes `Get*()`.

Cette ancienne version du projet nécessite cette refonte pour pouvoir être compilée correctement avec le CCK actuel.

## Example Gimmicks World [#example-gimmicks-world]

| Champ | Valeur |
| --- | --- |
| Identifiant du monde | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Paquet source | `WasmExamplesWorld.unitypackage` (nécessite ProBuilder, TextMeshPro et le CCK WASM le plus récent) |

Ce monde consigne les événements `join`, `leave` et `respawn` des joueurs et propose un chat textuel en réseau. Il comporte également une zone de destruction qui soulève, fait tourner et rétrécit un prop avant d’appeler `Prop.Destroy()`, un clone qui restitue l’image du joueur local comme dans un miroir, un monde miniature intégré au monde principal avec une caméra qui compense la différence d’échelle, ainsi que quelques techniques simples de journalisation.

Quatre des sept scripts du paquet nécessitent de petites modifications pour fonctionner avec le CCK actuel.

### Scripts du paquet [#scripts-in-the-package]

| Script | État | Notes |
| --- | --- | --- |
| `CameraDepthHelper.cs` | Compatible | Comportement vide servant de marqueur, sans code susceptible de poser problème. |
| `NetworkManager.cs` | À corriger | Remplacez `sender.Username` par `sender.GetUsername()`, qui ne requiert aucune autorisation. Seule `GetUserId()` nécessite `AccessUserIdentity`. |
| `PlayerClone.cs` | À corriger | `LocalPlayer.GetPosition()` et `GetRotation()` sont désormais sur `LocalPlayer.CharacterController`. Aucun changement pour `GetPlaySpaceScale()`. |
| `PropDestroyer.cs` | À corriger | Remplacez `prop.RootTransform` par `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | Compatible, avec une erreur de validation | `System.IO.Path.GetFileNameWithoutExtension(filePath)` travaille uniquement sur la chaîne de caractères et se compile sans problème, mais le validateur signale `System.IO.Path` avec l’erreur `CVR0003`. Une petite fonction utilitaire utilisant `LastIndexOf` à la place suffit à éliminer cette erreur. |
| `SmallWorld.cs` | Compatible | Utilise déjà `GetPlaySpaceScale()`. |
| `TextWall.cs` | À corriger | `player.Username` apparaît à quatre endroits (`AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage`, `AddPlayerRespawnedMessage`). Remplacez chaque occurrence par `player.GetUsername()`. |

### Modifications nécessaires pour le CCK actuel [#required-edits-for-current-cck]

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

Les lignes de `PlayerClone.cs` illustrent la forme des appels. Les noms de variables dans le paquet peuvent différer. Si un script prépare également des messages réseau avec `BufferReaderWriter`, appliquez les changements relatifs aux tampons indiqués dans le premier tableau de cette page.

### Vérification dans le validateur de scripts en bac à sable [#cross-reference-against-the-sandbox-validator]

Le fichier `TextWall.cs` soumis sans modification au [validateur de scripts](validator.mdx) échoue à la compilation avec l’erreur `CS1061` ('Player' does not contain a definition for 'Username') pour chacune des quatre occurrences. Le validateur affiche également la ligne d’information `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`. Après correction, seule cette ligne d’information sur les événements subsiste.

## Liste d’autorisation simple [#simple-whitelist]

Ce modèle permet de conditionner l’activation d’un GameObject ou l’exécution d’une fonction de rappel à la présence de l’identifiant utilisateur du joueur dans une liste, par exemple pour des équipements de récompense, des interfaces d’administration superposées ou des panneaux de débogage réservés aux développeurs.

### Extrait d’origine (obsolète) [#original-snippet-outdated]

L’extrait publié à l’origine utilise l’ancienne propriété `Player.UserId`, qui empêche la compilation avec le CCK actuel.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

La propriété a été remplacée par `GetUserId()`, qui dépend toujours de l’autorisation de monde `AccessUserIdentity`. Sans cette autorisation, le jeu renvoie un GUID composé uniquement de zéros (`00000000-0000-0000-0000-000000000000`) à la place de l’identifiant réel. Le monde doit donc commencer par demander cette autorisation.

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
    private bool _checkNextFrame;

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
        // Right after the player presses Apply, GetUserId() still answers with the
        // previous choice, so run the check on the next frame.
        if (WorldPermissions.CurrentPermissions.AccessUserIdentity) _checkNextFrame = true;
    }

    private void Update()
    {
        if (!_checkNextFrame) return;
        _checkNextFrame = false;
        WhitelistCheck();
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

Par rapport à l’extrait d’origine, `UserId` devient la méthode `GetUserId()`. Un seul appel à `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` permet à `GetUserId()` de renvoyer l’identifiant réel au lieu du GUID composé de zéros, une fois l’autorisation accordée. Lorsque le joueur accepte la demande, `OnWorldPermissionsChanged()` programme la vérification pour l’image suivante. En effet, pendant cet appel, `GetUserId()` renvoie encore le résultat du choix précédent. Si le joueur refuse, il reste exclu de la liste d’autorisation sans qu’un message s’affiche. Les contrôles des valeurs nulles, vides ou composées uniquement de zéros interrompent la vérification sans multiplier les messages dans le journal.

### Utilisation depuis un autre script [#consuming-from-another-script]

```csharp
using UnityEngine;
using WasmScripting;

// World script. Shows the admin UI once the Whitelist has confirmed the local player.
public partial class AdminPanel : WasmBehaviour
{
    public Whitelist whitelist;
    public GameObject adminUi;

    private bool _shown;

    private void Update()
    {
        // The answer can arrive well after Start (the player may still be looking at
        // the permission prompt), so keep checking the cached flag until it is true.
        if (_shown || whitelist == null || !whitelist.IsWhitelisted) return;
        _shown = true;
        if (adminUi != null) adminUi.SetActive(true);
    }
}
```

`Whitelist.IsWhitelisted` conserve le résultat. Les autres scripts peuvent donc consulter cette valeur à chaque image à moindre coût jusqu’à ce que la réponse arrive.

## Rappel sur les autorisations [#permissions-reminder]

Seul le modèle de liste d’autorisation nécessite une autorisation. Dans Example Gimmicks World, `NetworkManager` et `TextWall` appellent `GetUsername()`, qui fonctionne sans autorisation. La liste d’autorisation utilise `GetUserId()`, qui requiert `AccessUserIdentity`. Sans cette autorisation, le jeu renvoie le GUID composé de zéros. Le monde doit donc demander l’autorisation correspondante. La page [Autorisations de monde](world-permissions.md) décrit ce qui s’affiche pour le joueur, les réponses partielles et la manière de tester à nouveau la demande.

## Ressources complémentaires [#related]

Collez l’un des scripts précédents dans le [validateur de scripts](validator.mdx) pour voir quelles erreurs il produit avec le CCK actuel. La page [Conventions de l’API](api-conventions.md) explique pourquoi les propriétés sont devenues des méthodes `Get*()`. L’[historique des modifications du CCK](changelog/index.md) indique à quelle version remonte chaque changement d’API, et la page [Événements](events.md) décrit les événements de joueur, de prop et de réseau utilisés dans ces exemples.
