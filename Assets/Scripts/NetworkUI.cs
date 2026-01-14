using System.Collections.Generic;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

public class NetworkUI : MonoBehaviour
{
    [Header("Transport")]
    [SerializeField] private ushort _serverPort = 7777;

    [Header("LAN Discovery (optional)")]
    [SerializeField] private LanDiscoveryBroadcaster _broadcaster;
    [SerializeField] private LanDiscoveryListener _listener;

    [Header("UI List")]
    [SerializeField] private Transform _hostListContent;
    [SerializeField] private HostRowUI _hostRowPrefab;

    [Header("Selection Debug")]
    [SerializeField] private string _selectedIp = "127.0.0.1";
    [SerializeField] private ushort _selectedPort = 7777;

    private readonly List<HostRowUI> _spawnedRows = new();
    private float _uiRefreshTimer;

    private HostRowUI _selectedRow;


    private void Awake()
    {
        _selectedPort = _serverPort;
    }

    private void LateUpdate()
    {
        _uiRefreshTimer -= Time.unscaledDeltaTime;
        if (_uiRefreshTimer > 0f) return;
        _uiRefreshTimer = 0.35f;

        if (_listener == null || _hostListContent == null || _hostRowPrefab == null) 
            return;

        RefreshHostListUI(_listener.GetHostsSnapshot());
    }



    public void StartHost()
    {
        var nm = NetworkManager.Singleton;
        if (nm == null)
        {
            Debug.LogError("NetworkManager.Singleton is null. Is the NetworkManager object active/enabled?");
            return;
        }

        var utp = nm.GetComponent<UnityTransport>();
        if (utp == null)
        {
            Debug.LogError("UnityTransport missing on NetworkManager.");
            return;
        }

        // Host listens on all interfaces
        utp.SetConnectionData("0.0.0.0", _serverPort);

        bool ok = nm.StartHost();
        Debug.Log($"StartHost() -> {ok}. Listening on 0.0.0.0:{_serverPort}");

        if(ok && _broadcaster != null)
        {
            _broadcaster.SetServerPort(_serverPort);
            _broadcaster.StartBroadcasting();
        }



        // had some issues with multiple NetworkManagers in scene before so leaving this debug here
        var all = FindObjectsByType<NetworkManager>(FindObjectsSortMode.None);
        Debug.Log($"NetworkManagers in scene: {all.Length}");
        foreach (var b in all)
            Debug.Log($"- {b.name} active={b.gameObject.activeInHierarchy} enabled={b.enabled}");

        Debug.Log($"Singleton is: {(NetworkManager.Singleton ? NetworkManager.Singleton.name : "NULL")}");
    }

    public void StartClient()
    {
        var nm = NetworkManager.Singleton;
        if (nm == null)
        {
            Debug.LogError("NetworkManager.Singleton is null. Is the NetworkManager object active/enabled?");
            return;
        }

        var utp = nm.GetComponent<UnityTransport>();
        if (utp == null)
        {
            Debug.LogError("UnityTransport missing on NetworkManager.");
            return;
        }

        utp.SetConnectionData(_selectedIp, _selectedPort);

        bool ok = nm.StartClient();
        Debug.Log($"StartClient() -> {ok}. Connecting to {_selectedIp}:{_selectedPort}");
    }

    public void StopBroadcastingIfAny()
    {
        _broadcaster?.StopBroadcasting();
    }

    public void RefreshLanList()
    {
        _listener?.ClearHosts();
        RefreshHostListUI(_listener != null ? _listener.GetHostsSnapshot() : new List<LanDiscoveryListener.HostInfo>());
    }

    private void OnHostSelected(string ip, ushort port, HostRowUI row)
    {
        if (_selectedRow != null)
            _selectedRow.SetSelected(false);

        _selectedRow = row;

        if (_selectedRow != null)
            _selectedRow.SetSelected(true);

        _selectedIp = ip;
        _selectedPort = port;

        Debug.Log($"Selected host: {_selectedIp}:{_selectedPort}");
    }

    private void RefreshHostListUI(List<LanDiscoveryListener.HostInfo> hosts)
    {
        // Simple rebuild (OK for small lists)
        for (int i = 0; i < _spawnedRows.Count; i++)
            if(_spawnedRows[i] != null) Destroy(_spawnedRows[i].gameObject);

        _spawnedRows.Clear();
        _selectedRow = null;

        hosts.Sort((a, b) => string.CompareOrdinal($"{a.Ip}:{a.Port}", $"{b.Ip}:{b.Port}"));

        for (int i = 0; i < hosts.Count; i++)
        {
            var host = hosts[i];
            var row = Instantiate(_hostRowPrefab, _hostListContent);
            row.Bind(host.Ip, host.Port, OnHostSelected);
            _spawnedRows.Add(row);
        }


        // Re-apply selection highlight after rebuild
        for (int i = 0; i < _spawnedRows.Count; i++)
        {
            var r = _spawnedRows[i];
            if (r != null && r.Ip == _selectedIp && r.Port == _selectedPort)
            {
                _selectedRow = r;
                _selectedRow.SetSelected(true);
                break;
            }
        }
    }
}
