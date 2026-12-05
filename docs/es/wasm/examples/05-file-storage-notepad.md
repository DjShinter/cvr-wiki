---
title: "05: Bloc de notas con almacenamiento de archivos"
description: Un bloc de notas para mundos que guarda texto en disco con FileStorage, solicita permisos del mundo y recibe texto mediante eventos de la interfaz.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "789074d8c654"
---

Este bloc de notas para mundos conserva el texto en disco entre sesiones. La reconexión de llamadas persistentes hace que `TMP_InputField` pase el texto de `onValueChanged(string)` a `OnTextChanged(string)`. Los botones Save, Load y Clear guardan, cargan y borran el texto de un archivo de `FileStorage`. Al cargar, el texto vuelve al campo de entrada. La primera vez que se ejecuta, el script solicita `FileStorageApiAllowed` con una cuota de 64 KB. Si el usuario rechaza la solicitud, el bloc sigue funcionando y muestra un mensaje de estado.

## Configuración de la escena (contexto de mundo)

1. Crea un `Canvas` en el espacio del mundo.
2. Agrega un hijo `TMP_InputField` para escribir el texto. Puedes permitir varias líneas.
3. Si quieres mostrar el texto cargado aparte, agrega un hijo `TextMeshProUGUI`.
4. Agrega un hijo `TextMeshProUGUI` para los mensajes de estado.
5. Agrega tres hijos `Button` llamados `SaveBtn`, `LoadBtn` y `ClearBtn`.
6. Crea un GameObject con el script `Notepad`. Asigna el `TMP_InputField` a `Input Field`, el texto TMP que muestra lo cargado a `Display Label` (o deja ese campo vacío) y el texto TMP de estado a `Status Label`. El valor predeterminado de `File Name` es `"notepad.txt"`.
7. En la lista `On Value Changed (String)` de `TMP_InputField`, agrega una llamada que apunte a `Notepad` y selecciona la entrada dinámica `OnTextChanged`. Así se pasa el texto actual cada vez que el usuario pulsa una tecla.
8. Configura `Button.OnClick ()` para que el botón correspondiente llame a `OnSaveClicked`, `OnLoadClicked` o `OnClearClicked`.
9. Agrega un `CCKWasmProjectDescriptor` a la raíz del mundo.

## Código

```csharp
using System;
using System.Text;
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Notepad : WasmBehaviour
{
    public TMP_InputField inputField;
    public TextMeshProUGUI displayLabel;
    public TextMeshProUGUI statusLabel;
    public string fileName = "notepad.txt";

    [WasmSerialized] private string pendingText = string.Empty;
    [WasmSerialized] private bool permissionsRequested;

    void Start()
    {
        if (!permissionsRequested)
        {
            WorldPermissions.Request(new WorldPermissions
            {
                FileStorageApiAllowed = true,
                // The current game build cannot create a file without this.
                FileStorageReadRawFiles = true,
                FileStorageStorageLimit = 64 * 1024,
            });
            permissionsRequested = true;
        }
        LoadFromDisk();
    }

    [ExternallyVisible]
    public void OnTextChanged(string text)
    {
        pendingText = text ?? string.Empty;
    }

    [ExternallyVisible]
    public void OnSaveClicked()
    {
        if (!WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("FileStorage permission not granted.");
            return;
        }
        if (string.IsNullOrEmpty(fileName))
        {
            SetStatus("File name is empty.");
            return;
        }

        try
        {
            byte[] bytes = Encoding.UTF8.GetBytes(pendingText);
            FileStorage.WriteFile(fileName, bytes.AsSpan());
            SetStatus($"Saved {bytes.Length} bytes.");
        }
        catch (Exception ex)
        {
            SetStatus($"Save failed: {ex.Message}");
        }
    }

    [ExternallyVisible]
    public void OnLoadClicked()
    {
        LoadFromDisk();
    }

    [ExternallyVisible]
    public void OnClearClicked()
    {
        try
        {
            if (FileStorage.FileExists(fileName))
                FileStorage.DeleteFile(fileName);
            pendingText = string.Empty;
            if (inputField != null) inputField.SetTextWithoutNotify(string.Empty);
            if (displayLabel != null) displayLabel.text = string.Empty;
            SetStatus("Cleared.");
        }
        catch (Exception ex)
        {
            SetStatus($"Clear failed: {ex.Message}");
        }
    }

    public void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("Permission granted.");
            LoadFromDisk();
        }
        else
        {
            SetStatus("Permission denied.");
        }
    }

    private void LoadFromDisk()
    {
        if (!WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("Waiting for storage permission...");
            return;
        }
        if (string.IsNullOrEmpty(fileName))
        {
            SetStatus("File name is empty.");
            return;
        }

        try
        {
            if (!FileStorage.FileExists(fileName))
            {
                SetStatus("No saved note.");
                return;
            }

            CVRFile file = FileStorage.ReadFile(fileName);
            string text = (file != null && file.Length > 0)
                ? Encoding.UTF8.GetString(file.Bytes)
                : string.Empty;

            pendingText = text;
            if (inputField != null) inputField.SetTextWithoutNotify(text);
            if (displayLabel != null) displayLabel.text = text;
            SetStatus($"Loaded {text.Length} chars.");
        }
        catch (Exception ex)
        {
            SetStatus($"Load failed: {ex.Message}");
        }
    }

    private void SetStatus(string text)
    {
        if (statusLabel != null) statusLabel.text = text;
    }
}
```

