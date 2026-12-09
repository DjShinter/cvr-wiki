---
title: Erreurs de compilation et débogage des scripts WASM
description: Diagnostic des erreurs d’un script WASM pour ChilloutVR à partir des codes du validateur, des échecs de compilation dans Unity et des messages du journal du jeu.
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "6f0f56cc9bef"
---

Trois sources permettent de diagnostiquer les problèmes d’un script WASM, de sa validation à son exécution en jeu. Le validateur de cvr.wiki fournit les codes de diagnostic du compilateur C# (`CS` et `WASM`) et de ChilloutVR (`CVR`), la fenêtre Console d’Unity indique pourquoi le CCK n’a pas pu compiler le module, et le fichier `Player.log` consigne ce qui se passe en jeu. Corrigez d’abord toutes les erreurs signalées par le validateur, puis consultez la fenêtre Console en cas d’échec de la compilation. Si le script compile mais ne fonctionne pas en jeu, récupérez `Player.log` avant de relancer le jeu.

## Origine des erreurs [#where-errors-come-from]

De la validation à l’exécution en jeu, le script passe par trois étapes de contrôle. Les problèmes relevés à chacune sont signalés à des endroits différents.

| Étape | Où regarder | Codes ou messages | Problèmes détectés |
| --- | --- | --- | --- |
| 1. Validateur | [Validateur de scripts](validator.mdx), `POST https://cvr.wiki/api/validate` ou l’outil MCP `validate_script` | `CS####`, `WASM####` (source `roslyn`) et `CVR####` (source `cvr`) | Erreurs C# détectées en compilant avec le module WASM 0.0.86 du CCK et son générateur de code source. Le validateur vérifie aussi les règles propres à ChilloutVR, comme les API non exposées, les appels réservés aux mondes dans les props et les avatars, les composants retirés ou l’absence de `partial` ou de `[ExternallyVisible]`. |
| 2. Compilation par le CCK dans Unity | Console Unity, puis boîte de dialogue « Script Compilation Failed » | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | Mêmes erreurs de compilation, mais sur l’ensemble des scripts que le CCK rassemble, ainsi que les problèmes de téléchargement et d’installation de la chaîne d’outils. |
| 3. Exécution en jeu | `Player.log` dans le dossier de données du jeu | `WasmAccessDeniedException`, `TrapException`, `No WasmModuleAsset found` et autres | Contrôles d’accès, dépassements du budget de calcul, garde-fous, modules manquants, autorisations des mondes, erreurs réseau et messages que vous écrivez avec `Debug.Log`. |

Suivez l’ordre du tableau, car une erreur relevée par le validateur entraîne aussi l’échec de la compilation par le CCK. Même après une validation et une compilation réussies, le script peut rester sans effet en jeu. À ce stade, seul le journal du jeu permet de poursuivre le diagnostic.

## Contrôles propres à ChilloutVR (codes CVR) [#chilloutvr-checks-cvr-ids]

Le validateur associe ces codes à `source: "cvr"`, et chaque code a une signification fixe. En mode automatique, le validateur applique le premier niveau de gravité indiqué dans le tableau. La sélection explicite d’un type de contenu (`world`, `prop` ou `avatar`) fait passer les contrôles propres à ce type (`CVR0101` à `CVR0104`) au second niveau indiqué.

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

Dans la réponse, `success` vaut faux dès que l’une des deux sources signale une erreur. Comme les contrôles CVR analysent les fichiers un à un, un type déclaré dans un autre script peut déclencher `CVR0014` ou `CVR0015` si tous les fichiers ne sont pas transmis ensemble dans `files`.

## Diagnostics du compilateur C# [#c-compiler-errors]

Le validateur compile le script avec le module WASM du CCK. Ses diagnostics `roslyn` correspondent donc aux erreurs qu’Unity affiche lorsque le CCK compile le contenu. Pour les erreurs les plus courantes, le tableau reprend les messages du validateur et explique leur cause dans ChilloutVR.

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

La compilation se poursuit malgré les avertissements comme `CS0169`, qui signale un champ inutilisé. Dans la version 0.0.86 du module WASM du CCK, le générateur de code source ne définit qu’un code de diagnostic, `WASM0001`.

## Erreurs de compilation dans Unity [#build-errors-in-unity]

