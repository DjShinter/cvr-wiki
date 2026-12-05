---
title: "05：ファイルストレージを使ったメモ帳"
description: FileStorage でテキストをディスクに保存し、ワールド権限をリクエストして UI イベントで入力を受け取るワールド用のメモ帳です。
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "789074d8c654"
---

セッションをまたいでテキストをディスクに保存できる、ワールド専用のメモ帳です。永続呼び出しの参照先の付け替えにより、`TMP_InputField` の `onValueChanged(string)` から `OnTextChanged(string)` に入力が渡されます。Save、Load、Clear の各ボタンで `FileStorage` のファイルにテキストを保存したり、読み込んだり、消去したりできます。読み込んだテキストは入力欄に書き戻します。初回実行時に、64 KB の容量上限で `FileStorageApiAllowed` をリクエストします。ユーザーが拒否した場合もメモ帳は動作し、ステータスメッセージで結果を知らせます。

## シーンの設定（ワールドコンテキスト）

1. ワールド空間の `Canvas` を追加してください。
2. 子にテキスト入力用の `TMP_InputField` を追加してください。必要に応じて複数行入力に設定してください。
3. 読み込んだテキストを別に表示する場合は、子に `TextMeshProUGUI` を追加してください。
4. 子にステータスメッセージ用の `TextMeshProUGUI` を追加してください。
5. 子に３つの `Button` を追加し、それぞれ `SaveBtn`、`LoadBtn`、`ClearBtn` と名付けてください。
6. `Notepad` スクリプトを付けたゲームオブジェクトを用意してください。`Input Field` には `TMP_InputField`、`Display Label` には読み込んだテキストを表示する TMP（なければ空欄）、`Status Label` にはステータス表示用の TMP を設定してください。`File Name` の既定値は `"notepad.txt"` です。
7. `TMP_InputField` の `On Value Changed (String)` リストに、`Notepad` を対象とする呼び出しを追加してください。動的引数を受け取る `OnTextChanged` を選ぶと、キー入力のたびに現在のテキストが渡されます。
8. 各ボタンの `Button.OnClick ()` で、対応する `OnSaveClicked`、`OnLoadClicked`、`OnClearClicked` を呼び出すように設定してください。
9. ワールドのルートに `CCKWasmProjectDescriptor` を追加してください。

## コード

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

ソースファイルは `examples/05_Notepad.cs` です。

`TMP_InputField` は TMPro の公開 API に含まれ、`text` と `SetTextWithoutNotify` もバインドされています。読み込み時や入力の消去時は `SetTextWithoutNotify` で入力欄を書き換え、`onValueChanged` が発火して `OnTextChanged` が再び呼ばれるのを防ぎます。どちらの方法で書き込む場合も、入力欄が自分のコンテンツ内（スコープ `Self`）にある必要があります。

## 権限を取得する流れ

1. 初回実行時に、`Start` が `WorldPermissions.Request(...)` を呼び出します。権限のページが開き、ユーザーは承認、容量上限の調整、拒否のいずれかを選べます。現在のゲームビルドでは、`FileStorageReadRawFiles` がないと新規ファイルの初回保存で例外が発生するため、リクエストにこの権限を含めています（[ファイルストレージ](../file-storage.md#differences-in-the-current-game-build)を参照）。保存処理の `try` と `catch` がその例外を捕捉し、ステータス欄に表示します。
2. ホストがゲームイベント `OnWorldPermissionsChanged` を発火させます。メソッドは名前で検出されるため、属性は不要です。スクリプトは `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` を読み直し、ステータス欄を更新します。
3. 次回以降のセッションでは、スクリプトが実行される前に、保存済みの権限が `WasmPermissions.json` から読み込まれます。許可済みなら、この時点で `FileStorageApiAllowed` は真です。`permissionsRequested` は、同じセッション内で権限の確認ダイアログが再表示されるのを防ぐためだけに使います。

ユーザーは CVR の UI からいつでも権限を変更できます。変更すると、スクリプトは再び `OnWorldPermissionsChanged` を受け取ります。ユーザーに表示される確認ダイアログについては[ワールド権限](../world-permissions.md)を参照してください。

## ディスク上のファイル構成

```text
%LOCALAPPDATA%/ChilloutVR/WorldData/{worldId}/
├── WasmPermissions.json
└── LocalStorage/
    ├── index.wasmdata
    └── {hash-of-"notepad.txt"}.wasmdata
```

各データファイルは `[1 byte filename length][N bytes UTF-8 filename][128 bytes random XOR key]` で始まり、その後に XOR で暗号化した内容が続きます。書き込みは先に `.part.wasmdata` ファイルに対して行い、完了したらそのファイルで古いファイルを置き換えます。API とファイル形式の詳細は[ファイルストレージ](../file-storage.md)を参照してください。

## 権限モデル

`FileStorage.*`、`WorldPermissions.Request`、`WorldSettings.*` は、ワールド用のリンカーだけにバインドされています。プロップやアバターのモジュールでは、ホストがこれらのインポートを空のスタブで埋めるため、呼び出しても何も起こらず、既定値が返ります。ワールドでは、`FileStorage` を呼び出すたびに `FileStorageApiAllowed` と容量上限も確認されます。テキストの処理や `Encoding.UTF8.GetBytes` と `GetString` の呼び出しは、バインディングを介さずゲスト側の C# だけで完結します。

## 権限が拒否された場合

各ハンドラーは、ファイル API を使う前に `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` を確認し直し、呼び出しを `try` と `catch` で囲みます。ユーザーが権限を拒否したり、あとで取り消したりしても UI は動作を続けます。保存、読み込み、消去の操作で問題が起きると、ステータス欄に理由が表示されます。

## 機能を追加する

| 追加機能 | 実装方法 |
| --- | --- |
| 複数のメモ | `public` かつ `[ExternallyVisible]` な `void SetFileName(string)` を追加し、`TMP_Dropdown` から呼び出します。 |
| 自動保存 | `OnTextChanged` で変更フラグを立て、１秒間入力がなければ `Update` から保存します。 |
| 使用容量の表示 | 数秒ごとに `FileStorage.GetTotalSize()` と `FileStorage.GetTotalCapacity()` を読み、`"Used: 12.3 KB of 64.0 KB"` のように表示します。 |
| バイナリ形式 | `WasmScripting.BufferWriter` で保存データを組み立て、`writer.Span` を `FileStorage.WriteFile` に渡します。読み戻すときは `new BufferReader(file.Bytes)` を使います。[放置ゲーム](world/idle.md)に実装例があります。 |

入力欄の文字列が `OnTextChanged` に渡る仕組みは、[Unity イベントの参照先の付け替え](../unity-events-rewiring.md)を参照してください。
