---
title: Juego incremental pasivo
description: Juego incremental pasivo para mundos que sigue generando recursos cuando el jugador está ausente y guarda su estado con FileStorage.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "7da250cdb21e"
---

En este juego incremental pasivo, los recursos se acumulan a un ritmo de `perSecond` unidades por segundo aunque el jugador esté fuera del mundo. Cuando vuelve, el script calcula el progreso sin conexión a partir de una marca de tiempo Unix guardada en milisegundos. Usa `BufferWriter` y `BufferReader` para escribir y leer un archivo de guardado binario compacto, y lo almacena con `FileStorage`. Para ello necesita el permiso de mundo `FileStorageApiAllowed` y, en la versión actual del juego, también `FileStorageReadRawFiles`. El script solo se ejecuta en mundos porque los enlaces de `FileStorage` y `WorldPermissions` son exclusivos de mundos.

## Configuración de la escena

Necesitas un Canvas en el mundo con `resourceLabel` (TMP), `statusLabel` (TMP) y tres botones (Save, Load y Reset) conectados a los métodos `[ExternallyVisible]` `OnSaveClicked`, `OnLoadClicked` y `OnResetClicked`, respectivamente.

Agrega un componente `Idle` a la raíz del mundo, asigna los campos de TMP, ajusta `perSecond` al ritmo que quieras y asigna a `saveFileName` una ruta fija (el valor predeterminado es `idle-save.bin`).

## Formato de guardado

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

Cada guardado ocupa 17 bytes. Los datos se empaquetan dentro del módulo, así que solo se hace una llamada al anfitrión al guardar, `FileStorage.WriteFile(saveFileName, w.Span)`, y otra al cargar, `FileStorage.ReadFile`.

## Progreso sin conexión

Guarda `(resources, lastTickUnixMs)` juntos para que el total de recursos vaya acompañado de la hora en que se registró. Al cargar, el script sigue estos pasos.

