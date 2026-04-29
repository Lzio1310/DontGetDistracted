using System.Collections.Generic;
using QuantumTek.SimpleMenu;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class MenuHomeAutoStart
{
    private const string MenuSceneName = "Menu";
    private const string HomeSceneName = "Home";
    private const string PlayButtonName = "Play";

    private static readonly HashSet<int> configuredButtonIds = new HashSet<int>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        TryConfigureMenuPlayButton(SceneManager.GetActiveScene());
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        TryConfigureMenuPlayButton(scene);
    }

    private static void TryConfigureMenuPlayButton(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded || scene.name != MenuSceneName)
            return;

        SM_Menu menu = Object.FindFirstObjectByType<SM_Menu>();
        if (menu == null)
            return;

        Button playButton = FindButtonByName(menu.transform, PlayButtonName);
        if (playButton == null)
            return;

        int buttonId = playButton.GetInstanceID();
        if (configuredButtonIds.Contains(buttonId))
            return;

        configuredButtonIds.Add(buttonId);
        playButton.onClick.AddListener(() => menu.LoadScene(HomeSceneName));
    }

    private static Button FindButtonByName(Transform root, string buttonName)
    {
        if (root == null || string.IsNullOrWhiteSpace(buttonName))
            return null;

        Button[] buttons = root.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            Button candidate = buttons[i];
            if (candidate != null && candidate.name == buttonName)
                return candidate;
        }

        return null;
    }
}
