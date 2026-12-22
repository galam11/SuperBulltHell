using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// A small shooting range drawn with IMGUI: aim with the mouse, click to shoot at a crowd of zombies. Uses the game's
/// <see cref="WeaponFirer"/> and time rules, with the player standing still, so it shows what every shot costs in time.
/// </summary>
public class WeaponPreview
{
    const int RoomWidth = 16, RoomHeight = 8;
    const float StepSeconds = 1f / 120f;
    const float ZombieSpeed = 1.6f, ZombieGap = 0.75f, ReloadSeconds = 1f;
    const float BulletRadius = 0.1f, HandDistance = 0.25f;

    struct Bullet
    {
        public Vector2 Position, Direction;
        public float RangeLeft;
        public int PierceLeft;
    }

    static readonly Color FloorColor = new(0.17f, 0.18f, 0.21f), ZombieColor = new(0.5f, 0.78f, 0.35f);
    static readonly Color PlayerColor = new(0.35f, 0.65f, 1f), RangeColor = new(1f, 1f, 1f, 0.12f), PushColor = new(1f, 0.6f, 0.25f);
    static readonly Vector2 Player = new(1.5f, RoomHeight * 0.5f);

    readonly WeaponDefinition weapon;
    readonly float zombieRadius;
    readonly float slowScale = 0.2f, fullScale = 1f, blendSpeed = 12f;
    readonly AnimationCurve falloff = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);
    readonly List<Vector2> zombies = new();
    readonly List<Bullet> bullets = new();
    readonly List<Vector2> directions = new();
    WeaponFirer firer;
    Vector2 aim = Vector2.right;
    bool pressed, held;
    float leftover, pulseAge, emptyFor;

    public int Kills { get; private set; }
    public int Ammo => firer.Ammo;
    public float TimeScale { get; private set; }

    public WeaponPreview(WeaponDefinition weapon)
    {
        this.weapon = weapon;
        // The open scene's time tuning, if there is one.
        var time = Object.FindAnyObjectByType<TimeManager>();
        if (time != null) (slowScale, fullScale, blendSpeed) = (time.SlowTimeScale, time.FullTimeScale, time.BlendSpeed);
        var pulse = Object.FindAnyObjectByType<TimePulseEffector>();
        if (pulse != null) falloff = pulse.Falloff;
        var horde = AssetDatabase.LoadAssetAtPath<HordeSettings>("Assets/Settings/Game/HordeSettings.asset");
        zombieRadius = horde != null ? horde.HitRadius : 0.2f;
        Restart();
    }

    public void Restart()
    {
        firer = new WeaponFirer(weapon, weapon.ammo);
        bullets.Clear();
        zombies.Clear();
        for (float x = 7f; x < RoomWidth; x += ZombieGap)
            for (float y = 1f; y <= RoomHeight - 1f; y += ZombieGap)
                zombies.Add(new Vector2(x, y));
        TimeScale = slowScale;
        pulseAge = float.PositiveInfinity;
        emptyFor = 0f;
        Kills = 0;
    }

    /// <summary>World seconds one trigger pull adds while the player stands still.</summary>
    public float WorldSecondsPerTrigger()
    {
        float scale = slowScale, extra = 0f, sinceShot = float.PositiveInfinity, nextShot = 0f;
        int shotsLeft = weapon.shotsPerTrigger;
        float end = weapon.timePushSeconds + weapon.shotsPerTrigger * weapon.burstInterval + 1f;
        for (float t = 0f; t < end; t += StepSeconds)
        {
            if (shotsLeft > 0 && t >= nextShot)
            {
                shotsLeft--;
                nextShot += weapon.burstInterval;
                sinceShot = 0f;
            }
            scale = NextTimeScale(scale, sinceShot, StepSeconds);
            extra += (scale - slowScale) * StepSeconds;
            sinceShot += StepSeconds;
        }
        return extra;
    }

    float NextTimeScale(float scale, float sinceShot, float real)
    {
        float push = TimePulseEffector.At(sinceShot, weapon.timePush, weapon.timePushSeconds, falloff);
        return TimeManager.Blend(scale, Mathf.Lerp(slowScale, fullScale, push), blendSpeed, real);
    }

    public void Fire() => pressed = true;

    /// <summary>Run the range for this much real time.</summary>
    public void Advance(float realSeconds)
    {
        for (leftover += realSeconds; leftover >= StepSeconds; leftover -= StepSeconds)
        {
            Step(StepSeconds);
            pressed = false;
        }
    }

    void Step(float real)
    {
        int shots = firer.Advance(real, pressed, held);
        for (int i = 0; i < shots; i++) Shoot();
        if (firer.Ammo <= 0 && (emptyFor += real) > ReloadSeconds)
        {
            firer = new WeaponFirer(weapon, weapon.ammo); // the game throws it away; the range hands out a new one
            emptyFor = 0f;
        }

        TimeScale = NextTimeScale(TimeScale, pulseAge, real);
        pulseAge += real;
        for (int i = 0; i < zombies.Count; i++)
        {
            var zombie = zombies[i];
            zombie.x -= ZombieSpeed * TimeScale * real;
            if (zombie.x < 0f) zombie.x += RoomWidth; // walks in again from the right
            zombies[i] = zombie;
        }
        MoveBullets(real);
        if (zombies.Count == 0) Restart();
    }

    void Shoot()
    {
        pulseAge = 0f;
        Vector2 start = WeaponView.Muzzle(weapon, Player + aim * HandDistance, aim) - aim * Mathf.Max(0f, weapon.GripToMuzzle.x);
        WeaponFirer.BulletDirections(weapon, aim, directions);
        foreach (var direction in directions)
            bullets.Add(new Bullet { Position = start, Direction = direction, RangeLeft = weapon.bulletRange, PierceLeft = weapon.bulletPierce });
    }

    void MoveBullets(float real)
    {
        float reach = BulletRadius * weapon.bulletScale + zombieRadius;
        for (int b = bullets.Count - 1; b >= 0; b--)
        {
            var bullet = bullets[b];
            float distance = Mathf.Min(weapon.bulletSpeed * real, bullet.RangeLeft);
            bullet.Position += bullet.Direction * distance;
            bullet.RangeLeft -= distance;
            for (int i = zombies.Count - 1; i >= 0 && bullet.PierceLeft > 0; i--)
            {
                if ((zombies[i] - bullet.Position).sqrMagnitude > reach * reach) continue;
                zombies.RemoveAt(i);
                Kills++;
                bullet.PierceLeft--;
            }
            var p = bullet.Position;
            bool outside = p.x < 0f || p.y < 0f || p.x > RoomWidth || p.y > RoomHeight;
            if (outside || bullet.PierceLeft <= 0 || bullet.RangeLeft <= 0f) bullets.RemoveAt(b);
            else bullets[b] = bullet;
        }
    }

    public void OnGUI(Rect area)
    {
        float scale = Mathf.Min(area.width / RoomWidth, area.height / RoomHeight);
        var room = new Rect(area.center.x - RoomWidth * scale * 0.5f, area.y, RoomWidth * scale, RoomHeight * scale);
        HandleMouse(room, scale);
        if (Event.current.type != EventType.Repaint) return;

        GUI.BeginClip(room); // the range cone may be longer than the room
        Vector2 ToGui(Vector2 p) => new(p.x * scale, (RoomHeight - p.y) * scale);
        void Disc(Vector2 at, float radius) => Handles.DrawSolidDisc(ToGui(at), Vector3.forward, radius * scale);

        EditorGUI.DrawRect(new Rect(0f, 0f, room.width, room.height), FloorColor);
        Vector2 hand = Player + aim * HandDistance;
        float spread = weapon.bulletsPerShot > 1 ? weapon.spreadAngle : 0f;
        float cone = Mathf.Max(1f, spread + 2f * weapon.randomAngle);
        Vector2 edge = Quaternion.Euler(0f, 0f, cone * 0.5f) * aim;
        Handles.color = RangeColor;
        Handles.DrawSolidArc(ToGui(hand), Vector3.forward, new Vector3(edge.x, -edge.y), cone, weapon.bulletRange * scale);

        Handles.color = ZombieColor;
        foreach (var zombie in zombies) Disc(zombie, zombieRadius);
        Handles.color = PlayerColor;
        Disc(Player, 0.22f);
        Handles.color = weapon.bulletColor;
        foreach (var bullet in bullets) Disc(bullet.Position, BulletRadius * weapon.bulletScale);
        if (firer.Ammo > 0) DrawWeapon(ToGui(hand), scale);

        EditorGUI.DrawRect(new Rect(0f, room.height - 5f, room.width * Mathf.InverseLerp(slowScale, fullScale, TimeScale), 5f), PushColor);
        GUI.EndClip();
    }

    void HandleMouse(Rect room, float scale)
    {
        var e = Event.current;
        int id = GUIUtility.GetControlID(FocusType.Passive);
        bool dragging = GUIUtility.hotControl == id, inside = room.Contains(e.mousePosition);
        if (dragging || inside)
        {
            Vector2 toMouse = new Vector2((e.mousePosition.x - room.x) / scale, (room.yMax - e.mousePosition.y) / scale) - Player;
            if (toMouse.sqrMagnitude > 0.01f) aim = toMouse.normalized;
        }
        if (e.type == EventType.MouseDown && e.button == 0 && inside)
        {
            GUIUtility.hotControl = id;
            pressed = held = true;
            e.Use();
        }
        else if (dragging && e.rawType == EventType.MouseUp)
        {
            GUIUtility.hotControl = 0;
            held = false;
            e.Use();
        }
        else if (dragging && e.type == EventType.MouseDrag) e.Use();
    }

    void DrawWeapon(Vector2 hand, float scale)
    {
        Vector2 size = weapon.WorldSize * scale;
        bool left = aim.x < 0f;
        float gripFromTop = left ? weapon.gripPoint.y : 1f - weapon.gripPoint.y;
        var rect = new Rect(hand.x - weapon.gripPoint.x * size.x, hand.y - gripFromTop * size.y, size.x, size.y);
        var old = GUI.matrix;
        GUIUtility.RotateAroundPivot(-Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg, hand);
        WeaponPictureGUI.Draw(rect, weapon, left);
        GUI.matrix = old;
    }
}
