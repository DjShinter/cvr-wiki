---
title: "Dado interativo"
description: Só quem coloca este prop na cena pode lançar o dado, e todos na instância veem o mesmo resultado.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "4611e5432470"
---

Este dado tem um número configurável de faces e mostra como sincronizar o estado de um prop entre os jogadores. Só quem colocou o prop na cena pode lançar o dado. O script envia o resultado com `Reliable`, e cada cliente só aceita mensagens desse jogador. Quando outro cliente carrega o prop mais tarde, a cópia solicita a face atual a quem colocou o prop na cena. O script usa `WasmUtils.GetOwnerContext()` para verificar se o jogador local foi quem colocou o prop na cena.

## Configuração da cena (raiz do prop) [#scene-setup-prop-root]

No GameObject raiz do prop, adicione um componente `DiceRoller` e crie um GameObject filho com `TextMeshProUGUI` para o campo `faceLabel`, que exibe o número sorteado. Para exibir mensagens de status, use também um componente TMP no campo opcional `statusLabel`.

Adicione um `Button` e configure o evento `OnClick ()` para chamar `Roll()`, ou adicione um `CVRInteractable` e faça a mesma chamada em uma operação `MethodCall`. O método `Roll` é `public` e tem o atributo `[ExternallyVisible]`, dois requisitos para que um UnityEvent possa chamá-lo, conforme explica [Redirecionamento de eventos do Unity](../../unity-events-rewiring.md).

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

O exemplo indica o nome completo `UnityEngine.Random` porque `using System;` também traz `System.Random` para o escopo.

## Protocolo de mensagens [#message-protocol]

| Marcador | Nome | De quem e para quem | Pacote de dados |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | De quem colocou o prop na cena para todos ou para quem solicitou o resultado | Face como `int` |
| 2 | `MSG_REQUEST` | De quem vê o prop para quem o colocou na cena | Nenhum |

## Autoridade de quem colocou o prop na cena [#why-spawner-authoritative]

Cada cliente que vê o prop tem uma cópia na cena, mas só quem colocou o prop na cena deve alterar o estado dele. Se cada cliente lançasse o dado por conta própria, os jogadores veriam números diferentes. Como apenas o cliente com autoridade lança o dado e distribui o resultado, todos veem o mesmo número. Ao receber a mensagem, cada cliente verifica o remetente para impedir que outros jogadores falsifiquem o resultado de um lançamento.

## Sincronização de cópias carregadas mais tarde [#late-viewer-re-sync]

Quem entra na instância depois de um lançamento só carrega a cópia do prop após o envio do resultado por quem colocou o prop na cena. Como a máquina virtual desse jogador ainda não existia na hora do envio, é a nova cópia que solicita o resultado. Em `Start`, ela envia `MSG_REQUEST` ao ID de rede de quem colocou o prop na cena, que responde com `MSG_RESULT` apenas ao remetente. Como a solicitação parte da máquina virtual que vai receber a resposta, ela só pode chegar ao destinatário quando essa máquina virtual já está pronta.

## Dicas e erros comuns [#tips-and-common-mistakes]

Use `WasmUtils.GetOwnerContext()` para verificar se o cliente local pertence a quem colocou o prop na cena. Para impedir que outro jogador altere o estado do prop, confira o remetente de toda mensagem `MSG_RESULT` com `Prop.GetCurrentProp().GetSpawner()`. Valide também os dados da mensagem, como faz o manipulador ao descartar valores de face fora de `1..sides`. Use `Reliable` para eventos pontuais como o lançamento do dado. Como a ação parte do jogador, envie o resultado uma vez por lançamento, sem recorrer a `Update` para repetir o envio. Ao responder a uma solicitação, enderece a resposta apenas ao remetente com `new short[] { sender.GetNetworkId() }`.

A chamada `prop.Destroy()` exige o contexto de proprietário `Self`. Por isso, só funciona na máquina virtual de quem colocou o prop na cena e lança uma exceção nos demais clientes.

Observe que a sobrecarga de `Random.Range` para inteiros inclui `min` e exclui `max`. Como `Random.Range(1, 7)` produz valores de 1 a 6, o exemplo usa `sides + 1` para incluir a última face no sorteio.

## Validador [#validator]

Para validar `DiceRoller.cs`, cole o código no [validador](../../validator.mdx) e selecione o contexto **Prop**. O script também passa no contexto **World**, pois dispensa APIs exclusivas de mundos.

## Extensões do exemplo [#extending-it]

| Extensão | Como fazer |
| --- | --- |
| Lançamento de vários dados | Lance N dados e envie os resultados como `byte[]`. `BufferWriter.Write(byte[])` acrescenta o comprimento do array. |
| Dado sujeito à física | Troque o sorteio por clique por um dado físico e leia a face de cima quando ele parar. |
| Animação de troca de faces | Alterne os valores no rótulo da face por 200 ms antes de exibir o resultado. |
| Histórico de lançamentos | Guarde os 10 últimos resultados em um buffer circular e mostre-os em um segundo rótulo. |

## Código-fonte completo [#full-source]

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

A página [Exemplos de scripts para props](/wasm/examples/prop/) resume os recursos disponíveis nesse contexto, e [Eventos](../../events.md#prop-events) reúne as assinaturas dos eventos de prop. A página [Rede](../../networking.md) detalha `SendType` e o endereçamento de mensagens.
