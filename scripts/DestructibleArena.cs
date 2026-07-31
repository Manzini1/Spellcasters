using System;
using System.Collections.Generic;
using Godot;

namespace Spellcasters;

public partial class DestructibleArena : Node3D
{
	private const float MaximumGroundDepression = 8.0f;
	private const float MaximumWallDisplacement = 6.0f;
	private const float PrimaryShotRadius = 3.0f;
	private const float PrimaryShotDepth = 1.15f;
	private const float StructureImpactTolerance = 0.48f;
	private const float DebrisLifetimeSeconds = 2.8f;
	private const string PeacockMaterialRoot = "res://assets/materials/peacock_ore";

	private sealed class SurfaceState
	{
		public required MeshInstance3D Visual { get; init; }
		public required CollisionShape3D Collision { get; init; }
		public required string SurfaceName { get; init; }
		public bool IsTerrain { get; init; }
		public float MaximumDeformation { get; init; }
		public float Integrity { get; set; } = 1.0f;
		public bool Broken { get; set; }
		public StandardMaterial3D? DamageOverlay { get; set; }
		public Vector3[] PrimarySurfaceVertices { get; set; } = Array.Empty<Vector3>();
		public Dictionary<(int Surface, int Vertex), float> AccumulatedDeformation { get; } = new();
		public HashSet<(int Surface, int Vertex)> DestroyedVertices { get; } = new();
	}

	private readonly List<SurfaceState> _surfaces = new();
	private readonly RandomNumberGenerator _rng = new();
	private Material _groundMaterial = null!;
	private SurfaceState? _primaryGround;
	private float _groundRadiusX;
	private float _groundRadiusZ;
	private int _groundRadialSegments;
	private int _groundAngularSegments;

	public int RegisteredSurfaceCount => _surfaces.Count;
	public bool LastImpactDeformedGround { get; private set; }
	public bool LastImpactDamagedStructure { get; private set; }
	public bool LastImpactDestroyedStructure { get; private set; }
	public string LastImpactedStructureName { get; private set; } = string.Empty;
	public float LastStructureDamageProgress { get; private set; }

	public override void _Ready()
	{
		_rng.Randomize();
	}

