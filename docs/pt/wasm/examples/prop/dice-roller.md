---
title: "Prop: dado interativo"
description: Prop de dado que só pode ser lançado por quem o colocou na cena e cujo resultado é o mesmo para todos na instância.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "791d921ed5c1"
---

Este prop de dado tem um número configurável de faces e serve como exemplo compacto de como manter o mesmo estado de um prop para todos. Só quem colocou o prop na cena pode lançar o dado. O resultado é enviado em uma mensagem `Reliable`, e cada cópia só aceita resultados enviados por quem colocou o prop na cena. Quando outro jogador carrega o prop mais tarde, a cópia solicita a face atual a quem colocou o prop na cena.

## Configuração da cena [#scene-setup]

1. Crie o GameObject raiz do prop com um componente `CVR Spawnable` e adicione a ele o componente `DiceRoller`.
2. Adicione um `Canvas` no espaço do mundo sob a raiz, com um `TextMeshProUGUI` para exibir a face do dado, e arraste-o para `Face Label`. Um segundo rótulo para `Status Label` é opcional.
3. Defina o valor de `Sides` (`6` por padrão).
4. Configure um meio para o jogador lançar o dado: um `Button` no Canvas cujo evento On Click () chame `Roll()`, ou um `CVR Interactable` em um collider com uma ação cuja operação Method Call chame `DiceRoller.Roll`. O método `Roll` é `public` e tem o atributo `[ExternallyVisible]`, ambos necessários (a página [Redirecionamento de eventos do Unity](../../unity-events-rewiring.md) explica o motivo).

## Trecho de lançamento do dado [#code-highlights]

```csharp
[ExternallyVisible]
public void Roll()
{
    if (!IsSpawner()) { SetStatus("only the spawner can roll"); return; }
    int face = UnityEngine.Random.Range(1, Mathf.Max(2, sides + 1));
    ApplyResult(face);
    SendResult(face, null);
}

private bool IsSpawner()
{
    // Ownership context is "Self" on the spawner's client for prop VMs.
    return WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
}
```

O nome `UnityEngine.Random` aparece por extenso porque `using System;` também coloca `System.Random` no escopo.

## Protocolo de mensagens [#message-protocol]

| Marcador | Nome | Origem e destino | Dados da mensagem |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | De quem colocou o prop na cena para todos ou para quem solicitou o resultado | Face como `int` |
| 2 | `MSG_REQUEST` | De quem carrega o prop para quem o colocou na cena | Nenhum |

## Autoridade de quem colocou o prop na cena [#why-the-spawner-decides]

O prop está presente na cena de cada jogador que o visualiza, mas só quem o colocou na cena deve alterar seu estado. Se cada cliente lançasse o dado por conta própria, os jogadores veriam números diferentes. Como só quem colocou o prop na cena faz o lançamento e envia o resultado, todos veem o mesmo número. A verificação do remetente no recebimento impede que outros jogadores falsifiquem um lançamento. O remetente é identificado pelo jogo independentemente dos dados da mensagem, por isso é possível confiar nessa identificação.

## Sincronização de cópias carregadas mais tarde [#late-viewers]

Quem entra na instância depois de um lançamento carrega o prop após quem o colocou na cena, portanto o resultado já foi enviado antes de existir a nova cópia. Para evitar depender de uma estimativa de quando o prop estará pronto, a própria cópia solicita o resultado. Em `Start`, uma cópia que não pertence a quem colocou o prop na cena envia `MSG_REQUEST` ao ID de rede desse jogador, que responde com `MSG_RESULT` apenas ao remetente. Como a solicitação parte da própria cópia recém-carregada, só pode chegar depois que ela começa a executar o script.

## Contextos compatíveis [#where-it-works]

O script foi escrito para um prop. Como não usa recursos exclusivos de mundos, também compila e é executado em um mundo. Nesse contexto, porém, `WasmUtils.GetOwnerContext()` retorna `Any`, `IsSpawner()` retorna falso em todos os clientes e ninguém consegue lançar o dado até que a verificação de quem colocou o prop na cena seja substituída por um critério próprio de autoridade, como em [06: contador sincronizado pela rede](../06-networked-counter.md). Em um avatar, o script falha na build atual do jogo ([Exemplos de scripts para avatares](../avatar/index.md)). Em um prop, ele só é executado nos clientes cujo filtro de conteúdo Scripts permita a execução dos scripts do prop, por padrão o de quem o colocou na cena e os de seus amigos. Os demais jogadores veem o dado sem o script e nunca veem um lançamento.

## Teste [#test-it]

Na build atual do jogo, Build & Test não coloca props na cena (o ChilloutVR exibe "Loading local test prop", mas nada aparece). Envie o prop. Para verificar se o lançamento funciona, basta colocá-lo na cena em um cliente. Para testar a sincronização, entre na mesma instância com um segundo cliente cujo jogador seja amigo do primeiro ou cujo filtro Scripts para props esteja definido como Show. Caso contrário, esse cliente não terá uma cópia do script.

