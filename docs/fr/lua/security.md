---
title: "Consignes de sécurité pour les créateurs"
description: "Modèle de menace et règles de conception des scripts Lua pour ChilloutVR. Méfiez-vous du client, limitez la portée et gardez les secrets hors des scripts."
tags: [lua, security]
sourceHash: "597a856c13e2"
---

Chaque client reçoit votre script en clair et l’exécute sur une machine que le joueur contrôle. Un script ne peut donc ni garder un secret ni se fier à son propre état. L’environnement d’exécution empêche les scripts de sortir du bac à sable, mais une erreur de conception peut quand même exposer vos données.

## Modèle de menace

CVR exécute Lua côté client via [MoonSharp](https://moonsharp.org). Les accès suivent le modèle à quatre axes décrit dans [Contexte et autorisations](/lua/api/context-and-permissions/). Chaque client qui charge votre contenu reçoit tous les octets du script, et ses variables résident dans la mémoire de la machine du joueur. Celui-ci peut donc les lire, les modifier ou remplacer le script entier. La version actuelle du jeu ne propose aucun module réseau Lua qui permettrait à des scripts de communiquer entre clients.

Ce fonctionnement impose quelques règles.

1. Ne faites jamais confiance au client. Partez du principe qu’un client peut falsifier tout ce qu’il transmet, y compris les commandes, les paramètres d’Animator ou le contenu du stockage. La [règle 0](#rule-0-never-trust-the-client) présente un exemple.
2. Limitez autant que possible la portée. D’autres scripts peuvent lire vos variables globales et appeler vos fonctions globales via `CallGlobalFunction`. Utilisez donc `local` comme indiqué dans la [règle 1](#rule-1-scope).
3. Adaptez le contrôle à l’action. Un effet purement visuel peut se passer de validation. Pour accorder quelque chose de valeur, il vous faut une source fiable extérieure au script. Lua côté client n’en fournit aucune.

## Identité et propriété

Pour vos listes d’autorisation et les contrôles réservés au propriétaire, utilisez `Player.UserID`. Un `Player.Username` peut changer ou être confondu avec un autre nom.

Sur les avatars et les props, vérifiez les variables globales `IsWornByMe` et `IsSpawnedByMe` avant d’exécuter du code réservé au propriétaire. Les appels réservés au propriétaire, comme `SetFlight`, `Respawn` et `SwitchAvatar`, ainsi que les écritures dans le stockage, lèvent déjà une exception si le joueur n’est pas propriétaire. Chaque client évalue ces contrôles localement, si bien qu’un client modifié peut les ignorer.

## Stockage persistant [#persistence]

`Storage.Public` est un fichier JSON en clair que le joueur peut modifier. `Storage.Private` est chiffré, mais reste sur la machine du joueur. Seul le joueur local propriétaire du contenu peut écrire dans ces espaces (voir [Stockage](/lua/api/storage/)). Un joueur peut supprimer, copier ou restaurer ses fichiers, donc aucun des deux espaces ne peut servir de preuve.

## À garder hors des scripts

Toute personne qui extrait le paquet de contenu peut lire les secrets écrits en dur dans le script, qu’il s’agisse de clés, de jetons ou de mots de passe. Les masquer dans le code ne suffit pas, comme le montre la [règle 0](#rule-0-never-trust-the-client).

Écartez aussi ce que vous préféreriez garder pour vous, par exemple les indicateurs de débogage, les modes de test cachés ou les commentaires sur d’autres personnes.

## Mesures qui fonctionnent

Pour vérifier que le joueur a saisi le bon code, utilisez des empreintes. Comparez l’empreinte de la saisie à une empreinte enregistrée. Le code lui-même reste ainsi absent du script.

Limitez la taille des données reçues et imposez-leur un format précis. Moins une fonction accepte de formats, plus les données sont faciles à valider.

Limitez aussi la fréquence des appels. Un autre script peut appeler n’importe quelle fonction globale. Fixez donc une fréquence maximale pour les traitements coûteux.

## Règle 0. Ne faites jamais confiance au client [#rule-0-never-trust-the-client]

:::caution
Une personne suffisamment motivée peut modifier son client. Partez toujours du principe que les joueurs peuvent lire et modifier les scripts exécutés côté client.
:::

Prenons le cas d’un clavier à code qui commande l’ouverture d’une porte.

### Écrire le code en clair

La version la plus simple stocke le code dans une constante.

```lua
KEYCODE = "1234"

function Start()
    BoundObjects.Text.text = ""
end

-- Called by each key, for example through Script.CallGlobalFunction("Receive", "7")
function Receive(key)
    local t = BoundObjects.Text
    if key == "C" then
        t.text = ""
        BoundObjects.DoorHandle.enabled = false
        return
    end
    if key == "E" and t.text == KEYCODE then
        BoundObjects.DoorHandle.enabled = true
        t.text = ""
        return
    end
    t.text = t.text .. key
end
```

Toute personne qui extrait le contenu peut lire `KEYCODE`.

### Masquer la constante

Masquer la constante, par exemple en obtenant `1234` par une longue suite d’opérations arithmétiques, donne une impression de sécurité. Un joueur capable de modifier le script n’a besoin que d’ajouter une ligne après l’expression qui calcule la valeur.

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

Le chiffrement pose le même problème, puisque la clé doit aussi figurer dans le script.

### Comparer des empreintes

Enregistrez une empreinte cryptographique du code, puis calculez l’empreinte de la saisie pour comparer les deux. Comme `require` charge uniquement les modules de CVR, copiez une bibliothèque de calcul d’empreintes écrite entièrement en Lua dans votre script. Vous pouvez, par exemple, utiliser l’un des modules de [plc](https://github.com/philanc/plc/tree/master).

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

Cette méthode cache le code aux personnes qui lisent le script. Un client modifié peut toutefois ignorer le contrôle et ouvrir la porte localement. Évitez donc de faire dépendre quoi que ce soit de valeur d’un simple contrôle côté client.

## Règle 1. Portée [#rule-1-scope]

D’autres scripts peuvent appeler vos fonctions globales et lire vos variables globales, comme indiqué dans [Composant de script Lua](/lua/api/lua-behaviour/). Déclarez avec `local` les fonctions et les variables qui doivent rester internes à votre script.

```lua
-- Any script that has a reference to this behaviour can call this:
function IncrementMoney(amount)
    money = money + amount
end

-- Only code in this file can call this:
local function SaferIncrementMoney(amount)
    money = money + amount
end
```

Donnez à chaque fonction et à chaque variable la portée minimale dont elle a besoin.
