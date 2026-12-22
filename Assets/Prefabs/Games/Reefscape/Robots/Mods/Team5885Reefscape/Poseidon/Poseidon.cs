using System.Collections;
using Games.Reefscape.Enums;
using Games.Reefscape.FieldScripts;
using Games.Reefscape.GamePieceSystem;
using Games.Reefscape.Robots;
using Games.Reefscape.Scoring.Scorers;
using MoSimCore.BaseClasses.GameManagement;
using MoSimCore.Enums;
using RobotFramework.Components;
using RobotFramework.Controllers.GamePieceSystem;
using RobotFramework.Controllers.PidSystems;
using RobotFramework.Enums;
using RobotFramework.GamePieceSystem;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// FRC 5885's 2025 robot, Poseidon. Behaviour follows docs/5885-poseidon/robot-behaviour-spec.md and the control table in
/// PLAN.md. The stock state machine moves the superstructure from the level buttons, so it is disabled: here the level
/// buttons only select, and each held button runs one sequence.
/// </summary>
public class Poseidon : ReefscapeRobotBase
{
    private const float InchesPerMetre = 39.3701f;

    public enum RobotStatus
    {
        Idle,
        Intaking,
        Holding,
        LiningUp,
        AlgaeLineUp,
        Resetting
    }

    [Header("Joints")]
    [SerializeField] private GenericElevator elevator;
    [SerializeField] private GenericJoint arm;
    [SerializeField] private PidConstants armPid = new PidConstants(2f, 0f, 0f, 8f, 1f);
    [Tooltip("Arm angle (degrees, 0 = forward, + = up) at which the arm joint's local rotation is zero")]
    [SerializeField] private float armZeroAngle = -90f;

    [Header("Motion Limits")]
    [Tooltip("m/s and m/s^2")]
    [SerializeField] private float elevatorVelocity = 1.02f;
    [SerializeField] private float elevatorAcceleration = 3.62f;
    [Tooltip("deg/s and deg/s^2")]
    [SerializeField] private float armVelocity = 401f;
    [SerializeField] private float armAcceleration = 2005f;
    [SerializeField] private float elevatorTolerance = 0.015f;
    [SerializeField] private float armTolerance = 5f;
    [Tooltip("Newton metres. An arm of unlimited strength lifts the whole robot when it swings onto a branch or algae")]
    [SerializeField] private float armMaxTorque = 50f;
    [Tooltip("Below this angle the claw is over the hopper: the arm only swings with the carriage at idle height or above")]
    [SerializeField] private float hopperClearAngle = -60f;
    [Tooltip("A held coral hits the top cross brace above this height (metres) if the arm is below this angle")]
    [SerializeField] private float braceHeight = 0.15f;
    [SerializeField] private float braceClearAngle = -78f;

    [Header("Setpoints")]
    [SerializeField] private PoseidonSetpoint idle;
    [SerializeField] private PoseidonSetpoint handoff;
    [SerializeField] private PoseidonSetpoint idleAlgae;
    [SerializeField] private PoseidonSetpoint algaeL2;
    [SerializeField] private PoseidonSetpoint afterAlgaeL2;
    [SerializeField] private PoseidonSetpoint algaeL3;
    [SerializeField] private PoseidonSetpoint afterAlgaeL3;
    [SerializeField] private PoseidonSetpoint lollipop;
    [SerializeField] private PoseidonSetpoint beforeNet;
    [SerializeField] private PoseidonSetpoint net;
    [SerializeField] private PoseidonSetpoint processor;
    [Tooltip("deg/s, see PitchCoral")]
    [SerializeField] private float coralPitchSpeed = 200f;
    [Tooltip("L1, L2, L3, L4")]
    [SerializeField] private PoseidonCoralLevel[] coralLevels;

