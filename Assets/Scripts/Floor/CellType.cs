/// <summary>Static cell types. Desks are not cells: they are movable objects (see <see cref="Desk"/>).</summary>
public enum CellType : byte
{
    Floor,
    /// <summary>Blocks the player and destroys zombies.</summary>
    Wall,
    /// <summary>Blocks the player, zombies pass through.</summary>
    Glass,
}
