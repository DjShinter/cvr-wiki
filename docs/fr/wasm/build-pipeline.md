---
title: Chaîne de compilation
description: Comment le CCK compile vos scripts C# en module .wasm avec NativeAOT de .NET 10 Preview, le SDK WASI 25 et le module WASM du CCK 0.0.86.
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "89994f09ee9f"
---

Chaque fois que vous compilez un avatar, un prop ou un monde avec le CCK, `WasmBuildProcessor` recense tous les composants `WasmBehaviour` et les scripts de `CCKWasmProjectDescriptor.includedScripts`, génère un fichier `WasmModule.csproj` et lance `dotnet publish` sur ce projet. Le fichier `Assets/WasmModule.wasm` qui en résulte est stocké dans le composant `WasmVMAnchor` à la racine. La chaîne d’outils (SDK .NET 10 Preview, SDK WASI 25 et module WASM du CCK 0.0.86) est téléchargée à la première utilisation dans le dossier `ChilloutVR/CVRBuildTools/` des données d’application locales.

## Versions imposées des outils

Les versions sont définies sous forme de constantes dans `WasmBuildUtility`.

```csharp
private const string DotnetVersion          = "10.0.100-preview.5.25277.114";
private const string WasiVersion            = "25.0";
private const string CCKWasmModuleVersion   = "0.0.86";
```

| Outil | Rôle |
|------|------|
| SDK .NET 10.0.100-preview | Compilateur NativeAOT (ILC), qui cible WASI/WASM. |
| SDK WASI 25.0 | Chaîne d’outils `clang`/`wasm-ld`. |
| Module WASM du CCK 0.0.86 (CCK 4.0.3-Preview.2-WASM) | Fournit `WasmModule.props` et les assemblies d’adaptation auxquelles vos scripts font référence à la compilation. |

## Dossier d’installation des outils

Les outils sont installés dans le sous-dossier `ChilloutVR/CVRBuildTools/` de `Environment.SpecialFolder.LocalApplicationData`, qui correspond à `%LOCALAPPDATA%` sous Windows.

```text
CVRBuildTools
  local-dotnet       dotnet SDK 10 preview
  wasi-sdk           clang and sysroot, version pinned in .version
  CCKWasmModule      WasmModule.props and shim assemblies, version pinned in .version
```

Les méthodes `EnsureDotnetInstalled`, `EnsureWasiInstalled` et `EnsureCCKWasmModuleInstalled` de `WasmBuildUtility` vérifient chacune la version installée et téléchargent la version imposée en cas d’écart. Le SDK .NET est installé par le script officiel `dotnet-install.ps1` ou `dotnet-install.sh` (x64). Le SDK WASI provient des versions publiées sur `github.com/WebAssembly/wasi-sdk`, et le module WASM du CCK est téléchargé sous le nom `release-0.0.86.zip` depuis `files.chilloutvr.net/wasm_module/`. Si vous activez la préférence d’éditeur `UseDevWasmModule`, le fichier csproj importe directement `CCKWasmModule-dev` sans télécharger le module.

## Fichier csproj généré

Dans le cas habituel où `externalProjectPath` est vide, `WasmBuildUtility.GenerateCsproj` écrit le fichier de projet suivant.

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <WasmOutputPath>{Unity Application.dataPath}/</WasmOutputPath>
    <DefineConstants>CVR_SCRIPTING_CONTEXT_{AVATAR|PROP|WORLD};{custom defines}</DefineConstants>
    <!-- Added only if enableReflection == false on the descriptor: -->
    <IlcDisableReflection>true</IlcDisableReflection>
  </PropertyGroup>

  <ItemGroup>
    <Compile Include="{absolute path 1}" />
    <Compile Include="{absolute path 2}" />
    <!-- ... one line per script path collected ... -->
  </ItemGroup>

  <Import Project="{CVRBuildTools/CCKWasmModule[-dev]}/WasmModule.props" />
