---
title: "06: Contador em rede"
description: Um contador compartilhado por todos na instância, em que o jogador com o menor ID de rede assume a autoridade e envia atualizações com Reliable. BufferWriter e BufferReader gravam e leem os dados das mensagens.
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "b8708690e529"
---

Este exemplo sincroniza o valor do contador de cliques entre todos os clientes da instância. O jogador com autoridade altera `count` e envia o novo valor a todos, enquanto os demais clientes aplicam as atualizações que recebem desse jogador com `Reliable`. O script troca mensagens com `Networking.SendMessage` e `Networking.OnReceiveMessage`, grava e lê os dados com `BufferWriter` e `BufferReader` e transfere a autoridade por meio de `OnPlayerLeft`.

## Configuração da cena (contexto de mundo) [#scene-setup-world-context]

Monte a cena conforme o exemplo [02: Contador de cliques](02-click-counter.md). Use um Canvas, um ou dois componentes Button e um `TextMeshProUGUI` para mostrar o valor. Vincule os botões a `OnClicked` e `OnResetClicked` e adicione o componente `NetworkedCounter` no lugar de `ClickCounter`.

## Código [#code]

```csharp
using System;
using UnityEngine;
using TMPro;
using WasmScripting;
using CVR;

public partial class NetworkedCounter : WasmBehaviour
{
    public TextMeshProUGUI display;

    [WasmSerialized] private int count;

    private const byte MSG_COUNT = 1;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        Refresh();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        if (!IsAuthority()) return;
        count++;
        Broadcast();
        Refresh();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        if (!IsAuthority()) return;
        count = 0;
        Broadcast();
        Refresh();
    }

    // The authority sends the count to everyone when someone joins, and the next
    // authority takes over (and resends) when the current one leaves.
    public void OnPlayerJoined(Player player)
    {
        if (IsAuthority()) Broadcast();
    }

    public void OnPlayerLeft(Player player)
    {
        if (IsAuthority(player)) Broadcast();
    }

    // Networking.GetInstanceOwner() returns no player in the current game build, so every
    // client picks the same authority itself: the player with the lowest network id.
    // Pass the player who is leaving as ignore, because they can still be listed in OnPlayerLeft.
    private static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
        {
            if (p == null || p == ignore) continue;
            if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
        }
        return best;
    }

    private static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore);
        Player me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }

    private void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_COUNT);
        w.Write(count);
        Networking.SendMessage(w, playerIds: null, SendType.Reliable);
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        if (tag != MSG_COUNT) return;
        r.Read(out int newCount);

        Player owner = GetAuthority();
        if (owner == null || sender == null || sender != owner) return;

        count = newCount;
        Refresh();
    }

    private void Refresh()
    {
        if (display != null) display.text = $"Shared clicks: {count}";
    }
}
```

O arquivo `examples/06_NetworkedCounter.cs` contém o código-fonte.

## Modelo de autoridade [#the-authority-pattern]

Dois problemas estão entre os mais difíceis de corrigir em scripts em rede. Quando todos podem alterar o estado, as alterações podem entrar em conflito, os valores podem divergir entre clientes ou o resultado pode depender de quem escreveu por último. Também é possível que clientes sem autoridade enviem mensagens indevidas e que os demais as aceitem.

O script evita os dois problemas ao reservar as alterações de estado a um único jogador. `Networking.GetInstanceOwner()` seria uma escolha natural, mas, na build atual do jogo, é uma implementação provisória que não retorna um jogador real. Por isso, a comparação com `LocalPlayer.PlayerObject` é sempre falsa em todos os clientes. Cada cliente determina a autoridade por conta própria com `GetAuthority`, que percorre `Player.GetAllPlayers()` (os jogadores remotos e o jogador local) e retorna quem tem o menor ID de rede. Como o servidor atribui esses IDs e eles são iguais em todos os clientes, a escolha é a mesma em toda a instância, sem troca de mensagens. A ordem da lista varia entre clientes, por isso o script compara os IDs em vez de selecionar o primeiro da lista.

