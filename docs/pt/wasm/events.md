---
title: Eventos
description: Eventos do Unity, da física, da renderização e do jogo disponíveis para WasmBehaviour, com a ordem de execução e os eventos que o CVR nunca dispara.
tags: [wasm, events]
source: "WasmScripting.Enums (Assembly-CSharp.dll)"
sourceHash: "144d11c680da"
---

Quando um WasmBehaviour declara um método de instância com o nome de um valor dos enums `UnityEvents` ou `GameEvents`, ele recebe o evento correspondente. Na build, o CCK identifica esses métodos por reflexão, de modo que o script só recebe os eventos que implementa. Seis eventos do Unity têm implementações vazias e nunca são disparados. O CVR também oferece eventos de fim de fase (`PostUpdate`, `PostLateUpdate`, `PostFixedUpdate`), disparados depois que todos os scripts do Unity e do CVR concluem a fase correspondente.

## Detecção de eventos [#how-detection-works]

Durante a build, o CCK percorre os enums com `WasmBuildProcessor.ScanForUnityEvents` e `ScanForGameEvents` para localizar, no script, um método com o nome de cada valor de `UnityEvents` e `GameEvents`.

```csharp
foreach (UnityEvents flag in Enum.GetValues(typeof(UnityEvents))) {
    MethodInfo method = scriptType.GetMethod(flag.ToString(),
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    unityEvents = WasmEventUtils.SetEvent(unityEvents, flag, method != null);
}
```

O trecho acima vem de `WasmBuildProcessor` (`ScanForUnityEvents`, `ScanForGameEvents`). A busca encontra métodos públicos e privados, mas só compara os nomes, uma limitação registrada no código como pendência. Como a busca ignora os tipos dos parâmetros, um método com o nome esperado e uma assinatura diferente pode receber argumentos incompatíveis em tempo de execução. Use as assinaturas exatamente como constam nas tabelas abaixo.

Cada comportamento guarda a máscara de bits dos eventos detectados em `WasmBehaviourInfo.definedEvents`, e os valores de `definedGameEvents` de todos os comportamentos na hierarquia do conteúdo são reunidos em `WasmVMAnchor.definedGameEvents`. Na inicialização da máquina virtual, `WasmVM.InitializeEvents` se inscreve apenas nos delegates de `WasmGameEvents` incluídos no conjunto resultante, e `WasmRuntimeBehaviour` só adiciona componentes `BaseEventForwarder` (`OnAnimatorIKForwarder`, `OnRenderImageForwarder`, ...) para os eventos do Unity que o comportamento implementa. Eventos sem implementação no script não têm custo em tempo de execução.

## Eventos do ciclo de vida do Unity [#unity-lifecycle-events]

| Evento | Assinatura | Observações |
| --- | --- | --- |
| `Awake` | `void Awake()` | Antes de `Start`. |
| `Start` | `void Start()` | Depois que o estado serializado é restaurado. |
| `Update` | `void Update()` | A cada quadro. |
| `LateUpdate` | `void LateUpdate()` | Depois das animações. |
| `FixedUpdate` | `void FixedUpdate()` | Passo da física. No CVR, `Time.fixedDeltaTime` se ajusta à taxa de atualização da tela (30 a 144 Hz). A frequência varia, mas o intervalo entre passos é constante para uma dada taxa. |
| `OnEnable` | `void OnEnable()` | Quando o comportamento é ativado. |
| `OnDisable` | `void OnDisable()` | Quando o comportamento é desativado. |
| `OnDestroy` | `void OnDestroy()` | Antes da destruição. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | Antes de registrar o estado. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | Depois que o estado é restaurado. |

### Eventos de fim de fase [#post-phase-events]

| Evento | Assinatura | Descrição |
| --- | --- | --- |
| `PostUpdate` | `void PostUpdate()` | Roda depois de todas as chamadas de `Update` do Unity e da cena. |
| `PostLateUpdate` | `void PostLateUpdate()` | Roda depois de todas as chamadas de `LateUpdate`, inclusive as de Avatar IK local e Network IK. É o melhor ponto para ler a pose final de um jogador. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | Roda depois de todas as chamadas de `FixedUpdate`. |

