---
title: コンパイルエラーとデバッグ
description: バリデーターの診断 ID、Unity のビルドエラー、ゲームログを手掛かりに、ChilloutVR の WASM スクリプトで起きた問題の原因を調べる方法です。
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "bd832f3ae8cf"
---

WASM スクリプトの問題は、検証、ビルド、ゲーム内での実行の 3 段階で切り分けます。まず cvr.wiki のバリデーターで C# のコンパイラー診断 ID（`CS` と `WASM`）と ChilloutVR 固有の診断 ID（`CVR`）を確認し、報告されたエラーをすべて修正します。

CCK がモジュールをビルドする際のエラーは Unity の Console に、ゲーム内での実行時の記録は `Player.log` に残ります。ビルドに失敗した場合は Console を確認し、コンパイルが通ってもスクリプトが動作しない場合は、ゲームを再起動する前に `Player.log` を確保します。

## エラーの発生段階と確認先 [#where-errors-come-from]

問題がどこに報告されるかは、検証、ビルド、実行時のどのチェックで見つかったかによって異なります。

| 段階 | 確認する場所 | ID や目印 | 検出する問題 |
| --- | --- | --- | --- |
| 1. 検証 | [スクリプトバリデーター](validator.mdx)、`POST https://cvr.wiki/api/validate`、または MCP ツールの `validate_script` | `CS####`、`WASM####`（ソースは `roslyn`）、`CVR####`（ソースは `cvr`） | CCK WASM モジュール 0.0.86 とそのソースジェネレーターを使って実際にコンパイルしたときの C# エラーと、ChilloutVR 固有のルール違反を検出します。バインドされていない API、プロップやアバターでのワールド専用 API の呼び出し、除去されるコンポーネント、`partial` や `[ExternallyVisible]` の付け忘れなどが該当します。 |
| 2. Unity での CCK ビルド | Unity の Console、その後に表示される「Script Compilation Failed」ダイアログ | `error CS`、`error NETSDK`、`error WASM`、`WasmCompilationException` | ビルド対象の全スクリプトで同じコンパイラーエラーを検出し、ツールチェーンのダウンロードやインストールの問題も報告します。 |
| 3. ゲームでの実行 | ゲームのデータフォルダーにある `Player.log` | `WasmAccessDeniedException`、`TrapException`、`No WasmModuleAsset found` など | アクセスチェック、計算時間の上限超過、ガードによる拒否、モジュールの欠落、ワールド権限、ネットワーク障害、自分で出力した `Debug.Log` を確認できます。 |

バリデーターがエラーを報告するスクリプトは CCK でもビルドできないため、表の順に確認します。検証とビルドの両方を通っても、ゲーム内で実行したときに何も起きないことがあり、その場合はゲームログが唯一の確認先になります。

## ChilloutVR 固有の診断（CVR ID） [#chilloutvr-checks-cvr-ids]

バリデーターが `source: "cvr"` として返すのは ChilloutVR 固有の診断で、同じ診断 ID は常に同じ内容を示します。自動判定では表の重大度欄の最初の値が適用され、コンテンツ種別（`world`、`prop`、`avatar`）を明示すると、種別に関する診断（`CVR0101` から `CVR0104`）の重大度が欄内の 2 番目の値に上がります。

