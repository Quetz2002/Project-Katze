using Godot;

public partial class MutanteErratico : Mutante
{
	private float _tiempoZigZag = 0.0f;

	public MutanteErratico()
	{
		SaludMaxima = 75;
		Speed = 4.6f;
		DanoAtaque = 12;
		RangoEscucha = 18.0f;
		RecompensaMemorias = 15;
	}

	protected override void ProcesarComportamientoEspecial(float deltaF)
	{
		if (_objetivo == null) return;

		_tiempoZigZag += deltaF * 7.5f;
		float distancia = GlobalPosition.DistanceTo(_objetivo.GlobalPosition);
		if (distancia > 1.8f)
		{
			Vector3 lateral = GlobalTransform.Basis.X;
			lateral.Y = 0;
			lateral = lateral.Normalized();

			float offsetLateral = Mathf.Sin(_tiempoZigZag) * 2.2f;
			var velocity = Velocity;
			velocity.X += lateral.X * offsetLateral;
			velocity.Z += lateral.Z * offsetLateral;
			Velocity = velocity;
		}
	}

	protected override void AtacarJugador()
	{
		if (!_puedeAtacar || _objetivo == null || !_objetivo.HasMethod("RecibirDano")) return;

		_puedeAtacar = false;
		_attackCooldown.Start();
		EjecutarRafagaRapida();
	}

	private async void EjecutarRafagaRapida()
	{
		GD.Print("¡Mutante Errático lanza primer golpe de ráfaga!");
		_objetivo.Call("RecibirDano", DanoAtaque, this);

		await ToSignal(GetTree().CreateTimer(0.35f), SceneTreeTimer.SignalName.Timeout);

		if (!IsInstanceValid(this) || _salud <= 0 || EstaAturdido || !IsInstanceValid(_objetivo))
		{
			return;
		}

		if (_objetivo.HasMethod("RecibirDano") && GlobalPosition.DistanceTo(_objetivo.GlobalPosition) <= 2.4f)
		{
			GD.Print("¡Mutante Errático lanza segundo golpe de ráfaga!");
			_objetivo.Call("RecibirDano", DanoAtaque, this);
		}
	}

	public override void GetDamage(int cantidad, bool esDisparo)
	{
		if (!TieneObjetivo)
		{
			cantidad = Mathf.RoundToInt(cantidad * 1.2f);
			GD.Print("¡Mutante Errático sorprendido! +20% de daño por vulnerabilidad al sigilo.");
		}

		base.GetDamage(cantidad, esDisparo);
	}
}
