---
title: Adaptação de scripts de UdonSharp para CVR WASM
description: "Referência para criadores do VRChat sobre como adaptar classes base, eventos, comunicação pela rede, propriedade e entrada de UdonSharp para CVR WASM."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "14198d6f7af2"
---

Grande parte do conhecimento de UdonSharp adquirido no VRChat se aplica à criação de scripts WASM no ChilloutVR. O UdonSharp compila um subconjunto restrito de C# para o bytecode Udon do VRChat, enquanto o CVR WASM compila praticamente todo o C# para WebAssembly e o jogo executa o código em uma sandbox com limite de tempo por chamada. Nas duas plataformas, o script deriva de uma classe base de comportamento e dispõe de uma API semelhante a `Player`, eventos de jogador, prop e mundo e troca de mensagens pela rede.

Há duas diferenças importantes. O Udon sincroniza campos automaticamente, enquanto no WASM é preciso enviar mensagens explicitamente para compartilhar qualquer estado. O WASM também oferece recursos que o Udon não admite, como genéricos, LINQ, herança, try/catch e serialização binária. As tabelas a seguir mostram as correspondências para adaptar os scripts por partes.

A comparação tem como referência o UdonSharp (https://github.com/vrchat-community/UdonSharp) e, no CVR, as classes de `CVR` e `WasmScripting` usadas na compilação dos scripts e distribuídas com o módulo WASM do CCK.

## Visão geral da arquitetura [#high-level-architecture]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Classe base | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (precisa ser `partial`) |
| Ambiente de execução | Máquina virtual própria do Udon, baseada em pilha | WebAssembly em uma sandbox, com limite de tempo por chamada (veja [Limites](limits.md#compute-budget)) |
| Recursos da linguagem | Subconjunto de C#. Sem genéricos, LINQ ou try/catch, e com poucas exceções para delegates | C# quase completo, com compilação antecipada (genéricos, LINQ, try/catch e código assíncrono em uma única thread) |
| Resultado da compilação | Assembly Udon armazenado em um `UdonSharpProgramAsset` (`.asset`) | `Assets/WasmModule.wasm` |
| Quantidade de scripts por objeto | Um `UdonSharpBehaviour` por componente | Um módulo de scripts por conteúdo (mundo, prop ou avatar), compartilhado entre todos os comportamentos, com um único limite de tempo e um único canal de rede |
| Reflexão | Emulada por implementações vazias geradas pelo compilador | Desativada por padrão. Ative `enableReflection` no `CCKWasmProjectDescriptor`, o que aumenta o tamanho do módulo |
| Threads | Uma única thread | Uma única thread, sem threads de trabalho |

As páginas [Arquitetura](architecture.md), [Ciclo de vida em tempo de execução](runtime-lifecycle.md) e [Criação de um script WASM](authoring.md) detalham esses aspectos no CVR.

## Correspondência entre classes base [#base-class-mapping]

```csharp
// UdonSharp (VRChat)
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

public class Foo : UdonSharpBehaviour
{
    public void Start() { }
    public void Update() { }
}
```

```csharp
// CVR WASM (equivalent shape)
using UnityEngine;
using WasmScripting;

public partial class Foo : WasmBehaviour
{
    public void Start() { }
    public void Update() { }
}
```

Um detalhe fácil de esquecer é o modificador `partial`. Ele é obrigatório nas subclasses de `WasmBehaviour` porque o CCK gera a outra parte da classe, responsável por restaurar os valores do Inspector e encaminhar os eventos (veja [Criação de um script WASM](authoring.md#create-a-behaviour)).

## Conceitos [#concepts]

| Conceito | UdonSharp | CVR WASM |
| --- | --- | --- |
| Jogador local | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| Jogadores remotos | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| Nome de exibição do jogador | `player.displayName` | `player.GetUsername()` |
| ID persistente do usuário | `player.userId` (obsoleto na API pública e instável entre sessões) | `player.GetUserId()`, requer a permissão de mundo `AccessUserIdentity` |
| ID de rede | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| Objetos destruídos | `VRC.SDKBase.Utilities.IsValid(...)` | `obj == null` ou `obj.IsDestroyed()`. Um script de mundo pode alterar qualquer objeto na cena do próprio mundo. |
| É o proprietário? | `Networking.IsOwner(gameObject)` ou `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | Não há propriedade por GameObject. Em um mundo, cada cliente escolhe de forma independente a mesma autoridade, o jogador com o menor ID de rede (veja [Como escolher a autoridade](networking.md#authority-patterns)). Na build atual do jogo, `Networking.GetInstanceOwner()` não retorna um jogador real. Em um prop, `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` (quem colocou o prop na cena) |
| Transferir a propriedade | `Networking.SetOwner(player, gameObject)` | Não há um equivalente direto na API. Com a autoridade definida pelo menor ID de rede, a transferência ocorre automaticamente em `OnPlayerLeft` quando o jogador com autoridade sai. |
| Log | `Debug.Log(...)` | `Debug.Log(...)`, gravado no `Player.log` do jogo (veja [Erros de compilação e depuração](errors-and-debugging.md#where-the-log-is)) |

A seção [Player na referência da API do CVR](api/cvr-bindings.md#player) reúne a API de jogador completa, e a página [Permissões](permissions.md) explica as regras de propriedade e escopo.

## Callbacks de eventos [#event-callbacks]

| Evento do UdonSharp | Equivalente no CVR WASM | Observações |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | Mesmos nomes | O WASM também expõe `PostUpdate`, `PostLateUpdate` e `PostFixedUpdate` para executar código depois dos sistemas do Unity e do CVR (veja [Ordem de execução](events.md#execution-order)) |
| `OnEnable`, `OnDisable`, `OnDestroy` | Mesmos nomes | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | O tipo do parâmetro muda |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | Observe o sufixo `-ed` |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | No CVR, o único argumento é o jogador, de modo que o evento não identifica em qual collider ele entrou. O evento `OnTriggerEnter(Collider)` do Unity nunca é disparado para colliders de jogadores. Coloque cada zona de gatilho em um GameObject com um script próprio (veja [Eventos de jogador](events.md#player-events)). |
| `OnTriggerEnter(Collider)` | Mesmo nome | Evento de física do Unity com comportamento idêntico |
| `OnCollisionEnter(Collision)` | Mesmo nome | |
| `OnPickup`, `OnDrop` (VRCPickup) | Sem equivalente direto | No CVR, a interação é configurada por meio de `CVRPointer` / `CVRInteractable` e chamadas persistentes do UnityEvent |
| `OnPreSerialization`, `OnDeserialization` | Sem equivalente | O Udon sincroniza automaticamente. No CVR, use `Networking.SendMessage` / `OnReceiveMessage` explicitamente |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | `OnInstanceOwnerChange(CVR.Player)` existe, mas `Networking.GetInstanceOwner()` não retorna um jogador real na build atual do jogo. Defina a autoridade pelo menor ID de rede e transfira-a em `OnPlayerLeft` |
| `OnInputJump(bool, UdonInputEventArgs)` | `CVRInput`: leia `CVRInput.GetButtonDown(CVRButton.Jump)` em `Update` ou inscreva-se em `OnInputReady` |
| `OnAvatarEyeHeightChanged` | Sem equivalente direto | Leia `LocalPlayer.PlayerObject.GetCurrentHeight()` e compare com a altura anterior |
| `OnStationEntered(VRCPlayerApi)` | Sem equivalente direto | O CVR usa componentes de cadeira e assento e não oferece uma API integrada de estações |
| `VRCPlayerApi.IsUserInVR()` | Sem equivalente direto. `LocalPlayer.GetPlaySpaceOffset()` serve como aproximação: o jogo sempre retorna um deslocamento zero no modo desktop e um valor diferente de zero quando o jogador em VR se desloca na área de jogo. Um jogador em VR parado exatamente no centro do rastreamento também retorna zero. |

A página [Eventos](events.md) reúne o catálogo completo de eventos do CVR.

## Rede [#networking]

A comunicação pela rede é o aspecto em que as duas plataformas mais se diferenciam.

### Estado em rede no Udon [#networked-state-udons-approach]

```csharp
// UdonSharp
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class Counter : UdonSharpBehaviour
{
    [UdonSynced(UdonSyncMode.None)] public int count;

    public override void OnDeserialization() { UpdateUi(); }

    public void Increment()
    {
        if (!Networking.IsOwner(gameObject))
            Networking.SetOwner(Networking.LocalPlayer, gameObject);
        count++;
        RequestSerialization();
    }
}
```

O Udon gerencia o formato binário, o momento da serialização e a sincronização de quem entra depois. No CVR, cabe ao script implementar essas funções.

### Estado em rede no CVR [#networked-state-cvrs-approach]

```csharp
// CVR WASM: explicit messaging
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Counter : WasmBehaviour
{
    private int count;
    private const byte MSG_COUNT = 1;

    void Start()   { Networking.OnReceiveMessage += OnNet; }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void OnClicked()
    {
        if (!IsAuthority()) return;              // only the authority writes
        count++;
        Broadcast();
    }

    // The authority sends the count to newcomers, and the next one takes over
    // when it leaves (the leaving player can still be listed here).
    public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
    public void OnPlayerLeft(Player player)   { if (IsAuthority(player)) Broadcast(); }

    // GetInstanceOwner() returns no real player in the current game build,
    // so every client picks the player with the lowest network id.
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
        Networking.SendMessage(w, null, SendType.Reliable);
    }

    private void OnNet(Player sender, Span<byte> msg)
    {
        var r = new BufferReader(msg);
        r.Read(out byte tag);
        if (tag != MSG_COUNT) return;
        Player authority = GetAuthority();
        if (authority == null || sender != authority) return;
        r.Read(out count);
    }
}
```

Defina o protocolo, escolha o SendType e verifique se o remetente tem autoridade. A equipe do CVR considera essa abordagem vantajosa porque o consumo de banda é previsível e só há tráfego gerado explicitamente, embora seja necessário escrever mais código repetitivo. O [exemplo do contador em rede](examples/06-networked-counter.md) apresenta uma versão completa, [BufferReader e BufferWriter](api/buffer-reader-writer.md) explica como empacotar os dados, e [Rede](networking.md) detalha as cotas e as regras de descarte.

### Modelo de propriedade [#ownership-model]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Granularidade | Por `GameObject` | Sem mecanismo integrado. O script escolhe uma autoridade para toda a instância |
| Assumir a propriedade | `Networking.SetOwner(player, gameObject)` | Não é possível. A autoridade cabe ao jogador com o menor ID de rede |
| Liberar a propriedade | Implícita ao desconectar | Implícita ao desconectar. O jogador com o próximo menor ID de rede assume em `OnPlayerLeft` |
| Consulta | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | Funções auxiliares próprias, `GetAuthority()` / `IsAuthority()`, baseadas em `Player.GetAllPlayers()` |
| Evento de transferência | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`, passando o jogador que sai como aquele a ignorar |

O CVR tem um proprietário da instância, mas a API de scripts não permite consultá-lo na build atual do jogo. `Networking.GetInstanceOwner()` é uma implementação provisória que não retorna um jogador real, e `OnInstanceOwnerChange` só é disparado quando há uma mudança. Por isso, nenhum dos dois serve para definir a autoridade. A seção [Como escolher a autoridade](networking.md#authority-patterns) explica a função auxiliar baseada no menor ID de rede que os substitui. Os IDs de rede são iguais em todos os clientes, mas a ordem de `Player.GetAllPlayers()` varia. Nunca atribua funções com base na posição na lista.

Para verificar se o jogador local colocou um prop na cena, use `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. No cliente atual, o contexto de proprietário dos scripts de avatar é `None` (veja [Permissões](permissions.md)).

### Eventos personalizados entre clientes [#custom-events-across-clients]

```csharp
// UdonSharp
SendCustomNetworkEvent(NetworkEventTarget.All, "MyEvent");
SendCustomNetworkEvent(NetworkEventTarget.Owner, "MyOwnerOnlyEvent");
```

```csharp
// CVR WASM: wrap the event name yourself
using var w = new BufferWriter(32);
w.Write((byte)MSG_CUSTOM_EVENT);
w.Write("MyEvent");
Networking.SendMessage(w,
    playerIds: null,                                 // null = broadcast to all others
    sendType: SendType.Reliable);
```

Para enviar apenas à autoridade, obtenha o jogador pela função auxiliar `GetAuthority()` e passe `new short[] { owner.GetNetworkId() }` como `playerIds`.

## Entrada [#input]

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (funciona em U#, embora o VRC imponha restrições) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)`, comparado com `WasButtonDown` para detectar o acionamento (`WasPressedThisFrame` também é disparado ao soltar o botão no módulo atual do CCK) |
| Eventos de entrada do VRC (`OnInputJump`, `OnInputMoveHorizontal`, ...) | Leia `CVRInput.Movement`, `CVRInput.Look`, `CVRInput.InteractRight` etc. em `Update` |
| Entrada definida por `UdonInputEventArgs.floatValue` | Escreva com `CVRInput.SetMovement(...)`. Só tem efeito em scripts de mundo |

A página [CVR Input](api/cvr-input.md) explica quando os valores de entrada são atualizados e quais scripts podem alterá-los.

## Armazenamento [#storage]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Salvamento persistente do mundo | Sem recurso integrado. É possível usar URL/VRCString de forma alternativa com serviços externos | `WasmScripting.FileStorage`: apenas em scripts de mundo, após a autorização do jogador e dentro da cota que ele escolher |
| Persistência por jogador | Sem recurso integrado | Integrada ao mecanismo acima. Os arquivos ficam no computador de cada jogador, de modo que todo salvamento já é individual |
| Estado durante a sessão | Campos `[UdonSynced]` | Campos comuns, mantidos separadamente por cada cliente, com `Networking.SendMessage` para compartilhá-los |

O armazenamento do CVR é uma vantagem para a persistência de dados dentro de um mundo. Veja [Armazenamento de arquivos](file-storage.md) e os exemplos de [Idle](examples/world/idle.md) e [RPG](examples/world/rpg.md).

## HTTP e entrada/saída externa [#http--external-io]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Requisições web | `VRCImageDownloader` / `VRCStringDownloader`, com limitações e restrições de domínio | A build atual do jogo não oferece uma API HTTP para scripts. As permissões de mundo `HttpApiAllowed` e `HttpAllowedDomains` existem, mas os valores são apenas salvos. Veja [Permissões de mundo](world-permissions.md). |
| Carregamento de texturas por URL | `VRCImageDownloader.DownloadImage` | Ainda não é possível. Inclua as texturas no mundo |
| Sockets brutos | Não é possível | Não é possível |

## Recursos da linguagem [#language-features]

| Recurso | UdonSharp | CVR WASM |
| --- | --- | --- |
| Genéricos (`List<T>`, `Dictionary<K,V>`) | Suporte parcial, apenas aos tipos integrados, sem genéricos personalizados | Suporte completo (via NativeAOT) |
| LINQ | Sem suporte | Suporte completo |
| `try` / `catch` / `finally` | Limitado ou desativado | Suporte completo. Capture `Exception` e leia `e.GetBaseException()`, pois os erros do jogo e as builds Debug alteram o tipo da exceção (veja [Exceções no script](errors-and-debugging.md#exceptions-in-your-script)) |
| `async` / `await` | Sem suporte | Compila, mas toda a execução ocorre em uma única thread, sem trabalho em paralelo |
| Classes personalizadas (sem comportamento) | Por meio de `[System.Serializable]`, com regras específicas | Marque a classe ou estrutura com `[System.Serializable]` e `partial`. Todos os campos precisam ser serializáveis, caso contrário o tipo inteiro é ignorado (veja [Serialização](serialization.md#your-own-classes-and-structs)). Uma classe com `[WasmSerialized]` também compila, mas o Unity não exibe nem salva o campo. |
| Interfaces | Sem suporte | Com suporte |
| Herança | Apenas subclasses diretas de `UdonSharpBehaviour`, sem tipos abstratos intermediários | Cadeia de herança arbitrária, inclusive com tipos abstratos intermediários |
| `struct` | Suporte parcial | Suporte completo, inclusive estruturas readonly e record structs |
| Delegates / `Action` / `Func` | Sem suporte | Com suporte |
| Unsafe / ponteiros | Sem suporte | Permitidos. Os ponteiros apontam para a memória do próprio script |
| Reflexão | Emulada apenas para `GetProgramVariable` / `SendCustomEvent` | Desativada por padrão. O campo `enableReflection` do `CCKWasmProjectDescriptor` permite ativá-la |
| `Span<T>` / `ReadOnlySpan<T>` | Sem suporte | Suporte completo. As mensagens de rede e o conteúdo dos arquivos chegam como spans |

Em geral, quando uma limitação do UdonSharp impede determinada implementação, a versão em C# convencional tende a funcionar no WASM. O inverso é menos frequente.

## Atributos [#attributes]

| Atributo do UdonSharp | Equivalente no CVR WASM |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | Sem equivalente. Envie mensagens explicitamente pela rede |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | Não se aplica |
| `[FieldChangeCallback("PropertyName")]` | Encapsule o campo em uma propriedade e implemente os efeitos colaterais no acessor de escrita |
| `[RecursiveMethod]` | Dispensável. O WASM aceita recursão comum |
| `[SerializeField]` | Funciona como no Unity. O campo privado aparece no Inspector e o valor chega ao script |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | São aceitos, mas ficam fora do módulo WASM se `UNITY_EDITOR_ATTRIBUTES` não estiver entre os símbolos do pré-processador do projeto. Veja [Atributos disponíveis](api/available-attributes.md). |
| `[ExternallyVisible]` | Obrigatório em qualquer método que o jogo chame pelo nome, como os listeners persistentes do UnityEvent (Button.onClick e afins) e as ações Method Call de `CVRInteractable`. O método precisa ser público, sem argumentos ou com um argumento do tipo `int`, `float`, `string`, `bool` ou `Object`. Sem o atributo, a chamada fica sem efeito e não gera erro. Eventos de animação não podem chamar um script diretamente, pois o jogo remove todos os eventos de animação, exceto os de uma lista restrita de funções integradas. Dê ao evento o nome `CustomTrigger` e coloque um `CVRInteractable` no objeto do Animator, com uma ação On Custom Trigger que execute um Method Call. O jogo encontra os eventos do ciclo de vida (`Start`, `Update`, ...) e os eventos do jogo (`OnPlayerJoined`, `OnPlayerLeft`, ...) pelo nome, e eles dispensam o atributo. Veja [Chamadas de scripts por eventos do Unity](unity-events-rewiring.md#externallyvisible-is-required). |

## Padrões comuns de adaptação [#common-porting-patterns]

### Contador com sincronização manual [#manual-sync-counter]

Udon:

```csharp
[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class Counter : UdonSharpBehaviour
{
    [UdonSynced] public int count;
    public override void OnDeserialization() => display.text = $"{count}";
    public void Bump()
    {
        if (!Networking.IsOwner(gameObject))
            Networking.SetOwner(Networking.LocalPlayer, gameObject);
        count++;
        RequestSerialization();
    }
}
```

CVR (autoridade única, definida pelo menor ID de rede):

```csharp
using System;
using CVR;
using TMPro;
using WasmScripting;

// World script. Any player can call Bump; the authority applies it and sends the count to everyone.
public partial class Counter : WasmBehaviour
{
    public TMP_Text display;
    private int count;
    private const byte MsgCount = 1, MsgBump = 2;

    void Start() { Networking.OnReceiveMessage += OnNet; Refresh(); }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void Bump()
    {
        if (IsAuthority()) { count++; Broadcast(); return; }
        Player authority = GetAuthority();
        if (authority == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgBump);
        Networking.SendMessage(w, new short[] { authority.GetNetworkId() }, SendType.Reliable);
    }

    // Catch newcomers up, and let the next authority resend when the current one leaves.
    public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
    public void OnPlayerLeft(Player player) { if (IsAuthority(player)) Broadcast(); }

    void OnNet(Player sender, Span<byte> msg)
    {
        var r = new BufferReader(msg);
        if (r.Remaining < 1) return;
        r.Read(out byte tag);
        if (tag == MsgBump && r.Remaining == 0 && IsAuthority()) { count++; Broadcast(); }
        else if (tag == MsgCount && r.Remaining == 4 && sender == GetAuthority()) { r.Read(out count); Refresh(); }
    }

    void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MsgCount);
        w.Write(count);
        Networking.SendMessage(w, null, SendType.Reliable);
        Refresh();
    }

    void Refresh() { if (display != null) display.text = $"{count}"; }

    // The lowest network id authority, as on the Networking page.
    static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
            if (p != null && p != ignore && (best == null || p.GetNetworkId() < best.GetNetworkId())) best = p;
        return best;
    }

    static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore), me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }
}
```

O [exemplo do contador em rede](examples/06-networked-counter.md) explica passo a passo o modelo de autoridade.

### Placar com lista de jogadores [#player-list-scoreboard]

Udon:

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

CVR:

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

`Player.GetAllPlayers()` funciona em mundos, props e avatares. Para manter uma lista no script, atualize-a pelos eventos de jogo `OnPlayerJoined` / `OnPlayerLeft`, evitando consultas repetidas.

### Estação ou cadeira [#station--chair]

O Udon oferece estações integradas (`VRCStation`). No CVR, use os componentes próprios de cadeira e assento do CCK (`CVRSeat`), associados a um `WasmBehaviour` por meio de UnityEvents. O próprio componente gerencia a ação de sentar. O script WASM apenas escuta o UnityEvent.

## Recursos que exigem adaptação [#things-that-dont-port-cleanly]

| Recurso do Udon | Como funciona no CVR |
| --- | --- |
| Suavização da sincronização no Udon | `[UdonSynced(UdonSyncMode.Linear)]` e `Smooth` interpolam valores de ponto flutuante sincronizados. O CVR não tem um equivalente. Faça a interpolação no script com base no tempo local e no estado recebido. |
| Camada de interação do VRChat (`OnInteract`, `OnPickup`, `OnPickupUseDown`) | O CVR usa os componentes `CVRPointer` / `CVRInteractable` do CCK associados por chamadas persistentes do UnityEvent. |
| Estações | O CVR não tem estações integradas. Use os componentes de assento do CCK. |
| Compatibilidade com Quest no VRChat | Os scripts WASM são distribuídos da mesma forma em todas as plataformas, sem variantes específicas. |
| Carregamento por URL | O CVR ainda não oferece uma API HTTP para scripts, apenas os sinalizadores de permissão de mundo correspondentes. Por enquanto, inclua no conteúdo os recursos que seriam baixados. |
| `OnPlayerHeldItemPickupDrop` | Sem equivalente. |

## Recursos do CVR sem equivalente no Udon [#things-cvr-has-that-udon-doesnt]

| Recurso | O que permite fazer |
| --- | --- |
| `FileStorage` | Manter dados de salvamento persistentes por mundo. |
| Suporte a mais recursos de C# | Usar genéricos, LINQ, código assíncrono e try/catch completo. |
| Controle mais preciso da execução de eventos | Usar `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate`, executados depois de todos os sistemas do Unity e do CVR. |
| `BufferWriter` / `BufferReader` | Empacotar mensagens de rede em um formato binário compacto. |
| API `WorldPermissions` | Usar recursos que o jogador autoriza por mundo, como IDs reais de usuários, armazenamento de arquivos e a cota correspondente. |
| `CVRInput` com acesso de escrita (apenas em scripts de mundo) | Controlar por código a entrada do jogador local. |
| Um módulo de scripts por conteúdo, compartilhado pelos componentes | Os comportamentos de um mundo compartilham o estado diretamente, sem um programa separado por componente. |
| Valores do Inspector incorporados durante a build | Os valores dos campos do Inspector chegam ao script sem reflexão. |

## Viabilidade de uma camada de tradução [#is-a-translation-layer-feasible]

As diferenças fundamentais entre os ambientes de execução tornam pouco prática a tradução literal de código de UdonSharp para WASM. A propriedade por GameObject do Udon não tem um equivalente direto no WASM, e a solução depende do modelo adequado ao projeto: autoridade única (o menor ID de rede), autoridade de quem colocou o objeto na cena ou autoridade distribuída entre os clientes. Cada campo `[UdonSynced]` exige decisões que um tradutor não tem como deduzir, como a frequência dos envios a todos, a escolha entre atualizações incrementais e cópias do estado e o tratamento de quem entra depois. Como o Udon desativa genéricos, LINQ e try/catch, os scripts Udon não usam esses recursos. A conversão no sentido inverso pode causar falhas.

É viável adaptar os scripts manualmente com o apoio desta página e dos exemplos. Os [exemplos](/wasm/examples/) apresentam padrões conhecidos do Udon, como contadores de cliques, jogos por turnos, estado em rede e armazenamento de arquivos. O [validador de scripts](validator.mdx) sinaliza os erros mais frequentes na adaptação de UdonSharp, entre eles o acesso a propriedades (`player.displayName` em vez de `player.GetUsername()`), as chamadas relacionadas à propriedade e o uso de tipos sem binding.

## Tópicos relacionados [#related]

A página [Arquitetura](architecture.md) descreve a organização do ambiente de execução WASM, e [Permissões](permissions.md) explica o que mundos, props e avatares podem chamar e acessar. O catálogo de [Eventos](events.md) reúne todos os eventos e suas assinaturas, enquanto [Rede](networking.md) detalha o envio e o recebimento de mensagens. A seção [Exemplos](/wasm/examples/) oferece padrões que podem ser testados em situações comuns de jogo, e [APIs não expostas](api/not-exposed.md) indica os recursos que a sandbox bloqueia no CVR.
