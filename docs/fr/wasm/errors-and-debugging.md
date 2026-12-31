---
title: Erreurs de compilation et débogage
description: "Diagnostic des erreurs WASM de ChilloutVR : identifiants du validateur, échecs de compilation Unity et messages du journal du jeu."
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a4d470851bbd"
---

Trois sources permettent de repérer les erreurs d’un script WASM. Le validateur de cvr.wiki fournit les codes du compilateur C# (`CS` et `WASM`) et de ChilloutVR (`CVR`), la fenêtre Console d’Unity indique la cause des échecs de compilation du module par le CCK, et le fichier `Player.log` du jeu consigne ce qui se passe à l’exécution. Corrigez d’abord toutes les erreurs du validateur, puis consultez la fenêtre Console si la compilation échoue. Si le script compile mais ne fonctionne pas, récupérez `Player.log` avant de relancer le jeu.

## Origine des erreurs [#where-errors-come-from]

Un script passe par trois contrôles avant de s’exécuter en jeu. Chacun signale les problèmes à un endroit différent.

| Étape | Où consulter les erreurs | Codes ou messages | Problèmes détectés |
| --- | --- | --- | --- |
| 1. Validateur | [Validateur de scripts](validator.mdx), `POST https://cvr.wiki/api/validate` ou l’outil MCP `validate_script` | `CS####`, `WASM####` (source `roslyn`) et `CVR####` (source `cvr`) | Erreurs C# issues d’une compilation réelle avec le module WASM 0.0.86 du CCK et son générateur de code source. Contrôle des règles de ChilloutVR : API non exposées, appels réservés aux mondes utilisés dans des props ou des avatars, composants retirés, absence de `partial` ou de `[ExternallyVisible]`. |
| 2. Compilation par le CCK dans Unity | Fenêtre Console d’Unity, puis boîte de dialogue « Script Compilation Failed » | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | Mêmes erreurs du compilateur sur l’ensemble des scripts rassemblés par le CCK, ainsi que les problèmes de téléchargement et d’installation de la chaîne d’outils. |
| 3. Exécution en jeu | `Player.log` dans le dossier de données du jeu | `WasmAccessDeniedException`, `TrapException`, `No WasmModuleAsset found` et autres | Appels refusés par le jeu, dépassements du budget de calcul, garde-fous, modules manquants, autorisations des mondes, erreurs réseau et messages produits par les appels à `Debug.Log` du script. |

Suivez cet ordre. Une erreur `CS` ou `WASM` du validateur entraîne aussi l’échec de la compilation par le CCK, car les deux proviennent de la même compilation (sauf si un script dont dépendent les autres a été omis, voir `CS0246` plus bas). Les contrôles `CVR` sont plus stricts que ceux de la compilation. Un appel réservé aux mondes, validé pour un prop, compile mais reste sans effet. De même, `System.IO.Path` déclenche le diagnostic `CVR0003` bien qu’il compile. Un script qui compile peut tout de même rester sans effet en jeu. Lorsque les deux premiers contrôles ne révèlent plus d’erreur, seul le journal du jeu permet de poursuivre le diagnostic.

## Contrôles de ChilloutVR (codes CVR) [#chilloutvr-checks-cvr-ids]

Le validateur émet ces codes avec `source: "cvr"`. Chaque code conserve toujours la même signification. En mode automatique, chaque contrôle a le premier niveau de gravité indiqué. Lorsque le type de contenu est précisé (`world`, `prop` ou `avatar`), les contrôles propres au type de contenu (`CVR0101` à `CVR0104`) passent au second niveau.