    [Header("Intakes")]
    [SerializeField] private ReefscapeGamePieceIntake coralIntake;
    [SerializeField] private ReefscapeGamePieceIntake algaeIntake;
    [Tooltip("Seconds the feeder keeps catching coral after the button is released (it latches on the real robot)")]
    [SerializeField] private float feederRunOn = 1.5f;

    [Header("Game Piece States")]
    [SerializeField] private GamePieceState coralHopperState;
    [SerializeField] private GamePieceState coralFeederState;
    [SerializeField] private GamePieceState coralClawState;
    [SerializeField] private GamePieceState algaeClawState;

    [Header("Auto Align")]
    [SerializeField] private PoseidonAutoAlign align;
    [Tooltip("Metres the robot moves after a sequence ends before the superstructure comes down")]
    [SerializeField] private float retreatDistance = 0.5f;
    [Tooltip("Robot centre to reef centre while the arm swings past the branches")]
    [SerializeField] private float armSwingDistance = 1.9f;
    [Tooltip("The robot moves in once the arm is within this many degrees of its goal")]
    [SerializeField] private float armSwingMargin = 20f;
    [Tooltip("The robot stops this many metres short of the reef until it is within this many degrees of square")]
    [SerializeField] private float squareUpDistance = 0.08f;
    [SerializeField] private float squareUpAngle = 1.4f;

    [Header("Algae")]
    [Tooltip("Reef pickup is used within this distance of the reef centre when facing it, lollipop pickup otherwise")]
    [SerializeField] private float reefAlgaeRange = 2.2f;
    [Tooltip("Robot centre to reef centre: line-up, and as far in as it pushes")]
    [SerializeField] private float reefAlgaeLineUpDistance = 1.782f;
    [SerializeField] private float reefAlgaeContactDistance = 1.3f;
    [SerializeField] private float reefAlgaeSpeed = 1f;
    [SerializeField] private float reefAlgaeTimeout = 2f;
    [Tooltip("Metres the robot backs out before lifting the algae")]
    [SerializeField] private float reefAlgaeLiftDistance = 0.4f;
    [SerializeField] private float reefAlgaeBackOut = 1f;
    [Tooltip("Robot centre to the field centre line when scoring in the net")]
    [SerializeField] private float netDistance = 0.474f;
    [Tooltip("The robot turns at this distance from the centre line until its back is within this many degrees of the net")]
    [SerializeField] private float netTurnDistance = 1.7f;
    [SerializeField] private float netTurnAngle = 60f;
    [Tooltip("Keeps the robot this far inside the ends of its own net")]
    [SerializeField] private float netEndMargin = 0.5f;
    [SerializeField] private float netArmTimeout = 0.7f;
    [Tooltip("Robot centre to the processor wall")]
    [SerializeField] private float processorDistance = 0.5f;
    [Tooltip("Impulses in the algae claw target's local axes")]
    [SerializeField] private Vector3 netForce = new Vector3(0f, 0f, 5.25f);
    [SerializeField] private Vector3 processorForce = new Vector3(0f, 0f, 4f);

    [Header("Audio")]
    [SerializeField] private AudioSource rollerAudio;

    [Header("Animation")]
    [SerializeField] private GenericAnimationJoint[] clawRollers;
    [SerializeField] private GenericAnimationJoint[] feederRollers;
    [Tooltip("deg/s")]
    [SerializeField] private float rollerSpeed = 900f;
    [SerializeField] private WheelCollider[] wheels;
    [Tooltip("Same order as wheels")]
    [SerializeField] private Transform[] wheelModels;
    [Tooltip("The bend, then the lower and upper sliding links")]
    [SerializeField] private Transform[] cableChain;

    private RobotGamePieceController<ReefscapeGamePiece, ReefscapeGamePieceData>.GamePieceControllerNode _coral;
    private RobotGamePieceController<ReefscapeGamePiece, ReefscapeGamePieceData>.GamePieceControllerNode _algae;
    private BoxCollider _ownNet;
    private Transform _ownProcessor;
    private float _stationDropDistance;

