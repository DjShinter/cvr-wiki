---
title: Chaîne de compilation
description: "Compilation WASM via Build & Test ou Build & Upload : installations à la première compilation, lecture des erreurs et configurations Debug et Release."
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "6bd203f7a9c0"
---

Les scripts sont compilés à chaque compilation du monde, du prop ou de l’avatar avec le CCK, que celle-ci soit lancée avec Build & Test ou Build & Upload dans le panneau de contrôle du CCK. Cette page décrit le traitement des scripts, l’installation des outils à la première compilation, la lecture des erreurs et les réglages du composant CCK Wasm Project Descriptor.

## Déroulement de la compilation [#what-happens-when-you-build]

Le CCK travaille sur une copie du contenu. La scène conserve ainsi ses scripts et ses réglages.

1. Le CCK recense tous les composants de script du contenu, sur les objets actifs comme inactifs, ainsi que les scripts répertoriés dans le champ Included Scripts du descripteur de projet.
2. Il enregistre les valeurs définies dans la fenêtre Inspector pour chaque script (voir [Sérialisation](serialization.md)) et redirige les appels UnityEvent qui ciblent les scripts (voir [Appels de scripts depuis les événements Unity](unity-events-rewiring.md)).
3. Il installe les outils de compilation s’ils sont absents ou obsolètes.
4. Il compile ensemble tous les fichiers de script recensés dans un seul module. La barre de progression affiche « Compiling Wasm » et « Compiling Scripts ».
5. Il importe le résultat sous le nom `Assets/WasmModule.wasm` (« Importing Compiled Wasm Module ») et l’intègre au contenu.

Si le contenu ne comporte aucun script, cette compilation est ignorée. Après une compilation réussie, Build & Test lance ChilloutVR avec le contenu en local, tandis que Build & Upload passe à l’envoi.

## Première compilation [#the-first-build]

La première compilation sur un ordinateur télécharge trois outils dans un dossier CVRBuildTools. Toutes les compilations suivantes les réutilisent.

| Dossier | Contenu | Source du téléchargement |
| --- | --- | --- |
| `local-dotnet` | SDK .NET 10.0.100-preview.5.25277.114, le compilateur | `dot.net` |
| `wasi-sdk` | SDK WASI 25.0, la chaîne d’outils WebAssembly | `github.com` |
| `CCKWasmModule` | Module WASM 0.0.86 du CCK, qui fournit les API Unity et CVR utilisées à la compilation des scripts | `files.chilloutvr.net` |

Le dossier se trouve dans `%LOCALAPPDATA%\ChilloutVR\CVRBuildTools` sous Windows et dans `~/.local/share/ChilloutVR/CVRBuildTools` sous Linux. Pendant le téléchargement, la barre de progression affiche « Installing .NET SDK », « Installing WASI SDK » et « Installing CCK Wasm Module ». La première compilation télécharge également les paquets du compilateur. Le compilateur WebAssembly provient du flux Microsoft `dotnet-experimental` sur `pkgs.dev.azure.com`, et les autres paquets de `nuget.org`. La première compilation prend donc quelques minutes et nécessite une connexion Internet permettant d’accéder aux deux sources. Lorsqu’une mise à jour du CCK fixe des versions plus récentes, la compilation suivante les télécharge à nouveau. Le CCK installe ces outils uniquement dans l’éditeur sous Windows et Linux.

Si une installation échoue, la fenêtre Console affiche `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` ou `Failed to install latest CCK Wasm Module`, accompagné de la cause de l’erreur. Vérifiez que l’éditeur peut accéder aux hôtes cités plus haut, supprimez le dossier concerné dans CVRBuildTools, puis relancez la compilation. Si la première compilation échoue pendant la restauration des paquets, vérifiez aussi que l’éditeur peut accéder à `pkgs.dev.azure.com` et à `nuget.org`.

## Emplacement des erreurs de compilation [#where-build-errors-appear]

