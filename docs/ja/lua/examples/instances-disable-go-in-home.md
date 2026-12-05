---
title: "ホームで GameObject を無効にする"
description: "現在のインスタンスがプレイヤーのホームインスタンスなら、GameObject を無効にします。"
tags: [lua, example]
sourceHash: "8bfea190b284"
---

このスクリプトは、自分のホームインスタンスにいるときに GameObject を無効にします。コンポーネントの Bound Objects で、対象のオブジェクトを `TargetGameObject` としてバインドしてください。スクリプトの開始時に `InstancesAPI.IsHomeInstance` が真なら、そのオブジェクトを無効にします。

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
        targetGameObject:SetActive(false)
        print("The current instance is the home instance. Disabling the target GameObject.")
    else
        print("The current instance is not the home instance. The target GameObject remains active.")
    end
end

```
