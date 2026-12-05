---
title: Erreurs de compilation et débogage
description: Repérez les erreurs d’un script WASM pour ChilloutVR dans les diagnostics du validateur, la console Unity ou le journal du jeu, puis remontez à leur cause.
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "bd832f3ae8cf"
---

Un script WASM peut échouer à trois étapes. Le validateur de cvr.wiki signale les codes du compilateur C# (`CS` et `WASM`) et ceux de ChilloutVR (`CVR`), la console Unity indique ce qui a échoué quand le CCK compile le module, et le fichier `Player.log` consigne ce qui se passe en jeu. Corrigez d’abord toutes les erreurs du validateur, puis consultez la console Unity si la compilation échoue. Si le script compile mais ne fonctionne pas, récupérez `Player.log` avant de relancer le jeu.

## D’où viennent les erreurs

Un script passe par trois étapes de vérification avant et pendant son exécution en jeu. Chacune signale les problèmes à un endroit différent.

| Étape | Où regarder | Codes ou messages | Problèmes détectés |
| --- | --- | --- | --- |
| 1. Validateur | [Validateur de scripts](validator.mdx), `POST https://cvr.wiki/api/validate` ou l’outil MCP `validate_script` | `CS####`, `WASM####` (source `roslyn`) et `CVR####` (source `cvr`) | Erreurs C# détectées en compilant avec le module WASM 0.0.86 du CCK et son générateur de code source. Le validateur vérifie aussi les règles propres à ChilloutVR, comme les API non exposées, les appels réservés aux mondes dans les props et les avatars, les composants retirés ou l’absence de `partial` ou de `[ExternallyVisible]`. |
| 2. Compilation par le CCK dans Unity | Console Unity, puis boîte de dialogue « Script Compilation Failed » | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | Mêmes erreurs de compilation, mais sur l’ensemble des scripts que le CCK rassemble, ainsi que les problèmes de téléchargement et d’installation de la chaîne d’outils. |
| 3. Exécution en jeu | `Player.log` dans le dossier de données du jeu | `WasmAccessDeniedException`, `TrapException`, `No WasmModuleAsset found` et autres | Contrôles d’accès, dépassements du budget de calcul, garde-fous, modules manquants, autorisations des mondes, erreurs réseau et messages que vous écrivez avec `Debug.Log`. |

Procédez dans cet ordre. Si le validateur détecte une erreur, la compilation par le CCK échoue aussi. Un script qui compile peut encore rester sans effet en jeu. Quand les deux premières étapes se passent bien, consultez le journal du jeu.

## Vérifications de ChilloutVR (codes CVR)

Le validateur renvoie ces codes avec `source: "cvr"`. La signification d’un code reste toujours la même. En mode automatique, chaque vérification utilise le premier niveau de gravité indiqué. Si vous choisissez un type de contenu (`world`, `prop` ou `avatar`), les vérifications liées à ce type (`CVR0101` à `CVR0104`) passent au second niveau.

