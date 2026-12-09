---
title: トラブルシューティング
description: CVR の WASM スクリプトでよくあるビルド時や実行時の問題を、症状から見分けて解決するためのガイドです。
tags: [wasm, troubleshooting]
sourceHash: "46b629471d2f"
---

CVR の WASM スクリプトの作成中によく起きる問題を、症状から見分けて解決する方法を説明します。Unity でのコンパイルや CCK の発行処理で起きるビルド時の問題、CVR での実行時の問題、権限、シリアライズ、ネットワーク通信、ファイルストレージを扱う処理の問題に分けて取り上げます。

バリデーターの診断 ID の全一覧や C# のコンパイルエラーが ChilloutVR で起きる原因、ゲームログの保存先と検索すべき行は、[コンパイルエラーとデバッグ](errors-and-debugging.md)で確認できます。

## ビルド時の問題 [#build-time]

### 初回の CCK ビルドが「Installing...」で止まるのはなぜですか？ [#first-cck-build-hangs-at-installing]

初回のビルドでは、.NET SDK、WASI SDK、CCK WASM モジュールをローカルのアプリケーションデータフォルダーにある `ChilloutVR/CVRBuildTools/` にダウンロードするため、進捗表示が「Installing .NET SDK」や「Installing WASI SDK」のまま数分以上変わらないことがあります。一度ダウンロードが完了すれば、以降のビルドではキャッシュが使われます。ダウンロード自体が止まっている場合は、途中まで作成された `local-dotnet/` と `wasi-sdk/` を削除してビルドし直すと、`WasmBuildUtility.EnsureDotnetInstalled` が再度ダウンロードします。

### WasmBehaviour の派生クラスで `error CS0103` が発生するのはなぜですか？ [#error-cs0103-inside-a-wasmbehaviour-subclass]

型をインポートしていても、Unity の Console に `The name 'Foo' does not exist in the current context` と表示されることがあります。WASM の発行処理では `Microsoft.NET.Sdk` と CCK WASM モジュールのシムアセンブリを使い、Unity が提供する完全な `UnityEngine` DLL は使いません。このため、シムに含まれない型（たとえば `UnityEngine.Application`）を使うと、Unity エディターでのコンパイルが通っても dotnet publish の段階で失敗します。その型を使う箇所を削除するか、バインディングのある API に置き換えます。対象外の API は[公開されていない API](api/not-exposed.md)で確認できます。

### `error NETSDK1005`（「No matching frameworks」）が発生するのはなぜですか？ [#error-netsdk1005-no-matching-frameworks]

dotnet publish でターゲットフレームワークのエラーが出るのは、インストールされている dotnet と `WasmBuildUtility.DotnetVersion` で指定されたバージョン（現行の CCK では `10.0.100-preview.5.25277.114`）が一致していないためです。`CVRBuildTools` 内の `local-dotnet` フォルダーを削除してビルドし直すと、指定のバージョンが再インストールされます。

### ビルドで `WasmCompilationException: Failed To Compile Wasm` が発生するのはなぜですか？ [#wasmcompilationexception-failed-to-compile-wasm]

この例外は、CCK のビルド中に WASM 側のコンパイルが失敗したことを示します。Unity の Console で例外の直前までさかのぼると、原因を示す `error` 行が少なくとも 1 行あり、多くは `error CS*` です。該当する行をもとにコードを修正します。例外メッセージにも `dotnet publish` の終了コードと、警告を除くすべての出力行が記載されます。よくある原因は、前述のバインディングがない API の使用、`IlcDisableReflection=true` の設定下でリフレクションが必要なために解決できないジェネリックメソッド、`Update` やイベントハンドラーのスコープ外に `Task` を返す `async void` メソッドです。

### ILC でリフレクションに関する警告がエラーになるのはなぜですか？ [#ilc-complains-about-reflection]

