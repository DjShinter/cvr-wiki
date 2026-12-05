---
title: "Composant de script Lua"
description: "Les membres de la variable globale Script (CVRLuaClientBehaviour) permettent d’identifier ou d’arrêter un script et d’accéder aux variables et fonctions globales d’un autre script."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "a2888ed76398"
---

La variable globale `Script` désigne le `CVRLuaClientBehaviour` en cours d’exécution. Elle vous permet d’arrêter le script (`Crash`, `Destroy`), de savoir où il s’exécute (`GetPath`, `GetOwnerID`, `GetObjectID`), ainsi que de lire les variables globales ou d’appeler les fonctions globales de tout autre script dont vous avez la référence.

## Obtenir le composant d’un script

`Script` désigne le composant de votre propre script. Pour accéder à un autre script, liez son composant `CVRLuaClientBehaviour` dans `BoundObjects` ou recherchez-le avec `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` sur un GameObject auquel vous avez accès. Les deux méthodes donnent accès aux mêmes membres.

Vous disposez aussi des membres habituels d’un composant, à savoir `gameObject`, `transform`, `name`, `tag`, `enabled` (modifiable uniquement pour les composants de script de votre propre contenu), `isActiveAndEnabled`, `CompareTag` et les méthodes de la famille `GetComponent*`.

## Propriétés

| Nom | Description |
| --- | --- |
| `Hash : string` | Empreinte SHA-512 du texte du script, encodée en Base64. |
| `HashBytes : byte[]` | La même empreinte sous forme d’octets. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | Nom de la ressource du script. |
| `PathArray : string[]` | Segments du chemin du composant dans la hiérarchie. |
| `IsScriptInitialized : bool` | Indique si le script a terminé son initialisation. |
| `Globals : Table` | Table des variables globales du script. |

## Méthodes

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

Seules les variables et fonctions globales sont accessibles de cette façon. Déclarez vos fonctions et variables avec `local` pour empêcher les autres scripts de les appeler ou de les lire (voir [Sécurité](../security#rule-1-scope)).

## Exemple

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
