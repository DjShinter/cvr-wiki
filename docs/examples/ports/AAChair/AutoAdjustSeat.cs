// CVR WASM port of Kamishiro's VRChat AAChair (AutoAdjustStation).
//
// The original adjusts a VRChat station's seat position based on per-bone
// distances (foot / lower-leg / upper-leg) to fit any avatar. CVR WASM does
// not expose bones for the local player, nor VRChat-style stations or
// RequestSerialization. This port:
//   * replaces the station with a CCK CVRSeat wired via UnityEvent to
//     OnSitClicked / OnStandClicked.
//   * replaces per-bone adjustment with a linear offset derived from
//     the local player's Player.GetCurrentHeight() vs. a configured
//     reference height.
//   * replaces UdonSynced / RequestSerialization with an explicit
//     BufferWriter / BufferReader message.
//
// Wire in Unity:
//   * Put a CVRSeat on the seat GameObject, point its onEnterSeat /
//     onExitSeat UnityEvents at OnSitClicked / OnStandClicked. Both fire
//     only on the client of the player who sits down or stands up.
//   * Assign `animator`, `enterPoint` (child transform), `referenceHeight`.

using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class AutoAdjustSeat : WasmBehaviour
{
    public Animator animator;
    public Transform enterPoint;
    public Vector3 enterPointRestLocal;

    // Heights outside this window get clamped so an avatar swap can't fling
    // the seat.
    public float referenceHeight = 1.7f;
    public float minHeight = 0.5f;
    public float maxHeight = 3.0f;
    public float verticalGain = 0.25f; // metres of seat drop per metre under reference

    private const string AnimatorParam = "adjustPosition";
    private const byte MSG_SEAT = 1;

    [WasmSerialized] private Vector3 syncedLocalPosition;
    [WasmSerialized] private bool inUse;

    void Start()
    {
        if (enterPoint != null)
            enterPointRestLocal = enterPoint.localPosition;
        Networking.OnReceiveMessage += HandleMessage;
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    // Hooked from CVRSeat.onEnterSeat.
    [ExternallyVisible]
    public void OnSitClicked()
    {
        inUse = true;
        Vector3 adjusted = ComputeAdjustedLocal();
        ApplyLocal(adjusted);
        Broadcast(adjusted, inUse: true);
        if (animator != null) animator.SetBool(AnimatorParam, true);
    }

    // Hooked from CVRSeat.onExitSeat.
    [ExternallyVisible]
    public void OnStandClicked()
    {
        inUse = false;
        ApplyLocal(enterPointRestLocal);
        Broadcast(enterPointRestLocal, inUse: false);
        if (animator != null) animator.SetBool(AnimatorParam, false);
    }

    public void OnPlayerJoined(Player player)
    {
        if (!IsAuthority()) return;
        Broadcast(syncedLocalPosition, inUse);
    }

    private Vector3 ComputeAdjustedLocal()
    {
        Player me = LocalPlayer.PlayerObject;
        float h = me != null ? me.GetCurrentHeight() : referenceHeight;
        h = Mathf.Clamp(h, minHeight, maxHeight);
        float delta = (h - referenceHeight) * verticalGain;
        Vector3 baseLocal = enterPointRestLocal;
        baseLocal.y += delta;
        return baseLocal;
    }

    private void ApplyLocal(Vector3 local)
    {
        if (enterPoint != null) enterPoint.localPosition = local;
        syncedLocalPosition = local;
    }

    private void Broadcast(Vector3 local, bool inUse)
    {
        using var w = new BufferWriter(32);
        w.Write(MSG_SEAT);
        w.Write(local);
        w.Write(inUse);
        Networking.SendMessage(w, playerIds: null, SendType.Reliable);
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        if (tag != MSG_SEAT) return;
        r.Read(out Vector3 local);
        r.Read(out bool remoteInUse);
        inUse = remoteInUse;
        ApplyLocal(local);
        if (animator != null) animator.SetBool(AnimatorParam, remoteInUse);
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
}

