using Games.Rebuilt.Components;
using Games.Rebuilt.Robots;
using MoSimLib;
using RobotFramework.Components;
using RobotFramework.Controllers.Drivetrain;
using RobotFramework.Controllers.PidSystems;
using RobotFramework.Enums;
using UnityEngine;

/// <summary>
/// FRC 5885 — 2026 Rebuilt robot.
/// Behaviour is ported from frc5885/2026-RobotCode (see docs/5885-mod/robot-behaviour-spec.md):
///  - Over-the-bumper four-bar intake with a small state machine (intake / deployed / agitate / auto-stow).
///    The robot code models it as a pivot; here the driven link is the joint and the rest is solved.
///  - Spindexer + kicker feed a single turret (-228..+195 deg, no continuous wrap) with a hooded flywheel.
///  - Turret always tracks the hub, or a pass point once the robot is past the hub centre (LaunchCalculator):
///    one shoot button does both.
///  - Driver binds as RobotContainer: RT shoot/pass, LT intake, LB stow, B outtake. LB is MoSim's ManualShoot
///    action and B is RobotSpecial3; the mod can't rebind the game's input map, only read its actions.
///    The left-stick sprint toggle (drive assist off) is on RB (AutoPass): the map has no left-stick click.
///  - Feeding is gated on turret, flywheel, hood and a valid shot distance, like ShootIfReadyCommand.
///  - Shoot-while-moving uses a time-of-flight lookahead of the turret position.
/// Angles called "code" angles below are in the robot code's convention (intake 7..117, hood 45..80).
/// </summary>
// Ticks before the DriveController (order 0) so the trench lock can read the driver's input and override it
// in the same physics step (see DriveTicksAfterRobot).
[DefaultExecutionOrder(-10)]
public class Robot5885 : RebuiltTurretRobot
{
    private enum IntakeState { Initial, Stowed, Intaking, Deployed, WaitingToAgitate, Agitating, Ejecting }

    [Header("Joints")]
    [SerializeField] private GenericJoint intakeJoint;
    [SerializeField] private GenericTurret turret;
    [SerializeField] private GenericJoint turretJoint;
    [SerializeField] private GenericJoint hoodJoint;

    [Header("Rollers")]
    [SerializeField] private RollerGroup intakeRollers;
    [SerializeField] private RollerGroup spindexerRollers;
    [SerializeField] private RollerGroup kickerRollers;
    [SerializeField] private RollerGroup flywheel;
    [SerializeField] private RollerGroup hoodRollers;
    [Tooltip("Shooter InteractionRoller, read for the at-speed check.")]
    [SerializeField] private InteractionRoller flywheelRoller;

    [Header("PIDs")]
    // Output (Max) is the joint's target angular velocity in rad/s; other Rebuilt robots stay in the 2-15 range.
    [SerializeField] private PidConstants intakePid = new PidConstants(3f, 0f, 0.5f, 6f, 1f);
    [SerializeField] private PidConstants turretPid = new PidConstants(0.6f, 0f, 2f, 12f, 1f);
    [SerializeField] private PidConstants hoodPid = new PidConstants(4f, 0f, 0.75f, 5f, 1f);

    [Header("Intake (code angles, deg; 90 = arm perpendicular, larger = more stowed)")]
    [SerializeField] private float intakeStowAngle = 116f;
    [SerializeField] private float intakeDeployAngle = 7f;
    [SerializeField] private float agitateHighAngle = 54.4f;
    [SerializeField] private float agitateLowAngle = 34.4f;
    [SerializeField] private float agitatePeriod = 0.5f;
    [SerializeField] private float agitateDelay = 2.0f;
    [Tooltip("Code angle of the intake in the prefab's rest pose.")]
    [SerializeField] private float intakeModelAngle = 116f;
    [Tooltip("+1 / -1: maps (code angle - model angle) onto the intake joint axis.")]
    [SerializeField] private float intakeJointSign = 1f;
    [SerializeField] private JointAxis intakeAxis = JointAxis.X;

    [Header("Intake four-bar (robot-root frame, metres: x = Unity z, y = Unity y)")]
    [Tooltip("Coupler (rollers + plates). Child of the intake arm, origin at pin B.")]
    [SerializeField] private Transform intakeCoupler;
    [Tooltip("Front (follower) link. Child of the robot root, origin at pin D. Visual only.")]
    [SerializeField] private Transform intakeFollower;
    [SerializeField] private Vector2 fourBarPivotA = new Vector2(0.19050f, 0.18637f);
    [SerializeField] private Vector2 fourBarPivotD = new Vector2(0.27623f, 0.18637f);
    [SerializeField] private float fourBarArmLength = 0.20319f;
    [SerializeField] private float fourBarCouplerLength = 0.12508f;
    [SerializeField] private float fourBarFollowerLength = 0.20320f;
    [Tooltip("Driven-link angle (from robot +X toward up) minus the code angle, deg.")]
    [SerializeField] private float fourBarAngleOffset = 7.426f;

    [Header("Intake curtain (mesh sheet between a hopper roller and the intake's top roller)")]
    [Tooltip("Child of the robot root with a unit cube mesh + BoxCollider; stretched every tick.")]
    [SerializeField] private Transform curtain;
    [Tooltip("Hopper-side roller, robot-root local. Sits beside the intake roller when stowed.")]
    [SerializeField] private Vector3 curtainHopperAnchor = new Vector3(0f, 0.524f, 0.14f);
    [Tooltip("Intake-side edge, IntakeCoupler local (top of the upper intake roller).")]
    [SerializeField] private Vector3 curtainIntakeAnchor = new Vector3(0f, 0.168f, 0.1207f);
    [SerializeField] private float curtainWidth = 0.66f;
    [SerializeField] private float curtainThickness = 0.006f;
    [Tooltip("Stock XPBD net (MoSimLib.NetSolver) between the two rollers; fuel pushes it out and it holds them. " +
             "Its anchors only list row 0 (hopper roller) and the last row (intake roller); at runtime every row in " +
             "between is pinned to the hopper roller while it is 'rolled up' (see UpdateCurtainRoller). " +
             "When set, the rigid sheet above is hidden.")]
    [SerializeField] private NetSolver curtainNet;
    [Tooltip("Fabric paid out / curtain length. Above 1 leaves slack for the net to bulge into.")]
    [SerializeField] private float curtainNetSlack = 1.0f;
    [Tooltip("Rows of extra slack allowed before the roller reels one back in (stops a row flickering).")]
    [SerializeField] private float curtainNetReelLag = 1.3f;

