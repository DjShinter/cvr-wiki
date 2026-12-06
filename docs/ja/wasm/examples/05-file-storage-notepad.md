---
title: "05：ファイルストレージに保存するメモ帳"
description: UI イベントで入力を受け取り、ワールド権限をリクエストして FileStorage でテキストをディスクに保存する、ワールド用のメモ帳です。
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "789074d8c654"
---

入力したテキストをディスクに保存し、次のセッションでも読み込めるワールド専用のメモ帳です。永続呼び出しの参照先を付け替えることで、`TMP_InputField` の `onValueChanged(string)` から `OnTextChanged(string)` に入力を渡します。Save、Load、Clear ボタンはそれぞれ `FileStorage` を使った保存、読み込み、消去を実行し、読み込んだテキストは入力欄に書き戻します。スクリプトは初回実行時に、容量上限を 64 KB として `FileStorageApiAllowed` をリクエストします。ユーザーが拒否してもメモ帳の UI は動作し、ステータスメッセージで状況を知らせます。

## シーンの設定（ワールドコンテキスト） [#scene-setup-world-context]

1. ワールド空間に描画する `Canvas` を用意します。
2. テキスト入力欄として `TMP_InputField` を子に配置し、必要に応じて複数行入力に設定します。
3. 読み込んだテキストを入力欄とは別に表示する場合は、子に表示用の `TextMeshProUGUI` を配置します。
4. ステータスメッセージを表示する `TextMeshProUGUI` を子に配置します。
5. 子に `Button` を 3 つ配置し、保存用を `SaveBtn`、読み込み用を `LoadBtn`、消去用を `ClearBtn` と名付けます。
6. ゲームオブジェクトを用意して `Notepad` スクリプトを追加します。`Input Field` に `TMP_InputField`、`Display Label` に読み込み結果の表示用 TMP、`Status Label` にステータスメッセージ用 TMP を割り当てます。読み込み結果の表示用ラベルを用意していない場合は、対応する欄を空けておきます。`File Name` の既定値は `"notepad.txt"` です。
7. `TMP_InputField` の `On Value Changed (String)` リストに、`Notepad` を呼び出し先とする項目を追加し、イベントから引数を受け取る `OnTextChanged` を選択します。これでキー入力のたびに、その時点のテキストが渡されます。
8. 3 つのボタンの `Button.OnClick ()` に、保存用の `OnSaveClicked`、読み込み用の `OnLoadClicked`、消去用の `OnClearClicked` をそれぞれ設定します。
9. ワールドのルートに `CCKWasmProjectDescriptor` を設定します。

## コード [#code]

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

サンプルのソースは `examples/05_Notepad.cs` にあります。

TMPro の公開 API には `TMP_InputField` が含まれ、その `text` と `SetTextWithoutNotify` もバインドされています。読み込んだ内容を書き戻すときや入力を消去するときは `SetTextWithoutNotify` を使い、入力欄への書き込みで `onValueChanged` が発火して `OnTextChanged` が再び呼ばれるのを防ぎます。いずれの書き込みでも、入力欄がスクリプトの属するコンテンツ内（スコープ `Self`）にある必要があります。

## 権限リクエストから適用までの流れ [#permission-flow]

1. 初回実行時に `Start` が `WorldPermissions.Request(...)` を呼び出すと、権限設定ページが開き、ユーザーはリクエストの承認、容量上限の調整、リクエストの拒否を選べます。現在のゲームビルドでは、`FileStorageReadRawFiles` が許可されていないと新規ファイルを最初に保存するときに例外が発生するため、リクエストにはこの権限も含めます。この挙動は[ファイルストレージ](../file-storage.md#differences-in-the-current-game-build)で説明しています。例外が発生した場合は、保存処理の `try` と `catch` で捕捉し、ステータス欄に表示します。
2. ホストがゲームイベント `OnWorldPermissionsChanged` を発火させると、スクリプトは `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` を読み直し、ステータス欄を更新します。イベントハンドラーはメソッド名で検出されるため、属性を付ける必要はありません。
3. 次回以降のセッションでは、スクリプトが実行される前に `WasmPermissions.json` から保存済みの権限が読み込まれるため、許可済みであれば最初から `FileStorageApiAllowed` は真になります。`permissionsRequested` の役割は、同じセッション内に権限の確認ダイアログが 2 回表示されるのを防ぐことだけです。

ユーザーは CVR の UI からいつでも権限を変更でき、変更のたびにスクリプトに `OnWorldPermissionsChanged` が届きます。リクエスト時にユーザーに表示される画面は、[ワールド権限](../world-permissions.md)で確認できます。

## ディスク上の保存形式 [#file-layout-on-disk]

```text
%LOCALAPPDATA%/ChilloutVR/WorldData/{worldId}/
├── WasmPermissions.json
└── LocalStorage/
    ├── index.wasmdata
    └── {hash-of-"notepad.txt"}.wasmdata
```

各データファイルの先頭には `[1 byte filename length][N bytes UTF-8 filename][128 bytes random XOR key]` が入り、その後に XOR で暗号化したデータが続きます。保存時はまず `.part.wasmdata` ファイルに書き込み、完了してからそのファイルで既存のファイルを置き換えます。API とファイル形式の詳細は[ファイルストレージ](../file-storage.md)に記載しています。

## 権限モデル [#permission-model]

`FileStorage.*`、`WorldPermissions.Request`、`WorldSettings.*` がバインドされるのはワールド用のリンカーだけです。プロップやアバターのモジュールでは、ホストがこれらのインポートを空のスタブで補うため、呼び出しても処理は行われず、既定値が返ります。ワールドで `FileStorage` を呼び出す場合は、そのたびに `FileStorageApiAllowed` と容量上限が確認されます。一方、テキストの処理や `Encoding.UTF8.GetBytes`、`GetString` の呼び出しは、バインディングを使わず、ゲスト側の C# だけで行います。

## 権限の拒否・取り消し時の動作 [#when-permission-is-denied]

各ハンドラーはファイル API を呼び出す前に `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` を再確認し、呼び出し時の例外は `try` と `catch` で処理します。ユーザーが権限を拒否した場合も、許可したあとに取り消した場合も、UI は引き続き動作し、保存、読み込み、消去が失敗した理由をステータス欄に表示します。

## 拡張例 [#extending-it]

| 追加機能 | 実装方法 |
| --- | --- |
| 複数のメモ | `public` かつ `[ExternallyVisible]` な `void SetFileName(string)` を追加し、`TMP_Dropdown` から呼び出します。 |
| 自動保存 | `OnTextChanged` で変更フラグを立て、１秒間入力がなければ `Update` から保存します。 |
| 使用容量の表示 | 数秒ごとに `FileStorage.GetTotalSize()` と `FileStorage.GetTotalCapacity()` を読み、`"Used: 12.3 KB of 64.0 KB"` のように表示します。 |
| バイナリ形式 | `WasmScripting.BufferWriter` で保存データを組み立て、`writer.Span` を `FileStorage.WriteFile` に渡します。読み戻すときは `new BufferReader(file.Bytes)` を使います。[放置ゲーム](world/idle.md)に実装例があります。 |

入力欄の文字列が `OnTextChanged` に届くまでの処理は、[UnityEvent の参照先の付け替え](../unity-events-rewiring.md)で説明しています。
