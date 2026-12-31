---
title: Serialização
description: "Valores do Inspector em campos de scripts WASM do ChilloutVR: tipos compatíveis, referências a objetos e assets, campos UnityEvent e dados não salvos."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "5145a39ff112"
---

Os valores configurados em um script no Inspector do Unity são salvos durante a build, e o jogo os restaura nos campos quando o conteúdo carrega, antes de `Awake`. A serialização serve exclusivamente para levar os valores do editor ao jogo. Nenhuma alteração feita pelo script em tempo de execução é salva, e cada carregamento parte novamente dos valores do Inspector. Para conservar dados entre visitas, um script de mundo precisa gravá-los com o [armazenamento de arquivos](file-storage.md).

## Campos incluídos [#which-fields-are-included]

| Campo | Incluído |
| --- | --- |
| Campo de instância `public` de um tipo compatível | Sim, exceto se tiver `[NonWasmSerialized]` ou `[System.NonSerialized]`. |
| Campo `private`, `protected` ou `internal` com `[SerializeField]` | Sim, e o Unity o exibe no Inspector. |
| Campo `private` com `[WasmSerialized]` | Sim, mas o Unity não o exibe nem o salva. A serialização leva apenas o valor que o campo tem no editor no momento da build. |
| Campos `static` e `const` | Não. |
| Propriedades, inclusive propriedades automáticas | Não. |
| Campo `public readonly` | A build falha com `CS0192`. Adicione `[NonWasmSerialized]` ou remova `readonly`. |

Para editar um campo privado no Inspector, use `[SerializeField]`, exatamente como no Unity. O atributo `[WasmSerialized]` só é útil para um valor calculado no editor, por exemplo, em `OnBeforeSerialize`.

Um campo excluído da serialização não fica vazio no jogo. Ele contém o valor atribuído pelo inicializador de campo ou pelo construtor, pois o jogo cria o script com `new` antes de aplicar os valores salvos.

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;
using WasmScripting;

[Serializable]
public partial class Checkpoint
{
    public string name;
    public Transform marker;
    public float bonusSeconds;
}

public partial class FieldsDemo : WasmBehaviour
{
    [Header("Race")]
    [Range(1, 10)] public int laps = 3;
    [Tooltip("Seconds before the race starts")]
    public float countdown = 5f;
    public Checkpoint[] checkpoints;
    public List<Color> teamColors;
    public AnimationCurve speedCurve;

    [SerializeField] private Transform startLine;
    [NonWasmSerialized] public float elapsed;
    private int currentLap = 1;

    void Start()
    {
        Debug.Log("[Race] lap " + currentLap + ", " + checkpoints.Length + " checkpoints, start at " + startLine.position);
    }
}
```

## Tipos compatíveis [#supported-types]

| Categoria | Tipos |
| --- | --- |
| Valores do C# | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `char`, `float`, `double`, `string` e qualquer `enum` |
| Valores do Unity | `Vector2`, `Vector3`, `Vector4`, `Vector2Int`, `Vector3Int`, `Quaternion`, `Color`, `Color32`, `Rect`, `RectInt`, `Bounds`, `BoundsInt`, `Matrix4x4`, `LayerMask`, `Plane`, `Ray`, `Ray2D` |
| Objetos do Unity | `GameObject`, qualquer componente, inclusive os outros scripts do próprio conteúdo, e assets como `Material`, `Mesh`, `Texture2D` ou `AudioClip` |
| Curvas | `AnimationCurve`, `Gradient` |
| Eventos | `UnityEvent` compila e mantém os listeners no Inspector, mas eles nunca são executados no CCK atual (consulte [Campos UnityEvent](#unityevent-fields)) |
| Tipos personalizados | Classes e estruturas marcadas com `[Serializable]` e `partial` (consulte a seção a seguir) |
| Coleções | `T[]` e `List<T>` de qualquer tipo acima |

Os seguintes tipos não são compatíveis, e os campos desses tipos são ignorados sem aviso: `decimal`, `Dictionary` e os demais tipos de coleção, arrays ou listas de arrays ou listas (`int[][]`, `List<int[]>`), classes genéricas personalizadas e campos cujo tipo é uma interface. `UnityEvent<T>` nem chega a compilar.

## Classes e estruturas personalizadas [#your-own-classes-and-structs]

Marque a classe ou estrutura com `[System.Serializable]` e `partial`. O Unity precisa de `[Serializable]` para exibir o tipo no Inspector, e a build gera o código que o salva na outra parte da declaração `partial`. O atributo `[WasmSerialized]` em uma classe também funciona para a build, mas nesse caso o Unity não exibe nem salva o campo. Esse atributo não pode ser aplicado a uma estrutura.

Cada campo de instância do tipo precisa atender às regras de inclusão acima. Deve ser público e de um tipo compatível, ou ter `[SerializeField]`. Basta um campo auxiliar privado, um campo marcado com `[NonSerialized]` ou `[NonWasmSerialized]`, ou uma propriedade automática para que o tipo inteiro seja incompatível, e todos os campos desse tipo sejam ignorados sem aviso. Mantenha o estado auxiliar no próprio script ou em um segundo tipo que não passe pela serialização. Métodos e campos `static` e `const` são permitidos.

## Referências a objetos e assets [#references-to-objects-and-assets]

Um campo de referência contém um identificador interno que aponta para o objeto no jogo (consulte [Execução de scripts](architecture.md#object-references-are-handles)). As operações disponíveis dependem do alvo da referência:

| O campo aponta para | No jogo |
| --- | --- |
| Um objeto ou componente do próprio conteúdo | Uma referência ao objeto em execução, que permite leitura e alteração. |
| Outro script do próprio conteúdo | O próprio objeto de script, com seus campos e métodos. |
| Um asset, como material, malha, textura ou clipe de áudio | Uma referência que permite leitura e alteração. |
| Um asset de prefab do projeto | Inutilizável, pois todas as chamadas que passam por verificação de acesso falham, inclusive `Instantiate`. Use como referência uma cópia na cena ou no prop. |
| Um ScriptableObject personalizado | Incompatível. O módulo não contém uma cópia da classe nem dos dados do asset, portanto mantenha os dados compartilhados em um script. |

Os campos `AnimationCurve` e `Gradient` chegam como referências à cópia em uso no jogo, portanto `speedCurve.Evaluate(t)` é uma chamada ao jogo. Se as avaliações forem frequentes, guarde os resultados em cache.

## Campos UnityEvent [#unityevent-fields]

Um campo `public UnityEvent` compila e exibe a lista habitual de eventos no Inspector, mas no CCK atual a build não conecta os listeners adicionados ali. A chamada `Invoke()` no campo não faz nada, independentemente dos listeners, e nem a build nem o jogo emitem um aviso. Chame os métodos necessários a partir do script, por exemplo, por meio de um campo que referencia o outro script.

O sentido inverso, em que um botão da interface ou um CVR Interactable chama o script, funciona com argumentos e está descrito em [Chamadas a scripts por eventos do Unity](unity-events-rewiring.md).

## Execução de código antes e depois da serialização [#running-code-around-serialization]

Dois eventos permitem executar código nessas etapas. `OnBeforeSerialize` é executado no editor do Unity durante a build, logo antes da leitura dos valores, o que permite calcular dados que serão incluídos na build. `OnAfterDeserialize` é executado no jogo logo após a aplicação dos valores e antes de `Awake`. Uma exceção em `OnAfterDeserialize` interrompe o módulo inteiro, então mantenha esse código simples.

```csharp
using UnityEngine;
using WasmScripting;

