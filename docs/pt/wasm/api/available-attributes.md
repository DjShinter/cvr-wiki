---
title: Atributos disponíveis
description: Os atributos C# usados em scripts WASM do CVR para serialização e chamadas de UnityEvent, e quais atributos do Unity o ambiente de execução ignora.
tags: [wasm, api, attributes]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "5273d362909f"
---

O CVR acrescenta quatro atributos ao namespace `WasmScripting`. Use `[WasmSerialized]`, `[NonWasmSerialized]` e `[ExternallyVisible]` para controlar o que é serializado no módulo e quais métodos o host pode chamar pelo nome. `[WasmRuntimeInitializeOnLoadMethod]` está reservado para implementação futura. Os atributos do Inspector do Unity continuam funcionando no editor e são ignorados em tempo de execução no CVR. O comportamento continua o mesmo no CCK 4.0.3-Preview.2-WASM.

## Atributos do CVR

O CCK define os atributos no namespace `WasmScripting` (Assembly-CSharp.dll). O jogo tem cópias correspondentes no próprio namespace `WasmScripting` (`WasmScripting.WasmSerializedAttribute`, `WasmScripting.NonWasmSerializedAttribute`, `WasmScripting.ExternallyVisibleAttribute` e `WasmScripting.WasmRuntimeInitializeOnLoadMethod`).

| Atributo | Onde se aplica | Finalidade |
| --- | --- | --- |
| `[WasmSerialized]` | campo, classe | Inclui um campo privado na serialização. Em uma classe, permite serializar campos que têm essa classe como tipo. |
| `[NonWasmSerialized]` | campo | Exclui um campo público da serialização. |
| `[ExternallyVisible]` | método | Permite que o host chame o método pelo nome (UnityEvents e eventos de script). |
| `[WasmRuntimeInitializeOnLoadMethod]` | sem restrição | Reservado para implementação futura. O código tem um TODO e nada consulta o atributo. |

### `[WasmSerialized]`

O atributo é definido em `WasmScripting.allow`. Segundo o comentário na definição, a serialização inclui por padrão tipos básicos do C# (`int`, `bool`, `string`, ...), objetos do Unity, arrays, `IList` e `IDictionary`. Quando um campo tem como tipo uma classe personalizada sem `[WasmSerialized]`, a serialização ignora o campo inteiro. Qualquer valor que você definir para ele no Inspector fica de fora do módulo.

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

O serializador (`WasmScripting.Serialization.WasmSerializer`) roda durante a build e grava os valores de cada comportamento no `WasmRuntimeBehaviour` correspondente. Veja [Serialização](../serialization.md).

### `[NonWasmSerialized]`

Este atributo também é definido em `WasmScripting.allow`. Aplique-o a um campo público que deve ficar fora do módulo, como um estado usado para depuração ou apenas no editor.

```csharp
[NonWasmSerialized] public float debugTimer;
```

### `[ExternallyVisible]`

O atributo é definido em `WasmScripting.ExternallyVisibleAttribute` como `[AttributeUsage(AttributeTargets.Method)]`.

Todo método que o host chama pelo nome precisa desse atributo. Isso inclui listeners persistentes de UnityEvent (`Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged` e eventos de animação) e qualquer evento de script que o host dispare pelo nome do método. Durante a build, o processador redireciona o listener mesmo que o atributo esteja ausente. Sem ele, o despachante do módulo não tem uma entrada para o nome e a chamada não faz nada. No Inspector, o botão parece estar configurado, mas apertá-lo não produz efeito.

```csharp
public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { }
}
```

Você pode dispensar o atributo nos métodos de ciclo de vida e de física do Unity (`Start`, `Update`, `OnTriggerEnter`, ...), nos eventos do CVR (`OnPlayerJoined`, `OnPlayerLeft`, ...), em inscrições em delegates como `Networking.OnReceiveMessage` e em chamadas diretas entre seus próprios comportamentos. Veja [Redirecionamento de eventos do Unity](../unity-events-rewiring.md).

### `[WasmRuntimeInitializeOnLoadMethod]`

`WasmScripting.WasmRuntimeInitializeOnLoadMethod` só declara a classe e deixa um TODO para a implementação. Como nem a build do CCK nem o jogo consultam o atributo, ele nunca dispara uma chamada.

## Atributos do Unity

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

## Veja também

[Criação de scripts](../authoring.md) mostra onde esses atributos entram no fluxo de trabalho. [Serialização](../serialization.md) explica quais dados são serializados e como, e [Redirecionamento de eventos do Unity](../unity-events-rewiring.md) explica por que `[ExternallyVisible]` é obrigatório.
