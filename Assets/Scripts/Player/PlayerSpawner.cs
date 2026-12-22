using UnityEngine;

/// <summary>
/// Puts the player at a floor's entrance: teleports without the jump counting as movement,
/// lets them shoot again and frames the camera. The weapon and its ammo carry over from floor to floor.
/// </summary>
public class PlayerSpawner : MonoBehaviour
{
    [SerializeField] PlayerMovement player;
    [SerializeField] PlayerShooter shooter;
    [SerializeField] CameraRig cameraRig;

    public PlayerMovement Player => player;

    public void Spawn(FloorGrid grid)
    {
        // Disable/enable resets PlayerMovement's speed measurement, so the teleport
        // does not read as a huge step that would unfreeze time.
        player.enabled = false;
        player.transform.position = FloorGrid.Center(grid.Entrance);
        player.enabled = true;

        if (shooter != null) shooter.CanShoot = true;
        if (cameraRig != null) cameraRig.Frame(grid.Bounds, player.transform);
    }
}
