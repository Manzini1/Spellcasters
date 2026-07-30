using System;
using System.Collections.Generic;
using Godot;

namespace Spellcasters;

public partial class ChakramProjectile : Node3D
{
	public enum TravelMode
	{
		TwinCurve,
		GroundRoller,
		Orbit
	}

	public delegate void ChakramHitEventHandler(ChakramProjectile chakram, MageController target);
	public delegate void ChakramCompletedEventHandler(ChakramProjectile chakram);

	public event ChakramHitEventHandler? HitMage;
	public event ChakramCompletedEventHandler? Completed;

	public MageController OwnerMage { get; set; } = null!;
	public IReadOnlyList<MageController> Targets { get; set; } = Array.Empty<MageController>();
	public Func<Vector3, float>? GroundHeightProvider { get; set; }
	public TravelMode Mode { get; set; }
	public Vector3 Forward { get; set; } = Vector3.Forward;
	public float Power01 { get; set; }
	public float Side { get; set; } = 1.0f;
	public bool IgnoreOwnerTeam { get; set; }
	public Vector3 CurrentVelocity { get; private set; }
	public bool IsAtConvergence => Mode == TravelMode.TwinCurve
		&& Mathf.Abs(_elapsed / TwinCurveDuration() - 0.5f) <= 0.12f;

	private readonly HashSet<ulong> _hitTargets = new();
	private Vector3 _origin;
	private Vector3 _right;
	private Vector3 _previousPosition;
	private float _elapsed;
	private float _verticalVelocity;
	private bool _reversed;
	private bool _completed;
	private MeshInstance3D _disc = null!;
	private Node3D _visualRoot = null!;

	public override void _Ready()
	{
		AddToGroup("maya_chakrams");
		_origin = GlobalPosition;
		_previousPosition = GlobalPosition;
		if (Mode != TravelMode.TwinCurve)
			Forward = new Vector3(Forward.X, 0.0f, Forward.Z);
		Forward = Forward.Normalized();
		if (Forward.LengthSquared() < 0.001f)
			Forward = Vector3.Forward;
		_right = Forward.Cross(Vector3.Up).Normalized();
		if (_right.LengthSquared() < 0.001f)
			_right = Vector3.Right;
		CreateVisual();
	}

	public override void _PhysicsProcess(double delta)
	{
		if (_completed)
			return;

		var step = (float)delta;
		_elapsed += step;
		var oldPosition = GlobalPosition;

		switch (Mode)
		{
			case TravelMode.TwinCurve:
				UpdateTwinCurve();
				break;
			case TravelMode.GroundRoller:
				UpdateGroundRoller(step);
				break;
			case TravelMode.Orbit:
				UpdateOrbit();
				break;
		}

		CurrentVelocity = step > 0.0f ? (GlobalPosition - oldPosition) / step : Vector3.Zero;
		_visualRoot.RotateObjectLocal(Vector3.Up, step * 18.0f);
		CheckMageHits(_previousPosition, GlobalPosition);
		_previousPosition = GlobalPosition;
	}

	public void Jump()
	{
		if (Mode != TravelMode.GroundRoller || Mathf.Abs(_verticalVelocity) > 0.05f)
			return;
		_verticalVelocity = 10.5f;
	}

	public void Reverse()
	{
		if (Mode != TravelMode.GroundRoller || _reversed)
			return;
		_reversed = true;
	}

	private void UpdateTwinCurve()
	{
		var duration = TwinCurveDuration();
		var t = Mathf.Clamp(_elapsed / duration, 0.0f, 1.0f);
		var range = Mathf.Lerp(7.0f, 24.0f, Power01);
		var width = Mathf.Lerp(3.2f, 8.5f, Power01);
		var forwardDistance = range * Mathf.Sin(Mathf.Pi * t);
		var handOffset = 0.45f * Mathf.Abs(t * 2.0f - 1.0f);
		var lateralDistance = Side * (width * Mathf.Sin(Mathf.Tau * t) + handOffset);
		GlobalPosition = _origin + Forward * forwardDistance + _right * lateralDistance + Vector3.Up * (0.45f + Mathf.Sin(Mathf.Pi * t) * 0.55f);
		if (t >= 1.0f)
			Complete();
	}

	private float TwinCurveDuration() => Mathf.Lerp(1.15f, 2.15f, Power01);

	private void UpdateGroundRoller(float step)
	{
		var speed = Mathf.Lerp(8.0f, 18.0f, Power01);
		var direction = _reversed ? -Forward : Forward;
		var next = GlobalPosition + direction * speed * step;
		_verticalVelocity -= 18.0f * step;
		next.Y += _verticalVelocity * step;

		var ground = GroundHeightProvider?.Invoke(next) ?? _origin.Y;
		if (next.Y <= ground + 0.34f)
		{
			next.Y = ground + 0.34f;
			_verticalVelocity = 0.0f;
		}

		if (IsBlockedByWall(GlobalPosition, next))
			next = new Vector3(GlobalPosition.X, next.Y, GlobalPosition.Z);
		GlobalPosition = next;

		if (_reversed && GlobalPosition.DistanceTo(OwnerMage.GlobalPosition + Vector3.Up * 0.9f) < 1.15f)
			Complete();
		else if (_elapsed >= 8.0f || GlobalPosition.Y < -6.0f)
			Complete();
	}

