---
title: Adaptação de UdonChat
description: Adaptação do controlador principal e do manipulador de eventos do UdonChat para CVR WASM. A versão usa chamadas diretas e mensagens de rede explícitas no lugar do EventReceiver, que dispara eventos pelo nome.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "511b855dd8df"
---

A mecânica principal do UdonChat passa direto para CVR WASM. Ela lê um `InputField`, envia a mensagem do chat a todos e exibe o texto no log. No pacote original, o barramento UdonStringEvent usa `EventReceiver.SendEvent(name, payload)`. Como scripts WASM podem chamar métodos uns dos outros, basta guardar uma referência e chamar o método diretamente. O teclado dentro do mundo ficou de fora, pois o CVR já oferece entrada de texto nativa. Adaptar os 13 scripts que acompanham as teclas seria redundante.

## O que pôde ser adaptado

| Script do UdonChat | Como ficou a adaptação |
| --- | --- |
| `ChatController` | Adaptado (`ChatController.cs`) |
| `ChatEventHandler` | Adaptado (`ChatEventHandler.cs`), com chamada direta, sem barramento de eventos |
| `UdonLogger` + `LoggerButtons` | Adaptados como `UdonChatLog.cs`, um buffer circular mais simples |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Chamadas diretas substituem o barramento |
| `InWorldKeyboardManager` + 12 scripts de teclado | Use o teclado nativo |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Ficaram de fora, pois cuidam da interface do teclado |

## Estratégia de adaptação

### Do disparo por nome em EventReceiver às chamadas diretas

O UdonSharp não oferece suporte genérico a ponteiros de função ou delegates para chamadas entre comportamentos. Por isso, o UdonChat usa strings com os nomes dos eventos.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

No WASM, guarde uma referência e chame o método.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Rede

O script envia a mensagem a todos com uma chamada explícita a `Networking.SendMessage` e `loopback: true`. Assim, quem envia também recebe a própria mensagem e a exibe no log. A mensagem contém `[byte tag, string text]`. `BufferWriter.Write(string)` acrescenta o sinalizador de valor nulo e o prefixo de comprimento, e `BufferReader.Read(out string)` lê os dois. O nome do autor vem do argumento `sender` do callback de recebimento. Com isso, ninguém consegue se passar por outra pessoa alterando o pacote de dados. Quem recebe também limita o texto a `maxMessageLength`.

### Filtro de palavras impróprias

O filtro continua funcionando. Ele normaliza substituições comuns de letras por números (`1→i`, `3→e` etc.), converte o texto para minúsculas e procura cada palavra bloqueada com `IndexOf(..., OrdinalIgnoreCase)`. Tudo isso acontece no cliente de quem envia, antes de a mensagem ir para todos.

## Como conectar os componentes

1. Crie um Canvas com um `InputField` no espaço do mundo para digitar, um `Text` para o log e um `Button` para enviar.
2. Adicione `ChatController` ao lado do `InputField`. Aponte `input` para o `InputField` e `receiver` para o `ChatEventHandler` (veja abaixo). Preencha também o array `badWords` no Inspector.
3. Aponte o OnClick do botão de envio para `ChatController.OnSendClicked`.
4. Coloque `ChatEventHandler` em um GameObject irmão e aponte o campo `logger` para um `UdonChatLog`.
5. No `UdonChatLog`, aponte `output` para o `Text` do log.

## Código-fonte

A adaptação está em [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) e [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