「Using dynamic code」に関する `IL2026`、`IL3050`、`IL3002` の警告がエラーになるのは、コードの一部が実行時にリフレクションを必要とする一方で、既定の csproj では `<IlcDisableReflection>true</IlcDisableReflection>` に設定されているためです。Unity の公開 API を使ううえでリフレクションが必要になる場面はほとんどないため、まずは該当する処理を取り除きます。`CCKWasmProjectDescriptor.enableReflection = true` でリフレクションを有効にする方法もありますが、モジュールのサイズは大幅に増えます。

## CVR のログに記録される実行時エラー [#runtime-errors-visible-in-the-cvr-log]

バインディングが例外をスクリプトに渡すたびに、ホストは `<import> threw <Type>, dispatching to the wasm module to handle.` という形式でログを出力します。この行を調べると、`Transform_set_position_1` など、例外が発生したインポートの名前が分かります。

### ログに `WasmAccessDeniedException: X requires Self scope, the target object is ExternalContent.` が出るのはなぜですか？ [#wasmaccessdeniedexception-x-requires-self-scope-the-target-object-is-externalcontent]

スクリプトが属するコンテンツのルート外に書き込むと、この例外が発生します。別のプレイヤーのアバターや、プロップのスクリプトから見たワールドのオブジェクトがその例です。ルート外のオブジェクトは読み取れますが、書き込みに使う参照は同じルート配下のオブジェクトを指している必要があります。対象のスコープが `None` なら、参照しているのはプレハブアセットに含まれるオブジェクトなので、シーン上のインスタンスを使います。

### ログに `WasmAccessDeniedException: X requires Self owner context, this script runs as Other.` が出るのはなぜですか？ [#wasmaccessdeniedexception-x-requires-self-owner-context-this-script-runs-as-other]

`Prop.Destroy` などの呼び出しを実行できるのは、コンテンツのオーナーのクライアントに限られます。プロップの場合はスポーンしたプレイヤーがオーナーにあたるため、呼び出しの前に `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` が成り立つか確認します。オーナーにネットワークメッセージを送り、そのクライアントで呼び出す方法もあります。

### アバタースクリプトから Unity API を呼び出すと、すべて例外になるのはなぜですか？ [#every-unity-call-throws-in-an-avatar-script]

