// CVR WASM port of Reimajo's PickingAvatarsUp (VRChat Udon).
//
// The original uses VRChat bone positions on remote players to grab a player
// by their torso when the local player's hand is near. CVR WASM does not
// expose remote-player bones, and you cannot move another player's origin
// from this machine. We route the behavior through CVR's explicit-message
// networking instead:
//
//   * A "hold me" command is broadcast to the target player; on receipt the
//     target moves their own LocalPlayer to the transform of this picker.
//   * Release is a separate message that stops the self-move.
//
// This is a faithful expression of the "pick another player up" idea in a
// model that respects CVR's security boundary (each client owns its own
// movement). The picker must know the target's network id — we expose a
// simple "grab nearest player within radius" helper.

using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class PlayerPicker : WasmBehaviour
{
    [Header("Settings")]
    [Tooltip("Whitelist: comma-separated user ids permitted to grab other players. Empty = anyone.")]
    public string whitelist = "";

    [Tooltip("Grab radius in metres.")]
    public float grabRadius = 1.0f;

    private const byte MSG_HOLD = 1;
    private const byte MSG_RELEASE = 2;

    // Local state for the picker client.
    private short grabbedNetworkId = -1;

    // Local state for the player being held. Populated when we receive a
    // HOLD targeted at us and cleared on RELEASE.
    private bool beingHeld;
    private Transform heldAnchor;
    private Vector3 heldAnchorLocalOffset;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    void LateUpdate()
    {
        if (beingHeld && heldAnchor != null)
        {
            Vector3 target = heldAnchor.TransformPoint(heldAnchorLocalOffset);
            LocalPlayer.CharacterController.SetVelocity(Vector3.zero);
            LocalPlayer.CharacterController.SetPosition(target, false);
            LocalPlayer.CharacterController.SignalDiscontinuity();
        }
    }

    // Wire to a CCK button / CVRPointer onclick.
    [ExternallyVisible]
    public void OnGrabClicked()
    {
        if (!IsWhitelisted()) return;

        Player target = FindNearestRemotePlayer(grabRadius);
        if (target == null) return;

        grabbedNetworkId = target.GetNetworkId();
        SendHold(grabbedNetworkId);
    }

    [ExternallyVisible]
    public void OnReleaseClicked()
    {
        if (grabbedNetworkId < 0) return;
        SendRelease(grabbedNetworkId);
        grabbedNetworkId = -1;
    }

    private Player FindNearestRemotePlayer(float radius)
    {
        // GetRemotePlayers already excludes the local player.
        Player[] all = Player.GetRemotePlayers();
        if (all == null || all.Length == 0) return null;

        Vector3 origin = transform.position;
        Player best = null;
        float bestDist = radius;
        for (int i = 0; i < all.Length; i++)
        {
            Player p = all[i];
            if (p == null) continue;
            AvatarPoint vp = p.GetViewPoint();
            if (vp == null) continue;
            float d = Vector3.Distance(origin, vp.GetPointPosition());
            if (d < bestDist) { bestDist = d; best = p; }
        }
        return best;
    }

    private void SendHold(short targetId)
    {
        using var w = new BufferWriter(16);
        w.Write(MSG_HOLD);
        w.Write(targetId);
        Networking.SendMessage(w, new short[] { targetId }, SendType.Reliable);
    }

    private void SendRelease(short targetId)
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_RELEASE);
        w.Write(targetId);
        Networking.SendMessage(w, new short[] { targetId }, SendType.Reliable);
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 3) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        if (tag != MSG_HOLD && tag != MSG_RELEASE) return;
        r.Read(out short targetId);
        Player me = LocalPlayer.PlayerObject;
        if (me == null || me.GetNetworkId() != targetId) return;

        if (tag == MSG_HOLD)
        {
            beingHeld = true;
            heldAnchor = transform;
            heldAnchorLocalOffset = Vector3.zero;
        }
        else if (tag == MSG_RELEASE)
        {
            beingHeld = false;
            heldAnchor = null;
        }
    }

    private bool IsWhitelisted()
    {
        if (string.IsNullOrEmpty(whitelist)) return true;
        Player me = LocalPlayer.PlayerObject;
        if (me == null) return false;
        // Without AccessUserIdentity, GetUserId() returns an all-zero GUID.
        string id = me.GetUserId();
        if (string.IsNullOrEmpty(id) || id == Guid.Empty.ToString()) return false;
        string[] ids = whitelist.Split(',');
        for (int i = 0; i < ids.Length; i++)
            if (ids[i].Trim() == id) return true;
        return false;
    }
}