Com esses eventos do CVR, o script WASM pode agir depois que as demais operações da fase terminam. A seção [Ordem de execução](#execution-order) explica o que muda com cenas aditivas.

## Eventos de física [#physics-events]

| Evento | Assinatura | Observações |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | Gatilho 3D. `other` é o collider que entrou. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | A cada quadro enquanto estiver dentro. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | |
| `OnTriggerEnter2D` | `void OnTriggerEnter2D(Collider2D other)` | Variante 2D. |
| `OnTriggerStay2D` | `void OnTriggerStay2D(Collider2D other)` | |
| `OnTriggerExit2D` | `void OnTriggerExit2D(Collider2D other)` | |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision c)` | Contato entre colliders sólidos em 3D. |
| `OnCollisionStay` | `void OnCollisionStay(Collision c)` | |
| `OnCollisionExit` | `void OnCollisionExit(Collision c)` | |
| `OnCollisionEnter2D` | `void OnCollisionEnter2D(Collision2D c)` | Variante 2D. |
| `OnCollisionStay2D` | `void OnCollisionStay2D(Collision2D c)` | |
| `OnCollisionExit2D` | `void OnCollisionExit2D(Collision2D c)` | |
| `OnParticleTrigger` | `void OnParticleTrigger()` | |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | Controlador de personagem. |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | |

## Eventos de renderização [#rendering-events]

| Evento | Assinatura |
| --- | --- |
| `OnBecameVisible` | `void OnBecameVisible()` |
| `OnBecameInvisible` | `void OnBecameInvisible()` |
| `OnPreCull` | `void OnPreCull()` |
| `OnPreRender` | `void OnPreRender()` |
| `OnPostRender` | `void OnPostRender()` |
| `OnRenderObject` | `void OnRenderObject()` |
| `OnWillRenderObject` | `void OnWillRenderObject()` |
| `OnRenderImage` | `void OnRenderImage(RenderTexture src, RenderTexture dst)` |

## Eventos do mouse [#mouse-events]

| Evento | Assinatura |
| --- | --- |
| `OnMouseEnter` | `void OnMouseEnter()` |
| `OnMouseOver` | `void OnMouseOver()` |
| `OnMouseExit` | `void OnMouseExit()` |
| `OnMouseDown` | `void OnMouseDown()` |
| `OnMouseUp` | `void OnMouseUp()` |
| `OnMouseUpAsButton` | `void OnMouseUpAsButton()` |
| `OnMouseDrag` | `void OnMouseDrag()` |

Embora o CCK reconheça esses nomes, a build atual do jogo não dispara os eventos de mouse em nenhum tipo de conteúdo, seja no modo desktop ou em VR. O Unity entrega mensagens `OnMouse*` apenas a componentes que as implementam, e o `WasmScripting.WasmRuntimeBehaviour` do jogo (em `Assembly-CSharp.dll`) não implementa essas mensagens nem dispõe de componentes que as encaminhem. Para tratar cliques, leia `CVRInput.InteractRight` e `CVRInput.GripRight` e lance um raio a partir do ponto de vista, conforme o [Guia de scripts para props](prop-scripting.md#raycasting-from-a-prop). Outra opção é usar um `CVRInteractable` ou um `Button` da interface para chamar um método com `[ExternallyVisible]`, conforme a página [Redirecionamento de eventos do Unity](unity-events-rewiring.md).

## Eventos de animação, áudio e transform [#animation-audio-and-transform-events]

| Evento | Assinatura |
| --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` |

## Eventos de jogadores [#player-events]

Os eventos de gatilho e colisão são disparados quando qualquer jogador atravessa um gatilho ou colide com um objeto na hierarquia do conteúdo do script. Como o único argumento identifica o jogador, o evento não indica qual gatilho ou collider participou da interação. Para obter essa informação, use o `OnTriggerEnter(Collider)` do Unity no GameObject do gatilho em questão e filtre os colliders para aceitar apenas os de jogadores.

| Evento | Assinatura |
| --- | --- |
| `OnPlayerJoined` | `void OnPlayerJoined(Player player)` |
| `OnPlayerLeft` | `void OnPlayerLeft(Player player)` |
| `OnPlayerRespawned` | `void OnPlayerRespawned(Player player)` |
| `OnPlayerTriggerEnter` | `void OnPlayerTriggerEnter(Player player)` |
| `OnPlayerTriggerStay` | `void OnPlayerTriggerStay(Player player)` |
| `OnPlayerTriggerExit` | `void OnPlayerTriggerExit(Player player)` |
| `OnPlayerCollisionEnter` | `void OnPlayerCollisionEnter(Player player)` |
| `OnPlayerCollisionStay` | `void OnPlayerCollisionStay(Player player)` |
| `OnPlayerCollisionExit` | `void OnPlayerCollisionExit(Player player)` |

