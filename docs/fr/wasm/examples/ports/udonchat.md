---
title: Portage d’UdonChat
description: "Portage du contrôleur et du traitement des événements d’UdonChat en ChilloutVR WASM : appels directs et réseau explicite remplacent les appels par nom."
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "199b1896ca82"
---

Le principe d’UdonChat s’adapte directement à CVR WASM. Le script lit le contenu d’un `InputField`, diffuse le message et l’affiche dans un journal. Les scripts WASM peuvent appeler directement les méthodes les uns des autres. Le portage remplace donc le bus d’événements UdonStringEvent (`EventReceiver.SendEvent(name, payload)`) par une référence et un appel de méthode. Le clavier intégré au monde n’a pas été porté, puisque CVR propose déjà la saisie de texte et que les 13 scripts de gestion des touches seraient superflus.

## Fonctionnalités conservées et limites du portage [#what-ports-and-what-doesnt]

| Script d’UdonChat | État du portage |
| --- | --- |
| `ChatController` | Porté (`ChatController.cs`) |
| `ChatEventHandler` | Porté (`ChatEventHandler.cs`), appelé directement, sans bus d’événements |
| `UdonLogger` + `LoggerButtons` | Portés dans `UdonChatLog.cs`, avec un tampon circulaire simplifié |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Supprimés, le bus est remplacé par des appels directs |
| `InWorldKeyboardManager` et 12 scripts de clavier | Absents du portage. Utilisez le clavier natif |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Absents du portage, car propres à la gestion de l’interface du clavier |

## Mise en œuvre du portage [#port-strategy]

### Remplacement des appels par nom d’EventReceiver par des appels directs [#from-eventreceiver-string-dispatch-to-direct-calls]

UdonSharp ne fournit pas de mécanisme générique de pointeurs de fonction ou de délégués pour les appels entre comportements. UdonChat sélectionne donc l’action à exécuter à partir d’un nom transmis sous forme de chaîne.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

Avec WASM, une référence suffit pour appeler la méthode du destinataire.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Réseau [#networking]

Le message est diffusé par un appel explicite à `Networking.SendMessage` avec `loopback: true`. L’expéditeur reçoit ainsi son propre message et l’ajoute à son journal. Le message contient les données au format `[byte tag, string text]`. `BufferWriter.Write(string)` ajoute l’indicateur de valeur nulle et le préfixe de longueur, puis `BufferReader.Read(out string)` les lit à la réception. Le nom de l’auteur provient de l’argument `sender` de la fonction de rappel de réception, ce qui empêche de publier un message sous le nom d’un autre joueur en modifiant son contenu. Les destinataires tronquent également le texte à `maxMessageLength`.

### Filtre de mots interdits [#bad-word-filter]

Le filtre est conservé. Avant la diffusion, il rétablit les lettres couramment remplacées en écriture leet (`1→i`, `3→e`, etc.), passe le texte en minuscules et recherche chaque mot interdit avec `IndexOf(..., OrdinalIgnoreCase)`. Toutes ces opérations se font sur le client de l’expéditeur.

## Configuration [#wiring]

1. Créez un Canvas en mode World Space avec un `InputField` pour la saisie, un `Text` pour le journal et un `Button` pour l’envoi.
2. Ajoutez `ChatController` à côté du composant `InputField`. Reliez `input` au composant `InputField`, `receiver` au composant `ChatEventHandler` (voir ci-dessous), puis renseignez le tableau `badWords` dans l’Inspector.
3. Configurez l’événement OnClick du bouton d’envoi pour appeler `ChatController.OnSendClicked`.
4. Placez `ChatEventHandler` sur un GameObject de même parent et affectez à son champ `logger` un composant `UdonChatLog`.
5. Dans `UdonChatLog`, affectez au champ `output` le composant `Text` du journal.

## Essai en jeu [#test-it]

La messagerie est un script de monde. Envoyez le monde et rejoignez-le avec deux clients. Saisissez un message sur l’un des clients et appuyez sur le bouton d’envoi. Le message apparaît dans le journal des deux clients, accompagné du nom d’utilisateur de l’expéditeur. Essayez ensuite un mot figurant dans `badWords` et vérifiez qu’il ne parvient jamais à l’autre client.

## Code source [#source]

Le portage se compose des fichiers [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) et [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