| Code | Gravité | Signification | Correction |
| --- | --- | --- | --- |
| `CVR0001` | Erreur | Un délimiteur `{` `(` `[` est mal apparié, ou une chaîne, une chaîne interpolée, un littéral de caractère ou un commentaire de bloc reste ouvert. | Fermez le délimiteur ou le littéral indiqué. Les erreurs suivantes disparaissent souvent du même coup. |
| `CVR0002` | Erreur | Un `using` vise un espace de noms absent du bac à sable, par exemple `System.IO`, `System.Net` ou `System.Runtime.InteropServices`. | Retirez le `using` et le code qui en dépend. Consultez les [API non exposées](api/not-exposed.md) pour trouver des solutions de remplacement. |
| `CVR0003` | Erreur | Le type est absent du bac à sable, comme `UnityEngine.Application` ou `System.IO.File`. | Utilisez un équivalent exposé, par exemple `FileStorage` dans un monde à la place de `File`. |
| `CVR0004` | Erreur | Présence de `[DllImport]`. Le module ne peut pas charger de bibliothèques natives. | Retirez l’attribut. L’interopérabilité avec le code natif est indisponible. |
| `CVR0005` | Avertissement | Usage de la réflexion via `Activator.CreateInstance`, `Type.GetType`, `.GetMethod(`, `Reflection.Emit` ou `dynamic`. La compilation par défaut définit `IlcDisableReflection`. | Utilisez un `switch` ou une table de délégués, ou activez `enableReflection` sur le `CCKWasmProjectDescriptor` si la taille du module peut augmenter. |
| `CVR0006` | Erreur | Une classe hérite de `MonoBehaviour`. | Faites-la hériter de `WasmScripting.WasmBehaviour`. |
| `CVR0007` | Avertissement | Aucune classe du fichier n’hérite de `WasmBehaviour`. Lors de la compilation, le CCK ne trouve donc rien à exécuter dans ce fichier. | C’est normal pour un fichier utilitaire. Sinon, faites hériter la classe du script de `WasmBehaviour`. |
| `CVR0008` | Avertissement | Une classe `WasmBehaviour` ou un type `[WasmSerialized]` ne porte pas le modificateur `partial`. | Déclarez le type avec `public partial class`. Pour un `WasmBehaviour`, la compilation échoue aussi avec `CS0260`. |
| `CVR0009` | Avertissement | WASM ne transmet jamais cet événement Unity, par exemple `OnGUI` ou `OnApplicationQuit`. Sur `WasmBehaviour`, l’événement a une implémentation vide. | Déplacez le code dans un événement que WASM transmet. Consultez les [Événements](events.md). |
| `CVR0010` | Information | Liste les événements Unity que le script implémente. | Aucune correction à faire. Vérifiez que la liste contient tous les événements attendus. Un nom mal orthographié n’y apparaîtra pas. |
| `CVR0011` | Information | Liste les événements du jeu que le script implémente. | Même vérification que pour `CVR0010`. |
| `CVR0012` | Erreur | Le script appelle un membre d’un type de l’API CVR qui manque dans les implémentations vides du CCK. Le message liste les méthodes disponibles et indique la plus proche. | Utilisez une des méthodes proposées. N’inventez pas de méthode utilitaire. |
| `CVR0013` | Avertissement | La liaison du jeu n’expose pas ce membre d’un type Unity pourtant exposé. Le message indique le membre le plus proche. | Corrigez la faute de frappe ou choisissez un membre dans le [Liaisons disponibles](api/bindings-surface.mdx). |
| `CVR0014` | Avertissement | Le type d’une variable locale n’est ni exposé, ni fourni par le CCK, ni déclaré dans le script. | Ajoutez le `using` manquant ou vérifiez le type en validant tous vos scripts ensemble (voir `CS0246` ci-dessous). |
| `CVR0015` | Avertissement | Même problème pour un champ. | Même correction que pour `CVR0014`. |
| `CVR0016` | Information | Un champ privé sans `[WasmSerialized]` perd sa valeur lors de la sérialisation. | Ajoutez `[WasmSerialized]` si la valeur doit être conservée. Sinon, ignorez ce message. Consultez la [Sérialisation](serialization.md). |
| `CVR0017` | Avertissement | Un type d’interface n’a pas sa propre liaison, comme `UnityEngine.UI.Button` ou `TMP_InputField`. | Reliez l’interface au script dans l’Inspector (inspecteur) au moyen d’appels UnityEvent persistants. Évitez d’appeler les méthodes du type depuis le script. |
| `CVR0018` | Information | Une méthode publique non statique qui renvoie `void` et prend au plus un argument n’est pas un événement. Si un UnityEvent l’appelle, elle doit porter `[ExternallyVisible]`. | Ajoutez `[ExternallyVisible]` à chaque méthode appelée par un Button, un Toggle ou un `CVRInteractable`. |
| `CVR0019` | Avertissement | Une méthode qui porte `[ExternallyVisible]` n’est pas publique. | Déclarez-la `public`. |
| `CVR0020` | Avertissement | Une méthode qui porte `[ExternallyVisible]` prend plusieurs arguments. Les appels persistants en transmettent zéro ou un. | Acceptez un seul argument de type `int`, `float`, `string`, `bool` ou `Object`. |
| `CVR0021` | Avertissement | La méthode nommée dans `TriggerScriptEvent("Name")` ou `SendCustomEvent("Name")` ne porte pas `[ExternallyVisible]`. L’appel par nom ne peut donc pas la trouver. | Ajoutez `[ExternallyVisible]`. |
| `CVR0101` | Avertissement, erreur | Un prop ou un avatar utilise une API réservée aux mondes. Le script se charge, mais l’appel reste sans effet et renvoie des valeurs par défaut. | Placez l’appel sous `#if CVR_SCRIPTING_CONTEXT_WORLD` ou déplacez le code dans un monde. |
| `CVR0102` | Avertissement, erreur | Ce type de composant est retiré de ce type de contenu. `GetComponent` ne peut donc pas le trouver. | Choisissez un composant qui figure dans la liste d’autorisation pour ce type de contenu. |
| `CVR0103` | Information, erreur | Cette API lève une exception dans ce type de contenu. Dans la version actuelle du jeu, cela concerne tous les membres soumis à un contrôle d’accès lorsqu’un script d’avatar les appelle. | Évitez cet appel pour ce type de contenu. Consultez les [Autorisations](permissions.md). |
| `CVR0104` | Information, avertissement | Le jeu ne conserve ce composant que sur votre propre avatar. | Tenez compte de son absence sur les copies que voient les autres joueurs. |
| `CVR0105` | Information, avertissement | Seules certaines surcharges de ce membre sont exposées aux props et aux avatars. Aucun membre ne présente ce cas dans la version actuelle du jeu, donc ce code ne devrait pas apparaître. | Utilisez la surcharge indiquée sur la page du type ou déplacez l’appel dans un script de monde. |

