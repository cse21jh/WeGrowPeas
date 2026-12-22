using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Run the real garden with two comparison plants and an isolated editor profile.</summary>
[InitializeOnLoad]
public static class PeaSpinePreview
{
    private const string Garden = "Assets/Scenes/Garden_GrassUpdate.unity";
    private const string Key = "WeGrowPeas.PeaSpinePreview";

    static PeaSpinePreview()
    {
        if (SessionState.GetString(Key, "") != "") Connect();
    }

    [MenuItem("Tools/Spine/완두콩 정원 미리보기")]
    public static void Play()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        SessionState.SetString(Key + ".scene", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
        SessionState.SetString(Key, Path.GetFullPath("Temp/PeaSpinePreview/" + Guid.NewGuid().ToString("N")));
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(Garden);
        Connect();
        EditorApplication.EnterPlaymode();
    }

    private static void Connect()
    {
        ProfileStore.EditorRootOverride = SessionState.GetString(Key, "");
        GameStartContext.SetStartType(GameStartType.NewGame);
        EditorApplication.playModeStateChanged += OnState;
        if (!SessionState.GetBool(Key + ".ready", false)) EditorApplication.update += Prepare;
    }

    private static void Prepare()
    {
        if (!EditorApplication.isPlaying || SceneManager.GetActiveScene().path != Garden) return;
        var peas = UnityEngine.Object.FindObjectsByType<Pea>(FindObjectsSortMode.None)
            .Where(p => p.GetComponentInChildren<WeGrowPeas.SpineTest.PeaSpineView>())
            .OrderBy(p => p.gridIndex).ToArray();
        if (peas.Length < 2) return;
        EditorApplication.update -= Prepare;
        // Keep the preview on day one. Spine and the pointer still run in real time.
        var game = GameManager.Instance;
        game.StopGame();
        while (game.grid.Board.MaxCol < 6) game.grid.AddSoil();
        Physics2D.SyncTransforms();
        for (int i = 0; i < 2; i++)
        {
            var traits = new List<GeneticTrait>();
            for (int role = 0; role < 6; ++role)
                traits.Add(new GeneticTrait((TraitType)role, .5f, role < 4 ? 1 : 1 - i, 0));
            peas[i].SetTrait(traits);
            // Compare both sides of the garden's 2D light boundary.
            var soil = game.grid.GetSoilTransform(i == 0 ? 9 : 21);
            if (soil && Camera.main)
                game.grid.TryPlacePlant(peas[i], Camera.main.WorldToScreenPoint(soil.position));
        }
        SessionState.SetBool(Key + ".ready", true);
        game.StartCoroutine(WatchDayNightKey(game));
        Debug.Log("[PeaSpinePreview] 정원 미리보기 · Game 창에서 N을 눌러 낮과 밤을 전환하세요.");
    }

    // The garden owns the listener, so leaving this preview also removes the shortcut.
    private static IEnumerator WatchDayNightKey(GameManager game)
    {
        while (game)
        {
            yield return null;
            if (Input.GetKeyDown(KeyCode.N))
                yield return ToggleDayNight(game);
        }
    }

    private static IEnumerator ToggleDayNight(GameManager game)
    {
        // Wait for the full lighting transition before accepting the next press.
        // Leave the day counter, wave state and phone phase untouched.
        var waves = game.waveManager;
        bool night = waves.NightBlend < .5f;
        game.SetTutorialNightGlow(night);
        yield return night ? waves.StartNightCoroutine() : waves.StopNightCoroutine();
    }

    private static void OnState(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredEditMode) return;
        EditorApplication.playModeStateChanged -= OnState;
        EditorApplication.update -= Prepare;
        string previous = SessionState.GetString(Key + ".scene", "");
        EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous)
            ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
        SessionState.EraseString(Key);
        SessionState.EraseString(Key + ".scene");
        SessionState.EraseBool(Key + ".ready");
        ProfileStore.EditorRootOverride = null;
        // This project disables domain reload. Drop the temporary profile's static caches.
        EditorUtility.RequestScriptReload();
    }
}