    [Header("Spindexer (hub + flaps on their own body, spun about the hub by a velocity joint drive)")]
    [Tooltip("Joint between the robot root and the spindexer rotor; free about the rotor's local Y only.")]
    [SerializeField] private ConfigurableJoint spindexerJoint;
    [Tooltip("Rotor speed while feeding, rpm. Positive = clockwise seen from above, which carries fuel " +
             "front -> right -> back to the kicker opening.")]
    [SerializeField] private float spindexerSpinRpm = 60f;
    [Tooltip("+1 / -1: maps a positive spin onto the joint's target angular velocity.")]
    [SerializeField] private float spindexerJointSign = 1f;

    [Header("Intake fuel guides")]
    [Tooltip("Above this code angle the intake is high enough to clear the catch lid.")]
    [SerializeField] private float intakeLidMaxAngle = 60f;
    [Tooltip("Fuel-only lid over the deployed intake, rising toward the hopper. Does the curtain's job: fuel the " +
             "rollers launch straight up slides along it into the hopper. Active only while the intake is down.")]
    [SerializeField] private Collider intakeLid;
    [Tooltip("Fuel-only support that tilts from the drum lip to the rollers and closes the front when stowed.")]
    [SerializeField] private BoxCollider intakeFloor;
    [Tooltip("Robot-root local, over the drum lip. Further in, it pins the ball in the front spindexer pocket " +
             "and stalls the rotor.")]
    [SerializeField] private Vector3 intakeFloorHinge = new Vector3(0f, 0.19f, 0.351f);
    [Tooltip("IntakeCoupler local, near the lower roller's outer face.")]
    [SerializeField] private Vector3 intakeFloorRollerAnchor = new Vector3(0f, 0.147f, 0.186f);

    [Header("Roller speeds (rpm). Real robot: intake 8V, agitate 6V, outtake -4V, spindexer 11V, kicker 6V")]
    [SerializeField] private float intakeRpm = 2400f;
    [SerializeField] private float agitateRpm = 1800f;
    [SerializeField] private float outtakeRpm = -1200f;
    [SerializeField] private float spindexerFeedRpm = 600f;
    [SerializeField] private float kickerFeedRpm = 3000f;
    [Tooltip("Hood wheel rpm / flywheel rpm. 1.6 = flywheel radius 2 in / hood wheel radius 1.25 in, so both surfaces " +
             "move at the same speed and the ball leaves at the flywheel's surface speed without spin.")]
    [SerializeField] private float hoodRollerRatio = 1.6f;

    [Header("Hood (code angles = launch elevation, deg)")]
    [SerializeField] private float hoodMinAngle = 45f;
    [SerializeField] private float hoodMaxAngle = 80f;
    [SerializeField] private float hoodIdleAngle = 80f;
    [Tooltip("Code angle of the hood in the prefab's rest pose.")]
    [SerializeField] private float hoodModelAngle = 80f;
    [SerializeField] private float hoodJointSign = 1f;
    [SerializeField] private JointAxis hoodAxis = JointAxis.X;

    [Header("Turret (code: 0 = robot front, CCW+, deg)")]
    [SerializeField] private float turretMinAngle = -228f;
    [SerializeField] private float turretMaxAngle = 195f;
    [SerializeField] private float turretSteerFeedForward = 0f;

    [Header("Shot tables (distance = metres, 2D, from the SWM lookahead point to the target)")]
    [SerializeField] private RebuiltInterpolation shotRpm;
    [SerializeField] private RebuiltInterpolation shotHood;
    [SerializeField] private RebuiltInterpolation shotTof;
    [SerializeField] private RebuiltInterpolation passRpm;
    [SerializeField] private RebuiltInterpolation passHood;
    [SerializeField] private RebuiltInterpolation passTof;
    [SerializeField] private float minShotDistance = 1.142f;
    [SerializeField] private float maxShotDistance = 6.317f;

    [Header("Passing (robot code: past the hub centre -> pass to (L/8, W/4) on the robot's half)")]
    [Tooltip("Pass target in the field frame, metres from field centre: x toward our alliance wall, y = sideways " +
             "(the side the robot is on). Robot code: (L/2 - L/8, W/4).")]
    [SerializeField] private Vector2 passTargetOffset = new Vector2(6.2025f, 2.017f);
    [Tooltip("Pose lookahead for the shoot/pass decision, s (robot code phaseDelay).")]
    [SerializeField] private float launchPhaseDelay = 0.03f;

    [Header("Fire gating")]
    [SerializeField] private float turretTolerance = 6f;
    [SerializeField] private float turretTolerancePass = 8f;
    [SerializeField] private float hoodTolerance = 1.5f;
    [SerializeField] private float hoodTolerancePass = 5f;
    [SerializeField] private float flywheelTolerance = 0.03f;

    [Header("Drive (real: shooting 0.20, passing 0.33)")]
    [SerializeField, Range(0f, 1f)] private float shootingDriveMultiplier = 0.2f;
    [SerializeField, Range(0f, 1f)] private float passingDriveMultiplier = 0.33f;

    [Header("Shoot while moving")]
    [SerializeField] private bool enableShootOnMove = true;
    [SerializeField] private int swmIterations = 8;

