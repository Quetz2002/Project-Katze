using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;

public static class CatalogoMemorias
{
	private const string RutaJson = "res://Data/memorias.json";

	private static readonly Dictionary<string, DatoMemoria> _memorias = new();
	private static bool _cargado = false;

	public static int TotalMemorias
	{
		get
		{
			EnsureLoaded();
			return _memorias.Count;
		}
	}

	public static bool TryObtener(string id, out DatoMemoria dato)
	{
		EnsureLoaded();

		if (string.IsNullOrWhiteSpace(id))
		{
			dato = null;
			return false;
		}

		return _memorias.TryGetValue(id, out dato);
	}

	private static void EnsureLoaded()
	{
		if (_cargado) return;
		_cargado = true;

		if (!FileAccess.FileExists(RutaJson))
		{
			GD.PushError($"[CatalogoMemorias] No se encontró el archivo de memorias en '{RutaJson}'.");
			return;
		}

		string contenido = FileAccess.GetFileAsString(RutaJson);
		if (string.IsNullOrWhiteSpace(contenido))
		{
			GD.PushError($"[CatalogoMemorias] El archivo '{RutaJson}' está vacío o no se pudo leer.");
			return;
		}

		try
		{
			var opciones = new JsonSerializerOptions
			{
				PropertyNameCaseInsensitive = true
			};

			var lista = JsonSerializer.Deserialize<List<DatoMemoria>>(contenido, opciones);
			if (lista == null)
			{
				GD.PushError($"[CatalogoMemorias] No se pudieron deserializar entradas desde '{RutaJson}'.");
				return;
			}

			foreach (var memoria in lista)
			{
				if (memoria == null || string.IsNullOrWhiteSpace(memoria.Id)) continue;
				_memorias[memoria.Id] = memoria;
			}
		}
		catch (Exception ex)
		{
			GD.PushError($"[CatalogoMemorias] Error al parsear '{RutaJson}': {ex.Message}");
		}
	}
}