    // Superstructure
    private PoseidonSetpoint _goal;
    private float _coralPitch;
    private ConfigurableJoint _armJoint;
    private float _elevatorPosition;
    private float _elevatorSpeed;
    private float _armPosition;
    private float _armSpeed;

    // The running sequence, stepped from FixedUpdate. It stays current until its button is released.
    private IEnumerator _sequence;
    private InputAction _heldBy;
    private bool _placed;
    private bool _takeCoral;
    private bool _wantAlgae;
    private bool _ejecting;
    private bool _feeding;
    private bool _retreating;
    private Vector3 _retreatFrom;
    private bool _waitForRelease;
    private float _lastFeedTime = float.NegativeInfinity;
    private float[] _wheelRoll;

    /// <summary>Level chosen with the level buttons, 1-4.</summary>
    public int SelectedLevel { get; private set; } = 4;
    public RobotStatus Status { get; private set; }

    private bool CoralInClaw => _coral.currentStateNum == coralClawState.stateNum && _coral.atTarget;
    private bool HasAlgae => _algae.HasPiece();

    protected override void Start()
    {
        base.Start();
        DisableStateMachine(); // base.Start() turns it on

        arm.SetPid(armPid);
        _armJoint = arm.GetComponent<ConfigurableJoint>();

        RobotGamePieceController.SetPreload(coralClawState);
        _coral = RobotGamePieceController.GetPieceByName(ReefscapeGamePieceType.Coral.ToString());
        _algae = RobotGamePieceController.GetPieceByName(ReefscapeGamePieceType.Algae.ToString());
        _coral.gamePieceStates = new[] { coralHopperState, coralFeederState, coralClawState };
        _coral.intakes.Add(coralIntake);
        _algae.gamePieceStates = new[] { algaeClawState };
        _algae.intakes.Add(algaeIntake);
        HasCoralTrigger = coralClawState.stateNum;

        _stationDropDistance = CurrentCoralStationMode.DropDistance;

        foreach (var scorer in FindObjectsByType<BargeScorer>(FindObjectsSortMode.None))
            if (scorer.Alliance == Alliance) _ownNet = scorer.GetComponent<BoxCollider>();
        foreach (var scorer in FindObjectsByType<ProcessorScorer>(FindObjectsSortMode.None))
            if (scorer.Alliance == Alliance) _ownProcessor = scorer.transform;

        _goal = idle;
        _wheelRoll = new float[wheels.Length];
        ReadSuperstructure();
    }

    protected override void Update()
    {
        base.Update();

        if (RobotModeToggleAction.triggered && !RightStickModifierAction.IsPressed())
        {
            SetRobotMode(CurrentRobotMode == ReefscapeRobotMode.Coral
                ? ReefscapeRobotMode.Algae
                : ReefscapeRobotMode.Coral);
        }

        if (L1Action.triggered) SelectedLevel = 1;
        else if (L2Action.triggered) SelectedLevel = 2;
        else if (L3Action.triggered) SelectedLevel = 3;
        else if (L4Action.triggered) SelectedLevel = 4;
    }

    private void LateUpdate()
    {
        arm.UpdatePid(armPid);

        for (int i = 0; i < wheels.Length; i++)
        {
            _wheelRoll[i] = Mathf.Repeat(_wheelRoll[i] + wheels[i].rpm * 6f * Time.deltaTime, 360f);
            wheelModels[i].localRotation = Quaternion.Euler(_wheelRoll[i], wheels[i].steerAngle, 0f);
        }

        // The bend of a hanging chain travels at half the carriage speed and picks up the links above it. See MODEL.md.
        float bend = 0.5f * ElevatorHeight();
        SetHeight(cableChain[0], 0.4545f + bend);
        SetHeight(cableChain[1], 0.5845f + Mathf.Max(0f, bend - 0.13f));
        SetHeight(cableChain[2], 0.7145f + Mathf.Max(0f, bend - 0.26f));
    }

