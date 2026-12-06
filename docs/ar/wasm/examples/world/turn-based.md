---
title: لعبة بالأدوار
description: لعبة إكس أو بين لاعبَين داخل العالم، يتولّى فيها اللاعب صاحب أصغر معرّف شبكة التحقّق من كل حركة وبثّ حالة اللوحة.
tags: [wasm, examples, world, game, turn-based, networking]
source: docs/examples/world/TurnBasedGame.cs
sourceHash: "40b644388889"
---

تُلعَب إكس أو على لوحة من 3×3 خانات، ويحدّد ترتيب معرّفات الشبكة من يلعب بالرمزين X وO، إذ يُسندان إلى صاحبَي أصغر معرّفَين على الترتيب. ويتولّى صاحب أصغر معرّف سلطة التحكّم ويتحقّق من كل حركة، أي إنّ X يتولّاها ما دام في الجلسة. وعند نقر خانة، يرسل عميل اللاعب رسالة `MSG_MOVE` إلى صاحب سلطة التحكّم، فينفّذ الحركة إن كانت مسموحة ويبثّ الحالة الجديدة للجميع. ويقدّم النص البرمجي مثالًا صغيرًا ومتكاملًا على اللعب بالأدوار تحت سلطة لاعب واحد، ويكتفي باستدعاءات تتوفّر أيضًا للعناصر القابلة للاستدعاء، مع أن العالم هو المكان المناسب للوحة لعب مشتركة.

## إعداد المشهد [#scene-setup]

يضمّ مكوّن Canvas في العالم شبكة أزرار من 3×3 خانات، ويستدعي حدث `onClick` لكل زرّ الدالة `OnCellClicked(int)` في مكوّن `TurnBasedGame` مع وسيط ثابت من نوع int. تبدأ قيم الوسيط من `0` للخانة العلوية اليسرى وتنتهي عند `8` للخانة السفلية اليمنى، وتعيد عملية البناء ربط الحدث بالدالة `TriggerScriptEventInt`.

تحتوي كل خانة على كائن فرعي يحمل مكوّن `TextMeshProUGUI`، وتُدرج مراجع هذه المكوّنات في مصفوفة `cellLabels[]` بالترتيب من 0 إلى 8. ويعرض `statusLabel` (TMP) رسائل الدور والفوز، بينما يرتبط زرّ «إعادة الضبط» بالدالة `OnResetClicked`. وتُعرَّف كلتا الدالتين المرتبطتين بالأزرار باستخدام `public` وتحملان السمة `[ExternallyVisible]`.

## بروتوكول الرسائل [#message-protocol]

```text
MSG_MOVE  = 1   [1 byte tag][4 bytes cellIdx]
MSG_STATE = 2   [1 byte tag][9 bytes board][1 byte currentTurn][1 byte winner]
MSG_RESET = 3   [1 byte tag]
```

تُرسل جميع الرسائل باستخدام `SendType.Reliable`. ويُوجّه العملاء حركات اللاعبين الآخرين وطلبات إعادة الضبط الصادرة منهم إلى صاحب سلطة التحكّم وحده (`new short[] { owner.GetNetworkId() }`، إذ يُسند إلى `owner` اللاعب الذي تُرجعه `GetAuthority()`)، فيما يبثّ صاحب السلطة لقطات الحالة إلى الجميع (`playerIds: null`). ويكتب النص البرمجي كل رسالة باستخدام `BufferWriter` ويقرأها باستخدام `BufferReader`.

## حلقة معالجة الحركات لدى صاحب سلطة التحكّم [#the-authority-loop]

```mermaid
sequenceDiagram
  participant P as Player who is not the authority
  participant O as Authority (lowest network id)
  participant A as All players
  P->>O: clicks a cell, MSG_MOVE
  Note over O: Validate: correct turn, empty cell, no winner yet
  O->>A: apply, then broadcast MSG_STATE
  Note over O: The authority's own click is applied directly, then MSG_STATE goes out
```

