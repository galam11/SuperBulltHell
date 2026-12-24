using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A weapon in use: its remaining ammo, cooldown and burst. Plain C# on real time: feed it the trigger and it says how many
/// shots go off. The game (<see cref="PlayerShooter"/>) and the Weapon Builder's preview use the same one.
/// </summary>
public class WeaponFirer
{
    public WeaponDefinition Weapon { get; }
    public int Ammo { get; private set; }

    float cooldownLeft, burstTimer;
    int burstLeft;

    public WeaponFirer(WeaponDefinition weapon, int ammo)
    {
        Weapon = weapon;
        Ammo = Mathf.Max(0, ammo);
    }

    /// <summary>Move <paramref name="realSeconds"/> forward and return how many shots leave the weapon now.</summary>
    public int Advance(float realSeconds, bool pressed, bool held)
    {
        cooldownLeft = Mathf.Max(0f, cooldownLeft - realSeconds);
        if (burstLeft > 0) burstTimer -= realSeconds;
        else if (cooldownLeft <= 0f && (pressed || held && Weapon.fireMode == WeaponFireMode.Automatic))
        {
            burstLeft = Weapon.shotsPerTrigger;
            burstTimer = 0f;
        }

        int shots = 0;
        while (burstLeft > 0 && burstTimer <= 0f && Ammo > 0)
        {
            shots++;
            Ammo--;
            burstLeft--;
            burstTimer += Mathf.Max(0.01f, Weapon.burstInterval);
            if (burstLeft == 0) cooldownLeft = Weapon.cooldown;
        }
        if (Ammo <= 0) burstLeft = 0;
        return shots;
    }

    public void AddAmmo(int bullets) => Ammo = Mathf.Clamp(Ammo + bullets, 0, Weapon.ammo);

    /// <summary>Drop what is left of a burst (floor transitions).</summary>
    public void CancelBurst() => burstLeft = 0;

    /// <summary>Directions of the bullets of one shot: an even fan over the spread angle plus the random error.</summary>
    public static void BulletDirections(WeaponDefinition weapon, Vector2 aim, List<Vector2> directions)
    {
        directions.Clear();
        int count = Mathf.Max(1, weapon.bulletsPerShot);
        for (int i = 0; i < count; i++)
        {
            float angle = count > 1 ? Mathf.Lerp(-0.5f, 0.5f, i / (count - 1f)) * weapon.spreadAngle : 0f;
            angle += Random.Range(-weapon.randomAngle, weapon.randomAngle);
            directions.Add(Quaternion.Euler(0f, 0f, angle) * aim);
        }
    }
}
