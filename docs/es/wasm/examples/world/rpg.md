---
title: RPG para un jugador
description: RPG de mundo para un jugador con HP, XP, niveles, oro, una curva de subida de nivel y partidas guardadas con FileStorage.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "170fd737bfe1"
---

Este ejemplo proporciona una base sencilla sobre la que desarrollar un RPG. Incluye tres botones de acción (Atacar, Curarse y Descansar), cuatro etiquetas de estadísticas (HP, nivel, XP y oro), subidas de nivel automáticas al superar un umbral de XP y partidas guardadas mediante `FileStorage`. El almacenamiento se organiza por mundo, pero el contenido de los archivos es local a cada cliente, de modo que cada jugador dispone de su propia partida guardada. A partir del estado que ya mantiene el script se pueden incorporar encuentros con enemigos, inventario y misiones. Solo funciona en mundos porque necesita `FileStorage`. En un prop, las llamadas de guardado no tienen efecto.

## Configuración de la escena [#scene-setup]

Se crea un Canvas en el mundo con cuatro etiquetas de TMP (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) y una etiqueta `statusLabel` que indica el resultado de las acciones.

Se añaden tres botones de juego (Atacar, Curarse y Descansar), conectados a `OnAttackClicked`, `OnHealClicked` y `OnRestClicked`, respectivamente, y un botón Reiniciar conectado a `OnResetClicked`. Los cuatro métodos son `public` y llevan el atributo `[ExternallyVisible]`.

Se coloca el componente `RpgGame` en un GameObject del mundo, se arrastran todas las etiquetas a sus campos correspondientes y se ajusta `Save File Name` (el valor predeterminado es `rpg-save.bin`).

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

El archivo de guardado ocupa 25 bytes. Los datos se escriben con un `BufferWriter`, se pasan como `w.Span` a `FileStorage.WriteFile` y se vuelven a leer con `new BufferReader(file.Bytes)`. Así, para guardar o cargar la partida basta una llamada a `FileStorage`.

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

Cada subida de nivel aumenta en 10 el máximo de HP, recupera todos los HP y eleva en 50 el costo del siguiente nivel. Las cifras se pueden ajustar al diseño del juego. El bucle `while` es importante cuando una bonificación grande de XP supera varios umbrales en una sola llamada, pues permite aplicar todas las subidas de nivel.

## Consejos y errores comunes [#tips-and-common-mistakes]

En este ejemplo, cada pulsación guarda la partida porque el costo es mínimo (25 bytes una vez por clic). En general, solo se debe guardar cuando se producen cambios relevantes del estado y nunca se debe leer ni escribir en `Update`. Guardar la partida en cada fotograma implica escribir en disco en cada uno de ellos, lo que consume tiempo de procesamiento del fotograma y agota el presupuesto de tiempo del script. La cuota solo tiene en cuenta el tamaño de los archivos, de modo que reescribir el mismo archivo pequeño nunca la llena. Tampoco hace falta invocar `FileStorage.GetTotalSize()` cada vez que se guarda para comprobar la cuota. Si una escritura fuera a superarla, la operación falla y el bloque `catch` informa del error.

`StorageReady()` comprueba tanto `FileStorageApiAllowed` como `FileStorageReadRawFiles`. La solicitud se envía si falta cualquiera de los dos permisos, porque en la versión actual del juego son necesarios ambos para crear el archivo de guardado (véase [Almacenamiento de archivos](../../file-storage.md#differences-in-the-current-game-build)).

Si el archivo de guardado está dañado, no existe o corresponde a otra versión, se inicia una partida nueva. El usuario pierde el progreso anterior, pero puede seguir jugando.

Conviene representar el estado mediante tipos primitivos. Los valores `int` y `byte` se empaquetan de forma compacta con `BufferWriter`, por lo que se evitan las clases serializables personalizadas salvo que faciliten realmente la creación del juego. Los HP se guardan como un entero en lugar de un `float` para evitar errores de precisión y ahorrar bytes. El archivo de guardado debe contener una instantánea del estado, en lugar de utilizar un formato que crezca sin límite (por ejemplo, «añadir todas las acciones al final»), y el historial se puede reconstruir a partir de eventos o registros independientes. Los serializadores basados en reflexión, como `Newtonsoft.Json`, quedan descartados salvo que se marque Enable Reflection en un `CCK Wasm Project Descriptor`, ya que la reflexión está desactivada de forma predeterminada. Lo habitual es utilizar `BufferWriter` y `BufferReader`.

Para las tiradas aleatorias se usa `UnityEngine.Random.Range(...)` con el espacio de nombres completo, puesto que `using System;` también permite acceder a `System.Random`.

## Pruebas [#test-it]

1. Usar Build & Test en la herramienta de compilación del CCK y aceptar la solicitud de permisos con File Storage y Read User Files activados.
2. Pulsar Atacar varias veces hasta subir de nivel y luego pulsar Curarse y Descansar.
3. Volver a entrar en el mundo. El nivel, los XP y el oro se recuperan de la partida guardada.
4. Pulsar Reiniciar para empezar de nuevo. Para que vuelva a aparecer la solicitud de permisos, eliminar el archivo `WasmPermissions.json` del mundo como se describe en [05: Bloc de notas con almacenamiento de archivos](../05-file-storage-notepad.md#where-the-note-is-saved).

## Validador de scripts [#validator]

Para comprobar el ejemplo, se pega `RpgGame.cs` en el [validador de scripts](../../validator.mdx) con el contexto **World**. En **Avatar** o **Prop**, el validador señala que `FileStorage` y `WorldPermissions` son exclusivos de mundos.

## Ampliaciones del ejemplo [#extending-it]

| Ampliación | Implementación |
| --- | --- |
| Inventario | Un arreglo `int[] itemIds` o `byte[] itemCounts`. Se serializa la longitud seguida de los bytes. |
| Enemigos | Un bucle de autoridad al estilo de `TurnBasedGame`, en el que el mundo es el «propietario» y la lógica de los PNJ hace de «enemigo». |
| Misiones | Un arreglo `byte[] questFlags` en el que se cambian bits concretos al recoger objetos o visitar lugares. |
| Multijugador | El [RPG sincronizado en red](networked-rpg.md) muestra cómo ampliar este ejemplo a un RPG multijugador en un mundo compartido. |

## Código fuente completo [#full-source]

El archivo también se puede descargar desde [/assets/examples/world/RpgGame.cs](/assets/examples/world/RpgGame.cs).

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

[Almacenamiento de archivos](../../file-storage.md) documenta la API de guardado y [BufferReader y BufferWriter](../../api/buffer-reader-writer.md) explica el empaquetado binario. El [juego incremental pasivo](idle.md) utiliza un patrón similar de guardado y carga basado en el tiempo.
