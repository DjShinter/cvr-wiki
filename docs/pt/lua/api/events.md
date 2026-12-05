---
title: "Eventos"
description: "Callbacks Lua que recebem eventos do MonoBehaviour do Unity e eventos do jogo no CVR."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "e488b9d20509"
---

Para tratar um evento, defina uma função global com o nome dele. O jogo chama essa função quando o evento ocorre. Os eventos do jogo envolvem jogadores, avatares, conexão com a instância, props e mudanças de modo VR. Já os eventos do Unity chegam pelo componente `CVRLuaClientBehaviour` e só disparam enquanto ele estiver ativo e habilitado.

As funções de evento precisam ser globais. Outro script não pode chamá-las por `CallGlobalFunction`.

## Jogo

### Eventos de jogadores

| Evento | Descrição |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` <br>(Argumentos: [Player](player-api#player)) | Chamado quando um jogador remoto entra na instância. |
| `OnPlayerLeft(remotePlayer)` <br>(Argumentos: [Player](player-api#player)) | Chamado quando um jogador remoto sai da instância. |

### Eventos de avatares

| Evento | Descrição |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` <br>(Argumentos: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Chamado quando o avatar do jogador local é carregado. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` <br>(Argumentos: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Chamado quando o avatar do jogador local é removido. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` <br>(Argumentos: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Chamado quando o avatar de um jogador remoto é carregado. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` <br>(Argumentos: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Chamado quando o avatar de um jogador remoto é removido. |

:::note[Coming in public-nightly]
Desde a build 27128313 (2026-12-03), um avatar remoto fica inativo enquanto o jogo aguarda a primeira pose e as configurações de avatar de quem o usa. O evento `OnRemotePlayerAvatarLoaded` só dispara quando essa espera termina. Se um conjunto completo de parâmetros sincronizados chegar durante a espera, o jogo verifica se ele corresponde ao layout do avatar antes de disparar o evento. O jogo só aplica os parâmetros se o layout for compatível, então o evento por si só não confirma que eles foram sincronizados.
:::

### Eventos de instância

| Evento | Descrição |
| --- | --- |
| `OnInstanceConnected()` | Chamado quando você se conecta a uma instância online. |
| `OnInstanceDisconnected()` | Chamado quando você se desconecta de uma instância online. |
| `OnInstanceConnectionLost()` | Chamado quando você perde a conexão com uma instância online. |
| `OnInstanceConnectionRecovered()` | Chamado quando a conexão com a instância é restabelecida. |

### Eventos de objetos colocados na cena

| Evento | Descrição |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)` <br>(Argumentos: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Chamado quando um objeto é colocado na cena. |
| `OnSpawnableDestroyed(spawnable, spawner)` <br>(Argumentos: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Chamado quando esse objeto é excluído. |

### Eventos de mudança de modo VR

| Evento | Descrição |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | Chamado no quadro anterior à inicialização dos carregadores de XR. A mudança ainda pode falhar. |
| `OnPostVRModeSwitch(switchingToXR: bool)` | Chamado no quadro seguinte à inicialização dos carregadores de XR, quando a mudança ocorre com sucesso. |
| `OnFailedVRModeSwitch(switchingToXR: bool)` | Chamado no quadro seguinte à falha na mudança. |

## Unity

O componente encaminha a maior parte dos eventos de MonoBehaviour do Unity para o seu script Lua. Para tratá-los, defina funções com os nomes abaixo.

### Eventos gerais

| Evento | Descrição |
| --- | --- |
| `Awake()` | Chamado durante o carregamento de uma instância habilitada do script. |
| `Start()` | Chamado no quadro em que o script é habilitado, antes da primeira chamada aos métodos `Update`. |
| `Update()` | Chamado a cada quadro enquanto o script estiver habilitado. |
| `FixedUpdate()` | Chamado para os cálculos de física. |
| `LateUpdate()` | Chamado a cada quadro enquanto o script estiver habilitado. |
| `OnEnable()` | Chamado quando o objeto passa a estar habilitado e ativo. |
| `OnDisable()` | Chamado quando o script é desabilitado. |
| `OnDestroy()` | Chamado quando o script é destruído. |

:::note
O ChilloutVR define `UnityEngine.Time.fixedDeltaTime` com base na taxa de atualização alvo. No OpenXR, usa a taxa de atualização do headset. Nos demais casos, usa a taxa de quadros alvo. A taxa usada no cálculo fica entre 30 Hz e 144 Hz, então a frequência das atualizações da física depende da configuração do jogador.
:::

### Eventos com ordem de execução especial

| Evento | Descrição |
| --- | --- |
| `OnPostFixedUpdate()` | Funciona como `FixedUpdate()` e roda depois de todos os outros eventos `FixedUpdate()` do Unity na ordem de execução. |
| `OnPostUpdate()` | Funciona como `Update()` e roda depois de todos os outros eventos `Update()` do Unity na ordem de execução. |
| `OnPostLateUpdate()` | Funciona como `LateUpdate()` e roda depois de todos os outros eventos `LateUpdate()` do Unity na ordem de execução. |

### Eventos de colisão

| Evento | Descrição |
| --- | --- |
| `OnCollisionEnter(collision)` | Chamado quando o collider ou corpo rígido deste objeto começa a tocar outro collider ou corpo rígido. |
| `OnCollisionStay(collision)` | Chamado uma vez por quadro para cada collider ou corpo rígido em contato com outro collider ou corpo rígido. |
| `OnCollisionExit(collision)` | Chamado quando o collider ou corpo rígido deste objeto deixa de tocar outro collider ou corpo rígido. |
| `OnCollisionEnter2D(collision)` | Chamado quando outro collider entra em contato com o collider deste objeto (apenas na física 2D). |
| `OnCollisionStay2D(collision)` | Chamado a cada quadro em que o collider de outro objeto está em contato com o collider deste objeto (apenas na física 2D). |
| `OnCollisionExit2D(collision)` | Chamado quando o collider de outro objeto deixa de tocar o collider deste objeto (apenas na física 2D). |
| `OnControllerColliderHit(hit)` | Chamado quando um `CharacterController` neste objeto atinge um collider enquanto se move. |

### Eventos de gatilho

| Evento | Descrição |
| --- | --- |
| `OnTriggerEnter(other)` | Chamado quando um GameObject colide com outro GameObject. |
| `OnTriggerStay(other)` | Chamado uma vez por atualização da física para cada collider que está tocando o gatilho. |
| `OnTriggerExit(other)` | Chamado quando o outro collider deixa de tocar o gatilho. |
| `OnTriggerEnter2D(collision)` | Chamado quando outro objeto entra em um collider deste objeto configurado como gatilho (apenas na física 2D). |
| `OnTriggerStay2D(collision)` | Chamado a cada quadro em que outro objeto está dentro de um collider deste objeto configurado como gatilho (apenas na física 2D). |
| `OnTriggerExit2D(collision)` | Chamado quando outro objeto sai de um collider deste objeto configurado como gatilho (apenas na física 2D). |

### Eventos do mouse

| Evento | Descrição |
| --- | --- |
| `OnMouseDown()` | Chamado quando você pressiona o botão do mouse com o cursor sobre o Collider. |
| `OnMouseDrag()` | Chamado quando você clica em um Collider e mantém o botão do mouse pressionado. |
| `OnMouseEnter()` | Chamado quando o cursor do mouse entra na área do Collider. |
| `OnMouseExit()` | Chamado quando o cursor do mouse sai da área do Collider. |
| `OnMouseOver()` | Chamado a cada quadro enquanto o cursor do mouse está sobre o Collider. |
| `OnMouseUp()` | Chamado quando você solta o botão do mouse. |
| `OnMouseUpAsButton()` | Chamado quando você solta o botão do mouse sobre o mesmo Collider em que pressionou o botão. |

### Eventos do aplicativo

| Evento | Descrição |
| --- | --- |
| `OnApplicationQuit()` | Chamado antes de o aplicativo fechar. |
| `OnApplicationPause(pause)` | Chamado quando o aplicativo pausa ao perder o foco ou retoma a execução ao recuperá-lo. |
| `OnApplicationFocus(focus)` | Chamado quando o player do Unity ganha ou perde o foco. |

### Eventos do Animator

| Evento | Descrição |
| --- | --- |
| `OnAnimatorMove()` | Chamado durante o movimento de um `Animator`. |
| `OnAnimatorIK(layerIndex)` | Chamado para configurar a cinemática inversa (IK) da animação. |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | Chamado ao entrar em um estado do Animator que contém um comportamento `StateMachineCallbackSender` do CCK, quando ele aponta para este script. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | Chamado ao sair desse estado. |

`StateMachineCallbackSender` encontra o script de destino por um caminho relativo ao Animator. Em avatares remotos e em props que outra pessoa colocou na cena, ele só encaminha o callback quando a opção `localOnly` está desativada.

### Eventos de partículas

| Evento | Descrição |
| --- | --- |
| `OnParticleCollision(other)` | Chamado quando uma partícula atinge um Collider. |
| `OnParticleSystemStopped()` | Chamado quando todas as partículas do sistema chegaram ao fim da vida útil e nenhuma nova partícula será emitida. |
| `OnParticleTrigger()` | Chamado quando alguma partícula de um Particle System atende às condições do módulo Triggers. |
| `OnParticleUpdateJobScheduled()` | Chamado quando o Unity agenda a tarefa de atualização interna de um Particle System. |

### Eventos do Transform

| Evento | Descrição |
| --- | --- |
| `OnTransformParentChanged()` | Chamado quando um pai direto ou indireto do transform muda. |
| `OnTransformChildrenChanged()` | Chamado quando a lista de filhos do transform muda. |
| `OnBeforeTransformParentChanged()` | Chamado antes de o pai do transform mudar. |

### Eventos de renderização

| Evento | Descrição |
| --- | --- |
| `OnBecameVisible()` | Chamado quando o renderizador se torna visível para alguma câmera. |
| `OnBecameInvisible()` | Chamado quando o renderizador deixa de ser visível para todas as câmeras. |
| `OnWillRenderObject()` | Chamado para cada câmera se o objeto estiver visível e estiver fora da interface. |
| `OnRenderObject()` | Chamado depois que a câmera renderiza a cena. |
| `OnPreCull()` | Chamado antes de uma câmera descartar os objetos da cena que ficam fora da renderização. |
| `OnPreRender()` | Chamado antes de uma câmera renderizar a cena. |
| `OnPostRender()` | Chamado depois que uma câmera termina de renderizar a cena. |
| `OnRenderImage(source, destination)` | Chamado depois que uma câmera termina de renderizar. Permite alterar a imagem final da Camera. |
| `OnDrawRuntimeGizmos()` | Chamado quando o jogo desenha gizmos em tempo de execução. As chamadas de desenho de [DebugAPI](./debug-api) só funcionam aqui. |

### Eventos do Canvas

| Evento | Descrição |
| --- | --- |
| `OnCanvasGroupChanged()` | Chamado quando o CanvasGroup muda. |
| `OnRectTransformRemoved()` | Chamado quando o RectTransform é removido. |
| `OnRectTransformDimensionsChange()` | Chamado quando as dimensões do RectTransform mudam. |

### Eventos de juntas

| Evento | Descrição |
| --- | --- |
| `OnJointBreak(breakForce)` | Chamado quando uma junta no mesmo GameObject se rompe. |
| `OnJointBreak2D(joint)` | Chamado quando uma `Joint2D` no mesmo GameObject se rompe. |