| Code | Gravité | Signification | Correction |
| --- | --- | --- | --- |
| `CVR0001` | Erreur | Délimiteurs `{` `(` `[` non appariés, ou chaîne de caractères, chaîne interpolée, littéral de caractère ou commentaire de bloc non terminé. | Fermez le délimiteur ou le littéral indiqué par le message. Les erreurs suivantes disparaissent souvent avec celle-ci. |
| `CVR0002` | Erreur | Une directive `using` désigne un espace de noms absent du bac à sable, par exemple `System.IO`, `System.Net` ou `System.Runtime.InteropServices`. | Retirez la directive `using` et le code qui en dépend. La page [API non exposées](api/not-exposed.md) présente les solutions de remplacement. |
| `CVR0003` | Erreur | Un type absent du bac à sable, comme `UnityEngine.Application` ou `System.IO.File`. | Utilisez une API exposée équivalente, par exemple `FileStorage` dans un monde à la place de `File`. |
| `CVR0004` | Erreur | `[DllImport]`. Le module ne peut pas charger de bibliothèques natives. | Retirez cet attribut. L’interopérabilité avec le code natif est indisponible. |
| `CVR0005` | Avertissement | Réflexion : `Activator.CreateInstance`, `Type.GetType`, `.GetMethod(`, `Reflection.Emit` ou `dynamic`. La compilation par défaut active `IlcDisableReflection`. | Remplacez le code par un `switch` ou une table de délégués, ou activez `enableReflection` sur le `CCKWasmProjectDescriptor`, au prix d’un module plus volumineux. |
| `CVR0006` | Erreur | Une classe hérite de `MonoBehaviour`. | Faites-la hériter de `WasmScripting.WasmBehaviour`. |
| `CVR0007` | Avertissement | Aucune classe du fichier n’hérite de `WasmBehaviour`. Le CCK ne trouve donc rien à exécuter lors de la compilation. | C’est normal pour un fichier de code utilitaire. Dans les autres cas, faites de la classe du script un `WasmBehaviour`. |
| `CVR0008` | Avertissement | Une classe `WasmBehaviour` ou un type `[WasmSerialized]` n’est pas `partial`. | Déclarez la classe sous la forme `public partial class`. Pour un `WasmBehaviour`, cette omission provoque aussi l’erreur de compilation `CS0260`. |
| `CVR0009` | Avertissement | Un événement Unity que WASM ne transmet jamais, comme `OnGUI` ou `OnApplicationQuit`. Dans `WasmBehaviour`, il s’agit d’une implémentation vide. | Déplacez la logique vers un événement effectivement transmis. Consultez la page [Événements](events.md). |
| `CVR0010` | Information | Liste les événements Unity que le script implémente. | Aucune correction nécessaire. Vérifiez que tous les événements attendus figurent dans la liste. Un nom mal orthographié n’y apparaît pas. |
| `CVR0011` | Information | Liste les événements de jeu que le script implémente. | Même consigne que pour `CVR0010`. |
| `CVR0012` | Erreur | Appel à un membre d’un type de l’API CVR absent des implémentations vides du CCK. Le diagnostic indique les méthodes disponibles et celle dont le nom se rapproche le plus du membre demandé. | Utilisez une méthode de la liste. N’inventez pas de fonctions utilitaires. |
| `CVR0013` | Avertissement | Un membre d’un type Unity utilisable par les scripts n’est pas exposé par le jeu. Le diagnostic propose le membre le plus proche. | Corrigez le nom ou choisissez un membre exposé dans les [Liaisons disponibles](api/bindings-surface.mdx). |
| `CVR0014` | Avertissement | Une variable locale dont le type n’est ni exposé, ni présent dans le CCK, ni déclaré dans le script. | Ajoutez la directive `using` manquante ou vérifiez le type en soumettant tous les scripts ensemble (voir `CS0246` plus bas). |
| `CVR0015` | Avertissement | Même problème pour un champ. | Même consigne que pour `CVR0014`. |
| `CVR0016` | Information | Un champ privé sans `[SerializeField]` ni `[WasmSerialized]` ne reçoit aucune valeur de l’éditeur. En jeu, il prend donc la valeur de son initialiseur. | Ajoutez `[SerializeField]` pour pouvoir le renseigner dans la fenêtre Inspector. Un champ réservé à l’état en cours d’exécution ne nécessite aucun changement. Consultez la page [Sérialisation](serialization.md). |
| `CVR0017` | Avertissement | Le script mentionne `UnityEngine.UI.Button`. Le module WASM du CCK ne contient aucun type `Button`. Un champ ou une variable de type `Button` fait donc aussi échouer la compilation par le CCK avec `CS0246`. | Dans la fenêtre Inspector, associez l’événement On Click du bouton à une méthode `[ExternallyVisible]`. Pour modifier `interactable` depuis le script, déclarez le champ avec le type `Selectable` et glissez le bouton dans ce champ. |
| `CVR0018` | Information | Une méthode publique non statique qui renvoie `void`, prend au plus un argument et ne correspond pas à un événement. Si un UnityEvent l’appelle, elle doit porter l’attribut `[ExternallyVisible]`. | Ajoutez `[ExternallyVisible]` à chaque méthode appelée par un bouton, une case à cocher ou un `CVRInteractable`. |
| `CVR0019` | Avertissement | L’attribut `[ExternallyVisible]` figure sur une méthode non publique. | Déclarez-la `public`. |
| `CVR0020` | Avertissement | L’attribut `[ExternallyVisible]` figure sur une méthode qui prend plusieurs arguments. Les appels persistants transmettent zéro ou un argument. | Prévoyez un seul argument de type `int`, `float`, `string`, `bool` ou `Object`. |
| `CVR0021` | Avertissement | Une méthode nommée dans `TriggerScriptEvent("Name")` ou `SendCustomEvent("Name")` ne porte pas l’attribut `[ExternallyVisible]`. L’appel par nom ne peut donc pas la trouver. | Ajoutez `[ExternallyVisible]`. |
| `CVR0101` | Avertissement, erreur | Une API réservée aux mondes est utilisée dans un prop ou un avatar. Elle se charge, reste sans effet et renvoie les valeurs par défaut. | Encadrez l’appel avec `#if CVR_SCRIPTING_CONTEXT_WORLD` ou déplacez la logique vers un monde. |
| `CVR0102` | Avertissement, erreur | Un type de composant retiré de ce type de contenu. `GetComponent` ne pourra donc jamais trouver ce composant. | Utilisez un composant qui figure dans la liste d’autorisation du type de contenu. |
| `CVR0103` | Information, erreur | Une API qui lève une exception pour ce type de contenu. Dans la version actuelle du jeu, cela concerne tous les membres soumis à un contrôle d’accès dans les scripts d’avatar. | Évitez cet appel pour ce type de contenu. Consultez la page [Autorisations](permissions.md). |
| `CVR0104` | Information, avertissement | Une partie seulement de l’API fonctionne pour ce type de contenu. Soit un composant est conservé uniquement sur l’avatar local, soit seules certaines surcharges d’un membre fonctionnent dans les props et les avatars (dans un prop, seul le constructeur `new Texture2D(...)` à huit arguments fonctionne). | Utilisez la surcharge indiquée par le message ou tenez compte de l’absence du composant sur les copies des autres joueurs. |

