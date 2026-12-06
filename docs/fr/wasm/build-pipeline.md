---
title: Chaîne de compilation
description: Compilation des scripts C# en module .wasm avec NativeAOT dans la préversion de .NET 10, le SDK WASI 25 et le module WASM 0.0.86 du CCK.
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "89994f09ee9f"
---

Lorsqu’un avatar, un prop ou un monde est compilé avec le CCK, `WasmBuildProcessor` recense les composants `WasmBehaviour` et tous les scripts déclarés dans `CCKWasmProjectDescriptor.includedScripts` pour générer le projet `WasmModule.csproj`. Il lance ensuite `dotnet publish`, qui produit le fichier `Assets/WasmModule.wasm` référencé par le composant `WasmVMAnchor` du GameObject racine. À la première utilisation, le CCK télécharge la chaîne d’outils (préversion du SDK .NET 10, SDK WASI 25 et module WASM 0.0.86 du CCK) dans le sous-dossier `ChilloutVR/CVRBuildTools/` des données d’application locales.

## Versions des outils [#pinned-tool-versions]

`WasmBuildUtility` fixe la version de chaque outil dans une constante.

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

## Dossier d’installation des outils [#tool-install-location]

Le CCK installe ses outils dans `ChilloutVR/CVRBuildTools/`, sous `Environment.SpecialFolder.LocalApplicationData` (`%LOCALAPPDATA%` sous Windows).

```text
CVRBuildTools
  local-dotnet       dotnet SDK 10 preview
  wasi-sdk           clang and sysroot, version pinned in .version
  CCKWasmModule      WasmModule.props and shim assemblies, version pinned in .version
```

Les méthodes `EnsureDotnetInstalled`, `EnsureWasiInstalled` et `EnsureCCKWasmModuleInstalled` de `WasmBuildUtility` vérifient chacune la version de l’outil installé. En cas d’écart, elles téléchargent la version fixée par le CCK. Celui-ci installe le SDK .NET (x64) à l’aide du script officiel `dotnet-install.ps1` ou `dotnet-install.sh` et récupère le SDK WASI parmi les versions publiées sur `github.com/WebAssembly/wasi-sdk`. Le module WASM est distribué sous forme d’archive `release-0.0.86.zip` sur `files.chilloutvr.net/wasm_module/`. Lorsque la préférence de l’éditeur `UseDevWasmModule` est activée, le fichier csproj importe `CCKWasmModule-dev` sans télécharger l’archive.

## Fichier csproj généré [#generated-csproj]

Par défaut, `externalProjectPath` est vide et `WasmBuildUtility.GenerateCsproj` génère le fichier de projet suivant.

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

L’essentiel de la configuration vient du fichier importé `WasmModule.props`, qui définit le framework cible WASI/WASM, l’identifiant d’environnement d’exécution (RID), les assemblies qui adaptent les types Unity et l’API de CVR, les options d’ILC et le chemin de sortie `{WasmOutputPath}WasmModule.wasm`.

## Recherche des scripts [#script-discovery]

`WasmBuildProcessor.BuildScripts` est appelé lors de `OnPreProcess{Avatar|Spawnable|World}`. Les étapes ci-dessous retracent le traitement dans l’ordre.

