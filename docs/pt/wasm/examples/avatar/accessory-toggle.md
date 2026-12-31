---
title: "Avatar: alternância de acessórios"
description: "Duas formas de alternar acessórios do avatar na build atual do jogo: uma opção Toggle em Advanced Settings, sem script, ou um prop com script que se encaixa no avatar, percorre os acessórios e sincroniza a seleção entre os jogadores que executam o script."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "c1fd3da0fdae"
---

Este exemplo permite mostrar e ocultar acessórios do avatar, como chapéus, óculos e uma cauda. Na build atual do jogo, um script no próprio avatar não consegue realizar essa tarefa. Há duas alternativas que funcionam: uma opção Toggle em Advanced Settings do avatar, sem código, e um prop encaixado no avatar, cujo script alterna os acessórios com o botão de correr e sincroniza a seleção entre os jogadores que executam o script.

## Limitações dos scripts no avatar [#why-the-script-is-not-on-the-avatar]

Na build atual do jogo, três limitações impedem que scripts de avatar alternem acessórios, e qualquer uma delas já seria suficiente.

Primeiro, toda chamada que lê ou altera um objeto do Unity falha em scripts de avatar, inclusive nos objetos filhos do próprio avatar. Tanto `GameObject.SetActive` quanto `Renderer.enabled` e `transform` lançam uma exceção cuja mensagem indica o motivo, como `requires Self scope, the target object is ExternalContent.` em uma operação de escrita ou `requires Any owner context, this script runs as None.` em uma leitura.

Segundo, `WasmUtils.GetOwnerContext()` retorna `None` em todos os clientes e, por isso, não distingue quem usa o avatar de quem o vê. A comparação entre `Avatar.GetCurrentAvatar().GetWearer()` e `LocalPlayer.PlayerObject` funciona.

Terceiro, nenhuma mensagem de rede chega da cópia do avatar de quem o usa às cópias dos demais jogadores, nem no sentido inverso. As cópias de dois jogadores que veem o avatar conseguem se comunicar, mas quem usa o avatar, a pessoa que deveria controlar a seleção, não consegue.

