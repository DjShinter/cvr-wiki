---
title: "Sécurité des scripts Lua pour les créateurs"
description: "Principes de sécurité des scripts Lua dans ChilloutVR, avec un modèle de menace côté client, des règles de portée et des précautions pour les données sensibles."
tags: [lua, security]
sourceHash: "597a856c13e2"
---

Chaque client reçoit le script en clair et l’exécute sur une machine que contrôle le joueur, si bien que le script ne peut ni garder de secret ni se fier à son propre état. Même si l’environnement d’exécution empêche les scripts de sortir du bac à sable, une erreur de conception peut exposer les données.

## Modèle de menace [#threat-model]

CVR exécute le code Lua côté client avec [MoonSharp](https://moonsharp.org) et régit les accès selon les quatre axes décrits dans [Contexte et autorisations](/lua/api/context-and-permissions/). Chaque client qui charge le contenu reçoit le script dans son intégralité. Comme les variables résident dans la mémoire d’une machine que le joueur contrôle, celui-ci peut les lire, les modifier, voire remplacer le script entier. Dans le build actuel du jeu, l’absence de module réseau Lua prive les scripts de tout canal de communication entre clients.

Trois règles de conception découlent de ce modèle.

1. Ne faites jamais confiance au client. Considérez comme falsifiable toute donnée qu’il fournit, qu’il s’agisse des commandes du joueur, des paramètres de l’Animator ou du contenu du stockage. La [règle 0](#rule-0-never-trust-the-client) illustre ce risque.
2. Limitez la portée au strict nécessaire. Comme d’autres scripts peuvent lire les variables globales et appeler les fonctions globales avec `CallGlobalFunction`, utilisez `local` comme indiqué dans la [règle 1](#rule-1-scope).
3. Adaptez la validation à l’action. Un effet purement visuel se passe de validation, tandis qu’une action qui accorde quelque chose de valeur exige une source fiable extérieure au script. Le code Lua exécuté côté client ne dispose d’aucune source de ce type.

## Identité du joueur et propriété du contenu [#identity-and-ownership]

Pour établir une liste d’autorisation ou vérifier qu’une action est réservée au propriétaire, utilisez `Player.UserID`. Le nom d’utilisateur renvoyé par `Player.Username` peut changer et risque davantage d’être confondu avec celui d’un autre joueur.

Pour réserver l’exécution de code au propriétaire d’un avatar ou d’un prop, vérifiez les variables globales `IsWornByMe` et `IsSpawnedByMe`. Les appels réservés au propriétaire, comme `SetFlight`, `Respawn` et `SwitchAvatar`, ainsi que les écritures dans le stockage, lèvent déjà une exception si le joueur n’est pas propriétaire. Comme chaque client procède à ces vérifications localement, un client modifié peut les ignorer.

## Stockage persistant [#persistence]

`Storage.Public` est un fichier JSON en clair que le joueur peut modifier. Même chiffré, `Storage.Private` reste sur sa machine. Seul le joueur local peut écrire dans ces espaces, à condition d’être propriétaire du contenu (voir [Stockage](/lua/api/storage/)). Comme le joueur peut supprimer, copier ou restaurer ses fichiers, aucun des deux espaces ne constitue une preuve fiable.

## Données à exclure des scripts [#what-never-goes-in-a-script]

Gardez les clés, les jetons et les mots de passe hors des scripts. Toute personne qui extrait le paquet de contenu peut lire les secrets inscrits en dur, même lorsqu’ils sont masqués comme dans l’exemple de la [règle 0](#rule-0-never-trust-the-client).

Écartez aussi tout ce dont la divulgation serait gênante, comme les indicateurs de débogage, les modes de test cachés ou les commentaires sur d’autres personnes.

## Validation des entrées et limitation des appels [#what-does-work]

Pour vérifier le code saisi par le joueur, comparez l’empreinte de cette saisie à l’empreinte enregistrée. Le script peut ainsi faire la vérification sans contenir le code lui-même.

Limitez la taille des entrées et imposez-leur un format fixe, car la validation est d’autant plus simple qu’une fonction accepte peu de formats.

Plafonnez la fréquence des traitements coûteux, car un autre script peut appeler n’importe quelle fonction globale.

## Règle 0. Client non fiable [#rule-0-never-trust-the-client]

:::caution
Un joueur suffisamment déterminé peut modifier son client. Partez toujours du principe que les joueurs peuvent lire et modifier les scripts exécutés côté client.
:::

Le clavier à code qui commande l’ouverture d’une porte illustre ce problème.

### Code stocké en clair [#the-wrong-way]

Dans la version la plus simple, le script conserve le code dans une constante.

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

Il suffit d’extraire le contenu pour lire `KEYCODE`.

### Constante masquée [#slightly-less-wrong]

Calculer la valeur `1234` par une longue suite d’opérations arithmétiques, par exemple, donne l’illusion de protéger la constante. Il suffit pourtant à un joueur capable de modifier le script d’ajouter une ligne après l’expression qui calcule la valeur.

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

Le chiffrement présente la même faiblesse, puisque le script doit aussi contenir la clé.

### Comparaison d’empreintes [#better-compare-hashes]

Conservez une empreinte cryptographique du code, puis calculez celle de la saisie avant de les comparer. Comme `require` charge uniquement les modules de CVR, copiez dans le script une bibliothèque de hachage écrite entièrement en Lua, par exemple l’un des modules de [plc](https://github.com/philanc/plc/tree/master).

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

Une personne qui lit le script ne voit ainsi que l’empreinte du code, mais un client modifié peut passer outre la vérification et ouvrir la porte localement. Évitez donc de faire dépendre quoi que ce soit de valeur d’un contrôle effectué uniquement côté client.

## Règle 1. Portée minimale [#rule-1-scope]

Comme l’explique la page sur le [composant de script Lua](/lua/api/lua-behaviour/), les autres scripts peuvent appeler les fonctions globales et lire les variables globales. Déclarez avec `local` tout ce qui doit rester interne au script.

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

Limitez systématiquement la portée de chaque fonction et de chaque variable à ce qu’exige son usage.
