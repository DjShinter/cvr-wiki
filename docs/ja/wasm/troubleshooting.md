---
title: トラブルシューティング
description: "CVR の WASM スクリプトが動作しない場合に、よくあるビルド時と実行時の問題を症状から特定して解決する方法を説明します。"
tags: [wasm, troubleshooting]
sourceHash: "f00f3ab34b0b"
---

CVR の WASM スクリプトを書く際によく遭遇する問題について、実際に現れる症状とその原因、修正方法を説明します。Unity でのビルド時の問題、実行時にログにエラーが出る問題と出ない問題、権限、ファイルストレージ、ネットワーク通信、UnityEvent に関する問題を扱います。

バリデーターの全 ID、C# コンパイラーのエラーと ChilloutVR 固有の原因、ゲームログの保存先と検索する行については、[コンパイルエラーとデバッグ](errors-and-debugging.md)を参照してください。

## ビルド時の問題 [#build-time]

### 初回の CCK ビルドが「Installing...」で止まるのはなぜですか？ [#first-cck-build-hangs-at-installing]

初回のビルドでは、進捗バーに「Installing .NET SDK」や「Installing WASI SDK」と表示されたまま数分以上かかることがあります。初回は .NET SDK、WASI SDK、CCK WASM モジュールをローカルのアプリケーションデータフォルダー内の `ChilloutVR/CVRBuildTools/` にダウンロードするため、ある程度の待ち時間が発生します。一度完了すれば、以降のビルドではダウンロード済みのファイルが再利用されます。ダウンロードが実際に止まっている場合は、途中まで作成された `local-dotnet` または `wasi-sdk` フォルダーを削除して再ビルドします。次のビルドで再度ダウンロードされます。

### インポート済みの型で `error CS0103` が出るのはなぜですか？ [#error-cs0103-for-a-type-that-is-clearly-imported]

Unity 自体ではスクリプトのコンパイルに成功するのに、Unity の Console に `The name 'Foo' does not exist in the current context` と表示されます。CCK は、スクリプトから使用できる Unity API だけを含む CCK WASM モジュールに対して、もう一度スクリプトをコンパイルします。そのため、モジュールに含まれない型（`UnityEngine.Application` など）を使うと、この段階で失敗します。該当するコードを削除するか、使用可能な代替 API に置き換えます。使えない API は[公開されていない API](api/not-exposed.md)で確認できます。

### `error CS0104`: 'Object' is an ambiguous reference が出るのはなぜですか？ [#error-cs0104-object-is-an-ambiguous-reference]

CCK のコンパイル時には、すべてのスクリプトに `using System;` といくつかの名前空間が追加されます。そのため、単に `Object` と記述すると、`System.Object` と `UnityEngine.Object` のどちらを指すか判別できません。完全修飾名の `UnityEngine.Object` を使います。

### `error NETSDK1005`: No matching frameworks が出るのはなぜですか？ [#error-netsdk1005-no-matching-frameworks]

インストールされている .NET SDK のバージョンが、CCK で指定されたバージョン（現行の CCK では `10.0.100-preview.5.25277.114`）と一致していません。`CVRBuildTools` 内の `local-dotnet` フォルダーを削除してビルドすると、指定のバージョンが再インストールされます。

### `WasmCompilationException: Failed To Compile Wasm` が出るのはなぜですか？ [#wasmcompilationexception-failed-to-compile-wasm]

CCK のビルドに失敗すると、この例外の直前に 1 行以上の `error` 行（多くは `error CS`）が表示されます。例外メッセージには `dotnet publish` の終了コードと、警告以外のすべての出力行も含まれます。Unity の Console を上にスクロールしてエラー行を確認し、該当する箇所を修正します。よくある原因は、スクリプトで使用できないメンバーの参照、既定で無効になっているリフレクションを必要とするコード、`WasmBehaviour` に `partial` が付いていないこと（`CS0260`）です。

### リフレクションに関する警告やエラーが出るのはなぜですか？ [#reflection-warnings-or-errors]

リフレクションや「Using dynamic code」に関する `IL2026`、`IL3050`、`IL3002` が出る場合、実行時のリフレクションを必要とするコードが含まれています。既定のビルド設定ではリフレクションは無効です。スクリプトでリフレクションが必要になることはほとんどないため、該当する処理の削除を推奨します。`CCKWasmProjectDescriptor` の `enableReflection` を有効にする方法もありますが、モジュールのサイズが大幅に増えます。

