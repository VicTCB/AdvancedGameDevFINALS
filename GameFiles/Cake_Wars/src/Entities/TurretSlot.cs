using System.Numerics;

namespace CakeWars;

public class TurretSlot
{
    public Vector2 RelativeOffset;
    public bool Unlocked;
    public bool HasTurret;
    public int Tier = 1;
    public TurretType Type;
    public string Name = "";
    public float Range;
    public float Damage;
    public float Cooldown;
    public float CooldownTimer;
    public bool IsFlamethrower;

    // Dynamic Aiming & Recoil
    public float CurrentAngle = 0f;
    public float RecoilOffset = 0f;
}