| ID | 重大度 | 意味 | 対処 |
| --- | --- | --- | --- |
| `CVR0001` | エラー | `{`、`(`、`[` の対応が取れていないか、文字列、補間文字列、文字リテラル、ブロックコメントが閉じていません。 | メッセージが示す括弧やリテラルを閉じてください。後に続くエラーも一緒に解消することがあります。 |
| `CVR0002` | エラー | `System.IO`、`System.Net`、`System.Runtime.InteropServices` など、サンドボックスで使えない名前空間を `using` で指定しています。 | `using` と、それを必要とするコードを削除してください。代替手段は [公開されていない API](api/not-exposed.md)を参照してください。 |
| `CVR0003` | エラー | `UnityEngine.Application` や `System.IO.File` など、サンドボックスにない型を使っています。 | バインドされている代替 API を使ってください。たとえばワールドでは `FileStorage` を `File` の代わりに使えます。 |
| `CVR0004` | エラー | `[DllImport]` を使っています。モジュールはネイティブライブラリを読み込めません。 | この属性を削除してください。ネイティブコードとの相互運用はできません。 |
| `CVR0005` | 警告 | リフレクションに関わる `Activator.CreateInstance`、`Type.GetType`、`.GetMethod(`、`Reflection.Emit`、`dynamic` を使っています。既定のビルドでは `IlcDisableReflection` が設定されます。 | `switch` やデリゲートのテーブルに置き換えてください。モジュールのサイズが増えてもよければ、`CCKWasmProjectDescriptor` の `enableReflection` を有効にできます。 |
| `CVR0006` | エラー | クラスが `MonoBehaviour` を継承しています。 | 代わりに `WasmScripting.WasmBehaviour` を継承してください。 |
| `CVR0007` | 警告 | ファイル内に `WasmBehaviour` を継承するクラスがないため、ビルド時に実行対象が見つかりません。 | 補助コードだけのファイルなら問題ありません。実行するスクリプトなら、そのクラスで `WasmBehaviour` を継承してください。 |
| `CVR0008` | 警告 | `WasmBehaviour` のクラス、または `[WasmSerialized]` が付いた型に `partial` がありません。 | `public partial class` と宣言してください。`WasmBehaviour` では `CS0260` も出てコンパイルに失敗します。 |
| `CVR0009` | 警告 | `OnGUI` や `OnApplicationQuit` など、WASM が配信しない Unity イベントを使っています。`WasmBehaviour` では空のスタブです。 | 実際に配信されるイベントに処理を移してください。[イベント](events.md)を参照してください。 |
| `CVR0010` | 情報 | スクリプトが実装している Unity イベントを一覧表示します。 | 修正は不要です。使うつもりのイベントがすべて表示されているか確認してください。名前のつづりが間違っていると一覧に載りません。 |
| `CVR0011` | 情報 | スクリプトが実装しているゲームイベントを一覧表示します。 | `CVR0010` と同じです。 |
| `CVR0012` | エラー | CVR API の型に対して、CCK のスタブにないメンバーを呼び出しています。実在するメソッドと、名前が最も近い候補が表示されます。 | 一覧にあるメソッドを使ってください。存在しない補助メソッドを前提にしないでください。 |
| `CVR0013` | 警告 | バインドされている Unity の型で、ゲームのバインダーが公開していないメンバーを使っています。名前が最も近い候補が表示されます。 | つづりを直すか、[バインディング一覧](api/bindings-surface.mdx)からバインドされているメンバーを選んでください。 |
| `CVR0014` | 警告 | ローカル変数の型がバインドされておらず、CCK にもスクリプト内にも宣言がありません。 | 足りない `using` を追加するか、すべてのスクリプトをまとめて型を確認してください（後述の `CS0246` を参照）。 |
| `CVR0015` | 警告 | フィールドの型で同じ問題が起きています。 | `CVR0014` と同じです。 |
| `CVR0016` | 情報 | プライベートフィールドに `[WasmSerialized]` が付いていません。シリアライズを挟むと値は保持されません。 | 値を保持する必要があれば `[WasmSerialized]` を追加してください。それ以外は対応不要です。[シリアライズ](serialization.md)を参照してください。 |
| `CVR0017` | 警告 | `UnityEngine.UI.Button` や `TMP_InputField` など、専用のバインダーがない UI の型を使っています。 | Inspector で UnityEvent の永続リスナーを使って UI をスクリプトに接続してください。UI のメソッドをスクリプトから直接呼び出さないでください。 |
| `CVR0018` | 情報 | イベントではない、引数が1個以下の公開インスタンスメソッドで、戻り値の型が `void` です。UnityEvent から呼ぶには `[ExternallyVisible]` が必要です。 | ボタン、トグル、`CVRInteractable` から呼ぶメソッドにはすべて `[ExternallyVisible]` を付けてください。 |
| `CVR0019` | 警告 | 公開されていないメソッドに `[ExternallyVisible]` が付いています。 | メソッドを `public` にしてください。 |
| `CVR0020` | 警告 | 引数を2個以上取るメソッドに `[ExternallyVisible]` が付いています。永続呼び出しで渡せる引数は0個か1個です。 | 引数を取る場合は、`int`、`float`、`string`、`bool`、`Object` のいずれか1個にしてください。 |
| `CVR0021` | 警告 | `TriggerScriptEvent("Name")` または `SendCustomEvent("Name")` で指定したメソッドに `[ExternallyVisible]` がなく、名前で呼び出すときに見つかりません。 | `[ExternallyVisible]` を追加してください。 |
| `CVR0101` | 警告、エラー | プロップやアバターでワールド専用 API を使っています。読み込みはできますが、呼び出しても何もせず、既定値を返します。 | `#if CVR_SCRIPTING_CONTEXT_WORLD` で囲むか、処理をワールド側に移してください。 |
| `CVR0102` | 警告、エラー | このコンテンツ種別では除去されるコンポーネント型を使っているため、`GetComponent` では見つかりません。 | そのコンテンツ種別の許可リストにあるコンポーネントを使ってください。 |
| `CVR0103` | 情報、エラー | このコンテンツ種別では例外が発生する API を呼び出しています。現在のゲームビルドでは、アバタースクリプトから呼び出す、アクセスチェック付きのすべてのメンバーが該当します。 | そのコンテンツ種別では呼び出しを避けてください。[権限](permissions.md)を参照してください。 |
| `CVR0104` | 情報、警告 | 自分のアバターにだけ残るコンポーネントを使っています。 | 他のプレイヤー側のアバターには存在しない前提で扱ってください。 |
| `CVR0105` | 情報、警告 | プロップやアバターでは、一部のオーバーロードだけがバインドされているメンバーを使っています。現在のゲームビルドに該当するメンバーはないため、この診断は出ません。 | 型のリファレンスページに記載されたオーバーロードを使うか、呼び出しをワールドスクリプトに移してください。 |

