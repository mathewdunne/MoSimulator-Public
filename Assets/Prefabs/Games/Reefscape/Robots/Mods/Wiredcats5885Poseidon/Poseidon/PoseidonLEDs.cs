using MoSimCore.BaseClasses.GameManagement;
using MoSimCore.Enums;
using UnityEngine;

/// <summary>
/// The LED patterns of LEDSubsystem in the robot code. The robot has two strips: "Poseidon" (the letters on both side
/// plates) and "square" (the perimeter of the trident and of the back X). Each is a texture along the panels' U axis.
/// On the square panels U runs once around the edge, clockwise, so patterns spin, and V is the distance in from the
/// edge (1 = 0.1 m), so only the border lights up and its glow fades toward the middle.
/// Unlit parts show the material's light grey. A second texture darkens it under lit LEDs, or it would wash them out.
/// </summary>
[RequireComponent(typeof(Poseidon))]
public class PoseidonLEDs : MonoBehaviour
{
    [Tooltip("LED_Letters_L and LED_Letters_R")]
    [SerializeField] private Renderer[] poseidonPanels;
    [Tooltip("LED_Trident and LED_Back")]
    [SerializeField] private Renderer[] squarePanels;
    [SerializeField] private float emission = 2f;

    private const int PoseidonLength = 33;
    private const int SquareLength = 46;
    private const int GlowRows = 32;
    private const float GlowFade = 0.02f; // metres for the glow to fall to 37 %
    private const float ScrollSpeed = 0.25f; // strips per second
    private const float AutoLength = 15f;
    private const float FlashDistance = 1.5f;
    private const float FlashTime = 0.5f;

    // Coral station poses in the robot code, relative to the field centre. All four are mirrors of this one.
    private static readonly Vector2 StationPosition = new Vector2(7.52f, 3.02f);

    private static readonly Color[] AutoGradient =
    {
        Color.red, Color.red, Color.red, Color.red, Yellow, Yellow, Yellow, Green, Green, Green, Green
    };

    private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
    private static readonly int EmissionMap = Shader.PropertyToID("_EmissionMap");
    private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

    private static Color Yellow => new Color(1f, 1f, 0f);
    private static Color Green => new Color(0f, 0.5f, 0f); // WPILib's kGreen

    private Poseidon _robot;
    private Texture2D _poseidon;
    private Texture2D _square;
    private Texture2D _poseidonBase;
    private Texture2D _squareBase;
    private float _autoStart;
    private bool _wasAuto;
    private bool _wasNearStation;
    private float _flashStart = float.NegativeInfinity;

    private void Awake()
    {
        _robot = GetComponent<Poseidon>();
        _poseidon = MakeStrip(PoseidonLength, 1, TextureWrapMode.Clamp);
        _poseidonBase = MakeStrip(PoseidonLength, 1, TextureWrapMode.Clamp);
        _square = MakeStrip(SquareLength, GlowRows, TextureWrapMode.Repeat);
        _squareBase = MakeStrip(SquareLength, GlowRows, TextureWrapMode.Repeat);
        Apply(poseidonPanels, _poseidon, _poseidonBase);
        Apply(squarePanels, _square, _squareBase);
    }

    private void OnDestroy()
    {
        Destroy(_poseidon);
        Destroy(_square);
        Destroy(_poseidonBase);
        Destroy(_squareBase);
    }

    private void Update()
    {
        var game = BaseGameManager.Instance;
        bool robotEnabled = game != null && game.RobotState == RobotState.Enabled;
        bool auto = robotEnabled && game.GameState == GameState.Auto;
        if (auto && !_wasAuto) _autoStart = Time.time;
        _wasAuto = auto;

        bool nearStation = NearStation();
        if (auto && nearStation && !_wasNearStation) _flashStart = Time.time;
        _wasNearStation = nearStation;

        for (int i = 0; i < PoseidonLength; i++)
            SetLed(_poseidon, _poseidonBase, i, 0, auto ? AutoCountdown(i) : Pattern(robotEnabled, i, PoseidonLength));
        for (int i = 0; i < SquareLength; i++)
        {
            Color color = auto ? AutoSquare() : Pattern(robotEnabled, i, SquareLength);
            for (int row = 0; row < GlowRows; row++)
                SetLed(_square, _squareBase, i, row, color * Mathf.Exp(-0.1f * row / GlowRows / GlowFade));
        }
        _poseidon.Apply(false);
        _square.Apply(false);
        _poseidonBase.Apply(false);
        _squareBase.Apply(false);
    }

    private static void SetLed(Texture2D strip, Texture2D stripBase, int x, int y, Color color)
    {
        strip.SetPixel(x, y, color);
        stripBase.SetPixel(x, y, Color.white * (1f - color.maxColorComponent));
    }

    private Color Pattern(bool robotEnabled, int led, int length)
    {
        float scrolled = Mathf.Repeat((float)led / length - Time.time * ScrollSpeed, 1f);
        if (!robotEnabled) return Color.HSVToRGB(scrolled, 1f, 1f);

        switch (_robot.Status)
        {
            case Poseidon.RobotStatus.Intaking: return Mathf.Repeat(Time.time, 0.2f) < 0.1f ? Yellow : Color.black;
            case Poseidon.RobotStatus.Holding: return Green;
            case Poseidon.RobotStatus.LiningUp: return Color.blue;
            case Poseidon.RobotStatus.AlgaeLineUp: return Color.cyan;
            case Poseidon.RobotStatus.Resetting: return Color.red * (0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.PI));
            default: return scrolled >= 0.5f ? Color.white : Color.black;
        }
    }

    /// <summary>Red, yellow and green blocks that run out over the 15 seconds of auto.</summary>
    private Color AutoCountdown(int led)
    {
        float remaining = 1f - (Time.time - _autoStart) / AutoLength;
        return led < remaining * PoseidonLength
            ? AutoGradient[led * AutoGradient.Length / PoseidonLength]
            : Color.black;
    }

    private Color AutoSquare()
    {
        return Time.time - _flashStart < FlashTime ? Green : Color.red;
    }

    private bool NearStation()
    {
        var position = new Vector2(Mathf.Abs(transform.position.x), Mathf.Abs(transform.position.z));
        return Vector2.Distance(position, StationPosition) < FlashDistance;
    }

    private static Texture2D MakeStrip(int length, int rows, TextureWrapMode wrap)
    {
        return new Texture2D(length, rows, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapModeU = wrap,
            wrapModeV = TextureWrapMode.Clamp
        };
    }

    private void Apply(Renderer[] panels, Texture2D strip, Texture2D stripBase)
    {
        var block = new MaterialPropertyBlock();
        block.SetTexture(BaseMap, stripBase);
        block.SetTexture(EmissionMap, strip);
        block.SetColor(EmissionColor, Color.white * emission);
        foreach (var panel in panels) panel.SetPropertyBlock(block);
    }
}