1. Pour chaque composant `WasmBehaviour` de la hiérarchie, ajoutez le chemin du `MonoScript` source aux fichiers à compiler, puis insérez un `WasmRuntimeBehaviour` au même emplacement, à l’aide de `CCKCommonTools.AddComponentInPlace`. Reportez la valeur de `enabled` et les données sérialisées des champs sur le nouveau composant. Une fois les références et les événements Unity redirigés, détruisez le composant d’origine.
2. Dans `CCKWasmProjectDescriptor.includedScripts`, relevez le chemin de chaque fichier `MonoScript` et ajoutez-le aux fichiers à compiler, en écartant les types abstraits et ceux qui ne dérivent pas de `WasmBehaviour`.
3. Examinez par réflexion chacun des types retenus. `ScanForUnityEvents` recherche, pour chaque indicateur de l’énumération `UnityEvents`, une méthode qui porte le même nom. Si la recherche aboutit, le bit correspondant est activé. `ScanForGameEvents` applique le même principe à `GameEvents`. Le résultat est consigné dans `WasmBehaviourInfo { behaviourId, definedEvents, definedGameEvents }`.
4. Triez les classes selon la valeur renvoyée par `WasmBuildUtility.GetHash` (empreinte FNV-1a du nom de la classe), puis numérotez-les à partir de 0 pour obtenir leur `behaviourId`.
5. Générez le fichier `UnityEventRegister.cs` à partir de `UnityEventSerializationContext` et placez-le dans le même dossier que le fichier csproj. Il enregistre tous les gestionnaires persistants d’événements présents dans la scène.
6. Exécutez `dotnet publish -c Release`, avec `-c Debug` à la place de la configuration Release si le débogage est activé ou si Unity est en Play Mode. Pour le projet généré, ajoutez `--source https://api.nuget.org/v3/index.json`. Le CCK lit la sortie standard et la sortie d’erreur ligne par ligne. Il transmet les avertissements à `Debug.LogWarning` (lignes contenant `: warning `), les erreurs à `Debug.LogError` (lignes contenant `: error `) et les autres lignes à `Debug.Log` si la journalisation détaillée est activée. La compilation lève une `WasmCompilationException` dès qu’une ligne signale une erreur ou que la commande renvoie un code de sortie non nul.
7. Importez le fichier `Assets/WasmModule.wasm` produit par la compilation. Le processeur lève une `FileNotFoundException` si le fichier manque ou si l’importation échoue. Ajoutez un composant `WasmVMAnchor` au GameObject racine s’il en est dépourvu, puis renseignez `moduleAsset`, `behaviourInfos`, l’union de tous les `definedGameEvents` et `bindingVersion` (`WasmBuildProcessor.CurrentBindingInterfaceVersion`, dont la valeur actuelle est `1`).

Faute de chemin de script à traiter, le processeur s’arrête avant la compilation du module et le contenu est publié sans celui-ci.

## Dossier du projet [#project-directory]

Sans projet externe, le CCK génère le projet WASM dans le dossier `Library/CCKWasmBuilds/{localEditorIdentifier}/` du projet Unity. En réécrivant le fichier csproj et `UnityEventRegister.cs` seulement si leur contenu change, le CCK permet à la compilation incrémentale de réutiliser les résultats précédents.

## Modules de props et d’avatars [#prop-and-avatar-modules]

