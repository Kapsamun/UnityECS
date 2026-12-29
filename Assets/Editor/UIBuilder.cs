using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class UIBuilder
{
    private const string KitPath = "Assets/kudriavtseva003/GUI Fantasy Kit/Assets/GUI_Fantasy_Kit/";

    [MenuItem("Tools/Оформить красивый Fantasy UI")]
    public static void BuildFantasyUI()
    {
        EnsureSpritesImported();

        var canvasObj = GameObject.Find("UI_Canvas");
        if (canvasObj == null)
        {
            EditorUtility.DisplayDialog("Ошибка", "Не найден объект UI_Canvas в текущей сцене!", "OK");
            return;
        }

        // Очищаем старых детей UI_Canvas, чтобы собрать всё аккуратно и ровно
        for (int i = canvasObj.transform.childCount - 1; i >= 0; i--)
        {
            Object.DestroyImmediate(canvasObj.transform.GetChild(i).gameObject);
        }

        var scaler = canvasObj.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
        }

        var uiController = canvasObj.GetComponent<GameUIController>();
        if (uiController == null) uiController = canvasObj.AddComponent<GameUIController>();

        var gameManager = canvasObj.GetComponent<GameManager>();
        if (gameManager == null) gameManager = canvasObj.AddComponent<GameManager>();

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // Загружаем спрайты
        Sprite bgSprite = LoadSprite("background.png");
        Sprite windowSprite = LoadSprite("pop-up-window-02.png") ?? LoadSprite("pop-up-window-01.png");
        Sprite btnPrimary = LoadSprite("button-1.png") ?? LoadSprite("button-2.png");
        Sprite btnSecondary = LoadSprite("button-2.png") ?? btnPrimary;
        Sprite hpFrame = LoadSprite("hp-bar-1.png") ?? LoadSprite("hp-bar.png");
        Sprite hpFill = LoadSprite("hp-bar-fill.png");
        Sprite slotLong = LoadSprite("slot-long.png");
        Sprite heartIcon = LoadSprite("heart-icon.png");
        Sprite swordIcon = LoadSprite("sword-icon.png");
        Sprite settingsIcon = LoadSprite("settings-btn.png");

        // ============================================================
        // 1. ВЕРХНИЙ ЛЕВЫЙ УГОЛ: ПОЛОСА ЗДОРОВЬЯ + БАФФЫ
        // ============================================================
        var hpContainer = CreatePanel("HealthBarContainer", canvasObj.transform, null, Color.clear);
        SetAnchor(hpContainer, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -35f), new Vector2(420f, 70f));

        // Иконка сердца слева
        if (heartIcon != null)
        {
            var heartObj = CreateImage("HeartIcon", hpContainer.transform, heartIcon, Color.white);
            SetAnchor(heartObj, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(64f, 64f));
        }

        // Слайдер HP
        var sliderObj = new GameObject("HealthSlider", typeof(RectTransform), typeof(Slider));
        sliderObj.transform.SetParent(hpContainer.transform, false);
        SetAnchor(sliderObj, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(74f, 0f), new Vector2(330f, 44f));

        var bgBar = CreateImage("Background", sliderObj.transform, hpFrame, new Color(0.2f, 0.2f, 0.2f, 0.9f));
        StretchFull(bgBar);

        var fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(sliderObj.transform, false);
        StretchWithPadding(fillArea, 10f, 10f, 8f, 8f);

        var fillObj = CreateImage("Fill", fillArea.transform, hpFill, new Color(0.88f, 0.2f, 0.2f, 1f));
        StretchFull(fillObj);
        fillObj.GetComponent<Image>().preserveAspect = false;

        // Рамка поверх
        if (hpFrame != null)
        {
            var frameOverlay = CreateImage("Frame", sliderObj.transform, hpFrame, Color.white);
            StretchFull(frameOverlay);
            frameOverlay.GetComponent<Image>().raycastTarget = false;
        }

        var slider = sliderObj.GetComponent<Slider>();
        slider.fillRect = fillObj.GetComponent<RectTransform>();
        slider.interactable = false;
        slider.transition = Selectable.Transition.None;
        slider.minValue = 0f;
        slider.maxValue = 200f;
        slider.value = 200f;

        var healthTextObj = CreateText("HealthText", sliderObj.transform, font, "HP: 200 / 200", 22, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
        StretchFull(healthTextObj);

        // Текст активных баффов под HP
        var buffsTextObj = CreateText("BuffsText", canvasObj.transform, font, "", 22, FontStyle.Bold, new Color(1f, 0.85f, 0.25f, 1f), TextAnchor.UpperLeft);
        SetAnchor(buffsTextObj, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(45f, -118f), new Vector2(380f, 90f));
        var buffsTxt = buffsTextObj.GetComponent<Text>();
        buffsTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
        buffsTxt.verticalOverflow = VerticalWrapMode.Overflow;

        // ============================================================
        // 2. ВЕРХНЯЯ ПАНЕЛЬ СТАТИСТИКИ (ВОЛНА, ВРАГИ, УБИТО, ТАЙМЕР)
        // ============================================================
        var topBar = CreatePanel("TopStatsPanel", canvasObj.transform, slotLong, slotLong != null ? Color.white : new Color(0.08f, 0.08f, 0.12f, 0.85f));
        SetAnchor(topBar, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -25f), new Vector2(780f, 76f));

        var waveTextObj = CreateText("WaveText", topBar.transform, font, "Волна: 0 / 4", 24, FontStyle.Bold, new Color(1f, 0.9f, 0.55f, 1f), TextAnchor.MiddleCenter);
        SetAnchor(waveTextObj, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(30f, 0f), new Vector2(190f, 50f));

        var enemiesTextObj = CreateText("EnemiesLeftText", topBar.transform, font, "Врагов: 0", 22, FontStyle.Bold, new Color(1f, 0.55f, 0.45f, 1f), TextAnchor.MiddleCenter);
        SetAnchor(enemiesTextObj, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(225f, 0f), new Vector2(180f, 50f));

        if (swordIcon != null)
        {
            var swordObj = CreateImage("SwordIcon", topBar.transform, swordIcon, Color.white);
            SetAnchor(swordObj, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(415f, 0f), new Vector2(36f, 36f));
        }
        var killsTextObj = CreateText("KillsText", topBar.transform, font, "Убито: 0", 22, FontStyle.Bold, new Color(0.55f, 1f, 0.6f, 1f), TextAnchor.MiddleLeft);
        SetAnchor(killsTextObj, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(458f, 0f), new Vector2(165f, 50f));

        var timerTextObj = CreateText("TimerText", topBar.transform, font, "00:00", 24, FontStyle.Bold, Color.white, TextAnchor.MiddleRight);
        SetAnchor(timerTextObj, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-32f, 0f), new Vector2(120f, 50f));

        // ============================================================
        // 3. КНОПКА ПАУЗЫ СПРАВА ВВЕРХУ + ПОДСКАЗКА СНИЗУ
        // ============================================================
        var pauseBtnObj = CreateButton("PauseButton", canvasObj.transform, settingsIcon ?? btnSecondary, font, settingsIcon != null ? "" : "||", 24, Color.white);
        SetAnchor(pauseBtnObj, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-35f, -35f), new Vector2(64f, 64f));
        UnityEventTools.AddPersistentListener(pauseBtnObj.GetComponent<Button>().onClick, gameManager.TogglePause);

        var hintObj = CreateText("ControlsHint", canvasObj.transform, font, "WASD — движение  |  ЛКМ / E — атака  |  Колёсико — зум  |  Esc — пауза", 18, FontStyle.Normal, new Color(1f, 1f, 1f, 0.8f), TextAnchor.LowerLeft);
        SetAnchor(hintObj, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(30f, 20f), new Vector2(900f, 35f));

        // ============================================================
        // 4. ВСПЛЫВАЮЩИЕ ПАНЕЛИ (GAME OVER, ПОБЕДА, ПАУЗА, ГЛАВНОЕ МЕНЮ)
        // ============================================================

        // --- GameOverPanel ---
        var gameOverPanel = CreateModalWindow("GameOverPanel", canvasObj.transform, null, windowSprite, new Color(0f, 0f, 0f, 0.72f), new Vector2(560f, 400f),
            "ПОРАЖЕНИЕ", new Color(1f, 0.35f, 0.35f, 1f), "Вы пали в бою на арене...", font);
        var goRestart = CreateButton("RestartButton", gameOverPanel.transform.GetChild(0), btnPrimary, font, "Заново", 26, Color.white);
        SetAnchor(goRestart, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -35f), new Vector2(260f, 68f));
        UnityEventTools.AddPersistentListener(goRestart.GetComponent<Button>().onClick, gameManager.RestartGame);

        var goMenu = CreateButton("MenuButton", gameOverPanel.transform.GetChild(0), btnSecondary, font, "Главное меню", 22, Color.white);
        SetAnchor(goMenu, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -118f), new Vector2(260f, 60f));
        UnityEventTools.AddPersistentListener(goMenu.GetComponent<Button>().onClick, gameManager.ReturnToMainMenu);

        // --- VictoryPanel ---
        var victoryPanel = CreateModalWindow("VictoryPanel", canvasObj.transform, null, windowSprite, new Color(0f, 0.05f, 0.02f, 0.72f), new Vector2(560f, 400f),
            "ПОБЕДА!", new Color(1f, 0.85f, 0.25f, 1f), "Все волны врагов повержены!", font);
        var vicRestart = CreateButton("RestartButton", victoryPanel.transform.GetChild(0), btnPrimary, font, "Играть снова", 26, Color.white);
        SetAnchor(vicRestart, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -35f), new Vector2(260f, 68f));
        UnityEventTools.AddPersistentListener(vicRestart.GetComponent<Button>().onClick, gameManager.RestartGame);

        var vicMenu = CreateButton("MenuButton", victoryPanel.transform.GetChild(0), btnSecondary, font, "Главное меню", 22, Color.white);
        SetAnchor(vicMenu, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -118f), new Vector2(260f, 60f));
        UnityEventTools.AddPersistentListener(vicMenu.GetComponent<Button>().onClick, gameManager.ReturnToMainMenu);

        // --- PausePanel ---
        var pausePanel = CreateModalWindow("PausePanel", canvasObj.transform, null, windowSprite, new Color(0f, 0f, 0f, 0.65f), new Vector2(540f, 450f),
            "ПАУЗА", Color.white, "Бой приостановлен", font);
        var resumeBtn = CreateButton("ResumeButton", pausePanel.transform.GetChild(0), btnPrimary, font, "Продолжить", 26, Color.white);
        SetAnchor(resumeBtn, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(260f, 66f));
        UnityEventTools.AddPersistentListener(resumeBtn.GetComponent<Button>().onClick, gameManager.TogglePause);

        var pRestart = CreateButton("RestartButton", pausePanel.transform.GetChild(0), btnSecondary, font, "Заново", 24, Color.white);
        SetAnchor(pRestart, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -88f), new Vector2(260f, 62f));
        UnityEventTools.AddPersistentListener(pRestart.GetComponent<Button>().onClick, gameManager.RestartGame);

        var pMenu = CreateButton("MenuButton", pausePanel.transform.GetChild(0), btnSecondary, font, "Главное меню", 22, Color.white);
        SetAnchor(pMenu, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -162f), new Vector2(260f, 58f));
        UnityEventTools.AddPersistentListener(pMenu.GetComponent<Button>().onClick, gameManager.ReturnToMainMenu);

        // --- MainMenuPanel ---
        var mainMenuPanel = CreateModalWindow("MainMenuPanel", canvasObj.transform, bgSprite, windowSprite, bgSprite != null ? Color.white : new Color(0.06f, 0.07f, 0.1f, 0.96f), new Vector2(640f, 460f),
            "LAST STAND ARENA", new Color(1f, 0.85f, 0.3f, 1f), "Отразите 4 волны врагов на арене.\nУправление: WASD, атака E / ЛКМ", font);
        var playBtn = CreateButton("PlayButton", mainMenuPanel.transform.GetChild(0), btnPrimary, font, "ИГРАТЬ", 30, Color.white);
        SetAnchor(playBtn, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -45f), new Vector2(290f, 76f));
        UnityEventTools.AddPersistentListener(playBtn.GetComponent<Button>().onClick, gameManager.StartGame);

        var quitBtn = CreateButton("QuitButton", mainMenuPanel.transform.GetChild(0), btnSecondary, font, "Выход", 24, Color.white);
        SetAnchor(quitBtn, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -135f), new Vector2(260f, 64f));
        UnityEventTools.AddPersistentListener(quitBtn.GetComponent<Button>().onClick, gameManager.QuitGame);

        // ============================================================
        // 5. ПРИВЯЗКА ВСЕХ ССЫЛОК К СКРИПТАМ
        // ============================================================
        uiController.HealthSlider = slider;
        uiController.HealthText = healthTextObj.GetComponent<Text>();
        uiController.WaveText = waveTextObj.GetComponent<Text>();
        uiController.EnemiesLeftText = enemiesTextObj.GetComponent<Text>();
        uiController.KillsText = killsTextObj.GetComponent<Text>();
        uiController.TimerText = timerTextObj.GetComponent<Text>();
        uiController.BuffsText = buffsTxt;

        gameManager.MainMenuPanel = mainMenuPanel;
        gameManager.GameOverPanel = gameOverPanel;
        gameManager.VictoryPanel = victoryPanel;
        gameManager.PausePanel = pausePanel;

        gameOverPanel.SetActive(false);
        victoryPanel.SetActive(false);
        pausePanel.SetActive(false);
        mainMenuPanel.SetActive(true);

        EditorUtility.SetDirty(canvasObj);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

        EditorUtility.DisplayDialog(
            "Fantasy UI оформлен!",
            "Весь интерфейс (Главное меню, HUD, Здоровье, Баффы, Победа, Пауза, Game Over) собран со спрайтами GUI Fantasy Kit и полностью подключён.\n\nНажмите Ctrl+S и запустите Play!",
            "Супер!"
        );
    }

    private static void EnsureSpritesImported()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/kudriavtseva003/GUI Fantasy Kit/Assets/GUI_Fantasy_Kit" });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.SaveAndReimport();
            }
        }
    }

    private static Sprite LoadSprite(string fileName)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(KitPath + fileName);
    }

    private static GameObject CreatePanel(string name, Transform parent, Sprite sprite, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        if (sprite != null) img.type = Image.Type.Simple;
        return go;
    }

    private static GameObject CreateImage(string name, Transform parent, Sprite sprite, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        return go;
    }

    private static GameObject CreateText(string name, Transform parent, Font font, string content, int size, FontStyle style, Color color, TextAnchor align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Outline));
        go.transform.SetParent(parent, false);
        var txt = go.GetComponent<Text>();
        txt.font = font;
        txt.text = content;
        txt.fontSize = size;
        txt.fontStyle = style;
        txt.color = color;
        txt.alignment = align;
        txt.raycastTarget = false;

        var outline = go.GetComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
        outline.effectDistance = new Vector2(2f, -2f);
        return go;
    }

    private static GameObject CreateButton(string name, Transform parent, Sprite sprite, Font font, string label, int fontSize, Color textColor)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = sprite != null ? Color.white : new Color(0.25f, 0.35f, 0.55f, 1f);

        if (!string.IsNullOrEmpty(label))
        {
            var txtObj = CreateText("Text", go.transform, font, label, fontSize, FontStyle.Bold, textColor, TextAnchor.MiddleCenter);
            StretchFull(txtObj);
        }
        return go;
    }

    private static GameObject CreateModalWindow(string name, Transform parent, Sprite bgSprite, Sprite windowSprite, Color bgColor, Vector2 winSize, string title, Color titleColor, string subtitle, Font font)
    {
        var overlay = CreatePanel(name, parent, bgSprite, bgColor);
        StretchFull(overlay);

        var win = CreatePanel("Window", overlay.transform, windowSprite, windowSprite != null ? Color.white : new Color(0.14f, 0.14f, 0.19f, 0.95f));
        SetAnchor(win, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, winSize);

        var titleObj = CreateText("Title", win.transform, font, title, 40, FontStyle.Bold, titleColor, TextAnchor.MiddleCenter);
        SetAnchor(titleObj, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -68f), new Vector2(winSize.x - 60f, 60f));

        var subObj = CreateText("Subtitle", win.transform, font, subtitle, 20, FontStyle.Normal, new Color(0.95f, 0.95f, 0.95f, 0.95f), TextAnchor.MiddleCenter);
        SetAnchor(subObj, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -135f), new Vector2(winSize.x - 80f, 65f));

        return overlay;
    }

    private static void SetAnchor(GameObject go, Vector2 min, Vector2 max, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    private static void StretchFull(GameObject go)
    {
        StretchWithPadding(go, 0f, 0f, 0f, 0f);
    }

    private static void StretchWithPadding(GameObject go, float left, float right, float top, float bottom)
    {
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }
}