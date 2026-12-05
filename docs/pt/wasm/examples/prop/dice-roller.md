---
title: "Prop de dado"
description: Um prop de dado que só pode ser lançado por quem o colocou na cena, com o mesmo resultado para todos na instância.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "4611e5432470"
---

Este prop é um dado com um número configurável de faces e mostra como manter o estado de um prop igual para todos. Só quem colocou o dado na cena pode lançá-lo. Os resultados são enviados com `Reliable`, e os demais clientes só aceitam mensagens enviadas por quem colocou o prop na cena. Quando uma cópia do prop carrega mais tarde, ela pede a face atual a esse jogador. Use `WasmUtils.GetOwnerContext()` para identificar se o cliente local colocou o prop na cena.

## Configuração da cena (raiz do prop)

Você precisa de um GameObject raiz do prop com um componente `DiceRoller` e um filho `TextMeshProUGUI` para `faceLabel`, que exibe o número sorteado. Se quiser mostrar mensagens de status, adicione também um TMP para `statusLabel`.

Adicione um `Button` cujo `OnClick ()` chame `Roll()` ou use um `CVRInteractable` com uma operação `MethodCall` que faça essa chamada. `Roll` é `public` e tem o atributo `[ExternallyVisible]`, como exigem os métodos chamados por UnityEvents. Veja [Redirecionamento de eventos do Unity](../../unity-events-rewiring.md).

## Trecho principal do código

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

O código usa o nome completo `UnityEngine.Random` porque `using System;` também coloca `System.Random` no escopo.

## Protocolo de mensagens

| Marcador | Nome | De quem e para quem | Pacote de dados |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | De quem colocou o prop na cena para todos ou para quem solicitou o resultado | Face como `int` |
| 2 | `MSG_REQUEST` | De quem vê o prop para quem o colocou na cena | Nenhum |

## Por que a autoridade fica com quem colocou o prop na cena

O prop existe na cena de cada jogador que o vê, mas só quem o colocou na cena deve alterar seu estado. Se cada cliente lançasse o dado por conta própria, cada jogador veria um número diferente. Quando apenas o cliente com autoridade lança o dado e envia o resultado a todos, todos veem o mesmo número. Conferir o remetente da mensagem impede que outros jogadores falsifiquem o resultado.

## Ressincronização de quem carrega o prop mais tarde

Quem entra na instância depois de um lançamento carrega o prop depois de quem o colocou na cena. A mensagem com o resultado foi enviada antes de existir a máquina virtual desse jogador. Em `Start`, o cliente que acabou de carregar a cópia envia `MSG_REQUEST` ao ID de rede de quem colocou o prop na cena, que responde com `MSG_RESULT` só para o remetente. A própria máquina virtual de quem solicita envia a mensagem, então a solicitação só sai quando ela já está pronta para receber a resposta.

## Dicas e erros comuns

Use `WasmUtils.GetOwnerContext()` para verificar se você colocou o prop na cena. Ao receber qualquer `MSG_RESULT`, compare o remetente com `Prop.GetCurrentProp().GetSpawner()`. Sem essa verificação, outros jogadores podem enviar mensagens que alteram o estado. Valide também o pacote de dados. O código descarta faces fora de `1..sides`. `Reliable` é o tipo de envio adequado para eventos discretos como lançamentos. Como o jogador inicia cada lançamento, envie a mensagem uma vez por lançamento. Não envie a cada `Update`. Ao responder a uma solicitação, use `new short[] { sender.GetNetworkId() }` para endereçar a resposta apenas ao solicitante.

`prop.Destroy()` exige o contexto de proprietário `Self`, então lança uma exceção nos clientes de quem só vê o dado. Apenas a máquina virtual de quem colocou o prop na cena pode fazer essa chamada.

Confira os limites de `Random.Range`. A sobrecarga para inteiros inclui `min` e exclui `max`. Assim, `Random.Range(1, 7)` retorna de 1 a 6, e é por isso que o exemplo usa `sides + 1`.

## Validador

Cole `DiceRoller.cs` no [validador](../../validator.mdx) e selecione o contexto **Prop**. O script dispensa APIs exclusivas de mundos e também passa no contexto **World**.

## Como ampliar o exemplo

| Extensão | Como fazer |
| --- | --- |
| Lançamento de vários dados | Lance N dados e envie os resultados como `byte[]`. `BufferWriter.Write(byte[])` acrescenta o comprimento do array. |
| Dado sujeito à física | Troque o sorteio por clique por um dado físico e leia a face de cima quando ele parar. |
| Animação de troca de faces | Alterne os valores no rótulo da face por 200 ms antes de exibir o resultado. |
| Histórico de lançamentos | Guarde os 10 últimos resultados em um buffer circular e mostre-os em um segundo rótulo. |

## Código-fonte completo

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

## Veja também

[Contexto de prop](/wasm/examples/prop/) descreve o que um script de prop pode fazer. Consulte [Eventos](../../events.md#prop-events) para ver as assinaturas dos eventos de prop e [Rede](../../networking.md) para os detalhes de `SendType` e do endereçamento.
