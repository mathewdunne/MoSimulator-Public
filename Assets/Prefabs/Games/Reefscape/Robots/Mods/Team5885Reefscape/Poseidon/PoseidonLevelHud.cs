using System.Collections;
using RobotFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shows the selected level in the bottom corner of the screen, in place of the real robot's operator panel. MoSim's
/// modding docs don't cover on-screen UI, so ask the MoSim team before publishing a build with this.
/// </summary>
[RequireComponent(typeof(Poseidon))]
public class PoseidonLevelHud : MonoBehaviour
{
    [SerializeField] private TMP_FontAsset font;
    [Tooltip("Pixels at 1080p")]
    [SerializeField] private float size = 120f;
    [SerializeField] private Vector2 margin = new Vector2(30f, 30f);
    [SerializeField] private Color panelColor = new Color(0.13f, 0.11f, 0.13f);

    private Poseidon _robot;
    private TextMeshProUGUI _text;

    private IEnumerator Start()
    {
        _robot = GetComponent<Poseidon>();
        yield return new WaitForSeconds(0.5f); // both split-screen robots have spawned by now

        var canvas = new GameObject("LevelHud").AddComponent<Canvas>();
        canvas.transform.SetParent(transform, false);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -1; // under the game's own UI
        var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;

        var panel = new GameObject("Panel").AddComponent<Image>();
        panel.color = panelColor;
        panel.raycastTarget = false;
        var corner = new Vector2(OnRightHalf() ? 1f : 0f, 0f);
        var rect = panel.rectTransform;
        rect.SetParent(canvas.transform, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = corner;
        rect.sizeDelta = new Vector2(size, size);
        // The game's FPS counter is in the bottom right corner.
        rect.anchoredPosition = corner.x > 0f ? new Vector2(-margin.x, margin.y + 50f) : margin;

        _text = new GameObject("Level").AddComponent<TextMeshProUGUI>();
        _text.font = font;
        _text.fontSize = size * 0.6f;
        _text.alignment = TextAlignmentOptions.Center;
        _text.raycastTarget = false;
        _text.rectTransform.SetParent(rect, false);
        _text.rectTransform.sizeDelta = rect.sizeDelta;
    }

    private void Update()
    {
        if (_text != null) _text.text = "L" + _robot.SelectedLevel;
    }

    /// <summary>In split screen Blue is on the left, or the first player if both are on the same alliance.</summary>
    private bool OnRightHalf()
    {
        foreach (var other in FindObjectsByType<RobotBase>(FindObjectsSortMode.None))
        {
            if (other == _robot) continue;
            return other.Alliance == _robot.Alliance
                ? _robot.PlayerIndex > other.PlayerIndex
                : _robot.Alliance == MoSimCore.Enums.Alliance.Red;
        }

        return false;
    }
}
