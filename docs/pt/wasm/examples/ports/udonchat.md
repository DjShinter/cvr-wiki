---
title: Adaptação do UdonChat
description: Na versão do controlador principal e do manipulador de eventos do UdonChat para o CVR WASM, chamadas diretas e envios explícitos pela rede substituem o disparo de eventos pelo nome via EventReceiver.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "511b855dd8df"
---

A função principal do UdonChat pode ser adaptada diretamente para o CVR WASM, do texto lido em um `InputField` ao envio da mensagem a todos e à exibição no log. Como os scripts WASM podem chamar métodos uns dos outros, a adaptação substitui o barramento UdonStringEvent do pacote original, que usa `EventReceiver.SendEvent(name, payload)`, por uma referência ao outro script e uma chamada direta ao método. A entrada de texto nativa do CVR dispensa o teclado do mundo e a adaptação dos 13 scripts que monitoram as teclas.

## Escopo da adaptação [#what-ports-and-what-doesnt]

| Script do UdonChat | Como ficou a adaptação |
| --- | --- |
| `ChatController` | Adaptado (`ChatController.cs`) |
| `ChatEventHandler` | Adaptado (`ChatEventHandler.cs`), com chamada direta, sem barramento de eventos |
| `UdonLogger` + `LoggerButtons` | Adaptados como `UdonChatLog.cs`, um buffer circular mais simples |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Chamadas diretas substituem o barramento |
| `InWorldKeyboardManager` + 12 scripts de teclado | Use o teclado nativo |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Ficaram de fora, pois cuidam da interface do teclado |

## Estratégia de adaptação [#port-strategy]

### Chamadas diretas no lugar do EventReceiver [#from-eventreceiver-string-dispatch-to-direct-calls]

O UdonChat identifica o evento a disparar pelo nome em uma string, pois o UdonSharp não oferece suporte genérico a ponteiros de função nem a delegates para chamadas entre comportamentos.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

No WASM, o script guarda uma referência ao outro comportamento e chama diretamente o método.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Rede [#networking]

O script envia a mensagem a todos com uma chamada explícita a `Networking.SendMessage` com `loopback: true`, para que o remetente também receba a mensagem e a exiba no log. Os dados da mensagem têm o formato `[byte tag, string text]`. Ao gravar o texto, `BufferWriter.Write(string)` acrescenta um sinalizador de valor nulo e um prefixo com o comprimento da string, que `BufferReader.Read(out string)` interpreta na leitura. Como o nome exibido vem do argumento `sender` do callback de recebimento, os dados da mensagem não permitem que alguém publique com o nome de outro jogador. O script também limita o texto recebido a `maxMessageLength`.

### Filtro de palavras impróprias [#bad-word-filter]

A adaptação mantém o filtro de palavras impróprias. Antes de enviar a mensagem a todos, o cliente do remetente normaliza substituições comuns de letras por números no leet (`1→i`, `3→e` etc.), converte o texto em minúsculas e busca cada palavra bloqueada com `IndexOf(..., OrdinalIgnoreCase)`.

## Configuração dos componentes [#wiring]

1. Crie um Canvas com um `InputField` no espaço do mundo para a entrada de texto, um `Text` para exibir o log e um `Button` para enviar a mensagem.
2. Adicione `ChatController` ao lado do `InputField`, vincule `input` ao `InputField` e `receiver` ao `ChatEventHandler` configurado no passo 4. Preencha também o array `badWords` no Inspector.
3. Configure o evento OnClick do botão de envio para chamar `ChatController.OnSendClicked`.
4. Adicione `ChatEventHandler` a um GameObject irmão e vincule o campo `logger` a um `UdonChatLog`.
5. No `UdonChatLog`, vincule o campo `output` ao `Text` que exibe o log.

## Código-fonte [#source]

Os arquivos da adaptação são [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) e [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
