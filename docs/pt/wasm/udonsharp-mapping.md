---
title: Correspondências entre UdonSharp e CVR WASM
description: "Referência para criadores do VRChat que querem adaptar scripts UdonSharp para CVR WASM, com equivalências para classes base, eventos, rede, propriedade e entrada."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "73453739e0e9"
---

Se você vem do VRChat, pode aproveitar boa parte do que já conhece de UdonSharp. O UdonSharp compila um subconjunto restrito de C# para o bytecode Udon do VRChat. A criação de scripts WASM no CVR aceita uma parte maior do C#, compila para WebAssembly com NativeAOT e executa o módulo no Wasmtime. Nos dois casos, você estende uma classe base de comportamento e tem à disposição uma API semelhante a `Player`, eventos de jogador, prop e mundo e troca de mensagens pela rede.

Há duas diferenças que pesam na hora de adaptar um script. O Udon sincroniza campos automaticamente. No WASM, qualquer estado compartilhado precisa de mensagens explícitas. O WASM também permite usar genéricos, LINQ, herança, try/catch e serialização binária, recursos indisponíveis no Udon. Use as tabelas para adaptar o script uma parte de cada vez.

A comparação usa como referência o UdonSharp (https://github.com/vrchat-community/UdonSharp) e as classes adaptadoras `CVR` e `WasmScripting` (`Assembly-CSharp.dll`) que vêm no pacote WASM do CCK.

## Visão geral da arquitetura

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Classe base | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (precisa ser `partial`) |
| Ambiente de execução | Máquina virtual própria do Udon, baseada em pilha | Wasmtime 34 com interrupção por épocas |
| Recursos da linguagem | Subconjunto de C#. Sem genéricos, LINQ ou try/catch, e com poucas exceções para delegates | C# completo via NativeAOT, com genéricos, LINQ, try/catch e código assíncrono em uma única thread |
| Resultado da compilação | Assembly Udon armazenado em um `UdonSharpProgramAsset` (`.asset`) | `Assets/WasmModule.wasm` |
| Quantidade de scripts por objeto | Um `UdonSharpBehaviour` por componente | Uma máquina virtual por raiz do conteúdo (avatar, prop ou mundo), compartilhada entre vários comportamentos |
| Reflexão | Emulada por implementações vazias geradas pelo compilador | Desativada por padrão (`<IlcDisableReflection>true</IlcDisableReflection>`). Você pode ativá-la por projeto |
| Threads | Uma única thread | Uma única thread, com as threads do WASM desativadas |

Veja mais detalhes sobre o CVR em [Arquitetura](architecture.md), [Ciclo de vida em tempo de execução](runtime-lifecycle.md) e [Criação de um script WASM](authoring.md).

## Correspondência entre classes base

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

Lembre-se de declarar a classe como `partial`. Toda subclasse de `WasmBehaviour` precisa disso porque o gerador de código-fonte emite outra parte da classe com o código de serialização. Veja [Criação de um script WASM](authoring.md#create-a-behaviour).

## Conceitos

| Conceito | UdonSharp | CVR WASM |
| --- | --- | --- |
| Jogador local | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| Jogadores remotos | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| Nome de exibição do jogador | `player.displayName` | `player.GetUsername()` |
| ID persistente do usuário | `player.userId` (obsoleto na API pública e instável entre sessões) | `player.GetUserId()`, requer a permissão de mundo `AccessUserIdentity` |
| ID de rede | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| Mundo ou cena | `VRC.SDKBase.Utilities.IsValid(...)` | Para um script de mundo, a cena está sempre no escopo "Self". Os métodos de consulta do mundo ficam em `CVR.World` |
| É o proprietário? | `Networking.IsOwner(gameObject)` ou `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | Não há propriedade por GameObject. Em um mundo, cada cliente escolhe por conta própria a mesma autoridade, o jogador com o menor ID de rede. Veja [Como escolher a autoridade](networking.md#authority-patterns). Na build atual do jogo, `Networking.GetInstanceOwner()` não retorna um jogador real. Em um prop, use `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` para identificar quem colocou o prop na cena |
| Transferir a propriedade | `Networking.SetOwner(player, gameObject)` | Não há um equivalente na API. Ao escolher a autoridade pelo menor ID de rede, a transferência acontece em `OnPlayerLeft` quando o jogador com autoridade sai. |
| Log | `Debug.Log(...)` | `Debug.Log(...)` (binding registrado manualmente por `WasmScripting.Bindings.Manual.DebugLinks`) |

A API completa do jogador está na seção [Player em Funções do host do CVR](api/cvr-bindings.md#player). As regras de propriedade e escopo estão em [Permissões](permissions.md).

## Callbacks de eventos

| Evento do UdonSharp | Equivalente no CVR WASM | Observações |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | Mesmos nomes | O WASM também expõe `PostUpdate`, `PostLateUpdate` e `PostFixedUpdate` para executar código depois dos sistemas do Unity e do CVR. Veja [Ordem de execução](events.md#execution-order) |
| `OnEnable`, `OnDisable`, `OnDestroy` | Mesmos nomes | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | O tipo do parâmetro muda |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | Repare no sufixo `-ed` |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | No CVR, o único argumento é o jogador, então você não sabe qual gatilho disparou o evento. Use `OnTriggerEnter(Collider)` do Unity para tratar o evento por gatilho. Veja [Eventos de jogador](events.md#player-events). |
| `OnTriggerEnter(Collider)` | Mesmo nome | Evento de física do Unity com o mesmo comportamento |
| `OnCollisionEnter(Collision)` | Mesmo nome | |
| `OnPickup`, `OnDrop` (VRCPickup) | Sem equivalente direto | No CVR, conecte `CVRPointer` ou `CVRInteractable` por meio de chamadas persistentes do UnityEvent |
| `OnPreSerialization`, `OnDeserialization` | Sem equivalente | O Udon sincroniza automaticamente. No CVR, use `Networking.SendMessage` e `OnReceiveMessage` de forma explícita |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | `OnInstanceOwnerChange(CVR.Player)` existe, mas, na build atual, `Networking.GetInstanceOwner()` não retorna um jogador real. Escolha a autoridade pelo menor ID de rede e transfira-a em `OnPlayerLeft` |
| `OnInputJump(bool, UdonInputEventArgs)` | `CVRInput`. Leia `CVRInput.GetButtonDown(CVRButton.Jump)` em `Update` ou inscreva-se em `OnInputReady` |
| `OnAvatarEyeHeightChanged` | Sem equivalente direto | Leia `LocalPlayer.PlayerObject.GetCurrentHeight()` e compare com a altura anterior |
| `OnStationEntered(VRCPlayerApi)` | Sem equivalente direto | O CVR usa componentes de cadeira ou assento e não oferece uma API integrada de estações |
| `VRCPlayerApi.IsUserInVR()` | Sem binding direto. Você pode usar `LocalPlayer.GetPlaySpaceOffset()` como aproximação. `PlayerSetup.GetPlayerPlaySpaceOffset` retorna `Vector3.zero` quando `isUsingVr == false`. Assim, o valor é sempre zero no modo desktop e fica diferente de zero quando alguém se desloca na área de jogo em VR. Um jogador em VR parado bem no centro do rastreamento também retorna zero. |

O catálogo completo do CVR está em [Eventos](events.md).

## Rede

A maior diferença entre os dois está na comunicação pela rede.

### Estado em rede no Udon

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

O Udon cuida do formato binário, decide quando serializar e sincroniza o estado para quem entra depois. No CVR, você escreve essa parte do script.

### Estado em rede no CVR

```csharp
// CVR WASM — explicit messaging
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Counter : WasmBehaviour
{
    [WasmSerialized] private int count;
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

Você define o protocolo, escolhe o SendType e confere se o remetente tem autoridade. A equipe do CVR vê vantagem nesse controle, pois o uso da banda é previsível e não há tráfego automático fora do que o código solicita. Em troca, você precisa escrever mais código. O [exemplo do contador em rede](examples/06-networked-counter.md) mostra a versão completa. Veja [BufferReader e BufferWriter](api/buffer-reader-writer.md) para empacotar os dados e [Rede](networking.md) para consultar limites e regras de descarte.

### Modelo de propriedade

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Granularidade | Por `GameObject` | Sem mecanismo integrado. Seu script escolhe uma autoridade para toda a instância |
| Assumir a propriedade | `Networking.SetOwner(player, gameObject)` | A autoridade cabe a quem tem o menor ID de rede. O script não pode atribuir a propriedade |
| Abrir mão da propriedade | Automático ao desconectar | Automático ao desconectar. O jogador com o próximo menor ID de rede assume em `OnPlayerLeft` |
| Consultar | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | Use suas próprias funções auxiliares `GetAuthority()` e `IsAuthority()` sobre o resultado de `Player.GetAllPlayers()` |
| Evento de transferência | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | Em `OnPlayerLeft(Player player)`, passe o jogador que está saindo para que a função auxiliar o ignore |

A instância do CVR tem um proprietário, mas a API de scripts não consegue identificá-lo na build atual. `Networking.GetInstanceOwner()` é provisório e não retorna um jogador real, e `OnInstanceOwnerChange` só dispara quando o proprietário muda. Nenhum dos dois serve para determinar a autoridade. A seção [Como escolher a autoridade](networking.md#authority-patterns) explica como usar o menor ID de rede. Os IDs são iguais em todos os clientes, mas a ordem de `Player.GetAllPlayers()` pode variar. Por isso, nunca distribua papéis pela posição na lista.

Em um prop, use `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` para saber se foi você quem o colocou na cena. Na versão atual do cliente, scripts de avatar recebem o contexto de proprietário `None`. Veja [Permissões](permissions.md).

### Eventos personalizados entre clientes

```csharp
// UdonSharp
SendCustomNetworkEvent(NetworkEventTarget.All, "MyEvent");
SendCustomNetworkEvent(NetworkEventTarget.Owner, "MyOwnerOnlyEvent");
```

```csharp
// CVR WASM — wrap the event name yourself
using var w = new BufferWriter(32);
w.Write((byte)MSG_CUSTOM_EVENT);
w.Write("MyEvent");
Networking.SendMessage(w,
    playerIds: null,                                 // null = broadcast to all others
    sendType: SendType.Reliable);
```

Para enviar só para quem tem autoridade, pegue o jogador retornado pela função auxiliar `GetAuthority()` e passe `new short[] { owner.GetNetworkId() }` como `playerIds`.

## Entrada

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (funciona no U#, embora o VRC restrinja o uso) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)` / `.WasPressedThisFrame(...)` |
| Eventos de entrada do VRC (`OnInputJump`, `OnInputMoveHorizontal`, ...) | Leia `CVRInput.Movement`, `CVRInput.Look`, `CVRInput.InteractRight` e outras entradas em `Update` |
| Entrada definida por `UdonInputEventArgs.floatValue` | Escreva com `CVRInput.SetMovement(...)`. Só tem efeito em scripts de mundo |

A página [Entrada do CVR](api/cvr-input.md) explica o modelo de memória com buffer duplo e quais scripts podem escrever nele.

## Armazenamento

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Salvamento persistente do mundo | Sem recurso integrado. Dá para contornar a limitação usando URL/VRCString com serviços externos | `WasmScripting.FileStorage`, exclusivo de mundos, com cota por mundo e criptografia em disco |
| Persistência de dados por jogador | Sem recurso integrado | Use o mesmo recurso e separe os dados por `Player.GetUserId()` dentro do arquivo de salvamento |
| Estado durante a sessão | Campos `[UdonSynced]` | `[WasmSerialized]` nos campos privados e `Networking.SendMessage` para sincronizar entre clientes |

O armazenamento do CVR facilita a persistência de dados dentro de um mesmo mundo. Veja [Armazenamento de arquivos](file-storage.md) e os exemplos de [jogo idle](examples/world/idle.md) e [RPG](examples/world/rpg.md).

## HTTP e entrada e saída externas

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Requisições web | `VRCImageDownloader` / `VRCStringDownloader`, com limites e restrições por domínio | Esta build ainda não tem função do host para HTTP. As permissões de mundo `HttpApiAllowed` e `HttpAllowedDomains` já são armazenadas. Veja [Permissões de mundo](world-permissions.md). |
| Carregar texturas de uma URL | `VRCImageDownloader.DownloadImage` | Ainda não é possível. Inclua as texturas no mundo |
| Sockets brutos | Indisponíveis | Indisponíveis |

## Recursos da linguagem

| Recurso | UdonSharp | CVR WASM |
| --- | --- | --- |
| Genéricos (`List<T>`, `Dictionary<K,V>`) | Suporte parcial, só para genéricos integrados | Suporte completo via NativeAOT |
| LINQ | Sem suporte | Suporte completo |
| `try` / `catch` / `finally` | Suporte limitado ou desativado | Suporte completo. As exceções atravessam o limite do WASM e voltam ao host |
| `async` / `await` | Sem suporte | Suporte no C#, com uma única thread. As continuações rodam na mesma chamada |
| Classes personalizadas que não são comportamentos | Use `[System.Serializable]` e siga as regras específicas | Use `[WasmSerialized]` na classe. Os campos seguem as regras normais de serialização |
| Interfaces | Sem suporte | Com suporte |
| Herança | Apenas subclasses diretas de `UdonSharpBehaviour`, sem tipos abstratos intermediários | Cadeia de herança livre, inclusive com tipos abstratos intermediários |
| `struct` | Suporte parcial | Suporte completo, inclusive a estruturas readonly e record structs |
| Delegates / `Action` / `Func` | Sem suporte | Com suporte |
| Código unsafe e ponteiros | Sem suporte | Sem suporte. O WASM bloqueia esse uso e não oferece ponteiros brutos |
| Reflexão | Emulada apenas para `GetProgramVariable` e `SendCustomEvent` | Desativada por padrão (`IlcDisableReflection=true`). Você pode ativá-la por projeto |
| `Span<T>` / `ReadOnlySpan<T>` | Sem suporte | Suporte completo, com uso em todo o sandbox |

Se você esbarrar em uma limitação do UdonSharp, é provável que a versão em C# comum funcione no WASM. O caminho inverso é menos comum.

## Atributos

| Atributo do UdonSharp | Equivalente no CVR WASM |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | Sem equivalente. Envie mensagens explicitamente pela rede |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | Não se aplica |
| `[FieldChangeCallback("PropertyName")]` | Encapsule o campo em uma propriedade e coloque os efeitos da alteração no método de escrita |
| `[RecursiveMethod]` | Dispensável. O WASM aceita recursão comum |
| `[SerializeField]` | Funciona como no Unity |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | São aceitos, mas ficam fora do módulo WASM se `UNITY_EDITOR_ATTRIBUTES` não estiver entre os símbolos do pré-processador do projeto. Veja [Atributos disponíveis](api/available-attributes.md). |
| `[ExternallyVisible]` | Obrigatório em qualquer método que o host chama pelo nome, como listeners persistentes do UnityEvent (Button.onClick e afins), `CVRInteractable` e eventos de animação. Sem o atributo, a chamada não tem efeito e não registra erro. O host encontra os eventos do ciclo de vida (`Start`, `Update`, ...) e os eventos do jogo (`OnPlayerJoined`, `OnPlayerLeft`, ...) pelos nomes nos enums, então eles dispensam o atributo. Veja [Redirecionamento de eventos do Unity](unity-events-rewiring.md#externallyvisible-is-required). |

## Padrões comuns de adaptação

### Contador com sincronização manual

Exemplo no Udon.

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

No CVR, o jogador com o menor ID de rede é a única autoridade.

```csharp
public partial class Counter : WasmBehaviour
{
    [WasmSerialized] private int count;
    public TMPro.TMP_Text display;
    private const byte MSG = 1;

    void Start() { Networking.OnReceiveMessage += OnNet; Refresh(); }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void Bump()
    {
        if (!IsAuthority()) return;   // lowest network id helper from the Networking page
        count++;
        Broadcast();
        Refresh();
    }

    void OnNet(Player sender, System.Span<byte> msg) { /* accept only from GetAuthority(), then apply */ }
    void Broadcast() { /* pack + Networking.SendMessage */ }
    void Refresh()   { display.text = $"{count}"; }
}
```

Compare com a implementação completa do CVR no [exemplo do contador em rede](examples/06-networked-counter.md).

### Placar com lista de jogadores

Exemplo no Udon.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

Exemplo no CVR.

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

`Player.GetAllPlayers()` funciona em mundos, props e avatares. Se você mantém uma lista no script, atualize-a quando os eventos de jogo `OnPlayerJoined` e `OnPlayerLeft` dispararem. Assim, você evita consultas repetidas.

### Estação ou cadeira

O Udon tem estações integradas (`VRCStation`). No CVR, use os componentes de cadeira e assento do CCK (`CVRSeat`) conectados a um `WasmBehaviour` por UnityEvents. O componente cuida da ação de sentar, e seu script WASM só escuta o UnityEvent.

## Recursos que exigem adaptação

| Recurso do Udon | Como funciona no CVR |
| --- | --- |
| Suavização da sincronização no Udon | `[UdonSynced(UdonSyncMode.Linear)]` e `Smooth` interpolam valores de ponto flutuante sincronizados. No CVR, faça a interpolação no script com base no tempo local e no estado recebido. |
| Camada de interação do VRChat (`OnInteract`, `OnPickup`, `OnPickupUseDown`) | O CVR usa os componentes `CVRPointer` e `CVRInteractable` do CCK ligados por chamadas persistentes do UnityEvent. |
| Estações | O CVR não tem estações integradas. Use os componentes de assento do CCK. |
| Compatibilidade com Quest no VRChat | Os scripts WASM são distribuídos da mesma forma em todas as plataformas, sem variantes específicas. |
| Carregamento por URL | O CVR já tem os sinalizadores de permissão de mundo para HTTP, e os bindings ainda não estão disponíveis. Por enquanto, inclua no conteúdo os recursos que você baixaria. |
| `OnPlayerHeldItemPickupDrop` | Sem equivalente. |

## Recursos do CVR sem equivalente no Udon

| Recurso | O que você pode fazer |
| --- | --- |
| `FileStorage` | Manter dados de salvamento persistentes por mundo. |
| Suporte a mais recursos de C# | Usar genéricos, LINQ, código assíncrono e try/catch completo. |
| Controle mais preciso da execução de eventos | Usar `PostUpdate`, `PostLateUpdate` e `PostFixedUpdate`, que rodam depois de todos os sistemas do Unity e do CVR. |
| `BufferWriter` / `BufferReader` | Empacotar mensagens de rede em um formato binário compacto. |
| API `WorldPermissions` | Pedir ao jogador autorização para acessar a identidade, usar HTTP ou definir a cota de armazenamento. |
| `CVRInput` com acesso de escrita (só em scripts de mundo) | Controlar por código a entrada do jogador local. |
| Uma máquina virtual por raiz do conteúdo | Coordenar centenas de comportamentos de um mundo, com estado compartilhado e sem o custo de uma máquina virtual por componente. |
| Serialização com gerador de código-fonte | Ter controle mais preciso sobre o que é serializado do que com a sincronização do Udon baseada em reflexão. |

## Dá para criar uma camada de tradução?

Um tradutor direto de código UdonSharp para WASM é pouco prático porque os ambientes de execução funcionam de formas diferentes. A propriedade por GameObject do Udon não tem um equivalente direto no WASM. A substituição depende do seu projeto. Você pode usar uma única autoridade, escolhida pelo menor ID de rede, dar autoridade a quem coloca o objeto na cena ou distribuí-la entre os clientes. Para cada campo `[UdonSynced]`, você precisa decidir com que frequência enviar o estado a todos, se vai enviar só as mudanças ou uma cópia do estado e como sincronizar quem entra depois. Um tradutor não tem como deduzir essas escolhas. Como o Udon desativa genéricos, LINQ e try/catch, os scripts Udon não usam esses recursos. Converter no sentido inverso pode fazer o script parar de funcionar.

Adapte os scripts à mão com esta página e os exemplos como referência. Nos [exemplos](/wasm/examples/), você encontra padrões conhecidos do Udon, como contador de cliques, jogos por turnos, estado em rede e armazenamento de arquivos. O [validador de scripts](validator.mdx) aponta os problemas mais comuns da adaptação, como acesso a propriedades (`player.displayName` em vez de `player.GetUsername()`), chamadas ligadas à propriedade e tipos sem binding.

## Páginas relacionadas

[Arquitetura](architecture.md) explica como o ambiente de execução WASM é organizado. [Permissões](permissions.md) explica a divisão entre os linkers e as verificações de proprietário e escopo. [Eventos](events.md) reúne o catálogo completo com as assinaturas, e [Rede](networking.md) explica como enviar e receber mensagens. [Exemplos](/wasm/examples/) oferece padrões prontos para testar em situações comuns de jogo, e [APIs não expostas](api/not-exposed.md) lista o que o sandbox bloqueia no CVR.
