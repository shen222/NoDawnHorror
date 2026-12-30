using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class TitleMenu : MonoBehaviour
{
    private readonly RectTransform[] choices = new RectTransform[3];
    private readonly Image[] backgrounds = new Image[3];
    private readonly string[] labels = { "Play", "Settings", "Quit" };
    private NoDawnMenuScreen options;
    private GameObject overlay;
    private int selected, returnedAt = -1;
    private bool changingScene;
    private Vector3 lastMouse;

    private void Awake()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        lastMouse = Input.mousePosition;
        overlay = new GameObject("Title Overlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        overlay.transform.SetParent(transform, false);
        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 150;
        var scaler = overlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = .5f;

        var logo = Rect("No Dawn Logo", new Vector2(0, 1), new Vector2(350,98)).gameObject.AddComponent<RawImage>();
        logo.texture = Resources.Load<Texture2D>("NoDawnLogo");
        logo.raycastTarget = false;
        logo.uvRect = new Rect(274f / 1400f, 133f / 500f, 850f / 1400f, 238f / 500f);
        logo.rectTransform.pivot = new Vector2(0, 1);
        logo.rectTransform.anchoredPosition = new Vector2(54, -28);

        for (int i = 0; i < labels.Length; i++)
        {
            var row = Rect(labels[i], new Vector2(.765f, .67f - i * .17f), new Vector2(426, 76));
            choices[i] = row;
            backgrounds[i] = row.gameObject.AddComponent<Image>();
            backgrounds[i].raycastTarget = false;
            var text = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            text.rectTransform.SetParent(row, false);
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
            text.text = labels[i];
            text.font = GameFonts.UI;
            text.fontSize = 43;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(.92f, .89f, .8f);
            text.raycastTarget = false;
        }

        options = NoDawnMenuScreen.Create(transform);
        Highlight();
    }

    private RectTransform Rect(string label, Vector2 anchor, Vector2 size)
    {
        var item = new GameObject(label, typeof(RectTransform)).GetComponent<RectTransform>();
        item.SetParent(overlay.transform, false);
        item.anchorMin = item.anchorMax = anchor;
        item.anchoredPosition = Vector2.zero;
        item.sizeDelta = size;
        return item;
    }

    private void Highlight()
    {
        for (int i = 0; i < backgrounds.Length; i++)
            backgrounds[i].color = i == selected ? new Color(.23f, .073f, .061f, .94f)
                : new Color(.032f, .031f, .027f, .92f);
    }

    private void Update()
    {
        if (changingScene || options.gameObject.activeSelf || returnedAt == Time.frameCount) return;
        int direction = Input.GetKeyDown(KeyCode.DownArrow) || GamepadControls.Down ? 1 :
            Input.GetKeyDown(KeyCode.UpArrow) || GamepadControls.Up ? -1 : 0;
        if (direction != 0)
        {
            selected = (selected + choices.Length + direction) % choices.Length;
            Highlight();
        }

        Vector3 pointer = Input.mousePosition;
        bool click = Input.GetMouseButtonDown(0);
        if (click || pointer != lastMouse)
        {
            lastMouse = pointer;
            for (int i = 0; i < choices.Length; i++)
            {
                if (!RectTransformUtility.RectangleContainsScreenPoint(choices[i], pointer)) continue;
                selected = i;
                Highlight();
                if (click) { Activate(); return; }
                break;
            }
        }

        if (GamepadControls.Accept || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            Activate();
    }

    private void Activate()
    {
        if (selected == 1)
        {
            overlay.SetActive(false);
            options.Show(NoDawnMenuScreen.Page.Options, CloseOptions, null, null, null);
            return;
        }
        if (selected == 0 && Application.CanStreamedLevelBeLoaded(GunMenu.GameScene))
        {
            changingScene = true;
            SceneManager.LoadScene(GunMenu.GameScene);
        }
        else if (selected == 2)
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }

    private void CloseOptions()
    {
        returnedAt = Time.frameCount;
        options.Hide();
        overlay.SetActive(true);
    }
}
