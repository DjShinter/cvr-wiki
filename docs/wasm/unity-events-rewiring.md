---
title: Calling Scripts from Unity Events
description: How to call a method of a ChilloutVR WASM script from a UI Button, Toggle, Slider or input field, a CVR Interactable or another UnityEvent, which argument types work, and how to debug a call that does nothing.
tags: [wasm, unity-events]
source: "WasmScripting.ExternallyVisibleAttribute (Assembly-CSharp.dll)"
---

In a world or prop you can wire a UI `Button`, `Toggle`, `Slider`, `Dropdown` or input field, a CVR Interactable, or any other component with a UnityEvent to a method of your script in the inspector, the same way you would with a normal Unity script. The method must be `public`, carry the `[ExternallyVisible]` attribute and take no argument or one `int`, `float`, `string`, `bool` or `UnityEngine.Object` argument. Animation events cannot call it directly (see [Where the call can come from](#where-the-call-can-come-from)).

## Setting it up

1. Write a `public` method with no parameter or one parameter of a supported type, and put `[ExternallyVisible]` on it.
2. Select the component with the event, for example the `Button`, and press + under its event (On Click).
3. Drag the GameObject that has your script into the object field, then pick your script and the method from the function list. For a method with a parameter, pick the entry under Dynamic to receive the component's value (the slider value, the toggle state, the text), or the entry under Static to type a fixed value.
4. Build. The CCK reroutes each call into your script during the build and logs one `[RewireUnityEvents]` line per call in the Unity Console.

```csharp
using UnityEngine;
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible] public void OnButtonClicked()               { Debug.Log("[Panel] clicked"); }
    [ExternallyVisible] public void OnToggled(bool on)              { Debug.Log("[Panel] toggle " + on); }
    [ExternallyVisible] public void OnSliderChanged(float value)    { Debug.Log("[Panel] slider " + value); }
    [ExternallyVisible] public void OnCountSet(int count)           { Debug.Log("[Panel] count " + count); }
    [ExternallyVisible] public void OnNameEntered(string text)      { Debug.Log("[Panel] name " + text); }
    [ExternallyVisible] public void OnObjectPicked(GameObject item) { Debug.Log("[Panel] picked " + item.name); }
}
```

## `[ExternallyVisible]` is required

The game calls your method by name, and only methods marked `[ExternallyVisible]` can be found that way. Without the attribute nothing complains: the inspector shows the method, the build succeeds, and at run time the call silently does nothing. The attribute works on private methods too, but Unity's function list only offers public ones, so make the method `public`.

Give each method you call this way its own name. The module knows only one method per name, the first one declared in the class, so other overloads are never called, and wiring an overloaded name with a dynamic value can make the build fail.

Methods the game calls for you do not need the attribute: Unity and game events such as `Update` or `OnPlayerJoined`, methods you subscribe to `Networking.OnReceiveMessage`, and calls between your own scripts.

## Argument types

| Parameter type | Static value from the inspector | Dynamic value from the event |
| --- | --- | --- |
| None | Yes | Not applicable |
| `int` | Yes | Yes, for example from `Dropdown.onValueChanged` |
| `float` | Yes | Yes, for example from `Slider.onValueChanged` |
| `string` | Yes, but not an empty string | Yes, but not an empty string |
| `bool` | Yes | Yes, for example from `Toggle.onValueChanged` |
| `UnityEngine.Object` or any subclass, such as `GameObject`, `Transform` or `Material` | Yes, but not None | Yes, but not None |
| Anything else, such as `Vector2` from `ScrollRect.onValueChanged` | Not offered by Unity | No |

Three cases fail at run time, each with an error in the game log and without calling your method. An empty string, typed as a static value or sent by an input field that was cleared, ends in an `ArgumentNullException`. An object argument that is None ends in a `NullReferenceException`. A dynamic value of an unsupported type is dropped during the build, so the game tries to call your method without its argument, and the call fails with an `IndexOutOfRangeException` before your method runs. Use a method without a parameter for such events and read the value from the component yourself.

Besides your methods, a UnityEvent can switch the script on and off through its `enabled` checkbox. The inherited calls that have no meaning in the game, `SendMessage`, `SendMessageUpwards`, `BroadcastMessage`, `CancelInvoke`, `StopCoroutine` and `StopAllCoroutines`, are switched off by the build.

## Where the call can come from

| Source | How to wire it |
| --- | --- |
| UI components (`Button`, `Toggle`, `Slider`, `Scrollbar`, `Dropdown`, input fields), in worlds and props | Their event in the inspector, as above. Avatars cannot use them: the game deletes every UI object on an avatar when it loads. |
| CVR Interactable, in worlds and props | Add an action with the Method Call operation and wire the method in its event. |
| Animation events, in worlds and props | Not directly. When content loads, the game removes every animation event whose function is not on its short list of CVR component functions, so an animation event that names your method never arrives. The one route is the CVR Interactable custom trigger: name the animation event's function `CustomTrigger`, put a CVR Interactable on the same GameObject as the `Animator`, and give it an On Custom Trigger action with a Method Call that calls your method. |
| Other components in your content | Any UnityEvent on a component that the game keeps for your content type. [Allowed Components](/cck/allowed-components) lists which components each content type keeps and which event calls survive. |

## Which client runs the method

A UnityEvent runs on the client where it fires, and nothing is sent to other clients. A UI click runs your method only for the player who clicked, so if everyone should see the result, send a network message and react to it on every client:

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// A Button calls Ring() only on the client of the player who clicked it.
// The message makes every client run the same reaction.
public partial class ClickBroadcaster : WasmBehaviour
{
    public AudioSource bell;

    void Start()  { Networking.OnReceiveMessage += OnMessage; }
    void OnDestroy() { Networking.OnReceiveMessage -= OnMessage; }

    [ExternallyVisible]
    public void Ring()
    {
        BufferWriter writer = new BufferWriter();
        writer.Write((byte)1);
        Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
    }

    private void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length > 0 && message[0] == 1)
            bell.Play();
    }
}
```

`loopback: true` delivers the message to the sender's own copy as well, so the clicking player hears the bell through the same code path. [Networking](networking.md) covers message size and rate limits.

The opposite direction, a `UnityEvent` field on your script that you fire from code, is described under [UnityEvent fields](serialization.md#unityevent-fields). Its listeners never run in the current CCK.

## When the call does nothing

Look at the Unity Console after building and at the game log after clicking. The build logs one line per rerouted call, such as `[RewireUnityEvents] Panel.OnButtonClicked() -> TriggerScriptEvent` or `[RewireUnityEvents] Panel.OnSliderChanged (event-defined, Float) -> setter+trigger`.

| What you see | Cause and fix |
| --- | --- |
| No `[RewireUnityEvents]` line for the call | The event does not target a script of this content, or the target is missing. Check the object field of the event. |
| The line is there, nothing in the game log | The method lacks `[ExternallyVisible]`, or it was renamed after wiring (Unity then shows the target as missing). Add the attribute or pick the method again. |
| `-> no-op (disabled)` | The event calls one of the switched-off inherited methods such as `SendMessage`. |
| `(event-defined, fallback) -> TriggerScriptEvent` for a method with a parameter | The event's value type is not supported. Expect an `IndexOutOfRangeException` in the game log. |
| `Unhandled argument mode` warning | The call uses an argument mode the CCK does not reroute. Wire it again with a supported type. |
| `ArgumentNullException` or `NullReferenceException` in the game log | An empty string or a None object was passed. |
| `... threw ..., dispatching to the wasm module to handle.` | Your method ran but a call inside it was refused (see [What a Script Can Touch](permissions.md)). |
| Works for you, nobody else sees it | Expected for UI events. Send a network message as shown above. |

Add a `Debug.Log` with a tag as the first line of the method, so the game log tells you whether the method ran at all.

## Related

[Events](events.md) lists the events the game calls by name, [Authoring](authoring.md) the rules for script classes, and [Compiler Errors and Debugging](errors-and-debugging.md) where the game log is.