	public void CreateEllipticalGround(float radiusX, float radiusZ, int radialSegments, int angularSegments)
	{
		radialSegments = Mathf.Max(8, radialSegments);
		angularSegments = Mathf.Max(24, angularSegments);
		_groundRadiusX = radiusX;
		_groundRadiusZ = radiusZ;
		_groundRadialSegments = radialSegments;
		_groundAngularSegments = angularSegments;
		var vertices = new List<Vector3> { new(0.0f, 0.025f, 0.0f) };
		var normals = new List<Vector3> { Vector3.Up };
		var uvs = new List<Vector2> { new(0.5f, 0.5f) };
		var colors = new List<Color> { Colors.White };
		for (var ring = 1; ring <= radialSegments; ring++)
		{
			var progress = ring / (float)radialSegments;
			for (var segment = 0; segment < angularSegments; segment++)
			{
				var angle = Mathf.Tau * segment / angularSegments;
				vertices.Add(new Vector3(
					Mathf.Cos(angle) * radiusX * progress,
					0.025f,
					Mathf.Sin(angle) * radiusZ * progress));
				normals.Add(Vector3.Up);
				colors.Add(Colors.White);
				uvs.Add(new Vector2(
					0.5f + Mathf.Cos(angle) * progress * 0.5f,
					0.5f + Mathf.Sin(angle) * progress * 0.5f));
			}
		}

		var indices = new List<int>();
		for (var segment = 0; segment < angularSegments; segment++)
		{
			var next = (segment + 1) % angularSegments;
			indices.Add(0);
			indices.Add(1 + next);
			indices.Add(1 + segment);
		}
		for (var ring = 1; ring < radialSegments; ring++)
		{
			var inner = 1 + (ring - 1) * angularSegments;
			var outer = 1 + ring * angularSegments;
			for (var segment = 0; segment < angularSegments; segment++)
			{
				var next = (segment + 1) % angularSegments;
				indices.Add(inner + segment);
				indices.Add(outer + next);
				indices.Add(outer + segment);
				indices.Add(inner + segment);
				indices.Add(inner + next);
				indices.Add(outer + next);
			}
		}

		var arrays = new Godot.Collections.Array();
		arrays.Resize((int)Mesh.ArrayType.Max);
		arrays[(int)Mesh.ArrayType.Vertex] = vertices.ToArray();
		arrays[(int)Mesh.ArrayType.Normal] = normals.ToArray();
		arrays[(int)Mesh.ArrayType.Color] = colors.ToArray();
		arrays[(int)Mesh.ArrayType.TexUV] = uvs.ToArray();
		arrays[(int)Mesh.ArrayType.Index] = indices.ToArray();
		var mesh = new ArrayMesh();
		mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
		var groundMaterial = new StandardMaterial3D
		{
			AlbedoColor = new Color(1.08f, 1.06f, 1.14f),
			AlbedoTexture = GD.Load<Texture2D>($"{PeacockMaterialRoot}/peacock-ore_albedo.png"),
			NormalEnabled = true,
			NormalTexture = GD.Load<Texture2D>($"{PeacockMaterialRoot}/peacock-ore_normal-ogl.png"),
			NormalScale = 0.72f,
			Roughness = 0.52f,
			RoughnessTexture = GD.Load<Texture2D>($"{PeacockMaterialRoot}/peacock-ore_roughness.png"),
			Metallic = 0.42f,
			MetallicTexture = GD.Load<Texture2D>($"{PeacockMaterialRoot}/peacock-ore_metallic.png"),
			Uv1Scale = new Vector3(7.0f, 7.0f, 7.0f),
			VertexColorUseAsAlbedo = true,
			CullMode = BaseMaterial3D.CullModeEnum.Disabled
		};
		groundMaterial.Set("ao_enabled", true);
		groundMaterial.Set("ao_texture", GD.Load<Texture2D>($"{PeacockMaterialRoot}/peacock-ore_ao.png"));
		mesh.SurfaceSetMaterial(0, groundMaterial);
		_groundMaterial = groundMaterial;

		var body = new StaticBody3D
		{
			Name = "DestructibleGroundBody",
			CollisionLayer = 1,
			CollisionMask = 4
		};
		body.AddToGroup("arena");
		body.AddToGroup("floor");
		AddChild(body);
		var visual = new MeshInstance3D
		{
			Name = "DestructibleGround",
			Mesh = mesh
		};
		body.AddChild(visual);
		var collision = new CollisionShape3D
		{
			Name = "CollisionShape3D",
			Shape = mesh.CreateTrimeshShape()
		};
		body.AddChild(collision);
		RegisterSurface(visual, collision);
	}

	public void RegisterSurface(MeshInstance3D visual, CollisionShape3D collision)
	{
		if (visual.Mesh is not ArrayMesh sourceMesh)
			return;

		// Imported meshes are shared resources. Each match needs a private mutable copy.
		visual.Mesh = sourceMesh.Duplicate(true) as ArrayMesh ?? sourceMesh;
		var name = visual.Name.ToString();
		var isTerrain =
			name.StartsWith("DestructibleGround", StringComparison.OrdinalIgnoreCase) ||
			name.StartsWith("Arena_Rock_Main", StringComparison.OrdinalIgnoreCase) ||
			name.StartsWith("Relief_", StringComparison.OrdinalIgnoreCase) ||
			name.StartsWith("Edge_Rock_", StringComparison.OrdinalIgnoreCase);
		var state = new SurfaceState
		{
			Visual = visual,
			Collision = collision,
			SurfaceName = name,
			IsTerrain = isTerrain,
			MaximumDeformation = isTerrain ? MaximumGroundDepression : MaximumWallDisplacement
		};
		if (visual.Mesh is ArrayMesh mutableMesh && mutableMesh.GetSurfaceCount() > 0)
			state.PrimarySurfaceVertices = mutableMesh.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array();
		_surfaces.Add(state);
		if (name.StartsWith("DestructibleGround", StringComparison.OrdinalIgnoreCase))
			_primaryGround = state;
	}

