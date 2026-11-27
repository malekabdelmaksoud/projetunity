using UnityEngine;
using UnityEngine.SceneManagement;

public class ARInputAndUI : MonoBehaviour
{
    private ARCharacter[] _characters;
    private GameObject _showcaseTarget;
    private int _showcaseIndex;
    private GUIStyle _btnStyle;

    private static readonly string[] SceneNames =
    {
        "ARCharacterWorld",
        "ARScene_Animals",
        "ARScene_SciFi",
        "ARScene_Showcase"
    };

    private static readonly string[] SceneLabels =
    {
        "All",
        "Animals",
        "Sci-Fi",
        "Showcase"
    };

    private void Start()
    {
        _characters = FindObjectsOfType<ARCharacter>(true);
        _showcaseTarget = GameObject.Find("ImageTarget_Showcase");
        if (_showcaseTarget != null)
        {
            ActivateShowcaseIndex(0);
        }
        ApplyMuteState();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.M))
        {
            ToggleMute();
        }

        if (_showcaseTarget != null && _characters != null && _characters.Length > 0)
        {
            if (Input.GetKeyDown(KeyCode.E))
                ActivateShowcaseIndex((_showcaseIndex + 1) % _characters.Length);
            else if (Input.GetKeyDown(KeyCode.Q))
                ActivateShowcaseIndex((_showcaseIndex - 1 + _characters.Length) % _characters.Length);
        }
    }

    private void ToggleMute()
    {
        ARCharacter.IsSoundMuted = !ARCharacter.IsSoundMuted;
        ApplyMuteState();
    }

    private void ApplyMuteState()
    {
        bool muted = ARCharacter.IsSoundMuted;
        AudioListener.volume = muted ? 0f : 1f;
        if (_characters != null)
        {
            foreach (var c in _characters)
            {
                if (c == null) continue;
                var src = c.GetComponent<AudioSource>();
                if (src != null)
                {
                    src.mute = muted;
                    if (muted && src.isPlaying) src.Stop();
                }
            }
        }
    }

    private void ActivateShowcaseIndex(int index)
    {
        if (_characters == null || _characters.Length == 0) return;
        _showcaseIndex = Mathf.Clamp(index, 0, _characters.Length - 1);
        for (int i = 0; i < _characters.Length; i++)
        {
            if (_characters[i] != null)
                _characters[i].gameObject.SetActive(i == _showcaseIndex);
        }
    }

    private void OnGUI()
    {
        if (_btnStyle == null)
        {
            _btnStyle = new GUIStyle(GUI.skin.button);
            _btnStyle.fontSize = 14;
        }

        string currentScene = SceneManager.GetActiveScene().name;
        GUILayout.BeginArea(new Rect(12, 12, Mathf.Min(560, Screen.width - 24), 40));
        GUILayout.BeginHorizontal();
        for (int i = 0; i < SceneNames.Length; i++)
        {
            bool isCurrent = currentScene == SceneNames[i];
            GUI.backgroundColor = isCurrent ? new Color(0.2f, 0.75f, 0.45f) : Color.white;
            if (GUILayout.Button(SceneLabels[i], _btnStyle, GUILayout.Height(32)))
            {
                if (!isCurrent && Application.CanStreamedLevelBeLoaded(SceneNames[i]))
                {
                    SceneManager.LoadScene(SceneNames[i]);
                }
            }
        }

        GUI.backgroundColor = ARCharacter.IsSoundMuted ? new Color(0.85f, 0.25f, 0.25f) : new Color(0.25f, 0.6f, 0.95f);
        if (GUILayout.Button(ARCharacter.IsSoundMuted ? "Muted (M)" : "Sound (M)", _btnStyle, GUILayout.Height(32), GUILayout.Width(100)))
        {
            ToggleMute();
        }
        GUI.backgroundColor = Color.white;
        GUILayout.EndHorizontal();
        GUILayout.EndArea();

        if (_showcaseTarget != null && _characters != null && _characters.Length > 0)
        {
            GUILayout.BeginArea(new Rect(12, 56, 180, 36));
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("< (Q)", _btnStyle, GUILayout.Height(30)))
                ActivateShowcaseIndex((_showcaseIndex - 1 + _characters.Length) % _characters.Length);
            if (GUILayout.Button("(E) >", _btnStyle, GUILayout.Height(30)))
                ActivateShowcaseIndex((_showcaseIndex + 1) % _characters.Length);
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }
    }
}