Lors de la compilation ou de l’envoi d’un contenu, le CCK rassemble les scripts, installe au besoin la chaîne d’outils, puis lance `dotnet publish`. La page [Chaîne de compilation](build-pipeline.md) détaille ces étapes et le projet qu’elles génèrent. Les messages ci-dessous permettent de repérer l’étape en cause en cas d’échec.

La barre de progression affiche le nom de l’étape en cours. Les libellés « Installing .NET SDK », « Installing WASI SDK » et « Installing CCK Wasm Module » correspondent à des téléchargements effectués une seule fois dans `ChilloutVR/CVRBuildTools/`, sous le dossier local des données d’application. Les libellés « Compiling Wasm » et « Compiling Scripts » s’affichent pendant la compilation proprement dite, qui est terminée lorsque le libellé « Importing Compiled Wasm Module » apparaît.

Le type `WasmBuildUtility`, dans `Assembly-CSharp-Editor.dll`, lit ligne par ligne la sortie standard et la sortie d’erreur standard du compilateur. Le CCK classe chaque ligne contenant `: warning ` comme un avertissement et chaque ligne contenant `: error ` comme une erreur, quel que soit le code. Cette règle s’applique aussi bien aux lignes `error CS` et `error NETSDK` qu’aux lignes `error WASM0001` du générateur de code source. Dès qu’une ligne d’erreur est détectée ou que `dotnet publish` renvoie un code de sortie différent de 0, la compilation échoue. Le CCK lève alors une `WasmCompilationException` qui contient le code de sortie et toutes les lignes de sortie à l’exception des avertissements, puis affiche la boîte de dialogue « Script Compilation Failed » avec le message « Check logs for more info. » Pour connaître la cause de l’échec, consultez les lignes rouges de la fenêtre Console et le texte de l’exception.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

Repérez le code de diagnostic dans les tableaux précédents ou collez le script dans le validateur, qui signalera la même erreur en précisant sa ligne et sa colonne.

Les lignes de sortie qui ne sont ni des avertissements ni des erreurs s’affichent dans la fenêtre Console uniquement lorsque l’option « Verbose Wasm Build » est activée dans l’onglet Settings du panneau de contrôle du CCK. En cas d’échec, le texte de l’exception reprend ces lignes quel que soit le réglage. Même si le script compile, l’absence de `Assets/WasmModule.wasm` ou un échec de son importation interrompt la compilation du contenu avec une `FileNotFoundException` qui nomme le fichier.

Avant la version 4.0.3-Preview.2-WASM, le CCK ne traitait comme erreurs que les lignes `error CS` et `error NETSDK` et ne tenait pas compte du code de sortie. Une erreur `WASM0001` laissait donc la compilation se poursuivre avec le fichier `Assets/WasmModule.wasm` déjà présent, s’il existait. Le contenu compilé avec une ancienne version du CCK peut ainsi embarquer un module obsolète ou être dépourvu de module. Recompilez avec la version actuelle du CCK si une modification du script reste sans effet en jeu ou si le journal contient le message `No WasmModuleAsset found`.

