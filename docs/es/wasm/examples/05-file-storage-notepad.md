---
title: "05: Bloc de notas con almacenamiento de archivos"
description: Bloc de notas para mundos que guarda texto en disco mediante FileStorage, solicita permisos del mundo y recibe texto a través de eventos de la interfaz.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "789074d8c654"
---

Este bloc de notas solo funciona en mundos y conserva el texto en disco entre sesiones. Mediante la reconexión de llamadas persistentes, el componente `TMP_InputField` pasa el texto de su evento `onValueChanged(string)` al método `OnTextChanged(string)`. Los botones permiten guardar el texto en un archivo de `FileStorage`, cargarlo de nuevo en el campo de entrada o borrarlo. En la primera ejecución, el script solicita `FileStorageApiAllowed` con una cuota de 64 KB. Si el usuario deniega el permiso, el bloc sigue funcionando y muestra un mensaje de estado.

## Configuración de la escena (contexto de mundo) [#scene-setup-world-context]

1. Crear un `Canvas` en el espacio del mundo.
2. Añadir un objeto hijo con un `TMP_InputField` para introducir el texto. El campo se puede configurar para que admita varias líneas.
3. Añadir, de forma opcional, un objeto hijo con un `TextMeshProUGUI` para mostrar una copia del texto cargado.
4. Añadir un objeto hijo con un `TextMeshProUGUI` para mostrar los mensajes de estado.
5. Añadir tres objetos hijos con un componente `Button` en cada uno y asignarles los nombres `SaveBtn`, `LoadBtn` y `ClearBtn`.
6. Crear un GameObject con el script `Notepad` y asignar el componente `TMP_InputField` al campo `Input Field`, la etiqueta de TMP que muestra el texto cargado al campo opcional `Display Label` y la etiqueta de estado a `Status Label`. El valor predeterminado de `File Name` es `"notepad.txt"`.
7. Añadir en la lista `On Value Changed (String)` de `TMP_InputField` una llamada cuyo destino sea `Notepad` y seleccionar la entrada dinámica `OnTextChanged`, de modo que el método reciba el texto actual con cada pulsación de tecla.
8. Configurar `Button.OnClick ()` en los tres botones para que cada uno llame a su método, ya sea `OnSaveClicked`, `OnLoadClicked` o `OnClearClicked`.
9. Añadir un componente `CCKWasmProjectDescriptor` a la raíz del mundo.

## Código [#code]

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

El archivo de ejemplo es `examples/05_Notepad.cs`.

La API de TMPro disponible para WASM expone `TMP_InputField`, incluida la propiedad `text` y el método `SetTextWithoutNotify`. Al cargar o borrar el texto, el script usa `SetTextWithoutNotify` para cambiar el contenido del campo sin que `onValueChanged` vuelva a invocar `OnTextChanged`. En ambos casos, el campo debe formar parte del mismo contenido que el script (alcance `Self`).

## Solicitud y aplicación de permisos [#permission-flow]

1. En la primera ejecución, `Start` llama a `WorldPermissions.Request(...)` y se abre la página de permisos, donde el usuario puede aprobar la solicitud, ajustar la cuota o denegarla. La solicitud incluye `FileStorageReadRawFiles` porque, en la versión actual del juego, el primer guardado de un archivo nuevo lanza una excepción si falta ese permiso, como se describe en [Almacenamiento de archivos](../file-storage.md#differences-in-the-current-game-build). El bloque `try`/`catch` que protege la escritura informa de ese error en la línea de estado.
2. El anfitrión emite el evento del juego `OnWorldPermissionsChanged`, cuyo método se detecta por el nombre y, por tanto, no requiere ningún atributo. El script vuelve a leer `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` y actualiza la línea de estado.
3. En sesiones posteriores, los permisos guardados se cargan desde `WasmPermissions.json` antes de ejecutar el script, de modo que `FileStorageApiAllowed` ya vale verdadero si se concedió el permiso. La variable `permissionsRequested` solo evita que se muestre la solicitud por segunda vez en la misma sesión.

El usuario puede cambiar los permisos en cualquier momento desde la interfaz de CVR, en cuyo caso el script vuelve a recibir `OnWorldPermissionsChanged`. En [Permisos del mundo](../world-permissions.md) se muestra lo que ve el usuario al recibir la solicitud.

## Estructura de los archivos en disco [#file-layout-on-disk]

```text
%LOCALAPPDATA%/ChilloutVR/WorldData/{worldId}/
├── WasmPermissions.json
└── LocalStorage/
    ├── index.wasmdata
    └── {hash-of-"notepad.txt"}.wasmdata
```

Cada archivo de datos comienza con la cabecera `[1 byte filename length][N bytes UTF-8 filename][128 bytes random XOR key]`, seguida del contenido cifrado con XOR. Los datos se escriben primero en un archivo `.part.wasmdata`, que sustituye al anterior al completarse la escritura. En [Almacenamiento de archivos](../file-storage.md) se documentan la API y el formato completo.

## Modelo de permisos [#permission-model]

Solo el enlazador de mundos expone `FileStorage.*`, `WorldPermissions.Request` y `WorldSettings.*`. En los módulos de props y avatares, el anfitrión proporciona implementaciones vacías para esas importaciones, por lo que las llamadas no tienen efecto y devuelven los valores predeterminados. En un mundo, cada llamada a `FileStorage` comprueba además `FileStorageApiAllowed` y la cuota. Tanto el procesamiento de texto como las llamadas a `Encoding.UTF8.GetBytes` y `GetString` se ejecutan como código C# en el módulo, sin pasar por los enlaces de la API.

## Comportamiento sin permiso [#when-permission-is-denied]

Cada manejador vuelve a comprobar `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` antes de acceder a la API de archivos y protege la llamada con `try`/`catch`. Si el usuario deniega el permiso o lo revoca más adelante, la interfaz sigue funcionando y las operaciones de guardado, carga y borrado indican en la línea de estado qué ha fallado.

## Ampliaciones del ejemplo [#extending-it]

| Ampliación | Implementación |
| --- | --- |
| Varias notas | Se añade un método `public` marcado con `[ExternallyVisible]` y con la firma `void SetFileName(string)` para llamarlo desde un `TMP_Dropdown`. |
| Guardado automático | En `OnTextChanged` se activa un indicador de cambios sin guardar, y `Update` guarda el texto cuando transcurre un segundo sin que el usuario escriba. |
| Indicador de cuota | Se consultan `FileStorage.GetTotalSize()` y `FileStorage.GetTotalCapacity()` cada pocos segundos para mostrar un mensaje como `"Used: 12.3 KB of 64.0 KB"`. |
| Formatos binarios | Los datos se preparan con `WasmScripting.BufferWriter` y se pasa `writer.Span` a `FileStorage.WriteFile`. Para recuperar los datos se usa `new BufferReader(file.Bytes)`, como en el ejemplo del [juego incremental pasivo](world/idle.md). |

El recorrido de la cadena desde el campo de entrada hasta `OnTextChanged` se describe en [Reconexión de eventos de Unity](../unity-events-rewiring.md).