Le champ `success` de la réponse vaut faux dès qu’un diagnostic de l’une des deux sources a le niveau de gravité erreur. Les contrôles CVR examinent un fichier à la fois. Un type déclaré dans un autre script déclenche donc le diagnostic `CVR0014` ou `CVR0015`, à moins que tous les fichiers soient envoyés ensemble dans `files`.

## Erreurs du compilateur C# [#c-compiler-errors]

Les diagnostics `roslyn` proviennent de la compilation du script avec le module WASM du CCK. Ce sont donc les mêmes erreurs que celles affichées dans Unity lors de la compilation par le CCK. Voici les erreurs les plus fréquentes chez les créateurs, avec les messages réels du validateur et leur cause dans ChilloutVR.

| Code | Message (abrégé) | Cause dans ChilloutVR | Correction |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | Le générateur de code source du CCK ajoute une seconde partie `partial` à chaque `WasmBehaviour` pour assurer la sérialisation et la transmission des événements. | Écrivez `public partial class Hello : WasmBehaviour`. |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | Une faute de frappe ou un membre absent du module WASM du CCK. Le diagnostic `CVR0013` accompagne cette erreur et propose une correction. | Utilisez le membre suggéré ou consultez les [Liaisons disponibles](api/bindings-surface.mdx). |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | Un membre statique absent du type de l’API CVR. Cette erreur s’accompagne de `CVR0012`, qui énumère les méthodes disponibles. | Choisissez une méthode de la liste. |
| `CS0246` | The type or namespace name 'DoorController' could not be found | Une directive `using` manquante ou un type déclaré dans un autre script absent de la compilation. | Ajoutez la directive `using`. Dans le validateur, envoyez tous les scripts dans `files`. Dans Unity, vérifiez que l’autre script est associé à un `WasmBehaviour` dans la hiérarchie ou qu’il figure dans `includedScripts` sur le `CCKWasmProjectDescriptor`. Les classes utilitaires qui ne sont pas des comportements doivent y figurer. |
| `CS0103` | The name 'Application' does not exist in the current context | Une variable non déclarée ou un type Unity absent de l’adaptateur. La compilation de l’éditeur Unity l’accepte, mais celle du module WASM échoue. Pour les types non autorisés dans le bac à sable, le diagnostic `CVR0003` apparaît également. | Déclarez la variable ou remplacez le type par un type exposé. |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | Une erreur de type, souvent due à une supposition erronée sur le type de retour d’une méthode de CVR. | Vérifiez la signature sur la page [API CVR](api/cvr-bindings.md) et effectuez une conversion explicite. |
| `CS0115` | 'Hello.Update()': no suitable method found to override | Dans un `WasmBehaviour`, les événements Unity sont identifiés par leur nom et ne font pas appel à la redéfinition de méthodes. | Retirez `override` et écrivez `void Update()`. |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | La classe hérite de `MonoBehaviour`, dont l’adaptateur ne dispose pas de constructeur sans paramètre. Le diagnostic `CVR0006` apparaît aussi. Cette erreur concerne également un type `[WasmSerialized]` dont le seul constructeur prend des paramètres, car le code généré appelle `new T()`. | Héritez de `WasmBehaviour` ou ajoutez au type sérialisé un constructeur public sans paramètre. |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | Un constructeur privé sans paramètre dans un type `[WasmSerialized]`. Cette erreur s’accompagne de `WASM0001`. | Déclarez le constructeur public. |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | Le générateur de code source du CCK signale un `WasmBehaviour` ou un type `[WasmSerialized]` dont le constructeur sans paramètre est inaccessible. Le jeu crée les comportements avec `new T()`. | Supprimez le constructeur ou rendez-le public. Placez le code d’initialisation dans `Awake` ou `Start` au lieu du constructeur. |

