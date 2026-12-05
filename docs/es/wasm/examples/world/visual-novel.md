---
title: Novela visual o guion gráfico
description: Motor sencillo para crear novelas visuales con ramificaciones en un mundo. Muestra el texto carácter por carácter y ofrece dos opciones en cada bifurcación.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "5f00569b5a63"
---

Este motor sencillo de diálogos con ramificaciones te sirve para crear una novela visual o un guion gráfico en un mundo. La historia se guarda en un arreglo de estructuras `DialogNode` que editas en el Inspector. Cada nodo tiene un personaje que habla, un texto, un nodo siguiente predeterminado y dos opciones con sus textos e índices de destino. El script muestra el texto carácter por carácter y luego presenta un botón para continuar o un panel con dos opciones, según las opciones que defina el nodo actual. Todo ocurre localmente en la escena, sin almacenamiento ni comunicación por red.

## Configuración de la escena

Necesitas un Canvas en el mundo con los siguientes elementos.

| Elemento | Para qué sirve |
| --- | --- |
| `speakerLabel` (TMP) | Muestra quién habla. |
| `textLabel` (TMP) | Muestra el texto del diálogo de forma gradual. |
| `continuePanel` | Contiene el botón `Advance` (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | Contiene dos botones con las etiquetas `choiceALabel` y `choiceBLabel`, conectados a `OnChoiceAClicked` y `OnChoiceBClicked`, respectivamente. |

Coloca un componente `VisualNovel` en la raíz del mundo y organiza la historia en su arreglo `nodes[]`. Cada entrada tiene `speaker` y `text`. Usa `nextDefault` para seguir la secuencia o `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto` para abrir una bifurcación.

## Estructura de los nodos

```csharp
[Serializable]
public partial struct DialogNode
{
    public string speaker;
    public string text;
    public int    nextDefault;
    public string choiceA;
    public int    choiceAGoto;
    public string choiceB;
    public int    choiceBGoto;
}
```

Estos son algunos nodos de ejemplo tal como los rellenarías en el Inspector de Unity.

```text
[0] speaker: "Narrator"  text: "You stand at a crossroads."  nextDefault: 1
[1] speaker: "Guide"     text: "Which way?"
    choiceA: "Left path"  choiceAGoto: 2
    choiceB: "Right path" choiceBGoto: 5
[2] speaker: "Narrator"  text: "You head left."  nextDefault: 3
...
```

## Partes clave del código

```csharp
void Update()
{
    if (revealed || nodes == null || nodes.Length == 0 || textLabel == null) return;
    string full = nodes[currentIndex].text ?? "";
    float t = Time.time - revealStartTime;
    int chars = Mathf.Clamp(Mathf.FloorToInt(t * charsPerSecond), 0, full.Length);
    textLabel.text = full.Substring(0, chars);
    if (chars >= full.Length) EndReveal();
}
```

`OnAdvanceClicked` muestra de golpe todo el texto si aún está apareciendo. Si ya se ve completo, pasa a `nextDefault`. `OnChoiceAClicked` y `OnChoiceBClicked` saltan al índice de destino. Los tres métodos son `public` y llevan el atributo `[ExternallyVisible]` porque los botones los invocan mediante UnityEvents.

Como `DialogNode` contiene cadenas, el generador de código fuente del CCK produce código para serializarlo. Decláralo `partial` para que el código generado pueda integrarse en el tipo.

Archivo fuente `examples/world/VisualNovel.cs`.

## Consejos y errores comunes

Guarda todo el diálogo en el Inspector como un solo `DialogNode[]`. Así evitas analizar datos durante la ejecución o leer un archivo por nodo. Si lo cargaras desde `FileStorage` durante la ejecución, tendrías que pedir permiso al usuario y hacer una llamada al anfitrión por cada lectura de lo que en realidad es un recurso estático.

Para mostrar el texto de forma gradual, toma `Time.time` en `Update` y calcula cuánto tiempo ha pasado desde el valor guardado en `revealStartTime`. El cálculo cuesta poco y los desfases a lo largo de la sesión no afectan al ritmo con que aparece el texto. Aquí no puedes usar corrutinas de Unity porque `StartCoroutine` no está disponible en los enlaces de la API. `Substring` reserva memoria una vez por fotograma mientras aparece el texto. Esa reserva es razonable, pero evita crear cadenas adicionales.

Si declaras `currentIndex` con `[WasmSerialized]`, puedes elegir el nodo inicial desde el Inspector durante las pruebas. Comprueba que `nextDefault`, `choiceAGoto` y `choiceBGoto` estén dentro de los límites de `nodes.Length` antes de saltar, porque con un índice inválido el script no hace nada ni avisa.

Si el diálogo cambia según el usuario, evita `Player.GetUsername()`, porque el nombre de usuario puede cambiar. Para guardar el progreso de cada usuario, usa `Player.GetUserId()` (requiere el permiso `AccessUserIdentity`) o simplemente `FileStorage`, que ya guarda los datos por usuario.

## Validador de scripts

Pega `VisualNovel.cs` en el [validador de scripts](../../validator.mdx) y selecciona el contexto **World**. El diálogo es completamente local, así que el script no define eventos del juego.

## Cómo ampliar el ejemplo

| Ampliación | Cómo hacerla |
| --- | --- |
| Audio para cada intervención | Añade un campo `AudioClip` a `DialogNode` y reproduce el clip en `ShowNode`. |
| Retratos | Añade un campo `Sprite` y muestra el sprite en un componente `UnityEngine.UI.Image` dedicado a los retratos. |
| Guardado del progreso | Combínalo con el patrón de guardado del [juego incremental pasivo](idle.md) para recordar el último nodo visto entre sesiones. |
| Ramificaciones según indicadores | Añade un estado `bool[] flags` y usa saltos condicionales con `goto` en `TakeChoice`. |
| Texto enriquecido | TMP admite etiquetas en línea. Inserta `<color>` / `<b>` en el texto de un nodo para dar formato a palabras concretas. |

## Código fuente completo

```csharp
using System;
using UnityEngine;
using TMPro;
using WasmScripting;

public partial class VisualNovel : WasmBehaviour
{
    [Serializable]
    public partial struct DialogNode
    {
        public string speaker;
        public string text;
        public int    nextDefault;
        public string choiceA;
        public int    choiceAGoto;
        public string choiceB;
        public int    choiceBGoto;
    }

    public DialogNode[] nodes;
    public TextMeshProUGUI speakerLabel;
    public TextMeshProUGUI textLabel;
    public TextMeshProUGUI choiceALabel;
    public TextMeshProUGUI choiceBLabel;
    public GameObject choicePanel;
    public GameObject continuePanel;

    public float charsPerSecond = 40f;

    [WasmSerialized] private int currentIndex;
    [WasmSerialized] private float revealStartTime;
    [WasmSerialized] private bool revealed;

    void Start()
    {
        if (nodes == null || nodes.Length == 0) return;
        currentIndex = Mathf.Clamp(currentIndex, 0, nodes.Length - 1);
        ShowNode(currentIndex);
    }

    void Update()
    {
        if (revealed || nodes == null || nodes.Length == 0 || textLabel == null) return;
        string full = nodes[currentIndex].text ?? "";
        float t = Time.time - revealStartTime;
        int chars = Mathf.Clamp(Mathf.FloorToInt(t * charsPerSecond), 0, full.Length);
        textLabel.text = full.Substring(0, chars);
        if (chars >= full.Length) EndReveal();
    }

    [ExternallyVisible]
    public void OnAdvanceClicked()
    {
        if (nodes == null || nodes.Length == 0) return;
        if (!revealed)
        {
            if (textLabel != null) textLabel.text = nodes[currentIndex].text;
            EndReveal();
            return;
        }
        int next = nodes[currentIndex].nextDefault;
        if (next < 0 || next >= nodes.Length) return;
        ShowNode(next);
    }

    [ExternallyVisible]
    public void OnChoiceAClicked()
    {
        if (nodes == null || nodes.Length == 0) return;
        TakeChoice(nodes[currentIndex].choiceAGoto);
    }

    [ExternallyVisible]
    public void OnChoiceBClicked()
    {
        if (nodes == null || nodes.Length == 0) return;
        TakeChoice(nodes[currentIndex].choiceBGoto);
    }

    private void TakeChoice(int goTo)
    {
        if (nodes == null || goTo < 0 || goTo >= nodes.Length) return;
        ShowNode(goTo);
    }

    private void ShowNode(int idx)
    {
        currentIndex = idx;
        revealed = false;
        revealStartTime = Time.time;

        DialogNode n = nodes[idx];
        if (speakerLabel != null) speakerLabel.text = n.speaker ?? "";
        if (textLabel != null) textLabel.text = "";

        bool hasChoices = !string.IsNullOrEmpty(n.choiceA) || !string.IsNullOrEmpty(n.choiceB);
        if (choicePanel != null) choicePanel.SetActive(false);
        if (continuePanel != null) continuePanel.SetActive(!hasChoices);

        if (choiceALabel != null) choiceALabel.text = n.choiceA ?? "";
        if (choiceBLabel != null) choiceBLabel.text = n.choiceB ?? "";
    }

    private void EndReveal()
    {
        revealed = true;
        DialogNode n = nodes[currentIndex];
        bool hasChoices = !string.IsNullOrEmpty(n.choiceA) || !string.IsNullOrEmpty(n.choiceB);
        if (choicePanel != null) choicePanel.SetActive(hasChoices);
        if (continuePanel != null) continuePanel.SetActive(!hasChoices);
    }
}
```

## Páginas relacionadas

Consulta [Almacenamiento de archivos](../../file-storage.md) si quieres guardar el progreso. En [Eventos](../../events.md) encontrarás los eventos que puedes usar en lugar de corrutinas.
