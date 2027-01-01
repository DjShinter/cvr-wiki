---
title: "Guia de criação de scripts para props"
description: "Scripts WASM de props no ChilloutVR: recursos, propriedade, saída de quem colocou o prop na cena e exemplos de mira, cliques, raycasts e sincronização."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "dadb70bfd1c1"
---

Um script de prop é executado em todos os clientes que carregaram o prop e permitem a execução dos scripts dele (por padrão, o cliente de quem colocou o prop na cena e os de seus amigos), e não apenas no cliente de quem colocou o prop na cena. O script tem acesso a consultas de física, `Camera.main`, ao ponto de vista do jogador, a `CVRInput` e a `Networking`, e pode alterar objetos do próprio prop. A leitura da entrada costuma causar confusão, pois as consultas a `UnityEngine.Input` retornam `0` ou `false` sem indicar erro, e o jogo nunca envia eventos `OnMouse*` aos scripts. Para definir a mira, use `Camera.main` e recorra a `GetViewPoint()` se a câmera estiver indisponível. Leia os cliques com `CVRInput.InteractRight` (botão esquerdo do mouse no modo desktop) e `CVRInput.GripRight` (botão direito) e trate a entrada apenas na cópia de quem colocou o prop na cena.

Todas as informações desta página foram verificadas na build atual do jogo (public-scripting de 2027-01-01, build 27823568) e no CCK 4.0.3-Preview.2-WASM (módulo WASM 0.0.86). Os scripts de avatar têm acesso ao mesmo conjunto de chamadas que os de props, mas a build atual do jogo não atribui um proprietário a eles. Por isso, em um avatar, quase todas as chamadas ao Unity lançam uma exceção (só funcionam `Debug.Log*`, `Object.ToString` e `Object.GetHashCode`), e entre as chamadas do CVR só funcionam os métodos de consulta, `Networking` e `WasmUtils.GetOwnerContext` (consulte [Permissões](/wasm/permissions/)).

## Propriedade do prop [#who-owns-a-prop]

`WasmUtils.GetOwnerContext()` indica em qual contexto cada cópia é executada.

| Cópia | `GetOwnerContext()` | O que pode fazer |
| --- | --- | --- |
| Cliente de quem colocou o prop na cena | `CVRScriptOwnerContext.Self` | Tudo o que está descrito abaixo, além das chamadas restritas ao proprietário, como `Prop.Destroy()`. |
| Demais clientes | `CVRScriptOwnerContext.Other` | As mesmas operações de leitura e escrita na própria cópia do prop. Chamadas restritas ao proprietário lançam uma exceção com a mensagem `requires Self owner context, this script runs as Other`. |

Todas as cópias executam `Start`, `Update` e os demais eventos, e cada cópia pode mover ou alternar o estado dos objetos que pertencem a ela. Essas alterações ficam no cliente local, a menos que a sincronização nativa de props as transmita ou que o script as envie com `Networking`. Leia a entrada, altere o estado compartilhado e envie mensagens que definem o estado de referência apenas na cópia de quem colocou o prop na cena. Faça as demais cópias acompanhar o estado recebido. `Prop.GetCurrentProp().GetSpawner()` retorna um `Player` que representa quem colocou o prop na cena. As outras cópias usam esse valor para verificar o remetente das mensagens.

O proprietário é definido quando uma cópia é carregada e permanece o mesmo durante toda a execução. Isso tem consequências quando quem colocou o prop na cena sai da instância.

## Saída de quem colocou o prop na cena [#when-the-spawner-leaves]