	public bool TrySampleGroundHeight(Vector3 globalPosition, out float height)
	{
		height = 0.0f;
		if (_primaryGround?.Visual.Mesh is not ArrayMesh mesh ||
			_groundRadiusX <= 0.0f || _groundRadiusZ <= 0.0f ||
			_groundRadialSegments <= 0 || _groundAngularSegments <= 0)
			return false;

		var localPoint = _primaryGround.Visual.ToLocal(globalPosition);
		var normalized = new Vector2(localPoint.X / _groundRadiusX, localPoint.Z / _groundRadiusZ);
		var normalizedRadius = normalized.Length();
		if (normalizedRadius > 1.0001f)
			return false;

		var vertices = _primaryGround.PrimarySurfaceVertices;
		if (vertices.Length == 0)
			return false;

		var angle = Mathf.PosMod(Mathf.Atan2(normalized.Y, normalized.X), Mathf.Tau);
		var segmentFloat = angle / Mathf.Tau * _groundAngularSegments;
		var approximateSegment = Mathf.Clamp(Mathf.FloorToInt(segmentFloat), 0, _groundAngularSegments - 1);
		var approximateOuterRing = Mathf.Clamp(
			Mathf.CeilToInt(Mathf.Clamp(normalizedRadius, 0.00001f, 1.0f) * _groundRadialSegments),
			1,
			_groundRadialSegments);
		for (var ringOffset = -1; ringOffset <= 1; ringOffset++)
		{
			var outerRing = Mathf.Clamp(approximateOuterRing + ringOffset, 1, _groundRadialSegments);
			var innerRing = outerRing - 1;
			for (var segmentOffset = -1; segmentOffset <= 1; segmentOffset++)
			{
				var segment = Mathf.PosMod(approximateSegment + segmentOffset, _groundAngularSegments);
				var nextSegment = (segment + 1) % _groundAngularSegments;
				var outerCurrent = GroundVertexIndex(outerRing, segment);
				var outerNext = GroundVertexIndex(outerRing, nextSegment);
				if (innerRing == 0)
				{
					if (!IsGroundTriangleDestroyed(0, outerNext, outerCurrent) &&
						TryInterpolateGroundTriangle(globalPosition, vertices[0], vertices[outerNext], vertices[outerCurrent], out height))
						return true;
					continue;
				}

				var innerCurrent = GroundVertexIndex(innerRing, segment);
				var innerNext = GroundVertexIndex(innerRing, nextSegment);
				if (!IsGroundTriangleDestroyed(innerCurrent, outerNext, outerCurrent) &&
					TryInterpolateGroundTriangle(globalPosition, vertices[innerCurrent], vertices[outerNext], vertices[outerCurrent], out height))
					return true;
				if (!IsGroundTriangleDestroyed(innerCurrent, innerNext, outerNext) &&
					TryInterpolateGroundTriangle(globalPosition, vertices[innerCurrent], vertices[innerNext], vertices[outerNext], out height))
					return true;
			}
		}
		return false;
	}

	public bool IsInsideGroundBounds(Vector3 globalPosition)
	{
		if (_primaryGround == null || _groundRadiusX <= 0.0f || _groundRadiusZ <= 0.0f)
			return false;
		var localPoint = _primaryGround.Visual.ToLocal(globalPosition);
		var normalizedX = localPoint.X / _groundRadiusX;
		var normalizedZ = localPoint.Z / _groundRadiusZ;
		return normalizedX * normalizedX + normalizedZ * normalizedZ <= 1.0002f;
	}

	private bool IsGroundTriangleDestroyed(int a, int b, int c)
	{
		return _primaryGround != null &&
			(_primaryGround.DestroyedVertices.Contains((0, a)) ||
			 _primaryGround.DestroyedVertices.Contains((0, b)) ||
			 _primaryGround.DestroyedVertices.Contains((0, c)));
	}

	private int GroundVertexIndex(int ring, int segment)
	{
		return 1 + (ring - 1) * _groundAngularSegments + segment;
	}

	private bool TryInterpolateGroundTriangle(
		Vector3 globalPoint,
		Vector3 localA,
		Vector3 localB,
		Vector3 localC,
		out float height)
	{
		height = 0.0f;
		if (_primaryGround == null)
			return false;

		var a = _primaryGround.Visual.ToGlobal(localA);
		var b = _primaryGround.Visual.ToGlobal(localB);
		var c = _primaryGround.Visual.ToGlobal(localC);
		var point = new Vector2(globalPoint.X, globalPoint.Z);
		var a2 = new Vector2(a.X, a.Z);
		var b2 = new Vector2(b.X, b.Z);
		var c2 = new Vector2(c.X, c.Z);
		var denominator = (b2.Y - c2.Y) * (a2.X - c2.X) + (c2.X - b2.X) * (a2.Y - c2.Y);
		if (Mathf.Abs(denominator) < 0.000001f)
			return false;

		var weightA = ((b2.Y - c2.Y) * (point.X - c2.X) + (c2.X - b2.X) * (point.Y - c2.Y)) / denominator;
		var weightB = ((c2.Y - a2.Y) * (point.X - c2.X) + (a2.X - c2.X) * (point.Y - c2.Y)) / denominator;
		var weightC = 1.0f - weightA - weightB;
		const float tolerance = -0.002f;
		if (weightA < tolerance || weightB < tolerance || weightC < tolerance)
			return false;

		height = a.Y * weightA + b.Y * weightB + c.Y * weightC;
		return true;
	}

