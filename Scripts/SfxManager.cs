using Godot;
using System;
using System.Collections.Generic;

public partial class SfxManager : Node
{
	[Export] public AudioStream SfxDisparo { get; set; }
	[Export] public AudioStream SfxMelee { get; set; }
	[Export] public AudioStream SfxDano { get; set; }
	[Export] public AudioStream SfxCura { get; set; }
	[Export] public AudioStream SfxParry { get; set; }
	[Export] public AudioStream SfxRecoger { get; set; }
	[Export] public AudioStream SfxCheckpoint { get; set; }
	[Export] public AudioStream SfxMuerte { get; set; }

	private const int SampleRate = 22050;
	private const int PoolSize = 4;

	private readonly AudioStreamPlayer[] _players = new AudioStreamPlayer[PoolSize];
	private int _nextPlayerIndex = 0;
	private readonly Dictionary<string, AudioStreamWav> _cacheProcedural = new();

	public override void _Ready()
	{
		for (int i = 0; i < PoolSize; i++)
		{
			var player = new AudioStreamPlayer();
			AddChild(player);
			_players[i] = player;
		}
	}

	public void Reproducir(string tipo)
	{
		if (string.IsNullOrEmpty(tipo)) return;

		string clave = tipo.ToLowerInvariant();
		AudioStream stream = ObtenerStreamAsignado(clave) ?? ObtenerOGenerarProcedural(clave);
		if (stream == null) return;

		var player = _players[_nextPlayerIndex];
		_nextPlayerIndex = (_nextPlayerIndex + 1) % PoolSize;

		player.Stream = stream;
		player.PitchScale = (float)GD.RandRange(0.95, 1.05);
		player.Play();
	}

	private AudioStream ObtenerStreamAsignado(string clave)
	{
		return clave switch
		{
			"disparo" => SfxDisparo,
			"melee" => SfxMelee,
			"dano" => SfxDano,
			"cura" => SfxCura,
			"parry" => SfxParry,
			"recoger" => SfxRecoger,
			"checkpoint" => SfxCheckpoint,
			"muerte" => SfxMuerte,
			_ => null
		};
	}

	private AudioStreamWav ObtenerOGenerarProcedural(string clave)
	{
		if (_cacheProcedural.TryGetValue(clave, out var cached))
		{
			return cached;
		}

		AudioStreamWav generado = clave switch
		{
			"disparo" => GenerarDisparo(),
			"melee" => GenerarMelee(),
			"dano" => GenerarDano(),
			"cura" => GenerarCura(),
			"parry" => GenerarParry(),
			"recoger" => GenerarRecoger(),
			"checkpoint" => GenerarCheckpoint(),
			"muerte" => GenerarMuerte(),
			_ => GenerarRecoger()
		};

		_cacheProcedural[clave] = generado;
		return generado;
	}

	private static AudioStreamWav CrearWav(float duracionSegundos, Func<float, float, Random, float> generadorMuestra)
	{
		int totalMuestras = Mathf.Max(1, Mathf.RoundToInt(duracionSegundos * SampleRate));
		byte[] datos = new byte[totalMuestras * 2];
		var rng = new Random(totalMuestras * 31 + 17);

		for (int i = 0; i < totalMuestras; i++)
		{
			float t = i / (float)SampleRate;
			float progreso = i / (float)totalMuestras;
			float ataque = Mathf.Min(1.0f, t / 0.004f);
			float salida = Mathf.Min(1.0f, (1.0f - progreso) / 0.06f);
			float muestra = generadorMuestra(t, progreso, rng) * ataque * salida;

			short pcm = (short)(Mathf.Clamp(muestra, -1.0f, 1.0f) * 32767.0f);
			datos[i * 2] = (byte)(pcm & 0xFF);
			datos[i * 2 + 1] = (byte)((pcm >> 8) & 0xFF);
		}

		return new AudioStreamWav
		{
			Format = AudioStreamWav.FormatEnum.Format16Bits,
			MixRate = SampleRate,
			Stereo = false,
			Data = datos
		};
	}

