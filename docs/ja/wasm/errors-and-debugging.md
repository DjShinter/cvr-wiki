---
title: コンパイルエラーとデバッグ
description: ChilloutVR の WASM スクリプトで発生するエラーとその調べ方を、バリデーターの診断 ID、Unity のビルドエラー、ゲームログに分けて解説します。
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a4d470851bbd"
---

WASM スクリプトで問題が発生するのは 3 つの段階です。cvr.wiki のバリデーターには C# のコンパイラー診断 ID（`CS` と `WASM`）と ChilloutVR 固有の診断 ID（`CVR`）が表示され、CCK でモジュールをビルドする際のエラーは Unity の Console に、実行時の記録はゲームの `Player.log` に残ります。まずバリデーターのエラーをすべて修正し、ビルドに失敗した場合は Unity の Console を確認します。コンパイルが通っても動作しない場合は、ゲームを再起動する前に `Player.log` を確保します。

## エラーの発生段階と確認先 [#where-errors-come-from]

スクリプトはゲームで実行されるまでに 3 段階のチェックを受け、それぞれ異なる場所に問題が報告されます。

| 段階 | 確認先 | ID や目印 | 検出する問題 |
| --- | --- | --- | --- |
| 1. 検証 | [スクリプトバリデーター](validator.mdx)、`POST https://cvr.wiki/api/validate`、または MCP ツールの `validate_script` | `CS####`、`WASM####`（診断元は `roslyn`）、`CVR####`（診断元は `cvr`） | CCK WASM モジュール 0.0.86 とそのソースジェネレーターで実際にコンパイルした際の C# エラーと、ChilloutVR 固有の規則に関する問題です。バインドされていない API、プロップやアバターでのワールド専用 API の呼び出し、除去されるコンポーネント、`partial` や `[ExternallyVisible]` の不足などが該当します。 |
| 2. Unity での CCK ビルド | Unity の Console、その後に表示される「Script Compilation Failed」ダイアログ | `error CS`、`error NETSDK`、`error WASM`、`WasmCompilationException` | ビルド対象の全スクリプトに対する同様のコンパイルエラーに加え、ツールチェーンのダウンロードやインストール時の問題も検出します。 |
| 3. ゲーム内での実行 | ゲームのデータフォルダーにある `Player.log` | `WasmAccessDeniedException`、`TrapException`、`No WasmModuleAsset found` など | ゲームが拒否した呼び出し、計算時間の上限超過、ガードによる制限、モジュールの欠落、ワールド権限、ネットワーク障害、スクリプトからの `Debug.Log` 出力などを確認できます。 |

表の順に確認します。バリデーターの `CS` または `WASM` エラーは、同じコンパイル処理で検出されるため、CCK のビルドも失敗します（参照先のスクリプトを検証に含めていない場合を除きます。後述の `CS0246` を参照）。`CVR` のチェックはビルド時よりも厳しく、ワールド専用 API をプロップ用として検証した場合でもビルド自体は通りますが、その呼び出しでは何も起きません。`System.IO.Path` もビルドは通るものの、`CVR0003` が報告されます。ビルドに成功しても実行時に何も起きないことがあるため、最初の 2 段階で問題が解消したあとはゲームログが唯一の確認先となります。

## ChilloutVR 固有の診断（CVR ID） [#chilloutvr-checks-cvr-ids]

バリデーターは `source: "cvr"` として以下の診断 ID を返します。同じ ID が示す内容は変わりません。自動判定では重大度欄の最初の値が適用されます。コンテンツ種別（`world`、`prop`、`avatar`）を指定すると、コンテンツ種別に関する診断（`CVR0101` から `CVR0104`）の重大度が 2 番目の値に上がります。