## 実行時の問題（ログにエラーあり） [#runtime-an-error-in-the-log]

ゲームが呼び出しを拒否すると、ログに呼び出した API と例外の型が記録され、スクリプトにも同じメッセージの例外が渡されます（[スクリプト内での例外](errors-and-debugging.md#exceptions-in-your-script)を参照）。

### 特定の例外型を指定した `catch` が実行されない、またはコンパイルできないのはなぜですか？ [#a-catch-for-a-specific-exception-type-never-runs-or-does-not-compile]

Release ビルド（既定では Build & Test とアップロード時）では、ログに表示される型にかかわらず、ゲームがスクリプト内で発生させた例外はすべて `WasmScripting.WasmRemoteException` として渡されます。Debug ビルド（CCK のテストモード、または `CCKWasmProjectDescriptor` の Enable Debugging）では、すべての例外が別の例外に包まれてから `catch` に渡されます。型を直接指定することもできません。Unity がスクリプトをコンパイルする際に参照する CCK 側には `WasmRemoteException` が含まれず、`catch (WasmAccessDeniedException)` を使うと CCK のビルドが `CS0246` で失敗します。`Exception` を捕捉し、`e.GetBaseException().Message` でメッセージを読み取ります（[スクリプト内での例外](errors-and-debugging.md#exceptions-in-your-script)を参照）。

### `requires Self scope, the target object is ExternalContent.` が出るのはなぜですか？ [#requires-self-scope-the-target-object-is-externalcontent]

別のプレイヤーのアバターや、プロップから見たワールド内のオブジェクトなど、スクリプトが属するコンテンツの外にあるオブジェクトに書き込んでいます。別のコンテンツにあるオブジェクトの読み取りは可能ですが、書き込み先はスクリプトが属するワールド、プロップ、アバターの内部にある必要があります。対象が `None` と報告された場合は、プレハブアセットを参照しています。シーン上のインスタンスを使います。

### `requires Self owner context, this script runs as Other.` が出るのはなぜですか？ [#requires-self-owner-context-this-script-runs-as-other]

コンテンツのオーナーのクライアントでしか実行できない呼び出しです。プロップの場合は、スポーンしたプレイヤーのクライアントが該当します。`Prop.Destroy` などがその例です。呼び出す前に `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` が成立するか確認するか、スポーンしたプレイヤーにネットワークメッセージを送り、そのクライアントで呼び出します。

### アバタースクリプトで Unity API を呼び出すと、すべて例外になるのはなぜですか？ [#every-unity-call-throws-in-an-avatar-script]

CCK のテストモードやプロップでは動くスクリプトでも、アバターでは `transform.position` のようなゲッターを使うだけで「this script runs as None」というメッセージとともに例外が発生します。現行のゲームビルドではアバタースクリプトにオーナーが設定されないため、スクリプトが操作できる対象を確認する呼び出しはすべて拒否されます。スクリプト側で解消する方法はありません（[権限](permissions.md#avatar-scripts)を参照）。アバターの処理はそこで動作する呼び出し（CVR のゲッター、`Networking`、`Debug.Log`）に限るか、プロップやワールドへ移します。

### ログに `TrapException` が出るのはなぜですか？ [#trapexception-in-the-log]

計算時間の上限を超えたか、スクリプトで致命的なエラーが発生したため、ゲームが呼び出しを中断しました。コンテンツのビヘイビアーを生成している途中で中断すると、スクリプトはクラッシュしたとみなされ、その後は一切実行されません。後から発生したイベントであっても、コードの実行途中に計算時間の上限に達して中断された場合は復旧できません。ゲームは呼び出しを続けますが、そのコンテンツへの以降の呼び出しはすべて即座に失敗します。そのため、ログには毎フレーム `TrapException` が出て、コンテンツを読み込み直すまで、そのスクリプトは一つも動作しません。`OnWorldPermissionsChanged` の外まで伝播した例外も `TrapException` として記録されますが、この場合はスクリプトの実行が続きます。

負荷の高い処理は複数のフレームに分け、プレイヤーやシーン上のオブジェクトを長時間ループで処理することは避けます。計算時間の上限は、プロップとアバターでは 1 回の呼び出しにつき 50 ms、1 秒あたり約 50 ms、ワールドでは 1 回につき 200 ms、1 秒あたり約 200 ms です（[制限](limits.md#compute-budget)を参照）。

### テクスチャ、シェーダー、物理演算の API で例外が発生するのはなぜですか？ [#an-exception-from-a-texture-shader-or-physics-call]

ガードが引数を拒否しています。一辺が 16384 ピクセルまたは容量が 1 GiB を超えるテクスチャ、未初期化のテクスチャ、`_CCK`、`_AudioTexture`、`_Udon` のいずれの接頭辞も持たないグローバルなシェーダープロパティ、1000 を超える重力、有限でない数値は拒否されます。[制限](limits.md#guards)に示す範囲内で値を指定します。

### 一つのスクリプトのエラーでほかのスクリプトの `Update` が止まるのはなぜですか？ [#one-scripts-error-stops-other-scripts-update]

一つのコンテンツ内で有効になっているビヘイビアーには、`Update`（およびほかの毎フレームのイベント）が一度の処理で順に配信されます。この順序を指定することはできません（`[DefaultExecutionOrder]` は効果がありません。[実行順序](events.md#execution-order)を参照）。一つのビヘイビアーの `Update` で捕捉されなかった例外が外に伝播すると、そのフレームの処理は途中で打ち切られます。まだ呼び出されていないビヘイビアーは `Update` を受け取れず、ログには毎フレーム例外が記録されます。例外の原因を修正するか、問題のある `Update` の中で例外を捕捉します。

## 実行時の問題（ログにエラーなし） [#runtime-nothing-in-the-log]

### スクリプトが反応せず、ログも出ないのはなぜですか？ [#the-script-silently-does-nothing]

呼び出しに効果がなく、ログにも何も記録されない場合は、次の表にある原因を確認します。

| 原因 | 確認すること |
| --- | --- |
| プロップやアバターのスクリプトでワールド専用の API を呼び出しています。コンパイルは通りますが、何も起きません。 | [型リファレンス](api/types/)の該当メンバーに付いているバッジ、または[バインディング一覧](api/bindings-surface.mdx)を確認します。 |
| CCK モジュールには API が含まれていますが、ゲームでは何も処理しません（`CVR.CVRClone`）。 | [公開されていない API](api/not-exposed.md#in-the-module-but-not-callable)を確認します。 |
| ワールド専用の呼び出しからオブジェクトが返りました。そのオブジェクトは `null` ではないため null チェックを通過しますが、続けて呼び出すと失敗するか、無関係なオブジェクトに作用します。 | 呼び出す前にコンテンツの種類を確認します。戻り値では判定できません。 |
| イベントメソッドの名前が間違っているため、ゲームから呼び出されません。 | [イベント](events.md)と名前を照合します。権限のイベントは `OnWorldPermissionsChanged` です。CCK 内のコメントには旧称の `OnPermissionsResult` が残っていますが、この名前のメソッドが呼ばれることはありません。 |
| UnityEvent の呼び出し先のメソッドに `[ExternallyVisible]` が付いていません。 | [UnityEvent からスクリプトへの呼び出しが届かないのはなぜですか？](#unityevent-calls-do-not-reach-the-script)を参照します。 |
| ガードによって値が制限されています。たとえば `Light.cullingMask` からレイヤー 13 ～ 15 が除外され、影の描画距離には上限が適用されます。 | [制限](limits.md#guards)を確認します。 |
| 実行中のコンテンツのコピーでは、オーナーの判定によって処理が途中で終了しています。 | 各クライアントで `WasmUtils.GetOwnerContext()` の結果をログに出力します。 |

ワールド専用の処理は `#if CVR_SCRIPTING_CONTEXT_WORLD` で囲みます。プロップやアバターのビルド時にはそのコードが除外され、効果のない呼び出しが残りません。

### スポーンしたプレイヤーが退出するとプロップが反応しなくなるのはなぜですか？ [#a-prop-stops-responding-after-its-spawner-leaves]

プロップのオーナーは、各クライアントで複製を読み込んだ時点で固定されます。スポーンしたプレイヤーが退出したあともプロップが残っていると、残りの複製はすべて `Other` として実行されます。そのため、`Self` を条件とするコードはどのクライアントでも実行されず、`Prop.GetCurrentProp().GetSpawner()` は比較すると `null` と等しくなります。[プロップのスクリプティングガイド](prop-scripting.md#when-the-spawner-leaves)の例のように、スポーンしたプレイヤーの退出を `OnPlayerLeft` で処理し、プロップの動作を停止させます。

## 再ビルド後のシリアライズ [#serialization-after-a-rebuild]

### 公開フィールドの値が再ビルド後にリセットされるのはなぜですか？ [#public-field-reset-after-rebuild]

Unity の Inspector で設定した値が、CCK でビルドすると既定値に戻ります。フィールドが `public` でも型がサポートされていないか、独自のクラスや構造体の中にサポート対象外のフィールドがあります（`[SerializeField]` のない非公開フィールド、自動実装プロパティ、またはサポート対象外の型のフィールドが一つでもあると、型全体がシリアライズの対象から外れます）。対応する型に変更し、独自の型には `[Serializable]` と `partial` を指定してフィールドを修正します（[シリアライズ](serialization.md#your-own-classes-and-structs)を参照）。

### 非公開フィールドの値が Inspector の設定どおりにならないのはなぜですか？ [#private-field-loses-its-inspector-value]

Inspector で指定した値が反映されず、ゲーム内では非公開フィールドが既定値で初期化されます。通常の Unity と同様に `[SerializeField]` を付けると、Inspector にフィールドが表示され、その値がビルドに含まれます。`[WasmSerialized]` だけでは Inspector に表示されませんが、ビルド時にエディター内でフィールドが保持している値は保存されます。どちらの属性も、実行中にスクリプトが変更した値を保存する機能はありません。コンテンツを読み込むたびにビルド時の値に戻るため、次の訪問まで残しておくデータは[ファイルストレージ](file-storage.md)に保存します。

### 公開フィールドに意図しない値が残るのはなぜですか？ [#public-field-unexpectedly-keeps-a-value]

逆に、実行時の状態を保持するための公開フィールドに、エディターでの値が残ることもあります。公開フィールドは既定でシリアライズされるためです。そのフィールドに `[NonWasmSerialized]` を付けます。

## ワールド権限 [#world-permissions]

### 権限の確認ダイアログが表示されないのはなぜですか？ [#the-permission-prompt-never-appears]

ゲームはワールドの読み込みごとに最大 1 回だけ確認ダイアログを表示します。リクエストの内容が、そのワールドについてプレイヤーが保存済みの設定と一致する場合は表示しません。次の順に確認します。

1. ワールドスクリプトであることを確認します。プロップやアバターでは `WorldPermissions.Request` を呼び出しても何も起きません。
2. リクエストを `Start` 以降で実行します。`Awake` や、ワールドの読み込み中に呼び出される `OnWorldPermissionsChanged` からのリクエストは破棄されることがあります。
3. 同じ訪問中にほかのリクエストが行われていないことを確認します。確認ダイアログを表示するリクエストのうち、最初のものだけが有効です。
4. リクエストと完全に一致する内容でプレイヤーが回答済みでないか確認します。ダイアログをもう一度テストするには、ワールドのデータフォルダー内の `WasmPermissions.json` を削除します（保存先は[ワールド権限](world-permissions.md#testing)を参照）。
5. `Request` で例外が発生していないことを確認します。`HttpAllowedDomains` に `https://` で始まらないドメインがあると、`only https protocol is allowed in http api` という例外が発生します。

### 訪問するたびに確認ダイアログが表示されるのはなぜですか？ [#the-prompt-appears-on-every-visit]

プレイヤーが保存した回答とリクエストが異なるため、訪問するたびに確認が行われます。プレイヤーがいずれかの項目を無効にしたか、`FileStorageStorageLimit` にスライダーの選択肢にない値を指定したために、保存される値がリクエストと一致しない状態です。64 KB、1 MB、4 MB など、スライダーで選択できる値をリクエストします。一度だけ確認する方法は[ワールド権限](world-permissions.md#asking)を参照してください。

### `OnWorldPermissionsChanged` が発火しないのはなぜですか？ [#onworldpermissionschanged-never-fires]

メソッド名が間違っている（正しくは `OnWorldPermissionsChanged`）か、プロップやほかのプレイヤーのアバターのコピーで実行している可能性があります。アバターを使用しているプレイヤーのクライアント上のコピーにはワールドのイベントが配信されます（[ワールド権限](world-permissions.md#props-and-avatars)を参照）。プレイヤーが確認ダイアログで Ignore を押した場合にも発火しません。`void OnWorldPermissionsChanged()` と `void OnWorldPermissionsChanged(WorldPermissions granted)` はどちらも使用でき、private でも public でも構いません。リクエストをしていなくても、ワールドの読み込み中に一度呼び出されます。パラメーターを省くか、`WorldPermissions` 型の一つだけを指定します。ほかの型のパラメーターを指定してもビルドは成功しますが、イベントが届くたびに無効なキャストで呼び出しが失敗します。

### `Player.GetUserId()` が `00000000-0000-0000-0000-000000000000` を返すのはなぜですか？ [#playergetuserid-returns-00000000-0000-0000-0000-000000000000]

プレイヤーがこのワールドで User Identity を許可していないか、プレイヤーが Apply を押した直後の `OnWorldPermissionsChanged` 内で読み取っています。この呼び出し中はまだ変更前の選択内容に従った値が返ります。次のフレームで読み取ります。

## ファイルストレージ [#file-storage]

### `FileStorage` の呼び出しで例外が発生するか、何も起きないのはなぜですか？ [#filestorage-calls-throw-or-do-nothing]

プロップやアバターでは呼び出しても処理されず、エラーを出さずに空の値が返ります。ワールドでは、プレイヤーが File Storage を許可するまで「File Storage API is currently not permitted.」という例外が発生します。

保存処理をワールドスクリプトに移し、どのクライアントが保存するかもそこで決めます。ワールドスクリプトの `Start` で `WorldPermissions.Request(...)` を呼び出し、`OnWorldPermissionsChanged` で `FileStorageApiAllowed` が許可されたことを確認してから `FileStorage` を使用します。

### 初回の保存で `ArgumentNullException` が発生するのはなぜですか？ [#the-first-save-throws-argumentnullexception]

プレイヤーが File Storage を許可していても、まだ存在しないファイルへ書き込むと `ArgumentNullException` が発生します。存在しないファイル名を `ReadFile`、`GetFileSize`、`DeleteFile` に指定しても同様です。現行のゲームビルドでは、Read User Files（`FileStorageReadRawFiles`）も許可されていない場合にこの問題が起きます。両方の権限をリクエストし、読み込み前に `FileExists` でファイルの有無を確認します。CCK 4.0.3-Preview.2-WASM にはゲームより新しいファイルストレージの実装が含まれるため、エディター内の CCK テストモードではこの問題は発生しません。すべての違いは[ファイルストレージ](file-storage.md#differences-in-the-current-game-build)で確認できます。

### しばらくすると保存できなくなるのはなぜですか？ [#saves-stop-working-after-a-while]

書き込み時に「The directory size limit was reach...」または「The max file limit was reached...」という例外が発生します。書き込むとワールドの保存ファイル、そのヘッダー、ゲームのインデックスファイルの合計がプレイヤーの設定した容量上限を超えるか、そのワールドにすでに 1000 個のファイルがあります。不要になったファイルを少ないデータで上書きし、新しいファイルを作る代わりにファイル名を再利用します（上書きでは容量の差分だけが計上され、現行のゲームビルドでは `DeleteFile` で保存済みファイルを削除できません）。データのサイズを小さく保つか、`WorldPermissions.Request` で容量上限の引き上げをリクエストする方法もあります。プレイヤーがワールドの Permissions ページで容量上限を引き下げた可能性もあります。

### 保存したファイルが見つからなくなるのはなぜですか？ [#a-saved-file-cannot-be-found-again]

ファイル名に ASCII 以外の文字が含まれていると、現行のゲームビルドでは保存できても再度検索できません。また、二つのファイル名の違いが Windows のファイル名に使えない文字（`/` など）だけの場合、それらの文字が除去されて同じファイルになります。ファイル名は短くし、ASCII 文字だけを使います。

## ネットワーク通信 [#networking]

### `Networking.SendMessage` でエラーが出ず、メッセージも届かないのはなぜですか？ [#networkingsendmessage-silently-fails]

メッセージを送信してもほかのクライアントに届かない場合、ペイロードが 8113 バイトを超えているか、キューが 256 KB を超えている可能性があります。どちらの場合も `Networking.WillMessageBeDropped(size)` が true を返します（サイズの計測には `BufferWriter.Position` を使い、`Length` は使いません）。バースト上限に達して送信待ちになっている可能性もあり、これは `Networking.NetworkCloggedPercentage()` で確認できます。`playerIds` の ID が退出済みのプレイヤーかローカルプレイヤーのものだけである可能性もあります。送信元のクライアントでもメッセージを受信するには `loopback: true` が必要です。また、メッセージが届いた時点で、受信側のクライアントでまだコンテンツのコピーが読み込まれていなかった可能性もあります。

原因に応じて、ペイロードを分割する、送信頻度を下げる、プレイヤー一覧を取得し直す、後から読み込まれたコピーから状態をリクエストするなどの方法で対処します。詳細な仕様は[ネットワーク通信](networking.md)で確認できます。

### アバターから送ったメッセージが届かないのはなぜですか？ [#messages-from-an-avatar-never-arrive]

現行のゲームビルドでは、アバターを使用しているプレイヤーのクライアント上のコピーにほかのコピーとは異なるネットワークアドレスが割り当てられるため、互いにメッセージをやり取りできません。ネットワーク通信を行う処理は、アバターからスポーンするプロップに移します。原因の詳細は[ネットワーク通信](networking.md#avatar-scripts)で確認できます。

### ハンドラーが意図しないクライアントで実行されるのはなぜですか？ [#handlers-run-on-the-wrong-client]

一つのクライアントだけで実行するはずの処理が、全クライアントで実行されたり、どのクライアントでも実行されなかったりします。すべてのクライアントが同じスクリプトを実行するため、どのクライアントが更新権限を持つかはスクリプトで決める必要があります。`Networking.GetInstanceOwner() == LocalPlayer.PlayerObject` を実行条件にすると、処理はどのクライアントでも実行されません。現行のゲームビルドでは `GetInstanceOwner()` が実在するプレイヤーを指さないオブジェクトを返すため、すべてのクライアントで比較結果が false になります。

更新権限を持つプレイヤーはスクリプトで選びます。各クライアントで `Player.GetAllPlayers()` の結果からネットワーク ID が最も小さいプレイヤーを選ぶと、どのクライアントでも同じ結果になります。選ばれたプレイヤーが `LocalPlayer.PlayerObject` と一致しない場合は、そこで処理を終了します。受信時には、そのプレイヤーから届いた状態だけを受け入れます。判定用のヘルパーと参加・退出時の処理は[ネットワーク通信](networking.md#authority-patterns)にあります。プロップでは `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` を実行条件として、スポーンしたプレイヤーに更新権限を持たせます。

## UnityEvent [#unityevents]

### UnityEvent からスクリプトへの呼び出しが届かないのはなぜですか？ [#unityevent-calls-do-not-reach-the-script]

Button のイベントが発火してもスクリプト内のメソッドが実行されない場合は、次の表にある原因を確認します。

| 原因 | 対処方法 |
| --- | --- |
| メソッドに `[ExternallyVisible]` が付いていません。 | 属性を付けます。この属性がなくてもビルド時に参照先は付け替えられますが、スクリプト側でメソッドが見つかりません。 |
| メソッドが `public` ではありません。 | public に変更します。 |
| メソッドのパラメーターが二つ以上あります。永続呼び出しで渡せる引数は 0 個か 1 個です。 | `int`、`float`、`string`、`bool`、`Object` のいずれか一つの引数を受け取るか、引数なしにします。 |
| ビルド時に参照先が付け替えられていません。 | CCK で再ビルドし、Console の `[RewireUnityEvents]` 行に呼び出し先が記録されているか確認します。 |

参照先の付け替えと Console に出力される行の意味は、[UnityEvent の参照先の付け替え](unity-events-rewiring.md)で説明しています。

## 問題の報告 [#asking-for-help]

問題を報告する際は、CCK と Unity のバージョン、`CCKWasmProjectDescriptor` で変更した設定、Unity の Console（ビルド時の問題）または `Player.log`（実行時の問題）から該当するエラー行を原文のまま添えます。ログの保存先は[コンパイルエラーとデバッグ](errors-and-debugging.md#where-the-log-is)を参照してください。問題が再現する最小限のスクリプトがあると原因を調べやすくなります。できれば[サンプル](/wasm/examples/)のいずれかとの差分も添えます。

## 関連ページ [#related]

[権限](permissions.md)ではスクリプトが操作できる対象、[ワールド権限](world-permissions.md)では確認ダイアログとその回答、[ファイルストレージ](file-storage.md)では保存機能の注意点、[UnityEvent の参照先の付け替え](unity-events-rewiring.md)では永続呼び出しがスクリプトに届く仕組みを説明しています。
