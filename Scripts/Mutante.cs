using Godot;

public partial class Mutante : CharacterBody3D
{
	[Export]
	public int RecompensaMemorias { get; set; } = 10;

	[Export]
	public int SaludMaxima { get; set; } = 100;

	[Export]
	public int DanoAtaque { get; set; } = 20;

	[Export]
	public float RangoEscucha { get; set; } = 0.0f;

	protected int _salud;
	protected float Speed = 3.5f;
	protected Node3D _objetivo;
	protected Node3D _candidatoEnVision = null;
	protected bool _puedeAtacar = true;
	protected float _staggerTimer = 0.0f;

	public bool EstaAturdido => _staggerTimer > 0;
	public bool TieneObjetivo => _objetivo != null;

	protected Timer _attackCooldown;
	protected MeshInstance3D _mesh;
	protected StandardMaterial3D _materialInstancia;
	protected Color _colorOriginal;
	protected bool _emisionOriginalHabilitada;
	protected Color _colorEmisionOriginal;
	protected float _energiaEmisionOriginal;
	protected Tween _flashTween;

	public override void _Ready()
	{
		AddToGroup("Enemigos");
		_salud = SaludMaxima;
		_attackCooldown = GetNode<Timer>("AttackCooldown");
		InicializarMaterialInstancia();
	}

	private void InicializarMaterialInstancia()
	{
		_mesh = GetNodeOrNull<MeshInstance3D>("MeshInstance3D");
		if (_mesh == null) return;

		Material materialBase = _mesh.MaterialOverride ?? _mesh.GetActiveMaterial(0);
		if (materialBase is StandardMaterial3D stdBase)
		{
			_materialInstancia = (StandardMaterial3D)stdBase.Duplicate();
		}
		else
		{
			_materialInstancia = new StandardMaterial3D
			{
				AlbedoColor = new Color(0.66f, 0.0f, 0.0f, 1.0f)
			};
		}

		_mesh.MaterialOverride = _materialInstancia;
		_colorOriginal = _materialInstancia.AlbedoColor;
		_emisionOriginalHabilitada = _materialInstancia.EmissionEnabled;
		_colorEmisionOriginal = _materialInstancia.Emission;
		_energiaEmisionOriginal = _materialInstancia.EmissionEnergyMultiplier;
	}

	protected void AplicarVisualAturdido()
	{
		if (_materialInstancia == null) return;
		_materialInstancia.AlbedoColor = new Color(1.0f, 0.85f, 0.2f, 1.0f);
		_materialInstancia.EmissionEnabled = true;
		_materialInstancia.Emission = new Color(1.0f, 0.78f, 0.1f, 1.0f);
		_materialInstancia.EmissionEnergyMultiplier = 1.8f;
	}

	protected void RestaurarVisualNormal()
	{
		if (_materialInstancia == null) return;
		_materialInstancia.AlbedoColor = _colorOriginal;
		_materialInstancia.EmissionEnabled = _emisionOriginalHabilitada;
		_materialInstancia.Emission = _colorEmisionOriginal;
		_materialInstancia.EmissionEnergyMultiplier = _energiaEmisionOriginal;
	}

	protected void MostrarFlashDano()
	{
		if (_materialInstancia == null) return;

		if (_flashTween != null && _flashTween.IsValid())
		{
			_flashTween.Kill();
		}

		_materialInstancia.AlbedoColor = Colors.White;
		_materialInstancia.EmissionEnabled = true;
		_materialInstancia.Emission = new Color(1.0f, 0.3f, 0.3f, 1.0f);
		_materialInstancia.EmissionEnergyMultiplier = 2.0f;

		Color colorDestino = EstaAturdido ? new Color(1.0f, 0.85f, 0.2f, 1.0f) : _colorOriginal;
		_flashTween = CreateTween();
		_flashTween.TweenProperty(_materialInstancia, "albedo_color", colorDestino, 0.12);
		_flashTween.TweenCallback(Callable.From(() =>
		{
			if (EstaAturdido)
			{
				AplicarVisualAturdido();
			}
			else
			{
				RestaurarVisualNormal();
			}
		}));
	}