    [Header("Trench duck (robot code: Zones.trenchDuckZones, TrenchDuckCommand)")]
    [Tooltip("Trench bars' distance from field centre along the field, m. Robot code: hubCenter, 4.626 m from " +
             "the wall; the game's trench bar spans 3.59..3.70.")]
    [SerializeField] private float trenchBarX = 3.645f;
    [Tooltip("Half the zone's length along the field, centred on each trench bar: " +
             "half the 4 in bar + extraDuckDistance 12 in, m.")]
    [SerializeField] private float trenchDuckHalfLength = 0.3556f;
    [Tooltip("Trench opening width from the side wall, m (50.34 in).")]
    [SerializeField] private float trenchOpeningWidth = 1.2786f;
    [Tooltip("Half the field width, m (welded field 8.069 m).")]
    [SerializeField] private float fieldHalfWidth = 4.0345f;
    [Tooltip("The zone also counts if the turret's speed along the field reaches it within this time, s.")]
    [SerializeField] private float trenchDuckLookahead = 0.5f;
    [Tooltip("The zone must hold this long before it counts (rising-edge debounce), s.")]
    [SerializeField] private float trenchDuckDebounce = 0.1f;

    [Header("Drive assist (robot code: AssistedDriveCommand, Zones.trenchZones / bumpZones)")]
    [Tooltip("Trench lock: hold the heading along the field and centre the robot in the trench opening. " +
             "Bump lock: hold a diagonal heading. RB (the robot code's left-stick sprint) turns both off until " +
             "the drive stick returns to centre. The robot code's tower and hub zones are not ported.")]
    [SerializeField] private bool enableDriveAssist = true;
    [Tooltip("Robot length over bumpers, m (33.5 in). Each zone reaches half of it past the element.")]
    [SerializeField] private float robotLengthOverBumpers = 0.8509f;
    [Tooltip("Trench depth along the field, m (47 in).")]
    [SerializeField] private float trenchDepth = 1.1938f;
    [Tooltip("Trench block between the opening and the bump, m (12 in).")]
    [SerializeField] private float trenchBlockWidth = 0.3048f;
    [Tooltip("Bump depth along the field, m (44.4 in).")]
    [SerializeField] private float bumpDepth = 1.1278f;
    [Tooltip("Bump width across the field, m (73 in).")]
    [SerializeField] private float bumpWidth = 1.8542f;
    [Tooltip("A zone also counts if the robot's speed along the field reaches it within this time, s.")]
    [SerializeField] private float trenchAlignLookahead = 0.5f;
    [SerializeField] private float bumpAlignLookahead = 0.6f;
    [Tooltip("A zone must hold this long before its lock engages (rising-edge debounce), s.")]
    [SerializeField] private float driveAssistDebounce = 0.1f;
    [Tooltip("Trench centring gain, (m/s) per m of offset.")]
    [SerializeField] private float assistTranslationKp = 6f;
    [Tooltip("Heading gain, (deg/s) per deg of error.")]
    [SerializeField] private float assistRotationKp = 6f;
    [SerializeField] private float trenchAlignTolerance = 0.1016f;
    [SerializeField] private float rotationAlignTolerance = 5f;
    [Tooltip("Below this code angle the intake counts as down (IntakeSubsystem.isExtensionDown).")]
    [SerializeField] private float intakeDownAngle = 45f;
    [Tooltip("With the intake down, slower speeds along the field than this allow any diagonal, m/s. The robot " +
             "code uses exactly zero; the threshold keeps the robot from flipping between headings while it is " +
             "standing on the bump.")]
    [SerializeField] private float bumpTravelDeadband = 0.05f;

    private IntakeState _intakeState = IntakeState.Stowed;
    private float _intakeTarget;
    private float _agitateTimer;
    private float _waitTimer;
    private bool _agitateHigh;

    private float _couplerRestAngle;
    private float _followerRestAngle;
    private int _curtainRowsOut;  // net rows paid out from the curtain's hopper roller

    private float _hoodTarget;
    private float _flywheelTarget;
    private bool _flywheelLatched;
    private bool _passing;
    private bool _validShot;
    private Vector3 _swmVelocity;

    // Which driver command is scheduled. RT (ShootCommandGroup) and B (OuttakeCommand) both require the hopper,
    // so whichever was pressed last interrupts the other, and the interrupted one stays off until re-pressed.
    private bool _shootActive;
    private bool _ejectActive;
    private bool _shootPrev;
    private bool _ejectPrev;
    private float _commandsTime = -1f;
    private float _driveMp = 1f;
    private float _duckTimer;
    private bool _inDuckZone;

    private enum AssistMode { Normal, Trench, Bump }
    private AssistMode _assistMode;
    private float _trenchAssistTimer;
    private float _bumpAssistTimer;
    // 0 = not checked yet, 1 = the DriveController ticks after this script, -1 = it ticks first.
    private int _driveOrder;
    private const float DriveOrderProbeSpeed = 0.001234f;
    private bool _sprinting;
    private const float SprintNeutralStick = 0.2f;  // ControllerUtil.movementThreshold

    public bool IsShooting { get; private set; }
    public bool IsFeeding { get; private set; }
    public bool IsIntaking => _intakeState == IntakeState.Intaking;

    protected override void Init()
    {
        base.Init();

        intakeJoint.SetPid(intakePid);
        hoodJoint.SetPid(hoodPid);
        turret.SetPid(turretPid);
        // Unity yaw is clockwise-positive seen from above; the robot code is CCW-positive.
        turret.SetNoWrap(-turretMaxAngle, -turretMinAngle);
        turret.UseNoWrap(true);

        _intakeTarget = intakeStowAngle;
        _hoodTarget = hoodIdleAngle;

        // Builds the lookup caches (and keeps them live-editable in the inspector).
        foreach (var table in new[] { shotRpm, shotHood, shotTof, passRpm, passHood, passTof })
            table.Initialize(this);

        SolveFourBar(intakeModelAngle, out _couplerRestAngle, out _followerRestAngle);
        SetUpCurtainNet();

        Scheduler.AddSubsystems(IntakeLogic, UpdateDriveAssist);
        Scheduler.AddProtectedSystem(UpdateJoints, UpdateDriveSpeed, UpdateFourBar);
        // Again after interpolation so the coupler and follower track the rendered arm.
        Scheduler.AddLateRecursive(UpdatePids, UpdateFourBar);
    }