Dans la réponse, `success` vaut faux dès qu’une des deux sources renvoie un diagnostic de niveau erreur. Les vérifications CVR lisent un fichier à la fois. Un type déclaré dans un autre de vos scripts peut donc déclencher `CVR0014` ou `CVR0015` si vous n’envoyez pas tous les fichiers ensemble dans `files`.

## Erreurs du compilateur C#

Les diagnostics `roslyn` proviennent de la compilation du script avec le module WASM du CCK. Ce sont les mêmes erreurs que Unity affiche lorsque le CCK compile le contenu. Le tableau reprend les erreurs les plus fréquentes, avec les messages du validateur et leur cause dans ChilloutVR.

| Code | Message (abrégé) | Cause dans ChilloutVR | Correction |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | Le générateur de code source du CCK ajoute une seconde déclaration `partial` à chaque `WasmBehaviour` pour gérer la sérialisation et la transmission des événements. | Écrivez `public partial class Hello : WasmBehaviour`. |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | Le nom contient une faute de frappe ou le membre manque dans les assemblies d’adaptation. Le diagnostic `CVR0013` accompagne l’erreur et propose un membre. | Utilisez le membre proposé ou consultez le [Liaisons disponibles](api/bindings-surface.mdx). |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | Le membre statique est absent du type de l’API CVR. Le diagnostic `CVR0012` liste les méthodes disponibles. | Choisissez une méthode de la liste. |
| `CS0246` | The type or namespace name 'DoorController' could not be found | Il manque un `using` ou le type est déclaré dans un autre de vos scripts qui n’a pas été compilé avec celui-ci. | Ajoutez le `using`. Dans le validateur, envoyez tous les scripts dans `files`. Dans Unity, vérifiez que l’autre script est associé à un `WasmBehaviour` dans la hiérarchie ou qu’il figure dans `includedScripts` sur le `CCKWasmProjectDescriptor`. Les classes utilitaires qui ne sont pas des comportements doivent y figurer. |
| `CS0103` | The name 'Application' does not exist in the current context | Une variable n’est pas déclarée ou un type Unity manque dans l’adaptateur. La compilation dans l’éditeur Unity accepte ce type, mais la compilation WASM le refuse. Si le type est absent du bac à sable, le diagnostic `CVR0003` accompagne l’erreur. | Déclarez la variable ou remplacez le type par un type exposé. |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | Une erreur de type, souvent due à une supposition sur le type de retour d’une méthode CVR. | Vérifiez la signature dans les [Fonctions hôtes de CVR](api/cvr-bindings.md) et faites la conversion explicitement. |
| `CS0115` | 'Hello.Update()': no suitable method found to override | Sur `WasmBehaviour`, le jeu retrouve les événements Unity par leur nom. Il n’y a pas de méthode à redéfinir. | Retirez `override` et écrivez `void Update()`. |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | La classe hérite de `MonoBehaviour`, dont l’adaptateur n’a pas de constructeur sans paramètre. Le diagnostic `CVR0006` accompagne l’erreur. Elle apparaît aussi si l’unique constructeur d’un type `[WasmSerialized]` prend des paramètres, car le code généré appelle `new T()`. | Faites hériter la classe de `WasmBehaviour` ou ajoutez un constructeur public sans paramètre au type sérialisé. |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | Le constructeur sans paramètre d’un type `[WasmSerialized]` est privé. Le diagnostic `WASM0001` accompagne l’erreur. | Rendez le constructeur public. |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | Le générateur de code source du CCK signale que le constructeur sans paramètre d’un `WasmBehaviour` ou d’un type `[WasmSerialized]` est inaccessible. Le jeu crée les comportements avec `new T()`. | Retirez le constructeur ou rendez-le public. Placez le code d’initialisation dans `Awake` ou `Start` à la place. |

