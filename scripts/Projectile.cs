using Godot;
using System.Collections.Generic;

namespace Spellcasters;

public partial class Projectile : RigidBody3D
{
    private const double ArenaCollisionGraceSeconds = 0.16;
    private const float WindFullInfluenceStrength = 5.8f;
    private const float WindFullInfluenceTurnDegreesPerSecond = 36.0f;
    private const string SparkSheetPath = "res://assets/sprites/projectiles/fire_anim.png";
    private const string FireSparkTrailPath = "res://assets/sprites/projectiles/fire_sparks.png";
    private const string IceShardPath = "res://assets/sprites/projectiles/ice_shard.png";
    private const int SparkFrameWidth = 134;
    private const int SparkFrameHeight = 126;
    private const int SparkFrameCount = 16;
    private const int SparkColumns = 4;
    private const double SparkFrameSeconds = 0.045;

    public delegate void ProjectileResolvedEventHandler(Projectile projectile, MageController? hitMage);

    public event ProjectileResolvedEventHandler? Resolved;
    public event ProjectileResolvedEventHandler? PiercedMage;

    public MageController OwnerMage { get; set; } = null!;
    public WeaponType Weapon { get; set; }
    public ProjectileKind Kind { get; set; } = ProjectileKind.FireSpark;
    public int Damage { get; set; } = 10;
    public bool AllowWallBounce { get; set; }
    public bool IgnoreOwnerTeam { get; set; }
    public int SurfaceBounces { get; set; } = -1;
    public Vector3 WindAcceleration { get; set; }
    public bool GhostWorldCollisionEnabled { get; private set; }

    private bool _resolved;
    private double _life;
    private double _sparkAnimationTime;
    private double _ignoreSurfaceCollisionUntil;
    private int _surfaceBouncesRemaining;
    private int _sparkAnimationFrame;
    private Vector3 _previousPosition;
    private Node3D? _sparkVisualRoot;
    private Sprite3D? _sparkSprite;
    private Label3D? _ghostModeLabel;
    private bool _animateSparkSprite;
    private GpuParticles3D _trail = null!;
    private readonly HashSet<ulong> _piercedMageIds = new();

    public override void _Ready()
    {
        AddToGroup("projectiles");
        ContactMonitor = true;
        MaxContactsReported = 4;
        CollisionLayer = 4;
        CollisionMask = Kind switch
        {
            ProjectileKind.GhostSpear => 2u,
            ProjectileKind.DaliaSword => 1u,
            _ => 1u | 2u
        };
        GravityScale = Kind == ProjectileKind.GhostSpear ? 0.55f : 1.0f;
        ContinuousCd = true;
        PhysicsMaterialOverride = IsMarkerProjectile
            ? new PhysicsMaterial { Bounce = 0.0f, Friction = 1.0f }
            : new PhysicsMaterial { Bounce = 0.62f, Friction = 0.08f };
        BodyEntered += OnBodyEntered;
        _previousPosition = GlobalPosition;
        AddCollisionExceptionWith(OwnerMage);

        if (Kind == ProjectileKind.IceMarker)
            CreateIceMarkerVisual();
        else if (Kind == ProjectileKind.IceShard)
            CreateIceShardVisual();
        else if (Kind is ProjectileKind.FireSpark or ProjectileKind.FireMeteor)
            CreateFireSpriteVisual();
        else if (IsArrowProjectile())
            CreateArrowVisual();
        else if (Kind == ProjectileKind.DaliaSword)
            CreateSwordVisual();
        else if (IsScytheProjectile())
            CreateScytheVisual();
        else if (IsHealerProjectile())
            CreateHealerVisual();
        else if (IsSpearProjectile())
            CreateSpearVisual();
        else
            CreateMeshVisual();

        var shape = new CollisionShape3D
        {
            Shape = new SphereShape3D { Radius = RadiusForWeapon() }
        };
        AddChild(shape);

        if (UsesFireTrail())
        {
            _trail = CreateFireSparkTrail();
            AddChild(_trail);
        }

        _surfaceBouncesRemaining = SurfaceBounces >= 0 ? SurfaceBounces : AllowWallBounce ? 1 : 0;
        if (Kind == ProjectileKind.GhostSpear)
            SetGhostWorldCollision(false);
    }