どちらの診断元からでもエラーが 1 件以上報告されると、レスポンスの `success` は偽になります。ChilloutVR 固有のチェックではファイルを 1 つずつ調べるため、別のスクリプトで宣言した型を参照している場合は、全ファイルを `files` にまとめて送らないと `CVR0014` または `CVR0015` が報告されます。

## C# のコンパイルエラー [#c-compiler-errors]

バリデーターでは CCK WASM モジュールを使ってスクリプトをコンパイルするため、`roslyn` の診断には、Unity で CCK ビルドを実行したときと同じエラーが出ます。クリエイターがよく遭遇するエラーについて、バリデーターが実際に表示するメッセージと、ChilloutVR でそのエラーが起きる原因を表にまとめました。

| ID | メッセージ（抜粋） | ChilloutVR での原因 | 対処 |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | CCK のソースジェネレーターが、シリアライズとイベント配信のために各 `WasmBehaviour` にもう1つの `partial` 宣言を追加します。 | `public partial class Hello : WasmBehaviour` と書いてください。 |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | つづりが間違っているか、シムアセンブリにないメンバーを参照しています。`CVR0013` と修正候補も表示されます。 | 提示されたメンバーを使うか、[バインディング一覧](api/bindings-surface.mdx)を確認してください。 |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | CVR API の型にない静的メンバーを参照しています。`CVR0012` とともに、実在するメソッドの一覧が表示されます。 | 一覧からメソッドを選んでください。 |
| `CS0246` | The type or namespace name 'DoorController' could not be found | `using` が足りないか、型を宣言した別のスクリプトがコンパイル対象に入っていません。 | `using` を追加してください。バリデーターには全スクリプトを `files` にまとめて送ってください。Unity では、別のスクリプトが Hierarchy 内の `WasmBehaviour` に設定されているか、`CCKWasmProjectDescriptor` の `includedScripts` に登録されているかを確認してください。ビヘイビアーではない補助クラスは必ずそこに登録してください。 |
| `CS0103` | The name 'Application' does not exist in the current context | 変数が宣言されていないか、シムにない Unity の型を使っています。後者は Unity エディター側ではコンパイルが通っても、WASM のコンパイルでは失敗します。サンドボックスにない型では `CVR0003` も表示されます。 | 変数を宣言するか、型をバインドされているものに置き換えてください。 |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | 型が合っていません。CVR のメソッドの戻り値の型を推測で書いたときによく起こります。 | [CVR のホスト関数](api/cvr-bindings.md)でシグネチャを確認し、型を明示的に変換してください。 |
| `CS0115` | 'Hello.Update()': no suitable method found to override | `WasmBehaviour` の Unity イベントは、オーバーライドではなくメソッド名で検出されます。 | `override` を外して `void Update()` と書いてください。 |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | クラスが `MonoBehaviour` を継承していますが、シムには引数なしのコンストラクターがありません。`CVR0006` も表示されます。`[WasmSerialized]` を付けた型に引数付きのコンストラクターしかない場合も、生成コードが `new T()` を呼ぶため、同じエラーになります。 | `WasmBehaviour` を継承するか、シリアライズ対象の型に公開された引数なしのコンストラクターを追加してください。 |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | `[WasmSerialized]` を付けた型の引数なしのコンストラクターが非公開です。`WASM0001` も表示されます。 | コンストラクターを公開してください。 |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | `WasmBehaviour` または `[WasmSerialized]` を付けた型の引数なしのコンストラクターにアクセスできないと、CCK のソースジェネレーターが報告します。ゲームは `new T()` でビヘイビアーを生成します。 | コンストラクターを削除するか公開してください。初期化処理はコンストラクターから `Awake` または `Start` に移してください。 |

