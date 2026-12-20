using Games.Rebuilt.LEDs;
using MoSimCore.BaseClasses.GameManagement;
using MoSimCore.Enums;
using UnityEngine;

/// <summary>
/// LED status patterns for 5885, after LEDSubsystem/LEDConstants in the robot code:
/// disabled = scrolling rainbow, idle = red/magenta "fireball", intaking = cyan blink,
/// aiming = scrolling red, feeding = scrolling green.
/// Sits next to the Rebuilt LEDStripController (which only draws; it picks no colours itself).
/// </summary>
[RequireComponent(typeof(LEDStripController))]
public class Robot5885LEDs : MonoBehaviour
{
    [SerializeField] private float rainbowSpeed = 0.35f;
    [SerializeField] private float scrollSpeed = 12f;
    [SerializeField] private float intakeBlinkPeriod = 0.2f;

    private static readonly Color Cyan = new Color(0f, 1f, 1f);
    private static readonly Color Magenta = new Color(1f, 0f, 0.6f);
    private static readonly Color DarkRed = new Color(0.25f, 0f, 0f);
    private static readonly Color DarkGreen = new Color(0f, 0.25f, 0f);

    private LEDStripController _leds;
    private Robot5885 _robot;

    private void Awake()
    {
        _leds = GetComponent<LEDStripController>();
        _robot = GetComponent<Robot5885>();
    }

    private void Update()
    {
        if (_leds == null || _leds.strips == null) return;

        bool disabled = BaseGameManager.Instance == null ||
                        BaseGameManager.Instance.RobotState == RobotState.Disabled;
        float t = Time.time;

        // The turret ring is several short straight strips; index the LEDs as one continuous strip
        // so the patterns run all the way round.
        int n = 0;
        for (int s = 0; s < _leds.strips.Count; s++)
            if (_leds.strips[s].leds != null) n += _leds.strips[s].leds.Length;

        int offset = 0;
        for (int s = 0; s < _leds.strips.Count; s++)
        {
            var strip = _leds.strips[s];
            if (strip.leds == null) continue;
            strip.lastColor = Color.clear; // per-LED writes bypass SetAll's solid-colour cache

            for (int i = 0; i < strip.leds.Length; i++)
            {
                _leds.SetLED(strip, i, Pick(disabled, t, offset + i, n));
            }
            offset += strip.leds.Length;
        }
    }

    private Color Pick(bool disabled, float t, int i, int n)
    {
        if (disabled || _robot == null)
            return Color.HSVToRGB(Mathf.Repeat(t * rainbowSpeed + (float)i / n, 1f), 1f, 1f);

        if (_robot.IsFeeding)
            return Scroll(t, i, Color.green, DarkGreen);

        if (_robot.IsShooting)
            return Scroll(t, i, Color.red, DarkRed * (0.6f + 0.4f * Mathf.Sin(t * Mathf.PI * 2f)));

        if (_robot.IsIntaking)
            return Mathf.Repeat(t, intakeBlinkPeriod * 2f) < intakeBlinkPeriod ? Cyan : Color.black;

        // Idle "fireball": red/magenta flicker scrolling along the strip.
        float k = 0.5f + 0.5f * Mathf.Sin((i - t * scrollSpeed) * 0.45f);
        return Color.Lerp(Color.red, Magenta, k) * (0.55f + 0.45f * k);
    }

    private Color Scroll(float t, int i, Color on, Color background)
    {
        return Mathf.Repeat(i - t * scrollSpeed, 6f) < 2f ? on : background;
    }
}
