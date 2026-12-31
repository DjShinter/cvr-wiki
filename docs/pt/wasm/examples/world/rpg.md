---
title: RPG para um jogador
description: RPG para um jogador em mundos, com HP, XP, níveis e ouro, uma curva de progressão de nível e salvamento via FileStorage.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "170fd737bfe1"
---

Este exemplo oferece uma base mínima para desenvolver um RPG. Inclui três botões de ação (Attack, Heal e Rest), quatro rótulos de atributos (HP, Level, XP e Gold), progressão automática de nível quando o XP atinge o valor necessário e salvamento com `FileStorage`. O armazenamento é separado por mundo, mas o conteúdo dos arquivos pertence ao cliente local, por isso cada jogador tem um arquivo de salvamento próprio. Os dados que o script já mantém servem de base para acrescentar encontros com inimigos, inventário e missões. O exemplo só funciona em mundos, pois exige `FileStorage`. Em um prop, as chamadas de salvamento não têm efeito.

## Configuração da cena [#scene-setup]

Crie um Canvas no mundo com quatro rótulos do TMP (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) e um `statusLabel` para exibir o resultado das ações.

Adicione três botões de jogo (Attack, Heal e Rest) e vincule-os a `OnAttackClicked`, `OnHealClicked` e `OnRestClicked`, respectivamente, além de um botão Reset vinculado a `OnResetClicked`. Os quatro métodos são `public` e têm o atributo `[ExternallyVisible]`.

Adicione o componente `RpgGame` a um GameObject do mundo, arraste todos os rótulos para os campos correspondentes e defina `Save File Name` (padrão `rpg-save.bin`).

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

O arquivo de salvamento ocupa 25 bytes. O script grava os dados com um `BufferWriter`, passa `w.Span` a `FileStorage.WriteFile` e lê os dados com `new BufferReader(file.Bytes)`. Assim, tanto o salvamento quanto o carregamento exigem uma única chamada a `FileStorage`.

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

A cada avanço de nível, o HP máximo aumenta em 10, o HP é restaurado por completo e a quantidade de XP necessária para o próximo nível aumenta em 50. Ajuste os valores de acordo com o jogo. O laço `while` é importante quando o jogador recebe um bônus de XP suficiente para subir vários níveis em uma única chamada, pois aplica todos os avanços.

## Dicas e erros comuns [#tips-and-common-mistakes]

Neste exemplo, cada acionamento de um botão dispara um salvamento, pois o custo é desprezível (25 bytes por clique). Em geral, salve apenas quando houver mudanças relevantes no estado e nunca leia nem grave em `Update`. Gravar no disco a cada quadro consome parte do tempo de processamento do quadro e o tempo disponível para o script. A cota considera apenas o tamanho dos arquivos, de modo que regravar o mesmo arquivo pequeno nunca a esgota. Também não chame `FileStorage.GetTotalSize()` a cada salvamento para verificar a cota. Uma gravação que a ultrapasse falha, e o `catch` informa o erro.

`StorageReady()` verifica `FileStorageApiAllowed` e `FileStorageReadRawFiles`. O script solicita permissão se qualquer uma delas estiver ausente, pois a build atual do jogo exige as duas para criar o arquivo de salvamento (consulte [Armazenamento de arquivos](../../file-storage.md#differences-in-the-current-game-build)).

Se o arquivo de salvamento estiver corrompido, ausente ou em outra versão, inicie o jogo do zero. O jogador perde o progresso, mas ainda pode jogar.

Mantenha o estado em tipos primitivos. `int` e `byte` ocupam pouco espaço quando gravados com `BufferWriter`, então evite classes serializáveis personalizadas, a menos que de fato facilitem a criação de conteúdo. Armazene o HP em um inteiro em vez de um `float` para evitar erros de precisão e economizar bytes. Salve uma cópia do estado em vez de usar um formato que cresça sem limite (por exemplo, acrescentando cada ação ao arquivo), e reconstrua o histórico a partir de eventos ou logs separados. Serializadores que dependem de reflexão, como `Newtonsoft.Json`, não estão disponíveis, pois a reflexão fica desativada a menos que a opção Enable Reflection seja marcada em um `CCK Wasm Project Descriptor`. O procedimento usual é usar `BufferWriter` e `BufferReader`.

Para sortear valores, use `UnityEngine.Random.Range(...)` com o namespace explícito, pois `using System;` também coloca `System.Random` no escopo.

## Teste do exemplo [#test-it]

1. Use Build & Test no ferramenta de build do CCK e aceite a solicitação de permissão com File Storage e Read User Files ativados.
2. Pressione Attack algumas vezes até subir de nível, depois pressione Heal e Rest.
3. Entre novamente no mundo. O nível, o XP e o ouro são recuperados do arquivo de salvamento.
4. Pressione Reset para recomeçar. Para exibir de novo a solicitação de permissão, exclua o arquivo `WasmPermissions.json` do mundo conforme descrito em [05: Bloco de notas com gravação em disco](../05-file-storage-notepad.md#where-the-note-is-saved).

## Validador [#validator]

Cole `RpgGame.cs` no [validador](../../validator.mdx) com o contexto **World** selecionado. Nos contextos **Avatar** ou **Prop**, o validador sinaliza que `FileStorage` e `WorldPermissions` são exclusivos de mundos.

## Extensões do exemplo [#extending-it]

| Extensão | Como fazer |
| --- | --- |
| Inventário | Um array `int[] itemIds` ou `byte[] itemCounts`. Serialize o comprimento seguido dos bytes. |
| Inimigos | Um ciclo de processamento de ações pela autoridade, no estilo de `TurnBasedGame`, em que o mundo é o proprietário e a lógica do NPC representa o inimigo. |
| Missões | Um array `byte[] questFlags` cujos bits específicos mudam quando o jogador pega um item ou visita um local. |
| Multijogador | O [RPG em rede](networked-rpg.md) mostra como ampliar o exemplo para um RPG com vários jogadores no mesmo mundo. |

## Código-fonte completo [#full-source]

Também é possível baixar o código em [/assets/examples/world/RpgGame.cs](/assets/examples/world/RpgGame.cs).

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

A página [Armazenamento de arquivos](../../file-storage.md) documenta a API de salvamento, e [BufferReader e BufferWriter](../../api/buffer-reader-writer.md) explica o empacotamento de dados binários. O [Jogo idle](idle.md) usa um padrão semelhante de salvamento e carregamento baseado no tempo decorrido.
