using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

public class LanDiscoveryBroadcaster : MonoBehaviour
{
    [Header("Discovery")]
    [SerializeField] private int _discoveryPort = 47777;
    [SerializeField] private float _broadcastInterval = 1f;

    [Header("Game")]
    [SerializeField] private string _gameId = "HALLWAY_TEST_V1";
    [SerializeField] private ushort _serverPort = 7777; 

    private UdpClient _udp;
    private float _timer;
    private bool _isBroadcasting; 

    public void SetServerPort(ushort port) => _serverPort = port;

    public void StartBroadcasting()
    {
        if (_isBroadcasting) return;

        try
        {
            _udp = new UdpClient();
            _udp.EnableBroadcast = true;
            _isBroadcasting = true;
            _timer = 0f;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"LAN broadcast failed to start: {e.Message}");
            StopBroadcasting();
        }
    }

    public void StopBroadcasting()
    {
        _isBroadcasting = false;

        try { _udp?.Close(); }
        catch { /* ignore */ }

        _udp = null;
    }

    private void OnDisable() => StopBroadcasting(); 

    private void Update()
    {
        if (!_isBroadcasting || _udp == null) return;

        _timer -= Time.deltaTime;
        if (_timer > 0f) return;
        _timer = _broadcastInterval;

        // Message format: GAMEID|SERVERPORT
        string msg = $"{_gameId}|{_serverPort}";
        byte[] data = Encoding.UTF8.GetBytes(msg); 

        try
        {
            var endPoint = new IPEndPoint(IPAddress.Broadcast, _discoveryPort);
            _udp.Send(data, data.Length, endPoint); 
        }
        catch (Exception e)
        {
            Debug.LogWarning($"LAN broadcast send failed: {e.Message}");
        }
    }
}
