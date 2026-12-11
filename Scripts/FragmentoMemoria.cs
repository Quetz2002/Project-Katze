using Godot;

public partial class FragmentoMemoria : Area3D
{
	[Export]
	public string IdMemoria { get; set; } = "gran_colapso";

	[Export]
	public string Titulo { get; set; } = "";

	[Export(PropertyHint.MultilineText)]
	public string TextoLore { get; set; } = "";

	[Export]
	public int ValorMemorias { get; set; } = 5;

	public void OnBodyEntered(Node3D body)
	{
		if (body is Bianca bianca)
		{
			string tituloFinal = Titulo;
			string textoFinal = TextoLore;
			int ordenFinal = 999;
			string zonaFinal = "";

			if (CatalogoMemorias.TryObtener(IdMemoria, out var dato))
			{
				ordenFinal = dato.Orden;
				zonaFinal = dato.Zona;

				if (string.IsNullOrWhiteSpace(tituloFinal))
				{
					tituloFinal = dato.Titulo;
				}
				if (string.IsNullOrWhiteSpace(textoFinal))
				{
					textoFinal = dato.Texto;
				}
			}

			bianca.DesbloquearFragmentoLore(
				new DatoMemoria(IdMemoria, tituloFinal, textoFinal, ordenFinal, zonaFinal),
				ValorMemorias
			);
			QueueFree();
		}
	}
}
