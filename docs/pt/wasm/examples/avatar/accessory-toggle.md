---
title: "Alternância de acessórios do avatar"
description: "Duas formas de alternar acessórios na build atual do jogo: uma opção Toggle em Advanced Settings, sem script, e um prop que se encaixa no avatar e usa um script para percorrer os acessórios em sequência e sincronizar a escolha entre os clientes."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "50a9e356ae9d"
---

Como um script no próprio avatar não consegue mostrar nem ocultar objetos na build atual do jogo, este exemplo apresenta duas formas de alternar acessórios. Sem código, uma opção Toggle na seção Advanced Settings do componente `CVR Avatar` controla a visibilidade do acessório, e o jogo sincroniza o estado. Na versão com script, os acessórios ficam em um prop que se encaixa no avatar. Quem colocou o prop na cena alterna entre os acessórios com o botão de correr, e o script envia a escolha por `Reliable`. Se outro cliente carregar uma cópia do prop mais tarde, ela solicitará o estado atual a quem colocou o prop na cena.

## Limitações dos scripts no avatar [#why-the-script-is-not-on-the-avatar]

Na build atual do jogo, três limitações impedem a alternância de acessórios por um script no avatar, e cada uma delas já seria suficiente para impedir o funcionamento.

A primeira é que a raiz do avatar fica sem contexto de proprietário, por isso qualquer membro que verifique o acesso lança `WasmAccessDeniedException`. Como essa verificação se aplica a `GameObject.SetActive`, `Renderer.enabled` e `transform`, o script não consegue alterar nem os objetos filhos do próprio avatar.

A segunda é que `WasmUtils.GetOwnerContext()` devolve `None` em todos os clientes, de modo que o script não consegue distinguir quem usa o avatar de quem o vê por esse valor. Para fazer essa distinção, compare `Avatar.GetCurrentAvatar().GetWearer()` com `LocalPlayer.PlayerObject`, pois nenhuma das duas chamadas verifica o acesso.

A terceira é que as mensagens de quem usa o avatar nunca chegam às outras cópias. Cada máquina virtual recebe um ID de rede derivado do nome do objeto raiz. Nos demais clientes, o avatar fica sob um objeto de jogador que tem o ID de usuário como nome. No cliente de quem usa o avatar, esse objeto se chama `_PLAYERLOCAL`, por isso a cópia local recebe um ID diferente. Os lotes de mensagens enviados por quem usa o avatar levam esse ID, e os demais clientes os descartam ou os entregam ao script no avatar do próprio destinatário, se houver um. Quem vê o avatar ainda pode trocar mensagens com os outros jogadores que o veem, pois as cópias nesses clientes têm o mesmo ID.

