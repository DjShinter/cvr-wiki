---
title: "Sécurité des scripts Lua pour les créateurs"
description: "Modèle de menace et règles de conception des scripts Lua dans ChilloutVR : ne jamais faire confiance au client, limiter la portée et exclure les secrets des scripts."
tags: [lua, security]
sourceHash: "12e5c9537102"
---

Chaque client reçoit le script en clair et l’exécute sur un appareil que contrôle le joueur. Un script ne peut donc ni garder de secret ni se fier à son propre état. Le jeu empêche les scripts d’accéder aux fichiers et au réseau et bloque la plupart des modifications des contenus d’autres joueurs. Un script ne peut modifier les propriétés que des objets appartenant à son propre contenu, et la plupart des méthodes qui effectuent des modifications sont soumises à la même limite. Quelques opérations restent possibles sur les autres contenus, comme lancer la lecture d’un composant `AudioSource`, appliquer une force à un composant `Rigidbody`, modifier un matériau via `renderer.material` ou appeler ou arrêter un autre script (voir la [règle 1](#rule-1-scope)). Une erreur de conception du script peut malgré tout divulguer des données ou accorder une confiance injustifiée à une valeur.

## Modèle de menace [#threat-model]

Le script est inclus dans l’avatar, le prop ou le monde. Chaque client qui charge le contenu le reçoit donc dans son intégralité, qu’il l’exécute ou non. Toutes les variables résident dans la mémoire d’un appareil que le joueur contrôle. Celui-ci peut les lire, les modifier ou même remplacer entièrement le script. Le build actuel du jeu ne prend pas en charge les communications réseau en Lua, si bien qu’aucun canal entre clients ne permet de vérifier les données de l’un auprès d’un autre.

Trois règles découlent de ce modèle. Ne faites jamais confiance au client. Considérez toute donnée qu’il fournit (commandes du joueur, paramètres de l’Animator ou contenu du stockage) comme falsifiable, comme l’illustre la [règle 0](#rule-0-never-trust-the-client). Limitez la portée au strict nécessaire. Les autres scripts peuvent lire les variables globales et appeler les fonctions globales, d’où l’intérêt d’utiliser `local` (voir la [règle 1](#rule-1-scope)). Adaptez la validation à l’action. Un effet purement esthétique se passe de validation, mais toute action qui accorde quelque chose de valeur exige une source fiable extérieure au script, dont le code Lua côté client ne dispose pas.

## Identité du joueur et propriété du contenu [#identity-and-ownership]

Pour établir une liste d’autorisation ou réserver une action au propriétaire, utilisez `Player.UserID` plutôt que `Player.Username`. Les noms d’utilisateur peuvent changer et il est plus facile de les confondre.

Pour réserver l’exécution de la logique des avatars et des props au propriétaire, laissez l’option d’exécution du composant activée afin que seul le joueur qui porte l’avatar ou qui a fait apparaître le prop exécute le script. Si l’option est désactivée, vérifiez les variables globales `IsWornByMe` et `IsSpawnedByMe`. Les appels réservés au propriétaire, tels que `SetFlight`, `Respawn`, `SwitchAvatar` et les écritures dans le stockage, déclenchent déjà une erreur pour tout autre joueur (voir [Contexte et autorisations](/lua/api/context-and-permissions/)). Chaque client effectue ces vérifications localement, et un client modifié peut les contourner.

## Stockage persistant [#persistence]

`Storage.Public` correspond à un fichier JSON en clair que le joueur peut modifier. `Storage.Private` est chiffré, mais reste sur l’ordinateur du joueur. Les écritures ne sont autorisées que si le joueur local est propriétaire du contenu (voir [Stockage](/lua/api/storage/)). N’utilisez aucun de ces espaces de stockage comme preuve, car le joueur peut supprimer, copier ou restaurer ses propres fichiers.

## Données à exclure des scripts [#what-never-goes-in-a-script]

Les secrets inscrits en dur (clés, jetons et mots de passe) n’ont pas leur place dans un script, car toute personne qui extrait le bundle du contenu peut les lire. Leur obfuscation est également inefficace, comme l’illustre la [règle 0](#rule-0-never-trust-the-client).

Écartez aussi tout ce dont la divulgation serait gênante, comme les indicateurs de débogage, les modes de test cachés ou les commentaires sur d’autres personnes.

## Validation des entrées et limitation des appels [#what-does-work]

Pour vérifier qu’un joueur a saisi le bon code, utilisez des empreintes. Comparez l’empreinte calculée à partir de la saisie à une empreinte enregistrée. Le code lui-même ne figurera ainsi jamais dans le script.

Limitez la taille des entrées et imposez-leur un format fixe. Moins une fonction accepte de formes de données, plus leur validation est simple.

Limitez aussi la fréquence des appels. Toute fonction globale peut être appelée par un autre script, alors plafonnez la fréquence des traitements coûteux. Chaque appel au script est en outre limité à 1 seconde. Au-delà, le script s’arrête, de sorte qu’une fonction qui parcourt en boucle des données fournies par l’appelant peut servir à provoquer son arrêt.

## Règle 0. Client non fiable [#rule-0-never-trust-the-client]

:::caution
Un attaquant suffisamment déterminé peut modifier son client. Partez toujours du principe que les scripts exécutés côté client peuvent être lus et modifiés.
:::

Le clavier à code qui ouvre une porte en est un exemple classique.

### Code stocké en clair [#the-wrong-way]

La version naïve conserve le code dans une constante du script.

```lua
KEYCODE = "1234"

function Start()
    BoundObjects.Text.text = ""
end

-- Called by each key's script, for example BoundObjects.Keypad.CallGlobalFunction("Receive", "7")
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

### Obfuscation du code [#slightly-less-wrong]

L’obfuscation de la constante, par exemple en reconstruisant `1234` au moyen d’une longue suite d’opérations arithmétiques, donne une fausse impression de sécurité. Il suffit à un joueur capable de modifier le script d’ajouter une ligne après l’expression obfusquée.

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

Le chiffrement pose le même problème, puisque la clé doit elle aussi figurer dans le script.

### Comparaison d’empreintes [#better-compare-hashes]

Enregistrez une empreinte cryptographique du code et calculez l’empreinte de la saisie avant de comparer les deux. Comme `require` ne charge que les modules du jeu, incorporez au script une implémentation de hachage écrite entièrement en Lua. Choisissez-en une prévue pour Lua 5.2 et qui utilise la bibliothèque `bit32`, car l’interpréteur ne prend pas en charge les opérateurs bit à bit de Lua 5.3.

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

Cette méthode masque le code aux personnes qui lisent le script. Un client modifié peut toutefois contourner la vérification et ouvrir la porte localement. Rien de valeur ne doit donc dépendre uniquement d’une vérification côté client.

## Règle 1. Portée [#rule-1-scope]

Tout script qui obtient une référence au composant `CVR Lua ClientBehaviour` peut appeler ses fonctions globales, lire ses variables globales, récupérer sa table globale elle-même via `Globals` et arrêter définitivement son exécution avec `Crash` ou `Destroy` (voir [Composant de script Lua](/lua/api/lua-behaviour/)). Aucune de ces opérations ne vérifie le propriétaire du contenu auquel appartient le script appelant. Les scripts des avatars, des props et des mondes d’autres joueurs sont donc également concernés, puisque les méthodes de recherche de composants fonctionnent sur tous les objets accessibles au script. Déclarez avec `local` tout ce qui doit rester accessible uniquement à l’intérieur du script.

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

Limitez systématiquement la portée de chaque fonction et de chaque variable au strict nécessaire, et vérifiez le type et la plage de valeurs de chaque argument reçu par une fonction globale. Comme un autre script peut arrêter celui-ci, veillez à ce qu’un arrêt laisse les objets dans un état sûr, par exemple une porte qui reste fermée.
