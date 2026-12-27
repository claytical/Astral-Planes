using UnityEngine;

// Ownership: GameFlowManager.QuitFlow owns attaching the keyboard Escape-tap quit listener and the
// controller-disconnect pause to this DontDestroyOnLoad object (so they work in every scene) and the one call site that actually exits
// the application. The prompt itself is QuitPrompt, shown through the generic ModalMenu.
public partial class GameFlowManager
{
    private void SetupQuitConfirmation()
    {
        if (GetComponent<GlobalEscapeQuitListener>() == null)
            gameObject.AddComponent<GlobalEscapeQuitListener>();
        if (GetComponent<ControllerDisconnectPause>() == null)
            gameObject.AddComponent<ControllerDisconnectPause>();
    }
}