لا تتغيّر اللوحة المحلية بمجرّد النقر على خانة، إذ يحدّث صاحب سلطة التحكّم اللوحة، ولا يحدّثها سائر العملاء إلا عند وصول رسالة `MSG_STATE` منه. وبذلك تظلّ حالة اللعبة متّسقة حتى إذا تأخّر عرض اللوحة لدى لاعب آخر بمقدار إطار واحد.

## ملاحظات على التصميم [#design-notes]

ينفرد صاحب سلطة التحكّم بتعديل الحالة المشتركة. ولأن `Networking.GetInstanceOwner()` في النسخة الحالية من اللعبة تنفيذ صوري لا يُرجع لاعبًا فعليًا، يستدعي كل عميل الدالة `GetAuthority()` لاختيار اللاعب صاحب أصغر معرّف شبكة من قائمة `Player.GetAllPlayers()`. ويختار جميع العملاء اللاعب نفسه لأن الخادم يعيّن المعرّفات ويعرضها لهم بالقيم نفسها. ويقتصر استدعاء دالّتَي تعديل اللوحة (`ApplyMove` و`ResetLocal`) على فروع الشيفرة التي يتحقّق فيها الشرط `IsAuthority()` أو معالجات الرسائل التي يتلقّاها صاحب السلطة. أما التعديل المباشر لمصفوفة اللوحة، فلا تُجريه `OnCellClicked` على `board[]` إلا حين ينقر صاحب السلطة نفسه، ويظلّ هذا المسار مخصّصًا لنقراته وحدها.

يلزم التحقّق من هوية مرسِل كل رسالة واردة، حتى لا يستطيع عميل آخر تزوير رسالة `MSG_STATE` وتغيير اللوحة. ولهذا تُرفض الرسالة إذا لم يكن مرسِلها هو اللاعب الذي تُرجعه `GetAuthority()`. وعند تلقّي `MSG_MOVE`، يُحدَّد الرمز (X أو O) بالرجوع إلى كائن Player الذي يمثّل المرسِل، من غير الاعتماد على أي قيمة يدّعيها العميل.

يُرسل صاحب سلطة التحكّم `MSG_STATE` مرة واحدة عند كل حركة مسموحة عوضًا عن إرسالها في كل إطار، فلا يتجاوز المعدّل بضع رسائل في الدقيقة حين يلعب الاثنان بوتيرة معتادة. ويبثّ صاحب السلطة الحالة أيضًا عند معالجة `OnPlayerJoined` كي تصل فورًا إلى من ينضمّ متأخرًا. وعند مغادرة لاعب، يمرّر معالج `OnPlayerLeft` اللاعب المغادر إلى `IsAuthority(player)` لاستبعاده من الاختيار، إذ قد يظلّ في القائمة أثناء معالجة الحدث. فإذا كان المغادر صاحب السلطة، تولّاها صاحب أصغر معرّف شبكة بين الباقين وأعاد بثّ حالة اللوحة فورًا. وتُرسل الحركات باستخدام `SendType.Reliable` عوضًا عن `SendType.Unreliable`، لأن فقدان رسالة حركة يعني ضياع الدور وإحباط اللاعب.

تُعالَج الحركات المتزامنة حسب ترتيب وصولها لدى صاحب سلطة التحكّم، من دون الرجوع إلى طوابعها الزمنية، ويُتحقّق من كل حركة متأخّرة وفق حالة اللوحة عند وصولها. وبما أنّ ترتيب اللاعبين في قائمة `Player.GetAllPlayers()` يختلف من عميل إلى آخر، فإن إسناد الرمزين يتبع ترتيب معرّفات الشبكة الذي تحدّده `BindPlayers()`، وتُستدعى الدالة مجددًا عند `OnPlayerJoined` و`OnPlayerLeft`.

تتيح السمة `[WasmSerialized]` على مصفوفة اللوحة نقل حالة الاختبار من لوحة Inspector إلى بيئة التشغيل.

## أداة التحقّق [#validator]

يُفحص محتوى الملف `TurnBasedGame.cs` بلصقه في [أداة التحقّق](../../validator.mdx) واختيار سياق **World**. ويتضمّن النص البرمجي تعريف حدثَي اللعبة `OnPlayerJoined` و`OnPlayerLeft`.