    private void FixedUpdate()
    {
        bool robotEnabled = BaseGameManager.Instance.RobotState == RobotState.Enabled;

        if (robotEnabled)
        {
            UpdateSequence();
            UpdateRetreat();
            MoveSuperstructure();
            PitchCoral();
        }
        else
        {
            if (_sequence != null) EndSequence();
            ReadSuperstructure();
        }

        UpdateGamePieces(robotEnabled);
        UpdateStatus(robotEnabled);
        SpinRollers();
    }

    public override bool AtSetpoint()
    {
        return Mathf.Abs(ElevatorHeight() - _goal.elevatorHeight) <= elevatorTolerance &&
               Mathf.Abs(ArmAngle() - _goal.armAngle) <= armTolerance;
    }

    #region Sequences

    private void UpdateSequence()
    {
        if (StowAction.IsPressed() && !RightStickModifierAction.IsPressed())
        {
            EndSequence();
            _retreating = false;
            _goal = HasAlgae ? idleAlgae : idle;
            _waitForRelease = true;
            return;
        }

        bool anyPressed = RobotSpecialAction.IsPressed() || AutoAlignLeftAction.IsPressed() ||
                          AutoAlignRightAction.IsPressed() || OuttakeAction.IsPressed() || IntakeAction.IsPressed();
        _waitForRelease &= anyPressed;
        if (_waitForRelease) return;

        if (_sequence != null && _heldBy != null)
        {
            // A shoulder button overrides the closest-branch pick until the coral is placed.
            bool sideOverride = _heldBy == OuttakeAction && CoralInClaw && !_placed &&
                                (AutoAlignLeftAction.IsPressed() || AutoAlignRightAction.IsPressed());
            if (sideOverride) _sequence = null;
            else if (!_heldBy.IsPressed()) EndSequence();
        }

        if (_sequence == null) StartSequence();
        if (_sequence != null && !_sequence.MoveNext() && _heldBy == null) _sequence = null; // handoff finished
    }

    private void StartSequence()
    {
        _placed = false;

        if (RobotSpecialAction.IsPressed())
        {
            Begin(ForceEject(), RobotSpecialAction);
        }
        else if (CoralInClaw && AutoAlignLeftAction.IsPressed())
        {
            Begin(ScoreCoral(true, true), AutoAlignLeftAction);
        }
        else if (CoralInClaw && AutoAlignRightAction.IsPressed())
        {
            Begin(ScoreCoral(true, false), AutoAlignRightAction);
        }
        else if (CoralInClaw && OuttakeAction.IsPressed())
        {
            Begin(ScoreCoral(false, false), OuttakeAction);
        }
        else if (HasAlgae && OuttakeAction.IsPressed())
        {
            bool useNet = SelectedLevel == 4 || SelectedLevel != 1 && NetIsCloser();
            Begin(useNet ? ScoreNet() : ScoreProcessor(), OuttakeAction);
        }
        else if (CurrentRobotMode == ReefscapeRobotMode.Algae && IntakeAction.IsPressed() && !HasAlgae && !ClawHasCoral())
        {
            Vector3 reef = GetReef().transform.position;
            bool nearReef = FlatDistance(transform.position, reef) <= reefAlgaeRange
                            && Vector3.Dot(transform.forward, reef - transform.position) > 0f;
            Begin(nearReef ? ReefAlgae() : Lollipop(), IntakeAction);
        }
        else if (_coral.currentStateNum == coralFeederState.stateNum && _coral.atTarget && !HasAlgae && !_retreating)
        {
            Begin(Handoff(), null);
        }
    }

    private void Begin(IEnumerator sequence, InputAction heldBy)
    {
        align.Stop();
        _sequence = sequence;
        _heldBy = heldBy;
        _retreating = false;
    }