Les avertissements comme `CS0169` (champ inutilisé) n’arrêtent pas la compilation. `WASM0001` est le seul code de diagnostic que définit le générateur du module WASM 0.0.86 du CCK.

## Erreurs de compilation dans Unity

Quand vous compilez ou envoyez du contenu, le CCK rassemble les scripts, installe la chaîne d’outils si nécessaire et lance `dotnet publish`. La page [Chaîne de compilation](build-pipeline.md) décrit les étapes et le projet généré. Les messages ci-dessous vous indiquent où chercher en cas d’échec.

La barre de progression indique l’étape en cours. « Installing .NET SDK », « Installing WASI SDK » et « Installing CCK Wasm Module » correspondent à des téléchargements effectués une seule fois, dans `ChilloutVR/CVRBuildTools/` sous votre dossier de données d’application locales. « Compiling Wasm » et « Compiling Scripts » s’affichent pendant la compilation. « Importing Compiled Wasm Module » indique que la compilation est terminée.

`WasmBuildUtility` dans `Assembly-CSharp-Editor.dll` lit ligne par ligne la sortie standard et la sortie d’erreur du compilateur. Le CCK consigne chaque ligne contenant `: warning ` comme avertissement et chaque ligne contenant `: error ` comme erreur, quel que soit son code. Cela inclut `error CS`, `error NETSDK` et `error WASM0001` du générateur de code source. La compilation échoue si le CCK lit une ligne d’erreur ou si `dotnet publish` se termine avec un code de sortie différent de 0. Le CCK lève alors une `WasmCompilationException` avec le code de sortie et toutes les lignes de sortie autres que les avertissements, puis affiche une boîte de dialogue intitulée « Script Compilation Failed » avec le message « Check logs for more info. » Cherchez la cause dans les lignes rouges de la console et dans le texte de l’exception.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