| ID | 重大度 | 意味 | 対処 |
| --- | --- | --- | --- |
| `CVR0001` | エラー | `{`、`(`、`[` の対応が取れていないか、文字列、補間文字列、文字リテラル、ブロックコメントが閉じていません。 | メッセージが指す括弧やリテラルを閉じます。後続のエラーも解消することがよくあります。 |
| `CVR0002` | エラー | `using` に、`System.IO`、`System.Net`、`System.Runtime.InteropServices` など、サンドボックスにない名前空間を指定しています。 | `using` と、それに依存するコードを削除します。代替手段は [公開されていない API](api/not-exposed.md)で確認できます。 |
| `CVR0003` | エラー | `UnityEngine.Application` や `System.IO.File` など、サンドボックスにない型を使用しています。 | バインドされている代替 API を使います。たとえばワールドでは `FileStorage` を `File` の代わりに使えます。 |
| `CVR0004` | エラー | `[DllImport]` が使われています。モジュールからネイティブライブラリを読み込むことはできません。 | 属性を削除します。ネイティブコードとの相互運用はできません。 |
| `CVR0005` | 警告 | リフレクション関連の `Activator.CreateInstance`、`Type.GetType`、`.GetMethod(`、`Reflection.Emit`、`dynamic` の使用です。既定のビルドでは `IlcDisableReflection` が設定されます。 | `switch` やデリゲートのテーブルに置き換えます。モジュールのサイズが増えてもよければ、`CCKWasmProjectDescriptor` の `enableReflection` を有効にします。 |
| `CVR0006` | エラー | クラスが `MonoBehaviour` を継承しています。 | 代わりに `WasmScripting.WasmBehaviour` を継承します。 |
| `CVR0007` | 警告 | ファイル内に `WasmBehaviour` を継承するクラスがなく、ビルド時に実行対象が見つかりません。 | 補助コードのファイルであれば問題ありません。それ以外の場合はスクリプトのクラスを `WasmBehaviour` にします。 |
| `CVR0008` | 警告 | `WasmBehaviour` クラスまたは `[WasmSerialized]` を付けた型に `partial` がありません。 | `public partial class` と宣言します。`WasmBehaviour` の場合は `CS0260` も発生し、コンパイルに失敗します。 |
| `CVR0009` | 警告 | `OnGUI` や `OnApplicationQuit` など、WASM では配信されない Unity イベントを使用しています。`WasmBehaviour` には空のスタブしかありません。 | 配信されるイベントに処理を移します。詳細は [イベント](events.md)を参照します。 |
| `CVR0010` | 情報 | スクリプトが実装している Unity イベントの一覧です。 | 修正は不要です。使用する予定のイベントがすべて載っているか確認します。名前に誤記があると一覧に表示されません。 |
| `CVR0011` | 情報 | スクリプトが実装しているゲームイベントの一覧です。 | `CVR0010` と同様です。 |
| `CVR0012` | エラー | CVR API の型に対し、CCK のスタブにないメンバーを呼び出しています。存在するメソッドと最も名前が近い候補が表示されます。 | 一覧にあるメソッドを使います。実在しない補助メソッドを想定してはいけません。 |
| `CVR0013` | 警告 | スクリプトで使用できる Unity の型で、ゲームが公開していないメンバーを使用しています。名前が最も近い候補も表示されます。 | 誤記を修正するか、[バインディング一覧](api/bindings-surface.mdx)からバインド済みのメンバーを選びます。 |
| `CVR0014` | 警告 | ローカル変数の型がバインドされておらず、CCK にもスクリプト内にも宣言されていません。 | 不足している `using` を追加するか、全スクリプトをまとめて型を検証します（後述の `CS0246` を参照）。 |
| `CVR0015` | 警告 | フィールドの型で同じ問題が発生しています。 | `CVR0014` と同様です。 |
| `CVR0016` | 情報 | 非公開フィールドに `[SerializeField]` も `[WasmSerialized]` も付いていないため、エディターで設定した値が渡らず、ゲーム内では初期化子の値で始まります。 | Inspector で値を設定する場合は `[SerializeField]` を追加します。実行時の状態を保持するだけなら対応は不要です。詳細は [シリアライズ](serialization.md)を参照します。 |
| `CVR0017` | 警告 | スクリプトで `UnityEngine.UI.Button` を指定しています。CCK WASM モジュールには `Button` 型がないため、`Button` 型のフィールドや変数があると CCK ビルドも `CS0246` で失敗します。 | Inspector でボタンの On Click を `[ExternallyVisible]` 付きのメソッドに接続します。スクリプトから `interactable` を変更するには、フィールドを `Selectable` 型で宣言し、そこにボタンをドラッグします。 |
| `CVR0018` | 情報 | イベント以外の公開された非静的メソッドで、戻り値の型が `void`、引数が 1 個以下です。UnityEvent から呼び出すには `[ExternallyVisible]` が必要です。 | ボタン、トグル、`CVRInteractable` から呼び出すメソッドすべてに `[ExternallyVisible]` を付けます。 |
| `CVR0019` | 警告 | 非公開のメソッドに `[ExternallyVisible]` が付いています。 | メソッドを `public` にします。 |
| `CVR0020` | 警告 | 2 個以上の引数を取るメソッドに `[ExternallyVisible]` が付いています。永続呼び出しで渡せる引数は 0 個または 1 個です。 | 引数は `int`、`float`、`string`、`bool`、`Object` のいずれか 1 個にします。 |
| `CVR0021` | 警告 | `TriggerScriptEvent("Name")` または `SendCustomEvent("Name")` で指定したメソッドに `[ExternallyVisible]` が付いておらず、名前による呼び出しで見つかりません。 | `[ExternallyVisible]` を追加します。 |
| `CVR0101` | 警告、エラー | プロップやアバターでワールド専用 API を使用しています。読み込みはできますが、呼び出しても何も起きず、既定値が返ります。 | `#if CVR_SCRIPTING_CONTEXT_WORLD` で囲むか、処理をワールドのスクリプトに移します。 |
| `CVR0102` | 警告、エラー | このコンテンツ種別で除去されるコンポーネントの型を使っているため、`GetComponent` で取得できません。 | 対象のコンテンツ種別の許可リストにあるコンポーネントを使います。 |
| `CVR0103` | 情報、エラー | このコンテンツ種別では例外が発生する API を使用しています。現在のゲームビルドでは、アバタースクリプトから呼び出すアクセスチェック付きのメンバーがすべて該当します。 | そのコンテンツ種別での呼び出しを避けます。詳細は [権限](permissions.md)を参照します。 |
| `CVR0104` | 情報、警告 | このコンテンツ種別では API の一部が使用できます。コンポーネントがローカルアバターにだけ残る場合や、プロップやアバターでメンバーの一部のオーバーロードだけが動作する場合が該当します（プロップでは、引数が 8 個の `new Texture2D(...)` コンストラクターだけが動作します）。 | メッセージが示すオーバーロードを使うか、ほかのプレイヤーのクライアント上のアバターのコピーにはコンポーネントがないことを前提に処理します。 |

