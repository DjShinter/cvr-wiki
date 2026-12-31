---
title: Atributos disponíveis
description: "Atributos C# relevantes em scripts WASM do ChilloutVR: quais campos chegam ao script, quais métodos os botões podem chamar e quais impedem a build."
tags: [wasm, api, attributes]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "34a4c0f9f1b7"
---

Em um script WASM, os atributos determinam quais valores dos campos configurados no Inspector chegam ao script no jogo e quais métodos um botão ou outro UnityEvent pode chamar. O CVR acrescenta `[WasmSerialized]`, `[NonWasmSerialized]` e `[ExternallyVisible]` ao namespace `WasmScripting`. Vários atributos do Unity também funcionam, mas alguns de uso comum impedem a build.

## Campos que chegam ao script [#which-fields-reach-your-script]

Ao gerar a build, o CCK salva os valores configurados no Inspector. Os campos já contêm esses valores antes da execução de `Awake`. A tabela indica quais campos são salvos.

| Campo | Salvo |
| --- | --- |
| `public` | Sim, exceto se tiver `[NonWasmSerialized]` ou `[NonSerialized]` |
| `private` com `[WasmSerialized]` ou `[SerializeField]` | Sim |
| Qualquer outro campo `private` | Não, começa com o valor padrão |

| Tipo de campo | Salvo |
| --- | --- |
| Números, `bool`, enums e estruturas do Unity como `Vector3`, `Color` ou `LayerMask` | Sim |
| `string` | Sim |
| Referências a objetos do Unity, como componentes, GameObjects, materiais, clipes de áudio e outros assets | Sim |
| `UnityEvent` | Sim |
| Classes personalizadas marcadas com `[WasmSerialized]` ou `[Serializable]`, declaradas como `partial` e não genéricas | Sim, campo por campo, desde que todos os campos de instância da classe sejam salvos de acordo com essas regras. Se houver um único campo que não seria salvo (um campo privado sem `[SerializeField]` ou `[WasmSerialized]`, um campo com `[NonSerialized]` ou `[NonWasmSerialized]`, um dicionário ou uma propriedade automática), o CCK ignora todos os campos desse tipo de classe sem emitir aviso |
| Arrays e `List<T>` dos tipos acima | Sim |
| Dicionários, campos cujo tipo é uma interface como `IList<T>` e classes sem nenhum dos dois atributos | Não |

O comentário de `[WasmSerialized]` indica que `IList` e `IDictionary` são salvos por padrão. No CCK atual, um campo do tipo `List<T>` é salvo, mas o CCK ignora campos cujo tipo é uma interface como `IList<T>` e qualquer dicionário. Consulte [Serialização](../serialization.md) para mais detalhes.

## Atributos do CVR [#cvr-attributes]

| Atributo | Onde se aplica | Finalidade |
| --- | --- | --- |
| `[WasmSerialized]` | Campo ou classe | Em um campo privado, salva o valor. Em uma classe, permite salvar campos desse tipo |
| `[NonWasmSerialized]` | Campo | Exclui um campo público |
| `[ExternallyVisible]` | Método | Permite que um UnityEvent, como o `onClick` de um botão, chame o método pelo nome |

### `[WasmSerialized]` em uma classe [#wasmserialized-on-a-class]

Uma classe usada como tipo de campo precisa ter `[WasmSerialized]` ou `[Serializable]` e ser declarada como `partial`, pois o CCK acrescenta à própria classe o código responsável por salvar os valores. Sem `partial`, o CCK lança uma `InvalidCastException` durante a build sempre que o campo contém um valor, e o Unity preenche todos os campos com `[Serializable]` que exibe no Inspector. Para editar os valores no Inspector, adicione `[Serializable]`, pois o Unity só exibe ali as classes com `[Serializable]`.

