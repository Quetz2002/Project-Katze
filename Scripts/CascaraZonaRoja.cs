using Godot;

public partial class CascaraZonaRoja : Mutante
{
	[Export]
	public bool SueltaFragmentoAngel { get; set; } = true;

	private bool _telegrafiandoAtaque = false;

	public CascaraZonaRoja()
	{
		SaludMaxima = 180;
		Speed = 2.6f;
		DanoAtaque = 35;
		RangoEscucha = 10.0f;
		RecompensaMemorias = 40;
	}

	protected override void ProcesarComportamientoEspecial(float deltaF)
	{
		if (_telegrafiandoAtaque)
		{
			var vel = Velocity;
			vel.X = 0;
			vel.Z = 0;
			Velocity = vel;
		}
	}

	public override void GetDamage(int cantidad, bool esDisparo)
	{
		if (esDisparo && !EstaAturdido)
		{
			Bianca bianca = ObtenerBiancaCercana();
			if (bianca != null)
			{
				Vector3 dirHaciaBianca = GlobalPosition.DirectionTo(bianca.GlobalPosition);
				dirHaciaBianca.Y = 0;
				dirHaciaBianca = dirHaciaBianca.Normalized();

				Vector3 frente = -GlobalTransform.Basis.Z;
				frente.Y = 0;
				frente = frente.Normalized();

				if (frente.Dot(dirHaciaBianca) > 0.2f)
				{
					cantidad = Mathf.Max(1, Mathf.RoundToInt(cantidad * 0.35f));
					GD.Print("¡Disparo frontal resistido por la Cáscara! Usa melee, Parry o flanquea.");
				}
			}
		}

		base.GetDamage(cantidad, esDisparo);
	}

	protected override void AtacarJugador()
	{
		if (!_puedeAtacar || _telegrafiandoAtaque || _objetivo == null || !_objetivo.HasMethod("RecibirDano")) return;

		_puedeAtacar = false;
		_telegrafiandoAtaque = true;
		EjecutarGolpePesadoTelegrafiado();
	}

	private async void EjecutarGolpePesadoTelegrafiado()
	{
		GD.Print("La Cáscara de la Zona Roja prepara un golpe pesado...");

		if (_materialInstancia != null)
		{
			if (_flashTween != null && _flashTween.IsValid())
			{
				_flashTween.Kill();
			}

			_materialInstancia.AlbedoColor = new Color(0.9f, 0.7f, 1.0f, 1.0f);
			_materialInstancia.EmissionEnabled = true;
			_materialInstancia.Emission = new Color(0.75f, 0.2f, 1.0f, 1.0f);
			_materialInstancia.EmissionEnergyMultiplier = 2.6f;

			_flashTween = CreateTween();
			_flashTween.TweenProperty(_materialInstancia, "albedo_color", Colors.White, 0.4);
		}

		await ToSignal(GetTree().CreateTimer(0.4f), SceneTreeTimer.SignalName.Timeout);

		_telegrafiandoAtaque = false;
		if (!IsInstanceValid(this) || _salud <= 0) return;

		if (EstaAturdido)
		{
			_attackCooldown.Start();
			return;
		}

		RestaurarVisualNormal();

		if (IsInstanceValid(_objetivo) && _objetivo.HasMethod("RecibirDano") && GlobalPosition.DistanceTo(_objetivo.GlobalPosition) <= 2.6f)
		{
			GD.Print("¡La Cáscara de la Zona Roja descarga un golpe pesado!");
			_objetivo.Call("RecibirDano", DanoAtaque, this);
		}

		_attackCooldown.Start();
	}

	protected override void AlMorir()
	{
		if (SueltaFragmentoAngel)
		{
			GD.Print("¡Fragmento de Ángel obtenido de la Cáscara de la Zona Roja!");
			// TODO: conectar al inventario de Fragmentos de Ángel
		}
	}

	private Bianca ObtenerBiancaCercana()
	{
		if (IsInstanceValid(_objetivo) && _objetivo is Bianca biancaObjetivo)
		{
			return biancaObjetivo;
		}

		if (IsInstanceValid(_candidatoEnVision) && _candidatoEnVision is Bianca biancaCandidato)
		{
			return biancaCandidato;
		}

		foreach (Node nodo in GetTree().GetNodesInGroup("Jugador"))
		{
			if (nodo is Bianca bianca)
			{
				return bianca;
			}
		}

		return null;
	}
}
