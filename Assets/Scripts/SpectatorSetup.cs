using UnityEngine;
using UnityEngine.XR;

public class SpectatorSetup : MonoBehaviour
{
    private void Awake()
    {
        // A standalone headset has no second display: don't spend time rendering the spectator view and HUD
        if (Application.platform == RuntimePlatform.Android)
            gameObject.SetActive(false);
    }

    private void Start()
    {
        XRSettings.gameViewRenderMode = GameViewRenderMode.None;

        // In a build, extra monitors stay off until activated. The spectator camera and HUD use Display 2.
        // (In the editor this does nothing; the Game view can show Display 2 already.)
        if (Application.isEditor) return;

        if (Display.displays.Length > 1)
            Display.displays[1].Activate();
        else
            Debug.LogWarning("SpectatorSetup: only one display connected, the spectator view (Display 2) won't be visible.");
    }
}
