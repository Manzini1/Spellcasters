using System;
using System.Collections.Generic;
using Godot;

namespace Spellcasters;

public partial class Main : Node3D
{
	private const float ArenaHalfSize = 60.0f;
	private const float MinPower = 0.8f;
	private const float MaxPower = 46.0f;
	private const float PowerCurveExponent = 1.35f;
	private const float ChargeSeconds = 3.0f;
	private const float MoveSpeed = 5.0f;
	private const float MovementBudgetPerTurn = 18.0f;
	private const float JumpVelocity = 7.2f;
	private const float PlayerGravity = 18.0f;
	private const float MaxStepUp = 0.42f;
	private const float TeleportRange = 14.0f;
	private const float TeleportMarkerNudgeSpeed = 10.0f;
	private const float MouseLookSensitivity = 0.12f;
	private const float MouseAimSensitivity = 0.09f;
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
	private const float ChillMovePenaltyPerStack = 0.10f;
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
	private Projectile? _activeProjectile;
	private Node3D? _cinematicCameraTarget;
	private Vector3 _cinematicCameraVelocity;
	private Vector3 _impactCameraPosition;
	private Vector3 _impactCameraBackDirection = Vector3.Back;
	private float _impactCameraTimeRemaining;

	private Label _networkStatusLabel = null!;
	private Label _teamRosterLabel = null!;
	private Label _characterTeamRosterLabel = null!;
	private LineEdit _joinIpInput = null!;
	private LineEdit _playerNameInput = null!;
	private Control _characterSelectMenu = null!;
	private Control _mainMenu = null!;
	private Control _settingsMenu = null!;
	private Control _gameHud = null!;
	private Control _matchOverlay = null!;
	private Label _matchOverlayLabel = null!;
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
	private HSlider _musicVolumeSlider = null!;
	private HSlider _sfxVolumeSlider = null!;
	private AudioStreamPlayer _musicPlayer = null!;
	private Control _powerBarFrame = null!;
	private Label _powerPercentLabel = null!;
	private ColorRect _lastPowerMarker = null!;
	private Node3D _aimRig = null!;
	private MeshInstance3D _aimNeedle = null!;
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
	private bool _yamariRecallUsedThisTurn;
	private MageClass _selectedMageClass = MageClass.Nydus;
	private MatchMode _selectedMatchMode = MatchMode.FreeForAll;
	private PendingStartAction _pendingStartAction = PendingStartAction.None;
	private int _selectedTeam;
	private Vector2 _mouseDelta;
	private Vector3 _windAcceleration;
	private Vector3 _teleportTargetPosition;
	private MageController.ViewOverride _localViewOverride = MageController.ViewOverride.Auto;
	private readonly List<MageController> _mages = new();
	private readonly List<HillDef> _hills = new();
	private readonly List<PlatformDef> _platforms = new();
	private readonly List<PitHoleDef> _pitHoles = new();
	private readonly List<PoisonPoolState> _poisonPools = new();
	private readonly List<KaoriBindState> _kaoriBinds = new();
	private readonly List<PersistentSpearState> _persistentSpears = new();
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
			return Mathf.Abs(position.X - Center.X) <= Size.X * 0.5f &&
				   Mathf.Abs(position.Z - Center.Z) <= Size.Z * 0.5f;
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
		public PoisonPoolState(Vector3 position, MageController owner, int damagePerRound, float radius, int roundsRemaining)
		{
			Position = position;
			Owner = owner;
			DamagePerRound = damagePerRound;
			Radius = radius;
			RoundsRemaining = roundsRemaining;
		}

		public Vector3 Position { get; }
		public MageController Owner { get; }
		public int DamagePerRound { get; }
		public float Radius { get; }
		public int RoundsRemaining { get; set; }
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

	private MageController LocalMage => _localMageIndex >= 0 && _localMageIndex < _mages.Count ? _mages[_localMageIndex] : _player;
	private bool IsLocalTurn => _activeMage == LocalMage;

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

