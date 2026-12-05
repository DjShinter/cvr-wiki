---
title: Eventos
description: Os eventos do Unity, da física, da renderização e do jogo que um WasmBehaviour pode tratar, os eventos que nunca disparam e a ordem de execução.
tags: [wasm, events]
source: "WasmScripting.Enums (Assembly-CSharp.dll)"
sourceHash: "144d11c680da"
---

Um WasmBehaviour recebe um evento quando tem um método de instância com o mesmo nome de um valor dos enums `UnityEvents` ou `GameEvents`. Na build, o CCK encontra esses métodos por reflexão e só encaminha ao seu script os eventos que você definiu. Seis eventos do Unity têm implementação vazia e nunca disparam. O CVR acrescenta eventos de fim de fase (`PostUpdate`, `PostLateUpdate`, `PostFixedUpdate`), que rodam depois que todos os scripts do Unity e do CVR terminam a fase correspondente.

## Como funciona a detecção

Ao gerar a build, o CCK usa `WasmBuildProcessor.ScanForUnityEvents` e `ScanForGameEvents` para percorrer os enums `UnityEvents` e `GameEvents` e procurar um método com cada nome.

```csharp
foreach (UnityEvents flag in Enum.GetValues(typeof(UnityEvents))) {
    MethodInfo method = scriptType.GetMethod(flag.ToString(),
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    unityEvents = WasmEventUtils.SetEvent(unityEvents, flag, method != null);
}
```

Esse trecho vem de `WasmBuildProcessor` (`ScanForUnityEvents`, `ScanForGameEvents`). A busca compara só o nome, o que o código marca como uma pendência. Tanto métodos públicos quanto privados são detectados, mas a busca ignora os tipos dos parâmetros. Assim, um método com o nome certo e os parâmetros errados pode receber argumentos incompatíveis em tempo de execução. Use as assinaturas abaixo exatamente como aparecem.

A máscara de bits dos eventos detectados fica em `WasmBehaviourInfo.definedEvents` de cada comportamento. A união dos valores de `definedGameEvents` de todos os comportamentos na hierarquia do conteúdo fica em `WasmVMAnchor.definedGameEvents`. Na inicialização da máquina virtual, `WasmVM.InitializeEvents` se inscreve apenas nos delegates de `WasmGameEvents` presentes nessa união. `WasmRuntimeBehaviour` só adiciona componentes `BaseEventForwarder` (`OnAnimatorIKForwarder`, `OnRenderImageForwarder`, ...) para os eventos do Unity que o comportamento implementa. Os eventos que você deixa de implementar não têm custo em tempo de execução.

## Eventos do ciclo de vida do Unity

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

### Eventos de fim de fase

| Evento | Assinatura | Descrição |
| --- | --- | --- |
| `PostUpdate` | `void PostUpdate()` | Roda depois de todas as chamadas de `Update` do Unity e da cena. |
| `PostLateUpdate` | `void PostLateUpdate()` | Roda depois de todas as chamadas de `LateUpdate`, inclusive as de Avatar IK local e Network IK. É o melhor ponto para ler a pose final de um jogador. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | Roda depois de todas as chamadas de `FixedUpdate`. |

