---
title: "Désactivation d’un GameObject dans l’instance d’accueil"
description: "Masquage d’un GameObject du contenu lorsque le joueur local se trouve dans une instance d’accueil hors ligne, à l’aide de InstancesAPI.IsHomeInstance et d’un objet lié."
tags: [lua, example]
sourceHash: "67106baf3dd7"
---

Ce script masque un GameObject dans une instance d’accueil hors ligne, par exemple un panneau invitant à visiter le monde alors que le joueur s’y trouve déjà. Il montre comment accéder à un autre objet par le biais d’un objet lié, vérifier la liaison et lire l’état de l’instance avec `InstancesAPI`.

Il fonctionne sur un avatar, un prop ou un monde, à condition que l’objet à masquer appartienne au même contenu. En effet, `SetActive` agit uniquement sur les objets du contenu auquel appartient le script.

## Configuration [#setup]

1. Ajoutez un composant `CVR Lua ClientBehaviour` à n’importe quel GameObject du contenu.
2. Dans Bound Objects, cliquez sur Add Bound Object, saisissez `TargetGameObject` comme nom et faites glisser l’objet à masquer dans le champ de valeur.
3. Créez un CVR Lua Script avec le code ci-dessous et faites-le glisser dans Script Asset.

## Code [#code]

```lua
-- Start is called before the first frame update
function Start()
    -- Get the bound GameObject
    local targetGameObject = BoundObjects.TargetGameObject
    if not targetGameObject then
        print("Error! Target GameObject not bound.")
        return
    end

    -- Check if the current instance is the home instance
    local isHomeInstance = InstancesAPI.IsHomeInstance

    if isHomeInstance then
        targetGameObject.SetActive(false)
        print("The current instance is the home instance. Disabling the target GameObject.")
    else
        print("The current instance is not the home instance. The target GameObject remains active.")
    end
end
```

## Fonctionnement [#how-it-works]

`BoundObjects.TargetGameObject` vaut `nil` si l’entrée est vide ou désigne un objet extérieur au contenu. Le script la vérifie donc d’abord et affiche un message si elle est invalide. Sans cette vérification, un appel à `SetActive` sur `nil` provoquerait une erreur et interromprait le script.

`InstancesAPI.IsHomeInstance` vaut `true` uniquement dans une instance d’accueil hors ligne. Il s’agit de la copie du monde d’accueil que le jeu charge sans se connecter à un serveur, par exemple lorsque Home Instance Privacy (Settings, General) est réglé sur Offline ou que le jeu ne parvient pas à créer une instance en ligne pour le joueur. Avec tout autre réglage de confidentialité, le lancement du jeu ou le retour à l’accueil crée une instance en ligne du monde d’accueil. La valeur y est alors `false`, comme dans toute autre instance. Le script la lit une seule fois, dans `Start`, et le résultat dépend donc de l’instance dans laquelle le contenu a été chargé.

La modification intervient uniquement sur les clients qui exécutent le script. Dans un monde, chaque joueur exécute le script et vérifie s’il se trouve dans son instance d’accueil. Sur un avatar ou un prop dont l’option d’exécution est activée, seul le propriétaire exécute le script. L’objet est donc masqué uniquement sur son écran.

## Test [#test-it]

Définissez un monde qui contient l’objet comme monde d’accueil ou amenez-y l’avatar ou le prop. Réglez Home Instance Privacy sur Offline et retournez à l’accueil. L’objet est masqué et la console Lua affiche le message « Disabling ». Dans toute instance en ligne, y compris celle créée lors du retour à l’accueil avec un autre réglage de confidentialité, l’objet demeure visible et la console affiche l’autre message. Si le message « Target GameObject not bound » apparaît, vérifiez l’entrée Bound Objects et consultez le journal du script pour en déterminer la cause.
