---
title: "Avatar: alternância de acessórios"
description: "Duas formas de alternar acessórios do avatar na build atual do jogo: um Toggle em Advanced Settings ou um prop que se encaixa no avatar e usa um script para alternar os acessórios e sincronizar o estado entre os clientes."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "50a9e356ae9d"
---

Na build atual do jogo, um script no próprio avatar não consegue mostrar nem ocultar objetos. Este exemplo mostra duas formas de alternar acessórios. Sem código, você pode usar um Toggle em Advanced Settings do componente `CVR Avatar` para alternar o acessório, e o jogo sincroniza a escolha. Com código, os acessórios ficam em um prop que se encaixa no avatar. Quem colocou o prop na cena alterna entre eles com o botão de correr. O script envia a escolha com `Reliable`, e qualquer cliente que carregar o prop depois pede o estado atual a quem o colocou na cena.

## Por que o script fica fora do avatar

Na build atual do jogo, há três limitações que impedem um script de avatar de alternar acessórios. Qualquer uma delas já bastaria para impedir a alternância.

Primeiro, a raiz do avatar fica sem contexto de proprietário. Todo membro que faz verificação de acesso lança `WasmAccessDeniedException`. Como `GameObject.SetActive`, `Renderer.enabled` e `transform` passam por essa verificação, o script não consegue alterar nem os filhos do próprio avatar.

Segundo, `WasmUtils.GetOwnerContext()` retorna `None` em todos os clientes. O script não consegue usar esse valor para distinguir quem usa o avatar de quem o vê. Compare `Avatar.GetCurrentAvatar().GetWearer()` com `LocalPlayer.PlayerObject`, pois as duas chamadas dispensam verificação de acesso.

Terceiro, as mensagens de quem usa o avatar nunca chegam às outras cópias. Cada máquina virtual recebe um ID de rede derivado do nome do seu objeto raiz. Nos outros clientes, seu avatar fica sob um objeto de jogador cujo nome é o seu ID de usuário. No seu cliente, ele fica sob `_PLAYERLOCAL`. Por isso, sua cópia recebe um ID diferente do das outras. Os lotes de mensagens que você envia levam esse ID. Os demais clientes descartam esses lotes ou os entregam ao script do próprio avatar do destinatário, se houver um. Quem vê o avatar ainda consegue trocar mensagens com outros jogadores que também o veem, pois essas cópias têm o mesmo ID.

