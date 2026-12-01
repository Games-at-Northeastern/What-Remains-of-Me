using PlayerController;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;

public class CutsceneSkip : MonoBehaviour
{
    [SerializeField] private PlayableDirector cutscene;
    [SerializeField] private TMP_Text skipText;

    private ControlSchemes _cs;
    private PlayerController2D _player;
    private bool _isPlaying;
    private bool _hasShownDevice;
    private InputManager.InputDevice _shownDevice;

    private void Awake()
    {
        _cs = new ControlSchemes();
        _player = FindFirstObjectByType<PlayerController2D>();
        skipText.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        _cs.Enable();
        if (cutscene != null)
        {
            cutscene.played += OnCutscenePlayed;
            cutscene.stopped += OnCutsceneStopped;
        }
    }

    private void OnDisable()
    {
        _cs.Disable();
        if (cutscene != null)
        {
            cutscene.played -= OnCutscenePlayed;
            cutscene.stopped -= OnCutsceneStopped;
        }
    }

    private void LateUpdate()
    {
        if (!_isPlaying)
        {
            return;
        }

        if (!_hasShownDevice || _shownDevice != InputManager.DEVICE)
        {
            UpdateSkipText();
        }

        if (_cs.Player.Jump.WasPressedThisFrame() || IsSkipTextClicked())
        {
            Skip();
        }
    }

    private void OnCutscenePlayed(PlayableDirector director)
    {
        _isPlaying = true;
        _hasShownDevice = false;
        skipText.gameObject.SetActive(true);
    }

    private void OnCutsceneStopped(PlayableDirector director)
    {
        _isPlaying = false;
        skipText.gameObject.SetActive(false);
    }

    private void UpdateSkipText()
    {
        _shownDevice = InputManager.DEVICE;
        _hasShownDevice = true;
        string devicePath = _shownDevice == InputManager.InputDevice.GAMEPAD ? "<Gamepad>" : "<Keyboard>";
        skipText.text = $"{GetJumpBindingName(devicePath)} to skip >>";
    }

    private string GetJumpBindingName(string devicePath)
    {
        InputAction jump = _cs.Player.Jump;
        for (int i = 0; i < jump.bindings.Count; i++)
        {
            if (jump.bindings[i].effectivePath.StartsWith(devicePath))
            {
                return jump.GetBindingDisplayString(i);
            }
        }
        return jump.GetBindingDisplayString();
    }

    private bool IsSkipTextClicked()
    {
        return Mouse.current != null
            && Mouse.current.leftButton.wasPressedThisFrame
            && RectTransformUtility.RectangleContainsScreenPoint(skipText.rectTransform, Mouse.current.position.ReadValue(), null);
    }

    private void Skip()
    {
        _isPlaying = false;
        cutscene.time = cutscene.duration;
        cutscene.Evaluate();
        cutscene.Stop();

        if (_player != null)
        {
            _player.LockInputs();
            _player.UnlockInputs();
        }
    }
}
