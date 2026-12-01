// Minimal CVR WASM port of OpenFlight's AvatarDetection.
//
// The original inspects the currently-worn avatar's asset id against a
// whitelist of "these avatars have wings" loaded from a web-hosted JSON
// list. CVR world permissions include an HTTP flag (HttpApiAllowed +
// HttpAllowedDomains), but the original download/parse pipeline is large.
// This port keeps the plumbing and a static inspector list; fetch-from-web
// is left as a hook.

using UnityEngine;
using WasmScripting;
using CVR;
using Avatar = CVR.Avatar;

public partial class AvatarDetection : WasmBehaviour
{
    [Header("Refs")]
    public OpenFlight openFlight;

    [Header("Whitelist")]
    [Tooltip("Avatar content ids that may fly when flightMode = Auto.")]
    public string[] flightWhitelist;

    void Start()
    {
        ReevaluateFlight();
    }

    // Call when the worn avatar may have changed.
    [ExternallyVisible]
    public void ReevaluateFlight()
    {
        if (openFlight == null) return;
        string avatarId = GetWornAvatarId();
        bool allowed = IsWhitelisted(avatarId);
        if (allowed) openFlight.CanFly();
        else openFlight.CannotFly();
    }

    private static string GetWornAvatarId()
    {
        Player me = LocalPlayer.PlayerObject;
        if (me == null) return null;
        Avatar a = me.GetWornAvatar();
        return a != null ? a.GetContentId() : null;
    }

    private bool IsWhitelisted(string id)
    {
        if (string.IsNullOrEmpty(id)) return false;
        if (flightWhitelist == null) return false;
        for (int i = 0; i < flightWhitelist.Length; i++)
            if (flightWhitelist[i] == id) return true;
        return false;
    }
}
