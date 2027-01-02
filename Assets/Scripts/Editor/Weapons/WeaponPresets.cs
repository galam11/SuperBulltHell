using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Starting points for new weapons in the Weapon Builder. A preset only fills a new asset; edit the asset after that.</summary>
public static class WeaponPresets
{
    public const string WeaponDir = "Assets/Settings/Weapons";

    public class Preset
    {
        public string Name;
        /// <summary>Name of its picture in <see cref="ModelPictureMaker.PictureDir"/>, and of the model <see cref="WeaponSetup"/> draws it from.</summary>
        public string Model;
        public Action<WeaponDefinition> Fill;
    }

    public static readonly List<Preset> All = new()
    {
        // Same shooting numbers as the gun the game had before weapons were assets.
        new Preset { Name = "Pistol", Model = "Pistol", Fill = w =>
        {
            w.length = 0.55f; w.ammo = 6; w.cooldown = 0.2f; w.bulletPierce = 3; w.timePush = 0.6f; w.timePushSeconds = 0.5f;
            w.gripPoint = new(0.18f, 0.36f); w.muzzlePoint = new(1f, 0.89f);
        } },
        new Preset { Name = "Revolver", Model = "Revolver", Fill = w =>
        {
            w.length = 0.65f; w.ammo = 5; w.cooldown = 0.45f; w.bulletPierce = 5; w.bulletSpeed = 28f; w.bulletDeskDamage = 3; w.bulletScale = 1.3f;
            w.timePush = 0.8f; w.timePushSeconds = 0.6f; w.gripPoint = new(0.15f, 0.35f); w.muzzlePoint = new(1f, 0.8f);
        } },
        new Preset { Name = "Shotgun", Model = "Shotgun", Fill = w =>
        {
            w.length = 1.1f; w.ammo = 4; w.cooldown = 0.7f; w.bulletsPerShot = 7; w.spreadAngle = 36f; w.randomAngle = 2f; w.bulletRange = 6f;
            w.bulletDeskDamage = 1; w.bulletScale = 0.8f; w.timePush = 1f; w.timePushSeconds = 0.9f;
            w.gripPoint = new(0.32f, 0.62f); w.muzzlePoint = new(1f, 0.84f);
        } },
        new Preset { Name = "Burst Rifle", Model = "Rifle", Fill = w =>
        {
            w.length = 1.15f; w.ammo = 12; w.cooldown = 0.4f; w.shotsPerTrigger = 3; w.burstInterval = 0.07f; w.randomAngle = 1.5f;
            w.bulletSpeed = 26f; w.bulletDeskDamage = 1; w.timePush = 0.6f; w.timePushSeconds = 0.45f;
            w.gripPoint = new(0.27f, 0.58f); w.muzzlePoint = new(1f, 0.79f);
        } },
        new Preset { Name = "SMG", Model = "P90", Fill = w =>
        {
            w.length = 0.8f; w.ammo = 24; w.fireMode = WeaponFireMode.Automatic; w.cooldown = 0.08f; w.randomAngle = 7f;
            w.bulletRange = 14f; w.bulletDeskDamage = 1; w.bulletScale = 0.8f; w.timePush = 0.45f; w.timePushSeconds = 0.25f;
            w.gripPoint = new(0.46f, 0.31f); w.muzzlePoint = new(1f, 0.53f);
        } },
        new Preset { Name = "Sniper Rifle", Model = "SniperRifle", Fill = w =>
        {
            w.length = 1.4f; w.ammo = 3; w.cooldown = 1f; w.bulletPierce = 20; w.bulletSpeed = 45f; w.bulletRange = 40f; w.bulletDeskDamage = 6;
            w.timePush = 1f; w.timePushSeconds = 1.2f; w.gripPoint = new(0.23f, 0.38f); w.muzzlePoint = new(1f, 0.6f);
        } },
    };

    /// <summary>Create a weapon asset from a preset, with a free name.</summary>
    public static WeaponDefinition Create(Preset preset)
    {
        Directory.CreateDirectory(WeaponDir);
        var weapon = ScriptableObject.CreateInstance<WeaponDefinition>();
        preset.Fill(weapon);
        weapon.picture = AssetDatabase.LoadAssetAtPath<Sprite>($"{ModelPictureMaker.PictureDir}/{preset.Model}.png");
        AssetDatabase.CreateAsset(weapon, AssetDatabase.GenerateUniqueAssetPath($"{WeaponDir}/{preset.Name}.asset"));
        AssetDatabase.SaveAssets();
        return weapon;
    }
}
