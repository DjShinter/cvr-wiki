---
title: "ホームインスタンスでの GameObject の無効化"
description: "プレイヤーのホームインスタンスでのみ、指定した GameObject を無効にするスクリプトです。"
tags: [lua, example]
sourceHash: "8bfea190b284"
---

ローカルプレイヤーのホームインスタンスで GameObject を無効にするスクリプトです。対象のオブジェクトを、コンポーネントの Bound Objects に `TargetGameObject` として登録します。スクリプトは起動時に `InstancesAPI.IsHomeInstance` を確認し、真なら登録したオブジェクトを無効にします。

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
