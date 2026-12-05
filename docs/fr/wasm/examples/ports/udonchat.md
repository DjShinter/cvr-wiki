---
title: Portage d’UdonChat
description: Le contrôleur principal et le gestionnaire d’événements d’UdonChat portés vers CVR WASM, avec des appels directs et des messages réseau explicites à la place du routage par nom d’EventReceiver.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "511b855dd8df"
---

Le fonctionnement de base d’UdonChat se transpose directement à CVR WASM. Le script lit un `InputField`, diffuse un message de chat et l’affiche dans un journal. Le portage remplace le bus d’événements UdonStringEvent (`EventReceiver.SendEvent(name, payload)`) par une référence et un appel direct, puisque les scripts WASM peuvent appeler leurs méthodes respectives. CVR propose déjà une saisie de texte native, ce qui rend inutiles les 13 scripts du clavier intégré au monde.

## Fonctionnalités portées

| Script d’UdonChat | État du portage |
| --- | --- |
| `ChatController` | Porté (`ChatController.cs`) |
| `ChatEventHandler` | Porté (`ChatEventHandler.cs`) et appelé directement, sans bus d’événements |
| `UdonLogger` + `LoggerButtons` | Remplacés par `UdonChatLog.cs`, qui utilise un tampon circulaire plus simple |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Retirés. Des appels directs remplacent le bus |
| `InWorldKeyboardManager` + 12 scripts de clavier | Absents du portage. Utilisez le clavier natif |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Absents du portage. Ils servaient à l’interface du clavier |

## Adaptations du portage

### Appels directs à la place du routage par nom d’EventReceiver

UdonSharp ne fournit pas de mécanisme générique de pointeurs de fonction ou de délégués pour les appels entre comportements. UdonChat choisit donc l’action à partir d’un nom transmis sous forme de chaîne.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

En WASM, conservez une référence et appelez directement la méthode.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Réseau

Le script diffuse le message en appelant explicitement `Networking.SendMessage` avec `loopback: true`. L’expéditeur reçoit ainsi son propre message et l’affiche dans le journal. Le bloc de données suit le format `[byte tag, string text]`. `BufferWriter.Write(string)` ajoute l’indicateur de valeur nulle et le préfixe de longueur, que `BufferReader.Read(out string)` relit. Le nom de l’auteur provient de l’argument `sender` du rappel de réception, ce qui empêche un joueur de publier sous le nom d’un autre. À la réception, le texte est aussi tronqué à `maxMessageLength`.

### Filtre de mots interdits

Le portage conserve le filtre. Il normalise les substitutions courantes du leet (`1→i`, `3→e`, etc.), passe le texte en minuscules et recherche chaque mot interdit avec `IndexOf(..., OrdinalIgnoreCase)`. Toutes ces opérations se font sur le client de l’expéditeur avant l’envoi.

## Configuration

1. Créez un Canvas avec un `InputField` placé dans le repère du monde pour la saisie, un `Text` pour le journal et un `Button` pour l’envoi.
2. Ajoutez `ChatController` à côté de l’`InputField`. Reliez `input` à l’`InputField` et `receiver` au `ChatEventHandler` (voir plus bas), puis renseignez le tableau `badWords` dans l’Inspector.
3. Reliez l’événement OnClick du bouton d’envoi à `ChatController.OnSendClicked`.
4. Placez `ChatEventHandler` sur un GameObject qui a le même parent et reliez son champ `logger` à un `UdonChatLog`.
5. Dans `UdonChatLog`, reliez le champ `output` au composant `Text` du journal.

## Code source

Le portage comprend [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) et [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
