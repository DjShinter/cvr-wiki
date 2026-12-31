---
title: Visual novel ou storyboard
description: Sistema simples de visual novel com ramificações para mundos, que revela o texto caractere por caractere e oferece duas opções em cada ramificação.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "31eecae3d807"
---

Este exemplo implementa um sistema simples de diálogos com ramificações para criar uma visual novel ou um storyboard em um mundo. A história é definida no Inspector em um array de estruturas `DialogNode`. Cada nó contém quem fala, o texto, o próximo nó por padrão e duas opções em strings, cada uma com um índice de destino. O script revela o texto caractere por caractere e depois exibe um botão para continuar ou um painel com duas opções, conforme o nó atual tenha ou não opções definidas. Tudo acontece localmente na cena, sem armazenamento nem comunicação pela rede, então cada jogador lê a história no próprio ritmo. O script foi escrito para mundos e também funciona em props, pois não usa nenhum recurso exclusivo de mundos.

## Configuração da cena [#scene-setup]

Crie um Canvas no mundo com os seguintes elementos.

| Elemento | Função |
| --- | --- |
| `speakerLabel` (TMP) | Identifica quem está falando. |
| `textLabel` (TMP) | Exibe o texto do diálogo (revelado aos poucos). |
| `continuePanel` | Botão com `Advance` (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | Dois botões com os rótulos `choiceALabel` e `choiceBLabel`, ligados a `OnChoiceAClicked` e `OnChoiceBClicked`. |

Configure as chamadas dos botões nas respectivas listas On Click (), adicione o componente `VisualNovel` a um GameObject do mundo, arraste os rótulos e painéis para os campos correspondentes e organize a história no array `Nodes`. Cada entrada contém `speaker`, `text` e `nextDefault` para continuar a história em sequência ou `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto` para criar uma ramificação.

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

Alguns exemplos de nós preenchidos como no Inspector do Unity:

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

Se a revelação gradual do texto ainda estiver em andamento, `OnAdvanceClicked` exibe a fala completa de uma vez. Caso contrário, avança para `nextDefault`. `OnChoiceAClicked` e `OnChoiceBClicked` saltam para o índice de destino. Os três métodos são `public` e têm o atributo `[ExternallyVisible]`, pois os botões os chamam por meio de UnityEvents.

O CCK gera o código que salva os valores de `DialogNode` preenchidos no Inspector, por isso declare a estrutura como `partial`, assim como o próprio comportamento. Sem `partial`, o script ainda compila, mas o CCK não gera o código de salvamento da estrutura. Assim que houver uma entrada em `Nodes`, a build do CCK será interrompida por uma `InvalidCastException` durante o salvamento dos valores do Inspector.

Também é possível baixar o arquivo [/assets/examples/world/VisualNovel.cs](/assets/examples/world/VisualNovel.cs).

## Dicas e erros comuns [#tips-and-common-mistakes]

Mantenha todo o diálogo em um único `DialogNode[]` no Inspector para dispensar a interpretação dos dados em tempo de execução e a leitura de arquivos a cada nó. Carregar os diálogos de `FileStorage` em tempo de execução exigiria a permissão do jogador e uma leitura de arquivo por nó, embora se trate de um recurso estático.

Para revelar o texto aos poucos, o script consulta `Time.time` em `Update` e subtrai o instante registrado em `revealStartTime`. O cálculo tem baixo custo, e desvios acumulados ao longo da sessão não afetam o ritmo de exibição de forma relevante. As corrotinas do Unity não são uma opção neste caso, pois `StartCoroutine` não está disponível para scripts. `Substring` faz uma alocação por quadro durante a revelação do texto, o que é aceitável, mas evite alocar outras strings.

Para escolher o nó inicial no Inspector durante os testes, declare `currentIndex` com `[SerializeField]`. No exemplo, o campo tem o atributo `[WasmSerialized]`, que o Unity não exibe, por isso a história sempre começa no nó 0. Verifique se `nextDefault`, `choiceAGoto` e `choiceBGoto` são índices válidos para `nodes.Length` antes de mudar de nó, pois índices inválidos não produzem efeito nem geram aviso.

Se a história seguir caminhos diferentes conforme o usuário, não use `Player.GetUsername()`, pois o nome de usuário não é um identificador estável. Para salvar o progresso de cada usuário, use `Player.GetUserId()` (exige a permissão `AccessUserIdentity`) ou simplesmente `FileStorage`, que já separa os dados por usuário.

## Teste do diálogo [#test-it]

Use Build & Test na ferramenta de build do CCK. O texto do primeiro nó aparece aos poucos. Pressione o botão de continuar uma vez para exibir todo o texto e outra vez para avançar. Ao chegar a um nó com opções, os dois botões aparecem e cada um leva ao nó correspondente. Se um botão não produzir efeito, verifique se o índice de destino está dentro dos limites do array.

## Validador [#validator]

Cole `VisualNovel.cs` no [validador](../../validator.mdx) com o contexto **World** selecionado. O script não define eventos do jogo, pois o diálogo funciona inteiramente na cena local.

## Extensões do exemplo [#extending-it]

| Extensão | Como fazer |
| --- | --- |
| Áudio por fala | Adicione um campo `AudioClip` a `DialogNode` e reproduza o clipe em `ShowNode`. |
| Retratos | Adicione um campo `Sprite` e use-o para trocar a imagem de um componente `UnityEngine.UI.Image` dedicado ao retrato. |
| Salvamento do progresso | Combine o exemplo com o padrão de salvamento de [Jogo idle](idle.md) para guardar o último nó visto entre sessões. |
| Ramificações por sinalizadores | Adicione um estado `bool[] flags` e uma lógica condicional com `goto` em `TakeChoice`. |
| Texto formatado | O TMP aceita tags no próprio texto, então insira `<color>` / `<b>` no texto do nó para formatar palavras específicas. |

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

A página [Armazenamento de arquivos](../../file-storage.md) ajuda a implementar o salvamento do progresso, e [Eventos](../../events.md) apresenta os eventos que podem ser usados no lugar das corrotinas.
