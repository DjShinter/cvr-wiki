---
title: "コンポーネントの取得"
description: "完全修飾型名を指定して、ゲームオブジェクト本体やその子、親のコンポーネントを Lua から取得します。"
tags: [lua, recipes]
sourceHash: "62fca6825c37"
---

すべてのゲームオブジェクトと大半のコンポーネントで、`GetComponent`、`GetComponentInChildren`、`GetComponentInParent`、`GetComponents`、`GetComponentsInChildren`、`GetComponentsInParent`、`TryGetComponent` を使えます。いずれも完全修飾型名を文字列で指定します。TextMeshPro のテキストコンポーネントや `Button`、`Toggle`、`Slider`、`Dropdown`、`InputField` などの UI コントロールでは、これらのメソッドを使えません。その場合はコンポーネントが付いたゲームオブジェクトを登録し、そこから検索します。以下のサンプルは、スクリプトを設定したゲームオブジェクトとその子や親を対象に、各メソッドを試すものです。

`GetComponentInChildren`、`GetComponentInParent`、`GetComponentsInChildren`、`GetComponentsInParent` では、非アクティブなゲームオブジェクト上のコンポーネントも検索対象に含めるかどうかを省略可能な第 2 引数で指定します。既定の動作は呼び出し先によって異なります。ゲームオブジェクトの `GetComponentInChildren` と `GetComponentInParent` は、`false` を渡さない限り非アクティブなオブジェクトも検索します。`transform` などのコンポーネントを対象に呼び出す場合や、どちらを対象にする場合でも `GetComponentsInChildren` と `GetComponentsInParent` を使う場合は、`true` を渡さない限り非アクティブなオブジェクトは検索対象外です。この違いが処理に影響する場合は、引数を明示します。

型名の大文字と小文字は区別されません。どの型にも一致しない場合はスクリプトのログに `Type <name> not found in game.` と記録され、検索結果は `nil` または空の配列になります。ログに何も出力されず、検索結果が空になることもあります。ゲーム内に存在しても Lua バインディングのない型を指定すると、`nil` または空の配列が返ります。取得できる型は[バインディング一覧](../api/bindings)で確認できます。また、ゲームオブジェクトの `GetComponent`、`GetComponentInChildren`、`GetComponentInParent` は、コンポーネントが見つからない場合に `nil` ではなく空の参照を返すので、`if component then` の条件を満たしてしまいます。いずれの場合も `IsValid(component)` は `false` になるため、検索結果の確認にはこちらを使います。

検索はスクリプトから参照できるどのオブジェクトに対しても行えます。スクリプトが属するコンテンツの外にあるコンポーネントについては、プロパティの読み取りは可能ですが、設定はできません。内容を変更するメソッドもほとんどがブロックされますが、`AudioSource.Play` や `Rigidbody.AddForce` など、一部は外部コンテンツにも使えます。

コンポーネントの検索は負荷が高くなることがあります。必要以上に繰り返さず、`Start` で検索して結果を保持します。

```lua
UnityEngine = require "UnityEngine"

function Start()

    -- Define the source as the current GameObject
    -- You can also use 'transform' as the source since both GameObjects and Components share the same methods
    local source = gameObject;
    -- local source = transform;

    -- Example 1: GetComponent
    -- Attempts to retrieve the Transform component attached to the current GameObject
    local transformComponent = source.GetComponent("UnityEngine.Transform")
    print("component.GetComponent(\"UnityEngine.Transform\"): ", transformComponent, ", IsNull: ", transformComponent == nil)

    -- Example 2: GetComponentInChildren
    -- Attempts to retrieve the Transform component from the current GameObject or any of its children
    -- (on a GameObject this includes inactive children, on a component such as transform it skips them)
    transformComponent = source.GetComponentInChildren("UnityEngine.Transform")
    print("component.GetComponentInChildren(\"UnityEngine.Transform\"): ", transformComponent, ", IsNull: ", transformComponent == nil)

    -- Example 3: GetComponentInChildren (include inactive children)
    -- Attempts to retrieve the Transform component from the current GameObject or any of its children, including inactive ones
    transformComponent = source.GetComponentInChildren("UnityEngine.Transform", true)
    print("component.GetComponentInChildren(\"UnityEngine.Transform\", true): ", transformComponent, ", IsNull: ", transformComponent == nil)

    -- Example 4: GetComponentInParent
    -- Attempts to retrieve the Transform component from the current GameObject or any of its parents
    -- (on a GameObject this includes inactive parents, on a component it skips them)
    transformComponent = source.GetComponentInParent("UnityEngine.Transform")
    print("component.GetComponentInParent(\"UnityEngine.Transform\"): ", transformComponent, ", IsNull: ", transformComponent == nil)

    -- Example 5: GetComponents
    -- Retrieves all Transform components attached to the current GameObject
    local transformComponents = source.GetComponents("UnityEngine.Transform")
    print("source.GetComponents(\"UnityEngine.Transform\"): ", transformComponents, ", IsNull: ", transformComponents == nil, ", Count: ", #transformComponents)
    for index, idxTransform in ipairs(transformComponents) do
        print(string.format(" - Entry %d: Transform: %s, IsNull: %s", index, tostring(idxTransform), tostring(idxTransform == nil)))
    end

    -- Example 6: GetComponentsInChildren
    -- Retrieves all Transform components from the current GameObject and its children
    transformComponents = source.GetComponentsInChildren("UnityEngine.Transform")
    print("source.GetComponentsInChildren(\"UnityEngine.Transform\"): ", transformComponents, ", IsNull: ", transformComponents == nil, ", Count: ", #transformComponents)
    for index, idxTransform in ipairs(transformComponents) do
        print(string.format(" - Entry %d: Transform: %s, IsNull: %s", index, tostring(idxTransform), tostring(idxTransform == nil)))
    end

    -- Example 7: GetComponentsInParent
    -- Retrieves all Transform components from the current GameObject and its parents
    transformComponents = source.GetComponentsInParent("UnityEngine.Transform")
    print("source.GetComponentsInParent(\"UnityEngine.Transform\"): ", transformComponents, ", IsNull: ", transformComponents == nil, ", Count: ", #transformComponents)
    for index, idxTransform in ipairs(transformComponents) do
        print(string.format(" - Entry %d: Transform: %s, IsNull: %s", index, tostring(idxTransform), tostring(idxTransform == nil)))
    end

    -- Example 8: TryGetComponent
    -- Safely attempts to retrieve the Transform component and checks if it was successful
    local hasTransform
    hasTransform, transformComponent = source.TryGetComponent("UnityEngine.Transform")
    print("source.TryGetComponent(\"UnityEngine.Transform\"): ", transformComponent, ", IsNull: ", transformComponent == nil, ", hasComponent: ", hasTransform)
end
```