Recherchez le code dans les tableaux précédents ou collez le script dans le validateur, qui indique la ligne et la colonne de la même erreur.

Les lignes de sortie qui ne sont ni des avertissements ni des erreurs s’affichent dans la console seulement si vous activez « Verbose Wasm Build » dans l’onglet Settings du panneau de contrôle du CCK. En cas d’échec, elles figurent quand même dans le texte de l’exception. Si la compilation réussit mais que `Assets/WasmModule.wasm` est absent ou que son importation échoue, la compilation du contenu s’arrête sur une `FileNotFoundException` qui indique le nom du fichier.

Avant la version CCK 4.0.3-Preview.2-WASM, le CCK reconnaissait seulement les lignes `error CS` et `error NETSDK` comme erreurs et ignorait le code de sortie. Avec une erreur `WASM0001`, il poursuivait donc la compilation du contenu avec le fichier `Assets/WasmModule.wasm` déjà présent, s’il y en avait un. Un contenu compilé avec un ancien CCK peut ainsi se retrouver avec un module périmé ou sans module. Si une modification du script reste sans effet en jeu ou si le jeu consigne `No WasmModuleAsset found`, recompilez avec le CCK actuel.

Les problèmes de téléchargement se manifestent par `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` ou `Failed to install latest CCK Wasm Module`, puis par l’exception (en général une erreur réseau lors du téléchargement) et la même boîte de dialogue. Vérifiez que l’éditeur peut joindre `dot.net`, `github.com` et `files.chilloutvr.net`, puis relancez la compilation. Le CCK vérifie le code de sortie du script d’installation de .NET et de la commande `tar` qui extrait le SDK WASI. Si l’un échoue, le CCK lève une exception qui reprend la commande, son code de sortie et sa sortie. Si l’installation laisse un dossier incomplet, supprimez le dossier `local-dotnet` dans `CVRBuildTools` et relancez la compilation. Faites de même avec `wasi-sdk` ou `CCKWasmModule` si le problème vient de ces dossiers. Le CCK installe la chaîne d’outils uniquement dans les éditeurs Windows et Linux. Si la première compilation se bloque ou que vous obtenez `NETSDK1005`, consultez la [section sur la compilation dans Dépannage](troubleshooting.md#build-time).

Pendant la compilation, le CCK consigne aussi une ligne `[RewireUnityEvents]` pour chaque appel UnityEvent persistant qui cible un script, par exemple `Door.Open() -> TriggerScriptEvent`. Si un bouton reste sans effet, cherchez sa cible dans ces lignes. Une ligne qui se termine par `-> no-op (disabled)` ou un avertissement `Unhandled argument mode` en indique la cause. La page [Redirection des événements Unity](unity-events-rewiring.md) décrit le mécanisme.

En mode test du CCK, le module s’exécute dans l’éditeur et les messages de `Debug.Log` s’affichent dans la console Unity. Servez-vous-en pour les vérifications rapides, puis confirmez le résultat en jeu. Les règles de propriété et les contrôles d’accès y diffèrent, surtout pour les scripts d’avatar. La page [Autorisations](permissions.md) explique ces différences.

## Débogage en jeu

Une fois le contenu chargé en jeu, les messages de l’hôte et de votre script sont consignés dans le journal d’exécution d’Unity. La page [Journaux du jeu](/logs/) décrit ce journal. Vous trouverez ici les messages propres aux scripts WASM.

### Où se trouve le journal

La version actuelle du jeu écrit `Player.log` dans le dossier de données persistantes d’Unity. Pour ChilloutVR, il s’agit du dossier `ChilloutVR\ChilloutVR` sous `AppData\LocalLow`. Les messages d’erreur du jeu indiquent le chemin `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`.

| Système | Dossier |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux avec Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` dans la bibliothèque Steam où le jeu est installé |

À chaque lancement du jeu, Unity crée un nouveau `Player.log` et renomme le précédent en `Player-prev.log`. Récupérez donc le journal avant de relancer le jeu. Si vous l’avez déjà relancé une fois, la session pendant laquelle le problème est survenu se trouve dans `Player-prev.log`. Après un deuxième redémarrage, elle est perdue.

### Ouvrir le dossier des journaux

Dans le menu principal, ouvrez Settings, sélectionnez la catégorie Support et cliquez sur « Open Logs Folder ». Sous Windows, l’Explorateur s’ouvre avec `Player.log` sélectionné. Sous Proton, ce bouton lance l’Explorateur de Wine. Comme votre gestionnaire de fichiers habituel ne s’ouvre pas forcément, accédez directement au dossier indiqué plus haut.

### Comment lire le journal

Les messages consignés par le jeu comportent un horodatage et le nom de la méthode qui les a émis, par exemple `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Les messages de la classe `Debug` d’Unity n’ont pas d’horodatage et sont souvent suivis de quelques lignes de la trace de la pile d’appels.

`Debug.Log`, `Debug.LogWarning` et `Debug.LogError` sont exposées pour tous les types de contenu et transmettent votre texte tel quel aux méthodes `Debug.Log`, `LogWarning` et `LogError` d’Unity. Comme la ligne n’indique pas quel script l’a écrite, commencez chaque message par une étiquette facile à rechercher, comme `[Door]`. Consignez aussi les valeurs dont dépend votre code, comme le contexte de propriétaire, les identifiants des joueurs ou le résultat de `WorldPermissions.CurrentPermissions`. Un simple message de passage fournit moins d’informations.

Quand une liaison lève une exception, l’hôte consigne le message `<import> threw <ExceptionType>, dispatching to the wasm module to handle.` avec l’exception complète, puis transmet l’exception à votre script, qui peut l’intercepter. Le nom de l’import (par exemple `FileStorage_fn_FileExists_1`) indique quelle API a échoué. Si le script n’intercepte pas l’exception, le message apparaît généralement une deuxième fois juste après, précédé d’une adresse hexadécimale.

### Lignes à rechercher dans le journal

| Texte à rechercher | Signification | Que faire |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | Le module du monde est en cours d’initialisation. | Si cette ligne manque dans un monde qui contient des scripts, le monde n’a pas de `WasmVMAnchor`. Recompilez le monde. |
| `Registering wasm for` | Le jeu initialise un prop ou un avatar qui contient un module. | Si la ligne manque, le prop ou l’avatar a été envoyé sans module. |
| `No WasmModuleAsset found on` | Le contenu a un `WasmVMAnchor`, mais aucun module. Aucun de ses scripts ne s’exécute. | Recompilez avec le CCK actuel et corrigez toutes les erreurs qu’il signale (voir plus haut). |
| `World processing was done late, WASM will not be available for this world.` | L’hôte a ignoré l’initialisation de WASM pour tout le monde. | Rejoignez le monde de nouveau. Votre script n’est pas en cause. |
| `requires Self scope, the target object is ExternalContent` | L’exception `WasmAccessDeniedException` indique que le script a tenté d’écrire dans un objet situé en dehors de sa racine de contenu. | Modifiez uniquement les objets sous votre propre racine. Consultez les [Autorisations](permissions.md). |
| `requires Self owner context, this script runs as Other` | L’appel fonctionne uniquement sur le client propriétaire, par exemple celui du joueur qui a fait apparaître le prop. | Vérifiez d’abord `WasmUtils.GetOwnerContext()` ou envoyez un message réseau au propriétaire. |
| `this script runs as None` | Un script d’avatar a déclenché un contrôle d’accès. Dans la version actuelle du jeu, tous ces contrôles échouent. | Limitez le script d’avatar aux appels sans contrôle d’accès ou déplacez le code vers un prop ou un monde. |
| `File Storage API is currently not permitted.` | Un monde a appelé `FileStorage` avant que l’utilisateur accorde l’autorisation. | Demandez l’autorisation avec `WorldPermissions.Request` et attendez `OnWorldPermissionsChanged`. Consultez les [Autorisations des mondes](world-permissions.md). |
| `only https protocol is allowed in http api` | Une demande d’autorisation de monde contenait une adresse qui n’utilise pas HTTPS. | Utilisez uniquement des adresses `https://`. |
| `WasmVM threw a trap exception:` | Une interruption WASM survient à la création ou au chargement d’un comportement. Le jeu considère la machine virtuelle comme arrêtée et ne lui transmet plus d’événements. | Lisez le message. Limitez le travail effectué dans `Awake`, `Start` et les initialiseurs de champs, et interceptez-y les exceptions. |
| `TrapException` | Une interruption WASM survient pendant un événement. L’appel a dépassé son [budget de calcul](limits.md#compute-budget), ou le module invité a rencontré une exception non interceptée ou un accès mémoire invalide. La machine virtuelle continue de tourner, si bien que l’erreur se répète. | Répartissez les traitements lourds sur plusieurs images et interceptez les exceptions prévisibles. |
| `WasmInvalidHandleException` avec `is stale` | Le script a utilisé un objet qui a été détruit. | Appelez `obj.IsDestroyed()` avant d’utiliser une référence conservée. |
| `InvalidOperationException` avec `capped at 1000`, `must be a finite number`, `Uninitialized texture creation is not allowed`, `Texture dimensions are out of range` ou `Global shader properties must use an id` | Un garde-fou a rejeté les arguments. | Respectez les limites imposées par les [garde-fous](limits.md#guards). |
| `NotImplementedException` | La liaison existe, mais cette version ne l’implémente pas. | Utilisez une autre approche. Consultez les [Fonctions hôtes de CVR](api/cvr-bindings.md). |
| `Purposely crashing the WasmVM.` | Le script a appelé `WasmUtils.CrashVM()`. | Ce message est normal si l’appel était volontaire. |
| `No WasmBehaviour Exists With Id:` | Le contenu a demandé un comportement absent du module, généralement parce que le module est plus ancien que la scène. | Recompilez pour que le module corresponde au contenu. |
| `Destroying the wrapper.` | L’instanciation d’un objet qui contient des scripts a échoué et l’hôte a retiré l’objet. | Lisez l’exception qui suit. |
| `Failed to stub unresolved import` | Le module importe une fonction pour laquelle l’hôte n’a pas réussi à fournir d’implémentation vide. | Recompilez avec le CCK actuel. |
| `Failed to load cached Wasm module` ou `Failed to cache Wasm module for asset` | Seul le cache du module est en cause. Le jeu compile le module à partir du bundle. | Ce message est sans conséquence à lui seul. |
| `[Outbound] Dropped` | L’envoi d’un lot de messages réseau a levé une exception et les messages ont été perdus. | Envoyez moins de messages et consultez la page [Réseau](networking.md). |

Certaines erreurs ne laissent aucune trace dans le journal. Un appel réservé aux mondes reste sans effet dans un prop ou un avatar. Un message réseau de plus de 8113 octets ou qui ferait dépasser la limite de 256 Ko de la file d’attente est abandonné sans message dans le journal. Une méthode ciblée par un UnityEvent sans `[ExternallyVisible]` n’est jamais appelée. Dans ces cas, appuyez-vous sur le validateur et sur les messages que vous avez repérés par une étiquette dans `Debug.Log`.

## Pour les assistants IA

Si vous écrivez des scripts ChilloutVR pour quelqu’un en tant qu’assistant IA, suivez ces étapes à chaque fois.

1. Demandez ou déterminez à quel type de contenu le script est destiné (monde, prop ou avatar). Les API disponibles en dépendent.
2. Utilisez uniquement les API documentées. Vérifiez chaque membre CVR ou Unity dans l’explorateur des [Liaisons disponibles](api/bindings-surface.mdx), dans les [Fonctions hôtes de CVR](api/cvr-bindings.md) ou dans le validateur. N’inventez ni API, ni surcharge, ni fonction utilitaire.
3. Si vous pouvez joindre cvr.wiki, vérifiez le script. Appelez l’outil `validate_script` sur le serveur MCP à l’adresse `https://cvr.wiki/api/mcp` ou utilisez `POST https://cvr.wiki/api/validate` avec un en-tête `User-Agent` qui identifie votre client. Indiquez le type de contenu dans `target`. Envoyez ensemble dans `files` les scripts qui se référencent. Corrigez chaque diagnostic de niveau erreur et relancez la validation jusqu’à ce que `success` vaille vrai. Si `compiler` vaut `unavailable`, indiquez que vous n’avez pas pu vérifier la compilation C#.
4. Si vous ne pouvez pas joindre cvr.wiki, évitez de multiplier les tentatives. Beaucoup de bacs à sable pour IA autorisent seulement une liste fixe de sites. La requête échoue alors avant même de quitter votre environnement. Donnez le script à la personne et demandez-lui de le coller dans le [Validateur de scripts](validator.mdx) et de vous transmettre les erreurs qu’il affiche. Sur claude.ai, elle peut aussi ajouter `cvr.wiki` aux domaines autorisés dans ses paramètres ou ajouter `https://cvr.wiki/api/mcp` comme connecteur personnalisé.
5. Lisez aussi les avertissements. `CVR0101`, `CVR0102` et `CVR0103` signalent que le script peut compiler puis rester sans effet ou échouer pour certains types de contenu. `CVR0018` et `CVR0021` signalent qu’il manque `[ExternallyVisible]`.
6. À partir de `summary`, indiquez à la personne les types de contenu pour lesquels le script fonctionne et les réglages nécessaires dans l’Inspector (liaison des UnityEvent, `includedScripts`, autorisations du monde).

Si la personne vous dit que le script compile mais ne fonctionne pas en jeu, demandez-lui le journal avant de chercher la cause.

1. Demandez-lui dans quel type de contenu se trouve le script (monde, prop ou avatar), si elle en est propriétaire (si elle a fait apparaître le prop ou envoyé le monde), ce qu’elle attendait et ce qui s’est passé.
2. Expliquez-lui comment récupérer le journal à l’aide du message ci-dessous.
3. Cherchez dans le journal les lignes du [tableau ci-dessus](#log-lines-to-search-for), les étiquettes de vos messages `Debug.Log` et les noms de vos classes et méthodes.
4. Si le journal ne vous apprend rien, ajoutez des messages `Debug.Log` avec des étiquettes autour du code qui pose problème, validez le script de nouveau et demandez un nouveau journal.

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

Le validateur ne voit ni la scène, ni la configuration dans l’Inspector, ni les autres joueurs. Vérifiez donc le comportement en jeu avant d’affirmer qu’un script fonctionne. Recommandez uniquement les API que vous avez trouvées dans l’explorateur des Liaisons disponibles ou dans le validateur. Quand vous répondez à la personne, citez seulement les lignes pertinentes du journal.

## Voir aussi

La page [Validateur de scripts](validator.mdx) donne accès à l’éditeur et à sa référence API. La page [Dépannage](troubleshooting.md) regroupe les problèmes courants par symptôme. La page [Chaîne de compilation](build-pipeline.md) explique comment le CCK compile le contenu. Les règles qui expliquent les messages en jeu figurent dans [Limites](limits.md), [Autorisations](permissions.md), [Cycle de vie en jeu](runtime-lifecycle.md) et [Réseau](networking.md). La page [Écriture de scripts assistée par IA](ai-assisted-authoring.md) regroupe les instructions destinées aux assistants.
