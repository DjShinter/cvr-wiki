---
title: Adaptação do UdonChat
description: "Controlador e manipulador de eventos do UdonChat adaptados para ChilloutVR WASM: chamadas diretas a métodos e rede explícita em vez de disparo por strings."
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "199b1896ca82"
---

O funcionamento básico do UdonChat pode ser adaptado diretamente para o CVR WASM: ler um `InputField`, enviar uma mensagem de chat a todos e exibi-la no log. Como os scripts WASM podem chamar métodos uns dos outros diretamente, a adaptação substitui o barramento UdonStringEvent do pacote (`EventReceiver.SendEvent(name, payload)`) por uma referência e uma chamada de método. O sistema de teclado do mundo ficou de fora, pois o CVR oferece entrada de texto nativa e adaptar 13 scripts de monitoramento de teclas seria desnecessário.

## Escopo da adaptação [#what-ports-and-what-doesnt]

| Script do UdonChat | Estado da adaptação |
| --- | --- |
| `ChatController` | Adaptado (`ChatController.cs`) |
| `ChatEventHandler` | Adaptado (`ChatEventHandler.cs`), com chamada direta, sem barramento de eventos |
| `UdonLogger` + `LoggerButtons` | Adaptados como `UdonChatLog.cs`, um buffer circular mais simples |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Removidos, chamadas diretas substituem o barramento |
| `InWorldKeyboardManager` + 12 scripts de teclado | Não adaptados, use o teclado nativo |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Não adaptados, fazem parte da lógica da interface específica do teclado |

## Estratégia de adaptação [#port-strategy]

### Chamadas diretas no lugar do disparo de eventos por strings do EventReceiver [#from-eventreceiver-string-dispatch-to-direct-calls]

Como o UdonSharp não oferece suporte genérico a ponteiros de função ou delegates para chamadas entre comportamentos, o UdonChat usa strings com os nomes dos eventos para dispará-los.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

No WASM, basta manter uma referência ao outro comportamento e chamar o método.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Rede [#networking]

O envio a todos é feito por uma chamada explícita a `Networking.SendMessage` com `loopback: true`, de modo que o remetente também receba a própria mensagem e a exiba no log. A mensagem contém `[byte tag, string text]`. O método `BufferWriter.Write(string)` acrescenta o sinalizador de valor nulo e o prefixo de comprimento, e `BufferReader.Read(out string)` os interpreta na leitura. O nome do autor vem do argumento `sender` do callback de recebimento, portanto não depende dos dados enviados e ninguém pode publicar com o nome de outra pessoa. Os destinatários também limitam o texto a `maxMessageLength`.

### Filtro de palavras impróprias [#bad-word-filter]

A adaptação mantém o filtro. O script normaliza substituições comuns de letras por números no leet (`1→i`, `3→e` etc.), converte o texto em minúsculas e verifica cada palavra bloqueada com `IndexOf(..., OrdinalIgnoreCase)`. Todo esse processo ocorre no cliente do remetente antes do envio a todos.

## Configuração dos componentes [#wiring]

1. Crie um Canvas com um `InputField` no espaço do mundo para digitar, um `Text` para exibir o log e um `Button` para enviar mensagens.
2. Adicione `ChatController` ao lado do `InputField`. Vincule `input` ao `InputField`, `receiver` ao `ChatEventHandler` (veja abaixo) e configure o array `badWords` no Inspector.
3. Configure o evento OnClick do botão de envio para chamar `ChatController.OnSendClicked`.
4. Adicione `ChatEventHandler` a um GameObject irmão e vincule seu campo `logger` a um `UdonChatLog`.
5. Vincule o campo `output` de `UdonChatLog` ao `Text` do log.

## Teste [#test-it]

O chat é um script de mundo. Envie o mundo e entre na mesma instância com dois clientes. Digite uma mensagem em um deles e pressione o botão de envio. A mensagem aparece no log de ambos os clientes com o nome de usuário do remetente. Experimente uma palavra de `badWords` e confirme que a mensagem nunca chega ao outro cliente.

## Código-fonte [#source]

A adaptação está nos arquivos [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) e [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
