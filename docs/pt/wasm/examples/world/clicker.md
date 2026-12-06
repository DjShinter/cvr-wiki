---
title: Jogo de cliques
description: Jogo de cliques para um jogador em que os objetos da cena são desbloqueados conforme o contador atinge os valores definidos.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "8af844f52b72"
---

Cada clique no botão incrementa o contador. Quando a contagem atinge um dos valores definidos, o `GameObject` correspondente fica visível, como um pedestal, uma decoração ou uma porta. Todo o estado é local, sem comunicação pela rede, de modo que cada jogador tem a própria contagem. A tabela de níveis de desbloqueio é configurada no Inspector, os campos `[WasmSerialized]` guardam o estado e o HUD só é atualizado quando o estado muda.

## Configuração da cena [#scene-setup]

No mundo, crie um Canvas com os botões “Clique” (`onClick` → `OnClicked`) e “Reiniciar” (`onClick` → `OnResetClicked`), além de dois componentes `TextMeshProUGUI` chamados `countLabel` e `hintLabel`.

Adicione o componente `Clicker` à raiz do mundo, associe os dois componentes TMP aos campos correspondentes e preencha o array `tiers[]` no Inspector. Cada nível indica qual `GameObject` deve ser ativado, a contagem necessária para desbloqueá-lo e o texto exibido ao jogador. Deixe os GameObjects dos níveis inicialmente inativos para que o script os ative conforme a contagem atingir os respectivos valores.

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

O código-fonte está em `examples/world/Clicker.cs`.

O gerador de código-fonte do CCK produz o código de serialização para `Tier`, uma estrutura `[Serializable]` com um `GameObject` e uma `string`. Declare tipos aninhados como esse com `partial` para que o código gerado possa complementar a declaração.

## Dicas e erros comuns [#tips-and-common-mistakes]

Mantenha o atributo `[WasmSerialized]` em `count` para que o valor inicial definido no Inspector seja usado em tempo de execução. Configure os níveis no Inspector para aproveitar a principal vantagem da tabela, que é poder arrastar e soltar os objetos nos campos sem montar a tabela por código em tempo de execução.

Altere a cena apenas quando o nível mudar. Percorrer o array de níveis a cada clique tem baixo custo dentro do módulo, e `SetActive` só é chamado quando `newUnlocked` difere de `unlockedIndex`. Assim, o script faz uma chamada a `SetActive(...)` por mudança de nível, em vez de chamar o método a cada clique. Também não é necessário usar um `StringBuilder` a cada clique, pois uma interpolação de string por evento cabe no limite de processamento mesmo com milhares de cliques por segundo.

Para manter o progresso entre sessões, evite gravar `count` em `FileStorage` a cada clique. Salve o valor ao reiniciar, ao desbloquear um objeto ou ao fim de um curto período de inatividade, como no [Jogo idle](idle.md). Sincronize a contagem pela rede apenas se houver um modo multijogador. Em jogos de cliques, o progresso costuma ser individual, e a sincronização traz questões de propriedade, como definir quem pode alterar a contagem.

## Validador [#validator]

Cole `Clicker.cs` no [validador](../../validator.mdx) e selecione o contexto **World**. Como o script não usa APIs exclusivas de mundos, ele também funciona em um prop.

## Extensões do exemplo [#extending-it]

Para que a contagem aumente automaticamente com o tempo, veja o [Jogo idle](idle.md). Para atribuir um custo a uma melhoria, desconte o valor de `count` ao desbloqueá-la e devolva-o ao reiniciar. Para dar retorno sonoro, adicione um `AudioSource` a um GameObject filho e reproduza um clipe em `OnClicked` (`AudioSource.Play()` tem binding).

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
