---
title: RPG para um jogador
description: RPG para um jogador em um mundo, com HP, XP, níveis e ouro, além de uma curva de progressão de nível e salvamento via FileStorage.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "de9fd1ab41fd"
---

Este exemplo reúne o essencial para criar um RPG, com três botões de ação (Attack, Heal e Rest), quatro rótulos de atributos (HP, Level, XP e Gold) e salvamento com `FileStorage`. O jogador sobe de nível automaticamente ao atingir o XP necessário. O armazenamento é separado por mundo, e, como o conteúdo dos arquivos fica no cliente local, cada jogador tem um arquivo de salvamento próprio. O estado que o script já acompanha serve de base para acrescentar encontros com inimigos, inventário e missões. A dependência de `FileStorage` é o principal motivo para executar o script em um mundo.

## Configuração da cena [#scene-setup]

Crie um Canvas no mundo com quatro rótulos do TMP (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) e adicione `statusLabel` para exibir o resultado das ações.

Adicione os botões Attack, Heal e Rest e associe-os, respectivamente, a `OnAttackClicked`, `OnHealClicked` e `OnRestClicked`. Configure também um botão Reset para chamar `OnResetClicked`. Os quatro métodos são `public` e têm o atributo `[ExternallyVisible]`.

Adicione o componente `RpgGame` ao GameObject raiz do mundo, associe todos os rótulos aos campos correspondentes e defina `saveFileName`, cujo valor padrão é `rpg-save.bin`.

## Formato do arquivo de salvamento [#save-format]

```text
[1 byte  ] SAVE_VERSION
[4 bytes ] maxHp
[4 bytes ] hp
[4 bytes ] level
[4 bytes ] xp
[4 bytes ] gold
[4 bytes ] xpForNext
```

O script monta os 25 bytes do arquivo de salvamento com um `BufferWriter` e passa `w.Span` a `FileStorage.WriteFile`. Ao carregar o arquivo, o script recupera os dados com `new BufferReader(file.Bytes)`. Cada operação exige uma única chamada ao host via `FileStorage`.

## Curva de progressão de nível [#level-up-curve]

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

Quando o jogador sobe de nível, o HP máximo aumenta em 10, o HP é restaurado por completo e o custo do próximo nível aumenta em 50 XP. Ajuste esses valores conforme as regras do jogo. Se um bônus de XP for suficiente para subir vários níveis em uma única chamada, o laço `while` aplica cada avanço.

## Dicas e erros comuns [#tips-and-common-mistakes]

Neste exemplo, cada acionamento de um botão dispara um salvamento, pois gravar 25 bytes por clique tem custo desprezível. Em geral, salve apenas quando houver uma mudança relevante no estado e mantenha as leituras e gravações fora de `Update`, pois salvar a cada quadro esgota rapidamente a cota sem benefício. Dispense também a consulta à cota com `FileStorage.GetTotalSize()` a cada salvamento. Se uma gravação ultrapassar a cota, a operação falha e o `catch` informa o erro.

`StorageReady()` verifica `FileStorageApiAllowed` e `FileStorageReadRawFiles`, e o script solicita permissão se qualquer uma delas estiver ausente. A build atual do jogo exige as duas para criar o arquivo de salvamento, conforme descrito em [Armazenamento de arquivos](../../file-storage.md#differences-in-the-current-game-build).

Se o arquivo de salvamento estiver corrompido, ausente ou em outra versão, inicie o jogo do zero. O jogador perde o progresso salvo, mas pode continuar jogando.

Guarde o estado em tipos primitivos, pois `int` e `byte` ocupam pouco espaço quando gravados com `BufferWriter`. Reserve classes serializáveis personalizadas para os casos em que de fato facilitam a criação de conteúdo. Use um inteiro para representar o HP, já que `float` pode causar erros de precisão e ocupar mais bytes. Grave uma cópia do estado atual, pois um formato que acrescenta cada ação ao arquivo pode crescer sem limite. Para reconstruir o histórico, use eventos ou logs separados. Como o módulo desativa a reflexão por padrão, serializadores que dependem dela, como `Newtonsoft.Json`, ficam indisponíveis. A prática usual é usar `BufferWriter` e `BufferReader`.

Para sortear valores, escreva `UnityEngine.Random.Range(...)` com o namespace completo, pois `using System;` também coloca `System.Random` no escopo.

## Validador [#validator]

Cole `RpgGame.cs` no [validador](../../validator.mdx) com o contexto **World** selecionado. Nos contextos **Avatar** e **Prop**, o validador aponta `FileStorage` e `WorldPermissions` como APIs exclusivas de mundos.

## Extensões do exemplo [#extending-it]

| Extensão | Como fazer |
| --- | --- |
| Inventário | Use um array `int[] itemIds` ou `byte[] itemCounts`. Serialize o comprimento seguido dos bytes do array. |
| Inimigos | Use a lógica de autoridade de `TurnBasedGame` com o mundo no papel de proprietário e a lógica de um NPC no papel de inimigo. |
| Missões | Use um array `byte[] questFlags` e altere bits específicos quando o jogador pegar um item ou visitar um local. |
| Multijogador | [RPG em rede](networked-rpg.md) mostra como adaptar o exemplo para vários jogadores no mesmo mundo. |

## Código-fonte completo [#full-source]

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

## Tópicos relacionados [#related]

A página [Armazenamento de arquivos](../../file-storage.md) documenta a API de salvamento, e [Leitor e gravador de buffers](../../api/buffer-reader-writer.md) explica como representar dados de forma compacta em binário. O exemplo [Jogo idle](idle.md) usa um padrão semelhante para salvar e carregar o progresso em função do tempo decorrido.