Les erreurs du compilateur apparaissent en rouge dans la fenêtre Console de Unity, à raison d’une ligne par problème, sous la forme suivante.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code 1.
```

La partie qui précède `: error` indique le fichier, la ligne et la colonne, suivis du code d’erreur et du message. La compilation s’interrompt ensuite avec une exception `WasmCompilationException`, qui reprend la sortie du compilateur, et une boîte de dialogue intitulée « Script Compilation Failed » qui indique seulement « Check logs for more info ». Remontez donc toujours jusqu’aux lignes rouges. Les avertissements en jaune n’interrompent pas la compilation.

Unity compile également les scripts, mais avec l’API Unity complète. La compilation WASM utilise à la place le module WASM du CCK, plus restreint. Du code accepté par Unity peut ainsi échouer à cette étape, le plus souvent avec les erreurs `CS0103` ou `CS0246` pour un type ou un membre absent du bac à sable. Certaines erreurs pointent vers des fichiers générés à la compilation, comme `Door.WasmBehaviour.g.cs`. Elles proviennent des déclarations du script, par exemple d’un champ `public readonly` (`CS0192`) ou d’une méthode d’événement `private` dans une classe de base (`CS0122`). La page [Erreurs de compilation et débogage](errors-and-debugging.md) décrit les codes courants. Le [Validateur de scripts](validator.mdx) signale les mêmes erreurs sans compilation dans Unity.

Si la compilation réussit mais que l’importation du module échoue, le build s’interrompt avec l’erreur `FileNotFoundException: Compiled wasm module Assets/WasmModule.wasm was not found or failed to import.`

## Configurations Debug et Release [#debug-and-release-builds]

| Configuration | Utilisation | Résultat |
| --- | --- | --- |
| Release | Build & Test et Build & Upload, sauf si Enable Debugging est activé | Un module plus petit et plus rapide. Le texte des exceptions ne contient pas de trace de la pile d’appels. |
| Debug | Lorsque Enable Debugging est activé dans le descripteur de projet, et systématiquement en mode de test du CCK dans l’éditeur | Un module plus volumineux et plus lent. Une exception consignée dans le journal par un script répertorie chacune des méthodes traversées, avec le fichier et le numéro de ligne, et reproduit l’instruction en cours d’exécution à cet endroit. |

La configuration Debug modifie un comportement observable. Toute exception levée dans un bloc `try` parvient aux clauses `catch` enveloppée dans une autre exception, dont `InnerException` contient l’exception d’origine. Une clause typée comme `catch (FormatException)` ne correspond donc jamais à l’exception en configuration Debug, et la propriété `Message` de l’enveloppe diffère du message d’origine. Interceptez `Exception` et lisez `e.GetBaseException()`, qui renvoie la même exception dans les deux configurations (voir [Exécution des scripts](architecture.md#when-your-script-throws)).

Activez Enable Debugging pendant la recherche de la cause d’une exception, puis désactivez-le avant l’envoi.

## Réflexion [#reflection]

La compilation retire les métadonnées de réflexion du module pour réduire sa taille. Les appels tels que `Type.GetType`, `GetMethod` et `Activator.CreateInstance` ne fonctionnent donc pas. L’option Enable Reflection du descripteur de projet conserve ces métadonnées, au prix d’un module beaucoup plus volumineux.

## Descripteur de projet [#project-descriptor]

Le composant CCK Wasm Project Descriptor est facultatif. Si l’un de ses réglages est nécessaire, ajoutez-le à la racine du contenu, sur l’objet qui porte le composant CVR World, CVR Spawnable ou CVR Avatar, via Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor. Il reste dans l’éditeur et ne fait pas partie du contenu envoyé.

| Champ | Utilité |
| --- | --- |
| Enable Debugging | Compile le module en configuration Debug (voir plus haut). |
| Enable Reflection | Conserve les métadonnées de réflexion dans le module. |
| Included Scripts | Fichiers de script compilés dans le module même si aucun objet du contenu ne les porte. Chaque entrée comporte une case à décocher pour la désactiver. |
| Project Defines | Symboles de compilation supplémentaires pour `#if`, avec une case à cocher pour chacun. |
| External Project Path | Dossier contenant un projet C# personnalisé à compiler à la place du projet généré (voir plus bas). |

Utilisez Included Scripts pour les classes utilitaires autres que les composants. L’ajout de classes de script personnalisées à l’exécution avec `AddComponent<T>()` lève une exception dans le build actuel du jeu. Placez donc ces scripts sur des objets. Pour ajouter rapidement des scripts, sélectionnez-les dans la fenêtre Project et choisissez Assets > ChilloutVR > Add To Wasm Project Descriptor, puis sélectionnez le contenu. Le CCK ajoute le descripteur s’il est absent.

