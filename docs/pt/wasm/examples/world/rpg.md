---
title: RPG para um jogador
description: Um RPG solo para mundos, com HP, XP, níveis, ouro, curva de progressão de nível e salvamento com FileStorage.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "de9fd1ab41fd"
---

Este exemplo serve de base para você montar um RPG. Ele tem três botões de ação (Attack, Heal e Rest), quatro rótulos de atributos (HP, Level, XP e Gold), progressão automática de nível ao atingir a quantidade de XP exigida e salvamento com `FileStorage`. O armazenamento é separado por mundo, mas o conteúdo dos arquivos fica no cliente local, então cada jogador tem seu próprio arquivo de salvamento. Você pode usar o estado que o script já acompanha para acrescentar encontros com inimigos, inventário e missões. O script roda em um mundo principalmente porque precisa de `FileStorage`.

## Configuração da cena

Crie um Canvas no mundo com quatro rótulos TMP (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) e um `statusLabel` para mostrar o resultado das ações.

Adicione os botões Attack, Heal e Rest e configure-os para chamar, na mesma ordem, `OnAttackClicked`, `OnHealClicked` e `OnRestClicked`. Adicione também um botão Reset que chame `OnResetClicked`. Os quatro métodos são `public` e têm o atributo `[ExternallyVisible]`.

Adicione o componente `RpgGame` à raiz do mundo, atribua todos os rótulos e defina `saveFileName` (o padrão é `rpg-save.bin`).

## Formato do arquivo de salvamento

```text
[1 byte  ] SAVE_VERSION
[4 bytes ] maxHp
[4 bytes ] hp
[4 bytes ] level
[4 bytes ] xp
[4 bytes ] gold
[4 bytes ] xpForNext
```

O arquivo de salvamento ocupa 25 bytes. O script monta os dados com um `BufferWriter`, passa `w.Span` para `FileStorage.WriteFile` e lê os dados de volta com `new BufferReader(file.Bytes)`. Assim, cada gravação e cada leitura usa uma única chamada ao host pela API `FileStorage`.

## Curva de progressão de nível

```csharp
private void AddXp(int amount)
{
    xp += amount;
    while (xp >= xpForNext)
    {
        xp -= xpForNext;
        level++;
        maxHp += 10;
        hp = maxHp;
        xpForNext = 100 + (level - 1) * 50;
    }
}
```

Cada vez que o jogador sobe de nível, o HP máximo aumenta em 10, o HP volta ao máximo e o custo em XP do próximo nível aumenta em 50. Ajuste esses valores ao seu jogo. O laço `while` aplica todos os níveis ganhos quando um bônus grande de XP atinge vários limites de uma vez.

## Dicas e erros comuns

Neste exemplo, cada clique salva o estado porque a gravação custa só 25 bytes. Em geral, salve apenas quando houver uma mudança relevante no estado. Evite ler ou gravar em `Update`, pois salvar a cada quadro logo estoura a cota. Também é desnecessário chamar `FileStorage.GetTotalSize()` antes de cada gravação para consultar a cota. Se a gravação exceder a cota, ela falha e o `catch` informa o erro.

