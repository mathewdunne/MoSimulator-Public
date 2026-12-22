using Games.Reefscape.FieldScripts;
using Games.Reefscape.Scoring.Scorers;
using RobotFramework.Controllers.Drivetrain;
using UnityEngine;

/// <summary>
/// Drives to whatever field pose Poseidon asks for. ReefscapeAutoAlign can only target a branch while a shoulder button
/// is held; the real robot also aligns to reef faces, the net and the processor.
/// </summary>
public class PoseidonAutoAlign : AutoAlign
{
    [Header("Poseidon")]
    [SerializeField] private AimControl aimControl = AimControl.Predictive;
    [Tooltip("Metres / degrees, as DriveCommands.java")]
    [SerializeField] private float positionTolerance = 0.02f;
    [SerializeField] private float rotationTolerance = 1.5f;
    [Tooltip("Used for algae and the net")]
    [SerializeField] private float loosePositionTolerance = 0.06f;
    [SerializeField] private float looseRotationTolerance = 4.5f;
    [SerializeField] private float settleTime = 0.1f;
    [Tooltip("Reef pipe to face centreline on the sim field, metres. Only used to find the closest branch")]
    [SerializeField] private float pipeOffset = 0.164f;

    private Vector2 _target;
    private float _heading;
    private bool _loose;
    private float _settled;

    public bool Active { get; private set; }

    /// <summary>True once the robot has stayed within tolerance of the target for the settle time.</summary>
    public bool AtTarget => Active && _settled >= settleTime;

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (!Active) return;

        AlignPosition(_target.x, _target.y, _heading, aimControl);

        bool inTolerance = GetPositionError() <= (_loose ? loosePositionTolerance : positionTolerance) &&
                           Mathf.Abs(GetRotationError()) <= (_loose ? looseRotationTolerance : rotationTolerance);
        _settled = inTolerance ? _settled + Time.fixedDeltaTime : 0f;
    }

    /// <param name="position">Robot centre on the field; y is ignored.</param>
    /// <param name="forward">Direction the front of the robot should face.</param>
    public void SetTarget(Vector3 position, Vector3 forward, bool loose = false)
    {
        _target = new Vector2(position.x, position.z);
        _heading = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
        _loose = loose;
        _settled = 0f;
        Active = true;
    }

    /// <summary>Faces the reef, square to a face.</summary>
    /// <param name="distance">Robot centre to reef centre.</param>
    /// <param name="lateral">Offset from the face centreline, positive towards the face's LeftNode.</param>
    public void SetReefTarget(Reef reef, AlignNode face, float distance, float lateral, bool loose = false)
    {
        // The face's forward points away from the reef, and LeftNode is on its +right side.
        var facing = face.transform;
        SetTarget(reef.transform.position + facing.forward * distance + facing.right * lateral, -facing.forward, loose);
    }

    public void Stop()
    {
        Active = false;
        _settled = 0f;
    }

    public AlignNode ClosestFace(Reef reef)
    {
        AlignNode closest = null;
        float best = float.MaxValue;
        foreach (var face in reef.GetComponentsInChildren<AlignNode>())
        {
            float distance = (face.transform.position - transform.position).sqrMagnitude;
            if (distance >= best) continue;
            best = distance;
            closest = face;
        }

        return closest;
    }

    /// <summary>
    /// Closest branch on either pipe. If it is already scored at this level and the other pipe of the same face is not,
    /// takes the other pipe.
    /// </summary>
    public AlignNode ClosestBranch(Reef reef, int level, out bool leftNode)
    {
        AlignNode closest = null;
        leftNode = false;
        float best = float.MaxValue;
        foreach (var face in reef.GetComponentsInChildren<AlignNode>())
        {
            for (int side = 0; side < 2; side++)
            {
                float distance = (Pipe(face, side == 0) - transform.position).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                closest = face;
                leftNode = side == 0;
            }
        }

        // The trough (L1) has no single slot to fill.
        if (closest != null && level > 1 && IsScored(reef, Pipe(closest, leftNode), level) &&
            !IsScored(reef, Pipe(closest, !leftNode), level))
        {
            leftNode = !leftNode;
        }

        return closest;
    }

    /// <summary>Which node a left/right button means. Same rule as ReefscapeAutoAlign, including perspective mode.</summary>
    public static bool IsLeftNode(AlignNode face, bool alignLeft, bool perspective, GameObject camera)
    {
        if (!perspective || camera == null) return alignLeft;
        bool farSide = Vector3.Dot(camera.transform.forward, face.transform.forward) > 0f;
        return alignLeft != farSide;
    }

    private Vector3 Pipe(AlignNode face, bool leftNode)
    {
        return face.transform.position + face.transform.right * (leftNode ? pipeOffset : -pipeOffset);
    }

    private static bool IsScored(Reef reef, Vector3 pipe, int level)
    {
        ReefPoleScorer closest = null;
        float best = float.MaxValue;
        foreach (var pole in reef.GetComponentsInChildren<ReefPoleScorer>())
        {
            float distance = (pole.transform.position - pipe).sqrMagnitude;
            if (distance >= best) continue;
            best = distance;
            closest = pole;
        }

        return closest != null && closest.GetScoredHeights()[4 - level]; // ordered L4, L3, L2
    }
}