## Eventos de props [#prop-events]

Os eventos de props recebem o identificador interno `Prop` e o `Collider` ou `Collision` do Unity, o que permite distinguir qual gatilho disparou o evento quando um prop atravessa vários gatilhos no mesmo conteúdo.

| Evento | Assinatura |
| --- | --- |
| `OnPropSpawned` | `void OnPropSpawned(Prop prop)` |
| `OnPropDespawned` | `void OnPropDespawned(Prop prop)` |
| `OnPropTriggerEnter` | `void OnPropTriggerEnter(Prop prop, Collider other)` |
| `OnPropTriggerStay` | `void OnPropTriggerStay(Prop prop, Collider other)` |
| `OnPropTriggerExit` | `void OnPropTriggerExit(Prop prop, Collider other)` |
| `OnPropCollisionEnter` | `void OnPropCollisionEnter(Prop prop, Collision c)` |
| `OnPropCollisionStay` | `void OnPropCollisionStay(Prop prop, Collision c)` |
| `OnPropCollisionExit` | `void OnPropCollisionExit(Prop prop, Collision c)` |

## Eventos de portais [#portal-events]

| Evento | Assinatura |
| --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` |

## Eventos de rede [#networking-events]

| Evento | Assinatura | Observações |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | Dispara quando uma atualização de informações do servidor do jogo indica uma troca de proprietário (`GSInfoHandler.OnGSInfoUpdate`). O host o dispara por `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)`. O evento só dispara quando há uma troca. Na build atual do jogo, `Networking.GetInstanceOwner()` não retorna um jogador válido, então o script só consegue identificar o proprietário depois da primeira troca. Para escolher ou transferir autoridade, use o padrão do menor ID de rede descrito em [Rede](networking.md#authority-patterns). |
| `OnInputReady` | `void OnInputReady()` | Dispara a cada quadro de entrada. O host o dispara por `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)`. Antes disso, o host copia a `CVRInputStruct` atual para a memória do módulo. O jogo só lê de volta os valores substituídos com `CVRInput.Set*` dentro desse evento quando a chamada vem da máquina virtual do mundo. Veja [CVRInput](api/cvr-input.md). |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` | Dispara apenas nas máquinas virtuais de mundos (`gameObject.scene.buildIndex == -1`). O host o dispara por `CVR_WorldPermissions_OnWorldPermissionsChanged(marshalStructPtr)`, com um único argumento, enquanto os demais usam uma lista de comportamentos. O módulo encaminha o evento a cada comportamento que define o método. |

Inscreva o script em `OnReceiveMessage` para receber as mensagens, pois o CCK não detecta esse evento pela busca por nome.

```csharp
void Start()
{
    Networking.OnReceiveMessage += HandleNetMessage;
}

void OnDestroy()
{
    Networking.OnReceiveMessage -= HandleNetMessage;
}

private void HandleNetMessage(Player sender, Span<byte> message)
{
    // parse and act
}
```

Ao receber uma mensagem, o host entrega os dados à função exportada pelo módulo `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` (`WasmVM.CallOnReceiveMessage`), e o adaptador chama o delegate do exemplo. A página [Rede](networking.md) descreve o restante do processo.

## Eventos bloqueados explicitamente [#explicitly-disallowed-events]

Os métodos `OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` e `OnApplicationPause(bool)` têm implementações vazias em `WasmScripting.WasmBehaviour`, dentro de `#if !CVR_SCRIPTING_ENVIRONMENT`. Esses métodos compilam no Unity, mas defini-los no script não produz efeito porque os eventos nunca são disparados em tempo de execução. Para reagir às mudanças no ciclo de vida, use `OnEnable`, `OnDisable` e `OnDestroy`.

## Ordem de execução [#execution-order]

### `[DefaultExecutionOrder]` [#defaultexecutionorder]

O atributo não altera a ordem dos scripts em relação ao Unity ou aos demais sistemas do CVR. A cada fase de atualização e a cada evento de jogo que abrange toda a máquina virtual, o host faz uma única chamada com os identificadores internos de todos os comportamentos ativos, obtidos de um conjunto sem ordem definida. Dentro da mesma máquina virtual, cabe ao ambiente de execução do módulo determinar em que ordem os comportamentos são executados. O código desse ambiente não faz parte das fontes de referência. Quando a lógica exigir que um comportamento seja executado antes de outro, faça o primeiro chamar o segundo diretamente.