A lista completa de chamadas que funcionam em avatares está em [Exemplos no contexto de avatar](index.md#current-state-on-402-preview3-wasm44).

## Alternância sem script com Toggle em Advanced Settings [#without-a-script-advanced-settings-toggle]

Quando basta mostrar ou ocultar objetos, use essa opção. Ela funciona para qualquer quantidade de acessórios e dispensa código.

Selecione a raiz do avatar, abra o componente `CVR Avatar` e expanda **Advanced Settings**. Adicione uma entrada do tipo **Toggle** e dê a ela um nome, como `Hat`. Deixe **Default Value** desmarcado se o chapéu precisar começar oculto. Em **Autogeneration Options**, adicione o chapéu a **GameObject Targets**. Repita o procedimento para cada acessório e clique em **Create Controller** para que o CCK gere as camadas e os parâmetros do Animator.

No jogo, a opção aparece na seção Advanced Settings do avatar, no Quick Menu. Como o jogo sincroniza o parâmetro, todos veem o mesmo estado, inclusive quem entrar depois. Para exibir um único acessório por vez, use uma entrada do tipo **Dropdown**, com uma opção para cada acessório.

## Alternância por script em um prop que se encaixa no avatar [#with-a-script-a-wearable-accessory-prop]

Use um script quando a alternância depender de um botão, de um temporizador ou da interação com outros jogadores, por exemplo. No prop, o contexto de proprietário é `Self` no cliente de quem o colocou na cena e `Other` nos demais. Além disso, `SetActive` funciona nos objetos filhos do próprio prop em todos os clientes, e todas as cópias compartilham o mesmo ID de rede.

### Configuração da cena (hierarquia do prop) [#scene-setup-prop-hierarchy]

Crie um GameObject raiz vazio com um componente `CVR Spawnable` e coloque os acessórios (chapéus, óculos ou uma cauda) como filhos. Deixe-os inativos no momento do envio, pois o script ativa o acessório que corresponde ao índice selecionado. Adicione um `CVR Attachment` à raiz, defina **Attachment Type** como Bone e **Bone Type** como Head (ou selecione o osso correspondente aos acessórios). Adicione também um collider e um `CVR Pickup Object` para que seja possível pegar o prop e soltá-lo sobre o osso. Em seguida, adicione o componente `AccessoryToggle` à raiz e preencha `accessories[]`.

Depois de colocar o prop na cena, pegue-o e segure-o junto ao osso até que se encaixe. A partir daí, o prop acompanha o avatar em todos os clientes.

### Trechos de código em destaque [#code-highlights]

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

### Detecção manual do pressionamento do botão [#why-the-press-is-detected-by-hand]

No módulo atual do CCK, `WasPressedThisFrame` e `WasReleasedThisFrame` retornam verdadeiro a cada mudança de estado do botão, tanto ao pressioná-lo quanto ao soltá-lo. Assim, um único toque no botão faria a seleção avançar duas vezes. O script guarda o estado do quadro anterior em `_wasDown` e só avança no quadro em que o botão é pressionado. Consulte as [limitações da API de entrada do CVR](/wasm/api/cvr-input/#caveats-in-module-0086) para mais detalhes.

### Leitura da entrada no cliente de quem colocou o prop na cena [#why-only-the-spawner-reads-input]

Em cada máquina virtual, `CVRInput` contém os comandos do jogador daquele cliente. Assim, se outro jogador estiver vendo o prop e pressionar o botão de correr, a cópia no cliente desse jogador receberá o comando dele. Como `Update` retorna logo no início quando o contexto de proprietário é diferente de `Self`, os acessórios só respondem aos comandos de quem colocou o prop na cena, cujo cliente é o único com esse contexto.

### Verificação do remetente [#why-verify-the-sender]

Embora qualquer cliente possa enviar `MSG_SET_INDEX`, cada cópia só aceita a mensagem se ela vier de `Prop.GetCurrentProp().GetSpawner()`, o que impede que outros jogadores alterem os acessórios.

### Solicitação do estado por quem entra depois [#why-viewers-ask-for-the-state]

Quem entra depois carrega o prop quando a última atualização já foi enviada a todos e, por isso, não a recebe. A própria cópia envia `MSG_REQUEST` em `Start` a quem colocou o prop na cena, que responde apenas ao jogador que fez o pedido. Assim, não é preciso estimar quando a nova cópia estará pronta. Como a solicitação sai da máquina virtual desse jogador, ela só chega ao destinatário depois que a máquina de origem já pode receber a resposta.

## Dicas e erros comuns [#tips-and-common-mistakes]

Leia o contexto de proprietário uma única vez em `Start` e processe a entrada apenas se o contexto permitir. Use `Reliable` nos envios, pois é fácil perceber a perda de uma atualização visual e o custo de reenviá-la é baixo. Verifique o remetente de cada `MSG_SET_INDEX` e ajuste o índice ao intervalo válido antes de usá-lo. O atributo `[WasmSerialized]` em `activeIndex` faz com que o acessório inicial selecionado no Inspector seja usado em tempo de execução. Como `Cycle` tem o atributo `[ExternallyVisible]`, um `CVR Interactable` ou um botão da interface do prop também pode chamar esse método, embora só a chamada de quem colocou o prop na cena tenha efeito.

Mantenha o script no prop na build atual do jogo, pois, na raiz do avatar, `SetActive` lança uma exceção, a verificação de proprietário sempre falha e os demais clientes descartam as mensagens de quem usa o avatar. A verificação de escopo também impede alternar objetos fora do prop. Envie mensagens com baixa frequência. O script só envia a partir de `Cycle` ou em resposta a solicitações, sem repetir o envio a cada `Update`. Evite `Debug.Log` nos trechos executados com frequência, pois cada registro no log exige uma chamada ao host.

## Validador [#validator]

Cole o script no [validador](../../validator.mdx) e selecione o contexto **Prop**, pois o script não usa nenhuma chamada exclusiva de mundos. No contexto **Avatar**, o validador indica que `GameObject.SetActive` lança uma exceção. É por isso que o script fica no prop.

## Extensões do exemplo [#extending-it]

Para oferecer trajes com nomes, substitua `int activeIndex` por um número de traje associado a um grupo de objetos filhos. Para alternar com um gesto, leia `CVRInput.GripLeft` e `CVRInput.GripRight` e chame `Cycle` ao detectar a combinação escolhida. Para associar um som a cada acessório, reproduza uma vez, em `Apply`, o clipe de um `AudioSource` filho.

## Código-fonte completo [#full-source]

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

## Tópicos relacionados [#related]

A página [Exemplos no contexto de avatar](/wasm/examples/avatar/) lista as chamadas disponíveis hoje nos scripts de avatar, e o [Guia de criação de scripts para props](/wasm/prop-scripting/) aborda a leitura da entrada e a propriedade dos props. O exemplo [Rolador de dados](/wasm/examples/prop/dice-roller/) usa a mesma sincronização por solicitação. As regras de leitura e escrita da entrada estão em [Entrada do CVR](../../api/cvr-input.md), e o modelo de acesso está em [Permissões](../../permissions.md).
