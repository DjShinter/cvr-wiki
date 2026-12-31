---
title: "Cube farceur"
description: "Un script de prop qui fait tourner un cube autour d’un axe aléatoire et le déplace toutes les 10 secondes vers un point choisi au hasard à proximité."
tags: [lua, example]
sourceHash: "c2ffbb3623db"
---

Ce prop tourne autour d’un axe choisi au hasard. Toutes les 10 secondes, il saute vers un point aléatoire près de sa position initiale et change d’axe de rotation. Ce premier cas de test de l’équipe chargée des scripts illustre la structure de la plupart des scripts. L’initialisation se fait dans `Start`, puis le Transform du contenu est légèrement modifié à chaque image dans `Update`.

## Configuration [#setup]

1. Créez un cube et ajoutez-lui un composant `CVR Spawnable` pour en faire la racine du prop.
2. Ajoutez un composant `CVR Lua ClientBehaviour` au même cube. Laissez l’option Run only for Prop's Spawner activée.
3. Créez un CVR Lua Script nommé `funnycube.lua` avec le code ci-dessous et faites-le glisser dans le champ Script Asset.
4. Envoyez le cube en tant que prop.

## Code [#code]

```lua
-- First use case from the scripting team's notes: a cube that spins on a random
-- axis and jumps to a random spot near its start every 10 seconds.
UnityEngine = require("UnityEngine")

local Time = UnityEngine.Time
local UnityRandom = UnityEngine.Random

local SPIN_DEGREES_PER_SECOND = 90
local AXES = {
    UnityEngine.Vector3(1, 0, 0), UnityEngine.Vector3(0, 1, 0), UnityEngine.Vector3(0, 0, 1),
    UnityEngine.Vector3(-1, 0, 0), UnityEngine.Vector3(0, -1, 0), UnityEngine.Vector3(0, 0, -1),
}

local originalPosition = nil
local rotationAxis = nil
local nextChange = 0.0

function Start()
    math.randomseed(math.floor(Time.realtimeSinceStartup))
    -- Reading a position gives a copy, so this keeps the starting point.
    originalPosition = transform.position
    print("Funny Cube started")
end

function Update()
    if Time.realtimeSinceStartup > nextChange then
        rotationAxis = AXES[math.random(1, #AXES)]
        transform.position = originalPosition + UnityRandom.insideUnitSphere
        nextChange = Time.realtimeSinceStartup + 10.0
    end
    -- Scale by deltaTime so the cube spins at the same speed at any frame rate.
    transform.Rotate(rotationAxis * (SPIN_DEGREES_PER_SECOND * Time.deltaTime))
end
```

## Fonctionnement [#how-it-works]

Le composant se trouve sur la racine du prop. Le `transform` représente donc l’ensemble du prop, et le script peut le déplacer puisqu’il fait partie de son propre contenu. Si le composant se trouvait sur un objet enfant, seul cet enfant se déplacerait.

`transform.position` est une valeur dont la lecture renvoie une copie. C’est pourquoi `originalPosition` conserve le point de départ pendant les déplacements du cube. Les vecteurs acceptent les opérateurs `+` et `*`. La nouvelle position correspond donc au point de départ auquel s’ajoute un décalage aléatoire dans une sphère de 1 m de rayon. La rotation à chaque image est le produit de l’axe par l’angle de rotation en degrés pour cette image.

Tout est déclaré avec `local`, à l’exception des fonctions d’événement, que le jeu doit pouvoir retrouver, et de `UnityEngine`. Cela empêche les autres scripts de lire ou de modifier l’état du cube.

Dans les anciennes versions de cet exemple, le script appelait `ForceUpdate()` sur le composant `CVRSpawnable` du prop à chaque image pour le synchroniser. Dans la version actuelle du jeu, cet appel reste sans effet et existe uniquement pour permettre le chargement des anciens scripts. Il est donc omis dans cet exemple.

## Test [#test-it]

Faites apparaître le prop. Il commence à tourner, saute toutes les 10 secondes et la console Lua du menu principal affiche `print: Funny Cube started` pour `funnycube`.

Seul le client du joueur qui a fait apparaître le prop exécute le script, puisque l’option Run only for Prop's Spawner est activée. Tous les joueurs voient néanmoins le cube bouger. Le client déplace la racine du prop et la synchronisation de sa position répercute chaque rotation et chaque saut aux autres joueurs. Demandez à un ami d’observer le prop pour le vérifier. Laissez cette option activée pour un tel script. Si elle est désactivée, chaque joueur déplace sa copie du même prop synchronisé selon ses propres choix aléatoires et les copies écrasent sans cesse leurs modifications respectives.
