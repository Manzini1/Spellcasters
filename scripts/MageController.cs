using Godot;

namespace Spellcasters;

public partial class MageController : StaticBody3D
{
	private const float TargetSpriteHeight = 2.25f;
	private const float SpriteCenterY = 1.05f;
	private const float MuzzleBaseY = 1.24f;
	private const float NameLabelBaseY = 2.72f;
	private const float HpLabelBaseY = 2.42f;
	private const float HpBarWidth = 1.35f;
	private const float HpBarHeight = 0.18f;

	public enum ViewOverride
	{
		Auto,
		Front,
		Back,
		SideLeft,
		SideRight
	}

	[Export]
	public bool IsPlayerControlled { get; set; }

	[Export]
	public int Team { get; set; }

	[Export]
	public string DisplayName { get; set; } = "";

	public int Health { get; private set; } = 100;
	public int HitsLandedForUltimate { get; private set; }
	public float FacingYaw { get; private set; }
	public MageClass Class { get; private set; } = MageClass.Nydus;

	public Marker3D Muzzle { get; private set; } = null!;
	private Sprite3D _sprite = null!;
	private Sprite3D _silhouetteSprite = null!;
	private MeshInstance3D _shadow = null!;
	private Node3D _hpBarRoot = null!;
	private MeshInstance3D _hpBarFill = null!;
	private StandardMaterial3D _hpBarFillMaterial = null!;
	private Label3D _nameLabel = null!;
	private Label3D _hpLabel = null!;
	private string _currentSheetKey = "";
	private int _animationFrame;
	private float _animationTime;
	private SheetAnimation _currentAnimation;
	private bool _bowAiming;
	private bool _bowDrawing;
	private bool _oneShotAnimation;
	private Color _spriteTint = Colors.White;
	private float _spriteOpacity = 1.0f;

	private readonly struct SheetAnimation
	{
		public SheetAnimation(string key, int frameWidth, int frameHeight, int frameCount, int columns, int startFrame = 0, float frameSeconds = 0.11f)
		{
			Key = key;
			FrameWidth = frameWidth;
			FrameHeight = frameHeight;
			FrameCount = frameCount;
			Columns = columns;
			StartFrame = startFrame;
			FrameSeconds = frameSeconds;
		}

		public string Key { get; }
		public int FrameWidth { get; }
		public int FrameHeight { get; }
		public int FrameCount { get; }
		public int Columns { get; }
		public int StartFrame { get; }
		public float FrameSeconds { get; }
	}

	public override void _Ready()
	{
		CollisionLayer = 2;
		CollisionMask = 4;
		AddToGroup("mages");

		if (GetNodeOrNull<MeshInstance3D>("EditorMarker") is { } editorMarker)
			editorMarker.Visible = false;

		Muzzle = new Marker3D { Name = "Muzzle", Position = new Vector3(0, MuzzleBaseY, 0) };
		AddChild(Muzzle);

		_sprite = new Sprite3D
		{
			Name = "MageSprite",
			Texture = LoadPlayerTexture("idle_front") ?? CreateMageSheet(Team),
			PixelSize = 0.018f,
			Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
			RegionEnabled = true,
			Position = new Vector3(0, SpriteCenterY, 0)
		};
		AddChild(_sprite);

		_silhouetteSprite = new Sprite3D
		{
			Name = "OccludedSilhouette",
			Texture = _sprite.Texture,
			PixelSize = _sprite.PixelSize,
			Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
			RegionEnabled = true,
			Position = _sprite.Position,
			Visible = false,
			CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
			MaterialOverride = new StandardMaterial3D
			{
				AlbedoColor = new Color(0.18f, 0.72f, 1.0f, 0.5f),
				EmissionEnabled = true,
				Emission = new Color(0.08f, 0.5f, 1.0f),
				EmissionEnergyMultiplier = 1.15f,
				Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
				ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
				NoDepthTest = true,
				RenderPriority = 127
			}
		};
		AddChild(_silhouetteSprite);
		ApplySheet(GetSheetAnimation("idle_front"), false, true);

		_shadow = new MeshInstance3D
		{
			Name = "HoverShadow",
			Position = new Vector3(0, 0.018f, 0),
			Mesh = new CylinderMesh
			{
				TopRadius = 0.72f,
				BottomRadius = 0.72f,
				Height = 0.012f,
				RadialSegments = 48
			},
			MaterialOverride = new StandardMaterial3D
			{
				AlbedoColor = new Color(0.0f, 0.0f, 0.0f, 0.28f),
				Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
				ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
			}
		};
		AddChild(_shadow);

		var bodyCapsule = new CollisionShape3D
		{
			Name = "BodyHitbox",
			Position = new Vector3(0, 1.05f, 0),
			Shape = new CapsuleShape3D { Radius = 0.62f, Height = 2.15f }
		};
		AddChild(bodyCapsule);

		var bodyVolume = new CollisionShape3D
		{
			Name = "SpriteVolumeHitbox",
			Position = new Vector3(0, 1.05f, 0),
			Shape = new BoxShape3D { Size = new Vector3(1.35f, 2.05f, 0.82f) }
		};
		AddChild(bodyVolume);

		_nameLabel = new Label3D
		{
			Text = string.IsNullOrWhiteSpace(DisplayName) ? (IsPlayerControlled ? "Mago de Fogo" : "Mago Rival") : DisplayName,
			Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
			Position = new Vector3(0, NameLabelBaseY, 0),
			FontSize = 26,
			Modulate = ColorForTeam(Team)
		};
		AddChild(_nameLabel);

		CreateHpBar();

		RefreshPresentation();
	}

