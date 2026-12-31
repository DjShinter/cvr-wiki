---
title: "Eventos"
description: "Funções que o jogo chama em um script Lua do ChilloutVR: eventos do Unity e do jogo, quando são executados, seus limites de tempo e o que acontece em caso de erro."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "daa88b16b4de"
---

Para tratar um evento, defina uma função global com o nome do evento, e o jogo fará a chamada. Há dois grupos de eventos. Os do Unity, como `Start`, `Update` e os callbacks de colisão e gatilho, vêm do próprio componente `CVR Lua ClientBehaviour`. Os do jogo abrangem jogadores, avatares, props, a conexão com a instância e mudanças de modo VR.

```lua
function Start()
    print("Started on " .. name)
end

function OnPlayerJoined(player)
    print(player.Username .. " joined")
end
```

## Identificação das funções de evento [#how-the-game-finds-your-functions]

O jogo consulta as funções globais do script uma única vez, logo após executar o código do nível superior do arquivo. Apenas as funções de evento que existem nesse momento recebem chamadas. Por isso, defina-as no nível superior do arquivo. Se uma função de evento ainda não existir ao término desse código, por exemplo, se for definida dentro de `Start`, o jogo nunca a chamará. As funções de evento precisam ser globais. Uma função `local function Update()` nunca recebe chamadas do jogo.

A maioria dos eventos só é executada enquanto o componente está ativo e habilitado. Já `Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy` e `OnApplicationQuit` seguem as regras habituais do Unity. Se um GameObject começar inativo, o script não executa nem mesmo o código do nível superior até a primeira ativação do objeto.

Muitos eventos do Unity passam objetos do próprio Unity, como o `Collider` em `OnTriggerEnter` ou o `Collision` em `OnCollisionEnter`. Carregue o módulo de origem desses tipos, normalmente com `UnityEngine = require("UnityEngine")` no início do script, para que a função possa receber os objetos.

Os eventos do jogo começam a chegar quando o componente executa `Start`. Jogadores que já estavam na instância nesse momento não disparam `OnPlayerJoined`. Para obter todos os jogadores remotos, leia `PlayerAPI.RemotePlayers` em `Start`.