	public int ApplyImpact(
		Vector3 globalImpact,
		Vector3 incomingVelocity,
		WeaponType weapon,
		ProjectileKind kind,
		int damage)
	{
		var radius = ImpactRadius(weapon, kind);
		var depth = ImpactDepth(weapon, kind, damage);
		var direction = incomingVelocity.LengthSquared() > 0.01f
			? incomingVelocity.Normalized()
			: Vector3.Down;
		var changed = 0;
		LastImpactDeformedGround = false;
		LastImpactDamagedStructure = false;
		LastImpactDestroyedStructure = false;
		LastImpactedStructureName = string.Empty;
		LastStructureDamageProgress = 0.0f;

		var impactedStructure = FindImpactedStructure(globalImpact);
		if (impactedStructure != null)
			return ApplyStructureDamage(impactedStructure, weapon, kind) ? 1 : 0;

		foreach (var state in _surfaces)
		{
			if (!state.IsTerrain)
				continue;
			if (!IsImpactNearSurface(state.Visual, globalImpact, radius + 2.0f))
				continue;
			if (DeformSurface(state, globalImpact, direction, radius, depth))
			{
				changed++;
				LastImpactDeformedGround = true;
			}
		}

		if (LastImpactDeformedGround)
			SpawnGroundDebris(globalImpact, weapon, kind);

		return changed;
	}

	private SurfaceState? FindImpactedStructure(Vector3 globalImpact)
	{
		SurfaceState? best = null;
		var bestDistanceSquared = StructureImpactTolerance * StructureImpactTolerance;
		foreach (var state in _surfaces)
		{
			if (state.IsTerrain || state.Broken || !state.Visual.Visible)
				continue;
			var distanceSquared = DistanceSquaredToSurface(state.Visual, globalImpact, bestDistanceSquared);
			if (distanceSquared > bestDistanceSquared)
				continue;
			best = state;
			bestDistanceSquared = distanceSquared;
		}
		return best;
	}

	private static float DistanceSquaredToSurface(
		MeshInstance3D visual,
		Vector3 point,
		float earlyExitDistanceSquared)
	{
		if (visual.Mesh is not ArrayMesh mesh)
			return float.PositiveInfinity;

		var closest = float.PositiveInfinity;
		for (var surfaceIndex = 0; surfaceIndex < mesh.GetSurfaceCount(); surfaceIndex++)
		{
			var arrays = mesh.SurfaceGetArrays(surfaceIndex);
			var vertices = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
			var indices = arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
			var triangleCount = indices.Length >= 3 ? indices.Length / 3 : vertices.Length / 3;
			for (var triangle = 0; triangle < triangleCount; triangle++)
			{
				var aIndex = indices.Length >= 3 ? indices[triangle * 3] : triangle * 3;
				var bIndex = indices.Length >= 3 ? indices[triangle * 3 + 1] : triangle * 3 + 1;
				var cIndex = indices.Length >= 3 ? indices[triangle * 3 + 2] : triangle * 3 + 2;
				if (aIndex < 0 || bIndex < 0 || cIndex < 0 ||
					aIndex >= vertices.Length || bIndex >= vertices.Length || cIndex >= vertices.Length)
					continue;

				var distanceSquared = DistanceSquaredPointToTriangle(
					point,
					visual.ToGlobal(vertices[aIndex]),
					visual.ToGlobal(vertices[bIndex]),
					visual.ToGlobal(vertices[cIndex]));
				closest = Mathf.Min(closest, distanceSquared);
				if (closest <= earlyExitDistanceSquared * 0.04f)
					return closest;
			}
		}
		return closest;
	}