Le CCK ne conserve que les lettres, les chiffres et les caractères de soulignement dans Project Defines. Commencez chaque symbole par une lettre ou un caractère de soulignement. Si le CCK actuel doit supprimer des caractères au début, il en supprime aussi le même nombre à la fin. Les symboles correspondant au type de contenu que la compilation ajoute automatiquement figurent dans la rubrique [Symboles de compilation](authoring.md#compile-defines).

## Chemin du projet externe [#external-project-path]

Renseignez External Project Path pour utiliser des paquets NuGet ou une organisation personnalisée du projet. Le CCK exécute alors `dotnet publish` dans ce dossier au lieu de générer un projet. Il n’ajoute pas les scripts de la scène à ce projet. La restauration utilise les réglages NuGet du projet ainsi que les deux flux ajoutés par `WasmModule.props`, `nuget.org` et le flux `dotnet-experimental` sur `pkgs.dev.azure.com`. Avant chaque compilation, le CCK écrit `UnityEventRegister.cs` dans le dossier et attend ensuite le module à l’emplacement `Assets/WasmModule.wasm` dans le projet Unity.

Le projet doit donc importer le fichier `WasmModule.props` du module WASM du CCK, conserver le nom d’assembly `WasmModule`, définir `WasmOutputPath` sur le dossier `Assets` du projet Unity, définir lui-même le symbole du type de contenu et compiler `UnityEventRegister.cs` avec exactement les classes de script utilisées par le contenu. La compilation numérote les classes de script selon leur nom. Une classe `WasmBehaviour` supplémentaire dans le projet, que le contenu n’utilise pas, conduit donc le jeu à créer les mauvais scripts.

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <WasmOutputPath>{your Unity project}/Assets/</WasmOutputPath>
    <DefineConstants>CVR_SCRIPTING_CONTEXT_WORLD</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="{your Unity project}/Assets/Scripts/World/*.cs" />
    <PackageReference Include="{package}" Version="{version}" />
  </ItemGroup>
  <Import Project="{CVRBuildTools}/CCKWasmModule/WasmModule.props" />
</Project>
```

Le bouton Generate Project demande de choisir un dossier et y écrit un fichier `WasmModule.csproj` de départ. Le chemin de sortie et l’importation sont déjà définis, la réflexion reste activée, et aucun symbole de type de contenu ni aucune liste de scripts ne sont définis. Un projet sans liste de scripts compile tous les fichiers `.cs` de son dossier, dont `UnityEventRegister.cs`.

## Verbose Wasm Build [#verbose-wasm-build]

L’onglet Settings du panneau de contrôle du CCK comporte une option Verbose Wasm Build. Lorsqu’elle est activée, chaque ligne émise par le compilateur apparaît dans la fenêtre Console, et le compilateur écrit un journal de compilation binaire (`msbuild.binlog`) dans le dossier du projet. Le projet généré se trouve dans `Library/CCKWasmBuilds/`, à l’intérieur du projet Unity, dans un dossier nommé d’après un identifiant que le CCK attribue à chaque contenu.

## Fichiers produits par la compilation [#build-output]

| Fichier | Remarques |
| --- | --- |
| `Assets/WasmModule.wasm` | Module du dernier contenu compilé. Chaque compilation l’écrase. Ne le modifiez pas et ne le conservez pas dans le système de gestion de versions. |
| `Library/CCKWasmBuilds/<id>/WasmModule.csproj` | Projet généré. Réécrit uniquement lorsque son contenu change. |
| `Library/CCKWasmBuilds/<id>/UnityEventRegister.cs` | Généré à partir des champs UnityEvent des scripts. Réécrit uniquement lorsqu’il change. |

## Pages connexes [#related]

La page [Écriture d’un script WASM](authoring.md) décrit l’écriture des scripts, la page [Erreurs de compilation et débogage](errors-and-debugging.md) présente chaque code d’erreur et le journal du jeu, et la page [Dépannage](troubleshooting.md) traite les problèmes courants de première compilation.
