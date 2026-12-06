---
title: Visual novel ou storyboard
description: Sistema simples de diálogos para visual novels em mundos, com revelação do texto caractere por caractere e ramificações com duas opções.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "5f00569b5a63"
---

Este exemplo implementa um sistema simples de diálogos com ramificações para criar uma visual novel ou um storyboard em um mundo. A história fica em um array de estruturas `DialogNode`, editável no Inspector. Cada nó indica quem fala, o texto da fala e o próximo nó por padrão, além de prever duas opções em strings com um índice de destino para cada uma. O script revela o texto caractere por caractere e depois mostra um botão para continuar ou um painel com duas opções, conforme o nó atual defina opções ou siga em sequência. O diálogo funciona inteiramente na cena local, sem armazenamento nem acesso à rede.

## Configuração da cena [#scene-setup]

Crie um Canvas no mundo com os elementos da tabela a seguir.

| Elemento | Função |
| --- | --- |
| `speakerLabel` (TMP) | Mostra quem está falando. |
| `textLabel` (TMP) | Mostra o texto do diálogo à medida que ele aparece. |
| `continuePanel` | Contém o botão `Advance` (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | Contém dois botões com os rótulos `choiceALabel` e `choiceBLabel`, ligados a `OnChoiceAClicked` e `OnChoiceBClicked`. |

Adicione o componente `VisualNovel` ao GameObject raiz do mundo e organize a história no array `nodes[]`. Em cada nó, preencha `speaker` e `text` e defina `nextDefault` para avançar em sequência ou `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto` para criar uma ramificação.

## Estrutura dos dados [#shape]

```csharp
[Serializable]
public partial struct DialogNode
{
    public string speaker;
    public string text;
    public int    nextDefault;
    public string choiceA;
    public int    choiceAGoto;
    public string choiceB;
    public int    choiceBGoto;
}
```

Os exemplos a seguir mostram como preencher os nós no Inspector do Unity.

```text
[0] speaker: "Narrator"  text: "You stand at a crossroads."  nextDefault: 1
[1] speaker: "Guide"     text: "Which way?"
    choiceA: "Left path"  choiceAGoto: 2
    choiceB: "Right path" choiceBGoto: 5
[2] speaker: "Narrator"  text: "You head left."  nextDefault: 3
...
```

## Trechos do código [#code-highlights]

```csharp
void Update()
{
    if (revealed || nodes == null || nodes.Length == 0 || textLabel == null) return;
    string full = nodes[currentIndex].text ?? "";
    float t = Time.time - revealStartTime;
    int chars = Mathf.Clamp(Mathf.FloorToInt(t * charsPerSecond), 0, full.Length);
    textLabel.text = full.Substring(0, chars);
    if (chars >= full.Length) EndReveal();
}
```

Ao receber o clique, `OnAdvanceClicked` mostra a fala inteira de uma vez se a revelação gradual do texto ainda estiver em andamento ou avança para `nextDefault` se a fala já estiver completa. `OnChoiceAClicked` e `OnChoiceBClicked` levam ao nó indicado pelo índice de destino da opção escolhida. Os três métodos são `public` e têm o atributo `[ExternallyVisible]` porque os botões os chamam por meio de UnityEvents.

Como `DialogNode` contém strings, o gerador de código-fonte do CCK produz o código necessário para serializar a estrutura. Declare-a como `partial` para que o código gerado possa complementar a declaração.

O código está no arquivo `examples/world/VisualNovel.cs`.

## Dicas e erros comuns [#tips-and-common-mistakes]

Mantenha todo o diálogo em um único `DialogNode[]` no Inspector para dispensar a interpretação dos dados em tempo de execução e a leitura de arquivos a cada nó. Carregar esse recurso estático de `FileStorage` em tempo de execução exigiria uma permissão do usuário, além de uma chamada ao host a cada leitura.

O script consulta `Time.time` em `Update` e subtrai o instante de início guardado em `revealStartTime` para calcular quanto texto exibir. O cálculo tem baixo custo, e variações de tempo acumuladas ao longo da sessão não comprometem o ritmo de exibição. O script não pode recorrer às corrotinas do Unity, pois `StartCoroutine` não tem binding. A alocação de uma string por quadro em `Substring` é aceitável durante a revelação do texto. Evite outras alocações de strings nesse trecho.

Marque `currentIndex` com `[WasmSerialized]` para poder escolher o nó inicial no Inspector durante os testes. Antes de mudar de nó, verifique se `nextDefault`, `choiceAGoto` e `choiceBGoto` são índices válidos para um array de comprimento `nodes.Length`, pois o script ignora índices inválidos sem emitir aviso.

Se o rumo da história depender de quem joga, não use `Player.GetUsername()` como identificador, pois o nome de usuário pode mudar. Para salvar o progresso por usuário, use `Player.GetUserId()`, que exige a permissão `AccessUserIdentity`, ou `FileStorage`, que já separa os dados por usuário.

## Validador [#validator]

Cole `VisualNovel.cs` no [validador](../../validator.mdx) com o contexto **World** selecionado. Como o diálogo funciona inteiramente na cena local, o script dispensa eventos do jogo.

## Extensões do exemplo [#extending-it]

| Extensão | Como fazer |
| --- | --- |
| Áudio por fala | Adicione um campo `AudioClip` a `DialogNode` e reproduza o clipe em `ShowNode`. |
| Retratos | Adicione um campo `Sprite` e troque a imagem de um componente `UnityEngine.UI.Image` reservado para o retrato. |
| Salvamento do progresso | Use o padrão de salvamento de [Jogo idle](idle.md) para guardar o último nó visto entre sessões. |
| Ramificações por sinalizadores | Adicione um estado `bool[] flags` e uma lógica condicional com `goto` em `TakeChoice`. |
| Texto formatado | O TMP aceita tags no próprio texto. Use `<color>` / `<b>` no texto do nó para formatar palavras específicas. |

## Código-fonte completo [#full-source]

```csharp
using System;
using UnityEngine;
using TMPro;
using WasmScripting;

public partial class VisualNovel : WasmBehaviour
{
    [Serializable]
    public partial struct DialogNode
    {
        public string speaker;
        public string text;
        public int    nextDefault;
        public string choiceA;
        public int    choiceAGoto;
        public string choiceB;
        public int    choiceBGoto;
    }

    public DialogNode[] nodes;
    public TextMeshProUGUI speakerLabel;
    public TextMeshProUGUI textLabel;
    public TextMeshProUGUI choiceALabel;
    public TextMeshProUGUI choiceBLabel;
    public GameObject choicePanel;
    public GameObject continuePanel;

    public float charsPerSecond = 40f;

    [WasmSerialized] private int currentIndex;
    [WasmSerialized] private float revealStartTime;
    [WasmSerialized] private bool revealed;

    void Start()
    {
        if (nodes == null || nodes.Length == 0) return;
        currentIndex = Mathf.Clamp(currentIndex, 0, nodes.Length - 1);
        ShowNode(currentIndex);
    }

    void Update()
    {
        if (revealed || nodes == null || nodes.Length == 0 || textLabel == null) return;
        string full = nodes[currentIndex].text ?? "";
        float t = Time.time - revealStartTime;
        int chars = Mathf.Clamp(Mathf.FloorToInt(t * charsPerSecond), 0, full.Length);
        textLabel.text = full.Substring(0, chars);
        if (chars >= full.Length) EndReveal();
    }

    [ExternallyVisible]
    public void OnAdvanceClicked()
    {
        if (nodes == null || nodes.Length == 0) return;
        if (!revealed)
        {
            if (textLabel != null) textLabel.text = nodes[currentIndex].text;
            EndReveal();
            return;
        }
        int next = nodes[currentIndex].nextDefault;
        if (next < 0 || next >= nodes.Length) return;
        ShowNode(next);
    }

    [ExternallyVisible]
    public void OnChoiceAClicked()
    {
        if (nodes == null || nodes.Length == 0) return;
        TakeChoice(nodes[currentIndex].choiceAGoto);
    }

    [ExternallyVisible]
    public void OnChoiceBClicked()
    {
        if (nodes == null || nodes.Length == 0) return;
        TakeChoice(nodes[currentIndex].choiceBGoto);
    }

    private void TakeChoice(int goTo)
    {
        if (nodes == null || goTo < 0 || goTo >= nodes.Length) return;
        ShowNode(goTo);
    }

    private void ShowNode(int idx)
    {
        currentIndex = idx;
        revealed = false;
        revealStartTime = Time.time;

        DialogNode n = nodes[idx];
        if (speakerLabel != null) speakerLabel.text = n.speaker ?? "";
        if (textLabel != null) textLabel.text = "";

        bool hasChoices = !string.IsNullOrEmpty(n.choiceA) || !string.IsNullOrEmpty(n.choiceB);
        if (choicePanel != null) choicePanel.SetActive(false);
        if (continuePanel != null) continuePanel.SetActive(!hasChoices);

        if (choiceALabel != null) choiceALabel.text = n.choiceA ?? "";
        if (choiceBLabel != null) choiceBLabel.text = n.choiceB ?? "";
    }

    private void EndReveal()
    {
        revealed = true;
        DialogNode n = nodes[currentIndex];
        bool hasChoices = !string.IsNullOrEmpty(n.choiceA) || !string.IsNullOrEmpty(n.choiceB);
        if (choicePanel != null) choicePanel.SetActive(hasChoices);
        if (continuePanel != null) continuePanel.SetActive(!hasChoices);
    }
}
```

## Tópicos relacionados [#related]

A página [Armazenamento de arquivos](../../file-storage.md) explica como salvar o progresso, e [Eventos](../../events.md) lista os eventos que podem substituir as corrotinas.
