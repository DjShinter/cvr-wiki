---
title: Redirecionamento de eventos do Unity
description: Como a build do CCK redireciona listeners persistentes do Unity para que controles da interface, como Button, Toggle e Slider, possam chamar métodos de comportamentos WASM.
tags: [wasm, unity-events]
source: "WasmBuildProcessor (Assembly-CSharp-Editor.dll)"
sourceHash: "7343b063ca07"
---

Quando você conecta um botão a um script no Inspector, o `UnityEvent` do Unity (usado por `Button.onClick`, `Slider.onValueChanged`, gatilhos do CCK e outros) guarda a conexão como uma chamada persistente. Os dados serializados apontam para um `Object` específico e guardam o nome do método. Como a build do CCK substitui cada `WasmBehaviour`, ela também redireciona todas as chamadas persistentes que apontam para ele. O alvo passa a ser o `WasmRuntimeBehaviour` que o substituiu, e o método passa a ser um dos métodos de encaminhamento que chamam o código WASM pelo nome do método.

## Tabela de redirecionamento

O CCK usa `WasmBuildProcessor.RewireMap` para escolher os métodos.

| Tipo do argumento original (`m_Mode`) | Método de escrita | Método de disparo | Campo do argumento serializado |
| --- | --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject` | `m_ObjectArgument` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt` | `m_IntArgument` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat` | `m_FloatArgument` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString` | `m_StringArgument` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool` | `m_BoolArgument` |

Os valores de `m_Mode` vêm de `PersistentListenerMode` do Unity.

| Valor | Nome | Ação |
| --- | --- | --- |
| 0 | EventDefined | Usa o tipo de argumento genérico do evento. A chamada passa a usar o par de métodos de escrita e disparo correspondente. Se não houver argumento, usa apenas `TriggerScriptEvent`. |
| 1 | Void | Sem argumento. O redirecionamento gera uma única chamada a `TriggerScriptEvent("MethodName")`. |
| 2 | Object | A chamada passa a usar `set__InternalEventObjectArg` + `TriggerScriptEventObject`. |
| 3 | Int | `set__InternalEventIntArg` + `TriggerScriptEventInt`. |
| 4 | Float | `set__InternalEventFloatArg` + `TriggerScriptEventFloat`. |
| 5 | String | `set__InternalEventStringArg` + `TriggerScriptEventString`. |
| 6 | Bool | `set__InternalEventBoolArg` + `TriggerScriptEventBool`. |

## Sequência de duas chamadas

Em todo modo que recebe um argumento, o processador de build divide a chamada serializada em duas chamadas consecutivas.

1. O método de escrita, `set__InternalEventXxxArg(value)`, guarda o argumento fixo ou definido pelo evento no comportamento em tempo de execução.
2. O método de disparo, `TriggerScriptEventXxx("MethodName")`, encaminha a chamada para o módulo, que recupera o argumento guardado e chama o método correspondente.

Na chamada de escrita, o modo indica o tipo do argumento original (de 2 a 6). O modo da chamada de disparo é sempre `5` (String), porque o argumento serializado dela é o nome do método.

## Argumentos fixos e argumentos definidos pelo evento

Um argumento fixo fica gravado na chamada persistente serializada. É o caso quando você digita `42` no Inspector para um evento que recebe um inteiro. Nesse caso, `isHardcoded = true` e o método de escrita recebe o valor gravado.

Um argumento definido pelo evento vem da chamada em tempo de execução, como o valor atual que `Slider.onValueChanged(float)` passa. Nesse caso, `isHardcoded = false`. A build zera o campo do argumento na chamada de escrita, e o ambiente de execução o preenche quando o evento dispara.

## `m_TargetAssemblyTypeName`

Toda chamada redirecionada recebe nesse campo o valor `"WasmScripting.WasmRuntimeBehaviour, Assembly-CSharp"`, o nome totalmente qualificado do tipo que representa o comportamento no host. O Unity usa o nome para localizar o método por reflexão em tempo de execução, mesmo depois que o MonoScript original deixa de existir.

## `[ExternallyVisible]` é obrigatório

O atributo `WasmScripting.ExternallyVisibleAttribute` (`WasmScripting.ExternallyVisibleAttribute`) permite que o host chame um método de fora do módulo WASM por meio de `TriggerScriptEvent(methodName)`. Desde a Preview.11-WASM, esse é o único caminho para o host chamar um método pelo nome.

Todo método que você conecta a um listener persistente de UnityEvent (Button.onClick, Toggle.onValueChanged, Slider.onValueChanged, eventos de animação, CVRInteractable e outros) precisa ser `public` e ter o atributo `[ExternallyVisible]`.

```csharp
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { /* wired to Button.onClick in inspector */ }
}
```

### Quando usar o atributo

Use o atributo em todo método referenciado por um listener persistente de UnityEvent, mesmo se ele não receber argumentos (`UnityEngine.UI.Button.onClick`). Use também em qualquer método que o host chama pelo nome, como chamadas de método de `CVRInteractable`, eventos de `CVRPointer` encaminhados por `TriggerScriptEvent` e callbacks de eventos de animação.

### Quando o atributo é dispensável

Os métodos do ciclo de vida do Unity (`Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`, `OnDestroy` e as famílias `OnTrigger*` e `OnCollision*`) dispensam o atributo. O método `WasmBuildProcessor.ScanForUnityEvents` os encontra pelos nomes de um enum. Os eventos do jogo (`OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnPropSpawned/Despawned`, `OnPlayerTriggerEnter/Stay/Exit`, `OnPlayerCollisionEnter/Stay/Exit`, `OnPropTrigger*`, `OnPropCollision*`, `OnPortalCreated/Destroyed`, `OnInstanceOwnerChange`, `OnInputReady`, `OnWorldPermissionsChanged`) são localizados da mesma forma por `ScanForGameEvents`. A busca encontra `OnInstanceOwnerChange` como os demais eventos, mas `Networking.GetInstanceOwner()` não retorna um jogador real na build atual do jogo. Para definir a autoridade, siga o padrão em [Rede](networking.md#authority-patterns).

Inscrições por delegate, como `Networking.OnReceiveMessage += HandleMessage`, também dispensam o atributo. O host usa o ponteiro do delegate para chamar o método sem procurar pelo nome. O mesmo vale para chamadas diretas entre comportamentos na mesma máquina virtual (`other.RunMethod()`). São chamadas C# que ficam dentro do módulo.

### O que acontece se o atributo faltar

Se o método que um UnityEvent chama estiver sem o atributo, o editor e a build passam sem erro. O redirecionamento ainda troca o listener por `TriggerScriptEvent("YourMethod")`, mas o código de encaminhamento de eventos que o conjunto de ferramentas de compilação do CCK gera no módulo não tem uma entrada para esse nome. Em tempo de execução, a chamada fica sem efeito e não gera erro. O botão parece conectado no Inspector, mas nunca executa seu código.

## Assinaturas compatíveis

O CCK só redireciona chamadas a métodos com até um argumento.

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

O sistema de chamadas persistentes do Unity só aceita métodos com até um argumento. Para chamar um método com vários argumentos, use um manipulador que aceite um único argumento e reúna os dados para a chamada.

## Integração com a build

Em `WasmBuildProcessor.BuildScripts`, o redirecionamento é a última de três etapas.

1. Substitui `WasmBehaviour` por `WasmRuntimeBehaviour` e guarda a correspondência entre os IDs de instância.
2. `RemapWasmBehaviourReferences(...)` atualiza as referências serializadas ao comportamento antigo para apontar para o novo comportamento em tempo de execução.
3. `RewireUnityEvents(...)` percorre recursivamente cada Component em busca de entradas `SerializedProperty` do tipo `PersistentCall`. Ao encontrar uma chamada que aponta para um ID de instância substituído, o método a redireciona conforme a tabela acima.

## Logs de depuração

O processador de build registra cada redirecionamento com linhas como estas.

```text
[RerouteUnityEvents] -> Step 1: Panel.set__InternalEventIntArg
[RerouteUnityEvents] -> Step 2: Panel.TriggerScriptEventInt("OnCountSet")
```

Se você suspeitar que uma chamada persistente não foi redirecionada, procure as linhas correspondentes no Console do Unity depois de gerar uma build do CCK.

## O que evitar

Listeners dinâmicos criados com `UnityEvent.AddListener(lambda)` só existem no ambiente de execução do C# e não têm equivalente no comportamento WASM em tempo de execução. Configure chamadas persistentes no Inspector ou implemente o disparo dos eventos no próprio módulo. O CCK não redireciona chamadas da interface a métodos com vários argumentos nem a métodos com tipos de argumento que o Unity não consegue serializar, como uma estrutura que você definiu. A tabela de redirecionamento cobre apenas os cinco tipos primitivos serializáveis pelo Unity e `Object`.

## Código de referência

| Tipo | Função |
| --- | --- |
| `WasmBuildProcessor` | Contém `RewireUnityEvents`, `RecursiveRewire`, `RewireCall`, `RewireVoidTarget`, `RewireEventDefinedTarget` e o dicionário `RewireMap`, que associa cada modo ao par de métodos de escrita e disparo. |
| `WasmRuntimeBehaviour` | Contém os métodos de escrita `_InternalEventXxxArg` e os métodos de encaminhamento `TriggerScriptEvent` / `TriggerScriptEvent{String,Int,Float,Bool,Object}` que o redirecionamento usa. |
| `WasmScripting.ExternallyVisibleAttribute` | Atributo que o código de encaminhamento de eventos procura no módulo. |

## Veja também

[Eventos](events.md) lista os eventos do Unity e do jogo que o processador de build procura, um mecanismo independente do redirecionamento. [Ciclo de vida em tempo de execução](runtime-lifecycle.md) explica as funções exportadas `scripting_call_trigger_script_event*`, que recebem essas chamadas. Consulte [Criação de um script WASM](authoring.md) para ver as assinaturas recomendadas para seu comportamento.
