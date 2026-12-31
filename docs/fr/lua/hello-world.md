---
title: "Premier script Lua"
description: "Écriture d’un premier script Lua dans ChilloutVR, envoi d’un prop qui affiche « Hello, world! » et consultation du message en jeu, avec les notions de base du langage."
tags: [lua, tutorial]
sourceHash: "2d783b45639c"
---

Le premier script de cet exemple s’exécute sur un prop en forme de cube qui affiche « Hello, world! » à son apparition. Ajoutez au cube un composant `CVR Lua ClientBehaviour`, associez-lui un nouveau script CVR Lua Script qui appelle `print("Hello, world!")` dans `Start()`, puis envoyez le cube comme prop et consultez le message en jeu. Les quelques notions de Lua nécessaires sont expliquées au fil de l’exemple.

## Configuration du cube [#set-up-the-cube]

1. Dans l’éditeur Unity, créez un cube avec *GameObject* > *3D Object* > *Cube*.
2. Sélectionnez le cube, cliquez sur *Add Component* et ajoutez le composant *CVR Spawnable*. Le cube devient ainsi un prop.
3. Cliquez de nouveau sur *Add Component*, recherchez `Lua` et sélectionnez *CVR Lua ClientBehaviour* (sous *ChilloutVR*). Ce composant contient et exécute le script.

Le composant présente deux rubriques. Lua Script contient l’option « Run only for Prop's Spawner », activée par défaut pour que seul le joueur qui a fait apparaître le prop exécute le script, ainsi que le champ Script Asset et un aperçu du texte du script. La rubrique Bound Objects permet de répertorier les autres objets dont le script a besoin. Cet exemple n’en utilise aucun.

## Création du script [#create-the-script]

1. Créez un dossier pour les scripts, par exemple `Lua/Hello World`. Il est facultatif, mais facilite l’organisation du projet.
2. Faites un clic droit sur le dossier et sélectionnez *Create* > *CVR Lua Script*.
3. Nommez le fichier `helloworld.lua` et faites-le glisser dans le champ Script Asset du composant.
4. Ouvrez le dossier du projet (le dossier parent d’`Assets`) dans VSCode, puis ouvrez `helloworld.lua`. Si VSCode reste à configurer, consultez la page [Premiers pas avec Lua](/lua/getting-started/).

## Contenu du modèle [#what-the-template-contains]

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

Le modèle fait déjà appel à deux notions de Lua, les fonctions et les commentaires.

Une *fonction* commence par le mot-clé `function` suivi d’un nom sans espace, qui ne peut pas commencer par un chiffre. Viennent ensuite zéro ou plusieurs *arguments* entre parenthèses, les *instructions* à exécuter, puis le mot-clé `end`. Une fonction peut recevoir des arguments de différents types, comme des *nombres*, des *chaînes de caractères* (du texte) ou des *tables* (des listes ou des structures clé-valeur), et peut *renvoyer* une valeur.

Deux traits d’union (`--`) introduisent un *commentaire*. L’interpréteur ignore les commentaires, qui servent uniquement aux personnes qui lisent le code.

`Start` et `Update` sont des *événements*, c’est-à-dire des fonctions portant un nom particulier que le jeu appelle automatiquement. Comme un composant Unity de type `MonoBehaviour`, le script démarre au chargement de l’avatar, du prop ou de l’objet du monde et reste en place jusqu’à la destruction de cet objet. Le jeu appelle `Start()` une fois au démarrage du script, puis `Update()` à chaque image tant que le composant est activé. La page [Événements](/lua/api/events/) répertorie toutes les fonctions que le jeu peut appeler.

## Affichage du message [#print-the-message]

Ajoutez un appel à `print` dans `Start()` et supprimez la fonction vide `Update()`, inutile dans cet exemple.

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end
```

`print` est une fonction intégrée. Dans ChilloutVR, elle écrit le message dans le journal du script, consultable en jeu.

Lorsque l’unique argument est une chaîne littérale, Lua permet d’omettre les parenthèses. Ainsi, `print "Hello, world!"` correspond au même appel. Ce type de raccourci s’appelle le *sucre syntaxique*.

Les arguments sont *positionnels*, ce qui signifie que la première valeur transmise correspond au premier paramètre de la fonction, la deuxième au deuxième, et ainsi de suite.

Enregistrez le fichier et revenez dans Unity. L’aperçu du script dans le composant affiche la nouvelle ligne, signe que Unity a pris en compte la modification.

## Envoi et test [#upload-and-test]

1. Vérifiez que le jeu utilise la branche Steam public-scripting ou public-nightly, car la branche par défaut n’exécute pas les scripts.
2. Envoyez le cube comme prop à l’aide du CCK.
3. En jeu, faites apparaître le prop.
4. Ouvrez le menu principal et consultez la console Lua. Elle répertorie les scripts en cours d’exécution par nom de ressource de script. Sélectionnez `helloworld`, dont le journal affiche `print: Hello, world!`.

La même ligne figure dans le fichier `Player.log` du jeu, avec le préfixe `[Lua]` suivi du chemin et du nom du cube.

```text
[Lua] /<path of the object>:Client Lua[<object name>]: print: Hello, world!
```

La page [Journaux du jeu](/logs/) indique où trouver `Player.log`.

Tant que l’option « Run only for Prop's Spawner » est activée, seule la copie du jeu du joueur qui a fait apparaître le cube exécute le script. Un ami qui voit le cube ne l’exécute pas et son journal ne reçoit aucun message. Désactivez l’option pour que chaque joueur dont le filtre de contenu autorise les scripts sur ce prop exécute sa propre copie et obtienne son propre message. Avec les réglages par défaut, cela concerne uniquement les amis du joueur qui a fait apparaître le prop, car le filtre Scripts des props bloque les scripts sur les props des joueurs qui ne sont pas des amis.

## Que faire si aucun message ne s’affiche ? [#if-nothing-shows-up]

Vérifiez que le champ Script Asset du composant est renseigné, que l’aperçu affiche bien le code et que le jeu utilise une branche qui prend en charge les scripts. Cherchez ensuite dans la console Lua une entrée commençant par `Syntax Error:` (dans `Player.log`, le même texte suit le préfixe `[Lua] ...:`). Elle indique que l’analyse syntaxique a échoué et qu’aucune instruction du script n’a été exécutée. Une entrée commençant par `Script Runtime Exception (Deferred):` indique que le script a été analysé, mais qu’une erreur s’est produite dans un événement tel que `Start`, par exemple lors de l’appel d’une fonction dont le nom est mal orthographié, comme `prnt`. Le message précise le chemin du script et le numéro de ligne. Le script reste arrêté jusqu’à ce que le prop apparaisse de nouveau. Les scripts des props que le joueur a lui-même fait apparaître passent le filtre de contenu, sauf si le filtre Scripts des props est réglé pour bloquer tout le monde.