	public override void _PhysicsProcess(double delta)
	{
		float deltaF = (float)delta;

		// Gravedad
		if (!IsOnFloor())
		{
			Velocity += GetGravity() * deltaF;
		}

		// Estado de aturdimiento por Parry
		if (_staggerTimer > 0)
		{
			_staggerTimer -= deltaF;
			if (_staggerTimer <= 0f)
			{
				_staggerTimer = 0f;
				RestaurarVisualNormal();
			}
			var velAturdido = Velocity;
			velAturdido.X = 0;
			velAturdido.Z = 0;
			Velocity = velAturdido;
			MoveAndSlide();
			return;
		}

		// Evaluación de detección en sigilo si hay candidato dentro del área de visión
		if (_objetivo == null && _candidatoEnVision is Bianca bianca)
		{
			if (!bianca.EstaEnSigilo)
			{
				_objetivo = bianca;
			}
			else
			{
				float distanciaCandidato = GlobalPosition.DistanceTo(bianca.GlobalPosition);
				Vector3 dirHaciaBianca = GlobalPosition.DirectionTo(bianca.GlobalPosition);
				float frente = (-GlobalTransform.Basis.Z).Dot(dirHaciaBianca);
				if (distanciaCandidato < 3.5f && frente > 0.35f)
				{
					_objetivo = bianca;
				}
			}
		}

		float currentSpeed = Bianca.DificultadReducidaActiva ? Speed * 0.85f : Speed;

		if (_objetivo != null)
		{
			float distancia = GlobalPosition.DistanceTo(_objetivo.GlobalPosition);

			// Perseguir a Bianca si está lejos
			if (distancia > 1.8f)
			{
				Vector3 direccion = GlobalPosition.DirectionTo(_objetivo.GlobalPosition);
				direccion.Y = 0;
				direccion = direccion.Normalized();

				var velocity = Velocity;
				velocity.X = direccion.X * currentSpeed;
				velocity.Z = direccion.Z * currentSpeed;
				Velocity = velocity;

				Vector3 posMirar = new Vector3(_objetivo.GlobalPosition.X, GlobalPosition.Y, _objetivo.GlobalPosition.Z);
				LookAt(posMirar, Vector3.Up);
			}
			else
			{
				// Detenerse y golpear si está cerca
				var velocity = Velocity;
				velocity.X = 0;
				velocity.Z = 0;
				Velocity = velocity;
				AtacarJugador();
			}
		}
		else
		{
			var velocity = Velocity;
			velocity.X = Mathf.MoveToward(Velocity.X, 0, currentSpeed);
			velocity.Z = Mathf.MoveToward(Velocity.Z, 0, currentSpeed);
			Velocity = velocity;
		}

		ProcesarComportamientoEspecial(deltaF);
		MoveAndSlide();
	}

	protected virtual void ProcesarComportamientoEspecial(float deltaF)
	{
	}

	protected virtual void AtacarJugador()
	{
		if (_puedeAtacar && _objetivo != null && _objetivo.HasMethod("RecibirDano"))
		{
			GD.Print("¡El Mutante te dio un zarpazo!");
			_objetivo.Call("RecibirDano", DanoAtaque, this);
			_puedeAtacar = false;
			_attackCooldown.Start();
		}
	}

	public virtual void EscucharRuido(Vector3 origenRuido, Node3D emisor)
	{
		if (RangoEscucha > 0f && !EstaAturdido && GlobalPosition.DistanceTo(origenRuido) <= RangoEscucha)
		{
			if (_objetivo != emisor)
			{
				_objetivo = emisor;
				GD.Print(Name, " escuchó un ruido y detectó al jugador.");
			}
		}
	}

	public void AplicarAturdimiento(float duracion)
	{
		_staggerTimer = duracion;
		AplicarVisualAturdido();
		GD.Print("¡", Name, " aturdido por Parry!");
	}

	public virtual void GetDamage(int cantidad)
	{
		GetDamage(cantidad, false);
	}

	public virtual void GetDamage(int cantidad, bool esDisparo)
	{
		if (EstaAturdido)
		{
			cantidad = Mathf.RoundToInt(cantidad * 1.5f);
			GD.Print("¡Contraataque crítico!");
			_staggerTimer = 0f;
		}

		_salud -= cantidad;
		GD.Print("¡", Name, " recibió ", cantidad, " de daño! Salud restante: ", _salud);
		if (_salud <= 0)
		{
			GD.Print("¡", Name, " derrotado!");
			AlMorir();
			EntregarRecompensaMemorias();
			QueueFree();
		}
		else
		{
			MostrarFlashDano();
		}
	}

	protected virtual void AlMorir()
	{
	}

	protected void EntregarRecompensaMemorias()
	{
		if (IsInstanceValid(_objetivo) && _objetivo is Bianca biancaObjetivo)
		{
			biancaObjetivo.AgregarMemorias(RecompensaMemorias);
			return;
		}

		foreach (Node nodo in GetTree().GetNodesInGroup("Jugador"))
		{
			if (nodo is Bianca bianca)
			{
				bianca.AgregarMemorias(RecompensaMemorias);
				return;
			}
		}
	}

	// --- SEÑALES PARA LA IA ---
	public void OnVisionAreaBodyEntered(Node3D body)
	{
		if (body.IsInGroup("Jugador"))
		{
			_candidatoEnVision = body;
			if (body is Bianca bianca)
			{
				if (!bianca.EstaEnSigilo)
				{
					_objetivo = body;
				}
			}
			else
			{
				_objetivo = body;
			}
		}
	}

	public void OnVisionAreaBodyExited(Node3D body)
	{
		if (body == _candidatoEnVision)
		{
			_candidatoEnVision = null;
		}

		if (body == _objetivo)
		{
			_objetivo = null;
		}
	}

	public void OnAttackCooldownTimeout()
	{
		_puedeAtacar = true;
	}
}