	public override void _Process(double delta)
	{
		if (_sprite == null || _currentAnimation.FrameCount <= 1)
			return;

		_animationTime += (float)delta;
		if (_animationTime < _currentAnimation.FrameSeconds)
			return;

		_animationTime = 0.0f;
		if (_oneShotAnimation && _animationFrame >= _currentAnimation.FrameCount - 1)
		{
			_oneShotAnimation = false;
			_currentSheetKey = "";
			return;
		}

		if (_bowAiming && _bowDrawing && _currentSheetKey.StartsWith("bow_drawing", System.StringComparison.Ordinal) && _animationFrame >= _currentAnimation.FrameCount - 1)
		{
			_bowDrawing = false;
			_currentSheetKey = "";
			return;
		}

		_animationFrame = (_animationFrame + 1) % _currentAnimation.FrameCount;
		ApplyFrameRegion();
	}

	public bool CanUseUltimate() => HitsLandedForUltimate >= 4;

	public bool IsAlive => Health > 0;

	public void RefreshPresentation()
	{
		if (_nameLabel != null)
		{
			_nameLabel.Text = string.IsNullOrWhiteSpace(DisplayName) ? (IsPlayerControlled ? "Mago de Fogo" : "Mago Rival") : DisplayName;
			_nameLabel.Modulate = ColorForTeam(Team);
		}

		if (_sprite != null)
			UpdateViewFromCamera(GlobalPosition + Vector3.Back, ViewOverride.Auto);
	}

	public void SetDisplayName(string displayName)
	{
		DisplayName = displayName;
		if (_nameLabel != null)
		{
			_nameLabel.Text = string.IsNullOrWhiteSpace(DisplayName) ? (IsPlayerControlled ? "Mago de Fogo" : "Mago Rival") : DisplayName;
			_nameLabel.Modulate = ColorForTeam(Team);
		}
	}

	public void SetMageClass(MageClass mageClass)
	{
		if (Class == mageClass && _sprite != null)
			return;

		Class = mageClass;
		_currentSheetKey = "";
		_bowAiming = false;
		_bowDrawing = false;
		_oneShotAnimation = false;
		if (_sprite != null)
			UpdateViewFromCamera(GlobalPosition + Vector3.Back, ViewOverride.Auto);
	}

	public void ChangeClassKeepingHealth(MageClass mageClass)
	{
		SetMageClass(mageClass);
		UpdateHpBar();
	}

	public void SetBowAiming(bool aiming)
	{
		if (_bowAiming == aiming)
			return;

		_bowAiming = aiming && Class == MageClass.Archer && IsAlive;
		_bowDrawing = _bowAiming;
		_currentSheetKey = "";
	}

	public void SetSpriteOpacity(float opacity)
	{
		if (_sprite == null || !IsAlive)
			return;

		_spriteOpacity = Mathf.Clamp(opacity, 0.25f, 1.0f);
		ApplySpriteModulate();
	}

	public void SetSpriteTint(Color tint)
	{
		_spriteTint = tint;
		if (_sprite == null || !IsAlive)
			return;

		ApplySpriteModulate();
	}

	public void SetOccludedSilhouette(bool visible)
	{
		if (_silhouetteSprite == null)
			return;

		_silhouetteSprite.Visible = visible && IsAlive;
	}

