---
title: Execução de scripts
description: "Ambiente de execução WASM do ChilloutVR, recursos compartilhados, por que referências a objetos são identificadores, limite por chamada e exceções."
tags: [wasm, architecture]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a2be016b7f87"
---

Ao gerar a build de um mundo, prop ou avatar, o CCK compila todos os scripts desse conteúdo em um único módulo WebAssembly. O jogo executa o módulo em uma sandbox associada ao conteúdo. Esta página explica o que os scripts compartilham, a quais recursos têm acesso, por que as referências a objetos funcionam de forma um pouco diferente do Unity, quanto tempo uma chamada pode durar e como o jogo trata as exceções do código.

## Um módulo por conteúdo [#one-module-per-content]

Cada cópia carregada de um mundo, prop ou avatar recebe uma cópia independente do módulo em execução.

| Conteúdo | Cópias em execução |
| --- | --- |
| Mundo | Uma em cada cliente, enquanto o mundo estiver carregado. |
| Prop | Uma para cada prop colocado na cena, em cada cliente que o carrega e permite a execução de scripts. Duas cópias do mesmo prop não compartilham nada. |
| Avatar | Uma para cada jogador que usa o avatar, em cada cliente que carrega o avatar desse jogador e permite a execução de scripts. |

Todos os scripts de um mesmo conteúdo compartilham o módulo. Eles podem armazenar referências uns aos outros em campos, localizar outros scripts com `GetComponent<T>()`, chamar os métodos públicos uns dos outros e compartilhar campos `static`. Essas chamadas ficam dentro do módulo e têm o mesmo custo de qualquer outra chamada em C#. Scripts de conteúdos diferentes não têm acesso uns aos outros. Um prop não pode chamar um script de mundo, e `GetComponent<T>()` com um tipo de script só encontra scripts do mesmo conteúdo.

