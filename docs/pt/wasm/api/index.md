---
title: Referência da API
description: "Chamadas em scripts WASM do ChilloutVR, indicadores de disponibilidade por tipo de conteúdo nas páginas de tipos, objetos alteráveis e chamadas recusadas."
tags: [wasm, api, reference]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "39eabaf4caf3"
---

Além dos recursos da própria linguagem C#, scripts `WasmBehaviour` podem usar a API do ChilloutVR, as funções auxiliares de `WasmScripting` e grande parte da API do Unity. Esta página descreve o conteúdo de cada parte da API, os indicadores de disponibilidade nas páginas de tipos, os objetos que o script pode alterar e o que acontece quando uma chamada não funciona no contexto de execução.

Esta seção descreve o CCK 4.0.3-Preview.2-WASM (módulo WASM 0.0.86 do CCK) e a build public-scripting de 2026-12-31 (build 27800895).

## Chamadas disponíveis [#what-you-can-call]

| Parte da API | Namespaces | Conteúdo | Referência |
| --- | --- | --- | --- |
| API do ChilloutVR | `CVR` | `Player`, `LocalPlayer`, `LocalPlayer.CharacterController`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`, `World`, `WorldSettings`, `CVRInput`, além de `Networking` e `SendType` (em `CVR` na build e em `WasmScripting` no Unity, portanto importe ambos os namespaces) | [API do CVR](cvr-bindings.md) |
| Funções auxiliares para scripts | `WasmScripting` | `WasmBehaviour`, `FileStorage`, `WorldPermissions`, `WasmUtils`, `BufferWriter`, `BufferReader` e os atributos de serialização e eventos | [API do CVR](cvr-bindings.md), [BufferReader e BufferWriter](buffer-reader-writer.md), [Atributos disponíveis](available-attributes.md) |
| API do Unity | `UnityEngine`, `UnityEngine.UI`, `TMPro`, `UnityEngine.AI`, `Unity.AI.Navigation`, `UnityEngine.Animations`, `UnityEngine.Rendering`, `UnityEngine.Playables`, `UnityEngine.EventSystems` | Cerca de 320 tipos, incluindo transforms, física, renderização, áudio, animação, UI, texto e navegação | [API exposta do UnityEngine](unity-surface.md), [Referência de tipos](/wasm/api/types/), [Bindings disponíveis](bindings-surface.mdx) |
| C# puro | `System` e o restante do .NET | Matemática, strings, coleções, LINQ e tipos por valor do Unity, como `Vector3`, `Quaternion` e `Color` | Executados dentro do script, sem chamadas ao jogo, portanto funcionam em qualquer tipo de conteúdo |

Os demais recursos, como `Application`, `PlayerPrefs` e corrotinas, estão indisponíveis. A página [APIs não expostas](not-exposed.md) reúne as limitações mais comuns e as alternativas.

## Código compatível com o Unity e a build [#write-code-that-compiles-in-unity-and-in-the-build]

O script passa por duas compilações. O Unity compila o código com a versão da API incluída no CCK, o que permite editá-lo e preencher os campos no Inspector. Durante a build, o CCK compila novamente o código com a API usada pelo jogo, do módulo WASM 0.0.86 do CCK. A segunda compilação é a que determina se o código pode ser usado no jogo, e as duas APIs têm diferenças.

| No Unity | Na build | Procedimento |
| --- | --- | --- |
| Membros do Unity sem binding, como `StartCoroutine`, `Invoke`, `Application`, `PlayerPrefs`, `Resources`, `[TextArea]`, `[ContextMenu]` | Ausentes. A build falha, geralmente com CS0103, CS0117, CS0246 ou CS1061 | Evite esses membros. Coloque os atributos exclusivos do Unity dentro de `#if !CVR_SCRIPTING_ENVIRONMENT` |
| `Networking` e `SendType` ficam em `WasmScripting` | Ficam em `CVR` | Escreva `using CVR;` e `using WasmScripting;` e use os nomes curtos |
| `WasmAccessDeniedException` existe | Ausente com esse nome | Capture `Exception`, conforme [Exceções que podem ser capturadas](#errors-you-can-catch) |
| `CVRFile.Bytes` é um `byte[]` | É um `Span<byte>` | Use o valor como um span |
| `CVR.CVRCamera` existe | Ausente | Evite o tipo. Consulte [Câmeras do CVR](cvr-camera.md) |
| `CVR.CVRClone`, `CVR.CVRUtils`, `CVR.WasmVM` estão ausentes | Existem | Coloque o código que usa esses tipos dentro de `#if CVR_SCRIPTING_ENVIRONMENT`. Apenas `CVRUtils.CrashVM()` produz algum efeito, conforme [Limites](../limits.md#what-a-call-that-runs-over-does) |
| `CVRLayers` fica em `ABI_RC.Core` | É `CVR.CVRLayers` | Use os números de camada da página [Camadas](/cck/layers#the-layer-table) |

Há um conflito de nomes nos dois ambientes. Ao combinar `using CVR;` e `using UnityEngine;`, `Avatar` pode designar tanto `CVR.Avatar` quanto `UnityEngine.Avatar`. Escreva `CVR.Avatar` para evitar o erro de compilação CS0104.

A build também define um dos símbolos `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` ou `CVR_SCRIPTING_CONTEXT_AVATAR`, conforme o tipo de conteúdo. Assim, `#if CVR_SCRIPTING_CONTEXT_WORLD` exclui de um prop o código exclusivo de mundos. O Unity não define nenhum desses símbolos, e `WasmUtils.GetObjectContext()` informa o mesmo contexto em tempo de execução.

`CVR_SCRIPTING_ENVIRONMENT` é definida em toda build e nunca no Unity. Assim, `#if CVR_SCRIPTING_ENVIRONMENT` oculta do Unity os nomes exclusivos da build, e `#if !CVR_SCRIPTING_ENVIRONMENT` exclui da build o código exclusivo do Unity (consulte [Símbolos de compilação](../authoring.md#compile-defines)).

## Leitura das páginas de tipos [#reading-a-type-page]

Cada tipo com binding tem uma página na [Referência de tipos](/wasm/api/types/). Cada membro apresenta três indicadores de disponibilidade, um para scripts de mundos, um para scripts de props e outro para scripts de avatares.

| Indicador | Significado |
| --- | --- |
| Funciona (Works) | A chamada funciona. A coluna Access informa quais objetos ela aceita |
| Limitado (Limited) | Apenas algumas sobrecargas, ou apenas a leitura ou a escrita, funcionam nesse contexto |
| Sem efeito (Does nothing) | O membro é exclusivo de mundos. Em props ou avatares, compila, mas não produz efeito e retorna um valor padrão |
| Lança exceção (Throws) | A chamada lança uma exceção nesse contexto. Em avatares, isso vale para todos os membros com verificação de acesso |

| Access | Significado |
| --- | --- |
| none | Sem verificação, portanto também funciona em scripts de avatares |
| any target | Aceita qualquer objeto. Nunca lança exceção em mundos e props e sempre lança em avatares |
| own or other content | Aceita objetos do mesmo conteúdo que o script e de outros conteúdos na cena. Um asset de prefab provoca uma exceção |
| own content only | Lança exceção se o objeto não pertencer ao mesmo conteúdo que o script |
| spawner's copy only | Em um prop, apenas a cópia do script executada para quem colocou o prop na cena pode fazer a chamada. Scripts de mundos sempre passam na verificação |

A leitura e a escrita de uma mesma propriedade costumam ter regras diferentes. A leitura de `Transform.position` aceita objetos de outros conteúdos, mas a escrita exige que o objeto pertença ao mesmo conteúdo que o script. A página [Bindings disponíveis](bindings-surface.mdx) permite consultar essas informações de todos os membros em uma única busca e também indica se o jogo mantém cada tipo de componente em avatares, props e mundos.

## Objetos do mesmo conteúdo que o script [#your-own-content]

A maioria das chamadas que acessam um objeto verifica primeiro a qual conteúdo ele pertence.

| Script em | Objetos do mesmo conteúdo |
| --- | --- |
| Um mundo | Todos os objetos da cena do próprio mundo, incluindo os objetos que o script cria nela |
| Um prop | O objeto raiz do prop e todos os seus descendentes |
| Um avatar | Nenhum objeto utilizável na build atual do jogo, conforme descrito a seguir |

Os demais objetos pertencem a outros conteúdos, como jogadores e seus avatares, outros props, portais e objetos do próprio jogo. Em geral, é possível ler dados de outros conteúdos, mas tentar alterá-los lança uma exceção. Assets de prefab que não estão em nenhuma cena são recusados em qualquer chamada, inclusive de leitura e de `Instantiate`. Para criar cópias em um mundo, mantenha um objeto desativado como modelo na cena e instancie esse objeto. Membros estáticos como `Physics.Raycast` ou `Time.time` não têm alvo, portanto dependem apenas do contexto em que o script é executado.

Scripts de props são executados em cada cliente que tem o prop carregado e cujo filtro de conteúdo Scripts permite a execução (por padrão, os clientes de quem colocou o prop na cena e dos amigos desse jogador). A cópia no computador de quem colocou o prop na cena tem o contexto de proprietário, ao contrário das demais cópias. Algumas chamadas, como `Prop.Destroy()`, são reservadas à cópia do proprietário. `WasmUtils.GetOwnerContext()` informa o contexto da cópia em execução. Scripts de mundos também são executados em todos os clientes e passam em todas as verificações de proprietário.

Scripts de avatares são carregados e executados, mas a build atual do jogo não lhes atribui proprietário, por isso toda chamada com verificação de acesso lança uma exceção. Isso inclui todos os membros do Unity, exceto `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.ToString` e `Object.GetHashCode`, e todas as chamadas do CVR que alteram algo. Os recursos do C# puro, a maioria dos métodos de consulta do CVR (exceto `Player.GetUserId()` e `GetUsername()`), `Networking`, `CVRInput` e as verificações com `== null` continuam funcionando. As páginas de tipos indicam a disponibilidade de cada membro.

Para verificar o acesso antes de alterar um objeto, chame `WasmUtils.GetScopeContext(obj)`. O método retorna `Self` para objetos do mesmo conteúdo que o script, `ExternalContent` para os demais objetos e `None` para assets de prefab. O script de mundo ou prop a seguir gira qualquer objeto atribuído ao campo, desde que pertença ao mesmo mundo ou prop.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class SafeRotator : WasmBehaviour
{
    public Transform target;   // any object, set in the inspector

    void Update()
    {
        if (target == null) return;   // never set, or destroyed since

        // Only change objects that belong to this world or prop.
        if (WasmUtils.GetScopeContext(target) != CVRScriptScopeContext.Self) return;

        try
        {
            target.Rotate(0f, 45f * Time.deltaTime, 0f);
        }
        catch (Exception e)
        {
            Exception cause = e.GetBaseException();   // debug builds wrap the error, see below
            Debug.LogWarning("SafeRotator stopped: " + cause.Message);
            target = null;
        }
    }
}
```

O Play Mode do Unity não testa essas regras. No editor, o CCK trata todos os objetos como parte do mesmo conteúdo que o script e considera todos os scripts proprietários. Assim, uma chamada que lança exceção no jogo funciona normalmente no editor. Teste scripts de mundos no jogo com Build & Test. Como Build & Test não coloca props na cena na build atual do jogo, envie o prop, coloque-o na cena e teste novamente em um segundo cliente que não o tenha colocado na cena. Esse cliente só executa o script do prop se o jogador for amigo de quem o colocou na cena ou tiver definido o filtro Scripts de props como Show.

## Chamadas que não funcionam no contexto do script [#when-a-call-does-not-work-where-you-are]

Há quatro resultados possíveis, dos quais apenas o primeiro se manifesta durante a build.

| Resultado | Quando ocorre | O que aparece |
| --- | --- | --- |
| A build falha | O membro não existe na API da build | Um erro de C# na saída da build do CCK, geralmente CS0103, CS0117, CS0246 ou CS1061, embora o Unity tenha compilado o script |
| A chamada não produz efeito | Um membro exclusivo de mundos é chamado por um script de prop ou avatar | Nenhum erro. Números retornam como 0, `bool` como false e estruturas retornam zeradas. Strings e arrays de membros do Unity retornam `null`, enquanto membros do CVR, como `FileStorage`, retornam valores vazios. Uma chamada que deveria retornar um objeto retorna `null` ou um objeto diferente de `null` que não representa um objeto real. Usá-lo lança `Handle resolves to ..., expected ...` ou faz a chamada agir sobre outro objeto do mesmo conteúdo que o script |
| A chamada lança uma exceção | Uma verificação de acesso falha, um limite é atingido ou o membro não está implementado | Uma exceção com a mensagem do jogo, conforme descrito a seguir |
| A execução do script é interrompida | Uma chamada excede seu limite de tempo | Consulte [Limites](../limits.md) |

Código compartilhado que possa ser executado em um prop deve verificar `WasmUtils.GetObjectContext()` antes de chamar um membro exclusivo de mundos, pois depois da chamada não há indicação de que ela deixou de produzir efeito.

### Exceções que podem ser capturadas [#errors-you-can-catch]

Estas são as mensagens mais comuns.

| Mensagem | Causa |
| --- | --- |
| `... requires Self scope, the target object is ExternalContent.` | O script tentou alterar um objeto de outro conteúdo |
| `... requires Self or ExternalContent scope, the target object is None.` | O objeto é um asset de prefab |
| `... requires Any owner context, this script runs as None.` | Um script de avatar chamou um membro com verificação de acesso |
| `... requires Self owner context, this script runs as Other.` | Uma cópia do prop executada para outro jogador chamou um membro exclusivo do proprietário |
| `The method or operation is not implemented.` | O membro existe, mas ainda não está implementado (`World`, `Player.SetOriginPosition`) |
| `Texture dimensions are out of range ...`, `Physics.gravity magnitude is capped at 1000.` e outras | Um limite de segurança, conforme [Limites e regras de segurança](unity-surface.md#limits-and-safety-rules) |
| `File Storage API is currently not permitted. ...` | O jogador não concedeu a permissão de armazenamento de arquivos |

A primeira palavra de uma mensagem de acesso identifica o membro na notação do jogo, por exemplo, `Transform_set_position_1` para o método de escrita de `Transform.position`.

O valor recebido pelo `catch` depende da forma de compilação. Em uma build normal (Build & Test ou envio), todo erro informado pelo jogo chega como uma `WasmScripting.WasmRemoteException` com a mensagem acima. Esse tipo só existe na build, portanto o Unity não consegue compilar um `catch` para ele. Em uma build de depuração (Play Mode do Unity ou com a depuração habilitada no `CCKWasmProjectDescriptor`), o CCK encapsula toda exceção lançada dentro de um `try` antes de ela chegar ao `catch`, incluindo erros do próprio código do script. Nesse caso, `e.Message` não contém a mensagem real (a exceção que encapsula a original não tem mensagem própria e, se a reflexão estiver desabilitada, aparece algo como `Exception_WasThrown, ...`), e a exceção original está em `e.InnerException`. Por isso, capture `Exception`, sem especificar um tipo mais restrito, e leia `e.GetBaseException().Message`, como no exemplo acima. Um `catch` tipado, como `catch (IndexOutOfRangeException)`, captura a exceção correspondente em uma build normal, mas nunca em uma build de depuração.

O jogo também grava no log uma linha como `Transform_set_position_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.` e a exceção completa, independentemente de o script capturá-la. Exceções não capturadas também são registradas (quando ocorrem em `OnWorldPermissionsChanged`, aparecem como uma `TrapException`, conforme [Permissões do mundo](../world-permissions.md#when-your-script-learns-the-answer)). Em um evento destinado a todos os scripts do conteúdo, como `Update`, a exceção também encerra o evento para os demais scripts. Os comportamentos do mesmo mundo ou prop que ainda aguardavam `Update` deixam de recebê-lo naquele quadro.

### Referências a objetos [#objects-you-hold]

Os objetos obtidos pela API são referências a objetos do jogo, mantidas em uma tabela associada ao script no cliente local. Verifique essas referências com `== null`, que consulta o jogo para saber se o objeto ainda existe. Já `is null`, `?.` e `??` só verificam a variável C#. Um objeto destruído é considerado igual a `null`, e chamadas sobre ele lançam exceções.

Uma referência só tem significado dentro do script no cliente local, portanto nunca a grave no armazenamento de arquivos nem a envie em uma mensagem de rede. Envie um valor estável, como `Player.GetNetworkId()` ou um índice em um array de objetos do mesmo conteúdo que o script. Os arrays retornados, como os de `Player.GetAllPlayers()` ou `GetComponents<T>()`, são cópias produzidas no momento da chamada. Faça uma nova chamada quando precisar de dados atualizados e mantenha os resultados em campos para evitar consultas a cada quadro (consulte [Desempenho](../performance.md)).

Todo o código do script é executado na thread principal do jogo, dentro do evento que o chamou. A reflexão fica desabilitada, a menos que seja habilitada no `CCKWasmProjectDescriptor`, o que aumenta bastante o tamanho do módulo.

## Referência por assunto [#where-to-find-each-area]

| Objetivo | Página |
| --- | --- |
| Encontrar jogadores, props, avatares e portais | [API do CVR](cvr-bindings.md) |
| Mover o jogador local, alterar a velocidade, o salto ou a gravidade | [LocalPlayer.CharacterController](character-controller.md) |
| Ler ou substituir os comandos do jogador | [Entrada do CVR](cvr-input.md) |
| Ocultar props ou outros jogadores | [Configurações do mundo](world-settings.md) |
| Usar a câmera do jogador ou câmeras do conteúdo | [Câmeras do CVR](cvr-camera.md) |
| Enviar dados a outros jogadores | [Rede](../networking.md) e [BufferReader e BufferWriter](buffer-reader-writer.md) |
| Salvar dados entre visitas | [Armazenamento de arquivos](../file-storage.md) e [Permissões do mundo](../world-permissions.md) |
| Definir campos no Inspector e chamar métodos por botões | [Atributos disponíveis](available-attributes.md) e [Serialização](../serialization.md) |
| Reagir à entrada de jogadores na instância, a gatilhos e aos comandos do jogador | [Eventos](../events.md) |
| Usar tipos do Unity e conhecer seus limites | [API exposta do UnityEngine](unity-surface.md) |
| Identificar por que um recurso está ausente | [APIs não expostas](not-exposed.md) |
| Consultar um membro específico | [Referência de tipos](/wasm/api/types/) ou [Bindings disponíveis](bindings-surface.mdx) |