La chaîne de compilation ne varie d’un type de contenu à l’autre que par le symbole de préprocesseur `CVR_SCRIPTING_CONTEXT_*`. La distinction se fait au chargement, puisque les mondes utilisent leur propre éditeur de liens tandis que les props et les avatars partagent celui des props. Un module de prop ou d’avatar qui appelle des API réservées aux mondes se compile et se charge normalement, mais ces appels restent sans effet. La section [Les deux éditeurs de liens](architecture.md#two-linkers-world-and-prop) de la page Architecture en explique la raison.

## Chemin du projet externe [#external-project-path]

Lorsque `CCKWasmProjectDescriptor.externalProjectPath` est renseigné, le CCK exécute `dotnet publish` directement sur le projet externe, sans générer de fichier csproj. Utilisez cette option pour y ajouter des paquets NuGet en renseignant les lignes `<PackageReference>`, choisir l’organisation des dossiers ou travailler sur le projet WASM avec des outils indépendants de Unity. Comme le CCK omet l’argument `--source` lors de la publication d’un projet externe, NuGet restaure les dépendances à partir des sources définies dans sa configuration. Pour le projet généré, la restauration se fait toujours depuis nuget.org.

Avant de lancer `dotnet`, le CCK retire la variable `MSBuildSDKsPath` de l’environnement transmis par l’éditeur au processus. Un chemin défini ailleurs sur la machine ne peut donc pas orienter la compilation vers un autre SDK.

## Configurations Debug et Release [#debug-vs-release]

| Configuration | Condition | Commande | Résultat |
|---------------|------|---------|--------|
| Release | `enableDebugging == false`, hors Play Mode | `dotnet publish -c Release` | Fichier `.wasm` plus petit et plus rapide à l’exécution, sans informations de débogage. |
| Debug | `enableDebugging == true` ou Play Mode | `dotnet publish -c Debug` | Fichier `.wasm` plus volumineux, avec des sections DWARF. L’option Wasmtime `WithDebugInfo(true)` dans la configuration de `WasmManager` rend les traces de la pile d’appels exploitables. |

Lorsque `CCKEditorPrefs.WasmVerboseBuild` est activé, le CCK ajoute l’option `-bl` à la commande de publication pour produire un journal binaire et consigne chaque ligne de sortie via `Debug.Log`.

## Réflexion [#reflection]

Par défaut, la propriété `<IlcDisableReflection>true</IlcDisableReflection>` du fichier csproj demande à ILC de supprimer les tables de métadonnées nécessaires à la réflexion. Le module reste ainsi compact, mais le code qui examine les types par réflexion échoue. L’activation de `CCKWasmProjectDescriptor.enableReflection` fait retirer cette propriété du projet. Le module publié prend alors entièrement en charge la réflexion et le fichier est beaucoup plus volumineux.

## Redirection des événements Unity [#unity-event-rewiring]

Lors de `BuildScripts`, le processeur examine aussi chaque `SerializedProperty` de type `PersistentCall`, dans laquelle Unity stocke les données sérialisées d’un gestionnaire d’événements. Si l’appel cible une instance de `WasmBehaviour`, le processeur le redirige vers le `WasmRuntimeBehaviour` de remplacement et conserve le nom de la méthode sous forme de chaîne. Le mécanisme est détaillé dans [Redirection des événements Unity](unity-events-rewiring.md).

## Résultats de la compilation [#output]

| Élément | Description |
|--------|-------------|
| `Assets/WasmModule.wasm` | Fichier binaire du module. Il est régénéré à chaque compilation. Évitez de le versionner ou de le modifier à la main. |
| `WasmVMAnchor` sur le GameObject racine | Référence le module en jeu et contient les métadonnées des comportements. |
| `{projectDirectory}/UnityEventRegister.cs` | Enregistre les gestionnaires persistants de UnityEvent. Le fichier est réécrit si son contenu change. |
| `{projectDirectory}/WasmModule.csproj` | Réécrit si son contenu change. |

## Dépannage de la compilation et des liaisons [#common-issues]

Une compilation qui reste à 50 % indique généralement que le CCK installe le SDK .NET ou le SDK WASI pour la première fois. Vérifiez le libellé de la barre de progression. Le message « Installing .NET SDK » indique que le téléchargement se poursuit.

Une `error CS0103` dans les classes de `WasmModule` tient au fait que le fichier csproj fait appel à `Microsoft.NET.Sdk` plutôt qu’au compilateur de Unity. Les types tels que `UnityEngine.Object` proviennent alors des assemblies d’adaptation référencées par `WasmModule.props`. Si les espaces de noms utilisés dans le code ne correspondent pas à ceux qu’exposent ces adaptateurs, la compilation WASM échoue même si l’éditeur Unity a compilé le même code sans erreur.

Certaines liaisons lèvent encore une exception `NotImplementedException`, notamment `Player.SetOriginPosition`. La page [Fonctions hôtes de CVR](api/cvr-bindings.md) les recense. Un appel qui compile mais reste sans effet dans un prop ou un avatar correspond à une API réservée aux mondes, comme l’indique la page [Liaisons disponibles](api/bindings-surface.mdx).

## Voir aussi [#related]

La [Rédaction de scripts WASM](authoring.md) couvre l’écriture des scripts et le [Cycle de vie à l’exécution](runtime-lifecycle.md) décrit le fonctionnement du module après compilation. Les [Limites](limits.md) précisent ce qui se passe lorsqu’un appel dure trop longtemps.
