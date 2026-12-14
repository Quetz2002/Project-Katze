using Godot;
using System.Collections.Generic;

public partial class Bianca : CharacterBody3D
{
	// --- NODOS ---
	private Node3D _camRoot;
	private SpringArm3D _springArm;
	private Camera3D _camera;
	private CenterContainer _reticle;
	private RayCast3D _raycast;
	private Area3D _meleeHitbox; // Nodo para el golpe cuerpo a cuerpo
	private ProgressBar _healthBar;
	private ProgressBar _staminaBar;
	private Panel _inventoryPanel;
	private Label _inventarioLabel;
	private Label _tituloMemoriaLabel;
	private Label _textoMemoriaLabel;
	private Button _btnMemoriaAnterior;
	private Button _btnMemoriaSiguiente;
	private SfxManager _sfx;
	private ColorRect _flashOverlay;
	private ColorRect _fadeOverlay;
	private Label _notificacionLabel;
	private Label _sigiloLabel;

	// --- GAME JUICE (TWEENS, SHAKE Y ESTADOS) ---
	private Tween _flashTween;
	private Tween _notificacionTween;
	private float _shakeTrauma = 0.0f;
	private bool _estaMuriendo = false;
	private bool _hitStopActivo = false;

	// --- DATOS DE INVENTARIO ---
	private bool _inventarioAbierto = false;
	public bool InventarioAbierto => _inventarioAbierto;
	private int _memoriasRecuperadas = 0;
	private int _objetosCurativos = 3;

	private RanuraDestino _slot1;
	private RanuraDestino _slot2;
	private Control _primerSlotMochila;
	private string _armaPendienteId = "";
	private Color _armaPendienteColor;


	// --- INVENTARIO V3: ROTACION DEL MODELO 3D ---
	private bool _isRotatingModel = false;
	private float _modelRotationSpeed = 0.01f;
	private MeshInstance3D _capsuleModel;

	// --- ESTADISTICAS ---
	private float _maxHealth = 100.0f;
	private float _currentHealth;
	private float _maxStamina = 100.0f;
	private float _currentStamina;
	private float _staminaRegen = 15.0f; // Cuanta stamina recupera por segundo
	private float _dashCost = 25.0f;
	private float _heavyAttackCost = 35.0f;

	// --- ESTADOS DE ARMAS ---
	private enum Weapon { Ranged, Melee }
	private Weapon _currentWeapon = Weapon.Ranged;

	// --- CÁMARA Y APUNTADO ---
	private const float NormalCamLength = 3.0f;
	private const float AimCamLength = 1.2f;
	private const float NormalHOffset = 0.0f; // Posición centrada normal
	private const float AimHOffset = 1.0f;    // Cuánto se mueve a la derecha al apuntar
	private bool _isAiming = false;
	private float _mouseSensitivity = 0.003f;
	private float _joySensitivity = 2.5f; //Velocidad de giro con el mando

	// --- MOVIMIENTO ---
	private const float JumpVelocity = 4.5f;
	private int _saltosRestantes = 2;
	private const int MaxSaltos = 2;
	private float _speed = 5.0f;
	private const float WalkSpeed = 5.0f;
	private const float DashSpeed = 15.0f;
	private float _dashTimer = 0.0f;

	// --- PARRY ---
	private float _parryTimer = 0.0f;
	private float _parryCooldown = 0.0f;
	private const float ParryWindow = 0.25f;
	private const float ParryCooldownDuration = 0.65f;
	private const float ParryStaminaCost = 10.0f;

	// --- SIGILO ---
	private bool _enSigilo = false;
	public bool EstaEnSigilo => _enSigilo;
	private float _alturaCamNormalY;
	private const float AlturaCamSigiloOffset = -0.55f;
	private float _ruidoPasoTimer = 0.0f;

	// --- CHECKPOINTS Y MEMORIAS SOULS-LIKE ---
	[Export]
	public PackedScene MemoriasCaidasScene { get; set; }
	private Vector3 _posicionCheckpoint;
	private MemoriasCaidas _memoriasEnElSuelo;
	private int _muertesEnCheckpointActual = 0;
	public static bool DificultadReducidaActiva { get; private set; } = false;

	// --- PANEL DE MEMORIAS (LORE) ---
	private readonly List<DatoMemoria> _listaLore = new();
	private int _indiceLoreActual = 0;
	public bool TieneTodasLasMemorias => CatalogoMemorias.TotalMemorias > 0 && _listaLore.Count >= CatalogoMemorias.TotalMemorias;

	// --- VARIABLES PARA GUARDAR QUÉ ARMA HAY EN CADA SLOT ---
	private string _armaEnSlot1 = "fuego"; // Por defecto, la pistola
	private string _armaEnSlot2 = "melee"; // Por defecto, la espada
	private int _slotActivo = 1;