    public void SetGhostWorldCollision(bool enabled)
    {
        if (Kind != ProjectileKind.GhostSpear)
            return;

        GhostWorldCollisionEnabled = enabled;
        CollisionMask = enabled ? 1u | 2u : 2u;
        GravityScale = enabled ? 0.75f : 0.38f;
        LinearDamp = enabled ? 0.04f : 0.0f;
        UpdateGhostModeVisual();
    }

    public void CancelWithoutResolution()
    {
        if (_resolved)
            return;

        _resolved = true;
        QueueFree();
    }

    public override void _PhysicsProcess(double delta)
    {
        ApplyWindInfluence((float)delta);
        _life += delta;
        UpdateSparkAnimation(delta);
        UpdateSparkOrientation();

        if (IsMarkerProjectile)
            CheckMarkerSurfaceSweep();
        if (Kind == ProjectileKind.GhostSpear && !GhostWorldCollisionEnabled)
            CheckGhostHardGroundSweep();
        CheckMageSweep();
        _previousPosition = GlobalPosition;

        var killY = Kind == ProjectileKind.GhostSpear && !GhostWorldCollisionEnabled ? -12.0f : -2.0f;
        if (GlobalPosition.Y < killY || _life > 9.0)
            Resolve(null);
    }

    private void ApplyWindInfluence(float delta)
    {
        var horizontalWind = new Vector3(WindAcceleration.X, 0.0f, WindAcceleration.Z);
        var horizontalVelocity = new Vector3(LinearVelocity.X, 0.0f, LinearVelocity.Z);
        if (horizontalWind.LengthSquared() < 0.001f || horizontalVelocity.LengthSquared() < 0.001f)
            return;

        var influence01 = Mathf.Clamp(horizontalWind.Length() / WindFullInfluenceStrength, 0.0f, 1.0f);
        var maxTurn = Mathf.DegToRad(WindFullInfluenceTurnDegreesPerSecond) * influence01 * delta;
        var speed = horizontalVelocity.Length();
        var currentDirection = horizontalVelocity.Normalized();
        var targetDirection = horizontalWind.Normalized();
        var angle = Mathf.Acos(Mathf.Clamp(currentDirection.Dot(targetDirection), -1.0f, 1.0f));

        if (angle <= 0.0001f)
            return;

        var turn01 = Mathf.Min(1.0f, maxTurn / angle);
        var newDirection = currentDirection.Slerp(targetDirection, turn01).Normalized();
        LinearVelocity = new Vector3(newDirection.X * speed, LinearVelocity.Y, newDirection.Z * speed);
    }

    private void OnBodyEntered(Node body)
    {
        if (_resolved)
            return;

        if (body is MageController mage && IsEnemyMage(mage))
        {
            if (TryPierceMage(mage))
                return;
            Resolve(mage);
            return;
        }

        var parentMage = body.GetParent() as MageController;
        if (parentMage != null && IsEnemyMage(parentMage))
        {
            if (TryPierceMage(parentMage))
                return;
            Resolve(parentMage);
            return;
        }

        var hitSurface = body.IsInGroup("walls") || body.IsInGroup("arena");
        if (!hitSurface || _life < MarkerCollisionGraceSeconds() || _life < _ignoreSurfaceCollisionUntil)
            return;

        if (IsMarkerProjectile)
        {
            Resolve(null);
            return;
        }

        if (_surfaceBouncesRemaining > 0)
        {
            _surfaceBouncesRemaining--;
            _ignoreSurfaceCollisionUntil = _life + 0.14;
            return;
        }

        Resolve(null);
    }

