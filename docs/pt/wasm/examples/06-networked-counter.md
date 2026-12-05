---
title: "06: Contador em rede"
description: Um contador compartilhado por todos na instância. O jogador com o menor ID de rede tem a autoridade e envia atualizações com Reliable, usando BufferWriter e BufferReader para gravar e ler os dados.
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "b8708690e529"
---

Este exemplo compartilha o valor do contador de cliques com todos na instância. O jogador que tem a autoridade altera `count` e envia o valor a todos. Os demais clientes aplicam as atualizações que recebem desse jogador com `Reliable`. O script usa `Networking.SendMessage` e `Networking.OnReceiveMessage` para trocar mensagens, `BufferWriter` e `BufferReader` para gravar e ler os dados e `OnPlayerLeft` para transferir a autoridade.

## Configuração da cena (contexto de mundo)

Configure a cena como em [02: Contador de cliques](02-click-counter.md), com um Canvas, um ou dois componentes Button e um `TextMeshProUGUI` para exibir o valor. Configure os botões para chamar `OnClicked` e `OnResetClicked` e adicione o componente `NetworkedCounter` no lugar de `ClickCounter`.

## Código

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

O código-fonte está em `examples/06_NetworkedCounter.cs`.

## Como a autoridade funciona

Dois problemas comuns em scripts em rede dão trabalho para resolver. Quando todos podem alterar o estado, as escritas podem entrar em conflito, os valores podem divergir e o resultado pode depender de quem escreveu por último. Quando clientes sem autoridade enviam mensagens indevidas, os outros clientes podem aceitá-las.

Para evitar os dois problemas, só um jogador pode alterar o estado. `Networking.GetInstanceOwner()` parece uma escolha natural, mas na build atual do jogo é uma implementação provisória que não retorna um jogador real. Por isso, a comparação com `LocalPlayer.PlayerObject` nunca dá verdadeiro em cliente algum. Cada cliente determina a autoridade por conta própria. `GetAuthority` percorre `Player.GetAllPlayers()` (os jogadores remotos e você) e retorna quem tem o menor ID de rede. O servidor atribui esses IDs, que são iguais em todos os clientes. Assim, todos escolhem o mesmo jogador sem trocar mensagens. A ordem da lista pode variar entre clientes, por isso o script compara os IDs em vez de pegar o primeiro da lista.

Quatro partes do código dependem dessa escolha.

1. A escrita local depende da autoridade. `OnClicked` e `OnResetClicked` retornam imediatamente se `IsAuthority()` der falso. Assim, clicar em qualquer outro cliente não tem efeito.
2. O script verifica quem enviou cada mensagem. `HandleMessage` descarta mensagens cujo `sender` difere de `GetAuthority()`.
3. Quem entra recebe o valor. Em `OnPlayerJoined`, o jogador com autoridade envia o valor atual do contador a todos, inclusive a quem acabou de chegar.
4. A transferência de autoridade sincroniza o valor de novo. `OnPlayerLeft` chama `IsAuthority(player)` com o jogador que está saindo como `ignore`, pois ele ainda pode constar na lista enquanto o evento é processado. O cliente que assume a autoridade reenvia seu valor imediatamente, e todos passam a usar esse valor.

## Serialização com BufferWriter e BufferReader

A mensagem segue este formato binário.

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` pega emprestado um array do pool de arrays compartilhado, e a declaração `using var` o devolve após o envio da mensagem. `Networking.SendMessage(BufferWriter, ...)` envia só os bytes já gravados (`writer.Span`). No recebimento, `BufferReader` é uma `ref struct` que lê diretamente do `Span<byte>` fornecido pelo host, sem fazer cópias. [Leitura e escrita de buffers](../api/buffer-reader-writer.md) documenta o formato dos dados.

O byte que serve de marcador de mensagem permite ampliar o protocolo sem quebrar o código que interpreta as mensagens. Você pode definir outros marcadores, como `MSG_RESET = 2` e `MSG_SNAPSHOT = 3`. O código que trata as mensagens ignora os marcadores que desconhece.

## Escolha de SendType

Cliques em botões são eventos discretos. Use `SendType.Reliable` para garantir que todos os clientes recebam todas as atualizações na ordem de envio. Para fluxos contínuos, como uma posição enviada a cada quadro, use `SendType.Unreliable` ou `SendType.UnreliableSequenced`.

## Modelo de permissões

`Networking.SendMessage`, `Networking.OnReceiveMessage`, `Player.GetAllPlayers`, `Player.GetNetworkId` e `LocalPlayer.PlayerObject` têm bindings para mundos e props e dispensam verificação de acesso. Cada máquina virtual tem um limite de envio. A página [Rede](../networking.md) lista os limites, os tipos de envio e como indicar os destinatários.

## Como ampliar o exemplo

Para manter um contador por jogador, você pode dispensar a autoridade. Use um `Dictionary<short, int>` com `Player.GetNetworkId()` como chave e faça cada jogador enviar seu próprio valor a todos.

Quando alguém entra, o script envia o valor a todos, o que custa pouco para um único inteiro. Se houver mais dados, faça o jogador com autoridade enviar `MSG_COUNT` apenas para `new short[] { player.GetNetworkId() }` em `OnPlayerJoined(Player player)`. Como o mundo de quem entrou ainda pode estar carregando, é mais confiável fazer o cliente que acabou de entrar solicitar o valor no próprio `Start`.

Se os jogadores clicarem muito rápido, use `Time.time` para agrupar cliques próximos e enviar menos mensagens. Para uma interface otimista, deixe os outros clientes enviarem uma solicitação de clique ao jogador com autoridade, que aplica a alteração e envia o resultado a todos.

[Eventos](../events.md) documenta `OnPlayerJoined`, `OnPlayerLeft` e o delegate `Networking.OnReceiveMessage`. [Rede](../networking.md) explica em mais detalhes como a autoridade funciona.