どちらの診断元であっても、重大度がエラーの診断が 1 件でもあれば、レスポンスの `success` は偽になります。CVR のチェックではファイルを 1 つずつ調べるため、別のスクリプトで宣言した型を使用する場合は、全ファイルを `files` にまとめて送らないと `CVR0014` または `CVR0015` が報告されます。

## C# のコンパイルエラー [#c-compiler-errors]

`roslyn` の診断は CCK WASM モジュールでスクリプトをコンパイルした結果なので、Unity で CCK ビルドを実行した際と同じエラーが報告されます。クリエイターがよく遭遇するエラーについて、バリデーターに実際に表示されるメッセージと ChilloutVR での原因を示します。

| ID | メッセージ（抜粋） | ChilloutVR での原因 | 対処 |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | CCK のソースジェネレーターはシリアライズとイベント配信のために、すべての `WasmBehaviour` にもう 1 つの `partial` 宣言を追加します。 | `public partial class Hello : WasmBehaviour` と記述します。 |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | 名前の誤記か、CCK WASM モジュールにないメンバーを参照しています。`CVR0013` と修正候補も表示されます。 | 提示されたメンバーを使うか、[バインディング一覧](api/bindings-surface.mdx)を確認します。 |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | CVR API の型にない静的メンバーを参照しています。`CVR0012` とともに存在するメソッドの一覧が表示されます。 | 一覧にあるメソッドを選びます。 |
| `CS0246` | The type or namespace name 'DoorController' could not be found | `using` が不足しているか、型を宣言した別のスクリプトがコンパイル対象に含まれていません。 | `using` を追加します。バリデーターでは全スクリプトを `files` にまとめて送ります。Unity では、別のスクリプトが Hierarchy 内の `WasmBehaviour` に設定されているか、`CCKWasmProjectDescriptor` の `includedScripts` に登録されているかを確認します。ビヘイビアー以外の補助クラスは必ずそこに登録します。 |
| `CS0103` | The name 'Application' does not exist in the current context | 変数が未宣言か、シムにない Unity の型を使っています。後者の場合、Unity エディター側のコンパイルは通っても WASM のコンパイルは失敗します。サンドボックスにない型の場合は `CVR0003` も報告されます。 | 変数を宣言するか、バインドされている型に置き換えます。 |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | 型が一致していません。CVR のメソッドの戻り値の型を推測して記述した場合によく発生します。 | [CVR API](api/cvr-bindings.md)でシグネチャを確認し、明示的に型変換します。 |
| `CS0115` | 'Hello.Update()': no suitable method found to override | `WasmBehaviour` の Unity イベントはオーバーライドせず、メソッド名で検出されます。 | `override` を削除し、`void Update()` と記述します。 |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | クラスが `MonoBehaviour` を継承していますが、シムには引数なしのコンストラクターがありません。`CVR0006` も報告されます。`[WasmSerialized]` を付けた型に引数付きのコンストラクターしかない場合も、生成コードが `new T()` を呼び出すために発生します。 | `WasmBehaviour` を継承するか、シリアライズ対象の型に公開された引数なしのコンストラクターを追加します。 |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | `[WasmSerialized]` を付けた型の引数なしのコンストラクターが非公開です。`WASM0001` も報告されます。 | コンストラクターを公開します。 |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | `WasmBehaviour` または `[WasmSerialized]` を付けた型の引数なしのコンストラクターにアクセスできない場合に、CCK のソースジェネレーターが報告します。ゲームは `new T()` でビヘイビアーを生成します。 | コンストラクターを削除するか公開します。初期化処理はコンストラクターの代わりに `Awake` や `Start` に記述します。 |