	public override void _UnhandledInput(InputEvent @event)
	{
		if (!_gameStarted)
			return;

		if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
		{
			ToggleInGameSettings();
			return;
		}

		if (_settingsMenu.Visible)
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
		_localMageMovedThisFrame = false;
		_localViewOverride = MageController.ViewOverride.Auto;

		if (!_gameStarted)
		{
			UpdateMageSpriteViews();
			_mouseDelta = Vector2.Zero;
			return;
		}

		if (_settingsMenu.Visible)
		{
			UpdateUi();
			UpdateMageSpriteViews();
			_mouseDelta = Vector2.Zero;
			return;
		}

		if (PadButtonJustPressed((int)JoyButton.RightStick, ref _lastPadR3))
			RegisterNorthResetTap(ref _lastR3ClickMs);

		if (!IsLocalTurn && !_matchOver && _activeProjectile == null && _cinematicCameraTarget == null)
			ProcessSpectatorCameraLook(step);

		UpdateCamera(step);
		UpdateProjectileWaitWatchdog(step);
		ProcessScatterSplitInput();
		ProcessGhostSpearToggleInput();

		if (!_waitingForProjectile && !_matchOver)
		{
			if (IsLocalTurn)
				ProcessPlayerTurn(step);
			else if (ShouldDriveNpcTurn())
				ProcessNpcTurn(step);
		}

		CheckPitFalls();
		UpdateKaoriBindVisuals();
		UpdateUi();
		UpdateAimIndicator();
		UpdateMageSpriteViews();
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

	private void ProcessMovement(float delta)
	{
		var localMage = LocalMage;
		var previousPosition = localMage.GlobalPosition;
		var previousFacingYaw = localMage.FacingYaw;
		var move = InputVector("move_left", "move_right", "move_forward", "move_back");
		move += LeftStick();
		move = move.Length() > 1.0f ? move.Normalized() : move;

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
			var movementRemaining = Mathf.Max(0.0f, movementBudget - _movementSpentThisTurn);
			if (movementRemaining > 0.0f)
			{
				var distance = Mathf.Min(MoveSpeed * ChillMovementModifier(localMage) * delta, movementRemaining);
				var desiredPosition = ClampToArena(localMage.GlobalPosition + direction * distance);
				var desiredGround = SampleTerrainHeight(desiredPosition);

				if (!_localGrounded || desiredGround <= localMage.GlobalPosition.Y + MaxStepUp)
				{
					desiredPosition.Y = localMage.GlobalPosition.Y;
					desiredPosition = ApplyChainRootMovement(localMage, desiredPosition);
					localMage.GlobalPosition = desiredPosition;
					_movementSpentThisTurn += previousPosition.DistanceTo(new Vector3(localMage.GlobalPosition.X, previousPosition.Y, localMage.GlobalPosition.Z));
				}
			}
		}

		ApplyLocalVerticalMotion(localMage, delta);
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
			position.Y = ground;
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

		for (var yawOffset = -12.0f; yawOffset <= 12.01f; yawOffset += 2.0f)
		{
			for (var pitch = 12.0f; pitch <= 69.01f; pitch += 3.0f)
			{
				for (var power = 0.28f; power <= 1.001f; power += 0.05f)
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
		}

		var coarseYaw = bestYaw;
		var coarsePitch = bestPitch;
		var coarsePower = bestPower;
		for (var yawOffset = -2.0f; yawOffset <= 2.001f; yawOffset += 0.4f)
		{
			for (var pitchOffset = -3.0f; pitchOffset <= 3.001f; pitchOffset += 0.6f)
			{
				for (var powerOffset = -0.05f; powerOffset <= 0.0501f; powerOffset += 0.01f)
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

		var influence01 = Mathf.Clamp(horizontalWind.Length() / 6.4f, 0.0f, 1.0f);
		var maxTurn = Mathf.DegToRad(30.0f) * influence01 * delta;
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
			_lastLocalPower01 = Mathf.Clamp(power01, 0.0f, 1.0f);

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
		if (_shotsRemainingInTurn <= 0)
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
			: FindMageInSplash(impactPosition, 1.15f, owner);
		var damage = MageDefinitions.Get(owner.Class).Skill(weapon).Damage * 5;
		GameDebugLog.Info("MARKER_STORM", $"ResolveIceMarkerStorm hitMage={(hitMage?.DisplayName ?? "none")} direct={(hitMage == directMarkerHit)} damage={damage}");
		if (hitMage != null)
		{
			hitMage.TakeDamage(damage);
			ApplyChillStacks(owner, hitMage, 2);
			owner.RegisterHit(weapon);
			SpawnHitEffects(impactPosition, damage);
		}
		else
		{
			SpawnExplosionSplash(impactPosition);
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

	private MageController? FindMageInSplash(Vector3 impactPosition, float radius, MageController owner, bool includeAllies = false)
	{
		MageController? best = null;
		var bestDistance = float.MaxValue;
		foreach (var mage in _mages)
		{
			if (mage == owner || !mage.IsAlive || (!includeAllies && AreAllies(owner, mage)))
				continue;

			var probe = mage.GlobalPosition + Vector3.Up * 1.0f;
			var distance = probe.DistanceTo(impactPosition);
			if (distance > radius || distance >= bestDistance)
				continue;

			best = mage;
			bestDistance = distance;
		}

		return best;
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
				SpawnHitEffects(projectile.GlobalPosition, impactDamage);
			}

			SpawnPoisonPool(projectile.GlobalPosition, projectile.OwnerMage, projectile.Damage);
			if (_networkEnabled && _isHost)
			{
				Rpc(nameof(ClientSpawnPoisonPool), projectile.GlobalPosition.X, projectile.GlobalPosition.Y, projectile.GlobalPosition.Z);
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
			SpawnHitEffects(projectile.GlobalPosition, projectile.Damage);
		}
		else
		{
			SpawnExplosionSplash(projectile.GlobalPosition);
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
			case ProjectileKind.IceShard:
				radius = 1.25f;
				damage = 4;
				return true;
			case ProjectileKind.ScatterFragment:
				radius = 0.85f;
				damage = 2;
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
			Spread = 48.0f,
			InitialVelocityMin = 0.65f,
			InitialVelocityMax = 1.75f,
			Gravity = new Vector3(0.0f, 0.35f, 0.0f),
			ScaleMin = 0.35f,
			ScaleMax = 1.25f,
			Color = new Color(1.0f, 0.28f, 0.04f, 0.86f)
		};

		var particles = new GpuParticles3D
		{
			Name = "BurnFlames",
			Position = new Vector3(0.0f, 0.72f, 0.0f),
			Amount = 44,
			Lifetime = 0.72,
			Emitting = true,
			DrawPass1 = new SphereMesh { Radius = 0.045f, Height = 0.09f },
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

	private void SpawnPoisonPool(Vector3 impactPosition, MageController owner, int damagePerRound)
	{
		var position = ClampToArena(impactPosition);
		position.Y = SampleTeleportLandingHeight(position);
		const float radius = 3.2f;
		const int rounds = 3;
		_poisonPools.Add(new PoisonPoolState(position, owner, damagePerRound, radius, rounds));
		SpawnPoisonPoolVisual(position, radius);
		GameDebugLog.Info("POISON", $"Pool spawned owner={owner.DisplayName}/{owner.Class} position={GameDebugLog.V(position)} damage={damagePerRound} radius={radius:0.0} rounds={rounds}");
	}

	private void SpawnPoisonPoolVisual(Vector3 position, float radius)
	{
		var pool = new MeshInstance3D
		{
			Name = "PoisonPool",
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
			AlbedoColor = new Color(0.24f, 0.9f, 0.12f, 0.42f),
			EmissionEnabled = true,
			Emission = new Color(0.18f, 0.88f, 0.08f),
			EmissionEnergyMultiplier = 1.9f,
			Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
			ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
		};
		pool.MaterialOverride = material;

		var tween = CreateTween();
		tween.SetParallel(true);
		tween.TweenProperty(pool, "scale", new Vector3(1.08f, 1.0f, 1.08f), 0.55f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
		TweenMaterialAlpha(tween, material, 0.0f, 9.0f, 7.5f);
		tween.Finished += pool.QueueFree;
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

			mage.TakeDamage(pool.DamagePerRound);
			SpawnDamageText(mage.GlobalPosition + Vector3.Up * 1.35f, pool.DamagePerRound);
			GameDebugLog.Info("POISON", $"Turn start tick hit={mage.DisplayName}/{mage.Class} damage={pool.DamagePerRound} roundsLeft={pool.RoundsRemaining}");

			if (!mage.IsAlive)
				break;
		}

		TryFinishMatch();
		BroadcastNetworkState();
		return mage.IsAlive;
	}

	private void AdvancePoisonPools()
	{
		for (var i = _poisonPools.Count - 1; i >= 0; i--)
		{
			_poisonPools[i].RoundsRemaining--;
			if (_poisonPools[i].RoundsRemaining <= 0)
				_poisonPools.RemoveAt(i);
		}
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
		SpawnExplosionSplash(impact);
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
			: FindMageInSplash(impact, 2.1f, projectile.OwnerMage, true);

		SpawnExplosionSplash(impact);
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
			SpawnHitEffects(impact, damage);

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
			SpawnExplosionSplash(impact);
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
		var desired = ClampToArena(start + direction * distance);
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

		desired = ClampToArena(desired);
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
			if (IsInPitHole(targetPosition))
				KillMageByPit(mage);

			if (_networkEnabled && _isHost)
				BroadcastNetworkState();
		};
	}

	private void CheckPitFalls()
	{
		if (_pitHoles.Count == 0 || _matchOver || (_networkEnabled && !_isHost))
			return;

		foreach (var mage in _mages)
		{
			if (!mage.IsAlive)
				continue;

			if (IsInPitHole(mage.GlobalPosition))
				KillMageByPit(mage);
		}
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
		var pitCenter = TryGetPitHole(start, out var pit)
			? new Vector3(pit.Center.X, start.Y, pit.Center.Y)
			: start;
		var bottom = new Vector3(pitCenter.X, -PitDepth + 0.4f, pitCenter.Z);
		GameDebugLog.Info("PIT", $"Mage falling into pit mage={mage.DisplayName}/{mage.Class} from={GameDebugLog.V(start)} bottom={GameDebugLog.V(bottom)}");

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
			ShowTemporaryMatchMessage($"{mage.DisplayName} caiu no buraco", 2.1);
			GameDebugLog.Info("PIT", $"Mage killed by pit mage={mage.DisplayName}/{mage.Class} position={GameDebugLog.V(mage.GlobalPosition)}");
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
			SpawnHitEffects(impact, damage);
			UpdateNamelessMarkVisual(hitMage, markCount);
			GameDebugLog.Info("NAMELESS", $"Mark scythe hit target={hitMage.DisplayName}/{hitMage.Class} marks={markCount} damage={damage}");

			if (_networkEnabled && _isHost)
				Rpc(nameof(ClientResolveProjectile), impact.X, impact.Y, impact.Z, damage);
		}
		else
		{
			SpawnExplosionSplash(impact);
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
			SpawnHitEffects(impact, projectile.Damage);
			ApplyChainRoot(projectile.OwnerMage, hitMage);
			GameDebugLog.Info("NAMELESS", $"Chains hit target={hitMage.DisplayName}/{hitMage.Class} damage={projectile.Damage}");

			if (_networkEnabled && _isHost)
				Rpc(nameof(ClientResolveProjectile), impact.X, impact.Y, impact.Z, projectile.Damage);
		}
		else
		{
			SpawnExplosionSplash(impact);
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
			SpawnHitEffects(impact, damage);
			GameDebugLog.Info("NAMELESS", $"Execute hit target={hitMage.DisplayName}/{hitMage.Class} marks={marks} execute={execute} damage={damage}");

			if (_networkEnabled && _isHost)
				Rpc(nameof(ClientResolveProjectile), impact.X, impact.Y, impact.Z, damage);
		}
		else
		{
			SpawnExplosionSplash(impact);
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
		return mage.Muzzle.GlobalPosition + Vector3.Up * 0.28f + launchDirection.Normalized() * 0.9f;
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

	private void SpawnHitEffects(Vector3 impactPosition, int damage)
	{
		SpawnExplosionSplash(impactPosition);
		SpawnDamageText(impactPosition + Vector3.Up * 1.0f, damage);
	}

	private void SpawnExplosionSplash(Vector3 position)
	{
		var splash = new Node3D
		{
			Name = "ExplosionSplash"
		};
		AddChild(splash);
		splash.GlobalPosition = position;

		var flashMaterial = new StandardMaterial3D
		{
			AlbedoColor = new Color(1f, 0.34f, 0.06f, 0.62f),
			EmissionEnabled = true,
			Emission = new Color(1f, 0.22f, 0.02f),
			EmissionEnergyMultiplier = 2.8f,
			Transparency = BaseMaterial3D.TransparencyEnum.Alpha
		};

		var flash = new MeshInstance3D
		{
			Mesh = new SphereMesh { Radius = 0.55f, Height = 1.1f },
			MaterialOverride = flashMaterial
		};
		splash.AddChild(flash);

		var particles = new GpuParticles3D
		{
			Name = "FireSplashParticles",
			Amount = 58,
			Lifetime = 0.55,
			OneShot = true,
			Emitting = true,
			DrawPass1 = new SphereMesh { Radius = 0.055f, Height = 0.11f },
			ProcessMaterial = new ParticleProcessMaterial
			{
				Direction = Vector3.Up,
				Spread = 85.0f,
				InitialVelocityMin = 4.0f,
				InitialVelocityMax = 10.0f,
				Gravity = new Vector3(0, -8.0f, 0),
				ScaleMin = 0.35f,
				ScaleMax = 1.2f,
				Color = new Color(1f, 0.36f, 0.06f)
			}
		};
		splash.AddChild(particles);

		var tween = CreateTween();
		tween.SetParallel(true);
		tween.TweenProperty(flash, "scale", Vector3.One * 3.0f, 0.22f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
		TweenMaterialAlpha(tween, flashMaterial, 0.0f, 0.28f);

		GetTree().CreateTimer(0.9).Timeout += splash.QueueFree;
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
			Name = "FloatingDamageText",
			GlobalPosition = position
		};
		text.Initialize(damage);
		AddChild(text);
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

		if (_activeMage == LocalMage)
		{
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
		var horizontalStrength = Mathf.Min(0.45f + _roundNumber * 0.28f, 3.2f);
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
		MageController? bestTarget = null;
		var bestScore = float.MaxValue;

		foreach (var candidate in _mages)
		{
			if (candidate == mage || !candidate.IsAlive || AreAllies(mage, candidate))
				continue;

			var distance = mage.GlobalPosition.DistanceTo(candidate.GlobalPosition);
			var healthScore = candidate.Health * 0.14f;
			var finishingBonus = candidate.Health <= 25 ? 7.0f : 0.0f;
			var score = distance + healthScore - finishingBonus;
			if (score >= bestScore)
				continue;

			bestScore = score;
			bestTarget = candidate;
		}

		return bestTarget ?? mage;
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
		_turnsCompletedThisRound = 0;
		_roundNumber = 1;
		_selectedWeapon = WeaponType.Spark;
		_activeProjectile = null;
		_cinematicCameraTarget = null;
		_deathPromptsShown.Clear();
		_fallingMages.Clear();
		_poisonPools.Clear();
		_namelessMarks.Clear();
		ClearAllBurns();
		ClearAllChills();
		ClearAllNamelessMarkVisuals();
		ClearAllChainRoots();
		ClearAllKaoriBinds();
		ClearAllPersistentSpears();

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

		if (_cinematicCameraTarget != null && _cinematicCameraTarget.IsInsideTree())
		{
			var targetVelocity = _cinematicCameraTarget is ScriptedMarkerProjectile marker
				? marker.CurrentVelocity
				: _cinematicCameraVelocity;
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
		_camera.LookAt(target, Vector3.Up);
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
		_camera.LookAt(projectilePosition + Vector3.Up * 0.35f + lookDirection * ProjectileCameraLookAhead, Vector3.Up);
	}

	private void StartImpactCameraHold(Vector3 impactPosition)
	{
		_cinematicCameraTarget = null;
		_impactCameraPosition = impactPosition;
		_impactCameraTimeRemaining = 3.0f;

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
		_impactCameraTimeRemaining = Mathf.Max(0.0f, _impactCameraTimeRemaining - delta);

		var desired = _impactCameraPosition + _impactCameraBackDirection * 12.0f + Vector3.Up * 5.2f;
		_camera.GlobalPosition = _camera.GlobalPosition.Lerp(desired, 1.0f - Mathf.Exp(-6.0f * delta));
		_camera.LookAt(_impactCameraPosition + Vector3.Up * 0.75f, Vector3.Up);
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
			GetNode<StaticBody3D>("Floor").AddToGroup("arena");
			GetNode<StaticBody3D>("Floor").AddToGroup("floor");
			GetNode<StaticBody3D>("NorthWall").AddToGroup("walls");
			GetNode<StaticBody3D>("SouthWall").AddToGroup("walls");
			GetNode<StaticBody3D>("EastWall").AddToGroup("walls");
			GetNode<StaticBody3D>("WestWall").AddToGroup("walls");
			BuildFloorGrid();
			BuildTerrainFeatures();
			return;
		}

		var floor = StaticBox("Floor", new Vector3(0, -0.08f, 0), new Vector3(ArenaHalfSize * 2f, 0.16f, ArenaHalfSize * 2f), new Color(0.18f, 0.22f, 0.18f));
		floor.AddToGroup("arena");
		floor.AddToGroup("floor");

		StaticBox("NorthWall", new Vector3(0, 1.6f, -ArenaHalfSize), new Vector3(ArenaHalfSize * 2f, 3.2f, 0.35f), new Color(0.25f, 0.22f, 0.2f)).AddToGroup("walls");
		StaticBox("SouthWall", new Vector3(0, 1.6f, ArenaHalfSize), new Vector3(ArenaHalfSize * 2f, 3.2f, 0.35f), new Color(0.25f, 0.22f, 0.2f)).AddToGroup("walls");
		StaticBox("EastWall", new Vector3(ArenaHalfSize, 1.6f, 0), new Vector3(0.35f, 3.2f, ArenaHalfSize * 2f), new Color(0.25f, 0.22f, 0.2f)).AddToGroup("walls");
		StaticBox("WestWall", new Vector3(-ArenaHalfSize, 1.6f, 0), new Vector3(0.35f, 3.2f, ArenaHalfSize * 2f), new Color(0.25f, 0.22f, 0.2f)).AddToGroup("walls");
		BuildFloorGrid();
		BuildTerrainFeatures();
	}

	private void BuildTerrainFeatures()
	{
		_hills.Clear();
		_platforms.Clear();
		_pitHoles.Clear();

		AddHillDefinition(new Vector2(-12, -9), 8.5f, 1.25f);
		AddHillDefinition(new Vector2(14, 11), 7.0f, 1.05f);
		AddHillDefinition(new Vector2(2, -22), 6.0f, 0.9f);
		AddHillDefinition(new Vector2(-26, 18), 5.0f, 0.75f);

		AddPlatformDefinition(new Vector3(-8, 1.46f, 18), new Vector3(6.0f, 0.28f, 6.0f));
		AddPlatformDefinition(new Vector3(20, 1.96f, -14), new Vector3(5.8f, 0.28f, 5.8f));
		AddPlatformDefinition(new Vector3(32, 2.66f, 9), new Vector3(5.2f, 0.28f, 5.2f));
		AddPlatformDefinition(new Vector3(-30, 2.26f, -18), new Vector3(6.4f, 0.28f, 5.4f));
		AddPlatformDefinition(new Vector3(5, 1.66f, 31), new Vector3(5.8f, 0.28f, 6.2f));
		AddPlatformDefinition(new Vector3(-20, 2.86f, 32), new Vector3(4.8f, 0.28f, 5.2f));
		AddPlatformDefinition(new Vector3(34, 1.76f, -28), new Vector3(6.2f, 0.28f, 4.8f));
		AddPlatformDefinition(new Vector3(-42, 2.56f, 4), new Vector3(5.0f, 0.28f, 6.0f));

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
		{
			var body = StaticBox($"JumpPlatform{platform.Center.X:0}_{platform.Center.Z:0}", platform.Center, platform.Size, new Color(0.28f, 0.31f, 0.24f));
			RemoveChild(body);
			root.AddChild(body);
			body.AddToGroup("arena");
			body.AddToGroup("platforms");
		}

		foreach (var pit in _pitHoles)
			CreatePitHoleVisual(root, pit);

		CreateBounceWall(root, "BounceWallNearNpc", new Vector3(30.0f, 1.8f, -8.0f), new Vector3(0.42f, 3.6f, 13.0f));
		CreateBounceWall(root, "BounceWallMid", new Vector3(-4.0f, 1.7f, -30.0f), new Vector3(15.0f, 3.4f, 0.42f));
		CreateBounceWall(root, "BounceWallLeft", new Vector3(-34.0f, 1.6f, 12.0f), new Vector3(0.42f, 3.2f, 11.0f));
		CreateBounceWall(root, "AirBounceWallCenter", new Vector3(5.0f, 7.2f, -5.0f), new Vector3(13.0f, 3.0f, 0.34f));
		CreateBounceWall(root, "AirBounceWallRight", new Vector3(22.0f, 8.4f, 18.0f), new Vector3(0.34f, 3.2f, 12.0f));
		CreateBounceWall(root, "AirBounceWallLeft", new Vector3(-24.0f, 6.8f, -18.0f), new Vector3(11.5f, 2.8f, 0.34f));
	}

	private void CreateBounceWall(Node3D root, string name, Vector3 center, Vector3 size)
	{
		var body = StaticBox(name, center, size, new Color(0.36f, 0.32f, 0.29f));
		RemoveChild(body);
		root.AddChild(body);
		body.AddToGroup("walls");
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
		var voidMaterial = new StandardMaterial3D
		{
			AlbedoColor = new Color(0.0f, 0.0f, 0.0f, 0.9f),
			Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
			ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
		};
		var wallMaterial = new StandardMaterial3D
		{
			AlbedoColor = new Color(0.018f, 0.015f, 0.014f, 0.96f),
			Roughness = 1.0f,
			Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
			CullMode = BaseMaterial3D.CullModeEnum.Disabled
		};

		var marker = new Node3D
		{
			Name = $"PitHole{pit.Center.X:0}_{pit.Center.Y:0}",
			Position = new Vector3(pit.Center.X, 0.025f, pit.Center.Y)
		};
		root.AddChild(marker);

		marker.AddChild(new MeshInstance3D
		{
			Name = "PitVoid",
			Mesh = new CylinderMesh { TopRadius = pit.Radius, BottomRadius = pit.Radius, Height = 0.035f, RadialSegments = 72 },
			MaterialOverride = voidMaterial
		});
		marker.AddChild(new MeshInstance3D
		{
			Name = "PitInnerWall",
			Position = new Vector3(0.0f, -PitDepth * 0.5f, 0.0f),
			Mesh = new CylinderMesh { TopRadius = pit.Radius * 0.96f, BottomRadius = pit.Radius * 0.74f, Height = PitDepth, RadialSegments = 72 },
			MaterialOverride = wallMaterial
		});
		marker.AddChild(new MeshInstance3D
		{
			Name = "PitBottom",
			Position = new Vector3(0.0f, -PitDepth, 0.0f),
			Mesh = new CylinderMesh { TopRadius = pit.Radius * 0.72f, BottomRadius = pit.Radius * 0.72f, Height = 0.08f, RadialSegments = 72 },
			MaterialOverride = voidMaterial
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
			MaterialOverride = new StandardMaterial3D
			{
				AlbedoColor = new Color(0.2f, 0.29f, 0.17f),
				Roughness = 0.9f
			}
		};
		body.AddChild(mesh);
		body.AddChild(new CollisionShape3D
		{
			Shape = new CylinderShape3D { Radius = hill.Radius * 0.82f, Height = hill.Height }
		});

		root.AddChild(body);
	}

	private float SampleTerrainHeight(Vector3 position)
	{
		var height = 0.0f;
		var xz = new Vector2(position.X, position.Z);

		foreach (var hill in _hills)
		{
			var distance = xz.DistanceTo(hill.Center);
			if (distance > hill.Radius)
				continue;

			var t = 1.0f - distance / hill.Radius;
			var smooth = t * t * (3.0f - 2.0f * t);
			height = Mathf.Max(height, hill.Height * smooth);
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
		var height = 0.0f;
		var xz = new Vector2(position.X, position.Z);

		foreach (var hill in _hills)
		{
			var distance = xz.DistanceTo(hill.Center);
			if (distance > hill.Radius)
				continue;

			var t = 1.0f - distance / hill.Radius;
			var smooth = t * t * (3.0f - 2.0f * t);
			height = Mathf.Max(height, hill.Height * smooth);
		}

		foreach (var platform in _platforms)
		{
			if (platform.ContainsXZ(position))
				height = Mathf.Max(height, platform.TopY);
		}

		return height;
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
			AlbedoColor = new Color(0.45f, 0.55f, 0.48f, 0.38f),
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

		if (GetNodeOrNull<DirectionalLight3D>("Sun") != null)
			return;

		AddChild(new DirectionalLight3D
		{
			Name = "Sun",
			RotationDegrees = new Vector3(-48, 35, 0),
			LightEnergy = 1.5f
		});

		AddChild(new WorldEnvironment
		{
			Environment = new Godot.Environment
			{
				BackgroundMode = Godot.Environment.BGMode.Color,
				BackgroundColor = new Color(0.04f, 0.05f, 0.07f),
				AmbientLightSource = Godot.Environment.AmbientSource.Color,
				AmbientLightColor = new Color(0.45f, 0.48f, 0.55f)
			}
		});
	}

	private void BuildMages()
	{
		_player = GetNodeOrNull<MageController>("PlayerMage") ?? new MageController { Name = "PlayerMage", Position = new Vector3(-24.0f, 0.0f, 0.0f) };
		var mage2 = GetNodeOrNull<MageController>("NpcMage") ?? new MageController { Name = "NpcMage", Position = new Vector3(25.5f, 0.0f, -8.0f) };
		var mage3 = GetNodeOrNull<MageController>("Mage3") ?? new MageController { Name = "Mage3", Position = new Vector3(0.0f, 0.0f, -24.0f) };
		var mage4 = GetNodeOrNull<MageController>("Mage4") ?? new MageController { Name = "Mage4", Position = new Vector3(0.0f, 0.0f, 24.0f) };

		_player.Position = new Vector3(-24.0f, 0.0f, 0.0f);
		mage2.Position = new Vector3(25.5f, 0.0f, -8.0f);
		mage3.Position = new Vector3(0.0f, 0.0f, -24.0f);
		mage4.Position = new Vector3(0.0f, 0.0f, 24.0f);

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

		var panel = CreateMenuPanel(new Vector2(1380, 720));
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

		var choices = new HBoxContainer();
		choices.Alignment = BoxContainer.AlignmentMode.Center;
		choices.AddThemeConstantOverride("separation", 12);
		box.AddChild(choices);

		foreach (var definition in MageDefinitions.All)
		{
			var characterButton = CreateCharacterButton(definition.DisplayName, definition.Subtitle, definition.MenuImagePath);
			characterButton.Pressed += () => SelectMageClass(definition.Class);
			choices.AddChild(characterButton);
		}

		var backButton = new Button { Text = "Voltar", CustomMinimumSize = new Vector2(0, 38) };
		backButton.Pressed += ShowMainMenu;
		box.AddChild(backButton);
	}

	private static Button CreateCharacterButton(string title, string subtitle, string imagePath)
	{
		var texture = ResourceLoader.Exists(imagePath) ? GD.Load<Texture2D>(imagePath) : null;
		var button = new Button
		{
			Text = "",
			CustomMinimumSize = new Vector2(198, 330),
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
			CustomMinimumSize = new Vector2(174, 246),
			ExpandMode = TextureRect.ExpandModeEnum.FitHeightProportional,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered
		};
		box.AddChild(image);

		var name = new Label
		{
			Text = string.IsNullOrWhiteSpace(subtitle) ? title : $"{title}\n{subtitle}",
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

		var backdrop = new ColorRect
		{
			Color = new Color(0.015f, 0.018f, 0.024f, 0.84f),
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

		var panel = CreateMenuPanel(new Vector2(560, 720));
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

		var localButton = new Button { Text = "Jogar local", CustomMinimumSize = new Vector2(0, 42) };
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

		box.AddChild(new Label { Text = "Musica" });
		_musicVolumeSlider = CreateVolumeSlider(10.0);
		_musicVolumeSlider.ValueChanged += value => SetBusVolume("Music", value / 100.0);
		box.AddChild(_musicVolumeSlider);

		box.AddChild(new Label { Text = "SFX" });
		_sfxVolumeSlider = CreateVolumeSlider(85.0);
		_sfxVolumeSlider.ValueChanged += value => SetBusVolume("SFX", value / 100.0);
		box.AddChild(_sfxVolumeSlider);

		box.AddChild(new Label { Text = "Trocar personagem de teste" });
		var characterBar = new HBoxContainer();
		characterBar.AddThemeConstantOverride("separation", 6);
		foreach (var definition in MageDefinitions.All)
		{
			var button = new Button { Text = definition.DisplayName, CustomMinimumSize = new Vector2(0, 34) };
			button.Pressed += () => ChangeLocalCharacterInMatch(definition.Class);
			characterBar.AddChild(button);
		}
		box.AddChild(characterBar);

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
		_pendingStartAction = action;
		ApplyTeamAssignmentsForCurrentMode(false);
		UpdateTeamSelectionUi();
		_mainMenu.Visible = false;
		_settingsMenu.Visible = false;
		_characterSelectMenu.Visible = true;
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
		_networkStatusLabel.Text = "Offline local";
		ApplyTeamAssignmentsForCurrentMode(true);
		ApplyLocalPlayerName();
		UpdateTeamSelectionUi();
		BeginGameplay();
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
	private void ClientSpawnPoisonPool(float x, float y, float z)
	{
		if (_isHost)
			return;

		var position = new Vector3(x, y, z);
		SpawnPoisonPoolVisual(position, 3.2f);
		GameDebugLog.Info("RPC_CLIENT", $"ClientSpawnPoisonPool position={GameDebugLog.V(position)}");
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
		_deathPromptsShown.Clear();
		_fallingMages.Clear();
		_poisonPools.Clear();
		_namelessMarks.Clear();
		ClearAllBurns();
		ClearAllChills();
		ClearAllNamelessMarkVisuals();
		ClearAllChainRoots();
		ClearAllKaoriBinds();
		ClearAllPersistentSpears();
	}

	[Rpc(MultiplayerApi.RpcMode.Authority)]
	private void ClientResolveProjectile(float x, float y, float z, int damage)
	{
		if (_isHost)
			return;

		var impact = new Vector3(x, y, z);
		GameDebugLog.Info("RPC_CLIENT", $"ClientResolveProjectile impact={GameDebugLog.V(impact)} damage={damage} remoteBefore={_remoteProjectilesInFlight} waiting={_waitingForProjectile}");
		StartImpactCameraHold(impact);
		if (damage > 0)
			SpawnHitEffects(impact, damage);
		else if (damage == 0)
			SpawnExplosionSplash(impact);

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

		var position = ClampToArena(new Vector3(x, y, z));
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

		_aimNeedle = new MeshInstance3D
		{
			Mesh = new CylinderMesh { TopRadius = 0.055f, BottomRadius = 0.0f, Height = 1.0f },
			MaterialOverride = new StandardMaterial3D
			{
				AlbedoColor = new Color(1f, 0.72f, 0.12f),
				EmissionEnabled = true,
				Emission = new Color(1f, 0.35f, 0.05f),
				EmissionEnergyMultiplier = 0.8f
			}
		};
		_aimNeedle.RotationDegrees = new Vector3(90, 0, 0);
		_aimNeedle.Position = new Vector3(0, 0, -0.5f);
		_aimRig.AddChild(_aimNeedle);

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
			Position = new Vector3(0.95f, 0.22f, -0.8f)
		};
		_aimRig.AddChild(_verticalAngleLabel);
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
		if (!_aimRig.Visible)
			return;

		var dir = LaunchDirection(_activeMage);
		_aimRig.GlobalPosition = LocalMage.GlobalPosition + Vector3.Up * 2.02f + dir * 0.72f;
		_aimRig.LookAt(_aimRig.GlobalPosition + dir, Vector3.Up);
		var arrowLength = Mathf.Lerp(0.78f, 1.42f, _power01);
		var arrowWidth = Mathf.Lerp(0.72f, 1.0f, _power01);
		_aimNeedle.Scale = new Vector3(arrowWidth, arrowLength, arrowWidth);
		_aimNeedle.Position = new Vector3(0, 0, -arrowLength * 0.5f);
		_verticalAngleLabel.Text = $"{_pitch:0}";
		_verticalAngleLabel.Position = new Vector3(1.05f, 0.24f, -0.82f - arrowLength * 0.18f);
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
		SetSkillSlotText(_utilitySlot, "4", definition.TryGetSkill(WeaponType.Utility, out var utility) ? utility.Label : "-");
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
		position.X = Mathf.Clamp(position.X, -ArenaHalfSize + 0.8f, ArenaHalfSize - 0.8f);
		position.Z = Mathf.Clamp(position.Z, -ArenaHalfSize + 0.8f, ArenaHalfSize - 0.8f);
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