Les avertissements comme `CS0169` (un champ n’est jamais utilisé) n’interrompent pas la compilation. `WASM0001` est le seul code de diagnostic défini par le générateur de code source du module WASM 0.0.86 du CCK.

## Erreurs de compilation dans Unity [#build-errors-in-unity]

Lors de la compilation ou de l’envoi d’un contenu, le CCK rassemble les scripts, installe la chaîne d’outils si nécessaire, puis lance `dotnet publish`. La page [Chaîne de compilation](build-pipeline.md) décrit les étapes et le projet généré. Cette rubrique présente les messages visibles en cas d’échec.

La barre de progression indique l’étape en cours. Les libellés « Installing .NET SDK », « Installing WASI SDK » et « Installing CCK Wasm Module » correspondent à des téléchargements effectués une seule fois dans `ChilloutVR/CVRBuildTools/`, sous le dossier local des données d’application. Les libellés « Compiling Wasm » et « Compiling Scripts » correspondent à la compilation proprement dite. Le libellé « Importing Compiled Wasm Module » indique qu’elle est terminée.

Le CCK lit ligne par ligne la sortie du compilateur (sortie standard et sortie d’erreur standard). Chaque ligne contenant `: warning ` est enregistrée comme avertissement et chaque ligne contenant `: error ` comme erreur, quel que soit le code. Les lignes `error CS`, `error NETSDK` et `error WASM0001` du générateur de code source sont donc toutes prises en compte. La compilation échoue dès qu’une ligne d’erreur est détectée ou que `dotnet publish` renvoie un code de sortie différent de 0. Le CCK lève alors une `WasmCompilationException` contenant le code de sortie et toutes les lignes produites à l’exception des avertissements. Il affiche ensuite une boîte de dialogue intitulée « Script Compilation Failed », avec le texte « Check logs for more info. » La cause de l’échec figure dans les lignes rouges de la fenêtre Console et dans le texte de l’exception.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

Recherchez le code dans les tableaux précédents ou collez le script dans le validateur, qui signalera la même erreur avec son numéro de ligne et de colonne.

Les lignes qui ne correspondent ni à un avertissement ni à une erreur apparaissent dans la fenêtre Console uniquement si l’option « Verbose Wasm Build » est activée dans l’onglet Settings du panneau de contrôle du CCK. En cas d’échec de la compilation, elles figurent dans le texte de l’exception quel que soit ce réglage. Si le script compile mais que le fichier `Assets/WasmModule.wasm` est absent ou que son importation échoue, la compilation du contenu s’interrompt avec une `FileNotFoundException` qui précise le nom du fichier.

Avant la version 4.0.3-Preview.2-WASM du CCK, seules les lignes `error CS` et `error NETSDK` étaient interprétées comme des erreurs et le code de sortie était ignoré. Une erreur `WASM0001` laissait donc la compilation se poursuivre avec le fichier `Assets/WasmModule.wasm` déjà présent, le cas échéant. Un contenu compilé avec une ancienne version du CCK peut ainsi embarquer un module obsolète ou être dépourvu de module. Si une modification du script reste sans effet en jeu ou si le journal contient `No WasmModuleAsset found`, recompilez avec le CCK actuel.

