---
title: Eventos
description: "Eventos de scripts WASM do ChilloutVR: assinaturas, quando e onde são disparados, eventos do Unity que nunca disparam e ordem de execução."
tags: [wasm, events]
source: "WasmScripting.Enums.ScriptEvent (Assembly-CSharp.dll)"
sourceHash: "7af89165bcaf"
---

Um script recebe um evento quando tem um método com o nome e a assinatura do evento, da mesma forma que o Unity chama `Update` em um `MonoBehaviour`. Esta página reúne todos os eventos que o jogo envia, quando e onde cada um é disparado, além dos eventos do Unity que compilam, mas nunca são executados no ChilloutVR.

## Recebimento de eventos pelo script [#how-your-script-receives-events]

Escreva um método de instância com o nome e os parâmetros exatos das tabelas abaixo. O método pode ser `private`. Não use `override`, pois causa erro de compilação. Um método com o nome correto, mas com outros tipos de parâmetros, também compila, porém a chamada falha em tempo de execução e gera um erro no log. Copie as assinaturas exatamente como aparecem nas tabelas.

Os métodos de evento podem ficar em uma classe base compartilhada por vários scripts. Nesse caso, declare-os como `protected`, pois a build não consegue chamar um método `private` de uma classe base e falha com o erro `CS0122`.