### Eventos de fim de fase e cenas aditivas [#post-phase-events-and-additive-scenes]

O Unity aplica a ordem de execução a cada cena. Com o carregamento aditivo, cada cena conclui a fase antes que a cena seguinte inicie a mesma fase.

| Ordem | Cena | O que roda |
| --- | --- | --- |
| 1 | Cena do mundo (ativa) | `FixedUpdate`, depois `Update`, depois `LateUpdate` |
| 2 | Cena de avatares remotos, props e portais (aditiva) | `FixedUpdate`, depois `Update`, depois `LateUpdate` |
| 3 | Avatar local e `CVRFrameDriver` | `FixedUpdate` dispara `PostFixedUpdate` para todos os inscritos (na ordem de inscrição), `Update` dispara `PostUpdate` e `LateUpdate` dispara `PostLateUpdate` |

Para ler a pose final de um jogador, use `PostLateUpdate`, o único ponto em que tanto o Avatar IK local quanto o Network IK já foram aplicados. Os eventos de fim de fase também são adequados para atualizar um estado compartilhado que outra cena lerá no quadro seguinte.

A maioria dos scripts pode ignorar essa ordem. Quando a lógica depender da sequência de execução, consulte também a [documentação do Unity sobre ordem de execução](https://docs.unity3d.com/Manual/ExecutionOrder.html).

## Eventos de script acionados por UnityEvent na interface [#script-defined-events-reachable-from-unityevent-ui-bindings]

Qualquer método público de um `WasmBehaviour` pode receber uma chamada persistente de um `UnityEvent`, como `Button.onClick` ou `Slider.onValueChanged`. Durante a build, o CCK redireciona a chamada para `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`, que aciona uma função exportada do tipo `scripting_call_trigger_script_event*`. A página [Redirecionamento de eventos do Unity](unity-events-rewiring.md) detalha o processo. Os tipos de argumento aceitos estão na tabela abaixo.

| Tipo | Método de escrita | Disparo |
| --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject("Method")` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt("Method")` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat("Method")` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString("Method")` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool("Method")` |

O CCK redireciona chamadas persistentes sem argumento para `TriggerScriptEvent("Method")`.

## Código de referência [#source]

| Fonte | Conteúdo |
| --- | --- |
| `UnityEvents` | Enum de tipo long com 47 sinalizadores e o atributo `[Flags]`, com um bit por evento do Unity. |
| `GameEvents` | Enum de tipo long com 22 sinalizadores e o atributo `[Flags]`, com um bit por evento de jogo do CVR. |
| `ScriptEvent` | Enum de tipo `int` sem sinalizadores. Contém os valores passados a `scripting_call_event`. Os eventos do Unity ocupam os IDs de 0 a 49 e os eventos de jogo, de 200 a 221. |
| `WasmRuntimeBehaviour` | Callbacks de `MonoBehaviour` do Unity que encaminham eventos à máquina virtual. |
| `WasmVM` | `InitializeEvents`, métodos `Call*` por evento, `CallGlobalOnPlayerEvent`, `CallOnReceiveMessage`, `CallOnWorldPermissionsChanged`. |

No motor do jogo, as classes `*Forwarder` de `WasmScripting.Proxies` encaminham nove eventos do Unity (`OnAnimatorIK`, `OnAnimatorMove`, `OnAudioFilterRead`, `OnCollisionStay`, `OnParticleCollision`, `OnRenderImage`, `OnRenderObject`, `OnTriggerStay`, `OnWillRenderObject`). O `WasmRuntimeBehaviour` adiciona esses componentes quando necessário.

## Tópicos relacionados [#related]

A página [Ciclo de vida em tempo de execução](runtime-lifecycle.md) indica onde a máquina virtual procura a função exportada de cada evento, e [Permissões](permissions.md) explica por que uma chamada a um binding dentro de qualquer evento pode lançar `WasmAccessDeniedException`. A página [Redirecionamento de eventos do Unity](unity-events-rewiring.md) descreve como vincular elementos da interface a métodos do script, e [Desempenho](performance.md) aborda o custo das chamadas feitas no corpo dos manipuladores de eventos.