El código está en `examples/05_Notepad.cs`.

Los enlaces de la API de TMPro incluyen `TMP_InputField`, con `text` y `SetTextWithoutNotify`. El script usa `SetTextWithoutNotify` al cargar o borrar para que la escritura en el campo no vuelva a disparar `onValueChanged` y, con ello, `OnTextChanged`. En ambos casos, escribir en el campo requiere que esté dentro de tu propio contenido (alcance `Self`).

## Cómo se solicitan y se aplican los permisos

1. En la primera ejecución, `Start` llama a `WorldPermissions.Request(...)`. Se abre la página de permisos y el usuario puede aprobar la solicitud, ajustar la cuota o rechazarla. La solicitud incluye `FileStorageReadRawFiles` porque, en la versión actual del juego, guardar un archivo nuevo por primera vez lanza una excepción si falta ese permiso. Consulta [Almacenamiento de archivos](../file-storage.md#differences-in-the-current-game-build). El bloque `try`/`catch` del guardado avisa de ese error en la línea de estado.
2. El anfitrión dispara el evento del juego `OnWorldPermissionsChanged`. El método se detecta por el nombre y no necesita ningún atributo. El script vuelve a leer `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` y actualiza la línea de estado.
3. En sesiones posteriores, los permisos guardados se cargan desde `WasmPermissions.json` antes de ejecutar el script. Si el usuario concedió el permiso, `FileStorageApiAllowed` ya es verdadero. `permissionsRequested` solo evita volver a mostrar la solicitud en la misma sesión.

El usuario puede cambiar los permisos en cualquier momento desde la interfaz de CVR. Cuando lo hace, el script vuelve a recibir `OnWorldPermissionsChanged`. Consulta [Permisos del mundo](../world-permissions.md) para ver qué aparece al solicitar el permiso.

## Disposición de los archivos en disco

```text
%LOCALAPPDATA%/ChilloutVR/WorldData/{worldId}/
├── WasmPermissions.json
└── LocalStorage/
    ├── index.wasmdata
    └── {hash-of-"notepad.txt"}.wasmdata
```

Cada archivo de datos comienza con `[1 byte filename length][N bytes UTF-8 filename][128 bytes random XOR key]`, seguido del contenido cifrado con XOR. La escritura se hace primero en un archivo `.part.wasmdata`, que reemplaza al anterior cuando termina la operación. Consulta [Almacenamiento de archivos](../file-storage.md) para ver el formato completo y la API.

## Modelo de permisos

Solo el enlazador de mundos ofrece enlaces para `FileStorage.*`, `WorldPermissions.Request` y `WorldSettings.*`. En el módulo de un objeto generable o de un avatar, el anfitrión proporciona implementaciones vacías para esas importaciones, así que las llamadas devuelven valores predeterminados y no tienen efecto. En un mundo, cada llamada a `FileStorage` también comprueba `FileStorageApiAllowed` y la cuota. El manejo de texto y las llamadas a `Encoding.UTF8.GetBytes` / `GetString` se ejecutan como código C# dentro del módulo, sin pasar por los enlaces de la API.

## Cuando el usuario deniega el permiso

Cada manejador vuelve a comprobar `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` antes de usar la API de archivos y envuelve la llamada en `try`/`catch`. Si el usuario deniega el permiso o lo revoca más tarde, la interfaz sigue funcionando y los botones de guardar, cargar y borrar muestran el problema en la línea de estado.

## Cómo ampliar el ejemplo

| Ampliación | Cómo hacerlo |
| --- | --- |
| Varias notas | Agrega un método `public` marcado con `[ExternallyVisible]` y con la firma `void SetFileName(string)`. Invócalo desde un `TMP_Dropdown`. |
| Guardado automático | Marca que hay cambios sin guardar en `OnTextChanged` y guarda desde `Update` después de un segundo sin escribir. |
| Indicador de cuota | Lee `FileStorage.GetTotalSize()` y `FileStorage.GetTotalCapacity()` cada pocos segundos y muestra `"Used: 12.3 KB of 64.0 KB"`. |
| Formatos binarios | Prepara los datos con `WasmScripting.BufferWriter` y pasa `writer.Span` a `FileStorage.WriteFile`. Luego lee el archivo con `new BufferReader(file.Bytes)`. El ejemplo del [juego incremental](world/idle.md) muestra cómo hacerlo. |

En [Reconexión de eventos de Unity](../unity-events-rewiring.md) se explica cómo llega la cadena del campo de entrada a `OnTextChanged`.