	private static float DistanceSquaredPointToTriangle(Vector3 point, Vector3 a, Vector3 b, Vector3 c)
	{
		var ab = b - a;
		var ac = c - a;
		var ap = point - a;
		var d1 = ab.Dot(ap);
		var d2 = ac.Dot(ap);
		if (d1 <= 0.0f && d2 <= 0.0f)
			return point.DistanceSquaredTo(a);

		var bp = point - b;
		var d3 = ab.Dot(bp);
		var d4 = ac.Dot(bp);
		if (d3 >= 0.0f && d4 <= d3)
			return point.DistanceSquaredTo(b);

		var vc = d1 * d4 - d3 * d2;
		if (vc <= 0.0f && d1 >= 0.0f && d3 <= 0.0f)
		{
			var v = d1 / (d1 - d3);
			return point.DistanceSquaredTo(a + ab * v);
		}

		var cp = point - c;
		var d5 = ab.Dot(cp);
		var d6 = ac.Dot(cp);
		if (d6 >= 0.0f && d5 <= d6)
			return point.DistanceSquaredTo(c);

		var vb = d5 * d2 - d1 * d6;
		if (vb <= 0.0f && d2 >= 0.0f && d6 <= 0.0f)
		{
			var w = d2 / (d2 - d6);
			return point.DistanceSquaredTo(a + ac * w);
		}

		var va = d3 * d6 - d5 * d4;
		if (va <= 0.0f && d4 - d3 >= 0.0f && d5 - d6 >= 0.0f)
		{
			var w = (d4 - d3) / ((d4 - d3) + (d5 - d6));
			return point.DistanceSquaredTo(b + (c - b) * w);
		}

		var denominator = 1.0f / (va + vb + vc);
		var faceV = vb * denominator;
		var faceW = vc * denominator;
		return point.DistanceSquaredTo(a + ab * faceV + ac * faceW);
	}

	private bool ApplyStructureDamage(SurfaceState state, WeaponType weapon, ProjectileKind kind)
	{
		if (state.Broken)
			return false;

		state.Integrity = Mathf.Max(0.0f, state.Integrity - StructureDamage(weapon, kind));
		LastImpactDamagedStructure = true;
		LastImpactedStructureName = state.SurfaceName;
		LastStructureDamageProgress = 1.0f - state.Integrity;
		if (state.Integrity <= 0.0001f)
		{
			BreakStructure(state);
			LastImpactDestroyedStructure = true;
			return true;
		}

		UpdateStructureDamageVisual(state);
		return true;
	}

	private static float StructureDamage(WeaponType weapon, ProjectileKind kind)
	{
		var amount = weapon switch
		{
			WeaponType.Spark => 1.0f / 5.0f,
			WeaponType.Meteor => 1.0f / 3.0f,
			WeaponType.Inferno => 1.0f / 2.0f,
			_ => 1.0f / 5.0f
		};
		if (kind == ProjectileKind.ScatterFragment)
			amount *= 0.28f;
		return amount;
	}

	private static void UpdateStructureDamageVisual(SurfaceState state)
	{
		var damage = Mathf.Clamp(1.0f - state.Integrity, 0.0f, 1.0f);
		state.DamageOverlay ??= new StandardMaterial3D
		{
			Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
			ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
			EmissionEnabled = true,
			Emission = new Color(1.0f, 0.015f, 0.01f),
			Roughness = 0.8f
		};
		state.DamageOverlay.AlbedoColor = new Color(
			1.0f,
			Mathf.Lerp(0.18f, 0.01f, damage),
			Mathf.Lerp(0.12f, 0.005f, damage),
			Mathf.Lerp(0.12f, 0.68f, damage));
		state.DamageOverlay.EmissionEnergyMultiplier = Mathf.Lerp(0.25f, 1.65f, damage);
		state.Visual.MaterialOverlay = state.DamageOverlay;
	}

	private static void BreakStructure(SurfaceState state)
	{
		state.Broken = true;
		state.Visual.Visible = false;
		state.Collision.SetDeferred(CollisionShape3D.PropertyName.Disabled, true);
		if (state.Collision.GetParent() is CollisionObject3D body)
		{
			body.SetDeferred(CollisionObject3D.PropertyName.CollisionLayer, 0u);
			body.SetDeferred(CollisionObject3D.PropertyName.CollisionMask, 0u);
		}
	}