A página [Exemplos no contexto de avatar](index.md#what-runs-on-an-avatar-today) lista as chamadas que ainda funcionam em scripts de avatar.

## Alternância sem script em Advanced Settings [#without-a-script-advanced-settings-toggle]

Para apenas mostrar e ocultar objetos, use essa opção. Ela funciona com qualquer quantidade de acessórios, dispensa código e também está disponível na branch padrão do jogo.

1. Selecione a raiz do avatar e abra o componente `CVR Avatar`.
2. Expanda Advanced Settings e adicione uma entrada. Defina o tipo como Toggle, dê um nome à entrada, como `Hat`, e deixe Default Value desmarcado se o chapéu precisar começar oculto.
3. Em Autogeneration Options, adicione o chapéu a GameObject Targets.
4. Repita o procedimento para cada acessório e pressione Create Controller para que o CCK gere as camadas e os parâmetros do Animator.

No jogo, a opção aparece em Advanced Settings do avatar, no Quick Menu. O jogo sincroniza o parâmetro, de modo que todos veem o mesmo estado, inclusive quem entra depois. Para exibir apenas um acessório por vez, use uma entrada do tipo Dropdown com uma opção para cada acessório.

## Alternância por script em um prop encaixável no avatar [#with-a-script-a-wearable-accessory-prop]

Use um script quando a alternância precisar de lógica, como a seleção por botão, um temporizador ou uma reação a outros jogadores. O prop oferece os recursos que faltam ao avatar nesse caso. `WasmUtils.GetOwnerContext()` retorna `Self` no cliente de quem colocou o prop na cena e `Other` nos demais. `SetActive` funciona nos objetos filhos do próprio prop em todos os clientes, e cada cópia do mesmo prop colocado na cena recebe as mensagens que as outras enviam.

Apenas os jogadores cujo filtro de conteúdo Scripts permite executar o script do prop veem a seleção. Com o filtro padrão, são quem colocou o prop na cena e os amigos desse jogador. Os demais não têm uma cópia do script e veem o prop tal como foi criado, com todos os acessórios inativos. Para que jogadores fora da lista de amigos também vejam o acessório, use a opção Toggle em Advanced Settings descrita acima.

### Configuração da cena (prop) [#scene-setup-prop]

1. Crie um GameObject vazio como raiz do prop e adicione um componente `CVR Spawnable`.
2. Coloque os acessórios como filhos da raiz e deixe-os inativos. O script ativa o acessório selecionado.
3. Adicione um `CVR Attachment` à raiz. Defina Attachment Type como Bone, Bone Type como Head (ou o osso correspondente aos acessórios) e um valor pequeno em Max Attachment Distance, para que o encaixe só ocorra ao segurar o prop junto a esse osso.
4. Adicione um collider e um `CVR Pickup Object` à raiz para permitir que o jogador pegue o prop.
5. Adicione um `CVR Interactable` com uma ação para o gatilho `OnPickupDrop`, cuja operação Method Call chame `CVRAttachment.Attach`, e outra para `OnPickupGrab`, que chame `CVRAttachment.DeAttach`. A página [CVR Attachment](/cck/components/cvr-attachment) explica os campos.
6. Adicione o componente `AccessoryToggle` à raiz e arraste os acessórios para `Accessories`. `Active Index` determina qual acessório aparece ao colocar o prop na cena. O valor `-1` não exibe nenhum.

Depois de colocar o prop na cena, pegue-o, segure-o junto à cabeça e solte-o. A partir desse momento, o prop acompanha o avatar em todos os clientes.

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

### Detecção manual do pressionamento [#why-the-press-is-detected-by-hand]

`CVRInput.GetButtonDown` retorna verdadeiro enquanto o botão permanece pressionado, ao contrário de `Input.GetButtonDown` do Unity, que retorna verdadeiro apenas no quadro em que o botão é pressionado. No módulo atual do CCK, tanto `CVRInput.WasPressedThisFrame` quanto `WasReleasedThisFrame` retornam verdadeiro sempre que o botão muda de estado, ao pressioná-lo e novamente ao soltá-lo. Um único toque faria a seleção avançar duas vezes. O script guarda o estado do quadro anterior em `_wasDown` e só age no quadro em que o botão é pressionado. A expressão `CVRInput.GetButtonDown(CVRButton.Sprint) && !CVRInput.WasButtonDown(CVRButton.Sprint)` produz o mesmo resultado sem precisar de um campo. Consulte as [limitações da API de entrada do CVR](/wasm/api/cvr-input/#caveats-in-module-0086) para mais detalhes.

### Leitura da entrada por quem colocou o prop na cena [#why-only-the-spawner-reads-input]

`CVRInput` sempre contém os comandos do jogador do cliente em que é executado. No cliente de quem vê o prop, o acionamento do botão de correr corresponde ao comando desse jogador. `Update` retorna logo no início se o script não estiver no cliente de quem colocou o prop na cena, de modo que somente esse último jogador controla os acessórios.

### Verificação do remetente [#why-verify-the-sender]

Qualquer cliente pode enviar `MSG_SET_INDEX`. Cada cópia só aceita a mensagem de `Prop.GetCurrentProp().GetSpawner()`, o que impede outros jogadores de alterar os acessórios.

### Solicitação do estado por quem vê o prop [#why-viewers-ask-for-the-state]

Quem entra depois carrega o prop após o último envio a todos e perde essa atualização. Em vez de estimar quando a nova cópia estará pronta, ela própria envia `MSG_REQUEST` em `Start` a quem colocou o prop na cena, que responde apenas a esse jogador. Como a solicitação parte da cópia do jogador que entrou, só chega ao destinatário quando essa cópia já está em execução e pode receber a resposta.

## Teste [#test-it]

Build & Test não coloca props na cena na build atual do jogo (o ChilloutVR exibe "Loading local test prop" e nada aparece), portanto envie o prop. Basta colocá-lo na cena e encaixá-lo no avatar no cliente local para verificar se o botão de correr alterna os acessórios. Para testar a sincronização, entre em uma instância com um segundo cliente (outro jogador ou uma segunda conta) e coloque e encaixe o prop no primeiro cliente. O segundo jogador precisa ser amigo de quem colocou o prop na cena ou definir o filtro Scripts para props como Show para que o cliente execute o script.

1. Pressione o botão de correr no cliente de quem colocou o prop na cena. O acessório muda nos dois clientes.
2. Pressione o botão de correr no segundo cliente. Nada muda, pois só os comandos de quem colocou o prop na cena são considerados.
3. Faça o segundo cliente sair e entrar novamente na instância. A cópia solicita o acessório atual e o exibe.

Se nada acontecer, abra o log do jogo (consulte [Logs do jogo](/logs/)) e procure exceções do script.

## Dicas e erros comuns [#tips-and-common-mistakes]

Leia o contexto de proprietário uma vez em `Start` e condicione a leitura da entrada ao resultado. Use envios `Reliable`, pois a perda de uma atualização visual é fácil de perceber e o custo do reenvio é baixo. Verifique o remetente em cada `MSG_SET_INDEX` e limite o índice ao intervalo válido antes de usá-lo. O atributo `[WasmSerialized]` em `activeIndex` leva para o jogo o acessório inicial selecionado no Inspector. Como `Cycle` tem o atributo `[ExternallyVisible]`, um `CVR Interactable` ou um botão da interface do prop também pode chamar o método, embora só a chamada de quem colocou o prop na cena tenha efeito.

Mantenha o script no prop na build atual do jogo. Na raiz do avatar, `SetActive` lança uma exceção, a verificação de proprietário sempre falha e as mensagens de quem usa o avatar nunca chegam aos demais. A alternância de objetos fora do prop também falha, porque um script de prop só pode alterar objetos dentro do próprio prop. Envie mensagens com pouca frequência (o script só envia a partir de `Cycle` e em resposta a uma solicitação, nunca a cada `Update`) e mantenha `Debug.Log` fora do código executado a cada quadro.

## Validador [#validator]

Cole o script no [validador](../../validator.mdx) e selecione o contexto Prop. Nenhuma chamada do script é exclusiva de mundos. Ao selecionar o contexto Avatar, o validador indica que `GameObject.SetActive` lança uma exceção, motivo pelo qual o script fica no prop.

## Extensões do exemplo [#extending-it]

Para oferecer trajes com nomes, substitua `int activeIndex` por um número de traje associado a grupos de objetos filhos. Para alternar por gesto, leia `CVRInput.GripLeft` e `CVRInput.GripRight` e chame `Cycle` ao detectar uma combinação escolhida. Para associar um som a cada acessório, reproduza uma vez o som de um `AudioSource` filho em `Apply`.

## Código-fonte completo [#full-source]

O script é destinado a props. Também está disponível para download em [/assets/examples/avatar/AccessoryToggle.cs](/assets/examples/avatar/AccessoryToggle.cs).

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

A página [Exemplos no contexto de avatar](/wasm/examples/avatar/) lista as chamadas disponíveis atualmente em scripts de avatar, e o [Guia de criação de scripts para props](/wasm/prop-scripting/) explica a leitura da entrada e a propriedade dos props. O [Rolador de dados](/wasm/examples/prop/dice-roller/) usa a mesma sincronização por solicitação. Consulte [Entrada do CVR](../../api/cvr-input.md) para as regras de leitura e escrita da entrada e [Permissões](../../permissions.md) para o modelo de acesso.
