---
title: Jogo de cliques
description: Um jogo de cliques para um jogador em que atingir certas contagens libera objetos na cena do mundo.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "8af844f52b72"
---

Um botão aumenta a contagem. Cada vez que ela atinge um limite de desbloqueio, o `GameObject` correspondente fica visível. Pode ser um pedestal, uma decoração ou uma porta. O estado é local, sem mensagens de rede, então cada jogador tem sua própria contagem. Você configura os níveis de desbloqueio no Inspector. Os campos `[WasmSerialized]` guardam o estado, e o HUD só é atualizado quando o estado muda.

## Configuração da cena

Crie um Canvas no mundo com dois botões, "Click" (`onClick` → `OnClicked`) e "Reset" (`onClick` → `OnResetClicked`), além de dois componentes `TextMeshProUGUI` com os nomes `countLabel` e `hintLabel`.

Adicione um componente `Clicker` à raiz do mundo, atribua os dois campos de TMP e preencha o array `tiers[]` no Inspector. Cada nível indica o `GameObject` a ativar, a contagem necessária e o rótulo exibido ao jogador. Deixe os GameObjects dos níveis desativados no início. O script os ativa conforme a contagem atinge cada limite.

## Código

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

O arquivo do exemplo é `examples/world/Clicker.cs`.

`Tier` é uma estrutura `[Serializable]` com um `GameObject` e uma `string`. O gerador de código-fonte do CCK cria o código de serialização para ela. Declare tipos aninhados como esse com `partial` para que o gerador possa acrescentar a outra parte.

## Dicas e erros comuns

Mantenha `count` com `[WasmSerialized]` para que o valor inicial definido no Inspector seja usado em tempo de execução. Configure os níveis no Inspector para poder arrastar os objetos para os campos da tabela sem precisar montá-la por código em tempo de execução.

Só altere a cena quando o nível mudar. Percorrer o array de níveis a cada clique tem baixo custo no módulo. As chamadas a `SetActive` só acontecem quando `newUnlocked` difere de `unlockedIndex`. Assim, há uma chamada a `SetActive(...)` por mudança de nível. Você também pode dispensar `StringBuilder` a cada clique. Uma interpolação de string por evento cabe no limite de processamento mesmo com milhares de cliques por segundo.

Se quiser persistência de dados, evite escrever `count` em `FileStorage` a cada clique. Salve ao reiniciar, ao liberar um objeto ou após um curto período de inatividade, como faz o [Jogo idle](idle.md). Sincronize a contagem pela rede só se houver um modo multijogador. Em jogos de cliques, o progresso costuma ser individual, e a sincronização exige definir quem pode controlá-lo.

## Validador

Cole `Clicker.cs` no [validador](../../validator.mdx) com o contexto **World**. O script dispensa APIs exclusivas de mundos, então também rodaria em um prop.

## Como ampliar o exemplo

Para aumentar a contagem automaticamente com o tempo, veja o [Jogo idle](idle.md). Para cobrar por uma melhoria, desconte o custo de `count` ao desbloqueá-la e devolva o valor ao reiniciar. Para dar retorno sonoro, adicione um filho com `AudioSource` e toque um clipe de áudio em `OnClicked`. `AudioSource.Play()` tem binding.

## Código-fonte completo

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