A página [Exemplos no contexto de avatar](index.md#current-state-on-402-preview3-wasm44) lista as chamadas que funcionam em um avatar.

## Sem script, com um Toggle em Advanced Settings

Use essa opção se você só quer mostrar e ocultar objetos. Ela funciona com qualquer quantidade de acessórios, sem precisar de código.

Selecione a raiz do avatar e abra o componente `CVR Avatar`. Expanda **Advanced Settings**, adicione uma entrada e defina o tipo como **Toggle**. Dê um nome a ela, como `Hat`, e deixe **Default Value** desmarcado se o chapéu deve começar oculto. Em **Autogeneration Options**, adicione o chapéu a **GameObject Targets**. Repita para cada acessório e clique em **Create Controller** para o CCK gerar as camadas e os parâmetros do Animator.

No jogo, a opção aparece em Advanced Settings do avatar, no Quick Menu. O jogo sincroniza o parâmetro para que todos vejam o mesmo estado, inclusive quem entrar depois. Se você quiser mostrar apenas um acessório por vez, use uma entrada do tipo **Dropdown** com uma opção por acessório.

## Com script, usando um prop que se encaixa no avatar

Use um script quando você precisar de lógica, como alternar acessórios com um botão, usar um temporizador ou reagir a outros jogadores. O prop tem contexto de proprietário `Self` no cliente de quem o colocou na cena e `Other` nos demais. A chamada a `SetActive` funciona nos filhos do prop em todos os clientes, e todas as cópias compartilham o mesmo ID de rede.

### Configuração da cena (hierarquia do prop)

Crie uma raiz vazia com um componente `CVR Spawnable` e coloque os acessórios (chapéus, óculos ou uma cauda) como filhos. Deixe-os inativos no momento do envio, pois o script ativa o acessório do índice selecionado. Adicione um `CVR Attachment` à raiz, defina **Attachment Type** como Bone e **Bone Type** como Head (ou escolha o osso correspondente aos acessórios). Adicione um collider e um `CVR Pickup Object` para poder pegar o prop e encaixá-lo no osso. Em seguida, adicione o componente `AccessoryToggle` à raiz e preencha `accessories[]`.

Depois de colocar o prop na cena, pegue-o e segure-o junto ao osso para encaixá-lo. A partir daí, ele acompanha o seu avatar em todos os clientes.

### Trechos principais do código

```csharp
void Update()
{
    if (!_isSpawner) return;
    // Detect the press from this frame and the last, see the note below.
    bool down = CVRInput.GetButtonDown(CVRButton.Sprint);
    if (down && !_wasDown) Cycle();
    _wasDown = down;
}

private void HandleMessage(Player sender, Span<byte> message)
{
    if (message.Length < 1 || sender == null) return;
    var r = new BufferReader(message);
    r.Read(out byte tag);
    if (tag == MSG_REQUEST)
    {
        if (_isSpawner) SendIndex(activeIndex, new short[] { sender.GetNetworkId() });
        return;
    }
    if (tag != MSG_SET_INDEX) return;
    Player spawner = GetSpawner();
    if (spawner == null || sender != spawner) return;
    r.Read(out int idx);
    Apply(idx);
}
```

### Por que o script detecta o pressionamento do botão

No módulo atual do CCK, `WasPressedThisFrame` e `WasReleasedThisFrame` retornam verdadeiro sempre que o botão muda de estado, tanto ao pressionar quanto ao soltar. Com isso, um único toque faria o script avançar duas vezes. O script guarda o estado do quadro anterior em `_wasDown` e só age no quadro em que o botão é pressionado. Veja as [limitações de CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086) para mais detalhes.

### Por que só o cliente de quem colocou o prop lê a entrada

Em cada máquina virtual, `CVRInput` contém a entrada do usuário daquele cliente. Se alguém que está vendo o prop aperta o botão de correr, esse é o comando desse jogador. `Update` retorna imediatamente se o contexto de proprietário for diferente de `Self`. Como esse contexto só vale no cliente de quem colocou o prop na cena, só essa pessoa controla os acessórios.

### Por que verificar quem enviou a mensagem

Qualquer cliente pode enviar `MSG_SET_INDEX`. Cada cópia só aceita essa mensagem de `Prop.GetCurrentProp().GetSpawner()`, impedindo que outros jogadores mudem seus acessórios.

### Por que quem chega depois solicita o estado

Quem entra depois carrega o prop após o seu último envio e perde a atualização. Para pedir o estado no momento certo, a cópia de quem entrou envia `MSG_REQUEST` a quem colocou o prop na cena a partir de `Start`. A resposta vai só para esse jogador. Como a solicitação sai da própria máquina virtual de quem chegou, ela só chega ao destinatário quando a máquina que a enviou já pode receber a resposta.

## Dicas e erros comuns

Leia o contexto de proprietário uma vez em `Start` e use esse valor para decidir se deve processar a entrada. Use `Reliable`, pois a perda de uma atualização visual é fácil de perceber e custa pouco reenviá-la. Verifique quem enviou cada `MSG_SET_INDEX` e limite o índice ao intervalo válido antes de usá-lo. O atributo `[WasmSerialized]` em `activeIndex` disponibiliza em tempo de execução o acessório inicial que você escolheu no Inspector. Como `Cycle` tem `[ExternallyVisible]`, um `CVR Interactable` ou um botão da interface do prop também pode chamá-lo. Só a chamada de quem colocou o prop na cena surte efeito.

Mantenha o script no prop na build atual do jogo. Na raiz do avatar, `SetActive` lança uma exceção, a verificação de proprietário sempre falha e os outros clientes descartam as mensagens de quem usa o avatar. A verificação de escopo também impede alternar objetos fora do prop. Envie poucas mensagens. O script só envia a partir de `Cycle` ou em resposta a uma solicitação, sem repetir o envio a cada `Update`. Evite `Debug.Log` em trechos executados com frequência, pois cada log faz uma chamada ao host.

## Validador

Cole o script no [validador](../../validator.mdx) e selecione o contexto **Prop**. O script dispensa chamadas exclusivas de mundos. Se você selecionar o contexto **Avatar**, o validador indica que `GameObject.SetActive` lança uma exceção. Por isso o script fica no prop.

## Como ampliar o exemplo

Para usar trajes com nomes, troque `int activeIndex` por um número de traje que corresponda a um grupo de objetos filhos. Para alternar com um gesto, leia `CVRInput.GripLeft` e `CVRInput.GripRight` e chame `Cycle` quando detectar a combinação que você escolher. Para tocar um som por acessório, reproduza uma vez o som de um `AudioSource` filho em `Apply`.

## Código-fonte completo

```csharp
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class AccessoryToggle : WasmBehaviour
{
    public GameObject[] accessories;

    [WasmSerialized] private int activeIndex = -1;

    private const byte MSG_SET_INDEX = 1;
    private const byte MSG_REQUEST = 2;

    private bool _isSpawner;
    private bool _wasDown;

    void Start()
    {
        // Self on the spawner's client, Other on every viewer.
        _isSpawner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
        Networking.OnReceiveMessage += HandleMessage;
        Apply(activeIndex);
        // A viewer whose copy of the prop just loaded asks the spawner for the current accessory.
        if (!_isSpawner) RequestState();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    void Update()
    {
        if (!_isSpawner) return;
        // WasPressedThisFrame also fires on release in the current module, so detect the press here.
        bool down = CVRInput.GetButtonDown(CVRButton.Sprint);
        if (down && !_wasDown) Cycle();
        _wasDown = down;
    }

    [ExternallyVisible]
    public void Cycle()
    {
        if (!_isSpawner || accessories == null || accessories.Length == 0) return;
        int next = activeIndex + 1;
        if (next >= accessories.Length) next = -1; // -1 means nothing is shown
        Apply(next);
        SendIndex(next, null);
    }

    private void Apply(int idx)
    {
        if (accessories == null) return;
        if (idx < -1 || idx >= accessories.Length) return;
        activeIndex = idx;
        for (int i = 0; i < accessories.Length; i++)
        {
            if (accessories[i] != null) accessories[i].SetActive(i == idx);
        }
    }

    private void SendIndex(int idx, short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_SET_INDEX);
        w.Write(idx);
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
            if (_isSpawner) SendIndex(activeIndex, new short[] { sender.GetNetworkId() });
            return;
        }

        if (tag != MSG_SET_INDEX) return;

        // Accept changes only from the prop's spawner.
        Player spawner = GetSpawner();
        if (spawner == null || sender != spawner) return;

        r.Read(out int idx);
        Apply(idx);
    }

    private static Player GetSpawner()
    {
        Prop current = Prop.GetCurrentProp();
        return current != null ? current.GetSpawner() : null;
    }
}
```

## Veja também

[Exemplos no contexto de avatar](/wasm/examples/avatar/) lista as chamadas disponíveis em scripts de avatar na build atual, e o [Guia de criação de scripts para props](/wasm/prop-scripting/) explica a entrada e a propriedade dos props. O exemplo [Rolador de dados](/wasm/examples/prop/dice-roller/) usa a mesma sincronização por solicitação. Consulte [CVR Input](../../api/cvr-input.md) para as regras de leitura e escrita da entrada e [Permissões](../../permissions.md) para o modelo de acesso.
