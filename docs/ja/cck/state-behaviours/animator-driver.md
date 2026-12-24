---
title: "Animator Driver（ステートビヘイビア）"
description: "Animator のステートの開始時と終了時にパラメーターを設定、コピー、乱数生成、計算するステートビヘイビアです。"
tags: [cck, animator, state-behaviours, parameters]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "3bb7542b04a7"
---

ステートビヘイビアの Animator Driver は、ステートの開始時と終了時に、それぞれのパラメータータスクリストを実行します。各タスクは、定数、別のパラメーター、乱数、簡単な計算のいずれかから値を求め、一つのパラメーターに書き込みます。カウンター、ランダムな待機モーション、メニューの処理など、ステートの切り替わりごとに一度だけ実行する処理に使います。

ゲームオブジェクトに追加する [CVR Animator Driver](/cck/components/cvr-animator-driver) は、アニメーションで変化する浮動小数点スロットの値を毎フレーム別の Animator にコピーします。このステートビヘイビアは Animator のステートに追加します。

## フィールド [#fields]

| 名前 | 型 | 既定値 | 説明 |
| --- | --- | --- | --- |
| `EnterTasks` | `List<AnimatorDriverTask>` | 空 | `OnStateEnter` でリスト順に実行するタスクです。On Enter Tasks と表示されます。 |
| `ExitTasks` | `List<AnimatorDriverTask>` | 空 | `OnStateExit` でリスト順に実行するタスクです。On Exit Tasks と表示されます。 |
| `localOnly` | `bool` | `false` | リモートアバターと、ローカルプレイヤーがスポーンしたプロップ以外のプロップではタスクを省略します。[同期のルール](#sync-rules)を参照してください。 |

Inspector では各タスクを `Counter = Counter + 1` のような数式で表示します。補助メニューでは、個別のタスクやリスト全体を開始時と終了時のリスト間で移動できます。プレイモードではドライバーを編集できません。

## タスクのフィールド [#task-fields]

各エントリーの型は `ABI.CCK.Components.AnimatorDriverTask` です。

| 名前 | 型 | 既定値 | 説明 |
| --- | --- | --- | --- |
| `targetType` | `ParameterType` | `None` | 書き込み先パラメーターの型です。`None`、`Float`、`Int`、`Bool`、`Trigger` のいずれかで、パラメーターを選ぶとエディターがコントローラーから設定します。 |
| `targetName` | `string` | 空 | 書き込み先のパラメーター名です。 |
| `op` | `Operator` | `Set` | 演算子です。下の表を参照してください。 |
| `aType`、`bType`、`cType` | `SourceType` | `Static` | 各オペランドの取得元です。`Static`、`Parameter`、`Random` のいずれかを指定します。 |
| `aValue`、`bValue`、`cValue` | `float` | `0` | `Static` の定数、または `Random` の下限です。 |
| `aMax`、`bMax`、`cMax` | `float` | `1` | `Random` の上限です。 |
| `aParamType`、`bParamType`、`cParamType` | `ParameterType` | `None` | `Parameter` の参照元パラメーターの型です。 |
| `aName`、`bName`、`cName` | `string` | 空 | `Parameter` の参照元パラメーター名です。 |

`Random` のオペランドは浮動小数点の `Random.Range(min, max)` で求めます。`Parameter` の場合、Bool は `1` または `0` として読み取り、Int は `GetInteger`、Float は `GetFloat` で取得します。参照元が Trigger または `None` なら `0` になります。

## 演算子 [#operators]

オペランド A は常に読み取ります。B は `Set`、`IPart`、`FPart` 以外で、C は `Conditional` だけで読み取ります。結果は書き込むまですべて浮動小数点値です。

| 演算子 | 結果 |
| --- | --- |
| `Set` | A |
| `Addition`、`Subtraction`、`Multiplication`、`Division` | `A + B`、`A - B`、`A * B`、`A / B` |
| `Modulo` | A % B（C# の浮動小数点の剰余。符号は A と同じです。） |
| `Power` | A の B 乗 |
| `Log` | B を底とする A の対数 |
| `Equal`、`NotEqual` | `Mathf.Approximately` で比較し、`1` または `0` |
| `LessThan`、`LessEqual`、`MoreThan`、`MoreEqual` | `1` または `0` |
| `IPart` | A 以下の最大の整数 |
| `FPart` | A から A 以下の最大の整数を引いた値 |
| `LogicalAnd`、`LogicalOr` | `0.5` 以上を真とみなし、`1` または `0` |
| `BitwiseAnd`、`BitwiseOr`、`BitwiseXor` | A と B の小数部分を切り捨てて `int` に変換し、ビット演算した値 |
| `LeftShift`、`RightShift` | A の小数部分を切り捨てて `int` に変換し、B の分だけビットシフトした値 |
| `RotateLeft`、`RotateRight` | A の小数部分を切り捨てて `int` に変換し、B を 32 で割った余りの分だけビット回転した値 |
| `Conditional` | A が `0.5` 以上なら B、それ以外なら C |

ゲームビルドでは二つの演算子のつづりが `LessThen`、`MoreThen` になっています。演算子は数値で保存されるため、コントローラーの動作には影響しません。

書き込み先が Bool の場合は結果が `0.5` 以上なら真になります。Int には `Mathf.RoundToInt` で丸めた値を書き込み、Trigger は結果が `0.5` 以上の場合のみ発火します。

## ステートの開始と終了 [#enter-and-exit]

ステートが始まると開始時の全タスクが順に実行されます。その後はステートが終わるまで何もせず、終了時に終了用の全タスクを順に実行します。パラメーターを読むのはタスクの実行時なので、先のタスクが直接 Animator に書き込んだ値は、同じリストの後続タスクで読み取れます。Unity のプレイモードで CCK を使って動作させた場合は、同期のルールを適用せず、Animator に直接書き込みます。

## 同期のルール [#sync-rules]

初回の実行時に、追加先の Animator の種類を判定します（[ステートビヘイビア](/cck/state-behaviours/)を参照）。タスクを実行する条件と結果の書き込み先は、どちらもその種類で決まります。

| Animator | 実行条件 | 書き込み先 |
| --- | --- | --- |
| ローカルアバターのメイン Animator | 常時 | メニューと同じ `PlayerSetup.ChangeAnimatorParam` を使います。同期対象のパラメーターは通常どおりほかのプレイヤーに送られ、読み取り専用のパラメーターは無視されます。 |
| リモートアバターのメイン Animator | Local Only がオフの場合のみ | リモートコピーの Animator マネージャーを使います。変更はそのクライアント内にとどまります。 |
| プロップの Animator（スポーンしたプレイヤーのクライアント） | 常時 | [CVR Spawnable](/cck/components/cvr-spawnable) に同名の同期値があれば、その値を設定し、ほかのクライアントに同期します。それ以外は Animator に直接書き込みます。 |
| プロップの Animator（ほかのプレイヤーのクライアント） | Local Only がオフの場合のみ | Animator に直接書き込みます。変更はそのクライアント内にとどまります。 |
| ワールドの Animator とアバターのサブ Animator | 常時。Local Only は無視されます。 | 各クライアントの Animator に直接書き込みます。 |

同期対象のパラメーターに書き込む場合は Local Only をオンにします。オーナーが値を一度だけ計算し、ほかのクライアントは同期で受け取るため、書き込みが競合しません。アバターのローカル専用の `#` パラメーターなど、各クライアントで別々に計算する場合はオフにします。乱数はタスクを実行する各クライアントで個別に生成されるため、全プレイヤーで同じ乱数を使うにはオーナーが生成して同期パラメーターに書き込みます。

アバターのサブ Animator は「その他」に分類されます。サブ Animator のドライバーは Local Only に関係なく全クライアントで動作し、アバターのパラメーター同期を経由しません。

## アバター、プロップ、ワールドでの対応 [#avatars-props-and-worlds]

| コンテンツ | 動作 |
| --- | --- |
| アバター | メイン Animator で動作し、装着者の書き込みは通常どおり同期します。ほかのプレイヤーに値が届く仕組みは[パラメーターの書き込み](/avatars/parameter-setters)を参照してください。 |
| プロップ | スポーンしたプレイヤーがパラメーター名で同期値を変更します。ほかのプレイヤー側では Local Only がオフの場合に限って動作し、書き込みはそのクライアント内にとどまります。 |
| ワールド | 全クライアントで実行されます。ドライバー自体は同期しないため、全クライアントですでに一致している値を入力に使います。 |

## 関連ページ [#related]

同じ型は Lua からも利用できます。[CCK バインディング](/lua/api/bindings-cck)を参照してください。
