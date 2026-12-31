---
title: API リファレンス
description: ChilloutVR の WASM スクリプトから呼び出せる API、型リファレンスでワールド、プロップ、アバターごとの利用可否を確認する方法、変更できるオブジェクトの範囲、実行中のコンテンツで利用できないメンバーを呼び出した場合の動作を説明します。
tags: [wasm, api, reference]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "fe451dd01c74"
---

`WasmBehaviour` のスクリプトでは、通常の C# に加えて、ChilloutVR の API、`WasmScripting` の補助機能、Unity API の多くの機能を利用できます。このページでは、それぞれに含まれる機能、型リファレンスでの利用可否の確認方法、変更可能なオブジェクトの範囲、実行中のコンテンツに対応していないメンバーを呼び出したときの動作を説明します。

このセクションでは CCK 4.0.3-Preview.2-WASM（CCK WASM モジュール 0.0.86）と、ゲームの public-scripting 2026-12-31 版（ビルド 27800895）を扱います。

## 呼び出し可能な API [#what-you-can-call]

| 分類 | 名前空間 | 内容 | 参照先 |
| --- | --- | --- | --- |
| ChilloutVR API | `CVR` | `Player`, `LocalPlayer`, `LocalPlayer.CharacterController`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`, `World`, `WorldSettings`, `CVRInput` と、`Networking` および `SendType`（ビルド時は `CVR`、Unity では `WasmScripting` にあるため、両方の名前空間をインポートします） | [CVR API](cvr-bindings.md) |
| スクリプトの補助機能 | `WasmScripting` | `WasmBehaviour`, `FileStorage`, `WorldPermissions`, `WasmUtils`, `BufferWriter`, `BufferReader` と、シリアライズやイベントに関する属性 | [CVR API](cvr-bindings.md)、[BufferReader と BufferWriter](buffer-reader-writer.md)、[WASM スクリプトの C# 属性](available-attributes.md) |
| Unity API | `UnityEngine`, `UnityEngine.UI`, `TMPro`, `UnityEngine.AI`, `Unity.AI.Navigation`, `UnityEngine.Animations`, `UnityEngine.Rendering`, `UnityEngine.Playables`, `UnityEngine.EventSystems` | 約 320 種類の型。Transform、物理演算、描画、オーディオ、アニメーション、UI、テキスト、ナビゲーション | [UnityEngine の公開 API](unity-surface.md)、[型リファレンス](/wasm/api/types/)、[バインディング一覧](bindings-surface.mdx) |
| 通常の C# | `System` とその他の .NET の名前空間 | 数値演算、文字列、コレクション、LINQ、`Vector3`, `Quaternion`, `Color` などの Unity の値型 | ゲームを呼び出さずにスクリプト内で実行されるため、どのコンテンツ種別でも利用できます |

`Application` や `PlayerPrefs`、コルーチンなど、これら以外の機能は利用できません。よく遭遇する制限や代替手段は[公開されていない API](not-exposed.md)にまとめています。

## Unity とビルドの両方でコンパイルできるコード [#write-code-that-compiles-in-unity-and-in-the-build]

スクリプトは 2 回コンパイルされます。Unity では、CCK が用意した API を参照してコンパイルされるため、スクリプトの編集や Inspector でのフィールドの設定ができます。ビルド時には、CCK がゲームで実行される API（CCK WASM モジュール 0.0.86）を参照して再度コンパイルします。ゲームで使えるかどうかは 2 回目のコンパイルで決まり、両方の API は完全には一致していません。

| Unity での定義 | ビルド時の定義 | 対処方法 |
| --- | --- | --- |
| `StartCoroutine`, `Invoke`, `Application`, `PlayerPrefs`, `Resources`, `[TextArea]`, `[ContextMenu]` など、バインドされていない Unity のメンバー | 定義がなく、通常は CS0103、CS0117、CS0246、CS1061 のいずれかでビルドに失敗します | 使用を避けます。Unity エディター専用の属性は `#if !CVR_SCRIPTING_ENVIRONMENT` 内に記述します |
| `Networking` と `SendType` は `WasmScripting` にあります | `CVR` にあります | `using CVR;` と `using WasmScripting;` を記述し、名前空間を省いた名前を使います |
| `WasmAccessDeniedException` が存在します | その名前で定義されていません | `Exception` をキャッチします。[捕捉できるエラー](#errors-you-can-catch)を参照します |
| `CVRFile.Bytes` は `byte[]` です | `Span<byte>` です | スパンとして扱います |
| `CVR.CVRCamera` が存在します | 定義がありません | 使用を避けます。[CVR のカメラ](cvr-camera.md)を参照します |
| `CVR.CVRClone`, `CVR.CVRUtils`, `CVR.WasmVM` が存在しません | 定義されています | これらを使うコードは `#if CVR_SCRIPTING_ENVIRONMENT` 内に記述します。実際に動作するのは `CVRUtils.CrashVM()` だけです。[制限](../limits.md#what-a-call-that-runs-over-does)を参照します |
| `CVRLayers` は `ABI_RC.Core` にあります | `CVR.CVRLayers` です | [レイヤー](/cck/layers#the-layer-table)のレイヤー番号を使います |

どちらの環境でも名前が衝突する型があります。`using CVR;` と `using UnityEngine;` を併記すると、`Avatar` が `CVR.Avatar` と `UnityEngine.Avatar` のどちらを指すか判断できないため、`CVR.Avatar` と明記しないとコンパイル時に CS0104 が発生します。

ビルド時には、コンテンツ種別に応じて `CVR_SCRIPTING_CONTEXT_WORLD`、`CVR_SCRIPTING_CONTEXT_PROP`、`CVR_SCRIPTING_CONTEXT_AVATAR` のいずれかが定義されます。そのため、`#if CVR_SCRIPTING_CONTEXT_WORLD` を使うことでワールド専用のコードをプロップのビルドから除外できます。Unity ではいずれも定義されません。実行時に同じ判定をするには `WasmUtils.GetObjectContext()` を使います。

`CVR_SCRIPTING_ENVIRONMENT` はすべてのビルドで定義され、Unity では定義されません。`#if CVR_SCRIPTING_ENVIRONMENT` で囲むとビルド時にしか存在しない名前を Unity から隠すことができ、`#if !CVR_SCRIPTING_ENVIRONMENT` で囲むと Unity 専用のコードをビルドから除外できます（[コンパイル時の定義](../authoring.md#compile-defines)を参照）。

## 型リファレンスの見方 [#reading-a-type-page]

バインドされている型には、それぞれ[型リファレンス](/wasm/api/types/)のページがあります。各メンバーにはワールド、プロップ、アバターのスクリプトでの利用可否を示すバッジが 1 つずつ、計 3 つ表示されます。

| バッジ | 意味 |
| --- | --- |
| Works | 呼び出しが機能します。Access 列で対象にできるオブジェクトを確認できます |
| Limited | 一部のオーバーロードだけが使えるか、読み取りまたは書き込みのどちらかだけができます |
| Does nothing | ワールド専用のメンバーです。プロップやアバターではコンパイルできますが、何も処理せず既定値を返します |
| Throws | 呼び出し時に例外が発生します。アバターでは、アクセスチェックのあるすべてのメンバーが該当します |

| Access | 意味 |
| --- | --- |
| none | アクセスチェックがないため、アバタースクリプトでも利用できます |
| any target | 任意のオブジェクトを対象にできます。ワールドとプロップでは例外が発生せず、アバターでは必ず例外が発生します |
| own or other content | スクリプトが属するコンテンツと、シーン内のほかのコンテンツを対象にできます。プレハブアセットの場合は例外が発生します |
| own content only | スクリプトが属するコンテンツのオブジェクト以外では例外が発生します |
| spawner's copy only | プロップでは、スポーンしたプレイヤーのクライアント上で動く複製だけが呼び出せます。ワールドスクリプトは常に条件を満たします |

同じプロパティでも読み取りと書き込みで条件が異なることがよくあります。たとえば `Transform.position` はほかのコンテンツからも読み取れますが、書き込みにはスクリプトが属するコンテンツのオブジェクトが必要です。[バインディング一覧](bindings-surface.mdx)では、全メンバーの同じ情報に加えて、各コンポーネントがアバター、プロップ、ワールドのどれに残されるかもまとめて検索できます。

## スクリプトが属するコンテンツ [#your-own-content]

オブジェクトを扱う呼び出しの多くは、まず対象がどのコンテンツに属するかを確認します。

| スクリプトの配置先 | スクリプトが属するコンテンツの範囲 |
| --- | --- |
| ワールド | ワールド自身のシーン内にあるすべてのオブジェクト（スクリプトがそのシーン内に作成したオブジェクトも含む） |
| プロップ | プロップのルートオブジェクトと配下のすべてのオブジェクト |
| アバター | 現行のゲームビルドでは該当する利用可能なオブジェクトがありません。後述します |

プレイヤーやそのアバター、ほかのプロップ、ポータル、ゲーム自体のオブジェクトなど、それ以外はほかのコンテンツとして扱われます。通常は読み取れますが、変更すると例外が発生します。どのシーンにも属していないプレハブアセットは、読み取りを含めてすべての呼び出しが拒否されます。`Instantiate` も対象なので、ワールドでオブジェクトの複製をスポーンするには、シーン内に非アクティブのテンプレートオブジェクトを配置し、それをインスタンス化します。`Physics.Raycast` や `Time.time` などの静的メンバーには対象オブジェクトがないため、スクリプトの実行先だけで利用可否が決まります。

プロップスクリプトは、そのプロップを読み込んでおり、コンテンツフィルターの Scripts で実行が許可されているすべてのクライアントで動作します（既定ではスポーンしたプレイヤーとそのフレンドのクライアント）。スポーンしたプレイヤーのクライアント上の複製がオーナーとなり、ほかの複製はオーナーになりません。`Prop.Destroy()` など一部のメンバーはオーナー側の複製だけが呼び出せます。`WasmUtils.GetOwnerContext()` で実行中の複製のオーナーコンテキストを確認できます。ワールドスクリプトも各クライアントで動作し、オーナーに関するすべての条件を満たします。

アバタースクリプトは読み込まれて実行されますが、現行のゲームビルドではオーナーが割り当てられないため、アクセスチェックのある呼び出しはすべて例外になります。該当するのは `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.ToString`, `Object.GetHashCode` を除くすべての Unity のメンバーと、状態を変更するすべての CVR の呼び出しです。通常の C#、CVR のほとんどのゲッター（`Player.GetUserId()` と `GetUsername()` を除く）、`Networking`、`CVRInput`、`== null` による判定は引き続き使えます。利用可否は型リファレンスの各メンバーにも表示されます。

オブジェクトを変更する前に確認するには、`WasmUtils.GetScopeContext(obj)` を呼び出します。スクリプトが属するコンテンツなら `Self`、それ以外なら `ExternalContent`、プレハブアセットなら `None` が返ります。次のワールドまたはプロップ用スクリプトは、設定したオブジェクトが同じワールドまたはプロップに属している場合にだけ回転させます。

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class SafeRotator : WasmBehaviour
{
    public Transform target;   // any object, set in the inspector

    void Update()
    {
        if (target == null) return;   // never set, or destroyed since

        // Only change objects that belong to this world or prop.
        if (WasmUtils.GetScopeContext(target) != CVRScriptScopeContext.Self) return;

        try
        {
            target.Rotate(0f, 45f * Time.deltaTime, 0f);
        }
        catch (Exception e)
        {
            Exception cause = e.GetBaseException();   // debug builds wrap the error, see below
            Debug.LogWarning("SafeRotator stopped: " + cause.Message);
            target = null;
        }
    }
}
```

Unity の Play Mode ではこれらの条件を検証できません。エディター内では CCK がすべてのオブジェクトをスクリプトが属するコンテンツとして扱い、すべてのスクリプトをオーナーとして扱うため、ゲーム内では例外になる呼び出しでも正常に動作します。ワールドスクリプトは Build & Test でゲーム内の動作を確認します。現行のゲームビルドでは Build & Test でプロップをスポーンできないため、アップロードしてスポーンし、スポーンしていない別のクライアントからも確認します。そのクライアントでプロップスクリプトが動作するのは、プレイヤーがスポーンしたプレイヤーのフレンドであるか、プロップの Scripts フィルターを Show に設定している場合に限ります。

## 実行先で呼び出しが機能しない場合 [#when-a-call-does-not-work-where-you-are]

動作は 4 通りあり、ビルド時に判明するのは最初の 1 つだけです。

| 動作 | 条件 | 確認できる結果 |
| --- | --- | --- |
| ビルドに失敗する | ビルドの API にメンバーが存在しない | Unity でのコンパイルが成功していても、CCK のビルド出力に C# エラーが表示されます。通常は CS0103、CS0117、CS0246、CS1061 のいずれかです |
| 呼び出しても何も起きない | プロップまたはアバターのスクリプトがワールド専用のメンバーを呼び出した | エラーは発生しません。数値は 0、`bool` は false、構造体はゼロで初期化された値になります。Unity のメンバーが返す文字列や配列は `null`、`FileStorage` など CVR のメンバーでは空の文字列や配列になります。オブジェクトを返すはずの呼び出しでは `null`、または `null` ではないものの実体のないオブジェクトが返ります。それを使うと `Handle resolves to ..., expected ...` という例外が発生するか、スクリプトが属するコンテンツ内の別のオブジェクトを操作してしまいます |
| 呼び出し時に例外が発生する | アクセスチェックに失敗した、制限に達した、またはメンバーが未実装 | ゲームのメッセージを伴う例外が発生します。後述します |
| スクリプトの実行が中断される | 1 回の呼び出しが許容される実行時間を超えた | [制限](../limits.md)を参照します |

プロップでも使う可能性がある共通コードでは、ワールド専用のメンバーを呼び出す前に `WasmUtils.GetObjectContext()` で確認します。呼び出しても何も起きなかったことを後から知らせる仕組みがないためです。

### 捕捉できるエラー [#errors-you-can-catch]

よく遭遇するメッセージは次のとおりです。

| メッセージ | 原因 |
| --- | --- |
| `... requires Self scope, the target object is ExternalContent.` | スクリプトが属するコンテンツ以外のオブジェクトを変更した |
| `... requires Self or ExternalContent scope, the target object is None.` | 対象がプレハブアセットである |
| `... requires Any owner context, this script runs as None.` | アバタースクリプトがアクセスチェックのあるメンバーを呼び出した |
| `... requires Self owner context, this script runs as Other.` | スポーンしたプレイヤーのクライアント以外で動くプロップの複製が、オーナー限定のメンバーを呼び出した |
| `The method or operation is not implemented.` | メンバーは存在するものの、まだ実装されていない（`World`, `Player.SetOriginPosition`） |
| `Texture dimensions are out of range ...`, `Physics.gravity magnitude is capped at 1000.` など | 安全上の制限。[制限と安全上のルール](unity-surface.md#limits-and-safety-rules)を参照 |
| `File Storage API is currently not permitted. ...` | プレイヤーがファイルストレージの利用を許可していない |

アクセスエラーのメッセージの先頭には、ゲーム独自の表記でメンバー名が入ります。たとえば `Transform_set_position_1` は `Transform.position` のセッターを表します。

`catch` が受け取る例外はビルド方法によって異なります。通常のビルド（Build & Test、アップロード）では、ゲームが報告するすべてのエラーが、上記のメッセージを含む `WasmScripting.WasmRemoteException` として渡されます。この型はビルド時にしか存在しないため、型を指定した `catch` は Unity でコンパイルできません。デバッグビルド（Unity の Play Mode、または `CCKWasmProjectDescriptor` でデバッグを有効にした場合）では、`try` 内で発生した例外を CCK がすべて別の例外で包んでから `catch` に渡します。スクリプト自身のコードで発生したエラーも同様です。このとき `e.Message` は本来のメッセージではありません（ラッパー固有のメッセージはなく、リフレクションが無効なら `Exception_WasThrown, ...` のような内容になります）。元の例外は `e.InnerException` にあります。そのため、特定の例外型ではなく `Exception` をキャッチし、先ほどの例のように `e.GetBaseException().Message` を読み取ります。`catch` で型を指定する `catch (IndexOutOfRangeException)` などの書き方は通常のビルドでは一致しますが、デバッグビルドでは一致しません。

ゲームは例外を捕捉したかどうかにかかわらず、`Transform_set_position_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.` のような行と例外の詳細をゲームログに記録します。捕捉しなかった例外もログに記録されます（`OnWorldPermissionsChanged` で発生した場合は `TrapException` として記録されます。[ワールド権限](../world-permissions.md#when-your-script-learns-the-answer)を参照）。`Update` のように、すべてのスクリプトにまとめて配信されるイベントでは、残りのスクリプトへのイベント配信も中断されます。同じワールドやプロップでまだ `Update` の順番が来ていないビヘイビアーは、そのフレームでは実行されません。

### 保持しているオブジェクト [#objects-you-hold]

API から取得するオブジェクトはゲーム内のオブジェクトへの参照で、このクライアント上でスクリプト専用のテーブルに保持されます。オブジェクトがまだ存在するかは、ゲームに確認する `== null` を使って判定します。`is null`、`?.`、`??` は C# の変数だけを確認します。破棄されたオブジェクトは `null` と等しいと判定され、呼び出すと例外が発生します。

参照は、このクライアント上のそのスクリプトの外では意味を持たないため、ファイルストレージに保存したり、ネットワークメッセージで送信したりしてはいけません。代わりに `Player.GetNetworkId()` やスクリプトが管理するオブジェクトの配列内のインデックスなど、変わらない値を送ります。`Player.GetAllPlayers()` や `GetComponents<T>()` などで取得した配列は、呼び出し時に作成された複製です。最新のデータが必要なら再度呼び出し、毎フレーム取得することは避けて、取得済みの値をフィールドに保持します（[パフォーマンス](../performance.md)を参照）。

スクリプトのコードはすべて、呼び出し元のイベント内でゲームのメインスレッド上で実行されます。リフレクションは `CCKWasmProjectDescriptor` で有効にしない限り無効です。有効にするとモジュールのサイズが大幅に増えます。

## 用途別の参照先 [#where-to-find-each-area]

| 用途 | ページ |
| --- | --- |
| プレイヤー、プロップ、アバター、ポータルを探す | [CVR API](cvr-bindings.md) |
| ローカルプレイヤーを移動させる、移動速度やジャンプ、重力を変更する | [LocalPlayer.CharacterController](character-controller.md) |
| プレイヤーの操作入力を読み取る、上書きする | [CVR の入力](cvr-input.md) |
| プロップやほかのプレイヤーを非表示にする | [ワールド設定](world-settings.md) |
| プレイヤーのカメラやコンテンツ内のカメラを使う | [CVR のカメラ](cvr-camera.md) |
| ほかのプレイヤーにデータを送る | [ネットワーク通信](../networking.md)と [BufferReader と BufferWriter](buffer-reader-writer.md) |
| 次にワールドを訪れたときまでデータを保存する | [ファイルストレージ](../file-storage.md)と[ワールド権限](../world-permissions.md) |
| Inspector でフィールドを設定する、ボタンからメソッドを呼び出す | [WASM スクリプトの C# 属性](available-attributes.md)と[シリアライズ](../serialization.md) |
| プレイヤーの参加、トリガー、入力に反応する | [イベント](../events.md) |
| Unity の型を使う、制限を確認する | [UnityEngine の公開 API](unity-surface.md) |
| API が利用できない理由を確認する | [公開されていない API](not-exposed.md) |
| 個別のメンバーを確認する | [型リファレンス](/wasm/api/types/)または[バインディング一覧](bindings-surface.mdx) |