	public override void _Ready()
	{
		_camRoot = GetNode<Node3D>("CamRoot");
		_springArm = GetNode<SpringArm3D>("CamRoot/SpringArm3D");
		_camera = GetNode<Camera3D>("CamRoot/SpringArm3D/Camera3D");
		_reticle = GetNode<CenterContainer>("UI/CenterContainer");
		_raycast = GetNode<RayCast3D>("CamRoot/SpringArm3D/Camera3D/RayCast3D");
		_meleeHitbox = GetNode<Area3D>("MeleeHitbox");
		_healthBar = GetNode<ProgressBar>("UI/HealthBar");
		_staminaBar = GetNode<ProgressBar>("UI/StaminaBar");
		_inventoryPanel = GetNode<Panel>("UI/InventoryPanel");
		_inventarioLabel = GetNode<Label>("UI/InventoryPanel/HBoxContainer/VBoxContainer/Label");
		_capsuleModel = GetNode<MeshInstance3D>("UI/InventoryPanel/HBoxContainer/SubViewportContainer/SubViewport/MeshInstance3D");
		_btnMemoriaAnterior = GetNode<Button>("UI/InventoryPanel/PanelMemorias/VBoxContainer/HBoxContainer/BtnMemoriaAnterior");
		_tituloMemoriaLabel = GetNode<Label>("UI/InventoryPanel/PanelMemorias/VBoxContainer/HBoxContainer/TituloMemoriaLabel");
		_btnMemoriaSiguiente = GetNode<Button>("UI/InventoryPanel/PanelMemorias/VBoxContainer/HBoxContainer/BtnMemoriaSiguiente");
		_textoMemoriaLabel = GetNode<Label>("UI/InventoryPanel/PanelMemorias/VBoxContainer/TextoMemoriaLabel");
		_sfx = GetNode<SfxManager>("SfxManager");
		_flashOverlay = GetNode<ColorRect>("UI/FlashOverlay");
		_fadeOverlay = GetNode<ColorRect>("UI/FadeOverlay");
		_notificacionLabel = GetNode<Label>("UI/NotificacionLabel");
		_sigiloLabel = GetNode<Label>("UI/SigiloLabel");

		_sigiloLabel.Visible = false;
		_notificacionLabel.Modulate = new Color(1, 1, 1, 0);
		_flashOverlay.Color = new Color(1, 1, 1, 0);
		_fadeOverlay.Color = new Color(0, 0, 0, 0);

		_currentHealth = _maxHealth;
		_currentStamina = _maxStamina;
		_posicionCheckpoint = GlobalPosition;
		_alturaCamNormalY = _camRoot.Position.Y;
		_muertesEnCheckpointActual = 0;
		DificultadReducidaActiva = false;

		if (CatalogoMemorias.TryObtener("el_rosario", out var memoriaInicial))
		{
			_listaLore.Add(memoriaInicial);
		}
		else
		{
			_listaLore.Add(new DatoMemoria(
				"el_rosario",
				"Bitácora 01 — Estación Refugio El Rosario",
				"La estación terminal nos ha mantenido a salvo del exterior. Midori insiste en permanecer bajo tierra, pero Sirin y yo sabemos que las respuestas sobre el mundo antiguo están allá arriba.",
				1,
				"El Rosario"
			));
		}
		_btnMemoriaAnterior.Pressed += () => CambiarMemoria(-1);
		_btnMemoriaSiguiente.Pressed += () => CambiarMemoria(1);
		ActualizarPanelMemorias();

		Input.MouseMode = Input.MouseModeEnum.Captured;
		ActualizarTextoInventario();
		_reticle.Hide();

        // --- CONECTAR SEÑALES DEL INVENTARIO ---
        _slot1 = GetNode<RanuraDestino>("UI/InventoryPanel/HBoxContainer/VBoxContainer/QuickSlots/QuickSlot1");
        _slot2 = GetNode<RanuraDestino>("UI/InventoryPanel/HBoxContainer/VBoxContainer/QuickSlots/QuickSlot2");

        _slot1.ArmaAsignada += OnArmaAsignada;
        _slot2.ArmaAsignada += OnArmaAsignada;
        _slot1.SlotConfirmadoConMando += OnSlotConfirmadoConMando;
        _slot2.SlotConfirmadoConMando += OnSlotConfirmadoConMando;

        var gridMochila = GetNode<GridContainer>("UI/InventoryPanel/HBoxContainer/GridContainer");
        foreach (Node hijo in gridMochila.GetChildren())
        {
            if (hijo is Arrastrable item)
            {
                _primerSlotMochila ??= item;
                item.ObjetoConsumido += OnObjetoConsumido;
                item.ArmaSeleccionada += OnArmaSeleccionada;
            }
        }
    }

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event is InputEventMouseMotion mouseMotion && !_inventarioAbierto)
		{
			// Calculamos la sensibilidad: si apunta, es más lenta
			float currentSensitivity = _isAiming ? _mouseSensitivity * 0.4f : _mouseSensitivity;

			// Gira a los lados (eje Y)
			_camRoot.RotateY(-mouseMotion.Relative.X * currentSensitivity);
			// Gira arriba/abajo (eje X)
			var rotation = _camRoot.Rotation;
			rotation.X -= mouseMotion.Relative.Y * currentSensitivity;
			// Limita para que la cámara no dé vueltas completas sobre sí misma
			rotation.X = Mathf.Clamp(rotation.X, Mathf.DegToRad(-70), Mathf.DegToRad(70));
			_camRoot.Rotation = rotation;
		}

		// Controles de mando con el inventario abierto
		if (@event is InputEventJoypadButton joyButton && joyButton.Pressed && _inventarioAbierto)
		{
			if (joyButton.ButtonIndex == JoyButton.DpadDown)
			{
				OnObjetoConsumido("cura");
			}
			else if (joyButton.ButtonIndex == JoyButton.LeftShoulder)
			{
				CambiarMemoria(-1);
			}
			else if (joyButton.ButtonIndex == JoyButton.RightShoulder)
			{
				CambiarMemoria(1);
			}
		}

		// Teclas Q / E con el inventario abierto: navegar memorias sin perder el foco de la mochila
		if (@event is InputEventKey keyEvent && keyEvent.Pressed && !keyEvent.Echo && _inventarioAbierto)
		{
			if (keyEvent.Keycode == Key.Q)
			{
				CambiarMemoria(-1);
			}
			else if (keyEvent.Keycode == Key.E)
			{
				CambiarMemoria(1);
			}
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		float deltaF = (float)delta;

		// Abrir inventario
		if (Input.IsActionJustPressed("open_inventory"))
		{
			ManejarInventario();
		}

		// --- CAMBIO DE ARMAS ---
		if (!_inventarioAbierto && Input.IsActionJustPressed("switch_weapon"))
		{
			_slotActivo = _slotActivo == 1 ? 2 : 1;
			AplicarArmaDeSlot(_slotActivo);
		}

		// Quick Slots en combate (decision 7 dic 2026): tecla 1 / D-pad izquierda
		// equipa el Slot 1 y tecla 2 / D-pad derecha equipa el Slot 2, solo con
		// el inventario cerrado (abierto, el D-pad navega y abajo consume cura).
		if (!_inventarioAbierto && Input.IsActionJustPressed("equip_slot_1"))
		{
			_slotActivo = 1;
			AplicarArmaDeSlot(_slotActivo);
		}
		else if (!_inventarioAbierto && Input.IsActionJustPressed("equip_slot_2"))
		{
			_slotActivo = 2;
			AplicarArmaDeSlot(_slotActivo);
		}

		// Evaluar apuntado antes de calcular sensibilidad de cámara y velocidad
		if (!_inventarioAbierto && _currentWeapon == Weapon.Ranged && Input.IsActionPressed("aim"))
		{
			_isAiming = true;
			_reticle.Show();
		}
		else
		{
			_isAiming = false;
			_reticle.Hide();
		}

		// Si el inventario esta abierto rotamos el modelo 3D con el stick derecho
		if (_inventarioAbierto)
		{
			// --- Rotacion de la capsula con el mando usando el stick derecho
			// Leyendo directamente el stick del dispositivo 0
			float joyX = Input.GetJoyAxis(0, JoyAxis.RightX);
			float joyY = Input.GetJoyAxis(0, JoyAxis.RightY);

			Vector2 rotacionMando = new Vector2(joyX, joyY);

			// Aplicamos una zona muerta de 0.2 para que no gire solo si el stick funciona mal
			if (rotacionMando.Length() > 0.2f)
			{
				// Multiplicamos por 50 para compensar la diferencia de sensibilidad con respecto al mouse
				_capsuleModel.RotateY(-rotacionMando.X * _modelRotationSpeed * 50.0f);
				var rotation = _capsuleModel.Rotation;
				rotation.X -= rotacionMando.Y * _modelRotationSpeed * 50.0f;
				rotation.X = Mathf.Clamp(rotation.X, Mathf.DegToRad(-25), Mathf.DegToRad(25));
				_capsuleModel.Rotation = rotation;
			}
		}
		else
		{
			//Leemos el sitck derecho del mando
			float joyX = Input.GetJoyAxis(0, JoyAxis.RightX);
			float joyY = Input.GetJoyAxis(0, JoyAxis.RightY);
			Vector2 lookInput = new Vector2(joyX, joyY);

			//Zona muerta 0.2 para evitar drift si el stick esta desgastado
			if (lookInput.Length() > 0.2f)
			{
				//Si apunta la sensibilidad tambien baja al 40%
				float currentJoySens = _isAiming ? _joySensitivity * 0.4f : _joySensitivity;

				//Multiplicamos por deltaF para que gire igual a 60 FPS
				_camRoot.RotateY(-lookInput.X * currentJoySens * deltaF);

				var rotation = _camRoot.Rotation;
				rotation.X -= lookInput.Y * currentJoySens * deltaF;
				rotation.X = Mathf.Clamp(rotation.X, Mathf.DegToRad(-70), Mathf.DegToRad(70));
				_camRoot.Rotation = rotation;
			}
		}

		// Gravedad
		if (!IsOnFloor())
		{
			Velocity += GetGravity() * deltaF;
		}

		if (IsOnFloor())
		{
			_saltosRestantes = MaxSaltos;
		}

		//Doble Salto solo si el inventario esta cerrado
		if (!_inventarioAbierto && Input.IsActionJustPressed("Jump") && _saltosRestantes > 0)
		{
			_enSigilo = false;
			var velocity = Velocity;
			velocity.Y = JumpVelocity;
			Velocity = velocity;
			_saltosRestantes--;
		}

		// Alternar sigilo
		if (!_inventarioAbierto && Input.IsActionJustPressed("stealth"))
		{
			_enSigilo = !_enSigilo;
			GD.Print(_enSigilo ? "Bianca entró en sigilo." : "Bianca salió de sigilo.");
		}

		// Regenerar stamina
		if (_currentStamina < _maxStamina)
		{
			_currentStamina += _staminaRegen * deltaF;
			_currentStamina = Mathf.Clamp(_currentStamina, 0.0f, _maxStamina);
		}

		// Timers y postura de Parry
		if (_parryTimer > 0)
		{
			_parryTimer -= deltaF;
		}
		if (_parryCooldown > 0)
		{
			_parryCooldown -= deltaF;
		}
		if (!_inventarioAbierto && Input.IsActionJustPressed("parry") && _parryCooldown <= 0 && _dashTimer <= 0 && _currentStamina >= ParryStaminaCost)
		{
			_currentStamina -= ParryStaminaCost;
			_parryTimer = ParryWindow;
			_parryCooldown = ParryCooldownDuration;
			GD.Print("¡Postura de Parry!");
		}

		// Lógica para esquivar (Dash)
		if (_dashTimer > 0)
		{
			_dashTimer -= deltaF;
		}

		if (!_inventarioAbierto && Input.IsActionJustPressed("sprint") && IsOnFloor() && _dashTimer <= 0 && _currentStamina >= _dashCost)
		{
			_enSigilo = false;
			_dashTimer = 0.25f; // El impulso dura un cuarto de segundo
			_currentStamina -= _dashCost;
			EmitirRuido(9.0f);
			_ruidoPasoTimer = 0.4f;
		}

		// Actualizar UI
		_staminaBar.Value = _currentStamina;
		_healthBar.Value = _currentHealth;

		// Cálculo centralizado de velocidad antes de mover a Bianca
		if (_dashTimer > 0)
		{
			_speed = DashSpeed;
		}
		else if (_inventarioAbierto)
		{
			_speed = WalkSpeed * 0.4f;
		}
		else if (_isAiming)
		{
			_speed = WalkSpeed * 0.6f;
		}
		else if (_enSigilo)
		{
			_speed = WalkSpeed * 0.5f;
		}
		else
		{
			_speed = WalkSpeed;
		}

		// Movimiento base
		Vector2 inputDir = Input.GetVector("move_left", "move_right", "move_forward", "move_back");
		Vector3 direction = (_camRoot.Transform.Basis * new Vector3(inputDir.X, 0, inputDir.Y)).Normalized();

		// Para que no flote ni se entierre al mirar arriba/abajo:
		direction.Y = 0;
		direction = direction.Normalized();

		if (direction != Vector3.Zero)
		{
			var velocity = Velocity;
			velocity.X = direction.X * _speed;
			velocity.Z = direction.Z * _speed;
			Velocity = velocity;
		}
		else
		{
			var velocity = Velocity;
			velocity.X = Mathf.MoveToward(Velocity.X, 0, _speed);
			velocity.Z = Mathf.MoveToward(Velocity.Z, 0, _speed);
			Velocity = velocity;
		}

		// --- LÓGICA DE ARMAS ---
		// Con el inventario abierto no se puede atacar ni disparar.
		if (!_inventarioAbierto)
		{
			if (_currentWeapon == Weapon.Ranged)
			{
				// Disparar
				if (Input.IsActionJustPressed("shoot") && _isAiming)
				{
					_enSigilo = false;
					_sfx.Reproducir("disparo");
					AgregarCameraShake(0.08f);
					EmitirRuido(18.0f);
					if (_raycast.IsColliding())
					{
						GodotObject objetivo = _raycast.GetCollider();
						GD.Print("¡Pum! Le diste a: ", (objetivo as Node)?.Name);

						// Verificamos si le dio al enemigo
						int danoDisparo = DificultadReducidaActiva ? Mathf.RoundToInt(25 * 1.25f) : 25;
						if (objetivo is Mutante mutanteObjetivo)
						{
							mutanteObjetivo.GetDamage(danoDisparo, true);
						}
						else if (objetivo.HasMethod("GetDamage"))
						{
							objetivo.Call("GetDamage", danoDisparo); // El disparo bajara 25 de vida (+25% con ayuda activa)
						}
					}
					else
					{
						GD.Print("¡Pum! Disparo al aire...");
					}
				}
			}
			// --- LÓGICA DE ARMA CUERPO A CUERPO ---
			else if (_currentWeapon == Weapon.Melee)
			{
				// GOLPE LIGERO: Reutilizamos el botón de Disparar (Clic Izquierdo / RT)
				if (Input.IsActionJustPressed("shoot"))
				{
					EjecutarGolpeMelee("GOLPE LIGERO");
				}

				// GOLPE PESADO: Reutilizamos el botón de Apuntar (Clic Derecho / LT)
				if (Input.IsActionJustPressed("aim"))
				{
					if (_currentStamina >= _heavyAttackCost)
					{
						_currentStamina -= _heavyAttackCost;
						EjecutarGolpeMelee("GOLPE PESADO");
					}
					else
					{
						GD.Print("No hay suficiente estamina");
					}
				}
			}
		}

		// Movimiento suave de la cámara (Zoom y Desplazamiento lateral)
		float targetCamLength = _isAiming ? AimCamLength : NormalCamLength;
		float targetHOffset = _isAiming ? AimHOffset : NormalHOffset;

		// Acercamos la cámara acortando el brazo
		_springArm.SpringLength = Mathf.Lerp(_springArm.SpringLength, targetCamLength, deltaF * 12.0f);
		// Movemos la base del brazo hacia la derecha
		var springPos = _springArm.Position;
		springPos.X = Mathf.Lerp(_springArm.Position.X, targetHOffset, deltaF * 12.0f);
		_springArm.Position = springPos;

		// Interpolación suave de altura de cámara para sigilo
		float targetCamY = _enSigilo ? _alturaCamNormalY + AlturaCamSigiloOffset : _alturaCamNormalY;
		var camPos = _camRoot.Position;
		camPos.Y = Mathf.Lerp(camPos.Y, targetCamY, deltaF * 10.0f);
		_camRoot.Position = camPos;

		// Sincronizar indicador visual de sigilo
		_sigiloLabel.Visible = _enSigilo;

		// Camera Shake suave
		if (_shakeTrauma > 0.0f)
		{
			float intensidad = _shakeTrauma * 0.15f;
			_camera.HOffset = (float)GD.RandRange(-intensidad, intensidad);
			_camera.VOffset = (float)GD.RandRange(-intensidad, intensidad);
			_shakeTrauma = Mathf.MoveToward(_shakeTrauma, 0.0f, deltaF * 1.8f);
			if (_shakeTrauma <= 0.0f)
			{
				_camera.HOffset = 0.0f;
				_camera.VOffset = 0.0f;
			}
		}

		MoveAndSlide();

		// Propagación periódica de ruido al correr sin sigilo
		if (_ruidoPasoTimer > 0f)
		{
			_ruidoPasoTimer -= deltaF;
		}

		if (!_enSigilo && IsOnFloor() && Velocity.Length() > WalkSpeed * 0.8f && _ruidoPasoTimer <= 0f)
		{
			EmitirRuido(9.0f);
			_ruidoPasoTimer = 0.4f;
		}
	}

	private void EmitirRuido(float radio)
	{
		foreach (Node nodo in GetTree().GetNodesInGroup("Enemigos"))
		{
			if (nodo is Mutante mutante && GlobalPosition.DistanceTo(mutante.GlobalPosition) <= radio)
			{
				mutante.EscucharRuido(GlobalPosition, this);
			}
		}
	}

	private void AgregarCameraShake(float cantidad)
	{
		_shakeTrauma = Mathf.Clamp(_shakeTrauma + cantidad, 0.0f, 0.5f);
	}

	private void MostrarFlash(Color color, float duracion = 0.25f)
	{
		if (_flashTween != null && _flashTween.IsValid())
		{
			_flashTween.Kill();
		}

		_flashOverlay.Color = color;
		_flashTween = CreateTween();
		_flashTween.TweenProperty(_flashOverlay, "color:a", 0.0f, duracion);
	}

	private void MostrarNotificacion(string mensaje, Color? color = null)
	{
		if (_notificacionTween != null && _notificacionTween.IsValid())
		{
			_notificacionTween.Kill();
		}

		_notificacionLabel.Text = mensaje;
		Color baseColor = color ?? Colors.White;
		_notificacionLabel.Modulate = new Color(baseColor.R, baseColor.G, baseColor.B, 1.0f);
		_notificacionLabel.Visible = true;

		_notificacionTween = CreateTween();
		_notificacionTween.TweenInterval(1.6);
		_notificacionTween.TweenProperty(_notificacionLabel, "modulate:a", 0.0f, 0.35);
	}

	private async void ActivarHitStop(float duracion)
	{
		if (_hitStopActivo) return;
		_hitStopActivo = true;
		Engine.TimeScale = 0.05;
		await ToSignal(GetTree().CreateTimer(duracion, true, false, true), SceneTreeTimer.SignalName.Timeout);
		Engine.TimeScale = 1.0;
		_hitStopActivo = false;
	}

	private void EjecutarGolpeMelee(string tipoGolpe)
	{
		GD.Print("¡Bianca lanza un ", tipoGolpe, "!");
		_sfx.Reproducir("melee");
		var cuerposGolpeados = _meleeHitbox.GetOverlappingBodies();

		// Definimos el daño (15 para el ligero y 35 para el pesado)
		int baseDamage = tipoGolpe == "GOLPE LIGERO" ? 15 : 35;
		if (DificultadReducidaActiva)
		{
			baseDamage = Mathf.RoundToInt(baseDamage * 1.25f);
		}

		bool realizoAtaqueSigiloso = false;
		bool impactoEnemigo = false;

		foreach (Node3D cuerpo in cuerposGolpeados)
		{
			if (cuerpo != this)
			{
				int damage = baseDamage;
				if (_enSigilo && cuerpo is Mutante mutante && !mutante.TieneObjetivo)
				{
					damage = Mathf.RoundToInt(damage * 2.5f);
					GD.Print("¡ATAQUE SIGILOSO!");
					realizoAtaqueSigiloso = true;
				}

				GD.Print("¡Impacto de ", tipoGolpe, " a: ", cuerpo.Name, "!");
				if (cuerpo is Mutante mutanteHit)
				{
					impactoEnemigo = true;
					mutanteHit.GetDamage(damage, false);
				}
				else if (cuerpo.HasMethod("GetDamage"))
				{
					impactoEnemigo = true;
					cuerpo.Call("GetDamage", damage);
				}
			}
		}

		if (realizoAtaqueSigiloso)
		{
			_enSigilo = false;
			AgregarCameraShake(0.18f);
			MostrarNotificacion("¡ATAQUE SIGILOSO!", new Color(0.55f, 0.9f, 1.0f));
		}
		else if (impactoEnemigo)
		{
			AgregarCameraShake(tipoGolpe == "GOLPE PESADO" ? 0.18f : 0.12f);
		}
	}

	public void RecibirDano(float cantidad, Node3D atacante = null)
	{
		if (_estaMuriendo) return;

		//i-frames porque sino no es un souls
		if (_dashTimer > 0)
		{
			GD.Print("Esquivaste como gato maullame (i-frames activos)");
			return;
		}

		// Parry perfecto
		if (_parryTimer > 0)
		{
			_parryTimer = 0f;
			_parryCooldown = 0f;
			_currentStamina = Mathf.Clamp(_currentStamina + 25.0f, 0.0f, _maxStamina);
			_staminaBar.Value = _currentStamina;

			if (atacante != null && atacante.HasMethod("AplicarAturdimiento"))
			{
				atacante.Call("AplicarAturdimiento", 2.0f);
			}

			_sfx.Reproducir("parry");
			MostrarFlash(new Color(1.0f, 0.85f, 0.2f, 0.35f));
			AgregarCameraShake(0.15f);
			MostrarNotificacion("¡PARRY PERFECTO!", new Color(1.0f, 0.85f, 0.2f));
			ActivarHitStop(0.06f);

			GD.Print("¡PARRY PERFECTO! Enemigo aturdido.");
			return;
		}

		if (DificultadReducidaActiva)
		{
			cantidad *= 0.65f;
		}

		_currentHealth -= cantidad;
		_currentHealth = Mathf.Clamp(_currentHealth, 0, _maxHealth);
		_healthBar.Value = _currentHealth;
		_sfx.Reproducir("dano");
		MostrarFlash(new Color(0.85f, 0.05f, 0.05f, 0.35f));
		AgregarCameraShake(0.22f);
		GD.Print("¡Bianca recibió daño! Salud actual: ", _currentHealth);

		if (_currentHealth <= 0)
		{
			GD.Print("¡Bianca ha caído!");
			Morir();
		}
	}

	private void ActualizarTextoInventario()
	{
		string sufijoAyuda = DificultadReducidaActiva ? " | [Ayuda Activa]" : "";
		_inventarioLabel.Text = "INVENTARIO - Memorias: " + _memoriasRecuperadas + " | Curas: " + _objetosCurativos + sufijoAyuda;
	}

	public void ActualizarCheckpoint(Vector3 nuevaPosicion)
	{
		if (nuevaPosicion != _posicionCheckpoint)
		{
			_muertesEnCheckpointActual = 0;
			DificultadReducidaActiva = false;
			ActualizarTextoInventario();
		}

		_posicionCheckpoint = nuevaPosicion;
		GD.Print("Checkpoint actualizado en: ", _posicionCheckpoint);
	}

	public void DescansarEnCheckpoint(Vector3 posicionCheckpoint)
	{
		ActualizarCheckpoint(posicionCheckpoint);
		_currentHealth = _maxHealth;
		_currentStamina = _maxStamina;
		if (_objetosCurativos < 3)
		{
			_objetosCurativos = 3;
		}

		_healthBar.Value = _currentHealth;
		_staminaBar.Value = _currentStamina;
		ActualizarTextoInventario();
		_sfx.Reproducir("checkpoint");
		MostrarFlash(new Color(0.15f, 0.85f, 0.95f, 0.25f));
		MostrarNotificacion("Estación Segura — Progreso guardado", new Color(0.35f, 0.95f, 1.0f));
		GD.Print("Descansando en Estación Segura. Salud, estamina y curas restauradas.");
	}

	public void RestaurarDificultadNormal()
	{
		_muertesEnCheckpointActual = 0;
		DificultadReducidaActiva = false;
		ActualizarTextoInventario();
	}

	public void DesbloquearFragmentoLore(string id, string titulo, string texto, int valorMemorias = 5, int orden = 999, string zona = "")
	{
		DesbloquearFragmentoLore(new DatoMemoria(id, titulo, texto, orden, zona), valorMemorias);
	}

	public void DesbloquearFragmentoLore(DatoMemoria dato, int valorMemorias = 5)
	{
		if (dato == null || _listaLore.Exists(m => m.Id == dato.Id)) return;

		_listaLore.Add(dato);
		_listaLore.Sort((a, b) => a.Orden.CompareTo(b.Orden));
		_indiceLoreActual = _listaLore.FindIndex(m => m.Id == dato.Id);
		if (_indiceLoreActual < 0) _indiceLoreActual = 0;

		AgregarMemorias(valorMemorias);
		ActualizarPanelMemorias();
		_sfx.Reproducir("recoger");
		MostrarNotificacion("Memoria desbloqueada: " + dato.Titulo, new Color(1.0f, 0.88f, 0.45f));
		GD.Print("Fragmento de Lore desbloqueado: ", dato.Titulo);
	}

	private void CambiarMemoria(int direccion)
	{
		if (_listaLore.Count == 0) return;

		_indiceLoreActual = (_indiceLoreActual + direccion + _listaLore.Count) % _listaLore.Count;
		ActualizarPanelMemorias();
	}

	private void ActualizarPanelMemorias()
	{
		if (_listaLore.Count == 0)
		{
			_tituloMemoriaLabel.Text = "MEMORIAS (0/0 — Total: 0/" + CatalogoMemorias.TotalMemorias + ")";
			_textoMemoriaLabel.Text = "";
			return;
		}

		var actual = _listaLore[_indiceLoreActual];
		string prefijoZona = string.IsNullOrWhiteSpace(actual.Zona) ? "" : "[" + actual.Zona + "] ";
		_tituloMemoriaLabel.Text = "MEMORIAS (" + (_indiceLoreActual + 1) + "/" + _listaLore.Count + " — Total: " + _listaLore.Count + "/" + CatalogoMemorias.TotalMemorias + ") — " + prefijoZona + actual.Titulo;
		_textoMemoriaLabel.Text = actual.Texto;
	}

	public void AgregarMemorias(int cantidad)
	{
		_memoriasRecuperadas += cantidad;
		ActualizarTextoInventario();
		GD.Print("¡Bianca obtuvo ", cantidad, " memorias! Total: ", _memoriasRecuperadas);
	}

	public void RecuperarMemoriasCaidas(int cantidad)
	{
		_memoriasRecuperadas += cantidad;
		_memoriasEnElSuelo = null;
		ActualizarTextoInventario();
		_sfx.Reproducir("recoger");
		MostrarNotificacion("Memorias recuperadas: +" + cantidad, new Color(0.35f, 0.95f, 0.85f));
		GD.Print("¡Memorias recuperadas! (+", cantidad, ") Total: ", _memoriasRecuperadas);
	}

	private void Morir()
	{
		if (_estaMuriendo) return;
		_estaMuriendo = true;

		if (_inventarioAbierto)
		{
			ManejarInventario();
		}

		_sfx.Reproducir("muerte");
		MostrarNotificacion("HAS CAÍDO", new Color(0.95f, 0.25f, 0.25f));
		Velocity = Vector3.Zero;

		var fadeTween = CreateTween();
		fadeTween.TweenProperty(_fadeOverlay, "color:a", 1.0f, 0.25);
		fadeTween.TweenCallback(Callable.From(CompletarReaparicion));
		fadeTween.TweenProperty(_fadeOverlay, "color:a", 0.0f, 0.45);
		fadeTween.TweenCallback(Callable.From(() => _estaMuriendo = false));
	}

	private void CompletarReaparicion()
	{
		_muertesEnCheckpointActual++;
		if (_muertesEnCheckpointActual > 3 && !DificultadReducidaActiva)
		{
			DificultadReducidaActiva = true;
			GD.Print("Dificultad reducida temporalmente tras múltiples caídas en esta zona.");
		}

		if (IsInstanceValid(_memoriasEnElSuelo))
		{
			_memoriasEnElSuelo.QueueFree();
			_memoriasEnElSuelo = null;
			GD.Print("Las memorias caídas anteriores se han perdido definitivamente.");
		}

		if (_memoriasRecuperadas > 0 && MemoriasCaidasScene != null)
		{
			var memoriasInstancia = MemoriasCaidasScene.Instantiate<MemoriasCaidas>();
			memoriasInstancia.Cantidad = _memoriasRecuperadas;
			GetTree().CurrentScene.AddChild(memoriasInstancia);
			memoriasInstancia.GlobalPosition = GlobalPosition;
			_memoriasEnElSuelo = memoriasInstancia;
			_memoriasRecuperadas = 0;
		}

		GlobalPosition = _posicionCheckpoint;
		Velocity = Vector3.Zero;
		_dashTimer = 0.0f;
		_parryTimer = 0.0f;
		_parryCooldown = 0.0f;
		_enSigilo = false;
		_isAiming = false;
		_reticle.Hide();
		_currentHealth = _maxHealth;
		_currentStamina = _maxStamina;

		_healthBar.Value = _currentHealth;
		_staminaBar.Value = _currentStamina;
		ActualizarTextoInventario();
	}

	private void AplicarArmaDeSlot(int numeroSlot)
	{
		string tipoArma = numeroSlot == 1 ? _armaEnSlot1 : _armaEnSlot2;

		if (tipoArma == "melee")
		{
			_currentWeapon = Weapon.Melee;
			_isAiming = false; // Cancela el apuntado al cambiar a melee
			_reticle.Hide();
			GD.Print("Slot ", numeroSlot, " equipado: Cuerpo a Cuerpo ⚔️");
		}
		else
		{
			_currentWeapon = Weapon.Ranged;
			GD.Print("Slot ", numeroSlot, " equipado: Fuego a Distancia 🔫");
		}
	}

	private void ManejarInventario()
	{

		_inventarioAbierto = !_inventarioAbierto;
		_armaPendienteId = "";
		_isRotatingModel = false;

		if (_inventarioAbierto)
		{
			_inventoryPanel.Show();
			Input.MouseMode = Input.MouseModeEnum.Visible; // Se libera el cursor
			// GetTree().Paused = true; // Se pausa todo el juego
			ActualizarTextoInventario();
			_primerSlotMochila?.GrabFocus();
		}
		else
		{
			_inventoryPanel.Hide();
			Input.MouseMode = Input.MouseModeEnum.Captured; // Se captura el mouse nuevamente
			GetViewport().GuiReleaseFocus();
			// GetTree().Paused = false; // Se reanuda el juego
		}
	}

	private void OnBtnCuraPressed()
	{
		// Verificamos si tenemos curas y si Bianca no tiene ya la vida al máximo
		if (_objetosCurativos > 0 && _currentHealth < _maxHealth)
		{
			_objetosCurativos -= 1;
			_currentHealth += 40.0f; // Cada cura restaura 40 puntos de vida
			_currentHealth = Mathf.Clamp(_currentHealth, 0.0f, _maxHealth);

			// Actualizamos la barra roja de la interfaz
			_healthBar.Value = _currentHealth;

			// Actualizamos el texto del inventario
			ActualizarTextoInventario();
			_sfx.Reproducir("cura");
			MostrarFlash(new Color(0.1f, 0.85f, 0.35f, 0.25f));
			MostrarNotificacion("+40 Salud", new Color(0.3f, 0.95f, 0.5f));
			GD.Print("¡Bianca usó una cura! Salud actual: ", _currentHealth);
		}
		else if (_currentHealth >= _maxHealth)
		{
			GD.Print("¡La salud ya está al máximo, no desperdicies curas!");
		}
		else
		{
			GD.Print("¡El inventario de curas está vacío!");
		}
	}

	// Conexión en bianca.tscn: gui_input del SubViewportContainer
	public void OnSubViewportContainerGuiInput(InputEvent @event)
	{
		if (!_inventarioAbierto) return;
		// Detectar si se presiona o se suelta el clic izquierdo
		if (@event is InputEventMouseButton mouseButton && mouseButton.ButtonIndex == MouseButton.Left)
		{
			_isRotatingModel = mouseButton.Pressed;
		}
		// Rotar la capsula al arrastrar
		if (@event is InputEventMouseMotion mouseMotion && _isRotatingModel)
		{
			_capsuleModel.RotateY(-mouseMotion.Relative.X * _modelRotationSpeed);
			var rotation = _capsuleModel.Rotation;
			rotation.X -= mouseMotion.Relative.Y * _modelRotationSpeed;
			// Limitamos el giro vertical para que la capsula no de vueltas
			rotation.X = Mathf.Clamp(rotation.X, Mathf.DegToRad(-25), Mathf.DegToRad(25));
			_capsuleModel.Rotation = rotation;
		}
	}

	// --- FUNCIÓN QUE RECIBE LA SEÑAL DESDE LA UI ---
	private void OnArmaAsignada(int numeroSlot, string tipoArma)
	{
		if (numeroSlot == 1)
		{
			_armaEnSlot1 = tipoArma;
		}
		else if (numeroSlot == 2)
		{
			_armaEnSlot2 = tipoArma;
		}

		GD.Print("El inventario actualizó el Slot ", numeroSlot, " con: ", tipoArma);

		// Decision 7 dic 2026: asignar con B solo asigna, no equipa.
		// Equipar es de combate: tecla 1/2 o D-pad izq/der con inventario cerrado.
	}

	private void OnObjetoConsumido(string tipoObjeto)
	{
		if (tipoObjeto == "cura")
		{
			// Validamos que hayan curas disponibles
			if (_objetosCurativos > 0 && _currentHealth < _maxHealth)
			{
				_objetosCurativos -= 1;
				_currentHealth += 40.0f;
				_currentHealth = Mathf.Clamp(_currentHealth, 0.0f, _maxHealth);

				// Actualizamos las barras de la interfaz
				_healthBar.Value = _currentHealth;
				ActualizarTextoInventario();
				_sfx.Reproducir("cura");
				MostrarFlash(new Color(0.1f, 0.85f, 0.35f, 0.25f));
				MostrarNotificacion("+40 Salud", new Color(0.3f, 0.95f, 0.5f));
				GD.Print("Bianca uso cura rapida desde la mochila - Salud actual: ", _currentHealth);
			}
			else if (_currentHealth >= _maxHealth)
			{
				GD.Print("Salud al maximo, bianca guardo cura");
			}
			else
			{
				GD.Print("mochila vacia sin objetos curativos");
			}
		}
	}

	public void RecogerCura()
	{
		_objetosCurativos += 1;
		//Actualizamos el texto de la interfaz al instante
		ActualizarTextoInventario();
		_sfx.Reproducir("recoger");
		MostrarNotificacion("Botiquín recogido", new Color(0.4f, 0.95f, 0.55f));
		GD.Print("¡Botiquin recogido! Curas totales: ", _objetosCurativos);
	}

	private void OnArmaSeleccionada(string idObjeto, Color colorOrigen)
	{
		_armaPendienteId = idObjeto;
		_armaPendienteColor = colorOrigen;
		GD.Print("Arma seleccionada con mando: ", idObjeto, ". Elige un quick slot y presiona A");
		_slot1.GrabFocus();

	}

	private void OnSlotConfirmadoConMando(RanuraDestino ranura)
	{
		if (string.IsNullOrEmpty(_armaPendienteId)) return;

		ranura.AsignarArma(_armaPendienteId, _armaPendienteColor);
		_armaPendienteId = "";
		_primerSlotMochila?.GrabFocus();
	}


}
