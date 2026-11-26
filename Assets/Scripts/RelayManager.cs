using System;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using Unity.Services.Vivox;
using UnityEngine;

/// <summary>
/// Manages Unity Relay connections for hosting and joining multiplayer sessions.
/// </summary>
public class RelayManager : MonoBehaviour
{
    private const int MaxPlayers = 4;

    [SerializeField] private bool _enableVoice = false;
    public bool EnableVoice => _enableVoice;

    public bool IsHosting { get; private set; }
    public string CurrentJoinCode { get; private set; }

    public async Task InitializeAsync()
    {
        await UnityServices.InitializeAsync();

#if UNITY_EDITOR
        if (!AuthenticationService.Instance.IsSignedIn)
            AuthenticationService.Instance.SwitchProfile(
                $"Editor_{System.Diagnostics.Process.GetCurrentProcess().Id}");
#endif

        if (!AuthenticationService.Instance.IsSignedIn)
            await AuthenticationService.Instance.SignInAnonymouslyAsync();

        // Guard against re-login on scene reload — Vivox persists as a singleton.
        if (_enableVoice && !VivoxService.Instance.IsLoggedIn)
        {
            string displayName = "Player_" + AuthenticationService.Instance.PlayerId[..6];
            await VivoxService.Instance.LoginAsync(new LoginOptions { DisplayName = displayName });
        }
    }

    public async Task<string> StartHostAsync()
    {
        await InitializeAsync();
        Allocation allocation = await RelayService.Instance.CreateAllocationAsync(MaxPlayers - 1);
        string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);

        var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        transport.SetHostRelayData(
            allocation.RelayServer.IpV4,
            (ushort)allocation.RelayServer.Port,
            allocation.AllocationIdBytes,
            allocation.Key,
            allocation.ConnectionData,
            isSecure: false);

        CurrentJoinCode = joinCode;
        IsHosting = true;
        if (!NetworkManager.Singleton.StartHost())
        {
            IsHosting = false;
            CurrentJoinCode = null;
            throw new InvalidOperationException("NetworkManager could not start the Relay host.");
        }
        return joinCode;
    }

    public async Task JoinAsync(string joinCode)
    {
        await InitializeAsync();
        CurrentJoinCode = joinCode.Trim();
        JoinAllocation join = await RelayService.Instance.JoinAllocationAsync(CurrentJoinCode);

        var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        transport.SetClientRelayData(
            join.RelayServer.IpV4,
            (ushort)join.RelayServer.Port,
            join.AllocationIdBytes,
            join.Key,
            join.ConnectionData,
            join.HostConnectionData,
            isSecure: false);

        if (!NetworkManager.Singleton.StartClient())
        {
            CurrentJoinCode = null;
            throw new InvalidOperationException("NetworkManager could not start the Relay client.");
        }
    }

    public async Task LeaveAsync()
    {
        // Leave any active Vivox channels before shutting down the network session.
        await LeaveVoiceAsync();

        CurrentJoinCode = null;
        NetworkManager.Singleton.Shutdown();
        IsHosting = false;
    }

    public void ResetIsHosting() => IsHosting = false;

    public async Task LeaveVoiceAsync()
    {
        if (!_enableVoice || UnityServices.State != ServicesInitializationState.Initialized) return;
        try
        {
            if (VivoxService.Instance.IsLoggedIn)
                await VivoxService.Instance.LeaveAllChannelsAsync();
        }
        catch (Exception e) { Debug.LogWarning($"[RelayManager] Vivox leave failed: {e.Message}"); }
    }
}