</Project>
```

L’import de `WasmModule.props` fournit l’essentiel de la configuration, dont le framework cible WASI/WASM et son RID, les assemblies d’adaptation pour les types Unity et l’API exposée par CVR, les options d’ILC et le chemin de sortie `{WasmOutputPath}WasmModule.wasm`.

## Recherche des scripts

`WasmBuildProcessor.BuildScripts` s’exécute lors de `OnPreProcess{Avatar|Spawnable|World}` et suit ces étapes.

1. Parcourir tous les composants `WasmBehaviour` de la hiérarchie en cours. Ajouter le chemin de leur `MonoScript` source à la liste des fichiers à compiler. Insérer un `WasmRuntimeBehaviour` au même emplacement avec `CCKCommonTools.AddComponentInPlace`, en copiant `enabled` et les données sérialisées des champs. Détruire le composant d’origine après avoir redirigé les références et les événements Unity.
2. Parcourir `CCKWasmProjectDescriptor.includedScripts` et ajouter le chemin de chaque fichier `MonoScript`. Ignorer les types abstraits et les types qui ne dérivent pas de `WasmBehaviour`.
3. Examiner chaque type retenu par réflexion. `ScanForUnityEvents` cherche une méthode du même nom que chaque indicateur de l’énumération `UnityEvents` et active le bit correspondant si elle existe. `ScanForGameEvents` fait de même pour `GameEvents`. Le résultat est stocké dans `WasmBehaviourInfo { behaviourId, definedEvents, definedGameEvents }`.
4. Trier les classes selon `WasmBuildUtility.GetHash` (empreinte FNV-1a du nom de classe) et les numéroter à partir de 0. Cet indice sert de `behaviourId`.
5. Générer `UnityEventRegister.cs` à partir de `UnityEventSerializationContext` et le placer à côté du fichier csproj. Il enregistre tous les gestionnaires persistants de la scène.
6. Lancer `dotnet publish -c Release`, ou utiliser `-c Debug` si le débogage est actif ou si Unity est en Play Mode. Ajouter `--source https://api.nuget.org/v3/index.json` pour le projet généré. Le CCK lit la sortie standard et la sortie d’erreur ligne par ligne et les journalise via `Debug.LogWarning` (lignes contenant `: warning `), `Debug.LogError` (lignes contenant `: error `) ou `Debug.Log` si la journalisation détaillée de la compilation est activée. En cas de ligne d’erreur ou de code de sortie non nul, la compilation échoue avec `WasmCompilationException`.
7. Importer le fichier `Assets/WasmModule.wasm` obtenu. Si le fichier manque ou que son importation échoue, la compilation lève une exception `FileNotFoundException`. Si la racine n’a pas de `WasmVMAnchor`, en ajouter un, puis renseigner `moduleAsset`, `behaviourInfos`, l’union de tous les `definedGameEvents` et `bindingVersion` (`WasmBuildProcessor.CurrentBindingInterfaceVersion`, qui vaut actuellement `1`).

Si aucun chemin de script n’a été relevé, le traitement s’arrête avant la compilation et le contenu est publié sans module.

## Dossier du projet

En l’absence de projet externe, le projet généré se trouve dans `Library/CCKWasmBuilds/{localEditorIdentifier}/` dans votre projet Unity. Le fichier csproj et `UnityEventRegister.cs` sont réécrits uniquement si leur contenu change, ce qui permet à la compilation incrémentale de réutiliser les résultats existants.

## Modules de props et d’avatars

