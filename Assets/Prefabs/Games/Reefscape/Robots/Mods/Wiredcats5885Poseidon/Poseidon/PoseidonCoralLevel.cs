using UnityEngine;

/// <summary>Everything that differs between coral levels. The release vector is in the coral claw target's local axes.</summary>
[CreateAssetMenu(fileName = "CoralLevel", menuName = "Games/Reefscape/Wiredcats5885Poseidon/PoseidonCoralLevel", order = 1)]
public class PoseidonCoralLevel : ScriptableObject
{
    public PoseidonSetpoint score;
    [Tooltip("Pose the arm moves to while placing. Same as score for L1")]
    public PoseidonSetpoint scored;

    [Tooltip("Robot centre to reef centre, metres")]
    public float reefDistance;
    [Tooltip("Robot centre to face centreline, metres")]
    public float lateralOffset;
    [Tooltip("Degrees the coral turns about the claw wheels so it lines up with the branch")]
    public float coralPitch;

    [Tooltip("Seconds between starting the placing move and releasing the coral")]
    public float releaseDelay;
    public Vector3 releaseForce;
    [Tooltip("Seconds the release force is applied. 0 = just let go")]
    public float releaseTime;
    [Tooltip("The release force stops above this speed, m/s")]
    public float releaseMaxSpeed;
}