CCK のエディター内テストモードやプロップで動くスクリプトでも、アバターでは `transform.position` のようなゲッターを使うだけで、「this script runs as None」というメッセージを伴う `WasmAccessDeniedException` が発生します。クライアントはアバターのルートのオブジェクトコンテキストとオーナーコンテキストをともに `None` と判定しますが、どのアクセスマスクも `None` を許可しません（[権限](permissions.md#layer-2-the-script-context)を参照）。このビルドではスクリプト側で解消できないため、アバターではアクセスチェックのない API だけを呼び出すか、処理をプロップやワールドに移します。

### スクリプトが反応せず、ログも出ない場合はどう対処しますか？ [#the-script-silently-does-nothing]

呼び出しても動作が変わらず、ログも出ない場合は、まず表にある原因を確認します。

| 原因 | 確認すること |
| --- | --- |
| プロップやアバターからワールド専用の関数を呼び出しています。プロップ用リンカーにその関数がないため、インポートは空のスタブで補完されています。 | [バインディング一覧](api/bindings-surface.mdx)と[アーキテクチャ](architecture.md#what-only-the-world-linker-has)を参照してください。 |
| このクライアントでは、関数にバインディングがありません。 | ゲーム側で、その型をバインドするクラス（たとえば `WasmScripting.Bindings.UnityEngine.TransformLinks`）、互換バインダー `WasmScripting.Bindings.Legacy2022.Legacy2022Links`、または CVR 用のバインディングクラス（`PlayerBindings` など）を探してください。 |
| プロップとアバターで使えるオーバーロードが限られており、対象外のものを呼び出しています。現行のゲームビルドでは `new Texture2D(...)` と `Graphics.DrawMeshInstanced` が該当し、プロップで使えるのは Unity 2022 の互換インポートが追加するオーバーロードだけです。 | [型リファレンス](api/types/)のメンバーに付いているバッジで、使えるオーバーロードを確認してください。 |
| CCK モジュールに API の宣言はありますが、ゲーム側にバインディングがありません（`CVR.CVRClone`）。 | [公開されていない API](api/not-exposed.md#in-the-module-but-not-callable)を参照してください。 |
| スタブを呼び出した結果がオブジェクトとして返っています。スタブはハンドル `0` を返し、結果は null にならないため、null チェックを通過します。そのオブジェクトへの次の呼び出しは失敗するか、無関係なオブジェクトに作用します。 | 戻り値で判定せず、呼び出す前にコンテンツ種別を確認してください。 |
| イベントメソッド名が `UnityEvents` または `GameEvents` の列挙値と完全には一致していません。 | `OnPermissionsResult` ではなく、`OnWorldPermissionsChanged` を使ってください。 |
| UnityEvent の永続呼び出しの参照先が付け替えられていません。 | 呼び出し先が `WasmBehaviour` の派生クラスであることを確認して、ビルドし直してください。 |
| ガードが値を制限しています。たとえば `Light.cullingMask` からはレイヤー 13 から 15 が除外され、影の描画距離には上限が適用されます。 | [制限](limits.md#guards)を参照してください。 |

イベント名は `WasmScripting.Enums.UnityEvents` と `GameEvents` の列挙値に、API の呼び出しはバインディング一覧に照らして確認します。ワールドでしか使えないコードは `#if CVR_SCRIPTING_CONTEXT_WORLD` で囲みます。

### ログに `TrapException` が記録されるのはなぜですか？ [#trapexception-in-the-log]

呼び出しが計算時間の上限を超えるか、範囲外のメモリアクセス、到達不能命令、捕捉されなかった例外などによりゲストでトラップが発生すると、この例外が記録されます。その後の動作は発生した時点によって異なります。読み込み時やビヘイビアーの生成時にトラップが発生すると、VM はクラッシュしたとみなされ、以降のイベントは実行されません。後続のイベントで起きた場合は、トラップがログに記録されるだけで VM は動き続けるため、`Update` が上限を超えると毎フレーム発生します。

処理負荷が高い場合は複数のフレームに分け、プレイヤーやシーン上のオブジェクトを長いループで処理することは避けます。想定される例外はイベントハンドラー内で捕捉します。計算時間の上限は、プロップとアバターでは 1 回の呼び出しにつき 50 ms、1 秒につき合計 50 ms で、ワールドではそれぞれ 200 ms です（[制限](limits.md#compute-budget)を参照）。

### テクスチャ、シェーダー、物理演算の API を呼び出すと `InvalidOperationException` が発生するのはなぜですか？ [#invalidoperationexception-from-a-texture-shader-or-physics-call]

この例外は、ガードが引数を拒否したことを示します。16384 ピクセルまたは 1 GiB を超えるテクスチャや未初期化のテクスチャ、`_CCK`、`_AudioTexture`、`_Udon` のいずれの接頭辞も持たないグローバルシェーダープロパティ、1000 を超える重力、有限でない値は指定できません。引数は[制限](limits.md#guards)に示す範囲に収めます。

### `OnWorldPermissionsChanged` が発火しないのはなぜですか？ [#onworldpermissionschanged-never-fires]

プレイヤーが CVR の画面で権限を切り替えてもスクリプトが反応しない場合は、名前が列挙値と完全に一致し、パラメーターのないインスタンスメソッドとして定義されているかを確認します。検索には `BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic` が使われるため、private でも問題ありません。シグネチャが `void OnWorldPermissionsChanged()` と完全に一致するようにします。

## 再ビルド後の動作の変化（エラー表示なし） [#runtime-silent-behaviour-changes-after-rebuild]

### 公開フィールドの値がビルド後にリセットされるのはなぜですか？ [#public-field-reset-after-rebuild]

Unity の Inspector で設定した値が CCK でビルドしたあとに既定値に戻る場合、フィールドを `public` にしていても、その型がサポートされていないか、フィールドを定義したクラスに `[WasmSerialized]` が付いていません。[シリアライズ](serialization.md)で対応する型を確認してフィールドの型を変更するか、独自の型を使う場合はクラスに `[WasmSerialized]` を付けます。

### 非公開フィールドの値が読み込みのたびにリセットされるのはなぜですか？ [#private-field-resets-on-every-load]

既定では非公開フィールドをシリアライズしないため、保持しておきたいカウンターやキャッシュの値も、スクリプトを読み込み直すと 0 に戻ります。再読み込み後も値を保持するには、そのフィールドに `[WasmSerialized]` を付けます。

### 公開フィールドの値がリセットされないのはなぜですか？ [#public-field-unexpectedly-persists]

公開フィールドは逆に既定でシリアライズされるため、UI の状態やデバッグ用カウンターのようにリセットしたい値も残ります。そのようなフィールドには `[NonWasmSerialized]` を付けます。

## ネットワーク通信 [#networking]

### `Networking.SendMessage` で送信してもエラーが出ず、メッセージも届かない場合はどう対処しますか？ [#networkingsendmessage-silently-fails]

`Networking.SendMessage(...)` を呼び出してもどのリモートクライアントにも届かない場合は、まずペイロードのサイズとキューの使用量を確認します。ペイロードが 8113 バイト、またはキューが 256 KB を超えると、どちらの場合も `Networking.WillMessageBeDropped(size)` が true を返します。短時間に送れる通信量を使い切った可能性もあるため、`Networking.NetworkCloggedPercentage()` の値が高い間は送信を控えます。送信先の `playerIds` に退出済みのプレイヤーの ID しかないか、ローカルプレイヤーの ID しかない場合にも届きません。一斉配信したメッセージを送信元のクライアントでも受信するには、`loopback: true` を指定します。

原因に応じて、ペイロードを分割する、送信間隔を空ける、プレイヤー一覧を取得し直すなどの対処を取ります。メッセージが破棄される条件は[ネットワーク通信](networking.md)にまとまっています。

### ハンドラーが全クライアントで実行されたり、どのクライアントでも実行されなかったりするのはなぜですか？ [#handlers-fire-on-the-wrong-client]

特定のクライアントだけで実行するはずの処理が、全クライアントで実行されたり、どのクライアントでも実行されなかったりすることがあります。全クライアントが同じスクリプトを動かすため、どのクライアントに更新権限を持たせるかはスクリプトで決める必要があります。ただし、`Networking.GetInstanceOwner() == LocalPlayer.PlayerObject` を条件にすると、現行のゲームビルドでは `GetInstanceOwner()` が実在するプレイヤーを返さないプレースホルダーであるため、比較結果は全クライアントで false になり、処理は実行されません。

各クライアントで `Player.GetAllPlayers()` の結果からネットワーク ID が最も小さいプレイヤーを選び、更新権限を持たせます。この方法なら、全クライアントで同じプレイヤーが選ばれます。状態を更新する処理では、選ばれたプレイヤーが `LocalPlayer.PlayerObject` と一致しなければ、その場で処理を終了します。受信側では、選ばれたプレイヤーから届いた状態だけを受け入れます。判定用のヘルパーと参加・退出時の処理は[ネットワーク通信](networking.md#authority-patterns)にあります。プロップでは `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` を実行条件にし、スポーンしたプレイヤーに更新権限を持たせます。

## ファイルストレージ [#file-storage]

### `FileStorage` の呼び出しで例外が発生するか、何も起きないのはなぜですか？ [#filestorage-calls-throw-or-do-nothing]

プロップとアバターには実際に処理を行う関数がなく、空のスタブが呼ばれるだけなので、何も起きず、例外も発生しません。ワールドの場合は、プレイヤーが `FileStorageApiAllowed` を承認するまで「File Storage API is currently not permitted.」という例外が発生します。

アバターやプロップからファイルを保存する必要がある場合は、保存処理をワールドスクリプトに移し、どのクライアントが保存するかもそのスクリプトで決めます。ワールドスクリプトでは `Start` で `WorldPermissions.Request(...)` を 1 回呼び出して権限をリクエストし、`CurrentPermissions.FileStorageApiAllowed` が有効な場合に限って `FileStorage` を呼び出します。

### 初回の保存で `ArgumentNullException` が発生するのはなぜですか？ [#the-first-save-throws-argumentnullexception]

プレイヤーがファイルストレージの使用を承認していても、新規ファイルへの書き込みで `ArgumentNullException` が発生します。存在しないファイル名を `ReadFile`、`GetFileSize`、`DeleteFile` に渡した場合も同様です。現行のゲームビルドでは、`FileStorageReadRawFiles` も承認されていなければ、存在しないファイル名を検索したときに結果が空になるためです。`FileStorageApiAllowed` とあわせて `FileStorageReadRawFiles = true` をリクエストし、読み込み前に `FileExists` でファイルの有無を確認します。CCK 4.0.3-Preview.2-WASM にはゲームビルドより新しいストレージの実装が含まれているため、エディター内テストモードではこの問題は起きません。差異の一覧は[ファイルストレージ](file-storage.md#differences-in-the-current-game-build)で確認できます。

### ファイルストレージの上限に達して書き込めない場合はどう対処しますか？ [#quota-exceeded]

ワールドのファイルストレージが上限に近づくと、書き込みに失敗することがあります。書き込みによってワールドの `LocalStorage` フォルダーの合計サイズが `FileStorageStorageLimit` を超えるか、そのワールドにすでにファイルが 1000 個ある場合です。書き込む前にファイルを削除するか、`FileStorageStorageLimit` に大きい値を指定して `WorldPermissions.Request` を呼び直し、容量上限の引き上げをリクエストします。

## UnityEvent の参照先の付け替え [#unityevent-rewiring]

### 永続呼び出しでスクリプトのメソッドが実行されない場合はどう対処しますか？ [#persistent-call-doesnt-reach-the-script]

Unity の Button でイベントが発火しても WASM 内のメソッドが実行されないときは、表にある原因を確認します。

| 原因 | 対処方法 |
| --- | --- |
| 永続呼び出しの参照先が、実行時の型に置き換わらず `WasmBehaviour` のままです。ビルド後に Inspector を開き、参照先が `WasmRuntimeBehaviour` と表示されるか確認してください。 | CCK でビルドし直し、参照先を付け替えてください。 |
| スクリプトのメソッドに `public` が付いていません。書き換え処理は public メソッドを前提にしています。 | メソッドを public にしてください。 |
| メソッドに複数のパラメーターがあります。参照先を付け替えられるのは、引数が 1 つか引数なしのメソッドです。 | 複数の引数を構造体にまとめ、文字列またはバイト列の引数 1 つで渡してください。 |

## 問題の報告 [#asking-for-help]

問題の報告には、CCK と Unity のバージョン、`CCKWasmProjectDescriptor` で指定した各設定のオン・オフ、エラーの該当行を原文のまま添えます。ビルド時の問題なら Unity の Console から、実行時の問題なら `Player.log` から該当行を取得します（ログの保存先は[コンパイルエラーとデバッグ](errors-and-debugging.md#where-the-log-is)を参照）。問題が再現する最小限のスクリプトがあると原因を調べやすくなります。できれば[サンプル](/wasm/examples/)のいずれかをもとに、変更箇所が分かる差分も添えます。

## 関連ページ [#related]

リンカーの違いとアクセスチェックの仕組みは[権限](permissions.md)、権限をリクエストして承認を得るまでの流れは[ワールド権限](world-permissions.md)で確認できます。永続呼び出しの参照先がどのように切り替わるかは、[UnityEvent の参照先の付け替え](unity-events-rewiring.md)で説明しています。
