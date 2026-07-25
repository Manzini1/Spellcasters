using System;
using Godot;

namespace Spellcasters;

public partial class ScriptedMarkerProjectile : Node3D
{
	private const float Gravity = 9.8f;
	private const double CollisionGraceSeconds = 0.04;
	private const double MaxLifeSeconds = 9.0;

	public delegate void MarkerResolvedEventHandler(ScriptedMarkerProjectile marker, MageController? hitMage);

	public event MarkerResolvedEventHandler? Resolved;

	public MageController OwnerMage { get; set; } = null!;
	public Vector3 InitialVelocity { get; set; }
	public Vector3 WindAcceleration { get; set; }
	public bool IgnoreOwnerTeam { get; set; }
	public Vector3 CurrentVelocity => _velocity;

	private bool _resolved;
	private double _life;
	private double _nextTraceSeconds;
	private Vector3 _velocity;
	private Vector3 _previousPosition;

	public override void _Ready()
	{
		_velocity = InitialVelocity;
		_previousPosition = GlobalPosition;
		GameDebugLog.Info("MARKER_BODY", $"Ready owner={(OwnerMage?.DisplayName ?? "none")} class={(OwnerMage?.Class.ToString() ?? "none")} pos={GameDebugLog.V(GlobalPosition)} velocity={GameDebugLog.V(_velocity)} wind={GameDebugLog.V(WindAcceleration)}");
		GameDebugLog.Checkpoint("MARKER_BODY_READY", $"pos={GameDebugLog.V(GlobalPosition)} velocity={GameDebugLog.V(_velocity)}");
		CreateVisual();
	}

	public override void _PhysicsProcess(double delta)
	{
		if (_resolved)
			return;

		var deltaSeconds = (float)delta;
		_life += delta;
		ApplyWindInfluence(deltaSeconds);

		var nextPosition = GlobalPosition + _velocity * deltaSeconds + Vector3.Down * (0.5f * Gravity * deltaSeconds * deltaSeconds);
		_velocity += Vector3.Down * (Gravity * deltaSeconds);

		if (_life >= _nextTraceSeconds)
		{
			GameDebugLog.Info("MARKER_BODY", $"Tick life={_life:0.00} from={GameDebugLog.V(_previousPosition)} to={GameDebugLog.V(nextPosition)} velocity={GameDebugLog.V(_velocity)}");
			_nextTraceSeconds = _life + 0.35;
		}

		if (_life >= CollisionGraceSeconds && TrySweepImpact(_previousPosition, nextPosition, out var impactPosition, out var hitMage))
		{
			GlobalPosition = impactPosition;
			Resolve(hitMage);
			return;
		}

		GlobalPosition = nextPosition;
		_previousPosition = GlobalPosition;

		if (_life > MaxLifeSeconds || GlobalPosition.Y < -8.0f)
		{
			GameDebugLog.Warn("MARKER_BODY", $"Lifetime/out-of-bounds resolve life={_life:0.00} pos={GameDebugLog.V(GlobalPosition)} velocity={GameDebugLog.V(_velocity)}");
			GameDebugLog.Checkpoint("MARKER_BODY_TIMEOUT", $"life={_life:0.00} pos={GameDebugLog.V(GlobalPosition)}");
			Resolve(null);
		}
	}

	private void ApplyWindInfluence(float delta)
	{
		var horizontalWind = new Vector3(WindAcceleration.X, 0.0f, WindAcceleration.Z);
		if (horizontalWind.LengthSquared() < 0.001f)
			return;

		_velocity += horizontalWind * (0.18f * delta);
	}

	private bool TrySweepImpact(Vector3 from, Vector3 to, out Vector3 impactPosition, out MageController? hitMage)
	{
		impactPosition = to;
		hitMage = null;

		var query = PhysicsRayQueryParameters3D.Create(from, to);
		query.CollisionMask = 1u | 2u;
		query.Exclude = new Godot.Collections.Array<Rid> { OwnerMage.GetRid() };
		var hit = GetWorld3D().DirectSpaceState.IntersectRay(query);
		if (hit.Count == 0 || !hit.TryGetValue("position", out var hitPosition))
			return false;

		impactPosition = hitPosition.AsVector3();
		var colliderName = "unknown";
		if (hit.TryGetValue("collider", out var colliderVariant))
		{
			var collider = colliderVariant.AsGodotObject() as Node;
			colliderName = collider != null ? $"{collider.Name} ({collider.GetType().Name})" : "non-node";
			hitMage = collider as MageController ?? collider?.GetParent() as MageController;
			if (hitMage == OwnerMage || (IgnoreOwnerTeam && hitMage?.Team == OwnerMage.Team))
				hitMage = null;
		}

		GameDebugLog.Info("MARKER_BODY", $"Sweep hit from={GameDebugLog.V(from)} to={GameDebugLog.V(to)} impact={GameDebugLog.V(impactPosition)} collider={colliderName} hitMage={(hitMage?.DisplayName ?? "none")}");
		GameDebugLog.Checkpoint("MARKER_BODY_HIT", $"impact={GameDebugLog.V(impactPosition)} collider={colliderName} hitMage={(hitMage?.DisplayName ?? "none")}");
		return true;
	}

	private void Resolve(MageController? hitMage)
	{
		if (_resolved)
			return;

		_resolved = true;
		GameDebugLog.Info("MARKER_BODY", $"Resolve pos={GameDebugLog.V(GlobalPosition)} hitMage={(hitMage?.DisplayName ?? "none")} life={_life:0.00}");
		Resolved?.Invoke(this, hitMage);
		QueueFree();
	}

	private void CreateVisual()
	{
		var glow = new MeshInstance3D
		{
			Name = "IceMarkerGlow",
			Mesh = new SphereMesh { Radius = 0.38f, Height = 0.76f },
			MaterialOverride = new StandardMaterial3D
			{
				AlbedoColor = new Color(0.1f, 0.62f, 1.0f, 0.48f),
				EmissionEnabled = true,
				Emission = new Color(0.05f, 0.55f, 1.0f),
				EmissionEnergyMultiplier = 3.6f,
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
				AlbedoColor = new Color(0.62f, 0.96f, 1.0f),
				EmissionEnabled = true,
				Emission = new Color(0.22f, 0.82f, 1.0f),
				EmissionEnergyMultiplier = 3.0f
			}
		};
		AddChild(core);
	}
}
