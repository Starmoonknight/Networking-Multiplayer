using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HostRowUI : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private TMP_Text _label;

    [Header("Selection Visual")]
    [SerializeField] private Image _background;      // assign same object Image as Button
    [SerializeField] private Color _normalColor = Color.white;
    [SerializeField] private Color _selectedColor = new Color(0.75f, 0.85f, 1f, 1f);

    private string _ip;
    private ushort _port;
    private System.Action<string, ushort, HostRowUI> _onClicked;

    public string Ip => _ip;
    public ushort Port => _port;


    public void Bind(string ip, ushort port, System.Action<string, ushort, HostRowUI> onClicked)
    {
        _ip = ip;
        _port = port;
        _onClicked = onClicked;

        if (_label != null)
            _label.text = $"{_ip}:{_port}";

        if (_button != null)
        {
            _button.onClick.RemoveAllListeners();
            _button.onClick.AddListener(() => _onClicked?.Invoke(_ip, _port, this));
        }

        SetSelected(false);
    }

    public void SetSelected(bool selected)
    {
        if (_background != null)
            _background.color = selected ? _selectedColor : _normalColor;
    }

}
