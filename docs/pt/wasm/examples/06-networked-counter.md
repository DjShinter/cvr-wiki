---
title: "06: Contador em rede"
description: "Contador compartilhado por todos na instância: o jogador com o menor ID de rede detém a autoridade e envia atualizações Reliable com BufferWriter."
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "23ef4113ad82"
---

Este exemplo adapta o contador de cliques para compartilhar o valor com todos na instância. Um jogador, o que tem autoridade, altera `count` e envia o valor a todos. Os demais clientes aplicam as atualizações que recebem desse jogador. O exemplo usa `Networking.SendMessage`, `Networking.OnReceiveMessage`, `BufferWriter` e `BufferReader`, além de transferir a autoridade quando o jogador responsável sai. O script foi escrito para mundos.

## Configuração da cena [#scene-setup]

Monte a cena da mesma forma que no exemplo [02: Contador de cliques](02-click-counter.md), com um Canvas no modo World Space, um ou dois componentes Button e um `TextMeshProUGUI` para exibir o valor. Adicione o componente `NetworkedCounter` no lugar de `ClickCounter`. Arraste o rótulo para `Display` e vincule os botões a `OnClicked` e `OnResetClicked`.

## Código [#code]

Este script é destinado a mundos. Ele também funciona em props.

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

O script também está disponível para download em [/assets/examples/06_NetworkedCounter.cs](/assets/examples/06_NetworkedCounter.cs).

## Modelo de autoridade [#the-authority-pattern]

Dois problemas comuns em scripts em rede são as alterações simultâneas de estado por todos os clientes, que geram conflitos e fazem os valores divergir, e o envio de atualizações por clientes sem autoridade que os demais acabam aceitando.

O script evita os dois problemas ao reservar as alterações de estado a um único jogador. `Networking.GetInstanceOwner()` parece a escolha natural, mas, na build atual do jogo, a chamada não retorna um jogador real. Por isso, a comparação com `LocalPlayer.PlayerObject` nunca é verdadeira em nenhum cliente. Cada cliente determina a autoridade por conta própria. `GetAuthority` percorre `Player.GetAllPlayers()` (os jogadores remotos e o jogador local) e retorna quem tem o menor ID de rede. O servidor atribui os IDs de rede, que são iguais em todos os clientes. Assim, todos chegam ao mesmo jogador sem enviar mensagens. Como a ordem da lista varia entre clientes, o script compara os IDs em vez de selecionar a primeira entrada.

Quatro partes do código dependem dessa escolha:

1. As alterações locais são restritas. `OnClicked` e `OnResetClicked` encerram a chamada se `IsAuthority()` retornar falso, de modo que clicar em qualquer outro cliente não tem efeito.
2. As mensagens recebidas passam por uma verificação. `HandleMessage` descarta qualquer mensagem cujo `sender` seja diferente do jogador retornado por `GetAuthority()`. O próprio jogo preenche `sender`, por isso um cliente não pode se passar por outro jogador.
3. Quem entra depois recebe o valor. `OnPlayerJoined` é executado em todos os clientes quando alguém entra, inclusive no cliente do próprio jogador que acaba de entrar. O jogador com autoridade envia o valor atual do contador para que esse jogador o receba.
4. A transferência de autoridade dispara uma nova sincronização. `OnPlayerLeft` chama `IsAuthority(player)` com o jogador que saiu como argumento `ignore`, pois ele ainda pode constar na lista durante a execução do evento. O cliente que assume a autoridade envia imediatamente o valor do próprio contador, e todos passam a usar esse valor.

## Serialização da mensagem [#packing-the-message]