	private void SpawnGroundDebris(Vector3 impact, WeaponType weapon, ProjectileKind kind)
	{
		if (_groundMaterial == null)
			return;

		var count = weapon switch
		{
			WeaponType.Spark => 6,
			WeaponType.Meteor => 10,
			WeaponType.Inferno => 13,
			_ => 6
		};
		if (kind == ProjectileKind.ScatterFragment)
			count = 3;

		var root = new Node3D
		{
			Name = "TerrainDebris"
		};
		AddChild(root);
		root.GlobalPosition = impact + Vector3.Up * 0.18f;

		for (var i = 0; i < count; i++)
		{
			var size = new Vector3(
				_rng.RandfRange(0.16f, 0.42f),
				_rng.RandfRange(0.10f, 0.30f),
				_rng.RandfRange(0.16f, 0.42f));
			var horizontal = new Vector3(
				_rng.RandfRange(-1.0f, 1.0f),
				0.0f,
				_rng.RandfRange(-1.0f, 1.0f));
			if (horizontal.LengthSquared() < 0.05f)
				horizontal = Vector3.Right;
			horizontal = horizontal.Normalized();

			var chunk = new RigidBody3D
			{
				Name = $"Chunk{i + 1}",
				Mass = 0.08f,
				GravityScale = 1.15f,
				CollisionLayer = 0,
				CollisionMask = 1,
				Position = horizontal * _rng.RandfRange(0.05f, 0.45f) +
						   Vector3.Up * _rng.RandfRange(0.0f, 0.18f),
				Rotation = new Vector3(
					_rng.RandfRange(0.0f, Mathf.Tau),
					_rng.RandfRange(0.0f, Mathf.Tau),
					_rng.RandfRange(0.0f, Mathf.Tau)),
				LinearVelocity = horizontal * _rng.RandfRange(1.3f, 3.7f) +
								 Vector3.Up * _rng.RandfRange(3.8f, 7.0f),
				AngularVelocity = new Vector3(
					_rng.RandfRange(-9.0f, 9.0f),
					_rng.RandfRange(-9.0f, 9.0f),
					_rng.RandfRange(-9.0f, 9.0f))
			};
			root.AddChild(chunk);

			chunk.AddChild(new MeshInstance3D
			{
				Mesh = new BoxMesh
				{
					Size = size,
					Material = _groundMaterial
				}
			});
			chunk.AddChild(new CollisionShape3D
			{
				Shape = new BoxShape3D { Size = size }
			});
		}

		GetTree().CreateTimer(DebrisLifetimeSeconds).Timeout += () =>
		{
			if (IsInstanceValid(root))
				root.QueueFree();
		};
	}

	private static bool IsImpactNearSurface(MeshInstance3D visual, Vector3 globalImpact, float radius)
	{
		var localImpact = visual.ToLocal(globalImpact);
		return visual.GetAabb().Grow(radius).HasPoint(localImpact);
	}

	private static bool DeformSurface(
		SurfaceState state,
		Vector3 globalImpact,
		Vector3 incomingDirection,
		float radius,
		float depth)
	{
		if (state.Visual.Mesh is not ArrayMesh currentMesh)
			return false;

		var rebuilt = new ArrayMesh();
		var changed = false;
		for (var surfaceIndex = 0; surfaceIndex < currentMesh.GetSurfaceCount(); surfaceIndex++)
		{
			var arrays = currentMesh.SurfaceGetArrays(surfaceIndex);
			var vertices = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
			if (vertices.Length == 0)
				continue;
			var colors = arrays[(int)Mesh.ArrayType.Color].AsColorArray();
			if (colors.Length != vertices.Length)
			{
				colors = new Color[vertices.Length];
				Array.Fill(colors, Colors.White);
			}
			var worldVertices = new Vector3[vertices.Length];
			for (var vertexIndex = 0; vertexIndex < vertices.Length; vertexIndex++)
				worldVertices[vertexIndex] = state.Visual.ToGlobal(vertices[vertexIndex]);
			var triangleFalloff = state.IsTerrain
				? BuildLargeTriangleFalloff(arrays, worldVertices, globalImpact, radius)
				: new float[vertices.Length];

			for (var vertexIndex = 0; vertexIndex < vertices.Length; vertexIndex++)
			{
				var worldVertex = worldVertices[vertexIndex];
				var distance = state.IsTerrain
					? new Vector2(worldVertex.X - globalImpact.X, worldVertex.Z - globalImpact.Z).Length()
					: worldVertex.DistanceTo(globalImpact);
				var falloff = distance < radius ? SmoothImpactFalloff(1.0f - distance / radius) : 0.0f;
				falloff = Mathf.Max(falloff, triangleFalloff[vertexIndex]);
				if (falloff <= 0.0f)
					continue;

				var key = (surfaceIndex, vertexIndex);
				state.AccumulatedDeformation.TryGetValue(key, out var accumulated);
				var available = Mathf.Max(0.0f, state.MaximumDeformation - accumulated);
				var amount = Mathf.Min(depth * falloff, available);
				if (amount <= 0.0005f)
					continue;

				var displacement = state.IsTerrain
					? Vector3.Down * amount
					: incomingDirection * amount;
				vertices[vertexIndex] = state.Visual.ToLocal(worldVertex + displacement);
				var newAccumulated = accumulated + amount;
				state.AccumulatedDeformation[key] = newAccumulated;
				if (state.IsTerrain)
				{
					colors[vertexIndex] = DamageTint(newAccumulated / state.MaximumDeformation);
					if (newAccumulated >= state.MaximumDeformation - 0.001f)
						state.DestroyedVertices.Add(key);
				}
				changed = true;
			}

			arrays[(int)Mesh.ArrayType.Vertex] = vertices;
			arrays[(int)Mesh.ArrayType.Color] = colors;
			RemoveDestroyedTriangles(state, surfaceIndex, arrays);
			if (surfaceIndex == 0)
				state.PrimarySurfaceVertices = vertices;
			if (arrays[(int)Mesh.ArrayType.Index].AsInt32Array().Length < 3)
				continue;
			RecalculateNormals(arrays);
			rebuilt.AddSurfaceFromArrays(currentMesh.SurfaceGetPrimitiveType(surfaceIndex), arrays);
			rebuilt.SurfaceSetMaterial(surfaceIndex, currentMesh.SurfaceGetMaterial(surfaceIndex));
		}

		if (!changed)
			return false;

		state.Visual.Mesh = rebuilt;
		if (rebuilt.GetSurfaceCount() == 0)
		{
			state.Visual.Visible = false;
			state.Collision.SetDeferred(CollisionShape3D.PropertyName.Disabled, true);
			return true;
		}
		// Impacts commonly arrive during a physics contact callback. Defer the shape
		// replacement so PhysicsServer is no longer flushing its query queue.
		state.Collision.SetDeferred(CollisionShape3D.PropertyName.Shape, rebuilt.CreateTrimeshShape());
		return true;
	}