    /// <summary>Stops the running sequence. The superstructure holds its pose until the robot has backed away.</summary>
    private void EndSequence()
    {
        align.Stop();
        _wantAlgae = false;
        _takeCoral = false;
        _ejecting = false;
        if (_sequence == null) return;

        _sequence = null;
        if (_goal == handoff || _goal == lollipop || _goal == idle)
        {
            _goal = HasAlgae ? idleAlgae : idle;
            return;
        }

        _retreating = true;
        _retreatFrom = transform.position;
    }

    private void UpdateRetreat()
    {
        if (!_retreating || FlatDistance(transform.position, _retreatFrom) < retreatDistance) return;
        _retreating = false;
        _goal = HasAlgae ? idleAlgae : idle;
    }

    private IEnumerator Handoff()
    {
        _goal = idle;
        while (!AtSetpoint()) yield return null;
        _goal = handoff;
        while (!AtSetpoint()) yield return null;
        _takeCoral = true;
        while (!CoralInClaw) yield return null;
        _takeCoral = false;
        _goal = idle;
        while (!AtSetpoint()) yield return null;
    }

    /// <param name="chosenSide">True: go to the given side of the nearest face and wait for Place.</param>
    private IEnumerator ScoreCoral(bool chosenSide, bool alignLeft)
    {
        PoseidonCoralLevel level = null;
        AlignNode face;
        bool leftNode;
        if (chosenSide)
        {
            face = align.ClosestFace(GetReef());
            leftNode = PoseidonAutoAlign.IsLeftNode(face, alignLeft, PerspectiveAutoAlign, GetActiveCamera().Value);
        }
        else
        {
            face = align.ClosestBranch(GetReef(), SelectedLevel, out leftNode);
        }

        // The branch stays locked, but the driver can still change the level until the coral is placed.
        var reef = GetReef();
        float distance = 0f;
        bool square = false;
        while (level != coralLevels[SelectedLevel - 1] || _goal != level.score || !AtSetpoint() ||
               _coralPitch != level.coralPitch || !align.AtTarget || chosenSide && !OuttakeAction.IsPressed())
        {
            bool changed = level != coralLevels[SelectedLevel - 1];
            level = coralLevels[SelectedLevel - 1];

            // A big arm swing sweeps past the branches: back off first, swing, then drive in.
            bool swinging = Mathf.Abs(ArmAngle() - level.score.armAngle) > armSwingMargin;
            float fromReef = Vector3.Dot(transform.position - reef.transform.position, face.transform.forward);
            if (!swinging || fromReef > armSwingDistance - 0.1f) _goal = level.score;

            // Up against the reef a crooked robot wedges a bumper corner and can't turn, so square up just short of it.
            square |= Vector3.Angle(transform.forward, -face.transform.forward) < squareUpAngle;
            float wanted = level.reefDistance;
            if (swinging) wanted = Mathf.Max(wanted, armSwingDistance);
            else if (!square) wanted += squareUpDistance;
            if (changed || wanted != distance)
            {
                distance = wanted;
                align.SetReefTarget(reef, face, distance, leftNode ? level.lateralOffset : -level.lateralOffset);
            }

            yield return null;
        }

        _placed = true;
        _goal = level.scored;
        float start = Time.time;
        while (Time.time - start < level.releaseDelay || !CoralInClaw) yield return null;
        ReleaseCoral(level);
        while (!AtSetpoint()) yield return null;
        align.Stop();
    }