Les problèmes de téléchargement sont signalés par `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` ou `Failed to install latest CCK Wasm Module`, puis par l’exception (généralement une erreur réseau pendant le téléchargement) et la même boîte de dialogue. Vérifiez que l’éditeur peut accéder à `dot.net`, `github.com` et `files.chilloutvr.net`, puis relancez la compilation. Le CCK contrôle le code de sortie du script d’installation de .NET et de la commande `tar` qui extrait le SDK WASI. En cas d’échec, une exception indique la commande, son code de sortie et le texte qu’elle a produit. Si l’installation laisse un dossier inutilisable, supprimez `local-dotnet` dans `CVRBuildTools` puis relancez la compilation. Procédez de même pour `wasi-sdk` ou `CCKWasmModule` si ces dossiers sont en cause. Le CCK installe la chaîne d’outils uniquement dans les éditeurs Unity sous Windows et Linux. Si la première compilation se bloque ou si l’erreur `NETSDK1005` apparaît, consultez la [rubrique sur la compilation de la page Dépannage](troubleshooting.md#build-time).

Pendant la compilation, le CCK inscrit aussi une ligne `[RewireUnityEvents]` pour chaque appel persistant de UnityEvent qui cible un script, par exemple `Door.Open() -> TriggerScriptEvent`. Si un bouton reste sans effet, recherchez sa cible parmi ces lignes. Une ligne qui se termine par `-> no-op (disabled)` ou un avertissement `Unhandled argument mode` en explique la cause. La page [Redirection des événements Unity](unity-events-rewiring.md) décrit ce mécanisme.

En mode de test du CCK, le module s’exécute dans l’éditeur et les messages de `Debug.Log` apparaissent dans la fenêtre Console d’Unity. Utilisez ce mode pour les vérifications rapides, puis confirmez le résultat en jeu. Les règles de propriété et les contrôles d’accès y fonctionnent différemment, en particulier pour les scripts d’avatar (voir la page [Autorisations](permissions.md)). Le stockage de fichiers repose également sur un code plus récent que celui du jeu (voir [Stockage de fichiers](file-storage.md#differences-in-the-current-game-build)).

## Débogage en jeu [#runtime-debugging-in-the-game]

Une fois le contenu chargé en jeu, tous les messages du jeu et du script sont consignés dans le journal d’exécution d’Unity. La page [Journaux du jeu](/logs/) présente ce journal dans son ensemble. Cette rubrique décrit les traces qu’y laissent les scripts WASM.

### Emplacement du journal [#where-the-log-is]

La version actuelle du jeu écrit `Player.log` dans le dossier de données persistantes d’Unity, qui correspond dans ChilloutVR au dossier `ChilloutVR\ChilloutVR` sous `AppData\LocalLow`. Les messages d’erreur du jeu indiquent le chemin `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`.

| Système | Dossier |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux avec Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` dans la bibliothèque Steam où le jeu est installé |

À chaque lancement du jeu, Unity crée un nouveau `Player.log` et renomme le précédent en `Player-prev.log`. Récupérez donc le journal avant de relancer le jeu. Après un premier redémarrage, la session où le problème est survenu se trouve dans `Player-prev.log`. Au deuxième redémarrage, ce journal est perdu.

### Accès au dossier des journaux [#opening-the-logs-folder]

Le menu principal comporte un bouton prévu à cet effet. Ouvrez Settings, choisissez la catégorie Support et cliquez sur « Open Logs Folder ». Sous Windows, l’Explorateur de fichiers s’ouvre avec `Player.log` sélectionné. Sous Proton, le bouton lance l’Explorateur de Wine, qui n’ouvre pas nécessairement le gestionnaire de fichiers du bureau. Il est donc plus simple d’accéder directement au dossier indiqué plus haut.

### Contenu du journal [#what-the-log-looks-like]

Les lignes produites par le système de journalisation du jeu comportent un horodatage et le nom de la méthode qui les a émises, par exemple `2026-12-08 21:44:10 (WasmScriptingBridge.Initialize:36 | Info) Scene loaded, setting up Wasm scripting for all objects.` Les messages de la classe `Debug` d’Unity ne comportent pas d’horodatage et sont souvent suivis de quelques lignes de la trace de la pile d’appels.

Les méthodes `Debug.Log`, `Debug.LogWarning` et `Debug.LogError` sont exposées pour tous les types de contenu et transmettent le texte tel quel aux méthodes `Debug.Log`, `LogWarning` et `LogError` d’Unity. La ligne n’indique pas quel script l’a écrite. Commencez donc chaque message par une étiquette facile à retrouver, comme `[Door]`. Consignez aussi les valeurs dont dépend le script (contexte de propriétaire, identifiants des joueurs, résultat de `WorldPermissions.CurrentPermissions`) pour obtenir des informations plus précises qu’un simple « passage ici ».

Lorsque le jeu refuse un appel ou que celui-ci échoue, il inscrit une ligne `threw ... dispatching to the wasm module to handle.` dans le journal et transmet l’exception au script. La rubrique [Exceptions dans les scripts](#exceptions-in-your-script) montre comment reconnaître et intercepter ces exceptions.

### Exceptions dans les scripts [#exceptions-in-your-script]

Lorsque le jeu refuse un appel Unity ou CVR ou que cet appel échoue, le journal reçoit une ligne précisant l’appel et le type d’exception, suivie de l’exception elle-même. Le nom indiqué est celui que le jeu attribue en interne à l’appel effectué. Ainsi, `FileStorage_fn_FileExists_1` correspond à `FileStorage.FileExists` et `Transform_set_position_1` à l’accesseur en écriture de `transform.position`.

```text
FileStorage_fn_FileExists_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.
WasmScripting.WasmAccessDeniedException: File Storage API is currently not permitted.
You must request permissions from the user and the user must accept.
```

L’appel lève ensuite une exception dans le script. Ce que reçoit le bloc `catch` dépend du mode de compilation du module par le CCK.

| Mode de compilation | Ce que reçoit un bloc `catch` |
| --- | --- |
| Release : Build & Test et envoi de contenu, sauf si Enable Debugging est activé | Pour toute exception levée par le jeu, une `WasmScripting.WasmRemoteException` contenant le message du jeu, quel que soit le type indiqué dans le journal. Les exceptions levées par le code du script conservent leur type. |
| Debug : mode de test du CCK dans Unity ou option Enable Debugging activée sur le `CCKWasmProjectDescriptor` | Une enveloppe pour chaque exception levée dans le code du script, dont l’exception réelle figure dans `InnerException`. La propriété `Message` de l’enveloppe ne fournit aucune information exploitable et un bloc `catch` qui vise un type précis ne correspond jamais à l’exception. |

Interceptez donc `Exception` et lisez `e.GetBaseException()`, qui renvoie l’exception réelle dans les deux modes de compilation.

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class SafeMove : WasmBehaviour
{
    public Transform target;

    public void MoveTarget(Vector3 position)
    {
        try
        {
            target.position = position;
        }
        catch (Exception e)
        {
            // GetBaseException() is the real exception in Debug and Release builds.
            // For a call the game refused, its message is the game's own text.
            Debug.LogWarning("[SafeMove] " + e.GetBaseException().Message);
        }
    }
}
```

Ne mentionnez ni `WasmRemoteException` ni `WasmAccessDeniedException` dans un bloc `catch`. Unity compile lui aussi les scripts avec la version de l’API incluse dans le CCK. Celle-ci ne contient pas `WasmRemoteException`, ce qui fait échouer la compilation d’Unity. Lors de la compilation WASM, `WasmAccessDeniedException` est absent de l’espace de noms `WasmScripting`, ce qui fait échouer la compilation par le CCK avec `CS0246`.

Une compilation en mode Debug facilite également le diagnostic des exceptions non interceptées. Le message d’erreur consigné indique l’exception d’origine et énumère les instructions du script par lesquelles elle est passée, avec le fichier et le numéro de ligne de chacune. Activez Enable Debugging pendant la recherche du problème, puis désactivez cette option avant l’envoi du contenu, car le module compilé en mode Debug n’est pas optimisé et effectue des opérations supplémentaires pour chaque instruction.

Si aucun bloc du script n’intercepte l’exception, l’environnement d’exécution des scripts l’intercepte à la fin de l’événement, la consigne comme erreur et le contenu continue de fonctionner. Pour les événements exécutés à chaque image, les conséquences dépassent l’appel à un seul comportement. Tous les comportements activés reçoivent `Update` (et de même `LateUpdate`, `FixedUpdate` et les événements de fin de phase) au cours d’un seul passage, les uns après les autres dans un ordre impossible à imposer (voir [Ordre d’exécution](events.md#execution-order)). Une exception dans un comportement interrompt ce passage et prive les comportements qui n’ont pas encore reçu l’événement de leur appel pour cette image. Interceptez les exceptions dans le code exécuté à chaque image qui appelle des API du jeu. Il existe deux cas particuliers. Une exception issue de `OnWorldPermissionsChanged` n’est pas interceptée automatiquement. L’événement s’arrête donc au script qui a levé l’exception et le journal affiche une `TrapException` à la place de l’exception du script (voir [Autorisations des mondes](world-permissions.md#when-your-script-learns-the-answer)). Une exception dans `OnAfterDeserialize`, un constructeur ou un initialiseur de champ arrête le module entier (voir [Fonctionnement des scripts](architecture.md#when-your-script-throws)).

### Lignes à rechercher dans le journal [#log-lines-to-search-for]

| Texte à rechercher | Signification | Que faire |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | Inscrit au chargement de chaque monde, avant le démarrage de ses scripts. | Si le message `World processing was done late` apparaît à la place, consultez la ligne correspondante. |
| `Registering wasm for` | Un prop ou un avatar qui contient des scripts est en cours d’initialisation. | Si cette ligne manque, le prop ou l’avatar a été envoyé sans scripts. |
| `No WasmModuleAsset found on` | Le contenu a été compilé avec des scripts mais sans module compilé. Aucun de ses scripts ne s’exécute. | Recompilez avec le CCK actuel et corrigez toutes les erreurs signalées (voir plus haut). |
| `World processing was done late, WASM will not be available for this world.` | Le jeu a ignoré l’initialisation des scripts pour l’ensemble du monde. | Le script n’est pas en cause. Rejoignez le monde de nouveau. |
| `requires Self scope, the target object is ExternalContent` | Une `WasmAccessDeniedException` indique que le script a tenté de modifier un objet hors de son propre monde, prop ou avatar. | Modifiez uniquement les objets du contenu propre au script. Consultez la page [Autorisations](permissions.md). |
| `requires Self owner context, this script runs as Other` | L’appel fonctionne uniquement sur le client propriétaire, par exemple celui du joueur qui a fait apparaître le prop. | Vérifiez d’abord `WasmUtils.GetOwnerContext()` ou envoyez un message réseau au propriétaire. |
| `this script runs as None` | Un script d’avatar a déclenché un contrôle d’accès. Dans la version actuelle du jeu, tous ces contrôles échouent. | Limitez la logique de l’avatar aux appels sans contrôle d’accès ou déplacez-la vers un prop ou un monde. |
| `File Storage API is currently not permitted.` | Un monde a appelé `FileStorage` avant que le joueur accorde l’autorisation. | Demandez l’autorisation avec `WorldPermissions.Request` et attendez `OnWorldPermissionsChanged`. Consultez la page [Autorisations des mondes](world-permissions.md). |
| `only https protocol is allowed in http api` | Une demande d’autorisation de monde contenait une adresse qui n’utilise pas HTTPS. | Utilisez uniquement des adresses `https://`. |
| `WasmVM threw a trap exception:` | Un appel a été interrompu pendant la création des comportements du contenu et la restauration de leurs champs. Les scripts du contenu sont considérés comme arrêtés à la suite d’une erreur et ne reçoivent plus d’événements. | Lisez le message. Limitez le travail effectué dans les constructeurs et les initialiseurs de champs. |
| `TrapException` | Un appel a été interrompu : il a dépassé son [budget de calcul](limits.md#compute-budget), le script a rencontré une erreur fatale ou une exception est remontée hors de `OnWorldPermissionsChanged`. Après une interruption en plein code due au dépassement du budget, l’exécution ne peut pas reprendre. Chaque appel ultérieur concernant ce contenu produit une nouvelle erreur jusqu’au prochain chargement du contenu. | Répartissez les traitements lourds sur plusieurs images et interceptez les exceptions dans `OnWorldPermissionsChanged`. |
| `threw NullReferenceException` | Le script a appelé un membre d’un objet qui a été détruit. | Vérifiez `obj == null` (ou `obj.IsDestroyed()`) avant d’utiliser une référence conservée. |
| `InvalidOperationException` avec `capped at 1000`, `must be a finite number`, `Uninitialized texture creation is not allowed`, `Texture dimensions are out of range` ou `Global shader properties must use an id` | Un garde-fou a rejeté les arguments. | Respectez les limites imposées par les [garde-fous](limits.md#guards). |
| `NotImplementedException` | L’appel existe mais n’est pas implémenté dans cette version, par exemple `World.Name` ou `Player.SetOriginPosition`. | Utilisez une autre approche. Consultez la page [API CVR](api/cvr-bindings.md). |
| `Purposely crashing the WasmVM.` | Le script a appelé `CVRUtils.CrashVM()`, ce qui arrête les scripts du contenu. | Ce message est normal si l’appel était volontaire. |
| `No WasmBehaviour Exists With Id:` | Le contenu demande un comportement absent du module, généralement parce que le module est plus ancien que la scène. | Recompilez pour faire correspondre le module au contenu. |
| `Destroying the wrapper.` | L’instanciation d’un objet contenant des scripts a échoué et le jeu l’a retiré. | Lisez l’exception qui suit. |
| `Failed to stub unresolved import` | Le jeu n’a pas pu préparer l’un des appels utilisés par le module. | Recompilez avec le CCK actuel. |
| `Failed to load cached Wasm module` ou `Failed to cache Wasm module for asset` | Seul le cache du module est en cause. Le jeu compile le module à partir du bundle. | Ce message est sans conséquence à lui seul. |
| `[Outbound] Dropped` | L’envoi d’un lot de messages réseau a levé une exception et les messages ont été perdus. | Envoyez moins de messages et consultez la page [Réseau](networking.md). |

Certaines erreurs ne laissent aucune trace dans le journal. Un appel réservé aux mondes reste simplement sans effet dans un prop ou un avatar. Un message réseau de plus de 8 113 octets ou qui ferait dépasser la limite de 256 Ko de la file d’attente est écarté sans message dans le journal. La méthode ciblée par un UnityEvent n’est jamais appelée en l’absence de `[ExternallyVisible]`, et aucune trace n’indique qu’un joueur a ignoré une demande d’autorisation. Dans ces cas, le diagnostic repose sur le validateur et les messages étiquetés émis par les appels à `Debug.Log` du script.

## Consignes pour les assistants IA [#for-ai-assistants]

Pour toute demande d’écriture d’un script ChilloutVR, appliquez systématiquement la procédure suivante.

1. Demandez ou déterminez à quel type de contenu le script est destiné : monde, prop ou avatar. Les API disponibles en dépendent.
2. Limitez le script aux API documentées. Vérifiez chaque membre de CVR ou d’Unity dans l’explorateur des [Liaisons disponibles](api/bindings-surface.mdx), sur la page [API CVR](api/cvr-bindings.md) ou dans le validateur. N’inventez aucune API, surcharge ou fonction utilitaire.
3. Si cvr.wiki est accessible, vérifiez le script en appelant l’outil `validate_script` sur le serveur MCP à l’adresse `https://cvr.wiki/api/mcp`, ou en utilisant `POST https://cvr.wiki/api/validate` avec un en-tête `User-Agent` qui identifie le client utilisé. Renseignez le type de contenu dans `target`. Envoyez ensemble dans `files` les scripts qui se référencent mutuellement. Corrigez tous les diagnostics de niveau erreur et répétez la validation jusqu’à ce que `success` vaille vrai. Si `compiler` vaut `unavailable`, précisez que la compilation C# n’a pas pu être vérifiée.
4. Si cvr.wiki est inaccessible, ne multipliez pas les tentatives. De nombreux bacs à sable pour assistants IA limitent l’accès à une liste fixe de sites, si bien que la requête échoue avant même de quitter l’environnement. Transmettez le script à la personne et demandez-lui de le coller dans le [Validateur de scripts](validator.mdx), puis de communiquer les erreurs éventuelles. Sur claude.ai, elle peut aussi ajouter `cvr.wiki` à la liste des domaines autorisés dans ses paramètres ou configurer `https://cvr.wiki/api/mcp` comme connecteur personnalisé.
5. Examinez aussi les avertissements. `CVR0101`, `CVR0102` et `CVR0103` indiquent qu’un script qui compile peut rester sans effet ou échouer dans certains types de contenu, tandis que `CVR0018` et `CVR0021` signalent l’absence de l’attribut `[ExternallyVisible]`.
6. Appuyez-vous sur `summary` pour indiquer à la personne dans quels types de contenu le script fonctionne et quels réglages sont nécessaires dans la fenêtre Inspector (liaison des UnityEvents, `includedScripts`, autorisations des mondes).

Lorsque la personne signale qu’un script compile mais ne fonctionne pas en jeu, demandez-lui le journal avant d’avancer une cause.

1. Demandez-lui dans quel type de contenu se trouve le script (monde, prop ou avatar), si elle en est propriétaire (elle a fait apparaître le prop ou envoyé le monde), quel comportement elle attendait et ce qu’elle a observé.
2. Indiquez-lui la marche à suivre pour récupérer le journal à l’aide du message ci-dessous.
3. Recherchez dans le journal les lignes du [tableau ci-dessus](#log-lines-to-search-for), les étiquettes des messages produits par les appels à `Debug.Log`, ainsi que les noms des classes et des méthodes des scripts.
4. Si le journal ne fournit aucun indice, ajoutez des appels à `Debug.Log` avec des messages étiquetés autour de la partie du code en cause, validez de nouveau le script et demandez un nouveau journal.

```text
Could you send me the game log so I can see what the script is doing?

1. In ChilloutVR, open the main menu, go to Settings, choose Support, and press "Open Logs Folder".
   On Linux with Proton, open this folder in your Steam library instead:
   steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/
   (On Windows it is %USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\)
2. Send me Player.log. If you restarted the game after the problem happened, send Player-prev.log instead.
   Please do this before restarting the game again, because each launch replaces the old log.

Also tell me:
- Is the script on a world, a prop or an avatar, and did you upload or spawn it yourself?
- What did you expect to happen, and what happened instead?
```

Le validateur n’a accès ni à la scène, ni aux liaisons configurées dans la fenêtre Inspector, ni aux autres joueurs. Une compilation réussie ne suffit donc pas pour affirmer que le script fonctionne. Recommandez uniquement les API dont la présence a été vérifiée dans l’explorateur des Liaisons disponibles ou dans le validateur. Dans la réponse à la personne, citez uniquement les lignes pertinentes du journal.

## Pages associées [#related]

La page du [Validateur de scripts](validator.mdx) donne accès à l’éditeur et à la référence de l’API. La page [Dépannage](troubleshooting.md) présente les problèmes courants par symptôme et la [Chaîne de compilation](build-pipeline.md) décrit la compilation. Les règles d’exécution qui permettent d’interpréter les lignes du journal figurent dans les pages [Limites](limits.md), [Autorisations](permissions.md), [Cycle de vie à l’exécution](runtime-lifecycle.md) et [Réseau](networking.md). Les consignes propres aux assistants IA se trouvent sur la page [Écriture de scripts assistée par IA](ai-assisted-authoring.md).