public partial class BuildTimeTable : WasmBehaviour
{
    public float[] sineTable;

    // Runs in the Unity editor when you build, before the values are saved.
    void OnBeforeSerialize()
    {
        sineTable = new float[64];
        for (int i = 0; i < sineTable.Length; i++)
            sineTable[i] = Mathf.Sin(i / 64f * Mathf.PI * 2f);
    }

    // Runs in the game right after the saved values are applied, before Awake.
    void OnAfterDeserialize()
    {
        Debug.Log("[Table] loaded " + sineTable.Length + " entries");
    }
}
```

## Atributos do Inspector [#inspector-attributes]

O módulo reconhece os seguintes atributos do Unity, que podem ser usados nos campos: `[SerializeField]`, `[HideInInspector]`, `[Header]`, `[Space]`, `[Tooltip]`, `[Range]`, `[ColorUsage]` e, nas classes, `[RequireComponent]` e `[DefaultExecutionOrder]` (que compila, mas não tem efeito, consulte [Ordem de execução](events.md#execution-order)). Outros atributos do Unity, como `[TextArea]`, `[Min]`, `[ContextMenu]` ou `[FormerlySerializedAs]`, compilam no Unity, mas causam falha na build WASM com `CS0246`. Se forem necessários no editor, proteja-os com `#if !CVR_SCRIPTING_ENVIRONMENT` (consulte [Criação de um script WASM](authoring.md#compile-defines)).

## Dados que não são salvos [#what-is-not-saved]

| Dados | Comportamento |
| --- | --- |
| Alterações feitas pelo script em tempo de execução | São perdidas quando o conteúdo é descarregado. Salve os dados do mundo com o [armazenamento de arquivos](file-storage.md). |
| Estado nos outros clientes | Cada cliente, inclusive o de quem entra depois, começa com os valores do Inspector. Envie o estado pela [rede](networking.md). |
| Valores dos campos do original ao copiá-lo com `Instantiate` | Os scripts da cópia recebem os valores do Inspector salvos durante a build. Defina os valores necessários na cópia após `Instantiate`. |
| Campos `static` | São compartilhados por todos os scripts de um mesmo conteúdo e reinicializados a cada carregamento do conteúdo. |
| Campos de tipos incompatíveis | Mantêm o valor do inicializador. |

## Tópicos relacionados [#related]

A página [Criação de um script WASM](authoring.md) mostra como usar esses atributos ao escrever um script, [Ciclo de vida em tempo de execução](runtime-lifecycle.md) descreve quando os valores são aplicados, e [Eventos](events.md) reúne a lista completa de eventos.
