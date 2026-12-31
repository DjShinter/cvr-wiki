---
title: "Disable GO at Home"
description: "Hide a GameObject in your content while the local player is in an offline home instance, using InstancesAPI.IsHomeInstance and a Bound Object."
tags: [lua, example]
---

This script hides one GameObject while you are in an offline home instance, for example a "visit my world" sign that makes no sense at home. It shows how to reach another object through a Bound Object, how to check that the binding worked, and how to read the instance state from `InstancesAPI`.

It works on an avatar, a prop or a world, as long as the object you hide is inside the same content, because `SetActive` only works on objects in the script's own content.

## Setup

1. Add a `CVR Lua ClientBehaviour` to any GameObject in your content.
2. Under Bound Objects, press Add Bound Object, type `TargetGameObject` as the name and drag the object to hide into the value field.
3. Create a CVR Lua Script with the code below and drag it into Script Asset.

## Code

```lua
-- Start is called before the first frame update
function Start()
    -- Get the bound GameObject
    local targetGameObject = BoundObjects.TargetGameObject
    if not targetGameObject then
        print("Error! Target GameObject not bound.")
        return
    end

    -- Check if the current instance is the home instance
    local isHomeInstance = InstancesAPI.IsHomeInstance

    if isHomeInstance then
        targetGameObject.SetActive(false)
        print("The current instance is the home instance. Disabling the target GameObject.")
    else
        print("The current instance is not the home instance. The target GameObject remains active.")
    end
end
```

## How it works

`BoundObjects.TargetGameObject` is `nil` when the entry is empty or points at something outside your content, so the script checks it first and prints a message instead of failing. Without that check, calling `SetActive` on `nil` would raise an error and stop the script.

`InstancesAPI.IsHomeInstance` is `true` only in an offline home instance: the copy of your home world that the game loads without connecting to a server, for example when Home Instance Privacy (Settings, General) is set to Offline or when the game can't create an online instance for you. With any other privacy setting, starting the game or going home creates an online instance of your home world, and there it is `false`, as in every other instance. The script reads it once, in `Start`, so the result reflects where the content was loaded.

The change only happens on the clients that run the script. In a world every player runs it and checks their own home state. On an avatar or prop with the run toggle on, only you run it, so the object is hidden on your screen only.

## Test it

Set a world that contains the object as your home, or bring the avatar or prop there, set Home Instance Privacy to Offline and go home: the object is hidden and the Lua console shows the "Disabling" message. In any online instance, including the one going home creates with another privacy setting, the object stays visible and the console shows the other message. If you see "Target GameObject not bound", check the Bound Objects entry and the script log for the reason.