`CS0169`（フィールドが一度も使われていない）などの警告でビルドが止まることはありません。CCK WASM モジュール 0.0.86 でソースジェネレーターが定義する診断 ID は `WASM0001` のみです。

## Unity でのビルドエラー [#build-errors-in-unity]

コンテンツのビルドやアップロード時に、CCK は対象のスクリプトを集め、必要であればツールチェーンをインストールして `dotnet publish` を実行します。手順と生成されるプロジェクトについては [ビルドパイプライン](build-pipeline.md)に記載しており、この節では問題が発生したときの表示を扱います。

プログレスバーには実行中の工程が表示されます。「Installing .NET SDK」「Installing WASI SDK」「Installing CCK Wasm Module」は初回のみのダウンロードで、保存先はローカルのアプリケーションデータフォルダーにある `ChilloutVR/CVRBuildTools/` です。「Compiling Wasm」と「Compiling Scripts」はコンパイル中を示し、「Importing Compiled Wasm Module」が表示されるとコンパイルは完了しています。

CCK はコンパイラーの標準出力と標準エラーを 1 行ずつ読み取ります。`: warning ` を含む行は警告として記録します。`: error ` を含む行は ID に関係なくエラーとして記録するため、`error CS`、`error NETSDK`、ソースジェネレーターの `error WASM0001` はすべて該当します。エラー行が 1 行でもあるか、`dotnet publish` の終了コードが 0 以外なら、ビルドは失敗します。CCK は終了コードと警告以外の出力行をすべて含む `WasmCompilationException` をスローし、その後「Script Compilation Failed」というタイトルのダイアログに「Check logs for more info.」と表示します。ダイアログには原因が表示されないため、Console の赤い行と例外メッセージを確認します。

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

ID を上の表で調べるか、スクリプトをバリデーターに貼り付けます。バリデーターでは同じエラーが行番号と列番号付きで報告されます。

警告でもエラーでもない出力行は、CCK のコントロールパネルの Settings タブで「Verbose Wasm Build」を有効にすると Console に表示されます。ビルドに失敗した場合は、設定に関係なく例外メッセージに含まれます。コンパイルに成功しても `Assets/WasmModule.wasm` が見つからないかインポートに失敗した場合は、ファイル名を示す `FileNotFoundException` が発生し、ビルドが止まります。

CCK 4.0.3-Preview.2-WASM より前のバージョンでは、`error CS` と `error NETSDK` の行だけをエラーとして扱い、終了コードを確認していませんでした。`WASM0001` が発生しても、既存の `Assets/WasmModule.wasm` をそのまま使う形でビルドが続いていたため、古い CCK でビルドされたコンテンツに古いモジュールが含まれていたり、モジュール自体がなかったりすることがあります。ゲーム内でスクリプトの変更が反映されない場合や、ゲームログに `No WasmModuleAsset found` が出る場合は、現行の CCK でビルドし直します。