O CVR acrescenta esses eventos para que um script WASM possa rodar depois de tudo que ocorre na fase. Para a particularidade das cenas aditivas, veja [Ordem de execução](#execution-order).

## Eventos de física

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

## Eventos de renderização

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

## Eventos do mouse

| Evento | Assinatura |
| --- | --- |
| `OnMouseEnter` | `void OnMouseEnter()` |
| `OnMouseOver` | `void OnMouseOver()` |
| `OnMouseExit` | `void OnMouseExit()` |
| `OnMouseDown` | `void OnMouseDown()` |
| `OnMouseUp` | `void OnMouseUp()` |
| `OnMouseUpAsButton` | `void OnMouseUpAsButton()` |
| `OnMouseDrag` | `void OnMouseDrag()` |

O CCK reconhece esses nomes, mas a build atual do jogo nunca dispara esses eventos, seja no modo desktop ou em VR, em qualquer tipo de conteúdo. O Unity só entrega mensagens `OnMouse*` a um componente que as implementa. O `WasmScripting.WasmRuntimeBehaviour` do jogo (em `Assembly-CSharp.dll`) não implementa nem encaminha nenhuma delas. Para tratar cliques, leia `CVRInput.InteractRight` e `CVRInput.GripRight` e lance um raio a partir do ponto de vista (o [Guia de scripts para props](prop-scripting.md#raycasting-from-a-prop) mostra como). Você também pode usar um `CVRInteractable` ou um `Button` da interface que chame um método `[ExternallyVisible]` (veja [Redirecionamento de eventos do Unity](unity-events-rewiring.md)).

## Eventos de animação, áudio e transform

| Evento | Assinatura |
| --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` |

## Eventos de jogadores

Esses eventos disparam quando qualquer jogador atravessa um gatilho ou colide com um objeto na hierarquia do conteúdo do script. Eles recebem um único argumento, sem identificar o gatilho ou collider envolvido. Se você precisar dessa informação, use o `OnTriggerEnter(Collider)` do Unity no GameObject do gatilho em questão e filtre ali os colliders de jogador.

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

## Eventos de props

Os eventos de props passam tanto o identificador interno `Prop` quanto o `Collider` ou `Collision` do Unity. Assim, se um prop passar por vários gatilhos no seu conteúdo, você consegue saber qual deles disparou o evento.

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

## Eventos de portais

| Evento | Assinatura |
| --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` |

## Eventos de rede

| Evento | Assinatura | Observações |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | Dispara quando uma atualização de informações do servidor do jogo indica uma troca de proprietário (`GSInfoHandler.OnGSInfoUpdate`). O host o dispara por `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)`. O evento só dispara quando há uma troca. Na build atual do jogo, `Networking.GetInstanceOwner()` não retorna um jogador válido, então o script só consegue identificar o proprietário depois da primeira troca. Para escolher ou transferir autoridade, use o padrão do menor ID de rede descrito em [Rede](networking.md#authority-patterns). |
| `OnInputReady` | `void OnInputReady()` | Dispara a cada quadro de entrada. O host o dispara por `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)`. Antes disso, o host copia a `CVRInputStruct` atual para a memória do módulo. O jogo só lê de volta os valores substituídos com `CVRInput.Set*` dentro desse evento quando a chamada vem da máquina virtual do mundo. Veja [CVRInput](api/cvr-input.md). |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` | Dispara apenas nas máquinas virtuais de mundos (`gameObject.scene.buildIndex == -1`). O host o dispara por `CVR_WorldPermissions_OnWorldPermissionsChanged(marshalStructPtr)`, com um único argumento, enquanto os demais usam uma lista de comportamentos. O módulo encaminha o evento a cada comportamento que define o método. |

Para receber `OnReceiveMessage`, você precisa se inscrever no evento. A busca por nome ignora esse método.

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

O host passa os pacotes de dados recebidos para a função exportada pelo módulo `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` (`WasmVM.CallOnReceiveMessage`). O adaptador então chama o delegate acima. Veja os demais detalhes em [Rede](networking.md).

## Eventos bloqueados explicitamente

`OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` e `OnApplicationPause(bool)` têm implementações vazias em `WasmScripting.WasmBehaviour`, dentro de `#if !CVR_SCRIPTING_ENVIRONMENT`. Eles compilam no Unity, mas nunca disparam em tempo de execução, então defini-los não tem efeito. Use `OnEnable`, `OnDisable` e `OnDestroy` para reagir ao ciclo de vida.

## Ordem de execução

### `[DefaultExecutionOrder]`

O atributo não altera quando seus scripts rodam em relação ao Unity ou a outros sistemas do CVR. Para cada fase de atualização e para cada evento de jogo que abrange toda a máquina virtual, o host faz uma só chamada com os identificadores internos de todos os comportamentos ativos, extraídos de um conjunto sem ordem definida. Assim, dentro de uma mesma máquina virtual, a ordem entre comportamentos fica a cargo do ambiente de execução do módulo, cujo código não faz parte das fontes de referência. Se um comportamento precisa rodar antes de outro, faça o primeiro chamar o segundo diretamente.

### Eventos de fim de fase e cenas aditivas

O Unity aplica a ordem de execução por cena. Quando as cenas são carregadas de forma aditiva, cada uma conclui a fase antes que a próxima comece.

| Ordem | Cena | O que roda |
| --- | --- | --- |
| 1 | Cena do mundo (ativa) | `FixedUpdate`, depois `Update`, depois `LateUpdate` |
| 2 | Cena de avatares remotos, props e portais (aditiva) | `FixedUpdate`, depois `Update`, depois `LateUpdate` |
| 3 | Avatar local e `CVRFrameDriver` | `FixedUpdate` dispara `PostFixedUpdate` para todos os inscritos (na ordem de inscrição), `Update` dispara `PostUpdate` e `LateUpdate` dispara `PostLateUpdate` |

Se você precisa ler a pose final de um jogador, use `PostLateUpdate`, o único ponto em que tanto o Avatar IK local quanto o Network IK já foram aplicados. Use também os eventos de fim de fase para gravar um estado compartilhado que outra cena vai ler no próximo quadro.

A maioria dos scripts não precisa levar essa ordem em conta. Se o seu precisar, consulte também a [documentação do Unity sobre ordem de execução](https://docs.unity3d.com/Manual/ExecutionOrder.html).

## Eventos do script acionados pela interface com UnityEvent

Qualquer método público de um `WasmBehaviour` pode ser alvo de uma chamada persistente de um `UnityEvent` do Unity, como `Button.onClick` ou `Slider.onValueChanged`. Durante a build, a chamada persistente é redirecionada para `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`, que chama uma função exportada do tipo `scripting_call_trigger_script_event*` (veja os detalhes em [Redirecionamento de eventos do Unity](unity-events-rewiring.md)). A tabela mostra os tipos de argumento aceitos.

| Tipo | Método de escrita | Disparo |
| --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject("Method")` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt("Method")` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat("Method")` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString("Method")` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool("Method")` |

Uma chamada persistente sem argumento vira `TriggerScriptEvent("Method")`.

## Código de referência

| Fonte | Conteúdo |
| --- | --- |
| `UnityEvents` | Enum de tipo long com 47 sinalizadores e o atributo `[Flags]`, com um bit por evento do Unity. |
| `GameEvents` | Enum de tipo long com 22 sinalizadores e o atributo `[Flags]`, com um bit por evento de jogo do CVR. |
| `ScriptEvent` | Enum de tipo `int` sem sinalizadores. Contém os valores passados a `scripting_call_event`. Os eventos do Unity ocupam os IDs de 0 a 49 e os eventos de jogo, de 200 a 221. |
| `WasmRuntimeBehaviour` | Callbacks de `MonoBehaviour` do Unity que encaminham eventos à máquina virtual. |
| `WasmVM` | `InitializeEvents`, métodos `Call*` por evento, `CallGlobalOnPlayerEvent`, `CallOnReceiveMessage`, `CallOnWorldPermissionsChanged`. |

As classes `*Forwarder` de `WasmScripting.Proxies` encaminham nove eventos do Unity a partir do motor do jogo (`OnAnimatorIK`, `OnAnimatorMove`, `OnAudioFilterRead`, `OnCollisionStay`, `OnParticleCollision`, `OnRenderImage`, `OnRenderObject`, `OnTriggerStay`, `OnWillRenderObject`). O `WasmRuntimeBehaviour` adiciona esses componentes conforme a necessidade.

## Veja também

[Ciclo de vida em tempo de execução](runtime-lifecycle.md) mostra onde a máquina virtual procura a função exportada de cada evento. [Permissões](permissions.md) explica por que uma chamada a um binding dentro de qualquer evento pode lançar `WasmAccessDeniedException`. Para ligar elementos da interface a métodos do script, veja [Redirecionamento de eventos do Unity](unity-events-rewiring.md). Para saber o custo das chamadas feitas dentro dos eventos, veja [Desempenho](performance.md).
