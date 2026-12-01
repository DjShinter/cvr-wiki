// CVR WASM port of Mattshark89's OpenFlight (VRChat Udon).
//
// OpenFlight ships as a multi-script package whose core flight behaviour
// (WingFlightPlusGlide) depends on VRChat hand tracking — hand position
// deltas drive flap detection, glide pitch, hand thrust, etc. CVR WASM does
// not expose hand transforms or velocities, so a faithful port of the flap
// flight model is not possible.
//
// This port keeps the **orchestration layer** — the public flight-mode
// state machine and the avatar-detection hook — and provides a drastically
// simpler flight stand-in (`SimpleHoverFlight`) driven by sprint + jump
// input so the wiring demonstrates end-to-end compilation. Replace
// SimpleHoverFlight with your own flight component if you need richer
// behaviour.

using System;
using UnityEngine;
using WasmScripting;
using CVR;

public enum FlightMode { Off, Auto, On }

public partial class OpenFlight : WasmBehaviour
{
    [Header("Refs")]
    [Tooltip("GameObject carrying the actual flight behaviour (e.g. SimpleHoverFlight).")]
    public GameObject wingedFlight;

    [Tooltip("Avatar-detection hook — call ReevaluateFlight() to refresh `flightAllowed` after avatar swaps.")]
    public AvatarDetection avatarDetection;

    [Tooltip("Bypass the VR check. Not recommended for production.")]
    public bool ignoreVRCheck = false;

    [Header("State (read-only)")]
    public string flightModeString = "";
    public string flightAllowedString = "";

    private FlightMode _flightMode = FlightMode.Auto;
    private bool _flightAllowed;

    public FlightMode flightMode
    {
        get => _flightMode;
        set
        {
            _flightMode = value;
            switch (value)
            {
                case FlightMode.Off:
                    flightModeString = "Off";
                    SwitchFlight(false);
                    break;
                case FlightMode.Auto:
                    if (InVR())
                    {
                        flightModeString = "Auto";
                        SwitchFlight(false);
                        if (avatarDetection != null) avatarDetection.ReevaluateFlight();
                    }
                    else
                    {
                        _flightMode = FlightMode.Off;
                        flightModeString = "Off (not in VR)";
                        SwitchFlight(false);
                    }
                    break;
                case FlightMode.On:
                    if (InVR())
                    {
                        flightModeString = "On";
                        SwitchFlight(true);
                    }
                    else
                    {
                        _flightMode = FlightMode.Off;
                        flightModeString = "Off (not in VR)";
                        SwitchFlight(false);
                    }
                    break;
            }
        }
    }

    public bool flightAllowed
    {
        get => _flightAllowed;
        set
        {
            _flightAllowed = value;
            flightAllowedString = value ? "Active"
                : (InVR() ? "Inactive" : "Inactive (Not in VR)");
        }
    }

    void Start()
    {
        // Trigger property setters so derived strings populate.
        flightMode = _flightMode;
        flightAllowed = _flightAllowed;

        if (!InVR()) FlightOff();
        else
        {
            switch (flightMode)
            {
                case FlightMode.On: FlightOn(); break;
                case FlightMode.Off: FlightOff(); break;
                case FlightMode.Auto: FlightAuto(); break;
            }
        }
    }

    [ExternallyVisible] public void FlightOn()   => flightMode = FlightMode.On;
    [ExternallyVisible] public void FlightOff()  => flightMode = FlightMode.Off;
    [ExternallyVisible] public void FlightAuto() => flightMode = FlightMode.Auto;

    // Hooks called by AvatarDetection when the avatar's flight whitelist
    // state changes.
    [ExternallyVisible]
    public void CanFly()
    {
        if (flightMode == FlightMode.Auto) SwitchFlight(true);
    }
    [ExternallyVisible]
    public void CannotFly()
    {
        if (flightMode == FlightMode.Auto) SwitchFlight(false);
    }

    private void SwitchFlight(bool on)
    {
        if (wingedFlight != null) wingedFlight.SetActive(on);
        flightAllowed = on;
    }

    private bool InVR()
    {
        if (ignoreVRCheck) return true;

        // There is no direct IsUserInVR binding in the WASM API, but the
        // host sets LocalPlayer.GetPlaySpaceOffset() to Vector3.zero
        // unconditionally in desktop mode (PlayerSetup.GetPlayerPlaySpaceOffset
        // returns Vector3.zero when MetaPort.Instance.isUsingVr is false).
        // Any non-zero component therefore implies VR. Edge case: a VR user
        // who has never stepped off their initial tracking centre will also
        // read zero; call this again after a short delay or on Update if
        // that matters.
        Vector3 offset = LocalPlayer.GetPlaySpaceOffset();
        return offset != Vector3.zero;
    }
}
