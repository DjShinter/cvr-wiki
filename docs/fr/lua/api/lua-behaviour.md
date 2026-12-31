---
title: "Composant de script Lua"
description: "Membres de la variable globale Script (CVRLuaClientBehaviour) pour identifier ou arrêter un script, lire les variables globales d’un autre script ou appeler ses fonctions globales."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "2b20db67a9ba"
---

La variable globale `Script` désigne le composant `CVR Lua ClientBehaviour` qui exécute le script. Elle permet d’arrêter ce dernier (`Crash`, `Destroy`), de déterminer où il s’exécute (`GetPath`, `GetOwnerID`, `GetObjectID`) et, avec une référence à un autre script, de lire ses variables globales ou d’appeler ses fonctions globales. Ce dernier mécanisme permet aux scripts de communiquer entre eux, puisque Lua ne dispose pas de son propre système de messagerie.

## Accès au composant d’un script [#getting-a-behaviour]

`Script` donne accès au composant du script courant. Pour accéder à un autre script, liez son composant `CVR Lua ClientBehaviour` dans [Bound Objects](./globals#bound-objects) (le bouton C permet de sélectionner le composant à la place du GameObject) ou recherchez-le avec `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` sur un GameObject. Les deux méthodes donnent accès aux mêmes membres.

Outre les membres présentés ci-dessous, un composant de script expose les membres habituels des composants : `gameObject`, `transform`, `name`, `tag`, `enabled` (modifiable uniquement sur les composants de script du même contenu), `isActiveAndEnabled`, `CompareTag` et les méthodes de la famille `GetComponent`.

## Propriétés [#properties]

| Nom | Description |
| --- | --- |
| `Hash : string` | Empreinte SHA-512 du texte du script, encodée en Base64. |
| `HashBytes : byte[]` | La même empreinte sous forme d’octets. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | Nom de la ressource du script, tel qu’il apparaît dans la console Lua. |
| `PathArray : string[]` | Noms des GameObjects depuis le niveau situé juste en dessous de l’objet de premier niveau de la scène jusqu’au GameObject qui porte le composant de script. L’objet de premier niveau lui-même est omis. Pour un prop, le chemin commence par son objet racine (celui qui porte le composant `CVR Spawnable`). Pour un avatar, le chemin commence par les objets que le jeu place au-dessus de la racine de l’avatar (`[PlayerAvatar]` sur les joueurs distants), puis vient la racine de l’avatar. Lorsque le composant de script se trouve sur un objet de premier niveau, le chemin se limite au nom de son GameObject. |
| `IsScriptInitialized : bool` | Indique si le script a terminé son chargement. |
| `Globals : Table` | Table des variables globales du script. |

## Méthodes [#methods]

| Méthode | Description |
| --- | --- |
| `Crash(string message) : void` | Consigne `message` comme erreur dans le journal et arrête le script. Le composant est désactivé et ne reçoit plus aucun appel d’événement. Il reste sur le GameObject. Les joueurs ne voient aucun message, l’erreur figure dans le journal et la console Lua. |
| `Destroy(string message) : void` | Même effet que `Crash`, puis retire le composant. |
| `GetPath() : string` | Renvoie `/` suivi des segments de `PathArray` séparés par `/`. |
| `GetOwnerID() : string` | Identifiant du joueur qui porte l’avatar ou qui a fait apparaître le prop. Renvoie `"SYSTEM"` pour les mondes. |
| `GetObjectID() : string` | Identifiant de la ressource de l’avatar, du prop ou du monde auquel appartient le script. |
| `CallGlobalFunction(string name, ...) : value` | Appelle la fonction globale `name` de ce script avec un nombre quelconque d’arguments et renvoie son résultat. Voir ci-dessous. |
| `GetGlobalBoolean(string name) : bool?` | Valeur de la variable globale sous forme de booléen, ou `nil` si le script ne s’exécute pas. |
| `GetGlobalNumber(string name) : number?` | Valeur numérique de la variable globale, ou `nil` si le script ne s’exécute pas. |
| `GetGlobalString(string name) : string?` | Valeur de la variable globale sous forme de chaîne de caractères, ou `nil` si le script ne s’exécute pas. |
| `GetGlobalTable(string name) : table?` | Table de la variable globale, en lecture seule, ou `nil` si le script ne s’exécute pas. |

`Crash` et `Destroy` sont utiles lorsqu’un script constate qu’il ne peut pas remplir son rôle, par exemple parce qu’il manque un objet lié ou qu’il s’exécute sur un type de contenu inadapté. En l’absence de message, `Crash` consigne `The Lua Script called the Crash(msg) function.` dans le journal et `Destroy` consigne `The Lua Script called the $Destroy`. Un script arrêté le reste jusqu’au prochain chargement du contenu.

## Appels à un autre script [#calling-another-script]

`CallGlobalFunction` exécute immédiatement la fonction de l’autre script et renvoie son résultat. Les deux scripts s’exécutent sur le même client. Aucune donnée n’est envoyée aux autres joueurs. Les règles suivantes s’appliquent.

| Situation | Comportement |
| --- | --- |
| L’autre script ne possède aucune fonction globale de ce nom | Aucune fonction ne s’exécute et l’appel renvoie `nil`. |
| L’autre script est arrêté | Aucune fonction ne s’exécute et l’appel renvoie `nil`. |
| La fonction provoque une erreur ou s’exécute pendant plus d’une seconde | L’autre script s’arrête, comme si l’une de ses fonctions d’événement avait échoué. Le script appelant continue de s’exécuter et reçoit `nil`. |
| `name` correspond à une fonction d’événement de l’autre script (`Start`, `Update`, `OnTriggerEnter`, etc.) | L’appel est refusé et l’autre script s’arrête avec l’erreur `... is a Game Event function, and can't be manually called!`. |

Seules les variables et les fonctions globales sont accessibles de cette manière. Un autre script ne peut ni appeler ni lire les fonctions et les variables déclarées avec `local`. C’est le principal moyen de préserver la confidentialité des données internes d’un script. Tout script qui obtient une référence au composant, y compris un script situé sur un autre avatar, un autre prop ou le monde, peut appeler ses fonctions globales, lire ses variables globales par `Globals`, l’arrêter avec `Crash` et retirer le composant avec `Destroy`. Aucun de ces appels n’est limité au contenu du script appelant. Vérifiez donc les arguments reçus et conservez les données à protéger des lectures externes dans des variables `local` (voir [Sécurité](../security#rule-1-scope)).

## Exemple [#example]

```lua
-- Caller: OtherScript is a CVRLuaClientBehaviour bound in BoundObjects
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if not IsValid(other) then return end
    other.CallGlobalFunction("OnClicked", Script.Hash)
end
```

```lua
-- Receiver
function OnClicked(senderHash)
    print("Clicked by script " .. senderHash)
end
```

L’exemple [Envoi d’événements personnalisés à un script](../examples/sending-events-to-a-script) présente la mise en place étape par étape.
