using UnityEditor;
using UnityEngine;

// Keep the windowless editor silent without writing shared Editor preferences.
internal static class BatchModeAudio
{
    [InitializeOnLoadMethod]
    private static void Initialize()
    {
        if (!Application.isBatchMode) return;
        Mute();
        // Play mode transitions and simulation cleanup can reset the listener.
        EditorApplication.update += Mute;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void BeforeSceneLoad()
    {
        if (Application.isBatchMode) Mute();
    }

    private static void Mute()
    {
        if (AudioListener.volume != 0f) AudioListener.volume = 0f;
    }
}
