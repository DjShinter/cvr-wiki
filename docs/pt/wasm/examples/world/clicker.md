---
title: Jogo de cliques
description: Jogo de cliques para um jogador em mundos, no qual objetos da cena são desbloqueados quando a contagem atinge os valores definidos.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "ad2093759bf5"
---

Este é um jogo de cliques para um jogador em um mundo. Um botão incrementa um contador e, cada vez que a contagem atinge um valor de desbloqueio configurado, o `GameObject` correspondente fica visível (um pedestal, uma decoração ou uma porta). Todo o estado é local, sem comunicação pela rede, de modo que cada jogador tem a própria contagem. A tabela de níveis de desbloqueio é configurada no Inspector, o estado do script fica nos campos e o HUD só é atualizado quando o estado muda. Como o script não usa recursos exclusivos de mundos, também funciona em um prop.

## Configuração da cena [#scene-setup]

1. Crie um Canvas no espaço do mundo com dois botões, Click e Reset, e dois rótulos `TextMeshProUGUI` para exibir a contagem e a dica.
2. Adicione um componente `Clicker` a um GameObject do mundo e arraste os rótulos para os campos `Count Label` e `Hint Label`.
3. Configure o evento On Click () do botão Click para chamar `OnClicked` e o do botão Reset para chamar `OnResetClicked`.
4. Preencha o array `Tiers`. Cada nível tem um `Threshold`, um GameObject em `Unlock` para exibir e um `Label` para o texto da dica.
5. Desative os GameObjects dos níveis. O script os ativa conforme a contagem alcança os respectivos valores de desbloqueio.

## Código [#code]

```csharp
public partial class Clicker : WasmBehaviour
{
    [System.Serializable]
    public partial struct Tier
    {
        public int threshold;
        public GameObject unlock;
        public string label;
    }

    public TextMeshProUGUI countLabel;
    public TextMeshProUGUI hintLabel;
    public Tier[] tiers;

    [WasmSerialized] private int count;
    [WasmSerialized] private int unlockedIndex = -1;

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        RefreshCountLabel();
        ApplyTiers();
    }

    // Start, OnResetClicked, ApplyTiers and the label helpers are in the full source below.
}
```

Também é possível baixar o script em [/assets/examples/world/Clicker.cs](/assets/examples/world/Clicker.cs).

O tipo `Tier` é uma estrutura `[Serializable]`, e o CCK gera o código que salva os valores definidos no Inspector. Por isso, declare tipos aninhados desse tipo como `partial`, assim como o próprio comportamento. Sem `partial`, o script ainda compila, mas o código de serialização da estrutura não é gerado. Assim que `Tiers` contém uma entrada, a build do CCK é interrompida com uma `InvalidCastException` ao salvar os valores do Inspector.

## Dicas e erros comuns [#tips-and-common-mistakes]

O campo `count` começa em `0` a cada carregamento. Para escolher a contagem inicial no Inspector, declare-o como `[SerializeField] private int count;`, pois o Unity não exibe um campo privado com `[WasmSerialized]`. Configure os níveis no Inspector. A principal vantagem da tabela é poder arrastar e soltar os objetos nos campos sem montá-la por código em tempo de execução.

Altere a cena apenas quando o nível mudar. Percorrer o array de níveis a cada clique tem baixo custo, e as chamadas a `SetActive` só são executadas quando `newUnlocked` difere de `unlockedIndex`. Assim, há uma chamada a `SetActive(...)` por mudança de nível, em vez de uma por clique. Também não é necessário usar um `StringBuilder` a cada clique. Uma interpolação de string por evento é suficiente e cabe no limite de processamento mesmo com milhares de cliques por segundo.

Para manter o progresso entre sessões, evite gravar `count` em `FileStorage` a cada clique. Salve ao reiniciar, ao desbloquear um objeto ou após um curto período de inatividade, como no [Jogo idle](idle.md). Sincronize a contagem pela rede apenas se houver um modo multijogador. Em jogos de cliques, o progresso costuma ser individual, e a comunicação pela rede traz questões de propriedade.

## Teste [#test-it]

Use Build & Test no painel de build do CCK. Clique até a contagem passar do primeiro valor de desbloqueio e confirme que o objeto do primeiro nível aparece e a dica passa a indicar o próximo nível. Pressione Reset para ocultar tudo novamente. Como nada é salvo, a contagem volta a zero a cada carregamento.

## Validador [#validator]

Cole `Clicker.cs` no [validador](../../validator.mdx) com o contexto **World**. O script não usa recursos exclusivos de mundos e também funcionaria em um prop.

## Extensões do exemplo [#extending-it]

Para adicionar um contador que aumenta automaticamente ao longo do tempo, consulte o [Jogo idle](idle.md). Para atribuir um custo a uma melhoria, desconte esse valor de `count` quando a melhoria for desbloqueada e devolva-o ao reiniciar. Para dar retorno sonoro, adicione um `AudioSource` a um GameObject filho e reproduza um clipe em `OnClicked` (`AudioSource.Play()` tem binding).

## Código-fonte completo [#full-source]

```csharp
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Clicker : WasmBehaviour
{
    [System.Serializable]
    public partial struct Tier
    {
        public int threshold;
        public GameObject unlock;
        public string label;
    }

    public TextMeshProUGUI countLabel;
    public TextMeshProUGUI hintLabel;
    public Tier[] tiers;

    [WasmSerialized] private int count;
    [WasmSerialized] private int unlockedIndex = -1;

    void Start()
    {
        ApplyTiers(force: true);
        RefreshCountLabel();
        RefreshHintLabel();
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        RefreshCountLabel();
        ApplyTiers();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        count = 0;
        unlockedIndex = -1;
        ApplyTiers(force: true);
        RefreshCountLabel();
        RefreshHintLabel();
    }

    private void ApplyTiers(bool force = false)
    {
        if (tiers == null) return;
        int newUnlocked = unlockedIndex;
        for (int i = 0; i < tiers.Length; i++)
        {
            if (count >= tiers[i].threshold) newUnlocked = i;
        }
        if (newUnlocked == unlockedIndex && !force) return;

        for (int i = 0; i < tiers.Length; i++)
        {
            if (tiers[i].unlock == null) continue;
            tiers[i].unlock.SetActive(i <= newUnlocked);
        }
        unlockedIndex = newUnlocked;
        RefreshHintLabel();
    }

    private void RefreshCountLabel()
    {
        if (countLabel != null) countLabel.text = $"{count}";
    }

    private void RefreshHintLabel()
    {
        if (hintLabel == null || tiers == null) return;
        int next = unlockedIndex + 1;
        if (next >= tiers.Length)
        {
            hintLabel.text = "All unlocked!";
            return;
        }
        int need = tiers[next].threshold - count;
        hintLabel.text = need > 0
            ? $"{need} more for \"{tiers[next].label}\""
            : $"Next: {tiers[next].label}";
    }
}
```
