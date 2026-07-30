using System.Collections.Generic;

namespace Spellcasters;

public sealed class MageDefinition
{
	public MageDefinition(
		MageClass mageClass,
		string displayName,
		string subtitle,
		string menuImagePath,
		IReadOnlyDictionary<WeaponType, SkillDefinition> skills,
		IReadOnlyDictionary<string, SpriteSheetDefinition> sprites)
	{
		Class = mageClass;
		DisplayName = displayName;
		Subtitle = subtitle;
		MenuImagePath = menuImagePath;
		Skills = skills;
		Sprites = sprites;
	}

	public MageClass Class { get; }
	public string DisplayName { get; }
	public string Subtitle { get; }
	public string MenuImagePath { get; }
	public IReadOnlyDictionary<WeaponType, SkillDefinition> Skills { get; }
	public IReadOnlyDictionary<string, SpriteSheetDefinition> Sprites { get; }

	public SkillDefinition Skill(WeaponType slot)
	{
		return Skills.TryGetValue(slot, out var skill) ? skill : Skills[WeaponType.Spark];
	}

	public bool TryGetSkill(WeaponType slot, out SkillDefinition skill)
	{
		return Skills.TryGetValue(slot, out skill!);
	}

	public SpriteSheetDefinition Sprite(string key)
	{
		return Sprites.TryGetValue(key, out var sprite) ? sprite : Sprites["idle_front"];
	}
}

public sealed class SkillDefinition
{
	public SkillDefinition(string label, int shotsPerTurn, int damage, ProjectileKind projectileKind, SkillPattern pattern = SkillPattern.SingleProjectile, bool allowsWallBounce = false)
	{
		Label = label;
		ShotsPerTurn = shotsPerTurn;
		Damage = damage;
		ProjectileKind = projectileKind;
		Pattern = pattern;
		AllowsWallBounce = allowsWallBounce;
	}

	public string Label { get; }
	public int ShotsPerTurn { get; }
	public int Damage { get; }
	public ProjectileKind ProjectileKind { get; }
	public SkillPattern Pattern { get; }
	public bool AllowsWallBounce { get; }
}

public sealed class SpriteSheetDefinition
{
	public SpriteSheetDefinition(string texturePath, int frameWidth, int frameHeight, int frameCount, int columns, int startFrame = 0, float frameSeconds = 0.11f)
	{
		TexturePath = texturePath;
		FrameWidth = frameWidth;
		FrameHeight = frameHeight;
		FrameCount = frameCount;
		Columns = columns;
		StartFrame = startFrame;
		FrameSeconds = frameSeconds;
	}

	public string TexturePath { get; }
	public int FrameWidth { get; }
	public int FrameHeight { get; }
	public int FrameCount { get; }
	public int Columns { get; }
	public int StartFrame { get; }
	public float FrameSeconds { get; }
}