    private void UpdatePids()
    {
        intakeJoint.UpdatePid(intakePid);
        hoodJoint.UpdatePid(hoodPid);
        turret.UpdatePid(turretPid);
    }

    // ---------------------------------------------------------------- intake

    private bool ShootHeld => OuttakeAction;  // RT
    private bool EjectHeld => RobotSpecial3;  // B
    private bool StowHeld => ManualShoot;     // LB
    // RB. The robot code's sprint toggle is the left-stick click, which the game's input map doesn't expose.
    private bool SprintHeld => AutoPass;

    /// <summary>WPILib scheduling of the RT and B commands; once per physics step.</summary>
    private void UpdateCommands()
    {
        if (Time.fixedTime == _commandsTime) return;
        _commandsTime = Time.fixedTime;

        UpdateTrenchDuck();
        // controller.rightTrigger().and(inTrenchDuckZone.negate()).whileTrue(ShootCommandGroup): the zone
        // cancels the whole command, and leaving it with RT held starts it again.
        bool shoot = ShootHeld && !_inDuckZone;
        bool eject = EjectHeld;
        if (!shoot) _shootActive = false;
        if (!eject) _ejectActive = false;
        // RT is bound before B, so on a same-tick press B schedules last and wins.
        if (shoot && !_shootPrev)
        {
            _shootActive = true;
            _ejectActive = false;
            // SlowDriveSpeedCommand picks the shoot or pass multiplier once, when it starts.
            _driveMp = _passing ? passingDriveMultiplier : shootingDriveMultiplier;
        }
        if (eject && !_ejectPrev)
        {
            _ejectActive = true;
            _shootActive = false;
        }
        _shootPrev = shoot;
        _ejectPrev = eject;
    }

    private void UpdateTrenchDuck()
    {
        if (WillBeInTrenchDuckZone())
        {
            _duckTimer += Time.fixedDeltaTime;
            _inDuckZone = _duckTimer >= trenchDuckDebounce;
        }
        else
        {
            _duckTimer = 0f;
            _inDuckZone = false;
        }
    }

    /// <summary>Zones.PredictiveXBaseZone.willContainPoint on the turret, for all four trench zones.</summary>
    private bool WillBeInTrenchDuckZone()
    {
        Transform field = transform.parent;
        if (field == null || rb == null) return false;

        Vector3 turretPos = turret.transform.position;
        Vector3 p = field.InverseTransformPoint(turretPos);
        if (Mathf.Abs(p.z) < fieldHalfWidth - trenchOpeningWidth) return false;

        // Field-relative turret velocity, including the chassis spin acting on the turret offset.
        float dx = field.InverseTransformDirection(rb.GetPointVelocity(turretPos)).x * trenchDuckLookahead;
        for (int side = -1; side <= 1; side += 2)
        {
            float xMin = side * trenchBarX - trenchDuckHalfLength;
            float xMax = side * trenchBarX + trenchDuckHalfLength;
            if (p.x >= xMin && p.x <= xMax) return true;
            if (p.x < xMin && dx >= xMin - p.x) return true;
            if (p.x > xMax && dx <= xMax - p.x) return true;
        }
        return false;
    }

    // IntakeControlCommand, the intake's default command. It reads the raw triggers, not the shoot command.
    private void IntakeLogic()
    {
        UpdateCommands();

        if (_ejectActive)
        {
            // OuttakeCommand requires the intake: it extends and reverses the rollers, ignoring LT/LB/RT.
            _intakeState = IntakeState.Ejecting;
            _intakeTarget = intakeDeployAngle;
            intakeRollers.SetRpm(outtakeRpm);
            return;
        }
        // The default command restarts in INITIAL: no new setpoint, so the intake stays extended.
        if (_intakeState == IntakeState.Ejecting) _intakeState = IntakeState.Initial;

        if (StowHeld)
        {
            _intakeState = IntakeState.Stowed;
        }
        else if (IntakeAction)
        {
            _intakeState = IntakeState.Intaking;
        }
        else if (ShootHeld)
        {
            switch (_intakeState)
            {
                case IntakeState.Deployed:
                    _intakeState = IntakeState.WaitingToAgitate;
                    _waitTimer = 0f;
                    break;
                case IntakeState.WaitingToAgitate:
                    _waitTimer += Time.fixedDeltaTime;
                    if (_waitTimer >= agitateDelay) StartAgitating();
                    break;
                case IntakeState.Agitating:
                    break;
                default:
                    StartAgitating();
                    break;
            }
        }
        else
        {
            if (_intakeState == IntakeState.Intaking) _intakeState = IntakeState.Deployed;
            else if (_intakeState == IntakeState.Agitating || _intakeState == IntakeState.WaitingToAgitate)
                _intakeState = IntakeState.Stowed;
        }

        switch (_intakeState)
        {
            case IntakeState.Initial:
                intakeRollers.Stop();
                break;
            case IntakeState.Stowed:
                _intakeTarget = intakeStowAngle;
                intakeRollers.Stop();
                break;
            case IntakeState.Intaking:
                _intakeTarget = intakeDeployAngle;
                intakeRollers.SetRpm(intakeRpm);
                break;
            case IntakeState.Deployed:
            case IntakeState.WaitingToAgitate:
                _intakeTarget = intakeDeployAngle;
                intakeRollers.Stop();
                break;
            case IntakeState.Agitating:
                _agitateTimer += Time.fixedDeltaTime;
                if (_agitateTimer >= agitatePeriod)
                {
                    _agitateTimer = 0f;
                    _agitateHigh = !_agitateHigh;
                }
                _intakeTarget = _agitateHigh ? agitateHighAngle : agitateLowAngle;
                intakeRollers.SetRpm(agitateRpm);
                break;
        }
    }