En cas de problème de téléchargement, le CCK affiche `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` ou `Failed to install latest CCK Wasm Module`, puis l’exception, généralement due à une erreur réseau pendant le téléchargement, et la même boîte de dialogue. Vérifiez que l’éditeur peut accéder à `dot.net`, `github.com` et `files.chilloutvr.net` avant de relancer la compilation. Le CCK contrôle le code de sortie du script d’installation de .NET et celui de la commande `tar` qui extrait le SDK WASI. Si l’une de ces opérations échoue, le CCK lève une exception qui indique la commande en cause, son code de sortie et le texte qu’elle a produit. Si l’installation laisse un dossier inutilisable, supprimez `local-dotnet` dans `CVRBuildTools`, puis relancez la compilation. Procédez de même si le dossier en cause est `wasi-sdk` ou `CCKWasmModule`. Le CCK installe la chaîne d’outils uniquement dans l’éditeur Unity sous Windows et Linux. Si la première compilation se bloque ou si l’erreur `NETSDK1005` apparaît, consultez la [rubrique Dépannage consacrée à la compilation](troubleshooting.md#build-time).

Pendant la compilation, le CCK inscrit également une ligne `[RewireUnityEvents]` pour chaque appel persistant d’un UnityEvent qui cible un script, par exemple `Door.Open() -> TriggerScriptEvent`. Si un bouton reste sans effet, recherchez la cible de son appel parmi ces lignes. Une ligne qui se termine par `-> no-op (disabled)` ou un avertissement `Unhandled argument mode` explique alors pourquoi l’appel reste sans effet. La page [Redirection des événements Unity](unity-events-rewiring.md) détaille ce mécanisme.

En mode test du CCK, le module s’exécute dans l’éditeur, où la fenêtre Console affiche les messages de `Debug.Log`. Utilisez ce mode pour les vérifications rapides, puis confirmez le résultat en jeu, car les règles de propriété et les contrôles d’accès y diffèrent, en particulier pour les scripts d’avatar. La page [Autorisations](permissions.md) explique ces différences.

## Débogage en jeu [#runtime-debugging-in-the-game]

Une fois le contenu chargé en jeu, le journal d’exécution d’Unity recueille tous les messages émis par l’hôte et par le script. La page [Journaux du jeu](/logs/) présente le journal dans son ensemble, tandis que cette rubrique détaille les traces qu’y laissent les scripts WASM.

### Emplacement du journal [#where-the-log-is]

La version actuelle du jeu enregistre `Player.log` dans le dossier de données persistantes d’Unity, qui correspond pour ChilloutVR au dossier `ChilloutVR\ChilloutVR` sous `AppData\LocalLow`. Le chemin affiché dans les messages d’erreur du jeu est `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`.

| Système | Dossier |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux avec Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` dans la bibliothèque Steam où le jeu est installé |

À chaque lancement du jeu, Unity crée un nouveau `Player.log` et renomme le journal de la session précédente en `Player-prev.log`. Récupérez le journal avant de relancer le jeu. Après un premier redémarrage, les traces de la session où le problème est survenu se trouvent encore dans `Player-prev.log`, qu’un deuxième redémarrage remplacera.

### Accès au dossier des journaux [#opening-the-logs-folder]

Dans le menu principal, ouvrez Settings, sélectionnez la catégorie Support, puis cliquez sur « Open Logs Folder ». Sous Windows, le bouton ouvre l’Explorateur de fichiers et sélectionne `Player.log`. Sous Proton, il lance l’Explorateur de Wine sans nécessairement ouvrir le gestionnaire de fichiers du bureau. Il est alors plus simple de se rendre directement dans le dossier indiqué plus haut.

### Lecture du journal [#what-the-log-looks-like]

Le jeu ajoute à ses propres messages un horodatage et le nom de la méthode qui les a émis, comme dans `2026-12-08 21:44:10 (WasmScriptingBridge.Initialize:36 | Info) Scene loaded, setting up Wasm scripting for all objects.` Les messages issus de la classe `Debug` d’Unity s’affichent sans horodatage, souvent suivis de quelques lignes de la trace de la pile d’appels.

Disponibles pour tous les types de contenu, les méthodes `Debug.Log`, `Debug.LogWarning` et `Debug.LogError` transmettent le texte sans modification aux méthodes `Debug.Log`, `LogWarning` et `LogError` d’Unity. Le journal n’indiquant pas quel script a émis le message, ajoutez au début de chaque message une étiquette facile à retrouver, comme `[Door]`. Pour savoir ce qui se passe à cet endroit du script, consignez aussi les valeurs dont il dépend, comme le contexte de propriétaire, les identifiants des joueurs ou le résultat de `WorldPermissions.CurrentPermissions`.

Lorsqu’une liaison lève une exception, l’hôte écrit dans le journal le message `<import> threw <ExceptionType>, dispatching to the wasm module to handle.` ainsi que l’exception complète, puis transmet celle-ci au script, qui peut l’intercepter. Le nom de la fonction importée, par exemple `FileStorage_fn_FileExists_1`, permet d’identifier l’API en cause. Si le script laisse remonter l’exception, le même message réapparaît généralement juste après, précédé d’une adresse hexadécimale.

### Lignes à rechercher dans le journal [#log-lines-to-search-for]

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

Le journal ne signale ni les appels réservés aux mondes qui restent sans effet dans un prop ou un avatar, ni les messages réseau que le jeu écarte parce qu’ils dépassent 8 113 octets ou feraient dépasser la limite de 256 Ko de la file d’attente. Lorsqu’un UnityEvent cible une méthode dépourvue de l’attribut `[ExternallyVisible]`, celle-ci n’est jamais appelée, là encore sans laisser de trace. Dans ces cas, le diagnostic repose uniquement sur le validateur et sur les messages de `Debug.Log` munis d’une étiquette.

## Procédure pour les assistants IA [#for-ai-assistants]

Pour toute demande d’écriture d’un script ChilloutVR, appliquez systématiquement la procédure suivante.

1. Demandez ou déterminez si le script est destiné à un monde, à un prop ou à un avatar, puisque les API disponibles dépendent du type de contenu.
2. Limitez le script aux API documentées en vérifiant chaque membre CVR ou Unity dans l’explorateur des [Liaisons disponibles](api/bindings-surface.mdx), sur la page [Fonctions hôtes de CVR](api/cvr-bindings.md) ou dans le validateur. N’inventez aucune API, surcharge ou fonction utilitaire.
3. Si cvr.wiki est accessible, soumettez le script au validateur soit en appelant l’outil `validate_script` sur le serveur MCP à l’adresse `https://cvr.wiki/api/mcp`, soit en utilisant `POST https://cvr.wiki/api/validate` avec un en-tête `User-Agent` qui identifie le client utilisé. Renseignez le type de contenu dans `target` et regroupez dans `files` les scripts qui font référence les uns aux autres. Corrigez toutes les erreurs signalées, puis relancez la validation jusqu’à ce que `success` vaille vrai. Si `compiler` vaut `unavailable`, précisez que la compilation C# n’a pas pu être vérifiée.
4. Si cvr.wiki est inaccessible, ne multipliez pas les tentatives. De nombreux bacs à sable pour assistants IA limitent l’accès à une liste fixe de sites, si bien que la requête échoue avant même de quitter l’environnement. Transmettez le script à la personne et demandez-lui de le coller dans le [Validateur de scripts](validator.mdx), puis de communiquer les erreurs éventuelles. Sur claude.ai, elle peut aussi ajouter `cvr.wiki` à la liste des domaines autorisés dans ses paramètres ou configurer `https://cvr.wiki/api/mcp` comme connecteur personnalisé.
5. Examinez aussi les avertissements. Les codes `CVR0101`, `CVR0102` et `CVR0103` indiquent qu’un script qui compile peut rester sans effet ou échouer dans certains types de contenu, tandis que `CVR0018` et `CVR0021` signalent l’absence de l’attribut `[ExternallyVisible]`.
6. Appuyez-vous sur `summary` pour indiquer à la personne dans quels types de contenu le script fonctionne et quels réglages sont nécessaires dans la fenêtre Inspector (liaison des UnityEvents, `includedScripts`, autorisations du monde).

Lorsque la personne signale qu’un script compile mais ne fonctionne pas en jeu, demandez-lui le journal avant d’avancer une cause.

1. Demandez-lui si le script se trouve dans un monde, un prop ou un avatar et si elle est propriétaire du contenu, par exemple parce qu’elle a fait apparaître le prop ou envoyé le monde. Demandez-lui aussi quel comportement elle attendait et ce qu’elle a observé.
2. Servez-vous du message ci-dessous pour lui indiquer comment récupérer le journal.
3. Recherchez dans le journal les messages répertoriés dans le [tableau ci-dessus](#log-lines-to-search-for), les étiquettes des messages émis par les appels à `Debug.Log`, ainsi que les noms des classes et des méthodes du script.
4. Si le journal ne fournit aucun indice, ajoutez des appels à `Debug.Log` avec des messages étiquetés autour de la partie du code en cause, validez de nouveau le script, puis demandez le journal de la nouvelle session.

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

Une compilation réussie ne suffit pas pour affirmer que le script fonctionne, car le validateur n’a accès ni à la scène, ni aux liaisons configurées dans la fenêtre Inspector, ni aux autres joueurs. Recommandez uniquement les API dont la présence a été vérifiée dans l’explorateur des Liaisons disponibles ou dans le validateur et, dans la réponse à la personne, citez seulement les lignes pertinentes du journal.

## Ressources connexes [#related]

La page du [Validateur de scripts](validator.mdx) donne accès à l’éditeur ainsi qu’à la référence de l’API. La page [Dépannage](troubleshooting.md) classe les problèmes courants par symptôme, tandis que la [Chaîne de compilation](build-pipeline.md) décrit comment le CCK compile le contenu. Les règles qui permettent d’interpréter les messages du journal sont détaillées dans les pages [Limites](limits.md), [Autorisations](permissions.md), [Cycle de vie à l’exécution](runtime-lifecycle.md) et [Réseau](networking.md). Les consignes propres aux assistants figurent sur la page [Écriture de scripts assistée par IA](ai-assisted-authoring.md).