public static class MageDefinitions
{
	private static readonly IReadOnlyDictionary<MageClass, MageDefinition> Definitions =
		new Dictionary<MageClass, MageDefinition>
		{
			[MageClass.Nydus] = new(
				MageClass.Nydus,
				"Nydus",
				"",
				"res://assets/sprites/player/menu.png",
				new Dictionary<WeaponType, SkillDefinition>
				{
					[WeaponType.Spark] = new("Spark", 2, 12, ProjectileKind.FireSpark),
					[WeaponType.Meteor] = new("Meteor", 1, 26, ProjectileKind.FireMeteor),
					[WeaponType.Inferno] = new("Bounce", 1, 32, ProjectileKind.FireBounce, allowsWallBounce: true)
				},
				new Dictionary<string, SpriteSheetDefinition>
				{
					["idle_front"] = new("res://assets/sprites/player/idle_front.png", 128, 128, 13, 4),
					["idle_back"] = new("res://assets/sprites/player/idle_back.png", 132, 133, 13, 4),
					["idle_side"] = new("res://assets/sprites/player/idle_side.png", 145, 135, 13, 4),
					["walking_front"] = new("res://assets/sprites/player/walking_front.png", 128, 128, 13, 4),
					["walking_back"] = new("res://assets/sprites/player/walking_back.png", 132, 133, 13, 4),
					["back_static"] = new("res://assets/sprites/player/back_static.png", 132, 133, 1, 1),
					["side_static"] = new("res://assets/sprites/player/side_static.png", 126, 137, 1, 1)
				}),
			[MageClass.IceMage] = new(
				MageClass.IceMage,
				"Fey",
				"",
				"res://assets/sprites/player/ice_mage/menu.png",
				new Dictionary<WeaponType, SkillDefinition>
				{
					[WeaponType.Spark] = new("Shard", 2, 10, ProjectileKind.IceShard),
					[WeaponType.Meteor] = new("Torrent", 1, 5, ProjectileKind.IceShard, SkillPattern.IceTorrent),
					[WeaponType.Inferno] = new("Marker", 1, 6, ProjectileKind.IceMarker, SkillPattern.IceMarker)
				},
				new Dictionary<string, SpriteSheetDefinition>
				{
					["idle_front"] = new("res://assets/sprites/player/ice_mage/front_idle.png", 128, 128, 12, 4, 1),
					["idle_back"] = new("res://assets/sprites/player/ice_mage/back_idle.png", 127, 129, 13, 4),
					["idle_side"] = new("res://assets/sprites/player/ice_mage/side_idle.png", 128, 132, 13, 4),
					["walking_front"] = new("res://assets/sprites/player/ice_mage/walking_front.png", 128, 128, 13, 4),
					["walking_back"] = new("res://assets/sprites/player/ice_mage/walking_back.png", 127, 129, 13, 4),
					["back_static"] = new("res://assets/sprites/player/ice_mage/back.png", 127, 129, 1, 1),
					["side_static"] = new("res://assets/sprites/player/ice_mage/side_default]1.png", 128, 132, 1, 1)
				}),
			[MageClass.Archer] = new(
				MageClass.Archer,
				"Kali",
				"",
				"res://assets/sprites/player/archer/concept.png",
				new Dictionary<WeaponType, SkillDefinition>
				{
					[WeaponType.Spark] = new("Arrow", 2, 11, ProjectileKind.Arrow),
					[WeaponType.Meteor] = new("Grease", 1, 7, ProjectileKind.PoisonArrow, SkillPattern.PoisonPool),
					[WeaponType.Inferno] = new("Scatter", 1, 7, ProjectileKind.ScatterArrow, SkillPattern.ScatterShot)
				},
				new Dictionary<string, SpriteSheetDefinition>
				{
					["idle_front"] = new("res://assets/sprites/player/archer/front_idle.png", 130, 131, 13, 4),
					["idle_back"] = new("res://assets/sprites/player/archer/back_idle.png", 126, 127, 13, 4),
					["idle_side"] = new("res://assets/sprites/player/archer/side_idle.png", 127, 135, 13, 4),
					["walking_front"] = new("res://assets/sprites/player/archer/walking_front.png", 130, 131, 13, 4),
					["walking_back"] = new("res://assets/sprites/player/archer/walking_back.png", 126, 127, 13, 4),
					["back_static"] = new("res://assets/sprites/player/archer/bawckconcept - Copy.png", 126, 127, 1, 1),
					["side_static"] = new("res://assets/sprites/player/archer/sideconcept.png", 127, 135, 1, 1),
					["bow_drawing_front"] = new("res://assets/sprites/player/archer/bow_drawing_front.png", 130, 131, 13, 4),
					["bow_drawing_back"] = new("res://assets/sprites/player/archer/bow_drawing_back.png", 126, 127, 13, 4),
					["bow_draw_front"] = new("res://assets/sprites/player/archer/bow_draw_front.png", 130, 138, 11, 4, 2),
					["bow_draw_back"] = new("res://assets/sprites/player/archer/bow_draw_back.png", 122, 135, 8, 4)
				}),
			[MageClass.Assassin] = new(
				MageClass.Assassin,
				"Nameless",
				"",
				"res://assets/sprites/player/assasin/assassin2.png",
				new Dictionary<WeaponType, SkillDefinition>
				{
					[WeaponType.Spark] = new("Mark", 2, 10, ProjectileKind.Scythe),
					[WeaponType.Meteor] = new("Chains", 1, 18, ProjectileKind.DualScythe),
					[WeaponType.Inferno] = new("Execute", 1, 10, ProjectileKind.ExecutionScythe)
				},
				new Dictionary<string, SpriteSheetDefinition>
				{
					["idle_front"] = new("res://assets/sprites/player/assasin/front_idle.png", 131, 134, 5, 5),
					["idle_back"] = new("res://assets/sprites/player/assasin/back_idle.png", 143, 139, 5, 5),
					["idle_side"] = new("res://assets/sprites/player/assasin/sideview.png", 131, 134, 5, 5),
					["walking_front"] = new("res://assets/sprites/player/assasin/walking_front.png", 131, 134, 5, 5),
					["walking_back"] = new("res://assets/sprites/player/assasin/walking_back.png", 143, 139, 13, 5, 4),
					["back_static"] = new("res://assets/sprites/player/assasin/backview.png", 143, 139, 1, 1),
					["side_static"] = new("res://assets/sprites/player/assasin/sideview.png", 131, 134, 1, 1),
					["throwing_front"] = new("res://assets/sprites/player/assasin/throwing_front.png", 131, 134, 5, 5, 0, 0.05f),
					["throwing_back"] = new("res://assets/sprites/player/assasin/throw_back.png", 143, 139, 5, 5, 0, 0.05f)
				})
			,
			[MageClass.Kaori] = new(
				MageClass.Kaori,
				"Kaori",
				"Healer",
				"res://assets/sprites/player/kaori/frontdefault.png",
				new Dictionary<WeaponType, SkillDefinition>
				{
					[WeaponType.Spark] = new("Orb", 2, 9, ProjectileKind.HealerOrb),
					[WeaponType.Meteor] = new("Pulse", 1, 7, ProjectileKind.HealerKnockback),
					[WeaponType.Inferno] = new("Bind", 1, 4, ProjectileKind.HealerBind),
					[WeaponType.Utility] = new("Link", 1, 0, ProjectileKind.HealerBindPulse, SkillPattern.BindPulse)
				},
				new Dictionary<string, SpriteSheetDefinition>
				{
					["idle_front"] = new("res://assets/sprites/player/kaori/front_idle.png", 132, 128, 17, 5),
					["idle_back"] = new("res://assets/sprites/player/kaori/back_idle.png", 132, 134, 17, 5),
					["idle_side"] = new("res://assets/sprites/player/kaori/front_idle.png", 132, 128, 17, 5),
					["walking_front"] = new("res://assets/sprites/player/kaori/walking_front.png", 132, 128, 17, 5),
					["walking_back"] = new("res://assets/sprites/player/kaori/walking_back.png", 132, 134, 17, 5),
					["back_static"] = new("res://assets/sprites/player/kaori/back_idle.png", 132, 134, 1, 5),
					["side_static"] = new("res://assets/sprites/player/kaori/front_idle.png", 132, 128, 1, 5)
				}),
			[MageClass.Yamari] = new(
				MageClass.Yamari,
				"Yamari",
				"Lanceiro",
				"res://assets/sprites/player/yamari/default.png",
				new Dictionary<WeaponType, SkillDefinition>
				{
					[WeaponType.Spark] = new("Spear", 2, 11, ProjectileKind.Spear),
					[WeaponType.Meteor] = new("Pike", 1, 20, ProjectileKind.HeavySpear),
					[WeaponType.Inferno] = new("Ghost", 1, 18, ProjectileKind.GhostSpear),
					[WeaponType.Utility] = new("Recall", 1, 12, ProjectileKind.Spear)
				},
				new Dictionary<string, SpriteSheetDefinition>
				{
					["idle_front"] = new("res://assets/sprites/player/yamari/front_idle.png", 128, 127, 17, 5),
					["idle_back"] = new("res://assets/sprites/player/yamari/back_idle.png", 124, 139, 14, 5, 3),
					["idle_side"] = new("res://assets/sprites/player/yamari/front_idle.png", 128, 127, 17, 5),
					["walking_front"] = new("res://assets/sprites/player/yamari/walking_front.png", 128, 127, 17, 5),
					["walking_back"] = new("res://assets/sprites/player/yamari/walking_back.png", 124, 139, 17, 5),
					["back_static"] = new("res://assets/sprites/player/yamari/back_idle.png", 124, 139, 1, 5, 3),
					["side_static"] = new("res://assets/sprites/player/yamari/front_idle.png", 128, 127, 1, 5)
				}),
			[MageClass.Dalia] = new(
				MageClass.Dalia,
				"Dalia",
				"Espadachim",
				"res://assets/sprites/player/Dalia/concept.png",
				new Dictionary<WeaponType, SkillDefinition>
				{
					[WeaponType.Spark] = new("Lançar", 1, 12, ProjectileKind.DaliaSword),
					[WeaponType.Meteor] = new("Investida", 1, 18, ProjectileKind.DaliaSword, SkillPattern.DaliaDash),
					[WeaponType.Inferno] = new("Retorno", 1, 16, ProjectileKind.DaliaSword, SkillPattern.DaliaRecall),
					[WeaponType.Utility] = new("Círculo", 1, 10, ProjectileKind.DaliaSword, SkillPattern.DaliaMelee)
				},
				new Dictionary<string, SpriteSheetDefinition>
				{
					["idle_front"] = new("res://assets/sprites/player/Dalia/front_idle.png", 130, 126, 13, 4),
					["idle_back"] = new("res://assets/sprites/player/Dalia/back_idle.png", 128, 127, 13, 4),
					["idle_side"] = new("res://assets/sprites/player/Dalia/side_idle.png", 126, 133, 1, 1),
					["walking_front"] = new("res://assets/sprites/player/Dalia/front_idle.png", 130, 126, 13, 4),
					["walking_back"] = new("res://assets/sprites/player/Dalia/walking_back.png", 128, 127, 17, 5),
					["back_static"] = new("res://assets/sprites/player/Dalia/back_idle.png", 128, 127, 1, 4),
					["side_static"] = new("res://assets/sprites/player/Dalia/side_idle.png", 126, 133, 1, 1)
				}),
			[MageClass.Maya] = new(
				MageClass.Maya,
				"Maya",
				"Mestra dos Chakrams",
				"res://assets/sprites/player/Maya/concept.png",
				new Dictionary<WeaponType, SkillDefinition>
				{
					[WeaponType.Spark] = new("Convergência", 1, 9, ProjectileKind.MayaChakram, SkillPattern.MayaTwinCurve),
					[WeaponType.Meteor] = new("Rastejante", 1, 16, ProjectileKind.MayaChakram, SkillPattern.MayaGroundRoller),
					[WeaponType.Inferno] = new("Órbita Dupla", 1, 8, ProjectileKind.MayaChakram, SkillPattern.MayaOrbit)
				},
				new Dictionary<string, SpriteSheetDefinition>
				{
					["idle_front"] = new("res://assets/sprites/player/Maya/front_idle.png", 122, 131, 17, 5),
					["idle_back"] = new("res://assets/sprites/player/Maya/back_idle.png", 119, 129, 17, 5),
					["idle_side"] = new("res://assets/sprites/player/Maya/sides.png", 119, 129, 1, 1),
					["walking_front"] = new("res://assets/sprites/player/Maya/walking_front.png", 122, 131, 17, 5),
					["walking_back"] = new("res://assets/sprites/player/Maya/walking_back.png", 119, 129, 15, 5, 2),
					["back_static"] = new("res://assets/sprites/player/Maya/back_idle.png", 119, 129, 1, 5),
					["side_static"] = new("res://assets/sprites/player/Maya/sides.png", 119, 129, 1, 1)
				})
		};

	public static MageDefinition Get(MageClass mageClass)
	{
		return Definitions.TryGetValue(mageClass, out var definition) ? definition : Definitions[MageClass.Nydus];
	}

	public static IEnumerable<MageDefinition> All
	{
		get
		{
			yield return Definitions[MageClass.Maya];
			yield return Definitions[MageClass.Dalia];
			foreach (var definition in Definitions.Values)
			{
				if (definition.Class is not MageClass.Dalia and not MageClass.Maya)
					yield return definition;
			}
		}
	}
}
