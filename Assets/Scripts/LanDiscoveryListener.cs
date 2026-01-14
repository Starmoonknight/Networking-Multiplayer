using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

public class LanDiscoveryListener : MonoBehaviour
{
    [Header("Discovery")]
    [SerializeField] private int _discoveryPort = 47777;
    [SerializeField] private string _gameId = "HALLWAY_TEST_V1";
    [SerializeField] private float _hostTimeoutSeconds = 3.5f;

    public struct HostInfo
    {
        public string Ip;
        public ushort Port;
        public float LastSeenTime; 
    }

    private readonly Dictionary<string, HostInfo> _hosts = new();   // key = "ip:port"
    private readonly Queue<Action> _mainThreadActions = new(); 

    private UdpClient _udp;
    private IPEndPoint _remoteEndPoint;

    public List<HostInfo> GetHostsSnapshot()
    {
        CleanupExpired();
        return new List<HostInfo>(_hosts.Values);
    }

    public void ClearHosts() => _hosts.Clear();

    private void OnEnable()
    {
        try
        {
            _remoteEndPoint = new IPEndPoint(IPAddress.Any, 0);
            _udp = new UdpClient(_discoveryPort); 
            _udp.EnableBroadcast = true;
            _udp.BeginReceive(OnReceive, null); 
        }
        catch (Exception e)
        {
            Debug.LogWarning($"LAN listen failed to start: {e.Message}");
            StopListening();
        }
    }

    private void OnDisable() => StopListening();

    private void StopListening()
    {
        try { _udp?.Close(); }
        catch { /* ignore */ }
        _udp = null;
    }

    private void Update()
    {
        lock (_mainThreadActions)
        {
            while (_mainThreadActions.Count > 0)
            {
                var action = _mainThreadActions.Dequeue();
                action?.Invoke();
            }
        }

        CleanupExpired();
    }

    private void OnReceive(IAsyncResult ar)
    {
        if (_udp == null) return;

        byte[] data;
        try
        {
            data = _udp.EndReceive(ar, ref _remoteEndPoint);
        }
        catch
        {
            return;
        }


        try { _udp.BeginReceive(OnReceive, null); }
        catch { /* ignore */ }

        string text = Encoding.UTF8.GetString(data);
        string fromIp = _remoteEndPoint.Address.ToString();

        // Parse: GAMEID|PORT
        var parts = text.Split('|');
        if (parts.Length != 2) return;
        if (parts[0] != _gameId) return;
        if (!ushort.TryParse(parts[1], out var port)) return;

        // Must touch Unity state on main thread
        lock (_mainThreadActions)
        {
            _mainThreadActions.Enqueue(() =>
            {
                float now = Time.unscaledTime;
                string key = $"{fromIp}:{port}";

                _hosts[key] = new HostInfo
                {
                    Ip = fromIp,
                    Port = port,
                    LastSeenTime = now 
                }; 
            });
        }

    }

    private void CleanupExpired()
    {
        float now = Time.unscaledTime;
        var toRemove = new List<string>();

        foreach (var kv in _hosts)
        {
            if (now - kv.Value.LastSeenTime > _hostTimeoutSeconds)
                toRemove.Add(kv.Key);
        }

        for (int i = 0; i < toRemove.Count; i++)
            _hosts.Remove(toRemove[i]);
    }

}
