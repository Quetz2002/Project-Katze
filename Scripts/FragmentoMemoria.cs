using Godot;

public partial class FragmentoMemoria : Area3D
{
	[Export]
	public string IdMemoria { get; set; } = "gran_colapso";

	[Export]
	public string Titulo { get; set; } = "El Gran Colapso";

	[Export(PropertyHint.MultilineText)]
	public string TextoLore { get; set; } = "";

	[Export]
	public int ValorMemorias { get; set; } = 5;

	public void OnBodyEntered(Node3D body)
	{
		if (body is Bianca bianca)
		{
			bianca.DesbloquearFragmentoLore(IdMemoria, Titulo, TextoLore, ValorMemorias);
			QueueFree();
		}
	}
}