    private void StartAgitating()
    {
        _intakeState = IntakeState.Agitating;
        _agitateTimer = 0f;
        _agitateHigh = true;
    }

    // ---------------------------------------------------------------- aiming

    // The robot code decides from the pose, not from the zone lines: shoot at the hub while the robot is
    // on our side of the hub centre, pass otherwise, to the pass point on the robot's half of the field.
    protected override void AllianceZone() => UpdateTarget();
    protected override void NeutralZone() => UpdateTarget();

    private void UpdateTarget()
    {
        Transform field = transform.parent;
        Vector3 hub = turret.GetDefaultMapPosition(GenericTurret.DefaultMap.Hub);
        Vector3 hubLocal = field != null ? field.InverseTransformPoint(hub) : hub;
        // Our hub sits on our alliance's side of the field centre, so its sign gives our wall's direction.
        float wallSign = hubLocal.x >= 0f ? 1f : -1f;

        Vector3 pos = transform.localPosition;
        if (rb != null)
            pos += (field != null ? field.InverseTransformDirection(rb.velocity) : rb.velocity) * launchPhaseDelay;

        _passing = pos.x * wallSign < Mathf.Abs(hubLocal.x);
        if (!_passing)
        {
            turret.SetDefaultMap(GenericTurret.DefaultMap.Hub);
            return;
        }

        float side = pos.z >= 0f ? 1f : -1f;
        Vector3 target = new Vector3(wallSign * passTargetOffset.x, 0f, side * passTargetOffset.y);
        turret.SetCustomTarget(field != null ? field.TransformPoint(target) : target);
    }

    private Vector3 Target => turret.GetCurrentTarget();

