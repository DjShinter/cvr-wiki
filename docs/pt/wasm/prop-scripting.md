---
title: "Guia de scripts para props"
description: "Quais chamadas um script WASM de prop pode fazer no CVR e como mirar pela visão do jogador, ler cliques, lançar raios, executar lógica só no cliente do proprietário e sincronizar o estado."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "3d8b09ce8629"
---

Scripts de props usam o linker de props, que disponibiliza consultas de física, `Camera.main`, `Player.GetViewPoint()`, `CVR.CVRInput` e `Networking`. A entrada costuma causar confusão. Leituras de `UnityEngine.Input` retornam `0` ou `false` sem indicar erro, e o jogo nunca envia eventos `OnMouse*` aos scripts. Para mirar, use `Camera.main` e recorra a `GetViewPoint()` se a câmera estiver indisponível. Leia os cliques por `CVRInput.InteractRight` (botão esquerdo do mouse no modo desktop) e `CVRInput.GripRight` (botão direito). Só trate a entrada se `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

O conteúdo desta página foi verificado na build atual do jogo (public-scripting 2026-11-28, build 27001621) e no CCK 4.0.3-Preview.2-WASM (módulo WASM 0.0.86). Scripts de avatar usam o mesmo linker de props, então a coluna de chamadas exclusivas de mundos também vale para eles. Porém, quase nada da coluna «Funciona em props» roda em avatares. Nessa build, scripts de avatar não têm contexto de proprietário, e qualquer membro com verificação de acesso lança uma exceção. Isso inclui todos os membros do Unity, exceto `Debug.Log*`, `Object.ToString` e `Object.GetHashCode`. Em avatares, só funcionam os métodos de consulta do CVR que dispensam essa verificação, `Networking` e `WasmUtils.GetOwnerContext` (veja a observação sobre o proprietário do avatar em [Permissões](/wasm/permissions/)).

## O que significa «não faz nada»

`WasmScripting.BindingManager.BindProp` registra os bindings disponíveis para props. Antes de o módulo começar a rodar, `WasmScripting.WasmVM` preenche cada importação que o linker de props não define com uma implementação vazia que devolve um resultado zerado. O retorno pode ser `0`, `false`, um vetor zero, uma string vazia ou o identificador interno bruto `0` quando a chamada retorna um objeto. O módulo só trata o identificador interno `-1` como `null`. Por isso, um objeto retornado por uma implementação vazia é diferente de `null` e falha assim que você tenta usá-lo. A própria implementação vazia não lança exceção nem registra nada no log, então parece que nada aconteceu quando você faz uma chamada exclusiva de mundos em um prop.

Se o membro tiver um binding e a verificação de acesso rejeitar a chamada, seu script recebe uma exceção `WasmAccessDeniedException` e o host registra o erro em `Player.log` (veja [Erros de compilação e depuração](/wasm/errors-and-debugging/)).

## Chamadas disponíveis em props

Na tabela, leituras são métodos de consulta e outros métodos de somente leitura. Eles aceitam qualquer objeto da cena, exceto recursos de prefab (escopo `Self` ou `ExternalContent`). Escritas são métodos de escrita e outros métodos que alteram o estado. Eles só aceitam objetos dentro do próprio prop (escopo `Self`). As páginas de [Referência de tipos](/wasm/api/types/) mostram os selos de acesso dos membros.

| Tipo | Funciona em props | Exclusivo de mundos (implementação vazia em props) | Sem binding em qualquer contexto |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Todas as consultas (`Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`). Para usar `IgnoreCollision`, os dois colliders precisam estar no seu prop. Você também pode ler `gravity` e as demais configurações. | Alterar `Physics.gravity` | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` (ausentes do módulo do CCK, o que causa erro de compilação) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Cada leitura faz uma chamada ao host. | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, todos os métodos de consulta, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` e as outras conversões. Os métodos de escrita só funcionam em câmeras dentro do seu prop. | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom` e buffers de comandos | `CVR.CVRCamera` (veja [Câmeras do CVR](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Leituras em qualquer objeto da cena (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Escritas dentro do seu prop (`position`, `SetActive`, `SetParent`). | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Construtores | Tipos por valor e objetos auxiliares (`new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()`) | `new Material(...)`, `new Mesh()`, todas as formas de `new Texture2D(...)`, `new PhysicMaterial(...)` (já não tem binding em nenhum contexto), `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. Um construtor com implementação vazia retorna um objeto com identificador interno `0`. O retorno passa por uma verificação de nulidade, mas não representa um objeto válido. | |
| `UnityEngine.Animator` | `GetFloat`, `GetBool`, `GetInteger` em qualquer Animator na cena. `SetFloat`, `SetBool`, `SetTrigger` nos componentes Animator dentro do seu prop. | | |
| `UnityEngine.Input` | | Todos os membros. Retornam `0`, `false` ou uma string vazia. | |
| `CVR.CVRInput` | Todas as leituras (`InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`). Veja as ressalvas em [Entrada do CVR](/wasm/api/cvr-input/). | Os métodos `Set*` só alteram a sua cópia. | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | `SetOriginPosition` e `SetOriginRotation` têm bindings, mas lançam `NotImplementedException`. |
| `CVR.AvatarPoint` | Os dez métodos de consulta (veja [Funções do host do CVR](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. `Destroy` só funciona no cliente de quem colocou o prop na cena. | | |
| `WasmScripting.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Eventos do Unity | `Start`, `Update`, `FixedUpdate`, eventos de gatilho e de colisão, `OnInputReady` e eventos de jogadores e props | | O jogo nunca envia `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` nem os demais eventos `OnMouse*` (veja [Eventos](/wasm/events/#mouse-events)). |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Todos os membros | |

As sobrecargas que recebem um raio também funcionam. Você pode usar `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` ou as formas que recebem a origem e a direção separadamente. `Ray` e `RaycastHit` são estruturas simples que passam por cópia pela memória linear. Toda consulta que aceita `QueryTriggerInteraction` no Unity também aceita o argumento aqui e o repassa sem alterações.

## Mire pela visão do jogador

`Camera.main` tem um binding para props e retorna a câmera principal do jogo, que corresponde à visão do jogador local. No modo desktop, o próprio jogo usa `Camera.main` para mirar o ponteiro (`ABI_RC.Core.InteractionSystem.ControllerRay`), e o vetor que aponta para a frente da câmera passa pela retícula. Como a câmera fica fora do seu prop, o escopo dela é `ExternalContent`. Você pode ler `transform.position` e `transform.forward`, mas tentar alterar qualquer valor na câmera lança uma exceção.

Se a câmera estiver indisponível, use `LocalPlayer.PlayerObject.GetViewPoint()`. O retorno representa um transform na posição do ponto de vista do avatar, com o osso da cabeça como pai. Assim, seu vetor para a frente gira junto com o osso. A correspondência exata entre a inclinação da cabeça e a da câmera no modo desktop depende do avatar e da cinemática inversa e ainda não foi confirmada. Sem um avatar humanoide, o ponto de vista fica 1,6 m acima da raiz do jogador e aponta para a frente da raiz, sem inclinação vertical. Quando a mira precisar coincidir com a retícula, use `Camera.main`.

```csharp
bool GetAim(out Vector3 origin, out Vector3 forward)
{
    Camera cam = Camera.main;
    if (cam != null)
    {
        Transform t = cam.transform;
        origin = t.position;
        forward = t.forward;
        return true;
    }
    Player me = LocalPlayer.PlayerObject;
    AvatarPoint view = me != null ? me.GetViewPoint() : null;
    if (view != null)
    {
        origin = view.GetPointPosition();
        forward = view.GetPointForward();
        return true;
    }
    origin = forward = Vector3.zero;
    return false;
}
```

## Leia cliques no modo desktop e em VR

No modo desktop, os controles padrão do jogo associam o botão esquerdo do mouse à ação Interact e o direito à ação Grab (`ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse`, com as ações de `DesktopControls`). Essas ações alimentam `CVRInput.InteractRight` e `CVRInput.GripRight`, além dos bits `CVRButton.InteractRight` e `CVRButton.GripRight`. Em VR, a origem desses mesmos campos é o gatilho e a empunhadura do controle direito. O jogo grava `CVRInput` em cada máquina virtual, inclusive nas de props, uma vez por quadro de entrada.

Para detectar um clique, compare o quadro atual com o anterior. No módulo atual do CCK, `WasPressedThisFrame` e `WasReleasedThisFrame` retornam verdadeiro em qualquer mudança de estado. Por isso, esses métodos não distinguem o momento de pressionar do momento de soltar (veja [Entrada do CVR](/wasm/api/cvr-input/#caveats-in-module-0086)).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` não tem sinalizador de menu aberto nem de digitação. Se você precisa ignorar cliques destinados a um menu, adicione um `CVRParameterStream` ao prop para gravar `IsAnyMenuOpen`, `ChatBoxIsTyping` e `GrippedObjectRight` em um Animator. Leia esses valores no script com `Animator.GetFloat`. O mesmo fluxo de parâmetros pode gravar `TriggerRightValue` e `GripRightValue`, que o jogo lê dos mesmos campos do gerenciador de entrada que `CVRInput.InteractRight` e `CVRInput.GripRight`. Ainda não foi confirmado se o próprio jogo zera essas entradas quando um menu está em foco.

`UnityEngine.Input.GetMouseButton` não tem efeito em props. O linker de props não fornece bindings para membros de `Input`, então a chamada sempre retorna `false`.

## Lance um raio a partir de um prop

Neste exemplo, apenas a cópia de quem colocou o prop na cena trata a entrada. A mira segue a visão do jogador e o script verifica cada impacto antes de percorrer a hierarquia.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class ClickPicker : WasmBehaviour
{
    public float range = 300f;
    private bool _isOwner;
    private bool _wasDown;

    void Start()
    {
        _isOwner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
    }

    void Update()
    {
        if (!_isOwner) return;
        bool down = CVRInput.GetButtonDown(CVRButton.InteractRight);
        if (down && !_wasDown) Pick();
        _wasDown = down;
    }

    void Pick()
    {
        if (!GetAim(out Vector3 origin, out Vector3 forward)) return;
        if (!Physics.Raycast(origin, forward, out RaycastHit hit, range, -1, QueryTriggerInteraction.Ignore))
            return;
        Collider c = hit.collider;
        if (!Readable(c)) return;
        bool mine = (WasmUtils.GetScopeContext(c) & CVRScriptScopeContext.Self) != 0;
        Debug.Log("[ClickPicker] hit " + c.gameObject.name + " at " + hit.point + (mine ? " (this prop)" : ""));
    }

    static bool Readable(Object o)
    {
        if (o == null) return false;
        CVRScriptScopeContext s = WasmUtils.GetScopeContext(o);
        return (s & (CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent)) != 0;
    }

    // GetAim from "Aim from the player's view" above
}
```

A verificação de escopo cobre os casos menos comuns. Na build atual do jogo, todo objeto existente na cena, inclusive jogadores e objetos do próprio jogo com a tag `ABI_INTERNAL_OBJECT`, tem escopo `ExternalContent` (`WasmScripting.WasmAccessManager.GetWrappedObjectScope`). Por isso, você pode ler o transform desses objetos. Toda leitura rejeita um identificador interno com escopo `None`, como o de um recurso de prefab. Se o collider for destruído depois do impacto, a próxima chamada nele lança `WasmInvalidHandleException`, e `GetScopeContext` retorna `None`. A verificação custa uma chamada ao host e evita que um impacto inesperado lance uma exceção no meio do tratamento da entrada. Como escritas exigem escopo `Self`, verifique esse bit antes de mover ou alternar o estado do objeto atingido.

O enum de escopo do jogo também declara `GameInternal` (valor 4), mas nenhum caminho na build atual atribui esse valor, e a versão do enum no módulo do CCK não o declara. Alguns criadores de props relatam erros de acesso ao usar o transform de um jogador ou de um objeto atingido por um raio. Na build atual, esse erro não ocorre em leituras. Se você encontrar um erro desses, confira se a chamada alterava algum valor ou se o objeto já tinha sido destruído.

## Lógica exclusiva do proprietário

Um script de prop roda em todo cliente que carregou o prop. `WasmUtils.GetOwnerContext()` retorna `CVRScriptOwnerContext.Self` no cliente de quem colocou o prop na cena e `Other` nos demais. Só leia a entrada, mova o prop e envie mensagens que definem o estado oficial quando o contexto for `Self`. O jogo também rejeita `Prop.Destroy()` em clientes com contexto `Other`. Veja todas as verificações em [Permissões](/wasm/permissions/).

## Sincronize o estado para quem entra depois

A sincronização de props do jogo funciona separadamente da rede do script e não consome a cota do script. Ainda não foi possível confirmar no código se ela detecta o movimento da raiz quando só o script a move. Criadores relatam que isso funciona quando o prop também executa um `CVRParameterStream` no cliente de quem o colocou na cena. Teste em uma instância antes de depender desse comportamento.

Qualquer outra decisão do seu script, como uma seleção, uma pontuação ou uma ordem, fica no cliente até você enviá-la com `Networking.SendMessage`. Cada máquina virtual de prop tem sua própria cota, com taxa sustentada de 8 KB/s, limite de 32 KB para picos de envio e fila de 256 KB. O host não guarda histórico, então quem carrega o prop depois não recebe as mensagens anteriores. Faça a nova cópia pedir o estado atual a quem colocou o prop na cena em `Start`, como no exemplo [Prop de dado](/wasm/examples/prop/dice-roller/). Veja os detalhes e as regras de descarte silencioso em [Rede](/wasm/networking/#props).

## Por que uma chamada não faz nada e não indica erro

Confira as causas mais prováveis na ordem abaixo.

1. A chamada é exclusiva de mundos, então o linker de props fornece uma implementação vazia (`Input`, escrita em `Physics.gravity`, `Instantiate`, `new Material(...)`, `FileStorage`).
2. O jogo nunca envia o evento (`OnMouse*`).
3. O método de escrita tem como alvo um objeto fora do seu prop. Isso lança uma exceção, então procure o erro em `Player.log`.
4. A mensagem foi descartada pelo limite de rede (`Networking.WillMessageBeDropped` avisa com antecedência).
5. O código roda na cópia de outro jogador, e a verificação de proprietário faz a função retornar antes de executar a ação.

Veja as causas relacionadas à build em [Solução de problemas](/wasm/troubleshooting/).

## Custo por quadro

Uma máquina virtual de prop recebe de 2 a 50 ms por chamada de uma cota de processamento de 500 ms, reposta a 50 ms por segundo (veja [Limites](/wasm/limits/)). Acessar um membro do Unity faz uma chamada ao host, inclusive qualquer método de consulta de `RaycastHit`. Por isso, leia `hit.point` uma vez e guarde o valor em uma variável local. `Physics.OverlapSphere`, `OverlapBox` e `OverlapCapsule` alocam um array a cada chamada e as consultas de sobreposição não têm variante NonAlloc. Quando puder, execute essas consultas com um temporizador para evitar chamadas a cada quadro. Se você precisa detectar muitos impactos por quadro, `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` e `CapsuleCastNonAlloc` têm bindings.

Guarde `Camera.main`, `LocalPlayer.PlayerObject` e o ponto de vista em cache, mas atualize os valores a cada um ou dois segundos. A câmera principal pode mudar quando o jogador alterna entre o modo desktop e VR. Veja os detalhes dos custos em [Desempenho](/wasm/performance/).

## Leia também

[Exemplos no contexto de prop](/wasm/examples/prop/) mostra o que fazer e o que evitar. Em [Bindings disponíveis](/wasm/api/bindings-surface/), você pode buscar qualquer membro. [Criação de scripts com ajuda de IA](/wasm/ai-assisted-authoring/) reúne orientações para assistentes de programação.