A mensagem contém um byte que identifica o tipo seguido do valor do contador:

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` grava valores primitivos em um buffer de bytes obtido de um pool compartilhado. A declaração `using var` devolve o buffer ao pool depois do envio da mensagem. `Networking.SendMessage(BufferWriter, ...)` envia apenas os bytes já gravados. No recebimento, `BufferReader` lê os valores na mesma ordem a partir do `Span<byte>` que chega ao manipulador. A leitura além do fim do buffer lança `IndexOutOfRangeException`. A referência de [leitura e escrita de buffers](../api/buffer-reader-writer.md) descreve o formato.

O byte que identifica o tipo de mensagem permite ampliar o protocolo sem quebrar o código antigo. Mensagens futuras podem usar `MSG_RESET = 2`, `MSG_SNAPSHOT = 3` e assim por diante, pois o manipulador ignora os identificadores que não reconhece.

## Escolha do tipo de envio [#choosing-a-send-type]

Os cliques nos botões são eventos discretos, por isso o script passa `SendType.Reliable` para garantir que todos os clientes recebam todas as atualizações na ordem de envio. Se o argumento for omitido, `SendMessage` usa `SendType.Unreliable`. Para fluxos contínuos, como o envio de uma posição a cada quadro, use `Unreliable` ou `UnreliableSequenced`.

## Limites [#limits]

Todos os scripts de um mundo ou de uma mesma cópia de um prop colocado na cena compartilham um limite de envio de cerca de 8 KB por segundo, com picos de até 32 KB. Uma mensagem com mais de 8113 bytes é descartada sem erro. O remetente só recebe a própria mensagem se a chamada incluir `loopback: true`. A página [Rede](../networking.md) apresenta os limites e as regras de seleção dos destinatários.

## Tipos de conteúdo compatíveis [#where-it-works]

Tanto mundos quanto props podem usar `Networking`. No caso de um prop, cada cópia do mesmo prop colocado na cena se comunica com as demais cópias. Em avatares, as mensagens enviadas por quem usa o avatar nunca chegam aos outros jogadores na build atual do jogo ([Exemplos para avatares](avatar/index.md)).

## Teste do exemplo [#test-it]

Build & Test só carrega o mundo no cliente local. Portanto, envie o mundo e entre na mesma instância com dois clientes (outro jogador ou uma segunda conta).

1. Clique nos dois clientes. Apenas um deles, o que tem autoridade, altera o número, e os dois rótulos exibem o mesmo valor.
2. Peça a um terceiro jogador que entre ou entre novamente com o segundo cliente. O rótulo de quem acaba de entrar exibe o valor atual do contador imediatamente.
3. Faça o jogador com autoridade sair. O cliente restante assume a autoridade, conserva o valor do contador e seus cliques passam a funcionar.

Se os rótulos mostrarem valores diferentes, consulte o log do jogo de cada cliente ([Logs do jogo](/logs/)) e procure exceções em `HandleMessage`.

## Extensões do exemplo [#extending-it]

Um contador por jogador dispensa a eleição de uma autoridade. Use um `Dictionary<short, int>` indexado por `Player.GetNetworkId()` e faça cada jogador enviar o próprio valor.

O script envia o valor a todos quando alguém entra, o que tem baixo custo quando o estado é um único inteiro. Para sincronizar um estado maior, faça o jogador com autoridade enviar `MSG_COUNT` apenas para `new short[] { player.GetNetworkId() }` em `OnPlayerJoined(Player player)`. O mundo ainda pode estar carregando no cliente que acabou de entrar, por isso uma opção mais confiável é fazer esse cliente solicitar o valor no próprio `Start`.

Se os jogadores clicarem rapidamente, use `Time.time` para agrupar os cliques em sequência e reduzir a quantidade de mensagens. Para que todos possam clicar, faça os outros clientes enviarem uma solicitação de clique ao jogador com autoridade, que aplica a alteração e envia o resultado.

A página [Eventos](../events.md) documenta `OnPlayerJoined`, `OnPlayerLeft` e o delegate `Networking.OnReceiveMessage`, e a página [Rede](../networking.md) explica o modelo de autoridade em mais detalhes.