À l’exception du symbole de préprocesseur `CVR_SCRIPTING_CONTEXT_*`, la compilation est identique pour tous les types de contenu. Au chargement, les modules de mondes utilisent l’éditeur de liens des mondes, et les modules de props et d’avatars utilisent celui des props. Un module de prop ou d’avatar qui appelle des API réservées aux mondes se compile et se charge, mais ces appels restent sans effet. La section [Les deux éditeurs de liens](architecture.md#two-linkers-world-and-prop) de la page Architecture explique ce fonctionnement.

## Chemin du projet externe

Si `CCKWasmProjectDescriptor.externalProjectPath` est renseigné, le CCK lance directement `dotnet publish` sur votre projet sans générer de fichier csproj. Utilisez cette option pour ajouter des paquets NuGet (ajoutez vous-même les lignes `<PackageReference>`), organiser vos dossiers à votre façon ou utiliser le projet WASM avec des outils en dehors de Unity. Lors de la publication de votre projet, le CCK omet l’argument `--source`. La restauration des dépendances utilise donc les sources de votre configuration NuGet. Le projet généré, lui, se sert toujours de nuget.org.

Avant de lancer `dotnet`, le CCK retire la variable `MSBuildSDKsPath` de l’environnement que le processus hérite de l’éditeur. Un chemin de SDK défini ailleurs sur votre machine ne peut donc pas rediriger la compilation.

## Configurations Debug et Release

| Configuration | Condition | Commande | Résultat |
|---------------|------|---------|--------|
| Release | `enableDebugging == false`, hors Play Mode | `dotnet publish -c Release` | Fichier `.wasm` plus petit et plus rapide à l’exécution, sans informations de débogage. |
| Debug | `enableDebugging == true` ou Play Mode | `dotnet publish -c Debug` | Fichier `.wasm` plus volumineux, avec des sections DWARF. L’option Wasmtime `WithDebugInfo(true)` dans la configuration de `WasmManager` rend les traces de la pile d’appels exploitables. |

`CCKEditorPrefs.WasmVerboseBuild` ajoute `-bl` (journal binaire) à la commande de publication et transmet chaque ligne de sortie à `Debug.Log`.

## Réflexion

Par défaut, le fichier csproj définit `<IlcDisableReflection>true</IlcDisableReflection>`. ILC retire alors les tables de métadonnées utilisées pour la réflexion. Le module reste compact, mais le code qui examine les types par réflexion échoue. Si vous activez `CCKWasmProjectDescriptor.enableReflection`, cette propriété est retirée du projet et le module publié prend en charge la réflexion complète. Le fichier est alors beaucoup plus volumineux.

## Redirection des événements Unity

Pendant `BuildScripts`, le processeur examine aussi chaque `SerializedProperty` de type `PersistentCall` (les données sérialisées par Unity pour ses gestionnaires d’événements). Lorsque la cible est une instance de `WasmBehaviour`, il la remplace par le `WasmRuntimeBehaviour` correspondant et indique le nom de la méthode sous forme de chaîne. Consultez la page [Redirection des événements Unity](unity-events-rewiring.md) pour les détails.

## Résultats de la compilation

| Élément | Description |
|--------|-------------|
| `Assets/WasmModule.wasm` | Fichier binaire du module. Il est régénéré à chaque compilation. Évitez de le versionner ou de le modifier à la main. |
| `WasmVMAnchor` sur le GameObject racine | Référence le module en jeu et contient les métadonnées des comportements. |
| `{projectDirectory}/UnityEventRegister.cs` | Enregistre les gestionnaires persistants de UnityEvent. Le fichier est réécrit si son contenu change. |
| `{projectDirectory}/WasmModule.csproj` | Réécrit si son contenu change. |

## Problèmes fréquents

Quand la compilation reste à 50 %, c’est généralement que le SDK .NET ou le SDK WASI s’installe pour la première fois. Vérifiez le libellé de la barre de progression. Si « Installing .NET SDK » s’affiche, le téléchargement est encore en cours.

Une `error CS0103` dans les classes de `WasmModule` peut survenir parce que le projet utilise le SDK `Microsoft.NET.Sdk` pour compiler. Les types comme `UnityEngine.Object` proviennent alors des assemblies d’adaptation référencées par `WasmModule.props`. Si votre code utilise des espaces de noms différents de ceux qu’exposent ces adaptateurs, il échoue à cette étape même si la compilation dans l’éditeur Unity a réussi.

Certaines liaisons lèvent encore une exception `NotImplementedException`, par exemple `Player.SetOriginPosition`. Vous en trouverez la liste dans [Fonctions hôtes de CVR](api/cvr-bindings.md). Si un appel se compile mais reste sans effet dans un prop ou un avatar, il est réservé aux mondes. Vous pouvez le vérifier dans [Liaisons disponibles](api/bindings-surface.mdx).

## Voir aussi

La page [Écrire un script WASM](authoring.md) explique comment créer vos scripts. La page [Cycle de vie à l’exécution](runtime-lifecycle.md) décrit ce que fait le module une fois compilé, et la page [Limites](limits.md) détaille ce qui se passe lorsqu’un appel dure trop longtemps.