    private IEnumerator ReefAlgae()
    {
        var reef = GetReef();
        var face = align.ClosestFace(reef);
        _goal = face.LowAlgae ? algaeL2 : algaeL3;
        align.SetReefTarget(reef, face, reefAlgaeLineUpDistance, 0f, true);
        while (!AtSetpoint() || !align.AtTarget) yield return null;

        _wantAlgae = true;
        float distance = reefAlgaeLineUpDistance;
        float start = Time.time;
        while (!HasAlgae && Time.time - start < reefAlgaeTimeout)
        {
            distance = Mathf.MoveTowards(distance, reefAlgaeContactDistance, reefAlgaeSpeed * Time.fixedDeltaTime);
            align.SetReefTarget(reef, face, distance, 0f, true);
            yield return null;
        }

        _wantAlgae = false;

        // Lifting straight away would jam a held algae against the branches above it.
        float grabbed = distance;
        while (distance < grabbed + reefAlgaeBackOut)
        {
            if (distance > grabbed + reefAlgaeLiftDistance) _goal = face.LowAlgae ? afterAlgaeL2 : afterAlgaeL3;
            distance = Mathf.MoveTowards(distance, grabbed + reefAlgaeBackOut, reefAlgaeSpeed * Time.fixedDeltaTime);
            align.SetReefTarget(reef, face, distance, 0f, true);
            yield return null;
        }

        align.Stop();
    }

    private IEnumerator Lollipop()
    {
        _goal = lollipop;
        _wantAlgae = true;
        while (!HasAlgae) yield return null;
        _wantAlgae = false;
    }

    private IEnumerator ScoreNet()
    {
        // The back of the robot faces the net and the arm throws over it.
        // Turn around first: the arm would hit the barge if it went up while facing it.
        Vector3 turnPosition = NetPosition() + OwnSide() * (netTurnDistance - netDistance);
        while (Vector3.Angle(transform.forward, OwnSide()) > netTurnAngle)
        {
            align.SetTarget(turnPosition, OwnSide(), true);
            yield return null;
        }

        _goal = beforeNet;
        align.SetTarget(NetPosition(), OwnSide(), true);
        while (!AtSetpoint() || !align.AtTarget) yield return null;

        _goal = net;
        float start = Time.time;
        while (!AtSetpoint() && Time.time - start < netArmTimeout) yield return null;
        ReleaseAlgae(netForce);
        align.Stop();
    }

    private IEnumerator ScoreProcessor()
    {
        _goal = processor;
        align.SetTarget(ProcessorPosition(), -_ownProcessor.forward, true);
        while (!AtSetpoint() || !align.AtTarget) yield return null;
        ReleaseAlgae(processorForce);
        align.Stop();
    }

    private IEnumerator ForceEject()
    {
        var level = coralLevels[0];
        _goal = level.score;
        while (!AtSetpoint()) yield return null;
        if (HasAlgae) ReleaseAlgae(processorForce);
        else if (CoralInClaw) ReleaseCoral(level);
    }

    private void ReleaseCoral(PoseidonCoralLevel level)
    {
        _ejecting = true;
        _coral.ReleaseGamePieceWithContinuedForce(level.releaseForce, level.releaseTime, level.releaseMaxSpeed);
    }

    private void ReleaseAlgae(Vector3 force)
    {
        _ejecting = true;
        _algae.ReleaseGamePieceWithForce(force, whenAtTarget: false);
    }

    #endregion

    #region Field targets

    /// <summary>Horizontal direction from the centre line towards our own reef.</summary>
    private Vector3 OwnSide()
    {
        return GetReef().transform.position.x > 0f ? Vector3.right : Vector3.left;
    }

    private Vector3 NetPosition()
    {
        var bounds = _ownNet.bounds;
        float z = Mathf.Clamp(transform.position.z, bounds.min.z + netEndMargin, bounds.max.z - netEndMargin);
        return OwnSide() * netDistance + Vector3.forward * z;
    }

    private Vector3 ProcessorPosition()
    {
        return _ownProcessor.position + _ownProcessor.forward * processorDistance;
    }