A tentativa de chamar as funções de evento de um script pelo `CallGlobalFunction` de outro script interrompe o script chamado com um erro, conforme explica a página [Componente Lua](./lua-behaviour#methods).

Um CVR Interactable em um mundo ou prop também pode chamar funções do script. Adicione uma ação Lua Function Call, arraste o GameObject com o `CVR Lua ClientBehaviour` para Lua Behaviour e digite o nome da função em Global Function Name. O jogo chama essa função global sem argumentos e com o mesmo limite de 1 segundo de um evento. Se o nome não corresponder a uma função definida no script, nada acontece. Se corresponder a uma função de evento definida no script, ele é interrompido com a mensagem `... is a Game Event function, and can't be manually called!`. A página [CVR Interactable](/cck/components/cvr-interactable) lista os gatilhos que podem executar a ação.

## Ordem de inicialização [#startup-order]

1. O código do nível superior do script é executado logo antes do primeiro evento que o script recebe (normalmente `Awake`, quando o objeto fica ativo). Coloque nesse nível as chamadas a `require`, as constantes e as definições de funções.
2. O jogo executa `Awake`, depois `OnEnable` e, por fim, `Start`.
3. `Update`, `LateUpdate` e `FixedUpdate` são executados a cada quadro ou passo da física enquanto o componente está habilitado, e os demais eventos chegam à medida que ocorrem.
4. `OnDisable` e `OnDestroy` são executados quando o objeto é desabilitado ou o conteúdo é descarregado.

## Limites de tempo [#time-limits]

| Código | Limite |
| --- | --- |
| Código do nível superior do script | 5 segundos |
| Cada chamada de evento, por exemplo, um `Update` | 1 segundo |
| Cada chamada a `CallGlobalFunction` | 1 segundo |

Quando o código excede o limite, a execução é interrompida com o erro `Method <name> took too long to execute.` (`RunScript` para o código do nível superior), e valem as regras da seção seguinte. O limite é suficiente para scripts comuns. Só costuma ser atingido com um loop infinito ou uma tarefa muito extensa em um único quadro. Distribua tarefas extensas por vários quadros.

## Solução de problemas [#when-something-goes-wrong]

Um erro de Lua dentro de um evento interrompe definitivamente o script. Isso inclui uma chamada negada, a tentativa de chamar um valor `nil`, `error(...)`, uma falha de `assert` e o estouro do limite de tempo. O jogo registra `Script Runtime Exception (Deferred): ` seguido da mensagem e da linha, desabilita o componente e deixa de fazer chamadas ao script. Os scripts não podem capturar erros, pois `pcall` e `xpcall` não estão disponíveis. O script permanece interrompido até que o conteúdo seja carregado novamente. Coloque o prop na cena novamente, recarregue o avatar ou entre de novo no mundo.

O jogo registra erros no código do nível superior como `Script Runtime Exception: ...`, ou `Syntax Error: ...` quando a sintaxe é inválida. Após um erro de sintaxe, nenhuma parte do script é executada. Após um erro em tempo de execução, o código do nível superior para na linha do erro. As funções definidas acima dela ainda são executadas como eventos, mas nada que esteja abaixo dela chega a existir.

Os jogadores não veem uma mensagem quando o script é interrompido. O erro aparece em `Player.log`, em uma linha que começa com `[Lua]`, e no console Lua do menu principal do jogo. Consulte um deles sempre que um script parecer não ter efeito.

## Eventos do jogo [#game]

### Eventos de jogadores [#player-events]

| Evento | Descrição |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` (argumentos: [Player](player-api#player)) | Chamado quando um jogador remoto entra na instância. |
| `OnPlayerLeft(remotePlayer)` (argumentos: [Player](player-api#player)) | Chamado quando um jogador remoto sai da instância. |

### Eventos de avatares [#avatar-events]

| Evento | Descrição |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` (argumentos: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Chamado quando o avatar do jogador local é carregado. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` (argumentos: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Chamado quando o avatar do jogador local é removido. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` (argumentos: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Chamado quando o avatar de um jogador remoto é carregado. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` (argumentos: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Chamado quando o avatar de um jogador remoto é removido. |

Esses quatro eventos só são disparados para avatares reais. O [Lookalike](/avatars/lookalikes) ou a figura substituta que representa o jogador enquanto o avatar é carregado, ou quando o cliente local o bloqueia ou não consegue carregá-lo, nunca dispara esses eventos. Assim, um avatar que nunca é carregado no cliente local também nunca dispara um evento de carregamento nesse cliente. Antes da versão 2026.6.0, a figura exibida quando um avatar era bloqueado ou falhava no carregamento também disparava esses eventos. Um avatar remoto oculto pela distância ou pelo limite de avatares exibidos ainda conta como carregado até permanecer oculto por 60 segundos (valor padrão). Então o jogo descarrega o avatar e dispara `OnRemotePlayerAvatarClear`. Quando o avatar volta a ser exibido e é carregado novamente, o jogo dispara `OnRemotePlayerAvatarLoaded` outra vez.

Um avatar remoto que aguarda a primeira pose e as configurações de avatar de quem o usa permanece inativo durante essa espera. O jogo só dispara `OnRemotePlayerAvatarLoaded` ao final dela. Se um conjunto completo de parâmetros sincronizados chegar nesse intervalo, o jogo verifica se ele corresponde ao layout do avatar antes de executar o evento e só aplica os parâmetros se houver correspondência. Portanto, o evento não confirma que os parâmetros foram sincronizados.

### Eventos de instância [#instances-events]

| Evento | Descrição |
| --- | --- |
| `OnInstanceConnected()` | Chamado quando o cliente se conecta a uma instância online. |
| `OnInstanceDisconnected()` | Chamado quando o cliente se desconecta de uma instância online. |
| `OnInstanceConnectionLost()` | Chamado quando o cliente perde a conexão com uma instância online. |
| `OnInstanceConnectionRecovered()` | Chamado quando a conexão com a instância é restabelecida. |

### Eventos de objetos colocados na cena [#spawnable-events]

| Evento | Descrição |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)` (argumentos: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Chamado quando um prop é colocado na cena. |
| `OnSpawnableDestroyed(spawnable, spawner)` (argumentos: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Chamado quando um prop é excluído. |

### Eventos de mudança de modo VR [#vr-mode-switch-events]

| Evento | Descrição |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | Chamado no quadro anterior ao início da mudança entre o modo desktop e VR. A mudança ainda pode falhar. |
| `OnPostVRModeSwitch(switchingToXR : bool)` | Chamado no quadro seguinte à conclusão bem-sucedida da mudança. |
| `OnFailedVRModeSwitch(switchingToXR : bool)` | Chamado no quadro seguinte à falha na mudança. |

## Eventos do Unity [#unity]

São as mensagens de `MonoBehaviour` do Unity, encaminhadas ao script com os mesmos nomes.

### Eventos gerais [#general-events]

| Evento | Descrição |
| --- | --- |
| `Awake()` | Chamado uma vez quando a instância do script é carregada. |
| `Start()` | Chamado uma vez antes do primeiro `Update`. |
| `Update()` | Chamado a cada quadro. |
| `FixedUpdate()` | Chamado a cada passo da física. |
| `LateUpdate()` | Chamado a cada quadro após todas as chamadas a `Update`. |
| `OnEnable()` | Chamado quando o componente passa a estar habilitado e ativo. |
| `OnDisable()` | Chamado quando o componente é desabilitado. |
| `OnDestroy()` | Chamado quando o componente é destruído, por exemplo, quando o conteúdo é descarregado. |

:::note
O ChilloutVR define a frequência da física com base na taxa de atualização do headset em VR e na taxa de quadros alvo no modo desktop, entre 30 Hz e 144 Hz. O jogo reduz essa frequência quando os quadros demoram a ser processados. Assim, `FixedUpdate` é executado com frequências diferentes para cada jogador. Multiplique por `UnityEngine.Time.fixedDeltaTime` em vez de assumir um passo constante.
:::

### Eventos com ordem de execução especial [#special-execution-order-events]

| Evento | Descrição |
| --- | --- |
| `OnPostFixedUpdate()` | Funciona como `FixedUpdate()`, mas é executado após todos os outros `FixedUpdate()` do quadro. |
| `OnPostUpdate()` | Funciona como `Update()`, mas é executado após todos os outros `Update()` do quadro. |
| `OnPostLateUpdate()` | Funciona como `LateUpdate()`, mas é executado após todos os outros `LateUpdate()` do quadro. |

### Eventos de colisão [#collision-events]

| Evento | Descrição |
| --- | --- |
| `OnCollisionEnter(collision)` | O collider ou corpo rígido deste objeto entra em contato com outro. |
| `OnCollisionStay(collision)` | Chamado a cada passo da física enquanto o contato permanece. |
| `OnCollisionExit(collision)` | O contato termina. |
| `OnCollisionEnter2D(collision)` | Versão 2D de `OnCollisionEnter`. |
| `OnCollisionStay2D(collision)` | Versão 2D de `OnCollisionStay`. |
| `OnCollisionExit2D(collision)` | Versão 2D de `OnCollisionExit`. |
| `OnControllerColliderHit(hit)` | Indisponível para uso em Lua na build atual do jogo. O jogo não consegue passar os dados da colisão para Lua, por isso a definição dessa função interrompe o script na primeira vez que um `CharacterController` deste objeto atinge um collider. |

### Eventos de gatilho [#trigger-events]

| Evento | Descrição |
| --- | --- |
| `OnTriggerEnter(other)` | Um collider entra neste gatilho. |
| `OnTriggerStay(other)` | Chamado a cada passo da física para cada collider dentro do gatilho. |
| `OnTriggerExit(other)` | Um collider sai deste gatilho. |
| `OnTriggerEnter2D(collision)` | Versão 2D de `OnTriggerEnter`. |
| `OnTriggerStay2D(collision)` | Versão 2D de `OnTriggerStay`. |
| `OnTriggerExit2D(collision)` | Versão 2D de `OnTriggerExit`. |

### Eventos do mouse [#mouse-events]

| Evento | Descrição |
| --- | --- |
| `OnMouseDown()` | O botão do mouse é pressionado com o cursor sobre o collider. |
| `OnMouseDrag()` | O botão do mouse permanece pressionado após o clique no collider. |
| `OnMouseEnter()` | O cursor do mouse entra na área do collider. |
| `OnMouseExit()` | O cursor do mouse sai da área do collider. |
| `OnMouseOver()` | Chamado a cada quadro enquanto o cursor do mouse está sobre o collider. |
| `OnMouseUp()` | O botão do mouse é solto. |
| `OnMouseUpAsButton()` | O botão do mouse é solto sobre o mesmo collider em que foi pressionado. |

### Eventos do aplicativo [#application-events]

| Evento | Descrição |
| --- | --- |
| `OnApplicationQuit()` | Chamado antes de o jogo fechar. |
| `OnApplicationPause(pause)` | O jogo pausa ou retoma a execução. |
| `OnApplicationFocus(focus)` | A janela do jogo ganha ou perde o foco. |

### Eventos do Animator [#animator-events]

| Evento | Descrição |
| --- | --- |
| `OnAnimatorMove()` | Chamado durante o movimento de um `Animator`. |
| `OnAnimatorIK(layerIndex)` | Chamado quando o `Animator` configura a IK. |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | O Animator entra em um estado que contém um comportamento `StateMachineCallbackSender` do CCK que aponta para este script. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | O Animator sai desse estado. |

`StateMachineCallbackSender` localiza o script de destino por um caminho relativo ao Animator. Em avatares remotos e em props que outro jogador colocou na cena, o componente só encaminha o callback quando a opção `localOnly` está desativada.

### Eventos de partículas [#particle-events]

| Evento | Descrição |
| --- | --- |
| `OnParticleCollision(other)` | Uma partícula atinge um collider. |
| `OnParticleSystemStopped()` | Todas as partículas do sistema chegaram ao fim do tempo de vida e nenhuma nova partícula será emitida. |
| `OnParticleTrigger()` | As partículas atendem às condições do módulo de gatilhos. |
| `OnParticleUpdateJobScheduled()` | A tarefa de atualização do sistema de partículas foi agendada. |

### Eventos do Transform [#transform-events]

| Evento | Descrição |
| --- | --- |
| `OnTransformParentChanged()` | Um pai direto ou indireto do transform muda. |
| `OnTransformChildrenChanged()` | A lista de filhos muda. |
| `OnBeforeTransformParentChanged()` | Chamado antes de o pai mudar. |

### Eventos de renderização [#rendering-events]

| Evento | Descrição |
| --- | --- |
| `OnBecameVisible()` | O renderizador se torna visível para alguma câmera. |
| `OnBecameInvisible()` | O renderizador deixa de ser visível para todas as câmeras. |
| `OnWillRenderObject()` | Chamado para cada câmera que renderiza o objeto. |
| `OnRenderObject()` | Chamado depois que uma câmera renderiza a cena. |
| `OnPreCull()` | Chamado antes de uma câmera descartar objetos da cena que não serão renderizados. |
| `OnPreRender()` | Chamado antes de uma câmera renderizar a cena. |
| `OnPostRender()` | Chamado depois que uma câmera termina de renderizar. |
| `OnRenderImage(source, destination)` | Chamado depois que uma câmera termina de renderizar, com as texturas de renderização de origem e destino da câmera. |
| `OnDrawRuntimeGizmos()` | Chamado quando o jogo desenha gizmos em tempo de execução. As chamadas de desenho de [DebugAPI](./debug-api) só funcionam aqui. |

### Eventos do Canvas [#canvas-events]

| Evento | Descrição |
| --- | --- |
| `OnCanvasGroupChanged()` | O `CanvasGroup` muda. |
| `OnRectTransformRemoved()` | O `RectTransform` é removido. |
| `OnRectTransformDimensionsChange()` | O tamanho do `RectTransform` muda. |

### Eventos de juntas [#joint-events]

| Evento | Descrição |
| --- | --- |
| `OnJointBreak(breakForce)` | Uma junta no mesmo GameObject se rompe. |
| `OnJointBreak2D(joint)` | Uma `Joint2D` no mesmo GameObject se rompe. |
