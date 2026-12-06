---
title: Atributos disponíveis
description: Atributos C# para serialização e chamadas de UnityEvent em scripts WASM do CVR e efeitos dos atributos do Unity no editor e em tempo de execução.
tags: [wasm, api, attributes]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "5273d362909f"
---

Dos quatro atributos que o CVR acrescenta ao namespace `WasmScripting`, `[WasmSerialized]`, `[NonWasmSerialized]` e `[ExternallyVisible]` determinam quais dados são serializados no módulo e quais métodos o host pode chamar pelo nome, enquanto `[WasmRuntimeInitializeOnLoadMethod]` está reservado para implementação futura. Os atributos do Inspector do Unity continuam funcionando no editor, embora o ambiente de execução do CVR os ignore. O CCK 4.0.3-Preview.2-WASM mantém esse comportamento.

## Atributos do CVR [#cvr-attributes]

Os atributos do CCK são definidos no namespace `WasmScripting`, em Assembly-CSharp.dll, e o jogo mantém as definições equivalentes no próprio namespace `WasmScripting` (`WasmScripting.WasmSerializedAttribute`, `WasmScripting.NonWasmSerializedAttribute`, `WasmScripting.ExternallyVisibleAttribute` e `WasmScripting.WasmRuntimeInitializeOnLoadMethod`).

| Atributo | Onde se aplica | Finalidade |
| --- | --- | --- |
| `[WasmSerialized]` | campo, classe | Inclui um campo privado na serialização. Em uma classe, permite serializar campos que têm essa classe como tipo. |
| `[NonWasmSerialized]` | campo | Exclui um campo público da serialização. |
| `[ExternallyVisible]` | método | Permite que o host chame o método pelo nome (UnityEvents e eventos de script). |
| `[WasmRuntimeInitializeOnLoadMethod]` | sem restrição | Reservado para implementação futura. O código tem um TODO e nada consulta o atributo. |

### `[WasmSerialized]` [#wasmserialized]

Segundo o comentário que acompanha a definição do atributo em `WasmScripting.allow`, a serialização inclui por padrão os tipos básicos do C# (`int`, `bool`, `string`, ...), os objetos do Unity, os arrays, `IList` e `IDictionary`. Se o tipo de um campo for uma classe personalizada sem `[WasmSerialized]`, o serializador ignora o campo por completo, de modo que nenhum valor definido para ele no Inspector chega ao módulo.

```csharp
[WasmSerialized]
public class Checkpoint
{
    public int index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;            // serialized: Checkpoint has the attribute
    [WasmSerialized] private int privateState;  // private field opted in
}
```

Durante a build, o serializador (`WasmScripting.Serialization.WasmSerializer`) grava os valores de cada comportamento no `WasmRuntimeBehaviour` correspondente. Consulte [Serialização](../serialization.md).

### `[NonWasmSerialized]` [#nonwasmserialized]

O atributo também é definido em `WasmScripting.allow`. Aplique-o a campos públicos que devem ficar de fora do módulo, como os que guardam estado de depuração ou de uso exclusivo do editor.

```csharp
[NonWasmSerialized] public float debugTimer;
```

### `[ExternallyVisible]` [#externallyvisible]

A definição de `WasmScripting.ExternallyVisibleAttribute` restringe o uso do atributo a métodos por meio de `[AttributeUsage(AttributeTargets.Method)]`.

O atributo é obrigatório em todo método que o host chama pelo nome, seja por um listener persistente de UnityEvent (`Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged` e eventos de animação), seja por um evento de script. Durante a build, o processador redireciona o listener mesmo sem o atributo, mas o código de encaminhamento de eventos do módulo só encontra o método se o nome estiver registrado. Por isso, sem o atributo, o botão parece configurado no Inspector, mas clicar nele não produz efeito.

```csharp
public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { }
}
```

O atributo é dispensável nos métodos de ciclo de vida e de física do Unity (`Start`, `Update`, `OnTriggerEnter`, ...) e nos eventos do jogo (`OnPlayerJoined`, `OnPlayerLeft`, ...). Também fica dispensado em inscrições em delegates como `Networking.OnReceiveMessage` e em chamadas diretas entre comportamentos definidos nos próprios scripts. Consulte [Redirecionamento de eventos do Unity](../unity-events-rewiring.md).

### `[WasmRuntimeInitializeOnLoadMethod]` [#wasmruntimeinitializeonloadmethod]

`WasmScripting.WasmRuntimeInitializeOnLoadMethod` contém apenas a declaração da classe, acompanhada de um TODO para a implementação. Como o processo de build do CCK e o jogo ignoram o atributo, ele nunca dispara uma chamada.

## Atributos do Unity [#unity-attributes]

| Atributo | Efeito em um script WASM |
| --- | --- |
| `[SerializeField]` | Mostra um campo privado no Inspector. Para levar o valor ao módulo, você ainda precisa de `[WasmSerialized]`, pois por padrão só os campos públicos são serializados. |
| `[Serializable]` | Permite editar uma classe personalizada no Inspector. Combine com `[WasmSerialized]` para serializar os valores. |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[TextArea]`, `[ColorUsage]`, `[HideInInspector]`, `[FormerlySerializedAs]` | Só têm efeito no editor. Eles definem como os campos aparecem no Inspector enquanto você configura o `WasmBehaviour`. |
| `[ContextMenu]` | Executa apenas no editor. |
| `[DefaultExecutionOrder]` | A ordem de execução da máquina virtual em relação aos sistemas do Unity e do CVR independe desse atributo. O host envia cada `Update`, `LateUpdate` e `FixedUpdate` em uma única chamada por máquina virtual, com os identificadores de todos os comportamentos ativos. Se houver uma ordem entre eles, ela é definida dentro do ambiente de execução do módulo, cujo código fica fora das fontes de referência. Evite depender desse atributo. |
| `[RuntimeInitializeOnLoadMethod]` | O ambiente de execução WASM ignora a versão do Unity. |
| `[DllImport]` | Um módulo só pode importar o que o linker do CVR define, por isso esse atributo não funciona. |
| `[Preserve]` | Não afeta a remoção de código pelo NativeAOT. |

## Tópicos relacionados [#related]

[Criação de scripts](../authoring.md) situa esses atributos no fluxo de trabalho, enquanto [Serialização](../serialization.md) detalha quais dados são serializados e como isso acontece. O [Redirecionamento de eventos do Unity](../unity-events-rewiring.md) explica por que `[ExternallyVisible]` é obrigatório.
