---
title: Visual novel / Storyboard
description: Um sistema simples para criar visual novels em mundos, com texto que aparece caractere por caractere e ramificações com duas opções.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "5f00569b5a63"
---

Este exemplo implementa um sistema de diálogos com ramificações que você pode usar em uma visual novel ou em um storyboard no mundo. A história fica em um array de estruturas `DialogNode` que você edita no Inspector. Cada nó tem um personagem que fala, o texto, o próximo nó padrão e duas opções de diálogo em strings, cada uma com o índice de destino. O script revela o texto caractere por caractere e, dependendo do nó atual, mostra um botão para continuar ou um painel com duas opções. Tudo acontece localmente na cena, sem armazenamento nem acesso à rede.

## Configuração da cena

Crie um Canvas no mundo com os elementos da tabela.

| Elemento | Função |
| --- | --- |
| `speakerLabel` (TMP) | Mostra quem está falando. |
| `textLabel` (TMP) | Mostra o texto do diálogo à medida que ele aparece. |
| `continuePanel` | Contém o botão `Advance` (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | Contém dois botões com os rótulos `choiceALabel` e `choiceBLabel`, ligados a `OnChoiceAClicked` e `OnChoiceBClicked`. |

Adicione um componente `VisualNovel` à raiz do mundo e monte a história no array `nodes[]`. Em cada entrada, preencha `speaker` e `text`. Use `nextDefault` para continuar em sequência ou `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto` para criar uma ramificação.

## Estrutura dos dados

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

Veja alguns exemplos de nós preenchidos como no Inspector do Unity.

```text
[0] speaker: "Narrator"  text: "You stand at a crossroads."  nextDefault: 1
[1] speaker: "Guide"     text: "Which way?"
    choiceA: "Left path"  choiceAGoto: 2
    choiceB: "Right path" choiceBGoto: 5
[2] speaker: "Narrator"  text: "You head left."  nextDefault: 3
...
```

## Trechos do código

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

Se o texto ainda estiver aparecendo, `OnAdvanceClicked` mostra a fala inteira de uma vez. Se ela já estiver completa, o método avança para `nextDefault`. `OnChoiceAClicked` e `OnChoiceBClicked` saltam para o índice de destino da opção escolhida. Os três métodos são `public` e têm o atributo `[ExternallyVisible]` porque os botões os chamam por meio de UnityEvents.

Como `DialogNode` contém strings, o gerador de código-fonte do CCK gera código de serialização para esse tipo. Declare-o como `partial` para que a parte gerada possa complementar a declaração.

Arquivo-fonte `examples/world/VisualNovel.cs`.

## Dicas e erros comuns

Mantenha todo o diálogo em um único `DialogNode[]` no Inspector. Assim, você evita interpretar dados em tempo de execução ou ler um arquivo a cada nó. Carregar o diálogo de `FileStorage` em tempo de execução exigiria permissão do usuário e uma chamada ao host por leitura para acessar um recurso estático.

O script usa `Time.time` em `Update` e subtrai o valor guardado em `revealStartTime` para decidir quanto texto mostrar. O cálculo tem baixo custo, e pequenas variações de tempo ao longo da sessão não afetam o ritmo da leitura. As corrotinas do Unity ficam indisponíveis aqui, pois `StartCoroutine` não tem binding. `Substring` aloca uma string por quadro enquanto o texto aparece. Isso é aceitável, mas evite alocar outras strings nesse trecho.

Marque `currentIndex` com `[WasmSerialized]` para definir o nó inicial no Inspector durante os testes. Confira `nextDefault`, `choiceAGoto` e `choiceBGoto` em relação a `nodes.Length` antes de saltar, pois índices inválidos fazem o script ficar no mesmo nó sem avisar.

Se a história seguir caminhos diferentes para cada usuário, lembre que `Player.GetUsername()` pode mudar. Para salvar o progresso por usuário, use `Player.GetUserId()` (exige a permissão `AccessUserIdentity`) ou use `FileStorage`, que já separa os dados por usuário.

## Validador

Cole `VisualNovel.cs` no [validador](../../validator.mdx) com o contexto **World**. O script não define eventos de jogo, pois o diálogo roda todo localmente.

## Como ampliar o exemplo

| Extensão | Como fazer |
| --- | --- |
| Áudio por fala | Adicione um campo `AudioClip` a `DialogNode` e reproduza o clipe em `ShowNode`. |
| Retratos | Adicione um campo `Sprite` e troque a imagem de um componente `UnityEngine.UI.Image` reservado para o retrato. |
| Salvamento do progresso | Use o padrão de salvamento de [Jogo idle](idle.md) para guardar o último nó visto entre sessões. |
| Ramificações por sinalizadores | Adicione um estado `bool[] flags` e uma lógica condicional com `goto` em `TakeChoice`. |
| Texto formatado | O TMP aceita tags no próprio texto. Use `<color>` / `<b>` no texto do nó para formatar palavras específicas. |

## Código-fonte completo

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

## Veja também

[Armazenamento de arquivos](../../file-storage.md) explica como salvar o progresso, e [Eventos](../../events.md) lista os eventos que você pode usar no lugar de corrotinas.