O jogo remove os props de um jogador quando recebe essa instrução do servidor. Se um prop continuar na cena após a saída de quem o colocou, as cópias restantes continuam sendo executadas como `Other`. Nenhuma assume a propriedade, o código que depende do contexto de proprietário deixa de executar suas ações em todos os clientes e `GetSpawner()` retorna um jogador que, em uma comparação, é igual a `null`. As cópias ainda recebem o evento `OnPlayerLeft` com esse jogador, então use o evento para imobilizar o prop ou ocultar controles que perderam a função.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class SpawnerLeft : WasmBehaviour
{
    Player spawner;

    void Start()
    {
        spawner = Prop.GetCurrentProp().GetSpawner();
    }

    public void OnPlayerLeft(Player player)
    {
        if (spawner != null && player == spawner)
            Debug.Log("[MyProp] the spawner left, so no copy can change this prop any more");
    }
}
```

## Chamadas disponíveis em props [#what-works-in-a-prop]

As operações de leitura abrangem os acessores de leitura e métodos de somente leitura, que funcionam em qualquer objeto da cena, exceto assets de prefab. As operações de escrita abrangem os acessores de escrita e métodos que alteram o estado. Só funcionam em objetos do mesmo prop que o script e lançam uma exceção para qualquer outro objeto. Uma chamada exclusiva de mundos compila e carrega em um prop, mas não tem efeito. Retorna `0`, `false`, um valor vazio ou um objeto diferente de `null` que falha na primeira tentativa de uso, sem lançar exceção nem gerar uma linha de log na chamada original. Consulte as páginas da [Referência de tipos](/wasm/api/types/), que mostram o indicador de disponibilidade de cada membro.

| Tipo | Funciona em props | Exclusivo de mundos (sem efeito em props) | Indisponível |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Todas as consultas: `Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`. `IgnoreCollision` exige que os dois colliders pertençam ao mesmo prop que o script. Leitura de `gravity` e das demais configurações | Atribuição a `Physics.gravity` | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` (ausentes do módulo do CCK, o que impede a compilação) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Cada acesso gera uma chamada ao jogo | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, todos os métodos de consulta, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` e as demais conversões. Operações de escrita apenas em câmeras do mesmo prop que o script | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom`, buffers de comandos | `CVR.CVRCamera` (consulte [Câmeras do CVR](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Leituras em qualquer objeto da cena (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Escritas dentro do próprio prop (`position`, `SetActive`, `SetParent`) | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Construtores | Tipos por valor e objetos auxiliares: `new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()`, além de `new PhysicMaterial(...)` e um construtor de textura, `new Texture2D(int width, int height, TextureFormat textureFormat, int mipCount, bool linear, bool createUninitialized, bool ignoreMipmapLimit, string mipmapLimitGroupName)` (passe `false` para `createUninitialized`, pois o jogo rejeita texturas não inicializadas) | `new Material(...)`, `new Mesh()`, todas as demais sobrecargas de `new Texture2D(...)`, `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. Retornam um objeto diferente de `null`, mas que não representa um objeto real | |
| `UnityEngine.Rigidbody` | Leituras em qualquer corpo rígido da cena, inclusive de `velocity`, `drag` e `angularDrag`, que o jogo associa a `linearVelocity`, `linearDamping` e `angularDamping` do Unity 6. Operações de escrita e chamadas a `AddForce` em corpos rígidos do próprio prop | | `linearVelocity`, `linearDamping` e os demais nomes do Unity 6 (ausentes do módulo do CCK, o que impede a compilação) |
| `UnityEngine.Animator` | `GetFloat`, `GetBool`, `GetInteger` em qualquer Animator da cena. `SetFloat`, `SetBool`, `SetTrigger` em componentes Animator do mesmo prop que o script | | |
| `UnityEngine.AudioSource` | `Play`, `Stop`, `PlayOneShot`, `PlayClipAtPoint`, todos os métodos de consulta e operações de escrita como `volume`, `pitch`, `spatialBlend` e `spread` em fontes de áudio do próprio prop | Atribuição a `priority` e `spatialize`. A leitura de ambos funciona | `SetSpatializerFloat` (retorna `false` em qualquer contexto) |
| `UnityEngine.Input` | | Todos os membros. Retornam `0`, `false` ou uma string vazia | |
| `CVR.CVRInput` | Todas as leituras: `InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`. Consulte as ressalvas em [Entrada do CVR](/wasm/api/cvr-input/) | Os métodos `Set*` alteram apenas a cópia local | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | `SetOriginPosition` e `SetOriginRotation` lançam `NotImplementedException` |
| `CVR.AvatarPoint` | Todos os dez métodos de consulta (consulte [API do CVR](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. `Destroy` apenas no cliente de quem colocou o prop na cena | | |
| `CVR.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Eventos do Unity | `Start`, `Update`, `FixedUpdate`, eventos de gatilho e colisão, `OnInputReady` e eventos de jogadores e props | | O jogo nunca envia `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` nem os demais eventos `OnMouse*` (consulte [Eventos](/wasm/events/#mouse-events)) |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Todos os membros (consulte [Permissões de mundo](world-permissions.md#props-and-avatars)) | |

As sobrecargas que recebem um raio também funcionam. Estão disponíveis tanto `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` quanto as formas que recebem a origem e a direção separadamente, e todas as consultas que aceitam `QueryTriggerInteraction` no Unity também aceitam esse argumento em WASM e o repassam sem alterações.

`Player.GetUserId()` fica fora da tabela porque o retorno depende do mundo. A chamada só retorna IDs de usuário reais quando o mundo atual tem permissão para acessá-los. Caso contrário, retorna um ID composto apenas por zeros.

## Mira pela visão do jogador [#aim-from-the-players-view]

`Camera.main` funciona em props e retorna a câmera principal do jogo, que corresponde à visão do jogador local. O próprio jogo usa essa câmera para orientar o ponteiro no modo desktop, em que o vetor frontal da câmera passa pela retícula. Como a câmera fica fora do prop, é possível ler `transform.position` e `transform.forward`, mas qualquer tentativa de alterar a câmera lança uma exceção.

Se a câmera estiver indisponível, use `LocalPlayer.PlayerObject.GetViewPoint()`, que retorna um ponto no osso da cabeça, na posição do ponto de vista do avatar. Assim, o vetor frontal gira com o osso da cabeça. Na ausência de um avatar humanoide, o ponto de vista fica 1,6 m acima da raiz do jogador e segue a direção frontal da raiz, sem inclinação vertical. Quando a mira precisar coincidir com a retícula, use `Camera.main`.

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

## Leitura de cliques no modo desktop e em VR [#read-clicks-on-desktop-and-in-vr]

No modo desktop, a configuração padrão do jogo associa o botão esquerdo do mouse a Interact e o direito a Grab. As duas ações alimentam, respectivamente, `CVRInput.InteractRight` e `CVRInput.GripRight`, além dos bits correspondentes `CVRButton.InteractRight` e `CVRButton.GripRight`. Em VR, esses mesmos campos recebem os valores do gatilho e da empunhadura do controle direito. Todos os scripts, inclusive os de props, recebem valores atualizados de `CVRInput` uma vez por quadro de entrada.

Para detectar o momento em que o botão é pressionado, compare o quadro atual com o anterior. No módulo atual do CCK, `WasPressedThisFrame` e `WasReleasedThisFrame` retornam verdadeiro a cada mudança de estado, portanto não distinguem entre pressionar e soltar o botão (consulte [Entrada do CVR](/wasm/api/cvr-input/#caveats-in-module-0086)).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` não informa se há um menu aberto ou se o jogador está digitando. Para ignorar cliques destinados a um menu, adicione ao prop um `CVRParameterStream` que grave `IsAnyMenuOpen`, `ChatBoxIsTyping` e `GrippedObjectRight` em um Animator e leia esses valores no script com `Animator.GetFloat`. O mesmo fluxo de parâmetros pode gravar `TriggerRightValue` e `GripRightValue`, provenientes das mesmas entradas que `CVRInput.InteractRight` e `CVRInput.GripRight`. O jogo não zera essas entradas enquanto um menu está aberto, de modo que um clique no menu também chega a `CVRInput.InteractRight`.

`UnityEngine.Input.GetMouseButton` não tem efeito em props e sempre retorna `false`.

## Lançamento de raios a partir de um prop [#raycasting-from-a-prop]

O exemplo reúne as etapas anteriores. Apenas a cópia de quem colocou o prop na cena trata a entrada, a mira segue o ponto de vista e o script verifica cada impacto antes de percorrer a hierarquia.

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

    static bool Readable(UnityEngine.Object o)
    {
        if (o == null) return false;
        CVRScriptScopeContext s = WasmUtils.GetScopeContext(o);
        return (s & (CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent)) != 0;
    }

    // GetAim from "Aim from the player's view" above
}
```

Escreva `UnityEngine.Object` por extenso, como no exemplo. O processo de build do CCK adiciona `using System;` e alguns outros namespaces a cada script, portanto o nome `Object` isolado é ambíguo e impede a compilação.

A verificação de escopo cobre casos menos comuns. Na build atual do jogo, todos os objetos existentes na cena, inclusive jogadores e objetos do próprio jogo, retornam `ExternalContent`, o que permite ler o transform desses objetos. Um asset de prefab retorna `None` e qualquer leitura nele lança uma exceção. Um collider destruído após a detecção do impacto ainda retorna o escopo anterior em `GetScopeContext`, e a próxima chamada que o usar lança uma exceção (o log indica `NullReferenceException`). `o == null` retorna verdadeiro para um objeto destruído, por isso `Readable` faz essa verificação primeiro. A verificação custa uma chamada e evita que a seleção de um objeto inesperado lance uma exceção durante o tratamento da entrada. As operações de escrita continuam exigindo `Self`, então verifique esse bit antes de mover ou alternar o estado do objeto atingido.

Alguns criadores de props relatam erros de acesso ao usar o transform de um jogador ou de um objeto atingido por um raycast. A build atual do jogo não gera esse erro em leituras. Se ele ocorrer, verifique se a chamada tentou alterar algum valor. Um objeto destruído após o impacto gera uma `NullReferenceException`.

## Sincronização de estado para quem chega depois [#syncing-state-and-late-joiners]

A sincronização nativa de props funciona de forma independente da rede dos scripts e não consome a cota do script. Antes de depender dela para transmitir os movimentos feitos pelo script, teste com dois clientes. Se os outros jogadores precisarem ver onde o prop está, o próprio script também pode enviar a posição com `Networking`.

Qualquer outra decisão do script (uma seleção, uma pontuação ou uma ordem) permanece em um cliente até que seja enviada com `Networking.SendMessage`. Cada prop colocado na cena tem sua própria cota, com taxa sustentada de 8 KB/s, picos de até 32 KB e fila de 256 KB. As mensagens chegam apenas às cópias daquele mesmo prop. Como não há retransmissão de mensagens anteriores, um cliente que carrega o prop depois não recebe o que já foi enviado. Faça a cópia que chegou depois solicitar o estado atual em `Start` a quem colocou o prop na cena. Na cópia desse jogador, aceite as solicitações e responda ao remetente. A página [Rede](networking.md#late-joiners) traz um exemplo completo para props, e o [Prop de dado](/wasm/examples/prop/dice-roller/) aplica a mesma técnica em um script maior.

## Por que uma chamada não tem efeito nem indica erro? [#why-a-call-silently-does-nothing]

Investigue as causas mais prováveis na ordem indicada.

1. A chamada é exclusiva de mundos e por isso não tem efeito em props (`Input`, atribuição a `Physics.gravity`, atribuições a `AudioSource.priority` e `spatialize`, `Instantiate`, `new Material(...)`, `FileStorage`), ou o jogo não disponibiliza a chamada em nenhum contexto (`AudioSource.SetSpatializerFloat`).
2. O jogo nunca envia o evento (`OnMouse*`).
3. A operação de escrita tem como alvo um objeto fora do prop que contém o script. Essa tentativa lança uma exceção, por isso procure o erro em `Player.log`.
4. A mensagem foi descartada por causa dos limites de rede (`Networking.WillMessageBeDropped` indica com antecedência se haverá descarte).
5. O código é executado em uma cópia na qual a verificação do contexto de proprietário encerra a função antes da ação, ou quem colocou o prop na cena já saiu e nenhuma das cópias tem a propriedade.

Para falhas que ocorrem durante a build, consulte [Solução de problemas](/wasm/troubleshooting/).

## Custo por quadro [#cost-per-frame]

Um script de prop dispõe de 2 a 50 ms por chamada, descontados de uma cota de 500 ms reposta à taxa de 50 ms por segundo (consulte [Limites](/wasm/limits/)). Cada acesso a um membro do Unity gera uma chamada ao jogo, inclusive a leitura de cada propriedade de `RaycastHit`. Por isso, leia `hit.point` uma vez e guarde o valor em uma variável local. Como `Physics.OverlapSphere`, `OverlapBox` e `OverlapCapsule` alocam um novo array a cada chamada e não têm variante NonAlloc em WASM, use um temporizador, quando possível, para evitar executá-las a cada quadro. Para detectar muitos impactos por quadro, estão disponíveis `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` e `CapsuleCastNonAlloc`.

Mantenha `Camera.main`, `LocalPlayer.PlayerObject` e o ponto de vista em cache, mas atualize-os a cada um ou dois segundos, pois a câmera principal pode mudar quando o jogador alterna entre o modo desktop e VR. A página [Desempenho](/wasm/performance/) traz mais detalhes.

## Teste de scripts de props [#testing-a-prop-script]

O modo de teste do CCK no editor executa cada script como proprietário. `GetOwnerContext()` sempre retorna `Self` nesse modo, portanto o código destinado às demais cópias nunca é executado. Teste essas partes no jogo com o prop enviado e um segundo cliente conectado a outra conta na mesma instância. Essa conta precisa estar na lista de amigos da primeira ou ter o filtro Scripts para props definido como Show, pois, com o filtro padrão, o cliente de um desconhecido não tem uma cópia do script do prop.

1. Coloque o prop na cena pelo primeiro cliente e verifique se a cópia do segundo cliente acompanha as ações de quem colocou o prop.
2. Coloque o prop na cena antes de o segundo cliente entrar na instância e verifique se a cópia que chega depois solicita e recebe o estado atual.
3. Se o prop tratar a saída de quem o colocou na cena, saia da instância com essa conta enquanto o segundo cliente ainda tem o prop carregado.

Registre `WasmUtils.GetOwnerContext()` em `Start` com uma tag, para que o `Player.log` de cada cliente identifique a cópia correspondente.

## Tópicos relacionados [#related]

[Exemplos no contexto de prop](/wasm/examples/prop/) ilustram as práticas recomendadas e o que evitar, [Bindings disponíveis](/wasm/api/bindings-surface/) permite buscar cada membro, [Rede](networking.md) aborda as mensagens entre as cópias e [Criação de scripts com ajuda de IA](/wasm/ai-assisted-authoring/) reúne orientações para assistentes de programação.
