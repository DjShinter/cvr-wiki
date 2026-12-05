---
title: "Votre premier script Lua"
description: 'Écrivez un premier script Lua pour ChilloutVR qui affiche "Hello, world!" depuis un prop et découvrez les bases du langage.'
tags: [lua, tutorial]
sourceHash: "b842d4249a8b"
---

Pour votre premier script, vous allez créer un cube qui affiche « Hello, world! » quand vous le faites apparaître. Ajoutez un `CVRLuaClientBehaviour` au cube, assignez-lui un nouveau CVR Lua Script qui appelle `print("Hello, world!")` dans `Start()`, puis envoyez le cube comme prop. Ce premier exemple vous fera découvrir les bases de Lua.

## Le composant

Le composant `CVRLuaClientBehaviour` contient et exécute le script.

1. Dans l’éditeur Unity, créez un cube via *GameObject* > *3D Object* > *Cube*.
2. Sélectionnez le cube.
3. Cliquez sur *Add Component* au bas de l’Inspector, recherchez `cvrlua` et choisissez *CVR Lua Client Behaviour*.

## Le script

1. Créez un dossier pour regrouper vos scripts, par exemple `Lua/Hello World`. Ce dossier est facultatif.
2. Faites un clic droit sur le dossier, puis choisissez *Create* > *CVR Lua Script*.
3. Nommez le fichier `helloworld.lua` et assignez-le au champ de script du composant.
4. Ouvrez le dossier de votre projet (le dossier parent d’`Assets`) dans VSCode, puis ouvrez `helloworld.lua`. Si vous devez encore configurer VSCode, consultez [Premiers pas avec Lua](/lua/getting-started/).

## Ce que contient le modèle

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

Le modèle utilise déjà deux éléments de Lua, les fonctions et les commentaires.

Une *fonction* commence par le mot-clé `function` suivi de son nom. Ce nom ne contient aucune espace et ne peut pas commencer par un chiffre. Viennent ensuite les parenthèses, qui contiennent zéro ou plusieurs *arguments*, puis les *instructions* à exécuter et enfin `end`. Une fonction peut recevoir plusieurs types d’arguments, comme des *nombres*, des *chaînes* de caractères et des *tables* (des listes ou des associations clé-valeur). Elle peut aussi *renvoyer* une valeur.

Deux tirets (`--`) ouvrent un *commentaire*. L’interpréteur ignore les commentaires, qui servent à expliquer le code aux personnes qui le lisent.

Comme pour un `MonoBehaviour` de Unity, le composant de script Lua démarre quand CVR instancie l’avatar, le prop ou l’objet du monde auquel vous l’avez ajouté. Il existe tant que cet objet existe. CVR appelle `Start()` une fois au démarrage du script, puis `Update()` à chaque image tant que le composant est actif. La page [Événements](/lua/api/events/) répertorie toutes les fonctions que CVR peut appeler.

## Afficher le message

Ajoutez un appel à `print` dans `Start()`.

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end

-- Update is called once per frame
function Update()

end
```

`print` est une fonction intégrée à Lua. Dans CVR, elle écrit le message dans le journal du jeu et dans la console de scripts en jeu.

Quand le seul argument est une chaîne littérale, vous pouvez omettre les parenthèses. En Lua, `print "Hello, world!"` produit donc le même résultat. On appelle ces raccourcis du *sucre syntaxique*.

Les arguments sont *positionnels*. La première valeur passée correspond au premier paramètre de la fonction, la deuxième au deuxième paramètre, et ainsi de suite.

## Envoyer le prop

Ajoutez un `CVRSpawnable` au cube, puis envoyez-le comme prop. Lorsque vous le faites apparaître en jeu, « Hello, world! » s’affiche dans le journal du jeu et dans la console de scripts.
