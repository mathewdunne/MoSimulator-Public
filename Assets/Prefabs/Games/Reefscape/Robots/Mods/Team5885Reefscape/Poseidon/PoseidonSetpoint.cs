using UnityEngine;

/// <summary>One superstructure pose, in the robot code's units (SuperStructureState.java).</summary>
[CreateAssetMenu(fileName = "Setpoint", menuName = "Games/Reefscape/Team5885Reefscape/PoseidonSetpoint", order = 0)]
public class PoseidonSetpoint : ScriptableObject
{
    [Tooltip("Carriage height above its lowest point, metres")]
    public float elevatorHeight;
    [Tooltip("Degrees from horizontal: 0 = forward, -90 = straight down, + = up")]
    public float armAngle;
}