Os eventos não são transmitidos pela rede. Cada cliente os dispara para sua própria cópia do conteúdo, e as tabelas indicam em quais clientes cada evento é disparado. Salvo indicação em contrário, todos os eventos são disparados em scripts de mundos, props e avatares, mas os scripts de avatar não podem chamar a maior parte da API dentro desses eventos (consulte [Scripts de avatar](permissions.md#avatar-scripts)). O jogo ignora os eventos que nenhum script do conteúdo define, com uma exceção. Enquanto houver algum script ativado no conteúdo, o jogo chama o módulo para executar `Update`, `LateUpdate`, `FixedUpdate` e os três eventos `Post`, mesmo que nenhum script os defina.

## Eventos do ciclo de vida [#lifecycle-events]

| Evento | Assinatura | Quando é disparado |
| --- | --- | --- |
| `Awake` | `void Awake()` | Uma vez, quando o objeto se torna ativo pela primeira vez. Todos os scripts do conteúdo já têm os valores definidos no Inspector. |
| `OnEnable` | `void OnEnable()` | Sempre que o componente é ativado em um objeto ativo. |
| `Start` | `void Start()` | Uma vez, antes do primeiro `Update` de um script ativado. |
| `OnDisable` | `void OnDisable()` | Sempre que o componente ou o objeto é desativado, e antes de `OnDestroy`. |
| `OnDestroy` | `void OnDestroy()` | Quando o objeto é destruído ou o conteúdo é removido. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | No jogo, uma vez durante o carregamento, logo após a aplicação dos valores do Inspector e antes de `Awake`. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | No editor do Unity, durante a build, logo antes de salvar os valores do Inspector. Nunca no jogo. |

A página [Ciclo de vida em tempo de execução](runtime-lifecycle.md) apresenta a ordem completa e o que acontece quando o conteúdo é removido. A página [Serialização](serialization.md#running-code-around-serialization) contém um exemplo dos dois eventos de serialização.

## Eventos por quadro [#frame-events]

| Evento | Assinatura | Quando é disparado |
| --- | --- | --- |
| `Update` | `void Update()` | Uma vez por quadro. |
| `LateUpdate` | `void LateUpdate()` | Uma vez por quadro, após a animação. |
| `FixedUpdate` | `void FixedUpdate()` | A cada passo da física, zero ou mais vezes por quadro. A duração do passo depende da configuração de taxa de quadros do jogador ou da taxa de atualização do headset, por isso leia `Time.fixedDeltaTime`. |
| `PostUpdate` | `void PostUpdate()` | Depois que o jogo e todos os outros scripts terminam `Update`. |
| `PostLateUpdate` | `void PostLateUpdate()` | Depois de `LateUpdate`, quando o jogo já definiu a pose de todos os jogadores naquele quadro. Use esse evento para ler as posições finais dos ossos e dos pontos de vista. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | Após cada passo da física, quando todas as chamadas a `FixedUpdate` já terminaram. |
| `OnInputReady` | `void OnInputReady()` | Uma vez por quadro, quando o jogo já coletou os dados de entrada. Leia `CVRInput` nesse evento. As substituições de valores feitas nele só são aplicadas quando vêm de scripts de mundo (consulte [CVR Input](api/cvr-input.md)). |

Os eventos por quadro chegam a todos os scripts ativados em objetos ativos, em todos os clientes.

## Eventos de física [#physics-events]

O Unity envia esses eventos aos scripts do GameObject que contém o collider ou do GameObject com o `Rigidbody` ao qual o collider pertence. Assim como no Unity, os eventos também chegam aos scripts desativados.

| Evento | Assinatura | Disparado na build atual do jogo |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | Sim, para colliders que não pertencem a jogadores nem a props. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | Sim, para os mesmos colliders, a cada passo da física enquanto permanecem dentro do gatilho. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | Sim, para os mesmos colliders. |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision collision)` | Sim, para colliders que não pertencem a jogadores nem a props. |
| `OnCollisionStay` | `void OnCollisionStay(Collision collision)` | Sim, para os mesmos colliders. |
| `OnCollisionExit` | `void OnCollisionExit(Collision collision)` | Sim, para os mesmos colliders. |
| `OnTriggerEnter2D`, `OnTriggerStay2D`, `OnTriggerExit2D` | `void OnTriggerEnter2D(Collider2D other)` e o equivalente para os demais | Nunca. |
| `OnCollisionEnter2D`, `OnCollisionStay2D`, `OnCollisionExit2D` | `void OnCollisionEnter2D(Collision2D collision)` e o equivalente para os demais | Nunca. |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | Nunca. |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | Nunca. |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | Nunca. |
| `OnParticleTrigger` | `void OnParticleTrigger()` | Nunca. |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | Nunca. |

Quando o collider de um jogador ou qualquer collider dentro de um prop toca o collider do objeto do script, o jogo envia os [eventos de jogadores](#player-events) ou os [eventos de props](#prop-events) descritos abaixo. Nesse caso, `OnTriggerEnter` ou `OnCollisionEnter` não é disparado.

## Eventos de renderização [#rendering-events]

| Evento | Assinatura | Disparado na build atual do jogo |
| --- | --- | --- |
| `OnBecameVisible` | `void OnBecameVisible()` | Sim, no objeto com o renderizador, quando alguma câmera passa a enxergá-lo. |
| `OnBecameInvisible` | `void OnBecameInvisible()` | Sim, quando nenhuma câmera mais enxerga o objeto. |
| `OnWillRenderObject` | `void OnWillRenderObject()` | Sim, para cada câmera prestes a renderizar o objeto. |
| `OnRenderObject` | `void OnRenderObject()` | Sim, depois que uma câmera renderiza a cena. |
| `OnPreCull`, `OnPreRender`, `OnPostRender` | `void OnPreCull()` e o equivalente para os demais | Nunca. |
| `OnRenderImage` | `void OnRenderImage(RenderTexture src, RenderTexture dst)` | Nunca. |

Os eventos de renderização são executados uma vez por câmera, e várias câmeras podem renderizar a cena no mesmo quadro (espelhos, câmera portátil). Mantenha o processamento desses eventos bem reduzido.

## Eventos de animação, áudio e transform [#animation-audio-and-transform-events]

| Evento | Assinatura | Disparado na build atual do jogo |
| --- | --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` | Sim, no objeto com o `Animator`. Assim como no Unity, o Animator deixa de aplicar automaticamente o movimento da raiz. |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` | Nunca. |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` | Nunca. |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` | Nunca. |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` | Nunca. |

## Eventos do mouse [#mouse-events]

`OnMouseEnter`, `OnMouseOver`, `OnMouseExit`, `OnMouseDown`, `OnMouseUp`, `OnMouseUpAsButton` e `OnMouseDrag` compilam, mas nunca são disparados, em nenhum tipo de conteúdo, seja no modo desktop ou em VR. Para reagir a cliques, use um `Button` da interface ou um CVR Interactable que chame um método do script (consulte [Redirecionamento de eventos do Unity](unity-events-rewiring.md)). Outra opção é ler `CVRInput` e lançar um raio pelo próprio script (consulte o [Guia de scripts para props](prop-scripting.md#raycasting-from-a-prop)).

## Eventos de jogadores [#player-events]

| Evento | Assinatura | Quando é disparado |
| --- | --- | --- |
| `OnPlayerJoined` | `void OnPlayerJoined(Player player)` | Em todos os clientes, quando um jogador entra na instância. Um script de mundo também recebe o evento para o jogador local e para cada jogador que já estava na instância, pois o cliente carrega o mundo antes de se conectar à instância. Um script de prop ou avatar só recebe o evento para quem entra depois que o conteúdo foi carregado. Obtenha os demais jogadores com `Player.GetAllPlayers()` em `Start` e ignore os que já estão registrados no script. |
| `OnPlayerLeft` | `void OnPlayerLeft(Player player)` | Em todos os clientes, quando um jogador sai, e para o jogador local quando o cliente local se desconecta da instância. |
| `OnPlayerRespawned` | `void OnPlayerRespawned(Player player)` | Em todos os clientes, quando qualquer jogador reaparece. |
| `OnPlayerTriggerEnter` | `void OnPlayerTriggerEnter(Player player)` | Quando o collider de um jogador entra em um gatilho no mesmo GameObject que o script, em cada cliente no qual o Unity detecta a entrada. |
| `OnPlayerTriggerStay` | `void OnPlayerTriggerStay(Player player)` | A cada passo da física enquanto o jogador permanece dentro do gatilho. O script também precisa definir `OnTriggerStay(Collider)`, mesmo que seja um método vazio, senão o evento nunca é disparado. |
| `OnPlayerTriggerExit` | `void OnPlayerTriggerExit(Player player)` | Quando o jogador sai do gatilho. |
| `OnPlayerCollisionEnter` | `void OnPlayerCollisionEnter(Player player)` | Quando o collider de um jogador atinge um collider no GameObject do script. |
| `OnPlayerCollisionStay` | `void OnPlayerCollisionStay(Player player)` | Enquanto durar o contato. O script também precisa definir `OnCollisionStay(Collision)`. |
| `OnPlayerCollisionExit` | `void OnPlayerCollisionExit(Player player)` | Quando o contato termina. |

Os três primeiros eventos chegam a todos os scripts ativados que os definem. Os eventos de gatilho e colisão chegam apenas ao script do GameObject tocado e não indicam qual dos colliders desse objeto foi tocado. Para distinguir as zonas, coloque cada uma em um GameObject separado. O jogador correspondente ao `Player` recebido pode já ter saído no momento em que o script usa esse valor. Por isso, inicie o manipulador com `if (player == null) return;`.

## Eventos de props [#prop-events]

| Evento | Assinatura | Quando é disparado |
| --- | --- | --- |
| `OnPropSpawned` | `void OnPropSpawned(Prop prop)` | Em todos os clientes, quando qualquer prop termina de ser colocado na cena da instância. |
| `OnPropDespawned` | `void OnPropDespawned(Prop prop)` | Em todos os clientes, quando qualquer prop é retirado da cena. |
| `OnPropTriggerEnter` | `void OnPropTriggerEnter(Prop prop, Collider other)` | Quando um collider dentro de um prop entra em um gatilho no GameObject do script. `other` é o collider do prop. |
| `OnPropTriggerStay` | `void OnPropTriggerStay(Prop prop, Collider other)` | Enquanto o collider permanece dentro do gatilho. O script também precisa definir `OnTriggerStay(Collider)`. |
| `OnPropTriggerExit` | `void OnPropTriggerExit(Prop prop, Collider other)` | Quando o collider sai do gatilho. |
| `OnPropCollisionEnter` | `void OnPropCollisionEnter(Prop prop, Collision collision)` | Quando um collider dentro de um prop atinge um collider no GameObject do script. |
| `OnPropCollisionStay` | `void OnPropCollisionStay(Prop prop, Collision collision)` | Enquanto durar o contato. O script também precisa definir `OnCollisionStay(Collision)`. |
| `OnPropCollisionExit` | `void OnPropCollisionExit(Prop prop, Collision collision)` | Quando o contato termina. |

O exemplo abaixo é um script de gatilho para mundos ou props que trata jogadores, props e todos os outros colliders.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

// Put this on the GameObject that has the trigger collider.
public partial class TriggerZone : WasmBehaviour
{
    void OnPlayerTriggerEnter(Player player)
    {
        if (player == null) return;   // the player may already be gone
        Debug.Log("[Zone] player entered: " + player.GetNetworkId());
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player == null) return;
        Debug.Log("[Zone] player left: " + player.GetNetworkId());
    }

    void OnPropTriggerEnter(Prop prop, Collider other)
    {
        Debug.Log("[Zone] prop " + prop.GetName() + " entered with " + other.name);
    }

    // Only colliders that belong to neither a player nor a prop arrive here.
    void OnTriggerEnter(Collider other)
    {
        Debug.Log("[Zone] collider entered: " + other.name);
    }

    // Needed as well when you use OnPlayerTriggerStay or OnPropTriggerStay.
    void OnTriggerStay(Collider other) { }

    void OnPlayerTriggerStay(Player player) { }
}
```

## Eventos de portais [#portal-events]

| Evento | Assinatura | Quando é disparado |
| --- | --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` | Em todos os clientes, quando um portal aparece na instância. |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` | Em todos os clientes, quando um portal se fecha. |

## Proprietário da instância e mensagens de rede [#instance-owner-and-network-messages]

| Evento | Assinatura | Quando é disparado |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | Em todos os clientes, quando o servidor do jogo informa que o proprietário da instância mudou. |

Evite usar `OnInstanceOwnerChange` ou `Networking.GetInstanceOwner()` para escolher o cliente responsável. Na build atual do jogo, `GetInstanceOwner()` não retorna um jogador válido, e o evento só comunica as mudanças anunciadas pelo servidor do jogo. Assim, é possível que o script nunca descubra quem é o proprietário. A página [Rede](networking.md#authority-patterns) apresenta o padrão que funciona.

Não há um método de evento para mensagens de rede. Inscreva o manipulador em `Networking.OnReceiveMessage` e cancele a inscrição quando o script for destruído.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class NetListener : WasmBehaviour
{
    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        BufferReader reader = new BufferReader(message);
        reader.Read(out int value);
        Debug.Log("[Net] " + sender.GetNetworkId() + " sent " + value);
    }
}
```

O delegate é acionado para cada mensagem que o conteúdo recebe, mesmo que o script inscrito esteja desativado. A página [Rede](networking.md) aborda o envio, os limites e quem entra depois.

## Evento de permissões do mundo [#world-permissions-event]

| Evento | Assinatura | Quando é disparado |
| --- | --- | --- |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` ou `void OnWorldPermissionsChanged(WorldPermissions permissions)` | Em scripts de mundo. Uma vez quando o mundo é carregado com as escolhas salvas pelo jogador, e novamente sempre que o jogador aplica novas escolhas. Na build atual do jogo, a cópia local do avatar de quem o usa também recebe o evento. Props e cópias do avatar em outros clientes nunca o recebem (consulte [Permissões de mundo](world-permissions.md#props-and-avatars)). |

`OnWorldPermissionsChanged` chega a todos os scripts do mundo, inclusive os desativados. O módulo não captura as exceções lançadas nesse evento. Uma exceção encerra a chamada com uma `TrapException` no log, por isso capture as exceções dentro do próprio evento. A página [Permissões de mundo](world-permissions.md) explica a solicitação de permissões e seus campos.

```csharp
using UnityEngine;
using WasmScripting;

public partial class PermissionsWatcher : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true });
    }

    // Also allowed without the parameter: void OnWorldPermissionsChanged()
    void OnWorldPermissionsChanged(WorldPermissions permissions)
    {
        Debug.Log("[Perms] file storage allowed: " + permissions.FileStorageApiAllowed);
    }
}
```

## Eventos que nunca são executados [#events-that-never-run]

`OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` e `OnApplicationPause(bool)` têm implementações vazias em `WasmBehaviour`, portanto defini-los não tem efeito. Callbacks do editor, como `OnValidate`, `Reset` e `OnDrawGizmos`, são executados no componente dentro do editor do Unity, onde o script é um componente comum, mas nunca no jogo.

## Ordem de execução [#execution-order]

`[DefaultExecutionOrder]` compila, mas não tem efeito no CCK atual. A build atribui a mesma ordem a todos os scripts, por isso não há garantia de qual script será executado primeiro dentro de um evento. Isso vale para os eventos por quadro, os eventos `Post`, `OnInputReady`, `OnInstanceOwnerChange` e os eventos de jogadores, props e portais que chegam a todos os scripts. Também vale para `Awake`, `OnEnable`, `Start`, `OnDisable`, `OnDestroy` e os eventos de gatilho e colisão, que o Unity chama por objeto. Também não há uma ordem definida entre esses scripts e os sistemas do próprio jogo ou de outros conteúdos. Quando um script precisar ser executado antes de outro, faça o primeiro chamar o segundo ou execute a segunda parte em um evento `Post`, depois que todos os scripts tiverem concluído a fase correspondente. No exemplo abaixo, para mundos ou props, o script gerenciador chama diretamente os scripts que dependem dele.

```csharp
using UnityEngine;
using WasmScripting;