1. Coloque o dado na cena no primeiro cliente e faça um lançamento. Os dois clientes exibem a mesma face.
2. Tente lançar o dado no segundo cliente. A linha de status exibe "only the spawner can roll" e nada muda.
3. Saia da instância no segundo cliente e entre novamente. A cópia exibe a última face assim que termina de carregar.

## Dicas e erros comuns [#tips-and-common-mistakes]

Use `WasmUtils.GetOwnerContext()` para verificar se o jogador local colocou o prop na cena e, em toda mensagem `MSG_RESULT` recebida, compare o remetente com `Prop.GetCurrentProp().GetSpawner()`. Se essa verificação faltar em qualquer mensagem que altere o estado, outros jogadores poderão modificá-lo. Valide também os dados da mensagem. O manipulador descarta valores de face fora de `1..sides`. O tipo de envio `Reliable` é apropriado para eventos pontuais como lançamentos. Como o lançamento depende de uma ação do jogador, envie o resultado uma vez por lançamento, sem repetir o envio a cada `Update`. Ao responder a uma solicitação, enderece a resposta com `new short[] { sender.GetNetworkId() }` para que chegue apenas ao remetente.

A chamada `Prop.Destroy()` só funciona no cliente de quem colocou o prop na cena. Nos demais clientes, ela lança uma exceção.

Observe os limites de `Random.Range`. A sobrecarga para inteiros inclui `min` e exclui `max`. Assim, `Random.Range(1, 7)` retorna valores de 1 a 6, motivo pelo qual o exemplo usa `sides + 1`.

## Validador [#validator]

Cole o script no [validador](../../validator.mdx) e selecione o contexto Prop. Como o script não usa recursos exclusivos de mundos, também passa no contexto World.

## Extensões do exemplo [#extending-it]

| Extensão | Como fazer |
| --- | --- |
| Lançamento de vários dados | Lance N dados e envie os resultados como `byte[]`. O método `BufferWriter.Write(byte[])` acrescenta o comprimento automaticamente. |
| Dado sujeito à física | Substitua o lançamento por clique por um dado físico e leia a face de cima quando ele parar. |
| Animação de troca de faces | Alterne os valores no rótulo da face por 200 ms antes de exibir o resultado. |
| Histórico de lançamentos | Mantenha os 10 últimos resultados em um buffer circular e exiba-os em um segundo rótulo. |

## Código-fonte completo [#full-source]

O script foi feito para um prop. Também é possível baixá-lo em [/assets/examples/prop/DiceRoller.cs](/assets/examples/prop/DiceRoller.cs).

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class DiceRoller : WasmBehaviour
{
    public TextMeshProUGUI faceLabel;
    public TextMeshProUGUI statusLabel;
    public int sides = 6;

    [WasmSerialized] private int lastRoll = 0;

    private const byte MSG_RESULT = 1;
    private const byte MSG_REQUEST = 2;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        Refresh();
        // A viewer whose copy of the prop just loaded asks the spawner for the current face.
        if (!IsSpawner()) RequestState();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    // Called from a Unity Button.onClick on the prop.
    [ExternallyVisible]
    public void Roll()
    {
        if (!IsSpawner()) { SetStatus("only the spawner can roll"); return; }
        int face = UnityEngine.Random.Range(1, Mathf.Max(2, sides + 1));
        ApplyResult(face);
        SendResult(face, null);
    }

    private void ApplyResult(int face)
    {
        lastRoll = face;
        Refresh();
        SetStatus($"rolled {face}");
    }

    private void SendResult(int face, short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_RESULT);
        w.Write(face);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    private void RequestState()
    {
        Player spawner = GetSpawner();
        if (spawner == null) return;
        using var w = new BufferWriter(4);
        w.Write(MSG_REQUEST);
        Networking.SendMessage(w, new short[] { spawner.GetNetworkId() }, SendType.Reliable);
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1 || sender == null) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);

        if (tag == MSG_REQUEST)
        {
            // Only the spawner answers, and only to the player who asked.
            if (IsSpawner() && lastRoll > 0) SendResult(lastRoll, new short[] { sender.GetNetworkId() });
            return;
        }

        if (tag != MSG_RESULT) return;

        // Accept results only from the prop's spawner.
        Player spawner = GetSpawner();
        if (spawner == null || sender != spawner) return;

        r.Read(out int face);
        if (face < 1 || face > sides) return;
        ApplyResult(face);
    }

    private static Player GetSpawner()
    {
        Prop current = Prop.GetCurrentProp();
        return current != null ? current.GetSpawner() : null;
    }

    private bool IsSpawner()
    {
        // Ownership context is "Self" on the spawner's client for prop VMs.
        return WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
    }

    private void Refresh()
    {
        if (faceLabel != null) faceLabel.text = lastRoll > 0 ? $"{lastRoll}" : "-";
    }

    private void SetStatus(string s)
    {
        if (statusLabel != null) statusLabel.text = s;
    }
}
```

## Tópicos relacionados [#related]

A página [Exemplos de scripts para props](/wasm/examples/prop/) apresenta os recursos disponíveis nesse contexto, [Eventos](../../events.md#prop-events) reúne as assinaturas dos eventos de prop e [Rede](../../networking.md) detalha `SendType` e o endereçamento de mensagens.