Todos os campos de instância da classe precisam ser salvos de acordo com as regras anteriores. Basta um campo auxiliar privado, um campo com `[NonSerialized]` ou `[NonWasmSerialized]` ou uma propriedade automática para que o CCK ignore todos os campos desse tipo de classe sem emitir aviso, mesmo que o Unity continue exibindo uma classe com `[Serializable]` no Inspector. Mantenha o estado auxiliar no comportamento. Métodos e campos `static` e `const` podem ser usados normalmente (consulte [Serialização](../serialization.md#your-own-classes-and-structs)).

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

[Serializable, WasmSerialized]
public partial class Checkpoint
{
    public int index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;                // saved: Checkpoint is partial and marked
    [SerializeField] private float lapRecord;       // private, opted in by [SerializeField]
    [WasmSerialized] private int bestLapIndex;      // private, opted in by [WasmSerialized]
    [NonWasmSerialized] public float debugTimer;    // public, left out

#if !CVR_SCRIPTING_ENVIRONMENT
    [TextArea]
#endif
    public string notes;                            // [TextArea] exists only in Unity, so guard it

    [ExternallyVisible]
    public void OnResetPressed()                    // wired to a Button's onClick in the inspector
    {
        bestLapIndex = 0;
        lapRecord = 0f;
    }
}
```

### `[ExternallyVisible]` [#externallyvisible]

Todo método chamado por um UnityEvent precisa desse atributo. Isso inclui os listeners persistentes de `Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged` e dos demais UnityEvents do conteúdo. Durante a build, o CCK redireciona o listener para chamar o método pelo nome, mesmo sem o atributo, mas o jogo só encontra pelo nome os métodos que têm o atributo. Sem ele, o botão parece configurado no Inspector, mas não faz nada quando pressionado e nenhum erro é registrado. [Redirecionamento de eventos do Unity](../unity-events-rewiring.md) lista os tipos de argumento que um método pode receber.

O atributo é dispensável para mensagens do Unity (`Start`, `Update`, `OnTriggerEnter` e outras), eventos do CVR (`OnPlayerJoined`, `OnInputReady` e outros), inscrições em delegates como `Networking.OnReceiveMessage` e chamadas entre comportamentos definidos nos próprios scripts.

### `[WasmRuntimeInitializeOnLoadMethod]` [#wasmruntimeinitializeonloadmethod]

A versão da API do CCK usada pelo Unity declara esse atributo como um recurso reservado para implementação futura. Nenhum código o consulta e o atributo está ausente da API usada na build, por isso um script que o utiliza não compila e gera o erro CS0246.

## Atributos do Unity [#unity-attributes]

| Atributo | Efeito em um script WASM |
| --- | --- |
| `[SerializeField]` | Exibe um campo privado no Inspector e salva o valor, assim como `[WasmSerialized]` |
| `[Serializable]` | Exibe a classe no Inspector e, com `partial`, permite salvá-la (ver acima) |
| `[NonSerialized]` | Exclui um campo público, assim como `[NonWasmSerialized]` |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[ColorUsage]`, `[HideInInspector]`, `[RequireComponent]` | Compilam e só têm efeito no editor do Unity. Um campo público com `[HideInInspector]` continua sendo salvo com o valor que o Unity manteve para ele |
| `[TextArea]`, `[Multiline]`, `[Min]`, `[FormerlySerializedAs]`, `[ContextMenu]` | Existem apenas no Unity, por isso a build falha. Coloque-os dentro de `#if !CVR_SCRIPTING_ENVIRONMENT`, como no exemplo |
| `[RuntimeInitializeOnLoadMethod]`, `[Preserve]` | Estão ausentes da API da build, por isso a build falha. De qualquer forma, nada os acionaria |
| `[DefaultExecutionOrder]` | Compila, mas não tem efeito no jogo. Todos os comportamentos recebem a mesma ordem de execução, e os comportamentos de um mesmo conteúdo são executados sem ordem fixa entre si |
| `[DllImport]` | Compila, mas o jogo não tem código nativo para carregar. A chamada ao método lança `PlatformNotSupportedException` (`Lazy PInvoke resolution is not supported when targeting WebAssembly.`) |

Se um comportamento precisar ser executado antes de outro, faça o primeiro chamar o segundo em vez de depender da ordem de execução. Por exemplo, faça o `Update` de um comportamento chamar um método do outro.

## Tópicos relacionados [#related]

[Serialização](../serialization.md) explica o que é salvo e quando, [Redirecionamento de eventos do Unity](../unity-events-rewiring.md) explica por que `[ExternallyVisible]` é obrigatório e [Criação de um script WASM](../authoring.md) situa esses atributos no fluxo de trabalho.