O filtro de conteúdo Scripts de cada jogador determina se os scripts de um avatar ou prop são executados no cliente dele. Por padrão, o cliente só executa scripts do próprio avatar e dos próprios props do jogador e dos avatares e props dos amigos (veja [Clientes que executam o código](runtime-lifecycle.md#who-runs-your-code)). Os scripts de mundo sempre são executados.

Como cada cliente executa uma cópia independente, `Start` é executado uma vez em cada cliente, os números aleatórios variam entre clientes e as alterações em um campo só ocorrem no cliente que executou o código. Defina qual cliente tem autoridade (veja [Ciclo de vida em tempo de execução](runtime-lifecycle.md#who-runs-your-code)) e use a [Rede](networking.md) para avisar os demais.

## Recursos acessíveis por scripts [#what-a-script-can-reach]

Três regras determinam se uma chamada funciona.

O tipo de conteúdo determina quais recursos da API estão disponíveis. Os scripts de mundo têm acesso a todos. Scripts de prop e avatar têm acesso a um conjunto menor, sem criação de objetos, configurações globais, entrada e serviços de mundo, descritos abaixo. Uma chamada a um desses recursos em um prop ou avatar compila e é carregada, mas não tem efeito.

A regra de propriedade determina quais objetos podem ser alterados. A maioria dos métodos de consulta funciona com qualquer objeto ao qual o script consiga obter uma referência, mas os métodos de escrita e outros métodos que alteram algo só funcionam em objetos do mesmo conteúdo que o script. A página [Permissões](permissions.md) explica a regra e a exceção lançada quando ela é violada.

Os scripts de avatar são um caso especial na build atual do jogo. Todo membro que verifica a propriedade do objeto lança uma exceção nesses scripts, o que inclui quase todos os membros do Unity. Veja [Scripts de avatar](permissions.md#avatar-scripts).

### Chamadas exclusivas de scripts de mundo [#what-only-world-scripts-can-call]

| Grupo | Membros |
| --- | --- |
| Entrada e processamento na GPU | `Input`, `Graphics` (props mantêm a sobrecarga de doze argumentos de `Graphics.DrawMeshInstanced` que termina em `Camera`, `LightProbeUsage` e `LightProbeProxyVolume`), `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. |
| Criação de objetos | `Object.Instantiate`, `GameObject.AddComponent` para componentes do Unity e construtores como `new GameObject`, `new Material`, `new Mesh`, `new RenderTexture`, a maioria das sobrecargas de `new Texture2D`, `RenderTexture.GetTemporary`, `Sprite.Create`, `AudioClip.Create`. |
| Configurações globais | Métodos de escrita de `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, configurações de sombras de `QualitySettings`, `Random.InitState`, dados e ligações da NavMesh, `NavMeshSurface.BuildNavMesh`. |
| Renderização sob demanda | `Camera.Render` e suas variantes, buffers de comandos da câmera, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels`, `GraphicsBuffer.SetData` e `GetData`. |
| Serviços do CVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

Na build atual do jogo, adicionar um script do próprio conteúdo com `gameObject.AddComponent<MyScript>()` lança uma exceção em scripts de mundo e prop, e o log mostra `WasmUtils_fn_AddWasmBehaviour_1 threw NullReferenceException, dispatching to the wasm module to handle.` Adicione o script ao objeto no Unity, desativado se necessário, e ative-o pelo código. Os detalhes por tipo estão em [Bindings disponíveis](api/bindings-surface.mdx).

Uma chamada exclusiva de mundos em um prop ou avatar retorna um valor padrão, como `0`, `false`, um vetor zerado ou `null`. Se o retorno for um objeto, a referência retornada é diferente de `null`, mas não aponta para um objeto utilizável. A primeira chamada nessa referência falha ou atua sobre o objeto errado. Exclua essas chamadas das compilações para props e avatares com `#if CVR_SCRIPTING_CONTEXT_WORLD` (veja [Criação de um script WASM](authoring.md#compile-defines)) para evitar depender da verificação do resultado.

## Identificadores internos de objetos [#object-references-are-handles]

Um `GameObject`, `Transform`, `Player` ou outro objeto do jogo em um script é representado por um pequeno identificador interno que o jogo consulta a cada chamada. Isso tem três consequências.

`obj == null` e `if (obj)` consultam o jogo para saber se o objeto ainda existe. Quando o objeto é destruído, `obj == null` é verdadeiro e `if (obj)` é falso, como no Unity. `obj is null`, `obj?.Member` e `obj ?? other` verificam apenas a referência em C# e não detectam objetos destruídos. Cada comparação `== null` de um objeto do jogo gera uma chamada ao jogo, então evite executá-la milhares de vezes por quadro.

Duas referências ao mesmo objeto são iguais na comparação com `==`, mesmo que tenham sido obtidas em chamadas diferentes. `ReferenceEquals` não funciona nesse caso.

Um identificador interno só é válido no módulo em execução que o recebeu. Não o salve com `FileStorage` nem envie seu valor em uma mensagem de rede. Os identificadores são diferentes em outro cliente ou no mesmo cliente após recarregar o conteúdo. Envie um valor estável, como `player.GetNetworkId()`, o índice de um objeto filho ou um índice em um campo do tipo array.

Este script de prop ou mundo mantém uma referência a um `Player` durante a execução e envia apenas o ID de rede do jogador:

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class LastPresser : WasmBehaviour
{
    public GameObject marker;    // a child of this prop or world
    private Player lastPresser;  // fine to keep while the module runs

    [ExternallyVisible]
    public void Press()
    {
        lastPresser = LocalPlayer.PlayerObject;

        // Send a stable id, never the Player or GameObject reference itself.
        BufferWriter writer = new BufferWriter();
        writer.Write(lastPresser.GetNetworkId());
        Networking.SendMessage(writer, null, SendType.Reliable);
    }

    void Update()
    {
        // == null asks the game, so it is also true once the object is destroyed.
        if (marker == null) return;
        marker.SetActive(lastPresser != null);
    }
}
```

## Uma thread e uma chamada por vez [#one-thread-one-call-at-a-time]

O jogo chama o módulo a partir da thread principal do Unity, uma chamada por vez, e o módulo não tem threads próprias. Não é necessário usar bloqueios de sincronização, mas também não é possível aguardar dentro de uma chamada. `StartCoroutine`, `Invoke` e `InvokeRepeating` não existem e não compilam. Um método `async` que precisa aguardar em um `await` não tem como ser retomado depois, porque o jogo só executa o módulo ao enviar um evento. Distribua o trabalho entre vários quadros em `Update` usando temporizadores do próprio script.

Toda chamada com binding verifica se é executada na thread principal e, caso contrário, lança `InvalidOperationException` com a mensagem `<member> must be called from the main thread.` Isso não ocorre no código de eventos executado normalmente.

## Limite de processamento [#the-time-budget]

Cada chamada ao módulo, como um `Update` para todos os scripts ou um evento de gatilho, tem um limite de tempo. O limite é calculado a partir de uma cota de processamento que se recompõe ao longo do tempo.

| | Mundo | Prop ou avatar |
| --- | --- | --- |
| Duração máxima de uma chamada | 200 ms | 50 ms |
| Limite mínimo quando a cota se esgota | 10 ms | 2 ms |
| Reposição da cota | 200 ms por segundo | 50 ms por segundo |
| Capacidade da cota | 10 s | 0,5 s |

Em média, um script de mundo pode usar 20% do tempo real e um script de prop ou avatar, 5%. Até a execução do primeiro quadro do conteúdo, uma chamada pode usar a cota inteira, o que dá mais tempo ao carregamento e às primeiras chamadas de `Start`. A contagem começa quando o jogo entra no módulo e termina quando a chamada retorna, então o tempo gasto nas chamadas ao jogo também conta. Veja os detalhes em [Limites](limits.md#compute-budget).

Quando uma chamada ultrapassa o limite, o jogo a interrompe imediatamente. Nada depois daquele ponto é executado, inclusive `catch` e `finally`, e os scripts cuja vez ainda não chegou perdem essa chamada. O jogo registra uma `TrapException` no log e continua enviando eventos, mas um módulo interrompido no meio do código não se recupera. Toda chamada posterior a esse conteúdo falha imediatamente com outra `TrapException`, então nenhum de seus scripts volta a ser executado até que o conteúdo seja carregado novamente. Considere esse limite absoluto, pois excedê-lo tem consequências além da perda de um quadro. Se o limite for atingido enquanto o jogo cria os scripts e aplica os valores do Inspector, ele também deixa de enviar eventos (veja abaixo).

## Tratamento de exceções [#when-your-script-throws]

O que acontece com uma exceção não capturada depende de onde ela é lançada.

| Origem da exceção | Resultado |
| --- | --- |
| Um evento individual como `Start`, `OnTriggerEnter` ou um método chamado por um botão | A chamada termina, o módulo registra a exceção como erro no log e o script continua em execução. |
| Um evento de quadro como `Update`, `LateUpdate`, `FixedUpdate` ou um evento `Post`, ou um evento enviado a todos os scripts de uma vez, como `OnPlayerJoined`, `OnPropSpawned` ou `OnInputReady` | A chamada termina de uma vez para todos os scripts do conteúdo. Os scripts cuja vez ainda não chegou perdem esse evento no quadro atual (veja [Ordem de execução](events.md#execution-order)). Tudo volta a ser executado na próxima chamada. |
| Um construtor, um inicializador de campo ou `OnAfterDeserialize` | O módulo inteiro para. O log mostra `WasmVM threw a trap exception:` e nenhum script do conteúdo recebe outro evento até que ele seja carregado novamente. |

Os componentes continuam ativados em todos os casos, sem nenhuma indicação para os jogadores. Proteja o código sujeito a falhas com `try` e `catch` e mantenha os construtores e inicializadores de campos simples. Faça a inicialização em `Awake` ou `Start`.

Quando uma chamada ao jogo falha, por exemplo ao alterar um objeto que não pertence ao conteúdo do script, o jogo registra `<member> threw <ExceptionType>, dispatching to the wasm module to handle.` no log e depois lança uma exceção no script. Na build atual do jogo, essa exceção sempre é do tipo `WasmScripting.WasmRemoteException`, independentemente do tipo lançado pelo jogo. Por isso, `catch (WasmAccessDeniedException)` nunca conseguiria capturá-la e nem chega a compilar. Na build WASM essa classe não está no namespace `WasmScripting`, então a compilação do CCK falha com `CS0246`. `WasmRemoteException` existe apenas no módulo, de modo que a compilação do próprio Unity falha quando o tipo é mencionado. Capture `Exception` e leia a mensagem, que é a mesma do jogo, como `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Em uma build Debug, toda exceção dentro de um bloco `try` chega ao `catch` encapsulada em outra exceção (veja [Pipeline de build](build-pipeline.md#debug-and-release-builds)). Use `e.GetBaseException()` para obter a mesma exceção nas duas builds:

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class SafeCall : WasmBehaviour
{
    public Transform target;

    void Start()
    {
        try
        {
            target.position += Vector3.up;
        }
        catch (Exception e)
        {
            // The same exception in Debug and Release builds.
            Exception cause = e.GetBaseException();
            Debug.LogWarning("[SafeCall] could not move " + target.name + ": " + cause.Message);
        }
    }
}
```

Para interromper o módulo de propósito, chame `CVR.CVRUtils.CrashVM()`. O jogo registra `Purposely crashing the WasmVM.` no log e deixa de enviar eventos ao conteúdo. A classe existe apenas no módulo e está ausente no editor do Unity, então coloque a chamada dentro de `#if CVR_SCRIPTING_ENVIRONMENT`.

## Reflexão desativada [#reflection-is-off]

O CCK compila o módulo sem os metadados de reflexão, o que reduz seu tamanho. O código que busca tipos ou membros pelo nome em tempo de execução, como `Type.GetType`, `GetMethod` ou `Activator.CreateInstance`, não funciona. Use um `switch` ou uma tabela de delegates. É possível também ativar Enable Reflection no descritor de projeto, o que aumenta consideravelmente o tamanho do módulo (veja [Pipeline de build](build-pipeline.md#project-descriptor)).

## Tópicos relacionados [#related]

[Ciclo de vida em tempo de execução](runtime-lifecycle.md) explica quando cada parte do script é executada. [Permissões](permissions.md) descreve a regra de propriedade, [Eventos](events.md) reúne os eventos disponíveis e [Limites](limits.md) informa os limites de tempo, armazenamento e rede.