`StorageReady()` verifica tanto `FileStorageApiAllowed` quanto `FileStorageReadRawFiles`. O script solicita permissão se faltar qualquer um dos dois, pois a build atual do jogo exige ambos para criar o arquivo de salvamento (veja [Armazenamento de arquivos](../../file-storage.md#differences-in-the-current-game-build)).

Se o arquivo de salvamento estiver corrompido, ausente ou em outra versão, comece do zero. O progresso se perde, mas o jogador ainda consegue jogar.

Guarde o estado em tipos primitivos. `int` e `byte` ocupam pouco espaço quando gravados com `BufferWriter`, então use classes serializáveis personalizadas apenas se elas facilitarem a criação do conteúdo. Guarde o HP como inteiro em vez de `float` para evitar erros de precisão e economizar bytes. Salve uma cópia do estado atual. Um formato que acrescenta cada ação ao arquivo pode crescer sem limite, então use eventos ou logs separados para montar o histórico. O módulo desativa a reflexão por padrão, o que impede o uso de serializadores que dependem dela, como `Newtonsoft.Json`. Use `BufferWriter` e `BufferReader` para esse formato binário.

Para sortear um valor, escreva `UnityEngine.Random.Range(...)` com o namespace completo, pois `using System;` também traz `System.Random` para o escopo.

## Validador

Cole `RpgGame.cs` no [validador](../../validator.mdx) com o contexto **World**. Em **Avatar** ou **Prop**, o validador indica que `FileStorage` e `WorldPermissions` são exclusivos de mundos.

## Como ampliar o exemplo

| Extensão | Como fazer |
| --- | --- |
| Inventário | Use um array `int[] itemIds` ou `byte[] itemCounts`. Serialize o comprimento seguido dos bytes do array. |
| Inimigos | Use a lógica de autoridade de `TurnBasedGame` com o mundo no papel de proprietário e a lógica de um NPC no papel de inimigo. |
| Missões | Use um array `byte[] questFlags` e altere bits específicos quando o jogador pegar um item ou visitar um local. |
| Multijogador | [RPG em rede](networked-rpg.md) mostra como adaptar o exemplo para vários jogadores no mesmo mundo. |

## Código-fonte completo

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class RpgGame : WasmBehaviour
{
    public TextMeshProUGUI hpLabel;
    public TextMeshProUGUI levelLabel;
    public TextMeshProUGUI xpLabel;
    public TextMeshProUGUI goldLabel;
    public TextMeshProUGUI statusLabel;
    public string saveFileName = "rpg-save.bin";

    [WasmSerialized] private int  maxHp = 100;
    [WasmSerialized] private int  hp;
    [WasmSerialized] private int  level = 1;
    [WasmSerialized] private int  xp;
    [WasmSerialized] private int  gold;
    [WasmSerialized] private int  xpForNext = 100;
    [WasmSerialized] private bool loaded;
    [WasmSerialized] private bool permissionRequested;

    private const byte SAVE_VERSION = 1;

    // The current game build needs both flags before it can create the save file.
    static bool StorageReady() => WorldPermissions.CurrentPermissions.FileStorageApiAllowed
        && WorldPermissions.CurrentPermissions.FileStorageReadRawFiles;

    void Start()
    {
        if (!StorageReady())
        {
            if (!permissionRequested)
            {
                WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, FileStorageReadRawFiles = true });
                permissionRequested = true;
            }
            SetStatus("waiting for storage permission...");
            InitializeFresh();
            Refresh();
            return;
        }
        Load();
        Refresh();
    }

    public void OnWorldPermissionsChanged()
    {
        if (StorageReady() && !loaded)
        {
            Load();
            Refresh();
        }
    }

    // --- gameplay buttons ---

    [ExternallyVisible]
    public void OnAttackClicked()
    {
        int roll = UnityEngine.Random.Range(1, 11); // 1..10 damage
        int xpGain = UnityEngine.Random.Range(10, 26);
        int goldGain = UnityEngine.Random.Range(0, 8);
        AddXp(xpGain);
        gold += goldGain;
        SetStatus($"hit for {roll}. +{xpGain} xp, +{goldGain} gp");
        Refresh();
        Save();
    }

    [ExternallyVisible]
    public void OnHealClicked()
    {
        int cost = 10;
        if (gold < cost) { SetStatus("not enough gold"); return; }
        gold -= cost;
        hp = Mathf.Min(maxHp, hp + 30);
        SetStatus($"healed (-{cost} gp)");
        Refresh();
        Save();
    }

    [ExternallyVisible]
    public void OnRestClicked()
    {
        hp = maxHp;
        SetStatus("fully rested");
        Refresh();
        Save();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        InitializeFresh();
        try { if (FileStorage.FileExists(saveFileName)) FileStorage.DeleteFile(saveFileName); }
        catch (Exception ex) { SetStatus($"reset delete failed: {ex.Message}"); }
        Refresh();
        SetStatus("reset");
    }

    // --- state math ---

    private void InitializeFresh()
    {
        maxHp = 100; hp = maxHp;
        level = 1; xp = 0; gold = 0; xpForNext = 100;
        loaded = true;
    }

    private void AddXp(int amount)
    {
        xp += amount;
        while (xp >= xpForNext)
        {
            xp -= xpForNext;
            level++;
            maxHp += 10;
            hp = maxHp;
            xpForNext = 100 + (level - 1) * 50;
        }
    }

    // --- persistence ---

    private void Save()
    {
        if (!StorageReady()) return;
        try
        {
            using var w = new BufferWriter(48);
            w.Write(SAVE_VERSION);
            w.Write(maxHp);
            w.Write(hp);
            w.Write(level);
            w.Write(xp);
            w.Write(gold);
            w.Write(xpForNext);
            FileStorage.WriteFile(saveFileName, w.Span);
        }
        catch (Exception ex) { SetStatus($"save failed: {ex.Message}"); }
    }

    private void Load()
    {
        try
        {
            if (!FileStorage.FileExists(saveFileName)) { InitializeFresh(); return; }
            CVRFile file = FileStorage.ReadFile(saveFileName);
            if (file == null || file.Length < 25) { InitializeFresh(); return; }
            var r = new BufferReader(file.Bytes);
            r.Read(out byte version);
            if (version != SAVE_VERSION) { InitializeFresh(); return; }
            r.Read(out int mHp);
            r.Read(out int curHp);
            r.Read(out int lvl);
            r.Read(out int x);
            r.Read(out int g);
            r.Read(out int xNext);
            maxHp = mHp; hp = curHp; level = lvl; xp = x; gold = g; xpForNext = xNext;
            loaded = true;
        }
        catch (Exception ex) { SetStatus($"load failed: {ex.Message}"); InitializeFresh(); }
    }

    // --- UI ---

    private void Refresh()
    {
        if (hpLabel != null)    hpLabel.text    = $"HP {hp} / {maxHp}";
        if (levelLabel != null) levelLabel.text = $"Lvl {level}";
        if (xpLabel != null)    xpLabel.text    = $"XP {xp} / {xpForNext}";
        if (goldLabel != null)  goldLabel.text  = $"GP {gold}";
    }

    private void SetStatus(string s) { if (statusLabel != null) statusLabel.text = s; }
}
```

## Veja também

[Armazenamento de arquivos](../../file-storage.md) descreve a API usada para salvar. [Leitor e gravador de buffers](../../api/buffer-reader-writer.md) explica como armazenar dados de forma compacta em binário. [Jogo idle](idle.md) usa um padrão parecido de gravação e leitura para calcular o progresso a partir do tempo decorrido.
