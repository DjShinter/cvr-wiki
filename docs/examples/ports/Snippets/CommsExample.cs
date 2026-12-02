// CVR WASM port of VRChat's UdonSharp cross-behaviour communication
// example. Replaces four Udon idioms:
//
//   * GetProgramVariable / SetProgramVariable  →  direct field access
//   * SendCustomEvent("MethodName")            →  direct method call
//   * SendCustomNetworkEvent(All,   "...")     →  Networking.SendMessage(..., loopback: true)
//   * SendCustomNetworkEvent(Owner, "...")     →  Networking.SendMessage(..., new short[]{ owner.GetNetworkId() })
//
// Both behaviours below live in the same WASM module, so calling across
// them is a plain C# method call — no string dispatch, no reflection.

using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class CommsExample : WasmBehaviour
{
    public AnotherExample other;

    private const byte MSG_NETWORK_EVENT_STUFF = 1;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;

        if (other != null && other.publicBoolean)
            other.RunMethod();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    // Hooked from a CVRInteractable MethodCall operation.
    [ExternallyVisible]
    public void OnInteracted()
    {
        DoStuff();
    }

    public void DoStuff()
    {
        using var w = new BufferWriter(4);
        w.Write(MSG_NETWORK_EVENT_STUFF);
        Networking.SendMessage(
            w,
            playerIds: null,
            sendType: SendType.Reliable,
            loopback: true);
    }

    private void NetworkEventStuff()
    {
        if (other != null)
        {
            other.publicBoolean = false;
            other.RunMethod();
        }

        Player owner = GetAuthority();
        if (owner != null)
        {
            using var w = new BufferWriter(4);
            w.Write(AnotherExample.MSG_DO_OWNER_STUFF);
            Networking.SendMessage(
                w,
                new short[] { owner.GetNetworkId() },
                sendType: SendType.Reliable);
        }
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        if (tag == MSG_NETWORK_EVENT_STUFF) NetworkEventStuff();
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
}

public partial class AnotherExample : WasmBehaviour
{
    public bool publicBoolean = true;

    public const byte MSG_DO_OWNER_STUFF = 100;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    public void RunMethod()
    {
        Debug.Log("AnotherExample.RunMethod ran");
    }

    public void DoOwnerStuff()
    {
        Debug.Log("Only the authority runs this.");
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        if (tag == MSG_DO_OWNER_STUFF) DoOwnerStuff();
    }
}
