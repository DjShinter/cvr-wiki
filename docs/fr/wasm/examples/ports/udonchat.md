---
title: UdonChat dans CVR WASM
description: Le portage du contrôleur principal et du gestionnaire d’événements d’UdonChat vers CVR WASM remplace les appels par nom d’EventReceiver par des appels directs et des messages réseau explicites.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "511b855dd8df"
---

La messagerie d’UdonChat se porte directement vers CVR WASM. Le script récupère le texte saisi dans un `InputField`, diffuse le message et l’ajoute au journal. Comme les scripts WASM peuvent s’appeler directement, une référence vers le destinataire et un appel de méthode suffisent à remplacer le bus d’événements UdonStringEvent (`EventReceiver.SendEvent(name, payload)`). CVR gérant déjà la saisie de texte, le portage se passe du clavier intégré au monde et de ses 13 scripts de gestion des touches.

## État du portage par script [#what-ports-and-what-doesnt]

| Script d’UdonChat | État du portage |
| --- | --- |
| `ChatController` | Porté (`ChatController.cs`) |
| `ChatEventHandler` | Porté (`ChatEventHandler.cs`) et appelé directement, sans bus d’événements |
| `UdonLogger` + `LoggerButtons` | Remplacés par `UdonChatLog.cs`, qui utilise un tampon circulaire plus simple |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Retirés. Des appels directs remplacent le bus |
| `InWorldKeyboardManager` + 12 scripts de clavier | Absents du portage. Utilisez le clavier natif |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Absents du portage. Ils servaient à l’interface du clavier |

## Mise en œuvre du portage [#port-strategy]

### Appels directs entre comportements [#from-eventreceiver-string-dispatch-to-direct-calls]

Faute de mécanisme générique de pointeurs de fonction ou de délégués pour les appels entre comportements en UdonSharp, UdonChat transmet le nom de l’événement sous forme de chaîne afin de déterminer quelle action exécuter.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

L’exemple WASM conserve une référence au comportement destinataire pour appeler directement sa méthode.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Diffusion des messages [#networking]

Le script diffuse le message par un appel explicite à `Networking.SendMessage` avec `loopback: true`, de sorte que l’expéditeur reçoit lui aussi le message et l’affiche dans son journal. Le bloc de données contient un marqueur et le texte, au format `[byte tag, string text]`. Lors de l’écriture, `BufferWriter.Write(string)` ajoute l’indicateur de valeur nulle et le préfixe de longueur que `BufferReader.Read(out string)` lit à la réception. Pour empêcher l’usurpation du nom d’un autre joueur, le script obtient le nom de l’auteur à partir de l’argument `sender` de la fonction de rappel de réception, sans le lire dans le bloc de données. Chaque destinataire tronque également le texte à `maxMessageLength`.

### Filtre de mots interdits [#bad-word-filter]

Le filtre reste actif sur le client de l’expéditeur, avant la diffusion du message. Il rétablit les lettres que l’écriture leet remplace couramment par des chiffres (`1→i`, `3→e`, etc.), convertit le texte en minuscules, puis recherche chaque mot interdit avec `IndexOf(..., OrdinalIgnoreCase)`.

## Configuration [#wiring]

1. Créez un Canvas en mode **World Space** et ajoutez-y un `InputField` pour saisir le message, un `Text` pour afficher le journal et un `Button` pour envoyer le message.
2. Ajoutez `ChatController` à côté du composant `InputField`. Affectez à `input` ce même `InputField` et à `receiver` le composant `ChatEventHandler` de l’étape 4, puis renseignez le tableau `badWords` dans l’Inspector.
3. Configurez l’événement OnClick du bouton d’envoi pour qu’il appelle `ChatController.OnSendClicked`.
4. Placez `ChatEventHandler` sur un GameObject de même parent, puis renseignez son champ `logger` avec un composant `UdonChatLog`.
5. Dans le composant `UdonChatLog`, affectez au champ `output` le composant `Text` qui affiche le journal.

## Code source [#source]

Le code du portage se répartit entre trois fichiers, [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) et [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