`CS0169`（未使用のフィールド）などの警告が出ても、ビルドは続行されます。CCK WASM モジュール 0.0.86 でソースジェネレーターが定義する診断 ID は `WASM0001` のみです。

## Unity でのビルドエラー [#build-errors-in-unity]

コンテンツをビルドまたはアップロードすると、CCK は対象のスクリプトを集め、必要に応じてツールチェーンをインストールしたうえで `dotnet publish` を実行します。この節ではビルドに失敗したときの表示を扱います。ビルドの手順と生成されるプロジェクトについては、[ビルドパイプライン](build-pipeline.md)で確認できます。

プログレスバーの表示から、ビルドがどの工程まで進んでいるかが分かります。「Installing .NET SDK」「Installing WASI SDK」「Installing CCK Wasm Module」は初回のみのダウンロードを示し、ダウンロードしたファイルはローカルのアプリケーションデータフォルダー内の `ChilloutVR/CVRBuildTools/` に保存されます。「Compiling Wasm」と「Compiling Scripts」が表示されている間はコンパイル中で、「Importing Compiled Wasm Module」に切り替わった時点でコンパイルは完了しています。

`Assembly-CSharp-Editor.dll` の `WasmBuildUtility` は、コンパイラーの標準出力と標準エラー出力を 1 行ずつ読み、`: warning ` を含む行を警告、`: error ` を含む行をエラーとして記録します。エラーの判定に診断 ID は関係なく、`error CS`、`error NETSDK`、ソースジェネレーターの `error WASM0001` はいずれもエラーとして扱われます。エラー行が 1 行でもあるか、`dotnet publish` の終了コードが 0 以外であれば、終了コードと警告以外の全出力行を含む `WasmCompilationException` が発生し、ビルドが失敗します。その後に開く「Script Compilation Failed」ダイアログには「Check logs for more info.」とだけ表示されるため、原因は Console の赤い行や例外メッセージで確認します。

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

診断 ID を上の表で調べるか、スクリプトをバリデーターに貼り付けます。バリデーターでは、同じエラーが行番号と列番号付きで表示されます。

