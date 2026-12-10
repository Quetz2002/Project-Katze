using Godot;

public partial class Mutante : CharacterBody3D
{
	[Export]
	public int RecompensaMemorias { get; set; } = 10;

	private int _salud = 100;
	private const float Speed = 3.5f;
	private Node3D _objetivo;
	private Node3D _candidatoEnVision = null;
	private bool _puedeAtacar = true;
	private float _staggerTimer = 0.0f;

	public bool EstaAturdido => _staggerTimer > 0;
	public bool TieneObjetivo => _objetivo != null;

	private Timer _attackCooldown;

	public override void _Ready()
	{
		_attackCooldown = GetNode<Timer>("AttackCooldown");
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

		MoveAndSlide();
	}

	private void AtacarJugador()
	{
		if (_puedeAtacar && _objetivo.HasMethod("RecibirDano"))
		{
			GD.Print("¡El Mutante te dio un zarpazo!");
			_objetivo.Call("RecibirDano", 20, this);
			_puedeAtacar = false;
			_attackCooldown.Start();
		}
	}

	public void AplicarAturdimiento(float duracion)
	{
		_staggerTimer = duracion;
		GD.Print("¡Mutante aturdido por Parry!");
	}

	public void GetDamage(int cantidad)
	{
		if (EstaAturdido)
		{
			cantidad = Mathf.RoundToInt(cantidad * 1.5f);
			GD.Print("¡Contraataque crítico!");
			_staggerTimer = 0f;
		}

		_salud -= cantidad;
		GD.Print("¡Mutante recibió ", cantidad, " de daño! Salud restante: ", _salud);
		if (_salud <= 0)
		{
			GD.Print("¡Mutante derrotado!");
			EntregarRecompensaMemorias();
			QueueFree();
		}
	}

	private void EntregarRecompensaMemorias()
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