	private static AudioStreamWav GenerarDisparo()
	{
		return CrearWav(0.09f, (t, p, rng) =>
		{
			float ruido = (float)(rng.NextDouble() * 2.0 - 1.0);
			float golpe = Mathf.Sin(Mathf.Tau * Mathf.Lerp(260f, 65f, p) * t);
			float env = Mathf.Exp(-p * 9.5f);
			return (ruido * 0.65f + golpe * 0.45f) * env * 0.7f;
		});
	}

	private static AudioStreamWav GenerarMelee()
	{
		float fase = 0f;
		return CrearWav(0.10f, (t, p, rng) =>
		{
			float freq = Mathf.Lerp(320f, 85f, p);
			fase += Mathf.Tau * freq / SampleRate;
			float ruido = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.25f;
			float env = Mathf.Sin(p * Mathf.Pi);
			return (Mathf.Sin(fase) * 0.6f + ruido) * env * 0.6f;
		});
	}

	private static AudioStreamWav GenerarDano()
	{
		float fase = 0f;
		return CrearWav(0.14f, (t, p, rng) =>
		{
			float freq = Mathf.Lerp(155f, 45f, p);
			fase += Mathf.Tau * freq / SampleRate;
			float ruido = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.3f * Mathf.Exp(-p * 12f);
			float env = Mathf.Exp(-p * 6.0f);
			return (Mathf.Sin(fase) * 0.75f + ruido) * env * 0.75f;
		});
	}

	private static AudioStreamWav GenerarCura()
	{
		return CrearWav(0.22f, (t, p, _) =>
		{
			float nota1 = p < 0.48f
				? (Mathf.Sin(Mathf.Tau * 523.25f * t) + 0.6f * Mathf.Sin(Mathf.Tau * 659.25f * t))
				: (Mathf.Sin(Mathf.Tau * 783.99f * t) + 0.6f * Mathf.Sin(Mathf.Tau * 1046.50f * t));
			float env = Mathf.Exp(-p * 2.8f);
			return nota1 * env * 0.35f;
		});
	}

	private static AudioStreamWav GenerarParry()
	{
		return CrearWav(0.20f, (t, p, _) =>
		{
			float campana =
				Mathf.Sin(Mathf.Tau * 1480f * t) * 0.5f +
				Mathf.Sin(Mathf.Tau * 2217f * t) * 0.35f +
				Mathf.Sin(Mathf.Tau * 3520f * t) * 0.2f;
			float env = Mathf.Exp(-p * 6.5f);
			return campana * env * 0.65f;
		});
	}

	private static AudioStreamWav GenerarRecoger()
	{
		return CrearWav(0.12f, (t, p, _) =>
		{
			float freq = p < 0.4f ? 880f : 1318.5f;
			float chime = Mathf.Sin(Mathf.Tau * freq * t) + 0.35f * Mathf.Sin(Mathf.Tau * freq * 2f * t);
			float env = Mathf.Exp(-p * 5.0f);
			return chime * env * 0.42f;
		});
	}

	private static AudioStreamWav GenerarCheckpoint()
	{
		return CrearWav(0.35f, (t, p, _) =>
		{
			float acorde =
				Mathf.Sin(Mathf.Tau * 261.63f * t) * 0.35f +
				Mathf.Sin(Mathf.Tau * 329.63f * t) * 0.3f +
				Mathf.Sin(Mathf.Tau * 392.00f * t) * 0.25f +
				Mathf.Sin(Mathf.Tau * 523.25f * t) * 0.2f;
			float env = Mathf.Sin(Mathf.Min(1.0f, p * 2.5f) * Mathf.Pi * 0.5f) * Mathf.Exp(-p * 2.2f);
			return acorde * env * 0.5f;
		});
	}

	private static AudioStreamWav GenerarMuerte()
	{
		float fase = 0f;
		return CrearWav(0.45f, (t, p, _) =>
		{
			float freq = Mathf.Lerp(175f, 38f, p);
			fase += Mathf.Tau * freq / SampleRate;
			float sub = Mathf.Sin(fase * 0.5f) * 0.4f;
			float env = Mathf.Exp(-p * 3.0f);
			return (Mathf.Sin(fase) * 0.6f + sub) * env * 0.7f;
		});
	}
}