## توسيع المثال [#extending-it]

| الإضافة | الفكرة |
| --- | --- |
| أكثر من 2 من اللاعبين | استخدم `Queue<Player>` لإنشاء طابور انتظار في الردهة، وأسنِد إلى المتفرّجين دورَي X أو O كلما شغر أحدهما. |
| إعادة المباراة | بعد الفوز، أظهر زرّ «العب مجددًا» ليرسل `MSG_RESET`. |
| عرض اللوحة للمتفرّجين | اعرض اللوحة لغير المشاركين للقراءة فقط. تُرجع `MyMarker` القيمة 0، ولا أثر لنقراتهم. |
| التعامل مع انقطاع الاتصال | إذا غادر X أثناء المباراة، فأسنِد دوره إلى اللاعب التالي في الطابور وابثّ الحالة. |
| مؤقّت الحركة | اجعل صاحب سلطة التحكّم يضبط مؤقّتًا مدّته 30 ثانية لكل دور. يخسر اللاعب الذي عليه الدور إذا لم يتحرّك في الوقت المحدّد. |

## الشيفرة المصدرية الكاملة [#full-source]

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class TurnBasedGame : WasmBehaviour
{
    public TextMeshProUGUI[] cellLabels = new TextMeshProUGUI[9];
    public TextMeshProUGUI statusLabel;

    [WasmSerialized] private byte[] board = new byte[9];
    [WasmSerialized] private byte currentTurn = 1;
    [WasmSerialized] private byte winner;

    private Player _playerX;
    private Player _playerO;

    private const byte MSG_MOVE  = 1;
    private const byte MSG_STATE = 2;
    private const byte MSG_RESET = 3;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        BindPlayers();
        RefreshCells();
        RefreshStatus();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    public void OnPlayerJoined(Player player) { BindPlayers(); if (IsAuthority()) BroadcastState(); }
    public void OnPlayerLeft(Player player)
    {
        BindPlayers(player);
        RefreshStatus();
        if (IsAuthority(player)) BroadcastState(); // the next authority takes over
    }

    // Bind each cell's Button.onClick here with a static int argument 0..8.
    [ExternallyVisible]
    public void OnCellClicked(int idx)
    {
        if (winner != 0) return;
        if (idx < 0 || idx >= 9 || board[idx] != 0) return;

        byte me = MyMarker();
        if (me == 0 || me != currentTurn) return;

        if (IsAuthority())
        {
            ApplyMove(idx, me);
            BroadcastState();
        }
        else
        {
            SendMove(idx);
        }
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        if (!IsAuthority()) { SendReset(); return; }
        ResetLocal();
        BroadcastState();
    }

    // --- logic ---

    private void ApplyMove(int idx, byte marker)
    {
        if (idx < 0 || idx >= 9 || board[idx] != 0 || marker == 0) return;
        board[idx] = marker;
        byte w = CheckWinner();
        if (w != 0) { winner = w; }
        else { currentTurn = (byte)(3 - marker); }
        RefreshCells();
        RefreshStatus();
    }

    private void ResetLocal()
    {
        for (int i = 0; i < 9; i++) board[i] = 0;
        currentTurn = 1; winner = 0;
        RefreshCells(); RefreshStatus();
    }

    private byte CheckWinner()
    {
        int[,] lines = new int[,] { {0,1,2},{3,4,5},{6,7,8},{0,3,6},{1,4,7},{2,5,8},{0,4,8},{2,4,6} };
        for (int i = 0; i < lines.GetLength(0); i++)
        {
            byte a = board[lines[i, 0]], b = board[lines[i, 1]], c = board[lines[i, 2]];
            if (a != 0 && a == b && b == c) return a;
        }
        return 0;
    }

    // --- networking ---

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        switch (tag)
        {
            case MSG_MOVE:
                r.Read(out int moveIdx);
                if (!IsAuthority()) return;
                if (sender == null) return;
                byte marker = (sender == _playerX) ? (byte)1 : (sender == _playerO ? (byte)2 : (byte)0);
                if (marker != currentTurn || winner != 0) return;
                ApplyMove(moveIdx, marker);
                BroadcastState();
                break;

            case MSG_STATE:
                if (IsAuthority()) return;
                Player owner = GetAuthority();
                if (owner == null || sender == null || sender != owner) return;
                for (int i = 0; i < 9; i++) { r.Read(out byte v); board[i] = v; }
                r.Read(out byte turnByte);
                r.Read(out byte winByte);
                currentTurn = turnByte; winner = winByte;
                RefreshCells(); RefreshStatus();
                break;

            case MSG_RESET:
                if (!IsAuthority()) return;
                if (sender != _playerX && sender != _playerO) return;
                ResetLocal();
                BroadcastState();
                break;
        }
    }

    private void SendMove(int idx)
    {
        Player owner = GetAuthority();
        if (owner == null) return;
        using var w = new BufferWriter(8);
        w.Write(MSG_MOVE);
        w.Write(idx);
        Networking.SendMessage(w,
            new short[] { owner.GetNetworkId() }, SendType.Reliable);
    }

    private void SendReset()
    {
        Player owner = GetAuthority();
        if (owner == null) return;
        using var w = new BufferWriter(4);
        w.Write(MSG_RESET);
        Networking.SendMessage(w,
            new short[] { owner.GetNetworkId() }, SendType.Reliable);
    }

    private void BroadcastState()
    {
        using var w = new BufferWriter(20);
        w.Write(MSG_STATE);
        for (int i = 0; i < 9; i++) w.Write(board[i]);
        w.Write(currentTurn);
        w.Write(winner);
        Networking.SendMessage(w, null, SendType.Reliable);
    }

    // --- players ---

    // X and O are the two players with the lowest network ids, so every client agrees.
    // GetAllPlayers lists players in a different order on each client.
    private void BindPlayers(Player ignore = null)
    {
        _playerX = null; _playerO = null;
        foreach (Player p in Player.GetAllPlayers())
        {
            if (p == null || p == ignore) continue;
            short id = p.GetNetworkId();
            if (_playerX == null || id < _playerX.GetNetworkId()) { _playerO = _playerX; _playerX = p; }
            else if (_playerO == null || id < _playerO.GetNetworkId()) _playerO = p;
        }
    }

    private byte MyMarker()
    {
        Player me = LocalPlayer.PlayerObject;
        if (me == null) return 0;
        if (_playerX == me) return 1;
        if (_playerO == me) return 2;
        return 0;
    }

    // Networking.GetInstanceOwner() returns no player in the current game build, so every
    // client picks the same authority itself: the player with the lowest network id.
    // Pass the player who is leaving as ignore, because they can still be listed in OnPlayerLeft.
    private static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
        {
            if (p == null || p == ignore) continue;
            if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
        }
        return best;
    }

    private static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore);
        Player me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }

    // --- UI ---

    private void RefreshCells()
    {
        if (cellLabels == null) return;
        for (int i = 0; i < 9 && i < cellLabels.Length; i++)
        {
            if (cellLabels[i] == null) continue;
            cellLabels[i].text = board[i] == 1 ? "X" : board[i] == 2 ? "O" : "";
        }
    }

    private void RefreshStatus()
    {
        if (statusLabel == null) return;
        if (winner == 1) { statusLabel.text = "X wins!"; return; }
        if (winner == 2) { statusLabel.text = "O wins!"; return; }
        bool full = true;
        for (int i = 0; i < 9; i++) if (board[i] == 0) { full = false; break; }
        if (full) { statusLabel.text = "Draw."; return; }
        statusLabel.text = currentTurn == 1 ? "X's turn" : "O's turn";
    }
}
```

## صفحات ذات صلة [#related]

تشرح صفحة [الاتصال عبر الشبكة](../../networking.md) طريقة إسناد سلطة التحكّم إلى اللاعب صاحب أصغر معرّف شبكة، ويورد قسم [أحداث الشبكة](../../events.md#networking-events) الحدثين `OnPlayerJoined` و`OnPlayerLeft`. ويقدّم [المثال 06، عدّاد متزامن عبر الشبكة](../06-networked-counter.md) نموذجًا أبسط يزامن قيمة واحدة.