警告やエラーに該当しない出力行を Console に表示するには、CCK のコントロールパネルで Settings タブの「Verbose Wasm Build」を有効にします。ただし、ビルドに失敗した場合は、設定のオン・オフにかかわらず、これらの行も例外メッセージに含まれます。コンパイルが成功しても `Assets/WasmModule.wasm` が見つからないか、インポートに失敗すると、ファイル名を示す `FileNotFoundException` が発生してビルドが止まります。

CCK 4.0.3-Preview.2-WASM より前は、`error CS` と `error NETSDK` を含む行だけをエラーと見なし、終了コードは判定に使っていませんでした。`WASM0001` が出てもビルドは続き、`Assets/WasmModule.wasm` がすでにあればそのまま使われていました。このため、古い CCK でビルドしたコンテンツには、以前のモジュールが入ったままになっていたり、モジュールが入っていなかったりすることがあります。スクリプトの変更がゲームに反映されない場合や、ゲームログに `No WasmModuleAsset found` が出る場合は、現行の CCK でビルドし直します。

ダウンロードに失敗すると、`Failed to install .NET SDK 10.0.100-preview.5.25277.114`、`Failed to install WASI SDK 25.0`、`Failed to install latest CCK Wasm Module` のいずれかに続いて、例外（多くはダウンロード時のネットワークエラー）と、同じ「Script Compilation Failed」ダイアログが表示されます。Unity エディターから `dot.net`、`github.com`、`files.chilloutvr.net` にアクセスできることを確認してから、ビルドし直します。

CCK は .NET のインストールスクリプトと、WASI SDK の展開に使う `tar` の終了コードを確認し、どちらかが失敗すると、実行したコマンドとその終了コード、出力を含む例外をスローします。インストールに失敗して `CVRBuildTools` 内に壊れた `local-dotnet` フォルダーが残った場合は、削除してからビルドし直します。`wasi-sdk` や `CCKWasmModule` が壊れている場合も、該当するフォルダーを削除してビルドし直します。CCK がツールチェーンをインストールするのは、Windows 版と Linux 版の Unity エディターに限られます。初回ビルドが途中で止まった場合や `NETSDK1005` が出た場合の対処は、[トラブルシューティングの「ビルド時の問題」](troubleshooting.md#build-time)で確認できます。

ビルド中、CCK はスクリプトを参照先とする UnityEvent の永続呼び出しごとに、`[RewireUnityEvents]` のログを 1 行出力します。`Door.Open() -> TriggerScriptEvent` はその一例です。ボタンが反応しない場合は、ログからその呼び出し先を探すと、行末の `-> no-op (disabled)` や `Unhandled argument mode` の警告が原因の特定に役立ちます。処理の先の付け替え](unity-events-rewiring.md)で確認できます。

CCK のエディター内テストモードでは、モジュールが Unity エディター内で実行され、`Debug.Log` の出力を Console で確認できます。手早く動作を確認できる一方、ゲーム内ではオーナーの扱いやアクセスチェックの挙動が異なり、特にアバタースクリプトが影響を受けるため、ゲーム内でも動作を確かめます。この違いについては、[権限とアクセス制御](permissions.md)で確認できます。

## ゲーム内でのデバッグ [#runtime-debugging-in-the-game]

ゲーム内でコンテンツを読み込んだ後は、ホストとスクリプトの出力がすべて Unity のプレイヤーログに記録されます。ログ全般の説明は [ゲームログ](/logs/)にあり、この節では WASM スクリプトに関係する記録の読み方を扱います。

### ログの保存先 [#where-the-log-is]

現在のゲームビルドは、Unity の永続データの保存先に `Player.log` を書き込みます。ChilloutVR では `AppData\LocalLow` の下にある `ChilloutVR\ChilloutVR` フォルダーに保存され、ゲーム内のエラーメッセージでは `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log` と表示されます。

