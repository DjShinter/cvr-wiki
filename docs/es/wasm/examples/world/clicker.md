---
title: Juego incremental de clics
description: Juego incremental de clics para un jugador en el que alcanzar ciertos recuentos desbloquea objetos en la escena del mundo.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "8af844f52b72"
---

Un botón incrementa un contador. Cada vez que el recuento alcanza un umbral configurado, se hace visible el `GameObject` correspondiente, como un pedestal, una decoración o una puerta. El estado es local y cada jugador lleva su propio recuento sin sincronizarlo en red. Configura los niveles de desbloqueo en el Inspector. El estado se guarda en campos `[WasmSerialized]` y el HUD solo se actualiza cuando cambia el estado.

## Configuración de la escena

Crea un Canvas en el mundo con dos botones, «Click» (`onClick` llama a `OnClicked`) y «Reset» (`onClick` llama a `OnResetClicked`), y dos componentes `TextMeshProUGUI` llamados `countLabel` y `hintLabel`.

Agrega un componente `Clicker` a la raíz del mundo, asigna los dos campos de TMP y rellena el arreglo `tiers[]` en el Inspector. Cada nivel tiene una referencia al `GameObject` que se activará o desactivará, un umbral y una etiqueta que el jugador pueda entender. Deja inactivos los GameObjects de los niveles al inicio. El script los activa a medida que el contador alcanza los umbrales correspondientes.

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

Archivo fuente `examples/world/Clicker.cs`.

`Tier` es una estructura `[Serializable]` con un `GameObject` y un `string`. El generador de código fuente del CCK produce el código de serialización de esa estructura. Declara como `partial` estos tipos anidados para que puedan incorporar la parte generada.

## Consejos y errores comunes

Mantén `count` marcado con `[WasmSerialized]` para que el valor inicial del Inspector se conserve durante la ejecución. Configura los niveles en el Inspector para poder arrastrar y soltar sus referencias sin construir el arreglo mediante código durante la ejecución.

Modifica la escena solo cuando cambie el nivel desbloqueado. Recorrer el arreglo de niveles en cada clic cuesta poco y ocurre dentro del módulo. Las llamadas a `SetActive` se ejecutan solo cuando `newUnlocked` difiere de `unlockedIndex`, así que basta con una llamada a `SetActive(...)` por cambio de nivel. Puedes interpolar la cadena una vez por evento sin crear un `StringBuilder` por clic. El costo sigue siendo bajo incluso con miles de clics por segundo.

Si quieres guardar el progreso, evita escribir `count` en `FileStorage` con cada clic. Guarda al reiniciar, al desbloquear algo o tras un breve periodo de inactividad, como en [Juego incremental pasivo](idle.md). Sincroniza el recuento solo si tienes un modo multijugador. En estos juegos el progreso suele ser individual y la sincronización obliga a decidir quién puede modificarlo.

## Validador de scripts

Pega `Clicker.cs` en el [validador de scripts](../../validator.mdx) y selecciona el contexto **World**. El script también puede ejecutarse en un objeto generable porque no usa funciones exclusivas de mundos.

## Cómo ampliar el ejemplo

Para que el contador suba con el tiempo, añade clics automáticos como punto de partida hacia un [juego incremental pasivo](idle.md). Si quieres que una mejora tenga un costo, réstalo de `count` cuando se desbloquee la mejora y devuélvelo al reiniciar. Para dar una respuesta sonora, agrega un `AudioSource` en un objeto hijo y reproduce un clip en `OnClicked` (`AudioSource.Play()` está disponible en los enlaces de la API).

## Código fuente completo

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
