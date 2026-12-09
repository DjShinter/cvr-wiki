---
title: "Guia de criação de scripts para props"
description: "Chamadas disponíveis e restrições para scripts WASM de props no CVR, com exemplos de mira pela visão do jogador, leitura de cliques, lançamento de raios, lógica no cliente do proprietário e sincronização de estado."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "ed310eb22145"
---

O linker de props dá aos scripts acesso a consultas de física, `Camera.main`, `Player.GetViewPoint()`, `CVR.CVRInput` e `Networking`. A leitura da entrada costuma causar confusão porque `UnityEngine.Input` retorna `0` ou `false` sem indicar erro, e o jogo nunca envia eventos `OnMouse*` aos scripts. Para definir a mira, use `Camera.main` e recorra a `GetViewPoint()` se a câmera estiver indisponível. Leia os cliques com `CVRInput.InteractRight` (botão esquerdo do mouse no modo desktop) e `CVRInput.GripRight` (botão direito) e trate a entrada apenas se `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

As informações desta página foram verificadas na build atual do jogo (public-scripting de 2026-12-08, build 27217775, versão estável 2026.4.0 com suporte a scripts) e no CCK 4.0.3-Preview.2-WASM (módulo WASM 0.0.86). Como os scripts de avatar usam o mesmo linker de props, a coluna de chamadas exclusivas de mundos também se aplica a avatares. Quase todas as chamadas da coluna «Funciona em props» falham em avatares, pois essa build não atribui contexto de proprietário aos scripts de avatar, e qualquer membro que verifique o acesso lança uma exceção. A restrição abrange todos os membros do Unity, exceto `Debug.Log*`, `Object.ToString` e `Object.GetHashCode`. Entre as chamadas do CVR, só funcionam em avatares os métodos de consulta sem verificação de acesso, `Networking` e `WasmUtils.GetOwnerContext`. A página [Permissões](/wasm/permissions/) explica a restrição do contexto de proprietário em avatares.

## Comportamento de chamadas sem efeito [#what-does-nothing-means]

`WasmScripting.BindingManager.BindProp` registra os bindings disponíveis para props. Antes de iniciar o módulo, `WasmScripting.WasmVM` fornece uma implementação vazia para cada importação que o linker de props não define. Conforme o tipo de retorno, essa implementação devolve `0`, `false`, um vetor zero, uma string vazia ou, no caso de um objeto, o valor bruto `0` como identificador interno. Como o módulo só interpreta o identificador `-1` como `null`, o objeto devolvido pela implementação vazia é diferente de `null`, mas a primeira tentativa de usá-lo falha. A implementação em si não lança exceção nem escreve no log, por isso uma chamada exclusiva de mundos parece não ter efeito em um prop.

Quando a chamada tem um binding, mas é barrada pela verificação de acesso, o binding lança `WasmAccessDeniedException` no script e o host registra o erro em `Player.log`. Consulte [Erros de compilação e depuração](/wasm/errors-and-debugging/) para mais detalhes.

## Chamadas disponíveis em props [#capability-matrix-for-props]

As leituras da tabela abrangem os métodos de consulta e os demais métodos de somente leitura, que aceitam objetos da cena com escopo `Self` ou `ExternalContent`, excluindo assets de prefab. Os métodos de escrita e os demais métodos que alteram o estado só aceitam objetos do mesmo prop que o script (escopo `Self`). As páginas da [Referência de tipos](/wasm/api/types/) mostram os indicadores de disponibilidade de cada membro.

| Tipo | Funciona em props | Exclusivo de mundos (implementação vazia em props) | Sem binding em qualquer contexto |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Todas as consultas (`Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`). A chamada a `IgnoreCollision` exige que os dois colliders pertençam ao mesmo prop que o script. Também é possível ler `gravity` e as demais configurações. | Escrita em `Physics.gravity` | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` (o módulo do CCK não inclui esses membros, portanto o código que os usa não compila) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Cada acesso a um desses membros gera uma chamada ao host. | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, todos os métodos de consulta, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` e as demais conversões. Para usar os métodos de escrita, a câmera precisa pertencer ao mesmo prop que o script. | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom` e buffers de comandos | `CVR.CVRCamera` (consulte [Câmeras do CVR](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Leituras em qualquer objeto da cena (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Escritas apenas em objetos do mesmo prop que o script (`position`, `SetActive`, `SetParent`). | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Construtores | Tipos por valor e objetos auxiliares (`new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()`), além de `new PhysicMaterial(...)` e da sobrecarga de `new Texture2D(...)` com oito argumentos, disponíveis pelas importações do jogo para compatibilidade com o Unity 2022 | `new Material(...)`, `new Mesh()`, todas as outras sobrecargas de `new Texture2D(...)`, `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. Com uma implementação vazia, o construtor devolve um objeto com identificador interno `0`, que passa na verificação de nulidade sem representar um objeto válido. | |
| `UnityEngine.Rigidbody` | Leituras em qualquer corpo rígido da cena, inclusive de `velocity`, `drag` e `angularDrag`, que o jogo encaminha para `linearVelocity`, `linearDamping` e `angularDamping` do Unity 6. Operações de escrita e chamadas a `AddForce` em corpos rígidos dentro do prop | | `linearVelocity`, `linearDamping` e os demais nomes do Unity 6 (ausentes do módulo do CCK, o que impede a compilação) |
| `UnityEngine.Animator` | `GetFloat`, `GetBool`, `GetInteger` em qualquer Animator da cena. `SetFloat`, `SetBool`, `SetTrigger` apenas em componentes Animator do mesmo prop que o script. | | |
| `UnityEngine.Input` | | Todos os membros, que retornam `0`, `false` ou uma string vazia. | |
| `CVR.CVRInput` | Todas as leituras (`InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`), com as ressalvas descritas em [Entrada do CVR](/wasm/api/cvr-input/). | Os métodos `Set*` alteram apenas a cópia local. | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | Embora `SetOriginPosition` e `SetOriginRotation` tenham bindings, as duas chamadas lançam `NotImplementedException`. |
| `CVR.AvatarPoint` | Os dez métodos de consulta descritos em [Funções do host do CVR](/wasm/api/cvr-bindings/#avatarpoint) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. A chamada a `Destroy` só funciona no cliente de quem colocou o prop na cena. | | |
| `WasmScripting.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Eventos do Unity | `Start`, `Update`, `FixedUpdate`, eventos de gatilho e colisão, `OnInputReady` e eventos de jogadores e props | | O jogo nunca envia `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` nem os demais eventos `OnMouse*`, conforme descrito em [Eventos](/wasm/events/#mouse-events). |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Todos os membros desses tipos | |

Além das sobrecargas que recebem a origem e a direção separadamente, está disponível `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)`, que recebe o raio. `Ray` e `RaycastHit` são estruturas simples copiadas pela memória linear. Qualquer consulta que aceite `QueryTriggerInteraction` no Unity também aceita esse argumento em WASM e o repassa sem alterações.

## Mira pela visão do jogador [#aim-from-the-players-view]

Em scripts de props, o binding de `Camera.main` retorna a câmera principal do jogo, que corresponde à visão do jogador local. No modo desktop, o próprio jogo usa `Camera.main` para orientar o ponteiro (`ABI_RC.Core.InteractionSystem.ControllerRay`), e o vetor frontal da câmera passa pela retícula. Como a câmera fica fora do prop, ela tem escopo `ExternalContent`, o que permite ler `transform.position` e `transform.forward`, mas faz com que qualquer tentativa de escrita na câmera lance uma exceção.

Se a câmera estiver indisponível, use `LocalPlayer.PlayerObject.GetViewPoint()`. O retorno representa o transform do ponto de vista do avatar. Como esse transform é filho do osso da cabeça, o vetor frontal acompanha a rotação do osso. Ainda não se confirmou se a inclinação do osso da cabeça coincide exatamente com a da câmera no modo desktop, pois essa correspondência depende do avatar e da cinemática inversa. Na ausência de um avatar humanoide, o ponto de vista fica 1,6 m acima da raiz do jogador e segue a direção frontal da raiz, sem inclinação vertical. Quando a mira precisar coincidir com a retícula, use `Camera.main`.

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

No modo desktop, a configuração padrão do jogo associa o botão esquerdo do mouse a Interact e o direito a Grab (`ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse`, com as ações de `DesktopControls`). As duas ações alimentam, respectivamente, os campos `CVRInput.InteractRight` e `CVRInput.GripRight`, além dos bits correspondentes, `CVRButton.InteractRight` e `CVRButton.GripRight`. Em VR, esses mesmos campos recebem os valores do gatilho e da empunhadura do controle direito. Uma vez por quadro de entrada, o jogo grava `CVRInput` em cada máquina virtual, inclusive nas de props.

Para detectar o momento em que o botão foi pressionado, compare o estado atual com o do quadro anterior. No módulo atual do CCK, tanto `WasPressedThisFrame` quanto `WasReleasedThisFrame` retornam verdadeiro a cada mudança de estado, de modo que os dois métodos dão o mesmo resultado ao pressionar ou soltar o botão. Essa limitação é descrita em [Entrada do CVR](/wasm/api/cvr-input/#caveats-in-module-0086).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` não informa se há um menu aberto ou se o jogador está digitando. Para que o script possa ignorar cliques destinados a um menu, adicione um `CVRParameterStream` ao prop para gravar `IsAnyMenuOpen`, `ChatBoxIsTyping` e `GrippedObjectRight` em um Animator e leia esses valores no script com `Animator.GetFloat`. O mesmo fluxo de parâmetros pode gravar `TriggerRightValue` e `GripRightValue`, que o jogo extrai dos mesmos campos do gerenciador de entrada usados por `CVRInput.InteractRight` e `CVRInput.GripRight`. Ainda não se confirmou se o próprio jogo zera essas entradas enquanto um menu está em foco.

`UnityEngine.Input.GetMouseButton` não tem efeito em props, pois o linker de props não fornece bindings para os membros de `Input` e a chamada sempre retorna `false`.

## Lançamento de raios a partir de um prop [#raycasting-from-a-prop]

O exemplo reúne as etapas anteriores. Apenas a cópia do prop no cliente de quem o colocou na cena trata a entrada, com a mira alinhada à visão do jogador. A cada impacto, o script verifica o objeto atingido antes de percorrer sua hierarquia.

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

A verificação de escopo cobre casos menos comuns. Na build atual, todo objeto que existe na cena, inclusive jogadores e objetos do próprio jogo com a tag `ABI_INTERNAL_OBJECT`, recebe o escopo `ExternalContent` (`WasmScripting.WasmAccessManager.GetWrappedObjectScope`), o que permite ler o transform desses objetos. Qualquer leitura rejeita um identificador interno com escopo `None`, como o de um asset de prefab. Se o collider for destruído após o impacto, a próxima chamada que o usar lança `WasmInvalidHandleException`, e `GetScopeContext` retorna `None` para esse collider. A verificação custa uma chamada ao host e evita que o script lance uma exceção ao tratar a entrada se o raio atingir um objeto inesperado. Como as escritas exigem escopo `Self`, verifique se esse bit está presente antes de mover o objeto atingido ou alternar o estado dele.

O enum de escopo do jogo declara `GameInternal` (valor 4), embora nenhum trecho do código atribua esse valor na build atual. A cópia do enum no módulo do CCK omite esse valor. Há relatos de criadores de props sobre erros de acesso ao usar o transform de um jogador ou de um objeto atingido por um raio. Como a build atual não gera esse erro em leituras, se ele ocorrer, verifique se a chamada tentou alterar algum valor ou se o objeto já havia sido destruído.

## Lógica no cliente do proprietário [#owner-only-logic]

Um script de prop é executado em todos os clientes em que o prop está carregado. Como `WasmUtils.GetOwnerContext()` retorna `CVRScriptOwnerContext.Self` no cliente de quem colocou o prop na cena e `Other` nos demais, só leia a entrada, mova o prop e envie mensagens que definem o estado de referência quando o contexto for `Self`. O próprio jogo rejeita `Prop.Destroy()` em clientes com contexto `Other`. A página [Permissões](/wasm/permissions/) descreve todas essas verificações.

## Sincronização de estado para quem carrega o prop depois [#syncing-state-and-late-joiners]

As atualizações da sincronização nativa de props não contam para os limites de envio do script, pois esse mecanismo é independente da rede dos scripts. Ainda não foi possível confirmar pelo código se o jogo sincroniza o movimento da raiz quando apenas o script a move. Criadores relatam que o movimento é sincronizado quando o prop também executa um `CVRParameterStream` no cliente de quem o colocou na cena, por isso teste o comportamento em uma instância antes de depender dele.

As demais decisões do script, como uma seleção, uma pontuação ou uma ordem, ficam no cliente até que o script as envie com `Networking.SendMessage`. Os limites de envio se aplicam a cada máquina virtual de prop, com taxa sustentada de 8 KB/s, picos de até 32 KB e fila de 256 KB. Como o host não mantém um histórico de mensagens, o cliente que carrega o prop depois não recebe o que já foi enviado. Em `Start`, faça a nova cópia solicitar o estado atual a quem colocou o prop na cena, como no exemplo [Prop de dado](/wasm/examples/prop/dice-roller/). A página [Rede](/wasm/networking/#props) detalha esses limites e as regras de descarte de mensagens sem aviso.

## Por que uma chamada não tem efeito nem indica erro? [#why-a-call-silently-does-nothing]

Investigue as causas mais prováveis na ordem indicada.

1. A chamada é exclusiva de mundos e recebe uma implementação vazia no linker de props (`Input`, escrita em `Physics.gravity`, `Instantiate`, `new Material(...)`, `FileStorage`).
2. O jogo não envia o evento em nenhuma circunstância (`OnMouse*`).
3. O método de escrita tenta alterar um objeto fora do prop que contém o script. Essa tentativa lança uma exceção, por isso procure o erro em `Player.log`.
4. A mensagem foi descartada por causa dos limites de envio (`Networking.WillMessageBeDropped` indica com antecedência se haverá descarte).
5. O código é executado na cópia do prop no cliente de outro jogador, e a verificação do contexto de proprietário encerra a função antes que ela execute a ação.

Para falhas que ocorrem durante a build, consulte [Solução de problemas](/wasm/troubleshooting/).

## Custo por quadro [#cost-per-frame]

Para cada chamada, a máquina virtual do prop dispõe de 2 a 50 ms de uma cota de processamento de 500 ms, reposta à taxa de 50 ms por segundo, conforme descrito em [Limites](/wasm/limits/). Todo acesso a um membro do Unity gera uma chamada ao host, inclusive a leitura de cada propriedade de `RaycastHit`, por isso leia `hit.point` uma única vez e armazene o valor em uma variável local. Como `Physics.OverlapSphere`, `OverlapBox` e `OverlapCapsule` alocam um array novo a cada chamada e as consultas de sobreposição não têm variante NonAlloc, use um temporizador, quando possível, para evitar executá-las a cada quadro. Para detectar muitos impactos por quadro, há bindings para `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` e `CapsuleCastNonAlloc`.

Mantenha `Camera.main`, `LocalPlayer.PlayerObject` e o ponto de vista em cache e atualize esses valores a cada um ou dois segundos, pois a câmera principal pode mudar quando o jogador alterna entre o modo desktop e VR. A página [Desempenho](/wasm/performance/) detalha o modelo de custos.

## Tópicos relacionados [#related]

A página de [Exemplos no contexto de prop](/wasm/examples/prop/) ilustra as práticas recomendadas e o que evitar. A referência de [Bindings disponíveis](/wasm/api/bindings-surface/) permite buscar qualquer membro, e [Criação de scripts com ajuda de IA](/wasm/ai-assisted-authoring/) reúne orientações para assistentes de programação.