| 環境 | フォルダー |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux（Proton 使用時） | ゲームをインストールした Steam ライブラリ内の `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` |

ゲームを起動するたびに、Unity は新しい `Player.log` を作成し、前回のログの名前を `Player-prev.log` に変更します。問題が起きたときのログは再起動前に確保します。すでに 1 回再起動した場合は `Player-prev.log` に残っていますが、もう一度再起動すると、そのログも上書きされます。

### ログフォルダーの開き方 [#opening-the-logs-folder]

メインメニューで Settings を開き、Support カテゴリーを選んで「Open Logs Folder」を押します。Windows では、`Player.log` が選択された状態でエクスプローラーが開きます。Proton ではこのボタンで Wine 付属のエクスプローラーが起動し、デスクトップ環境のファイルマネージャーが開かない場合があるため、上の表にあるフォルダーを直接開く方が簡単です。

### ログ行の形式と読み方 [#what-the-log-looks-like]

ゲーム独自のログ出力では、`2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` のように、各行に日時と出力元のメソッドが記録されます。Unity の `Debug` クラスが出力した行には日時が付かず、その直後に数行のスタックトレースが続くこともよくあります。

`Debug.Log`、`Debug.LogWarning`、`Debug.LogError` はどのコンテンツ種別でもバインドされており、引数のテキストをそのまま Unity の `Debug.Log`、`LogWarning`、`LogError` に渡します。ログ行からはどのスクリプトが出力したか分からないため、各メッセージの先頭に `[Door]` のような検索用のタグを付けます。ーナーコンテキスト、プレイヤー ID、`WorldPermissions.CurrentPermissions` の結果など）も記録すると、原因を追いやすくなります。

バインディングで例外が発生すると、ホストは `<import> threw <ExceptionType>, dispatching to the wasm module to handle.` というメッセージと例外の詳細を記録したうえで、スクリプト側で捕捉できるように例外を渡します。メッセージ中のインポート名（たとえば `FileStorage_fn_FileExists_1`）から、どの API の呼び出しが失敗したかを特定できます。スクリプトで例外を捕捉しなかった場合は、通常、その直後に、先頭に 16 進数のアドレスを付けた同じメッセージがもう一度出力されます。

### ログの検索文字列 [#log-lines-to-search-for]