// For a world or prop. The manager calls its followers itself, so they always
// run after it, whatever order the game sends Update in.
public partial class OrderedManager : WasmBehaviour
{
    public Follower[] followers;   // drag the objects with a Follower here
    public static int Tick;

    void Update()
    {
        Tick++;
        foreach (Follower follower in followers)
        {
            if (follower != null) follower.Step();
        }
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

// Has no Update of its own: OrderedManager calls Step once per frame.
public partial class Follower : WasmBehaviour
{
    public int lastTick;

    public void Step()
    {
        lastTick = OrderedManager.Tick;
    }
}
```

Se um script lançar uma exceção em um dos eventos compartilhados e não a capturar, os scripts que ainda não tiveram a vez deixam de receber esse evento naquele quadro (consulte [Execução de scripts](architecture.md#when-your-script-throws)).

## Chamadas a métodos por eventos do Unity [#calling-your-methods-from-unity-events]

Em um mundo ou prop, um `Button`, `Toggle` ou `Slider` da interface, ou um CVR Interactable, pode chamar um método do script quando o vínculo é configurado no Inspector. O método precisa ser `public`, ter o atributo `[ExternallyVisible]` e não receber argumentos ou receber apenas um argumento do tipo `int`, `float`, `string`, `bool` ou `UnityEngine.Object`. Os eventos de animação não podem chamá-lo diretamente. A página [Redirecionamento de eventos do Unity](unity-events-rewiring.md) explica a configuração e o que verificar quando a chamada não produz efeito.

## Tópicos relacionados [#related]

A página [Ciclo de vida em tempo de execução](runtime-lifecycle.md) apresenta esses eventos na ordem em que ocorrem, do carregamento à remoção do conteúdo. A página [Permissões e controle de acesso](permissions.md) explica por que uma chamada dentro de um evento pode lançar uma exceção, e a página [Desempenho](performance.md) explica como reduzir o custo dos eventos por quadro.
