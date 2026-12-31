---
title: Paramètres du monde
description: "CVR.WorldSettings : masquage local des props ou autres joueurs par un script de monde (spectacle ou salle calme) et ce que voit alors le joueur."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "1ab004f43061"
---

`CVR.WorldSettings` permet à un script de monde de masquer les props ou les autres joueurs pour le joueur local, par exemple dans une salle de cinéma, pendant un spectacle ou dans une énigme à résoudre seul. Les deux appels modifient uniquement ce que voit ce client et sont réservés aux scripts de monde.

## Membres [#members]

```csharp
namespace CVR
{
    public static class WorldSettings
    {
        public static void SetPropVisibility(bool visibility);
        public static void SetPlayerVisibility(bool visibility);
    }
}
```

La classe fournie par le CCK contient aussi `SetPropUsability`, `SetPenVisibility` et `SetPenUsability`, mais ces méthodes figurent en commentaire et sont donc inaccessibles au script.

Dans un script de prop ou d’avatar, les deux appels compilent mais restent sans effet. Aucune méthode de lecture ni aucun événement ne permet de suivre ces réglages. Conservez donc leurs valeurs dans des champs du script. Appeler l’une des méthodes avec la valeur déjà en vigueur ne produit aucun effet et n’affiche aucun message.

## Visibilité des props [#prop-visibility]

`SetPropVisibility(false)` a quatre effets sur ce client. Si le joueur a fait apparaître des props, ceux-ci sont supprimés pour tout le monde. L’affichage tête haute indique « Your props were removed », accompagné de « This world hides props for you ». Les props des autres joueurs sont désactivés mais restent chargés, ce qui permet de les réafficher immédiatement par la suite. Le joueur ne peut plus faire apparaître de prop et le jeu affiche le motif du refus, « This world hides props for you ». Les props que les autres joueurs font apparaître pendant cette période ne sont téléchargés qu’au rétablissement de la visibilité.

`SetPropVisibility(true)` réactive les props et permet le téléchargement et l’apparition de ceux qui sont en attente. Le joueur doit faire apparaître de nouveau ses propres props, qui ont été supprimés.

## Visibilité des joueurs [#player-visibility]

`SetPlayerVisibility(false)` désactive tous les autres joueurs sur ce client, y compris leur avatar et leur voix. Les joueurs qui rejoignent l’instance ou changent d’avatar par la suite restent eux aussi masqués. L’affichage tête haute indique « Player visibility changed by world! », accompagné de « Other players are now hidden for you ». `SetPlayerVisibility(true)` les réaffiche avec le message « Other players are now visible for you ».

Les autres joueurs peuvent toujours voir et entendre le joueur local, puisque le réglage s’applique uniquement à son client. Les props ne sont pas affectés.

## Joueurs concernés [#who-it-affects]

Un script de monde s’exécute sur chaque client. Un appel effectué sans condition masque donc les props ou les joueurs pour toute l’instance, chacun sur sa propre machine. Pour cibler un seul joueur, évaluez la condition sur son client, par exemple lorsque le joueur local entre dans une zone de déclenchement.

Ce script de monde, placé sur un collider de déclenchement, masque les autres joueurs pour la personne qui se trouve dans la zone et les réaffiche lorsqu’elle en sort.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class QuietZone : WasmBehaviour
{
    bool hidden;

    void OnPlayerTriggerEnter(Player player)
    {
        if (player != LocalPlayer.PlayerObject || hidden) return;
        WorldSettings.SetPlayerVisibility(false);
        hidden = true;
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player != LocalPlayer.PlayerObject || !hidden) return;
        WorldSettings.SetPlayerVisibility(true);
        hidden = false;
    }

    void OnDisable()
    {
        if (!hidden) return;
        WorldSettings.SetPlayerVisibility(true);
        hidden = false;
    }
}
```

## Utilisation sans script [#without-a-script]

Le composant `CVRWorld` du monde possède deux méthodes publiques équivalentes, `SetPlayerPropVisibility(bool)` et `SetPlayerRemotePlayerVisibility(bool)`. Le jeu accepte ces deux méthodes dans les UnityEvents des mondes. Un bouton ou un élément interactif peut donc les appeler sans code.

## Rétablissement de la visibilité [#when-it-resets]

Les deux réglages reviennent à l’état visible lorsque le joueur quitte le monde, de sorte qu’ils ne se répercutent pas sur le monde suivant. Dans le monde courant, ils restent en vigueur jusqu’à leur modification. Rétablissez donc toujours la visibilité à la fin de la séquence qui nécessitait de masquer les joueurs ou les props, y compris dans `OnDisable` comme dans l’exemple ci-dessus.

## Tests [#testing]

La commande Build & Test place le joueur seul dans une instance de test locale, qu’un second client ne peut pas rejoindre. Envoyez le monde et rejoignez la même instance depuis un second client. Vérifiez que le message de l’affichage tête haute apparaît une seule fois par changement, qu’un prop apparu sur le second client disparaît puis réapparaît et que le second client voit toujours le premier lorsque celui-ci masque les joueurs. Rien de tout cela n’est visible en Play Mode dans Unity, puisque les props, les joueurs et l’affichage tête haute n’existent qu’en jeu.

## Pages associées [#related]

Consultez l’[API CVR](cvr-bindings.md#worldsettings) pour le reste de l’API ChilloutVR et la page [Événements](../events.md) pour `OnPlayerTriggerEnter` et `OnPlayerTriggerExit`.