| 検索する文字列 | 意味 | 対処 |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | ワールドのモジュールを初期化しています。 | スクリプトのあるワールドでこの行が出ない場合、ワールドに `WasmVMAnchor` がありません。ビルドし直してください。 |
| `Registering wasm for` | モジュールを持つプロップやアバターの初期化が始まりました。 | この行が出ない場合、そのプロップやアバターはモジュールが入っていない状態でアップロードされています。 |
| `No WasmModuleAsset found on` | コンテンツに `WasmVMAnchor` はありますが、モジュールがありません。そのコンテンツのスクリプトはどれも動きません。 | 現行の CCK でビルドし直し、報告されたエラーをすべて修正してください（前述のビルドエラーを参照）。 |
| `World processing was done late, WASM will not be available for this world.` | ホストがワールド全体の WASM の初期化を省略しました。 | スクリプトが原因ではありません。ワールドに入り直してください。 |
| `requires Self scope, the target object is ExternalContent` | `WasmAccessDeniedException` が発生しました。スクリプトが、自身のコンテンツのルート外にあるオブジェクトに書き込もうとしました。 | 変更するのは自身のルート配下のオブジェクトに限ってください。[権限](permissions.md)を参照してください。 |
| `requires Self owner context, this script runs as Other` | プロップをスポーンしたプレイヤーなど、オーナーのクライアントでのみ有効な呼び出しです。 | 先に `WasmUtils.GetOwnerContext()` で確認するか、オーナーにネットワークメッセージを送ってください。 |
| `this script runs as None` | アバタースクリプトがアクセスチェックにかかりました。現在のゲームビルドでは、アバターでのアクセスチェックはすべて失敗します。 | アバターではアクセスチェックのない呼び出しだけを使うか、処理をプロップやワールドに移してください。 |
| `File Storage API is currently not permitted.` | プレイヤーが許可する前に、ワールドが `FileStorage` を呼び出しました。 | `WorldPermissions.Request` で権限を求め、`OnWorldPermissionsChanged` を待ってください。[ワールド権限](world-permissions.md)を参照してください。 |
| `only https protocol is allowed in http api` | ワールド権限のリクエストに HTTPS 以外のアドレスを指定しました。 | `https://` のアドレスだけを使ってください。 |
| `WasmVM threw a trap exception:` | ビヘイビアーの生成中または読み込み中にトラップが起きました。VM はクラッシュしたものとして扱われ、以後イベントを受け取りません。 | メッセージを確認してください。`Awake`、`Start`、フィールド初期化子の処理を短くし、そこで発生する例外を捕捉してください。 |
| `TrapException` | イベント処理中にトラップが起きました。呼び出しが [計算時間の上限](limits.md#compute-budget)を超えたか、ゲストで未処理の例外や不正なメモリアクセスが起きています。VM は動き続けるため、同じ問題が繰り返し発生します。 | 重い処理は複数フレームに分け、想定される例外は捕捉してください。 |
| `WasmInvalidHandleException` と `is stale` | スクリプトが、すでに破棄されたオブジェクトを使いました。 | 保存していた参照を使う前に `obj.IsDestroyed()` で確認してください。 |
| `InvalidOperationException` と、`capped at 1000`、`must be a finite number`、`Uninitialized texture creation is not allowed`、`Texture dimensions are out of range`、`Global shader properties must use an id` のいずれか | ガードが引数を拒否しました。 | [ガード](limits.md#guards)の制約を満たす引数を渡してください。 |
| `NotImplementedException` | バインディングは存在しますが、このビルドでは未実装です。 | 別の方法を使ってください。[CVR のホスト関数](api/cvr-bindings.md)を参照してください。 |
| `Purposely crashing the WasmVM.` | スクリプトが `WasmUtils.CrashVM()` を呼び出しました。 | 意図的に呼び出したのであれば、想定どおりです。 |
| `No WasmBehaviour Exists With Id:` | コンテンツが、モジュールに含まれないビヘイビアーを要求しました。多くの場合、モジュールがシーンより古いことが原因です。 | モジュールとコンテンツが一致するようにビルドし直してください。 |
| `Destroying the wrapper.` | スクリプト付きオブジェクトのインスタンス化に失敗し、ホストがそのオブジェクトを取り除きました。 | 後に続く例外を読んでください。 |
| `Failed to stub unresolved import` | モジュールがインポートしようとした関数について、ホストは対応するスタブを用意できませんでした。 | 現行の CCK でビルドし直してください。 |
| `Failed to load cached Wasm module` または `Failed to cache Wasm module for asset` | モジュールのキャッシュの処理だけが失敗しました。モジュールは代わりにバンドルからコンパイルされます。 | この行だけであれば問題ありません。 |
| `[Outbound] Dropped` | ネットワークメッセージをまとめて送信するときに例外が発生し、メッセージが失われました。 | 送信量を減らしてください。[ネットワーク通信](networking.md)も参照してください。 |

一部の問題はログに現れません。プロップやアバターからワールド専用 API を呼び出しても処理は行われず、8113 バイトを超えるネットワークメッセージや、256 KB のキューに収まらないメッセージはログに記録されずに破棄されます。`[ExternallyVisible]` が付いていないメソッドも、UnityEvent の呼び出し先に指定しても実行されません。こうした問題を調べる手掛かりは、バリデーターの診断と、スクリプトに追加したタグ付きの `Debug.Log` の出力に限られます。

## AI アシスタント向けの手順 [#for-ai-assistants]

AI アシスタントが依頼に応じて ChilloutVR のスクリプトを作成する際は、毎回、次の手順で作成と検証を進めます。

1. 対象がワールド、プロップ、アバターのどれに当たるかを依頼者に確認するか、依頼の内容から判断します。動作する API はコンテンツ種別によって異なります。
2. スクリプトで使う CVR と Unity のメンバーをすべて、[バインディング一覧](api/bindings-surface.mdx)の検索画面、[CVR のホスト関数](api/cvr-bindings.md)、またはバリデーターで確認します。ドキュメントに記載された API だけでスクリプトを作成し、未確認の API、オーバーロード、補助メソッドがあるものとしてコードを書いてはいけません。
3. cvr.wiki に接続できる場合は、`https://cvr.wiki/api/mcp` の MCP サーバーで `validate_script` を呼び出すか、クライアント名を示す `User-Agent` を付けて `POST https://cvr.wiki/api/validate` を実行し、スクリプトを検証します。`target` に対象のコンテンツ種別を指定し、参照関係にあるスクリプトは `files` にまとめて送ります。重大度がエラーの診断をすべて解消し、`success` が真になるまで検証を繰り返します。`compiler` が `unavailable` の場合は、C# のコンパイルを確認できなかったことを伝えます。
4. cvr.wiki に接続できない場合は、再試行を繰り返さず、依頼者にスクリプトを渡して、[スクリプトバリデーター](validator.mdx)に貼り付けたときに表示されるエラーを送ってもらいます。多くの AI サンドボックスでは許可リストに載っているサイトにしか接続できず、リクエストは環境の外に出る前に失敗します。claude.ai では、依頼者が設定で `cvr.wiki` を許可ドメインに追加するか、`https://cvr.wiki/api/mcp` をカスタムコネクターとして追加する方法もあります。
5. エラーとあわせて警告も確認します。`CVR0101`、`CVR0102`、`CVR0103` は、コンパイルが通ってもコンテンツ種別によっては処理が行われないか、失敗することを示します。`CVR0018` と `CVR0021` からは、`[ExternallyVisible]` が不足している箇所が分かります。
6. `summary` をもとに、スクリプトが動作するコンテンツ種別と、Inspector で必要な設定（UnityEvent の呼び出し先、`includedScripts`、ワールド権限）を依頼者に伝えます。

依頼者から、コンパイルは通るのにゲーム内でスクリプトが動作しないと報告を受けた場合は、原因を推測する前にゲームログの提供を依頼します。

1. コンテンツ種別（ワールド、プロップ、アバター）と、依頼者がそのコンテンツのオーナーかどうか（プロップをスポーンしたか、ワールドをアップロードしたか）を確認します。想定していた動作と、実際に起きたことも聞き取ります。
2. 以下のメッセージを使い、ログの取り方を依頼者に案内します。
3. ログ内で [上の表](#log-lines-to-search-for)にある文字列や、作成したスクリプトの `Debug.Log` に付けたタグ、クラス名、メソッド名を検索します。
4. ログに手掛かりがなければ、問題が起きた処理の前後にタグ付きの `Debug.Log` を追加し、スクリプトを再検証したうえで、新しいログを送ってもらいます。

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

バリデーターでは、シーンの状態や Inspector での接続設定、ほかのプレイヤーの状態までは確認できないため、コンパイルが通ったことだけを根拠にスクリプトが動作すると伝えてはいけません。勧める API はバインディング一覧の検索画面やバリデーターで確認できたものに限り、依頼者への返信でログを引用するときは、問題に関係する行だけを抜き出します。

## 関連ページ [#related]

[スクリプトバリデーター](validator.mdx)ではエディターと API リファレンスを利用でき、[トラブルシューティング](troubleshooting.md)ではよくある問題を症状から探せます。ビルドの仕組みは [ビルドパイプライン](build-pipeline.md)で、ログの出力に関わる実行時の規則は [制限](limits.md)、[権限とアクセス制御](permissions.md)、[ランタイムのライフサイクル](runtime-lifecycle.md)、[ネットワーク通信](networking.md)で確認できます。AI ツールに渡す指示は、[AI を使った WASM スクリプトの作成](ai-assisted-authoring.md)にまとまっています。