	private void ApplySpriteModulate()
	{
		if (_sprite == null)
			return;

		_sprite.Modulate = new Color(_spriteTint.R, _spriteTint.G, _spriteTint.B, _spriteOpacity);
	}

	public void PlayThrowAnimation(Vector3 cameraPosition)
	{
		if (Class != MageClass.Assassin || !IsAlive || _sprite == null)
			return;

		var toCamera = cameraPosition - GlobalPosition;
		toCamera.Y = 0.0f;
		var side = "front";
		if (toCamera.LengthSquared() > 0.001f)
		{
			var cameraYaw = Mathf.RadToDeg(Mathf.Atan2(toCamera.X, toCamera.Z));
			var angle = Mathf.Wrap(cameraYaw - FacingYaw, -180.0f, 180.0f);
			side = Mathf.Abs(angle) > 135.0f ? "back" : "front";
		}

		_bowAiming = false;
		_bowDrawing = false;
		_oneShotAnimation = true;
		_currentSheetKey = "";
		ApplySheet(GetSheetAnimation($"throwing_{side}"), false, true);
	}

	public void SetFacingFromWorldDirection(Vector3 direction)
	{
		direction.Y = 0.0f;
		if (direction.LengthSquared() < 0.001f)
			return;

		FacingYaw = Mathf.RadToDeg(Mathf.Atan2(direction.X, direction.Z));
	}

	public void UpdateViewFromCamera(Vector3 cameraPosition, ViewOverride viewOverride, bool isMoving = false)
	{
		if (_sprite == null)
			return;

		UpdateHpBarFacing(cameraPosition);

		if (!IsAlive)
		{
			ApplySheet(GetSheetAnimation("back_static"), false, false);
			return;
		}

		if (_oneShotAnimation)
			return;

		if (viewOverride != ViewOverride.Auto)
		{
			if (_bowAiming)
			{
				ApplyBowAimView(viewOverride is ViewOverride.Back ? "back" : "front");
				return;
			}

			ApplyOverrideView(viewOverride, isMoving);
			return;
		}

		var toCamera = cameraPosition - GlobalPosition;
		toCamera.Y = 0.0f;

		if (toCamera.LengthSquared() < 0.001f)
			return;

		var cameraYaw = Mathf.RadToDeg(Mathf.Atan2(toCamera.X, toCamera.Z));
		var angle = Mathf.Wrap(cameraYaw - FacingYaw, -180.0f, 180.0f);
		var absAngle = Mathf.Abs(angle);

		if (_bowAiming)
		{
			ApplyBowAimView(absAngle > 135.0f ? "back" : "front");
			return;
		}

		if (absAngle < 45.0f)
		{
			ApplySheet(GetSheetAnimation(isMoving ? "walking_front" : "idle_front"), false, true);
		}
		else if (absAngle > 135.0f)
		{
			ApplySheet(GetSheetAnimation(isMoving ? "walking_back" : "idle_back"), false, true);
		}
		else
		{
			ApplySheet(GetSheetAnimation("idle_side"), angle < 0.0f, true);
		}
	}

	private void ApplyBowAimView(string side)
	{
		var key = _bowDrawing ? $"bow_drawing_{side}" : $"bow_draw_{side}";
		ApplySheet(GetSheetAnimation(key), false, true);
	}

	private void ApplyOverrideView(ViewOverride viewOverride, bool isMoving)
	{
		switch (viewOverride)
		{
			case ViewOverride.Front:
				ApplySheet(GetSheetAnimation(isMoving ? "walking_front" : "idle_front"), false, true);
				break;
			case ViewOverride.Back:
				ApplySheet(GetSheetAnimation(isMoving ? "walking_back" : "idle_back"), false, true);
				break;
			case ViewOverride.SideLeft:
				ApplySheet(GetSheetAnimation("idle_side"), true, true);
				break;
			case ViewOverride.SideRight:
				ApplySheet(GetSheetAnimation("idle_side"), false, true);
				break;
		}
	}

	public void RegisterHit(WeaponType weapon)
	{
		HitsLandedForUltimate = Mathf.Min(4, HitsLandedForUltimate + 1);
	}