A escolha da autoridade determina o comportamento do script em quatro pontos.

1. Só o cliente com autoridade pode alterar o contador. `OnClicked` e `OnResetClicked` encerram a chamada se `IsAuthority()` retornar falso, de modo que os cliques nos demais clientes não têm efeito.
2. Para validar as mensagens recebidas, `HandleMessage` descarta qualquer mensagem cujo `sender` seja diferente do jogador retornado por `GetAuthority()`.
3. Para sincronizar quem acaba de entrar, o jogador com autoridade envia o valor atual do contador a todos em `OnPlayerJoined`.
4. A troca de autoridade dispara uma nova sincronização. Como o jogador que saiu ainda pode constar na lista enquanto o evento é processado, `OnPlayerLeft` chama `IsAuthority(player)` com esse jogador no argumento `ignore`. O cliente que assume a autoridade envia imediatamente o próprio valor a todos, que passam a usar esse mesmo valor.

## Serialização com BufferWriter e BufferReader [#serialization-with-bufferwriter-and-bufferreader]

Os campos da mensagem seguem esta ordem no formato binário.

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` usa temporariamente um array do pool compartilhado, e a declaração `using var` garante a devolução do array depois do envio da mensagem. `Networking.SendMessage(BufferWriter, ...)` envia apenas os bytes já gravados (`writer.Span`). No recebimento, `BufferReader` é uma `ref struct` que lê diretamente o `Span<byte>` fornecido pelo host, sem copiar os dados. A referência de [leitura e escrita de buffers](../api/buffer-reader-writer.md) descreve o formato dos dados.

O byte que identifica o tipo de mensagem permite ampliar o protocolo sem quebrar o código de leitura. É possível definir marcadores para novos tipos, como `MSG_RESET = 2` e `MSG_SNAPSHOT = 3`, pois o manipulador ignora os que não reconhece.

## Escolha de SendType [#sendtype-choice]

Como os cliques são eventos discretos, o exemplo usa `SendType.Reliable` para garantir que todos os clientes recebam todas as atualizações na ordem de envio. Para fluxos contínuos, como o envio de uma posição a cada quadro, use `SendType.Unreliable` ou `SendType.UnreliableSequenced`.

## Modelo de permissões [#permission-model]

Os bindings de `Networking.SendMessage`, `Networking.OnReceiveMessage`, `Player.GetAllPlayers`, `Player.GetNetworkId` e `LocalPlayer.PlayerObject` estão disponíveis em mundos e props, e essas chamadas dispensam verificação de acesso. Cada máquina virtual tem um limite para a taxa de envio. A documentação de [rede](../networking.md) detalha esses limites, os tipos de envio e as formas de indicar os destinatários.

## Extensões do exemplo [#extending-it]

Um contador por jogador dispensa a eleição de uma autoridade. Use um `Dictionary<short, int>` indexado por `Player.GetNetworkId()` e faça cada jogador enviar o valor do próprio contador a todos.

O script envia o estado a todos a cada nova entrada na instância, o que tem baixo custo quando o estado é um único inteiro. Para sincronizar um estado maior, faça o jogador com autoridade enviar `MSG_COUNT` apenas para `new short[] { player.GetNetworkId() }` em `OnPlayerJoined(Player player)`. Como o mundo ainda pode estar carregando no cliente que acabou de entrar, esse cliente pode solicitar o valor no próprio `Start` para tornar a sincronização mais confiável.

Se os cliques ocorrerem em sequência rápida, use `Time.time` para agrupar os mais próximos e reduzir o número de mensagens. Para uma interface otimista, permita que os demais clientes enviem uma solicitação de clique ao jogador com autoridade, que aplica a alteração e envia o resultado a todos.

A referência de [eventos](../events.md) documenta `OnPlayerJoined`, `OnPlayerLeft` e o delegate `Networking.OnReceiveMessage`, e a documentação de [rede](../networking.md) detalha o modelo de autoridade.
