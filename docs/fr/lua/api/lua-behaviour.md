---
title: "Composant de script Lua"
description: "Membres de la variable globale Script (CVRLuaClientBehaviour) pour identifier ou arrêter un script, lire les variables globales d’un autre script ou appeler ses fonctions globales."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "a2888ed76398"
---

La variable globale `Script` désigne le composant `CVRLuaClientBehaviour` en cours d’exécution. Ce composant expose des méthodes pour arrêter le script (`Crash`, `Destroy`) ou déterminer où il s’exécute (`GetPath`, `GetOwnerID`, `GetObjectID`). Une référence au composant d’un autre script donne également accès, en lecture, aux variables globales de ce script et permet d’en appeler les fonctions globales.

## Accès au composant d’un script [#getting-a-behaviour]

`Script` donne directement accès au composant du script courant. Pour accéder aux mêmes membres sur un autre script, liez son composant `CVRLuaClientBehaviour` dans `BoundObjects` ou recherchez-le avec `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` sur un GameObject accessible au script courant.

Le composant de script expose aussi les membres habituels, dont `gameObject`, `transform`, `name`, `tag`, la propriété `enabled` (modifiable uniquement sur les composants de script du même contenu), `isActiveAndEnabled`, `CompareTag` et les méthodes de la famille `GetComponent*`.

## Propriétés [#properties]

| Nom | Description |
| --- | --- |
| `Hash : string` | Empreinte SHA-512 du texte du script, encodée en Base64. |
| `HashBytes : byte[]` | La même empreinte sous forme d’octets. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | Nom de la ressource du script. |
| `PathArray : string[]` | Segments du chemin du composant dans la hiérarchie. |
| `IsScriptInitialized : bool` | Indique si le script a terminé son initialisation. |
| `Globals : Table` | Table des variables globales du script. |

## Méthodes [#methods]

| Méthode | Description |
| --- | --- |
| `Crash(string message) : void` | Consigne `message` comme erreur dans le journal, affiche une fenêtre d’erreur, désactive le composant et libère l’interpréteur. Le composant reste sur le GameObject. |
| `Destroy(string message) : void` | Effectue les mêmes opérations que `Crash`, puis détruit le composant. |
| `GetPath() : string` | Renvoie `/` suivi des segments de `PathArray` séparés par `/`. |
| `GetOwnerID() : string` | Identifiant du joueur qui porte l’avatar ou qui a fait apparaître le prop. Renvoie `"SYSTEM"` pour les mondes. |
| `GetObjectID() : string` | Identifiant de la ressource de l’avatar, du prop ou du monde auquel appartient le script. |
| `CallGlobalFunction(string name, ...) : value` | Appelle la fonction globale `name` avec autant d’arguments que nécessaire et renvoie son résultat. Les noms de fonctions d’événement (`Start`, `Update`, `OnTriggerEnter`, etc.) provoquent une erreur. |
| `GetGlobalBoolean(string name) : bool?` | Valeur de la variable globale sous forme de booléen, ou `nil` si le script ne s’exécute pas. |
| `GetGlobalNumber(string name) : number?` | Valeur numérique de la variable globale. |
| `GetGlobalString(string name) : string?` | Valeur de la variable globale sous forme de chaîne. |
| `GetGlobalTable(string name) : table?` | Table de la variable globale, en lecture seule. |

Cet accès se limite aux variables et aux fonctions globales, car un script ne peut ni lire les variables ni appeler les fonctions qu’un autre script déclare avec `local`. Les déclarations locales sont donc le principal moyen de protéger les détails internes d’un script (voir [Sécurité](../security#rule-1-scope)).

## Exemple [#example]

```lua
-- Caller: OtherScript is a CVRLuaClientBehaviour bound in BoundObjects
function OnMouseDown()
    BoundObjects.OtherScript.CallGlobalFunction("OnClicked", Script.Hash)
end
```

```lua
-- Receiver
function OnClicked(senderHash)
    print("Clicked by script " .. senderHash)
end
```
