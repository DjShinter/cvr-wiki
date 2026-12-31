---
title: Authoring a WASM Script
description: How to write a ChilloutVR WASM script, the rules every script class follows, how scripts find and call each other, adding scripts at run time, compile defines, and which C# and Unity features are not available.
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
---

A WASM script is a C# class that inherits `WasmBehaviour` and sits as a component on an object inside your world, prop or avatar. You write it much like a Unity `MonoBehaviour`, with a few rules that come from compiling it into a sandboxed module. This page covers those rules and the patterns for scripts that work together.

## Create a behaviour

In the Project window choose Create > CVR Wasm Behavior (C#). Unity creates `NewWasmBehavior.cs` from this template, with the class named after the file:

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
```

Add the script as a component to any object inside the content and build. The CCK finds every script component in the content on its own, including those on inactive objects, so no other setup is needed. The CCK Wasm Project Descriptor is optional and only holds build settings (see [Building](build-pipeline.md#project-descriptor)).

## Rules for script classes

| Rule | What happens otherwise |
| --- | --- |
| Inherit `WasmBehaviour`, directly or through your own base class. | A class that inherits `MonoBehaviour` fails to compile into the module with `CS7036` and does not run in the game. |
| Declare the class `partial`. | The build adds the other half of the class and fails with `CS0260`. |
| Keep a public constructor without parameters, or write no constructor. | A constructor with parameters fails the build with `CS7036` in a file the build generated, and a `private` or `protected` constructor without parameters fails with `WASM0001`. Do setup in `Awake` or `Start` instead. |
| Put one script class in each file, named like the file. | Unity needs the names to match for components. An extra script class in a file can also make the game create the wrong script, because the build numbers script classes by name. |
| Give every script class a unique name, even across namespaces. | The build tells script classes apart by name only, so two script classes with the same name fail the build even in different namespaces: a `CS8785` warning says a generated file name must be unique, followed by `error CS0103: The name 'WasmInitializationHelper' does not exist in the current context`. |
| Make event methods in a shared base class `protected`. | A `private` event method in a base class fails the build with `CS0122`. |
| Do not make public fields `readonly`. | The build fails with `CS0192` (see [Serialization](serialization.md#which-fields-are-included)). |

Abstract base classes are fine as long as the classes you put on objects are not abstract. A file-scoped namespace works too.

## How scripts work together

All scripts of one content run in the same module, so they work together the way Unity scripts do. A field of your script's type shows up in the inspector and arrives in the game as the other script object. `GetComponent<T>()`, `GetComponentInChildren<T>()`, `GetComponentInParent<T>()` and their plural versions find scripts of your content by their class. `static` fields are shared by all scripts of the content. Calling a method of another script is a plain C# call and costs nothing extra.

These two scripts work in worlds and props:

```csharp
using UnityEngine;
using WasmScripting;

public partial class Scoreboard : WasmBehaviour
{
    public int score;

    public void AddPoints(int points)
    {
        score += points;
        Debug.Log("[Scoreboard] score is now " + score);
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

public partial class Target : WasmBehaviour
{
    public Scoreboard scoreboard;   // drag the object with the Scoreboard here
    public int points = 10;

    void Start()
    {
        if (scoreboard == null)
            scoreboard = GetComponentInParent<Scoreboard>();
    }

    [ExternallyVisible]
    public void Hit()
    {
        if (scoreboard != null)
            scoreboard.AddPoints(points);
    }
}
```

`[ExternallyVisible]` lets a UI button or a CVR Interactable call `Hit` (see [Calling Scripts from Unity Events](unity-events-rewiring.md)). Scripts of other content are out of reach: a prop cannot find or call a world script. To reach the copies of your content on other clients, send a message with [Networking](networking.md).

## Adding scripts at run time

`AddComponent<T>()` with one of your own script classes compiles, and it works in the CCK's test mode in the editor, but in the current game build it throws in world and prop scripts. Put the script on the object in Unity with its component unticked instead, set its fields from code and switch it on with `enabled = true`. `OnEnable` runs at that moment, and `Start` before its next `Update`. These two scripts work in worlds and props:

```csharp
using UnityEngine;
using WasmScripting;

public partial class SpinnerSwitch : WasmBehaviour
{
    public Spinner spinner;   // a Spinner in this prop or world, unticked in the inspector

    [ExternallyVisible]
    public void StartSpinning()
    {
        if (spinner == null) return;

        spinner.degreesPerSecond = 180f;
        spinner.enabled = true;   // OnEnable runs now, Start before its next Update
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

public partial class Spinner : WasmBehaviour
{
    public float degreesPerSecond = 45f;

    void Update()
    {
        transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f);
    }
}
```

Adding Unity components such as a `Light` is world-only (see [What only world scripts can call](architecture.md#what-only-world-scripts-can-call)), and avatar scripts cannot add anything in the current game build.

## Compile defines

The build defines exactly one content type symbol, so you can leave out code that does not apply:

| Define | Set when you build |
| --- | --- |
| `CVR_SCRIPTING_CONTEXT_WORLD` | A world |
| `CVR_SCRIPTING_CONTEXT_PROP` | A prop |
| `CVR_SCRIPTING_CONTEXT_AVATAR` | An avatar |
| `CVR_SCRIPTING_ENVIRONMENT` | Always, in the WASM build, but never in Unity's own compile |

Put world-only calls behind `#if CVR_SCRIPTING_CONTEXT_WORLD`: in a prop or avatar they would compile but do nothing. Use `#if !CVR_SCRIPTING_ENVIRONMENT` for code that only Unity should see, such as editor helpers or attributes the module does not have. Your own defines come from Project Defines on the project descriptor.

This example is for a world or a prop. In an avatar, `lamp.enabled = true` throws in the current game build (see [Avatar scripts](permissions.md#avatar-scripts)).

```csharp
using UnityEngine;
using WasmScripting;

public partial class Lamp : WasmBehaviour
{
    public Light lamp;

    void Start()
    {
#if CVR_SCRIPTING_CONTEXT_WORLD
        RenderSettings.fog = true;   // world only, so it is left out of prop and avatar builds
#endif
        lamp.enabled = true;
    }

#if !CVR_SCRIPTING_ENVIRONMENT
    // Compiled by Unity for the inspector, never compiled into the module.
    [ContextMenu("Find Lamp")]
    void FindLamp()
    {
        lamp = GetComponentInChildren<Light>();
    }
#endif
}
```

## What is not available

| Not available | What to do instead |
| --- | --- |
| `StartCoroutine`, `Invoke`, `InvokeRepeating` | They do not compile. Count time in `Update`. |
| Threads, and `async` code that waits | The module has no threads and nothing resumes an awaiting method (see [How Scripts Run](architecture.md#one-thread-one-call-at-a-time)). |
| `System.IO`, `System.Net`, `UnityEngine.Application` and other APIs outside the sandbox | [Not Exposed](api/not-exposed.md) lists replacements, such as [File Storage](file-storage.md) in worlds. |
| Reflection (`Type.GetType`, `GetMethod`, `Activator.CreateInstance`) | Use a `switch` or delegates, or turn on Enable Reflection (see [Building](build-pipeline.md#reflection)). |
| `OnMouseDown` and the other mouse events, `OnGUI` | Use a UI button, a CVR Interactable or `CVRInput` (see [Events](events.md#mouse-events)). |
| `Debug.DrawLine` and `Debug.DrawRay` | They compile but draw nothing. |
| Data in your own ScriptableObject assets | Keep shared data in fields on a script. |
| Scripts on prefab assets outside the scene | Place the object in your scene or prop, inactive if needed, and copy it with `Instantiate` (worlds only). |
| An `Animator` animating fields of your script | Drive the values from code, or read Animator parameters. |

## Before you build

Check that every class on an object inherits `WasmBehaviour` and is `partial`, that world-only calls in shared scripts sit behind `#if CVR_SCRIPTING_CONTEXT_WORLD`, and that every method a button calls has `[ExternallyVisible]`. The [Script Validator](validator.mdx) checks a script against these rules before you start a Unity build.

## Related

[Events](events.md) lists every event with its signature, [Serialization](serialization.md) which fields reach the game, [What a Script Can Touch](permissions.md) why a call might be refused, and [Building](build-pipeline.md) what happens when you press build.