	private void CreateHpBar()
	{
		_hpBarRoot = new Node3D
		{
			Name = "HpBar",
			Position = new Vector3(0.0f, HpLabelBaseY, 0.0f)
		};
		AddChild(_hpBarRoot);

		var background = new MeshInstance3D
		{
			Name = "HpBarBackground",
			Mesh = new QuadMesh { Size = new Vector2(HpBarWidth + 0.08f, HpBarHeight + 0.07f) },
			MaterialOverride = new StandardMaterial3D
			{
				AlbedoColor = new Color(0.02f, 0.025f, 0.03f, 0.82f),
				Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
				ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
				BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled,
				CullMode = BaseMaterial3D.CullModeEnum.Disabled,
				NoDepthTest = true
			}
		};
		_hpBarRoot.AddChild(background);

		_hpBarFillMaterial = new StandardMaterial3D
		{
			AlbedoColor = new Color(0.14f, 0.92f, 0.24f, 0.58f),
			Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
			ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
			BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled,
			CullMode = BaseMaterial3D.CullModeEnum.Disabled,
			NoDepthTest = true
		};

		_hpBarFill = new MeshInstance3D
		{
			Name = "HpBarFill",
			Position = new Vector3(0.0f, 0.0f, 0.012f),
			Mesh = new QuadMesh { Size = new Vector2(HpBarWidth, HpBarHeight) },
			MaterialOverride = _hpBarFillMaterial
		};
		_hpBarRoot.AddChild(_hpBarFill);

		_hpLabel = new Label3D
		{
			Name = "HpBarValue",
			Text = $"{Health}",
			Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
			NoDepthTest = true,
			Position = new Vector3(0.0f, -0.018f, 0.09f),
			FontSize = 20,
			OutlineSize = 7,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center,
			Modulate = Colors.White
		};
		_hpBarRoot.AddChild(_hpLabel);
		UpdateHpBar();
	}

	private void UpdateHpBar()
	{
		if (_hpLabel != null)
			_hpLabel.Text = $"{Health}";
		if (_hpBarFill == null || _hpBarFillMaterial == null)
			return;

		var health01 = Mathf.Clamp(Health / 100.0f, 0.0f, 1.0f);
		_hpBarFill.Scale = new Vector3(health01, 1.0f, 1.0f);
		_hpBarFill.Position = new Vector3(-(HpBarWidth * (1.0f - health01)) * 0.5f, 0.0f, 0.012f);
		_hpBarFill.Visible = health01 > 0.0f;
		_hpBarFillMaterial.AlbedoColor = health01 > 0.55f
			? new Color(0.14f, 0.92f, 0.24f, 0.58f)
			: health01 > 0.25f
				? new Color(1.0f, 0.72f, 0.12f, 0.58f)
				: new Color(1.0f, 0.16f, 0.08f, 0.58f);
	}

	private void UpdateHpBarFacing(Vector3 cameraPosition)
	{
		// Hp bar parts use billboard materials/label mode, so the root stays stable over the character.
	}

	public void TakeDamage(int amount)
	{
		Health = Mathf.Max(0, Health - amount);
		UpdateHpBar();

		if (Health == 0)
		{
			if (_sprite != null)
			{
				ApplySheet(GetSheetAnimation("back_static"), false, false);
				_sprite.Modulate = new Color(0.75f, 0.75f, 0.75f, 0.82f);
			}
			if (_nameLabel != null)
				_nameLabel.Modulate = Colors.Gray;
		}
	}

	public void Heal(int amount)
	{
		if (!IsAlive)
			return;

		Health = Mathf.Min(100, Health + Mathf.Max(0, amount));
		UpdateHpBar();
		if (_sprite != null)
			ApplySpriteModulate();
		if (_nameLabel != null)
			_nameLabel.Modulate = ColorForTeam(Team);
	}

	public void ApplyNetworkState(Vector3 position, int health, int hitsLandedForUltimate, float facingYaw)
	{
		GlobalPosition = position;
		Health = Mathf.Max(0, health);
		HitsLandedForUltimate = Mathf.Clamp(hitsLandedForUltimate, 0, 4);
		FacingYaw = facingYaw;

		UpdateHpBar();

		if (_sprite != null)
		{
			if (Health <= 0)
			{
				ApplySheet(GetSheetAnimation("back_static"), false, false);
				_sprite.Modulate = new Color(0.75f, 0.75f, 0.75f, 0.82f);
			}
			else
			{
				ApplySpriteModulate();
			}
		}
	}

