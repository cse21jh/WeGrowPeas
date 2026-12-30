using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DG.Tweening;
using WeGrowPeas.SpineTest;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Run the real garden with the selected comparison plants and an isolated editor profile.</summary>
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
    public static void Play() => StartPreview(false);

    [MenuItem("Tools/Spine/텃밭 전체 미리보기")]
    public static void PlayGarden() => StartPreview(true);

    private static void StartPreview(bool all)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        SessionState.SetBool(Key + ".all", all);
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
        if (SessionState.GetBool(Key + ".all", false))
        {
            ShowGarden(game.grid, peas[1]);
            game.StartCoroutine(WatchGardenKeys(game));
            Debug.Log("[Spine] F6은 눈, F7은 식물 동작, H는 홍수 미리보기입니다.");
        }
        SessionState.SetBool(Key + ".ready", true);
        game.StartCoroutine(WatchDayNightKey(game));
        Debug.Log("[PeaSpinePreview] 정원 미리보기 · Game 창에서 N을 눌러 낮과 밤을 전환하세요.");
    }

    private static void ShowGarden(Grid grid, Pea goldenPea)
    {
        // Use the same prefabs and placement rules as the garden, without purchasing anything.
        goldenPea.GetComponentInChildren<StemController>().SetGold(true);
        void Place(string species, int cell, bool golden = false)
        {
            if (grid.Board.Plants.ContainsKey(cell)) return;
            var plant = grid.Spawner.InstantiatePlant(species).GetComponent<Plant>();
            if (plant is Peanut)
            {
                var genes = new List<GeneticTrait>();
                for (int i = 0; i < 6; i++)
                    genes.Add(new GeneticTrait((TraitType)i, .5f, i < 4 || golden ? 1 : 2, 0));
                if (golden) genes.Reverse();
                plant.SetTrait(genes);
                if (golden) plant.GetComponentInChildren<StemController>().SetGold(true);
            }
            grid.AddPlantToGrid(plant, cell);
        }

        Place(PlantIds.Peanut, 13);
        Place(PlantIds.Peanut, 17, true);
        Place(PlantIds.ChiliPepper, 10);
        Place(PlantIds.MoneyTree, 14);
        Place(PlantIds.Nepenthes, 18);
        Place(PlantIds.Sprinkler, 22);
    }

    // Use the shipping effect without resolving a wave or advancing the day.
    public static bool PreviewFlood()
    {
        if (!EditorApplication.isPlaying || !SessionState.GetBool(Key + ".ready", false)
            || !SessionState.GetBool(Key + ".all", false) || SceneManager.GetActiveScene().path != Garden)
            return false;
        var waves = GameManager.Instance.waveManager;
        using var settings = new SerializedObject(waves);
        var water = settings.FindProperty("floodEffect").objectReferenceValue as GameObject;
        if (!water || water.activeSelf) return false;
        waves.StartWave(5f, WaveType.Flood);
        return true;
    }

    private static IEnumerator WatchGardenKeys(GameManager game)
    {
        bool snowy = false;
        while (game)
        {
            yield return null;
            if (Input.GetKeyDown(KeyCode.H)) PreviewFlood();
            bool toggle = Input.GetKeyDown(KeyCode.F6);
            bool animate = Input.GetKeyDown(KeyCode.F7);
            if (!toggle && !animate) continue;
            if (toggle) snowy = !snowy;
            foreach (var plant in game.grid.Board.Plants.Values)
            {
                if (!plant) continue;
                if (toggle)
                {
                    if (snowy) plant.ShowSnow(1.5f, Ease.InOutSine);
                    else plant.HideSnow(1.5f, Ease.InOutSine);
                }
                if (animate)
                    plant.GetComponentInChildren<GardenSpineView>()?.PlayAction();
            }
        }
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
        SessionState.EraseBool(Key + ".all");
        ProfileStore.EditorRootOverride = null;
        // This project disables domain reload. Drop the temporary profile's static caches.
        EditorUtility.RequestScriptReload();
    }
}