	private bool IsBlockedByWall(Vector3 from, Vector3 to)
	{
		if (from.DistanceSquaredTo(to) < 0.0001f)
			return false;
		var query = PhysicsRayQueryParameters3D.Create(from, to, 1u);
		query.Exclude = new Godot.Collections.Array<Rid> { OwnerMage.GetRid() };
		var hit = GetWorld3D().DirectSpaceState.IntersectRay(query);
		if (hit.Count == 0 || !hit.TryGetValue("collider", out var colliderValue))
			return false;
		var collider = colliderValue.AsGodotObject() as Node;
		return collider?.IsInGroup("walls") == true;
	}

	private void UpdateOrbit()
	{
		var duration = 3.8f;
		var t = Mathf.Clamp(_elapsed / duration, 0.0f, 1.0f);
		const float handRadius = 0.7f;
		const float firstRadius = 2.25f;
		var secondRadius = Mathf.Lerp(3.4f, 12.5f, Power01);
		float angle;
		float radius;
		float handBlend;

		if (t < 0.08f)
		{
			var phase = Mathf.SmoothStep(0.0f, 1.0f, t / 0.08f);
			angle = 0.0f;
			radius = Mathf.Lerp(handRadius, firstRadius, phase);
			handBlend = 1.0f - phase;
		}
		else if (t < 0.38f)
		{
			var phase = (t - 0.08f) / 0.30f;
			angle = Mathf.Tau * phase;
			radius = firstRadius;
			handBlend = 0.0f;
		}
		else if (t < 0.48f)
		{
			var phase = Mathf.SmoothStep(0.0f, 1.0f, (t - 0.38f) / 0.10f);
			angle = 0.0f;
			radius = Mathf.Lerp(firstRadius, secondRadius, phase);
			handBlend = 0.0f;
		}
		else if (t < 0.90f)
		{
			var phase = (t - 0.48f) / 0.42f;
			angle = Mathf.Tau * phase;
			radius = secondRadius;
			handBlend = 0.0f;
		}
		else
		{
			var phase = Mathf.SmoothStep(0.0f, 1.0f, (t - 0.90f) / 0.10f);
			angle = 0.0f;
			radius = Mathf.Lerp(secondRadius, handRadius, phase);
			handBlend = phase;
		}

		var center = OwnerMage.GlobalPosition + Vector3.Up * 1.0f;
		var lateral = Mathf.Sin(angle) * radius * Side + Side * 0.42f * handBlend;
		GlobalPosition = center + Forward * Mathf.Cos(angle) * radius + _right * lateral;
		if (t >= 1.0f)
			Complete();
	}

	private void CheckMageHits(Vector3 from, Vector3 to)
	{
		foreach (var mage in Targets)
		{
			if (mage == OwnerMage || !mage.IsAlive || _hitTargets.Contains(mage.GetInstanceId()))
				continue;
			if (IgnoreOwnerTeam && mage.Team == OwnerMage.Team)
				continue;

			var target = mage.GlobalPosition + Vector3.Up;
			if (DistancePointToSegment(target, from, to) > 0.9f)
				continue;

			_hitTargets.Add(mage.GetInstanceId());
			HitMage?.Invoke(this, mage);
		}
	}

	private void Complete()
	{
		if (_completed)
			return;
		_completed = true;
		Completed?.Invoke(this);
		QueueFree();
	}

	private void CreateVisual()
	{
		_visualRoot = new Node3D { Name = "HorizontalChakramVisual" };
		AddChild(_visualRoot);
		if (Mode == TravelMode.GroundRoller)
		{
			_visualRoot.Name = "VerticalRollingChakramVisual";
			_visualRoot.RotationDegrees = new Vector3(90.0f, 0.0f, 0.0f);
		}
		var steel = new StandardMaterial3D
		{
			AlbedoColor = new Color(0.76f, 0.88f, 0.96f),
			Metallic = 0.85f,
			Roughness = 0.16f,
			EmissionEnabled = true,
			Emission = new Color(0.1f, 0.55f, 0.8f),
			EmissionEnergyMultiplier = 1.7f
		};
		_disc = new MeshInstance3D
		{
			Name = "Chakram",
			Mesh = new TorusMesh { InnerRadius = 0.23f, OuterRadius = 0.48f, Rings = 32, RingSegments = 10 },
			MaterialOverride = steel
		};
		_visualRoot.AddChild(_disc);

		for (var i = 0; i < 4; i++)
		{
			var angle = Mathf.Tau * i / 4.0f;
			_visualRoot.AddChild(new MeshInstance3D
			{
				Name = $"ChakramBlade{i}",
				Position = new Vector3(Mathf.Sin(angle) * 0.48f, 0.0f, Mathf.Cos(angle) * 0.48f),
				RotationDegrees = new Vector3(0.0f, Mathf.RadToDeg(angle), 0.0f),
				Mesh = new BoxMesh { Size = new Vector3(0.12f, 0.055f, 0.28f) },
				MaterialOverride = steel
			});
		}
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
}
