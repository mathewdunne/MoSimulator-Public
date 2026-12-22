using MoSimCore.BaseClasses.GameManagement;
using MoSimCore.Enums;
using UnityEngine;

/// <summary>
/// LED status colours after LEDSubsystem in the robot code, plus the selected level (which the real robot showed on its
/// operator panel instead). The stock Reefscape LedStripController can't show a level, so this replaces it.
/// Materials need _BaseColor and an enabled _EmissionColor.
/// </summary>
[RequireComponent(typeof(Poseidon))]
public class PoseidonLEDs : MonoBehaviour
{
    [SerializeField] private Renderer[] statusLeds;
    [Tooltip("Bottom to top. The first one lights for L1, all four for L4")]
    [SerializeField] private Renderer[] levelLeds;
    [SerializeField] private Color levelColor = Color.white;
    [SerializeField] private float emission = 4f;

    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

    private Poseidon _robot;
    private MaterialPropertyBlock _block;

    private void Awake()
    {
        _robot = GetComponent<Poseidon>();
        _block = new MaterialPropertyBlock();
    }

    private void Update()
    {
        bool disabled = BaseGameManager.Instance == null ||
                        BaseGameManager.Instance.RobotState == RobotState.Disabled;
        var status = disabled ? Color.HSVToRGB(Mathf.Repeat(Time.time * 0.25f, 1f), 1f, 1f) : StatusColor();

        foreach (var led in statusLeds) Set(led, status);
        for (int i = 0; i < levelLeds.Length; i++) Set(levelLeds[i], i < _robot.SelectedLevel ? levelColor : Color.black);
    }

    private Color StatusColor()
    {
        switch (_robot.Status)
        {
            case Poseidon.RobotStatus.Intaking: return Mathf.Repeat(Time.time, 0.2f) < 0.1f ? Color.yellow : Color.black;
            case Poseidon.RobotStatus.Holding: return Color.green;
            case Poseidon.RobotStatus.LiningUp: return Color.blue;
            case Poseidon.RobotStatus.AlgaeLineUp: return Color.cyan;
            case Poseidon.RobotStatus.Resetting: return Color.red * (0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.PI));
            default: return Color.white;
        }
    }

    private void Set(Renderer led, Color color)
    {
        _block.SetColor(BaseColor, color);
        _block.SetColor(EmissionColor, color * emission);
        led.SetPropertyBlock(_block);
    }
}
