---
title: Redirecionamento de eventos do Unity
description: Durante a build, o CCK redireciona os listeners persistentes do Unity para que controles como Button, Toggle e Slider possam chamar métodos de comportamentos WASM.
tags: [wasm, unity-events]
source: "WasmBuildProcessor (Assembly-CSharp-Editor.dll)"
sourceHash: "7343b063ca07"
---

Quando um botão é vinculado a um script no Inspector, o Unity registra a configuração em um `UnityEvent`, mecanismo usado por `Button.onClick`, `Slider.onValueChanged`, gatilhos do CCK e outros eventos. O registro é uma chamada persistente, cujos dados serializados identificam um `Object` específico e o nome do método. Durante a build, o CCK substitui cada `WasmBehaviour` e redireciona todas as chamadas persistentes que tinham esse comportamento como alvo. A chamada passa a apontar para o `WasmRuntimeBehaviour` correspondente e a usar um dos métodos de encaminhamento predefinidos, que invocam pelo nome o método no módulo WASM.

## Tabela de redirecionamento [#the-rewrite-map]

O CCK consulta `WasmBuildProcessor.RewireMap` para selecionar os métodos de escrita e de disparo de acordo com o tipo do argumento.

| Tipo do argumento original (`m_Mode`) | Método de escrita | Método de disparo | Campo do argumento serializado |
| --- | --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject` | `m_ObjectArgument` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt` | `m_IntArgument` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat` | `m_FloatArgument` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString` | `m_StringArgument` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool` | `m_BoolArgument` |

O campo `m_Mode` recebe um dos valores do enum `PersistentListenerMode` do Unity.

| Valor | Nome | Ação |
| --- | --- | --- |
| 0 | EventDefined | Usa o tipo de argumento genérico do evento. A chamada passa a usar o par de métodos de escrita e disparo correspondente. Se não houver argumento, usa apenas `TriggerScriptEvent`. |
| 1 | Void | Sem argumento. O redirecionamento gera uma única chamada a `TriggerScriptEvent("MethodName")`. |
| 2 | Object | A chamada passa a usar `set__InternalEventObjectArg` + `TriggerScriptEventObject`. |
| 3 | Int | `set__InternalEventIntArg` + `TriggerScriptEventInt`. |
| 4 | Float | `set__InternalEventFloatArg` + `TriggerScriptEventFloat`. |
| 5 | String | `set__InternalEventStringArg` + `TriggerScriptEventString`. |
| 6 | Bool | `set__InternalEventBoolArg` + `TriggerScriptEventBool`. |

## Sequência de duas chamadas [#the-two-call-pattern]

Quando o modo prevê um argumento, o processador de build substitui a chamada serializada por duas chamadas consecutivas.

1. O método de escrita `set__InternalEventXxxArg(value)` armazena no comportamento em tempo de execução o argumento fixo ou o valor fornecido pelo evento.
2. O método de disparo `TriggerScriptEventXxx("MethodName")` encaminha a chamada ao módulo, que recupera o valor armazenado e o passa ao método chamado.

O modo da chamada de escrita identifica o tipo do argumento original (de 2 a 6), enquanto o da chamada de disparo é sempre `5` (String), pois o argumento serializado dessa chamada contém o nome do método.

## Argumentos fixos e argumentos definidos pelo evento [#hardcoded-vs-event-defined-arguments]

Se o argumento for fixo, como o valor `42` informado no Inspector para um evento que recebe um inteiro, ele fica gravado na chamada persistente serializada. Nesse caso, `isHardcoded = true`, e o método de escrita recebe exatamente o valor gravado.

Quando o próprio evento fornece o argumento, como o valor atual passado por `Slider.onValueChanged(float)`, o valor só chega no momento da chamada. Nesse caso, `isHardcoded = false`, e o CCK zera na build o campo do argumento da chamada de escrita, que o ambiente de execução preenche quando o evento é disparado.

## `m_TargetAssemblyTypeName` [#m_targetassemblytypename]

Ao redirecionar a chamada, o CCK preenche esse campo com `"WasmScripting.WasmRuntimeBehaviour, Assembly-CSharp"`, o nome totalmente qualificado do tipo do comportamento no host. Com esse nome, o Unity localiza o método por reflexão em tempo de execução mesmo sem o MonoScript original.

## Atributo obrigatório `[ExternallyVisible]` [#externallyvisible-is-required]

O atributo `WasmScripting.ExternallyVisibleAttribute` marca um método como acessível fora do módulo WASM. Desde a Preview.11-WASM, o host só pode chamar um método pelo nome se ele tiver `WasmScripting.ExternallyVisibleAttribute`, e a chamada passa por `TriggerScriptEvent(methodName)`.

Por isso, todo método associado a um listener persistente de UnityEvent, entre eles os de Button.onClick, Toggle.onValueChanged, Slider.onValueChanged, eventos de animação e CVRInteractable, precisa ser `public` e ter o atributo `[ExternallyVisible]`.

```csharp
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { /* wired to Button.onClick in inspector */ }
}
```

### Métodos que exigem o atributo [#what-needs-the-attribute]

Use o atributo nos métodos referenciados por listeners persistentes de UnityEvent, inclusive quando o listener não passa argumentos (`UnityEngine.UI.Button.onClick`), e em qualquer método que o host chame pelo nome. Isso inclui chamadas de `CVRInteractable`, eventos de `CVRPointer` encaminhados por `TriggerScriptEvent` e callbacks de eventos de animação, entre outros.

### Métodos que dispensam o atributo [#what-doesnt]

Os métodos do ciclo de vida do Unity (`Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`, `OnDestroy` e as famílias `OnTrigger*` e `OnCollision*`) dispensam o atributo porque `WasmBuildProcessor.ScanForUnityEvents` os localiza pelos nomes de um enum. Para os eventos do jogo (`OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnPropSpawned/Despawned`, `OnPlayerTriggerEnter/Stay/Exit`, `OnPlayerCollisionEnter/Stay/Exit`, `OnPropTrigger*`, `OnPropCollision*`, `OnPortalCreated/Destroyed`, `OnInstanceOwnerChange`, `OnInputReady`, `OnWorldPermissionsChanged`), `ScanForGameEvents` faz a mesma busca, que inclui `OnInstanceOwnerChange`. Como `Networking.GetInstanceOwner()` não retorna um jogador real na build atual do jogo, defina a autoridade pelo padrão descrito em [Rede](networking.md#authority-patterns), sem depender do proprietário da instância.

As inscrições por delegate, como `Networking.OnReceiveMessage += HandleMessage`, também dispensam o atributo porque o host chama o método pelo ponteiro do delegate, sem consultar o código de encaminhamento de eventos para procurá-lo pelo nome. As chamadas diretas entre comportamentos na mesma máquina virtual (`other.RunMethod()`) também dispensam o atributo, pois são chamadas C# comuns que permanecem dentro do módulo.

### Por que o clique não executa o método nem gera erro? [#failure-mode]

Se faltar o atributo no método associado a um UnityEvent, o editor e a build seguem sem apontar erro. O CCK ainda substitui o listener por `TriggerScriptEvent("YourMethod")`. Como as ferramentas de compilação do CCK não geram uma entrada para esse nome no código que encaminha eventos no módulo, a chamada fica sem efeito e sem erro em tempo de execução. O vínculo continua visível no Inspector, embora o botão nunca execute o método.

## Assinaturas compatíveis [#supported-signatures]

O redirecionamento se aplica a chamadas a métodos que recebem no máximo um argumento.

```csharp
public partial class Panel : WasmBehaviour
{
    public void OnButtonClicked()             { }   // Void mode
    public void OnSliderChanged(float v)      { }   // Float mode
    public void OnNameEntered(string name)    { }   // String mode
    public void OnToggled(bool on)            { }   // Bool mode
    public void OnCountSet(int n)             { }   // Int mode
    public void OnObjectPicked(UnityEngine.Object o) { }  // Object mode
}
```

Como as chamadas persistentes do Unity já se limitam a métodos com até um argumento, use um manipulador de um só argumento que reúna os dados necessários para chamar um método com vários argumentos.

## Redirecionamento no fluxo da build [#integration-in-the-build-flow]

O redirecionamento ocorre na terceira e última etapa de `WasmBuildProcessor.BuildScripts`.

1. O processador de build substitui `WasmBehaviour` por `WasmRuntimeBehaviour` e registra a correspondência entre os IDs das instâncias antigas e novas.
2. `RemapWasmBehaviourReferences(...)` atualiza todas as referências de objeto serializadas ao comportamento antigo para que apontem para o novo comportamento em tempo de execução.
3. `RewireUnityEvents(...)` percorre recursivamente cada Component em busca de entradas `SerializedProperty` do tipo `PersistentCall` e redireciona, conforme a tabela acima, as chamadas cujo alvo tem um ID de instância substituído.

## Logs de depuração [#debug-logging]

O processador de build registra cada redirecionamento no log, como no exemplo a seguir.

```text
[RerouteUnityEvents] -> Step 1: Panel.set__InternalEventIntArg
[RerouteUnityEvents] -> Step 2: Panel.TriggerScriptEventInt("OnCountSet")
```

Para verificar se uma chamada persistente foi redirecionada, procure as entradas correspondentes no Console do Unity após gerar a build com o CCK.

## Limites do redirecionamento [#what-to-avoid]

Os listeners dinâmicos criados com `UnityEvent.AddListener(lambda)` ficam fora das chamadas persistentes, pois só existem no ambiente de execução do C# e não têm equivalente no comportamento WASM em tempo de execução. Configure as chamadas persistentes no Inspector ou implemente o disparo dos eventos dentro do próprio módulo. Chamadas da interface a métodos com vários argumentos ou com um tipo de argumento que o Unity não consegue serializar, como uma estrutura definida no script, ficam fora do redirecionamento, que abrange só os cinco tipos primitivos serializáveis pelo Unity e `Object`.

## Código de referência [#source]

| Tipo | Função |
| --- | --- |
| `WasmBuildProcessor` | Contém `RewireUnityEvents`, `RecursiveRewire`, `RewireCall`, `RewireVoidTarget`, `RewireEventDefinedTarget` e o dicionário `RewireMap`, que associa cada modo ao par de métodos de escrita e disparo. |
| `WasmRuntimeBehaviour` | Contém os métodos de escrita `_InternalEventXxxArg` e os métodos de encaminhamento `TriggerScriptEvent` / `TriggerScriptEvent{String,Int,Float,Bool,Object}` que o redirecionamento usa. |
| `WasmScripting.ExternallyVisibleAttribute` | Atributo que o código de encaminhamento de eventos procura no módulo. |

## Tópicos relacionados [#related]

A página [Eventos](events.md) lista os eventos do Unity e do jogo que o processador de build localiza em uma busca independente do redirecionamento. [Ciclo de vida em tempo de execução](runtime-lifecycle.md) descreve as funções exportadas `scripting_call_trigger_script_event*`, que recebem as chamadas redirecionadas, e [Criação de um script WASM](authoring.md) apresenta as assinaturas recomendadas para métodos de um comportamento WASM.