    private static float PlanarDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }

    private float Tof(float distance) => (_passing ? passTof : shotTof).Interpolate(distance);

    protected override void HandleSwm()
    {
        if (rb == null || swmRef == null || swmRef.parent == null) return;

        Vector3 origin = swmRef.parent.position;
        if (!enableShootOnMove)
        {
            swmRef.position = origin;
            return;
        }

        // Point velocity at the turret axis includes the robot's spin acting on the turret offset.
        Vector3 v = rb.GetPointVelocity(origin);
        v.y = 0f;
        _swmVelocity = Vector3.Lerp(_swmVelocity, v, Mathf.Clamp01(swmSettings.velocityDampeningValue));

        Vector3 target = Target;
        Vector3 look = origin;
        for (int i = 0; i < swmIterations; i++)
        {
            look = origin + _swmVelocity * Tof(PlanarDistance(look, target));
        }

        swmRef.position = look;
    }

    private float ShotDistance() => PlanarDistance(swmRef != null ? swmRef.position : transform.position, Target);

    // ---------------------------------------------------------------- shooter dispatch

    protected override void Shooting()
    {
        IsShooting = true;
        IsFeeding = false;

        float d = ShotDistance();
        if (_passing)
        {
            _flywheelTarget = passRpm.Interpolate(d);
            _hoodTarget = passHood.Interpolate(d);
            _validShot = true;
        }
        else
        {
            _flywheelTarget = shotRpm.Interpolate(d);
            _hoodTarget = shotHood.Interpolate(d);
            _validShot = d >= minShotDistance && d <= maxShotDistance;
        }

        _hoodTarget = Mathf.Clamp(_hoodTarget, hoodMinAngle, hoodMaxAngle);
        SetShooterWheels(_flywheelTarget);
        StopFeed();
    }

    // Shoots only while the RT command is scheduled (B can interrupt it); LT doesn't touch the shooter.
    protected override void ShooterHandler()
    {
        UpdateCommands();
        if (_shootActive)
        {
            Shooting();
            if (Aligned()) Feed();
        }
        else
        {
            Idling();
        }
    }

    protected override void Feed()
    {
        IsFeeding = true;
        spindexerRollers.SetRpm(spindexerFeedRpm);
        kickerRollers.SetRpm(kickerFeedRpm);
        SpinSpindexer(spindexerSpinRpm);
    }

    protected override void Idling()
    {
        IsShooting = false;
        IsFeeding = false;
        _flywheelLatched = false;
        _hoodTarget = hoodIdleAngle;
        _flywheelTarget = 0f;
        flywheel.Stop();
        hoodRollers.Stop();

        if (_ejectActive)
        {
            // OuttakeCommand: spindexer and kicker at -4 V (feed is 11 V / 6 V).
            spindexerRollers.SetRpm(-spindexerFeedRpm * 0.36f);
            kickerRollers.SetRpm(-kickerFeedRpm * 0.67f);
            SpinSpindexer(-spindexerSpinRpm * 0.36f);
        }
        else
        {
            StopFeed();
        }
    }

    private void SetShooterWheels(float rpm)
    {
        flywheel.SetRpm(rpm);
        hoodRollers.SetRpm(rpm * hoodRollerRatio);
    }

    private void StopFeed()
    {
        // Not Stop(): that sets a one-frame override which would beat the Feed() call the base
        // ShooterHandler makes later in the same tick.
        spindexerRollers.SetRpm(0f);
        kickerRollers.SetRpm(0f);
        SpinSpindexer(0f);
    }

    private void SpinSpindexer(float rpm)
    {
        if (spindexerJoint == null) return;
        // The joint's angular Y is the rotor's local Y (secondary axis); the drive holds this speed.
        spindexerJoint.targetAngularVelocity = new Vector3(0f, spindexerJointSign * rpm * (2f * Mathf.PI / 60f), 0f);
    }

    protected override bool Aligned()
    {
        float turretTol = _passing ? turretTolerancePass : turretTolerance;
        float hoodTol = _passing ? hoodTolerancePass : hoodTolerance;

        bool turretReady = Mathf.Abs(turret.GetError()) < turretTol && !turret.IsWrapping();
        bool hoodReady = Mathf.Abs(Mathf.DeltaAngle(CurrentHoodCodeAngle(), _hoodTarget)) < hoodTol;

        if (!_flywheelLatched && _flywheelTarget > 1f)
        {
            // RollerGroup.GetAverageCurrentRpm() returns the roller multiplier (framework bug), so
            // read the shooter roller's simulated speed directly.
            float current = flywheelRoller != null ? flywheelRoller.realRpm : 0f;
            _flywheelLatched = Mathf.Abs(current - _flywheelTarget) <= _flywheelTarget * flywheelTolerance;
        }

        return turretReady && hoodReady && _flywheelLatched && _validShot;
    }

    // ---------------------------------------------------------------- joints + drive

    private float CurrentHoodCodeAngle()
    {
        float joint = Mathf.DeltaAngle(0f, hoodJoint.GetAngle());
        return hoodModelAngle + joint / hoodJointSign;
    }

    private void UpdateJoints()
    {
        intakeJoint.SetTargetAngle(intakeJointSign * (_intakeTarget - intakeModelAngle)).withAxis(intakeAxis);
        hoodJoint.SetTargetAngle(hoodJointSign * (_hoodTarget - hoodModelAngle)).withAxis(hoodAxis);
        // Feed-forward counters the chassis yaw rate (deg/s) so the turret holds its aim while turning.
        float yawRate = rb != null ? rb.angularVelocity.y * Mathf.Rad2Deg : 0f;
        turret.Align(yawRate * turretSteerFeedForward);
    }

    // ---------------------------------------------------------------- intake four-bar
    // The driven link (intake arm) is the physics joint; the coupler and follower are posed from it.

    /// <summary>Coupler and follower link angles (deg, from robot +X toward up) for a code angle.</summary>
    private void SolveFourBar(float codeAngle, out float couplerAngle, out float followerAngle)
    {
        float alpha = (codeAngle + fourBarAngleOffset) * Mathf.Deg2Rad;
        Vector2 b = fourBarPivotA + fourBarArmLength * new Vector2(Mathf.Cos(alpha), Mathf.Sin(alpha));

        Vector2 bd = fourBarPivotD - b;
        float d = bd.magnitude;
        Vector2 u = bd / d;
        float a = (d * d + fourBarCouplerLength * fourBarCouplerLength - fourBarFollowerLength * fourBarFollowerLength) / (2f * d);
        float h = Mathf.Sqrt(Mathf.Max(0f, fourBarCouplerLength * fourBarCouplerLength - a * a));
        // Open branch: C lies left of B->D (with +x forward, +y up).
        Vector2 c = b + a * u + h * new Vector2(-u.y, u.x);

        couplerAngle = Mathf.Atan2(c.y - b.y, c.x - b.x) * Mathf.Rad2Deg;
        followerAngle = Mathf.Atan2(c.y - fourBarPivotD.y, c.x - fourBarPivotD.x) * Mathf.Rad2Deg;
    }

    private void UpdateFourBar()
    {
        if (intakeCoupler == null) return;

        // Arm rotation about local X (positive = toward deployed), from the simulated joint pose.
        Vector3 fwd = intakeJoint.transform.localRotation * Vector3.forward;
        float armAngle = Mathf.Atan2(-fwd.y, fwd.z) * Mathf.Rad2Deg;
        float code = intakeModelAngle + armAngle / intakeJointSign;

        SolveFourBar(code, out float coupler, out float follower);
        // A counter-clockwise link turn (seen from robot +Y, i.e. Unity -X) is a negative Unity X rotation.
        intakeCoupler.localRotation = Quaternion.Euler(_couplerRestAngle - coupler - armAngle, 0f, 0f);
        if (intakeFollower != null)
            intakeFollower.localRotation = Quaternion.Euler(_followerRestAngle - follower, 0f, 0f);

        if (intakeLid != null) intakeLid.enabled = code <= intakeLidMaxAngle;
        UpdateIntakeFloor(code);

        UpdateCurtain();
    }

    // The real curtain is fabric on a spring roller between the hopper and the intake's top roller. Out far
    // enough, it is the stock net (fuel bulges it); otherwise a rigid sheet stretched between the two rollers.
    private void UpdateCurtain()
    {
        if (curtain == null) return;

        Vector3 hopper = curtainHopperAnchor;
        Vector3 intake = transform.InverseTransformPoint(intakeCoupler.TransformPoint(curtainIntakeAnchor));
        Vector3 span = intake - hopper;
        float length = span.magnitude;

        if (curtainNet != null)
        {
            if (Time.inFixedTimeStep) UpdateCurtainRoller(length);
            return;
        }

        curtain.localPosition = (hopper + intake) * 0.5f;
        if (length > 0.0001f) curtain.localRotation = Quaternion.LookRotation(span / length, Vector3.up);
        curtain.localScale = new Vector3(curtainWidth, curtainThickness, Mathf.Max(length, 0.001f));
    }

    private void UpdateIntakeFloor(float code)
    {
        if (intakeFloor == null) return;
        // Let the rollers pull fuel up the bumper or eject it while down. At idle the plate
        // sits under the pile, then lifts with the four-bar through agitation and stowing.
        bool open = code < agitateLowAngle &&
                    (_intakeState == IntakeState.Intaking || _intakeState == IntakeState.Ejecting);
        intakeFloor.enabled = !open;
        if (open) return;

        Vector3 edge = intakeFloorHinge;
        Vector3 roller = transform.InverseTransformPoint(intakeCoupler.TransformPoint(intakeFloorRollerAnchor));
        // The rollers fold back above the hopper. Stop at the polycarb lip so the plate
        // becomes a vertical wall instead of sweeping through the upper row of fuel.
        roller.z = Mathf.Max(edge.z, roller.z);
        Vector3 span = roller - edge;
        var t = intakeFloor.transform;
        t.localPosition = (edge + roller) * 0.5f;
        t.localRotation = Quaternion.FromToRotation(Vector3.forward, span);
        Vector3 size = intakeFloor.size;
        size.z = span.magnitude;
        intakeFloor.size = size;
    }

    // The net's fabric length is fixed (NetSolver rest lengths), but the real curtain reels in and out on a spring
    // roller. Emulated by pinning the rows nearest the hopper to the hopper roller ("on the roller") and releasing
    // them as the curtain gets longer. SetUpCurtainNet lists resY anchors per column: rows 1..resY-2 (index
    // x * resY + r - 1), then row 0, then the last row. Row 0 and the last row always stay pinned.
    private void SetUpCurtainNet()
    {
        if (curtainNet == null) return;
        curtain.gameObject.SetActive(false);

        int resX = curtainNet.resolutionX, resY = curtainNet.resolutionY;
        var hopperRow = new Transform[resX];
        var intakeRow = new Transform[resX];
        foreach (var a in curtainNet.customAnchors)
        {
            if (a.gridY == 0) hopperRow[a.gridX] = a.targetTransform;
            else if (a.gridY == resY - 1) intakeRow[a.gridX] = a.targetTransform;
        }

        var anchors = new System.Collections.Generic.List<NetSolver.NodeAnchor>(resX * resY);
        for (int x = 0; x < resX; x++)
        {
            for (int r = 1; r < resY - 1; r++)
                anchors.Add(new NetSolver.NodeAnchor { targetTransform = hopperRow[x], gridX = x, gridY = r });
            anchors.Add(new NetSolver.NodeAnchor { targetTransform = hopperRow[x], gridX = x, gridY = 0 });
            anchors.Add(new NetSolver.NodeAnchor { targetTransform = intakeRow[x], gridX = x, gridY = resY - 1 });
        }
        curtainNet.customAnchors = anchors;
        _curtainRowsOut = 1;
    }

    private void UpdateCurtainRoller(float length)
    {
        int resX = curtainNet.resolutionX, resY = curtainNet.resolutionY;
        int segments = resY - 1;
        float seg = curtainNet.netHeight * curtainNet.restLengthScale / segments;
        float wanted = length * curtainNetSlack / seg;

        // Pay out at once (or the net would stretch); reel in only once there's curtainNetReelLag rows of slack.
        int rowsOut = _curtainRowsOut;
        if (wanted > rowsOut || wanted < rowsOut - curtainNetReelLag)
            rowsOut = Mathf.Clamp(Mathf.CeilToInt(wanted), 1, segments);
        if (rowsOut == _curtainRowsOut) return;
        _curtainRowsOut = rowsOut;

        // Rows 1..segments - rowsOut are on the roller. NetSolver re-pins/releases them on its next step, since the
        // number of active anchors changed.
        var anchors = curtainNet.customAnchors;
        for (int x = 0; x < resX; x++)
        {
            for (int r = 1; r < segments; r++)
            {
                int i = x * resY + (r - 1);
                var a = anchors[i];
                bool rolled = r <= segments - rowsOut;
                if (a.isReleased == !rolled) continue;
                a.isReleased = !rolled;
                anchors[i] = a;
            }
        }
    }

    private void UpdateDriveSpeed()
    {
        float mp = _shootActive ? _driveMp : 1f;
        DriveController.SetDriveMp(mp);
        DriveController.SetTurnMp(mp);
    }

    // ---------------------------------------------------------------- drive assist

    private float CurrentIntakeCodeAngle()
    {
        float joint = Mathf.DeltaAngle(0f, intakeJoint.GetAngle());
        return intakeModelAngle + joint / intakeJointSign;
    }

    /// <summary>
    /// AssistedDriveCommand's trench and bump locks. Runs before the DriveController uses its input.
    /// Field frame = the robot's parent: x along the field, z across, origin at the field centre.
    /// </summary>
    private void UpdateDriveAssist()
    {
        Transform field = transform.parent;
        if (!enableDriveAssist || field == null || rb == null)
        {
            _assistMode = AssistMode.Normal;
            return;
        }

        Vector3 p = field.InverseTransformPoint(rb.position);
        Vector3 v = field.InverseTransformDirection(rb.velocity);
        float wall = fieldHalfWidth - Mathf.Abs(p.z);  // distance from the nearer side wall
        float bumpNear = trenchOpeningWidth + trenchBlockWidth;

        // Shooting and passing scale the robot code's speed limits, assist included (SlowDriveSpeedCommand).
        float mp = _shootActive ? _driveMp : 1f;
        // The driver's commanded translation. GetTargetWorldVelocity previews it only before the DriveController
        // has run this step, so it never sees our own trench override.
        Vector3 driver = field.InverseTransformDirection(DriveController.GetTargetWorldVelocity());
        UpdateSprint(driver, mp);

        // The zones keep debouncing while sprinting, so a lock re-engages at once when the sprint ends in a zone.
        bool trench = Debounce(ref _trenchAssistTimer,
            wall <= trenchOpeningWidth && WillReachX(p.x, v.x, trenchDepth, trenchAlignLookahead));
        bool bump = Debounce(ref _bumpAssistTimer,
            wall >= bumpNear && wall <= bumpNear + bumpWidth && WillReachX(p.x, v.x, bumpDepth, bumpAlignLookahead));
        // The zones never overlap, so a priority order matches the robot code's onTrue/onFalse switching.
        // The robot code also blocks the bump lock in the hub drop area; the hub zone isn't ported.
        _assistMode = _sprinting ? AssistMode.Normal
            : trench ? AssistMode.Trench
            : bump ? AssistMode.Bump
            : AssistMode.Normal;
        if (_assistMode == AssistMode.Normal) return;

        float heading = HeadingFromFieldX(field);

        float targetHeading;
        if (_assistMode == AssistMode.Trench)
        {
            // GeometryUtil.getNearest180Rotation: straight along the field, whichever way is closer.
            targetHeading = Mathf.Abs(heading) <= 90f ? 0f : 180f;
        }
        else
        {
            // getBumpLockAngle. The intake is at the front. With it down the robot must cross intake-last, so the
            // intake faces away from the direction of travel along the field.
            bool intakeDown = CurrentIntakeCodeAngle() < intakeDownAngle;
            bool towardPlusX = !intakeDown || v.x < -bumpTravelDeadband;   // +-45
            bool towardMinusX = !intakeDown || v.x > bumpTravelDeadband;   // +-135
            if (!towardPlusX && !towardMinusX) towardPlusX = towardMinusX = true;
            targetHeading = NearestDiagonal(heading, towardPlusX, towardMinusX);
        }

        // Heading lock replaces the driver's turning, like the robot code's rotation PID.
        Vector3 targetFwd = field.TransformDirection(
            new Vector3(Mathf.Cos(targetHeading * Mathf.Deg2Rad), 0f, Mathf.Sin(targetHeading * Mathf.Deg2Rad)));
        Vector3 fwd = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
        float yawError = Vector3.SignedAngle(fwd, Vector3.ProjectOnPlane(targetFwd, Vector3.up), Vector3.up);
        float maxOmega = DriveController.GetMaxOmega() * mp;
        float omega = Mathf.Abs(yawError) < rotationAlignTolerance
            ? 0f
            : Mathf.Clamp(assistRotationKp * yawError, -maxOmega, maxOmega);
        DriveController.TurnAssist(omega, true);  // deg/s, positive = Unity yaw (clockwise from above)

        if (_assistMode != AssistMode.Trench) return;

        // Trench centring replaces the driver's speed across the field and keeps their speed along it.
        if (!DriveTicksAfterRobot()) return;

        float centre = (p.z >= 0f ? 1f : -1f) * (fieldHalfWidth - trenchOpeningWidth / 2f);
        float error = centre - p.z;
        float maxSpeed = DriveController.GetMaxVelocity() * mp;
        float across = Mathf.Abs(error) < trenchAlignTolerance
            ? 0f
            : Mathf.Clamp(assistTranslationKp * error, -maxSpeed, maxSpeed);
        Vector3 world = field.TransformDirection(new Vector3(driver.x, 0f, across));
        DriveController.OverrideInput(world.x, world.z, 0f, DriveController.DrivePerspective.FieldOriented);
    }

    /// <summary>
    /// The trench override needs this script to run before the DriveController in each physics step. Unity
    /// doesn't fix the order of two scripts on one object, so check it once: an override shows up in
    /// GetTargetWorldVelocity only while the drive still has to run. If the drive runs first, the probe
    /// moves the robot at 1 mm/s for one step and the trench lock keeps only its heading.
    /// </summary>
    private bool DriveTicksAfterRobot()
    {
        if (_driveOrder == 0)
        {
            DriveController.OverrideInput(DriveOrderProbeSpeed, 0f, 0f, DriveController.DrivePerspective.RobotRelative);
            float probe = DriveController.GetTargetWorldVelocity().magnitude;
            _driveOrder = Mathf.Abs(probe - DriveOrderProbeSpeed) < 1e-5f ? 1 : -1;
            if (_driveOrder < 0)
                Debug.LogWarning("Robot5885: the DriveController runs before the robot script, so the trench " +
                                 "lock only holds the heading.");
        }
        return _driveOrder > 0;
    }

    /// <summary>
    /// ControllerUtil.sprintToggle, which turns the assist off: the click starts a sprint and it lasts until the
    /// drive stick is back within 0.2 of centre. The mod can't read the stick, so "centre" is a commanded speed
    /// below what 0.2 of stick gives with the current multipliers.
    /// </summary>
    private void UpdateSprint(Vector3 driverVelocity, float mp)
    {
        if (SprintHeld)
        {
            _sprinting = true;
            return;
        }
        float neutralSpeed = Mathf.Pow(SprintNeutralStick, MoveSpeedExponent) *
                             DriveController.GetMaxVelocity() * mp * MoveSpeedMultiplier;
        if (new Vector2(driverVelocity.x, driverVelocity.z).magnitude < neutralSpeed) _sprinting = false;
    }

    /// <summary>Zones.PredictiveXBaseZone along the field, for the zones centred on both trench bar lines.</summary>
    private bool WillReachX(float x, float vx, float depth, float lookahead)
    {
        float half = depth / 2f + robotLengthOverBumpers / 2f;
        float dx = vx * lookahead;
        for (int side = -1; side <= 1; side += 2)
        {
            float xMin = side * trenchBarX - half;
            float xMax = side * trenchBarX + half;
            if (x >= xMin && x <= xMax) return true;
            if (x < xMin && dx >= xMin - x) return true;
            if (x > xMax && dx <= xMax - x) return true;
        }
        return false;
    }

    /// <summary>Trigger.debounce (rising): true once the input has held for driveAssistDebounce.</summary>
    private bool Debounce(ref float timer, bool input)
    {
        timer = input ? timer + Time.fixedDeltaTime : 0f;
        return input && timer >= driveAssistDebounce;
    }

    /// <summary>Angle of the robot's front from field +x toward field +z, deg (-180..180).</summary>
    private float HeadingFromFieldX(Transform field)
    {
        Vector3 fwd = field.InverseTransformDirection(transform.forward);
        return Mathf.Atan2(fwd.z, fwd.x) * Mathf.Rad2Deg;
    }

    /// <summary>GeometryUtil.getNearestRotation over +-45 (intake toward +x) and/or +-135 (intake toward -x).</summary>
    private static float NearestDiagonal(float heading, bool towardPlusX, bool towardMinusX)
    {
        float best = 0f;
        float bestError = float.MaxValue;
        foreach (float candidate in new[] { 45f, -45f, 135f, -135f })
        {
            bool plusX = Mathf.Abs(candidate) < 90f;
            if (plusX ? !towardPlusX : !towardMinusX) continue;
            float error = Mathf.Abs(Mathf.DeltaAngle(heading, candidate));
            if (error < bestError)
            {
                bestError = error;
                best = candidate;
            }
        }
        return best;
    }
}
