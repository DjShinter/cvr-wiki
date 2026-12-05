---
title: RPG para un jugador
description: RPG para un jugador en un mundo, con HP, XP, niveles, oro, una curva de subida de nivel y guardado mediante FileStorage.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "de9fd1ab41fd"
---

Este es un RPG básico que puedes tomar como punto de partida. Tiene tres botones de acción (Attack, Heal y Rest), cuatro etiquetas de estadísticas (HP, Level, XP y Gold), subida de nivel automática al alcanzar un umbral de XP y guardado mediante `FileStorage`. El almacenamiento es específico de cada mundo y cada cliente local conserva sus propios archivos, así que cada jugador tiene su propia partida guardada. Puedes aprovechar el estado que ya mantiene el script para añadir encuentros con enemigos, un inventario y misiones. El script se ejecuta en un mundo porque necesita `FileStorage`.

## Configuración de la escena

Crea un Canvas en el mundo con cuatro etiquetas de TMP (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) y una etiqueta `statusLabel` para indicar el resultado de las acciones.

Agrega tres botones de acción (Attack, Heal y Rest) y conéctalos a `OnAttackClicked`, `OnHealClicked` y `OnRestClicked`, respectivamente. Agrega también un botón Reset conectado a `OnResetClicked`. Los cuatro métodos son `public` y llevan el atributo `[ExternallyVisible]`.

Coloca el componente `RpgGame` en la raíz del mundo, asigna todas las etiquetas y configura `saveFileName` (el valor predeterminado es `rpg-save.bin`).

## Formato de guardado

```text
[1 byte  ] SAVE_VERSION
[4 bytes ] maxHp
[4 bytes ] hp
[4 bytes ] level
[4 bytes ] xp
[4 bytes ] gold
[4 bytes ] xpForNext
```

El archivo de guardado ocupa 25 bytes. Los datos se escriben con un `BufferWriter`, se pasan como `w.Span` a `FileStorage.WriteFile` y se recuperan con `new BufferReader(file.Bytes)`. Cada guardado y cada carga requiere una sola llamada al anfitrión mediante `FileStorage`.

## Curva de subida de nivel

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

Cada subida de nivel aumenta en 10 los HP máximos, restaura todos los HP y aumenta en 50 los XP necesarios para el siguiente nivel. Ajusta esos números a tu juego. Si una bonificación de XP permite superar varios umbrales en una sola llamada, el bucle `while` aplica cada subida de nivel.

## Consejos y errores comunes

En este ejemplo se guarda cada vez que pulsas un botón, porque el costo es mínimo (25 bytes por pulsación). En general, guarda solo cuando haya cambios importantes en el estado. Evita leer o escribir en `Update`, ya que guardar en cada fotograma agota enseguida la cuota sin aportar nada. Evita también llamar a `FileStorage.GetTotalSize()` en cada guardado para comprobar la cuota. Cuando una escritura excede la cuota, falla y el bloque `catch` informa del error.

`StorageReady()` comprueba `FileStorageApiAllowed` y `FileStorageReadRawFiles`. Si falta cualquiera de los dos, el script solicita permiso, porque la versión actual del juego requiere ambos para crear el archivo de guardado (consulta [Almacenamiento de archivos](../../file-storage.md#differences-in-the-current-game-build)).

Si el archivo de guardado está dañado, falta o tiene una versión distinta, empieza una partida nueva. El jugador pierde su progreso, pero puede seguir jugando.

Guarda el estado en tipos primitivos. `int` y `byte` ocupan poco al empaquetarlos con `BufferWriter`. Usa clases serializables personalizadas solo si te facilitan la creación del juego y guarda los HP como entero en vez de como `float` para evitar errores de precisión y ahorrar bytes. Guarda una instantánea del estado del juego para que el archivo no crezca sin límite, como ocurriría si agregaras cada acción. Si necesitas un historial, usa los eventos o registros separados. El módulo desactiva la reflexión de forma predeterminada, así que evita los serializadores que dependen de ella, como `Newtonsoft.Json`. Lo habitual es usar `BufferWriter` y `BufferReader`.

Para generar valores aleatorios, usa `UnityEngine.Random.Range(...)` con el espacio de nombres completo, porque `using System;` también deja disponible `System.Random`.

## Validador de scripts

Pega `RpgGame.cs` en el [validador de scripts](../../validator.mdx) y selecciona el contexto **World**. En **Avatar** o **Prop**, el validador marca `FileStorage` y `WorldPermissions` como funciones exclusivas de mundos.

## Cómo ampliar el ejemplo

| Ampliación | Cómo hacerla |
| --- | --- |
| Inventario | Usa un arreglo `int[] itemIds` o `byte[] itemCounts`. Serializa primero la longitud y luego los bytes. |
| Enemigos | Usa un bucle como el de `TurnBasedGame`, con el mundo como propietario y la lógica de los PNJ en el papel del enemigo. |
| Misiones | Usa un arreglo `byte[] questFlags` y cambia bits concretos cuando el jugador recoja un objeto o visite un lugar. |
| Multijugador | El [RPG sincronizado en red](networked-rpg.md) muestra cómo ampliar este ejemplo para que varios jugadores jueguen en un mundo compartido. |

## Código fuente completo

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

## Páginas relacionadas

En [Almacenamiento de archivos](../../file-storage.md) se describe la API de guardado. En [BufferReader y BufferWriter](../../api/buffer-reader-writer.md) se explica cómo empaquetar datos binarios. El [juego incremental pasivo](idle.md) usa un patrón de guardado y carga similar, basado en el tiempo.
