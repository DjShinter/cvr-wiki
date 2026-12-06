---
title: "Premier script Lua"
description: "Les notions de base de Lua à travers un premier script ChilloutVR qui affiche « Hello, world! » depuis un prop."
tags: [lua, tutorial]
sourceHash: "b842d4249a8b"
---

Dans cet exemple, un cube affiche « Hello, world! » à son apparition en jeu. Pour le mettre en place, ajoutez au cube un composant `CVRLuaClientBehaviour` et associez-lui un nouveau script créé avec la commande CVR Lua Script. Placez l’appel `print("Hello, world!")` dans la fonction `Start()` du script, puis envoyez le cube comme prop. L’exemple explique les quelques notions de Lua nécessaires pour comprendre le code.

## Ajout du composant [#the-component]

Le script est associé au composant `CVRLuaClientBehaviour`, qui se charge de l’exécuter.

1. Dans l’éditeur Unity, choisissez *GameObject* > *3D Object* > *Cube* pour créer un cube.
2. Sélectionnez le cube.
3. Cliquez sur *Add Component* au bas de la fenêtre Inspector, recherchez `cvrlua`, puis sélectionnez *CVR Lua Client Behaviour*.

## Création du script [#the-script]

1. Créez un dossier pour regrouper les scripts, par exemple `Lua/Hello World`. Ce dossier est facultatif, mais il aide à organiser le projet.
2. Faites un clic droit sur le dossier et sélectionnez *Create* > *CVR Lua Script*.
3. Nommez le fichier `helloworld.lua`, puis affectez-le au champ du composant prévu pour le script.
4. Dans VSCode, ouvrez le dossier du projet (le dossier parent d’`Assets`), puis le fichier `helloworld.lua`. Si l’éditeur reste à configurer, suivez les étapes de la page [Premiers pas avec Lua](/lua/getting-started/).

## Contenu du modèle [#what-the-template-contains]

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

Les fonctions et les commentaires sont les deux notions de Lua que le modèle met déjà en pratique.

La définition d’une *fonction* s’ouvre sur le mot-clé `function` suivi d’un nom sans espace, dont le premier caractère ne peut pas être un chiffre. Après le nom viennent les parenthèses, qui peuvent contenir un ou plusieurs *arguments* ou rester vides, puis les *instructions* à exécuter, et enfin `end`. Une fonction peut recevoir des arguments de différents types, par exemple des *nombres*, des *chaînes de caractères* ou des *tables* (listes ou structures clé-valeur), et elle peut aussi *renvoyer* une valeur.

Les deux tirets (`--`) marquent le début d’un *commentaire*, que l’interpréteur ignore et qui sert uniquement aux personnes qui lisent le code.

Comme un `MonoBehaviour` dans Unity, le composant de script Lua démarre lorsque CVR instancie l’avatar, le prop ou l’objet du monde qui le porte et reste en place jusqu’à la destruction de cet objet. CVR appelle `Start()` une seule fois au démarrage du script, puis `Update()` à chaque image tant que le composant reste actif. La page [Événements](/lua/api/events/) répertorie toutes les fonctions que CVR peut appeler.

## Affichage du message [#print-the-message]

Ajoutez un appel à `print` dans `Start()` en suivant cet exemple.

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end

-- Update is called once per frame
function Update()

end
```

Dans CVR, la fonction intégrée `print` écrit le message à la fois dans le journal du jeu et dans la console de scripts en jeu.

Lua permet d’omettre les parenthèses lorsque le seul argument est une chaîne littérale, si bien que `print "Hello, world!"` désigne le même appel. Ce type de raccourci relève du *sucre syntaxique*.

Les arguments sont *positionnels*, ce qui signifie que la première valeur de l’appel est affectée au premier paramètre de la fonction, la deuxième au deuxième paramètre, et ainsi de suite.

## Envoi du prop [#upload]

Ajoutez un composant `CVRSpawnable` au cube, puis envoyez le cube comme prop. À son apparition en jeu, le message « Hello, world! » s’affiche dans le journal du jeu et dans la console de scripts.
