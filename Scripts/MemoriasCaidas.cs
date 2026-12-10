using Godot;

public partial class MemoriasCaidas : Area3D
{
	public int Cantidad { get; set; } = 0;

	public void OnBodyEntered(Node3D body)
	{
		if (body is Bianca bianca)
		{
			bianca.RecuperarMemoriasCaidas(Cantidad);
			QueueFree();
		}
	}
}