    private void CreateMeshVisual()
    {
        var mesh = new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = RadiusForWeapon(), Height = RadiusForWeapon() * 2f },
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = ColorForWeapon(),
                EmissionEnabled = true,
                Emission = ColorForWeapon(),
                EmissionEnergyMultiplier = 1.6f
            }
        };
        AddChild(mesh);
    }

    private GpuParticles3D CreateFireSparkTrail()
    {
        var trailScale = Kind == ProjectileKind.FireMeteor ? 1.8f : 1.0f;
        const float trailVisualScale = 0.7f;
        var trailMaterial = new StandardMaterial3D
        {
            AlbedoTexture = GD.Load<Texture2D>(FireSparkTrailPath),
            AlbedoColor = Colors.White,
            EmissionEnabled = true,
            EmissionTexture = GD.Load<Texture2D>(FireSparkTrailPath),
            Emission = new Color(1.0f, 0.46f, 0.08f),
            EmissionEnergyMultiplier = 2.2f,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
        };

        return new GpuParticles3D
        {
            Name = "FireSparkTrail",
            Amount = Kind == ProjectileKind.FireMeteor ? 118 : 70,
            Lifetime = Kind == ProjectileKind.FireMeteor ? 0.78 : 0.58,
            Emitting = true,
            LocalCoords = false,
            DrawPass1 = new QuadMesh
            {
                Size = new Vector2(0.34f * trailScale * trailVisualScale, 0.31f * trailScale * trailVisualScale),
                Material = trailMaterial
            },
            ProcessMaterial = new ParticleProcessMaterial
            {
                Direction = Vector3.Back,
                Spread = 95.0f,
                InitialVelocityMin = 0.35f * trailScale,
                InitialVelocityMax = 3.2f * trailScale,
                Gravity = new Vector3(0.0f, -1.0f, 0.0f),
                DampingMin = 0.25f,
                DampingMax = 1.4f,
                ScaleMin = 0.35f,
                ScaleMax = 1.35f,
                Color = new Color(1.0f, 0.64f, 0.18f, 0.92f)
            }
        };
    }

    private void CreateFireSpriteVisual()
    {
        _sparkVisualRoot = new Node3D { Name = "SparkFireVisualRoot" };
        AddChild(_sparkVisualRoot);
        _animateSparkSprite = true;

        _sparkSprite = CreateSparkSprite("SparkFireSprite");
        _sparkVisualRoot.AddChild(_sparkSprite);

        ApplySparkFrame();
        UpdateSparkOrientation();
    }

    private void CreateIceShardVisual()
    {
        _sparkVisualRoot = new Node3D { Name = "IceShardVisualRoot" };
        AddChild(_sparkVisualRoot);
        _animateSparkSprite = false;

        _sparkSprite = new Sprite3D
        {
            Name = "IceShardSprite",
            Texture = GD.Load<Texture2D>(IceShardPath),
            Billboard = BaseMaterial3D.BillboardModeEnum.Disabled,
            RegionEnabled = false,
            PixelSize = Weapon == WeaponType.Meteor ? 0.008f : 0.0065f,
            Modulate = new Color(0.78f, 0.95f, 1.0f)
        };
        _sparkVisualRoot.AddChild(_sparkSprite);
        UpdateSparkOrientation();
    }

    private void CreateIceMarkerVisual()
    {
        var glow = new MeshInstance3D
        {
            Name = "IceMarkerGlow",
            Mesh = new SphereMesh { Radius = 0.34f, Height = 0.68f },
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = new Color(0.18f, 0.76f, 1.0f, 0.48f),
                EmissionEnabled = true,
                Emission = new Color(0.08f, 0.62f, 1.0f),
                EmissionEnergyMultiplier = 3.2f,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha
            }
        };
        AddChild(glow);

        var core = new MeshInstance3D
        {
            Name = "IceMarkerCore",
            Mesh = new SphereMesh { Radius = 0.18f, Height = 0.36f },
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = new Color(0.58f, 0.95f, 1.0f),
                EmissionEnabled = true,
                Emission = new Color(0.28f, 0.88f, 1.0f),
                EmissionEnergyMultiplier = 2.8f
            }
        };
        AddChild(core);
    }

    private void CreateArrowVisual()
    {
        _sparkVisualRoot = new Node3D { Name = "ArrowVisualRoot" };
        AddChild(_sparkVisualRoot);
        if (Kind == ProjectileKind.ScatterArrow)
            _sparkVisualRoot.Scale = Vector3.One * 1.65f;
        _animateSparkSprite = false;

        var arrowColor = Kind == ProjectileKind.PoisonArrow
            ? new Color(0.34f, 1.0f, 0.28f)
            : new Color(0.93f, 0.72f, 0.38f);
        var material = new StandardMaterial3D
        {
            AlbedoColor = arrowColor,
            EmissionEnabled = Kind == ProjectileKind.PoisonArrow,
            Emission = arrowColor,
            EmissionEnergyMultiplier = Kind == ProjectileKind.PoisonArrow ? 1.8f : 0.0f
        };

        var shaft = new MeshInstance3D
        {
            Name = "ArrowShaft",
            Mesh = new CylinderMesh { TopRadius = 0.025f, BottomRadius = 0.025f, Height = 0.9f, RadialSegments = 8 },
            RotationDegrees = new Vector3(0.0f, 0.0f, 90.0f),
            MaterialOverride = material
        };
        _sparkVisualRoot.AddChild(shaft);

        var tip = new MeshInstance3D
        {
            Name = "ArrowTip",
            Position = new Vector3(0.55f, 0.0f, 0.0f),
            Mesh = new CylinderMesh { TopRadius = 0.0f, BottomRadius = 0.085f, Height = 0.24f, RadialSegments = 8 },
            RotationDegrees = new Vector3(0.0f, 0.0f, -90.0f),
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = Kind == ProjectileKind.PoisonArrow ? new Color(0.2f, 0.95f, 0.16f) : new Color(0.75f, 0.75f, 0.68f),
                EmissionEnabled = Kind == ProjectileKind.PoisonArrow,
                Emission = new Color(0.18f, 0.9f, 0.15f),
                EmissionEnergyMultiplier = Kind == ProjectileKind.PoisonArrow ? 2.0f : 0.0f
            }
        };
        _sparkVisualRoot.AddChild(tip);

        var fletching = new MeshInstance3D
        {
            Name = "ArrowFletching",
            Position = new Vector3(-0.48f, 0.0f, 0.0f),
            Mesh = new BoxMesh { Size = new Vector3(0.12f, 0.22f, 0.04f) },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.56f, 0.08f, 0.12f) }
        };
        _sparkVisualRoot.AddChild(fletching);

        UpdateSparkOrientation();
    }

    private void CreateScytheVisual()
    {
        _sparkVisualRoot = new Node3D { Name = "ScytheVisualRoot" };
        AddChild(_sparkVisualRoot);
        _animateSparkSprite = false;

        var bladeColor = Kind == ProjectileKind.ExecutionScythe
            ? new Color(0.85f, 0.02f, 0.08f)
            : new Color(0.82f, 0.84f, 0.9f);
        var glow = Kind == ProjectileKind.ExecutionScythe ? 2.4f : 1.2f;
        var metal = new StandardMaterial3D
        {
            AlbedoColor = bladeColor,
            EmissionEnabled = true,
            Emission = bladeColor,
            EmissionEnergyMultiplier = glow
        };
        var handleMaterial = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.08f, 0.075f, 0.085f),
            EmissionEnabled = Kind == ProjectileKind.ExecutionScythe,
            Emission = new Color(0.35f, 0.0f, 0.02f),
            EmissionEnergyMultiplier = 1.1f
        };

        var count = Kind == ProjectileKind.DualScythe ? 2 : 1;
        for (var i = 0; i < count; i++)
        {
            var y = count == 1 ? 0.0f : (i == 0 ? -0.18f : 0.18f);
            var handle = new MeshInstance3D
            {
                Name = $"ScytheHandle{i}",
                Position = new Vector3(0.0f, y, 0.0f),
                RotationDegrees = new Vector3(0.0f, 0.0f, 90.0f),
                Mesh = new CylinderMesh { TopRadius = 0.035f, BottomRadius = 0.035f, Height = 0.95f, RadialSegments = 8 },
                MaterialOverride = handleMaterial
            };
            _sparkVisualRoot.AddChild(handle);

            var blade = new MeshInstance3D
            {
                Name = $"ScytheBlade{i}",
                Position = new Vector3(0.42f, y + 0.16f, 0.0f),
                RotationDegrees = new Vector3(0.0f, 0.0f, -30.0f),
                Scale = new Vector3(0.18f, 0.55f, 0.04f),
                Mesh = new SphereMesh { Radius = 0.55f, Height = 0.8f },
                MaterialOverride = metal
            };
            _sparkVisualRoot.AddChild(blade);
        }

        UpdateSparkOrientation();
    }

    private void CreateSwordVisual()
    {
        _sparkVisualRoot = new Node3D { Name = "DaliaSwordVisualRoot" };
        AddChild(_sparkVisualRoot);
        _animateSparkSprite = false;

        var steel = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.82f, 0.88f, 0.96f),
            Metallic = 0.72f,
            Roughness = 0.24f
        };
        var gold = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.96f, 0.62f, 0.16f),
            EmissionEnabled = true,
            Emission = new Color(0.72f, 0.28f, 0.04f),
            EmissionEnergyMultiplier = 1.25f
        };

        _sparkVisualRoot.AddChild(new MeshInstance3D
        {
            Name = "Blade",
            Position = new Vector3(0.18f, 0.0f, 0.0f),
            Mesh = new BoxMesh { Size = new Vector3(1.35f, 0.12f, 0.055f) },
            MaterialOverride = steel
        });
        _sparkVisualRoot.AddChild(new MeshInstance3D
        {
            Name = "Tip",
            Position = new Vector3(0.91f, 0.0f, 0.0f),
            RotationDegrees = new Vector3(0.0f, 0.0f, -90.0f),
            Mesh = new CylinderMesh { TopRadius = 0.0f, BottomRadius = 0.11f, Height = 0.28f, RadialSegments = 4 },
            MaterialOverride = steel
        });
        _sparkVisualRoot.AddChild(new MeshInstance3D
        {
            Name = "Guard",
            Position = new Vector3(-0.5f, 0.0f, 0.0f),
            Mesh = new BoxMesh { Size = new Vector3(0.09f, 0.62f, 0.1f) },
            MaterialOverride = gold
        });
        _sparkVisualRoot.AddChild(new MeshInstance3D
        {
            Name = "Grip",
            Position = new Vector3(-0.78f, 0.0f, 0.0f),
            Mesh = new CylinderMesh { TopRadius = 0.055f, BottomRadius = 0.055f, Height = 0.48f, RadialSegments = 8 },
            RotationDegrees = new Vector3(0.0f, 0.0f, 90.0f),
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.18f, 0.07f, 0.035f) }
        });
        UpdateSparkOrientation();
    }

    private void CreateHealerVisual()
    {
        var color = Kind switch
        {
            ProjectileKind.HealerKnockback => new Color(0.62f, 1.0f, 0.36f),
            ProjectileKind.HealerBind => new Color(0.35f, 1.0f, 0.78f),
            ProjectileKind.HealerBindPulse => new Color(0.82f, 1.0f, 0.68f),
            _ => new Color(0.32f, 1.0f, 0.42f)
        };

        var material = new StandardMaterial3D
        {
            AlbedoColor = new Color(color.R, color.G, color.B, 0.78f),
            EmissionEnabled = true,
            Emission = color,
            EmissionEnergyMultiplier = Kind == ProjectileKind.HealerBind ? 2.7f : 2.0f,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha
        };

        AddChild(new MeshInstance3D
        {
            Name = "HealerOrb",
            Mesh = new SphereMesh { Radius = RadiusForWeapon(), Height = RadiusForWeapon() * 2.0f },
            MaterialOverride = material
        });

        AddChild(new OmniLight3D
        {
            Name = "HealerOrbGlow",
            LightColor = color,
            LightEnergy = 0.75f,
            OmniRange = 3.0f
        });
    }

    private void CreateSpearVisual()
    {
        _sparkVisualRoot = new Node3D { Name = "SpearVisualRoot" };
        AddChild(_sparkVisualRoot);
        _animateSparkSprite = false;

        var ghost = Kind == ProjectileKind.GhostSpear;
        var big = Kind == ProjectileKind.HeavySpear;
        var spearColor = ghost ? new Color(0.62f, 0.76f, 1.0f, 0.58f) : new Color(0.78f, 0.68f, 0.48f);
        var metalColor = ghost ? new Color(0.64f, 0.86f, 1.0f, 0.7f) : new Color(0.86f, 0.86f, 0.78f);
        var length = big ? 1.55f : 1.12f;

        var shaftMaterial = new StandardMaterial3D
        {
            AlbedoColor = spearColor,
            EmissionEnabled = ghost,
            Emission = new Color(0.34f, 0.62f, 1.0f),
            EmissionEnergyMultiplier = ghost ? 2.1f : 0.0f,
            Transparency = ghost ? BaseMaterial3D.TransparencyEnum.Alpha : BaseMaterial3D.TransparencyEnum.Disabled
        };

        var shaft = new MeshInstance3D
        {
            Name = "SpearShaft",
            Mesh = new CylinderMesh { TopRadius = big ? 0.045f : 0.032f, BottomRadius = big ? 0.045f : 0.032f, Height = length, RadialSegments = 8 },
            RotationDegrees = new Vector3(0.0f, 0.0f, 90.0f),
            MaterialOverride = shaftMaterial
        };
        _sparkVisualRoot.AddChild(shaft);

        var tip = new MeshInstance3D
        {
            Name = "SpearTip",
            Position = new Vector3(length * 0.55f, 0.0f, 0.0f),
            Mesh = new CylinderMesh { TopRadius = 0.0f, BottomRadius = big ? 0.14f : 0.1f, Height = big ? 0.34f : 0.26f, RadialSegments = 8 },
            RotationDegrees = new Vector3(0.0f, 0.0f, -90.0f),
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = metalColor,
                EmissionEnabled = ghost,
                Emission = new Color(0.38f, 0.76f, 1.0f),
                EmissionEnergyMultiplier = ghost ? 2.4f : 0.0f,
                Transparency = ghost ? BaseMaterial3D.TransparencyEnum.Alpha : BaseMaterial3D.TransparencyEnum.Disabled
            }
        };
        _sparkVisualRoot.AddChild(tip);

        if (ghost)
        {
            _ghostModeLabel = new Label3D
            {
                Name = "GhostSpearMode",
                Text = "GHOST",
                FontSize = 18,
                PixelSize = 0.01f,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                Position = new Vector3(0.0f, 0.42f, 0.0f),
                Modulate = new Color(0.56f, 0.82f, 1.0f),
                OutlineSize = 6,
                OutlineModulate = new Color(0.02f, 0.04f, 0.08f)
            };
            AddChild(_ghostModeLabel);
            UpdateGhostModeVisual();
        }

        UpdateSparkOrientation();
    }

    private void UpdateGhostModeVisual()
    {
        if (_ghostModeLabel == null)
            return;

        _ghostModeLabel.Text = GhostWorldCollisionEnabled ? "HIT" : "GHOST";
        _ghostModeLabel.Modulate = GhostWorldCollisionEnabled
            ? new Color(1.0f, 0.82f, 0.32f)
            : new Color(0.56f, 0.82f, 1.0f);
    }

    private Sprite3D CreateSparkSprite(string name)
    {
        return new Sprite3D
        {
            Name = name,
            Texture = GD.Load<Texture2D>(SparkSheetPath),
            Billboard = BaseMaterial3D.BillboardModeEnum.Disabled,
            RegionEnabled = true,
            PixelSize = 0.006f * FireSpriteScaleForWeapon(),
            Modulate = Colors.White
        };
    }

    private float FireSpriteScaleForWeapon()
    {
        return Kind == ProjectileKind.FireMeteor ? 4.0f : 1.0f;
    }

    private void UpdateSparkAnimation(double delta)
    {
        if (_sparkSprite == null)
            return;
        if (!_animateSparkSprite)
            return;

        _sparkAnimationTime += delta;
        while (_sparkAnimationTime >= SparkFrameSeconds)
        {
            _sparkAnimationTime -= SparkFrameSeconds;
            _sparkAnimationFrame = (_sparkAnimationFrame + 1) % SparkFrameCount;
            ApplySparkFrame();
        }
    }

    private void ApplySparkFrame()
    {
        if (_sparkSprite == null)
            return;

        var column = _sparkAnimationFrame % SparkColumns;
        var row = _sparkAnimationFrame / SparkColumns;
        _sparkSprite.RegionRect = new Rect2(
            column * SparkFrameWidth,
            row * SparkFrameHeight,
            SparkFrameWidth,
            SparkFrameHeight);
    }

    private void UpdateSparkOrientation()
    {
        if (_sparkVisualRoot == null || LinearVelocity.LengthSquared() < 0.001f)
            return;

        var xAxis = LinearVelocity.Normalized();
        var up = Vector3.Up;
        if (Mathf.Abs(xAxis.Dot(up)) > 0.92f)
            up = GetViewport().GetCamera3D()?.GlobalTransform.Basis.Y ?? Vector3.Forward;

        var zAxis = xAxis.Cross(up);
        if (zAxis.LengthSquared() < 0.001f)
            return;

        zAxis = zAxis.Normalized();
        var yAxis = zAxis.Cross(xAxis).Normalized();
        var visualScale = Kind == ProjectileKind.ScatterArrow ? 1.65f : 1.0f;
        var basis = new Basis(xAxis, yAxis, zAxis).Orthonormalized().Scaled(Vector3.One * visualScale);
        _sparkVisualRoot.GlobalTransform = new Transform3D(basis, GlobalPosition);
    }

    private void Resolve(MageController? hitMage)
    {
        if (_resolved)
            return;

        _resolved = true;
        Resolved?.Invoke(this, hitMage);
        QueueFree();
    }

    private void CheckMarkerSurfaceSweep()
    {
        if (_resolved || _life < MarkerCollisionGraceSeconds())
            return;

        var space = GetWorld3D().DirectSpaceState;
        var query = PhysicsRayQueryParameters3D.Create(_previousPosition, GlobalPosition);
        query.CollisionMask = 1;
        query.Exclude = new Godot.Collections.Array<Rid> { OwnerMage.GetRid() };
        var hit = space.IntersectRay(query);

        if (hit.TryGetValue("position", out var hitPosition))
        {
            GlobalPosition = hitPosition.AsVector3();
            Resolve(null);
        }
    }

    private void CheckGhostHardGroundSweep()
    {
        if (_resolved || _life < ArenaCollisionGraceSeconds)
            return;

        var space = GetWorld3D().DirectSpaceState;
        var excluded = new Godot.Collections.Array<Rid> { OwnerMage.GetRid() };

        for (var i = 0; i < 6; i++)
        {
            var query = PhysicsRayQueryParameters3D.Create(_previousPosition, GlobalPosition);
            query.CollisionMask = 1;
            query.Exclude = excluded;
            var hit = space.IntersectRay(query);
            if (!hit.TryGetValue("collider", out var colliderVariant))
                return;

            var collider = colliderVariant.AsGodotObject() as Node;
            if (collider == null)
                return;

            if (IsGhostPassThroughSurface(collider))
            {
                if (collider is CollisionObject3D collisionObject)
                {
                    excluded.Add(collisionObject.GetRid());
                    continue;
                }

                return;
            }

            if (IsGhostHardGroundSurface(collider))
            {
                if (hit.TryGetValue("position", out var hitPosition))
                    GlobalPosition = hitPosition.AsVector3();
                Resolve(null);
                return;
            }

            return;
        }
    }

    private static bool IsGhostPassThroughSurface(Node collider)
    {
        return collider.IsInGroup("platforms") || collider.IsInGroup("walls");
    }

    private static bool IsGhostHardGroundSurface(Node collider)
    {
        return collider.IsInGroup("floor") || collider.IsInGroup("hills") || (collider.IsInGroup("arena") && !IsGhostPassThroughSurface(collider));
    }

    private void CheckMageSweep()
    {
        if (_resolved)
            return;

        var space = GetWorld3D().DirectSpaceState;
        var query = PhysicsRayQueryParameters3D.Create(_previousPosition, GlobalPosition);
        query.CollisionMask = 2;
        query.Exclude = new Godot.Collections.Array<Rid> { OwnerMage.GetRid() };
        var hit = space.IntersectRay(query);

        if (hit.TryGetValue("collider", out var colliderVariant))
        {
            var collider = colliderVariant.AsGodotObject() as Node;
            if (collider is MageController mage && IsEnemyMage(mage))
            {
                if (TryPierceMage(mage))
                    return;
                Resolve(mage);
                return;
            }
        }

        foreach (var node in GetTree().GetNodesInGroup("mages"))
        {
            if (node is not MageController mage || !IsEnemyMage(mage) || !mage.IsAlive)
                continue;

            var distance = DistancePointToSegment(mage.GlobalPosition + Vector3.Up * 1.05f, _previousPosition, GlobalPosition);
            if (distance <= RadiusForWeapon() + 0.78f)
            {
                if (TryPierceMage(mage))
                    continue;
                Resolve(mage);
                return;
            }
        }
    }

    private bool TryPierceMage(MageController mage)
    {
        if (Kind != ProjectileKind.DaliaSword)
            return false;

        var id = mage.GetInstanceId();
        if (_piercedMageIds.Add(id))
            PiercedMage?.Invoke(this, mage);
        return true;
    }

    private bool IsEnemyMage(MageController mage)
    {
        if (mage == OwnerMage || !mage.IsAlive)
            return false;

        return !IgnoreOwnerTeam || mage.Team != OwnerMage.Team;
    }

    private static float DistancePointToSegment(Vector3 point, Vector3 a, Vector3 b)
    {
        var ab = b - a;
        var lengthSquared = ab.LengthSquared();
        if (lengthSquared <= 0.0001f)
            return point.DistanceTo(a);

        var t = Mathf.Clamp((point - a).Dot(ab) / lengthSquared, 0.0f, 1.0f);
        return point.DistanceTo(a + ab * t);
    }

    private float RadiusForWeapon()
    {
        return Kind switch
        {
            ProjectileKind.IceMarker => 0.18f,
            ProjectileKind.FireMeteor => 0.30f,
            ProjectileKind.FireBounce => 0.36f,
            ProjectileKind.IceShard => 0.28f,
            ProjectileKind.Arrow => 0.16f,
            ProjectileKind.PoisonArrow => 0.18f,
            ProjectileKind.ScatterArrow => 0.30f,
            ProjectileKind.ScatterFragment => 0.13f,
            ProjectileKind.Scythe => 0.22f,
            ProjectileKind.DualScythe => 0.28f,
            ProjectileKind.ExecutionScythe => 0.24f,
            ProjectileKind.HealerOrb => 0.24f,
            ProjectileKind.HealerKnockback => 0.36f,
            ProjectileKind.HealerBind => 0.22f,
            ProjectileKind.HealerBindPulse => 0.18f,
            ProjectileKind.Spear => 0.18f,
            ProjectileKind.HeavySpear => 0.26f,
            ProjectileKind.GhostSpear => 0.2f,
            ProjectileKind.DaliaSword => 0.2f,
            _ => 0.24f
        };
    }

    private double MarkerCollisionGraceSeconds()
    {
        return IsMarkerProjectile ? 0.05 : ArenaCollisionGraceSeconds;
    }

    private Color ColorForWeapon()
    {
        return Kind switch
        {
            ProjectileKind.FireMeteor => new Color(1f, 0.35f, 0.05f),
            ProjectileKind.FireBounce => new Color(1f, 0.05f, 0.02f),
            ProjectileKind.PoisonArrow => new Color(0.3f, 1f, 0.22f),
            ProjectileKind.Arrow or ProjectileKind.ScatterArrow or ProjectileKind.ScatterFragment => new Color(0.95f, 0.72f, 0.34f),
            ProjectileKind.Scythe or ProjectileKind.DualScythe => new Color(0.78f, 0.8f, 0.88f),
            ProjectileKind.ExecutionScythe => new Color(0.85f, 0.02f, 0.08f),
            ProjectileKind.HealerOrb or ProjectileKind.HealerKnockback => new Color(0.34f, 1.0f, 0.32f),
            ProjectileKind.HealerBind or ProjectileKind.HealerBindPulse => new Color(0.38f, 1.0f, 0.76f),
            ProjectileKind.Spear or ProjectileKind.HeavySpear => new Color(0.78f, 0.68f, 0.48f),
            ProjectileKind.GhostSpear => new Color(0.54f, 0.78f, 1.0f),
            ProjectileKind.DaliaSword => new Color(0.88f, 0.9f, 1.0f),
            _ => new Color(1f, 0.82f, 0.15f)
        };
    }

    private bool UsesFireTrail()
    {
        return Kind is ProjectileKind.FireSpark or ProjectileKind.FireMeteor or ProjectileKind.FireBounce;
    }

    private bool IsArrowProjectile()
    {
        return Kind is ProjectileKind.Arrow or ProjectileKind.PoisonArrow or ProjectileKind.ScatterArrow or ProjectileKind.ScatterFragment;
    }

    private bool IsScytheProjectile()
    {
        return Kind is ProjectileKind.Scythe or ProjectileKind.DualScythe or ProjectileKind.ExecutionScythe;
    }

    private bool IsHealerProjectile()
    {
        return Kind is ProjectileKind.HealerOrb or ProjectileKind.HealerKnockback or ProjectileKind.HealerBind or ProjectileKind.HealerBindPulse;
    }

    private bool IsSpearProjectile()
    {
        return Kind is ProjectileKind.Spear or ProjectileKind.HeavySpear or ProjectileKind.GhostSpear;
    }

    private bool IsMarkerProjectile => Kind == ProjectileKind.IceMarker;
}