	private static void RemoveDestroyedTriangles(
		SurfaceState state,
		int surfaceIndex,
		Godot.Collections.Array arrays)
	{
		var indices = arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
		if (indices.Length < 3 || state.DestroyedVertices.Count == 0)
			return;

		var remaining = new List<int>(indices.Length);
		for (var index = 0; index + 2 < indices.Length; index += 3)
		{
			var a = indices[index];
			var b = indices[index + 1];
			var c = indices[index + 2];
			if (state.DestroyedVertices.Contains((surfaceIndex, a)) ||
				state.DestroyedVertices.Contains((surfaceIndex, b)) ||
				state.DestroyedVertices.Contains((surfaceIndex, c)))
				continue;
			remaining.Add(a);
			remaining.Add(b);
			remaining.Add(c);
		}
		arrays[(int)Mesh.ArrayType.Index] = remaining.ToArray();
	}

	private static float[] BuildLargeTriangleFalloff(
		Godot.Collections.Array arrays,
		Vector3[] worldVertices,
		Vector3 globalImpact,
		float radius)
	{
		var supplemental = new float[worldVertices.Length];
		var indices = arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
		var triangleCount = indices.Length >= 3 ? indices.Length / 3 : worldVertices.Length / 3;
		var impact2D = new Vector2(globalImpact.X, globalImpact.Z);

		for (var triangle = 0; triangle < triangleCount; triangle++)
		{
			var aIndex = indices.Length >= 3 ? indices[triangle * 3] : triangle * 3;
			var bIndex = indices.Length >= 3 ? indices[triangle * 3 + 1] : triangle * 3 + 1;
			var cIndex = indices.Length >= 3 ? indices[triangle * 3 + 2] : triangle * 3 + 2;
			if (aIndex < 0 || bIndex < 0 || cIndex < 0 ||
				aIndex >= worldVertices.Length || bIndex >= worldVertices.Length || cIndex >= worldVertices.Length)
				continue;

			var a = new Vector2(worldVertices[aIndex].X, worldVertices[aIndex].Z);
			var b = new Vector2(worldVertices[bIndex].X, worldVertices[bIndex].Z);
			var c = new Vector2(worldVertices[cIndex].X, worldVertices[cIndex].Z);
			if (impact2D.DistanceTo(a) < radius || impact2D.DistanceTo(b) < radius || impact2D.DistanceTo(c) < radius)
				continue;

			var triangleDistance = DistancePointToTriangle2D(impact2D, a, b, c);
			if (triangleDistance >= radius)
				continue;

			var falloff = SmoothImpactFalloff(1.0f - triangleDistance / radius);
			supplemental[aIndex] = Mathf.Max(supplemental[aIndex], falloff);
			supplemental[bIndex] = Mathf.Max(supplemental[bIndex], falloff);
			supplemental[cIndex] = Mathf.Max(supplemental[cIndex], falloff);
		}

		return supplemental;
	}

