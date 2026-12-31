---
title: "パラメーターの書き込み"
description: "アバターの Animator パラメーターを実行時に変更する全経路（Advanced Settings メニュー、プロファイル、OSC、トリガー、パラメーターストリーム、Animator Driver、Lua、WASM）と、ほかのプレイヤーへの同期の可否、共通の規則を解説します。"
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "7685783d392e"
---

アバターの Animator パラメーターは、Advanced Settings メニューや OSC アプリ、アバターに追加した CCK コンポーネント、スクリプトなどから変更できます。ほかのプレイヤーにも変更が反映されるかどうかは、書き込み経路とパラメーター自体の設定によって決まります。アバターを使用しているプレイヤーの画面でしか値が変わらない場合や、書き込んでも変化がない場合は、このページで条件を確認できます。

## パラメーターの書き込み経路 [#who-can-change-a-parameter]

| 経路 | 必要な設定 | ほかのプレイヤーへの反映 |
| --- | --- | --- |
| Quick Menu または Main Menu の Advanced Settings メニュー | [CVR Avatar](/cck/components/cvr-avatar) の Advanced Settings リストにエントリーを追加 | あり |
| プロファイルとメニューの既定値 | 追加設定は不要です。プレイヤーがプロファイルを保存し、既定値にはメニューの各エントリーで設定した値が使われます。 | あり |
| OSC `/avatar/parameters/<name>` | アバターを使用しているプレイヤーの PC 上の OSC アプリ。[OSC](/avatars/osc/)を参照 | あり |
| [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger) | アバター上にポインターが進入するトリガー領域を設定 | あり |
| [CVR Parameter Stream](/cck/components/cvr-parameter-stream) の Output を Avatar Animator に設定 | アバター上にストリームのエントリーを設定。[パラメーターストリーム](/avatars/parameter-streams/)を参照 | あり |
| CVR Parameter Stream の Output を Sub Animator に設定 | アバター内の別の `Animator` を対象にストリームのエントリーを設定 | なし |
| アバター本体の `Animator` を対象とする [CVR Animator Driver](/cck/components/cvr-animator-driver) | アニメーションでドライバーのスロットの値を動かすように設定 | あり |
| アバターのコントローラー上の [Animator Driver](/cck/state-behaviours/animator-driver) ステートビヘイビア | ステートへの進入時と退出時のタスクを設定 | あり（アバターを使用しているプレイヤーのクライアントで実行された場合） |
| Lua の `SetParameter` | Lua スクリプト。[AvatarAPI](/lua/api/avatar-api#animator-parameters)を参照 | ローカルプレイヤー自身のアバターではあり、ほかのプレイヤーのアバターではなし |
| WASM | 現行のスクリプティング版では書き込めません。[WASM スクリプト](#wasm-scripts)を参照 | |

表の「あり」は、アバターを使用しているプレイヤーのクライアントで値が書き込まれ、Advanced Avatar Settings の同期を通じてほかのプレイヤーにも届くことを示します。同期スロットのあるパラメーターに限られ、CVR Avatar の Advanced Settings にチェックが入っていること、名前が `#` で始まらないこと、トリガーではないこと、3200 ビットの同期上限に収まることが条件です（[AAS の同期と保存](/avatars/aas-bookkeeping/)）。同期スロットのないパラメーターは、どの経路から書き込んでもアバターを使用しているプレイヤーの画面でしか変化しません。

Parameter Stream と Advanced Avatar Settings Trigger は、アバターを使用しているプレイヤーのクライアント上でのみ動作します。ゲームはほかのプレイヤーのクライアントでアバターを読み込む際に両方のコンポーネントを除去するため、Sub Animator のエントリーで動かした `Animator` は、アバターを使用しているプレイヤーの画面でしか変化しません。

Animator Driver ステートビヘイビアは、Local Only にチェックを入れない限り、ほかのプレイヤーのクライアントでも実行され、そのクライアント上のアバターのコピーだけを変更します。アニメーターの種類ごとの動作は、[同期の規則](/cck/state-behaviours/animator-driver#sync-rules)の表で確認できます。アバター本体の `Animator` を対象とする CVR Animator Driver も同様に、表示する側の各クライアントでアニメーションによってスロットの値が動くたびに、そのクライアント上のコピーのパラメーターに書き込みます。

## 共通の規則 [#rules-every-path-shares]

メニュー、プロファイル、OSC、トリガー、パラメーターストリームの Avatar Animator 出力、Animator Driver ステートビヘイビア、Lua は、ゲーム内の共通の書き込み処理を経由します。アバター本体の `Animator` を対象とする CVR Animator Driver も、アバターを使用しているプレイヤーのクライアントで実行される場合に限り、この処理を経由します。書き込みには次の規則が適用されます。

1. 名前はアバターの `Animator` にあるパラメーターと、大文字と小文字も含めて完全に一致する必要があります。コントローラーに存在しない名前への書き込みは、通知なしで破棄されます。
2. `GestureLeft` や `Grounded` などの 25 個の[コアパラメーター](/avatars/animator-parameters/)と、アニメーションカーブで制御されるパラメーターは読み取り専用です。これらへの書き込みは無視されます。
3. 値はパラメーターに設定されている型に変換されます。Float はそのまま、Int は最も近い整数に丸められます。Bool が `true` になるのは `0.5` 以上の場合で、Trigger は `0.5` 以上でセットされ、それ未満でリセットされます。
4. Float、Int、Bool への書き込みでは、ゲームが前回書き込んだ値と同じ値を指定すると処理が省略されます。[同じ値の再書き込みの省略](#repeated-values-are-skipped)を参照してください。
5. ほかのプレイヤーに値が届くのは、アバターを使用しているプレイヤーのクライアントで同期スロットのあるパラメーターに書き込んだ場合に限ります。トリガーは同期されません。

2 つのコンポーネントには、これらの規則の一部が適用されません。CVR Animator Driver では Bool スロットが `true` になるのは値が `0.5` を超えた場合に限られます。Trigger スロットでは、上記のチェックを経由せず `Animator` のトリガーを直接発火させます。発火するのはスロットの値が変化し、新しい値が `0.5` を超えている場合です。Parameter Stream の Sub Animator 出力は対象の `Animator` に直接書き込みます。Int の値は丸めずに小数部分を切り捨て、Bool が `true` になるのは `0.5` 以上の場合です。Trigger パラメーターには書き込まず、アニメーションカーブで制御されるパラメーターも書き込み対象から外れます。ほかのプレイヤーのクライアントでは CVR Animator Driver がアバターのコピーの `Animator` に直接書き込みます。Float と Int のスロットではアニメーションカーブで制御されるパラメーターだけが除外され、Bool と Trigger のスロットでは除外処理がないため、`Grounded` などのコアパラメーターやアニメーションカーブで制御される Bool も変更できます。

## 同じ値の再書き込みの省略 [#repeated-values-are-skipped]

ゲームはパラメーターごとに前回書き込んだ Float、Int、Bool の値を保持しています。同じ値を再度書き込もうとすると、`Animator` の現在値を確認せずに処理を省略します。省略された書き込みでは、ほかのプレイヤーへの同期も OSC での送信も行われません。トリガーはこの判定の対象外で、書き込むたびに発火します。

問題になるのは、ゲームの共通の書き込み処理を経由せずに `Animator` の値が変わった場合です。たとえば Lua スクリプトから Unity の `Animator` のセッターを直接呼び出す場合が該当します。その後、このページの経路から変更前の値を書き込んでも、前回と異なる値を指定するまでは処理されません。同じパラメーターに対して 2 種類の書き込み方法を混在させないようにします。ゲームがコントローラーを再構成すると、保持していた値は消去されます。[オーバーライドスロット](/avatars/override-slots-and-layers/)に座席や死亡時のアニメーションを差し替えたとき、非表示だったリモートアバターが再表示されたとき、表示する側のクライアントがリモートアバターのヒューマノイドリグを外したり戻したりするとき（Dehumanize Remote Avatars）が該当します。2026.4.0 より前は、すべての書き込みが `Animator` に反映されていました。

## メニューへの反映 [#what-the-menus-show]

Quick Menu と Main Menu の Advanced Settings の各項目には、メニュー自体からの操作、OSC、トリガー、パラメーターストリームの Avatar Animator 出力、Animator Driver ステートビヘイビア、Lua による変更が反映されます。CVR Animator Driver はメニューに変更を通知せずにパラメーターを書き換えるため、ドライバーからも書き込むパラメーターの項目には古い値が表示されることがあります。

Main Menu のアバター設定ページには、Apply Changes ボタンの横に Auto Apply Changes の切り替え項目があります（設定名は `AvatarSettingsAutoApply`、既定でオン）。オフにしてこのページで値を変更すると、ページ内のプレビューアバターだけに反映されます。プレイヤーが Apply Changes を押すと、実際のアバターとほかのプレイヤーの画面にも変更が反映されます。

## WASM スクリプト [#wasm-scripts]

現行のスクリプティング版（public-scripting、ビルド 27800895）では、WASM スクリプトからアバターのパラメーターを書き込めません。ゲームはアバタースクリプトにオーナーコンテキストもスクリプト自身が属するコンテンツも割り当てないため、アバタースクリプトから `Animator` のどのセッター（`SetFloat`、`SetInteger`、`SetBool`、`SetTrigger`、`ResetTrigger`）を呼び出しても例外が発生します。ゲームログには `WasmAccessDeniedException` と記録されますが、スクリプトには `WasmScripting.WasmRemoteException` としてゲーム側のエラーメッセージ（例：`Animator_fn_SetFloat_1 requires Self scope, the target object is ExternalContent.`）が届くため、`Exception` としてキャッチします（[スクリプト内の例外](/wasm/errors-and-debugging#exceptions-in-your-script)を参照）。ワールドスクリプトやプロップスクリプトからこれらのセッターを呼び出せるのは、スクリプトが属するワールドやプロップ内の Animator に対してのみで、どのプレイヤーのアバターにも書き込めません。書き込みには Advanced Settings のエントリーか Lua を使います。Lua もスクリプティング版でのみ動作します。ワールドスクリプトとプロップスクリプトからは値の読み取りができます。[Animator パラメーター](/avatars/animator-parameters/#scripting-view)を参照してください。

## 動作確認 [#testing]

どの書き込みが反映されたか確認するには、Settings > Implementation > OSC > Enable Verbose Logging をオンにします。ゲームは OSC で送信したすべてのアバターのパラメーターをログに記録します。実際に書き込みで値が変化した場合にのみ送信するため、省略または無視された書き込みはログに残りません（[OSC](/avatars/osc/)を参照）。ほかのプレイヤーからの見え方を確認するには、別のクライアントで同じインスタンスに参加するか、フレンドに確認を依頼します。アップロード済みのアバターを装着して確認します。Build & Test のアバターはパラメーターの値を送信せず、ほかのプレイヤーには Incompatible と表示されます。ほかのクライアント上のアバターのコピーには、同期された値だけが反映され、ローカルにとどまった値は反映されません。