	private void ApplySheet(SheetAnimation animation, bool flipH, bool animate)
	{
		if (_currentSheetKey != animation.Key)
		{
			_sprite.Texture = LoadPlayerTexture(animation.Key) ?? CreateMageSheet(Team);
			if (_silhouetteSprite != null)
				_silhouetteSprite.Texture = _sprite.Texture;
			_currentSheetKey = animation.Key;
			_currentAnimation = animation;
			_animationFrame = 0;
			_animationTime = 0.0f;
			NormalizeSpriteSize();
			ApplyFrameRegion();
		}

		if (!animate && _animationFrame != 0)
		{
			_animationFrame = 0;
			ApplyFrameRegion();
		}

		_sprite.FlipH = flipH;
		if (_silhouetteSprite != null)
			_silhouetteSprite.FlipH = flipH;
	}

	private void ApplyFrameRegion()
	{
		if (_sprite.Texture == null || _currentAnimation.FrameWidth <= 0 || _currentAnimation.FrameHeight <= 0)
		{
			_sprite.RegionEnabled = false;
			if (_silhouetteSprite != null)
				_silhouetteSprite.RegionEnabled = false;
			return;
		}

		var sheetFrame = _currentAnimation.StartFrame + _animationFrame;
		var column = sheetFrame % _currentAnimation.Columns;
		var row = sheetFrame / _currentAnimation.Columns;
		_sprite.RegionEnabled = true;
		_sprite.RegionRect = new Rect2(column * _currentAnimation.FrameWidth, row * _currentAnimation.FrameHeight, _currentAnimation.FrameWidth, _currentAnimation.FrameHeight);
		if (_silhouetteSprite != null)
		{
			_silhouetteSprite.RegionEnabled = true;
			_silhouetteSprite.RegionRect = _sprite.RegionRect;
		}
	}

	private void NormalizeSpriteSize()
	{
		if (_sprite.Texture == null)
			return;

		var height = Mathf.Max(1, _currentAnimation.FrameHeight > 0 ? _currentAnimation.FrameHeight : _sprite.Texture.GetHeight());
		_sprite.PixelSize = TargetSpriteHeight / height;
		if (_silhouetteSprite != null)
			_silhouetteSprite.PixelSize = _sprite.PixelSize;
	}

	private SheetAnimation GetSheetAnimation(string key)
	{
		var sprite = MageDefinitions.Get(Class).Sprite(key);
		return new SheetAnimation(key, sprite.FrameWidth, sprite.FrameHeight, sprite.FrameCount, sprite.Columns, sprite.StartFrame, sprite.FrameSeconds);
	}

	private Texture2D? LoadPlayerTexture(string key)
	{
		var path = MageDefinitions.Get(Class).Sprite(key).TexturePath;
		return ResourceLoader.Exists(path) ? ResourceLoader.Load<Texture2D>(path) : null;
	}

	private static ImageTexture CreateMageSheet(int team)
	{
		var image = Image.CreateEmpty(256, 96, false, Image.Format.Rgba8);
		var robe = ColorForTeam(team);
		var trim = team switch
		{
			0 => new Color(1f, 0.75f, 0.12f),
			1 => new Color(0.55f, 0.9f, 1f),
			2 => new Color(0.75f, 1f, 0.5f),
			_ => new Color(1f, 0.65f, 1f)
		};

		for (var frame = 0; frame < 4; frame++)
		{
			var ox = frame * 64;
			image.FillRect(new Rect2I(ox + 23, 10, 18, 18), new Color(1f, 0.78f, 0.52f));
			image.FillRect(new Rect2I(ox + 14, 28, 36, 46), robe);
			image.FillRect(new Rect2I(ox + 18, 74, 10, 16), robe.Darkened(0.25f));
			image.FillRect(new Rect2I(ox + 36, 74, 10, 16), robe.Darkened(0.25f));
			image.FillRect(new Rect2I(ox + 10 + frame, 34, 9, 34), trim);
			image.FillRect(new Rect2I(ox + 45 - frame, 34, 9, 34), trim);
			image.FillRect(new Rect2I(ox + 24, 4, 16, 9), trim);
			image.FillRect(new Rect2I(ox + 28, 2, 8, 5), Colors.Yellow);
		}

		return ImageTexture.CreateFromImage(image);
	}

	private static Color ColorForTeam(int team)
	{
		return team switch
		{
			0 => new Color(0.95f, 0.18f, 0.05f),
			1 => new Color(0.05f, 0.35f, 0.95f),
			2 => new Color(0.15f, 0.72f, 0.18f),
			_ => new Color(0.68f, 0.18f, 0.95f)
		};
	}
}