    private bool NetIsCloser()
    {
        return FlatDistance(transform.position, NetPosition()) < FlatDistance(transform.position, ProcessorPosition());
    }

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        return new Vector2(a.x - b.x, a.z - b.z).magnitude;
    }

    #endregion

    #region Superstructure

    private float ElevatorHeight()
    {
        return elevator.GetElevatorHeight() / InchesPerMetre;
    }

    /// <summary>Arm angle in the robot code's convention. Pitching up is a negative Unity X rotation.</summary>
    private float ArmAngle()
    {
        // The arm's travel is -90 to 120, so wrap where it never goes.
        return Mathf.Repeat(armZeroAngle - arm.GetSingleAxisAngle(JointAxis.X) + 165f, 360f) - 165f;
    }

    private void ReadSuperstructure()
    {
        _elevatorPosition = ElevatorHeight();
        _armPosition = ArmAngle();
        _elevatorSpeed = 0f;
        _armSpeed = 0f;
    }

    private void MoveSuperstructure()
    {
        // A held algae hits the chassis at the coral idle pose.
        if (HasAlgae && _goal == idle) _goal = idleAlgae;

        StepProfiles(ElevatorHeight(), ArmAngle());
        elevator.SetTarget(_elevatorPosition * InchesPerMetre);
        arm.SetTargetAngle(_armPosition - armZeroAngle).withAxis(JointAxis.X).flipDirection();

        // GenericJoint sets this to infinity every time the robot is enabled.
        var drive = _armJoint.angularXDrive;
        drive.maximumForce = armMaxTorque;
        _armJoint.angularXDrive = drive;
    }

    /// <summary>
    /// The claw holds coral between side wheels, so on the real robot the branch turns it as it goes on. A held piece is
    /// rigid here, so the claw target turns instead.
    /// </summary>
    private void PitchCoral()
    {
        float pitch = 0f;
        foreach (var level in coralLevels)
            if (_goal == level.score || _goal == level.scored) pitch = level.coralPitch;

        _coralPitch = Mathf.MoveTowards(_coralPitch, pitch, coralPitchSpeed * Time.fixedDeltaTime);
        coralClawState.stateTarget.localRotation = Quaternion.Euler(180f + _coralPitch, 0f, 0f);
    }

    /// <summary>
    /// Trapezoid profiles for both axes, with two interlocks (MODEL.md "Interference") instead of the robot's state graph:
    /// over the hopper the arm only swings with the carriage at idle height or above, so handoff leaves through IDLE and
    /// L3 is reached through the L1 pose; and the carriage only passes the top cross brace with the arm swung out.
    /// </summary>
    private void StepProfiles(float height, float angle)
    {
        float elevatorGoal = _goal.elevatorHeight;
        float armGoal = _goal.armAngle;

        // Where each axis can still end up if it has to turn around now.
        float highest = Mathf.Max(height, _elevatorPosition + StoppingDistance(_elevatorSpeed, elevatorAcceleration));
        float lowest = Mathf.Min(angle, _armPosition + StoppingDistance(_armSpeed, armAcceleration));

        if (_goal != handoff)
        {
            if (lowest < hopperClearAngle) elevatorGoal = Mathf.Max(elevatorGoal, idle.elevatorHeight);
            if (height < idle.elevatorHeight - elevatorTolerance)
            {
                if (_armPosition < hopperClearAngle) armGoal = _armPosition;
                else armGoal = Mathf.Max(armGoal, hopperClearAngle);
            }
        }

        if (lowest < braceClearAngle) elevatorGoal = Mathf.Min(elevatorGoal, braceHeight);
        if (highest > braceHeight) armGoal = Mathf.Max(armGoal, braceClearAngle);

        Profile(ref _elevatorPosition, ref _elevatorSpeed, elevatorGoal, elevatorVelocity, elevatorAcceleration);
        Profile(ref _armPosition, ref _armSpeed, armGoal, armVelocity, armAcceleration);
    }

    /// <summary>Signed distance covered while braking to a stop.</summary>
    private static float StoppingDistance(float speed, float acceleration)
    {
        return speed * Mathf.Abs(speed) / (2f * acceleration);
    }

    private static void Profile(ref float position, ref float speed, float goal, float maxSpeed, float acceleration)
    {
        float dt = Time.fixedDeltaTime;
        float error = goal - position;
        float step = acceleration * dt;
        if (Mathf.Abs(error) <= step * dt && Mathf.Abs(speed) <= step)
        {
            position = goal;
            speed = 0f;
            return;
        }

        // Fastest speed that can still stop at the goal, allowing for the distance covered this tick.
        float stopping = Mathf.Sqrt(2f * acceleration * Mathf.Abs(error) + step * step * 0.25f) - step * 0.5f;
        speed = Mathf.MoveTowards(speed, Mathf.Sign(error) * Mathf.Min(stopping, maxSpeed), step);
        position += speed * dt;
    }

    #endregion

    private bool ClawHasCoral()
    {
        return _coral.currentStateNum == coralClawState.stateNum;
    }

    private void UpdateGamePieces(bool robotEnabled)
    {
        bool hasCoral = _coral.HasPiece();
        bool coralMode = CurrentRobotMode == ReefscapeRobotMode.Coral;

        // Hopper to feeder happens by itself; the claw only takes the coral during the handoff.
        if (!hasCoral) _coral.SetTargetState(coralHopperState);
        else if (ClawHasCoral() || _takeCoral) _coral.SetTargetState(coralClawState);
        else _coral.SetTargetState(coralFeederState);
        _algae.SetTargetState(algaeClawState);

        if (robotEnabled && coralMode && IntakeAction.IsPressed()) _lastFeedTime = Time.time;
        _feeding = robotEnabled && !hasCoral && Time.time - _lastFeedTime < feederRunOn;
        _coral.RequestIntake(coralIntake, _feeding);
        _algae.RequestIntake(algaeIntake, robotEnabled && _wantAlgae && !HasAlgae);

        // The station drops for any held Intake button, so keep it out of range when we can't take a coral.
        CurrentCoralStationMode.DropDistance = coralMode && !hasCoral ? _stationDropDistance : 0f;
    }

    private void SpinRollers()
    {
        // Left and right rollers turn opposite ways, both pulling the piece in.
        float clawSpeed = _ejecting ? -rollerSpeed : _takeCoral || _wantAlgae || HasAlgae ? rollerSpeed : 0f;
        foreach (var roller in clawRollers)
            Spin(roller, JointAxis.Z, -Mathf.Sign(roller.transform.localPosition.x) * clawSpeed);
        foreach (var roller in feederRollers)
            Spin(roller, JointAxis.Y, Mathf.Sign(roller.transform.localPosition.x) * (_feeding ? rollerSpeed : 0f));
    }

    private static void SetHeight(Transform link, float height)
    {
        var position = link.localPosition;
        position.y = height;
        link.localPosition = position;
    }

    private static void Spin(GenericAnimationJoint roller, JointAxis axis, float speed)
    {
        roller.rollerAxis = axis;
        roller.VelocityRoller(speed);
    }

    private void UpdateStatus(bool robotEnabled)
    {
        if (_wantAlgae && !align.Active || _feeding) Status = RobotStatus.Intaking;
        else if (align.Active && !_placed) Status = CurrentRobotMode == ReefscapeRobotMode.Algae && !HasAlgae && !ClawHasCoral()
            ? RobotStatus.AlgaeLineUp
            : RobotStatus.LiningUp;
        else if (_retreating || _placed) Status = RobotStatus.Resetting;
        else if (ClawHasCoral() || HasAlgae) Status = RobotStatus.Holding;
        else Status = RobotStatus.Idle;

        // The claw runs all the time it holds algae.
        bool rollers = robotEnabled && (_feeding || _wantAlgae || _takeCoral || _ejecting || HasAlgae);
        if (rollerAudio == null || rollerAudio.isPlaying == rollers) return;
        if (rollers) rollerAudio.Play();
        else rollerAudio.Stop();
    }
}