	private static float DistancePointToTriangle2D(Vector2 point, Vector2 a, Vector2 b, Vector2 c)
	{
		var crossAB = (b - a).Cross(point - a);
		var crossBC = (c - b).Cross(point - b);
		var crossCA = (a - c).Cross(point - c);
		var hasNegative = crossAB < 0.0f || crossBC < 0.0f || crossCA < 0.0f;
		var hasPositive = crossAB > 0.0f || crossBC > 0.0f || crossCA > 0.0f;
		if (!(hasNegative && hasPositive))
			return 0.0f;

		return Mathf.Min(
			DistancePointToSegment2D(point, a, b),
			Mathf.Min(
				DistancePointToSegment2D(point, b, c),
				DistancePointToSegment2D(point, c, a)));
	}

	private static float DistancePointToSegment2D(Vector2 point, Vector2 a, Vector2 b)
	{
		var segment = b - a;
		if (segment.LengthSquared() <= 0.000001f)
			return point.DistanceTo(a);

		var t = Mathf.Clamp((point - a).Dot(segment) / segment.LengthSquared(), 0.0f, 1.0f);
		return point.DistanceTo(a + segment * t);
	}

	private static float SmoothImpactFalloff(float value)
	{
		value = Mathf.Clamp(value, 0.0f, 1.0f);
		return value * value * (3.0f - 2.0f * value);
	}

	private static Color DamageTint(float deformation01)
	{
		var amount = Mathf.Clamp(Mathf.Pow(deformation01, 0.62f), 0.0f, 1.0f);
		return new Color(
			Mathf.Lerp(1.0f, 0.19f, amount),
			Mathf.Lerp(1.0f, 0.25f, amount),
			Mathf.Lerp(1.0f, 0.38f, amount),
			1.0f);
	}

	private static void RecalculateNormals(Godot.Collections.Array arrays)
	{
		var vertices = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
		var indices = arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
		if (vertices.Length == 0 || indices.Length < 3)
			return;

		var normals = new Vector3[vertices.Length];
		for (var i = 0; i + 2 < indices.Length; i += 3)
		{
			var a = indices[i];
			var b = indices[i + 1];
			var c = indices[i + 2];
			if (a < 0 || b < 0 || c < 0 || a >= vertices.Length || b >= vertices.Length || c >= vertices.Length)
				continue;
			var normal = (vertices[b] - vertices[a]).Cross(vertices[c] - vertices[a]);
			if (normal.LengthSquared() < 0.000001f)
				continue;
			normals[a] += normal;
			normals[b] += normal;
			normals[c] += normal;
		}
		for (var i = 0; i < normals.Length; i++)
			normals[i] = normals[i].LengthSquared() > 0.000001f ? normals[i].Normalized() : Vector3.Up;
		arrays[(int)Mesh.ArrayType.Normal] = normals;
	}

	private static float ImpactRadius(WeaponType weapon, ProjectileKind kind)
	{
		var radius = weapon switch
		{
			WeaponType.Spark => PrimaryShotRadius,
			WeaponType.Meteor => PrimaryShotRadius * 2.0f,
			WeaponType.Inferno => PrimaryShotRadius * 2.4f,
			_ => PrimaryShotRadius
		};

		// Fragmentos divididos preservam a força total do tiro sem criarem
		// várias crateras grandes sobrepostas.
		if (kind == ProjectileKind.ScatterFragment)
			radius *= 0.48f;

		return radius;
	}

	private static float ImpactDepth(WeaponType weapon, ProjectileKind kind, int damage)
	{
		var depth = weapon switch
		{
			WeaponType.Spark => PrimaryShotDepth,
			WeaponType.Meteor => PrimaryShotDepth * 2.0f,
			WeaponType.Inferno => PrimaryShotDepth * 2.4f,
			_ => PrimaryShotDepth
		};

		if (kind == ProjectileKind.ScatterFragment)
			depth *= 0.42f;

		return depth;
	}
}