1. Lee el par `(resources, lastTickUnixMs)` guardado.
2. Calcula `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. Suma los recursos acumulados con `resources += offlineSeconds * perSecond`.
4. Establece `lastTickUnixMs = now`.

A partir de ahí, el bucle de `Update` solo se ocupa del progreso mientras el jugador está conectado. Los recursos se acumulan en tiempo real a partir de la última actualización.

## Consejos y errores comunes

Para consultar la hora del reloj, usa `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`. El módulo lee el reloj mediante WASI, así que puede obtener la hora UTC correcta dentro del entorno aislado. `Time.time` se reinicia al cargar una escena y no avanza mientras el jugador está fuera del mundo.

Guarda cuando ocurra algo concreto, por ejemplo, al pulsar un botón, adquirir una mejora o salir. Evita guardar en cada fotograma. `FileStorage.WriteFile` es una llamada al anfitrión que reescribe el archivo entero y está sujeta a una cuota.

Coloca un byte de versión al inicio del archivo de guardado. Con un solo byte puedes migrar los archivos antiguos sin intervención del jugador cuando cambies el formato. Usa el formato binario. Los serializadores de JSON que dependen de la reflexión requieren activarla en el módulo, donde está desactivada de forma predeterminada. Además, manejar 17 bytes binarios cuesta mucho menos que analizar texto. Guarda los recursos en un `double` o en un tipo entero, porque un `float` pierde precisión por encima de unos 16 millones.

Antes de acceder a cualquier archivo, llama a `StorageReady()`, que comprueba tanto `FileStorageApiAllowed` como `FileStorageReadRawFiles`. Así, el juego sigue funcionando en un mundo recién creado o si el usuario rechaza el permiso. Comprueba también si existe el archivo. Un jugador que entra por primera vez aún no tiene datos guardados. Usa `FileExists` para poder inicializar su partida, ya que en la versión actual del juego `ReadFile` lanza una excepción si el archivo no existe en vez de devolver un `CVRFile` vacío. Solicita el permiso si falta cualquiera de los dos indicadores, porque hacen falta ambos para crear el archivo de guardado (consulta [Almacenamiento de archivos](../../file-storage.md#differences-in-the-current-game-build)).

## Validador de scripts

Pega `Idle.cs` en el [validador de scripts](../../validator.mdx) y selecciona el contexto **World**. En **Avatar** o **Prop**, el validador marca `FileStorage` y `WorldPermissions` como funciones exclusivas de mundos.

## Cómo ampliar el ejemplo

| Ampliación | Cómo hacerla |
| --- | --- |
| Varios tipos de recursos | Empaqueta en un byte el número de tipos, seguido de un par `(tag, value)` por tipo. |
| Clics manuales que aportan recursos | Combina el ejemplo con el [juego incremental de clics](clicker.md). `OnClicked` añade una cantidad de golpe y `Update` mantiene la acumulación pasiva. |
| Mejoras que multiplican `perSecond` | Guarda los niveles adquiridos en un `int[]` y vuelve a calcular el ritmo al cargar. |
| Tabla de clasificación | Difunde `resources` de vez en cuando con `Networking.SendMessage` e identifica cada entrada con el nombre que devuelve `GetUsername()` para el remitente. |

## Código fuente completo

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Idle : WasmBehaviour
{
    public TextMeshProUGUI resourceLabel;
    public TextMeshProUGUI statusLabel;
    public float perSecond = 1.0f;
    public string saveFileName = "idle-save.bin";

    [WasmSerialized] private double resources;
    [WasmSerialized] private long  lastTickUnixMs;
    [WasmSerialized] private bool  permissionRequested;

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
            return;
        }

        Load();
        ApplyOfflineProgress();
        Refresh();
    }

    public void OnWorldPermissionsChanged()
    {
        if (StorageReady())
        {
            Load();
            ApplyOfflineProgress();
            Refresh();
        }
    }

    void Update()
    {
        if (!StorageReady()) return;
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        double delta = (now - lastTickUnixMs) / 1000.0;
        if (delta <= 0.0) return;
        lastTickUnixMs = now;
        resources += delta * perSecond;
        Refresh();
    }

    [ExternallyVisible]
    public void OnSaveClicked()
    {
        Save();
        SetStatus("saved");
    }

    [ExternallyVisible]
    public void OnLoadClicked()
    {
        Load();
        ApplyOfflineProgress();
        Refresh();
        SetStatus("loaded");
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        resources = 0.0;
        lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        try { if (FileStorage.FileExists(saveFileName)) FileStorage.DeleteFile(saveFileName); }
        catch (Exception ex) { SetStatus($"reset delete failed: {ex.Message}"); return; }
        Refresh();
        SetStatus("reset");
    }

    private void ApplyOfflineProgress()
    {
        if (lastTickUnixMs <= 0L) { lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); return; }
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        double offlineSeconds = (now - lastTickUnixMs) / 1000.0;
        if (offlineSeconds < 0.0) offlineSeconds = 0.0;
        resources += offlineSeconds * perSecond;
        lastTickUnixMs = now;
    }

    private void Save()
    {
        try
        {
            using var w = new BufferWriter(32);
            w.Write(SAVE_VERSION);
            w.Write(resources);
            w.Write(lastTickUnixMs);
            FileStorage.WriteFile(saveFileName, w.Span);
        }
        catch (Exception ex) { SetStatus($"save failed: {ex.Message}"); }
    }

    private void Load()
    {
        try
        {
            if (!FileStorage.FileExists(saveFileName))
            {
                resources = 0.0;
                lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                return;
            }
            CVRFile file = FileStorage.ReadFile(saveFileName);
            if (file == null || file.Length < 17) return;
            var r = new BufferReader(file.Bytes);
            r.Read(out byte version);
            if (version != SAVE_VERSION) return;
            r.Read(out double loadedResources);
            r.Read(out long loadedTick);
            resources = loadedResources;
            lastTickUnixMs = loadedTick;
        }
        catch (Exception ex) { SetStatus($"load failed: {ex.Message}"); }
    }

    private void Refresh()
    {
        if (resourceLabel != null) resourceLabel.text = $"{resources:N0}";
    }
    private void SetStatus(string s) { if (statusLabel != null) statusLabel.text = s; }
}
```

## Páginas relacionadas

En [Almacenamiento de archivos](../../file-storage.md) se describe la API de guardado. Consulta [Permisos del mundo](../../world-permissions.md) para ver cómo se solicitan y [BufferReader y BufferWriter](../../api/buffer-reader-writer.md) para ver cómo empaquetar datos binarios.