ダウンロードの問題がある場合は `Failed to install .NET SDK 10.0.100-preview.5.25277.114`、`Failed to install WASI SDK 25.0`、`Failed to install latest CCK Wasm Module` のいずれかと、それに続く例外（たいていはダウンロード中のネットワークエラー）、および同じダイアログが表示されます。エディターから `dot.net`、`github.com`、`files.chilloutvr.net` に接続できることを確認して、再度ビルドします。CCK は .NET のインストールスクリプトと WASI SDK を展開する `tar` の終了コードを確認し、どちらかが失敗すると実行したコマンド、終了コード、出力を含む例外をスローします。インストールに失敗して壊れたフォルダーが残っている場合は、`local-dotnet` フォルダーを `CVRBuildTools` 内から削除し、ビルドし直します。`wasi-sdk` や `CCKWasmModule` が壊れている場合も、該当するフォルダーを同様に扱います。CCK がツールチェーンをインストールするのは Windows 版と Linux 版の Unity エディターだけです。初回ビルドが途中で止まる場合や `NETSDK1005` が発生する場合は、[トラブルシューティングのビルド時の問題](troubleshooting.md#build-time)を参照します。

ビルド中、CCK はスクリプトを参照先とする UnityEvent の永続呼び出しごとに `[RewireUnityEvents]` のログを 1 行出力します。たとえば `Door.Open() -> TriggerScriptEvent` のような行です。ボタンが反応しない場合は、このログから呼び出し先を探します。行の末尾が `-> no-op (disabled)` になっている場合や、`Unhandled argument mode` の警告が出ている場合は、それが原因です。仕組みは [UnityEvent の参照先の付け替え](unity-events-rewiring.md)で解説しています。

CCK のテストモードでは Unity エディター内でモジュールが実行され、その `Debug.Log` 出力が Unity の Console に表示されます。簡単な動作確認には便利ですが、ゲーム内では特にアバタースクリプトでオーナーの扱いやアクセスチェックが異なり（詳細は [権限](permissions.md)を参照）、ファイルストレージもゲームより新しいコードで動作するため（[ファイルストレージ](file-storage.md#differences-in-the-current-game-build)を参照）、ゲーム内でも動作を確認します。

## ゲーム内でのデバッグ [#runtime-debugging-in-the-game]

コンテンツをゲーム内で読み込むと、ゲームやスクリプトの出力はすべて Unity のプレイヤーログに記録されます。ログ全般については [ゲームログ](/logs/)で解説しており、この節では WASM スクリプトに関する記録を扱います。

### ログの保存先 [#where-the-log-is]

現在のゲームビルドでは、Unity の永続データの保存先に `Player.log` が書き込まれます。ChilloutVR の場合は `ChilloutVR\ChilloutVR` フォルダーが `AppData\LocalLow` の下にあり、ゲーム内のエラーメッセージでは `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log` と表記されます。

| 環境 | フォルダー |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux（Proton 使用時） | ゲームのインストール先の Steam ライブラリ内にある `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` |

ゲームを起動するたびに、Unity は新しい `Player.log` を作成し、前回のログの名前を `Player-prev.log` に変更します。ゲームを再起動する前にログを確保します。すでに 1 回再起動している場合は、問題が発生したセッションのログが `Player-prev.log` に残っています。2 回目の再起動でそのログも失われます。

### ログフォルダーの開き方 [#opening-the-logs-folder]

メインメニューで Settings を開き、Support カテゴリーを選んで「Open Logs Folder」を押します。Windows では `Player.log` が選択された状態でエクスプローラーが開きます。Proton ではボタンを押すと Wine のエクスプローラーが起動し、デスクトップ環境のファイルマネージャーは開かない場合があります。表に示したフォルダーを直接開く方が簡単です。

### ログの形式 [#what-the-log-looks-like]

ゲーム独自のログ出力では、日時と出力元のメソッドが各行に記録されます。たとえば `2026-12-08 21:44:10 (WasmScriptingBridge.Initialize:36 | Info) Scene loaded, setting up Wasm scripting for all objects.` のような形式です。Unity の `Debug` クラスによる出力には日時がなく、後に数行のスタックトレースが続くことがよくあります。

`Debug.Log`、`Debug.LogWarning`、`Debug.LogError` はどのコンテンツ種別でもバインドされており、指定したテキストをそのまま Unity の `Debug.Log`、`LogWarning`、`LogError` に渡します。出力行からはどのスクリプトが出力したのか分からないため、メッセージの先頭に `[Door]` などの検索用タグを付けます。単に処理がその箇所まで進んだことを記録するだけでなく、処理の判断に使う値（オーナーコンテキスト、プレイヤー ID、`WorldPermissions.CurrentPermissions` の結果）もログに記録しておくと役立ちます。

ゲームが呼び出しを拒否した場合や呼び出しに失敗した場合は、`threw ... dispatching to the wasm module to handle.` という行を記録し、スクリプトに例外を渡します。[スクリプト内での例外](#exceptions-in-your-script)では表示の例と例外の捕捉方法を解説しています。

### スクリプト内での例外 [#exceptions-in-your-script]

ゲームが Unity や CVR の API 呼び出しを拒否した場合や処理に失敗した場合は、呼び出し名と例外の型を示す行に続いて、例外の内容がログに記録されます。呼び出し名はゲーム内部で使う名前です。たとえば `FileStorage_fn_FileExists_1` は `FileStorage.FileExists`、`Transform_set_position_1` は `transform.position` のセッターを示します。

```text
FileStorage_fn_FileExists_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.
WasmScripting.WasmAccessDeniedException: File Storage API is currently not permitted.
You must request permissions from the user and the user must accept.
```

その後、スクリプト内の呼び出し箇所で例外が発生します。`catch` で受け取る内容は、CCK でのモジュールのビルド方法によって異なります。

| ビルド | `catch` で受け取る例外 |
| --- | --- |
| Release：Build & Test、アップロード（Enable Debugging が無効の場合） | ゲーム側で発生した例外は、ログに記載された型に関係なく、ゲーム側のメッセージを保持する `WasmScripting.WasmRemoteException` になります。スクリプト自体がスローした例外は元の型のままです。 |
| Debug：Unity 内の CCK テストモード、または `CCKWasmProjectDescriptor` の Enable Debugging を有効にした場合 | スクリプト内でスローされた例外はすべてラッパーに包まれ、実際の例外は `InnerException` に入ります。ラッパー自体の `Message` には有用な情報がなく、特定の例外型を指定した `catch` には一致しません。 |

そのため、`Exception` を捕捉して `e.GetBaseException()` を参照すると、どちらのビルドでも実際の例外を取得できます。

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class SafeMove : WasmBehaviour
{
    public Transform target;

    public void MoveTarget(Vector3 position)
    {
        try
        {
            target.position = position;
        }
        catch (Exception e)
        {
            // GetBaseException() is the real exception in Debug and Release builds.
            // For a call the game refused, its message is the game's own text.
            Debug.LogWarning("[SafeMove] " + e.GetBaseException().Message);
        }
    }
}
```

`WasmRemoteException` や `WasmAccessDeniedException` を `catch` の型に指定してはいけません。Unity も CCK が持つ独自の API を参照してスクリプトをコンパイルしますが、その API には `WasmRemoteException` が存在しないため、Unity 側のコンパイルが失敗します。また、WASM ビルドでは `WasmAccessDeniedException` は `WasmScripting` 名前空間に存在しないため、CCK ビルドが `CS0246` で失敗します。

Debug ビルドは、捕捉されなかった例外を調べる場合にも役立ちます。ログに元の例外名と、例外が発生してから通過したスクリプト内の各文がファイル名と行番号付きで記録されます。不具合を調べている間は Enable Debugging を有効にし、アップロード前に無効にします。Debug ビルドは最適化されず、文ごとに追加の処理が行われるためです。

コード内で例外を捕捉しなかった場合は、イベントの終了時にスクリプトのランタイムが捕捉してエラーとして記録し、コンテンツの実行は続きます。ただし、毎フレームのイベントでは、影響が 1 つのビヘイビアーの呼び出しにとどまりません。有効な各ビヘイビアーに対する `Update`（`LateUpdate`、`FixedUpdate`、フェーズ後イベントも同様）は、制御できない順序で 1 回の処理の中で順番に呼び出されます（[実行順序](events.md#execution-order)を参照）。1 つのビヘイビアーで例外が発生するとその処理が中断され、まだ順番が来ていないビヘイビアーはそのフレームの呼び出しを受け取れません。毎フレーム実行されるコードからゲームの API を呼び出す場合は、例外を捕捉します。異なる動作をする場合が 2 つあります。`OnWorldPermissionsChanged` からの例外はランタイムが捕捉してくれないため、例外をスローしたスクリプトでイベントの配信が止まり、ログには元の例外の代わりに `TrapException` が出ます（[ワールド権限](world-permissions.md#when-your-script-learns-the-answer)を参照）。また、`OnAfterDeserialize`、コンストラクター、フィールドの初期化子で例外が発生すると、モジュール全体が停止します（[スクリプトの実行の仕組み](architecture.md#when-your-script-throws)を参照）。

### ログの検索文字列 [#log-lines-to-search-for]

| 検索する文字列 | 意味 | 対処 |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | すべてのワールドの読み込み時に、スクリプトの実行を開始する前に記録されます。 | 代わりに `World processing was done late` が表示される場合は、その行の項目を参照します。 |
| `Registering wasm for` | スクリプトを持つプロップやアバターの初期化が進んでいます。 | この行がなければ、スクリプトを含まない状態でアップロードされています。 |
| `No WasmModuleAsset found on` | コンテンツにスクリプトはありますが、コンパイル済みモジュールが含まれていない状態でビルドされたため、どのスクリプトも動作しません。 | 現行の CCK でビルドし直し、報告されたエラーをすべて修正します（前述のビルドエラーを参照）。 |
| `World processing was done late, WASM will not be available for this world.` | ゲームがワールド全体のスクリプトの初期化を省略しました。 | スクリプトが原因ではありません。ワールドに入り直します。 |
| `requires Self scope, the target object is ExternalContent` | `WasmAccessDeniedException` が発生しました。スクリプトが、属するワールド、プロップ、アバターの外にあるオブジェクトに書き込みました。 | スクリプトが属するコンテンツ内のオブジェクトだけを変更します。詳細は [権限](permissions.md)を参照します。 |
| `requires Self owner context, this script runs as Other` | プロップをスポーンしたプレイヤーなど、オーナーのクライアントでのみ動作する呼び出しです。 | 先に `WasmUtils.GetOwnerContext()` で確認するか、オーナーにネットワークメッセージを送ります。 |
| `this script runs as None` | アバタースクリプトでアクセスチェックが行われました。現在のゲームビルドでは、このチェックはすべて失敗します。 | アバターではアクセスチェックのない呼び出しだけを使用するか、処理をプロップやワールドに移します。 |
| `File Storage API is currently not permitted.` | プレイヤーが許可する前にワールドが `FileStorage` を呼び出しました。 | `WorldPermissions.Request` で権限を求めて、`OnWorldPermissionsChanged` を待ちます。詳細は [ワールド権限](world-permissions.md)を参照します。 |
| `only https protocol is allowed in http api` | ワールド権限のリクエストに HTTPS 以外のアドレスが含まれていました。 | `https://` のアドレスだけを使用します。 |
| `WasmVM threw a trap exception:` | コンテンツのビヘイビアーの生成とフィールドの値の復元中に呼び出しが中断されました。コンテンツのスクリプトはクラッシュしたものとして扱われ、以降はイベントを受け取りません。 | メッセージを確認します。コンストラクターとフィールドの初期化子の処理を短くします。 |
| `TrapException` | 呼び出しが中断されました。[計算時間の上限](limits.md#compute-budget)を超えたか、スクリプトで致命的なエラーが発生したか、`OnWorldPermissionsChanged` の例外が捕捉されずに外まで伝わった可能性があります。コードの途中で計算時間の上限に達して停止した場合は復帰できず、コンテンツを読み込み直すまで、そのコンテンツへの呼び出しのたびに同じエラーが記録されます。 | 負荷の高い処理は複数フレームに分け、`OnWorldPermissionsChanged` 内で例外を捕捉します。 |
| `threw NullReferenceException` | スクリプトが破棄済みのオブジェクトのメンバーを呼び出しました。 | 保存していた参照を使用する前に `obj == null`（または `obj.IsDestroyed()`）で確認します。 |
| `InvalidOperationException` と `capped at 1000`、`must be a finite number`、`Uninitialized texture creation is not allowed`、`Texture dimensions are out of range`、`Global shader properties must use an id` のいずれか | ガードが引数を拒否しました。 | [ガード](limits.md#guards)の制約を満たす引数を渡します。 |
| `NotImplementedException` | 呼び出しは存在しますが、このビルドでは未実装です。たとえば `World.Name` や `Player.SetOriginPosition` が該当します。 | 別の方法を使用します。詳細は [CVR API](api/cvr-bindings.md)を参照します。 |
| `Purposely crashing the WasmVM.` | スクリプトが `CVRUtils.CrashVM()` を呼び出し、コンテンツのスクリプトを停止しました。 | 意図した呼び出しであれば正常です。 |
| `No WasmBehaviour Exists With Id:` | コンテンツがモジュール内にないビヘイビアーを要求しました。通常はシーンよりモジュールが古いことが原因です。 | モジュールとコンテンツが一致するようにビルドし直します。 |
| `Destroying the wrapper.` | スクリプト付きオブジェクトのインスタンス化に失敗し、ゲームがそのオブジェクトを取り除きました。 | 後に続く例外を確認します。 |
| `Failed to stub unresolved import` | ゲームが、モジュールで使用する呼び出しの 1 つを準備できませんでした。 | 現行の CCK でビルドし直します。 |
| `Failed to load cached Wasm module` または `Failed to cache Wasm module for asset` | モジュールキャッシュの処理だけが失敗したため、代わりにバンドルからモジュールをコンパイルします。 | この行だけであれば問題ありません。 |
| `[Outbound] Dropped` | ネットワークメッセージをまとめて送信する際に例外が発生し、メッセージが失われました。 | 送信量を減らします。[ネットワーク通信](networking.md)も参照します。 |

問題によってはログに何も記録されません。プロップやアバターでワールド専用 API を呼び出しても何も起きず、8113 バイトを超えるネットワークメッセージや 256 KB のキューに収まらないメッセージはログを残さずに破棄されます。`[ExternallyVisible]` が付いていない UnityEvent の呼び出し先は実行されず、プレイヤーが権限の確認ダイアログを無視してもどこにも記録されません。こうした場合の手掛かりは、バリデーターとスクリプトに追加したタグ付きの `Debug.Log` の出力に限られます。

## AI アシスタント向けの手順 [#for-ai-assistants]

AI アシスタントが依頼を受けて ChilloutVR のスクリプトを作成する場合は、毎回、以下の手順に従います。

1. スクリプトの対象がワールド、プロップ、アバターのどれかを依頼者に確認するか、依頼内容から判断します。使用できる API はコンテンツ種別によって異なります。
2. ドキュメントに記載された API のみでスクリプトを作成します。使用する CVR と Unity のメンバーをすべて、[バインディング一覧](api/bindings-surface.mdx)の検索画面、[CVR API](api/cvr-bindings.md)、またはバリデーターで確認します。実在しない API、オーバーロード、補助メソッドを想定してはいけません。
3. cvr.wiki に接続可能ならスクリプトを検証します。`validate_script` ツールを `https://cvr.wiki/api/mcp` の MCP サーバーで呼び出すか、`POST https://cvr.wiki/api/validate` をクライアント名を示す `User-Agent` 付きで実行し、`target` にコンテンツ種別を設定します。互いに参照するスクリプトは `files` にまとめて送ります。重大度がエラーの診断をすべて修正し、`success` が真になるまで検証を繰り返します。`compiler` が `unavailable` の場合は、C# のコンパイルを確認できなかったことを伝えます。
4. cvr.wiki に接続できない場合は再試行を繰り返してはいけません。多くの AI サンドボックスでは許可リストにあるサイトにしか接続できないため、リクエストが環境外に出る前に失敗します。依頼者にスクリプトを渡し、[スクリプトバリデーター](validator.mdx)に貼り付けて表示されたエラーを送ってもらいます。claude.ai では、依頼者が設定の許可ドメインに `cvr.wiki` を追加するか、`https://cvr.wiki/api/mcp` をカスタムコネクターに追加する方法もあります。
5. 警告も確認します。`CVR0101`、`CVR0102`、`CVR0103` は、スクリプトのコンパイルが通っても一部のコンテンツ種別では何も起きないか失敗することを示します。`CVR0018` と `CVR0021` は `[ExternallyVisible]` が不足している箇所を示します。
6. `summary` に基づき、動作するコンテンツ種別と、Inspector で必要な設定（UnityEvent の接続先、`includedScripts`、ワールド権限）を依頼者に伝えます。

コンパイルは通るのにゲーム内でスクリプトが動作しないと依頼者から報告を受けた場合は、原因を推測せず、ログの提供を依頼します。

1. コンテンツ種別（ワールド、プロップ、アバター）、依頼者がオーナーかどうか（プロップをスポーンしたか、ワールドをアップロードしたか）、期待していた動作、実際に起きたことを確認します。
2. 以下のメッセージを使ってログの取得手順を案内します。
3. ログ内で [上の表](#log-lines-to-search-for)にある文字列に加え、作成したスクリプトの `Debug.Log` メッセージに付けたタグ、クラス名、メソッド名を検索します。
4. ログに手掛かりがなければ、問題が起きた処理の前後にタグ付きの `Debug.Log` を追加し、スクリプトを再検証してから、新しいログを送ってもらいます。

```text
Could you send me the game log so I can see what the script is doing?

1. In ChilloutVR, open the main menu, go to Settings, choose Support, and press "Open Logs Folder".
   On Linux with Proton, open this folder in your Steam library instead:
   steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/
   (On Windows it is %USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\)
2. Send me Player.log. If you restarted the game after the problem happened, send Player-prev.log instead.
   Please do this before restarting the game again, because each launch replaces the old log.

Also tell me:
- Is the script on a world, a prop or an avatar, and did you upload or spawn it yourself?
- What did you expect to happen, and what happened instead?
```

バリデーターではシーンの状態、Inspector の接続設定、ほかのプレイヤーの状態を確認できないため、コンパイルが通っただけでスクリプトが動作すると判断してはいけません。バインディング一覧の検索画面やバリデーターで確認できた API だけを案内し、依頼者への返信ではログ全体を貼り付けず、問題に関係する行だけを引用します。

## 関連ページ [#related]

[スクリプトバリデーター](validator.mdx)のページではエディターと API リファレンスを利用でき、[トラブルシューティング](troubleshooting.md)にはよくある問題が症状別にまとまっています。ビルドの仕組みについては [ビルドパイプライン](build-pipeline.md)で解説しています。ログの背景にある実行時の規則は [制限](limits.md)、[権限](permissions.md)、[ランタイムのライフサイクル](runtime-lifecycle.md)、[ネットワーク通信](networking.md)で確認できます。AI ツールに渡す指示は [AI を使った WASM スクリプトの作成](ai-assisted-authoring.md)にまとまっています。
