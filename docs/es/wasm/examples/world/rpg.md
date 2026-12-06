---
title: RPG para un jugador
description: RPG para un jugador diseñado para mundos, con HP, XP, niveles, oro, una curva de subida de nivel y partidas guardadas mediante FileStorage.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "de9fd1ab41fd"
---

Este ejemplo sirve de base para crear un RPG. Incluye tres botones de acción («Atacar», «Curarse» y «Descansar») y cuatro etiquetas de estadísticas («HP», «Nivel», «XP» y «Oro»). El jugador sube de nivel automáticamente al alcanzar el umbral de XP y la partida se guarda mediante `FileStorage`.

El almacenamiento se organiza por mundo, pero el contenido de los archivos es local a cada cliente, por lo que cada jugador conserva su propia partida. El estado que ya mantiene el script sirve para incorporar encuentros con enemigos, un inventario y misiones. El script se ejecuta en un mundo, principalmente porque necesita `FileStorage`.

## Configuración de la escena [#scene-setup]

La interfaz se monta en un Canvas del mundo con cuatro etiquetas de TMP (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) y una etiqueta `statusLabel` que muestra el resultado de las acciones.

Los botones «Atacar», «Curarse» y «Descansar» se conectan, respectivamente, a `OnAttackClicked`, `OnHealClicked` y `OnRestClicked`, y el botón «Reiniciar» se conecta a `OnResetClicked`. Los cuatro métodos son `public` y llevan el atributo `[ExternallyVisible]`.

El componente `RpgGame` se añade a la raíz del mundo. En él se asignan todas las etiquetas y se configura `saveFileName` (el valor predeterminado es `rpg-save.bin`).

## Formato de guardado [#save-format]

```text
[1 byte  ] SAVE_VERSION
[4 bytes ] maxHp
[4 bytes ] hp
[4 bytes ] level
[4 bytes ] xp
[4 bytes ] gold
[4 bytes ] xpForNext
```

Para escribir el archivo de guardado de 25 bytes, el script empaqueta los datos con un `BufferWriter` y los pasa como `w.Span` a `FileStorage.WriteFile`. Al cargar la partida, el script lee los datos con `new BufferReader(file.Bytes)`. Tanto al guardar como al cargar basta una llamada al anfitrión mediante `FileStorage`.

## Curva de subida de nivel [#level-up-curve]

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

Al subir de nivel, el máximo de HP aumenta en 10, la salud se recupera por completo y el siguiente nivel cuesta 50 XP más. Estas cifras se pueden ajustar al diseño del juego. El bucle `while` permite aplicar todas las subidas de nivel si una bonificación grande de XP supera varios umbrales en una sola llamada.

## Consejos y errores comunes [#tips-and-common-mistakes]

En este ejemplo, cada pulsación guarda la partida porque escribir solo 25 bytes apenas tiene costo. Por lo general, el guardado se reserva para cambios importantes en el estado y las lecturas y escrituras deben quedar fuera de `Update`, ya que guardar la partida en cada fotograma agota rápidamente la cuota sin aportar ninguna ventaja. Tampoco hace falta llamar a `FileStorage.GetTotalSize()` cada vez que se guarda la partida para comprobar la cuota. Si una escritura rebasa el límite, la operación falla y el bloque `catch` informa del error.

`StorageReady()` comprueba los permisos `FileStorageApiAllowed` y `FileStorageReadRawFiles`. Si falta alguno, el script envía la solicitud, ya que en la versión actual del juego hacen falta ambos para crear el archivo de guardado. Esta condición se detalla en [Almacenamiento de archivos](../../file-storage.md#differences-in-the-current-game-build).

Si el archivo de guardado falta, está dañado o corresponde a otra versión, el script inicia una partida nueva. Así se puede seguir jugando aunque se pierda el progreso anterior.

El estado se representa con tipos primitivos, ya que los valores `int` y `byte` se empaquetan de forma compacta con `BufferWriter`. Las clases serializables personalizadas solo se justifican si facilitan la creación del juego. Para evitar errores de precisión y ahorrar bytes, los HP se guardan como un entero en lugar de un `float`.

El archivo de guardado contiene una instantánea del estado. Si registrara cada acción, por ejemplo, el archivo crecería sin límite. El historial se puede reconstruir a partir de los eventos o de registros separados. Los serializadores que dependen de la reflexión, como `Newtonsoft.Json`, quedan descartados porque el módulo desactiva la reflexión de forma predeterminada. El método habitual es usar `BufferWriter` y `BufferReader`.

Para las tiradas aleatorias, se usa `UnityEngine.Random.Range(...)` con el espacio de nombres completo, ya que `using System;` también pone `System.Random` al alcance del script.

## Validador de scripts [#validator]

Para validar el script, se pega el contenido de `RpgGame.cs` en el [validador de scripts](../../validator.mdx) con el contexto **World**. En los contextos **Avatar** y **Prop**, el validador indica que `FileStorage` y `WorldPermissions` solo están disponibles para mundos.

## Ampliaciones del ejemplo [#extending-it]

| Ampliación | Implementación |
| --- | --- |
| Inventario | Se usa un arreglo `int[] itemIds` o `byte[] itemCounts` y se serializan la longitud y los bytes, en ese orden. |
| Enemigos | Se usa un bucle de autoridad como el de `TurnBasedGame`, con el mundo como propietario y la lógica de los PNJ a cargo de los enemigos. |
| Misiones | En un arreglo `byte[] questFlags`, se cambian bits concretos cuando el jugador recoge un objeto o visita un lugar. |
| Multijugador | El [RPG sincronizado en red](networked-rpg.md) adapta este ejemplo a una partida multijugador en un mundo compartido. |

## Código fuente completo [#full-source]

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

## Páginas relacionadas [#related]

[Almacenamiento de archivos](../../file-storage.md) documenta la API de guardado y [BufferReader y BufferWriter](../../api/buffer-reader-writer.md) explica cómo empaquetar datos binarios. El [juego incremental pasivo](idle.md) sigue un patrón parecido de guardado y carga basado en el tiempo.
