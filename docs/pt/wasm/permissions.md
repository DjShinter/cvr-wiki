---
title: Objetos acessíveis a um script
description: "Objetos que scripts WASM do ChilloutVR podem ler e alterar em mundos, props e avatares, chamada restrita ao proprietário e exceção de chamadas recusadas."
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "e08ab2fd2623"
---

Um script pode ler a maioria dos objetos para os quais obtém uma referência, mas só pode alterar objetos do próprio conteúdo. Uma chamada, `Prop.Destroy()`, funciona apenas no cliente que tem a propriedade do conteúdo. Esta página explica quais objetos fazem parte do conteúdo próprio em mundos, props e avatares, o que acontece quando uma chamada é recusada e como escrever código que respeite essas regras.

Essas regras são independentes das [Permissões de mundo](world-permissions.md), em que uma solicitação de permissão permite ao jogador autorizar o mundo a usar armazenamento de arquivos, o ID de usuário ou requisições web.

## Visão geral das regras [#the-rules-at-a-glance]

| | Script de mundo | Script de prop | Script de avatar (build atual do jogo) |
| --- | --- | --- | --- |
| API disponível | Toda a API | Sem criação de objetos, configurações globais, entrada ou serviços de mundo (consulte [Chamadas exclusivas de scripts de mundos](architecture.md#what-only-world-scripts-can-call)) | A mesma de um prop |
| Objetos que pode alterar | Todos os objetos da cena do mundo | Os objetos do próprio prop | Nenhum |
| Objetos que pode ler | Todos os objetos acessíveis, exceto assets de prefab | Os mesmos | Apenas pelos métodos de consulta do CVR sem verificação de acesso |
| `Prop.Destroy()`, única chamada restrita ao proprietário | Permitida em todos os clientes | Apenas no cliente de quem colocou o prop na cena | Nunca |
| `WasmUtils.GetOwnerContext()` | `Any` | `Self` para quem colocou o prop na cena e `Other` nos demais clientes | `None` |

## Conteúdo próprio [#what-counts-as-your-own-content]

Para um script de mundo, o conteúdo próprio engloba todos os objetos da cena do mundo. Jogadores, avatares, props, portais e os objetos que o jogo adiciona para seus menus e sistemas ficam fora da cena do mundo, mesmo quando estão presentes nele. O script de mundo pode ler esses objetos, mas não pode alterá-los.

Para um script de prop, o conteúdo próprio é o objeto que contém o CVR Spawnable e todos os seus descendentes. O mundo, os outros props, os jogadores e os avatares ficam fora desse escopo.

Assets atribuídos a campos no Inspector, como materiais, malhas, texturas e clipes de áudio, fazem parte do conteúdo próprio. Um asset de prefab do projeto fica sem escopo. Toda chamada que verifica o acesso a ele falha, o que impede sua leitura ou uso com `Instantiate`. Coloque o objeto a ser copiado na cena ou no prop (ele pode permanecer inativo) e use uma referência a esse objeto. As cópias criadas com `Instantiate` pertencem ao mesmo conteúdo que o original.

O jogo determina se um objeto pertence ao conteúdo do script na primeira vez que o script obtém uma referência a ele. Essa classificação permanece mesmo que o objeto passe a ter outro pai. `WasmUtils.GetScopeContext(obj)` retorna essa classificação, com `CVRScriptScopeContext.Self` para objetos do próprio conteúdo, `ExternalContent` para os demais objetos acessíveis e `None` para assets de prefab.

## Leitura e alteração de objetos [#reading-and-changing]

A maioria dos acessores de leitura de objetos do Unity, como `transform.position`, `renderer.enabled` e `light.color`, funciona tanto nos objetos do próprio conteúdo quanto nos demais objetos acessíveis. Acessores de escrita e métodos que alteram o estado, como a atribuição a `transform.position`, `SetActive`, `Destroy` e `AudioSource.Play`, só funcionam em objetos do próprio conteúdo. Alguns membros seguem regras diferentes, descritas nas páginas correspondentes da [Referência de tipos](/wasm/api/types/).

A maioria dos métodos de consulta do CVR (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` e os métodos de consulta de `LocalPlayer.CharacterController`) e as chamadas de `Networking` não verificam o acesso. Algumas chamadas do CVR aceitam qualquer alvo, independentemente de quem seja o proprietário. `LocalPlayer.Respawn()`, os métodos de movimento de `LocalPlayer.CharacterController`, `Portal.SetPosition` e `SetRotation` e as chamadas relacionadas a camadas de colisão de `Avatar` e `Prop` funcionam em scripts de mundos e props em todos os clientes. Vale lembrar que um script de prop é executado em todos os clientes que carregaram o prop e permitem a execução dos scripts dele (por padrão, o cliente de quem colocou o prop na cena e os de seus amigos). Uma chamada a `LocalPlayer.CharacterController.MoveTo(...)` sem verificação em um prop move o jogador local de cada um desses clientes. Execute chamadas desse tipo apenas no cliente que deve realizar a ação, por exemplo, ao pressionar um botão, evento executado apenas para quem o pressionou, ou após verificar `WasmUtils.GetOwnerContext()`.

## Chamadas recusadas [#when-a-call-is-refused]

Uma chamada recusada lança uma exceção. Primeiro, o jogo registra a ocorrência no log.

```text
Transform_set_position_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.
```

Em seguida, lança a exceção no script. Na build atual do jogo, a exceção é do tipo `WasmScripting.WasmRemoteException` (em vez de `WasmAccessDeniedException`). Capture `Exception` e leia a mensagem, que identifica a chamada e indica qual regra a impediu.

| Mensagem | Significado |
| --- | --- |
| `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` | O script tentou alterar um objeto fora do próprio conteúdo. |
| `Transform_get_position_1 requires Self or ExternalContent scope, the target object is None.` | O objeto é um asset de prefab, ao qual nenhum script tem acesso. |
| `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.` | A chamada só funciona no cliente do proprietário, neste caso, quem colocou o prop na cena. |
| `Transform_get_position_1 requires Any owner context, this script runs as None.` | Um script de avatar falhou em uma verificação de acesso (veja abaixo). |

A primeira palavra de cada mensagem é o nome que o jogo dá ao membro chamado, com um número no final para distinguir as sobrecargas. `Transform_set_position_1` corresponde ao acessor de escrita de `transform.position`, `Transform_get_position_1` ao de leitura e `Prop_fn_Destroy_1` a `Prop.Destroy()`.

Se o script não capturar a exceção, o restante do evento é ignorado e o módulo registra novamente a exceção como erro (consulte [Execução de scripts](architecture.md#when-your-script-throws)). Os jogadores não veem nada.

Uma chamada indisponível para determinado tipo de conteúdo, como `FileStorage.WriteFile` ou a atribuição a `RenderSettings.fog` em um prop, tem outro comportamento. Ela não lança exceção, não gera log e não tem efeito. Se houver um valor de retorno, ele será o valor padrão do tipo. Verifique o tipo de conteúdo antes de executar essas chamadas, em vez de verificar o resultado depois.

## Scripts de avatar [#avatar-scripts]

Na build atual do jogo, os scripts de avatar são executados sem proprietário em todos os clientes, inclusive no cliente de quem usa o avatar. Nenhuma verificação de acesso aceita esse contexto, por isso todos os membros que fazem essa verificação lançam uma exceção. Isso inclui quase todos os membros do Unity, até mesmo acessores de leitura como `transform.position` e `Time.deltaTime`, além de `Player.GetUsername()`. As chamadas de leitura falham com `... requires Any owner context, this script runs as None.` e as alterações nos objetos do próprio avatar falham com `... requires Self scope, the target object is ExternalContent.`, pois os objetos do avatar também ficam fora do escopo de conteúdo próprio. O modo de teste do CCK no editor não reproduz esse comportamento, então um script de avatar que funciona ali pode falhar no jogo.

Ainda funcionam `Debug.Log` e seus métodos equivalentes, `Object.ToString` e `Object.GetHashCode`, os métodos de consulta do CVR sem verificação de acesso (`Player.GetAllPlayers`, `Player.GetNetworkId`, `Player.GetViewPoint`, os métodos de consulta de `Avatar`, `AvatarPoint`, `Prop` e `Portal`, e `LocalPlayer.PlayerObject`), `WasmUtils.GetOwnerContext()`, as chamadas de `Networking` e os cálculos em C# com `Vector3`, `Quaternion` e `Mathf`. Para qualquer efeito visível ou sincronizado pela rede, transfira a lógica para um prop que quem usa o avatar possa colocar na cena ou encaixar (consulte [Alternância de acessório](/wasm/examples/avatar/accessory-toggle/)).

O script de avatar abaixo usa apenas chamadas que funcionam.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;
using Avatar = CVR.Avatar;

// Avatar script: only CVR getters without an access check work in the current game build.
public partial class AvatarReader : WasmBehaviour
{
    private int frames;

    void Update()
    {
        if (++frames % 600 != 0) return;   // counting frames needs no game call

        Avatar avatar = Avatar.GetCurrentAvatar();
        Player wearer = avatar.GetWearer();
        Vector3 head = wearer.GetViewPoint().GetPointPosition();
        Debug.Log("[AvatarReader] " + avatar.GetName() + " worn by " + wearer.GetNetworkId() + ", head at " + head);

        // transform.position, SetActive, Time.deltaTime and GetUsername throw here.
    }
}
```

## Exemplos práticos [#worked-examples]

### Movimento de partes do próprio prop [#a-prop-moving-its-own-parts]

Um prop pode mover seus objetos filhos e ler qualquer outro objeto. Este script de prop verifica se um objeto pertence ao próprio conteúdo antes de alterá-lo e ainda captura a exceção caso a verificação não seja suficiente.

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class PropMover : WasmBehaviour
{
    public Transform lid;           // a child of this prop
    public Transform somethingElse; // any object, maybe outside the prop

    void Start()
    {
        lid.localPosition += Vector3.up * 0.1f;   // allowed: inside your own content

        Vector3 seen = somethingElse.position;     // reading works on any object you can reach
        if (WasmUtils.GetScopeContext(somethingElse) != CVRScriptScopeContext.Self)
        {
            Debug.Log("[Mover] not ours, only reading it at " + seen);
            return;
        }

        try
        {
            somethingElse.position = seen + Vector3.forward;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Mover] " + e.GetBaseException().Message);
        }
    }
}
```

### Chamadas restritas ao proprietário [#owner-only-calls]

`Prop.Destroy()` é a única chamada restrita ao proprietário. Apenas a cópia do script no cliente de quem colocou o prop na cena ou um script de mundo pode executá-la. No cliente de quem colocou o prop na cena, a chamada exclui o prop para todos. Em qualquer outro cliente, por exemplo, quando um script de mundo responde ao acionamento de um botão por um jogador, a chamada só oculta o prop naquele cliente. Verifique o proprietário primeiro para evitar exceções nos outros clientes.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PropCleaner : WasmBehaviour
{
    [ExternallyVisible]
    public void DeleteThisProp()
    {
        // Only the spawner's copy may delete the prop. Other clients would throw.
        if (WasmUtils.GetOwnerContext() != CVRScriptOwnerContext.Self) return;

        Prop.GetCurrentProp().Destroy();
    }
}
```

### Leitura de jogadores e movimento de objetos do mundo [#a-world-reading-players-and-moving-its-own-objects]

Um script de mundo pode ler todos os jogadores, mas só pode mover objetos do mundo. Neste exemplo, uma seta aponta para o jogador que está na maior altura.

```csharp
using System.Collections.Generic;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PlayerTracker : WasmBehaviour
{
    public Transform pointer;   // an object in this world
    private readonly List<Player> players = new List<Player>();

    void Start()
    {
        // In a world, OnPlayerJoined also reports the players who were already in the
        // instance when you joined, so OnPlayerJoined skips anyone already in the list.
        players.AddRange(Player.GetAllPlayers());
    }

    void OnPlayerJoined(Player player) { if (!players.Contains(player)) players.Add(player); }
    void OnPlayerLeft(Player player)   { players.Remove(player); }

    void Update()
    {
        Player highest = null;
        float best = float.MinValue;
        foreach (Player p in players)
        {
            if (p == null) continue;
            float y = p.GetViewPoint().GetPointPosition().y;   // reading another player is allowed
            if (y > best) { best = y; highest = p; }
        }

        if (highest != null)
            pointer.position = highest.GetViewPoint().GetPointPosition() + Vector3.up * 0.5f;   // writing your own object
    }
}
```

## Orientações para solução de problemas [#rules-of-thumb]

| Sintoma | Causa e solução |
| --- | --- |
| `requires Self scope, the target object is ExternalContent` | O script alterou um objeto fora do próprio conteúdo. Use uma referência a um objeto filho do mundo ou prop que contém o script, ou solicite a alteração ao proprietário pela rede. |
| `the target object is None` | A referência aponta para um asset de prefab. Use uma referência a um objeto da cena ou do prop. |
| `requires Self owner context, this script runs as Other` | A chamada só funciona no cliente de quem colocou o prop na cena. Verifique `WasmUtils.GetOwnerContext()` primeiro ou envie uma mensagem a esse jogador. |
| `this script runs as None` | Um script de avatar falhou em uma verificação de acesso. Use apenas as chamadas descritas em [Scripts de avatar](#avatar-scripts) ou transfira a lógica para um prop. |
| Nenhuma exceção e nenhum efeito | A chamada é exclusiva de mundos e o script está em um prop ou avatar. Use `#if CVR_SCRIPTING_CONTEXT_WORLD` (consulte [Criação de um script WASM](authoring.md#compile-defines)). |
| Funciona no editor, mas falha no jogo | O modo de teste do editor executa todos os scripts como proprietário, com acesso total. Faça o teste no jogo. Para testar código restrito ao proprietário, use uma build enviada e um segundo cliente, pois o conteúdo de Build & Test só existe no cliente local. |

## Tópicos relacionados [#related]

[Execução de scripts](architecture.md) explica os tipos de conteúdo e as referências a objetos, [Permissões de mundo](world-permissions.md) descreve os recursos que dependem da autorização do jogador e [API do CVR](api/cvr-bindings.md) apresenta as regras de cada chamada do CVR.
