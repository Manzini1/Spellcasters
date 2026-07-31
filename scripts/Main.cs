using System;
using System.Collections.Generic;
using Godot;

namespace Spellcasters;

public partial class Main : Node3D
{
	private const float ArenaHalfSize = 30.0f;
	private const float ArenaGroundRadiusX = 46.0f;
	private const float ArenaGroundRadiusZ = 32.0f;
	private const float ArenaFallSafetyMargin = 5.0f;
	private const float DestroyedTerrainVoidY = -18.0f;
	private const float FloatingIslandDepth = 3.2f;
	private const string SpaceArenaScenePath = "res://arena_space_lowpoly.glb";
	private const string SpaceSkyPanoramaPath = "res://assets/backgrounds/universe_seamless.jpg";
	private const float MinPower = 0.8f;
	private const float MaxPower = 46.0f;
	private const float PowerCurveExponent = 1.35f;
	private const float ChargeSeconds = 3.0f;
	private const float MoveSpeed = 5.0f;
	private const float MoveAcceleration = 20.0f;
	private const float MovementBudgetPerTurn = 18.0f;
	private const float JumpVelocity = 7.2f;
	private const float PlayerGravity = 18.0f;
	private const float MaxStepUp = 0.42f;
	private const float GroundFollowDownSpeed = 10.0f;
	private const float TerrainProbeHeight = 2.6f;
	private const float MageCollisionRadius = 0.58f;
	private const float TeleportRange = 14.0f;
	private const float TeleportMarkerNudgeSpeed = 10.0f;
	private const float MouseLookSensitivity = 0.12f;
	private const float MouseAimSensitivity = 0.09f;
	private const float FreeCameraSpeed = 15.0f;
	private const float FreeCameraBoostMultiplier = 3.0f;
	private const float StickLookSpeed = 110.0f;
	private const float StickAimSpeed = 85.0f;
	private const float NorthCameraYaw = 180.0f;
	private const float DefaultCameraPitch = -16.0f;
	private const ulong DoubleTapMs = 350;
	private const float CameraDistance = 6.5f;
	private const float CameraHeight = 2.35f;
	private const float ProjectileCameraMinDistance = 10.0f;
	private const float ProjectileCameraMaxDistance = 18.0f;
	private const float ProjectileCameraHeight = 4.5f;
	private const float ProjectileCameraSideOffset = 8.5f;
	private const float ProjectileCameraBackDistanceScale = 0.58f;
	private const float ProjectileCameraLookAhead = 0.35f;
	private const float ProjectileGravity = 9.8f;
	private const float ProjectileWaitTimeoutSeconds = 12.0f;
	private const float PitDepth = 9.5f;
	private const int BurnStacksToIgnite = 2;
	private const int BurnTurnsOnIgnite = 2;
	private const int BurnDamagePerTurn = 8;
	private const int MaxChillStacks = 5;
	private const int DaliaMeleeChargesPerTurn = 2;
	private const float ChillMovePenaltyPerStack = 0.10f;
	private const float GreaseMoveSpeedMultiplier = 0.55f;
	private const float TerrainShakeDuration = 0.28f;
	private const float StickDeadzone = 0.18f;
	private const float WindGaugeMaxStrength = 3.8f;
	private const int NetworkPort = 7777;
	private const int MaxNetworkPlayers = 4;
	private const string MusicFolderPath = "res://assets/music";
	private const string IceShardPath = "res://assets/sprites/projectiles/ice_shard.png";
	private static readonly Vector2I[] ResolutionOptions =
	{
		new(1280, 720),
		new(1920, 1080),
		new(2560, 1440),
		new(3840, 2160)
	};

	private enum PendingStartAction
	{
		None,
		Local,
		Host,
		Join
	}

	private enum MatchMode
	{
		FreeForAll,
		Teams
	}

	private MageController _player = null!;
	private MageController _activeMage = null!;
	private MageController _targetMage = null!;
	private Camera3D _camera = null!;
	private DestructibleArena _destructibleArena = null!;
	private Projectile? _activeProjectile;
	private ChakramProjectile? _activeMayaRoller;
	private Node3D? _cinematicCameraTarget;
	private Vector3 _cinematicCameraVelocity;
	private Vector3 _impactCameraPosition;
	private Vector3 _impactCameraBackDirection = Vector3.Back;
	private float _impactCameraTimeRemaining;
	private float _cameraReturnBlendRemaining;
	private float _terrainShakeRemaining;
	private float _terrainShakeStrength;

	private Label _networkStatusLabel = null!;
	private Label _teamRosterLabel = null!;
	private Label _characterTeamRosterLabel = null!;
	private Label _localBotCountLabel = null!;
	private Button _addLocalBotButton = null!;
	private Button _removeLocalBotButton = null!;
	private LineEdit _joinIpInput = null!;
	private LineEdit _playerNameInput = null!;
	private Control _characterSelectMenu = null!;
	private Control _mainMenu = null!;
	private TextureRect _mainMenuBackground = null!;
	private readonly List<Texture2D> _mainMenuBackgroundFrames = new();
	private Control _settingsMenu = null!;
	private Control _gameHud = null!;
	private Control _matchOverlay = null!;
	private Label _matchOverlayLabel = null!;
	private Control _developerConsole = null!;
	private RichTextLabel _developerConsoleOutput = null!;
	private LineEdit _developerConsoleInput = null!;
	private HBoxContainer _skillBar = null!;
	private PanelContainer _teleportSlot = null!;
	private PanelContainer _sparkSlot = null!;
	private PanelContainer _meteorSlot = null!;
	private PanelContainer _infernoSlot = null!;
	private PanelContainer _utilitySlot = null!;
	private ProgressBar _powerBar = null!;
	private VerticalValueBar _movementBar = null!;
	private OptionButton _resolutionOption = null!;
	private OptionButton _matchModeOption = null!;
	private OptionButton _teamOption = null!;
	private OptionButton _characterTeamOption = null!;
	private CheckBox _fullscreenCheck = null!;
	private CheckBox _screenShakeCheck = null!;
	private HSlider _musicVolumeSlider = null!;
	private HSlider _sfxVolumeSlider = null!;
	private AudioStreamPlayer _musicPlayer = null!;
	private Control _powerBarFrame = null!;
	private Label _powerPercentLabel = null!;
	private Label _scatterSplitHintLabel = null!;
	private ColorRect _lastPowerMarker = null!;
	private Node3D _aimRig = null!;
	private Node3D _lastAimGhostRig = null!;
	private readonly List<MeshInstance3D> _aimTrajectorySegments = new();
	private readonly List<MeshInstance3D> _lastAimGhostSegments = new();
	private readonly List<Vector3> _lastLocalAimOffsets = new();
	private MeshInstance3D _teleportTargetMarker = null!;
	private Label3D _verticalAngleLabel = null!;
	private WindGauge _windGauge = null!;

	private WeaponType _selectedWeapon = WeaponType.Spark;
	private float _yaw;
	private float _pitch = 35.0f;
	private float _cameraYaw = NorthCameraYaw;
	private float _cameraPitch = DefaultCameraPitch;
	private float _power01;
	private float _movementSpentThisTurn;
	private float _currentMoveSpeed;
	private float _localVerticalVelocity;
	private float _projectileWaitSeconds;
	private float _lastLocalPower01 = -1.0f;
	private bool _localGrounded = true;
	private bool _aimMode;
	private bool _charging;
	private bool _waitingForProjectile;
	private bool _middleMouseHeld;
	private bool _teleportUsedThisTurn;
	private bool _teleportTargeting;
	private bool _teleportConfirmRequested;
	private bool _localMageMovedThisFrame;
	private bool _lastPadA;
	private bool _lastPadX;
	private bool _lastPadR3;
	private bool _lastPadR2;
	private ulong _lastMouseClickMs;
	private ulong _lastR3ClickMs;
	private int _shotsRemainingInTurn;
	private int _activeMageIndex;
	private int _localMageIndex;
	private int _turnsCompletedThisRound;
	private int _roundNumber = 1;
	private bool _matchOver;
	private bool _networkEnabled;
	private bool _isHost;
	private bool _gameStarted;
	private bool _restartScheduled;
	private bool _characterSelectForInMatch;
	private bool _freeWalk;
	private bool _freeCamera;
	private bool _screenShakeEnabled = true;
	private bool _yamariRecallUsedThisTurn;
	private bool _lastAimGhostPending;
	private bool _lastAimGhostVisibleThisTurn;
	private int _daliaMeleeUsesThisTurn;
	private MageClass _selectedMageClass = MageClass.Nydus;
	private MatchMode _selectedMatchMode = MatchMode.FreeForAll;
	private PendingStartAction _pendingStartAction = PendingStartAction.None;
	private int _selectedTeam;
	private Vector2 _mouseDelta;
	private float _freeCameraYaw;
	private float _freeCameraPitch;
	private Vector3 _windAcceleration;
	private Vector3 _teleportTargetPosition;
	private MageController.ViewOverride _localViewOverride = MageController.ViewOverride.Auto;
	private readonly List<MageController> _mages = new();
	private readonly List<MageController> _availableMages = new();
	private readonly List<HillDef> _hills = new();
	private readonly List<PlatformDef> _platforms = new();
	private readonly List<PitHoleDef> _pitHoles = new();
	private readonly List<PoisonPoolState> _poisonPools = new();
	private readonly List<KaoriBindState> _kaoriBinds = new();
	private readonly List<PersistentSpearState> _persistentSpears = new();
	private readonly Dictionary<MageController, DaliaSwordState> _daliaSwords = new();
	private readonly Dictionary<MageController, int> _mayaConvergenceHits = new();
	private readonly Dictionary<MageController, MageController> _lastNpcTargets = new();
	private readonly List<AudioStream> _musicPlaylist = new();
	private readonly Dictionary<long, int> _peerToMageIndex = new();
	private readonly Dictionary<MageController, int> _namelessMarks = new();
	private readonly Dictionary<MageController, Label3D> _namelessMarkVisuals = new();
	private readonly Dictionary<MageController, ChainRootState> _chainRoots = new();
	private readonly Dictionary<MageController, BurnState> _burnStates = new();
	private readonly Dictionary<MageController, Node3D> _burnVisuals = new();
	private readonly Dictionary<MageController, int> _chillStacks = new();
	private readonly Dictionary<MageController, Node3D> _chillVisuals = new();
	private readonly HashSet<MageController> _deathPromptsShown = new();
	private readonly HashSet<MageController> _fallingMages = new();
	private readonly RandomNumberGenerator _rng = new();
	private int _musicIndex = -1;
	private int _pendingProjectilesInShot;
	private int _remoteProjectilesInFlight;
	private int _shotSequenceId;
	private int _mainMenuBackgroundFrame;
	private float _mainMenuBackgroundElapsed;
	private int _localBotCount = 1;
	private Input.MouseModeEnum _mouseModeBeforeConsole = Input.MouseModeEnum.Visible;

	private readonly struct HillDef
	{
		public HillDef(Vector2 center, float radius, float height)
		{
			Center = center;
			Radius = radius;
			Height = height;
		}

		public Vector2 Center { get; }
		public float Radius { get; }
		public float Height { get; }
	}

	private readonly struct PlatformDef
	{
		public PlatformDef(Vector3 center, Vector3 size)
		{
			Center = center;
			Size = size;
		}

		public Vector3 Center { get; }
		public Vector3 Size { get; }
		public float TopY => Center.Y + Size.Y * 0.5f;

		public bool ContainsXZ(Vector3 position)
		{
			var offset = new Vector2(position.X - Center.X, position.Z - Center.Z);
			var radius = Mathf.Min(Size.X, Size.Z) * 0.45f;
			return offset.LengthSquared() <= radius * radius;
		}
	}

	private readonly struct PitHoleDef
	{
		public PitHoleDef(Vector2 center, float radius)
		{
			Center = center;
			Radius = radius;
		}

		public Vector2 Center { get; }
		public float Radius { get; }

		public bool ContainsXZ(Vector3 position)
		{
			return new Vector2(position.X, position.Z).DistanceTo(Center) <= Radius;
		}
	}

	private sealed class PoisonPoolState
	{
		public PoisonPoolState(Vector3 position, MageController owner, int explosionDamage, float radius, int roundsRemaining, Node3D visual)
		{
			Position = position;
			Owner = owner;
			ExplosionDamage = explosionDamage;
			Radius = radius;
			RoundsRemaining = roundsRemaining;
			Visual = visual;
		}

		public Vector3 Position { get; }
		public MageController Owner { get; }
		public int ExplosionDamage { get; }
		public float Radius { get; }
		public int RoundsRemaining { get; set; }
		public Node3D Visual { get; }
	}

	private sealed class BurnState
	{
		public int Stacks { get; set; }
		public int TurnsRemaining { get; set; }
	}

	private sealed class ChainRootState
	{
		public ChainRootState(Vector3 anchor, Node3D visual, MageController? owner, int appliedShotId)
		{
			Anchor = anchor;
			Visual = visual;
			Owner = owner;
			AppliedShotId = appliedShotId;
		}

		public Vector3 Anchor { get; }
		public Node3D Visual { get; }
		public MageController? Owner { get; }
		public int AppliedShotId { get; }
	}

	private sealed class KaoriBindState
	{
		public KaoriBindState(MageController owner, MageController target, Node3D visual)
		{
			Owner = owner;
			Target = target;
			Visual = visual;
		}

		public MageController Owner { get; }
		public MageController Target { get; }
		public Node3D Visual { get; }
		public int OwnerTurnsRemaining { get; set; } = 2;
		public bool TurnActive { get; set; }
		public bool UsedThisTurn { get; set; }
	}

	private sealed class PersistentSpearState
	{
		public PersistentSpearState(MageController owner, Node3D visual, int roundsRemaining)
		{
			Owner = owner;
			Visual = visual;
			RoundsRemaining = roundsRemaining;
		}

		public MageController Owner { get; }
		public Node3D Visual { get; }
		public int RoundsRemaining { get; set; }
	}

	private sealed class DaliaSwordState
	{
		public DaliaSwordState(MageController owner, Node3D visual)
		{
			Owner = owner;
			Visual = visual;
		}

		public MageController Owner { get; }
		public Node3D Visual { get; }
	}

	private MageController LocalMage => _localMageIndex >= 0 && _localMageIndex < _mages.Count ? _mages[_localMageIndex] : _player;
	private bool IsLocalTurn => _activeMage == LocalMage;
	public bool FreeCameraEnabled => _freeCamera;

	public override void _Ready()
	{
		GameDebugLog.ResetSession();
		GameDebugLog.Info("BOOT", $"Main ready. logPath={GameDebugLog.LogPath}");
		SetupInputActions();
		EnsureAudioBuses();
		Input.MouseMode = Input.MouseModeEnum.Visible;

		_rng.Randomize();
		BuildMusicPlayer();
		BuildArena();
		BuildCameraAndLighting();
		BuildMages();
		BuildUi();
		BuildAimIndicator();
		BuildTeleportTargetMarker();
		SetWindForRound();
		StartTurn(_player);
	}

	public override void _Input(InputEvent @event)
	{
		if (@event is not InputEventKey { Pressed: true, Echo: false } key)
			return;

		if (IsDeveloperConsoleToggleKey(key))
		{
			ToggleDeveloperConsole();
			GetViewport().SetInputAsHandled();
			return;
		}

		if (_developerConsole?.Visible == true && key.Keycode == Key.Escape)
		{
			SetDeveloperConsoleVisible(false);
			GetViewport().SetInputAsHandled();
		}
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (_developerConsole?.Visible == true)
			return;

		if (!_gameStarted)
			return;

		if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
		{
			if (_characterSelectMenu.Visible)
				CloseCharacterSelect();
			else
				ToggleInGameSettings();
			return;
		}

		if (_settingsMenu.Visible || _characterSelectMenu.Visible)
			return;

		if (@event is InputEventMouseMotion motion)
			_mouseDelta += motion.Relative;

		if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Middle } middleButton)
			_middleMouseHeld = middleButton.Pressed;

		if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
		{
			if (_teleportTargeting)
			{
				_teleportConfirmRequested = true;
				return;
			}

			RegisterNorthResetTap(ref _lastMouseClickMs);
		}

	}

	public override void _Process(double delta)
	{
		var step = (float)delta;
		UpdateMainMenuBackgroundAnimation(step);
		_localMageMovedThisFrame = false;
		_localViewOverride = MageController.ViewOverride.Auto;

		if (!_gameStarted)
		{
			UpdateMageSpriteViews();
			_mouseDelta = Vector2.Zero;
			return;
		}

		if (_settingsMenu.Visible || _characterSelectMenu.Visible || _developerConsole.Visible)
		{
			UpdateUi();
			UpdateMageSpriteViews();
			_mouseDelta = Vector2.Zero;
			return;
		}

		if (PadButtonJustPressed((int)JoyButton.RightStick, ref _lastPadR3))
			RegisterNorthResetTap(ref _lastR3ClickMs);

		if (_freeCamera)
		{
			ProcessFreeCamera(step);
		}
		else
		{
			if (!IsLocalTurn && !_matchOver && _activeProjectile == null && _cinematicCameraTarget == null)
				ProcessSpectatorCameraLook(step);
			UpdateCamera(step);
		}
		ApplyTerrainScreenShake(step);
		UpdateProjectileWaitWatchdog(step);
		ProcessScatterSplitInput();
		CheckScatterGreaseCollisions();
		ProcessGhostSpearToggleInput();
		ProcessMayaChakramInput();

		if (!_freeCamera && !_waitingForProjectile && !_matchOver)
		{
			if (IsLocalTurn)
				ProcessPlayerTurn(step);
			else if (ShouldDriveNpcTurn())
				ProcessNpcTurn(step);
		}

		UpdateMageTerrainSupport(step);
		CheckPitFalls();
		UpdateKaoriBindVisuals();
		UpdateUi();
		UpdateAimIndicator();
		UpdateMageSpriteViews();
		UpdateEnemySilhouettes();
		_mouseDelta = Vector2.Zero;
	}

	private void ProcessPlayerTurn(float delta)
	{
		if (_teleportTargeting)
		{
			ProcessTeleportTargeting(delta);
			return;
		}

		if (Input.IsActionJustPressed("weapon_1"))
			SelectWeapon(WeaponType.Spark);
		if (Input.IsActionJustPressed("weapon_2"))
			SelectWeapon(WeaponType.Meteor);
		if (Input.IsActionJustPressed("weapon_3"))
			SelectWeapon(WeaponType.Inferno);
		if (Input.IsActionJustPressed("weapon_4"))
		{
			if (!MageDefinitions.Get(LocalMage.Class).TryGetSkill(WeaponType.Utility, out _))
				return;

			if (LocalMage.Class == MageClass.Kaori)
			{
				TryUseKaoriBindPulse(LocalMage);
				return;
			}

			if (LocalMage.Class == MageClass.Yamari)
			{
				TryUseYamariRecall(LocalMage);
				return;
			}

			SelectWeapon(WeaponType.Utility);
			if (CanFireSelectedWeapon())
				FireSelectedWeapon(1.0f);
			return;
		}
		if (Input.IsActionJustPressed("skill_teleport"))
		{
			BeginTeleportTargeting();
			return;
		}

		if (Input.IsActionJustPressed("enter_aim") || PadButtonJustPressed(2, ref _lastPadX))
		{
			SetAimMode(!_aimMode);
			_charging = false;
			_power01 = 0.0f;
			if (_aimMode)
				AimAtTargetFromPlayer();
		}

		if (_aimMode)
			ProcessAimMode(delta);
		else
			ProcessMovement(delta);
	}

	private void ProcessSpectatorCameraLook(float delta)
	{
		var look = RightStick();
		_cameraYaw -= _mouseDelta.X * MouseLookSensitivity;
		_cameraPitch = Mathf.Clamp(_cameraPitch - _mouseDelta.Y * MouseLookSensitivity, -55.0f, 10.0f);
		_cameraYaw -= look.X * StickLookSpeed * delta;
		_cameraPitch = Mathf.Clamp(_cameraPitch - look.Y * StickLookSpeed * delta, -55.0f, 10.0f);
	}

	private void ProcessFreeCamera(float delta)
	{
		if (_camera == null)
			return;

		_freeCameraYaw -= _mouseDelta.X * MouseLookSensitivity;
		_freeCameraPitch = Mathf.Clamp(_freeCameraPitch - _mouseDelta.Y * MouseLookSensitivity, -89.0f, 89.0f);
		var yaw = Mathf.DegToRad(_freeCameraYaw);
		var pitch = Mathf.DegToRad(_freeCameraPitch);
		var forward = new Vector3(
			-Mathf.Sin(yaw) * Mathf.Cos(pitch),
			Mathf.Sin(pitch),
			-Mathf.Cos(yaw) * Mathf.Cos(pitch)).Normalized();
		var right = forward.Cross(Vector3.Up).Normalized();
		var moveInput = InputVector("move_left", "move_right", "move_forward", "move_back");
		var movement = right * moveInput.X + forward * -moveInput.Y;
		if (Input.IsKeyPressed(Key.E) || Input.IsKeyPressed(Key.Space))
			movement += Vector3.Up;
		if (Input.IsKeyPressed(Key.Q) || Input.IsKeyPressed(Key.Ctrl))
			movement += Vector3.Down;
		if (movement.LengthSquared() > 1.0f)
			movement = movement.Normalized();

		var speed = FreeCameraSpeed * (Input.IsKeyPressed(Key.Shift) ? FreeCameraBoostMultiplier : 1.0f);
		_camera.GlobalPosition += movement * speed * delta;
		_camera.LookAt(_camera.GlobalPosition + forward, Vector3.Up);
	}

	private void SetFreeCameraEnabled(bool enabled)
	{
		if (_freeCamera == enabled)
			return;
		_freeCamera = enabled;
		if (enabled && _camera != null)
		{
			var direction = -_camera.GlobalBasis.Z.Normalized();
			_freeCameraYaw = Mathf.RadToDeg(Mathf.Atan2(-direction.X, -direction.Z));
			_freeCameraPitch = Mathf.RadToDeg(Mathf.Asin(Mathf.Clamp(direction.Y, -1.0f, 1.0f)));
		}
		if (_developerConsole?.Visible != true)
			Input.MouseMode = Input.MouseModeEnum.Captured;
	}

	private void ProcessMovement(float delta)
	{
		var localMage = LocalMage;
		var previousPosition = localMage.GlobalPosition;
		var previousFacingYaw = localMage.FacingYaw;
		var move = InputVector("move_left", "move_right", "move_forward", "move_back");
		move += LeftStick();
		move = move.Length() > 1.0f ? move.Normalized() : move;
		_currentMoveSpeed = move != Vector2.Zero
			? Mathf.MoveToward(_currentMoveSpeed, MoveSpeed, MoveAcceleration * delta)
			: 0.0f;

		_localViewOverride = ViewOverrideFromMovement(move);

		var look = RightStick();
		_cameraYaw -= _mouseDelta.X * MouseLookSensitivity;
		_cameraPitch = Mathf.Clamp(_cameraPitch - _mouseDelta.Y * MouseLookSensitivity, -55.0f, 10.0f);
		_cameraYaw -= look.X * StickLookSpeed * delta;
		_cameraPitch = Mathf.Clamp(_cameraPitch - look.Y * StickLookSpeed * delta, -55.0f, 10.0f);

		if ((Input.IsActionJustPressed("jump") || PadButtonJustPressed((int)JoyButton.A, ref _lastPadA)) && _localGrounded)
		{
			_localGrounded = false;
			_localVerticalVelocity = JumpVelocity;
		}

		if (move != Vector2.Zero)
		{
			var yaw = Mathf.DegToRad(_cameraYaw);
			var forward = new Vector3(-Mathf.Sin(yaw), 0.0f, -Mathf.Cos(yaw)).Normalized();
			var right = new Vector3(Mathf.Cos(yaw), 0.0f, -Mathf.Sin(yaw)).Normalized();
			var direction = (right * move.X + forward * -move.Y).Normalized();
			localMage.SetFacingFromWorldDirection(direction);

			var movementBudget = MovementBudgetForMage(localMage);
			var movementRemaining = _freeWalk
				? float.PositiveInfinity
				: Mathf.Max(0.0f, movementBudget - _movementSpentThisTurn);
			if (movementRemaining > 0.0f)
			{
				var requestedDistance = _currentMoveSpeed * ChillMovementModifier(localMage) * GreaseMovementModifier(localMage) * delta;
				var distance = _freeWalk ? requestedDistance : Mathf.Min(requestedDistance, movementRemaining);
				var desiredPosition = ClampToFallSafetyBounds(localMage.GlobalPosition + direction * distance);
				var desiredGround = SampleTerrainHeight(desiredPosition);

				if (desiredGround <= localMage.GlobalPosition.Y + MaxStepUp)
				{
					desiredPosition.Y = localMage.GlobalPosition.Y;
					desiredPosition = ApplyChainRootMovement(localMage, desiredPosition);
					if (CanMageOccupyHorizontalPosition(localMage, desiredPosition))
					{
						localMage.GlobalPosition = desiredPosition;
						if (!_freeWalk)
							_movementSpentThisTurn += previousPosition.DistanceTo(new Vector3(localMage.GlobalPosition.X, previousPosition.Y, localMage.GlobalPosition.Z));
					}
				}
			}
		}

		ApplyLocalVerticalMotion(localMage, delta);
		ResolveMageTerrainPenetration(localMage);
		_localMageMovedThisFrame = previousPosition.DistanceSquaredTo(localMage.GlobalPosition) > 0.0001f;
		var facingChanged = !Mathf.IsEqualApprox(previousFacingYaw, localMage.FacingYaw);

		if (!_localGrounded)
			_localViewOverride = MageController.ViewOverride.Auto;

		if ((_localMageMovedThisFrame || facingChanged) && _networkEnabled)
		{
			if (_isHost)
				BroadcastNetworkState();
			else
				RpcId(1, nameof(ServerRequestMove), _localMageIndex, localMage.GlobalPosition.X, localMage.GlobalPosition.Y, localMage.GlobalPosition.Z, _movementSpentThisTurn, localMage.FacingYaw);
		}
	}

	private void ApplyLocalVerticalMotion(MageController mage, float delta)
	{
		var position = mage.GlobalPosition;
		var ground = SampleTerrainHeight(position);

		if (_localGrounded)
		{
			position.Y = ground < position.Y
				? Mathf.MoveToward(position.Y, ground, GroundFollowDownSpeed * delta)
				: ground;
			mage.GlobalPosition = position;
			_localVerticalVelocity = 0.0f;
			return;
		}

		_localVerticalVelocity -= PlayerGravity * delta;
		position.Y += _localVerticalVelocity * delta;
		ground = SampleTerrainHeight(position);

		if (position.Y <= ground)
		{
			position.Y = ground;
			_localVerticalVelocity = 0.0f;
			_localGrounded = true;
		}

		mage.GlobalPosition = position;
	}

	private void UpdateMageTerrainSupport(float delta)
	{
		var localMovementHandledThisFrame =
			!_waitingForProjectile &&
			!_matchOver &&
			IsLocalTurn &&
			!_aimMode &&
			!_teleportTargeting;

		if (!localMovementHandledThisFrame && LocalMage.IsAlive && !_fallingMages.Contains(LocalMage))
		{
			var before = LocalMage.GlobalPosition;
			ApplyLocalVerticalMotion(LocalMage, delta);
			ResolveMageTerrainPenetration(LocalMage);
			if (before.DistanceSquaredTo(LocalMage.GlobalPosition) > 0.000001f && _networkEnabled)
			{
				if (_isHost)
					BroadcastNetworkState();
				else
					RpcId(1, nameof(ServerRequestMove), _localMageIndex, LocalMage.GlobalPosition.X, LocalMage.GlobalPosition.Y, LocalMage.GlobalPosition.Z, _movementSpentThisTurn, LocalMage.FacingYaw);
			}
		}

		if (_waitingForProjectile || (_networkEnabled && !_isHost))
			return;

		var movedRemoteMage = false;
		foreach (var mage in _mages)
		{
			if (mage == LocalMage || !mage.IsAlive || _fallingMages.Contains(mage))
				continue;

			var position = mage.GlobalPosition;
			var ground = SampleTerrainHeight(position);
			var newY = ground < position.Y
				? Mathf.MoveToward(position.Y, ground, GroundFollowDownSpeed * delta)
				: ground;
			var verticalPositionChanged = !Mathf.IsEqualApprox(newY, position.Y);
			if (verticalPositionChanged)
			{
				position.Y = newY;
				mage.GlobalPosition = position;
			}
			var penetrationResolved = ResolveMageTerrainPenetration(mage);
			movedRemoteMage |= verticalPositionChanged || penetrationResolved;
		}

		if (movedRemoteMage && _networkEnabled && _isHost)
			BroadcastNetworkState();
	}

	private bool CanMageOccupyHorizontalPosition(MageController mage, Vector3 requestedPosition)
	{
		var currentBlocking = CountMageBlockingOverlaps(mage, mage.GlobalPosition);
		var requestedBlocking = CountMageBlockingOverlaps(mage, requestedPosition);
		if (requestedBlocking != 0 && requestedBlocking >= currentBlocking)
			return false;

		var currentWalkable = SampleHighestWalkableFootprint(mage.GlobalPosition, MageCollisionRadius * 0.9f);
		var requestedWalkable = SampleHighestWalkableFootprint(requestedPosition, MageCollisionRadius * 0.9f);
		var currentSupport = currentWalkable.HasValue
			? Mathf.Max(mage.GlobalPosition.Y, currentWalkable.Value)
			: mage.GlobalPosition.Y;
		return !requestedWalkable.HasValue || requestedWalkable.Value <= currentSupport + MaxStepUp;
	}

	private float? SampleHighestWalkableFootprint(Vector3 position, float radius)
	{
		float? highest = null;
		var offsets = new[]
		{
			Vector2.Zero,
			new Vector2(radius, 0.0f),
			new Vector2(-radius, 0.0f),
			new Vector2(0.0f, radius),
			new Vector2(0.0f, -radius)
		};
		foreach (var offset in offsets)
		{
			var probe = new Vector3(position.X + offset.X, position.Y, position.Z + offset.Y);
			if (TrySampleDestructibleGroundHeight(probe, out var groundHeight))
				highest = highest.HasValue ? Mathf.Max(highest.Value, groundHeight) : groundHeight;
			if (TrySampleImportedArenaHeight(probe, out var sampledHeight, true, true))
				highest = highest.HasValue ? Mathf.Max(highest.Value, sampledHeight) : sampledHeight;
		}
		return highest;
	}

	private int CountMageBlockingOverlaps(MageController mage, Vector3 feetPosition)
	{
		var query = new PhysicsShapeQueryParameters3D
		{
			Shape = new CapsuleShape3D { Radius = MageCollisionRadius, Height = 2.08f },
			Transform = new Transform3D(Basis.Identity, feetPosition + Vector3.Up * 1.04f),
			CollisionMask = 1,
			CollideWithAreas = false,
			CollideWithBodies = true,
			Exclude = new Godot.Collections.Array<Rid> { mage.GetRid() }
		};
		var overlaps = GetWorld3D().DirectSpaceState.IntersectShape(query, 24);
		var blocking = 0;
		foreach (var overlap in overlaps)
		{
			var collider = overlap.TryGetValue("collider", out var colliderVariant)
				? colliderVariant.AsGodotObject() as Node
				: null;
			if (!IsWalkableHeightCollider(collider))
				blocking++;
		}
		return blocking;
	}

	private bool ResolveMageTerrainPenetration(MageController mage)
	{
		if (CountMageBlockingOverlaps(mage, mage.GlobalPosition) == 0)
			return false;

		var origin = mage.GlobalPosition;
		for (var radius = 0.45f; radius <= 4.0f; radius += 0.35f)
		{
			for (var directionIndex = 0; directionIndex < 16; directionIndex++)
			{
				var angle = Mathf.Tau * directionIndex / 16.0f;
				var candidate = ClampToFallSafetyBounds(origin + new Vector3(Mathf.Cos(angle), 0.0f, Mathf.Sin(angle)) * radius);
				candidate.Y = SampleTerrainHeight(candidate);
				if (CountMageBlockingOverlaps(mage, candidate) != 0)
					continue;

				mage.GlobalPosition = candidate;
				GameDebugLog.Info("COLLISION", $"Resolved mage terrain penetration mage={mage.DisplayName} from={GameDebugLog.V(origin)} to={GameDebugLog.V(candidate)}");
				return true;
			}
		}

		return false;
	}

	private Vector3 ApplyChainRootMovement(MageController mage, Vector3 requestedPosition)
	{
		if (!_chainRoots.TryGetValue(mage, out var root))
			return requestedPosition;

		var offset = requestedPosition - root.Anchor;
		offset.Y = 0.0f;
		var distance = offset.Length();
		if (distance <= 0.95f)
			return requestedPosition;

		var pulled = root.Anchor + offset.Normalized() * 0.38f;
		pulled.Y = requestedPosition.Y;
		GameDebugLog.Info("CHAIN", $"Pullback mage={mage.DisplayName}/{mage.Class} requested={GameDebugLog.V(requestedPosition)} anchor={GameDebugLog.V(root.Anchor)}");
		return pulled;
	}

	private void ClearChainRoot(MageController mage, bool broadcast = true)
	{
		if (!_chainRoots.TryGetValue(mage, out var root))
			return;

		if (GodotObject.IsInstanceValid(root.Visual))
			root.Visual.QueueFree();
		_chainRoots.Remove(mage);
		GameDebugLog.Info("CHAIN", $"Root cleared mage={mage.DisplayName}/{mage.Class}");
		if (broadcast && _networkEnabled && _isHost)
			Rpc(nameof(ClientClearChainRoot), _mages.IndexOf(mage));
	}

	private void ClearAllChainRoots()
	{
		foreach (var root in _chainRoots.Values)
		{
			if (GodotObject.IsInstanceValid(root.Visual))
				root.Visual.QueueFree();
		}
		_chainRoots.Clear();
	}

	private void ProcessAimMode(float delta)
	{
		var aim = InputVector("aim_left", "aim_right", "aim_up", "aim_down");
		aim += InputVector("move_left", "move_right", "move_forward", "move_back") * 0.35f;
		aim += LeftStick() * 0.6f + RightStick();
		aim = aim.Length() > 1.0f ? aim.Normalized() : aim;

		if (_middleMouseHeld)
		{
			_cameraYaw -= _mouseDelta.X * MouseLookSensitivity;
			_cameraPitch = Mathf.Clamp(_cameraPitch - _mouseDelta.Y * MouseLookSensitivity, -55.0f, 10.0f);
		}
		else
		{
			_yaw = WrapDegrees(_yaw - _mouseDelta.X * MouseAimSensitivity + aim.X * StickAimSpeed * delta);
			_pitch = Mathf.Clamp(_pitch - _mouseDelta.Y * MouseAimSensitivity + aim.Y * StickAimSpeed * delta, -35.0f, 82.0f);
		}

		var r2Pressed = RightTriggerPressed();
		var r2JustPressed = r2Pressed && !_lastPadR2;
		var r2JustReleased = !r2Pressed && _lastPadR2;
		_lastPadR2 = r2Pressed;

		if ((Input.IsActionJustPressed("charge_fire") || r2JustPressed) && CanFireSelectedWeapon())
		{
			_charging = true;
			_power01 = 0.0f;
		}

		if (_charging && (Input.IsActionPressed("charge_fire") || r2Pressed))
			_power01 = Mathf.PingPong(_power01 + delta / ChargeSeconds, 1.0f);

		if (_charging && Input.IsActionJustReleased("charge_fire") && !r2Pressed)
		{
			_charging = false;
			FireSelectedWeapon(_power01);
		}

		if (_charging && !Input.IsActionPressed("charge_fire") && r2JustReleased)
		{
			_charging = false;
			FireSelectedWeapon(_power01);
		}
	}

	private void ProcessNpcTurn(float delta)
	{
		_power01 += delta;
		if (_power01 < 0.75f)
			return;

		_targetMage = FindNpcTargetFor(_activeMage);
		if (_targetMage == _activeMage)
		{
			EndTurn();
			return;
		}

		if (_activeMage.Class == MageClass.Dalia && HasDaliaSword(_activeMage))
		{
			_selectedWeapon = _rng.Randf() < 0.55f ? WeaponType.Meteor : WeaponType.Inferno;
			FireSelectedWeapon(1.0f);
			return;
		}

		_selectedWeapon = WeaponType.Spark;
		if (!TryCalculateNpcShot(_activeMage, _targetMage, out var shotYaw, out var shotPitch, out var shotPower))
		{
			var directionToTarget = _targetMage.GlobalPosition - _activeMage.GlobalPosition;
			shotYaw = Mathf.RadToDeg(Mathf.Atan2(directionToTarget.X, directionToTarget.Z));
			shotPitch = 35.0f;
			shotPower = 0.65f;
		}

		_yaw = WrapDegrees(shotYaw + _rng.RandfRange(-0.45f, 0.45f));
		_pitch = Mathf.Clamp(shotPitch + _rng.RandfRange(-0.35f, 0.35f), -35.0f, 82.0f);
		shotPower = Mathf.Clamp(shotPower + _rng.RandfRange(-0.006f, 0.006f), 0.0f, 1.0f);
		GameDebugLog.Info("NPC", $"Calculated shot owner={_activeMage.DisplayName} target={_targetMage.DisplayName} yaw={_yaw:0.00} pitch={_pitch:0.00} power={shotPower:0.000}");
		FireSelectedWeapon(shotPower);
	}

	private bool TryCalculateNpcShot(MageController shooter, MageController target, out float bestYaw, out float bestPitch, out float bestPower)
	{
		var targetPoint = target.GlobalPosition + Vector3.Up * 1.0f;
		var toTarget = targetPoint - shooter.GlobalPosition;
		var baseYaw = Mathf.RadToDeg(Mathf.Atan2(toTarget.X, toTarget.Z));
		bestYaw = baseYaw;
		bestPitch = 35.0f;
		bestPower = 0.65f;
		var bestScore = float.MaxValue;
		var horizontalDistance = new Vector2(toTarget.X, toTarget.Z).Length();
		var spawnHeight = shooter.Muzzle.GlobalPosition.Y + 0.28f;
		var heightDelta = targetPoint.Y - spawnHeight;

		for (var pitch = 20.0f; pitch <= 64.01f; pitch += 4.0f)
		{
			if (!TryEstimateNpcPower(horizontalDistance, heightDelta, pitch, out var power))
				continue;

			for (var yawOffset = -7.0f; yawOffset <= 7.01f; yawOffset += 2.0f)
			{
				var score = ScoreNpcTrajectory(shooter, targetPoint, baseYaw + yawOffset, pitch, power);
				if (score >= bestScore)
					continue;

				bestScore = score;
				bestYaw = baseYaw + yawOffset;
				bestPitch = pitch;
				bestPower = power;
			}
		}

		if (bestScore == float.MaxValue)
			return false;

		var coarseYaw = bestYaw;
		var coarsePitch = bestPitch;
		var coarsePower = bestPower;
		for (var yawOffset = -1.5f; yawOffset <= 1.501f; yawOffset += 0.5f)
		{
			for (var pitchOffset = -2.0f; pitchOffset <= 2.001f; pitchOffset += 1.0f)
			{
				for (var powerOffset = -0.025f; powerOffset <= 0.0251f; powerOffset += 0.0125f)
				{
					var yaw = coarseYaw + yawOffset;
					var pitch = Mathf.Clamp(coarsePitch + pitchOffset, 8.0f, 75.0f);
					var power = Mathf.Clamp(coarsePower + powerOffset, 0.05f, 1.0f);
					var score = ScoreNpcTrajectory(shooter, targetPoint, yaw, pitch, power);
					if (score >= bestScore)
						continue;

					bestScore = score;
					bestYaw = yaw;
					bestPitch = pitch;
					bestPower = power;
				}
			}
		}

		GameDebugLog.Info("NPC", $"Trajectory solution distance={Mathf.Sqrt(bestScore):0.00} yaw={bestYaw:0.00} pitch={bestPitch:0.00} power={bestPower:0.000}");
		return bestScore < 16.0f;
	}

	private static bool TryEstimateNpcPower(float horizontalDistance, float heightDelta, float pitchDegrees, out float power01)
	{
		power01 = 0.0f;
		if (horizontalDistance < 0.25f)
			return false;

		var pitch = Mathf.DegToRad(pitchDegrees);
		var cosine = Mathf.Cos(pitch);
		var verticalRoom = horizontalDistance * Mathf.Tan(pitch) - heightDelta;
		var denominator = 2.0f * cosine * cosine * verticalRoom;
		if (denominator <= 0.001f)
			return false;

		var speedSquared = ProjectileGravity * horizontalDistance * horizontalDistance / denominator;
		if (speedSquared <= 0.0f)
			return false;

		var speed = Mathf.Sqrt(speedSquared);
		if (speed < MinPower || speed > MaxPower)
			return false;

		var curvedPower = Mathf.Clamp((speed - MinPower) / (MaxPower - MinPower), 0.0f, 1.0f);
		power01 = Mathf.Pow(curvedPower, 1.0f / PowerCurveExponent);
		return true;
	}

	private float ScoreNpcTrajectory(MageController shooter, Vector3 targetPoint, float yawDegrees, float pitchDegrees, float power01)
	{
		var yaw = Mathf.DegToRad(yawDegrees);
		var pitch = Mathf.DegToRad(pitchDegrees);
		var flat = new Vector3(Mathf.Sin(yaw), 0.0f, Mathf.Cos(yaw));
		var direction = (flat * Mathf.Cos(pitch) + Vector3.Up * Mathf.Sin(pitch)).Normalized();
		var position = shooter.Muzzle.GlobalPosition + Vector3.Up * 0.28f + direction * 0.9f;
		var velocity = direction * CalculateShotPower(power01);
		var bestDistanceSquared = position.DistanceSquaredTo(targetPoint);
		const float step = 0.045f;

		for (var i = 0; i < 145; i++)
		{
			var previous = position;
			ApplyPredictedWind(ref velocity, step);
			position += velocity * step + Vector3.Down * (0.5f * ProjectileGravity * step * step);
			velocity += Vector3.Down * (ProjectileGravity * step);
			var distance = DistancePointToSegment(targetPoint, previous, position);
			bestDistanceSquared = Mathf.Min(bestDistanceSquared, distance * distance);

			if (bestDistanceSquared < 0.01f || position.Y < -2.0f || position.Y <= SampleTerrainHeight(position) + 0.05f)
				break;
		}

		return bestDistanceSquared;
	}

	private void ApplyPredictedWind(ref Vector3 velocity, float delta)
	{
		var horizontalWind = new Vector3(_windAcceleration.X, 0.0f, _windAcceleration.Z);
		var horizontalVelocity = new Vector3(velocity.X, 0.0f, velocity.Z);
		if (horizontalWind.LengthSquared() < 0.001f || horizontalVelocity.LengthSquared() < 0.001f)
			return;

		var influence01 = Mathf.Clamp(horizontalWind.Length() / 5.8f, 0.0f, 1.0f);
		var maxTurn = Mathf.DegToRad(36.0f) * influence01 * delta;
		var speed = horizontalVelocity.Length();
		var currentDirection = horizontalVelocity.Normalized();
		var targetDirection = horizontalWind.Normalized();
		var angle = Mathf.Acos(Mathf.Clamp(currentDirection.Dot(targetDirection), -1.0f, 1.0f));
		if (angle <= 0.0001f)
			return;

		var newDirection = currentDirection.Slerp(targetDirection, Mathf.Min(1.0f, maxTurn / angle)).Normalized();
		velocity = new Vector3(newDirection.X * speed, velocity.Y, newDirection.Z * speed);
	}

	private bool ShouldDriveNpcTurn()
	{
		if (!_networkEnabled)
			return true;

		if (!_isHost)
			return false;

		var activeIndex = _mages.IndexOf(_activeMage);
		return activeIndex >= 0 && !IsMageClaimed(activeIndex);
	}

	private bool IsMageClaimed(int mageIndex)
	{
		foreach (var claimedIndex in _peerToMageIndex.Values)
		{
			if (claimedIndex == mageIndex)
				return true;
		}

		return false;
	}

	private void SelectWeapon(WeaponType weapon)
	{
		var mageForSkill = _gameStarted && _activeMage != null ? _activeMage : LocalMage;
		if (!MageDefinitions.Get(mageForSkill.Class).TryGetSkill(weapon, out _))
			return;

		_selectedWeapon = weapon;

		if (_networkEnabled && !_isHost && IsLocalTurn)
			RpcId(1, nameof(ServerRequestSelectWeapon), _localMageIndex, (int)weapon);
	}

	private void SetAimMode(bool aimMode)
	{
		_aimMode = aimMode;
		if (LocalMage != null)
			LocalMage.SetBowAiming(aimMode && IsLocalTurn && !_waitingForProjectile);
	}

	private void BeginTeleportTargeting()
	{
		if (!IsLocalTurn || _waitingForProjectile || _teleportUsedThisTurn)
			return;

		SetAimMode(false);
		_charging = false;
		_teleportTargeting = true;
		_teleportConfirmRequested = false;
		_teleportTargetPosition = ClampTeleportTargetForMage(LocalMage, LocalMage.GlobalPosition);
		UpdateTeleportTargetFromCursor(0.0f);
		_teleportTargetMarker.Visible = true;
		Input.MouseMode = Input.MouseModeEnum.Visible;
	}

	private void ProcessTeleportTargeting(float delta)
	{
		UpdateTeleportTargetFromCursor(delta);

		if (Input.IsActionJustPressed("enter_aim"))
		{
			CancelTeleportTargeting();
			return;
		}

		var confirmWithPad = PadButtonJustPressed((int)JoyButton.A, ref _lastPadA);
		if (_teleportConfirmRequested || Input.IsActionJustPressed("charge_fire") || Input.IsActionJustPressed("skill_teleport") || confirmWithPad)
			ConfirmTeleportTarget();
	}

	private void UpdateTeleportTargetFromCursor(float delta)
	{
		var target = TryGetTeleportTargetFromMouse(out var rayTarget)
			? rayTarget
			: _teleportTargetPosition;

		var nudge = InputVector("move_left", "move_right", "move_forward", "move_back") + LeftStick();
		if (nudge.Length() > 1.0f)
			nudge = nudge.Normalized();

		if (nudge != Vector2.Zero && delta > 0.0f)
		{
			var yaw = Mathf.DegToRad(_cameraYaw);
			var forward = new Vector3(-Mathf.Sin(yaw), 0.0f, -Mathf.Cos(yaw)).Normalized();
			var right = new Vector3(Mathf.Cos(yaw), 0.0f, -Mathf.Sin(yaw)).Normalized();
			target += (right * nudge.X + forward * -nudge.Y) * TeleportMarkerNudgeSpeed * delta;
		}

		_teleportTargetPosition = ClampTeleportTargetForMage(LocalMage, target);
		_teleportTargetMarker.GlobalPosition = _teleportTargetPosition + Vector3.Up * 0.035f;
	}

	private bool TryGetTeleportTargetFromMouse(out Vector3 target)
	{
		target = _teleportTargetPosition;
		var viewport = GetViewport();
		if (viewport == null || _camera == null)
			return false;

		var mouse = viewport.GetMousePosition();
		var from = _camera.ProjectRayOrigin(mouse);
		var to = from + _camera.ProjectRayNormal(mouse) * 240.0f;
		var query = PhysicsRayQueryParameters3D.Create(from, to, 1);
		var hit = GetWorld3D().DirectSpaceState.IntersectRay(query);
		if (hit.Count == 0 || !hit.TryGetValue("position", out var value))
			return false;

		target = value.AsVector3();
		return true;
	}

	private void ConfirmTeleportTarget()
	{
		if (!_teleportTargeting)
			return;

		var target = ClampTeleportTargetForMage(LocalMage, _teleportTargetPosition);
		CancelTeleportTargeting();

		if (_networkEnabled && !_isHost)
		{
			_teleportUsedThisTurn = true;
			RpcId(1, nameof(ServerRequestTeleport), _localMageIndex, target.X, target.Y, target.Z);
			return;
		}

		PerformTeleport(LocalMage, target);
		if (_networkEnabled && _isHost)
			BroadcastNetworkState();
	}

	private void CancelTeleportTargeting()
	{
		_teleportTargeting = false;
		_teleportConfirmRequested = false;
		if (_teleportTargetMarker != null)
			_teleportTargetMarker.Visible = false;
		if (_gameStarted && !_settingsMenu.Visible)
			Input.MouseMode = Input.MouseModeEnum.Captured;
	}

	private void PerformTeleport(MageController mage, Vector3 requestedTarget)
	{
		if (_teleportUsedThisTurn)
			return;

		SetAimMode(false);
		_charging = false;
		_teleportUsedThisTurn = true;

		var targetPosition = ClampTeleportTargetForMage(mage, requestedTarget);
		SpawnTeleportFlash(mage.GlobalPosition);
		mage.GlobalPosition = targetPosition;
		if (mage == LocalMage)
		{
			_localGrounded = true;
			_localVerticalVelocity = 0.0f;
		}
		SpawnTeleportFlash(mage.GlobalPosition);
	}

	private bool CanFireSelectedWeapon()
	{
		if (_waitingForProjectile || _matchOver)
			return false;

		if (!TryGetActiveSkillDefinition(out var skill))
			return false;

		if (skill.Pattern == SkillPattern.BindPulse)
		{
			if (_networkEnabled && !_isHost)
				return _activeMage.Class == MageClass.Kaori;

			return FindUsableKaoriBind(_activeMage) != null;
		}
		if (skill.Pattern is SkillPattern.DaliaDash or SkillPattern.DaliaRecall)
			return HasDaliaSword(_activeMage);
		if (skill.Pattern == SkillPattern.DaliaMelee)
			return _activeMage.Class == MageClass.Dalia && _daliaMeleeUsesThisTurn < DaliaMeleeChargesPerTurn;

		return true;
	}

	private void FireSelectedWeapon(float power01)
	{
		GameDebugLog.Info("FIRE", $"FireSelectedWeapon requested localTurn={IsLocalTurn} network={_networkEnabled} host={_isHost} weapon={_selectedWeapon} class={_activeMage.Class} waiting={_waitingForProjectile} pending={_pendingProjectilesInShot} shots={_shotsRemainingInTurn} power={power01:0.000} yaw={_yaw:0.0} pitch={_pitch:0.0}");
		GameDebugLog.Checkpoint("FIRE_ENTER", $"mage={_activeMage.DisplayName}/{_activeMage.Class} weapon={_selectedWeapon} waiting={_waitingForProjectile}");
		if (!CanFireSelectedWeapon())
		{
			GameDebugLog.Warn("FIRE", $"Blocked by CanFireSelectedWeapon waiting={_waitingForProjectile} matchOver={_matchOver}");
			return;
		}

		if (IsLocalTurn)
		{
			_lastLocalPower01 = Mathf.Clamp(power01, 0.0f, 1.0f);
			CaptureLastLocalAimGhost();
		}

		if (_networkEnabled && !_isHost)
		{
			_charging = false;
			SetAimMode(false);
			_waitingForProjectile = true;
			GameDebugLog.Info("FIRE", $"Client RPC ServerRequestFire mage={_localMageIndex} weapon={_selectedWeapon}");
			RpcId(1, nameof(ServerRequestFire), _localMageIndex, (int)_selectedWeapon, _yaw, _pitch, power01);
			return;
		}

		_shotSequenceId++;
		_waitingForProjectile = true;
		_projectileWaitSeconds = 0.0f;
		SetAimMode(false);
		_pendingProjectilesInShot = 0;
		if (!TryGetActiveSkillDefinition(out var skill))
		{
			_waitingForProjectile = false;
			return;
		}
		GameDebugLog.Info("FIRE", $"Host/local firing pattern={skill.Pattern} projectileKind={skill.ProjectileKind} damage={skill.Damage} shotsPerTurn={skill.ShotsPerTurn}");
		if (_shotsRemainingInTurn <= 0 && skill.Pattern != SkillPattern.DaliaMelee)
			_shotsRemainingInTurn = skill.ShotsPerTurn;

		FireSkillByPattern(skill, power01);
	}

	private void FireSkillByPattern(SkillDefinition skill, float power01)
	{
		var forward = LaunchDirection(_activeMage);
		var power = CalculateShotPower(power01);
		GameDebugLog.Info("SKILL", $"FireSkillByPattern slot={_selectedWeapon} pattern={skill.Pattern} forward={GameDebugLog.V(forward)} power={power:0.00}");

		switch (skill.Pattern)
		{
			case SkillPattern.BindPulse:
				_waitingForProjectile = false;
				UseKaoriBindPulse(_activeMage);
				break;
			case SkillPattern.IceTorrent:
				SpawnIceTorrent(forward, power, skill);
				break;
			case SkillPattern.IceMarker:
				SpawnIceMarkerProjectile(forward, power, skill);
				break;
			case SkillPattern.PoisonPool:
				SpawnTrackedProjectile(_activeMage, _selectedWeapon, skill.ProjectileKind, skill.Damage, ProjectileSpawnPosition(_activeMage, forward), forward * power, false);
				break;
			case SkillPattern.DaliaDash:
				UseDaliaDash(_activeMage, skill.Damage);
				break;
			case SkillPattern.DaliaRecall:
				UseDaliaRecall(_activeMage, skill.Damage);
				break;
			case SkillPattern.DaliaMelee:
				UseDaliaMelee(_activeMage, skill.Damage);
				break;
			case SkillPattern.MayaTwinCurve:
				SpawnMayaTwinCurve(_activeMage, power01, skill.Damage);
				break;
			case SkillPattern.MayaGroundRoller:
				SpawnMayaGroundRoller(_activeMage, power01, skill.Damage);
				break;
			case SkillPattern.MayaOrbit:
				SpawnMayaOrbit(_activeMage, power01, skill.Damage);
				break;
			case SkillPattern.ScatterShot:
				SpawnTrackedProjectile(_activeMage, _selectedWeapon, skill.ProjectileKind, skill.Damage, ProjectileSpawnPosition(_activeMage, forward), forward * power, false);
				break;
			default:
				var velocity = forward * power;
				if (skill.ProjectileKind == ProjectileKind.GhostSpear)
					velocity *= 0.58f;
				SpawnTrackedProjectile(_activeMage, _selectedWeapon, skill.ProjectileKind, skill.Damage, ProjectileSpawnPosition(_activeMage, forward), velocity, skill.AllowsWallBounce);
				break;
		}
	}

	private void SpawnMayaTwinCurve(MageController owner, float power01, int damage)
	{
		_mayaConvergenceHits.Clear();
		var followedChakram = SpawnMayaChakram(owner, ChakramProjectile.TravelMode.TwinCurve, power01, -1.0f, damage);
		SpawnMayaChakram(owner, ChakramProjectile.TravelMode.TwinCurve, power01, 1.0f, damage);
		_cinematicCameraTarget = followedChakram;
		_cinematicCameraVelocity = followedChakram.Forward * CalculateShotPower(power01);
	}

	private void SpawnMayaGroundRoller(MageController owner, float power01, int damage)
	{
		var roller = SpawnMayaChakram(owner, ChakramProjectile.TravelMode.GroundRoller, power01, 1.0f, damage);
		_activeMayaRoller = roller;
		if (owner != LocalMage)
		{
			GetTree().CreateTimer(2.4).Timeout += () =>
			{
				if (GodotObject.IsInstanceValid(roller))
					roller.Reverse();
			};
		}
	}

	private void SpawnMayaOrbit(MageController owner, float power01, int damage)
	{
		SpawnMayaChakram(owner, ChakramProjectile.TravelMode.Orbit, power01, -1.0f, damage);
		SpawnMayaChakram(owner, ChakramProjectile.TravelMode.Orbit, power01, 1.0f, damage);
	}

	private ChakramProjectile SpawnMayaChakram(MageController owner, ChakramProjectile.TravelMode mode, float power01, float side, int damage)
	{
		var launch = LaunchDirection(owner);
		var forward = mode == ChakramProjectile.TravelMode.TwinCurve
			? launch.Normalized()
			: new Vector3(launch.X, 0.0f, launch.Z).Normalized();
		if (forward.LengthSquared() < 0.001f)
			forward = Vector3.Forward;

		var chakram = new ChakramProjectile
		{
			Name = $"MayaChakram{mode}",
			OwnerMage = owner,
			Targets = _mages,
			GroundHeightProvider = SampleTerrainHeight,
			Mode = mode,
			Forward = forward,
			Power01 = Mathf.Clamp(power01, 0.0f, 1.0f),
			Side = side,
			IgnoreOwnerTeam = _selectedMatchMode == MatchMode.Teams,
			GlobalPosition = owner.GlobalPosition + Vector3.Up * 1.05f + forward * 0.55f
		};
		chakram.HitMage += (source, target) => ResolveMayaChakramHit(source, owner, target, mode, damage);
		chakram.Completed += OnMayaChakramCompleted;
		AddChild(chakram);
		_pendingProjectilesInShot++;
		return chakram;
	}

	private void ResolveMayaChakramHit(ChakramProjectile source, MageController owner, MageController target, ChakramProjectile.TravelMode mode, int baseDamage)
	{
		var damage = baseDamage;
		if (mode == ChakramProjectile.TravelMode.TwinCurve && source.IsAtConvergence)
		{
			var hits = _mayaConvergenceHits.TryGetValue(target, out var current) ? current + 1 : 1;
			_mayaConvergenceHits[target] = hits;
			if (hits == 2)
				damage += 4;
		}

		target.TakeDamage(damage);
		owner.RegisterHit(_selectedWeapon);
		SpawnHitEffects(target.GlobalPosition + Vector3.Up, damage, ProjectileKind.MayaChakram);
		GameDebugLog.Info("MAYA", $"Chakram hit mode={mode} target={target.DisplayName} damage={damage}");
		TryFinishMatch();
		BroadcastNetworkState();
	}

	private void OnMayaChakramCompleted(ChakramProjectile chakram)
	{
		if (_activeMayaRoller == chakram)
			_activeMayaRoller = null;
		if (_cinematicCameraTarget == chakram)
			_cinematicCameraTarget = null;
		FinishResolvedProjectile();
	}

	private void ProcessMayaChakramInput()
	{
		if (_activeMayaRoller == null || !GodotObject.IsInstanceValid(_activeMayaRoller) || _activeMayaRoller.OwnerMage != LocalMage)
			return;

		if (Input.IsActionJustPressed("jump"))
			_activeMayaRoller.Jump();
		if (Input.IsActionJustPressed("enter_aim"))
			_activeMayaRoller.Reverse();
	}

	private void SpawnIceMarkerProjectile(Vector3 forward, float power, SkillDefinition skill)
	{
		SpawnMarkerProjectile(_activeMage, ProjectileSpawnPosition(_activeMage, forward), forward * power);
	}

	private void SpawnMarkerProjectile(MageController owner, Vector3 spawn, Vector3 velocity)
	{
		_pendingProjectilesInShot++;
		var predictedImpact = PredictProjectileImpact(spawn, velocity);
		GameDebugLog.Info("MARKER", $"SpawnMarkerProjectile owner={owner.DisplayName}/{owner.Class} spawn={GameDebugLog.V(spawn)} velocity={GameDebugLog.V(velocity)} predictedImpact={GameDebugLog.V(predictedImpact.Position)} predictedTime={predictedImpact.Time:0.00} pending={_pendingProjectilesInShot} waiting={_waitingForProjectile}");
		var marker = new ScriptedMarkerProjectile
		{
			Name = "IceMarkerProjectile",
			OwnerMage = owner,
			InitialVelocity = velocity,
			WindAcceleration = _windAcceleration,
			IgnoreOwnerTeam = _selectedMatchMode == MatchMode.Teams,
			GlobalPosition = spawn
		};
		AddChild(marker);
		_activeProjectile = null;
		_cinematicCameraTarget = marker;
		_cinematicCameraVelocity = velocity;
		GameDebugLog.Checkpoint("MARKER_SPAWNED", $"pos={GameDebugLog.V(spawn)} velocity={GameDebugLog.V(velocity)} pending={_pendingProjectilesInShot}");

		var markerResolved = false;
		void ResolveMarkerOnce(Vector3 impactPosition, MageController? stickyTarget, bool forceQueueFree)
		{
			if (markerResolved)
			{
				GameDebugLog.Warn("MARKER", $"ResolveMarkerOnce ignored duplicate impact={GameDebugLog.V(impactPosition)} forceQueueFree={forceQueueFree}");
				return;
			}

			markerResolved = true;
			if (_cinematicCameraTarget == marker)
				_cinematicCameraTarget = null;
			if (forceQueueFree && GodotObject.IsInstanceValid(marker))
				marker.QueueFree();

			if (stickyTarget != null && stickyTarget.IsAlive && !AreAllies(owner, stickyTarget))
			{
				impactPosition = stickyTarget.GlobalPosition;
				impactPosition.Y = SampleTeleportLandingHeight(impactPosition);
			}

			GameDebugLog.Info("MARKER", $"ResolveMarkerOnce impact={GameDebugLog.V(impactPosition)} stickyTarget={(stickyTarget?.DisplayName ?? "none")} forceQueueFree={forceQueueFree} pending={_pendingProjectilesInShot} waiting={_waitingForProjectile}");
			GameDebugLog.Checkpoint("MARKER_RESOLVED", $"impact={GameDebugLog.V(impactPosition)} stickyTarget={(stickyTarget?.DisplayName ?? "none")} source={(forceQueueFree ? "fallback" : "collision")}");
			GetTree().CreateTimer(0.01).Timeout += () => ResolveMarkerImpact(impactPosition, stickyTarget);
		}

		marker.Resolved += (resolvedMarker, hitMage) =>
		{
			GameDebugLog.Info("MARKER", $"Marker Resolved event position={GameDebugLog.V(resolvedMarker.GlobalPosition)} hitMage={(hitMage?.DisplayName ?? "none")}");
			_cinematicCameraVelocity = resolvedMarker.CurrentVelocity;
			ResolveMarkerOnce(resolvedMarker.GlobalPosition, hitMage, false);
		};
		var fallbackSeconds = Mathf.Clamp(predictedImpact.Time + 0.65f, 0.85f, 5.5f);
		GetTree().CreateTimer(fallbackSeconds).Timeout += () =>
		{
			if (markerResolved || !_waitingForProjectile || _matchOver)
			{
				GameDebugLog.Info("MARKER", $"Fallback skipped resolved={markerResolved} waiting={_waitingForProjectile} matchOver={_matchOver}");
				return;
			}

			var fallbackPosition = ClampToArena(predictedImpact.Position);
			fallbackPosition.Y = SampleTeleportLandingHeight(fallbackPosition);
			GameDebugLog.Warn("MARKER", $"Fallback firing fallbackSeconds={fallbackSeconds:0.00} fallbackPosition={GameDebugLog.V(fallbackPosition)} pending={_pendingProjectilesInShot}");
			ResolveMarkerOnce(fallbackPosition, null, true);
		};

		if (_networkEnabled && _isHost)
			Rpc(nameof(ClientSpawnMarkerProjectile), _mages.IndexOf(owner), spawn.X, spawn.Y, spawn.Z, velocity.X, velocity.Y, velocity.Z, _windAcceleration.X, _windAcceleration.Y, _windAcceleration.Z);
	}

	private void ResolveMarkerImpact(Vector3 markerPosition, MageController? stickyTarget)
	{
		GameDebugLog.Info("MARKER", $"ResolveMarkerImpact start markerPosition={GameDebugLog.V(markerPosition)} stickyTarget={(stickyTarget?.DisplayName ?? "none")} pending={_pendingProjectilesInShot} waiting={_waitingForProjectile}");
		GameDebugLog.Checkpoint("MARKER_IMPACT_HANDLER", $"markerPosition={GameDebugLog.V(markerPosition)} stickyTarget={(stickyTarget?.DisplayName ?? "none")}");
		StartImpactCameraHold(markerPosition);
		SpawnIceMarkerStorm(markerPosition, stickyTarget);

		if (_networkEnabled && _isHost)
			Rpc(nameof(ClientResolveProjectile), markerPosition.X, markerPosition.Y, markerPosition.Z, -1);

		CompletePendingProjectileWithoutImpact();
		GameDebugLog.Info("MARKER", $"ResolveMarkerImpact end pending={_pendingProjectilesInShot} waiting={_waitingForProjectile}");
	}

	private void SpawnIceTorrent(Vector3 forward, float power, SkillDefinition skill)
	{
		var baseSpawn = ProjectileSpawnPosition(_activeMage, forward);
		var predictedImpact = PredictProjectileImpact(baseSpawn, forward * power);
		var target = predictedImpact.Position + Vector3.Up * 0.35f;
		var flightSeconds = Mathf.Clamp(predictedImpact.Time * 0.92f, 0.85f, 1.85f);
		var right = Vector3.Up.Cross(forward);
		if (right.LengthSquared() < 0.001f)
			right = Vector3.Right;
		right = right.Normalized();
		var up = Vector3.Up;
		var spawnCenter = _activeMage.GlobalPosition + up * 1.35f + forward * 0.65f;

		for (var i = 0; i < 5; i++)
		{
			var index = i;
			var side = (index - 2) * 0.34f;
			var height = index switch
			{
				0 => 0.08f,
				1 => 0.48f,
				2 => 0.82f,
				3 => 0.46f,
				_ => 0.12f
			};
			var spawn = spawnCenter + right * side + up * height;
			var velocity = CalculateBallisticVelocity(spawn, target, flightSeconds);
			QueueDelayedProjectile(_activeMage, WeaponType.Meteor, skill.ProjectileKind, skill.Damage, spawn, velocity, index * 0.09f);
		}
	}

	private void SpawnIceMarkerStorm(Vector3 markerPosition, MageController? stickyTarget = null)
	{
		GameDebugLog.Info("MARKER_STORM", $"SpawnIceMarkerStorm rawPosition={GameDebugLog.V(markerPosition)} stickyTarget={(stickyTarget?.DisplayName ?? "none")} pendingBefore={_pendingProjectilesInShot} waiting={_waitingForProjectile}");
		markerPosition = ClampToArena(markerPosition);
		markerPosition.Y = SampleTeleportLandingHeight(markerPosition);
		GameDebugLog.Info("MARKER_STORM", $"Marker snapped to terrain markerPosition={GameDebugLog.V(markerPosition)} terrainY={markerPosition.Y:0.00}");
		try
		{
			SpawnIceMarker(markerPosition);
			GameDebugLog.Checkpoint("MARKER_VISUAL_OK", $"markerPosition={GameDebugLog.V(markerPosition)}");
		}
		catch (Exception ex)
		{
			GameDebugLog.Warn("MARKER_STORM", $"SpawnIceMarker failed but storm will continue: {ex.GetType().Name}: {ex.Message}");
			GameDebugLog.Checkpoint("MARKER_VISUAL_FAILED", $"markerPosition={GameDebugLog.V(markerPosition)} error={ex.GetType().Name}");
		}
		if (_networkEnabled && _isHost)
			Rpc(nameof(ClientSpawnIceMarkerStormVisuals), markerPosition.X, markerPosition.Y, markerPosition.Z);

		const double fallSeconds = 1.35;
		_pendingProjectilesInShot++;
		GameDebugLog.Info("MARKER_STORM", $"Batch pending added pending={_pendingProjectilesInShot} fallSeconds={fallSeconds:0.00}");
		GameDebugLog.Checkpoint("STORM_SCHEDULED", $"markerPosition={GameDebugLog.V(markerPosition)} fallSeconds={fallSeconds:0.00} pending={_pendingProjectilesInShot}");
		SpawnIceMarkerStormVisuals(markerPosition, fallSeconds);
		GetTree().CreateTimer(fallSeconds + 0.1).Timeout += () =>
		{
			GameDebugLog.Info("MARKER_STORM", $"Batch resolve timer fired markerPosition={GameDebugLog.V(markerPosition)} pending={_pendingProjectilesInShot} waiting={_waitingForProjectile}");
			GameDebugLog.Checkpoint("STORM_TIMER_FIRED", $"markerPosition={GameDebugLog.V(markerPosition)} pending={_pendingProjectilesInShot} waiting={_waitingForProjectile}");
			ResolveIceMarkerStorm(_activeMage, WeaponType.Inferno, markerPosition, stickyTarget);
		};
	}

	private void SpawnIceMarkerStormVisuals(Vector3 markerPosition, double fallSeconds)
	{
		for (var i = 0; i < 5; i++)
		{
			var index = i;
			var side = index switch
			{
				0 => Vector3.Zero,
				1 => new Vector3(0.55f, 0.0f, 0.0f),
				2 => new Vector3(-0.55f, 0.0f, 0.0f),
				3 => new Vector3(0.0f, 0.0f, 0.55f),
				_ => new Vector3(0.0f, 0.0f, -0.55f)
			};
			var target = markerPosition + side + Vector3.Up * 0.35f;
			var spawn = markerPosition + side + Vector3.Up * (28.0f + index * 1.25f);
			GameDebugLog.Info("MARKER_STORM", $"Shard visual {index} spawn={GameDebugLog.V(spawn)} target={GameDebugLog.V(target)} fall={fallSeconds + index * 0.04:0.00}");
			SpawnScriptedIceShardVisualOnly(spawn, target, fallSeconds + index * 0.04);
		}
	}

	private void SpawnScriptedIceShardVisualOnly(Vector3 spawn, Vector3 target, double fallSeconds)
	{
		GameDebugLog.Info("MARKER_STORM", $"SpawnScriptedIceShardVisualOnly spawn={GameDebugLog.V(spawn)} target={GameDebugLog.V(target)} fallSeconds={fallSeconds:0.00}");
		var shard = CreateFallingIceShardVisual(spawn, target);
		AddChild(shard);

		var tween = CreateTween();
		tween.TweenProperty(shard, "global_position", target, fallSeconds)
			.SetTrans(Tween.TransitionType.Quad)
			.SetEase(Tween.EaseType.In);
		tween.Finished += shard.QueueFree;
	}

	private Node3D CreateFallingIceShardVisual(Vector3 spawn, Vector3 target)
	{
		var root = new Node3D
		{
			Name = "FallingIceShard",
			GlobalPosition = spawn
		};

		var shardMesh = new MeshInstance3D
		{
			Name = "FallingIceShardMesh",
			Mesh = new CylinderMesh
			{
				TopRadius = 0.16f,
				BottomRadius = 0.0f,
				Height = 1.25f,
				RadialSegments = 8
			},
			MaterialOverride = new StandardMaterial3D
			{
				AlbedoColor = new Color(0.58f, 0.92f, 1.0f),
				EmissionEnabled = true,
				Emission = new Color(0.22f, 0.78f, 1.0f),
				EmissionEnergyMultiplier = 2.4f
			}
		};
		root.AddChild(shardMesh);

		var sprite = new Sprite3D
		{
			Name = "ScriptedIceShardSprite",
			Texture = GD.Load<Texture2D>(IceShardPath),
			Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
			RegionEnabled = false,
			PixelSize = 0.0065f,
			Modulate = new Color(0.78f, 0.95f, 1.0f, 0.78f)
		};
		root.AddChild(sprite);

		return root;
	}

	private void ResolveIceMarkerStorm(MageController owner, WeaponType weapon, Vector3 impactPosition, MageController? directMarkerHit = null)
	{
		GameDebugLog.Info("MARKER_STORM", $"ResolveIceMarkerStorm start owner={owner.DisplayName}/{owner.Class} impact={GameDebugLog.V(impactPosition)} directMarkerHit={(directMarkerHit?.DisplayName ?? "none")} pending={_pendingProjectilesInShot} waiting={_waitingForProjectile}");
		GameDebugLog.Checkpoint("STORM_RESOLVE_ENTER", $"owner={owner.DisplayName}/{owner.Class} impact={GameDebugLog.V(impactPosition)} directMarkerHit={(directMarkerHit?.DisplayName ?? "none")}");
		StartImpactCameraHold(impactPosition);

		var hitMage = directMarkerHit != null && directMarkerHit.IsAlive && !AreAllies(owner, directMarkerHit)
			? directMarkerHit
			: null;
		var damage = MageDefinitions.Get(owner.Class).Skill(weapon).Damage * 5;
		GameDebugLog.Info("MARKER_STORM", $"ResolveIceMarkerStorm hitMage={(hitMage?.DisplayName ?? "none")} direct={(hitMage == directMarkerHit)} damage={damage}");
		if (hitMage != null)
		{
			hitMage.TakeDamage(damage);
			ApplyChillStacks(owner, hitMage, 2);
			owner.RegisterHit(weapon);
			SpawnHitEffects(impactPosition, damage, ProjectileKind.IceMarker);
		}
		else
		{
			SpawnProjectileImpactVisual(impactPosition, ProjectileKind.IceMarker);
		}

		if (_networkEnabled && _isHost)
			Rpc(nameof(ClientResolveProjectile), impactPosition.X, impactPosition.Y, impactPosition.Z, hitMage != null ? damage : 0);

		if (TryFinishMatch())
		{
			_waitingForProjectile = false;
			return;
		}

		CompletePendingProjectileWithoutImpact();
		GameDebugLog.Info("MARKER_STORM", $"ResolveIceMarkerStorm end pending={_pendingProjectilesInShot} waiting={_waitingForProjectile}");
		GameDebugLog.Checkpoint("STORM_RESOLVED", $"hitMage={(hitMage?.DisplayName ?? "none")} damage={(hitMage != null ? damage : 0)} pending={_pendingProjectilesInShot} waiting={_waitingForProjectile}");
	}

	private void QueueDelayedProjectile(MageController owner, WeaponType weapon, ProjectileKind kind, int damage, Vector3 spawn, Vector3 velocity, double delaySeconds)
	{
		_pendingProjectilesInShot++;
		GetTree().CreateTimer(delaySeconds).Timeout += () =>
		{
			if (!_waitingForProjectile || _matchOver)
			{
				CompletePendingProjectileWithoutImpact();
				return;
			}

			SpawnTrackedProjectile(owner, weapon, kind, damage, spawn, velocity, false, false);
		};
	}

	private void CompletePendingProjectileWithoutImpact()
	{
		var before = _pendingProjectilesInShot;
		_pendingProjectilesInShot = Mathf.Max(0, _pendingProjectilesInShot - 1);
		GameDebugLog.Info("PENDING", $"CompletePending before={before} after={_pendingProjectilesInShot} waiting={_waitingForProjectile} selected={_selectedWeapon} shots={_shotsRemainingInTurn}");
		if (_pendingProjectilesInShot == 0 && _waitingForProjectile && !_matchOver)
			FinishProjectileShot();
	}

	private void UpdateProjectileWaitWatchdog(float delta)
	{
		if (!_waitingForProjectile || _matchOver)
		{
			_projectileWaitSeconds = 0.0f;
			return;
		}

		_projectileWaitSeconds += delta;
		if (_projectileWaitSeconds < ProjectileWaitTimeoutSeconds)
			return;

		GD.PushWarning($"Projectile wait timed out. pending={_pendingProjectilesInShot}, remote={_remoteProjectilesInFlight}, weapon={_selectedWeapon}");
		GameDebugLog.Warn("WATCHDOG", $"Projectile wait timeout pending={_pendingProjectilesInShot} remote={_remoteProjectilesInFlight} weapon={_selectedWeapon} active={_activeMage.DisplayName}/{_activeMage.Class}");
		GameDebugLog.Checkpoint("WAIT_TIMEOUT", $"pending={_pendingProjectilesInShot} remote={_remoteProjectilesInFlight} weapon={_selectedWeapon}");
		_pendingProjectilesInShot = 0;
		_remoteProjectilesInFlight = 0;
		_waitingForProjectile = false;
		_projectileWaitSeconds = 0.0f;
		_charging = false;
		_power01 = 0.0f;
		SetAimMode(false);
		_projectileWaitSeconds = 0.0f;

		if (_isHost || !_networkEnabled)
			EndTurn();
	}

	private void ProcessGhostSpearToggleInput()
	{
		if (!_waitingForProjectile || _matchOver || !IsLocalTurn)
			return;
		if (!Input.IsActionJustPressed("enter_aim"))
			return;
		if (_activeProjectile == null || _activeProjectile.Kind != ProjectileKind.GhostSpear)
			return;

		var enabled = !_activeProjectile.GhostWorldCollisionEnabled;
		ApplyGhostSpearCollisionMode(enabled);
		if (_networkEnabled)
		{
			if (_isHost)
				Rpc(nameof(ClientApplyGhostSpearCollisionMode), enabled);
			else
				RpcId(1, nameof(ServerRequestGhostSpearCollisionMode), _localMageIndex, enabled);
		}
	}

	private void ProcessScatterSplitInput()
	{
		if (!_waitingForProjectile || _matchOver || !IsLocalTurn)
			return;
		if (!Input.IsActionJustPressed("enter_aim"))
			return;
		if (_activeProjectile == null || _activeProjectile.Kind != ProjectileKind.ScatterArrow)
			return;

		if (_networkEnabled && !_isHost)
		{
			RpcId(1, nameof(ServerRequestScatterSplit), _localMageIndex);
			return;
		}

		SplitScatterArrow();
	}

	private void SplitScatterArrow()
	{
		if (_activeProjectile == null || _activeProjectile.Kind != ProjectileKind.ScatterArrow)
			return;

		var arrow = _activeProjectile;
		var owner = arrow.OwnerMage;
		var origin = arrow.GlobalPosition;
		var velocity = arrow.LinearVelocity;
		arrow.CancelWithoutResolution();
		_activeProjectile = null;
		_pendingProjectilesInShot = Mathf.Max(0, _pendingProjectilesInShot - 1);

		if (_networkEnabled && _isHost)
			Rpc(nameof(ClientSplitScatterArrow));

		SpawnScatterFragments(owner, origin, velocity);
	}

	private void ApplyGhostSpearCollisionMode(bool enabled)
	{
		if (_activeProjectile == null || _activeProjectile.Kind != ProjectileKind.GhostSpear)
			return;

		_activeProjectile.SetGhostWorldCollision(enabled);
		GameDebugLog.Info("YAMARI", $"Ghost spear mode={(enabled ? "collision" : "ghost")} active={_activeMage.DisplayName}/{_activeMage.Class}");
	}

	private Projectile SpawnTrackedProjectile(MageController owner, WeaponType weapon, ProjectileKind kind, int damage, Vector3 position, Vector3 velocity, bool allowBounce, bool countPending = true, int surfaceBounces = -1)
	{
		PlayAssassinThrowIfNeeded(owner, kind);
		var projectile = new Projectile
		{
			Name = $"Projectile{weapon}",
			OwnerMage = owner,
			Weapon = weapon,
			Kind = kind,
			Damage = damage,
			AllowWallBounce = allowBounce,
			IgnoreOwnerTeam = ShouldProjectileIgnoreOwnerTeam(kind),
			SurfaceBounces = surfaceBounces,
			WindAcceleration = _windAcceleration,
			Position = position
		};
		AddChild(projectile);
		projectile.Resolved += OnProjectileResolved;
		if (kind == ProjectileKind.DaliaSword)
			projectile.PiercedMage += OnDaliaSwordPiercedMage;
		_activeProjectile = projectile;
		if (countPending)
			_pendingProjectilesInShot++;

		projectile.LinearVelocity = velocity;
		projectile.AngularVelocity = new Vector3(6.0f, 8.0f, 2.0f);

		if (_networkEnabled && _isHost)
		{
			var ownerIndex = _mages.IndexOf(owner);
			Rpc(nameof(ClientSpawnProjectile), ownerIndex, (int)weapon, (int)kind, damage, projectile.GlobalPosition.X, projectile.GlobalPosition.Y, projectile.GlobalPosition.Z, projectile.LinearVelocity.X, projectile.LinearVelocity.Y, projectile.LinearVelocity.Z, _windAcceleration.X, _windAcceleration.Y, _windAcceleration.Z, allowBounce, surfaceBounces);
		}

		return projectile;
	}

	private void OnDaliaSwordPiercedMage(Projectile projectile, MageController? hitMage)
	{
		if (hitMage == null || !hitMage.IsAlive)
			return;

		hitMage.TakeDamage(projectile.Damage);
		projectile.OwnerMage.RegisterHit(projectile.Weapon);
		SpawnDamageText(hitMage.GlobalPosition + Vector3.Up * 1.45f, projectile.Damage);
		GameDebugLog.Info("DALIA", $"Thrown sword pierced target={hitMage.DisplayName} damage={projectile.Damage}");
		TryFinishMatch();
		BroadcastNetworkState();
	}

	private bool ShouldProjectileIgnoreOwnerTeam(ProjectileKind kind)
	{
		if (_selectedMatchMode != MatchMode.Teams)
			return false;

		return kind is not (ProjectileKind.HealerKnockback or ProjectileKind.HealerBind or ProjectileKind.HealerBindPulse);
	}

	private void PlayAssassinThrowIfNeeded(MageController owner, ProjectileKind kind)
	{
		if (owner.Class != MageClass.Assassin)
			return;
		if (kind is ProjectileKind.ScatterFragment)
			return;
		if (kind is not (ProjectileKind.Scythe or ProjectileKind.DualScythe or ProjectileKind.ExecutionScythe))
			return;

		owner.PlayThrowAnimation(_camera?.GlobalPosition ?? owner.GlobalPosition + Vector3.Back);
	}

	private void OnProjectileResolved(Projectile projectile, MageController? hitMage)
	{
		StartImpactCameraHold(projectile.GlobalPosition);

		if (_activeProjectile == projectile)
			_activeProjectile = null;

		if (hitMage == null && TryResolveProjectilePitFall(projectile))
			return;

		if (hitMage == null)
			ApplyTerrainImpact(projectile.GlobalPosition, projectile.LinearVelocity, projectile.Weapon, projectile.Kind, projectile.Damage, true);

		if (projectile.Kind == ProjectileKind.IceMarker)
		{
			SpawnIceMarkerStorm(projectile.GlobalPosition);
			if (_networkEnabled && _isHost)
				Rpc(nameof(ClientResolveProjectile), projectile.GlobalPosition.X, projectile.GlobalPosition.Y, projectile.GlobalPosition.Z, -1);

			_pendingProjectilesInShot = Mathf.Max(0, _pendingProjectilesInShot - 1);
			if (_pendingProjectilesInShot > 0)
			{
				BroadcastNetworkState();
				return;
			}

			FinishProjectileShot();
			return;
		}

		if (projectile.Kind == ProjectileKind.PoisonArrow)
		{
			var impactDamage = 0;
			if (hitMage != null && hitMage.IsAlive)
			{
				impactDamage = projectile.Damage;
				hitMage.TakeDamage(impactDamage);
				projectile.OwnerMage.RegisterHit(projectile.Weapon);
				SpawnHitEffects(projectile.GlobalPosition, impactDamage, projectile.Kind);
			}

			SpawnPoisonPool(projectile.GlobalPosition, projectile.OwnerMage, projectile.Damage);
			if (_networkEnabled && _isHost)
			{
				Rpc(nameof(ClientSpawnPoisonPool), _mages.IndexOf(projectile.OwnerMage), projectile.Damage, projectile.GlobalPosition.X, projectile.GlobalPosition.Y, projectile.GlobalPosition.Z);
				Rpc(nameof(ClientResolveProjectile), projectile.GlobalPosition.X, projectile.GlobalPosition.Y, projectile.GlobalPosition.Z, impactDamage);
			}

			if (TryFinishMatch())
			{
				_waitingForProjectile = false;
				return;
			}

			_pendingProjectilesInShot = Mathf.Max(0, _pendingProjectilesInShot - 1);
			if (_pendingProjectilesInShot > 0)
			{
				BroadcastNetworkState();
				return;
			}

			FinishProjectileShot();
			return;
		}

		if (projectile.Kind == ProjectileKind.DaliaSword)
		{
			SpawnProjectileImpactVisual(projectile.GlobalPosition, ProjectileKind.DaliaSword);
			SpawnPersistentDaliaSword(projectile.OwnerMage, projectile.GlobalPosition, projectile.LinearVelocity);
			if (_networkEnabled && _isHost)
			{
				var ownerIndex = _mages.IndexOf(projectile.OwnerMage);
				Rpc(nameof(ClientSpawnDaliaSword), ownerIndex, projectile.GlobalPosition.X, projectile.GlobalPosition.Y, projectile.GlobalPosition.Z, projectile.LinearVelocity.X, projectile.LinearVelocity.Y, projectile.LinearVelocity.Z);
				Rpc(nameof(ClientResolveProjectile), projectile.GlobalPosition.X, projectile.GlobalPosition.Y, projectile.GlobalPosition.Z, -1);
			}

			FinishResolvedProjectile();
			return;
		}

		if (projectile.Kind == ProjectileKind.HealerKnockback)
		{
			ResolveKaoriKnockback(projectile, hitMage);
			return;
		}

		if (projectile.Kind == ProjectileKind.HealerBind)
		{
			ResolveKaoriBind(projectile, hitMage);
			return;
		}

		if (projectile.Kind is ProjectileKind.Spear or ProjectileKind.HeavySpear or ProjectileKind.GhostSpear)
		{
			ResolveYamariSpear(projectile, hitMage);
			return;
		}

		if (projectile.Kind == ProjectileKind.Scythe)
		{
			ResolveNamelessMarkScythe(projectile, hitMage);
			return;
		}

		if (projectile.Kind == ProjectileKind.DualScythe)
		{
			ResolveNamelessChains(projectile, hitMage);
			return;
		}

		if (projectile.Kind == ProjectileKind.ExecutionScythe)
		{
			ResolveNamelessExecute(projectile, hitMage);
			return;
		}

		if (hitMage != null)
		{
			hitMage.TakeDamage(projectile.Damage);
			ApplyBurnFromProjectile(projectile, hitMage);
			ApplyChillFromProjectile(projectile, hitMage);
			projectile.OwnerMage.RegisterHit(projectile.Weapon);
			SpawnHitEffects(projectile.GlobalPosition, projectile.Damage, projectile.Kind);
		}
		else
		{
			SpawnProjectileImpactVisual(projectile.GlobalPosition, projectile.Kind);
		}

		var splashDamage = ApplyProjectileSplashDamage(projectile, hitMage);

		if (_networkEnabled && _isHost)
			Rpc(nameof(ClientResolveProjectile), projectile.GlobalPosition.X, projectile.GlobalPosition.Y, projectile.GlobalPosition.Z, hitMage != null ? projectile.Damage + splashDamage : splashDamage);

		if (TryFinishMatch())
		{
			_waitingForProjectile = false;
			return;
		}

		_pendingProjectilesInShot = Mathf.Max(0, _pendingProjectilesInShot - 1);
		if (_pendingProjectilesInShot > 0)
		{
			BroadcastNetworkState();
			return;
		}

		FinishProjectileShot();
	}

	private void ApplyTerrainImpact(
		Vector3 impact,
		Vector3 incomingVelocity,
		WeaponType weapon,
		ProjectileKind kind,
		int damage,
		bool broadcast)
	{
		if (_networkEnabled && !_isHost && broadcast)
			return;

		if (_destructibleArena == null || !IsInstanceValid(_destructibleArena))
			_destructibleArena = GetNodeOrNull<DestructibleArena>("DestructibleArena")!;
		if (_destructibleArena == null)
			return;

		var changed = _destructibleArena.ApplyImpact(impact, incomingVelocity, weapon, kind, damage);
		if (changed <= 0)
			return;

		if (_destructibleArena.LastImpactDamagedStructure)
		{
			var outcome = _destructibleArena.LastImpactDestroyedStructure ? "destroyed" : "damaged";
			GameDebugLog.Info(
				"STRUCTURE",
				$"Structure {outcome} name={_destructibleArena.LastImpactedStructureName} damage={_destructibleArena.LastStructureDamageProgress:P0} weapon={weapon} kind={kind} impact={GameDebugLog.V(impact)}");
		}
		else
		{
			GameDebugLog.Info("TERRAIN", $"Deformed surfaces={changed} weapon={weapon} kind={kind} impact={GameDebugLog.V(impact)}");
		}
		if (_destructibleArena.LastImpactDeformedGround)
			TriggerTerrainScreenShake(weapon, kind);
		if (broadcast && _networkEnabled && _isHost)
		{
			Rpc(nameof(ClientApplyTerrainImpact),
				impact.X, impact.Y, impact.Z,
				incomingVelocity.X, incomingVelocity.Y, incomingVelocity.Z,
				(int)weapon, (int)kind, damage);
		}
	}

	private int ApplyProjectileSplashDamage(Projectile projectile, MageController? directHit)
	{
		if (!TryGetProjectileSplash(projectile.Kind, out var radius, out var damage))
			return 0;

		var totalDamageApplied = 0;
		foreach (var mage in _mages)
		{
			if (!mage.IsAlive || mage == projectile.OwnerMage || AreAllies(projectile.OwnerMage, mage))
				continue;

			var probe = mage.GlobalPosition + Vector3.Up * 1.0f;
			var distance = probe.DistanceTo(projectile.GlobalPosition);
			if (distance > radius)
				continue;

			var applied = damage;
			mage.TakeDamage(applied);
			if (mage != directHit)
			{
				ApplyBurnFromProjectile(projectile, mage);
				ApplyChillFromProjectile(projectile, mage);
			}
			SpawnDamageText(mage.GlobalPosition + Vector3.Up * 1.35f, applied);
			totalDamageApplied += applied;
			GameDebugLog.Info("SPLASH", $"kind={projectile.Kind} target={mage.DisplayName}/{mage.Class} direct={mage == directHit} damage={applied} distance={distance:0.00} radius={radius:0.00}");
		}

		return directHit != null && totalDamageApplied > 0 ? damage : totalDamageApplied;
	}

	private static bool TryGetProjectileSplash(ProjectileKind kind, out float radius, out int damage)
	{
		switch (kind)
		{
			case ProjectileKind.FireSpark:
				radius = 1.45f;
				damage = 5;
				return true;
			case ProjectileKind.FireMeteor:
				radius = 2.35f;
				damage = 13;
				return true;
			case ProjectileKind.FireBounce:
				radius = 1.85f;
				damage = 10;
				return true;
			default:
				radius = 0.0f;
				damage = 0;
				return false;
		}
	}

	private void ApplyBurnFromProjectile(Projectile projectile, MageController target)
	{
		var stacks = BurnStacksForProjectile(projectile);
		if (stacks <= 0)
			return;

		ApplyBurnStacks(projectile.OwnerMage, target, stacks);
	}

	private void ApplyChillFromProjectile(Projectile projectile, MageController target)
	{
		var stacks = ChillStacksForProjectile(projectile);
		if (stacks <= 0)
			return;

		ApplyChillStacks(projectile.OwnerMage, target, stacks);
	}

	private static int BurnStacksForProjectile(Projectile projectile)
	{
		if (projectile.OwnerMage.Class != MageClass.Nydus)
			return 0;

		return projectile.Kind switch
		{
			ProjectileKind.FireSpark => 1,
			ProjectileKind.FireMeteor => 2,
			_ => 0
		};
	}

	private static int ChillStacksForProjectile(Projectile projectile)
	{
		if (projectile.OwnerMage.Class != MageClass.IceMage)
			return 0;

		return projectile.Kind switch
		{
			ProjectileKind.IceShard => 1,
			ProjectileKind.IceMarker => 2,
			_ => 0
		};
	}

	private void ApplyBurnStacks(MageController source, MageController target, int stacks)
	{
		if (stacks <= 0 || target == source || !target.IsAlive || AreAllies(source, target))
			return;

		if (!_burnStates.TryGetValue(target, out var burn))
		{
			burn = new BurnState();
			_burnStates[target] = burn;
		}

		burn.Stacks += stacks;
		GameDebugLog.Info("BURN", $"Apply stacks source={source.DisplayName}/{source.Class} target={target.DisplayName}/{target.Class} added={stacks} stacks={burn.Stacks} turns={burn.TurnsRemaining}");

		if (burn.Stacks >= BurnStacksToIgnite)
		{
			burn.Stacks = 0;
			burn.TurnsRemaining = Mathf.Max(burn.TurnsRemaining, BurnTurnsOnIgnite);
			EnsureBurnVisual(target);
			GameDebugLog.Info("BURN", $"Ignited target={target.DisplayName}/{target.Class} turns={burn.TurnsRemaining} damagePerTurn={BurnDamagePerTurn}");
		}

		SyncBurnState(target);
	}

	private void ApplyChillStacks(MageController source, MageController target, int stacks)
	{
		if (stacks <= 0 || target == source || !target.IsAlive || AreAllies(source, target))
			return;

		var previous = GetChillStacks(target);
		var next = Mathf.Clamp(previous + stacks, 0, MaxChillStacks);
		_chillStacks[target] = next;
		UpdateChillVisual(target);
		RefreshElementalTint(target);
		SyncChillState(target);
		GameDebugLog.Info("CHILL", $"Apply stacks source={source.DisplayName}/{source.Class} target={target.DisplayName}/{target.Class} added={stacks} stacks={next}/{MaxChillStacks} moveModifier={ChillMovementModifier(target):0.00} lightningVulnerable={IsLightningVulnerable(target)}");
	}

	private int GetChillStacks(MageController mage)
	{
		return _chillStacks.TryGetValue(mage, out var stacks) ? Mathf.Clamp(stacks, 0, MaxChillStacks) : 0;
	}

	private float ChillMovementModifier(MageController mage)
	{
		return Mathf.Clamp(1.0f - GetChillStacks(mage) * ChillMovePenaltyPerStack, 0.5f, 1.0f);
	}

	private float MovementBudgetForMage(MageController mage)
	{
		return MovementBudgetPerTurn * ChillMovementModifier(mage);
	}

	private float GreaseMovementModifier(MageController mage)
	{
		foreach (var pool in _poisonPools)
		{
			if (pool.RoundsRemaining <= 0)
				continue;
			var offset = new Vector2(mage.GlobalPosition.X - pool.Position.X, mage.GlobalPosition.Z - pool.Position.Z);
			if (offset.Length() <= pool.Radius)
				return GreaseMoveSpeedMultiplier;
		}
		return 1.0f;
	}

	private bool IsLightningVulnerable(MageController mage)
	{
		return GetChillStacks(mage) > 0;
	}

	private float LightningVulnerabilityMultiplier(MageController mage)
	{
		var stacks = GetChillStacks(mage);
		return stacks > 0 ? 1.0f + stacks * 0.08f : 1.0f;
	}

	private bool ApplyBurnOnTurnStart(MageController mage)
	{
		if (!_burnStates.TryGetValue(mage, out var burn) || burn.TurnsRemaining <= 0)
			return mage.IsAlive;

		var damage = BurnDamagePerTurn;
		mage.TakeDamage(damage);
		SpawnDamageText(mage.GlobalPosition + Vector3.Up * 1.65f, damage);
		SpawnBurnProcVisual(mage.GlobalPosition);
		burn.TurnsRemaining = Mathf.Max(0, burn.TurnsRemaining - 1);
		GameDebugLog.Info("BURN", $"Turn proc target={mage.DisplayName}/{mage.Class} damage={damage} remaining={burn.TurnsRemaining} hp={mage.Health}");

		if (!mage.IsAlive || burn.TurnsRemaining <= 0)
			ClearBurnVisual(mage);

		if (!mage.IsAlive)
		{
			_burnStates.Remove(mage);
			SyncBurnState(mage);
			return false;
		}

		SyncBurnState(mage);
		return true;
	}

	private void EnsureBurnVisual(MageController mage)
	{
		if (_burnVisuals.ContainsKey(mage))
		{
			RefreshElementalTint(mage);
			return;
		}

		var root = new Node3D
		{
			Name = "BurningStatus",
			Position = Vector3.Zero
		};

		var flameMaterial = new ParticleProcessMaterial
		{
			Direction = Vector3.Up,
			Spread = 78.0f,
			InitialVelocityMin = 2.2f,
			InitialVelocityMax = 4.8f,
			Gravity = new Vector3(0.0f, -4.2f, 0.0f),
			ScaleMin = 0.55f,
			ScaleMax = 1.35f,
			Color = new Color(1.0f, 0.46f, 0.04f, 0.94f)
		};

		var particles = new GpuParticles3D
		{
			Name = "BurnSparks",
			Position = new Vector3(0.0f, 0.72f, 0.0f),
			Amount = 34,
			Lifetime = 0.46,
			Emitting = true,
			DrawPass1 = new BoxMesh { Size = new Vector3(0.025f, 0.16f, 0.025f) },
			ProcessMaterial = flameMaterial
		};
		root.AddChild(particles);

		mage.AddChild(root);
		_burnVisuals[mage] = root;
		RefreshElementalTint(mage);
	}

	private void ClearBurnVisual(MageController mage)
	{
		if (_burnVisuals.TryGetValue(mage, out var visual))
		{
			visual.QueueFree();
			_burnVisuals.Remove(mage);
		}

		RefreshElementalTint(mage);
	}

	private void UpdateChillVisual(MageController mage)
	{
		var stacks = GetChillStacks(mage);
		if (stacks <= 0 || !mage.IsAlive)
		{
			ClearChillVisual(mage);
			return;
		}

		if (!_chillVisuals.TryGetValue(mage, out var root))
		{
			root = new Node3D
			{
				Name = "ChilledStatus",
				Position = Vector3.Zero
			};
			mage.AddChild(root);
			_chillVisuals[mage] = root;
		}

		var existing = root.GetNodeOrNull<GpuParticles3D>("ChillCrystals");
		if (existing != null)
			existing.QueueFree();

		var particles = new GpuParticles3D
		{
			Name = "ChillCrystals",
			Position = new Vector3(0.0f, 0.55f, 0.0f),
			Amount = 10 + stacks * 8,
			Lifetime = 1.05,
			Emitting = true,
			DrawPass1 = new BoxMesh { Size = new Vector3(0.055f, 0.055f, 0.055f) },
			ProcessMaterial = new ParticleProcessMaterial
			{
				Direction = Vector3.Up,
				Spread = 72.0f,
				InitialVelocityMin = 0.16f,
				InitialVelocityMax = 0.58f,
				Gravity = new Vector3(0.0f, -0.18f, 0.0f),
				ScaleMin = 0.35f,
				ScaleMax = 0.9f,
				Color = new Color(0.42f, 0.88f, 1.0f, 0.8f)
			}
		};
		root.AddChild(particles);
	}

	private void ClearChillVisual(MageController mage)
	{
		if (_chillVisuals.TryGetValue(mage, out var visual))
		{
			visual.QueueFree();
			_chillVisuals.Remove(mage);
		}

		RefreshElementalTint(mage);
	}

	private void RefreshElementalTint(MageController mage)
	{
		if (!mage.IsAlive)
			return;

		if (_burnStates.TryGetValue(mage, out var burn) && burn.TurnsRemaining > 0)
		{
			mage.SetSpriteTint(new Color(1.0f, 0.48f, 0.34f, 1.0f));
			return;
		}

		if (GetChillStacks(mage) > 0)
		{
			mage.SetSpriteTint(new Color(0.68f, 0.92f, 1.0f, 1.0f));
			return;
		}

		mage.SetSpriteTint(Colors.White);
	}

	private void SpawnBurnProcVisual(Vector3 position)
	{
		var root = new Node3D { Name = "BurnProc" };
		AddChild(root);
		root.GlobalPosition = position + Vector3.Up * 0.75f;

		var material = new StandardMaterial3D
		{
			AlbedoColor = new Color(1.0f, 0.18f, 0.02f, 0.52f),
			EmissionEnabled = true,
			Emission = new Color(1.0f, 0.16f, 0.0f),
			EmissionEnergyMultiplier = 2.6f,
			Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
			ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
		};

		root.AddChild(new MeshInstance3D
		{
			Name = "BurnProcFlash",
			Mesh = new SphereMesh { Radius = 0.48f, Height = 0.96f },
			MaterialOverride = material
		});

		var tween = CreateTween();
		tween.SetParallel(true);
		tween.TweenProperty(root, "scale", Vector3.One * 1.9f, 0.22f)
			.SetTrans(Tween.TransitionType.Quad)
			.SetEase(Tween.EaseType.Out);
		TweenMaterialAlpha(tween, material, 0.0f, 0.35f);
		tween.Finished += root.QueueFree;
	}

	private void ClearBurnsOnDeadMages()
	{
		foreach (var mage in _mages)
		{
			if (mage.IsAlive)
				continue;

			if (_burnStates.Remove(mage))
				SyncBurnState(mage);
			if (_chillStacks.Remove(mage))
				SyncChillState(mage);
			ClearBurnVisual(mage);
			ClearChillVisual(mage);
		}
	}

	private void ClearAllBurns()
	{
		foreach (var visual in _burnVisuals.Values)
			visual.QueueFree();

		_burnVisuals.Clear();
		_burnStates.Clear();
		foreach (var mage in _mages)
			RefreshElementalTint(mage);
	}

	private void ClearAllChills()
	{
		foreach (var visual in _chillVisuals.Values)
			visual.QueueFree();

		_chillVisuals.Clear();
		_chillStacks.Clear();
		foreach (var mage in _mages)
			RefreshElementalTint(mage);
	}

	private void SyncBurnState(MageController mage)
	{
		if (!_networkEnabled || !_isHost)
			return;

		var mageIndex = _mages.IndexOf(mage);
		if (mageIndex < 0)
			return;

		var stacks = _burnStates.TryGetValue(mage, out var burn) ? burn.Stacks : 0;
		var turns = _burnStates.TryGetValue(mage, out burn) ? burn.TurnsRemaining : 0;
		Rpc(nameof(ClientApplyBurnState), mageIndex, stacks, turns);
	}

	private void SyncChillState(MageController mage)
	{
		if (!_networkEnabled || !_isHost)
			return;

		var mageIndex = _mages.IndexOf(mage);
		if (mageIndex < 0)
			return;

		Rpc(nameof(ClientApplyChillState), mageIndex, GetChillStacks(mage));
	}

	private void SpawnPoisonPool(Vector3 impactPosition, MageController owner, int baseDamage)
	{
		var position = ClampToArena(impactPosition);
		position.Y = SampleTeleportLandingHeight(position);
		const float radius = 3.2f;
		const int rounds = 3;
		var visual = SpawnPoisonPoolVisual(position, radius);
		_poisonPools.Add(new PoisonPoolState(position, owner, baseDamage * 2 + 4, radius, rounds, visual));
		GameDebugLog.Info("GREASE", $"Pool spawned owner={owner.DisplayName}/{owner.Class} position={GameDebugLog.V(position)} slow={GreaseMoveSpeedMultiplier:0.00} radius={radius:0.0} rounds={rounds}");
	}

	private Node3D SpawnPoisonPoolVisual(Vector3 position, float radius)
	{
		var pool = new MeshInstance3D
		{
			Name = "GreasePool",
			Mesh = new CylinderMesh
			{
				TopRadius = radius,
				BottomRadius = radius,
				Height = 0.035f,
				RadialSegments = 64
			}
		};
		AddChild(pool);
		pool.GlobalPosition = position + Vector3.Up * 0.045f;

		var material = new StandardMaterial3D
		{
			AlbedoColor = new Color(0.34f, 0.22f, 0.07f, 0.62f),
			EmissionEnabled = true,
			Emission = new Color(0.25f, 0.13f, 0.025f),
			EmissionEnergyMultiplier = 0.75f,
			Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
			ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
		};
		pool.MaterialOverride = material;

		var tween = CreateTween();
		tween.TweenProperty(pool, "scale", new Vector3(1.08f, 1.0f, 1.08f), 0.55f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
		return pool;
	}

	private bool ApplyPoisonPoolsOnTurnStart(MageController mage)
	{
		if (_poisonPools.Count == 0 || _matchOver || !mage.IsAlive)
			return mage.IsAlive;

		foreach (var pool in _poisonPools)
		{
			if (pool.RoundsRemaining <= 0 || mage == pool.Owner || AreAllies(pool.Owner, mage))
				continue;

			var distance = new Vector2(mage.GlobalPosition.X - pool.Position.X, mage.GlobalPosition.Z - pool.Position.Z).Length();
			if (distance > pool.Radius)
				continue;

			GameDebugLog.Info("GREASE", $"Turn start slow target={mage.DisplayName}/{mage.Class} multiplier={GreaseMoveSpeedMultiplier:0.00} roundsLeft={pool.RoundsRemaining}");
		}

		return mage.IsAlive;
	}

	private void AdvancePoisonPools()
	{
		for (var i = _poisonPools.Count - 1; i >= 0; i--)
		{
			_poisonPools[i].RoundsRemaining--;
			if (_poisonPools[i].RoundsRemaining <= 0)
			{
				if (GodotObject.IsInstanceValid(_poisonPools[i].Visual))
					_poisonPools[i].Visual.QueueFree();
				_poisonPools.RemoveAt(i);
			}
		}
	}

	private void ClearAllGreasePools()
	{
		foreach (var pool in _poisonPools)
		{
			if (GodotObject.IsInstanceValid(pool.Visual))
				pool.Visual.QueueFree();
		}
		_poisonPools.Clear();
	}

	private void CheckScatterGreaseCollisions()
	{
		if (_poisonPools.Count == 0 || (_networkEnabled && !_isHost))
			return;

		foreach (var node in GetTree().GetNodesInGroup("projectiles"))
		{
			if (node is not Projectile projectile ||
				projectile.Kind is not (ProjectileKind.ScatterArrow or ProjectileKind.ScatterFragment))
				continue;

			for (var i = _poisonPools.Count - 1; i >= 0; i--)
			{
				var pool = _poisonPools[i];
				var horizontal = new Vector2(projectile.GlobalPosition.X - pool.Position.X, projectile.GlobalPosition.Z - pool.Position.Z);
				if (horizontal.Length() > pool.Radius || Mathf.Abs(projectile.GlobalPosition.Y - pool.Position.Y) > 1.4f)
					continue;

				ExplodeGreasePool(i);
			}
		}
	}

	private void ExplodeGreasePool(int poolIndex)
	{
		if (poolIndex < 0 || poolIndex >= _poisonPools.Count)
			return;

		var pool = _poisonPools[poolIndex];
		_poisonPools.RemoveAt(poolIndex);
		if (GodotObject.IsInstanceValid(pool.Visual))
			pool.Visual.QueueFree();

		const float explosionRadius = 4.4f;
		SpawnProjectileImpactVisual(pool.Position + Vector3.Up * 0.2f, ProjectileKind.FireMeteor);
		foreach (var mage in _mages)
		{
			if (!mage.IsAlive || mage == pool.Owner || AreAllies(pool.Owner, mage))
				continue;
			var distance = new Vector2(mage.GlobalPosition.X - pool.Position.X, mage.GlobalPosition.Z - pool.Position.Z).Length();
			if (distance > explosionRadius)
				continue;
			mage.TakeDamage(pool.ExplosionDamage);
			pool.Owner.RegisterHit(WeaponType.Meteor);
			SpawnDamageText(mage.GlobalPosition + Vector3.Up * 1.35f, pool.ExplosionDamage);
		}

		GameDebugLog.Info("GREASE", $"Pool ignited position={GameDebugLog.V(pool.Position)} damage={pool.ExplosionDamage} radius={explosionRadius:0.0}");
		if (_networkEnabled && _isHost)
			Rpc(nameof(ClientExplodeGreasePool), pool.Position.X, pool.Position.Y, pool.Position.Z);
		TryFinishMatch();
		BroadcastNetworkState();
	}

	private void SpawnScatterFragments(MageController owner, Vector3 impactPosition, Vector3 incomingVelocity)
	{
		var forward = incomingVelocity.LengthSquared() > 0.01f ? incomingVelocity.Normalized() : LaunchDirection(owner);
		var speed = Mathf.Max(18.0f, incomingVelocity.Length() * 0.92f);
		var right = forward.Cross(Vector3.Up);
		if (right.LengthSquared() < 0.001f)
			right = Vector3.Right;
		right = right.Normalized();
		var up = right.Cross(forward).Normalized();
		const int fragmentCount = 5;
		const int fragmentDamage = 4;

		for (var i = 0; i < fragmentCount; i++)
		{
			var horizontalAngle = Mathf.DegToRad((i - 2) * 6.0f);
			var verticalAngle = Mathf.DegToRad(i % 2 == 0 ? 2.5f : -2.5f);
			var dir = (forward + right * Mathf.Tan(horizontalAngle) + up * Mathf.Tan(verticalAngle)).Normalized();
			var spawn = impactPosition + dir * 0.48f;
			SpawnTrackedProjectile(owner, WeaponType.Inferno, ProjectileKind.ScatterFragment, fragmentDamage, spawn, dir * speed, false);
		}

		GameDebugLog.Info("SCATTER", $"Arrow split owner={owner.DisplayName}/{owner.Class} origin={GameDebugLog.V(impactPosition)} direction={GameDebugLog.V(forward)} count={fragmentCount} totalDamage={fragmentCount * fragmentDamage}");
	}

	private void ResolveKaoriKnockback(Projectile projectile, MageController? hitMage)
	{
		var impact = projectile.GlobalPosition;
		SpawnProjectileImpactVisual(impact, projectile.Kind);
		if (hitMage != null && hitMage.IsAlive)
		{
			hitMage.TakeDamage(projectile.Damage);
			projectile.OwnerMage.RegisterHit(projectile.Weapon);
			SpawnDamageText(hitMage.GlobalPosition + Vector3.Up * 1.35f, projectile.Damage);
		}

		ApplyRadialKnockback(impact, 4.2f, 6.5f, projectile.OwnerMage, 0);

		if (_networkEnabled && _isHost)
			Rpc(nameof(ClientResolveProjectile), impact.X, impact.Y, impact.Z, projectile.Damage);

		FinishResolvedProjectile();
	}

	private void ResolveKaoriBind(Projectile projectile, MageController? hitMage)
	{
		var impact = projectile.GlobalPosition;
		var target = hitMage != null && hitMage.IsAlive && hitMage != projectile.OwnerMage
			? hitMage
			: null;

		SpawnProjectileImpactVisual(impact, projectile.Kind);
		if (target != null)
		{
			if (!AreAllies(projectile.OwnerMage, target) && projectile.Damage > 0)
			{
				target.TakeDamage(projectile.Damage);
				SpawnDamageText(target.GlobalPosition + Vector3.Up * 1.35f, projectile.Damage);
			}

			ApplyKaoriBind(projectile.OwnerMage, target);
			projectile.OwnerMage.RegisterHit(projectile.Weapon);
		}

		if (_networkEnabled && _isHost)
			Rpc(nameof(ClientResolveProjectile), impact.X, impact.Y, impact.Z, target != null ? projectile.Damage : 0);

		FinishResolvedProjectile();
	}

	private void ResolveYamariSpear(Projectile projectile, MageController? hitMage)
	{
		var impact = projectile.GlobalPosition;
		var damage = projectile.Damage;

		if (projectile.Kind is ProjectileKind.Spear or ProjectileKind.HeavySpear)
			SpawnPersistentSpear(projectile.OwnerMage, impact, projectile.LinearVelocity, projectile.Kind == ProjectileKind.HeavySpear);

		if (hitMage != null)
		{
			hitMage.TakeDamage(damage);
			projectile.OwnerMage.RegisterHit(projectile.Weapon);
			SpawnHitEffects(impact, damage, projectile.Kind);

			if (projectile.Kind == ProjectileKind.HeavySpear)
			{
				var hitWall = ApplyKnockback(hitMage, projectile.OwnerMage.GlobalPosition, 7.2f, projectile.OwnerMage, 14);
				if (hitWall && hitMage.IsAlive)
				{
					hitMage.TakeDamage(14);
					SpawnDamageText(hitMage.GlobalPosition + Vector3.Up * 1.55f, 14);
				}
			}
		}
		else if (projectile.Kind != ProjectileKind.GhostSpear)
		{
			SpawnProjectileImpactVisual(impact, projectile.Kind);
		}

		if (_networkEnabled && _isHost)
			Rpc(nameof(ClientResolveProjectile), impact.X, impact.Y, impact.Z, hitMage != null ? damage : 0);

		FinishResolvedProjectile();
	}

	private void TryUseKaoriBindPulse(MageController owner)
	{
		if (!IsLocalTurn || owner.Class != MageClass.Kaori || _waitingForProjectile || _matchOver)
			return;

		if (_networkEnabled && !_isHost)
		{
			RpcId(1, nameof(ServerRequestKaoriBindPulse), _localMageIndex);
			return;
		}

		UseKaoriBindPulse(owner);
		if (_networkEnabled && _isHost)
			BroadcastNetworkState();
	}

	private void UseKaoriBindPulse(MageController owner)
	{
		var bind = FindUsableKaoriBind(owner);
		if (bind == null)
			return;

		bind.UsedThisTurn = true;
		var ally = AreAllies(owner, bind.Target);
		var pulses = ally ? 1 : 2;
		for (var i = 0; i < pulses; i++)
		{
			var index = i;
			GetTree().CreateTimer(index * 0.18).Timeout += () =>
			{
				SpawnBindPulseVisual(owner, bind.Target, ally);
				if (_networkEnabled && _isHost)
					Rpc(nameof(ClientSpawnBindPulseVisual), _mages.IndexOf(owner), _mages.IndexOf(bind.Target), ally);

				if (ally)
				{
					bind.Target.Heal(15);
					SpawnHealingText(bind.Target.GlobalPosition + Vector3.Up * 1.45f, 15);
				}
				else if (bind.Target.IsAlive)
				{
					const int damage = 8;
					bind.Target.TakeDamage(damage);
					SpawnDamageText(bind.Target.GlobalPosition + Vector3.Up * 1.45f, damage);
				}
			};
		}

		GetTree().CreateTimer(0.42).Timeout += () =>
		{
			TryFinishMatch();
			if (_networkEnabled && _isHost)
				BroadcastNetworkState();
		};
	}

	private void ApplyRadialKnockback(Vector3 center, float radius, float distance, MageController owner, int wallDamage)
	{
		foreach (var mage in _mages)
		{
			if (!mage.IsAlive || _fallingMages.Contains(mage))
				continue;

			var probe = mage.GlobalPosition + Vector3.Up * 0.85f;
			if (probe.DistanceTo(center) > radius)
				continue;

			ApplyKnockback(mage, center, distance, owner, wallDamage);
		}
	}

	private bool ApplyKnockback(MageController target, Vector3 origin, float distance, MageController owner, int wallDamage)
	{
		var direction = target.GlobalPosition - origin;
		direction.Y = 0.0f;
		if (direction.LengthSquared() < 0.001f)
		{
			var fromOwner = target.GlobalPosition - owner.GlobalPosition;
			fromOwner.Y = 0.0f;
			direction = fromOwner.LengthSquared() > 0.001f ? fromOwner : Vector3.Forward;
		}

		direction = direction.Normalized();
		var start = target.GlobalPosition;
		var desired = ClampToFallSafetyBounds(start + direction * distance);
		var hitWall = false;

		var query = PhysicsRayQueryParameters3D.Create(start + Vector3.Up * 0.75f, desired + Vector3.Up * 0.75f, 1);
		query.Exclude = new Godot.Collections.Array<Rid> { target.GetRid() };
		var hit = GetWorld3D().DirectSpaceState.IntersectRay(query);
		if (hit.TryGetValue("position", out var hitPosition))
		{
			var collider = hit.TryGetValue("collider", out var colliderVariant) ? colliderVariant.AsGodotObject() as Node : null;
			hitWall = collider != null && collider.IsInGroup("walls");
			desired = hitPosition.AsVector3() - direction * 0.78f;
		}

		desired = ClampToFallSafetyBounds(desired);
		desired.Y = SampleTerrainHeight(desired);
		AnimateMageKnockback(target, desired);

		return hitWall && wallDamage > 0;
	}

	private void AnimateMageKnockback(MageController mage, Vector3 targetPosition)
	{
		var start = mage.GlobalPosition;
		var duration = Mathf.Clamp(start.DistanceTo(targetPosition) / 18.0f, 0.22f, 0.48f);
		var tween = CreateTween();
		tween.TweenProperty(mage, "global_position", targetPosition, duration)
			.SetTrans(Tween.TransitionType.Sine)
			.SetEase(Tween.EaseType.Out);
		tween.Finished += () =>
		{
			if (!mage.IsAlive)
				return;

			mage.GlobalPosition = targetPosition;
			if (IsInPitHole(targetPosition) || IsDestroyedTerrainHole(targetPosition) || IsOutsideArena(targetPosition))
				KillMageByPit(mage);

			if (_networkEnabled && _isHost)
				BroadcastNetworkState();
		};
	}

	private void CheckPitFalls()
	{
		if (_matchOver || (_networkEnabled && !_isHost))
			return;

		foreach (var mage in _mages)
		{
			if (!mage.IsAlive)
				continue;

			if (IsInPitHole(mage.GlobalPosition) || IsDestroyedTerrainHole(mage.GlobalPosition) || IsOutsideArena(mage.GlobalPosition))
				KillMageByPit(mage);
		}
	}

	private static bool IsOutsideArena(Vector3 position)
	{
		return IsOutsideEllipse(position, ArenaGroundRadiusX, ArenaGroundRadiusZ);
	}

	private bool IsInPitHole(Vector3 position)
	{
		foreach (var pit in _pitHoles)
		{
			if (pit.ContainsXZ(position))
				return true;
		}

		return false;
	}

	private bool IsDestroyedTerrainHole(Vector3 position)
	{
		if (!IsInsideDestructibleGroundBounds(position) || TrySampleDestructibleGroundHeight(position, out _))
			return false;

		if (TrySampleImportedArenaHeight(position, out var structureHeight, true, true) &&
			position.Y >= structureHeight - MaxStepUp - 0.15f)
			return false;
		return true;
	}

	private bool TryGetPitHole(Vector3 position, out PitHoleDef pitHole)
	{
		foreach (var pit in _pitHoles)
		{
			if (!pit.ContainsXZ(position))
				continue;

			pitHole = pit;
			return true;
		}

		pitHole = default;
		return false;
	}

	private void KillMageByPit(MageController mage)
	{
		if (!mage.IsAlive || _fallingMages.Contains(mage))
			return;

		_fallingMages.Add(mage);
		var start = mage.GlobalPosition;
		var fellFromEdge = IsOutsideArena(start);
		var pitCenter = TryGetPitHole(start, out var pit)
			? new Vector3(pit.Center.X, start.Y, pit.Center.Y)
			: start;
		var fallTargetY = fellFromEdge ? -18.0f : -PitDepth + 0.4f;
		var bottom = new Vector3(pitCenter.X, fallTargetY, pitCenter.Z);
		GameDebugLog.Info("PIT", $"Mage falling {(fellFromEdge ? "from arena edge" : "into pit")} mage={mage.DisplayName}/{mage.Class} from={GameDebugLog.V(start)} bottom={GameDebugLog.V(bottom)}");

		if (_networkEnabled && _isHost)
			Rpc(nameof(ClientAnimateMagePitFall), _mages.IndexOf(mage), bottom.X, bottom.Y, bottom.Z);

		var tween = CreateTween();
		tween.TweenProperty(mage, "global_position", bottom, 0.92)
			.SetTrans(Tween.TransitionType.Quad)
			.SetEase(Tween.EaseType.In);
		tween.Finished += () =>
		{
			if (!mage.IsAlive)
				return;

			mage.TakeDamage(mage.Health);
			SpawnDamageText(bottom + Vector3.Up * 1.55f, 999);
			ShowTemporaryMatchMessage(
				fellFromEdge ? $"{mage.DisplayName} caiu da arena" : $"{mage.DisplayName} caiu no buraco",
				2.1);
			GameDebugLog.Info("PIT", $"Mage killed by {(fellFromEdge ? "arena edge" : "pit")} mage={mage.DisplayName}/{mage.Class} position={GameDebugLog.V(mage.GlobalPosition)}");
			if (!TryFinishMatch() && mage == _activeMage && !_waitingForProjectile)
				EndTurn();
			BroadcastNetworkState();
		};
	}

	private void ApplyKaoriBind(MageController owner, MageController target)
	{
		ClearKaoriBind(owner);
		var visual = CreateKaoriBindVisual(owner, target);
		AddChild(visual);
		_kaoriBinds.Add(new KaoriBindState(owner, target, visual));
		GameDebugLog.Info("KAORI", $"Bind owner={owner.DisplayName}/{owner.Class} target={target.DisplayName}/{target.Class} ally={AreAllies(owner, target)}");
	}

	private KaoriBindState? FindUsableKaoriBind(MageController owner)
	{
		foreach (var bind in _kaoriBinds)
		{
			if (bind.Owner == owner && bind.Target.IsAlive && bind.Owner.IsAlive && bind.TurnActive && !bind.UsedThisTurn && bind.OwnerTurnsRemaining > 0)
				return bind;
		}

		return null;
	}

	private void BeginKaoriBindOwnerTurn(MageController owner)
	{
		foreach (var bind in _kaoriBinds)
		{
			if (bind.Owner != owner || !bind.Owner.IsAlive || !bind.Target.IsAlive)
				continue;

			bind.TurnActive = true;
			bind.UsedThisTurn = false;
		}
	}

	private void ExpireKaoriBindsAfterOwnerTurn(MageController owner)
	{
		for (var i = _kaoriBinds.Count - 1; i >= 0; i--)
		{
			var bind = _kaoriBinds[i];
			if (bind.Owner != owner || !bind.TurnActive)
				continue;

			bind.TurnActive = false;
			bind.OwnerTurnsRemaining--;
			if (bind.OwnerTurnsRemaining <= 0 || !bind.Owner.IsAlive || !bind.Target.IsAlive)
				RemoveKaoriBindAt(i);
		}
	}

	private void ClearKaoriBind(MageController owner)
	{
		for (var i = _kaoriBinds.Count - 1; i >= 0; i--)
		{
			if (_kaoriBinds[i].Owner == owner)
				RemoveKaoriBindAt(i);
		}
	}

	private void ClearAllKaoriBinds()
	{
		for (var i = _kaoriBinds.Count - 1; i >= 0; i--)
			RemoveKaoriBindAt(i);
	}

	private void RemoveKaoriBindAt(int index)
	{
		var bind = _kaoriBinds[index];
		if (GodotObject.IsInstanceValid(bind.Visual))
			bind.Visual.QueueFree();
		_kaoriBinds.RemoveAt(index);
	}

	private Node3D CreateKaoriBindVisual(MageController owner, MageController target)
	{
		var root = new Node3D { Name = "KaoriBindVisual" };
		var material = new StandardMaterial3D
		{
			AlbedoColor = AreAllies(owner, target) ? new Color(0.72f, 1.0f, 0.66f, 0.7f) : new Color(0.68f, 1.0f, 0.96f, 0.7f),
			EmissionEnabled = true,
			Emission = AreAllies(owner, target) ? new Color(0.22f, 1.0f, 0.28f) : new Color(0.08f, 0.9f, 1.0f),
			EmissionEnergyMultiplier = 1.7f,
			Metallic = 1.0f,
			Roughness = 0.12f,
			Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
			ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
		};
		root.AddChild(new MeshInstance3D
		{
			Name = "BindLine",
			Mesh = new CylinderMesh { TopRadius = 0.016f, BottomRadius = 0.016f, Height = 1.0f, RadialSegments = 16 },
			MaterialOverride = material
		});
		return root;
	}

	private void UpdateKaoriBindVisuals()
	{
		for (var i = _kaoriBinds.Count - 1; i >= 0; i--)
		{
			var bind = _kaoriBinds[i];
			if (!bind.Owner.IsAlive || !bind.Target.IsAlive)
			{
				RemoveKaoriBindAt(i);
				continue;
			}

			if (bind.Visual.GetChildOrNull<MeshInstance3D>(0) is { } line)
				UpdateLineSegment(line, bind.Owner.GlobalPosition + Vector3.Up * 1.25f, bind.Target.GlobalPosition + Vector3.Up * 1.25f);
		}
	}

	private void SpawnBindPulseVisual(MageController owner, MageController target, bool healing)
	{
		var line = new MeshInstance3D
		{
			Name = "BindPulse",
			Mesh = new CylinderMesh { TopRadius = 0.03f, BottomRadius = 0.03f, Height = 1.0f, RadialSegments = 24 },
			MaterialOverride = new StandardMaterial3D
			{
				AlbedoColor = healing ? new Color(0.86f, 1.0f, 0.72f, 0.88f) : new Color(0.72f, 1.0f, 0.98f, 0.88f),
				EmissionEnabled = true,
				Emission = healing ? new Color(0.2f, 1.0f, 0.18f) : new Color(0.0f, 0.92f, 1.0f),
				EmissionEnergyMultiplier = 4.0f,
				Metallic = 1.0f,
				Roughness = 0.08f,
				Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
				ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
			}
		};
		AddChild(line);
		UpdateLineSegment(line, owner.GlobalPosition + Vector3.Up * 1.45f, target.GlobalPosition + Vector3.Up * 1.45f);

		var tween = CreateTween();
		tween.SetParallel(true);
		if (line.MaterialOverride is StandardMaterial3D material)
		{
			TweenMaterialAlpha(tween, material, 0.0f, 0.34f);
			tween.TweenProperty(line, "position:y", line.Position.Y + 0.08f, 0.34f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
		}
		tween.Finished += line.QueueFree;
	}

	private void SpawnPersistentSpear(MageController owner, Vector3 impact, Vector3 velocity, bool big)
	{
		var root = new Node3D { Name = big ? "PersistentHeavySpear" : "PersistentSpear" };
		AddChild(root);
		root.GlobalPosition = impact;

		var material = new StandardMaterial3D { AlbedoColor = big ? new Color(0.85f, 0.7f, 0.42f) : new Color(0.72f, 0.62f, 0.46f) };
		var spear = new MeshInstance3D
		{
			Name = "Spear",
			Mesh = new CylinderMesh { TopRadius = big ? 0.045f : 0.032f, BottomRadius = big ? 0.045f : 0.032f, Height = big ? 1.7f : 1.25f, RadialSegments = 8 },
			MaterialOverride = material
		};
		root.AddChild(spear);
		var dir = velocity.LengthSquared() > 0.01f ? velocity.Normalized() : Vector3.Forward;
		root.LookAt(root.GlobalPosition + dir, Vector3.Up);
		root.RotateObjectLocal(Vector3.Right, Mathf.DegToRad(90.0f));
		_persistentSpears.Add(new PersistentSpearState(owner, root, 2));
	}

	private void SpawnPersistentDaliaSword(MageController owner, Vector3 impact, Vector3 velocity)
	{
		RemoveDaliaSword(owner);
		var position = ClampToArena(impact);
		position.Y = SampleTeleportLandingHeight(position) + 0.08f;
		var root = CreateDaliaSwordVisual("PersistentDaliaSword");
		AddChild(root);
		root.GlobalPosition = position;
		var dir = velocity.LengthSquared() > 0.01f ? velocity.Normalized() : Vector3.Forward;
		root.LookAt(root.GlobalPosition + dir, Vector3.Up);
		root.RotateObjectLocal(Vector3.Right, Mathf.DegToRad(90.0f));
		_daliaSwords[owner] = new DaliaSwordState(owner, root);
		GameDebugLog.Info("DALIA", $"Sword landed owner={owner.DisplayName} position={GameDebugLog.V(position)}");
	}

	private static Node3D CreateDaliaSwordVisual(string name)
	{
		var root = new Node3D { Name = name };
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

		root.AddChild(new MeshInstance3D
		{
			Name = "Blade",
			Position = new Vector3(0.0f, 0.62f, 0.0f),
			Mesh = new BoxMesh { Size = new Vector3(0.11f, 1.28f, 0.055f) },
			MaterialOverride = steel
		});
		root.AddChild(new MeshInstance3D
		{
			Name = "Guard",
			Position = new Vector3(0.0f, -0.05f, 0.0f),
			Mesh = new BoxMesh { Size = new Vector3(0.58f, 0.09f, 0.1f) },
			MaterialOverride = gold
		});
		root.AddChild(new MeshInstance3D
		{
			Name = "Grip",
			Position = new Vector3(0.0f, -0.28f, 0.0f),
			Mesh = new CylinderMesh { TopRadius = 0.055f, BottomRadius = 0.055f, Height = 0.42f, RadialSegments = 8 },
			MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.18f, 0.07f, 0.035f) }
		});
		return root;
	}

	private bool HasDaliaSword(MageController owner)
	{
		return _daliaSwords.TryGetValue(owner, out var sword) && GodotObject.IsInstanceValid(sword.Visual);
	}

	private void RemoveDaliaSword(MageController owner)
	{
		if (!_daliaSwords.TryGetValue(owner, out var sword))
			return;
		if (GodotObject.IsInstanceValid(sword.Visual))
			sword.Visual.QueueFree();
		_daliaSwords.Remove(owner);
	}

	private void UseDaliaDash(MageController owner, int damage)
	{
		if (!HasDaliaSword(owner) || !_daliaSwords.TryGetValue(owner, out var sword))
		{
			_waitingForProjectile = false;
			return;
		}

		_pendingProjectilesInShot = 1;
		var from = owner.GlobalPosition;
		var destination = ClampToArena(sword.Visual.GlobalPosition);
		destination.Y = SampleTerrainHeight(destination);
		var carried = FindEnemiesAlongSegment(owner, from + Vector3.Up, destination + Vector3.Up, 1.15f);
		var tween = CreateTween();
		tween.SetParallel(true);
		tween.TweenProperty(owner, "global_position", destination, 0.62)
			.SetTrans(Tween.TransitionType.Quart)
			.SetEase(Tween.EaseType.InOut);

		for (var i = 0; i < carried.Count; i++)
		{
			var target = carried[i];
			var angle = Mathf.Tau * i / Mathf.Max(1, carried.Count);
			var targetPosition = destination + new Vector3(Mathf.Sin(angle), 0.0f, Mathf.Cos(angle)) * 0.82f;
			targetPosition.Y = SampleTerrainHeight(targetPosition);
			tween.TweenProperty(target, "global_position", targetPosition, 0.62)
				.SetTrans(Tween.TransitionType.Quart)
				.SetEase(Tween.EaseType.InOut);
		}

		if (_networkEnabled && _isHost)
			Rpc(nameof(ClientAnimateDaliaSkill), _mages.IndexOf(owner), (int)SkillPattern.DaliaDash, from.X, from.Y, from.Z, destination.X, destination.Y, destination.Z);

		tween.Finished += () =>
		{
			owner.GlobalPosition = destination;
			RemoveDaliaSword(owner);
			SpawnDaliaSpinVisual(owner, 0.36f);
			if (_networkEnabled && _isHost)
				Rpc(nameof(ClientRemoveDaliaSword), _mages.IndexOf(owner));

			GetTree().CreateTimer(0.3).Timeout += () =>
			{
				var hitTargets = new HashSet<MageController>(carried);
				foreach (var target in _mages)
				{
					if (!target.IsAlive || target == owner || AreAllies(owner, target))
						continue;
					if (target.GlobalPosition.DistanceTo(destination) <= 2.45f)
						hitTargets.Add(target);
				}

				foreach (var target in hitTargets)
				{
					if (!target.IsAlive)
						continue;
					target.TakeDamage(damage);
					owner.RegisterHit(WeaponType.Meteor);
					SpawnDamageText(target.GlobalPosition + Vector3.Up * 1.45f, damage);
				}

				BroadcastNetworkState();
				if (!TryFinishMatch())
					CompletePendingProjectileWithoutImpact();
			};
		};
	}

	private void UseDaliaRecall(MageController owner, int damage)
	{
		if (!HasDaliaSword(owner) || !_daliaSwords.TryGetValue(owner, out var sword))
		{
			_waitingForProjectile = false;
			return;
		}

		_pendingProjectilesInShot = 1;
		var from = sword.Visual.GlobalPosition;
		var to = owner.GlobalPosition + Vector3.Up * 1.0f;
		var targets = FindEnemiesAlongSegment(owner, from, to, 1.05f);
		foreach (var target in targets)
		{
			target.TakeDamage(damage);
			owner.RegisterHit(WeaponType.Inferno);
			SpawnDamageText(target.GlobalPosition + Vector3.Up * 1.45f, damage);
		}

		var visual = sword.Visual;
		_daliaSwords.Remove(owner);
		var tween = CreateTween();
		tween.SetParallel(true);
		tween.TweenProperty(visual, "global_position", to, 0.48)
			.SetTrans(Tween.TransitionType.Quart)
			.SetEase(Tween.EaseType.In);
		tween.TweenProperty(visual, "rotation_degrees:z", visual.RotationDegrees.Z + 1080.0f, 0.48);
		if (_networkEnabled && _isHost)
			Rpc(nameof(ClientAnimateDaliaSkill), _mages.IndexOf(owner), (int)SkillPattern.DaliaRecall, from.X, from.Y, from.Z, to.X, to.Y, to.Z);

		tween.Finished += () =>
		{
			if (GodotObject.IsInstanceValid(visual))
				visual.QueueFree();
			BroadcastNetworkState();
			if (!TryFinishMatch())
				CompletePendingProjectileWithoutImpact();
		};
	}

	private void UseDaliaMelee(MageController owner, int damage)
	{
		if (owner.Class != MageClass.Dalia || _daliaMeleeUsesThisTurn >= DaliaMeleeChargesPerTurn)
		{
			_waitingForProjectile = false;
			return;
		}

		_daliaMeleeUsesThisTurn++;
		_waitingForProjectile = false;
		_pendingProjectilesInShot = 0;
		const float radius = 2.75f;
		var hitCount = 0;

		foreach (var target in _mages)
		{
			if (!target.IsAlive || target == owner || AreAllies(owner, target))
				continue;

			var horizontal = target.GlobalPosition - owner.GlobalPosition;
			horizontal.Y = 0.0f;
			if (horizontal.Length() > radius)
				continue;

			target.TakeDamage(damage);
			owner.RegisterHit(WeaponType.Utility);
			SpawnDamageText(target.GlobalPosition + Vector3.Up * 1.45f, damage);
			hitCount++;
		}

		SpawnDaliaMeleeVisual(owner);
		GameDebugLog.Info("DALIA", $"360 melee owner={owner.DisplayName} damage={damage} radius={radius:0.00} targets={hitCount}");
		if (_networkEnabled && _isHost)
			Rpc(nameof(ClientPlayDaliaMelee), _mages.IndexOf(owner));

		BroadcastNetworkState();
		TryFinishMatch();
	}

	private void SpawnDaliaMeleeVisual(MageController owner)
	{
		SpawnDaliaSpinVisual(owner, 0.32f);
		var ring = new MeshInstance3D
		{
			Name = "DaliaMeleeRing",
			Mesh = new TorusMesh
			{
				InnerRadius = 2.35f,
				OuterRadius = 2.48f,
				Rings = 48,
				RingSegments = 10
			},
			MaterialOverride = new StandardMaterial3D
			{
				AlbedoColor = new Color(0.98f, 0.68f, 0.22f, 0.72f),
				EmissionEnabled = true,
				Emission = new Color(1.0f, 0.34f, 0.05f),
				EmissionEnergyMultiplier = 2.2f,
				Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
				ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
			}
		};
		AddChild(ring);
		ring.GlobalPosition = owner.GlobalPosition + Vector3.Up * 0.12f;
		var tween = CreateTween();
		tween.SetParallel(true);
		tween.TweenProperty(ring, "scale", Vector3.One * 1.12f, 0.32)
			.SetTrans(Tween.TransitionType.Quad)
			.SetEase(Tween.EaseType.Out);
		if (ring.MaterialOverride is StandardMaterial3D material)
			TweenMaterialAlpha(tween, material, 0.0f, 0.32f);
		tween.Finished += ring.QueueFree;
	}

	private List<MageController> FindEnemiesAlongSegment(MageController owner, Vector3 from, Vector3 to, float radius)
	{
		var targets = new List<MageController>();
		foreach (var mage in _mages)
		{
			if (!mage.IsAlive || mage == owner || AreAllies(owner, mage))
				continue;
			if (DistancePointToSegment(mage.GlobalPosition + Vector3.Up, from, to) <= radius)
				targets.Add(mage);
		}
		return targets;
	}

	private void SpawnDaliaSpinVisual(MageController owner, float duration)
	{
		var visual = CreateDaliaSwordVisual("DaliaSpinSword");
		owner.AddChild(visual);
		visual.Position = new Vector3(1.25f, 1.0f, 0.0f);
		visual.RotationDegrees = new Vector3(0.0f, 0.0f, 90.0f);
		var tween = CreateTween();
		tween.TweenProperty(visual, "rotation_degrees:y", 1080.0f, duration);
		tween.Finished += visual.QueueFree;
	}

	private void TryUseYamariRecall(MageController owner)
	{
		if (!IsLocalTurn || owner.Class != MageClass.Yamari || _yamariRecallUsedThisTurn || _waitingForProjectile || _matchOver)
			return;

		if (_networkEnabled && !_isHost)
		{
			RpcId(1, nameof(ServerRequestYamariRecall), _localMageIndex);
			return;
		}

		UseYamariRecall(owner);
		if (_networkEnabled && _isHost)
			BroadcastNetworkState();
	}

	private void UseYamariRecall(MageController owner)
	{
		var index = FindRecallSpearIndex(owner);
		if (index < 0)
			return;

		_yamariRecallUsedThisTurn = true;
		var spear = _persistentSpears[index];
		var from = spear.Visual.GlobalPosition;
		var to = owner.GlobalPosition + Vector3.Up * 1.2f;
		const int damage = 12;

		DamageEnemiesAlongLine(owner, from, to, damage, 0.95f);
		SpawnYamariRecallVisual(from, to);

		if (GodotObject.IsInstanceValid(spear.Visual))
			spear.Visual.QueueFree();
		_persistentSpears.RemoveAt(index);

		if (_networkEnabled && _isHost)
			Rpc(nameof(ClientSpawnYamariRecallVisual), from.X, from.Y, from.Z, to.X, to.Y, to.Z);
	}

	private int FindRecallSpearIndex(MageController owner)
	{
		var bestIndex = -1;
		var bestDistance = float.MaxValue;
		for (var i = 0; i < _persistentSpears.Count; i++)
		{
			var spear = _persistentSpears[i];
			if (spear.Owner != owner || !GodotObject.IsInstanceValid(spear.Visual))
				continue;

			var distance = spear.Visual.GlobalPosition.DistanceSquaredTo(owner.GlobalPosition);
			if (distance >= bestDistance)
				continue;

			bestDistance = distance;
			bestIndex = i;
		}

		return bestIndex;
	}

	private bool HasRecallSpear(MageController owner)
	{
		return FindRecallSpearIndex(owner) >= 0;
	}

	private void DamageEnemiesAlongLine(MageController owner, Vector3 from, Vector3 to, int damage, float radius)
	{
		foreach (var mage in _mages)
		{
			if (!mage.IsAlive || mage == owner || AreAllies(owner, mage))
				continue;

			var probe = mage.GlobalPosition + Vector3.Up * 1.0f;
			var distance = DistancePointToSegment(probe, from, to);
			if (distance > radius)
				continue;

			mage.TakeDamage(damage);
			SpawnDamageText(mage.GlobalPosition + Vector3.Up * 1.45f, damage);
			GameDebugLog.Info("YAMARI", $"Recall hit owner={owner.DisplayName} target={mage.DisplayName} damage={damage} distance={distance:0.00}");
		}

		TryFinishMatch();
	}

	private void SpawnYamariRecallVisual(Vector3 from, Vector3 to)
	{
		var root = new Node3D { Name = "YamariRecallSpear" };
		AddChild(root);
		root.GlobalPosition = from;

		var material = new StandardMaterial3D
		{
			AlbedoColor = new Color(0.92f, 0.78f, 0.42f),
			EmissionEnabled = true,
			Emission = new Color(1.0f, 0.62f, 0.16f),
			EmissionEnergyMultiplier = 2.1f
		};
		var mesh = new MeshInstance3D
		{
			Name = "RecallSpearMesh",
			Mesh = new CylinderMesh { TopRadius = 0.04f, BottomRadius = 0.04f, Height = 1.35f, RadialSegments = 8 },
			MaterialOverride = material
		};
		root.AddChild(mesh);

		var dir = to - from;
		if (dir.LengthSquared() > 0.001f)
		{
			root.LookAt(to, Vector3.Up);
			root.RotateObjectLocal(Vector3.Right, Mathf.DegToRad(90.0f));
		}

		var tween = CreateTween();
		tween.TweenProperty(root, "global_position", to, 0.42).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);
		tween.Finished += root.QueueFree;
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

	private void AdvancePersistentSpears()
	{
		for (var i = _persistentSpears.Count - 1; i >= 0; i--)
		{
			var spear = _persistentSpears[i];
			spear.RoundsRemaining--;
			if (spear.RoundsRemaining <= 0)
			{
				if (GodotObject.IsInstanceValid(spear.Visual))
					spear.Visual.QueueFree();
				_persistentSpears.RemoveAt(i);
			}
		}
	}

	private void ClearAllPersistentSpears()
	{
		foreach (var spear in _persistentSpears)
		{
			if (GodotObject.IsInstanceValid(spear.Visual))
				spear.Visual.QueueFree();
		}
		_persistentSpears.Clear();
	}

	private void ClearAllDaliaSwords()
	{
		foreach (var sword in _daliaSwords.Values)
		{
			if (GodotObject.IsInstanceValid(sword.Visual))
				sword.Visual.QueueFree();
		}
		_daliaSwords.Clear();
	}

	private void UpdateLineSegment(MeshInstance3D line, Vector3 from, Vector3 to)
	{
		var delta = to - from;
		var length = Mathf.Max(0.05f, delta.Length());
		line.GlobalPosition = from + delta * 0.5f;
		line.Scale = Vector3.One;
		if (line.Mesh is CylinderMesh cylinder)
			cylinder.Height = length;
		line.LookAt(to, Vector3.Up);
		line.RotateObjectLocal(Vector3.Right, Mathf.DegToRad(90.0f));
	}

	private void SpawnHealingText(Vector3 position, int amount)
	{
		var text = new FloatingDamageText
		{
			Name = "FloatingHealingText",
			GlobalPosition = position
		};
		text.InitializeHealing(amount);
		AddChild(text);
	}

	private void ResolveNamelessMarkScythe(Projectile projectile, MageController? hitMage)
	{
		var impact = projectile.GlobalPosition;
		if (hitMage != null)
		{
			var markCount = _namelessMarks.TryGetValue(hitMage, out var current) ? current : 0;
			markCount = Mathf.Min(2, markCount + 1);
			_namelessMarks[hitMage] = markCount;
			var bonus = markCount >= 2 ? 12 : 0;
			var damage = projectile.Damage + bonus;
			hitMage.TakeDamage(damage);
			projectile.OwnerMage.RegisterHit(projectile.Weapon);
			SpawnHitEffects(impact, damage, projectile.Kind);
			UpdateNamelessMarkVisual(hitMage, markCount);
			GameDebugLog.Info("NAMELESS", $"Mark scythe hit target={hitMage.DisplayName}/{hitMage.Class} marks={markCount} damage={damage}");

			if (_networkEnabled && _isHost)
				Rpc(nameof(ClientResolveProjectile), impact.X, impact.Y, impact.Z, damage);
		}
		else
		{
			SpawnProjectileImpactVisual(impact, projectile.Kind);
			if (_networkEnabled && _isHost)
				Rpc(nameof(ClientResolveProjectile), impact.X, impact.Y, impact.Z, 0);
		}

		FinishResolvedProjectile();
	}

	private void ResolveNamelessChains(Projectile projectile, MageController? hitMage)
	{
		var impact = projectile.GlobalPosition;
		if (hitMage != null)
		{
			hitMage.TakeDamage(projectile.Damage);
			projectile.OwnerMage.RegisterHit(projectile.Weapon);
			SpawnHitEffects(impact, projectile.Damage, projectile.Kind);
			ApplyChainRoot(projectile.OwnerMage, hitMage);
			GameDebugLog.Info("NAMELESS", $"Chains hit target={hitMage.DisplayName}/{hitMage.Class} damage={projectile.Damage}");

			if (_networkEnabled && _isHost)
				Rpc(nameof(ClientResolveProjectile), impact.X, impact.Y, impact.Z, projectile.Damage);
		}
		else
		{
			SpawnProjectileImpactVisual(impact, projectile.Kind);
			if (_networkEnabled && _isHost)
				Rpc(nameof(ClientResolveProjectile), impact.X, impact.Y, impact.Z, 0);
		}

		FinishResolvedProjectile();
	}

	private void ResolveNamelessExecute(Projectile projectile, MageController? hitMage)
	{
		var impact = projectile.GlobalPosition;
		if (hitMage != null)
		{
			var marks = _namelessMarks.TryGetValue(hitMage, out var count) ? count : 0;
			var execute = marks > 0 && hitMage.Health <= 35;
			var damage = execute
				? hitMage.Health
				: marks > 0
					? Mathf.Min(hitMage.Health, 20 + marks * 12 + Mathf.RoundToInt((100 - hitMage.Health) * 0.18f))
					: 8;

			hitMage.TakeDamage(damage);
			if (marks > 0)
			{
				_namelessMarks.Remove(hitMage);
				ClearNamelessMarkVisual(hitMage);
			}
			projectile.OwnerMage.RegisterHit(projectile.Weapon);
			SpawnHitEffects(impact, damage, projectile.Kind);
			GameDebugLog.Info("NAMELESS", $"Execute hit target={hitMage.DisplayName}/{hitMage.Class} marks={marks} execute={execute} damage={damage}");

			if (_networkEnabled && _isHost)
				Rpc(nameof(ClientResolveProjectile), impact.X, impact.Y, impact.Z, damage);
		}
		else
		{
			SpawnProjectileImpactVisual(impact, projectile.Kind);
			if (_networkEnabled && _isHost)
				Rpc(nameof(ClientResolveProjectile), impact.X, impact.Y, impact.Z, 0);
		}

		FinishResolvedProjectile();
	}

	private void FinishResolvedProjectile()
	{
		if (TryFinishMatch())
		{
			_waitingForProjectile = false;
			return;
		}

		_pendingProjectilesInShot = Mathf.Max(0, _pendingProjectilesInShot - 1);
		if (_pendingProjectilesInShot > 0)
		{
			BroadcastNetworkState();
			return;
		}

		FinishProjectileShot();
	}

	private void UpdateNamelessMarkVisual(MageController target, int marks)
	{
		if (!_namelessMarkVisuals.TryGetValue(target, out var mark) || !GodotObject.IsInstanceValid(mark))
		{
			mark = new Label3D
			{
				Name = "NamelessMark",
				Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
				FontSize = 34,
				Modulate = new Color(0.95f, 0.05f, 0.08f),
				Position = new Vector3(0.0f, 3.1f, 0.0f)
			};
			target.AddChild(mark);
			_namelessMarkVisuals[target] = mark;
		}

		mark.Text = marks >= 2 ? "II" : "I";
	}

	private void ClearNamelessMarkVisual(MageController target)
	{
		if (!_namelessMarkVisuals.TryGetValue(target, out var mark))
			return;

		if (GodotObject.IsInstanceValid(mark))
			mark.QueueFree();
		_namelessMarkVisuals.Remove(target);
	}

	private void ClearAllNamelessMarkVisuals()
	{
		foreach (var mark in _namelessMarkVisuals.Values)
		{
			if (GodotObject.IsInstanceValid(mark))
				mark.QueueFree();
		}
		_namelessMarkVisuals.Clear();
	}

	private void ApplyChainRoot(MageController owner, MageController target)
	{
		ClearChainRoot(target, false);
		var visual = CreateChainRootVisual(target);
		target.AddChild(visual);
		_chainRoots[target] = new ChainRootState(target.GlobalPosition, visual, owner, _shotSequenceId);
		GameDebugLog.Info("CHAIN", $"Root applied owner={owner.DisplayName}/{owner.Class} target={target.DisplayName}/{target.Class} shotId={_shotSequenceId}");

		if (_networkEnabled && _isHost)
			Rpc(nameof(ClientApplyChainRoot), _mages.IndexOf(target));
	}

	private void ExpireChainsAfterOwnerShot(MageController owner, int completedShotId)
	{
		if (owner.Class != MageClass.Assassin || _chainRoots.Count == 0)
			return;

		var targetsToClear = new List<MageController>();
		foreach (var pair in _chainRoots)
		{
			var state = pair.Value;
			if (state.Owner == owner && state.AppliedShotId < completedShotId)
				targetsToClear.Add(pair.Key);
		}

		foreach (var target in targetsToClear)
		{
			GameDebugLog.Info("CHAIN", $"Root expiring after owner shot owner={owner.DisplayName}/{owner.Class} target={target.DisplayName}/{target.Class} completedShotId={completedShotId}");
			ClearChainRoot(target);
		}
	}

	private Node3D CreateChainRootVisual(MageController target)
	{
		var root = new Node3D { Name = "ChainRootVisual" };
		var material = new StandardMaterial3D
		{
			AlbedoColor = new Color(0.72f, 0.74f, 0.78f),
			EmissionEnabled = true,
			Emission = new Color(0.22f, 0.24f, 0.28f),
			EmissionEnergyMultiplier = 1.4f
		};

		for (var i = 0; i < 4; i++)
		{
			var angle = Mathf.Tau * i / 4.0f;
			var chain = new MeshInstance3D
			{
				Name = $"Chain{i}",
				Mesh = new CylinderMesh { TopRadius = 0.035f, BottomRadius = 0.035f, Height = 1.8f, RadialSegments = 8 },
				Position = new Vector3(Mathf.Sin(angle) * 0.48f, 0.75f, Mathf.Cos(angle) * 0.48f),
				RotationDegrees = new Vector3(72.0f, Mathf.RadToDeg(angle), 0.0f),
				MaterialOverride = material
			};
			root.AddChild(chain);
		}

		var ring = new MeshInstance3D
		{
			Name = "ChainRing",
			Mesh = new CylinderMesh { TopRadius = 0.78f, BottomRadius = 0.78f, Height = 0.035f, RadialSegments = 48 },
			Position = new Vector3(0.0f, 0.08f, 0.0f),
			MaterialOverride = material
		};
		root.AddChild(ring);
		return root;
	}

	private void FinishProjectileShot()
	{
		GameDebugLog.Info("TURN", $"FinishProjectileShot start selected={_selectedWeapon} shotsBefore={_shotsRemainingInTurn} pending={_pendingProjectilesInShot} waiting={_waitingForProjectile} activeIndex={_activeMageIndex}");
		GameDebugLog.Checkpoint("SHOT_FINISH_ENTER", $"weapon={_selectedWeapon} shotsBefore={_shotsRemainingInTurn} active={_activeMage.DisplayName}");
		_shotsRemainingInTurn--;
		_waitingForProjectile = false;
		_charging = false;
		_power01 = 0.0f;
		SetAimMode(false);
		ExpireChainsAfterOwnerShot(_activeMage, _shotSequenceId);

		if (_activeMage.Class == MageClass.Dalia && _selectedWeapon == WeaponType.Spark && HasDaliaSword(_activeMage))
		{
			_shotsRemainingInTurn = 0;
			_selectedWeapon = WeaponType.Meteor;
			GameDebugLog.Info("DALIA", "Thrown sword follow-up unlocked in the same turn");
			BroadcastNetworkState();
			return;
		}

		if (_selectedWeapon == WeaponType.Spark && _shotsRemainingInTurn > 0)
		{
			if (IsLocalTurn)
				SetAimMode(true);

			GameDebugLog.Info("TURN", $"Spark extra shot remaining shots={_shotsRemainingInTurn} aimMode={_aimMode}");
			BroadcastNetworkState();
			return;
		}

		GameDebugLog.Info("TURN", "FinishProjectileShot ending turn");
		GameDebugLog.Checkpoint("SHOT_FINISH_END_TURN", $"active={_activeMage.DisplayName} nextFromIndex={_activeMageIndex}");
		EndTurn();
	}

	private Vector3 LaunchDirection(MageController mage)
	{
		var yaw = Mathf.DegToRad(_yaw);
		var pitch = Mathf.DegToRad(_pitch);
		var flat = new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)).Normalized();
		return (flat * Mathf.Cos(pitch) + Vector3.Up * Mathf.Sin(pitch)).Normalized();
	}

	private static Vector3 ProjectileSpawnPosition(MageController mage, Vector3 launchDirection)
	{
		return AimGuideBasePosition(mage) + launchDirection.Normalized() * 1.05f;
	}

	private static Vector3 AimGuideBasePosition(MageController mage)
	{
		return mage.Muzzle.GlobalPosition + Vector3.Up * 0.4f;
	}

	private static float CalculateShotPower(float power01)
	{
		var curvedPower = Mathf.Pow(Mathf.Clamp(power01, 0.0f, 1.0f), PowerCurveExponent);
		return Mathf.Lerp(MinPower, MaxPower, curvedPower);
	}

	private (Vector3 Position, float Time) PredictProjectileImpact(Vector3 start, Vector3 initialVelocity)
	{
		const float stepSeconds = 0.045f;
		const int maxSteps = 180;
		var position = start;
		var velocity = initialVelocity;
		var elapsed = 0.0f;
		var gravity = new Vector3(0.0f, -ProjectileGravity, 0.0f);
		var space = GetWorld3D().DirectSpaceState;

		for (var i = 0; i < maxSteps; i++)
		{
			var next = position + velocity * stepSeconds + gravity * (0.5f * stepSeconds * stepSeconds);
			var query = PhysicsRayQueryParameters3D.Create(position, next, 1);
			var hit = space.IntersectRay(query);
			elapsed += stepSeconds;

			if (hit.Count > 0 && hit.TryGetValue("position", out var hitPosition))
			{
				var impact = ClampToArena(hitPosition.AsVector3());
				return (impact, Mathf.Max(stepSeconds, elapsed));
			}

			position = next;
			velocity += gravity * stepSeconds;

			if (position.Y < -2.0f)
			{
				var impact = ClampToArena(position);
				impact.Y = SampleTeleportLandingHeight(impact);
				return (impact, Mathf.Max(stepSeconds, elapsed));
			}
		}

		var fallback = ClampToArena(position);
		fallback.Y = SampleTeleportLandingHeight(fallback);
		return (fallback, Mathf.Max(stepSeconds, elapsed));
	}

	private static Vector3 CalculateBallisticVelocity(Vector3 spawn, Vector3 target, float flightSeconds)
	{
		var seconds = Mathf.Max(0.25f, flightSeconds);
		var delta = target - spawn;
		return new Vector3(
			delta.X / seconds,
			(delta.Y + 0.5f * ProjectileGravity * seconds * seconds) / seconds,
			delta.Z / seconds);
	}

	private SkillDefinition ActiveSkillDefinition()
	{
		return MageDefinitions.Get(_activeMage.Class).Skill(_selectedWeapon);
	}

	private bool TryGetActiveSkillDefinition(out SkillDefinition skill)
	{
		return MageDefinitions.Get(_activeMage.Class).TryGetSkill(_selectedWeapon, out skill!);
	}

	private void SpawnHitEffects(Vector3 impactPosition, int damage, ProjectileKind kind)
	{
		SpawnProjectileImpactVisual(impactPosition, kind);
		SpawnDamageText(impactPosition + Vector3.Up * 1.0f, damage);
	}

	private void SpawnProjectileImpactVisual(Vector3 position, ProjectileKind kind)
	{
		var root = new Node3D { Name = $"Impact{kind}" };
		AddChild(root);
		root.GlobalPosition = position;

		switch (kind)
		{
			case ProjectileKind.FireSpark:
				SpawnImpactPulse(root, new Color(1.0f, 0.42f, 0.04f), 1.45f, 0.34f);
				SpawnImpactFragments(root, new Color(1.0f, 0.2f, 0.02f), 7, 1.45f, 0.82f, true);
				break;
			case ProjectileKind.FireMeteor:
				SpawnImpactPulse(root, new Color(1.0f, 0.16f, 0.015f), 2.35f, 0.46f);
				SpawnImpactFragments(root, new Color(1.0f, 0.36f, 0.02f), 12, 2.3f, 1.35f, true);
				break;
			case ProjectileKind.FireBounce:
				SpawnImpactPulse(root, new Color(1.0f, 0.04f, 0.015f), 1.85f, 0.4f);
				SpawnImpactFragments(root, new Color(1.0f, 0.12f, 0.01f), 9, 1.8f, 1.0f, true);
				break;
			case ProjectileKind.IceShard:
			case ProjectileKind.IceMarker:
				SpawnImpactPulse(root, new Color(0.35f, 0.84f, 1.0f), kind == ProjectileKind.IceMarker ? 2.2f : 1.35f, 0.42f);
				SpawnImpactFragments(root, new Color(0.58f, 0.94f, 1.0f), kind == ProjectileKind.IceMarker ? 11 : 7, 1.55f, 1.25f, false, true);
				break;
			case ProjectileKind.PoisonArrow:
				SpawnImpactPulse(root, new Color(0.24f, 0.95f, 0.12f), 1.45f, 0.44f);
				SpawnImpactFragments(root, new Color(0.35f, 1.0f, 0.18f), 6, 1.15f, 0.62f, false);
				break;
			case ProjectileKind.Arrow:
			case ProjectileKind.ScatterArrow:
			case ProjectileKind.ScatterFragment:
				SpawnImpactPulse(root, new Color(0.74f, 0.58f, 0.32f), 0.78f, 0.26f);
				SpawnImpactFragments(root, new Color(0.48f, 0.34f, 0.2f), 5, 0.9f, 0.48f, false);
				break;
			case ProjectileKind.DaliaSword:
				SpawnImpactFragments(root, new Color(0.42f, 0.34f, 0.25f), 9, 1.45f, 0.9f, false);
				break;
			case ProjectileKind.MayaChakram:
				SpawnImpactPulse(root, new Color(0.08f, 0.72f, 1.0f), 0.95f, 0.3f);
				SpawnImpactFragments(root, new Color(0.54f, 0.9f, 1.0f), 7, 1.05f, 0.62f, true);
				break;
			case ProjectileKind.Scythe:
			case ProjectileKind.DualScythe:
			case ProjectileKind.ExecutionScythe:
				SpawnImpactPulse(root, kind == ProjectileKind.ExecutionScythe ? new Color(0.9f, 0.02f, 0.08f) : new Color(0.58f, 0.22f, 0.78f), 1.25f, 0.34f);
				SpawnImpactFragments(root, new Color(0.25f, 0.08f, 0.34f), 6, 1.15f, 0.72f, false);
				break;
			case ProjectileKind.HealerOrb:
			case ProjectileKind.HealerKnockback:
			case ProjectileKind.HealerBind:
			case ProjectileKind.HealerBindPulse:
				SpawnImpactPulse(root, kind == ProjectileKind.HealerBind ? new Color(0.24f, 1.0f, 0.72f) : new Color(0.42f, 1.0f, 0.28f), 1.55f, 0.42f);
				break;
			case ProjectileKind.Spear:
			case ProjectileKind.HeavySpear:
			case ProjectileKind.GhostSpear:
				SpawnImpactPulse(root, kind == ProjectileKind.GhostSpear ? new Color(0.42f, 0.7f, 1.0f) : new Color(0.86f, 0.66f, 0.3f), 1.05f, 0.32f);
				SpawnImpactFragments(root, new Color(0.38f, 0.29f, 0.2f), 6, 1.0f, 0.58f, false);
				break;
			default:
				SpawnImpactPulse(root, new Color(0.72f, 0.82f, 0.92f), 0.9f, 0.3f);
				break;
		}

		GetTree().CreateTimer(0.55).Timeout += root.QueueFree;
	}

	private void SpawnImpactPulse(Node3D root, Color color, float radius, float duration)
	{
		var material = new StandardMaterial3D
		{
			AlbedoColor = new Color(color.R, color.G, color.B, 0.7f),
			EmissionEnabled = true,
			Emission = color,
			EmissionEnergyMultiplier = 2.0f,
			Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
			ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
		};
		var pulse = new MeshInstance3D
		{
			Name = "ImpactPulse",
			Position = Vector3.Up * 0.06f,
			Mesh = new CylinderMesh { TopRadius = 0.18f, BottomRadius = 0.18f, Height = 0.025f, RadialSegments = 32 },
			MaterialOverride = material
		};
		root.AddChild(pulse);
		var tween = CreateTween();
		tween.SetParallel(true);
		tween.TweenProperty(pulse, "scale", new Vector3(radius / 0.18f, 1.0f, radius / 0.18f), duration)
			.SetTrans(Tween.TransitionType.Quad)
			.SetEase(Tween.EaseType.Out);
		TweenMaterialAlpha(tween, material, 0.0f, duration);
	}

	private void SpawnImpactFragments(Node3D root, Color color, int count, float spread, float height, bool glowing, bool iceShards = false)
	{
		var material = new StandardMaterial3D
		{
			AlbedoColor = color,
			EmissionEnabled = glowing || iceShards,
			Emission = color,
			EmissionEnergyMultiplier = glowing ? 2.2f : iceShards ? 1.35f : 0.0f
		};
		for (var i = 0; i < count; i++)
		{
			var angle = Mathf.Tau * i / Mathf.Max(1, count) + (i % 2) * 0.19f;
			var direction = new Vector3(Mathf.Sin(angle), 0.0f, Mathf.Cos(angle));
			var fragment = new MeshInstance3D
			{
				Name = iceShards ? "IceShard" : "ImpactDebris",
				Position = Vector3.Up * 0.08f,
				RotationDegrees = new Vector3(i * 17.0f, i * 31.0f, i * 23.0f),
				Mesh = iceShards
					? new CylinderMesh { TopRadius = 0.0f, BottomRadius = 0.075f, Height = 0.52f, RadialSegments = 5 }
					: new BoxMesh { Size = new Vector3(0.11f, 0.09f, 0.13f) },
				MaterialOverride = material
			};
			root.AddChild(fragment);
			var target = direction * spread * (0.62f + (i % 3) * 0.16f) + Vector3.Up * height * (0.72f + (i % 2) * 0.28f);
			var tween = CreateTween();
			tween.SetParallel(true);
			tween.TweenProperty(fragment, "position", target, 0.38)
				.SetTrans(Tween.TransitionType.Quad)
				.SetEase(Tween.EaseType.Out);
			tween.TweenProperty(fragment, "rotation_degrees", fragment.RotationDegrees + new Vector3(120.0f, 180.0f, 90.0f), 0.38);
			tween.TweenProperty(fragment, "scale", Vector3.One * 0.15f, 0.18).SetDelay(0.3);
		}
	}

	private bool TryResolveProjectilePitFall(Projectile projectile)
	{
		var position = projectile.GlobalPosition;
		if (!TryGetPitHole(position, out var pit))
			return false;

		var bottom = new Vector3(pit.Center.X, -PitDepth + 0.35f, pit.Center.Y);
		StartImpactCameraHold(bottom);
		SpawnProjectilePitFallVisual(projectile.Kind, position, bottom);
		GameDebugLog.Info("PIT", $"Projectile fell into pit kind={projectile.Kind} from={GameDebugLog.V(position)} bottom={GameDebugLog.V(bottom)}");

		if (_networkEnabled && _isHost)
			Rpc(nameof(ClientSpawnProjectilePitFallVisual), (int)projectile.Kind, position.X, position.Y, position.Z, bottom.X, bottom.Y, bottom.Z);

		FinishResolvedProjectile();
		return true;
	}

	private void SpawnProjectilePitFallVisual(ProjectileKind kind, Vector3 from, Vector3 bottom)
	{
		var root = new Node3D { Name = "ProjectilePitFall" };
		AddChild(root);
		root.GlobalPosition = from + Vector3.Up * 0.1f;

		var material = new StandardMaterial3D
		{
			AlbedoColor = ColorForProjectilePitFall(kind),
			EmissionEnabled = true,
			Emission = ColorForProjectilePitFall(kind),
			EmissionEnergyMultiplier = 1.8f,
			Transparency = BaseMaterial3D.TransparencyEnum.Alpha
		};
		root.AddChild(new MeshInstance3D
		{
			Name = "FallingProjectile",
			Mesh = new SphereMesh { Radius = 0.22f, Height = 0.44f },
			MaterialOverride = material
		});

		var tween = CreateTween();
		tween.SetParallel(true);
		tween.TweenProperty(root, "global_position", bottom, 0.78)
			.SetTrans(Tween.TransitionType.Quad)
			.SetEase(Tween.EaseType.In);
		TweenMaterialAlpha(tween, material, 0.0f, 0.78f, 0.1f);
		tween.Finished += root.QueueFree;
	}

	private static Color ColorForProjectilePitFall(ProjectileKind kind)
	{
		return kind switch
		{
			ProjectileKind.IceShard or ProjectileKind.IceMarker => new Color(0.5f, 0.9f, 1.0f, 0.88f),
			ProjectileKind.HealerOrb or ProjectileKind.HealerBind or ProjectileKind.HealerKnockback => new Color(0.45f, 1.0f, 0.42f, 0.88f),
			ProjectileKind.Spear or ProjectileKind.HeavySpear or ProjectileKind.GhostSpear => new Color(0.9f, 0.74f, 0.42f, 0.88f),
			ProjectileKind.Arrow or ProjectileKind.PoisonArrow or ProjectileKind.ScatterArrow or ProjectileKind.ScatterFragment => new Color(0.9f, 0.72f, 0.32f, 0.88f),
			ProjectileKind.Scythe or ProjectileKind.DualScythe or ProjectileKind.ExecutionScythe => new Color(0.82f, 0.84f, 0.9f, 0.88f),
			_ => new Color(1.0f, 0.45f, 0.08f, 0.88f)
		};
	}

	private void SpawnIceMarker(Vector3 position)
	{
		var marker = new Node3D
		{
			Name = "IceMarker"
		};
		AddChild(marker);
		marker.GlobalPosition = position + Vector3.Up * 0.18f;

		var glowMaterial = new StandardMaterial3D
		{
			AlbedoColor = new Color(0.18f, 0.74f, 1.0f, 0.42f),
			EmissionEnabled = true,
			Emission = new Color(0.1f, 0.68f, 1.0f),
			EmissionEnergyMultiplier = 3.2f,
			Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
			ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
		};
		var glow = new MeshInstance3D
		{
			Name = "IceMarkerGlow",
			Mesh = new SphereMesh { Radius = 0.42f, Height = 0.84f },
			MaterialOverride = glowMaterial
		};
		marker.AddChild(glow);

		var coreMaterial = new StandardMaterial3D
		{
			AlbedoColor = new Color(0.72f, 0.96f, 1.0f, 0.95f),
			EmissionEnabled = true,
			Emission = new Color(0.32f, 0.86f, 1.0f),
			EmissionEnergyMultiplier = 2.6f,
			Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
			ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
		};
		var core = new MeshInstance3D
		{
			Name = "IceMarkerCore",
			Mesh = new SphereMesh { Radius = 0.17f, Height = 0.34f },
			MaterialOverride = coreMaterial
		};
		marker.AddChild(core);

		var tween = CreateTween();
		tween.SetParallel(true);
		tween.TweenProperty(marker, "scale", Vector3.One * 1.12f, 0.3f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
		TweenMaterialAlpha(tween, glowMaterial, 0.0f, 1.35f, 0.65f);
		TweenMaterialAlpha(tween, coreMaterial, 0.0f, 1.15f, 0.8f);
		tween.Finished += marker.QueueFree;
	}

	private void SpawnDamageText(Vector3 position, int damage)
	{
		var text = new FloatingDamageText
		{
			Name = "FloatingDamageText"
		};
		AddChild(text);
		text.GlobalPosition = position;
		text.Initialize(damage);
	}

	private void SpawnTeleportFlash(Vector3 position)
	{
		var flashMaterial = new StandardMaterial3D
		{
			AlbedoColor = new Color(0.25f, 0.85f, 1.0f, 0.55f),
			EmissionEnabled = true,
			Emission = new Color(0.1f, 0.65f, 1.0f),
			EmissionEnergyMultiplier = 2.2f,
			Transparency = BaseMaterial3D.TransparencyEnum.Alpha
		};
		var flash = new MeshInstance3D
		{
			Name = "TeleportFlash",
			Mesh = new SphereMesh { Radius = 0.42f, Height = 0.84f },
			MaterialOverride = flashMaterial
		};
		AddChild(flash);
		flash.GlobalPosition = position + Vector3.Up * 0.8f;

		var tween = CreateTween();
		tween.SetParallel(true);
		tween.TweenProperty(flash, "scale", Vector3.One * 2.8f, 0.28f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
		TweenMaterialAlpha(tween, flashMaterial, 0.0f, 0.28f);
		tween.Finished += flash.QueueFree;
	}

	private static void TweenMaterialAlpha(Tween tween, StandardMaterial3D material, float targetAlpha, double duration, double delaySeconds = 0.0)
	{
		var fade = tween.TweenMethod(Callable.From<float>(alpha =>
		{
			var color = material.AlbedoColor;
			color.A = alpha;
			material.AlbedoColor = color;
		}), material.AlbedoColor.A, targetAlpha, duration);
		if (delaySeconds > 0.0)
			fade.SetDelay(delaySeconds);
	}

	private void StartTurn(MageController mage)
	{
		GameDebugLog.Info("TURN", $"StartTurn mage={mage.DisplayName}/{mage.Class} previousActiveIndex={_activeMageIndex} pending={_pendingProjectilesInShot} waiting={_waitingForProjectile}");
		_activeMage = mage;
		if (!ApplyBurnOnTurnStart(mage))
		{
			BroadcastNetworkState();
			if (!TryFinishMatch())
				EndTurn();
			return;
		}
		if (!ApplyPoisonPoolsOnTurnStart(mage))
		{
			BroadcastNetworkState();
			if (!TryFinishMatch())
				EndTurn();
			return;
		}

		BeginKaoriBindOwnerTurn(mage);
		_targetMage = FindTargetFor(mage);
		SetAimMode(false);
		_charging = false;
		CancelTeleportTargeting();
		_activeProjectile = null;
		_cinematicCameraTarget = null;
		_waitingForProjectile = false;
		_projectileWaitSeconds = 0.0f;
		_pendingProjectilesInShot = 0;
		_remoteProjectilesInFlight = 0;
		_power01 = 0.0f;
		_shotsRemainingInTurn = 0;
		_selectedWeapon = WeaponType.Spark;
		_movementSpentThisTurn = 0.0f;
		_teleportUsedThisTurn = false;
		_yamariRecallUsedThisTurn = false;
		_daliaMeleeUsesThisTurn = 0;

		if (_activeMage == LocalMage)
		{
			BeginLocalAimGhostTurn();
			var position = LocalMage.GlobalPosition;
			position.Y = SampleTerrainHeight(position);
			LocalMage.GlobalPosition = position;
			_localGrounded = true;
			_localVerticalVelocity = 0.0f;
			AimAtTargetFromPlayer();
		}
		else
		{
			AimAtTarget(_activeMage, _targetMage);
		}

		BroadcastNetworkState();
	}

	private void EndTurn()
	{
		GameDebugLog.Info("TURN", $"EndTurn start active={_activeMage.DisplayName}/{_activeMage.Class} activeIndex={_activeMageIndex} pending={_pendingProjectilesInShot} waiting={_waitingForProjectile}");
		if (TryFinishMatch())
			return;

		if (_activeMage == LocalMage)
			EndLocalAimGhostTurn();
		ExpireKaoriBindsAfterOwnerTurn(_activeMage);
		_turnsCompletedThisRound++;
		if (_turnsCompletedThisRound >= AliveMageCount())
		{
			_turnsCompletedThisRound = 0;
			AdvanceWind();
			AdvancePoisonPools();
			if (_matchOver)
				return;
		}

		for (var i = 1; i <= _mages.Count; i++)
		{
			var nextIndex = (_activeMageIndex + i) % _mages.Count;
			if (!_mages[nextIndex].IsAlive)
				continue;

			_activeMageIndex = nextIndex;
			GameDebugLog.Info("TURN", $"EndTurn nextIndex={nextIndex} next={_mages[nextIndex].DisplayName}/{_mages[nextIndex].Class}");
			StartTurn(_mages[_activeMageIndex]);
			return;
		}
	}

	private int AliveMageCount()
	{
		var count = 0;
		foreach (var mage in _mages)
		{
			if (mage.IsAlive)
				count++;
		}

		return Mathf.Max(1, count);
	}

	private void AdvanceWind()
	{
		_roundNumber++;
		SetWindForRound();
		AdvancePersistentSpears();
	}

	private void SetWindForRound()
	{
		var horizontalStrength = Mathf.Min(0.5f + _roundNumber * 0.3f, 3.5f);
		var verticalStrength = Mathf.Clamp(_rng.RandfRange(-0.18f, 0.18f) * _roundNumber, -1.25f, 1.25f);
		var angle = _rng.RandfRange(0.0f, Mathf.Tau);

		_windAcceleration = new Vector3(
			Mathf.Sin(angle) * horizontalStrength,
			verticalStrength,
			Mathf.Cos(angle) * horizontalStrength);
	}

	private void AimAtTargetFromPlayer()
	{
		AimAtTarget(LocalMage, _targetMage);
	}

	private void AimAtTarget(MageController from, MageController to)
	{
		var direction = to.GlobalPosition - from.GlobalPosition;
		_yaw = Mathf.RadToDeg(Mathf.Atan2(direction.X, direction.Z));
		_pitch = 28.0f;
	}

	private MageController FindTargetFor(MageController mage)
	{
		MageController? bestTarget = null;
		var bestDistance = float.MaxValue;

		foreach (var candidate in _mages)
		{
			if (candidate == mage || !candidate.IsAlive || AreAllies(mage, candidate))
				continue;

			var distance = mage.GlobalPosition.DistanceSquaredTo(candidate.GlobalPosition);
			if (distance >= bestDistance)
				continue;

			bestDistance = distance;
			bestTarget = candidate;
		}

		return bestTarget ?? mage;
	}

	private MageController FindNpcTargetFor(MageController mage)
	{
		var candidates = new List<MageController>();

		foreach (var candidate in _mages)
		{
			if (candidate == mage || !candidate.IsAlive || AreAllies(mage, candidate))
				continue;
			candidates.Add(candidate);
		}

		if (candidates.Count == 0)
			return mage;

		if (candidates.Count > 1 && _lastNpcTargets.TryGetValue(mage, out var previousTarget))
			candidates.Remove(previousTarget);

		var target = candidates[_rng.RandiRange(0, candidates.Count - 1)];
		_lastNpcTargets[mage] = target;
		GameDebugLog.Info("NPC", $"Target rotation owner={mage.DisplayName} target={target.DisplayName} options={candidates.Count}");
		return target;
	}

	private bool TryFinishMatch()
	{
		ClearBurnsOnDeadMages();
		ShowNewDeathPrompts();
		if (!TryGetMatchWinnerName(out var winnerName))
			return false;
		if (_matchOver)
			return true;

		_matchOver = true;
		_restartScheduled = true;
		SetAimMode(false);
		_charging = false;
		_waitingForProjectile = false;

		_networkStatusLabel.Text = winnerName != "Sem vencedor" ? $"{winnerName} venceu a partida!" : "Partida encerrada";
		ShowMatchOverlay($"{winnerName} WINNER\nReiniciando em 5");
		StartRestartCountdown(winnerName);

		BroadcastNetworkState();

		return true;
	}

	private void ShowNewDeathPrompts()
	{
		foreach (var mage in _mages)
		{
			if (mage.IsAlive || _deathPromptsShown.Contains(mage))
				continue;

			_deathPromptsShown.Add(mage);
			ShowTemporaryMatchMessage($"{mage.DisplayName} morreu", 2.1);
			GameDebugLog.Info("MATCH", $"Death prompt mage={mage.DisplayName}/{mage.Class}");
		}
	}

	private void ShowTemporaryMatchMessage(string text, double seconds)
	{
		if (_matchOver)
			return;

		ShowMatchOverlay(text);
		GetTree().CreateTimer(seconds).Timeout += () =>
		{
			if (!_matchOver && _matchOverlay != null)
				_matchOverlay.Visible = false;
		};
	}

	private void ShowMatchOverlay(string text)
	{
		if (_matchOverlay == null || _matchOverlayLabel == null)
			return;

		_matchOverlayLabel.Text = text;
		_matchOverlay.Visible = true;
	}

	private void StartRestartCountdown(string winnerName)
	{
		for (var seconds = 5; seconds >= 1; seconds--)
		{
			var captured = seconds;
			GetTree().CreateTimer(5 - seconds).Timeout += () => ShowMatchOverlay($"{winnerName} WINNER\nReiniciando em {captured}");
		}

		GetTree().CreateTimer(5.0).Timeout += RestartMatchAfterWin;
	}

	private void RestartMatchAfterWin()
	{
		if (_networkEnabled && !_isHost)
			return;

		if (_networkEnabled && _isHost)
			Rpc(nameof(ClientResetMatchPresentation));

		ResetMatchForNewRound();
	}

	private void SyncClientMatchPresentation()
	{
		ShowNewDeathPrompts();
		if (!_matchOver || _restartScheduled)
			return;

		var winnerName = TryGetMatchWinnerName(out var foundWinnerName) ? foundWinnerName : "Sem vencedor";
		_restartScheduled = true;
		ShowMatchOverlay($"{winnerName} WINNER\nReiniciando em 5");
		StartRestartCountdown(winnerName);
	}

	private bool TryGetMatchWinnerName(out string winnerName)
	{
		winnerName = "Sem vencedor";
		if (_selectedMatchMode == MatchMode.Teams)
		{
			var aliveTeams = new HashSet<int>();
			foreach (var mage in _mages)
			{
				if (mage.IsAlive)
					aliveTeams.Add(NormalizeTeam(mage.Team));
			}

			if (aliveTeams.Count > 1)
				return false;

			if (aliveTeams.Count == 1)
			{
				foreach (var team in aliveTeams)
				{
					winnerName = $"Time {team + 1}";
					return true;
				}
			}

			return true;
		}

		MageController? winner = null;
		var aliveCount = 0;
		foreach (var mage in _mages)
		{
			if (!mage.IsAlive)
				continue;

			winner = mage;
			aliveCount++;
		}

		if (aliveCount > 1)
			return false;

		winnerName = winner?.DisplayName ?? "Sem vencedor";
		return true;
	}

	private void ResetMatchForNewRound()
	{
		ClearMatchPresentationState();
		_matchOver = false;
		_restartScheduled = false;
		_waitingForProjectile = false;
		_charging = false;
		SetAimMode(false);
		_power01 = 0.0f;
		_pendingProjectilesInShot = 0;
		_remoteProjectilesInFlight = 0;
		_shotsRemainingInTurn = 0;
		_yamariRecallUsedThisTurn = false;
		_daliaMeleeUsesThisTurn = 0;
		_turnsCompletedThisRound = 0;
		_roundNumber = 1;
		_selectedWeapon = WeaponType.Spark;
		_activeProjectile = null;
		_cinematicCameraTarget = null;
		_deathPromptsShown.Clear();
		_fallingMages.Clear();
		ClearAllGreasePools();
		_namelessMarks.Clear();
		ClearAllBurns();
		ClearAllChills();
		ClearAllNamelessMarkVisuals();
		ClearAllChainRoots();
		ClearAllKaoriBinds();
		ClearAllPersistentSpears();
		ClearAllDaliaSwords();
		_lastLocalAimOffsets.Clear();
		_lastAimGhostPending = false;
		_lastAimGhostVisibleThisTurn = false;

		for (var i = 0; i < _mages.Count; i++)
		{
			var position = StartingPositionForMage(i);
			position.Y = SampleTerrainHeight(position);
			_mages[i].ApplyNetworkState(position, 100, 0, 0.0f);
		}

		SetWindForRound();
		_activeMageIndex = 0;
		StartTurn(_mages[_activeMageIndex]);
	}

	private void ClearMatchPresentationState()
	{
		if (_matchOverlay != null)
			_matchOverlay.Visible = false;
	}

	private static Vector3 StartingPositionForMage(int index)
	{
		return index switch
		{
			0 => new Vector3(-24.0f, 0.0f, 0.0f),
			1 => new Vector3(25.5f, 0.0f, -8.0f),
			2 => new Vector3(0.0f, 0.0f, -24.0f),
			_ => new Vector3(0.0f, 0.0f, 24.0f)
		};
	}

	private void UpdateCamera(float delta)
	{
		if (_camera == null || LocalMage == null)
			return;

		if (_activeProjectile != null && _activeProjectile.IsInsideTree())
		{
			UpdateProjectileCamera(delta, _activeProjectile.GlobalPosition, _activeProjectile.LinearVelocity);
			return;
		}

		if (_activeMayaRoller != null && GodotObject.IsInstanceValid(_activeMayaRoller) && _activeMayaRoller.IsInsideTree())
		{
			UpdateProjectileCamera(delta, _activeMayaRoller.GlobalPosition, _activeMayaRoller.CurrentVelocity);
			return;
		}

		if (_cinematicCameraTarget != null && _cinematicCameraTarget.IsInsideTree())
		{
			var targetVelocity = _cinematicCameraTarget switch
			{
				ScriptedMarkerProjectile marker => marker.CurrentVelocity,
				ChakramProjectile chakram => chakram.CurrentVelocity,
				_ => _cinematicCameraVelocity
			};
			if (targetVelocity.LengthSquared() > 0.01f)
				_cinematicCameraVelocity = targetVelocity;

			UpdateProjectileCamera(delta, _cinematicCameraTarget.GlobalPosition, _cinematicCameraVelocity);
			return;
		}

		if (_impactCameraTimeRemaining > 0.0f)
		{
			UpdateImpactCamera(delta);
			return;
		}

		var followMage = _networkEnabled && _activeMage != null ? _activeMage : LocalMage;
		var yaw = Mathf.DegToRad(_cameraYaw);
		var pitch = Mathf.DegToRad(_cameraPitch);
		var target = followMage.GlobalPosition + Vector3.Up * CameraHeight;
		var offset = new Vector3(
			Mathf.Sin(yaw) * Mathf.Cos(pitch),
			-Mathf.Sin(pitch),
			Mathf.Cos(yaw) * Mathf.Cos(pitch)) * CameraDistance;

		var desired = target + offset;
		_camera.GlobalPosition = _camera.GlobalPosition.Lerp(desired, 1.0f - Mathf.Exp(-12.0f * delta));
		if (_cameraReturnBlendRemaining > 0.0f)
		{
			_cameraReturnBlendRemaining = Mathf.Max(0.0f, _cameraReturnBlendRemaining - delta);
			SmoothCameraLookAt(target, delta, 14.0f);
		}
		else
		{
			_camera.LookAt(target, Vector3.Up);
		}
	}

	private void TriggerTerrainScreenShake(WeaponType weapon, ProjectileKind kind)
	{
		if (!_screenShakeEnabled)
			return;

		var strength = weapon switch
		{
			WeaponType.Spark => 0.075f,
			WeaponType.Meteor => 0.13f,
			WeaponType.Inferno => 0.17f,
			_ => 0.075f
		};
		if (kind == ProjectileKind.ScatterFragment)
			strength *= 0.45f;

		_terrainShakeRemaining = TerrainShakeDuration;
		_terrainShakeStrength = Mathf.Max(_terrainShakeStrength, strength);
	}

	private void ApplyTerrainScreenShake(float delta)
	{
		if (_camera == null || !_screenShakeEnabled || _terrainShakeRemaining <= 0.0f)
			return;

		_terrainShakeRemaining = Mathf.Max(0.0f, _terrainShakeRemaining - delta);
		var intensity = _terrainShakeStrength * (_terrainShakeRemaining / TerrainShakeDuration);
		_camera.GlobalPosition += new Vector3(
			_rng.RandfRange(-intensity, intensity),
			_rng.RandfRange(-intensity * 0.65f, intensity * 0.65f),
			_rng.RandfRange(-intensity, intensity));
		if (_terrainShakeRemaining <= 0.0f)
			_terrainShakeStrength = 0.0f;
	}

	private void UpdateProjectileCamera(float delta, Vector3 projectilePosition, Vector3 velocity)
	{
		var horizontalVelocity = new Vector3(velocity.X, 0.0f, velocity.Z);

		var backDirection = horizontalVelocity.Length() > 0.25f
			? -horizontalVelocity.Normalized()
			: -LaunchDirection(_activeMage);

		var speed01 = Mathf.Clamp(velocity.Length() / MaxPower, 0.0f, 1.0f);
		var distance = Mathf.Lerp(ProjectileCameraMinDistance, ProjectileCameraMaxDistance, speed01);
		var side = backDirection.Cross(Vector3.Up);
		var sideDirection = side.Length() > 0.01f ? side.Normalized() : Vector3.Right;
		var fromProjectileToCamera = _camera.GlobalPosition - projectilePosition;
		fromProjectileToCamera.Y = 0.0f;
		if (fromProjectileToCamera.LengthSquared() > 0.01f && fromProjectileToCamera.Dot(sideDirection) < 0.0f)
			sideDirection = -sideDirection;

		var sideOffset = sideDirection * ProjectileCameraSideOffset;
		var desired = projectilePosition + backDirection * (distance * ProjectileCameraBackDistanceScale) + sideOffset + Vector3.Up * ProjectileCameraHeight;
		var lookDirection = velocity.Length() > 0.25f ? velocity.Normalized() : -backDirection;

		_camera.GlobalPosition = _camera.GlobalPosition.Lerp(desired, 1.0f - Mathf.Exp(-7.5f * delta));
		SmoothCameraLookAt(projectilePosition + Vector3.Up * 0.35f + lookDirection * ProjectileCameraLookAhead, delta, 14.0f);
	}

	private void StartImpactCameraHold(Vector3 impactPosition)
	{
		_cinematicCameraTarget = null;
		_impactCameraPosition = impactPosition;
		_impactCameraTimeRemaining = 3.0f;
		_cameraReturnBlendRemaining = 0.0f;

		if (_camera != null)
		{
			var fromImpactToCamera = _camera.GlobalPosition - impactPosition;
			fromImpactToCamera.Y = 0.0f;
			if (fromImpactToCamera.Length() > 0.1f)
				_impactCameraBackDirection = fromImpactToCamera.Normalized();
		}
	}

	private void UpdateImpactCamera(float delta)
	{
		var wasHoldingImpact = _impactCameraTimeRemaining > 0.0f;
		_impactCameraTimeRemaining = Mathf.Max(0.0f, _impactCameraTimeRemaining - delta);
		if (wasHoldingImpact && _impactCameraTimeRemaining <= 0.0f)
			_cameraReturnBlendRemaining = 0.42f;

		var desired = _impactCameraPosition + _impactCameraBackDirection * 12.0f + Vector3.Up * 5.2f;
		_camera.GlobalPosition = _camera.GlobalPosition.Lerp(desired, 1.0f - Mathf.Exp(-6.0f * delta));
		SmoothCameraLookAt(_impactCameraPosition + Vector3.Up * 0.75f, delta, 10.0f);
	}

	private void SmoothCameraLookAt(Vector3 target, float delta, float speed)
	{
		var current = _camera.GlobalTransform;
		if (current.Origin.DistanceSquaredTo(target) < 0.0001f)
			return;

		var desired = current.LookingAt(target, Vector3.Up);
		var weight = 1.0f - Mathf.Exp(-speed * delta);
		_camera.GlobalTransform = new Transform3D(current.Basis.Slerp(desired.Basis, weight).Orthonormalized(), current.Origin);
	}

	private void UpdateMageSpriteViews()
	{
		if (_camera == null)
			return;

		foreach (var mage in _mages)
			mage.UpdateViewFromCamera(
				_camera.GlobalPosition,
				mage == LocalMage && !_aimMode ? _localViewOverride : MageController.ViewOverride.Auto,
				mage == LocalMage && !_aimMode && _localMageMovedThisFrame);

		LocalMage.SetSpriteOpacity(_aimMode && IsViewingMageBack(LocalMage) ? 0.48f : 1.0f);
	}

	private void UpdateEnemySilhouettes()
	{
		if (_camera == null || LocalMage == null)
			return;

		var space = GetWorld3D().DirectSpaceState;
		foreach (var mage in _mages)
		{
			if (mage == LocalMage || !mage.IsAlive || AreAllies(LocalMage, mage))
			{
				mage.SetOccludedSilhouette(false);
				continue;
			}

			var occluded = false;
			var bodyProbeHeights = new[] { 0.3f, 0.75f, 1.2f, 1.65f, 2.05f };
			foreach (var probeHeight in bodyProbeHeights)
			{
				var target = mage.GlobalPosition + Vector3.Up * probeHeight;
				var query = PhysicsRayQueryParameters3D.Create(_camera.GlobalPosition, target, 1);
				if (space.IntersectRay(query).Count <= 0)
					continue;

				occluded = true;
				break;
			}

			mage.SetOccludedSilhouette(occluded);
		}
	}

	private bool IsViewingMageBack(MageController mage)
	{
		if (_camera == null)
			return false;

		var toCamera = _camera.GlobalPosition - mage.GlobalPosition;
		toCamera.Y = 0.0f;
		if (toCamera.LengthSquared() < 0.001f)
			return false;

		var cameraYaw = Mathf.RadToDeg(Mathf.Atan2(toCamera.X, toCamera.Z));
		var angle = Mathf.Wrap(cameraYaw - mage.FacingYaw, -180.0f, 180.0f);
		return Mathf.Abs(angle) > 135.0f;
	}

	private void BuildArena()
	{
		if (GetNodeOrNull<StaticBody3D>("Floor") != null)
		{
			var existingFloor = GetNode<StaticBody3D>("Floor");
			existingFloor.AddToGroup("arena");
			existingFloor.AddToGroup("floor");
			existingFloor.Position = new Vector3(0.0f, -FloatingIslandDepth * 0.5f, 0.0f);
			if (existingFloor.GetNodeOrNull<MeshInstance3D>("Mesh") is { } floorMesh)
			{
				floorMesh.Visible = false;
			}
			if (existingFloor.GetNodeOrNull<CollisionShape3D>("CollisionShape3D") is { } floorCollision)
			{
				floorCollision.Shape = new CylinderShape3D { Radius = ArenaHalfSize, Height = FloatingIslandDepth };
				floorCollision.Disabled = true;
			}
			DisableBoundaryWall("NorthWall");
			DisableBoundaryWall("SouthWall");
			DisableBoundaryWall("EastWall");
			DisableBoundaryWall("WestWall");
			BuildImportedSpaceArena();
			return;
		}

		var floor = new StaticBody3D
		{
			Name = "Floor",
			Position = new Vector3(0.0f, -FloatingIslandDepth * 0.5f, 0.0f),
			CollisionLayer = 1,
			CollisionMask = 4
		};
		floor.AddToGroup("arena");
		floor.AddToGroup("floor");
		floor.AddChild(new CollisionShape3D
		{
			Name = "CollisionShape3D",
			Shape = new CylinderShape3D { Radius = ArenaHalfSize, Height = FloatingIslandDepth },
			Disabled = true
		});
		AddChild(floor);

		BuildImportedSpaceArena();
	}

	private void BuildImportedSpaceArena()
	{
		_hills.Clear();
		_platforms.Clear();
		_pitHoles.Clear();

		if (GetNodeOrNull<Node3D>("SpaceArena") == null)
		{
			var packedArena = GD.Load<PackedScene>(SpaceArenaScenePath);
			if (packedArena == null)
			{
				GameDebugLog.Warn("ARENA", $"Could not load imported arena at {SpaceArenaScenePath}");
				return;
			}

			var arena = packedArena.Instantiate<Node3D>();
			arena.Name = "SpaceArena";
			arena.Scale = new Vector3(2.0f, 1.0f, 2.0f);
			arena.Position = new Vector3(0.0f, -0.18f, 0.0f);
			DisableImportedPresentationNodes(arena);
			AddChild(arena);
			_destructibleArena = new DestructibleArena { Name = "DestructibleArena" };
			AddChild(_destructibleArena);
			HideImportedIslandTop(arena);
			_destructibleArena.CreateEllipticalGround(46.0f, 32.0f, 24, 72);
			var collisionCount = 1 + BuildImportedMeshCollisions(arena, _destructibleArena);
			GameDebugLog.Info("ARENA", $"Loaded {SpaceArenaScenePath} with scale={arena.Scale} meshCollisions={collisionCount}");
		}
	}

	private static void HideImportedIslandTop(Node node)
	{
		if (node is MeshInstance3D mesh &&
			mesh.Name.ToString().StartsWith("Arena_Rock_Main", StringComparison.OrdinalIgnoreCase) &&
			mesh.Mesh?.GetSurfaceCount() > 0)
		{
			var invisibleMaterial = new StandardMaterial3D
			{
				AlbedoColor = new Color(0.0f, 0.0f, 0.0f, 0.0f),
				Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
				ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
			};
			for (var surface = 0; surface < mesh.Mesh.GetSurfaceCount(); surface++)
				mesh.SetSurfaceOverrideMaterial(surface, invisibleMaterial);
			mesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
		}

		foreach (var child in node.GetChildren())
			HideImportedIslandTop(child);
	}

	private static void DisableImportedPresentationNodes(Node node)
	{
		if (node is Camera3D camera)
			camera.Current = false;
		else if (node is Light3D light)
			light.Visible = false;

		foreach (var child in node.GetChildren())
			DisableImportedPresentationNodes(child);
	}

	private static int BuildImportedMeshCollisions(Node node, DestructibleArena destructibleArena)
	{
		var count = 0;
		if (node is MeshInstance3D mesh && ShouldCollideWithImportedMesh(mesh.Name.ToString()))
		{
			var meshName = mesh.Name.ToString();
			mesh.CreateTrimeshCollision();
			foreach (var generatedChild in mesh.GetChildren())
			{
				if (generatedChild is not StaticBody3D body)
					continue;

				body.CollisionLayer = 1;
				body.CollisionMask = 4;
				body.AddToGroup("arena");
				if (IsImportedWalkableSurface(meshName))
					body.AddToGroup("platforms");
				else if (!meshName.StartsWith("Arena_Rock_Main", StringComparison.OrdinalIgnoreCase))
					body.AddToGroup("walls");
				foreach (var shapeChild in body.GetChildren())
				{
					if (shapeChild is CollisionShape3D collision)
					{
						destructibleArena.RegisterSurface(mesh, collision);
						break;
					}
				}
				count++;
			}
		}

		// Snapshot the children because CreateTrimeshCollision adds a child above.
		var children = node.GetChildren();
		foreach (var child in children)
		{
			if (child is StaticBody3D && node is MeshInstance3D)
				continue;
			count += BuildImportedMeshCollisions(child, destructibleArena);
		}
		return count;
	}

	private static bool IsImportedWalkableSurface(string name)
	{
		return name.StartsWith("Relief_", StringComparison.OrdinalIgnoreCase) ||
			   name.StartsWith("Ruin_Central_Dais", StringComparison.OrdinalIgnoreCase) ||
			   name.StartsWith("Ruin_Step_", StringComparison.OrdinalIgnoreCase);
	}

	private static bool ShouldCollideWithImportedMesh(string name)
	{
		return name.StartsWith("Relief_", StringComparison.OrdinalIgnoreCase) ||
			   name.StartsWith("Edge_Rock_", StringComparison.OrdinalIgnoreCase) ||
			   name.StartsWith("Ruin_", StringComparison.OrdinalIgnoreCase) ||
			   name.StartsWith("Column_", StringComparison.OrdinalIgnoreCase) ||
			   name.StartsWith("Arch_", StringComparison.OrdinalIgnoreCase);
	}

	private void DisableBoundaryWall(string name)
	{
		if (GetNodeOrNull<StaticBody3D>(name) is not { } wall)
			return;
		wall.CollisionLayer = 0;
		wall.CollisionMask = 0;
		if (wall.GetNodeOrNull<MeshInstance3D>("Mesh") is { } mesh)
			mesh.Visible = false;
	}

	private void BuildTerrainFeatures()
	{
		_hills.Clear();
		_platforms.Clear();
		_pitHoles.Clear();

		AddHillDefinition(new Vector2(-12, -9), 9.5f, 1.8f);
		AddHillDefinition(new Vector2(14, 11), 8.5f, 1.55f);
		AddHillDefinition(new Vector2(3, -22), 7.5f, 1.25f);
		AddHillDefinition(new Vector2(-27, 19), 7.0f, 1.1f);
		AddHillDefinition(new Vector2(31, -27), 6.5f, 1.4f);
		AddHillDefinition(new Vector2(-36, -20), 8.0f, 1.3f);
		AddHillDefinition(new Vector2(4, 35), 7.0f, 2.0f);

		AddPlatformDefinition(new Vector3(-8, 0.8f, 18), new Vector3(4.6f, 1.6f, 4.6f));
		AddPlatformDefinition(new Vector3(20, 1.05f, -14), new Vector3(4.4f, 2.1f, 4.4f));
		AddPlatformDefinition(new Vector3(32, 1.4f, 9), new Vector3(4.0f, 2.8f, 4.0f));
		AddPlatformDefinition(new Vector3(-30, 1.2f, -18), new Vector3(4.8f, 2.4f, 4.8f));
		AddPlatformDefinition(new Vector3(5, 0.9f, 31), new Vector3(4.4f, 1.8f, 4.4f));
		AddPlatformDefinition(new Vector3(-20, 1.5f, 32), new Vector3(3.8f, 3.0f, 3.8f));
		AddPlatformDefinition(new Vector3(34, 0.95f, -28), new Vector3(4.6f, 1.9f, 4.6f));
		AddPlatformDefinition(new Vector3(-42, 1.35f, 4), new Vector3(4.0f, 2.7f, 4.0f));

		AddPitHoleDefinition(new Vector2(0, -31), 3.3f);
		AddPitHoleDefinition(new Vector2(-18, 6), 2.8f);
		AddPitHoleDefinition(new Vector2(18, 25), 3.0f);

		if (GetNodeOrNull<Node3D>("TerrainFeatures") != null)
			return;

		var root = new Node3D { Name = "TerrainFeatures" };
		AddChild(root);

		foreach (var hill in _hills)
			CreateHillVisual(root, hill);

		foreach (var platform in _platforms)
			CreateStoneTower(root, platform);

		foreach (var pit in _pitHoles)
			CreatePitHoleVisual(root, pit);

		CreateStoneRock(root, "RockNearNpc", new Vector3(30.0f, 1.7f, -8.0f), new Vector3(2.8f, 3.4f, 7.2f), false, 0.0f);
		CreateStoneRock(root, "RockMid", new Vector3(-4.0f, 1.6f, -30.0f), new Vector3(7.8f, 3.1f, 2.8f), false, 0.0f);
		CreateStoneRock(root, "RockLeft", new Vector3(-34.0f, 1.5f, 12.0f), new Vector3(2.7f, 3.0f, 6.4f), false, 0.0f);
		CreateStoneRock(root, "FloatingRockCenter", new Vector3(5.0f, 7.2f, -5.0f), new Vector3(7.6f, 3.2f, 3.1f), true, 0.0f);
		CreateStoneRock(root, "FloatingRockRight", new Vector3(22.0f, 8.4f, 18.0f), new Vector3(3.0f, 3.5f, 7.0f), true, 0.7f);
		CreateStoneRock(root, "FloatingRockLeft", new Vector3(-24.0f, 6.8f, -18.0f), new Vector3(7.0f, 3.0f, 3.0f), true, 1.35f);

		var treePositions = new[]
		{
			new Vector2(-43.0f, 25.0f),
			new Vector2(-18.0f, -39.0f),
			new Vector2(11.0f, -42.0f),
			new Vector2(43.0f, 13.0f),
			new Vector2(29.0f, 38.0f),
			new Vector2(-43.0f, -9.0f),
			new Vector2(9.0f, 23.0f),
			new Vector2(-9.0f, 43.0f),
			new Vector2(38.0f, -12.0f)
		};
		for (var i = 0; i < treePositions.Length; i++)
			CreateArenaTree(root, $"ArenaTree{i + 1:00}", treePositions[i], 0.88f + (i % 3) * 0.12f);

		var groundRocks = new[]
		{
			(new Vector2(-15.0f, 28.0f), new Vector3(2.2f, 1.25f, 1.8f)),
			(new Vector2(15.0f, 38.0f), new Vector3(1.7f, 1.0f, 2.1f)),
			(new Vector2(43.0f, -23.0f), new Vector3(2.6f, 1.35f, 1.7f)),
			(new Vector2(-46.0f, 10.0f), new Vector3(1.8f, 1.0f, 2.4f)),
			(new Vector2(-29.0f, -36.0f), new Vector3(2.4f, 1.4f, 2.0f)),
			(new Vector2(25.0f, 3.0f), new Vector3(1.8f, 1.15f, 1.6f)),
			(new Vector2(-6.0f, 10.0f), new Vector3(1.6f, 0.9f, 1.9f)),
			(new Vector2(7.0f, -11.0f), new Vector3(2.1f, 1.2f, 1.5f)),
			(new Vector2(-37.0f, 34.0f), new Vector3(2.5f, 1.3f, 2.2f)),
			(new Vector2(36.0f, 27.0f), new Vector3(1.9f, 1.0f, 1.7f))
		};
		for (var i = 0; i < groundRocks.Length; i++)
			CreateGroundRock(root, $"GroundRock{i + 1:00}", groundRocks[i].Item1, groundRocks[i].Item2);

		CreateStoneRock(root, "FloatingRockNorth", new Vector3(-10.0f, 10.5f, -46.0f), new Vector3(3.8f, 2.2f, 3.0f), true, 0.35f);
		CreateStoneRock(root, "FloatingRockSouth", new Vector3(13.0f, 9.2f, 45.0f), new Vector3(4.2f, 2.5f, 2.8f), true, 1.0f);
		CreateStoneRock(root, "FloatingRockEast", new Vector3(46.0f, 7.8f, -2.0f), new Vector3(2.8f, 2.0f, 4.0f), true, 1.65f);
		CreateStoneRock(root, "FloatingRockWest", new Vector3(-47.0f, 8.8f, 5.0f), new Vector3(3.2f, 2.3f, 3.8f), true, 0.55f);
	}

	private void CreateArenaTree(Node3D root, string name, Vector2 center, float scale)
	{
		var groundY = SampleTerrainHeight(new Vector3(center.X, 0.0f, center.Y));
		var body = new StaticBody3D
		{
			Name = name,
			Position = new Vector3(center.X, groundY, center.Y),
			CollisionLayer = 1,
			CollisionMask = 4
		};
		body.AddToGroup("walls");
		body.AddToGroup("trees");

		var trunkMaterial = new StandardMaterial3D
		{
			AlbedoColor = new Color(0.24f, 0.105f, 0.035f),
			Roughness = 1.0f
		};
		var leafMaterial = new StandardMaterial3D
		{
			AlbedoColor = new Color(0.035f, 0.25f + scale * 0.035f, 0.055f),
			Roughness = 0.96f
		};
		body.AddChild(new MeshInstance3D
		{
			Name = "Trunk",
			Position = Vector3.Up * (1.35f * scale),
			Mesh = new CylinderMesh
			{
				BottomRadius = 0.34f * scale,
				TopRadius = 0.24f * scale,
				Height = 2.7f * scale,
				RadialSegments = 8
			},
			MaterialOverride = trunkMaterial
		});
		body.AddChild(new CollisionShape3D
		{
			Position = Vector3.Up * (1.25f * scale),
			Shape = new CylinderShape3D { Radius = 0.36f * scale, Height = 2.5f * scale }
		});

		var crownCenters = new[]
		{
			new Vector3(0.0f, 3.35f, 0.0f),
			new Vector3(-0.62f, 3.08f, 0.18f),
			new Vector3(0.58f, 3.16f, -0.22f),
			new Vector3(0.08f, 3.75f, 0.12f)
		};
		foreach (var crownCenter in crownCenters)
		{
			body.AddChild(new MeshInstance3D
			{
				Position = crownCenter * scale,
				Scale = new Vector3(1.25f, 0.92f, 1.12f) * scale,
				Mesh = new SphereMesh { Radius = 1.0f, Height = 2.0f, RadialSegments = 9, Rings = 5 },
				MaterialOverride = leafMaterial
			});
		}

		root.AddChild(body);
	}

	private void CreateGroundRock(Node3D root, string name, Vector2 center, Vector3 size)
	{
		var groundY = SampleTerrainHeight(new Vector3(center.X, 0.0f, center.Y));
		var rockCenter = new Vector3(center.X, groundY + size.Y * 0.42f, center.Y);
		CreateStoneRock(root, name, rockCenter, size, false, 0.0f);
	}

	private void CreateStoneTower(Node3D root, PlatformDef platform)
	{
		var radius = Mathf.Min(platform.Size.X, platform.Size.Z) * 0.5f;
		var body = new StaticBody3D
		{
			Name = $"StoneTower{platform.Center.X:0}_{platform.Center.Z:0}",
			Position = platform.Center,
			CollisionLayer = 1,
			CollisionMask = 4
		};
		body.AddToGroup("arena");
		body.AddToGroup("platforms");
		body.AddChild(new MeshInstance3D
		{
			Mesh = new CylinderMesh
			{
				BottomRadius = radius * 1.03f,
				TopRadius = radius * 0.88f,
				Height = platform.Size.Y,
				RadialSegments = 12
			},
			MaterialOverride = CreateStoneMaterial()
		});
		body.AddChild(new MeshInstance3D
		{
			Name = "TopCrown",
			Position = Vector3.Up * (platform.Size.Y * 0.5f - 0.1f),
			Mesh = new CylinderMesh
			{
				BottomRadius = radius * 0.96f,
				TopRadius = radius,
				Height = 0.22f,
				RadialSegments = 12
			},
			MaterialOverride = CreateStoneMaterial(true)
		});
		body.AddChild(new CollisionShape3D
		{
			Shape = new CylinderShape3D { Radius = radius * 0.9f, Height = platform.Size.Y }
		});
		root.AddChild(body);
	}

	private void CreateStoneRock(Node3D root, string name, Vector3 center, Vector3 size, bool levitates, float phaseDelay)
	{
		var body = new StaticBody3D
		{
			Name = name,
			Position = center,
			CollisionLayer = 1,
			CollisionMask = 4
		};
		body.AddToGroup("walls");
		body.AddToGroup(levitates ? "floating_rocks" : "rocks");

		var stoneMaterial = CreateStoneMaterial();
		var pieces = new[]
		{
			(Vector3.Zero, new Vector3(0.92f, 0.88f, 0.9f), new Vector3(8.0f, 13.0f, -6.0f)),
			(new Vector3(size.X * 0.18f, size.Y * 0.12f, -size.Z * 0.12f), new Vector3(0.62f, 0.72f, 0.66f), new Vector3(-12.0f, 4.0f, 19.0f)),
			(new Vector3(-size.X * 0.2f, -size.Y * 0.08f, size.Z * 0.16f), new Vector3(0.56f, 0.6f, 0.58f), new Vector3(16.0f, -7.0f, 8.0f))
		};
		foreach (var piece in pieces)
		{
			body.AddChild(new MeshInstance3D
			{
				Position = piece.Item1,
				RotationDegrees = piece.Item3,
				Scale = new Vector3(
					size.X * 0.5f * piece.Item2.X,
					size.Y * 0.5f * piece.Item2.Y,
					size.Z * 0.5f * piece.Item2.Z),
				Mesh = new SphereMesh { Radius = 1.0f, Height = 2.0f, RadialSegments = 10, Rings = 6 },
				MaterialOverride = stoneMaterial
			});
		}
		body.AddChild(new CollisionShape3D
		{
			Shape = new BoxShape3D { Size = size * new Vector3(0.72f, 0.78f, 0.72f) }
		});
		root.AddChild(body);

		if (!levitates)
			return;

		var baseY = center.Y;
		var swayDuration = 1.7f + phaseDelay * 0.24f;
		var tween = body.CreateTween().SetLoops();
		tween.TweenProperty(body, "position:y", baseY + 0.34f, swayDuration)
			.SetTrans(Tween.TransitionType.Sine)
			.SetEase(Tween.EaseType.InOut);
		tween.TweenProperty(body, "position:y", baseY - 0.25f, swayDuration)
			.SetTrans(Tween.TransitionType.Sine)
			.SetEase(Tween.EaseType.InOut);
	}

	private static StandardMaterial3D CreateStoneMaterial(bool lighter = false)
	{
		return new StandardMaterial3D
		{
			AlbedoColor = lighter ? new Color(0.42f, 0.43f, 0.4f) : new Color(0.29f, 0.3f, 0.28f),
			Roughness = 0.96f
		};
	}

	private void AddHillDefinition(Vector2 center, float radius, float height)
	{
		_hills.Add(new HillDef(center, radius, height));
	}

	private void AddPlatformDefinition(Vector3 center, Vector3 size)
	{
		_platforms.Add(new PlatformDef(center, size));
	}

	private void AddPitHoleDefinition(Vector2 center, float radius)
	{
		_pitHoles.Add(new PitHoleDef(center, radius));
	}

	private void CreatePitHoleVisual(Node3D root, PitHoleDef pit)
	{
		var ringMaterial = new StandardMaterial3D { AlbedoColor = new Color(0.07f, 0.055f, 0.045f), Roughness = 0.95f };
		var wallMaterial = new StandardMaterial3D
		{
			AlbedoColor = new Color(0.19f, 0.095f, 0.035f),
			Roughness = 1.0f,
			CullMode = BaseMaterial3D.CullModeEnum.Disabled
		};

		var marker = new Node3D
		{
			Name = $"PitHole{pit.Center.X:0}_{pit.Center.Y:0}",
			Position = new Vector3(pit.Center.X, 0.012f, pit.Center.Y)
		};
		root.AddChild(marker);

		marker.AddChild(new MeshInstance3D
		{
			Name = "PitInnerWall",
			Position = new Vector3(0.0f, -FloatingIslandDepth * 0.5f, 0.0f),
			Mesh = new CylinderMesh
			{
				TopRadius = pit.Radius * 0.98f,
				BottomRadius = pit.Radius * 0.82f,
				Height = FloatingIslandDepth,
				RadialSegments = 72,
				CapTop = false,
				CapBottom = false
			},
			MaterialOverride = wallMaterial
		});
		marker.AddChild(new MeshInstance3D
		{
			Name = "PitRim",
			Mesh = new TorusMesh { InnerRadius = pit.Radius * 0.94f, OuterRadius = pit.Radius * 1.08f },
			MaterialOverride = ringMaterial
		});
	}

	private void CreateHillVisual(Node3D root, HillDef hill)
	{
		var body = new StaticBody3D
		{
			Name = $"Hill{hill.Center.X:0}_{hill.Center.Y:0}",
			Position = new Vector3(hill.Center.X, hill.Height * 0.5f, hill.Center.Y),
			CollisionLayer = 1,
			CollisionMask = 4
		};
		body.AddToGroup("arena");
		body.AddToGroup("hills");

		var mesh = new MeshInstance3D
		{
			Mesh = new CylinderMesh
			{
				BottomRadius = hill.Radius,
				TopRadius = hill.Radius * 0.32f,
				Height = hill.Height
			},
			MaterialOverride = CreatePixelGrassMaterial()
		};
		body.AddChild(mesh);
		body.AddChild(new CollisionShape3D
		{
			Shape = new CylinderShape3D { Radius = hill.Radius * 0.82f, Height = hill.Height }
		});

		root.AddChild(body);
	}

	private static ShaderMaterial CreatePixelGrassMaterial()
	{
		var shader = new Shader
		{
			Code = """
				shader_type spatial;
				render_mode diffuse_lambert, specular_disabled;

				varying vec3 world_position;
				varying vec3 world_normal;

				float grass_hash(vec2 value) {
					vec3 p3 = fract(vec3(value.xyx) * 0.1031);
					p3 += dot(p3, p3.yzx + 33.33);
					return fract((p3.x + p3.y) * p3.z);
				}

				void vertex() {
					world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
					world_normal = normalize(MODEL_NORMAL_MATRIX * NORMAL);
				}

				void fragment() {
					float pit_a = distance(world_position.xz, vec2(0.0, -31.0)) - 3.3;
					float pit_b = distance(world_position.xz, vec2(-18.0, 6.0)) - 2.8;
					float pit_c = distance(world_position.xz, vec2(18.0, 25.0)) - 3.0;
					if (min(pit_a, min(pit_b, pit_c)) < 0.0) {
						discard;
					}

					if (world_normal.y < 0.48) {
						float earth_noise = grass_hash(floor(world_position.xz * 1.35 + world_position.yy * 0.7));
						ALBEDO = mix(vec3(0.12, 0.052, 0.018), vec3(0.28, 0.13, 0.045), earth_noise);
					} else {
						vec2 broad_cell = floor(world_position.xz * 0.42);
						float broad = grass_hash(broad_cell);

						vec2 pixel_cell = floor(world_position.xz * vec2(6.2, 4.4));
						float pixel = grass_hash(pixel_cell);
						float accent = grass_hash(pixel_cell + vec2(17.0, 43.0));

						vec3 dark_grass = vec3(0.025, 0.115, 0.032);
						vec3 base_grass = vec3(0.045, 0.205, 0.052);
						vec3 mid_grass = vec3(0.075, 0.31, 0.065);
						vec3 light_grass = vec3(0.14, 0.43, 0.075);

						vec3 color = mix(dark_grass, base_grass, 0.48 + broad * 0.38);
						if (pixel > 0.72) {
							color = mix(color, mid_grass, 0.58);
						}
						if (pixel > 0.91 && accent > 0.45) {
							color = mix(color, light_grass, 0.62);
						}

						ALBEDO = color;
					}
					ROUGHNESS = 1.0;
				}
				"""
		};
		return new ShaderMaterial { Shader = shader };
	}

	private float SampleTerrainHeight(Vector3 position)
	{
		return SampleTerrainHeight(position, false);
	}

	private float SampleTerrainHeight(Vector3 position, bool sampleHighestSurface)
	{
		var hasDestructibleGround = TrySampleDestructibleGroundHeight(position, out var destructibleGroundHeight);
		if (TrySampleImportedArenaHeight(position, out var importedHeight, sampleHighestSurface))
			return hasDestructibleGround ? Mathf.Max(importedHeight, destructibleGroundHeight) : importedHeight;
		if (hasDestructibleGround)
			return destructibleGroundHeight;
		if (IsInsideDestructibleGroundBounds(position))
			return DestroyedTerrainVoidY;

		var height = 0.0f;
		var xz = new Vector2(position.X, position.Z);

		foreach (var hill in _hills)
		{
			var distance = xz.DistanceTo(hill.Center);
			if (distance > hill.Radius)
				continue;

			height = Mathf.Max(height, HillSurfaceHeight(hill, distance));
		}

		foreach (var platform in _platforms)
		{
			if (platform.ContainsXZ(position) && position.Y >= platform.TopY - 0.35f)
				height = Mathf.Max(height, platform.TopY);
		}

		return height;
	}

	private float SampleTeleportLandingHeight(Vector3 position)
	{
		var hasDestructibleGround = TrySampleDestructibleGroundHeight(position, out var destructibleGroundHeight);
		if (TrySampleImportedArenaHeight(position, out var importedHeight, true))
			return hasDestructibleGround ? Mathf.Max(importedHeight, destructibleGroundHeight) : importedHeight;
		if (hasDestructibleGround)
			return destructibleGroundHeight;
		if (IsInsideDestructibleGroundBounds(position))
			return DestroyedTerrainVoidY;

		var height = 0.0f;
		var xz = new Vector2(position.X, position.Z);

		foreach (var hill in _hills)
		{
			var distance = xz.DistanceTo(hill.Center);
			if (distance > hill.Radius)
				continue;

			height = Mathf.Max(height, HillSurfaceHeight(hill, distance));
		}

		foreach (var platform in _platforms)
		{
			if (platform.ContainsXZ(position))
				height = Mathf.Max(height, platform.TopY);
		}

		return height;
	}

	private bool TrySampleDestructibleGroundHeight(Vector3 position, out float height)
	{
		height = 0.0f;
		if (_destructibleArena == null || !IsInstanceValid(_destructibleArena))
			_destructibleArena = GetNodeOrNull<DestructibleArena>("DestructibleArena")!;
		return _destructibleArena != null && _destructibleArena.TrySampleGroundHeight(position, out height);
	}

	private bool IsInsideDestructibleGroundBounds(Vector3 position)
	{
		if (_destructibleArena == null || !IsInstanceValid(_destructibleArena))
			_destructibleArena = GetNodeOrNull<DestructibleArena>("DestructibleArena")!;
		return _destructibleArena != null && _destructibleArena.IsInsideGroundBounds(position);
	}

	private bool TrySampleImportedArenaHeight(
		Vector3 position,
		out float height,
		bool sampleHighestSurface = false,
		bool walkableOnly = false)
	{
		height = 0.0f;
		if (GetNodeOrNull<Node3D>("SpaceArena") == null || !IsInsideTree())
			return false;

		var rayStartY = sampleHighestSurface
			? 32.0f
			: position.Y + TerrainProbeHeight;
		var rayStart = new Vector3(position.X, rayStartY, position.Z);
		var rayEnd = new Vector3(position.X, -14.0f, position.Z);
		var excluded = new Godot.Collections.Array<Rid>();
		for (var attempt = 0; attempt < 24; attempt++)
		{
			var query = PhysicsRayQueryParameters3D.Create(rayStart, rayEnd, 1);
			query.CollideWithAreas = false;
			query.CollideWithBodies = true;
			query.Exclude = excluded;
			var hit = GetWorld3D().DirectSpaceState.IntersectRay(query);
			if (!hit.TryGetValue("position", out var hitPosition))
				return false;

			var collider = hit.TryGetValue("collider", out var colliderVariant)
				? colliderVariant.AsGodotObject() as Node
				: null;
			if (collider?.Name.ToString().Equals("DestructibleGroundBody", StringComparison.OrdinalIgnoreCase) == true)
			{
				if (collider is not CollisionObject3D destructibleGroundBody)
					return false;
				excluded.Add(destructibleGroundBody.GetRid());
				continue;
			}
			if ((!walkableOnly && sampleHighestSurface) || IsWalkableHeightCollider(collider))
			{
				height = hitPosition.AsVector3().Y;
				return true;
			}

			if (collider is not CollisionObject3D collisionObject)
				return false;
			excluded.Add(collisionObject.GetRid());
		}

		return false;
	}

	private static bool IsWalkableHeightCollider(Node? collider)
	{
		return collider != null &&
			(collider.IsInGroup("floor") ||
			 collider.IsInGroup("platforms") ||
			 collider.IsInGroup("hills"));
	}

	private static float HillSurfaceHeight(HillDef hill, float distanceFromCenter)
	{
		var topRadius = hill.Radius * 0.32f;
		if (distanceFromCenter <= topRadius)
			return hill.Height;

		var slopeWidth = Mathf.Max(0.001f, hill.Radius - topRadius);
		return hill.Height * Mathf.Clamp((hill.Radius - distanceFromCenter) / slopeWidth, 0.0f, 1.0f);
	}

	private Vector3 ClampTeleportTargetForMage(MageController mage, Vector3 requestedTarget)
	{
		var origin = mage.GlobalPosition;
		var target = ClampToArena(requestedTarget);
		var horizontalOffset = new Vector3(target.X - origin.X, 0.0f, target.Z - origin.Z);
		if (horizontalOffset.Length() > TeleportRange)
		{
			horizontalOffset = horizontalOffset.Normalized() * TeleportRange;
			target.X = origin.X + horizontalOffset.X;
			target.Z = origin.Z + horizontalOffset.Z;
		}

		target.Y = SampleTeleportLandingHeight(target);
		return target;
	}

	private void BuildFloorGrid()
	{
		if (GetNodeOrNull<Node3D>("FloorGrid") != null)
			return;

		var grid = new Node3D { Name = "FloorGrid" };
		AddChild(grid);

		var material = new StandardMaterial3D
		{
			AlbedoColor = new Color(0.48f, 0.66f, 0.5f, 0.055f),
			ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
			Transparency = BaseMaterial3D.TransparencyEnum.Alpha
		};

		for (var i = -50; i <= 50; i += 10)
		{
			var xLine = new MeshInstance3D
			{
				Name = $"GridX{i}",
				Position = new Vector3(i, 0.012f, 0),
				Mesh = new BoxMesh { Size = new Vector3(0.045f, 0.018f, ArenaHalfSize * 2.0f) },
				MaterialOverride = material
			};
			grid.AddChild(xLine);

			var zLine = new MeshInstance3D
			{
				Name = $"GridZ{i}",
				Position = new Vector3(0, 0.014f, i),
				Mesh = new BoxMesh { Size = new Vector3(ArenaHalfSize * 2.0f, 0.018f, 0.045f) },
				MaterialOverride = material
			};
			grid.AddChild(zLine);
		}
	}

	private void BuildGrassBlocks(Node3D root)
	{
		if (root.GetNodeOrNull<MultiMeshInstance3D>("GrassBlocks") != null)
			return;

		const float spacing = 0.48f;
		const int extent = 122;
		var instanceCount = 0;
		for (var gx = -extent; gx <= extent; gx++)
		{
			for (var gz = -extent; gz <= extent; gz++)
			{
				if (GrassHash01(gx, gz, 0) < 0.52f)
					continue;
				var x = gx * spacing + (GrassHash01(gx, gz, 1) - 0.5f) * 0.2f;
				var z = gz * spacing + (GrassHash01(gx, gz, 2) - 0.5f) * 0.2f;
				if (CanPlaceGrassBlock(x, z))
					instanceCount++;
			}
		}

		var material = new StandardMaterial3D
		{
			AlbedoColor = Colors.White,
			VertexColorUseAsAlbedo = true,
			Roughness = 0.96f
		};
		var multiMesh = new MultiMesh
		{
			TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
			UseColors = true,
			Mesh = new BoxMesh
			{
				Size = new Vector3(1.0f, 0.007f, 1.0f),
				Material = material
			},
			InstanceCount = instanceCount
		};

		var index = 0;
		for (var gx = -extent; gx <= extent; gx++)
		{
			for (var gz = -extent; gz <= extent; gz++)
			{
				if (GrassHash01(gx, gz, 0) < 0.52f)
					continue;

				var x = gx * spacing + (GrassHash01(gx, gz, 1) - 0.5f) * 0.2f;
				var z = gz * spacing + (GrassHash01(gx, gz, 2) - 0.5f) * 0.2f;
				if (!CanPlaceGrassBlock(x, z))
					continue;

				var width = Mathf.Lerp(0.055f, 0.16f, GrassHash01(gx, gz, 3));
				var length = Mathf.Lerp(0.1f, 0.38f, GrassHash01(gx, gz, 4));
				var yaw = GrassHash01(gx, gz, 5) > 0.5f ? 0.0f : Mathf.Pi * 0.5f;
				yaw += (GrassHash01(gx, gz, 6) - 0.5f) * 0.24f;
				var position = new Vector3(x, 0.0f, z);
				position.Y = SampleTeleportLandingHeight(position) + 0.0035f;
				var basis = new Basis(Vector3.Up, yaw).Scaled(new Vector3(width, 1.0f, length));
				multiMesh.SetInstanceTransform(index, new Transform3D(basis, position));
				multiMesh.SetInstanceColor(index, GrassBlockColor(GrassHash01(gx, gz, 7)));
				index++;
			}
		}

		var grass = new MultiMeshInstance3D
		{
			Name = "GrassBlocks",
			Multimesh = multiMesh,
			CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
		};
		root.AddChild(grass);
	}

	private bool CanPlaceGrassBlock(float x, float z)
	{
		if (Mathf.Abs(x) >= ArenaHalfSize - 1.0f || Mathf.Abs(z) >= ArenaHalfSize - 1.0f)
			return false;
		var point = new Vector2(x, z);
		foreach (var pit in _pitHoles)
		{
			if (point.DistanceTo(pit.Center) <= pit.Radius * 1.12f)
				return false;
		}
		return true;
	}

	private static Color GrassBlockColor(float value)
	{
		if (value < 0.16f)
			return new Color(0.025f, 0.13f, 0.025f);
		if (value < 0.46f)
			return new Color(0.035f, 0.18f, 0.03f);
		if (value < 0.76f)
			return new Color(0.05f, 0.23f, 0.035f);
		if (value < 0.94f)
			return new Color(0.075f, 0.28f, 0.04f);
		return new Color(0.13f, 0.34f, 0.045f);
	}

	private static float GrassHash01(int x, int z, int salt)
	{
		unchecked
		{
			var hash = (uint)(x * 73856093) ^ (uint)(z * 19349663) ^ (uint)(salt * 83492791);
			hash ^= hash >> 13;
			hash *= 1274126177u;
			hash ^= hash >> 16;
			return (hash & 0x00ffffffu) / 16777215.0f;
		}
	}

	private StaticBody3D StaticBox(string name, Vector3 position, Vector3 size, Color color)
	{
		var body = new StaticBody3D { Name = name, Position = position, CollisionLayer = 1, CollisionMask = 4 };
		var mesh = new MeshInstance3D
		{
			Mesh = new BoxMesh { Size = size },
			MaterialOverride = new StandardMaterial3D { AlbedoColor = color, Roughness = 0.85f }
		};
		var shape = new CollisionShape3D { Shape = new BoxShape3D { Size = size } };
		body.AddChild(mesh);
		body.AddChild(shape);
		AddChild(body);
		return body;
	}

	private void BuildCameraAndLighting()
	{
		_camera = GetNodeOrNull<Camera3D>("Camera") ?? new Camera3D
		{
			Name = "Camera",
			Position = new Vector3(0, 4.0f, 6.5f),
			Current = true,
			Fov = 58
		};

		_camera.Current = true;
		_camera.Fov = 58;

		if (_camera.GetParent() == null)
			AddChild(_camera);

		var sun = GetNodeOrNull<DirectionalLight3D>("Sun");
		if (sun == null)
		{
			sun = new DirectionalLight3D { Name = "Sun" };
			AddChild(sun);
		}
		sun.RotationDegrees = new Vector3(-58.0f, 34.0f, -8.0f);
		sun.LightEnergy = 1.8f;
		sun.LightColor = new Color(0.68f, 0.82f, 1.0f);
		sun.ShadowEnabled = true;
		sun.DirectionalShadowMaxDistance = 90.0f;

		var celestialFill = GetNodeOrNull<DirectionalLight3D>("CelestialFill");
		if (celestialFill == null)
		{
			celestialFill = new DirectionalLight3D { Name = "CelestialFill" };
			AddChild(celestialFill);
		}
		celestialFill.RotationDegrees = new Vector3(38.0f, -118.0f, 12.0f);
		celestialFill.LightEnergy = 0.24f;
		celestialFill.LightColor = new Color(0.5f, 0.2f, 0.82f);
		celestialFill.ShadowEnabled = false;

		var arenaGleam = GetNodeOrNull<OmniLight3D>("ArenaGleam");
		if (arenaGleam == null)
		{
			arenaGleam = new OmniLight3D { Name = "ArenaGleam" };
			AddChild(arenaGleam);
		}
		arenaGleam.Position = new Vector3(8.0f, 14.0f, 5.0f);
		arenaGleam.LightEnergy = 3.2f;
		arenaGleam.LightColor = new Color(0.62f, 0.86f, 1.0f);
		arenaGleam.LightSpecular = 1.6f;
		arenaGleam.OmniRange = 52.0f;
		arenaGleam.OmniAttenuation = 0.72f;
		arenaGleam.ShadowEnabled = false;

		var worldEnvironment = GetNodeOrNull<WorldEnvironment>("WorldEnvironment");
		if (worldEnvironment == null)
		{
			worldEnvironment = new WorldEnvironment { Name = "WorldEnvironment" };
			AddChild(worldEnvironment);
		}
		var environment = worldEnvironment.Environment ??= new Godot.Environment();
		var panorama = ResourceLoader.Exists(SpaceSkyPanoramaPath)
			? GD.Load<Texture2D>(SpaceSkyPanoramaPath)
			: null;
		if (panorama != null)
		{
			environment.Sky = new Sky
			{
				RadianceSize = Sky.RadianceSizeEnum.Size512,
				SkyMaterial = new PanoramaSkyMaterial
				{
					Panorama = panorama,
					Filter = true,
					EnergyMultiplier = 0.88f
				}
			};
			environment.BackgroundMode = Godot.Environment.BGMode.Sky;
			environment.AmbientLightSource = Godot.Environment.AmbientSource.Sky;
		}
		else
		{
			environment.BackgroundMode = Godot.Environment.BGMode.Color;
			environment.BackgroundColor = new Color(0.004f, 0.006f, 0.025f);
			environment.AmbientLightSource = Godot.Environment.AmbientSource.Color;
		}

		environment.BackgroundEnergyMultiplier = 0.9f;
		environment.AmbientLightColor = new Color(0.31f, 0.4f, 0.62f);
		environment.AmbientLightEnergy = 0.48f;
		environment.GlowEnabled = true;
		environment.GlowNormalized = true;
		environment.GlowIntensity = 0.86f;
		environment.GlowStrength = 1.12f;
		environment.GlowBloom = 0.08f;
		environment.TonemapMode = Godot.Environment.ToneMapper.Filmic;
		environment.TonemapExposure = 1.08f;
		environment.TonemapWhite = 2.2f;
	}

	private void BuildMages()
	{
		_player = GetNodeOrNull<MageController>("PlayerMage") ?? new MageController { Name = "PlayerMage", Position = new Vector3(-18.0f, 0.0f, 0.0f) };
		var mage2 = GetNodeOrNull<MageController>("NpcMage") ?? new MageController { Name = "NpcMage", Position = new Vector3(18.0f, 0.0f, 0.0f) };
		var mage3 = GetNodeOrNull<MageController>("Mage3") ?? new MageController { Name = "Mage3", Position = new Vector3(0.0f, 0.0f, -18.0f) };
		var mage4 = GetNodeOrNull<MageController>("Mage4") ?? new MageController { Name = "Mage4", Position = new Vector3(0.0f, 0.0f, 18.0f) };

		_player.Position = new Vector3(-18.0f, 0.0f, 0.0f);
		mage2.Position = new Vector3(18.0f, 0.0f, 0.0f);
		mage3.Position = new Vector3(0.0f, 0.0f, -18.0f);
		mage4.Position = new Vector3(0.0f, 0.0f, 18.0f);

		_player.Team = 0;
		_player.IsPlayerControlled = true;
		_player.DisplayName = "Jogador 1";

		mage2.Team = 1;
		mage2.IsPlayerControlled = false;
		mage2.DisplayName = "Jogador 2";

		mage3.Team = 2;
		mage3.IsPlayerControlled = false;
		mage3.DisplayName = "Jogador 3";

		mage4.Team = 3;
		mage4.IsPlayerControlled = false;
		mage4.DisplayName = "Jogador 4";

		_mages.Clear();
		_mages.Add(_player);
		_mages.Add(mage2);
		_mages.Add(mage3);
		_mages.Add(mage4);
		_availableMages.Clear();
		_availableMages.AddRange(_mages);

		foreach (var mage in _mages)
		{
			if (mage.GetParent() == null)
				AddChild(mage);

			var position = mage.GlobalPosition;
			position.Y = SampleTerrainHeight(position);
			mage.GlobalPosition = position;
			mage.RefreshPresentation();
		}
	}

	private void BuildUi()
	{
		var canvas = new CanvasLayer { Name = "Hud" };
		AddChild(canvas);

		BuildCharacterSelectMenu(canvas);
		BuildMainMenu(canvas);
		BuildSettingsMenu(canvas);
		BuildGameHud(canvas);
		BuildMatchOverlay(canvas);
		BuildDeveloperConsole(canvas);
	}

	private void BuildDeveloperConsole(CanvasLayer canvas)
	{
		_developerConsole = new PanelContainer
		{
			Name = "DeveloperConsole",
			Visible = false,
			MouseFilter = Control.MouseFilterEnum.Stop,
			AnchorLeft = 0.0f,
			AnchorRight = 0.0f,
			AnchorTop = 0.0f,
			AnchorBottom = 0.0f,
			OffsetLeft = 18.0f,
			OffsetRight = 738.0f,
			OffsetTop = 18.0f,
			OffsetBottom = 330.0f
		};
		_developerConsole.AddThemeStyleboxOverride("panel", new StyleBoxFlat
		{
			BgColor = new Color(0.012f, 0.016f, 0.03f, 0.96f),
			BorderColor = new Color(0.1f, 0.85f, 0.95f, 0.9f),
			BorderWidthLeft = 2,
			BorderWidthTop = 2,
			BorderWidthRight = 2,
			BorderWidthBottom = 2,
			CornerRadiusTopLeft = 7,
			CornerRadiusTopRight = 7,
			CornerRadiusBottomLeft = 7,
			CornerRadiusBottomRight = 7
		});
		canvas.AddChild(_developerConsole);

		var margin = new MarginContainer();
		margin.AddThemeConstantOverride("margin_left", 16);
		margin.AddThemeConstantOverride("margin_top", 12);
		margin.AddThemeConstantOverride("margin_right", 16);
		margin.AddThemeConstantOverride("margin_bottom", 14);
		_developerConsole.AddChild(margin);

		var content = new VBoxContainer();
		content.AddThemeConstantOverride("separation", 8);
		margin.AddChild(content);

		var title = new Label
		{
			Text = "CONSOLE DE DESENVOLVEDOR  •  ' para fechar",
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		title.AddThemeFontSizeOverride("font_size", 18);
		title.AddThemeColorOverride("font_color", new Color(0.25f, 0.95f, 1.0f));
		content.AddChild(title);

		_developerConsoleOutput = new RichTextLabel
		{
			Name = "Output",
			FitContent = false,
			ScrollActive = true,
			ScrollFollowing = true,
			CustomMinimumSize = new Vector2(0.0f, 205.0f),
			MouseFilter = Control.MouseFilterEnum.Stop
		};
		_developerConsoleOutput.AddThemeFontSizeOverride("normal_font_size", 16);
		content.AddChild(_developerConsoleOutput);

		_developerConsoleInput = new LineEdit
		{
			Name = "CommandInput",
			PlaceholderText = "Digite um comando (help para listar)",
			ClearButtonEnabled = true,
			CustomMinimumSize = new Vector2(0.0f, 38.0f)
		};
		_developerConsoleInput.TextSubmitted += ExecuteDeveloperCommand;
		content.AddChild(_developerConsoleInput);

		WriteDeveloperConsole("Console pronto. Digite help para ver os comandos.");
	}

	private static bool IsDeveloperConsoleToggleKey(InputEventKey key)
	{
		return key.Keycode == Key.Apostrophe ||
			   key.PhysicalKeycode == Key.Apostrophe ||
			   key.Unicode == '\'';
	}

	private void ToggleDeveloperConsole()
	{
		SetDeveloperConsoleVisible(_developerConsole?.Visible != true);
	}

	private void SetDeveloperConsoleVisible(bool visible)
	{
		if (_developerConsole == null)
			return;

		if (visible)
		{
			_mouseModeBeforeConsole = Input.MouseMode;
			_developerConsole.Visible = true;
			Input.MouseMode = Input.MouseModeEnum.Visible;
			_developerConsoleInput.GrabFocus();
			_developerConsoleInput.CaretColumn = _developerConsoleInput.Text.Length;
			return;
		}

		_developerConsole.Visible = false;
		_developerConsoleInput.ReleaseFocus();
		Input.MouseMode = _freeCamera ? Input.MouseModeEnum.Captured : _mouseModeBeforeConsole;
	}

	private void ExecuteDeveloperCommand(string rawCommand)
	{
		var command = rawCommand.Trim();
		_developerConsoleInput.Clear();
		if (command.Length == 0)
		{
			_developerConsoleInput.GrabFocus();
			return;
		}

		WriteDeveloperConsole($"> {command}");
		var parts = command.Split(' ', StringSplitOptions.RemoveEmptyEntries);
		var commandName = parts[0].ToLowerInvariant();

		switch (commandName)
		{
			case "free_walk":
				if (parts.Length == 1)
				{
					_freeWalk = !_freeWalk;
				}
				else if (parts[1].Equals("on", StringComparison.OrdinalIgnoreCase))
				{
					_freeWalk = true;
				}
				else if (parts[1].Equals("off", StringComparison.OrdinalIgnoreCase))
				{
					_freeWalk = false;
				}
				else
				{
					WriteDeveloperConsole("Uso: free_walk [on|off]");
					break;
				}

				WriteDeveloperConsole($"free_walk: {(_freeWalk ? "ON — movimento não será gasto." : "OFF — limite de movimento restaurado.")}");
				break;

			case "free_camera":
				if (parts.Length == 1)
				{
					SetFreeCameraEnabled(!_freeCamera);
				}
				else if (parts[1].Equals("on", StringComparison.OrdinalIgnoreCase))
				{
					SetFreeCameraEnabled(true);
				}
				else if (parts[1].Equals("off", StringComparison.OrdinalIgnoreCase))
				{
					SetFreeCameraEnabled(false);
				}
				else
				{
					WriteDeveloperConsole("Uso: free_camera [on|off]");
					break;
				}

				WriteDeveloperConsole($"free_camera: {(_freeCamera ? "ON — WASD move, Espaço/E sobe, Q/Ctrl desce, Shift acelera." : "OFF — câmera voltou ao personagem.")}");
				break;

			case "help":
				WriteDeveloperConsole("Comandos disponíveis:");
				WriteDeveloperConsole("  free_walk       alterna movimento gratuito");
				WriteDeveloperConsole("  free_walk on    ativa movimento gratuito");
				WriteDeveloperConsole("  free_walk off   desativa movimento gratuito");
				WriteDeveloperConsole("  free_camera     alterna câmera livre de teste");
				WriteDeveloperConsole("  free_camera on  ativa câmera livre (WASD, Espaço/E, Q/Ctrl, Shift)");
				WriteDeveloperConsole("  free_camera off volta a câmera ao personagem");
				WriteDeveloperConsole("  clear           limpa o console");
				break;

			case "clear":
				_developerConsoleOutput.Clear();
				break;

			default:
				WriteDeveloperConsole($"Comando desconhecido: {commandName}. Digite help.");
				break;
		}

		_developerConsoleInput.GrabFocus();
	}

	private void WriteDeveloperConsole(string message)
	{
		if (_developerConsoleOutput == null)
			return;

		_developerConsoleOutput.AppendText(message + "\n");
	}

	private void BuildCharacterSelectMenu(CanvasLayer canvas)
	{
		_characterSelectMenu = new Control
		{
			Name = "CharacterSelect",
			Visible = false,
			AnchorLeft = 0.0f,
			AnchorRight = 1.0f,
			AnchorTop = 0.0f,
			AnchorBottom = 1.0f
		};
		canvas.AddChild(_characterSelectMenu);

		var backdrop = new ColorRect
		{
			Color = new Color(0.015f, 0.018f, 0.024f, 0.9f),
			AnchorLeft = 0.0f,
			AnchorRight = 1.0f,
			AnchorTop = 0.0f,
			AnchorBottom = 1.0f
		};
		_characterSelectMenu.AddChild(backdrop);

		var center = new CenterContainer
		{
			AnchorLeft = 0.0f,
			AnchorRight = 1.0f,
			AnchorTop = 0.0f,
			AnchorBottom = 1.0f
		};
		_characterSelectMenu.AddChild(center);

		var panel = CreateMenuPanel(new Vector2(1480, 790));
		center.AddChild(panel);

		var margin = new MarginContainer();
		margin.AddThemeConstantOverride("margin_left", 28);
		margin.AddThemeConstantOverride("margin_top", 24);
		margin.AddThemeConstantOverride("margin_right", 28);
		margin.AddThemeConstantOverride("margin_bottom", 24);
		panel.AddChild(margin);

		var box = new VBoxContainer();
		box.AddThemeConstantOverride("separation", 16);
		margin.AddChild(box);

		var title = new Label { Text = "Escolha seu personagem" };
		title.HorizontalAlignment = HorizontalAlignment.Center;
		title.AddThemeFontSizeOverride("font_size", 30);
		box.AddChild(title);

		var teamRow = new HBoxContainer();
		teamRow.Alignment = BoxContainer.AlignmentMode.Center;
		teamRow.AddThemeConstantOverride("separation", 12);
		box.AddChild(teamRow);

		teamRow.AddChild(new Label { Text = "Time" });
		_characterTeamOption = CreateTeamOptionButton();
		_characterTeamOption.ItemSelected += index =>
		{
			_selectedTeam = NormalizeTeam((int)index);
			SyncTeamOptions();
			UpdateTeamSelectionUi();
		};
		teamRow.AddChild(_characterTeamOption);

		_characterTeamRosterLabel = new Label();
		_characterTeamRosterLabel.HorizontalAlignment = HorizontalAlignment.Center;
		_characterTeamRosterLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		_characterTeamRosterLabel.CustomMinimumSize = new Vector2(0, 58);
		box.AddChild(_characterTeamRosterLabel);

		var choices = new GridContainer { Columns = 4 };
		choices.AddThemeConstantOverride("h_separation", 16);
		choices.AddThemeConstantOverride("v_separation", 16);
		box.AddChild(choices);

		foreach (var definition in MageDefinitions.All)
		{
			var characterButton = CreateCharacterButton(definition.DisplayName, definition.Subtitle, definition.MenuImagePath);
			characterButton.Pressed += () => SelectMageClass(definition.Class);
			choices.AddChild(characterButton);
		}

		var backButton = new Button { Text = "Voltar", CustomMinimumSize = new Vector2(0, 38) };
		backButton.Pressed += CloseCharacterSelect;
		box.AddChild(backButton);
	}

	private static Button CreateCharacterButton(string title, string subtitle, string imagePath)
	{
		var texture = ResourceLoader.Exists(imagePath) ? GD.Load<Texture2D>(imagePath) : null;
		var button = new Button
		{
			Text = "",
			CustomMinimumSize = new Vector2(190, 270),
			ClipContents = false
		};

		var margin = new MarginContainer
		{
			MouseFilter = Control.MouseFilterEnum.Ignore,
			AnchorLeft = 0.0f,
			AnchorRight = 1.0f,
			AnchorTop = 0.0f,
			AnchorBottom = 1.0f
		};
		margin.AddThemeConstantOverride("margin_left", 12);
		margin.AddThemeConstantOverride("margin_top", 8);
		margin.AddThemeConstantOverride("margin_right", 12);
		margin.AddThemeConstantOverride("margin_bottom", 8);
		button.AddChild(margin);

		var box = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
		box.AddThemeConstantOverride("separation", 8);
		margin.AddChild(box);

		var image = new TextureRect
		{
			Texture = texture,
			MouseFilter = Control.MouseFilterEnum.Ignore,
			CustomMinimumSize = new Vector2(166, 188),
			ExpandMode = TextureRect.ExpandModeEnum.FitHeightProportional,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered
		};
		box.AddChild(image);

		var name = new Label
		{
			Text = title,
			MouseFilter = Control.MouseFilterEnum.Ignore,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center,
			AutowrapMode = TextServer.AutowrapMode.WordSmart
		};
		name.AddThemeFontSizeOverride("font_size", 18);
		box.AddChild(name);

		return button;
	}

	private static OptionButton CreateTeamOptionButton()
	{
		var option = new OptionButton { CustomMinimumSize = new Vector2(170, 34) };
		option.AddItem("Time 1");
		option.AddItem("Time 2");
		return option;
	}

	private void SyncTeamOptions()
	{
		var team = NormalizeTeam(_selectedTeam);
		if (_teamOption != null && _teamOption.Selected != team)
			_teamOption.Select(team);
		if (_characterTeamOption != null && _characterTeamOption.Selected != team)
			_characterTeamOption.Select(team);
	}

	private void UpdateTeamSelectionUi()
	{
		SyncTeamOptions();
		if (_matchModeOption != null && _matchModeOption.Selected != (int)_selectedMatchMode)
			_matchModeOption.Select((int)_selectedMatchMode);

		var teamsMode = _selectedMatchMode == MatchMode.Teams;
		if (_teamOption != null)
		{
			_teamOption.Visible = teamsMode;
			if (_teamOption.GetParent() is Control parent)
				parent.Visible = teamsMode;
		}
		if (_characterTeamOption != null)
		{
			_characterTeamOption.Visible = teamsMode;
			if (_characterTeamOption.GetParent() is Control parent)
				parent.Visible = teamsMode;
		}

		var roster = BuildTeamRosterText();
		if (_teamRosterLabel != null)
		{
			_teamRosterLabel.Visible = teamsMode;
			_teamRosterLabel.Text = roster;
		}
		if (_characterTeamRosterLabel != null)
		{
			_characterTeamRosterLabel.Visible = teamsMode;
			_characterTeamRosterLabel.Text = roster;
		}
	}

	private string BuildTeamRosterText()
	{
		if (_selectedMatchMode != MatchMode.Teams)
			return string.Empty;

		var team1 = new List<string>();
		var team2 = new List<string>();
		for (var i = 0; i < _mages.Count; i++)
		{
			var mage = _mages[i];
			var name = i == _localMageIndex || (!_gameStarted && i == 0)
				? RequestedPlayerName(i)
				: SanitizePlayerName(mage.DisplayName, $"Jogador {i + 1}");
			if (NormalizeTeam(mage.Team) == 0)
				team1.Add(name);
			else
				team2.Add(name);
		}

		return $"Time 1: {RosterLine(team1)}\nTime 2: {RosterLine(team2)}";
	}

	private static string RosterLine(List<string> names)
	{
		return names.Count == 0 ? "-" : string.Join(", ", names);
	}

	private void BuildMainMenu(CanvasLayer canvas)
	{
		_mainMenu = new Control
		{
			Name = "MainMenu",
			AnchorLeft = 0.0f,
			AnchorRight = 1.0f,
			AnchorTop = 0.0f,
			AnchorBottom = 1.0f
		};
		canvas.AddChild(_mainMenu);

		_mainMenuBackgroundFrames.Clear();
		const string staticBackgroundPath = "res://assets/backgrounds/bg1.png";
		if (ResourceLoader.Exists(staticBackgroundPath))
			_mainMenuBackgroundFrames.Add(GD.Load<Texture2D>(staticBackgroundPath));
		_mainMenuBackground = new TextureRect
		{
			Name = "AnimatedMenuBackground",
			Texture = _mainMenuBackgroundFrames.Count > 0 ? _mainMenuBackgroundFrames[0] : null,
			MouseFilter = Control.MouseFilterEnum.Ignore,
			AnchorLeft = 0.0f,
			AnchorRight = 1.0f,
			AnchorTop = 0.0f,
			AnchorBottom = 1.0f,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered
		};
		_mainMenu.AddChild(_mainMenuBackground);

		var backdrop = new ColorRect
		{
			Color = new Color(0.015f, 0.018f, 0.024f, 0.32f),
			AnchorLeft = 0.0f,
			AnchorRight = 1.0f,
			AnchorTop = 0.0f,
			AnchorBottom = 1.0f
		};
		_mainMenu.AddChild(backdrop);

		var center = new CenterContainer
		{
			AnchorLeft = 0.0f,
			AnchorRight = 1.0f,
			AnchorTop = 0.0f,
			AnchorBottom = 1.0f
		};
		_mainMenu.AddChild(center);

		var panel = CreateMenuPanel(new Vector2(560, 780));
		center.AddChild(panel);

		var margin = new MarginContainer();
		margin.AddThemeConstantOverride("margin_left", 28);
		margin.AddThemeConstantOverride("margin_top", 24);
		margin.AddThemeConstantOverride("margin_right", 28);
		margin.AddThemeConstantOverride("margin_bottom", 24);
		panel.AddChild(margin);

		var box = new VBoxContainer();
		box.AddThemeConstantOverride("separation", 14);
		margin.AddChild(box);

		var title = new Label { Text = "Spellcasters" };
		title.HorizontalAlignment = HorizontalAlignment.Center;
		title.AddThemeFontSizeOverride("font_size", 32);
		box.AddChild(title);

		box.AddChild(new Label { Text = "Modo da partida" });
		_matchModeOption = new OptionButton { CustomMinimumSize = new Vector2(0, 34) };
		_matchModeOption.AddItem("Free for all");
		_matchModeOption.AddItem("Times");
		_matchModeOption.ItemSelected += index =>
		{
			_selectedMatchMode = index == (int)MatchMode.Teams ? MatchMode.Teams : MatchMode.FreeForAll;
			ApplyTeamAssignmentsForCurrentMode(false);
			UpdateTeamSelectionUi();
		};
		box.AddChild(_matchModeOption);

		var teamRow = new HBoxContainer();
		teamRow.AddThemeConstantOverride("separation", 10);
		teamRow.AddChild(new Label { Text = "Seu time" });
		_teamOption = CreateTeamOptionButton();
		_teamOption.ItemSelected += index =>
		{
			_selectedTeam = NormalizeTeam((int)index);
			SyncTeamOptions();
			ApplyTeamAssignmentsForCurrentMode(false);
			UpdateTeamSelectionUi();
		};
		teamRow.AddChild(_teamOption);
		box.AddChild(teamRow);

		_teamRosterLabel = new Label();
		_teamRosterLabel.HorizontalAlignment = HorizontalAlignment.Center;
		_teamRosterLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		_teamRosterLabel.CustomMinimumSize = new Vector2(0, 70);
		box.AddChild(_teamRosterLabel);

		var botRow = new HBoxContainer
		{
			Alignment = BoxContainer.AlignmentMode.Center
		};
		botRow.AddThemeConstantOverride("separation", 10);
		_localBotCountLabel = new Label
		{
			Name = "LocalBotCount",
			HorizontalAlignment = HorizontalAlignment.Center,
			CustomMinimumSize = new Vector2(150, 34)
		};
		_removeLocalBotButton = new Button { Name = "RemoveLocalBot", Text = "- Remover", CustomMinimumSize = new Vector2(105, 34) };
		_addLocalBotButton = new Button { Name = "AddLocalBot", Text = "+ Adicionar bot", CustomMinimumSize = new Vector2(135, 34) };
		_removeLocalBotButton.Pressed += () =>
		{
			_localBotCount = Mathf.Max(1, _localBotCount - 1);
			UpdateLocalBotControls();
		};
		_addLocalBotButton.Pressed += () =>
		{
			_localBotCount = Mathf.Min(MaxNetworkPlayers - 1, _localBotCount + 1);
			UpdateLocalBotControls();
		};
		botRow.AddChild(_removeLocalBotButton);
		botRow.AddChild(_localBotCountLabel);
		botRow.AddChild(_addLocalBotButton);
		box.AddChild(botRow);
		UpdateLocalBotControls();

		var localButton = new Button { Name = "PlayLocal", Text = "Jogar local", CustomMinimumSize = new Vector2(0, 42) };
		localButton.Pressed += StartLocalGame;
		box.AddChild(localButton);

		var multiplayerButton = new Button { Text = "Multiplayer", CustomMinimumSize = new Vector2(0, 42) };
		box.AddChild(multiplayerButton);

		var multiplayerBox = new VBoxContainer { Visible = false };
		multiplayerBox.AddThemeConstantOverride("separation", 8);
		box.AddChild(multiplayerBox);

		_networkStatusLabel = new Label { Text = "Offline local" };
		_networkStatusLabel.HorizontalAlignment = HorizontalAlignment.Center;
		_playerNameInput = new LineEdit
		{
			Text = "Jogador",
			PlaceholderText = "Nome do personagem",
			MaxLength = 18,
			CustomMinimumSize = new Vector2(0, 34)
		};
		_joinIpInput = new LineEdit
		{
			Text = "127.0.0.1",
			PlaceholderText = "IP do host",
			CustomMinimumSize = new Vector2(0, 34)
		};
		var networkBar = new HBoxContainer();
		networkBar.AddThemeConstantOverride("separation", 8);
		var hostButton = new Button { Text = "Host" };
		var joinButton = new Button { Text = "Join" };
		hostButton.Pressed += HostNetworkGame;
		joinButton.Pressed += JoinNetworkGame;
		networkBar.AddChild(hostButton);
		networkBar.AddChild(joinButton);
		multiplayerBox.AddChild(_playerNameInput);
		multiplayerBox.AddChild(_joinIpInput);
		multiplayerBox.AddChild(networkBar);
		multiplayerBox.AddChild(_networkStatusLabel);
		multiplayerButton.Pressed += () => multiplayerBox.Visible = !multiplayerBox.Visible;

		var settingsButton = new Button { Text = "Configuracoes", CustomMinimumSize = new Vector2(0, 42) };
		settingsButton.Pressed += ShowSettingsMenu;
		box.AddChild(settingsButton);

		_playerNameInput.TextChanged += _ =>
		{
			ApplyTeamAssignmentsForCurrentMode(false);
			UpdateTeamSelectionUi();
		};
		UpdateTeamSelectionUi();
	}

	private void UpdateLocalBotControls()
	{
		if (_localBotCountLabel == null)
			return;

		_localBotCount = Mathf.Clamp(_localBotCount, 1, MaxNetworkPlayers - 1);
		_localBotCountLabel.Text = _localBotCount == 1 ? "1 bot" : $"{_localBotCount} bots";
		_removeLocalBotButton.Disabled = _localBotCount <= 1;
		_addLocalBotButton.Disabled = _localBotCount >= MaxNetworkPlayers - 1;
	}

	private void BuildSettingsMenu(CanvasLayer canvas)
	{
		_settingsMenu = new Control
		{
			Name = "SettingsMenu",
			Visible = false,
			AnchorLeft = 0.0f,
			AnchorRight = 1.0f,
			AnchorTop = 0.0f,
			AnchorBottom = 1.0f
		};
		canvas.AddChild(_settingsMenu);

		var backdrop = new ColorRect
		{
			Color = new Color(0.015f, 0.018f, 0.024f, 0.84f),
			AnchorLeft = 0.0f,
			AnchorRight = 1.0f,
			AnchorTop = 0.0f,
			AnchorBottom = 1.0f
		};
		_settingsMenu.AddChild(backdrop);

		var center = new CenterContainer
		{
			AnchorLeft = 0.0f,
			AnchorRight = 1.0f,
			AnchorTop = 0.0f,
			AnchorBottom = 1.0f
		};
		_settingsMenu.AddChild(center);

		var panel = CreateMenuPanel(new Vector2(620, 650));
		center.AddChild(panel);

		var margin = new MarginContainer();
		margin.AddThemeConstantOverride("margin_left", 28);
		margin.AddThemeConstantOverride("margin_top", 24);
		margin.AddThemeConstantOverride("margin_right", 28);
		margin.AddThemeConstantOverride("margin_bottom", 24);
		panel.AddChild(margin);

		var box = new VBoxContainer();
		box.AddThemeConstantOverride("separation", 12);
		margin.AddChild(box);

		var title = new Label { Text = "Configuracoes" };
		title.HorizontalAlignment = HorizontalAlignment.Center;
		title.AddThemeFontSizeOverride("font_size", 28);
		box.AddChild(title);

		box.AddChild(new Label { Text = "Resolucao" });
		_resolutionOption = new OptionButton();
		var windowSize = DisplayServer.WindowGetSize();
		for (var i = 0; i < ResolutionOptions.Length; i++)
		{
			var resolution = ResolutionOptions[i];
			_resolutionOption.AddItem($"{resolution.X} x {resolution.Y}", i);
			if (resolution == windowSize)
				_resolutionOption.Select(i);
		}
		_resolutionOption.ItemSelected += OnResolutionSelected;
		box.AddChild(_resolutionOption);

		_fullscreenCheck = new CheckBox { Text = "Tela cheia" };
		var windowMode = DisplayServer.WindowGetMode();
		_fullscreenCheck.ButtonPressed = windowMode is DisplayServer.WindowMode.Fullscreen or DisplayServer.WindowMode.ExclusiveFullscreen;
		_fullscreenCheck.Toggled += OnFullscreenToggled;
		box.AddChild(_fullscreenCheck);

		_screenShakeCheck = new CheckBox
		{
			Name = "ScreenShakeToggle",
			Text = "Tremor de tela ao destruir o chão",
			ButtonPressed = _screenShakeEnabled
		};
		_screenShakeCheck.Toggled += enabled =>
		{
			_screenShakeEnabled = enabled;
			if (!enabled)
			{
				_terrainShakeRemaining = 0.0f;
				_terrainShakeStrength = 0.0f;
			}
		};
		box.AddChild(_screenShakeCheck);

		box.AddChild(new Label { Text = "Musica" });
		_musicVolumeSlider = CreateVolumeSlider(10.0);
		_musicVolumeSlider.ValueChanged += value => SetBusVolume("Music", value / 100.0);
		box.AddChild(_musicVolumeSlider);

		box.AddChild(new Label { Text = "SFX" });
		_sfxVolumeSlider = CreateVolumeSlider(85.0);
		_sfxVolumeSlider.ValueChanged += value => SetBusVolume("SFX", value / 100.0);
		box.AddChild(_sfxVolumeSlider);

		var changeCharacterButton = new Button
		{
			Text = "Trocar personagem",
			CustomMinimumSize = new Vector2(0, 46)
		};
		changeCharacterButton.Pressed += OpenCharacterSelectionFromSettings;
		box.AddChild(changeCharacterButton);

		var backButton = new Button { Text = "Voltar", CustomMinimumSize = new Vector2(0, 42) };
		backButton.Pressed += ShowMainMenu;
		box.AddChild(backButton);

		var returnMenuButton = new Button { Text = "Voltar ao menu principal", CustomMinimumSize = new Vector2(0, 42) };
		returnMenuButton.Pressed += ReturnToMainMenu;
		box.AddChild(returnMenuButton);

		var quitButton = new Button { Text = "Fechar jogo", CustomMinimumSize = new Vector2(0, 42) };
		quitButton.Pressed += () => GetTree().Quit();
		box.AddChild(quitButton);
	}

	private void UpdateMainMenuBackgroundAnimation(float delta)
	{
		if (_mainMenuBackground == null || _mainMenuBackgroundFrames.Count <= 1 || !_mainMenu.Visible)
			return;

		const float secondsPerFrame = 0.12f;
		_mainMenuBackgroundElapsed += delta;
		if (_mainMenuBackgroundElapsed < secondsPerFrame)
			return;

		_mainMenuBackgroundElapsed %= secondsPerFrame;
		_mainMenuBackgroundFrame = (_mainMenuBackgroundFrame + 1) % _mainMenuBackgroundFrames.Count;
		_mainMenuBackground.Texture = _mainMenuBackgroundFrames[_mainMenuBackgroundFrame];
	}

	private void BuildGameHud(CanvasLayer canvas)
	{
		_gameHud = new Control
		{
			Name = "GameHud",
			Visible = false,
			MouseFilter = Control.MouseFilterEnum.Ignore,
			AnchorLeft = 0.0f,
			AnchorRight = 1.0f,
			AnchorTop = 0.0f,
			AnchorBottom = 1.0f
		};
		canvas.AddChild(_gameHud);

		var windHud = new Control
		{
			Name = "WindHud",
			MouseFilter = Control.MouseFilterEnum.Ignore,
			AnchorLeft = 0.5f,
			AnchorRight = 0.5f,
			AnchorTop = 0.0f,
			AnchorBottom = 0.0f,
			OffsetLeft = -58.0f,
			OffsetRight = 58.0f,
			OffsetTop = 12.0f,
			OffsetBottom = 128.0f
		};
		_gameHud.AddChild(windHud);

		_windGauge = new WindGauge
		{
			MouseFilter = Control.MouseFilterEnum.Ignore,
			AnchorLeft = 0.0f,
			AnchorRight = 1.0f,
			AnchorTop = 0.0f,
			AnchorBottom = 1.0f
		};
		windHud.AddChild(_windGauge);

		_scatterSplitHintLabel = new Label
		{
			Name = "ScatterSplitHint",
			Text = "F  —  ABRIR SCATTER",
			Visible = false,
			MouseFilter = Control.MouseFilterEnum.Ignore,
			HorizontalAlignment = HorizontalAlignment.Center,
			AnchorLeft = 0.5f,
			AnchorRight = 0.5f,
			AnchorTop = 0.0f,
			AnchorBottom = 0.0f,
			OffsetLeft = -210.0f,
			OffsetRight = 210.0f,
			OffsetTop = 138.0f,
			OffsetBottom = 184.0f
		};
		_scatterSplitHintLabel.AddThemeFontSizeOverride("font_size", 24);
		_scatterSplitHintLabel.AddThemeColorOverride("font_color", new Color(0.82f, 1.0f, 0.42f));
		_scatterSplitHintLabel.AddThemeColorOverride("font_outline_color", new Color(0.02f, 0.03f, 0.015f));
		_scatterSplitHintLabel.AddThemeConstantOverride("outline_size", 8);
		_gameHud.AddChild(_scatterSplitHintLabel);

		var bottomHud = new VBoxContainer
		{
			Name = "BottomHud",
			MouseFilter = Control.MouseFilterEnum.Ignore,
			AnchorLeft = 0.5f,
			AnchorRight = 0.5f,
			AnchorTop = 1.0f,
			AnchorBottom = 1.0f,
			OffsetLeft = -270.0f,
			OffsetRight = 270.0f,
			OffsetTop = -118.0f,
			OffsetBottom = -22.0f
		};
		bottomHud.AddThemeConstantOverride("separation", 8);
		_gameHud.AddChild(bottomHud);

		_skillBar = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
		_skillBar.Alignment = BoxContainer.AlignmentMode.Center;
		_skillBar.AddThemeConstantOverride("separation", 10);
		bottomHud.AddChild(_skillBar);

		_powerBarFrame = new Control
		{
			Name = "PowerBarFrame",
			CustomMinimumSize = new Vector2(540, 22),
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		bottomHud.AddChild(_powerBarFrame);

		_powerBar = new ProgressBar
		{
			MinValue = 0,
			MaxValue = 100,
			ShowPercentage = false,
			AnchorLeft = 0.0f,
			AnchorRight = 1.0f,
			AnchorTop = 0.0f,
			AnchorBottom = 1.0f,
			OffsetLeft = 0.0f,
			OffsetRight = 0.0f,
			OffsetTop = 2.0f,
			OffsetBottom = -2.0f,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		_powerBarFrame.AddChild(_powerBar);

		_lastPowerMarker = new ColorRect
		{
			Name = "LastPowerMarker",
			Color = new Color(1.0f, 0.95f, 0.18f, 0.95f),
			Size = new Vector2(3.0f, 24.0f),
			Visible = false,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		_powerBarFrame.AddChild(_lastPowerMarker);

		_powerPercentLabel = new Label
		{
			Name = "PowerPercent",
			Text = "0%",
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center,
			AnchorLeft = 0.0f,
			AnchorRight = 1.0f,
			AnchorTop = 0.0f,
			AnchorBottom = 1.0f,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		_powerPercentLabel.AddThemeFontSizeOverride("font_size", 14);
		_powerBarFrame.AddChild(_powerPercentLabel);

		_movementBar = new VerticalValueBar
		{
			MinValue = 0,
			MaxValue = MovementBudgetPerTurn,
			CustomMinimumSize = new Vector2(22, 230),
			MouseFilter = Control.MouseFilterEnum.Ignore,
			AnchorLeft = 0.0f,
			AnchorRight = 0.0f,
			AnchorTop = 0.5f,
			AnchorBottom = 0.5f,
			OffsetLeft = 28.0f,
			OffsetRight = 50.0f,
			OffsetTop = -115.0f,
			OffsetBottom = 115.0f
		};
		_gameHud.AddChild(_movementBar);

		_teleportSlot = CreateSkillSlot("Q", "Blink", new Color(0.12f, 0.72f, 1.0f));
		_sparkSlot = CreateSkillSlot("1", "Spark", new Color(1.0f, 0.78f, 0.12f));
		_meteorSlot = CreateSkillSlot("2", "Meteor", new Color(1.0f, 0.34f, 0.06f));
		_infernoSlot = CreateSkillSlot("3", "Bounce", new Color(1.0f, 0.06f, 0.03f));
		_utilitySlot = CreateSkillSlot("4", "-", new Color(0.52f, 1.0f, 0.45f));
		_skillBar.AddChild(_teleportSlot);
		_skillBar.AddChild(_sparkSlot);
		_skillBar.AddChild(_meteorSlot);
		_skillBar.AddChild(_infernoSlot);
		_skillBar.AddChild(_utilitySlot);
	}

	private void BuildMatchOverlay(CanvasLayer canvas)
	{
		_matchOverlay = new Control
		{
			Name = "MatchOverlay",
			Visible = false,
			MouseFilter = Control.MouseFilterEnum.Ignore,
			AnchorLeft = 0.0f,
			AnchorRight = 1.0f,
			AnchorTop = 0.0f,
			AnchorBottom = 1.0f
		};
		canvas.AddChild(_matchOverlay);

		var center = new CenterContainer
		{
			AnchorLeft = 0.0f,
			AnchorRight = 1.0f,
			AnchorTop = 0.0f,
			AnchorBottom = 1.0f
		};
		_matchOverlay.AddChild(center);

		_matchOverlayLabel = new Label
		{
			Text = "",
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};
		_matchOverlayLabel.AddThemeFontSizeOverride("font_size", 54);
		center.AddChild(_matchOverlayLabel);
	}

	private static PanelContainer CreateMenuPanel(Vector2 minimumSize)
	{
		var panel = new PanelContainer { CustomMinimumSize = minimumSize };
		panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
		{
			BgColor = new Color(0.055f, 0.06f, 0.075f, 0.96f),
			BorderColor = new Color(0.32f, 0.36f, 0.42f, 0.85f),
			BorderWidthLeft = 1,
			BorderWidthTop = 1,
			BorderWidthRight = 1,
			BorderWidthBottom = 1,
			CornerRadiusTopLeft = 8,
			CornerRadiusTopRight = 8,
			CornerRadiusBottomLeft = 8,
			CornerRadiusBottomRight = 8
		});
		return panel;
	}

	private static HSlider CreateVolumeSlider(double value)
	{
		return new HSlider
		{
			MinValue = 0,
			MaxValue = 100,
			Step = 1,
			Value = value,
			CustomMinimumSize = new Vector2(0, 30)
		};
	}

	private void ShowMainMenu()
	{
		_characterSelectForInMatch = false;
		_settingsMenu.Visible = false;
		_characterSelectMenu.Visible = false;
		if (_gameStarted)
		{
			_gameHud.Visible = true;
			Input.MouseMode = Input.MouseModeEnum.Captured;
			return;
		}

		_mainMenu.Visible = true;
		_pendingStartAction = PendingStartAction.None;
	}

	private void SelectMageClass(MageClass mageClass)
	{
		if (_characterSelectForInMatch)
		{
			_characterSelectForInMatch = false;
			_characterSelectMenu.Visible = false;
			ChangeLocalCharacterInMatch(mageClass);
			return;
		}

		_selectedMageClass = mageClass;
		LocalMage.SetMageClass(mageClass);
		UpdateSkillSlotLabels();
		_characterSelectMenu.Visible = false;
		ExecutePendingStartAction();
	}

	private void ChangeLocalCharacterInMatch(MageClass mageClass)
	{
		if (!_gameStarted || LocalMage == null)
			return;

		_selectedMageClass = mageClass;
		LocalMage.ChangeClassKeepingHealth(mageClass);
		UpdateSkillSlotLabels();
		SetAimMode(false);
		_charging = false;

		if (_networkEnabled)
		{
			if (_isHost)
			{
				BroadcastNetworkState();
			}
			else if (_localMageIndex >= 0)
			{
				RpcId(1, nameof(ServerRequestChangeClass), _localMageIndex, (int)mageClass);
			}
		}

		ShowMainMenu();
	}

	private void ShowCharacterSelect(PendingStartAction action)
	{
		_characterSelectForInMatch = false;
		_pendingStartAction = action;
		ApplyTeamAssignmentsForCurrentMode(false);
		UpdateTeamSelectionUi();
		_mainMenu.Visible = false;
		_settingsMenu.Visible = false;
		_characterSelectMenu.Visible = true;
	}

	private void OpenCharacterSelectionFromSettings()
	{
		if (!_gameStarted)
		{
			ShowCharacterSelect(PendingStartAction.None);
			return;
		}

		_characterSelectForInMatch = true;
		_pendingStartAction = PendingStartAction.None;
		UpdateTeamSelectionUi();
		_mainMenu.Visible = false;
		_settingsMenu.Visible = false;
		_gameHud.Visible = false;
		_characterSelectMenu.Visible = true;
		Input.MouseMode = Input.MouseModeEnum.Visible;
	}

	private void CloseCharacterSelect()
	{
		if (_characterSelectForInMatch)
		{
			_characterSelectForInMatch = false;
			_characterSelectMenu.Visible = false;
			ShowSettingsMenu();
			return;
		}

		ShowMainMenu();
	}

	private void ExecutePendingStartAction()
	{
		var action = _pendingStartAction;
		_pendingStartAction = PendingStartAction.None;

		switch (action)
		{
			case PendingStartAction.Local:
				BeginLocalGame();
				break;
			case PendingStartAction.Host:
				BeginHostNetworkGame();
				break;
			case PendingStartAction.Join:
				BeginJoinNetworkGame();
				break;
			default:
				_mainMenu.Visible = true;
				break;
		}
	}

	private void ShowSettingsMenu()
	{
		if (_gameStarted)
			CancelTeleportTargeting();

		_mainMenu.Visible = false;
		_settingsMenu.Visible = true;
		if (_gameStarted)
		{
			_gameHud.Visible = false;
			Input.MouseMode = Input.MouseModeEnum.Visible;
		}
	}

	private void ToggleInGameSettings()
	{
		if (_settingsMenu.Visible)
			ShowMainMenu();
		else
			ShowSettingsMenu();
	}

	private void ReturnToMainMenu()
	{
		if (Multiplayer.MultiplayerPeer != null)
			Multiplayer.MultiplayerPeer.Close();

		_networkEnabled = false;
		_isHost = false;
		Input.MouseMode = Input.MouseModeEnum.Visible;
		GetTree().ReloadCurrentScene();
	}

	private void StartLocalGame()
	{
		ShowCharacterSelect(PendingStartAction.Local);
	}

	private void BeginLocalGame()
	{
		_networkEnabled = false;
		_isHost = false;
		_localMageIndex = 0;
		ConfigureActiveParticipants(_localBotCount + 1);
		_networkStatusLabel.Text = "Offline local";
		ApplyTeamAssignmentsForCurrentMode(true);
		ApplyLocalPlayerName();
		UpdateTeamSelectionUi();
		_activeMageIndex = 0;
		StartTurn(_player);
		BeginGameplay();
	}

	private void ConfigureActiveParticipants(int totalParticipants)
	{
		if (_availableMages.Count == 0)
			return;

		totalParticipants = Mathf.Clamp(totalParticipants, 2, _availableMages.Count);
		_mages.Clear();
		for (var i = 0; i < _availableMages.Count; i++)
		{
			var mage = _availableMages[i];
			var active = i < totalParticipants;
			mage.Visible = active;
			mage.CollisionLayer = active ? 2u : 0u;
			mage.CollisionMask = active ? 4u : 0u;
			mage.ProcessMode = active ? ProcessModeEnum.Inherit : ProcessModeEnum.Disabled;
			if (active)
				_mages.Add(mage);
		}

		GameDebugLog.Info("MATCH", $"Active participants={_mages.Count} player=1 bots={Mathf.Max(0, _mages.Count - 1)}");
	}

	private void ApplyLocalPlayerName()
	{
		LocalMage.SetMageClass(_selectedMageClass);
		LocalMage.Team = TeamForLocalMage();
		var name = RequestedPlayerName(_localMageIndex);
		LocalMage.SetDisplayName(name);
		LocalMage.RefreshPresentation();
		UpdateSkillSlotLabels();
	}

	private void ApplyTeamAssignmentsForCurrentMode(bool includeNpcSlots)
	{
		if (_mages.Count == 0)
			return;

		if (_selectedMatchMode == MatchMode.FreeForAll)
		{
			for (var i = 0; i < _mages.Count; i++)
				SetMageTeam(i, i);
			return;
		}

		for (var i = 0; i < _mages.Count; i++)
		{
			if (i == _localMageIndex || (!_gameStarted && i == 0))
			{
				SetMageTeam(i, _selectedTeam);
				continue;
			}

			if (includeNpcSlots || !IsMageClaimed(i))
				SetMageTeam(i, i % 2);
		}
	}

	private void SetMageTeam(int mageIndex, int team)
	{
		if (mageIndex < 0 || mageIndex >= _mages.Count)
			return;

		_mages[mageIndex].Team = _selectedMatchMode == MatchMode.Teams ? NormalizeTeam(team) : mageIndex;
		_mages[mageIndex].RefreshPresentation();
	}

	private int TeamForLocalMage()
	{
		return _selectedMatchMode == MatchMode.Teams ? NormalizeTeam(_selectedTeam) : Mathf.Max(0, _localMageIndex);
	}

	private int TeamForRequestedMage(int mageIndex, int requestedTeam)
	{
		return _selectedMatchMode == MatchMode.Teams ? NormalizeTeam(requestedTeam) : Mathf.Max(0, mageIndex);
	}

	private static int NormalizeTeam(int team)
	{
		return Mathf.Clamp(team, 0, 1);
	}

	private string RequestedPlayerName(int mageIndex)
	{
		var fallback = $"Jogador {Mathf.Max(1, mageIndex + 1)}";
		if (_playerNameInput == null)
			return fallback;

		return SanitizePlayerName(_playerNameInput.Text, fallback);
	}

	private static string SanitizePlayerName(string rawName, string fallback)
	{
		var name = string.IsNullOrWhiteSpace(rawName) ? fallback : rawName.Trim();
		name = name.Replace('\n', ' ').Replace('\r', ' ').Replace('\t', ' ');
		while (name.Contains("  ", StringComparison.Ordinal))
			name = name.Replace("  ", " ", StringComparison.Ordinal);

		return name.Length > 18 ? name[..18] : name;
	}

	private void BeginGameplay()
	{
		_gameStarted = true;
		_characterSelectMenu.Visible = false;
		_mainMenu.Visible = false;
		_settingsMenu.Visible = false;
		_gameHud.Visible = true;
		Input.MouseMode = Input.MouseModeEnum.Captured;
	}

	private void OnResolutionSelected(long index)
	{
		if (index < 0 || index >= ResolutionOptions.Length)
			return;

		DisplayServer.WindowSetSize(ResolutionOptions[(int)index]);
	}

	private static void OnFullscreenToggled(bool enabled)
	{
		DisplayServer.WindowSetMode(enabled ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
	}

	private static void EnsureAudioBuses()
	{
		EnsureAudioBus("Music");
		EnsureAudioBus("SFX");
		SetBusVolume("Music", 0.04);
		SetBusVolume("SFX", 0.85);
	}

	private static void EnsureAudioBus(string busName)
	{
		if (AudioServer.GetBusIndex(busName) >= 0)
			return;

		var index = AudioServer.BusCount;
		AudioServer.AddBus(index);
		AudioServer.SetBusName(index, busName);
		AudioServer.SetBusSend(index, "Master");
	}

	private static void SetBusVolume(string busName, double linear)
	{
		var index = AudioServer.GetBusIndex(busName);
		if (index < 0)
			return;

		var clamped = Mathf.Clamp((float)linear, 0.0f, 1.0f);
		AudioServer.SetBusVolumeDb(index, clamped <= 0.001f ? -80.0f : Mathf.LinearToDb(clamped));
	}

	private void BuildMusicPlayer()
	{
		_musicPlayer = new AudioStreamPlayer
		{
			Name = "MusicPlayer",
			Bus = "Music"
		};
		AddChild(_musicPlayer);
		_musicPlayer.Finished += PlayNextMusicTrack;

		LoadMusicPlaylist();
		ShuffleMusicPlaylist();
		PlayNextMusicTrack();
	}

	private void LoadMusicPlaylist()
	{
		_musicPlaylist.Clear();

		var directory = DirAccess.Open(MusicFolderPath);
		if (directory == null)
			return;

		directory.ListDirBegin();
		while (true)
		{
			var fileName = directory.GetNext();
			if (string.IsNullOrEmpty(fileName))
				break;

			if (directory.CurrentIsDir() || !fileName.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase))
				continue;

			var stream = GD.Load<AudioStream>($"{MusicFolderPath}/{fileName}");
			if (stream != null)
				_musicPlaylist.Add(stream);
		}
		directory.ListDirEnd();
	}

	private void ShuffleMusicPlaylist()
	{
		for (var i = _musicPlaylist.Count - 1; i > 0; i--)
		{
			var swapIndex = _rng.RandiRange(0, i);
			(_musicPlaylist[i], _musicPlaylist[swapIndex]) = (_musicPlaylist[swapIndex], _musicPlaylist[i]);
		}

		_musicIndex = -1;
	}

	private void PlayNextMusicTrack()
	{
		if (_musicPlaylist.Count == 0)
			return;

		_musicIndex++;
		if (_musicIndex >= _musicPlaylist.Count)
			ShuffleMusicPlaylist();

		_musicIndex = Mathf.Clamp(_musicIndex, 0, _musicPlaylist.Count - 1);
		_musicPlayer.Stream = _musicPlaylist[_musicIndex];
		_musicPlayer.Play();
	}

	private void HostNetworkGame()
	{
		ShowCharacterSelect(PendingStartAction.Host);
	}

	private void BeginHostNetworkGame()
	{
		ConfigureActiveParticipants(MaxNetworkPlayers);
		var peer = new ENetMultiplayerPeer();
		var error = peer.CreateServer(NetworkPort, MaxNetworkPlayers - 1);
		if (error != Error.Ok)
		{
			_networkStatusLabel.Text = $"Falha host: {error}";
			return;
		}

		Multiplayer.MultiplayerPeer = peer;
		_networkEnabled = true;
		_isHost = true;
		_localMageIndex = 0;
		ApplyTeamAssignmentsForCurrentMode(true);
		ApplyLocalPlayerName();
		_peerToMageIndex.Clear();
		_peerToMageIndex[Multiplayer.GetUniqueId()] = 0;
		WireMultiplayerSignals();
		_networkStatusLabel.Text = $"Host UDP {NetworkPort} | slot 1";
		BeginGameplay();
		BroadcastNetworkState();
	}

	private void JoinNetworkGame()
	{
		ShowCharacterSelect(PendingStartAction.Join);
	}

	private void BeginJoinNetworkGame()
	{
		ConfigureActiveParticipants(MaxNetworkPlayers);
		var peer = new ENetMultiplayerPeer();
		var host = string.IsNullOrWhiteSpace(_joinIpInput.Text) ? "127.0.0.1" : _joinIpInput.Text.Trim();
		var error = peer.CreateClient(host, NetworkPort);
		if (error != Error.Ok)
		{
			_networkStatusLabel.Text = $"Falha join: {error}";
			return;
		}

		Multiplayer.MultiplayerPeer = peer;
		_networkEnabled = true;
		_isHost = false;
		_localMageIndex = -1;
		WireMultiplayerSignals();
		_networkStatusLabel.Text = $"Conectando em {host}:{NetworkPort}";
	}

	private void WireMultiplayerSignals()
	{
		Multiplayer.PeerConnected -= OnPeerConnected;
		Multiplayer.PeerDisconnected -= OnPeerDisconnected;
		Multiplayer.ConnectedToServer -= OnConnectedToServer;
		Multiplayer.ConnectionFailed -= OnConnectionFailed;
		Multiplayer.ServerDisconnected -= OnServerDisconnected;

		Multiplayer.PeerConnected += OnPeerConnected;
		Multiplayer.PeerDisconnected += OnPeerDisconnected;
		Multiplayer.ConnectedToServer += OnConnectedToServer;
		Multiplayer.ConnectionFailed += OnConnectionFailed;
		Multiplayer.ServerDisconnected += OnServerDisconnected;
	}

	private void OnPeerConnected(long peerId)
	{
		if (!_isHost)
			return;

		var slot = FindOpenMageSlot();
		if (slot < 0)
		{
			Multiplayer.MultiplayerPeer.DisconnectPeer((int)peerId);
			return;
		}

		_peerToMageIndex[peerId] = slot;
		if (_selectedMatchMode == MatchMode.FreeForAll)
			SetMageTeam(slot, slot);
		RpcId(peerId, MethodName.ClientAssignMage, slot);
		BroadcastNetworkState();
		UpdateTeamSelectionUi();
		_networkStatusLabel.Text = $"Host UDP {NetworkPort} | jogadores {_peerToMageIndex.Count}/4";
	}

	private void OnPeerDisconnected(long peerId)
	{
		if (_isHost && _peerToMageIndex.ContainsKey(peerId))
		{
			_peerToMageIndex.Remove(peerId);
			BroadcastNetworkState();
			UpdateTeamSelectionUi();
		}
	}

	private void OnConnectedToServer()
	{
		_networkStatusLabel.Text = "Conectado, aguardando slot";
	}

	private void OnConnectionFailed()
	{
		_networkStatusLabel.Text = "Falha ao conectar";
		_networkEnabled = false;
		_isHost = false;
		_gameStarted = false;
		_gameHud.Visible = false;
		_mainMenu.Visible = true;
		_settingsMenu.Visible = false;
		_characterSelectMenu.Visible = false;
		_pendingStartAction = PendingStartAction.None;
		Input.MouseMode = Input.MouseModeEnum.Visible;
	}

	private void OnServerDisconnected()
	{
		_networkStatusLabel.Text = "Host desconectou";
		_networkEnabled = false;
		_isHost = false;
		_localMageIndex = 0;
		_gameStarted = false;
		_gameHud.Visible = false;
		_mainMenu.Visible = true;
		_settingsMenu.Visible = false;
		_characterSelectMenu.Visible = false;
		_pendingStartAction = PendingStartAction.None;
		Input.MouseMode = Input.MouseModeEnum.Visible;
	}

	private int FindOpenMageSlot()
	{
		for (var i = 0; i < Mathf.Min(MaxNetworkPlayers, _mages.Count); i++)
		{
			if (!IsMageClaimed(i))
				return i;
		}

		return -1;
	}

	[Rpc(MultiplayerApi.RpcMode.Authority)]
	private void ClientAssignMage(int mageIndex)
	{
		_localMageIndex = mageIndex;
		ApplyLocalPlayerName();
		RpcId(1, nameof(ServerRequestPlayerSetup), mageIndex, LocalMage.DisplayName, (int)LocalMage.Class, TeamForLocalMage());
		_networkStatusLabel.Text = $"Online | voce controla slot {mageIndex + 1}";
		UpdateTeamSelectionUi();
		BeginGameplay();
	}

	[Rpc(MultiplayerApi.RpcMode.Authority)]
	private void ClientApplyTurn(int activeMageIndex, bool matchOver, float windX, float windY, float windZ, int roundNumber, int selectedWeapon, int shotsRemaining, int matchMode)
	{
		var turnChanged = _activeMageIndex != activeMageIndex;
		var wasLocalTurn = IsLocalTurn;
		_activeMageIndex = activeMageIndex;
		_activeMage = _mages[_activeMageIndex];
		_targetMage = FindTargetFor(_activeMage);
		_matchOver = matchOver;
		_selectedMatchMode = ParseMatchMode(matchMode);
		_windAcceleration = new Vector3(windX, windY, windZ);
		_roundNumber = roundNumber;
		_selectedWeapon = (WeaponType)selectedWeapon;
		_shotsRemainingInTurn = shotsRemaining;

		if (turnChanged)
		{
			if (wasLocalTurn)
				EndLocalAimGhostTurn();
			if (IsLocalTurn)
				BeginLocalAimGhostTurn();
			SetAimMode(false);
			_charging = false;
			CancelTeleportTargeting();
			_power01 = 0.0f;
			_movementSpentThisTurn = 0.0f;
			_teleportUsedThisTurn = false;
			_waitingForProjectile = false;
			_remoteProjectilesInFlight = 0;
			_activeProjectile = null;
			_cinematicCameraTarget = null;
			_yamariRecallUsedThisTurn = false;
			_daliaMeleeUsesThisTurn = 0;
		}

		TryContinueLocalSparkShot();
		UpdateTeamSelectionUi();
	}

	private void TryContinueLocalSparkShot()
	{
		if (_waitingForProjectile || !IsLocalTurn || _selectedWeapon != WeaponType.Spark || _shotsRemainingInTurn <= 0)
			return;

		SetAimMode(true);
		_charging = false;
		_power01 = 0.0f;
		AimAtTargetFromPlayer();
	}

	[Rpc(MultiplayerApi.RpcMode.Authority)]
	private void ClientApplyMageState(int mageIndex, float x, float y, float z, int health, int hits, float facingYaw, string displayName, int mageClass, int team)
	{
		if (mageIndex < 0 || mageIndex >= _mages.Count)
			return;

		_mages[mageIndex].Team = Mathf.Max(0, team);
		_mages[mageIndex].SetMageClass(ParseMageClass(mageClass));
		_mages[mageIndex].SetDisplayName(SanitizePlayerName(displayName, $"Jogador {mageIndex + 1}"));
		_mages[mageIndex].ApplyNetworkState(new Vector3(x, y, z), health, hits, facingYaw);
		_mages[mageIndex].RefreshPresentation();
		UpdateTeamSelectionUi();
		SyncClientMatchPresentation();
	}

	[Rpc(MultiplayerApi.RpcMode.Authority)]
	private void ClientSpawnMarkerProjectile(int ownerIndex, float px, float py, float pz, float vx, float vy, float vz, float windX, float windY, float windZ)
	{
		if (_isHost || ownerIndex < 0 || ownerIndex >= _mages.Count)
			return;

		GameDebugLog.Info("RPC_CLIENT", $"ClientSpawnMarkerProjectile ownerIndex={ownerIndex} pos={GameDebugLog.V(new Vector3(px, py, pz))} vel={GameDebugLog.V(new Vector3(vx, vy, vz))}");
		var marker = new ScriptedMarkerProjectile
		{
			Name = "RemoteIceMarkerProjectile",
			OwnerMage = _mages[ownerIndex],
			InitialVelocity = new Vector3(vx, vy, vz),
			WindAcceleration = new Vector3(windX, windY, windZ),
			IgnoreOwnerTeam = _selectedMatchMode == MatchMode.Teams,
			GlobalPosition = new Vector3(px, py, pz)
		};
		AddChild(marker);
		_remoteProjectilesInFlight++;
		_waitingForProjectile = true;
		_cinematicCameraTarget = marker;
		_cinematicCameraVelocity = marker.InitialVelocity;
	}

	[Rpc(MultiplayerApi.RpcMode.Authority)]
	private void ClientSpawnIceMarkerStormVisuals(float x, float y, float z)
	{
		if (_isHost)
			return;

		var markerPosition = new Vector3(x, y, z);
		GameDebugLog.Info("RPC_CLIENT", $"ClientSpawnIceMarkerStormVisuals markerPosition={GameDebugLog.V(markerPosition)} remoteBefore={_remoteProjectilesInFlight} waiting={_waitingForProjectile}");
		try
		{
			SpawnIceMarker(markerPosition);
			SpawnIceMarkerStormVisuals(markerPosition, 1.35);
			GameDebugLog.Checkpoint("CLIENT_STORM_VISUAL_OK", $"markerPosition={GameDebugLog.V(markerPosition)}");
		}
		catch (Exception ex)
		{
			GameDebugLog.Warn("RPC_CLIENT", $"Client marker storm visual failed but remote wait will continue: {ex.GetType().Name}: {ex.Message}");
			GameDebugLog.Checkpoint("CLIENT_STORM_VISUAL_FAILED", $"markerPosition={GameDebugLog.V(markerPosition)} error={ex.GetType().Name}");
		}
		_remoteProjectilesInFlight++;
		_waitingForProjectile = true;
	}

	[Rpc(MultiplayerApi.RpcMode.Authority)]
	private void ClientSpawnProjectile(int ownerIndex, int weapon, int projectileKind, int damage, float px, float py, float pz, float vx, float vy, float vz, float windX, float windY, float windZ, bool allowBounce, int surfaceBounces)
	{
		if (_isHost || ownerIndex < 0 || ownerIndex >= _mages.Count)
			return;

		var slot = (WeaponType)weapon;
		var kind = (ProjectileKind)projectileKind;
		var projectile = new Projectile
		{
			Name = $"RemoteProjectile{weapon}",
			OwnerMage = _mages[ownerIndex],
			Weapon = slot,
			Kind = kind,
			Damage = damage,
			AllowWallBounce = allowBounce,
			IgnoreOwnerTeam = _selectedMatchMode == MatchMode.Teams,
			SurfaceBounces = surfaceBounces,
			WindAcceleration = new Vector3(windX, windY, windZ),
			Position = new Vector3(px, py, pz)
		};
		AddChild(projectile);
		PlayAssassinThrowIfNeeded(projectile.OwnerMage, kind);
		projectile.LinearVelocity = new Vector3(vx, vy, vz);
		_activeProjectile = projectile;
		_remoteProjectilesInFlight++;
		_waitingForProjectile = true;
	}

	[Rpc(MultiplayerApi.RpcMode.Authority)]
	private void ClientSpawnPoisonPool(int ownerIndex, int baseDamage, float x, float y, float z)
	{
		if (_isHost || ownerIndex < 0 || ownerIndex >= _mages.Count)
			return;

		var position = new Vector3(x, y, z);
		SpawnPoisonPool(position, _mages[ownerIndex], baseDamage);
		GameDebugLog.Info("RPC_CLIENT", $"ClientSpawnGreasePool position={GameDebugLog.V(position)}");
	}

	[Rpc(MultiplayerApi.RpcMode.Authority)]
	private void ClientExplodeGreasePool(float x, float y, float z)
	{
		if (_isHost)
			return;

		var position = new Vector3(x, y, z);
		var bestIndex = -1;
		var bestDistance = float.MaxValue;
		for (var i = 0; i < _poisonPools.Count; i++)
		{
			var distance = _poisonPools[i].Position.DistanceSquaredTo(position);
			if (distance >= bestDistance)
				continue;
			bestDistance = distance;
			bestIndex = i;
		}
		if (bestIndex >= 0)
		{
			if (GodotObject.IsInstanceValid(_poisonPools[bestIndex].Visual))
				_poisonPools[bestIndex].Visual.QueueFree();
			_poisonPools.RemoveAt(bestIndex);
		}
		SpawnProjectileImpactVisual(position + Vector3.Up * 0.2f, ProjectileKind.FireMeteor);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority)]
	private void ClientSpawnDaliaSword(int ownerIndex, float px, float py, float pz, float vx, float vy, float vz)
	{
		if (_isHost || ownerIndex < 0 || ownerIndex >= _mages.Count)
			return;

		SpawnProjectileImpactVisual(new Vector3(px, py, pz), ProjectileKind.DaliaSword);
		SpawnPersistentDaliaSword(_mages[ownerIndex], new Vector3(px, py, pz), new Vector3(vx, vy, vz));
	}

	[Rpc(MultiplayerApi.RpcMode.Authority)]
	private void ClientRemoveDaliaSword(int ownerIndex)
	{
		if (_isHost || ownerIndex < 0 || ownerIndex >= _mages.Count)
			return;

		RemoveDaliaSword(_mages[ownerIndex]);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority)]
	private void ClientAnimateDaliaSkill(int ownerIndex, int pattern, float fromX, float fromY, float fromZ, float toX, float toY, float toZ)
	{
		if (_isHost || ownerIndex < 0 || ownerIndex >= _mages.Count)
			return;

		var owner = _mages[ownerIndex];
		var from = new Vector3(fromX, fromY, fromZ);
		var to = new Vector3(toX, toY, toZ);
		if ((SkillPattern)pattern == SkillPattern.DaliaDash)
		{
			var dashTween = CreateTween();
			dashTween.TweenProperty(owner, "global_position", to, 0.62)
				.SetTrans(Tween.TransitionType.Quart)
				.SetEase(Tween.EaseType.InOut);
			dashTween.Finished += () => SpawnDaliaSpinVisual(owner, 0.36f);
			return;
		}

		if ((SkillPattern)pattern != SkillPattern.DaliaRecall)
			return;

		Node3D visual;
		if (_daliaSwords.TryGetValue(owner, out var sword) && GodotObject.IsInstanceValid(sword.Visual))
		{
			visual = sword.Visual;
			_daliaSwords.Remove(owner);
		}
		else
		{
			visual = CreateDaliaSwordVisual("RemoteDaliaRecallSword");
			AddChild(visual);
			visual.GlobalPosition = from;
		}

		var recallTween = CreateTween();
		recallTween.SetParallel(true);
		recallTween.TweenProperty(visual, "global_position", to, 0.48)
			.SetTrans(Tween.TransitionType.Quart)
			.SetEase(Tween.EaseType.In);
		recallTween.TweenProperty(visual, "rotation_degrees:z", visual.RotationDegrees.Z + 1080.0f, 0.48);
		recallTween.Finished += visual.QueueFree;
	}

	[Rpc(MultiplayerApi.RpcMode.Authority)]
	private void ClientPlayDaliaMelee(int ownerIndex)
	{
		if (_isHost || ownerIndex < 0 || ownerIndex >= _mages.Count)
			return;

		SpawnDaliaMeleeVisual(_mages[ownerIndex]);
		if (ownerIndex == _localMageIndex)
		{
			_daliaMeleeUsesThisTurn = Mathf.Min(DaliaMeleeChargesPerTurn, _daliaMeleeUsesThisTurn + 1);
			_waitingForProjectile = false;
			_pendingProjectilesInShot = 0;
		}
	}

	[Rpc(MultiplayerApi.RpcMode.Authority)]
	private void ClientApplyChainRoot(int mageIndex)
	{
		if (_isHost || mageIndex < 0 || mageIndex >= _mages.Count)
			return;

		var mage = _mages[mageIndex];
		ClearChainRoot(mage, false);
		var visual = CreateChainRootVisual(mage);
		mage.AddChild(visual);
		_chainRoots[mage] = new ChainRootState(mage.GlobalPosition, visual, null, _shotSequenceId);
		GameDebugLog.Info("RPC_CLIENT", $"ClientApplyChainRoot mage={mage.DisplayName}/{mage.Class}");
	}

	[Rpc(MultiplayerApi.RpcMode.Authority)]
	private void ClientClearChainRoot(int mageIndex)
	{
		if (_isHost || mageIndex < 0 || mageIndex >= _mages.Count)
			return;

		ClearChainRoot(_mages[mageIndex], false);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority)]
	private void ClientResetMatchPresentation()
	{
		if (_isHost)
			return;

		ClearMatchPresentationState();
		_matchOver = false;
		_restartScheduled = false;
		_waitingForProjectile = false;
		_charging = false;
		SetAimMode(false);
		_power01 = 0.0f;
		_pendingProjectilesInShot = 0;
		_remoteProjectilesInFlight = 0;
		_yamariRecallUsedThisTurn = false;
		_daliaMeleeUsesThisTurn = 0;
		_deathPromptsShown.Clear();
		_fallingMages.Clear();
		ClearAllGreasePools();
		_namelessMarks.Clear();
		ClearAllBurns();
		ClearAllChills();
		ClearAllNamelessMarkVisuals();
		ClearAllChainRoots();
		ClearAllKaoriBinds();
		ClearAllPersistentSpears();
		ClearAllDaliaSwords();
	}

	[Rpc(MultiplayerApi.RpcMode.Authority)]
	private void ClientApplyTerrainImpact(
		float px, float py, float pz,
		float vx, float vy, float vz,
		int weapon,
		int projectileKind,
		int damage)
	{
		if (_isHost)
			return;

		ApplyTerrainImpact(
			new Vector3(px, py, pz),
			new Vector3(vx, vy, vz),
			(WeaponType)weapon,
			(ProjectileKind)projectileKind,
			damage,
			false);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority)]
	private void ClientResolveProjectile(float x, float y, float z, int damage)
	{
		if (_isHost)
			return;

		var impact = new Vector3(x, y, z);
		var impactKind = _activeProjectile?.Kind ?? ProjectileKind.FireSpark;
		GameDebugLog.Info("RPC_CLIENT", $"ClientResolveProjectile impact={GameDebugLog.V(impact)} damage={damage} remoteBefore={_remoteProjectilesInFlight} waiting={_waitingForProjectile}");
		StartImpactCameraHold(impact);
		if (damage > 0)
			SpawnHitEffects(impact, damage, impactKind);
		else if (damage == 0)
			SpawnProjectileImpactVisual(impact, impactKind);

		_activeProjectile = null;
		_remoteProjectilesInFlight = Mathf.Max(0, _remoteProjectilesInFlight - 1);
		_waitingForProjectile = _remoteProjectilesInFlight > 0;
		GameDebugLog.Info("RPC_CLIENT", $"ClientResolveProjectile remoteAfter={_remoteProjectilesInFlight} waiting={_waitingForProjectile}");
		TryContinueLocalSparkShot();
	}

	[Rpc(MultiplayerApi.RpcMode.Authority)]
	private void ClientSpawnProjectilePitFallVisual(int projectileKind, float fromX, float fromY, float fromZ, float bottomX, float bottomY, float bottomZ)
	{
		if (_isHost)
			return;

		var bottom = new Vector3(bottomX, bottomY, bottomZ);
		StartImpactCameraHold(bottom);
		SpawnProjectilePitFallVisual((ProjectileKind)projectileKind, new Vector3(fromX, fromY, fromZ), bottom);
		_activeProjectile = null;
		_remoteProjectilesInFlight = Mathf.Max(0, _remoteProjectilesInFlight - 1);
		_waitingForProjectile = _remoteProjectilesInFlight > 0;
		TryContinueLocalSparkShot();
	}

	[Rpc(MultiplayerApi.RpcMode.Authority)]
	private void ClientAnimateMagePitFall(int mageIndex, float bottomX, float bottomY, float bottomZ)
	{
		if (_isHost || mageIndex < 0 || mageIndex >= _mages.Count)
			return;

		var mage = _mages[mageIndex];
		if (_fallingMages.Contains(mage))
			return;

		_fallingMages.Add(mage);
		var bottom = new Vector3(bottomX, bottomY, bottomZ);
		var tween = CreateTween();
		tween.TweenProperty(mage, "global_position", bottom, 0.92)
			.SetTrans(Tween.TransitionType.Quad)
			.SetEase(Tween.EaseType.In);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority)]
	private void ClientApplyGhostSpearCollisionMode(bool enabled)
	{
		if (_isHost)
			return;

		ApplyGhostSpearCollisionMode(enabled);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority)]
	private void ClientSplitScatterArrow()
	{
		if (_isHost || _activeProjectile == null || _activeProjectile.Kind != ProjectileKind.ScatterArrow)
			return;

		_activeProjectile.CancelWithoutResolution();
		_activeProjectile = null;
		_remoteProjectilesInFlight = Mathf.Max(0, _remoteProjectilesInFlight - 1);
		_waitingForProjectile = _remoteProjectilesInFlight > 0;
	}

	[Rpc(MultiplayerApi.RpcMode.Authority)]
	private void ClientSpawnYamariRecallVisual(float fromX, float fromY, float fromZ, float toX, float toY, float toZ)
	{
		if (_isHost)
			return;

		SpawnYamariRecallVisual(new Vector3(fromX, fromY, fromZ), new Vector3(toX, toY, toZ));
	}

	[Rpc(MultiplayerApi.RpcMode.Authority)]
	private void ClientSpawnBindPulseVisual(int ownerIndex, int targetIndex, bool healing)
	{
		if (_isHost || ownerIndex < 0 || ownerIndex >= _mages.Count || targetIndex < 0 || targetIndex >= _mages.Count)
			return;

		SpawnBindPulseVisual(_mages[ownerIndex], _mages[targetIndex], healing);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority)]
	private void ClientApplyBurnState(int mageIndex, int stacks, int turnsRemaining)
	{
		if (_isHost || mageIndex < 0 || mageIndex >= _mages.Count)
			return;

		var mage = _mages[mageIndex];
		if (stacks <= 0 && turnsRemaining <= 0)
		{
			_burnStates.Remove(mage);
			ClearBurnVisual(mage);
			return;
		}

		_burnStates[mage] = new BurnState
		{
			Stacks = Mathf.Max(0, stacks),
			TurnsRemaining = Mathf.Max(0, turnsRemaining)
		};

		if (turnsRemaining > 0 && mage.IsAlive)
			EnsureBurnVisual(mage);
		else
			ClearBurnVisual(mage);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority)]
	private void ClientApplyChillState(int mageIndex, int stacks)
	{
		if (_isHost || mageIndex < 0 || mageIndex >= _mages.Count)
			return;

		var mage = _mages[mageIndex];
		var clamped = Mathf.Clamp(stacks, 0, MaxChillStacks);
		if (clamped <= 0)
		{
			_chillStacks.Remove(mage);
			ClearChillVisual(mage);
			RefreshElementalTint(mage);
			return;
		}

		_chillStacks[mage] = clamped;
		UpdateChillVisual(mage);
		RefreshElementalTint(mage);
	}

	private void BroadcastNetworkState()
	{
		if (!_networkEnabled || !_isHost)
			return;

		Rpc(MethodName.ClientApplyTurn, _activeMageIndex, _matchOver, _windAcceleration.X, _windAcceleration.Y, _windAcceleration.Z, _roundNumber, (int)_selectedWeapon, _shotsRemainingInTurn, (int)_selectedMatchMode);

		for (var i = 0; i < _mages.Count; i++)
		{
			var mage = _mages[i];
			Rpc(MethodName.ClientApplyMageState, i, mage.GlobalPosition.X, mage.GlobalPosition.Y, mage.GlobalPosition.Z, mage.Health, mage.HitsLandedForUltimate, mage.FacingYaw, mage.DisplayName, (int)mage.Class, mage.Team);
		}
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
	private void ServerRequestPlayerSetup(int mageIndex, string displayName, int mageClass, int requestedTeam)
	{
		if (!_isHost || mageIndex < 0 || mageIndex >= _mages.Count)
			return;

		var senderId = Multiplayer.GetRemoteSenderId();
		var isAllowed = senderId == 0 || (_peerToMageIndex.TryGetValue(senderId, out var claimedIndex) && claimedIndex == mageIndex);
		if (!isAllowed)
			return;

		_mages[mageIndex].Team = TeamForRequestedMage(mageIndex, requestedTeam);
		_mages[mageIndex].SetMageClass(ParseMageClass(mageClass));
		_mages[mageIndex].SetDisplayName(SanitizePlayerName(displayName, $"Jogador {mageIndex + 1}"));
		_mages[mageIndex].RefreshPresentation();
		UpdateTeamSelectionUi();
		BroadcastNetworkState();
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
	private void ServerRequestChangeClass(int mageIndex, int mageClass)
	{
		if (!_isHost || mageIndex < 0 || mageIndex >= _mages.Count)
			return;

		var senderId = Multiplayer.GetRemoteSenderId();
		var isAllowed = senderId == 0 || (_peerToMageIndex.TryGetValue(senderId, out var claimedIndex) && claimedIndex == mageIndex);
		if (!isAllowed)
			return;

		_mages[mageIndex].ChangeClassKeepingHealth(ParseMageClass(mageClass));
		BroadcastNetworkState();
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
	private void ServerRequestMove(int mageIndex, float x, float y, float z, float movementSpent, float facingYaw)
	{
		if (!_isHost || !IsSenderAllowedForActiveMage(mageIndex))
			return;

		var position = ClampToFallSafetyBounds(new Vector3(x, y, z));
		position.Y = Mathf.Max(position.Y, SampleTerrainHeight(position));
		position = ApplyChainRootMovement(_mages[mageIndex], position);
		_mages[mageIndex].GlobalPosition = position;
		_mages[mageIndex].ApplyNetworkState(position, _mages[mageIndex].Health, _mages[mageIndex].HitsLandedForUltimate, facingYaw);
		_movementSpentThisTurn = Mathf.Clamp(movementSpent, 0.0f, MovementBudgetForMage(_mages[mageIndex]));
		BroadcastNetworkState();
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
	private void ServerRequestSelectWeapon(int mageIndex, int weapon)
	{
		if (!_isHost || !IsSenderAllowedForActiveMage(mageIndex))
			return;

		SelectWeapon((WeaponType)weapon);
		BroadcastNetworkState();
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
	private void ServerRequestTeleport(int mageIndex, float targetX, float targetY, float targetZ)
	{
		if (!_isHost || !IsSenderAllowedForActiveMage(mageIndex) || _teleportUsedThisTurn)
			return;

		var mage = _mages[mageIndex];
		PerformTeleport(mage, new Vector3(targetX, targetY, targetZ));
		BroadcastNetworkState();
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
	private void ServerRequestFire(int mageIndex, int weapon, float yaw, float pitch, float power01)
	{
		if (!_isHost || _waitingForProjectile || !IsSenderAllowedForActiveMage(mageIndex))
			return;

		_selectedWeapon = (WeaponType)weapon;
		_yaw = yaw;
		_pitch = pitch;
		FireSelectedWeapon(power01);
		BroadcastNetworkState();
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
	private void ServerRequestGhostSpearCollisionMode(int mageIndex, bool enabled)
	{
		if (!_isHost || !_waitingForProjectile || !IsSenderAllowedForActiveMage(mageIndex))
			return;
		if (_activeProjectile == null || _activeProjectile.Kind != ProjectileKind.GhostSpear)
			return;

		ApplyGhostSpearCollisionMode(enabled);
		Rpc(nameof(ClientApplyGhostSpearCollisionMode), enabled);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
	private void ServerRequestScatterSplit(int mageIndex)
	{
		if (!_isHost || !_waitingForProjectile || !IsSenderAllowedForActiveMage(mageIndex))
			return;
		if (_activeProjectile == null || _activeProjectile.Kind != ProjectileKind.ScatterArrow)
			return;

		SplitScatterArrow();
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
	private void ServerRequestYamariRecall(int mageIndex)
	{
		if (!_isHost || _waitingForProjectile || !IsSenderAllowedForActiveMage(mageIndex) || _yamariRecallUsedThisTurn)
			return;

		var mage = _mages[mageIndex];
		if (mage.Class != MageClass.Yamari)
			return;

		UseYamariRecall(mage);
		BroadcastNetworkState();
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
	private void ServerRequestKaoriBindPulse(int mageIndex)
	{
		if (!_isHost || _waitingForProjectile || !IsSenderAllowedForActiveMage(mageIndex))
			return;

		var mage = _mages[mageIndex];
		if (mage.Class != MageClass.Kaori)
			return;

		UseKaoriBindPulse(mage);
		BroadcastNetworkState();
	}

	private bool IsSenderAllowedForActiveMage(int mageIndex)
	{
		if (mageIndex < 0 || mageIndex >= _mages.Count || _mages[mageIndex] != _activeMage)
			return false;

		var senderId = Multiplayer.GetRemoteSenderId();
		return senderId == 0 || (_peerToMageIndex.TryGetValue(senderId, out var claimedIndex) && claimedIndex == mageIndex);
	}

	private void BuildAimIndicator()
	{
		_aimRig = new Node3D { Name = "AimIndicator" };
		AddChild(_aimRig);
		CreateAimTrajectorySegments(_aimRig, _aimTrajectorySegments, new Color(0.76f, 0.9f, 1.0f), 0.96f);

		_lastAimGhostRig = new Node3D { Name = "LastLocalAimGhost" };
		AddChild(_lastAimGhostRig);
		CreateAimTrajectorySegments(_lastAimGhostRig, _lastAimGhostSegments, new Color(0.48f, 0.82f, 1.0f), 0.38f);

		_verticalAngleLabel = new Label3D
		{
			Name = "VerticalAngleLabel",
			Text = "28",
			FontSize = 22,
			PixelSize = 0.010f,
			Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
			Modulate = new Color(1f, 0.92f, 0.65f),
			OutlineModulate = new Color(0.04f, 0.03f, 0.02f),
			OutlineSize = 8,
			Position = Vector3.Zero
		};
		_aimRig.AddChild(_verticalAngleLabel);
	}

	private static void CreateAimTrajectorySegments(Node3D parent, List<MeshInstance3D> segments, Color color, float maximumOpacity)
	{
		const int segmentCount = 12;
		for (var i = 0; i < segmentCount; i++)
		{
			var progress = i / (float)(segmentCount - 1);
			var opacity = Mathf.Lerp(maximumOpacity, 0.025f, Mathf.Pow(progress, 1.35f));
			var radius = Mathf.Lerp(0.032f, 0.01f, progress);
			var materialColor = new Color(color.R, color.G, color.B, opacity);
			var segment = new MeshInstance3D
			{
				Name = $"TrajectorySegment{i:00}",
				Visible = false,
				Mesh = new CylinderMesh
				{
					TopRadius = radius,
					BottomRadius = radius,
					Height = 0.16f,
					RadialSegments = 12
				},
				MaterialOverride = new StandardMaterial3D
				{
					AlbedoColor = materialColor,
					Metallic = 1.0f,
					MetallicSpecular = 0.92f,
					Roughness = Mathf.Lerp(0.06f, 0.18f, progress),
					EmissionEnabled = true,
					Emission = color,
					EmissionEnergyMultiplier = Mathf.Lerp(0.42f, 0.06f, progress),
					Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
					CullMode = BaseMaterial3D.CullModeEnum.Disabled
				}
			};
			parent.AddChild(segment);
			segments.Add(segment);
		}
	}

	private void BuildTeleportTargetMarker()
	{
		_teleportTargetMarker = new MeshInstance3D
		{
			Name = "TeleportTargetMarker",
			Visible = false,
			Mesh = new CylinderMesh
			{
				TopRadius = 0.9f,
				BottomRadius = 0.9f,
				Height = 0.035f,
				RadialSegments = 64
			},
			MaterialOverride = new StandardMaterial3D
			{
				AlbedoColor = new Color(0.12f, 0.85f, 1.0f, 0.42f),
				EmissionEnabled = true,
				Emission = new Color(0.05f, 0.72f, 1.0f),
				EmissionEnergyMultiplier = 1.4f,
				Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
				ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
			}
		};
		AddChild(_teleportTargetMarker);
	}

	private void UpdateAimIndicator()
	{
		_aimRig.Visible = IsLocalTurn && _aimMode;
		_lastAimGhostRig.Visible =
			IsLocalTurn &&
			_aimMode &&
			_lastAimGhostVisibleThisTurn &&
			_lastLocalAimOffsets.Count >= 2;

		if (_aimRig.Visible)
		{
			var points = BuildAimTrajectoryPoints();
			UpdateAimTrajectorySegments(_aimTrajectorySegments, points);
			_verticalAngleLabel.GlobalPosition = points.Count > 0
				? points[0] + Vector3.Up * 0.32f + Vector3.Right * 0.34f
				: LocalMage.GlobalPosition + Vector3.Up * 2.2f;
		}

		if (_lastAimGhostRig.Visible)
		{
			var origin = AimGuideBasePosition(LocalMage);
			var ghostPoints = new List<Vector3>(_lastLocalAimOffsets.Count);
			foreach (var offset in _lastLocalAimOffsets)
				ghostPoints.Add(origin + offset);
			UpdateAimTrajectorySegments(_lastAimGhostSegments, ghostPoints);
		}

		_verticalAngleLabel.Text = $"{_pitch:0}";
	}

	private List<Vector3> BuildAimTrajectoryPoints()
	{
		const int segmentCount = 12;
		var direction = LaunchDirection(LocalMage);
		var start = ProjectileSpawnPosition(LocalMage, direction);
		var points = new List<Vector3>(segmentCount * 2);
		for (var i = 0; i < segmentCount; i++)
		{
			var progress = i / (float)(segmentCount - 1);
			var dashStart = start + direction * (i * 0.29f);
			var dashLength = Mathf.Lerp(0.19f, 0.08f, progress);
			points.Add(dashStart);
			points.Add(dashStart + direction * dashLength);
		}
		return points;
	}

	private static void UpdateAimTrajectorySegments(List<MeshInstance3D> segments, IReadOnlyList<Vector3> points)
	{
		var activeSegments = Mathf.Min(segments.Count, points.Count / 2);
		for (var i = 0; i < segments.Count; i++)
		{
			var segment = segments[i];
			segment.Visible = i < activeSegments;
			if (!segment.Visible)
				continue;

			var from = points[i * 2];
			var to = points[i * 2 + 1];
			var delta = to - from;
			var length = delta.Length();
			if (length < 0.002f)
			{
				segment.Visible = false;
				continue;
			}

			segment.GlobalPosition = from + delta * 0.5f;
			segment.GlobalBasis = Basis.Identity;
			if (segment.Mesh is CylinderMesh cylinder)
				cylinder.Height = length;
			segment.LookAt(to, Vector3.Up);
			segment.RotateObjectLocal(Vector3.Right, Mathf.DegToRad(90.0f));
		}
	}

	private void CaptureLastLocalAimGhost()
	{
		var origin = AimGuideBasePosition(LocalMage);
		var points = BuildAimTrajectoryPoints();
		_lastLocalAimOffsets.Clear();
		foreach (var point in points)
			_lastLocalAimOffsets.Add(point - origin);
		_lastAimGhostPending = _lastLocalAimOffsets.Count >= 2;
	}

	private void BeginLocalAimGhostTurn()
	{
		if (!_lastAimGhostPending)
			return;

		_lastAimGhostPending = false;
		_lastAimGhostVisibleThisTurn = _lastLocalAimOffsets.Count >= 2;
	}

	private void EndLocalAimGhostTurn()
	{
		_lastAimGhostVisibleThisTurn = false;
		if (!_lastAimGhostPending)
			_lastLocalAimOffsets.Clear();
	}

	private void UpdateUi()
	{
		UpdateWindIndicator();
		UpdateSkillSlotLabels();
		_powerBar.Value = _power01 * 100.0f;
		_powerPercentLabel.Text = $"{Mathf.RoundToInt(_power01 * 100.0f)}%";
		UpdateLastPowerMarker();
		_movementBar.MaxValue = MovementBudgetForMage(LocalMage);
		_movementBar.Value = _movementSpentThisTurn;
		UpdateSkillSlotStyles();
		if (_scatterSplitHintLabel != null)
		{
			_scatterSplitHintLabel.Visible = IsLocalTurn &&
				_waitingForProjectile &&
				_activeProjectile?.Kind == ProjectileKind.ScatterArrow;
		}
	}

	private void UpdateLastPowerMarker()
	{
		if (_lastPowerMarker == null || _powerBarFrame == null)
			return;

		if (_lastLocalPower01 < 0.0f)
		{
			_lastPowerMarker.Visible = false;
			return;
		}

		var width = Mathf.Max(1.0f, _powerBarFrame.Size.X);
		var markerWidth = Mathf.Max(1.0f, _lastPowerMarker.Size.X);
		var x = Mathf.Clamp(_lastLocalPower01, 0.0f, 1.0f) * width - markerWidth * 0.5f;
		_lastPowerMarker.Position = new Vector2(Mathf.Clamp(x, 0.0f, width - markerWidth), -1.0f);
		_lastPowerMarker.Size = new Vector2(markerWidth, Mathf.Max(24.0f, _powerBarFrame.Size.Y));
		_lastPowerMarker.Visible = true;
	}

	private void UpdateWindIndicator()
	{
		if (_windGauge == null)
			return;

		var strength01 = Mathf.Clamp(_windAcceleration.Length() / WindGaugeMaxStrength, 0.0f, 1.0f);
		_windGauge.Strength01 = strength01;
		_windGauge.Wind = CameraRelativeWindForHud();
	}

	private Vector3 CameraRelativeWindForHud()
	{
		if (_camera == null)
			return _windAcceleration;

		var horizontalWind = new Vector3(_windAcceleration.X, 0.0f, _windAcceleration.Z);
		if (horizontalWind.LengthSquared() < 0.001f)
			return new Vector3(0.0f, _windAcceleration.Y, 0.0f);

		var cameraRight = _camera.GlobalTransform.Basis.X;
		cameraRight.Y = 0.0f;
		cameraRight = cameraRight.LengthSquared() > 0.001f ? cameraRight.Normalized() : Vector3.Right;

		var cameraForward = -_camera.GlobalTransform.Basis.Z;
		cameraForward.Y = 0.0f;
		cameraForward = cameraForward.LengthSquared() > 0.001f ? cameraForward.Normalized() : Vector3.Forward;

		var screenX = horizontalWind.Dot(cameraRight);
		var screenY = -horizontalWind.Dot(cameraForward);
		return new Vector3(screenX, _windAcceleration.Y, screenY);
	}

	private string BuildHealthSummary()
	{
		var summary = "";

		for (var i = 0; i < _mages.Count; i++)
		{
			var mage = _mages[i];
			if (i > 0)
				summary += " | ";

			summary += $"{mage.DisplayName}: {(mage.IsAlive ? mage.Health.ToString() : "KO")}";
		}

		return summary;
	}

	private PanelContainer CreateSkillSlot(string key, string skillName, Color accent)
	{
		var panel = new PanelContainer
		{
			CustomMinimumSize = new Vector2(118, 58)
		};

		var margin = new MarginContainer();
		margin.AddThemeConstantOverride("margin_left", 9);
		margin.AddThemeConstantOverride("margin_top", 6);
		margin.AddThemeConstantOverride("margin_right", 9);
		margin.AddThemeConstantOverride("margin_bottom", 6);
		panel.AddChild(margin);

		var box = new VBoxContainer();
		margin.AddChild(box);

		var keyLabel = new Label { Text = key };
		keyLabel.AddThemeFontSizeOverride("font_size", 18);
		keyLabel.AddThemeColorOverride("font_color", accent);

		var nameLabel = new Label { Text = skillName };
		nameLabel.AddThemeFontSizeOverride("font_size", 15);

		box.AddChild(keyLabel);
		box.AddChild(nameLabel);
		return panel;
	}

	private void UpdateSkillSlotStyles()
	{
		StyleSkillSlot(_teleportSlot, _teleportTargeting, IsLocalTurn && !_teleportUsedThisTurn);
		StyleSkillSlot(_sparkSlot, _selectedWeapon == WeaponType.Spark, true);
		StyleSkillSlot(_meteorSlot, _selectedWeapon == WeaponType.Meteor, true);
		StyleSkillSlot(_infernoSlot, _selectedWeapon == WeaponType.Inferno, true);
		var utilityEnabled = CanSelectUtilitySkill();
		StyleSkillSlot(_utilitySlot, utilityEnabled && _selectedWeapon == WeaponType.Utility, utilityEnabled);
	}

	private void UpdateSkillSlotLabels()
	{
		if (_sparkSlot == null)
			return;

		var definition = MageDefinitions.Get(LocalMage.Class);
		SetSkillSlotText(_sparkSlot, "1", definition.Skill(WeaponType.Spark).Label);
		SetSkillSlotText(_meteorSlot, "2", definition.Skill(WeaponType.Meteor).Label);
		SetSkillSlotText(_infernoSlot, "3", definition.Skill(WeaponType.Inferno).Label);
		var utilityLabel = definition.TryGetSkill(WeaponType.Utility, out var utility) ? utility.Label : "-";
		if (LocalMage.Class == MageClass.Dalia)
			utilityLabel = $"{utilityLabel} ({Mathf.Max(0, DaliaMeleeChargesPerTurn - _daliaMeleeUsesThisTurn)})";
		SetSkillSlotText(_utilitySlot, "4", utilityLabel);
	}

	private bool CanSelectUtilitySkill()
	{
		var definition = MageDefinitions.Get(LocalMage.Class);
		if (!definition.TryGetSkill(WeaponType.Utility, out var skill))
			return false;

		if (skill.Pattern == SkillPattern.BindPulse)
			return _networkEnabled && !_isHost ? LocalMage.Class == MageClass.Kaori : FindUsableKaoriBind(LocalMage) != null;

		if (LocalMage.Class == MageClass.Yamari)
			return _networkEnabled && !_isHost ? !_yamariRecallUsedThisTurn : !_yamariRecallUsedThisTurn && HasRecallSpear(LocalMage);
		if (LocalMage.Class == MageClass.Dalia)
			return _daliaMeleeUsesThisTurn < DaliaMeleeChargesPerTurn;

		return true;
	}

	private static void SetSkillSlotText(PanelContainer slot, string key, string skillName)
	{
		if (slot.GetChildOrNull<MarginContainer>(0) is not { } margin ||
			margin.GetChildOrNull<VBoxContainer>(0) is not { } box ||
			box.GetChildCount() < 2)
			return;

		if (box.GetChild(0) is Label keyLabel)
			keyLabel.Text = key;
		if (box.GetChild(1) is Label nameLabel)
			nameLabel.Text = skillName;
	}

	private static void StyleSkillSlot(PanelContainer slot, bool selected, bool enabled)
	{
		var style = new StyleBoxFlat
		{
			BgColor = selected ? new Color(0.36f, 0.25f, 0.08f, 0.92f) : new Color(0.05f, 0.055f, 0.065f, enabled ? 0.86f : 0.42f),
			BorderColor = selected ? new Color(1.0f, 0.78f, 0.18f) : new Color(0.35f, 0.38f, 0.42f, enabled ? 0.85f : 0.35f),
			BorderWidthLeft = selected ? 3 : 1,
			BorderWidthTop = selected ? 3 : 1,
			BorderWidthRight = selected ? 3 : 1,
			BorderWidthBottom = selected ? 3 : 1,
			CornerRadiusTopLeft = 6,
			CornerRadiusTopRight = 6,
			CornerRadiusBottomLeft = 6,
			CornerRadiusBottomRight = 6
		};
		slot.AddThemeStyleboxOverride("panel", style);
		slot.Modulate = enabled ? Colors.White : new Color(1, 1, 1, 0.45f);
	}

	private void SetupInputActions()
	{
		EnsureKeyAction("move_forward", Key.W);
		EnsureKeyAction("move_back", Key.S);
		EnsureKeyAction("move_left", Key.A);
		EnsureKeyAction("move_right", Key.D);
		EnsureKeyAction("enter_aim", Key.F);
		EnsureKeyAction("skill_teleport", Key.Q);
		EnsureKeyAction("jump", Key.Space);
		EnsureKeyAction("charge_fire", Key.Space);
		EnsureKeyAction("weapon_1", Key.Key1);
		EnsureKeyAction("weapon_2", Key.Key2);
		EnsureKeyAction("weapon_3", Key.Key3);
		EnsureKeyAction("weapon_4", Key.Key4);
	}

	private static void EnsureKeyAction(string action, Key key)
	{
		if (!InputMap.HasAction(action))
			InputMap.AddAction(action);

		var input = new InputEventKey { Keycode = key };
		InputMap.ActionAddEvent(action, input);
	}

	private static Vector2 InputVector(string negativeX, string positiveX, string negativeY, string positiveY)
	{
		return new Vector2(
			Input.GetActionStrength(positiveX) - Input.GetActionStrength(negativeX),
			Input.GetActionStrength(positiveY) - Input.GetActionStrength(negativeY));
	}

	private static Vector2 LeftStick()
	{
		return Deadzone(new Vector2(Input.GetJoyAxis(0, (JoyAxis)0), Input.GetJoyAxis(0, (JoyAxis)1)));
	}

	private static Vector2 RightStick()
	{
		return Deadzone(new Vector2(Input.GetJoyAxis(0, (JoyAxis)2), Input.GetJoyAxis(0, (JoyAxis)3)));
	}

	private static Vector2 Deadzone(Vector2 value)
	{
		return value.Length() < StickDeadzone ? Vector2.Zero : value;
	}

	private static MageController.ViewOverride ViewOverrideFromMovement(Vector2 move)
	{
		if (move.LengthSquared() < 0.001f)
			return MageController.ViewOverride.Auto;

		if (Mathf.Abs(move.Y) >= Mathf.Abs(move.X))
			return move.Y < 0.0f ? MageController.ViewOverride.Back : MageController.ViewOverride.Front;

		return move.X < 0.0f ? MageController.ViewOverride.SideLeft : MageController.ViewOverride.SideRight;
	}

	private void RegisterNorthResetTap(ref ulong lastTapMs)
	{
		var now = Time.GetTicksMsec();
		if (now - lastTapMs <= DoubleTapMs)
		{
			ResetCameraToNorth();
			lastTapMs = 0;
			return;
		}

		lastTapMs = now;
	}

	private void ResetCameraToNorth()
	{
		_cameraYaw = Mathf.Wrap(LocalMage.FacingYaw + 180.0f, -180.0f, 180.0f);
		_cameraPitch = DefaultCameraPitch;
		_localViewOverride = MageController.ViewOverride.Auto;
	}

	private static bool RightTriggerPressed()
	{
		return Input.GetJoyAxis(0, (JoyAxis)5) > 0.35f;
	}

	private bool PadButtonJustPressed(int button, ref bool previous)
	{
		var current = Input.IsJoyButtonPressed(0, (JoyButton)button);
		var justPressed = current && !previous;
		previous = current;
		return justPressed;
	}

	private static float WrapDegrees(float degrees)
	{
		return Mathf.Wrap(degrees, -180.0f, 180.0f);
	}

	private static MageClass ParseMageClass(int value)
	{
		return Enum.IsDefined(typeof(MageClass), value) ? (MageClass)value : MageClass.Nydus;
	}

	private static MatchMode ParseMatchMode(int value)
	{
		return Enum.IsDefined(typeof(MatchMode), value) ? (MatchMode)value : MatchMode.FreeForAll;
	}

	private bool AreAllies(MageController a, MageController b)
	{
		return _selectedMatchMode == MatchMode.Teams && a != b && NormalizeTeam(a.Team) == NormalizeTeam(b.Team);
	}

	private static Vector3 ClampToArena(Vector3 position)
	{
		return ClampToEllipse(position, ArenaGroundRadiusX - 0.8f, ArenaGroundRadiusZ - 0.8f);
	}

	private static Vector3 ClampToFallSafetyBounds(Vector3 position)
	{
		return ClampToEllipse(
			position,
			ArenaGroundRadiusX + ArenaFallSafetyMargin,
			ArenaGroundRadiusZ + ArenaFallSafetyMargin);
	}

	private static bool IsOutsideEllipse(Vector3 position, float radiusX, float radiusZ)
	{
		var normalizedX = position.X / radiusX;
		var normalizedZ = position.Z / radiusZ;
		return normalizedX * normalizedX + normalizedZ * normalizedZ >= 1.0f;
	}

	private static Vector3 ClampToEllipse(Vector3 position, float radiusX, float radiusZ)
	{
		var normalized = new Vector2(position.X / radiusX, position.Z / radiusZ);
		if (normalized.LengthSquared() <= 1.0f)
			return position;

		var scale = 1.0f / normalized.Length();
		position.X *= scale;
		position.Z *= scale;
		return position;
	}
}

public partial class WindGauge : Control
{
	private float _strength01;
	private Vector3 _wind;

	public float Strength01
	{
		get => _strength01;
		set
		{
			var clamped = Mathf.Clamp(value, 0.0f, 1.0f);
			if (Mathf.IsEqualApprox(_strength01, clamped))
				return;

			_strength01 = clamped;
			QueueRedraw();
		}
	}

	public Vector3 Wind
	{
		get => _wind;
		set
		{
			if (_wind.IsEqualApprox(value))
				return;

			_wind = value;
			QueueRedraw();
		}
	}

	public override void _Draw()
	{
		var center = Size * 0.5f;
		var radius = Mathf.Min(Size.X, Size.Y) * 0.5f - 10.0f;
		var ringWidth = 10.0f;
		var start = -Mathf.Pi * 0.5f;
		var end = start + Mathf.Tau * _strength01;

		DrawCircle(center, radius + 7.0f, new Color(0.02f, 0.025f, 0.03f, 0.72f));
		DrawCircle(center, radius - ringWidth * 0.55f, new Color(0.03f, 0.04f, 0.05f, 0.78f));
		DrawArc(center, radius, 0.0f, Mathf.Tau, 96, new Color(0.25f, 0.3f, 0.35f, 0.8f), ringWidth, true);

		if (_strength01 > 0.001f)
		{
			var color = new Color(
				Mathf.Lerp(0.2f, 1.0f, _strength01),
				Mathf.Lerp(0.78f, 0.34f, _strength01),
				Mathf.Lerp(1.0f, 0.1f, _strength01),
				1.0f);
			DrawArc(center, radius, start, end, 96, color, ringWidth, true);
		}

		DrawArc(center, radius + 7.0f, 0.0f, Mathf.Tau, 96, new Color(0.62f, 0.72f, 0.82f, 0.55f), 1.5f, true);
		DrawArrow(center, radius);
	}

	private void DrawArrow(Vector2 center, float radius)
	{
		var horizontal = new Vector2(_wind.X, _wind.Z);
		if (horizontal.LengthSquared() < 0.001f)
		{
			DrawCircle(center + new Vector2(2.5f, 3.0f), 13.0f, new Color(0, 0, 0, 0.35f));
			DrawCircle(center, 12.0f, new Color(0.18f, 0.58f, 0.82f, 0.95f));
			DrawCircle(center + new Vector2(-3.0f, -4.0f), 4.8f, new Color(0.72f, 0.94f, 1.0f, 0.9f));
			return;
		}

		var direction = new Vector2(horizontal.X, horizontal.Y).Normalized();
		var perpendicular = new Vector2(-direction.Y, direction.X);
		var verticalLift = Mathf.Clamp(_wind.Y / 4.2f, -1.0f, 1.0f);
		var length = Mathf.Lerp(radius * 0.52f, radius * 0.72f, _strength01);
		var shaftHalfWidth = Mathf.Lerp(4.8f, 6.8f, _strength01);
		var headLength = Mathf.Lerp(17.0f, 22.0f, _strength01);
		var headHalfWidth = Mathf.Lerp(13.0f, 17.0f, _strength01);
		var baseCenter = center - direction * (length * 0.44f);
		var shaftEnd = center + direction * (length * 0.22f);
		var tip = center + direction * (length * 0.62f) - new Vector2(0.0f, verticalLift * 6.0f);
		var bevel = new Vector2(3.5f, 4.5f);

		var shadow = new Vector2(3.5f, 4.5f);
		DrawColoredPolygon(new[]
		{
			baseCenter - perpendicular * shaftHalfWidth + shadow,
			shaftEnd - perpendicular * shaftHalfWidth + shadow,
			shaftEnd - perpendicular * headHalfWidth + shadow,
			tip + shadow,
			shaftEnd + perpendicular * headHalfWidth + shadow,
			shaftEnd + perpendicular * shaftHalfWidth + shadow,
			baseCenter + perpendicular * shaftHalfWidth + shadow
		}, new Color(0, 0, 0, 0.38f));

		var sideColor = new Color(0.05f, 0.32f, 0.52f, 0.96f);
		var faceColor = new Color(
			Mathf.Lerp(0.22f, 1.0f, _strength01),
			Mathf.Lerp(0.78f, 0.46f, _strength01),
			Mathf.Lerp(1.0f, 0.18f, _strength01),
			1.0f);
		var highlightColor = new Color(0.82f, 0.96f, 1.0f, 0.75f);

		DrawColoredPolygon(new[]
		{
			baseCenter - perpendicular * shaftHalfWidth,
			shaftEnd - perpendicular * shaftHalfWidth,
			shaftEnd - perpendicular * headHalfWidth,
			tip,
			shaftEnd + perpendicular * headHalfWidth,
			shaftEnd + perpendicular * shaftHalfWidth,
			baseCenter + perpendicular * shaftHalfWidth
		}, faceColor);

		DrawColoredPolygon(new[]
		{
			shaftEnd + perpendicular * headHalfWidth,
			tip,
			tip + bevel,
			shaftEnd + perpendicular * headHalfWidth + bevel
		}, sideColor);
		DrawColoredPolygon(new[]
		{
			baseCenter + perpendicular * shaftHalfWidth,
			shaftEnd + perpendicular * shaftHalfWidth,
			shaftEnd + perpendicular * shaftHalfWidth + bevel,
			baseCenter + perpendicular * shaftHalfWidth + bevel
		}, sideColor);

		DrawLine(baseCenter - perpendicular * (shaftHalfWidth * 0.42f), shaftEnd - perpendicular * (shaftHalfWidth * 0.42f), highlightColor, 2.2f, true);
		DrawLine(shaftEnd - perpendicular * (headHalfWidth * 0.42f), tip - direction * (headLength * 0.24f), highlightColor, 2.0f, true);
	}
}

public partial class VerticalValueBar : Control
{
	private double _value;

	public double MinValue { get; set; }
	public double MaxValue { get; set; } = 1.0;

	public double Value
	{
		get => _value;
		set
		{
			var clamped = Mathf.Clamp(value, MinValue, MaxValue);
			if (Mathf.IsEqualApprox((float)_value, (float)clamped))
				return;

			_value = clamped;
			QueueRedraw();
		}
	}

	public override void _Draw()
	{
		var frame = new Rect2(Vector2.Zero, Size);
		var fill01 = MaxValue <= MinValue ? 0.0f : Mathf.Clamp((float)((Value - MinValue) / (MaxValue - MinValue)), 0.0f, 1.0f);
		var fillHeight = Size.Y * fill01;
		var fill = new Rect2(0.0f, Size.Y - fillHeight, Size.X, fillHeight);

		DrawRect(frame, new Color(0.035f, 0.04f, 0.05f, 0.82f), true);
		DrawRect(fill, new Color(0.18f, 0.62f, 1.0f, 0.92f), true);
		DrawRect(frame, new Color(0.7f, 0.78f, 0.86f, 0.72f), false, 1.5f);
	}
}
